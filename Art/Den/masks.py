"""Masks: hats that are a whole head. While one is on, nothing of theirs is drawn from the neck up, so nothing can poke through.

Measured like kid.py: the head's joint is at 0, z is up and the face looks along -y. A mask has two parts at most:
Mask<Name> bends with the neck exactly as their own head does, Mask<Name>Bits is stiff and goes along with the head.
Den/Sim/Mask.cs knows roughly what room each takes up, and keeps hands out of it: change both. maskcheck.py says whether it does.
"""
from soft import *
import kid
from kid import MAIN, W

UP = np.array((0, 0, NECK))
CUT = -0.062  # where their own head's neck ends, inside the collar
NAMES = {}


# ---------------------------------------------------------------- shapes

def neck(P):
    """Their own neck, so whatever fits round that fits round this."""
    return cone(P, (0, 0.006, -0.08), (0, 0.004, 0.08), 0.046, 0.047)


def boxy(P, c, half, r):
    q = np.abs(P - np.asarray(c, float)) - (np.asarray(half, float) - r)
    return np.linalg.norm(np.maximum(q, 0), axis=1) + np.minimum(q.max(1), 0) - r


def flat(P, pts):
    """How far a spot is from an outline in x and z, below 0 inside it."""
    p = P[:, [0, 2]]; v = np.array(pts, float); d = np.full(len(p), 9.0); inside = np.zeros(len(p), bool)
    for a, b in zip(v, np.roll(v, 1, 0)):
        e, w = b - a, p - a; q = w - e * np.clip(w @ e / (e @ e), 0, 1)[:, None]; d = np.minimum(d, (q * q).sum(1))
        c = (p[:, 1] >= a[1]) != (p[:, 1] >= b[1]); x = a[0] + (p[:, 1] - a[1]) * e[0] / (e[1] if abs(e[1]) > 1e-9 else 1e-9); inside ^= c & (p[:, 0] < x)
    return np.sqrt(d) * np.where(inside, -1, 1)


def front(P, pts, y=0.0):
    """An outline cut straight in from the front, as far as y."""
    return np.maximum(flat(P, pts), P[:, 1] - y)


def mix(a, b, t): t = np.asarray(t)[:, None]; return np.array(rgb(a) if isinstance(a, str) else a) * (1 - t) + np.array(rgb(b) if isinstance(b, str) else b) * t
def paint(base, col, t): return base * (1 - t[:, None]) + np.array(rgb(col)) * t[:, None]


class Mask:
    def __init__(self, m, name):
        self.m, self.name, self.bits = m, 'Mask' + name, 'Mask' + name + 'Bits'; m.stiff.add(self.bits); m.part = self.bits

    def head(self, shape, mat, col, shades=None, size=0.27, top=0.50, voxel=0.0062, faces=9000, alpha=0.0):
        """The shape with a neck, all in one."""
        self.m.skinned(lambda P: shape(P - UP), (-size, -size - 0.08, NECK + CUT - 0.012), (size, size, NECK + top), voxel, mat, col, alpha, faces=faces, part=self.name,
                       shades=(lambda V: shades(V - UP)) if shades else None, cuts=[((0, 0, NECK + CUT), (0, 0, -1))])

    def own_neck(self):
        """Under something hard their own neck shows, as a part of the mask."""
        self.m.skinned(lambda P: neck(P - UP), (-0.07, -0.07, NECK + CUT - 0.012), (0.07, 0.07, NECK + 0.15), 0.0072, 'Skin', W, MAIN, faces=700, part=self.name, cuts=[((0, 0, NECK + CUT), (0, 0, -1))])

    def solid(self, shape, mat, col, low, high, voxel=0.006, faces=6000, shades=None):
        self.m.skinned(shape, low, high, voxel, mat, col, 0.0, faces=faces, part=self.bits, shades=shades)

    def ball(self, c, r, mat, col, **k): self.m.ball(c, r, mat, col, alpha=0.0, part=self.bits, **k)
    def tube(self, pts, r, mat, col, **k): self.m.tube(pts, r, mat, col, alpha=0.0, part=self.bits, **{'seg': 10, 'smooth_path': 5, **k})
    def box(self, c, s, mat, col, **k): self.m.box(c, s, mat, col, alpha=0.0, part=self.bits, **k)
    def lay(self, shape, pts, mat, col, **k): patch(self.m, shape, [(x, 0, z) for x, z in fine(pts, 0.008)], (0, 1, 0), mat, col, 0.0, part=self.bits, **k)
    def spike(self, a, b, r, mat, col, seg=12):
        a, b = Vector(a), Vector(b); bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r * 0.08, depth=(b - a).length)
        self.m.add(bm, mat, col, Matrix.Translation((a + b) / 2) @ (b - a).to_track_quat('Z', 'Y').to_matrix().to_4x4(), smooth=60, alpha=0.0, part=self.bits)
    def eye(self, shape, x, z, r, white='#fbf8ee', pupil=0.55, look=(0, 0), black='#141216'):
        """A ball half sunk into the shape, a pupil on it."""
        p = meet(shape, [(x, -0.4, z)], (0, 1, 0))[0]; self.ball(tuple(p + (0, r * 0.45, 0)), r, 'Gloss', white, seg=20)
        d = Vector((look[0], -1, look[1])).normalized(); c = Vector(p + (0, r * 0.45, 0)); q = d.to_track_quat('Z', 'Y').to_matrix().to_4x4(); bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=10, radius=1)
        self.m.add(bm, 'Gloss', black, Matrix.Translation(c + d * r * 0.80) @ q @ scale(r * pupil, r * pupil, r * 0.26), smooth=80, alpha=0.0, part=self.bits)


