using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using BridgeBuilder.Bridges;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace BridgeBuilder.Runtime;

// Clip only private lane triangles to the presentation course. The original curve,
// material and encoded source coordinates remain the shader inputs (including phase).
internal static class BridgePreviewLaneCut
{
    internal sealed class Source
    {
        internal readonly Vector3[] Positions;
        internal readonly VertexAttributeDescriptor[] Attributes;
        internal readonly int[] Offsets, Strides;
        internal readonly byte[][] Streams;
        internal readonly int[][] Indices;

        internal Source(Vector3[] positions, VertexAttributeDescriptor[] attributes, int[] offsets,
            int[] strides, byte[][] streams, int[][] indices)
        {
            Positions=positions;Attributes=attributes;Offsets=offsets;Strides=strides;Streams=streams;Indices=indices;
        }
    }

    internal static Source Snapshot(Mesh mesh)
    {
        var positions=mesh.vertices;
        var attributes=mesh.GetVertexAttributes();
        var offsets=attributes.Select(a=>mesh.GetVertexAttributeOffset(a.attribute)).ToArray();
        var strides=Enumerable.Range(0,mesh.vertexBufferCount).Select(mesh.GetVertexBufferStride).ToArray();
        byte[][] streams;
        using(var data=Mesh.AcquireReadOnlyMeshData(mesh))
            streams=Enumerable.Range(0,mesh.vertexBufferCount).Select(i=>data[0].GetVertexData<byte>(i).ToArray()).ToArray();
        return new Source(positions,attributes,offsets,strides,streams,
            Enumerable.Range(0,mesh.subMeshCount).Select(mesh.GetIndices).ToArray());
    }

    internal sealed class Result
    {
        internal readonly byte[][] Streams;
        internal readonly int[][] Indices;
        internal Result(byte[][] streams,int[][] indices){Streams=streams;Indices=indices;}
    }

    // Detached inputs only. Each native source is snapshotted once for this deck batch.
    internal static Result? Calculate(Source source, MovableLaneDeformation.Input deformation, float2 domain,
        CancellationToken token = default)
    {
            token.ThrowIfCancellationRequested();
            var positions=source.Positions;var attributes=source.Attributes;var offsets=source.Offsets;
            var strides=source.Strides;var streams=source.Streams;var indices=source.Indices;
            float Station(Vector3 p)=>MovableLaneDeformation.EvaluateInput(deformation,
                new MovableRoadGeometry.Vertex(p,Vector3.up,new Vector4(1,0,0,1),Vector4.zero,Color.white),v=>v.y).Position.z;
            // A single outlying vertex requires clipping. No per-occurrence station
            // array is needed, and a superseded deck can stop during a large tile.
            var inside = true;
            for (int i = 0; i < positions.Length; i++)
            {
                if ((i & 1023) == 0) token.ThrowIfCancellationRequested();
                var z = Station(positions[i]);
                if (z >= domain.x && z <= domain.y) continue;
                inside = false;
                break;
            }
            if (inside) return null;
            var corners=new List<int>();var weights=new List<float>();
            var polygon=new List<float3>(6);var scratch=new List<float3>(6);
            var stations=new List<float>(6);var scratchStations=new List<float>(6);
            var output=new int[indices.Length][];
            for(int sub=0;sub<indices.Length;sub++)
            {
                var triangles=new List<int>();var input=indices[sub];
                for(int t=0;t<input.Length;t+=3)
                {
                    if ((t & 255) == 0) token.ThrowIfCancellationRequested();
                    int a=input[t],b=input[t+1],c=input[t+2];
                    ClipTriangle(positions[a],positions[b],positions[c],Station,domain,polygon,scratch,stations,scratchStations);
                    for(int j=2;j<polygon.Count;j++)
                        for(int corner=0;corner<3;corner++)
                        {
                            var w=polygon[corner==0?0:corner==1?j-1:j];
                            triangles.Add(corners.Count/3);
                            corners.Add(a);corners.Add(b);corners.Add(c);
                            weights.Add(w.x);weights.Add(w.y);weights.Add(w.z);
                        }
                }
                output[sub]=triangles.ToArray();
            }
            token.ThrowIfCancellationRequested();
            var sourceCorners=corners.ToArray();var sourceWeights=weights.ToArray();
            var encoded=new byte[streams.Length][];
            for(int s=0;s<encoded.Length;s++)encoded[s]=new byte[corners.Count/3*strides[s]];
            for(int a=0;a<attributes.Length;a++)
            {
                token.ThrowIfCancellationRequested();
                var attribute=attributes[a];int s=attribute.stream;
                var channel=RecordedVertexChannels.Interpolate(attribute,streams[s],strides[s],offsets[a],positions.Length,sourceCorners,sourceWeights);
                int width=corners.Count==0?0:channel.Length/(corners.Count/3);
                for(int i=0;i<corners.Count/3;i++)Buffer.BlockCopy(channel,i*width,encoded[s],i*strides[s]+offsets[a],width);
            }
            return new Result(encoded,output);
    }

