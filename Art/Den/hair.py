"""The hairstyles. Everything is made of columns that run the way hair is combed, from where it grows or is parted to its tips, and

- the strands in the picture follow them, so there are no seams;
- every few columns are a lock: low where two of them meet, darker there, and pointed at the tip.

A direction is (degrees round from the front, degrees down from the top), out of MID. How far out hair lies there is SIZE.
How far a strand is from its roots is in its alpha (see TIPS), for a dye that only takes at the tips.
The styles that also go under a hat (Bowl, Long, Buzz) may not get fatter than SIZE above the ears: see COVER in people.py.
"""
from soft import *
from scipy.spatial import cKDTree
import random

ROOT, MAIN = 0.5, 1.0  # what takes a dye's second colour and its first, and everything between them
TIPS = (0.40, 0.72)  # from where to where along a strand one turns into the other
MID, SIZE = np.array((0, 0.008, 0.192)), np.array((0.174, 0.168, 0.168))
CLOSE_MID, CLOSE = np.array((0, 0.005, 0.189)), np.array((0.1655, 0.1565, 0.1645))  # cropped
SHELL = {}  # {style: how many of its first vertices lie on the head}; hats.py puts bands on those, between whatever stands up


def way(a, f):
    a, f = np.radians(a), np.radians(f); return np.stack([np.sin(f) * np.sin(a), -np.sin(f) * np.cos(a), np.cos(f)], -1)


def line(*points):
    """A hairline: how far down it is at (angle, degrees) points, the same on both sides."""
    xs, ys = zip(*points); shape = PchipInterpolator(xs, ys); return lambda a: shape(np.abs(a))


def arc(p, q, t):
    """From one direction to another, the short way over the head."""
    w = np.arccos(np.clip((p * q).sum(-1), -1, 1))[..., None]; s = np.maximum(np.sin(w), 1e-6); return np.where(w < 1e-4, p, (np.sin((1 - t) * w) * p + np.sin(t * w) * q) / s)


def locks(first, last, wide, seed, vary=0.35, fine=5):
    """Columns from one angle to another, in locks of about `wide` degrees. Gives their angles and where in its lock each is, 0 to 1."""
    r = random.Random(seed); n = max(1, round((last - first) / wide)); w = np.array([1 + r.uniform(-vary, vary) for _ in range(n)]); edge = first + (last - first) * np.concatenate([[0], np.cumsum(w) / w.sum()])
    x = np.arange(fine) / fine; return np.concatenate([(a + (b - a) * x) for a, b in zip(edge, edge[1:])] + [[last]]), np.concatenate([np.tile(x, n), [1.0]])


def dyed(t, tips=TIPS): return ROOT + (MAIN - ROOT) * ease(*tips, np.asarray(t, float))


def bulge(x): return np.sqrt(np.maximum(0, 1 - (2 * x - 1) ** 2))  # across a lock: 0 at its edges, 1 in the middle


def columns(m, P, x, dark=0.62, out=1, strands=1.0, tile=0.25, root=0.80, flip=False, tips=TIPS):
    """A surface from rows of columns, P[row, column]. x: where in its lock each column is. The last `out` rows are its inside.
    tips: from where to where the ends are, None if they're somewhere else; or a function of the spots."""
    nt, n = P.shape[:2]; V = P.reshape(-1, 3); t = np.linspace(0, 1, nt - out); t = np.concatenate([t, np.ones(out)])
    c = 1 - (1 - dark) * (1 - bulge(x))[None] ** 2 * np.minimum(1, 0.25 + 1.2 * t)[:, None]; c = c * np.minimum(1, root + (1 - root) * t / 0.25)[:, None]; c[nt - out:] *= 0.7
    # Strands are as far apart as they are where the hair is widest, and never change from top to bottom.
    step = np.linalg.norm(np.diff(P, axis=1), axis=2).max(0); u = np.concatenate([[0], np.cumsum(step)]) / tile * strands; v = np.concatenate([np.zeros((1, n)), np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=2), 0)]); v /= max(tile, v.max() * 1.02)  # the picture doesn't repeat along a strand: that would show
    F, uv = [], []
    for j in range(nt - 1):
        for i in range(n - 1):
            q = [(j, i), (j + 1, i), (j + 1, i + 1), (j, i + 1)]; q = q[::-1] if flip else q
            if j == 0 and np.allclose(P[0, i], P[0, i + 1]): q = [k for k in q if k != (0, i + 1)]  # they start together
            F.append(tuple(a * n + b for a, b in q)); uv += [(u[b], -v[a, b]) for a, b in q]
    nor = np.zeros_like(V)
    for f in F:
        w = np.cross(V[f[1]] - V[f[0]], V[f[2]] - V[f[0]])
        for i in f: nor[i] += w
    same = np.round(V, 5); _, back = np.unique(same, axis=0, return_inverse=True); back = back.ravel(); sum_ = np.zeros((back.max() + 1, 3)); np.add.at(sum_, back, nor); nor = sum_[back]
    dye = tips(V) if callable(tips) else ROOT if tips is None else np.repeat(dyed(t, tips), n)
    m.sheet(V, F, nor / np.maximum(np.linalg.norm(nor, axis=1, keepdims=True), 1e-12), 'Hair', c.reshape(-1, 1).repeat(3, 1), dye, uv)


def comb(m, a, x, hem, roots, deep=0.05, notch=5.0, nt=14, lift=None, mid=MID, size=SIZE, rim=0.88, bend=None, start=0.25, **k):
    """Hair that lies on the head. a, x: its columns, see locks(). hem: how far down each reaches. roots: the direction each comes from.
    deep: how deep it is between locks. notch: how many degrees shorter. lift(a, t): how much further out it is. bend(a, t): how many degrees it's swept aside."""
    tips = hem(a) - notch * (1 - bulge(x)); rows = []
    for j in range(nt + 2):
        t = min(1, j / nt); d = arc(roots, way(a + (bend(a, t) if bend else 0), tips), t)
        q = 1 - deep * (1 - bulge(x)) * min(1, t / start) + (lift(a, t) if lift else 0)
        rows.append(mid + d * size * np.broadcast_to(q * (rim if j > nt else 1), a.shape)[:, None])
    columns(m, np.array(rows), x, **k)


