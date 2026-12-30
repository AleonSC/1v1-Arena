"""Icebound Harbour: past the lighthouse, between ships that the ice has caught, under the cranes of the container port, and along the quays
of the old town to the fish market. Built like the canal (canal.py), out of the same pieces where they fit; its own are here.
"""
import canal
from canal import *
from canal import _box

PORT, YARD, OLD = 420.0, 548.0, 676.0   # where the quays begin, then the sheds, then the old town
LIFT, STONE, END = 700.0, 852.0, 1011.0
CONCRETE, RUST, STEEL_, HULL, NAVY = '#a9a9a4', '#7a4632', '#8d959b', '#a5281e', '#1f3550'
BOXES = ['#a3281e', '#1d4f86', '#2f6b4a', '#c9772a', '#8b9299', '#d4cfc0', '#6b2f52', '#b89a2e', '#1f6f7a', '#7a3a22']
GAY = ['#c8452f', '#d99a2b', '#3f7f9f', '#e3d3a8', '#7f9f6a', '#c96f4a', '#2f5f7f', '#e8e0cc', '#b8483a', '#d8b04a']  # the old town's plaster


def up(s): return 0.55 if s < PORT else STREET


# ---------------------------------------------------------------- the sea

def sea(m):
    """Snow over sea ice, pushed up in ridges here and there."""
    def flat(q, side):
        w, v = wob(q, side), wob(q * 0.6, side + 5)
        return [(4.98, 0.04), (5.6, 0.20 + 0.05 * w), (6.4 + 0.2 * w, 0.36 + 0.06 * v), (7.4, 0.50 + 0.03 * w), (9.2, 0.55), (11, 0.52), (13, 0.30 + 0.06 * w), (17, 0.18 + 0.05 * v), (24, 0.16 + 0.10 * w), (36, 0.14 + 0.12 * v), (60, 0.2 + 0.18 * w), (110, 0.1), (230, 0.05)]
    for side in (-1, 1):
        s = FIRST
        while s < LAST - 1:
            e = min(s + STRETCH, LAST); m.part = part(s)
            m.sweep(lambda q: heaped(q, side), s, e, 1.25, 'Snow', SNOW, side)
            if s < PORT:
                e = min(e, PORT); m.sweep(lambda q: flat(q, side), s, e, 2.0, 'Snow', SNOW, side, tint=grass)
            s += STRETCH
        m.part = part(FIRST)
        m.sweep(lambda q: flat(FIRST, side), FIRST - 220, FIRST, 25, 'Snow', SNOW, side); m.sweep(lambda q: heaped(FIRST, side), FIRST - 60, FIRST, 20, 'Snow', SNOW, side)
    r = np.random.default_rng(5)
    slabs = []
    for k in range(6):
        b = Model('i'); b.part = 'x'; n = int(r.integers(4, 7))
        ring = [(math.cos(2 * math.pi * i / n + r.uniform(-0.3, 0.3)) * r.uniform(0.6, 1.1), math.sin(2 * math.pi * i / n + r.uniform(-0.3, 0.3)) * r.uniform(0.5, 0.9)) for i in range(n)]
        b.slab(ring, 0.24, 'Paint', '#9fc9dc'); b.slab([(x * 0.98, y * 0.98) for x, y in ring], 0.07, 'Snow', SNOW, at((0, 0, 0.235))); slabs.append(b)
    ridges = [(-40, 14, 60, 20), (20, 16, 96, 26), (70, -15, 130, -24), (110, 26, 180, 17), (170, -14, 250, -22), (236, 15, 300, 30), (300, -28, 380, -16), (330, 14.5, 410, 21)]
    for s0, x0, s1, x1 in ridges:  # floes that were driven over each other
        for i in range(int((s1 - s0) * 1.1)):
            t = r.random(); s, x = s0 + (s1 - s0) * t + r.normal(0, 0.6), x0 + (x1 - x0) * t + 2.0 * math.sin(t * 9 + s0) + r.normal(0, 0.7)
            if abs(x) < 12.4: continue
            m.join(slabs[int(r.integers(6))], stand(s, x, r.uniform(0.0, 0.7), r.uniform(0, 360), r.uniform(0.6, 1.9)) @ at((0, 0, 0), (r.normal(0, 26), r.normal(0, 26), 0)), part(s))


def quays_(m):
    """Concrete and steel in the port, brick and paving in the old town (canal.quays)."""
    for side in (-1, 1):
        s = PORT
        while s < OLD - 0.5:
            e = min(FIRST + STRETCH * (math.floor((s - FIRST) / STRETCH + 1e-6) + 1), OLD); m.part = part(s)
            m.sweep(lambda q: [(5.22 + 0.07 * (round(q * 1.0) % 2), -0.05), (5.22 + 0.07 * (round(q * 1.0) % 2), STREET - 0.24)], s, e, 1.0, 'Metal', '#6b4a3c', side, smooth=10)  # sheet piles
            m.sweep(lambda q: [(5.15, STREET - 0.24), (5.15, STREET + 0.02), (5.75, STREET + 0.02), (5.75, STREET)], s, e, 2, 'Stone', CONCRETE, side, smooth=20, tint=None)
            m.sweep(lambda q: [(5.75, STREET), (9, STREET + 0.01), (14, STREET), (24, STREET), (60, STREET)], s, e, 4, 'Paving', '#a4a6a8', side)
            m.sweep(lambda q: [(5.19, STREET + 0.02), (5.27, STREET + 0.10 + 0.02 * wob(q * 2.2, side)), (5.50, STREET + 0.11), (5.72 + 0.05 * wob(q * 4, 1), STREET + 0.02)], s, e, 2, 'Snow', SNOW, side)
            m.sweep(lambda q: [(10.6 + 0.3 * wob(q * 1.6, side), STREET + 0.01), (11.4, STREET + 0.16 + 0.05 * wob(q * 3.1, 2)), (12.6, STREET + 0.14), (13.4, STREET + 0.12), (60, STREET + 0.1)], s, e, 3, 'Snow', SNOW, side)
            s = e
        m.part = part(PORT); m.join(_box((0, 0, 0.45), (0.4, 60, 1.36), 'Stone', CONCRETE), stand(PORT + 0.1, side * 35.2, 0, 90), part(PORT + 1))
        for s in np.arange(PORT + 3, OLD - 2, 9.0):  # bollards, tyres and ladders
            m.part = part(s); p = spot(s, side * 6.1, STREET); m.lathe([(0.24, 0), (0.17, 0.08), (0.15, 0.32), (0.27, 0.42), (0.24, 0.52), (0, 0.55)], 'Paint', '#d9a72a', tuple(p), seg=9)
            for d in (2.2, 4.4): q = stand(s + d, side * 5.12, 0.55, 90 * side); m.join(_ring(), q, part(s))
        for i, s in enumerate(np.arange(PORT + 12, OLD - 6, 26.0)): mast_light(m, s + (13 if side > 0 else 0), side * 7.4)


