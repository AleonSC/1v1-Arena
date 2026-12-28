"""What sits on somebody's hair: ears on a band, headphones, a crown, a party hat and a halo.

Each is made for the hair that lies flat, and once more for every style that stands up. The part is then called after both, as in
CatEarsAfro: DenKid.cs and people.py look for that one first. Hats that go over the hair are in wear.py; there it's the hair that gives way.
"""
from soft import *
from mathutils.bvhtree import BVHTree
import kid
from kid import MAIN, W
from hair import SHELL

FLAT, TALL = ('Bowl', 'Curtains', 'Ponytail', 'Long', 'Buzz', 'Balding', 'Mullet'), ('Spikes', 'Afro', 'Buns', 'HiTop', 'Curls', 'Updo', 'Knots', 'Clips', 'Swoop', 'Gelled')
PERCHED = ('CatEars', 'BunnyEars', 'Headphones', 'Crown', 'PartyHat', 'Halo')
PINK, BLUSH, SNOW, ROSE, GOLD, PLUM = (1.0, 0.55, 0.75), (1.0, 0.80, 0.89), (0.97, 0.96, 0.96), (1.0, 0.70, 0.80), (1.0, 0.82, 0.20), (0.47, 0.22, 0.38)

# mid: where it's all measured from. lean: how far forward a band leans, in degrees. ears: their size, and how far apart cat's and bunny's are, in degrees.
# phones: how far their band leans, where the cups are, how far the band is pressed in. crown: its middle (y, z), its points, how much wider than the hair.
# party: y, how far forward it leans, its size, how far up in the hair it stands. halo: y, z, its radius.
FIT = {
    '': dict(mid=(0, 0.008, 0.192), lean=6, ears=(1.0, 38, 17), phones=(0, 0.158, 0.0), crown=(0.006, 0.252, 8, 0.0), party=(0.0, 0, 1.0), halo=(0.012, 0.425, 0.110)),
    'Spikes': dict(mid=(0, 0.008, 0.192), lean=6, ears=(1.25, 38, 17), phones=(0, 0.158, 0.0), crown=(0.006, 0.252, 8, 0.022), party=(0.0, 0, 1.0, 0.045), halo=(0.012, 0.500, 0.120)),
    'Afro': dict(mid=(0, 0.050, 0.290), lean=6, ears=(1.25, 38, 17), phones=(0, 0.166, 0.0), crown=(0.058, 0.445, 8, 0.0), party=(0.055, 0, 1.15), halo=(0.060, 0.610, 0.140)),
    'Buns': dict(mid=(0, 0.008, 0.192), lean=32, ears=(1.0, 34, 17), phones=(26, 0.158, 0.0), crown=(0.006, 0.252, 6, 0.0), party=(0.0, 22, 0.92), halo=(0.012, 0.480, 0.120)),
    'HiTop': dict(mid=(0, 0.008, 0.270), lean=6, ears=(1.0, 33, 14), phones=(0, 0.158, 0.0), crown=(0.008, 0.290, 8, 0.0), party=(0.004, 0, 1.0), halo=(0.012, 0.507, 0.125)),
    'Curls': dict(mid=(0, 0.008, 0.192), lean=6, ears=(1.1, 38, 17), phones=(0, 0.158, 0.0), crown=(0.006, 0.262, 8, 0.0), party=(0.0, 0, 1.0), halo=(0.012, 0.460, 0.115)),
    'Updo': dict(mid=(0, 0.008, 0.192), lean=6, ears=(1.25, 36, 17), phones=(0, 0.166, 0.0), crown=(0.020, 0.315, 8, 0.0), party=(0.022, 0, 1.0), halo=(0.022, 0.510, 0.125)),
    'Knots': dict(mid=(0, 0.008, 0.192), lean=-22, ears=(1.3, 32, 17), phones=(-22, 0.158, 0.0), crown=(0.006, 0.252, 8, 0.0), party=(0.0, 0, 1.0), halo=(0.012, 0.495, 0.120)),
    'Clips': dict(mid=(0, 0.008, 0.192), lean=-8, ears=(1.0, 38, 17), phones=(-8, 0.166, 0.0), crown=(0.006, 0.258, 8, 0.0), party=(0.0, 0, 1.0), halo=(0.012, 0.440, 0.112)),
    'Swoop': dict(mid=(0, 0.008, 0.192), lean=6, ears=(1.0, 38, 17), phones=(0, 0.162, 0.0), crown=(0.006, 0.256, 8, 0.0), party=(0.0, 0, 1.0), halo=(0.012, 0.445, 0.112)),
    'Gelled': dict(mid=(0, 0.008, 0.192), lean=6, ears=(1.2, 38, 17), phones=(0, 0.158, 0.0), crown=(0.006, 0.252, 8, 0.012), party=(0.0, 0, 1.0, 0.030), halo=(0.012, 0.485, 0.118)),
}


