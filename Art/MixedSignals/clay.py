"""Shapes from formulas: every one says, for any spot, how far it is from the surface. Soft edges come by themselves.

A thing is a list of parts. Each has one paint and is turned into triangles by itself, so that colours meet in a sharp line.
"""
import os, sys
import numpy as np
from skimage import measure
import fast_simplification, trimesh

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Pushover'))
from mesh import Mesh, paint, save, load, rgb, grid

A = lambda *v: np.array(v, float)
size = lambda p: np.sqrt((p * p).sum(-1))


def ball(c, r): c = A(*c); return lambda p: size(p - c) - r


def egg(c, r):
    c, r = A(*c), A(*r)
    def f(p):
        q = p - c; a = size(q / r); b = size(q / (r * r)); return a * (a - 1) / np.maximum(b, 1e-9)
    return f


def stick(a, b, r, s=None):
    """From a to b, r thick there and s here."""
    a, b = A(*a), A(*b); s = r if s is None else s; d = b - a
    def f(p):
        t = np.clip(((p - a) @ d) / (d @ d), 0, 1); return size(p - a - t[..., None] * d) - (r + (s - r) * t)
    return f


def path(points, r, s=None):
    n = len(points) - 1; s = r if s is None else s
    return either(*[stick(points[i], points[i + 1], r + (s - r) * i / n, r + (s - r) * (i + 1) / n) for i in range(n)])


def box(c, h, r=0.02):
    c, h = A(*c), A(*h) - r
    def f(p):
        q = np.abs(p - c) - h; return size(np.maximum(q, 0)) + np.minimum(q.max(-1), 0) - r
    return f


def can(c, r, h, axis=1, e=0.012, top=None):
    """A round thing, h to either side of c. top: how wide it is at the upper end, if not as wide."""
    c = A(*c)
    def f(p):
        q = p - c; y = q[..., axis]; o = [k for k in range(3) if k != axis]
        far = np.hypot(q[..., o[0]], q[..., o[1]]); wide = r if top is None else r + (top - r) * np.clip(y / (2 * h) + 0.5, 0, 1)
        a, b = far - wide + e, np.abs(y) - h + e
        return np.minimum(np.maximum(a, b), 0) + np.hypot(np.maximum(a, 0), np.maximum(b, 0)) - e
    return f


def ring(c, R, r, axis=1):
    c = A(*c)
    def f(p):
        q = p - c; o = [k for k in range(3) if k != axis]
        return np.hypot(np.hypot(q[..., o[0]], q[..., o[1]]) - R, q[..., axis]) - r
    return f


def flat2(points, u, v):
    """How far (u, v) is from the edge of a polygon; less than nothing inside."""
    P = np.array(points, float); d = np.full(u.shape, 1e9); s = np.ones(u.shape); n = len(P)
    for i in range(n):
        a, b = P[i], P[i - 1]; e = b - a; wu, wv = u - a[0], v - a[1]
        t = np.clip((wu * e[0] + wv * e[1]) / (e @ e), 0, 1); d = np.minimum(d, (wu - e[0] * t) ** 2 + (wv - e[1] * t) ** 2)
        c1, c2, c3 = v >= a[1], v < b[1], e[0] * wv > e[1] * wu
        s = np.where((c1 & c2 & c3) | (~c1 & ~c2 & ~c3), -s, s)
    return s * np.sqrt(d)


def cutout(points, y, h, r=0.02, puff=0.0):
    """A flat shape that lies on the table: points are (x, z). puff: how much fatter it is in the middle."""
    def f(p):
        d = flat2(points, p[..., 0], p[..., 2]) + r; hh = h + puff * np.clip(-d / 0.09, 0, 1) ** 0.5; e = np.abs(p[..., 1] - y) - hh + r
        return np.minimum(np.maximum(d, e), 0) + np.hypot(np.maximum(d, 0), np.maximum(e, 0)) - r
    return f


def either(*f):
    def g(p):
        d = f[0](p)
        for o in f[1:]: d = np.minimum(d, o(p))
        return d
    return g


