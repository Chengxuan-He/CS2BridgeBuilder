using BridgeBuilder.Runtime;
using Colossal.Core;
using Colossal.Logging;
using CS2Mods.Shared.Infrastructure;
using System.Reflection;

var main = Environment.CurrentManagedThreadId;
var timeout = TimeSpan.FromSeconds(10);
var tests = new (string Name, Action Run)[]
{
    (nameof(StartupRotation), StartupRotation),
    (nameof(SeverityAndDispatch), SeverityAndDispatch),
    (nameof(ConcurrentProducers), ConcurrentProducers),
    (nameof(SlowSink), SlowSink),
    (nameof(SinkFailures), SinkFailures),
    (nameof(FormatterFailure), FormatterFailure),
    (nameof(DispatcherFailure), DispatcherFailure),
    (nameof(Restart), Restart)
};
foreach (var test in tests)
{
    QueuedLog.Start();
    try
    {
        test.Run();
        WaitIdle();
        Check(MainThreadDispatcher.Idle, "Undelivered UI callback");
        Console.WriteLine($"PASS {test.Name}");
    }
    catch (Exception e)
    {
        Console.Error.WriteLine($"FAIL {test.Name} {e.Message}");
        Environment.ExitCode = 1;
    }
    finally { QueuedLog.Stop(); MainThreadDispatcher.Pump(); }
}

static void Check(bool result, string failure)
{
    if (!result) throw new InvalidOperationException(failure);
}

void WaitIdle()
{
    // Observe idle scheduling without putting a test hook or a flush barrier in the mod.
    const BindingFlags fields = BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    var session = typeof(QueuedLog).GetField("_session", fields)!.GetValue(null)!;
    var pending = (System.Collections.ICollection)session.GetType().GetField("Pending", fields)!.GetValue(session)!;
    var count = session.GetType().GetField("Count", fields)!;
    var scheduled = session.GetType().GetField("Scheduled", fields)!;
    Check(SpinWait.SpinUntil(() => (int)scheduled.GetValue(session)! == 0 &&
        (int)count.GetValue(session)! == 0 && pending.Count == 0, timeout), "Queue did not return to idle");
}

void StartupRotation()
{
    var root = Path.Combine(Path.GetTempPath(), "BridgeLogs-" + Guid.NewGuid());
    var logs = Directory.CreateDirectory(Path.Combine(root, "Logs")).FullName;
    var channels = new[] { "BridgeBuilder", "BridgeBuilder.SelfCheck", "BridgeBuilder.Deletion",
        "BridgeBuilder.Deletion.Shutdown", "BridgeBuilder.LoggingFallback" };
    string FileName(string channel, bool previous = false) =>
        Path.Combine(logs, channel + (previous ? "-prev.log" : ".log"));
    try
    {
        var large = new string('X', 2 * 1024 * 1024);
        foreach (var channel in channels)
        {
            File.WriteAllText(FileName(channel), channel + large);
            if (channel != channels[0]) File.WriteAllText(FileName(channel, true), "old");
        }
        File.WriteAllText(FileName("Player"), "unrelated");
        var first = BridgeLogRotation.Start(root);
        Check(first.Wait(timeout) && BridgeLogRotation.Ready, "rotation unfinished");
        foreach (var channel in channels)
            Check(!File.Exists(FileName(channel)) && File.ReadAllText(FileName(channel, true)) == channel + large,
                "missing or truncated previous log " + channel);
        File.WriteAllText(FileName(channels[0]), "current");
        Check(ReferenceEquals(first, BridgeLogRotation.Start(root)) &&
            File.ReadAllText(FileName(channels[0])) == "current", "reload rotated again");

        // Simulate the next process with a fresh domain marker.
        AppDomain.CurrentDomain.SetData("BridgeBuilder.StartupLogRotation", null);
        File.WriteAllText(FileName(channels[3]), "keep");
        File.Delete(FileName(channels[3], true));
        Directory.CreateDirectory(FileName(channels[3], true));
        Check(BridgeLogRotation.Start(root).Wait(timeout), "second rotation unfinished");
        Check(File.ReadAllText(FileName(channels[3])) == "keep" &&
            File.ReadAllText(FileName(channels[0], true)) == "current" &&
            File.ReadAllText(FileName(channels[1], true)) == channels[1] + large &&
            File.ReadAllText(FileName("Player")) == "unrelated", "failed channel isolation or missing current");

        var start = new TaskCompletionSource<bool>();
        QueuedLog.Start(start.Task);
        var log = new QueuedLog("startup", false);
        var sink = (Sink)log.Native!;
        log.Info("first");
        log.Info("second");
        Check(sink.Attempts == 0, "log dispatched before rotation");
        start.SetResult(true);
        WaitIdle();
        Check(sink.Writes.Select(x => x.Text).SequenceEqual(new[] { "first", "second" }), "startup ordering");
    }
    finally { Directory.Delete(root, true); }
}

