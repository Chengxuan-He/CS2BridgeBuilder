"""Record lateral end-cap displacements from the native pier head render slots."""
import argparse
import hashlib
import os
from pathlib import Path
import struct
import tempfile
import zipfile

import numpy as np
from UvDensityAudit import NativeGeometry

GAME = Path(os.environ["CSII_INSTALLATIONPATH"]) / "Cities2_Data"
OUTPUT = Path(__file__).resolve().parents[2] / "assets/HardcodedNumbers/Pier"


def slots():
    # Only registered render slots. The unused 04 fence blobs and the unused
    # 02 small/medium LOD2 blobs are not part of the native head prefabs.
    for family in range(1, 5):
        for size, width in (("Small", 3), ("Medium", 7), ("Large", 9)):
            head = f"LeisurePier{family:02}Head{size}"
            edge = (0.5 if size == "Large" else 0.25 if family == 1 else 0.3)
            if family == 4:
                edge = 3 if size == "Large" else 2
            yield head + "Pavement01", width, 0, 1
            far = family == 3 or (family == 2 and size == "Large")
            yield head + ("01" if family == 4 else "Fence01"), width, edge, 2 if far else 1
    # Fishing and ferry use the unfenced timber and concrete heads respectively.
    yield "LeisurePier01HeadLarge01", 9, 0.5, 1
    yield "LeisurePier02HeadLarge01", 9, 0.4, 1


def record(name, points, width, edge, write):
    x = points[:, 0]
    # Translate each native half as a unit. The centreline stays fixed.
    weights = np.sign(x).astype("<f4")
    tolerance = 0.02 if name.endswith("_LOD2") else 0.001
    for target in (2, 3, 5, 7, 8, 9, 16, 22.5, 24, 32, 48, 60):
        delta = (target - width) / 2
        moved = x + weights * delta
        for sign in (-1, 0, 1):
            side = (x < 0) if sign < 0 else (x > 0) if sign > 0 else (x == 0)
            np.testing.assert_allclose(moved[side] - x[side], sign * delta, atol=1e-5, err_msg=name)
            if sign and side.any():
                np.testing.assert_allclose(np.ptp(moved[side]), np.ptp(x[side]), atol=1e-5, err_msg=name)
        # Check the authored outside faces directly, even for contractions.
        np.testing.assert_allclose([moved[x.argmin()], moved[x.argmax()]],
                                   [-target / 2 - edge, target / 2 + edge],
                                   atol=tolerance, err_msg=name)
    save_weights(name, weights, write)


def save_weights(name, weights, write):
    raw = struct.pack("<6i", 0, 0, 0, 0, len(weights), 0) + weights.tobytes()
    raw += hashlib.sha256(raw).digest()
    path = OUTPUT / ("Types_Pier_" + name + ".bin")
    if write:
        path.write_bytes(raw)
    assert path.read_bytes() == raw, name


def check_bend_anchors():
    # Native non-median matching retains the first two anchors and overwrites
    # the third. Replay the opposite traversal orders in metres from the edge.
    def anchors(groups):
        slots = [0., 0., 0.]
        for group in groups:
            for value in group:
                slots[2 if slots[1] else 1 if slots[0] else 0] = value
        return sorted(slots)

    for edge in (2., 3.):
        shoulder = [edge + 2, edge + 1, edge]
        slope = [edge, edge / 2, 0.]
        assert anchors([slope, shoulder]) != anchors([shoulder, slope])
        assert anchors([shoulder]) == anchors([shoulder[::-1]]) == sorted(shoulder)


