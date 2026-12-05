"""Fold the requested datum into existing immutable origins without refitting frames.

Use the pre-change recipe as input; output must be a separate authoring directory.
DIYParisian.py independently reconstructs the updated datum from native source.
"""
import argparse
import hashlib
import struct
from pathlib import Path
import numpy as np

p = argparse.ArgumentParser()
p.add_argument('input', type=Path)
p.add_argument('output', type=Path)
a = p.parse_args()
assert a.input.resolve() != a.output.resolve()
a.output.mkdir(parents=True, exist_ok=True)
for path in a.input.glob('*.bin'):
    raw = path.read_bytes()
    assert hashlib.sha256(raw[:-32]).digest() == raw[-32:]
    if path.name.endswith('_Origins.bin') or path.name == 'Types_DIYParisian_Parameters.bin':
        counts = list(struct.unpack('<6i', raw[:24]))
        assert counts[:4] == [0, 0, 0, 0] and counts[5] == 0
        f = np.frombuffer(raw, '<f4', counts[4], 24).copy()
        if path.name.endswith('_Origins.bin'):
            f.reshape(-1, 3)[:, 1] += np.float32(.5)
        else:
            assert len(f) in (8, 9)
            f[7] += np.float32(.5)
            if len(f) == 8:
                f = np.append(f, np.float32(.5)); counts[4] = len(f)
            else:
                f[8] += np.float32(.5)
        body = struct.pack('<6i', *counts) + f.tobytes()
        raw = body + hashlib.sha256(body).digest()
    (a.output/path.name).write_bytes(raw)
