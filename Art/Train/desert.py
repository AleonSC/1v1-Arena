"""What goes past: the track, red desert with mesas behind it, telegraph poles, cacti, a water tower, and the ridge with the tunnel.

In every model nought is on the ground beside or in the middle of the track, at the height of the rails' top (RAIL in the game), and y is
along the track. TrainLook.cs knows how long the pieces are and lays them end to end.
"""
from base import *
import stored

TILE = 24.0    # Track and Desert: how long a piece is. Both ends fit.
WIDE = 150.0   # how far the ground reaches on each side
ROOF = -RAIL   # the roofs of the train
RED, ORANGE, PALE, DARK, SAND = '#b0563a', '#cf7c4a', '#e2a877', '#7d3a2c', '#d59a63'
SAGE, SALOON, TIMBER = '#8c8f62', '#b99355', '#5c4230'
G2 = grid_noise(71)


def beds(z, tall, seed):
    """Layers of harder and softer stone: how far each sticks out, and its colour. z from 0 up."""
    rnd = np.random.RandomState(seed)
    edges, out, tone = [0.0], [], []
    while edges[-1] < tall * 1.6:
        edges.append(edges[-1] + tall * rnd.uniform(0.03, 0.13)); out.append(rnd.uniform(-1, 1)); tone.append(rnd.rand())
    edges = np.array(edges); i = np.clip(np.searchsorted(edges, z, side='right') - 1, 0, len(out) - 1)
    k = (z - edges[i]) / (edges[i + 1] - edges[i])
    groove = np.exp(-(k / 0.10) ** 2)
    return np.array(out)[i] - 1.2 * groove, np.array(tone)[i], groove


def rock_colour(v, n, tone, groove, seed, low=0.0):
    """Red below, paler above, in bands; sand on whatever is flat, streaks down whatever is steep."""
    a, b, c, d, e = (np.array(kit.rgb(x)) for x in (RED, ORANGE, PALE, DARK, SAND))
    t = tone[:, None]
    col = np.where(t < 0.5, a + (b - a) * t * 2, b + (c - b) * (t * 2 - 1))
    streak = rough(np.stack([v[:, 0] * 0.6 + seed, v[:, 1] * 0.6, v[:, 2] * 0.05], 1), G2, 3)[:, None]
    col = col * (0.78 + 0.44 * streak)
    col = col + (d - col) * np.clip(groove, 0, 1)[:, None] * 0.55
    flat = np.clip((n[:, 2] - 0.62) / 0.25, 0, 1)[:, None]
    return col + (e - col) * flat * 0.75


def sheet(m, P, mat, part, closed=False, smooth=38):
    """A grid of points as a surface. P: rows x columns x 3. Returns where its corners start in the bin."""
    r, c, _ = P.shape
    b = m.bins.setdefault((part, mat), dict(v=[], f=[], uv=[], c=[], s=[], e=set(), g=[]))
    base = len(b['v'])
    b['v'] += [tuple(p) for p in P.reshape(-1, 3)]
    for i in range(r - 1):
        for j in range(c if closed else c - 1):
            q = [base + i * c + j, base + i * c + (j + 1) % c, base + (i + 1) * c + (j + 1) % c, base + (i + 1) * c + j]
            b['f'].append(q); b['s'].append(True)
            b['uv'] += [(0.0, 0.0)] * 4; b['c'] += [(1, 1, 1, 1)] * 4
    return base


