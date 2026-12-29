"""Everything in Sumo Ring that isn't a wrestler: python3 things.py. The ring, what stands in the lake, what floats on it, and the rice ball.

The ring shrinks while they fight, so it is written round a circle of 1: where a corner really is, SumoSolid.shader works out from
two numbers, how much of the ring's size goes into it and how many metres further out it is. Everything else is in metres.
"""
from base import *

WATER = -5.9                                    # the same as Water in SumoScene.cs
RED, DARK, STRAW_, PALE, TIMBER = '#c23a22', '#23222c', '#e6c777', '#f4ecd8', '#5b3d2c'
# Where lanterns hang, also for what they do to the water: the same as in SumoScene.cs
POSTS = [(-11.8, 7.6), (11.8, 7.6), (-12.9, -1.6), (12.9, -1.6)]
dice = np.random.default_rng(11)


def smooth_noise(n, cells, seed):
    """Round a circle, without a seam."""
    g = np.random.default_rng(seed).uniform(-1, 1, cells); x = np.arange(n) * cells / n; i = x.astype(int); f = x - i; f = f * f * (3 - 2 * f)
    return g[i % cells] * (1 - f) + g[(i + 1) % cells] * f


class Round(Still):
    def sweep(s, rows, col, kind, seg=168, wobble=0., seed=0):
        """rows: (how much of the ring's size, metres further out, height). Colours may be one for each row."""
        th = np.linspace(0, 2 * np.pi, seg + 1); d = np.stack([np.sin(th), np.zeros_like(th), np.cos(th)], 1); at, more = [], []
        for j, (k, a, y) in enumerate(rows):
            w = np.zeros(seg + 1)
            if wobble and j > 1: w = wobble * (smooth_noise(seg, 22, seed + j // 3) * .6 + smooth_noise(seg, 57, seed + 7 + j // 2) * .5 + smooth_noise(seg, 9, seed + 3) * .7); w = np.append(w, w[0])
            at.append(d * [1, 0, 1] + [0, y, 0]); more.append(np.stack([a + w, np.full(seg + 1, k)], 1))
        at, more = np.stack(at), np.stack(more); real = at * [1, 0, 1] * (more[..., :1] + 6 * more[..., 1:]) + at * [0, 1, 0]   # at a middling size, for which way they face
        du = np.gradient(real, axis=1); dv = np.gradient(real, axis=0); n = np.cross(dv, du); i0 = np.linalg.norm(n, axis=-1) < 1e-9; n[i0] = [0, 1, 0]
        r, m = len(rows), seg + 1; f = [[j * m + i, j * m + i + 1, j * m + m + i + 1] for j in range(r - 1) for i in range(seg)] + [[j * m + i, j * m + m + i + 1, j * m + m + i] for j in range(r - 1) for i in range(seg)]
        c = np.repeat([rgb(x) for x in col], m, 0) if isinstance(col, list) else col
        return s.add(at.reshape(-1, 3), n.reshape(-1, 3), f, c, kind, part=128, more=more.reshape(-1, 2))
    def tied(s, angle, k, build):
        """Something of its own, tied on at an angle: made with x along the ring, y up and z outwards."""
        q = Still(); build(q); a = np.radians(angle); out, along = np.array([np.sin(a), 0, np.cos(a)]), np.array([np.cos(a), 0, -np.sin(a)])
        for v, n, c, kind, f in zip(q.v, q.n, q.c, q.k, q.f):
            m = len(v); at = np.repeat([out], m, 0) + np.stack([np.zeros(m), v[:, 1], np.zeros(m)], 1); nn = n[:, :1] * along + n[:, 1:2] * [0, 1, 0] + n[:, 2:] * out
            s.add(at, nn, f - f.min(), c, kind[0], part=np.round(v[:, 0] * 100 + 128), more=np.stack([v[:, 2], np.full(m, k)], 1))

def ring():
    CLAY, CLIFF, LIP = 30, 31, 32; r = Round()
    r.sweep([(k, 0, 0) for k in (0.001, .2, .4, .6, .8, .92, 1)], '#dba862', CLAY)
    r.v[-1][:, 1] = 0; r.n[-1][:] = [0, 1, 0]
    r.sweep([(1, 0, 0), (1, .015, -.10), (1, .0, -.24), (1, -.05, -.36)], '#c08a4c', LIP)
    r.sweep([(.985, -.05, -.34), (.95, -.02, -.55), (.92, 0, -.9), (.90, .02, -1.35), (.885, 0, -1.9), (.87, .02, -2.5), (.86, .02, -3.2), (.85, .02, -3.9), (.85, .02, -4.6), (.87, .06, -5.2), (.90, .2, -5.7), (.92, .32, -6.3)], '#8a5c3c', CLIFF, wobble=.26, seed=4)
    n = 12; rope = [(1, -.16 + .165 * np.cos(t), .045 + .165 * np.sin(t)) for t in np.linspace(np.pi + .6, -.6, n)]
    r.sweep(rope, STRAW_, STRAW)

    def streamer(q):
        """Paper folded into lightning: white against the dark, so that the edge can be seen."""
        w, h = .15, .17; x = 0
        for i in range(4):
            y = -.02 - i * h; lean = .055 * i; z0, z1 = .06 + .012 * i, .075 + .012 * i
            q.quad((x - w / 2, y - .05, z0), (x + w / 2, y + .05, z0), (x + w / 2 + .03, y - h + .05, z1), (x - w / 2 + .03, y - h - .05, z1), PALE if i % 2 == 0 else '#ddd6c6', PAPER, opened=1 - .25 * i); x += .085 * (1 if i % 2 == 0 else -1) + .02
    for i in range(16): r.tied(i * 22.5 + 11.25, 1, streamer)
    def knot(q):   # where the rope is tied, at the far side
        q.ball((0, .16, -.14), (.27, .20, .22), STRAW_, FRINGE); q.ball((-.30, .13, -.13), (.19, .16, .17), STRAW_, FRINGE); q.ball((.30, .13, -.13), (.19, .16, .17), STRAW_, FRINGE)
        for s in (-1, 1): q.tube([(s * .16, .12, .0), (s * .24, -.05, .12), (s * .27, -.45, .15), (s * .30, -.80, .16)], (.085, .095, .11, .15), STRAW_, FRINGE)
    r.tied(0, 1, knot)
    r.write('Ring', 3000)


# ---------------------------------------------------------------- what stands in the lake

def lantern(s, c, r, h, part=0, seg=18, red=False, tassel=True):
    c = np.asarray(c, float); prof = [(r * (.62 + .38 * np.sin(np.pi * (.12 + .76 * t))) , (t - .5) * h) for t in np.linspace(0, 1, 9)]
    s.lathe(c, prof, '#e8482c' if red else '#ffd98a', LANTERN, seg, part=part, more=(h, c[1]))
    for sg in (-1, 1): s.lathe(c + [0, sg * h * .53, 0], [(0, -.07 * h), (r * .72, -.07 * h), (r * .72, .07 * h), (0, .07 * h)], DARK, WOOD, seg, part=part)
    if tassel: s.lathe(c - [0, h * .60 + .35 * h, 0], [(.0, 0), (r * .20, 0), (r * .12, .35 * h), (0, .35 * h)], RED, CLOTH, 8, part=part)

def still():
    s = Still()
    for i, (x, z) in enumerate(POSTS):
        side = -1 if x > 0 else 1
        s.box((x, -1.7, z), (.15, 4.9, .15), TIMBER, WOOD); s.box((x + side * .55, 2.75, z), (1.15, .09, .10), TIMBER, WOOD); s.box((x + side * .38, 2.35, z), (.55, .05, .05), TIMBER, WOOD, R=turned(z=side * 38))
        s.box((x + side * .55, 3.02, z), (1.45, .05, .48), DARK, ROOF, R=turned(x=14)); s.box((x + side * .55, 3.12, z), (1.45, .045, .07), DARK, ROOF)
        s.tube([(x + side * 1.35, 2.7, z), (x + side * 1.35, 2.15, z)], .025, DARK, WOOD, 6); lantern(s, (x + side * 1.35, 1.35, z), .62, 1.45, red=i > 1)
        for j in range(5): a = j * 1.26 + i; rr = .32 + .16 * np.sin(j * 7.3 + i); s.ball((x + np.cos(a) * .5, WATER - .05, z + np.sin(a) * .5), (rr, rr * .8, rr), '#4c4a58', ROCK, 7, 5)

    # The gate, in the water like the one at Itsukushima. It is made too large, and then put behind the ring
    whole, s = s, Still(); R = turned(yaw=-16); o = np.zeros(3); at = lambda x, y, z: o + R @ np.array([x, y, z], float)
    for sg in (-1, 1):
        s.tube([at(sg * 3.75, -6.6, 0), at(sg * 3.55, -2, 0), at(sg * 3.35, 2.6, 0)], (.55, .47, .42), RED, LACQUER, 16); s.lathe(at(sg * 3.76, -6.3, 0), [(.66, 0), (.66, 1.25), (.55, 1.25)], DARK, WOOD, 16)
        for f in (-1, 1): s.tube([at(sg * 3.72, -6.6, f * 1.7), at(sg * 3.6, -.9, f * 1.5)], (.28, .24), RED, LACQUER, 10); s.box(at(sg * 3.6, -.8, f * 1.5), (.42, .09, .42), DARK, ROOF, R=R)
        for y in (-3.4, -1.6): s.box(at(sg * 3.64, y, 0), (.10, .17, 2.05), RED, LACQUER, R=R)
    s.box(at(0, .55, 0), (4.7, .30, .20), RED, LACQUER, R=R); s.box(at(0, 1.45, 0), (.62, .62, .16), DARK, LACQUER, R=R); s.box(at(0, 1.45, -.17), (.44, .46, .03), '#d9a441', LACQUER, R=R)
    n = 12   # the lintel curves up towards its ends
    for (y, half, high, deep, col, kind) in ((2.65, 5.0, .26, .34, RED, LACQUER), (3.10, 5.5, .20, .52, DARK, ROOF), (3.36, 5.75, .09, .70, '#3d3a48', ROOF)):
        X = np.linspace(-half, half, n + 1); Y = y + .75 * (np.abs(X) / half) ** 2.6
        for i in range(n):
            a, b = (X[i], Y[i]), (X[i + 1], Y[i + 1]); P = lambda q, e, z: at(q[0], q[1] + e * high, z * deep)
            s.quad(P(a, 1, -1), P(a, 1, 1), P(b, 1, 1), P(b, 1, -1), col, kind); s.quad(P(a, -1, -1), P(b, -1, -1), P(b, 1, -1), P(a, 1, -1), col, kind); s.quad(P(a, -1, 1), P(a, 1, 1), P(b, 1, 1), P(b, -1, 1), col, kind); s.quad(P(a, -1, -1), P(a, -1, 1), P(b, -1, 1), P(b, -1, -1), col, kind)
        for q, sg in ((0, -1), (n, 1)): s.quad(at(X[q], Y[q] - high, -deep), at(X[q], Y[q] - high, deep), at(X[q], Y[q] + high, deep), at(X[q], Y[q] + high, -deep), col, kind)

    for v, n, c, k, op, f in zip(s.v, s.n, s.c, s.k, s.o, s.f): whole.add((v - [0, WATER, 0]) * .68 + [5.6, WATER, 14.5], n, f - f.min(), c, k[0], opened=op)
    s = whole

    # An islet with an old pine that leans over the water
    def rock(c, r, seed):
        g = np.random.default_rng(seed); q = Still(); q.ball((0, 0, 0), 1, '#4c4a58', ROCK, 11, 7); v = q.v[0]
        k = 1 + .30 * np.sin(v[:, 0] * 3.1 + seed) * np.cos(v[:, 2] * 2.7 + seed * 2) + .16 * np.sin(v[:, 1] * 6 + v[:, 0] * 4 + seed); v = v * k[:, None] * r + c; f = q.f[0]
        for t in f: p = v[t]; m = np.cross(p[1] - p[0], p[2] - p[0]); l = np.linalg.norm(m); (l > 1e-9) and s.add(p, [m / l if (m @ (p.mean(0) - c)) > 0 else -m / l] * 3, [0, 1, 2], '#5a5768', ROCK)
    for c, r, sd in (((-17.5, WATER + .1, 13.5), (3.4, 2.0, 2.4), 1), ((-15.2, WATER, 11.6), (1.9, 1.1, 1.5), 2), ((-20.4, WATER, 12.0), (2.0, 1.5, 1.7), 3), ((19.5, WATER, 9.5), (1.7, .9, 1.3), 4), ((18.0, WATER, 8.3), (.9, .5, .8), 5), ((-9.2, WATER, -6.4), (1.2, .7, .9), 6), ((9.8, WATER, -5.6), (1.0, .55, .8), 7)): rock(np.array(c), np.array(r), sd)
    trunk = [(-18, -4.6, 13.6), (-17.4, -3.2, 13.4), (-18.0, -1.6, 13.2), (-16.9, -.2, 13.0), (-15.2, .7, 12.7), (-13.6, 1.0, 12.4)]; s.tube(trunk, (.55, .46, .40, .33, .22, .10), '#3a2c30', WOOD, 9)
    s.tube([(-17.9, -1.7, 13.2), (-19.4, -.5, 13.4), (-20.6, .3, 13.3)], (.28, .20, .08), '#3a2c30', WOOD, 7); s.tube([(-17.0, -.3, 13.0), (-17.2, 1.3, 13.4), (-16.6, 2.2, 13.3)], (.26, .17, .08), '#3a2c30', WOOD, 7)
    for x, y, z, r in ((-13.4, 1.35, 12.4, 1.25), (-15.0, 1.45, 12.0, 1.35), (-16.4, 2.75, 13.2, 1.7), (-18.2, 1.75, 13.6, 1.25), (-20.6, .75, 13.3, 1.4), (-19.2, .45, 12.4, 1.05), (-12.2, .75, 12.2, .85)):
        s.ball((x, y, z), (r, r * .30, r * .72), '#2f6b4f', LEAF, 18, 8); s.ball((x - r * .35, y + r * .2, z + .1), (r * .62, r * .24, r * .5), '#2f6b4f', LEAF, 14, 7)
    s.write('Still', 1000)


# ---------------------------------------------------------------- what floats on it: one bone each, in the order of Floats in SumoScene.cs

KIMONO = ['#2d4f86', '#8c2f39', '#4b6b4f', '#c98a3b', '#5a4a73', '#d9cfb8', '#355e73', '#a8563c', '#77834a', '#c46a72']

def person(s, c, yaw, part, own):
    hop = (dice.uniform(0, 1), 1); R = turned(yaw=yaw); g = dice.uniform(.92, 1.1); c = np.asarray(c, float); at = lambda x, y, z: c + R @ (np.array([x, y, z], float) * g); k = dict(part=part, more=hop); col = own if own and dice.random() < .55 else KIMONO[dice.integers(len(KIMONO))]
    s.lathe(c, [(.34 * g, 0), (.31 * g, .35 * g), (.23 * g, .72 * g), (.09 * g, .86 * g)], col, FOLK, 10, squash=(1.1, .9), R=R, **k); s.ball(at(0, 1.03, .02), .19 * g, '#eecaa4', FOLK, 10, 7, **k)
    s.ball(at(0, 1.10, -.045), (.20 * g, .165 * g, .19 * g), '#17161a', HAIR, 10, 6, **k)
    if dice.random() < .5: s.ball(at(0, 1.28, -.03), (.055 * g, .07 * g, .10 * g), '#17161a', HAIR, 7, 5, **k)
    else: s.ball(at(0, 1.22, -.12), (.13 * g, .10 * g, .09 * g), '#17161a', HAIR, 8, 5, **k)
    what = dice.random()
    if what < .62:   # an arm in the air, and in some of them a fan
        sg = dice.choice((-1, 1)); s.tube([at(sg * .20, .70, .04), at(sg * .37, .92, .14), at(sg * .34, 1.24, .20)], (.085, .075, .05), col, FOLK, 7, **k); s.ball(at(sg * .34, 1.29, .20), .058 * g, '#eecaa4', FOLK, 7, 5, **k)
        if what < .36: s.lathe(at(sg * .34, 1.58, .22), [(0, -.012), (.21 * g, -.012), (.21 * g, .012), (0, .012)], own or PALE, PAPER, 14, R=R @ rot(78), **k); s.tube([at(sg * .34, 1.26, .20), at(sg * .34, 1.45, .215)], .018, TIMBER, WOOD, 5, **k)
        else:
            q = -sg; s.tube([at(q * .20, .70, .04), at(q * .38, .90, .12), at(q * .33, 1.20, .18)], (.085, .075, .05), col, FOLK, 7, **k); s.ball(at(q * .33, 1.25, .18), .058 * g, '#eecaa4', FOLK, 7, 5, **k)

def hull(s, part, L, W, H, col):
    """Bow towards +x."""
    n = 14; t = np.linspace(-1, 1, n + 1); X = t * L; wide = W * np.clip(1 - np.abs(t) ** 3.2 * np.where(t > 0, .98, .55), .03, 1); top = H + .55 * np.clip(t, 0, 1) ** 3 + .22 * np.clip(-t, 0, 1) ** 4
    for i in range(n):
        for sg in (-1, 1):
            a, b, c, d = (X[i], -.25, sg * wide[i] * .62), (X[i + 1], -.25, sg * wide[i + 1] * .62), (X[i + 1], top[i + 1], sg * wide[i + 1]), (X[i], top[i], sg * wide[i])
            s.quad(a, b, c, d, col, WOOD, part=part)
            s.quad((X[i], top[i] - .13, sg * (wide[i] + .012)), (X[i + 1], top[i + 1] - .13, sg * (wide[i + 1] + .012)), (X[i + 1], top[i + 1] + .02, sg * (wide[i + 1] + .012)), (X[i], top[i] + .02, sg * (wide[i] + .012)), DARK, WOOD, part=part)
            s.quad((X[i], top[i], sg * wide[i]), (X[i + 1], top[i + 1], sg * wide[i + 1]), (X[i + 1], top[i + 1], sg * wide[i + 1] * .86), (X[i], top[i], sg * wide[i] * .86), '#a87a50', WOOD, part=part)
        s.quad((X[i], .12, -wide[i]), (X[i + 1], .12, -wide[i + 1]), (X[i + 1], .12, wide[i + 1]), (X[i], .12, wide[i]), '#8c6340', WOOD, part=part, opened=.55)
    s.quad((-L, -.25, -wide[0] * .62), (-L, -.25, wide[0] * .62), (-L, top[0], wide[0]), (-L, top[0], -wide[0]), col, WOOD, part=part)

def banner(s, part, x, z, high, col):
    s.tube([(x, 0, z), (x, high, z)], .035, TIMBER, WOOD, 6, part=part); s.box((x + .30, high - .05, z), (.34, .025, .025), TIMBER, WOOD, part=part); n = 8
    for i in range(n):   # more: how far down it is, which lets the wind at it
        y0, y1 = high - .1 - i * .26, high - .1 - (i + 1) * .26
        s.quad((x + .05, y0, z), (x + .62, y0, z), (x + .62, y1, z), (x + .05, y1, z), PALE if i in (1, 2, 4, 5) else col, PAPER, part=part, more=(i / n, 0))

def floats():
    s = Still(); own = ['#c8281c', '#1f4f9e']
    for b, (L, W, fans, seats) in enumerate(((3.4, 1.05, own[0], 5), (3.4, 1.05, own[1], 5), (2.7, .95, None, 4), (2.7, .95, None, 4))):
        hull(s, b, L, W, .55, '#7a5138')
        for i in range(seats):
            for sg in (-1, 1): person(s, (-L * .70 + i * L * 1.28 / (seats - 1) + dice.uniform(-.1, .1), .12, sg * W * .42 + dice.uniform(-.06, .06)), 0 + dice.uniform(-25, 25), b, fans)
        s.tube([(L * .86, .4, 0), (L * .92, 1.75, 0), (L * .80, 1.95, 0)], .035, TIMBER, WOOD, 6, part=b); lantern(s, (L * .80, 1.48, 0), .24, .56, part=b, seg=12, red=b == 0, tassel=False)
        if b < 2:
            for x in (-L * .92, -L * .52): banner(s, b, x, -W * .8, 3.5, fans)
    for b in range(4, 14):   # paper lanterns that are left to drift
        s.box((0, .03, 0), (.42, .05, .42), TIMBER, WOOD, part=b); s.box((0, .42, 0), (.29, .34, .29), '#ffd98a' if b % 3 else '#ff9d6a', LANTERN, taper=.86, part=b, more=(.68, .42)); 
        for x in (-1, 1):
            for z in (-1, 1): s.box((x * .275, .42, z * .275), (.022, .37, .022), DARK, WOOD, part=b)
    s.write('Floats', 1000)

def rice():
    """A rice ball, three-cornered, with a strip of seaweed."""
    s = Still(); R = .30
    def f(P):
        a = np.stack([np.sin(np.radians([0, 120, 240])), np.cos(np.radians([0, 120, 240]))], 1); d = -(P[:, [0, 1]] @ a.T); k = .22; m = np.log(np.exp(d / .09).sum(1)) * .09 - R * .80   # flat sides, round corners
        q = np.stack([m + k * .55, np.abs(P[:, 2]) - .20 + k * .55], 1); return np.linalg.norm(np.maximum(q, 0), axis=1) + np.minimum(q.max(1), 0) - k * .55
    b = S(f, (-.6, -.6, -.3), (.6, .75, .3)); grains = S(lambda P: f(P) - .010 * np.sin(P[:, 0] * 60) * np.sin(P[:, 1] * 55 + 1) * np.sin(P[:, 2] * 58), b.lo, b.hi)
    v, t, n = mesh(grains, .022, 1800); s.add(v, n, t, '#fbf8ee', RICE); w = cut(S(lambda P: f(P) - .014, b.lo, b.hi), S(lambda P: -(np.maximum(np.abs(P[:, 0]) - .19, P[:, 1] + .02)), b.lo, b.hi), .01); v, t, n = mesh(w, .022, 700); s.add(v, n, t, '#1d3328', CLOTH)
    s.write('Rice', 10000)

if __name__ == '__main__':
    ring(); still(); floats(); rice()
