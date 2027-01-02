"""The other places Redline is raced in: a city at midnight, a beach at noon, a frozen lake and a mountain pass in spring. Each is a strip like
the desert's in world.py, as long as that and with its lamps, fences and finish in the same spots, so the game treats them all alike.
light.py puts light on them. Looks.txt in Assets/Resources/Redline has their colours, for the shaders.

Nothing here needs a Model-Storage: cars and palms come out of the desert's own file (salvage.py), the rest is made below.
"""
from base import *
import world
from world import World, LIGHTS, FOLK, stretch, neon, billboard, board, tyres, pole, shade
from salvage import get as again

q = np.random.default_rng(1)
PINK, CYAN, GOLD, LIME, VIOLET, RED, WHITE = '#ff3a96', '#2ee6f0', '#ffc23a', '#8cf04a', '#a05aff', '#ff4030', '#fff0d0'


def pick(*a): return a[q.integers(len(a))]


def light(kind, x, z, h, to, power, colour, size=0.3, cone=0): LIGHTS.append((kind, x, z, h, to, power, colour, size, cone))


# ---------------------------------------------------------------- what every strip has

def crowd(z0, z1, n, near=10.2, far=12.0, clear=()):
    """People behind both fences, most of them right at it."""
    for side in (-1, 1):
        for _ in range(n):
            z = q.uniform(z0, z1); x = q.uniform(near, far) if q.random() < 0.35 else near + abs(q.normal(0, 0.25))
            if any(abs(z - l) < 0.55 and abs(x - LAMP_X) < 0.6 for l in LAMPS): x += 0.9
            if any(abs(z - c) < w for c, w in clear): continue
            if any(abs(f[1] - z) < 0.45 and abs(abs(f[0]) - x) < 0.45 and f[0] * side > 0 for f in FOLK): continue
            FOLK.append((side * x, z, 0.0, -side * 90 + q.uniform(-35, 25) * side))


def jersey(a, b, top=None):
    """One concrete barrier, 6.8 metres long, with chevrons in two colours. top: what lies on it."""
    m = Model('jersey'); L = 6.74
    shape = [(-0.31, 0), (-0.31, 0.10), (-0.17, 0.34), (-0.10, 0.92), (0.10, 0.92), (0.17, 0.34), (0.31, 0.10), (0.31, 0)]
    bm = bmesh.new(); ends = [[bm.verts.new((s * L / 2, y, z)) for y, z in shape] for s in (-1, 1)]
    for i in range(7): bm.faces.new((ends[0][i], ends[0][i + 1], ends[1][i + 1], ends[1][i]))
    bm.faces.new(ends[0]); bm.faces.new(list(reversed(ends[1]))); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    m.add(bm, 'Lit', '#a9a49c', None, 20, alpha=MATT)
    for i in range(6):
        x = -2.8 + i * 1.12; c = a if i % 2 else b
        for s in (-1, 1):
            y0, y1 = s * 0.152, s * 0.112; p = [(x, y0, 0.46), (x + 0.42, y0, 0.46), (x + 0.68, y1, 0.80), (x + 0.26, y1, 0.80)]
            m.quad(p if s < 0 else p[::-1], 'Lit', c, alpha=SATIN)
    if top:
        for i in range(6): m.ball((-2.8 + i * 1.12, 0, 0.93), (0.66, 0.17 + 0.03 * (i % 2), 0.10 + 0.03 * (i % 3)), 'Lit', top, seg=10, alpha=MATT)
    return m


def fences(w, a, b, top=None):
    left, right = jersey(a, '#26272a', top), jersey(b, '#26272a', top); z = -34.0
    while z < 446:
        w.bring(left, -FENCE, z + 3.4, 90); w.bring(right, FENCE, z + 3.4, -90); z += 6.83


def lamps(w, model, colour=None, power=1500):
    for z in LAMPS:
        for s in (-1, 1):
            w.bring(model, s * LAMP_X, z, 0 if s < 0 else 180)
            if colour: light('SPOT', s * (LAMP_X - 2.2), z, LAMP_H, (-s * 0.12, -1, 0), power, colour, 0.30, 150)


def cone():
    m = Model('cone'); m.box((0, 0, 0.025), (0.38, 0.38, 0.05), 'Lit', '#26272a', alpha=MATT)
    m.lathe([(0.145, 0.05), (0.115, 0.22)], 'Lit', '#f0641e', seg=12, caps=False, alpha=SATIN); m.lathe([(0.115, 0.22), (0.08, 0.42)], 'Lit', '#f4f0e6', seg=12, caps=False, alpha=SATIN); m.lathe([(0.08, 0.42), (0.03, 0.68), (0, 0.69)], 'Lit', '#f0641e', seg=12, alpha=SATIN)
    return m


def ends(w, a, b):
    """Tyres and cones round the start, and what stands at both ends of the strip."""
    for s in (-1, 1):
        for i, n in enumerate((3, 4, 3, 2)): w.bring(tyres(n), s * (8.55 + 0.05 * (i % 2)), -5.0 - i * 0.72)
        for i, n in enumerate((4, 5, 4, 5, 3)): w.bring(tyres(n), s * 8.6, LENGTH + 2 + i * 0.72)
        for left in (300, 200, 100): w.bring(board(left), s * 8.75, LENGTH - left, 180)
        light('AREA', s * 9.9, LENGTH, 4.2, (-s, -0.2, 0), 160, a if s < 0 else b, 3.0)
    c = cone()
    for z in range(-30, 0, 6): w.bring(c, 0, z, 15 * z)
    light('AREA', 0, LENGTH - 1.0, 7.0, (0, -1, -0.35), 700, (1.0, 0.90, 0.78), 9.0)


def finish(w, colour, high=7.05):
    """The word, and a row of squares under it. What it hangs from is up to the place."""
    m = Model('f'); m.text('FINISH', (0, -0.62, 0), 1.55, 'Lamp', colour, deep=0.02, alpha=0.55)
    for i in range(44):
        for j in range(2): m.box((-9.15 + i * 0.4255, -0.56, -1.05 + j * 0.34), (0.4255, 0.03, 0.34), 'Lit', '#eae6dc' if (i + j) % 2 else '#101216', alpha=SATIN)
    w.bring(m, 0, LENGTH, 180, high)


def truss(colour, glow_a, glow_b):
    """An arch of steel tubes over the whole road."""
    m = Model('truss')
    for s in (-1, 1):
        for x, y in ((9.7, -0.4), (10.3, -0.4), (9.7, 0.4), (10.3, 0.4)): m.tube([(s * x, y, 0), (s * x, y, 8.6)], 0.06, 'Lit', colour, seg=6, alpha=STEEL)
        for i in range(8):
            h = 0.4 + i * 1.02; m.tube([(s * 9.7, -0.4, h), (s * 10.3, -0.4, h + 0.9)], 0.035, 'Lit', colour, seg=4, alpha=STEEL)
        m.box((s * 10, 0, 0.2), (1.3, 1.5, 0.4), 'Lit', '#4c4f55', bevel=0.04, alpha=MATT)
        m.box((s * 9.55, -0.45, 4.2), (0.12, 0.08, 7.4), 'Lamp', glow_a if s > 0 else glow_b, alpha=0.5)
    m.box((0, 0, 7.1), (20.6, 0.7, 2.7), 'Lit', '#1c1f2b', bevel=0.05, alpha=SATIN)
    m.box((0, -0.38, 8.36), (20.2, 0.05, 0.10), 'Lamp', glow_a, alpha=0.5); m.box((0, -0.38, 5.84), (20.2, 0.05, 0.10), 'Lamp', glow_b, alpha=0.5)
    return m


def park(w, which, x, z, face, paint=None, lit=True):
    w.bring(again(which, paint), x, z, face)
    if not lit or which == 'bus': return
    a = math.radians(face); d = (math.sin(a), math.cos(a)); long_ = 2.6 if which == 'van' else 2.3
    for s in (-1, 1): light('SPOT', x + d[0] * long_ + d[1] * 0.62 * s, z + d[1] * long_ - d[0] * 0.62 * s, 0.66, (d[0], -0.10, d[1]), 260, (1.0, 0.87, 0.66), 0.10, 62)


CARS = ('coupe', 'saloon', 'little', 'estate', 'van')
PAINTS = ('#c23a2a', '#2f62b8', '#e8e2d2', '#2c8a72', '#e0a02a', '#6a3a9a', '#d86a92', '#3a3f4a')


def parked(w, spots, lit=True):
    for i, (x, z) in enumerate(spots): park(w, CARS[(i * 3 + int(abs(z))) % 5], x, z, (90 if x < 0 else -90) + q.uniform(-14, 14), PAINTS[(i * 5 + int(abs(z))) % 8], lit)


def puff(bm, at_, size, k, squash=0.8):
    """A ball with lumps, for leaves, blossom and snow."""
    v = bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1.0)['verts']; r = np.random.default_rng(k); d = r.normal(size=(7, 3)); d /= np.linalg.norm(d, axis=1)[:, None]
    for x in v:
        p = np.array(x.co); g = 1 + 0.22 * max(0, float((d @ p).max()) - 0.55); x.co = Vector((p[0] * g * size + at_[0], p[1] * g * size + at_[1], p[2] * g * size * squash + at_[2]))


def far_ridge(w, colours, base, more, snow=None, peaks=150, out=3300, sharp=False, seed=21, gap=True):
    """Mountains all along the horizon, lower where the road goes. snow: the colour of the top third."""
    r = np.random.default_rng(seed); w.part = 'Far'; ang = np.linspace(0, 2 * math.pi, peaks + 1); top = r.uniform(0, 1, peaks)
    if not sharp: top = np.convolve(np.concatenate([top] * 3), np.array([1, 2, 3, 2, 1]) / 9, 'same')[peaks:2 * peaks]
    else: top = np.where(np.arange(peaks) % 2 == 0, 0.45 + 0.55 * top, 0.35 * top)
    top = np.append(top, top[0]); dirs = [(math.sin(a), -math.cos(a)) for a in ang]
    high = [base + more * t * (1 if not gap else 0.45 + 0.55 * (1 - ramp(0.80, 0.995, math.cos(a)))) for a, t in zip(ang, top)]
    bands = [(0, 1, colours)] if not snow else [(0, 0.62, colours), (0.62, 1, snow)]
    for a, b, c in bands:
        bm = bmesh.new(); low = [bm.verts.new((x * out, y * out, -8 + (h + 8) * a if a == 0 else h * (a + 0.10 * (i % 3 - 1)))) for i, ((x, y), h) in enumerate(zip(dirs, high))]
        up = [bm.verts.new((x * out, y * out, h * b if b == 1 else h * (b + 0.10 * (i % 3 - 1)))) for i, ((x, y), h) in enumerate(zip(dirs, high))]
        for i in range(peaks): bm.faces.new((low[i], up[i], up[i + 1], low[i + 1]))
        w.add(bm, 'Lit', c, None, 60, alpha=MATT)