void SeverityAndDispatch()
{
    var notifications = new List<(string Text, string Detail, int Thread)>();
    var log = new QueuedLog("visible", true, (t, d) => notifications.Add((t, d, Environment.CurrentManagedThreadId)));
    var sink = (Sink)log.Native!;
    var cause = new IOException("source failure", new UnauthorizedAccessException("nested failure"));
    const string text = "bridge {0} Ω";
    WaitIdle();
    Check(sink.Attempts == 0 && MainThreadDispatcher.Idle, "Idle work");
    log.Info(text);
    log.Warn(cause, "warning");
    log.Error(cause, text);
    WaitIdle();
    var entries = sink.Writes.ToArray();
    Check(entries.Length == 3 && entries.All(e => e.ThreadId != main), "Synchronous or missing delivery");
    Check(entries[0] is { Level: Level.Info, Text: text } &&
        entries[1] is { Level: Level.Warn, Text: "warning" } && entries[1].Cause == cause, "Info or warning changed");
    Check(entries[2].Level == Level.Error && entries[2].Text.StartsWith("[ERROR]") &&
        entries[2].Text.Contains(text) && entries[2].Text.Contains(cause.ToString()), "Error detail lost");
    Check(sink.ShowsUI && notifications.Count == 0, "Direct notification on the worker");
    MainThreadDispatcher.Pump();
    Check(notifications.SequenceEqual([(text, cause.ToString(), main)]), "Missing or duplicate error notification");
    sink.Enabled = false;
    log.Error("disabled");
    WaitIdle();
    Check(sink.Attempts == 3 && MainThreadDispatcher.Idle, "Ignored native log level");
}

void ConcurrentProducers()
{
    var logs = new[] { new QueuedLog("first", false), new QueuedLog("second", false) };
    int active = 0, overlaps = 0;
    foreach (var log in logs)
        ((Sink)log.Native!).BeforeWrite = _ =>
        {
            if (Interlocked.Increment(ref active) != 1) Interlocked.Increment(ref overlaps);
            Thread.Yield();
            Interlocked.Decrement(ref active);
        };
    // Stay below the smallest queue limit in each wave, including on a single-core host.
    for (int wave = 0; wave < 32; ++wave)
    {
        Parallel.For(0, 64, i => logs[i % 2].Info($"{wave}/{i}"));
        WaitIdle();
    }
    for (int i = 0; i < logs.Length; ++i)
    {
        var sink = (Sink)logs[i].Native!;
        var expected = from wave in Enumerable.Range(0, 32)
                       from item in Enumerable.Range(0, 32) select $"{wave}/{2 * item + i}";
        Check(sink.Writes.Count == 1024 && expected.ToHashSet().SetEquals(sink.Writes.Select(e => e.Text)),
            "Dropped, duplicated, or misrouted entry");
    }
    Check(overlaps == 0, "Concurrent native writes across categories");
}

void WithBlockedSink(QueuedLog log, Action whileBlocked)
{
    var sink = (Sink)log.Native!;
    using var entered = new ManualResetEventSlim();
    using var release = new ManualResetEventSlim();
    using var left = new ManualResetEventSlim();
    bool timedOut = false;
    sink.BeforeWrite = e =>
    {
        if (e.Text != "block") return;
        entered.Set();
        timedOut = !release.Wait(timeout);
        left.Set();
    };
    try
    {
        log.Info("block");
        Check(entered.Wait(timeout), "Worker did not reach the sink");
        whileBlocked();
    }
    finally
    {
        release.Set();
        Check(left.Wait(timeout) && !timedOut, "Producer or shutdown waited for the blocked sink");
        Check(SpinWait.SpinUntil(() => sink.Writes.Any(e => e.Text == "block"), timeout), "In-flight write stalled");
    }
}

