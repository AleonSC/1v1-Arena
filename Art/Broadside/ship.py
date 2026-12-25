"""The ship, its cannon, sails and flag. Everything that has to be where the rules think it is comes from base.py."""
from base import *

LEVELS = [-1.22, -1.0, -0.8, -0.6, -0.4, -0.2, 0.0, 0.21, 0.42, 0.62, 0.82, 1.01, 1.2, 1.36, 1.52, 1.68, 1.85, 2.0]
PORTS = [g + s * PORT_HALF for g in GUN_Z for s in (-1, 1)]
LAP = 0.024


def stations(y):
    """How far along the planking is divided at a height: the ends of the ports and decks, and close together round the bow."""
    zs = sorted(set([STERN, -6.2, -5.4, -4.6, -4.0, WAIST_AFT] + PORTS + [-2.7, -2.0, 0.3, 0.85, 1.3, WAIST_FORE]))
    end = bow(y)
    return zs + [WAIST_FORE + (end - WAIST_FORE) * (1 - (1 - i / 14) ** 1.6) for i in range(1, 15)]


def top_at(z0, z1):
    """The top of the side at both ends of a piece of planking."""
    mid = (z0 + z1) / 2
    if mid > WAIST_FORE: return rail(max(z0, WAIST_FORE + 1e-6)), rail(z1)
    return rail(mid), rail(mid)


def skin(m, side, inside=False):
    """One side of the hull. Outside, every strake laps over the one below it."""
    r = np.random.default_rng(11 + side + 7 * inside)
    flip = side < 0
    if inside: flip = not flip
    for j in range(len(LEVELS) - 1):
        y0, y1 = LEVELS[j], LEVELS[j + 1]
        if inside and y1 <= 0.0: continue
        zs = stations((y0 + y1) / 2)
        joints = r.uniform(-7, -4.5) + np.cumsum(r.uniform(2.2, 3.6, 8))
        shades = [m.jitter('#8a6440' if inside else OAK, 0.13) for _ in range(10)]

        def paint(_, i):
            z = (zs[i] + zs[i + 1]) / 2
            c = shades[int(np.searchsorted(joints, z))]
            if inside: return (c, 0.0)
            if y1 <= -0.15: return (shade(c, 0.42), 0.0)       # tarred, and under water most of the time
            if y0 < 0.1: return (shade(c, 0.55), 0.0)
            if y0 >= 0.8 and y1 <= 1.21 or 1.5 < y0 < 1.6: return ((0.93, 0.9, 0.85), 1.0)  # the player's colour
            return (shade(c, 0.86), 0.0)
        cells = []  # every piece by itself, as the top of the side goes up and down in steps
        for i in range(len(zs) - 1):
            t0, t1 = top_at(zs[i], zs[i + 1])
            a0, a1 = min(y1, t0), min(y1, t1)
            if inside:
                d = QUARTER if zs[i + 1] <= WAIST_AFT + 1e-6 else FORE if zs[i] >= WAIST_FORE - 1e-6 else 0.0
                b0 = b1 = max(y0, d)
            else: b0 = b1 = y0
            if a0 <= b0 + 1e-4 and a1 <= b1 + 1e-4: cells.append(None); continue
            b0, b1 = min(b0, a0), min(b1, a1)

            def spot(z, y, out):
                h = half(z, y) if z < bow(y) - 1e-4 else 0.0
                h = max(0.0, h + out) if h > 0 else 0.0
                return S(side * h, y, min(z, bow(y)))
            if inside:
                k = -SKIN
                cells.append((spot(zs[i], b0, k), spot(zs[i + 1], b1, k), spot(zs[i + 1], a1, k), spot(zs[i], a0, k)))
            else:
                cells.append((spot(zs[i], b0, LAP), spot(zs[i + 1], b1, LAP), spot(zs[i + 1], a1, 0), spot(zs[i], a0, 0), spot(zs[i], b0, 0), spot(zs[i + 1], b1, 0)))
        bm = bmesh.new()
        lay = bm.loops.layers.uv.new('uv')
        u0, v0 = r.uniform(0, 1, 2)
        kept, tints = {}, []

        def vert(p, tag):
            key = (*[round(c, 4) for c in p], tag)
            if key not in kept: kept[key] = bm.verts.new(p)
            return kept[key]
        for i, c in enumerate(cells):
            if c is None: continue
            faces = [(c[:4], 0)] + ([((c[4], c[5], c[1], c[0]), 1)] if not inside else [])
            for q, lipped in faces:
                vs = [vert(p, lipped) for p in q]
                uvs = [(u0, zs[i]), (u0, zs[i + 1]), (u0 + (y1 - y0), zs[i + 1]), (u0 + (y1 - y0), zs[i])]
                pairs = [(v, w) for n, (v, w) in enumerate(zip(vs, uvs)) if v is not vs[n - 1]]
                if len({id(p[0]) for p in pairs}) < 3: continue
                if flip: pairs.reverse()
                try: f = bm.faces.new([p[0] for p in pairs])
                except ValueError: continue
                for l, (_, w) in zip(f.loops, pairs): l[lay].uv = (w[0], w[1] * 0.5 + v0)
                col, a = paint(j, i)
                tints.append((shade(col, 0.4), a * 0.5) if lipped else (col, a))
        m.add(bm, 'Oak', OAK, None, 40, uv='own', tints=tints, part='Hull')


def along(side, z0, z1, y, out, n=6):
    return [S(side * max(0.0, half(z, y) + out), y, z) for z in np.linspace(z0, z1, n)]