def mount(colour, snow, n=40, seed=3, cap=0.62, sharp=False, glow=None):
    """A lonely cone with snow on it, as tall as 1 and about as wide as 2."""
    r = np.random.default_rng(seed); m = Model('mount'); j = r.uniform(0.93, 1.07, n) if not sharp else np.where(np.arange(n) % 2 == 0, r.uniform(1.0, 1.35, n), r.uniform(0.62, 0.85, n))
    prof = [(1.9, -0.05), (1.25, 0.16), (0.74, 0.42), (0.47, cap), (0.30, 0.80), (0.17, 0.97), (0.14, 1.0)] if not sharp else [(1.7, -0.05), (1.22, 0.20), (0.84, 0.42), (0.55, cap), (0.30, 0.78), (0.12, 0.93), (0.02, 1.0)]
    for lo, hi, c in ((0, 3, colour), (3, 6, snow)):
        bm = bmesh.new(); rows = []
        for k in range(lo, hi + 1):
            rad, h = prof[k]; rows.append([bm.verts.new((math.cos(t) * rad * j[i], math.sin(t) * rad * j[i], h + ((0.17 * (i % 2) - 0.08 if sharp else 0.075 * ((i % 4) in (0, 1)) - 0.03) if k == 3 else 0))) for i, t in enumerate(np.arange(n) / n * 2 * math.pi)])
        for a, b in zip(rows, rows[1:]):
            for i in range(n): bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
        if hi == 6: bm.faces.new(rows[-1])
        m.add(bm, 'Lamp' if hi == 6 and glow else 'Lit', c, None, 12 if sharp else 50, alpha=glow if hi == 6 and glow else MATT)
    return m


def string_of_lights(w, a, b, colours, n=9, sag=1.0, size=0.10):
    """Bulbs on a wire between two spots (x, z, h)."""
    pts = [(-(a[0] + (b[0] - a[0]) * t), -(a[1] + (b[1] - a[1]) * t), a[2] + (b[2] - a[2]) * t - sag * 4 * t * (1 - t)) for t in np.linspace(0, 1, n * 2 + 1)]
    w.part = stretch((a[1] + b[1]) / 2); w.tube([Vector(p) for p in pts], 0.014, 'Lit', '#17181b', seg=3, caps=False, alpha=MATT)
    for i, p in enumerate(pts[1::2]): w.ball((p[0], p[1], p[2] - size), size, 'Lamp', colours[i % len(colours)], seg=8, alpha=0.4)


def ground(m, xs, zs, rise):
    bm = bmesh.new(); grid = [[bm.verts.new((-x, -z, rise(x, z))) for x in xs] for z in zs]
    for a, b in zip(grid, grid[1:]):
        for i in range(len(xs) - 1): bm.faces.new((a[i], b[i], b[i + 1], a[i + 1]))
    g = Model('Ground'); g.part = 'Ground'; g.add(bm, 'Dirt', '#ffffff', None, 80, alpha=0.0); m.join(g, Matrix.Identity(4))


ZS = [-400, -200, -120, -80] + list(range(-60, 760, 20)) + [800, 900, 1050, 1300, 1700, 2300, 3200]
XS = [-2600, -1600, -1000, -650, -450, -320, -230, -170, -130, -100, -80, -64, -52, -42, -34, -20, -8, 0, 8, 20, 34, 42, 52, 64, 80, 100, 130, 170, 230, 320, 450, 650, 1000, 1600, 2600]


# ---------------------------------------------------------------- the city, midnight

def tower(wide, deep, floors, wall, seed, shop, flat=False):
    """A house on the street, front along -y. flat: far away, nothing but a box with rows of light."""
    r = np.random.default_rng(seed); m = Model('tower'); h = 4.4 + floors * 3.3
    m.box((0, deep / 2, h / 2), (wide, deep, h), 'Lit', wall, alpha=MATT)
    m.box((0, deep / 2, h + 0.25), (wide + 0.5, deep + 0.5, 0.5), 'Lit', shade(wall, 1.35), alpha=MATT); m.box((0, -0.12, 4.3), (wide + 0.1, 0.35, 0.4), 'Lit', shade(wall, 1.35), alpha=MATT)
    lit = [(GOLD, 0.20), ('#ffe0a0', 0.20), ('#ffb060', 0.2), ('#9adcff', 0.18)][int(r.integers(4))]
    n = max(2, int(wide / 2.6))
    for f in range(floors):
        z = 4.4 + 3.3 * f + 1.75
        for i in range(n):
            x = -wide / 2 + wide * (i + 0.5) / n; on = r.random() < 0.42
            m.box((x, -0.03, z), (1.35, 0.10, 1.75), 'Lamp' if on else 'Lit', lit[0] if on else shade('#26304e', r.uniform(0.8, 1.3)), alpha=lit[1] if on else GLASS)
        for s in (-1, 1):   # the sides, for whoever comes along the street
            for i in range(max(1, int(deep / 4))):
                y = deep * (i + 0.5) / max(1, int(deep / 4)); on = r.random() < 0.3
                m.box((s * (wide / 2 + 0.03), y, z), (0.10, 1.4, 1.75), 'Lamp' if on else 'Lit', lit[0] if on else '#26304e', alpha=lit[1] if on else GLASS)
    # The shop.
    c = shop; m.box((0, -0.05, 1.75), (wide - 1.2, 0.12, 2.5), 'Lamp', '#ffe7b8' if r.random() < 0.6 else '#c8f4ff', alpha=0.10)
    for i in range(int(wide / 2.2) + 1): m.box((-(wide - 1.2) / 2 + i * (wide - 1.2) / int(wide / 2.2), -0.14, 1.75), (0.14, 0.1, 2.6), 'Lit', '#1b1e2c', alpha=SATIN)
    k = max(4, int(wide / 1.1))
    for i in range(k): m.quad([(-wide / 2 + 0.4 + (wide - 0.8) * i / k, -1.5, 2.75), (-wide / 2 + 0.4 + (wide - 0.8) * (i + 1) / k, -1.5, 2.75), (-wide / 2 + 0.4 + (wide - 0.8) * (i + 1) / k, -0.1, 3.6), (-wide / 2 + 0.4 + (wide - 0.8) * i / k, -0.1, 3.6)], 'Lit', c if i % 2 else '#efe6d6', alpha=SATIN)
    if r.random() < 0.6:   # on the roof
        x = r.uniform(-0.25, 0.25) * wide
        if r.random() < 0.5:
            for a in range(4): m.tube([(x + math.cos(a * 1.571 + 0.78) * 1.1, deep / 2 + math.sin(a * 1.571 + 0.78) * 1.1, h), (x + math.cos(a * 1.571 + 0.78) * 1.0, deep / 2 + math.sin(a * 1.571 + 0.78) * 1.0, h + 2.2)], 0.08, 'Lit', '#3a3d4a', seg=5, alpha=STEEL)
            m.lathe([(1.35, h + 2.2), (1.35, h + 4.6), (0.1, h + 5.6)], 'Lit', '#6a4a3e', (x, deep / 2, 0), seg=12, alpha=MATT)
        else: m.tube([(x, deep / 2, h), (x, deep / 2, h + 5.5)], 0.07, 'Lit', '#3a3d4a', seg=5, alpha=STEEL); m.ball((x, deep / 2, h + 5.6), 0.2, 'Lamp', RED, seg=8, alpha=0.5)
    return m, h


def upright(words, colour, back='#1a1730', size=1.6):
    """A sign that hangs out over the pavement, read from top to bottom."""
    m = Model('upright'); h = len(words) * size * 0.98 + 0.7
    m.box((0, 0, -h / 2), (2.0, 0.26, h), 'Lit', back, bevel=0.06, alpha=SATIN)
    for s in (-1, 1): m.box((s * 0.90, -0.15, -h / 2), (0.16, 0.05, h - 0.1), 'Lamp', colour, alpha=0.4)
    for z in (-0.13, -h + 0.13): m.box((0, -0.15, z), (1.96, 0.05, 0.16), 'Lamp', colour, alpha=0.4)
    for i, c in enumerate(words): m.text(c, (0, -0.16, -0.35 - size * 0.49 - i * size * 0.98), size, 'Lamp', WHITE if colour != WHITE else GOLD, deep=0.02, alpha=0.42)
    return m