def check_joints(meshes):
    # Compare the section ends in deck coordinates against both mirrored head
    # returns. Native 04 joins at the slope, with no transverse fence.
    for family in range(1, 5):
        for size, width in (("Small", 3), ("Medium", 7), ("Large", 9)):
            sizes = (50, 40, 50, 300) if size == "Large" else (25, 20, 20, 200)
            role = "SideFence"
            side = meshes[f"Pier0{family}{role}{sizes[family-1]}cm"]
            name = f"LeisurePier0{family}Head{size}" + ("01" if family == 4 else "Fence01")
            head = meshes[name]
            weights = np.frombuffer((OUTPUT / ("Types_Pier_" + name + ".bin")).read_bytes(),
                                    dtype="<f4", offset=24, count=len(head))
            for sign in (-1, 1):
                mask = (abs(head[:, 2]) < 0.001) & (head[:, 0] * sign > 0)
                mask &= head[:, 1] < -1 if family == 4 else head[:, 1] > 0.31
                end = abs(side[:, 2] - 32 * sign) < 0.001
                end &= side[:, 1] < -1 if family == 4 else side[:, 1] > 0.31
                for target in (2, 6, 8, 9, 16, 22.5, 24, 48):
                    # The catalogue excludes outer road strips. The generated
                    # network can retain them as well as both prototype sides.
                    retained = 1.0 if target in (8, 22.5, 48) else 0.0
                    centre = target + retained
                    # Several fence names describe the base, not the full mesh.
                    edge = float(np.ptp(side[:, 0]))
                    envelope = centre + 2 * edge
                    delta = (envelope - (width + 2 * edge)) / 2
                    joint = head[mask, :2].copy()
                    joint[:, 0] += weights[mask] * delta
                    rail = side[end, :2].copy()
                    rail[:, 0] = sign * (envelope / 2 - edge / 2 - rail[:, 0])
                    distances = np.linalg.norm(joint[:, None] - rail, axis=2)
                    assert distances.min() < 0.001, (name, sign, target)
                    if family == 4:
                        # The head subdivides the outer slope. Test against the
                        # side profile segments, including the intermediate points.
                        profile = side[abs(side[:, 2] - 32 * sign) < 0.001, :2].copy()
                        profile = profile[profile[:, 0] < side[:, 0].max() - 0.001]
                        # Replay BatchMeshHelpers for the mirrored edge pieces.
                        local_x = envelope / 2 - sizes[3] / 200 - profile[:, 0]
                        normalized = np.clip(0.5 + sign * local_x / envelope, 0, 1)
                        profile[:, 0] = (normalized - 0.5) * envelope
                        assert np.min(sign * profile[:, 0]) >= centre / 2 - 0.001
                        assert abs(np.max(sign * profile[:, 0]) - envelope / 2) < 0.001
                        assert np.ptp(profile[:, 0]) > 0.99, (name, sign, target)
                        outer = np.array([[sign * np.max(sign * profile[profile[:, 1] == y, 0]), y]
                                          for y in np.unique(profile[:, 1]) if y <= 0])
                        np.testing.assert_allclose(joint[:, 0], np.interp(joint[:, 1], outer[:, 1], outer[:, 0]),
                                                   atol=0.001, err_msg=name)
                    # Every seam vertex must retain its native position relative
                    # to the side section, including intermediate slope vertices.
                    native = head[mask, :2].copy()
                    native[:, 0] -= sign * (head[:, 0].max() - side[:, 0].max())
                    joint[:, 0] -= sign * (head[:, 0].max() + delta - side[:, 0].max())
                    np.testing.assert_allclose(joint, native, atol=1e-5, err_msg=name)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--write", action="store_true")
    args = parser.parse_args()
    reader = NativeGeometry(GAME / "Plugins/x86_64/PipelinePlugin.dll")
    pending = {root + suffix: (width, edge) for root, width, edge, last in slots()
               for suffix in ("", "_LOD1", "_LOD2")[:last+1]}
    count = len(pending)
    bottoms = {f"Pier0{family}Bottom{kind}300cm" for family in (1, 2)
               for kind in ("", "IntersectionMiddle", "Ending")}
    meshes = {}
    for pack in ("Game/Blob_BridgesAndPorts.cok", "BridgesAndPorts/Blob.cok"):
        with zipfile.ZipFile(GAME / "Content" / pack) as archive, tempfile.TemporaryDirectory() as temp:
            for entry in archive.namelist():
                name = entry.rsplit("_", 1)[0]
                side = name.startswith("Pier0") and "SideFence" in name and name.endswith("cm")
                if not entry.endswith(".Geometry") or not (side or name in pending or name in bottoms or
                                                           name in ("Pier04Side200cm", "Pier04Side300cm")):
                    continue
                path = Path(temp) / Path(entry).name
                path.write_bytes(archive.read(entry))
                mesh, = reader.read(path)
                meshes[name] = mesh["positions"]
                if name in bottoms:
                    x = mesh["positions"][:, 0]
                    weights = (x / 3).astype("<f4")
                    for width in (1., 2.5, 3., 3.75, 4.5):
                        fitted = x + weights * (width - 3)
                        np.testing.assert_allclose([fitted.min(), fitted.max()], [-width/2, width/2], atol=1e-5)
                    save_weights(name, weights, args.write)
                    bottoms.remove(name)
                if name in pending:
                    record(name, mesh["positions"], *pending.pop(name), args.write)
    assert not bottoms, bottoms
    assert not pending, pending
    check_bend_anchors()
    check_joints(meshes)
    print(f"PASS {count} native pier head meshes including lower levels, both sides at 12 widths")


if __name__ == "__main__":
    main()
