using System;
using System.Linq;
using Game.Prefabs;

namespace BridgeBuilder.Bridges;
internal static class ClarkStreetNetworkAssembly
{
    internal static void Apply(NetGeometryPrefab target, TowerFactory factory, StaticObjectPrefab mechanism, MovableStraightSample sample)
    {
        // Preserve the native positive outer ordinary driving occurrence's
        // asymmetric approach branch. Roles come from evaluated native lane
        // components and occurrence provenance, never section display names.
        var positiveOuter = -Numeric_Types_ClarkStreet_ClarkStreetNetworkAssembly_cs.Values.I32[0];
        var outerX = float.NegativeInfinity;
        foreach (var piece in sample.Road.Occurrences)
        {
            if (!piece.Prefab.TryGet<NetPieceLanes>(out var lanes) || !lanes.active || lanes.m_Lanes == null)
                continue;
            var ordinary = lanes.m_Lanes.Any(l => l?.m_Lane != null && l.m_Lane.TryGet<CarLane>(out var car) && car.active && !car.m_BusLane && (car.m_RoadType & Game.Net.RoadTypes.Car) != (Game.Net.RoadTypes)(Numeric_Types_ClarkStreet_ClarkStreetNetworkAssembly_cs.Values.I32[1]) && !l.m_Lane.Has<TrackLane>());
            if (!ordinary || piece.Composition.m_Offset.x <= Numeric_Types_ClarkStreet_ClarkStreetNetworkAssembly_cs.Values.I32[2] || piece.Composition.m_Offset.x <= outerX)
                continue;
            const string prefix = "composition/section[";
            var start = piece.SourcePath.IndexOf(prefix, StringComparison.Ordinal);
            if (start < Numeric_Types_ClarkStreet_ClarkStreetNetworkAssembly_cs.Values.I32[3])
                continue;
            start += prefix.Length;
            var end = piece.SourcePath.IndexOf(']', start);
            if (end < Numeric_Types_ClarkStreet_ClarkStreetNetworkAssembly_cs.Values.I32[3] || !int.TryParse(piece.SourcePath.Substring(start, end - start), out var index))
                continue;
            if (index < Numeric_Types_ClarkStreet_ClarkStreetNetworkAssembly_cs.Values.I32[4] || index >= target.m_Sections.Length)
                continue;
            positiveOuter = index;
            outerX = piece.Composition.m_Offset.x;
        }

        var rules = new MovableSectionConversion.Branch[target.m_Sections.Length][];
        for (var i = Numeric_Types_ClarkStreet_ClarkStreetNetworkAssembly_cs.Values.I32[5]; i < rules.Length; i++)
            rules[i] = ClarkStreetNetworkData.Branches(i == positiveOuter);
        if (!MovableSectionConversion.TryConvert(target.name, target.m_Sections, rules, out var sections, out var created, out _, out var error))
            throw new InvalidOperationException(error);
        MovableBarrierRules.Apply(target.name, sections, ref created, factory.ResolveOriginal<ObjectPrefab>("BasculeBridgeBarrier01 Placeholder"));
        factory.AdoptMovableSections(created);
        target.m_Sections = sections;
        ClarkStreetNetworkData.ApplyBridge(target.AddOrGetComponent<Bridge>());
        ClarkStreetNetworkData.AddMechanismStates(target);
        var pillar = factory.ResolveOriginal<ObjectPrefab>("Pillar Placeholder");
        var objects = target.AddOrGetComponent<NetSubObjects>();
        objects.m_SubObjects = (objects.m_SubObjects ?? Array.Empty<NetSubObjectInfo>()).Where(item => item == null || item.m_RequireOutsideConnection || !item.m_RequireElevated).Concat(new[] { ClarkStreetNetworkData.RepeatingPillarPlacement(pillar), ClarkStreetNetworkData.PillarPlacement(pillar), ClarkStreetNetworkData.MechanismPlacement(mechanism) }).ToArray();
        objects.active = true;
    }
}

// Embedded numerical arrays: Types_ClarkStreet_ClarkStreetNetworkAssembly_cs
internal static class Numeric_Types_ClarkStreet_ClarkStreetNetworkAssembly_cs
{
    static Numeric_Types_ClarkStreet_ClarkStreetNetworkAssembly_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_ClarkStreet_ClarkStreetNetworkAssembly_cs");
}
