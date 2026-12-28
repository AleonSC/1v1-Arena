"""What stands about in the town, the train, the gems and whatever else moves. Magenta is painted over in the game with the first
colour a thing is given, cyan with the second (TownLook.cs). Every part is named after its Kind, with a number if there are several."""
from bench import *

ONE, TWO = '#ff00ff', '#00ffff'
GLASS, TYRE, CHROME, WARM, RED = '#2c4554', '#26262a', '#c9ced0', '#fff0c0', '#ff4a34'


def wheel(p, x, y, r, wide=0.34, hub='#d5d9da'):
    p.cyl((x, y, r), r, wide, 'Plain', TYRE, seg=18, rot=(0, 90, 0), bevel=0.05, gloss=0.2)
    s = 1 if x > 0 else -1
    p.cyl((x + s * wide * 0.46, y, r), r * 0.58, 0.06, 'Metal', hub, seg=14, rot=(0, 90, 0), bevel=0.02)
    p.ring((x + s * wide * 0.47, y, r), r * 0.62, 0.025, 'Metal', '#f0efe8', seg=18, sides=5, rot=(0, 90, 0))
    p.ball((x + s * wide * 0.52, y, r), (0.05, r * 0.2, r * 0.2), 'Metal', '#8c9294', seg=8)
    for k in range(5):
        a = k * 2 * math.pi / 5
        p.cyl((x + s * wide * 0.525, y + math.cos(a) * r * 0.38, r + math.sin(a) * r * 0.38), r * 0.09, 0.04, 'Metal', '#565c5f', seg=6, rot=(0, 90, 0))


def arched(outline, axles, r, z, low):
    """A side view with room for the wheels: its first line, along the bottom, goes up and round over each of them."""
    half = math.sqrt(r * r - (low - z) ** 2); a0 = math.asin((low - z) / r); arc = []
    for y in axles: arc += [(y - math.cos(a) * r, z + math.sin(a) * r) for a in np.linspace(a0, math.pi - a0, 9)]
    return outline[:1] + arc + outline[1:]


def plate(p, y, z, words, back='#f3ead8'):
    s = 1 if y > 0 else -1
    p.box((0, y, z), (0.62, 0.04, 0.2), 'Plain', back, bevel=0.015, seg=1); p.text(words, (0, y + s * 0.025, z), 0.15, 'Plain', '#26262a', deep=0.004, fine=1, rot=(90, 0, 180 if s > 0 else 0))


def mirror(p, x, y, z, col):
    s = 1 if x > 0 else -1
    p.tube([(x, y, z), (x + 0.14 * s, y - 0.03, z + 0.07)], 0.025, 'Metal', CHROME, seg=5); p.ball((x + 0.21 * s, y - 0.03, z + 0.12), (0.1, 0.06, 0.085), 'Plain', col, seg=10); p.ball((x + 0.21 * s, y + 0.01, z + 0.12), (0.08, 0.04, 0.066), 'Metal', '#dfe9ee', seg=10)