def _ring():
    t = Model('t'); t.part = 'x'; t.ring((0, 0, 0), 0.30, 0.10, 'Twig', '#1c1d20', seg=10, sides=5, rot=(90, 0, 0)); return t


def mast_light(m, s, x, h=STREET):
    p = Model('p'); p.part = 'x'
    p.tube([(0, 0, 0), (0, 0, 7.4), (0, -0.5, 7.9), (0, -1.5, 8.0)], [0.10, 0.07, 0.06, 0.05], 'Twig', '#6d757b', seg=6); p.box((0, -1.75, 7.98), (0.26, 0.7, 0.10), 'Twig', '#8d959b'); p.box((0, -1.75, 7.92), (0.18, 0.55, 0.04), 'Glow', '#ffe0b0'); p.box((0, -1.7, 8.06), (0.24, 0.66, 0.07), 'Twig', SNOW)
    m.put(p, s, x, h, 90 if x < 0 else -90); lamps.append((spot(s, x - math.copysign(1.75, x), h + 7.8), 0.6))


# ---------------------------------------------------------------- ships

def hull(b, L, W, D, col, below, lines=20, sharp=2.2, stern=0.72, flare=0.25, deck='#8a4a38', bulwark=1.1, top=None, draught=0.0):
    """Bow at -y. D: how high its deck is; it rises to the bow. Returns the height of the rail at y."""
    ys = np.linspace(-L / 2, L / 2, lines + 1)
    def wide(y, t):  # t: 0 at the waterline, 1 at the rail
        k = (y + L / 2) / L  # from the bow
        bow = min(1.0, (k + 0.012 + 0.055 * t) / 0.26); aft = min(1.0, (1.0 - k) / 0.16)
        return W / 2 * (1 - (1 - bow) ** sharp) * (stern + (1 - stern) * (1 - (1 - aft) ** 2)) * (1 - flare * (1 - t) * (1 - bow * 0.8))
    rail = lambda y: D + bulwark + D * 0.34 * max(0.0, 1 - (y + L / 2) / (L * 0.30)) ** 2 + D * 0.06 * max(0.0, ((y + L / 2) / L - 0.85) / 0.15)
    rake = lambda y, t: y - (1 - (y + L / 2) / L) ** 8 * t * D * 0.55
    levels = [0.0, 0.16, 0.18, 0.5, 0.86, 0.88, 1.0]
    for q in (-1, 1):
        for i, (t0, t1) in enumerate(zip(levels, levels[1:])):
            c = below if i == 0 else '#dcdcd6' if i == 1 or i == 4 and top is None else top if i > 4 and top else col
            bm = bmesh.new(); rows = []
            for y in ys: rows.append([bm.verts.new((q * wide(y, t), rake(y, t), t * rail(y) - draught)) for t in (t0, t1)])
            for a, e in zip(rows, rows[1:]): bm.faces.new([a[0], e[0], e[1], a[1]] if q > 0 else [e[0], a[0], a[1], e[1]])
            b.add(bm, 'Paint', c, smooth=50)
        b.tube([(q * wide(y, 1.0), rake(y, 1.0), rail(y)) for y in ys], 0.09 * max(1, D / 5), 'Paint', '#e4e2da', seg=4)
        b.tube([(q * wide(y, 1.0) * 0.985, rake(y, 1.0), rail(y) + 0.10 * max(1, D / 5)) for y in ys], 0.10 * max(1, D / 6), 'Snow', SNOW, seg=5)
    bm = bmesh.new(); e = ys[-1]; bm.faces.new([bm.verts.new(v) for v in ((-wide(e, 0), e, 0), (wide(e, 0), e, 0), (wide(e, 1), e, rail(e)), (-wide(e, 1), e, rail(e)))]); b.add(bm, 'Paint', col, smooth=1)
    dk = [(y, wide(y, 0.9)) for y in ys]
    bm = bmesh.new(); A = [bm.verts.new((-w, rake(y, .9), rail(y) - bulwark)) for y, w in dk]; B = [bm.verts.new((w, rake(y, .9), rail(y) - bulwark)) for y, w in dk]
    for i in range(len(dk) - 1): bm.faces.new((A[i], B[i], B[i + 1], A[i + 1]))
    b.add(bm, 'Snow', SNOW, smooth=60)
    return rail, wide


def ports(b, y0, y1, z, W, step=2.4, r=0.2):
    for y in np.arange(y0, y1, step):
        for q in (-1, 1): b.cyl((q * W, y, z), r * 1.35, 0.08, 'Paint', '#c9b070', rot=(0, 90, 0), seg=10); b.cyl((q * (W + 0.02), y, z), r, 0.08, 'Glow', '#6a4a22', rot=(0, 90, 0), seg=10)


def bridge_house(b, y, z, w, d, floors, white='#e4e4de', cells=(6, 7, 0)):
    """The superstructure: white decks, windows, a wheelhouse with wings."""
    for i in range(floors):
        k = 1 - 0.07 * i; zz = z + i * 2.6
        b.box((0, y, zz + 1.25), (w * k, d * k, 2.5), 'Paint', white); b.box((0, y, zz + 2.56), (w * k + 1.0, d * k + 1.0, 0.12), 'Paint', white); b.box((0, y, zz + 2.68), (w * k + 0.9, d * k + 0.9, 0.12), 'Snow', SNOW)
        for q in (-1, 1): b.tube([(q * (w * k / 2 + 0.45), y - d * k / 2 - 0.45, zz + 3.6), (q * (w * k / 2 + 0.45), y + d * k / 2 + 0.45, zz + 3.6)], 0.03, 'Twig', white, seg=3)
        n = max(2, int(w * k / 1.9))
        for j in range(n): window(b, at(((j + 0.5) / n * w * k - w * k / 2, y - d * k / 2, zz + 1.4)), 0.62, 0.72, 5 if j % 3 else 1, 0.8, '#b9bdc0', False)
        n = max(2, int(d * k / 1.9))
        for q in (-1, 1):
            for j in range(n): window(b, at((q * w * k / 2, y + (j + 0.5) / n * d * k - d * k / 2, zz + 1.4), (0, 0, 90 * q)), 0.62, 0.72, 7 if j % 3 else 1, 0.8, '#b9bdc0', False)
    k = 1 - 0.07 * floors; zz = z + floors * 2.6
    b.box((0, y - 0.3, zz + 1.2), (w * k + 2.2, d * 0.62, 2.4), 'Paint', white); b.box((0, y - 0.3, zz + 1.55), (w * k + 2.24, d * 0.62 + 0.04, 0.95), 'Paint', '#1c2a36')
    for j in range(int((w * k + 2.2) / 1.1) + 1): b.box((-(w * k + 2.2) / 2 + j * 1.1, y - 0.3, zz + 1.55), (0.10, d * 0.62 + 0.10, 0.97), 'Paint', white)
    b.box((0, y - 0.3, zz + 2.50), (w * k + 2.6, d * 0.62 + 0.5, 0.2), 'Paint', white); b.box((0, y - 0.3, zz + 2.68), (w * k + 2.5, d * 0.62 + 0.4, 0.18), 'Snow', SNOW, 0.05, 1)
    b.tube([(0, y, zz + 2.6), (0, y, zz + 7.0)], [0.16, 0.07], 'Paint', white, seg=6); b.box((0, y, zz + 5.0), (2.8, 0.1, 0.12), 'Paint', white); b.box((0, y - 0.2, zz + 5.9), (1.7, 0.16, 0.22), 'Paint', white)
    return zz + 2.6


