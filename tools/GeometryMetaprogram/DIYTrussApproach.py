"""Record the installed Burrard under-deck approach and its separate pier, all LODs."""
import argparse, pathlib, zipfile, tempfile, hashlib, struct, json
import numpy as np
from UvDensityAudit import NativeGeometry
p=argparse.ArgumentParser(description=__doc__);p.add_argument('archive',type=pathlib.Path);p.add_argument('game_data',type=pathlib.Path);p.add_argument('output',type=pathlib.Path);p.add_argument('--report',type=pathlib.Path,required=True);a=p.parse_args();a.output.mkdir(parents=True,exist_ok=True)
def write(name,values,integer=False):
 v=np.asarray(values,dtype='<i4'if integer else'<f4').ravel();h=[0]*6;h[0 if integer else 4]=len(v);b=struct.pack('<6i',*h)+v.tobytes();(a.output/('Types_DIYTrussApproach_'+name+'.bin')).write_bytes(b+hashlib.sha256(b).digest())
records=[];reader=NativeGeometry(a.game_data/'Plugins/x86_64/PipelinePlugin.dll')
with tempfile.TemporaryDirectory(prefix='diy-truss-approach-',dir=a.output.parent)as tmp,zipfile.ZipFile(a.archive)as z:
 for part,family in enumerate(['TrussBridgeLower','TrussBridgePier']):
  for lod in range(3):
   token=family+('_LOD'+str(lod)if lod else '')+'_';entry=next(n for n in z.namelist()if n.startswith(token)and n.endswith('.Geometry')and(lod or '_LOD'not in n));path=pathlib.Path(tmp)/pathlib.Path(entry).name;raw=z.read(entry);path.write_bytes(raw);m=reader.read(path)[0];v=m['positions'];f=m['faces'];org=v.copy();org[:,1]-=np.float32(6.5 if part==0 else 48.5)
   # User-requested road-relative lowering: structure +1.0 m is folded into
   # these offline origins, keeping native road and placement datum unchanged.
   # Full-detail transverse truss assembly spans the two inner side-frame contacts at X=+-9.
   # Coarse representations carry the same side-frame role despite small simplification offsets.
   if part==0:c=np.where(abs(v[:,0])>=8.85,np.sign(v[:,0]),v[:,0]/np.float32(9)).astype('f4')
   else:
    # The two complete tapered columns/haunches translate rigidly. Original central
    # joining-panel corners on the centre axis stay centred; no column scales.
    c=np.where(abs(v[:,0])<1e-6,0,np.sign(v[:,0])).astype('f4')
   ids=[];co=[];gr=[];faces=[];lookup={};worst=0.
   for face in f:
    q=org[face].astype('f8');cv=c[face];edges=q[1:]-q[0];dif=cv[1:].astype('f8')-float(cv[0])
    g=np.linalg.lstsq(edges,dif,rcond=None)[0].astype('f4') if np.ptp(cv) else np.zeros(3,dtype='f4');worst=max(worst,float(abs(edges@g-dif).max()));row=[]
    for vi in face:
     key=(int(vi),g.tobytes())
     if key not in lookup:lookup[key]=len(ids);ids.append(vi);co.append(c[vi]);gr.append(g)
     row.append(lookup[key])
    faces.append(row)
   ids=np.asarray(ids);gr=np.asarray(gr);prefix=f'{part}_{lod}_';write(prefix+'Origins',org[ids]);write(prefix+'Displacement',co);write(prefix+'Frames',gr[:,0]);write(prefix+'ShearY',gr[:,1]);write(prefix+'ShearZ',gr[:,2]);write(prefix+'Vertices',ids,True);write(prefix+'Corners',faces,True)
   records.append(dict(part=part,lod=lod,source=entry,sha256=hashlib.sha256(raw).hexdigest(),sourceVertices=len(v),outputVertices=len(ids),triangles=len(f),bounds=[org.min(0).tolist(),org.max(0).tolist()],frameResidual=worst))
write('Terrain',[1600,1,0])
write('Parameters',[18,22.693359375,57.5,19.2001953125,-6.5,1.0,.3283,.45227,.49,1,0,0,0,0,0,0,0,0])
a.report.parent.mkdir(parents=True,exist_ok=True);a.report.write_text(json.dumps(dict(sourceArchiveSha256=hashlib.sha256(a.archive.read_bytes()).hexdigest(),parts=records,sourceBearingPlane=7.5,pierBearingTop=42,pierOrigin=-48.5,steelOrigin=-6.5,structuralRise=1.0,sourceWidth=18,sourceSteelSpan=57.5,constructionFrame='Steel top at local +1.0 m; section and pier retain the selected elevated road native lower-height offset. This user-requested structural rise lowers the unchanged road by 1.0 m relative to the assembly.'),indent=2));print('Recorded6 approach representations')

