"""Extract Clark Street's complete authored BC7 mips into an isolated authoring root.

No filtering, recompression, color conversion or generated mip chain is used.
Full source atlases are authoring inputs only and must not be packaged as units.
"""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import zipfile


def digest(data):
    return hashlib.sha256(data).hexdigest()


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('archive', type=Path)
    p.add_argument('game_data', type=Path)
    p.add_argument('output', type=Path)
    p.add_argument('--lod', type=int, choices=(0,1,2), default=0)
    a = p.parse_args()
    repo = Path(__file__).resolve().parents[3]
    spec = importlib.util.spec_from_file_location('native_vt', repo/'tools/PrepareRepeatUnits/ExtractVtSources.py')
    native = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(native)
    a.output.mkdir(parents=True, exist_ok=True)
    with zipfile.ZipFile(a.archive) as source:
        index = {source.read(n).decode('utf-8-sig').strip():n[:-4]
                 for n in source.namelist() if n.endswith('.cid')}
        surface_cid = ('d5aa8e216938fd6cecdaf550bc4e851b','7c74f73e77749204f03b2e2e173aa843','e6fec7888fe4b238720d937662946820')[a.lod]
        raw = source.read(index[surface_cid])
        descriptor = a.output/(surface_cid+'.Surface')
        descriptor.write_bytes(raw)
        mid_root = a.output/'mid-cache'
        mid_archive = mid_root/'Content/Clark/MidMips.cok'
        mid_archive.parent.mkdir(parents=True, exist_ok=True)
        with zipfile.ZipFile(mid_archive,'w',compression=zipfile.ZIP_STORED) as mid:
            for name in source.namelist():
                if name.endswith('.MidMips') or name.endswith('.MidMips.cid'):
                    mid.writestr(name,source.read(name))
        decoder = native.Decoder(a.game_data)
        decoder.mid = native.MidCache(mid_root)
        channels = []
        for channel,name in enumerate(('_BaseColorMap','_NormalMap','_MaskMap','_ControlMask','_EmissiveColorMap')):
            stack,layer = (0,channel) if channel<4 else (1,0)
            offset = 83+stack*136+layer*16
            backing = native.cid(raw[offset:offset+16])
            kind = 'VTTexture'
            if backing=='0'*32:
                assert raw[283]==255
                backing = native.cid(raw[284:300])
                kind = 'VTSurface'
            assert backing in index and index[backing].endswith('.'+kind)
            payload = source.read(index[backing])
            # The shared adapter's property-name fallback only lists stack zero;
            # stack/layer explicitly identify emissive, without changing bytes.
            adapter_name = name if stack==0 else '_BaseColorMap'
            full,evidence = decoder.recover({'kind':kind,'name':adapter_name,'layer':layer,'stack':stack},payload,surface_cid)
            target = a.output/(digest(full)+'.Texture')
            target.write_bytes(full)
            channels.append({'name':name,'path':str(target.resolve()),'sha256':digest(full),
                             'sourceCid':backing,'sourceEntry':index[backing],
                             'sourceSha256':digest(payload),**evidence})
        report = {'status':'PASS','purpose':'authoring-input-only',
                  'sourcePackage':str(a.archive),'packageSha256':digest(a.archive.read_bytes()),
                  'sourceCid':surface_cid,'lod':a.lod,'descriptor':{'path':str(descriptor.resolve()),'sha256':digest(raw)},
                  'channels':channels}
        (a.output/'native-channel-extraction.json').write_text(json.dumps(report,indent=2))
        print(json.dumps({'status':report['status'],'channels':len(channels),'mips':[c['mips'] for c in channels]}))


if __name__ == '__main__':
    main()
