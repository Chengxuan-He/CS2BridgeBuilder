"""Author a bounded two-axis road asphalt from the original unpainted interior.

The period is authored, not a claim of exact periodicity in the finite atlas.
No structural source, selected-road geometry or original asset is modified.
"""
import argparse
import ctypes as ct
import json
import struct
import sys
from pathlib import Path

import numpy as np
from PIL import Image


from PrepareGrating import digest, cid_bytes, pyramid


def main():
    p = argparse.ArgumentParser(description=__doc__)
    for name in ('inputs', 'materials', 'plugin', 'decoder', 'output'):
        p.add_argument('--'+name, type=Path, required=True)
    a = p.parse_args()
    sys.path.insert(0, str(a.decoder))
    import texture2ddecoder
    dll = ct.CDLL(str(a.plugin))
    dll.decompress_calc_bound.argtypes = [ct.c_void_p, ct.c_int64, ct.c_int]
    dll.decompress_calc_bound.restype = ct.c_int64
    dll.decompress_data.argtypes = [ct.c_void_p, ct.c_int64, ct.c_void_p, ct.c_int64, ct.c_int]
    dll.decompress_data.restype = ct.c_int64
    dll.compress_calc_bound.argtypes = [ct.c_int64, ct.c_int]
    dll.compress_calc_bound.restype = ct.c_int64
    dll.compress_data.argtypes = [ct.c_void_p, ct.c_int64, ct.c_void_p, ct.c_int64, ct.c_int, ct.c_int]
    dll.compress_data.restype = ct.c_int64
    a.output.mkdir(parents=True, exist_ok=True)
    records = []
    def save(payload, folder, name=None):
        cid = digest(b'BridgeBuilder/ClarkStreet/PureAsphalt/1/'+payload)[:32]
        path = a.output/folder/(name or (cid+'.Texture'))
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(payload)
        Path(str(path)+'.cid').write_text(cid)
        return cid
    for lod in (0, 2):
        source = json.loads((a.inputs/f'LOD{lod}/native-channel-extraction.json').read_text())
        key = ('79b023c8f5518295cd67f3dd9005038ed5f3b9182f9fe974d6a9f575af901032' if lod == 0 else
            'd920395eacc238415bf5901fb41749079aa13c18c73e14e1ab2034e965b1858f')
        old = dict(key=key)
        surface = (a.materials/'RepeatUnits'/old['key']/'Repeat.Surface').read_bytes()
        sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'Lift05'))
        from MapSharedSampling import surface as read_surface
        previous_descriptor = read_surface(surface)
        rows = []
        divisor = 1 if lod == 0 else 8
        x, y, size = 2816//divisor, 2816//divisor, 256//divisor
        for channel in source['channels']:
            blob = Path(channel['path']).read_bytes()
            assert digest(blob) == channel['sha256']
            version, w, h, depth, mips, fmt, dim, filt, wrap, aniso, compressed = struct.unpack_from('<4H6Bi', blob)
            assert version == 5 and fmt in (108,109) and depth == 1
            raw = blob[18:]
            if compressed >= 0:
                n = dll.decompress_calc_bound(raw, len(raw), 0)
                buffer = ct.create_string_buffer(n)
                assert dll.decompress_data(raw, len(raw), buffer, n, 0) == n
                raw = buffer.raw
            base = np.asarray(Image.frombytes('RGBA', (w,h), texture2ddecoder.decode_bc7(raw[:((w+3)//4)*((h+3)//4)*16],w,h),'raw','BGRA'))
            donor = base[y:y+size,x:x+size].copy()
            name = channel['name']
            levels = pyramid(donor,name,fmt == 108,max(1,8//divisor))
            pixels = b''.join(level.tobytes() for level in levels)
            bound = dll.compress_calc_bound(len(pixels),0)
            packed = ct.create_string_buffer(bound)
            count = dll.compress_data(pixels,len(pixels),packed,bound,0,11)
            restored = ct.create_string_buffer(len(pixels))
            assert dll.decompress_data(packed,count,restored,len(pixels),0) == len(pixels) and restored.raw == pixels
            header = struct.pack('<4H6Bi',5,size,size,1,len(levels),4 if fmt == 108 else 8,2,2,0,aniso,count)
            cid = save(header+packed.raw[:count],'Shared')
            previous = previous_descriptor['textures'][name]
            assert surface.count(cid_bytes(previous)) == 1
            surface = surface.replace(cid_bytes(previous),cid_bytes(cid))
            Image.fromarray(levels[0]).save(a.output/f'LOD{lod}{name}.png')
            interior = levels[0][8//divisor:-max(1,8//divisor),8//divisor:-max(1,8//divisor)].astype(float)
            rows.append(dict(donor=[x,y,size,size], sourcePixelDensityPreserved=True,
                adjacentDifferenceXY=[float(abs(np.diff(interior[...,:3],axis=i)).mean()) for i in (1,0)],
                mipRgbaSha256=[digest(level.tobytes()) for level in levels], name=name,cid=cid,sourceSha256=digest(blob),sourceFormat=fmt,dimensions=size,
                mips=[list(v.shape[1::-1]) for v in levels],rgbaRoundTrip=True,
                seamMax=int(max(abs(levels[0][0].astype(int)-levels[0][-1]).max(),abs(levels[0][:,0].astype(int)-levels[0][:,-1]).max())),
                alphaRange=[int(levels[0][...,3].min()),int(levels[0][...,3].max())]))
        unchanged = read_surface(surface)
        unchanged['textures'] = previous_descriptor['textures']
        assert unchanged == previous_descriptor
        key = digest(surface)
        cid = save(surface,'RepeatUnits/'+key,'Repeat.Surface')
        records.append(dict(lod=lod,key=key,surfaceCid=cid,donor=[x,y,size,size],
            physicalSize=[256/1006*6.300048828125,256/1968*12.30859375],channels=rows,
            descriptorSource=old['key'],descriptorChanges='Five texture references only; native template, properties and keywords retained.'))
    (a.output/'authoring.json').write_text(json.dumps(dict(recipe='BridgeBuilder/ClarkStreet/PureAsphalt/1',
        authoredPeriod=True,geometryChanges=0,sourceAssetsChanged=False,units=records,
        limitations='Source-density authored asphalt repeat with paired boundary blending; native game rendering, motion and cold load not tested.'),indent=2))
    print(json.dumps([dict(lod=r['lod'],key=r['key'],physicalSize=r['physicalSize']) for r in records]))


if __name__ == '__main__':
    main()