def capping(m, pts, wide, thick, col, a=0.0, part='Hull'):
    """A bent timber lying flat along a line of spots."""
    pts = [Vector(p) for p in pts]
    n = len(pts)
    rows = []
    prof = [(-0.5, -0.5), (0.5, -0.5), (0.5, 0.35), (0.38, 0.5), (-0.38, 0.5), (-0.5, 0.35), (-0.5, -0.5)]
    for u, v in prof:
        row = []
        for i, p in enumerate(pts):
            d = (pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]); d.z = 0; d.normalize()
            s = Vector((d.y, -d.x, 0))
            row.append(p + s * u * wide + Vector((0, 0, v * thick)))
        rows.append(row)
    old = m.tint
    m.sheet(rows, m.jitter(col, 0.06), part=part, alpha=a, smooth=30)
    for i, back in ((0, False), (n - 1, True)):
        q = [rows[j][i] for j in range(6)]
        bm = bmesh.new()
        f = bm.faces.new([bm.verts.new(p) for p in (q if not back else reversed(q))])
        m.add(bm, 'Oak', shade(col, 0.8), None, 20, part=part, alpha=a)
    m.tint = old


def hull(m):
    for side in (-1, 1):
        skin(m, side); skin(m, side, True)
        mid = -SKIN / 2
        # What lies on top of the side: broad rails, and lower ones in the ports.
        spans = [(STERN, WAIST_AFT + 0.02, 1.85), (WAIST_AFT, PORTS[0], 1.2), (PORTS[1], PORTS[2], 1.2), (PORTS[3], WAIST_FORE, 1.2)]
        for z0, z1, y in spans: capping(m, along(side, z0, z1, y, mid + 0.01), 0.24, 0.07, '#b98f5e')
        for g in GUN_Z:
            capping(m, along(side, g - PORT_HALF, g + PORT_HALF, PORT, mid + 0.01, 4), 0.2, 0.05, '#6d4a2c')
            for e in (-1, 1):  # the posts beside each port
                z = g + e * (PORT_HALF + 0.03)
                m.beam(S(side * (half(z, 0.2) - 0.2), 0.0, z), S(side * (half(z, 1.2) - 0.17), 1.17, z), 0.1, 0.12, '#74502f', up=S(1, 0, 0), part='Hull')
                z = g + e * (PORT_HALF + 0.004)  # and a board over the end of the planking
                m.beam(S(side * (half(z, 0.3) + mid), 0.3, z), S(side * (half(z, 1.2) + mid), 1.2, z), SKIN + 0.05, 0.035, '#9a7248', up=S(0, 0, 1), part='Hull')
        zs = [WAIST_FORE + (bow(1.7) - WAIST_FORE) * (1 - (1 - i / 12) ** 1.5) for i in range(12)]
        capping(m, [S(side * max(0.03, half(z, rail(z)) + mid + 0.01), rail(z), z) for z in zs[:-1]] + [S(side * 0.04, rail(bow(1.8)) - 0.02, bow(1.8) - 0.1)], 0.22, 0.07, '#b98f5e')
        # Where the rail steps up, a curved bracket hides the end of the higher planking.
        for z, y0, y1, way in ((WAIST_AFT, 1.2, 1.85, 1), (WAIST_FORE, 1.2, 1.5, -1)):
            x = side * (half(z, 1.4) + mid)
            h, w = y1 - y0, 0.42
            pts = [(0.0, 0.0), (w, 0.0)] + [(w * (1 - t), h * t ** 2.2 + 0.03 * math.sin(t * math.pi)) for t in np.linspace(0.12, 1.0, 9)]
            bm = bmesh.new()
            loops = []
            for off in (-0.075, 0.075): loops.append([bm.verts.new(S(x + off, y0 + v, z + way * u)) for u, v in pts])
            bm.faces.new(loops[0]); bm.faces.new(list(reversed(loops[1])))
            for i in range(len(pts)): bm.faces.new((loops[0][i], loops[1][i], loops[1][(i + 1) % len(pts)], loops[0][(i + 1) % len(pts)]))
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
            m.add(bm, 'Oak', '#b98f5e', None, 30, part='Hull')
        # Heavier strakes that keep the side straight, and ribs inside.
        for y, w, t in ((0.12, 0.11, 0.1), (1.24, 0.09, 0.075)):
            zs = np.concatenate([np.linspace(STERN, WAIST_FORE, 14), [WAIST_FORE + (bow(y) - WAIST_FORE) * (1 - (1 - i / 9) ** 1.6) for i in range(1, 10)]])
            if y > 1: runs = [[z for z in zs if z <= WAIST_AFT] + [WAIST_AFT], [WAIST_FORE] + [z for z in zs if z > WAIST_FORE]]
            else: runs = [list(zs)]
            for run in runs: capping(m, [S(side * (max(0.0, half(z, y)) + 0.03), y, z) for z in run], w, t, '#5d4029')
        for z in (-3.1, -2.45, -1.8, 0.2, 0.62, 1.02, 1.45, 3.3):
            m.beam(S(side * (half(z, 0.1) - SKIN - 0.05), 0.0, z), S(side * (half(z, 1.15) - SKIN - 0.045), 1.16, z), 0.13, 0.1, '#6b4a2d', up=S(1, 0, 0), part='Hull')
        for z in (-6.3, -5.5, -4.6, -3.8):
            m.beam(S(side * (half(z, 1.0) - SKIN - 0.045), 1.0, z), S(side * (half(z, 1.8) - SKIN - 0.045), 1.82, z), 0.12, 0.1, '#6b4a2d', up=S(1, 0, 0), part='Hull')
        for z in (4.2, 5.0, 5.7):
            m.beam(S(side * (half(z, 0.9) - SKIN - 0.045), 0.8, z), S(side * (half(z, 1.5) - SKIN - 0.045), rail(z) - 0.03, z), 0.12, 0.1, '#6b4a2d', up=S(1, 0, 0), part='Hull')
    # The keel and the stem, which both sides end in.
    stem = [S(0, y, bow(y) - 0.03 + (0.16 if y > 1.5 else 0)) for y in np.linspace(-1.3, 2.15, 9)]
    for a, b in zip(stem, stem[1:]): m.beam(a, b, 0.2, 0.26, '#4e3522', up=S(0, 0.5, -1), part='Hull', much=0.02)
    m.beam(S(0, -1.32, STERN + 0.1), S(0, -1.32, bow(-1.3)), 0.2, 0.2, '#3a281a', part='Hull')
    m.ball(S(0, 2.24, bow(2.15) + 0.14), 0.17, 'Oak', '#c7a269', seg=18, part='Hull'); m.ring(S(0, 2.1, bow(2.05) + 0.12), 0.13, 0.035, 'Oak', '#c7a269', part='Hull', seg=18)
    # The rudder.
    m.beam(S(0, -1.15, STERN - 0.17), S(0, 0.75, STERN - 0.17), 0.1, 0.34, '#4e3522', up=S(0, 0, 1), part='Hull')
    for y in (-0.7, 0.0, 0.5): m.box(S(0, y, STERN - 0.12), (0.16, 0.42, 0.06), 'Iron', IRON, 0.01, part='Hull')


