"""Author a bounded two-axis road grating from the original unpainted interior.

The period is authored, not a claim of exact periodicity in the finite atlas.
No structural source, selected-road geometry or original asset is modified.
"""
import argparse
import ctypes as ct
import hashlib
import json
import struct
import sys
from pathlib import Path

import numpy as np
from PIL import Image


def digest(data):
    return hashlib.sha256(data).hexdigest()


def cid_bytes(cid):
    return bytes(int(cid[i:i+2][::-1], 16) for i in range(0, 32, 2))


def pyramid(pixels, name, srgb, border):
    value = pixels.astype(np.float32) / 255
    if srgb:
        rgb = value[..., :3]
        value[..., :3] = np.where(rgb <= .04045, rgb / 12.92, ((rgb + .055) / 1.055) ** 2.4)
    if name == '_NormalMap':
        xy = np.stack((value[..., 0] * value[..., 3], value[..., 1]), -1) * 2 - 1
        value[..., :3] = np.concatenate((xy, np.sqrt(np.maximum(0, 1-(xy*xy).sum(-1)))[..., None]), -1)
    for axis in (0, 1):
        original = value.copy()
        for i in range(border):
            a, b = [slice(None)] * 3, [slice(None)] * 3
            a[axis], b[axis] = i, value.shape[axis]-1-i
            weight = .5 * (1-i/border)
            value[tuple(a)] = original[tuple(a)]*(1-weight)+original[tuple(b)]*weight
            value[tuple(b)] = original[tuple(b)]*(1-weight)+original[tuple(a)]*weight
    result = []
    while True:
        encoded = value.copy()
        if name == '_NormalMap':
            n = encoded[..., :3]
            n /= np.maximum(np.linalg.norm(n, axis=-1)[..., None], 1e-12)
            x, y = (n[..., 0]*.5+.5).copy(), (n[..., 1]*.5+.5).copy()
            encoded[..., 0], encoded[..., 1], encoded[..., 2], encoded[..., 3] = 1, y, y, x
        elif srgb:
            rgb = encoded[..., :3]
            encoded[..., :3] = np.where(rgb <= .0031308, rgb*12.92, 1.055*np.maximum(rgb, 0)**(1/2.4)-.055)
        result.append(np.clip(np.rint(encoded*255), 0, 255).astype(np.uint8))
        h, w = value.shape[:2]
        if h == w == 1:
            return result
        size = (max(1, w//2), max(1, h//2))
        value = np.stack([np.asarray(Image.fromarray(value[..., c], mode='F').resize(size, Image.Resampling.BOX)) for c in range(4)], -1)


def main():
    p = argparse.ArgumentParser(description=__doc__)
    for name in ('inputs', 'materials', 'source-report', 'plugin', 'decoder', 'output'):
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
    report = json.loads(a.source_report.read_text())
    records = []
    def save(payload, folder, name=None):
        cid = digest(b'BridgeBuilder/ClarkStreet/PureGrating/1/'+payload)[:32]
        path = a.output/folder/(name or (cid+'.Texture'))
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(payload)
        Path(str(path)+'.cid').write_text(cid)
        return cid
    for lod in (0, 2):
        source = json.loads((a.inputs/f'LOD{lod}/native-channel-extraction.json').read_text())
        old = next(u for u in report['units'] if u['id'] == f'ClarkStreet/grating-LOD{lod}')
        surface = (a.materials/'RepeatUnits'/old['key']/'Repeat.Surface').read_bytes()
        rows = []
        divisor = 1 if lod == 0 else 8
        x, y, size = 256//divisor, 2688//divisor, 512//divisor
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
            previous = next(c for c in old['channels'] if c['name'] == name)['cid']
            assert surface.count(cid_bytes(previous)) == 1
            surface = surface.replace(cid_bytes(previous),cid_bytes(cid))
            Image.fromarray(levels[0]).save(a.output/f'LOD{lod}{name}.png')
            rows.append(dict(name=name,cid=cid,sourceSha256=digest(blob),sourceFormat=fmt,dimensions=size,
                mips=[list(v.shape[1::-1]) for v in levels],rgbaRoundTrip=True,
                seamMax=int(max(abs(levels[0][0].astype(int)-levels[0][-1]).max(),abs(levels[0][:,0].astype(int)-levels[0][:,-1]).max())),
                alphaRange=[int(levels[0][...,3].min()),int(levels[0][...,3].max())]))
        key = digest(surface)
        cid = save(surface,'RepeatUnits/'+key,'Repeat.Surface')
        records.append(dict(lod=lod,key=key,surfaceCid=cid,donor=[x,y,size,size],
            physicalSize=[512/2595.890625*6.300048828125,512/1648*4],channels=rows,
            descriptorSource=old['key'],descriptorChanges='Five texture references only; native template, properties and keywords retained.'))
    (a.output/'authoring.json').write_text(json.dumps(dict(recipe='BridgeBuilder/ClarkStreet/PureGrating/1',
        authoredPeriod=True,geometryChanges=0,sourceAssetsChanged=False,units=records,
        limitations='Source-density authored road repeat with paired boundary blending; native game rendering, motion and cold load not tested.'),indent=2))
    print(json.dumps([dict(lod=r['lod'],key=r['key'],physicalSize=r['physicalSize']) for r in records]))


if __name__ == '__main__':
    main()