def melt(k, *f):
    """All of them, run into each other."""
    def g(p):
        d = f[0](p)
        for o in f[1:]:
            e = o(p); h = np.maximum(k - np.abs(d - e), 0) / k; d = np.minimum(d, e) - h * h * k * 0.25
        return d
    return g


def but(f, *g):
    def h(p):
        d = f(p)
        for o in g: d = np.maximum(d, -o(p))
        return d
    return h


def both(*f): return lambda p: np.max([g(p) for g in f], 0)
def fat(f, by): return lambda p: f(p) - by


def turned(f, axis, deg, about=(0, 0, 0)):
    a = np.radians(deg); c, s = np.cos(a), np.sin(a); i, j = [(1, 2), (2, 0), (0, 1)][axis]; m = np.eye(3); m[i, i] = m[j, j] = c; m[i, j] = -s; m[j, i] = s; o = A(*about)
    return lambda p: f((p - o) @ m + o)


def moved(f, *by): by = A(*by); return lambda p: f(p - by)


def triangles(f, step=0.008, most=1500, reach=0.62):
    """The surface of f, with as few triangles as will do."""
    n = 32; a = np.linspace(-reach, reach, n); P = np.stack(np.meshgrid(a, a, a, indexing='ij'), -1); near = np.abs(f(P)) < (a[1] - a[0]) * 1.8
    if not near.any(): raise ValueError('nothing there')
    w = np.argwhere(near); lo, hi = a[w.min(0)] - 0.03, a[w.max(0)] + 0.03
    if most <= 160: step = min(step, 0.005)
    while True:
        ax = [np.arange(lo[k], hi[k] + step, step) for k in range(3)]; d = f(np.stack(np.meshgrid(*ax, indexing='ij'), -1).astype(np.float32))
        if d.min() < 0 < d.max(): break
        step *= 0.6  # it is thinner than that
        if step < 0.0015: raise ValueError('nothing there')
    v, t, _, _ = measure.marching_cubes(d, 0.0, spacing=(step,) * 3); v = v + lo
    if len(t) > most: v, t = fast_simplification.simplify(v.astype(np.float32), t.astype(np.int32), 1 - most / len(t))
    e = 0.004; g = np.stack([f(v + A(*(e if k == i else 0 for k in range(3)))) - f(v - A(*(e if k == i else 0 for k in range(3)))) for i in range(3)], -1)
    return v, g / np.maximum(size(g), 1e-9)[:, None], t


def model(parts, floor=True):
    """parts: (formula, paint, how many triangles). Everything ends up standing on the ground, in the middle."""
    m = Mesh()
    for f, mat, *most in parts:
        v, n, t = triangles(f, 0.006, int((most[0] if most else 1200) * 2.2)); m.add(v, n, t, mat)
    d = list(m.done())
    if floor:
        lo, hi = d[0].min(0), d[0].max(0); d[0] = d[0] - np.array([(lo[0] + hi[0]) / 2, lo[1], (lo[2] + hi[2]) / 2], np.float32)
    d[2][:, 3] = openness(d[0], d[1], d[5])
    return tuple(d)


def openness(at, way, tris, rays=72, reach=0.35, least=0.25):
    """How much light gets to each corner."""
    t = trimesh.Trimesh(at, tris, process=False); rng = np.random.default_rng(1); d = rng.normal(size=(rays, 3)); d /= size(d)[:, None]; hid = np.zeros(len(at)); all_ = np.zeros(len(at))
    for k in d:
        way2 = np.where((way @ k)[:, None] < 0, -k, k); w = np.abs(way @ k)
        i, r, p = t.ray.intersects_location(at + way * 0.004, way2, multiple_hits=False)
        far = size(i - at[r]) if len(i) else np.zeros(0)
        hid[r] += w[r] * np.clip(1 - far / reach, 0, 1); all_ += w
    return np.clip(1 - (1 - least) * hid / all_ * 1.15, 0, 1)
