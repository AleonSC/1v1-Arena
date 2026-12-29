"""Masks: hats that are a whole head. While one is on, nothing of theirs is drawn from the neck up, so nothing can poke through.

Measured like kid.py: the head's joint is at 0, z is up and the face looks along -y. A mask has two parts at most:
Mask<Name> bends with the neck exactly as their own head does, Mask<Name>Bits is stiff and goes along with the head.
Den/Sim/Mask.cs knows roughly what room each takes up, and keeps hands out of it: change both. maskcheck.py says whether it does.

What's here only says what they look like, spot by spot. maskbake.py makes and paints them, and Masks() below reads what came out, so after a change:
python3 maskbake.py Horse, then python3 export.py Wear, then python3 maskcheck.py. python3 ingame.py masks shows them as the game does.
"""
from soft import *
from grain import noise, clouds, folds, cells, crumpled, combed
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


def mix(a, b, t): t = np.asarray(t)[:, None]; return np.array(rgb(a) if isinstance(a, str) else a) * (1 - t) + np.array(rgb(b) if isinstance(b, str) else b) * t
def paint(base, col, t): return base * (1 - t[:, None]) + np.array(rgb(col)) * t[:, None]
def spotted(c, k, t): return np.clip(c * (1 + k * (np.asarray(t) - 0.5))[:, None], 0, 1)  # lighter and darker by a pattern


class Coat:
    """What the skin of a shape looks like, spot by spot: colour, how smooth, and how far its finest wrinkles stand out. maskbake.py paints it.
    alike: left is right's mirror image, so one half is painted for both."""
    def __init__(self, part, shape, colour, gloss, bump, off, alike):
        fold = (lambda P: np.concatenate([np.sqrt(P[:, :1] ** 2 + 0.003 ** 2), P[:, 1:]], 1)) if alike else lambda P: P; self.part, self.shape, self.off, self.alike, self.rows = part, shape, off, alike, None
        self.colour, self.gloss, self.bump = (lambda P: colour(fold(P))) if callable(colour) else lambda P: np.broadcast_to(np.array(rgb(colour)), (len(P), 3)), (lambda P: gloss(fold(P))) if callable(gloss) else lambda P: np.full(len(P), gloss), (lambda P: bump(fold(P))) if bump else None


def quick(shape, voxel):
    """The same shape, but a whole block of spots far from the surface gets one answer."""
    def ask(P):
        if len(P) < 100000: return shape(P)
        size = voxel * 4; c = np.floor(P / size).astype(int); c -= c.min(0); n = c.max(0) + 1; i = (c[:, 0] * n[1] + c[:, 1]) * n[2] + c[:, 2]; low = P.min(0); base = np.floor(P / size).min(0); at_ = (np.stack(np.unravel_index(np.arange(n.prod()), n), 1) + base + 0.5) * size
        d = shape(at_); out = d[i]; near = np.abs(out) < size * 1.5; out[near] = shape(P[near]); return out
    return ask


class Mask:
    def __init__(self, m, name):
        self.m, self.name, self.bits, self.coats = m, 'Mask' + name, 'Mask' + name + 'Bits', []; m.stiff.add(self.bits); m.part = self.bits

    def skin(self, part, shape, colour, gloss, bump, low, high, voxel, faces, off=0.0, cuts=(), keep=None, alike=False):
        up = np.array((0, 0, off)); one = Coat(part, shape, colour, gloss, bump, off, alike); self.coats.append(one)
        have = lambda: (lambda b: (len(b['v']), len(b['f'])) if b else (0, 0))(self.m.bins.get((part, 'Masks'))); a = have(); half = [((0, 0, 0), (-1, 0, 0))] if alike else []; low = (-2 * voxel, *low[1:]) if alike else low
        self.m.skinned(quick(lambda P: shape(P - up), voxel), low, high, voxel, 'Masks', W, 0.0, faces=faces // 2 if alike else faces, part=part, cuts=[*cuts, *half], keep=(lambda c: keep(c - up)) if keep else None, shades=lambda V: np.clip(one.colour(V - up), 0, 1)); o = self.m.bins[(part, 'Masks')]; at_ = sum(map(len, o['f'][:a[1]])); c, new, k_ = o['c'][at_:], [], []; i = 0
        for f in o['f'][a[1]:]: new += [[f[0], f[j], f[j + 1]] for j in range(1, len(f) - 1)]; k_ += [c[i + v] for j in range(1, len(f) - 1) for v in (0, j, j + 1)]; i += len(f)
        o['f'][a[1]:], o['c'][at_:], o['uv'][at_:], o['s'][a[1]:] = new, k_, [(0, 0)] * len(k_), [True] * len(new); b = have()  # threes, so that the picture fits
        if alike:  # and the other half
            nor, n = self.m.normals[(part, 'Masks')], b[0] - a[0]
            for i in range(a[0], b[0]):
                x, y, z = o['v'][i]; mid = abs(x) < 1e-5; o['v'][i] = (0.0 if mid else x, y, z); o['v'].append((0.0 if mid else -x, y, z)); q = np.array(nor[i])
                if mid: q[0] = 0; q /= np.linalg.norm(q); nor[i] = q.tolist()
                nor[i + n] = [-q[0], q[1], q[2]]
            for i in range(a[1], b[1]):
                f = o['f'][i]; o['f'].append([v + n for v in f[::-1]]); o['s'].append(o['s'][i])
                for k in ('uv', 'c'): o[k].extend(o[k][at_:at_ + len(f)][::-1])
                at_ += len(f)
        one.rows = (*a, *b)

    def head(self, shape, colour, gloss=0.3, bump=None, size=0.27, top=0.50, voxel=0.0056, faces=9000, alike=True):
        """The shape with a neck, all in one."""
        self.skin(self.name, shape, colour, gloss, bump, (-size, -size - 0.08, NECK + CUT - 0.012), (size, size, NECK + top), voxel, faces, NECK, [((0, 0, NECK + CUT), (0, 0, -1))], alike=alike)

    def plate(self, V, F, nor, colour, gloss=0.3, bump=None, shape=None):
        """A mesh that's there already. shape: what it follows, if it's to be painted rounder than it is."""
        F = [[f[0], f[j], f[j + 1]] for f in F for j in range(1, len(f) - 1)]; one = Coat(self.bits, shape, colour, gloss, bump, 0.0, False); self.coats.append(one); have = lambda: (lambda b: (len(b['v']), len(b['f'])) if b else (0, 0))(self.m.bins.get((self.bits, 'Masks')))
        a = have(); self.m.sheet(V, F, nor, 'Masks', np.clip(one.colour(np.asarray(V, float)), 0, 1), 0.0, None, self.bits); one.rows = (*a, *have())

    def own_neck(self, top=None):
        """Under something hard their own neck shows, as a part of the mask. top: where it stops, if you can see in there."""
        self.m.skinned(lambda P: neck(P - UP), (-0.07, -0.07, NECK + CUT - 0.012), (0.07, 0.07, NECK + 0.15), 0.0072, 'Skin', W, MAIN, faces=700, part=self.name, cuts=[((0, 0, NECK + CUT), (0, 0, -1))] + ([((0, 0, NECK + top), (0, 0, 1))] if top else []))

    def solid(self, shape, colour, low, high, voxel=0.005, faces=6000, gloss=0.4, bump=None, keep=None, alike=False): self.skin(self.bits, shape, colour, gloss, bump, low, high, voxel, faces, keep=keep, alike=alike)

    def ball(self, c, r, mat, col, **k): self.m.ball(c, r, mat, col, alpha=0.0, part=self.bits, **k)
    def tube(self, pts, r, mat, col, **k): self.m.tube(pts, r, mat, col, alpha=0.0, part=self.bits, **{'seg': 10, 'smooth_path': 5, **k})
    def box(self, c, s, mat, col, **k): self.m.box(c, s, mat, col, alpha=0.0, part=self.bits, **k)
    def glint(self, c, r, seg=10): self.ball(c, r, 'Glow', GLINT, seg=seg)
    def lay(self, shape, pts, mat, col, **k): patch(self.m, shape, [(x, 0, z) for x, z in fine(pts, 0.008)], (0, 1, 0), mat, col, 0.0, part=self.bits, **k)
    def spike(self, a, b, r, mat, col, seg=12):
        """A tooth: round, a little full, with a tip."""
        a, b = Vector(a), Vector(b); l = (b - a).length; bm = bmesh.new(); rows = [[bm.verts.new((r * w * math.cos(t), r * w * math.sin(t), l * h)) for t in np.arange(seg) * 2 * math.pi / seg] for h, w in ((0, 1), (0.3, 0.86), (0.6, 0.60), (0.85, 0.27), (0.97, 0.09))]; tip = bm.verts.new((0, 0, l))
        for p, q in zip(rows, rows[1:]):
            for i in range(seg): bm.faces.new((p[i], p[(i + 1) % seg], q[(i + 1) % seg], q[i]))
        for i in range(seg): bm.faces.new((rows[-1][i], rows[-1][(i + 1) % seg], tip))
        bm.faces.new(rows[0][::-1]); self.m.add(bm, mat, col, Matrix.Translation(a) @ (b - a).to_track_quat('Z', 'Y').to_matrix().to_4x4(), smooth=60, alpha=0.0, part=self.bits)
    def eye(self, shape, x, z, r, white='#fbf8ee', pupil=0.55, look=(0, 0), black='#141216'):
        """A ball half sunk into the shape, a pupil on it."""
        p = meet(shape, [(x, -0.4, z)], (0, 1, 0))[0]; self.ball(tuple(p + (0, r * 0.45, 0)), r, 'Gloss', white, seg=24)
        d = Vector((look[0], -1, look[1])).normalized(); c = Vector(p + (0, r * 0.45, 0)); q = d.to_track_quat('Z', 'Y').to_matrix().to_4x4(); bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=10, radius=1)
        self.m.add(bm, 'Gloss', black, Matrix.Translation(c + d * r * 0.80) @ q @ scale(r * pupil, r * pupil, r * 0.26), smooth=80, alpha=0.0, part=self.bits)
        self.glint(tuple(c + d * r * 1.05 + Vector((-r * 0.20, 0, r * 0.24))), r * 0.10)