def lock(m, points, wide, thick, middle=MID, fine=5, seg=8, side=None, dark=0.72, tile=0.25, tips=TIPS):
    """One lock on its own: a flat, pointed strip along a line, lying round `middle`. wide, thick: half of what it is, one for each point."""
    pts, r = kit.spline([Vector(p) for p in points], list(wide), fine); _, h = kit.spline([Vector(p) for p in points], list(thick), fine); P = np.array(pts); n = len(P); d = np.gradient(P, axis=0); d /= np.linalg.norm(d, axis=1, keepdims=True)
    away = np.tile(np.asarray(side, float), (n, 1)) if side is not None else P - np.asarray(middle); away = away - (away * d).sum(1)[:, None] * d; away /= np.linalg.norm(away, axis=1, keepdims=True); over = np.cross(d, away)
    A = np.arange(seg) * 2 * math.pi / seg; c, s = np.cos(A), np.sin(A); V = (P[:, None] + over[:, None] * (np.array(r)[:, None] * c)[..., None] + away[:, None] * (np.array(h)[:, None] * s * (1 - 0.25 * np.abs(c)))[..., None]).reshape(-1, 3)
    along = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]); along /= max(tile, along[-1] * 1.02); round_ = np.arange(seg + 1) / seg * 4 * max(wide) / tile; F, uv = [], []
    for j in range(n - 1):
        for i in range(seg): q = [(j, i), (j + 1, i), (j + 1, i + 1), (j, i + 1)]; F.append(tuple(a * seg + b % seg for a, b in q)); uv += [(round_[b], -along[a]) for a, b in q]
    F.append(tuple(range(n * seg - 1, (n - 1) * seg - 1, -1))); uv += [(0, 0)] * seg
    nor = (over[:, None] * (c / np.array(r)[:, None].clip(1e-3))[..., None] + away[:, None] * (s / np.array(h)[:, None].clip(1e-3))[..., None]).reshape(-1, 3); nor /= np.linalg.norm(nor, axis=1, keepdims=True)
    col = np.clip(dark + (1 - dark) * (0.35 + 0.65 * np.maximum(0, s))[None] * np.minimum(1, 0.45 + np.linspace(0, 1, n) * 1.6)[:, None], 0, 1).reshape(-1, 1).repeat(3, 1)
    m.sheet(V, F, nor, 'Hair', col, np.repeat(dyed(np.linspace(0, 1, n), tips), seg), uv)


def on(a, f, lift=1.0, mid=MID, size=SIZE): return mid + way(a, f) * size * lift


def begin(m, style): m.part = 'Hair' + style; m.stiff.add(m.part)


def done(m, style): SHELL[style] = len(m.bins[(m.part, 'Hair')]['v'])


def tie(m, c, r, rot, col, thick): m.ring(c, r, thick, 'Cloth', col, rot=rot, seg=18, sides=8, alpha=0.0)


# ---------------------------------------------------------------- the styles

def Bowl(m):
    """Out of a whorl at the back of the crown, cut straight all round."""
    a, x = locks(-180, 180, 15, 3); begin(m, 'Bowl')
    comb(m, a, x, line((0, 76), (50, 79), (66, 104), (105, 112), (125, 134), (180, 140)), np.tile(way(180, 16), (len(a), 1)), deep=0.040, notch=4.5, lift=lambda a, t: 0.022 * t, bend=lambda a, t: 9 * math.sin(math.pi * t) * np.ones_like(a))


def parted(a, front, back, to=70):
    """Where hair with a middle parting comes from: along it, from the forehead to the crown. to: from which angle on it all comes from the crown."""
    f = np.interp(np.abs(a), (0, to), (front, -back)); return way(np.where(f >= 0, 0, 180), np.abs(f)) + np.stack([np.sign(a) * 1e-4, 0 * a, 0 * a], -1)


def halves(m, first, wide, seed, make):
    """The right half, and mirrored for the left; not quite alike."""
    for s in (-1, 1):
        a, x = locks(first, 180, wide, seed + (s > 0)); a, x = (a, x) if s > 0 else (-a[::-1], x[::-1]); make(a, x)


def Curtains(m):
    """Parted in the middle. Both halves rise, fall over the forehead and end beside the eyes."""
    begin(m, 'Curtains')
    hem = line((0, 46), (10, 60), (28, 80), (50, 97), (68, 112), (110, 116), (130, 136), (180, 142))
    halves(m, 0, 14, 5, lambda a, x: comb(m, a, x, hem, parted(a, 24, 28), deep=0.030 + 0.015 * ease(15, 50, np.abs(a)), notch=5 * ease(20, 60, np.abs(a)), lift=lambda a, t: 0.055 * math.sin(math.pi * min(1, t * 1.15 + 0.08)) * np.exp(-(np.abs(a) / 75) ** 2) + 0.02 * t - 0.035 * np.maximum(max(0, 1 - t / 0.12), 1 - ease(0, 9, np.abs(a)))))
    for s in (-1, 1):  # the longest ones, loose
        lock(m, [on(s * 12, 30, 0.99), on(s * 17, 49, 1.055), on(s * 36, 70, 1.065), on(s * 57, 95, 1.03), on(s * 57, 112, 1.03)], (0.012, 0.026, 0.030, 0.021, 0.002), (0.006, 0.010, 0.011, 0.008, 0.001))
        lock(m, [on(s * 24, 18, 0.99), on(s * 42, 43, 1.045), on(s * 62, 74, 1.050), on(s * 76, 103, 1.02), on(s * 73, 119, 1.03)], (0.012, 0.026, 0.030, 0.021, 0.002), (0.006, 0.010, 0.011, 0.008, 0.001))


def Spikes(m):
    """Gelled: fat, bent locks, longest on top, the front ones standing up from the forehead."""
    begin(m, 'Spikes'); a, x = locks(-180, 180, 15, 9)
    comb(m, a, x, line((0, 60), (50, 66), (70, 92), (110, 104), (130, 128), (180, 134)), np.tile(way(180, 8), (len(a), 1)), deep=0.035, notch=5, tips=None); done(m, 'Spikes'); r = random.Random(4)
    for f, n, off, long in ((0, 1, 0, 0.100), (27, 6, 30, 0.100), (52, 10, 0, 0.100), (76, 13, 14, 0.092), (100, 13, 0, 0.066)):
        for i in range(n):
            a = off + i * 360 / n + r.uniform(-5, 5); a = (a + 180) % 360 - 180; g = f + r.uniform(-3, 3)
            if f > 60 and abs(a) < 62 or f > 80 and abs(a) < 100: continue
            d = way(a, g); l = long * r.uniform(0.88, 1.12); up = np.array((0, 0.10 * (f < 60), 1.0)); w = 0.037 if f < 80 else 0.030; foot = on(a, g, 0.90)
            at_ = lambda t: foot + d * l * (0.10 + 0.95 * t - 0.30 * t * t) + up * l * 0.55 * t * t  # out of the head, then up
            lock(m, [np.maximum(at_(t), (-1, -0.136 - 0.010 * t, 0)) for t in (0, 0.35, 0.7, 1.05)],  # not past the nose: in a face-off those meet
                 (w, w * 0.88, w * 0.52, 0.0015), (w * 0.85, w * 0.72, w * 0.42, 0.0015), fine=2, side=way(a + 90, 90), dark=0.80, tips=(0.30, 0.62))


def pulled(m, pole, hem, wide, seed, **k):
    a, x = locks(-180, 180, wide, seed); comb(m, a, x, hem, np.tile(pole, (len(a), 1)), start=0.5, **k)


