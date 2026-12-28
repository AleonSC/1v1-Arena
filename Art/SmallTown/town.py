"""The town itself: the split board it stands on, its railway line, the hill and fourteen houses whose roofs come off. All of it is
built from town.json, the plan that the rules go by."""
from bench import *
from mathutils.geometry import delaunay_2d_cdt

CRACK, DEEP = TOWN['crack']
RX, RY, BEND = TOWN['rail']
WALL = TOWN['wall']
rnd = np.random.RandomState(11)


# ---------------------------------------------------------------- flat shapes with holes in them

def inside(p, poly):
    """Whether spots (n x 2) are within a polygon."""
    p, poly = np.asarray(p, float), np.asarray(poly, float)
    a, b = poly, np.roll(poly, -1, axis=0)
    hit = np.zeros(len(p), bool)
    for (x0, y0), (x1, y1) in zip(a, b):
        if y0 != y1:
            hit ^= ((y0 > p[:, 1]) != (y1 > p[:, 1])) & (p[:, 0] < (x1 - x0) * (p[:, 1] - y0) / (y1 - y0) + x0)
    return hit


def cut(outlines, spots=()):
    """Triangles that no edge of any outline runs through, anticlockwise: (corners, triangles, their middles)."""
    co, edges = [], []
    for o in outlines:
        n = len(co)
        co += [Vector((float(x), float(y))) for x, y in o]
        edges += [(n + i, n + (i + 1) % len(o)) for i in range(len(o))]
    co += [Vector((float(x), float(y))) for x, y in spots]
    v, _, f, _, _, _ = delaunay_2d_cdt(co, edges, [], 0, 1e-5, False)
    v = np.array([(q.x, q.y) for q in v]); f = np.array(f)
    a, b, c = v[f[:, 0]], v[f[:, 1]], v[f[:, 2]]
    area = (b[:, 0] - a[:, 0]) * (c[:, 1] - a[:, 1]) - (c[:, 0] - a[:, 0]) * (b[:, 1] - a[:, 1])
    f[area < 0] = f[area < 0][:, ::-1]
    f = f[np.abs(area) > 1e-6]
    return v, f, v[f].mean(axis=1)


def rect(x0, y0, x1, y1):
    return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]


def arch(mid, half, high, n=8):
    """A way through a wall: straight sides, round at the top."""
    r = min(half, high)
    return [(mid - half, 0.0), (mid + half, 0.0)] + [(mid + math.cos(a) * half, high - r + math.sin(a) * r) for a in (math.pi * i / n for i in range(n + 1))]


# ---------------------------------------------------------------- the board

def along(line, step=0.42):
    p = [Vector(q) for q in line]
    out = []
    for a, b in zip(p, p[1:]):
        n = max(1, round((b - a).length / step))
        out += [a.lerp(b, i / n) for i in range(n)]
    return out + [p[-1]]


def crack_outline(line, which):
    """Jagged on both sides, and pointed at the ends."""
    p = along(line)
    n = len(p)
    left, right = [], []
    for i, q in enumerate(p):
        d = (p[min(n - 1, i + 2)] - p[max(0, i - 2)]).normalized()
        side = Vector((-d.y, d.x))
        w = CRACK * min(1.0, 0.45 + min(i, n - 1 - i) * 0.3)
        jag = lambda s: (0.9 + 0.42 * chance(which, i, s)) * (1.08 if i % 2 else 0.94)
        if 0 < i < n - 1:
            left.append(q + side * w * jag(1)); right.append(q - side * w * jag(2))
    d0, d1 = (p[0] - p[1]).normalized(), (p[-1] - p[-2]).normalized()
    return [tuple(q) for q in [p[0] + d0 * 0.45] + right + [p[-1] + d1 * 0.45] + left[::-1]]


CRACKS = [crack_outline(l, i) for i, l in enumerate(TOWN['cracks'])]


def to_rail(p):
    q = np.abs(p) - (RX - BEND, RY - BEND)
    return np.hypot(np.maximum(q[:, 0], 0), np.maximum(q[:, 1], 0)) + np.minimum(np.maximum(q[:, 0], q[:, 1]), 0) - BEND


def rail_line(off, bend=14):
    """All the way round, `off` metres outside the middle of the track, anticlockwise."""
    out = []
    for k, (sx, sy) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):
        for i in range(bend + 1):
            a = math.pi / 2 * (k + i / bend)
            out.append((sx * (RX - BEND) + math.cos(a) * (BEND + off), sy * (RY - BEND) + math.sin(a) * (BEND + off)))
    return out


PAVING = {'Road': ('Stone', '#6d6d74', 0.12), 'Walk': ('Stone', '#c4bba6', 0.15), 'Square': ('Brick', '#c08f6c', 0.12), 'Platform': ('Stone', '#a59c93', 0.12), 'Path': ('Stone', '#d3bd8c', 0.05),
          'Grass': ('Ground', '#7fae45', 0.02), 'Ballast': ('Stone', '#8b8178', 0.05)}


def house_at(p, more=0.0):
    out = np.full(len(p), -1)
    for i, h in enumerate(TOWN['houses']):
        (x0, y0), (x1, y1) = h['low'], h['high']
        out[(p[:, 0] > x0 - more) & (p[:, 0] < x1 + more) & (p[:, 1] > y0 - more) & (p[:, 1] < y1 + more)] = i
    return out


def ground():
    p = Piece('Ground')
    p.part = 'Ground'
    E, N = TOWN['east'] - 0.35, TOWN['north'] - 0.35
    outlines = [rect(-E, -N, E, N)] + CRACKS + [rail_line(1.3), rail_line(-1.3)]
    outlines += [rect(*a, *b) for _, a, b in TOWN['paving']] + [rect(*h['low'], *h['high']) for h in TOWN['houses'] if not h['fixed']]
    # Main Street's lines and the crossings are painted on.
    lines = [rect(x, -0.12, x + 1.5, 0.12) for x in np.arange(-28.5, 29, 3.0)]
    for x0 in (-3.7, 13.6):
        lines += [rect(x0, y, x0 + 1.7, y + 0.42) for y in np.arange(-2.7, 2.6, 0.84)]
    spots = [(x + rnd.uniform(-0.3, 0.3), y + rnd.uniform(-0.3, 0.3)) for x in np.arange(-E + 0.6, E, 1.15) for y in np.arange(-N + 0.6, N, 1.15)]
    v, f, mid = cut(outlines + lines, spots)
    n = len(f)
    kind = np.array(['Grass'] * n, dtype=object)
    for name, a, b in TOWN['paving']:
        kind[(mid[:, 0] > a[0]) & (mid[:, 0] < b[0]) & (mid[:, 1] > a[1]) & (mid[:, 1] < b[1])] = name
    kind[np.abs(to_rail(mid)) < 1.3] = 'Ballast'
    white = np.zeros(n, bool)
    for l in lines:
        white |= inside(mid, l)
    kind[white & (kind == 'Road')] = 'Line'
    at_ = house_at(mid)
    for i, h in enumerate(TOWN['houses']):
        if not h['fixed']: kind[at_ == i] = i
    kind[(np.abs(mid[:, 0]) > E) | (np.abs(mid[:, 1]) > N)] = 'Gone'
    for c in CRACKS:
        kind[inside(mid, c)] = 'Gone'
    p.edge = {}
    for k in dict.fromkeys(kind):
        if k == 'Gone': continue
        if k == 'Line': mat, col, shine, spread = 'Stone', '#e9e2cf', 0.15, 0.03
        elif isinstance(k, (int, np.integer)): (mat, col), shine, spread = STYLES[TOWN['houses'][k]['name']]['floor'], 0.4, 0.05
        else: (mat, col, shine), spread = PAVING[k], 0.10 if k != 'Grass' else 0.16
        use = f[kind == k]
        ids, flat = np.unique(use, return_inverse=True)
        base_ = rgb(col)
        def paint(q, base_=base_, spread=spread, k=k):
            a, b = rough(q, 5.0, 3), rough(q, 1.1, 5)
            c = tuple(x * (1 + spread * (0.7 * a + 0.5 * b)) for x in base_)
            return mix(c, '#a7b04c', 0.5 * max(0.0, a + 0.3 * b)) if k == 'Grass' else c
        co = [T(*v[i]) for i in ids]
        uv = [(v[i][0], v[i][1]) for i in ids]
        p.part = TOWN['houses'][k]['name'] + 'Floor' if isinstance(k, (int, np.integer)) else 'Ground'  # floors get the light of their own room
        p.mesh(co, flat.reshape(-1, 3).tolist(), mat, paint, smooth=0, uvs=uv, gloss=shine)
    p.part = 'Ground'
    # Down into the cracks: paint, plaster, then the layers of the board.
    layers = [(0.0, None), (-0.07, None), (-0.071, '#efe6d2'), (-0.34, '#e2d6bd'), (-0.341, '#c89a5e'), (-0.58, '#b98a50'), (-0.581, '#8d6234'), (-0.84, '#845a2f'), (-0.841, '#bb8d53'), (-DEEP, '#93683a')]
    for which, c in enumerate(CRACKS):
        m = len(c)
        tops = np.array(c)
        # One more look outwards decides what the topmost layer is painted like.
        for i in range(m):
            a, b = Vector(c[i]), Vector(c[(i + 1) % m])
            d = (b - a).normalized(); out = Vector((d.y, -d.x))
            s = np.array([tuple((a + b) / 2 + out * 0.15)])
            h = int(house_at(s)[0])
            top = '#7fae45'
            for name, lo, hi in TOWN['paving']:
                if lo[0] < s[0, 0] < hi[0] and lo[1] < s[0, 1] < hi[1]: top = PAVING[name][1]
            if h >= 0: top = STYLES[TOWN['houses'][h]['name']]['floor'][1]
            for (z0, c0), (z1, c1) in zip(layers, layers[1:]):
                if z0 - z1 < 0.01: continue
                col = c1 or top
                j = lambda q, z: q + Vector((chance(which, q.x, q.y, round(z, 2)) - 0.5, chance(which, q.y, q.x, round(z, 2)) - 0.5)) * (0.07 if z < -0.01 else 0)
                p.quad([T(*j(b, z1), z1), T(*j(a, z1), z1), T(*j(a, z0), z0), T(*j(b, z0), z0)], 'Wood' if z1 < -0.4 else 'Plaster' if z1 < -0.1 else 'Stone', col, uv=(0, z1, (b - a).length, z0))
        vb, fb, mb = cut([c], [tuple(q) for q in along(TOWN['cracks'][which], 0.8)])
        fb = fb[inside(mb, c)]
        p.mesh([T(x, y, -DEEP + 0.05 * rough((x, y, 0), 0.7, 8)) for x, y in vb], fb.tolist(), 'Wood', worn('#6b4a2b', 0.25, 0.6, 3), smooth=60)
        for k, q in enumerate(along(TOWN['cracks'][which], 1.3)[1:-1]):  # what has fallen in
            r = chance(which, k, 3)
            o = Vector((chance(which, k, 1) - 0.5, chance(which, k, 2) - 0.5)) * 0.6
            if r < 0.45: p.box(T(*(q + o), -DEEP + 0.07), (0.10 + 0.2 * r, 0.14, 0.12), 'Plaster', '#e6dcc6', bevel=0.03, rot=(20 * r, 40 * r, 360 * r))
            elif r < 0.62: p.tube([T(*(q + o + Vector((math.cos(a), math.sin(a))) * 0.22 * (1 + 0.1 * a)), -DEEP + 0.06) for a in np.linspace(0, 5.5, 9)], 0.025, 'Cloth', pick(['#d24b3e', '#3b76c4', '#e8c33d'], which, k), seg=5)
    kerbs(p)
    street(p)
    return p


