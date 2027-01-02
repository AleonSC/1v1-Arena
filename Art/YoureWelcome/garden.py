"""The garden: ground, house, fence, sheds, trees and everything that doesn't move. Where things are comes from garden.json, which
Unity writes from Sim/Garden.cs. The grass on the lawn isn't here, it's made by the game (CatsGrass.cs)."""
from bench import *

X, Z, FENCE = PLAN['x'], PLAN['z'], PLAN['fence']
(PX, PZ), (PRX, PRZ) = PLAN['pond']
DX0, DX1, DZ, DH = PLAN['deck']
MSM = 'Custom Story Maker/'
GREENS = ('#6d8f3a', '#7f9f45', '#5c7f35', '#8fa84e')


def pool(x, z):
    return math.hypot((x - PX) / PRX, (z - PZ) / PRZ)


def inside(r, x, z, grow=0.0):
    return r[0] - grow < x < r[2] + grow and r[1] - grow < z < r[3] + grow


def path(x, z):
    """How trodden the lawn is: from the deck's step to the pond, the shed and the washing line."""
    best = 9
    for way in (((-1.5, 7.6), (-2.4, 4.4), (-6.0, 0.6), (-8.2, -3.4)), ((-1.5, 7.6), (3.0, 5.6), (7.6, 4.9), (10.9, 5.6)), ((-2.4, 4.4), (-0.9, -1.6), (-2.6, -5.0), (-3.6, -8.2))):
        for a, b in zip(way, way[1:]):
            a, b, p = np.array(a), np.array(b), np.array((x, z))
            t = np.clip((p - a) @ (b - a) / ((b - a) @ (b - a)), 0, 1)
            best = min(best, np.linalg.norm(p - a - (b - a) * t))
    return best


def ground():
    p = Piece('Ground'); p.part = 'Ground'
    step = 0.25
    xs, zs = np.arange(-19, 19.01, step), np.arange(-15, 12.51, step)
    vs, cs = [], []
    for z in zs:
        for x in xs:
            q = pool(x, z)
            y = -0.02 + 0.012 * rough((x, z, 0), 1.7)
            if q < 1.25:
                y = min(y, -0.02 - 0.42 * max(0, 1.04 - q) ** 0.6)
            out = max(abs(x) - X, -Z - z, 0)
            n, m = rough((x, z, 3), 2.6), rough((x, z, 9), 0.7)
            c = mix(GRASS, GRASS_DRY, 0.30 + 0.35 * n + 0.18 * m)
            soil = 0.0
            for b in PLAN['beds'] + PLAN['flowers']:
                if inside(b, x, z, 0.02):
                    soil = 1.0
            for t, r in ((PLAN_PROP['Tree'][0]['at'], 0.75), (PLAN_PROP['Tree'][1]['at'], 0.65), (PLAN['crumbs'][0][::2], 0.35)):
                soil = max(soil, 1.2 - math.hypot(x - t[0], z - t[1]) / r + 0.3 * m)
            soil = max(soil, 0.75 - (path(x, z) - 0.10) / 0.22 + 0.45 * m)
            if inside((DX0, DZ, DX1, Z), x, z, 0.12) or z > Z - 0.35:
                soil = 1.0
            s = PLAN_PROP['Shed'][0]['at']
            if abs(x - s[0]) < 2.2 and abs(z - s[1]) < 2.3:
                soil = 1.0
            c = mix(c, mix(SOIL, '#7a6248', 0.4 + 0.5 * n), max(0, min(1, soil)))
            if q < 1.15:
                c = mix(c, mix('#4a4636', '#2f3a30', max(0, min(1, (1 - q) * 2.4))), min(1, (1.15 - q) * 8))
            vs.append((x, y, z)); cs.append(c)
    w = len(xs)
    fs = [(j * w + i, (j + 1) * w + i, (j + 1) * w + i + 1, j * w + i + 1) for j in range(len(zs) - 1) for i in range(w - 1)]
    lookup = {tuple(round(k, 4) for k in G(*v)): c for v, c in zip(vs, cs)}
    p.mesh([G(*v) for v in vs], fs, 'Earth', lambda v: lookup.get((round(v.x, 4), round(v.y, 4), round(v.z, 4)), (0.4, 0.5, 0.25)), smooth=80)
    return p


PLAN_PROP = {}
for q in PLAN['props']:
    PLAN_PROP.setdefault(q['what'], []).append(q)


def stones():
    """Stepping stones, the pond's rim, what edges the beds, and pebbles about."""
    p = Piece('Stones'); p.part = 'Stones'
    k = 0
    for (a, b, n) in (((-1.5, 7.3), (-2.4, 4.4), 5), ((-2.4, 4.4), (-6.0, 0.6), 8), ((-6.0, 0.6), (-8.3, -3.2), 7)):
        for i in range(n):
            t = i / n; k += 1
            x, z = a[0] + (b[0] - a[0]) * t + 0.12 * (chance(k, 1) - 0.5), a[1] + (b[1] - a[1]) * t + 0.12 * (chance(k, 2) - 0.5)
            r = 0.19 + 0.05 * chance(k, 3)
            out = [(math.cos(6.283 * j / 9) * r * (0.85 + 0.3 * chance(k, j)), math.sin(6.283 * j / 9) * r * 0.85 * (0.85 + 0.3 * chance(k, j + 20))) for j in range(9)]
            p.slab(out, 0.045, 'Stone', worn(mix('#9a948a', '#7f7a72', chance(k, 5)), 0.12, 0.2, k), G(x, -0.02, z), bevel=0.012) if False else p.slab(out, 0.045, 'Stone', worn(mix('#9a948a', '#7f7a72', chance(k, 5)), 0.12, 0.2, k), Matrix.Translation(G(x, -0.02, z)), bevel=0.012)
    n = 26
    for i in range(n):
        a = 6.283 * (i + 0.3 * chance(i, 9)) / n
        r = 1.10 + 0.04 * chance(i, 4)
        s = 0.17 + 0.09 * chance(i, 6)
        p.blob([(G(PX + math.cos(a) * PRX * r, 0.0, PZ + math.sin(a) * PRZ * r), (s * 1.15, s * 0.9, 0.07 + 0.035 * chance(i, 7)), (0, 0, -math.degrees(a) + 90 + 20 * chance(i, 3)))], 'Stone', worn(mix('#a39d92', '#77736c', chance(i, 8)), 0.14, 0.2, i), voxel=0.03, smooth=3, faces=130, rough=0.05)
    for b in PLAN['beds']:
        for x0, z0, x1, z1 in ((b[0], b[1], b[2], b[1]), (b[0], b[3], b[2], b[3]), (b[0], b[1], b[0], b[3]), (b[2], b[1], b[2], b[3])):
            c = G((x0 + x1) / 2, 0.055, (z0 + z1) / 2)
            p.box(c, (max(0.05, abs(x1 - x0) + 0.05), max(0.05, abs(z1 - z0) + 0.05), 0.15), 'Wood', worn(TIMBER, 0.16, 0.4, 3, 0.3, '#5b4a36', 0.1), 0.008, cuts=2)
    for i in range(130):
        x, z = -X + 2 * X * chance(i, 11), -Z + 2 * Z * chance(i, 12)
        near = path(x, z)
        if near > 0.5 and chance(i, 13) > 0.12 or pool(x, z) < 1.2 or inside((DX0, DZ - 0.6, DX1, Z), x, z):
            continue
        s = 0.012 + 0.022 * chance(i, 14)
        p.ball(G(x, 0.0, z), (s * 1.3, s, s * 0.7), 'Stone', mix('#a8a196', '#6f6a62', chance(i, 15)), seg=6, rot=(0, 0, 90 * chance(i, 16)))
    return p


