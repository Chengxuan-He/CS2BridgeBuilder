using System;
using System.Linq;
using System.Threading.Tasks;
using Game.Prefabs;
using State = Game.Prefabs.NetPieceRequirements;

namespace BridgeBuilder.Bridges;
internal sealed partial class DamBridgeGenerator
{
    // The native dam has no terrain skirt along its running edges. A skirt
    // lowered to the riverbed covers both the intakes and the spillway.
    private static void RestrictTerrainSides(NetSectionInfo[] sections)
    {
        foreach (var slot in sections)
        {
            var name = slot.m_Section?.name;
            if (!SectionNames.IsSide(name) && name != "BikeSideSection 0" && name != "Invisible Edge Section 0")
                continue;
            slot.m_RequireAny = new[]
            {
                State.Intersection,
                State.DeadEnd,
                State.Front
            };
        }
    }

    // Both anchors follow the electrical bank. Each render contains two
    // disconnected banks. Its positive local X points towards the control
    // room after the two authored rotations, so that bank needs the full delta.
    private static async Task MoveBankAsync(TowerFactory factory, ObjectGeometryPrefab building, float delta, bool start)
    {
        var slot = building.m_Meshes.Single();
        var source = (RenderPrefab)slot.m_Mesh;
        var levels = BridgeLodSources.Levels(source, Numeric_Types_Dam_DamBridgeGenerator_Banks_cs.Values.I32[0]);
        var renders = new RenderPrefab[levels.Length];
        for (var i = Numeric_Types_Dam_DamBridgeGenerator_Banks_cs.Values.I32[1]; i < levels.Length; i++)
        {
            var weights = BankWeights(start, i);
            if (levels[i].meshCount != weights.Length || levels[i].vertexCount != weights.Sum(w => w.Length))
                throw new InvalidOperationException("Unexpected hydroelectric mesh layout: " + levels[i].name);
            var name = building.name + "_Mesh" + (i == Numeric_Types_Dam_DamBridgeGenerator_Banks_cs.Values.I32[2] ? "" : "_LOD" + i);
            renders[i] = await factory.CreateRecordedRenderAsync(levels[i], name, delta, weights);
        }

        var profile = source.GetComponent<LodProperties>();
        var lod = renders[Numeric_Types_Dam_DamBridgeGenerator_Banks_cs.Values.I32[3]].AddComponent<LodProperties>();
        lod.m_LodMeshes = renders.Skip(Numeric_Types_Dam_DamBridgeGenerator_Banks_cs.Values.I32[4]).ToArray();
        lod.m_Bias = profile.m_Bias;
        lod.m_ShadowBias = profile.m_ShadowBias;
        slot.m_Mesh = renders[Numeric_Types_Dam_DamBridgeGenerator_Banks_cs.Values.I32[5]];
        // Subobjects use building coordinates. The terminal mesh is rotated
        // half a turn relative to its building. Leave cables and lanes on the
        // electrical bank at their authored positions relative to the anchor.
        var shift = start ? delta : -delta;
        foreach (var prop in building.GetComponent<ObjectSubObjects>().m_SubObjects)
            prop.m_Position.x += shift;
        if (!start)
            return;
        foreach (var area in building.GetComponent<ObjectSubAreas>().m_SubAreas)
            for (var i = Numeric_Types_Dam_DamBridgeGenerator_Banks_cs.Values.I32[6]; i < area.m_NodePositions.Length; i++)
                area.m_NodePositions[i].x += shift;
        foreach (var lot in building.GetComponent<BuildingTerraformOverride>().m_AdditionalSmoothAreas)
        {
            lot.m_Area.min.x += shift;
            lot.m_Area.max.x += shift;
        }

        // The only plant effect attached to the control room is slot two.
        building.GetComponent<EffectSource>().m_Effects[Numeric_Types_Dam_DamBridgeGenerator_Banks_cs.Values.I32[7]].m_PositionOffset.x += shift;
    }

    private static float[][] BankWeights(bool start, int level) => (start, level) switch
    {
        (true, 0) => new[]
        {
            HardcodedNumbers.Load("Types_Dam_Plant0").F32,
            HardcodedNumbers.Load("Types_Dam_Plant0Glass").F32
        },
        (true, 1) => new[]
        {
            HardcodedNumbers.Load("Types_Dam_Plant1").F32,
            HardcodedNumbers.Load("Types_Dam_Plant1Glass").F32
        },
        (true, 2) => new[]
        {
            HardcodedNumbers.Load("Types_Dam_Plant2").F32
        },
        (false, 0) => new[]
        {
            HardcodedNumbers.Load("Types_Dam_Extension0").F32
        },
        (false, 1) => new[]
        {
            HardcodedNumbers.Load("Types_Dam_Extension1").F32
        },
        (false, 2) => new[]
        {
            HardcodedNumbers.Load("Types_Dam_Extension2").F32
        },
        _ => throw new InvalidOperationException("Unknown hydroelectric building level.")};
}

// Embedded numerical arrays: Types_Dam_DamBridgeGenerator_Banks_cs
internal static class Numeric_Types_Dam_DamBridgeGenerator_Banks_cs
{
    static Numeric_Types_Dam_DamBridgeGenerator_Banks_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_Dam_DamBridgeGenerator_Banks_cs");
}
