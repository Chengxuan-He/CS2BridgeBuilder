"""Extract source sidewalk slab closure membership for independent side allocation."""
import argparse,sys,numpy as np,json
from pathlib import Path

from ClarkStreetStructure import chart
from ClarkStreetDeckIdentification import CHARTS
from ClarkStreet import Numbers
parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('decoded',type=Path);parser.add_argument('output',type=Path)
args=parser.parse_args();args.output.mkdir(parents=True,exist_ok=True)
n=Numbers();n.ints.extend([0]*6);report=[]
for lod,p in enumerate(sorted(args.decoded.glob('*.skin.npz'))):
 d=np.load(p);v,f=d['positions'],d['faces'];uv=d['uv0'][f];norm=np.cross(v[f[:,1]]-v[f[:,0]],v[f[:,2]]-v[f[:,0]]);upper=norm[:,1]>.9*np.linalg.norm(norm,axis=1);rows=[]
 # The two opposite middle-seam caps use a separate atlas island, not the
 # moving-sidewalk island. Identity comes from the measured near part and its
 # identical middle representation. Far simplification has no such cap: its
 # adjacent sloping steel triangles are not sidewalk replacements.
 seam=np.array([8661,12669,27521,30859] if lod<2 else [],dtype=int)
 if len(seam):
  caps=v[f[seam]]
  assert np.all(np.abs(caps[:,:,2])<.01001)
  assert np.allclose(np.abs(caps[:,:,0]).min(1),6.5)
  assert np.allclose(np.abs(caps[:,:,0]).max(1),9.39990234375)
  assert np.allclose(caps[:,:,1].min(1),0,atol=1e-7)
  assert np.allclose(caps[:,:,1].max(1),.20000076293945312)
 for kind,name in enumerate(['moving-sidewalk','moving-curb']):
  selected=np.flatnonzero(chart(uv,CHARTS[name])&~upper)
  if kind==0:selected=np.union1d(selected,seam)
  for face in selected:
   tri=f[face];side=int(np.sign(v[tri,0].mean()));assert (v[tri,0]*side>0).all()
   offset=len(n.floats);x=v[tri,0].astype(float)
   if kind==0:
    a,b=sorted([side*6.5,side*9.39990234375]);value=(x-a)/(b-a);scale=1/(b-a)
   else:value=x-side*6.5;scale=1
   n.floats.extend([*value,scale]);rows.append([int(face),side,kind,offset,*map(int,tri)])
 n.ints[lod*2:lod*2+2]=[len(rows),len(n.ints)]
 for row in rows:n.ints.extend(row)
 report.append({'lod':lod,'rows':rows,'source':str(p)})
n.write(args.output/'Types_ClarkStreet_WalkClosures.bin')
(args.output/'closure-membership.json').write_text(json.dumps(report,indent=2))
print([(x['lod'],len(x['rows'])) for x in report])
