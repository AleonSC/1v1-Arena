"""Where it takes place: a gorge full of rock pillars standing in the morning mist, a deck on two of them, and the rope between.

The rope runs along y here, with its middle at (0, 0, 0). WireView.cs knows where the river is.
"""
from base import *
from kit import Model

LENGTH, RIVER = 13.0, -30.0  # Rules.Length; how far down the water is
ROCK, WARM, PALE, DARK = '#8d8577', '#a98d70', '#b9b2a2', '#5b5a55'
LEAF, FRESH, DEEP, MOSS = '#5c8a42', '#9dba55', '#2f5a3c', '#66813f'
OAK, PLANK, LIGHT = '#6b4a30', '#96704a', '#b98f60'


# ---------------------------------------------------------------- noise, the same every time

def grid_noise(seed, size=64):
    return np.random.RandomState(seed).rand(size, size, size)


def noise(p, g):
    """Smooth noise in space. p: n x 3."""
    s = g.shape[0]
    i = np.floor(p).astype(int); f = p - i; f = f * f * (3 - 2 * f)
    out = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                w = (f[:, 0] if dx else 1 - f[:, 0]) * (f[:, 1] if dy else 1 - f[:, 1]) * (f[:, 2] if dz else 1 - f[:, 2])
                out = out + w * g[(i[:, 0] + dx) % s, (i[:, 1] + dy) % s, (i[:, 2] + dz) % s]
    return out


def rough(p, g, parts=4):
    t, a, total = 0, 1.0, 0
    for k in range(parts):
        t = t + a * noise(p * 2.03 ** k + 11.3 * k, g); total += a; a *= 0.5
    return t / total


G = grid_noise(11)


# ---------------------------------------------------------------- rock

