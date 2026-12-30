"""Shapes for clothes: rings strung together (a body, a sleeve, a leg, a shoe), and flat things laid on top of them (lapels,
pockets, buttons). Everything returns corners and faces; faces look outwards. z is up, the front looks along -y, +x is the left.
"""
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree


def v(*a): return np.array(a, float)


def smooth(t):
    t = np.clip(t, 0, 1)
    return t * t * (3 - 2 * t)


def outline(n, a, front, back, square=2.3):
    """A ring seen from above, from the front round by the left: x, and y with the front negative."""
    th = np.arange(n) / n * 2 * np.pi
    s, c = np.sin(th), np.cos(th)
    x = a * np.sign(s) * np.abs(s) ** (2 / square)
    y = -np.where(c > 0, front, back) * np.sign(c) * np.abs(c) ** (2 / square)
    return x, y


def strung(rings, closed=True, caps=(False, False)):
    """Faces between rings of the same number of corners, going from the first ring to the last."""
    n = len(rings[0]); vs = np.concatenate(rings); fs = []
    for j in range(len(rings) - 1):
        for i in range(n if closed else n - 1):
            a, b = j * n + i, j * n + (i + 1) % n
            fs.append([a, b, b + n, a + n])
    if caps[0]: fs.append(list(range(n))[::-1])
    if caps[1]: fs.append([(len(rings) - 1) * n + i for i in range(n)])
    return vs, outward(vs, fs)


def outward(vs, fs):
    """Turns every face over if, taken together, they look inwards."""
    mid = vs.mean(0); k = 0.0
    for f in fs:
        p = vs[f]; c = p.mean(0)
        n = np.cross(p - c, np.roll(p, -1, 0) - c).sum(0)
        k += n @ (c - mid)
    return fs if k > 0 else [f[::-1] for f in fs]


# ---------------------------------------------------------------- the body

def trunk(rows, n=32, square=2.3, fold=None):
    """A torso, coat or skirt. rows: (height, half width, front, back, middle y), from the top down.
    fold(x, y, z) -> how much further out a corner stands."""
    rings = []
    for z, a, front, back, cy in rows:
        x, y = outline(n, a, front, back, square)
        if fold is not None:
            k = 1 + fold(x, y, np.full(n, z)) / np.maximum(np.hypot(x, y), 1e-6)
            x, y = x * k, y * k
        rings.append(np.stack([x, y + cy, np.full(n, z)], 1))
    return strung(rings)


def filled(rows, step):
    """More rows between the ones given, no further apart than step, on a smooth curve through them."""
    rows = np.array(rows, float)
    z = rows[:, 0]; out = []
    for i in range(len(rows) - 1):
        k = max(1, int(np.ceil(abs(z[i] - z[i + 1]) / step)))
        p0, p1, p2, p3 = rows[max(i - 1, 0)], rows[i], rows[i + 1], rows[min(i + 2, len(rows) - 1)]
        for t in np.arange(k) / k:
            q = 0.5 * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3)
            q[0] = p1[0] + (p2[0] - p1[0]) * t
            out.append(q)
    out.append(rows[-1])
    return out


def limb(path, radii, n=14, step=0.022, flat=1.0, fold=None, caps=(False, False)):
    """A sleeve or a trouser leg round a line of points. radii: (distance along, radius). Returns corners, faces, and how far along
    each corner is."""
    path = [np.array(p, float) for p in path]
    lens = [np.linalg.norm(b - a) for a, b in zip(path, path[1:])]
    total = sum(lens); first, last = radii[0][0], radii[-1][0]
    ss = np.linspace(first, last, max(2, int(round((last - first) / step)) + 1))

    def at(s):
        acc = 0.0
        for i, L in enumerate(lens):
            d = (path[i + 1] - path[i]) / L
            if s <= acc + L or i == len(lens) - 1: return path[i] + d * (s - acc), d
            acc += L

    rings, along = [], []
    for s in ss:
        c = sum(at(s + o)[0] for o in (-0.025, 0.0, 0.025)) / 3 if 0.03 < s < total - 0.03 else at(s)[0]
        d = sum(at(s + o)[1] for o in (-0.03, 0.0, 0.03)); d /= np.linalg.norm(d)
        u = np.cross(d, v(0, 1, 0)); u /= np.linalg.norm(u); w = np.cross(u, d)
        r = np.interp(s, [p[0] for p in radii], [p[1] for p in radii])
        th = np.arange(n) / n * 2 * np.pi
        k = r * (1 + (fold(s, th) if fold else 0))
        rings.append(c + np.outer(np.cos(th) * k, u) + np.outer(np.sin(th) * k * flat, w))
        along += [s] * n
    vs, fs = strung(rings, caps=caps)
    return vs, fs, np.array(along)