def mesa(m, x, y, rx, ry, tall, seed, rows=34, cols=64, skirt=0.42, top=0.86, part='Body'):
    """A table of rock on a slope of rubble. Its foot is at the ground."""
    rnd = np.random.RandomState(seed)
    ang = np.linspace(0, 2 * math.pi, cols, endpoint=False)
    t = np.concatenate([np.linspace(0, 1, rows), [1.0, 1.0, 1.0]]); shrink = np.concatenate([np.ones(rows), [0.86, 0.5, 0.02]])
    A, T = np.meshgrid(ang, t); K = np.repeat(shrink[:, None], cols, 1)
    Z = T * tall
    ca, sa = np.cos(A), np.sin(A)
    big = rough(np.stack([ca.ravel() * 1.3 + seed * 3.1, sa.ravel() * 1.3, Z.ravel() / tall * 0.35], 1), G, 3).reshape(A.shape) - 0.5
    cracks = np.abs(rough(np.stack([ca.ravel() * 5 + seed, sa.ravel() * 5, Z.ravel() / tall * 0.4], 1), G2, 2).reshape(A.shape) - 0.5)
    out, tone, groove = beds(Z.ravel(), tall, seed)
    out, tone, groove = (q.reshape(A.shape) for q in (out, tone, groove))
    # Under skirt it's a slope, over it a wall.
    slope = np.where(T < skirt, 1.75 - 0.75 * (T / skirt) ** 0.6, 1.0 - (1 - top) * (T - skirt) / (1 - skirt))
    wall = np.clip((T - skirt * 0.9) / 0.1, 0, 1)
    R = slope * (1 + 0.55 * big) + wall * (0.030 * out - 0.13 * np.exp(-(cracks / 0.035) ** 2)) + (1 - wall) * 0.05 * (big * 2)
    R = R * K
    Z = Z + (K < 1) * tall * 0.02 * big * 4 - 0.05
    P = np.stack([x + ca * R * rx, y + sa * R * ry, Z], 2)
    base = sheet(m, P, 'Rock', part, closed=True)
    return base, tone.ravel(), groove.ravel(), T.ravel()


def finish(m, parts, seed, reach, sun, strong=0.7, rays=12):
    """Colours the rock and bakes its light."""
    for (part, mat), b in m.bins.items():
        if mat != 'Rock' or part not in parts: continue
        tone, groove = (np.concatenate([p[k] for p in parts[part]]) for k in (1, 2))
        paint(b, lambda v, n: rock_colour(v, n, tone, groove, seed))
    lit_by(m, tree_of(m), reach=reach, rays=rays, strong=strong, sun=sun)
    return m


def Mesa1():
    m = Model('Mesa1'); m.part = 'Body'
    return finish(m, {'Body': [mesa(m, 0, 0, 34, 24, 42, 5, 40, 90)]}, 5, 10, 90)


def Mesa2():
    """Two needles and what's left of a third."""
    m = Model('Mesa2')
    return finish(m, {'Body': [mesa(m, 0, 0, 9, 8, 46, 12, 40, 44, 0.34, 0.72), mesa(m, 19, 6, 6, 6, 30, 13, 30, 36, 0.40, 0.66), mesa(m, -16, -3, 11, 8, 15, 14, 18, 36, 0.6)]}, 12, 8, 80)


def Mesa3():
    m = Model('Mesa3')
    return finish(m, {'Body': [mesa(m, 0, 0, 58, 30, 27, 21, 32, 110, 0.5, 0.92), mesa(m, 30, 4, 17, 14, 44, 22, 34, 50, 0.6, 0.85)]}, 21, 10, 90)


def Mesa4():
    """Small enough to stand close to the track."""
    m = Model('Mesa4')
    return finish(m, {'Body': [mesa(m, 0, 0, 4.2, 5.2, 7.5, 31, 26, 44, 0.45, 0.8), mesa(m, 5.5, 4, 2.6, 2.4, 3.6, 32, 14, 26, 0.5)]}, 31, 3, 25)


def Rocks():
    m = Model('Rocks')
    parts = [mesa(m, x, y, r, r * q, h, 40 + i, 12, 20, 0.2, 0.62) for i, (x, y, r, q, h) in enumerate(((0, 0, 0.9, 1.2, 0.95), (1.5, 0.5, 0.55, 0.9, 0.5), (-1.2, 0.9, 0.42, 1.3, 0.34), (0.5, -1.4, 0.34, 1, 0.3)))]
    return finish(m, {'Body': parts}, 40, 0.8, 5, 0.6)


# ---------------------------------------------------------------- the ground and the track

