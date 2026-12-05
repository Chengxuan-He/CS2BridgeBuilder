"""Decode native Geometry and retain per-face UV Jacobians for density comparisons.

This is offline evidence, not a runtime part classifier. Singular values here are
UV units/metre unless explicit texture dimensions are supplied to jacobians().
Never describe this source inventory as an audit of generated bridge output.
"""
import argparse
import ctypes as ct
import hashlib
import json
from pathlib import Path
import struct
import numpy as np


def jacobians(positions, uv, faces, dimensions=(1, 1)):
    p = positions[faces].astype(np.float64)
    q = uv[faces, :2].astype(np.float64) * np.asarray(dimensions)
    e = p[:, 1] - p[:, 0]
    f = p[:, 2] - p[:, 0]
    length = np.linalg.norm(e, axis=1)
    area2 = np.linalg.norm(np.cross(e, f), axis=1)
    valid = (length > 0) & (area2 > 0)
    valid &= np.isfinite(p).all(axis=(1, 2)) & np.isfinite(q).all(axis=(1, 2))
    ids = np.flatnonzero(valid)
    x = np.sum(e[ids] * f[ids], axis=1) / length[ids]
    y = area2[ids] / length[ids]
    j = np.empty((len(ids), 2, 2))
    j[:, :, 0] = (q[ids, 1] - q[ids, 0]) / length[ids, None]
    j[:, :, 1] = ((q[ids, 2] - q[ids, 0]) - j[:, :, 0] * x[:, None]) / y[:, None]
    return ids, j


class NativeGeometry:
    def __init__(self, plugin):
        self.dll = ct.CDLL(str(plugin))
        for name, args, result in (
            ('decompress_calc_bound', [ct.c_void_p, ct.c_int64, ct.c_int], ct.c_int64),
            ('decompress_data', [ct.c_void_p, ct.c_int64, ct.c_void_p, ct.c_int64, ct.c_int], ct.c_int64),
            ('decompress_meshopt_vertex_attribute', [ct.c_void_p, ct.c_int64, ct.c_int, ct.c_int, ct.c_void_p], ct.c_int),
            ('decompress_meshopt_index_buffer', [ct.c_void_p, ct.c_int64, ct.c_int, ct.c_int, ct.c_void_p], ct.c_int)):
            fn = getattr(self.dll, name)
            fn.argtypes, fn.restype = args, result

    def read(self, path, include_colors=False):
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
                if attribute != 0 and not 4 <= attribute <= 11 and attribute != 13 and not (attribute == 3 and include_colors):
                    offset += size
                    continue
                fmt = (h[0] >> (attribute * 4)) & 15
                dim = ((h[1] >> (attribute * 2)) & 3) + 1
                if attribute == 3 and fmt == 2:
                    mesh['color_bytes'] = np.frombuffer(block(size, h[18], dim), dtype='u1').reshape(-1, dim)
                    continue
                if attribute == 13 and fmt == 10:
                    mesh['bone_indices'] = np.frombuffer(block(size, h[18], 4), dtype='<u4').reshape(-1,1)
                    continue
                if fmt not in (0, 1):
                    raise ValueError(f'Unmeasured coordinate format {fmt} at channel {attribute}: {path}')
                dtype = np.dtype('<f4' if fmt == 0 else '<f2')
                mesh['positions' if attribute == 0 else 'color' if attribute == 3 else f'uv{attribute - 4}'] = np.frombuffer(
                    block(size, h[18], dtype.itemsize * dim), dtype=dtype).reshape(-1, dim)
        return meshes

