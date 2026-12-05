"""Measured 22-bay Hollow assembly aligned to the original Pitt hanger stations.

End cells retain the original terminal halves. Nine internal two-bay cells reuse the
central source cell. Necessary interface cuts retain source triangle barycentrics.
"""
import argparse,json
from pathlib import Path
import numpy as np
from ArchedTrussCheck import read
from ArchedTruss import write

def clip(poly,axis,value,above):
 out=[]
 for a,b in zip(poly,poly[1:]+poly[:1]):
  da=a[0][axis]-value;db=b[0][axis]-value
  ina=da>=-1e-10 if above else da<=1e-10
  inb=db>=-1e-10 if above else db<=1e-10
  if ina:out.append(a)
  if ina!=inb:
   t=da/(da-db);pos=a[0]+t*(b[0]-a[0]);pos[axis]=value
   out.append((pos,a[1]+t*(b[1]-a[1])))
 return out

def main():
 ap=argparse.ArgumentParser(description=__doc__);ap.add_argument('numbers',type=Path);ap.add_argument('measurements',type=Path);ap.add_argument('output',type=Path);a=ap.parse_args();a.output.mkdir(parents=True,exist_ok=True)
 arch=json.loads(a.measurements.read_text())
 centers=sorted((p['min'][2]+p['max'][2])/2 for p in arch['parts'] if p['min'][0]>0 and abs(p['min'][1]-21.0556640625)<.01)
 end=(arch['parts'][3]['min'][2]+arch['parts'][3]['max'][2])/2
 stations=np.array([-end]+centers+[end]);assert len(stations)==23
 records=[]
 for lod in range(3):
  def d(k):return read(a.numbers/'ArchedTrussHollow'/f'Types_ArchedTrussHollow_{lod}_{k}.bin')
  org=d('Origins').reshape(-1,3).astype('f8');faces=d('Corners').reshape(-1,3);ids=d('SourceVertices');coef=d('Displacement');vertical=d('VerticalFrames').reshape(-1,3)
  origins=[];coeff=[];frames=[];grads=[];source=[];weights=[];corners=[];sourcefaces=[]
  for cell in range(11):
   sn=np.array([-28.5,-21.375,-14.25]) if cell==0 else np.array([14.25,21.375,28.5]) if cell==10 else np.array([-7.125,0,7.125])
   tn=stations[2*cell:2*cell+3]
   lo=sn[0]-.25 if cell==0 else sn[0];hi=sn[-1]+.25 if cell==10 else sn[-1]
   knots=np.unique(np.r_[lo,hi,sn-.25,sn+.25]);knots=knots[(knots>=lo)&(knots<=hi)]
   def zmap(z):
    for s,t in zip(sn,tn):
     if abs(z-s)<=.25000001:return t+z-s
    j=np.searchsorted(sn,z)-1;j=max(0,min(1,j));s0=sn[j]+.25;s1=sn[j+1]-.25;t0=tn[j]+.25;t1=tn[j+1]-.25
    return t0+(z-s0)*(t1-t0)/(s1-s0)
   for fi,face in enumerate(faces):
    q=org[face]
    if q[:,2].max()<lo or q[:,2].min()>hi:continue
    for low,high in zip(knots[:-1],knots[1:]):
     if q[:,2].max()<low or q[:,2].min()>high:continue
     # A source face lying on an interface belongs to exactly one interval/cell.
     if np.ptp(q[:,2])<1e-9 and abs(q[0,2]-high)<1e-9 and (high!=hi or cell!=10):continue
     poly=[(q[i].copy(),np.eye(3)[i]) for i in range(3)]
     poly=clip(poly,2,low,True)
     if len(poly)<3:continue
     poly=clip(poly,2,high,False)
     if len(poly)<3:continue
     scale=(zmap(high)-zmap(low))/(high-low)
     matrix=np.eye(3);matrix[1]+=vertical[face[0]];matrix[2,2]=scale
     for j in range(1,len(poly)-1):
      tri=[poly[0],poly[j],poly[j+1]];points=np.array([p[0] for p in tri]);bary=np.array([p[1] for p in tri])
      if np.linalg.norm(np.cross(points[1]-points[0],points[2]-points[0]))<1e-9:continue
      points[:,2]=[zmap(z) for z in points[:,2]]
      c=bary@coef[face];edges=points[1:]-points[0]
      grad=np.linalg.lstsq(edges,c[1:]-c[0],rcond=None)[0] if np.ptp(c)>1e-12 else np.zeros(3)
      start=len(origins);origins.extend(points);coeff.extend(c);grads.extend([grad]*3);frames.extend([matrix]*3)
      source.extend([ids[face]]*3);weights.extend(bary);corners.append([start,start+1,start+2]);sourcefaces.append(fi)
  prefix=f'Types_ArchedTrussDouble_Straight_{lod}_';g=np.array(grads)
  for name,values in [('Origins',origins),('Displacement',coeff),('Frames',g[:,0]),('ShearY',g[:,1]),('ShearZ',g[:,2]),('Transform',frames),('Weights',weights)]:write(a.output/(prefix+name+'.bin'),floats=values)
  for name,values in [('SourceTriangles',source),('Corners',corners),('SourceFaces',sourcefaces)]:write(a.output/(prefix+name+'.bin'),ints=values)
  v=np.array(origins,dtype='f4');records.append(dict(lod=lod,triangles=len(corners),vertices=len(origins),bounds=[v.min(0).tolist(),v.max(0).tolist()],cells=11,bays=22))
 p=read(a.numbers/'ArchedTrussHollow/Types_ArchedTrussHollow_Parameters.bin');p[2]=read(a.numbers/'ArchedTruss/Types_ArchedTruss_Parameters.bin')[2]
 write(a.output/'Types_ArchedTrussDouble_Straight_Parameters.bin',floats=p)
 write(a.output/'Types_ArchedTrussDouble_Stations.bin',floats=stations)
 (a.output/'measurement.json').write_text(json.dumps(dict(stations=stations.tolist(),sourcePitch=7.125,parts=records),indent=2));print(json.dumps(records))

if __name__=='__main__':main()
