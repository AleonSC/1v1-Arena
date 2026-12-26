"""The fireplace and its mantelpiece, along the west wall."""
from base import *
from stored import stored
from living import bow

TOP, DEEP = 12.0, 3.1
FLAMES = []  # where a candle burns, or the fire: (where, how high)


def candle(m, c, h, r, col='#f3e8d2', stick=None, seed=0):
    x, y, z = c; g = np.random.default_rng(seed)
    if stick == 'gold': m.toy('lathe', [(0.62, 0), (0.66, 0.08), (0.42, 0.18), (0.16, 0.36), (0.22, 0.55), (0.12, 0.8), (0.14, 1.2), (0.36, 1.34), (0.34, 1.42), (0.2, 1.42)], 'Toy', BRASS, c=c, seg=22, fin=GOLD); z += 1.36
    if stick == 'dish': m.toy('lathe', [(r * 1.7, 0), (r * 2.0, 0.08), (r * 1.9, 0.14), (r * 1.5, 0.08), (0, 0.08)], 'Toy', BRASS, c=c, seg=24, fin=GOLD); z += 0.08
    m.toy('lathe', [(r, 0), (r, h * 0.93), (r * 0.93, h), (r * 0.62, h * 0.985), (0.0, h * 0.955)], 'Toy', col, c=(x, y, z), seg=22, wave=lambda a, t: 1 + 0.03 * math.sin(a * 3 + seed), fin=SATIN)
    for i in range(5): a = g.uniform(0, 6.28); l = g.uniform(0.2, 0.7) * h; m.toy('ball', (x + math.cos(a) * r, y + math.sin(a) * r, z + h - l / 2 - 0.03), (r * 0.2, r * 0.2, l / 2), 'Toy', col, seg=8, fin=SATIN)
    m.toy('tube', [(x, y, z + h * 0.95), (x + 0.02, y, z + h + 0.14)], 0.022, 'Toy', '#1a1410', seg=5, fin=MATT)
    FLAMES.append((tuple(m.world((x, y, z + h + 0.10))), 0.62)); m.lamp((x, y, z + h + 0.55), 13, 0.12, '#ffab52', 1)


