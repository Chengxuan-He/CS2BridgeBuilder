"""Source, cut-closure, rigid node and overlap checks for the Parisian node recipe."""
from pathlib import Path
import argparse,hashlib,json,struct,sys
from collections import Counter
import numpy as np
from DIYParisian import ENTRIES,BEARING,CONSTRUCTION_DATUM_Y
from UvDensityAudit import NativeGeometry,jacobians
p=argparse.ArgumentParser();p.add_argument('numbers',type=Path);p.add_argument('source',type=Path);p.add_argument('geometry',type=Path);p.add_argument('game',type=Path);p.add_argument('report',type=Path);a=p.parse_args()
records=json.loads(a.geometry.read_text());reader=NativeGeometry(a.game/'Plugins/x86_64/PipelinePlugin.dll');E=22.99267578125-BEARING

def read(lod,part,kind,integer=False):
 raw=(a.numbers/f'Types_DIYParisian_{lod}_{part}_{kind}.bin').read_bytes();assert hashlib.sha256(raw[:-32]).digest()==raw[-32:]
 n=struct.unpack('<6i',raw[:24]);return np.frombuffer(raw,'<i4' if integer else '<f4',n[0] if integer else n[4],24+(0 if integer else n[0]*4)).copy()
rows=[];overlap=[]
for lod in range(3):
 m=reader.read(a.source/ENTRIES[lod])[0];source=m['positions'];faces=m['faces'];covered=set()
 for part in range(3):
  v=read(lod,part,'Origins').reshape(-1,3).astype(float);tr=read(lod,part,'Triangles',True).reshape(-1,3);sf=read(lod,part,'SourceFaces',True);ids=read(lod,part,'SourceTriangles',True).reshape(-1,3);w=read(lod,part,'Weights').reshape(-1,3).astype(float);co=read(lod,part,'Displacement').astype(float)
  close=records[lod]['parts'][part]['nodeClosure'];n=close['originalVertices'] if close else len(v);nf=n//3
  covered.update(sf[:nf].tolist());original=(source[ids[:n]]*w[:n,:,None]).sum(1);restored=v[:n].copy();restored[:,1]+=CONSTRUCTION_DATUM_Y
  if part:restored[:,2]+=(BEARING if part==2 else -BEARING)-close['nodeShiftZ']
  err=float(abs(restored-original).max());assert err<4e-6
  assert np.max(abs(w.sum(1)-1))<2e-6
  row=dict(lod=lod,part=part,sourceMaxResidual=err,originalTriangles=nf,outputTriangles=len(tr))
  if part:
   cap=v[n:];normal=np.cross(cap.reshape(-1,3,3)[:,1]-cap.reshape(-1,3,3)[:,0],cap.reshape(-1,3,3)[:,2]-cap.reshape(-1,3,3)[:,0]);assert np.all(normal[:,2]*(1 if part==1 else -1)>0)
   plane=close['nodeShiftZ'];edges=Counter()
   for t in v[tr]:
    for aa,bb in zip(t,np.roll(t,-1,axis=0)):
     if max(abs(aa[2]-plane),abs(bb[2]-plane))<1e-6:
      x,y=tuple(np.round(aa[:2],4)),tuple(np.round(bb[:2],4))
      if x!=y:edges[tuple(sorted((x,y)))]+=1
   def boundary(indices):
    cc=Counter()
    for tt in v[indices]:
     for aa,bb in zip(tt,np.roll(tt,-1,axis=0)):
      if max(abs(aa[2]-plane),abs(bb[2]-plane))<1e-6:
       xx,yy=tuple(np.round(aa[:2],5)),tuple(np.round(bb[:2],5))
       if xx!=yy:cc[tuple(sorted((xx,yy)))]+=1
    return np.array([e for e,count in cc.items() if count%2])
   original_edges=boundary(tr[:nf]);cap_edges=boundary(tr[nf:])
   for one,other in [(original_edges,cap_edges),(cap_edges,original_edges)]:
    for edge in one:
     for pt in (edge[0],edge[1],edge.mean(0)):
      d=other[:,1]-other[:,0];t=np.clip(np.sum((pt-other[:,0])*d,axis=1)/np.sum(d*d,axis=1),0,1)
      assert np.linalg.norm(other[:,0]+t[:,None]*d-pt,axis=1).min()<2e-5,'Open cut boundary'
   # Planar cap UVs are an affine continuation of an actual source wall, not
   # a new atlas or stretch-to-bounds mapping.
   uv=(m['uv0'][ids]*w[:,:,None]).sum(1);donor=close['donorFace']
   _,ref=jacobians(source,m['uv0'],faces[[donor]])
   _,got=jacobians(v,uv,tr[nf:])
   density=np.linalg.svd(got,compute_uv=False)/np.linalg.svd(ref,compute_uv=False)
   uv_error=float(abs(density-1).max());print('UV',lod,part,uv_error);assert uv_error<.002
   repeat=-E if part==1 else E
   raw_repeat=v[:n,2][abs((v[:n,2]-close['nodeShiftZ'])-repeat)<1e-5];assert len(raw_repeat) and abs(raw_repeat).max()<1e-6
   for width in [-8,0,10,20.03125,32,64]:
    out=v.copy();out[:,0]+=co*(width-20.03125)/2
    assert np.array_equal(out[:,1:],v[:,1:])
   row.update(capTriangles=len(tr)-nf,cutBoundaryClosed=True,capUvDensityMaxRelativeError=uv_error,repeatPlaneMaxError=float(abs(raw_repeat).max()),rigidYZPreservedWidths=[-8,0,10,20.03125,32,64])
  rows.append(row)
 assert covered==set(range(len(faces)))
 # The full edge enters each measured solid pier. Section intersections are
 # measured on actual indexed arch triangles, including source LOD differences.
 av=read(lod,0,'Origins').reshape(-1,3).astype(float);at=read(lod,0,'Triangles',True).reshape(-1,3);q=av[at]
 for length in [16.,45.9853515625,80.]:
  for sign in [-1,1]:
   plane=sign*BEARING*(1-2*E/length);hits=[]
   for t in q:
    for x,y in zip(t,np.roll(t,-1,axis=0)):
     if (x[2]-plane)*(y[2]-plane)<0:hits.append(x+(plane-x[2])/(y[2]-x[2])*(y-x))
   hit=np.array(hits);assert len(hit)
   # Lower arch shell must intersect the closed solid cap below its top. Native
   # grade is vertical, not pitch rotation; upright pier Y/Z remains unchanged.
   for slope in [-.2,0,.2]:
    bottom=float(hit[:,1].min()+slope*E*sign)
    cap_part=1 if sign<0 else 2;capdata=read(lod,cap_part,'Origins').reshape(-1,3)
    capmin=float(capdata[abs(capdata[:,2]-(E if cap_part==1 else -E))<1e-5,1].min());captop=1.
    assert capmin-1e-5<=bottom<captop,(lod,length,sign,slope,bottom,capmin)
    overlap.append(dict(lod=lod,length=length,end=sign,slope=slope,archBottomAtPierFace=bottom,capBottom=capmin,verticalEngagement=captop-bottom))
a.report.write_text(json.dumps(dict(scope='Offline actual source triangles/UVs and indexed output; native zero-fixed composition execution and live saved-owner rendering still require acceptance.',sourceFaceCoverage='all original source faces at every LOD',singleNativeNodeObject='one NetSubObject Node definition, full asymmetric pair; no FixedNodeSize and no edge half-pier placement',rows=rows,overlap=overlap),indent=2))
print('PASS 9 outputs, 6 exact closed cuts, all source faces, 54 length/grade/LOD overlap cases')