class Scalp:
    """How far out the head with its hair is, whichever of `styles` it has: rays come in from outside."""

    def __init__(self, hair, styles):
        bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=64, v_segments=40, radius=1, matrix=Matrix.Translation(kid.MID) @ scale(0.158, 0.148, 0.160)); self.skull = BVHTree.FromBMesh(bm); bm.free(); self.hair = []
        for s in styles:
            b = hair.bins[('Hair' + s, 'Hair')]; f = b['f']
            if s in SHELL: f = [q for q in f if max(q) < SHELL[s]]  # what they grow out of: a band goes between them
            self.hair.append(BVHTree.FromPolygons(b['v'], f))

    def reach(self, mid, way):
        """The least and the most of all the styles."""
        mid, way = Vector(mid), Vector(way).normalized(); far = mid + way
        hit = lambda tree: 1 - (tree.ray_cast(far, -way, 1.0)[3] or 1.0)
        bare = hit(self.skull); all_ = [max(bare, hit(t)) for t in self.hair]
        return min(all_), max(all_)


def taut(at_, v, closed=False):
    """How far out something runs that's pulled tight over all of v, which is as far as it goes at the angles at_: straight over any dip."""
    n = len(v); a, r_ = (np.concatenate([at_ - 2 * math.pi, at_, at_ + 2 * math.pi]), np.tile(v, 3)) if closed else (at_, v); out = []
    for t, now in zip(at_, v):
        i, j = (a < t - 1e-9) & (a > t - 2), (a > t + 1e-9) & (a < t + 2); p, q, x, y = (t - a[i])[:, None], (a[j] - t)[None], r_[i][:, None], r_[j][None]
        out.append(max(now, (np.where(p + q < 3, x * y * np.sin(p + q) / (x * np.sin(p) + y * np.sin(q)), 0)).max(initial=0)))
    k = np.arange(-2, 3); near = np.arange(n)[:, None] + k; near = near % n if closed else np.clip(near, 0, n - 1); out = np.array(out)
    return np.maximum(out, out[near] @ np.array((0.1, 0.2, 0.4, 0.2, 0.1)))


def bow(phi, lean):
    """Which way a band goes: phi from ear to ear, 0 on top."""
    p, l = math.radians(phi), math.radians(lean); return np.array((math.sin(p), -math.sin(l) * math.cos(p), math.cos(l) * math.cos(p)))


