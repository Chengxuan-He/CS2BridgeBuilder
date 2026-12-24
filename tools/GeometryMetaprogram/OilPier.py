"""Record oil pier offsets in the native deck frame and replay every LOD."""
import argparse
import hashlib
import os
from pathlib import Path
import struct
import tempfile
import zipfile

import numpy as np
from UvDensityAudit import NativeGeometry

ROOT = Path(__file__).resolve().parents[2]
GAME = Path(os.environ["CSII_INSTALLATIONPATH"]) / "Cities2_Data"
OUTPUT = ROOT / "assets/HardcodedNumbers/Pier"
PREFIX = "IndustrialOilOffshorePier"


WIDTHS = (2, 3, 8, 11, 16, 22.5, 24, 32, 48, 64)


def record_run(name, mesh, write):
    # Native pipe axes are -1.5, -0.7, 0.1 and 0.9. Their midpoint is -0.3.
    # Centre the actual geometry before applying either section orientation.
    x, y, z = mesh["positions"].T
    bias = 0.3
    for width in WIDTHS:
        span = max(11, width)
        delta = (span - 11) / 2
        moved = x + (3 + delta + 2 * bias)
        assert moved.min() > 0 and moved.max() < span / 2, (name, width)
        # LOD2 merges the four tubes into a single distant silhouette.
        if "_LOD2" in name:
            continue
        for end in (-1, 1):
            rim = moved[(end * z > 31.997) & (y > 4.31)]
            sockets = np.array([2.1, 2.9, 3.7, 4.5]) + delta
            groups = np.split(np.sort(rim), np.searchsorted(np.sort(rim), sockets[:-1] + 0.4))
            assert all(len(g) and np.ptp(g) > 0.7 for g in groups), (name, end, width)
            centres = np.array([(g.min()+g.max()) / 2 for g in groups])
            for sign in (-1, 1):
                np.testing.assert_allclose(sign * centres, sign * sockets, atol=0.01)
    weights = np.full(len(x), bias, dtype="<f4")
    raw = struct.pack("<6i", 0, 0, 0, 0, len(x), 0) + weights.tobytes()
    raw += hashlib.sha256(raw).digest()
    path = OUTPUT / ("Types_Pier_" + name + ".bin")
    if write and (not path.exists() or path.read_bytes() != raw):
        path.write_bytes(raw)
    assert path.read_bytes() == raw, name
    print(name, len(x), len(mesh["faces"]))


def head_weights(name, points):
    x, y, z = points.T
    # The left roof flanges stop at -0.49 m. The right base rail starts
    # at -0.174 m and the four inlet collars straddle the wall at x=0.
    # Move that entire end of the tank with the right pipe rack. Only the
    # shell panels, roof and longitudinal base rails span the added width.
    tank = (z > -11.3) & (z < -3.7) & (y > 0.001)
    split = np.where(tank, -0.32, 0.30 if name.endswith("_LOD2") else 0.115)
    weights = np.where(x < split, -1, 1).astype("<f4")
    # The drain, its circular aperture and the underground socket stay fixed.
    drain = (abs(x) < 1) & (z < -12)
    weights[drain] = 0
    weights[(abs(x) < 0.002) & (y <= 0.1)] = 0
    assert drain.any() and not weights[drain].any()
    return weights


