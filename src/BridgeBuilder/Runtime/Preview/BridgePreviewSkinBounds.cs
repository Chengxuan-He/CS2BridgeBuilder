using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BridgeBuilder.Bridges;
using UnityEngine;
using UnityEngine.Rendering;

namespace BridgeBuilder.Runtime;

// Only indexed vertices contribute. Transform each vertex with its own native bone,
// never the complete mesh with every bone. Bulk transforms/reduction run on the GPU.
internal static class BridgePreviewSkinBounds
{
    internal static async Task<(Bounds Local, Bounds View)> MeasureAsync(Mesh mesh, Matrix4x4[] skin, Matrix4x4 view)
    {
        var vertices = mesh.vertices;
        var bones = new uint[vertices.Length];
        if (mesh.HasVertexAttribute(VertexAttribute.BlendIndices))
        {
            using var data = Mesh.AcquireReadOnlyMeshData(mesh);
            var stream = mesh.GetVertexAttributeStream(VertexAttribute.BlendIndices);
            var stride = mesh.GetVertexBufferStride(stream);
            var offset = mesh.GetVertexAttributeOffset(VertexAttribute.BlendIndices);
            var bytes = data[0].GetVertexData<byte>(stream);
            for (var i = 0; i < bones.Length; i++)
                bones[i] = (uint)MovableBones.BindIndex(bytes[i * stride + offset], skin.Length);
        }
        var indices = new List<int>();
        for (var slot = 0; slot < mesh.subMeshCount; slot++) indices.AddRange(mesh.GetIndices(slot));
        // A cancelled request may leave the GPU working on these inputs. The final
        // callback owns cleanup even if the preview draw list has already gone away.
        using var lease = new GenerationGpuLease();
        lease.Buffers.Capacity = 5;
        ComputeBuffer Buffer(int count, int stride)
        {
            var buffer = new ComputeBuffer(count, stride);
            lease.Buffers.Add(buffer);
            return buffer;
        }
        var positions = Buffer(vertices.Length, 12);
        var boneBuffer = Buffer(bones.Length, 4);
        var indexBuffer = Buffer(indices.Count, 4);
        var matrices = Buffer(skin.Length, 64);
        var extents = Buffer(12, 4);
        positions.SetData(vertices); boneBuffer.SetData(bones); indexBuffer.SetData(indices);
        matrices.SetData(skin);
        var values = new uint[12];
        for (var i = 0; i < 12; i++) values[i] = i % 6 < 3 ? uint.MaxValue : 0;
        extents.SetData(values);
        var shader = MovableGpuBake.CreateProgram();
        lease.ReleaseShaders = () => UnityEngine.Object.DestroyImmediate(shader);
        var kernel = shader.FindKernel("PreviewBounds");
        shader.SetBuffer(kernel, "PreviewPositions", positions);
        shader.SetBuffer(kernel, "PreviewBones", boneBuffer);
        shader.SetBuffer(kernel, "PreviewIndices", indexBuffer);
        shader.SetBuffer(kernel, "PreviewSkin", matrices);
        shader.SetBuffer(kernel, "PreviewExtents", extents);
        shader.SetInt("PreviewIndexCount", indices.Count);
        shader.SetMatrix("PreviewView", view);
        shader.Dispatch(kernel, (indices.Count + 63) / 64, 1, 1);
        await lease.Read(extents, values);
        return (Read(0), Read(6));
        Bounds Read(int start)
        {
            float F(int i)
            {
                var b = values[start+i]; b = (b & 0x80000000) != 0 ? b ^ 0x80000000 : ~b;
                var f = BitConverter.ToSingle(BitConverter.GetBytes(b), 0);
                return f;
            }
            var bounds = new Bounds();
            bounds.SetMinMax(new Vector3(F(0), F(1), F(2)), new Vector3(F(3), F(4), F(5)));
            return bounds;
        }
    }
}