    internal static void Apply(Mesh mesh, Source source, Result? cut)
    {
        var result=cut?.Streams;
        if(result==null)return;
        var indices=cut!.Indices;var strides=source.Strides;var attributes=source.Attributes;
        if(result[0].Length==0)
        {
            // A lane wholly outside the presentation course has no private draw geometry.
            mesh.Clear();
            mesh.subMeshCount=indices.Length;
            return;
        }
        mesh.SetVertexBufferParams(result[0].Length/strides[0],attributes);
        for(int i=0;i<result.Length;i++)mesh.SetVertexBufferData(result[i],0,0,result[i].Length,i);
        mesh.indexFormat=IndexFormat.UInt32;
        mesh.subMeshCount=indices.Length;
        for(int i=0;i<indices.Length;i++)mesh.SetIndices(indices[i],MeshTopology.Triangles,i,false);
    }

    internal static void ClipTriangle(Vector3 a,Vector3 b,Vector3 c,Func<Vector3,float> station,float2 domain,
        List<float3> polygon,List<float3> scratch,List<float> values,List<float> scratchValues)
    {
        Vector3 Position(float3 w)=>a*w.x+b*w.y+c*w.z;
        polygon.Clear();values.Clear();
        polygon.Add(new(1,0,0));polygon.Add(new(0,1,0));polygon.Add(new(0,0,1));
        foreach(var w in polygon)values.Add(station(Position(w)));
        // The original two clipping passes retain exactly these three corners when every
        // endpoint is inside both planes; keep their ordering without rebuilding the lists.
        if(values.All(value=>(value-domain.x)>=0f&&(value-domain.y)*-1f>=0f))return;
        for(int planeIndex=0;planeIndex<2;planeIndex++)
        {
            float plane=planeIndex==0?domain.x:domain.y,sign=planeIndex==0?1f:-1f;
            scratch.Clear();scratchValues.Clear();
            for(int j=0;j<polygon.Count;j++)
            {
                int next=(j+1)%polygon.Count;
                var u=polygon[j];var v=polygon[next];
                float du=(values[j]-plane)*sign;
                float dv=(values[next]-plane)*sign;
                if(du>=0f){scratch.Add(u);scratchValues.Add(values[j]);}
                if((du>=0f)==(dv>=0f))continue;
                float lo=0f,hi=1f;
                // Intersect the original shader position field, preserving source phase.
                for(int k=0;k<24;k++)
                {
                    float mid=(lo+hi)*.5f;
                    float d=(station(Position(math.lerp(u,v,mid)))-plane)*sign;
                    if((d>=0f)==(du>=0f))lo=mid;else hi=mid;
                }
                var intersection=math.lerp(u,v,(lo+hi)*.5f);
                scratch.Add(intersection);
                scratchValues.Add(planeIndex==0?station(Position(intersection)):0f);
            }
            (polygon,scratch)=(scratch,polygon);
            (values,scratchValues)=(scratchValues,values);
        }
    }
}