def pillar(m, x, y, top, radius, seed, rows=60, cols=48, low=RIVER - 3, tone=0.0, flat=0.0, part=None, lean=(0, 0), wide=1.0):
    """A pillar of sandstone: split from top to bottom by cracks, stacked in beds that stick out by turns, green on every ledge.
    flat: how much of the top is level, for a deck to stand on."""
    rnd = np.random.RandomState(seed)
    high = top - low
    turn = rnd.uniform(0, 6.28)
    # More rows where it's looked at: the upper half.
    t = np.linspace(0, 1, rows) ** 0.8
    zs = low + high * t
    ang = np.linspace(0, 2 * math.pi, cols, endpoint=False)
    A, Z = np.meshgrid(ang, zs)
    ca, sa = np.cos(A), np.sin(A)
    q = np.stack([ca.ravel() * 1.6 + seed, sa.ravel() * 1.6, Z.ravel() * 0.035], 1)
    big = rough(q, G, 2).reshape(A.shape) - 0.5
    # It is split into slabs from top to bottom: each stands out more or less, and some have lost their upper part.
    n = rnd.randint(6, 9) if cols > 40 else 5
    cuts = np.sort((np.arange(n) + rnd.uniform(-0.32, 0.32, n)) * 6.283 / n)
    wander = 0.10 * np.sin(Z * 0.21 + seed) + 0.035 * np.sin(Z * 0.9 + seed * 2)
    B = (A - wander) % 6.283
    slab = np.searchsorted(cuts, B.ravel()).reshape(A.shape) % n
    out, tall = rnd.uniform(-0.13, 0.13, n), rnd.uniform(0.62, 1.25, n)
    if flat: tall = np.maximum(tall, rnd.uniform(0.86, 1.2, n))
    gap = np.min([np.abs((B - c + math.pi) % 6.283 - math.pi) for c in cuts], 0)
    crack = 0.17 * np.exp(-(gap / max(0.05, 5.5 / cols)) ** 2)
    U = (Z - low) / high
    broken = rough(np.stack([ca.ravel() * 3 + seed, sa.ravel() * 3, Z.ravel() * 0 + seed], 1), G, 2).reshape(A.shape) * 0.07
    crack = crack - out[slab] + np.where(U > tall[slab] + broken, 0.24, 0) + np.where(U > tall[(slab + 1) % n] * 0.72 + broken, 0.07, 0)
    # Beds of harder and softer stone, each with a groove under it.
    beds = np.zeros_like(Z)
    z = low
    while z < top:
        h = rnd.uniform(0.5, 2.6) * (0.6 + radius * 0.12); o = rnd.uniform(-0.06, 0.07)
        k = np.clip((Z - z) / h, 0, 1)
        beds += np.where((Z >= z) & (Z < z + h), o - 0.10 * np.exp(-((k - 0.04) / 0.09) ** 2), 0)
        z += h
    fine = rough(np.stack([ca.ravel() * radius * 1.3 + seed * 3, sa.ravel() * radius * 1.3, Z.ravel() * 0.55], 1), G, 3).reshape(A.shape) - 0.5
    u = (Z - low) / high
    shape = 0.82 + 0.26 * np.sin(u * 3.0 + rnd.uniform(-0.6, 0.6)) + rnd.uniform(-0.05, 0.12) * u + 0.55 * np.clip(0.13 - u, 0, 1) / 0.13
    shoulder = np.clip((1 - u) * high / (radius * 0.55), 0, 1)
    cap = np.sqrt(np.clip(1 - (1 - shoulder) ** 2, 0, 1)) if not flat else np.clip(0.72 + 0.28 * shoulder ** 0.5, 0, 1)
    R = radius * shape * (1 + 0.36 * big - crack * (0.3 + 0.7 * shoulder) + beds + 0.24 * fine) * cap
    X = x + (ca * math.cos(turn) - sa * math.sin(turn)) * R * wide + lean[0] * u ** 2 * high
    Y = y + (ca * math.sin(turn) + sa * math.cos(turn)) * R / wide + lean[1] * u ** 2 * high
    bm = bmesh.new()
    V = [[bm.verts.new((X[i, j], Y[i, j], Z[i, j])) for j in range(cols)] for i in range(rows)]
    for i in range(rows - 1):
        for j in range(cols):
            bm.faces.new((V[i][j], V[i][(j + 1) % cols], V[i + 1][(j + 1) % cols], V[i + 1][j]))
    mid = bm.verts.new((X[-1].mean(), Y[-1].mean(), top + (0.0 if flat else radius * 0.04)))
    for j in range(cols): bm.faces.new((V[-1][j], V[-1][(j + 1) % cols], mid))
    bm.normal_update()
    was, m.part = m.part, part or m.part
    base = len(m.bins.get((m.part, 'Rock'), {'c': []})['c'])
    order = [(l.vert.co.copy(), l.vert.normal.copy()) for f in bm.faces for l in f.loops]
    m.add(bm, 'Rock', ROCK, smooth=38)
    b = m.bins[(m.part, 'Rock')]
    P = np.array([o[0] for o in order]); N = np.array([o[1] for o in order])
    a = rough(P * (0.16, 0.16, 0.5) + seed, G, 3); c = rough(P * 0.75 + 5, G, 3); streak = rough(P * (1.1, 1.1, 0.07) + 9, G, 2)
    level = np.floor(P[:, 2] * 1.3 + 2.2 * c)
    bed = np.random.RandomState(seed + 5).rand(512)[(level.astype(int)) % 512]
    col = np.array(mix(ROCK, WARM, 0.5 + tone))[None] * 1.0
    col = np.repeat(col, len(P), 0)
    col += (np.array(kit.rgb(PALE)) - col) * np.clip((a - 0.45) * 3, 0, 0.8)[:, None]
    col *= (0.86 + 0.24 * bed)[:, None]
    col += (np.array(kit.rgb(DARK)) - col) * np.clip((streak - 0.52) * 4.5, 0, 0.75)[:, None]
    green = np.clip((N[:, 2] - 0.30 + 0.5 * (c - 0.5)) * 3.2, 0, 1) + np.clip((c - 0.60) * 4, 0, 0.6) * np.clip(1.2 - np.abs(N[:, 2]), 0, 1) * 0.8
    green = np.clip(green, 0, 1)
    g = np.array(kit.rgb(MOSS)) + (np.array(kit.rgb(LEAF)) - np.array(kit.rgb(MOSS))) * rough(P * 1.7, G, 2)[:, None]
    col += (g - col) * green[:, None]
    wet = np.clip((P[:, 2] - RIVER) / 3.0, 0.35, 1)
    col *= wet[:, None]
    for i, v in enumerate(col): b['c'][base + i] = (*np.clip(v, 0, 1), 1.0)
    m.part = was
    return X, Y, Z