def swell(x, y):
    """The lie of the land; the same at both ends of a piece."""
    a = 2 * math.pi * y / TILE
    far = np.clip((np.abs(x) - 5) / 30, 0, 1)
    ring = np.stack([x * 0.045 + 7, np.cos(a) * 0.55 + 3, np.sin(a) * 0.55 + 3], -1).reshape(-1, 3)
    fine = np.stack([x * 0.35, np.cos(a) * 1.7 + 9, np.sin(a) * 1.7 + 9], -1).reshape(-1, 3)
    return -0.62 + far * 3.4 * (rough(ring, G, 3).reshape(x.shape) - 0.45) + 0.28 * (rough(fine, G2, 3).reshape(x.shape) - 0.5)


def Desert():
    m = Model('Desert')
    near = np.concatenate([np.linspace(0, 12, 25), 12 + (WIDE - 12) * np.linspace(0, 1, 26)[1:] ** 1.7])
    xs = np.concatenate([-near[::-1], near[1:]]); ys = np.linspace(-TILE / 2, TILE / 2, 33)
    X, Y = np.meshgrid(xs, ys)
    sheet(m, np.stack([X, Y, swell(X, Y)], 2), 'Sand', 'Body', smooth=80)

    def colour(v, n):
        a = 2 * math.pi * v[:, 1] / TILE
        p = np.stack([v[:, 0] * 0.16, np.cos(a) * 1.1 + 5, np.sin(a) * 1.1 + 5], 1)
        t = rough(p, G, 3)[:, None]
        s, r, q = (np.array(kit.rgb(c)) for c in (SAND, '#c47a4c', '#e3bd88'))
        c = s + (r - s) * np.clip((t - 0.45) * 4, 0, 1); c = c + (q - c) * np.clip((0.42 - t) * 5, 0, 1)
        return c * np.where(np.abs(v[:, :1]) < 3, 0.86, 1.0)
    b = m.bins[('Body', 'Sand')]
    paint(b, colour)
    return m


def Track():
    m = Model('Track')
    rnd = np.random.RandomState(6)
    half = [(-3.1, -0.66), (-2.5, -0.50), (-1.75, -0.22), (-1.3, -0.17), (0, -0.16), (1.3, -0.17), (1.75, -0.22), (2.5, -0.50), (3.1, -0.66)]
    ys = np.linspace(-TILE / 2, TILE / 2, 49)
    P = np.zeros((49, 9, 3))
    for i, y in enumerate(ys):
        for j, (x, z) in enumerate(half):
            k = i % 48
            P[i, j] = (x + (0.10 * math.sin(k * 2.7 + j) if 0 < j < 8 else 0), y, z + 0.035 * math.sin(k * 1.9 + j * 2.3))
    b0 = sheet(m, P, 'Sand', 'Body', smooth=60)
    paint(m.bins[('Body', 'Sand')], lambda v, n: np.array(kit.rgb('#8f6f58'))[None] * (0.8 + 0.4 * rnd.rand(len(v), 1)))
    m.part = 'Body'
    n = 40
    for i in range(n):
        y = -TILE / 2 + TILE * (i + 0.5) / n
        m.box((rnd.uniform(-0.05, 0.05), y, -0.17), (2.45 + rnd.uniform(-0.1, 0.1), 0.22, 0.14), 'Wood', mix(TIMBER, rnd.choice(['#2b1f18', '#9a7a58']), rnd.uniform(0, 0.4)), bevel=0.014, seg=1, rot=(0, 0, rnd.uniform(-1.5, 1.5)))
        for s in (-1, 1): m.box((s * 0.75, y, -0.093), (0.24, 0.14, 0.014), 'Iron', '#4b3a31')
    for s in (-1, 1): m.slab([(-0.065, 0), (0.065, 0), (0.065, 0.012), (0.012, 0.028), (0.012, 0.082), (0.036, 0.09), (0.036, 0.118), (-0.036, 0.118), (-0.036, 0.09), (-0.012, 0.082), (-0.012, 0.028), (-0.065, 0.012)], TILE, 'Iron', '#8d837b', Matrix.Translation((s * 0.75, TILE / 2, -0.118 + 0.0)) @ turn(90, 0, 0))
    for i in range(150):
        x = rnd.choice([-1, 1]) * rnd.uniform(1.3, 2.9); r = rnd.uniform(0.03, 0.085)
        m.ball((x, rnd.uniform(-TILE / 2 + 0.1, TILE / 2 - 0.1), -0.17 - max(0, abs(x) - 1.6) * 0.36), (r, r * 1.2, r * 0.7), 'Rock', mix('#7d5b49', '#b58d70', rnd.rand()), seg=5, rot=tuple(rnd.uniform(0, 180, 3)))
    lit_by(m, tree_of(m), reach=0.5, rays=10, strong=0.65, only=('Wood', 'Iron', 'Sand'))
    return m


