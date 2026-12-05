"""Reproduce immutable SwingBridge recipes from the installed native archive.

Writes only the explicitly supplied authoring output directory. Generated C# is
the unpacked producer output; apply the repository numeric packer when promoting it.
"""
import argparse
import hashlib
import json
from pathlib import Path
import subprocess
import sys
import zipfile
import numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
from scipy.spatial.transform import Rotation
from SwingBridge import decode
from UvDensityAudit import NativeGeometry


def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('archive',type=Path)
    parser.add_argument('plugin',type=Path)
    parser.add_argument('native_map',type=Path)
    parser.add_argument('output',type=Path)
    args=parser.parse_args();args.output.mkdir(parents=True,exist_ok=True)
    records={};meshes=[];inventory=[]
    reader=NativeGeometry(args.plugin)
    with zipfile.ZipFile(args.archive) as archive:
        index={archive.read(name).decode('utf-8-sig').strip().zfill(32):name[:-4] for name in archive.namelist() if name.endswith('.cid')}
        for name in archive.namelist():
            if name.endswith('.Prefab'):
                value=decode(archive.read(name).decode('utf-8-sig'));records[value['name']]=value
        for lod in range(3):
            render=records['SwingBridge'+(f'_LOD{lod}' if lod else '')+' Mesh']
            name=index[render['m_GeometryAsset'].removeprefix('CID:').zfill(32)]
            path=args.output/Path(name).name;path.write_bytes(archive.read(name))
            mesh=reader.read(path,include_colors=True,include_bones=True)[0]
            np.savez(args.output/(path.stem+'_0.npz'),**mesh)
            meshes.append((path.stem+'_0.npz',mesh))
            inventory.append({'file':name,'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),
                'vertices':len(mesh['positions']),'triangles':len(mesh['faces']),
                'uv0Minimum':mesh['uv0'].min(0).tolist(),'uv0Maximum':mesh['uv0'].max(0).tolist()})
    (args.output/'native-components.json').write_text(json.dumps(records,indent=2))
    bones=next(c for c in records['SwingBridge Mesh']['components'] if c['name']=='ProceduralAnimationProperties')['m_Bones']
    # Native UpdateMoveableBridge group 1 uses lift offset x=0. Render mesh y=-16.6
    # therefore puts that target at render y=16.6. Source driver100 feeds the turn.
    source_mesh=records['SwingBridgeTest']['m_Meshes'][0]
    position=[source_mesh['m_Position'][k] for k in 'xyz']
    rotation=[source_mesh['m_Rotation']['value'][k] for k in 'xyzw']
    target=-position[1]
    world=[];rows=[]
    for index,bone in enumerate(bones):
        t=np.array(bone['position'],float);q=Rotation.from_quat(bone['rotation'])
        if index==1:t[1]+=target
        if index==2:q=q*Rotation.from_rotvec([target*bone['m_Speed']*2*np.pi,0,0])
        matrix=np.eye(4);matrix[:3,:3]=q.as_matrix();matrix[:3,3]=t
        if bone['parentId']>=0:matrix=world[bone['parentId']]@matrix
        world.append(matrix)
        bind=np.array([[bone['bindPose'][f'm{r}{c}'] for c in range(4)] for r in range(4)])
        skin=matrix@bind
        rows.append({'bone':index,'name':bone['name'],'closedBoneLocalToRender':matrix.tolist(),
            'closedSkin':skin.tolist(),'closedSkinInverse':np.linalg.inv(skin).tolist(),
            'attachmentClosedToBone':np.linalg.inv(matrix).tolist()})
    pose={'targetInRender':[0,target,0],'renderToMechanism':{'position':position,'rotation':rotation},'bones':rows}
    (args.output/'closed-pose-matrices.json').write_text(json.dumps(pose,indent=2))
    # Membership detection is offline. Raw geometry and bone IDs identify exact
    # position-connected source parts; runtime receives only immutable tables.
    part_records=[]
    closed_rotation=Rotation.from_quat(bones[2]['rotation'])*Rotation.from_rotvec([target*bones[2]['m_Speed']*2*np.pi,0,0])*Rotation.from_quat(bones[3]['rotation'])
    for name,mesh in meshes:
        raw=mesh['positions'];faces=mesh['faces'];skin=mesh['bone_indices'].reshape(-1)
        closed=raw.copy();closed[skin==3]=closed_rotation.apply(closed[skin==3])
        _,weld=np.unique(np.concatenate([raw,skin[:,None]],1),axis=0,return_inverse=True)
        triangles=weld[faces];row=triangles[:,[0,1,2]].ravel();col=triangles[:,[1,2,0]].ravel()
        count,groups=connected_components(coo_matrix((np.ones(len(row)),(row,col)),shape=(weld.max()+1,weld.max()+1)),directed=False)
        labels=groups[weld];parts=[]
        for part in range(count):
            vertices=np.flatnonzero(labels==part);selected=np.flatnonzero(labels[faces[:,0]]==part);v=closed[vertices]
            parts.append({'id':part,'vertices':len(vertices),'triangles':len(selected),
                'bone':np.unique(skin[vertices]).tolist(),'min':v.min(0).tolist(),'max':v.max(0).tolist()})
        np.savez(args.output/(Path(name).stem+'.parts.npz'),labels=labels,closed=closed)
        part_records.append({'file':name,'parts':parts})
    (args.output/'parts.json').write_text(json.dumps(part_records,indent=2))
    tool=Path(__file__).parent
    def run(name,*values):subprocess.run([sys.executable,'-B',str(tool/name),*map(str,values)],check=True)
    run('SwingBridgeWidth.py',args.output)
    run('SwingBridgeCoordinates.py',args.output,args.output/'coordinates')
    run('SwingBridge.py',args.archive,args.output/'native',args.output/'closed-pose-matrices.json')
    run('SwingBridgeNetwork.py',args.output/'native-components.json',args.output/'native')
    run('SwingBridgeAttachments.py',args.output/'native-components.json',args.output/'closed-pose-matrices.json',args.output/'native')
    run('SwingBridgeRules.py',args.output/'native-components.json',args.native_map,args.output/'native')
    manifest={'archiveSha256':hashlib.sha256(args.archive.read_bytes()).hexdigest(),
        'pipelinePluginSha256':hashlib.sha256(args.plugin.read_bytes()).hexdigest(),'nativeGeometry':inventory,
        'generatedNumbers':{p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in args.output.rglob('*.bin')},
        'humanGameAcceptance':False}
    (args.output/'reproduction.json').write_text(json.dumps(manifest,indent=2))


if __name__=='__main__':main()
