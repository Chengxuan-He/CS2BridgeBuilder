"""Freeze the measured Fourth Street authored arch and portal face maps.

This emits numerical construction data only, never an intermediate network.
Source face order, UV attributes and exact all-LOD representation are retained.
"""
from pathlib import Path
import hashlib, json, struct, argparse, tempfile, zipfile
from DIYArtDecoNativeGeometry import ArtdecoNativeGeometry as NativeGeometry
from DIYArtDecoSections import plane_section, triangulate_section, rotation_between, projection_donor, uncovered_section
import numpy as np

parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('archive',type=Path)
parser.add_argument('game_data',type=Path)
parser.add_argument('output',type=Path)
parser.add_argument('--scratch',type=Path,required=True)
args=parser.parse_args()
expected='af848dd9ab0a9c93327008d5f4ae0aeb42b0e64a55adfa5731e69d12d46389a1'
assert hashlib.sha256(args.archive.read_bytes()).hexdigest()==expected, 'Source is not the measured mod 136168 version 1 archive'
args.scratch.mkdir(parents=True,exist_ok=True)
temporary=tempfile.TemporaryDirectory(prefix='artdeco-',dir=args.scratch)
ROOT=Path(temporary.name)
OUT=args.output
OUT.mkdir(parents=True,exist_ok=True)
reader=NativeGeometry(args.game_data/'Plugins/x86_64/PipelinePlugin.dll')
geometry_hashes={}
with zipfile.ZipFile(args.archive) as archive:
 for entry in archive.namelist():
  if not entry.endswith('.Geometry') or not Path(entry).name.startswith('4thStBridge'):continue
  raw=archive.read(entry);path=ROOT/Path(entry).name;path.write_bytes(raw)
  meshes=reader.read(path)
  assert len(meshes)==1, 'Measured source has one material mesh'
  np.savez(ROOT/(path.stem+'-0.npz'),**meshes[0])
  geometry_hashes[entry]=hashlib.sha256(raw).hexdigest()
(OUT/'source-identities.json').write_text(json.dumps(dict(archiveSha256=expected,geometry=geometry_hashes),indent=2))

def bbn(name, values, integer=False):
 a=np.asarray(values,dtype='<i4' if integer else '<f4').ravel()
 counts=[0]*6;counts[0 if integer else 4]=len(a)
 b=struct.pack('<6i',*counts)+a.tobytes()
 (OUT/(name+'.bin')).write_bytes(b+hashlib.sha256(b).digest())

# The authored round bases establish this common centre, independently of
# the source prefab root. Each original endpoint faces its own arch.
CENTER=0.8133544921875
CONTACT=2.+CENTER

def front_half(poly,q):
 result=[]
 for a,b in zip(poly,poly[1:]+poly[:1]):
  aa=a@q[:,2];bb=b@q[:,2];ia=aa<=CENTER;ib=bb<=CENTER
  if ia:result.append(a)
  if ia!=ib:result.append(a+(b-a)*((CENTER-aa)/(bb-aa)))
 return result

