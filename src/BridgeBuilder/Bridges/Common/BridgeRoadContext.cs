using System;
using System.Collections.Generic;
using BridgeBuilder.Systems;
using Game.Prefabs;
using Game.Net;
using Unity.Entities;

namespace BridgeBuilder.Bridges;

// One generation-time elevated source context. It is not persisted or a runtime
// controller: native generated assets remain independent of this scope.
internal sealed class BridgeRoadContext
{
    internal readonly NetGeometryPrefab Source;
    internal readonly Entity SourceEntity;
    internal readonly CompositionFlags Flags;
    internal readonly CompositionFlags Handedness;
    internal readonly float Width, ExtensionWidth;
    internal readonly float LowerHeight, SurfaceHeight;
    internal readonly (string Name, float Width)[] Sections;

    internal BridgeRoadContext(NetGeometryPrefab source, PrefabSystem prefabs,
        BridgeRoadWidthSystem widths, bool leftHandTraffic)
    {
        Source = source;
        if (!prefabs.TryGetEntity(source, out SourceEntity) ||
            !prefabs.EntityManager.HasComponent<NetGeometryData>(SourceEntity))
            throw new InvalidOperationException("The selected elevated road is not registered.");
        Handedness = CompositionHandedness(
            prefabs.EntityManager.GetComponentData<NetGeometryData>(SourceEntity).m_Flags, leftHandTraffic);
        Flags = BridgeRoadWidthSystem.ElevatedFlags(source, Handedness);
        var sections = new List<(string Name, float Width)>();
        float lowerHeight = 0f, surfaceHeight = 0f;
        Width = widths.Read(source, null, sections, selectedFlags: Flags,
            lowerHeight: value => lowerHeight = value, surfaceHeight: value => surfaceHeight = value);
        if (!(Width > 0f && Width <= float.MaxValue))
            throw new InvalidOperationException($"No measurable elevated surface for '{source.name}'.");
        LowerHeight = lowerHeight;
        SurfaceHeight = surfaceHeight;
        Sections = sections.ToArray();
        ExtensionWidth = widths.Read(source, null, extensions: true, selectedFlags: Flags);
    }

    // Only the clone owns the packed layout. The source entity continues to
    // identify the original road for sampling and dependency resolution.
    internal BridgeRoadContext(BridgeRoadContext source, float width, (string Name, float Width)[] sections)
    {
        Source = source.Source;
        SourceEntity = source.SourceEntity;
        Flags = source.Flags;
        Handedness = source.Handedness;
        LowerHeight = source.LowerHeight;
        SurfaceHeight = source.SurfaceHeight;
        Width = width;
        Sections = sections;
        ExtensionWidth = 0f; // Already included in the packed width.
    }

    // Native CompositionSelectSystem.GetHandednessFlags. This request snapshot
    // is not a persisted override of the network's native InvertMode.
    internal static CompositionFlags CompositionHandedness(GeometryFlags geometry, bool leftHandTraffic)
    {
        var result = default(CompositionFlags);
        if (((geometry & GeometryFlags.IsLefthanded) != 0) != leftHandTraffic)
        {
            if ((geometry & GeometryFlags.InvertCompositionHandedness) != 0)
                result.m_General |= CompositionFlags.General.Invert;
            if ((geometry & GeometryFlags.FlipCompositionHandedness) != 0)
                result.m_General |= CompositionFlags.General.Flip;
        }
        return result;
    }

    // Physical node/edge/motion flags remain local; only road level is fixed.
    internal CompositionFlags ApplyLevel(CompositionFlags flags)
    {
        flags.m_General = (flags.m_General & ~CompositionFlags.General.Tunnel)
            | CompositionFlags.General.Elevated;
        return flags;
    }

    internal static NetGeometryData SelectionGeometry(NetGeometryData data)
    {
        data.m_Flags = (data.m_Flags | GeometryFlags.RequireElevated)
            & ~GeometryFlags.ElevatedIsRaised;
        return data;
    }

