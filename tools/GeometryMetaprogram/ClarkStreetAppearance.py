"""Compile source road appearance domains, without periodic-cell runtime splits."""
import argparse
import json
from pathlib import Path
import numpy as np
from ClarkStreet import Numbers
from ClarkStreetStructure import chart
from ClarkStreetDeckIdentification import CHARTS

def planes(points):
    result=[]
    center=np.mean(points,axis=0)
    for a,b in zip(points,np.roll(points,-1,axis=0)):
        n=np.array([a[1]-b[1],b[0]-a[0]],float)
        c=-float(n@a)
        if n@center+c<0:n=-n;c=-c
        result.extend([*n,c])
    return result

def rectangle(x0,x1,z0,z1):
    return planes(np.array([[x0,z0],[x1,z0],[x1,z1],[x0,z1]]))

p=argparse.ArgumentParser(description=__doc__)
p.add_argument('decoded',type=Path);p.add_argument('output',type=Path)
a=p.parse_args();a.output.mkdir(parents=True,exist_ok=True)
n=Numbers();n.ints=[0]*9
summary=[]
half=6.300048828125
for lod,path in enumerate(sorted(a.decoded.glob('*.skin.npz'),key=lambda path:path.name.casefold())):
    rows=[]
    def add(kind,side,scaled,bounds,uv,edges):
        rows.append((kind,side,scaled,bounds,uv,edges))
    for side in (-1,1):
        for end in (-1,1):
            x0,x1=((-half,0) if side<0 else (0,half))
            z0,z1=((-32,-.009999990463256836) if end<0 else (.00999903678894043,32))
            l,r,b,t=CHARTS['moving-grating']
            add(0,side,True,[l,b,r,t],[(r-l)/half,0,r if side<0 else l,0,(t-b)/4,b],rectangle(x0,x1,z0,z1))
            l,r,b,t=CHARTS['fixed-asphalt']
            z0,z1=((-44.3837890625,-32.0751953125) if end<0 else (32.0751953125,44.3837890625))
            vz=side*(t-b)/12.30859375
            start=b if side==end else t
            add(2,side,True,[l,b,r,t],[side*(r-l)/half,0,l,0,vz,start-vz*(end*32.0751953125)],rectangle(x0,x1,z0,z1))
            x0,x1=((-9.39990234375,-6.5) if side<0 else (6.5,9.39990234375))
            z0,z1=((-32,-.009999752044677734) if end<0 else (.009998798370361328,32))
            l,r,b,t=CHARTS['moving-sidewalk']
            ux=(r-l)/(x1-x0)*(-1 if side>0 and end<0 else 1)
            ub=(r if ux<0 else l)-ux*x0
            vz=(t-b)/4.57*(-1 if side>0 and end<0 else 1)
            vb=t-vz*(end*32)
            add(1,side,False,[l,b,r,t],[ux,0,ub,0,vz,vb],rectangle(x0,x1,z0,z1))
    d=np.load(path);v=d['positions'];f=d['faces'];uv=d['uv0'].astype(float)
    normals=np.cross(v[f[:,1]]-v[f[:,0]],v[f[:,2]]-v[f[:,0]])
    upper=normals[:,1]>.9*np.linalg.norm(normals,axis=1)
    # Curb and fixed paving retain their actual finite source UV maps. Their
    # source topology is a genuine material/silhouette boundary, not repeat cells.
    for kind,bounds in ((3,CHARTS['moving-curb']),(4,(.70947265625,.99462890625,.1209716796875,.28466796875))):
        selected=chart(uv[f],bounds)&upper
        if kind==4:selected&=(np.abs(v[f][:,:,0]).min(1)<9.39990234375)
        for face in np.flatnonzero(selected):
            pts=v[f[face]][:,[0,2]].astype(float)
            matrix=np.c_[pts,np.ones(3)]
            if abs(np.linalg.det(matrix))<1e-10:continue
            fit=np.linalg.solve(matrix,uv[f[face]])
            side=int(np.sign(pts[:,0].mean()))
            l,r,b,t=bounds
            add(kind,side,False,[l,b,r,t],[*fit[:,0],*fit[:,1]],planes(pts))
    n.ints[lod*3:lod*3+3]=[len(rows),len(n.ints),len(n.floats)]
    for kind,side,scaled,bounds,uv,edges in rows:
        n.ints.extend([kind,side,int(scaled),len(edges)//3])
        n.floats.extend([*bounds,*uv,*edges])
    summary.append(dict(lod=lod,domains=len(rows),kinds={str(k):sum(r[0]==k for r in rows) for k in range(5)}))
n.floats.append(half)
n.write(a.output/'Types_ClarkStreet_Appearance.bin')
(a.output/'appearance-domains.json').write_text(json.dumps(summary,indent=2))
print(json.dumps(summary))
