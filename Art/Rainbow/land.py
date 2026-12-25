"""Everything of the course that never moves, built round the numbers in course.json: one model, in the course's own space."""
from base import *

BY = {}
for s in SOLIDS:
    BY.setdefault(s['name'], []).append(s)


def spot(s):
    """Middle x, z, the height of the top, and its size along x and z."""
    return s['at'][0], s['at'][2], s['at'][1] + s['half'][1], s['half'][0] * 2, s['half'][2] * 2


def lantern(m, p, high=1.5, col=WOOD_DARK):
    x, y, z = p
    square(m, (x, y - 0.1, z), (x, y + high, z), 0.11, 0.11, col)
    square(m, (x, y + high - 0.12, z), (x + (0.34 if x < 0 else -0.34), y + high - 0.02, z), 0.07, 0.07, col)
    lx = x + (0.3 if x < 0 else -0.3)
    m.cyl(G(lx, y + high - 0.24, z), 0.075, 0.17, 'Glow', '#ffd884', seg=8)
    for h in (0.14, 0.34):
        m.cyl(G(lx, y + high - h, z), 0.1, 0.035, 'Iron', IRON, seg=8)


def fence(m, a, b, n, high=0.62):
    """Two rails on posts along an edge. a, b in the game's axes."""
    a, b = Vector(a), Vector(b)
    for i in range(n + 1):
        p = a.lerp(b, i / n)
        square(m, p - Vector((0, 0.15, 0)), p + Vector((0.03 * rough(p, 1, 3), high + 0.06 * rough(p, 0.5, 2), 0)), 0.1, 0.1, mix(WOOD, WOOD_DARK, 0.4 + 0.4 * rough(p, 0.6, 1)))
    for h in (0.26, 0.5):
        square(m, a + Vector((0, h, 0)), b + Vector((0, h + 0.03, 0)), 0.05, 0.09, mix(WOOD, WOOD_LIGHT, 0.3))


def toadstools(m, p, n, seed, size=1.0):
    rnd = np.random.RandomState(seed)
    for i in range(n):
        a, r = rnd.uniform(0, 6.28), rnd.uniform(0.05, 0.28) * size
        x, z, s = p[0] + math.cos(a) * r, p[2] + math.sin(a) * r, size * rnd.uniform(0.5, 1.0)
        m.lathe([(0.02 * s, 0), (0.026 * s, 0.05 * s), (0.02 * s, 0.13 * s)], 'Paint', CREAM, G(x, p[1], z), seg=7)
        m.lathe([(0.02 * s, 0.10 * s), (0.085 * s, 0.11 * s), (0.075 * s, 0.155 * s), (0.04 * s, 0.185 * s), (0, 0.195 * s)], 'Paint', RED if i % 3 else '#e79a3c', G(x, p[1], z), seg=10, smooth=70)


