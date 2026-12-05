"""Partition the measured Burrard steel into a span and native fixed-node terminals.

Input is the isolated whole-source numerical stage from DIYTruss.py, never runtime
mesh discovery. Original face identities and barycentric attribute recipes survive.
"""
import argparse
import hashlib
import json
import struct
from pathlib import Path
import numpy as np


def record_terminals(source: Path, destination: Path):
 destination.mkdir(parents=True, exist_ok=True)
 D=np.float32(4.560264587402344);L=np.float32(59.64990234375);H=float(L/2);cut=H-float(D)
 def load(lod,key,integer=False):
  b=(source/f'Types_DIYTruss_0_{lod}_{key}.bin').read_bytes();h=struct.unpack('<6i',b[:24]);return np.frombuffer(b,dtype='<i4'if integer else'<f4',offset=24,count=h[0]if integer else h[4])
 def emit(key,value,integer=False):
  value=np.asarray(value,dtype='<i4'if integer else'<f4').ravel();h=[0]*6;h[0 if integer else 4]=len(value);raw=struct.pack('<6i',*h)+value.tobytes();(destination/('Types_DIYTruss_Terminal_'+key+'.bin')).write_bytes(raw+hashlib.sha256(raw).digest())
 def clip(poly,xyz,bound,sign):
  out=[]
  for a,b in zip(poly,poly[1:]+poly[:1]):
   da=sign*(a@xyz[:,2]-bound);db=sign*(b@xyz[:,2]-bound)
   if da>=0:out.append(a)
   if (da<0 and db>0)or(da>0 and db<0):out.append(a+(b-a)*(da/(da-db)))
  return out
 reports=[]
 for lod in range(3):
  vertices=load(lod,'Origins').reshape(-1,3).astype('f8');faces=load(lod,'Corners',True).reshape(-1,3);ids=load(lod,'Vertices',True);coeff=load(lod,'Displacement');grad=load(lod,'Frames');faceAreas=np.linalg.norm(np.cross(vertices[faces[:,1]]-vertices[faces[:,0]],vertices[faces[:,2]]-vertices[faces[:,0]]),axis=1)/2
  covered=np.zeros(len(faces));lodRows=[]
  for region in range(4):
   coords=[];weights=[];triangles=[];sourceFaces=[];sourceTri=[];displacements=[];gradients=[];area=0
   for fi,face in enumerate(faces):
    xyz=vertices[face];poly=list(np.eye(3))
    if region in (0,3):poly=clip(clip(poly,xyz,-cut,1),xyz,cut,-1)
    elif region==1:poly=clip(poly,xyz,-cut,-1)
    else:poly=clip(poly,xyz,cut,1)
    if len(poly)<3:continue
    for j in range(1,len(poly)-1):
     ws=np.array([poly[0],poly[j],poly[j+1]]);ps=ws@xyz
     ar=np.linalg.norm(np.cross(ps[1]-ps[0],ps[2]-ps[0]))/2
     if ar==0:continue
     area+=ar
     if region!=3:covered[fi]+=ar
     start=len(coords);cs=ws@coeff[face];gs=ws@grad[face]
     if region==1:ps[:,2]+=H
     elif region==2:ps[:,2]=H-ps[:,2]
     elif region==3:ps[:,2]*=-1
     coords.extend(ps);weights.extend(ws);sourceTri.extend([ids[face]]*3);triangles.append([start,start+2,start+1] if region in (2,3) else [start,start+1,start+2]);sourceFaces.append(fi);displacements.extend(cs);gradients.extend(gs)
   prefix=f'{region}_{lod}_';emit(prefix+'Origins',coords);emit(prefix+'Weights',weights);emit(prefix+'SourceTriangles',sourceTri,True);emit(prefix+'Corners',triangles,True);emit(prefix+'SourceFaces',sourceFaces,True);emit(prefix+'Displacement',displacements);emit(prefix+'Frames',gradients)
   lodRows.append(dict(region=region,vertices=len(coords),triangles=len(triangles),sourceArea=area,min=np.min(coords,axis=0).tolist(),max=np.max(coords,axis=0).tolist()))
  residual=float(abs(covered-faceAreas).max());assert residual<1e-10
  reports.append(dict(lod=lod,originalTriangles=len(faces),regions=lodRows,sourceFaceAreaCoverageResidual=residual,originalArea=float(faceAreas.sum()),activeRegionSets=[[0,1,2],[3,1,2]]))
 emit('Parameters',[D,L,np.float32(L-2*D)]+[v for r in reports[0]['regions'][1:3] for v in [r['min'][1],r['max'][1]]])
 (destination/'terminal-partition.json').write_text(json.dumps(dict(reservation=float(D),sourceSpan=float(L),bodyReferenceLength=float(np.float32(L-2*D)),lods=reports,evidenceLimit='Offline original triangle partition and native-node local terminal candidates, not finalized placement graph or rendered/native collision acceptance. Each mutually exclusive active region set covers every original steel face once by total area. Region3 is the exact reflected alternative of region0, not an additional simultaneous span. Terminal regions retain embedded source material inside the portal.'),indent=2))
 print('PASS source triangle coverage all3LODs; output',destination)


if __name__ == "__main__":
 parser = argparse.ArgumentParser(description=__doc__)
 parser.add_argument("source", type=Path)
 parser.add_argument("output", type=Path)
 arguments = parser.parse_args()
 record_terminals(arguments.source, arguments.output)