def Mantel(m):
    m.part = 'Mantel'; r = np.random.default_rng(61); y0, y1, yc = 12.6, 27.4, 20.0
    # Brickwork round the fire, a stone hearth, and white woodwork.
    m.panel(y0 + 0.8, y1 - 0.8, 0, TOP - 0.6, 0.6, 1.2, 'Brick', '#9a5a44', [(16, 24, 0, 8.6)], 'x')
    m.box((-2.9, yc, 4.5), (0.3, 9, 10), 'Brick', '#4a3029'); m.box((-1.3, 15.9, 4.3), (3.4, 0.3, 8.8), 'Brick', '#5a3a31'); m.box((-1.3, 24.1, 4.3), (3.4, 0.3, 8.8), 'Brick', '#5a3a31'); m.box((-1.3, yc, 8.75), (3.4, 8.4, 0.3), 'Brick', '#3a2824')
    m.box((1.4, yc, 0.18), (6.4, 15.6, 0.5), 'Stone', '#4a4a50', bevel=0.07)
    white = '#efe9dc'; tb = lambda c, s, b=0.08, k=1.0: m.toy('box', c, s, 'Toy', shade(white, k), bevel=b, fin=SATIN)
    for y in (13.6, 26.4):
        tb((1.5, y, 5.6), (1.0, 2.1, 10.4)); tb((1.62, y, 1.2), (1.3, 2.5, 1.5)); tb((2.02, y, 6.0), (0.12, 1.3, 6.6), 0.05, 0.97); tb((1.62, y, 10.4), (1.3, 2.5, 0.7))
        m.toy('lathe', [(0.7, 0), (0.62, 0.1), (0.62, 0.0)], 'Toy', white, c=(2.1, y, 9.4), rot=(0, 90, 0), seg=24, fin=SATIN)
    tb((1.4, yc, 10.3), (1.0, 14.8, 2.0)); tb((1.95, yc, 10.3), (0.14, 9.6, 1.1), 0.05, 0.97)
    for i, (o, h) in enumerate(((0.35, 0.3), (0.65, 0.26))): tb((1.35 + o / 2, yc, 11.2 + i * 0.28), (2.3 + o, 15.6 + o, h), 0.1)
    m.box((DEEP / 2, yc, TOP - 0.2), (DEEP, 17.2, 0.4), 'Grain', '#6b3f24', bevel=0.10, seg=3)
    # The fire: logs on irons, embers.
    for i, (a, b, q) in enumerate((((-1.6, 17.0, 0.9), (-1.4, 23.0, 1.0), 0.55), ((-0.6, 17.6, 0.85), (-0.8, 22.6, 0.8), 0.5), ((-1.6, 18.0, 1.8), (-0.6, 22.2, 1.85), 0.46), ((-0.4, 18.8, 1.75), (-1.8, 21.6, 2.4), 0.36))):
        a, b = Vector(a), Vector(b); m.tube([a, a.lerp(b, 0.5) + Vector((0, 0, 0.12)), b], [q, q * 0.94, q * 0.9], 'Rough', '#3a241a', seg=12, smooth_path=3); m.ball(a.lerp(b, 0.5), (q * 0.7, 1.6, q * 0.62), 'Glow', '#c23c0c', seg=10, alpha=0.25)
    for y in (17.6, 22.4): m.toy('tube', [(-2.4, y, 0.5), (0.5, y, 0.5), (0.7, y, 1.9)], 0.10, 'Toy', '#1c1c1f', seg=8, fin=IRON); m.toy('ball', (0.7, y, 2.0), 0.2, 'Toy', BRASS, seg=12, fin=GOLD)
    for i in range(26): m.ball((r.uniform(-2.2, 0.0), r.uniform(17.4, 22.6), 0.52), r.uniform(0.09, 0.22), 'Glow', '#a83208' if i % 3 else '#ff7a1c', seg=6, alpha=0.25)
    FLAMES.append((tuple(m.world((-1.0, 20.0, 1.0))), 5.2)); FLAMES.append((tuple(m.world((-1.3, 18.6, 1.0))), 3.9)); FLAMES.append((tuple(m.world((-1.2, 21.5, 1.0))), 4.2))
    m.lamp((-0.6, 20.0, 3.0), 900, 1.3, '#ff7a2c', 1)
    for z, h in ((0.42, 0.10), (2.6, 0.10)): m.toy('ring', (3.2, yc, z), 4.4, 0.06, 'Toy', BRASS, rot=(0, 0, -90), arc=180, seg=40, fin=GOLD)
    for a in np.linspace(4, 176, 30): m.toy('cyl', (3.2 + math.sin(math.radians(a)) * 4.4 - 0.0, yc - math.cos(math.radians(a)) * 4.4, 1.5), 0.025, 2.2, 'Toy', BRASS, seg=5, fin=GOLD)
    basket(m, (4.6, 11.0, 0), r)
    # What stands on the shelf: things to fly between.
    j = lambda n, p, deg=0, size=1, **k: m.join(stored(n, **k), at(p, (0, 0, deg), size))
    candle(m, (0.6, 13.9, TOP), 3.0, 0.32, stick='gold', seed=1); candle(m, (2.6, 15.2, TOP), 0.5, 0.42, '#a81e22', 'dish', 2); candle(m, (0.55, 26.6, TOP), 2.7, 0.32, stick='gold', seed=3)
    globe(m, (0.8, 17.6, TOP)); candle(m, (2.72, 20.6, TOP), 0.75, 0.38, '#f3e8d2', 'dish', 4); candle(m, (0.45, 20.8, TOP), 1.9, 0.40, '#f3e8d2', 'dish', 5); candle(m, (0.95, 21.55, TOP), 0.95, 0.40, '#1f5a34', 'dish', 6)
    j('Candelabra', (0.72, 24.0, TOP), 90, 0.86)
    for y, z, hh in ((-1.35 * 0.86, 0, 0), (0, 0, 0), (1.35 * 0.86, 0, 0)): FLAMES.append(((0.72, 24.0 + y, TOP + 4.0 if y else TOP + 4.0), 0.55))
    m.lamp((0.9, 24.0, TOP + 4.6), 26, 0.3, '#ffab52', 1)
    # Christmas cards in a row, a matchbox, a nutcracker who stands guard, and a wooden arch of stars to go through.
    for i, (y, w, d) in enumerate(((15.6, 'art0', 72), (16.35, 'art2', 100), (22.7, 'cover2', 84), (24.95, 'art3', 98))):
        s = ((1.5, 1.2), (1.2, 1.2), (1.1, 1.65), (1.5, 1.2))[i]
        with m.inside(at((0.42, y, TOP), (0, 0, d))): m.toy('box', (0, 0.02, s[1] / 2), (s[0], 0.03, s[1]), 'Toy', '#efe8d8', rot=(-9, 0, 0), fin=MATT); m.label((0, -0.01, s[1] / 2), (s[0] - 0.05, s[1] - 0.05), w, rot=(-9, 0, 0))
    m.toy('box', (2.55, 22.6, TOP + 0.17), (0.72, 1.06, 0.32), 'Toy', '#c8352c', bevel=0.02, rot=(0, 0, 20), fin=SATIN); m.label((2.55, 22.6, TOP + 0.338), (1.02, 0.68), 'match', rot=(-90, 0, 110))
    nutcracker(m, (0.7, 25.75, TOP), 100); arch(m, 18.9 + 0.55)
    garland(m, r)
    for i, (y, c) in enumerate(((15.1, '#a81e22'), (18.0, '#1f5a34'), (22.0, '#a81e22'), (24.9, '#2b4a7a'))): stocking(m, (3.12, y, TOP - 0.5), c, i)
    mirror(m, 20.0)