def start(m):
    x, z, top, w, d = spot(BY['Start'][0])
    m.part = 'Start'
    island(m, x, z, top, w, d, seed=1, keel=4.6, path=0.95)
    scatter(m, x, z, top, w, d, 1, 60, 22, keep=1.15)
    # A gate over the way, with bunting.
    for s in (-1, 1):
        square(m, (s * 2.5, -0.2, 3.4), (s * 2.42, 3.3, 3.4), 0.24, 0.24, WOOD, bevel=0.03)
        square(m, (s * 2.45, 2.35, 3.4), (s * 1.75, 3.2, 3.4), 0.13, 0.13, WOOD_DARK)
        for h, r in ((0.12, 0.34), (0.3, 0.28)):
            boulder(m, (s * 2.52, h, 3.42), (r, 0.18, r), 5 + s)
    square(m, (-2.95, 3.32, 3.4), (2.95, 3.32, 3.4), 0.26, 0.2, WOOD, bevel=0.03)
    m.box(G(0, 3.78, 3.3), (2.5, 0.1, 0.62), 'Wood', WOOD_LIGHT, bevel=0.03, seg=1)
    m.text("RAINBOW'S END", G(0, 3.78, 3.24), 0.27, 'Paint', '#7a2f22', deep=0.02, rot=(90, 0, 180))
    for s in (-0.95, 0.95):
        rope(m, (s, 3.4, 3.33), (s, 3.6, 3.33), r=0.02)
    cols = ('#d8432f', '#f0a030', '#f5d948', '#58a846', '#3f7fd0', '#7a51b0')
    for k in range(13):
        t = (k + 0.5) / 13
        px, py = -2.42 + 4.84 * t, 3.12 - 0.42 * 4 * t * (1 - t)
        m.mesh([G(px - 0.13, py, 3.28), G(px + 0.13, py, 3.28), G(px, py - 0.3, 3.26)], [(0, 1, 2)], 'Leaf', cols[k % 6], smooth=0, loose=lambda q, y=py: (y - q.z) * 0.9)
    rope(m, (-2.42, 3.14, 3.28), (2.42, 3.14, 3.28), 0.42, 0.015, n=14)
    # Where the gold comes from.
    for cx, cz, h in ((-2.45, -2.9, 0.62), (-2.35, -2.05, 0.5), (2.5, -3.2, 0.62)):
        m.box(G(cx, h / 2, cz), (0.7, 0.7, h), 'Wood', WOOD, bevel=0.02, seg=1, rot=(0, 0, cz * 40))
        for k in (0.12, 0.88):
            m.box(G(cx, h * k, cz), (0.74, 0.74, 0.07), 'Iron', IRON, bevel=0.01, seg=1, rot=(0, 0, cz * 40))
    m.lathe([(0, 0), (0.3, 0.0), (0.36, 0.16), (0.34, 0.36), (0.2, 0.52), (0.14, 0.58), (0.2, 0.68), (0.23, 0.72)], 'Burlap', '#c39a63', G(2.35, 0, -2.4), seg=18, wave=lambda a, t: 1 + 0.05 * math.sin(a * 5 + t * 4))
    m.ring(G(2.35, 0.57, -2.4), 0.15, 0.022, 'Cloth', ROPE, seg=14, sides=6)
    rnd = np.random.RandomState(3)
    for k in range(26):
        a, r = rnd.uniform(0, 6.28), abs(rnd.normal(0, 0.28))
        m.cyl(G(2.0 + math.cos(a) * r, 0.02 + 0.1 * max(0, 0.3 - r) / 0.3 * rnd.uniform(0, 2), -1.75 + math.sin(a) * r), 0.062, 0.016, 'Gold', GOLD, seg=12, rot=(rnd.uniform(-25, 25), rnd.uniform(-25, 25), 0))
    fence(m, (-3.0, 0, -4.4), (3.0, 0, -4.4), 6)
    fence(m, (-3.05, 0, -4.2), (-3.05, 0, -0.6), 4)
    fence(m, (3.05, 0, -4.2), (3.05, 0, -0.6), 4)
    toadstools(m, (-2.6, 0, 6.6), 6, 1); toadstools(m, (2.5, 0, 1.2), 5, 2)
    boulder(m, (2.6, 0.1, 7.2), (0.5, 0.4, 0.45), 4); boulder(m, (-2.7, 0.05, 1.8), (0.4, 0.3, 0.5), 9)


def islets(m):
    seeds = (11, 12, 13, 14, 15, 16, 17)
    for i, s in enumerate(BY['Islet']):
        x, z, top, w, d = spot(s)
        m.part = f'Islet{i}'
        island(m, x, z, top, w, d, seed=seeds[i], keel=(3.0, 3.4, 5.2, 3.6, 3.2, 3.4, 4.6)[i], path=0.85)
        scatter(m, x, z, top, w, d, seeds[i], 34, 12, keep=1.05)
        side = -1 if i % 2 else 1
        lantern(m, (side * (w / 2 - 0.35), top, z - d / 2 + 0.7))
        boulder(m, (-side * (w / 2 - 0.45), top + 0.02, z + d / 2 - 0.8), (0.42, 0.34, 0.4), seeds[i])
        toadstools(m, (-side * (w / 2 - 0.5), top, z - 0.3), 5, seeds[i])


