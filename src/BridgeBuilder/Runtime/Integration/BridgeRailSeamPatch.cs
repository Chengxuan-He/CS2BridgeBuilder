using Colossal.Core;
using Game;
using Game.Net;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;

namespace BridgeBuilder.Runtime;

/// <summary>
/// Native GeometrySystem compares top owners when deciding whether to reserve rail crossover
/// space. Consecutive auxiliary tracks have different parent edges, unlike independent tracks
/// (both owners null). The 2026-09-28 rail-connections log records two-edge, four-track seams
/// with eight connections and 8m setbacks. Do not change actual Owner components to fix this.
/// </summary>
internal static class BridgeRailSeamPatch
{
    private const string HarmonyId = "BridgeBuilder.RailSeams";
    internal const string NodeControllerSystemName = "NodeController.Main.Systems.NcGeometrySystem";
    private static readonly Dictionary<Type, Backend> Backends = new();
    private static AssemblyLoadEventHandler? _onAssemblyLoad;

    private sealed class Backend
    {
        internal readonly Type SystemType, JobType;
        internal readonly FieldInfo Entities;
        internal readonly Harmony Harmony;
        internal bool CornerPatched, SchedulePatched;
        internal (Type? Type, int Code) TopologyFailure, CalculationFailure;

        internal void WarnOnce(ref (Type? Type, int Code) last, Exception cause, string stage)
        {
            var key = (cause.GetType(), cause.HResult);
            if (last == key) return;
            last = key;
            Mod.Log.Warn(cause, $"Rail seam {stage} failed for {SystemType.FullName}; native batch retained. The next batch will retry.");
        }

        internal Backend(Type system, Type job, FieldInfo entities)
        {
            SystemType = system;
            JobType = job;
            Entities = entities;
            Harmony = new Harmony(HarmonyId + "." + system.FullName);
        }
    }
    [ThreadStatic] private static HashSet<(Entity Edge, Entity Node)>? _seams;

    internal static void Start()
    {
        Install(typeof(GeometrySystem));
        StopDiscovery();
        // Subscribe before the single startup lookup. AssemblyLoad may run on
        // a loader thread, so post exactly one main-thread action for NC.
        AssemblyLoadEventHandler? observer = null;
        observer = (_, args) =>
        {
            if (!IsNodeController(args.LoadedAssembly)) return;
            MainThreadDispatcher.RegisterUpdater(() =>
            {
                if (ReferenceEquals(_onAssemblyLoad, observer)) InstallNodeController(args.LoadedAssembly);
            });
        };
        _onAssemblyLoad = observer;
        AppDomain.CurrentDomain.AssemblyLoad += observer;
        var loaded = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(IsNodeController);
        if (loaded != null) InstallNodeController(loaded);
    }

    private static bool IsNodeController(Assembly assembly) => assembly.GetName().Name == "NodeController";

    private static void StopDiscovery()
    {
        if (_onAssemblyLoad == null) return;
        AppDomain.CurrentDomain.AssemblyLoad -= _onAssemblyLoad;
        _onAssemblyLoad = null;
    }

    private static void InstallNodeController(Assembly assembly)
    {
        StopDiscovery();
        try
        {
            // NC disables the vanilla GeometrySystem and schedules its own
            // CalculateEdgeGeometryJob. Leave the other NC jobs intact.
            var system = assembly.GetType(NodeControllerSystemName, false);
            if (system != null) Install(system);
            else Mod.Log.Warn("Rail seam Node Controller adapter unavailable: geometry system not found.");
        }
        catch (Exception error)
        {
            Mod.Log.Warn(error, "Could not inspect the Node Controller geometry system. Native pipeline retained.");
        }
    }