def mask(title):
    def take(f): NAMES[f.__name__] = (title, f); return f
    return take


def circle(x, z, rx, rz=None, n=28, a0=0, a1=360):
    rz = rz or rx; return [(x + rx * math.cos(a), z + rz * math.sin(a)) for a in np.radians(np.linspace(a0, a1, n, endpoint=a1 - a0 < 360))]


def arc_on(shape, pts, lift=0.0): return lay(shape, [(x, 0, z) for x, z in pts], (0, 1, 0), lift, 0.45)


# ---------------------------------------------------------------- the masks

@mask('Jack-o\'-Lantern')
def Pumpkin(k):
    def round_(P):
        a = np.arctan2(P[:, 0], -P[:, 1]); out = np.hypot(P[:, 0], P[:, 1]) / 0.18
        d = egg(P, (0, 0, 0.190), (0.192, 0.182, 0.158)) + 0.020 * np.abs(np.cos(a * 5)) ** 5 * np.clip(out, 0, 1); return d + 0.030 * np.exp(-(out / 0.32) ** 2) * (P[:, 2] > 0.19)
    grin = [(-0.118, 0.150), (-0.080, 0.128), (-0.066, 0.146), (-0.040, 0.142), (-0.036, 0.116), (0.0, 0.111), (0.004, 0.136), (0.032, 0.139), (0.040, 0.118), (0.080, 0.128), (0.118, 0.150), (0.095, 0.098), (0.056, 0.078), (0.046, 0.094), (0.018, 0.090), (0.012, 0.070), (-0.040, 0.074), (-0.056, 0.079), (-0.095, 0.098)]
    holes = [[(-0.104, 0.205), (-0.030, 0.196), (-0.060, 0.262)], [(0.104, 0.205), (0.030, 0.196), (0.060, 0.262)], [(-0.015, 0.166), (0.015, 0.166), (0, 0.192)], grin]
    def shape(P): return cut(cut(round_(P), -egg(P, (0, 0, 0.190), (0.160, 0.150, 0.126)), k=0.002), -np.min([front(P, h) for h in holes], axis=0), k=0.004)
    def colour(V): deep = -round_(V); a = np.arctan2(V[:, 0], -V[:, 1]); return paint(mix('#f07a16', '#c9500c', np.abs(np.cos(a * 5)) ** 5), '#ffc64a', ease(0.004, 0.011, deep))
    k.solid(shape, 'Plastic', W, (-0.21, -0.21, 0.01), (0.21, 0.21, 0.37), 0.0047, 9000, colour); k.own_neck()
    k.ball((0, 0.012, 0.185), (0.140, 0.125, 0.112), 'Glow', (0.60, 0.34, 0.0), seg=20)
    k.tube([(0, 0, 0.300), (0.002, 0, 0.345), (0.016, -0.006, 0.375), (0.040, -0.010, 0.392)], [0.034, 0.020, 0.018, 0.021], 'Cloth', '#5d6b2c', seg=9)


