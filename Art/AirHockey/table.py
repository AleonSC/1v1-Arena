"""The table itself. It stands round (0, 0) with the ice at height 0; Player 1 has the red end, at y > 0.

What feeds a light is in the alpha of its colour: 0 = always on, 0.25 = the red end, 0.5 = the blue end (see HockeyLook.cs).
"""
from base import *
from kit import Model, at, move, turn, bmesh

DARK, SHELL, CHROME = '#15161f', '#1c1e2b', '#c9d2e0'
RED, BLUE = '#ff2414', '#1a6bff'
FEED = {1: (RED, 0.25), -1: (BLUE, 0.5)}
WIDE = 0.115  # how thick the rail is, front to back


def path(steps=12, end=GATE):
    """One long side of the rink with its two corners, seen from the ice: (spot, outward). For x > 0, from y > 0 to y < 0."""
    p, cx, cy = [], HALF_W - CORNER, HALF_L - CORNER
    p.append(((end, HALF_L), (0, 1)))
    for i in range(steps + 1):
        a = math.pi / 2 * (1 - i / steps)
        n = (math.cos(a), math.sin(a))
        p.append(((cx + n[0] * CORNER, cy + n[1] * CORNER), n))
    for y in (0.5, 0.25, 0.001, -0.001, -0.25, -0.5):
        p.append(((HALF_W, y), (1, 0)))
    for i in range(steps + 1):
        a = -math.pi / 2 * i / steps
        n = (math.cos(a), math.sin(a))
        p.append(((cx + n[0] * CORNER, -cy + n[1] * CORNER), n))
    p.append(((end, -HALF_L), (0, -1)))
    return p


def ring():
    """All the way round."""
    half = path(end=0)
    return half + [((-x, -y), (-a, -b)) for (x, y), (a, b) in half[1:-1]]


def sweep(m, line, profile, mat, col, closed=False, caps=False, uv=None, **k):
    """Runs a profile of (outward, height) along a line of (spot, outward)."""
    bm = bmesh.new()
    lay = bm.loops.layers.uv.new('uv') if uv else None
    rows = [[bm.verts.new((x + a * d, y + b * d, z)) for d, z in profile] for (x, y), (a, b) in line]
    far = [0]
    for (p, _), (q, _) in zip(line, line[1:]):
        far.append(far[-1] + math.dist(p, q))
    n = len(rows)
    for i in range(n if closed else n - 1):
        a, b = rows[i], rows[(i + 1) % n]
        for j in range(len(profile) - 1):
            f = bm.faces.new((a[j], a[j + 1], b[j + 1], b[j]))
            if uv:
                u0, v0, u1, v1 = uv
                for l, (s, t) in zip(f.loops, ((far[i], j), (far[i], j + 1), (far[(i + 1) % n], j + 1), (far[(i + 1) % n], j))):
                    l[lay].uv = (u0 + (u1 - u0) * s / far[-1], v1 + (v0 - v1) * t / (len(profile) - 1))
    if caps:
        bm.faces.new(rows[0]); bm.faces.new(list(reversed(rows[-1])))
    m.add(bm, mat, col, None, uv='own' if uv else None, **k)


RAIL = [(0, -0.012), (0, 0.032), (0.003, 0.038), (0.009, 0.042)]
TOP = [(0.027, 0.042), (0.05, 0.047), (WIDE - 0.004, 0.047), (WIDE, 0.043), (WIDE, -0.02)]
STRIP = [(0.009, 0.040), (0.0105, 0.0455), (0.0145, 0.0485), (0.0215, 0.0485), (0.0255, 0.0455), (0.027, 0.040)]


def halves(line):
    """Splits a line at the middle of the table: (part, which end)."""
    cut = next(i for i, ((x, y), _) in enumerate(line) if y < 0)
    return (line[:cut], 1), (line[cut:], -1)