def stern(m):
    """The flat end: planked across, with the lit windows of a cabin nobody has time to sit in."""
    r = np.random.default_rng(5)
    ys = LEVELS[:-1]
    for j in range(len(ys) - 1):
        y0, y1 = ys[j], ys[j + 1]
        h0, h1 = half(STERN, y0), half(STERN, y1)
        xs0, xs1 = np.linspace(-h0, h0, 7), np.linspace(-h1, h1, 7)
        c = m.jitter(OAK, 0.13)
        c, a = (shade(c, 0.42), 0) if y1 <= -0.15 else (shade(c, 0.55), 0) if y0 < 0.1 else ((0.93, 0.9, 0.85), 1.0) if y0 >= 0.8 and y1 <= 1.21 else (shade(c, 0.86), 0)
        m.sheet([[S(x, y0, STERN - LAP) for x in xs0], [S(x, y1, STERN) for x in xs1]], c, part='Hull', alpha=a)
    for side in (-1, 1):
        ps = [S(side * (half(STERN, y) + 0.008), y, STERN - 0.005) for y in np.linspace(-1.1, 1.84, 8)]
        for a, b in zip(ps, ps[1:]): m.beam(a, b, 0.09, 0.09, '#4e3522', up=S(0, 0, 1), part='Hull', much=0.02, bevel=0.015)
    # Inside, above the deck.
    for y0, y1 in ((1.0, 1.28), (1.28, 1.56), (1.56, 1.85)):
        z = STERN + SKIN
        m.sheet([[S(x, y0, z) for x in np.linspace(-half(z, y0) + 0.1, half(z, y0) - 0.1, 5)], [S(x, y1, z) for x in np.linspace(-half(z, y1) + 0.1, half(z, y1) - 0.1, 5)]], m.jitter('#8a6440'), part='Hull', flip=True)
    h = half(STERN, 1.85)
    arch = lambda x: 1.86 + 0.36 * (1 - (x / h) ** 2)
    xs = np.linspace(-h, h, 11)
    for z, f in ((STERN - 0.01, False), (STERN + SKIN, True)):
        m.sheet([[S(x, 1.85, z) for x in xs], [S(x, arch(x), z) for x in xs]], '#c9b9a0', part='Hull', alpha=1.0, flip=f)
    capping(m, [S(x, arch(x) + 0.02, STERN + SKIN / 2) for x in xs], 0.24, 0.08, '#b98f5e')
    for x in np.linspace(-h + 0.12, h - 0.12, 7)[1:-1]: m.ball(S(x, (1.85 + arch(x)) / 2, STERN - 0.02), (0.07, 0.03, 0.07), 'Brass', BRASS, seg=12, part='Hull')
    for x in (-1.05, -0.35, 0.35, 1.05):
        z = STERN - 0.03
        m.box(S(x, 0.52, z - 0.005), (0.44, 0.02, 0.36), 'Lamp', '#ffb45c', part='Hull')
        for dx in (-0.25, 0.25): m.box(S(x + dx, 0.52, z - 0.02), (0.07, 0.07, 0.5), 'Oak', '#c3a06d', 0.01, part='Hull')
        for y in (0.3, 0.75): m.box(S(x, y, z - 0.02), (0.57, 0.08, 0.07), 'Oak', '#c3a06d', 0.01, part='Hull')
        for dx in (-0.075, 0.075): m.box(S(x + dx, 0.52, z - 0.02), (0.02, 0.03, 0.36), 'Oak', '#c3a06d', part='Hull')
        m.box(S(x, 0.52, z - 0.02), (0.44, 0.03, 0.02), 'Oak', '#c3a06d', part='Hull')


def floor(m, z0, z1, y, wide, col, inner):
    """A deck of planks running ahead, cut to the shape of the ship. The plank in the middle lies on the middle line."""
    n = int(2.6 / wide) + 1
    for i in range(-n, n + 1):
        a, b = (i - 0.5) * wide + 0.004, (i + 0.5) * wide - 0.004
        r = m.dice
        cutsat = [z0]
        while cutsat[-1] < z1 - 0.01: cutsat.append(min(z1, cutsat[-1] + r.uniform(1.4, 2.8)))
        for za, zb in zip(cutsat, cutsat[1:]):
            zs = np.linspace(za + 0.003, zb - 0.003, max(2, int((zb - za) / 0.35) + 1))
            lo, hi = [], []
            for z in zs:
                h = max(0.0, inner(z))
                lo.append(max(-h, min(h, a))); hi.append(max(-h, min(h, b)))
            if max(q - p for p, q in zip(lo, hi)) < 0.01: continue
            lift = r.uniform(-0.003, 0.003)
            m.sheet([[S(p, y + lift, z) for p, z in zip(lo, zs)], [S(p, y + lift, z) for p, z in zip(hi, zs)]], m.jitter(col, 0.12), part='Deck', flip=True)
    # What shows between them.
    zs = np.linspace(z0, z1, 24)
    m.sheet([[S(-max(0, inner(z)), y - 0.012, z) for z in zs], [S(max(0, inner(z)), y - 0.012, z) for z in zs]], '#1c130c', part='Deck', flip=True)


