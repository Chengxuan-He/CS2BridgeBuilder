"""Decode installed Clark geometry and reproduce exact position/skin components."""
import argparse
import hashlib
import json
from pathlib import Path
import zipfile
import numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
from ClarkStreetNativeGeometry import NativeGeometry

p=argparse.ArgumentParser(description=__doc__)
p.add_argument('archive',type=Path);p.add_argument('plugin',type=Path);p.add_argument('output',type=Path)
a=p.parse_args();a.output.mkdir(parents=True,exist_ok=True)
decoder=NativeGeometry(a.plugin);report=[]
with zipfile.ZipFile(a.archive) as archive:
    for name in sorted(n for n in archive.namelist() if n.endswith('.Geometry')):
        path=a.output/Path(name).name;path.write_bytes(archive.read(name))
        meshes=decoder.read(path);assert len(meshes)==1
        mesh=meshes[0];output=a.output/(path.stem+'.skin.npz')
        np.savez_compressed(output,**mesh)
        # Exact binary32 positions: rounding changes component ordinal order.
        _,inverse=np.unique(np.c_[mesh['positions'],mesh['bone_indices']],axis=0,return_inverse=True)
        triangles=inverse[mesh['faces']]
        left=np.concatenate([triangles[:,0],triangles[:,1],triangles[:,2]])
        right=np.concatenate([triangles[:,1],triangles[:,2],triangles[:,0]])
        graph=coo_matrix((np.ones(len(left)),(left,right)),shape=(inverse.max()+1,)*2)
        count,labels=connected_components(graph,directed=False)
        parts=labels[triangles[:,0]]
        np.save(output.with_suffix('.parts.npy'),parts)
        report.append(dict(source=name,sha256=hashlib.sha256(path.read_bytes()).hexdigest(),
                           components=count,vertices=len(mesh['positions']),triangles=len(mesh['faces'])))
(a.output/'decoding.json').write_text(json.dumps(report,indent=2))
print(json.dumps(report))
