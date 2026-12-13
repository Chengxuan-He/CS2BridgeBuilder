using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Colossal.AssetPipeline.Importers;
using Colossal.IO.AssetDatabase;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace BridgeBuilder.Bridges;

internal static partial class MovableRoadGpu
{
    internal sealed partial class Prepared
    {
        internal ModelImporter.Model[] Models(string name,List<ModelImporter.Model> owned)
            =>GenerationWork.Synchronous(()=>ModelsAsync(name,owned));
        internal async System.Threading.Tasks.Task<ModelImporter.Model[]> ModelsAsync(string name, List<ModelImporter.Model> owned)
        {
            var output = new ModelImporter.Model[Slots.Length];
            for(int g=0;g<Slots.Length;g++)
            {
                await GenerationWork.Checkpoint("native attribute copy model "+g);
                int vertices=(Counts[g]*3), offset=WordOffsets[g]*4;
                var attributes=new List<ModelImporter.Model.VertexData>(6);
                NativeArray<int> indices=default;
                try
                {
                    void Channel(VertexAttribute attribute,VertexAttributeFormat format,int dimension,int byteCount)
                    {
                        var data=new NativeArray<byte>(byteCount,Allocator.Persistent,NativeArrayOptions.UninitializedMemory);
                        try
                        {
                            NativeArray<byte>.Copy(Bytes,offset,data,0,byteCount);
                            attributes.Add(new ModelImporter.Model.VertexData(attribute,format,dimension,data,false));
                        }
                        catch { data.Dispose(); throw; }
                        offset+=byteCount;
                    }
                    Channel(VertexAttribute.Position,VertexAttributeFormat.Float32,3,vertices*12);
                    Channel(VertexAttribute.Normal,VertexAttributeFormat.SNorm16,2,vertices*4);
                    Channel(VertexAttribute.Tangent,VertexAttributeFormat.Float32,1,vertices*4);
                    Channel(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,UvDimensions[g],vertices*UvDimensions[g]*4);
                    Channel(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4,vertices*4);
                    Channel(VertexAttribute.BlendIndices,VertexAttributeFormat.UInt32,1,vertices*4);
                    indices=new NativeArray<int>(vertices,Allocator.Persistent,NativeArrayOptions.UninitializedMemory);
                    // Both encoders store ordered local indices immediately after the attributes.
                    NativeArray<byte>.Copy(Bytes,offset,indices.Reinterpret<byte>(sizeof(int)),0,vertices*4);
                    var descriptor=new SubMeshDescriptor(0,vertices,MeshTopology.Triangles)
                    {bounds=Bounds[g],firstVertex=0,vertexCount=vertices,baseVertex=0};
                    var model=new ModelImporter.Model(name+" Material "+Slots[g],Matrix4x4.identity,vertices,indices,
                        attributes.ToArray(),new[]{descriptor},-1,Array.Empty<ModelImporter.Model.BoneInfo>());
                    output[g] = model;
                    owned.Add(model);
                }
                catch
                {
                    if(indices.IsCreated)indices.Dispose();foreach(var a in attributes)a.Dispose();throw;
                }
            }
            return output;
        }
    }

