"""Compare old/new measured recipes; does not assert native game acceptance."""
import argparse
import hashlib
import json
import struct
from pathlib import Path
import numpy as np

p = argparse.ArgumentParser()
p.add_argument('before', type=Path)
p.add_argument('after', type=Path)
p.add_argument('evidence', type=Path)
a = p.parse_args()

def floats(path):
    raw = path.read_bytes()
    assert hashlib.sha256(raw[:-32]).digest() == raw[-32:]
    counts = struct.unpack('<6i', raw[:24])
    assert counts[:4] == (0, 0, 0, 0) and counts[5] == 0
    return np.frombuffer(raw, '<f4', counts[4], 24)

rows = []
unchanged = []
for old in sorted(a.before.glob('*.bin')):
    new = a.after / old.name
    if old.name.endswith('_Origins.bin'):
        x, y = floats(old).reshape(-1, 3), floats(new).reshape(-1, 3)
        assert np.array_equal(x[:, (0, 2)], y[:, (0, 2)])
        error = np.max(np.abs((y[:, 1].astype(float)-x[:, 1])-.5))
        assert error < 2e-6, (old.name, error)
        rows.append(dict(resource=old.name, vertices=len(x), maxVerticalDeltaError=float(error),
                         oldBounds=[x.min(0).tolist(), x.max(0).tolist()],
                         newBounds=[y.min(0).tolist(), y.max(0).tolist()]))
    elif old.name == 'Types_DIYParisian_Parameters.bin':
        x, y = floats(old), floats(new)
        assert len(x) in (8, 9) and len(y) == 9
        assert np.array_equal(x[:7], y[:7])
        assert abs(float(y[7]-x[7])-.5) < 1e-6
        assert y[8] == (x[8] if len(x) == 9 else 0) + .5
    else:
        assert old.read_bytes() == new.read_bytes(), old.name
        unchanged.append(old.name)
assert len(rows) == 9
parameters = floats(a.after/'Types_DIYParisian_Parameters.bin')
arches = [r for r in rows if r['resource'].endswith('_0_Origins.bin')]
assert abs(float(parameters[7])-min(r['newBounds'][0][1] for r in arches)) < 1e-6
assert float(parameters[8]) == max(r['newBounds'][1][1] for r in arches)
result = dict(scope='Offline native-source reconstruction and immutable recipe difference. No live preview, placement or saved-load acceptance.',
              requestedRoadRelativeDelta=-.5, roadAndNativeConnectionsDelta=0,
              structureDelta=.5, lodCount=3, partCount=3, heightRange=parameters[7:].tolist(), rows=rows,
              unchangedResources=unchanged)
a.evidence.parent.mkdir(parents=True, exist_ok=True)
a.evidence.write_text(json.dumps(result, indent=2))
print('PASS all nine structural meshes: Y +0.5 m, X/Z unchanged;', len(unchanged), 'other resources byte-identical')
