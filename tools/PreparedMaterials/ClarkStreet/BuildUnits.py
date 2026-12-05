"""Compose legacy grating/walkway charts from original native mips.

Fixed asphalt is authored by PrepareAsphalt.py from a two-dimensional unpainted
donor. Do not restore the former single-column stripe replacement: it destroys
transverse grain variation and produces stretched bands in the road surface.
"""
import argparse
import hashlib
import json
import math
from pathlib import Path

p = argparse.ArgumentParser(description=__doc__)
p.add_argument('inputs', type=Path)
p.add_argument('output', type=Path)
a = p.parse_args()
a.output.mkdir(parents=True, exist_ok=True)
units = []
for lod in (0, 2):
    evidence = a.inputs / f'LOD{lod}' / 'native-channel-extraction.json'
    source = json.loads(evidence.read_text())
    for kind, bounds, physical in (
        ('grating', [.003444671630859375, .59375, .63720703125, .99609375], [6.300048828125, 4]),
        ('walkway', [.135009765625, .431884765625, .2349853515625, .58935546875], [2.89990234375, 4.57])):
        unit = dict(id=f'ClarkStreet/{kind}-LOD{lod}', sourceCid=source['sourceCid'],
            sourceDigest=source['descriptor']['sha256'], min=bounds[:2], max=bounds[2:],
            physicalSize=physical, repeatAxes='V', sourceGradientSampling=False,
            evidence=dict(path=str(evidence.resolve()), sha256=hashlib.sha256(evidence.read_bytes()).hexdigest()),
            descriptor=source['descriptor'], channels=[dict(name=c['name'], cid=c['sourceCid'],
                path=c['path'], sha256=c['sha256'], encoding='BC7') for c in source['channels']])
        if kind == 'grating':
            rules = []
            native_size = 4096 if lod == 0 else 512
            for mip in range(int(math.log2(native_size)) + 1):
                scale = 4096 / max(1, native_size >> mip)
                size = max(1, native_size >> mip)
                masks = []
                columns = ((29, 82, 100), (1214, 1315, 1100), (2533, 2589, 2500))
                low, high = (2432,4080)
                for left, right, donor in columns:
                    # Integer-mip bilinear support includes one adjacent source
                    # texel. The finite guard samples Vmax exactly, so its last
                    # source texel must be inside the half-open mask as well.
                    rect = [math.floor(left/scale)-1, math.floor(low/scale)-1, math.ceil(right/scale)+1, math.ceil(high/scale)+1]
                    rect = [max(0,min(size,value)) for value in rect]
                    donor_x = math.floor(donor/scale)
                    masks.append(dict(sourceTexelRectHalfOpen=rect, sourceUvRect=[v/size for v in rect],
                                      donorSourceTexelX=donor_x, donorSourceUvX=(donor_x+.5)/size))
                rules.append(dict(sourceMip=mip, width=size, height=size, masks=masks))
            recipe = a.output / f'{kind}-paint-LOD{lod}.json'
            recipe.write_text(json.dumps(dict(sourceCid=source['sourceCid'], sourceMipRules=rules,
                operation='Replace measured yellow/white road stripe samples with same-chart unpainted grating columns, preserve source V; Control unchanged.',
                limitation='Authoring composition, not reconstruction of unknown hidden texels; full filtered output verification remains required.'), indent=2))
            unit.update(paintMipRules=rules, paintEvidence=dict(path=str(recipe.resolve()), sha256=hashlib.sha256(recipe.read_bytes()).hexdigest()))
        units.append(unit)
(a.output/'manifest.json').write_text(json.dumps(dict(recipe='BridgeBuilder/RepeatUnits/3', style='ClarkStreet', units=units), indent=2))
