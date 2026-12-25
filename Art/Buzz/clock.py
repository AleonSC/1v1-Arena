"""The grandfather clock, open to anyone with wings. The pendulum and the great wheel are moving pieces: see pieces.py."""
from base import *

CASE, GILT = '#5a2f1c', '#d9a441'
X0, X1, Y0, Y1 = 33.1, 39.3, 0.35, 4.75
DIAL = (36.0, 4.72, 18.9, 2.72)   # x, y, z, how big


def gear(m, c, r, teeth, thick, col=GILT, rot=(90, 0, 0), spokes=5, rim=0.16, hub=0.22, fin=GOLD, mat='Toy', bite=0.09):
    """A clock wheel: a toothed rim, spokes and a hub. Flat before it is turned."""
    bm = bmesh.new(); n = teeth * 4; out, inn = [], []
    for z in (-thick / 2, thick / 2):
        out.append([bm.verts.new((math.cos(2 * math.pi * i / n) * (r + (bite if i % 4 in (1, 2) else 0)), math.sin(2 * math.pi * i / n) * (r + (bite if i % 4 in (1, 2) else 0)), z)) for i in range(n)])
        inn.append([bm.verts.new((math.cos(2 * math.pi * i / n) * (r - rim), math.sin(2 * math.pi * i / n) * (r - rim), z)) for i in range(n)])
    for i in range(n):
        j = (i + 1) % n
        for f in ((out[1][i], out[1][j], inn[1][j], inn[1][i]), (inn[0][i], inn[0][j], out[0][j], out[0][i]), (out[0][i], out[0][j], out[1][j], out[1][i]), (inn[1][i], inn[1][j], inn[0][j], inn[0][i])): bm.faces.new(f)
    m.add(bm, mat, col, at(c, rot), smooth=30, alpha=fin)
    with m.inside(at(c, rot)):
        for i in range(spokes):
            a = 2 * math.pi * i / spokes; w = Vector((math.cos(a), math.sin(a), 0)); L = r - rim * 0.6
            m.toy('box', w * L / 2, (L, min(0.18, r * 0.10), thick * 0.8), 'Toy', col, bevel=0.02, seg=1, rot=(0, 0, math.degrees(a)), fin=fin)
        m.toy('cyl', (0, 0, 0), hub, thick * 1.7, 'Toy', col, seg=20, bevel=0.03, fin=fin); m.toy('cyl', (0, 0, 0), hub * 0.4, thick * 2.6, 'Toy', '#b9bcc4', seg=12, fin=STEEL)