    private static void Install(Type system)
    {
        Backend? backend = null;
        try
        {
            var job = system.GetNestedType("CalculateEdgeGeometryJob", BindingFlags.NonPublic);
            var corner = job?.GetMethod("CalculateCornerOffset", BindingFlags.Instance | BindingFlags.NonPublic);
            var update = AccessTools.DeclaredMethod(system, "OnUpdate");
            var entities = job == null ? null : BridgeRailSeamScope.Field(job, "m_Entities");
            if (!typeof(GameSystemBase).IsAssignableFrom(system)
                || job == null || !typeof(IJobParallelForDefer).IsAssignableFrom(job)
                || corner == null || update == null || entities?.FieldType != typeof(NativeArray<Entity>)
                || !BridgeRailSeamScope.Supports(job))
            {
                Mod.Log.Warn($"Rail seam repair unavailable for {system.FullName}: job signature changed; pipeline retained.");
                return;
            }
            if (Backends.ContainsKey(job)) return;
            backend = new Backend(system, job, entities);
            Backends.Add(job, backend);
            backend.Harmony.Patch(corner, transpiler: new HarmonyMethod(typeof(BridgeRailSeamPatch), nameof(CornerTranspiler)));
            if (backend.CornerPatched)
                backend.Harmony.Patch(update, transpiler: new HarmonyMethod(typeof(BridgeRailSeamPatch), nameof(ScheduleTranspiler)));
            if (!backend.CornerPatched || !backend.SchedulePatched)
            {
                backend.Harmony.UnpatchAll(backend.Harmony.Id);
                Backends.Remove(job);
                Mod.Log.Warn($"Rail seam repair unavailable for {system.FullName}: IL pattern changed; pipeline retained.");
                return;
            }
        }
        catch (Exception exception)
        {
            if (backend != null)
            {
                backend.Harmony.UnpatchAll(backend.Harmony.Id);
                Backends.Remove(backend.JobType);
            }
            Mod.Log.Warn(exception, $"Rail seam repair installation failed for {system.FullName}; pipeline retained.");
        }
    }

    internal static void Stop()
    {
        StopDiscovery();
        foreach (var backend in Backends.Values) backend.Harmony.UnpatchAll(backend.Harmony.Id);
        Backends.Clear();
        _seams = null;
    }