def Table():
    m = Model('Table')
    side = path()
    other = [((-x, y), (-a, b)) for (x, y), (a, b) in reversed(side)]
    for line in (side, other):
        sweep(m, line, RAIL, 'Paint', '#8b93a8', smooth=40)
        sweep(m, line, TOP, 'Paint', DARK, smooth=40)
        first, second = (halves(line)) if line is side else ((line[:next(i for i, ((x, y), _) in enumerate(line) if y > 0)], -1), (line[next(i for i, ((x, y), _) in enumerate(line) if y > 0):], 1))
        for part, end in (first, second):
            col, feed = FEED[end]
            sweep(m, part, STRIP, 'Glow', col, caps=True, alpha=feed, smooth=60)
    # A white light where the two ends meet, and studs along the rails.
    for s in (1, -1):
        m.box((s * (HALF_W + 0.018), 0, 0.045), (0.024, 0.03, 0.012), 'Glow', '#ffffff', bevel=0.003, alpha=0)
        for y in (-0.75, -0.5, -0.25, 0.25, 0.5, 0.75):
            m.cyl((s * (HALF_W + 0.082), y * HALF_L, 0.048), 0.009, 0.005, 'Metal', CHROME, seg=14, bevel=0.0015)
    # The shell round it: a chrome lip, then the painted sides.
    all_ = ring()
    sweep(m, all_, [(WIDE, 0.040), (WIDE + 0.004, 0.050), (WIDE + 0.03, 0.050), (WIDE + 0.046, 0.040), (WIDE + 0.05, 0.02), (WIDE + 0.042, 0.004)], 'Metal', CHROME, closed=True, smooth=50)
    sweep(m, all_, [(WIDE + 0.042, 0.004), (WIDE + 0.03, -0.004), (WIDE + 0.03, -0.030)], 'Paint', DARK, closed=True, smooth=30)
    sweep(m, all_, [(WIDE + 0.03, -0.226), (WIDE + 0.022, -0.25), (WIDE - 0.02, -0.262), (0.0, -0.266)], 'Paint', DARK, closed=True, smooth=30)
    for s in (1, -1):
        flat = [((s * HALF_W, s * y), (s, 0)) for y in np.linspace(HALF_L - CORNER, CORNER - HALF_L, 9)]
        u = cell('Side')
        sweep(m, flat, [(WIDE + 0.03, -0.030), (WIDE + 0.03, -0.226)], 'Decal', '#ffffff', uv=u if s > 0 else (u[2], u[1], u[0], u[3]), smooth=1)
        end = [((HALF_W - CORNER + CORNER * math.cos(a), HALF_L - CORNER + CORNER * math.sin(a)), (math.cos(a), math.sin(a))) for a in np.linspace(0, math.pi / 2, 9)]
        end += [((-x, y), (-a, b)) for (x, y), (a, b) in reversed(end)]
        end = [((x * s, y * s), (a * s, b * s)) for (x, y), (a, b) in end]
        sweep(m, end, [(WIDE + 0.03, -0.030), (WIDE + 0.03, -0.226)], 'Paint', '#c81a10' if s > 0 else '#1246c8', smooth=40)
        col, feed = FEED[s]
        sweep(m, end, [(WIDE + 0.031, -0.12), (WIDE + 0.036, -0.124), (WIDE + 0.036, -0.132), (WIDE + 0.031, -0.136)], 'Glow', col, alpha=feed, smooth=60)
        # Light from under the table on the carpet.
        m.box((s * (HALF_W + 0.01), 0, -0.268), (0.02, HALF_L * 2 - 0.6, 0.012), 'Glow', '#c02cff', alpha=0)
    m.box((0, 0, -0.2), (HALF_W * 2 + 0.06, HALF_L * 2 + 0.05, 0.12), 'Paint', DARK)
    pockets(m)
    legs(m)
    for s in (1, -1):
        board(m, (0, s * (HALF_L + 0.40), 0.33), 0 if s > 0 else 180, 0.60, 0.20)
    board(m, (HALF_W + 0.41, 0, 0.40), -90, 0.84, 0.28)
    return m


def pockets(m):
    """Where the goals open: a slot along the whole straight part of each end, which the gates close all but a gap of."""
    for s in (1, -1):
        col, feed = FEED[s]
        y0, y1, w, low = HALF_L, HALF_L + WIDE, GATE + 0.004, -0.10
        q = lambda *c: m.quad([(x * s, y * s, z) for x, y, z in c], 'Paint', '#0b0b12')
        q((-w, y0, low), (w, y0, low), (w, y1, low), (-w, y1, low))
        q((w, y1, 0.042), (-w, y1, 0.042), (-w, y1, low), (w, y1, low))
        q((-w, y0, 0.0), (w, y0, 0.0), (w, y0, low), (-w, y0, low))
        for e in (1, -1):
            m.box((e * (w + 0.004), s * (y0 + y1) / 2, -0.03), (0.008, WIDE, 0.14), 'Paint', '#0b0b12')
        m.box((0, s * (y1 - 0.004), -0.035), (w * 2, 0.006, 0.02), 'Glow', col, alpha=feed)
        m.box((0, s * (y0 + WIDE / 2), low + 0.004), (w * 2, 0.02, 0.006), 'Glow', col, alpha=feed)