def Ponytail(m):
    """Combed back into a band, the tail in locks that swing out and end in a flick."""
    begin(m, 'Ponytail'); pole = way(180, 62)
    pulled(m, pole, line((0, 56), (40, 72), (66, 98), (100, 104), (130, 128), (180, 134)), 14, 11, deep=0.030, notch=1.5, nt=11, root=0.7, tips=None); done(m, 'Ponytail')
    foot, r = np.array((0, 0.160, 0.272)), random.Random(6)
    for i in range(9):
        a = i * 2 * math.pi / 8 if i < 8 else 0; k = 1 if i < 8 else 0; s, c = math.sin(a) * k, math.cos(a) * k; l = r.uniform(-0.018, 0.018)
        lock(m, [foot + (s * 0.012, 0, c * 0.012), (s * 0.016, 0.208, 0.270 + c * 0.016), (s * 0.042, 0.248 + c * 0.026, 0.208 + c * 0.012), (s * 0.044, 0.254 + c * 0.030, 0.120 + l), (s * 0.018, 0.244 + c * 0.012, 0.050 + l), (s * 0.010, 0.272 + c * 0.008, 0.008 + l)], (0.012, 0.015, 0.027, 0.027, 0.017, 0.0015), (0.012, 0.014, 0.022, 0.022, 0.013, 0.0015), middle=(0, 0.250, 0.13) if k else (0, 0, 0.13), fine=3)
    tie(m, (0, 0.183, 0.272), 0.030, (68, 0, 0), '#e4528f', 0.0115)
    for s in (-1, 1): lock(m, [on(s * 34, 58, 0.99), on(s * 46, 76, 1.03), on(s * 58, 98, 1.045), on(s * 62, 122, 1.03), on(s * 54, 137, 1.04)], (0.008, 0.013, 0.013, 0.009, 0.001), (0.006, 0.008, 0.008, 0.006, 0.001))


def Long(m):
    """Parted in the middle, over the ears and down the back in one piece."""
    begin(m, 'Long')
    def make(a, x):
        b = np.abs(a); s = np.sign(a); s[s == 0] = 1 if a.max() > 90 else -1; roots = parted(a, 34, 26, 80); hang = ease(46, 74, b)  # how much of it hangs down past the head
        turn_ = way(a, np.interp(b, (0, 14, 46, 74, 180), (52, 66, 92, 92, 92)) - 4 * (1 - bulge(x)) * (1 - hang)); low = np.interp(b, (46, 74, 100, 125, 180), (0.155, 0.040, -0.035, -0.066, -0.078)) + 0.020 * (1 - bulge(x)) * hang
        rows, over, down = [], 9, 8
        for j in range(over + down + 5):
            t = min(1, j / over); d = arc(roots, turn_, t); q = 1 - 0.045 * (1 - bulge(x)) * min(1, t / 0.25) + 0.03 * t - 0.035 * max(0, 1 - t / 0.12)
            q = q + 0.060 * np.exp(-((b - 92) / 26) ** 2) * ease(0.62, 1.0, t); p = MID + d * SIZE * q[:, None]
            if j > over:
                u = min(1, (j - over) / down); z = p[:, 2] + (low - p[:, 2]) * u * hang; k = 1 - 0.16 * math.sin(math.pi * max(0, u - 0.28) / 0.72 * 0.62) * hang + 0.10 * ease(0.66, 1, u) * hang  # in below the head, out again at the tips
                p = np.stack([p[:, 0] * k + 0.006 * np.sin(u * 7 + b / 9) * hang * u, 0.012 * hang * u + p[:, 1] * (1 + (k - 1) * 0.35), z], 1)
                if u == 1: tip = p
            if j > over + down:  # its inside, back up to the head
                u = (j - over - down) / 4; inner = np.stack([tip[:, 0] * (0.90 - 0.02 * u), tip[:, 1] * 0.90, tip[:, 2] + (0.105 - tip[:, 2]).clip(0) * u], 1); rim = MID + (tip - MID) * 0.88; p = rim * (1 - hang[:, None]) + inner * hang[:, None]
            rows.append(p)
        columns(m, np.array(rows), x, out=4)
    halves(m, 0, 13, 21, make)


def Afro(m):
    """Round, full of little curls, and clear of the face."""
    begin(m, 'Afro'); c, size, n = np.array((0, 0.056, 0.300)), np.array((0.212, 0.186, 0.188)), 170; i = np.arange(n) + 0.5; f, a = np.degrees(np.arccos(1 - 2 * i / n)), np.degrees(i * 2.399963) + np.random.default_rng(3).uniform(-7, 7, n); curls = way(a, f)
    def curl(P):
        d = (P - c) / size; d = d / np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-9); near = -np.sort(-(d @ curls.T), axis=1)[:, :2]; return np.degrees(np.arccos(np.clip(near, -1, 1)))
    def shape(P):
        q = curl(P); d = egg(P, c, size) - 0.026 * (1 - (q[:, 0] / 13) ** 2).clip(0)
        return cut(cut(d, -egg(P, (0, -0.170, 0.120), (0.158, 0.175, 0.172)), k=0.018), 0.098 - P[:, 2], k=0.02)
    V, F = net(shape, (-0.26, -0.18, 0.07), (0.26, 0.29, 0.53), 0.0085); V, F = fewer(V, F, 5200); V = settle(shape, V, 2)
    q = curl(V); k = 0.60 + 0.40 * np.clip(1 - (q[:, 0] / 11) ** 2, 0, 1); d = V - c; u, w = np.degrees(np.arctan2(d[:, 0], -d[:, 1])) / 360 * 5, d[:, 2] / 0.10; uv = []
    for t in F:
        s = [u[i] for i in t]; s = [y + 5 if max(s) - y > 2.5 else y for y in s]; uv += [(y, w[i]) for y, i in zip(s, t)]
    m.sheet(V, F, slope(shape, V), 'Hair', k[:, None].repeat(3, 1), dyed(1 - q[:, 0] / 13, (0.10, 0.60)), uv)  # every curl's top


CROP = line((0, 60), (30, 62), (50, 66), (58, 78), (66, 92), (76, 100), (100, 100), (116, 112), (130, 126), (180, 130))


def cropped(m):
    """So short that it's dots rather than strands."""
    a = np.linspace(-180, 180, 73); x = np.full(73, 0.5); comb(m, a, x, CROP, np.tile(way(180, 12), (73, 1)), deep=0, notch=0, nt=12, mid=CLOSE_MID, size=CLOSE, rim=0.94, lift=lambda a, t: -0.012 * max(0, t - 0.8) / 0.2, tile=0.10, strands=0.5, root=1.0, tips=lambda V: dyed(V[:, 2], (0.270, 0.325)))  # the sides stay as they are


def Buzz(m): begin(m, 'Buzz'); cropped(m)


