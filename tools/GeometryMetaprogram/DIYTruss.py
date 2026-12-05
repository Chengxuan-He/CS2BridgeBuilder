"""DIY Truss measured prototype analysis; no source writes."""
import pathlib,json,struct,hashlib,tempfile,zipfile,argparse,numpy as np
from UvDensityAudit import NativeGeometry
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('archive',type=pathlib.Path)
parser.add_argument('game_data',type=pathlib.Path)
parser.add_argument('output',type=pathlib.Path)
parser.add_argument('--report',type=pathlib.Path,required=True)
a=parser.parse_args()
dest=a.output;dest.mkdir(parents=True,exist_ok=True)
temporary=tempfile.TemporaryDirectory(prefix='diy-truss-',dir=dest.parent);out=pathlib.Path(temporary.name)
reader=NativeGeometry(a.game_data/'Plugins/x86_64/PipelinePlugin.dll')
source_records=[]
with zipfile.ZipFile(a.archive) as archive:
 for entry in archive.namelist():
  if not entry.startswith('VancouverTrussBridge') or not entry.endswith('.Geometry'):continue
  source=out/pathlib.Path(entry).name;raw=archive.read(entry);source.write_bytes(raw)
  meshes=reader.read(source)
  assert len(meshes)==1
  np.savez(out/(source.stem+'_0.npz'),**meshes[0])
  source_records.append(dict(entry=entry,sha256=hashlib.sha256(raw).hexdigest(),bytes=len(raw)))
def bbn(key,f=(),i=()):
 a=np.asarray(i,dtype='<i4').ravel();b=np.asarray(f,dtype='<f4').ravel();raw=struct.pack('<6i',len(a),0,0,0,len(b),0)+a.tobytes()+b.tobytes();(dest/('Types_DIYTruss_'+key+'.bin')).write_bytes(raw+hashlib.sha256(raw).digest())
def groups(v,f,ids):
 _,inv=np.unique(v,axis=0,return_inverse=True);g=inv[f[ids]];e=np.concatenate([g[:,[0,1]],g[:,[1,2]],g[:,[2,0]]]);_,labels=connected_components(coo_matrix((np.ones(len(e)),(e[:,0],e[:,1])),shape=(inv.max()+1,inv.max()+1)),directed=False);fl=labels[g[:,0]];return[ids[fl==k] for k in np.unique(fl)]
