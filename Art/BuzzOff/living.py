"""The living room: its shell and what stands about in it, the presents and the toy railway, the paper mountain, the rug, and the couch."""
from base import *
from stored import stored

W, D, H = 50.0, 40.0, 25.0     # x, y, z
WALL, WAINSCOT, WHITE, OAK, DARK = '#5d7a68', '#e9e2d2', '#efe9dc', '#a87a48', '#4a2c1a'
WRAPS = [f'Wrap{i}' for i in range(6)]
RIBBONS = ['#d9a441', '#1f5a34', '#e8e2d6', '#a81e22', '#d9a441', '#efe2c6']


def boards(m, x0, x1, y0, y1, wide, long, col, seed, z=0.0, mat='Grain', gap=0.025):
    r = np.random.default_rng(seed); y = y0
    while y < y1 - 0.05:
        w = min(wide, y1 - y); x = x0 - r.uniform(0, long)
        while x < x1:
            l = long * r.uniform(0.7, 1.25); a, b = max(x, x0), min(x + l, x1); x += l
            if b - a < 0.3: continue
            m.box(((a + b) / 2, y + w / 2, z - 0.1), (b - a - gap, w - gap, 0.2), mat, shade(col, r.uniform(0.78, 1.12)), bevel=0.02, seg=1)
        y += wide


def window(m, x0, x1, z0, z1, y=D):
    """A sash window in the north wall, with frost in its corners and curtains at its sides."""
    f = 0.35
    for x in (x0, x1): m.toy('box', (x, y - 0.1, (z0 + z1) / 2), (f, 0.7, z1 - z0 + f), 'Toy', WHITE, bevel=0.05, fin=SATIN)
    for z in (z0, z1): m.toy('box', ((x0 + x1) / 2, y - 0.1, z), (x1 - x0 + f, 0.7, f), 'Toy', WHITE, bevel=0.05, fin=SATIN)
    m.toy('box', ((x0 + x1) / 2, y - 0.55, z0 - 0.15), (x1 - x0 + 1.4, 1.3, 0.25), 'Toy', WHITE, bevel=0.08, fin=SATIN)
    for i in range(1, 4): x = x0 + (x1 - x0) * i / 4; m.toy('box', (x, y, (z0 + z1) / 2), (0.14, 0.25, z1 - z0), 'Toy', WHITE, bevel=0.03, fin=SATIN)
    for i in range(1, 5): z = z0 + (z1 - z0) * i / 5; m.toy('box', ((x0 + x1) / 2, y, z), (x1 - x0, 0.25, 0.14 if i != 3 else 0.3), 'Toy', WHITE, bevel=0.03, fin=SATIN)
    for i in range(4):  # snow in the corners of the panes
        for j in range(5):
            a, b = x0 + (x1 - x0) * i / 4 + 0.07, z0 + (z1 - z0) * j / 5 + 0.07; w = (x1 - x0) / 4 - 0.14
            m.toy('blob', [((a + w * t, y + 0.08, b + 0.03), (w * 0.16, 0.08, 0.10 + 0.22 * abs(t - 0.5) ** 1.5 * 2)) for t in (0.05, 0.28, 0.5, 0.72, 0.95)], 'Toy', '#eef4fb', voxel=0.05, smooth=3, faces=60, fin=MATT) if i in (0, 3) or j == 0 else None
    m.quad([(x0, y + 0.02, z0), (x1, y + 0.02, z0), (x1, y + 0.02, z1), (x0, y + 0.02, z1)], 'Glass', '#cfe2f2')
    for s, x in ((-1, x0 - 0.9), (1, x1 + 0.9)):
        fold = lambda u, v, x=x, s=s: (x + s * 0.2 + (u - 0.5) * (2.6 - 0.9 * math.sin(math.pi * min(1, v * 1.35)) ** 2) + 0.0, y - 0.95 + 0.24 * math.sin(u * 5 * 2 * math.pi) * (0.6 + 0.4 * v), z1 + 1.2 - v * (z1 + 1.0 - 0.15))
        m.cloth(fold, 40, 14, 'Weave', '#7a1f28', thick=0.03, toward=(0, -1, 0))
        m.toy('ring', (x + s * 0.0, y - 0.95, z1 + 1.2 - 0.74 * (z1 + 1.0)), 0.95, 0.07, 'Toy', BRASS, fin=GOLD, rot=(8, 0, 0), seg=20)
    m.toy('cyl', ((x0 + x1) / 2, y - 0.95, z1 + 1.3), 0.13, x1 - x0 + 5.2, 'Toy', BRASS, rot=(0, 90, 0), seg=12, fin=GOLD)


def night(m, x0, x1, seed):
    """What there is to see outside: snow, dark firs, a neighbour's lit windows, the moon."""
    r = np.random.default_rng(seed); y = D + 14; glow = lambda *a, **k: m.quad(*a, 'Glow', alpha=0, **k)
    a, b = x0 - 14, x1 + 14; tone = ['#04060d', '#070b18', '#0b1226', '#101a34']
    for i in range(4): z0, z1 = 40 - i * 10, 30 - i * 10; m.quad([(a, y, z1 - 2), (b, y, z1 - 2), (b, y, z0 - 2), (a, y, z0 - 2)], 'Glow', tone[i], alpha=0)
    hill = lambda x, k: 3.5 + 2.2 * math.sin(x * 0.11 + k * 2) + 1.2 * math.sin(x * 0.27 + k)
    for k, (d, col) in enumerate(((13, '#141f38'), (9, '#1d2b4a'))):
        xs = np.linspace(a, b, 25)
        for p, q in zip(xs, xs[1:]): m.quad([(p, D + d, -4), (q, D + d, -4), (q, D + d, hill(q, k) - k), (p, D + d, hill(p, k) - k)], 'Glow', col, alpha=0)
        for _ in range(int((b - a) / 6)): x = r.uniform(a, b); h = r.uniform(3, 6) * (1 + 0.3 * k); z = hill(x, k) - k - 0.4; [m.quad([(x - h * 0.28 * (1 - t * 0.25), D + d - 0.1, z + h * t * 0.3), (x + h * 0.28 * (1 - t * 0.25), D + d - 0.1, z + h * t * 0.3), (x, D + d - 0.1, z + h * (t * 0.3 + 0.42)), (x, D + d - 0.1, z + h * (t * 0.3 + 0.42) - 0.01)], 'Glow', '#0a1420', alpha=0) for t in range(3)]
    c = (x0 + x1) / 2 - 8; z = hill(c, 1) - 1.4; m.quad([(c, D + 8.8, z), (c + 5, D + 8.8, z), (c + 5, D + 8.8, z + 3.2), (c, D + 8.8, z + 3.2)], 'Glow', '#0c1018', alpha=0); m.quad([(c - 0.5, D + 8.7, z + 3.1), (c + 5.5, D + 8.7, z + 3.1), (c + 3.6, D + 8.7, z + 5.2), (c + 1.4, D + 8.7, z + 5.2)], 'Glow', '#24345a', alpha=0)
    for i in range(3): m.quad([(c + 0.6 + i * 1.5, D + 8.6, z + 1.1), (c + 1.3 + i * 1.5, D + 8.6, z + 1.1), (c + 1.3 + i * 1.5, D + 8.6, z + 2.1), (c + 0.6 + i * 1.5, D + 8.6, z + 2.1)], 'Glow', '#ff9a3a', alpha=0)
    m.ball((c + 13, y - 0.6, 22), (1.5, 0.1, 1.5), 'Glow', '#e6eeff', seg=24, alpha=0)


def crossing(axis, value, s0, s1):
    """Where the course goes through a plane: (x, y, z), between s0 and s1."""
    s = np.arange(s0, s1, 0.02); p = np.array([tuple(spot(a)[0]) for a in s]); k = np.nonzero(np.diff(np.sign(p[:, axis] - value)))[0]
    return Vector(p[k[0]])


HOLE = crossing(0, 50.35, start('Crossing') + 25, start('Wall') + 4)   # where the plumber went through the east wall


def ragged(cx, cz, r, seed, n=22, rough=0.22):
    g = np.random.default_rng(seed)
    return [(cx + math.cos(a) * q, cz + math.sin(a) * q) for a, q in ((2 * math.pi * i / n, r * (1 + g.uniform(-rough, rough * 0.6))) for i in range(n))]


