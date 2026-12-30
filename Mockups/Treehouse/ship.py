"""2. The pirate ship: a hull in the branches, its bow at -y, the tree for a mainmast at (0, 0)."""
from parts import *

F, BOW, STERN = 2.30, -3.05, 1.30          # the deck, and from where to where the hull goes
C0, C1, CH = 0.38, 1.22, 1.42              # the cabin at the back, and how high it is
HULL, BAND, GILT = ('#6e452a', '#7a4e30', '#633d25'), '#a8432f', '#d9a53a'
FACING, HOOKS = 250, ((-0.80, -1.55, F + 1.55), (0.80, -1.55, F + 1.55))
LAMPS = [((0.0, 0.82, F + 1.05), 9, 0.06, (1.0, 0.70, 0.38)), ((0.62, C0 - 0.14, F + 1.02), 3.0, 0.05, (1.0, 0.66, 0.32)), ((0, STERN + 0.36, F + 1.75), 3.0, 0.05, (1.0, 0.66, 0.32)), ((0.10, -1.50, F + 0.80), 2.4, 0.06, (1.0, 0.70, 0.38))]
TRUNK = [(0, 0, -0.1, 0.42), (0.02, 0, 0.35, 0.31), (-0.03, 0.02, 1.4, 0.26), (0, 0.02, 2.6, 0.22), (0.02, 0.05, 4.2, 0.19), (0.0, 0.1, 5.8, 0.11), (0.1, 0.1, 7.0, 0.03)]
LIMBS = [[(0, 0, 0.95, 0.15), (-0.72, 0.15, 1.45, 0.13), (-1.40, 0.42, 2.2, 0.115), (-1.75, 0.7, 3.4, 0.085), (-1.95, 0.8, 4.7, 0.03)], [(0, 0.0, 1.0, 0.14), (0.74, 0.25, 1.50, 0.125), (1.38, 0.62, 2.3, 0.105), (1.65, 0.95, 3.5, 0.075), (1.75, 1.0, 4.8, 0.03)],
         [(0, 0.05, 4.4, 0.12), (-0.6, -0.1, 5.1, 0.08), (-1.2, -0.3, 5.8, 0.03)], [(0.0, 0.05, 4.6, 0.12), (0.7, 0.0, 5.3, 0.08), (1.2, -0.2, 6.0, 0.03)], [(0, 0.1, 4.6, 0.10), (0.0, 0.8, 5.3, 0.07), (-0.2, 1.4, 5.9, 0.03)]]
CLUMPS = [(0.1, 0.1, 6.95, 1.0), (-1.2, -0.2, 6.05, 0.92), (1.25, -0.2, 6.2, 0.92), (-0.2, 1.4, 6.0, 0.95), (-1.95, 0.85, 5.05, 0.88), (1.8, 1.05, 5.15, 0.88), (-1.0, 1.1, 5.6, 0.7), (0.9, 1.3, 5.8, 0.75), (0.1, -0.75, 6.35, 0.7), (-2.3, 1.2, 4.5, 0.5), (2.2, 0.8, 4.6, 0.5)]
mix = lambda a, b, t: a + (b - a) * t


def half(t):
    """How far from the middle the rail is, from bow (0) to stern (1)."""
    return 0.94 * (1 - (1 - min(1, t / 0.46)) ** 2.3) ** 0.75 * (1 - 0.17 * max(0, (t - 0.6) / 0.4) ** 2) + 0.012


def rim(t): return F + 0.56 + 0.44 * (1 - t) ** 3 + 0.02 * t
def keel(t): return 1.30 + 0.95 * max(0, 1 - t / 0.42) ** 2.2 + 0.20 * max(0, (t - 0.7) / 0.3) ** 2


def skin(t, u, s, out=0.0):
    """A spot on the hull: t from bow to stern, u from keel to rail, s which side."""
    w = half(t) * (math.sin(min(1, u * 1.18) * math.pi / 2) ** 0.72 if u > 0 else 0) * (1 - 0.05 * max(0, u - 0.8) / 0.2); y = mix(BOW, STERN, t) + 0.78 * (1 - t) ** 5 * max(0, 1 - u) ** 1.2; n = 1 - 0.8 * (1 - t) ** 6; return V(s * (w + out * n), y - out * 0.7 * (1 - t) ** 6, mix(keel(t), rim(t), u))