@mask('Rubber Horse')
def Horse(k):
    def skull(P):
        d = join(egg(P, (0, 0.012, 0.215), (0.112, 0.125, 0.130)), cone(P, (0, -0.040, 0.225), (0, -0.215, 0.150), 0.094, 0.060), k=0.05)
        d = join(d, egg(P, (0, -0.232, 0.142), (0.066, 0.052, 0.050)), k=0.03); d = join(d, cone(P, (0, 0.018, 0.075), (0, 0.022, 0.20), 0.066, 0.100), k=0.05); d = join(d, neck(P), k=0.03)
        jaw = join(cone(P, (0, -0.040, 0.130), (0, -0.176, 0.062), 0.066, 0.038), egg(P, (0, -0.188, 0.056), (0.046, 0.036, 0.028)), k=0.02); d = join(d, jaw, k=0.012)
        Q_ = right(P); d = cut(d, -egg(Q_, (0.034, -0.278, 0.160), (0.012, 0.018, 0.016)), k=0.010); return join(d, egg(Q_, (0.080, -0.055, 0.262), (0.036, 0.046, 0.026)), k=0.02)
    def colour(V):
        c = paint(mix('#8a5230', '#6d3d22', ease(0.20, 0.05, V[:, 2])), '#3a2620', ease(-0.17, -0.225, V[:, 1])); inside = ease(0.012, 0.0, np.abs(V[:, 2] - (0.088 + (V[:, 1] + 0.23) * 0.25))) * ease(-0.09, -0.12, V[:, 1])
        c = paint(c, '#7d2a30', inside * (np.abs(V[:, 0]) < 0.045)); blaze = ease(0.026, 0.019, np.abs(V[:, 0]) * (1 + 6 * np.maximum(0, V[:, 2] - 0.24))) * (V[:, 1] < -0.03) * ease(0.165, 0.18, V[:, 2]) * ease(0.325, 0.31, V[:, 2]); return paint(c, '#efe4d0', blaze)
    k.head(skull, 'Rubber', W, colour, voxel=0.0056, faces=8000)
    for s in (-1, 1):
        k.ball((s * 0.096, -0.066, 0.252), (0.021, 0.030, 0.027), 'Gloss', '#fbf6ea', seg=24); k.ball((s * 0.107, -0.074, 0.252), (0.0135, 0.0190, 0.0185), 'Gloss', '#141014', seg=20); k.ball((s * 0.118, -0.082, 0.260), 0.0034, 'Glow', '#ffffff', seg=8)
        k.solid(lambda P: cut(egg(P, (s * 0.066, 0.010, 0.370), (0.026, 0.020, 0.062), (0, s * 14, 0)), -egg(P, (s * 0.070, -0.012, 0.376), (0.016, 0.016, 0.044), (0, s * 14, 0)), k=0.005), 'Rubber', '#7a4628', (s * 0.07 - 0.06, -0.03, 0.29), (s * 0.07 + 0.06, 0.05, 0.45), 0.0048, 900)
    for i in range(6):
        x = (i - 2.5) * 0.0150; k.box((x, -0.246 + 9 * x * x, 0.098), (0.0140, 0.010, 0.020), 'Gloss', '#efe4c4', bevel=0.003); k.box((x * 0.82, -0.206 + 9 * x * x, 0.082), (0.0115, 0.009, 0.015), 'Gloss', '#e8dbb6', bevel=0.003)
    for i in range(15):  # its mane, from between the ears down the back
        t = i / 14; a = math.radians(-22 + 128 * min(1, t * 1.25)); r = 0.122; y = 0.018 + r * math.sin(a); z = 0.215 + 0.126 * math.cos(a) - max(0, t - 0.72) * 0.28; lean = 0.018 * (-1) ** i
        k.tube([(0, y, z), (lean * 0.8, y + 0.024 * math.sin(a), z + 0.032 * max(0.2, math.cos(a))), (lean * 2.2, y + 0.032 * math.sin(a) + (0.01 if t > .2 else -0.030), z - 0.012), (lean * 2.6, y + 0.030 * math.sin(a) + (0.012 if t > .2 else -0.048), z - 0.046)], [0.017, 0.019, 0.014, 0.004], 'Hair', '#2a1a14', seg=8, smooth_path=3)


@mask('Shark')
def Shark(k):
    jaws = lambda P: egg(P, (0, -0.215, 0.112), (0.112, 0.175, 0.062), (-14, 0, 0))
    def skin_(P):
        d = join(egg(P, (0, 0.020, 0.185), (0.162, 0.165, 0.155)), egg(P, (0, -0.095, 0.226), (0.128, 0.200, 0.078), (5, 0, 0)), k=0.06); d = join(d, egg(P, (0, -0.075, 0.075), (0.122, 0.112, 0.050)), neck(P), k=0.035); d = cut(d, -jaws(P), k=0.010)
        Q_ = right(P); return join(d, egg(P, (0, 0.070, 0.350), (0.016, 0.060, 0.085), (-32, 0, 0)), egg(Q_, (0.170, 0.060, 0.150), (0.060, 0.040, 0.013), (0, 28, 20)), k=0.022)
    def colour(V):
        c = mix('#eef0ec', '#5f7f98', ease(0.150, 0.172, V[:, 2] + 0.10 * np.minimum(0, V[:, 1] + 0.02) + 0.02 * np.abs(V[:, 0]) / 0.15)); return paint(c, '#8e2430', ease(0.006, 0.0005, jaws(V)))
    k.head(skin_, 'Rubber', W, colour, voxel=0.0056, faces=9000)
    for up, n in ((1, 11), (-1, 9)):
        for i in range(n):  # where the mouth's edge is, seen from its middle
            a = math.radians(-74 + 148 * i / (n - 1)); way = np.array((math.sin(a), -math.cos(a), 0)); z = np.linspace(0.02, 0.24, 120); hit = None
            full = lambda P: join(join(egg(P, (0, 0.020, 0.185), (0.162, 0.165, 0.155)), egg(P, (0, -0.095, 0.226), (0.128, 0.200, 0.078), (5, 0, 0)), k=0.06), egg(P, (0, -0.075, 0.075), (0.122, 0.112, 0.050)), k=0.035)
            R = np.linspace(0.02, 0.26, 90); G = np.array([(0, -0.045, 0)]) + way * R[:, None]; best = None
            for g, r_ in zip(G, R):
                S = np.stack([np.full(len(z), g[0]), np.full(len(z), g[1]), z], 1); on = np.abs(jaws(S)) < 0.0024; side = (z > 0.118 - 0.25 * (g[1] + 0.2)) if up > 0 else (z < 0.118 - 0.25 * (g[1] + 0.2)); ok = on & side & (full(S) < -0.009) & (r_ > 0.09)
                if ok.any(): best = S[ok].mean(0)
            if best is not None: b = Vector(best); k.spike(b + Vector((0, 0, 0.006 * up)), b + Vector((way[0] * 0.004, way[1] * 0.004, -up * (0.036 if up > 0 else 0.028))), 0.0125, 'Gloss', '#fdfbf2', 10)
    for s in (-1, 1):
        k.ball((s * 0.112, -0.118, 0.250), (0.013, 0.020, 0.020), 'Gloss', '#0e0e12', seg=22); k.ball((s * 0.123, -0.126, 0.257), 0.0035, 'Glow', '#ffffff', seg=8)
        for i in range(3): y = 0.010 + i * 0.026; k.tube([tuple(p) for p in meet(skin_, [(s * 0.35, y + 0.008 * math.sin(t * 3), 0.135 + 0.075 * t) for t in np.linspace(0, 1, 7)], (-s, 0, 0))], [0.001, 0.003, 0.0038, 0.004, 0.0038, 0.003, 0.001], 'Rubber', '#33485a', seg=6, smooth_path=2)


