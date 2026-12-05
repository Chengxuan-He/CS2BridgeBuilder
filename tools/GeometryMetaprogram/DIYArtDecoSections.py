"""Offline measured plane sections; no runtime geometry discovery."""
import collections
import numpy as np


def plane_section(vertices, faces, plane):
    edges = set()
    points = {}
    for fi, face in enumerate(faces):
        q = vertices[face].astype('f8')
        hits = []
        for i in range(3):
            j = (i + 1) % 3
            if (q[i, 0] < plane < q[j, 0]) or (q[j, 0] < plane < q[i, 0]):
                t = (plane - q[i, 0]) / (q[j, 0] - q[i, 0])
                w = np.eye(3)[i] * (1 - t) + np.eye(3)[j] * t
                hits.append(w)
            if q[i, 0] == plane:
                hits.append(np.eye(3)[i])
        ids = []
        for w in hits:
            p = w @ q
            key = tuple(np.round(p[1:], 5))
            points[key] = (p, float(w @ np.sign(q[:, 2])))
            if key not in ids:
                ids.append(key)
        if len(ids) == 2:
            edges.add(tuple(sorted(ids)))
    graph = collections.defaultdict(set)
    for a, b in edges:
        graph[a].add(b)
        graph[b].add(a)
    assert all(len(x) == 2 for x in graph.values()), 'Source section is not closed'
    loops = []
    remaining = set(edges)
    while remaining:
        start, current = min(remaining)
        remaining.remove(tuple(sorted((start, current))))
        loop = [start, current]
        while current != start:
            nex = next(x for x in sorted(graph[current]) if tuple(sorted((current, x))) in remaining)
            remaining.remove(tuple(sorted((current, nex))))
            current = nex
            loop.append(current)
        loops.append([points[x] for x in loop[:-1]])
    return loops


def triangulate_section(loop):
    p = np.array([x[0][1:] for x in loop])
    area = np.sum(p[:, 0] * np.roll(p[:, 1], -1) - p[:, 1] * np.roll(p[:, 0], -1))
    indices = list(range(len(p))) if area > 0 else list(reversed(range(len(p))))
    result = []
    cross = lambda a, b: a[0] * b[1] - a[1] * b[0]
    while len(indices) > 3:
        removed = False
        for k, b in enumerate(indices):
            a, c = indices[k - 1], indices[(k + 1) % len(indices)]
            determinant = cross(p[b] - p[a], p[c] - p[a])
            if abs(determinant) < 1e-10:
                indices.pop(k)
                removed = True
                break
            if determinant < 0:
                continue
            contained = False
            for d in indices:
                if d in (a, b, c):
                    continue
                s = cross(p[d] - p[a], p[c] - p[a]) / determinant
                t = cross(p[b] - p[a], p[d] - p[a]) / determinant
                if s > -1e-10 and t > -1e-10 and s + t < 1 + 1e-10:
                    contained = True
                    break
            if not contained:
                result.append((a, b, c))
                indices.pop(k)
                removed = True
                break
        assert removed, 'Measured section cannot be triangulated without changing its outline'
    result.append(tuple(indices))
    return result


def rotation_between(a, b):
    a = a / np.linalg.norm(a)
    b = b / np.linalg.norm(b)
    v = np.cross(a, b)
    c = float(a @ b)
    if c < -1 + 1e-10:
        axis = np.cross(a, [1., 0., 0.])
        if np.linalg.norm(axis) < 1e-6:
            axis = np.cross(a, [0., 1., 0.])
        axis /= np.linalg.norm(axis)
        return 2 * np.outer(axis, axis) - np.eye(3)
    skew = np.array([[0., -v[2], v[1]], [v[2], 0., -v[0]], [-v[1], v[0], 0.]])
    return np.eye(3) + skew + skew @ skew / (1 + c)


def section_distance(first, second):
    """Maximum boundary-to-boundary distance, independent of collinear samples."""
    def directed(a, b):
        p = np.array([x[0][1:] for x in a])
        q = np.array([x[0][1:] for x in b])
        d = np.roll(q, -1, axis=0) - q
        dd = (d * d).sum(1)
        result = 0.
        for point in p:
            t = np.clip(((point - q) * d).sum(1) / dd, 0, 1)
            result = max(result, float(np.linalg.norm(point - q - t[:, None] * d, axis=1).min()))
        return result
    return max(directed(first, second), directed(second, first))


def projection_donor(vertices, faces, donors, points, axes):
    """Choose the physical source patch that covers the new section triangle."""
    def score(item):
        area, fi = item
        q = vertices[faces[fi]][:, axes].astype('f8')
        bary = np.linalg.solve(np.vstack([q.T, np.ones(3)]),
                               np.vstack([points[:, axes].T, np.ones(3)])).T
        outside = float(np.maximum(-bary, 0).sum())
        return outside, -area, fi
    return min(donors, key=score)[1]


def uncovered_section(poly, covering_triangles, axes):
    """Retain only a joining section not already closed by the opposing half."""
    remaining = [np.asarray(poly, dtype='f8')]
    cross = lambda a, b: a[0] * b[1] - a[1] * b[0]
    for triangle in covering_triangles:
        q = np.asarray(triangle)[:, axes]
        if cross(q[1] - q[0], q[2] - q[0]) < 0:
            q = q[[0, 2, 1]]
        next_remaining = []
        for polygon in remaining:
            p = polygon[:, axes]
            if np.any(p.max(0) < q.min(0) - 1e-9) or np.any(q.max(0) < p.min(0) - 1e-9):
                next_remaining.append(polygon)
                continue
            inside = polygon
            for a, b in zip(q, np.roll(q, -1, axis=0)):
                kept, outside = [], []
                if len(inside) < 3:
                    break
                for u, v in zip(inside, np.roll(inside, -1, axis=0)):
                    du = cross(b - a, u[axes] - a)
                    dv = cross(b - a, v[axes] - a)
                    iu, iv = du >= -1e-10, dv >= -1e-10
                    (kept if iu else outside).append(u)
                    if iu != iv:
                        hit = u + (v - u) * (du / (du - dv))
                        kept.append(hit)
                        outside.append(hit)
                if len(outside) >= 3:
                    next_remaining.append(np.asarray(outside))
                inside = np.asarray(kept)
        remaining = next_remaining
        if not remaining:
            break
    return remaining


def radial_profile_points(polygon, centre, angles):
    """Measured star-shaped column outline sampled at its actual corner rays."""
    polygon = np.asarray(polygon)
    result = []
    for angle in angles:
        direction = np.array([np.cos(angle), np.sin(angle)])
        hits = []
        for a, b in zip(polygon, np.roll(polygon, -1, axis=0)):
            matrix = np.stack([direction, a - b], axis=1)
            if abs(np.linalg.det(matrix)) < 1e-12:
                continue
            t, u = np.linalg.solve(matrix, a - centre)
            if t >= -1e-8 and -1e-8 <= u <= 1 + 1e-8:
                hits.append(t)
        assert hits, 'Measured column section is not star-shaped about its source centre'
        result.append(centre + min(hits) * direction)
    return np.asarray(result)