def street(p):
    """What lies flat in the road: nobody trips over any of it."""
    away = lambda x, y, r: min(min((Vector((x, y)) - Vector(c)).length for c in o) for o in CRACKS) > r
    for x, y in ((-22.4, -1.4), (-6.0, 1.3), (8.6, -1.2), (20.5, 1.4), (0.2, 9.0), (-0.4, -6.2)):
        if not away(x, y, 0.8): continue
        p.cyl(T(x, y, 0.012), 0.50, 0.03, 'Metal', '#4a4f52', seg=24); p.ring(T(x, y, 0.026), 0.47, 0.022, 'Metal', '#6d7376', seg=24, sides=5); p.ring(T(x, y, 0.026), 0.26, 0.018, 'Metal', '#6d7376', seg=18, sides=4)
        for k in range(8): a = k * math.pi / 4; p.box(T(x + math.cos(a) * 0.36, y + math.sin(a) * 0.36, 0.03), (0.15, 0.035, 0.02), 'Metal', '#6d7376', rot=(0, 0, math.degrees(a)))
    for x in (-25.5, -14.0, 11.5, 27.0):
        for y in (2.62, -2.62):
            if not away(x, y, 0.9): continue
            p.box(T(x, y, 0.012), (0.95, 0.42, 0.03), 'Metal', '#26282b', bevel=0.01, seg=1)
            for k in range(7): p.box(T(x + (k - 3) * 0.13, y, 0.03), (0.05, 0.36, 0.02), 'Metal', '#6d7376')
    # Leaves that the orange trees have dropped.
    for i, t in enumerate(TOWN['things']):
        if t['what'] != 'Oak' or int(chance(i, 3) * 3) != 2: continue
        for k in range(34):
            a, d = k * 2.4, 0.7 + 2.3 * chance(i, k, 1) ** 0.7; x, y = t['at'][0] + math.cos(a) * d, t['at'][1] + math.sin(a) * d
            if not away(x, y, 0.75) or house_at(np.array([(x, y)]), 0.4)[0] >= 0: continue
            q, r, c = T(x, y, 0.03 + 0.03 * chance(k, 2)), 0.10 + 0.05 * chance(k, 3), chance(k, 4) * 6.28; u, w = Vector((math.cos(c), math.sin(c), 0.1)) * r, Vector((-math.sin(c), math.cos(c), 0.15)) * r * 0.6
            p.mesh([q - u, q - w, q + u, q + w], [(0, 1, 2, 3)], 'Leaf', pick(['#d98a34', '#c4662a', '#e8b04a'], i, k), smooth=0)


def kerbs(p):
    def run(a, b):
        a, b = Vector(a), Vector(b)
        n = max(1, round((b - a).length / 1.0))
        for i in range(n):
            q, r = a.lerp(b, i / n), a.lerp(b, (i + 1) / n)
            m = (q + r) / 2
            near = min(min((m - Vector(c)).length for c in o) for o in CRACKS)
            if near < 0.75: continue
            d = r - q
            p.box(T(*m, 0.05), (d.length - 0.03 if abs(d.x) > abs(d.y) else 0.2, 0.2 if abs(d.x) > abs(d.y) else d.length - 0.03, 0.14), 'Stone', shade('#d8d0bd', 0.9 + 0.16 * chance(m.x, m.y)), bevel=0.04, seg=1)
    run((-28.6, 3.0), (-3.7, 3.0)); run((3.7, 3.0), (29.4, 3.0)); run((-28.6, -3.0), (29.4, -3.0))
    run((-2.6, 3.0), (-2.6, 20)); run((2.6, 3.0), (2.6, 20))
    run((19.4, -20.5), (29.6, -20.5))


def railway():
    p = Piece('Rails')
    p.part = 'Rails'
    line = [Vector(q) for q in rail_line(0, 24)]
    total, s = 0.0, 0.0
    ring = line + [line[0]]
    k = 0
    for a, b in zip(ring, ring[1:]):
        d = (b - a).length
        if d < 1e-6: continue
        while s <= total + d:
            q = a.lerp(b, (s - total) / d)
            w = b - a
            p.box(T(*q, 0.05), (0.30, 2.3, 0.16), 'Wood', shade('#5d4632', 0.8 + 0.4 * chance(k, 5)), bevel=0.03, seg=1, rot=(0, 0, math.degrees(math.atan2(w.y, w.x)) + 3 * (chance(k) - 0.5)))
            s += 0.82; k += 1
        total += d
    for off in (-0.72, 0.72):
        prof = [(-0.11, 0.12), (-0.05, 0.16), (-0.05, 0.24), (-0.08, 0.26), (-0.08, 0.34), (0.08, 0.34), (0.08, 0.26), (0.05, 0.24), (0.05, 0.16), (0.11, 0.12)]
        rings = [rail_line(off + x, 16) for x, _ in prof]
        n = len(rings[0])
        v = [T(*rings[j][i], prof[j][1]) for i in range(n) for j in range(len(prof))]
        f = [(i * 10 + j + 1, i * 10 + j, (i + 1) % n * 10 + j, (i + 1) % n * 10 + j + 1) for i in range(n) for j in range(9)]
        p.mesh(v, f, 'Metal', lambda q: (0.80, 0.80, 0.82) if q.z > 0.3 else (0.42, 0.33, 0.27), smooth=30)
    # Pebbles beside it.
    for i in range(420):
        a = line[int(chance(i, 1) * len(line))].lerp(line[int(chance(i, 1) * len(line) + 1) % len(line)], chance(i, 2))
        out = Vector((a.x - max(-26, min(26, a.x)), a.y - max(-16, min(16, a.y)))).normalized()
        q = a + out * (1.1 + 0.55 * chance(i, 3)) * (1 if chance(i, 4) > 0.5 else -1)
        r = 0.06 + 0.1 * chance(i, 5)
        p.ball(T(*q, r * 0.4), (r, r * 0.8, r * 0.7), 'Stone', shade('#9c948a', 0.7 + 0.6 * chance(i, 6)), seg=6, rot=(0, 0, 360 * chance(i, 7)))
    return p


def rim():
    """The wooden frame round it all, and the plate with the town's name."""
    p = Piece('Rim')
    p.part = 'Rim'
    E, N, w = TOWN['east'], TOWN['north'], TOWN['rim']
    wood = worn('#8a5630', 0.14, 2.5, 4)
    for s in (-1, 1):
        p.block(-E - 0.6, s * (N - w), E + 0.6, s * (N + 0.6), -1.6, 1.15, 'Wood', wood, bevel=0.22, cuts=0)
        p.block(s * (E - w), -N - 0.6, s * (E + 0.6), N + 0.6, -1.6, 1.16, 'Wood', wood, bevel=0.22, cuts=0)
        for t in (-1, 1): p.cyl(T(s * E, t * N, 1.14), 0.34, 0.1, 'Metal', '#c9a24a', bevel=0.03)
    p.block(-6, -N - 0.72, 6, -N - 0.58, -1.05, 0.72, 'Metal', '#c9a24a', bevel=0.05)
    p.text('SMALL TOWN', T(0, -N - 0.74, -0.16), 1.25, 'Metal', '#4a3514', deep=0.02, rot=(90, 0, 180))
    p.block(-E, -N, E, N, -1.55, -1.17, 'Wood', '#6b4a2b', bevel=0)
    return p


# ---------------------------------------------------------------- the hill

def hill():
    p = Piece('Hill')
    p.part = 'Hill'
    h = TOWN['houses'][13]
    (x0, y0), (x1, y1) = h['low'], h['high']
    way = h['gaps'][0]['at'][1]
    wide, high = 1.7, 4.4
    nx, ny = 44, 26

    def spot(u, v):
        """The top: steep at the sides, bumpy, a bit lower at the ends."""
        x, y = x0 + (x1 - x0) * u, y0 + (y1 - y0) * v
        e = min(u * (x1 - x0), (1 - u) * (x1 - x0), v * (y1 - y0), (1 - v) * (y1 - y0))
        return 4.75 + 2.1 * (1 - math.exp(-e * 0.75)) + 0.45 * rough((x, y, 0), 3.0, 21) * min(1, e + 0.3) + 0.12 * rough((x, y, 0), 0.8, 22)
    flank = lambda u, v: Vector((x0 + (x1 - x0) * u, y0 + (y1 - y0) * v))
    v = [T(*flank(i / nx, j / ny), spot(i / nx, j / ny)) for j in range(ny + 1) for i in range(nx + 1)]
    f = [(j * (nx + 1) + i, j * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i) for j in range(ny) for i in range(nx)]

    def paint(q):
        a = rough(q, 1.6, 31)
        return mix('#6f9c3e', '#a9ac4c', 0.5 + a)
    p.mesh(v, f, 'Ground', paint, smooth=50)

    def rock(q):
        a, b = rough(q, 1.4, 41), rough((q.x, q.y, q.z * 3), 0.7, 42)
        c = mix('#8f8577', '#6d645b', 0.5 + 0.8 * a + 0.5 * b)
        return mix(c, '#6f9c3e', min(1, max(0, (q.z - 3.9 + a) * 1.2)))

    def cliff(a, b, us, hole=None):
        """A side, from a to b as seen from outside left to right."""
        a, b = Vector(a), Vector(b)
        long = (b - a).length
        outer = [(0, 0), (long, 0)] + [(long * t, us(t)) for t in np.linspace(1, 0, 45)]
        spots = [(x + 0.2 * rnd.rand(), z + 0.2 * rnd.rand()) for x in np.arange(0.4, long - 0.3, 0.55) for z in np.arange(0.4, 4.2, 0.55)]
        vv, ff, mm = cut([outer] + ([hole] if hole else []), spots)
        keep = inside(mm, outer)
        if hole: keep &= ~inside(mm, hole)
        d = (b - a) / long; n = Vector((d.y, -d.x))
        co = []
        for x, z in vv:
            q = a + d * x
            edge = min(1.0, x * 1.5, (long - x) * 1.5, max(0.0, us(x / long) - z) * 1.5, z * 2)
            if hole: edge = min(edge, max(0.0, abs(x - hole_mid) - wide - 0.5) * 2 if z < high + 0.5 else 1)
            bump = (0.35 * rough((q.x, q.y, z), 1.5, 51) + 0.2 * abs(rough((q.x, q.y, z * 2), 0.6, 52))) * max(0.0, edge)
            co.append(T(*(q + n * bump), z))
        p.mesh(co, ff[keep].tolist(), 'Stone', rock, smooth=35)
    hole_mid = y1 - way
    cliff((x0, y1), (x0, y0), lambda t: spot(0, 1 - t), arch(hole_mid, wide, high))
    hole_mid = way - y0
    cliff((x1, y0), (x1, y1), lambda t: spot(1, t), arch(hole_mid, wide, high))
    cliff((x0, y0), (x1, y0), lambda t: spot(t, 0)); cliff((x1, y1), (x0, y1), lambda t: spot(1 - t, 1))
    # Through it.
    prof = arch(way, wide, high, 10)[1:] + [arch(way, wide, high)[0]]
    n = 12
    v = [T(x0 + (x1 - x0) * i / n, y, z) for i in range(n + 1) for y, z in prof]
    k = len(prof)
    f = [(i * k + j, i * k + j + 1, (i + 1) * k + j + 1, (i + 1) * k + j) for i in range(n) for j in range(k - 1)]
    p.mesh(v, f, 'Brick', worn('#7d7068', 0.15, 1), smooth=50, uvs=[(x0 + (x1 - x0) * i / n, j * 0.62) for i in range(n + 1) for j in range(k)])
    for x, out in ((x0, -1), (x1, 1)):  # the portals
        ring = arch(way, wide + 0.02, high + 0.02, 10)
        side = ring[1:] + [ring[0]]
        for a, b in zip(side, side[1:]):
            a, b = Vector(a), Vector(b)
            for t in range(max(1, round((b - a).length / 0.62))):
                m = max(1, round((b - a).length / 0.62))
                q = a.lerp(b, (t + 0.5) / m); c = Vector((way, high - wide))
                d = (Vector((q.x, max(q.y, c.y))) - (c if q.y > c.y else Vector((way, q.y)))).normalized()
                q2 = q + d * 0.24
                p.box(T(x + out * 0.12, q2.x, q2.y), (0.5, 0.5, (b - a).length / m - 0.03), 'Stone', shade('#b9ab93', 0.85 + 0.25 * chance(q.x, q.y, x)), bevel=0.05, seg=1, rot=(math.degrees(math.atan2(d.y, -d.x)) if q.y > c.y else 0, 0, 0))
        p.box(T(x + out * 0.2, way, high + 0.45), (0.6, 0.5, 0.75), 'Stone', '#cabb9f', bevel=0.06)
    # A lookout on top, and some trees too small for anybody to climb.
    for k in range(13):
        u, w = 0.08 + 0.84 * chance(k, 61), 0.1 + 0.8 * chance(k, 62)
        x, y = flank(u, w); z = spot(u, w)
        if (Vector((x, y)) - Vector((17.4, 21.6))).length < 2.2: continue
        s = 0.8 + 0.7 * chance(k, 63)
        p.cyl(T(x, y, z + 0.2), 0.12 * s, 0.7, 'Wood', '#5a4330', seg=7)
        for j in range(3): p.cyl(T(x, y, z + (0.7 + 0.62 * j) * s), (0.85 - 0.22 * j) * s, 0.9 * s, 'Leaf', shade('#3d6b35', 0.85 + 0.12 * j + 0.2 * chance(k, 64)), r2=0.05, seg=9)
    x, y = 17.4, 21.6; z = spot((x - x0) / (x1 - x0), (y - y0) / (y1 - y0))
    p.cyl(T(x, y, z + 0.1), 1.5, 0.5, 'Stone', '#b9ab93', seg=20, bevel=0.06)
    for k in range(8):
        a = k * math.pi / 4
        p.cyl(T(x + 1.3 * math.cos(a), y + 1.3 * math.sin(a), z + 0.7), 0.05, 0.8, 'Metal', '#e8e2d4', seg=6)
    p.ring(T(x, y, z + 1.1), 1.3, 0.05, 'Metal', '#e8e2d4', seg=24, sides=6)
    p.cyl(T(x, y, z + 1.4), 0.06, 2.2, 'Metal', '#e8e2d4', seg=8)
    p.mesh([T(x, y, z + 2.45), T(x + 1.3, y + 0.15, z + 2.3), T(x + 1.25, y - 0.1, z + 1.75), T(x, y, z + 1.75)], [(0, 1, 2, 3), (3, 2, 1, 0)], 'Cloth', '#d8443a')
    return p