def funnel(b, y, z, r, h, col, band):
    b.lathe([(r, 0), (r, h * 0.55), (r * 0.98, h * 0.55)], 'Paint', col, (0, y, z), seg=18, caps=False); b.lathe([(r * 1.01, h * 0.55), (r * 1.01, h * 0.80)], 'Paint', band, (0, y, z), seg=18, caps=False); b.lathe([(r, h * 0.80), (r, h), (r * 0.75, h), (r * 0.7, h - 0.5)], 'Paint', '#1c1e22', (0, y, z), seg=18)


def stack(b, y0, rows, tiers, across, z, seed):
    """Containers, each with its ribs."""
    r = np.random.default_rng(seed)
    for i in range(rows):
        for j in range(across):
            n = max(1, tiers - int(r.integers(0, 3)))
            for k in range(n):
                c = shade(BOXES[int(r.integers(len(BOXES)))], r.uniform(0.85, 1.1)); x, y, zz = (j - (across - 1) / 2) * 2.5, y0 + i * 6.35, z + k * 2.6
                ribbed(b, (x, y, zz + 1.29), c, k == n - 1, j in (0, across - 1), i in (0, rows - 1) or True)


def ribbed(b, c, col, lid=True, side=True, ends=True, long=6.06):
    x, y, z = c
    w, h = 2.44, 2.56
    b.box(c, (w, long, h), 'Paint', col)
    if side:
        for q in (-1, 1):
            bm = bmesh.new(); u, v = x + q * w / 2, x + q * (w / 2 + 0.06)
            for i in range(9):  # three sides each, open behind
                m_ = y - long / 2 + 0.55 + i * (long - 1.1) / 8
                a = [[bm.verts.new((c_, d, z + e)) for c_, d in ((u, m_ - 0.17), (v, m_ - 0.12), (v, m_ + 0.12), (u, m_ + 0.17))] for e in (-h / 2 + 0.17, h / 2 - 0.17)]
                for j in range(3): bm.faces.new([a[0][j], a[0][j + 1], a[1][j + 1], a[1][j]][::q])
            b.add(bm, 'Paint', shade(col, 0.86), smooth=10)
    if ends:
        for a in (-0.35, 0.35, -0.95, 0.95): b.box((x + a, y - long / 2 - 0.02, z), (0.05, 0.05, h - 0.2), 'Paint', shade(col, 1.25))
    if lid: b.box((x, y, z + h / 2 + 0.09), (w - 0.06, long - 0.08, 0.18), 'Snow', SNOW, 0.06, 1)


def freighter(m, s, x, face, L=88, col=HULL, seed=1, name='BOREAS', load=True, white='#e4e4de', fun=('#1c1e22', '#d9a72a')):
    b = Model('f'); b.part = 'x'; W, D = L * 0.17, L * 0.085
    rail, wide = hull(b, L, W, D, col, '#5a1f1a' if col != HULL else '#1f3040', draught=0.0)
    z = D
    if load: stack(b, -L * 0.30, int(L * 0.50 / 6.35), 3, int(W * 0.86 / 2.5), z + 0.4, seed)
    else:
        for i in range(3): b.box((0, -L * 0.24 + i * L * 0.17, z + 0.7), (W * 0.62, L * 0.13, 1.5), 'Paint', '#7a8288'); b.box((0, -L * 0.24 + i * L * 0.17, z + 1.52), (W * 0.60, L * 0.128, 0.16), 'Snow', SNOW, 0.05, 1)
        for i in (0, 1): derrick(b, -L * 0.155 + i * L * 0.17, z, 11, W * 0.4)
    top = bridge_house(b, L * 0.33, z, W * 0.80, L * 0.10, 3, white); funnel(b, L * 0.415, z, W * 0.13, 11, *fun)
    b.box((0, L * 0.43, z + 1.2), (W * 0.7, L * 0.09, 2.4), 'Paint', white)
    b.tube([(0, -L * 0.40, z), (0, -L * 0.40, z + 9)], [0.2, 0.1], 'Paint', white, seg=6)
    for q in (-1, 1):  # its name, and the anchor
        b.text(name, (q * (W * 0.42), -L * 0.30, D * 0.80), D * 0.20, 'Paint', '#f0eee6', 0.02, rot=(90, 0, 90 * q), fine=1)
        y = -L * 0.435; b.box((q * (wide(y, 0.7) + 0.05), y - 0.6, D * 0.86), (0.3, 0.9, 1.3), 'Paint', '#2a2c30', 0.08, 1)
    ice_skirt(b, L, W, seed)
    place = stand(s, x, 0.1, face); m.join(b, place, part(s)); return place


def ice_skirt(b, L, W, seed):
    """Broken ice, heaped against the hull."""
    r = np.random.default_rng(seed + 50)
    for i in range(int(L * 0.9)):
        k = r.random(); q = 1 if r.random() < 0.5 else -1; bow = min(1.0, k / 0.26); w = W / 2 * (1 - (1 - bow) ** 2.2) * 0.85
        b.box((q * (w + r.uniform(0.2, 1.3)), -L / 2 + k * L, 0.15), (r.uniform(0.6, 1.8), r.uniform(0.6, 1.6), 0.25), 'Paint' if r.random() < 0.4 else 'Snow', '#9fc9dc' if r.random() < 0.4 else SNOW, rot=(r.normal(0, 20), q * r.uniform(5, 45), r.uniform(0, 90)))


