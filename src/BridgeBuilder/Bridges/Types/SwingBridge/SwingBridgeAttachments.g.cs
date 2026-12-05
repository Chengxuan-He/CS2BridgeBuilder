// Generated native consumer encoding: FindBoneIndex -> BoneHistory -> RelativeObjectSystem.
using System;
using Game.Prefabs;
using UnityEngine;

namespace BridgeBuilder.Bridges;
internal static class SwingBridgeAttachments
{
    private static HardcodedNumbers N => HardcodedNumbers.Load("Types_SwingBridge_Attachment");

    internal static void AddAnchor(RenderPrefab main)
    {
        var lods = main.GetComponent<LodProperties>().m_LodMeshes;
        foreach (var render in new[]
        {
            main,
            lods[Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[0]],
            lods[Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[1]]
        }

        )
        {
            var animation = render.GetComponent<ProceduralAnimationProperties>();
            var original = animation.m_Bones;
            var output = new ProceduralAnimationProperties.BoneInfo[Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[2]];
            Array.Copy(original, output, Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[3]);
            output[Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[4]] = new ProceduralAnimationProperties.BoneInfo
            {
                name = "Bridge Builder Swing Attachment",
                position = Vector3.zero,
                rotation = Quaternion.identity,
                scale = Vector3.one,
                parentId = Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[5],
                bindPose = original[Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[6]].bindPose,
                m_Type = (BoneType)Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[7],
                m_ConnectionID = Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[8],
                m_SourceID = Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[9],
                m_Speed = Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.F32[0],
                m_Acceleration = Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.F32[1]
            };
            animation.m_Bones = output;
        }
    }

    internal static Matrix4x4[] ClosedSkinInverse()
    {
        var original = SwingBridgeSourceRenders.ClosedSkinInverse();
        return new[]
        {
            original[Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[10]],
            original[Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[11]],
            original[Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[12]],
            original[Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[13]],
            original[Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[14]]
        };
    }

    internal static Matrix4x4[] PoseAdjustments() => new[]
    {
        Matrix4x4.identity,
        Matrix4x4.identity,
        Matrix4x4.identity,
        Matrix4x4.identity,
        new Matrix4x4
        {
            m00 = N.F32[Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[15]],
            m01 = N.F32[Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[16]],
            m02 = N.F32[Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[17]],
            m03 = N.F32[Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[18]],
            m10 = N.F32[Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[19]],
            m11 = N.F32[Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[20]],
            m12 = N.F32[Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[21]],
            m13 = N.F32[Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[22]],
            m20 = N.F32[Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[23]],
            m21 = N.F32[Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[24]],
            m22 = N.F32[Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[25]],
            m23 = N.F32[Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[26]],
            m30 = N.F32[Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[27]],
            m31 = N.F32[Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[28]],
            m32 = N.F32[Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[29]],
            m33 = N.F32[Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs.Values.I32[30]]
        }
    };
}

// Embedded numerical arrays: Types_SwingBridge_SwingBridgeAttachments_g_cs
internal static class Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs
{
    static Numeric_Types_SwingBridge_SwingBridgeAttachments_g_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_SwingBridge_SwingBridgeAttachments_g_cs");
}