def fountain():
    p = Piece('Fountain')
    p.part = 'Fountain'
    (x, y), r = TOWN['fountain']
    p.lathe([(r, 0), (r, 0.22), (r - 0.12, 0.28), (r - 0.12, 0.62), (r, 0.7), (r, 0.86), (r - 0.36, 0.86), (r - 0.4, 0.3)], 'Stone', worn('#cbbfa8', 0.1, 0.7), c=T(x, y), seg=40, caps=False)
    p.cyl(T(x, y, 0.52), r - 0.3, 0.04, 'Glass', '#4f9dc0', seg=36)
    p.lathe([(0.7, 0.3), (0.55, 0.6), (0.3, 0.8), (0.26, 1.6), (0.4, 1.75), (1.05, 2.0), (1.12, 2.12), (0.95, 2.12), (0.5, 1.98), (0.22, 2.0), (0.18, 2.7), (0.42, 2.85), (0.45, 2.92), (0.1, 2.88), (0.12, 3.3), (0.0, 3.4)], 'Stone', worn('#d6cab2', 0.1, 0.6), c=T(x, y), seg=24)
    p.cyl(T(x, y, 2.07), 0.95, 0.03, 'Glass', '#6fb6d2', seg=28)
    for k in range(5):
        a = k * 2 * math.pi / 5 + 0.3
        p.tube([T(x + math.cos(a) * d, y + math.sin(a) * d, z) for d, z in ((1.05, 2.1), (1.25, 2.0), (1.42, 1.5), (1.5, 0.55))], [0.07, 0.07, 0.06, 0.09], 'Glass', '#bfe3ef', seg=6)
    return p


# ---------------------------------------------------------------- houses
# outside, trims, roof, inside, floor. The front is where the first gap is.

STYLES = {
    'Bakery': dict(wall=('Plaster', '#e8b96a'), trim='#fff3dc', roof=('Tiles', '#b4543a'), room='#f3dcb0', floor=('Tiles', '#c9956b'), sign=('BAKERY', '#7a3a1e', '#fff0cf'), awning=('#d8573f', '#fff3dc')),
    'Toys': dict(wall=('Boards', '#d65a52'), trim='#fff6ea', roof=('Tiles', '#46618f'), room='#bfe0ea', floor=('Boards', '#d9b27c'), sign=('TOYS', '#2d5fa8', '#ffe05a'), awning=('#f1c33c', '#3b76c4')),
    'Clocks': dict(wall=('Brick', '#a8684e'), trim='#e9dcc0', roof=('Tiles', '#54524f'), room='#7f9a86', floor=('Boards', '#8d6239'), sign=('CLOCKS', '#26392f', '#f0cf7a')),
    'Post': dict(wall=('Brick', '#c67b5b'), trim='#f1ead8', roof=('Tiles', '#6f6a66'), room='#e6d2a4', floor=('Tiles', '#a9a090'), sign=('POST OFFICE', '#1f4f9c', '#ffffff')),
    'Cinema': dict(wall=('Plaster', '#3f8f95'), trim='#f7e3b0', roof=('Plain', '#5f5a5c'), room='#8d2f3c', floor=('Cloth', '#6e2530'), sign=('CINEMA', '#c9313a', '#ffe9a8'), flat=True),
    'Church': dict(wall=('Plaster', '#f4f0e6'), trim='#d9cfbb', roof=('Tiles', '#5d6b78'), room='#efe6d4', floor=('Tiles', '#b7a58c')),
    'Cottage': dict(wall=('Plaster', '#f6e9d2'), trim='#5f8f6d', roof=('Tiles', '#a8764a'), room='#f0cfc0', floor=('Boards', '#b98a56')),
    'Fire': dict(wall=('Brick', '#b8463a'), trim='#f4ead6', roof=('Tiles', '#4d4a4c'), room='#d8d2c6', floor=('Stone', '#9a958d'), sign=('FIRE STATION', '#7d1f1a', '#ffe9b8')),
    'Diner': dict(wall=('Plain', '#e7ecec'), trim='#d8434a', roof=('Plain', '#9fc9cc'), room='#a9d8d4', floor=('Tiles', '#e4d9c9'), sign=('DINER', '#d8434a', '#ffffff'), flat=True),
    'Hall': dict(wall=('Stone', '#e2d3b2'), trim='#fbf4e2', roof=('Tiles', '#4f7f72'), room='#cdb98f', floor=('Tiles', '#a37b5a'), sign=('TOWN HALL', '#5a4526', '#ffe9b0')),
    'School': dict(wall=('Boards', '#efd06a'), trim='#ffffff', roof=('Tiles', '#93503c'), room='#cfe0c0', floor=('Boards', '#c79a62'), sign=('SCHOOL', '#ffffff', '#7a3a2a')),
    'Farm': dict(wall=('Boards', '#f1ece0'), trim='#7d3b30', roof=('Tiles', '#8d4236'), room='#ead9a8', floor=('Boards', '#9d7448')),
    'Station': dict(wall=('Boards', '#7fa9b8'), trim='#fdf5e2', roof=('Tiles', '#7a4a3a'), room='#f0e6c8', floor=('Boards', '#a67c4e'), sign=('STATION', '#26485a', '#fff3cf')),
    'Barber': dict(wall=('Plaster', '#d9ead8'), trim='#3f6fae', roof=('Tiles', '#6b6f78'), room='#f7f1ea', floor=('Tiles', '#dfe3e6'), sign=('BARBER', '#c9313a', '#ffffff'), awning=('#d8443a', '#f7f7f7')),
}
GLASS = '#33586b'
CURTAINS = ['#f3e6c8', '#e9b7a4', '#b9d0c4', '#f0d58c', '#d9dfe8']


class Side:
    """One wall of a house, looked at from outside: t runs from its left end to its right, out points away from the house."""

    def __init__(self, h, face):
        (x0, y0), (x1, y1) = h['low'], h['high']
        self.face = face  # 0 north, 90 east, 180 south, 270 west
        a, b = {180: ((x0, y0), (x1, y0)), 0: ((x1, y1), (x0, y1)), 90: ((x1, y0), (x1, y1)), 270: ((x0, y1), (x0, y0))}[face]
        self.a, self.b = Vector(a), Vector(b)
        self.long = (self.b - self.a).length
        self.d = (self.b - self.a) / self.long
        self.out = Vector((self.d.y, -self.d.x))
        self.gaps = []
        for i, g in enumerate(h['gaps']):
            q = Vector(g['at']) - self.a
            if abs(q.dot(self.out)) < 0.01 and -0.01 < q.dot(self.d) < self.long + 0.01:
                self.gaps.append((q.dot(self.d), g['half'], g['hole'], i))

    def at(self, t, z, off=0.0):
        return T(*(self.a + self.d * t + self.out * off), z)

    def frame(self, t, z=0.0, off=0.0):
        """Where something stands that faces outwards."""
        q = self.a + self.d * t + self.out * off
        return put(q.x, q.y, self.face, z)


def door_high(half):
    return 2.9 if half < 1.05 else 3.4 if half < 1.5 else 4.1