GLINT = '#8f8f8f'  # what shines in an eye. A lamp's colour counts two and a half times, and brighter than this it would glow like one


def punch(V, F, outlines, y):
    """Cuts holes into the front of a mesh, as clean as with a knife: straight back, as far as y. Gives the mesh and the edges round the holes, pairs of spots the way they run round what's left."""
    V = [np.array(v, float) for v in V]; F = [list(f) for f in F]; middle = lambda f: sum(V[i] for i in f) / len(f)
    for pts in outlines:
        for a, b in zip(pts, pts[1:] + pts[:1]):
            a, b = np.array(a), np.array(b); e = b - a; long = np.hypot(*e); e = e / long; C = np.array([middle(f) for f in F]); w = C[:, [0, 2]] - a; far = np.linalg.norm(w - e * np.clip(w @ e, 0, long)[:, None], axis=1)
            side = lambda i: (V[i][0] - a[0]) * e[1] - (V[i][2] - a[1]) * e[0]; made = {}; near = set(np.nonzero((far < 0.026) & (C[:, 1] < y))[0]); here = {i: side(i) for n in near for i in F[n]}
            for n in near:  # where the knife crosses an edge there's a new spot, in the faces on both sides of it
                for p, q in zip(F[n], F[n][1:] + F[n][:1]):
                    if (min(p, q), max(p, q)) not in made and min(abs(here[p]), abs(here[q])) > 2e-5 and here[p] * here[q] < 0: made[min(p, q), max(p, q)] = len(V); V.append(V[p] + (V[q] - V[p]) * here[p] / (here[p] - here[q]))
            for v in made.values(): here[v] = 0.0
            if made: F = [[v for p, q in zip(f, f[1:] + f[:1]) for v in ((p, made[min(p, q), max(p, q)]) if (min(p, q), max(p, q)) in made else (p,))] for f in F]
            for n in near:
                f = F[n]; up, down = [i for i in f if here[i] > -2e-5], [i for i in f if here[i] < 2e-5]
                if len(up) > 2 and len(down) > 2 and max(here[i] for i in f) > 2e-5 > -2e-5 > min(here[i] for i in f): F[n] = up; F.append(down)
    C = np.array([middle(f) for f in F]); inside = np.min([flat(C, p) for p in outlines], axis=0) < 0; F = [f for f, i, c in zip(F, inside, C) if not (i and c[1] < y)]; P = np.array(V); on = (np.min([np.abs(flat(P, p)) for p in outlines], axis=0) < 6e-4) & (P[:, 1] < y)
    edges = {(p, q) for f in F for p, q in zip(f, f[1:] + f[:1])}; used = np.unique(np.concatenate(F)); new = np.zeros(len(P), int); new[used] = np.arange(len(used))
    return P[used], [[int(new[i]) for i in f] for f in F], [(int(new[p]), int(new[q])) for p, q in sorted(edges) if (q, p) not in edges and on[p] and on[q]]


def mask(title):
    def take(f): NAMES[f.__name__] = (title, f); return f
    return take


def circle(x, z, rx, rz=None, n=28, a0=0, a1=360):
    rz = rz or rx; return [(x + rx * math.cos(a), z + rz * math.sin(a)) for a in np.radians(np.linspace(a0, a1, n, endpoint=a1 - a0 < 360))]


def arc_on(shape, pts, lift=0.0): return lay(shape, [(x, 0, z) for x, z in pts], (0, 1, 0), lift, 0.45)


def stroke(P, pts):
    """How far a spot is from a line drawn on the front, in x and z."""
    p = P[:, [0, 2]]; v = np.array(pts, float); d = np.full(len(p), 9.0)
    for a, b in zip(v, v[1:]): e, w = b - a, p - a; q = w - e * np.clip(w @ e / (e @ e), 0, 1)[:, None]; d = np.minimum(d, (q * q).sum(1))
    return np.sqrt(d)


# ---------------------------------------------------------------- the masks

@mask('Jack-o\'-Lantern')
def Pumpkin(k):
    way = lambda P: np.arctan2(P[:, 0], -P[:, 1]); groove = lambda P: np.abs(np.cos(way(P) * 5))
    def round_(P):
        out = np.hypot(P[:, 0], P[:, 1]) / 0.18
        d = egg(P, (0, 0, 0.190), (0.192, 0.182, 0.158)) + 0.020 * groove(P) ** 5 * np.clip(out, 0, 1); return d + 0.030 * np.exp(-(out / 0.32) ** 2) * (P[:, 2] > 0.19)
    grin = [(-0.122, 0.156), (-0.080, 0.130), (-0.066, 0.150), (-0.038, 0.145), (-0.034, 0.118), (0.0, 0.113), (0.004, 0.140), (0.034, 0.143), (0.040, 0.120), (0.080, 0.130), (0.122, 0.156), (0.098, 0.100), (0.058, 0.076), (0.048, 0.096), (0.018, 0.091), (0.012, 0.067), (-0.040, 0.071), (-0.056, 0.077), (-0.098, 0.100)]
    holes = [[(-0.106, 0.204), (-0.028, 0.194), (-0.058, 0.266)], [(0.106, 0.204), (0.028, 0.194), (0.058, 0.266)], [(-0.017, 0.164), (0.017, 0.164), (0, 0.193)], grin]
    around = lambda P: np.stack([np.cos(way(P)) * 0.18, np.sin(way(P)) * 0.18, P[:, 2]], 1)
    def colour(V):
        q = around(V); out = np.hypot(V[:, 0], V[:, 1]); c = mix('#f58a1c', '#b8480a', groove(V) ** 7 * ease(0.02, 0.10, out)); c = spotted(c, 0.34, clouds(q, (0.012, 0.012, 0.10), 3)); c = spotted(c, 0.16, clouds(V, 0.05, 3, 4))
        c = paint(c, '#ffc066', 0.55 * ease(0.16, 0.05, cells(V, 0.011, 3)[0]) * (cells(V, 0.011, 3)[2] > 0.45)); c = paint(c, '#7d7a26', 0.75 * ease(0.062, 0.026, out + 0.016 * noise(q, (0.014, 0.014, 0.2), 9)) * (V[:, 2] > 0.2)); deep = -round_(V)  # and where it's cut
        flesh = spotted(mix('#f39a2e', '#ffd873', ease(0.001, 0.012, deep)), 0.30, clouds(V, (0.006, 0.006, 0.02), 3, 5)); t = ease(0.0008, 0.0022, deep)[:, None]; return c * (1 - t) + flesh * t
    bump = lambda P: ease(0.002, 0.0, -round_(P)) * (0.0011 * clouds(around(P), (0.010, 0.010, 0.09), 3) + 0.0005 * clouds(P, 0.006, 2, 2)) + ease(0.002, 0.004, -round_(P)) * 0.0010 * clouds(P, 0.007, 3, 6)
    size = (-0.21, -0.21, 0.01), (0.21, 0.21, 0.37); core = lambda P: egg(P, (0, 0, 0.190), (0.162, 0.152, 0.128)); wick = np.array((0, -0.020, 0.125))
    V, F = net(quick(round_, 0.0052), *size, 0.0052); V, F = fewer(V, F, 11000); V, F, rim = punch(settle(round_, V, 3), F, holes, -0.04); near = lambda P: np.min([np.abs(flat(P, h)) for h in holes], axis=0) + 9 * (P[:, 1] > -0.04)
    k.plate(V, F, slope(round_, V), lambda V: paint(colour(V), '#ffd58a', 0.8 * ease(0.0030, 0.0012, near(V))), 0.50, lambda P: bump(P) - 0.0014 * ease(0.0034, 0.0, near(P)), round_)
    W_, G_ = [], []  # the thickness of it, from each edge straight back to the hollow
    A, B_ = (V[[e[i] for e in rim]] for i in (1, 0)); back = lambda P: meet(core, P, (0, 1, 0), 0.12)
    for p, q, p2, q2 in zip(A, B_, back(A), back(B_)):
        n_ = np.cross(q - p, p2 - p); n_ /= np.linalg.norm(n_); i = len(W_); W_ += [p, q, q2, p2]; G_.append(([i, i + 1, i + 2, i + 3], n_))
    k.plate(np.array(W_), [f for f, _ in G_], np.repeat([n_ for _, n_ in G_], 4, axis=0), lambda V: mix(colour(V), '#ffe08a', 0.7 * ease(0.014, 0.034, -round_(V))), 0.28, bump); k.own_neck(0.050)
    def lit(V): g = 1 / (1 + (np.linalg.norm(V - wick, axis=1) / 0.095) ** 3); return mix(mix('#8a2a04', '#dc680e', ease(0.02, 0.32, g)), '#ffae30', ease(0.36, 0.80, g))
    V, F = net(core, *size, 0.0085); V, F, _ = punch(V, F, holes, -0.04); k.m.sheet(V, [f[::-1] for f in F], -slope(core, V), 'Glow', lit(V), 0.0, None, k.bits)  # the hollow, seen from inside
    k.m.cyl((0, -0.020, 0.078), 0.017, 0.042, 'Glow', '#a8622c', seg=18, bevel=0.004, alpha=0.0, part=k.bits); k.ball((0, -0.020, 0.118), (0.0070, 0.0070, 0.0180), 'Glow', '#f3cf86', seg=12)  # a candle
    pts, rs = [(0, 0, 0.290), (0.001, 0, 0.330), (0.010, -0.004, 0.362), (0.030, -0.009, 0.388), (0.042, -0.011, 0.396)], [0.040, 0.023, 0.018, 0.019, 0.021]
    twig = lambda P: chain(P, pts, rs, 0.012) + 0.0028 * np.abs(np.cos(np.arctan2(P[:, 0] - np.interp(P[:, 2], [0.33, 0.39], [0, 0.034]), -P[:, 1]) * 3)) ** 2
    k.solid(lambda P: np.maximum(twig(P), (P @ np.array((0.80, -0.1, 0.59))) - 0.2655), lambda V: spotted(mix('#6f7a2e', '#a08a4e', ease(0.262, 0.2652, V @ np.array((0.80, -0.1, 0.59)))), 0.7, clouds(V, (0.005, 0.005, 0.03), 3)), (-0.05, -0.05, 0.285), (0.08, 0.05, 0.43), 0.0042, 1400, 0.22, lambda P: 0.0016 * clouds(P, (0.005, 0.005, 0.04), 2))


