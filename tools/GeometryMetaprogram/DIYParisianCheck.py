"""Reproduce and verify the complete Parisian node/edge source recipe, all LODs."""
from pathlib import Path
import argparse,hashlib,subprocess,sys,zipfile
from DIYParisian import ENTRIES
p=argparse.ArgumentParser();p.add_argument('archive',type=Path);p.add_argument('game',type=Path);p.add_argument('evidence',type=Path);a=p.parse_args()
a.evidence.mkdir(parents=True,exist_ok=True)
root=Path(__file__).resolve().parents[2];scratch=a.evidence/'regenerated-numbers';source=a.evidence/'source-native';source.mkdir(exist_ok=True)
subprocess.run([sys.executable,str(Path(__file__).with_name('DIYParisian.py')),str(a.archive),str(a.game),str(scratch),str(a.evidence)],check=True)
with zipfile.ZipFile(a.archive) as archive:
 for entry in ENTRIES:(source/entry).write_bytes(archive.read(entry))
actual=root/'assets/HardcodedNumbers/DIYParisian'
for regenerated in scratch.glob('*.bin'):
 assert regenerated.read_bytes()==(actual/regenerated.name).read_bytes(),regenerated.name
subprocess.run([sys.executable,str(Path(__file__).with_name('DIYParisianNodeCheck.py')),str(actual),str(source),str(a.evidence/'geometry.json'),str(a.game),str(a.evidence/'verification.json')],check=True)
print('PASS exact offline regeneration and current node/edge source verification')