def walls(p, h, s):
    tall = h['tall']
    mat, col = s['wall']
    sides = [Side(h, f) for f in (180, 90, 0, 270)]
    outside = worn(col, 0.07, 1.6, 7, 0.35, '#6b5a45', 0.9)
    inner = worn(s['room'], 0.05, 1.2, 9, 0.2, '#7a6650', 0.6)
    for side in sides:
        holes = []
        for t, half, hole, i in side.gaps:
            holes.append(arch(t, half, 1.15) if hole else rect(t - half, 0, t + half, door_high(half)))
        for off, m, c, lo, hi, flip in ((WALL, mat, outside, -WALL, side.long + WALL, False), (-WALL, 'Plaster', inner, WALL, side.long - WALL, True)):
            outline = rect(lo, 0, hi, tall)
            spots = [(t, z) for t in np.arange(lo + 0.9, hi - 0.5, 1.1) for z in (0.5, 1.3, 2.4, tall - 0.8)]
            v, f, mid = cut([outline] + holes, spots)
            keep = inside(mid, outline)
            for o in holes: keep &= ~inside(mid, o)
            f = f[keep]
            p.mesh([side.at(t, z, off) for t, z in v], (f[:, ::-1] if flip else f).tolist(), m, c, smooth=0, uvs=[(t, z) for t, z in v])
        for o, (t, half, hole, i) in zip(holes, side.gaps):  # through the wall
            n = len(o)
            for k in range(1, n):
                a, b = o[k], o[(k + 1) % n]
                if abs(a[1]) < 1e-6 and abs(b[1]) < 1e-6: continue
                p.quad([side.at(*a, -WALL), side.at(*b, -WALL), side.at(*b, WALL), side.at(*a, WALL)][::-1], 'Plaster' if hole else 'Wood', '#b7a184' if hole else s['trim'])
            if hole:  # gnawed
                for k in range(2, n - 1):
                    a, b = Vector(o[k]), Vector(o[k + 1])
                    q = (a + b) / 2
                    p.box(side.at(*q, WALL + 0.01), ((b - a).length + 0.04,) * 2 + (0.06,), 'Wood', shade('#8b6a48', 0.8 + 0.5 * chance(i, k, t)), bevel=0.02, seg=1, rot=(30 * chance(k, t), 50 * k, 20))
        # The top of the wall shows when the roof is off.
        p.quad([side.at(-WALL, tall, WALL), side.at(side.long + WALL, tall, WALL), side.at(side.long - WALL, tall, -WALL), side.at(WALL, tall, -WALL)], 'Wood', '#c9a877')
    # Plinth, corners and skirting.
    for side in sides:
        stops = [(-WALL, -WALL)] + [(t - half - 0.02, t + half + 0.02) for t, half, _, _ in sorted(side.gaps)] + [(side.long + WALL,) * 2]
        for (_, a), (b, _) in zip(stops, stops[1:]):
            if b - a < 0.12: continue
            m = side.frame((a + b) / 2)
            p.box((0, -WALL - 0.05, 0.24), (b - a + (0.0 if a > 0 and b < side.long else 0.1), 0.12, 0.5), 'Stone', worn('#a59a88', 0.1, 1), bevel=0.04, seg=1, **M(p, m))
            a, b = max(a, WALL), min(b, side.long - WALL)
            p.box((0, WALL + 0.025, 0.12), (b - a, 0.05, 0.24), 'Wood', s['trim'], bevel=0.01, seg=1, **M(p, side.frame((a + b) / 2)))
        p.box((0, 0, tall / 2), (0.44, 0.44, tall - 0.02), 'Wood' if mat == 'Boards' else 'Stone', s['trim'], bevel=0.04, seg=1, **M(p, side.frame(0)))
    dress(p, h, s, sides)
    return sides


def dress(p, h, s, sides):
    """What makes a wall more than a wall. None of it is in anybody's way."""
    tall, mat = h['tall'], s['wall'][0]
    free = lambda side, t, more=0.0: all(abs(t - g[0]) > g[1] + more for g in side.gaps)
    for n, side in enumerate(sides):
        p.place = side.frame(0)
        if mat in ('Brick', 'Stone', 'Plaster') and h['name'] != 'Cottage':  # quoins: long and short by turns
            for k in range(int((tall - 0.6) / 0.42)):
                for e, way in ((0, 1), (side.long, -1)):
                    w = 0.62 if (k + n + (way < 0)) % 2 else 0.36
                    p.box((e + way * (w / 2 - 0.24), -WALL - 0.035, 0.72 + k * 0.42), (w, 0.10, 0.38), 'Stone', shade(s['trim'], 0.86 + 0.16 * chance(k, n, e)), bevel=0.03, seg=1)
        p.box((side.long / 2, -WALL - 0.05, tall - 0.16), (side.long + 0.5, 0.14, 0.24), 'Wood', s['trim'], bevel=0.03, seg=1)  # under the eaves
        if not s.get('flat'):
            m = max(3, round(side.long / 0.9))
            for k in range(m): p.box(((k + 0.5) / m * side.long, -WALL - 0.12, tall - 0.34), (0.10, 0.2, 0.14), 'Wood', shade(s['trim'], 0.9), bevel=0.02, seg=1)
        # Rain comes down at one end of each long side.
        if n % 2 == (0 if h['along'] else 1) and free(side, side.long - 0.42, 0.1):
            x = side.long - 0.40
            p.tube([(x, -WALL - 0.45, tall - 0.12), (x, -WALL - 0.3, tall - 0.34), (x, -WALL - 0.13, tall - 0.62), (x, -WALL - 0.13, 0.32), (x, -WALL - 0.34, 0.14)], 0.06, 'Metal', '#8c8f8f', seg=7, smooth_path=2)
            for z in (0.8, tall * 0.55, tall - 0.9): p.box((x, -WALL - 0.08, z), (0.19, 0.14, 0.05), 'Metal', '#6d7376', bevel=0.01, seg=1)
        if h['name'] in ('Bakery', 'Cottage'):  # timber
            c = '#6b452a' if h['name'] == 'Bakery' else s['trim']; z0, z1 = 3.12 if h['name'] == 'Cottage' else 3.3, tall - 0.28
            p.box((side.long / 2, -WALL - 0.03, z0), (side.long - 0.4, 0.08, 0.15), 'Wood', c, bevel=0.02, seg=1)
            m = max(3, round(side.long / 1.3))
            for k in range(1, m):
                x = k / m * side.long
                p.box((x, -WALL - 0.03, (z0 + z1) / 2), (0.13, 0.08, z1 - z0), 'Wood', c, bevel=0.02, seg=1)
            for k in (0, m - 1):
                x = (k + 0.5) / m * side.long; q = side.long / m; a = math.degrees(math.atan2(z1 - z0, q)); p.box((x, -WALL - 0.025, (z0 + z1) / 2), (math.hypot(q, z1 - z0) - 0.16, 0.06, 0.12), 'Wood', c, bevel=0.015, seg=1, rot=(0, a if k == 0 else -a, 0))
        p.place = Matrix.Identity(4)
    side = {'Church': sides[0], 'Cottage': sides[3], 'Hall': sides[1], 'Clocks': sides[2], 'School': sides[2], 'Barber': sides[2]}.get(h['name'])
    if side: ivy(p, side, tall, h['name'])


def ivy(p, side, tall, name):
    """Up from one corner, thinner the higher it gets."""
    p.place = side.frame(0)
    v, f = [], []
    for k in range(420):
        z = tall * 0.92 * chance(len(name), k, 1) ** 1.5
        t = 0.25 + 2.3 * chance(len(name), k, 2) * (1 - 0.72 * z / tall) + 0.25 * math.sin(z * 2.3)
        if any(abs(t - g[0]) < g[1] + 0.2 for g in side.gaps) or t > side.long - 0.2: continue
        a, w, y = (chance(k, 3) - 0.5) * 2.4, 0.13 + 0.10 * chance(k, 4), -WALL - 0.06 - 0.07 * chance(k, 5); n = len(v); d = Vector((math.sin(a), 0, -math.cos(a))) * w; r = Vector((math.cos(a), 0, math.sin(a))) * w * 0.62; c = Vector((t, y, z))
        v += [c - d * 0.7, c + r - d * 0.1 - Vector((0, 0.03, 0)), c + d + Vector((0, -0.05, 0)), c - r - d * 0.1 - Vector((0, 0.03, 0))]; f.append((n, n + 3, n + 2, n + 1))
    p.mesh(v, f, 'Leaf', lambda q: mix('#3c6b30', '#8db84a', chance(round(q.x * 3), round(q.z * 3))), smooth=0)
    p.tube([(0.3, -WALL - 0.03, 0.05), (0.45, -WALL - 0.03, tall * 0.3), (0.3, -WALL - 0.03, tall * 0.62), (0.42, -WALL - 0.03, tall * 0.85)], [0.05, 0.04, 0.03, 0.015], 'Wood', '#5a4330', seg=5, smooth_path=3)
    p.place = Matrix.Identity(4)


def M(p, m):
    """Everything until the next call stands at m. As a keyword that no shape has any use for."""
    p.place = m
    return {}


def window(p, side, t, s, wide=1.25, z0=1.35, z1=2.95, box=False, shutters=False, round_=False, lit=True):
    p.place = side.frame(t)
    w, hi = wide / 2, z1 - z0
    out = arch(0, w, z1 - z0, 8) if round_ else rect(-w, 0, w, hi)
    for y, turn, c in ((-WALL - 0.015, 1, None), (WALL + 0.015, -1, '#cfe9f2')):
        v = [(x * turn, y, z + z0) for x, z in out]
        p.mesh(v, [tuple(range(len(v)))], 'Glass', c or GLASS, smooth=0)
        if turn > 0 and not round_:  # curtains, drawn back
            cloth = pick(CURTAINS, t, side.face, s['trim'] == '#ffffff')
            for sx in (-1, 1):
                n = 6
                q = [(sx * w * (1 - 0.72 * (1 - k / n) ** 0.55 * 0.9), z0 + hi * (1 - k / n) * 0.98) for k in range(n + 1)]
                for (a, za), (b, zb) in zip(q, q[1:]): p.quad([(sx * w, y - 0.006, zb), (b, y - 0.006, zb), (a, y - 0.006, za), (sx * w, y - 0.006, za)][::1 if sx < 0 else -1], 'Cloth', cloth)
            p.box((0, y - 0.008, z1 - 0.12), (wide - 0.1, 0.012, 0.2), 'Cloth', shade(cloth, 0.86))
    for y in (-WALL - 0.05, WALL + 0.05):
        if round_:
            p.tube([(x, y, z + z0) for x, z in out + out[:1]], 0.07, 'Wood', s['trim'], seg=6)
        else:
            for x in (-w, w): p.box((x, y, z0 + hi / 2), (0.13, 0.12, hi + 0.13), 'Wood', s['trim'], bevel=0.03, seg=1)
            p.box((0, y, z1), (wide + 0.3, 0.14, 0.16), 'Wood', s['trim'], bevel=0.03, seg=1)
        p.box((0, y * 1.35, z0 - 0.04), (wide + 0.36, 0.24, 0.12), 'Wood', s['trim'], bevel=0.03, seg=1)
        p.box((0, y * 0.93, z0 + hi / 2), (0.07, 0.06, hi), 'Wood', s['trim'])
        p.box((0, y * 0.93, z0 + hi * 0.55), (wide, 0.06, 0.07), 'Wood', s['trim'])
    if shutters:
        for x in (-w - 0.36, w + 0.36):
            p.box((x, -WALL - 0.05, z0 + hi / 2), (0.5, 0.08, hi), 'Wood', s['trim'], bevel=0.03, seg=1)
            for k in range(5): p.box((x, -WALL - 0.1, z0 + hi * (k + 0.5) / 5), (0.36, 0.04, hi / 5 - 0.08), 'Wood', shade(s['trim'], 0.82))
    if box:
        p.box((0, -WALL - 0.3, z0 - 0.28), (wide + 0.1, 0.42, 0.36), 'Wood', '#8b5a36', bevel=0.04, seg=1)
        for k in range(7):
            x = (k / 6 - 0.5) * wide
            p.ball((x, -WALL - 0.3 + 0.08 * (k % 2), z0 - 0.02), 0.17, 'Leaf', '#4f8a3c', seg=7)
            p.ball((x, -WALL - 0.36 + 0.12 * (k % 2), z0 + 0.12), 0.09, 'Leaf', pick(['#e8455a', '#ffd34d', '#ffffff', '#e77bc0'], k, t, side.face), seg=6)
    p.place = Matrix.Identity(4)


