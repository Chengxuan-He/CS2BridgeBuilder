using BridgeBuilder.Bridges;
using BridgeBuilder.Runtime;
using UnityEngine;
using UnityEngine.Rendering;

// Real preview measurement, scheduler and leases with simulated native objects and GPU output.
internal static class SkinBoundsCheck
{
    internal static void Run()
    {
        Task<(Bounds Local, Bounds View)> Measure() =>
            BridgePreviewSkinBounds.MeasureAsync(new Mesh(), new Matrix4x4[3], default);
        var reference = GenerationWork.Synchronous(Measure);
        if (reference.Local.min.x != -3 || reference.Local.max.z != 3 ||
            reference.View.min.y != -5 || reference.View.max.x != 4)
            throw new Exception("Local/view extents decoded incorrectly");
        foreach (var mode in new[] { "success", "cancel", "error", "submit" })
        {
            var released = UnityEngine.Object.DestroyedShaders;
            var work = new GenerationWork("preview skin " + mode, () => true);
            bool published = false;
            if (mode == "submit") AsyncGPUReadback.FailRequestAt = AsyncGPUReadback.Count + 1;
            work.Start(async () =>
            {
                var result = await Measure();
                if (!result.Equals(reference)) throw new Exception("Deferred result changed");
                published = true;
            });
            if (mode != "submit")
            {
                work.Tick();
                if (work.IsComplete || published) throw new Exception("Preview did not suspend");
                if (mode == "cancel") work.Cancel();
                if (ComputeBuffer.Live != 5 || released != UnityEngine.Object.DestroyedShaders)
                    throw new Exception("Released pending skin resources");
                AsyncGPUReadback.Error = mode == "error";
                AsyncGPUReadback.CompleteAll();
                AsyncGPUReadback.Error = false;
                if (mode != "cancel") work.Tick();
            }
            var completion = work.Completion!;
            if (!completion.IsCompleted || published != (mode == "success") ||
                completion.IsCanceled != (mode == "cancel") ||
                completion.IsFaulted != (mode is "submit" or "error") ||
                ComputeBuffer.Live != 0 || released + 1 != UnityEngine.Object.DestroyedShaders)
                throw new Exception("Skin bounds ownership or publication failed: " + mode, completion.Exception);
        }
        Console.WriteLine("PASS preview skin bounds, low-byte indices, asynchronous wait, cancellation, readback and submission failures.");
    }
}

namespace BridgeBuilder.Bridges
{
    internal static class MovableGpuBake { internal static ComputeShader CreateProgram() => new(); }
}
namespace Game.Prefabs
{
    public enum BoneType { RotationXFromMovementY, ScaledMovement, ScaledRotation }
    public class ProceduralAnimationProperties
    {
        public class BoneInfo { public int m_ConnectionID, m_SourceID, parentId; public BoneType m_Type; }
    }
}
namespace UnityEngine.Rendering { public enum VertexAttribute { BlendIndices } }
namespace UnityEngine
{
    public struct Matrix4x4 { }
    public record struct Vector3(float x, float y, float z);
    public struct Bounds
    {
        public Vector3 min, max;
        public void SetMinMax(Vector3 a, Vector3 b) => (min, max) = (a, b);
    }
    public class Mesh
    {
        public Vector3[] vertices = new Vector3[3];
        public int subMeshCount => 2;
        public int[] GetIndices(int slot) => slot == 0 ? new[] { 0, 1, 2 } : new[] { 2, 1, 0 };
        public bool HasVertexAttribute(VertexAttribute attr) => true;
        public int GetVertexAttributeStream(VertexAttribute attr) => 1;
        public int GetVertexBufferStride(int stream) => 3;
        public int GetVertexAttributeOffset(VertexAttribute attr) => 1;
        public static ReadOnlyData AcquireReadOnlyMeshData(Mesh mesh) => new();
        public class ReadOnlyData : IDisposable
        {
            public ReadOnlyData this[int index] => this;
            public byte[] GetVertexData<T>(int stream) => new byte[] { 9, 0, 7, 9, 255, 7, 9, 1, 7 };
            public void Dispose() { }
        }
    }
    public partial class ComputeShader
    {
        public void SetMatrix(string name, Matrix4x4 value) { }
        private void BindPreview(string name, ComputeBuffer buffer)
        {
            if (name == "PreviewBones" && !((uint[])buffer.Data!).SequenceEqual(new uint[] { 0, 2, 1 }))
                throw new Exception("Blend indices did not use the low byte");
            if (name == "PreviewIndices" && !((List<int>)buffer.Data!).SequenceEqual(new[] { 0, 1, 2, 2, 1, 0 }))
                throw new Exception("Submesh indices changed");
            if (name == "PreviewExtents")
                buffer.Data = new[] { -3,-2,-1,1,2,3,-6,-5,-4,4,5,6 }.Select(value =>
                {
                    uint bits = BitConverter.SingleToUInt32Bits(value);
                    return value < 0 ? ~bits : bits ^ 0x80000000u;
                }).ToArray();
        }
    }
}
