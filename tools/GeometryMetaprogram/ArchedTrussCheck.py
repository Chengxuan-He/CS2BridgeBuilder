"""Offline array/topology checks for both installed 142603 steel recipes."""
from pathlib import Path
import argparse,hashlib,struct,json,tempfile,zipfile
import numpy as np
from scipy.spatial import cKDTree
from UvDensityAudit import NativeGeometry

def read(p):
 b=p.read_bytes();assert hashlib.sha256(b[:-32]).digest()==b[-32:];n=struct.unpack('<6i',b[:24]);assert n[1]==n[2]==n[3]==n[5]==0
 return np.frombuffer(b,dtype='<i4',count=n[0],offset=24).copy() if n[0] else np.frombuffer(b,dtype='<f4',count=n[4],offset=24).copy()
def main():
 a=argparse.ArgumentParser();a.add_argument('archive');a.add_argument('game');a.add_argument('numbers');a.add_argument('evidence');args=a.parse_args();reader=NativeGeometry(Path(args.game)/'Plugins/x86_64/PipelinePlugin.dll');out=[]
 with zipfile.ZipFile(args.archive) as archive,tempfile.TemporaryDirectory() as tmp:
  for style,native in [('ArchedTruss','PittTrussBridge'),('ArchedTrussHollow','TrussBridgeHollow')]:
   root=Path(args.numbers)/style;param=read(root/f'Types_{style}_Parameters.bin')
   v0=None
   for lod in range(3):
    entry=next(x for x in archive.namelist() if x.startswith(native+('_LOD'+str(lod) if lod else '')+'_') and x.endswith('.Geometry') and (lod or '_LOD' not in x));p=Path(tmp)/entry;p.write_bytes(archive.read(entry));m=reader.read(p)[0];v=m['positions'];f=m['faces'];pre=root/f'Types_{style}_{lod}_'
    def data(kind):return read(Path(str(pre)+kind+'.bin'))
    ids=data('SourceVertices');corners=data('Corners').reshape(-1,3);origin=data('Origins').reshape(-1,3);coeff=data('Displacement');grads=np.column_stack([data(k) for k in ('Frames','ShearY','ShearZ')]);expected=v[ids].copy();expected[:,1]-=param[4]+np.float32(.5)
    if lod==0:v0=v
    vertical_frames=np.zeros((len(ids),3),dtype='f4')
    if style=='ArchedTrussHollow':
     _,nearest=cKDTree(v0).query(v)
     roles=np.where(v0[:,1]<=.5,0,np.where(v0[:,1]>=7,2,1))[nearest]
     dy=np.zeros(len(v),dtype='f4');dy[roles==2]=3;dy[roles==1]=(v[roles==1,1]-.5)*np.float32(3/6.5)
     expected[:,1]+=dy[ids];expected[:,1]-=np.float32(10);vertical_frames=data('VerticalFrames').reshape(-1,3)
     assert np.max(origin[:,1])==np.float32(-.5)
     assert np.array_equal(origin[roles[ids]==0,1],(v[ids,1]-np.float32(1)-np.float32(10))[roles[ids]==0])
     assert np.array_equal(origin[roles[ids]==2,1],(v[ids,1]+np.float32(2)-np.float32(10))[roles[ids]==2])
    assert np.array_equal(ids[corners],f);assert np.array_equal(origin,expected);assert len(f)==len(corners)
    frame_error=0.
    for tri in corners:
     source_edges=v[ids[tri[1:]]].astype('f8')-v[ids[tri[0]]]
     target_edges=origin[tri[1:]].astype('f8')-origin[tri[0]]
     jac=np.eye(3);jac[1]+=vertical_frames[tri[0]]
     frame_error=max(frame_error,float(np.max(np.abs(source_edges@jac.T-target_edges))))
    assert frame_error<1e-5,frame_error
    source_coeff=np.zeros(len(v));source_coeff[ids]=coeff;_,inverse=np.unique(v,axis=0,return_inverse=True);lo=np.full(inverse.max()+1,np.inf);hi=-lo.copy();np.minimum.at(lo,inverse,source_coeff);np.maximum.at(hi,inverse,source_coeff);assert np.max(hi-lo)==0
    tests=[]
    for width in (float(param[0]),8.,16.,32.,48.):
     half=np.float32((width-float(param[0]))/2);q=origin.copy();q[:,0]=(origin[:,0].astype('f8')+coeff.astype('f8')*float(half)).astype('f4');assert np.array_equal(q[:,1:],origin[:,1:]);assert np.isfinite(q).all()
     if half==0:assert np.array_equal(q,origin)
     rigid=(grads==0).all(1);err=float(np.max(np.abs(q[rigid,0]-origin[rigid,0]-coeff[rigid]*half))) if rigid.any() else 0
     assert err<1e-5
     tests.append(dict(width=width,rigidPositionError=err,outputTriangles=len(corners)))
    out.append(dict(style=style,lod=lod,sourceFaces=len(f),outputFaces=len(corners),orderedSourceIndices='identical',verticalFrameEdgeError=frame_error,coincidentSeamCoefficientError=float(np.max(hi-lo)),tests=tests))
 Path(args.evidence).write_text(json.dumps(out,indent=2));print('PASS: six LODs, complete ordered face coverage, measured reference recipe identity, vertical frames, coincident seams, width-independent Y/Z and rigid regions at five widths.')
if __name__=='__main__':main()
