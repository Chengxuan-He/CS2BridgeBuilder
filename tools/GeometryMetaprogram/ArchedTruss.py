"""Measured non-network truss recipes, installed 142603 version 3; no runtime identification."""
from pathlib import Path
import argparse, hashlib, json, struct, tempfile, zipfile
import numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
from scipy.spatial import cKDTree
from UvDensityAudit import NativeGeometry

SOURCES={
'ArchedTruss':('PittTrussBridge',21.0556640625,15.4364013671875),
# Native side centre 9.25 is aligned with Pitt's centre 8.576904296875
# at Pitt's road reference 15.4364013671875. Source opening remains 18 m.
# The existing side/connector coefficients provide the complete rigid/span map.
'ArchedTrussHollow':('TrussBridgeHollow',0.5,16.7825927734375),
}

def write(path, floats=(), ints=()):
 f=np.asarray(floats,dtype='<f4').ravel();i=np.asarray(ints,dtype='<i4').ravel()
 body=struct.pack('<6i',len(i),0,0,0,len(f),0)+i.tobytes()+f.tobytes();path.write_bytes(body+hashlib.sha256(body).digest())

def welded(v,f):
 _,inv=np.unique(np.round(v,4),axis=0,return_inverse=True);a=inv[f];rows=a.ravel();cols=a[:,[1,2,0]].ravel()
 _,labels=connected_components(coo_matrix((np.ones(len(rows)),(rows,cols)),shape=(inv.max()+1,inv.max()+1)),directed=False)
 return labels[inv]

def near_faces(points,v,f):
 # Offline transfer against actual triangle surfaces, not independently classifying far topology.
 q=v[f].astype('f8');tree=cKDTree(q.mean(1));_,candidates=tree.query(points,k=min(64,len(f)))
 result=[];errors=[]
 for p,ids in zip(points,candidates):
  t=q[ids];a=t[:,0];u=t[:,1]-a;w=t[:,2]-a;r=p-a
  uu=(u*u).sum(1);uw=(u*w).sum(1);ww=(w*w).sum(1);ru=(r*u).sum(1);rw=(r*w).sum(1);det=uu*ww-uw*uw
  b=np.divide(ru*ww-rw*uw,det,out=np.zeros_like(det),where=det!=0);c=np.divide(rw*uu-ru*uw,det,out=np.zeros_like(det),where=det!=0)
  projection=a+b[:,None]*u+c[:,None]*w;dist=((projection-p)**2).sum(1);dist[(b<0)|(c<0)|(b+c>1)|(det==0)]=np.inf
  for j,k in ((0,1),(1,2),(2,0)):
   d=t[:,k]-t[:,j];den=(d*d).sum(1);s=np.divide(((p-t[:,j])*d).sum(1),den,out=np.zeros_like(den),where=den!=0).clip(0,1)
   dist=np.minimum(dist,((t[:,j]+s[:,None]*d-p)**2).sum(1))
  best=dist.argmin();result.append(ids[best]);errors.append(dist[best]**.5)
 return np.asarray(result),np.asarray(errors)

