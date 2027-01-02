"""Inside the wall between the living room and the kitchen: studs, lath, pipes, wires, and somebody's home."""
from base import *
from living import HOLE, crossing, ragged, torn, WAINSCOT, web

A, B = 50.4, 53.6                 # the backs of the two walls
Y0, Y1, TOP = 5.2, 38.6, 11.5
STUDS = (16.0, 22.0, 28.0)
OUT_ = crossing(0, 53.8, start('Wall') + 16, start('Cupboard') + 6)   # the hole behind the cupboard


def through(y):
    """Where the course goes through the plane of a stud."""
    return crossing(1, y, start('Wall') - 6, start('Cupboard') + 3)


def Wall(m):
    m.part = 'Wall'; r = np.random.default_rng(81); mid = (A + B) / 2
    # Its two sides from within: lath, with plaster squeezed through the gaps. West is the living room's, east the kitchen's.
    for x, s, hole in ((A, 1, HOLE), (B, -1, OUT_)):
        m.panel(Y0, Y1, 0, TOP, x + s * 0.02, 0.04, 'Plaster', '#8f877a', [(hole.y - 1.7, hole.y + 1.7, hole.z - 1.7, hole.z + 1.7)], 'x')
        for i in range(int(TOP / 0.46)):
            z = 0.25 + i * 0.46; runs = [(Y0, Y1)]
            d = 1.62 ** 2 - (z - hole.z) ** 2
            if d > 0: w = math.sqrt(d); runs = [(Y0, hole.y - w - r.uniform(0, 0.25)), (hole.y + w + r.uniform(0, 0.25), Y1)]
            for a, b in runs:
                y = a
                while y < b - 0.05:
                    e = min(b, y + r.uniform(5, 9)); m.box((x + s * 0.11, (y + e) / 2, z), (0.10, e - y - 0.04, 0.34), 'Rough', shade('#a5814f', r.uniform(0.7, 1.05)), rot=(r.uniform(-0.25, 0.25), 0, 0)); y = e
            for _ in range(5): y = r.uniform(Y0, Y1); (m.toy('ball', (x + s * 0.13, y, z + 0.23), (0.10, r.uniform(0.15, 0.4), 0.09), 'Toy', '#b9b2a4', seg=8, fin=MATT) if math.hypot(y - hole.y, z - hole.z) > 1.9 else None)
    # Studs, each cut out by some plumber: a round-cornered way through.
    for k, y in enumerate((9.9 - 3.6, *STUDS, 34.0 + 3.2)):
        col = shade('#b08a5a', r.uniform(0.85, 1.05))
        if y in STUDS:
            c = through(y); w = 1.28
            for x in (A + 0.12, B - 0.12): m.box((x, y, TOP / 2), (0.34, 0.44, TOP), 'Rough', col, bevel=0.02, seg=1)
            with m.inside(at((0, y, 0))): notch(m, A + 0.2, B - 0.2, c.x, c.z, w, col, r)
        else: m.box((mid, y, TOP / 2), (B - A - 0.1, 0.5, TOP), 'Rough', col, bevel=0.02, seg=1)
    m.box((mid, (Y0 + Y1) / 2, 0.13), (B - A, Y1 - Y0, 0.3), 'Rough', '#8a6840'); m.box((mid, (Y0 + Y1) / 2, TOP - 0.15), (B - A, Y1 - Y0, 0.3), 'Rough', '#8a6840')
    pipes(m, r); mouse(m, r)
    # Dust and rubble on the sill, a newspaper from when the house was built, webs in the corners.
    for i in range(60): s = r.uniform(0.05, 0.22); m.box((r.uniform(A + 0.3, B - 0.3), r.uniform(Y0 + 1, Y1 - 2), 0.28 + s * 0.4), (s, s * 1.2, s * 0.8), 'Plaster', '#bdb6a8', bevel=s * 0.15, seg=1, rot=tuple(r.uniform(-40, 40, 3)))
    m.label((52.2, 31.0, 0.30), (1.5, 2.0), 'news', rot=(-90, 0, 74), col='#c9b88f'); m.label((51.2, 13.2, 0.30), (1.4, 1.8), 'map', rot=(-90, 0, 15), col='#d8c9a0')
    for a, b, c in (((A + 0.2, 15.7, 11.0), (A + 0.2, 13.9, 11.0), (B - 0.4, 15.7, 10.6)), ((B - 0.2, 27.7, 10.8), (B - 0.2, 26.0, 10.9), (A + 0.4, 27.7, 10.6)), ((A + 0.2, 22.4, 10.9), (A + 0.2, 24.0, 10.9), (A + 0.2, 22.4, 9.2))): web(m, a, b, c, 9)
    spider(m, (51.6, 26.2, 9.3))
    # Work light left on by the plumber, and light that falls in through the cracks.
    m.lamp((52.0, 12.6, 6.8), 26, 0.3, '#ffb060'); m.lamp((52.1, 25.0, 8.4), 20, 0.3, '#ffa050'); m.lamp((52.4, 31.4, 5.8), 18, 0.3, '#ffc080')
    for y, z in ((12.6, 7.3), (25.0, 8.9), (31.4, 6.3)):  # bare bulbs on the old wiring
        x = 52.9; m.toy('tube', [(x, y, z + 1.6), (x, y, z + 0.3)], 0.035, 'Toy', '#2a2420', seg=5, fin=RUBBER); m.toy('cyl', (x, y, z + 0.2), 0.11, 0.26, 'Toy', BRASS, seg=12, fin=GOLD); m.ball((x, y, z - 0.08), (0.16, 0.16, 0.20), 'Glow', '#ffb85c', seg=12, alpha=0)


