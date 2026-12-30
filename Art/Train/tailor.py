"""What the two gunslingers are dressed with (gunman.py): cloth and leather cut from the skin round some shapes, lines drawn on them,
and the skirts of their coats, as the game makes those (TrainCoat.cs)."""
from base import *


def clip(verts, faces, f):
    """The part of a mesh where f >= 0, with a clean edge."""
    val = [f(v) for v in verts]; new, out, faces2 = {}, [], []
    def corner(i):
        if i not in new: new[i] = len(out); out.append(Vector(verts[i]))
        return new[i]
    def cut(i, j):
        k = (min(i, j), max(i, j))
        if k not in new: t = val[i] / (val[i] - val[j]); new[k] = len(out); out.append(Vector(verts[i]).lerp(Vector(verts[j]), t))
        return new[k]
    for q in faces:
        p = []
        for a, b in zip(q, list(q[1:]) + [q[0]]):
            if val[a] >= 0: p.append(corner(a))
            if (val[a] >= 0) != (val[b] >= 0): p.append(cut(a, b))
        p = [a for a, b in zip(p, p[1:] + p[:1]) if a != b]
        if len(p) > 2: faces2.append(p)
    return out, faces2


def shell(m, shapes, keep, mat, col, thick=0.007, voxel=0.0125, smooth=4, faces=None, trim=None):
    """A piece of cloth or leather: the skin over some shapes, cut out where keep(v) >= 0, with an edge that has a thickness.
    trim: a line along that edge (how thick, material, colour)."""
    me = kit.melt(shapes, voxel, smooth, faces)
    vs, fs = clip([v.co.copy() for v in me.vertices], [list(p.vertices) for p in me.polygons], keep)
    bpy.data.meshes.remove(me)
    if not fs: return
    bm = bmesh.new(); bv = [bm.verts.new(v) for v in vs]
    for q in fs:
        try: bm.faces.new([bv[i] for i in q])
        except ValueError: pass
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0012); bmesh.ops.dissolve_degenerate(bm, dist=1e-5, edges=bm.edges)
    bm.normal_update()
    rim = [e for e in bm.edges if len(e.link_faces) == 1]; inner = {}
    for e in rim:
        for v in e.verts:
            if v not in inner: inner[v] = (v.co - v.normal * thick)
    inner = {v: bm.verts.new(p) for v, p in inner.items()}
    for e in rim:
        a, b = e.verts
        try: bm.faces.new((b, a, inner[a], inner[b]))
        except ValueError: pass
    if trim:  # a line along the edge
        way = {}
        for e in rim:
            a, b = e.verts; way.setdefault(a, []).append(b); way.setdefault(b, []).append(a)
        left = set(way); w, tm, tc = trim
        while left:
            a = next((v for v in left if len(way[v]) == 1), None) or next(iter(left)); loop = [a]; left.discard(a)
            while True:
                n = next((v for v in way[loop[-1]] if v in left), None)
                if n is None: break
                loop.append(n); left.discard(n)
            if len(loop) < 12: continue
            closed = loop[0] in way[loop[-1]]; p = np.array([(v.co + v.normal * 0.0012)[:] for v in loop])
            for _ in range(3): q = (np.roll(p, 1, 0) + p * 2 + np.roll(p, -1, 0)) / 4; p = q if closed else np.vstack([p[:1], q[1:-1], p[-1:]])
            pts = [Vector(v) for v in p[::2]] + ([Vector(p[0])] if closed else [])
            m.tube(pts, w, tm, tc, seg=5)
    m.add(bm, mat, col, smooth=55)


def tree(m, *keys):
    vs, fs = [], []
    for k, b in m.bins.items():
        if keys and k[1] not in keys: continue
        n = len(vs); vs += b['v']; fs += [[i + n for i in f] for f in b['f']]
    return BVHTree.FromPolygons([Vector(v) for v in vs], fs)


def stroke(m, on, pts, wide, mat, col, out=0.0008, taper=True, n=5, way=None):
    """A line drawn on a surface: a crease, a seam. way: from which side it is put on; else the nearest spot will do."""
    pts = [Vector(p) for p in pts]; path, _ = kit.spline(pts, [1] * len(pts), n) if len(pts) > 2 else ([pts[0].lerp(pts[1], i / 6) for i in range(7)], 0)
    q = []
    for p in path:
        hit = on.ray_cast(p - Vector(way) * 0.5, Vector(way)) if way else on.find_nearest(p)
        if hit[0] is not None: q.append(hit[0] + hit[1] * out)
    if len(q) < 3: return
    k = len(q) - 1
    m.tube(q, [wide * (0.25 + 0.75 * math.sin(math.pi * (0.12 + 0.76 * i / k))) if taper else wide for i in range(k + 1)], mat, col, seg=5)


def ramp(x, xs, ys): return float(np.interp(x, xs, ys))


def skirts(knots):
    """What TrainCoat.Sew makes of the points it lets swing: finer cloth in pleats, with a thickness. knots: 2 skirts x 9 down x 6 across, any axes."""
    def blend(n, k):
        w = np.zeros(((n - 1) * k + 1, n))
        for i in range(len(w)):
            c = min(i // k, n - 2); t = i / k - c
            for j, q in zip(range(c - 1, c + 3), (t * (-1 + t * (2 - t)) / 2, 1 + t * t * (3 * t - 5) / 2, t * (1 + t * (4 - 3 * t)) / 2, t * t * (t - 1) / 2)):
                if j < 0: w[i, 0] += 2 * q; w[i, 1] -= q
                elif j >= n: w[i, n - 1] += 2 * q; w[i, n - 2] -= q
                else: w[i, j] += q
        return w
    def flat(p): n = np.cross(np.gradient(p, axis=1), np.gradient(p, axis=0)); return n / np.maximum(np.linalg.norm(n, axis=2, keepdims=True), 1e-9)
    verts, faces = [], []
    for g in np.asarray(knots, float).reshape(2, 9, 6, 3):
        p = np.einsum('ri,cj,ijk->rck', blend(9, 4), blend(6, 4), g); R, C = p.shape[:2]
        p = p + flat(p) * (0.016 * np.sin(np.linspace(0, 1, C)[None, :, None] * math.pi * 4 + 0.4) * np.linspace(0, 1, R)[:, None, None] ** 1.2); n = flat(p)
        a = np.arange(R * C).reshape(R, C) + sum(map(len, verts)); b = a + R * C; verts += [(p + n * 0.006).reshape(-1, 3), (p - n * 0.006).reshape(-1, 3)]
        for q in (a, b): faces += np.stack([q[:-1, :-1], q[:-1, 1:], q[1:, 1:], q[1:, :-1]], 2).reshape(-1, 4).tolist()
        for q, o in ((a[-1], b[-1]), (a[:, 0], b[:, 0]), (a[:, -1], b[:, -1])): faces += np.stack([q[:-1], q[1:], o[1:], o[:-1]], 1).tolist()
    return np.vstack(verts), faces