def Buns(m):
    """A parting from the forehead to the neck, and each half pulled up into a bun."""
    begin(m, 'Buns'); hem = line((0, 54), (40, 70), (66, 98), (100, 104), (130, 130), (180, 136))
    for s in (-1, 1):
        a, x = locks(0, 180, 15, 31 + s); pole = way(s * 100, 36); down = way(s * a, hem(a) - 1.5 * (1 - bulge(x)))
        f, y = locks(-136, 54, 17, 41 + s); over = way(np.where(f > 0, 0, 180), np.abs(f)); ends = np.concatenate([down, over[1:]]); xs = np.concatenate([x, y[1:]]); groove = np.concatenate([np.where((a < 1) | (a > 179), 1.0, 0), np.ones(len(f) - 1)])
        rows = []
        for j in range(12):
            t = min(1, j / 10); d = arc(np.tile(pole, (len(ends), 1)), ends, t); q = 1 - 0.028 * (1 - bulge(xs)) * min(1, t / 0.5) - 0.030 * groove * ease(0.86, 1, t); rows.append(MID + d * SIZE * (q * (0.88 if j > 10 else 1))[:, None])
        columns(m, np.array(rows), xs, root=0.7, flip=s < 0, tips=None)
    for s in (-1, 1):
        c = np.array((s * 0.112, 0.025, 0.372)); axis = np.array((s * 0.42, 0.03, 0.90)); axis /= np.linalg.norm(axis); e = np.cross(axis, (0, 1, 0)); e /= np.linalg.norm(e); g = np.cross(axis, e); a, x = locks(0, 360, 45, 51 + s, 0.15); rows = []
        for t in np.linspace(0.04, 1, 13):  # wound up: its locks go round as they go up
            w = np.radians(a) + s * 2.3 * t; h = -math.cos(math.pi * t); r = 0.064 * math.sin(math.pi * t) ** 0.85 * (1 - 0.11 * (1 - bulge(x))); rows.append(c + axis * (h * 0.054) + (np.cos(w) * r)[:, None] * e + (np.sin(w) * r)[:, None] * g)
        columns(m, np.array(rows)[::-1], x, dark=0.55, root=0.8, tips=lambda V: dyed((V - c) @ axis, (-0.030, 0.020)))
        tie(m, tuple(c - axis * 0.050), 0.036, (0, s * 26, 0), '#f0b429', 0.010)
        lock(m, [on(s * 30, 57, 0.99), on(s * 42, 74, 1.035), on(s * 55, 97, 1.04), on(s * 57, 118, 1.04)], (0.007, 0.011, 0.010, 0.001), (0.005, 0.007, 0.007, 0.001))


def HiTop(m):
    """The sides cropped, the top grown straight up out of them in tight curls and cut flat."""
    begin(m, 'HiTop'); cropped(m)
    def block(P):  # leans back over the hairline: its foot is higher in front
        z = P[:, 2] + 0.16 * np.minimum(0, P[:, 1] + 0.02) * ease(0.36, 0.26, P[:, 2]); return cut(stack(np.stack([P[:, 0], P[:, 1], z], 1), [(0.20, 0.146, 0.134, 0.008), (0.246, 0.1510, 0.1420, 0.008), (0.30, 0.1500, 0.1420, 0.008), (0.36, 0.1530, 0.1440, 0.008), (0.42, 0.1570, 0.1470, 0.008), (0.50, 0.1600, 0.150, 0.008)], 2.25), np.maximum(P[:, 2] - 0.424, 0.232 - z), k=0.055)
    low, high = (-0.19, -0.18, 0.19), (0.19, 0.19, 0.48); V, _ = net(block, low, high, 0.008); order = np.random.default_rng(8).permutation(len(V)); picked = []
    for p in V[order]:  # curls about as far apart as each other
        if not picked or ((np.array(picked) - p) ** 2).sum(1).min() > 0.0185 ** 2: picked.append(p)
    near = cKDTree(np.array(picked)); shape = lambda P: block(P) - 0.0065 * ease(0.235, 0.285, P[:, 2]) * (1 - (near.query(P)[0] / 0.0150) ** 2).clip(0)
    V, F = net(shape, low, high, 0.0068); V, F = fewer(V, F, 5000); V = settle(shape, V, 2); k = 0.66 + 0.34 * (1 - (near.query(V)[0] / 0.0135) ** 2).clip(0)
    m.sheet(V, F, slope(shape, V), 'Hair', k[:, None].repeat(3, 1), dyed(V[:, 2], (0.290, 0.365)), round_uv((0, 0.008, 0.3), (0, 0, 1), (1, 0, 0), 5, 0.10)(V, F))


def unit(v): v = np.asarray(v, float); return v / np.linalg.norm(v)


class darker:
    """Whatever is made meanwhile is a darker shade of the dye."""
    def __init__(s, m, by=0.64): s.m, s.by = m, by
    def __enter__(s): s.old = s.m.sheet; s.m.sheet = lambda V, F, nor, mat, col, *k: s.old(V, F, nor, mat, np.asarray(col) * s.by, *k)
    def __exit__(s, *_): s.m.sheet = s.old


class high:
    """Whatever is made meanwhile has its ends where it's low: from z = a down to z = b."""
    def __init__(s, m, a, b): s.m, s.a, s.b = m, a, b
    def __enter__(s): s.old = s.m.sheet; s.m.sheet = lambda V, F, nor, mat, col, alpha, uv: s.old(V, F, nor, mat, col, dyed(-np.asarray(V)[:, 2], (-s.a, -s.b)), uv)
    def __exit__(s, *_): s.m.sheet = s.old


def Balding(m):
    """Bald on top; short, wavy and bushy round the sides and back."""
    begin(m, 'Balding'); r = random.Random(3); a, x = locks(56, 304, 13, 5); b = np.abs((a + 180) % 360 - 180)
    top = PchipInterpolator((56, 75, 110, 180), (60, 56, 58, 66)); low = PchipInterpolator((56, 62, 76, 84, 100, 114, 130, 180), (74, 98, 103, 88, 90, 116, 124, 127)); side = ease(56, 64, b)
    comb(m, a, x, lambda _: low(b), way(a, top(b)), deep=0.03, notch=3, nt=12, rim=0.86, lift=lambda _, t: (-0.115 * (1 - ease(0, 0.30, t)) + 0.02 * math.sin(math.pi * t)) * np.ones_like(a) - 0.10 * (1 - side) * ease(0, 0.3, t))
    for f0, n, long in ((63, 21, 0.060), (76, 21, 0.066), (90, 19, 0.062), (106, 13, 0.056), (117, 9, 0.044)):
        for i in range(n):
            q = 60 + (i + 0.5 * (int(f0) % 2)) * 240 / (n - 0.5) + r.uniform(-4, 4); w = abs((q + 180) % 360 - 180); s = 1 if q < 180 else -1; f = f0 + r.uniform(-3, 3)
            if f > low(w) - 3 or f < top(w) + 1 or w < 58: continue
            d = way(q, f); back = way(q + s * 90, 90) * (1 if w < 150 else 0.25); down = np.array((0, 0, -1.0)); l = long * r.uniform(0.85, 1.2); k = r.uniform(-1, 1)
            p = [on(q, f, 0.95), on(q, f, 1.02) + back * l * 0.30 + down * l * 0.10, on(q, f, 1.05) + back * l * 0.62 + down * l * (0.34 + 0.1 * k), on(q, f, 1.10) + back * l * 0.92 + down * l * (0.45 + 0.25 * k) + d * 0.004]
            lock(m, p, (0.012, 0.019, 0.015, 0.0012), (0.007, 0.010, 0.008, 0.001), fine=3, seg=6)


