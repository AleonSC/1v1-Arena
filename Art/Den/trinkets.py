"""What they wear round their neck and wrists. All of it bends like clothes do, so everything here is made in the body's own space: the hips are
at 0, it looks along -y, and their left hand is at +x (see kid.py).

What lies on a shirt has to lie on that one, so each necklace is there three times: Neck<Name>Tee, ...Hoodie and ...Jacket. Wrists come
bare (Wrist<Name>L) or with a cuff to go over (Wrist<Name>CuffL). Most are on their left one only. DenKid.cs and people.py pick them.
trinketcheck.py says whether any of it goes through a mask, or hands through it.
"""
from soft import *
import kid
from kid import MAIN, TRIM, W, on_arm, SIDE, WRIST

GOLD, SILVER = '#e8b43c', '#c9ced4'
tilt = lambda deg: np.array((0, -math.sin(math.radians(deg)), math.cos(math.radians(deg))))  # the way a collar leans


# ---------------------------------------------------------------- what a necklace lies on

def bump(P, mid, way, low, high, out):
    """How much a collar adds there."""
    s = (P - np.asarray(mid, float)) @ way; return out * ease(low - 0.004, low, s) * (1 - ease(high, high + 0.004, s))


def on_tee(P): return kid.tee(P) - bump(P, (0, 0.004, 0.373), tilt(16), -0.012, 0.009, 0.0056)
def on_hoodie(P): return kid.hoodie(P)  # the hood lies on top of it
def on_jacket(P):
    """With the zip, its puller and the collar that stands up."""
    zip_ = 0.0048 * (1 - ease(0.0040, 0.0070, np.abs(P[:, 0]))) * (P[:, 1] < 0); d = kid.jacket(P) - np.maximum(zip_, 0.0032 * (1 - ease(0.013, 0.018, np.abs(P[:, 0]))) * (P[:, 1] < 0))
    stand = stack(P, [(0.32, 0.082, 0.080, 0.006), (0.38, 0.072, 0.073, 0.004), (0.44, 0.079, 0.080, 0.002)]) - 0.004; return np.minimum(d, np.maximum(stand, P[:, 2] - 0.412))


# How deep the neckline is and how the way round the neck goes: spots from behind their neck to where it turns down in front.
FITS = {
    'Tee': (on_tee, [(0, 0.085, 0.368), (0.036, 0.074, 0.366), (0.066, 0.044, 0.362), (0.078, 0.004, 0.353), (0.071, -0.036, 0.338)], 0.0),
    'Hoodie': (on_hoodie, [(0, 0.085, 0.362), (0.036, 0.076, 0.360), (0.066, 0.046, 0.358), (0.080, 0.004, 0.352), (0.074, -0.038, 0.336)], 0.5),
    'Jacket': (on_jacket, [(0, 0.092, 0.362), (0.040, 0.080, 0.360), (0.072, 0.048, 0.357), (0.086, 0.004, 0.350), (0.078, -0.040, 0.334)], 0.45),
}
SHORT = {'Tee': 0.318, 'Hoodie': 0.306, 'Jacket': 0.312}  # how low something lies in front that goes just round the neck


def pieces(V, F):
    """What hangs together: (numbers of its faces, how many of its edges have a face on one side only, how much is in it: less than 0 if it's inside out)."""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    key = {}; same = [key.setdefault(tuple(p), len(key)) for p in np.round(V, 6).tolist()]; P = np.zeros((len(key), 3)); P[same] = V; F = [[same[i] for i in f] for f in F]
    a, b = np.array([(p, q) for f in F for p, q in zip(f, f[1:] + f[:1])]).T; _, of = connected_components(coo_matrix((np.ones(len(a)), (a, b)), (len(P), len(P)))); lots = {}
    for i, f in enumerate(F): lots.setdefault(of[f[0]], []).append(i)
    for fs in lots.values():
        edges = {(p, q) for i in fs for p, q in zip(F[i], F[i][1:] + F[i][:1])}; T = np.array([(P[F[i][0]], P[F[i][k]], P[F[i][k + 1]]) for i in fs for k in range(1, len(F[i]) - 1)]); T = T - T.mean((0, 1))
        yield fs, sum((q, p) not in edges for p, q in edges), np.einsum('ij,ij->i', T[:, 0], np.cross(T[:, 1], T[:, 2])).sum() / 6


def outside(m, part):
    """Every face of what's closed looks out of it: Unity leaves out those that look away."""
    for (p, mat), b in m.bins.items():
        if p != part: continue
        starts = np.cumsum([0] + [len(f) for f in b['f']])
        for fs, open_, much in pieces(np.array(b['v']), b['f']):
            for i in fs if not open_ and much < 0 else ():
                b['f'][i] = b['f'][i][::-1]; q = slice(starts[i], starts[i + 1])
                for k in ('uv', 'c'): b[k][q] = b[k][q][::-1]


def run(P):
    """How far along a line each of its spots is."""
    return np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))])


def every(P, step, closed=False):
    """Spots at the same distance from each other all along a line. step: about how far."""
    s = run(P); n = max(2, round(s[-1] / step)); at_ = np.linspace(0, s[-1], n + 1)[:n if closed else None]; return np.stack([np.interp(at_, s, P[:, i]) for i in range(3)], 1)


def round_neck(fit, low, out, wide=1.0, gap=0.0):
    """The way round their neck and down to `low` in front, on what they wear, `out` above it. gap: how far from the middle it stops in front.
    From the right of that round the back to the left of it; without a gap it's a ring, whose first spot is its last."""
    shape, back, _ = FITS[fit]; side = np.array(back) * (wide, 1, 1); z0 = side[-1][2]
    front = [(max(gap, side[-1][0] * (1 - t) ** 0.62), -0.4, z0 + (low - z0) * t ** 0.92) for t in (0.22, 0.42, 0.60, 0.76, 0.90, 1.0)]
    front = meet(shape, np.array(front), (0, 1, 0)); half = np.concatenate([side, front]); half[-1][0] = gap
    line = np.concatenate([(half * (-1, 1, 1))[::-1], half[1:]]); P, _ = kit.spline([Vector(p) for p in line], [1.0] * len(line), 10); P = np.array(P)
    for _ in range(3): P = settle(shape, P, 4, out); P[1:-1] = P[1:-1] * 0.5 + (P[:-2] + P[2:]) * 0.25  # and smooth, whatever creases there are
    P = settle(shape, every(P, 0.004), 3, out); return P


def hung(fit, z, out=0.0, x=0.0):
    """A place on their chest to put something flat: its middle is 0, up is z and away from them is -y."""
    shape = FITS[fit][0]; near = np.array([(x + dx, -0.4, z + dz) for dx in (-0.016, 0, 0.016) for dz in (-0.020, 0, 0.020)]); P = meet(shape, near, (0, 1, 0)); n_ = slope(kid.tee, P).mean(0); n_[0] = 0 if x == 0 else n_[0]; n_ /= np.linalg.norm(n_)
    d = ((P - P[4]) @ n_).max(); p = P[4] + n_ * (d + out); back = -n_; up = np.array((0, 0, 1.0)) - back * back[2]; up /= np.linalg.norm(up); side = np.cross(back, up)
    return Matrix(((side[0], back[0], up[0], p[0]), (side[1], back[1], up[1], p[1]), (side[2], back[2], up[2], p[2]), (0, 0, 0, 1)))