def decks(m):
    under = lambda y: lambda z: half(z, y) - 0.05
    floor(m, WAIST_AFT, WAIST_FORE, 0.0, 0.19, '#b08a60', under(0.02))
    floor(m, STERN + 0.05, WAIST_AFT + 0.06, QUARTER, 0.17, '#b8946a', under(QUARTER))
    floor(m, WAIST_FORE - 0.06, bow(FORE) - 0.12, FORE, 0.17, '#b8946a', under(FORE))
    for z, y, face in ((WAIST_AFT, QUARTER, 1), (WAIST_FORE, FORE, -1)):
        # The walls the raised decks end in.
        h = half(z, 0.5) - 0.06
        n = 22
        for i in range(n):
            x0, x1 = -h + 2 * h * i / n, -h + 2 * h * (i + 1) / n
            if face > 0 and abs((x0 + x1) / 2) < STAIR_HALF - 0.1: continue
            m.beam(S((x0 + x1) / 2, 0, z + face * 0.01), S((x0 + x1) / 2, y - 0.02, z + face * 0.01), (x1 - x0) - 0.012, 0.05, '#7c5734', up=S(0, 0, 1), part='Deck', much=0.12)
        m.beam(S(-h - 0.03, y + 0.005, z + face * 0.02), S(h + 0.03, y + 0.005, z + face * 0.02), 0.09, 0.12, '#8a6440', up=S(0, 0, 1), part='Deck')
        m.beam(S(-h, 0.05, z + face * 0.05), S(h, 0.05, z + face * 0.05), 0.08, 0.1, '#5d4029', up=S(0, 0, 1), part='Deck')
    # A low door under the foredeck, shut for good.
    z = WAIST_FORE - 0.045
    for x in (-0.24, 0.0, 0.24): m.beam(S(x, 0.03, z), S(x, 0.7, z), 0.225, 0.04, '#5b3c22', up=S(0, 0, 1), part='Deck')
    for y in (0.17, 0.56): m.box(S(-0.03, y, z - 0.03), (0.6, 0.015, 0.05), 'Iron', IRON, 0.004, part='Deck')
    m.ring(S(0.26, 0.37, z - 0.04), 0.045, 0.01, 'Iron', IRON, rot=(90, 0, 0), part='Deck', seg=16)
    # The stairs, between two rails.
    steps = 5
    for i in range(steps):
        y = QUARTER * (steps - i - 0.02) / steps
        z = STAIR_TOP + (STAIR_FOOT - STAIR_TOP) * (i + 0.5) / steps + 0.02
        m.beam(S(-STAIR_HALF + 0.03, y - 0.13, z), S(STAIR_HALF - 0.03, y - 0.13, z), 0.27, 0.05, '#a47c52', up=(0, 0, 1), part='Deck')
        m.beam(S(-STAIR_HALF + 0.04, y - 0.23, z - 0.1), S(STAIR_HALF - 0.04, y - 0.23, z - 0.1), 0.03, 0.17, '#5a3f27', up=(0, 0, 1), part='Deck')
    for side in (-1, 1):
        x = side * STAIR_HALF
        m.beam(S(x, QUARTER + 0.0, STAIR_TOP - 0.02), S(x, 0.03, STAIR_FOOT + 0.05), 0.06, 0.26, '#8a6440', up=S(0, 1, 1), part='Deck')
        # Rail and posts round the opening.
        h = half(WAIST_AFT, 1.5) - SKIN
        for px in np.linspace(STAIR_HALF, h - 0.12, 6):
            top = 0.74
            m.lathe([(0.032, 0), (0.032, 0.09), (0.018, 0.12), (0.036, 0.26), (0.02, 0.44), (0.03, 0.5), (0.03, top - 0.06)], 'Oak', m.jitter('#b98f5e'), S(side * px, QUARTER, WAIST_AFT - 0.04), seg=10, part='Deck')
        m.beam(S(side * (STAIR_HALF - 0.03), QUARTER + 0.72, WAIST_AFT - 0.04), S(side * h, QUARTER + 0.72, WAIST_AFT - 0.04), 0.12, 0.06, '#b98f5e', part='Deck')
        m.beam(S(x, 0, STAIR_FOOT + 0.1), S(x, 0.86, STAIR_FOOT + 0.1), 0.09, 0.09, '#8a6440', part='Deck'); m.ball(S(x, 0.9, STAIR_FOOT + 0.1), 0.062, 'Brass', BRASS, seg=14, part='Deck')
        m.rope([S(x, 0.82, STAIR_FOOT + 0.1), S(x, 1.02, STAIR_FOOT - 0.35), S(x, QUARTER + 0.62, WAIST_AFT - 0.02)], 0.02, part='Deck', smooth_path=5)
    # A grating amidships: this is where the water from below decks wells up.
    z, w = -1.62, 0.44
    for s in (-1, 1):
        m.beam(S(-w, 0.02, z + s * w), S(w, 0.02, z + s * w), 0.07, 0.07, '#6b4a2d', part='Deck'); m.beam(S(s * w, 0.02, z - w), S(s * w, 0.02, z + w), 0.07, 0.07, '#6b4a2d', part='Deck')
    m.box(S(0, 0.004, z), (2 * w, 2 * w, 0.004), 'Oak', '#0c0906', part='Deck')
    for t in np.linspace(-w + 0.1, w - 0.1, 7):
        m.beam(S(-w, 0.02, z + t), S(w, 0.02, z + t), 0.045, 0.03, '#94704a', bevel=0, part='Deck'); m.beam(S(t, 0.024, z - w), S(t, 0.024, z + w), 0.045, 0.03, '#94704a', bevel=0, part='Deck')


