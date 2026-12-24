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

    internal sealed class DeckSurfaces
    {
        internal Matrix4x4 Deck;
        internal (float Start,float End)[] Intervals = Array.Empty<(float,float)>();
        internal BridgePreviewBeamProfile.Strip[] Beam = Array.Empty<BridgePreviewBeamProfile.Strip>();
        internal Material[] BeamMaterials = Array.Empty<Material>();
        internal readonly float Start, End;
        internal readonly bool RaisedSides;
        internal BridgePreviewBeamProfile.Strip? First;
        internal BridgePreviewBeamProfile.Strip[] StartProfile = Array.Empty<BridgePreviewBeamProfile.Strip>();
        internal BridgePreviewBeamProfile.Strip[] EndProfile = Array.Empty<BridgePreviewBeamProfile.Strip>();
        internal Material[] WallMaterials = Array.Empty<Material>();
        internal Vector4? ConcreteUv;
        internal DeckSurfaces(float start, float end, PreviewSection section) { Start=start; End=end; RaisedSides=section == PreviewSection.RaisedSides; }
    }

    private async Task AddSolidEndsAsync(Mesh mesh, Material[] materials,
        BridgePreviewComposition.Piece[] pieces, List<BridgePreviewNetMesh.SourceFace> faces,
        MovableCompositionDeformation deformation, Matrix4x4 deck, DeckSurfaces ends,
        bool first, bool last)
    {
        var vertices = mesh.vertices;
        var selectors = mesh.colors32;
        var uv = new List<Vector4>();
        mesh.GetUVs(0, uv);
        var indices = Enumerable.Range(0, mesh.subMeshCount).Select(mesh.GetIndices).ToArray();
        var wall = pieces.Select(p => ends.RaisedSides
            ? (p.Composition.m_PieceFlags & NetPieceFlags.AsymmetricMeshX) != 0
            : (p.Composition.m_SectionFlags & NetSectionFlags.Overhead) != 0).ToArray();
        var profiles = await GenerationWork.Background("waterfront presentation cuts", () =>
        {
            var points = new Vector3[vertices.Length];
            for (int i = 0; i < points.Length; i++)
                points[i] = deformation.Evaluate(vertices[i], Vector3.up, new Vector4(1,0,0,1), uv[i], selectors[i]).Position;
            float min = float.PositiveInfinity, max = float.NegativeInfinity;
            int cursor = 0;
            foreach (var list in indices)
                for (int t = 0; t < list.Length; t += 3)
                    if (wall[faces[cursor++].Piece])
                        for (int k = 0; k < 3; k++)
                        {
                            var z = points[list[t+k]].z;
                            min = Math.Min(min,z);
                            max = Math.Max(max,z);
                        }
            var near = new List<BridgePreviewBeamProfile.Edge>();
            var far = new List<BridgePreviewBeamProfile.Edge>();
            Vector4? concrete = null;
            float lowest = float.PositiveInfinity;
            int face = 0;
            for (int slot = 0; slot < indices.Length; slot++)
            {
                var list = indices[slot];
                for (int t = 0; t < list.Length; t += 3, face++)
                {
                    if (!wall[faces[face].Piece]) continue;
                    // At a cut the native concrete's U is constant. Recover both atlas
                    // axes from the adjacent longitudinal triangle, not just the cut edge.
                    if (!ends.RaisedSides)
                    {
                        int a = list[t], b = list[t+1], c = list[t+2];
                        float y = Math.Min(points[a].y, Math.Min(points[b].y, points[c].y));
                        if (y < lowest && Math.Max(points[a].y, Math.Max(points[b].y, points[c].y)) > y)
                        {
                            Vector4 Sample(int i) => deformation.Evaluate(vertices[i], Vector3.up,
                                new Vector4(1,0,0,1), uv[i], selectors[i]).UV;
                            var u = Sample(a); var v = Sample(b); var w = Sample(c);
                            var lo = Vector4.Min(u, Vector4.Min(v,w));
                            var hi = Vector4.Max(u, Vector4.Max(v,w));
                            if (hi.x > lo.x && hi.y > lo.y && lo.y >= 0 && hi.y < 1)
                            {
                                lowest = y;
                                concrete = new Vector4(lo.x,lo.y,hi.x,hi.y);
                            }
                        }
                    }
                    for (int e = 0; e < 3; e++)
                    {
                        int a = list[t+e], b = list[t+(e+1)%3];
                        var p = points[a]; var q = points[b];
                        if (Math.Abs(p.z-q.z) > .0001f || Math.Abs(p.y-q.y) < .0001f) continue;
                        var edge = new BridgePreviewBeamProfile.Edge(new float2(p.y,-p.x), new float2(q.y,-q.x),
                            uv[a], uv[b], slot, 0);
                        if (first && Math.Abs(p.z-min) < .001f) near.Add(edge);
                        if (last && Math.Abs(p.z-max) < .001f) far.Add(edge);
                    }
                }
            }
            return (Start: BridgePreviewBeamProfile.Waterfront(near), End: BridgePreviewBeamProfile.Waterfront(far), Concrete: concrete);
        });
        Matrix4x4 Cut(float z) => deck * Matrix4x4.Translate(new Vector3(0,0,z))
            * Matrix4x4.Rotate(Quaternion.Euler(0,0,90)) * Matrix4x4.Rotate(Quaternion.Euler(-90,0,0));
        if (profiles.Start.Length != 0)
        {
            ends.First = profiles.Start[0];
            ends.StartProfile = profiles.Start;
            ends.WallMaterials = materials;
            ends.ConcreteUv = profiles.Concrete;
            DrawCut(profiles.Start, materials, Cut(ends.Start), true, profiles.Concrete);
        }
        if (profiles.End.Length == 0) return;
        ends.EndProfile = profiles.End;
        if (ends.StartProfile.Length == 0)
        {
            ends.WallMaterials = materials;
            ends.ConcreteUv = profiles.Concrete;
        }
        DrawCut(profiles.End, materials, Cut(ends.End), false, profiles.Concrete);
        if (ends.First is not BridgePreviewBeamProfile.Strip start) return;
        var end = profiles.End[0];
        // Both end profiles use the same foundation elevation on the flat course.
        if (Math.Abs(start.A.x - end.A.x) > .001f) return;
        var floor = BridgePreviewBeamProfile.Floor(start, end, ends.Start, ends.End);
        _bottoms.Add(() => DrawCut(new[] { floor }, materials,
            deck * Matrix4x4.Translate(new Vector3(0,start.A.x,0)), false, profiles.Concrete));
    }

    private async Task AddBeamCapAsync(Mesh source, Material[] materials,
        BridgePreviewComposition.Piece[] pieces, List<BridgePreviewNetMesh.SourceFace> faces,
        MovableCompositionDeformation deformation, Matrix4x4 deck, float station, bool reverse, DeckSurfaces? receiver)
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
        if (receiver != null && receiver.Beam.Length == 0)
        {
            receiver.Beam = strips;
            receiver.BeamMaterials = materials;
        }
        DrawCut(strips, materials, deck * Matrix4x4.Translate(new Vector3(0,0,station))
            * Matrix4x4.Rotate(Quaternion.Euler(-90,0,0)), reverse);
    }

    private void UploadCap(Mesh mesh,List<BeamVertex> vertex,List<int> triangles)
    {
        _beamCapMeshes.Add(mesh);
        // Same packed normal/tangent protocol as the original native beam: downward
        // normal (0,-32767) and +X tangent bits 0x3fff were verified in the captured mesh.
        if(vertex.Count>65535) mesh.indexFormat=IndexFormat.UInt32;
        mesh.SetVertexBufferParams(vertex.Count,
            new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
            new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.SNorm16,2),
            new VertexAttributeDescriptor(VertexAttribute.Tangent,VertexAttributeFormat.Float32,1),
            new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,4));
        mesh.SetVertexBufferData(vertex.ToArray(),0,0,vertex.Count);
        mesh.SetTriangles(triangles,0,false);
    }

    private void DrawCut(BridgePreviewBeamProfile.Strip[] strips, Material[] materials, Matrix4x4 transform, bool reverse, Vector4? concrete = null)
    {
        float minX=strips.Min(s=>Math.Min(s.A.x,s.D.x)),maxX=strips.Max(s=>Math.Max(s.B.x,s.C.x));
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
                    if (concrete is Vector4 atlas)
                    {
                        original.x = Mathf.Lerp(atlas.x, atlas.z, (p.y-minY)/(maxY-minY));
                        // A negative V selects the native fixed-atlas path (frac).
                        original.y = Mathf.Lerp(atlas.y, atlas.w, x) - 1f;
                    }
                    vertex.Add(new BeamVertex{
                        Position=new Vector3(x,0,(p.y-minY)/(maxY-minY)),
                        NormalX=0,NormalY=(short)(reverse?32767:-32767),
                        Tangent=math.asfloat(0x3fff),Selector=new Color32(0,2,0,0),
                        Texture=new Vector4(original.x,original.y,x,original.w)});
                }
                triangles.AddRange(strip.Indices(reverse).Select(i=>first+i));
            }
            var mesh=new Mesh{name="tmp_preview_beam_cross_section",hideFlags=HideFlags.HideAndDontSave};
            UploadCap(mesh,vertex,triangles);
            var bounds=new Bounds(new Vector3((minX+maxX)*.5f,0,(minY+maxY)*.5f),new Vector3(maxX-minX,0,maxY-minY));
            mesh.bounds=bounds;
            var descriptor=mesh.GetSubMesh(0);descriptor.bounds=bounds;
            mesh.SetSubMesh(0,descriptor,UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            _draws.Add(new Draw(mesh,materials[group.Key],0,transform,properties,bounds,"preview-only beam cross-section"));
            var view=Matrix4x4.Rotate(Quaternion.Inverse(BridgePreviewCamera.ViewRotation))*transform;
            foreach(var strip in group)
                foreach(var p in new[]{strip.A,strip.B,strip.C,strip.D})
                    IncludeView(new Bounds(view.MultiplyPoint3x4(new Vector3(p.x,0,p.y)),Vector3.zero));
            Encapsulate(bounds,transform,includeView:false);
        }
    }
}