def Clock(m):
    m.part = 'Clock'; r = np.random.default_rng(51)
    xc, yc, w, d = (X0 + X1) / 2, (Y0 + Y1) / 2, X1 - X0, Y1 - Y0
    wood = lambda c, s, k=1.0, bev=0.05, **q: m.box(c, s, 'Grain', shade(CASE, k), bevel=bev, seg=2, **q)
    # The plinth, on feet
    for x in (X0 - 0.1, X1 + 0.1):
        for y in (Y0 + 0.3, Y1 + 0.2): m.lathe([(0.3, 0), (0.42, 0.15), (0.42, 0.3), (0.25, 0.45), (0.4, 0.6)], 'Grain', CASE, c=(x, y, 0), seg=16)
    wood((xc, yc + 0.1, 0.8), (w + 0.9, d + 0.7, 0.5)); wood((xc, yc + 0.05, 2.5), (w + 0.4, d + 0.35, 3.2)); wood((xc, yc + 0.1, 4.2), (w + 0.8, d + 0.6, 0.4), 1.1, 0.12)
    m.box((xc, Y1 + 0.26, 2.5), (w - 1.6, 0.1, 2.0), 'Grain', shade(CASE, 1.3), bevel=0.05, seg=1)
    # The trunk: sides, back, and a front that is all door; its floor has dust and a key on it
    for x in (X0 + 0.2, X1 - 0.2): wood((x, yc, 9.7), (0.4, d, 10.8))
    wood((xc, Y0 + 0.1, 13.3), (w - 0.5, 0.2, 18.0), 0.8)
    ox0, ox1, oz0, oz1 = 33.95, 38.75, 4.75, 14.5
    for x, a in ((X0 + 0.42, ox0 - X0), (X1 - 0.28, X1 - ox1)): wood((x if a > 0.8 else x, Y1 - 0.12, 9.7), (a if a > 0.3 else 0.5, 0.24, 10.8), 1.1)
    wood((xc, Y1 - 0.12, 14.8), (w - 0.2, 0.24, 0.6), 1.1)
    for x in (X0 - 0.02, X1 + 0.02):  # fluted corners
        for i in range(3): m.cyl((x + (0.12 if x < xc else -0.12), Y1 + 0.05 + (i - 1) * 0.0, 9.7), 0.16, 10.2, 'Grain', shade(CASE, 1.2), seg=12) if i == 1 else None
        for z in (4.7, 14.7): m.toy('cyl', (x + (0.12 if x < xc else -0.12), Y1 + 0.05, z), 0.24, 0.3, 'Toy', GILT, seg=14, bevel=0.04, fin=GOLD)
    with m.inside(at((ox0 + 0.02, Y1 + 0.06, 0), (0, 0, 118))):  # the door, wide open to the left
        W = ox1 - ox0; H = oz1 - oz0
        for x in (0.28, W - 0.28): wood((x, 0, oz0 + H / 2), (0.56, 0.22, H), 1.15)
        for z in (oz0 + 0.3, oz1 - 0.3): wood((W / 2, 0, z), (W, 0.22, 0.6), 1.15)
        m.box((W / 2, 0, oz0 + H / 2), (W - 1.1, 0.05, H - 1.1), 'Glass', '#d6e6ea'); m.toy('ball', (W - 0.25, 0.2, 9.6), 0.13, 'Toy', GILT, fin=GOLD, seg=12)
    m.toy('ring', (34.7, 3.6, 4.46), 0.16, 0.035, 'Toy', GILT, fin=GOLD, seg=16); m.toy('tube', [(34.85, 3.6, 4.46), (35.6, 3.75, 4.46)], 0.035, 'Toy', GILT, fin=GOLD, seg=6); m.toy('box', (35.5, 3.68, 4.46), (0.12, 0.24, 0.05), 'Toy', GILT, fin=GOLD)
    m.label((37.6, Y0 + 0.215, 8.2), (1.9, 2.5), 'gears', rot=(0, 4, 180)); m.label((34.5, Y0 + 0.215, 11.6), (1.1, 1.1), 'button', rot=(0, 0, 180))
    # Weights on their chains, chime rods
    for x, y, z, l in ((38.25, 1.35, 9.0, 2.4), (34.1, 1.25, 6.2, 2.4), (34.05, 1.3, 13.6, 1.4)):
        if near((x, y, z)) < 0.95: print('weight in the way', x, y, z, near((x, y, z)))
        m.toy('cyl', (x, y, z), 0.33, l, 'Toy', GILT, seg=22, bevel=0.06, fin=GOLD); m.toy('ring', (x, y, z + l / 2 + 0.1), 0.1, 0.03, 'Toy', GILT, rot=(90, 0, 0), seg=12, fin=GOLD); links(m, (x, y, z + l / 2 + 0.2), (x, y, 15.6))
    for i in range(5): m.toy('tube', [(38.65 - i * 0.0, 0.75 + i * 0.24, 14.9), (38.65, 0.75 + i * 0.24, 9.6 + i * 0.8)], 0.035, 'Toy', '#b7a27a', seg=6, fin=GOLD)
    works(m, r)
    # The hood: its sides, a front with a round hole and the dial round it, mouldings and a crown
    z0, z1 = 15.0, 22.3
    for x in (X0 - 0.15, X1 + 0.15): wood((x, yc + 0.1, (z0 + z1) / 2), (0.35, d + 0.5, z1 - z0), 1.05)
    for z, o, h in ((z0, 0.55, 0.35), (z1, 0.6, 0.4), (z1 + 0.35, 0.95, 0.3)):  # frames, so that the middle stays open
        if z > z0: wood((xc, yc + 0.15, z), (w + 2 * o, d + 2 * o * 0.8, h), 1.15, 0.1)
        else:
            for y in (Y1 + 0.35, ): wood((xc, y, z), (w + 2 * o, 0.5, h), 1.15, 0.1)
            for x in (X0 - 0.3, X1 + 0.3): wood((x, yc, z), (0.6, d + 0.4, h), 1.15, 0.1)
    x, y, z, R = DIAL
    front(m, x, y + 0.02, z, R * 0.985, X0 - 0.1, X1 + 0.1, z0 + 0.15, z1 - 0.15)
    dial(m, x, y + 0.12, z, R)
    for s in (-1, 1): m.lathe([(0.24, 0), (0.24, 0.2), (0.14, 0.3), (0.17, 3.2), (0.14, 6.2), (0.24, 6.35), (0.24, 6.6)], 'Grain', shade(CASE, 1.3), c=(xc + s * (w / 2 + 0.25), Y1 + 0.5, z0 + 0.25), seg=16); [m.toy('ring', (xc + s * (w / 2 + 0.25), Y1 + 0.5, z0 + q), 0.19, 0.05, 'Toy', GILT, seg=16, fin=GOLD) for q in (0.55, 6.5)]
    for s in (-1, 1):  # a broken pediment with a ball
        m.cloth(lambda u, v, s=s: (xc + s * (0.7 + u * 3.0), Y1 + 0.7 - v * 1.2, z1 + 0.5 + 0.9 * math.sin((1 - u) * 1.45) ** 1.3 - 0.0), 18, 1, 'Grain', shade(CASE, 1.2), thick=0.24)
        m.toy('lathe', [(0.12, 0), (0.18, 0.1), (0.08, 0.2), (0.26, 0.45), (0.2, 0.75), (0.06, 0.95), (0.03, 1.25)], 'Toy', GILT, c=(xc + s * (w / 2 + 0.55), Y1 + 0.3, z1 + 0.5), seg=16, fin=GOLD)
    m.toy('ball', (xc, Y1 + 0.2, z1 + 1.0), 0.42, 'Toy', GILT, seg=20, fin=GOLD)
    m.lamp((36.2, 2.4, 5.6), 16, 0.3, '#ffbf73'); m.lamp((38.2, 1.0, 15.6), 14, 0.25, '#ffc27a'); m.lamp((34.4, 4.1, 21.2), 12, 0.25, '#ffd29a')
    string(m, [(33.7, 0.75, 14.8), (33.72, 0.7, 11.8), (33.72, 0.75, 8.8), (33.74, 0.75, 5.2)], 0.8, 0.05, sag=0, start=1); string(m, [(38.6, 0.72, 5.0), (38.62, 0.75, 9.0)], 0.8, 0.05, sag=0, start=3)