def fall(m, a, x, roots, turn, hang, low, over=9, down=8, deep=0.045, flare=0.10, push=0.012, puff=None, wave=0.006, out=4, waist=0.16, crisp=False):
    """Hair over the head that hangs on past it where hang is 1: as Long has it."""
    b = np.abs(a); rows = []; q0 = deep * (1 - bulge(x)); tip = None
    for j in range(over + down + out + 1):
        t = min(1, j / over); d = arc(roots, turn, t); q = 1 - q0 * min(1, t / 0.25) + 0.03 * t + (puff(b, t) if puff else 0); p = MID + d * SIZE * q[:, None]
        if j > over:
            u = min(1, (j - over) / down); u = min(1, (j - over) / (down - 1) * 0.985) if crisp and j < over + down else u; z = p[:, 2] + (low - p[:, 2]) * u * hang; k = 1 - waist * math.sin(math.pi * max(0, u - 0.28) / 0.72 * 0.62) * hang + flare * ease(0.60, 1, u) * hang
            p = np.stack([p[:, 0] * k + wave * np.sin(u * 7 + b / 9) * hang * u, push * hang * u + p[:, 1] * (1 + (k - 1) * 0.35), z], 1)
            if u == 1: tip = p
        if j > over + down:
            u = (j - over - down) / out; inner = np.stack([tip[:, 0] * (0.86 - 0.16 * u), tip[:, 1] * (0.90 - 0.16 * u), tip[:, 2] + (0.105 - tip[:, 2]).clip(0) * u], 1); rim = MID + (tip - MID) * 0.88; p = rim * (1 - hang[:, None]) + inner * hang[:, None]
        rows.append(p)
    columns(m, np.array(rows), x, out=out)


def Mullet(m):
    """A heavy fringe, feathered over the ears, and long at the back."""
    begin(m, 'Mullet'); a, x = locks(-180, 180, 12, 7); b = np.abs(a); hang = ease(96, 112, b)
    turn = way(a, np.interp(b, (0, 42, 56, 72, 96, 112, 180), (76, 78, 90, 104, 106, 92, 92)) - 4.5 * (1 - bulge(x)) * (1 - hang)); low = np.interp(b, (96, 112, 135, 180), (0.03, -0.080, -0.100, -0.105)) + 0.022 * (1 - bulge(x)) * hang
    fall(m, a, x, np.tile(way(0, 10), (len(a), 1)), turn, hang, low, flare=0.36, push=0.010, puff=lambda b, t: 0.045 * np.exp(-((b - 80) / 40) ** 2) * math.sin(math.pi * min(1, t * 1.1)) + 0.05 * math.sin(math.pi * t) * np.exp(-(b / 60) ** 2))
    for s in (-1, 1):
        for q, f, h in ((10, 22, 1.20), (26, 25, 1.17)):  # the two that stand up where it's parted
            lock(m, [on(s * q * 0.35, 13, 0.97), on(s * q * 0.6, 15, h - 0.03), on(s * q, f, h), on(s * q * 1.25, f + 13, h - 0.07), on(s * q * 1.35, f + 24, 1.045)], (0.012, 0.019, 0.021, 0.018, 0.002), (0.006, 0.009, 0.009, 0.007, 0.001))
        for q, f, l in ((58, 62, 38), (72, 66, 40), (88, 68, 38), (104, 72, 36)):  # feathers, swept back
            lock(m, [on(s * q, f, 1.01), on(s * (q + 6), f + l * 0.4, 1.075), on(s * (q + 15), f + l * 0.8, 1.075), on(s * (q + 27), f + l, 1.10)], (0.014, 0.024, 0.019, 0.0015), (0.006, 0.009, 0.008, 0.001))


def Curls(m):
    """Bleached ringlets on top of cropped dark sides: ribbons that wind up into a point, dark where they grow."""
    begin(m, 'Curls'); r = random.Random(5); n = 640
    cropped(m)
    with darker(m, 0.8):
        a, x = locks(-180, 180, 15, 4); comb(m, a, x, line((0, 60), (45, 63), (64, 74), (120, 80), (180, 84)), np.tile(way(180, 8), (len(a), 1)), deep=0.03, notch=2, dark=0.45, lift=lambda a, t: 0.05 * (1 - ease(0.6, 1, t)) * np.ones_like(a), rim=0.9)
    for i in range(n):
        f = math.degrees(math.acos(1 - 2 * (i + 0.5) / n)); q = (i * 137.508 + r.uniform(-6, 6) + 180) % 360 - 180; low = np.interp(abs(q), (0, 40, 66, 120, 180), (66, 68, 79, 88, 92)) + r.uniform(-7, 3)
        if f > low: continue
        small = np.interp(low - f, (0, 25), (0.70, 1)); d = way(q, f); e = np.cross(d, unit((r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(-1, 1)))); e = unit(e); g = np.cross(d, e); tilt = math.radians(r.uniform(5, 50)); g = g * math.cos(tilt) + d * math.sin(tilt); ax = np.cross(e, g)
        R = r.uniform(0.0125, 0.0205) * small; turns = r.uniform(0.95, 1.55); k = 11; c = on(q, f, 1.02 + r.uniform(0.02, 0.13) * small); p = [on(q, f, 0.98)]
        for j in range(k):
            t = j / (k - 1); w = 2 * math.pi * turns * t; p.append(c + (e * math.cos(w) + g * math.sin(w)) * R * (1.10 - 0.70 * t) + ax * 0.020 * small * (t - 0.4))
        w = r.uniform(0.0085, 0.0125) * small; prof = np.interp(np.linspace(0, 1, k + 1), (0, 0.25, 0.6, 1), (0.6, 1, 0.8, 0.06)); lock(m, p, w * prof, w * 0.40 * prof, middle=c, fine=1, seg=4, dark=0.62, side=None, tips=(-0.25, 0.22))


