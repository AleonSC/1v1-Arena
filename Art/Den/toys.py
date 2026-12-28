"""What there is to play with in the bedroom: the slot-car sets, their cars, and the two virtual pets.

    python3 export.py Toys        -> Toys.fbx
    python3 toys.py [NAME ...]    a look at some of them, into work/

The tracks follow tracks.json, which SlotCars.cs writes (see README.md): the cars run in the slots that are modelled here. A track lies on z = 0 with its middle
at the origin; what's at (x, z) on the plan is at (-x, -z) here, as everywhere. Parts: one for each set, CarA and CarB (nose along -y, on their wheels), and for
each pet its shell and its Screen, which the game draws on.
"""
import random
from base import *
from props import rounded
from furniture import SIZE, CHROME, ORANGE, smooth_grid

TRACKS = json.load(open(os.path.join(HERE, 'tracks.json')))
WIDE_, LANE, THICK = 0.13, 0.031, 0.012  # Course in SlotCars.cs
ROAD, RAIL, TRUSS = '#1d1e21', '#f07a1c', '#8f949a'


class Way:
    """A closed way round. at(i, side, up): so far to its left, and so high over the road."""
    def __init__(self, spots):
        self.n = len(spots); self.p = [Vector((-x, -z, 0)) for x, z, _, _ in spots]; self.up = [u for _, _, u, _ in spots]; self.bend = [b for _, _, _, b in spots]
        self.way = [(self.p[(i + 1) % self.n] - self.p[i - 1]).normalized() for i in range(self.n)]; self.step = (self.p[1] - self.p[0]).length
    def left(self, i): w = self.way[i % self.n]; return Vector((-w.y, w.x, 0))
    def at(self, i, side=0.0, up=0.0): k = i % self.n; return self.p[k] + self.left(k) * side + Vector((0, 0, self.up[k] + THICK + up))
    def pose(self, i, side=0.0, up=0.0):
        """Its own axes there: x along the road, y to the left."""
        w = self.way[i % self.n]; return Matrix.Translation(self.at(i, side, up)) @ Matrix.Rotation(math.atan2(w.y, w.x), 4, 'Z')


def ribbon(m, w, profile, mat, col, i0=0, i1=None, every=1, smooth=50):
    """A profile (to the left, how high) from bottom to top or right to left, pulled along the way. Its front is on the profile's left... or it's turned round."""
    round_ = i1 is None; ks = list(range(i0, (w.n if round_ else i1 + 1), every)); bm = bmesh.new(); rows = [[bm.verts.new(w.at(k, s, u)) for s, u in profile] for k in ks]
    if not round_ and ks[-1] != i1: rows.append([bm.verts.new(w.at(i1, s, u)) for s, u in profile])
    for a, b in zip(rows, rows[1:] + (rows[:1] if round_ else [])):
        for j in range(len(profile) - 1): bm.faces.new((a[j], b[j], b[j + 1], a[j + 1]))
    m.add(bm, mat, col, smooth=smooth)


def flat(m, w, s0, s1, up, mat, col, i0=0, i1=None, every=1): ribbon(m, w, [(s1, up), (s0, up)][::-1], mat, col, i0, i1, every)


def runs(w, test, least=6):
    """From which step to which something holds."""
    on = [bool(test(i)) for i in range(w.n)]; out = []
    if all(on): return [(0, w.n)]
    first = next(i for i in range(w.n) if not on[i]); start = None
    for k in range(first, first + w.n + 1):
        if on[k % w.n] and k < first + w.n: start = k if start is None else start
        elif start is not None:
            if k - start >= least: out.append((start, k - 1))
            start = None
    return out