def derrick(b, y, z, h, reach):
    for q in (-1, 1): b.tube([(q * reach, y, z), (q * reach * 0.8, y, z + h)], [0.26, 0.17], 'Paint', '#d8b04a', seg=7); b.tube([(q * reach * 0.95, y, z + 1.4), (q * reach * 0.4, y - reach * 1.7, z + h * 0.80)], [0.15, 0.09], 'Paint', '#d8b04a', seg=6); b.tube([(q * reach * 0.8, y, z + h), (q * reach * 0.4, y - reach * 1.7, z + h * 0.80)], 0.025, 'Twig', '#2a2c30', seg=3)
    b.box((0, y, z + h - 0.6), (reach * 1.7, 0.3, 0.4), 'Paint', '#d8b04a')


def tug(m, s, x, face, col='#1d5a4a', k=1.0, name='ATLAS'):
    b = Model('t'); b.part = 'x'; L, W, D = 17, 5.6, 1.5
    hull(b, L, W, D, col, RUST, 16, stern=0.8, bulwark=0.8)
    b.box((0, -0.8, D + 1.2), (3.2, 6.0, 2.4), 'Paint', '#e4e4de', 0.1, 1); b.box((0, -2.0, D + 3.5), (2.8, 2.7, 2.2), 'Paint', '#b5532e', 0.08, 1); b.box((0, -2.0, D + 3.8), (2.84, 2.74, 0.9), 'Paint', '#1c2a36')
    for q in (-1.1, 0, 1.1): b.box((q, -2.0, D + 3.8), (0.1, 2.8, 0.92), 'Paint', '#b5532e')
    b.box((0, -2.0, D + 4.68), (3.2, 3.1, 0.2), 'Snow', SNOW, 0.06, 1); b.box((0, 0.4, D + 2.45), (3.3, 3.4, 0.14), 'Snow', SNOW, 0.05, 1); funnel(b, 1.0, D + 2.2, 0.62, 3.2, '#e0b43a', '#1c1e22')
    b.tube([(0, -0.5, D + 4.4), (0, -0.5, D + 8.2)], [0.10, 0.05], 'Paint', '#e4e4de', seg=5)
    for q in (-1, 1):
        for y in np.arange(-5.5, 6.5, 1.35): b.join(_ring(), at((q * W * (0.47 if y > -4 else 0.40), y, 1.5), (0, 0, 90)))
        ports(b, -3, 2, D + 1.3, 1.6, 1.5, 0.16) if q > 0 else None
        b.text(name, (q * (W * 0.40), -5.4, D + 0.85), 0.55, 'Paint', '#f0eee6', 0.02, rot=(90, 0, 90 * q - q * 14), fine=1)
    ice_skirt(b, L, W, int(s)); m.put(b, s, x, 0.1, face, k)


def cutter(m, s, x, face, col, k=1.0, lean=5, seed=0):
    """A fishing boat: high bow, wheelhouse aft, nets and floats."""
    b = Model('c'); b.part = 'x'; L, W, D = 13, 4.3, 1.3
    hull(b, L, W, D, col, '#7a2a22', 14, stern=0.75, bulwark=0.75)
    b.box((0, 2.8, D + 1.35), (2.3, 2.6, 2.5), 'Paint', '#e8e6dc', 0.08, 1); b.box((0, 2.8, D + 1.85), (2.34, 2.64, 0.8), 'Paint', '#1c2a36'); [b.box((q, 2.8, D + 1.85), (0.1, 2.7, 0.82), 'Paint', '#e8e6dc') for q in (-0.95, 0, 0.95)]
    b.box((0, 2.8, D + 2.72), (2.7, 3.0, 0.16), 'Paint', col); b.box((0, 2.8, D + 2.88), (2.6, 2.9, 0.16), 'Snow', SNOW, 0.05, 1)
    b.tube([(0, -1.2, D - 0.2), (0, -1.2, D + 6.6)], [0.13, 0.07], 'Wood', '#a37a4c', seg=6); b.tube([(0, -1.0, D + 1.2), (0, 2.6, D + 5.0)], 0.07, 'Wood', '#a37a4c', seg=5); b.tube([(0, 2.8, D + 2.8), (0, 2.8, D + 5.4)], 0.06, 'Wood', '#a37a4c', seg=5)
    for a, c in (((0, -1.2, D + 6.5), (0, -7.0, D + 1.9)), ((0, -1.2, D + 6.5), (1.8, -0.2, D + 0.7)), ((0, -1.2, D + 6.5), (-1.8, -0.2, D + 0.7)), ((0, -1.2, D + 6.5), (0, 2.8, D + 5.3))): b.tube([a, c], 0.018, 'Twig', '#22262a', seg=3)
    r = np.random.default_rng(seed)
    for i in range(9): b.ball((r.uniform(-1.3, 1.3), r.uniform(-4.4, 0.8), D + 0.2), r.uniform(0.18, 0.28), 'Paint', ('#e0672a', '#e8c33a', '#d8d4c8')[i % 3], seg=8)
    b.blob([((0.3, -2.4, D + 0.1), (1.0, 0.9, 0.34))], 'Paint', '#2f6b5a', 0.14, 3, 160)
    m.join(b, stand(s, x, 0.08, face, k) @ at((0, 0, 0), (0, lean, 0)), part(s)); return stand(s, x, 0.08, face, k)