def butterfly(m, c, out, up, size=0.042, cols=('#ffd23c', '#ffbe22', '#fff3b8', '#5a3a14')):
    out = Vector(unit(out)); up = Vector(up); up = (up - out * up.dot(out)).normalized(); rt = up.cross(out)
    def blob(p, dx, dy, dz, rx, ry, rz, col, mat='Gloss'):
        bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=6, radius=1); M_ = Matrix.Identity(4)
        for i, (v, q) in enumerate(((dx, rx), (dy, ry), (dz, rz))):
            for j in range(3): M_[j][i] = v[j] * q
        for j in range(3): M_[j][3] = p[j]
        if M_.to_3x3().determinant() < 0: M_[0][0], M_[1][0], M_[2][0] = -M_[0][0], -M_[1][0], -M_[2][0]
        m.add(bm, mat, col, M_, smooth=80, alpha=0.0)
    c = Vector(c)
    for s in (-1, 1):
        for deg, l, w, col in ((38, 1.0, 0.62, cols[0]), (-34, 0.74, 0.52, cols[1])):
            a = math.radians(deg); d = (rt * s * math.cos(a) + up * math.sin(a)); d = (d + out * 0.45).normalized(); n = d.cross(out.cross(d)).normalized(); v = d.cross(n).normalized(); n = d.cross(v).normalized()
            blob(c + d * size * l * 0.62, d, v, n, size * l * 0.60, size * w * 0.62, 0.0030, col); blob(c + d * size * l * 0.78 + out * 0.0022, d, v, n, size * l * 0.20, size * w * 0.24, 0.0032, cols[2])
    blob(c + out * 0.003, up, rt, out, size * 0.62, 0.0036, 0.0040, cols[3])


def Updo(m):
    """Pinned up high, the ends falling out of it, two long strands left out in front."""
    begin(m, 'Updo'); r = random.Random(8); hem = line((0, 55), (40, 70), (66, 98), (100, 104), (130, 128), (180, 134))
    with darker(m): pulled(m, way(180, 10), hem, 13, 11, deep=0.032, notch=1.5, nt=11, root=0.8)
    c, z = np.array((0, 0.026, 0.326)), np.array((0.140, 0.112, 0.078)); knob = lambda q, f, lift=1.0: c + way(q, f) * z * lift
    with darker(m): a, x = locks(-180, 180, 13, 9); comb(m, a, x, lambda a: np.full(a.shape, 128.0), np.tile(way(180, 6), (len(a), 1)), deep=0.06, notch=2, mid=c, size=z * 0.94, dark=0.5)
    n = 46
    for i in range(n):  # wound round and tucked in, every which way
        f = 8 + 104 * ((i + 0.5) / n) ** 0.62; q = i * 137.508 + r.uniform(-12, 12); turn = r.uniform(-55, 55); long = r.uniform(34, 52); o = knob(q, f); d = way(q, f); e = unit(np.cross(d, (0.01, 0, 1.0))); g = np.cross(d, e); go = e * math.cos(math.radians(turn)) + g * math.sin(math.radians(turn)); w = r.uniform(0.018, 0.027); high = r.uniform(0.08, 0.36); p = []
        for t in np.linspace(-1, 1, 6): v = d + go * math.tan(math.radians(long)) * t * 0.85; v = unit(v); p.append(c + v * z * (0.93 + high * (1 - t * t)))
        with darker(m, 0.64 if i % 4 == 0 else 1): lock(m, p, (w * 0.5, w * 0.9, w, w, w * 0.85, w * 0.4), (0.006, 0.011, 0.013, 0.013, 0.011, 0.005), middle=c, fine=3, seg=6)
    for i in range(20):  # the ends that got away: over the sides and down in front of and behind the ears, no two as long
        s = -1 if i % 2 else 1; k = i // 2; q = s * (52 + k * 8.5 + r.uniform(-5, 5)); w = r.uniform(0.014, 0.026); f0 = r.uniform(48, 80); f1 = r.uniform(62, 98); l = r.uniform(1.07, 1.17); bend = r.uniform(-9, 9)
        p = [knob(q, f0, 0.96), knob(q, f0 + 14, 1.16), on(q + bend * 0.3, 0.5 * f1 + 18, l + 0.06), on(q + bend, f1 - 6, l), on(q + bend * 2.2, f1 + 10, l - 0.02 + r.uniform(0, 0.10))]
        with darker(m, 0.64 if i % 5 == 0 else 1): lock(m, p, (w * 0.7, w, w, w * 0.7, 0.0012), (0.008, 0.011, 0.010, 0.007, 0.001), fine=3, seg=6)
    for i in range(7):  # and a few that stick up
        q = r.uniform(-180, 180); foot = knob(q, 30 + r.uniform(-15, 15), 1.0); d = unit(way(q, 50) + (0, 0, 0.6)); lock(m, [foot, foot + d * 0.030, foot + d * 0.045 + way(q, 90) * 0.022], (0.007, 0.006, 0.0008), (0.004, 0.004, 0.0008), fine=3, seg=6)
    for s in (-1, 1):
        for p, w in (([on(s * 6, 40, 0.99), on(s * 24, 54, 1.055), on(s * 46, 72, 1.075), (s * 0.158, -0.108, 0.130), (s * 0.150, -0.112, 0.060), (s * 0.142, -0.124, -0.020), (s * 0.128, -0.136, -0.105)], (0.007, 0.011, 0.011, 0.010, 0.009, 0.007, 0.001)),
                     ([on(s * 26, 42, 0.99), on(s * 48, 62, 1.05), on(s * 64, 84, 1.06), (s * 0.176, -0.066, 0.110), (s * 0.170, -0.078, 0.045), (s * 0.176, -0.094, -0.040)], (0.006, 0.009, 0.009, 0.007, 0.006, 0.001))): lock(m, p, w, [v * 0.6 for v in w])
    butterfly(m, knob(38, 74, 1.42), way(24, 72), (0.25, 0, 1))


KNOTS = [(-15, 36, 0.027), (15, 36, 0.027), (-49, 47, 0.028), (49, 47, 0.028), (-94, 40, 0.036), (94, 40, 0.036), (0, 4, 0.027), (-152, 37, 0.028), (152, 37, 0.028)]