def city():
    w = World('City'); ground(w, XS, ZS, lambda x, z: 0.0)
    lamp = Model('lamp')
    lamp.tube([(0, 0, 0), (0, 0, LAMP_H - 1.2), (-0.35, 0, LAMP_H - 0.15), (-1.9, 0, LAMP_H + 0.05)], [0.11, 0.08, 0.06, 0.05], 'Lit', '#2c3048', seg=8, smooth_path=3, alpha=STEEL)
    lamp.lathe([(0.22, 0), (0.22, 0.55), (0.12, 0.70)], 'Lit', '#3a3f58', seg=10, alpha=MATT); lamp.lathe([(0.05, 0.16), (0.40, 0), (0.34, -0.04)], 'Lit', '#2c3048', (-2.1, 0, LAMP_H), seg=14, alpha=SATIN); lamp.ball((-2.1, 0, LAMP_H - 0.06), (0.30, 0.30, 0.14), 'Lamp', '#fff0c8', seg=12, alpha=1.0)
    lamps(w, lamp, (1.0, 0.86, 0.74), 1500); fences(w, '#e8327a', '#2aa8d8')

    walls = ('#5a3c5c', '#3c4270', '#6a4448', '#44506a', '#503a70', '#3a5a66', '#70504a')
    shops = (PINK, '#2aa8d8', '#e0a02a', '#4ab06a', '#c23a2a', '#8a5ac8')
    names = {-1: ['RAMEN', 'HOTEL', 'ARCADE', 'KARAOKE', '24H', 'PAWN', 'BOWL', 'NOODLE', 'DISCO', 'CINEMA', 'TATTOO', 'DINER'], 1: ['CLUB', 'DONUTS', 'JAZZ', 'SUSHI', 'MOTEL', 'VINYL', 'BAR', 'POOL', 'TACOS', 'LIVE', 'RADIO', 'TYRES']}
    for s in (-1, 1):
        z, i = -62.0, 0
        while z < 452:
            wide = float(q.uniform(11.5, 19)); floors = int(q.integers(2, 9)); m, h = tower(wide, 15, floors, walls[(i * 3 + (s > 0)) % 7], 40 + i + 100 * (s > 0), shops[(i * 2 + (s > 0)) % 6])
            w.bring(m, s * 19.6, z + wide / 2, -s * 90)
            if 0 <= i < 40:
                word = names[s][i % 12]; c = (PINK, CYAN, GOLD, VIOLET, LIME, RED)[(i * 5 + (s > 0) * 2) % 6]; top = max(5.6 + len(word) * 1.57, min(h - 0.4, 6.2 + len(word) * 1.57))
                w.bring(upright(word, c), s * 17.6, z + 1.2, 180, top)
                light('AREA', s * 17.6, z + 0.3, top - 3, (-s * 0.5, -0.5, -0.7), 210, tuple(float(v) for v in rgb(c)), 2.4)
                light('AREA', s * 18.0, z + wide / 2, 2.6, (-s, -0.5, 0), 170, (1.0, 0.82, 0.55), 4.0)
            z += wide + (0.0 if i % 4 != 3 else 4.5); i += 1
    # A railway over the street, with a train on it.
    m = Model('rail')
    m.box((0, 0, 9.6), (150, 5.4, 1.1), 'Lit', '#4a4668', alpha=STEEL); m.box((0, -2.75, 10.4), (150, 0.12, 1.1), 'Lit', '#6a5a8c', alpha=STEEL); m.box((0, 2.75, 10.4), (150, 0.12, 1.1), 'Lit', '#6a5a8c', alpha=STEEL)
    for i in range(-24, 25): m.box((i * 3.05, -2.84, 9.6), (0.22, 0.14, 1.3), 'Lit', '#6a5a8c', alpha=STEEL)
    for x in (-15.4, 15.4, -46, 46):
        for y in (-1.8, 1.8): m.box((x, y, 4.6), (0.8, 0.8, 9.2), 'Lit', '#4a4668', bevel=0.05, alpha=STEEL)
        m.tube([(x, -1.8, 5.5), (x, 1.8, 9)], 0.12, 'Lit', '#4a4668', seg=5, alpha=STEEL)
    for k in range(4):
        x = -34 + k * 19.4; m.box((x, 0, 12.2), (18.8, 2.9, 3.0), 'Lit', '#d8d4e4', bevel=0.25, alpha=GLOSS); m.box((x, -1.47, 11.4), (18.6, 0.06, 0.45), 'Lit', '#e8327a', alpha=GLOSS)
        for i in range(8): m.box((x - 7.8 + i * 2.23, -1.47, 12.7), (1.6, 0.08, 1.05), 'Lamp', '#ffe7a8', alpha=0.2)
    m.text('NEXT STOP: SECOND GEAR', (0, -2.93, 9.62), 0.95, 'Lamp', GOLD, deep=0.02, alpha=0.4)
    w.bring(m, 0, 251, 180)

    w.bring(billboard([('NITRO COLA', 1.35, 5.55), ('NOW WITH MORE LANES', 0.56, 4.15)], '#a01848', ('#ffe9a8', '#fff0f0')), 0, -58, 0, 9)
    parked(w, [(-14.4, 6), (-14.6, 13), (-14.3, 26), (-14.5, 57), (-14.4, 70), (-14.6, 91), (14.4, 9), (14.6, 30), (14.3, 47), (14.6, 66), (14.4, 101), (-14.4, 130), (14.5, 142), (-14.5, 172), (14.4, 187), (-14.4, 214), (14.5, 232), (-14.6, 281), (14.3, 297), (-14.4, 326), (14.6, 344), (-14.4, 379), (14.4, 396), (-14.5, 418)])
    for x, z, f in ((-14.4, 40, 84), (14.4, 83, -95), (-14.5, 152, 98), (14.4, 268, -84), (-14.3, 305, 92)): park(w, 'taxi', x, z, f)
    park(w, 'police', 14.5, 18, -118); park(w, 'bus', -16.4, 110, 4); park(w, 'police', -14.4, 400, 70)
    # Hydrants, bins, and pipes that belong to nobody.
    hydrant = Model('h'); hydrant.lathe([(0.17, 0), (0.17, 0.08), (0.12, 0.10), (0.12, 0.52), (0.15, 0.55), (0.13, 0.66), (0.04, 0.74), (0, 0.75)], 'Lit', '#d8382a', seg=12, alpha=GLOSS); hydrant.tube([(-0.2, 0, 0.42), (0.2, 0, 0.42)], 0.06, 'Lit', '#e8c040', seg=8, alpha=GLOSS)
    for i in range(16): w.bring(hydrant, (-1) ** i * 12.7, -8 + i * 27.5)
    # The rest of the city.
    r = np.random.default_rng(9)
    def block(x, z, wide, deep, h, seed):
        m = Model('b'); k = np.random.default_rng(seed); wall = ('#34305e', '#2c3466', '#44305c', '#283a62')[seed % 4]; m.box((0, 0, h / 2), (wide, deep, h), 'Lit', wall, alpha=MATT)
        if seed % 3 == 0: m.box((0, 0, h * 1.08), (wide * 0.6, deep * 0.6, h * 0.17), 'Lit', wall, alpha=MATT); m.tube([(0, 0, h * 1.15), (0, 0, h * 1.42)], wide * 0.02, 'Lit', wall, seg=4, alpha=MATT); m.ball((0, 0, h * 1.43), wide * 0.035, 'Lamp', RED, seg=6, alpha=0.5)
        rows, cols = max(4, int(h / 11)), max(2, int(wide / 9))
        for a in range(rows):
            for b in range(cols):
                if k.random() < 0.45: m.box((-wide / 2 + wide * (b + 0.5) / cols, -deep / 2 - 0.2, h * (a + 0.6) / rows), (wide / cols * 0.62, 0.3, h / rows * 0.42), 'Lamp', (GOLD, '#ffe0a0', CYAN, PINK)[int(k.integers(4)) if k.random() < 0.3 else 0], alpha=0.15)
        w.join(m, stand(x, z, 180), part='Far')
    for i in range(64):
        s = 1 if i % 2 else -1; z = r.uniform(120, 1900) if i > 12 else r.uniform(520, 1500); x = s * (r.uniform(58, 120) + (z / 9 if z < 500 else r.uniform(10, 90) + (z - 400) * r.uniform(0.02, 0.42))); block(x, z, r.uniform(24, 52), r.uniform(24, 46), r.uniform(46, 120) + (z > 480) * r.uniform(30, 190), i)
    far_ridge(w, '#2a2456', 24, 110, seed=5)
    crowd(-3, 48, 56); crowd(48, 104, 40); crowd(104, 200, 28); crowd(200, 360, 40); crowd(366, 424, 40)
    ends(w, (1.0, 0.25, 0.65), (0.2, 0.8, 1.0)); w.bring(truss('#8a86b0', PINK, CYAN), 0, LENGTH, 180); finish(w, '#fff0c8')
    for i, z in enumerate((3, 45, 87, 129, 171, 297, 339)): string_of_lights(w, (-11, z, 7.2), (11, z + 9, 7.2), (PINK, CYAN, GOLD), 15, 1.0, 0.13)
    return w


# ---------------------------------------------------------------- the beach, high noon

def hotel(wide, floors, wall, trim, name=None):
    """Pastel, round at the corners, with a fin up the middle."""
    m = Model('hotel'); h = 3.8 + floors * 3.1
    m.box((0, 6, h / 2), (wide, 12, h), 'Lit', wall, bevel=0.9, seg=4, alpha=SATIN)
    for f in range(floors + 1):
        z = 3.6 + 3.1 * f; m.box((0, 5.9, z), (wide + 0.5, 12.6, 0.24), 'Lit', trim, bevel=0.1, alpha=SATIN)
    n = max(2, int(wide / 3.2))
    for f in range(floors):
        for i in range(n):
            x = -wide / 2 + 1.2 + (wide - 2.4) * (i + 0.5) / n; z = 3.8 + 3.1 * f + 1.5
            if abs(x) < 1.0: continue
            m.box((x, -0.03, z), (1.7, 0.12, 1.5), 'Lit', '#3f86a8', alpha=GLASS); m.box((x, -0.35, z - 0.95), (2.1, 0.6, 0.12), 'Lit', trim, alpha=SATIN)
        for s in (-1, 1): m.box((s * (wide / 2 + 0.02), 5, 3.8 + 3.1 * f + 1.5), (0.1, 5.5, 1.4), 'Lit', '#3f86a8', alpha=GLASS)
    m.box((0, -0.35, h * 0.55), (1.1, 0.9, h * 1.05), 'Lit', trim, bevel=0.12, alpha=SATIN)
    k = max(6, int(wide / 0.95))
    for i in range(k):
        a, b = -wide / 2 + 0.6 + (wide - 1.2) * i / k, -wide / 2 + 0.6 + (wide - 1.2) * (i + 1) / k
        m.quad([(a, -2.2, 2.55), (b, -2.2, 2.55), (b, -0.05, 3.5), (a, -0.05, 3.5)], 'Lit', trim if i % 2 else '#fbf6ea', alpha=SATIN); m.quad([(a, -2.2, 2.2), (b, -2.2, 2.2), (b, -2.2, 2.55), (a, -2.2, 2.55)], 'Lit', trim if i % 2 else '#fbf6ea', alpha=SATIN)
    m.box((0, -0.04, 1.4), (wide - 2.5, 0.1, 2.4), 'Lit', '#2f6f8c', alpha=GLASS)
    if name:
        m.box((0, 5, h + 1.6), (len(name) * 1.25 + 1, 0.2, 0.15), 'Lit', '#5b5f66', alpha=STEEL); m.text(name, (0, 4.9, h + 1.75), 2.0, 'Lit', '#e8434a', deep=0.12, alpha=GLOSS)
        for x in (-len(name) * 0.5, len(name) * 0.5): m.tube([(x, 5.1, h - 0.2), (x, 5.1, h + 1.6)], 0.08, 'Lit', '#5b5f66', seg=5, alpha=STEEL)
    return m


def parasol(a, b, seed):
    m = Model('parasol'); m.tube([(0, 0, 0), (0.12, 0, 2.25)], 0.035, 'Lit', '#f4f0e6', seg=6, alpha=SATIN); n = 10
    for i in range(n):
        t, u = i / n * 2 * math.pi, (i + 1) / n * 2 * math.pi; m.quad([(0.12, 0, 2.45), (0.12, 0, 2.45001), (0.12 + math.cos(u) * 1.45, math.sin(u) * 1.45, 1.92), (0.12 + math.cos(t) * 1.45, math.sin(t) * 1.45, 1.92)][::-1], 'Lit', a if i % 2 else b, alpha=SATIN)
    r = np.random.default_rng(seed)
    for s in (-1, 1): m.box((s * 0.95, -0.2, 0.05), (0.8, 1.9, 0.06), 'Lit', pick('#e8434a', '#2f9ad0', '#f2b93b', '#58b868', '#e878a8'), alpha=CLOTH)
    if seed % 3 == 0: m.ball((1.8, -1.0, 0.24), 0.24, 'Lit', '#f4f0e6', seg=12, alpha=GLOSS)
    if seed % 4 == 1:
        m.box((-0.95, -0.2, 0.32), (0.62, 1.8, 0.06), 'Lit', '#fbf6ea', alpha=SATIN)
        for x, y in ((-1.2, -1), (-0.7, -1), (-1.2, 0.6), (-0.7, 0.6)): m.box((x, y, 0.15), (0.06, 0.06, 0.3), 'Lit', '#b8895a', alpha=MATT)
    return m


def surfboard(c, stripe):
    m = Model('board'); out = [(0.27 * math.sin(math.pi * t) ** 0.62 * (1 if s > 0 else -1), t * 2.3) for s, ts in ((1, np.linspace(0, 1, 12)), (-1, np.linspace(1, 0, 12)[1:-1])) for t in ts]
    m.slab(out, 0.05, 'Lit', c, turn(90, 0, 0) @ move(0, -0.25, 0), alpha=GLOSS); m.box((0, -0.06, 0.95), (0.07, 0.03, 2.1), 'Lit', stripe, alpha=GLOSS); return m