def ledges(X, Y, Z, rnd, count, above):
    """Places on a pillar where something would grow: they face up, or stick out."""
    out = []
    rows, cols = X.shape
    cx, cy = X.mean(), Y.mean()
    R = np.hypot(X - cx, Y - cy)
    for _ in range(count * 30):
        i, j = rnd.randint(3, rows - 2), rnd.randint(0, cols)
        if Z[i, j] < above: continue
        if R[i, j] > R[min(i + 3, rows - 1), j] * 1.035 or rnd.rand() < 0.08:
            d = Vector((X[i, j] - cx, Y[i, j] - cy, 0)).normalized()
            out.append((Vector((X[i, j], Y[i, j], Z[i, j])), d))
            if len(out) >= count: break
    return out


# ---------------------------------------------------------------- what grows on it

def tuft(verts, faces, cols, c, r, rnd, up=0.35, blades=5, tone=0.5, wide=0.4, plain=False):
    """A spray of thin leaves round a point."""
    turn = rnd.uniform(0, 6.28)
    for k in range(blades):
        a = turn + 6.283 * k / blades + rnd.uniform(-0.3, 0.3)
        d = Vector((math.cos(a), math.sin(a), rnd.uniform(0.0, 1.3) * up + 0.1)).normalized()
        s = d.cross(Vector((0, 0, 1))).normalized() * r * wide * 0.5
        tip = c + d * r * rnd.uniform(0.8, 1.2)
        mid = c + d * r * 0.45
        n = len(verts)
        low = mix(DEEP, LEAF, tone * 0.7); high = mix(LEAF, FRESH, tone * 0.85 + rnd.uniform(-0.15, 0.25))
        if plain:
            verts += [c - s * 0.8, tip, c + s * 0.8]
            faces.append((n, n + 1, n + 2)); cols += [low, high, low]
            continue
        verts += [c, mid - s, tip, mid + s]
        faces.append((n, n + 1, n + 2, n + 3))
        cols += [low, mix(low, high, 0.6), high, mix(low, high, 0.6)]


def leaves(m, verts, faces, cols, part=None):
    if not faces: return
    bm = bmesh.new()
    vs = [bm.verts.new(v) for v in verts]
    for f in faces: bm.faces.new([vs[i] for i in f])
    was, m.part = m.part, part or m.part
    base = len(m.bins.get((m.part, 'Leaf'), {'c': []})['c'])
    m.add(bm, 'Leaf', LEAF, smooth=0)
    b = m.bins[(m.part, 'Leaf')]
    i = base
    for f in faces:
        for j in f:
            b['c'][i] = (*cols[j], 1.0); i += 1
    m.part = was


def pad(verts, faces, cols, c, r, rnd, tufts, size, tone=0.5, flat=0.3, plain=False):
    """One of the flat clouds of needles that make a pine."""
    for _ in range(tufts):
        a, q = rnd.uniform(0, 6.283), math.sqrt(rnd.rand())
        h = rnd.uniform(-0.35, 1.0) * (1 - q * 0.7)
        p = c + Vector((math.cos(a) * q * r, math.sin(a) * q * r, h * r * flat))
        tuft(verts, faces, cols, p, size * rnd.uniform(0.8, 1.25), rnd, up=0.55, blades=4 if plain else 5, tone=np.clip(tone + 0.42 * h + rnd.uniform(-0.12, 0.12), 0, 1), wide=0.75 if plain else 0.4, plain=plain)


def pine(m, foot, high, lean, rnd, detail=1.0, part=None):
    """A pine that has stood in the wind for a long time: a crooked trunk, and its needles in level clouds."""
    foot, lean = Vector(foot), Vector(lean)
    pts, p = [foot - Vector((0, 0, 0.25)) - lean * 0.1], foot.copy()
    n = 6
    for i in range(n + 1):
        t = i / n
        p = foot + lean * high * (t ** 1.2) * 0.75 + Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), 0)) * high * 0.045 * (0 < i) + Vector((0, 0, high * t * (1 - 0.18 * t)))
        pts.append(p)
    r = high * 0.042
    close = detail > 0.6
    was, m.part = m.part, part or m.part
    m.tube(pts if close else pts[::2] + [pts[-1]], [r * 1.5] + [r * (1.15 - 0.85 * i / n) for i in range(n + 1)] if close else r, 'Wood', '#5a4032', seg=8 if close else 4, smooth_path=3 if close else 0)
    verts, faces, cols = [], [], []
    count, size = (9, 0.08) if close else (5, 0.17)
    for k in range(count):
        t = 0.42 + 0.58 * (k + 0.5) / count
        i = min(len(pts) - 2, 1 + int(t * n)); b = pts[i].lerp(pts[i + 1], (t * n) % 1)
        a = k * 2.4 + rnd.uniform(-0.5, 0.5)
        out = Vector((math.cos(a), math.sin(a), 0)) * high * (0.36 * (1.25 - t) + 0.08) + lean * high * 0.12
        c = b + out + Vector((0, 0, high * rnd.uniform(0.0, 0.05)))
        if close: m.tube([b, b + out * 0.5 + Vector((0, 0, high * 0.01)), c], [r * 0.42, r * 0.3, r * 0.14], 'Wood', '#5a4032', seg=5, smooth_path=2)
        pad(verts, faces, cols, c, high * (0.235 - 0.1 * (t - 0.42)), rnd, int(44 * detail), high * size, 0.42, plain=not close)
    pad(verts, faces, cols, pts[-1] + Vector((0, 0, high * 0.02)), high * 0.17, rnd, int(38 * detail), high * size, 0.55, plain=not close)
    leaves(m, verts, faces, cols)
    m.part = was


