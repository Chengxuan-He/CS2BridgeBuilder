"""Immutable native attachment encoding for the source's oblique closed pose."""
import argparse
import json
from pathlib import Path
import numpy as np
from scipy.spatial.transform import Rotation
from SwingBridge import Numbers


def main():
    parser=argparse.ArgumentParser();parser.add_argument('components',type=Path);parser.add_argument('pose',type=Path);parser.add_argument('output',type=Path)
    args=parser.parse_args();records=json.loads(args.components.read_text());pose=json.loads(args.pose.read_text())
    source=records['SwingBridge Mesh'];bones=next(c for c in source['components'] if c['name']=='ProceduralAnimationProperties')['m_Bones']
    authored=[]
    for b in bones:
        m=np.eye(4);m[:3,:3]=Rotation.from_quat(b['rotation']).as_matrix();m[:3,3]=b['position']
        if b['parentId']>=0:m=authored[b['parentId']]@m
        authored.append(m)
    mesh=pose['renderToMechanism'];mount=np.eye(4);mount[:3,:3]=Rotation.from_quat(mesh['rotation']).as_matrix();mount[:3,3]=mesh['position']
    adjustment=mount@authored[3]@np.array(pose['bones'][3]['attachmentClosedToBone'])@np.linalg.inv(mount)
    n=Numbers();matrix='new Matrix4x4 { '+', '.join(f'm{r}{c} = {n.f(adjustment[r,c])}' for r in range(4) for c in range(4))+' }'
    text='''// Generated native consumer encoding: FindBoneIndex -> BoneHistory -> RelativeObjectSystem.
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
        foreach (var render in new[] { main, lods[0], lods[1] })
        {
            var animation = render.GetComponent<ProceduralAnimationProperties>();
            var original = animation.m_Bones;
            var output = new ProceduralAnimationProperties.BoneInfo[5];
            Array.Copy(original, output, 4);
            output[4] = new ProceduralAnimationProperties.BoneInfo
            {
                name = "Bridge Builder Swing Attachment", position = Vector3.zero,
                rotation = Quaternion.identity, scale = Vector3.one, parentId = 3,
                bindPose = original[3].bindPose, m_Type = (BoneType)0,
                m_ConnectionID = 101, m_SourceID = 0, m_Speed = 0f, m_Acceleration = 0f
            };
            animation.m_Bones = output;
        }
    }
    internal static Matrix4x4[] ClosedSkinInverse()
    {
        var original = SwingBridgeSourceRenders.ClosedSkinInverse();
        return new[] { original[0], original[1], original[2], original[3], original[3] };
    }
    internal static Matrix4x4[] PoseAdjustments() => new[]
    {
        Matrix4x4.identity, Matrix4x4.identity, Matrix4x4.identity, Matrix4x4.identity,
        MATRIX
    };
}
'''.replace('MATRIX',matrix)
    args.output.mkdir(parents=True,exist_ok=True)
    (args.output/'SwingBridgeAttachments.g.cs').write_text(text)
    n.write(args.output/'Types_SwingBridge_Attachment.bin')
    (args.output/'attachment-evidence.json').write_text(json.dumps({'authoredBone3':authored[3].tolist(),'renderToObject':mount.tolist(),'objectPoseAdjustment':adjustment.tolist(),'connectionID':101,'parentBone':3,'originalConnectionIDs':[b['m_ConnectionID'] for b in bones]},indent=2))


if __name__=='__main__':main()
