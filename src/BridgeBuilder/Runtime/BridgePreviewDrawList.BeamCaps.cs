using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using BridgeBuilder.Bridges;
using Game.Prefabs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace BridgeBuilder.Runtime;

internal sealed partial class BridgePreviewDrawList
{
    private readonly List<Mesh> _beamCapMeshes = new();
    [StructLayout(LayoutKind.Sequential)]
    private struct BeamVertex
    {
        internal Vector3 Position;
        internal short NormalX,NormalY;
        internal float Tangent;
        internal Color32 Selector;
        internal Vector4 Texture;
    }

    private async Task AddBeamCapAsync(Mesh source, Material[] materials,
        BridgePreviewComposition.Piece[] pieces, List<BridgePreviewNetMesh.SourceFace> faces,
        MovableCompositionDeformation deformation, Matrix4x4 deck, float station, bool reverse)
    {
        var positions=source.vertices;var selectors=source.colors32;
        var uv=new List<Vector4>();source.GetUVs(0,uv);
        var indices=Enumerable.Range(0,source.subMeshCount).Select(source.GetIndices).ToArray();
        var flags=pieces.Select(p=>(p.Composition.m_SectionFlags,p.Composition.m_PieceFlags)).ToArray();
        var strips=await GenerationWork.Background("preview beam cross-section",()=>
        {
            var points=new Vector3[positions.Length];
            for(int i=0;i<points.Length;i++)points[i]=deformation.Evaluate(positions[i],Vector3.up,
                new Vector4(1,0,0,1),uv[i],selectors[i]).Position;
            var edges=new List<BridgePreviewBeamProfile.Edge>();int face=0;
            for(int slot=0;slot<indices.Length;slot++)
            {
                var list=indices[slot];
                for(int t=0;t<list.Length;t+=3,face++)
                {
                    var flag=flags[faces[face].Piece];
                    if((flag.m_SectionFlags&NetSectionFlags.Overhead)!=0)continue;
                    int role=(flag.m_PieceFlags&NetPieceFlags.Surface)!=0?1:
                        (flag.m_PieceFlags&NetPieceFlags.Bottom)!=0?2:0;
                    for(int e=0;e<3;e++)
                    {
                        int a=list[t+e],b=list[t+(e+1)%3];
                        if(Math.Abs(points[a].z-station)>.0001f || Math.Abs(points[b].z-station)>.0001f)continue;
                        var pa=new float2(points[a].x,points[a].y);var pb=new float2(points[b].x,points[b].y);
                        if(math.lengthsq(pa-pb)<1e-10f)continue;
                        edges.Add(new(pa,pb,uv[a],uv[b],slot,role));
                    }
                }
            }
            return BridgePreviewBeamProfile.Build(edges);
        });
        if(strips.Length==0)return; // Open sheets and already closed end meshes have no new solid contour.
        float minX=strips.Min(s=>Math.Min(s.A.x,s.B.x)),maxX=strips.Max(s=>Math.Max(s.A.x,s.B.x));
        float minY=strips.Min(s=>Math.Min(s.A.y,s.B.y)),maxY=strips.Max(s=>Math.Max(s.C.y,s.D.y));
        var properties=new MaterialPropertyBlock();
        Matrix4x4 Line(float x)
        {
            float h=maxY-minY;
            return new Matrix4x4(new Vector4(x,0,minY,0),new Vector4(x,0,minY+h/3,h/3),
                new Vector4(x,0,minY+2*h/3,2*h/3),new Vector4(x,0,maxY,h));
        }
        properties.SetMatrix("colossal_CompositionMatrix0",Line(minX));
        properties.SetMatrix("colossal_CompositionMatrix2",Line(maxX));
        properties.SetFloat("colossal_LodFade",1);
        var transform=deck*Matrix4x4.Translate(new Vector3(0,0,station))*Matrix4x4.Rotate(Quaternion.Euler(-90,0,0));
        foreach(var group in strips.GroupBy(s=>s.Source.Material))
        {
            var vertex=new List<BeamVertex>();var triangles=new List<int>();
            foreach(var strip in group)
            {
                int first=vertex.Count;
                foreach(var p in new[]{strip.A,strip.B,strip.C,strip.D})
                {
                    float x=(p.x-minX)/(maxX-minX);var original=strip.Source.Texture(p.x);
                    // Rotate the existing longitudinal sampling field onto the cut height.
                    // U remains in this beam material's actual atlas domain; no texture is made.
                    vertex.Add(new BeamVertex{
                        Position=new Vector3(x,0,(p.y-minY)/(maxY-minY)),
                        NormalX=0,NormalY=(short)(reverse?32767:-32767),
                        Tangent=math.asfloat(0x3fff),Selector=new Color32(0,2,0,0),
                        Texture=new Vector4(original.x,original.y,x,original.w)});
                }
                triangles.AddRange(strip.Indices(reverse).Select(i=>first+i));
            }
            var mesh=new Mesh{name="tmp_preview_beam_cross_section",hideFlags=HideFlags.HideAndDontSave};
            _beamCapMeshes.Add(mesh);
            // Same packed normal/tangent protocol as the original native beam: downward
            // normal (0,-32767) and +X tangent bits 0x3fff were verified in the captured mesh.
            mesh.SetVertexBufferParams(vertex.Count,
                new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
                new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.SNorm16,2),
                new VertexAttributeDescriptor(VertexAttribute.Tangent,VertexAttributeFormat.Float32,1),
                new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,4));
            mesh.SetVertexBufferData(vertex.ToArray(),0,0,vertex.Count);
            mesh.SetTriangles(triangles,0,false);
            var bounds=new Bounds(new Vector3((minX+maxX)*.5f,0,(minY+maxY)*.5f),new Vector3(maxX-minX,0,maxY-minY));
            mesh.bounds=bounds;
            var descriptor=mesh.GetSubMesh(0);descriptor.bounds=bounds;
            mesh.SetSubMesh(0,descriptor,UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            _draws.Add(new Draw(mesh,materials[group.Key],0,transform,properties,bounds,"preview-only beam cross-section"));
            var view=Matrix4x4.Rotate(Quaternion.Inverse(BridgePreviewCamera.ViewRotation))*deck;
            foreach(var strip in group)
                foreach(var p in new[]{strip.A,strip.B,strip.C,strip.D})
                    IncludeView(new Bounds(view.MultiplyPoint3x4(new Vector3(p.x,p.y,station)),Vector3.zero));
            Encapsulate(bounds,transform,includeView:false);
        }
    }
}
