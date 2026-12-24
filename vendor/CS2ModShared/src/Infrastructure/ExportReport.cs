using System;
using System.Collections.Generic;
using System.IO;
using System.Diagnostics;
using System.Threading;

namespace CS2Mods.Shared.Infrastructure;

internal sealed class ExportReport
{
    // Collect representative results at their source. A long series of
    // warnings must never displace the first actual failure or its owner.
    private const int IssueLimit = 4;
    private int _failureSamples, _warningSamples;
    private HashSet<(bool Failure, string Entry)>? _seen;
    private string _failures = "", _warnings = "";
    private string? _exported, _skipped, _removed, _note;
    private readonly bool _logIssues;

    // Hosts can keep a file report without surfacing generation diagnostics in-game.
    internal ExportReport(bool logIssues = true) => _logIssues = logIssues;

    // Only creation opts in. Keep scalar timestamps and references to existing IDs.
    private string? _style, _upper, _lower, _owner, _phase, _failurePhase, _warningPhase, _slowPhase;
    private bool _opposite, _build;
    private long _phaseStart, _slowTicks;
    internal Exception? FailureCause { get; private set; }
    internal string DiagnosticContext { get; private set; } = "";

    internal void BeginCreation(string style, string upper, string lower, bool opposite, bool build)
    {
        _style = style;
        _upper = upper;
        _lower = lower;
        _opposite = opposite;
        _build = build;
        _phase = "setup";
        _phaseStart = Stopwatch.GetTimestamp();
    }

    internal void Stage(string? next, string? owner = null)
    {
        if (_phase == null) return;
        long now = Stopwatch.GetTimestamp();
        long ticks = now - _phaseStart;
        if (ticks >= 2L * Stopwatch.Frequency && ticks > _slowTicks)
        {
            _slowPhase = _phase;
            _slowTicks = ticks;
        }
        _owner ??= owner;
        _phase = next;
        _phaseStart = now;
    }

    internal void EndCreation()
    {
        if (_phase == null) return;
        var last = _phase;
        Stage(null);
        if (_slowPhase == null && FailureDetails.Length == 0 && FileError == null) return;
        DiagnosticContext = $"owner={_owner ?? "(unassigned)"}; style={Brief(_style, 96)}; upper={Brief(_upper, 160)}; "
            + $"lower={(string.IsNullOrEmpty(_lower) ? "(none)" : Brief(_lower, 160))}; opposite={_opposite}; build={_build}";
        if (FailureDetails.Length != 0 || FileError != null)
            DiagnosticContext += $"; stage={_failurePhase ?? _warningPhase ?? last}";
        if (_slowPhase != null)
            DiagnosticContext += $"; slowPhase={_slowPhase}; wallMs={_slowTicks * 1000.0 / Stopwatch.Frequency:F0}";
    }

    internal Exception? FileError { get; private set; }
    internal bool FileWarningShown { get; set; }

    internal static Exception? FileFailure(Exception? cause) => Classify(cause, out _);

    private static Exception? Classify(Exception? cause, out Exception? firstCause)
    {
        firstCause = null;
        // Inspect causes before the wrapper type. In particular a decoder can wrap
        // a genuine stream failure, and an access wrapper can hide a business error.
        Stack<(AggregateException Group, int Index)>? pending = null;
        while (cause != null)
        {
            var innerCause = cause.InnerException;
            if (cause is AggregateException aggregate)
            {
                // Classify for the player warning without flattening or recursing
                // through arbitrarily nested task exceptions.
                if (aggregate.InnerExceptions.Count > 1) (pending ??= new()).Push((aggregate, 1));
            }
            else if (innerCause == null || innerCause is System.ComponentModel.Win32Exception
                || (cause is UnauthorizedAccessException && innerCause is System.Security.SecurityException))
            {
                firstCause ??= cause;
                // A general security exception says nothing about the resource involved.
                // Only explicit file operations can identify a file security denial.
                if (cause is System.Security.SecurityException && cause.Data.Contains("CS2Mods.Shared.FilePermission")) return cause;
                if (cause is not (InvalidDataException or EndOfStreamException or FileLoadException)
                    && cause is (IOException or UnauthorizedAccessException)) return cause;
                innerCause = null;
            }
            cause = innerCause;
            if (cause == null && pending is { Count: > 0 })
            {
                var (group, index) = pending.Pop();
                cause = group.InnerExceptions[index];
                if (index + 1 < group.InnerExceptions.Count) pending.Push((group, index + 1));
            }
        }
        return null;
    }

    internal void Observe(Exception cause)
    {
        if (!_logIssues) FailureCause ??= cause;
        FileError ??= FileFailure(cause);
    }

    internal int ExportedRoads { get; private set; }
    internal int SkippedRoads { get; private set; }
    internal int FailedRoads { get; private set; }
    internal int RemovedRoads { get; private set; }
    internal int RemovedDependencies { get; private set; }
    internal int SavedDependencies { get; set; }
    internal string FailureDetails { get; private set; } = "";

    internal void Exported(string name)
    {
        ExportedRoads++;
        _exported ??= $"[OK] {Brief(name)}\n";
    }

    internal void Skipped(string name, string reason)
    {
        SkippedRoads++;
        _skipped ??= $"[SKIP] {Brief(name, 120)}: {Brief(reason)}\n";
    }

