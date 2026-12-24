"""Offline D3D11 replay of the deployed shader bytecode. No game or Unity editor required."""
import ctypes as C
import struct
from pathlib import Path
import UnityPy

P, U, H = C.c_void_p, C.c_uint, C.c_long
device, context = P(), P()
objects = []


def check(hr):
    if hr < 0:
        raise OSError(f"D3D11 HRESULT 0x{hr & 0xffffffff:08x}")


def method(obj, index, result, *args):
    table = C.cast(obj, C.POINTER(C.POINTER(P))).contents
    return C.WINFUNCTYPE(result, P, *args)(table[index])


def create(index, *args):
    obj = P()
    check(method(device, index, H, *([P] * (len(args)+1)))(device, *args, C.byref(obj)))
    objects.append(obj)
    return obj


def texture(w, h, fmt, flags, payload=None):
    desc = (U * 11)(w, h, 1, 1, fmt, 1, 0, 0 if flags else 3, flags, 0 if flags else 0x20000, 0)
    initial = None
    if payload:
        data = C.create_string_buffer(payload)
        initial = (P * 2)(C.addressof(data), len(payload)//h)
    return create(5, desc, initial)


def replay():
    env = UnityPy.load(str(Path(__file__).resolve().parents[2] / 'assets/preview.bundle'))
    tree = next(x for x in env.objects if x.type.name == 'ComputeShader').read_typetree()
    programs = {}
    for kernel in tree['variants'][0]['kernels']:
        record, = kernel['uniqueVariants']
        code = bytes(record['code'])
        programs[kernel['name']] = create(18, code, len(code), None), record
    w, h = 35, 17
    lut = Path(__file__).parent / 'Smaa'
    sampler = create(23, (U * 13)(0x14, 3, 3, 3, 0, 1, 1))
    hdr = b''.join(struct.pack('<4f', 2457.6 if y < 8 else 0, 0 if y < 8 else 2457.6, -1, 1)
                   for y in range(h) for x in range(w))
    mask = b''.join(bytes([0,0,0,128 if x == 33 else 255 if x > y//2+3 else 0])
                    for y in range(h) for x in range(w))
    inputs = dict(Input=create(7,texture(w,h,2,8,hdr),None),
                  Coverage=create(7,texture(w,h,28,8,mask),None),
                  Area=create(7,texture(160,560,49,8,(lut/'Area.bin').read_bytes()),None),
                  Search=create(7,texture(64,16,61,8,(lut/'Search.bin').read_bytes()),None))
    srv = method(context,67,None,U,U,P)
    uav = method(context,68,None,U,U,P,P)

    def dispatch(name, source, width=w, height=h):
        target = texture(width,height,28,136)
        output = create(8,target,None)
        shader, record = programs[name]
        bindings = dict(inputs, Input=source)
        method(context,69,None,P,P,U)(context,shader,None,0)
        for slot in record['textures']:
            srv(context,slot['bindPoint'],1,C.byref(bindings[slot['name']]))
            if slot['samplerBindPoint'] >= 0:
                method(context,70,None,U,U,P)(context,slot['samplerBindPoint'],1,C.byref(sampler))
        out, = record['outBuffers']
        uav(context,out['bindPoint'],1,C.byref(output),None)
        method(context,41,None,U,U,U)(context,(width+7)//8,(height+7)//8,1)
        uav(context,0,1,(P*1)(),None)
        srv(context,0,5,(P*5)())
        return target

    def pixels(target, width=w, height=h):
        staging = texture(width,height,28,0)
        method(context,47,None,P,P)(context,staging,target)
        mapped = (P*2)()
        check(method(context,14,H,P,U,U,U,P)(context,staging,0,1,0,mapped))
        try:
            return [[tuple(C.string_at(mapped[0]+y*(mapped[1]&0xffffffff)+4*x,4))
                     for x in range(width)] for y in range(height)]
        finally:
            method(context,15,None,P,U)(context,staging,0)

    def model(q, hover, axes=False):
        pose = struct.pack('<8f', *q, *hover, 0)
        source = create(7,texture(2,1,2,8,pose),None)
        rows = pixels(dispatch('Navigator', source, 156,292),156,292)
        return rows[:156] if axes else rows[156:]

    identity = (0,0,0,1)
    arrows = model(identity,(0,0,0),True)
    colors = {pixel for row in arrows for pixel in row if pixel[3]}
    assert len(colors)==3, "shaft and head must share a single unlit color per axis"
    assert arrows[78][138] == arrows[78][110] and arrows[78][138][0]==255
    assert arrows[138][78] == arrows[110][78] and arrows[138][78][1]==255
    assert arrows[77][77][2]==255
    assert arrows[78][54][3]==0 and arrows[54][78][3]==0
    assert model(identity,(1,0,0),True) == arrows
    r = 2**-.5
    shapes = set()
    for q in [identity,(0,1,0,0),(0,r,0,r),(0,-r,0,r),(r,0,0,r),(-r,0,0,r)]:
        face = model(q,(0,0,0))
        ink = [(x,y) for y,row in enumerate(face) for x,p in enumerate(row) if p[0]>210]
        assert len(ink)>100
        for coords,center in zip(zip(*ink),(77.5,67.5)):
            assert abs((min(coords)+max(coords))/2-center)<=1
        assert any(125<p[0]<210 for row in face[50:86] for p in row[60:96]), "missing antialiasing"
        shapes.add(tuple(ink))
    assert len(shapes)==6
    print("PASS six centered face glyphs and depth-tested 3D axis arrows")
    front = model(identity,(0,0,-1))
    assert front[0][0] == (0,0,0,0)
    highlight = (20,194,255,255)
    assert front[68][93] == highlight and front[67][78] == (255,255,255,255)
    assert front[68][108] != highlight
    assert model(identity,(1,0,-1))[68][108] == highlight
    assert model(identity,(1,1,-1))[95][105] == highlight
    assert model((0,1,0,0),(0,0,1))[68][93] == highlight
    print("PASS navigator solid, transparent margin, rotation and face/edge/corner highlight")

    raw = dispatch('Resolve', inputs['Input'])
    plain = pixels(raw)
    assert plain[0][0] == (0,0,0,0) and plain[0][30] == (188,0,0,255)
    assert plain[16][33] == (0,94,0,128)
    color = create(7,raw,None)
    for preset in ("Low", "Medium", "High", "Ultra"):
        edges = dispatch('Edges' + preset, color)
        weights = dispatch('Weights' + preset, create(7,edges,None))
        inputs['BlendMap'] = create(7,weights,None)
        aa = dispatch('Blend', color)
        smooth = pixels(aa)
        assert any(0 < row[x][3] < 255 for row in smooth for x in range(15)), "no silhouette AA"
        assert smooth[0][0] == plain[0][0] and smooth[16][30] == plain[16][30]
        assert all(max(pixel[:3]) <= pixel[3] for row in smooth for pixel in row)
    for source in (raw, aa):
        enlarged = pixels(dispatch('Scale',create(7,source,None),69,33),69,33)
        assert enlarged[0][0] == (0,0,0,0) and enlarged[32][60] == (0,188,0,255)
    print("PASS D3D11 hardware: SMAA Low/Medium/High/Ultra, bypass, scaling, transparency, orientation and partial groups")


check(C.WinDLL('d3d11.dll').D3D11CreateDevice(None,1,None,0,None,0,7,C.byref(device),None,C.byref(context)))
objects.extend([device,context])
try:
    replay()
finally:
    for obj in reversed(objects):
        method(obj,2,U)(obj)
