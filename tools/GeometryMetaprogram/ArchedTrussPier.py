"""Reuse the measured 136135 pier at the 142603 lower truss bearing interface."""
import argparse
from pathlib import Path
import numpy as np
from ArchedTrussCheck import read
from ArchedTruss import write

p=argparse.ArgumentParser(description=__doc__)
p.add_argument('numbers',type=Path);p.add_argument('output',type=Path)
a=p.parse_args();a.output.mkdir(parents=True,exist_ok=True)
for lod in range(3):
 for kind in ('Origins','Displacement','Frames','ShearY','ShearZ','Vertices','Corners'):
  data=read(a.numbers/f'Types_DIYTrussApproach_1_{lod}_{kind}.bin')
  if kind=='Origins':
   data=data.reshape(-1,3);data[:,1]-=np.float32(3.5)
  dst=a.output/f'Types_ArchedTrussHollow_Pier_{lod}_{kind}.bin'
  write(dst,ints=data) if kind in ('Vertices','Corners') else write(dst,floats=data)
write(a.output/'Types_ArchedTrussHollow_Pier_Parameters.bin',floats=[18,-11,42,-53])
write(a.output/'Types_ArchedTrussHollow_Pier_Terrain.bin',floats=read(a.numbers/'Types_DIYTrussApproach_Terrain.bin'))
