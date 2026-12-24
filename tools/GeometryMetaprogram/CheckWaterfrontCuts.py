"""Replay preview end cuts from local native support meshes without opening a city."""
import json
import os
from pathlib import Path
import subprocess
import tempfile
import zipfile

import numpy as np
from UvDensityAudit import NativeGeometry

ROOT = Path(__file__).resolve().parents[2]
GAME = Path(os.environ["CSII_INSTALLATIONPATH"]) / "Cities2_Data"
SOURCES = {
    "Game/Blob_BridgesAndPorts.cok": {"Quay01Side100cm", "Quay02Side50cm"},
    "BridgesAndPorts/Blob.cok": {"Quay03Side80cm"},
    "Game/Blob.cok": {"HydroelectricPowerPlantDamEnding01"},
}


def main():
    reader = NativeGeometry(GAME / "Plugins/x86_64/PipelinePlugin.dll")
    rows = []
    with tempfile.TemporaryDirectory() as tmp:
        for pack, names in SOURCES.items():
            with zipfile.ZipFile(GAME / "Content" / pack) as archive:
                for name in sorted(names):
                    entry, = [n for n in archive.namelist()
                              if n.endswith(".Geometry") and n.rsplit("_", 1)[0] == name]
                    path = Path(tmp) / Path(entry).name
                    path.write_bytes(archive.read(entry))
                    mesh, = reader.read(path)
                    xyz = mesh["positions"]
                    for z in (xyz[:, 2].min(), xyz[:, 2].max()):
                        edges = []
                        for face in mesh["faces"]:
                            for a, b in zip(face, np.roll(face, 1)):
                                if (abs(xyz[a, 2] - z) < .001 and abs(xyz[b, 2] - z) < .001
                                        and abs(xyz[a, 1] - xyz[b, 1]) > .0001):
                                    edges.append([*xyz[a, :2], *xyz[b, :2]])
                        rows.append(dict(Name=name, Edges=np.asarray(edges).tolist(),
                                         Depth=float(-xyz[:, 1].min())))
        fixture = Path(tmp) / "cuts.json"
        fixture.write_text(json.dumps(rows), encoding="utf8")
        subprocess.run(["dotnet", "run", "--project", "tools/PreviewBeamCapCheck",
                        f"-p:GameManagedDir={GAME / 'Managed'}", "--", "--waterfront", str(fixture)],
                       cwd=ROOT, check=True)


if __name__ == "__main__":
    main()