def bushes(m, spots, rnd, size, tufts=12, part=None, plain=False):
    verts, faces, cols = [], [], []
    for p, d in spots:
        r = size * rnd.uniform(0.5, 1.3)
        pad(verts, faces, cols, p + Vector((0, 0, r * 0.12)) - d * r * 0.15, r, rnd, tufts, r * 0.62, tone=rnd.uniform(0.25, 0.7), flat=0.5, plain=plain)
    leaves(m, verts, faces, cols, part)


# ---------------------------------------------------------------- the whole of it

EDGE = LENGTH / 2 + 0.05  # where the rope leaves the deck
# x, y, top, radius, detail: the pillars that stand near enough to be looked at. Unity's x is -x.
NEAR = [(-10.5, 4.5, 2.2, 2.2), (12, -4.5, 6.0, 2.7), (-15.5, -8.5, 8.5, 3.0), (12.5, 9.5, -1.5, 2.4), (-23, 4, 12, 3.4), (22, 5, 11, 3.3), (-15.5, 21, 9, 3.0), (17, -20, 9.5, 3.0)]


def Gorge():
    m = Model('Gorge')
    rnd = np.random.RandomState(2)
    m.part = 'Near'
    for s, seed in ((-1, 21), (1, 22)):  # the two that carry the decks
        X, Y, Z = pillar(m, 0.15 * s, s * (EDGE + 3.1), -0.62, 3.15, seed, rows=96, cols=84, flat=1, tone=0.1, wide=1.08)
        bushes(m, ledges(X, Y, Z, rnd, 34, -16), rnd, 0.42, 14)
        y = s * EDGE
        pine(m, (2.55, y + s * 3.6, -0.75), 3.7, (0.28, -s * 0.10, 0), rnd)
        pine(m, (-2.7, y + s * 2.4, -0.8), 2.5, (-0.42, -s * 0.05, 0), rnd)
        pine(m, (-1.3, y + s * 5.4, -0.75), 4.4, (-0.1, s * 0.16, 0), rnd)
        verts, faces, cols = [], [], []
        for _ in range(110):  # grass round the deck
            a, q = rnd.uniform(0, 6.283), math.sqrt(rnd.uniform(0.25, 0.93))
            p = Vector((0.15 * s + math.cos(a) * q * 2.95, s * (EDGE + 3.1) + math.sin(a) * q * 2.8, -0.64))
            if abs(p.x) < 1.35 and abs(p.y) < EDGE + 3.0: continue
            tuft(verts, faces, cols, p, rnd.uniform(0.12, 0.3), rnd, up=1.6, blades=6, tone=rnd.uniform(0.35, 0.8), wide=0.2)
        leaves(m, verts, faces, cols)
        for _ in range(9):  # and loose stones
            a = rnd.uniform(0, 6.283)
            stone(m, (0.15 * s + math.cos(a) * 2.5, s * (EDGE + 3.1) + math.sin(a) * 2.4, -0.6), rnd.uniform(0.12, 0.34), rnd)
    m.part = 'Middle'
    for i, (x, y, top, r) in enumerate(NEAR):
        X, Y, Z = pillar(m, x, y, top, r, 40 + i, rows=62, cols=52, tone=rnd.uniform(-0.2, 0.2), lean=(rnd.uniform(-0.03, 0.03), rnd.uniform(-0.03, 0.03)), wide=rnd.uniform(0.85, 1.18))
        bushes(m, ledges(X, Y, Z, rnd, 26, -20), rnd, 0.62, 13, plain=True)
        crown(m, X, Y, Z, top, r, rnd, 4, 0.55)
    m.part = 'Far'
    k = 0
    for ring, (far, count, r, low, up) in enumerate(((36, 11, 3.6, 6, 18), (58, 15, 5.2, 8, 28), (95, 17, 9.0, 12, 42))):
        for i in range(count):
            a = 6.283 * (i + rnd.uniform(-0.3, 0.3)) / count
            x, y = far * math.sin(a) * rnd.uniform(0.9, 1.15), far * math.cos(a) * rnd.uniform(0.9, 1.15)
            side = abs(math.sin(a))  # 0: straight behind a player, where it stays open and low
            if ring == 0 and side < 0.5: continue
            top = (low + (up - low) * rnd.uniform(0.2, 1)) * (0.45 + 0.55 * side) - (1 - side) * 5
            sunward = abs((math.atan2(y, x) - math.atan2(SUN.y, SUN.x) + math.pi) % 6.283 - math.pi)
            if sunward < 0.35: top *= 0.4
            X, Y, Z = pillar(m, x, y, top, r * rnd.uniform(0.7, 1.2), 80 + k, rows=(30, 20, 14)[ring], cols=(26, 18, 14)[ring], tone=rnd.uniform(-0.3, 0.1), wide=rnd.uniform(0.8, 1.25))
            if ring < 2: crown(m, X, Y, Z, top, r, rnd, (4, 3)[ring], (0.32, 0.16)[ring])
            k += 1
    # Boulders in the river.
    m.part = 'Middle'
    for _ in range(26):
        a, d = rnd.uniform(0, 6.283), rnd.uniform(3, 26)
        stone(m, (math.cos(a) * d, math.sin(a) * d, RIVER - 0.1), rnd.uniform(0.5, 1.9), rnd)
    shade = tree_of(m)
    lit_by(m, shade, reach=2.6, rays=20, strong=0.72, sun=120, parts=('Near', 'Middle'), but='Leaf')
    lit_by(m, shade, reach=1.4, rays=10, strong=0.42, sun=120, parts=('Near', 'Middle'), only='Leaf')
    lit_by(m, shade, reach=6.0, rays=10, strong=0.6, sun=160, parts=('Far',))
    return m