void SlowSink()
{
    var log = new QueuedLog("pressure", false);
    var sink = (Sink)log.Native!;
    WithBlockedSink(log, () =>
    {
        for (int i = 0; i < 4096; ++i) log.Info($"info {i}");
        for (int i = 0; i < 4096; ++i) log.Warn($"warning {i}");
        for (int i = 0; i < 128; ++i) log.Error($"fault {i}");
        Check(sink.Attempts == 1, "Backlog bypassed the blocked worker");
    });
    WaitIdle();
    var entries = sink.Writes.Skip(1).ToArray();
    Console.WriteLine("Delivered under pressure " + string.Join(", ", entries.GroupBy(e => e.Level)
        .Select(g => $"{g.Key} {g.Count()}")));
    Check(entries.Length == 256 && entries.Count(e => e.Level == Level.Info) == 64 &&
        entries.Count(e => e.Level == Level.Warn) == 128, "Backlog limits or error reservation");
    Check(entries.Where(e => e.Level == Level.Error).Select(e => e.Text).SequenceEqual(
        Enumerable.Range(0, 64).Select(i => $"[ERROR]  fault {i}")), "Reserved errors lost or reordered");
    Check(entries.Count(e => e.Text.Contains("omitted 8064 records")) == 1, "Suppression count");
    log.Info("recovered");
    WaitIdle();
    Check(!sink.ShowsUI && sink.Writes.Last().Text == "recovered", "Queue did not recover");
}

void SinkFailures()
{
    var failed = new QueuedLog("unavailable", true);
    failed.Error("logger unavailable");
    Check(failed.Native == null, "Logger initialization failure escaped");
    var notified = 0;
    var log = new QueuedLog("faults", true, (_, _) =>
    {
        notified++;
        throw new IOException("UI callback failed");
    });
    var sink = (Sink)log.Native!;
    sink.BeforeWrite = e => { if (e.Text.Contains("sink failure")) throw new IOException("Cannot write"); };
    log.Warn("sink failure");
    log.Error("sink failure");
    log.Info("next");
    WaitIdle();
    MainThreadDispatcher.Pump();
    Check(sink.Attempts == 3 && sink.Writes.Single().Text == "next", "Recursive sink failure");
    Check(notified == 1, "Sink failure prevented the UI notification");
}

void DispatcherFailure()
{
    var notices = new List<string>();
    var log = new QueuedLog("dispatcher", true, (message, _) => notices.Add(message));
    var sink = (Sink)log.Native!;
    MainThreadDispatcher.Unavailable = true;
    try
    {
        log.Error("dispatcher unavailable");
        WaitIdle();
        Check(sink.Writes.TryPeek(out var entry) && entry.Level == Level.Error &&
            entry.Text.Contains("dispatcher unavailable"), "Dispatch failure prevented file logging");
    }
    finally { MainThreadDispatcher.Unavailable = false; }
    log.Error("dispatcher restored");
    WaitIdle();
    MainThreadDispatcher.Pump();
    Check(notices.SequenceEqual(["dispatcher restored"]) && sink.Writes.Count == 2, "Dispatcher did not recover");
}

void FormatterFailure()
{
    (string, string) notice = default;
    var log = new QueuedLog("formatter", true, (message, detail) => notice = (message, detail));
    var sink = (Sink)log.Native!;
    log.Error(new Unprintable(), "formatting failed");
    WaitIdle();
    MainThreadDispatcher.Pump();
    Check(notice == ("formatting failed", nameof(Unprintable)), "Exception.ToString lost the original notification");
    var last = sink.Writes.Single();
    Check(last.Level == Level.Error && last.Text.Contains("formatting failed") &&
        last.Text.Contains(nameof(Unprintable)), "Exception.ToString lost the original error");
}

void Restart()
{
    var notices = new List<string>();
    var log = new QueuedLog("sessions", true, (message, _) => notices.Add(message));
    var sink = (Sink)log.Native!;
    log.Error("old callback");
    WaitIdle();
    Check(!MainThreadDispatcher.Idle, "Missing pre-stop callback");
    WithBlockedSink(log, () =>
    {
        log.Error("pending at stop");
        QueuedLog.Stop();
        log.Error("after stop");
        QueuedLog.Start();
        MainThreadDispatcher.Pump();
        Check(notices.Count == 0, "Old callback leaked into a new session");
    });
    for (int i = 0; i < 20; ++i)
    {
        log.Error($"session {i}");
        WaitIdle();
        MainThreadDispatcher.Pump();
        QueuedLog.Stop();
        QueuedLog.Start();
    }
    Check(notices.SequenceEqual(Enumerable.Range(0, 20).Select(i => $"session {i}")), "Stale or missed UI work");
    Check(sink.Writes.Count == 22 && sink.Writes.All(e => !e.Text.Contains("stop")), "Stopped queue was replayed");
}

sealed class Unprintable : Exception
{
    public override string ToString() => throw new InvalidOperationException("Broken exception formatter");
}
