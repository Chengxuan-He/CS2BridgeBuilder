"""Replay the dam offsets against the installed source meshes, without opening the game."""
from pathlib import Path
import hashlib
import os
import struct
import tempfile
import zipfile
import numpy as np
from UvDensityAudit import NativeGeometry

ROOT = Path(__file__).resolve().parents[2]
WIDTHS = (8, 15, 22.5, 24, 32)
GAME = Path(os.environ["CSII_INSTALLATIONPATH"]) / "Cities2_Data"


def table(name, expected):
    raw = (ROOT / "assets/HardcodedNumbers/Dam" / ("Types_Dam_" + name + ".bin")).read_bytes()
    assert hashlib.sha256(raw[:-32]).digest() == raw[-32:]
    assert struct.unpack_from("<6i", raw) == (0, 0, 0, 0, len(expected), 0)
    data = np.frombuffer(raw[24:-32], "<f4")
    np.testing.assert_array_equal(data, expected)
    return data


def bank(mesh, name):
    xyz = mesh["positions"]
    x = xyz[:, 0]
    assert np.all((x <= -10) | (x >= 7.55))
    w = table(name, (x > 0).astype("<f4"))
    # Neither bank contains faces crossing the empty road corridor.
    assert np.all(np.ptp(w[mesh["faces"]], axis=1) == 0)
    for width in WIDTHS:
        delta = width - 15
        # Mesh and building translations cancel at native width. In both
        # placements the composed mesh rotation reverses the X axis.
        world = delta / 2 - (x + delta * w)
        np.testing.assert_allclose(abs(world) - width / 2, abs(x) - 7.5, atol=0.00001)
        assert np.min(abs(world)) > width / 2
    print("PASS", name, len(x), "vertices")


def spillway(mesh):
    x = mesh["positions"][:, 0]
    # Upstream inner crest and nearest downstream gate assembly vertex.
    left, right = np.float32(-7.5), np.float32(1.13629150390625)
    assert left in x and right in x
    w = table("SpillwayDisplacement", np.clip((x-left)*2/(right-left)-1, -1, 1))
    f = table("SpillwayFrames", np.where((x>left) & (x<right), 2/(right-left), 0))
    for width in WIDTHS:
        half = (width - 15) / 2
        expanded = x + half * w
        assert np.all(1 + half * f > 0)
        assert np.all(np.diff(expanded[np.unique(x, return_index=True)[1]]) > 0)
        for boundary, sign in [(x <= left, -1), (x >= right, 1)]:
            np.testing.assert_allclose(expanded[boundary] - x[boundary], half*sign, atol=0.00001)
    print("PASS spillway, rigid banks and ordered transverse positions", WIDTHS)


def main():
    geometry = NativeGeometry(GAME / "Plugins/x86_64/PipelinePlugin.dll")
    with zipfile.ZipFile(GAME / "Content/Game/Blob.cok") as archive, tempfile.TemporaryDirectory() as temp:
        def decode(stem):
            entry, = [n for n in archive.namelist() if n.endswith(".Geometry")
                      and n.rsplit("_", 1)[0] == "HydroelectricPowerPlant" + stem]
            path = Path(temp) / entry
            path.write_bytes(archive.read(entry))
            return geometry.read(path)

        for prefix, label in [("01", "Plant"), ("01_Ext01", "Extension")]:
            for level in range(3):
                meshes = decode(prefix + (f"_LOD{level}" if level else ""))
                assert len(meshes) == (2 if label == "Plant" and level < 2 else 1)
                for i, mesh in enumerate(meshes):
                    bank(mesh, f"{label}{level}" + ("Glass" if i else ""))
        spillway(decode("Spillway01")[0])


if __name__ == "__main__":
    main()