def shoe(x, k=1.0, sole=0.022, heel=0.0, n=14):
    """An upper and its sole, the ankle at y = 0.012. Returns (corners, faces) for each."""
    #      y       half width  top
    cut = [(0.072, 0.012, 0.050), (0.064, 0.031, 0.080), (0.035, 0.043, 0.098), (0.000, 0.047, 0.096), (-0.035, 0.046, 0.078),
           (-0.075, 0.047, 0.062), (-0.115, 0.050, 0.052), (-0.150, 0.045, 0.045), (-0.170, 0.033, 0.038), (-0.180, 0.012, 0.030)]
    upper, under = [], []
    for y, w, top in cut:
        th = np.arange(n) / n * 2 * np.pi
        rise = heel * smooth((y + 0.03) / 0.06)
        zc = sole * 0.8 + rise
        upper.append(np.stack([x + np.cos(th) * w * k, np.full(n, y * k + 0.012 * (1 - k)), zc + np.maximum(np.sin(th), -0.12) * (top * k - zc + rise)], 1))
        sw = w + 0.0035
        zz = np.where(np.sin(th) > 0, sole + rise, rise * smooth((y - 0.01) / 0.02))
        under.append(np.stack([x + np.sign(np.cos(th)) * np.abs(np.cos(th)) ** 0.5 * sw * k, np.full(n, (y * 1.022) * k + 0.012 * (1 - k)), zz], 1))
    return strung(upper, caps=(True, True)), strung(under, caps=(True, True))


# ---------------------------------------------------------------- what lies on top

