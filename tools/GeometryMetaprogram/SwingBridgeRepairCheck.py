"""Actual source/owner and production-program regression; no native game acceptance."""
import argparse
import json
from pathlib import Path
import numpy as np
from SwingBridgeVerify import read, execute


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('inputs', type=Path)
    parser.add_argument('numbers', type=Path)
    parser.add_argument('baseline', type=Path)
    parser.add_argument('output', type=Path)
    args = parser.parse_args()
    records = json.loads((args.inputs / 'parts.json').read_text())
    pose = json.loads((args.inputs / 'closed-pose-matrices.json').read_text())
    membership = json.loads((args.inputs / 'width-evidence.json').read_text())
    skin = np.array(pose['bones'][3]['closedSkin'])
    report = []
    for lod, record in enumerate(records):
        source = np.load(args.inputs / record['file'])
        vertices = source['positions'].astype('f4')
        closed = np.load(args.inputs / (Path(record['file']).stem + '.parts.npz'))['closed']
        selected = np.zeros(len(vertices), bool)
        selected[membership[lod]['operatorAssemblyVertices']] = True
        program = read(args.numbers / f'Types_SwingBridge_{lod}_Coordinates.bin')
        before = read(args.baseline / f'Types_SwingBridge_{lod}_Coordinates.bin')
        active = read(args.numbers / f'Types_SwingBridge_{lod}_Frames.bin')[0]
        removed = read(args.numbers / f'Types_SwingBridge_{lod}_RemovedFaces.bin')[0]
        np.testing.assert_array_equal(removed, read(args.baseline / f'Types_SwingBridge_{lod}_RemovedFaces.bin')[0])
        faces = np.delete(source['faces'], removed, axis=0)
        source_normal = np.cross(vertices[faces[:, 1]] - vertices[faces[:, 0]], vertices[faces[:, 2]] - vertices[faces[:, 0]])
        cases = []
        for width in [3, 6, 10, 16, 22.5, 32, 48, 96]:
            delta = np.float32((width - 10) / 2)
            parameters = np.array([delta, 0, 1], 'f4')
            coordinates = [vertices, np.zeros_like(vertices)] + [np.zeros((len(active), 3), 'f4') for _ in range(3)]
            original = [vertices, np.zeros_like(vertices)]
            execute(program, 0, coordinates, parameters)
            execute(program, 1, coordinates, parameters)
            execute(before, 0, original, parameters)
            np.testing.assert_array_equal(coordinates[1][~selected], original[1][~selected])
            moved = coordinates[1].astype(float) @ skin[:3, :3].T + skin[:3, 3]
            reference = vertices.astype(float) @ skin[:3, :3].T + skin[:3, 3]
            expected = reference[selected].copy()
            expected[:, 0] += np.sign(closed[selected, 0]) * delta
            error = float(np.max(np.abs(moved[selected] - expected)))
            assert error < 2e-5, (lod, width, error)
            # Exact-position source duplicates, including platform/wall contacts,
            # remain exact after the production program.
            _, inverse = np.unique(vertices, axis=0, return_inverse=True)
            for group in np.unique(inverse[selected]):
                ids = np.flatnonzero(inverse == group)
                np.testing.assert_array_equal(coordinates[1][ids], np.broadcast_to(coordinates[1][ids[0]], (len(ids), 3)))
            matrices = np.stack(coordinates[2:], axis=2)
            determinants = np.linalg.det(matrices.astype(float))
            new = coordinates[1]
            normal = np.cross(new[faces[:, 1]] - new[faces[:, 0]], new[faces[:, 2]] - new[faces[:, 0]])
            reversed_faces = int((np.einsum('ij,ij->i', source_normal, normal) < -1e-8).sum())
            if width >= 10:
                assert determinants.min() > 0 and reversed_faces == 0, (lod, width, determinants.min(), reversed_faces)
            cases.append(dict(width=width, signPositionMaximumError=error,
                minimumFrameDeterminant=float(determinants.min()), reversedFaces=reversed_faces,
                unchangedOutsideAssembly=True, duplicateContactsExact=True))
        owner = []
        for slot in [1, 2]:
            saved = np.load(args.inputs / f'owner-{lod}-{slot}.npz')
            v = saved['positions'].astype(float) @ skin[:3, :3].T + skin[:3, 3]
            f = saved['faces']
            n = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
            owner.append(dict(slot=slot, triangles=len(f), minimum=v.min(0).tolist(), maximum=v.max(0).tolist(),
                downwardProjectedArea=float(-n[n[:, 1] < -1e-5, 1].sum() / 2),
                upwardProjectedArea=float(n[n[:, 1] > 1e-5, 1].sum() / 2)))
        report.append(dict(lod=lod, assemblyVertices=int(selected.sum()), retainedFaces=len(faces),
            removedSourceFacesUnchanged=True, cases=cases, previousOwnerRoadMeshes=owner))
    output = dict(nativeGameAcceptance=False, previousOwner='bc88149f6-884d-49d8-82c9-792a27670674',
        scope='Real decoded source/old owner; actual candidate BBN execution. New native road sampling and visual acceptance pending.',
        negativeDelta='Exact user sign mapping retained; negative-delta center-crossing thin parts can invert. No clamp or width gate.', levels=report)
    args.output.write_text(json.dumps(output, indent=2))
    print('PASS: 3 actual source LODs, 24 production-program width cases; widening orientation and exact source contacts.')


if __name__ == '__main__':
    main()