def crown(m, X, Y, Z, top, r, rnd, pines, detail):
    """Trees on top of a pillar."""
    cx, cy = X[-1].mean(), Y[-1].mean()
    spots = []
    for _ in range(pines + 3):
        a, q = rnd.uniform(0, 6.283), rnd.uniform(0, 0.55) * r
        spots.append((Vector((cx + math.cos(a) * q, cy + math.sin(a) * q, top - 0.25 * (q / r) ** 2 * r)), Vector((math.cos(a), math.sin(a), 0))))
    for p, d in spots[:pines]: pine(m, p, rnd.uniform(0.75, 1.25) * (1.3 + 0.42 * r), d * rnd.uniform(0.1, 0.4), rnd, detail)
    bushes(m, spots[pines:], rnd, 0.3 * r, 12 if detail > 0.5 else 7, plain=True)


def stone(m, c, r, rnd):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=2 if r < 1 else 3, radius=r)
    o = rnd.uniform(0, 50, 3)
    for v in bm.verts:
        k = noise((np.array(v.co[:]) / r * 1.1 + o)[None], G)[0]
        v.co = Vector((v.co.x * 1.2, v.co.y, v.co.z * 0.72)) * (0.7 + 0.65 * k)
    m.add(bm, 'Rock', mix(ROCK, MOSS, rnd.uniform(0, 0.5)), at(c, (0, 0, rnd.uniform(0, 360))), smooth=30)


BANNERS = 3.1  # how far back they stand: out of the way of the camera behind a player