def basket(m, c, r):
    with m.inside(at(c)):
        m.toy('lathe', [(1.5, 0.1), (1.8, 1.0), (1.95, 2.1), (1.82, 2.1), (1.65, 1.0), (1.35, 0.2), (0, 0.2)], 'Weave', '#a87d4a', seg=28, fin=1.0)
        for i in range(7): a = r.uniform(0, 6.28); q = r.uniform(0.1, 0.9); m.cyl((math.cos(a) * q, math.sin(a) * q, 1.9 + r.uniform(0, 0.6)), 0.42, 3.4, 'Rough', shade('#8a6540', r.uniform(0.7, 1.1)), seg=10, rot=(r.uniform(-18, 18), r.uniform(-18, 18), 0))


def globe(m, c):
    """A snow globe big enough to fly round, with a house in it."""
    with m.inside(at(c, (0, 0, 0), 0.82)): _globe(m, (0.0, 0.0, 0.0))


def _globe(m, c):
    x, y, z = c; g = np.random.default_rng(62)
    m.lathe([(0.86, 0), (0.9, 0.12), (0.78, 0.25), (0.8, 0.55), (0.66, 0.7), (0.62, 0.78)], 'Grain', '#4a2418', c=c, seg=32); m.toy('ring', (x, y, z + 0.76), 0.64, 0.05, 'Toy', BRASS, seg=32, fin=GOLD)
    mid = (x, y, z + 1.62); m.ball(mid, 0.98, 'Glass', '#dcecf4', seg=32)
    m.toy('ball', (x, y, z + 0.95), (0.76, 0.76, 0.24), 'Toy', '#f0f5fa', seg=20, fin=MATT); m.toy('box', (x, y - 0.05, z + 1.42), (0.42, 0.34, 0.42), 'Toy', '#a8433a', fin=SATIN)
    for s in (-1, 1): m.toy('box', (x + s * 0.13, y - 0.05, z + 1.75), (0.36, 0.46, 0.05), 'Toy', '#eef4fa', rot=(0, s * 42, 0), fin=MATT)
    m.box((x + 0.212, y - 0.05, z + 1.44), (0.02, 0.12, 0.14), 'Glow', '#ffc25a', alpha=0)
    for i in range(3): a = 0.9 + i * 1.9; m.toy('cyl', (x + math.cos(a) * 0.5, y + math.sin(a) * 0.5, z + 1.45), 0.17, 0.6, 'Toy', '#2a5f38', r2=0.01, seg=9, fin=MATT)
    for i in range(60): v = Vector(g.normal(0, 1, 3)).normalized() * (g.random() ** 0.4 * 0.86); (m.toy('ball', Vector(mid) + v, 0.018, 'Toy', '#ffffff', seg=5, fin=MATT) if v.z > -0.45 else None)


