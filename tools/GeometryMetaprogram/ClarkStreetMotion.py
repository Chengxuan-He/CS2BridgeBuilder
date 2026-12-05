"""Measure physical road-motion seams from Clark Street's highest-detail native deck."""
import argparse
import hashlib
import json
from pathlib import Path
import numpy as np
from ClarkStreet import Numbers
from ClarkStreetDeckIdentification import CHARTS


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('main_geometry', type=Path)
    p.add_argument('output', type=Path)
    a = p.parse_args()
    a.output.mkdir(parents=True, exist_ok=True)
    d = np.load(a.main_geometry)
    vertices, faces = d['positions'], d['faces']
    uv, skin = d['uv0'].astype(float)[faces], d['bone_indices'].ravel()[faces]
    triangles = vertices[faces]

    def chart(name):
        l,r,b,t = CHARTS[name]
        return ((uv[:,:,0]>=l)&(uv[:,:,0]<=r)&(uv[:,:,1]>=b)&(uv[:,:,1]<=t)).all(1)

    n = Numbers()
    measured = {}
    for name, chart_name in [('Carriageway','moving-grating'),('Sidewalk','moving-sidewalk')]:
        mask = chart(chart_name)
        negative = triangles[mask & (skin==1).all(1),:,2]
        positive = triangles[mask & (skin==2).all(1),:,2]
        assert negative.max() < 0 < positive.min()
        if name == 'Carriageway':
            fixed = triangles[chart('fixed-asphalt'),:,2]
            fixed_negative = float(fixed[fixed<0].max())
            fixed_positive = float(fixed[fixed>0].min())
        else:
            # The source fixed paving starts at the exact leaf hinge plane;
            # unlike the asphalt, it has no authored longitudinal hinge gap.
            fixed_negative, fixed_positive = float(negative.min()),float(positive.max())
        seams = [fixed_negative,float(negative.min()),float(negative.max()),
                 float(positive.min()),float(positive.max()),fixed_positive]
        measured[name] = seams
    lines = ['// Generated physical seams from installed Clark Street main-LOD geometry.',
             '// The native far simplification does not redefine the traffic skeleton.',
             'using UnityEngine;', 'using Partition = BridgeBuilder.Bridges.MovableRoadGeometry.Partition;',
             'namespace BridgeBuilder.Bridges;', 'internal static class ClarkStreetRoadPartitions', '{',
             '    private static HardcodedNumbers N => HardcodedNumbers.Load("Types_ClarkStreet_Motion");']
    for name,seams in measured.items():
        values = ', '.join(n.f(v) for v in seams)
        lines.append(f'    internal static Partition {name} => GenerationParameters.Get<Partition>("ClarkStreet.{name}", () => Create({values}));')
    lines += ['    private static Partition Create(float fixedNegative, float negativeStart, float negativeEnd,',
              '        float positiveStart, float positiveEnd, float fixedPositive)', '    {',
              f'        var fixedRoad = new Partition({n.i(0)});',
              '        return Cut(fixedNegative, fixedRoad, Cut(negativeStart, Partition.Gap,',
              f'            Cut(negativeEnd, new Partition({n.i(1)}), Cut(positiveStart, Partition.Gap,',
              f'            Cut(positiveEnd, new Partition({n.i(2)}), Cut(fixedPositive, Partition.Gap, fixedRoad))))));',
              '    }', '    private static Partition Cut(float station, Partition negative, Partition positive)',
              '    {', '        var frame = Matrix4x4.identity;', '        frame.m23 = -station;',
              '        return new Partition(frame, negative, positive);', '    }', '}']
    (a.output/'ClarkStreetRoadPartitions.g.cs').write_text('\n'.join(lines)+'\n')
    n.write(a.output/'Types_ClarkStreet_Motion.bin')
    (a.output/'motion-seams.json').write_text(json.dumps({'source':str(a.main_geometry),
        'sha256':hashlib.sha256(a.main_geometry.read_bytes()).hexdigest(),'seams':measured},indent=2))
    print(measured)


if __name__ == '__main__':
    main()