def Deck():
    """One player's end: a deck of planks on the rock, and the trestle that holds the rope. The origin is where the rope is
    tied on, the way out over the gorge is -y (the player's front). The same for both; what is 'Dyed' takes their colour."""
    m = Model('Deck')
    rnd = np.random.RandomState(8)
    grain = lambda c, k=0.16: kit.shade(c, rnd.uniform(1 - k, 1 + k))
    # Planks, across. The rope's own height is 0; the boards lie a little under it.
    y = 0.12
    while y < 3.1:
        w = rnd.uniform(0.17, 0.24); over = rnd.uniform(-0.07, 0.07)
        m.box((over * 0.5, y + w / 2, -0.115 + rnd.uniform(-0.004, 0.004)), (2.46 + over, w - 0.014, 0.05), 'Wood', grain(mix(PLANK, '#a08c74', rnd.uniform(0, 0.7))), 0.008, rot=(0, rnd.uniform(-0.25, 0.25), rnd.uniform(-0.3, 0.3)))
        for x in (-1.0, 1.0): m.cyl((x, y + w / 2, -0.088), 0.011, 0.007, 'Gloss', '#3b3733', seg=8)
        y += w
    for x in (-1.0, 1.0): m.box((x, 1.65, -0.215), (0.15, 3.05, 0.15), 'Wood', grain(OAK), 0.012)
    for x in (-1.0, 1.0):
        for yy in (0.28, 1.65, 3.0): m.cyl((x, yy, -0.62), 0.085, 0.72, 'Wood', grain(OAK), seg=12, bevel=0.01)
    # The trestle: two legs either side of the rope, a beam across under it, wound with cord.
    for s in (-1, 1):
        a, b = Vector((s * 0.62, 0.42, -0.12)), Vector((s * 0.115, 0.05, 0.085))
        m.tube([a, b + (b - a) * 0.12], [0.056, 0.05], 'Wood', grain(OAK), seg=12)
        a2 = Vector((s * 0.62, -0.02, -0.75)); m.tube([a2, Vector((s * 0.3, 0.09, -0.12)), b + Vector((0, 0, 0.03))], [0.055, 0.05, 0.045], 'Wood', grain(OAK), seg=12)
    m.tube([(-0.3, 0.05, 0.0 - 0.055), (0.3, 0.05, 0.0 - 0.055)], 0.05, 'Wood', grain(LIGHT), seg=14)
    for x in (-0.115, 0.115):
        for k in range(5): m.ring((x + (k - 2) * 0.013, 0.05, -0.04), 0.062, 0.0085, 'Rope', grain('#c2a878'), seg=16, sides=6, rot=(0, 90, 0))
    # The rope runs back over the beam to a bollard, and round it.
    m.tube([(0, 0.05, 0), (0, 0.5, -0.03), (0, 1.35, 0.02), (0.06, 1.62, 0.05)], 0.027, 'Rope', '#c9ad7a', seg=10, smooth_path=6)
    m.lathe([(0.15, 0), (0.15, 0.04), (0.12, 0.06), (0.105, 0.25), (0.105, 0.3), (0.145, 0.34), (0.15, 0.40), (0.12, 0.44), (0, 0.45)], 'Wood', mix(OAK, '#4a3324', 0.5), (0, 1.75, -0.09), seg=24)
    for k in range(6): m.ring((0, 1.75, 0.0 + k * 0.034), 0.127, 0.021, 'Rope', grain('#c9ad7a', 0.08), seg=26, sides=8, rot=(rnd.uniform(-3, 3), rnd.uniform(-3, 3), 0))
    for k in range(5): m.ring((0.52, 2.35, -0.075 + k * 0.037), 0.2 - 0.004 * k, 0.021, 'Rope', grain('#bfa374', 0.08), seg=30, sides=8, rot=(rnd.uniform(-4, 4), rnd.uniform(-4, 4), k * 40))
    # Rails down both sides, and posts for the banners at the far corners.
    for s in (-1, 1):
        for yy in (0.32, 1.7, 3.02): m.cyl((s * 1.16, yy, 0.33), 0.04, 0.95, 'Wood', grain(OAK), seg=12, bevel=0.008); m.ball((s * 1.16, yy, 0.83), 0.052, 'Dyed', '#fff6e8', seg=14)
        for h in (0.36, 0.68): m.tube([(s * 1.16, 0.32, h), (s * 1.16, 1.7, h - 0.07), (s * 1.16, 3.02, h)], 0.0145, 'Rope', '#c2a878', seg=8, smooth_path=8)
        x, yy = s * 1.34, BANNERS
        m.cyl((x, yy, 1.1), 0.036, 3.7, 'Wood', grain(OAK), r2=0.027, seg=12)
        m.cyl((x, yy, 2.98), 0.044, 0.05, 'Gloss', '#c9993c', seg=16); m.lathe([(0.03, 0), (0.05, 0.035), (0.03, 0.08), (0.008, 0.16), (0, 0.17)], 'Gloss', '#d6a848', (x, yy, 3.0), seg=16)
        m.tube([(x - s * 0.05, yy, 2.86), (x + s * 0.66, yy, 2.86)], 0.017, 'Wood', grain(LIGHT), seg=8)
    # The banners hang from the cross-bars. The shader makes them stir: the further from the pole's side and the top, the more.
    for s in (-1, 1):
        m.part = 'Flag'
        x0, x1, up, low = s * 1.40, s * 1.95, 2.84, 1.02
        n, k = 5, 16
        for side in (1, -1):
            bm = bmesh.new()
            rows = [[bm.verts.new((x0 + (x1 - x0) * i / n, BANNERS - 0.002 * side, up + (low - up) * j / k + (0.13 * (1 - abs(i / n * 2 - 1)) if j == k else 0))) for i in range(n + 1)] for j in range(k + 1)]
            for p, q in zip(rows, rows[1:]):
                for i in range(n):
                    f = (p[i], p[i + 1], q[i + 1], q[i])
                    bm.faces.new(f if (side > 0) == (s < 0) else f[::-1])
            m.add(bm, 'Dyed', '#fdf8ef', smooth=80)
            # Pale edges, and three swallows on their way up.
            y = BANNERS - 0.005 * side
            for e, w in ((x0, s * 0.045), (x1 - s * 0.045, s * 0.045)):
                flat_shape(m, sorted_quad(e, e + w, low + 0.2, up - 0.02, y), side, '#efe3c6')
            for i in range(3):
                swallow(m, 0.5 * (x0 + x1) + (0.03, -0.05, 0.05)[i], y, 1.72 + 0.36 * i, 0.15 - 0.015 * i, (18, -14, 10)[i], side)
        m.part = 'Body'
    lit_by(m, tree_of(m), reach=0.7, rays=28, strong=0.75, sun=20, parts=('Body',))
    return m


