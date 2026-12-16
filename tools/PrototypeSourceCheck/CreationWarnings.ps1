param([string]$OutputDirectory)
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$out = if ($OutputDirectory) { [IO.Path]::GetFullPath($OutputDirectory) } else { Join-Path $repo ('work/gen-defaults/warnings-' + [guid]::NewGuid().ToString('N')) }
New-Item -Path $out -ItemType Directory -Force | Out-Null
$source = [IO.File]::ReadAllText((Join-Path $repo 'src/BridgeBuilder/Systems/BridgeGenerationSystem.cs'))
$methods = $source.Substring($source.IndexOf('    internal static void WarnCreationIO('))
foreach ($file in 'ExportReport.cs','ExportStateStore.cs') {
    Copy-Item (Join-Path $repo "vendor/CS2ModShared/src/Infrastructure/$file") $out
}
# Compile the real render-graph success path, cleanup and return. Replace native
# geometry work and asset removal with a fault injector and a rollback flag.
$asset = [IO.File]::ReadAllText((Join-Path $repo 'src/BridgeBuilder/Bridges/Common/Movable/MovableRoadAssets.cs'))
$start = $asset.IndexOf('            created = prefabs.ToArray();')
$rollback = $asset.IndexOf('                Exception? assetError', $start)
$finish = $asset.IndexOf('            timing?.Finish(success);', $rollback)
$end = $asset.IndexOf('    // Native MeshSystem', $finish)
if ($start -lt 0 -or $rollback -lt 0 -or $finish -lt 0 -or $end -lt 0) { throw 'Movable cleanup boundary changed' }
$cleanup = $asset.Substring($start, $rollback - $start) + "                result.RolledBack = true;
            }
" + $asset.Substring($finish, $end - $finish)
$deck = [IO.File]::ReadAllText((Join-Path $repo 'src/BridgeBuilder/Bridges/Common/BridgeGeneratorBase.Deck.cs'))
$methodStart = $deck.IndexOf('    private void RemoveDeckRailings(')
$railings = $deck.Substring($methodStart, $deck.IndexOf('    private const float DeckSurface', $methodStart) - $methodStart)
Copy-Item (Join-Path $repo 'vendor/CS2ModShared/src/Infrastructure/ReferenceEqualityComparer.cs') $out
$test = @"
using CS2Mods.Shared.Infrastructure;
using System.Reflection;
using RenderPrefab = System.Int32;
class Test
{
    readonly string _gameMode = "test";
    static readonly FieldInfo Pending = typeof(ExportReport).GetField("_latest", BindingFlags.NonPublic | BindingFlags.Static)!;
    static void Drain()
    {
        if (!SpinWait.SpinUntil(() => Pending.GetValue(null) == null, TimeSpan.FromSeconds(5)))
            throw new Exception("Report writer did not become idle");
    }

