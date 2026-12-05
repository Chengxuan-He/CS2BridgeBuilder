"""Verify original-face portal partitions and native collision bounds offline."""
import argparse, hashlib, json, pathlib, struct
import numpy as np

p = argparse.ArgumentParser(description=__doc__)
p.add_argument('repo', type=pathlib.Path)
p.add_argument('baseline', type=pathlib.Path, help='Pre-partition numerical resources')
p.add_argument('output', type=pathlib.Path)
a = p.parse_args()
current = a.repo / 'assets/HardcodedNumbers/DIYTruss'

def read(root, part, lod, kind, integer=False):
    raw = (root / f'Types_DIYTruss_{part}_{lod}_{kind}.bin').read_bytes()
    assert hashlib.sha256(raw[:-32]).digest() == raw[-32:]
    h = struct.unpack('<6i', raw[:24])
    return np.frombuffer(raw, '<i4' if integer else '<f4', count=h[0] if integer else h[4], offset=24)

def bits(a, b):
    assert np.array_equal(a.view('u4'), b.view('u4'))

levels = []
collision_cases = []
for lod in range(3):
    prefix = 'VancouverTrussBridgePillar' + (f'_LOD{lod}' if lod else '') + '_'
    source = np.load(next((a.repo / 'artifacts/diy-truss-20261121/source-measures').glob(prefix + '*.npz')))
    sv, sf = source['positions'], source['faces']
    old_corners = read(a.baseline, 1, lod, 'Corners', True).reshape(-1, 3)
    old_ids = read(a.baseline, 1, lod, 'Vertices', True)
    old_origins = read(a.baseline, 1, lod, 'Origins').reshape(-1, 3)
    old_coeff = read(a.baseline, 1, lod, 'Displacement')
    used_faces, parts = [], []
    for part in range(1, 5):
        face_ids = read(current, part, lod, 'Faces', True)
        ids = read(current, part, lod, 'Vertices', True)
        corners = read(current, part, lod, 'Corners', True).reshape(-1, 3)
        origins = read(current, part, lod, 'Origins').reshape(-1, 3)
        coeff = read(current, part, lod, 'Displacement')
        expected = sv[ids].copy()
        expected[:, 0] *= -1
        expected[:, 1] -= np.float32(41)
        expected[:, 2] = -expected[:, 2] + np.float32(-5.040008544921875)
        bits(origins, expected)
        assert np.array_equal(ids[corners], sf[face_ids])
        assert np.array_equal(ids[corners], old_ids[old_corners[face_ids]])
        bits(origins[corners], old_origins[old_corners[face_ids]])
        for kind in ['Displacement', 'Frames', 'ShearY', 'ShearZ']:
            bits(read(current, part, lod, kind)[corners], read(a.baseline, 1, lod, kind)[old_corners[face_ids]])
        widths = []
        for width in [0., 8., 17.900390625, 18., 22.5, 32., 64.]:
            delta = np.float32((width - 17.900390625) / 2)
            v = origins.copy(); v[:, 0] += coeff * delta
            old_v = old_origins.copy(); old_v[:, 0] += old_coeff * delta
            bits(v[corners], old_v[old_corners[face_ids]])
            low, high = v.min(0), v.max(0)
            widths.append(dict(width=width, min=low.tolist(), max=high.tolist()))
            if lod == 0 and width > 0:
                # Native noncircular ObjectUtils.GetBounds returns these actual bounds.
                # Strict interiors test intended road space; shared face contact is not volume overlap.
                road_low = np.array([-width / 2, -2., -8.])
                road_high = np.array([width / 2, 4.5, 8.])
                overlap = bool(np.all(np.minimum(high, road_high) > np.maximum(low, road_low)))
                assert not overlap
                # A volume placed inside this actual solid still collides.
                center = (low.astype('f8') + high) / 2
                assert np.all(np.minimum(high, center + .01) > np.maximum(low, center - .01))
                collision_cases.append(dict(part=part, width=width, bounds=[low.tolist(), high.tolist()], roadInteriorOverlap=overlap, solidPositiveControl=True))
        used_faces.extend(face_ids.tolist())
        parts.append(dict(part=part, triangles=len(corners), vertices=len(origins), widths=widths))
    assert sorted(used_faces) == list(range(len(sf)))
    levels.append(dict(lod=lod, sourceTriangles=len(sf), generatedTriangles=sum(x['triangles'] for x in parts), allSourceFacesExactlyOnce=True, coordinateAndFrameBitsPreserved=True, parts=parts))
    for kind in ['Origins', 'Displacement', 'Frames', 'Vertices', 'Corners']:
        assert (current / f'Types_DIYTruss_0_{lod}_{kind}.bin').read_bytes() == (a.baseline / f'Types_DIYTruss_0_{lod}_{kind}.bin').read_bytes()

for name in ['Parameters', 'Terrain']:
    assert (current / f'Types_DIYTruss_{name}.bin').read_bytes() == (a.baseline / f'Types_DIYTruss_{name}.bin').read_bytes()

a.output.parent.mkdir(parents=True, exist_ok=True)
a.output.write_text(json.dumps(dict(levels=levels, collisionCases=collision_cases, unchangedSteelAndPlacement=True,
    evidenceLimit='Offline native-bounds reconstruction and exact mesh-recipe comparison. Uses LOD0 for native collision, all three render LODs remain source-exact. Native collision masks, actual neighboring composed roads, preview/placement and cold load require separate native/game acceptance.'), indent=2))
print('PASS: 3 LOD exact face/coordinate/frame unions; 84 part/width cases; 24 native-bounds road-clearance and solid controls')