def Knots(m):
    """The top in sections, each twisted into a knot with its ends sticking out; the rest loose, to the jaw."""
    begin(m, 'Knots'); r = random.Random(12); loose = []; poles = np.array([way(a, f) for a, f, _ in KNOTS]); edge = line((0, 55), (40, 69), (64, 97), (84, 99), (100, 84), (118, 64), (180, 62))
    a, x = locks(92, 268, 12, 5); a_ = a - 360 * (a > 180); b = np.abs(a_); hang = ease(92, 106, b); low = np.interp(b, (92, 110, 180), (0.05, -0.030, -0.050)) + 0.030 * (1 - bulge(x)) + 0.012 * np.sin(a / 11)
    order = np.arange(len(a)); fall(m, a_, x, way(a_, edge(a_) - 3), way(a_, 93 + 0 * a_), hang, low, over=6, flare=0.24, push=0.006, puff=lambda b, t: 0.03 * math.sin(math.pi * t) - 0.06 * max(0, 1 - t / 0.2), wave=0.010)
    for k, (d0, (ka, kf, R)) in enumerate(zip(poles, KNOTS)):
        e = unit(np.cross(d0, (0.02, 1, 0.1))); g = np.cross(d0, e); ang, y = locks(0, 360, 26, 60 + k, 0.2); ends, cell_ = [], []
        for w in np.radians(ang):
            t = e * math.cos(w) + g * math.sin(w); T = np.radians(np.arange(4, 95, 0.75)); P = np.cos(T)[:, None] * d0 + np.sin(T)[:, None] * t
            f = np.degrees(np.arccos(np.clip(P[:, 2], -1, 1))); q = np.degrees(np.arctan2(P[:, 0], -P[:, 1])); other = np.delete(P @ poles.T, k, 1).max(1) > P @ d0 + 0.0; stop = other | (f > edge(q)); i = int(np.argmax(stop)) if stop.any() else len(T) - 1; ends.append(P[i]); cell_.append(other[i])
        ends, cell_ = np.array(ends), np.array(cell_, float); rows = []; n = len(ang)
        for j in range(12):
            t = min(1, j / 10); d = arc(np.tile(d0, (n, 1)), ends, t); q = 1 - 0.026 * (1 - bulge(y)) * min(1, t / 0.5) - 0.045 * cell_ * ease(0.80, 1, t) + 0.012 * math.sin(math.pi * t); rows.append(MID + d * SIZE * (q * (0.90 if j > 10 else 1))[:, None])
        columns(m, np.array(rows), y, root=0.7)
        c = MID + d0 * SIZE * 1.0 + d0 * R * 0.62; ax = d0; a2, y2 = locks(0, 360, 60, 80 + k, 0.15); rows = []
        for t in np.linspace(0.04, 1, 11):
            w = np.radians(a2) + 2.4 * t * (1 if ka > 0 else -1); rad = R * math.sin(math.pi * t) ** 0.85 * (1 - 0.13 * (1 - bulge(y2))); rows.append(c - ax * math.cos(math.pi * t) * R * 0.80 + (np.cos(w) * rad)[:, None] * e + (np.sin(w) * rad)[:, None] * g)
        with darker(m): columns(m, np.array(rows)[::-1], y2, dark=0.55, root=0.8)
        for i in range(8):  # its ends
            w = i * 2 * math.pi / 7 + r.uniform(-0.3, 0.3); o = (e * math.cos(w) + g * math.sin(w)) * (i < 7); l = R * r.uniform(1.6, 2.8); v = unit(o * r.uniform(0.8, 1.3) + ax * 0.75 + np.array((0, 0, 0.35)))
            loose.append((1 if i % 3 else 0.64, [c + o * R * 0.35, c + o * R * 0.7 + v * l * 0.45, c + o * R * 0.7 + v * l * 0.78 + np.array((0, 0, 0.004)), c + o * R * 0.7 + v * l * 1.12], (0.010, 0.0095, 0.006, 0.0008), (0.007, 0.0065, 0.004, 0.0008), c))
    done(m, 'Knots')
    for by, p, w, h, c in loose:
        with darker(m, by): lock(m, p, w, h, middle=c, fine=2, seg=5)
    for s in (-1, 1): lock(m, [on(s * 66, 84, 0.99), on(s * 72, 98, 1.04), on(s * 74, 116, 1.06), on(s * 72, 132, 1.12)], (0.005, 0.008, 0.007, 0.001), (0.004, 0.005, 0.005, 0.001))


def Clips(m):
    """The front in little sections, tied and crossed over into a net, with butterfly clips; the rest straight, to the shoulders."""
    begin(m, 'Clips'); r = random.Random(4); edge = line((0, 56), (40, 68), (64, 92), (84, 98), (100, 96), (180, 96))
    with high(m, 0.23, 0.02):
        a, x = locks(-180, 180, 12, 7); b = np.abs(a); hang = ease(88, 102, b); turn = way(a, np.where(b < 92, edge(a), 94) - 2 * (1 - bulge(x)) * (1 - hang)); low = np.interp(b, (88, 102, 180), (0.02, -0.072, -0.082)) + 0.008 * (1 - bulge(x))
        fall(m, a, x, np.tile(way(180, 14), (len(a), 1)), turn, hang, low, flare=0.16, push=0.010, deep=0.035, wave=0.002, waist=0.10, crisp=True, down=11)
        for s in (-1, 1):  # what comes out of the last ties and falls beside the face
            for q, f, z, w in ((80, 44, -0.060, 0.021), (94, 42, -0.074, 0.024), (108, 44, -0.080, 0.024)):
                e = on(s * (q + 8), 92, 1.10); lock(m, [on(s * (q - 4), f, 1.00), on(s * q, f + 14, 1.075), on(s * (q + 4), f + 32, 1.10), e, (e[0] * 1.0, e[1] + 0.004, 0.06), (e[0] * 0.98, e[1] + 0.004, z + 0.03), (e[0] * 0.98, e[1] + 0.003, z)], (0.012, w * 0.9, w, w, w, w * 0.85, w * 0.45), (0.006, 0.009, 0.010, 0.010, 0.009, 0.007, 0.004), side=way(s * q, 90))
    Q = np.linspace(-76, 76, 9); f1 = lambda q: edge(q) - 15; f2 = lambda q: edge(q) - 31; H = np.concatenate([[-86], (Q[1:] + Q[:-1]) / 2, [86]]); flat = lambda n, w: ([w * 0.55] + [w] * (n - 2) + [w * 0.45], [w * 0.42] + [w * 0.55] * (n - 2) + [w * 0.35])
    def strand(p, q, w, high=1.055):
        A, B = way(*p), way(*q); pts = [MID + arc(A, B, t) * SIZE * (1.0 + (high - 1.0) * (0.45 + 0.55 * math.sin(math.pi * t))) for t in np.linspace(0, 1, 5)]; lock(m, pts, *flat(5, w), fine=2, seg=6)
    def knot(q, f, col='#2a1d16', k=0.0085):
        bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=9, v_segments=6, radius=1); m.add(bm, 'Rubber', col, Matrix.Translation(Vector(on(q, f, 1.055))) @ scale(k, k, k), smooth=80, alpha=0.0)
    with high(m, -1, -2):
        for q in Q:
            for o in (-7, 0, 7): strand((q + o, float(edge(q + o)) + 0.5), (q, float(f1(q))), 0.0115, 1.045)
        for i, q in enumerate(Q):
            for h in (H[i], H[i + 1]): strand((q, float(f1(q))), (h, float(f2(h))), 0.0115, 1.060)
        for h in H: strand((h, float(f2(h))), (h * 1.25 if abs(h) > 50 else h * 1.5, 14 if abs(h) < 50 else 26), 0.0190, 1.075)
    for q in Q: knot(q, float(f1(q)))
    teal = ('#27b3c8', '#1d97b4', '#a8f0f2', '#0f5c70')
    for i, h in enumerate(H):
        knot(h, float(f2(h)))
        if i % 2 or i in (0, len(H) - 1): butterfly(m, on(h, float(f2(h)), 1.115), way(h, max(18, float(f2(h)) - 6)), (0.25 * (-1) ** i, 0, 1), 0.031, teal)
    for s in (-1, 1): butterfly(m, on(s * 92, 70, 1.175), way(s * 88, 80), (0.2 * s, 0, 1), 0.031, teal)