def bridge(m):
    s = BY['Bridge'][0]
    x, z, top, w, d = spot(s)
    m.part = 'Bridge'
    n = int(d / 0.42)
    for i in range(n):
        c = z - d / 2 + d * (i + 0.5) / n
        plank(m, (0.05 * rough((i, 0, 0), 0.7, 1), top - 0.05, c), (w + 0.1 + 0.16 * rough((i, 5, 0), 0.7, 2), 0.1, d / n - 0.03), i, WOOD, turn=(0.8 * rough((i, 9, 0), 0.7, 3), 0, 1.6 * rough((i, 7, 0), 0.7, 3)))
    for sx in (-1.35, 0, 1.35):
        square(m, (sx, top - 0.2, z - d / 2 - 0.2), (sx, top - 0.2, z + d / 2 + 0.2), 0.16, 0.18, WOOD_DARK)
    for sx in (-1, 1):
        for k in range(5):
            c = z - d / 2 + d * k / 4
            square(m, (sx * 2.02, top - 0.35, c), (sx * 2.06, top + 0.98, c), 0.13, 0.13, WOOD_DARK)
            if k:
                for h, sag in ((0.9, 0.16), (0.48, 0.12)):
                    rope(m, (sx * 2.05, top + h, c - d / 4), (sx * 2.05, top + h, c), sag, 0.032)
    # What the hammers hang from: rocks that float over the bridge, out of the way of the view.
    for i, h in enumerate(BY['Hammer']):
        hz, hy = h['at'][2], h['at'][1]
        island(m, 0, hz, hy + 1.35, 2.9, 2.7, seed=101 + i, keel=0.75, path=0, corner=1.2)
        scatter(m, 0, hz, hy + 1.35, 2.9, 2.7, 101 + i, 14, 4, keep=0)
        for off in (-0.42, 0.42):
            square(m, (0, hy + 0.75, hz + off), (0, hy - 0.16, hz + off), 0.34, 0.12, IRON, 'Iron')
        beam(m, (0, hy, hz - 0.62), (0, hy, hz + 0.62), 0.11, IRON, 12, 'Iron')