@mask('Paper Bag')
def Bag(k):
    bag = lambda P: boxy(P, (0, 0, 0.215), (0.152, 0.124, 0.179), 0.004); rnd = np.random.default_rng(7); k.own_neck()
    n, up = 9, 10; ring = [(-1 + 2 * i / n, -1) for i in range(n)] + [(1, -1 + 2 * i / 7) for i in range(7)] + [(1 - 2 * i / n, 1) for i in range(n)] + [(-1, 1 - 2 * i / 7) for i in range(7)]; bm = bmesh.new(); rows = []; q = len(ring)
    corner = np.array([abs(x) == 1 and abs(y) == 1 for x, y in ring])
    for j in range(up + 1):  # crumpled: every spot a little out of place, and the edge is cut in teeth
        t = j / up; z = 0.044 + 0.350 * t; loose_ = 0.0030 if j < up else 0.0015; wide = 1.03 - 0.04 * t; row_ = []
        for i, (x, y) in enumerate(ring):
            dx, dy, dz = rnd.normal(0, loose_, 3) * (0.35 if corner[i] else 1); tooth = (0.007 if i % 2 else -0.007) if j == 0 else 0; tuck = 0.012 * (1 - abs(y)) * ease(0.3, 1.0, t) * (abs(x) == 1)
            row_.append(bm.verts.new((x * (0.152 * wide - tuck) + (dx if abs(x) == 1 else dx * 0.6), y * 0.124 * wide + (dy if abs(y) == 1 else dy * 0.6), z + dz * (0 < j < up) + tooth)))
        rows.append(row_)
    for a, b in zip(rows, rows[1:]):
        for i in range(q): bm.faces.new((a[i], a[(i + 1) % q], b[(i + 1) % q], b[i]))
    bm.faces.new(rows[-1]); bmesh.ops.triangulate(bm, faces=bm.faces[:]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    dark = [bm.verts.new(Vector((v.co.x * 0.985, v.co.y * 0.985, v.co.z)) + Vector((0, 0, 0.002))) for v in rows[0]]; bm.faces.new(dark[::-1])
    k.m.add(bm, 'Paint', '#c2945a', smooth=5, alpha=0.0, part=k.bits); face_ = lambda P: bag(P) - 0.0050
    hole = lambda pts, col, lift: k.lay(face_, pts, 'Paint', col, lift=lift)
    for x, z, r in ((-0.060, 0.236, 0.034), (0.062, 0.232, 0.037)):
        torn = lambda k_, s: [(x + r * k_ * (1 + 0.10 * math.sin(i * 2.4 + s)) * math.cos(a), z + r * k_ * (1 + 0.10 * math.cos(i * 1.7 + s)) * math.sin(a)) for i, a in enumerate(np.linspace(0, 2 * math.pi, 15)[:-1])]; hole(torn(1.14, 0), '#e3c08c', 0.0010); hole(torn(1.0, 0), '#120e0d', 0.0022)
    ink = '#2a2422'; pen = lambda pts, w: k.tube(arc_on(face_, pts, 0.0006), w, 'Paint', ink, flat=1.0)
    pen([(x, 0.112 + 4.2 * x * x + 0.004 * math.sin(x * 50)) for x in np.linspace(-0.088, 0.088, 17)], 0.0042)
    for s in (-1, 1): pen([(s * 0.098, 0.138), (s * 0.088, 0.147), (s * 0.077, 0.153)], 0.0038)
    pen([(-0.098, 0.292), (-0.062, 0.306), (-0.026, 0.295)], 0.0046); pen([(0.028, 0.284), (0.064, 0.296), (0.102, 0.314)], 0.0046)


@mask('TV Head')
def Telly(k):
    k.own_neck(); k.box((0, 0.005, 0.202), (0.372, 0.235, 0.300), 'Wood', '#8c5a36', bevel=0.020, seg=4); k.box((0, 0.130, 0.205), (0.270, 0.060, 0.215), 'Plastic', '#26242a', bevel=0.024, seg=3)
    k.box((0, -0.113, 0.202), (0.352, 0.016, 0.280), 'Plastic', '#d8cdb4', bevel=0.007, seg=3); k.box((-0.040, -0.120, 0.206), (0.252, 0.014, 0.226), 'Plastic', '#201e24', bevel=0.006, seg=3)
    glass = lambda P: join(boxy(P, (-0.040, -0.118, 0.206), (0.112, 0.012, 0.099), 0.010), np.maximum(egg(P, (-0.040, 0.130, 0.206), (0.330, 0.275, 0.330)), boxy(P, (-0.040, -0.12, 0.206), (0.110, 0.05, 0.097), 0.02)), k=0.004)
    k.solid(glass, 'Gloss', '#0d2a3a', (-0.17, -0.18, 0.09), (0.09, -0.09, 0.32), 0.0052, 3000)
    lit = '#5cf2d0'; sq = lambda x, z, w=0.0150, h=0.0150: k.lay(glass, [(x - w / 2, z - h / 2), (x + w / 2, z - h / 2), (x + w / 2, z + h / 2), (x - w / 2, z + h / 2)], 'Glow', lit, lift=0.0014)
    for s in (-1, 1):
        for j in range(3): sq(-0.040 + s * 0.045, 0.222 + j * 0.0165)
    for x, z in ((-4, 1), (-3, 0), (-2, -1), (-1, -1), (0, -1), (1, -1), (2, -1), (3, 0), (4, 1)): sq(-0.040 + x * 0.0165, 0.170 + z * 0.0165)
    for z, r in ((0.290, 0.022), (0.232, 0.022)):
        k.m.cyl((0.130, -0.128, z), r, 0.016, 'Plastic', '#26242a', rot=(90, 0, 0), bevel=0.003, alpha=0.0, part=k.bits); k.box((0.130, -0.139, z), (0.006, 0.008, r * 1.7), 'Steel', '#d8d8da', rot=(0, 35, 0), bevel=0.002)
    for i in range(6): k.box((0.130, -0.122, 0.182 - i * 0.0145), (0.052, 0.006, 0.0065), 'Plastic', '#4a4540', bevel=0.002)
    k.m.cyl((0, 0.01, 0.358), 0.034, 0.018, 'Plastic', '#26242a', r2=0.024, alpha=0.0, part=k.bits)
    for s, l in ((-1, 0.165), (1, 0.145)): e = (s * l * 0.72, 0.012, 0.362 + l * 0.80); k.tube([(s * 0.008, 0.01, 0.362), e], [0.0040, 0.0026], 'Steel', '#dfe0e2', smooth_path=0); k.ball(e, 0.0085, 'Steel', '#dfe0e2', seg=12)


@mask('Gorilla')
def Gorilla(k):
    def shape(P):
        d = join(egg(P, (0, 0.020, 0.205), (0.158, 0.150, 0.160)), egg(P, (0, 0.045, 0.310), (0.075, 0.095, 0.075)), k=0.06); d = join(d, cone(P, (-0.070, -0.108, 0.232), (0.070, -0.108, 0.232), 0.033, 0.033), k=0.030)
        d = join(d, egg(P, (0, -0.120, 0.115), (0.100, 0.082, 0.070)), k=0.035); d = join(d, egg(P, (0, -0.176, 0.163), (0.046, 0.022, 0.022)), k=0.018); d = join(d, neck(P), k=0.045)
        Q_ = right(P); d = cut(d, -egg(Q_, (0.019, -0.199, 0.161), (0.010, 0.013, 0.008)), k=0.007);
        return join(d, cut(egg(Q_, (0.160, 0.010, 0.195), (0.020, 0.030, 0.036)), -egg(Q_, (0.178, -0.004, 0.196), (0.012, 0.018, 0.024)), k=0.006), k=0.010)
    def bare(V): x, y, z = V.T; mug = np.minimum(np.hypot(x / 0.100, (z - 0.112) / 0.078), np.hypot(x / 0.112, (z - 0.205) / 0.055)); return ease(1.06, 0.98, mug) * ease(-0.055, -0.075, y) + ease(0.146, 0.155, np.abs(x)) * ease(0.060, 0.045, np.abs(z - 0.195))
    def tufts(P): a = np.arctan2(P[:, 0], -P[:, 1]); return np.sin(a * 11 + 2.0 * np.sin(P[:, 2] * 30) + P[:, 2] * 20) ** 2 * (0.55 + 0.45 * np.sin(P[:, 2] * 75 + 3 * np.sin(a * 7)))
    fur = lambda P: (1 - np.clip(bare(P), 0, 1)) * ease(0.02, 0.07, P[:, 2]) * ease(0.02, 0.07, np.hypot(P[:, 0], P[:, 1]))
    def furry(P): return shape(P) - (0.003 + 0.008 * tufts(P)) * fur(P)
    def colour(V): c = mix('#232329', '#4a4a55', np.clip(tufts(V), 0, 1)); b = np.clip(bare(V), 0, 1); return c * (1 - b[:, None]) + np.array(rgb('#6b5a56')) * b[:, None]
    k.head(furry, 'Rubber', W, colour, voxel=0.0058, faces=13000)
    k.tube(arc_on(shape, [(x, 0.100 + 2.6 * x * x) for x in np.linspace(-0.068, 0.068, 21)], 0.0005), [0.001] + [0.0036] * 19 + [0.001], 'Rubber', '#1a1416', smooth_path=0)
    for s in (-1, 1): k.ball((s * 0.043, -0.120, 0.199), (0.0170, 0.0120, 0.0150), 'Gloss', '#c8781e', seg=22); k.ball((s * 0.043, -0.1300, 0.199), (0.0085, 0.0045, 0.0085), 'Gloss', '#0d0a0a', seg=16); k.ball((s * 0.043 - 0.004, -0.1335, 0.204), 0.0025, 'Glow', '#ffffff', seg=8)


@mask('Frog')
def Frog(k):
    def shape(P):
        Q_ = right(P); d = join(egg(P, (0, -0.012, 0.165), (0.186, 0.168, 0.124)), egg(P, (0, 0.02, 0.10), (0.130, 0.120, 0.085)), k=0.05); d = join(d, egg(Q_, (0.092, -0.050, 0.268), (0.058, 0.056, 0.056)), k=0.022); d = join(d, neck(P), k=0.035)
        return d
    def colour(V):
        x, y, z = V.T; c = mix('#e9efa8', '#58b13c', ease(-0.004, 0.006, z - (0.128 + 1.5 * x * x) * (y < 0) - 0.128 * (y >= 0) * (1 - ease(0, 0.1, y)))); dots = np.zeros(len(V))
        for p in ((0.03, 0.05, 0.285, 0.026), (-0.05, 0.075, 0.262, 0.022), (0.105, 0.075, 0.235, 0.022), (-0.125, 0.045, 0.222, 0.018), (0.0, 0.13, 0.225, 0.024), (-0.09, 0.125, 0.19, 0.020), (0.085, 0.13, 0.175, 0.018), (0.0, -0.03, 0.288, 0.015)): dots = np.maximum(dots, ease(p[3], p[3] - 0.005, np.linalg.norm(V - p[:3], axis=1)))
        return paint(c, '#357f2c', dots)
    k.head(shape, 'Rubber', W, colour, voxel=0.0056, faces=8500)
    for s in (-1, 1): k.ball((s * 0.094, -0.076, 0.274), (0.041, 0.040, 0.041), 'Gloss', '#f6c832', seg=30); k.ball((s * 0.096, -0.109, 0.274), (0.0265, 0.0105, 0.0150), 'Gloss', '#121410', seg=24); k.ball((s * 0.096 - 0.010, -0.1185, 0.284), 0.0045, 'Glow', '#ffffff', seg=8); k.ball((s * 0.018, -0.171, 0.190), (0.0042, 0.004, 0.0034), 'Rubber', '#2c6424', seg=10)
    way = [(0.92 * math.sin(a), -0.92 * math.cos(a)) for a in np.radians(np.linspace(-82, 82, 41))]; at_ = [np.array((x * 0.187, y * 0.170, 0.128 + 1.5 * (x * 0.187) ** 2)) for x, y in way]
    k.tube([tuple(p) for p in settle(shape, np.array(at_), 8, 0.0002)], [0.0015] + [0.0046] * 39 + [0.0015], 'Rubber', '#1f4a1c', smooth_path=0)


@mask('Rubber Duck')
def Duck(k):
    def shape(P): return join(egg(P, (0, 0.004, 0.190), (0.166, 0.160, 0.160)), egg(P, (0, 0.010, 0.095), (0.120, 0.115, 0.075)), neck(P), egg(P, (0, 0.050, 0.352), (0.020, 0.040, 0.026), (38, 0, 0)), k=0.045)
    k.head(shape, 'Plastic', '#ffc60a', faces=7000)
    def bill(P): a = cut(egg(P, (0, -0.150, 0.150), (0.076, 0.098, 0.030), (-7, 0, 0)), -egg(P, (0, -0.30, 0.215), (0.09, 0.10, 0.045)), k=0.02); return join(a, egg(P, (0, -0.140, 0.118), (0.058, 0.076, 0.020), (10, 0, 0)), k=0.004)
    k.solid(bill, 'Plastic', '#f0741a', (-0.10, -0.27, 0.07), (0.10, -0.03, 0.21), 0.0048, 5000)
    for s in (-1, 1):
        k.ball((s * 0.064, -0.137, 0.226), (0.024, 0.014, 0.032), 'Gloss', '#141216', seg=26); k.ball((s * 0.064 - 0.007, -0.1500, 0.237), (0.0070, 0.003, 0.0090), 'Glow', '#ffffff', seg=12); k.ball((s * 0.017, -0.212, 0.174), (0.0035, 0.005, 0.003), 'Rubber', '#8a3c0a', seg=8)


@mask('Luchador')
def Luchador(k):
    tight = lambda P: join(kid.smooth_face(P) - 0.006, egg(P, (0, -0.146, 0.146), (0.024, 0.022, 0.019)), k=0.018)
    shape = lambda P: join(tight(P), neck(P) - 0.001, k=0.045); k.head(shape, 'Gloss', '#1c56c8', faces=7000)
    gold, white = '#f2b51e', '#f6f2e6'; F_ = tight
    bolt = [(-0.022, 0.355), (0.022, 0.355), (0.020, 0.290), (0.040, 0.262), (0.014, 0.262), (0.0, 0.222), (-0.014, 0.262), (-0.040, 0.262), (-0.020, 0.290)]; k.lay(F_, [(x, z - 0.018) for x, z in bolt], 'Steel', gold, lift=0.0018)
    for s in (-1, 1):
        f = lambda pts: [(s * x, z) for x, z in (pts if s > 0 else pts[::-1])]
        k.lay(F_, f([(0.018, 0.168), (0.030, 0.150), (0.066, 0.140), (0.090, 0.112), (0.094, 0.146), (0.124, 0.140), (0.108, 0.172), (0.138, 0.196), (0.110, 0.204), (0.122, 0.246), (0.090, 0.226), (0.056, 0.224), (0.028, 0.208)]), 'Steel', gold, lift=0.0018); k.lay(F_, f(circle(0.057, 0.180, 0.032, 0.0325)), 'Gloss', '#c8242c', lift=0.0032); k.lay(F_, f(circle(0.057, 0.180, 0.0255, 0.0270)), 'Cloth', white, lift=0.0044)
        p = Vector(arc_on(F_, [(0.056 * s, 0.178)])[0]); k.ball(tuple(p + Vector((0, 0.001, 0))), (0.0135, 0.0085, 0.0190), 'Gloss', '#141216', seg=20); k.ball(tuple(p + Vector((-0.004, -0.0078, 0.006))), 0.0034, 'Glow', '#ffffff', seg=8)
    k.lay(F_, circle(0, 0.091, 0.062, 0.032), 'Steel', gold, lift=0.0018); k.lay(F_, circle(0, 0.091, 0.052, 0.0235), 'Skin', '#d9a07a', lift=0.0036)
    k.tube(arc_on(F_, [(x, 0.0845 + 5.5 * x * x) for x in np.linspace(-0.034, 0.034, 9)], 0.0040), [0.001, 0.003, 0.0038, 0.004, 0.004, 0.004, 0.0038, 0.003, 0.001], 'Paint', '#7a2c28')
    back = lambda x, z: tuple(meet(shape, [(x, 0.45, z)], (0, -1, 0))[0] + (0, 0.003, 0)); k.tube([back(0, z) for z in np.linspace(0.075, 0.300, 14)], 0.0085, 'Cloth', '#10307a', seg=8, smooth_path=1)
    for i in range(7): z = 0.095 + i * 0.030; [k.tube([back(s * x, z + 0.024 * (x + 0.022) / 0.044) for x in np.linspace(-0.022, 0.022, 5)], 0.0036, 'Cloth', white, seg=6, smooth_path=1) for s in (-1, 1)]


@mask('Disco Ball')
def Disco(k):
    k.own_neck(); mid = Vector((0, 0, 0.196)); R = 0.172; k.ball(tuple(mid), R - 0.003, 'Steel', '#3a3c44', seg=48); rnd = np.random.default_rng(4); n = 25; V, F, C = [], [], []
    for i in range(n):
        a, b = math.pi * (i + 0.06) / n, math.pi * (i + 0.94) / n; across = max(3, round(2 * n * math.sin((a + b) / 2)))
        for j in range(across):
            u, v = 2 * math.pi * (j + 0.06) / across, 2 * math.pi * (j + 0.94) / across; q = [np.array((math.sin(p) * math.cos(w), math.sin(p) * math.sin(w), math.cos(p))) for p, w in ((a, u), (b, u), (b, v), (a, v))]; tilt = rnd.normal(0, 0.0011, 4)
            tint = rgb(('#ffffff', '#ffffff', '#dfe8ff', '#ffd9f0', '#d2f4ff', '#fff0c8')[rnd.integers(6)]); s = len(V); V += [tuple(np.array(mid) + p * (R + t)) for p, t in zip(q, tilt)]; C += [tint] * 4; F.append((s, s + 1, s + 2, s + 3))
    k.m.sheet(V, F, None, 'Mirror', C, 0.0, None, k.bits, smooth=False)
    k.m.cyl((0, 0, 0.374), 0.030, 0.026, 'Steel', '#c9ccd2', bevel=0.004, alpha=0.0, part=k.bits); k.m.ring((0, 0, 0.400), 0.015, 0.0035, 'Steel', '#c9ccd2', rot=(90, 0, 0), alpha=0.0, part=k.bits)
    ball = lambda P: egg(P, tuple(mid), (R, R, R))
    for s in (-1, 1): k.lay(ball, circle(s * 0.066, 0.216, 0.052, 0.036)[::s], 'Gloss', '#0c0c10', lift=0.004, high=0.007); k.tube([tuple(p) for p in settle(ball, np.array([(s * math.sin(a) * R, -math.cos(a) * R, 0.226) for a in np.radians((38, 55, 75, 95))]), out=0.008)], 0.0045, 'Plastic', '#0c0c10')
    k.tube(arc_on(ball, [(-0.022, 0.226), (0, 0.232), (0.022, 0.226)], 0.008), 0.0055, 'Plastic', '#0c0c10')


@mask('Alien')
def Alien(k):
    shape = lambda P: join(join(egg(P, (0, 0.020, 0.248), (0.176, 0.170, 0.142)), egg(P, (0, -0.030, 0.135), (0.098, 0.096, 0.100)), k=0.09), egg(P, (0, -0.112, 0.068), (0.032, 0.022, 0.022)), neck(P) + 0.003, k=0.035)
    k.head(shape, 'Rubber', W, lambda V: mix('#8fc98a', '#b9e6a6', ease(0.15, 0.36, V[:, 2])))
    for s in (-1, 1):
        c, r_ = (s * 0.067, 0.196), math.radians(s * 33); pts = [(c[0] + x * math.cos(r_) - z * math.sin(r_), c[1] + x * math.sin(r_) + z * math.cos(r_)) for x, z in circle(0, 0, 0.058, 0.036)]; k.lay(shape, pts, 'Gloss', '#0b0b10', lift=0.001, high=0.020, dome=True, rings=9)
        p = arc_on(shape, [(s * 0.075 + 0.014, 0.224)], 0.0175)[0]; k.ball(tuple(p), (0.0085, 0.003, 0.0055), 'Glow', '#ffffff', seg=12); q = arc_on(shape, [(s * 0.010, 0.136)])[0]; k.ball(q, (0.0034, 0.003, 0.0055), 'Rubber', '#4d7d4c', seg=10)
    k.tube(arc_on(shape, [(x, 0.093 + 4 * x * x) for x in np.linspace(-0.026, 0.026, 7)], 0.0004), [0.001, 0.0024, 0.003, 0.003, 0.003, 0.0024, 0.001], 'Paint', '#4d7d4c')


@mask('Cheeseburger')
def Burger(k):
    k.own_neck(); wob = lambda n, h, f=0: (lambda P: h * np.sin(np.arctan2(P[:, 0], -P[:, 1]) * n + f))
    def puck(P, z, r, half, rr): q = np.stack([np.hypot(P[:, 0], P[:, 1]) - (r - rr), np.abs(P[:, 2] - z) - (half - rr)], 1); return np.linalg.norm(np.maximum(q, 0), axis=1) + np.minimum(q.max(1), 0) - rr
    low, high = (-0.23, -0.23, 0.0), (0.23, 0.23, 0.38); top = lambda P: cut(egg(P, (0, 0, 0.196), (0.186, 0.186, 0.160)), 0.196 - P[:, 2], k=0.022)
    k.solid(lambda P: puck(P, 0.060, 0.176, 0.034, 0.024), 'Plastic', '#d8923e', low, high, 0.0075, 1500); k.solid(top, 'Plastic', W, low, high, 0.0068, 2600, lambda V: mix('#e8b060', '#c8762a', ease(0.20, 0.27, V[:, 2])))
    k.solid(lambda P: puck(P, 0.119, 0.186, 0.026, 0.020) + wob(23, 0.0022)(P) + wob(9, 0.002, 1)(P), 'Rubber', '#5c3018', low, high, 0.0068, 2600)
    leaf = wob(11, 0.0085); k.solid(lambda P: (lambda q: np.maximum(puck(q, 0.186, 0.202, 0.0075, 0.0070), 0.13 - np.hypot(q[:, 0], q[:, 1])))(P - np.stack([0 * P[:, 0], 0 * P[:, 0], leaf(P) * ease(0.14, 0.2, np.hypot(P[:, 0], P[:, 1]))], 1)) * 0.7, 'Rubber', '#6cbf38', low, high, 0.0050, 5000)
    k.solid(lambda P: puck(P, 0.170, 0.184, 0.012, 0.010), 'Gloss', '#d2382a', low, high, 0.0062, 1400)
    def cheese(P): q = P[:, :2]; drop = np.maximum(0, np.hypot(q[:, 0], q[:, 1]) - 0.180); sq = np.abs(q[:, 0] * C45 + q[:, 1] * S45), np.abs(q[:, 0] * S45 - q[:, 1] * C45); return np.maximum(np.maximum(sq[0], sq[1]) - 0.153, np.abs(P[:, 2] - (0.1485 - np.minimum(drop * 2.2, 0.075))) - 0.0062 * (1 + drop * 14)) * 0.45
    k.solid(cheese, 'Plastic', '#ffc126', low, high, 0.0048, 3400)
    rnd = np.random.default_rng(3); spots = []
    while len(spots) < 46:
        a, f = rnd.uniform(0, 2 * math.pi), math.radians(rnd.uniform(4, 68)); d = np.array((math.sin(f) * math.cos(a), math.sin(f) * math.sin(a), math.cos(f)))
        if all(d @ o < 0.975 for o in spots) and not (d[1] < -0.55 and abs(d[0]) < 0.75): spots.append(d)
    for d in spots: p = meet(top, [np.array((0, 0, 0.2)) + d * 0.4], -d)[0]; q = Vector(d).to_track_quat('Z', 'Y').to_euler(); k.ball(tuple(p), (0.0042, 0.0068, 0.0028), 'Plastic', '#fbeecb', seg=6, rot=(math.degrees(q.x), math.degrees(q.y), math.degrees(q.z) + 0))
    for s in (-1, 1): k.eye(top, s * 0.056, 0.262, 0.036, look=(-s * 0.10, -0.10))


def Masks(m, names=None):
    for n in names or NAMES: NAMES[n][1](Mask(m, n))
    return m
