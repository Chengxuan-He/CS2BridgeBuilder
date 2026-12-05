"""Measured all-LOD Olympic arch/rigid-pier construction recipes."""
from pathlib import Path
import hashlib,json,struct,argparse,tempfile,zipfile
from DIYArtDecoNativeGeometry import ArtdecoNativeGeometry as NativeGeometry
from DIYArtDecoSections import plane_section, triangulate_section, rotation_between, section_distance, projection_donor, uncovered_section, radial_profile_points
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
  if not entry.endswith('.Geometry') or not Path(entry).name.startswith('OlympicBridge'):continue
  raw=archive.read(entry);path=ROOT/Path(entry).name;path.write_bytes(raw)
  meshes=reader.read(path)
  assert len(meshes)==1, 'Measured source has one material mesh'
  np.savez(ROOT/(path.stem+'-0.npz'),**meshes[0])
  geometry_hashes[entry]=hashlib.sha256(raw).hexdigest()
(OUT/'source-identities.json').write_text(json.dumps(dict(archiveSha256=expected,geometry=geometry_hashes),indent=2))
STATION=14.75
COLLAR=0.8598175048828125
DATUM=12.85986328125
# Keep the measured source datum above intact. The requested deck relation is
# baked into every structural origin and native local height range offline.
CONSTRUCTION_DATUM=DATUM-1.0

def bbn(name,values,integer=False):
 a=np.asarray(values,dtype='<i4' if integer else '<f4').ravel();counts=[0]*6;counts[0 if integer else 4]=len(a)
 b=struct.pack('<6i',*counts)+a.tobytes();(OUT/(name+'.bin')).write_bytes(b+hashlib.sha256(b).digest())

def clip(poly,q,axis,plane,lower):
 if np.all(q[:,axis]==plane):return poly
 result=[]
 for a,b in zip(poly,poly[1:]+poly[:1]):
  aa=a@q[:,axis];bb=b@q[:,axis];ia=aa<=plane if lower else aa>=plane;ib=bb<=plane if lower else bb>=plane
  if ia:result.append(a)
  if ia!=ib:result.append(a+(b-a)*((plane-aa)/(bb-aa)))
 return result

# Disjoint domains: arch above the footing collar between inner pier faces;
# original rigid end piers, including their inward-projecting footings.
DOMAINS=[[(1,COLLAR,False),(0,-STATION,False),(0,STATION,True)],
 [(1,COLLAR,True),(0,0,True)],[(1,COLLAR,False),(0,-STATION,True)],
 [(1,COLLAR,True),(0,0,False)],[(1,COLLAR,False),(0,STATION,False)]]