def notch(m, x0, x1, cx, cz, w, col, r):
    """A stud across the way with a hole sawn in it. The hole is an octagon that reaches nearly from side to side."""
    ring = [(cx + math.cos(a) * w, cz + math.sin(a) * w * 1.08) for a in np.linspace(math.pi / 8, 2 * math.pi + math.pi / 8, 9)[:-1]]
    bm = bmesh.new(); outer = []
    for x, z in ring: outer.append((x1 if x > cx else x0, z)) if abs(z - cz) < w * 0.7 else outer.append((x, TOP if z > cz else 0.2))
    full = [];  # outline pieces: below, above, and slivers at the sides
    for lo, hi in ((0.2, None), (None, TOP)):
        z = min(q[1] for q in ring) if hi is None else max(q[1] for q in ring)
        half = [q for q in ring if (q[1] < cz if hi is None else q[1] > cz)]; half.sort(key=lambda q: q[0], reverse=hi is not None)
        edge = lo if lo is not None else hi
        pts = [(x0, edge), (x1, edge), (x1, cz)] + ([(half[-1][0], cz)] if True else []) + half[::-1] + [(half[0][0], cz), (x0, cz)] if hi is None else [(x1, edge), (x0, edge), (x0, cz), (half[-1][0], cz)] + half[::-1] + [(half[0][0], cz), (x1, cz)]
        keep = [];  [keep.append(p) for p in pts if not keep or math.dist(p, keep[-1]) > 1e-3]
        m.slab(keep, 0.5, 'Rough', col, at((0, 0.25, 0), (90, 0, 0)))
    for i in range(10): a = r.uniform(0, 6.28); s = r.uniform(0.1, 0.35); m.box((cx + math.cos(a) * (w + 0.02), r.choice([-0.27, 0.27]), cz + math.sin(a) * (w * 1.08 + 0.02)), (0.05, 0.12, s), 'Rough', shade(col, 1.3), rot=(r.uniform(-30, 30), math.degrees(-a) + 90, 0))