def nutcracker(m, c, deg):
    with m.inside(at(c, (0, 0, deg), 0.92)):
        red, blue, gold, skin, black = '#a81e22', '#1f3f7a', BRASS, '#e6b48e', '#17171a'; t = lambda k, *a, f=PLASTIC, **q: m.toy(k, *a, fin=f, **q)
        t('cyl', (0, 0, 0.1), 0.62, 0.2, 'Toy', '#1f5a34', seg=20, bevel=0.04)
        for s in (-1, 1):
            t('cyl', (s * 0.17, 0, 0.42), 0.17, 0.46, 'Toy', black, seg=12); t('ball', (s * 0.17, -0.12, 0.26), (0.17, 0.27, 0.11), 'Toy', black, seg=12); t('cyl', (s * 0.17, 0, 0.86), 0.15, 0.46, 'Toy', '#efe9dc', seg=12)
            t('cyl', (s * 0.46, 0, 1.5), 0.11, 0.9, 'Toy', red, seg=10, rot=(0, s * 6, 0)); t('ball', (s * 0.50, 0, 1.02), 0.11, 'Toy', skin, seg=10); t('ball', (s * 0.42, 0, 1.94), (0.2, 0.2, 0.08), 'Toy', gold, seg=12, f=GOLD)
        t('cyl', (0, 0, 1.5), 0.36, 0.94, 'Toy', red, seg=18, bevel=0.05); t('cyl', (0, 0, 1.12), 0.38, 0.13, 'Toy', black, seg=18); t('box', (0, -0.38, 1.12), (0.17, 0.04, 0.17), 'Toy', gold, f=GOLD)
        for i in range(3): [t('ball', (s * 0.13, -0.35, 1.34 + i * 0.2), 0.045, 'Toy', gold, seg=8, f=GOLD) for s in (-1, 1)]
        t('cyl', (0, 0, 2.26), 0.29, 0.6, 'Toy', skin, seg=18, bevel=0.05); t('box', (0, -0.27, 2.1), (0.26, 0.10, 0.17), 'Toy', '#efe9dc'); t('box', (0, -0.29, 1.96), (0.2, 0.1, 0.10), 'Toy', red)
        t('ball', (0, -0.33, 2.3), (0.05, 0.09, 0.07), 'Toy', shade(skin, 0.9), seg=8)
        for s in (-1, 1): t('ball', (s * 0.11, -0.27, 2.4), (0.055, 0.03, 0.065), 'Toy', '#ffffff', seg=8); t('ball', (s * 0.11, -0.30, 2.4), 0.026, 'Toy', black, seg=6); t('box', (s * 0.12, -0.29, 2.5), (0.13, 0.04, 0.035), 'Toy', black); t('tube', [(s * 0.02, -0.33, 2.2), (s * 0.16, -0.33, 2.17), (s * 0.23, -0.29, 2.24)], 0.03, 'Toy', black, seg=5)
        for a in range(9): q = math.radians(200 + a * 17.5 - 160); t('ball', (math.cos(q) * 0.27, 0.12 + math.sin(q) * 0.2, 2.26), (0.08, 0.08, 0.24), 'Toy', '#f4f1ea', seg=8, f=MATT)
        t('cyl', (0, 0, 2.92), 0.33, 0.74, 'Toy', black, seg=18, bevel=0.05); t('cyl', (0, 0, 2.6), 0.36, 0.09, 'Toy', gold, seg=18, f=GOLD); t('ball', (0, -0.33, 2.95), (0.12, 0.04, 0.14), 'Toy', gold, seg=10, f=GOLD); t('cyl', (0, -0.2, 3.4), 0.05, 0.4, 'Toy', red, seg=8)


def arch(m, y):
    """An arch of plywood stars and candles right across the shelf: the drones go under it."""
    c = Vector((1.62, y, TOP)); n = 26; col = '#d8b077'
    out = [(math.cos(a) * 1.58, math.sin(a) * 2.55) for a in np.linspace(0, math.pi, n)]; inn = [(math.cos(a) * 1.30, math.sin(a) * 2.27) for a in np.linspace(math.pi, 0, n)]
    m.slab(out + inn, 0.16, 'Grain', col, at((c.x, c.y + 0.08, c.z + 0.10), (90, 0, 0)), bevel=0.02); 
    for s in (-1, 1): m.box((c.x + s * 1.44, y, TOP + 0.06), (0.42, 0.7, 0.13), 'Grain', col, bevel=0.02, seg=1)
    for i, a in enumerate(np.linspace(0.35, math.pi - 0.35, 7)):
        p = Vector((c.x + math.cos(a) * 1.60, y, c.z + 0.12 + math.sin(a) * 2.57)); m.toy('cyl', p + Vector((0, 0, 0.17)), 0.055, 0.30, 'Toy', '#f3e8d2', seg=8, fin=SATIN); m.ball(p + Vector((0, 0, 0.40)), (0.045, 0.045, 0.085), 'Glow', '#ffd07a', seg=8, alpha=0)
    m.lamp((c.x, y, TOP + 2.9), 8, 0.4, '#ffc070')