    static void Main()
    {
        CheckRelease();
        new SectionFixture().Run();
        var app = new Test();
        var sink = ModHost.Log;
        var path = ExportPaths.ReportFile;
        var quiet = new ExportReport(false);
        quiet.BeginCreation("Draw01", "upper-id", "", false, false);
        quiet.Stage("save-prefabs", "bridge-id");
        quiet.Exported("bridge-id");
        app.Finish(quiet, null, "Create runtime bridge", false);
        Drain();
        if (sink.OperationWarnings != 0 || quiet.DiagnosticContext.Length != 0) throw new Exception("Noisy normal creation");
        var details = new ExportReport(false);
        details.BeginCreation("Draw01", "upper-id", "lower-id", true, true);
        details.Stage("material-preparation");
        var phase = typeof(ExportReport).GetField("_phaseStart", BindingFlags.NonPublic | BindingFlags.Instance)!;
        phase.SetValue(details, System.Diagnostics.Stopwatch.GetTimestamp() - System.Diagnostics.Stopwatch.Frequency * 4L);
        details.Stage("save-dependencies", "bridge-UUID");
        Exception originalError;
        try { throw new NullReferenceException("injected null"); }
        catch (Exception error) { originalError = error; details.Failed("bridge-UUID", error); }
        details.Stage("cleanup");
        app.Finish(details, null, "Create runtime bridge", false);
        Drain();
        if (sink.OperationWarnings != 1 || !ReferenceEquals(sink.Original, originalError) ||
            sink.Original.StackTrace == null || Mod.Dialogs != 1) throw new Exception("Stack lost or duplicated notification");
        foreach (var token in new[] { "upper=upper-id", "lower=lower-id", "opposite=True", "build=True",
                   "owner=bridge-UUID", "style=Draw01", "stage=save-dependencies", "slowPhase=material-preparation",
                   "wallMs=", "injected null" })
            if (!sink.Operation.Contains(token) || !File.ReadAllText(path).Contains(token)) throw new Exception("Missing " + token);
        Mod.Dialogs = 0;
        var slow = new ExportReport(false);
        slow.BeginCreation("Draw01", "upper-id", "", false, false);
        phase.SetValue(slow, System.Diagnostics.Stopwatch.GetTimestamp() - System.Diagnostics.Stopwatch.Frequency * 3L);
        slow.Exported("committed");
        app.Finish(slow, null, "Create runtime bridge", false);
        Drain();
        if(sink.OperationWarnings != 2 || !sink.Operation.Contains("slowPhase=setup") || slow.FailedRoads != 0 ||
           Mod.Dialogs != 0 || sink.Original != null) throw new Exception("Slow creation changed business outcome");
        Console.WriteLine("PASS quiet success, slow-only alert, merged failure context, original stack and a single failure dialog");
        File.WriteAllText(path, "previous report");
        foreach (var cause in new Exception?[] { null, new InvalidOperationException(), new InvalidDataException(),
            new EndOfStreamException(), new IOException(), new UnauthorizedAccessException(),
            new InvalidDataException("decoder", new IOException()), new System.Security.SecurityException(),
            new UnauthorizedAccessException("wrapper", new InvalidOperationException()), new FileLoadException(),
            new AggregateException(new InvalidDataException(), new IOException()), new InvalidOperationException("owner mismatch") })
        foreach (var lockReport in new[] { false, true })
        {
            Mod.Dialogs = 0;
            var report = new ExportReport(false);
            if (cause != null) report.Failed("test", cause);
            else report.Exported("committed");
            var original = File.ReadAllText(path);
            var warnings = sink.ReportWarnings;
            using (var lease = lockReport ? File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None) : null)
            {
                app.Finish(report, null, "Create runtime bridge", showMessage: false);
                Drain();
            }
            if (sink.ReportWarnings != warnings + (lockReport ? 1 : 0))
                throw new Exception("Missing or duplicate report failure");
            if (lockReport && (File.ReadAllText(path) != original || !sink.LastWarning.Contains(path) ||
                !sink.LastWarning.Contains("Create runtime bridge") || !sink.LastWarning.Contains("Exception")))
                throw new Exception("Missing report identity or reason, or prior report lost");
            WarnCreationIO(report);
            if (Mod.Dialogs != (cause == null ? 0 : 1)) throw new Exception("Incorrect warning count: " + cause);
            if (cause != null) {
                try { RequireCreated(report); throw new Exception("Missing IOException"); }
                catch (IOException outputFailure) {
                    if (report.FileError is IOException originalIO && !ReferenceEquals(originalIO, outputFailure))
                        throw new Exception("Original IOException lost");
                    if (outputFailure.InnerException != null) throw new Exception("Wrapped failure");
                }
            }
        }
        var noOutput = new ExportReport(false);
        noOutput.Warning("warning without output");
        try { RequireCreated(noOutput); throw new Exception("Warning-only failure escaped"); }
        catch (IOException outputFailure) when (outputFailure.InnerException == null && outputFailure.Message.Contains("warning without output")) {}
        noOutput.Exported("committed");
        RequireCreated(noOutput);
        if (sink.Errors != 0) throw new Exception("Creation warnings became errors");
        Console.WriteLine("PASS 24 completion scenarios, locked report isolation and repeated warning dispatch");

