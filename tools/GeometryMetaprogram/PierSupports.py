"""Record the native pier support vertices and replay each supported width change."""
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
OUTPUT = ROOT / "assets/HardcodedNumbers/Pier"
GAME = Path(os.environ["CSII_INSTALLATIONPATH"]) / "Cities2_Data"
# The single round posts stay intact. On Pier02's small cap only the
# transverse plate extends beyond the central post.
SUPPORTS = {"Pier01Pillar01", "Pier01Pillar02", "Pier02Pillar02", "Pier03Pillar02"}


def record(name, mesh, write):
    x = mesh["positions"][:, 0]
    stem = name.removesuffix("_LOD1")
    support = stem.replace("Top", "").replace("Base", "")
    if support == "Pier02Pillar01":
        carried = abs(x) > 1
    else:
        # The centre seams, central rivets and brace junctions remain fixed.
        carried = abs(x) > 0.2
    weights = np.where(carried, np.sign(x), 0).astype("<f4")
    assert set(weights) >= {-1, 1}
    assert len(weights) == len(x)
    raw = struct.pack("<6i", 0, 0, 0, 0, len(x), 0) + weights.tobytes()
    raw += hashlib.sha256(raw).digest()
    path = OUTPUT / ("Types_Pier_" + name + ".bin")
    if write:
        path.write_bytes(raw)
    assert path.read_bytes() == raw, name
    # Large leisure piers contract at most one metre, medium 01 at most two.
    # Service piers replace the 3 m band while keeping two 3 m bands.
    for delta in (-2, -1, 0, 1, 5, 13, 21, 29, 45):
        if support == "Pier03Pillar02" and delta < -1:
            continue
        moved = x + weights * (delta / 2)
        np.testing.assert_allclose([moved.min(), moved.max()],
                                   [x.min() - delta / 2, x.max() + delta / 2], atol=1e-5)
        assert np.all(np.diff(moved[np.argsort(x)]) >= 0), (name, delta)
        for side in (-1, 1):
            np.testing.assert_allclose(np.ptp(moved[weights == side]),
                                       np.ptp(x[weights == side]), atol=1e-5)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--write", action="store_true")
    args = parser.parse_args()
    reader = NativeGeometry(GAME / "Plugins/x86_64/PipelinePlugin.dll")
    expected = {s.replace("Pillar", "Pillar" + part) for s in SUPPORTS
                for part in ("Base", "", "Top")} | {"Pier02PillarTop01"}
    pending = {stem + suffix for stem in expected for suffix in ("", "_LOD1")}
    for pack in ("Game/Blob_BridgesAndPorts.cok", "BridgesAndPorts/Blob.cok"):
        with zipfile.ZipFile(GAME / "Content" / pack) as archive, tempfile.TemporaryDirectory() as temp:
            for entry in archive.namelist():
                name = entry.rsplit("_", 1)[0]
                if not entry.endswith(".Geometry") or name not in pending:
                    continue
                path = Path(temp) / Path(entry).name
                path.write_bytes(archive.read(entry))
                mesh, = reader.read(path)
                record(name, mesh, args.write)
                pending.remove(name)
    assert not pending, pending
    print("PASS 13 pier support meshes and their LOD1, lateral bounds and rigid side widths")


if __name__ == "__main__":
    main()