def door(p, side, t, half, s, leaf=True):
    hi = door_high(half)
    p.place = side.frame(t)
    for y in (-WALL - 0.05, WALL + 0.05):
        for x in (-half - 0.1, half + 0.1): p.box((x, y, hi / 2), (0.24, 0.14, hi), 'Wood', s['trim'], bevel=0.03, seg=1)
        p.box((0, y, hi + 0.12), (half * 2 + 0.62, 0.18, 0.28), 'Wood', s['trim'], bevel=0.04, seg=1)
    p.box((0, -WALL - 0.42, 0.035), (half * 2 + 0.5, 0.72, 0.07), 'Stone', worn('#c9bda6', 0.12, 0.6), bevel=0.025, seg=1)  # a doorstep
    if half < 1.3:  # and a lantern on either side
        for x in (-half - 0.42, half + 0.42):
            z = hi * 0.80
            p.box((x, -WALL - 0.04, z), (0.1, 0.05, 0.26), 'Metal', '#2f3b3a', bevel=0.015, seg=1); p.tube([(x, -WALL - 0.05, z + 0.06), (x, -WALL - 0.17, z + 0.15), (x, -WALL - 0.2, z + 0.06)], 0.016, 'Metal', '#2f3b3a', seg=5)
            p.cyl((x, -WALL - 0.2, z - 0.07), 0.05, 0.18, 'Glow', '#ffdf9a', r2=0.075, seg=8); p.cyl((x, -WALL - 0.2, z + 0.06), 0.1, 0.08, 'Metal', '#2f3b3a', r2=0.02, seg=8); p.cyl((x, -WALL - 0.2, z - 0.175), 0.055, 0.03, 'Metal', '#2f3b3a', seg=8)
    if leaf:  # wide open, inside
        col = shade(s.get('sign', (0, '#7d3b30'))[1], 1.1)
        keep = p.place
        for x in ((-1, 1) if half > 1.05 else (-1,)):
            w = half * (1 if half > 1.05 else 2) - 0.06
            p.place = keep @ Matrix.Translation((x * (half + 0.04), WALL + 0.1, 0)) @ kit.turn(0, 0, -x * 98)
            c = -x * w / 2
            p.box((c, 0, hi / 2 + 0.03), (w, 0.1, hi - 0.1), 'Wood', col, bevel=0.03, seg=1)
            for z in (hi * 0.28, hi * 0.72):
                for y in (-0.06, 0.06): p.box((c, y, z), (w * 0.66, 0.03, hi * 0.3), 'Wood', shade(col, 1.18), bevel=0.02, seg=1)
            for y in (-0.12, 0.12): p.ball((-x * (w - 0.18), y, hi * 0.47), 0.07, 'Metal', '#e0b44c', seg=8)
        p.place = keep
    p.box((0, -WALL - 0.44, 0.075), (half * 1.5, 0.5, 0.03), 'Cloth', '#7c5a3a', bevel=0.012, seg=1); p.box((0, -WALL - 0.44, 0.08), (half * 1.3, 0.36, 0.03), 'Cloth', '#9a7350', bevel=0.01, seg=1)
    p.place = Matrix.Identity(4)


def awning(p, side, t, wide, z, cols, deep=1.15):
    p.place = side.frame(t)
    n = max(4, round(wide / 0.5))
    for i in range(n):
        x0, x1 = (i / n - 0.5) * wide, ((i + 1) / n - 0.5) * wide
        y0, y1 = -WALL - 0.02, -WALL - deep
        c = cols[i % 2]
        a = [(x0, y1, z - 0.55), (x1, y1, z - 0.55), (x1, y0, z), (x0, y0, z)]
        p.quad(a, 'Cloth', c); p.quad([a[1], a[0], a[3], a[2]], 'Cloth', shade(c, 0.8))
        b = [(x0, y1, z - 0.85)] + [(x0 + (x1 - x0) * k / 4, y1, z - 0.85 - 0.12 * math.sin(math.pi * k / 4)) for k in range(1, 4)] + [(x1, y1, z - 0.85), (x1, y1, z - 0.55), (x0, y1, z - 0.55)]
        p.mesh(b, [tuple(range(7)), tuple(range(6, -1, -1))], 'Cloth', c, smooth=0)
    p.place = Matrix.Identity(4)


def sign(p, side, t, z, words, back, ink, size=0.75, glow=False):
    p.place = side.frame(t)
    wide = len(words) * size * 0.72 + 0.5
    p.box((0, -WALL - 0.1, z), (wide, 0.16, size + 0.42), 'Wood', back, bevel=0.05)
    p.box((0, -WALL - 0.12, z), (wide + 0.14, 0.1, size + 0.56), 'Wood', ink, bevel=0.05, seg=1)
    p.text(words, (0, -WALL - 0.2, z), size, 'Glow' if glow else 'Plain', ink, deep=0.03, fine=1)
    p.place = Matrix.Identity(4)
    return wide


def auto_windows(p, h, s, sides, skip=(), **k):
    """Where there's room: not beside a gap, not right in the corner."""
    for side in sides:
        if side.face in skip: continue
        n = max(1, int((side.long - 1.0) / 2.5))
        for i in range(n):
            t = side.long * (i + 0.5) / n
            clear_ = all(abs(t - g[0]) > (g[1] + (0.95 if not g[2] else 0.35)) for g in side.gaps)
            if clear_: window(p, side, t, s, **k)


def roof(p, h, s, name, over=0.55):
    """Everything above the walls: comes off in one piece, seen from below as well."""
    (x0, y0), (x1, y1) = h['low'], h['high']
    tall, ridge = h['tall'], h['ridge']
    mid = Vector(((x0 + x1) / 2, (y0 + y1) / 2))
    p.part = name + 'Roof'
    p.pivots[p.part] = tuple(T(*mid, tall))
    mat, col = s['roof']
    ceiling = shade(s['room'], 0.92)
    a, b = (x1 - x0) / 2 + WALL, (y1 - y0) / 2 + WALL  # half its size
    if s.get('flat'):
        w = ridge - tall
        p.block(x0 - 0.3, y0 - 0.3, x1 + 0.3, y1 + 0.3, tall, tall + 0.3, 'Plain', s['trim'], bevel=0.08)
        p.block(x0 - 0.05, y0 - 0.05, x1 + 0.05, y1 + 0.05, tall + 0.3, tall + 0.36, 'Stone', col, bevel=0)
        for q in ((x0 - 0.16, y0 - 0.16, x1 + 0.16, y0 + 0.14), (x0 - 0.16, y1 - 0.14, x1 + 0.16, y1 + 0.16), (x0 - 0.16, y0, x0 + 0.14, y1), (x1 - 0.14, y0, x1 + 0.16, y1)):
            p.block(*q, tall + 0.28, tall + 0.28 + w * 0.55, *s['wall'], bevel=0.04)
        p.block(mid.x + a * 0.35, mid.y + b * 0.1, mid.x + a * 0.35 + 1.5, mid.y + b * 0.1 + 1.2, tall + 0.3, tall + 1.2, 'Metal', '#b9bec0', bevel=0.06)
        p.cyl(T(mid.x + a * 0.35 + 0.75, mid.y + b * 0.1 + 0.6, tall + 1.24), 0.42, 0.08, 'Metal', '#6d7376', seg=16)
        p.cyl(T(mid.x - a * 0.5, mid.y + b * 0.4, tall + 0.7), 0.16, 0.8, 'Metal', '#9aa0a2', seg=10)
        p.block(x0 + 0.17, y0 + 0.17, x1 - 0.17, y1 - 0.17, tall - 0.06, tall + 0.02, 'Plaster', ceiling, bevel=0)
        return
    # Its own axes: u along the ridge, w across.
    L, S = (a, b) if h['along'] else (b, a)
    rise = ridge - tall
    P = (lambda u, w, z: T(mid.x + u, mid.y + w, z)) if h['along'] else (lambda u, w, z: T(mid.x - w, mid.y + u, z))
    slope = math.hypot(S, rise)
    lo = tall - over * rise / S
    n = 8
    for side in (1, -1):
        v, f, uv = [], [], []
        m = 4
        for i in range(n + 1):
            for j in range(m + 1):
                u = (i / n * 2 - 1) * (L + over) * side; k = j / m
                w = -side * (S + over) * (1 - k)
                v.append(P(u, w, lo + (ridge - lo) * k + 0.2)); uv.append((u, k * (slope + over)))
        f = [(i * (m + 1) + j, (i + 1) * (m + 1) + j, (i + 1) * (m + 1) + j + 1, i * (m + 1) + j + 1) for i in range(n) for j in range(m)]
        p.mesh(v, f, mat, worn(col, 0.16, 1.4, 3), smooth=0, uvs=uv)
        e = L + over
        q = [P(-e * side, -side * (S + over), lo), P(e * side, -side * (S + over), lo), P(e * side, 0, ridge), P(-e * side, 0, ridge)]
        p.quad([q[1], q[0], q[3], q[2]], 'Wood', shade(s['trim'], 0.75))  # from below
        up = Vector((0, 0, 0.2))
        p.quad([q[0], q[1], q[1] + up, q[0] + up], 'Wood', s['trim'])
        p.quad([q[1], q[2], q[2] + up, q[1] + up], 'Wood', s['trim']); p.quad([q[3], q[0], q[0] + up, q[3] + up], 'Wood', s['trim'])
        # Bargeboards and gutters.
        d = q[2] - q[1]
        for z in (q[1], q[0]):
            c = z + d / 2 + Vector((0, 0, 0.06)); along_u = (q[1] - q[0]).normalized()
            wdir = d.normalized(); nz = along_u.cross(wdir)
            mm = Matrix((along_u, wdir, nz)).transposed().to_4x4(); mm.translation = c
            p.place = mm; p.box((0, 0, 0), (0.12, d.length + 0.1, 0.36), 'Wood', s['trim'], bevel=0.03, seg=1); p.place = Matrix.Identity(4)
        p.tube([q[0] + Vector((0, 0, 0.08)) - (q[2] - q[1]).normalized() * 0.1, q[1] + Vector((0, 0, 0.08)) - (q[2] - q[1]).normalized() * 0.1], 0.11, 'Metal', '#8c8f8f', seg=8)
        # The gable below it.
        g = [P(L * side, -S * side, tall), P(L * side, S * side, tall), P(L * side, 0, ridge)]
        p.mesh(g, [(0, 1, 2)], s['wall'][0], s['wall'][1], smooth=0, uvs=[(-S, tall), (S, tall), (0, ridge)])
        if rise > 2 and name not in ('Church',):
            c = P(L * side, 0, tall + rise * 0.36); d = (P(L * side, 0, 0) - P(0, 0, 0)).normalized(); r = d.cross(Vector((0, 0, 1)))
            mm = Matrix((-r, -d, Vector((0, 0, 1)))).transposed().to_4x4(); mm.translation = c
            p.place = mm; p.cyl((0, -0.03, 0), 0.5, 0.08, 'Wood', s['trim'], seg=20, rot=(90, 0, 0)); p.cyl((0, -0.06, 0), 0.38, 0.08, 'Glass', GLASS, seg=20, rot=(90, 0, 0))
            p.box((0, -0.12, 0), (0.06, 0.05, 0.76), 'Wood', s['trim']); p.box((0, -0.12, 0), (0.76, 0.05, 0.06), 'Wood', s['trim']); p.place = Matrix.Identity(4)
    m = round((L + over) * 2 / 0.62)
    for k in range(m):  # ridge tiles, each a bit over the next
        a, b_ = (-1 + 2 * k / m) * (L + over), (-1 + 2 * (k + 1) / m) * (L + over) + 0.05
        p.tube([P(a, 0, ridge + 0.17), P(min(b_, L + over), 0, ridge + 0.20)], [0.17, 0.205], 'Plain', shade(col, 0.72 + 0.2 * chance(k, L)), seg=9)
    for e in (-1, 1): p.ball(P(e * (L + over), 0, ridge + 0.34), 0.15, 'Plain', shade(s['trim'], 0.95), seg=9)
    lines = round((slope + over) / 0.55)
    for side in (1, -1):  # the lowest rows stand out, and here and there one has slipped
        for k in range(round((L + over) * 2 / 0.62)):
            if chance(k, L, side) > 0.24: continue
            j = 1 + int(chance(k, S, side) * (lines - 2)); t = (j + 0.5) / lines; u = (k + 0.5) * 0.62 - L - over; w = -side * (S + over) * (1 - t)
            q = P(u, w, lo + (ridge - lo) * t + 0.235); d = P(u, w * 0.9, lo + (ridge - lo) * (1 - (1 - t) * 0.9) + 0.235) - q
            if d.length > 0.01:
                d.normalize(); r = (P(1, 0, 0) - P(0, 0, 0)).normalized(); mm = Matrix((r, d, r.cross(d))).transposed().to_4x4(); mm.translation = q
                p.place = mm; p.box((0, 0, 0), (0.56, 0.5, 0.05), 'Plain', shade(col, 0.78 + 0.5 * chance(k, 3, side)), bevel=0.015, seg=1, rot=(2, 0, 7 * (chance(k, 4) - 0.5))); p.place = Matrix.Identity(4)
    # The ceiling, with beams, for whoever is inside.
    p.block(x0 + 0.17, y0 + 0.17, x1 - 0.17, y1 - 0.17, tall - 0.05, tall + 0.05, 'Boards', ceiling, bevel=0)
    for i in range(3):
        u = (i - 1) * L * 0.62
        q = [P(u - 0.14, -S + 0.3, 0), P(u + 0.14, S - 0.3, 0)]
        c = (q[0] + q[1]) / 2
        p.box((c.x, c.y, tall - 0.18), (abs(q[0].x - q[1].x), abs(q[0].y - q[1].y), 0.28), 'Wood', '#8a6440', bevel=0.03, seg=1)
    if name not in ('Church', 'Station'):
        u, w = L * (0.55 if chance(L, S) > 0.5 else -0.55), S * 0.45
        c = P(u, w, 0); top = ridge + 0.9
        p.box((c.x, c.y, (tall + 0.6 + top) / 2), (0.95, 0.8, top - tall - 0.6), 'Brick', '#a65f49', bevel=0.03, seg=1)
        p.box((c.x, c.y, top), (1.15, 1.0, 0.18), 'Stone', '#cbbfa8', bevel=0.04, seg=1)
        for k in (-0.2, 0.2): p.cyl((c.x + k, c.y, top + 0.28), 0.14, 0.42, 'Brick', '#b8674d', seg=10)