def record(name, mesh, write):
    if name.startswith(PREFIX + "Pipes"):
        return record_run(name, mesh, write)
    x = mesh["positions"][:, 0].astype(np.float64)
    berth = name.startswith(PREFIX + "Berth")
    # NetSubObject +/-90 degrees cancels the slot's -90 degrees on the right.
    # The left instance reverses local X. Both object origins already move by d.
    origin = 26.5 - 11.2 if berth else 0
    if "_LOD" not in name:
        _, y, z = mesh["positions"].T
        mask = ((x < -9) & (y > 4.7) & (y < 4.8)) if berth else ((y > 5.13) & (z > -0.001))
        for side in (-1, 1):
            rim = side * (x[mask] + origin)
            groups = np.split(np.unique(rim[rim > 0]), 3 if berth and side < 0 else 4)
            expected = [2.1, 3.7, 4.5] if len(groups) == 3 else [2.1, 2.9, 3.7, 4.5]
            np.testing.assert_allclose([(g.min()+g.max())/2 for g in groups], expected, atol=0.01)
    carried = int(berth)
    weights = ((np.sign(x + origin) - carried).astype("<f4") if berth
               else head_weights(name, mesh["positions"]))
    assert set(weights) >= ({-2, 0} if berth else {-1, 1})
    raw = struct.pack("<6i", 0, 0, 0, 0, len(x), 0) + weights.tobytes()
    raw += hashlib.sha256(raw).digest()
    path = OUTPUT / ("Types_Pier_" + name + ".bin")
    if write and (not path.exists() or path.read_bytes() != raw):
        path.write_bytes(raw)
    assert path.read_bytes() == raw, name
    if not berth:
        limits = [-5.4138184, 5.4449463] if "_LOD2" in name else [-5.5, 5.5]
        np.testing.assert_allclose([x.min(), x.max()], limits, atol=0.01)
    for width in WIDTHS:
        delta = max(0, width - 11) / 2
        for side in (-1, 1):
            original = side * (origin + x)
            moved = side * (origin + carried * delta + x + weights * delta)
            if berth:
                np.testing.assert_allclose(moved, original + np.sign(original) * delta, atol=1e-5)
                continue
            _, y, z = mesh["positions"].T
            shell = (z > -11.05) & (z < -3.85) & (y > 0.01) & (y < 3.2)
            left = shell & (x < -3.9)
            right = shell & (x > -0.18) & (x < 0.27)
            assert left.any() and right.any()
            np.testing.assert_allclose(moved[left], original[left] - side * delta, atol=1e-5)
            np.testing.assert_allclose(moved[right], original[right] + side * delta, atol=1e-5)
            if "_LOD2" not in name:
                wall = shell & (abs(x) < 0.001) & (y > 0.25)
                assert wall.any()
                wall_x = moved[wall].mean()
                # Three upper inlets and the lower return retain their native
                # penetration into the wall, even when the deck is mirrored.
                for cy, cz in ((2.45, -7.87), (2.45, -7.37), (2.45, -6.87), (0.76, -7.37)):
                    collar = (abs(y-cy) < 0.22) & (abs(z-cz) < 0.22) & (abs(x) < 0.08)
                    assert x[collar].min() < 0 < x[collar].max()
                    np.testing.assert_allclose(moved[collar] - wall_x, original[collar], atol=1e-5)
            outlet = (z < -12) & (abs(x) < 1)
            np.testing.assert_allclose(moved[outlet], original[outlet], atol=1e-5)
            sockets = (z > -0.2) & (y > 4.3)
            np.testing.assert_allclose(moved[sockets], original[sockets] + np.sign(original[sockets]) * delta, atol=1e-5)
    print(name, len(x), len(mesh["faces"]))


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--write", action="store_true")
    args = parser.parse_args()
    reader = NativeGeometry(GAME / "Plugins/x86_64/PipelinePlugin.dll")
    expected = {PREFIX + part + suffix for part in ("Head01", "Berth01", "Pipes300cm", "PipesIntersection300cm")
                for suffix in ("", "_LOD1", "_LOD2")}
    with zipfile.ZipFile(GAME / "Content/BridgesAndPorts/Blob.cok") as archive, tempfile.TemporaryDirectory() as temp:
        for entry in archive.namelist():
            name = entry.rsplit("_", 1)[0]
            if not entry.endswith(".Geometry") or name not in expected:
                continue
            path = Path(temp) / entry
            path.write_bytes(archive.read(entry))
            mesh, = reader.read(path)
            record(name, mesh, args.write)
            expected.remove(name)
    assert not expected, expected


if __name__ == "__main__":
    main()