def inner(y, z):
    """How wide it is inside at that spot."""
    a, b = 0.0, 1.0
    for _ in range(18):  # its bow leans out, so what's at y up here started further back
        t = (a + b) / 2; u = (z - keel(t)) / (rim(t) - keel(t)); a, b = (t, b) if skin(t, max(0, u), 1).y < y else (a, t)
    return max(0, skin(t, u, 1).x - 0.04) if u > 0 else 0


def strake(m, u0, u1, s, col, r, mat='Panel', out=0.0, thick=0.035, t0=0.0, t1=1.0, n=34):
    """One plank of the hull, from bow to stern."""
    bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv'); o = r.random(); rings = []
    for i in range(n + 1): t = mix(t0, t1, i / n); rings.append([bm.verts.new(p) for p in (skin(t, u0, s, out + 0.012), skin(t, u1, s, out), skin(t, u1, s, out - thick), skin(t, u0, s, out - thick))])
    long = mix(0, STERN - BOW, 1)
    for i in range(n):
        for j in range(4):
            q = [(i, j), (i + 1, j), (i + 1, (j + 1) % 4), (i, (j + 1) % 4)]; f = bm.faces.new([rings[a][b] for a, b in (q if s > 0 else q[::-1])])
            for l, (a, b) in zip(f.loops, q if s > 0 else q[::-1]): l[lay].uv = (o + (0.16 if b in (1, 2) else 0), o + a / n * long * 1.1)
    bm.faces.new(rings[0][::s]); bm.faces.new(rings[-1][::-s]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, mat, col, smooth=40, uv='own')


def cannon(m):
    """Its mouth to -y, on z = 0."""
    for y in (-0.16, 0.16): [m.cyl((s * 0.13, y, 0.055), 0.055, 0.035, 'Panel', '#4e2f1d', rot=(0, 90, 0), seg=16, bevel=0.005) for s in (-1, 1)]; m.tube([(-0.15, y, 0.055), (0.15, y, 0.055)], 0.014, 'Steel', '#3a3a40', seg=8)
    for s in (-1, 1): m.slab([(-0.24, 0.05), (0.24, 0.05), (0.24, 0.14), (0.10, 0.17), (0.02, 0.23), (-0.18, 0.23)], 0.035, 'Panel', '#8a3a2c', m=move(s * 0.095 - 0.0175, 0, 0) @ turn(90, 0, 90), bevel=0.004)
    m.lathe([(0, -0.045), (0.028, -0.035), (0.020, -0.012), (0.088, 0), (0.090, 0.10), (0.082, 0.11), (0.076, 0.30), (0.083, 0.31), (0.083, 0.34), (0.066, 0.36), (0.058, 0.60), (0.076, 0.63), (0.074, 0.67), (0.044, 0.67), (0.040, 0.45), (0, 0.45)], 'Steel', '#4a4a52', c=(0, 0.28, 0.255), rot=(87, 0, 0), seg=26)


def flamingo(m):
    """Off the lawn, tied on for a figurehead: looks to -y."""
    pink = '#f0648c'; m.ball((0, 0, 0), (0.115, 0.22, 0.115), 'Plastic', pink, seg=18, rot=(-28, 0, 0)); m.ball((0, 0.17, 0.10), (0.06, 0.13, 0.05), 'Plastic', shade(pink, 0.9), seg=12, rot=(-40, 0, 0)); m.tube([(0, -0.16, -0.05), (0, -0.33, 0.04), (0, -0.28, 0.22), (0, -0.34, 0.35), (0, -0.45, 0.31)], [0.045, 0.036, 0.030, 0.046, 0.034], 'Plastic', pink, seg=10, smooth_path=4); m.tube([(0, -0.46, 0.31), (0, -0.53, 0.23)], [0.028, 0.006], 'Plastic', '#26222a', seg=7); [m.ball((s * 0.042, -0.365, 0.36), 0.010, 'Gloss', '#17161a', seg=8) for s in (-1, 1)]
    for y in (0.02, 0.07): m.ring((0, y, 0), 0.122, 0.010, 'Cloth', ROPE, rot=(90 - 28, 0, 0), seg=24, sides=6)