def guard():
    """A lifeguard's hut on legs."""
    m = Model('guard')
    for x in (-1.2, 1.2):
        for y in (-1.1, 1.1): m.tube([(x * 1.15, y * 1.15, 0), (x, y, 2.0)], 0.09, 'Lit', '#c89a62', seg=6, alpha=MATT)
    m.box((0, -0.3, 2.05), (3.3, 3.6, 0.14), 'Lit', '#c89a62', alpha=MATT); m.box((0, 0.3, 3.1), (2.4, 2.0, 2.0), 'Lit', '#f2c93b', bevel=0.04, alpha=SATIN); m.box((0, -0.72, 3.3), (1.5, 0.08, 0.9), 'Lit', '#3f86a8', alpha=GLASS)
    m.box((0, 0.2, 4.2), (3.1, 2.9, 0.16), 'Lit', '#e8434a', rot=(6, 0, 0), alpha=SATIN)
    for x in (-1.55, 1.55): m.tube([(x, -2.0, 2.1), (x, -2.0, 2.95), (x, 1.4, 2.95)], 0.05, 'Lit', '#fbf6ea', seg=5, alpha=SATIN)
    m.tube([(-1.5, -2.0, 2.0), (-1.5, -4.0, 0)], 0.07, 'Lit', '#c89a62', seg=5, alpha=MATT); m.tube([(-0.7, -2.0, 2.0), (-0.7, -4.0, 0)], 0.07, 'Lit', '#c89a62', seg=5, alpha=MATT)
    for i in range(5): m.box((-1.1, -2.2 - i * 0.38, 1.75 - i * 0.38), (0.8, 0.2, 0.05), 'Lit', '#c89a62', alpha=MATT)
    m.tube([(1.2, 0.8, 4.2), (1.2, 0.8, 6.4)], 0.04, 'Lit', '#fbf6ea', seg=5, alpha=SATIN); m.quad([(1.2, 0.8, 5.6), (2.3, 0.7, 5.7), (2.3, 0.7, 6.4), (1.2, 0.8, 6.35)], 'Lit', '#e8434a', alpha=CLOTH)
    return m


def wheel():
    """A pier with a big wheel at its end."""
    m = Model('pier')
    m.box((0, 0, 2.2), (92, 7, 0.4), 'Lit', '#c89a62', alpha=MATT)
    for i in range(16):
        for y in (-3, 3): m.tube([(-44 + i * 5.9, y, -1), (-44 + i * 5.9, y, 2.1)], 0.18, 'Lit', '#8a6440', seg=6, alpha=MATT)
    for y in (-3.4, 3.4): m.box((0, y, 3.1), (92, 0.08, 0.1), 'Lit', '#fbf6ea', alpha=SATIN)
    for i in range(32): m.box((-45.5 + i * 2.93, -3.4, 2.75), (0.08, 0.08, 0.75), 'Lit', '#fbf6ea', alpha=SATIN)
    c, R = (-20, 0, 18.5), 14.0
    for y in (-1.1, 1.1):
        m.ring((c[0], y, c[2]), R, 0.20, 'Lit', '#fbf6ea', seg=40, sides=6, rot=(90, 0, 0), alpha=SATIN); m.ring((c[0], y, c[2]), R * 0.72, 0.10, 'Lit', '#e8434a', seg=32, sides=5, rot=(90, 0, 0), alpha=SATIN)
        for s in (-1, 1): m.tube([(c[0], y * 1.8, c[2]), (c[0] + s * 6.5, y * 2.2, 2.3)], 0.32, 'Lit', '#e8434a', seg=7, alpha=SATIN)
    cols = ('#e8434a', '#f2b93b', '#2f9ad0', '#58b868', '#e878a8', '#8a6ad0')
    for i in range(16):
        a = i / 16 * 2 * math.pi; e = (c[0] + math.cos(a) * R, c[2] + math.sin(a) * R)
        for y in (-1.1, 1.1): m.tube([(c[0], y, c[2]), (e[0], y, e[1])], 0.06, 'Lit', '#d8d2c2', seg=4, alpha=STEEL)
        m.lathe([(0.35, -2.1), (0.95, -1.9), (1.0, -1.1), (0.95, -1.1)], 'Lit', cols[i % 6], (e[0], 0, e[1]), seg=10, alpha=GLOSS); m.lathe([(1.15, -0.35), (0.1, 0.25)], 'Lit', '#fbf6ea', (e[0], 0, e[1]), seg=10, alpha=SATIN); m.tube([(e[0], 0, e[1] - 1.6), (e[0], 0, e[1])], 0.05, 'Lit', '#d8d2c2', seg=4, alpha=STEEL)
    m.lathe([(1.0, -1.6), (1.0, 1.6)], 'Lit', '#f2b93b', c, seg=14, rot=(90, 0, 0), alpha=GLOSS)
    for x, a, b in ((8, '#2f9ad0', '#fbf6ea'), (18, '#e8434a', '#fbf6ea'), (28, '#f2b93b', '#fbf6ea')):
        m.box((x, 0, 3.8), (5, 4.4, 2.8), 'Lit', b, alpha=SATIN)
        for i in range(12):
            t, u = i / 12 * 2 * math.pi, (i + 1) / 12 * 2 * math.pi; m.quad([(x, 0, 8.0), (x, 0, 8.00001), (x + math.cos(u) * 3.6, math.sin(u) * 3.2, 5.1), (x + math.cos(t) * 3.6, math.sin(t) * 3.2, 5.1)][::-1], 'Lit', a if i % 2 else b, alpha=SATIN)
    return m


def boat(c, s):
    m = Model('boat'); m.lathe([(0.1, -0.2), (0.9, 0.3), (1.0, 0.75)], 'Lit', s, seg=14, size=(2.9, 1, 1), alpha=GLOSS); m.tube([(0.3, 0, 0.6), (0.3, 0, 8.2)], 0.07, 'Lit', '#d8d2c2', seg=5, alpha=STEEL)
    for a in ([(0.15, 0, 1.3), (-2.7, 0.2, 1.4), (0.2, 0, 7.8)], [(0.5, 0, 1.2), (2.7, 0.2, 1.0), (0.42, 0, 7.0)]): m.quad([a[0], a[1], a[2], tuple(np.add(a[2], 1e-4))], 'Lit', c, alpha=CLOTH)
    return m


def beach():
    w = World('Beach'); hill = lambda x: 26 * ramp(120, 420, x) + 40 * ramp(400, 1100, x)
    ground(w, XS, ZS, lambda x, z: hill(x) * (0.7 + 0.3 * math.sin(z * 0.006)) if x > 100 else 0.0)
    lamp = Model('lamp')   # by day they're only there for their flags
    lamp.tube([(0, 0, 0), (0, 0, 7.4)], [0.10, 0.06], 'Lit', '#f4f0e6', seg=8, alpha=SATIN); lamp.lathe([(0.2, 0), (0.2, 0.4), (0.1, 0.5)], 'Lit', '#2f9ad0', seg=10, alpha=SATIN); lamp.ball((0, 0, 7.65), 0.34, 'Lit', '#fffdf4', seg=14, alpha=GLOSS)
    lamp.box((-0.75, 0, 6.9), (1.4, 0.05, 0.06), 'Lit', '#f4f0e6', alpha=SATIN)
    flags = []
    for c, d in (('#e8434a', '#fbf6ea'), ('#2f9ad0', '#f2c93b'), ('#f2b93b', '#e8434a')):
        m = Model('l'); m.join(lamp, Matrix.Identity(4)); m.quad([(-1.4, 0, 4.4), (-0.12, 0, 4.4), (-0.12, 0, 6.85), (-1.4, 0, 6.85)], 'Lit', c, alpha=CLOTH); m.box((-0.76, -0.02, 5.6), (1.26, 0.03, 0.5), 'Lit', d, alpha=CLOTH); flags.append(m)
    for i, z in enumerate(LAMPS):
        for s in (-1, 1): w.bring(flags[(i + (s > 0)) % 3], s * LAMP_X, z, 0 if s < 0 else 180)
    fences(w, '#e8434a', '#2f9ad0')

    # Planks to walk on, behind the fence.
    walk = Model('walk'); walk.box((0, 0, 0.03), (60, 3.0, 0.06), 'Lit', '#d0a468', alpha=MATT)
    for i in range(30): walk.box((-29 + i * 2, 0, 0.065), (0.06, 3.0, 0.02), 'Lit', '#8a6440', alpha=MATT)
    for z in range(-30, 450, 60): w.bring(walk, -13.6, z, 90)
    pal = ('#e8434a', '#2f9ad0', '#f2b93b', '#58b868', '#e878a8', '#8a6ad0')
    for i in range(86):
        z = -40 + i * 5.7 + q.uniform(-1.6, 1.6); x = -q.uniform(17.5, 27.5)
        if any(abs(z - c) < 7 for c in (22, 118, 212, 330)): continue
        w.bring(parasol(pal[i % 6], '#fbf6ea', i), x, z, q.uniform(0, 360))
    g = guard()
    for z in (22, 118, 330): w.bring(g, -21.5, z, 180)
    for i, z in enumerate((-3, 33, 56, 104, 150, 166, 244, 288, 312, 372, 398)):
        for k in range(4): w.bring(surfboard(pal[(i + k) % 6], pal[(i + k + 2) % 6]), -16.2 - k * 0.72, z + 0.3 * (k % 2), 180 + q.uniform(-10, 10), -0.1)
    w.bring(wheel(), -62, 212, 180)
    for i in range(16): w.bring(boat(pick('#fffdf4', '#fffdf4', '#ffd76a', '#ff8f8f'), pick('#e8434a', '#2f9ad0', '#fbf6ea')), -q.uniform(60, 260), 20 + i * 26, q.uniform(30, 150), 0, q.uniform(0.9, 1.6))

    # Ocean Drive.
    walls = (('#f7b7c4', '#f4fbf6'), ('#a8e0d8', '#f7808c'), ('#fbe3a0', '#f08a5a'), ('#c6c0ee', '#fbf6ea'), ('#ffd2b0', '#4ab8c0'), ('#b8e4b0', '#fbf6ea'))
    signs = ['HOTEL PALMA', None, 'SURF SHOP', None, 'ICE CREAM', None, 'THE GEARBOX', None, 'CAFE REV', None]
    z, i = -58.0, 0
    while z < 446:
        name = signs[i % 10]; wide = float(q.uniform(12, 19)) if not name else max(14.0, len(name) * 1.45); w.bring(hotel(wide, int(q.integers(1, 5)), *walls[i % 6], name), 23.0, z + wide / 2, -90); z += wide + q.uniform(1.5, 5); i += 1
    palm = again('palm')
    for i, z in enumerate(range(-44, 450, 17)): w.bring(palm, 17.8 + 0.8 * math.sin(i * 2.1), z + 2, i * 71, 0, 1.05 + 0.22 * math.sin(i * 1.7))
    for i, z in enumerate(range(-30, 450, 39)): w.bring(palm, -15.9, z + 9, i * 131, 0, 1.0 + 0.2 * math.sin(i * 2.3))
    van = Model('ice'); van.join(again('van', '#f7b7c4'), Matrix.Identity(4)); van.lathe([(0.04, 0), (0.42, 1.0), (0.46, 1.02)], 'Lit', '#d89a50', (0, 0.2, 2.3), seg=12, alpha=MATT)
    van.ball((0, 0.2, 3.5), 0.52, 'Lit', '#fff4e0', seg=14, alpha=SATIN); van.ball((0.1, 0.2, 3.95), 0.38, 'Lit', '#f77f9a', seg=14, alpha=SATIN); van.ball((0.1, 0.2, 4.35), 0.12, 'Lit', '#e8262a', seg=8, alpha=GLOSS)
    for x, z, f in ((14.6, 24, -100), (14.6, 222, -86)): w.bring(van, x, z, f)
    parked(w, [(14.4, 5), (14.4, 38), (14.6, 46), (14.4, 71), (14.5, 79), (14.3, 97), (14.5, 131), (14.4, 156), (14.5, 183), (14.4, 262), (14.6, 290), (14.4, 318), (14.5, 341), (14.4, 384), (14.4, 409)], False)
    park(w, 'bus', 15.8, 60 - 2, -4, lit=False)
    w.bring(billboard([('WIPE OUT', 1.7, 5.55), ('CAR WASH  ·  WE DO SAND', 0.55, 4.10)], '#1b8aa8', ('#ffe08a', '#fbf6ea')), -24, 268, 160)
    # What rises out of the sea, and behind the town.
    r = np.random.default_rng(4)
    for x, z, a, h in ((-900, 1500, 260, 150), (-1500, 900, 330, 190), (-420, 2300, 190, 110), (-1900, 200, 300, 160)):
        bm = bmesh.new()
        for k in range(6): puff(bm, (r.uniform(-1, 1) * a * 0.7, r.uniform(-1, 1) * a * 0.3, 0), a * r.uniform(0.35, 0.62), k + int(a), h / a)
        m = Model('isle'); m.add(bm, 'Lit', '#58a868', None, 60, alpha=MATT); w.join(m, stand(x, z, 0, -6), part='Far')
    for i in range(22):
        z = -100 + i * 78; x = 175 + (i % 3) * 60 + max(0, z - 600) * 0.12; bm = bmesh.new(); puff(bm, (0, 0, 0), r.uniform(60, 105), i, 0.55); m = Model('hill'); m.add(bm, 'Lit', ('#6ab868', '#58a868', '#7cc474')[i % 3], None, 60, alpha=MATT); w.join(m, stand(x, z, 0, 2), part='Far')
    for x, z, a, h in ((560, 1900, 420, 260), (1000, 1400, 460, 300), (250, 2600, 300, 170)):
        bm = bmesh.new()
        for k in range(5): puff(bm, (r.uniform(-1, 1) * a * 0.6, 0, 0), a * r.uniform(0.4, 0.7), k + 50, h / a)
        m = Model('mount'); m.add(bm, 'Lit', '#5a9a88', None, 60, alpha=MATT); w.join(m, stand(x, z, 0, -6), part='Far')
    crowd(-3, 48, 56); crowd(48, 104, 40); crowd(104, 200, 30); crowd(200, 360, 34); crowd(366, 424, 40)
    ends(w, (1, 1, 1), (1, 1, 1))
    arch = Model('arch')   # two giant surfboards and a banner
    for s in (-1, 1):
        big = surfboard('#e8434a' if s < 0 else '#2f9ad0', '#fbf6ea'); arch.join(big, at((s * 10.2, 0, -0.4), (0, 0, 0), (4.6, 3, 4.6)))
    arch.box((0, 0, 7.1), (20.2, 0.5, 2.7), 'Lit', '#12657e', bevel=0.12, alpha=SATIN); arch.box((0, -0.3, 8.36), (20.0, 0.06, 0.16), 'Lit', '#ffd76a', alpha=SATIN)
    w.bring(arch, 0, LENGTH, 180); finish(w, '#ffe9a0')
    pal2 = ('#e8434a', '#f2b93b', '#58b868', '#2f9ad0')
    for z in (3, 87, 171, 339):   # bunting
        w.part = stretch(z); pts = [(-(-10.4 + 20.8 * t), -(z + 9 * 1), 7.1 - 1.2 * 4 * t * (1 - t)) for t in np.linspace(0, 1, 25)]
        w.tube([Vector(p) for p in pts], 0.015, 'Lit', '#fbf6ea', seg=3, caps=False, alpha=MATT)
        for i, (a, b) in enumerate(zip(pts, pts[1:])): w.quad([a, b, tuple(np.add(np.add(a, b) / 2, (0, 0, -0.62))), tuple(np.add(np.add(a, b) / 2, (0.001, 0, -0.62)))], 'Lit', pal2[i % 4], alpha=CLOTH)
    return w