    private static IEnumerable<CodeInstruction> CornerTranspiler(IEnumerable<CodeInstruction> instructions,
        MethodBase __originalMethod)
    {
        var code = instructions.ToList();
        if (__originalMethod.DeclaringType == null || !Backends.TryGetValue(__originalMethod.DeclaringType, out var backend)) return code;
        var calls = code.Where(i => i.operand is MethodInfo m && m.DeclaringType == backend.JobType
            && m.Name == "CompareLanes" && m.GetParameters().LastOrDefault()?.ParameterType == typeof(bool)).ToArray();
        var args = __originalMethod.GetParameters();
        if (calls.Length != 1 || args.Length < 2 || args[0].Name != "edge" || args[1].Name != "node"
            || args[0].ParameterType != typeof(Entity) || args[1].ParameterType != typeof(Entity)) return code;
        var index = code.IndexOf(calls[0]);
        // The existing bool is the last argument on the evaluation stack. Preserve every other
        // argument and every native slope/width/curve rule; only extend dontCrossTracks here.
        var loadEdge = new CodeInstruction(OpCodes.Ldarg_1);
        code[index].MoveLabelsTo(loadEdge);
        code.InsertRange(index, new[] { loadEdge, new CodeInstruction(OpCodes.Ldarg_2),
            new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(BridgeRailSeamPatch), nameof(KeepStraight))) });
        backend.CornerPatched = true;
        return code;
    }

    private static bool KeepStraight(bool native, Entity edge, Entity node)
        => native || _seams?.Contains((edge, node)) == true;

    private static IEnumerable<CodeInstruction> ScheduleTranspiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
    {
        var code = instructions.ToList();
        var backend = Backends.Values.FirstOrDefault(b => b.SystemType == __originalMethod.DeclaringType);
        if (backend == null) return code;
        var calls = code.Where(i => i.operand is MethodInfo m && m.IsGenericMethod
            && m.DeclaringType == typeof(IJobParallelForDeferExtensions) && m.Name == "Schedule"
            && m.GetGenericArguments().SequenceEqual(new[] { backend.JobType, typeof(Entity) })
            && m.GetParameters().Length == 4).ToArray();
        if (calls.Length != 1) return code;
        var index = code.IndexOf(calls[0]);
        var loadSystem = new CodeInstruction(OpCodes.Ldarg_0);
        code[index].MoveLabelsTo(loadSystem);
        code[index].operand = AccessTools.Method(typeof(BridgeRailSeamPatch), nameof(Schedule))!.MakeGenericMethod(backend.JobType);
        code.Insert(index, loadSystem);
        backend.SchedulePatched = true;
        return code;
    }

    private static JobHandle Schedule<T>(T job, NativeList<Entity> list, int batch, JobHandle dependency,
        GameSystemBase system) where T : struct, IJobParallelForDefer
    {
        if (!Backends.TryGetValue(typeof(T), out var backend)) return job.Schedule(list, batch, dependency);
        // Harmony's managed predicate is not executed by Burst. Complete the input producers,
        // partition the real job's write list, and run affected bridge edges directly through
        // that job's managed Execute. They never run through the unpatched Burst calculation.
        // Unrelated edges keep Burst; the downstream pipeline retains its ORIGINAL full list.
        dependency.Complete();
        BridgeRailSeamScope scope;
        try
        {
            scope = new BridgeRailSeamScope(system, job, list);
            backend.TopologyFailure = default;
        }
        catch (Exception exception)
        {
            backend.WarnOnce(ref backend.TopologyFailure, exception, "topology inspection");
            return job.Schedule(list, batch, dependency);
        }
        if (scope.Indices.Count == 0) return job.Schedule(list, batch, dependency);

        using var ordinary = new NativeList<Entity>(list.Length, Allocator.TempJob);
        using var bridges = new NativeList<Entity>(scope.Indices.Count, Allocator.TempJob);
        var selected = new HashSet<int>(scope.Indices);
        for (var i = 0; i < list.Length; i++)
            if (selected.Contains(i)) bridges.Add(list[i]); else ordinary.Add(list[i]);

        // Only job-local array bindings change. No entities, Owner components, lane buffers,
        // update flags, prefabs, or the caller's deferred list are modified by this adapter.
        if (ordinary.Length != 0) RunNative(job, backend, ordinary, batch, dependency);
        var snapshots = new List<BridgeRailSeamScope.GeometrySnapshot>();
        try
        {
            foreach (var entity in bridges)
                snapshots.Add(new BridgeRailSeamScope.GeometrySnapshot(system.EntityManager, entity));
            object boxed = job;
            backend.Entities.SetValue(boxed, bridges.AsArray());
            var calculation = (IJobParallelForDefer)boxed;
            _seams = scope.Seams;
            for (var i = 0; i < bridges.Length; i++) calculation.Execute(i);
            backend.CalculationFailure = default;
        }
        catch (Exception exception)
        {
            // Preserve native failure behaviour for this batch, with explicit diagnostics.
            // A transient failure must not disable protection for all later recalculations.
            _seams = null;
            foreach (var snapshot in snapshots) snapshot.Restore(system.EntityManager);
            backend.WarnOnce(ref backend.CalculationFailure, exception, "direct calculation");
            RunNative(job, backend, bridges, batch, dependency);
        }
        finally { _seams = null; }
        // Both partitions are complete before Flatten/Finish/NodeGeometry are scheduled.
        return dependency;
    }

    private static void RunNative<T>(T job, Backend backend, NativeList<Entity> entities, int batch,
        JobHandle dependency) where T : struct, IJobParallelForDefer
    {
        object boxed = job;
        backend.Entities.SetValue(boxed, entities.AsDeferredJobArray());
        ((T)boxed).Schedule(entities, batch, dependency).Complete();
    }
}
