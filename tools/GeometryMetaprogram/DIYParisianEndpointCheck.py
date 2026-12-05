"""Replay measured half-pier placement against captured native edge parameters.

This checks the straight captured native fixture, not live object creation/collision.
"""
import argparse
import ast
import json
import math
from pathlib import Path
import re
import struct
import numpy as np

parser = argparse.ArgumentParser()
parser.add_argument('report', type=Path)
args = parser.parse_args()
root = Path(__file__).resolve().parents[2]
decoder = ast.parse((root / 'artifacts/burrard-live-repro-20261121/native/decode_straight_world_basis.py').read_text())
functions = [n for n in decoder.body if isinstance(n, ast.FunctionDef) and n.name in ('vec', 'sat', 'sync', 'evaluate')]
exec(compile(ast.Module(body=functions, type_ignores=[]), '<native-position-decoder>', 'exec'))

def data(lod, part, kind):
    raw = (root / f'assets/HardcodedNumbers/DIYParisian/Types_DIYParisian_{lod}_{part}_{kind}.bin').read_bytes()
    counts = struct.unpack('<6i', raw[:24])
    return np.frombuffer(raw, '<f4', count=counts[4], offset=24 + 4 * counts[0])

rows = []
for line in (root / 'artifacts/parisian-endcaps-20261123/parisian/fixed-only.txt').read_text().splitlines():
    if not line.startswith('PARAM '):
        continue
    head, tail = line.split(' edgeParameters=', 1)
    params = json.loads(tail.split(' nodeParameters=', 1)[0])
    meta = dict(re.findall(r'(\w+)=([^ ]+)', head))
    start = meta['endpoint'] == 'start'
    part = 2 if start else 1
    width = 24.49853515625 if float(meta['width']) < 25 else 26.96728515625
    station, indices = (0, [0, 2, 0, 0]) if start else (1, [1, 3, 0, 0])
    # The piece's section offset is applied once, at the native course anchor.
    anchor = np.array(evaluate([.5, -2, station], indices, params))
    for lod in range(3):
        p = data(lod, part, 'Origins').reshape(-1, 3).astype(float)
        p[:, 0] += data(lod, part, 'Displacement') * (width - 24.49853515625) / 2
        seam = p[np.abs(p[:, 2]) < 1e-6]
        actual = np.array([evaluate([.5 - q[0] / width, q[1] - 2, station], indices, params) for q in seam])
        rigid = anchor + seam * [-1, 1, -1]
        residual = float(np.linalg.norm(actual - rigid, axis=1).max())
        assert residual < .00011, (meta, lod, residual)
        # At each endpoint the half extends from its seam towards the raw node.
        longitudinal = -p[:, 2]
        assert (longitudinal <= 1e-6).all() if start else (longitudinal >= -1e-6).all()
        rows.append(dict(**meta, lod=lod, sourcePart=part, maxContactResidual=residual))

assert len(rows) == 144
result = dict(scope='Captured native straight edge matrices; all-LOD source half-pier contact and outward extent. Does not execute native secondary object placement, collisions, preview rendering or saved reload.', cases=len(rows), maxContactResidual=max(r['maxContactResidual'] for r in rows), rows=rows)
args.report.parent.mkdir(parents=True, exist_ok=True)
args.report.write_text(json.dumps(result, indent=2))
print('PASS', result['cases'], 'native matrix/all-LOD contacts; max residual', result['maxContactResidual'])