def along(m, P, step, put, closed=True):
    """put(i, n) makes one of something at 0, whose way along the line is z and out from their body is -y; it's there again every `step`."""
    Q_ = every(P, step, closed); n = len(Q_); t = np.gradient(np.concatenate([Q_[-1:], Q_, Q_[:1]]) if closed else Q_, axis=0); t = t[1:-1] if closed else t; keep = m.place
    out = slope(kid.tops, Q_)
    for i in range(n):
        z = Vector(t[i]).normalized(); y = -Vector(out[i]); y = (y - z * y.dot(z)).normalized(); x = y.cross(z)
        m.place = keep @ Matrix(((x[0], y[0], z[0], Q_[i][0]), (x[1], y[1], z[1], Q_[i][1]), (x[2], y[2], z[2], Q_[i][2]), (0, 0, 0, 1))); put(i, n)
    m.place = keep; return n


def ringed(P):
    """One without a gap, from behind their neck round to there again: that's where its ends meet."""
    P = P[:-1]; i = int(np.argmax(P[:, 1])); return np.concatenate([P[i:], P[:i + 2]])


def cord(m, P, r, mat, col, alpha=0.0, seg=7): m.tube([tuple(p) for p in every(P, 0.007)], r, mat, col, seg=seg, alpha=alpha)


def links(m, P, long, thick, mat, col, alpha=0.0, seg=10, sides=5, flat=0.72):
    """A chain: every other link stands on its edge."""
    def link(i, n):
        bm = bmesh.new(); rings = []; r = long * 0.62
        for k in range(seg):
            a = k * 2 * math.pi / seg; c = Vector((math.cos(a) * r * flat, 0, math.sin(a) * r)); d = Vector((math.cos(a), 0, math.sin(a)))
            rings.append([bm.verts.new(c + d * math.cos(b) * thick + Vector((0, math.sin(b) * thick, 0))) for b in (j * 2 * math.pi / sides for j in range(sides))])
        for k in range(seg):
            for j in range(sides): bm.faces.new((rings[k][j], rings[k][(j + 1) % sides], rings[(k + 1) % seg][(j + 1) % sides], rings[(k + 1) % seg][j]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, mat, col, turn(z=48 if i % 2 else -42), smooth=80, alpha=alpha)
    along(m, P, long, link, False)


def flat_(y=0.0): return Matrix(((1, 0, 0, 0), (0, 0, -1, y), (0, 1, 0, 0), (0, 0, 0, 1)))  # an outline drawn in x and z, that comes out towards -y
def disc(m, r, deep, mat, col, y=0.0, c=(0, 0), seg=32, bevel=0.0012, alpha=0.0): m.cyl((c[0], y - deep / 2, c[1]), r, deep, mat, col, rot=(90, 0, 0), seg=seg, bevel=bevel, alpha=alpha, smooth=50)
def around(r, n, a0=0.0, a1=360.0, c=(0, 0)): return [(c[0] + r * math.cos(a), c[1] + r * math.sin(a)) for a in np.radians(np.linspace(a0, a1, n))]
def hoop(m, z, r, thick, mat, col, y=-0.003, rot=(0, 0, 0), alpha=0.0): m.ring((0, y, z), r, thick, mat, col, seg=14, sides=6, rot=rot, alpha=alpha)


# ---------------------------------------------------------------- necklaces

def Puka(m, fit, low):
    P = round_neck(fit, SHORT[fit] + 0.006, 0.0052); cord(m, ringed(P), 0.0018, 'Cloth', '#4a3a2c'); tones = ('#f6efe0', '#fbf7ee', '#ece0c8', '#f6efe0', '#fffdf6', '#e6d6b8')
    m_ = np.random.default_rng(3)
    def shell(i, n):
        r = 0.0072 + 0.0007 * m_.random(); m.lathe([(r * 0.82, -0.0029), (r, -0.0014), (r, 0.0014), (r * 0.82, 0.0029)], 'Gloss', '#7a4a2a' if i % 9 == 4 else tones[i % 6], seg=8, rot=(8 * m_.random() - 4, 8 * m_.random() - 4, 0), alpha=0.0, smooth=50)
    along(m, P, 0.0066, shell)


BIG = 1.35  # small things have to be seen from across the room


def YinYang(m, fit, low):
    cord(m, round_neck(fit, low + 0.030 * BIG, 0.0028, gap=0.003), 0.0028, 'Leather', '#17171a'); keep = m.place; m.place = hung(fit, low, 0.0016) @ scale(BIG); r = 0.0245
    hoop(m, r + 0.004, 0.0052, 0.0013, 'Steel', SILVER, -0.0036, (0, 90, 0)); disc(m, r, 0.0062, 'Gloss', '#f8f6f0', 0.0)
    half = around(r * 0.93, 25, 90, 270) + around(r * 0.465, 13, -90, 90, (0, -r * 0.465))[1:] + around(r * 0.465, 13, -90, -270, (0, r * 0.465))[1:-1]
    m.slab(half, 0.0012, 'Gloss', '#141417', m=flat_(-0.0060), alpha=0.0); m.ring((0, -0.0050, 0), r, 0.0017, 'Steel', SILVER, seg=32, sides=8, rot=(90, 0, 0), alpha=0.0)
    disc(m, r * 0.15, 0.0010, 'Gloss', '#f8f6f0', -0.0070, (0, -r * 0.465), 14, 0.0003); disc(m, r * 0.15, 0.0016, 'Gloss', '#141417', -0.0060, (0, r * 0.465), 14, 0.0003); m.place = keep


def DogTags(m, fit, low):
    P = round_neck(fit, low + 0.026 * BIG, 0.0032); along(m, P, 0.0080, lambda i, n: m.lathe([(0.0017, -0.0028), (0.0033, 0), (0.0017, 0.0028)], 'Steel', SILVER, seg=6, smooth=80, alpha=0.0)); cord(m, P, 0.0010, 'Steel', SILVER, seg=4); keep = m.place
    for i, (x, a, y) in enumerate(((-0.008, 9, 0.0010), (0.007, -13, 0.0042))):
        m.place = hung(fit, low, y) @ move(0, 0, 0.026 * BIG) @ turn(y=a) @ scale(BIG) @ move(0, 0, -0.026); w, h, c = 0.0125, 0.0225, 0.010
        pts = [(sx * (w - c) + c * math.cos(t), sz * (h - c) + c * math.sin(t)) for sx, sz, a0 in ((1, 1, 0), (-1, 1, 90), (-1, -1, 180), (1, -1, 270)) for t in np.radians(np.linspace(a0, a0 + 90, 6))]
        m.slab(pts, 0.0022, 'Steel', SILVER, m=flat_(0), bevel=0.0006, alpha=0.0)
        m.tube([(p, -0.0021, q) for p, q in pts + pts[:1]], 0.0011, 'Rubber' if i else 'Steel', '#1c1c20' if i else '#dfe3e6', seg=5, caps=False, alpha=0.0)
        for k, wide in enumerate((0.0150, 0.0125, 0.0160, 0.0090)): m.box(((wide - 0.016) / 2, -0.0023, 0.008 - k * 0.0058), (wide, 0.0008, 0.0018), 'Steel', '#7d8288', alpha=0.0)
    m.place = keep


def Whistle(m, fit, low):
    P = round_neck(fit, low + 0.027 * BIG, 0.0030, gap=0.002); m.tube([tuple(p) for p in every(P, 0.007)], 0.0046, 'Cloth', W, seg=8, flat=0.55, alpha=MAIN); keep = m.place; m.place = hung(fit, low, 0.0012) @ scale(BIG)
    hoop(m, 0.0235, 0.0050, 0.0012, 'Steel', SILVER, -0.0070, (0, 90, 0)); r = 0.0140
    m.cyl((-0.004, -0.0085, 0.000), r, 0.0150, 'Steel', SILVER, rot=(90, 0, 0), seg=28, bevel=0.0018, alpha=0.0, smooth=50); m.box((0.0130, -0.0085, 0.0090), (0.0330, 0.0150, 0.0095), 'Steel', SILVER, bevel=0.0016, alpha=0.0)
    m.box((0.0060, -0.0085, 0.0140), (0.0075, 0.0118, 0.0010), 'Plastic', '#1a1a1d', alpha=0.0); m.box((0.0300, -0.0085, 0.0090), (0.0012, 0.0110, 0.0055), 'Plastic', '#1a1a1d', alpha=0.0)
    m.cyl((-0.004, -0.0164, 0.000), 0.0062, 0.0012, 'Gloss', W, rot=(90, 0, 0), seg=20, alpha=MAIN); m.cyl((-0.004, -0.0085, 0.0155), 0.0030, 0.0040, 'Steel', SILVER, seg=10, alpha=0.0); m.place = keep


def Tooth(m, fit, low):
    cord(m, round_neck(fit, low + 0.020 * BIG, 0.0030, gap=0.003), 0.0030, 'Leather', '#4a2f1c'); keep = m.place; m.place = hung(fit, low, 0.0014) @ scale(BIG)
    for s in (-1, 1): m.ball((s * 0.0150, -0.0040, 0.0260), 0.0052, 'Gloss', '#2f8f8a', seg=12, alpha=0.0); m.ball((s * 0.0240, -0.0036, 0.0320), 0.0042, 'Wood', '#8a5a34', seg=10, alpha=0.0)
    tooth = [(-0.0170, 0.0170), (-0.0110, 0.0205), (0.0, 0.0175), (0.0110, 0.0205), (0.0170, 0.0170), (0.0140, 0.0060), (0.0095, -0.0080), (0.0055, -0.0190), (0.0015, -0.0270), (-0.0035, -0.0190), (-0.0085, -0.0075), (-0.0140, 0.0060)]
    bm = bmesh.new(); mid = bm.verts.new((0.0005, -0.0086, 0.0010)); behind = [bm.verts.new((x, 0, z)) for x, z in tooth]; edge = [bm.verts.new((x, -0.0024, z)) for x, z in tooth]; inner = [bm.verts.new((x * 0.62, -0.0072, z * 0.66)) for x, z in tooth]; n = len(tooth)
    for i in range(n): k = (i + 1) % n; bm.faces.new((edge[i], edge[k], inner[k], inner[i])); bm.faces.new((inner[i], inner[k], mid)); bm.faces.new((behind[i], behind[k], edge[k], edge[i]))
    bm.faces.new(behind); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, 'Gloss', '#f4ecd8', smooth=70, alpha=0.0)
    m.box((0, -0.0050, 0.0170), (0.0350, 0.0090, 0.0068), 'Leather', '#6b4527', bevel=0.0026, alpha=0.0)
    for x in (-0.010, -0.003, 0.004, 0.011): m.box((x, -0.0096, 0.0170), (0.0016, 0.0012, 0.0078), 'Leather', '#3a2416', alpha=0.0)
    m.place = keep