def soil():
    """The beds, heaped up a little."""
    p = Piece('Soil'); p.part = 'Soil'
    for n, b in enumerate(PLAN['beds'] + PLAN['flowers']):
        raised = n < len(PLAN['beds'])
        w, d = b[2] - b[0], b[3] - b[1]
        nx, nz = max(3, int(w / 0.14)), max(3, int(d / 0.14))
        vs, fs = [], []
        for j in range(nz + 1):
            for i in range(nx + 1):
                x, z = b[0] + w * i / nx, b[1] + d * j / nz
                edge = min(i, nx - i, 2) / 2 * min(j, nz - j, 2) / 2
                y = (0.085 + 0.02 * edge if raised else 0.05 * edge) + (0.014 * rough((x, z, n), 0.16) + 0.012 * math.sin(x * 21 if raised else 0) * raised) * edge
                vs.append(G(x, y, z))
        for j in range(nz):
            for i in range(nx):
                a = j * (nx + 1) + i
                fs.append((a, a + nx + 1, a + nx + 2, a + 1))
        p.mesh(vs, fs, 'Earth', lambda v: mix(SOIL, '#3f2f24', 0.5 + 0.5 * rough(v, 0.25, 4)), smooth=60)
    return p


def deck():
    p = Piece('Deck'); p.part = 'Deck'
    n = 20
    wide = (Z - DZ) / n
    for i in range(n):
        z = DZ + wide * (i + 0.5)
        c = mix('#a88a66', '#8a7052', chance(i, 41))
        x = DX0
        while x < DX1 - 0.01:
            long = min(DX1 - x, 2.2 + 1.6 * chance(i, x))
            p.box(G(x + long / 2, DH - 0.014, z), (long - 0.006, wide - 0.012, 0.028), 'Wood', worn(kit.shade(c, 0.92 + 0.16 * chance(i, x, 2)), 0.10, 0.5, i), 0.004)
            x += long
    for i in range(3):
        p.box(G((DX0 + DX1) / 2, DH - 0.075 - 0.095 * i, DZ + 0.02), (DX1 - DX0, 0.03, 0.09), 'Wood', worn('#8f7557', 0.12, 0.5, i + 4, 0.35), 0.005, cuts=1)
        for x in (DX0 + 0.015, DX1 - 0.015):
            p.box(G(x, DH - 0.075 - 0.095 * i, (DZ + Z) / 2), (0.03, Z - DZ, 0.09), 'Wood', worn('#8f7557', 0.12, 0.5, i + 8, 0.35), 0.005)
    p.box(G(-1.5, DH / 2 - 0.02, DZ - 0.2), (3.0, 0.4, 0.04), 'Wood', worn('#9a7d5a', 0.12, 0.5, 5), 0.006, cuts=1)
    p.box(G(-1.5, 0.05, DZ - 0.03 - 0.33), (2.96, 0.03, 0.12), 'Wood', worn('#80684c', 0.12, 0.5, 6, 0.4), 0.004)
    # A doormat, for gifts.
    p.box(G(-1.5, DH + 0.006, 10.45), (0.95, 0.55, 0.014), 'Cloth', worn('#8a6a45', 0.12, 0.1, 2), 0.004)
    return p


def window(p, x, y, wide, high, z, lit='#ffcf87', cross=True):
    p.box(G(x, y, z + 0.05), (wide, 0.03, high), 'Glass', '#2b3338')
    p.quad([G(x + wide / 2, y - high / 2, z + 0.10), G(x - wide / 2, y - high / 2, z + 0.10), G(x - wide / 2, y + high / 2, z + 0.10), G(x + wide / 2, y + high / 2, z + 0.10)][::-1], 'Paint', '#57493c')
    f = 0.075
    for a, b, w, h in ((x - wide / 2, y, f, high + 2 * f), (x + wide / 2, y, f, high + 2 * f), (x, y + high / 2 + 0.01, wide, f), (x, y - high / 2 - 0.01, wide + 0.16, f)):
        p.box(G(a, b, z - 0.005), (w, 0.07 if h > w else 0.09, h), 'Paint', worn(WHITE, 0.05, 0.5), 0.008)
    if cross:
        p.box(G(x, y, z + 0.01), (0.03, 0.04, high), 'Paint', WHITE, 0.004); p.box(G(x, y + high * 0.16, z + 0.01), (wide, 0.04, 0.03), 'Paint', WHITE, 0.004)
    for s in (-1, 1):  # curtains
        p.box(G(x + s * wide * 0.36, y, z + 0.075), (wide * 0.26, 0.02, high), 'Cloth', worn('#c9705a', 0.12, 0.1), 0)


def house():
    """The back of the house, in clapboard, with a glass door onto the deck."""
    p = Piece('House'); p.part = 'House'
    high, z = 3.0, Z + 0.05
    openings = [(-1.5, 1.35, 1.75, 2.1), (-4.4, 1.75, 1.3, 1.15), (1.5, 1.75, 1.2, 1.15), (5.4, 1.75, 1.3, 1.15), (9.3, 1.75, 1.3, 1.15), (-9.0, 1.75, 1.5, 1.15), (-12.4, 1.75, 1.0, 1.15)]
    row = 0.15
    for i in range(int(high / row)):
        y0 = i * row
        cuts = sorted((x - w / 2, x + w / 2) for x, y, w, h in openings if y - h / 2 < y0 + row * 0.6 and y + h / 2 > y0 + row * 0.4)
        a = -X - 1.2
        for lo, hi in cuts + [(X + 1.2, X + 1.2)]:
            if lo - a > 0.05:
                tone = worn(kit.shade(CLAPBOARD, 0.95 + 0.08 * chance(i, a)), 0.05, 0.8, i, 0.35, '#7d7a5a', 0.6)
                c = G((a + lo) / 2, y0 + row / 2, z + 0.02)
                p.box(c, (lo - a, 0.035, row + 0.012), 'Paint', tone, 0, rot=(-6, 0, 0), cuts=0)
            a = hi
    for x, y, w, h in openings[1:]:
        window(p, x, y, w, h, z)
    # The glass door: two wings, one a bit open.
    x, y, w, h = openings[0]
    p.box(G(x, 1.5, z + 1.0), (w + 1.2, 0.05, 3.0), 'Paint', '#8a6b4c'); p.box(G(x, y + h / 2 + 0.1, z + 0.56), (w + 0.4, 1.0, 0.05), 'Paint', '#8a7a62')
    for s in (-1, 1): p.box(G(x + s * (w / 2 + 0.1), 1.5, z + 0.56), (0.05, 1.0, 3.0), 'Paint', '#7a5f45')
    p.box(G(x, DH - 0.01, z + 0.45), (w, 0.9, 0.02), 'Wood', '#8a6a4a')
    p.box(G(x + 0.45, 0.62, z + 0.75), (0.6, 0.3, 0.62), 'Wood', worn('#7a5638', 0.1, 0.4), 0.01); p.box(G(x + 0.45, 1.05, z + 0.72), (0.2, 0.2, 0.26), 'Glow', '#ffce86', 0.03)
    for s in (-1, 1):
        for a, b, ww, hh in ((x + s * w / 2 * 0.98, y, 0.09, h + 0.09), (x + s * 0.045, y, 0.08, h), (x + s * w / 4, y + h / 2, w / 2, 0.1), (x + s * w / 4, y - h / 2 + 0.08, w / 2, 0.16)):
            if s < 0 or True:
                p.box(G(a, b, z - 0.01), (ww, 0.06 if hh > ww else 0.075, hh), 'Paint', worn(WHITE, 0.05, 0.5), 0.008)
        p.box(G(x + s * w / 4, y + 0.03, z), (w / 2 - 0.15, 0.012, h - 0.25), 'Glass', '#2b3338')
    # Roof, gutter, downpipe, lamp.
    for i in range(9):
        y0, z0 = high - 0.12 + i * 0.20, z - 0.55 + i * 0.30
        c = kit.shade(ROOF, 0.92 + 0.15 * chance(i, 71))
        p.box(G(0, y0, z0 + 0.15), (2 * X + 3, 0.40, 0.045), 'Clay', worn(c, 0.12, 0.5, i), 0.008, rot=(-33.7, 0, 0), cuts=0)
    p.box(G(0, high - 0.10, z - 0.52), (2 * X + 3, 0.03, 0.2), 'Paint', WHITE, 0.006)
    p.box(G(0, high - 0.03, z - 0.27), (2 * X + 3, 0.55, 0.02), 'Paint', kit.shade(WHITE, 0.8))
    p.tube([G(-X - 1.5, high - 0.05, z - 0.60), G(X + 1.5, high - 0.05, z - 0.60)], 0.055, 'Metal', '#8f9698', seg=8)
    for x in (3.35, -7.4):
        p.tube([G(x, high - 0.1, z - 0.60), G(x, high - 0.35, z - 0.05), G(x, 0.05, z - 0.05)], 0.035, 'Metal', '#8f9698', seg=8)
    for x in (-2.75, -0.25):
        p.box(G(x, 2.15, z - 0.06), (0.1, 0.1, 0.05), 'Metal', '#33363a', 0.01); p.lathe([(0.05, 0), (0.075, 0.13), (0.03, 0.2), (0, 0.2)], 'Glow', '#ffd89a', c=G(x, 1.95, z - 0.12), seg=10)
        p.lathe([(0.09, 0.13), (0.03, 0.22), (0, 0.22)], 'Metal', '#33363a', c=G(x, 1.955, z - 0.12), seg=10)
    return p


