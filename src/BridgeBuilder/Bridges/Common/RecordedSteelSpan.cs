using System;
using System.Threading.Tasks;
using Colossal.Mathematics;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;
using Unity.Mathematics;
using UnityEngine;

namespace BridgeBuilder.Bridges;

internal static class RecordedSteelSpan
{
    internal static async Task ConstructAsync(NetGeometryPrefab target, TowerFactory factory,
        float targetWidth, string style, string native, float[] data,
        Func<int, string, HardcodedNumbers> dataFor, Func<int, float3[]> originsFor,
        Func<int, Matrix4x4[]>? frameTransformsFor = null, float minimumHeight = 0f,
        bool appendSections = false, bool interpolateSourceChannels = false)
    {
        var half = (targetWidth - data[0]) / 2f;
        var palette = new Color[3];
        for (var i = 0; i < palette.Length; i++)
            palette[i] = new Color(data[5+4*i], data[6+4*i], data[7+4*i], data[8+4*i]);
        var root = factory.ResolveOriginal<RenderPrefab>(native + " Mesh");
        var sourceLods = new BridgeLodSources(root).Profile;
        var bias = sourceLods.m_Bias;
        var shadowBias = sourceLods.m_ShadowBias;
        var renders = new RenderPrefab[3];
        for (var lod = 0; lod < renders.Length; lod++)
        {
            var source = lod == 0 ? root : factory.ResolveOriginal<RenderPrefab>(native + "_LOD" + lod + " Mesh");
            var name = target.name + " " + style + "-LOD" + lod;
            var surfaces = await factory.CreateRecordedNetworkSurfacesAsync(source, name, palette);
            renders[lod] = await factory.CreateRecordedRenderAsync(source, name, half,
                new[] { dataFor(lod, "Displacement").F32 }, new[] { dataFor(lod, "Frames").F32 },
                xShearYCoefficients: new[] { dataFor(lod, "ShearY").F32 },
                xShearZCoefficients: new[] { dataFor(lod, "ShearZ").F32 },
                recordedOrigins: new[] { originsFor(lod) },
                sourceVertexIndices: interpolateSourceChannels ? null : new[] { dataFor(lod, "SourceVertices").I32 },
                recordedCornerIndices: interpolateSourceChannels ? null : new[] { dataFor(lod, "Corners").I32 },
                sourceTriangleVertices: interpolateSourceChannels ? new[] { dataFor(lod, "SourceTriangles").I32 } : null,
                sourceTriangleWeights: interpolateSourceChannels ? new[] { dataFor(lod, "Weights").F32 } : null,
                explicitTriangleIndices: interpolateSourceChannels ? new[] { dataFor(lod, "Corners").I32 } : null,
                sourceFaceIndices: interpolateSourceChannels ? new[] { dataFor(lod, "SourceFaces").I32 } : null,
                recordedFrameTransforms: frameTransformsFor == null ? null : new[] { frameTransformsFor(lod) },
                renderType: lod == 0 ? typeof(NetPiecePrefab) : typeof(RenderPrefab), receivingSurfaces: surfaces);
        }
        var levels = renders[0].AddComponent<LodProperties>();
        levels.m_Bias = bias;
        levels.m_ShadowBias = shadowBias;
        levels.m_LodMeshes = new[] { renders[1], renders[2] };
        var piece = (NetPiecePrefab)renders[0];
        piece.m_Layer = NetPieceLayer.Top;
        piece.m_Width = targetWidth + data[1] - data[0];
        piece.m_Length = data[2];
        piece.m_NodeOffset = 0f;
        piece.m_HeightRange = new Bounds1(minimumHeight, data[3]);
        piece.AddComponent<NetPieceTiling>().m_DisableTextureTiling = true;
        var pieceEntry = new NetPieceInfo
        {
            m_Piece = piece, m_RequireAll = new[] { NetPieceRequirements.Edge },
            m_RequireAny = Array.Empty<NetPieceRequirements>(), m_RequireNone = Array.Empty<NetPieceRequirements>()
        };
        var overhead = target.AddOrGetComponent<OverheadNetSections>();
        if (appendSections)
        {
            // Native composition lays distinct sections side by side. Co-located structural
            // render layers must share one section index, whose width is their maximum.
            var existing = overhead.m_Sections[0].m_Section;
            var pieces = new NetPieceInfo[existing.m_Pieces.Length + 1];
            Array.Copy(existing.m_Pieces, pieces, existing.m_Pieces.Length);
            pieces[existing.m_Pieces.Length] = pieceEntry;
            existing.m_Pieces = pieces;
        }
        else
        {
            var section = ScriptableObject.CreateInstance<NetSectionPrefab>();
            section.name = target.name + " " + style + "Section";
            section.m_SubSections = Array.Empty<NetSubSectionInfo>();
            section.m_Pieces = new[] { pieceEntry };
            factory.AdoptMovableSections(new PrefabBase[] { section });
            overhead.m_Sections = new[] { new NetSectionInfo
            {
                m_Section = section, m_Median = true, m_RequireAll = new[] { NetPieceRequirements.Elevated },
                m_RequireAny = Array.Empty<NetPieceRequirements>(), m_RequireNone = Array.Empty<NetPieceRequirements>()
            } };
        }
        // These authored modules contain only steel structure. The selected network retains
        // its own road, sidewalks, lanes, lights, supports, economy and unlock requirements.
        target.m_AggregateType = factory.ResolveOriginal<AggregateNetPrefab>("Bridge");
        var bridge = target.AddOrGetComponent<Bridge>();
        bridge.m_SegmentLength = data[2];
        bridge.m_Hanging = 0f;
        bridge.m_CanCurve = false;
        bridge.m_AllowMinimalLength = false;
        bridge.m_WaterFlow = BridgeWaterFlow.Any;
        bridge.m_BuildStyle = BridgeBuildStyle.Elevated;
        bridge.m_FixedSegments = Array.Empty<FixedNetSegmentInfo>();
    }
}