def Ship():
    m = Model('Ship'); r = random.Random(5); Oak(m, TRUNK, LIMBS); n = 9; dark = '#4e2f1d'
    # The hull: nine planks a side, a red band, gilt lines and a rail. The keel, stem and stern.
    for s in (-1, 1):
        for i in range(n): strake(m, i / n, (i + 1) / n, s, BAND if i == 6 else shade(HULL[i % 3], r.uniform(0.92, 1.08)), r, 'Paint' if i == 6 else 'Panel')
        for u in (6 / n, 7 / n): strake(m, u - 0.008, u + 0.012, s, GILT, r, 'Paint', out=0.022, thick=0.02)
        strake(m, 0.985, 1.03, s, dark, r, out=0.035, thick=0.105)
    m.tube([skin(0, 1.10, 1) * 1.0 - V(skin(0, 1.10, 1).x, 0.03, 0), skin(0, 0.6, 1) - V(skin(0, 0.6, 1).x, 0.03, 0), skin(0, 0.2, 1) - V(skin(0, 0.2, 1).x, 0.02, 0), V(0, skin(0.12, 0, 1).y, keel(0.12) - 0.02), V(0, skin(0.42, 0, 1).y, keel(0.42) - 0.02), V(0, -0.33, keel(0.63) - 0.02)], 0.055, 'Panel', dark, seg=10, smooth_path=5); m.tube([V(0, 0.30, keel(0.77) - 0.02), V(0, STERN, keel(1) - 0.02), V(0, STERN + 0.03, F)], 0.055, 'Panel', dark, seg=10, smooth_path=4)
    # Its back: boards across, and two windows with a light behind them, up to the cabin's roof.
    W = 0.80; holes = [(s * 0.36 - 0.17, s * 0.36 + 0.17, F + 0.50, F + 0.98) for s in (-1, 1)]; z = keel(1) + 0.02
    while z < F + CH - 0.02:
        u = (z - keel(1)) / (rim(1) - keel(1)); w = skin(1, min(u, 1), 1).x if u < 1 else W - 0.03 * (z - rim(1)); w += 0.01
        for a, b in cutout(-w, w, [h[:2] for h in holes if h[2] < z + 0.055 < h[3]]): beam(m, (a, STERN - 0.005, z + 0.055), (b, STERN - 0.005, z + 0.055), 0.03, 0.115, BAND if F + 0.26 < z < F + 0.38 else shade(r.choice(HULL), r.uniform(0.92, 1.08)), 'Paint' if F + 0.26 < z < F + 0.38 else 'Panel', r=r)
        z += 0.115
    def window(c, rot):
        keep, m.place = m.place, m.place @ at(c, rot)
        for a, b in (((-0.17, 0, -0.24), (0.17, 0, -0.24)), ((-0.17, 0, 0.24), (0.17, 0, 0.24)), ((-0.17, 0, -0.27), (-0.17, 0, 0.27)), ((0.17, 0, -0.27), (0.17, 0, 0.27))): beam(m, a, b, 0.045, 0.045, GILT, 'Paint')
        for k in range(-3, 4): m.tube([(max(-0.16, k * 0.11 - 0.24), 0.005, -0.24 + max(0, -0.16 - (k * 0.11 - 0.24))), (min(0.16, k * 0.11 + 0.24), 0.005, 0.24 - max(0, k * 0.11 + 0.24 - 0.16))], 0.006, 'Paint', dark, seg=5); m.tube([(min(0.16, -k * 0.11 + 0.24), 0.005, -0.24 + max(0, -k * 0.11 + 0.24 - 0.16)), (max(-0.16, -k * 0.11 - 0.24), 0.005, 0.24 - max(0, -0.16 + k * 0.11 + 0.24))], 0.006, 'Paint', dark, seg=5)
        m.quad([(-0.17, 0.02, -0.24), (0.17, 0.02, -0.24), (0.17, 0.02, 0.24), (-0.17, 0.02, 0.24)], 'Glow', '#a8641e', alpha=0.0); m.place = keep
    for s in (-1, 1): window((s * 0.36, STERN + 0.012, F + 0.74), (0, 0, 180))
    sign(m, 'REMATCH', (0, STERN + 0.03, F + 0.14), 0.17, (0, 0, 180), dark, GILT); lantern(m, (0, STERN + 0.36, F + 2.02), 1.5, '#8a6a2a'); m.tube([(0, STERN, F + 1.52), (0, STERN + 0.14, F + 2.0), (0, STERN + 0.36, F + 2.03)], 0.014, 'Steel', '#8a6a2a', seg=8, smooth_path=4)
    # The deck, with a hole for the tree, and the cabin on it.
    k = 13
    for i in range(k):
        x = (i - (k - 1) / 2) * 0.138; ys = [BOW + 0.02 * j for j in range(int((STERN - BOW) / 0.02))]; ok = [y for y in ys if inner(y, F - 0.04) > abs(x) + 0.085]
        if ok: [beam(m, (x, a, F - 0.0175), (x, b, F - 0.0175), 0.131, 0.035, shade('#b98650', r.uniform(0.85, 1.08)), r=r) for a, b in cutout(ok[0], STERN - 0.03, round_hole(0.02, 0, 0.26)(x))]
    w0, w1 = inner(C0, F + 0.5) - 0.02, W - 0.03; door = (w0 - 0.72, w0 - 0.10, F, F + 1.16); port = (w0 + 0.22, w0 + 0.62, F + 0.62, F + 1.0)
    upright(m, (-w0, C0), (w0, C0), F, lambda s: F + CH - 0.04, ('#8a5a34', '#94623a'), r, holes=[door, port], wide=0.12)
    for s in (-1, 1): a, b = ((w0, C0), (w1, STERN)) if s > 0 else ((-w1, STERN), (-w0, C0)); upright(m, a, b, F + 0.5, lambda q: F + CH - 0.04, ('#8a5a34', '#94623a'), r, wide=0.12, holes=[(0.32, 0.66, F + 0.72, F + 1.06)]); keep, m.place = m.place, at((s * (mix(w0, w1, 0.53) + 0.014), mix(C0, STERN, 0.53), F + 0.89), (0, 0, 90 * s)); m.ring((0, 0, 0), 0.17, 0.028, 'Paint', GILT, rot=(90, 0, 0), seg=28); m.cyl((0, 0.012, 0), 0.17, 0.004, 'Glow', '#a8641e', rot=(90, 0, 0), seg=24, alpha=0.0); [m.box((0, -0.006, 0), q, 'Paint', dark) for q in ((0.012, 0.012, 0.32), (0.32, 0.012, 0.012))]; m.place = keep
    a, b = door[0] - w0, door[1] - w0
    for x in (a - 0.01, b + 0.01): post(m, x, C0 - 0.022, F, door[3], 0.05, GILT, mat='Paint')
    beam(m, (a - 0.035, C0 - 0.022, door[3] + 0.02), (b + 0.035, C0 - 0.022, door[3] + 0.02), 0.05, 0.05, GILT, 'Paint'); skull(m, ((a + b) / 2, C0 - 0.03, door[3] + 0.125), 0.105); c = (port[0] + port[1]) / 2 - w0; m.ring((c, C0 - 0.02, F + 0.81), 0.20, 0.03, 'Paint', GILT, rot=(90, 0, 0), seg=30); [m.box((c, C0 - 0.012, F + 0.81), q, 'Paint', dark) for q in ((0.014, 0.014, 0.4), (0.4, 0.014, 0.014))]
    floor(m, -w0 - 0.10, w0 + 0.10, C0 - 0.16, STERN + 0.06, F + CH, ('#b98650', '#a9743f'), r, wide=0.13)
    for s in (-1, 1):  # the rail up there
        for y in (C0 - 0.10, 0.80, STERN): post(m, s * (w0 + 0.04), y, F + CH, F + CH + 0.44, 0.05, dark)
        beam(m, (s * (w0 + 0.04), C0 - 0.16, F + CH + 0.45), (s * (w0 + 0.04), STERN + 0.06, F + CH + 0.45), 0.07, 0.04, dark); [m.lathe([(0.014, 0), (0.026, 0.12), (0.014, 0.24), (0.020, 0.43)], 'Panel', GILT, c=(s * (w0 + 0.04), C0 + 0.02 + 0.12 * i, F + CH), seg=9) for i in range(8) if abs(C0 + 0.02 + 0.12 * i - 0.80) > 0.05]
    beam(m, (-w0 - 0.07, STERN, F + CH + 0.45), (w0 + 0.07, STERN, F + CH + 0.45), 0.07, 0.04, dark); [m.lathe([(0.014, 0), (0.026, 0.12), (0.014, 0.24), (0.020, 0.43)], 'Panel', GILT, c=(-w0 + 0.12 * i + 0.06, STERN, F + CH), seg=9) for i in range(int(2 * w0 / 0.12))]
    # The wheel, on the cabin's roof, and steps up to it.
    keep, m.place = m.place, at((0.42, C0 + 0.10, F + CH)); m.lathe([(0.09, 0), (0.05, 0.08), (0.04, 0.40), (0.06, 0.50), (0, 0.52)], 'Panel', dark, seg=14); q = V(0, -0.10, 0.46); m.ring(q, 0.17, 0.020, 'Panel', '#a9743f', rot=(90, 0, 0), seg=32); m.cyl(q, 0.045, 0.07, 'Steel', BRASS, rot=(90, 0, 0), seg=18)
    for i in range(8): e = i * math.pi / 4; m.tube([q, q + V(0.265 * math.cos(e), 0, 0.265 * math.sin(e))], [0.014, 0.017], 'Panel', '#a9743f', seg=8)
    m.place = keep
    for s in (0, 1): beam(m, (-0.42 - 0.34 * s, C0 - 0.42, F), (-0.42 - 0.34 * s, C0 - 0.12, F + CH + 0.12), 0.03, 0.06, dark)
    for i in range(5): t = (i + 0.8) / 5.6; beam(m, (-0.76, C0 - 0.42 + 0.30 * t, F + CH * t), (-0.42, C0 - 0.42 + 0.30 * t, F + CH * t), 0.08, 0.028, '#a9743f')
    # Mast, sail, flag, bowsprit, and what holds them.
    my = -1.62; top = F + 3.05; m.tube([(0, my, F - 0.5), (0, my, F + 1.5), (0, my, top)], [0.070, 0.060, 0.032], 'Panel', '#8a5a34', seg=14); m.ring((0, my, F + 0.02), 0.085, 0.022, 'Cloth', ROPE, seg=20)
    for z_, w in ((F + 2.62, 0.92), (F + 1.22, 1.02)): m.tube([(-w, my - 0.08, z_), (0, my - 0.09, z_ + 0.02), (w, my - 0.08, z_)], [0.020, 0.032, 0.020], 'Panel', '#6e452a', seg=10); m.ring((0, my - 0.04, z_), 0.085, 0.013, 'Cloth', ROPE, seg=18, rot=(20, 0, 0)); [m.ball((s * w, my - 0.08, z_), 0.03, 'Panel', '#4e2f1d', seg=10) for s in (-1, 1)]
    belly = lambda x, v: my - 0.12 - 0.34 * (1 - (x / 0.95) ** 2) * math.sin(math.pi * (0.10 + 0.80 * v)) ** 0.8
    for i in range(7): x0, x1 = -0.90 + i * 1.80 / 7, -0.90 + (i + 1) * 1.80 / 7; cloth(m, lambda u, v: ((mix(x0, x1, u)) * mix(1.04, 0.94, v), belly(mix(x0, x1, u), v), mix(F + 1.24, F + 2.60, v) + 0.07 * (1 - v) * (1 - (mix(x0, x1, u) / 0.9) ** 2)), '#efe7d2' if i % 2 else BAND, nx=5, ny=14, thick=0.005)
    skull(m, (0, belly(0, 0.55) - 0.030, F + 1.98), 0.36, dark='#17161a', col='#17161a' if False else '#f7f3e8'); m.tube([(0, my, top - 0.02), (0, my, top + 0.42)], 0.012, 'Panel', '#8a5a34', seg=8); m.ball((0, my, top + 0.43), 0.026, 'Paint', GILT, seg=12)
    cloth(m, lambda u, v: (0.012 + 0.58 * u, my + 0.05 * math.sin(u * 7) * u, top + 0.40 - 0.36 * (1 - v) - 0.05 * u * u), '#1b1b1e', thick=0.004); skull(m, (0.28, my - 0.012, top + 0.215), 0.135)
    tip = V(0, BOW - 1.02, F + 1.42); m.tube([(0, BOW + 0.62, F + 0.62), (0, BOW, F + 0.94), tip], [0.055, 0.050, 0.024], 'Panel', '#8a5a34', seg=12); m.ball(tip, 0.032, 'Paint', GILT, seg=12)
    for a, b in ((tip, (0, my, top - 0.10)), ((0, BOW - 0.35, F + 1.10), (0, my, F + 1.9)), ((0, my, top - 0.12), (0, 0.02, 4.75))): rope(m, hang(a, b, 0.03), 0.009, fine=0)
    for s in (-1, 1):  # shrouds, to climb up by
        feet = [skin((y - BOW) / (STERN - BOW), 1.02, s, 0.01) for y in (my - 0.12, my + 0.10, my + 0.32, my + 0.54)]; head = V(s * 0.05, my, F + 2.2); [rope(m, [p, head], 0.008) for p in feet]; [rope(m, [feet[0].lerp(head, t), feet[-1].lerp(head, t)], 0.006) for t in (k_ / 9 for k_ in range(1, 8))]
    # The crow's nest: a barrel, round the trunk.
    cz = 4.62; m.cyl((0, 0.05, cz), 0.44, 0.04, 'Panel', '#8a5a34', seg=22); [beam(m, (0.40 * math.cos(e), 0.05 + 0.40 * math.sin(e), cz), (0.45 * math.cos(e), 0.05 + 0.45 * math.sin(e), cz + 0.50), 0.112, 0.022, shade('#9a6a3e', r.uniform(0.86, 1.08)), up=(math.cos(e), math.sin(e), 0)) for e in (j * math.tau / 24 for j in range(24))]; [m.ring((0, 0.05, cz + h), q, 0.011, 'Steel', '#6d6e73', seg=36, sides=6) for h, q in ((0.09, 0.425), (0.40, 0.452))]
    for j in range(7): z_ = F + 0.32 + 0.30 * j; m.tube([(-0.24, -0.16, z_), (0.0, -0.235, z_), (0.24, -0.16, z_)], 0.014, 'Panel', '#b98650', seg=7)  # steps nailed on
    # Guns: two on deck, and what the lower ones stick out of. The figurehead, the anchor and the net.
    for s in (-1, 1): y = -0.62; m.merge(cannon_(), move(s * (inner(y, F + 0.2) - 0.40), y, F) @ turn(z=90 * s)); keep, m.place = m.place, Matrix.Identity(4); p = skin((y - BOW) / (STERN - BOW), (F + 0.27 - keel(0.56)) / (rim(0.56) - keel(0.56)), s, 0.02); m.box(p, (0.03, 0.30, 0.26), 'Paint', GILT, bevel=0.006); m.box(p + V(s * 0.012, 0, 0), (0.02, 0.22, 0.18), 'Plastic', '#0c0c10'); m.cyl(p + V(s * 0.08, 0, 0), 0.062, 0.24, 'Steel', '#4a4a52', rot=(0, 90, 0), seg=20); m.cyl(p + V(s * 0.205, 0, 0), 0.040, 0.004, 'Plastic', '#0c0c10', rot=(0, 90, 0), seg=16); m.box(p + V(s * 0.09, 0, 0.17), (0.18, 0.28, 0.02), 'Paint', BAND, bevel=0.004, rot=(0, -12 * s, 0)); m.place = keep
    m.merge(flamingo_(), move(0, BOW - 0.27, F + 0.66) @ turn(x=-18)); a = skin(0.13, 0.80, -1, 0.05); m.tube(hang(a, a + V(-0.10, -0.02, -1.20), 0.0, 3), 0.010, 'Steel', '#4a4a52', seg=6); keep, m.place = m.place, at(a + V(-0.10, -0.02, -1.62), (0, 5, 40)); iron = '#3a3a42'
    m.ring((0, 0, 0.46), 0.045, 0.011, 'Steel', iron, rot=(90, 0, 0), seg=18); m.tube([(0, 0, 0.42), (0, 0, 0)], [0.022, 0.030], 'Steel', iron, seg=10); m.tube([(0, -0.16, 0.34), (0, 0.16, 0.34)], 0.016, 'Steel', iron, seg=8); m.tube([(-0.22, 0, 0.16), (-0.15, 0, 0.04), (0, 0, -0.02), (0.15, 0, 0.04), (0.22, 0, 0.16)], [0.014, 0.026, 0.032, 0.026, 0.014], 'Steel', iron, seg=10, smooth_path=4); [m.slab([(-0.05, 0), (0.05, 0), (0, 0.10)], 0.016, 'Steel', iron, m=move(s * 0.205, 0.008, 0.115) @ turn(90, -35 * s, 0)) for s in (-1, 1)]; m.place = keep
    net = lambda u, v: mix(skin((mix(-1.42, -0.92, 1) - 0.34 + 0.68 * u + 0.0 - BOW) / (STERN - BOW), 1.02, 1, 0.045), V(1.62, -1.60 + 1.0 * u, 0.02), 1 - v) + V(0.10 * math.sin(math.pi * v), 0, -0.05 * math.sin(math.pi * u) * v)
    for i in range(6): rope(m, [net(i / 5, k_ / 8) for k_ in range(9)], 0.011, fine=0)
    for j in range(10): rope(m, [net(i / 5, j / 9.4) for i in range(6)], 0.010, fine=0); [knot(m, net(i / 5, j / 9.4), 0.021) for i in range(6)]
    [m.cyl(net(u, 0) + V(0.02, 0, 0.05), 0.02, 0.22, 'Panel', '#8a5a34', rot=(0, 20, 0), seg=8) for u in (0, 1)]; p = skin(0.62, 1.0, -1); beam(m, p + V(0.50, 0, 0.05), p + V(-1.05, 0.0, 0.07), 0.24, 0.035, '#b98650')  # and the plank
    # The cradle it lies in.
    for y in (-1.95, 0.98):
        t = (y - BOW) / (STERN - BOW)
        for s in (-1, 1): p = skin(t, 0.42, s, 0.06); beam(m, (s * 0.98, y, -0.1), p + V(0, 0, 0.02), 0.11, 0.11, '#7a5a3a'); beam(m, (s * 0.86, y, 0.50), (-s * 0.25, y, keel(t) - 0.12), 0.05, 0.09, shade('#7a5a3a', 0.92))
        beam(m, (-0.98, y, keel(t) - 0.10), (0.98, y, keel(t) - 0.10), 0.09, 0.12, shade('#7a5a3a', 0.95))
    lantern(m, (0.62, C0 - 0.14, F + 1.30), 1.1, '#8a6a2a'); lantern(m, (0.10, my + 0.13, F + 1.21), 1.0, '#8a6a2a'); [beam(m, (-0.17, -2.12 + s * 0.040, F + 0.05 + 0.10 * k), (0.17, -2.12 + s * 0.040, F + 0.05 + 0.10 * k), 0.26 if k == 2 else 0.02, 0.09, shade('#a9743f', 0.9 + 0.08 * k)) for k in range(3) for s in ((-3, 3) if k < 2 else (0,))]; deck(m, r, my); return m