def ivy():
    """What climbs: ivy on the house, a rose over the shed."""
    p = Piece('Ivy'); p.part = 'Ivy'
    z = Z
    lumps = [((x + 0.3 * (chance(i, 3) - 0.5), 0.35 + y, z), (0.42, 0.36, 0.13)) for i, (x, y) in enumerate(
        [(-6.6, 0), (-6.9, 0.5), (-6.5, 1.0), (-6.9, 1.5), (-6.4, 2.0), (-5.8, 2.35), (-7.3, 2.2), (-5.2, 2.4), (6.9, 0), (6.7, 0.5), (7.1, 1.0), (6.8, 1.5), (7.2, 2.0), (7.8, 2.4), (6.4, 2.4), (8.3, 2.3), (3.3, 0.1), (3.5, 0.6)])]
    leaves(p, lumps, 4200, ('#4f7a35', '#5e8b3c', '#416a30', '#7d9a45'), 0.125, 4, inside=0.36, deep=0.8)
    return p


def fence():
    """Boards all round, a bit weathered, no two quite alike; from the stored board fence, made into ours."""
    p = Piece('Fence'); p.part = 'Fence'
    one = stored('RE4R/Board fence', {'Frame wood': ('Wood', worn('#7d6348', 0.14, 0.5, 2, 0.4, '#5a5a3a', 0.3)), 'Plank': ('Wood', worn('#a3815c', 0.16, 0.35, 5, 0.45, '#5f6040', 0.35))})
    high = FENCE / 1.88
    def run(x0, z0, x1, z1, turned):
        long = math.hypot(x1 - x0, z1 - z0); n = round(long / 3.0)
        for i in range(n):
            t = (i + 0.5) / n
            m = Matrix.Translation(G(x0 + (x1 - x0) * t, 0, z0 + (z1 - z0) * t)) @ spun(turned) @ kit.scale(long / n / 3.6, 1.0, high)
            tone = 0.90 + 0.2 * chance(i, x0, z0)
            p.merge(one, m, part='Fence', tint=(tone, tone * (0.97 + 0.06 * chance(i, 5)), tone * (0.94 + 0.12 * chance(i, 6))))
    run(-X - 0.05, Z + 0.1, -X - 0.05, -Z - 0.05, 90); run(X + 0.05, -Z - 0.05, X + 0.05, Z + 0.1, 270); run(-X - 0.05, -Z - 0.05, X + 0.05, -Z - 0.05, 0)
    # A cap along the top, for cats.
    for c, s in ((G(-X - 0.05, FENCE - 0.012, 0), (0.11, 2 * Z + 0.2, 0.026)), (G(X + 0.05, FENCE - 0.012, 0), (0.11, 2 * Z + 0.2, 0.026)), (G(0, FENCE - 0.012, -Z - 0.05), (2 * X + 0.2, 0.11, 0.026))):
        p.box(c, s, 'Wood', worn('#92744f', 0.14, 0.6, 9), 0.006, cuts=3)
    return p


def holes():
    """Where mice live: gnawed arches, black inside."""
    p = Piece('Holes'); p.part = 'Holes'
    for n, ((x, z), way) in enumerate(PLAN['holes']):
        m = Matrix.Translation(G(x, 0, z)) @ spun(way)
        pts = [(0.075 * math.cos(math.pi * i / 12) * (1 + 0.08 * chance(n, i)), 0.004 + 0.105 * math.sin(math.pi * i / 12) ** 0.7 * (1 + 0.1 * chance(n, i, 2))) for i in range(13)]
        # black, a hand's breadth out so that nothing it's in can hide it
        p.mesh([m @ Vector((a, -0.022, b)) for a, b in pts], [tuple(range(12, -1, -1))], 'Plain', '#050403', gloss=0.0, smooth=0)
        rim = [m @ Vector((a * 1.08, -0.02, b * 1.06)) for a, b in pts]
        p.tube(rim, [0.012 + 0.006 * chance(n, i, 4) for i in range(13)], 'Wood', '#8a6a48', seg=5)
    return p


def shed():
    p = Piece('Shed'); p.part = 'Shed'
    (x, z) = PLAN_PROP['Shed'][0]['at']
    red, white = worn(SHED_RED, 0.10, 0.7, 2, 0.35, '#5b4a36', 0.35), worn(WHITE, 0.06, 0.6)
    m = put(x, z, 180) @ kit.scale(0.84, 0.69, 0.75)
    stored(MSM + 'Garage', {'Concrete': ('Stone', worn('#8f8a80', 0.1, 0.6)), 'Planks': ('Wood', red), 'Shingles': ('Clay', worn('#5d5a57', 0.12, 0.4)), 'Paint 1C1C1E': ('Plain', '#26262a')}, m, into=p, part='Shed', skip=('Rolling door',))
    # Corner boards, a trim round the doorway, and what's kept in there.
    for sx in (-1, 1):
        for sz in (-1, 1):
            p.box(G(x + sx * 2.10, 1.12, z + sz * 2.21), (0.10, 0.10, 2.24), 'Paint', white, 0.008)
        p.box(G(x + sx * 1.29, 0.95, z - 2.23), (0.09, 0.06, 1.9), 'Paint', white, 0.008)
    p.box(G(x, 1.93, z - 2.23), (2.67, 0.06, 0.11), 'Paint', white, 0.008)
    p.box(G(x + 1.55, 0.26, z - 0.35), (0.66, 1.22, 0.50), 'Wood', worn('#75563a', 0.14, 0.4, 3), 0.02, cuts=1)
    for zz in (-0.75, 0.05):
        p.box(G(x + 1.55, 0.265, z + zz), (0.68, 0.05, 0.52), 'Metal', '#3f4247', 0.004)
    # A rake, a spade and a broom against the wall.
    for i, (a, col) in enumerate(((-1.0, '#8a4a3a'), (-0.6, '#5a6a72'), (-0.25, '#b08a4a'))):
        p.tube([G(x - 1.70, 0.05, z + a), G(x - 1.90, 1.55, z + a - 0.08)], 0.016, 'Wood', '#a37c52', seg=6)
        p.box(G(x - 1.70, 0.1, z + a), (0.03, 0.26, 0.2), ('Metal', 'Metal', 'Cloth')[i], col, 0.006)
    return p