def sorted_quad(x0, x1, z0, z1, y):
    x0, x1 = min(x0, x1), max(x0, x1)
    return [(x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1)]


def swallow(m, x, y, z, r, turned, side):
    half = [(0, 0.55), (0.09, 0.34), (0.5, 0.42), (1.05, 0.02), (0.42, 0.14), (0.13, -0.02), (0.1, -0.32), (0.26, -0.95), (0.03, -0.42)]
    c, s = math.cos(math.radians(turned)), math.sin(math.radians(turned))
    for k in (1, -1):  # one wing at a time: easier to cut into triangles
        pts = [(k * px, pz) for px, pz in half + [(0, -0.42)]]
        pts = [(x + (px * c - pz * s) * r, y, z + (px * s + pz * c) * r) for px, pz in pts]
        flat_shape(m, pts if k < 0 else pts[::-1], side, '#efe3c6')


def flat_shape(m, pts, side, col):
    bm = bmesh.new()
    vs = [bm.verts.new(p) for p in (pts if side > 0 else pts[::-1])]
    f = bm.faces.new(vs); bm.normal_update()
    m.add(bm, 'Cloth', col, smooth=0)


def Rope():
    """Three strands twisted together, straight along y. The shader bends it where people stand (see Wire.cginc)."""
    m = Model('Rope')
    half, r, cols, step = LENGTH / 2 + 0.06, 0.027, 15, 0.04
    rows = int(2 * half / step)
    bm = bmesh.new()
    rings = []
    for i in range(rows + 1):
        y = -half + 2 * half * i / rows
        rings.append([bm.verts.new((math.cos(a) * q, y, math.sin(a) * q)) for a, q in ((6.2832 * j / cols, r * (0.80 + 0.24 * abs(math.cos(1.5 * (6.2832 * j / cols) + y * 17)))) for j in range(cols))])
    for p, q in zip(rings, rings[1:]):
        for j in range(cols): bm.faces.new((p[j], q[j], q[(j + 1) % cols], p[(j + 1) % cols]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    m.add(bm, 'Rope', '#cdb27f', smooth=80)
    b = m.bins[('Body', 'Rope')]
    i = 0
    for f in b['f']:
        for j in f:
            v = b['v'][j]; k = math.hypot(v[0], v[2]) / (r * 1.04)
            b['c'][i] = (*(c * (0.35 + 0.72 * max(0, (k - 0.76) / 0.24)) for c in kit.rgb('#d3b985')), 1.0); i += 1
    return m
