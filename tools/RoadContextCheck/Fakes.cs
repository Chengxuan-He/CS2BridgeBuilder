using System;
using System.Collections.Generic;
using BridgeBuilder.Systems;
using Game.Net;
using Game.Prefabs;
using Unity.Collections;
using Unity.Entities;

namespace Game.Prefabs
{
    sealed class NetGeometryPrefab { internal bool Invalid; internal float Width = 12; internal string name = "road"; }
    record struct CompositionFlags
    {
        [Flags] internal enum General { Elevated = 1, Tunnel = 2, Node = 4, Invert = 8, Flip = 16 }
        [Flags] internal enum Side { AbruptEnd = 1, Transition = 2 }
        internal General m_General;
        internal Side m_Left, m_Right;
    }
    struct NetGeometryData { internal GeometryFlags m_Flags; internal int Height; }
    enum NetPieceRequirements { Elevated, Tunnel, Node, Local }
    [Flags] enum NetSectionFlags { Left = 1, Right = 2, Invert = 4, FlipLanes = 8 }
    record struct NetGeometrySection(Entity m_Section, NetSectionFlags m_Flags = 0, CompositionFlags.General Required = 0);
    record struct NetSubSection(Entity m_SubSection, CompositionFlags.General Required = 0, NetSectionFlags Local = 0);
    record struct NetSectionPiece(Entity m_Piece, bool Active = true, bool Alternate = false);
    record struct NetPieceData(float m_Width);
    struct NetCompositionPiece { }

    static class NetCompositionHelpers
    {
        internal static int NativeCalls;
        internal static CompositionFlags InvertCompositionFlags(CompositionFlags flags)
            => new() { m_Left = flags.m_Right, m_Right = flags.m_Left, m_General = flags.m_General };
        internal static NetSectionFlags InvertSectionFlags(NetSectionFlags flags) => flags;
        internal static bool TestSectionFlags(NetGeometrySection s, CompositionFlags flags)
            => (s.Required & flags.m_General) == s.Required;
        internal static bool TestSubSectionFlags(NetSubSection s, CompositionFlags flags, NetSectionFlags local)
            => (s.Required & flags.m_General) == s.Required && (s.Local & local) == s.Local;
        internal static bool TestPieceFlags(NetSectionPiece p, CompositionFlags flags, NetSectionFlags local) => p.Active;
        internal static bool TestPieceFlags2(NetSectionPiece p, CompositionFlags flags, NetSectionFlags local) => p.Alternate;
        internal static void GetCompositionPieces(NativeList<NetCompositionPiece> output, NativeArray<NetGeometrySection> sections,
            CompositionFlags flags, BufferLookup<NetSubSection> children, BufferLookup<NetSectionPiece> pieces) => NativeCalls++;
        internal static void GetRequirementFlags(NetPieceRequirements[] requirements, out CompositionFlags flags, out int section)
        {
            flags = default;
            section = 0;
            foreach (var r in requirements)
                switch (r)
                {
                    case NetPieceRequirements.Elevated: flags.m_General |= CompositionFlags.General.Elevated; break;
                    case NetPieceRequirements.Tunnel: flags.m_General |= CompositionFlags.General.Tunnel; break;
                    case NetPieceRequirements.Node: flags.m_General |= CompositionFlags.General.Node; break;
                    default: section |= 1; break;
                }
        }
    }

    sealed class PrefabSystem
    {
        private readonly Dictionary<NetGeometryPrefab, Entity> _ids = new();
        internal readonly EntityManager EntityManager = new();
        internal bool TryGetEntity(NetGeometryPrefab p, out Entity e)
        {
            if (p.Invalid) { e = default; return false; }
            if (!_ids.TryGetValue(p, out e)) _ids[p] = e = new Entity(_ids.Count + 1);
            return true;
        }
    }
}

namespace Unity.Collections
{
    sealed class NativeList<T> { }
    readonly record struct NativeArray<T>(T[] Values)
    {
        internal int Length => Values.Length;
        internal T this[int index] => Values[index];
    }
}

namespace Unity.Entities
{
    readonly record struct Entity(int Index);
    sealed class BufferLookup<T> : Dictionary<Entity, T[]>
    {
        internal bool TryGetBuffer(Entity key, out T[] value) => TryGetValue(key, out value!);
    }
    sealed class ComponentLookup<T> : Dictionary<Entity, T>
    {
        internal bool TryGetComponent(Entity key, out T value) => TryGetValue(key, out value!);
    }
    sealed class EntityManager
    {
        internal bool HasComponent<T>(Entity entity) => entity.Index > 0;
        internal T GetComponentData<T>(Entity entity) => default!;
    }
    sealed class World
    {
        internal static readonly World DefaultGameObjectInjectionWorld = new();
        private readonly BridgeRoadWidthSystem _widths = new();
        internal T GetOrCreateSystemManaged<T>() => (T)(object)_widths;
        internal T GetExistingSystemManaged<T>() where T : new() => new();
    }
}
namespace BridgeBuilder.Systems
{
    sealed class BridgeRoadWidthSystem
    {
        internal int Resolutions, Reads;
        internal static CompositionFlags ElevatedFlags(NetGeometryPrefab p, CompositionFlags handedness)
        {
            World.DefaultGameObjectInjectionWorld.GetOrCreateSystemManaged<BridgeRoadWidthSystem>().Resolutions++;
            handedness.m_General |= CompositionFlags.General.Elevated;
            return handedness;
        }
        internal float Read(NetGeometryPrefab p, object? breakdown, List<(string Name, float Width)>? sections = null,
            bool extensions = false, CompositionFlags? selectedFlags = null, Action<float>? lowerHeight = null, Action<float>? surfaceHeight = null)
        {
            Reads++;
            sections?.Add(("native section", p.Width));
            lowerHeight?.Invoke(-1);
            surfaceHeight?.Invoke(-0.2f);
            return extensions ? 1 : p.Width;
        }
    }
}
namespace BridgeBuilder.Runtime { sealed class BridgeCreationDependencies { internal BridgeCreationDependencies(Action prepare) { } } }
namespace BridgeBuilder.Bridges { static class MovableLaneMidMips { internal static void TryRequiredCaches() { } } }
namespace Game.City { sealed class CityConfigurationSystem { public bool leftHandTraffic => false; } }
namespace Game.Net
{
    [Flags] enum GeometryFlags
    {
        RequireElevated = 1, ElevatedIsRaised = 2, Other = 4, IsLefthanded = 8,
        InvertCompositionHandedness = 16, FlipCompositionHandedness = 32
    }
}