# ---------------------------------------------------------------- the frozen lake, a polar night

def pine(k, snow='#eef6ff'):
    r = np.random.default_rng(k); m = Model('pine'); h = (8.5, 11.5, 6.4, 10)[k % 4]; m.tube([(0, 0, -0.2), (0, 0, h * 0.5)], [0.22, 0.12], 'Lit', '#4a3430', seg=7, alpha=MATT); n = 4
    for i in range(n):
        lo, rad = h * (0.13 + 0.20 * i), h * 0.27 * (1 - 0.20 * i); tall = h * 0.36; seg = 11; j = r.uniform(0.82, 1.12, seg)
        for a, b, c in ((0, 0.55, ('#2c6a66', '#2a5f70', '#33756a')[k % 3]), (0.50, 1.0, snow)):   # needles below, snow on top
            bm = bmesh.new(); low = [bm.verts.new((math.cos(t) * rad * (1 - a) * j[u] * (1.05 if a else 1), math.sin(t) * rad * (1 - a) * j[u] * (1.05 if a else 1), lo + tall * (a - (0.10 * (u % 2) if a else 0)))) for u, t in enumerate(np.arange(seg) / seg * 2 * math.pi)]
            if b == 1.0: tip = bm.verts.new((0, 0, lo + tall)); [bm.faces.new((low[u], low[(u + 1) % seg], tip)) for u in range(seg)]
            else:
                up = [bm.verts.new((v.co.x * (1 - b) / (1 - a), v.co.y * (1 - b) / (1 - a), lo + tall * b)) for v in low]; [bm.faces.new((low[u], low[(u + 1) % seg], up[(u + 1) % seg], up[u])) for u in range(seg)]
            m.add(bm, 'Lit', c, None, 30, alpha=MATT)
    return m


def cabin(wide=8.0, deep=6.0, smoke=True):
    m = Model('cabin'); n = 8
    for i in range(n):
        for y in (0, deep): m.tube([(-wide / 2 - 0.3, y, 0.2 + i * 0.36), (wide / 2 + 0.3, y, 0.2 + i * 0.36)], 0.20, 'Lit', ('#8a5636', '#7c4c30')[i % 2], seg=7, alpha=MATT)
        for x in (-wide / 2, wide / 2): m.tube([(x, -0.3, 0.2 + i * 0.36), (x, deep + 0.3, 0.2 + i * 0.36)], 0.20, 'Lit', ('#7c4c30', '#8a5636')[i % 2], seg=7, alpha=MATT)
    top, eave = 5.0, 2.9
    for x in (-wide / 2, wide / 2): m.quad([(x, 0, eave), (x, deep, eave), (x, deep / 2, top), (x, deep / 2 + 0.001, top)], 'Lit', '#7c4c30', alpha=MATT)
    for s in (-1, 1):   # a roof under half a metre of snow
        y0, y1 = deep / 2, deep / 2 + s * (deep / 2 + 0.8); bm = bmesh.new(); z1 = eave - 0.55
        v = [bm.verts.new(p) for p in ((-wide / 2 - 0.7, y0, top), (wide / 2 + 0.7, y0, top), (wide / 2 + 0.7, y1, z1), (-wide / 2 - 0.7, y1, z1), (-wide / 2 - 0.6, y0, top + 0.55), (wide / 2 + 0.6, y0, top + 0.55), (wide / 2 + 0.6, y1 - s * 0.05, z1 + 0.42), (-wide / 2 - 0.6, y1 - s * 0.05, z1 + 0.42))]
        for f in ((4, 5, 6, 7), (7, 6, 2, 3), (5, 1, 2, 6), (0, 4, 7, 3), (0, 1, 2, 3)): bm.faces.new([v[i] for i in f])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, 'Lit', '#eef6ff', None, 30, alpha=MATT)
    for x in (-2.3, 2.3):
        m.box((x, -0.24, 1.75), (1.35, 0.08, 1.15), 'Lamp', '#ffc860', alpha=0.25); m.box((x, -0.30, 1.75), (0.08, 0.05, 1.2), 'Lit', '#4a2f20', alpha=MATT); m.box((x, -0.30, 1.75), (1.4, 0.05, 0.08), 'Lit', '#4a2f20', alpha=MATT)
    m.box((wide / 2 + 0.24, deep / 2, 1.75), (0.08, 1.35, 1.15), 'Lamp', '#ffc860', alpha=0.25); m.box((-wide / 2 - 0.24, deep / 2, 1.75), (0.08, 1.35, 1.15), 'Lamp', '#ffc860', alpha=0.25)
    m.box((0, -0.24, 1.1), (1.1, 0.10, 2.2), 'Lit', '#b8402e', alpha=SATIN)
    m.box((wide / 2 - 1.6, deep / 2 + 1.2, 5.0), (0.9, 0.9, 2.6), 'Lit', '#8a8a96', alpha=MATT); m.box((wide / 2 - 1.6, deep / 2 + 1.2, 6.4), (1.1, 1.1, 0.25), 'Lit', '#eef6ff', bevel=0.08, alpha=MATT)
    return m


def hut(c):
    """For whoever would rather fish."""
    m = Model('hut'); m.box((0, 0, 1.25), (2.2, 2.0, 2.2), 'Lit', c, alpha=SATIN); m.box((0, 0, 0.1), (2.5, 2.6, 0.14), 'Lit', '#5a4030', alpha=MATT); m.box((0, 0, 2.5), (2.6, 2.4, 0.32), 'Lit', '#eef6ff', bevel=0.12, alpha=MATT)
    m.box((0.45, -1.02, 1.5), (0.75, 0.06, 0.65), 'Lamp', '#ffc860', alpha=0.25); m.box((-0.5, -1.02, 1.15), (0.75, 0.08, 1.8), 'Lit', shade(c, 0.65), alpha=SATIN); m.tube([(0.7, 0.5, 2.5), (0.7, 0.5, 3.4)], 0.10, 'Lit', '#3a3d4a', seg=7, alpha=STEEL)
    m.lathe([(0.45, 0.02), (0.45, 0.021)], 'Lit', '#12304e', (1.9, -1.6, 0), seg=14, alpha=GLASS); m.box((1.9, -1.0, 0.25), (0.5, 0.3, 0.45), 'Lit', '#c23a2a', alpha=SATIN); m.tube([(1.9, -1.1, 0.5), (1.9, -1.6, 1.0)], 0.02, 'Lit', '#c89a62', seg=4, alpha=MATT)
    return m


def snowman(c):
    m = Model('man')
    for h, s in ((0.55, 0.62), (1.35, 0.45), (1.98, 0.31)): m.ball((0, 0, h), s, 'Lit', '#f2f8ff', seg=16, alpha=MATT)
    m.lathe([(0.055, 0), (0.0, 0.42)], 'Lit', '#ff8a2a', (0, -0.28, 1.98), seg=7, rot=(90, 0, 0), alpha=MATT); m.lathe([(0.42, 0), (0.42, 0.05), (0.26, 0.06), (0.24, 0.48), (0, 0.49)], 'Lit', '#26283a', (0, 0, 2.22), seg=14, alpha=SATIN)
    m.ring((0, 0, 1.70), 0.33, 0.09, 'Lit', c, seg=16, sides=7, alpha=CLOTH); m.box((0.16, -0.36, 1.42), (0.16, 0.08, 0.55), 'Lit', c, alpha=CLOTH)
    for x in (-0.1, 0.1): m.ball((x, -0.28, 2.08), 0.045, 'Lit', '#14151c', seg=7, alpha=MATT)
    for h in (1.2, 1.42): m.ball((0, -0.45, h), 0.05, 'Lit', '#14151c', seg=7, alpha=MATT)
    for s in (-1, 1): m.tube([(s * 0.4, 0, 1.45), (s * 0.95, 0, 1.95), (s * 1.05, 0, 2.2)], 0.03, 'Lit', '#5a4030', seg=5, alpha=MATT)
    return m


