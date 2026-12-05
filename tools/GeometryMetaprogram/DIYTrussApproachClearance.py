"""Compare Burrard approach source, saved faulty geometry and selected-road support planes."""
import argparse
import hashlib
import json
import pathlib
import struct

import numpy as np
from UvDensityAudit import NativeGeometry

p = argparse.ArgumentParser(description=__doc__)
p.add_argument('repo', type=pathlib.Path)
p.add_argument('sources', type=pathlib.Path)
p.add_argument('owner_geometry', type=pathlib.Path)
p.add_argument('road_measurements', type=pathlib.Path)
p.add_argument('game_data', type=pathlib.Path)
p.add_argument('output', type=pathlib.Path)
a = p.parse_args()
reader = NativeGeometry(a.game_data / 'Plugins/x86_64/PipelinePlugin.dll')
road = json.loads(a.road_measurements.read_text())
bottom = next(x for x in road if x['name'] == 'Elevated Bottom Piece 4')
datum = np.float32(bottom['meshes'][0]['min'][1])
surface = min(m['min'][1] for x in road if x['name'] in ['Highway Drive Piece 4', 'Highway Shoulder 2'] for m in x['meshes'])
assert datum == -2 and surface < 0

def data(part, lod, key, integer=False):
    path = a.repo / f'assets/HardcodedNumbers/DIYTrussApproach/Types_DIYTrussApproach_{part}_{lod}_{key}.bin'
    raw = path.read_bytes()
    assert hashlib.sha256(raw[:-32]).digest() == raw[-32:]
    counts = struct.unpack('<6i', raw[:24])
    return np.frombuffer(raw, '<i4' if integer else '<f4', counts[0 if integer else 4], 24)

rows = []
for lod in range(3):
    parts = []
    for part, family in enumerate(['TrussBridgeLower', 'TrussBridgePier']):
        token = family + ('_LOD' + str(lod) if lod else '') + '_'
        with np.load(next(x for x in a.sources.glob(token + '*.npz') if lod or '_LOD' not in x.name)) as source:
            v = data(part, lod, 'Origins').reshape(-1, 3)
            ids = data(part, lod, 'Vertices', True)
            corners = data(part, lod, 'Corners', True).reshape(-1, 3)
            expected = source['positions'][ids].copy()
            expected[:, 1] -= np.float32(6.5 if part == 0 else 48.5)
            assert np.array_equal(v.view('u4'), expected.view('u4'))
            assert np.array_equal(ids[corners], source['faces'])
        parts.append((v, data(part, lod, 'Displacement')))
    saved = reader.read(a.owner_geometry / f'DIYTrussApproach-0-LOD{lod}.Geometry')[0]
    assert saved['positions'][:, 1].max() == 0
    assert len(saved['faces']) == len(data(0, lod, 'Corners', True)) // 3
    assert saved['positions'][:, 1].max() > surface  # Reproduce the reported fault.
    for width in [0., 8., 18., 22.5, 32., 64.]:
        generated = []
        for origins, coefficients in parts:
            points = origins.copy()
            points[:, 0] += coefficients * np.float32((width - 18) / 2)
            points[:, 1] += datum
            assert np.array_equal(points[:, 2].view('u4'), origins[:, 2].view('u4'))
            generated.append(points)
        steel, pier = generated
        assert steel[:, 1].max() == datum + np.float32(1.0)
        assert steel[:, 1].max() < surface
        # Preserve the source's far-LOD bearing simplification, not an invented contact fix.
        source_contact = float(parts[1][0][:, 1].max() - parts[0][0][:, 1].min())
        contact = float(pier[:, 1].max() - steel[:, 1].min())
        assert abs(contact - source_contact) < 0.000002
        rows.append(dict(lod=lod, width=width, steelTop=float(steel[:, 1].max()),
                         roadLowerHeight=float(datum), runningSurfaceClearance=float(surface - steel[:, 1].max()),
                         sourceBearingOverlap=source_contact, generatedBearingOverlap=contact,
                         allSourceFacesRetained=True, commonAssemblyTranslation=True))
report = dict(savedOwner='b2670826f-28e2-4b26-a27c-82bbc8ae23e6',
              selectedRoad='r10f81fc0-7603-440d-ad80-7912c2c6e72a-76561199197854251',
              measuredRoad=road, cases=rows,
              evidenceLimit='Offline native resource decoding and native placement-field reconstruction; new game preview, placement and cold-load acceptance remain pending.')
a.output.parent.mkdir(parents=True, exist_ok=True)
a.output.write_text(json.dumps(report, indent=2))
print('PASS', len(rows), 'all-LOD width/clearance/contact cases; reproduced old overlap at all three LODs')