def mast(m):
    z = MAST_Z
    m.lathe([(MAST_R + 0.05, 0.0), (MAST_R + 0.05, 0.12), (MAST_R, 0.16), (MAST_R, 1.0), (MAST_R - 0.02, 4.0), (0.14, 9.0), (0.12, 9.3)], 'Oak', '#a47a4c', S(0, 0, z), seg=20, part='Rig')
    for y in (0.5, 1.15, 2.2, 3.4, 5.0, 6.6): m.lathe([(MAST_R + 0.012, 0), (MAST_R + 0.012, 0.07)], 'Iron', IRON, S(0, y, z), seg=20, part='Rig', size=(1 - y * 0.02, 1 - y * 0.02, 1))
    m.lathe([(0.085, 0), (0.05, 2.9), (0.0, 2.96)], 'Oak', '#a47a4c', S(0, 8.75, z + 0.18), seg=12, part='Rig')
    m.ball(S(0, 11.72, z + 0.18), 0.09, 'Brass', BRASS, seg=14, part='Rig')
    # The lookout nobody is left to stand in.
    m.lathe([(0.62, 0.0), (0.66, 0.04), (0.66, 0.08), (0.2, 0.08)], 'Oak', '#7c5734', S(0, 9.05, z), seg=20, part='Rig', caps=False)
    for a in range(10): m.beam(S(0.62 * math.sin(a * 0.6283), 9.1, z + 0.62 * math.cos(a * 0.6283)), S(0.68 * math.sin(a * 0.6283), 9.55, z + 0.68 * math.cos(a * 0.6283)), 0.05, 0.03, '#8a6440', part='Rig', bevel=0)
    m.ring(S(0, 9.57, z), 0.69, 0.03, 'Oak', '#8a6440', seg=24, sides=6, part='Rig')
    # The yard, and the ropes that carry it.
    y, zf = SAIL_HEAD + 0.05, z + 0.3
    m.tube([S(-SAIL_HALF - 0.45, y, zf), S(-1.6, y, zf), S(0, y, zf), S(1.6, y, zf), S(SAIL_HALF + 0.45, y, zf)], [0.055, 0.09, 0.115, 0.09, 0.055], 'Oak', '#94693e', seg=12, part='Rig')
    for x in np.linspace(-SAIL_HALF + 0.15, SAIL_HALF - 0.15, 11): m.ring(S(x, y - 0.02, zf), 0.1 - 0.01 * abs(x), 0.012, 'Rope', ROPE, rot=(0, 90, 0), seg=12, sides=5, part='Rig')
    for s in (-1, 1):
        m.rope([S(s * (SAIL_HALF + 0.3), y, zf), S(0, 10.3, z + 0.12)], 0.014, part='Rig')
        m.rope([S(s * (SAIL_HALF + 0.35), y - 0.03, zf), S(s * 2.25, 4.8, -3.0), S(s * 2.0, 1.95, -5.6)], 0.013, part='Rig', smooth_path=4)  # the brace, back to the quarterdeck
        # Shrouds with their rungs.
        tops, feet = [], []
        for k, sz in enumerate((0.1, 0.72, 1.34)):
            foot, top = S(s * (half(sz, 1.2) + 0.1), 1.0, sz), S(s * 0.14, 8.5 - 0.06 * k, z - 0.12 + 0.12 * k)
            tops.append(top); feet.append(foot)
            m.rope([foot, top], 0.021, '#4a3a28', part='Rig')
            for d in (0.02, 0.062): m.ball(foot + (top - foot) * d, (0.05, 0.03, 0.05), 'Oak', '#3a281a', seg=10, part='Rig')
            m.beam(foot + Vector((0, 0, -0.5)) - S(s * 0.07, 0, 0), foot, 0.035, 0.015, IRON, mat='Iron', bevel=0, part='Rig', up=S(1, 0, 0))
        m.beam(S(s * (half(0.7, 1.0) + 0.07), 0.97, -0.05), S(s * (half(0.7, 1.0) + 0.07), 0.97, 1.5), 0.2, 0.06, '#5d4029', part='Rig')
        for i in range(1, 18):
            t = 0.055 + i * 0.047
            p = [f.lerp(q, t) for f, q in zip(feet, tops)]
            m.rope([p[0], p[1], p[2]], 0.009, '#5b4a34', seg=4, part='Rig')
        for bz in (-6.75, -6.2): m.rope([S(s * half(bz, 1.8), 1.7, bz), S(s * 0.1, 8.9, z - 0.1)], 0.016, '#4a3a28', part='Rig')
    # The bowsprit and the stay that carries the small sail.
    m.tube([S(0, 1.55, 5.2), S(0, 2.2, 7.1), S(0, 2.95, 9.3)], [0.13, 0.11, 0.055], 'Oak', '#94693e', seg=12, part='Rig')
    m.ring(S(0, 2.02, 6.6), 0.14, 0.025, 'Rope', ROPE, rot=(72, 0, 0), part='Rig', seg=16)
    m.rope([S(0, 2.9, 9.15), S(0, 8.75, z + 0.12)], 0.02, '#4a3a28', part='Rig')
    m.rope([S(0, 2.85, 9.1), S(0, 0.1, bow(0.1) + 0.05)], 0.018, '#4a3a28', part='Rig')
    for s in (-1, 1): m.rope([S(0, 2.7, 8.7), S(s * half(5.4, 1.4), 1.35, 5.4)], 0.013, '#4a3a28', part='Rig')
    # Belaying pins under the shrouds, with what hangs on them.
    for s in (-1, 1):
        x = s * (half(0.8, 0.9) - SKIN - 0.12)
        m.beam(S(x, 0.86, 0.05), S(x, 0.86, 1.55), 0.1, 0.05, '#8a6440', part='Deck')
        for i, pz in enumerate((0.2, 0.5, 0.8, 1.1, 1.4)):
            m.lathe([(0.014, 0), (0.014, 0.16), (0.024, 0.2), (0.022, 0.3), (0, 0.32)], 'Oak', '#c69a63', S(x, 0.72, pz), seg=8, part='Deck')
            for k in range(2): m.ring(S(x - s * 0.04, 0.62 - 0.03 * k, pz), 0.1 + 0.02 * k, 0.014, 'Rope', m.jitter(ROPE), rot=(0, 90, 0), seg=16, sides=5, part='Deck')
    # The flagstaff.
    m.tube([S(0, 1.7, STERN + 0.05), S(0, 4.9, STERN - 0.55)], [0.05, 0.028], 'Oak', '#a47a4c', seg=10, part='Rig'); m.ball(S(0, 4.95, STERN - 0.56), 0.05, 'Brass', BRASS, seg=12, part='Rig')