def shell(p, outline, wide, mat, col, narrow=0.0, from_=0.0, to=1.0, bevel=0.08):
    """A car's side view (y, z), as wide as told and narrower by `narrow` where it's highest."""
    bm = bmesh.new()
    rows = []
    for s in (-1, 1):
        rows.append([bm.verts.new((s * (wide - narrow * min(1.0, max(0.0, (z - from_) / (to - from_)))), y, z)) for y, z in outline])
    a, b = rows
    n = len(outline)
    bm.faces.new(a); bm.faces.new(b[::-1])
    for i in range(n): bm.faces.new((a[(i + 1) % n], a[i], b[i], b[(i + 1) % n]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.bevel(bm, geom=[e for e in bm.edges if e.calc_face_angle(0) > 0.35], offset=bevel, segments=2, affect='EDGES', profile=0.6)
    p.add(bm, mat, col, smooth=35)


def car(p):
    p.part = 'Car'
    shell(p, arched([(-2.9, 0.5), (2.9, 0.5), (2.95, 1.05), (2.75, 1.28), (1.9, 1.34), (-1.0, 1.32), (-2.75, 1.2), (-2.95, 0.95)], (-1.85, 1.85), 0.60, 0.5, 0.5), 1.36, 'Plain', ONE, bevel=0.07)
    p.box((0, 0, 0.82), (2.0, 5.2, 0.5), 'Plain', '#1d1d20')  # what there is to see behind the wheels
    shell(p, [(-0.95, 1.28), (2.05, 1.3), (1.55, 2.02), (-0.15, 2.06)], 1.22, 'Plain', ONE, 0.2, 1.3, 2.05, 0.1)
    shell(p, [(-0.74, 1.36), (1.8, 1.38), (1.42, 1.92), (-0.1, 1.95)], 1.245, 'Glass', GLASS, 0.2, 1.3, 2.05, 0.05)
    p.mesh([(-1.02, -0.93, 1.38), (1.02, -0.93, 1.38), (0.94, -0.24, 1.97), (-0.94, -0.24, 1.97)], [(0, 1, 2, 3)], 'Glass', GLASS, smooth=0)
    p.mesh([(1.02, 2.0, 1.4), (-1.02, 2.0, 1.4), (-0.94, 1.63, 1.94), (0.94, 1.63, 1.94)], [(0, 1, 2, 3)], 'Glass', GLASS, smooth=0)
    shell(p, [(0.54, 1.3), (0.70, 1.3), (0.67, 1.99), (0.57, 1.99)], 1.257, 'Plain', ONE, 0.2, 1.3, 2.05, 0.02)
    for y in (-2.96, 2.96): p.box((0, y, 0.78), (2.6, 0.2, 0.22), 'Metal', CHROME, bevel=0.07)
    p.box((0, -2.93, 1.02), (1.36, 0.08, 0.26), 'Metal', '#2b2d30', bevel=0.03)
    for k in range(9): p.box(((k - 4) * 0.14, -2.975, 1.02), (0.035, 0.04, 0.2), 'Metal', CHROME, bevel=0.01, seg=1)
    p.ring((0, -2.95, 1.02), 0.075, 0.02, 'Metal', '#e0b44c', seg=12, sides=5, rot=(90, 0, 0))
    plate(p, -3.07, 0.79, 'ST 107'); plate(p, 2.97, 1.0, 'ST 107')
    p.tube([(-1.12, 1.95, 1.34), (-1.16, 2.05, 2.35)], 0.014, 'Metal', CHROME, seg=4)
    for x in (-0.45, 0.35): p.tube([(x, -0.99, 1.38), (x + 0.42, -0.70, 1.62)], 0.018, 'Plain', TYRE, seg=4)
    p.cyl((0.7, 2.95, 0.56), 0.07, 0.36, 'Metal', '#8c9294', seg=9, rot=(90, 0, 0)); p.cyl((0.7, 3.135, 0.56), 0.05, 0.01, 'Plain', '#111111', seg=9, rot=(90, 0, 0))
    for x in (-0.98, 0.98):
        p.ball((x, -2.92, 1.04), (0.19, 0.08, 0.17), 'Glow', WARM, seg=12); p.ring((x, -2.95, 1.04), 0.19, 0.03, 'Metal', CHROME, seg=16, sides=5, rot=(90, 0, 0)); p.box((x, 2.9, 1.04), (0.34, 0.1, 0.18), 'Glow', RED, bevel=0.03); p.box((x, 2.89, 1.04), (0.42, 0.08, 0.26), 'Metal', CHROME, bevel=0.03)
        s = 1 if x > 0 else -1
        p.box((1.33 * s, -2.72, 0.92), (0.06, 0.2, 0.1), 'Glow', '#ffa030', bevel=0.02, seg=1); mirror(p, 1.24 * s, -0.72, 1.36, ONE)
        for y in (-1.85, 1.85):
            wheel(p, x * 1.24, y, 0.5)
            p.tube([(1.375 * s, y - math.cos(a) * 0.62, 0.5 + math.sin(a) * 0.62) for a in np.linspace(0, math.pi, 13)], 0.035, 'Metal', CHROME, seg=5)
        for y in (-0.92, 0.55, 1.14): p.box((1.362 * s, y, 0.98), (0.012, 0.028, 0.68), 'Plain', '#2a2422')
        for y in (0.38, 0.98): p.box((x * 1.40, y, 1.2), (0.05, 0.2, 0.05), 'Metal', CHROME, bevel=0.015)
        p.box((x * 1.385, 0, 0.7), (0.05, 2.4, 0.07), 'Metal', CHROME, bevel=0.01); p.box((x * 1.388, 0, 1.08), (0.02, 5.2, 0.035), 'Plain', TWO)
    p.box((0, 0, 0.6), (2.2, 5.4, 0.08), 'Metal', '#33302e')


def van(p):
    p.part = 'Van'
    shell(p, arched([(-3.2, 0.56), (3.2, 0.56), (3.2, 2.95), (3.05, 3.06), (-1.35, 3.06), (-2.2, 1.95), (-3.1, 1.72), (-3.25, 1.4)], (-2.0, 2.0), 0.66, 0.54, 0.56), 1.46, 'Plain', ONE, 0.08, 1.4, 3.06, 0.09)
    p.box((0, 0, 0.95), (2.1, 5.8, 0.6), 'Plain', '#1d1d20')
    plate(p, -3.33, 0.84, 'ICE 1'); plate(p, 3.33, 0.84, 'ICE 1')
    p.box((0, -3.2, 1.3), (1.2, 0.08, 0.3), 'Metal', '#2b2d30', bevel=0.03)
    for k in range(4): p.box((0, -3.25, 1.2 + k * 0.07), (1.1, 0.03, 0.025), 'Metal', CHROME)
    p.mesh([(-1.18, -2.19, 2.02), (1.18, -2.19, 2.02), (1.12, -1.46, 2.92), (-1.12, -1.46, 2.92)], [(0, 1, 2, 3)], 'Glass', GLASS, smooth=0)
    for s in (-1, 1):
        q = [(1.462 * s, -1.95, 1.72), (1.462 * s, -0.62, 1.72), (1.42 * s, -0.62, 2.72), (1.43 * s, -1.4, 2.72)]
        p.mesh(q, [(0, 1, 2, 3) if s > 0 else (3, 2, 1, 0)], 'Glass', GLASS, smooth=0)
        p.box((1.46 * s, 1.35, 1.9), (0.06, 3.0, 1.25), 'Card', '#fff6e4', bevel=0.02)
        p.text('ICE CREAM', (1.5 * s, 1.35, 2.05), 0.46, 'Plain', TWO, deep=0.02, fine=1, rot=(90, 0, 90 * s))
        p.box((1.47 * s, 0, 1.02), (0.05, 6.1, 0.16), 'Plain', TWO, bevel=0.02)
        for y in (-2.0, 2.0): wheel(p, 1.3 * s, y, 0.54, 0.36); p.tube([(1.47 * s, y - math.cos(a) * 0.68, 0.54 + math.sin(a) * 0.68) for a in np.linspace(0, math.pi, 13)], 0.04, 'Metal', CHROME, seg=5)
        mirror(p, 1.46 * s, -1.98, 1.78, ONE); p.box((1.463 * s, -0.55, 1.6), (0.012, 0.03, 1.8), 'Plain', '#2a2422'); p.box((1.49 * s, -0.78, 1.5), (0.05, 0.22, 0.05), 'Metal', CHROME, bevel=0.015)
        p.ring((0.95 * s, -3.23, 1.22), 0.2, 0.03, 'Metal', CHROME, seg=16, sides=5, rot=(90, 0, 0))
        n = 10  # what keeps the sun off the counter
        for k in range(n):
            y0, y1 = -0.2 + 3.1 * k / n, -0.2 + 3.1 * (k + 1) / n; q = [(1.42 * s, y0, 2.98), (1.42 * s, y1, 2.98), (1.86 * s, y1, 2.72), (1.86 * s, y0, 2.72)]
            p.mesh(q, [(0, 1, 2, 3), (3, 2, 1, 0)], 'Cloth', (TWO, '#fff6e4')[k % 2], smooth=0); p.mesh([q[3], q[2], (1.87 * s, y1, 2.6), (1.87 * s, (y0 + y1) / 2, 2.53), (1.87 * s, y0, 2.6)], [(0, 1, 2, 3, 4), (4, 3, 2, 1, 0)], 'Cloth', (TWO, '#fff6e4')[k % 2], smooth=0)
        p.ball((0.95 * s, -3.2, 1.22), (0.2, 0.08, 0.2), 'Glow', WARM, seg=12); p.box((1.2 * s, 3.2, 1.2), (0.2, 0.1, 0.4), 'Glow', RED, bevel=0.03)
    p.box((0, -3.22, 0.84), (2.8, 0.2, 0.26), 'Metal', CHROME, bevel=0.07); p.box((0, 3.22, 0.84), (2.8, 0.2, 0.26), 'Metal', CHROME, bevel=0.07)
    p.box((0, 3.2, 2.2), (2.2, 0.06, 1.0), 'Glass', GLASS, bevel=0.03); p.box((0, 3.24, 1.9), (0.06, 0.06, 1.8), 'Plain', '#7d7a78')
    p.cyl((0, 0.7, 3.3), 0.16, 0.6, 'Card', '#dba55e', r2=0.42, seg=14)
    for k in range(3): p.ring((0, 0.7, 3.16 + k * 0.15), 0.22 + 0.066 * k, 0.018, 'Card', '#b98242', seg=14, sides=4)
    for k in range(14): a = k * 2.4; p.box((math.cos(a) * 0.36, 0.7 + math.sin(a) * 0.36, 3.86 + 0.12 * chance(k)), (0.09, 0.03, 0.03), 'Plain', pick(['#e0303a', '#3b76c4', '#f1c33c', '#5fa35a'], k), bevel=0.01, seg=1, rot=(0, 40, k * 71))
    p.ball((0, 0.7, 3.72), 0.42, 'Plain', '#ffd9e2', seg=16); p.ball((0, 0.7, 4.12), 0.13, 'Plain', '#e0303a', seg=10)
    p.box((0, 0, 0.63), (2.3, 5.8, 0.08), 'Metal', '#33302e')


def engine(p):
    p.part = 'Engine'
    red = '#d5352a'
    shell(p, arched([(-2.85, 0.56), (2.85, 0.56), (2.85, 1.9), (-0.55, 1.95), (-0.55, 2.7), (-0.75, 2.8), (-2.35, 2.8), (-2.85, 1.75)], (-1.8, 1.7), 0.66, 0.54, 0.56), 1.48, 'Plain', red, 0.06, 1.4, 2.8, 0.08)
    p.box((0, 0, 0.95), (2.1, 5.2, 0.6), 'Plain', '#1d1d20'); plate(p, -2.99, 0.82, 'FIRE 1'); plate(p, 2.99, 0.82, 'FIRE 1')
    p.box((0, -2.86, 1.34), (1.3, 0.08, 0.36), 'Metal', '#2b2d30', bevel=0.03)
    for k in range(5): p.box((0, -2.91, 1.22 + k * 0.06), (1.2, 0.03, 0.025), 'Metal', CHROME)
    p.ball((0, -2.92, 1.72), (0.14, 0.14, 0.12), 'Metal', '#e0b44c', seg=12)
    p.mesh([(-1.2, -2.86, 1.82), (1.2, -2.86, 1.82), (1.14, -2.42, 2.66), (-1.14, -2.42, 2.66)], [(0, 1, 2, 3)], 'Glass', GLASS, smooth=0)
    for s in (-1, 1):
        q = [(1.47 * s, -2.55, 1.78), (1.47 * s, -0.8, 1.78), (1.43 * s, -0.8, 2.6), (1.43 * s, -2.2, 2.6)]
        p.mesh(q, [(0, 1, 2, 3) if s > 0 else (3, 2, 1, 0)], 'Glass', GLASS, smooth=0)
        for k in range(3): p.box((1.48 * s, 0.05 + k * 0.92, 1.42), (0.05, 0.8, 0.62), 'Metal', '#b9bec0', bevel=0.03)
        p.box((1.48 * s, 0, 0.92), (0.05, 5.5, 0.14), 'Plain', '#f7e9c0', bevel=0.02)
        for y in (-1.8, 1.7): wheel(p, 1.32 * s, y, 0.54, 0.38, '#e8d28a'); p.tube([(1.49 * s, y - math.cos(a) * 0.68, 0.54 + math.sin(a) * 0.68) for a in np.linspace(0, math.pi, 13)], 0.04, 'Metal', CHROME, seg=5)
        mirror(p, 1.47 * s, -2.5, 1.84, red); p.box((1.483 * s, -0.68, 1.6), (0.012, 0.03, 1.6), 'Plain', '#5a1712'); p.box((1.51 * s, -0.9, 1.6), (0.05, 0.22, 0.05), 'Metal', CHROME, bevel=0.015)
        for k in range(3):
            for j in range(5): p.box((1.51 * s, 0.05 + k * 0.92, 1.2 + j * 0.11), (0.02, 0.76, 0.02), 'Metal', '#8c9294')
        p.tube([(1.2 * s, -0.4, 1.98), (1.2 * s, -0.4, 2.2), (1.2 * s, 2.7, 2.2), (1.2 * s, 2.7, 1.93)], 0.035, 'Metal', CHROME, seg=6)
        p.ring((0.98 * s, -2.91, 1.18), 0.19, 0.03, 'Metal', CHROME, seg=16, sides=5, rot=(90, 0, 0))
        p.ball((0.98 * s, -2.88, 1.18), (0.19, 0.08, 0.19), 'Glow', WARM, seg=12); p.ball((0.62 * s, -1.6, 2.98), (0.22, 0.22, 0.2), 'Glow', '#4aa8ff' if s > 0 else RED, seg=12)
        # The ladder.
        p.tube([(0.42 * s, -1.9, 3.12), (0.42 * s, 2.8, 2.3)], 0.06, 'Metal', '#e4e8e9', seg=6)
    for k in range(10):
        t = (k + 0.5) / 10
        p.tube([(-0.42, -1.9 + 4.7 * t, 3.12 - 0.82 * t), (0.42, -1.9 + 4.7 * t, 3.12 - 0.82 * t)], 0.045, 'Metal', '#e4e8e9', seg=5)
    p.box((0, 2.2, 2.1), (0.9, 0.14, 0.5), 'Metal', '#8c9294', bevel=0.03)
    p.cyl((0, 0.8, 2.08), 0.42, 1.2, 'Cloth', '#e2cf9c', seg=16, rot=(0, 90, 0)); p.cyl((0, 0.8, 2.08), 0.16, 1.4, 'Metal', '#b9332b', seg=10, rot=(0, 90, 0))
    for y in (-2.9, 2.9): p.box((0, y, 0.82), (2.86, 0.16, 0.28), 'Metal', CHROME, bevel=0.06)
    p.box((0, 0, 0.63), (2.4, 5.2, 0.08), 'Metal', '#33302e')


def bench_(p):
    p.part = 'Bench'
    for k in range(4): p.box((0, -0.5 + k * 0.28, 0.86), (3.1, 0.22, 0.1), 'Wood', '#a9703c', bevel=0.03, seg=1)
    for k in range(3): p.box((0, 0.58 + k * 0.06, 1.14 + k * 0.28), (3.1, 0.09, 0.22), 'Wood', '#a9703c', bevel=0.03, seg=1, rot=(-12, 0, 0))
    for x in (-1.3, 1.3):
        p.tube([(x, -0.62, 0.0), (x, -0.56, 0.45), (x, -0.5, 0.78), (x, 0.5, 0.78), (x, 0.72, 1.78)], 0.065, 'Metal', '#2f4a3c', seg=7)
        p.tube([(x, 0.62, 0.0), (x, 0.42, 0.78)], 0.065, 'Metal', '#2f4a3c', seg=7); p.tube([(x, -0.55, 0.78), (x, -0.58, 1.18), (x, 0.56, 1.22)], 0.055, 'Metal', '#2f4a3c', seg=7)


def stall(p):
    p.part = 'Stall'
    for x in (-1.85, 1.85):
        for y in (-1.32, 1.32): p.cyl((x, y, 1.75), 0.08, 3.5, 'Wood', '#c9a877', seg=8)
    n = 8
    for i in range(n):
        x0, x1 = (i / n - 0.5) * 4, ((i + 1) / n - 0.5) * 4
        c = (ONE, '#fff6e4')[i % 2]
        for s in (-1, 1):
            q = [(x0, 1.5 * s, 3.2), (x1, 1.5 * s, 3.2), (x1, 0, 3.86), (x0, 0, 3.86)]
            p.mesh(q, [(0, 1, 2, 3) if s < 0 else (3, 2, 1, 0)], 'Cloth', c, smooth=0); p.mesh([(a, b, z - 0.03) for a, b, z in q], [(3, 2, 1, 0) if s < 0 else (0, 1, 2, 3)], 'Cloth', '#c9b79a', smooth=0)
            b = [(x0, 1.5 * s, 2.9)] + [(x0 + (x1 - x0) * k / 4, 1.5 * s, 2.9 - 0.13 * math.sin(math.pi * k / 4)) for k in range(1, 4)] + [(x1, 1.5 * s, 2.9), (x1, 1.5 * s, 3.2), (x0, 1.5 * s, 3.2)]
            p.mesh(b, [tuple(range(7)), tuple(range(6, -1, -1))], 'Cloth', c, smooth=0)
    p.box((0, -0.2, 1.5), (3.7, 1.7, 0.12), 'Wood', '#b98a56', bevel=0.03, seg=1)
    for s in (-1, 1): p.tube([(-1.85, 1.32 * s, 3.3), (1.85, 1.32 * s, 3.3)], 0.05, 'Wood', '#c9a877', seg=6)
    p.box((0, -1.0, 1.32), (3.6, 0.05, 0.3), 'Wood', '#c9a877', bevel=0.02, seg=1)
    for k in range(9):
        x = (k - 4) * 0.42  # little flags along the counter
        p.mesh([(x - 0.17, -1.09, 1.46), (x + 0.17, -1.09, 1.46), (x, -1.1, 1.16)], [(0, 1, 2), (2, 1, 0)], 'Cloth', (ONE, '#fff6e4')[k % 2], smooth=0)
    p.cyl((1.55, 0.35, 1.62), 0.16, 0.12, 'Metal', '#8c9294', seg=12); p.cyl((1.55, 0.35, 1.76), 0.03, 0.2, 'Metal', '#8c9294', seg=6); p.cyl((1.55, 0.35, 1.87), 0.22, 0.04, 'Metal', '#e0b44c', r2=0.26, seg=14)
    p.tube([(0, 0, 3.8), (0, 0, 3.3)], 0.015, 'Metal', '#2f3b3a', seg=4); p.cyl((0, 0, 3.24), 0.2, 0.16, 'Metal', '#2f4a3c', r2=0.06, seg=12); p.ball((0, 0, 3.15), 0.09, 'Glow', '#ffe2a0', seg=8)
    for x in (-1.5, 1.5): p.box((x, -0.2, 0.72), (0.14, 1.4, 1.44), 'Wood', '#9d7448', bevel=0.03, seg=1)
    for k in range(4):
        x = -1.35 + k * 0.9
        p.box((x, -0.35, 1.68), (0.78, 1.05, 0.24), 'Wood', '#d0a46a', bevel=0.02, seg=1)
        c = ('#e0442f', '#f2a430', '#7fb441', '#8a4a9c')[k]
        for i in range(14):
            top = i > 8; q = (x + ((i - 9) % 2 - 0.5) * 0.24, -0.35 + ((i - 9) // 2 - 1) * 0.28, 2.0) if top else (x + (i % 3 - 1) * 0.23, -0.35 + (i // 3 - 1) * 0.3, 1.84 + 0.04 * (i % 2))
            p.ball(q, (0.135, 0.135, 0.125), 'Plain', shade(c, 0.86 + 0.28 * chance(k, i)), seg=9); p.tube([(q[0], q[1], q[2] + 0.1), (q[0] + 0.02, q[1], q[2] + 0.17)], 0.014, 'Plain', '#5a4330', seg=4)
        p.tube([(x + 0.25, 0.16, 1.7), (x + 0.25, 0.16, 2.2)], 0.012, 'Wood', '#9d7448', seg=4); p.box((x + 0.25, 0.14, 2.26), (0.3, 0.02, 0.2), 'Card', '#fff6e4', bevel=0.01, seg=1); p.box((x + 0.25, 0.125, 2.26), (0.16, 0.01, 0.03), 'Card', '#b9332b')


def crown(p, balls, col, seed, faces, flakes, size, blooms=None):
    """Leaves in clumps, each light above and dark below, with single ones sticking out where nothing covers them. blooms: how many flowers, and their colour."""
    low, high = min(c[2] - r for c, r in balls), max(c[2] + r for c, r in balls)
    dark, light = shade(col, 0.50), mix(shade(col, 1.22), '#ffe27a', 0.16)
    def paint(c, r):
        return lambda v: mix(dark, light, 0.42 * (v.z - low) / (high - low) + 0.5 * min(1.0, max(0.0, (v.z - c[2]) / r * 0.5 + 0.5)) + 0.16 * rough(v, 0.5, seed))
    for c, r in balls: p.add_mesh(kit.melt([(Vector(c), r)], r * 0.24, 2, faces, r * 0.17), 'Leaf', paint(c, r), smooth=60)
    def bare(k, n):
        """The k-th spot out of n that's spread over all of the clumps, and which way is out there; or nothing, if it's inside another."""
        c, r = balls[k % len(balls)]; i = k // len(balls); m = max(1, n // len(balls))
        z = 1 - 1.7 * (i + 0.5) / m; a = i * 2.39996 + k * 1.3; d = Vector((math.cos(a) * math.sqrt(1 - z * z), math.sin(a) * math.sqrt(1 - z * z), z)); q = Vector(c) + d * r
        return (q, d) if all((q - Vector(c2)).length > r2 * 0.97 for c2, r2 in balls if c2 is not c) else None
    v, f, tone = [], [], []
    for k in range(flakes):
        got = bare(k, flakes)
        if not got: continue
        q, d = got; side = d.cross(Vector((0.3, 0.2, 1))).normalized(); up = side.cross(d); a = chance(seed, k) * 6.28
        along_, across = up * math.cos(a) + side * math.sin(a), side * math.cos(a) - up * math.sin(a); w = size * (0.7 + 0.6 * chance(seed, k, 1)); tip = (along_ + d * 0.38) * w; n = len(v)
        v += [q - d * 0.05, q + tip * 0.5 + across * w * 0.32, q + tip, q + tip * 0.5 - across * w * 0.32]; f.append((n, n + 1, n + 2, n + 3))
    p.mesh(v, f, 'Leaf', lambda q: mix(shade(col, 0.72), mix(shade(col, 1.36), '#ffe27a', 0.2), 0.75 * (q.z - low) / (high - low) + 0.35 * chance(round(q.x, 1), round(q.y, 1))), smooth=0)
    for k in range(blooms[0] * 3 if blooms else 0):
        got = bare(k + 7, blooms[0] * 3)
        if not got or got[1].z < -0.2: continue
        q, d = got; side = d.cross(Vector((0.3, 0.2, 1))).normalized(); up = side.cross(d); o = q + d * 0.05
        star = [o + d * 0.03] + [o + (side * math.cos(a) + up * math.sin(a)) * (0.14 if j % 2 else 0.07) + d * (0.05 if j % 2 else 0.0) for j, a in enumerate(np.linspace(0, 2 * math.pi, 10, endpoint=False))]
        p.mesh(star, [(0, 1 + j, 1 + (j + 1) % 10) for j in range(10)], 'Leaf', shade(blooms[1], 0.85 + 0.3 * chance(k)), smooth=0); p.ball(o + d * 0.045, 0.04, 'Leaf', '#ffd34d', seg=4)


def bough(a, r, z, drop, wide):
    """One of a pine's: a roof of needles that comes down and out, in three jags."""
    out, side = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0)); v = [Vector((0, 0, z)) + out * 0.08]
    for t, w in ((0.42, 0.62), (0.40, 0.40), (0.74, 0.86), (0.70, 0.50)):
        mid = out * r * t + Vector((0, 0, z - drop * t ** 1.3)); v += [mid + side * wide * w - Vector((0, 0, wide * w * 0.42)), mid + Vector((0, 0, 0.05)), mid - side * wide * w - Vector((0, 0, wide * w * 0.42))]
    v.append(out * r + Vector((0, 0, z - drop)))
    f = [(0, 1, 2), (0, 2, 3), (4, 7, 8, 5), (5, 8, 9, 6), (10, 13, 11), (11, 13, 12)]
    return v, f + [(1, 4, 5, 2), (2, 5, 6, 3), (7, 10, 11, 8), (8, 11, 12, 9)]


def plants(p):
    for i, col in enumerate(('#5f9a3c', '#86a83a', '#d98a34')):
        p.part = f'Oak{i}'
        bark = lambda v: mix('#4e3826', '#8a6a4a', 0.5 + 0.5 * math.sin(math.atan2(v.y, v.x) * 7 + 2.0 * rough(v, 0.7, 4)) * 0.7 + 0.3 * rough(v, 0.4, 6))
        p.lathe([(0.62, 0), (0.42, 0.22), (0.33, 0.7), (0.28, 1.8), (0.33, 2.6), (0.2, 4.2)], 'Wood', bark, seg=20, wave=lambda a, t: 1 + 0.12 * math.sin(a * 3 + i) + 0.05 * math.sin(a * 7) + 0.25 * max(0, math.cos(a * 5 + i)) * max(0, 0.10 - t) * 10)
        for a in (0.4, 2.4, 4.4): p.tube([(0, 0, 1.9), (math.cos(a + i) * 0.6, math.sin(a + i) * 0.6, 2.7), (math.cos(a + i) * 1.25, math.sin(a + i) * 1.25, 3.5)], [0.2, 0.14, 0.08], 'Wood', bark, seg=8, smooth_path=2)
        p.ring((0.0, -0.31, 1.55), 0.1, 0.035, 'Wood', '#4e3826', seg=10, sides=5, rot=(84, 0, 0)); p.cyl((0, -0.29, 1.55), 0.08, 0.04, 'Wood', '#2c1f15', seg=10, rot=(84, 0, 0))
        b = [((0, 0, 4.6), 1.45), ((0.15, 0.1, 5.75), 1.05)]
        b += [((math.cos(a) * 1.35, math.sin(a) * 1.35, 3.75 + 0.5 * chance(i, a)), 0.92 + 0.2 * chance(i, a, 2)) for a in np.arange(i, i + 6.0, 1.05)]
        b += [((math.cos(a) * 0.95, math.sin(a) * 0.95, 4.95 + 0.4 * chance(i, a, 4)), 0.80 + 0.2 * chance(i, a, 5)) for a in np.arange(i + 0.5, i + 6.2, 1.4)]
        crown(p, b, col, i, 110, 1500, 0.40)
    p.part = 'Pine'
    p.lathe([(0.42, 0), (0.3, 0.2), (0.25, 1.2), (0.1, 6.6)], 'Wood', worn('#5a4330', 0.25, 0.4), seg=10)
    for k in range(8):
        n = 13 - k; r = 1.9 * (1 - k / 8.6) ** 0.9; z = 2.05 + k * 0.72
        for j in range(n):
            a = (j + 0.5 * (k % 2) + 0.25 * (chance(k, j) - 0.5)) * 2 * math.pi / n; long = r * (0.88 + 0.22 * chance(k, j, 1)); v, f = bough(a, long, z, 0.95 - 0.06 * k, 0.62 * long / (n * 0.19))
            tone = 0.85 + 0.3 * chance(k, j, 2)
            paint = lambda q, r=r, tone=tone: mix(shade('#23502f', tone), shade('#69a24e', tone), min(1.0, math.hypot(q.x, q.y) / r) ** 1.6)
            p.mesh(v, f, 'Leaf', paint, smooth=20); p.mesh([q - Vector((0, 0, 0.03)) for q in v], [q[::-1] for q in f], 'Leaf', '#1d4228', smooth=20)
    p.cyl((0, 0, 7.35), 0.17, 0.9, 'Leaf', '#4b8a48', r2=0.01, seg=7)
    for k in range(9):
        a = k * 2.4; z = 2.2 + 0.42 * k; r = 1.25 * (1 - k / 11)
        p.ball((math.cos(a) * r, math.sin(a) * r, z - 0.72), (0.07, 0.07, 0.14), 'Wood', '#8a5d34', seg=7)
    for i, col in enumerate(('#6a9c40', '#4f8a4c')):
        p.part = f'Bush{i}'
        b = [((0, 0, 0.82), 0.72)] + [((math.cos(a) * 0.62, math.sin(a) * 0.62, 0.48 + 0.22 * chance(i, a, 7)), 0.56 + 0.1 * chance(i, a, 8)) for a in np.arange(i, i + 6.0, 1.2)]
        crown(p, b, col, i + 5, 90, 520, 0.24, ((26, 20)[i], ('#ff8fb0', '#e8404a')[i]))


def tufts(p):
    for i in range(3):
        p.part = f'Tuft{i}'
        n = (6, 9, 5)[i]
        for k in range(n):
            a = k * 2.4 + i; r = 0.05 + 0.16 * chance(i, k); h = (0.28, 0.42, 0.22)[i] * (0.7 + 0.6 * chance(i, k, 2)); w = 0.035
            c = Vector((math.cos(a) * r, math.sin(a) * r, 0)); s = Vector((-math.sin(a * 1.7), math.cos(a * 1.7), 0)) * w; tip = c * (1.8 + chance(i, k, 3)) + Vector((0, 0, h))
            mid = c * 1.15 + Vector((0, 0, h * 0.55))
            p.mesh([c - s, c + s, mid + s * 0.8, tip, mid - s * 0.8], [(0, 1, 2, 3, 4), (4, 3, 2, 1, 0)], 'Flock', lambda v: mix('#5c8a30', '#a5c955', v.z / 0.42), smooth=0)
        if i == 2:
            for k, c in enumerate(('#ffffff', '#ffe05a')):
                x, y = (0.12, 0.05) if k == 0 else (-0.1, -0.1); h = 0.4 - k * 0.1
                p.tube([(x * 0.5, y * 0.5, 0), (x, y, h)], 0.012, 'Flock', '#6c9a38', seg=3, caps=False)
                p.cyl((x, y, h), 0.085, 0.02, 'Leaf', c, seg=7); p.ball((x, y, h + 0.015), 0.035, 'Leaf', '#f1b52c', seg=5)


def lamp(p):
    p.part = 'Lamp'
    iron = '#2f3b3a'
    p.lathe([(0.34, 0), (0.34, 0.14), (0.22, 0.24), (0.18, 0.62), (0.1, 0.72), (0.085, 4.1), (0.12, 4.2), (0.1, 4.45), (0.0, 4.6)], 'Metal', iron, seg=12)
    p.tube([(-0.78, 0, 4.42), (-0.4, 0, 4.2), (0, 0, 4.12), (0.4, 0, 4.2), (0.78, 0, 4.42)], 0.05, 'Metal', iron, seg=7, smooth_path=3)
    for x in (-0.78, 0.78):
        p.cyl((x, 0, 4.46), 0.13, 0.08, 'Metal', iron, seg=10); p.cyl((x, 0, 4.7), 0.15, 0.4, 'Glow', '#ffe2a0', r2=0.24, seg=10); p.cyl((x, 0, 4.98), 0.3, 0.2, 'Metal', iron, r2=0.05, seg=10); p.ball((x, 0, 5.1), 0.05, 'Metal', iron, seg=6)
        for k in range(4): a = k * math.pi / 2 + 0.785; p.tube([(x + math.cos(a) * 0.155, math.sin(a) * 0.155, 4.5), (x + math.cos(a) * 0.245, math.sin(a) * 0.245, 4.9)], 0.014, 'Metal', iron, seg=4)
        p.tube([(x * 0.62, 0, 4.18), (x * 0.62, 0, 3.86)], 0.012, 'Metal', iron, seg=4)  # with flowers under it
        p.ball((x * 0.62, 0, 3.72), (0.2, 0.2, 0.15), 'Wood', '#6b4a2f', seg=10)
        for k in range(16):
            a, d = k * 2.4, 0.05 + 0.18 * chance(k, x); q = (x * 0.62 + math.cos(a) * d, math.sin(a) * d, 3.84 + 0.08 * chance(k, 2) - d * 0.5)
            p.ball(q, 0.085 if k % 2 else 0.06, 'Leaf', '#4f8a3c' if k % 2 else pick(['#e8455a', '#ffd34d', '#ffffff', '#e77bc0'], k), seg=6)
    for z, r in ((0.78, 0.12), (1.0, 0.11), (3.4, 0.11)): p.ring((0, 0, z), r, 0.025, 'Metal', '#c9a24a' if z == 1.0 else iron, seg=12, sides=5)
    for k in range(8): a = k * math.pi / 4; p.tube([(math.cos(a) * 0.21, math.sin(a) * 0.21, 0.26), (math.cos(a) * 0.175, math.sin(a) * 0.175, 0.62)], 0.02, 'Metal', iron, seg=4)


def figures(p):
    """People as they come in a box of six: painted, a bit stiff, glued to a round foot."""
    skin = ('#eeb98f', '#c98a5e', '#8d5a3a', '#f3c9a4')
    hair = ('#4a2f1e', '#1f1a18', '#c98a35', '#b9b4ac')
    for i in range(4):
        p.part = f'Figure{i}'
        s = skin[i]
        p.cyl((0, 0, 0.05), 0.5, 0.1, 'Plain', '#6f9c3e', seg=20, bevel=0.03)
        lady = i in (1, 3)
        if lady:
            p.lathe([(0.42, 0.62), (0.36, 1.0), (0.24, 1.42), (0.2, 1.5)], 'Plain', TWO, seg=14)
            for x in (-0.11, 0.11): p.tube([(x, 0, 0.66), (x, 0, 0.18)], [0.085, 0.07], 'Plain', s, seg=8); p.ball((x, -0.06, 0.16), (0.09, 0.17, 0.08), 'Plain', '#5a2f26', seg=10); p.box((x, 0.06, 0.115), (0.09, 0.08, 0.05), 'Plain', '#33201a')
            p.ring((0, 0, 0.66), 0.415, 0.025, 'Plain', shade('#ffffff', 0.95), seg=18, sides=5); p.ring((0, 0, 1.44), 0.225, 0.04, 'Plain', '#4a2f26', seg=16, sides=5)
        else:
            for x in (-0.13, 0.13): p.tube([(x, 0, 1.38), (x * 1.1, 0.02, 0.8), (x * 1.15, 0, 0.2)], [0.16, 0.13, 0.11], 'Plain', TWO, seg=9); p.ball((x * 1.15, -0.07, 0.17), (0.11, 0.2, 0.09), 'Plain', '#4a3022', seg=10); p.box((x * 1.15, -0.07, 0.115), (0.2, 0.36, 0.045), 'Plain', '#1f1814', bevel=0.02, seg=1); p.ring((x * 1.15, 0, 0.27), 0.115, 0.022, 'Plain', TWO, seg=10, sides=5)
            p.ring((0, 0, 1.42), 0.235, 0.035, 'Plain', '#3a2418', seg=16, sides=5); p.box((0, -0.255, 1.42), (0.09, 0.03, 0.08), 'Metal', '#e0b44c', bevel=0.01, seg=1)
        p.soft([((0, 1.42, 0), (0, 2.1, 0), 0.21, 0.25), ((-0.2, 2.12, 0), (0.2, 2.12, 0), 0.13, 0.13)], 'Plain', ONE, voxel=0.05, faces=220)
        poses = [((-0.32, 1.65), (-0.3, 1.25), (0.42, 1.7), (0.62, 2.1)), ((-0.36, 1.7), (-0.2, 1.42), (0.36, 1.7), (0.2, 1.42)), ((-0.34, 1.65), (-0.36, 1.25), (0.34, 1.65), (0.36, 1.25)), ((-0.36, 1.66), (-0.42, 1.28), (0.44, 1.9), (0.5, 2.42))][i]
        for (ex, ez), (hx, hz), sg in ((poses[0], poses[1], -1), (poses[2], poses[3], 1)):
            p.tube([(0.24 * sg, 0, 2.12), (ex, 0.02, ez), (hx, -0.14, hz)], [0.1, 0.085, 0.075], 'Plain', ONE, seg=8, smooth_path=3); p.ball((hx, -0.17, hz), (0.085, 0.075, 0.1), 'Plain', s, seg=10); p.ball((hx - 0.055 * sg, -0.215, hz + 0.03), (0.03, 0.035, 0.055), 'Plain', s, seg=6)
            for j in range(3): p.ball((hx + (j - 1) * 0.045, -0.2, hz + (0.085 if hz > 1.9 else -0.085)), (0.024, 0.03, 0.05), 'Plain', s, seg=6)
            w = Vector((hx, -0.14, hz)); e = Vector((ex, 0.02, ez)); p.tube([w.lerp(e, 0.10), w.lerp(e, 0.24)], 0.094, 'Plain', '#fff6e4', seg=8)
        p.cyl((0, 0, 2.3), 0.09, 0.2, 'Plain', s, seg=8); p.ball((0, -0.01, 2.6), (0.22, 0.23, 0.27), 'Plain', s, seg=14)
        for x in (-0.085, 0.085):
            p.ball((x, -0.205, 2.635), (0.042, 0.02, 0.052), 'Plain', '#ffffff', seg=8); p.ball((x, -0.222, 2.632), (0.025, 0.012, 0.034), 'Plain', '#201c1a', seg=7)
            p.tube([(x - 0.045, -0.212, 2.70), (x, -0.224, 2.715), (x + 0.045, -0.212, 2.70)], 0.011, 'Plain', shade(hair[i if i != 3 else 2], 0.7), seg=4)
            p.ball((x * 2.6, 0.0, 2.6), (0.035, 0.05, 0.065), 'Plain', shade(s, 0.95), seg=7); p.ball((x * 1.5, -0.19, 2.545), (0.04, 0.015, 0.03), 'Plain', mix(s, '#e8655a', 0.35), seg=7)
        p.ball((0, -0.24, 2.575), (0.034, 0.04, 0.036), 'Plain', shade(s, 0.93), seg=8)
        p.tube([(-0.06, -0.212, 2.492), (0, -0.226, 2.472), (0.06, -0.212, 2.492)], 0.011, 'Plain', '#8a2f2a', seg=5, smooth_path=2)
        # A collar, buttons, and what the seasons call for.
        p.ring((0, 0, 2.235), 0.105, 0.04, 'Plain', '#fff6e4', seg=14, sides=6)
        for j in range(4): p.ball((0, -0.252 + 0.008 * j, 1.56 + 0.13 * j), (0.022, 0.012, 0.022), 'Plain', '#fff6e4', seg=7)
        if i == 2: p.box((0, -0.262, 2.09), (0.07, 0.04, 0.08), 'Plain', '#b9332b', bevel=0.02, seg=1); [p.mesh([(0.02 * sg, -0.265, 2.09), (0.15 * sg, -0.26, 2.03), (0.15 * sg, -0.26, 2.15)], [(0, 1, 2) if sg < 0 else (2, 1, 0)], 'Plain', '#b9332b', smooth=0) for sg in (-1, 1)]
        if i == 0: p.tube([(-0.02, -0.25, 2.1), (0, -0.265, 1.7)], [0.03, 0.045], 'Plain', '#b9332b', seg=5)
        if i == 0: p.cyl((0, 0, 2.78), 0.36, 0.04, 'Plain', '#5a4330', seg=16); p.cyl((0, 0, 2.89), 0.22, 0.2, 'Plain', '#5a4330', r2=0.19, seg=14); p.ring((0, 0, 2.82), 0.215, 0.022, 'Plain', '#c9a24a', seg=16, sides=5); p.ball((0, 0.07, 2.62), (0.232, 0.2, 0.2), 'Plain', hair[0], seg=12)
        elif i == 1: p.ball((0, 0.05, 2.68), (0.26, 0.25, 0.26), 'Plain', hair[i], seg=12); p.ball((0, 0.24, 2.86), 0.13, 'Plain', hair[i], seg=8); p.box((-0.24, -0.05, 1.14), (0.12, 0.3, 0.26), 'Plain', '#b9552f', bevel=0.03); p.box((-0.305, -0.05, 1.18), (0.015, 0.08, 0.06), 'Metal', '#e0b44c', bevel=0.01, seg=1); p.tube([(-0.24, -0.16, 1.26), (-0.22, -0.14, 1.44), (-0.22, 0.04, 1.44), (-0.24, 0.06, 1.26)], 0.016, 'Plain', '#7a3318', seg=5)
        elif i == 2: p.ball((0, 0.03, 2.72), (0.24, 0.24, 0.2), 'Plain', hair[i], seg=12)
        else: p.ball((0, 0.05, 2.68), (0.26, 0.26, 0.27), 'Plain', hair[2], seg=12); p.ball((0, 0.16, 2.42), (0.22, 0.14, 0.26), 'Plain', hair[2], seg=10)


def rooms(p):
    p.part = 'Bin'
    p.cyl((0, 0, 0.62), 0.38, 1.2, 'Metal', '#6f8a72', r2=0.44, seg=16)
    for z in (0.3, 0.62, 0.95): p.ring((0, 0, z), 0.4 + 0.05 * z, 0.035, 'Metal', '#5d7560', seg=16, sides=5)
    p.lathe([(0.5, 1.2), (0.48, 1.28), (0.3, 1.4), (0.0, 1.44)], 'Metal', '#7d9a80', seg=16); p.ring((0, 0, 1.45), 0.11, 0.03, 'Metal', '#5d7560', seg=10, sides=5, rot=(90, 0, 0))
    p.part = 'Table'
    p.box((0, 0, 1.62), (2.5, 1.9, 0.14), 'Wood', '#b98a56', bevel=0.05)
    p.box((0, 0, 1.46), (2.1, 1.5, 0.2), 'Wood', '#9d7448', bevel=0.03, seg=1)
    for x in (-1.02, 1.02):
        for y in (-0.72, 0.72): p.cyl((x, y, 0.72), 0.075, 1.44, 'Wood', '#9d7448', r2=0.11, seg=8)
    p.box((0, 0, 1.705), (1.15, 1.92, 0.03), 'Cloth', ONE, bevel=0.01, seg=1)
    for s in (-1, 1): p.box((0, 0.965 * s, 1.5), (1.15, 0.025, 0.42), 'Cloth', ONE, bevel=0.01, seg=1)
    p.cyl((0, 0, 1.86), 0.12, 0.3, 'Plain', TWO, r2=0.09, seg=10)
    for k in range(4): p.ball((math.cos(k * 1.7) * 0.11, math.sin(k * 1.7) * 0.11, 2.12 + 0.05 * (k % 2)), 0.1, 'Leaf', ('#ffd34d', '#e8455a', '#ffffff', '#e77bc0')[k], seg=7)
    p.part = 'Bed'
    for y, h in ((1.62, 1.5), (-1.62, 0.95)): p.box((0, y, h / 2 + 0.05), (2.1, 0.13, h), 'Wood', '#8a5d34', bevel=0.05)
    for x in (-1.0, 1.0): p.box((x, 0, 0.62), (0.1, 3.2, 0.22), 'Wood', '#8a5d34', bevel=0.03, seg=1)
    p.box((0, 0, 0.86), (1.95, 3.1, 0.32), 'Cloth', '#f4efe2', bevel=0.12)
    p.box((0, -0.42, 0.97), (2.05, 2.3, 0.28), 'Cloth', ONE, bevel=0.12, cuts=2); p.box((0, 0.62, 1.05), (2.06, 0.34, 0.2), 'Cloth', '#ffffff', bevel=0.08); p.box((0, 1.15, 1.12), (1.35, 0.62, 0.3), 'Cloth', '#ffffff', bevel=0.14, seg=3)
    p.part = 'Crate'
    p.box((0, 0, 0.65), (1.26, 1.26, 1.24), 'Wood', '#b98a56', bevel=0.02)
    for s in (-1, 1):
        for z in (0.12, 1.18):
            p.box((0, 0.64 * s, z), (1.4, 0.08, 0.2), 'Wood', '#9d7448', bevel=0.02, seg=1); p.box((0.64 * s, 0, z), (0.08, 1.28, 0.2), 'Wood', '#9d7448', bevel=0.02, seg=1)
        for t in (-1, 1): p.box((0.6 * s, 0.645 * t, 0.65), (0.2, 0.08, 1.26), 'Wood', '#9d7448', bevel=0.02, seg=1); p.box((0.645 * s, 0.56 * t, 0.65), (0.08, 0.2, 1.26), 'Wood', '#9d7448', bevel=0.02, seg=1)
        p.box((0, 0.65 * s, 0.65), (1.32, 0.05, 0.18), 'Wood', '#a67c4e', bevel=0.02, seg=1, rot=(0, 42, 0)); p.box((0.65 * s, 0, 0.65), (0.05, 1.32, 0.18), 'Wood', '#a67c4e', bevel=0.02, seg=1, rot=(42, 0, 0))


UP = 0.34  # the top of the rails


def truck(p, ys, r=0.42):
    for y in ys:
        for x in (-0.72, 0.72): p.cyl((x, y, UP + r), r, 0.13, 'Metal', '#4a4f52', seg=18, rot=(0, 90, 0), bevel=0.02); p.cyl((x * 0.88, y, UP + r), r + 0.07, 0.05, 'Metal', '#3a3d3f', seg=18, rot=(0, 90, 0)); p.cyl((x * 1.12, y, UP + r), r * 0.4, 0.05, 'Metal', '#c9a24a', seg=10, rot=(0, 90, 0))
        p.cyl((0, y, UP + r), 0.07, 1.4, 'Metal', '#4a4f52', seg=8, rot=(0, 90, 0))


def train(p):
    p.part = 'Loco'
    green, brass, black = '#2f6b52', '#e0b44c', '#2b2d30'
    truck(p, (-1.0, 0.0, 1.05), 0.48); truck(p, (-1.95,), 0.3)
    p.box((0, 0.1, 1.2), (2.0, 4.4, 0.26), 'Metal', black, bevel=0.05)
    p.cyl((0, -0.6, 1.98), 0.72, 2.9, 'Plain', green, seg=24, rot=(90, 0, 0), bevel=0.05)
    p.cyl((0, -2.06, 1.98), 0.74, 0.14, 'Metal', black, seg=24, rot=(90, 0, 0), bevel=0.03); p.cyl((0, -2.16, 1.98), 0.45, 0.1, 'Metal', brass, seg=20, rot=(90, 0, 0), bevel=0.03)
    for y in (-1.5, -0.6, 0.3): p.ring((0, y, 1.98), 0.73, 0.035, 'Metal', brass, seg=24, sides=5, rot=(90, 0, 0))
    p.lathe([(0.24, 0), (0.2, 0.15), (0.19, 0.62), (0.32, 0.9), (0.34, 1.0), (0.24, 1.0)], 'Metal', black, c=(0, -1.6, 2.6), seg=16)
    p.ball((0, -0.6, 2.7), (0.3, 0.3, 0.32), 'Metal', brass, seg=14); p.cyl((0, 0.15, 2.85), 0.06, 0.4, 'Metal', brass, seg=8); p.ball((0, 0.15, 3.08), 0.09, 'Metal', brass, seg=8)
    p.box((0, 1.5, 2.05), (2.1, 1.4, 1.5), 'Plain', green, bevel=0.06)
    p.box((0, 1.55, 3.42), (2.4, 1.9, 0.14), 'Plain', black, bevel=0.06)
    for x in (-0.95, 0.95):
        for y in (0.88, 2.12): p.box((x, y, 3.05), (0.12, 0.12, 0.7), 'Plain', green, bevel=0.02, seg=1)
        p.box((x * 1.08, -0.2, 1.42), (0.12, 3.3, 0.1), 'Metal', brass, bevel=0.03); p.box((x * 1.12, 0.1, UP + 0.46), (0.07, 2.4, 0.13), 'Metal', CHROME, bevel=0.03)
        p.cyl((x * 1.02, -1.55, 1.05), 0.2, 0.7, 'Metal', '#8c9294', seg=12, rot=(90, 0, 0)); p.cyl((x * 0.75, -2.42, 1.2), 0.17, 0.14, 'Metal', black, seg=12, rot=(90, 0, 0))
        p.cyl((x * 1.115, 1.5, 2.1), 0.32, 0.03, 'Plain', '#f7e9c0', seg=20, rot=(0, 90, 0)); p.text('7', (x * 1.14, 1.5, 2.1), 0.5, 'Plain', '#b9332b', deep=0.01, fine=1, rot=(90, 0, 90 if x > 0 else -90))
    p.box((0, -2.3, 1.2), (2.1, 0.14, 0.34), 'Plain', '#b9332b', bevel=0.03); p.cyl((0, -2.12, 2.86), 0.17, 0.2, 'Metal', brass, seg=12, rot=(90, 0, 0)); p.cyl((0, -2.24, 2.86), 0.13, 0.04, 'Glow', WARM, seg=12, rot=(90, 0, 0))
    p.box((0, 2.42, 1.2), (0.2, 0.4, 0.12), 'Metal', black, bevel=0.03)
    for k in range(9):  # what keeps cows off the line
        x = (k - 4) * 0.235; p.tube([(x, -2.36, 1.04), (x * 0.86, -2.86 + abs(x) * 0.42, 0.44)], 0.035, 'Metal', '#b9332b', seg=5)
    p.tube([(-0.86, -2.48, 0.44), (0, -2.88, 0.44), (0.86, -2.48, 0.44)], 0.05, 'Metal', '#b9332b', seg=6)
    p.ring((0, -2.21, 1.98), 0.3, 0.025, 'Metal', black, seg=18, sides=5, rot=(90, 0, 0)); p.cyl((0, -2.24, 1.98), 0.06, 0.1, 'Metal', black, seg=8, rot=(90, 0, 0)); p.tube([(-0.16, -2.27, 1.9), (0.16, -2.27, 2.06)], 0.022, 'Metal', '#dfe3e6', seg=5)
    for k in range(12): a = k * math.pi / 6; p.ball((math.cos(a) * 0.61, -2.14, 1.98 + math.sin(a) * 0.61), 0.032, 'Metal', '#565c5f', seg=5)
    for s in (-1, 1):
        p.tube([(0.70 * s, -1.95, 2.35), (0.80 * s, -1.5, 2.36), (0.80 * s, 0.6, 2.36)], 0.025, 'Metal', brass, seg=5)
        p.cyl((0.95 * s, -1.0, UP + 0.6), 0.1, 0.06, 'Metal', brass, seg=8, rot=(0, 90, 0)); p.cyl((1.062 * s, 1.5, 2.66), 0.24, 0.02, 'Glass', GLASS, seg=16, rot=(0, 90, 0)); p.ring((1.07 * s, 1.5, 2.66), 0.24, 0.03, 'Metal', brass, seg=16, sides=5, rot=(0, 90, 0))
        for z in (1.36, 2.74): p.box((1.055 * s, 1.5, z), (0.02, 1.36, 0.035), 'Metal', brass)
        p.box((1.12 * s, 1.5, 0.92), (0.3, 0.5, 0.05), 'Metal', black, bevel=0.015, seg=1)
    p.ring((0, -1.6, 3.6), 0.33, 0.03, 'Metal', brass, seg=16, sides=5); p.cyl((0, -1.6, 3.55), 0.2, 0.1, 'Plain', '#111111', seg=12)
    p.box((0, 1.55, 3.51), (1.6, 1.3, 0.06), 'Plain', '#3b3f43', bevel=0.02, seg=1)
    p.ball((0, 2.0, 2.78), (0.8, 0.26, 0.2), 'Stone', '#26262a', seg=12)
    for k in range(16): p.ball((1.4 * (chance(k, 3) - 0.5), 2.0 + 0.34 * (chance(k, 4) - 0.5), 2.86 + 0.08 * chance(k, 5)), 0.09, 'Stone', shade('#2c2c31', 0.7 + 0.7 * chance(k, 6)), seg=5)
    p.part = 'Wagon'
    truck(p, (-1.45, 1.45), 0.4)
    p.box((0, 0, 1.12), (2.1, 4.5, 0.2), 'Metal', black, bevel=0.04)
    p.box((0, 0, 1.25), (2.2, 4.6, 0.1), 'Wood', '#9d7448', bevel=0.02)
    for s in (-1, 1):
        for z in (1.45, 1.76): p.box((1.08 * s, 0, z), (0.1, 4.6, 0.28), 'Wood', ONE, bevel=0.03, seg=1); p.box((0, 2.26 * s, z), (2.1, 0.1, 0.28), 'Wood', ONE, bevel=0.03, seg=1)
        for y in (-2.2, -0.75, 0.75, 2.2):
            p.box((1.15 * s, y, 1.55), (0.08, 0.14, 0.75), 'Metal', black, bevel=0.02, seg=1)
            for z in (1.4, 1.78): p.ball((1.195 * s, y, z), 0.032, 'Metal', '#c9a24a', seg=6)
        p.box((1.14 * s, 0, 1.6), (0.02, 0.95, 0.3), 'Wood', TWO, bevel=0.01, seg=1); p.text('S T R', (1.155 * s, 0, 1.6), 0.24, 'Plain', '#fff6e4', deep=0.008, fine=1, rot=(90, 0, 90 * s))
        p.box((0, 2.3 * s, 1.3), (1.9, 0.03, 0.05), 'Metal', black)
        p.box((0, 2.42 * s, 1.1), (0.2, 0.3, 0.12), 'Metal', black, bevel=0.03)
    # What it carries at its far end: the front half is left for passengers.
    p.part = 'Hay'
    p.box((0, 1.45, 1.68), (1.9, 1.3, 0.8), 'Flock', '#e0bd58', bevel=0.12, cuts=2); p.box((0, 1.3, 2.2), (1.3, 0.9, 0.5), 'Flock', '#d6b04a', bevel=0.1, cuts=2)
    p.part = 'Logs'
    for x, z in ((-0.6, 1.55), (0, 1.55), (0.6, 1.55), (-0.3, 2.02), (0.3, 2.02), (0, 2.48)): p.cyl((x, 1.35, z), 0.28, 1.6, 'Wood', '#7a5636', seg=11, rot=(90, 0, 0)); p.cyl((x, 0.54, z), 0.24, 0.02, 'Wood', '#d9b27c', seg=11, rot=(90, 0, 0))


def small(p):
    p.part = 'Gem'
    n = 8
    ring = lambda r, z, o=0.0: [(math.cos((k + o) * 2 * math.pi / n) * r, math.sin((k + o) * 2 * math.pi / n) * r, z) for k in range(n)]
    v = [(0, 0, -0.46)] + ring(0.42, 0.06) + ring(0.42, 0.13) + ring(0.27, 0.32, 0.5)
    f = [(0, 1 + (k + 1) % n, 1 + k) for k in range(n)] + [(1 + k, 1 + (k + 1) % n, 9 + (k + 1) % n, 9 + k) for k in range(n)]
    f += [(9 + k, 9 + (k + 1) % n, 17 + k) for k in range(n)] + [(9 + (k + 1) % n, 17 + (k + 1) % n, 17 + k) for k in range(n)] + [tuple(range(17, 25))]
    p.mesh(v, f, 'Gem', ONE, smooth=1)
    # A clockwork copy of whoever dropped it, seen from high enough up.
    p.part = 'Decoy'
    p.cyl((0, 0, 0.03), 0.2, 0.06, 'Metal', '#c9a24a', seg=16, bevel=0.015)
    for x in (-0.07, 0.07): p.tube([(x, 0, 0.08), (x, 0, 0.34)], 0.055, 'Metal', TWO, seg=8); p.ball((x, -0.03, 0.09), (0.06, 0.1, 0.045), 'Metal', '#3a2f2a', seg=8)
    p.lathe([(0.12, 0.32), (0.15, 0.4), (0.15, 0.55), (0.09, 0.62), (0.0, 0.63)], 'Metal', ONE, seg=14)
    for s in (-1, 1): p.tube([(0.14 * s, 0, 0.56), (0.21 * s, -0.02, 0.46), (0.2 * s, -0.1, 0.38)], 0.04, 'Metal', ONE, seg=7); p.ball((0.2 * s, -0.11, 0.37), 0.045, 'Metal', '#eeb98f', seg=7)
    p.ball((0, -0.01, 0.74), (0.125, 0.125, 0.135), 'Metal', '#eeb98f', seg=12); p.ball((0, 0.02, 0.785), (0.135, 0.135, 0.11), 'Metal', '#4a2f1e', seg=12)
    for x in (-0.045, 0.045): p.ball((x, -0.125, 0.755), 0.018, 'Plain', '#201c1a', seg=6)
    p.part = 'Key'; p.pivots['Key'] = (0, 0.21, 0.5)
    p.cyl((0, 0.21, 0.5), 0.02, 0.14, 'Metal', '#c9a24a', seg=7, rot=(90, 0, 0))
    for s in (-1, 1): p.ring((0.075 * s, 0.28, 0.5), 0.055, 0.02, 'Metal', '#c9a24a', seg=12, sides=5, rot=(90, 0, 0))


def props():
    p = Piece('Props')
    for f in (car, van, engine, bench_, stall, plants, lamp, figures, rooms, train, small, tufts): f(p)
    own(p)
    return p


def own(p):
    """Every part's light, by itself: they all stand in the same spot here."""
    parts = sorted({k[0] for k in p.bins})
    for part in parts:
        one = Piece(part)
        one.bins = {k: v for k, v in p.bins.items() if k[0] == part}
        if part.startswith('Tuft') or part == 'Gem':
            continue
        one.bake(rays=16, reach=1.4, strong=0.75, floor=0.25)


CARS = ['#d8443a', '#3b76c4', '#f1c33c', '#5fa35a', '#e88a3c', '#f3ead8']
CLOTHES = ['#d8443a', '#3b76c4', '#f1c33c', '#5fa35a', '#e88a3c', '#8a5fb0', '#4fa7ad', '#f3ead8']


def painted(p, part, one, two, out, m, name):
    """A copy of a part in its colours."""
    one, two = rgb(one), rgb(two)
    q = Piece('one')
    q.bins = {k: v for k, v in p.bins.items() if k[0] == part}; q.gloss = {k: v for k, v in p.gloss.items() if k[0] == part}
    before = {k: len(b['c']) for k, b in out.bins.items()}
    out.merge(q, m, part=name)
    for (pn, mat), b in q.bins.items():
        c = out.bins[(name, mat)]['c']
        for i in range(before.get((name, mat), 0), len(c)):
            r, g, bl, a = c[i]
            if r > 0.95 and g < 0.05 and bl > 0.95: c[i] = (*one, a)
            elif r < 0.05 and g > 0.95 and bl > 0.95: c[i] = (*two, a)


def placed(p=None):
    """Everything where it stands in the game, for pictures."""
    p = p or props()
    out = Piece('Things')
    for i, t in enumerate(TOWN['things']):
        w = t['what']
        part = {'Oak': f'Oak{int(chance(i, 3) * 3)}', 'Bush': f'Bush{i % 2}', 'Figure': f'Figure{i % 4}'}.get(w, w)
        painted(p, part, pick(CARS if w in ('Car', 'Van') else CLOTHES, i, 1), pick(CLOTHES, i, 2), out, put(*t['at'], t['turn']), 'Things')
    return [out]


if __name__ == '__main__':
    kit.clear()
    import time
    t0 = time.time()
    p = props()
    sizes = {}
    for (part, _), b in p.bins.items(): sizes[part] = sizes.get(part, 0) + sum(len(f) - 2 for f in b['f'])
    print(sizes, round(time.time() - t0, 1))
    out = Piece('Row')
    rows = [['Car', 'Van', 'Engine', 'Loco', 'Wagon', 'Bench', 'Stall'], ['Oak0', 'Oak1', 'Oak2', 'Pine', 'Bush0', 'Bush1', 'Lamp', 'Bin'], ['Figure0', 'Figure1', 'Figure2', 'Figure3', 'Table', 'Bed', 'Crate', 'Gem', 'Decoy', 'Tuft0', 'Tuft1', 'Tuft2']]
    for j, row in enumerate(rows):
        for i, part in enumerate(row):
            wide = (5.2, 5.0, 2.6)[j]
            painted(p, part, CARS[(i + j) % 6], CLOTHES[(i * 3 + 1) % 8], out, put((i - len(row) / 2 + 0.5) * wide, (9, 2, -4.5)[j] + 0, 150, 0.6 if part == 'Gem' else 0), 'Row')
            if part == 'Decoy': painted(p, 'Key', CARS[0], CARS[1], out, put((i - len(row) / 2 + 0.5) * wide, -4.5, 150), 'Row')
            if part == 'Wagon': painted(p, 'Hay', CARS[0], CARS[1], out, put((i - len(row) / 2 + 0.5) * wide, 9, 150), 'Row')
    out.box((0, 0, -0.1), (60, 40, 0.2), 'Plaster', '#cfc7b8')
    look([out], 'things', (0, -22, 12), (0, 1.5, 1), 62, (1600, 900), 16)
