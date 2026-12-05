"""Offline native Artdeco geometry/normal decoding for measured joining caps."""
import ctypes as ct
import struct
import numpy as np

class ArtdecoNativeGeometry:
    def __init__(self, plugin):
        self.dll = ct.CDLL(str(plugin))
        for name, args, result in (
            ('decompress_calc_bound', [ct.c_void_p, ct.c_int64, ct.c_int], ct.c_int64),
            ('decompress_data', [ct.c_void_p, ct.c_int64, ct.c_void_p, ct.c_int64, ct.c_int], ct.c_int64),
            ('decompress_meshopt_vertex_attribute', [ct.c_void_p, ct.c_int64, ct.c_int, ct.c_int, ct.c_void_p], ct.c_int),
            ('decompress_meshopt_index_buffer', [ct.c_void_p, ct.c_int64, ct.c_int, ct.c_int, ct.c_void_p], ct.c_int)):
            fn = getattr(self.dll, name)
            fn.argtypes, fn.restype = args, result

    def read(self, path, include_colors=False, include_bones=False):
        raw = path.read_bytes()
        version, count, flags = struct.unpack_from('<HII', raw)
        if version != 1:
            raise ValueError(f'Unsupported Geometry version {version}: {path}')
        headers = [struct.unpack_from('<QI14i5I', raw, 10 + i * 88) for i in range(count)]
        offset = 10 + count * 88 + sum(h[-1] * 40 for h in headers)

        def block(size, elements, stride, indices=False):
            nonlocal offset
            data = raw[offset:offset + size]
            offset += size
            if flags & 2:
                capacity = self.dll.decompress_calc_bound(data, len(data), 0)
                if capacity <= 0:
                    raise ValueError('Invalid native compression length')
                buffer = ct.create_string_buffer(capacity)
                if self.dll.decompress_data(data, len(data), buffer, capacity, 0) != capacity:
                    raise ValueError('Native decompression length mismatch')
                data = buffer.raw
            if flags & 1:
                buffer = ct.create_string_buffer(elements * stride)
                decode = self.dll.decompress_meshopt_index_buffer if indices else self.dll.decompress_meshopt_vertex_attribute
                if decode(data, len(data), elements, stride, buffer) != 0:
                    raise ValueError('Native meshopt decoding failed')
                data = buffer.raw
            if len(data) != elements * stride:
                raise ValueError('Native attribute length mismatch')
            return data

        meshes = [{} for _ in headers]
        for mesh, h in zip(meshes, headers):
            stride = 4 if h[17] & 1 else 2
            mesh['faces'] = np.frombuffer(block(h[16], h[19], stride, True),
                                          dtype='<u4' if stride == 4 else '<u2').reshape(-1, 3)
        for attribute in range(14):
            for mesh, h in zip(meshes, headers):
                size = h[2 + attribute]
                if not size:
                    continue
                if attribute not in (0,1) and not 4 <= attribute <= 11 and not (attribute == 3 and include_colors) and not (attribute == 13 and include_bones):
                    offset += size
                    continue
                fmt = (h[0] >> (attribute * 4)) & 15
                dim = ((h[1] >> (attribute * 2)) & 3) + 1
                if attribute == 1:
                    assert fmt == 5 and dim == 2, 'Measured Artdeco normal format changed'
                    packed = block(size, h[18], 4)
                    normals = np.zeros((h[18], 3), dtype='f4')
                    decode = self.dll.math_array_oct16_to_fp32normals
                    decode.argtypes = [ct.c_void_p, ct.c_int64, ct.c_void_p]
                    decode.restype = None
                    decode(packed, h[18], normals.ctypes.data)
                    mesh['normals'] = normals
                    continue
                if attribute == 3 and fmt == 2:
                    mesh['color_bytes'] = np.frombuffer(block(size, h[18], dim), dtype='u1').reshape(-1, dim)
                    continue
                if attribute == 13 and fmt == 10:
                    mesh['bone_indices'] = np.frombuffer(block(size, h[18], 4 * dim), dtype='<u4').reshape(-1, dim)
                    continue
                if fmt not in (0, 1):
                    raise ValueError(f'Unmeasured coordinate format {fmt} at channel {attribute}: {path}')
                dtype = np.dtype('<f4' if fmt == 0 else '<f2')
                mesh['positions' if attribute == 0 else 'color' if attribute == 3 else f'uv{attribute - 4}'] = np.frombuffer(
                    block(size, h[18], dtype.itemsize * dim), dtype=dtype).reshape(-1, dim)
        return meshes

