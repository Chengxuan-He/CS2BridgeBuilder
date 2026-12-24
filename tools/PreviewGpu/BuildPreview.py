"""Build the mod-owned D3D11 preview compute bundle offline with UnityPy and FXC."""
import ctypes as C
import hashlib
import json
from copy import deepcopy
from pathlib import Path
import UnityPy

here = Path(__file__).resolve().parent
assets = here.parents[1] / "assets"
source = (here / "PreviewResolve.compute").read_bytes()
smaa = here / "Smaa"
source = source.replace(b'#include "Smaa/SMAA.hlsl"', (smaa / "SMAA.hlsl").read_bytes())
compiler = C.WinDLL("d3dcompiler_47.dll").D3DCompile
compiler.restype = C.c_long
ptr = C.c_void_p
compiler.argtypes = [ptr, C.c_size_t, C.c_char_p, ptr, ptr, C.c_char_p, C.c_char_p,
                     C.c_uint, C.c_uint, C.POINTER(ptr), C.POINTER(ptr)]


def consume(handle):
    if not handle:
        return b""
    table = C.cast(handle, C.POINTER(C.POINTER(ptr))).contents
    try:
        addr = C.WINFUNCTYPE(ptr, ptr)(table[3])(handle)
        length = C.WINFUNCTYPE(C.c_size_t, ptr)(table[4])(handle)
        return C.string_at(addr, length)
    finally:
        C.WINFUNCTYPE(C.c_ulong, ptr)(table[2])(handle)


def compile_kernel(name, preset):
    program = (f"#define SMAA_PRESET_{preset.upper()}\n".encode() if preset else b"") + source
    code, err = ptr(), ptr()
    hr = compiler(program, len(program), b"PreviewResolve.compute", None, None,
                  name.encode(), b"cs_5_0", 1 << 15, 0, C.byref(code), C.byref(err))
    message, data = consume(err), consume(code)
    if hr < 0:
        raise RuntimeError(message.decode())
    return data


def slot(name, index):
    return dict(name=name, generatedName="", bindPoint=index, samplerBindPoint=-1, texDimension=2)


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


# Preserve the project's Unity 2022.3 compute serialization schema, replacing all
# kernels, shader bindings, constants, payloads, and bundle identities together.
env = UnityPy.load(str(assets / "bridgebake"))
shader = next(x for x in env.objects if x.type.name == "ComputeShader")
tree = shader.read_typetree()
tree["m_Name"] = "PreviewResolve"
variant, = tree["variants"]
seed = variant["kernels"][0]
variant.update(kernels=[], constantBuffers=[])
kernels = [("Resolve", "", [("Coverage", 1)]), ("Blend", "", [("BlendMap", 4)]),
           ("Scale", "", []), ("Navigator", "", [])]
for preset in ("Low", "Medium", "High", "Ultra"):
    kernels.append(("Edges", preset, []))
    kernels.append(("Weights", preset, [("Area", 2), ("Search", 3)]))
for name, preset, extra in kernels:
    kernel = deepcopy(seed)
    kernel["name"] = name + preset
    data, = kernel["uniqueVariants"]
    inputs = [slot("Input", 0)] + [slot(key, index) for key, index in extra]
    if name in ("Weights", "Blend", "Scale"):
        inputs[0]["samplerBindPoint"] = 0
    output = slot("Output", 0)
    data.update(cbVariantIndices=[], cbs=[], textures=inputs, outBuffers=[output],
                code=list(compile_kernel(name, preset)), threadGroupSize=[8, 8, 1])
    variant["kernels"].append(kernel)
shader.save_typetree(tree)
obj = next(x for x in env.objects if x.type.name == "AssetBundle")
meta = obj.read_typetree()
meta.update(m_Name="preview.bundle", m_AssetBundleName="preview.bundle",
            m_Container=[("assets/previewresolve.compute", meta["m_Container"][0][1])])
obj.save_typetree(meta)
bundle = env.file
bundle.files["CAB-" + hashlib.sha256(source).hexdigest()[:32]] = bundle.files.pop(next(iter(bundle.files)))
payload = bundle.save(packer="none")
cold = UnityPy.load(payload)
assert next(x for x in cold.objects if x.type.name == "ComputeShader").read_typetree() == tree
out = assets / "preview.bundle"
out.write_bytes(payload)
inputs = [Path(__file__), here / "PreviewResolve.compute", assets / "bridgebake", out,
          smaa / "SMAA.hlsl", smaa / "Area.bin", smaa / "Search.bin", smaa / "LICENSE.txt"]
(assets / "preview.bundle.json").write_text(json.dumps(
    {p.relative_to(assets.parent).as_posix(): digest(p) for p in inputs}, indent=2) + "\n")
print("Verified D3D11 preview bundle", len(payload))