def cliff(m):
    s = BY['Cliff'][0]
    x, z, top, w, d = spot(s)
    c = COURSE['climbs'][0]
    m.part = 'Cliff'
    bare = c['bare']

    def inside(p, grow=0.0):
        gx, gy = -p.x, p.z
        return any(b[0] - grow < gx < b[0] + b[2] + grow and b[1] - grow < gy < b[1] + b[3] + grow for b in bare)

    def wear(p, col):
        # The bare places are pale and polished: nothing to hold on to.
        if -p.y > c['z'] + 0.5:
            return col
        gx, gy = -p.x, p.z
        k = max(min(min(gx - b[0], b[0] + b[2] - gx, gy - b[1], b[1] + b[3] - gy) for b in [b]) for b in bare)
        return mix(col, mix('#e3d3bb', '#cdbba6', 0.5 + 0.5 * rough(p, 0.6, 5)), (k + 0.12) * 5)
    island(m, x, z, top, w, d, seed=21, keel=6.5, path=0.95, wall=10.4, corner=0.55, wear=wear)
    scatter(m, x, z, top, w, d, 21, 60, 20, keep=1.15)
    # Ivy wherever there is something to hold on to.
    rnd = np.random.RandomState(7)
    m.part = 'Ivy'
    face = c['z'] - 0.03
    shape = [(0, 0), (0.42, 0.10), (0.62, 0.48), (0.30, 0.52), (0, 1.0), (-0.30, 0.52), (-0.62, 0.48), (-0.42, 0.10)]
    verts, faces, tone = [], [], []
    for _ in range(2300):
        gx, gy = rnd.uniform(c['left'] - 0.55, c['right'] + 0.55), rnd.uniform(c['bottom'] - 0.1, c['top'] + 0.12)
        if inside(Vector((-gx, 0, gy)), 0.03):
            continue
        out = max(abs(gx) - 2.3, 0)
        if rnd.uniform() < out * 1.1 or rough((gx, gy, 0), 0.8, 8) < -0.32:
            continue
        size, spin, up, deep = rnd.uniform(0.15, 0.27), rnd.uniform(-0.8, 0.8), rnd.uniform(0.25, 0.9), rnd.uniform(0.02, 0.12)
        base = Vector((gx, gy, face - deep))
        k = len(verts)
        ca, sa = math.cos(spin + math.pi), math.sin(spin + math.pi)
        for a, b in shape:
            q = Vector((a * ca - b * sa, (a * sa + b * ca), 0)) * size
            q.z = -math.sin(up) * abs(b) * size + 0.12 * abs(a) * size
            verts.append(G(*(base + q)))
        faces.append(tuple(range(k, k + len(shape))))
        tone.append(rnd.uniform())
    m.mesh(verts, faces, 'Leaf', lambda p: mix('#2f6b34', '#79b548', 0.5 + 0.55 * rough(p, 0.35, 4)), smooth=0, loose=0.12)
    for i in range(26):
        gx, gy = rnd.uniform(-2.5, 2.5), c['bottom'] - 0.1
        path = []
        while gy < c['top'] - 0.1:
            p = Vector((-gx, 0, gy))
            if inside(p, 0.08):
                break
            path.append(G(gx, gy, face - 0.02 - 0.02 * rnd.uniform()))
            gy += 0.35; gx += rnd.uniform(-0.16, 0.16)
        if len(path) > 2:
            m.tube(path, [0.035 * (1 - 0.6 * k / len(path)) for k in range(len(path))], 'Wood', '#5d4a2c', seg=5)
    # The branch the acorns come from.
    m.part = 'Oak'
    for sx in (-1, 1):
        m.tube([G(sx * 3.9, 9.6, 72.6), G(sx * 3.7, 11.0, 72.2), G(sx * 3.2, 12.2, 71.2), G(sx * 2.3, 12.75, 70.1), G(sx * 1.2, 12.9, 69.3)], [0.34, 0.27, 0.2, 0.14, 0.05], 'Wood', '#6e5138', seg=9, smooth_path=3)
        rnd = np.random.RandomState(12 + sx)
        lumps = [(sx * 3.6, 13.3, 72.0, 1.15), (sx * 2.5, 13.9, 70.9, 1.1), (sx * 1.5, 13.4, 69.8, 0.8), (sx * 4.5, 12.7, 71.4, 0.85), (sx * 3.2, 13.6, 70.0, 0.75), (sx * 4.3, 13.5, 72.9, 0.8)]
        foliage(m, lumps, 5 + sx, '#3f7d33', '#8fbf45')
    m.part = 'Cliff'
    lantern(m, (-2.75, top, 72.0)); lantern(m, (2.75, top, 81.6))
    boulder(m, (2.6, top, 74.6), (0.55, 0.5, 0.6), 31); toadstools(m, (-2.6, top, 76.5), 7, 32)
    fence(m, (-3.05, top, 75.0), (-3.05, top, 82.8), 7); fence(m, (3.05, top, 76.2), (3.05, top, 80.6), 4)
    m.box(G(2.3, top + 0.95, 82.6), (0.9, 0.06, 0.36), 'Wood', WOOD_LIGHT, bevel=0.02, seg=1, rot=(0, 0, 12))
    square(m, (2.3, top - 0.1, 82.65), (2.3, top + 1.25, 82.65), 0.09, 0.09, WOOD_DARK)


