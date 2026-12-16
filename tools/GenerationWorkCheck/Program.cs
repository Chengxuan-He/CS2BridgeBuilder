using System;
using System.Threading;
using System.Threading.Tasks;
using BridgeBuilder.Bridges;
namespace BridgeBuilder { internal static class Mod { internal static readonly LogStub Log = new(); } internal sealed class LogStub { internal readonly System.Collections.Generic.List<string> Messages=new(); internal Exception? LastWarning; internal void Warn(Exception cause, string text) { LastWarning = cause; Messages.Add(text); } internal void Info(string text) { Messages.Add(text);Console.WriteLine(text); } } }
public static class GenerationWorkCheck
{
    private static int _checks;
    private static void Check(bool value,string message) { _checks++; if(!value) throw new Exception(message); }
    public static string Run()
    {
        int thread=Thread.CurrentThread.ManagedThreadId;
        var outside = new SynchronizationContext(); SynchronizationContext.SetSynchronizationContext(outside);
        var context = new AsyncLocal<string?>(); context.Value="outside";
        GenerationParameters.Session? session=null; int progress=0; bool disposed=false;
        var work=new GenerationWork("nested",()=>true);
        async Task Child()
        {
            Check(context.Value=="inside","child context");
            await GenerationWork.Next("child one"); progress++;
            Check(Thread.CurrentThread.ManagedThreadId==thread,"native thread");
            Check(GenerationParameters.Capture()==session,"session resumed");
            Check(context.Value=="inside","resumed context");
            await GenerationWork.Next("child two"); progress++;
        }
        work.Start(async()=>
        {
            using var lease=GenerationParameters.Begin(); session=GenerationParameters.Capture();context.Value="inside";
            try { await GenerationWork.NextFrame("initial external wait"); await Child(); await GenerationWork.Next("parent"); progress++; }
            finally { disposed=true; }
        });
        Check(progress==0&&!work.IsComplete,"initial yield");
        Check(context.Value=="outside"&&GenerationParameters.Capture()==null,"start context leaked");
        for(int i=0;i<20&&!work.IsComplete;i++)
        {
            work.Tick();Check(GenerationWork.Current==null&&GenerationParameters.Capture()==null,"pump leaked scope");
            Check(ReferenceEquals(SynchronizationContext.Current,outside),"pump leaked synchronization context");
        }
        work.Completion!.GetAwaiter().GetResult();Check(progress==3&&disposed&&session!.Closed,"complete disposal");
        foreach(bool failure in new[]{false,true})
        {
            disposed=false;var cancelled=new GenerationWork("cancel",()=>true);
            cancelled.Start(async()=> { using var lease=GenerationParameters.Begin();session=GenerationParameters.Capture();
                try { await GenerationWork.NextFrame("before failure"); if(failure)throw new InvalidOperationException("injected"); await Child(); }
                finally{disposed=true;} });
            if(failure)cancelled.Tick();else cancelled.Cancel();
            for(int i=0;i<20&&!cancelled.IsComplete;i++)cancelled.Tick();
            Check(cancelled.IsComplete&&disposed&&session!.Closed,"cancel/fault cleanup");
            try{cancelled.Completion!.GetAwaiter().GetResult();throw new Exception("Expected failure");}
            catch(OperationCanceledException) { Check(!failure,"wrong cancellation"); }
            catch(InvalidOperationException) { Check(failure,"wrong fault"); }
            Check(GenerationParameters.Capture()==null&&context.Value=="outside","failure context leaked");
        }
        bool valid=true, published=false; disposed=false;
        var stale=new GenerationWork("stale revision",()=>valid);
        stale.Start(async()=>{try{await GenerationWork.NextFrame("stale output");published=true;}finally{disposed=true;}});
        valid=false;stale.Tick();Check(stale.IsComplete&&disposed&&!published,"stale selection published");
        try{stale.Completion!.GetAwaiter().GetResult();throw new Exception("Expected stale cancellation");}catch(OperationCanceledException){}
        var fresh=new GenerationWork("new revision",()=>true);
        fresh.Start(async()=>{await GenerationWork.NextFrame("new output");published=true;});
        stale.Cancel();Check(!published&&!fresh.IsComplete,"old cancellation changed new request");
        fresh.Tick();fresh.Completion!.GetAwaiter().GetResult();Check(published,"new request blocked by old cancellation");
        int sync=GenerationWork.Synchronous(async()=>{await GenerationWork.Next("sync");return 42;});
        Check(sync==42,"sync wrapper");
        // Task continuations posted from a worker must enter the explicit pump, never execute native work there.
        var signal=new TaskCompletionSource<bool>();var posted=new GenerationWork("posted",()=>true);int resumed=0;
        posted.Start(async()=>{await signal.Task;Check(Thread.CurrentThread.ManagedThreadId==thread,"posted thread");resumed++;});
        Task.Run(()=>signal.SetResult(true)).GetAwaiter().GetResult();
        Check(resumed==0,"worker bypassed pump");posted.Tick();posted.Completion!.GetAwaiter().GetResult();Check(resumed==1,"posted resume");
        // Ready continuations share one budget, but polling is explicitly next-frame.
        int ready=0;var readyWork=new GenerationWork("ready budget",()=>true);
        readyWork.Start(async()=>{for(int i=0;i<4;i++){await GenerationWork.Next("ready");ready++;}});
        readyWork.Tick();Check(ready==4&&readyWork.IsComplete,"ready work needlessly spread across frames");
        int polled=0;var polling=new GenerationWork("next frame",()=>true);
        polling.Start(async()=>{for(int i=0;i<3;i++){await GenerationWork.NextFrame("poll");polled++;}});
        polling.Tick();Check(polled==1,"busy polled in same frame");polling.Tick();Check(polled==2,"poll cadence");polling.Tick();Check(polled==3,"poll completion");
        int budgetSteps=0;var budget=new GenerationWork("aggregate budget",()=>true);
        budget.Start(async()=>{for(int i=0;i<10;i++){await GenerationWork.Next("cost");Thread.Sleep(3);budgetSteps++;}});
        Check(budgetSteps==10 && budget.IsComplete,"ready generation artificially split over frames");
        foreach(bool fault in new[]{false,true})
        {
            using var entered=new ManualResetEventSlim();using var release=new ManualResetEventSlim();using var finished=new ManualResetEventSlim();
            var inputArray=new int[]{3,5,7};int observedSum=0;
            GenerationParameters.Session? workerSession=null;int workerThread=0;bool isolated=false,publishedWorker=false;
            var background=new GenerationWork("background cancellation",()=>true);
            background.Start(async()=>{using var scope=GenerationParameters.Begin();workerSession=GenerationParameters.Capture();
                GenerationParameters.Get("data",()=>new int[]{1,2,3});
                await GenerationWork.Background("detached",()=>{workerThread=Thread.CurrentThread.ManagedThreadId;
                    isolated=GenerationWork.Current==null&&SynchronizationContext.Current==null&&context.Value==null&&GenerationWork.IsBackground;
                    entered.Set();release.Wait();try {observedSum=inputArray[0]+inputArray[1]+inputArray[2];if(fault)throw new InvalidOperationException("worker injected");return 7;}finally{finished.Set();}});
                publishedWorker=true;});
            Check(entered.Wait(5000),"worker not scheduled");
            background.Cancel();Check(background.IsComplete&&!publishedWorker,"cancel waited for worker or published result");
            Check(workerSession!=null&&!workerSession.Closed&&workerSession.Values.Count==1,"worker input released early");
            Check(workerThread!=thread&&isolated,"worker inherited native scope/context");
            release.Set();Check(finished.Wait(5000),"worker did not finish");
            // No further Tick: context-free observer must release the abandoned session itself.
            var deadline=DateTime.UtcNow.AddSeconds(5);while(!workerSession!.Closed&&DateTime.UtcNow<deadline)Thread.Sleep(1);
            Check(workerSession.Closed&&workerSession.Values.Count==0,"abandoned worker scope leaked");
            Check(observedSum==15&&inputArray[0]==3,"cancel changed detached input arrays");
            try{background.Completion!.GetAwaiter().GetResult();throw new Exception("Expected cancellation");}catch(OperationCanceledException){}
        }
        int workerResult=0;var successful=new GenerationWork("background success",()=>true);
        successful.Start(async()=>{using var scope=GenerationParameters.Begin();workerResult=await GenerationWork.Background("sum",()=>42);
            Check(Thread.CurrentThread.ManagedThreadId==thread,"worker result published off main thread");});
        var until=DateTime.UtcNow.AddSeconds(5);while(!successful.IsComplete&&DateTime.UtcNow<until){successful.Tick();Thread.Sleep(1);}
        successful.Completion!.GetAwaiter().GetResult();Check(workerResult==42,"worker result lost");
        var logs = BridgeBuilder.Mod.Log.Messages;
        Check(logs.Count == 0, "normal preview scheduling must be silent");
        // Batched dependent stages keep native publication out of the worker and retain stable order.
        int[]? batchOutput=null;int dispatches=0;var batched=new GenerationWork("batched snapshots",()=>true);
        var snapshots=new[]{new[]{3,1},new[]{9,2},new[]{4,7}};
        batched.Start(async()=>{
            batchOutput=await GenerationWork.Background("decode and expand",()=>{
                Interlocked.Increment(ref dispatches);
                Check(Thread.CurrentThread.ManagedThreadId!=thread,"batch calculated on native thread");
                var output=new int[6];int index=0;
                foreach(var snapshot in snapshots)foreach(var value in snapshot)output[index++]=value*2+1;
                return output;
            });
            Check(Thread.CurrentThread.ManagedThreadId==thread,"batch publication off native thread");
        });
        var batchDeadline=DateTime.UtcNow.AddSeconds(5);
        while(!batched.IsComplete&&DateTime.UtcNow<batchDeadline){batched.Tick();Thread.Sleep(1);}
        batched.Completion!.GetAwaiter().GetResult();
        Check(dispatches==1&&batchOutput!=null&&string.Join(",",batchOutput)=="7,3,19,5,9,15","batch ordering or dispatch count changed");
        // Engine context dispatch resumes native work without a GenerationWork.Tick.
        var host = new NativeDispatchContext(); SynchronizationContext.SetSynchronizationContext(host);
        var inlineDispatch = new GenerationWork("completion during registration", () => true);
        SynchronizationContext? pump = null;
        var inlinePosted = false;
        inlineDispatch.Start(async () =>
        {
            pump = SynchronizationContext.Current;
            await GenerationWork.NextFrame("external wait");
        });
        using (ExecutionContext.SuppressFlow()) pump!.Post(_ => inlinePosted = true, null);
        host.Drain();
        Check(inlinePosted && !ExecutionContext.IsFlowSuppressed(), "inline completion stranded a native dispatch");
        inlineDispatch.Tick();
        inlineDispatch.Completion!.GetAwaiter().GetResult();
        var continuous = new GenerationWork("host-dispatch",()=>true);
        using(var workerReady=new ManualResetEventSlim())
        {
            int nativeSteps=0;
            continuous.Start(async()=>{
                var value=await GenerationWork.Background("continuous pipeline",()=>{
                    int total=0;
                    for(int i=0;i<100;i++)total+=i;
                    workerReady.Set();return total;
                });
                Check(Thread.CurrentThread.ManagedThreadId==thread,"host dispatched native work on worker");
                Check(value==4950,"continuous worker result");
                for(int i=0;i<8;i++){await GenerationWork.Next("native stage");nativeSteps++;}
            });
            Check(workerReady.Wait(5000),"continuous worker never ran");
            var limit=DateTime.UtcNow.AddSeconds(5);
            while(!continuous.IsComplete&&DateTime.UtcNow<limit){host.Drain();Thread.Sleep(1);}
            continuous.Completion!.GetAwaiter().GetResult();
            Check(nativeSteps==8,"native dispatch required per-frame pumping");
        }
        using(var enteredHost=new ManualResetEventSlim())
        using(var releaseHost=new ManualResetEventSlim())
        using(var finishedHost=new ManualResetEventSlim())
        {
            bool staleNative=false;
            var cancelledHost=new GenerationWork("cancel host callback",()=>true);
            cancelledHost.Start(async()=>{
                await GenerationWork.Background("pending host worker",()=>{
                    enteredHost.Set();releaseHost.Wait();finishedHost.Set();return 7;
                });
                staleNative=true;
            });
            Check(enteredHost.Wait(5000),"host cancel worker not started");
            cancelledHost.Cancel();
            Check(cancelledHost.IsComplete&&!staleNative,"host cancellation waited for worker");
            releaseHost.Set();Check(finishedHost.Wait(5000),"host abandoned worker not finished");
            for(int i=0;i<10;i++){host.Drain();Thread.Sleep(1);}
            Check(!staleNative,"late host callback published cancelled work");
            try{cancelledHost.Completion!.GetAwaiter().GetResult();throw new Exception("Expected host cancellation");}
            catch(OperationCanceledException){}
        }
        SynchronizationContext.SetSynchronizationContext(outside);
        var stages=new GenerationStageCache();var immutableInput=new object();int executions=0;
        var pending=new TaskCompletionSource<int>();
        Task<int> Create(){executions++;return pending.Task;}
        var first=stages.Get("decode",new object[]{immutableInput,7},Create);
        var second=stages.Get("decode",new object[]{immutableInput,7},Create);
        var third=stages.Get("decode",new object[]{immutableInput,7},Create);
        Check(ReferenceEquals(first,second)&&ReferenceEquals(second,third)&&executions==1,"three LODs duplicated in-flight stage");
        pending.SetResult(123);
        Check(first.Result==123&&executions==1,"stage result/accounting missing");
        var distinct=stages.Get("decode",new object[]{new object(),7},()=>Task.FromResult(++executions));
        Check(distinct.Result==2,"distinct source incorrectly reused");
        var failed=stages.Get<int>("failure",new object[]{immutableInput},()=>throw new InvalidOperationException("injected stage"));
        Check(failed.IsFaulted,"failure stage published success");_ = failed.Exception;
        stages.Clear();
        Check(stages.Get("decode",new object[]{immutableInput,7},()=>Task.FromResult(++executions)).Result==3,"cleared request retained stage");
        SynchronizationContext.SetSynchronizationContext(null);
        // A cancelled worker still owns its input lease and the only worker slot until
        // its indivisible call returns. Superseded waiters must neither run nor leak.
        using (var entered = new ManualResetEventSlim())
        using (var release = new ManualResetEventSlim())
        {
            int staleRuns = 0, latestRuns = 0;
            bool notified = false;
            var old = new GenerationWork("previous selection", () => true);
            old.Start(async () => await GenerationWork.Background("hold", token =>
            {
                using var callback = token.Register(() =>
                {
                    notified = true;
                    throw new InvalidOperationException("Injected callback failure");
                });
                entered.Set();
                release.Wait();
                token.ThrowIfCancellationRequested();
                return 1;
            }));
            Check(entered.Wait(5000), "first worker not admitted");
            old.Cancel();
            Check(notified && old.IsComplete, "a throwing cancellation callback stranded a worker wait");
            Check(BridgeBuilder.Mod.Log.LastWarning?.InnerException?.Message == "Injected callback failure" && logs[logs.Count-1].Contains("request=previous selection;"), "warning lost callback cause or request");
            var sessions = new System.Collections.Generic.List<GenerationParameters.Session>();
            var latest = new GenerationWork("current selection", () => true);
            try
            {
                for (int index = 0; index < 64; index++)
                {
                    var queued = new GenerationWork("obsolete selection", () => true);
                    queued.Start(async () =>
                    {
                        using var scope = GenerationParameters.Begin();
                        sessions.Add(GenerationParameters.Capture()!);
                        await GenerationWork.Background("waiting", () => Interlocked.Increment(ref staleRuns));
                    });
                    queued.Cancel();
                    Check(queued.IsComplete && queued.Completion!.IsCanceled, "queued cancellation was not immediate");
                }
                latest.Start(async () => await GenerationWork.Background("current", () => Interlocked.Increment(ref latestRuns)));
                Check(SpinWait.SpinUntil(() => sessions.TrueForAll(s => {lock(s.Values)return s.Closed;}), 5000),
                    "cancelled waiters retained input sessions behind an unfinished worker");
                Check(staleRuns == 0 && latestRuns == 0, "concurrent detached previews");
            }
            finally { release.Set(); }
            var deadline = DateTime.UtcNow.AddSeconds(5);
            while(!latest.IsComplete && DateTime.UtcNow < deadline){ latest.Tick(); Thread.Sleep(1); }
            Check(latest.IsComplete, "worker slot not returned");
            latest.Completion!.GetAwaiter().GetResult();
            Check(staleRuns == 0 && latestRuns == 1, "obsolete worker displaced the new selection");
        }
        foreach(bool cancel in new[]{false,true})
        {
            using var entered=new ManualResetEventSlim();using var release=new ManualResetEventSlim();using var finished=new ManualResetEventSlim();
            var framingPending=new System.Collections.Generic.List<BridgeBuilder.Runtime.BridgePreviewFraming.Contribution>();
            bool framingPublished=false;int measured=0,workerThread=0;
            for(int index=0;index<84;index++)
            {
                int snapshot=index;
                framingPending.Add(new BridgeBuilder.Runtime.BridgePreviewFraming.Contribution(_=>{
                    workerThread=Thread.CurrentThread.ManagedThreadId;
                    if(snapshot==0){entered.Set();release.Wait();}
                    measured++;return new UnityEngine.Bounds(new UnityEngine.Vector3(snapshot,0,0),UnityEngine.Vector3.zero);
                }));
            }
            var batchWork=new GenerationWork("framing request batch",()=>true);
            batchWork.Start(async()=>{
                var detached=framingPending.ToArray();framingPending.Clear();
                var result=await GenerationWork.Background("preview visible framing batch",token=>{
                    try{return BridgeBuilder.Runtime.BridgePreviewFraming.MeasureBatch(detached,token);}finally{finished.Set();}
                });
                Check(Thread.CurrentThread.ManagedThreadId==thread,"framing framingPublished on worker");
                Check(result.min.x==0&&result.max.x==83,"framing batch lost contribution");framingPublished=true;
            });
            Check(entered.Wait(5000),"framing batch not started");
            Check(framingPending.Count==0,"framing inputs not transferred");
            if(cancel){batchWork.Cancel();Check(batchWork.IsComplete&&!framingPublished,"framing cancel framingPublished or waited");}
            framingPending.Clear(); // Native draw owner can be disposed while detached computation is framingPending.
            release.Set();Check(finished.Wait(5000),"framing batch did not finish");
            var deadline=DateTime.UtcNow.AddSeconds(5);
            while(!batchWork.IsComplete&&DateTime.UtcNow<deadline){batchWork.Tick();Thread.Sleep(1);}
            Check(workerThread!=thread&&measured==(cancel?1:84),"framing batch ignored cancellation or lost detached input");
            if(cancel){batchWork.Tick();Check(!framingPublished,"obsolete framing result framingPublished");}
            else{batchWork.Completion!.GetAwaiter().GetResult();Check(framingPublished,"framing result not framingPublished");
                Check(!logs.Exists(line => line.Contains("scheduling:")), "unexpected preview scheduling log");}
        }
        return "PASS GenerationWork checks="+_checks+" runtime="+Environment.Version;
    }
}
internal sealed class NativeDispatchContext : SynchronizationContext
{
    private readonly System.Collections.Concurrent.ConcurrentQueue<(SendOrPostCallback Callback,object? State)> _queue=new();
    public override void Post(SendOrPostCallback callback,object? state)=>_queue.Enqueue((callback,state));
    internal void Drain(){while(_queue.TryDequeue(out var item))item.Callback(item.State);}
}