report=[];reference={}
for part,family in enumerate(['VancouverTrussBridge','VancouverTrussBridgePillar']):
 for lod in range(3):
  token=family+('_LOD'+str(lod) if lod else '')+'_';p=next(p for p in out.glob(token+'*.npz') if not (lod==0 and '_LOD' in p.name));m=np.load(p);v=m['positions'];faces=m['faces'];m.close();q=v[faces];axis=2 if part==0 else 0;x=q[:,:,axis]
  # Reviewed longitudinal side-frame envelope and portal columns, based on full-detail source.
  side=(x.min(1)>=8.85)|(x.max(1)<=-8.85)
  assignments=np.full(len(faces),-1,dtype=int);recipes={0:('left',0.,-1.),1:('right',0.,1.)};assignments[side & (x.mean(1)<0)]=0;assignments[side & (x.mean(1)>0)]=1
  if part==0:
   islands=[dict(faces=g.tolist(),min=q[g].min((0,1)).tolist(),max=q[g].max((0,1)).tolist()) for g in groups(v,faces,np.arange(len(faces)))];nextid=2
   # Each disconnected brace is one complete authored member. End caps share that identity.
   for island in islands:
    if len(island['faces'])>100:continue
    ids=np.asarray(island['faces']);lo,hi=np.array(island['min']),np.array(island['max']);central=max(abs(lo[2]),abs(hi[2]))<1
    label=('longitudinal' if central else 'diagonal')+str(nextid)
    if lod==0:reference[part,nextid]=(label,(lo[2]+hi[2])/2,(hi[2]-lo[2])/2)
    label,center,reach=reference[part,nextid];recipes[nextid]=(label,0.,0.) if central else(label,1/reach,-center/reach)
    assignments[ids]=nextid;nextid+=1
   for ids in groups(v,faces,np.flatnonzero(assignments<0)):
    # Remaining members are the nine transverse top ties at the recorded arch stations.
    lo=q[ids].min((0,1));hi=q[ids].max((0,1));key=nextid
    if lod==0:reference[part,key]=('tie'+str(key),(lo[2]+hi[2])/2,(hi[2]-lo[2])/2)
    label,center,reach=reference[part,key];recipes[key]=(label,1/reach,-center/reach);assignments[ids]=key;nextid+=1
  else:
   # The full-detail lower mass ends at Y=22.18603515625. It is a foundation, never the deck base.
   foundation=q[:,:,1].max(1)<=22.3
   assignments[foundation]=2
   crossbeam=(np.abs(q[:,:,0]).max(1)<=9.01)&(q[:,:,1].min(1)>=47.4)
   assignments[crossbeam]=3
   # Central upper portal crossbeam, distinct from rigid side columns.
   assignments[assignments<0]=3
   for key in (2,3):
    ids=np.flatnonzero(assignments==key);lo=q[ids].min((0,1));hi=q[ids].max((0,1))
    if lod==0:reference[part,key]=(('foundation' if key==2 else 'portal_crossbeam'),(lo[0]+hi[0])/2,(hi[0]-lo[0])/2)
    label,center,reach=reference[part,key];recipes[key]=(label,1/reach,-center/reach)
  # Source-frame positions and exact original attribute indices; only index splitting at part seams.
  origins=np.column_stack((v[:,2],v[:,1],-v[:,0]+np.float32(np.float32(np.float32(-29.64990234375)+np.float32(30))/np.float32(2)))) if part==0 else np.column_stack((-v[:,0],v[:,1]-np.float32(41),-v[:,2]+np.float32(-5.040008544921875)))
  ids=[];coeff=[];grad=[];corners=np.empty_like(faces);lookup={}
  for fi,face in enumerate(faces):
   role=int(assignments[fi]);_,scale,offset=recipes[role]
   values=scale*origins[face,0]+(offset if part==0 else -offset)
   gradient=np.array([scale,0.,0.],dtype='<f4')
   if part==1 and role==2:
    # The lower mass is two side footings joined by authored centre panels, not
    # one stretched footing. Preserve the complete column/footing interfaces.
    # Original panels already carry centre and boundary corners; interpolate
    # between those measured contacts without adding or removing source faces.
    values=np.where(np.abs(v[face,0])<.00001,0.,np.sign(origins[face,0])).astype('<f4')
    edges=origins[face[1:]].astype('f8')-origins[face[0]].astype('f8')
    gradient=np.linalg.lstsq(edges,values[1:].astype('f8')-float(values[0]),rcond=None)[0].astype('<f4')
    assert np.max(np.abs(edges@gradient-(values[1:]-values[0])))<1e-5
   if part==1 and role==3:
    # Complete authored end collars begin at +/-8.85986328125 in LOD0.
    # They and the columns translate rigidly; the crossbeam interior spans
    # their measured inner connections. Far welded collars inherit this profile.
    reach=np.float32(8.85986328125)
    values=np.clip(origins[face,0]/reach,-1.,1.).astype('<f4')
    edges=origins[face[1:]].astype('f8')-origins[face[0]].astype('f8')
    if np.all(np.abs(origins[face,0])<=reach):
     gradient=np.array([np.float32(1)/reach,0.,0.],dtype='<f4')
    elif np.ptp(values)==0:
     gradient=np.zeros(3,dtype='<f4')
    else:
     gradient=np.linalg.lstsq(edges,values[1:].astype('f8')-float(values[0]),rcond=None)[0].astype('<f4')
    assert np.max(np.abs(edges@gradient-(values[1:]-values[0])))<1e-5
   for ci,vi in enumerate(face):
    key=(int(vi),role,gradient.tobytes())
    if key not in lookup:
     lookup[key]=len(ids);ids.append(vi);coeff.append(values[ci]);grad.append(gradient)
    corners[fi,ci]=lookup[key]
  ids=np.asarray(ids,dtype='<i4');coeff=np.asarray(coeff,dtype='<f4');grad=np.asarray(grad,dtype='<f4');org=origins[ids].astype('<f4');prefix=f'{part}_{lod}_'
  if part==0:
   bbn(prefix+'Origins',f=org);bbn(prefix+'Displacement',f=coeff);bbn(prefix+'Frames',f=grad[:,0]);bbn(prefix+'Vertices',i=ids);bbn(prefix+'Corners',i=corners)
  else:
   # Native object collision consumes the complete LOD0 render bounds as a box.
   # Preserve the roadway opening by giving actual foundation, column bodies and
   # upper portal assembly separate ownership, without cutting any source face.
   # These offline bands select existing authored joints, not new width rules.
   collision=np.where(q[:,:,0].mean(1)<0,0,1)
   collision[q[:,:,1].max(1)<=22.3]=2
   collision[q[:,:,1].min(1)>=47.4]=3
   partitions=[]
   for group in range(4):
    source_faces=np.flatnonzero(collision==group).astype('<i4')
    retained,local=np.unique(corners[source_faces],return_inverse=True)
    key=f'{group+1}_{lod}_'
    bbn(key+'Origins',f=org[retained]);bbn(key+'Displacement',f=coeff[retained]);bbn(key+'Frames',f=grad[retained,0])
    bbn(key+'ShearY',f=grad[retained,1]);bbn(key+'ShearZ',f=grad[retained,2])
    bbn(key+'Vertices',i=ids[retained]);bbn(key+'Corners',i=local);bbn(key+'Faces',i=source_faces)
    partitions.append(dict(part=group+1,triangles=len(source_faces),min=org[retained].min(0).tolist(),max=org[retained].max(0).tolist()))
   report.append(dict(lod=lod,collisionPartitions=partitions))
  
  report.append(dict(part=part,lod=lod,source=p.name,sourceTriangles=len(faces),outputTriangles=len(corners),sourceVertices=len(v),outputVertices=len(ids),roles=[dict(id=k,name=r[0],scale=r[1],offset=r[2],triangles=int((assignments==k).sum()))for k,r in recipes.items()],min=org.min(0).tolist(),max=org.max(0).tolist()))
bbn('Terrain',f=[1600,1,0])
bbn('Parameters',f=[17.900390625,59.64990234375,19.2001953125,28.6201171875,11.04638671875,-41.0170373916626,13.43359375,.399,.476583332,.532,1,0,0,0,0,0,0,0,0,0,0,67.5999984741211,-5.040008544921875])
a.report.parent.mkdir(parents=True,exist_ok=True)
a.report.write_text(json.dumps(dict(archiveSha256=hashlib.sha256(a.archive.read_bytes()).hexdigest(),sources=source_records,parts=report),indent=2,default=float))
temporary.cleanup()
print('Recorded',len(report),'source representations in',dest)