def road(m, w):
    h = WIDE_ / 2
    ribbon(m, w, [(-h, -THICK), (-h, -0.0015), (-h + 0.0015, 0), (h - 0.0015, 0), (h, -0.0015), (h, -THICK)], 'Plastic', ROAD)
    if max(w.up) > 0: flat(m, w, h, -h, -THICK, 'Plastic', ROAD)
    for s in (-1, 1):
        a, b = sorted((s * (h - 0.0095), s * (h - 0.0060))); flat(m, w, a, b, 0.0006, 'Paint', '#f4f4ef', every=2)
        c = s * LANE; flat(m, w, c - 0.0042, c - 0.0016, 0.0007, 'Steel', '#d5d8da', every=2); flat(m, w, c + 0.0016, c + 0.0042, 0.0007, 'Steel', '#d5d8da', every=2); flat(m, w, c - 0.0016, c + 0.0016, 0.0005, 'Paint', '#050506', every=2)
    for i in range(0, w.n - 4, 9): flat(m, w, -0.0014, 0.0014, 0.0006, 'Paint', '#f4f4ef', i, i + 4)
    # It comes in pieces, with a clip on each side where two meet.
    n = round(w.n / 17)
    for k in range(n):
        i = round(k * w.n / n); keep, m.place = m.place, m.place @ w.pose(i)
        m.box((0, 0, 0.0002), (0.0011, WIDE_ - 0.001, 0.0009), 'Paint', '#060607')
        for s in (-1, 1): m.box((0, s * (h - 0.001), -0.006), (0.016, 0.0045, 0.0075), 'Plastic', '#2b2c30', bevel=0.001, seg=1)
        m.place = keep


def rails(m, w):
    """Orange ones, on the outside of every curve."""
    for i0, i1, s in [(*r, s) for s in (-1, 1) for r in runs(w, lambda i: w.bend[i] * s > 0.5)]:
        d = s * (WIDE_ / 2 + 0.0035); a, b = i0 - 2, i1 + 2
        ribbon(m, w, [(d - 0.0014, 0.010), (d - 0.0014, 0.0225), (d + 0.0014, 0.0225), (d + 0.0014, 0.010), (d - 0.0014, 0.010)], 'Plastic', RAIL, a, b, 2); ribbon(m, w, [(d - 0.0022, 0.0205), (d - 0.0022, 0.0242), (d + 0.0022, 0.0242), (d + 0.0022, 0.0205), (d - 0.0022, 0.0205)], 'Plastic', shade(RAIL, 1.06), a, b, 2)
        for k in range(a, b + 1, 6):
            keep, m.place = m.place, m.place @ w.pose(k, d); m.box((0, s * 0.0006, 0.004), (0.0048, 0.0042, 0.036), 'Plastic', shade(RAIL, 0.92), bevel=0.001, seg=1); m.box((0, -s * 0.0035, -THICK - 0.0004), (0.0085, 0.010, 0.0018), 'Plastic', shade(RAIL, 0.92)) if w.up[k % w.n] > 0.01 else None; m.place = keep