        // An actual history write failure still requires the original one-shot warning.
        Mod.Dialogs = 0;
        File.WriteAllText(ExportPaths.StateFile, "exportName\tfingerprint\tlastExportUtc\n");
        var tracked = ExportStateStore.Load();
        tracked.Record("bridge", "fingerprint");
        var failure = new ExportReport(false);
        using (File.Open(ExportPaths.StateFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            app.Finish(failure, tracked, "Create runtime bridge", showMessage: false);
        Drain();
        WarnCreationIO(failure);
        if (Mod.Dialogs != 1 || failure.FileError is not IOException) throw new Exception("State write warning lost");
        File.WriteAllText(ExportPaths.StateFile, "broken");
        var state = ExportStateStore.Untracked();
        state.Record("owner","data");
        state.Save();
        if (File.ReadAllText(ExportPaths.StateFile) != "broken") throw new Exception("Changed original state");
        Console.WriteLine("PASS state write warning and preserved history");

        var issue = new ExportReport(true);
        var repeated = new InvalidOperationException("missing deck");
        for (int i = 0; i < 1000; i++) issue.Failed("input-A", repeated);
        if (sink.Errors != 1 || issue.FailedRoads != 1000 || !issue.FailureDetails.Contains("input-A") ||
            !issue.FailureDetails.Contains("missing deck")) throw new Exception("Incorrect issue coalescing");
        issue.Failed("input-B", repeated);
        if (sink.Errors != 2 || !issue.FailureDetails.Contains("input-B")) throw new Exception("Distinct input lost");
        var saturated = new ExportReport(false);
        for (int i = 0; i < 100; i++) saturated.Defect("defect " + i);
        saturated.Failed("first failure", repeated);
        var io = new IOException("file access denied");
        Exception nested = new AggregateException(new InvalidDataException(), io);
        for (int i = 0; i < 10000; i++) nested = new AggregateException(nested);
        saturated.Failed("second failure", new AggregateException(new InvalidOperationException(), nested));
        if (!ReferenceEquals(saturated.FileError, io) || !saturated.FailureDetails.Contains("first failure") ||
            !saturated.FailureDetails.Contains("file access denied")) throw new Exception("Lost primary file cause after saturation");
        var nestedFailure = new ExportReport(false);
        nestedFailure.Failed("owner", new AggregateException(new AggregateException(repeated)));
        if (nestedFailure.FileError != null || !nestedFailure.FailureDetails.Contains("missing deck"))
            throw new Exception("Lost nested business cause");
        var compact = new ExportReport(false);
        for (int i = 0; i < 10000; i++)
        {
            compact.Note("note " + i);
            compact.Warning("warning " + i);
            compact.Exported("owner " + i);
        }
        compact.Failed("bridge-UUID", new InvalidOperationException("generation setup/cleanup", new IOException("disk busy")));
        if (compact.FailureDetails.Length > 4096 || !compact.FailureDetails.Contains("bridge-UUID") ||
            !compact.FailureDetails.Contains("generation setup/cleanup") || !compact.FailureDetails.Contains("disk busy"))
            throw new Exception("Warning volume displaced the primary cause");
        Console.WriteLine("PASS bounded report collection, independent identities and exact counters");

        // Hold the single consumer inside its failure sink, never the submission thread.
        // Every intermediate destination would be observable if a backlog were queued.
        sink.Block = true;
        int before = sink.ReportWarnings;
        try
        {
            using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                new ExportReport().Save("test", "blocked");
                if (!sink.Entered.Wait(TimeSpan.FromSeconds(5))) throw new Exception("No asynchronous lock diagnosis");
                for (int i = 0; i < 1000; i++)
                {
                    ExportPaths.Name = "discard-" + i + ".txt";
                    new ExportReport().Save("test", "intermediate");
                }
                ExportPaths.Name = "last-export-report.txt";
                compact.Save("test", "final");
                compact.Removed("after snapshot");
                if (sink.TimedOut) throw new Exception("Submission waited on the writer");
            }
        }
        finally { sink.Block = false; sink.Release.Set(); }
        Drain();
        var text = File.ReadAllText(path);
        if (!text.Contains("Operation: final") || !text.Contains("Roads exported: 10000") ||
            !text.Contains("Roads failed: 1") || !text.Contains("Roads removed: 0") || !text.Contains("bridge-UUID") ||
            text.Length > 8192 || sink.ReportWarnings != before + 1 || sink.TimedOut ||
            Directory.EnumerateFiles(AppContext.BaseDirectory, "discard-*").Any() ||
            Directory.EnumerateFiles(AppContext.BaseDirectory, "*.tmp").Any())
            throw new Exception("Backlog, stale write, snapshot mutation or unbounded report");
        Console.WriteLine("PASS nonblocking submission, single latest snapshot, retry on new event and cleanup");

        Mod.Dialogs = 0;
        var optional = new ExportReport();
        sink.Unavailable = true;
        optional.Warning("optional warning");
        optional.Defect("optional defect");
        optional.Failed("source", repeated);
        using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            optional.Save("test", "no sink");
            Drain();
        }
        ExportPaths.Fault = true;
        optional.Save("test", "no path");
        ExportPaths.Fault = false;
        sink.Unavailable = false;
        WarnFileOnly(optional);
        if (Mod.Dialogs != 0 || optional.FailedRoads != 1 || optional.FileError != null || ExportPaths.WorkerAccess != 0)
            throw new Exception("Diagnostic failure changed gameplay or accessed game paths on a worker");
        Console.WriteLine("PASS unavailable logging, unavailable output root and caller-thread path capture");
    }
    sealed class Result
    {
        internal int[] Created = [];
        internal bool RolledBack;
        internal string? Error;
    }
    sealed class Model(bool fail)
    {
        internal bool Released;
        public void Dispose() { Released = true; if (fail) throw new InvalidOperationException("model disposal"); }
    }
    sealed class Timing { public void Stage(string stage, int i) {} public void Finish(bool ok) {} }
    static class BridgeCreationDiagnostics { internal static void Capture(Exception e) {} }
    static bool Build(Result result, Model[] models, bool prior)
    {
        int[] created = [], prefabs = [1];
        string? error = null;
        const string name = "graph", styleId = "style", nativeNetworkGraph = "native";
        bool success = false;
        var timing = new Timing();
        try
        {
        try
        {
            if (prior) throw new InvalidOperationException("original cause");
$cleanup
    static void CheckRelease()
    {
        foreach (bool prior in new[] { false, true })
        foreach (bool fail in new[] { false, true })
        {
            var r = new Result();
            Model[] models = [new(fail), new(false), new(fail)];
            bool ok = Build(r, models, prior);
            if (models.Any(m => !m.Released) || r.RolledBack != (fail || prior) || ok == r.RolledBack ||
                ok != (r.Created.Length != 0) ||
                (!ok && r.Error?.Contains(prior ? "original cause" : "model disposal") != true))
                throw new Exception("Invalid graph cleanup outcome: prior=" + prior + ", dispose=" + fail + ", returned=" + ok + ", rollback=" + r.RolledBack);
        }
        Console.WriteLine("PASS model release, rollback, primary cause and creation result agree");
    }
$methods
class SectionFixture
{
    const float DeckSurface = .25f;
    enum RoadRailingPolicy { EndsAndNodesOnly }
    static class BridgeStyleDefinitions {
        public static RoadRailingPolicy RoadRailingsOf(string? id) => RoadRailingPolicy.EndsAndNodesOnly;
    }
    static class BridgeNaming { public static string SectionName(string a,string b)=>a+"_"+b; }
    class NetSectionPrefab { public string name="Highway Side 0"; }
    class Slot(NetSectionPrefab section,bool invert) {
        public NetSectionPrefab m_Section=section;
        public bool Invert=invert;
    }
    class RoadPrefab { public string name="owner"; public Slot[] m_Sections=[]; }
    class Towers {
        public int Calls;
        public NetSectionPrefab? WithoutDeckPieces(NetSectionPrefab source,string name,float height) {
            Calls++;
            return source.name=="unchanged" ? null : new NetSectionPrefab { name=name };
        }
    }
    readonly Towers _towers = new();
$railings
    public void Run() {
        var shared = new NetSectionPrefab();
        var other = new NetSectionPrefab();
        var kept = new NetSectionPrefab { name="unchanged" };
        RoadPrefab Deck() => new() { m_Sections=[new(shared,true),new(shared,false),new(other,false),new(kept,true),new(kept,false)] };
        var first=Deck(); var second=Deck();
        RemoveDeckRailings(first,"TrussArch01");
        RemoveDeckRailings(second,"TrussArch01");
        var a=first.m_Sections;
        if (_towers.Calls!=6 || a[0].m_Section!=a[1].m_Section || a[0].m_Section==shared ||
            !a[0].Invert || a[1].Invert || a[0].m_Section==a[2].m_Section ||
            a[3].m_Section!=kept || a[4].m_Section!=kept || a[0].m_Section==second.m_Sections[0].m_Section)
            throw new Exception("Invalid Section sharing");
        Console.WriteLine("PASS shared orientations, distinct same-name sources, unchanged sections and separate decks");
    }
}
static class ExportPaths
{
    public static string Name = "last-export-report.txt";
    public static bool Fault;
    static readonly int Caller = Environment.CurrentManagedThreadId;
    public static int WorkerAccess;
    public static string ReportFile
    {
        get
        {
            if (Environment.CurrentManagedThreadId != Caller) Interlocked.Increment(ref WorkerAccess);
            return Fault ? throw new IOException("missing root") : Path.Combine(AppContext.BaseDirectory, Name);
        }
    }
    public static string StateFile => Path.Combine(AppContext.BaseDirectory, "state.txt");
    public static void EnsureDataDirectory() {}
}
class LogSink
{
    public int Errors, ReportWarnings, OperationWarnings;
    public Exception? Original;
    public string Operation = "";
    public volatile bool Block, TimedOut, Unavailable;
    public ManualResetEventSlim Entered = new(), Release = new();
    public string LastWarning = "";
    public void Error(params object[] args)
    {
        if (Unavailable) throw new InvalidOperationException("logger unavailable");
        Interlocked.Increment(ref Errors);
    }
    public void Warn(params object[] args)
    {
        if (Unavailable) throw new InvalidOperationException("logger unavailable");
        if (args[^1] is string text && text.StartsWith("Create runtime bridge: ") && text.Contains("style="))
        {
            OperationWarnings++;
            Original = args[0] as Exception;
            Operation = text;
        }
        if (args[0] is not string message || !message.Contains("write diagnostic report")) return;
        Interlocked.Increment(ref ReportWarnings);
        LastWarning = message;
        if (Block)
        {
            Entered.Set();
            if (!Release.Wait(TimeSpan.FromSeconds(5))) TimedOut = true;
        }
    }
    public void Info(string text) {}
}
static class ModHost { public static string Id => "check"; public static LogSink Log = new(); }
static class Mod
{
    public static LogSink Log => ModHost.Log;
    public static int Dialogs;
    public static void ShowMessage(string title, string message)
    {
        if (message != "CreationFileWarning" && message != "CreationNotCommitted") throw new Exception("Unexpected dialog");
        Dialogs++;
    }
}
class UiStrings { public string Title = "", OperationSummary = "", StateReportHint = ""; }
static class RuntimeUiText { public static string Get(string key, string arg) => key; }
static class UiStringCatalog { public static UiStrings Current = new(); }
static class RoadSelectionModel { public static void PublishOperationResult(string text) => throw new Exception("Unexpected settings status"); }
static class BridgeBuilderUISystem { public static void RequestRefresh() {} }
"@
Set-Content -LiteralPath (Join-Path $out 'Program.cs') -Value $test
Set-Content -LiteralPath (Join-Path $out 'Test.csproj') -Value '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net8.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><OutputType>Exe</OutputType><Nullable>enable</Nullable></PropertyGroup></Project>'
Set-Content -LiteralPath (Join-Path $out 'NuGet.Config') -Value '<configuration><packageSources><clear /></packageSources></configuration>'
dotnet run --project $out -c Release
if ($LASTEXITCODE) { throw 'Creation warning tests failed.' }