INNER=1.850006103515625
# Each shared solid retains the original inward half from both authored ends.
# Their outer duplicate halves are retired; exact centre sections close the join.
CENTER = 15.375
HALF = CENTER - STATION
FRAME = np.array([[0.,0.,1.],[0.,1.,0.],[-1.,0.,0.]])
records=[]
bbn('Types_DIYArtDecoOlympic_Terraform',[1600.,0.,1.])
bbn('Types_DIYArtDecoOlympic_NodeParameters',[HALF,2*CENTER])
for lod in range(3):
 files=list(ROOT.glob('OlympicBridge'+('_LOD'+str(lod) if lod else '')+'_*.npz'))
 if lod==0:files=[p for p in files if '_LOD' not in p.name]
 assert len(files)==1
 mesh=np.load(files[0]);v=mesh['positions'];faces=mesh['faces'];normals=mesh['normals'];mesh.close()
 coverage=np.zeros(len(faces));parts=[];sections={}
 for end,plane in [(1,-CENTER),(2,CENTER)]:
  loops=plane_section(v,faces,plane)
  assert len(loops)==1, 'The measured whole-pier centre has one closed outline'
  loop=loops[0];sections[end]=(loop,triangulate_section(loop))
 section_difference=section_distance(sections[1][0],sections[2][0])
 for part in range(5):
  ids=[];weights=[];points=[];coeffs=[];gradients=[];triangles=[];source_faces=[];frame_maps=[];cap_count=0;cap_faces=[]
  def emit(q,w,fi,end,corners=None,coefficients=None,cap=False,normal=None,axes=(1,2)):
   global cap_count
   native = w @ q
   mapped = native @ FRAME.T
   mapped[:,1]-=CONSTRUCTION_DATUM
   if end: mapped[:,2] += -CENTER if end==1 else CENTER
   packed=mapped.astype('f4')
   if cap and np.linalg.norm(np.cross(packed[1]-packed[0],packed[2]-packed[0]))==0:return
   values=w@np.sign(q[:,2]) if coefficients is None else w@coefficients
   gradient=np.linalg.lstsq(mapped[1:]-mapped[0],values[1:]-values[0],rcond=None)[0]
   bary=w if corners is None else np.array([np.linalg.solve(np.vstack([v[faces[fi]][:,axes].T,np.ones(3)]),np.r_[x[list(axes)],1.]) for x in native])
   first=len(points)
   for j in range(3):
    points.append(mapped[j]);coeffs.append(values[j]);gradients.append(gradient);ids.append(faces[fi]);weights.append(bary[j])
    matrix=np.eye(4)
    if cap:
     source_normal=bary[j]@normals[faces[fi]]
     # The inward first half closes toward -X; the second closes toward +X.
     desired=np.array([-1. if end==1 else 1.,0.,0.]) if normal is None else normal
     matrix[:3,:3]=FRAME@rotation_between(source_normal,desired)@FRAME.T
    frame_maps.append(matrix.T.ravel())
   triangles.append([first,first+1,first+2]);source_faces.append(fi)
   if cap:cap_count+=1;cap_faces.append(len(triangles)-1)
  for end in ([0] if part==0 else [1,2]):
   domain=0 if part==0 else (1 if end==1 else 3) if part==1 else (2 if end==1 else 4)
   extra=[] if part<2 else [(2,-INNER,True)] if part==2 else [(2,-INNER,False),(2,INNER,True)] if part==3 else [(2,INNER,False)]
   for fi,face in enumerate(faces):
    q=v[face].astype('f8')
    if np.all(q[:,1]==COLLAR) and domain in (0,2,4):continue
    if domain==0 and (np.all(q[:,0]==STATION) or np.all(q[:,0]==-STATION)):continue
    if len(extra)==2 and (np.all(q[:,2]==-INNER) or np.all(q[:,2]==INNER)):continue
    poly=list(np.eye(3));cuts=DOMAINS[domain]+extra
    if end:cuts=cuts+[(0,-CENTER if end==1 else CENTER,end==2)]
    for axis,plane,lower in cuts:
     poly=clip(poly,q,axis,plane,lower)
     if len(poly)<3:break
    for j in range(1,len(poly)-1):
     w=np.array([poly[0],poly[j],poly[j+1]]);fraction=np.linalg.det(w)
     if fraction<=1e-12:continue
     coverage[fi]+=fraction;emit(q,w,fi,end)
   if end and section_difference>1e-5:
    # A source face from the corresponding physical role supplies the cap's
    # native channels/UV projection. Source faces themselves remain unchanged.
    donors=[]
    for fi,face in enumerate(faces):
     q=v[face].astype('f8');centre=q.mean(0)
     if (end==1 and centre[0]>-STATION) or (end==2 and centre[0]<STATION):continue
     if (part==1)!=(centre[1]<COLLAR):continue
     if part==2 and centre[2]>-INNER:continue
     if part==3 and not -INNER<=centre[2]<=INNER:continue
     if part==4 and centre[2]<INNER:continue
     area=abs(np.linalg.det(np.stack([q[1,1:]-q[0,1:],q[2,1:]-q[0,1:]])))
     if area>1e-10:donors.append((area,fi))
    loop,caps=sections[end]
    other_loop,other_caps=sections[3-end]
    covering=[np.array([other_loop[i][0] for i in triangle]) for triangle in other_caps]
    for indices in caps:
     original=np.array([np.r_[loop[i][0],loop[i][1]] for i in indices])
     for patch in uncovered_section(original,covering,[1,2]):
      for k in range(1,len(patch)-1):
       q=patch[[0,k,k+1],:3];c=patch[[0,k,k+1],3]
       if np.linalg.norm(np.cross(q[1]-q[0],q[2]-q[0]))<1e-10:continue
       if end==1:q=q[[0,2,1]];c=c[[0,2,1]]
       poly=list(np.eye(3))
       for axis,plane,lower in [(1,COLLAR,part==1)]+extra:
        poly=clip(poly,q,axis,plane,lower)
        if len(poly)<3:break
       for j in range(1,len(poly)-1):
        w=np.array([poly[0],poly[j],poly[j+1]])
        if np.linalg.det(w)<=1e-12:continue
        donor=projection_donor(v,faces,donors,w@q,[1,2])
        emit(q,w,donor,end,corners=True,coefficients=c,cap=True)
  # Native node supports expose the original arch-contact cuts at terminals.
  # Close those measured interfaces at every LOD, not only the far columns.
  # Native render groups select LOD independently. The original far columns
  # retract at their inner interfaces; a measured collar joins the common
  # near/middle rectangle to the unmodified far centre section. Original far
  # faces remain; only new source-derived contact surfaces are added.
  if part in (2,4):
   def profile(plane):
    candidates=[]
    for loop in plane_section(v,faces,plane):
     q=np.array([x[0] for x in loop]);poly=list(np.eye(len(q)))
     for axis,bound,lower in [(1,COLLAR,False),(2,-INNER if part==2 else INNER,part==2)]:
      poly=clip(poly,q,axis,bound,lower)
      if len(poly)<3:break
     if len(poly)<3:continue
     points2=np.asarray(poly)@q
     area=abs(np.sum(points2[:,1]*np.roll(points2[:,2],-1)-points2[:,2]*np.roll(points2[:,1],-1)))
     if area>1e-7:candidates.append((area,points2))
    return max(candidates,key=lambda item:item[0])[1]
   z0,z1=(-3.6500244140625,-INNER) if part==2 else (INNER,3.6500244140625)
   outline=np.array([[COLLAR,z0],[DATUM,z0],[DATUM,z1],[COLLAR,z1]])
   centre=outline.mean(0)
   for end in (1,2):
    near_x=-STATION if end==1 else STATION;mid_x=-CENTER if end==1 else CENTER
    patches=[]
    fine_triangles=[np.c_[np.full(3,near_x),outline[list(t)]] for t in ((0,1,2),(0,2,3))]
    interface_patches=list(fine_triangles)
    if lod==2:
     middle=profile(mid_x);original_inner=profile(near_x)
     angles=np.unique(np.round(np.arctan2(np.r_[outline[:,1]-centre[1],middle[:,2]-centre[1]],np.r_[outline[:,0]-centre[0],middle[:,1]-centre[0]]),10))
     outer=radial_profile_points(outline,centre,angles);inner=radial_profile_points(middle[:,1:],centre,angles)
     outer=np.c_[np.full(len(outer),near_x),outer];inner=np.c_[np.full(len(inner),mid_x),inner]
     for i in range(len(outer)):
      j=(i+1)%len(outer)
      for q in (np.array([outer[i],outer[j],inner[j]]),np.array([outer[i],inner[j],inner[i]])):
       cross=np.cross(q[1]-q[0],q[2]-q[0]);radial=np.r_[0.,q[:,1:].mean(0)-centre]
       if cross@radial<0:q=q[[0,2,1]]
       if np.linalg.norm(np.cross(q[1]-q[0],q[2]-q[0]))>1e-9:patches.append(q)
     inner_loop=[(x,0.) for x in original_inner]
     for t in triangulate_section(inner_loop):
      interface_patches.extend(uncovered_section(original_inner[list(t)],fine_triangles,[1,2]))
    # Original geometry was continuous across this cut and may deliberately
    # have no internal end face. Close the actual union interface, subtracting
    # real coplanar source faces below rather than subtracting solid volume.
    for polygon in interface_patches:
     for k in range(1,len(polygon)-1):
      q=polygon[[0,k,k+1]];normal=np.cross(q[1]-q[0],q[2]-q[0])
      if normal[0]*(1 if end==1 else -1)<0:q=q[[0,2,1]]
      if np.linalg.norm(np.cross(q[1]-q[0],q[2]-q[0]))>1e-9:patches.append(q)
    for q in patches:
     normal=np.cross(q[1]-q[0],q[2]-q[0]);normal/=np.linalg.norm(normal)
     axes=[x for x in range(3) if x!=int(np.argmax(abs(normal)))]
     candidates=[];coplanar=[]
     for fi,face in enumerate(faces):
      source=v[face].astype('f8');c=source.mean(0)
      if (end==1 and c[0]>-STATION) or (end==2 and c[0]<STATION):continue
      if c[1]<COLLAR or (part==2 and c[2]>-INNER) or (part==4 and c[2]<INNER):continue
      area=abs(np.linalg.det(np.stack([source[1,axes]-source[0,axes],source[2,axes]-source[0,axes]])))
      if area>1e-9:candidates.append((area,fi))
      if np.max(abs((source-q[0])@normal))<1e-7:coplanar.append(source)
     for polygon in uncovered_section(q,coplanar,axes):
      for k in range(1,len(polygon)-1):
       piece=polygon[[0,k,k+1]]
       if np.linalg.norm(np.cross(piece[1]-piece[0],piece[2]-piece[0]))<1e-9:continue
       donor=projection_donor(v,faces,candidates,piece,axes)
       emit(piece,np.eye(3),donor,end,corners=True,coefficients=np.full(3,-1. if part==2 else 1.),cap=True,normal=normal,axes=axes)
  prefix=f'Types_DIYArtDecoOlympic_{lod}_{part}_';points=np.asarray(points);gradients=np.asarray(gradients)
  for name,values in [('Origins',points),('Displacement',coeffs),('Frames',gradients[:,0]),('ShearY',gradients[:,1]),('ShearZ',gradients[:,2]),('Weights',weights),('FrameMaps',frame_maps)]:bbn(prefix+name,values)
  for name,values in [('SourceTriangles',ids),('Triangles',triangles),('SourceFaces',source_faces)]:bbn(prefix+name,values,True)
  parts.append(dict(part=part,triangles=len(triangles),capTriangles=cap_count,capFaceIndices=cap_faces,vertices=len(points),bounds=[points.min(0).tolist(),points.max(0).tolist()]))
 assert np.max(coverage)<=1+1e-8
 areas=np.linalg.norm(np.cross(v[faces[:,1]]-v[faces[:,0]],v[faces[:,2]]-v[faces[:,0]]),axis=1)/2
 records.append(dict(lod=lod,source=files[0].name,sourceTriangles=len(faces),parts=parts,centreSectionDifference=section_difference,retainedSourceFraction=coverage.tolist(),removedSourceArea=float(np.sum(areas*(1-coverage))),removalRole='Outer half of both original endpoint piers, replaced by the opposite inward half at one shared native node; original inward interfaces retained. Centre caps close each half without changing its outline.'))