# ---------------------------------------------------------------- what stands about

def arm(m, pts, r, ribs, col):
    """A stem of a cactus with its ribs."""
    pts = [Vector(p) for p in pts]
    fine = []
    for i in range(len(pts) - 1):
        p0, p1, p2, p3 = pts[max(0, i - 1)], pts[i], pts[i + 1], pts[min(len(pts) - 1, i + 2)]
        for k in range(6):
            t = k / 6
            fine.append(0.5 * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3))
    fine.append(pts[-1])
    d = (fine[-1] - fine[-2]).normalized()
    ends = [(fine[-1] + d * r * k, q) for k, q in ((0.35, 0.93), (0.65, 0.74), (0.86, 0.48), (0.98, 0.16))]
    rows = [(p, 1.0) for p in fine] + ends
    seg = ribs * 4
    P = np.zeros((len(rows), seg, 3)); side = Vector((1, 0, 0))
    for i, (p, k) in enumerate(rows):
        q = rows[min(i + 1, len(rows) - 1)][0] - rows[max(i - 1, 0)][0]
        q.normalize(); side = (side - q * side.dot(q)).normalized(); other = q.cross(side)
        for j in range(seg):
            a = 2 * math.pi * j / seg
            w = r * k * (1 + 0.13 * math.cos(a * ribs))
            P[i, j] = p + side * math.cos(a) * w + other * math.sin(a) * w
    b = m.bins.setdefault((m.part, 'Leaf'), dict(v=[], f=[], uv=[], c=[], s=[], e=set(), g=[]))
    before, f0 = len(b['c']), len(b['f'])
    base = sheet(m, P, 'Leaf', m.part, closed=True)
    lo, hi = np.array(mix(col, '#23402c', 0.55)), np.array(mix(col, '#cdd29a', 0.28))
    i = before
    for f in b['f'][f0:]:
        for v in f:
            k = 0.5 + 0.5 * math.cos(2 * math.pi * ((v - base) % seg) / seg * ribs)
            b['c'][i] = (*(lo + (hi - lo) * k), 1.0); i += 1


def Saguaro():
    m = Model('Saguaro'); m.part = 'Body'
    c = '#5f8148'
    arm(m, [(0, 0, -0.2), (0.02, 0, 1.4), (-0.02, 0.02, 2.9), (0.0, 0.0, 4.5)], 0.27, 12, c)
    arm(m, [(0.12, 0, 1.7), (0.62, 0.02, 1.72), (0.86, 0.03, 2.1), (0.88, 0.02, 3.35)], 0.17, 9, c)
    arm(m, [(-0.12, 0, 2.2), (-0.52, -0.05, 2.22), (-0.72, -0.07, 2.55), (-0.72, -0.05, 3.7)], 0.155, 9, c)
    arm(m, [(0.0, 0.1, 2.5), (0.04, 0.46, 2.52), (0.05, 0.60, 2.8), (0.05, 0.6, 3.3)], 0.14, 9, c)
    rnd = np.random.RandomState(2)
    for x, y, z in ((0, 0, 4.76), (0.88, 0.02, 3.51), (-0.72, -0.05, 3.85)):
        for k in range(5): m.ball((x + rnd.uniform(-0.1, 0.1), y + rnd.uniform(-0.1, 0.1), z), (0.05, 0.05, 0.06), 'Leaf', '#e9b7a2', seg=7)
    lit_by(m, tree_of(m), reach=0.6, rays=12, strong=0.6, sun=6)
    return m


