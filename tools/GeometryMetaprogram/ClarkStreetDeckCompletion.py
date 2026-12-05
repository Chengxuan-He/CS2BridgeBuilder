"""Compile Clark Street lower deck and fixed sidewalk slab face partitions."""
import argparse,json,numpy as np
from pathlib import Path
from ClarkStreet import Numbers
from ClarkStreetStructure import chart
from ClarkStreetDeckIdentification import CHARTS
p=argparse.ArgumentParser(description=__doc__);p.add_argument('decoded',type=Path);p.add_argument('output',type=Path);a=p.parse_args();a.output.mkdir(parents=True,exist_ok=True)
paths=sorted(a.decoded.glob('*.skin.npz'));near=np.load(paths[0]);nt=near['positions'][near['faces']];nn=np.cross(nt[:,1]-nt[:,0],nt[:,2]-nt[:,0]);nearfaces=np.flatnonzero(chart(near['uv0'][near['faces']],CHARTS['moving-grating'])&(nn[:,1]>0));nearids=np.unique(near['faces'][nearfaces]);
n=Numbers();n.ints=[0]*9;n.floats=[6.300048828125,9.39990234375,6.5,-.030440807342529297];reports=[]
for lod,path in enumerate(paths):
 d=np.load(path);v,f,uv=d['positions'],d['faces'],d['uv0'];t=v[f];normal=np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0]);norm=np.linalg.norm(normal,axis=1);up=normal[:,1]>.9*norm;down=normal[:,1]<-.9*norm
 logical=v.copy();correspondence=[]
 if lod==2:
  for vertex in np.unique(f[chart(uv[f],CHARTS['moving-grating'])]):
   candidates=nearids[near['bone_indices'].ravel()[nearids]==d['bone_indices'].ravel()[vertex]];dist=np.linalg.norm(near['positions'][candidates]-v[vertex],axis=1);chosen=int(candidates[np.argmin(dist)]);logical[vertex]=near['positions'][chosen];correspondence.append(dict(vertex=int(vertex),nearVertex=chosen,distance=float(dist.min())))
 rows=[];lower=np.flatnonzero(chart(uv[f],CHARTS['moving-grating'])&(down if lod<2 else up))
 def add(face,role,poly):
  for k in range(1,len(poly)-1):
   points=[poly[0],poly[k],poly[k+1]]
   if role==0 and lod==2:points.reverse()
   side=int(np.sign(t[face,:,0].mean()));row=[int(face),role,side,len(n.floats)];skins=[]
   for weights in points:
    ix=np.flatnonzero(weights);aa=int(f[face,ix[0]]);bb=int(f[face,ix[-1]]);weight=float(weights[ix[-1]]) if len(ix)>1 else 0.
    row.extend([aa,bb]);bones=d['bone_indices'].ravel();skins.append((aa if bones[aa]==0 else bb) if aa!=bb and bones[aa]!=bones[bb] else -1);points=logical[f[face]] if role==0 and lod==2 else t[face];x=float(weights@points[:,0]);z=float(weights@points[:,2]);n.floats.extend([weight,x,z])
   row.extend(skins);rows.append(row)
 for face in lower:add(face,0,list(np.eye(3)))
 asphalt=np.flatnonzero(chart(uv[f],CHARTS['fixed-asphalt'])&~up)
 for face in asphalt:add(face,1,list(np.eye(3)))
 fixed=chart(uv[f],(.70947265625,.99462890625,.1209716796875,.28466796875))&~up
 for face in np.flatnonzero(fixed):
  x=np.abs(t[face,:,0]);boundary=9.39990234375
  if x.min()>=boundary:continue
  for role,sign in [(2,-1),(3,1)]:
   poly=[];weights=np.eye(3);dist=(x-boundary)*sign
   for j in range(3):
    q=(j+1)%3
    if dist[j]>=0:poly.append(weights[j])
    if dist[j]*dist[q]<0:poly.append(weights[j]+(weights[q]-weights[j])*(dist[j]/(dist[j]-dist[q])))
   if len(poly)>=3:add(face,role,poly)
 n.ints[lod*3:lod*3+3]=[len(rows),len(n.ints),len(lower)]
 for row in rows:n.ints.extend(row)
 domain=Numbers();domain.ints=[-2,1,*map(int,f[lower[0]]),-len(lower),*map(int,lower)]
 name='ChicagoDrawBridge'+('' if lod==0 else '_LOD'+str(lod))+'_Mesh_0'
 domain.write(a.output/('UvDomain_'+name+'.bin'))
 reports.append(dict(lod=lod,source=path.name,correspondence=correspondence,lower=lower.tolist(),rows=rows,roleCounts={str(k):sum(row[1]==k for row in rows) for k in range(4)}))
n.write(a.output/'Types_ClarkStreet_DeckCompletion.bin');(a.output/'deck-completion-membership.json').write_text(json.dumps(reports,indent=2));print([r['roleCounts'] for r in reports])

# Packed AoS program: retain X, assign the measured logical lower Y and per-row Z.
program=Numbers();load=[0]*20;store=[0]*20
load[:3]=[0,0,6];store[:3]=[10,0,6]
load[10:15]=[1,0,0,0,0];load[15:20]=[3,0,-1,0,0]
store[10:15]=[2,1,1,-2,0];store[15:20]=[2,1,2,-2,0]
program.ints=[0x32465041,2,1,4,-1,1,2,3,512,*load,*store]
program.write(a.output/'Types_ClarkStreet_LowerCoordinates.bin')
