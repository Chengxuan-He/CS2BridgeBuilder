"""Inspect paired halves at the shared node of the captured native two-edge fixture.

This fixture already shares one node. It does not test player snapping or merging.
"""
import argparse, ast, json, math, re, struct
from pathlib import Path
import numpy as np

p = argparse.ArgumentParser()
p.add_argument('report', type=Path)
a = p.parse_args()
root = Path(__file__).resolve().parents[2]
tree = ast.parse((root/'artifacts/burrard-live-repro-20261121/native/decode_straight_world_basis.py').read_text())
nodes = [n for n in tree.body if isinstance(n, ast.FunctionDef) and n.name in ('vec','sat','sync','evaluate')]
exec(compile(ast.Module(body=nodes,type_ignores=[]), '<captured-native-decoder>', 'exec'))
groups = {}
for line in (root/'artifacts/parisian-endcaps-20261123/parisian/fixed-only.txt').read_text().splitlines():
    if not line.startswith('PARAM '): continue
    head, tail = line.split(' edgeParameters=', 1)
    meta = dict(re.findall(r'(\w+)=([^ ]+)', head))
    if (meta['edge'],meta['endpoint']) not in (('0','end'),('1','start')): continue
    key = tuple(meta[k] for k in ('width','length','slope'))
    groups.setdefault(key,{})[meta['edge']] = json.loads(tail.split(' nodeParameters=',1)[0])

def read(lod,part):
    raw=(root/f'assets/HardcodedNumbers/DIYParisian/Types_DIYParisian_{lod}_{part}_Origins.bin').read_bytes()
    counts=struct.unpack('<6i',raw[:24])
    return np.frombuffer(raw,'<f4',counts[4],24).reshape(-1,3).astype(float)

rows=[]
for (width,length,slope), pair in groups.items():
    anchors=[np.array(evaluate([.5,-2,1],[1,3,0,0],pair['0'])),np.array(evaluate([.5,-2,0],[0,2,0,0],pair['1']))]
    for lod in range(3):
        left=anchors[0]+read(lod,1)*[-1,1,-1]
        right=anchors[1]+read(lod,2)*[-1,1,-1]
        # Original source repeat planes, excluding the positive end's relief overhang.
        left_plane=anchors[0]+np.array([0,0,2.23291015625])
        right_plane=anchors[1]+np.array([0,0,-2.23291015625])
        gap=float(right_plane[2]-left_plane[2])
        assert abs(gap)<.0001, gap
        rows.append(dict(width=float(width),length=float(length),slope=float(slope),lod=lod,
                         repeatPlaneLongitudinalGap=gap,
                         repeatPlaneVerticalDifference=float(right_plane[1]-left_plane[1]),
                         fullMeshLongitudinalGap=float(right[:,2].min()-left[:,2].max())))
result=dict(scope='Captured native three-node/two-edge fixture with a shared middle node, not screenshot topology or native snapping/merging. Upright rigid halves preserve their endpoint heights on slopes.',
            cases=len(rows),maxAbsRepeatPlaneGap=max(abs(r['repeatPlaneLongitudinalGap']) for r in rows),rows=rows)
a.report.parent.mkdir(parents=True,exist_ok=True)
a.report.write_text(json.dumps(result,indent=2))
print('PASS',len(rows),'adjacent paired half-pier cases; longitudinal gap max',result['maxAbsRepeatPlaneGap'])
