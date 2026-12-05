"""Record Clark Street's source atlas road domains and exact triangle memberships.

This is identification evidence, not a complete structural widening recipe. The
fixed control-room platforms share a separate atlas and are not classified here.
All classification happens offline against the decoded installed native geometry.
"""
import argparse
import hashlib
import json
from pathlib import Path
import numpy as np


# Native binary16 UV chart bounds, independently inspected against the decoded
# 4096-pixel base-color atlas. These charts survive source LOD2 simplification.
CHARTS = {
    'moving-grating': (.003444671630859375, .63720703125, .59375, .99609375),
    'fixed-asphalt': (.64990234375, .8955078125, .51123046875, .99169921875),
    'moving-sidewalk': (.135009765625, .2349853515625, .431884765625, .58935546875),
    'moving-curb': (.12322998046875, .1295166015625, .481201171875, .5400390625),
}


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('decoded', type=Path)
    p.add_argument('output', type=Path)
    a = p.parse_args()
    a.output.mkdir(parents=True, exist_ok=True)
    report = {'status': 'IDENTIFICATION_ONLY', 'charts': CHARTS, 'levels': []}
    for path in sorted(a.decoded.glob('*.skin.npz'),key=lambda path:path.name.casefold()):
        source = np.load(path)
        vertices, faces = source['positions'], source['faces']
        uv = source['uv0'].astype(np.float64)
        skin = source['bone_indices'].ravel()
        triangles = vertices[faces]
        texture = uv[faces]
        normals = np.cross(triangles[:, 1]-triangles[:, 0], triangles[:, 2]-triangles[:, 0])
        area2 = np.linalg.norm(normals, axis=1)
        level = {'source': path.name, 'sha256': hashlib.sha256(path.read_bytes()).hexdigest(),
                 'vertices': len(vertices), 'triangles': len(faces), 'charts': {}}
        masks = []
        for name, (left,right,bottom,top) in CHARTS.items():
            membership = ((texture[:,:,0] >= left) & (texture[:,:,0] <= right) &
                          (texture[:,:,1] >= bottom) & (texture[:,:,1] <= top)).all(axis=1)
            ids = np.flatnonzero(membership)
            masks.append(membership)
            upper = ids[normals[ids,1] > .9*area2[ids]]
            fields = {'triangles': ids.tolist(), 'upwardTriangles': upper.tolist(),
                      'bones': sorted(set(skin[faces[ids]].ravel().tolist())),
                      'area': float(area2[ids].sum()/2)}
            if len(ids):
                fields['bounds'] = [triangles[ids].min(axis=(0,1)).tolist(), triangles[ids].max(axis=(0,1)).tolist()]
            level['charts'][name] = fields
        assert np.max(np.sum(masks,axis=0)) <= 1, 'Atlas chart membership overlaps'
        level['unclassifiedTriangles'] = np.flatnonzero(~np.any(masks,axis=0)).tolist()
        report['levels'].append(level)
    (a.output/'road-domain-identification.json').write_text(json.dumps(report, indent=2))
    print(json.dumps([{ 'source': l['source'], 'charts': {k:len(v['triangles']) for k,v in l['charts'].items()} } for l in report['levels']]))


if __name__ == '__main__':
    main()