def Cactus():
    """The stored one, and prickly pears."""
    m = Model('Cactus'); m.part = 'Body'
    stored.take(m, 'cactus', scale(1.15, 1.15, 1.15), cut=0.3)
    rnd = np.random.RandomState(9)
    for x, y in ((1.6, 0.4), (-1.3, 0.9)):
        todo = [(Vector((x, y, 0)), Vector((0, 0, 1)), 0.32, 0)]
        while todo:
            p, d, r, depth = todo.pop()
            c = p + d * r * 0.9
            m.ball(c, (r * 0.80, r * 0.22, r), 'Leaf', mix('#6d8f4e', '#93a65a', rnd.rand()), seg=14, rot=(0, math.degrees(math.atan2(d.x, d.z)), rnd.uniform(-35, 35)))
            if depth < 2:
                for k in range(2 if depth else 3): todo.append((c + d * r * 0.75, (d + Vector((rnd.uniform(-0.9, 0.9), rnd.uniform(-0.4, 0.4), 0))).normalized(), r * rnd.uniform(0.68, 0.85), depth + 1))
            elif rnd.rand() < 0.7: m.ball(c + d * r, (0.035, 0.035, 0.05), 'Leaf', '#c5405a', seg=7)
    lit_by(m, tree_of(m), reach=0.5, rays=12, strong=0.55, sun=4)
    return m


def Brush():
    """Dry bushes, the stored one three times over, and grass."""
    m = Model('Brush'); m.part = 'Body'
    for x, y, a, k, t in ((0, 0, 0, 1.25, '#a59b62'), (1.1, 0.7, 70, 0.85, '#8d935e'), (-0.9, 0.9, 160, 0.95, '#b5a568')): stored.take(m, 'bush', at((x, y, -0.03), (0, 0, a)) @ scale(k, k, k * 0.8), tint=(t, 0.8))
    rnd = np.random.RandomState(4)
    for i in range(46):
        x, y = rnd.uniform(-1.8, 1.9), rnd.uniform(-1.2, 1.7); h = rnd.uniform(0.18, 0.46); a, b = rnd.uniform(-0.18, 0.18, 2)
        s = rnd.uniform(0, 3.14); w = Vector((math.cos(s), math.sin(s), 0)) * 0.018
        m.quad([Vector((x, y, -0.02)) - w, Vector((x, y, -0.02)) + w, Vector((x + a, y + b, h)) + w * 0.1, Vector((x + a, y + b, h)) - w * 0.1], 'Leaf', mix('#c2a867', '#8f8650', rnd.rand()))
    return m


def Pole():
    """A telegraph pole, with its wires as far as the next one: TILE * 1.5 along -y."""
    m = Model('Pole'); m.part = 'Body'
    h, far = 6.6, TILE * 1.5
    m.cyl((0, 0, h / 2 - 0.4), 0.13, h + 0.8, 'Wood', TIMBER, r2=0.09, seg=10)
    for z, w in ((h - 0.35, 1.9), (h - 0.95, 1.5)):
        m.box((0, 0.10, z), (w, 0.10, 0.11), 'Wood', mix(TIMBER, '#2b1f18', 0.2), bevel=0.01)
        for s in (-1, 1):
            m.tube([(0, 0.14, z - 0.36), (s * w * 0.32, 0.14, z - 0.04)], 0.014, 'Iron', '#3b3a3a', seg=5)
            x = s * (w / 2 - 0.10)
            m.cyl((x, 0.10, z + 0.10), 0.018, 0.12, 'Wood', TIMBER, seg=6); m.lathe([(0.045, 0), (0.05, 0.03), (0.035, 0.07), (0.04, 0.09), (0.0, 0.13)], 'Paint', '#7fb0a5', (x, 0.10, z + 0.12), seg=10)
            m.tube([(x, 0.10 - far * t, z + 0.19 - 0.95 * 4 * t * (1 - t)) for t in np.linspace(0, 1, 13)], 0.010, 'Iron', '#2a2624', seg=4)
    lit_by(m, tree_of(m), reach=0.6, rays=10, strong=0.5)
    return m