rows=[]
bbn('Types_DIYArtDecoFourthStreet_Terraform',[1600.,0.,1.])
bbn('Types_DIYArtDecoFourthStreet_Parameters',[17.9599609375,22.5400390625,80.,2.,22.7001953125,13.000244140625])
bbn('Types_DIYArtDecoFourthStreet_NodeParameters',[CONTACT,80.+2*CONTACT])
for source,stem in [('Deck','4thStBridgeDeck'),('Pillar','4thStBridgePillar')]:
 for lod in range(3):
  files=list(ROOT.glob(stem+('_LOD'+str(lod) if lod else '')+'_*.npz'))
  if lod==0:files=[p for p in files if '_LOD' not in p.name]
  assert len(files)==1
  m=np.load(files[0]);v=m['positions'];faces=m['faces'];normals=m['normals'];m.close();q=v[faces]
  if source=='Deck':
   labels=np.where(q[:,:,0].max(1)<-4,0,np.where(q[:,:,0].max(1)<0,1,np.where(q[:,:,0].min(1)>4,3,2)))
   displacements=np.array([-1,-1/3,1/3,1],dtype='f4')[labels]
   memberships=[np.ones(len(faces),dtype=bool)]
  else:
   cross=(q[:,:,0].min(1)<0)&(q[:,:,0].max(1)>0)
   memberships=[(~cross)&(q[:,:,0].max(1)<0),cross,(~cross)&(q[:,:,0].min(1)>0)]
   assert np.all(sum(x.astype(int) for x in memberships)==1)
  sections=plane_section(v[:,[2,1,0]],faces,CENTER) if source=='Pillar' else []
  for part,membership in enumerate(memberships):
   points=[];coeffs=[];gradients=[];ids=[];weights=[];triangles=[];source_faces=[];maps=[];coverage=np.zeros(len(faces));cap_ids=[]
   def emit(q,w,fi,reverse,c=None,cap=False):
    # Final construction datum lowers the native road relative to all structure.
    native=w@q;origin=native.copy();origin[:,1]-=22.7001953125
    if source=='Pillar':origin[:,2]-=CENTER
    if reverse:origin[:,[0,2]]*=-1
    packed=origin.astype('f4')
    if cap and np.linalg.norm(np.cross(packed[1]-packed[0],packed[2]-packed[0]))==0:return
    if cap and np.cross(packed[1]-packed[0],packed[2]-packed[0])[2]*(-1 if reverse else 1)<0:
     w=w[[0,2,1]];native=native[[0,2,1]];origin=origin[[0,2,1]]
    values=np.full(3,displacements[fi]) if source=='Deck' else w@(np.sign(q[:,0]) if c is None else c)
    if reverse:values*=-1
    gradient=np.linalg.lstsq(origin[1:]-origin[0],values[1:]-values[0],rcond=None)[0]
    bary=w if not cap else np.array([np.linalg.solve(np.vstack([v[faces[fi],:2].T,np.ones(3)]),np.r_[x[:2],1.]) for x in native])
    first=len(points);rotation=np.diag([-1.,1.,-1.]) if reverse else np.eye(3)
    for index in range(3):
     matrix=np.eye(4);matrix[:3,:3]=rotation
     if cap:matrix[:3,:3]=rotation@rotation_between(bary[index]@normals[faces[fi]],np.array([0.,0.,1.]))
     points.append(origin[index]);coeffs.append(values[index]);gradients.append(gradient);ids.append(faces[fi]);weights.append(bary[index]);maps.append(matrix.T.ravel())
    triangles.append([first,first+1,first+2]);source_faces.append(int(fi))
    if cap:cap_ids.append(len(triangles)-1)
   for reverse in ([False] if source=='Deck' else [False,True]):
    source_part=(2-part if part!=1 else 1) if reverse else part
    selected=memberships[source_part]
    for fi in np.flatnonzero(selected):
     q=v[faces[fi]].astype('f8');poly=list(np.eye(3))
     if source=='Pillar':poly=front_half(poly,q)
     for j in range(1,len(poly)-1):
      w=np.array([poly[0],poly[j],poly[j+1]])
      if np.linalg.det(w)<=1e-12:continue
      if not reverse:coverage[fi]+=np.linalg.det(w)
      emit(q,w,fi,reverse)
    if source=='Pillar' and part!=1:
     donors=[]
     for fi in np.flatnonzero(selected):
      q=v[faces[fi]].astype('f8');area=abs(np.linalg.det(np.stack([q[1,:2]-q[0,:2],q[2,:2]-q[0,:2]])))
      if area>1e-10:donors.append((area,int(fi)))
     covering=[]
     for other in sections:
      for triangle in triangulate_section(other):
       q=np.array([other[i][0][[2,1,0]] for i in triangle]);q[:,0]*=-1
       covering.append(q)
     for loop in sections:
      x=np.mean([entry[0][2] for entry in loop])
      if (source_part==0 and x>=0) or (source_part==2 and x<=0):continue
      for indices in triangulate_section(loop):
       original=np.array([np.r_[loop[i][0][[2,1,0]],loop[i][1]] for i in indices])[[0,2,1]]
       for patch in uncovered_section(original,covering,[0,1]):
        for k in range(1,len(patch)-1):
         q=patch[[0,k,k+1],:3];c=patch[[0,k,k+1],3]
         if np.linalg.norm(np.cross(q[1]-q[0],q[2]-q[0]))<1e-10:continue
         donor=projection_donor(v,faces,donors,q,[0,1])
         emit(q,np.eye(3),donor,reverse,c,True)
   prefix=f'Types_DIYArtDecoFourthStreet_{source}_{lod}_{part}_';points=np.asarray(points);gradients=np.asarray(gradients)
   for name,values in [('Origins',points),('Displacement',coeffs),('Frames',gradients[:,0]),('ShearY',gradients[:,1]),('ShearZ',gradients[:,2]),('Weights',weights),('FrameMaps',maps)]:bbn(prefix+name,values)
   for name,values in [('SourceTriangles',ids),('Triangles',triangles),('SourceFaces',source_faces)]:bbn(prefix+name,values,True)
   area=np.linalg.norm(np.cross(v[faces[:,1]]-v[faces[:,0]],v[faces[:,2]]-v[faces[:,0]]),axis=1)/2
   rows.append(dict(source=source,lod=lod,part=part,sourceFile=files[0].name,sourceFaces=int(membership.sum()),faces=len(triangles),vertices=len(points),capFaceIndices=cap_ids,retainedFractionPerSourceEndpoint=coverage.tolist(),removedSourceAreaPerEndpoint=float(np.sum(area[membership]*(1-coverage[membership]))),bounds=[points.min(0).tolist(),points.max(0).tolist()],removalRole='The outer endpoint half is replaced by the opposing endpoint inward half at the one shared centre. Both original inward contacts and their source channels remain. Measured centre sections are closed without changing either source outline.' if source=='Pillar' else 'None'))
(OUT/'measurements.json').write_text(json.dumps(rows,indent=2));print(json.dumps([{k:r[k] for k in ['source','lod','part','sourceFaces','faces','bounds']} for r in rows],indent=2))
temporary.cleanup()
