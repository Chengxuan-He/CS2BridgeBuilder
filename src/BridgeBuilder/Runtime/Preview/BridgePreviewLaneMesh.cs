using System;
using System.Collections.Generic;
using Colossal.Mathematics;
using BridgeBuilder.Bridges;

using Game.Prefabs;
using Game.Rendering;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace BridgeBuilder.Runtime;

/// <summary>Native lane mesh/material/curve batches for the isolated renderer.</summary>
internal sealed class BridgePreviewLaneMesh : IDisposable
{
    private readonly List<Mesh> _owned = new();
    private readonly struct Cut
    {
        internal readonly BridgePreviewLaneCut.Source Source;
        internal readonly MovableLaneDeformation.Input Deformation;
        internal Cut(BridgePreviewLaneCut.Source source, MovableLaneDeformation.Input deformation)
        {Source=source;Deformation=deformation;}
    }

    internal async System.Threading.Tasks.Task<bool> BuildAsync(BridgePreviewLanes.Lane[] lanes, bool leftHandTraffic, Matrix4x4 deckTransform,
        BridgePreviewRenderResources resources, List<BridgePreviewDrawList.Draw> draws, float2 domain)
    {
        var world = World.DefaultGameObjectInjectionWorld;
        if (world == null || !world.IsCreated) return false;
        var prefabs = world.GetExistingSystemManaged<PrefabSystem>();
        if (prefabs == null) return false;
        var sources = new Dictionary<Mesh, BridgePreviewLaneCut.Source>();
        var cuts = new List<Cut>();
        var targets = new List<Mesh>();
        var firstDraw = draws.Count;
        foreach (var lane in lanes)
        {
        await BridgeBuilder.Bridges.GenerationWork.Checkpoint("preview native lane snapshot");
        foreach (var part in lane.Prefab.m_Meshes ?? Array.Empty<NetLaneMeshInfo>())
        {
            // Edge and node lanes use their actual native safe/crossing/track/traffic flags.
            if ((BridgeBuilder.Bridges.MovableLaneVisuals.Requirements(part) & lane.RejectedSubMeshes) != 0) continue;
            var render = part.m_Mesh;
            if (!prefabs.TryGetEntity(render, out var entity) || !world.EntityManager.HasComponent<MeshData>(entity))
            {
                return false;
            }
            var data = world.EntityManager.GetComponentData<MeshData>(entity);
            var size = new float4(MathUtils.Size(data.m_Bounds), MathUtils.Center(data.m_Bounds).y);
            var curve = lane.Curve;
            if (curve.m_Length <= 0f) continue;
            if ((data.m_State & MeshFlags.Invert) != 0) curve.m_Bezier = MathUtils.Invert(curve.m_Bezier);
            var tiling = (data.m_State & MeshFlags.Tiling) != 0;
            var clipCount = 0;
            var count = tiling ? BatchDataHelpers.GetTileCount(curve, size.z, data.m_TilingCount, true, out clipCount) : 1;
            for (var tile = 0; tile < count; tile++)
            {
                var partCurve = curve;
                if (count > 1)
                {
                    // Native BatchDataSystem partitions the authored repeat
                    // count; for a non-quantized tile use equal length pieces.
                    var range = clipCount == 0 ? new float2(tile, tile + 1) / count :
                        (float2)(new int2(tile, tile + 1) * clipCount / count) / clipCount;
                    partCurve.m_Bezier = MathUtils.Cut(curve.m_Bezier, range);
                    partCurve.m_Length = curve.m_Length * (range.y - range.x);
                    if (partCurve.m_Length <= 0f) continue;
                }
                var scale = lane.CurveScale();
                var decal = (data.m_State & MeshFlags.Decal) != 0;
                var native = BatchDataHelpers.BuildTransformMatrix(partCurve, size, scale,
                    data.m_SmoothingDistance, decal, true);
                var affine = new float3x4(native.c0.xyz, native.c1.xyz, native.c2.xyz, native.c3.xyz);
                var properties = new MaterialPropertyBlock();
                properties.SetFloat("colossal_LodFade", 1f);
                properties.SetMatrix("colossal_CurveMatrix", BatchDataHelpers.BuildCurveMatrix(partCurve, affine, size, data.m_TilingCount));
                properties.SetVector("colossal_CurveScale", scale);
                properties.SetVector("colossal_CurveParams", lane.CurveParameters(size));
                properties.SetVector("colossal_CurveDeterioration", Vector4.zero);
                properties.SetVector("colossal_MeshSize", size);
                properties.SetFloat("_SmoothingDistance", data.m_SmoothingDistance);
                properties.SetFloat("colossal_LodDistanceFactor", RenderingUtils.CalculateDistanceFactor(data.m_MinLod));
                for (sbyte channel = 0; channel < 3; channel++)
                    properties.SetColor("colossal_ColorMask" + channel,
                        render.TryGet<ColorProperties>(out var colors) && colors.active ? colors.GetColor(0, channel).linear : Color.white);
                if (render.TryGet<DecalProperties>(out var decalProperties))
                {
                    properties.SetVector("colossal_TextureArea", new float4(decalProperties.m_TextureArea.min, decalProperties.m_TextureArea.max));
                    properties.SetFloat("colossal_DecalLayerMask", math.asfloat((int)decalProperties.m_LayerMask));
                }
                if (render.TryGet<CurveProperties>(out var curveProperties) && curveProperties.m_GeometryTiling)
                    properties.SetVector("colossal_DilationParams", data.m_TilingCount != 0 && curveProperties.m_StraightTiling ?
                        new float4(1f / data.m_TilingCount, .01f, 0f, 0f) : new float4(.1f, 10f, 0f, 0f));

                var materials = resources.Materials(render, lane: true);
                var meshes = resources.Meshes(render);
                var materialIndex = 0;
                foreach (var source in meshes)
                {
                    var mesh = UnityEngine.Object.Instantiate(source);
                    mesh.name = "tmp_native_lane_" + render.name;
                    mesh.hideFlags = HideFlags.HideAndDontSave;
                    _owned.Add(mesh);
                    if(!decal)
                    {
                        var batch=new BridgeBuilder.Bridges.MovableLaneVisuals.Batch(0,0,tile,lane.Prefab,render,
                            Array.Empty<Colossal.IO.AssetDatabase.SurfaceAsset>(),partCurve,data,size,scale,lane.CurveParameters(size));
                        if(!sources.TryGetValue(source,out var snapshot))
                            sources.Add(source,snapshot=BridgePreviewLaneCut.Snapshot(source));
                        cuts.Add(new Cut(snapshot,new BridgeBuilder.Bridges.MovableLaneDeformation.Input(batch)));
                        targets.Add(mesh);
                    }
                    if (!decal)
                    {
                        // Curved mesh positions are expanded by the shader. Give
                        // Unity expanded LOCAL culling bounds, not source bounds.
                        var min = math.min(math.min(partCurve.m_Bezier.a, partCurve.m_Bezier.b),
                            math.min(partCurve.m_Bezier.c, partCurve.m_Bezier.d)) - native.c3.xyz;
                        var max = math.max(math.max(partCurve.m_Bezier.a, partCurve.m_Bezier.b),
                            math.max(partCurve.m_Bezier.c, partCurve.m_Bezier.d)) - native.c3.xyz;
                        mesh.bounds = new Bounds((min + max) * .5f + new float3(0f, size.w, 0f), max - min + size.xyz);
                        for (var sub = 0; sub < mesh.subMeshCount; sub++)
                        {
                            var descriptor = mesh.GetSubMesh(sub);
                            descriptor.bounds = mesh.bounds;
                            mesh.SetSubMesh(sub, descriptor, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
                        }
                    }
                    var matrix = deckTransform * (Matrix4x4)native;
                    for (var sub = 0; sub < mesh.subMeshCount; sub++)
                    {
                        var material = materials[materialIndex++];
                        if (mesh.GetIndexCount(sub) == 0) continue;
                        draws.Add(new BridgePreviewDrawList.Draw(mesh, material, sub, matrix, properties,
                            source: "native-lane " + lane.Prefab.name + " render=" + render.name + " rejected=" + lane.RejectedSubMeshes));
                    }
                }
            }
        }
        }
        // One bounded detached batch; no worker/native round trip for every sleeper or rail tile.
        var inputs=cuts.ToArray();
        var results=await GenerationWork.Background("preview lane presentation batch",token=>
        {
            var output=new BridgePreviewLaneCut.Result?[inputs.Length];
            for(int i=0;i<inputs.Length;i++)
                output[i]=BridgePreviewLaneCut.Calculate(inputs[i].Source,inputs[i].Deformation,domain,token);
            return output;
        });
        for(int i=0;i<results.Length;i++)
        {
            if(results[i]==null)continue;
            await BridgeBuilder.Bridges.GenerationWork.Checkpoint("preview native lane publication");
            // Clipping rebuilds submeshes; retain the native curve's expanded culling bounds.
            var mesh=targets[i];var bounds=mesh.bounds;
            BridgePreviewLaneCut.Apply(mesh,inputs[i].Source,results[i]);
            mesh.bounds=bounds;
            for(int sub=0;sub<mesh.subMeshCount;sub++)
            {
                var descriptor=mesh.GetSubMesh(sub);descriptor.bounds=bounds;
                mesh.SetSubMesh(sub,descriptor,UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            }
        }
        for(int i=draws.Count-1;i>=firstDraw;i--)
            if(draws[i].Mesh.GetIndexCount(draws[i].SubMesh)==0)draws.RemoveAt(i);
        Mod.Log.Info($"Preview lane batch: lanes={lanes.Length}; sourceSnapshots={sources.Count}; cutInstances={inputs.Length}; workerJobs=1; draws={draws.Count-firstDraw}.");
        return true;
    }

    public void Dispose()
    {
        foreach (var mesh in _owned) if (mesh != null) UnityEngine.Object.DestroyImmediate(mesh);
        _owned.Clear();
    }
}