def ship():
    """An icebreaker that didn't."""
    m = Model('ship'); n = 13; L = 56.0; bm = bmesh.new(); rows = []
    for i in range(n):
        t = i / (n - 1); b = 6.0 * min(1, (1 - t) * 3.6) ** 0.6 * (0.86 + 0.14 * min(1, t * 5)) + 0.05; up = 7.0 + 2.6 * max(0, t - 0.6) ** 1.3 * 2.4; x = -L / 2 + L * t + (0 if t < 1 else 0)
        rows.append([bm.verts.new((x + (0 if k < 1 else 2.6 * t ** 4), y * b * (0.72 if k == 0 else 1), z)) for y, z, k in ((-1, -0.5, 0), (-1, up * 0.42, 1), (-1, up, 2), (1, up, 2), (1, up * 0.42, 1), (1, -0.5, 0))])
    for a, b in zip(rows, rows[1:]):
        for k in range(5): bm.faces.new((a[k], b[k], b[k + 1], a[k + 1]))
    bm.faces.new(rows[0]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, 'Lit', '#c8342c', None, 35, alpha=SATIN)
    m.box((-12, 0, 9.4), (20, 9.6, 5.0), 'Lit', '#f0ead8', bevel=0.2, alpha=SATIN); m.box((-11, 0, 13.4), (13, 8.4, 3.2), 'Lit', '#f0ead8', bevel=0.2, alpha=SATIN); m.box((-9, 0, 16.4), (8, 10.5, 2.8), 'Lit', '#f0ead8', bevel=0.2, alpha=SATIN); m.box((-9, 0, 17.95), (8.8, 11.4, 0.4), 'Lit', '#eef6ff', bevel=0.12, alpha=MATT)
    m.lathe([(1.9, 0), (1.7, 5.2)], 'Lit', '#e0a02a', (-17, 0, 14.6), seg=16, alpha=SATIN); m.lathe([(1.76, 3.4), (1.71, 4.6)], 'Lit', '#26283a', (-17, 0, 14.7), seg=16, alpha=SATIN)
    for s in (-1, 1):
        for i in range(8): m.box((-20.5 + i * 2.35, s * 4.84, 9.8), (1.1, 0.08, 1.0), 'Lamp', '#ffc860', alpha=0.25)
        for i in range(5): m.box((-16 + i * 2.35, s * 4.24, 13.6), (1.1, 0.08, 1.0), 'Lamp', '#ffc860', alpha=0.25)
        for i in range(7): m.lathe([(0.42, 0), (0.42, 0.08)], 'Lamp', '#ffc860', (-20 + i * 5.2, s * 6.05, 4.4), seg=10, rot=(90, 0, 0), alpha=0.25)
    for i in range(6): m.box((-4.95, -4.2 + i * 1.68, 16.5), (0.1, 1.3, 1.1), 'Lamp', '#ffe0a0', alpha=0.25)
    m.tube([(-9, 0, 18), (-9, 0, 27)], 0.16, 'Lit', '#f0ead8', seg=6, alpha=STEEL); m.ball((-9, 0, 27.2), 0.35, 'Lamp', RED, seg=8, alpha=0.6); m.tube([(12, 0, 7.5), (12, 0, 19)], 0.22, 'Lit', '#e0a02a', seg=6, alpha=SATIN); m.tube([(12, 0, 9), (22, 0, 17)], 0.16, 'Lit', '#e0a02a', seg=6, alpha=SATIN)
    m.text('NO. 2ND GEAR', (14, -6.0, 5.2), 1.5, 'Lit', '#f0ead8', deep=0.05, alpha=SATIN)
    return m


def floe(k):
    m = Model('floe'); r = np.random.default_rng(k); bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=1, radius=1.0)
    for v in bm.verts: v.co = Vector((v.co.x * r.uniform(0.8, 1.2), v.co.y * r.uniform(0.7, 1.1), max(-0.1, v.co.z * r.uniform(0.5, 1.1))))
    m.add(bm, 'Lit', ('#8ed0ec', '#a8e0f4', '#c4ecfa')[k % 3], None, 12, alpha=GLOSS); return m


def lake():
    w = World('Lake'); rise = lambda x, z: 0.0 if abs(x) < 60 else ramp(60, 260, abs(x)) * (7 + 5 * math.sin(z * 0.012 + (2 if x > 0 else 0))) + ramp(300, 1100, abs(x)) * 60
    ground(w, XS, ZS, rise)
    lamp = Model('lamp'); lamp.tube([(0, 0, 0), (0.03, 0, LAMP_H)], [0.15, 0.10], 'Lit', '#6a4632', seg=7, alpha=MATT); lamp.tube([(0, 0, LAMP_H - 0.5), (-2.1, 0, LAMP_H - 0.2)], 0.07, 'Lit', '#6a4632', seg=6, alpha=MATT); lamp.tube([(0, 0, LAMP_H - 1.6), (-1.1, 0, LAMP_H - 0.4)], 0.05, 'Lit', '#6a4632', seg=5, alpha=MATT)
    lamp.box((-2.0, 0, LAMP_H - 0.66), (0.42, 0.42, 0.56), 'Lamp', '#ffcf70', alpha=0.9); lamp.lathe([(0.46, -0.36), (0.05, -0.05)], 'Lit', '#26283a', (-2.0, 0, LAMP_H), seg=4, rot=(0, 0, 45), alpha=SATIN); lamp.ball((0, 0, 0.05), (0.7, 0.7, 0.35), 'Lit', '#eef6ff', seg=12, alpha=MATT)
    lamps(w, lamp, (1.0, 0.76, 0.42), 1700); fences(w, '#c8342c', '#2c6ab8', '#f2f8ff')
    for i in range(130):   # what the plough left behind the fences
        s = (-1) ** i; bm = bmesh.new(); puff(bm, (0, 0, 0), q.uniform(0.5, 1.15), i, 0.55); m = Model('heap'); m.add(bm, 'Lit', '#eaf4ff', None, 60, alpha=MATT); w.bring(m, s * q.uniform(12.9, 13.6), -42 + i * 3.8, 0, 0)
    trees = [pine(k) for k in range(6)]; lodges = [(-24, 6, 100), (24, 24, -96), (-23, 52, 84), (24, 66, -84), (23.5, 118, -98), (-25, 141, 92), (24, 176, -90), (23.5, 236, -86), (-24, 296, 96), (24, 332, -94), (-23.5, 378, 90), (24, 404, -92)]
    house = cabin(); small = cabin(6.4, 5.0)
    for i, (x, z, f) in enumerate(lodges):
        w.bring(house if i % 2 else small, x, z, f); s = 1 if x > 0 else -1; light('AREA', x - s * 1.2, z, 1.9, (-s, -0.3, 0), 190, (1.0, 0.70, 0.32), 3.0)
    for i in range(300):
        s = pick(-1, 1); z = q.uniform(-60, 700); x = s * (27 + abs(q.normal(0, 34)))
        if any(abs(z - c) < 8.5 and abs(x - a) < 10 for a, c, _ in lodges) or s < 0 and 170 < z < 262 and x > -92: continue
        w.bring(trees[i % 6], x, z, q.uniform(0, 360), rise(x, z) - 0.1, q.uniform(0.75, 1.3))
    w.bring(ship(), -46, 216, 188, 0)
    for i in range(34):
        a = q.uniform(0, 6.28); w.bring(floe(i), -46 + math.cos(a) * q.uniform(29, 34) * (0.45 if abs(math.sin(a)) > 0.6 else 1), 216 + math.sin(a) * q.uniform(9, 13), q.uniform(0, 360), 0, q.uniform(0.9, 2.4))
    for x, z, h, p in ((-39, 213, 9, 500), (-46, 206, 11, 700)): light('AREA', x, z, h, (0.5, -0.3, -0.8), p, (1.0, 0.75, 0.4), 5.0)
    for i, (x, z, f) in enumerate(((-17.5, 24, 70), (-20.5, 32, 130), (-17.8, 74, 96), (18, 88, -70), (-18.5, 108, 60), (17.6, 146, -120), (-17.6, 176, 90), (18.4, 206, -80), (-18, 270, 110), (18.2, 288, -100), (17.8, 366, -70), (-18.2, 344, 80), (-17.9, 420, 100))):
        w.bring(hut(('#c8342c', '#2c6ab8', '#e0a02a', '#3a9a7a')[i % 4]), x, z, f); light('AREA', x, z, 1.6, (-1 if x > 0 else 1, -0.4, 0), 60, (1.0, 0.70, 0.32), 1.5)
    for i, (x, z) in enumerate(((-15.4, -4), (15.2, 14), (-15.6, 40), (15.4, 76), (15.2, 131), (-15.4, 158), (15.4, 222), (-15.2, 318), (15.4, 390), (-15.4, 402))): w.bring(snowman(('#c8342c', '#e0a02a', '#3a9a7a', '#8a5ac8')[i % 4]), x, z, 90 if x < 0 else -90, 0, 1.15)
    parked(w, [(-14.8, 15), (14.8, 5), (14.9, 40), (-14.8, 62), (14.8, 55), (-14.9, 90), (14.8, 106), (-14.8, 124), (14.9, 160), (14.8, 192), (-14.8, 236), (14.9, 254), (-14.8, 286), (14.8, 304), (14.9, 350), (-14.8, 362), (-14.8, 390)])
    for x, z in ((-13.6, 28), (13.7, 63), (-13.6, 101), (13.6, 172), (-13.6, 254), (13.6, 326)):   # logs on fire in a drum
        m = Model('fire'); m.lathe([(0.30, 0), (0.30, 0.86), (0.27, 0.86)], 'Lit', '#7a3a2a', seg=14, caps=False, alpha=MATT)
        for k in range(5): m.lathe([(0.10, 0), (0.13, 0.22), (0, 0.72 - 0.08 * k)], 'Lamp', ('#ff7a1e', '#ffb030')[k % 2], (0.13 * math.cos(k * 1.3), 0.13 * math.sin(k * 1.3), 0.75), seg=6, alpha=0.6)
        w.bring(m, x, z); light('POINT', x, z, 1.5, (0, -1, 0), 150, (1.0, 0.45, 0.14), 0.25)
    for i, z in enumerate((12, 54, 96, 138, 180, 306, 348)): string_of_lights(w, (-10.4, z, 7.2), (10.4, z, 7.2), ('#ffcf70', '#ff6a5a', '#6ad0ff', '#7ae08a'), 15, 1.0, 0.12)
    w.bring(billboard([('THIN ICE', 1.75, 5.55), ('IT IS FINE. PROBABLY.', 0.60, 4.10)], '#c8342c', ('#f2f8ff', '#ffe08a')), 25, 208, 200); w.bring(billboard([('SAUNA', 1.9, 5.55), ('90 DEGREES  ·  90 METRES', 0.55, 4.10)], '#1f4a6a', ('#ffcf70', '#f2f8ff')), -25, 326, 158)
    for x, z in ((25, 208), (-25, 326)): light('AREA', x * 0.955, z - 1.2, 7.3, (0, -0.75, 0.6), 230, (1.0, 0.86, 0.62), 5.0)
    for i, (x, z, a, h) in enumerate(((-700, 1500, 330, 420), (520, 1700, 380, 480), (1150, 1200, 420, 520), (-1350, 1000, 460, 560), (-210, 2400, 260, 330), (1700, 400, 500, 520), (-1800, 200, 520, 560), (900, 2500, 420, 470), (230, 2700, 230, 300))):
        w.join(mount('#4a5a92', '#a9cdf2', 14, i, cap=0.60, sharp=True, glow=0.04), stand(x, z, i * 40, -4, (a, a * 0.8, h)), part='Far')
    far_ridge(w, '#46548c', 60, 300, None, 110, sharp=True, seed=8)
    crowd(-3, 48, 54); crowd(48, 104, 40); crowd(104, 200, 28); crowd(200, 360, 30); crowd(366, 424, 40)
    ends(w, (1.0, 0.3, 0.25), (0.3, 0.6, 1.0))
    arch = Model('arch')   # logs
    for s in (-1, 1):
        for y in (-0.5, 0.5): arch.tube([(s * 10.6, y, 0), (s * 9.9, y, 8.7)], 0.30, 'Lit', '#8a5636', seg=9, alpha=MATT)
        arch.ball((s * 10.6, 0, 0.1), (1.3, 1.3, 0.6), 'Lit', '#eef6ff', seg=14, alpha=MATT)
    arch.box((0, 0, 7.1), (20.6, 0.7, 2.7), 'Lit', '#6a4632', bevel=0.1, alpha=MATT); arch.box((0, 0, 8.62), (21.2, 1.1, 0.42), 'Lit', '#eef6ff', bevel=0.16, alpha=MATT)
    for i in range(26): arch.lathe([(0.13, 0), (0, -0.4 - 0.5 * ((i * 7) % 5) / 5)], 'Lit', '#c4ecfa', (-9.9 + i * 0.79, -0.4, 5.76), seg=5, alpha=GLOSS)
    w.bring(arch, 0, LENGTH, 180); finish(w, '#ffe9c0')
    return w