@mask('Rubber Horse')
def Horse(k):
    line = lambda P: P[:, 2] - (0.0885 + (P[:, 1] + 0.23) * 0.25)  # where its lips meet
    def skull(P):
        d = join(egg(P, (0, 0.012, 0.215), (0.112, 0.125, 0.130)), cone(P, (0, -0.040, 0.225), (0, -0.215, 0.150), 0.094, 0.060), k=0.05)
        d = join(d, egg(P, (0, -0.232, 0.142), (0.066, 0.052, 0.050)), k=0.03); d = join(d, cone(P, (0, 0.018, 0.075), (0, 0.022, 0.20), 0.066, 0.100), k=0.05); d = join(d, neck(P), k=0.03)
        jaw = join(cone(P, (0, -0.040, 0.130), (0, -0.176, 0.062), 0.066, 0.038), egg(P, (0, -0.188, 0.056), (0.046, 0.036, 0.028)), k=0.02); d = join(d, jaw, k=0.012); Q_ = right(P)
        d = cut(d, -np.maximum(np.abs(line(P)) - 0.0015 - 0.0085 * ease(-0.13, -0.22, P[:, 1]), P[:, 1] + 0.112), k=0.007)
        d = cut(d, -egg(Q_, (0.034, -0.278, 0.160), (0.012, 0.020, 0.017), (0, 0, 24)), k=0.010); d = join(d, egg(Q_, (0.080, -0.055, 0.262), (0.036, 0.046, 0.026)), k=0.02)
        return d - 0.0030 * ease(0.010, 0.0, np.abs(egg(Q_, (0.096, -0.066, 0.252), (0.0225, 0.0325, 0.0295))) - 0.002)  # a fold of rubber round each eye
    side = lambda V: egg(right(V), (0.096, -0.066, 0.252), (0.0215, 0.0310, 0.0280))
    def colour(V):
        x, y, z = V.T; w = clouds(V, 0.03, 4); c = spotted(mix('#96592f', '#5f341d', ease(0.20, 0.05, z)), 0.30, clouds(V, 0.06, 4, 2)); c = spotted(c, 0.14, noise(V, (0.0022, 0.012, 0.010), 3)); c = paint(c, '#372520', ease(-0.160, -0.215, y + 0.045 * (w - 0.5)))
        c = paint(c, '#6d5148', 0.55 * ease(-0.268, -0.284, y) * ease(0.11, 0.13, z)); c = paint(c, '#241614', 0.8 * ease(0.0075, 0.0025, side(V))); hole = egg(right(V), (0.034, -0.278, 0.160), (0.012, 0.020, 0.017), (0, 0, 24)); c = paint(c, '#1a0f0e', ease(0.004, -0.003, hole))
        mouth = ease(0.0045, 0.0015, np.abs(line(V)) - 0.0015 - 0.0085 * ease(-0.13, -0.22, y)) * ease(-0.108, -0.114, y); c = paint(c, '#a8434a', mouth * ease(0.004, 0.010, -skull(V) + 0.007 * (np.abs(x) < 0.05)))
        blaze = ease(0.0245, 0.0220, np.abs(x + 0.006 * (noise(V, 0.02, 7) - 0.5)) * (1 + 6 * np.maximum(0, z - 0.24))) * (y < -0.03) * ease(0.166, 0.170, z + 0.012 * (noise(V, 0.012, 8) - 0.5)) * ease(0.325, 0.321, z); return paint(c, '#f1e7d5', blaze)
    def bump(P): creases = ease(0.13, 0.05, P[:, 2]) + 0.8 * ease(-0.16, -0.23, P[:, 1]); return 0.0011 * folds(P, (0.06, 0.06, 0.012), 1) * creases + 0.0004 * noise(P, (0.0022, 0.012, 0.010), 3) + 0.0004 * clouds(P, 0.004, 2, 5)
    k.head(skull, colour, lambda V: 0.34 + 0.22 * ease(-0.20, -0.24, V[:, 1]), bump, voxel=0.0052, faces=11000)
    for s in (-1, 1):
        k.ball((s * 0.096, -0.066, 0.252), (0.021, 0.030, 0.027), 'Gloss', '#fbf6ea', seg=28); k.ball((s * 0.107, -0.074, 0.252), (0.0135, 0.0190, 0.0185), 'Gloss', '#141014', seg=24); k.glint((s * 0.1165, -0.0835, 0.2600), 0.0036)
        ear = lambda P, s=s: egg(P, (s * 0.070, -0.012, 0.376), (0.016, 0.016, 0.044), (0, s * 14, 0))
        k.solid(lambda P, s=s, ear=ear: cut(egg(P, (s * 0.066, 0.010, 0.370), (0.026, 0.020, 0.062), (0, s * 14, 0)), -ear(P), k=0.005), lambda V, ear=ear: paint(spotted(mix('#6e3d22', '#8f542d', ease(0.42, 0.35, V[:, 2])), 0.2, clouds(V, 0.02, 3)), '#c08a78', ease(0.003, -0.001, ear(V))), (s * 0.07 - 0.06, -0.03, 0.29), (s * 0.07 + 0.06, 0.05, 0.45), 0.0046, 1300, 0.30)
    for i in range(6):
        x = (i - 2.5) * 0.0150; k.box((x, -0.246 + 9 * x * x, 0.097), (0.0143, 0.010, 0.021), 'Gloss', '#efe4c4', bevel=0.0035, seg=3); k.box((x * 0.82, -0.205 + 9 * x * x, 0.081), (0.0118, 0.009, 0.015), 'Gloss', '#e8dbb6', bevel=0.003, seg=3)
    crest = []  # its mane: from between the ears down the back, all of it over to one side
    for t in np.linspace(0, 1, 17): a = math.radians(-14 + 122 * min(1, t * 1.25)); crest.append((t, np.array((0, 0.018 + 0.119 * math.sin(a), 0.215 + 0.123 * math.cos(a) - max(0, t - 0.72) * 0.30)), np.array((0, math.sin(a), math.cos(a)))))
    locks = []; rnd = np.random.default_rng(5)
    for i, (t, p, out) in enumerate(crest):
        for s, l in ((-1, 1.0), (1, 0.42)): j = rnd.normal(0, 0.006, 3); locks.append(([p, p + out * 0.013 + (s * 0.020 * l, 0, -0.002), p + out * 0.010 + (s * 0.050 * l, 0.004, -0.022) + j * 0.5, p + out * 0.004 + (s * 0.066 * l, 0.006, -0.058 * l - 0.006) + j], [0.013, 0.014, 0.011, 0.003]))
    for x, l in ((-0.020, 0.8), (0.004, 1.15), (0.024, 0.9)): locks.append(([(x * 0.4, -0.010, 0.340), (x * 0.8, -0.046, 0.340), (x * 1.3, -0.082, 0.318), (x * 1.6 + 0.004, -0.104, 0.318 - 0.036 * l)], [0.014, 0.014, 0.011, 0.003]))
    mane = lambda P: join(*[chain(P, a, b, 0.006) for a, b in locks], k=0.006); hairs = lambda P: noise(P, (0.0030, 0.030, 0.030) , 4)
    def strands(P): q = P + 0.010 * (noise(P, 0.04, 6)[:, None] - 0.5); return 0.6 * noise(np.stack([q[:, 1] * 0.8 + q[:, 2] * 0.35, q[:, 0] * 0.15, q[:, 2] * 0.12], 1), 0.0022, 4) + 0.4 * noise(np.stack([q[:, 1] * 0.8 + q[:, 2] * 0.35, q[:, 0] * 0.15, q[:, 2] * 0.12], 1), 0.005, 7)
    k.solid(mane, lambda V: spotted(np.broadcast_to(rgb('#3a261b'), (len(V), 3)), 1.3, strands(V)), (-0.10, -0.14, 0.03), (0.07, 0.20, 0.38), 0.0050, 6500, 0.42, lambda P: 0.0024 * strands(P))