def tall_ship(m, s, x, face, k=1.0, dressed=True):
    """Three masts, sails furled and white with frost, flags from end to end."""
    b = Model('t'); b.part = 'x'; L, W, D = 34, 7.2, 3.0
    hull(b, L, W, D, '#22262c', '#7a4a32', 20, stern=0.8, bulwark=1.0, top='#d8b04a')
    ports(b, -9, 12, D * 0.62 + 0.5, W / 2 - 0.05, 2.2, 0.2)
    b.tube([(0, -L / 2 - 0.5, D + 1.7), (0, -L / 2 - 8.0, D + 4.2)], [0.26, 0.10], 'Wood', '#a37a4c', seg=7)
    b.box((0, 9.5, D + 1.2), (4.6, 7, 1.6), 'Wood', '#8a5a34'); b.box((0, 9.5, D + 2.05), (4.8, 7.2, 0.16), 'Snow', SNOW, 0.05, 1); b.box((0, -3, D + 0.8), (2.6, 4, 1.0), 'Wood', '#8a5a34'); b.box((0, -3, D + 1.36), (2.6, 4, 0.14), 'Snow', SNOW, 0.05, 1)
    tops = []
    for y, h in ((-9.0, 22), (0.6, 25), (10.0, 19)):
        b.tube([(0, y, D), (0, y, D + h * 0.55), (0, y, D + h)], [0.30, 0.22, 0.09], 'Wood', '#a37a4c', seg=8); tops.append((0, y, D + h))
        for z, w in ((0.36, 6.2), (0.58, 5.0), (0.77, 3.8)):
            zz = D + h * z; b.tube([(-w, y - 0.3, zz), (0, y - 0.35, zz), (w, y - 0.3, zz)], [0.07, 0.14, 0.07], 'Wood', '#7a5636', seg=6)
            for i in range(int(w * 1.7)): xx = -w * 0.9 + i * w * 1.8 / max(1, int(w * 1.7) - 1); b.ball((xx, y - 0.40, zz + 0.16), (0.62, 0.25, 0.22), 'Paint', '#e6dfcc', seg=7)
            b.box((0, y - 0.40, zz + 0.40), (w * 1.8, 0.26, 0.10), 'Snow', SNOW, 0.04, 1)
        for q in (-1, 1):
            for d in (0.4, 1.3, 2.2): b.tube([(0, y, D + h * 0.60), (q * W * 0.49, y + d, D + 1.0)], 0.022, 'Twig', '#22262a', seg=3)
            for i in range(1, 9): z0 = i / 9; b.tube([(q * W * 0.49 * (1 - z0), y + 0.4 * (1 - z0), D + 1 + (h * 0.60 - 1) * z0), (q * W * 0.49 * (1 - z0), y + 2.2 * (1 - z0), D + 1 + (h * 0.60 - 1) * z0)], 0.014, 'Twig', '#22262a', seg=3)
    b.tube([(0, 10.3, D + 4.2), (0, L / 2 + 1.8, D + 5.4)], 0.10, 'Wood', '#a37a4c', seg=6)
    line = [(0, -L / 2 - 8.0, D + 4.2), *tops, (0, L / 2 + 1.8, D + 5.4)]
    for a, c in zip(line, line[1:]): b.tube([a, c], 0.02, 'Twig', '#22262a', seg=3)
    ice_skirt(b, L, W, int(s) + 3)
    place = stand(s, x, 0.1, face, k); m.join(b, place, part(s)); m.part = part(s)
    if dressed:
        for a, c in zip(line, line[1:]): flags(m, place @ Vector(a), place @ Vector(c), max(6, int((Vector(a) - Vector(c)).length * 1.3)))
    return place


# ---------------------------------------------------------------- what stands ashore

def lighthouse(m, s, x):
    b = Model('l'); b.part = 'x'
    r = np.random.default_rng(3)
    for i in range(46):
        a, d = r.uniform(0, 6.28), 4 + 5.5 * r.random() ** 0.7; k = r.uniform(0.7, 1.7)
        bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=1, radius=k)
        for v in bm.verts: v.co *= r.uniform(0.8, 1.15)
        b.add(bm, 'Stone', '#5a5f66', at((math.cos(a) * d, math.sin(a) * d, 0.25 + (9.5 - d) * 0.14), (r.uniform(0, 90), r.uniform(0, 90), 0)), smooth=20)
        if d < 8: b.ball((math.cos(a) * d, math.sin(a) * d, 0.25 + (9.5 - d) * 0.14 + k * 0.72), (k * 0.7, k * 0.7, k * 0.25), 'Snow', SNOW, seg=8)
    b.lathe([(4.8, 0), (4.8, 2.2), (4.5, 2.4)], 'Stone', '#b9b4a8', seg=16); b.lathe([(4.6, 2.4), (4.3, 2.55), (0, 2.6)], 'Snow', SNOW, seg=16)
    rad = lambda z: 2.9 - 1.0 * (z - 2.4) / 17
    for i in range(6): z0, z1 = 2.4 + i * 17 / 6, 2.4 + (i + 1) * 17 / 6; b.lathe([(rad(z0), z0), (rad(z1), z1)], 'Paint', '#b8281e' if i % 2 == 0 else '#ecebe4', seg=24, caps=False)
    b.lathe([(1.9, 19.4), (2.75, 19.9), (2.75, 20.1), (1.5, 20.1)], 'Paint', '#2a2c30', seg=20); b.ring((0, 0, 21.0), 2.65, 0.05, 'Paint', '#2a2c30', seg=20, sides=4)
    for i in range(10): a = i * 0.628; b.tube([(math.cos(a) * 2.65, math.sin(a) * 2.65, 20.1), (math.cos(a) * 2.65, math.sin(a) * 2.65, 21.0)], 0.04, 'Twig', '#2a2c30', seg=3); b.tube([(math.cos(a) * 1.42, math.sin(a) * 1.42, 20.1), (math.cos(a) * 1.42, math.sin(a) * 1.42, 22.4)], 0.05, 'Paint', '#2a2c30', seg=4)
    b.cyl((0, 0, 21.2), 0.75, 1.8, 'Glow', '#ffe2a0', seg=12); b.lathe([(1.75, 22.4), (1.2, 23.3), (0.3, 23.9), (0, 24.1)], 'Paint', '#b8281e', seg=16); b.lathe([(1.5, 22.9), (0.9, 23.65), (0, 24.15)], 'Snow', SNOW, seg=14, caps=False)
    for a, z in ((0, 6), (0, 12), (60, 9), (-60, 15)): q = math.radians(a); window(b, at((math.sin(q) * rad(z), -math.cos(q) * rad(z), z), (0, 0, a)), 0.6, 0.95, 5, 0.8, '#ecebe4', False)
    b.merge(door(RED), at((0, -3.0, 2.4)))
    # The keeper's house beside it.
    b.box((7.0, 1.5, 2.6), (5.5, 7, 3.2), 'Paint', '#ecebe4')
    for q in (1, -1): c = [(7 + q * 3.2, -2.4, 4.0), (7 + q * 3.2, 5.4, 4.0), (7, 5.4, 6.6), (7, -2.4, 6.6)]; b.quad(c if q > 0 else c[::-1], 'Snow', SNOW)
    for f in (-2.0, 5.0): bm = bmesh.new(); bm.faces.new([bm.verts.new(v) for v in ((4.25, f, 4.2), (9.75, f, 4.2), (7, f, 6.4))]); b.add(bm, 'Paint', '#ecebe4', smooth=0)
    window(b, at((5.8, -2.0, 2.7)), 0.9, 1.1, 1, 0.8, RED); window(b, at((8.2, -2.0, 2.7)), 0.9, 1.1, 5, 0.8, RED)
    b.box((7.0, 1.5, 0.6), (6.4, 8, 1.4), 'Stone', '#7d8086')
    m.put(b, s, x, 0.1, 90 if x < 0 else -90)