def BowTie(m, fit, low):
    """Right under the chin, on a band round the collar."""
    z = {'Tee': 0.350, 'Hoodie': 0.322, 'Jacket': 0.344}[fit]
    if fit != 'Hoodie':
        shape = FITS[fit][0]; mid, way = np.array((0, 0.004, 0.366 if fit == 'Tee' else 0.372)), tilt(16 if fit == 'Tee' else 12); d, r = loop(shape, mid, way, (1, 0, 0), 0, 56)
        m.tube([tuple(p) for p in np.concatenate([mid + d * (r + 0.0012)[:, None]] * 2)[:57]], 0.0052, 'Cloth', W, seg=8, flat=0.4, alpha=MAIN); z = float((mid + d * r[:, None])[np.argmin((mid + d * r[:, None])[:, 1])][2])
    keep = m.place; m.place = hung(fit, z, 0.0050 if fit != 'Hoodie' else 0.0155)
    for s in (-1, 1):
        bm = bmesh.new(); rows = []; n = 22
        for t in np.linspace(0, 1, 9):
            hi = 0.0085 + 0.0145 * ease(0.0, 0.9, t); deep = 0.0042 + 0.0052 * math.sin(math.pi * min(1, 0.12 + t * 0.88)); row = []
            for i in range(n):
                a = i * 2 * math.pi / n; c, q = math.cos(a), math.sin(a); fold = 1 - 0.24 * (1 - t) * (0.5 + 0.5 * math.cos(3 * a)); row.append(bm.verts.new((s * (0.004 + 0.043 * t - 0.0045 * t * (1 - abs(q))), -0.0060 + math.copysign(abs(c) ** 0.8, c) * deep * fold, math.copysign(abs(q) ** 0.75, q) * hi)))
            rows.append(row)
        for a, b in zip(rows, rows[1:]):
            for i in range(n): bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
        bm.faces.new(rows[0]); bm.faces.new(rows[-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, 'Cloth', W, smooth=58, alpha=MAIN)
        for x, h in ((0.018, 0.004), (0.031, -0.006), (0.036, 0.009), (0.022, -0.011)): m.ball((s * x, -0.0153 + 0.004 * abs(x - 0.028) / 0.01, h), (0.0030, 0.0012, 0.0030), 'Cloth', W, seg=10, alpha=TRIM)
    m.box((0, -0.0085, 0), (0.0150, 0.0135, 0.0185), 'Cloth', W, bevel=0.0045, seg=3, alpha=MAIN); m.place = keep


def Medal(m, fit, low):
    shape = FITS[fit][0]; P = round_neck(fit, low + 0.032, 0.0, gap=0.004, wide=1.02); pts = [tuple(p) for p in every(P, 0.012)]
    for off, col in ((-0.0066, '#c8302a'), (0.0, '#f4f0e6'), (0.0066, '#2c4f9c')):
        q = np.array(pts); t = np.gradient(q, axis=0); t /= np.linalg.norm(t, axis=1, keepdims=True); side = np.cross(t, slope(shape, q)); m.tube([tuple(p) for p in settle(shape, q + side * off, 3, 0.0016)], 0.0037, 'Cloth', col, seg=6, flat=1.0, alpha=0.0)
    keep = m.place; m.place = hung(fit, low - 0.006, 0.0020); r = 0.0290
    m.slab([(-0.0125, 0.0480), (-0.0060, 0.0290), (0.0060, 0.0290), (0.0125, 0.0480)][::-1], 0.0040, 'Cloth', '#c8302a', m=flat_(-0.0006), bevel=0.0010, alpha=0.0); m.box((0, -0.0045, 0.0305), (0.0170, 0.0052, 0.0060), 'Steel', GOLD, bevel=0.0018, alpha=0.0)
    m.lathe([(0, 0), (r * 0.97, 0), (r, 0.0014), (r, 0.0056), (r * 0.95, 0.0070), (r * 0.86, 0.0068), (r * 0.82, 0.0052), (0, 0.0052)], 'Steel', GOLD, rot=(90, 0, 0), seg=44, alpha=0.0, caps=False)
    m.slab([(-0.0085, 0.0085), (-0.0060, 0.0050), (-0.0024, 0.0078), (-0.0024, -0.0105), (-0.0075, -0.0105), (-0.0075, -0.0150), (0.0080, -0.0150), (0.0080, -0.0105), (0.0032, -0.0105), (0.0032, 0.0155), (-0.0010, 0.0155)], 0.0024, 'Steel', '#fff0b8', m=flat_(-0.0050), bevel=0.0006, alpha=0.0)
    for a in range(-150, 151, 25):
        if abs(a) > 20: m.box((r * 0.72 * math.sin(math.radians(a)), -0.0054, -r * 0.72 * math.cos(math.radians(a)) * -1), (0.0024, 0.0016, 0.0062), 'Steel', '#c98f22', rot=(0, a + 35, 0), alpha=0.0)
    m.place = keep


def Dollar(m, fit, low):
    P = round_neck(fit, low + 0.034, 0.0050); n = len(P); t = np.gradient(P, axis=0); t /= np.linalg.norm(t, axis=1, keepdims=True); up = slope(FITS[fit][0], P); side = np.cross(t, up); turns = run(P) / 0.0165 * 2 * math.pi  # a rope: two strands round each other
    for k in range(2): a = (turns + k * math.pi)[:, None]; m.tube([tuple(p) for p in P + (up * np.cos(a) + side * np.sin(a)) * 0.0032], 0.0037, 'Steel', GOLD, seg=6, alpha=0.0)
    keep = m.place; m.place = hung(fit, low - 0.012, 0.0030); hoop(m, 0.0400, 0.0072, 0.0024, 'Steel', GOLD, -0.0046, (0, 90, 0))
    S = [(0.0165, 0.0170), (0.0120, 0.0230), (0.0040, 0.0262), (-0.0060, 0.0258), (-0.0140, 0.0215), (-0.0168, 0.0145), (-0.0140, 0.0072), (-0.0050, 0.0022), (0.0050, -0.0022), (0.0140, -0.0072), (0.0168, -0.0145), (0.0140, -0.0215), (0.0060, -0.0258), (-0.0040, -0.0262), (-0.0120, -0.0230), (-0.0165, -0.0170)]
    m.tube([(x * 1.08, -0.0060, z * 1.05) for x, z in S], 0.0056, 'Steel', GOLD, seg=10, smooth_path=4, alpha=0.0)
    for x in (-0.0042, 0.0042): m.box((x, -0.0052, 0), (0.0036, 0.0060, 0.0740), 'Steel', GOLD, bevel=0.0012, alpha=0.0)
    for i in (1, 4, 6, 8, 10, 13): m.ball((S[i][0] * 1.08, -0.0112, S[i][1] * 1.05), (0.0024, 0.0016, 0.0024), 'Gloss', '#ffffff', seg=8, alpha=0.0)
    m.place = keep


def Bandana(m, fit, low):
    """A folded cloth: a roll round the neck, and a corner that hangs down in front."""
    shape = FITS[fit][0]; P = round_neck(fit, SHORT[fit] + 0.014, 0.0070); way = every(ringed(P), 0.008); n_ = len(way)
    for turned, thick in ((0.0, 0.0098), (math.pi, 0.0092)):  # two folds that lie half round each other
        t = np.gradient(way, axis=0); t /= np.linalg.norm(t, axis=1, keepdims=True); o = slope(shape, way); side = np.cross(t, o); a = (np.linspace(0, 5 * 2 * math.pi, n_) + turned)[:, None]
        m.tube([tuple(p) for p in way + side * np.cos(a) * 0.0050 + o * np.sin(a) * 0.0018], thick, 'Cloth', W, seg=9, alpha=MAIN)
    back = way[0]; m.ball(tuple(back + (0, 0.004, 0)), (0.0150, 0.0110, 0.0130), 'Cloth', W, seg=12, alpha=MAIN)  # the knot
    edge = P[P[:, 1] < -0.020]; edge = edge[np.argsort(edge[:, 0])]; edge = edge[np.abs(edge[:, 0]) < 0.078]; n, k = 27, 15; us = np.linspace(-1, 1, n); x0 = us * np.abs(edge[:, 0]).max(); z0 = np.interp(x0, edge[:, 0], edge[:, 2]); tip = 0.166; V = []
    for j in range(k):
        v = j / (k - 1); x = x0 * (1 - v ** (1.38 if fit == 'Hoodie' else 1.10) * 0.985); z = z0 * (1 - v) + (tip + 0.010 * np.abs(us)) * v; at_ = meet(shape, np.stack([x, np.full(n, -0.4), z], 1), (0, 1, 0))
        lift = 0.0034 + 0.0040 * (1 - v) + 0.0036 * np.sin(math.pi * v) * (0.6 + 0.5 * np.cos(us * 7.5)) * (1 - 0.6 * np.abs(us))
        if fit == 'Hoodie': lift += 0.0030 * math.sin(math.pi * min(v * 1.3, 1))  # over the ends of its strings
        V.append(at_ + slope(shape, at_) * lift[:, None])
    V = np.concatenate(V); bm = bmesh.new(); vs = [bm.verts.new(p) for p in V]
    for j in range(k - 1):
        for i in range(n - 1): a = j * n + i; bm.faces.new([vs[q] for q in (a, a + n, a + n + 1, a + 1)])
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.0022); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, 'Cloth', W, smooth=75, alpha=MAIN)
    grid = V.reshape(k, n, 3); keep = m.place
    for v, us_, r in ((0.20, (-0.72, -0.36, 0.0, 0.36, 0.72), 0.0052), (0.36, (-0.60, -0.20, 0.20, 0.60), 0.0052), (0.52, (-0.50, 0.0, 0.50), 0.0050), (0.67, (-0.36, 0.36), 0.0046), (0.81, (0.0,), 0.0044)):  # its spots
        for u in us_:
            i, j = (u + 1) / 2 * (n - 1), v * (k - 1); a, b = int(i), int(j); c = (grid[b, a] * (1 - i + a) + grid[b, a + 1] * (i - a)) * (1 - j + b) + (grid[b + 1, a] * (1 - i + a) + grid[b + 1, a + 1] * (i - a)) * (j - b)
            o = np.cross(grid[b, a + 1] - grid[b, a], grid[b + 1, a] - grid[b, a]); o /= np.linalg.norm(o) * (1 if o[1] < 0 else -1); m.place = keep @ Matrix.Translation(Vector(c + o * 0.0010)) @ Vector(o).to_track_quat('Z', 'Y').to_matrix().to_4x4()
            m.lathe([(r, -0.0016), (r, 0.0002), (r * 0.82, 0.0008), (0, 0.0010)], 'Cloth', W, seg=12, alpha=TRIM, caps=False)
    m.place = keep


