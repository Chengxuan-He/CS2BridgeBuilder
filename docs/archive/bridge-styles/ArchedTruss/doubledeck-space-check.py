import sys,pathlib,zipfile,tempfile,json
import numpy as np
sys.path.insert(0,'tools/GeometryMetaprogram')
from UvDensityAudit import NativeGeometry
from ArchedTrussCheck import read
root=pathlib.Path('work/truss-followup-20261121/archedtruss');reader=NativeGeometry(pathlib.Path(r'D:/Program Files (x86)/Steam/steamapps/common/Cities Skylines II/Cities2_Data/Plugins/x86_64/PipelinePlugin.dll'))
rows=[]
with zipfile.ZipFile(r'C:/Users/admin/AppData/LocalLow/Colossal Order/Cities Skylines II/.cache/Mods/pdx_mods/142603_3/PittTrussBridge.cok') as z,tempfile.TemporaryDirectory(dir=root) as tmp:
 for lod in range(3):
  name=next(n for n in z.namelist() if n.startswith('PittTrussBridge'+('_LOD'+str(lod) if lod else '')+'_') and n.endswith('.Geometry') and (lod or '_LOD' not in n));p=pathlib.Path(tmp)/name;p.write_bytes(z.read(name));m=reader.read(p)[0];v=m['positions'];f=m['faces'];pre=root/'generated/ArchedTruss'/('Types_ArchedTruss_'+str(lod)+'_')
  def d(k):return read(pathlib.Path(str(pre)+k+'.bin'))
  q=d('Origins').reshape(-1,3);ids=d('SourceVertices');fout=d('Corners').reshape(-1,3);assert np.array_equal(ids[fout],f)
  vg=d('VerticalFrames').reshape(-1,3);source=v[ids];dy=q[:,1]-source[:,1]+np.float32(21.5556640625)
  _,inv=np.unique(source,axis=0,return_inverse=True);lo=np.full(inv.max()+1,np.inf);hi=-lo.copy();np.minimum.at(lo,inv,q[:,1]);np.maximum.at(hi,inv,q[:,1]);seam=float(np.max(hi-lo))
  err=0
  for tri in fout:
   a=source[tri[1:]].astype('f8')-source[tri[0]];b=q[tri[1:]].astype('f8')-q[tri[0]];j=np.eye(3);j[1]+=vg[tri[0]];err=max(err,float(np.max(abs(a@j.T-b))))
  interior=[]
  for tri in q[fout]:
   if tri[:,0].max()<=-7.7181396484375 or tri[:,0].min()>=7.7181396484375:continue
   poly=list(tri)
   for direction in (-1,1):
    new=[]
    for i,a in enumerate(poly):
     b=poly[(i+1)%len(poly)];da=7.7181396484375-direction*a[0];db=7.7181396484375-direction*b[0]
     if da>=0:new.append(a)
     if (da>=0)!=(db>=0):new.append(a+(b-a)*(da/(da-db)))
    poly=new
    if not poly:break
   if poly:
    new=[]
    for i,a in enumerate(poly):
     b=poly[(i+1)%len(poly)];da=a[1]-10;db=b[1]-10
     if da>=0:new.append(a)
     if (da>=0)!=(db>=0):new.append(a+(b-a)*(da/(da-db)))
    interior.extend(new)
  clearance=float(np.min(np.array(interior)[:,1])-10)
  rows.append(dict(lod=lod,triangles=len(fout),vertices=len(q),coincidentSeamYError=seam,frameResidual=err,upperRoadStructuralClearance=clearance,bounds=[q.min(0).tolist(),q.max(0).tolist()],displacementBounds=[float(dy.min()),float(dy.max())]))
print(json.dumps(rows,indent=2));(root/'geometry-check.json').write_text(json.dumps(rows,indent=2))


