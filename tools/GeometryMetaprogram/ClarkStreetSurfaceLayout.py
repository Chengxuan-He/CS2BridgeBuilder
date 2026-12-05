"""Record source longitudinal stringer membership and authored grating density.

Run against ClarkStreetDecode output from installed mod 155250 revision 2.
The far source deliberately has no independent longitudinal stringer members.
"""
import argparse
import hashlib
import json
from pathlib import Path
import numpy as np
from ClarkStreet import Numbers


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('decoded', type=Path)
    parser.add_argument('output', type=Path)
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    data = Numbers()
    data.ints = [0] * 6
    data.floats = [6.300048828125]
    report = []
    for lod, path in enumerate(sorted(args.decoded.glob('*.skin.npz'), key=lambda p: p.name.casefold())):
        mesh = np.load(path)
        faces, positions = mesh['faces'], mesh['positions']
        parts = np.load(path.with_suffix('').with_suffix('.skin.parts.npy'))
        rows = []
        if lod < 2:
            for part in range(121, 149):
                face_ids = np.flatnonzero(parts == part)
                vertices = np.unique(faces[face_ids])
                points = positions[vertices]
                centre = float((points[:, 0].min() + points[:, 0].max()) / 2)
                side = int(np.sign(centre))
                extent = float(np.abs(points[:, 0]).max())
                # Outer rods provide the unmodified native section/UV/skin for
                # additional stations. The measured same-side station pitch is 1 m.
                template = part in (121, 122, 147, 148)
                rows.append((face_ids, vertices, side, extent, template))
            centres = sorted({float((positions[np.unique(faces[parts == p]), 0].min() + positions[np.unique(faces[parts == p]), 0].max()) / 2) for p in range(121, 149)})
            def centre_x(part):
                x = positions[np.unique(faces[parts == part]), 0]
                return float((x.min() + x.max()) / 2)
            pitch = centre_x(147) - centre_x(145)
            assert abs(pitch - 1) < 0.0001
        else:
            centres, pitch = [], 0
        data.ints[lod * 2:lod * 2 + 2] = [len(rows), len(data.ints)]
        for face_ids, vertices, side, extent, template in rows:
            data.ints.extend([len(face_ids), len(vertices), side, int(template), len(data.floats)])
            data.ints.extend(map(int, face_ids))
            data.ints.extend(map(int, vertices))
            data.floats.extend([extent, pitch])
        report.append(dict(lod=lod, source=path.name, sha256=hashlib.sha256(path.read_bytes()).hexdigest(),
                           stringers=len(rows), centres=centres, pitch=pitch,
                           faces=sum(len(r[0]) for r in rows)))
    data.write(args.output / 'Types_ClarkStreet_Stringers.bin')
    grating = Numbers()
    grating.floats = [1 / 1.2425889476757135, 1 / 1.2427184466019416]
    grating.write(args.output / 'Types_ClarkStreet_Grating.bin')
    (args.output / 'surface-layout.json').write_text(json.dumps(report, indent=2))
    print(json.dumps(report))


if __name__ == '__main__':
    main()