    // Partial evaluation only: discard branches impossible at this road level.
    // Node/Edge, side, direction and mechanism conditions remain for native
    // composition; an Any clause with such an unknown condition remains possible.
    internal bool AllowsLevel(NetPieceRequirements[]? all, NetPieceRequirements[]? any,
        NetPieceRequirements[]? none)
    {
        NetCompositionHelpers.GetRequirementFlags(all ?? Array.Empty<NetPieceRequirements>(), out var required, out _);
        NetCompositionHelpers.GetRequirementFlags(any ?? Array.Empty<NetPieceRequirements>(), out var alternatives, out var localAny);
        NetCompositionHelpers.GetRequirementFlags(none ?? Array.Empty<NetPieceRequirements>(), out var excluded, out _);
        const CompositionFlags.General level = CompositionFlags.General.Elevated | CompositionFlags.General.Tunnel;
        var selected = Flags.m_General & level;
        if ((required.m_General & level & ~selected) != 0 ||
            (excluded.m_General & level & selected) != 0) return false;
        if (alternatives == default(CompositionFlags) && localAny == 0) return true;
        if ((alternatives.m_General & level & selected) != 0) return true;
        alternatives.m_General &= ~level;
        return alternatives != default(CompositionFlags) || localAny != 0;
    }
}

// Native APIs stay on the main thread; suspended requests retain an isolated scoped map
// lets unchanged width/layout consumers reuse the resolved context without a
// global prefab cache, source mutation or cross-request state.
internal sealed class BridgeRoadGeneration : IDisposable
{
    private static readonly System.Threading.AsyncLocal<BridgeRoadGeneration?> Current = new();
    private static BridgeRoadGeneration? _current { get=>Current.Value;set=>Current.Value=value; }
    private readonly BridgeRoadGeneration? _previous;
    internal readonly BridgeBuilder.Runtime.BridgeCreationDependencies Dependencies = new(MovableLaneMidMips.TryRequiredCaches);
    internal static BridgeBuilder.Runtime.BridgeCreationDependencies? CurrentDependencies => _current?.Dependencies;
    private readonly Dictionary<NetGeometryPrefab, BridgeRoadContext> _sources = new();
    private readonly Dictionary<Entity, BridgeRoadContext> _entities = new();

    internal BridgeRoadGeneration(PrefabSystem prefabs, params NetGeometryPrefab?[] sources)
    {
        _previous = _current;
        var widths = World.DefaultGameObjectInjectionWorld.GetOrCreateSystemManaged<BridgeRoadWidthSystem>();
        var leftHandTraffic = World.DefaultGameObjectInjectionWorld
            .GetExistingSystemManaged<Game.City.CityConfigurationSystem>().leftHandTraffic;
        foreach (var source in sources)
        {
            if (source == null || _sources.ContainsKey(source)) continue;
            var context = new BridgeRoadContext(source, prefabs, widths, leftHandTraffic);
            _sources.Add(source, context);
            _entities.Add(context.SourceEntity, context);
        }
        _current = this;
    }

    internal static BridgeRoadContext? Find(NetGeometryPrefab source)
        => _current != null && _current._sources.TryGetValue(source, out var context) ? context : null;
    internal static BridgeRoadContext? Find(Entity source)
        => _current != null && _current._entities.TryGetValue(source, out var context) ? context : null;
    internal static BridgeRoadContext? ForSampling(Entity source)
    {
        var context = Find(source);
        return context;
    }
    internal IReadOnlyDictionary<NetGeometryPrefab, BridgeRoadContext> Capture()
        => new Dictionary<NetGeometryPrefab, BridgeRoadContext>(_sources);
    internal static void SetPackedLayout(NetGeometryPrefab clone, float width, (string Name, float Width)[] sections)
    {
        var context = Find(clone);
        if (context != null && !ReferenceEquals(clone, context.Source))
            _current!._sources[clone] = new BridgeRoadContext(context, width, sections);
    }

    internal static void RegisterClone(NetGeometryPrefab source, NetGeometryPrefab clone)
    {
        var context = Find(source);
        if (context != null) _current!._sources[clone] = context;
    }
    public void Dispose() => _current = _previous;
}
