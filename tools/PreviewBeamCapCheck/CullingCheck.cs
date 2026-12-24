using BridgeBuilder.Bridges;
using BridgeBuilder.Runtime;
using Game.Rendering;
using Unity.Mathematics;
using UnityEngine;

internal static class CullingCheck
{
    internal static void Run(string directory)
    {
        foreach (int part in new[]{1,2})
        {
            BinaryReader Open(string field) => new(File.OpenRead(Path.Combine(directory,
                $"Types_GOViaduct_0_{part}_{field}.bin")));
            using var points=Open("Origins");
            points.BaseStream.Position=16;
            int count=points.ReadInt32()/3;
            points.BaseStream.Position=24;
            var positions=Enumerable.Range(0,count).Select(_=>new Vector3(points.ReadSingle(),
                points.ReadSingle(),points.ReadSingle())).ToArray();
            using var corners=Open("Corners");
            int n=corners.ReadInt32();
            corners.BaseStream.Position=24;
            var indices=Enumerable.Range(0,n).Select(_=>corners.ReadInt32()).ToArray();
            // A straight private span, with a rotated and translated instance.
            float4x4 Rail(float x) => new(new float4(x,0,-10.5f,0),new float4(x,0,-3.5f,7),
                new float4(x,0,3.5f,14),new float4(x,0,10.5f,21));
            var parameters=new BatchDataHelpers.CompositionParameters
            {
                m_CompositionMatrix0=Rail(-14), m_CompositionMatrix1=Rail(14),
                m_TransformMatrix=new float3x4(new float3(0,0,-1),new float3(0,1,0),
                    new float3(1,0,0),new float3(101.5f,30,5))
            };
            var deform=new MovableCompositionDeformation(parameters,new float3(0,30,0));
            var native=new Bounds(Vector3.zero,new Vector3(28,4,21));
            var envelope=new BridgePreviewFraming.LocalEnvelope(native);
            var view=BridgePreviewFraming.Measure(count,indices,i=>{
                var p=positions[i];
                var vertex=deform.Evaluate(new Vector3((p.x+14)/28,p.y,(p.z+10.5f)/21),
                    Vector3.up,new Vector4(1,0,0,1),Vector4.zero,new Color32(0,1,0,0),out var local);
                envelope.Include(local);
                return vertex.Position;
            });
            if (view.center.x<90 || Math.Abs(envelope.Bounds.center.x)>.001f ||
                Math.Abs(envelope.Bounds.min.y+49.501953f)>.001f)
                throw new Exception("Wrong coordinate space or omitted lower abutment");
            // Upper frustum plane excludes the deck but intersects its abutment.
            foreach(float slope in new[]{-.4f,0f,.4f})
            {
                float Low(Bounds b) => b.min.y - Math.Abs(slope)*b.extents.z;
                if(Low(native)<=-20 || Low(envelope.Bounds)>-20)
                    throw new Exception("False cull with deck out of frame");
            }
            Console.WriteLine($"PASS GO abutment {part}, local min Y {envelope.Bounds.min.y}, oblique and parallel cuts");
        }
    }
}