def fittings(m):
    for s in (-1, 1):
        # Lanterns at the stern.
        x, z = s * 1.3, STERN + 0.02
        m.tube([S(x, 1.95, z), S(x, 2.35, z - 0.1), S(x, 2.5, z - 0.16)], 0.022, 'Iron', IRON, seg=8, part='Deck')
        c = S(x, 2.5, z - 0.16)
        m.lathe([(0.02, 0), (0.1, 0.03), (0.11, 0.05)], 'Iron', IRON, c, seg=8, part='Deck'); m.lathe([(0.082, 0.05), (0.1, 0.17), (0.082, 0.29)], 'Lamp', '#ffb45c', c, seg=8, part='Deck')
        m.lathe([(0.12, 0.29), (0.1, 0.33), (0.03, 0.42), (0.03, 0.46), (0, 0.47)], 'Iron', IRON, c, seg=8, part='Deck')
        for a in range(4): m.beam(c + Vector((0.1 * math.cos(a * math.pi / 2 + 0.4), 0.1 * math.sin(a * math.pi / 2 + 0.4), 0.04)), c + Vector((0.1 * math.cos(a * math.pi / 2 + 0.4), 0.1 * math.sin(a * math.pi / 2 + 0.4), 0.3)), 0.016, 0.016, IRON, mat='Iron', bevel=0, part='Deck')
        # Shot in racks along the side, where nobody trips over it.
        for z0, n in ((-2.75, 6), (-1.98, 3), (1.02, 3)):
            x = s * (half(z0, 0.2) - SKIN - 0.13)
            m.beam(S(x, 0.12, z0 - 0.06), S(x, 0.12, z0 + 0.165 * n - 0.08), 0.2, 0.05, '#6b4a2d', part='Deck')
            for i in range(n): m.ball_of_iron(S(x, 0.2, z0 + 0.03 + i * 0.165))
        # An anchor hung from its timber at the bow.
        m.beam(S(s * 0.9, 1.55, 5.1), S(s * 1.85, 1.75, 5.35), 0.14, 0.14, '#5d4029', part='Deck')
        a = S(s * 1.82, 1.0, 5.33)
        m.beam(a + Vector((0, 0, 0.6)), a + Vector((0, 0, -0.55)), 0.06, 0.06, IRON, mat='Iron', part='Deck'); m.ring(a + Vector((0, 0, 0.68)), 0.09, 0.016, 'Iron', IRON, rot=(90, 0, 0), part='Deck', seg=16)
        m.tube([a + Vector((0, d * 0.38, -0.25 - 0.32 * (1 - d * d))) for d in np.linspace(-1, 1, 9)], [0.02] + [0.04] * 7 + [0.02], 'Iron', IRON, seg=8, part='Deck'); m.beam(a + Vector((-0.4, 0, 0.45)), a + Vector((0.4, 0, 0.45)), 0.09, 0.09, '#5d4029', part='Deck')
        m.coil(S(s * 0.75, FORE, 4.15), 0.24, 4, 0.026); m.coil(S(s * 1.2, QUARTER, -6.2), 0.2, 3, 0.022)
    # Foredeck: a capstan and the ship's bell.
    m.lathe([(0.3, 0), (0.3, 0.06), (0.17, 0.12), (0.14, 0.4), (0.2, 0.52), (0.26, 0.55), (0.26, 0.68), (0.2, 0.72), (0, 0.73)], 'Oak', '#7c5734', S(0, FORE, 4.75), seg=16, part='Deck')
    for a in range(6): m.box(S(0.262 * math.sin(a * 1.047), FORE + 0.615, 4.75 + 0.262 * math.cos(a * 1.047)), (0.07, 0.07, 0.07), 'Oak', '#1c130c', rot=(0, 0, -a * 60), part='Deck')
    for x in (-0.3, 0.3): m.beam(S(x, FORE, 3.72), S(x, FORE + 0.95, 3.72), 0.08, 0.08, '#8a6440', part='Deck')
    m.beam(S(-0.38, FORE + 0.98, 3.72), S(0.38, FORE + 0.98, 3.72), 0.14, 0.07, '#8a6440', part='Deck')
    m.lathe([(0.14, 0), (0.135, 0.02), (0.1, 0.09), (0.085, 0.18), (0.05, 0.22), (0.0, 0.235)], 'Brass', BRASS, S(0, FORE + 0.68, 3.72), seg=20, part='Deck')
    # Barrels lashed to the foredeck wall and the stern.
    for x, y, z in ((-1.42, 0.0, 3.28), (1.45, 0.0, 3.28), (-1.62, QUARTER, -6.45), (1.62, QUARTER, -6.45)): barrel(m, S(x, y, z), 0.9)
    # The compass in its box, ahead of the wheel.
    m.box(S(0, QUARTER + 0.3, -3.86), (0.42, 0.24, 0.6), 'Oak', '#7c5734', 0.015, part='Deck'); m.box(S(0, QUARTER + 0.62, -3.86), (0.48, 0.3, 0.05), 'Oak', '#b98f5e', 0.012, part='Deck')
    m.lathe([(0.1, 0), (0.1, 0.03), (0.085, 0.035)], 'Brass', BRASS, S(0, QUARTER + 0.64, -3.86), seg=20, part='Deck'); m.lathe([(0.08, 0), (0.0, 0.002)], 'Paint', '#efe6cf', S(0, QUARTER + 0.675, -3.86), seg=20, part='Deck')
    # What the wheel turns in.
    for dz in (-0.16, 0.16): m.beam(S(0, QUARTER, WHEEL_Z + dz + 0.02), S(0, QUARTER + WHEEL_UP + 0.05, WHEEL_Z + dz + 0.02), 0.17, 0.08, '#7c5734', up=S(0, 0, 1), part='Deck', taper=0.75)
    m.cyl(S(0, QUARTER + WHEEL_UP, WHEEL_Z + 0.02), 0.09, 0.3, 'Oak', '#6b4a2d', seg=14, rot=(90, 0, 0), part='Deck')