GOODS = ['#d8443a', '#3b76c4', '#f1c33c', '#5fa35a', '#e88a3c', '#8a5fb0', '#f3ead8', '#4fa7ad']


def case(p, x0, y0, x1, y1, top, wood='#a77b4c', back=None, goods='box', seed=0, open_=None):
    """Shelves full of things, against whatever wall is nearest: its long side is open to the room."""
    w, d = x1 - x0, y1 - y0
    long_x = w >= d
    L, D = (w, d) if long_x else (d, w)
    p.place = put((x0 + x1) / 2, (y0 + y1) / 2, open_)
    p.box((0, D / 2 - 0.05, top / 2), (L, 0.1, top), 'Wood', back or shade(wood, 0.7), bevel=0.02, seg=1)
    for x in (-L / 2 + 0.06, L / 2 - 0.06): p.box((x, 0, top / 2), (0.12, D, top), 'Wood', wood, bevel=0.03, seg=1)
    n = max(2, round(top / 0.95))
    for i in range(n + 1):
        z = 0.12 + (top - 0.18) * i / n
        p.box((0, 0, z), (L, D, 0.1), 'Wood', wood, bevel=0.02, seg=1)
        if i == n: break
        room, x = (top - 0.18) / n - 0.14, -L / 2 + 0.28
        k = 0
        while x < L / 2 - 0.3:
            r = chance(seed, i, k)
            c = pick(GOODS, seed, i, k, 5)
            if goods == 'bread': p.ball((x + 0.12, -D * 0.1, z + 0.16), (0.24, 0.16, 0.14), 'Card', pick(['#c98a45', '#dba55e', '#b3702f'], seed, i, k), seg=9); x += 0.52
            elif goods == 'books': hh = room * (0.6 + 0.3 * r); p.box((x, -D * 0.08, z + 0.05 + hh / 2), (0.13, D * 0.6, hh), 'Card', c, bevel=0.015, seg=1); x += 0.15 + (0.5 if r > 0.9 else 0)
            elif goods == 'post': p.box((x + 0.1, -D * 0.05, z + 0.05 + 0.08 + 0.12 * r), (0.34, D * 0.7, 0.12 + 0.24 * r), 'Card', pick(['#e9dcc0', '#c9a06a', '#f4efe2', '#b9875a'], seed, i, k), bevel=0.02, seg=1); x += 0.5
            elif goods == 'cups': p.cyl((x, -D * 0.1, z + 0.05 + 0.12), 0.1, 0.24, 'Plain', pick(['#ffffff', '#d8434a', '#a9d8d4'], seed, i, k), seg=9, r2=0.13); x += 0.34
            elif goods == 'none': break
            else:
                hh = room * (0.45 + 0.45 * r)
                if r < 0.3: p.ball((x + 0.16, -D * 0.1, z + 0.05 + 0.22), 0.22, 'Plain', c, seg=10)
                elif r < 0.5: p.cyl((x + 0.14, -D * 0.1, z + 0.05 + hh / 2), 0.17, hh, 'Plain', c, seg=10, r2=0.02)
                else: p.box((x + 0.16, -D * 0.08, z + 0.05 + hh / 2), (0.36, D * 0.55, hh), 'Card', c, bevel=0.03, seg=1)
                x += 0.52
            k += 1
    p.place = Matrix.Identity(4)


def counter(p, x0, y0, x1, y1, top, front='#a77b4c', slab='#e9dfcb', panels=True):
    w, d = x1 - x0, y1 - y0
    p.block(x0 + 0.06, y0 + 0.06, x1 - 0.06, y1 - 0.06, 0, top - 0.12, 'Wood', front, bevel=0.03)
    p.block(x0 - 0.06, y0 - 0.06, x1 + 0.06, y1 + 0.06, top - 0.14, top, 'Stone', slab, bevel=0.04)
    if panels:
        n = max(1, round(max(w, d) / 0.8))
        for i in range(n):
            t = (i + 0.5) / n
            for s in (0, 1):
                q = (x0 + w * t, (y0 + 0.05, y1 - 0.05)[s]) if w > d else ((x0 + 0.05, x1 - 0.05)[s], y0 + d * t)
                size = (w / n - 0.22, 0.05, top - 0.6) if w > d else (0.05, d / n - 0.22, top - 0.6)
                p.box(T(*q, top / 2 - 0.05), size, 'Wood', shade(front, 1.22), bevel=0.02, seg=1)