def foliage(m, lumps, seed, dark, light, size=0.2, many=95, part=None):
    """Leaves on balls: (x, y, z, radius) in the game's axes, dark inside."""
    rnd = np.random.RandomState(seed)
    for x, y, z, r in lumps:
        bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=2, radius=r * 0.86)
        for v in bm.verts:
            v.co *= 1 + 0.18 * rough(v.co + Vector((x, z, y)), 0.6, seed)
        m.add(bm, 'Grass', lambda p: mix(dark, light, (p.z - y) / r * 0.42 + 0.22), Matrix.Translation(G(x, y, z)), smooth=70, part=part)
    verts, faces = [], []
    for x, y, z, r in lumps:
        for _ in range(int(many * r * r)):
            d = Vector(rnd.normal(size=3)).normalized()
            if d.y < -0.55:
                continue
            o = Vector((x, y, z)) + d * r * rnd.uniform(0.82, 1.06)
            side = d.cross(Vector(rnd.normal(size=3))).normalized()
            tip = (d * 0.55 + side.cross(d) * 0.8 + Vector((0, 0.15, 0))).normalized()
            s = size * rnd.uniform(0.7, 1.3)
            k = len(verts)
            verts += [G(*(o + q)) for q in (Vector((0, 0, 0)), (side * 0.32 + tip * 0.45) * s, tip * s, (-side * 0.32 + tip * 0.45) * s)]
            faces.append((k, k + 1, k + 2, k + 3))
    lo, hi = min(l[1] - l[3] for l in lumps), max(l[1] + l[3] for l in lumps)
    m.mesh(verts, faces, 'Leaf', lambda p: mix(dark, light, 0.15 + (p.z - lo) / (hi - lo) * 0.75 + 0.3 * rough(p, 0.3, seed)), smooth=0, loose=0.35, part=part)


def mill(m):
    """What holds the wheel up: a rock far down, and a trestle on either side."""
    hub = (0, 12.2, 91.2)
    m.part = 'Mill'
    island(m, 0, 91.2, 5.2, 7.2, 6.4, seed=41, keel=5.0, path=0, corner=2.4)
    scatter(m, 0, 91.2, 5.2, 7.2, 6.4, 41, 40, 14, keep=0)
    for sx in (-1, 1):
        for dz in (-2.2, 2.2):
            square(m, (sx * 2.75, 5.0, 91.2 + dz), (sx * 2.35, 12.45, 91.2 + dz * 0.06), 0.3, 0.3, WOOD, bevel=0.04)
        square(m, (sx * 2.62, 8.0, 91.2 - 1.55), (sx * 2.62, 8.0, 91.2 + 1.55), 0.2, 0.2, WOOD_DARK)
        m.cyl(G(sx * 2.38, 12.2, 91.2), 0.42, 0.3, 'Iron', IRON, rot=(0, 90, 0), seg=18, bevel=0.03)
    foliage(m, [(2.9, 5.9, 93.2, 0.7), (3.3, 5.7, 92.4, 0.5), (-3.0, 5.8, 89.4, 0.65)], 43, '#3f7d33', '#8fbf45')


def rests(m):
    """What the seesaws tip on, and what the mushrooms grow from."""
    for i, s in enumerate(BY['Seesaw']):
        x, y, z = s['at']
        m.part = f'Rest{i}'
        island(m, x, z, y - 1.55, 2.9, 2.6, seed=51 + i, keel=2.2, path=0, corner=1.1)
        scatter(m, x, z, y - 1.55, 2.9, 2.6, 51 + i, 12, 6, keep=0)
        for sx in (-1, 1):
            for dz in (-0.7, 0.7):
                square(m, (sx * 0.95, y - 1.7, z + dz), (sx * 0.95, y - 0.02, z), 0.17, 0.17, WOOD_DARK)
        beam(m, (-1.2, y - 0.16, z), (1.2, y - 0.16, z), 0.1, IRON, 12, 'Iron')
    for i, s in enumerate(BY['Mushroom']):
        x, y, z = s['at']
        m.part = f'Root{i}'
        island(m, x, z, y - 3.3, 2.6, 2.6, seed=61 + i, keel=2.0, path=0, corner=1.25)
        scatter(m, x, z, y - 3.3, 2.6, 2.6, 61 + i, 14, 5, keep=0)
        toadstools(m, (x + 0.6, y - 3.3, z - 0.7), 6, 61 + i, 1.7)


