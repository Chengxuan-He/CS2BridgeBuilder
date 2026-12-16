using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Colossal.Logging;

namespace CS2Mods.Shared.Infrastructure;

// The native sink serializes and flushes on the calling thread. Share one
// on-demand consumer across categories. Only managed data crosses this boundary.
internal sealed class QueuedLog
{
    private enum Severity { Info, Warning, Error }

    private sealed class Session
    {
        internal readonly ConcurrentQueue<(QueuedLog Owner, Severity Level, Exception? Cause, string Message)> Pending = new();
        internal int Count, Scheduled, Omitted;
        internal Task? Startup;
        internal Action<ILog, Level, string, Exception?>? Writer;
    }

    private static Session? _session;
    internal static void Start(Task? startup = null, Action<ILog, Level, string, Exception?>? writer = null) =>
        Volatile.Write(ref _session, new Session { Startup = startup, Writer = writer });
    internal static void Stop() => Interlocked.Exchange(ref _session, null);

    internal ILog? Native { get; }
    private readonly Action<string, string>? _notify;

    internal QueuedLog(string name, bool showsErrorsInUI, Action<string, string>? notify = null)
    {
        _notify = notify;
        try { Native = LogManager.GetLogger(name).SetShowsErrorsInUI(showsErrorsInUI); }
        catch (Exception) { /* Logging must not prevent initialization of the host. */ }
    }

    internal void Info(string message) => Post(Severity.Info, null, message);
    internal void Warn(string message) => Post(Severity.Warning, null, message);
    internal void Warn(Exception cause, string message) => Post(Severity.Warning, cause, message);
    internal void Error(string message) => Post(Severity.Error, null, message);
    internal void Error(Exception cause, string message) => Post(Severity.Error, cause, message);

    private void Post(Severity level, Exception? cause, string message)
    {
        var current = Volatile.Read(ref _session);
        if (current == null || Native == null) return;
        // Reserve capacity for real faults when the native sink is slow.
        if (Interlocked.Increment(ref current.Count) > (level == Severity.Info ? 64 : level == Severity.Warning ? 192 : 256))
        {
            Interlocked.Decrement(ref current.Count);
            Interlocked.Increment(ref current.Omitted);
            return;
        }
        current.Pending.Enqueue((this, level, cause, message));
        if (Interlocked.Exchange(ref current.Scheduled, 1) != 0) return;
        try
        {
            if (current.Startup is { IsCompleted: false } startup)
            {
                startup.ContinueWith((_, state) => Drain(state), current, CancellationToken.None,
                    TaskContinuationOptions.None, TaskScheduler.Default);
                return;
            }
            if (ThreadPool.QueueUserWorkItem(Drain, current)) return;
        }
        catch (Exception) { /* A later event can schedule a retry. */ }
        Volatile.Write(ref current.Scheduled, 0);
    }

    private static void Drain(object? state)
    {
        var session = (Session)state!;
        do
        {
            while (session.Pending.TryDequeue(out var item))
            {
                Interlocked.Decrement(ref session.Count);
                if (Volatile.Read(ref _session) != session) return;
                try
                {
                    var sink = item.Owner.Native!;
                    var omitted = Interlocked.Exchange(ref session.Omitted, 0);
                    var message = omitted == 0 ? item.Message
                        : item.Message + $" (log backlog omitted {omitted} records)";
                    if (item.Level != Severity.Error && session.Writer is { } writer)
                    {
                        var level = item.Level == Severity.Warning ? Level.Warn : Level.Info;
                        if (sink.isLevelEnabled(level)) writer(sink, level, message, item.Cause);
                    }
                    else if (item.Level == Severity.Info) sink.Info(message);
                    else if (item.Level == Severity.Warning)
                    {
                        if (item.Cause == null) sink.Warn(message);
                        else sink.Warn(item.Cause, message);
                    }
                    else if (sink.isLevelEnabled(Level.Error))
                    {
                        // Native Error dispatch also touches editor collections and
                        // the crash reporter. Keep those callbacks off this worker.
                        string detail;
                        try { detail = item.Cause?.ToString() ?? ""; }
                        catch (Exception) { detail = item.Cause?.GetType().Name ?? ""; }
                        var text = detail.Length == 0 ? message : message + Environment.NewLine + detail;
                        if (item.Owner._notify is { } notify)
                        {
                            try
                            {
                                Colossal.Core.MainThreadDispatcher.RegisterUpdater(() =>
                                {
                                    if (Volatile.Read(ref _session) != session) return;
                                    try { notify(message, detail); }
                                    catch (Exception) { /* File delivery is independent of the UI. */ }
                                });
                            }
                            catch (Exception) { /* UI dispatch must not prevent the file record. */ }
                        }
                        if (session.Writer is { } errorWriter) errorWriter(sink, Level.Error, text, null);
                        else sink.Internal_WriteStream(null, Level.Error, "[ERROR]  " + text, null, null);
                    }
                }
                catch (Exception) { /* Never feed a failed write back to the logger. */ }
            }
            Volatile.Write(ref session.Scheduled, 0);
        }
        while (!session.Pending.IsEmpty && Interlocked.Exchange(ref session.Scheduled, 1) == 0);
    }
}