def Heart(m, fit, low):
    P = round_neck(fit, low + 0.026 * BIG, 0.0030, gap=0.002); links(m, P, 0.0098, 0.0015, 'Steel', GOLD, seg=7, sides=3); keep = m.place; m.place = hung(fit, low, 0.0014) @ scale(BIG); hoop(m, 0.0225, 0.0046, 0.0012, 'Steel', GOLD, -0.0030, (0, 90, 0))
    beat = lambda t: (0.0225 * math.sin(t) ** 3, 0.00140 * (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) + 0.0025)  # broken down the middle: the other half is somebody else's
    crack = [(0.0030, 0.0070), (-0.0035, 0.0030), (0.0035, -0.0030), (-0.0025, -0.0095), (0.0015, -0.0150)]
    for s, mat, col, a in ((-1, 'Gloss', '#e8385a', 0.0),):
        half = [beat(t) for t in np.linspace(-0.06, -math.pi + 0.03, 24)]; m.slab((half + crack[::-1]), 0.0066, mat, col, m=flat_(0), bevel=0.0014, alpha=a)
    half = [(x - 0.0004, z) for x, z in half]; m.tube([(x, -0.0056, z) for x, z in half], 0.0015, 'Steel', GOLD, seg=6, alpha=0.0); m.tube([(0, -0.0030, 0.0150), (0, -0.0030, 0.0205)], 0.0014, 'Steel', GOLD, seg=6, alpha=0.0); m.place = keep