@mask('Shark')
def Shark(k):
    jaws = lambda P: egg(P, (0, -0.215, 0.112), (0.112, 0.175, 0.062), (-14, 0, 0))
    full = lambda P: join(join(egg(P, (0, 0.020, 0.185), (0.162, 0.165, 0.155)), egg(P, (0, -0.095, 0.226), (0.128, 0.200, 0.078), (5, 0, 0)), k=0.06), egg(P, (0, -0.075, 0.075), (0.122, 0.112, 0.050)), neck(P), k=0.035)
    gill = lambda P: np.min([np.abs(P[:, 1] - (-0.044 + i * 0.022 + 0.010 * np.sin((P[:, 2] - 0.10) * 26))) + 0.6 * np.maximum(0, np.abs(P[:, 2] - 0.170) - 0.034) for i in range(3)], axis=0) + 9 * (np.abs(P[:, 0]) < 0.08)
    def skin_(P):
        d = cut(full(P), -jaws(P), k=0.010); Q_ = right(P); return join(d, egg(P, (0, 0.070, 0.350), (0.016, 0.060, 0.085), (-32, 0, 0)), egg(Q_, (0.170, 0.060, 0.150), (0.060, 0.040, 0.013), (0, 28, 20)), k=0.022)
    def colour(V):
        up = V[:, 2] + 0.10 * np.minimum(0, V[:, 1] + 0.02) + 0.02 * np.abs(V[:, 0]) / 0.15 + 0.012 * (clouds(V, 0.05, 2) - 0.5) + 0.0035 * (noise(V, 0.006, 3) - 0.5)
        back = spotted(mix('#5f97bd', '#3b6f96', ease(0.20, 0.33, V[:, 2])), 0.26, clouds(V, 0.07, 4, 4)); back = spotted(back, 0.10, noise(V, (0.002, 0.006, 0.002), 5)); c = back * ease(0.1585, 0.1615, up)[:, None] + spotted(np.broadcast_to(rgb('#f1f3ef'), (len(V), 3)), 0.08, clouds(V, 0.05, 3, 2)) * (1 - ease(0.1585, 0.1615, up))[:, None]
        c = paint(c, '#1f3a4e', 0.85 * ease(0.0040, 0.0014, gill(V))); j = jaws(V); gum = mix('#d0646c', '#a92f3c', ease(-0.004, -0.018, full(V))); gum = gum * (1 - ease(-0.018, -0.075, full(V))[:, None]) + np.array(rgb('#5c121d')) * ease(-0.018, -0.075, full(V))[:, None]
        t = ease(0.0052, 0.0036, j)[:, None]; return c * (1 - t) + spotted(gum, 0.2, clouds(V, 0.012, 3)) * t
    bump = lambda P: np.where(jaws(P) < 0.0045, 0.0009 * clouds(P, 0.010, 2), 0.00028 * noise(P, (0.002, 0.005, 0.002), 5) + 0.0005 * clouds(P, 0.02, 2) - 0.0040 * np.exp(-(gill(P) / 0.0030) ** 2))
    k.head(skin_, colour, lambda V: np.where(jaws(V) < 0.0045, 0.66, 0.46), bump, voxel=0.0050, faces=12000)
    # Its teeth stand on the edge of the hole that the mouth makes in the head, all the way round.
    heart = np.array((0, -0.130, 0.112))
    for up, n, long in ((1, 13, 0.032), (-1, 11, 0.025)):
        rim = []
        for a in np.radians(np.linspace(-108, 108, 145)):  # from right above the middle of the mouth outwards, as far as there's something
            e = np.radians(np.linspace(86, -20, 320)) * up; way = np.stack([np.sin(a) * np.cos(e), -np.cos(a) * np.cos(e), np.sin(e)], 1); lo, hi = np.zeros(len(e)), np.full(len(e), 0.35)
            for _ in range(22): t = (lo + hi) / 2; inside = jaws(heart + way * t[:, None]) < 0; lo, hi = np.where(inside, t, lo), np.where(inside, hi, t)
            S = heart + way * lo[:, None]; g = full(S); out = np.nonzero((g[:-1] < -0.0065) & (g[1:] >= -0.0065))[0]
            if len(out): rim.append(S[out[0]])
        rim = np.array(rim); run = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(rim, axis=0), axis=1))]); at_ = np.stack([np.interp(np.linspace(0.03, 0.97, n) * run[-1], run, rim[:, i]) for i in range(3)], 1)
        for i, p in enumerate(at_): size_ = 0.72 + 0.28 * math.sin(math.pi * (i + 0.5) / n); q = p + np.array((0, 0, up * 0.007)); k.spike(q, q + np.array((0, 0.05, -up)) * (long * size_ + 0.007), 0.0105 * size_, 'Gloss', '#fdfbf2', 12)
    tongue = lambda P: egg(P, (0, -0.150, 0.0745), (0.056, 0.100, 0.0150), (-12, 0, 0)) + 0.004 * np.exp(-(P[:, 0] / 0.007) ** 2); k.solid(tongue, lambda V: spotted(mix('#e0727c', '#a93b48', ease(-0.17, -0.07, V[:, 1])), 0.25, noise(V, 0.003)), (-0.07, -0.26, 0.03), (0.07, -0.04, 0.12), 0.0055, 1300, 0.62, lambda P: 0.0006 * noise(P, 0.0032), alike=True)
    for s in (-1, 1): k.ball((s * 0.112, -0.118, 0.250), (0.013, 0.020, 0.020), 'Gloss', '#0e0e12', seg=26); k.glint((s * 0.1215, -0.1285, 0.2575), 0.0037)


