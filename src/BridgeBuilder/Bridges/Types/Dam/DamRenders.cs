using System.Threading.Tasks;
using Colossal.Mathematics;
using Game.Prefabs;
using Unity.Mathematics;

namespace BridgeBuilder.Bridges;
// Each of the three native pieces has one render and no authored lower meshes.
internal sealed class DamRenders : MovableSourceRenders
{
    internal async Task<NetPiecePrefab> Build(TowerFactory factory, string owner, string role, string geometry, float delta, HardcodedNumbers network)
    {
        var(descriptor, displacement, frames) = role switch
        {
            "Dam" => (HardcodedNumbers.Load("Types_Dam_DamDescriptor"), HardcodedNumbers.Load("Types_Dam_DamDisplacement"), HardcodedNumbers.Load("Types_Dam_DamFrames")),
            "End" => (HardcodedNumbers.Load("Types_Dam_EndDescriptor"), HardcodedNumbers.Load("Types_Dam_EndDisplacement"), HardcodedNumbers.Load("Types_Dam_EndFrames")),
            "Spillway" => (HardcodedNumbers.Load("Types_Dam_SpillwayDescriptor"), HardcodedNumbers.Load("Types_Dam_SpillwayDisplacement"), HardcodedNumbers.Load("Types_Dam_SpillwayFrames")),
            _ => throw new System.InvalidOperationException("Unknown hydroelectric section " + role)};
        var v = descriptor.F32;
        var counts = descriptor.I32;
        var source = Create<NetPiecePrefab>("Hydroelectric_Power_Plant_01 " + role + " Piece", geometry, new[] { "93e741d5d80d52f5db2cf5b7942291c5" }, new Bounds3(new float3(v[Numeric_Types_Dam_DamRenders_cs.Values.I32[0]], v[Numeric_Types_Dam_DamRenders_cs.Values.I32[1]], v[Numeric_Types_Dam_DamRenders_cs.Values.I32[2]]), new float3(v[Numeric_Types_Dam_DamRenders_cs.Values.I32[3]], v[Numeric_Types_Dam_DamRenders_cs.Values.I32[4]], v[Numeric_Types_Dam_DamRenders_cs.Values.I32[5]])), counts[Numeric_Types_Dam_DamRenders_cs.Values.I32[6]], counts[Numeric_Types_Dam_DamRenders_cs.Values.I32[7]], counts[Numeric_Types_Dam_DamRenders_cs.Values.I32[8]], v[Numeric_Types_Dam_DamRenders_cs.Values.I32[9]]);
        var piece = await factory.CreateRecordedRenderAsync(source, owner + "-Dam-" + role, delta / Numeric_Types_Dam_DamRenders_cs.Values.F32[0], new[] { displacement.F32 }, new[] { frames.F32 });
        var f = network.F32;
        piece.m_Layer = NetPieceLayer.Top;
        piece.m_Width = f[Numeric_Types_Dam_DamRenders_cs.Values.I32[10]] + delta;
        piece.m_Length = v[Numeric_Types_Dam_DamRenders_cs.Values.I32[11]];
        piece.m_HeightRange = new Bounds1(f[Numeric_Types_Dam_DamRenders_cs.Values.I32[12]], f[Numeric_Types_Dam_DamRenders_cs.Values.I32[13]]);
        piece.m_WidthOffset = piece.m_NodeOffset = piece.m_SideConnectionOffset = Numeric_Types_Dam_DamRenders_cs.Values.F32[1];
        piece.m_SurfaceHeights = float4.zero;
        var asymmetric = piece.AddOrGetComponent<AsymmetricPieceMesh>();
        asymmetric.m_Sideways = true;
        asymmetric.m_Lengthwise = role == "End";
        var vertices = piece.AddOrGetComponent<MovePieceVertices>();
        vertices.m_LowerBottomToTerrain = true;
        vertices.m_RaiseTopToTerrain = vertices.m_SmoothTopNormal = false;
        var terrain = piece.AddOrGetComponent<NetTerrainPiece>();
        terrain.m_WidthOffset = new float2(f[Numeric_Types_Dam_DamRenders_cs.Values.I32[14]]);
        terrain.m_ClipHeightOffset = new float2(role == "End" ? Numeric_Types_Dam_DamRenders_cs.Values.F32[2] : f[Numeric_Types_Dam_DamRenders_cs.Values.I32[15]], Numeric_Types_Dam_DamRenders_cs.Values.I32[16]);
        terrain.m_MinHeightOffset = float3.zero;
        terrain.m_MaxHeightOffset = new float3(f[Numeric_Types_Dam_DamRenders_cs.Values.I32[17]], role == "End" ? Numeric_Types_Dam_DamRenders_cs.Values.F32[3] : role == "Spillway" ? f[Numeric_Types_Dam_DamRenders_cs.Values.I32[18]] : f[Numeric_Types_Dam_DamRenders_cs.Values.I32[19]], f[Numeric_Types_Dam_DamRenders_cs.Values.I32[20]]);
        var cost = piece.AddOrGetComponent<PlaceableNetPiece>();
        cost.m_ConstructionCost = network.U32[Numeric_Types_Dam_DamRenders_cs.Values.I32[21]];
        cost.m_ElevationCost = network.U32[Numeric_Types_Dam_DamRenders_cs.Values.I32[22]];
        cost.m_UpkeepCost = f[Numeric_Types_Dam_DamRenders_cs.Values.I32[23]];
        piece.AddOrGetComponent<NetPieceTiling>().m_DisableTextureTiling = true;
        return piece;
    }
}

// Embedded numerical arrays: Types_Dam_DamRenders_cs
internal static class Numeric_Types_Dam_DamRenders_cs
{
    static Numeric_Types_Dam_DamRenders_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_Dam_DamRenders_cs");
}