def greenhouse():
    p = Piece('Greenhouse'); p.part = 'Greenhouse'
    (x, z) = PLAN_PROP['Greenhouse'][0]['at']
    # The file's door looks along -y; ours is to the west.
    m = put(x, z, 270) @ kit.scale(0.8, 0.8, 0.8)
    g = Piece('tmp'); stored(MSM + 'Greenhouse', {'Planks': ('Wood', worn(TIMBER, 0.14, 0.4)), 'Leaves': ('Leaf', '#5e8c3e'), 'Dirt': ('Earth', SOIL)}, into=g, part='Greenhouse')
    g.bins.pop(('Greenhouse', 'Leaf')); g.gloss.pop(('Greenhouse', 'Leaf'))  # tomatoes with real leaves instead
    for i, bz in enumerate((2.2, 1.28, 0.4, -0.5, -1.38)):
        for s in (-1, 1):
            c = (s * 1.3, 0.62, -bz)
            leaves(g, [((c[0], 0.86, c[2]), (0.26, 0.24, 0.26)), ((c[0] + 0.05, 1.22, c[2] - 0.04), (0.20, 0.24, 0.20)), ((c[0], 1.55, c[2]), (0.12, 0.16, 0.12))], 110, ('#5f8f3e', '#79a64a', '#4d7a36'), 0.15, i * 2 + s, inside=0)
            g.tube([G(*c), G(c[0], 1.7, c[2])], 0.012, 'Wood', '#b99a62', seg=5)
            for j in range(4):
                a = 6.283 * chance(i, j, s); g.ball(G(c[0] + 0.2 * math.cos(a), 0.85 + 0.17 * j, c[2] + 0.2 * math.sin(a)), 0.045, 'Skin', ('#d9432f', '#e0762f', '#8fae4a')[int(3 * chance(i, j, 9))], seg=9)
    glass = g.bins.pop(('Greenhouse', 'Glass')); shine = g.gloss.pop(('Greenhouse', 'Glass'))
    p.merge(g, m, part='Greenhouse')
    h = Piece('tmp2'); h.bins[('Panes', 'Glass')] = glass; h.gloss[('Panes', 'Glass')] = shine
    q = Piece('Panes'); q.merge(h, m, part='Panes')
    return p, q


def tree(p, prop, seed):
    x, z = prop['at']; s = prop['size']; t = prop['turn']
    m = put(x, z, t, 0, s)
    bark = worn('#7a6046', 0.2, 0.25, seed, 0.2, '#5d6238', 0.8)
    # A trunk that has grown, with roots and forks.
    limbs = [((0, 0.0, 0), (0.05, 1.1, 0.02), 0.30, 0.22), ((0.05, 1.1, 0.02), (-0.08, 2.1, 0.05), 0.22, 0.17), ((-0.08, 2.1, 0.05), (0.75, 3.2, 0.25), 0.13, 0.07), ((-0.08, 2.1, 0.05), (-0.85, 3.1, 0.45), 0.12, 0.06),
             ((-0.08, 2.1, 0.05), (-0.15, 3.5, -0.55), 0.13, 0.06), ((0.05, 1.45, 0.02), (0.95, 2.35, -0.55), 0.10, 0.05)]
    for i in range(5):
        a = 6.283 * i / 5 + 0.4 * seed
        limbs.append(((0.12 * math.cos(a), 0.12, 0.12 * math.sin(a)), (0.50 * math.cos(a), -0.05, 0.50 * math.sin(a)), 0.13, 0.05))
    q = Piece('t'); q.part = p.part
    q.soft(limbs, 'Wood', bark, voxel=0.045, faces=1500, smooth=3, rough_=0.05)
    lumps = [((0.1, 3.6, 0.0), (1.25, 0.95, 1.2)), ((-1.1, 3.2, 0.5), (0.95, 0.7, 0.85)), ((1.05, 3.3, 0.3), (0.95, 0.7, 0.9)), ((-0.2, 3.35, -1.05), (0.95, 0.65, 0.8)), ((0.95, 2.6, -0.75), (0.6, 0.42, 0.55)), ((-0.1, 4.35, 0.15), (0.85, 0.6, 0.8))]
    leaves(q, lumps, 2300, ('#5f8a38', '#76a045', '#4f7a34', '#97b04f'), 0.24, seed, inside=0.42)
    p.merge(q, m, part=p.part)


def trees():
    p = Piece('Trees'); p.part = 'Trees'
    for i, t in enumerate(PLAN_PROP['Tree']):
        tree(p, t, i + 1)
    return p