def barrel(m, c, size=1.0, part='Deck'):
    prof = [(0.21, 0), (0.25, 0.12), (0.272, 0.28), (0.275, 0.35), (0.272, 0.42), (0.25, 0.58), (0.21, 0.7)]
    m.lathe([(r * size, z * size) for r, z in prof] + [(0.19 * size, 0.7 * size), (0.19 * size, 0.67 * size)], 'Oak', m.jitter('#94693e'), c, seg=18, part=part)
    for z, r in ((0.1, 0.249), (0.22, 0.268), (0.48, 0.268), (0.6, 0.249)): m.lathe([(r * size + 0.002, -0.018), (r * size + 0.004, 0.018)], 'Iron', IRON, Vector(c) + Vector((0, 0, z * size)), seg=18, part=part, caps=False)


def wheel(m):
    """Turns round its own middle: that's the origin."""
    r = 0.44
    m.ring((0, 0, 0), r, 0.036, 'Oak', '#a06a38', rot=(90, 0, 0), seg=40, sides=8, part='Wheel')
    for s in (-1, 1): m.ring((0, s * 0.032, 0), r, 0.012, 'Brass', BRASS, rot=(90, 0, 0), seg=40, sides=6, part='Wheel')
    m.lathe([(0.0, -0.075), (0.075, -0.07), (0.1, -0.03), (0.1, 0.03), (0.075, 0.07), (0.0, 0.075)], 'Oak', '#7c4f2a', rot=(90, 0, 0), seg=20, part='Wheel')
    m.lathe([(0.0, 0.085), (0.05, 0.08), (0.055, 0.06)], 'Brass', BRASS, rot=(90, 0, 0), seg=20, part='Wheel'); m.lathe([(0.0, 0.085), (0.05, 0.08), (0.055, 0.06)], 'Brass', BRASS, rot=(-90, 0, 0), seg=20, part='Wheel')
    for i in range(8):
        a = i * 45
        prof = [(0.02, 0.08), (0.028, 0.14), (0.016, 0.18), (0.027, 0.27), (0.018, 0.38), (0.022, r - 0.03), (0.022, r + 0.03), (0.015, r + 0.05), (0.024, r + 0.11), (0.024, r + 0.17), (0.014, r + 0.2), (0, r + 0.205)]
        m.lathe(prof, 'Oak', '#b07a44' if i else '#e8dcc0', rot=(0, a, 0), seg=10, part='Wheel')  # the pale one is up when the rudder is straight


def tackle(m):
    """What the guns' ropes run through: a block on an eye in the post at each side of a port. ShipBody.Sheave has the same spots."""
    for side in (-1, 1):
        for g in GUN_Z:
            for e in (-1, 1):
                z = g + e * 0.65
                y = -S(-side * 0.8, -0.35, -e * 0.18).normalized()
                x = y.cross(Vector((0, 0, 1))).normalized()
                m.place = Matrix((x, y, x.cross(y))).transposed().to_4x4()
                m.place.translation = S(side * (half(z, 0.9) - 0.27), 0.86, z)
                # From here the eye is the origin, and the block hangs ahead (-y).
                m.cyl((0, 0.012, 0), 0.045, 0.02, 'Iron', IRON, rot=(90, 0, 0), seg=10); m.ring((0, -0.03, 0), 0.03, 0.009, 'Iron', IRON, rot=(0, 90, 0), seg=12, sides=4)
                m.ring((0, -0.075, 0), 0.022, 0.008, 'Iron', IRON, seg=12, sides=4)
                for s in (-1, 1): m.lathe([(0.0, -0.012), (0.052, -0.012), (0.056, -0.004), (0.056, 0.006), (0.046, 0.013), (0.0, 0.014)], 'Oak', '#94693e', (s * 0.02, -0.155, 0), rot=(0, 90 * s, 0), size=(0.95, 1.35, 1), seg=14)
                m.cyl((0, -0.155, 0), 0.036, 0.03, 'Oak', '#4a3323', rot=(0, 90, 0), seg=12); m.cyl((0, -0.155, 0), 0.012, 0.075, 'Iron', IRON, rot=(0, 90, 0), seg=10)
                m.tube([(0, -0.155 - 0.078 * math.cos(a), 0.058 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 15)], 0.009, 'Rope', ROPE, seg=5)
    m.place = Matrix.Identity(4)


def Ship():
    m = Model('Ship', 4)
    m.part = 'Deck'
    hull(m); stern(m); decks(m); mast(m); fittings(m); tackle(m)
    return m


def Wheel():
    m = Model('Wheel', 6)
    wheel(m)
    return m