def torn(m, x0, x1, y0, y1, x, thick, hole, mat, col, **k):
    """An upright sheet across x, from (y0..y1) and z (x0..x1), with a torn hole in it: hole is a ring of (y, z)."""
    bm = bmesh.new(); n = len(hole); cy = sum(p[0] for p in hole) / n; cz = sum(p[1] for p in hole) / n
    rim = []
    for y, z in hole:
        dy, dz = y - cy, z - cz; t = min(((y1 - cy) / dy if dy > 0 else (y0 - cy) / dy) if abs(dy) > 1e-6 else 1e9, ((x1 - cz) / dz if dz > 0 else (x0 - cz) / dz) if abs(dz) > 1e-6 else 1e9)
        rim.append((cy + dy * t, cz + dz * t))
    # The corners have to be there too.
    ring = [(math.atan2(z - cz, y - cy), (y, z), h) for (y, z), h in zip(rim, hole)]
    for c in ((y0, x0), (y1, x0), (y1, x1), (y0, x1)): ring.append((math.atan2(c[1] - cz, c[0] - cy), c, None))
    ring.sort(key=lambda q: q[0]); f0, f1 = [], []
    inner = [q[2] for q in ring]
    for i, h in enumerate(inner):
        if h is None: inner[i] = next(inner[(i - j) % len(inner)] for j in range(1, len(inner)) if inner[(i - j) % len(inner)] is not None)
    for side in (-0.5, 0.5):
        o = [bm.verts.new((x + side * thick, *q[1])) for q in ring]; made = {}
        inn = [made.setdefault(h, None) or made.__setitem__(h, bm.verts.new((x + side * thick, *h))) or made[h] for h in inner]
        for i in range(len(ring)):
            j = (i + 1) % len(ring); q = [o[i], o[j], inn[j], inn[i]]; q = [v for a, v in enumerate(q) if v not in q[:a]]
            if len(q) > 2: bm.faces.new(q if side > 0 else q[::-1])
        f0.append(inn)
    for i in range(len(ring)):
        j = (i + 1) % len(ring)
        if f0[0][i] is not f0[0][j]: bm.faces.new((f0[0][i], f0[0][j], f0[1][j], f0[1][i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    m.add(bm, mat, col, None, smooth=1, **k)


def Room(m):
    m.part = 'Living'
    boards(m, 0, W, 0, D, 1.4, 14, OAK, 1)
    # Walls: panels below, damask above. West behind the chimney, south behind the couch and the clock, north with its windows, east with the hole.
    top = 9.0
    def wall(a, b, axis, at_, holes=()):
        m.panel(a, b, top, H, at_, 0.4, 'Damask', WALL, holes, axis)
        m.panel(a, b, 0, top, at_, 0.4, 'Toy', WAINSCOT, holes, axis, alpha=SATIN)
        s = 1 if at_ < 1 else -1
        for z, h, d in ((0.75, 1.5, 0.35), (top, 0.45, 0.45), (H - 0.35, 0.7, 0.7)):
            c, z_ = ((a + b) / 2, at_ + s * d / 2, z), (b - a, d, h)
            if axis == 'x': c, z_ = (c[1], c[0], c[2]), (z_[1], z_[0], z_[2])
            m.toy('box', c, z_, 'Toy', WHITE, bevel=0.1, fin=SATIN)
        n = max(1, int((b - a) / 5.2)); w = (b - a) / n
        for i in range(n):  # raised panels
            u = a + w * (i + 0.5)
            if any(h[0] - 1 < u < h[1] + 1 and h[2] < top for h in holes): continue
            c, z_ = (u, at_ + s * 0.24, 5.0), (w - 1.3, 0.12, 5.4)
            if axis == 'x': c, z_ = (c[1], c[0], c[2]), (z_[1], z_[0], z_[2])
            m.toy('box', c, z_, 'Toy', shade(WAINSCOT, 0.97), bevel=0.11, seg=1, fin=SATIN)
    wall(0, W, 'y', -0.2)
    wall(0, W, 'y', D + 0.2, [(9.5, 21, 8.5, 21), (27.5, 40.5, 6.0, 21)])
    wall(0, D, 'x', -0.2, [(16, 24, 0, 9)])
    window(m, 9.5, 21, 8.5, 21); window(m, 27.5, 40.5, 6.0, 21); night(m, 0, 50, 4)
    # The east wall is lath and plaster: see wall.py for its back.
    y, z = HOLE.y, HOLE.z
    m.panel(0, D, top, H, W + 0.2, 0.4, 'Damask', WALL, axis='x')
    m.panel(0, D, 0, top, W + 0.2, 0.4, 'Toy', WAINSCOT, [(y - 2.4, y + 2.4, z - 2.4, z + 2.4)], 'x', alpha=SATIN)
    torn(m, z - 2.4, z + 2.4, y - 2.4, y + 2.4, W + 0.2, 0.4, ragged(y, z, 1.62, 5), 'Toy', WAINSCOT, alpha=SATIN)
    for a, b in ((0, y - 2.6), (y + 2.6, D)): m.toy('box', (W - 0.17, (a + b) / 2, 0.75), (0.35, b - a, 1.5), 'Toy', WHITE, bevel=0.1, fin=SATIN)
    m.toy('box', (W - 0.17, y, 0.75), (0.35, 5.2, 1.5), 'Toy', WHITE, bevel=0.1, fin=SATIN)
    m.toy('box', (W - 0.22, D / 2, top), (0.45, D, 0.45), 'Toy', WHITE, bevel=0.1, fin=SATIN); m.toy('box', (W - 0.35, D / 2, H - 0.35), (0.7, D, 0.7), 'Toy', WHITE, bevel=0.1, fin=SATIN)
    r = np.random.default_rng(9)
    for i in range(46):  # what fell out of it, on the floor
        a, q = r.uniform(-1.4, 1.4), abs(r.normal(0, 1.5)); s = r.uniform(0.08, 0.42)
        m.box((W - 0.5 - q, y + a * 1.6, s * 0.3), (s, s * r.uniform(0.6, 1), s * 0.6), 'Plaster', '#dcd6ca', bevel=s * 0.12, seg=1, rot=tuple(r.uniform(-40, 40, 3)))
    # The ceiling, with the way out of the duct in it, over the tree.
    m.panel(0, W, 0, D, H + 0.3, 0.6, 'Plaster', '#e6e0d4', [GRILLE], 'z')
    g = GRILLE
    for a, b, c, d in ((g[0] - 0.35, g[1] + 0.35, g[2] - 0.35, g[2]), (g[0] - 0.35, g[1] + 0.35, g[3], g[3] + 0.35), (g[0] - 0.35, g[0], g[2], g[3]), (g[1], g[1] + 0.35, g[2], g[3])):
        m.box(((a + b) / 2, (c + d) / 2, H - 0.06), (b - a, d - c, 0.14), 'Sheet', '#c4c8cc', bevel=0.03, seg=1)
    with m.inside(at((g[1] + 0.1, (g[2] + g[3]) / 2, H - 0.05), (0, 68, 0))): grille(m, g[1] - g[0], g[3] - g[2])  # it hangs open on its hinge
    furniture(m)


GRILLE = (32.4, 37.8, 29.5, 32.9)   # x0, x1, y0, y1


def grille(m, w, d):
    """From its hinge towards -x... slats across."""
    for y in (-d / 2 + 0.12, d / 2 - 0.12): m.box((w / 2, y, 0), (w, 0.24, 0.08), 'Sheet', '#b9bdc2', bevel=0.02, seg=1)
    for x in (0.12, w - 0.12): m.box((x, 0, 0), (0.24, d, 0.08), 'Sheet', '#b9bdc2', bevel=0.02, seg=1)
    for i in range(14): m.box((0.45 + i * (w - 0.9) / 13, 0, 0), (0.20, d - 0.3, 0.03), 'Sheet', '#a9adb3', rot=(0, 35, 0))


def picture(m, what, c, size, face, col=BRASS):
    """A framed picture on a wall. face: degrees the front is turned from south."""
    with m.inside(at(c, (0, 0, face))):
        w, h = size
        m.label((0, -0.10, 0), (w, h), what)
        for x in (-w / 2 - 0.12, w / 2 + 0.12): m.toy('box', (x, -0.08, 0), (0.34, 0.26, h + 0.58), 'Toy', col, bevel=0.09, fin=GOLD)
        for z in (-h / 2 - 0.12, h / 2 + 0.12): m.toy('box', (0, -0.08, z), (w + 0.58, 0.26, 0.34), 'Toy', col, bevel=0.09, fin=GOLD)


def bookcase(m, x0, x1, y0, y1, h, seed, shelves=4):
    r = np.random.default_rng(seed); d = y1 - y0; my = (y0 + y1) / 2
    for x in (x0 + 0.15, x1 - 0.15): m.box((x, my, h / 2), (0.3, d, h), 'Grain', DARK, bevel=0.04, seg=1)
    m.box(((x0 + x1) / 2, my, h + 0.12), (x1 - x0 + 0.5, d + 0.4, 0.28), 'Grain', DARK, bevel=0.08); m.box(((x0 + x1) / 2, y0 + 0.08, h / 2), (x1 - x0, 0.1, h), 'Grain', shade(DARK, 0.7))
    step_ = (h - 0.6) / shelves
    for i in range(shelves):
        z = 0.5 + i * step_; m.box(((x0 + x1) / 2, my, z), (x1 - x0 - 0.5, d - 0.1, 0.2), 'Grain', DARK, bevel=0.03, seg=1)
        x = x0 + 0.4
        while x < x1 - 0.7:
            w, tall = r.uniform(0.22, 0.5), min(step_ - 0.5, r.uniform(1.7, 2.6)); k = int(r.integers(12))
            if r.random() < 0.07: x += r.uniform(0.6, 1.4); continue
            c = ('#6b1f1f', '#1f3f5a', '#2f5a34', '#c98a2a', '#3a2a5a', '#8f2f3f', '#22303a', '#d8cdb4', '#1f5a5f', '#5a3a20', '#a8431f', '#33333b')[k]
            m.box((x + w / 2, my + 0.1, z + 0.1 + tall / 2), (w - 0.02, 1.7, tall), 'Paper', c, bevel=0.03, seg=1)
            m.label((x + w / 2, my + 0.955, z + 0.1 + tall / 2), (w - 0.05, tall - 0.06), f'spine{k}', rot=(0, 0, 180)); x += w


def furniture(m):
    j = lambda n, p, deg=0, size=1, **k: m.join(stored(n, **k), at(p, (0, 0, deg), size))
    m.part = 'Living'
    j('Armchair', (45.9, 16.6, 0), 280, 0.8); j('Telescope', (24.0, 36.6, 0), 150, 0.9); j('RockingChair', (45.0, 33.8, 0), 40); j('Nightstand', (4.0, 34.6, 0), 30)
    j('Guitar', (48.4, 24.4, 0), 285); j('Plant', (46.0, 38.0 - 1.4, 0), 0, 0.8); j('Tricycle', (26.5, 31.5, 0), 215, 0.9); j('Drums', (5.6, 29.2, 0), 60, 1.0)
    bookcase(m, 40.6, 48.8, 0.0, 2.6, 15.5, 3, 5)
    with m.inside(at((44.7, 1.4, 15.8))): j('Orrery', (-1.9, 0, 0), 180, 0.75); j('Radio', (1.6, 0, 0), 170, 0.7)
    j('Teddy', (46.4, 16.4, 4.3), 285, 0.7)
    picture(m, 'art0', (17, 0.1, 17.5), (6.4, 5.1), 180); picture(m, 'art1', (30.4, 0.1, 15.5), (3.2, 4.0), 180); picture(m, 'art3', (49.9, 27.5, 16.5), (6.0, 4.8), 270); picture(m, 'art2', (49.9, 19.0, 15.4), (3.2, 3.2), 270, '#7a4a28')
    m.join(stored('Wreath'), at((24.2, 39.6, 14), (0, 0, 0), 0.62))
    # Fairy lights along the picture rail, and paper chains under the ceiling.
    string(m, [(0.4, 0.35, 21.5), (12, 0.4, 21.5), (24, 0.4, 21.5), (33, 0.4, 21.5)], 1.1, 0.07, sag=0.9)
    string(m, [(49.5, 0.5, 21.5), (49.55, 13, 21.5), (49.55, 26, 21.5), (49.5, 39.5, 21.5)], 1.1, 0.07, sag=0.9)
    string(m, [(39.2, 0.4, 21.5), (49.5, 0.5, 21.5)], 1.1, 0.07, sag=0.7)
    chain(m, (0.5, 0.5, 24.2), (25, 20, 24.6), 2.2); chain(m, (25, 20, 24.6), (49.5, 39.5, 24.2), 1.6); chain(m, (49.5, 0.5, 24.2), (25, 20, 24.6), 2.2); chain(m, (25, 20, 24.6), (0.5, 39.5, 24.2), 2.2)
    # A flying saucer and a paper star on threads, over the way to the wall.
    j('Saucer', (24.0, 23.2, 13.2), 20, 0.95); m.toy('tube', [(24.0, 23.2, 14.5), (24.0, 23.2, 24.6)], 0.012, 'Toy', '#dddddd', seg=4, fin=MATT)
    star3(m, (37.6, 15.4, 15.6), 1.5); m.toy('tube', [(37.6, 15.4, 17.0), (37.6, 15.4, 25)], 0.012, 'Toy', '#dddddd', seg=4, fin=MATT)
    m.lamp((37.6, 15.4, 15.6), 260, 0.6, '#ffc27a')


def star3(m, c, r):
    """A paper star with a lamp in it."""
    bm = bmesh.new(); f, b = bm.verts.new((0, -r * 0.34, 0)), bm.verts.new((0, r * 0.34, 0)); ring = []
    for i in range(14): a = math.pi * i / 7 + math.pi / 2; q = r if i % 2 == 0 else r * 0.46; ring.append(bm.verts.new((math.cos(a) * q, 0, math.sin(a) * q)))
    for i in range(14): bm.faces.new((f, ring[i - 1], ring[i])); bm.faces.new((b, ring[i], ring[i - 1]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    m.add(bm, 'Glow', '#c97a30', at(c, (0, 0, 30)), smooth=1, alpha=0.0)


def chain(m, a, b, sag, cols=('#a81e22', '#efe2c6', '#1f5a34', '#d9a441')):
    a, b = Vector(a), Vector(b); n = int((b - a).length / 0.62); p = []
    for i in range(n + 1): t = i / n; p.append(a.lerp(b, t) + Vector((0, 0, -4 * sag * t * (1 - t))))
    for i in range(n):
        w = (p[i + 1] - p[i]); c = (p[i] + p[i + 1]) / 2; q = w.to_track_quat('X', 'Z' if i % 2 else 'Y').to_euler()
        bm = bmesh.new(); k = 12; ring = [[bm.verts.new((math.cos(2 * math.pi * j / k) * 0.42, math.sin(2 * math.pi * j / k) * 0.34, z)) for j in range(k)] for z in (-0.13, 0.13)]
        for j in range(k): bm.faces.new((ring[0][j], ring[0][(j + 1) % k], ring[1][(j + 1) % k], ring[1][j]))
        bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.015)
        m.add(bm, 'Paper', cols[i % len(cols)], Matrix.Translation(c) @ q.to_matrix().to_4x4(), smooth=50)


# ---------------------------------------------------------------- the presents

def bow(m, c, r, col, rot=(0, 0, 0), tails=True, loops=6):
    with m.inside(at(c, rot, r)):
        for i in range(loops):
            a = 2 * math.pi * i / loops + 0.3; w = Vector((math.cos(a), math.sin(a), 0)); s = Vector((-math.sin(a), math.cos(a), 0)) * 0.22
            loop = lambda u, v, w=w, s=s: tuple(w * (0.06 + 0.52 * math.sin(math.pi * u)) * (1.0 if u < 0.5 else 0.96) + Vector((0, 0, 0.05 + 0.40 * u ** 0.8 * (1 - u) ** 0.35 * 1.7 + 0.12 * u)) + s * (v - 0.5) * (0.5 + 1.2 * math.sin(math.pi * u)))
            m.cloth(loop, 12, 2, 'Toy', col, thick=0.012, least=8, alpha=FOIL)
        m.toy('ball', (0, 0, 0.12), (0.16, 0.16, 0.13), 'Toy', col, seg=10, fin=FOIL)
        if tails:
            for a in (0.9, 2.4, 4.6):
                w = Vector((math.cos(a), math.sin(a), 0)); s = Vector((-math.sin(a), math.cos(a), 0)) * 0.13
                m.cloth(lambda u, v, w=w, s=s: tuple(w * (0.1 + 0.95 * u) + s * (v - 0.5) * 2 + Vector((0, 0, 0.03 + 0.12 * math.sin(u * 9) * u))), 10, 1, 'Toy', col, thick=0.012, least=8, alpha=FOIL)


def parcel(m, c, size, wrap, rib, deg=0, tilt=(0, 0), withbow=True, tag=None, bev=0.05):
    """A wrapped box: c is the middle of its foot. Its paper is folded in at the sides."""
    x, y, z = size
    with m.inside(at(c, (tilt[0], tilt[1], deg))):
        m.box((0, 0, z / 2), size, WRAPS[wrap], '#ffffff', bevel=bev, seg=2, cuts=0)
        for s in (-1, 1):  # the folded ends: two flaps, and tape
            m.slab([(-x / 2 + 0.02, 0), (x / 2 - 0.02, 0), (0, z * 0.46)], 0.02, WRAPS[wrap], '#f0f0f0', at((0, s * (y / 2 + 0.004), 0.02), (90, 0, 0 if s < 0 else 180)))
            m.toy('box', (0, s * (y / 2 + 0.026), z * 0.42), (0.34, 0.008, 0.2), 'Toy', '#f2eee2', fin=PLASTIC)
        w = min(0.42, min(x, y) * 0.16); t = 0.03
        for a, b in (((x + t, w, 0), (0, 0)), ((w, y + t, 0), (0, 0))): m.toy('box', (0, 0, z / 2), (a[0], a[1], z + t), 'Toy', RIBBONS[rib], bevel=0.02, seg=1, fin=FOIL)
        if withbow: bow(m, (0, 0, z), min(1.5, max(0.6, min(x, y) * 0.42)), RIBBONS[rib], (0, 0, 20))
        if tag is not None:
            m.toy('box', (x * 0.27, -y / 2 - 0.05, z * 0.72), (1.12, 0.02, 0.76), 'Toy', '#efe6d2', rot=(6, 4, 0), fin=MATT); m.label((x * 0.27, -y / 2 - 0.068, z * 0.72), (1.08, 0.72), f'tag{tag}', rot=(6, 4, 0))


def candy(m, c, h, r, face=0, thick=None):
    """A candy cane, its crook bent towards +x before it is turned."""
    t = thick or h * 0.055; pts = [Vector((0, 0, z)) for z in np.linspace(0, h - r, 14)] + [Vector((r - math.cos(a) * r, 0, h - r + math.sin(a) * r)) for a in np.linspace(0.15, math.pi * 1.12, 16)]
    with m.inside(at(c, (0, 0, face))): striped(m, pts, t)


def striped(m, pts, t, cols=('#b3161c', '#f4efe6'), seg=16, turns=1.0, per=1.6):
    bm = bmesh.new(); rings = []; run = 0.0; side = None; pts = [Vector(p) for p in pts]; tints = []; runs = []
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        if side is None: side = d.cross(Vector((0, 1, 0.01))).normalized()
        else: side = (side - d * side.dot(d)).normalized()
        o = d.cross(side); run += (p - pts[i - 1]).length if i else 0; runs.append(run); a0 = run / (t * per * 3) * 2 * math.pi
        rings.append([bm.verts.new(p + (side * math.cos(a + a0) + o * math.sin(a + a0)) * t) for a in (j * 2 * math.pi / seg for j in range(seg))])
    for a, b in zip(rings, rings[1:]):
        for j in range(seg): bm.faces.new((a[j], a[(j + 1) % seg], b[(j + 1) % seg], b[j])); tints.append(cols[(j * 4 // seg) % 2])
    bm.faces.new(rings[0][::-1]); tints.append(cols[1]); bm.faces.new(rings[-1]); tints.append(cols[1])
    m.add(bm, 'Toy', '#ffffff', None, smooth=60, tints=tints, alpha=PLASTIC)


# (x, y, z of its foot), (long, wide, high), paper, ribbon, turned, tag. Along the railway they stand a wing's breadth from it.
PARCELS = [
    ((33.0, 22.5, 0), (3.2, 2.3, 3.1), 0, 0, 4, 0), ((33.2, 22.6, 3.1), (2.2, 1.7, 1.5), 3, 3, -14, None), ((29.6, 22.8, 0), (2.7, 2.6, 4.6), 2, 2, -5, None), ((26.9, 22.5, 0), (2.0, 2.2, 2.6), 1, 1, 3, 3),
    ((33.4, 17.2, 0), (3.4, 2.7, 2.4), 4, 4, -4, 1), ((33.6, 17.0, 2.4), (2.4, 1.9, 2.9), 5, 2, 12, None), ((29.7, 17.3, 0), (2.8, 2.5, 5.6), 3, 3, 3, 2), ((26.8, 17.3, 0), (2.1, 2.3, 3.0), 0, 0, -6, None),
    ((31.3, 16.0, 0), (1.4, 1.7, 1.2), 2, 5, 25, None), ((30.0, 14.4, 0), (4.0, 2.0, 1.4), 1, 1, 12, None), ((36.4, 15.5, 0), (2.6, 2.6, 2.0), 3, 0, 30, 4), ((37.6, 23.2, 0), (2.0, 1.6, 1.3), 5, 2, -25, None),
    ((30.0, 28.6, 0), (3.4, 2.8, 2.2), 4, 4, 12, None), ((30.2, 28.4, 2.2), (2.2, 2.0, 1.6), 0, 0, -8, None), ((40.6, 28.8, 0), (2.8, 2.6, 2.6), 1, 1, -20, None), ((41.8, 32.6, 0), (3.0, 3.6, 1.8), 2, 2, 8, None), ((33.0, 34.4, 0), (3.4, 2.6, 2.4), 5, 5, 10, None),
]


def Presents(m):
    m.part = 'Presents'
    for c, size, w, rib, deg, tag in PARCELS: parcel(m, c, size, w, rib, deg, tag=tag, withbow=size[2] > 1.3)
    # One lies across the canyon like a bridge, a long one that nobody could wrap well.
    parcel(m, (28.4, 20.0, 5.55), (1.7, 8.2, 1.2), 1, 0, 3, (4, 0), withbow=False)
    m.toy('cyl', (28.3, 23.1, 5.0), 0.45, 1.0, 'Toy', '#c8352c', fin=PLASTIC, seg=20)
    ribbon(m, [(31.6, 18.2, 4.6), (31.5, 19.2, 3.9), (31.4, 20.4, 3.75), (31.2, 21.6, 4.2), (31.2, 22.6, 4.9)], 0.34, '#d9a441')
    j = lambda n, p, deg=0, size=1, **k: m.join(stored(n, **k), at(p, (0, 0, deg), size))
    j('Robot', (24.9 + 0.7, 24.0, 0), 200, 0.95); j('Rocket', (39.6, 17.0, 0), 40, 0.9); j('Rover', (41.6, 15.0, 0), 250, 0.9); j('Teddy', (23.6, 29.4, 0), 200, 0.95)
    j('Chess', (12.4, 24.9, 0.25), 20, 0.9)
    # The start: two candy canes with a chequered ribbon between them.
    x = 35.0
    for s in (-1, 1): candy(m, (x, 20 + s * 1.75, 0), 5.0, 0.9, 90 if s < 0 else -90, 0.20)
    chequer(m, x, 18.95, 21.05, 4.05, 0.62)
    string(m, [(x, 18.25, 3.2), (x, 18.25, 0.4)], 0.5, 0.06, sag=0); string(m, [(x, 21.75, 3.2), (x, 21.75, 0.4)], 0.5, 0.06, sag=0, start=2)
    string(m, [(39.0, 21.9, 0.12), (36.4, 21.7, 0.1), (33, 21.2, 0.1), (29.8, 21.3, 0.1), (26.6, 21.3, 0.1), (24.9, 22.2, 0.1)], 0.8, 0.055)
    string(m, [(38.0, 18.4, 0.12), (35.4, 18.0, 0.1), (31.6, 18.6, 0.1), (28.4, 18.7, 0.1), (25.6, 18.6, 0.1)], 0.8, 0.055, start=3)
    rails(m); litter(m)
    m.lamp((30.5, 20.0, 3.3), 45, 0.4, '#ffb070'); m.lamp((35, 20, 3.4), 40, 0.4, '#ff9a70')


def ribbon(m, pts, wide, col, twist=0.0, fin=FOIL, mat='Toy'):
    p, _ = kit.spline([Vector(q) for q in pts], [1] * len(pts), 6)
    def f(u, v):
        k = min(len(p) - 1.001, u * (len(p) - 1)); i = int(k); q = p[i].lerp(p[i + 1], k - i); d = (p[i + 1] - p[i]).normalized(); s = d.cross(Vector((0, 0, 1))); s = s.normalized() if s.length > 1e-3 else Vector((1, 0, 0))
        a = twist * u; o = s.cross(d); return tuple(q + (s * math.cos(a) + o * math.sin(a)) * (v - 0.5) * wide)
    m.cloth(f, len(p) - 1, 1, mat, col, thick=0.012, least=4, alpha=fin)


def chequer(m, x, y0, y1, z, h, n=12, rows=3):
    """The finish line, hung from the canes, sagging a little."""
    def f(u, v): return (x + 0.10 * math.sin(u * 9), y0 + (y1 - y0) * u, z - 0.30 * 4 * u * (1 - u) * 0.6 - v * h)
    m.cloth(f, n * 2, rows * 2, 'Toy', '#ffffff', thick=0.012, least=n * 2, tint=lambda u, v: '#16161a' if (int(u * n) + int(v * rows)) % 2 else '#f2efe8', alpha=SATIN)


def rails(m):
    """Tinplate track: sleepers and three rails, all the way round. The same oval as in Things.cs."""
    s = open(os.path.join(SIM, 'Things.cs')).read(); g = lambda n: float(re.search(n + r' = ([\d.]+)f', s).group(1))
    w, e, a, b = g('TrackWest'), g('TrackEast'), g('TrackSouth'), g('TrackNorth'); r = (b - a) / 2; mid = (a + b) / 2; way = []
    for t in np.arange(e, w, -0.5): way.append((t, a, 180))
    for t in np.linspace(0, 180, 20)[:-1]: q = math.radians(t); way.append((w - math.sin(q) * r, mid - math.cos(q) * r, 180 - t))
    for t in np.arange(w, e, 0.5): way.append((t, b, 0))
    for t in np.linspace(0, 180, 20)[:-1]: q = math.radians(t); way.append((e + math.sin(q) * r, mid + math.cos(q) * r, -t))
    for x, y, deg in way: m.toy('box', (x, y, 0.035), (0.16, 0.92, 0.07), 'Toy', '#4a3a2c', rot=(0, 0, deg), fin=IRON)
    for off in (-0.32, 0.32):
        p = [(x - math.sin(math.radians(d)) * off, y + math.cos(math.radians(d)) * off, 0.115) for x, y, d in way]; m.toy('tube', p + [p[0]], 0.034, 'Toy', SILVER, seg=6, fin=STEEL, caps=False)


def litter(m):
    """Children's things all over the floor. Nothing stands in the way."""
    r = np.random.default_rng(12); j = lambda n, p, deg=0, size=1, **k: m.join(stored(n, **k), at(p, (0, 0, deg), size))
    for n, x, y, d in (('RaceCar', 8.2, 20.6, 30), ('BlueCar', 9.8, 22.4, 80), ('YellowCar', 15.6, 16.6, 200), ('Police', 6.4, 17.6, 140), ('Taxi', 5.0, 22.6, 10), ('GreenCar', 26.2, 25.0, 100)): j(n, (x, y, 0.28 if x < 24 else 0), d, 1.15)
    j('BigRocket', (3.6, 25.4, 0.2), 0, 0.9); j('OpenBook', (8.6, 25.4, 0.28), 30, 0.7); j('Camera', (38.6, 14.0, 0), 200, 0.8)
    cols = ['#c8352c', '#1f5fa8', '#e8b62a', '#2f8f4a', '#efe9dc', '#e07a2a']
    for i in range(46):  # building bricks, with studs
        x, y = (r.normal(13.4, 1.5), r.normal(14.8, 1.0)) if i < 20 else (r.normal(8.4, 1.2), r.normal(28.2, 1.0)) if i < 34 else (r.normal(38.8, 0.9), r.normal(12.2, 0.8))
        if near((x, y, 0.4)) < 1.0: continue
        n = int(r.integers(1, 4)); c = cols[int(r.integers(6))]
        with m.inside(at((x, y, 0.25 if 3 < x < 33 and 11 < y < 29 else 0.02), (0, 0, r.uniform(0, 180)))):
            m.toy('box', (0, 0, 0.16), (0.32 * n, 0.64, 0.32), 'Toy', c, bevel=0.015, seg=1, fin=PLASTIC)
            for a in range(n):
                for b in range(2): m.toy('cyl', (-0.16 * n + 0.16 + a * 0.32, -0.16 + b * 0.32, 0.35), 0.10, 0.07, 'Toy', c, seg=10, fin=PLASTIC)
    for i, (x, y, z) in enumerate(((5.6, 26.6, 0.25), (6.7, 27.2, 0.25), (6.1, 26.9, 1.25), (4.6, 27.9, 0.25), (41.0, 12.2, 0), (42.1, 12.7, 0), (41.6, 12.5, 1.0))):  # wooden blocks
        c = cols[i % 6]; m.box((x, y, z + 0.5), (1, 1, 1), 'Grain', shade('#c99b62', 1.0), bevel=0.06, rot=(0, 0, i * 37)); m.text('ABCDXYZ'[i], (x, y, z + 1.01), 0.8, 'Toy', c, deep=0.01, rot=(0, 0, i * 37), alpha=SATIN)
    for i in range(24):  # marbles
        x, y = r.uniform(5, 23), r.uniform(12.6, 24)
        if near((x, y, 0.3)) > 0.9 and abs(y - 20) > 0.8: m.toy('ball', (x, y, 0.40), 0.13, 'Toy', cols[i % 6], seg=12, fin=CHINA)


# ---------------------------------------------------------------- the paper mountain

def Tunnel(m):
    m.part = 'Tunnel'
    x0, x1, yc = 17.6, 25.0, 20.0; r = np.random.default_rng(21)
    from mathutils import noise as nz
    def hill(x, y):
        u, v = (x - 21.2) / 4.4, (y - yc) / 3.9; k = max(0.0, 1 - (abs(u) ** 3.2 + abs(v) ** 2.6)); bump = nz.noise(Vector((x * 0.55, y * 0.55, 3.1))) * 1.1 + nz.noise(Vector((x * 1.4, y * 1.4, 7.7))) * 0.45
        return k ** 0.45 * (5.0 + bump + 1.3 * math.exp(-((x - 19.7) / 1.5) ** 2 - ((y - yc - 1.2) / 1.4) ** 2)) if k > 0 else 0.0
    # The outside, with a hole through it: columns over the vault start on its top.
    half, top = 1.32, 2.95
    nx, ny = 46, 44; bm = bmesh.new(); xs = np.linspace(x0 - 0.9, x1 + 0.9, nx + 1); ys = np.linspace(yc - 4.1, yc + 4.1, ny + 1); grid = {}; tints = []
    def put(i, j):
        if (i, j) not in grid: x, y = xs[i], ys[j]; grid[i, j] = bm.verts.new((x, y, max(hill(x, y), 0.0)))
        return grid[i, j]
    for i in range(nx):
        for j in range(ny):
            mx, my = (xs[i] + xs[i + 1]) / 2, (ys[j] + ys[j + 1]) / 2; h = max(hill(xs[a], ys[b]) for a in (i, i + 1) for b in (j, j + 1))
            if h <= 0.02: continue
            q = [put(i, j), put(i + 1, j), put(i + 1, j + 1), put(i, j + 1)]
            if abs(my - yc) < half + 0.1 and min(v.co.z for v in q) < top + 0.15: continue
            bm.faces.new(q); n = nz.noise(Vector((mx * 0.9, my * 0.9, 1.0))); z = sum(v.co.z for v in q) / 4; steep = max(v.co.z for v in q) - min(v.co.z for v in q)
            tints.append('#e9eef4' if z + n * 1.1 > 3.5 and steep < 0.55 else shade('#7d7468', 0.9 + 0.35 * n) if steep > 0.32 else shade('#5f7a45', 1 + 0.3 * n))
    loose = [v for v in bm.verts if not v.link_faces]; bmesh.ops.delete(bm, geom=loose, context='VERTS')
    m.add(bm, 'Paper', '#ffffff', None, smooth=50, tints=tints)
    # The vault: newspaper on chicken wire, as anyone can see from inside.
    arch = lambda a: (yc + math.cos(a) * half * (1 if abs(math.cos(a)) < 0.98 else 1), 1.5 + math.sin(a) * (top - 1.5) if a > 0 else 0)
    prof = [(yc - half, 0.0), (yc - half, 0.75)] + [(yc - math.cos(a) * half, 1.5 + math.sin(a) * (top - 1.5)) for a in np.linspace(0, math.pi, 13)] + [(yc + half, 0.75), (yc + half, 0.0)]
    import textures
    bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv'); X, Y, Wd, Hg = textures.PRINTS['news']; S = textures.SHEET
    run = np.concatenate([[0], np.cumsum([math.dist(a, b) for a, b in zip(prof, prof[1:])])]); cut = np.linspace(x0, x1, 9)
    for i in range(8):
        for k in range(len(prof) - 1):
            q = [(cut[i], *prof[k]), (cut[i + 1], *prof[k]), (cut[i + 1], *prof[k + 1]), (cut[i], *prof[k + 1])]; f = bm.faces.new([bm.verts.new(p) for p in q])
            u0, u1 = (i % 2) * 0.5, (i % 2) * 0.5 + 0.48; v0, v1 = (run[k] * 0.21) % 0.7, (run[k] * 0.21) % 0.7 + (run[k + 1] - run[k]) * 0.21
            for l, (u, v) in zip(f.loops, ((u0, v0), (u1, v0), (u1, v1), (u0, v1))): l[lay].uv = ((X + u * Wd) / S, 1 - (Y + v * Hg) / S)
    bmesh.ops.reverse_faces(bm, faces=bm.faces)
    m.add(bm, 'Print', '#b9ac94', None, smooth=60, uv='own')
    for x in np.linspace(x0 + 0.5, x1 - 0.5, 6):  # ribs of lath
        for a, b in zip(prof[1:], prof[2:-1]): p, q = Vector((x, *a)), Vector((x, *b)); d = q - p; m.box((p + q) / 2, (0.24, d.length + 0.05, 0.07), 'Rough', '#b08a5a', rot=(math.degrees(math.atan2(d.z, d.y)), 0, 0))
    for k in range(3, len(prof) - 3, 2):  # and its wire
        a, b = prof[k], prof[k + 1]; m.toy('tube', [(x, (a if i % 2 else b)[0] * 0.985 + yc * 0.015, (a if i % 2 else b)[1] - 0.05) for i, x in enumerate(np.linspace(x0 + 0.2, x1 - 0.2, 26))], 0.014, 'Toy', SILVER, seg=4, fin=STEEL, caps=False)
    for x, s in ((x1 + 0.05, 1), (x0 - 0.05, -1)):  # stone portals
        with m.inside(at((x, yc, 0), (0, 0, 90 if s > 0 else -90))):
            for y in (-1, 1): [m.toy('box', (y * (half + 0.32), 0, 0.25 + i * 0.5), (0.62 if i % 2 else 0.5, 0.6, 0.47), 'Toy', shade('#8f8b84', r.uniform(0.8, 1.1)), bevel=0.05, fin=MATT) for i in range(3)]
            for a in np.linspace(0, 180, 11): m.toy('box', (math.cos(math.radians(a)) * (half + 0.3), 0, 1.5 + math.sin(math.radians(a)) * (top - 1.2)), (0.62, 0.62, 0.48), 'Toy', shade('#8f8b84', r.uniform(0.8, 1.1)), bevel=0.05, rot=(0, -a, 0), fin=MATT)
            m.toy('box', (0, -0.05, top + 0.75), (1.9, 0.4, 0.6), 'Toy', '#efe6d2', bevel=0.05, fin=MATT); m.text('MT. PAPER', (0, -0.27, top + 0.75), 0.36, 'Toy', '#a81e22', alpha=SATIN)
    for _ in range(26):  # bottle-brush firs
        x, y = r.uniform(x0 - 0.2, x1 + 0.2), yc + r.uniform(-3.4, 3.4); z = hill(x, y)
        if z < 0.7 or abs(y - yc) < 1.5 and z < 3.2 or near((x, y, z + 0.8)) < 1.15: continue
        h = r.uniform(0.7, 1.3); m.toy('cyl', (x, y, z + 0.05), 0.05, 0.25, 'Toy', '#5a3a20', seg=6, fin=MATT)
        for k in range(4): m.toy('cyl', (x, y, z + 0.2 + h * (k + 0.5) / 4.4), h * 0.30 * (1 - k * 0.2), h * 0.34, 'Toy', shade('#2a5f38', 0.9 + 0.1 * k), r2=h * 0.05, seg=9, fin=MATT)
        m.toy('cyl', (x, y, z + 0.2 + h * 0.98), h * 0.09, h * 0.12, 'Toy', '#eef4fa', r2=0.01, seg=7, fin=MATT)
    hut(m, 20.2, yc - 2.35, hill); hut(m, 22.6, yc + 2.3, hill, 200)
    string(m, [(x0 + 0.1, yc - 1.12, 2.3), (19.6, yc - 1.12, 2.3), (21.4, yc - 1.12, 2.3), (23.2, yc - 1.12, 2.3), (x1 - 0.1, yc - 1.12, 2.3)], 0.55, 0.05, sag=0.22)
    m.lamp((19.4, yc, 2.45), 11, 0.25, '#ffa860'); m.lamp((23.2, yc, 2.45), 11, 0.25, '#ff8f70')


def hut(m, x, y, hill, deg=0):
    z = hill(x, y) - 0.12
    with m.inside(at((x, y, z), (0, 0, deg))):
        m.box((0, 0, 0.42), (1.3, 1.0, 0.9), 'Grain', '#8a5a34', bevel=0.03, seg=1); m.box((0, -0.505, 0.45), (0.3, 0.02, 0.34), 'Glow', '#ffc25a', alpha=0); m.box((-0.42, -0.505, 0.3), (0.26, 0.02, 0.55), 'Toy', '#a81e22', alpha=SATIN)
        for s in (-1, 1): m.box((0, s * 0.33, 1.06), (1.6, 0.86, 0.10), 'Toy', '#e9eef4', bevel=0.04, rot=(s * -38, 0, 0), alpha=MATT)
        m.lamp((0, -0.9, 0.5), 1.2, 0.1, '#ffb050')


# ---------------------------------------------------------------- the rug

RUG = (3.0, 33.0, 11.0, 29.0)
LAYERS, PILE = 9, 0.26


def Rug(m):
    """Sheets, one over the other: the shader cuts the pile out of them. Its pattern is Rug.png."""
    m.part = 'Rug'
    x0, x1, y0, y1 = RUG; nx, ny = 10, 6
    for k in range(LAYERS):
        bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv'); z = 0.03 + PILE * k / (LAYERS - 1)
        v = [[bm.verts.new((x0 + (x1 - x0) * i / nx, y0 + (y1 - y0) * j / ny, z)) for i in range(nx + 1)] for j in range(ny + 1)]
        for j in range(ny):
            for i in range(nx):
                f = bm.faces.new((v[j][i], v[j][i + 1], v[j + 1][i + 1], v[j + 1][i]))
                for l in f.loops: l[lay].uv = ((l.vert.co.x - x0) / (x1 - x0), (l.vert.co.y - y0) / (y1 - y0))
        m.add(bm, 'Pile', shade('#c9c9c9', 0.42 + 0.72 * k / (LAYERS - 1)), None, smooth=80, uv='own', alpha=k / LAYERS)
    r = np.random.default_rng(31)
    for x in (x0, x1):  # its fringe
        for y in np.arange(y0 + 0.1, y1, 0.17): s = -1 if x == x0 else 1; m.toy('tube', [(x, y, 0.10), (x + s * 0.3, y + r.normal(0, 0.03), 0.07), (x + s * 0.72, y + r.normal(0, 0.07), 0.03)], 0.035, 'Toy', '#d8c9a4', seg=4, fin=MATT)


# ---------------------------------------------------------------- the couch, and what is under it

def Couch(m):
    m.part = 'Couch'
    x0, x1, y0, y1, low = 7.0, 27.0, 3.0, 12.5, 1.62; col, trim = '#3f5a4c', '#2c4238'
    r = np.random.default_rng(41); mx = (x0 + x1) / 2
    # Cushions, back and arms: soft boxes.
    def pad(c, s, bev, k=1.0, **q): m.box(c, s, 'Weave', shade(col, k), bevel=bev, seg=4, cuts=0, smooth=70, **q)
    pad((mx, 7.9, 3.0), (x1 - x0 - 0.4, 9.0, 2.0), 0.4, 0.9)
    for i in range(3): pad((x0 + 4.35 + i * 5.65, 8.6, 4.75), (5.55, 7.6, 1.9), 0.75, (0.98, 1.05, 1.0)[i])
    for i in range(3): pad((x0 + 4.35 + i * 5.65, 4.6, 8.2), (5.5, 2.4, 6.4), 0.95, (1.03, 0.97, 1.02)[i], rot=(-10, 0, 0))
    pad((mx, 3.5, 6.4), (x1 - x0 - 0.4, 1.4, 8.6), 0.5, 0.86)
    for x in (x0 + 0.85, x1 - 0.85):
        pad((x, 7.8, 4.2), (1.7, 9.2, 4.6), 0.4, 0.94); m.cyl((x, 7.8, 6.6), 1.15, 9.3, 'Weave', col, rot=(90, 0, 0), seg=28, bevel=0.25)
        m.toy('cyl', (x, 12.5, 6.6), 0.7, 0.1, 'Toy', BRASS, rot=(90, 0, 0), seg=20, fin=GOLD)
    j = lambda n, p, deg=0, size=1, **k: m.join(stored(n, **k), at(p, (0, 0, deg), size))
    pad((10.6, 9.2, 7.0), (3.6, 1.2, 3.6), 0.55, 1.0, rot=(-28, 12, 10)); m.box((23.2, 9.0, 7.0), (3.6, 1.2, 3.6), 'Weave', '#9c2f2a', bevel=0.55, seg=4, rot=(-26, -8, -8), smooth=70)
    def throw(u, v): x = 15.0 + u * 5.2; q = v * 11.5; y, z = (3.9 + q * 0.12, 12.0 - q * 0.02) if q < 1 else (5.6 + (q - 1) * 0.18, 12.0 - (q - 1) * 1.15) if q < 6 else (6.6 + (q - 6) * 0.98, 5.9) if q < 11 else (12.5, 5.4); return (x + 0.1 * math.sin(v * 14), y, z + 0.10 * math.sin(u * 11 + v * 5))
    m.cloth(throw, 26, 40, 'Weave', '#c9b48a', thick=0.10, tint=lambda u, v: '#a8332c' if int(u * 13) % 4 == 0 or int(v * 26) % 6 == 0 else '#d9c79c')
    # Underneath: the frame, webbing, springs, a cloth that has come off, and the legs.
    m.panel(x0 + 0.3, x1 - 0.3, y0 + 0.3, y1 - 0.3, low + 0.42, 0.06, 'Weave', '#1c1a18', [(12.0, 22.5, 5.0, 9.4)], 'z')
    for y in (y0 + 0.35, y1 - 0.35): m.box((mx, y, low + 0.22), (x1 - x0, 0.5, 0.66), 'Rough', '#b08a5a', bevel=0.03, seg=1)
    for x in (x0 + 0.35, x1 - 0.35, 13.6, 20.6): m.box((x, 7.75, low + 0.24), (0.5, 9.4, 0.6), 'Rough', '#a88050', bevel=0.03, seg=1)
    for i in range(7): m.box((12.6 + i * 1.55, 7.2, low + 0.50), (0.62, 5.0, 0.04), 'Weave', '#b79a62')
    for i in range(3): m.box((17.2, 5.8 + i * 1.4, low + 0.56), (10.6, 0.6, 0.04), 'Weave', '#a88c58')
    for i, (x, y) in enumerate(((14.6, 6.0), (16.4, 8.3), (18.6, 5.6), (19.4, 8.4), (22.0, 6.2), (15.4, 5.0))):
        drop = (0.34, 0.16, 0.42, 0.10, 0.28, 0.2)[i]; n = 40; m.toy('tube', [(x + math.cos(t * 0.785) * (0.30 + 0.05 * math.sin(t * 0.08)), y + math.sin(t * 0.785) * 0.32, low + 0.55 - (0.62 + drop) * t / n) for t in range(n + 1)], 0.032, 'Toy', '#8d8f94', seg=5, fin=IRON)
    def rag(u, v): return (22.6 + u * 2.2, 8.6 + v * 3.0, low + 0.36 - 0.72 * math.sin(v * math.pi * 0.62) * (0.5 + 0.5 * math.sin(u * 3)) )
    m.cloth(rag, 10, 10, 'Weave', '#26221f', thick=0.0, toward=(0, 0, -1))
    for x in (x0 + 0.9, x1 - 0.9, 17.0):
        for y in (y0 + 0.9, y1 - 0.8):
            if near((x, y, 0.8)) > 1.0: m.lathe([(0.24, 0), (0.30, 0.1), (0.34, 0.5), (0.22, 0.65), (0.42, 0.95), (0.46, 1.3), (0.36, 1.45), (0.5, low)], 'Grain', DARK, c=(x, y, 0), seg=18)
    under(m, r, j)
    # A sofa this old lets a little of the room in at the back; a phone that fell down there still glows.
    m.toy('box', (21.4, 4.6, 0.12), (0.8, 1.6, 0.09), 'Toy', '#1a1a1e', bevel=0.05, rot=(0, 0, 32), fin=PLASTIC); m.box((21.4, 4.6, 0.172), (0.70, 1.46, 0.012), 'Glow', '#7fb4ff', rot=(0, 0, 32), alpha=0); m.lamp((21.4, 4.6, 0.6), 9, 0.3, '#7fa8ff')
    string(m, [(7.6, 11.8, 0.06), (9.0, 9.0, 0.05), (9.4, 6.2, 0.05), (12.2, 5.0, 0.05), (15.2, 4.6, 0.05)], 0.9, 0.055, start=1)  # last year's lights, still on
    for p, c in (((9.0, 8.6, 0.35), '#ff9a4a'), ((13.0, 4.9, 0.35), '#ff6a5a')): m.lamp(p, 7, 0.2, c)
    catbody(m)


def bunny(m, c, r, n, seed):
    """A dust bunny: a tuft of fluff."""
    g = np.random.default_rng(seed)
    for i in range(n):
        d = Vector(g.normal(0, 1, 3)); d.normalize(); u = d.orthogonal().normalized(); k = int(g.integers(4)); s = r * g.uniform(1.4, 2.1); q = Vector(c) + Vector(g.normal(0, r * 0.16, 3))
        m.card(q - d.cross(u) * 0 - u * s / 2, u, d, (s, s), 'Fluff', shade('#a39a8f', g.uniform(0.7, 1.1)), cell=((k % 2) * 0.5, (k // 2) * 0.5, (k % 2) * 0.5 + 0.5, (k // 2) * 0.5 + 0.5))


def under(m, r, j):
    cols = ['#c8352c', '#1f5fa8', '#e8b62a', '#2f8f4a']
    # Big things to fly round, then small ones that lie about.
    m.join(stored('Books'), at((14.6, 10.2, 0), (0, 0, 100), 0.62)); j('OldDrone', (24.6, 4.6, 0.02), 40, 0.9); j('Battery', (16.2, 8.7, 0), 30, 1.1); j('Battery', (20.2, 9.0, 0), 110, 1.1); j('Beetle', (12.2, 9.4, 0), 200, 1.2); j('GreenCar', (25.6, 10.4, 0), 330)
    m.toy('ball', (12.4, 5.9, 0.62) if near((12.4, 5.9, 0.62)) > 1.3 else (10.2, 5.4, 0.62), 0.62, 'Toy', '#c9d94a', seg=22, fin=MATT)  # a tennis ball
    with m.inside(at((20.6, 4.0, 0), (0, 0, 14))):  # a slipper
        m.cloth(lambda u, v: (math.cos(u * 2 * math.pi) * 0.62 * (1.12 - 0.12 * math.cos(u * 2 * math.pi)), math.sin(u * 2 * math.pi) * 1.45, 0.05 + 0.42 * v), 28, 3, 'Weave', '#7a2f3a', thick=0.06, closed=True); m.slab([(math.cos(a) * 0.66, math.sin(a) * 1.5) for a in np.linspace(0, 2 * math.pi, 29)[:-1]], 0.1, 'Toy', '#3a2a22', alpha=RUBBER)
        m.toy('ball', (0, -0.75, 0.42), (0.62, 0.72, 0.34), 'Weave', '#7a2f3a', seg=16, fin=1.0)
    with m.inside(at((17.2, 4.6, 0), (0, 0, 75))):  # the remote control everybody looks for
        m.toy('box', (0, 0, 0.14), (0.62, 2.1, 0.26), 'Toy', '#1d1d20', bevel=0.07, fin=PLASTIC)
        for a in range(3):
            for b in range(6): m.toy('box', (-0.18 + a * 0.18, -0.75 + b * 0.24, 0.28), (0.12, 0.14, 0.05), 'Toy', '#c8352c' if (a, b) == (2, 5) else '#8a8a90', bevel=0.015, seg=1, fin=RUBBER)
    pen = Vector((13.4, 9.0, 0.07)); m.toy('cyl', pen, 0.07, 2.4, 'Toy', '#e0a92a', rot=(0, 90, 24), seg=6, fin=PLASTIC)
    for i in range(16):  # coins, buttons, sweets
        x, y = r.uniform(8, 26), r.uniform(4, 11.6); q = r.random()
        if q < 0.5: m.toy('cyl', (x, y, 0.022), r.uniform(0.09, 0.13), 0.022, 'Toy', ['#c98a4a', SILVER, '#d9b45a'][i % 3], seg=18, bevel=0.005, fin=GOLD)
        elif q < 0.75: m.toy('ball', (x, y, 0.09), (0.12, 0.09, 0.09), 'Toy', cols[i % 4], seg=10, fin=PLASTIC)
        else: m.toy('ball', (x, y, 0.13), 0.13, 'Toy', cols[(i + 1) % 4], seg=12, fin=CHINA)
    for x, y, d, w in ((18.8, 9.7, 20, 'puzzle'), (22.4, 9.8, 130, 'puzzle'), (10.0, 4.4, 75, 'ticket'), (15.6, 11.4, 160, 'stamp'), (24.2, 9.0, 10, 'santa')):  # paper, and the two pieces the puzzle lacks
        s = (0.5, 0.42) if w == 'puzzle' else (0.7, 0.36) if w == 'ticket' else (0.4, 0.34) if w == 'stamp' else (1.5, 2.0); m.toy('box', (x, y, 0.02), (s[0], s[1], 0.03), 'Toy', '#c9b48a', rot=(0, 0, d), fin=MATT); m.label((x, y, 0.037), s, w, rot=(-90, 0, d))
    for i, (x, y, s) in enumerate(((8.6, 5.2, 0.55), (9.2, 11.4, 0.34), (13.6, 6.0, 0.30), (15.8, 9.8, 0.42), (19.0, 4.5, 0.34), (22.8, 5.0, 0.5), (25.8, 6.4, 0.6), (26.0, 11.6, 0.36), (12.0, 11.8, 0.4), (17.8, 10.9, 0.3))):
        if near((x, y, s * 0.7)) > s + 0.25: bunny(m, (x, y, s * 0.72), s, 16, 50 + i)
    for i, (a, b, c) in enumerate((((7.4, 3.4, 1.7), (9.2, 3.4, 1.7), (7.4, 3.4, 0.4)), ((26.6, 3.4, 1.7), (24.8, 3.5, 1.7), (26.6, 3.6, 0.3)))): web(m, a, b, c)


def web(m, a, b, c, n=7, col='#c9c9cf'):
    """A cobweb across a corner: a, and the ends of its two edges."""
    a, b, c = Vector(a), Vector(b), Vector(c); r = 0.006; ends = [b.lerp(c, i / 5) for i in range(6)]; ends = [a + (e - a) * (1.0 if i in (0, 5) else 0.82 + 0.12 * (i % 2)) for i, e in enumerate(ends)]
    for e in ends: m.toy('tube', [a, e], r, 'Toy', col, seg=3, fin=SATIN, caps=False)
    for k in range(1, n): t = k / n; m.toy('tube', [a.lerp(e, t * (0.97 if i % 2 else 1)) for i, e in enumerate(ends)], r * 0.8, 'Toy', col, seg=3, fin=SATIN, caps=False)


FUR, BELLY = '#c07a3a', '#efe0c8'


def catbody(m):
    """The cat, flat on the floor in front of the couch with one eye under it. Its paw is one of the moving pieces."""
    m.part = 'Cat'
    def fur(p):
        s = math.sin(p.x * 5.2 + math.sin(p.y * 2.2) * 0.8 + p.z * 0.6); return shade('#8a4a1e', 1.0) if s > 0.45 and p.z > 1.0 else BELLY if p.z < 0.55 else FUR
    m.blob([((22.0, 15.4, 1.35), (2.5, 1.35, 1.35)), ((24.2, 15.7, 1.25), (1.5, 1.45, 1.25)), ((20.2, 14.9, 1.25), (1.3, 1.1, 1.15)), ((19.3, 14.2, 1.25), (0.92, 0.86, 0.84)), ((18.95, 13.55, 1.06), (0.48, 0.42, 0.36)),
        ((24.9, 14.6, 0.55), (1.2, 0.5, 0.5)), ((21.6, 13.9, 0.34), (1.0, 0.34, 0.32)), ((25.2, 16.4, 0.5), (0.4, 0.4, 0.4)), ((25.4, 17.0, 0.42), (24.4, 17.6, 0.38), 0.36, 0.33), ((24.4, 17.6, 0.38), (22.9, 17.55, 0.36), 0.33, 0.3), ((22.9, 17.55, 0.36), (21.5, 17.0, 0.36), 0.3, 0.26)],
        'Weave', FUR, voxel=0.11, smooth=5, faces=5200, paint=fur)
    for s, c in ((-1, (18.75, 14.55, 2.05)), (1, (19.95, 14.35, 2.05))):  # ears
        m.cyl(c, 0.40, 0.72, 'Weave', FUR, r2=0.05, seg=8, rot=(14, s * 14, 20)); m.toy('cyl', (c[0] - 0.02, c[1] - 0.17, c[2] - 0.04), 0.24, 0.5, 'Toy', '#d99a8a', r2=0.03, seg=8, rot=(14, s * 14, 20), fin=MATT)
    for s in (-1, 1):  # eyes that shine in the dark, whiskers
        c = Vector((19.02 + s * 0.36, 13.52 + s * 0.05 + 0.05, 1.42)); m.ball(c, (0.17, 0.10, 0.17), 'Glow', '#9fd84a', seg=14, alpha=0); m.toy('ball', c + Vector((-0.01, -0.075, 0)), (0.055, 0.05, 0.14), 'Toy', '#0c0c0c', seg=10, fin=CHINA)
        for i in range(3): m.toy('tube', [(18.92 + s * 0.24, 13.25, 1.02 + i * 0.05), (18.92 + s * 0.9, 13.05, 1.12 + i * 0.12), (18.92 + s * 1.5, 13.1, 1.05 + i * 0.2)], 0.012, 'Toy', '#f4f0e8', seg=3, fin=SATIN)
    m.toy('ball', (18.92, 13.16, 1.17), (0.11, 0.08, 0.08), 'Toy', '#c9707a', seg=10, fin=SATIN)
    m.toy('ring', (19.75, 14.55, 1.12), 0.80, 0.09, 'Toy', '#a81e22', rot=(62, 14, -30), seg=26, fin=SATIN); m.toy('ball', (19.35, 13.75, 0.42), 0.17, 'Toy', BRASS, seg=14, fin=GOLD)