@mask('Paper Bag')
def Bag(k):
    k.own_neck()
    def plain(P): tuck = 0.011 * np.maximum(0, 1 - np.abs(P[:, 1]) / 0.115) * ease(0.12, 0.39, P[:, 2]); q = P.copy(); q[:, 0] = np.abs(P[:, 0]) * (1 + 0.10 * (P[:, 2] - 0.2)) + tuck; return boxy(q, (0, 0, 0.187), (0.151, 0.123, 0.207), 0.0030)
    rough = lambda P: 0.0032 * crumpled(P, 0.075, 2) + 0.005 * (clouds(P, 0.11, 2, 3) - 0.5); whole = lambda P: plain(P) - rough(P)
    eyes = []
    for x, z, r in ((-0.060, 0.236, 0.034), (0.062, 0.232, 0.037)): eyes.append([(x + r * (1 + 0.08 * math.sin(i * 2.4) + 0.03 * math.sin(i * 5.1)) * math.cos(a), z + r * (1 + 0.08 * math.cos(i * 1.7) + 0.03 * math.cos(i * 4.3)) * math.sin(a)) for i, a in enumerate(np.linspace(0, 2 * math.pi, 23)[:-1])])
    hole = lambda P: np.minimum(*[flat(P, e) for e in eyes])
    pens = [([(x, 0.112 + 4.2 * x * x + 0.004 * math.sin(x * 50)) for x in np.linspace(-0.088, 0.088, 25)], 0.0046)] + [([(s * 0.099, 0.136), (s * 0.090, 0.147), (s * 0.076, 0.154)], 0.0040) for s in (-1, 1)] + [([(-0.099, 0.291), (-0.080, 0.302), (-0.062, 0.306), (-0.044, 0.303), (-0.026, 0.295)], 0.0052), ([(0.028, 0.284), (0.064, 0.297), (0.102, 0.314)], 0.0052)]
    lines = lambda P: np.min([stroke(P, p) - w for p, w in pens], axis=0) + 9 * (P[:, 1] > -0.09)
    def colour(V):
        c = spotted(np.broadcast_to(rgb('#cba877'), (len(V), 3)), 0.14, clouds(V, 0.06, 4)); c = spotted(c, 0.10, noise(V, (0.014, 0.014, 0.0016), 2)); c = spotted(c, 0.07, noise(V, (0.0018, 0.0018, 0.020), 5)); tip = np.array((0.35, 0.0, 0.94)) * 0.0012; lean = lambda size, seed: (crumpled(V - tip, size, seed) - crumpled(V + tip, size, seed)) * size / 0.0024; c = np.clip(c * (1 + 0.075 * np.clip(lean(0.075, 6), -1.5, 1.5) + 0.028 * np.clip(lean(0.030, 9), -1.5, 1.5))[:, None], 0, 1); dark = cells(V, 0.015, 8); c = paint(c, '#8a6236', 0.6 * ease(0.10, 0.06, dark[0]) * (dark[2] > 0.5))
        h = hole(V) + 0.0016 * (noise(V, 0.007, 4) - 0.5); c = paint(c, '#f3dfb8', ease(0.0044, 0.0028, h) * (V[:, 1] < -0.09)); return paint(c, '#2b2523', 0.93 * ease(0.0009, -0.0009, lines(V) + 0.0006 * (noise(V, 0.004, 6) - 0.5)))
    def bump(P):
        crease = lambda d, w=0.0018: np.exp(-(d / w) ** 2); f = 0.0052 * crumpled(P, 0.075, 6) + 0.0012 * crumpled(P, 0.030, 9) + 0.00015 * noise(P, (0.014, 0.014, 0.0016), 2); f = f - 0.0011 * crease(P[:, 2] - 0.300 - 0.002 * noise(P, 0.05)) - 0.0009 * crease(P[:, 2] - 0.128)
        return f - 0.0011 * crease(P[:, 1]) * (np.abs(P[:, 0]) > 0.13) + 0.0009 * ease(0.0050, 0.0, hole(P)) * (P[:, 1] < -0.09)
    a, b, tall = 26, 22, 30; ring = [(-1 + 2 * i / a, -1) for i in range(a)] + [(1, -1 + 2 * i / b) for i in range(b)] + [(1 - 2 * i / a, 1) for i in range(a)] + [(-1, 1 - 2 * i / b) for i in range(b)]; n = len(ring); X = np.array(ring) * (0.151, 0.123)
    V = np.concatenate([np.column_stack([X, np.full(n, z)]) for z in np.linspace(0.056, 0.392, tall)]); F = [[j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i] for j in range(tall - 1) for i in range(n)]; last = (tall - 1) * n; at_ = {tuple(np.round(p, 5)): last + i for i, p in enumerate(ring)}; V = V.tolist()
    for j in range(b + 1):
        for i in range(a + 1):
            q = tuple(np.round((-1 + 2 * i / a, -1 + 2 * j / b), 5))
            if q not in at_: at_[q] = len(V); V.append([q[0] * 0.151, q[1] * 0.123, 0.394])
    grid = lambda i, j: at_[tuple(np.round((-1 + 2 * i / a, -1 + 2 * j / b), 5))]; F += [[grid(i, j), grid(i + 1, j), grid(i + 1, j + 1), grid(i, j + 1)] for j in range(b) for i in range(a)]; V = settle(whole, np.array(V), 8); n0 = len(V); teeth = V[:n].copy(); teeth[:, 2] = np.where(np.arange(n) % 2, 0.053, 0.040); V = np.concatenate([V, teeth]); F += [[n0 + i, n0 + (i + 1) % n, (i + 1) % n, i] for i in range(n)]  # its lower edge is cut in teeth
    nor = slope(whole, V); nor[n0:] = nor[:n]; k.m.sheet(V[:n0] - nor[:n0] * 0.0025, F[:-n], nor[:n0], 'Cloth', '#100c0a', 0.0, None, k.bits); k.box((0, 0, 0.0575), (0.286, 0.230, 0.002), 'Cloth', '#0d0a09')  # it's dark in there
    V, F, _ = punch(V, F, eyes, -0.09); nor = slope(whole, V); k.plate(V, F, nor, colour, 0.14, bump, whole)


@mask('TV Head')
def Telly(k):
    k.own_neck(); k.box((0, 0.005, 0.202), (0.372, 0.235, 0.300), 'Wood', '#8c5a36', bevel=0.020, seg=4); k.box((0, 0.130, 0.205), (0.270, 0.060, 0.215), 'Plastic', '#26242a', bevel=0.024, seg=3)
    k.box((0, -0.113, 0.202), (0.352, 0.016, 0.280), 'Plastic', '#d8cdb4', bevel=0.007, seg=3); k.box((-0.040, -0.120, 0.206), (0.252, 0.014, 0.226), 'Plastic', '#201e24', bevel=0.006, seg=3)
    glass = lambda P: join(boxy(P, (-0.040, -0.118, 0.206), (0.112, 0.012, 0.099), 0.010), np.maximum(egg(P, (-0.040, 0.130, 0.206), (0.330, 0.275, 0.330)), boxy(P, (-0.040, -0.12, 0.206), (0.110, 0.05, 0.097), 0.02)), k=0.004)
    def screen(V): r = np.hypot((V[:, 0] + 0.040) / 0.112, (V[:, 2] - 0.206) / 0.099); return spotted(mix('#12414f', '#04121a', ease(0.15, 1.15, r)), 0.34, 0.5 + 0.5 * np.sin(V[:, 2] * 2 * math.pi / 0.0055))
    k.solid(glass, screen, (-0.17, -0.18, 0.09), (0.09, -0.09, 0.32), 0.0050, 3000, 0.93, keep=lambda c: c[1] < -0.1)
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
    socket = lambda P: egg(right(P), (0.043, -0.152, 0.199), (0.0225, 0.0300, 0.0125), (0, 8, 0))
    def shape(P):
        d = join(egg(P, (0, 0.020, 0.205), (0.158, 0.150, 0.160)), egg(P, (0, 0.045, 0.310), (0.075, 0.095, 0.075)), k=0.06); d = join(d, cone(P, (-0.070, -0.108, 0.232), (0.070, -0.108, 0.232), 0.033, 0.033), k=0.030)
        d = join(d, egg(P, (0, -0.120, 0.115), (0.100, 0.082, 0.070)), k=0.035); d = join(d, egg(P, (0, -0.176, 0.163), (0.046, 0.022, 0.022)), k=0.018); d = join(d, neck(P), k=0.045); d = cut(d, -socket(P), k=0.010)
        Q_ = right(P); d = cut(d, -egg(Q_, (0.019, -0.199, 0.161), (0.010, 0.013, 0.008)), k=0.007); d = d + 0.0030 * np.exp(-((P[:, 2] - (0.100 + 2.6 * P[:, 0] ** 2)) / 0.0065) ** 2) * ease(0.074, 0.060, np.abs(P[:, 0])) * (P[:, 1] < -0.09)
        return join(d, cut(egg(Q_, (0.160, 0.010, 0.195), (0.020, 0.030, 0.036)), -egg(Q_, (0.178, -0.004, 0.196), (0.012, 0.018, 0.024)), k=0.006), k=0.010)
    def bare(V): x, y, z = V.T; mug = -np.logaddexp(-9 * np.hypot(x / 0.100, (z - 0.112) / 0.080), -9 * np.hypot(x / 0.110, (z - 0.206) / 0.055)) / 9; return ease(1.12, 0.92, mug) * ease(-0.045, -0.075, y) + ease(0.146, 0.155, np.abs(x)) * ease(0.060, 0.045, np.abs(z - 0.195)) * ease(0.05, 0.03, y)
    crown, up = (0, 0.060, 0.375), (0, 0.10, 1)
    clump = lambda P: combed(P, crown, up, 0.026, 0.055, 3, 1.0)[0]; hairs = lambda P: combed(P, crown, up, 0.0048, 0.030, 5, 1.5); fine_ = lambda P: combed(P, crown, up, 0.0022, 0.022, 7, 1.5)
    skin_ = lambda P: ease(0.42, 0.58, bare(P) + 0.55 * (0.5 - hairs(P)[0])); fur = lambda P: (1 - np.clip(bare(P), 0, 1)) * ease(0.0, 0.05, P[:, 2])
    furry = lambda P: shape(P) - (0.003 + 0.0085 * clump(P)) * fur(P)
    def colour(V):
        a, s = hairs(V); b, t = fine_(V); c = mix('#1f1d1f', '#716c69', np.clip(0.18 + 0.50 * a * b + 0.45 * clump(V) * a, 0, 1)); c = spotted(c, 0.55, 0.5 * s + 0.5 * t); x, y, z = V.T
        f = spotted(mix('#6a5a54', '#8a766c', ease(0.055, 0.02, np.hypot(x, z - 0.125) - 0.03)), 0.35, clouds(V, 0.025, 4)); f = paint(f, '#2c2220', 0.75 * ease(0.010, 0.001, socket(V))); f = paint(f, '#1c1312', ease(0.0045, -0.001, egg(right(V), (0.019, -0.199, 0.161), (0.010, 0.013, 0.008))))
        f = paint(f, '#1d1413', 0.92 * ease(0.0042, 0.0016, np.abs(z - (0.100 + 2.6 * x * x))) * ease(0.072, 0.064, np.abs(x)) * (y < -0.10)); k_ = skin_(V)[:, None]; return c * (1 - k_) + f * k_
    def bump(P): b = skin_(P); return (1 - b) * (0.0030 * hairs(P)[0] + 0.0012 * fine_(P)[0]) + b * (0.0011 * folds(P, (0.045, 0.045, 0.0085), 2) * (0.35 + ease(0.055, 0.02, np.abs(P[:, 2] - 0.185))) + 0.0006 * clouds(P, 0.0045, 2, 4))
    k.head(furry, colour, lambda V: 0.36 + 0.12 * skin_(V), bump, voxel=0.0052, faces=15000)
    for s in (-1, 1): k.ball((s * 0.043, -0.1265, 0.199), (0.0170, 0.0140, 0.0145), 'Gloss', '#c8781e', seg=26); k.ball((s * 0.0425, -0.1375, 0.199), (0.0088, 0.0045, 0.0088), 'Gloss', '#0d0a0a', seg=18); k.glint((s * 0.0425 - 0.0035, -0.1415, 0.2028), 0.0021)


