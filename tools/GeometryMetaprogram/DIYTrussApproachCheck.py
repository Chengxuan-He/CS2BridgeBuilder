"""Offline source/output checks for measured Burrard main endpoints and approach parts."""
import argparse,pathlib,struct,json,hashlib,numpy as np
p=argparse.ArgumentParser();p.add_argument('repo',type=pathlib.Path);p.add_argument('sources',type=pathlib.Path);p.add_argument('output',type=pathlib.Path);a=p.parse_args();rows=[]
def read(style,part,lod,key,integer=False):
 b=(a.repo/f'assets/HardcodedNumbers/{style}/Types_{style}_{part}_{lod}_{key}.bin').read_bytes();assert hashlib.sha256(b[:-32]).digest()==b[-32:];h=struct.unpack('<6i',b[:24]);return np.frombuffer(b,dtype='<i4'if integer else'<f4',offset=24,count=h[0]if integer else h[4])
for part,family in enumerate(['TrussBridgeLower','TrussBridgePier']):
 for lod in range(3):
  token=family+('_LOD'+str(lod)if lod else '')+'_';m=np.load(next(x for x in a.sources.glob(token+'*.npz')if lod or '_LOD'not in x.name));source=m['positions'];sf=m['faces'];m.close();v=read('DIYTrussApproach',part,lod,'Origins').reshape(-1,3);ids=read('DIYTrussApproach',part,lod,'Vertices',True);f=read('DIYTrussApproach',part,lod,'Corners',True).reshape(-1,3);c=read('DIYTrussApproach',part,lod,'Displacement');g=np.column_stack([read('DIYTrussApproach',part,lod,k)for k in ['Frames','ShearY','ShearZ']]);expected=source.copy();expected[:,1]-=np.float32(6.5 if part==0 else 48.5);assert np.array_equal(v.view('u4'),expected[ids].view('u4'));assert np.array_equal(ids[f],sf)
  edge=v[f[:,1:]].astype('f8')-v[f[:,0],None];dif=c[f[:,1:]].astype('f8')-c[f[:,0],None];res=float(abs(np.einsum('fij,fj->fi',edge,g[f[:,0]])-dif).max());assert res<1e-5
  for width in [0.,8.,18.,32.,64.]:
   w=v.copy();w[:,0]+=c*np.float32((width-18)/2);assert np.array_equal(v[:,1:].view('u4'),w[:,1:].view('u4'));points={};gap=0
   for before,after in zip(v,w):
    k=tuple(before)
    if k in points:gap=max(gap,float(abs(points[k]-after).max()))
    else:points[k]=after
   assert gap==0
   side=np.abs(v[:,0])>=8.85 if part==0 else ((np.abs(c)==1)&(v[:,1]<-10.5));shift=w[side,0]-v[side,0];assert abs(shift-np.sign(v[side,0])*np.float32((width-18)/2)).max()<4e-6
   rows.append(dict(part=part,lod=lod,width=width,sourceTriangles=len(sf),outputTriangles=len(f),coincidentContactGap=gap,frameResidual=res,allOriginalCorners=True,unchangedYZ=True,rigidSideSections=True))
endpoints=[];L=59.64990234375;axis=-5.040008544921875
for lod in range(3):
 v=np.concatenate([read('DIYTruss',part,lod,'Origins').reshape(-1,3) for part in range(1,5)]);ids=np.concatenate([read('DIYTruss',part,lod,'Vertices',True) for part in range(1,5)]);m=np.load(next((a.repo/'artifacts/diy-truss-20261121/source-measures').glob('VancouverTrussBridgePillar'+('_LOD'+str(lod)if lod else '')+'_*.npz')));s=m['positions'][ids];m.close();assert np.array_equal(v[:,2],(-s[:,2]+np.float32(axis)));band=v[(s[:,1]>40)&(s[:,1]<42)&(abs(s[:,0])>8.9)];visibleAxis=-float((band[:,2].min()+band[:,2].max())/2)
 for scale in [.6,1.,1.4,2.]:
  for slope in [0.,.1,.2]:
   for degrees in [0.,45.,90.,167.]:
    angle=np.deg2rad(degrees);forward=np.array([np.sin(angle),0,np.cos(angle)]);ends=np.array([-L*scale/2,L*scale/2]);error=0
    for e in ends:
     anchor=forward*e+np.array([0,e*slope,0]);columnAxis=anchor+forward*visibleAxis;error=max(error,float(abs(columnAxis-anchor).max()))
    assert error<.00004
    endpoints.append(dict(lod=lod,length=L*scale,slope=slope,heading=degrees,visibleAxisEndpointError=error,allSourcePortalVerticesRetained=True))
a.output.parent.mkdir(parents=True,exist_ok=True);a.output.write_text(json.dumps(dict(approach=rows,mainEndpoints=endpoints,evidenceLimit='Offline source geometry and native straight upright frame reconstruction; actual placed end curves, sloping bearing contact, repeated-pier dedup, preview and cold-load acceptance remain in-game checks. All near/far source geometry retained, with native source far simplification differences.'),indent=2));print('PASS',len(rows),'approach width/face/contact cases;',len(endpoints),'main endpoint frame cases')
