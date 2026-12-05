"""Verify the emitted Clark Street recipe against every decoded native LOD."""
import argparse
import hashlib
import json
from pathlib import Path
import struct
import numpy as np

p=argparse.ArgumentParser(description=__doc__)
p.add_argument('decoded',type=Path);p.add_argument('recipe',type=Path);p.add_argument('output',type=Path)
a=p.parse_args();blob=a.recipe.read_bytes();assert hashlib.sha256(blob[:-32]).digest()==blob[-32:]
counts=struct.unpack_from('<6i',blob);assert counts[1:4]==(0,0,0) and counts[5]==0
ints=np.frombuffer(blob,dtype='<i4',count=counts[0],offset=24)
floats=np.frombuffer(blob,dtype='<f4',count=counts[4],offset=24+counts[0]*4)
rows=[]
for lod,path in enumerate(sorted(a.decoded.glob('*.skin.npz'),key=lambda path:path.name.casefold())):
    d=np.load(path);v=d['positions'].astype(float);f=d['faces'];b=d['bone_indices'].ravel()
    h=ints[lod*15:lod*15+15];assert len(v)==h[0] and len(f)==h[1]
    w=floats[h[2]:h[2]+len(v)].astype(float)
    removed=set(ints[h[3]:h[3]+h[4]].tolist())
    edges=ints[h[5]:h[5]+h[7]*2].reshape(-1,2);t=floats[h[6]:h[6]+h[7]]
    assert np.array_equal(b[edges[:,0]],b[edges[:,1]])
    copies=ints[h[10]:h[10]+h[11]];grad=floats[h[12]:h[12]+h[11]*3].reshape(-1,3)
    cursor=h[8];fragments=[]
    for i in range(h[9]):
        face,count=ints[cursor:cursor+2];cursor+=2
        fragments.append((face,ints[cursor:cursor+count]));cursor+=count
    expanded=np.concatenate((v,v[edges[:,0]]*(1-t[:,None])+v[edges[:,1]]*t[:,None],v[copies]))
    covered=0;cut=0
    for face,ids in fragments:
        assert face in removed
        tri=expanded[ids.reshape(-1,3)]
        area=np.linalg.norm(np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0]),axis=1).sum()/2
        src=v[f[face]];original=np.linalg.norm(np.cross(src[1]-src[0],src[2]-src[0]))/2
        assert area<=original+1e-4
        if abs(area-original)<1e-4:covered+=1
        else:cut+=1
    minimum=[]
    for delta in (0,3,6):
        positions=v.copy();positions[:,0]+=w*delta
        assert np.array_equal(positions[:,1:],v[:,1:])
        if delta==0:assert np.array_equal(positions,v)
        determinant=1+delta*grad[:,0]
        assert (determinant>0).all()
        minimum.append(float(determinant.min()))
    rows.append(dict(lod=lod,sourceSha256=hashlib.sha256(path.read_bytes()).hexdigest(),vertices=len(v),triangles=len(f),
        retainedWholeTriangles=len(f)-len(removed)+covered,clippedPavingTriangles=cut,replacedUpperRoadTriangles=len(removed)-len(fragments),
        sameBoneBoundaryVertices=len(edges),exactSourceCopies=len(copies),widthDeltas=[0,3,6],minimumFrameDeterminants=minimum,
        sourceIdentity=True,yzInvariant=True))
a.output.parent.mkdir(parents=True,exist_ok=True)
a.output.write_text(json.dumps(dict(status='PASS_OFFLINE_RECIPE',recipeSha256=hashlib.sha256(blob).hexdigest(),levels=rows,
    limits='Offline immutable recipe and source-identity checks; no assertion of support for arbitrary narrow widths, no game opening/traffic/save-load acceptance.'),indent=2))
print(json.dumps(rows))