def buoy(m, s, x, col, lean, k=1.0):
    b = Model('b'); b.part = 'x'
    b.lathe([(0.2, -0.5), (1.15, -0.2), (1.2, 0.25), (1.05, 0.5), (0.35, 0.6)], 'Paint', col, seg=16); b.lathe([(1.12, 0.36), (0.9, 0.62), (0.4, 0.70), (0, 0.7)], 'Snow', SNOW, seg=14, caps=False)
    for i in range(4): a = i * math.pi / 2 + 0.78; b.tube([(math.cos(a) * 0.6, math.sin(a) * 0.6, 0.5), (math.cos(a) * 0.22, math.sin(a) * 0.22, 2.9)], 0.045, 'Paint', col, seg=5)
    for z, r in ((1.5, 0.45), (2.3, 0.32)): b.ring((0, 0, z), r, 0.035, 'Paint', col, seg=12, sides=4)
    b.cyl((0, 0, 3.05), 0.3, 0.3, 'Paint', col, seg=12); b.cyl((0, 0, 3.32), 0.15, 0.26, 'Glow', '#ff4a2a' if col == HULL else '#4affa0', seg=8); b.box((0, 0.28, 1.95), (0.5, 0.04, 0.5), 'Paint', '#f0eee6')
    m.join(b, stand(s, x, 0.2, s * 37 % 360, k) @ at((0, 0, 0), (lean, lean * 0.5, 0)), part(s))


def gantry(m, s, col='#c8452f'):
    """A crane on rails that spans the ice, its arm out over the water behind the sheds."""
    b = Model('g'); b.part = 'x'; X, Y, H = 9.6, 5.2, 21.0
    beam = lambda a, c, t, cc=col: b.tube([a, c], t, 'Paint', cc, seg=4, caps=True, smooth=1)
    for q in (-1, 1):
        for f in (-1, 1):
            b.box((q * X, f * Y, H / 2 + 0.5), (0.85, 0.85, H - 1.0), 'Paint', col, 0.06, 1)
            b.box((q * X, f * Y, 0.55), (0.7, 2.6, 0.7), 'Paint', '#3a3e44'); [b.cyl((q * X, f * Y + d, 0.25), 0.28, 0.4, 'Paint', '#22252a', rot=(0, 90, 0), seg=12) for d in (-0.8, 0.8)]
            for i in range(5): b.box((q * X, f * Y, 1.4 + i * 0.5), (0.88, 0.88, 0.25), 'Paint', '#e8c33a' if i % 2 else '#22252a')
        b.box((q * X, 0, 6.8), (0.6, 2 * Y, 0.7), 'Paint', col); b.box((q * X, 0, 7.2), (0.55, 2 * Y - 0.8, 0.12), 'Snow', SNOW, 0.04, 1); b.box((q * X, 0, H), (0.8, 2 * Y + 0.8, 0.9), 'Paint', col)
        beam((q * X, -Y, 7.2), (q * X, Y, H - 0.4), 0.22); beam((q * X, Y, 7.2), (q * X, -Y, H - 0.4), 0.22)
    for f in (-1, 1):
        b.box((6, f * 1.8, H + 1.1), (50, 0.7, 1.4), 'Paint', col); b.box((6, f * 1.8, H + 1.88), (49.8, 0.66, 0.16), 'Snow', SNOW, 0.05, 1)
        b.box((0, f * Y, H), (2 * X, 0.7, 0.9), 'Paint', col)
        for x in np.arange(-18, 31, 3.5): b.box((x, f * 2.3, H + 2.4), (0.06, 0.06, 1.2), 'Twig', '#e8c33a')
        b.tube([(-19, f * 2.3, H + 2.95), (31, f * 2.3, H + 2.95)], 0.035, 'Twig', '#e8c33a', seg=3)
        beam((X * 0.4, f * 1.8, H + 10), (30, f * 1.8, H + 1.6), 0.13); beam((X * 0.4, f * 1.8, H + 10), (-18, f * 1.8, H + 1.6), 0.13); beam((X * 0.4, f * 1.8, H + 10), (X, f * 1.8, H + 1.6), 0.30); beam((X * 0.4, f * 1.8, H + 10), (-X * 0.3, f * 1.8, H + 1.6), 0.30)
    b.box((X * 0.4, 0, H + 10), (0.9, 4.4, 0.7), 'Paint', col); b.box((X * 0.4, 0, H + 10.42), (0.86, 4.3, 0.14), 'Snow', SNOW, 0.04, 1)
    b.box((-12, 0, H + 3.0), (6, 3.6, 2.6), 'Paint', '#e4e4de'); b.box((-12, 0, H + 4.36), (6.1, 3.7, 0.18), 'Snow', SNOW, 0.05, 1)
    b.box((2.5, 0, H + 0.4), (2.6, 3.0, 0.8), 'Paint', '#3a3e44'); b.box((4.6, 0, H - 1.2), (1.8, 1.8, 2.0), 'Paint', '#e4e4de'); b.box((4.6, 0, H - 1.0), (1.84, 1.84, 0.9), 'Paint', '#1c2a36')
    for x in (1.6, 3.4):
        for y in (-0.9, 0.9): b.tube([(x, y, H), (x, y, 14.2)], 0.03, 'Twig', '#22252a', seg=3)
    b.box((2.5, 0, 14.0), (2.5, 6.0, 0.4), 'Paint', '#e8c33a'); ribbed(b, (2.5, 0, 12.4), '#1d4f86')
    place = stand(s, 0, STREET, 180); m.join(b, place, part(s))


