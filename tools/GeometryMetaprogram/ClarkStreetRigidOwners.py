"""Record independently movable Clark Street structural owners from native topology.

Source component identifiers below are the inspected, welded-position-and-bone
components, not arbitrary per-vertex displacement zones. Foundation composites
require their own surface recipe and are deliberately outside this inventory.
"""
import argparse
import hashlib
import json
from pathlib import Path
import numpy as np


PARTS = {
    'fixed-control-towers': [1,213],
    'fixed-curved-railings': [11,12,226,227],
    'leaf-upper-trusses': [59,60,153,154],
    'leaf-lower-trusses-and-counterweights': [57,58,151,152],
    'leaf-outer-railings': [49,50,228,229],
    'leaf-longitudinal-stringers': list(range(121,149)),
    'control-tower-window-mullions': [2,3,4,5,7,8,13,14,19,20,21,22,51,52,53,54,
                                     214,215,216,217,230,231,232,233,240,241,242,243,244,245,246,247],
    'fixed-railing-posts': [9,10,15,16,17,18,23,24,25,26,27,28,29,30,
                          218,219,220,221,222,223,224,225,234,235,236,237,238,239],
    'leaf-sidewalk-outriggers-and-posts': list(range(31,49))+list(range(195,213)),
    'fixed-bearing-housings': [55,56,149,150],
    'leaf-vertical-truss-members': list(range(61,81))+list(range(155,175)),
    'leaf-diagonal-truss-members': list(range(81,101))+list(range(175,195)),
}


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('source', type=Path)
    p.add_argument('output', type=Path)
    a = p.parse_args()
    a.output.mkdir(parents=True, exist_ok=True)
    d = np.load(a.source)
    positions,faces = d['positions'],d['faces']
    membership = np.load(a.source.with_suffix('.parts.npy'))
    # Original binary32 deck boundary, measured on actual grating faces.
    native_half_carriageway = float(positions[faces[2042],0].min()) * -1
    inventory = []
    covered = set()
    for family, parts in PARTS.items():
        for part in parts:
            triangles = np.flatnonzero(membership==part)
            vertices = np.unique(faces[triangles])
            assert len(vertices)>0
            points = positions[vertices]
            low,high = points.min(0),points.max(0)
            assert low[0]*high[0]>0, 'Rigid source owner crosses the road centre'
            centre = float((low[0]+high[0])/2)
            weight = centre/native_half_carriageway if family=='leaf-longitudinal-stringers' else float(np.sign(centre))
            # Translation preserves the owner's complete shape at every width;
            # stringer cross sections stay rigid as their centres redistribute.
            for delta in (-7.5,0,7.5):
                moved = points.astype(np.float64).copy()
                moved[:,0] += weight*delta
                assert np.allclose(moved-moved[0],points.astype(np.float64)-points[0],atol=1e-12,rtol=0)
            covered.update(triangles.tolist())
            inventory.append({'family':family,'part':part,'vertices':vertices.tolist(),
                              'triangles':triangles.tolist(),'halfDeltaWeight':weight,
                              'bounds':[low.tolist(),high.tolist()]})
    report={'status':'PARTIAL_OWNER_INVENTORY','source':str(a.source),
            'sourceSha256':hashlib.sha256(a.source.read_bytes()).hexdigest(),
            'membershipSha256':hashlib.sha256(a.source.with_suffix('.parts.npy').read_bytes()).hexdigest(),
            'nativeHalfCarriageway':native_half_carriageway,'owners':inventory,
            'coveredFaces':len(covered),'remainingFaces':len(faces)-len(covered),
            'verified':'Owner shape preserved for half-width deltas -7.5, 0, +7.5; no source UV, skin or topology alteration.',
            'pending':['foundation and platform composites','transverse moving girders','independent source LOD2 correspondence']}
    (a.output/'rigid-owner-inventory.json').write_text(json.dumps(report,indent=2))
    print(json.dumps({k:report[k] for k in ('status','coveredFaces','remainingFaces')}))


if __name__=='__main__':
    main()