def ridge(m):
    s = BY['Ridge'][0]
    x, z, top, w, d = spot(s)
    m.part = 'Ridge'
    island(m, x, z, top, w, d, seed=71, keel=3.4, path=0.42, corner=0.4)
    rnd = np.random.RandomState(71)
    for i in range(60):
        tuft(m, (rnd.choice((-1, 1)) * rnd.uniform(0.62, 0.95), top - 0.02, z + rnd.uniform(-6.8, 6.8)), rnd.uniform(0.7, 1.2), 7100 + i)
    for i in range(7):
        boulder(m, (rnd.choice((-1, 1)) * rnd.uniform(1.0, 1.25), top - rnd.uniform(0.25, 0.6), z + rnd.uniform(-6.5, 6.5)), rnd.uniform(0.3, 0.55), 72 + i)


def beanstalk(m):
    """It grows straight up here: RainSolid.shader makes it sway."""
    c = COURSE['climbs'][1]
    m.part = 'Stalk'
    z0, bottom, top = c['z'] + 0.62, c['bottom'], c['top']
    greens = ('#5c9f3a', '#74b445', '#4c8a34')
    up = lambda n, h0, h1: [h0 + (h1 - h0) * k / n for k in range(n + 1)]
    for i in range(3):
        pts, rad = [], []
        for h in up(46, bottom - 0.6, top + 2.6):
            t = (h - bottom) / (top - bottom)
            a = h * 0.95 + i * 2.094
            r = 0.36 * (1 - 0.35 * max(0, t)) * (1 + 1.1 * max(0, 0.12 - t) * 4) * (1 - max(0, t - 1) * 2)
            pts.append(G(math.cos(a) * r, h, z0 + math.sin(a) * r * 0.75))
            rad.append(max(0.03, (0.27 - 0.09 * t) * (1 - max(0, t - 1) * 3.6)))
        m.tube(pts, rad, 'Skin', lambda p, g=greens[i]: mix(g, '#a9cf5a', 0.35 * rough(p, 0.5, 1) + 0.1), seg=9)
    rnd = np.random.RandomState(8)
    # Leaves to hold on to, left and right by turns, and runners that curl.
    shape = [(0, 0, 0), (0.16, 0.30, 0.10), (0.42, 0.46, 0.16), (0.74, 0.30, 0.10), (1.05, 0.0, -0.10), (0.74, -0.30, 0.10), (0.42, -0.46, 0.16), (0.16, -0.30, 0.10)]
    for k in range(26):
        h = bottom + 0.45 + k * 0.47
        side = 1 if k % 2 else -1
        size = rnd.uniform(1.0, 1.4) * (1 - 0.2 * (h - bottom) / 12)
        a, tip = rnd.uniform(0.1, 0.7), rnd.uniform(0.15, 0.6)
        ax = Vector((side * math.cos(a), tip, -math.sin(a) * 0.8)).normalized()      # out to the side, up, and a little towards whoever climbs
        az = Vector((0.1 * side, 0.62, 0.78)); az = (az - ax * az.dot(ax)).normalized()  # turned so that its face is seen
        up_ = ax.cross(az) * (1 if side > 0 else -1)
        o = Vector((side * 0.26, h, z0 - 0.3))
        verts = [G(*(o + ax * (u * size) + az * (v * size) + up_ * (w * size))) for u, v, w in shape] + [G(*(o + ax * (0.45 * size)))]
        m.mesh(verts, [(i, (i + 1) % 8, 8) for i in range(8)], 'Leaf', lambda p, o=o, s=size: mix('#9ad655', '#3f8b35', abs((Vector((-p.x, p.z, -p.y)) - o).length / s - 0.45) * 1.3 + 0.2 * rough(p, 0.3, 3)), smooth=60, loose=lambda p, o=o: 0.4 * abs(-p.x - o.x))
        if k % 4 == 1:
            pts = [G(o.x + side * (0.2 + 0.5 * t) + 0.12 * math.cos(t * 14) * t, h + 0.3 + 0.35 * t + 0.12 * math.sin(t * 14) * t, z0 - 0.4) for t in (j / 16 for j in range(17))]
            m.tube(pts, [0.03 * (1 - 0.7 * j / 16) for j in range(17)], 'Skin', '#8ac24c', seg=5)
    for i in range(9):  # roots
        a = i * 0.7
        m.tube([G(math.cos(a) * 0.4, bottom + 0.5, z0 - 0.1 + math.sin(a) * 0.4), G(math.cos(a) * 0.8, bottom + 0.06, z0 - 0.15 + math.sin(a) * 0.6), G(math.cos(a) * 1.25, bottom - 0.15, z0 - 0.3 + math.sin(a) * 0.8)], [0.18, 0.12, 0.04], 'Skin', '#5c9f3a', seg=7, smooth_path=3)