# ---------------------------------------------------------------- the pass, a morning in spring

def cherry(k):
    r = np.random.default_rng(200 + k); m = Model('cherry'); bark = '#5a3a40'; h = (4.2, 5.0, 3.7)[k % 3]; lean = r.uniform(-0.5, 0.5)
    m.tube([(0, 0, -0.2), (lean * 0.5, 0.1, h * 0.4), (lean, 0, h * 0.72)], [0.34, 0.24, 0.18], 'Lit', bark, seg=9, smooth_path=3, alpha=MATT); tops = []
    for i in range(5):
        a = i / 5 * 6.283 + r.uniform(-0.4, 0.4); d = r.uniform(1.5, 2.4); e = (lean + math.cos(a) * d, math.sin(a) * d, h + r.uniform(0.0, 0.9)); m.tube([(lean, 0, h * 0.68), (lean + math.cos(a) * d * 0.5, math.sin(a) * d * 0.5, h * 0.82), e], [0.15, 0.10, 0.05], 'Lit', bark, seg=6, smooth_path=2, alpha=MATT); tops.append(e)
    for j, (cols, up) in enumerate((('#f7a8c4', 0.0), ('#ffc6d8', 0.55))):
        bm = bmesh.new()
        for i, e in enumerate(tops): puff(bm, (e[0], e[1], e[2] + 0.3 + up), r.uniform(1.25, 1.75) * (1 - 0.18 * j), k * 10 + i, 0.72)
        puff(bm, (lean, 0, h + 1.5 + up), 1.9 * (1 - 0.15 * j), k + 90, 0.75); m.add(bm, 'Lit', cols, None, 60, alpha=MATT)
    return m


