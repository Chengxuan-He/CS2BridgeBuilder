using System;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace BridgeBuilder.Bridges;

// Explicit main-thread continuation queue. It never pumps the player loop or runs native work on a worker.
internal sealed class GenerationWork
{
    [ThreadStatic] private static bool _background;
    internal static bool IsBackground => _background;
    private static readonly AsyncLocal<GenerationWork?> Active = new();
    internal static GenerationWork? Current => Active.Value;
    private readonly int _thread = Thread.CurrentThread.ManagedThreadId;
    private readonly Func<bool> _valid;
    private readonly string _identity;
    private readonly System.Collections.Generic.Queue<Action> _pending = new();
    private readonly PumpContext _context;
    private readonly SynchronizationContext? _hostContext;
    private int _dispatchPosted;
    private bool _draining;
    private readonly System.Collections.Generic.Queue<Action> _nextFrame = new();
    private readonly System.Collections.Generic.HashSet<Action> _workerWaits=new();
    // A cancelled request may release its native owner before a detached computation
    // returns. Share only the worker slot, never the request's arguments or results.
    private static readonly SemaphoreSlim WorkerSlot = new(1, 1);
    private readonly CancellationTokenSource _workers = new();
    private sealed class PumpContext : SynchronizationContext
    {
        private readonly GenerationWork _owner;
        internal PumpContext(GenerationWork owner) { _owner = owner; }
        public override void Post(SendOrPostCallback callback, object? state)
        {
            lock (_owner._pending) _owner._pending.Enqueue(() =>
                callback(state));
            _owner.WakeNativeDispatcher();
        }
        public override SynchronizationContext CreateCopy() => this;
    }
    private string _stage="start";
    private bool _cancelled;
    internal Task? Completion {get;private set;}
    internal bool IsComplete=>Completion?.IsCompleted??true;
    internal GenerationWork(string identity,Func<bool> valid)
    {
        _identity=identity;_valid=valid;_context=new PumpContext(this);
        var host=SynchronizationContext.Current;
        if(host!=null && host.GetType()!=typeof(SynchronizationContext) && host is not PumpContext) _hostContext=host;
    }
    private void WakeNativeDispatcher()
    {
        if(_hostContext==null || Interlocked.Exchange(ref _dispatchPosted,1)!=0)return;
        // A task may complete during registration and invoke its continuation
        // inline while flow is already suppressed. SuppressFlow cannot nest.
        void Dispatch(object? state)
        {
            Interlocked.Exchange(ref _dispatchPosted,0);
            DrainReady();
        }
        if (ExecutionContext.IsFlowSuppressed()) _hostContext.Post(Dispatch, null);
        else using (ExecutionContext.SuppressFlow()) _hostContext.Post(Dispatch, null);
    }
    internal void Start(Func<Task> build)
    {
        if(Completion!=null)throw new InvalidOperationException("Generation work already started.");
        Invoke(()=>Completion=build());
    }
    internal void Tick()
    {
        CheckThread();
        lock (_pending) while (_nextFrame.Count != 0) _pending.Enqueue(_nextFrame.Dequeue());
        DrainReady();
    }
    private void DrainReady()
    {
        CheckThread();
        if(_draining)return;
        _draining=true;
        try
        {
            while(!IsComplete)
            {
                Action step;
                lock(_pending){if(_pending.Count==0)break;step=_pending.Dequeue();}
                Invoke(step);
            }
        }
        finally
        {
            _draining=false;
        }
    }
    internal void Cancel()
    {
        CheckThread();_cancelled=true;
        // A provider's cancellation callback can throw even though the token is
        // already cancelled. Independent waiters still have to unwind on this thread.
        void Notify(Action cancel)
        {
            try { cancel(); }
            catch (Exception error)
            {
                try { Mod.Log.Warn(error, $"Preview cancellation callback failed: request={_identity}; stage={_stage}."); }
                catch (Exception) { /* A failed log sink must not strand a waiting task. */ }
            }
        }
        Notify(_workers.Cancel);
        foreach (var cancel in new System.Collections.Generic.List<Action>(_workerWaits)) Notify(cancel);
        // Resume only the suspended state machine's cancellation/finally path, not native generation.
        // Only posted completion/finally continuations remain after cancellation;
        // each generation await observes the cancellation before doing native work.
        while (!IsComplete)
        {
            lock (_pending) { if (_pending.Count == 0 && _nextFrame.Count == 0) break; }
            Tick();
        }
    }
    private void Invoke(Action action)
    {
        CheckThread();var previous=Active.Value;Active.Value=this;
        var previousContext = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(_context);
        try{action();}
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previousContext);
            Active.Value=previous;
        }
    }
    private void CheckThread()
    {if(Thread.CurrentThread.ManagedThreadId!=_thread)throw new InvalidOperationException("Generation native continuation left the game thread.");}
    private void Check()
    {CheckThread();if(_cancelled||!_valid())throw new OperationCanceledException("Preview generation superseded or world unavailable.");}
    internal static Step Next(string stage)=>new(Current,stage,false);
    internal static Step NextFrame(string stage)=>new(Current,stage,true);
    internal static Step Checkpoint(string stage)=>new(Current,stage,false);
    internal readonly struct Step : ICriticalNotifyCompletion
    {
        private readonly GenerationWork? _work;private readonly string _stage;private readonly bool _nextFrame;
        internal Step(GenerationWork? work,string stage,bool nextFrame){_work=work;_stage=stage;_nextFrame=nextFrame;}
        public Step GetAwaiter()=>this;
        public bool IsCompleted=>_work==null||!_nextFrame;
        public void GetResult(){if(_work!=null){_work._stage=_stage;_work.Check();}}
        public void OnCompleted(Action continuation)=>UnsafeOnCompleted(continuation);
        public void UnsafeOnCompleted(Action continuation)
        {
            var work=_work??throw new InvalidOperationException("Completed generation step cannot be queued.");
            work.CheckThread();
            work._stage=_stage;
            lock (work._pending) (_nextFrame ? work._nextFrame : work._pending).Enqueue(continuation);
        }
    }
    private static async Task<T> RunDetached<T>(Func<T> calculate, CancellationToken token)
    {
        // Wait outside the thread pool. Cancelling a queued request drops its snapshots
        // even while the previous request is still finishing an indivisible native call.
        await WorkerSlot.WaitAsync(token).ConfigureAwait(false);
        try { return await Task.Run(calculate, token).ConfigureAwait(false); }
        finally { WorkerSlot.Release(); }
    }

    // Only detached managed-data functions may use this entry. Never pass Unity objects or ECS state.
    internal static Task<T> Background<T>(string stage, Func<T> calculate) =>
        Background(stage, _ => calculate());

    internal static async Task<T> Background<T>(string stage, Func<CancellationToken, T> calculate)
    {
        var work=Current;
        if(work==null)return calculate(CancellationToken.None);
        work.Check();
        var token = work._workers.Token;
        var parameters=GenerationParameters.Capture();
        // Acquire before scheduling: cancellation may dispose the parent scope immediately.
        var retained=GenerationParameters.Attach(parameters);
        Task<T> task;
        try
        {
            using(ExecutionContext.SuppressFlow())
                task=RunDetached(() =>
                {
                    _background=true;
                    using var attached=GenerationParameters.Attach(parameters);
                    try { return calculate(token); }
                    finally
                    {
                        _background=false;
                    }
                }, token);
        }
        catch { retained?.Dispose(); throw; }
        // The scheduling lease is released in its original context only after the worker has attached.
        // Keep it through completion, with a private worker-observer for abandoned requests.
        try
        {
            if(!task.IsCompleted)
            {
                var ready=new TaskCompletionSource<bool>();
                Action cancel=()=>ready.TrySetCanceled();
                work._workerWaits.Add(cancel);work._stage=stage;
                try
                {
                    using(ExecutionContext.SuppressFlow())
                    _=task.ContinueWith(completed=>
                    {
                        // Wake the native dispatcher immediately after detached computation.
                        // No native API or request publication runs on the worker.
                        if (!token.IsCancellationRequested)
                            work._context.Post(_=>ready.TrySetResult(true),null);
                    },CancellationToken.None,TaskContinuationOptions.ExecuteSynchronously,TaskScheduler.Default);
                    await ready.Task;
                }
                finally{work._workerWaits.Remove(cancel);}
            }
            work.Check();return task.GetAwaiter().GetResult();
        }
        finally
        {
            if(task.IsCompleted)
            {
                // Cancellation may win between worker completion and native dispatch.
                _ = task.Exception;
                retained?.Dispose();
            }
            else
            {
                // Transfer only the refcount, not a context-bound Lease, to the worker observer.
                var owner=parameters;
                if(owner!=null)lock(owner.Values)owner.Leases++;
                retained?.Dispose();
                using(ExecutionContext.SuppressFlow())
                _=task.ContinueWith(completed =>
                {
                    _=completed.Exception;
                    if(owner!=null)lock(owner.Values){if(--owner.Leases==0){owner.Values.Clear();owner.OmittedProperties=null;owner.Closed=true;}}
                },CancellationToken.None,TaskContinuationOptions.ExecuteSynchronously,TaskScheduler.Default);
            }
        }
    }
    internal static T Synchronous<T>(Func<Task<T>> action)
    {
        var previous=Active.Value;Active.Value=null;
        try{var task=action();if(!task.IsCompleted)throw new InvalidOperationException("Synchronous generation attempted deferred work.");return task.GetAwaiter().GetResult();}
        finally{Active.Value=previous;}
    }
}