def cannon_(): c = Model('Cannon'); cannon(c); return c
def flamingo_(): c = Model('Flamingo'); flamingo(c); return c


def deck(m, r, my):
    """What's on it: the loot, a barrel, and a map."""
    keep, m.place = m.place, at((-0.42, -1.20, F), (0, 0, 28)); w, d, h = 0.46, 0.30, 0.20
    for k in range(3): [beam(m, (-w / 2, s * d / 2, h * (k + 0.5) / 3), (w / 2, s * d / 2, h * (k + 0.5) / 3), 0.018, h / 3 - 0.004, shade('#7a4e30', r.uniform(0.9, 1.1))) for s in (-1, 1)]; [beam(m, (s * w / 2, -d / 2, h * (k + 0.5) / 3), (s * w / 2, d / 2, h * (k + 0.5) / 3), 0.018, h / 3 - 0.004, '#7a4e30') for s in (-1, 1)]
    for x in (-w / 2, 0, w / 2): m.box((x, -d / 2 - 0.010, h / 2), (0.035, 0.010, h + 0.01), 'Steel', BRASS, bevel=0.002)
    m.ball((0, 0, h - 0.05), (w * 0.47, d * 0.46, 0.09), 'Steel', '#d9a53a', seg=18)
    for i in range(70): a, q = r.uniform(0, math.tau), math.sqrt(r.random()); x, y = q * w * 0.44 * math.cos(a), q * d * 0.43 * math.sin(a); m.cyl((x, y, h - 0.045 + 0.09 * math.sqrt(max(0, 1 - q * q * 0.9))), 0.021, 0.005, 'Steel', '#e8b84a', rot=(r.uniform(-35, 35), r.uniform(-35, 35), 0), seg=12)
    for i in range(5): a = 0.2 + i * 0.62; t0, t1 = math.radians(10 + 160 * i / 5), math.radians(10 + 160 * (i + 1) / 5); p = lambda t: V(0, d / 2 + 0.03 + 0.10 - 0.15 * math.cos(t) * 0.7, h + 0.13 + 0.15 * math.sin(t - 0.6)); beam(m, p((t0 + t1) / 2) - V(w / 2, 0, 0), p((t0 + t1) / 2) + V(w / 2, 0, 0), 0.10, 0.016, '#7a4e30', roll=math.degrees((t0 + t1) / 2) - 100)
    [m.ball((x, y, h + 0.055), 0.022, 'Jewel', c, seg=8, smooth=1) for x, y, c in ((0.08, -0.03, '#d8344a'), (-0.09, 0.02, '#2f9f6a'), (0.0, 0.05, '#3b7ee0'))]; m.place = keep
    c = V(-0.40, C0 - 0.62, F); m.lathe([(0, 0), (0.115, 0), (0.150, 0.13), (0.155, 0.20), (0.150, 0.27), (0.118, 0.40), (0.10, 0.40), (0.10, 0.385), (0, 0.385)], 'Panel', '#8a5a34', c=c, seg=22); [m.ring(c + V(0, 0, z), q, 0.007, 'Steel', '#6d6e73', seg=28, sides=6) for z, q in ((0.06, 0.134), (0.13, 0.152), (0.27, 0.152), (0.34, 0.137))]
    m.ball((0.30, -1.22, F + 0.045), 0.045, 'Steel', '#3a3a40', seg=14); m.ball((0.40, -1.20, F + 0.045), 0.045, 'Steel', '#3a3a40', seg=14); m.ball((0.36, -1.29, F + 0.045), 0.045, 'Steel', '#3a3a40', seg=14); m.ball((0.355, -1.235, F + 0.118), 0.045, 'Steel', '#3a3a40', seg=14)
    m.ring((0.45, -1.95, F + 0.02), 0.11, 0.017, 'Cloth', ROPE, seg=26); m.ring((0.45, -1.95, F + 0.05), 0.105, 0.017, 'Cloth', ROPE, seg=26); m.ring((0.45, -1.95, F + 0.08), 0.10, 0.017, 'Cloth', ROPE, seg=26)