def torii(wide, high, sign=None):
    """A gate. wide: from post to post."""
    m = Model('torii'); red = '#d8402c'; x = wide / 2; t = high * 0.052
    for s in (-1, 1): m.tube([(s * (x + 0.35), 0, 0), (s * x, 0, high)], [t * 1.1, t], 'Lit', red, seg=14, alpha=SATIN); m.lathe([(t * 1.7, 0), (t * 1.7, 0.5), (t * 1.4, 0.7)], 'Lit', '#26283a', (s * (x + 0.35), 0, 0), seg=14, alpha=SATIN)
    m.box((0, 0, high * 0.79), (wide + 2.0, t * 1.1, t * 1.9), 'Lit', red, bevel=0.04, alpha=SATIN)
    n = 14
    for j, (c, z0, z1, deep, more) in enumerate(((red, 0.0, t * 1.7, t * 1.5, 1.6), ('#26283a', t * 1.7, t * 2.7, t * 2.1, 2.2))):   # the beams on top bend up at their ends
        bm = bmesh.new(); L = wide / 2 + more; rows = []
        for i in range(n + 1):
            u = -1 + 2 * i / n; b = high * 0.985 + 0.62 * abs(u) ** 2.6; rows.append([bm.verts.new((u * L, y * deep, b + z)) for y, z in ((-1, z0), (1, z0), (1, z1), (-1, z1))])
        for a, b in zip(rows, rows[1:]):
            for k in range(4): bm.faces.new((a[k], b[k], b[(k + 1) % 4], a[(k + 1) % 4]))
        bm.faces.new(rows[0]); bm.faces.new(rows[-1][::-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, 'Lit', c, None, 30, alpha=SATIN)
    if sign: m.box((0, -t * 0.9, high * 0.90), (len(sign) * 0.85 + 0.8, 0.14, high * 0.14), 'Lit', '#26283a', bevel=0.03, alpha=SATIN); m.text(sign, (0, -t * 0.9 - 0.09, high * 0.90), high * 0.105, 'Lit', '#ffd76a', deep=0.02, alpha=GLOSS)
    return m


def roof(m, wide, deep, z, rise_, out, colour, ridge='#26283a'):
    """A roof whose corners turn up."""
    bm = bmesh.new(); n = 6; ring = []
    for t, k in ((0.0, 1.0), (0.45, 0.62), (1.0, 0.16)):
        row = []
        for sx, sy, dx, dy in ((-1, -1, 1, 0), (1, -1, 0, 1), (1, 1, -1, 0), (-1, 1, 0, -1)):
            for i in range(n):
                u = i / n; px, py = sx + dx * 2 * u, sy + dy * 2 * u; corner = max(0, abs(px) * abs(py)) ** 4 if t == 0 else 0
                row.append(bm.verts.new((px * (wide / 2 + out) * (k if t else 1), py * (deep / 2 + out) * (k if t else 1), z + rise_ * (t ** 1.25) + 0.38 * corner)))
        ring.append(row)
    for a, b in zip(ring, ring[1:]):
        for i in range(4 * n): bm.faces.new((a[i], a[(i + 1) % (4 * n)], b[(i + 1) % (4 * n)], b[i]))
    bm.faces.new(ring[-1]); bm.faces.new(ring[0][::-1]); m.add(bm, 'Lit', colour, None, 35, alpha=SATIN)


def pagoda():
    m = Model('pagoda'); z = 1.0; m.box((0, 0, 0.5), (11, 11, 1.0), 'Lit', '#a8a4a0', bevel=0.08, alpha=MATT)
    for i in range(5):
        a = 7.4 - i * 0.95; m.box((0, 0, z + 1.45), (a, a, 2.9), 'Lit', '#f4e8d4', alpha=MATT)
        for s in (-1, 1):
            for t in (-1, -0.33, 0.33, 1): m.box((t * a / 2, s * (a / 2 + 0.03), z + 1.45), (0.24, 0.16, 2.9), 'Lit', '#d8402c', alpha=SATIN); m.box((s * (a / 2 + 0.03), t * a / 2, z + 1.45), (0.16, 0.24, 2.9), 'Lit', '#d8402c', alpha=SATIN)
        m.box((0, 0, z + 0.25), (a + 1.1, a + 1.1, 0.16), 'Lit', '#d8402c', alpha=SATIN); m.box((0, -a / 2 - 0.05, z + 1.4), (a * 0.26, 0.1, 1.9), 'Lamp', '#ffdf9a', alpha=0.12)
        roof(m, a, a, z + 2.8, 1.35, 1.7, '#3a5a72'); z += 3.95
    m.tube([(0, 0, z), (0, 0, z + 5.2)], [0.16, 0.05], 'Lit', '#e0a02a', seg=7, alpha=STEEL)
    for i in range(6): m.ring((0, 0, z + 0.9 + i * 0.55), 0.55 - i * 0.05, 0.07, 'Lit', '#e0a02a', seg=14, sides=5, alpha=STEEL)
    return m


def lantern():
    m = Model('stone'); c = '#a8a6a8'
    m.lathe([(0.42, 0), (0.42, 0.16), (0.17, 0.30), (0.14, 1.05), (0.36, 1.22), (0.36, 1.34)], 'Lit', c, seg=8, alpha=MATT); m.box((0, 0, 1.58), (0.42, 0.42, 0.48), 'Lamp', '#ffdf9a', alpha=0.15)
    for x in (-0.21, 0.21):
        for y in (-0.21, 0.21): m.box((x, y, 1.58), (0.10, 0.10, 0.5), 'Lit', c, alpha=MATT)
    m.lathe([(0.60, 1.80), (0.56, 1.90), (0.16, 2.20), (0.11, 2.22), (0.13, 2.36), (0, 2.50)], 'Lit', c, seg=6, alpha=MATT); return m


def stall(c, words):
    """Noodles, on wheels."""
    m = Model('stall'); m.box((0, 0, 0.95), (3.6, 1.6, 0.9), 'Lit', '#b8804a', alpha=MATT); m.box((0, -0.25, 1.44), (4.0, 2.3, 0.10), 'Lit', '#d8a468', alpha=SATIN)
    for x in (-1.75, 1.75):
        for y in (-0.75, 0.75): m.box((x, y, 1.7), (0.10, 0.10, 3.0), 'Lit', '#6a4632', alpha=MATT)
        m.lathe([(0.45, -0.05), (0.45, 0.05)], 'Lit', '#4a3430', (x * 1.06, 0, 0.45), seg=16, rot=(0, 90, 0), alpha=MATT)
        m.ball((x * 1.1, -1.05, 2.65), (0.28, 0.28, 0.38), 'Lamp', '#ff6a4a', seg=12, alpha=0.2)
    roof(m, 3.8, 1.9, 3.1, 0.8, 0.5, c)
    for i in range(5): m.box((-1.44 + i * 0.72, -0.98, 2.72), (0.66, 0.04, 0.72), 'Lit', c, alpha=CLOTH); m.text(words[i % len(words)], (-1.44 + i * 0.72, -1.01, 2.72), 0.52, 'Lit', '#fbf6ea', deep=0.01, alpha=CLOTH)
    for i in range(4): m.lathe([(0.17, 0.48), (0.17, 0.52)], 'Lit', '#c8342c', (-1.2 + i * 0.8, -1.8, 0), seg=10, alpha=SATIN); m.tube([(-1.2 + i * 0.8, -1.8, 0), (-1.2 + i * 0.8, -1.8, 0.5)], 0.04, 'Lit', '#3a3d4a', seg=5, alpha=STEEL)
    return m


def teahouse(wide=11.0):
    m = Model('tea'); m.box((0, 4, 0.35), (wide + 2, 10, 0.5), 'Lit', '#b8804a', alpha=MATT); m.box((0, 4.4, 2.1), (wide, 7, 3.0), 'Lit', '#f4e8d4', alpha=MATT); n = int(wide / 1.55)
    for i in range(n): x = -wide / 2 + wide * (i + 0.5) / n; m.box((x, 0.86, 2.0), (1.25, 0.08, 2.3), 'Lamp', '#ffeecb', alpha=0.08); m.box((x, 0.80, 2.0), (0.06, 0.05, 2.3), 'Lit', '#6a4632', alpha=MATT); m.box((x, 0.80, 2.2), (1.25, 0.05, 0.06), 'Lit', '#6a4632', alpha=MATT)
    for i in range(n + 1): m.box((-wide / 2 + wide * i / n, 0.80, 2.0), (0.16, 0.2, 2.9), 'Lit', '#6a4632', alpha=MATT)
    top = Model('roof'); roof(top, wide, 7, 3.55, 2.4, 1.6, '#4a6070'); m.join(top, move(0, 4.4, 0))
    for x in (-wide / 2 - 0.8, wide / 2 + 0.8): m.ball((x, -0.4, 2.9), (0.34, 0.34, 0.46), 'Lamp', '#ff6a4a', seg=12, alpha=0.2)
    return m


def bamboo(k):
    r = np.random.default_rng(300 + k); m = Model('bamboo')
    for i in range(9):
        x, y = r.normal(0, 1.1, 2); h = r.uniform(6, 10); b = r.uniform(-0.9, 0.9, 2); m.tube([(x, y, 0), (x + b[0] * 0.3, y + b[1] * 0.3, h * 0.6), (x + b[0], y + b[1], h)], [0.09, 0.075, 0.03], 'Lit', pick('#7ab04a', '#8abc58', '#6aa048'), seg=6, smooth_path=2, alpha=SATIN)
        for j in range(5):
            t = 0.55 + 0.45 * j / 5; p = Vector((x + b[0] * t * t, y + b[1] * t * t, h * t)); a = r.uniform(0, 6.28); d = Vector((math.cos(a), math.sin(a), -0.35)) * r.uniform(0.7, 1.3); s = d.cross(Vector((0, 0, 1))).normalized() * 0.24
            m.quad([tuple(p), tuple(p + d * 0.5 - s), tuple(p + d), tuple(p + d * 0.5 + s)], 'Lit', pick('#6ab04a', '#86c060'), alpha=MATT)
    return m


def blossom():
    w = World('Blossom'); rise = lambda x, z: ramp(30, 80, abs(x)) * (3.4 + 2.2 * math.sin(x * 0.05 + z * 0.021)) + ramp(110, 420, abs(x)) * (34 + 14 * math.sin(z * 0.007 + (1 if x > 0 else 4))) if abs(x) > 30 else 0.0
    ground(w, XS, ZS, rise)
    lamp = Model('lamp'); lamp.tube([(0, 0, 0), (0, 0, 6.6)], [0.13, 0.10], 'Lit', '#d8402c', seg=8, alpha=SATIN); lamp.box((-0.55, 0, 6.2), (1.7, 0.12, 0.14), 'Lit', '#d8402c', alpha=SATIN); lamp.box((-0.55, 0, 6.42), (2.1, 0.5, 0.09), 'Lit', '#26283a', alpha=SATIN); lamp.lathe([(0.24, 0), (0.24, 0.5)], 'Lit', '#26283a', seg=10, alpha=SATIN)
    lamp.ball((-1.15, 0, 5.45), (0.42, 0.42, 0.58), 'Lamp', '#ff7a52', seg=14, alpha=0.2)
    for h in (4.92, 5.98): lamp.lathe([(0.20, -0.05), (0.20, 0.05)], 'Lit', '#26283a', (-1.15, 0, h), seg=10, alpha=SATIN)
    lamps(w, lamp); fences(w, '#d8402c', '#3a6ab0')
    trees = [cherry(k) for k in range(6)]; clear = []
    for x, z, f, m in ((-21, 33, 96, teahouse()), (21.5, 62, -92, teahouse(13)), (-22, 158, 88, teahouse(12)), (21.5, 214, -90, teahouse()), (-21.5, 306, 92, teahouse(13)), (22, 376, -94, teahouse())): w.bring(m, x, z, f); clear.append((x, z, 9.5))
    w.bring(pagoda(), -36, 96, 120, 1.0, 1.25); clear.append((-36, 96, 11)); w.bring(pagoda(), 40, 330, -150, 2.0, 1.15); clear.append((40, 330, 11))
    for i, z in enumerate(np.arange(-50, 455, 11.5)):
        for s in (-1, 1):
            x, zz = s * (17.0 + 1.3 * math.sin(i * 2.7 + s)), z + (4 if s > 0 else 0)
            if any(abs(x - a) < 8 and abs(zz - c) < r_ for a, c, r_ in clear): continue
            w.bring(trees[(i * 2 + (s > 0)) % 6], x, zz, i * 71, 0, 1.0 + 0.16 * math.sin(i * 1.9))
    for i in range(110):
        s = pick(-1, 1); z = q.uniform(-60, 690); x = s * (28 + abs(q.normal(0, 38)))
        if any(abs(x - a) < 9 and abs(z - c) < r_ for a, c, r_ in clear): continue
        w.bring(trees[i % 6] if i % 3 else bamboo(i), x, z, i * 47, rise(x, z) - 0.1, q.uniform(0.9, 1.35))
    stone = lantern()
    for i, z in enumerate(range(-30, 450, 21)):
        for s in (-1, 1): w.bring(stone, s * 13.1, z, 0)
    big = torii(26.5, 11.5, 'BLOSSOM PASS'); w.bring(big, 0, 34, 180); w.bring(torii(26.5, 11.0), 0, 150, 180); w.bring(torii(26.5, 11.0), 0, 270, 180); little = torii(3.2, 3.6)
    for k in range(9): w.bring(little, -20.5 - k * 1.8, 118 + k * 0.6, 72, max(0, rise(-20.5 - k * 1.8, 118)))
    for k in range(9): w.bring(little, 20.5 + k * 1.8, 298 + k * 0.6, -108, max(0, rise(20.5 + k * 1.8, 298)))
    for i, (x, z, f) in enumerate(((-15.4, 12, 92), (15.4, 27, -90), (15.5, 88, -88), (-15.4, 132, 90), (15.4, 178, -94), (-15.4, 226, 88), (15.5, 262, -90), (-15.4, 352, 92), (15.4, 408, -90))): w.bring(stall(('#d8402c', '#3a6ab0', '#3a8a5a')[i % 3], ('RAMEN', 'SOBA!', 'MOCHI', 'UDON!')[i % 4]), x, z, f)
    parked(w, [(14.6, 8), (-14.6, 48), (14.7, 47), (-14.6, 69), (-14.7, 77), (14.6, 102), (-14.6, 184), (14.7, 197), (14.6, 236), (-14.6, 251), (14.7, 317), (-14.6, 330), (14.6, 356), (-14.7, 386), (-14.6, 414)], False)
    P = pole()
    for z in range(-70, 700, 48):
        w.bring(P, 26.5, z, 0)
        if z + 48 < 700:
            for x in (-1.06, -0.5, 0.5, 1.06): w.part = stretch(z); w.tube([Vector((-(26.5 + x), -(z + 48 * t), 7.28 - 4 * t * (1 - t))) for t in np.linspace(0, 1, 9)], 0.014, 'Lit', '#17181b', seg=3, caps=False, alpha=MATT)
    w.bring(billboard([('SLOW DOWN', 1.45, 5.55), ('JUST KIDDING', 0.75, 4.10)], '#fbf6ea', ('#d8402c', '#26283a')), 24, 142, 200); w.bring(billboard([('TOFU EXPRESS', 1.10, 5.55), ('DELIVERED BEFORE YOU WAKE', 0.52, 4.10)], '#24406b', ('#fbf6ea', '#ffd76a')), -24, 206, 158)
    # The mountain, and green hills one behind the other.
    w.join(mount('#7a7ab8', '#fdf6fa', 60, 2, cap=0.55), stand(560, 2700, 0, -6, (640, 500, 620)), part='Far'); r = np.random.default_rng(6)
    for i in range(40):
        s = 1 if i % 2 else -1; z = r.uniform(300, 2100); a = r.uniform(110, 260); x = s * (200 + a * 0.6 + r.uniform(0, 260) + z * 0.12); bm = bmesh.new(); puff(bm, (0, 0, 0), a, i, r.uniform(0.42, 0.68)); m = Model('hill'); m.add(bm, 'Lit', ('#5a9a6a', '#6aa870', '#e8a0b8', '#4a8a72')[i % 4], None, 60, alpha=MATT); w.join(m, stand(x, z, 0, 4), part='Far')
    far_ridge(w, '#8a8ac0', 40, 210, seed=12)
    crowd(-3, 48, 54); crowd(48, 104, 40); crowd(104, 200, 28); crowd(200, 360, 34); crowd(366, 424, 40)
    ends(w, (1, 1, 1), (1, 1, 1)); gate = torii(21.4, 10.4); gate.box((0, 0, 7.1), (20.4, 0.7, 2.7), 'Lit', '#26283a', bevel=0.06, alpha=SATIN); w.bring(gate, 0, LENGTH, 180); finish(w, '#ffe9a0')
    for i, z in enumerate((14, 56, 98, 182, 308)): string_of_lights(w, (-10.4, z, 6.7), (10.4, z, 6.7), ('#ff7a52', '#ffd76a', '#ff9ab4'), 9, 0.9, 0.26)
    return w


# ---------------------------------------------------------------- for light.py

# What lights each of them besides its lamps: the sky, and the sun or moon (where it is, in Unity's x, y, z; how strong; and its colour).
HEAVEN = {
    'City': ((0.040, 0.034, 0.095), None, 0, None),
    'Beach': ((0.20, 0.25, 0.33), (0.42, 0.80, 0.10), 8.0, (1.0, 0.95, 0.84)),
    'Lake': ((0.060, 0.115, 0.190), (-0.5, 0.75, 0.6), 0.8, (0.62, 0.82, 1.0)),
    'Blossom': ((0.24, 0.20, 0.27), (-0.62, 0.55, -0.12), 6.5, (1.0, 0.86, 0.74)),
}
BUILD = {'City': city, 'Beach': beach, 'Lake': lake, 'Blossom': blossom}


def build(name):
    global q
    FOLK.clear(); LIGHTS.clear(); q = np.random.default_rng(100 + list(BUILD).index(name)); return BUILD[name]()


if __name__ == '__main__':
    for name in sys.argv[1:] or BUILD:
        kit.clear(); again.__globals__['_all'].clear(); again.__globals__['_kept'].clear(); w = build(name)
        count = {}
        for (p, mat), b in w.bins.items(): count[p] = count.get(p, 0) + sum(len(f) - 2 for f in b['f'])
        print(name, count, sum(count.values()), len(FOLK), 'people', len(LIGHTS), 'lights')
