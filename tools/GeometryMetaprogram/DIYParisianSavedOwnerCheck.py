"""Read actual saved Parisian geometry against the previous immutable recipe."""
import argparse, hashlib, json, struct
from pathlib import Path
import numpy as np
from UvDensityAudit import NativeGeometry
p=argparse.ArgumentParser()
p.add_argument('owner',type=Path);p.add_argument('game',type=Path)
p.add_argument('numbers',type=Path);p.add_argument('report',type=Path)
a=p.parse_args()
reader=NativeGeometry(a.game/'Plugins/x86_64/PipelinePlugin.dll')
def data(lod,part,kind):
    raw=(a.numbers/f'Types_DIYParisian_{lod}_{part}_{kind}.bin').read_bytes()
    c=struct.unpack('<6i',raw[:24])
    return np.frombuffer(raw,'<f4',c[4],24+4*c[0])
rows=[]
for lod in range(3):
    for part in range(3):
        path=a.owner/f'Geometry/Parisian-{part}-LOD{lod}.Geometry'
        mesh=reader.read(path)[0];actual=mesh['positions']
        original=data(lod,part,'Origins').reshape(-1,3)
        coefficients=data(lod,part,'Displacement')
        widthShift=float(np.median((actual[:,0]-original[:,0])/coefficients))
        expected=original.copy();expected[:,0]+=coefficients*widthShift
        error=np.max(np.abs(actual-expected),axis=0)
        assert max(error)<.00001,(lod,part,error)
        rows.append(dict(lod=lod,part=part,vertices=len(actual),triangles=len(mesh['faces']),
                         derivedRoadWidth=20.03125+2*widthShift,maxAxisError=error.tolist(),
                         bounds=[actual.min(0).tolist(),actual.max(0).tolist()],
                         sha256=hashlib.sha256(path.read_bytes()).hexdigest()))
paths=[a.owner/'Prefabs'/name for name in ('Bridge.Prefab','ParisianNode.Prefab','ParisianSection.Prefab','ParisianEnd-0.Prefab','ParisianEnd-1.Prefab')]
result=dict(scope='Read-only saved owner geometry and prefab identity. Does not observe placed Node/Edge entities or actual world transforms.',owner=a.owner.name,rows=rows,
            prefabs=[dict(file=str(f.relative_to(a.owner)),sha256=hashlib.sha256(f.read_bytes()).hexdigest()) for f in paths])
a.report.parent.mkdir(parents=True,exist_ok=True);a.report.write_text(json.dumps(result,indent=2))
print('PASS saved owner all nine meshes match prior recipe; road width',rows[0]['derivedRoadWidth'])