def fit(p):
    """What's built in, in the order of Town.Fittings."""
    F = [(*f['low'], *f['high'], f['top']) for f in TOWN['fittings']]
    names = [TOWN['houses'][f['in']]['name'] for f in TOWN['fittings']]
    seen = {}
    for i, (q, name) in enumerate(zip(F, names)):
        k = seen.get(name, 0); seen[name] = k + 1
        x0, y0, x1, y1, top = q
        cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
        p.part = name + 'In'
        h = TOWN['houses'][TOWN['fittings'][i]['in']]
        # It opens towards the middle of the room.
        mx, my = (h['low'][0] + h['high'][0]) / 2, (h['low'][1] + h['high'][1]) / 2
        way = ((90 if mx > cx else 270) if y1 - y0 > x1 - x0 else (0 if my > cy else 180))
        if name == 'Bakery':
            if k == 0:
                counter(p, *q, '#c98a55')
                for j in range(4): p.ball(T(x0 + 0.4 + j * 0.6, cy, top + 0.12), (0.25, 0.17, 0.15), 'Card', pick(['#c98a45', '#dba55e'], j), seg=9)
            elif k == 1:
                p.block(x0, y0, x1, y1, 0, top, 'Brick', '#b0644a', bevel=0.04)
                for j in range(2):
                    x = x0 + (x1 - x0) * (0.27 + 0.46 * j)
                    p.place = put(x, y0, 180)
                    p.slab([(a, b) for a, b in arch(0, 0.75, 1.2)], 0.06, 'Metal', '#3a3433', m=Matrix.Translation((0, 0.02, 0.7)) @ kit.turn(90, 0, 0))
                    p.slab([(a, b) for a, b in arch(0, 0.5, 0.85)], 0.05, 'Glow', '#ff8a30', m=Matrix.Translation((0, -0.05, 0.8)) @ kit.turn(90, 0, 0))
                    p.place = Matrix.Identity(4)
            else: case(p, *q, goods='bread', seed=i, open_=way)
        elif name == 'Toys': case(p, *q, wood='#f3ead8', back='#3b76c4', seed=i, open_=way)
        elif name == 'Clocks':
            p.place = put(cx, cy, way)
            for j in range(2 if k == 0 else 1):
                x = (j - 0.5) * 0.8 if k == 0 else 0
                p.box((x, 0, top / 2), (0.7, 0.6, top), 'Wood', '#7a4a2a', bevel=0.05); p.box((x, 0, top + 0.05), (0.85, 0.75, 0.16), 'Wood', '#8f5a34', bevel=0.05)
                p.cyl((x, -0.31, top - 0.5), 0.27, 0.05, 'Plain', '#fbf3dc', seg=20, rot=(90, 0, 0)); p.box((x, -0.35, top - 0.42), (0.03, 0.02, 0.18), 'Metal', '#222222'); p.box((x + 0.06, -0.35, top - 0.5), (0.14, 0.02, 0.03), 'Metal', '#222222')
                p.box((x, -0.31, top * 0.36), (0.4, 0.04, top * 0.5), 'Glass', '#2f3b3a'); p.cyl((x, -0.34, top * 0.3), 0.13, 0.04, 'Metal', '#e0b44c', seg=14, rot=(90, 0, 0))
            p.place = Matrix.Identity(4)
        elif name == 'Post': counter(p, *q, '#8f6a42') if k == 0 else case(p, *q, wood='#b98d58', goods='post', seed=i, open_=way)
        elif name == 'Cinema':
            if k == 0:
                p.block(x0, y0, x1, y1, 0, top, 'Boards', '#7a4a2f', bevel=0.04)
                p.block(x0 + 0.5, y1 - 0.12, x1 - 0.5, y1 - 0.04, top + 0.3, 4.9, 'Glow', '#c9d8e6', bevel=0)
                for sx in (x0 + 0.35, x1 - 0.35):
                    for j in range(4): p.cyl(T(sx + (j - 1.5) * 0.24, y1 - 0.3, top + 2.1), 0.15, 4.2, 'Cloth', '#b3283a', seg=8)
            else:
                n = max(1, round((x1 - x0) / 0.72))
                for j in range(n):
                    x = x0 + (x1 - x0) * (j + 0.5) / n; w = (x1 - x0) / n - 0.06
                    p.block(x - w / 2, y0 + 0.1, x + w / 2, y1, 0.3, 0.62, 'Cloth', '#c23b48', bevel=0.1); p.block(x - w / 2, y0, x + w / 2, y0 + 0.2, 0.3, top, 'Cloth', '#a92f3d', bevel=0.09)
                p.block(x0, y0 + 0.1, x1, y1 - 0.1, 0, 0.32, 'Wood', '#4a2f26', bevel=0.02)
        elif name == 'Church':
            if k == 0:
                p.block(x0, y0, x1, y1, 0, top - 0.1, 'Stone', '#e5dcc8', bevel=0.06); p.block(x0 - 0.1, y0 - 0.1, x1 + 0.1, y1 + 0.1, top - 0.12, top, 'Cloth', '#f7f2e4', bevel=0.03)
                p.block(cx - 0.05, cy - 0.05, cx + 0.05, cy + 0.05, top, top + 1.2, 'Metal', '#e0b44c', bevel=0.01); p.block(cx - 0.05, cy - 0.35, cx + 0.05, cy + 0.35, top + 0.75, top + 0.85, 'Metal', '#e0b44c', bevel=0.01)
            else:
                p.block(x0, y0, x0 + 0.42, y1, 0.55, 0.65, 'Wood', '#93653a', bevel=0.02); p.block(x1 - 0.12, y0, x1, y1, 0.0, top, 'Wood', '#8a5d34', bevel=0.02)
                for y in (y0 + 0.05, y1 - 0.05): p.block(x0, y - 0.05, x1, y + 0.05, 0, top - 0.25, 'Wood', '#7d5330', bevel=0.02)
        elif name in ('Cottage', 'Farm'):
            if k == 0:
                counter(p, *q, '#8fb0a0' if name == 'Cottage' else '#c9a45e', '#f1e9d8')
                p.block(x0 + 0.25, y0 + 0.12, x0 + 1.1, y1 - 0.12, top, top + 0.03, 'Metal', '#33363a', bevel=0.01)
                for a in (0.45, 0.9): p.cyl(T(x0 + a, cy, top + 0.18), 0.17, 0.3, 'Metal', '#c0564a', seg=12, bevel=0.02)
                p.block(x1 - 1.0, y0 + 0.15, x1 - 0.3, y1 - 0.15, top - 0.02, top + 0.02, 'Metal', '#aab4b8', bevel=0.01)
            else: case(p, *q, wood='#c9a877', goods='cups', seed=i, open_=way)
        elif name == 'Fire':
            p.block(*q[:4], 0, top, 'Metal', '#b9332b', bevel=0.03)
            n = max(1, round(max(x1 - x0, y1 - y0) / 0.7))
            p.place = put(cx, cy, way); L, D = max(x1 - x0, y1 - y0), min(x1 - x0, y1 - y0)
            for j in range(n):
                x = (j + 0.5) / n * L - L / 2
                p.box((x, -D / 2 - 0.01, top / 2), (L / n - 0.08, 0.05, top - 0.2), 'Metal', '#d2453b', bevel=0.02, seg=1); p.box((x + 0.18, -D / 2 - 0.06, top * 0.5), (0.05, 0.05, 0.22), 'Metal', '#e8e2d4')
                p.ball((x, -0.02, top + 0.16), (0.24, 0.28, 0.17), 'Plain', '#f1c33c', seg=10)
            p.place = Matrix.Identity(4)
        elif name == 'Diner':
            if k == 0:
                counter(p, x0, y0, x1, y1, top, '#d8434a', '#f3f5f4', False)
                for j in range(6): p.cyl(T(x0 + 0.5 + j * 0.85, y1 + 0.55, 0.95), 0.27, 0.16, 'Plain', '#d8434a', seg=14, bevel=0.04); p.cyl(T(x0 + 0.5 + j * 0.85, y1 + 0.55, 0.45), 0.06, 0.9, 'Metal', '#c9ced0', seg=8)
                for j in range(3): p.cyl(T(x0 + 1 + j * 1.6, cy, top + 0.13), 0.1, 0.26, 'Plain', ('#d8434a', '#f1c33c', '#ffffff')[j], seg=8)
            else: case(p, *q, wood='#dfe5e5', goods='cups', seed=i, open_=way)
        elif name == 'Hall':
            if k == 0: counter(p, *q, '#7a4a2a', '#8f5a34'); p.block(cx - 0.3, cy - 0.5, cx + 0.3, cy + 0.4, top, top + 0.03, 'Card', '#ffffff', bevel=0)
            else: case(p, *q, wood='#7a4a2a', goods='books', seed=i, open_=way)
        elif name == 'School':
            if k == 0:
                p.block(x0, y0 + 0.1, x1, y1, 1.0, top, 'Wood', '#b98a56', bevel=0.03); p.block(x0 + 0.12, y1 - 0.05, x1 - 0.12, y1 + 0.02, 1.12, top - 0.12, 'Plain', '#2f5a48', bevel=0)
                p.text('2 + 2 = 5', T(cx, y1 + 0.03, 2.1), 0.5, 'Plain', '#f7f7f0', deep=0.005, fine=1, rot=(90, 0, 0))
                for x in (x0 + 0.1, x1 - 0.1): p.block(x - 0.06, y0 + 0.1, x + 0.06, y1, 0, 1.0, 'Wood', '#9d7448', bevel=0.02)
            else: case(p, *q, goods='books', seed=i, open_=way)
        elif name == 'Station':
            if k == 0:
                counter(p, x0, y0, x1, y1, 1.5, '#5f8494')
                p.block(x0, cy - 0.04, x1, cy + 0.04, 1.5, top, 'Glass', '#bcd6dc', bevel=0)
                for x in np.linspace(x0, x1, 5): p.block(x - 0.05, cy - 0.07, x + 0.05, cy + 0.07, 1.5, top, 'Wood', '#fdf5e2', bevel=0.01)
            else:
                p.block(x0, y0, x1, y1, 0.55, 0.68, 'Wood', '#a9703c', bevel=0.02); p.block(x1 - 0.1, y0, x1, y1, 0.6, top, 'Wood', '#a9703c', bevel=0.02)
                for y in (y0 + 0.1, y1 - 0.1): p.block(x0 + 0.05, y - 0.06, x1, y + 0.06, 0, 0.6, 'Metal', '#3a3a3c', bevel=0.02)
        elif name == 'Barber':
            if k == 1:
                counter(p, x0, y0, x1, y1, 1.2, '#eef2f3', '#ffffff')
                p.block(x1 - 0.12, y0, x1 - 0.04, y1, 1.35, top + 1.0, 'Metal', '#dfe9ee', bevel=0.02, gloss=0.98)
            else:
                counter(p, x0, y0, x1, y1, 1.2, '#3f6fae', '#ffffff')
                s_ = y0 if k == 2 else y1
                p.block(x0 + 0.1, s_ - 0.05, x1 - 0.1, s_ + 0.05, 1.4, top + 0.8, 'Metal', '#dfe9ee', bevel=0.02, gloss=0.98)


def lamp_in(p, h):
    """What lights the room: hangs from the ceiling, so it goes with the roof."""
    x, y = (h['low'][0] + h['high'][0]) / 2, (h['low'][1] + h['high'][1]) / 2
    p.cyl(T(x, y, h['tall'] - 0.35), 0.03, 0.7, 'Metal', '#3a3a3c', seg=6)
    p.cyl(T(x, y, h['tall'] - 0.75), 0.5, 0.3, 'Metal', '#e8e2d4', r2=0.12, seg=16)
    p.ball(T(x, y, h['tall'] - 0.92), 0.2, 'Glow', '#ffe2a8', seg=10)


def houses(only=None):
    out = []
    for i, h in enumerate(TOWN['houses']):
        name = h['name']
        if h['fixed'] or only and name not in only: continue
        s = STYLES[name]
        p = Piece(name)
        p.part = name
        sides = walls(p, h, s)
        south, east, north, west = sides
        by = {q.face: q for q in sides}
        for q in sides:
            for t, half, hole, g in q.gaps:
                if not hole: door(p, q, t, half, s, leaf=half < 1.7)
        front = next(q for q in sides if any(g[3] == 0 for g in q.gaps))
        ft = next(g for g in front.gaps if g[3] == 0)
        kind = dict(Bakery=dict(box=True), Toys=dict(), Clocks=dict(wide=1.0), Post=dict(), Cinema=dict(z0=2.6, z1=4.6, wide=0.9), Church=dict(round_=True, wide=1.1, z0=1.5, z1=4.0), Cottage=dict(box=True, shutters=True, wide=1.0),
                    Fire=dict(z0=1.8, z1=3.4), Diner=dict(wide=1.9, z0=1.1, z1=2.9), Hall=dict(wide=1.1, z0=1.4, z1=4.2, round_=True), School=dict(z0=1.3, z1=3.5), Farm=dict(shutters=True, wide=1.0), Station=dict(), Barber=dict())[name]
        auto_windows(p, h, s, sides, **kind)
        if 'sign' in s:
            words, back, ink = s['sign']
            if name == 'Fire': sign(p, front, ft[0], door_high(ft[1]) + 0.62, words, back, ink, 0.55)
            elif name == 'Clocks': sign(p, front, 3.5, 4.6, words, back, ink, 0.6)
            elif name in ('Cinema', 'Diner'): pass
            else: sign(p, front, ft[0] + (0.6 if ft[0] < front.long / 2 else -0.6) * (len(words) > 6), door_high(ft[1]) + 0.78, words, back, ink, 0.62)
        if 'awning' in s:
            ts = [side_t for side_t in np.linspace(1.6, front.long - 1.6, max(2, int(front.long / 2.6))) if abs(side_t - ft[0]) > ft[1] + 1.0]
            for t in ts: awning(p, front, t, 2.0, 3.55, s['awning'], 1.0)
        special(p, name, h, s, by, front, ft)
        fit_part = p.part
        roof(p, h, s, name)
        lamp_in(p, h)
        special_roof(p, name, h, s, by)
        p.part = fit_part
        out.append(p)
    return out