def bushes():
    p = Piece('Bushes'); p.part = 'Bushes'
    for i, b in enumerate(PLAN_PROP['Bush']):
        s = b['size']; q = Piece('b'); q.part = 'Bushes'
        leaves(q, [((0, 0.30, 0), (0.46, 0.36, 0.46)), ((0.24, 0.24, 0.12), (0.32, 0.26, 0.32)), ((-0.22, 0.22, -0.14), (0.34, 0.25, 0.32)), ((-0.05, 0.42, 0.1), (0.30, 0.22, 0.30))], 620, ('#567f35', '#6d9440', '#47702f'), 0.115, i + 30, under=0.05)
        if i % 2 == 0:  # in flower
            for k in range(34):
                a, h = 6.283 * chance(i, k, 1), 0.15 + 0.42 * chance(i, k, 2)
                r = 0.50 * math.sqrt(max(0.05, 1 - ((h - 0.3) / 0.36) ** 2))
                bloom(q, (r * math.cos(a), h, r * math.sin(a)), (math.cos(a), 0.5, math.sin(a)), 0.045, ('#e58fa8', '#f2e6d8')[(i // 2) % 2], '#f0c860', petals=5)
        p.merge(q, put(b['at'][0], b['at'][1], b['turn'], 0, s), part='Bushes')
    # A hedge between the fence and what's behind it is in far().
    return p


def bloom(p, at, up, r, col, heart, petals=6, cup=0.35):
    """An open flower at a place, looking along up."""
    up = Vector(up).normalized(); a = up.cross(Vector((0.3, 1, 0.2)) if abs(up.y) < 0.9 else Vector((1, 0, 0))).normalized(); b = up.cross(a)
    c = Vector(at)
    vs, fs, cs, ns = [], [], [], []
    for i in range(petals):
        t = 6.283 * i / petals
        d, s = a * math.cos(t) + b * math.sin(t), a * -math.sin(t) + b * math.cos(t)
        w = r * 3.4 / petals
        k = len(vs)
        vs += [c + d * r * 0.12, c + d * r * 0.65 + s * w * 0.55 + up * r * cup * 0.7, c + d * r + up * r * cup, c + d * r * 0.65 - s * w * 0.55 + up * r * cup * 0.7]
        fs.append((k, k + 1, k + 2, k + 3))
        tone = kit.shade(col, 0.92 + 0.14 * (i % 2))
        cs += [kit.shade(col, 0.75), tone, kit.shade(tone, 1.08), tone]; ns += [up] * 4
    k = len(vs)
    for i in range(5):
        t = 6.283 * i / 5; vs.append(c + (a * math.cos(t) + b * math.sin(t)) * r * 0.24 + up * r * 0.12); cs.append(kit.rgb(heart)); ns.append(up)
    fs.append(tuple(range(k, k + 5)))
    tag(p, vs, fs, cs, ns, 'Leaf')


FLOWERS = (('#e8564a', '#f3c64f', 7, 0.052), ('#f0b23a', '#7a4a22', 9, 0.050), ('#f4efe4', '#eebf45', 9, 0.046), ('#a56bc4', '#f3d98a', 6, 0.045), ('#e98bb0', '#f5e2a0', 6, 0.052), ('#5f7fd0', '#f3e8c0', 5, 0.036))


def flowers():
    """The borders: clumps of leaves with stalks and blooms, up to a cat's back or over its head."""
    p = Piece('Flowers'); p.part = 'Flowers'
    k = 0
    for n, b in enumerate(PLAN['flowers']):
        w, d = b[2] - b[0], b[3] - b[1]
        count = int(w * d * 13)
        for i in range(count):
            k += 1
            x, z = b[0] + 0.12 + (w - 0.24) * chance(k, 1), b[1] + 0.12 + (d - 0.24) * chance(k, 2)
            back = {0: 1 - (x - b[0]) / w, 1: (z - b[1]) / d, 2: (x - b[0]) / w, 3: (z - b[1]) / d}[n]  # the tall ones stand behind
            high = 0.20 + 0.42 * back * (0.6 + 0.7 * chance(k, 3))
            col, heart, petals, r = FLOWERS[int((x * 0.9 + z * 0.8 + 0.9 * chance(k, 4) + n * 2) * 0.8) % 6]
            green = mix('#55813a', '#7f9f48', chance(k, 5))
            for j in range(5):
                a = 6.283 * (j / 5 + chance(k, 6)); L = high * (0.35 + 0.35 * chance(k, j, 7))
                dd = Vector((math.cos(a), 0.9 + 0.9 * chance(k, j, 8), math.sin(a)))
                vs = [Vector((x, 0.02, z)), Vector((x, 0.02, z)) + dd.normalized() * L * 0.5 + Vector((-math.sin(a), 0, math.cos(a))) * 0.018, Vector((x, 0.02, z)) + dd.normalized() * L + Vector((math.cos(a), -0.4, math.sin(a))) * L * 0.2, Vector((x, 0.02, z)) + dd.normalized() * L * 0.5 - Vector((-math.sin(a), 0, math.cos(a))) * 0.018]
                tag(p, vs, [(0, 1, 2, 3)], [kit.shade(green, 0.55), green, kit.shade(green, 1.15), green], [Vector((math.cos(a) * 0.5, 1, math.sin(a) * 0.5)).normalized()] * 4, 'Leaf')
            for j in range(1 + int(2.4 * chance(k, 9))):
                a = 6.283 * chance(k, j, 10); lean = 0.10 * chance(k, j, 11)
                top = Vector((x + math.cos(a) * lean, high * (0.8 + 0.3 * chance(k, j, 12)), z + math.sin(a) * lean))
                p.tube([G(x, 0, z), G((x + top.x) / 2, top.y * 0.55, (z + top.z) / 2), G(*top)], 0.004, 'Leaf', kit.shade(green, 0.9), seg=3, caps=False)
                bloom(p, top, (math.cos(a) * 0.7 + (0.5 if n == 0 else -0.5 if n == 2 else 0), 1.0, math.sin(a) * 0.7 - (0.5 if n in (1, 3) else 0)), r * (1.1 + 0.35 * chance(k, j, 13)), col, heart, petals)
    return p


def veg():
    """Rows of vegetables: cabbages, beans on canes, carrots and pumpkins."""
    p = Piece('Veg'); p.part = 'Veg'
    beds = PLAN['beds']
    b = beds[0]; z = (b[1] + b[3]) / 2
    for i in range(9):  # cabbages
        x = b[0] + 0.3 + (b[2] - b[0] - 0.6) * i / 8; zz = z + 0.16 * (-1) ** i
        p.ball(G(x, 0.17, zz), 0.075, 'Leaf', '#a9c47a', seg=10)
        for ring, (n, r, up) in enumerate(((5, 0.12, 1.0), (7, 0.17, 0.55), (7, 0.20, 0.22))):
            for j in range(n):
                a = 6.283 * (j + 0.5 * ring + 0.3 * chance(i, j)) / n; d = Vector((math.cos(a), 0, math.sin(a))); s = Vector((-d.z, 0, d.x)); c = Vector((x, 0.10, zz))
                tip = c + d * r + Vector((0, r * up + 0.02, 0)); m = c + d * r * 0.62 + Vector((0, r * up * 0.45, 0)); w = r * 0.52
                col = mix('#7fa35a', '#5d8a4e', ring / 2)
                tag(p, [c, m + s * w, tip, m - s * w], [(0, 1, 2, 3)], [kit.shade(col, 0.7), col, kit.shade(col, 1.2), col], [(d * -0.4 + Vector((0, 1, 0))).normalized()] * 4, 'Leaf')
    b = beds[1]; z = (b[1] + b[3]) / 2
    for i in range(7):  # beans on canes
        x = b[0] + 0.35 + (b[2] - b[0] - 0.7) * i / 6
        for s in (-1, 1):
            p.tube([G(x, 0.05, z + s * 0.3), G(x, 1.25, z - s * 0.04)], 0.008, 'Wood', '#b99a62', seg=5)
        leaves(p, [((x, 0.35 + 0.28 * j, z + 0.05 * (-1) ** j), (0.16, 0.18, 0.22 - 0.05 * j)) for j in range(4)], 95, ('#5f8f3e', '#78a449'), 0.10, i + 60, inside=0)
        for j in range(3):
            q = G(x + 0.12 * (chance(i, j) - 0.5), 0.45 + 0.25 * j, z + 0.2 * (chance(i, j, 2) - 0.5))
            p.tube([q, q + Vector((0.01, 0, -0.07)), q + Vector((0.015, 0.01, -0.13))], [0.007, 0.009, 0.004], 'Leaf', '#8fb552', seg=5)
    p.tube([G(b[0] + 0.2, 1.21, z), G(b[2] - 0.2, 1.21, z)], 0.008, 'Wood', '#b99a62', seg=5)
    b = beds[2]; z = (b[1] + b[3]) / 2
    for i in range(12):  # carrots, their tops
        x = b[0] + 0.2 + 2.0 * i / 11
        for zz in (z - 0.25, z + 0.25):
            for j in range(9):
                a = 6.283 * chance(i, j, zz); L = 0.16 + 0.10 * chance(i, j, zz, 2)
                leaf(p, 'Leaf', mix('#5e8f35', '#86ad4c', chance(j, i)), (x, 0.10, zz), (math.cos(a) * 0.45, 1, math.sin(a) * 0.45), (math.cos(a), 0.2, math.sin(a)), L, 0.035, both=True)
            p.lathe([(0.0, -0.02), (0.017, 0.0), (0.012, 0.014), (0, 0.016)], 'Skin', '#e8893a', c=G(x, 0.105, zz), seg=8)
    for i, (x, zz, s) in enumerate(((3.1, z - 0.12, 0.17), (3.75, z + 0.14, 0.13), (4.35, z - 0.05, 0.19), (5.05, z + 0.12, 0.15), (5.75, z - 0.08, 0.16))):  # pumpkins
        p.lathe([(0, 0.02), (0.6, 0.05), (0.95, 0.35), (1.0, 0.6), (0.85, 0.95), (0.45, 1.13), (0.12, 1.08), (0, 1.05)], 'Skin', worn('#e07f2c', 0.10, 0.08, i), c=G(x, 0.10, zz), seg=30, size=(s, s, s * 1.15), wave=lambda a, t: 1 - 0.09 * abs(math.cos(a * 5)) ** 6 * 1.0 if True else 1)
        p.tube([G(x, 0.10 + s * 1.2, zz), G(x + 0.02, 0.10 + s * 1.55, zz + 0.02)], [0.022, 0.012], 'Wood', '#7d8548', seg=6)
        leaves(p, [((x + 0.18, 0.18, zz + 0.12), (0.2, 0.08, 0.2))], 16, ('#5f8f3e', '#6f9a45'), 0.15, i + 80, inside=0)
    # A scarecrow would frighten the sparrows: there isn't one. A trowel is left in the soil.
    p.box(G(2.6, 0.17, beds[0][1] + 0.15), (0.05, 0.012, 0.13), 'Metal', '#9aa3a8', 0.004); p.tube([G(2.6, 0.23, beds[0][1] + 0.15), G(2.6, 0.34, beds[0][1] + 0.15)], 0.013, 'Wood', '#a8543c', seg=8)
    return p


def things():
    """Furniture and odds and ends, mostly from the storage repository."""
    p = Piece('Things'); p.part = 'Things'
    def spots(what):
        return [(q['at'][0], q['at'][1], q['turn'], q['size'], q['high']) for q in PLAN_PROP.get(what, [])]
    wood, dark = worn(TIMBER, 0.14, 0.4, 1), worn(TIMBER_DARK, 0.14, 0.4, 2)
    for x, z, t, s, y in spots('Table'):
        stored(MSM + 'Picnic table', {'Planks': ('Wood', wood), 'Wood': ('Wood', dark), 'Checker': ('Check', '#c9423a')}, put(x, z, t, y, 1.0) @ kit.scale(0.98, 0.98, 1.0), into=p)
    for x, z, t, s, y in spots('Lounger'):
        stored(MSM + 'Sun lounger', {'Wood': ('Wood', dark), 'Fabric 3E5C76': ('Cloth', '#4f7d8f'), 'Fabric E9E6DF': ('Cloth', '#efe7d2')}, put(x, z, t), into=p)
    for x, z, t, s, y in spots('Log'):
        stored(MSM + 'Fallen log', {'Bark': ('Wood', worn('#76593f', 0.2, 0.2, 3)), 'Paint C9935A': ('Skin', '#c9935a')}, put(x, z, t) @ kit.scale(0.80, 0.80, 0.80), into=p)
    for x, z, t, s, y in spots('Stump'):
        stored(MSM + 'Tree stump', {'Bark': ('Wood', worn('#76593f', 0.2, 0.2, 4))}, put(x, z, t) @ kit.scale(0.84, 0.84, 0.92), into=p)
    for x, z, t, s, y in spots('Barrel'):
        stored(MSM + 'Barrel', {'Planks': ('Wood', wood), 'Metallic': ('Metal', '#5a5d62')}, put(x, z, t, y, s), into=p)
    for x, z, t, s, y in spots('Crate'):
        stored(MSM + 'Crate', {'Planks': ('Wood', worn('#b08e60', 0.14, 0.4, 6)), 'Wood': ('Wood', dark)}, put(x, z, t, y, s), into=p)
    for x, z, t, s, y in spots('Rocks'):
        stored(MSM + 'Rocks', None, put(x, z, t, y, s * 0.62), into=p)
    for x, z, t, s, y in spots('Pot'):
        stored('Hotel Game/Potted Plant', {'Leaf': ('Leaf', '#6c9a46'), 'LeafDark': ('Leaf', '#4f7d38'), 'Soil': ('Earth', SOIL), 'Terracotta': ('Clay', worn(CLAY, 0.12, 0.2))}, put(x, z, t, y, s * 1.12), into=p)
    for x, z, t, s, y in spots('Fern'):
        stored(MSM + 'Potted plant', {'Dirt': ('Earth', SOIL), 'Paint': ('Leaf', '#5f8c40'), 'Paint B0614A': ('Clay', worn('#5f7f88', 0.1, 0.2))}, put(x, z, t, y, s), into=p)
    for x, z, t, s, y in spots('Chair'):
        stored('Space Game/Rocking chair', {'Fabric': ('Cloth', '#c9705a'), 'Wood': ('Wood', worn('#80593a', 0.12, 0.4))}, put(x, z, t, y) @ kit.scale(0.92), into=p, thin=0.6)
    for x, z, t, s, y in spots('Tea'):
        p.cyl(G(x, y + 0.50, z), 0.25, 0.03, 'Wood', wood, seg=24, bevel=0.008); p.cyl(G(x, y + 0.25, z), 0.025, 0.5, 'Metal', '#3a3d42', seg=8); p.cyl(G(x, y + 0.012, z), 0.15, 0.024, 'Metal', '#3a3d42', seg=18, bevel=0.006)
        stored('Space Game/Tea set', {'Wood': ('Wood', dark), 'Ceramic': ('Paint', '#efe9dc'), 'Accent': ('Paint', '#5f86a8'), 'Brass': ('Metal', '#c9a24a'), 'Tea': ('Glass', '#7a4a22')}, put(x, z, 20, y + 0.515, 0.8), into=p, thin=0.35)
    for x, z, t, s, y in spots('Bath'):
        stone = worn('#b3aca0', 0.12, 0.2, 5, 0.4, '#6d7350', 0.25)
        p.lathe([(0.19, 0), (0.19, 0.05), (0.12, 0.09), (0.075, 0.18), (0.065, 0.36), (0.09, 0.50), (0.16, 0.58), (0.31, 0.65), (0.345, 0.715), (0.325, 0.725), (0.29, 0.69), (0.10, 0.655), (0, 0.65)], 'Stone', stone, c=G(x, y, z), seg=30)
        p.cyl(G(x, y + 0.695, z), 0.285, 0.004, 'Glass', '#7fa6b0', seg=26)
    for x, z, t, s, y in spots('Cart'):
        cart(p, put(x, z, t, y))
    line(p)
    # Watering can by the flowers, a ball, a hose on its hook, a nest box.
    can(p, put(-11.6, 3.6, 40)); can(p, put(5.6, 8.9, 200, 0, 0.9))
    p.ball(G(-0.9, 0.10, 2.0), 0.10, 'Team', '#ffffff', seg=16) if False else p.ball(G(-0.9, 0.09, 1.9), 0.09, 'Paint', lambda v: '#e8c43f' if int(math.floor(math.atan2(v.y + 1.9, v.x - 0.9) / 1.047)) % 2 else '#e9e4d6', seg=18) if False else beach(p, (-0.95, 0.10, 1.9), 0.10)
    for i in range(5):
        p.ring(G(3.75, 0.95 - 0.004 * i, Z - 0.03 - 0.028 * i), 0.17 + 0.006 * (i % 2), 0.013, 'Plain', '#4f8a4a', seg=22, sides=6, rot=(90, 0, 0))
    p.box(G(3.75, 1.12, Z), (0.06, 0.14, 0.05), 'Metal', '#3a3d42', 0.008)
    tx, tz = PLAN_PROP['Tree'][0]['at']
    p.box(G(tx + 0.25, 1.75, tz - 0.12), (0.16, 0.15, 0.22), 'Wood', worn('#c2a06c', 0.1, 0.2), 0.006, rot=(0, 0, -60)); p.box(G(tx + 0.27, 1.88, tz - 0.13), (0.22, 0.22, 0.02), 'Clay', '#8c4a3a', 0.004, rot=(12, 0, -60))
    mushrooms(p, (-9.9, 0, 4.0)); mushrooms(p, (1.55, 0, -2.2)); mushrooms(p, (-13.0, 0, -8.0))
    return p


def beach(p, c, r):
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=18, v_segments=12, radius=r)
    parts = {}
    for f in bm.faces:
        m = f.calc_center_median(); parts.setdefault(int((math.atan2(m.y, m.x) + math.pi) / (2 * math.pi) * 6 - 1e-6) % 6, []).append([tuple(v.co) for v in f.verts])
    bm.free()
    for k, fs in parts.items():
        vs = [Vector(v) for f in fs for v in f]; ids = []; n = 0
        for f in fs: ids.append(tuple(range(n, n + len(f)))); n += len(f)
        p.mesh([G(*c) + v for v in vs], ids, 'Plain', ('#d9483b', '#efe9dc', '#e9b93c', '#efe9dc', '#3f86b8', '#efe9dc')[k], smooth=180, gloss=0.6)


def mushrooms(p, c):
    for i in range(6):
        a, r, h = 6.283 * chance(c[0], i), 0.05 + 0.10 * chance(c[2], i, 2), 0.04 + 0.05 * chance(c[0], i, 3)
        q = (c[0] + r * math.cos(a), 0, c[2] + r * math.sin(a))
        p.lathe([(0.012, -0.01), (0.009, h * 0.7), (0.010, h)], 'Skin', '#efe6d2', c=G(*q), seg=7, caps=False)
        p.lathe([(0.010, h - 0.004), (0.036, h - 0.006), (0.034, h + 0.012), (0.020, h + 0.026), (0, h + 0.030)], 'Skin', '#c26a3f', c=G(*q), seg=10)


def can(p, m):
    q = Piece('can'); q.part = p.part
    col = worn('#5f8a86', 0.1, 0.15)
    q.lathe([(0.0, 0.0), (0.095, 0.0), (0.10, 0.012), (0.09, 0.19), (0.075, 0.20), (0.0, 0.17)], 'Paint', col, seg=18)
    q.tube([G(0, 0.05, 0.09), G(0, 0.13, 0.19), G(0, 0.235, 0.27)], [0.020, 0.014, 0.012], 'Paint', col, seg=8); q.lathe([(0.012, 0), (0.036, 0.03), (0, 0.032)], 'Metal', '#a9a08a', c=G(0, 0.225, 0.262), rot=(-50, 0, 0), seg=12)
    q.tube([G(0, 0.03, -0.095), G(0, 0.10, -0.17), G(0, 0.20, -0.14), G(0, 0.245, 0.0), G(0, 0.20, 0.07)], 0.008, 'Paint', col, seg=6, smooth_path=4)
    p.merge(q, m, part=p.part)


def cart(p, m):
    """A wheelbarrow with earth in it. Its front is where the wheel is."""
    q = Piece('cart'); q.part = p.part
    green, tim = worn('#4f7552', 0.12, 0.2, 7, 0.3, '#7a5a3a', 0.6), worn('#a07a50', 0.14, 0.3)
    lo, hi = 0.46, 0.80
    a = [(-0.26, lo, -0.42), (0.26, lo, -0.42), (0.22, lo, 0.32), (-0.22, lo, 0.32)]; b = [(-0.42, hi, -0.62), (0.42, hi, -0.62), (0.36, hi + 0.06, 0.66), (-0.36, hi + 0.06, 0.66)]
    fs = [(0, 1, 2, 3)] + [(i, 4 + i, 4 + (i + 1) % 4, (i + 1) % 4) for i in range(4)]
    vs = [G(*v) for v in a + b]
    q.mesh(vs, fs + [tuple(reversed(f)) for f in fs], 'Metal', green, smooth=0)
    q.tube([G(*v) for v in b + b[:1]], 0.014, 'Metal', green, seg=6)
    q.soft([((0, 0.70, 0.0), (0.33, 0.14, 0.46)), ((0.08, 0.78, -0.1), (0.2, 0.12, 0.25))], 'Earth', SOIL, voxel=0.03, faces=300, rough_=0.05)
    for s in (-1, 1):
        q.tube([G(s * 0.10, 0.20, 0.62), G(s * 0.24, 0.42, 0.0), G(s * 0.27, 0.52, -0.95)], 0.018, 'Wood', tim, seg=7); q.tube([G(s * 0.25, 0.44, -0.30), G(s * 0.27, 0.0, -0.42)], 0.016, 'Metal', '#4b5157', seg=6)
    q.ring(G(0, 0.20, 0.62), 0.165, 0.036, 'Plain', '#26262a', seg=24, sides=8, rot=(0, 90, 0)); q.cyl(G(0, 0.20, 0.62), 0.12, 0.03, 'Metal', '#b0453a', seg=16, rot=(0, 90, 0)); q.cyl(G(0, 0.20, 0.62), 0.014, 0.24, 'Metal', '#8f9698', seg=8, rot=(0, 90, 0))
    p.merge(q, m, part=p.part)


def line(p):
    """The washing line's posts and rope. What hangs on it moves: see washing()."""
    (x0, z0), (x1, z1) = PLAN['line']; h = PLAN['line_high']
    for x, z in ((x0, z0), (x1, z1)):
        p.tube([G(x, 0, z), G(x, h + 0.05, z)], 0.045, 'Wood', worn('#9a7a56', 0.14, 0.4), seg=9); p.box(G(x, h - 0.02, z), (0.06, 0.6, 0.06), 'Wood', worn('#9a7a56', 0.14, 0.4), 0.006)
    for dz in (-0.24, 0.24):
        p.tube([G(x0 + (x1 - x0) * i / 10, h + 0.02 - 0.12 * (1 - ((i - 5) / 5) ** 2), z0 + dz) for i in range(11)], 0.006, 'Cloth', '#e0d8c4', seg=4)


def washing():
    """Sheets, a shirt and socks on the line. uv.x: how far down, so that the wind only swings the lower part."""
    p = Piece('Washing'); p.part = 'Washing'
    (x0, z0), (x1, z1) = PLAN['line']; h = PLAN['line_high']
    sag = lambda x: h + 0.02 - 0.12 * (1 - (((x - x0) / (x1 - x0) - 0.5) * 2) ** 2)
    def cloth(xa, xb, dz, long, kind, col, shape=None, both=True):
        nx, ny = 10, 9
        vs, uvs, fs = [], [], []
        for j in range(ny + 1):
            for i in range(nx + 1):
                u, v = i / nx, j / ny
                a, b = shape(u, v) if shape else (u, v)
                x = xa + (xb - xa) * a
                y = sag(x) - long * b
                vs.append(G(x, y, z0 + dz + 0.03 * math.sin(a * 11 + dz * 9) * v)); uvs.append((b * long, 0.0))
        for j in range(ny):
            for i in range(nx):
                k = j * (nx + 1) + i
                fs.append((k, k + 1, k + nx + 2, k + nx + 1)); fs.append((k + nx + 1, k + nx + 2, k + 1, k))
        for part in (fs[::2], fs[1::2]):
            p.mesh(vs, part, kind, col, uvs=uvs, smooth=80)
        for u in (0.06, 0.94):
            x = xa + (xb - xa) * u; p.box(G(x, sag(x) + 0.005, z0 + dz), (0.012, 0.022, 0.07), 'Wood', '#c9a468')
    cloth(-5.9, -4.4, 0.24, 1.15, 'Cloth', '#f0ebe0'); cloth(-3.9, -2.9, 0.24, 0.95, 'Check', '#5b86a8'); cloth(-5.3, -4.2, -0.24, 0.85, 'Cloth', '#e6b8a2')
    shirt = lambda u, v: (0.5 + (u - 0.5) * (1.0 if v < 0.38 else 0.52), v)
    cloth(-2.5, -1.7, 0.24, 0.72, 'Cloth', '#d9604c', shirt); cloth(-3.7, -2.9, -0.24, 0.70, 'Cloth', '#6f9a6a', shirt)
    for i in range(4):
        x = -2.5 + 0.22 * i; cloth(x, x + 0.10, -0.24, 0.26, 'Cloth', ('#e9c25a', '#e9c25a', '#c65a4a', '#c65a4a')[i])
    return p


def pondlife():
    """Lilies on the pond and reeds at its far end."""
    p = Piece('Lilies'); p.part = 'Lilies'
    y = PLAN['water'] + 0.006
    for i, (x, z, r) in enumerate(((0.55, 0.45, 0.17), (0.88, 0.22, 0.13), (-0.75, -0.55, 0.16), (-1.05, -0.25, 0.12), (-0.5, -0.8, 0.10), (0.25, 0.82, 0.12))):
        n, a0 = 16, 6.283 * chance(i, 2)
        vs = [(PX + x, y, PZ + z)] + [(PX + x + r * math.cos(a0 + 0.25 + 5.8 * k / n), y + 0.006 * math.sin(k * 1.7), PZ + z + r * math.sin(a0 + 0.25 + 5.8 * k / n)) for k in range(n + 1)]
        tag(p, vs, [(0, k + 1, k + 2) for k in range(n)], [kit.shade('#5f8f44', 0.8)] + [mix('#6c9a46', '#8aa850', chance(i, k)) for k in range(n + 1)], [(0, 1, 0)] * (n + 2), 'Paint')
        if i % 3 == 0:
            for ring in range(2):
                bloom(p, (PX + x + 0.03, y + 0.02 + 0.012 * ring, PZ + z), (0.1, 1, 0), 0.055 - 0.018 * ring, '#f2b6cc', '#f3cf5a', 8, 0.5 + 0.5 * ring)
    for i in range(46):
        a = 3.5 + 1.5 * chance(i, 1); r = 0.90 + 0.12 * chance(i, 2)
        x, z = PX + PRX * r * math.cos(a), PZ + PRZ * r * math.sin(a); h = 0.45 + 0.55 * chance(i, 3); b = 6.283 * chance(i, 4)
        leaf(p, 'Leaf', mix('#5f8440', '#8f9a4f', chance(i, 5)), (x, -0.12, z), (0.14 * math.cos(b), 1, 0.14 * math.sin(b)), (math.cos(b), 0, math.sin(b)), h, 0.024, both=True)
        if i % 7 == 0:
            p.tube([G(x, -0.1, z), G(x + 0.02, h * 1.15, z)], 0.005, 'Leaf', '#7a8a4a', seg=4); p.tube([G(x + 0.02, h * 1.0, z), G(x + 0.022, h * 1.0 + 0.13, z)], 0.017, 'Cloth', '#6b4a30', seg=8)
    return p


def far():
    """What's beyond the fence: a hedge, the neighbours' trees and roofs, and hills. Never seen from close by."""
    p = Piece('Far'); p.part = 'Far'
    greens = ('#5a7f38', '#6c9241', '#4b7034')
    n = 0
    for x0, z0, x1, z1, k in ((-X - 1.2, Z, -X - 1.2, -Z - 1.2, 11), (-X - 1.2, -Z - 1.3, X + 1.2, -Z - 1.3, 14), (X + 1.2, -Z - 1.2, X + 1.2, Z, 11)):
        lumps = []
        for i in range(k):
            t = (i + 0.5) / k; n += 1
            lumps.append(((x0 + (x1 - x0) * t, 0.95 + 0.25 * chance(n, 1), z0 + (z1 - z0) * t), (1.35, 0.95 + 0.25 * chance(n, 2), 1.0) if z0 == z1 else (1.0, 0.95 + 0.25 * chance(n, 2), 1.35)))
        leaves(p, lumps, 900, greens, 0.34, n, inside=0.55)
    q = Piece('t'); q.part = 'Far'
    tr = Piece('one'); tr.part = 'Far'
    tr.tube([G(0, 0, 0), G(0.1, 2.4, 0), G(0.0, 3.6, 0.1)], [0.26, 0.18, 0.10], 'Wood', '#6f573f', seg=8)
    leaves(tr, [((0, 4.1, 0), (1.7, 1.4, 1.7)), ((-1.1, 3.4, 0.5), (1.2, 0.9, 1.1)), ((1.1, 3.6, -0.3), (1.2, 1.0, 1.2)), ((0.1, 5.2, 0.1), (1.1, 0.9, 1.1))], 520, ('#5f8638', '#779b45', '#4f7534'), 0.52, 5, inside=0.55)
    for i, (x, z, s) in enumerate(((-18.5, -8, 1.1), (-19.5, 0, 1.35), (-18.0, 7.5, 1.0), (-13, -16.5, 1.2), (-6, -17.8, 1.0), (1.5, -16.4, 1.3), (8.5, -17.5, 1.05), (15.5, -16.8, 1.25), (18.8, -9, 1.0), (19.5, -1, 1.3), (18.2, 6.5, 1.1))):
        p.merge(tr, put(x, z, 70 * i, -0.2, s), part='Far', tint=(0.9 + 0.2 * chance(i, 1), 0.92 + 0.16 * chance(i, 2), 0.9))
    house_ = stored(MSM + 'Cottage', {'Shingles': ('Clay', '#8c4a3a'), 'Plaster': ('Paint', '#e8dfcb'), 'Glass': ('Glass', '#39454c')})
    for x, z, t, s in ((-26, 4, 90, 1.35), (-10, -25, 0, 1.4), (12, -26, 12, 1.3), (27, -4, 270, 1.35)):
        p.merge(house_, put(x, z, t, -0.3, s), part='Far')
    for i in range(3):  # hills, one behind the other
        r, h = 60 + 34 * i, 5.5 + 5.0 * i
        c = mix(('#7d9a52', '#8ba568', '#9db287')[i], '#c9c08f', 0.15)
        a = [math.pi * 2 * k / 72 for k in range(73)]
        top = [h * (0.62 + 0.38 * rough((math.cos(t) * 2.2 + 9 * i, math.sin(t) * 2.2, i), 1.0) + 0.25) for t in a]; top[-1] = top[0]
        vs = [G(math.cos(t) * r, -1.0, math.sin(t) * r) for t in a] + [G(math.cos(t) * (r + 14), v, math.sin(t) * (r + 14)) for t, v in zip(a, top)]
        p.mesh(vs, [(k, k + 1, k + 74, k + 73) for k in range(72)] , 'Leaf' if False else 'Cloth', c, smooth=180)
        p.mesh(vs, [(k + 73, k + 74, k + 1, k) for k in range(72)], 'Cloth', c, smooth=180)
    return p


def lit(p, others=(), rays=16, reach=0.6, strong=0.85, floor=0.18):
    p.bake(others, rays=rays, reach=reach, strong=strong, floor=floor)
    return p


if __name__ == '__main__':
    # Pictures for whoever is modelling: python3 garden.py house trees, or VIEW="x,y,z,tx,ty,tz" python3 garden.py ... for what a cat would see.
    kit.clear()
    see = os.environ.get('VIEW'); obs = []
    for n in sys.argv[1:]:
        got = globals()[n](); got = got if isinstance(got, tuple) else (got,)
        q = Piece(n)
        for g in got: q.merge(g, Matrix.Identity(4))
        lit(q, rays=8)
        print(n, q.faces(), 'triangles', flush=True)
        if see: obs += q.objects(show=True)[1]
        else: show(q, n, view=(0.5, 1, 0.4), size=(900, 600))
    if see:
        v = [float(x) for x in see.split(',')]
        cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); bpy.context.scene.collection.objects.link(cam)
        cam.location = G(*v[:3]); cam.data.lens = 24; cam.rotation_euler = (G(*v[3:6]) - G(*v[:3])).to_track_quat('-Z', 'Y').to_euler()
        sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sun.data.energy = 4.5; sun.data.color = (1, 0.82, 0.6); sun.data.angle = 0.02
        sun.rotation_euler = (-G(-0.75, 0.55, -0.35)).to_track_quat('-Z', 'Y').to_euler(); bpy.context.scene.collection.objects.link(sun)
        kit.render(os.path.join(WORK, os.environ.get('NAME', 'view') + '.png'), cam, (960, 600), 12, (0.42, 0.55, 0.75))
