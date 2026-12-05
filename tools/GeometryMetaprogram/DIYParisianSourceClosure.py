"""Offline complete installed-kit reference inventory, including implicit MidMips."""
from pathlib import Path
import argparse,json,zipfile,re,struct,io,hashlib
parser=argparse.ArgumentParser();parser.add_argument('archive');parser.add_argument('output');args=parser.parse_args()
OUT=Path(args.output);OUT.mkdir(parents=True,exist_ok=True)
PACKAGE=Path(args.archive)
z=zipfile.ZipFile(PACKAGE)
index={z.read(n).decode('utf-8-sig').strip():n[:-4] for n in z.namelist() if n.endswith('.cid')}
rev={n:cid for cid,n in index.items()}
def h(b):return ''.join(f'{v&15:x}{v>>4:x}' for v in b)
class Reader:
 def __init__(self,b):self.f=io.BytesIO(b)
 def read(self,n):
  b=self.f.read(n);assert len(b)==n;return b
 def i(self):return struct.unpack('<i',self.read(4))[0]
 def present(self):
  m=self.read(1)[0];assert m in (0,255);return m==255
 def string(self):
  n=0;s=0
  while True:
   b=self.read(1)[0];n|=(b&127)<<s
   if b<128:break
   s+=7
  return self.read(n).decode('utf8')
 def hash(self):return h(self.read(16))
null='0'*32
edges=[];ignored=[];nodes={};unresolved=[]
def edge(src,kind,target):
 if target!=null:edges.append(dict(source=src,kind=kind,target=target))
def surface(n,b):
 r=Reader(b);version=struct.unpack('<H',r.read(2))[0];template=r.i();vt=bool(r.read(1)[0]);assert version==1
 nodes[n].update(template=template,virtualTextures=vt)
 if vt:
  stacks=r.i()
  for s in range(2):
   r.read(8)
   for layer in range(4):
    cid=r.hash()
    if cid!=null:ignored.append(dict(source=n,kind='original texture identity in VT header; payload uses VT carrier',target=cid))
   for layer in range(4):
    cid=r.hash()
    if s<stacks:edge(n,'VTTexture',cid)
  if r.present():edge(n,'VTSurface',r.hash())
 for size in (4,4,16,16):
  if r.present():
   for _ in range(r.i()):r.string();r.read(size)
 if r.present():
  for _ in range(r.i()):
   prop=r.string()
   if r.present():
    cid=r.hash()
    if vt and prop in ('_BaseColorMap','_NormalMap','_MaskMap','_ControlMask','_EmissiveColorMap'):
     if cid!=null:ignored.append(dict(source=n,kind='VT-handled texture dictionary '+prop,target=cid))
    else:edge(n,'Texture '+prop,cid)
 if r.present():
  for _ in range(r.i()):r.string()
 assert r.f.tell()==len(b)
def midmembers(b):
 r=Reader(b);tile,levels,group,stacks,groups,entries=[r.i() for _ in range(6)];categories=[]
 for _ in range(stacks):
  for _ in range(r.i()):
   width,height,count,first,tiles=[r.i() for _ in range(5)];disabled=r.read(1)[0];r.i();categories.append((count,disabled))
 members=set()
 for count,disabled in categories:
  if disabled:continue
  for _ in range(count):
   members.add(r.hash());r.read(6)
   for _ in range(r.i()):members.add(r.hash())
   r.read(8*levels)
 return members
root='EuroArchBridgeShort_0bbb13d911fa932ef0c4799209aa6f79.Prefab'
pending=[root,'EuroArchBridgeLong_68a8ef687cdb38e58851950abd20148c.Prefab'];seen=set()
while pending:
 n=pending.pop(0)
 if n in seen:continue
 seen.add(n);b=z.read(n);nodes[n]=dict(cid=rev.get(n),bytes=len(b),sha256=hashlib.sha256(b).hexdigest(),source='mod:135754')
 if n.endswith('.Prefab'):
  text=b.decode('utf-8-sig')
  for kind,cid in re.findall(r'(CID:|UnityGUID:|assetdb://global/)([0-9a-f]{32})',text):edge(n,kind,cid)
 elif n.endswith('.Surface'):surface(n,b)
 for e in edges:
  if e['source']==n:
   if e['target'] in index:pending.append(index[e['target']])
   else:unresolved.append(e)
# Native implicit cache edges: include only caches containing this reached Surface identity.
for n in z.namelist():
 if not n.endswith('.MidMips'):continue
 members=midmembers(z.read(n));selected=[(p,rev[p]) for p in seen if p.endswith('.Surface') and rev[p] in members]
 if selected:
  b=z.read(n);nodes[n]=dict(cid=rev.get(n),bytes=len(b),sha256=hashlib.sha256(b).hexdigest(),source='mod:135754')
  for p,cid in selected:edge(p,'implicit MidMips membership',rev[n])
  nodes[n]['selectedSurfaceMembership']=[cid for p,cid in selected]
report=dict(roots=[root,'EuroArchBridgeLong_68a8ef687cdb38e58851950abd20148c.Prefab'],package=str(PACKAGE),packageSHA256=hashlib.sha256(PACKAGE.read_bytes()).hexdigest(),nodes=nodes,edges=edges,nonDependencyIdentities=ignored,unresolved=unresolved,deduplicatedKnownSources=['mod:135754'],packageDepsInformationalOnly=z.read('package.deps').decode('utf-8-sig'),evidenceLimit='Complete kit source inventory, not final generated graph. Prefab reference parsing, complete version1 Surface payload parsing, native MidMips membership. The external Unity category is not consumed by the generated recipe. No network access or game run.')
(OUT/'closure.json').write_text(json.dumps(report,indent=2),encoding='utf8')
print(json.dumps(dict(nodes=len(nodes),edges=len(edges),unresolved=unresolved,ignoredIdentities=len(ignored)),indent=2))