    /// <summary>
    /// Retain failures and their counter in the report. Hosts may opt out of game-log output.
    /// </summary>
    internal void Failed(string name, Exception exception)
    {
        bool hadFileError = FileError != null;
        Exception? firstCause = null;
        FileError ??= Classify(exception, out firstCause);
        if (!_logIssues)
        {
            FailureCause ??= exception;
            _failurePhase ??= _phase;
        }
        FailedRoads++;
        bool firstFileError = !hadFileError && FileError != null;
        if (_failureSamples >= IssueLimit && FailedRoads != 1 && !firstFileError) return;
        var detail = Reason(exception, firstFileError ? FileError : firstCause);
        RecordIssue($"{(_logIssues ? "[FAIL]" : "[WARN]")} {Brief(name, 120)}: {detail}", true);
    }

    internal void Removed(string name)
    {
        RemovedRoads++;
        _removed ??= $"[DEL] {Brief(name)}\n";
    }

    internal void Warning(string message)
    {
        if (_warningSamples < IssueLimit) RecordIssue("[WARN] " + Brief(message), false);
    }

    /// <summary>
    /// Record a defect without changing failure counters. Logging follows the host's policy.
    /// </summary>
    internal void Defect(string message)
    {
        if (_failureSamples < IssueLimit) RecordIssue((_logIssues ? "[ERROR] " : "[WARN] ") + Brief(message), true);
    }

    /// <summary>A fact about the result, not a problem. Carries no counter.</summary>
    internal void Note(string message) => _note ??= "[INFO] " + Brief(message) + "\n";

    private static string Brief(string? value, int limit = 320)
    {
        if (string.IsNullOrEmpty(value)) return "(unspecified)";
        if (value.Length > limit)
            value = value.Substring(0, limit / 2) + "…" + value.Substring(value.Length - limit / 2);
        return value.Replace('\n', ' ').Replace('\r', ' ');
    }

    internal static string Reason(Exception error, Exception? origin = null)
    {
        // AggregateException.Message expands the entire list of nested errors.
        // Reuse the cause observed during classification instead.
        try
        {
            var cause = origin ?? error.InnerException;
            if (error is AggregateException && cause != null) error = cause;
            if (error is AggregateException) return nameof(AggregateException);
            var reason = error.GetType().Name + ": " + Brief(error.Message);
            if (cause != null && cause != error && cause is not AggregateException)
                reason += " (" + cause.GetType().Name + ": " + Brief(cause.Message, 160) + ")";
            return reason;
        }
        catch (Exception) { return error.GetType().Name + " (message unavailable)"; }
    }

    private void RecordIssue(string entry, bool failure)
    {
        if (!(_seen ??= new()).Add((failure, entry))) return;
        if (!failure || FailedRoads == 0) _warningPhase ??= _phase;
        if (failure) { _failureSamples++; _failures += entry + "\n"; }
        else { _warningSamples++; _warnings += entry + "\n"; }
        FailureDetails = (_logIssues ? _failures : _failures + _warnings).TrimEnd('\n');
        if (!_logIssues) return;
        try
        {
            if (failure) ModHost.Log.Error(entry);
            else ModHost.Log.Warn(entry);
        }
        catch (Exception) { /* A logger failure cannot change the operation's outcome. */ }
    }

    private sealed class Snapshot
    {
        internal readonly string Path, Operation, Text;
        internal Snapshot(string path, string operation, string text)
        { Path = path; Operation = operation; Text = text; }
    }

    // A non-null slot is also the worker claim. While the worker writes a
    // previous report, only the latest replacement needs to be retained.
    private static Snapshot? _latest;

    internal void Save(string mode, string operation)
    {
        string path = "(report path unavailable)";
        bool claimed = false;
        try
        {
            // Resolve Unity's persistent root on the calling thread. Never send
            // a report, exception, prefab or captured game context to the pool.
            path = ExportPaths.ReportFile;
            operation = Brief(operation);
            var text = $"{ModHost.Id} report\nUTC: {DateTime.UtcNow:O}\nMode: {Brief(mode)}\nOperation: {operation}\n" +
                $"Roads exported: {ExportedRoads}\nRoads skipped: {SkippedRoads}\nRoads failed: {FailedRoads}\n" +
                $"Roads removed: {RemovedRoads}\nRuntime dependencies saved: {SavedDependencies}\n" +
                $"Runtime dependencies removed: {RemovedDependencies}\n\n" +
                _exported + _skipped + _removed + _failures + _warnings + _note + DiagnosticContext;
            if (Interlocked.Exchange(ref _latest, new Snapshot(path, operation, text)) != null) return;
            claimed = true;
            if (!ThreadPool.UnsafeQueueUserWorkItem(Drain, null))
                throw new InvalidOperationException("Thread pool declined the diagnostic writer.");
        }
        catch (Exception error)
        {
            if (claimed) Interlocked.Exchange(ref _latest, null);
            ReportFailure(operation, path, "submit", error);
        }
    }

    private static void Drain(object? unused)
    {
        var current = Volatile.Read(ref _latest);
        while (current != null)
        {
            try { Write(current); }
            catch (Exception error) { ReportFailure(current.Operation, current.Path, "write", error); }
            // Release only our own slot. A concurrent submission either wins
            // this comparison or sees an empty slot and schedules a new drain.
            var next = Interlocked.CompareExchange(ref _latest, null, current);
            if (ReferenceEquals(next, current)) return;
            current = next;
        }
    }

    private static void Write(Snapshot current)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(current.Path)!);
        var temporary = current.Path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, current.Text);
            if (File.Exists(current.Path)) File.Replace(temporary, current.Path, null);
            else File.Move(temporary, current.Path);
        }
        finally { File.Delete(temporary); }
    }

    private static void ReportFailure(string operation, string path, string stage, Exception error)
    {
        try { ModHost.Log.Warn($"{Brief(operation)}: could not {stage} diagnostic report '{Brief(path)}': {Reason(error)}"); }
        catch (Exception) { /* Do not retry through the same unavailable sink. */ }
    }
}