def special(p, name, h, s, by, front, ft):
    if name == 'Clocks':  # a clock on its street side
        q = by[180]
        for side, t in ((q, q.long / 2),):
            p.place = side.frame(t); clock_face(p, 0, 4.6, 0.85); p.place = Matrix.Identity(4)
    if name == 'Barber':
        p.place = front.frame(ft[0] - 1.6, 0, 0.2)
        p.cyl((0, 0, 1.75), 0.2, 1.5, 'Plain', '#ffffff', seg=14)
        for k in range(3): p.tube([(math.cos(a) * 0.205, math.sin(a) * 0.205, 1.05 + 0.105 * (a - k * 2.09)) for a in np.linspace(k * 2.09, k * 2.09 + 13.3, 30)], 0.045, 'Plain', ('#d8443a', '#3f6fae', '#d8443a')[k], seg=5)
        for z in (0.95, 2.55): p.ball((0, 0, z), (0.27, 0.27, 0.16), 'Metal', '#e0b44c', seg=12)
        p.place = Matrix.Identity(4)
    if name == 'Cinema':
        p.place = front.frame(ft[0])
        p.box((0, -1.0, 4.1), (6.4, 1.7, 0.9), 'Plain', '#c9313a', bevel=0.1); p.box((0, -1.0, 4.1), (6.1, 1.74, 0.66), 'Glow', '#ffe9b0', bevel=0.02)
        p.text('ANT MAN WALKS', (0, -1.9, 4.1), 0.5, 'Plain', '#26201c', deep=0.02, fine=1)
        for k in range(17):
            for z in (3.62, 4.58): p.ball(((k / 16 - 0.5) * 6.2, -1.87, z), 0.07, 'Glow', '#ffd98a', seg=6)
        for k in range(8):
            for z in (3.62, 4.58):
                for x in (-3.22, 3.22): p.ball((x, -0.25 - k * 0.2, z), 0.07, 'Glow', '#ffd98a', seg=6)
        p.box((0, -0.2, 5.9), (1.1, 0.5, 3.0), 'Plain', '#c9313a', bevel=0.08)
        for k, c in enumerate('CINEMA'): p.text(c, (0, -0.5, 7.1 - k * 0.47), 0.46, 'Glow', '#ffe9a8', deep=0.03, fine=1)
        for x in (-2.35, 2.35): p.box((x, -WALL - 0.05, 1.7), (1.3, 0.1, 1.9), 'Metal', '#e0b44c', bevel=0.03); p.box((x, -WALL - 0.09, 1.7), (1.1, 0.08, 1.7), 'Card', ('#2d4f7c', '#d8883c')[x > 0]); p.ball((x, -WALL - 0.14, 1.9), (0.3, 0.03, 0.42), 'Card', ('#f1c33c', '#7a2f2a')[x > 0], seg=12)
        p.place = Matrix.Identity(4)
    if name == 'Church':
        q = by[90]
        p.place = q.frame(q.long / 2)
        p.box((0, -WALL - 0.08, 3.6), (0.8, 0.2, 0.2), 'Wood', '#d9cfbb', bevel=0.04)
        p.place = Matrix.Identity(4)
    if name == 'Fire':
        p.place = front.frame(ft[0])
        for x in (-2.35, 2.35): p.box((x, -0.35, 3.3), (0.26, 0.4, 0.4), 'Metal', '#3a3433', bevel=0.05); p.ball((x, -0.42, 3.1), 0.17, 'Glow', '#ff5a3c', seg=10)
        p.box((0, 0.22, 3.75), (3.5, 0.12, 0.6), 'Plain', '#f4ead6', bevel=0.04)
        p.place = Matrix.Identity(4)
    if name == 'Diner':
        for side in by.values():
            p.place = side.frame(side.long / 2)
            for z in (3.25, 3.5): p.box((0, -WALL - 0.03, z), (side.long + 0.4, 0.07, 0.12), 'Metal', '#d5dadb', bevel=0.02, seg=1)
        p.place = Matrix.Identity(4)
    if name == 'Hall':
        p.place = front.frame(ft[0])
        for x in (-2.2, -1.45, 1.45, 2.2):
            p.lathe([(0.3, 0), (0.3, 0.2), (0.22, 0.28), (0.2, 3.7), (0.28, 3.8), (0.3, 4.0)], 'Stone', '#fbf4e2', c=(x, -0.85, 0), seg=14)
        p.box((0, -0.7, 4.15), (5.4, 1.3, 0.35), 'Stone', '#fbf4e2', bevel=0.05)
        p.mesh([(-2.7, -1.35, 4.32), (2.7, -1.35, 4.32), (0, -1.35, 5.5), (-2.7, -0.1, 4.32), (2.7, -0.1, 4.32), (0, -0.1, 5.5)], [(0, 1, 2), (1, 4, 5, 2), (3, 0, 2, 5)], 'Stone', '#e2d3b2', smooth=0)
        p.place = Matrix.Identity(4)
    if name == 'Station':
        q = by[180]
        p.place = q.frame(q.long / 2)
        n = 18
        for i in range(n):
            x0, x1 = (i / n - 0.5) * 9.0, ((i + 1) / n - 0.5) * 9.0
            c = ('#fdf5e2', '#c0564a')[i % 2]
            p.quad([(x0, -1.75, 3.45), (x1, -1.75, 3.45), (x1, -0.15, 3.95), (x0, -0.15, 3.95)], 'Boards', c); p.quad([(x1, -1.75, 3.4), (x0, -1.75, 3.4), (x0, -0.15, 3.9), (x1, -0.15, 3.9)], 'Wood', '#d9c7a0')
            p.box(((x0 + x1) / 2, -1.77, 3.32), (x1 - x0 - 0.04, 0.05, 0.34), 'Wood', '#fdf5e2', bevel=0.02, seg=1)
        p.place = Matrix.Identity(4)
    if name in ('Cottage', 'Farm'):
        p.place = front.frame(ft[0])
        p.box((0, -0.7, 3.3), (2.8, 1.4, 0.12), 'Wood', s['trim'], bevel=0.03, rot=(12, 0, 0))
        for x in (-1.25, 1.25): p.tube([(x, -WALL, 2.3), (x, -1.1, 3.1)], 0.07, 'Wood', s['trim'], seg=6)
        p.place = Matrix.Identity(4)


def clock_face(p, x, z, r):
    p.cyl((x, -WALL - 0.08, z), r + 0.12, 0.2, 'Metal', '#c9a24a', seg=28, rot=(90, 0, 0), bevel=0.04)
    p.cyl((x, -WALL - 0.17, z), r, 0.06, 'Plain', '#fdf7e6', seg=28, rot=(90, 0, 0))
    for k in range(12):
        a = k * math.pi / 6
        p.box((x + math.sin(a) * r * 0.82, -WALL - 0.21, z + math.cos(a) * r * 0.82), (0.05, 0.02, 0.16 if k % 3 == 0 else 0.09), 'Metal', '#26201c', rot=(0, math.degrees(a), 0))
    for a, l in ((305, 0.5), (60, 0.75)):
        q = math.radians(a)
        p.box((x + math.sin(q) * r * l / 2, -WALL - 0.23, z + math.cos(q) * r * l / 2), (0.06, 0.02, r * l), 'Metal', '#26201c', rot=(0, a, 0))


def special_roof(p, name, h, s, by):
    (x0, y0), (x1, y1) = h['low'], h['high']
    mx, my, tall, ridge = (x0 + x1) / 2, (y0 + y1) / 2, h['tall'], h['ridge']
    if name == 'Church':
        x = x1 - 1.5
        p.block(x - 1.3, my - 1.3, x + 1.3, my + 1.3, tall + 0.5, ridge + 2.6, *s['wall'], bevel=0.05)
        p.block(x - 1.5, my - 1.5, x + 1.5, my + 1.5, ridge + 2.55, ridge + 2.8, 'Wood', s['trim'], bevel=0.05)
        for f, (dx, dy) in ((0, (0, 1)), (90, (1, 0)), (180, (0, -1)), (270, (-1, 0))):
            p.place = put(x + dx * (1.3 - WALL), my + dy * (1.3 - WALL), f, ridge + 0.6)
            p.mesh([(a, -WALL - 0.02, b) for a, b in arch(0, 0.45, 1.6)], [tuple(range(11))], 'Plain', '#4a4f5a', smooth=0)
            for z in np.arange(0.2, 1.4, 0.24): p.box((0, -WALL - 0.05, z), (0.84, 0.08, 0.06), 'Wood', '#e8e2d4', rot=(25, 0, 0))
            p.place = Matrix.Identity(4)
        p.cyl(T(x, my, ridge + 4.6), 2.0, 3.7, *s['roof'], r2=0.05, seg=4, rot=(0, 0, 45), smooth=1)
        p.cyl(T(x, my, ridge + 6.9), 0.05, 1.3, 'Metal', '#e0b44c', seg=8); p.box(T(x, my, ridge + 7.1), (0.1, 0.65, 0.1), 'Metal', '#e0b44c')
    if name == 'Hall':
        p.block(mx - 1.2, my - 1.2, mx + 1.2, my + 1.2, ridge - 0.7, ridge + 1.9, *s['wall'], bevel=0.05)
        p.block(mx - 1.4, my - 1.4, mx + 1.4, my + 1.4, ridge + 1.85, ridge + 2.1, 'Stone', s['trim'], bevel=0.05)
        for f, (dx, dy) in ((0, (0, 1)), (90, (1, 0)), (180, (0, -1)), (270, (-1, 0))):
            p.place = put(mx + dx * (1.2 - WALL), my + dy * (1.2 - WALL), f, ridge + 0.75); clock_face(p, 0, 0, 0.72); p.place = Matrix.Identity(4)
        p.lathe([(1.35, 0), (1.3, 0.5), (1.0, 1.1), (0.5, 1.5), (0.25, 1.6), (0.22, 2.1), (0.0, 2.4)], *s['roof'], c=T(mx, my, ridge + 2.1), seg=20)
        p.cyl(T(mx, my, ridge + 5.1), 0.04, 1.6, 'Metal', '#e8e2d4', seg=6)
        p.mesh([T(mx, my, ridge + 5.85), T(mx + 1.1, my + 0.1, ridge + 5.75), T(mx + 1.05, my - 0.1, ridge + 5.2), T(mx, my, ridge + 5.2)], [(0, 1, 2, 3), (3, 2, 1, 0)], 'Cloth', '#3f6fae')
    if name == 'School':
        y = y1 - 1.6
        for dx in (-0.6, 0.6):
            for dy in (-0.6, 0.6): p.block(mx + dx - 0.1, y + dy - 0.1, mx + dx + 0.1, y + dy + 0.1, ridge - 0.6, ridge + 1.6, 'Wood', s['trim'], bevel=0.02)
        p.cyl(T(mx, y, ridge + 2.0), 1.35, 1.0, *s['roof'], r2=0.03, seg=4, rot=(0, 0, 45), smooth=1)
        p.lathe([(0.42, 0), (0.36, 0.12), (0.27, 0.45), (0.16, 0.6), (0.0, 0.64)], 'Metal', '#e0b44c', c=T(mx, y, ridge + 0.7), seg=16)
    if name == 'Fire':
        x, y = x0 + 1.7, y0 + 1.7
        p.block(x - 0.95, y - 0.95, x + 0.95, y + 0.95, tall + 0.2, ridge + 2.2, *s['wall'], bevel=0.04)
        p.cyl(T(x, y, ridge + 2.8), 1.75, 1.2, *s['roof'], r2=0.03, seg=4, rot=(0, 0, 45), smooth=1)
        for f, (dx, dy) in ((0, (0, 1)), (90, (1, 0)), (180, (0, -1)), (270, (-1, 0))): p.place = put(x + dx * (0.95 - WALL), y + dy * (0.95 - WALL), f, ridge); p.box((0, -WALL - 0.02, 1.1), (0.7, 0.08, 1.3), 'Plain', '#2b2527', bevel=0.02); p.place = Matrix.Identity(4)
    if name == 'Diner':
        q = by[180]  # seen from the street in the north and from the giant's side alike
        for side in (by[0],):
            p.place = side.frame(side.long / 2, tall)
            for x in (-2.2, 2.2): p.cyl((x, 0.6, 0.9), 0.07, 1.6, 'Metal', '#8c9294', seg=8)
            p.box((0, 0.6, 1.75), (6.0, 0.35, 1.6), 'Plain', '#d8434a', bevel=0.15, seg=3)
            p.text('DINER', (0, 0.4, 1.75), 1.35, 'Glow', '#fff0c4', deep=0.04, fine=1); p.text('DINER', (0, 0.8, 1.75), 1.35, 'Glow', '#fff0c4', deep=0.04, fine=1, rot=(90, 0, 180))
            p.place = Matrix.Identity(4)
    if name == 'Cottage':
        p.tube([T(mx + 2.4, my + 0.5, ridge - 0.2), T(mx + 2.4, my + 0.5, ridge + 1.0)], 0.05, 'Metal', '#3a3a3c', seg=6)
        p.box(T(mx + 2.4, my + 0.5, ridge + 1.0), (0.7, 0.05, 0.3), 'Metal', '#3a3a3c', bevel=0.02)


def build(only=None):
    """All of it, with its light."""
    hs = houses(only)
    inner = Piece('Fittings')
    fit(inner)
    if only: inner.bins = {k: v for k, v in inner.bins.items() if k[0][:-2] in only}
    g, r, rm, hl, fo = ground(), railway(), rim(), hill(), fountain()
    bare = []  # the walls without roofs, so that the rooms are not in the dark by themselves
    for h in hs:
        q = Piece('bare'); q.bins = {k: v for k, v in h.bins.items() if not k[0].endswith('Roof')}; bare.append(q)
    for h in hs: h.bake(rays=14, reach=1.6, strong=0.8, floor=0.25)
    inner.bake(rays=14, reach=1.2, strong=0.8, floor=0.3)
    g.bake((*bare, hl, fo), rays=18, reach=2.6, strong=0.85, floor=0.25)
    r.bake((hl,), rays=10, reach=1.5, strong=0.7); hl.bake(rays=18, reach=2.2, strong=0.85, floor=0.15); fo.bake(rays=14, reach=0.8)
    return [g, r, rm, hl, fo, inner] + hs