@mask('Frog')
def Frog(k):
    line = lambda P: P[:, 2] - (0.128 + 1.5 * P[:, 0] ** 2); there = lambda P: ease(0.030, 0.012, P[:, 1])
    def shape(P):
        Q_ = right(P); d = join(egg(P, (0, -0.012, 0.165), (0.186, 0.168, 0.124)), egg(P, (0, 0.02, 0.10), (0.130, 0.120, 0.085)), k=0.05); d = join(d, egg(Q_, (0.092, -0.050, 0.268), (0.058, 0.056, 0.056)), k=0.022); d = join(d, neck(P), k=0.035)
        d = d - 0.0045 * np.exp(-((np.abs(line(P)) - 0.0075) / 0.0060) ** 2) * there(P)  # its lips
        return d
    nose = lambda P: egg(right(P), (0.018, -0.176, 0.190), (0.0050, 0.012, 0.0036), (0, 25, 0)); slit = lambda P: np.exp(-(line(P) / 0.0021) ** 2) * there(P)
    spots = [(p, np.array(p[:3])) for p in ((0.03, 0.05, 0.285, 0.028), (-0.052, 0.075, 0.262, 0.023), (0.105, 0.078, 0.235, 0.024), (-0.128, 0.045, 0.222, 0.020), (0.0, 0.135, 0.225, 0.026), (-0.09, 0.125, 0.19, 0.022), (0.085, 0.135, 0.175, 0.019), (0.0, -0.035, 0.288, 0.016), (-0.028, -0.095, 0.268, 0.009), (0.036, -0.100, 0.262, 0.007), (0.155, 0.02, 0.205, 0.013), (-0.150, -0.030, 0.215, 0.010))]
    dot = lambda V: np.min([np.linalg.norm(V - settle(shape, c[None], 6)[0], axis=1) - p[3] for p, c in spots], axis=0) + 0.004 * (noise(V, 0.016, 5) - 0.5); warts = lambda P: ease(0.42, 0.10, cells(P, 0.016, 4)[0]) * (cells(P, 0.016, 4)[2] > 0.55) * ease(0.0, 0.03, line(P))
    def colour(V):
        l = V[:, 2] - (0.128 + 1.5 * V[:, 0] ** 2) * (1 - ease(-0.010, 0.230, V[:, 1]) ** 1.15); g = spotted(mix('#4fae35', '#79cc45', ease(0.17, 0.30, V[:, 2])), 0.30, clouds(V, 0.05, 4)); d = dot(V); g = paint(g, '#a6e05c', 0.65 * ease(0.0050, 0.0030, d)); g = paint(g, '#2f7a2b', ease(0.0010, -0.0004, d)); g = paint(g, '#a2dd62', 0.5 * warts(V))
        b = spotted(mix('#f1f3bd', '#d6e08a', ease(0.10, 0.02, V[:, 2])), 0.14, clouds(V, 0.03, 4, 3)); t = ease(-0.0007, 0.0007, l)[:, None]; c = b * (1 - t) + g * t; c = paint(c, '#16351a', ease(0.0036, 0.0016, np.abs(line(V))) * ease(0.026, 0.016, V[:, 1])); c = paint(c, '#1c4a1a', 0.85 * ease(0.0046, 0.0014, egg(right(V), (0.094, -0.076, 0.274), (0.041, 0.040, 0.041)))); return paint(c, '#143414', ease(0.0014, -0.0006, nose(V)))
    k.head(shape, colour, lambda V: np.where(line(V) > 0, 0.62, 0.48), lambda P: 0.0011 * warts(P) + 0.0005 * clouds(P, 0.008, 2) - 0.0030 * slit(P) - 0.0016 * ease(0.002, -0.001, nose(P)), voxel=0.0052, faces=11000)
    for s in (-1, 1): k.ball((s * 0.094, -0.076, 0.274), (0.041, 0.040, 0.041), 'Gloss', '#f6c832', seg=32); k.ball((s * 0.096, -0.109, 0.274), (0.0265, 0.0105, 0.0150), 'Gloss', '#121410', seg=26); k.glint((s * 0.096 - 0.009, -0.1180, 0.2805), 0.0042)


@mask('Rubber Duck')
def Duck(k):
    shape = lambda P: join(egg(P, (0, 0.004, 0.190), (0.166, 0.160, 0.160)), egg(P, (0, 0.010, 0.095), (0.120, 0.115, 0.075)), neck(P), egg(P, (0, 0.050, 0.352), (0.020, 0.040, 0.026), (38, 0, 0)), k=0.045)
    k.head(shape, lambda V: spotted(mix('#ffd426', '#ffb70c', ease(0.16, 0.05, V[:, 2])), 0.07, clouds(V, 0.05, 3)), 0.58, lambda P: 0.0006 * np.exp(-(P[:, 0] / 0.0011) ** 2) * ease(-0.05, 0.0, P[:, 1]) + 0.0009 * clouds(P, 0.06, 2), faces=8000)  # where the two halves of the mould met
    def bill(P): Q_ = right(P); a = cut(egg(P, (0, -0.150, 0.150), (0.076, 0.098, 0.030), (-7, 0, 0)), -egg(P, (0, -0.30, 0.215), (0.09, 0.10, 0.045)), k=0.02); a = cut(a, -egg(Q_, (0.017, -0.212, 0.1775), (0.0042, 0.0075, 0.006)), k=0.004); return join(a, egg(P, (0, -0.140, 0.118), (0.058, 0.076, 0.020), (10, 0, 0)), k=0.004)
    k.solid(bill, lambda V: paint(spotted(mix('#f98a22', '#e8640f', ease(0.150, 0.118, V[:, 2])), 0.10, clouds(V, 0.03, 3)), '#7a2c08', ease(0.002, -0.001, egg(right(V), (0.017, -0.212, 0.1775), (0.0042, 0.0075, 0.006)))), (-0.10, -0.27, 0.07), (0.10, -0.03, 0.21), 0.0045, 6000, 0.55, lambda P: 0.0006 * clouds(P, 0.03, 2), alike=True)
    for s in (-1, 1): k.ball((s * 0.064, -0.137, 0.226), (0.024, 0.014, 0.032), 'Gloss', '#141216', seg=30); k.ball((s * 0.064 - 0.006, -0.1488, 0.2375), (0.0064, 0.003, 0.0085), 'Glow', GLINT, seg=14)