def heaven(m):
    s = BY['Cloud'][0]
    x, z, top, w, d = spot(s)
    m.part = 'Cloud'
    rnd = np.random.RandomState(5)
    balls = []
    for k in range(46):
        a, b = rnd.uniform(-1, 1), rnd.uniform(-1, 1)
        r = rnd.uniform(0.8, 1.35)
        balls.append((x + a * (w / 2 - 0.55), top - 0.55 * r - rnd.uniform(0, 0.35), z + b * (d / 2 - 0.55), r))
    for k in range(26):  # puffs along the rim, beside the way
        t = rnd.uniform(-1, 1); sx = rnd.choice((-1, 1))
        r = rnd.uniform(0.45, 0.8)
        balls.append((x + sx * (w / 2 + 0.35), top - 0.2 * r - 0.25, z + t * (d / 2 - 0.2), r))
    for k in range(16):
        r = rnd.uniform(0.9, 1.6)
        balls.append((x + rnd.uniform(-1.6, 1.6), top - 2.1 - rnd.uniform(0, 1.1), z + rnd.uniform(-3, 3), r))
    # Level where there is something to stand on.
    cloud(m, balls, 0.17, flat=top, faces=7000)


def bow(m):
    """The rainbow: a ribbon along the links. u: across it, v: metres along."""
    links = BY['Bow']
    pts = []
    for s in links:
        q = s['turn']
        a = 2 * math.atan2(q[0], q[3])
        dy, dz = -math.sin(a), math.cos(a)
        mid = Vector(s['at']) + Vector((0, math.cos(a) * 0.15, math.sin(a) * 0.15))
        step = s['half'][2] - 0.02
        if not pts:
            pts.append(mid - Vector((0, dy, dz)) * step)
        pts.append(mid + Vector((0, dy, dz)) * step)
    # It rises out of the cloud and goes down into the grass.
    pts = [pts[0] - Vector((0, 0.9, 1.5)), pts[0] - Vector((0, 0.35, 0.8))] + pts + [pts[-1] + Vector((0, -0.45, 1.2)), pts[-1] + Vector((0, -1.6, 2.4))]
    m.part = 'Bow'
    bands = 28
    bm = bmesh.new()
    lay = bm.loops.layers.uv.new('uv')
    half = links[0]['half'][0] + 0.12
    grid, along = [], 0
    for i, p in enumerate(pts):
        if i:
            along += (pts[i] - pts[i - 1]).length
        d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        up = Vector((0, d.z, -d.y))
        row = []
        for thick in (0.0, -0.3):
            for k in range(bands + 1):
                u = k / bands
                row.append((bm.verts.new(G(*(p + Vector((-half + 2 * half * u, 0, 0)) + up * (thick * (1 - 0.0 * u))))), u, along))
        grid.append(row)
    w = bands + 1

    def quad(*c):
        f = bm.faces.new([v[0] for v in c])
        for l, v in zip(f.loops, c):
            l[lay].uv = (v[1], v[2])
    for a, b in zip(grid, grid[1:]):
        for k in range(bands):
            quad(a[k], a[k + 1], b[k + 1], b[k])
            quad(a[w + k], b[w + k], b[w + k + 1], a[w + k + 1])
        quad(a[0], b[0], b[w], a[w]); quad(a[w + bands], b[w + bands], b[bands], a[bands])
    m.add(bm, 'Bow', (1, 1, 1), smooth=50, uv='own')
    m.part = 'Puffs'
    for i, s in enumerate(BY['Puff']):
        x, y, z = s['at']
        r = s['half'][0]
        rnd = np.random.RandomState(80 + i)
        balls = [(x, y, z, r * 0.92)] + [(x + math.cos(a) * r * 0.62, y - 0.12 + 0.1 * rnd.uniform(), z + math.sin(a) * r * 0.62, r * rnd.uniform(0.42, 0.55)) for a in (k * 1.05 for k in range(6))]
        cloud(m, balls, 0.075, faces=1500)


