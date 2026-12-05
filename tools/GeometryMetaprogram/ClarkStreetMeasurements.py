"""Emit catalogue dimensions from Clark Street's decoded native structure."""
import argparse
import json
from pathlib import Path
import numpy as np
from ClarkStreet import Numbers

p = argparse.ArgumentParser(description=__doc__)
p.add_argument('decoded', type=Path)
p.add_argument('output', type=Path)
a = p.parse_args()
d = np.load(a.decoded)
positions = d['positions']
above = positions[positions[:, 1] > 0]
lo, hi = float(above[:, 0].min()), float(above[:, 0].max())
# The source network contains four 3 m driving sections and two 3.5 m
# sidewalks. Zero-width side and median sections do not add catalogue width.
n = Numbers()
n.floats = [4 * 3 + 2 * 3.5, hi - lo]
a.output.mkdir(parents=True, exist_ok=True)
n.write(a.output / 'Types_ClarkStreet_Measurements.bin')
(a.output / 'measurements.json').write_text(json.dumps(dict(
    source=str(a.decoded), roadWidth=n.floats[0], aboveDeckBounds=[lo, hi],
    structureWidth=n.floats[1], domain='Source vertices above native deck y=0; tower roofs determine width.'), indent=2))