@mask('Luchador')
def Luchador(k):
    tight = lambda P: join(kid.smooth_face(P) - 0.006, egg(P, (0, -0.146, 0.146), (0.024, 0.022, 0.019)), k=0.018); shape = lambda P: join(tight(P), neck(P) - 0.001, k=0.045)
    gold, white = '#eda91c', '#f6f2e6'; F_ = tight; bolt = [(x, z - 0.018) for x, z in ((-0.022, 0.355), (0.022, 0.355), (0.020, 0.290), (0.040, 0.262), (0.014, 0.262), (0.0, 0.222), (-0.014, 0.262), (-0.040, 0.262), (-0.020, 0.290))]
    flame = [(0.018, 0.168), (0.030, 0.150), (0.066, 0.140), (0.090, 0.112), (0.094, 0.146), (0.124, 0.140), (0.108, 0.172), (0.138, 0.196), (0.110, 0.204), (0.122, 0.246), (0.090, 0.226), (0.056, 0.224), (0.028, 0.208)]; lips = circle(0, 0.091, 0.062, 0.032)
    near = lambda P: np.minimum(np.minimum(flat(P, bolt), flat(right(P), flame)), flat(P, lips)) + 9 * (P[:, 1] > -0.02); seam = lambda P: np.where(P[:, 1] > 0.0, np.abs(np.abs(P[:, 0]) - 0.052 - 0.10 * np.maximum(0, 0.2 - P[:, 2])), 9.0)
    def stitch(P): run_ = P[:, 0] * 0.55 + P[:, 2]; a = np.abs(near(P) - 0.0052); run = np.arctan2(P[:, 2] - 0.18, np.abs(P[:, 0]) - 0.06) * 14; return ease(0.0010, 0.0005, a) * (np.abs(np.sin(run)) > 0.35), ease(0.0010, 0.0005, np.abs(seam(P) - 0.0045)) * (np.sin(P[:, 2] * 700) > -0.2)
    def colour(V): a, b = stitch(V); c = spotted(mix('#2468dc', '#1747a4', ease(0.12, 0.03, V[:, 2])), 0.16, clouds(V, 0.05, 3)); c = paint(c, '#0f2c66', 0.7 * ease(0.0016, 0.0006, seam(V))); return paint(c, '#d9e4ff', 0.75 * np.maximum(a, b))
    weave = lambda P: np.sin(P[:, 0] * 2600) * np.sin(P[:, 2] * 2600)
    k.head(shape, colour, 0.62, lambda P: 0.0006 * np.maximum(*stitch(P)) - 0.0012 * ease(0.0022, 0.0, seam(P)) + 0.0010 * folds(P, (0.09, 0.09, 0.016), 4) * ease(0.085, 0.04, P[:, 2]) + 0.0010 * clouds(P, 0.05, 2) - 0.0008 * ease(0.004, 0.0, near(P)), faces=9000)
    k.lay(F_, bolt, 'Gloss', gold, lift=0.0018)
    for s in (-1, 1):
        f = lambda pts: [(s * x, z) for x, z in (pts if s > 0 else pts[::-1])]
        k.lay(F_, f(flame), 'Gloss', gold, lift=0.0018); k.lay(F_, f(circle(0.057, 0.180, 0.032, 0.0325)), 'Gloss', '#c8242c', lift=0.0032); k.lay(F_, f(circle(0.057, 0.180, 0.0255, 0.0270)), 'Gloss', white, lift=0.0044)
        p = Vector(arc_on(F_, [(0.056 * s, 0.178)])[0]); k.ball(tuple(p + Vector((0, 0.001, 0))), (0.0135, 0.0085, 0.0190), 'Gloss', '#141216', seg=24); k.glint(tuple(p + Vector((-0.004, -0.0066, 0.0065))), 0.0032)
    k.lay(F_, lips, 'Gloss', gold, lift=0.0018); k.lay(F_, circle(0, 0.091, 0.052, 0.0235), 'Skin', '#d9a07a', lift=0.0036)
    k.tube(arc_on(F_, [(x, 0.0845 + 5.5 * x * x) for x in np.linspace(-0.034, 0.034, 9)], 0.0040), [0.001, 0.003, 0.0038, 0.004, 0.004, 0.004, 0.0038, 0.003, 0.001], 'Paint', '#7a2c28')
    back = lambda x, z: tuple(meet(shape, [(x, 0.45, z)], (0, -1, 0))[0] + (0, 0.003, 0)); k.tube([back(0, z) for z in np.linspace(0.075, 0.300, 14)], 0.0085, 'Cloth', '#10307a', seg=8, smooth_path=1)
    for i in range(7): z = 0.095 + i * 0.030; [k.tube([back(s * x, z + 0.024 * (x + 0.022) / 0.044) for x in np.linspace(-0.022, 0.022, 5)], 0.0036, 'Cloth', white, seg=6, smooth_path=1) for s in (-1, 1)]


@mask('Disco Ball')
def Disco(k):
    k.own_neck(); mid = Vector((0, 0, 0.196)); R = 0.172; k.ball(tuple(mid), R - 0.003, 'Steel', '#3a3c44', seg=48); rnd = np.random.default_rng(4); n = 25; tiles = {'Mirror': ([], [], []), 'Glow': ([], [], [])}
    for i in range(n):
        a, b = math.pi * (i + 0.06) / n, math.pi * (i + 0.94) / n; across = max(3, round(2 * n * math.sin((a + b) / 2)))
        for j in range(across):
            u, v = 2 * math.pi * (j + 0.06) / across, 2 * math.pi * (j + 0.94) / across; q = [np.array((math.sin(p) * math.cos(w), math.sin(p) * math.sin(w), math.cos(p))) for p, w in ((a, u), (b, u), (b, v), (a, v))]
            x, y = rnd.normal(0, 0.00085, 2); tilt = (x + y, y - x, -x - y, x - y); luck = rnd.random(); caught = luck < 0.22; V, F, C = tiles['Glow' if caught else 'Mirror']  # flat, but each looks a little elsewhere. Some have just caught a lamp
            tint = ('#b9b4a6', '#a8b4c4', '#c0a2b4', '#9fc0be', '#c6b48a')[rnd.integers(5)] if caught else ('#ffffff', '#ffffff', '#dfe8ff', '#ffd9f0', '#d2f4ff', '#fff0c8')[rnd.integers(6)]
            s = len(V); V += [tuple(np.array(mid) + p * (R + t)) for p, t in zip(q, tilt)]; C += [np.array(rgb(tint)) * ((0.74 if luck < 0.06 else 0.30 + 1.2 * luck) if caught else 1)] * 4; F.append((s, s + 1, s + 2, s + 3))
    for mat, (V, F, C) in tiles.items(): k.m.sheet(V, F, None, mat, np.array(C), 0.0, None, k.bits, smooth=False)
    k.m.cyl((0, 0, 0.374), 0.030, 0.026, 'Steel', '#c9ccd2', bevel=0.004, alpha=0.0, part=k.bits); k.m.ring((0, 0, 0.400), 0.015, 0.0035, 'Steel', '#c9ccd2', rot=(90, 0, 0), alpha=0.0, part=k.bits)
    ball = lambda P: egg(P, tuple(mid), (R, R, R))
    for s in (-1, 1): k.lay(ball, circle(s * 0.066, 0.216, 0.052, 0.036)[::s], 'Gloss', '#0c0c10', lift=0.004, high=0.007, rings=8); k.tube([tuple(p) for p in settle(ball, np.array([(s * math.sin(a) * R, -math.cos(a) * R, 0.226) for a in np.radians((38, 55, 75, 95))]), out=0.008)], 0.0045, 'Plastic', '#0c0c10')
    for s in (-1, 1): k.tube(arc_on(ball, circle(s * 0.066, 0.216, 0.052, 0.036, 33, 0, 360.001), 0.006), 0.0042, 'Plastic', '#141418', smooth_path=0, seg=8)
    k.tube(arc_on(ball, [(-0.024, 0.226), (-0.012, 0.2315), (0.012, 0.2315), (0.024, 0.226)], 0.008), 0.0050, 'Plastic', '#141418')


@mask('Alien')
def Alien(k):
    hole = lambda P: egg(right(P), (0.0105, -0.128, 0.137), (0.0036, 0.012, 0.0058), (0, -14, 0)); lip = lambda P: np.abs(P[:, 2] - (0.093 + 4 * P[:, 0] ** 2)) + 9 * np.maximum(0, np.maximum(np.abs(P[:, 0]) - 0.026, P[:, 1] + 0.06))
    def shape(P): d = join(join(egg(P, (0, 0.020, 0.248), (0.176, 0.170, 0.142)), egg(P, (0, -0.030, 0.135), (0.098, 0.096, 0.100)), k=0.09), egg(P, (0, -0.112, 0.068), (0.032, 0.022, 0.022)), neck(P) + 0.003, k=0.035); d = join(d, egg(P, (0, -0.108, 0.140), (0.020, 0.022, 0.024)), k=0.03); return d
    veins = lambda P: ease(0.965, 0.995, folds(P + 0.02 * noise(P, 0.03, 9)[:, None], 0.070, 3)) * ease(0.24, 0.31, P[:, 2]) * ease(-0.06, 0.02, P[:, 1])
    def colour(V):
        c = spotted(mix('#86c284', '#bfe9a8', ease(0.14, 0.36, V[:, 2])), 0.22, clouds(V, 0.06, 4)); m = cells(V, 0.030, 6); c = paint(c, '#5f9a68', 0.55 * ease(0.46, 0.30, m[0] + 0.25 * (noise(V, 0.010) - 0.5)) * (m[2] > 0.45) * ease(-0.04, 0.05, V[:, 1])); c = paint(c, '#5fa07c', 0.6 * veins(V))
        c = paint(c, '#4c7f55', 0.45 * ease(0.020, 0.0, np.abs(flat(right(V), eye_)) + 9 * (V[:, 1] > 0))); return paint(c, '#2f5a3a', np.maximum(ease(0.0016, -0.0008, hole(V)), 0.85 * ease(0.0026, 0.0010, lip(V))))
    c0, r0 = (0.067, 0.196), math.radians(33); eye_ = [(c0[0] + x * math.cos(r0) - z * math.sin(r0), c0[1] + x * math.sin(r0) + z * math.cos(r0)) for x, z in circle(0, 0, 0.058, 0.036, 48)]
    k.head(shape, colour, 0.46, lambda P: 0.0009 * veins(P) - 0.0018 * ease(0.0022, -0.0012, hole(P)) - 0.0022 * np.exp(-(lip(P) / 0.0020) ** 2) + 0.0005 * clouds(P, 0.007, 2) + 0.0009 * folds(P, (0.06, 0.06, 0.012), 6) * ease(0.09, 0.03, P[:, 2]), voxel=0.0054, faces=10000)
    for s in (-1, 1):
        k.lay(shape, [(s * x, z) for x, z in eye_[::s]], 'Gloss', '#0b0b10', lift=0.001, high=0.020, dome=True, rings=9)
        p = arc_on(shape, [(s * 0.075 + 0.014, 0.224)], 0.0168)[0]; k.ball(tuple(p), (0.0080, 0.003, 0.0050), 'Glow', GLINT, seg=14)