def hoop(m, scalp, mid, lean, end, wide, thick, col, taper=True, press=0.0, mat='Plastic', alpha=0.0):
    """A band over the head. It's as deep as the hair under it differs, so that it lies on all of it."""
    mid = np.array(mid); phis = np.linspace(-end, end, 61); low, high = map(np.array, zip(*(scalp.reach(mid, bow(p, lean)) for p in phis))); high = taut(np.radians(phis), high) - press; low = np.minimum(low, high) - 0.006
    l = math.radians(lean); side = np.array((0, math.cos(l), math.sin(l))); bm = bmesh.new(); rows = []
    for p, a, b in zip(phis, low, high + thick):
        k = min(1.0, (end - abs(p)) / 14) if taper else 1.0; k = k * k * (3 - 2 * k); b = a + (b - a) * (0.05 + 0.95 * k); w = wide * (0.55 + 0.45 * k); c = min(0.4 * w, 0.4 * (b - a)); way = bow(p, lean)
        rows.append([bm.verts.new(mid + way * r + side * s) for r, s in ((a, -w), (b - c, -w), (b - c * 0.3, -w + c * 0.3), (b, -w + c), (b, w - c), (b - c * 0.3, w - c * 0.3), (b - c, w), (a, w))])
    for x, y in zip(rows, rows[1:]):
        for i in range(8): bm.faces.new((x[i], x[(i + 1) % 8], y[(i + 1) % 8], y[i]))
    bm.faces.new(rows[0]); bm.faces.new(rows[-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, mat, col, smooth=50, alpha=alpha)


def ear(m, foot, up, size, tall, width, deep, sink, col, inner, spread, cup):
    """One ear, its foot well inside the head. width(t), deep(t): half of what it is there, t from 0 at the foot to 1. inner: the colour inside it."""
    z = Vector(up).normalized(); y = Vector((spread, 1, 0)); y = (y - z * y.dot(z)).normalized(); x = y.cross(z); n = 28; V, C, F = [], [], []
    ts = np.concatenate([[-sink / tall], np.linspace(0, 0.9, 13), [0.95, 0.985, 0.999]])
    for t in ts:
        w, d = width(max(t, 0)), deep(max(t, 0))
        for i in range(n):
            a = i * 2 * math.pi / n; c, s = math.cos(a), math.sin(a); front = s < 0; u = abs(c)
            dy = d * s * (1 - 1.35 * math.exp(-(u / 0.62) ** 4) * cup * (t > 0) if front else 1)  # hollow in front
            V.append(tuple(Vector(foot) + (x * (w * c) + y * (dy + 0.10 * tall * max(t, 0) ** 2 * (tall > 0.2)) + z * (t * tall)) * size))
            C.append(inner if front and u < 0.66 and 0.02 < t < 0.86 else col)
    for r in range(len(ts) - 1):
        for i in range(n): j = (i + 1) % n; F.append((r * n + i, r * n + j, (r + 1) * n + j, (r + 1) * n + i))
    F += [tuple(range(n))[::-1], tuple(range((len(ts) - 1) * n, len(ts) * n))]
    m.sheet(V, F, None, 'Cloth', C, 0.0)


def ears(m, scalp, fit, phi, tilt, **k):
    mid = np.array(fit['mid']); lean = fit['lean']
    for s in (-1, 1):
        spot_ = lambda p, l: mid + bow(s * p, l) * np.mean(scalp.reach(mid, bow(s * p, l)))
        foot = mid + bow(s * phi, lean) * scalp.reach(mid, bow(s * phi, lean))[0]; out = np.cross(spot_(phi + 7, lean) - spot_(phi - 7, lean), spot_(phi, lean + 7) - spot_(phi, lean - 7)); out = out / np.linalg.norm(out); out = out if out[2] > 0 else -out
        ear(m, foot, out * tilt + np.array((0, 0, 1.0)) * (1 - tilt), fit['ears'][0], spread=s * 0.22, **k)


def crown(m, scalp, fit):
    """Round the head, not on top of it."""
    y, z, points, wider = fit['crown']; n = points * 12; bm = bmesh.new(); A = [i * 2 * math.pi / n for i in range(n)]; ways = [(math.sin(a), -math.cos(a), 0) for a in A]; foot = np.array([z + 0.006 * math.cos(a) for a in A])
    seen = np.array([[scalp.reach((0, y, f + h), w) for h in (0.0, 0.020, 0.045)] for f, w in zip(foot, ways)]); low, r = seen[:, 0, 0] - 0.012, taut(np.array(A), seen[:, :, 1].max(1), True) + 0.001 + wider
    tip = np.array([abs(((i / 12 + 0.5) % 1) - 0.5) * 2 for i in range(n)]); top = 0.036 + 0.048 * (1 - tip) ** 1.15
    rows = [(low, 0.004 + 0 * top), (r + 0.004, 0 * top), (r + 0.0105, 0.002 + 0 * top), (r + 0.0115, 0.007 + 0 * top), (r + 0.0085, 0.012 + 0 * top), (r + 0.0085, 0.026 + 0 * top), (r + 0.0085 + 0.16 * top, top), (r + 0.0020 + 0.16 * top, top), (r + 0.0015, 0.026 + 0 * top), (r - 0.002, 0.006 + 0 * top)]
    rows = [[bm.verts.new((w[0] * a, y + w[1] * a, f + h)) for w, a, f, h in zip(ways, q, foot, up)] for q, up in rows]
    for a, b in zip(rows, rows[1:]):
        for i in range(n): bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    m.add(bm, 'Steel', GOLD, smooth=40, alpha=0.0)
    for i in range(0, n, 12): q = r[i] + 0.0055 + 0.16 * top[i]; m.ball((ways[i][0] * q, y + ways[i][1] * q, foot[i] + top[i] + 0.005), 0.0105, 'Steel', GOLD, seg=14, alpha=0.0)


def party(m, scalp, fit):
    """Its rim goes down to where the hair is lowest under it."""
    y, lean, size, *lift = fit['party']; t = turn(x=lean); up = np.array(t.to_3x3() @ Vector((0, 0, 1))); r = 0.080 * size; mid = np.array((0, y, 0.19)); low = 9
    for a in np.linspace(0, 2 * math.pi, 24, endpoint=False):
        p = mid + np.array(t.to_3x3() @ Vector((r * math.cos(a), r * math.sin(a), 0))); low = min(low, np.mean(scalp.reach(p, up)))
    t = Matrix.Translation(mid + up * (low - 0.006 + sum(lift))) @ t @ scale(size)
    def lathe(rows, col, wave=None):
        s = Model('s'); s.part = m.part; s.lathe(rows, 'Gloss', col, seg=48, wave=wave, caps=False, alpha=0.0); m.merge(s, t)
    lathe([(0.030, 0.002), (0.0800, 0.0), (0.0790, 0.006), (0.0500, 0.085), (0.0260, 0.150), (0.0040, 0.208), (0, 0.210)], (0.95, 0.45, 0.75))
    lathe([(0.070, 0.001), (0.0890, 0.000), (0.0910, 0.005), (0.0880, 0.011), (0.0720, 0.018)], PLUM, lambda a, t_: 1 + 0.030 * math.sin(a * 16))
    s = Model('s'); s.part = m.part; s.ball((0, 0, 0.212), 0.020, 'Gloss', (0.97, 0.70, 0.86), seg=20, alpha=0.0); m.merge(s, t)


def headphones(m, scalp, fit):
    lean, x, press = fit['phones']; hoop(m, scalp, (0, 0.006, 0.190), lean, 88, 0.0125, 0.010, INK, taper=False, press=press)
    for s in (-1, 1):
        m.lathe([(0.030, 0), (0.050, 0.004), (0.054, 0.016), (0.050, 0.028), (0.034, 0.031), (0, 0.031)], 'Rubber', INK, c=(s * x, 0.006, 0.165), rot=(0, s * 90, 0), seg=24, alpha=0.0)
        m.lathe([(0.052, 0), (0.053, 0.018), (0.043, 0.030), (0.022, 0.034), (0, 0.034)], 'Gloss', W, c=(s * (x + 0.026), 0.006, 0.165), rot=(0, s * 90, 0), seg=24, alpha=MAIN)


CAT = dict(tall=0.118, width=lambda t: 0.054 * max(0.0, 1 - t ** 1.25) ** 0.85, deep=lambda t: 0.003 + 0.020 * max(0.0, 1 - t) ** 0.7, sink=0.046, col=PINK, inner=BLUSH, tilt=0.62, cup=0.9)
BUNNY = dict(tall=0.250, width=lambda t: 0.036 * (0.62 + 0.38 * math.sin(math.pi / 2 * min(1.0, t / 0.6))) * math.sqrt(max(0.0, 1 - (max(0.0, t - 0.6) / 0.4) ** 2)), deep=lambda t: 0.013 * math.sqrt(max(0.0, 1 - (max(0.0, t - 0.6) / 0.4) ** 2)) + 0.001, sink=0.036, col=SNOW, inner=ROSE, tilt=0.55, cup=0.8)


def Perched(m):
    hair = Skin('Hair'); kid.Hair(hair)
    for style, fit in FIT.items():
        scalp = Scalp(hair, [style] if style else FLAT); _, cat, bunny = fit['ears']
        for name, phi, kind, col in (('CatEars', cat, CAT, PINK), ('BunnyEars', bunny, BUNNY, SNOW)):
            m.part = name + style; hoop(m, scalp, fit['mid'], fit['lean'], 92, 0.0085, 0.0045, col, mat='Cloth'); ears(m, scalp, fit, phi, **kind)
        m.part = 'Headphones' + style; headphones(m, scalp, fit)
        m.part = 'Crown' + style; crown(m, scalp, fit)
        m.part = 'PartyHat' + style; party(m, scalp, fit)
        y, z, r = fit['halo']; m.part = 'Halo' + style; m.ring((0, y, z), r, 0.0125, 'Glow', '#ffe08a', rot=(12, 0, 0), seg=40, sides=10, alpha=0.0)