class Surface:
    """Something to lay things on: seen from the front, or from behind."""

    def __init__(self, parts):
        vs, fs, base = [], [], 0
        for p, f in parts:
            vs += [tuple(x) for x in p]; fs += [[i + base for i in q] for q in f]; base += len(p)
        self.tree = BVHTree.FromPolygons(vs, fs)

    def depth(self, x, z, back=False):
        y0 = 1.0 if back else -1.0
        for _ in range(30):  # past its side: come in until there is something
            hit = self.tree.ray_cast(Vector((x, y0, z)), Vector((0, -y0, 0)))
            if hit[0] is not None: return x, hit[0].y
            if abs(x) < 0.01: break
            x *= 0.96
        return x, 0.1 if back else -0.1

    def top(self, x, y):
        """The height of what's there, seen from above."""
        hit = self.tree.ray_cast(Vector((x, y, 3.0)), Vector((0, 0, -1)))
        return None if hit[0] is None else hit[0].z

    def patch(self, fn, across, down, off=0.004, back=False, rim=0.0):
        """fn(u, v) gives (x, height). off: how far above. rim: turns its edges down this far, so that it has some thickness."""
        rows = []
        for j in range(down + 1):
            row = []
            for i in range(across + 1):
                x, z = fn(i / across, j / down)
                x, y = self.depth(x, z, back)
                row.append((x, y + (off if back else -off), z))
            rows.append(np.array(row))
        vs = np.concatenate(rows); n = across + 1; fs = []
        for j in range(down):
            for i in range(across):
                a = j * n + i
                fs.append([a, a + n, a + n + 1, a + 1])
        out = v(0, 1 if back else -1, 0)
        p = vs[fs[len(fs) // 2]]; c = p.mean(0)
        if np.cross(p - c, np.roll(p, -1, 0) - c).sum(0) @ out < 0: fs = [f[::-1] for f in fs]
        if rim:
            edge = list(range(n)) + [j * n + across for j in range(1, down + 1)] + [down * n + i for i in range(across - 1, -1, -1)] + [j * n for j in range(down - 1, 0, -1)]
            sunk = vs[edge] - out * rim
            base = len(vs); vs = np.concatenate([vs, sunk]); m = len(edge)
            used = {(f[k], f[(k + 1) % 4]) for f in fs for k in range(4)}
            for i in range(m):
                a, b = edge[i], edge[(i + 1) % m]; c2, d2 = base + i, base + (i + 1) % m
                fs.append([b, a, c2, d2] if (a, b) in used else [a, b, d2, c2])
        return vs, fs

    def stud(self, x, z, r=0.009, off=0.004, seg=8, back=False):
        """A button."""
        x, y = self.depth(x, z, back); s = 1 if back else -1
        ring = lambda rr, lift: [(x + np.cos(a) * rr, y + s * lift, z + np.sin(a) * rr) for a in np.arange(seg) / seg * 2 * np.pi]
        vs = np.array(ring(r, off) + ring(r * 0.95, off + 0.003) + ring(r * 0.55, off + 0.0048) + [(x, y + s * (off + 0.0042), z)])
        fs = []
        for j in range(2):
            for i in range(seg):
                a, b = j * seg + i, j * seg + (i + 1) % seg
                fs.append([a, a + seg, b + seg, b] if not back else [a, b, b + seg, a + seg])
        last = len(vs) - 1
        for i in range(seg):
            a, b = 2 * seg + i, 2 * seg + (i + 1) % seg
            fs.append([a, last, b] if not back else [a, b, last])
        return vs, fs


def collar(centre_y, z, r, high, out, gap, point=0.0, n=24, deep=0.93):
    """A turned-down collar round the neck, open at the front by gap (radians each way). Corners and faces."""
    rows = []
    a = np.linspace(gap, 2 * np.pi - gap, n)
    edge = np.clip(1 - np.minimum(a - gap, 2 * np.pi - gap - a) / 0.55, 0, 1)  # near the two ends
    s, c = np.sin(a), np.cos(a)
    behind = 0.5 - 0.5 * c
    for k, (grow, rise) in enumerate(((0.000, -0.004), (0.001, high * 0.75), (0.006, high), (0.013, high * 0.88), (out, -0.002), (out + 0.002, -0.009))):
        rr = r + grow
        lift = rise * (0.55 + 0.45 * behind) if rise > 0 else rise
        zz = z + lift + 0.016 * behind - 0.010 * (1 - behind)
        if k >= 4: rr = rr + point * edge; zz = zz - point * edge * 0.9
        rows.append(np.stack([rr * s, centre_y - rr * c * deep, np.broadcast_to(zz, a.shape).astype(float)], 1))
    return strung(rows, closed=False)


def band(rows, z, high, thick=0.005, n=32, square=2.3, lift=0.0):
    """A belt: round whatever `rows` (as for trunk) describe, at height z."""
    rows = np.array(rows, float)
    order = np.argsort(rows[:, 0])

    def at(zz, k): return np.interp(zz, rows[order, 0], rows[order, k])

    rings = []
    for dz, t in ((high / 2, 0.0), (high / 2 - 0.004, thick), (-high / 2 + 0.004, thick), (-high / 2, 0.0)):
        zz = z + dz
        x, y = outline(n, at(zz, 1) + t + lift, at(zz, 2) + t + lift, at(zz, 3) + t + lift, square)
        rings.append(np.stack([x, y + at(zz, 4), np.full(n, zz)], 1))
    return strung(rings)


def box(centre, size, bevel=0.0):
    """A block with its corners taken off a little."""
    c, s = np.array(centre, float), np.array(size, float) / 2
    b = min(bevel, s.min() * 0.8)
    x, y = [], []
    rings = []
    for dz, inset in ((-s[2], b), (-s[2] + b, 0), (s[2] - b, 0), (s[2], b)):
        a, d = s[0] - inset, s[1] - inset
        pts = [(a, -d + b), (a, d - b), (a - b, d), (-a + b, d), (-a, d - b), (-a, -d + b), (-a + b, -d), (a - b, -d)]
        rings.append(np.array([c + v(px, py, dz) for px, py in pts]))
    return strung(rings, caps=(True, True))


def tube(points, radii, n=8, caps=True):
    """A cord, a scarf, a strap."""
    points = [np.array(p, float) for p in points]; rings = []
    closed_path = np.linalg.norm(points[0] - points[-1]) < 1e-4
    for i, (p, r) in enumerate(zip(points, radii)):
        a, b = points[i - 1] if i else (points[-2] if closed_path else p), points[i + 1] if i + 1 < len(points) else (points[1] if closed_path else p)
        d = b - a; d /= np.linalg.norm(d)
        u = np.cross(d, v(0, 0, 1) if abs(d[2]) < 0.9 else v(1, 0, 0)); u /= np.linalg.norm(u); w = np.cross(d, u)
        th = np.arange(n) / n * 2 * np.pi
        rings.append(p + r * (np.outer(np.cos(th), u) + np.outer(np.sin(th), w)))
    return strung(rings, caps=(caps and not closed_path, caps and not closed_path))


def lathe(profile, centre, n=24, tilt=0.0, lean=0.0, squash=1.0):
    """A hat: profile as (radius, height) from the brim up."""
    c = np.array(centre, float); rings = []
    a = np.arange(n) / n * 2 * np.pi
    for r, z in profile:
        p = np.stack([np.cos(a) * r, np.sin(a) * r * squash, np.full(n, z)], 1)
        cy, sy = np.cos(tilt), np.sin(tilt); cx, sx = np.cos(lean), np.sin(lean)
        p = p @ np.array([[1, 0, 0], [0, cy, sy], [0, -sy, cy]]) @ np.array([[cx, 0, -sx], [0, 1, 0], [sx, 0, cx]])
        rings.append(p + c)
    return strung(rings)