@mask('Cheeseburger')
def Burger(k):
    k.own_neck(); wob = lambda n, h: (lambda P: h * np.cos(np.arctan2(P[:, 0], -P[:, 1]) * n)); r_ = lambda P: np.hypot(P[:, 0], P[:, 1])
    def puck(P, z, r, half, rr): q = np.stack([r_(P) - (r - rr), np.abs(P[:, 2] - z) - (half - rr)], 1); return np.linalg.norm(np.maximum(q, 0), axis=1) + np.minimum(q.max(1), 0) - rr
    k.m.cyl((0, 0, 0.140), 0.143, 0.120, 'Cloth', '#2a130a', seg=32, alpha=0.0, part=k.bits); low, high = (-0.23, -0.23, 0.0), (0.23, 0.23, 0.38); edge = lambda c: math.hypot(c[0], c[1]) > 0.140  # what's between the layers nobody sees
    top = lambda P: cut(egg(P, (0, 0, 0.196), (0.186, 0.186, 0.160)), 0.196 - P[:, 2], k=0.022); crust = lambda P: 0.0007 * clouds(P, 0.012, 3) + 0.0009 * folds(P, 0.05, 2)
    def bun(V): c = mix('#f1c67c', '#c9772c', ease(0.200, 0.262, V[:, 2] + 0.020 * (clouds(V, 0.04, 3) - 0.5))); c = spotted(paint(c, '#9c4f1a', 0.55 * ease(0.29, 0.36, V[:, 2] + 0.05 * (clouds(V, 0.05, 3, 5) - 0.5))), 0.20, clouds(V, 0.014, 3, 2)); return c
    k.solid(lambda P: puck(P, 0.060, 0.176, 0.034, 0.024), lambda V: spotted(mix('#c87a30', '#f0c680', ease(0.060, 0.086, V[:, 2] + 0.008 * (clouds(V, 0.03, 3) - 0.5))), 0.20, clouds(V, 0.014, 3, 4)), low, high, 0.0070, 2600, 0.44, crust, keep=lambda c: c[2] < 0.088 or edge(c), alike=True)
    k.solid(top, bun, low, high, 0.0064, 4200, 0.52, crust, keep=lambda c: c[2] > 0.206 or edge(c), alike=True)
    grit = lambda P: clouds(P, 0.011, 3, 7); meat = lambda P: puck(P, 0.119, 0.186, 0.026, 0.020) + wob(23, 0.0014)(P) + wob(9, 0.002)(P) + 0.009 * (clouds(P, 0.022, 2, 3) - 0.5)
    k.solid(meat, lambda V: paint(spotted(mix('#7a4426', '#4a2412', ease(0.10, 0.14, V[:, 2])), 0.9, grit(V)), '#1f0f08', 0.7 * ease(0.60, 0.72, clouds(V, 0.03, 3, 9))), low, high, 0.0055, 5000, lambda V: 0.34 + 0.30 * grit(V), lambda P: 0.0045 * grit(P) + 0.0010 * noise(P, 0.0035, 8), keep=edge, alike=True)
    lift = lambda P: (wob(11, 0.0080)(P) + wob(27, 0.0035)(P)) * ease(0.140, 0.200, r_(P)); veins = lambda P: ease(0.90, 0.99, folds(np.stack([np.cos(np.arctan2(P[:, 0], -P[:, 1])) * 0.2, np.sin(np.arctan2(P[:, 0], -P[:, 1])) * 0.2, r_(P) * 0.35], 1), 0.016, 2))
    k.solid(lambda P: puck(P - np.stack([0 * P[:, 0], 0 * P[:, 0], lift(P)], 1), 0.186, 0.203 + 0.003 * noise(P, 0.02, 3) , 0.0062, 0.0058) * 0.7, lambda V: spotted(paint(mix('#c6e88a', '#62b530', ease(0.165, 0.196, r_(V))), '#d2efa0', 0.55 * veins(V)), 0.25, clouds(V, 0.02, 3)), low, high, 0.0046, 8000, 0.50, lambda P: 0.0009 * veins(P) + 0.0010 * clouds(P, 0.010, 2), keep=edge, alike=True)
    k.solid(lambda P: puck(P, 0.170, 0.186, 0.0115, 0.009), lambda V: spotted(np.broadcast_to(rgb('#d93a2b'), (len(V), 3)), 0.25, clouds(V, 0.02, 3)), low, high, 0.0060, 1800, 0.74, keep=edge, alike=True)
    def cheese(P):  # a square slice, soft enough to hang down over the edge
        x, y = np.abs(P[:, 0] * C45 + P[:, 1] * S45), np.abs(P[:, 0] * S45 - P[:, 1] * C45); r = r_(P); over = np.maximum(0, r - 0.176); steep = 2.0 * over / np.sqrt(over ** 2 + 0.012 ** 2); fall = 2.0 * (np.sqrt(over ** 2 + 0.012 ** 2) - 0.012)
        side = cut(np.maximum(x, y) - 0.167, r - 0.225, k=0.03); q = np.stack([side + 0.0055, np.abs(P[:, 2] - (0.1485 - fall)) / np.sqrt(1 + steep ** 2) - 0.0004], 1); return (np.linalg.norm(np.maximum(q, 0), axis=1) + np.minimum(q.max(1), 0) - 0.0055) * 0.8
    k.solid(cheese, lambda V: spotted(mix('#ffc62e', '#f7a916', ease(0.14, 0.09, V[:, 2])), 0.10, clouds(V, 0.03, 3)), low, high, 0.0040, 7000, 0.56, lambda P: 0.0007 * clouds(P, 0.025, 2), keep=edge, alike=True)
    rnd = np.random.default_rng(3); spots = []
    for _ in range(900):
        a, f = rnd.uniform(0, 2 * math.pi), math.radians(rnd.uniform(4, 68)); d = np.array((math.sin(f) * math.cos(a), math.sin(f) * math.sin(a), math.cos(f)))
        if d[0] > 0.09 and len(spots) < 24 and all(d @ o < 0.975 for o in spots) and not (d[1] < -0.55 and abs(d[0]) < 0.75): spots.append(d)
    for d, a in [(d * (s, 1, 1), s * a) for d, a in [(d, rnd.uniform(0, 180)) for d in spots] for s in (1, -1)]:
        p = meet(top, [np.array((0, 0, 0.2)) + d * 0.4], -d)[0]; q = (Vector(d).to_track_quat('Z', 'Y').to_matrix() @ turn(z=a).to_3x3()).to_euler(); k.ball(tuple(p + d * 0.0006), (0.0042, 0.0070, 0.0030), 'Plastic', '#fbeecb', seg=10, rot=[math.degrees(v) for v in q])
    for s in (-1, 1): k.eye(top, s * 0.056, 0.262, 0.036, look=(-s * 0.10, -0.10))


def carve(m, name):
    """One of them, from scratch: see maskbake.py."""
    k = Mask(m, name); NAMES[name][1](k); return k


def Masks(m, names=None):
    """The finished ones, as maskbake.py left them, painted."""
    d = np.load(os.path.join(HERE, 'masks.npz')); keys = sorted({k.rsplit('|', 1)[0] for k in d.files if '|' in k}); wanted = {'Mask' + n + b for n in names or NAMES for b in ('', 'Bits')}; m.stiff |= wanted & set(d['stiff'].tolist())
    for key in keys:
        part, mat = key.split('|')
        if part not in wanted: continue
        v, n, f, uv, c, s, e, i, o = (d[f'{key}|{x}'] for x in ('v', 'n', 'f', 'uv', 'c', 's', 'e', 'i', 'o')); at_ = np.cumsum(n)[:-1]
        m.bins[(part, mat)] = dict(v=[tuple(p) for p in v.tolist()], f=[q.tolist() for q in np.split(f.astype(int), at_)], uv=[tuple(p) for p in uv.tolist()], c=[tuple(p) for p in (c / 255).tolist()], s=s.tolist(), e={tuple(p) for p in e.tolist()}, g=[])
        if len(i): m.normals[(part, mat)] = dict(zip(i.tolist(), o.tolist()))
    return m