def Tower():
    """The stored water tower, with a spout over the track and something to unload beside it."""
    m = Model('Tower'); m.part = 'Body'
    stored.take(m, 'tower', scale(1.05, 1.05, 0.92), cut=0.8)
    for p, a, k in (((2.9, 1.5, -0.4), 14, 0.9), ((2.8, 2.6, -0.4), -20, 0.8), ((2.95, 1.6, 0.68), 40, 0.6)): stored.take(m, 'crate', at(p, (0, 0, a)) @ scale(k, k, k))
    for p in ((2.6, 0.4, -0.4), (3.3, 0.55, -0.4)): stored.take(m, 'barrel', at(p))
    lit_by(m, tree_of(m), reach=1.3, rays=14, strong=0.65, sun=14)
    return m


def Skull():
    """Of an ox, in the sand."""
    m = Model('Skull'); m.part = 'Body'
    m.blob([((0, 0.05, 0.22), (0.16, 0.17, 0.13)), ((0, -0.08, 0.17), (0, -0.42, 0.08), 0.115, 0.065), ((0.1, 0.0, 0.20), (0.07, 0.08, 0.07)), ((-0.1, 0.0, 0.20), (0.07, 0.08, 0.07))], 'Rock', '#e8dcc2', 0.018, 3, 1400)
    for s in (-1, 1):
        m.tube([(s * 0.13, 0.10, 0.27), (s * 0.34, 0.12, 0.30), (s * 0.50, 0.08, 0.42), (s * 0.55, 0.0, 0.58)], [0.055, 0.045, 0.030, 0.008], 'Rock', '#d8c7a5', seg=9, smooth_path=4)
        m.ball((s * 0.115, -0.075, 0.215), (0.045, 0.05, 0.042), 'Rock', '#33241c', seg=10); m.ball((s * 0.03, -0.415, 0.115), (0.016, 0.03, 0.016), 'Rock', '#33241c', seg=8)
    lit_by(m, tree_of(m), reach=0.3, rays=12, strong=0.5)
    return m


def Weed():
    """Tumbleweed. Nought is its middle."""
    m = Model('Weed'); m.part = 'Body'
    rnd = np.random.RandomState(12)
    for i in range(46):
        u, w = Vector(rnd.normal(size=3)).normalized(), Vector(rnd.normal(size=3)).normalized()
        w = (w - u * w.dot(u)).normalized(); r = rnd.uniform(0.24, 0.40); a0 = rnd.uniform(0, 6.28); n = 8; arc = rnd.uniform(1.6, 3.6)
        m.tube([(u * math.cos(a0 + arc * k / n) + w * math.sin(a0 + arc * k / n)) * r * (1 + 0.10 * math.sin(k * 1.7 + i)) for k in range(n + 1)], 0.0075, 'Leaf', mix('#a9834f', '#d3b277', rnd.rand()), seg=4)
    return m


# ---------------------------------------------------------------- the ridge

THICK, OVER = 16.0, 1.22  # how long the tunnel is; how far its ceiling is above the roofs: lower than anyone's head


