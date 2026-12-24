using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Colossal.IO.AssetDatabase;
using Game.SceneFlow;

namespace BridgeBuilder.Runtime;

// Unity's final quit event survives other mods' ownerless Harmony.UnpatchAll calls.
internal static class BridgeShutdownCleanup
{
    private static bool _normalShutdown;
    private static bool _quitHook;
    private static string? _interruptedBatch;
    private static string _root = "", _diagnosticPath = "";
    private static GameManager? _manager;
    private static AssetDatabase? _database;
    private static Colossal.TaskManager? _tasks;
    private static Task[] _shutdownTasks = Array.Empty<Task>();
    private static string _bootPath = "", _bootText = "";
    private static readonly HashSet<string> Completed = new(StringComparer.Ordinal);
    private static Action? _checkMap;

    internal static void Start()
    {
        UnityEngine.Application.quitting -= ApplicationQuitting;
        _quitHook = false;
        _root = UnityEngine.Application.persistentDataPath;
        _diagnosticPath = Path.Combine(_root,"Logs","BridgeBuilder.Deletion.Shutdown.log");
        Completed.Clear();
        _checkMap = null;
        _normalShutdown = false;
        _interruptedBatch = null;
        _shutdownTasks = Array.Empty<Task>();
        try
        {
            _manager = GameManager.instance;
            _database = AssetDatabase.global;
            _tasks = Colossal.TaskManager.instance;
            _bootPath = Path.Combine(UnityEngine.Application.dataPath,"boot.config");
            _bootText = File.ReadAllText(_bootPath);
            UnityEngine.Application.quitting += ApplicationQuitting;
            _quitHook = true;
        }
        catch(Exception e) { BridgeDeferredRemoval.SilentLog.Error(e, "Shutdown observation unavailable; deletion records retained."); }
    }

    internal static void CancelCleanup()
    {
        _normalShutdown = false;
        Completed.Clear();
    }

    internal static void Rechecking(string owner) => Completed.Remove(owner);
    internal static void ReportInterruptedBatch(string message)
    {
        // The native queue may already be stopping. The final callback owns
        // the interruption record when this is a normal application exit.
        if (_quitHook && _manager?.state == GameManager.State.Quitting) _interruptedBatch = message;
        else Mod.Log.Error(message);
    }
    internal static void LogicallyCompleted(string owner, Action? checkMap = null)
    {
        if (checkMap != null) _checkMap = checkMap;
        Completed.Add(owner);
    }
    internal static bool CurrentCompletion(string owner) => Completed.Contains(owner)
        && BridgeDeferredRemoval.CanContinue(owner) && !BridgeDeferredRemoval.AwaitingCompletion(owner);
    internal static void WorldChanging()
    {
        _checkMap = null;
        if (!_normalShutdown) Completed.Clear();
    }
    internal static void DetachWorld(Action checkMap)
    {
        if (_checkMap == checkMap) WorldChanging();
    }
    internal static void DisposingMod()
    {
        _normalShutdown = ReferenceEquals(GameManager.instance,_manager)
            && _manager?.state == GameManager.State.Quitting;
        if(!_normalShutdown)
        {
            _checkMap = null;
            UnityEngine.Application.quitting -= ApplicationQuitting;
            _quitHook = false;
            return;
        }
        using var records = new ShutdownRecords();
        try
        {
            if (BridgeDeferredRemoval.Saving)
            {
                CancelCleanup();
                records.Write(true, "Serialization still active during shutdown. Intent retained.");
                return;
            }
            // Mod disposal is the last readable-world boundary. It may only
            // revoke eligibility. File cleanup still requires the final event.
            _checkMap?.Invoke();
            if (!_normalShutdown) return;
            _shutdownTasks = _tasks!.taskRegistry.Values.ToArray();
            if (Completed.Count != 0)
                records.Write(false,"Normal shutdown committed; final Unity quit event retained; logicalOwners="+Completed.Count);
        }
        catch(Exception e)
        {
            _normalShutdown=false;
            Completed.Clear();
            records.Write(true,"Cannot capture native shutdown work; intent retained.", e);
        }
        finally { _checkMap = null; }
    }