def legs(m):
    x, y = HALF_W - 0.15, HALF_L - 0.27
    for sx in (1, -1):
        for sy in (1, -1):
            c = '#c81a10' if sy > 0 else '#1246c8'
            m.slab([(-0.10, -0.12), (0.10, -0.12), (0.10, 0.12), (-0.10, 0.12)], 0.5, 'Paint', DARK, at((sx * x, sy * y, -0.77)), bevel=0.012)
            m.box((sx * x, sy * y, -0.50), (0.212, 0.252, 0.03), 'Paint', c, bevel=0.006)
            m.box((sx * x, sy * y, -0.42), (0.212, 0.252, 0.012), 'Paint', c, bevel=0.004)
            m.cyl((sx * x, sy * y, -0.795), 0.075, 0.05, 'Metal', CHROME, r2=0.05, seg=20, bevel=0.004)
    m.box((0, 0, -0.62), (0.10, HALF_L * 2 - 0.6, 0.06), 'Metal', '#5a6070', bevel=0.01)


def board(m, c, face, w, h):
    """A scoreboard on two posts. face: 0 = looks to -y."""
    old = m.place
    m.place = old @ at(c, (0, 0, face)) @ turn(-10)
    m.box((0, 0.018, 0), (w + 0.07, 0.05, h + 0.07), 'Paint', DARK, bevel=0.014, seg=3)
    m.quad([(-w / 2, -0.0085, -h / 2), (w / 2, -0.0085, -h / 2), (w / 2, -0.0085, h / 2), (-w / 2, -0.0085, h / 2)], 'Board', '#ffffff', uv=(0, 0, 1, 1), part=f'Board{int(w * 100)}')
    for s in (1, -1):
        m.box((s * (w / 2 + 0.019), -0.009, 0), (0.01, 0.008, h + 0.034), 'Glow', '#ffb21a', bevel=0.002, alpha=0)
        m.box((0, -0.009, s * (h / 2 + 0.012)), (w + 0.03, 0.008, 0.008), 'Glow', '#ffb21a', bevel=0.002, alpha=0)
        m.ball((s * (w / 2 + 0.02), 0.01, h / 2 + 0.045), 0.016, 'Glow', '#ff3a1c' if s < 0 else '#2a8aff', seg=14, alpha=0)
    m.quad([(w / 2, 0.0435, -h / 2), (-w / 2, 0.0435, -h / 2), (-w / 2, 0.0435, h / 2), (w / 2, 0.0435, h / 2)], 'Decal', '#ffffff', uv=cell('Panel'))
    m.place = old @ at(c, (0, 0, face))
    for s in (1, -1):
        m.tube([(s * w * 0.36, 0.05, 0.0), (s * w * 0.36, 0.055, -0.18), (s * w * 0.36, -0.04, c[2] * -1 + 0.02), (s * w * 0.36, -0.16, c[2] * -1 - 0.02)], 0.011, 'Metal', CHROME, seg=10, smooth_path=4)
    m.place = old


def Ice():
    """Flat, up to where the rails begin. The game draws everything on it (HockeyIce.shader)."""
    m = Model('Ice')
    bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv')
    f = bm.faces.new([bm.verts.new((x, y, 0)) for (x, y), _ in reversed(ring())])
    if f.normal.z < 0: f.normal_flip()
    for l in f.loops:
        l[lay].uv = (l.vert.co.x / (HALF_W * 2 + 0.3) + 0.5, l.vert.co.y / (HALF_L * 2 + 0.3) + 0.5)
    m.add(bm, 'Ice', '#ffffff', smooth=1, uv='own')
    return m


def Gate():
    """A piece of an end's rail, one metre long along x: the game stretches it from the corner to the goal."""
    m = Model('Gate')
    line = [((0, 0), (0, 1)), ((1, 0), (0, 1))]
    line.reverse()
    sweep(m, line, RAIL, 'Paint', '#8b93a8', smooth=40)
    sweep(m, line, TOP, 'Paint', DARK, smooth=40)
    sweep(m, line, STRIP, 'Glow', '#ffffff', alpha=1, smooth=60)
    return m


def Post():
    """Stands at each side of a goal."""
    m = Model('Post')
    m.box((0, WIDE / 2 + 0.001, 0.021), (0.03, WIDE + 0.008, 0.072), 'Metal', '#e4e9f2', bevel=0.007, seg=3)
    m.box((0, WIDE / 2 - 0.004, 0.058), (0.014, WIDE * 0.72, 0.008), 'Glow', '#ffffff', bevel=0.003, alpha=1)
    return m
