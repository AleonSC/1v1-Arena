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


def Hair(m):
    for style in (Bowl, Curtains, Spikes, Ponytail, Long, Afro, Buzz, Buns, HiTop): style(m)