def end(m):
    s = BY['End'][0]
    x, z, top, w, d = spot(s)
    px, py, pz = COURSE['pot']
    m.part = 'End'
    island(m, x, z, top, w, d, seed=91, keel=7.5, path=0.9, corner=2.0)
    scatter(m, x, z, top, w, d, 91, 90, 46, keep=1.2)
    # A ring of old stones round the pot, and gold that others have lost.
    for k in range(7):
        a = math.radians(-20 + k * 220 / 6)
        sx, sz = px + math.cos(a) * 2.95, pz + math.sin(a) * 2.75
        h = 1.7 + 0.5 * rough((k, 0, 0), 0.7, 9)
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=3, use_grid_fill=True)
        for v in bm.verts:
            v.co = Vector((v.co.x * (0.62 - 0.12 * v.co.z), v.co.y * 0.36, v.co.z * h)) * (1 + 0.10 * rough(v.co * 1.0, 0.45, k))
        m.add(bm, 'Rock', lambda q, k=k: mix(mix(ROCK_DARK, ROCK_LIGHT, 0.6 + 0.6 * rough(q, 0.5, k)), '#7a8a58', (rough(q, 0.5, k + 3) - 0.05) * 1.4), at(G(sx, top + h * 0.42, sz), (4 * rough((k, 2, 0), 0.7, 1), 5 * rough((k, 4, 0), 0.7, 1), -math.degrees(a) + 90)), smooth=28)
    rnd = np.random.RandomState(92)
    for k in range(70):
        a, r = rnd.uniform(0, 6.28), 1.45 + abs(rnd.normal(0, 0.45))
        m.cyl(G(px + math.cos(a) * r, top + 0.03, pz + math.sin(a) * r), 0.062, 0.016, 'Gold', GOLD, seg=10, rot=(rnd.uniform(-20, 20), rnd.uniform(-20, 20), 0))
    for k in range(22):  # a fairy ring
        a = 2 * math.pi * k / 22
        if abs(math.cos(a)) > 0.35 or math.sin(a) > 0:
            toadstools(m, (px + math.cos(a) * 2.25, top, pz + math.sin(a) * 2.2), 2, 930 + k, 1.2)
    lantern(m, (-2.9, top, z - 4.6)); lantern(m, (2.9, top, z - 4.6))
    boulder(m, (-2.9, top, z - 1.2), (0.5, 0.42, 0.6), 95)


def Course():
    m = Piece('Course')
    for part in (start, islets, bridge, cliff, mill, rests, ridge, beanstalk, heaven, bow, end):
        part(m)
    return m.bake()
