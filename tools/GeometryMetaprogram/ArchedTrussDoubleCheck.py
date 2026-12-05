"""Verify the repeated lower truss's source channel provenance and affine frames."""
import argparse,json,tempfile,zipfile
from pathlib import Path
import numpy as np
from ArchedTrussCheck import read
from UvDensityAudit import NativeGeometry

p=argparse.ArgumentParser(description=__doc__)
p.add_argument('archive',type=Path);p.add_argument('game_data',type=Path)
p.add_argument('numbers',type=Path);p.add_argument('evidence',type=Path)
a=p.parse_args();reader=NativeGeometry(a.game_data/'Plugins/x86_64/PipelinePlugin.dll');report=[]
with zipfile.ZipFile(a.archive) as archive,tempfile.TemporaryDirectory() as tmp:
 for lod in range(3):
  prefix='TrussBridgeHollow'+('_LOD'+str(lod) if lod else '')+'_'
  name=next(n for n in archive.namelist() if n.startswith(prefix) and n.endswith('.Geometry') and (lod or '_LOD' not in n))
  path=Path(tmp)/Path(name).name;path.write_bytes(archive.read(name));mesh=reader.read(path)[0]
  def d(k):return read(a.numbers/f'Types_ArchedTrussDouble_Straight_{lod}_{k}.bin')
  v=d('Origins').reshape(-1,3);f=d('Corners').reshape(-1,3);w=d('Weights').reshape(-1,3)
  source=d('SourceTriangles').reshape(-1,3);q=(mesh['positions'][source]*w[:,:,None]).sum(1)
  frame=d('Transform').reshape(-1,3,3);edges=q[f[:,1:]]-q[f[:,:1]];actual=v[f[:,1:]]-v[f[:,:1]]
  residual=float(abs(actual-np.einsum('nij,nkj->nki',frame[f[:,0]],edges)).max())
  assert residual<2e-5;assert abs(w.sum(1)-1).max()<2e-7;assert w.min()>-2e-7
  provenance=d('SourceFaces');assert np.array_equal(source[f[:,0]],mesh['faces'][provenance])
  gradients=np.stack([d(k) for k in ('Frames','ShearY','ShearZ')],axis=1);coef=d('Displacement')
  derivative=float(abs(np.einsum('nki,ni->nk',actual,gradients[f[:,0]])-(coef[f[:,1:]]-coef[f[:,:1]])).max())
  assert derivative<2e-5
  widths=[]
  for width in (8.,15.4364013671875,18.,32.,48.):
   out=v.copy();out[:,0]=(out[:,0].astype('f8')+coef.astype('f8')*((width-18)/2)).astype('f4')
   assert np.array_equal(out[:,1:],v[:,1:]);assert np.isfinite(out).all()
   widths.append(dict(width=width,unchangedVerticalAndLongitudinal=True,bounds=[out.min(0).tolist(),out.max(0).tolist()]))
  report.append(dict(lod=lod,triangles=len(f),frameResidual=residual,widthDerivativeResidual=derivative,sourceTriangleProvenance='exact',tests=widths))
a.evidence.parent.mkdir(parents=True,exist_ok=True);a.evidence.write_text(json.dumps(report,indent=2));print('PASS: three LODs, original triangle provenance, barycentrics, affine frames and five widths.')