def links(m, a, b, r=0.022, long=0.17):
    a, b = Vector(a), Vector(b); n = max(1, int((b - a).length / (long * 0.72)))
    for i in range(n): m.toy('ring', a.lerp(b, (i + 0.5) / n), long * 0.32, r, 'Toy', GILT, seg=8, sides=4, rot=(90, 0, 90 * (i % 2)), fin=GOLD)


def front(m, x, y, z, R, x0, x1, z0, z1):
    """The board the dial sits on, with a round hole."""
    bm = bmesh.new(); n = 48; ring, rim = [], []
    for i in range(n):
        a = 2 * math.pi * i / n; c, s = math.cos(a), math.sin(a); t = min((x1 - x) / c if c > 1e-6 else (x0 - x) / c if c < -1e-6 else 1e9, (z1 - z) / s if s > 1e-6 else (z0 - z) / s if s < -1e-6 else 1e9)
        ring.append((x + c * R * 0.62, z + s * R * 0.62)); rim.append((x + c * t, z + s * t))
    # Corners: pull the nearest rays out into them.
    for cx, cz in ((x0, z0), (x1, z0), (x1, z1), (x0, z1)): i = min(range(n), key=lambda k: (rim[k][0] - cx) ** 2 + (rim[k][1] - cz) ** 2); rim[i] = (cx, cz)
    v = [[[bm.verts.new((p[0], y + d, p[1])) for p in q] for q in (ring, rim)] for d in (-0.1, 0.1)]
    for i in range(n):
        j = (i + 1) % n; bm.faces.new((v[1][0][i], v[1][1][i], v[1][1][j], v[1][0][j])); bm.faces.new((v[0][0][j], v[0][1][j], v[0][1][i], v[0][0][i])); bm.faces.new((v[0][0][i], v[1][0][i], v[1][0][j], v[0][0][j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, 'Grain', shade(CASE, 1.25), None, smooth=30)


def dial(m, x, y, z, R):
    """A ring of numbers with nothing in it. It is seen from inside the room (+y), and through its back from inside the clock."""
    import textures
    X, Y, w, h = textures.PRINTS['dial']; S = textures.SHEET; bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv'); n = 64; r0, r1 = 0.574, 0.975
    for i in range(n):
        q = []
        for a, r in ((i, r0), (i, r1), (i + 1, r1), (i + 1, r0)): t = 2 * math.pi * a / n; q.append((math.cos(t) * r, math.sin(t) * r))
        for flip in (0, 1):
            f = bm.faces.new([bm.verts.new((x - c * R, y + (-0.03 if flip else 0.03), z + s * R)) for c, s in (q[::-1] if flip else q)])
            for l, (c, s) in zip(f.loops, q[::-1] if flip else q): l[lay].uv = ((X + w * (0.5 + c * 0.5)) / S, 1 - (Y + h * (0.5 - s * 0.5)) / S)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    m.add(bm, 'Print', '#ffffff', None, smooth=1, uv='own')
    for r, t in ((R * r0, 0.07), (R * 0.985, 0.13)): m.toy('ring', (x, y, z), r, t, 'Toy', GILT, seg=64, rot=(90, 0, 0), fin=GOLD)
    # The hands: five to twelve. What holds them comes down from above.
    for ang, L, wd in ((-30 * 5 / 60 + 0, R * 0.62, 0.19), (30.0, R * 0.90, 0.13)):
        pts = [(0, -0.16), (L * 0.55, -wd / 2), (L * 0.72, -wd * 1.3), (L * 0.86, -wd * 0.4), (L, 0), (L * 0.86, wd * 0.4), (L * 0.72, wd * 1.3), (L * 0.55, wd / 2), (0, 0.16)]
        with m.inside(at((x, y + 0.14, z), (0, ang - 90, 0))): m.slab(pts, 0.05, 'Toy', '#17141c', at((0, 0.03, 0), (90, 0, 0)), alpha=SATIN)
    m.toy('cyl', (x, y + 0.13, z), 0.20, 0.22, 'Toy', GILT, seg=20, rot=(90, 0, 0), bevel=0.04, fin=GOLD); m.toy('box', (x, y - 0.10, z + R * 0.45), (0.16, 0.07, R * 0.92), 'Toy', GILT, bevel=0.02, seg=1, fin=GOLD); m.toy('cyl', (x, y - 0.0, z), 0.09, 0.3, 'Toy', SILVER, seg=12, rot=(90, 0, 0), fin=STEEL)


def works(m, r):
    """The movement: plates, pillars and all the wheels that do not get in the way."""
    for y in (2.35, 4.45):  # what is left of the plates: a skeleton
        for x in (34.0, 38.6): m.toy('box', (x, y, 18.2), (0.34, 0.12, 6.4), 'Toy', GILT, bevel=0.03, seg=1, fin=GOLD)
        for z in (15.35, 21.3): m.toy('box', (36.3, y, z), (4.8, 0.12, 0.34), 'Toy', GILT, bevel=0.03, seg=1, fin=GOLD) if not (z < 16 and y < 3) else m.toy('box', (37.6, y, z), (2.0, 0.12, 0.34), 'Toy', GILT, bevel=0.03, seg=1, fin=GOLD)
    for x, z in ((34.0, 15.35), (38.6, 15.35), (34.0, 21.3), (38.6, 21.3)): m.toy('lathe', [(0.16, 0), (0.12, 0.15), (0.09, 0.4), (0.13, 1.05), (0.09, 1.7), (0.12, 1.95), (0.16, 2.1)], 'Toy', GILT, c=(x, 2.35, z), rot=(-90, 0, 0), seg=14, fin=GOLD)
    for c, R, n, th, sp in (((38.0, 2.9, 20.4), 1.05, 30, 0.12, 4), ((34.2, 2.85, 20.2), 0.8, 24, 0.12, 4), ((36.4, 2.7, 21.6), 0.62, 18, 0.12, 4), ((38.9, 3.3, 18.3), 0.75, 22, 0.12, 5), ((33.7, 1.6, 17.6), 1.05, 30, 0.12, 5), ((38.2, 1.5, 17.6), 1.25, 34, 0.14, 5), ((36.8, 1.2, 20.0), 1.1, 32, 0.12, 5), ((35.0, 1.1, 21.3), 0.7, 20, 0.12, 4)):
        g = near(c, R + 0.1)
        if g < 0.45: print('wheel in the way', c, round(g, 2)); continue
        gear(m, c, R, n, th, spokes=sp, rim=0.14 + R * 0.05, hub=0.12 + R * 0.05, col=shade(GILT, r.uniform(0.85, 1.08)))
    m.toy('cyl', (38.0, 1.6, 15.75), 0.42, 1.0, 'Toy', GILT, rot=(90, 0, 0), seg=24, bevel=0.04, fin=GOLD)
    m.toy('ball', (38.1, 0.9, 21.7), (0.7, 0.35, 0.7), 'Toy', '#c9ccd2', seg=20, fin=STEEL)  # the bell, and its hammer
    m.toy('tube', [(37.0, 0.9, 20.6), (37.1, 0.9, 21.7)], 0.04, 'Toy', SILVER, seg=6, fin=STEEL); m.toy('ball', (37.1, 0.9, 21.75), 0.14, 'Toy', GILT, seg=10, fin=GOLD)
    # The arbors of what moves
    m.toy('cyl', (36.75, 3.0, 17.0), 0.10, 1.4, 'Toy', SILVER, rot=(90, 0, 0), seg=12, fin=STEEL); m.toy('cyl', (36.0, 2.7, 16.6), 0.09, 0.9, 'Toy', SILVER, rot=(90, 0, 0), seg=12, fin=STEEL)