def Ridge():
    """A wall of rock across the whole desert with a hole for the train. Nought is the middle of the tunnel, on the rails."""
    m = Model('Ridge'); m.part = 'Body'
    in_w, in_h = 2.35, ROOF + OVER + 0.35 + 0.9  # it starts that far under the rails
    cols, rows = 150, 30
    # Round the hole and outwards, like the rings of an onion that has been cut in half: a goes from the right foot over the top to the left one.
    a = np.linspace(0, 1, cols)
    outer_x = 95 * np.cos(math.pi * a); outer_x = np.sign(outer_x) * 95 * (np.abs(outer_x) / 95) ** 1.35
    height = 27 * (1 - np.clip((np.abs(outer_x) - 66) / 29, 0, 1) ** 2) * (0.80 + 0.5 * (rough(np.stack([outer_x * 0.06, 0 * outer_x, 0 * outer_x + 4], 1), G, 3) - 0.1))
    height = np.where(np.abs(outer_x) < 9, np.minimum(height, 20 + np.abs(outer_x) * 0.3), height)
    q = a * (2 * in_h + 2 * in_w)
    ix = np.clip(in_w - np.clip(q - in_h, 0, 2 * in_w), -in_w, in_w)
    iz = np.where(q < in_h, q, np.where(q < in_h + 2 * in_w, in_h, 2 * in_h + 2 * in_w - q))
    t = np.linspace(0, 1, rows) ** 1.7
    X = ix[None] + (outer_x - ix)[None] * t[:, None]; Z = (iz - 0.9)[None] + (height - iz)[None] * t[:, None]
    ends = []
    for s in (-1, 1):
        out, tone, groove = beds(Z.ravel() + 1 + 0.02 * X.ravel(), 27, 51)
        out, tone, groove = (k.reshape(X.shape) for k in (out, tone, groove))
        big = rough(np.stack([X.ravel() * 0.07 + s * 9, Z.ravel() * 0.02, X.ravel() * 0 + s * 3], 1), G, 4).reshape(X.shape) - 0.5
        crack = np.abs(rough(np.stack([X.ravel() * 0.22 + s * 5, Z.ravel() * 0.025, X.ravel() * 0 + 2], 1), G2, 2).reshape(X.shape) - 0.5)
        away = np.clip(np.hypot(np.maximum(0, np.abs(X) - in_w), np.maximum(0, Z - in_h)) / 5, 0, 1)
        foot = np.clip(1 - Z / 9, 0, 1) ** 1.6 * 7 * np.clip((np.abs(X) - 4) / 10, 0, 1)
        Yd = THICK / 2 + away * (0.55 * out + 11 * big - 1.6 * np.exp(-(crack / 0.04) ** 2) - 0.16 * Z) + foot
        P = np.stack([X, s * Yd, Z], 2)
        ends.append(P)
        base = sheet(m, P if s > 0 else P[:, ::-1], 'Rock', 'Body')
        if s < 0: tone, groove = tone[:, ::-1], groove[:, ::-1]
        ends.append((tone.ravel(), groove.ravel()))
    # Over the top, from the one side to the other.
    front, back = ends[0][-1], ends[2][-1]
    k = np.linspace(0, 1, 9)[:, None, None]
    top = front[None] + (back - front)[None] * k
    top[1:-1, :, 2] += (rough(np.stack([top[1:-1, :, 0].ravel() * 0.1, top[1:-1, :, 1].ravel() * 0.1, top[1:-1, :, 0].ravel() * 0], 1), G, 3).reshape(7, cols) - 0.3) * 3.0
    sheet(m, top, 'Rock', 'Body')
    n = top.shape[0] * cols
    parts = [(0, *ends[1]), (0, *ends[3]), (0, np.full(n, 0.55), np.zeros(n))]
    tone, groove = (np.concatenate([p[i] for p in parts]) for i in (1, 2))
    kit_b = m.bins[('Body', 'Rock')]
    paint(kit_b, lambda v, n: rock_colour(v, n, tone, groove, 51))
    # Inside: rough walls that take no light at all, and timber sets every few steps.
    m.part = 'Inside'
    ys = np.linspace(THICK / 2, -THICK / 2, 23)
    rnd = np.random.RandomState(15)
    prof = [(in_w, -0.9), (in_w, 1.5), (in_w, 3.4), (in_w, in_h - 0.9), (in_w - 0.1, in_h - 0.9), (1.2, in_h - 0.9), (0, in_h - 0.9), (-1.2, in_h - 0.9), (-in_w + 0.1, in_h - 0.9), (-in_w, in_h - 0.9), (-in_w, 3.4), (-in_w, 1.5), (-in_w, -0.9)]
    P = np.zeros((23, len(prof), 3))
    for i, y in enumerate(ys):
        for j, (x, z) in enumerate(prof):
            r = 0.0 if i in (0, 22) else 0.16
            P[i, j] = (x + rnd.uniform(-r, r * 0.2) * np.sign(x), y, z + rnd.uniform(0, r) * (z > 4))
    sheet(m, P, 'Rock', 'Inside', smooth=20)
    paint(m.bins[('Inside', 'Rock')], lambda v, n: np.array(kit.rgb('#6b4032'))[None] * (0.55 + 0.45 * np.clip((np.abs(v[:, 1:2]) - THICK / 2 + 4) / 4, 0, 1)))
    beam = ROOF + OVER
    for y in np.linspace(-THICK / 2 - 0.12, THICK / 2 + 0.12, 7):
        end = abs(y) > THICK / 2
        k = 1.35 if end else 1.0
        col = mix('#7a5a3e', '#3a291e', 0.0 if end else 0.45)
        for s in (-1, 1):
            m.box((s * 2.12, y, beam / 2 - 0.4), (0.30 * k, 0.30 * k, beam + 0.8), 'Wood', col, bevel=0.025)
            m.box((s * 1.72, y, beam - 0.32), (0.16, 0.22, 1.15), 'Wood', col, rot=(0, s * 48, 0), bevel=0.02)
        m.box((0, y, beam + 0.17 * k), (5.0 if end else 4.5, 0.32 * k, 0.34 * k), 'Wood', col, bevel=0.03)
        if end:
            s = 1 if y > 0 else -1
            m.box((0, y + s * 0.26, beam + 0.28), (2.3, 0.05, 0.40), 'Wood', '#e2cfa3', bevel=0.012)
            m.text('LOW TUNNEL', (0, y + s * 0.29, beam + 0.28), 0.27, 'Paint', '#7a1f18', 0.01, (90, 0, 180 if s > 0 else 0))
            for d in (-1, 1): stored.take(m, 'lantern', at((d * 1.75, y + s * 0.34, beam - 0.62)) @ scale(1.2, 1.2, 1.2))
    # What the camera beside the train sees where the mountain is cut open: see _Slice in TrainSolid.shader. Seen from behind, on purpose.
    m.part = 'Slice'
    q, r = THICK / 2 - 0.05, in_h - 0.92
    bm = bmesh.new()
    bm.faces.new([bm.verts.new((-1.35, y, z)) for y, z in ((-q, r), (-q, 19), (q, 19), (q, r))])
    m.add(bm, 'Rock', '#6b4032')
    shade = Model('shade'); shade.bins = {k: v for k, v in m.bins.items() if k[0] != 'Slice'}
    lit_by(m, tree_of(shade), reach=5, rays=12, strong=0.72, sun=60, only=('Rock',))
    b = m.bins[('Inside', 'Rock')]; b['c'] = [(c[0], c[1], c[2], 0.0) for c in b['c']]
    b = m.bins[('Inside', 'Wood')]
    i = 0
    for f in b['f']:
        for j in f:
            c = b['c'][i]; y = abs(b['v'][j][1]); b['c'][i] = (*c[:3], 1.0 if y > THICK / 2 + 0.2 else 0.0); i += 1
    return m


def Telltale():
    """Ropes that hang over the track some way before a low tunnel, to brush whoever stands on a roof."""
    m = Model('Telltale'); m.part = 'Body'
    top = ROOF + 3.0
    m.box((2.9, 0, top / 2 - 0.2), (0.24, 0.24, top + 0.6), 'Wood', TIMBER, bevel=0.02); m.box((0.7, 0, top), (4.9, 0.16, 0.18), 'Wood', TIMBER, bevel=0.015); m.box((2.2, 0, top - 0.55), (0.10, 0.12, 1.65), 'Wood', TIMBER, rot=(0, -48, 0))
    m.part = 'Ropes'
    for i in range(11):
        x = -1.5 + 0.3 * i
        m.tube([(x, 0, top - 0.08), (x + 0.01, 0.01, top - 0.8), (x, -0.01, ROOF + 1.55)], 0.018, 'Cloth', '#cdb58a', seg=5); m.ball((x, -0.01, ROOF + 1.55), 0.032, 'Cloth', '#b89c6c', seg=6)
    lit_by(m, tree_of(m), reach=0.5, rays=10, strong=0.4)
    return m
