"""Measure installed Parisian long-span geometry into existing typed recipe tables.

Run with explicit archive, Cities2_Data, numerical output and evidence paths.
Temporary clipping planes are offline only; runtime consumes recorded barycentrics.
"""
from pathlib import Path
import argparse
import hashlib
import json
import struct
import tempfile
import zipfile
import numpy as np
from UvDensityAudit import NativeGeometry
from DIYParisianNode import close_half

ENTRIES = (
    'EuroArchBridgeLong_f15d410058fc01c272edca55d38c8c34.Geometry',
    'EuroArchBridgeLong_LOD1_7215072ef46f3537973d015e3f2b729c.Geometry',
    'EuroArchBridgeLong_LOD2_e06c746c62aa86f5329b6ac950f80e5b.Geometry',
)
# Complete rigid end assemblies include their asymmetric medallions, projecting
# inward of wall station 20.8232421875: negative relief reaches 20.759765625,
# positive relief 20.77880859375. The farther inward point is
# the measured rigid/deforming interface; this keeps the whole ornament rigid.
BEARING = 20.759765625
ROAD_Y = 20.0
# User-requested road-to-structure lowering, folded into every recorded origin.
# ROAD_Y remains the measured source slab; native selected-road height is unchanged.
CONSTRUCTION_DATUM_Y = 19.0
ROAD_WIDTH = 20.03125
STRUCTURE_WIDTH = 24.49853515625


def write_bbn(path, floats=(), ints=()):
    f = np.asarray(floats, dtype='<f4').ravel()
    i = np.asarray(ints, dtype='<i4').ravel()
    body = struct.pack('<6i', len(i), 0, 0, 0, len(f), 0) + i.tobytes() + f.tobytes()
    path.write_bytes(body + hashlib.sha256(body).digest())


def clip(poly, triangle, plane, upper):
    result = []
    for a, b in zip(poly, poly[1:] + poly[:1]):
        za, zb = float(a @ triangle[:, 2]), float(b @ triangle[:, 2])
        ina = za <= plane if upper else za >= plane
        inb = zb <= plane if upper else zb >= plane
        if ina:
            result.append(a)
        if ina != inb:
            result.append(a + (plane - za) / (zb - za) * (b - a))
    return result