def garland(m, r):
    """Fir and berries along the edge of the shelf, with lights in it."""
    def way(t): y = 11.9 + 16.2 * t; k = (t * 4) % 1; return Vector((3.25, y, TOP - 0.35 - 0.55 * 4 * k * (1 - k)))
    for i in range(150):
        t = r.random(); p = way(t); a = r.uniform(0, 6.28); w = Vector((math.cos(a) * 0.75 + 0.15, r.choice([-1, 1]) * r.uniform(0.6, 1.2), math.sin(a) * 0.75)).normalized()
        m.card(p, w, w.orthogonal().cross(w) * math.cos(a * 3) + w.orthogonal() * math.sin(a * 3), (r.uniform(0.9, 1.4), 0.62), 'Twig', shade('#ffffff', r.uniform(0.75, 1.1)))
    for i in range(34): p = way((i + 0.5) / 34) + Vector((0.22, 0, r.uniform(-0.2, 0.2))); (m.toy('ball', p, r.uniform(0.09, 0.16), 'Toy', '#b3161c', seg=10, fin=CHINA) if i % 3 else m.bulb(p + Vector((0.1, 0, 0)), FAIRY[i // 3 % 5], 0.06, 1 + i % 3, way=(0.8, 0, -0.4)))
    for t in (0.0, 0.25, 0.5, 0.75, 1.0): bow(m, way(t) + Vector((0.3, 0, 0)), 0.85, '#a81e22', (0, 90, 0))


def stocking(m, c, col, i):
    """It hangs by a loop, with something in it."""
    with m.inside(at(c, (0, 0, 90))):
        prof = [((0, 0, -0.5 - k * 0.42), (0.62 - 0.03 * k, 0.30)) for k in range(6)]
        m.blob([(p, (a, b, 0.42)) for p, (a, b) in prof] + [((0.30, 0, -2.95), (0.62, 0.32, 0.42)), ((0.78, 0, -3.05), (0.5, 0.30, 0.36))], 'Weave', col, voxel=0.07, smooth=4, faces=900)
        m.box((0, 0, -0.36), (1.42, 0.74, 0.62), 'Weave', '#f2ede2', bevel=0.22, seg=3, smooth=70); m.toy('ball', (0.98, 0, -3.1), (0.34, 0.30, 0.30), 'Weave', '#f2ede2', seg=12, fin=1.0)
        m.toy('ring', (-0.5, 0, 0.12), 0.2, 0.035, 'Toy', '#f2ede2', rot=(90, 0, 0), seg=14, fin=MATT)
        if i % 2 == 0:
            from living import candy; candy(m, (0.2, 0, -0.5), 1.5, 0.26, 0, 0.07)
        else: m.toy('ball', (0.05, 0, 0.12), 0.40, 'Toy', '#e07a2a', seg=16, fin=RUBBER)


def mirror(m, yc):
    """Over the mantel: an oval mirror in a gilt frame."""
    n = 48
    with m.inside(at((0.12, yc, 18.6), (90, 0, 90))):
        m.toy('cyl', (0, 0, 0.0), 1.0, 0.06, 'Toy', '#cfd8dc', seg=n, fin=finish(0.99, True)) if False else m.add(_disc(4.2, 3.4, n), 'Toy', '#c9d4d8', None, smooth=1, alpha=finish(0.99, True))
        def ring(k, t, col, f): m.toy('tube', [(math.cos(a) * (4.2 + k), math.sin(a) * (3.4 + k), 0.12) for a in np.linspace(0, 2 * math.pi, n + 1)], t, 'Toy', col, seg=8, caps=False, fin=f)
        ring(0.1, 0.2, BRASS, GOLD); ring(0.42, 0.12, shade(BRASS, 0.8), GOLD)
        for i in range(24): a = 2 * math.pi * i / 24; m.toy('ball', (math.cos(a) * 4.5, math.sin(a) * 3.7, 0.18), (0.2, 0.2, 0.12), 'Toy', BRASS, seg=8, fin=GOLD)


def _disc(a, b, n):
    bm = bmesh.new(); bm.faces.new([bm.verts.new((math.cos(t) * a, math.sin(t) * b, 0.05)) for t in (2 * math.pi * i / n for i in range(n))]); return bm