def pipes(m, r):
    cu, wh = '#b8683a', '#d8d4ca'
    def pipe(pts, q, col, fin, joints=True):
        g = min(near(Vector(a).lerp(Vector(b), t), q) for a, b in zip(pts, pts[1:]) for t in np.linspace(0, 1, 30))
        if g < 0.55: print('pipe in the way', pts[0], round(g, 2))
        m.toy('tube', pts, q, 'Toy', col, seg=14, fin=fin, caps=True)
        if joints:
            for p in pts[1:-1]: m.toy('ball', p, q * 1.35, 'Toy', shade(col, 0.9), seg=14, fin=fin)
    pipe([(50.95, 6.0, 1.0), (50.95, 14.8, 1.0), (50.95, 21.4, 1.0), (50.95, 30.4, 1.0), (52.0, 33.6, 1.0), (52.0, 36.6, 1.0), (52.0, 36.6, 11)], 0.24, cu, GOLD)
    pipe([(52.9, 6.0, 0.95), (52.9, 20, 0.95), (52.9, 31.0, 0.95)], 0.24, cu, GOLD); pipe([(53.05, 11.6, 0.95), (53.05, 11.6, 11)], 0.18, cu, GOLD); pipe([(50.95, 26.0, 0.95), (50.95, 26.0, 11)], 0.30, wh, SATIN)
    pipe([(52.0, 6.6, 9.4), (52.0, 21.0, 9.8), (52.0, 27.0, 9.4), (52.0, 34.0, 9.8)], 0.42, '#8d9298', IRON)
    for p in ((50.95, 9.4, 1.0), (50.95, 18.8, 1.0), (52.9, 24.6, 0.95)): m.toy('cyl', p, 0.36, 0.4, 'Toy', shade(cu, 0.8), rot=(90, 0, 0), seg=16, bevel=0.05, fin=GOLD)
    with m.inside(at((52.9, 13.9, 1.3))): m.toy('cyl', (0, 0, 0.15), 0.08, 0.5, 'Toy', BRASS, seg=8, fin=GOLD); m.toy('ring', (0, 0, 0.42), 0.32, 0.055, 'Toy', '#c8352c', seg=20, fin=PLASTIC); [m.toy('box', (0, 0, 0.42), (0.6, 0.05, 0.05), 'Toy', '#c8352c', rot=(0, 0, a), fin=PLASTIC) for a in (0, 60, 120)]
    # Wires stapled along the studs and slung between them.
    for i, (col, x, z) in enumerate((('#c8352c', 51.0, 8.6), ('#d8d4ca', 51.0, 8.35), ('#1c1c20', 53.0, 8.9), ('#3a6ab0', 53.0, 7.9), ('#d8a030', 51.0, 9.0))):
        pts = []
        for a, b in zip((6.8, *STUDS), (*STUDS, 36.6)):
            for t in np.linspace(0, 1, 7)[:-1]: pts.append((x, a + (b - a) * t, z - 0.5 * 4 * t * (1 - t) * (0.5 + 0.2 * i)))
        for k, p in enumerate(pts):
            g = near(p, 0.05)
            if g < 0.6: x_, y_, z_ = p; pts[k] = (x_ + (-1 if x_ < 52 else 1) * 0.0, y_, z_ + (0.62 - g))
        m.toy('tube', pts, 0.055, 'Toy', col, seg=6, fin=RUBBER, caps=False)
    for y in (13.0, 19.6, 30.6):  # sockets seen from behind
        c = (53.25, y, 3.2 if y != 19.6 else 2.2)
        if near(c) > 1.2: m.toy('box', c, (0.6, 1.1, 1.3), 'Toy', '#5f6f86', bevel=0.06, fin=IRON); m.toy('tube', [(53.0, y, c[2] + 0.6), (52.95, y + 0.2, c[2] + 2.4), (53.0, y + 0.5, 7.6)], 0.055, 'Toy', '#d8d4ca', seg=6, fin=RUBBER)
    # Wadding, where someone ran out of it.
    for y0, y1, x, z0, z1 in ((29.4, 33.4, A + 0.35, 6.6, 10.8), (6.8, 9.0, B - 0.35, 6.6, 10.8)):
        for _ in range(34):
            p = Vector((x, r.uniform(y0, y1), r.uniform(z0, z1))); d = Vector((r.uniform(-0.3, 0.3), r.uniform(-1, 1), r.uniform(-1, 1))).normalized(); s = r.uniform(1.4, 2.2); k = int(r.integers(4)); u = Vector((1, 0, 0)) * r.uniform(-0.4, 0.4) + d.cross(Vector((1, 0, 0)))
            m.card(p - d * s / 2, d, u, (s, s), 'Fluff', shade('#e6a0a8', r.uniform(0.8, 1.1)), cell=((k % 2) * 0.5, (k // 2) * 0.5, (k % 2) * 0.5 + 0.5, (k // 2) * 0.5 + 0.5))


def mouse(m, r):
    """A mouse's front room, on the sill between two studs: bed, stove, armchair, and a tree made of a pine sprig."""
    t = lambda k, *a, f=PLASTIC, **q: m.toy(k, *a, fin=f, **q); y = 19.0; z = 0.3
    m.box((52.0, y, z + 0.02), (2.3, 4.6, 0.06), 'Weave', '#7a2f3a')
    m.label((52.0, y, z + 0.056), (1.1, 1.1), 'stamp', rot=(-90, 0, 90))
    with m.inside(at((51.35, 20.9, z), (0, 0, 90))):  # a matchbox for a bed
        t('box', (0, 0, 0.18), (1.5, 0.85, 0.3), 'Toy', '#c9a26a', bevel=0.02, f=MATT); m.label((0, -0.432, 0.18), (1.48, 0.28), 'match'); m.box((0.1, 0, 0.38), (1.2, 0.78, 0.16), 'Weave', '#3f6f9a', bevel=0.07, seg=3); t('ball', (-0.58, 0, 0.42), (0.17, 0.34, 0.11), 'Toy', '#f4f1ea', seg=12, f=MATT)
    with m.inside(at((52.75, 17.2, z))):  # a thimble for a stove
        t('lathe', [(0.36, 0), (0.33, 0.2), (0.27, 0.62), (0.2, 0.72), (0, 0.74)], 'Toy', SILVER, seg=20, f=STEEL); m.box((-0.29, 0, 0.27), (0.12, 0.26, 0.22), 'Glow', '#ff8a2a', alpha=0.25); t('tube', [(0, 0, 0.7), (0, 0, 1.6), (0.3, 0, 1.9)], 0.07, 'Toy', '#5a5a60', seg=8, f=IRON); m.lamp((-0.6, 0, 0.5), 2.2, 0.1, '#ff8a3a', 1)
    with m.inside(at((51.3, 18.2, z), (0, 0, 60))): m.box((0, 0, 0.26), (0.8, 0.7, 0.3), 'Weave', '#8a9a3f', bevel=0.10, seg=3); m.box((0, 0.3, 0.6), (0.8, 0.2, 0.8), 'Weave', '#8a9a3f', bevel=0.09, seg=3); [m.box((s * 0.42, -0.02, 0.42), (0.18, 0.7, 0.4), 'Weave', '#7a8a35', bevel=0.08, seg=3) for s in (-1, 1)]
    t('cyl', (51.9, 17.8, z + 0.36), 0.36, 0.07, 'Toy', '#c8352c', seg=20); [t('cyl', (51.9 + a, 17.8 + b, z + 0.36), 0.045, 0.09, 'Toy', '#3a1512', seg=6) for a in (-0.09, 0.09) for b in (-0.09, 0.09)]; t('cyl', (51.9, 17.8, z + 0.16), 0.13, 0.34, 'Toy', '#d8b077', seg=10)  # a button on a reel
    t('slab', [(0, 0), (0.44, 0), (0.44, 0.0), (0.2, 0.36)], 0.24, 'Toy', '#e8b83a', at((51.75, 17.7, z + 0.42)), f=SATIN)
    x, q = 52.9, 20.7  # their own tree
    for i in range(26): a = i * 2.4; h = 0.25 + i * 0.055; d = Vector((math.cos(a), math.sin(a), 0.35)); m.card((x, q, z + h), d, d.cross(Vector((-d.y, d.x, 0))), (0.62 * (1.15 - i / 26), 0.3), 'Twig', '#ffffff')
    t('tube', [(x, q, z), (x, q, z + 1.7)], 0.035, 'Toy', '#5a3a20', seg=5, f=MATT); t('ball', (x, q, z + 1.75), 0.09, 'Toy', BRASS, seg=8, f=GOLD); [m.bulb((x + math.cos(i * 2.4) * (0.5 - i * 0.04), q + math.sin(i * 2.4) * (0.5 - i * 0.04), z + 0.35 + i * 0.14), FAIRY[i % 5], 0.035, 1 + i % 3, cap=False) for i in range(9)]
    for i, w in enumerate(('nest', 'nest2', 'cheese')): m.toy('box', (A + 0.19, 17.5 + i * 1.5, 2.1), (0.03, 0.9, 0.9), 'Toy', '#7a4a28', fin=SATIN); m.label((A + 0.21, 17.5 + i * 1.5, 2.1), (0.8, 0.8), w, rot=(0, 0, 90))
    string(m, [(A + 0.24, 16.4, 3.0), (A + 0.24, 18.0, 3.0), (A + 0.24, 19.8, 3.0), (A + 0.24, 21.6, 3.0)], 0.4, 0.04, sag=0.25); m.lamp((52.0, 19.4, 2.1), 6, 0.2, '#ffb060')
    who(m, (52.15, 18.75, z), 80)


def who(m, c, deg):
    """The mouse, who waves as they fly over, with a paper hat on."""
    with m.inside(at(c, (0, 0, deg), 1.15)):
        g, p = '#9a8f88', '#e0a0a0'; t = lambda k, *a, f=PLASTIC, **q: m.toy(k, *a, fin=f, **q)
        m.blob([((0, 0, 0.36), (0.24, 0.22, 0.34)), ((0, -0.04, 0.80), (0.19, 0.19, 0.18)), ((0, -0.20, 0.76), (0.09, 0.14, 0.08)), ((0.16, -0.05, 0.52), (0.40, -0.12, 0.95), 0.06, 0.045), ((-0.16, -0.05, 0.52), (-0.24, -0.24, 0.38), 0.06, 0.045), ((0.12, -0.12, 0.05), (0.08, 0.16, 0.05)), ((-0.12, -0.12, 0.05), (0.08, 0.16, 0.05))], 'Weave', g, voxel=0.035, smooth=4, faces=900)
        for s in (-1, 1): t('ball', (s * 0.2, 0.02, 0.98), (0.16, 0.05, 0.16), 'Toy', g, seg=12, f=MATT); t('ball', (s * 0.2, -0.025, 0.98), (0.11, 0.03, 0.11), 'Toy', p, seg=10, f=MATT); t('ball', (s * 0.08, -0.2, 0.86), 0.032, 'Toy', '#101010', seg=8, f=CHINA)
        t('ball', (0, -0.34, 0.78), 0.04, 'Toy', p, seg=8, f=SATIN); t('tube', [(0, 0.2, 0.08), (0.3, 0.5, 0.05), (0.1, 0.8, 0.05), (0.4, 1.0, 0.08)], 0.028, 'Toy', p, seg=5, smooth_path=4, f=SATIN); t('cyl', (0, 0.0, 1.08), 0.15, 0.26, 'Toy', '#c8352c', r2=0.01, seg=10, f=MATT); t('ring', (0, -0.02, 0.62), 0.14, 0.045, 'Toy', '#1f5a34', seg=14, f=MATT)


def spider(m, c):
    x, y, z = c; m.toy('tube', [(x, y, z), (x, y, TOP - 0.4)], 0.008, 'Toy', '#d8d8dc', seg=3, fin=SATIN); m.toy('ball', c, (0.16, 0.2, 0.15), 'Toy', '#1c1614', seg=10, fin=SATIN); m.toy('ball', (x, y - 0.2, z - 0.03), 0.09, 'Toy', '#1c1614', seg=8, fin=SATIN)
    for s in (-1, 1):
        for i in range(4): a = -0.6 + i * 0.4; m.toy('tube', [(x, y - 0.12, z), (x + s * 0.3, y - 0.12 + a * 0.6, z + 0.2), (x + s * 0.42, y - 0.12 + a, z - 0.12)], 0.016, 'Toy', '#1c1614', seg=4, fin=SATIN)