bbn('Types_DIYArtDecoOlympic_Parameters',[10.,10.,29.5,CONSTRUCTION_DATUM,COLLAR,STATION])
# The generated network piece uses its local envelope; retain all other recorded
# generator constants while updating the maximum to the authored construction top.
generator_name='Types_DIYArtDecoOlympic_DIYArtDecoOlympicBridgeGenerator_cs.bin'
generator_path=Path(__file__).resolve().parents[2]/'assets'/'HardcodedNumbers'/'DIYArtDecoOlympic'/generator_name
generator_bytes=bytearray(generator_path.read_bytes())
generator_counts=struct.unpack_from('<6i',generator_bytes)
generator_f32=24+sum(n*s for n,s in zip(generator_counts[:4],[4,4,8,8]))
struct.pack_into('<f',generator_bytes,generator_f32+2*4,DATUM-CONSTRUCTION_DATUM)
generator_bytes[-32:]=hashlib.sha256(generator_bytes[:-32]).digest()
(OUT/generator_name).write_bytes(generator_bytes)
(OUT/'measurements.json').write_text(json.dumps(records,indent=2));print(json.dumps([dict(lod=r['lod'],parts=r['parts'],removedSourceArea=r['removedSourceArea']) for r in records],indent=2))
temporary.cleanup()