    internal static bool TryBuildNative(IReadOnlyList<MovableRoadGeometry.Triangle> source,
        MovableRoadGeometry.Partition partition,int bones,SurfaceAsset[] surfaces,
        out Prepared? prepared,out MovableRoadGeometry.BoundTriangle[] bound,out string? error,
        bool capture=false,bool allowEmpty=false,IReadOnlyList<MovableRoadGeometry.Partition>? occurrencePartitions=null,
        IReadOnlyDictionary<(int Occurrence,int SourceTriangle),MovableRoadGeometry.Partition>? trianglePartitions=null,
        Pose? pose=null,MovableMaterialCompatibility.Mapping[]? mappings=null, Matrix4x4[]? closedSkinInverse=null)
    {
        var result=GenerationWork.Synchronous(()=>BuildNativeAsync(source,partition,bones,surfaces,capture,allowEmpty,occurrencePartitions,trianglePartitions,pose,mappings,closedSkinInverse));
        prepared=result.Prepared;bound=result.Bound;error=result.Error;return result.Success;
    }
    internal sealed class NativeResult
    {
        internal bool Success;internal Prepared? Prepared;internal MovableRoadGeometry.BoundTriangle[] Bound=Array.Empty<MovableRoadGeometry.BoundTriangle>();internal string? Error;
    }
    internal static async System.Threading.Tasks.Task<NativeResult> BuildNativeAsync(IReadOnlyList<MovableRoadGeometry.Triangle> source,
        MovableRoadGeometry.Partition partition,int bones,SurfaceAsset[] surfaces,bool capture=false,bool allowEmpty=false,
        IReadOnlyList<MovableRoadGeometry.Partition>? occurrencePartitions=null,
        IReadOnlyDictionary<(int Occurrence,int SourceTriangle),MovableRoadGeometry.Partition>? trianglePartitions=null,
        Pose? pose=null,MovableMaterialCompatibility.Mapping[]? mappings=null, Matrix4x4[]? closedSkinInverse=null)
    {
        if (source.Count == 0) return new NativeResult { Success = true, Prepared = new Prepared() };
        long start = Stopwatch.GetTimestamp();
        try
        {
            if (closedSkinInverse == null)
            {
                try
                {
                    var execution = new Execution();
                    await ExecuteAsync(source, partition, bones, surfaces.Length, occurrencePartitions,
                        trianglePartitions, execution, surfaces, capture, pose, mappings);
                    var gpu = execution.Prepared ?? new Prepared();
                    Mod.Log.Info($"Moving road GPU native streams: input={source.Count}; output={gpu.TriangleCount}; capture={capture}; doubleClip=true; totalMs={(Stopwatch.GetTimestamp()-start)*1000.0/Stopwatch.Frequency:F3}.");
                    return new NativeResult { Success = true, Prepared = gpu, Bound = execution.Bound };
                }
                catch (Exception exception) when (exception is not OperationCanceledException && exception is not OutOfMemoryException)
                {
                    // ExecuteAsync has already released its GPU lease. A supported-device
                    // failure may retry on CPU, but host exhaustion cannot fund another pass.
                    Mod.Log.Warn($"Moving road GPU native streams: complete CPU fallback; reason={exception.GetType().Name}: {exception.Message}");
                }
            }

            var aliases = MovableMaterialSlots.Canonical(surfaces);
            var rotation = pose?.rotation.normalized ?? Quaternion.identity;
            MovableRoadGeometry.Triangle Transform(MovableRoadGeometry.Triangle t)
            {
                var mapping = mappings![t.Material];
                if (mapping.Planar)
                    t = new MovableRoadGeometry.Triangle(mapping.Apply(t.A), mapping.Apply(t.B), mapping.Apply(t.C),
                        t.Material, t.Occurrence, t.SourceTriangle);
                return MovableRoadGeometry.Transform(t, rotation, pose!.Value.position);
            }
            var cpu = await GenerationWork.Background("CPU road binding and encoding", cancellation =>
            {
                var prepared = PrepareCpu(source, partition, occurrencePartitions, trianglePartitions,
                    aliases, pose.HasValue ? Transform : null, closedSkinInverse, capture, cancellation, out var bound);
                return new NativeResult { Success = true, Prepared = prepared, Bound = bound };
            });
            Mod.Log.Info($"Moving road CPU native streams: input={source.Count}; output={cpu.Prepared!.TriangleCount}; bytes={cpu.Prepared.Bytes.Length}; closedSkin={closedSkinInverse != null}; capture={capture}; totalMs={(Stopwatch.GetTimestamp()-start)*1000.0/Stopwatch.Frequency:F3}.");
            return cpu;
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception exception)
        {
            return new NativeResult { Error = "Road construction failed: " + exception.GetType().Name + ": " + exception.Message };
        }
    }

