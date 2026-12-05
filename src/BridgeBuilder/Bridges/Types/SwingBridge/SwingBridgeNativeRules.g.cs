// Generated from SwingBridge.cok revision 1 native root dependencies.
using System;
using System.Collections.Generic;
using System.Linq;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;
using Unity.Mathematics;

namespace BridgeBuilder.Bridges;
internal static class SwingBridgeNativeRules
{
    private static HardcodedNumbers N => HardcodedNumbers.Load("Types_SwingBridge_Rules");

    internal static bool ApplyUnlocks(NetGeometryPrefab target, ExportReport report, List<PrefabBase> created) => MovableUnlockInputs.Apply(target, report, created, Dependencies, RequireAll, RequireAny, false);
    private static readonly PrefabID[] Dependencies = new PrefabID[]
    {
        new PrefabID("NetSectionPrefab", "LiftBridge02 Side 0.3"),
        new PrefabID("NetSectionPrefab", "LiftBridge02 Side 0.3"),
        new PrefabID("NetSectionPrefab", "LiftBridge02 Side 0.3"),
        new PrefabID("NetSectionPrefab", "LiftBridge02 Shoulder 1"),
        new PrefabID("NetSectionPrefab", "LiftBridge02 Shoulder 1"),
        new PrefabID("NetSectionPrefab", "LiftBridge02 Shoulder 1"),
        new PrefabID("NetSectionPrefab", "LiftBridge02 Track Section 4"),
        new PrefabID("NetSectionPrefab", "LiftBridge02 Track Section 4"),
        new PrefabID("NetSectionPrefab", "LiftBridge02 Track Section 4"),
        new PrefabID("NetSectionPrefab", "Train Median 0"),
        new PrefabID("NetSectionPrefab", "LiftBridge02 Track Section 4"),
        new PrefabID("NetSectionPrefab", "LiftBridge02 Track Section 4"),
        new PrefabID("NetSectionPrefab", "LiftBridge02 Track Section 4"),
        new PrefabID("NetSectionPrefab", "LiftBridge02 Shoulder 1"),
        new PrefabID("NetSectionPrefab", "LiftBridge02 Shoulder 1"),
        new PrefabID("NetSectionPrefab", "LiftBridge02 Shoulder 1"),
        new PrefabID("NetSectionPrefab", "LiftBridge02 Side 0.3"),
        new PrefabID("NetSectionPrefab", "LiftBridge02 Side 0.3"),
        new PrefabID("NetSectionPrefab", "LiftBridge02 Side 0.3"),
        new PrefabID("AggregateNetPrefab", "Bridge"),
        new PrefabID("ServicePrefab", "Transportation"),
        new PrefabID("UIAssetCategoryPrefab", "TransportationTrain"),
        new PrefabID("ContentPrefab", "BridgesAndPorts"),
        new PrefabID("EffectPrefab", "LiftBridgeWorkingSFX"),
        new PrefabID("AssetPackPrefab", "BridgesAndPorts_AssetPack"),
    };
    private static readonly PrefabID[] RequireAll = new PrefabID[]
    {
        new PrefabID("FeaturePrefab", "TransportationTrain"),
    };
    private static readonly PrefabID[] RequireAny = new PrefabID[]
    {
    };
    internal static void Apply(NetGeometryPrefab target, TowerFactory factory)
    {
        target.m_MaxSlopeSteepness = N.F32[Numeric_Types_SwingBridge_SwingBridgeNativeRules_g_cs.Values.I32[0]];
        var content = target.AddOrGetComponent<ContentPrerequisite>();
        content.m_ContentPrerequisite = factory.ResolveOriginal<ContentPrefab>("BridgesAndPorts");
        var effects = target.AddOrGetComponent<EffectSource>();
        effects.m_Effects = effects.m_Effects == null ? new List<EffectSource.EffectSettings>() : new List<EffectSource.EffectSettings>(effects.m_Effects);
        var nativeEffect = factory.ResolveOriginal<EffectPrefab>("LiftBridgeWorkingSFX");
        if (!effects.m_Effects.Any(item => item.m_Effect == nativeEffect))
            effects.m_Effects.Add(new EffectSource.EffectSettings { m_Effect = nativeEffect, m_PositionOffset = new float3(N.F32[Numeric_Types_SwingBridge_SwingBridgeNativeRules_g_cs.Values.I32[1]], N.F32[Numeric_Types_SwingBridge_SwingBridgeNativeRules_g_cs.Values.I32[2]], N.F32[Numeric_Types_SwingBridge_SwingBridgeNativeRules_g_cs.Values.I32[3]]), m_Rotation = new quaternion(N.F32[Numeric_Types_SwingBridge_SwingBridgeNativeRules_g_cs.Values.I32[4]], N.F32[Numeric_Types_SwingBridge_SwingBridgeNativeRules_g_cs.Values.I32[5]], N.F32[Numeric_Types_SwingBridge_SwingBridgeNativeRules_g_cs.Values.I32[6]], N.F32[Numeric_Types_SwingBridge_SwingBridgeNativeRules_g_cs.Values.I32[7]]), m_Scale = new float3(N.F32[Numeric_Types_SwingBridge_SwingBridgeNativeRules_g_cs.Values.I32[8]], N.F32[Numeric_Types_SwingBridge_SwingBridgeNativeRules_g_cs.Values.I32[9]], N.F32[Numeric_Types_SwingBridge_SwingBridgeNativeRules_g_cs.Values.I32[10]]), m_Intensity = N.F32[Numeric_Types_SwingBridge_SwingBridgeNativeRules_g_cs.Values.I32[11]], m_ParentMesh = N.I32[Numeric_Types_SwingBridge_SwingBridgeNativeRules_g_cs.Values.I32[12]], m_AnimationIndex = N.I32[Numeric_Types_SwingBridge_SwingBridgeNativeRules_g_cs.Values.I32[13]] });
    }
}

// Embedded numerical arrays: Types_SwingBridge_SwingBridgeNativeRules_g_cs
internal static class Numeric_Types_SwingBridge_SwingBridgeNativeRules_g_cs
{
    static Numeric_Types_SwingBridge_SwingBridgeNativeRules_g_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_SwingBridge_SwingBridgeNativeRules_g_cs");
}