    private static void ApplicationQuitting()
    {
        UnityEngine.Application.quitting -= ApplicationQuitting;
        _quitHook = false;
#if DEBUG
        if (BridgeRenderDiagnosticSession.ReadOnlyAssets) return;
#endif
        bool committed = _normalShutdown;
        _normalShutdown = false;
        using var records = new ShutdownRecords();
        if (_interruptedBatch != null)
        {
            records.Write(true, _interruptedBatch);
            _interruptedBatch = null;
        }
        try
        {
            // Never use AssetDatabase.global here: its getter creates a new database after disposal.
            bool terminal = committed && _manager?.state == GameManager.State.Terminated;
            bool databaseDisposed = !AssetDatabase.exists && _database != null && _database.databases.Count==0;
            bool drained = _tasks != null && _tasks.taskQueue.Complete().Status==TaskStatus.RanToCompletion
                && _tasks.taskQueue.count==0 && _tasks.taskRegistry.Count==0
                && _shutdownTasks.All(t=>t.Status==TaskStatus.RanToCompletion);
            bool worldsDisposed = true;
            // Native NoAllocReadOnlyCollection rejects IEnumerable/LINQ enumeration.
            foreach(var world in Unity.Entities.World.All)
                if(world.IsCreated) { worldsDisposed=false; break; }
            bool single = _bootText.Split('\n').Any(l=>l.Trim()=="single-instance=")
                && File.ReadAllText(_bootPath)==_bootText;
            using var current = Process.GetCurrentProcess();
            bool competitor = current.ProcessName != "Cities2";
            foreach(var process in Process.GetProcessesByName("Cities2"))
            {
                using(process) if(process.Id!=current.Id && !process.HasExited) competitor=true;
            }
            bool admissionRecorded = false;
            void RecordAdmission()
            {
                records.Write(false,"Final Unity quit event; terminal="+terminal+"; databaseDisposed="+databaseDisposed
                    +"; nativeDrain="+drained+"; worldsDisposed="+worldsDisposed
                    +"; nativeSingleInstance="+single+"; competingInstance="+competitor);
                admissionRecorded = true;
            }
            if (Completed.Count != 0) RecordAdmission();
            foreach(var owner in BridgeDeletionIntent.Owners(_root))
            {
                if (!admissionRecorded) RecordAdmission();
                bool logicalComplete = CurrentCompletion(owner);
                if(!Eligible(logicalComplete,
                    terminal && databaseDisposed && drained,worldsDisposed,single,competitor))
                {
                    records.Write(true,"Shutdown cleanup pending: UUID="+owner+"; logicalComplete="+logicalComplete);
                    continue;
                }
                try
                {
                    BridgeDeletionIntent.Cleanup(_root,owner);
                    records.Write(false,"Verified normal-shutdown physical cleanup: "+owner);
                }
                catch(Exception e) { records.Write(true,"Shutdown cleanup failed; UUID="+owner+"; durable intent retained.",e); }
            }
        }
        catch(Exception e) { records.Write(true,"Shutdown cleanup observation failed; durable intent retained.",e); }
        finally
        {
            Completed.Clear();
            _shutdownTasks=Array.Empty<Task>();
            _manager=null; _database=null; _tasks=null;
        }
    }
    internal static bool Eligible(bool logicalComplete,bool drained,bool worldsDisposed,bool nativeSingleInstance,bool competitor)
        => logicalComplete && drained && worldsDisposed && nativeSingleInstance && !competitor;
    // Colossal logging is gone at final quit. Keep the required shutdown
    // journal local to each callback and never reopen it for every owner.
    private sealed class ShutdownRecords : IDisposable
    {
        private StreamWriter? _writer;
        private bool _opened;

        internal void Write(bool error, string message, Exception? cause = null)
        {
            try
            {
                if (!_opened)
                {
                    if (!BridgeLogRotation.Ready) return;
                    _opened = true;
                    Directory.CreateDirectory(Path.GetDirectoryName(_diagnosticPath)!);
                    _writer = File.AppendText(_diagnosticPath);
                }
                if (_writer == null) return;
                _writer.WriteLine(DateTimeOffset.Now.ToString("o")+" ["+(error?"ERROR":"INFO")+"] "+message);
                if (cause != null) _writer.WriteLine(cause);
            }
            catch { Dispose(); }
        }

        public void Dispose()
        {
            try { _writer?.Dispose(); }
            catch { }
            _writer = null;
        }
    }
}