    private static async System.Threading.Tasks.Task<Prepared> PrepareNativeAsync(MovableRoadGeometry.Triangle[] source,uint[] counts,uint[] offsets,int total,
        int bones,SurfaceAsset[] surfaces,ComputeBuffer bound,ComputeShader shader,GenerationGpuLease lease)
    {
        long start=Stopwatch.GetTimestamp();
        var owned=lease.Buffers;
        await GenerationWork.Next("GPU material stream planning");
        var canonical=MovableMaterialSlots.Canonical(surfaces,Enumerable.Range(0,source.Length).Where(i=>counts[i]!=0).Select(i=>source[i].Material));
        var slots=canonical.Where(x=>x>=0).Distinct().OrderBy(x=>x).ToArray();
        int materialSlots = surfaces.Length;
        var groupForSlot=new int[materialSlots];var groupCounts=new int[slots.Length];
        var scatter=new uint[total*2];var cursor=new uint[slots.Length];var summary=new uint[slots.Length*8];
        await GenerationWork.Background("GPU stable grouping arrays", cancellation =>
        {
        for(int g=0;g<slots.Length;g++)for(int s=0;s<canonical.Length;s++)if(canonical[s]==slots[g])groupForSlot[s]=g;
        for(int i=0;i<source.Length;i++)groupCounts[groupForSlot[source[i].Material]]=(groupCounts[groupForSlot[source[i].Material]]+(int)counts[i]);
        for(int i=0;i<source.Length;i++)
        {
            if ((i & 255) == 0) cancellation.ThrowIfCancellationRequested();
            int g=groupForSlot[source[i].Material];
            for(uint j=0;j<counts[i];j++){int d=((int)(offsets[i]+j)*2);scatter[d]=cursor[g]++;scatter[d+1]=(uint)g;}
        }
        for(int g=0;g<slots.Length;g++)for(int k=0;k<3;k++){summary[g*8+k]=0xff800000;summary[g*8+3+k]=0x007fffff;}
        return true;
        });
        ComputeBuffer New(int n,int stride,ComputeBufferType type=ComputeBufferType.Default){var b=new ComputeBuffer(Math.Max(1,n),stride,type);owned.Add(b);return b;}
        var map=New(total,8);map.SetData(scatter);var stats=New(summary.Length,4);stats.SetData(summary);
        shader.SetInt("VertexCount",total*3);shader.SetInt("BoneCount",bones);shader.SetInt("MaterialCount",surfaces.Length);
        void Run(string name,ComputeBuffer? layouts=null,ComputeBuffer? data=null)
        {
            int k=shader.FindKernel(name);shader.SetBuffer(k,"Bound",bound);shader.SetBuffer(k,"Scatter",map);shader.SetBuffer(k,"Summary",stats);
            if(layouts!=null)shader.SetBuffer(k,"Layouts",layouts);if(data!=null)shader.SetBuffer(k,"NativeData",data);
            for(int first=0;first<total*3;first+=65536){shader.SetInt("VertexStart",first);shader.Dispatch(k,(Math.Min(65536,total*3-first)+63)/64,1,1);}
        }
        long preparedAt=Stopwatch.GetTimestamp();Run("Summarize");await lease.Read(stats,summary);long summaryAt=Stopwatch.GetTimestamp();
        var result=new Prepared {Slots=slots,Counts=groupCounts,WordOffsets=new int[slots.Length],UvDimensions=new int[slots.Length],Bounds=new Bounds[slots.Length],TriangleCount=total};
        var layouts=new uint[slots.Length*4];int words=0;
        float Decode(uint x)=>BitConverter.Int32BitsToSingle(unchecked((int)((x&0x80000000)!=0?x^0x80000000:~x)));
        for(int g=0;g<slots.Length;g++)
        {
            int dim=summary[g*8+6]==0?2:4,vertices=groupCounts[g]*3;result.WordOffsets[g]=words;result.UvDimensions[g]=dim;
            layouts[g*4]=(uint)words;layouts[g*4+1]=(uint)vertices;layouts[g*4+2]=(uint)dim;layouts[g*4+3]=(uint)slots[g];
            var minimum=new Vector3(Decode(summary[g*8]),Decode(summary[g*8+1]),Decode(summary[g*8+2]));
            var maximum=new Vector3(Decode(summary[g*8+3]),Decode(summary[g*8+4]),Decode(summary[g*8+5]));
            var bounds=new Bounds();bounds.SetMinMax(minimum,maximum);result.Bounds[g]=bounds;
            if(g==0){result.Minimum=minimum;result.Maximum=maximum;}else{result.Minimum=Vector3.Min(result.Minimum,minimum);result.Maximum=Vector3.Max(result.Maximum,maximum);}
            words=(words+vertices*(8+dim));
        }
        var layout=New(slots.Length,16);layout.SetData(layouts);var output=New(words,4,ComputeBufferType.Raw);
        Run("EncodeNative",layout,output);
        result.Bytes=new byte[(words*4)];await lease.Read(output,result.Bytes);long end=Stopwatch.GetTimestamp();
        Mod.Log.Info($"Moving road GPU stream detail: groups={slots.Length}; groupingUploadMs={(preparedAt-start)*1000.0/Stopwatch.Frequency:F3}; summaryDispatchWaitReadMs={(summaryAt-preparedAt)*1000.0/Stopwatch.Frequency:F3}; layoutEncodeWaitReadMs={(end-summaryAt)*1000.0/Stopwatch.Frequency:F3}; extraUploadBytes={scatter.Length*4+summary.Length*4+layouts.Length*4}; streamReadBytes={result.Bytes.Length}; metadataReadBytes={summary.Length*4}; streamReadCalls=1; metadataReadCalls=1; boundReadBytes=0.");
        return result;
    }
}