def main():
 parser=argparse.ArgumentParser();parser.add_argument('archive');parser.add_argument('game');parser.add_argument('output');args=parser.parse_args()
 out=Path(args.output);out.mkdir(parents=True,exist_ok=True);records=[]
 reader=NativeGeometry(Path(args.game)/'Plugins/x86_64/PipelinePlugin.dll')
 with zipfile.ZipFile(args.archive) as z,tempfile.TemporaryDirectory(dir=out) as tmp:
  for style,(native,datum,width) in SOURCES.items():
   dst=out/style;dst.mkdir(exist_ok=True);meshes=[];entries=[]
   for lod in range(3):
    prefix=native+('_LOD'+str(lod) if lod else '')+'_';entry=next(n for n in z.namelist() if n.startswith(prefix) and n.endswith('.Geometry') and (lod or '_LOD' not in n))
    p=Path(tmp)/entry;p.write_bytes(z.read(entry));meshes.append(reader.read(p)[0]);entries.append(entry)
   v0=meshes[0]['positions'];f0=meshes[0]['faces'];labels=welded(v0,f0);parts=[];mapping={};face_parts=np.zeros(len(f0),dtype='i4')
   for lab in np.unique(labels):
    ids=np.flatnonzero(labels==lab);q=v0[ids];lo=q.min(0);hi=q.max(0);cross=bool(lo[0]<=0<=hi[0]);part=len(parts);mapping[lab]=part
    parts.append(dict(min=lo.tolist(),max=hi.tolist(),crossing=cross,sourceVertices=ids.tolist()))
   face_parts=np.array([mapping[x] for x in labels[f0[:,0]]])
   connector_spans={}
   if style=='ArchedTruss':
    # These 40 central gussets belong to the measured crossing diagonal assemblies.
    # Their own narrow plate width is not the assembly's transverse scale span.
    braces=[i for i,p in enumerate(parts) if p['crossing'] and 16<np.ptp([p['min'][0],p['max'][0]])<17 and p['max'][2]-p['min'][2]>5]
    plates=[i for i,p in enumerate(parts) if p['crossing'] and 2<np.ptp([p['min'][0],p['max'][0]])<3]
    centers=np.array([(np.array(parts[i]['min'])+parts[i]['max'])[1:]/2 for i in braces])
    for i in plates:
     center=(np.array(parts[i]['min'])+parts[i]['max'])[1:]/2
     parent=braces[np.argmin(np.linalg.norm(centers-center,axis=1))]
     connector_spans[i]=parent
   width_tests=[];lod_records=[]
   for lod,m in enumerate(meshes):
    v=m['positions'];f=m['faces'];origin=v.copy();origin[:,1]-=np.float32(datum+0.5)
    vertical=np.zeros(len(v),dtype='<f4')
    if style=='ArchedTrussHollow':
     # User-requested two traffic decks, 10 m reference-plane separation.
     # Measured source chords occupy Y[0,.5] and Y[7,7.5]. Preserve
     # both chord thicknesses; extend their connecting web by the extra 3 m.
     # Coarse representations inherit the full-detail chord/web membership.
     _,nearest_vertical=cKDTree(v0).query(v)
     source_role=np.where(v0[:,1]<=.5,0,np.where(v0[:,1]>=7,2,1))
     role=source_role[nearest_vertical] if lod else source_role
     vertical[role==2]=3
     web=role==1;vertical[web]=(v[web,1]-.5)*np.float32(3/6.5)
     origin[:,1]+=vertical
    coeff=np.empty(len(v),dtype='<f4');scale=np.zeros(len(v),dtype='<f4')
    if style=='ArchedTruss':
     near,errors=near_faces(v,v0,f0) if lod else (np.arange(len(f0)),np.zeros(len(v)))
     ownership=face_parts[near] if lod else np.array([mapping[x] for x in labels])
     for part,rec in enumerate(parts):
      ids=np.flatnonzero(ownership==part);lo=np.array(rec['min']);hi=np.array(rec['max'])
      if rec['crossing']:
       # The two end portals contain transverse lintels plus side posts. Preserve
       # their side post sections; the lintel reaches the measured +/-8.00439453125 joint.
       portal=(hi[1]-lo[1]>15 and hi[2]-lo[2]<1 and hi[0]-lo[0]>19)
       reach=8.00439453125 if portal else max(abs(lo[0]),abs(hi[0]))
       if part in connector_spans:
        assembly=parts[connector_spans[part]]
        reach=max(abs(assembly['min'][0]),abs(assembly['max'][0]))
       coeff[ids]=v[ids,0]/reach;scale[ids]=1/reach
       if portal:
        outside=ids[np.abs(v[ids,0])>=reach];coeff[outside]=np.sign(v[outside,0]);scale[outside]=0
      else:coeff[ids]=1 if lo[0]>0 else -1
    else:
     # Source lower chord is the deck-adjacent base; the two side walls begin at
     # x=+/-9. Roof transverse ties terminate at +/-8.4208984375. All are welded
     # into one mesh, so preserve these explicitly inspected construction domains.
     reach=np.float32(8.4208984375)
     original_roles=np.where(v0[:,1]<=0.5,0,np.where(np.abs(v0[:,0])>reach,1,2))
     _,nearest=cKDTree(v0).query(v)
     ownership=original_roles[nearest] if lod else original_roles
     coeff[:]=np.sign(v[:,0]);roof=ownership==2
     coeff[roof]=v[roof,0]/reach;scale[roof]=1/reach
     _,errors=near_faces(v,v0,f0) if lod else (None,np.zeros(len(v)))
    # Per-face differential transports the original normals/tangents under the
    # recorded displacement, preserving shared positional values at attribute seams.
    ids=[];grads=[];vertical_grads=[];corners=np.empty_like(f,dtype='<i4');lookup={};residual=0
    for fi,tri in enumerate(f):
     a=origin[tri[1:]].astype('f8')-origin[tri[0]];b=coeff[tri[1:]].astype('f8')-coeff[tri[0]];g=np.linalg.lstsq(a,b,rcond=None)[0].astype('<f4')
     residual=max(residual,float(np.max(np.abs(a@g-b))))
     original_edges=v[tri[1:]].astype('f8')-v[tri[0]]
     vg=np.linalg.lstsq(original_edges,vertical[tri[1:]].astype('f8')-vertical[tri[0]],rcond=None)[0].astype('<f4')
     for ci,vi in enumerate(tri):
      key=(int(vi),g.tobytes(),vg.tobytes())
      if key not in lookup:lookup[key]=len(ids);ids.append(int(vi));grads.append(g);vertical_grads.append(vg)
      corners[fi,ci]=lookup[key]
    ids=np.array(ids,dtype='<i4');grads=np.array(grads,dtype='<f4');prefix='Types_'+style+'_'+str(lod)+'_'
    # Upper road owns the native bridge. Rebase only after differential and
    # topology preparation: translation must not change any Jacobian or membership.
    if style=='ArchedTrussHollow':origin[:,1]-=np.float32(10)
    for key,data in [('Origins',origin[ids]),('Displacement',coeff[ids]),('Frames',grads[:,0]),('ShearY',grads[:,1]),('ShearZ',grads[:,2])]:write(dst/(prefix+key+'.bin'),data)
    for key,data in [('SourceVertices',ids),('Corners',corners)]:write(dst/(prefix+key+'.bin'),ints=data)
    if style=='ArchedTrussHollow':write(dst/(prefix+'VerticalFrames.bin'),vertical_grads)
    for requested in (width,8.,16.,32.,48.):
     delta=(requested-width)/2;q=origin.copy();q[:,0]=(origin[:,0].astype('f8')+coeff.astype('f8')*delta).astype('f4');assert np.array_equal(q[:,1:],origin[:,1:])
     if requested==width:assert np.array_equal(q,origin)
     width_tests.append(dict(lod=lod,width=requested,bounds=[q.min(0).tolist(),q.max(0).tolist()]))
    lod_records.append(dict(lod=lod,entry=entries[lod],cid=z.read(entries[lod]+'.cid').decode().strip(),sha256=hashlib.sha256(z.read(entries[lod])).hexdigest(),vertices=len(v),triangles=len(f),outputVertices=len(ids),outputTriangles=len(f),bounds=[v.min(0).tolist(),v.max(0).tolist()],nearestSurfaceMax=float(errors.max()),frameResidual=residual))
   # Preserve each source's own authored palette, including alpha semantics.
   palette=[.88,.7721999,.572,0,0,0,0,0,0,0,0,0] if style=='ArchedTruss' else [1,1,1,0,0,0,0,0,0,0,0,0]
   parameters=[width,float(np.ptp(v0[:,0])),float(np.ptp(v0[:,2])),max(r['bounds'][1][1] for r in width_tests),datum]+palette
   if style=='ArchedTrussHollow':parameters.append(-10.)
   parameters.append(min(r['bounds'][0][1] for r in width_tests))
   write(dst/('Types_'+style+'_Parameters.bin'),parameters)
   record=dict(style=style,native=native,referenceWidth=width,datum=datum,connectorAssemblies=connector_spans,primaryDeck='upper' if style=='ArchedTrussHollow' else 'single',auxiliaryHeight=-10. if style=='ArchedTrussHollow' else None,constructionRebase=-10. if style=='ArchedTrussHollow' else 0.,parts=parts,lods=lod_records,widthTests=width_tests)
   (out/(style+'-measurements.json')).write_text(json.dumps(record,indent=2));records.append(dict(style=style,lods=lod_records))
 print(json.dumps(records,indent=2))
if __name__=='__main__':main()
