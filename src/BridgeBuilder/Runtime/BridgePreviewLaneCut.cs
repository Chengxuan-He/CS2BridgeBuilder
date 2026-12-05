using System;
using System.Collections.Generic;
using System.Linq;
using BridgeBuilder.Bridges;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace BridgeBuilder.Runtime;

// Clip only private lane triangles to the presentation course. The original curve,
// material and encoded source coordinates remain the shader inputs (including phase).
internal static class BridgePreviewLaneCut
{
    internal static async System.Threading.Tasks.Task ApplyAsync(Mesh mesh,
        MovableLaneDeformation.Input deformation, float2 domain)
    {
        var positions=mesh.vertices;
        var attributes=mesh.GetVertexAttributes();
        var offsets=attributes.Select(a=>mesh.GetVertexAttributeOffset(a.attribute)).ToArray();
        var strides=Enumerable.Range(0,mesh.vertexBufferCount).Select(mesh.GetVertexBufferStride).ToArray();
        byte[][] streams;
        using(var data=Mesh.AcquireReadOnlyMeshData(mesh))
            streams=Enumerable.Range(0,mesh.vertexBufferCount).Select(i=>data[0].GetVertexData<byte>(i).ToArray()).ToArray();
        var indices=Enumerable.Range(0,mesh.subMeshCount).Select(mesh.GetIndices).ToArray();
        var result=await GenerationWork.Background("preview lane presentation cut",()=>
        {
            float Station(Vector3 p)=>MovableLaneDeformation.EvaluateInput(deformation,
                new MovableRoadGeometry.Vertex(p,Vector3.up,new Vector4(1,0,0,1),Vector4.zero,Color.white),v=>v.y).Position.z;
            var station=positions.Select(Station).ToArray();
            if(station.All(z=>z>=domain.x && z<=domain.y))return (byte[][]?)null;
            var corners=new List<int>();var weights=new List<float>();
            var output=new int[indices.Length][];
            for(int sub=0;sub<indices.Length;sub++)
            {
                var triangles=new List<int>();var input=indices[sub];
                for(int t=0;t<input.Length;t+=3)
                {
                    int a=input[t],b=input[t+1],c=input[t+2];
                    var polygon=ClipTriangle(positions[a],positions[b],positions[c],Station,domain);
                    for(int j=2;j<polygon.Count;j++)
                        foreach(var w in new[]{polygon[0],polygon[j-1],polygon[j]})
                        {
                            triangles.Add(corners.Count/3);corners.AddRange(new[]{a,b,c});weights.AddRange(new[]{w.x,w.y,w.z});
                        }
                }
                output[sub]=triangles.ToArray();
            }
            var sourceCorners=corners.ToArray();var sourceWeights=weights.ToArray();
            var encoded=new byte[streams.Length][];
            for(int s=0;s<encoded.Length;s++)encoded[s]=new byte[corners.Count/3*strides[s]];
            for(int a=0;a<attributes.Length;a++)
            {
                var attribute=attributes[a];int s=attribute.stream;
                var channel=RecordedVertexChannels.Interpolate(attribute,streams[s],strides[s],offsets[a],positions.Length,sourceCorners,sourceWeights);
                int width=corners.Count==0?0:channel.Length/(corners.Count/3);
                for(int i=0;i<corners.Count/3;i++)Buffer.BlockCopy(channel,i*width,encoded[s],i*strides[s]+offsets[a],width);
            }
            indices=output;return encoded;
        });
        if(result==null)return;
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

    internal static List<float3> ClipTriangle(Vector3 a,Vector3 b,Vector3 c,Func<Vector3,float> station,float2 domain)
    {
        Vector3 Position(float3 w)=>a*w.x+b*w.y+c*w.z;
        var polygon=new List<float3>{new(1,0,0),new(0,1,0),new(0,0,1)};
        foreach(var plane in new[]{(domain.x,1f),(domain.y,-1f)})
        {
            var clipped=new List<float3>();
            for(int j=0;j<polygon.Count;j++)
            {
                var u=polygon[j];var v=polygon[(j+1)%polygon.Count];
                float du=(station(Position(u))-plane.Item1)*plane.Item2;
                float dv=(station(Position(v))-plane.Item1)*plane.Item2;
                if(du>=0f)clipped.Add(u);
                if((du>=0f)==(dv>=0f))continue;
                float lo=0f,hi=1f;
                // Intersect the original shader position field, preserving source phase.
                for(int k=0;k<24;k++)
                {
                    float mid=(lo+hi)*.5f;
                    float d=(station(Position(math.lerp(u,v,mid)))-plane.Item1)*plane.Item2;
                    if((d>=0f)==(du>=0f))lo=mid;else hi=mid;
                }
                clipped.Add(math.lerp(u,v,(lo+hi)*.5f));
            }
            polygon=clipped;
        }
        return polygon;
    }
}