def Swoop(m):
    """Parted on the side: a long fringe swept over to the other side, the rest layered and brushed back over the ears."""
    begin(m, 'Swoop'); r = random.Random(9); PART = 27; front, crown = way(PART, 47), way(168, 20)
    sign = lambda a: (np.asarray(a, float) + 180) % 360 - 180
    hem = PchipInterpolator((-180, -128, -112, -96, -78, -62, -40, -12, 12, PART, 44, 62, 78, 96, 112, 128, 180), (130, 125, 112, 99, 99, 96, 84, 72, 61, 57, 63, 80, 97, 99, 112, 125, 130))
    a, x = locks(PART - 360, PART, 12, 6); d = np.minimum(np.abs(a - PART), np.abs(a - PART + 360)); k = np.clip(d / 125, 0, 1)[:, None]; roots = arc(np.tile(front, (len(a), 1)), np.tile(crown, (len(a), 1)), k)
    with darker(m): comb(m, a, x, lambda a: hem(sign(a)), roots, deep=0.040, notch=4, nt=15, root=0.7, lift=lambda a, t: 0.050 * math.sin(math.pi * min(1, t * 1.1 + 0.05)) * np.exp(-(d / 95) ** 2) + 0.022 * t - 0.03 * max(0, 1 - t / 0.12))
    def sweep(p, w, k=0.42, two=False):
        n = len(p); shape = [0.45] + [0.95] + [1.0] * (n - 4) + [0.80, 0.07]
        with darker(m, 0.64 if two else 1): lock(m, [on(*q) for q in p], [w * v for v in shape], [max(0.001, w * k * v) for v in shape], fine=4)
    # the fringe: up out of the parting, over, and down past the eye
    for i, (f0, q1, f1, q2, f2, q3, f3, l) in enumerate(((44, 2, 43, -28, 62, -47, 90, 1.085), (40, -6, 38, -38, 58, -58, 95, 1.105), (35, -16, 32, -50, 54, -69, 99, 1.115), (30, -30, 27, -64, 52, -80, 98, 1.115), (25, -48, 23, -80, 52, -94, 97, 1.105))):
        sweep([(PART - 3, f0, 0.99), (PART - 13, f0 - 1, l), (q1, f1, l + 0.035), ((q1 + q2) / 2, (f1 + f2) / 2 - 3, l + 0.03), (q2, f2, l), ((q2 + q3) / 2 - 2, (f2 + f3) / 2, l - 0.02), (q3, f3, 1.085)], 0.0265, two=i == 3)
    for q, f, e, g in ((-26, 50, -36, 85), (-40, 58, -53, 100)): sweep([(q + 14, f - 14, 1.09), (q, f, 1.115), (q - 7, f + 14, 1.10), (e - 3, g - 12, 1.085), (e, g, 1.085)], 0.0085, 0.6)  # loose ones
    # the short side, brushed back over the ear
    for i, (f0, q1, f1, q2, f2, l) in enumerate(((46, 56, 62, 88, 88, 1.055), (41, 62, 52, 104, 86, 1.075), (35, 72, 44, 120, 84, 1.085), (28, 90, 38, 138, 82, 1.085))):
        sweep([(PART + 4, f0, 0.99), (PART + 14, f0 + 2, l), (q1, f1, l + 0.02), ((q1 + q2) / 2, (f1 + f2) / 2 + 1, l + 0.01), (q2, f2, l), (q2 + 13, f2 + 11, l + 0.035)], 0.0245, two=i == 2)
    # layers round the back, tips flicking out
    for ring, (f0, n, long, l) in enumerate(((88, 9, 36, 1.055), (62, 9, 42, 1.075), (17, 8, 62, 1.075))):
        for i in range(n):
            q = 96 + (i + 0.5 * (ring % 2)) * 168 / (n - 0.5) + r.uniform(-4, 4); s = 1 if q < 180 else -1; w = abs(sign(q)); long_ = long * r.uniform(0.88, 1.1); turn_ = s * 10 * (w < 165)
            if ring == 0 and w < 112: continue
            sweep([(q - turn_, f0 - 10, 0.97 if ring < 2 else 1.02), (q - turn_ * 0.5, f0 + 6, l), (q, f0 + long_ * 0.45, l + 0.01), (q + turn_ * 0.6, f0 + long_ * 0.78, l), (q + turn_ * 1.3, f0 + long_, l + (0.045 if w < 150 else 0.01))], 0.0250, two=True)
            if (i + ring) % 2 == 0: k = r.uniform(-4, 4); sweep([(q - turn_ + k, f0 + 2, 1.0), (q - turn_ * 0.5 + k, f0 + 12, l + 0.025), (q + k, f0 + long_ * 0.5, l + 0.045), (q + turn_ * 0.6 + k, f0 + long_ * 0.75, l + 0.035), (q + turn_ * 1.2 + k, f0 + long_ * 0.95, l + 0.03)], 0.0105, 0.5)


def Gelled(m):
    """Cropped, the top a little longer and gelled into thin, bent spikes."""
    begin(m, 'Gelled'); r = random.Random(7); a = np.linspace(-180, 180, 73); x = np.full(73, 0.5)
    comb(m, a, x, CROP, np.tile(way(180, 12), (73, 1)), deep=0, notch=0, nt=12, mid=CLOSE_MID, size=CLOSE, rim=0.94, tile=0.10, strands=0.5, root=1.0, tips=None); done(m, 'Gelled'); n = 330
    for i in range(n):
        f = math.degrees(math.acos(1 - 2 * (i + 0.5) / n)); q = (i * 137.508 + r.uniform(-6, 6) + 180) % 360 - 180; b = abs(q)
        if f > np.interp(b, (0, 45, 70, 120, 180), (58, 60, 72, 78, 84)): continue
        d = way(q, f); front = b < 60 and f > 38; long = r.uniform(0.050, 0.070) * np.interp(f, (0, 50, 84), (1, 1, 0.65)); lean = way(q + r.uniform(-70, 70), 90); up = np.array((0, 0, 1.0)); foot = on(q, f, 0.93)
        v = d * 0.9 + up * 0.45; k = r.uniform(0.25, 0.65); drop = -0.75 if front and r.random() < 0.55 else r.uniform(-0.25, 0.1)
        p = [foot, foot + v * long * 0.42, foot + v * long * 0.80 + lean * long * k * 0.35, foot + v * long * 1.0 + lean * long * k + up * long * drop * 0.55]
        w = r.uniform(0.0090, 0.0120); lock(m, p, (w, w * 0.95, w * 0.62, 0.0008), (w * 0.75, w * 0.7, w * 0.45, 0.0008), fine=3, seg=6, side=way(q + 90, 90), dark=0.80, tips=(0.34, 0.60))


def Hair(m):
    for style in (Bowl, Curtains, Spikes, Ponytail, Long, Afro, Buzz, Buns, HiTop, Balding, Mullet, Curls, Updo, Knots, Clips, Swoop, Gelled): style(m)