def shed(m, s, x, long, deep, h, col, words=None, face=None):
    """A warehouse: brick piers, big doors, a sawtooth roof."""
    b = Model('w'); b.part = 'x'
    b.box((0, deep / 2, h / 2), (long, deep, h), 'Brick', col)
    n = int(long / 5.2)
    for i in range(n + 1): xx = -long / 2 + 0.3 + i * (long - 0.6) / n; b.box((xx, -0.1, h / 2), (0.6, 0.4, h), 'Brick', shade(col, 0.85))
    b.box((0, -0.15, h + 0.15), (long + 0.4, 0.7, 0.36), 'Stone', '#b9b4a8'); b.box((0, -0.15, h + 0.42), (long + 0.3, 0.6, 0.2), 'Snow', SNOW, 0.05, 1)
    for i in range(n):
        xx = -long / 2 + 0.3 + (i + 0.5) * (long - 0.6) / n
        if i % 3 == 1:
            b.box((xx, -0.06, 1.75), (3.6, 0.12, 3.5), 'Wood', ('#2f5f7f', '#3a6a4a', '#7a2a22')[i % 3 if words else (i // 3) % 3]); [b.box((xx + a, -0.14, 1.75), (0.12, 0.08, 3.4), 'Wood', '#d8d4c8') for a in (-1.7, 0, 1.7)]; b.box((xx, -0.14, 3.45), (3.7, 0.10, 0.14), 'Wood', '#d8d4c8')
        else: window(b, at((xx, 0, 1.9)), 2.2, 1.9, 13 if i % 2 else 12, 0.6, '#d8d4c8')
        window(b, at((xx, 0, h - 1.5)), 2.4, 1.5, 5 if i % 2 else 1, 0.7, '#d8d4c8')
        w = (long - 0.6) / n; x0, x1 = xx - w / 2, xx + w / 2
        b.quad([(x0, 0.2, h + 0.3), (x1, 0.2, h + 2.4), (x1, deep, h + 2.4), (x0, deep, h + 0.3)], 'Snow', SNOW); bm = bmesh.new(); bm.faces.new([bm.verts.new(v) for v in ((x0, 0.2, h), (x1, 0.2, h), (x1, 0.2, h + 2.4), (x0, 0.2, h + 0.3))]); b.add(bm, 'Brick', shade(col, 0.9), smooth=0)
        b.quad([(x1, 0.2, h + 0.3), (x1, 0.2, h + 2.4), (x1, deep, h + 2.4), (x1, deep, h + 0.3)][::-1], 'Paint', '#56707f')
    if words: b.box((0, -0.32, h - 0.35 + 1.2), (len(words) * 0.95 + 1, 0.12, 1.5), 'Paint', '#ecebe4'); b.text(words, (0, -0.40, h - 0.35 + 1.2), 1.15, 'Paint', NAVY, 0.02, fine=1)
    m.put(b, s, x, STREET, face if face is not None else (90 if x < 0 else -90))


def jib_crane(m, s, x, col, turn_, k=1.0):
    """An old quay crane on a portal."""
    b = Model('j'); b.part = 'x'
    for q in (-1, 1):
        for f in (-1, 1): b.tube([(q * 2.4, f * 2.4, 0), (q * 1.3, f * 1.3, 7.5)], 0.22, 'Paint', col, seg=5)
        b.tube([(q * 2.0, -2.0, 2.8), (q * 2.0, 2.0, 2.8)], 0.12, 'Paint', col, seg=4); b.tube([(-2.0, q * 2.0, 2.8), (2.0, q * 2.0, 2.8)], 0.12, 'Paint', col, seg=4)
    b.cyl((0, 0, 7.8), 1.9, 0.7, 'Paint', '#3a3e44', seg=16)
    t = Model('t'); t.part = 'x'
    t.box((0, 0.6, 1.6), (2.8, 4.0, 2.8), 'Paint', col, 0.1, 1); t.box((0, -1.42, 1.9), (2.2, 0.08, 1.2), 'Paint', '#1c2a36'); t.box((0, 0.6, 3.08), (2.9, 4.1, 0.2), 'Snow', SNOW, 0.06, 1); t.tube([(0, 1.4, 3), (0, 1.8, 7.0)], 0.2, 'Paint', col, seg=5)
    top, foot = Vector((0, -11.5, 12.5)), Vector((0, -1.2, 1.4))
    for q in (-1, 1):
        t.tube([foot + Vector((q * 0.9, 0, 0)), top + Vector((q * 0.2, 0, 0))], 0.10, 'Paint', col, seg=4); t.tube([foot + Vector((q * 0.7, 0, 1.1)), top + Vector((q * 0.2, 0, 0.2))], 0.08, 'Paint', col, seg=4)
        for i in range(8): k0, k1 = i / 8, (i + 0.5) / 8; t.tube([foot.lerp(top, k0) + Vector((q * (0.9 - 0.7 * k0), 0, 0)), foot.lerp(top, k1) + Vector((q * (0.8 - 0.6 * k1), 0, 1.1 * (1 - k1)))], 0.04, 'Paint', col, seg=3, caps=False)
        t.tube([(q * 0.2, 1.8, 7.0), top], 0.03, 'Twig', '#22252a', seg=3)
    t.tube([top, top - Vector((0, 0, 6.5))], 0.03, 'Twig', '#22252a', seg=3); t.ball(tuple(top - Vector((0, 0, 6.7))), 0.3, 'Paint', '#e8c33a', seg=8)
    b.merge(t, at((0, 0, 8.1), (0, 0, turn_))); m.put(b, s, x, STREET, 90 if x < 0 else -90, k)


def old_town(m):
    """Canal houses, in plaster of every colour; masts behind them."""
    kept, paint = canal.BRICKS[:], canal.PAINTED[:]
    canal.BRICKS[:], canal.PAINTED[:] = GAY[:], GAY[::-1][:6]
    try: quays(m, OLD, (STONE,), seed=90)
    finally: canal.BRICKS[:], canal.PAINTED[:] = kept, paint


def crates(m, s, x, seed):
    r = np.random.default_rng(seed); b = Model('c'); b.part = 'x'
    for i in range(int(r.integers(3, 7))):
        c = ('#2f6fa0', '#c9772a', '#d8d4c8', '#3a7a5a')[int(r.integers(4))]; px, py, n = r.uniform(-1.1, 1.1), r.uniform(-0.8, 0.8), int(r.integers(1, 4))
        for j in range(n): b.box((px, py, 0.17 + j * 0.34), (0.82, 0.55, 0.32), 'Paint', shade(c, 0.9 + 0.1 * j)); b.box((px, py, 0.17 + j * 0.34), (0.84, 0.35, 0.06), 'Paint', '#1c2a36')
        b.box((px, py, n * 0.34 + 0.04), (0.78, 0.52, 0.09), 'Snow' if i % 2 else 'Paint', SNOW if i % 2 else '#9fb4c0', 0.02, 1)
    m.put(b, s, x, STREET + 0.03, 90 + r.normal(0, 10))


def Make():
    for l in (lamps, bulbs, folk, fronts): l.clear()
    m = Land(); r = np.random.default_rng(33)
    sea(m); quays_(m); old_town(m)
    # Out at sea.
    lighthouse(m, 52, -44)
    for s, x, c, l in ((24, 8.6, HULL, 14), (58, -8.8, '#2f7a4a', -11), (96, 9.2, HULL, 20), (150, -9.0, '#2f7a4a', 15), (222, 9.0, HULL, -16), (290, -8.6, '#2f7a4a', 12), (358, 9.2, HULL, 17)): buoy(m, s, x, c, l)
    cutter(m, 6, 17, 60, '#2f6fa0', 1.0, 9, 1); cutter(m, 40, 15, 160, '#c8452f', 0.95, -8, 2); cutter(m, -14, -18, -40, '#e0b43a', 1.0, 7, 3); cutter(m, 76, -17, 200, '#3a7a5a', 0.95, 10, 4)
    # Between the ships.
    freighter(m, 120, 34, 158, 92, HULL, 11, 'BOREAS')
    freighter(m, 196, -28, 12, 74, NAVY, 12, 'NORDSTERN', False, '#e8d9b0', ('#c8452f', '#ecebe4'))
    tug(m, 178, 13.5, 200, '#1d5a4a'); tug(m, 246, -15, 150, '#b5532e', 0.9, 'FREYA')
    freighter(m, 294, 25, 178, 104, '#2a5a44', 13, 'EVERFROST')
    freighter(m, 330, -30, -8, 66, '#c9772a', 14, 'SVALBARD', False)
    cutter(m, 268, -14, 30, '#2f6fa0', 0.9, 8, 5); tug(m, 392, 14, 170, '#23435f', 1.0, 'THOR'); cutter(m, 404, -15.5, 140, '#c8452f', 1.0, -7, 6)
    # The container port.
    for s, side, rows in ((440, 1, 3), (440, -1, 2), (466, 1, 2), (488, -1, 3), (498, 1, 3), (524, -1, 2), (532, 1, 2), (462, -1, 2)):
        b = Model('s'); b.part = 'x'; stack(b, 0, 3, 5, rows + 1, 0, int(s) + side); m.join(b, stand(s, side * (15.5 + rows * 1.3), STREET, 0), part(s))
        b = Model('s'); b.part = 'x'; stack(b, 0, 3, 4, 3, 0, int(s) + side + 7); m.join(b, stand(s + 3, side * (31 + rows * 1.3), STREET, 0), part(s))
    gantry(m, 456); gantry(m, 494, '#2f6fa0'); gantry(m, 530, '#d9a72a')
    freighter(m, 486, 62, 180, 120, NAVY, 15, 'POLARIS'); freighter(m, 500, -62, 0, 120, HULL, 16, 'HYPERION')
    # Sheds and quay cranes.
    shed(m, 566, -17, 30, 16, 7.5, '#8c4a35', 'ISKANTEN 7'); shed(m, 606, 18, 34, 16, 8.5, '#7a4334'); shed(m, 618, -17.5, 26, 14, 6.5, '#9a6a4a', 'TRANSIT'); shed(m, 652, 17.5, 24, 14, 7.0, '#84503c', 'FISKEHALL'); shed(m, 652, -17, 24, 14, 8.0, '#6b4038')
    for s, x, c, t in ((552, 10.2, '#d9a72a', 25), (586, -10.4, '#2f6fa0', -20), (588, 10.4, '#c8452f', -30), (636, -10.4, '#d9a72a', 28), (634, 10.4, '#2f7a4a', 15)): jib_crane(m, s, x, c, t)
    for i in range(16): s = float(r.uniform(PORT + 6, OLD - 6)); crates(m, s, (1 if i % 2 else -1) * float(r.uniform(7.6, 9.2)), i)
    # The old town.
    drawbridge(m, LIFT); bridge(m, STONE); bridge(m, END, True, 6.0)
    tall_ship(m, 1036, 0, 74, 1.05)
    for s, x in ((720, -34), (744, 36), (790, -36), (830, 38), (884, -36), (912, 38), (960, -35), (990, 36)): tall_ship(m, s, x, 0 if x < 0 else 180, 0.95, False)
    for i, s in enumerate(np.arange(OLD + 30, LAST - 20, 21.0)): crates(m, s, (1 if i % 2 else -1) * 9.0, 60 + i)
    church(m, 800, 58, -90, 38.0)
    for s, x, w, c in ((36, 8.6, 'KAFFE', BLUE), (436, 9.0, 'SUPPE', RED), (640, -8.6, 'KAFFE', GREEN), (742, -9.0, 'FISK', BLUE), (796, 9.0, 'REJER', RED), (886, 9.0, 'FISKEBAR', BLUE), (900, -9.0, 'WAFFLES', '#a8762a'), (914, -9.0, 'OYSTERS', RED)):
        canal.TOWN, kept = PORT if s > PORT else 500.0, canal.TOWN
        stall(m, s, x, w, -90 if x > 0 else 90, c); canal.TOWN = kept
    gate(m, 2.0, 'START', BLUE); gate(m, LENGTH, 'FINISH', '#a3201f')
    for s in (-8, 14, 26): m.part = part(s); [m.box(tuple(spot(s, q * 6.2, 1.9)), (0.1, 0.1, 3.8), 'Wood', '#5a4a3a') for q in (-1, 1)]; flags(m, spot(s, -6.2, 3.75), spot(s, 6.2, 3.75), 22)
    for s in (722, 752, 772, 800, 826, 872, 896, 916, 931, 949, 967, 985): m.part = part(s); flags(m, spot(s, -FRONT + 0.1, 6.6), spot(s + 1, FRONT - 0.1, 6.8), 40)
    for s in (738, 786, 814, 884, 906, 958): m.part = part(s); garland(m, spot(s, -FRONT + 0.1, 6.4), spot(s + 1.5, FRONT - 0.1, 6.6), 1.4, 22, (WHITE, WHITE, '#ffb35a'))
    stand_rows(m, 928, 952, -1); stand_rows(m, 928, 952, 1)
    m.part = part(LAST - 1); m.join(_box((0, 0, 0.5), (10.6, 0.4, 1.3), 'Brick', '#6b4a40'), stand(1020.2, 0), part(LAST - 1)); m.sweep(lambda q: [(-120, 0.1), (120, 0.1)], 1020, 1090, 10, 'Snow', SNOW)
    for side in (-1, 1): m.part = part(OLD); m.sweep(lambda q: [(16, STREET - 0.1), (60, STREET - 0.3)], OLD, 860, 8, 'Snow', SNOW, side); m.part = part(900); m.sweep(lambda q: [(16, STREET - 0.1), (60, STREET - 0.3)], 860, LAST, 8, 'Snow', SNOW, side)
    crowds()
    return m


def crowds():
    for side in (-1, 1):
        for s in np.arange(-14, 30, 0.8):
            if dice.random() < 0.5: people_at(s + dice.normal(0, 0.2), side * (8.2 + dice.uniform(-0.2, 1.6)), 0.55, -90 * side + dice.normal(0, 20))
        s = 34.0
        while s < OLD - 6:
            h = up(s)
            for i in range(int(dice.integers(1, 4))): people_at(s + i * 0.65 + dice.normal(0, 0.1), side * (dice.uniform(7.9, 9.4) if s < PORT else dice.uniform(6.6, 7.2)), h + 0.01, -90 * side + dice.normal(0, 28))
            s += dice.uniform(9, 24)
        s = OLD + 6
        while s < LENGTH - 14:
            k = ramp(OLD, LENGTH - 60, s)
            for i in range(int(dice.integers(1, 5))):
                if min(abs(s - STONE), abs(s - LIFT)) > 6: people_at(s + i * 0.62 + dice.normal(0, 0.1), side * dice.uniform(6.2, 7.4), STREET + 0.03, -90 * side + dice.normal(0, 22))
            s += dice.uniform(2.5, 5) + (1 - k) * 5
        for s in np.arange(LENGTH + 36, LAST - 16, 0.9): people_at(s, side * dice.uniform(6.0, 7.6), STREET + 0.03, -90 * side + dice.normal(0, 22))


def places(): return canal.places(mills=())
