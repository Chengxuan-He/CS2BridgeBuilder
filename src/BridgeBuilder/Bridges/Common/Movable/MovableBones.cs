using System;
using System.Collections.Generic;
using Game.Prefabs;

namespace BridgeBuilder.Bridges;

internal static class MovableBones
{
    // Match the native rigid skin protocol. The low byte of BLENDINDICES
    // selects a bone within the inclusive range of the current skeleton.
    internal static int BindIndex(byte lowByte, int count) => Math.Min(lowByte, count - 1);

    // Parents are array indices, while drivers use connection IDs. Evaluate
    // both dependencies before the consumer without growing the thread stack.
    internal static void Evaluate(ProceduralAnimationProperties.BoneInfo[] bones,
        bool useDrivers, Action<int, int> compose)
    {
        var connections = new Dictionary<int, int>();
        if (useDrivers)
            for (int i = 0; i < bones.Length; i++)
                connections.TryAdd(bones[i].m_ConnectionID, i); // First authored match.

        var state = new byte[bones.Length];
        var pending = new Stack<(int Index, int Driver, bool Compose)>();
        for (int root = 0; root < bones.Length; root++)
        {
            if (state[root] == 2) continue;
            pending.Push((root, -1, false));
            while (pending.Count != 0)
            {
                var (index, driver, ready) = pending.Pop();
                if (ready)
                {
                    compose(index, driver);
                    state[index] = 2;
                    continue;
                }
                if (state[index] == 2) continue;
                if (state[index] == 1)
                    throw new InvalidOperationException($"Cyclic bone dependency at index {index}.");
                state[index] = 1;
                var bone = bones[index];
                if (useDrivers && bone.m_Type is BoneType.RotationXFromMovementY or BoneType.ScaledMovement or BoneType.ScaledRotation)
                {
                    if (!connections.TryGetValue(bone.m_SourceID, out driver))
                        throw new InvalidOperationException($"Bone {index} has no driver for connection {bone.m_SourceID}.");
                }
                pending.Push((index, driver, true));
                if (driver >= 0) pending.Push((driver, -1, false));
                if (bone.parentId >= 0) pending.Push((bone.parentId, -1, false));
            }
        }
    }
}
