"""Decode every packaged native mip and produce bounded authoring previews."""
import argparse
import ctypes as ct
import hashlib
import json
from pathlib import Path
import struct
import sys
import numpy as np
from PIL import Image, ImageDraw

p=argparse.ArgumentParser(description=__doc__)
p.add_argument('report',type=Path);p.add_argument('materials',type=Path)
p.add_argument('plugin',type=Path);p.add_argument('decoder',type=Path);p.add_argument('output',type=Path)
a=p.parse_args();sys.path.insert(0,str(a.decoder));import texture2ddecoder
dll=ct.CDLL(str(a.plugin))
dll.decompress_calc_bound.argtypes=[ct.c_void_p,ct.c_int64,ct.c_int];dll.decompress_calc_bound.restype=ct.c_int64
dll.decompress_data.argtypes=[ct.c_void_p,ct.c_int64,ct.c_void_p,ct.c_int64,ct.c_int];dll.decompress_data.restype=ct.c_int64
a.output.mkdir(parents=True,exist_ok=True)
report=json.loads(a.report.read_text());rows=[];images=[]
for unit in report['units']:
    for channel in unit['channels']:
        path=a.materials/'Shared'/(channel['cid']+'.Texture');blob=path.read_bytes()
        ver,w,h,depth,mips,fmt,dim,filt,wrap,aniso,size=struct.unpack_from('<4H6Bi',blob)
        assert (ver,depth,dim)==(5,1,2) and fmt in (108,109)
        raw=blob[18:]
        if size>=0:
            assert len(raw)==size
            capacity=dll.decompress_calc_bound(raw,len(raw),0);assert capacity>0
            buf=ct.create_string_buffer(capacity)
            assert dll.decompress_data(raw,len(raw),buf,capacity,0)==capacity
            raw=buf.raw
        cursor=0;miprows=[]
        for mip in range(mips):
            mw,mh=max(1,w>>mip),max(1,h>>mip);count=((mw+3)//4)*((mh+3)//4)*16
            payload=raw[cursor:cursor+count];assert len(payload)==count
            pixels=texture2ddecoder.decode_bc7(payload,mw,mh)
            assert len(pixels)==mw*mh*4
            miprows.append(dict(level=mip,width=mw,height=mh,sha256=hashlib.sha256(payload).hexdigest()))
            if mip==0 and channel['name']=='_BaseColorMap':
                im=Image.frombytes('RGBA',(mw,mh),pixels,'raw','BGRA').transpose(Image.Transpose.FLIP_TOP_BOTTOM)
                im.thumbnail((480,300));images.append((unit['id'],im))
            cursor+=count
        assert cursor==len(raw)
        rows.append(dict(unit=unit['id'],channel=channel['name'],path=str(path),sha256=hashlib.sha256(blob).hexdigest(),mips=miprows))
canvas=Image.new('RGB',(960,3*330),(40,40,40));draw=ImageDraw.Draw(canvas)
for i,(name,im) in enumerate(images):
    x,y=(i%2)*480,(i//2)*330;draw.text((x+5,y+5),name,fill='white');canvas.paste(im,(x,y+25))
canvas.save(a.output/'unit-previews.png')
(a.output/'verification.json').write_text(json.dumps(dict(status='PASS_NATIVE_PAYLOAD_DECODE',textures=rows,
    limitation='Payload closure, mip completeness and bounded visual previews; not in-game acceptance or full anisotropic equivalence.'),indent=2))
print('PASS',len(rows),'native BC7 texture pyramids decoded completely')