def main():
    p = argparse.ArgumentParser()
    p.add_argument('archive'); p.add_argument('game'); p.add_argument('output'); p.add_argument('evidence')
    args = p.parse_args()
    out = Path(args.output); out.mkdir(parents=True, exist_ok=True)
    evidence = Path(args.evidence); evidence.mkdir(parents=True, exist_ok=True)
    reader = NativeGeometry(Path(args.game) / 'Plugins/x86_64/PipelinePlugin.dll')
    records = []
    with zipfile.ZipFile(args.archive) as archive, tempfile.TemporaryDirectory(dir=evidence) as temp:
        for lod, entry in enumerate(ENTRIES):
            raw = archive.read(entry); path = Path(temp) / entry; path.write_bytes(raw)
            meshes = reader.read(path); assert len(meshes) == 1
            mesh = meshes[0]; vertices = mesh['positions']; faces = mesh['faces']; q = vertices[faces].astype('f8')
            road = np.all(q[:, :, 1] == ROAD_Y, axis=1)
            assert road.sum() == 2
            # Transverse vault/wall sheets meet translated longitudinal side masonry.
            # No source vertex lies between the two side boundaries (|X| >= 10).
            # Crossing sheets consist of triangles joining those rigid boundaries:
            # their endpoint displacement is their own-span affine widening, with
            # no generated centre split. It is also the adjacent deck-base mapping.
            coefficients = np.sign(vertices[:, 0]).astype('f4')
            assert np.all(np.abs(vertices[:,0])>=10)
            if lod < 2:
                # Reviewed medallion-side domain: neither asymmetric relief may be
                # clipped into the deforming vault. This catches the negative end's
                # 0.019043-m extension beyond the positive-end-only measurement.
                relief=(np.abs(q[:,:,0]).min(1)>10.02)&(q[:,:,1].min(1)>14)&(q[:,:,1].max(1)<19.1)
                for sign in (-1,1):
                    crossing=(np.min(sign*q[:,:,2],axis=1)<BEARING)&(np.max(sign*q[:,:,2],axis=1)>BEARING)
                    assert not np.any(relief&crossing)
            parts = []
            source_area = np.linalg.norm(np.cross(q[:, 1]-q[:, 0], q[:, 2]-q[:, 0]), axis=1)/2
            coverage = np.zeros(len(faces))
            for part in range(3):
                origins=[]; displacements=[]; gradients=[]; source_triangles=[]; weights=[]; triangles=[]; source_faces=[]
                for fi, face in enumerate(faces):
                    # Preserve the authored top slab too: it now bears below the selected road.
                    if part == 0 and (np.all(q[fi,:,2] == BEARING) or np.all(q[fi,:,2] == -BEARING)):
                        continue
                    poly = [row.copy() for row in np.eye(3)]
                    if part == 0:
                        poly=clip(poly,q[fi],-BEARING,False)
                        if poly: poly=clip(poly,q[fi],BEARING,True)
                    else:
                        poly=clip(poly,q[fi],BEARING if part==2 else -BEARING,part==1)
                    if len(poly)<3: continue
                    gradient=np.linalg.lstsq(q[fi,1:]-q[fi,0],coefficients[face[1:]]-coefficients[face[0]],rcond=None)[0]
                    for corner in range(1,len(poly)-1):
                        w=np.asarray((poly[0],poly[corner],poly[corner+1])); pos=w@q[fi]
                        area=np.linalg.norm(np.cross(pos[1]-pos[0],pos[2]-pos[0]))/2
                        if area<1e-12: continue
                        coverage[fi]+=area
                        indices=[]
                        for row, point in zip(w,pos):
                            indices.append(len(origins)); point=point.copy(); point[1]-=CONSTRUCTION_DATUM_Y
                            if part: point[2]-=BEARING*(1 if part==2 else -1)
                            origins.append(point); displacements.append(row@coefficients[face]);gradients.append(gradient)
                            source_triangles.append(face);weights.append(row)
                        triangles.append(indices);source_faces.append(fi)
                closure = close_half(mesh, part, origins, displacements, gradients, source_triangles, weights, triangles, source_faces, CONSTRUCTION_DATUM_Y, 22.99267578125-BEARING) if part else None
                prefix=f'Types_DIYParisian_{lod}_{part}_'
                write_bbn(out/(prefix+'Origins.bin'),origins)
                write_bbn(out/(prefix+'Displacement.bin'),displacements)
                for axis,name in enumerate(('Frames','ShearY','ShearZ')):
                    write_bbn(out/(prefix+name+'.bin'),np.asarray(gradients)[:,axis])
                write_bbn(out/(prefix+'SourceTriangles.bin'),ints=source_triangles)
                write_bbn(out/(prefix+'Weights.bin'),weights)
                write_bbn(out/(prefix+'Triangles.bin'),ints=triangles)
                write_bbn(out/(prefix+'SourceFaces.bin'),ints=source_faces)
                points=np.asarray(origins)
                parts.append(dict(part=part,nodeClosure=closure,vertices=len(points),triangles=len(triangles),sourceFaces=sorted(set(source_faces)),bounds=[points.min(0).tolist(),points.max(0).tolist()]))
            residual=float(np.max(np.abs(coverage-source_area)))
            assert residual<1e-8,residual
            assert np.all(coverage[road]>0)
            records.append(dict(lod=lod,entry=entry,sha256=hashlib.sha256(raw).hexdigest(),vertices=len(vertices),triangles=len(faces),removedRoadFaces=[],retainedTopFaces=np.flatnonzero(road).tolist(),parts=parts,areaCoverageResidual=residual))
    write_bbn(out/'Types_DIYParisian_Parameters.bin',[ROAD_WIDTH,STRUCTURE_WIDTH,2*BEARING,ROAD_Y,22.99267578125-BEARING,23.00146484375-BEARING,45.9853515625,min(r["parts"][0]["bounds"][0][1] for r in records),max(r["parts"][0]["bounds"][1][1] for r in records)])
    (evidence/'geometry.json').write_text(json.dumps(records,indent=2))
    print(json.dumps([dict(lod=r['lod'],sourceTriangles=r['triangles'],parts=[p['triangles'] for p in r['parts']],areaResidual=r['areaCoverageResidual']) for r in records],indent=2))


if __name__ == '__main__': main()

