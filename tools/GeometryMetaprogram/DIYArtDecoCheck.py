from pathlib import Path
import hashlib,json,struct,argparse
import numpy as np
parser=argparse.ArgumentParser(description='Verify both exact measured Artdeco BBN recipes against production resources.')
parser.add_argument('fourth',type=Path)
parser.add_argument('olympic',type=Path)
parser.add_argument('numbers',type=Path)
parser.add_argument('report',type=Path)
args=parser.parse_args()

def read(path):
 b=path.read_bytes();counts=struct.unpack('<6i',b[:24]);assert hashlib.sha256(b[:-32]).digest()==b[-32:]
 assert all(counts[i]==0 for i in [1,2,3,5])
 return (np.frombuffer(b,dtype='<i4',offset=24,count=counts[0]).copy(),np.frombuffer(b,dtype='<f4',offset=24+counts[0]*4,count=counts[4]).copy())

report=[]
for style in ['FourthStreet','Olympic']:
 directory=args.fourth if style=='FourthStreet' else args.olympic;resources=list(directory.glob('*.bin'))
 for path in resources:
  read(path)
  assert path.read_bytes()==(args.numbers/('DIYArtDeco'+style)/path.name).read_bytes()
 rows=json.loads((directory/'measurements.json').read_text())
 item=dict(style=style,resourceCount=len(resources),resourceBytes=sum(p.stat().st_size for p in resources),lods=[])
 for lod in range(3):
  if style=='FourthStreet':
   parts=[(f'Deck_{lod}_0',0)]+[(f'Pillar_{lod}_{part}',end) for end in [-1,1] for part in range(3)]
  else:parts=[(f'{lod}_0',0)]+[(f'{lod}_{part}',end) for end in [-1,1] for part in range(1,5)]
  shapes=[];counts=[];max_frame_error=0.;degenerate_faces=0
  for suffix,end in parts:
   prefix='Types_DIYArtDeco'+style+'_'+suffix+'_'
   p=read(directory/(prefix+'Origins.bin'))[1].reshape(-1,3)
   c=read(directory/(prefix+'Displacement.bin'))[1]
   gradient=np.stack([read(directory/(prefix+name+'.bin'))[1] for name in ['Frames','ShearY','ShearZ']],axis=1)
   if style=='FourthStreet':
    f=np.arange(len(p)).reshape(-1,3)
   else:f=read(directory/(prefix+'Triangles.bin'))[0].reshape(-1,3)
   residual=np.einsum('nki,ni->nk',p[f[:,1:]]-p[f[:,:1]],gradient[f[:,0]])-(c[f[:,1:]]-c[f[:,:1]])
   area=np.linalg.norm(np.cross(p[f[:,1]]-p[f[:,0]],p[f[:,2]]-p[f[:,0]]),axis=1)
   nondegenerate=area>0
   degenerate_faces+=int((~nondegenerate).sum())
   max_frame_error=max(max_frame_error,float(abs(residual[nondegenerate]).max(initial=0)))
   counts.append(len(f))
   for delta in [-12.,0.,12.]:
    widened=p.copy();widened[:,0]+=np.float32(delta)*c
    assert np.array_equal(widened[:,1:],p[:,1:])
    if delta==0:assert np.array_equal(widened,p)
    changed_area=np.linalg.norm(np.cross(widened[f[:,1]]-widened[f[:,0]],widened[f[:,2]]-widened[f[:,0]]),axis=1)
    assert np.all(changed_area[~nondegenerate]==0), 'A source degenerate face became visible'
   shapes.append((p,c,f,end))
  assert max_frame_error<1e-5
  item['lods'].append(dict(lod=lod,instantiatedTriangles=sum(counts),parts=counts,maximumNondegenerateFrameResidual=max_frame_error,preservedDegenerateFaces=degenerate_faces))
 report.append(item)
args.report.write_text(json.dumps(report,indent=2))
print(json.dumps(report,indent=2))