def bridge(m, w):
    """Grey girders on both sides of what's up high, and posts under it, clipped to its edges."""
    h = WIDE_ / 2
    for i0, i1 in runs(w, lambda i: w.up[i] > 0.040):
        for s in (-1, 1):
            d = s * (h + 0.004); top, low = 0.030, -0.010; n = max(2, round((i1 - i0) / 4)); at_ = lambda k, u: w.at(i0 + round(k * (i1 - i0) / n), d, u)
            for u in (low, top): m.tube([at_(k, u) for k in range(n + 1)], 0.0021, 'Plastic', TRUSS, seg=6)
            for k in range(n + 1): m.tube([at_(k, low), at_(k, top)], 0.0015, 'Plastic', TRUSS, seg=5)
            for k in range(n): m.tube([at_(k, low), at_(k + 1, top)], 0.0011, 'Plastic', TRUSS, seg=5); m.tube([at_(k, top), at_(k + 1, low)], 0.0011, 'Plastic', TRUSS, seg=5)
    for i0, i1 in runs(w, lambda i: w.up[i] > 0.012):
        n = max(2, round((i1 - i0) / 13))
        for k in range(n + 1):
            i = i0 + round(k * (i1 - i0) / n); q = w.p[i % w.n]; u = w.up[i % w.n]
            if min(((q - w.p[j]).length for j in range(w.n) if abs((j - i + w.n // 2) % w.n - w.n // 2) > 60), default=9) < 0.135: continue  # there's a road in the way
            keep, m.place = m.place, m.place @ w.pose(i, 0, -THICK - u)
            for s in (-1, 1):
                m.box((0, s * (h - 0.004), u / 2), (0.007, 0.009, u), 'Plastic', TRUSS, bevel=0.0015, seg=1); m.box((0, s * (h - 0.004), 0.002), (0.030, 0.026, 0.004), 'Plastic', TRUSS, bevel=0.0015, seg=1); m.box((0, s * (h + 0.0015), u + 0.005), (0.012, 0.004, 0.018), 'Plastic', TRUSS, bevel=0.001, seg=1)
            if u > 0.03: [m.tube([(0, -s * (h - 0.006), 0.010), (0, s * (h - 0.006), u - 0.004)], 0.0016, 'Plastic', TRUSS, seg=5) for s in (-1, 1)]
            m.box((0, 0, u - 0.002), (0.007, 2 * h - 0.01, 0.004), 'Plastic', TRUSS); m.place = keep


def gantry(m, w, i):
    """START, on two legs, and the line under it."""
    keep, m.place = m.place, m.place @ w.pose(i) @ turn(z=90); h = WIDE_ / 2 + 0.012; z = 0.082  # from here on the road runs along +y
    u0, v0, u1, v1 = cell('Check'); m.quad([(-0.059, -0.012, 0.0010), (0.059, -0.012, 0.0010), (0.059, 0.012, 0.0010), (-0.059, 0.012, 0.0010)], 'Ware', (1, 1, 1), uv=(u0, v0, u1, v0 + (v1 - v0) / 4))
    for s in (-1, 1):
        m.box((s * h, 0, z / 2 + 0.012), (0.0075, 0.0085, z + 0.030), 'Plastic', '#1f8a3f' if s < 0 else RED, bevel=0.0015); m.box((s * (h - 0.004), 0, -0.004), (0.024, 0.028, 0.004), 'Plastic', '#2b2c30', bevel=0.001, seg=1); m.ball((s * h, 0, z + 0.031), 0.0062, 'Plastic', YELLOW, seg=12)
        for k in (0, 1): m.tube([(s * h, 0, 0.055 - 0.02 * k), (s * (h - 0.020 + 0.01 * k), 0, z - 0.002)], 0.0016, 'Plastic', '#2b2c30', seg=6)
    m.box((0, 0, z + 0.013), (2 * h - 0.006, 0.0055, 0.034), 'Plastic', '#e8e8e4', bevel=0.001, seg=1)
    for s in (-1, 1): a, b, c, d = cell('Start'); x = s * (h - 0.004); m.quad([(x, s * -0.0031, z - 0.002), (-x, s * -0.0031, z - 0.002), (-x, s * -0.0031, z + 0.028), (x, s * -0.0031, z + 0.028)] if s < 0 else [(-x, -0.0031, z - 0.002), (x, -0.0031, z - 0.002), (x, -0.0031, z + 0.028), (-x, -0.0031, z + 0.028)], 'Ware', (1, 1, 1), uv=(a, b, c, d))
    for s, col in ((-1, '#ff3a2a'), (0, '#ffc53a'), (1, '#39ff6a')): m.lathe([(0.0052, 0), (0.0052, 0.004), (0.0040, 0.004), (0.0040, 0.002), (0, 0.0026)], 'Glow', col, c=(s * 0.013, 0, z + 0.030), seg=12) if False else m.ball((s * 0.013, 0, z + 0.033), 0.0045, 'Glow', shade(col, 0.55), seg=10)
    m.place = keep


def coil(m, path, col, r=0.0046, wire=0.0013, pitch=0.0050):
    """A curly cord: it winds round the path."""
    from kit import spline
    pts, _ = spline([Vector(p) for p in path], [1] * len(path), 10); far = [0.0]
    for a, b in zip(pts, pts[1:]): far.append(far[-1] + (b - a).length)
    n = int(far[-1] / pitch) * 7; out = []; k = 0
    for i in range(n + 1):
        d = far[-1] * i / n
        while k < len(far) - 2 and far[k + 1] < d: k += 1
        t = (d - far[k]) / max(far[k + 1] - far[k], 1e-6); p = pts[k].lerp(pts[k + 1], t); w = (pts[k + 1] - pts[k]).normalized(); s = Vector((-w.y, w.x, 0)).normalized(); e = min(1, d / 0.02, (far[-1] - d) / 0.02); a = math.tau * i / 7
        out.append(p + (s * math.cos(a) + w.cross(s) * math.sin(a)) * r * e)
    m.tube(out, wire, 'Rubber', col, seg=4, smooth=80)


def controller(m, c, a, col):
    """A pistol with a trigger, lying on its side. Returns where its cord comes out."""
    keep, m.place = m.place, m.place @ at(c, (0, 0, a)); dark = shade(col, 0.72)
    m.slab([(-0.013, -0.052), (0.011, -0.056), (0.017, 0.006), (0.046, 0.014), (0.050, 0.022), (0.048, 0.043), (0.040, 0.050), (-0.020, 0.046), (-0.026, 0.036), (-0.019, 0.012)], 0.024, 'Plastic', col, bevel=0.0048)
    m.slab([(-0.0150, -0.0480), (0.0085, -0.0520), (0.0125, -0.006), (-0.0135, 0.004)], 0.0018, 'Rubber', dark, m=move(0, 0, 0.0232), bevel=0.0008); [m.box((-0.0025 + 0.0009 * k, -0.044 + 0.0085 * k, 0.0255), (0.018, 0.0022, 0.0014), 'Rubber', shade(dark, 0.7)) for k in range(5)]
    m.slab([(0.016, 0.012), (0.028, 0.0125), (0.026, -0.004), (0.030, -0.016), (0.025, -0.020), (0.018, -0.008)], 0.010, 'Plastic', INK, m=move(0, 0, 0.007), bevel=0.0018)  # the trigger
    m.tube([(0.015, -0.026, 0.012), (0.035, -0.024, 0.012), (0.041, -0.006, 0.012), (0.043, 0.014, 0.012)], 0.0024, 'Plastic', dark, seg=8, smooth_path=4)
    for k in range(5): m.box((-0.012 + 0.0105 * k, 0.036, 0.0238), (0.0052, 0.013, 0.0016), 'Plastic', dark, bevel=0.0005, seg=1)
    for x, y in ((-0.017, 0.026), (0.041, 0.026), (0.000, -0.046)): m.cyl((x, y, 0.0243), 0.0028, 0.0016, 'Steel', CHROME, seg=10)
    m.lathe([(0.0062, 0), (0.0058, 0.006), (0.0040, 0.012)], 'Rubber', INK, c=(-0.001, -0.053, 0.012), rot=(94, 0, 0), seg=12); out = m.place @ Vector((-0.001, -0.067, 0.010)); m.place = keep
    return keep.inverted() @ out


def terminal(m, w, i, side):
    """Where it's plugged in, on the inside of the start straight. Returns where the two cords go in."""
    keep, m.place = m.place, m.place @ w.pose(i, side * (WIDE_ / 2 + 0.021), -THICK) @ (turn(z=180) if side > 0 else Matrix.Identity(4))
    m.box((0, 0, 0.0135), (0.090, 0.038, 0.027), 'Plastic', '#33353b', bevel=0.004); m.box((0, 0.0205, 0.006), (0.055, 0.006, 0.010), 'Plastic', '#33353b'); m.box((0, 0, 0.0274), (0.078, 0.028, 0.0012), 'Plastic', '#d5d8da', bevel=0.0005, seg=1)
    m.box((0, 0.002, 0.0296), (0.011, 0.016, 0.005), 'Plastic', RED, bevel=0.001, rot=(9, 0, 0)); m.ball((0, -0.0105, 0.0288), 0.0021, 'Glow', '#39ff6a', seg=8); [m.cyl((s * 0.026, 0.002, 0.0300), 0.0075, 0.0055, 'Plastic', c, seg=16, bevel=0.001) for s, c in ((-1, YELLOW), (1, RED))]
    m.text('ELEVEN VOLT', (0, 0.0098, 0.0282), 0.0048, 'Paint', INK, deep=0.0002, rot=(0, 0, 0)); out = []
    for s in (-1, 1): m.cyl((s * 0.026, -0.0195, 0.012), 0.0060, 0.004, 'Plastic', INK, rot=(90, 0, 0), seg=14); out.append(m.place @ Vector((s * 0.026, -0.022, 0.012)))
    m.place = keep; return [keep.inverted() @ p for p in out]


def hoarding(m, c, a, k):
    """A little advertisement, on two feet."""
    keep, m.place = m.place, m.place @ at(c, (0, 0, a)); x = 0.026; m.box((0, 0, 0.047), (2 * x + 0.004, 0.0035, 0.074), 'Plastic', WHITE, bevel=0.001, seg=1)
    m.quad([(-x, -0.0019, 0.012), (x, -0.0019, 0.012), (x, -0.0019, 0.082), (-x, -0.0019, 0.082)], 'Ware', (1, 1, 1), uv=cell('Board%d' % k)); m.quad([(x, 0.0019, 0.012), (-x, 0.0019, 0.012), (-x, 0.0019, 0.082), (x, 0.0019, 0.082)], 'Ware', (1, 1, 1), uv=cell('Board%d' % ((k + 1) % 3)))
    for s in (-1, 1): m.box((s * 0.019, 0, 0.005), (0.005, 0.030, 0.010), 'Plastic', '#2b2c30', bevel=0.001, seg=1)
    m.place = keep


def Set(name, start, box, side, hands, boards):
    """hands: for the yellow controller and the red one, where it lies, how it's turned, and where its cord goes by. boards: the same for the advertisements."""
    def build(m):
        w = Way(TRACKS[name]); road(m, w); rails(m, w); bridge(m, w); gantry(m, w, start); ends = terminal(m, w, box, side)
        for (x, y, a, by), col, end in zip(hands, (YELLOW, RED), ends): out = controller(m, (x, y, 0), a, col); coil(m, [out] + [Vector((p[0], p[1], 0.006)) for p in by] + [end], '#8d9096')
        for k, (x, y, a) in enumerate(boards): hoarding(m, (x, y, 0), a, k % 3)
    build.__name__ = name; return build


ThunderOval = Set('ThunderOval', 6, 24, -1, [(0.27, 0.05, 20, [(0.24, -0.10)]), (-0.26, 0.06, -30, [(-0.20, -0.10)])], [(0.02, 0.14, 0)])
CrazyEight = Set('CrazyEight', 0, 56, -1, [(-0.42, 0.03, 60, [(-0.36, -0.06), (-0.40, -0.14)]), (-0.60, 0.06, -20, [(-0.60, -0.06), (-0.52, -0.13)])], [(0.52, 0.10, 18), (0.50, -0.10, -8)])
DogBone = Set('DogBone', 6, 17, -1, [(0.60, 0.05, 40, [(0.58, -0.04), (0.42, 0.01), (0.25, 0.008)]), (-0.60, 0.05, -40, [(-0.58, -0.04), (-0.42, 0.01), (-0.25, 0.008)])], [(0.72, -0.09, 20), (-0.72, -0.09, -20)])
GrandPrix = Set('GrandPrix', 6, 26, -1, [(0.62, 0.16, 25, [(0.66, 0.02), (0.60, -0.20)]), (0.40, 0.08, -15, [(0.42, -0.10), (0.50, -0.28)])], [(-0.62, 0.05, 0), (-0.70, -0.30, 12), (0.02, 0.10, -6)])


# ---------------------------------------------------------------- the cars

LONG, HALF = 0.096, 0.0205  # they're wider than a slot is far from the edge, so they can only just pass


def soft(x, pts):
    """A line through points, eased."""
    for (a, p), (b, q) in zip(pts, pts[1:]):
        if x <= b: t = max(0, min(1, (x - a) / (b - a))); return p + (q - p) * (t * t * (3 - 2 * t))
    return pts[-1][1]


def car(m, k):
    u0, v0, u1, v1 = cell('CarAB'[0:3] + 'AB'[k]); nu, nv = 40, 48; ground = 0.0042
    wide = lambda v: HALF * soft(v, [(0, 0.80), (0.06, 0.95), (0.20, 1.0), (0.30, 0.965), (0.65, 0.965), (0.78, 1.0), (0.95, 0.96), (1, 0.90)])
    belt = lambda v: soft(v, [(0, 0.0125), (0.05, 0.0158), (0.20, 0.0185), (0.33, 0.0196), (0.70, 0.0205), (0.88, 0.0215), (1, 0.0208)]); roof = lambda v: soft(v, [(0.32, 0.0), (0.445, 0.0112), (0.56, 0.0118), (0.69, 0.0106), (0.81, 0.0)])
    def skin(u, v):
        s = 1 if u < 0.5 else -1; t = min(u, 1 - u); w, b, r = wide(v), belt(v), roof(v)
        if t < 0.19: q = t / 0.19; x, z = w * (0.955 + 0.045 * math.sin(math.pi * min(1, q * 1.15))), ground + (b - 0.0022 - ground) * q
        elif t < 0.265: q = (t - 0.19) / 0.075; x, z = w * (0.985 - 0.165 * q), b - 0.0022 * (1 - q) ** 2
        elif t < 0.355: q = (t - 0.265) / 0.09; x, z = w * (0.82 - (0.20 if r > 0 else 0.12) * q), b + r * q ** 0.85 * 0.93
        else: q = (t - 0.355) / 0.145; x, z = w * (0.62 if r > 0 else 0.70) * (1 - q), b + r * (0.93 + 0.07 * math.sin(q * math.pi / 2)) + (0.0006 * math.sin(q * math.pi / 2) if v < 0.33 else 0)
        for vw in (0.215, 0.795):  # the arches flare
            x *= 1 + 0.045 * math.exp(-((v - vw) / 0.055) ** 2) * (t < 0.2)
        return s * x, (v - 0.5) * LONG, z
    smooth_grid(m, nu, nv, lambda u, v: skin(1 - u, v), 'Ware', (1, 1, 1), uv=lambda u, v: (u0 + (u1 - u0) * (1 - u), v1 + (v0 - v1) * v), smooth=42)
    for v, s in ((0, -1), (1, 1)):  # its two ends, which the picture doesn't reach
        y = (v - 0.5) * LONG; col = ('#17181c', '#c8241c')[k]; m.box((0, y + s * 0.0010, 0.0088), (wide(v) * 1.92, 0.0040, 0.0084), 'Gloss', '#0c0c0e', bevel=0.0012, seg=2); m.box((0, y + s * 0.0004, 0.0148 if v == 0 else 0.0160), (wide(v) * 1.72, 0.0030, 0.0062 if v == 0 else 0.0090), 'Gloss', col, bevel=0.0010, seg=2)
        for x in (-1, 1): m.box((x * wide(v) * 0.62, y + s * 0.0021, 0.0154 if v == 0 else 0.0166), (0.0076, 0.0014, 0.0032), 'Glow' if v == 0 else 'Gloss', '#fff0c0' if v == 0 else '#e01a12', bevel=0.0005, seg=1)
    m.box((0, 0, 0.0062), (2 * HALF * 0.86, LONG * 0.95, 0.0050), 'Plastic', INK, bevel=0.001, seg=1); m.slab([(-0.006, -0.0445), (0.006, -0.0445), (0.004, -0.030), (-0.004, -0.030)], 0.0022, 'Plastic', '#4a4b50', m=move(0, 0, 0.0016)); m.box((0, -0.0385, 0.0002), (0.0014, 0.007, 0.0050), 'Plastic', INK)  # what runs in the slot
    for s in (-1, 1):
        m.box((s * 0.0036, -0.0345, 0.0012), (0.0024, 0.010, 0.0006), 'Steel', '#c98a4a', rot=(-5, 0, 0))
        for v in (0.215, 0.795):
            y = (v - 0.5) * LONG; r = 0.0087; c = (s * HALF * 0.905, y, r); m.lathe([(r * 0.62, 0.0002), (r * 0.94, 0), (r, 0.0012), (r, 0.0060), (r * 0.94, 0.0072), (r * 0.62, 0.0068), (r * 0.60, 0.0050), (0, 0.0050)], 'Rubber', '#131315', c=(c[0] - s * 0.0036, y, r), rot=(0, 90 * s, 0), seg=28)
            for a in range(5): q = turn(x=72 * a) @ Vector((0, 0, r * 0.32)); m.box((c[0] + s * 0.0026, y + q.y, r + q.z), (0.0018, 0.0021, r * 0.54), 'Steel', CHROME, rot=(72 * a, 0, 0), bevel=0.0003, seg=1)
            m.cyl((c[0] + s * 0.0030, y, r), 0.0021, 0.0020, 'Steel', (YELLOW, CHROME)[k], rot=(0, 90, 0), seg=10); m.ring((c[0] + s * 0.0030, y, r), r * 0.60, 0.0006, 'Steel', CHROME, rot=(0, 90, 0), seg=24, sides=5)
        for q in (0, 1): m.tube([(s * (HALF * 0.90), 0.012 + 0.004 * q, 0.0052), (s * (HALF + 0.0006), 0.016 + 0.004 * q, 0.0052)], 0.0012, 'Steel', CHROME, seg=8)
        m.box((s * 0.0125, 0.0435, 0.0246), (0.0012, 0.0062, 0.0068), 'Plastic', INK, bevel=0.0003, seg=1); m.box((s * (HALF * 0.86), -0.0105, 0.0222), (0.0036, 0.0022, 0.0024), 'Gloss', ('#17181c', '#c8241c')[k], bevel=0.0007)
    m.box((0, 0.0445, 0.0282), (0.0385, 0.0090, 0.0012), 'Gloss', (YELLOW, '#17181c')[k], bevel=0.0004, seg=1, rot=(-9, 0, 0)); m.tube([(0.009, 0.012, 0.031), (0.0095, 0.017, 0.043)], 0.0003, 'Steel', CHROME, seg=5); m.box((0, -0.030, 0.0190), (0.0095, 0.013, 0.0032), 'Gloss', ('#17181c', '#c8241c')[k], bevel=0.0012)


def CarA(m): car(m, 0)
def CarB(m): car(m, 1)


# ---------------------------------------------------------------- the pets

def pet(m, k):
    """A plastic egg on a chain, larger than life. Its screen, 40 dots by 28, is the game's to draw."""
    shell, rim, dark, button = ((TEAL, '#ffd447', '#0f4f4b', '#ffd447'), ('#6a3fa0', '#ff7ab8', '#2a1147', '#ffffff'))[k]; name = m.part; X, Y, Z = 0.0590, 0.0215, 0.0700; mid = 0.0800; u0, v0, u1, v1 = cell('PetAB'[0:3] + 'AB'[k]); tilt = turn(x=-9)
    keep, m.place = m.place, m.place @ move(0, 0.006, 0) @ tilt
    def egg(a, r):  # its outline, narrower at the top
        x, z = math.cos(a), math.sin(a); return X * r * x * (1 - 0.13 * z), Z * r * z
    deep = lambda r: Y * max(0, 1 - r ** 5) ** 0.5
    n, q = 56, 14; rad = [1 - (1 - j / q) ** 2.0 for j in range(q + 1)]
    for s in (-1, 1):
        bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv'); g = []
        for r in rad: g.append([bm.verts.new((x, s * (deep(r) + 0.0012), z + mid)) for x, z in (egg(math.tau * i / n, r) for i in range(n))])
        for a, b in zip(g, g[1:]):
            for i in range(n):
                f = (a[i], b[i], b[(i + 1) % n], a[(i + 1) % n])
                if len({v.co.to_tuple(7) for v in f}) > 2:
                    f = bm.faces.new(f if s < 0 else f[::-1])
                    for l in f.loops: c = l.vert.co; l[lay].uv = (u0 + (u1 - u0) * (0.5 + c.x / (2 * X * 1.10)), v0 + (v1 - v0) * (0.5 + (c.z - mid) / (2 * Z * 1.05)))
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6); m.add(bm, 'Ware' if s < 0 else 'Gloss', (1, 1, 1) if s < 0 else shell, smooth=70, uv='own' if s < 0 else None)
    pts = [(*egg(math.tau * i / n, 1.0),) for i in range(n)]; m.tube([(x, 0, z + mid) for x, z in pts + pts[:1]], 0.0021, 'Gloss', rim, seg=8, caps=False)
    # The window: where wares.py has painted it.
    cz = mid + (0.5 - 0.47) * 2 * Z * 1.05; w, h = 0.60 * 2 * X * 1.10, 0.33 * 2 * Z * 1.05; y = -Y - 0.0022; frame = [(x, z + cz) for x, z in rounded(w + 0.006, h + 0.006, 0.006, 6)]
    m.tube([(x, y + 0.0006, z) for x, z in frame + frame[:1]], 0.0024, 'Gloss', dark, seg=8, caps=False); m.slab([(x, z) for x, z in rounded(w + 0.004, h + 0.004, 0.005, 5)], 0.0014, 'Plastic', '#aab58c', m=move(0, y + 0.0016, cz) @ turn(x=90))
    sw, sh = w * 0.94, w * 0.94 * 28 / 40; m.part = name + 'Screen'; m.quad([(-sw / 2, y, cz - sh / 2), (sw / 2, y, cz - sh / 2), (sw / 2, y, cz + sh / 2), (-sw / 2, y, cz + sh / 2)], 'Paint', (1, 1, 1), uv=(0, 0, 1, 1)); m.part = name
    for s in (-1, 0, 1):
        c = (s * 0.0205, -deep(0.62) - 0.0010, mid - 0.0400 - 0.0050 * (s == 0)); m.lathe([(0.0078, 0), (0.0078, 0.0010), (0.0066, 0.0016), (0.0066, 0.0008)], 'Gloss', dark, c=c, rot=(90, 0, 0), seg=22, caps=False); m.lathe([(0.0062, 0), (0.0060, 0.0030), (0.0045, 0.0044), (0, 0.0050)], 'Gloss', button, c=c, rot=(90, 0, 0), seg=22)
    for a in (-1, 1): m.cyl((a * 0.040, Y * 0.80, mid + 0.030), 0.0028, 0.002, 'Steel', CHROME, rot=(90, 0, 0), seg=10)
    for k_ in range(4): m.box((0, Y + 0.0012, mid - 0.012 + 0.006 * k_), (0.026, 0.0016, 0.0022), 'Plastic', dark)
    top = mid + Z
    if k: [(m.tube([(s * 0.016, 0, top - 0.004), (s * 0.026, -0.002, top + 0.012)], 0.0015, 'Steel', CHROME, seg=8), m.ball((s * 0.026, -0.002, top + 0.013), 0.0042, 'Glow', '#ff7ab8', seg=14)) for s in (-1, 1)]
    m.ring((0, 0, top + 0.0020), 0.0052, 0.0014, 'Steel', CHROME, rot=(90, 0, 0), seg=20, sides=8); m.place = keep
    # A chain that lies round it, with a ring for your keys.
    a0 = keep @ Vector((0, 0.006, 0)); path = [Vector((0.0, 0.030, 0.142)), Vector((0.012, 0.043, 0.100)), Vector((0.030, 0.047, 0.040)), Vector((0.050, 0.044, 0.004)), Vector((0.064, 0.020, 0.0025)), Vector((0.062, -0.006, 0.0025))]
    from kit import spline
    line, _ = spline(path, [1] * len(path), 9); far = 0.0
    for p, q_ in zip(line, line[1:]):
        far += (q_ - p).length
        if far >= 0.0046: far = 0.0; m.ball(q_, 0.0021, 'Steel', CHROME, seg=8)
    m.ring((0.060, -0.021, 0.0020), 0.0130, 0.0011, 'Steel', CHROME, seg=30, sides=6)
    # What it stands in.
    if k == 0: m.lathe([(0.036, 0), (0.037, 0.003), (0.033, 0.010), (0.031, 0.018), (0.028, 0.018), (0.024, 0.008), (0, 0.007)], 'Plastic', '#ffd447', c=(0, 0.004, 0), seg=40)
    else:
        for a in (30, 150, 270):  # three fins
            keep, m.place = m.place, m.place @ move(0, 0.004, 0) @ turn(z=a); m.slab([(0.012, 0.012), (0.030, 0.034), (0.040, 0.026), (0.047, 0.0), (0.040, 0.0), (0.034, 0.012), (0.020, 0.008)], 0.0050, 'Gloss', '#ff7ab8', m=move(0, 0.0025, 0) @ turn(x=90), bevel=0.0016); m.place = keep
        m.lathe([(0.018, 0.004), (0.021, 0.008), (0.022, 0.016), (0.015, 0.017)], 'Steel', CHROME, c=(0, 0.004, 0), seg=30)


def PocketPet(m): pet(m, 0)
def SpaceEgg(m): pet(m, 1)


ALL = [ThunderOval, CrazyEight, DogBone, GrandPrix, CarA, CarB, PocketPet, SpaceEgg]


def Toys():
    m = Model('Toys')
    for f in ALL: m.part = f.__name__; f(m)
    for f in ALL:
        if f.__name__ not in SIZE: continue
        vs = np.array([v for (p, _), b in m.bins.items() if p == f.__name__ for v in b['v']]); lo, hi = vs.min(0), vs.max(0); w, d, h, _ = SIZE[f.__name__]; far = max(hi[0] - w, -lo[0] - w, hi[1] - d, -lo[1] - d, hi[2] - h)
        print(f'{f.__name__:14} {sum(len(q) - 2 for (p, _), b in m.bins.items() if p == f.__name__ for q in b["f"]):6} triangles {lo.round(3)} {hi.round(3)}', '  <-- TOO BIG' if far > 0.012 else '', flush=True)
    m.part = 'Body'; return m


if __name__ == '__main__':
    for f in [f for f in ALL if f.__name__ in sys.argv[1:] or len(sys.argv) < 2]:
        kit.clear(); m = Model('Toys'); m.part = f.__name__; f(m)
        if 'Pet' in m.part or 'Egg' in m.part: pass
        _, o = m.objects(); track = f.__name__ in TRACKS; kit.picture(os.path.join(WORK, f.__name__ + '.png'), o, (900, 700), view=(0.35, -1, 0.9) if track else (0.6, -1, 0.6 if 'Car' in f.__name__ else 0.3), samples=20)
