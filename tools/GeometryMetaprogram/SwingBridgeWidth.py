"""Offline measured source memberships, retained-face recipe and width-coordinate evidence."""
from pathlib import Path
import json
import numpy as np
from SwingBridgePortalCoordinates import solve

import argparse
parser=argparse.ArgumentParser()
parser.add_argument('input',type=Path)
args=parser.parse_args()
root=args.input
parts=json.loads((root/'parts.json').read_text())
pose=json.loads((root/'closed-pose-matrices.json').read_text())
report=[]
for lod,record in enumerate(parts):
    a=np.load(root/record['file']); raw=a['positions'].astype(float); faces=a['faces']; bones=a['bone_indices'].reshape(-1)
    b=np.load(root/(Path(record['file']).stem+'.parts.npz')); labels=b['labels']; closed=b['closed'].astype(float)
    inverse=np.array(pose['bones'][3]['closedSkinInverse'])[:3,:3]
    weights=np.zeros(len(raw)); remove=np.zeros(len(faces),bool); roles=[]
    for part in record['parts']:
        ids=np.flatnonzero(labels==part['id']); lo=np.array(part['min']);hi=np.array(part['max']);size=hi-lo
        role='fixed-pier-or-driver'
        if part['id'] in ([460,461] if lod<2 else [34,35,36,37]):
            role='fixed-end-pier-transverse-span';weights[ids]=closed[ids,0]/max(abs(lo[0]),abs(hi[0]))
        if part['bone']==[3]:
            if lod<2 and hi[1]<.5 and part['triangles']!= (534 if lod==0 else 390):
                role='selected-track-replacement';remove[labels[faces[:,0]]==part['id']]=True
            elif lo[1]<-2 and hi[1]<0:
                role='rotating-bearing'
            elif lo[1]>8 and max(abs(lo[2]),abs(hi[2]))<5:
                role='operator-house'
            elif lo[0]>0:
                role='right-side-frame';weights[ids]=1
            elif hi[0]<0:
                role='left-side-frame';weights[ids]=-1
            else:
                role='transverse-frame'
                # The joined beam has three authored stations: central joint and
                # each side's inner chord. End clusters translate intact.
                x=closed[ids,0]
                weights[ids]=np.where(x>2.5,1,np.where(x<-2.5,-1,0))
                if role=='transverse-frame':
                    try:
                        weights[ids],proof=solve(raw,closed,faces[labels[faces[:,0]]==part['id']],ids,inverse[:,0])
                    except RuntimeError as error:
                        raise RuntimeError(f'LOD {lod} source part {part["id"]}: {error}') from error
                    roles.append({'part':part['id'],'coordinateSolve':proof})
        roles.append({'part':part['id'],'role':role,'triangles':part['triangles']})
    # Measured house/platform assembly in closed bridge coordinates. LOD2 joins
    # its platform into the main frame, so component IDs alone are insufficient.
    # Preserve upper truss brackets which the historical operator-house label
    # also included. Sign is evaluated per vertex, with sign(0) == 0.
    house=(bones==3)&(closed[:,1]>=8.59)&(closed[:,1]<=13.32)&(np.abs(closed[:,2])<=4.81)&(np.abs(closed[:,0])<=5.61)
    weights[house]=np.sign(closed[house,0])
    inverse=np.array(pose['bones'][3]['closedSkinInverse'])[:3,:3]
    directions=np.array([np.array(pose['bones'][int(b)]['closedSkinInverse'])[:3,0] for b in bones])
    displacement=weights[:,None]*directions
    gradients=np.zeros_like(raw); count=np.zeros(len(raw))
    for face in faces[~remove]:
        edges=raw[face[1:]]-raw[face[0]]
        differences=weights[face[1:]]-weights[face[0]]
        gradient=np.linalg.pinv(edges)@differences
        gradients[face]+=gradient;count[face]+=1
    gradients/=np.maximum(count,1)[:,None]
    derivative=directions[:,:,None]*gradients[:,None,:]
    checks=[]
    for width in [3,6,10,16,32,48]:
        delta=(width-10)/2
        target=raw+delta*displacement
        determinants=np.linalg.det(np.eye(3)[None]+delta*derivative)
        checks.append({'width':width,'minimumJacobian':float(determinants.min()),'finite':bool(np.isfinite(target).all())})
    np.savez(root/f'width-{lod}.npz', displacement=displacement.astype('f4'), derivative=derivative.astype('f4'),remove=np.flatnonzero(remove).astype('i4'), weights=weights.astype('f4'))
    report.append({'lod':lod,'roles':roles,'operatorAssemblyVertices':np.flatnonzero(house).tolist(),'retainedFaces':int((~remove).sum()),'removedFaces':int(remove.sum()),'checks':checks})
(root/'width-evidence.json').write_text(json.dumps(report,indent=2))
for r in report:print(r['lod'],r['retainedFaces'],r['removedFaces'],r['checks'])
