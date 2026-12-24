using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BridgeBuilder.Bridges;
using Unity.Mathematics;
using UnityEngine;

namespace BridgeBuilder.Runtime;

internal sealed partial class BridgePreviewDrawList
{
    private async Task CloseSupportsAsync()
    {
        if (_supportDraws.Count == 0) return;
        // Snapshot each shared source once. Only detached arrays and matrices cross
        // the worker boundary, even if the preview is replaced during extraction.
        var sources = new Dictionary<Mesh,Vector3[]>();
        var slots = new Dictionary<(Mesh,int),int[]>();
        var inputs = new List<(Vector3[] Vertices, int[] Triangles, Matrix4x4 Placement)>();
        foreach (var draw in _supportDraws)
        {
            if (!sources.TryGetValue(draw.Mesh,out var vertices))
                sources.Add(draw.Mesh,vertices=draw.Mesh.vertices);
            var slot=(draw.Mesh,draw.SubMesh);
            if (!slots.TryGetValue(slot,out var indices))
                slots.Add(slot,indices=draw.Mesh.GetIndices(draw.SubMesh));
            inputs.Add((vertices,indices,draw.Transform));
        }
        var seats = _seats.ToArray();
        _seats.Clear();
        var faces = await GenerationWork.Background("preview support lower contours", token =>
        {
            var builder = new BridgePreviewBottom.Builder();
            for (int i=0;i<inputs.Count;i++)
            {
                token.ThrowIfCancellationRequested();
                var input=inputs[i];
                var points=new float3[input.Vertices.Length];
                foreach(int index in input.Triangles)
                    points[index]=input.Placement.MultiplyPoint3x4(input.Vertices[index]);
                builder.Add(points,input.Triangles,i);
            }
            foreach (var seat in seats) builder.Seat(seat.A,seat.B,seat.C);
            return builder.Finish();
        });
        foreach (var group in faces.GroupBy(f=>f.Part))
        {
            var source=_supportDraws[group.Key];
            var input=inputs[group.Key];
            var uv=new List<Vector4>();
            source.Mesh.GetUVs(0,uv);
            var colors=source.Mesh.colors32;
            var vertices=new List<BeamVertex>();
            var indices=new List<int>();
            Vector3 World(int index) => input.Placement.MultiplyPoint3x4(input.Vertices[index]);
            foreach (var face in group)
            {
                var a = World(face.Vertex);
                var b = World(face.Next);
                var third = World(face.Third);
                var selector = colors.Length > face.Vertex ? colors[face.Vertex] : new Color32(255,255,255,255);
                void Add(Vector3 point)
                {
                    var weights = BridgePreviewBottom.Weights(point, a, b, third);
                    var texture = uv.Count == 0 ? Vector4.zero :
                        uv[face.Vertex] * weights.x + uv[face.Next] * weights.y + uv[face.Third] * weights.z;
                    indices.Add(vertices.Count);
                    vertices.Add(new BeamVertex {
                        Position=point, NormalY=-32767, Tangent=math.asfloat(0x3fff),
                        Selector=selector, Texture=texture
                    });
                }
                Add(face.A); Add(face.B); Add(face.C);
            }
            var mesh=new Mesh {name="tmp_preview_support_bottom",hideFlags=HideFlags.HideAndDontSave};
            UploadCap(mesh,vertices,indices);
            mesh.RecalculateBounds();
            _draws.Add(new Draw(mesh,source.Material,0,Matrix4x4.identity,source.Properties));
            IncludeMeshView(mesh,Matrix4x4.identity);
            Encapsulate(mesh.bounds,Matrix4x4.identity,includeView:false);
        }
    }
}
