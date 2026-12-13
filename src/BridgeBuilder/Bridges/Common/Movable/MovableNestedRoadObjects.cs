using System;
using System.Collections.Generic;
using Game.Prefabs;
using UnityEngine;

namespace BridgeBuilder.Bridges;

internal static partial class MovableNestedRoadObjects
{
    internal readonly struct Visual
    {
        internal readonly StaticObjectPrefab Source;
        internal readonly Matrix4x4 Transform;
        internal readonly int Index;
        internal Visual(StaticObjectPrefab source, Matrix4x4 transform, int index)
        { Source = source; Transform = transform; Index = index; }
    }

    internal static IReadOnlyList<Visual> Visuals(Node root)
    {
        var result = new List<Visual>();
        var pending = new Stack<(Node Node, Matrix4x4 Transform)>();
        pending.Push((root, Matrix4x4.identity));
        while (pending.Count != 0)
        {
            var (node, transform) = pending.Pop();
            if (!node.Merged) continue;
            var source = (StaticObjectPrefab)node.Source;
            result.Add(new Visual(source, transform, result.Count));
            // Reverse push order keeps each placement's original depth-first ordinal.
            for (int i = node.Children.Length - 1; i >= 0; i--)
                if (node.Children[i].Merged)
                    pending.Push((node.Children[i], transform * ChildTransform(source, node.Records[i])));
        }
        return result;
    }

    // RenderingUtils.FindBoneIndex followed by RelativeObjectSystem's transform
    // evaluation, evaluated once for a stationary source skeleton. No history is
    // read or updated by this calculation; the result joins the deck's live bones.
    internal static Matrix4x4 ChildTransform(StaticObjectPrefab parent, ObjectSubObjectInfo child)
    {
        Vector3 position = child.m_Position; Quaternion rotation = child.m_Rotation;
        var meshes = parent.m_Meshes ?? Array.Empty<ObjectMeshInfo>();
        int connection = child.m_ParentMesh;
        if (connection > 0 && connection >= meshes.Length)
        {
            foreach (var info in meshes)
            {
                var animation = info.m_Mesh.GetComponent<ProceduralAnimationProperties>();
                var bones = animation?.m_Bones ?? Array.Empty<ProceduralAnimationProperties.BoneInfo>();
                for (int index = 0; index < bones.Length; index++)
                {
                    if (bones[index].m_ConnectionID != connection) continue;
                    var positions = new Vector3[bones.Length];
                    var rotations = new Quaternion[bones.Length];
                    var skin = StaticSkin(bones, positions, rotations);
                    var objectPosition = (Vector3)info.m_Position + (Quaternion)info.m_Rotation * positions[index];
                    var objectRotation = (Quaternion)info.m_Rotation * rotations[index];
                    var inverse = (Matrix4x4.TRS(objectPosition, objectRotation, Vector3.one) * bones[index].bindPose).inverse;
                    position = inverse.MultiplyPoint3x4(position);
                    rotation = Quaternion.LookRotation(inverse.MultiplyVector(rotation * Vector3.forward), inverse.MultiplyVector(rotation * Vector3.up));
                    position = skin[index].MultiplyPoint3x4(position);
                    rotation = Quaternion.LookRotation(skin[index].MultiplyVector(rotation * Vector3.forward), skin[index].MultiplyVector(rotation * Vector3.up));
                    position = (Vector3)info.m_Position + (Quaternion)info.m_Rotation * position;
                    rotation = (Quaternion)info.m_Rotation * rotation;
                    return Matrix4x4.TRS(position, rotation, Vector3.one);
                }
                connection++;
            }
        }
        return Matrix4x4.TRS(position, rotation, Vector3.one);
    }

    private static Matrix4x4[] StaticSkin(ProceduralAnimationProperties.BoneInfo[] bones,
        Vector3[]? positions = null, Quaternion[]? rotations = null)
    {
        var world = new Matrix4x4[bones.Length];
        var skin = new Matrix4x4[bones.Length];
        MovableBones.Evaluate(bones, useDrivers: false, (index, _) =>
        {
            var bone = bones[index];
            if (bone.m_Type != BoneType.None) throw new InvalidOperationException("Independent animation cannot be evaluated as a static attachment.");
            int parent = bone.parentId;
            var frame = parent < 0 ? Matrix4x4.identity : world[parent];
            world[index] = frame * Matrix4x4.TRS(bone.position, bone.rotation, bone.scale);
            skin[index] = world[index] * bone.bindPose;
            // Child connection frames use unscaled parent translation/rotation.
            if (positions != null && rotations != null)
            {
                positions[index] = parent < 0 ? bone.position : positions[parent] + rotations[parent] * bone.position;
                rotations[index] = parent < 0 ? bone.rotation : rotations[parent] * bone.rotation;
            }
        });
        return skin;
    }

    internal static MovableStructureModel.Plan[] MeshPlans(Mesh mesh, Matrix4x4 transform,
        ProceduralAnimationProperties? animation = null)
    {
        var original = mesh.vertices;
        var target = new Vector3[original.Length];
        var frames = new KeyValuePair<int, Matrix4x4>[original.Length];
        var skin = StaticSkin(animation?.m_Bones ?? Array.Empty<ProceduralAnimationProperties.BoneInfo>());
        using var raw = Mesh.AcquireReadOnlyMeshData(mesh);
        var hasIndices = mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.BlendIndices);
        int stream = hasIndices ? mesh.GetVertexAttributeStream(UnityEngine.Rendering.VertexAttribute.BlendIndices) : 0;
        int stride = hasIndices ? mesh.GetVertexBufferStride(stream) : 0;
        int offset = hasIndices ? mesh.GetVertexAttributeOffset(UnityEngine.Rendering.VertexAttribute.BlendIndices) : 0;
        for (int vertex = 0; vertex < original.Length; vertex++)
        {
            var matrix = transform;
            if (skin.Length != 0)
            {
                var index = hasIndices ? raw[0].GetVertexData<byte>(stream)[vertex * stride + offset] : (byte)0;
                matrix *= skin[MovableBones.BindIndex(index, skin.Length)];
            }
            target[vertex] = matrix.MultiplyPoint3x4(original[vertex]);
            var direction = matrix; direction.m03 = direction.m13 = direction.m23 = 0f;
            frames[vertex] = new KeyValuePair<int, Matrix4x4>(vertex, direction);
        }
        var plans = new MovableStructureModel.Plan[mesh.subMeshCount];
        for (int slot = 0; slot < plans.Length; slot++)
        {
            var indices = mesh.GetIndices(slot);
            plans[slot] = new MovableStructureModel.Plan(original, target, new[] { indices },
                new[] { new bool[indices.Length / 3] }, frameTransforms: frames, nativeBoneFrames: skin.Length != 0);
        }
        return plans;
    }
}