def Cannon():
    """Looks along -y. The origin is where the barrel hangs in its carriage; the carriage stands GUN_Y lower."""
    m = Model('Cannon', 8)
    h = -GUN_Y
    m.part = 'Barrel'
    prof = [(0, -0.6), (0.035, -0.59), (0.05, -0.56), (0.042, -0.525), (0.03, -0.5), (0.1, -0.47), (0.145, -0.44), (0.155, -0.4), (0.15, -0.37), (0.138, -0.35), (0.132, -0.12), (0.142, -0.11), (0.142, -0.07), (0.128, -0.05), (0.118, 0.22), (0.126, 0.24), (0.126, 0.27), (0.112, 0.3), (0.094, 0.78), (0.103, 0.8), (0.1, 0.83), (0.113, 0.9), (0.115, 0.94), (0.1, 0.955), (0.062, 0.955), (0.058, 0.93), (0.055, 0.6), (0, 0.6)]
    m.lathe(prof, 'Iron', '#34363b', rot=(90, 0, 0), seg=28)
    m.cyl((0, 0, 0), 0.05, 0.42, 'Iron', '#34363b', rot=(0, 90, 0), seg=16)
    m.lathe([(0.013, 0), (0.013, 0.02), (0.008, 0.022), (0.0, 0.01)], 'Iron', '#17181b', (0, 0.36, 0.142), seg=10); m.box((0, -0.88, 0.118), (0.02, 0.03, 0.03), 'Brass', BRASS, 0.004)
    m.box((0, 0.4, 0.158), (0.05, 0.05, 0.02), 'Brass', BRASS, 0.004)
    m.part = 'Carriage'
    for s in (-1, 1):
        side = [(-0.44, h + 0.1), (0.6, h + 0.1), (0.6, h + 0.3), (0.46, h + 0.32), (0.44, h + 0.44), (0.28, h + 0.46), (0.26, h + 0.6), (0.1, h + 0.62), (0.08, h + 0.72), (-0.24, h + 0.72), (-0.42, h + 0.5)]
        bm = bmesh.new()
        f = bm.faces.new([bm.verts.new((0, y, z)) for y, z in side])
        up = bmesh.ops.extrude_face_region(bm, geom=[f]); bmesh.ops.translate(bm, vec=(0.075, 0, 0), verts=[v for v in up['geom'] if isinstance(v, bmesh.types.BMVert)])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bmesh.ops.bevel(bm, geom=bm.edges[:], offset=0.007, segments=1, affect='EDGES')
        m.add(bm, 'Oak', '#7a4a28', at((s * 0.2 - 0.0375, 0, 0)), 20)
        m.box((s * 0.2, -0.0, 0.055), (0.09, 0.15, 0.02), 'Iron', IRON, 0.004); m.ring((s * 0.25, 0.3, h + 0.27), 0.035, 0.009, 'Iron', IRON, rot=(0, 90, 0), seg=14, sides=6)
        for y, r in ((-0.3, 0.13), (0.42, 0.12)):
            m.cyl((s * 0.31, y, h + r), r, 0.085, 'Oak', m.jitter('#6b4a2d'), rot=(0, 90, 0), seg=20, bevel=0.01); m.cyl((s * 0.36, y, h + r), 0.03, 0.04, 'Iron', IRON, rot=(0, 90, 0), seg=10)
    for y, r in ((-0.3, 0.13), (0.42, 0.12)): m.beam((-0.33, y, h + r), (0.33, y, h + r), 0.1, 0.1, '#5d4029')
    m.beam((-0.18, -0.36, h + 0.36), (0.18, -0.36, h + 0.36), 0.08, 0.3, '#6b4a2d'); m.beam((0, 0.5, h + 0.33), (0, 0.18, h + 0.42), 0.2, 0.06, '#8a6440')
    m.box((0, 0.36, h + 0.5), (0.13, 0.2, 0.09), 'Oak', '#a47c52', 0.01, rot=(10, 0, 0))
    return m


def Line():
    """One metre of rope, laid from three strands, straight ahead (-y) from the origin. The game stretches it to where it has to go."""
    m = Model('Line', 10)
    m.part = 'Line'
    for k in range(3):
        a = np.linspace(0, 2 * math.pi * 8, 41) + k * 2 * math.pi / 3
        m.tube([(0.0068 * math.cos(q), -i / 40, 0.0068 * math.sin(q)) for i, q in enumerate(a)], 0.0078, 'Rope', m.jitter(ROPE, 0.06), seg=5)
    return m


def Sail():
    """Flat grids: Ships.cginc works out where they hang. uv: how far across (0 to 1) and down; red says which piece (see there)."""
    m = Model('Sail')

    def grid(across, down, kind, fn):
        bm = bmesh.new()
        lay = bm.loops.layers.uv.new('uv')
        vs = [[bm.verts.new(fn(i / across, j / down)) for i in range(across + 1)] for j in range(down + 1)]
        for j in range(down):
            for i in range(across):
                f = bm.faces.new((vs[j][i], vs[j + 1][i], vs[j + 1][i + 1], vs[j][i + 1]))
                for l, (a, b) in zip(f.loops, ((i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j))): l[lay].uv = (a / across, 1 - b / down)
        m.add(bm, 'Canvas', (kind, 1, 1), None, 80, uv='own', part='Sail')
    grid(28, 24, 0.0, lambda u, v: S((u * 2 - 1) * SAIL_HALF, SAIL_HEAD + (SAIL_FOOT - SAIL_HEAD) * v, MAST_Z + 0.42))
    grid(10, 18, 0.25, lambda u, v: S(0.1, 8.0 - 5.0 * v, 1.6 + 7 * v * (1 - u)))
    for s in (0.5, 0.75): grid(3, 12, s, lambda u, v: S((1 if s > 0.6 else -1) * 3 + u * 0.02, 3.9 - 2.7 * v, 1.2 - 3 * v))
    return m


def Flag():
    """The same way: the shader makes it fly. Alpha takes the player's colour."""
    m = Model('Flag')
    n, k = 26, 16
    bm = bmesh.new()
    lay = bm.loops.layers.uv.new('uv')
    vs = [[bm.verts.new(S(0, -j / k * 1.15, -i / n * 1.9)) for i in range(n + 1)] for j in range(k + 1)]
    tints = []
    for j in range(k):
        for i in range(n):
            f = bm.faces.new((vs[j][i], vs[j + 1][i], vs[j + 1][i + 1], vs[j][i + 1]))
            for l, (a, b) in zip(f.loops, ((i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j))): l[lay].uv = (a / n, 1 - b / k)
            x, y = (i + 0.5) / n, (j + 0.5) / k
            cross = abs(x - 0.36) < 0.07 or abs(y - 0.5) < 0.1
            tints.append(((0.95, 0.93, 0.88), 0.0) if cross else ((0.96, 0.96, 0.96), 1.0))
    m.add(bm, 'Cloth', '#ffffff', None, 80, uv='own', tints=tints, part='Flag')
    return m


MOVING = [Wheel, Cannon, Line, Sail, Flag]