def Candy(m, fit, low):
    P = round_neck(fit, SHORT[fit] - 0.004, 0.0054); cord(m, ringed(P), 0.0012, 'Rubber', '#f4f0e8'); tones = ('#f7a8c4', '#fbe58a', '#a8dcf0', '#b8e6a0', '#f9c08a', '#d8b8f0')
    def sweet(i, n): m.lathe([(0.0062, -0.0043), (0.0078, -0.0024), (0.0078, 0.0024), (0.0062, 0.0043)], 'Plastic', tones[(i * 5 + i // 6) % 6], seg=10, alpha=0.0, smooth=50)
    along(m, P, 0.0098, sweet)


def Clock(m, fit, low):
    """It's always eight past ten."""
    links(m, round_neck(fit, low + 0.044, 0.0042), 0.0118, 0.0021, 'Steel', GOLD, seg=8, sides=4); keep = m.place; m.place = hung(fit, low - 0.012, 0.0022); r = 0.0460; hoop(m, r + 0.006, 0.0085, 0.0024, 'Steel', GOLD, -0.0060, (0, 90, 0))
    m.lathe([(0, 0), (r * 0.94, 0), (r, 0.0030), (r, 0.0085), (r * 0.96, 0.0120), (r * 0.90, 0.0122), (r * 0.87, 0.0092), (0, 0.0090)], 'Steel', W, rot=(90, 0, 0), seg=48, alpha=MAIN, caps=False); disc(m, r * 0.875, 0.0008, 'Gloss', '#fbf8ee', -0.0088, seg=44, bevel=0.0)
    for h in range(12): a = math.radians(h * 30); big = h % 3 == 0; m.box((r * 0.74 * math.sin(a), -0.0099, r * 0.74 * math.cos(a)), (0.0036 if big else 0.0020, 0.0008, 0.0092 if big else 0.0056), 'Gloss', '#17171b', rot=(0, h * 30, 0), alpha=0.0)
    for a, long, wide, y in ((304, 0.0200, 0.0042, -0.0104), (48, 0.0300, 0.0030, -0.0112)): t = math.radians(a); m.box((long * 0.42 * math.sin(t), y, long * 0.42 * math.cos(t)), (wide, 0.0008, long), 'Gloss', '#17171b', rot=(0, a, 0), alpha=0.0)
    disc(m, 0.0032, 0.0030, 'Gloss', '#d8261c', -0.0098, seg=14, bevel=0.0005); m.box((0.0100 * math.sin(math.radians(170)), -0.0118, 0.0100 * math.cos(math.radians(170))), (0.0012, 0.0007, 0.0300), 'Gloss', '#d8261c', rot=(0, 170, 0), alpha=0.0); m.place = keep


def Lei(m, fit, low):
    P = round_neck(fit, 0.262, 0.0105, wide=1.04); cord(m, ringed(P), 0.0050, 'Cloth', '#3f8a4a', seg=6); tones = ('#f0569a', '#ffd34a', '#ff8a4a', '#fbf6f0', '#b56ae0'); hearts = ('#ffe07a', '#e0602a', '#ffe9a0', '#ffc23a', '#ffe9a0'); r_ = np.random.default_rng(11)
    def flower(i, n):
        a0 = r_.random() * 72; c = (i * 2 + i // 5) % 5; keep = m.place; lean = (r_.random() - 0.5) * 46, (r_.random() - 0.5) * 60
        for k in range(5):
            m.place = keep @ turn(x=lean[0], z=lean[1]) @ turn(y=-(a0 + k * 72)) @ move(0.0105, -0.0040, 0) @ turn(x=90); m.lathe([(0, 0), (1.0, 0.0), (0.80, 0.70), (0, 1.0)], 'Cloth', tones[c], seg=8, size=(0.0092, 0.0068, 0.0046), smooth=80, alpha=0.0, caps=False)
        m.place = keep @ turn(x=lean[0], z=lean[1]); m.lathe([(1.0, 0.0), (0.80, 0.70), (0, 1.0)], 'Cloth', hearts[c], c=(0, -0.0070, 0), rot=(90, 0, 0), seg=8, size=(0.0040, 0.0040, 0.0050), smooth=80, alpha=0.0, caps=False); m.place = keep
    along(m, P, 0.0205, flower)


LOW = 0.206  # the middle of what hangs in front: under the strap of a guitar, and above what's in their lap
NECKS = {f.__name__: f for f in (Puka, YinYang, DogTags, Whistle, Tooth, BowTie, Medal, Dollar, Bandana, Heart, Candy, Clock, Lei)}


def Necks(m, names=None, fits=tuple(FITS)):
    for name in names or NECKS:
        for fit in fits: m.part = 'Neck' + name + fit; m.calm[m.part] = FITS[fit][2]; NECKS[name](m, fit, LOW); outside(m, m.part)


# ---------------------------------------------------------------- wrists

def cuff(P): return np.minimum(chain(P, [on_arm(0.30), on_arm(0.40)], [0.0355, 0.0325]) - 0.0060, kid.hoodie(P))


class Wrist:
    """Where something goes round their left wrist: far enough up the arm that a hand can turn without pulling at it. a: the way round, 0 is the back of their hand."""
    def __init__(self, fit): self.fit = fit; self.shape, self.s = (kid.arm, WRIST - 0.038) if fit == '' else (cuff, WRIST - 0.043)

    def ring(self, ds=0.0, out=0.0, n=48):
        """Spots all round, from the back of the hand on: how far each is from the arm's middle is what makes it fit."""
        mid = on_arm(self.s + ds); back = np.array((C45, 0, S45)); a = np.arange(n) * 2 * math.pi / n; d = np.cos(a)[:, None] * back + np.sin(a)[:, None] * SIDE * -1; t = np.full(n, 0.080)
        for _ in range(60): t = t - np.maximum(self.shape(mid + d * t[:, None]), -0.02) * 0.8
        t = np.maximum(t, (np.roll(t, 1) + np.roll(t, -1)) / 2); return mid + d * (t + out)[:, None]

    def strap(self, m, wide, thick, mat, col=W, alpha=0.0, n=48, ds=0.0, soft=0.25, keep=None, sink=0.004, bulge=0.0):
        """A band. col: one colour, or a function of (which way round, 0 to 1; how far across, 0 to 1) for each of its squares. keep: which way round it is at all. bulge: how much thicker in the middle."""
        cross = 8 if callable(col) else 2; edge = [(-0.5, -sink), (-0.5, thick * (1 - soft) * 0.75), (-0.5 + soft * 0.2, thick)] ; mids = [(-0.5 + soft * 0.2 + (1 - soft * 0.4) * k / cross, thick + bulge * math.sin(math.pi * k / cross)) for k in range(1, cross)]
        rows = edge + mids + [(-x, h) for x, h in edge[::-1]]; V = [self.ring(ds + x * wide, h, n) for x, h in rows]; cols = {}; bm_ = {}
        for j in range(len(rows) - 1):
            for i in range(n):
                if keep and not keep((i + 0.5) / n): continue
                c = col((i + 0.5) / n, min(1, max(0, (rows[j][0] + rows[j + 1][0]) / 2 + 0.5))) if callable(col) else col; bm_.setdefault(c, []).append((j, i))
        for c, faces in bm_.items():
            bm = bmesh.new(); vs = {}; at_ = lambda j, i: vs.setdefault((j, i % n), None) or vs.__setitem__((j, i % n), bm.verts.new(V[j][i % n])) or vs[(j, i % n)]
            for j, i in faces: bm.faces.new((at_(j, i), at_(j + 1, i), at_(j + 1, i + 1), at_(j, i + 1)))
            bm.normal_update(); f = bm.faces[:] ; q = f[0]; q = max(f, key=lambda f_: abs(f_.normal.dot(Vector(np.array(f_.calc_center_median()) - on_arm(self.s)))));
            if q.normal.dot(Vector(np.array(q.calc_center_median()) - on_arm(self.s))) < 0: bmesh.ops.reverse_faces(bm, faces=f)
            m.add(bm, mat, c, smooth=52, alpha=alpha)

    def face(self, out=0.0, a=0.0, ds=0.0):
        """A place on top of their wrist for a watch: away from the arm is -y, and up, as they read it, is z. a: degrees round from the back of the hand."""
        t = math.radians(a); d = np.array((C45, 0, S45)) * math.cos(t) - SIDE * math.sin(t); r = [float((self.ring(ds + k, 0.0, 72)[int(round(a / 5)) % 72] - on_arm(self.s + ds + k)) @ d) for k in (-0.012, 0, 0.012)]
        lean = (r[2] - r[0]) / 0.024; p = on_arm(self.s + ds) + d * ((r[0] + 2 * r[1] + r[2]) / 4 + out); d = d - ALONG * lean; d /= np.linalg.norm(d); x = -ALONG - d * (-ALONG @ d); x /= np.linalg.norm(x); y = -d; z = np.cross(x, y)
        return Matrix(((x[0], y[0], z[0], p[0]), (x[1], y[1], z[1], p[1]), (x[2], y[2], z[2], p[2]), (0, 0, 0, 1)))



SEG = {'0': 'abcdef', '1': 'bc', '2': 'abged', '3': 'abgcd', '4': 'fgbc', '5': 'afgcd', '6': 'afgedc', '7': 'abc', '8': 'abcdefg', '9': 'abcfgd'}
def digits(m, words, h, y, col, mat='Gloss'):
    """The time, as a cheap watch has it: 1:08."""
    w = h * 0.52; t = h * 0.13; x = -sum(h * 0.30 if c == ':' else w * 1.42 for c in words) / 2; bars = dict(a=(0.5, 1, 1), d=(0.5, 0, 1), g=(0.5, 0.5, 1), b=(1, 0.75, 0), c=(1, 0.25, 0), e=(0, 0.25, 0), f=(0, 0.75, 0))
    for c in words:
        if c == ':':
            for k in (0.3, 0.7): m.box((x + h * 0.10, y, h * (k - 0.5)), (t, 0.0005, t), mat, col, alpha=0.0)
            x += h * 0.30; continue
        for s in SEG[c]: u, v, lies = bars[s]; m.box((x + w * u, y, h * (v - 0.5)), (w * 0.86 if lies else t, 0.0005, t if lies else h * 0.42), mat, col, alpha=0.0)
        x += w * 1.42


def buckle(m, w, wide, mat='Steel', col=SILVER):
    keep = m.place; m.place = w.face(0.0022, 180); m.tube([(x * wide * 0.62, -0.0016, z) for x, z in ((-1, -0.007), (1, -0.007), (1, 0.007), (-1, 0.007), (-1, -0.007))], 0.0013, mat, col, seg=6, alpha=0.0); m.box((0, -0.0022, 0), (0.0018, 0.0016, 0.0150), mat, col, alpha=0.0); m.place = keep


def Digital(m, w):
    w.strap(m, 0.0170, 0.0030, 'Rubber', '#1c1c20'); buckle(m, w, 0.0170, 'Plastic', '#3a3a40'); keep = m.place; m.place = w.face(-0.0012)
    m.box((0, -0.0055, 0), (0.0300, 0.0110, 0.0330), 'Plastic', '#1e1e23', bevel=0.0038, seg=3, alpha=0.0); m.box((0, -0.0112, 0), (0.0262, 0.0012, 0.0285), 'Gloss', '#3e6fc4', bevel=0.0005, alpha=0.0); m.box((0, -0.0118, 0.0010), (0.0228, 0.0010, 0.0168), 'Gloss', '#a9b89a', alpha=0.0)
    m.place = m.place @ turn(y=0); digits(m, '10:08', 0.0078, -0.0124, '#1b2118'); m.box((-0.0060, -0.0119, 0.0112), (0.0090, 0.0010, 0.0018), 'Gloss', '#e8e4d8', alpha=0.0); m.box((0.0060, -0.0119, -0.0104), (0.0100, 0.0010, 0.0018), 'Gloss', '#e0453a', alpha=0.0)
    for x in (-1, 1):
        for z in (-0.0080, 0.0080): m.cyl((x * 0.0156, -0.0056, z), 0.0018, 0.0026, 'Steel', SILVER, rot=(0, 90, 0), seg=8, alpha=0.0)
    m.place = keep


def Friendship(m, w):
    tones = ('#e2483c', '#f0a834', '#f6df5a', '#3fae6a', '#3a7fd0', '#8a4fc0')
    w.strap(m, 0.0145, 0.0026, 'Cloth', lambda u, v: tones[int(u * 24 + abs(v - 0.5) * 5.0) % 6], n=72, bulge=0.0006); keep = m.place; m.place = w.face(0.0020, 90)  # a knot, and its ends
    m.ball((0, -0.0020, 0), (0.0060, 0.0044, 0.0052), 'Cloth', '#3a7fd0', seg=10, alpha=0.0)
    for i, (x, z) in enumerate(((0.0060, -0.0120), (0.0105, -0.0080), (0.0020, -0.0125))): m.tube([(0, -0.0020, 0), (x * 0.5, -0.0036, z * 0.5), (x, -0.0022, z)], 0.0013, 'Cloth', tones[(i * 2 + 1) % 6], seg=5, smooth_path=3, alpha=0.0)
    m.place = keep


def Sweatband(m, w):
    for x, wide, a in ((0, 0.0360, MAIN), (-0.0060, 0.0048, TRIM), (0.0060, 0.0048, TRIM)): w.strap(m, wide, 0.0060 if a == MAIN else 0.0070, 'Cloth', W, a, ds=x - 0.006, n=40, bulge=0.0010 if a == MAIN else 0, sink=0.004 if a == MAIN else -0.004)
Sweatband.both = True


def Slap(m, w):
    """A curled up tape measure, with the stripes of a zebra from outer space."""
    wide = 0.0240; w.strap(m, wide, 0.0022, 'Gloss', '#ff3f9e'); n = 144; rows = {v: w.ring((v - 0.5) * wide, 0.0025, n) for v in np.linspace(0.04, 0.96, 9)}
    def spot_(u, v): P = rows[min(rows, key=lambda q: abs(q - v))]; i = u * n; a = int(math.floor(i)); return P[a % n] * (1 - i + a) + P[(a + 1) % n] * (i - a)
    def sheet_(col, left, right, lift=0.0):
        bm = bmesh.new(); vs = [[bm.verts.new(spot_(f(v), v)) for v in rows] for f in (left, right)]
        for i in range(len(rows) - 1): bm.faces.new((vs[0][i], vs[0][i + 1], vs[1][i + 1], vs[1][i]))
        bm.normal_update(); f = max(bm.faces, key=lambda f_: f_.calc_area())
        if f.normal.dot(Vector(np.array(f.calc_center_median()) - on_arm(w.s))) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
        m.add(bm, 'Gloss', col, smooth=60, alpha=0.0)
    for k in range(18):
        mid, tip = (k + 0.5) / 18, k % 2  # they come from both edges, wide there and sharp at the other end
        thin = lambda v, tip=tip: 0.0135 * ((1 - v if tip else v) ** 0.7) + 0.0008; bend_ = lambda v, k=k: 0.012 * math.sin(v * 3.6 + k * 1.9) + 0.016 * (v - 0.5)
        sheet_('#17171b', lambda v, mid=mid, thin=thin, bend_=bend_: mid + bend_(v) - thin(v), lambda v, mid=mid, thin=thin, bend_=bend_: mid + bend_(v) + thin(v))
    V = [w.ring(x * wide * 0.98, 0.0052 - 0.0020 * abs(x), 72)[34:46] for x in (-0.5, -0.25, 0, 0.25, 0.5)]; bm = bmesh.new(); g = [[bm.verts.new(p) for p in v] for v in V]  # its end lies over its start
    for a, b in zip(g, g[1:]):
        for i in range(11): bm.faces.new((a[i], b[i], b[i + 1], a[i + 1]))
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.0024); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, 'Gloss', '#c8f02e', smooth=50, alpha=0.0)


def Pop(m, w):
    w.strap(m, 0.0160, 0.0026, 'Gloss', '#f6cf2e', keep=lambda u: u < 0.5); w.strap(m, 0.0160, 0.0026, 'Gloss', '#e8463c', keep=lambda u: u >= 0.5); buckle(m, w, 0.0160, 'Plastic', '#2f8fd8'); keep = m.place; m.place = w.face(-0.0010); r = 0.0165
    m.lathe([(r * 0.96, 0), (r, 0.0014), (r, 0.0070), (r * 0.92, 0.0086), (r * 0.84, 0.0084), (r * 0.82, 0.0070), (0, 0.0070)], 'Gloss', '#2f8fd8', rot=(90, 0, 0), seg=36, alpha=0.0, caps=False); disc(m, r * 0.82, 0.0006, 'Gloss', '#fbf8ee', -0.0070, seg=32, bevel=0)
    m.slab(around(r * 0.80, 13, -10, 100) + [(0, 0)], 0.0005, 'Gloss', '#ff7fb8', m=flat_(-0.0074), alpha=0.0); m.slab([(-0.0085, -0.0070), (-0.0020, -0.0070), (-0.0052, -0.0012)], 0.0005, 'Gloss', '#2fb89a', m=flat_(-0.0074), alpha=0.0)
    for a, long, wide, col in ((-62, 0.0085, 0.0022, '#17171b'), (48, 0.0115, 0.0016, '#17171b'), (170, 0.0110, 0.0008, '#e8463c')): t = math.radians(a); m.box((long * 0.45 * math.sin(t), -0.0082, long * 0.45 * math.cos(t)), (wide, 0.0005, long), 'Gloss', col, rot=(0, a, 0), alpha=0.0)
    m.cyl((0, -0.0044, 0.0178), 0.0022, 0.0030, 'Gloss', '#f6cf2e', seg=10, alpha=0.0); m.place = keep


def Gold(m, w):
    n = 22; V = [w.ring(0, 0.0006, 220)[i * 10] for i in range(n)]; keep = m.place
    for i in range(1, n):  # links: a wide one in the middle, one on each side
        m.place = w.face(0.0004, i * 360 / n)
        for x, wide, col in ((0, 0.0078, GOLD), (-0.0066, 0.0050, '#d9a02c'), (0.0066, 0.0050, '#d9a02c')): m.box((x, -0.0014, 0), (wide, 0.0034, 0.0092 if w.fit == '' else 0.0118), 'Steel', col, bevel=0.0010, seg=1, alpha=0.0)
    m.place = w.face(-0.0010); r = 0.0182
    m.lathe([(r * 0.92, 0), (r, 0.0020), (r, 0.0056), (r * 0.98, 0.0062), (r * 0.82, 0.0090), (r * 0.79, 0.0078), (0, 0.0078)], 'Steel', GOLD, rot=(90, 0, 0), seg=40, alpha=0.0, caps=False, wave=lambda a, t: 1 + (0.018 * math.cos(a * 30) if 0.3 < t < 0.6 else 0)); disc(m, r * 0.80, 0.0006, 'Gloss', '#17402f', -0.0078, seg=32, bevel=0)
    for h in range(12): a = math.radians(h * 30); m.box((r * 0.64 * math.sin(a), -0.0087, r * 0.64 * math.cos(a)), (0.0014, 0.0006, 0.0032), 'Steel', '#ffe9a8', rot=(0, h * 30, 0), alpha=0.0)
    for a, long, wide in ((-56, 0.0084, 0.0020), (48, 0.0125, 0.0014)): t = math.radians(a); m.box((long * 0.45 * math.sin(t), -0.0090, long * 0.45 * math.cos(t)), (wide, 0.0006, long), 'Steel', '#ffe9a8', rot=(0, a, 0), alpha=0.0)
    m.cyl((0.0192, -0.0046, 0), 0.0024, 0.0034, 'Steel', GOLD, rot=(0, 90, 0), seg=10, alpha=0.0); m.place = keep


def Spikes(m, w):
    w.strap(m, 0.0240, 0.0032, 'Leather', '#1e1a1c'); keep = m.place
    for k in range(9):
        m.place = w.face(0.0026, k * 40 + 5 * 0)
        for x in (-0.0060, 0.0060): m.lathe([(0.0046, 0.0), (0.0044, 0.0014), (0.0030, 0.0056), (0, 0.0100)], 'Steel', SILVER, c=(x, 0, 0), rot=(90, 0, 0), seg=10, alpha=0.0, caps=False)
    m.place = keep


def Glow(m, w):
    for ds, tone in ((-0.0075, '#ff4fc0'), (0.0008, '#8cff3a'), (0.0090, '#3ad8ff')):
        P = w.ring(ds, 0.0024, 40); m.tube([tuple(p) for p in np.concatenate([P, P[:1]])], 0.0032, 'Glow', tone, seg=8, alpha=0.0); keep = m.place; m.place = w.face(0.0024, 150, ds); m.cyl((0, 0, 0), 0.0040, 0.0110, 'Plastic', '#f2eee4', seg=10, alpha=0.0); m.place = keep


def Calculator(m, w):
    w.strap(m, 0.0200, 0.0030, 'Rubber', '#26262b'); buckle(m, w, 0.0200, 'Steel', SILVER); keep = m.place; m.place = w.face(-0.0014)
    m.box((0, -0.0052, 0), (0.0345, 0.0104, 0.0400), 'Plastic', '#2b2c33', bevel=0.0030, seg=3, alpha=0.0); m.box((0, -0.0106, 0.0118), (0.0290, 0.0012, 0.0118), 'Gloss', '#17171b', alpha=0.0); m.box((0, -0.0112, 0.0118), (0.0256, 0.0010, 0.0088), 'Gloss', '#a9b89a', alpha=0.0); digits(m, '5318', 0.0062, -0.0118, '#1b2118')
    for r in range(4):
        for c in range(4): m.box((-0.0111 + c * 0.0074, -0.0112, 0.0014 - r * 0.0056), (0.0054, 0.0024, 0.0038), 'Rubber', '#e8792a' if c == 3 else '#e8e4d8' if r < 3 or c == 0 else '#8e9098', bevel=0.0008, seg=1, alpha=0.0)
    m.place = keep


def Jelly(m, w):
    """Thin rubber ones, a whole stack."""
    r = np.random.default_rng(5)
    for k, tone in enumerate(('#17171b', '#ff4f9a', '#3ad0c0', '#f6df3a', '#8a4fe0', '#17171b', '#ff8a2e')):
        lean = (r.random() - 0.5) * 0.0042; P = w.ring(-0.0150 + k * 0.0047, 0.0022, 40) + ALONG * (lean * np.cos(np.arange(40) * math.pi / 20 + k))[:, None]; m.tube([tuple(p) for p in np.concatenate([P, P[:1]])], 0.0023, 'Gloss', tone, seg=7, alpha=0.0)


def Spy(m, w):
    """Looks as if it could do anything."""
    w.strap(m, 0.0190, 0.0034, 'Leather', '#26201e'); buckle(m, w, 0.0190); keep = m.place; m.place = w.face(-0.0012); r = 0.0185
    m.lathe([(r * 0.94, 0), (r, 0.0020), (r, 0.0074), (r * 0.95, 0.0090), (r * 0.80, 0.0100), (r * 0.76, 0.0084), (0, 0.0084)], 'Steel', '#3a3d44', rot=(90, 0, 0), seg=40, alpha=0.0, caps=False); disc(m, r * 0.77, 0.0006, 'Gloss', '#101216', -0.0084, seg=32, bevel=0)
    for k in range(12): a = math.radians(k * 30); m.box((r * 0.90 * math.sin(a), -0.0094, r * 0.90 * math.cos(a)), (0.0010, 0.0012, 0.0034), 'Steel', SILVER, rot=(0, k * 30, 0), alpha=0.0)
    for q in (0.34, 0.62): m.ring((0, -0.0092, 0), r * q, 0.0005, 'Glow', '#3aff7a', seg=28, sides=4, rot=(90, 0, 0), alpha=0.0)
    m.slab([(0, 0)] + around(r * 0.70, 6, 40, 80), 0.0005, 'Glow', '#1f9a4a', m=flat_(-0.0090), alpha=0.0); m.ball((-0.0058, -0.0094, -0.0040), (0.0013, 0.0008, 0.0013), 'Glow', '#ff3a2a', seg=8, alpha=0.0)
    m.box((0.0190, -0.0052, 0.0072), (0.0060, 0.0052, 0.0052), 'Steel', '#c8302a', bevel=0.0010, rot=(0, -20, 0), alpha=0.0); m.cyl((0.0200, -0.0052, -0.0060), 0.0024, 0.0062, 'Steel', SILVER, rot=(0, 90, 0), seg=10, alpha=0.0); m.tube([(-0.0100, -0.0070, 0.0160), (-0.0112, -0.0086, 0.0245)], [0.0012, 0.0008], 'Steel', SILVER, seg=6, alpha=0.0); m.place = keep


WRISTS = {f.__name__: f for f in (Digital, Friendship, Sweatband, Slap, Pop, Gold, Spikes, Glow, Calculator, Jelly, Spy)}


def Wrists(m, names=None):
    for name in names or WRISTS:
        make = WRISTS[name]
        for fit in ('', 'Cuff'):
            t = Skin(name); t.part = 'Wrist' + name + fit + 'L'; make(t, Wrist(fit)); outside(t, t.part); m.merge(t, Matrix.Identity(4), part=t.part)
            if getattr(make, 'both', False): m.merge(t, scale(-1, 1, 1), part='Wrist' + name + fit + 'R')


def Trinkets(m): Necks(m); Wrists(m); return m
