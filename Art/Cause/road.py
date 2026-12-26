"""The side of the road: two lanes of nowhere, with what grows and stands along them.

The cars stand on the shoulder round (0, 0, 0) and look along z; the road is to their left (x < -2.1), the fields to their right. Everything
within reach is one mesh (Road); trees, bushes, grass and poles are parts of their own, which CauseRoad.cs sets out."""
from layby import *

EDGE, MIDDLE, OVER = -2.1, -5.85, -9.6  # where the tar begins, its middle, and where it ends


def high(x, z):
    """How high the ground is."""
    n = rough((x, z, 0), 7.0, 3) * 0.5 + rough((x, z, 0), 1.7, 8) * 0.12
    if x > 3.6:  # a ditch, a bank, fields
        t = min(1, (x - 3.6) / 2.2)
        return -0.55 * math.sin(min(1, (x - 3.6) / 3.4) * math.pi) + max(0, x - 6.0) * 0.045 + n * t * 0.8 + 0.6 * max(0, (x - 20) / 20) ** 1.5
    if x < OVER - 0.8:
        d = OVER - 0.8 - x
        return -0.35 * math.sin(min(1, d / 3.0) * math.pi) + max(0, d - 2.5) * 0.05 + n * min(1, d / 2) * 0.8
    if x > EDGE: return -0.03 + 0.012 * rough((x, z, 0), 0.6, 5) * min(1, (x - EDGE) / 0.4)
    return 0.0 if x > OVER else -0.03


def ground():
    p = Piece('Road'); p.part = 'Road'
    near = steps(-34, 26, 60)
    far = [-150, -120, -95, -75, -60, -48, -40]; ahead = [32, 40, 50, 62, 78, 98, 124, 155]
    zs = far + near + ahead
    def strip(xs, kind, col, y=None, z=zs): p.sheet3(lambda x, q: (x, high(x, q) if y is None else y, q), xs, z, kind, col, smooth=70)
    strip(steps(OVER, EDGE, 6), 'Tar', '#3b3c40', y=0.0)
    strip(steps(EDGE, 3.6, 10), 'Gravel', worn('#7d7464', 0.12, 1.5, 4))
    strip([OVER - 0.8, OVER], 'Gravel', worn('#7d7464', 0.12, 1.5, 4))
    green = lambda v: mix('#4d5c33', '#7a7345', 0.4 + 0.8 * rough(v, 4.0, 9))
    strip([3.6, 4.2, 4.8, 5.4, 6.0, 6.8, 7.8, 9.2, 11, 13.5, 17, 22, 29, 38, 50, 66], 'Grass', green)
    strip([-66, -50, -38, -30, -24, -19.5, -16.5, -14.2, -12.8, -11.8, -11.0, OVER - 0.8], 'Grass', green)
    # paint on the road, worn where the wheels go
    white, yellow = '#c9c6ba', '#c79a2c'
    for x in (EDGE - 0.22, OVER + 0.22): strip([x - 0.06, x + 0.06], 'Plain', white, y=0.004)
    for x in (MIDDLE - 0.11, MIDDLE + 0.11): strip([x - 0.05, x + 0.05], 'Plain', yellow, y=0.004)
    # a strip that hums under sleepy tyres
    for i in range(150):
        z = -30 + i * 0.36
        p.mesh([G(-1.98, -0.012, z), G(-1.62, -0.012, z), G(-1.62, -0.012, z + 0.16), G(-1.98, -0.012, z + 0.16)], [(0, 1, 2, 3)], 'Tar', '#1c1c1f', smooth=0)
    # crash barrier on the far side, delineators on this one
    for a in range(-60, 72, 12):
        for q in (0, 4, 8): p.bx((-10.55, 0.30, a + q), (0.10, 0.75, 0.12), 'Rust', '#6f6a62')
    for y, d in ((0.72, 0.0), (0.64, 0.05), (0.56, 0.0), (0.48, 0.05), (0.40, 0.0)): pass
    prof = [(-10.44, 0.42), (-10.38, 0.47), (-10.38, 0.53), (-10.45, 0.58), (-10.38, 0.63), (-10.38, 0.69), (-10.44, 0.74)]
    p.sheet3(lambda k, z: (prof[k][0], prof[k][1], z), range(7), steps(-60, 72, 22), 'Metal', worn('#a5a9ac', 0.12, 0.8), both=True, smooth=20)
    for z in range(-60, 100, 15):
        if abs(z) < 4 or z == -15: continue
        p.bx((3.3, 0.42, z), (0.10, 0.90, 0.03), 'Plain', '#d5d3ca', bevel=0.01); p.bx((3.3, 0.74, z - 0.018), (0.07, 0.14, 0.006), 'Tail', '#ff7a20')
    # posts and wire along the field
    for k in range(-20, 24):
        z = k * 3.2; y = high(8.6, z); p.bx((8.6, y + 0.50, z), (0.09, 1.15, 0.09), 'Bark', '#6b5a45', turn=(5 * (chance(k, 1) - 0.5), 0, 9 * (chance(k, 2) - 0.5)))
        for h in (0.45, 0.72, 0.98): p.pipe([(8.6, y + h, z), (8.6, (y + high(8.6, z + 3.2)) / 2 + h - 0.05, z + 1.6), (8.6, high(8.6, z + 3.2) + h, z + 3.2)], 0.004, 'Rust', '#7a5a45', seg=3, caps=False)
    signs(p)
    # what others have thrown out of their windows
    for k in range(60):
        x, z = 2.2 + 3.0 * chance(k, 3), -22 + 44 * chance(k, 4)
        r = 0.02 + 0.05 * chance(k, 5) ** 2
        p.ball(G(x, high(x, z) + r * 0.3, z), (r * 1.3, r, r * 0.8), 'Plain', kit.shade('#6f685c', 0.7 + 0.6 * chance(k, 6)), seg=6, rot=(0, 0, 360 * chance(k, 7)), gloss=0.1)
    for k, (x, z, c) in enumerate(((2.5, 3.6, '#c33b2e'), (2.9, -5.2, '#3d7fb0'), (1.9, -12.0, '#d8d2c0'), (3.4, 1.1, '#c9a13a'))): p.lathe([(0.0, -0.055), (0.030, -0.055), (0.033, 0.045), (0.0, 0.055)], 'Metal', c, m=M(x, 0.01, z, 90, 70 * k, 0) @ kit.turn(90, 0, 0), seg=10, caps=False)
    return p


def signs(p):
    def pole(x, z, tall, r=0.035): y = high(x, z); p.pipe([(x, y - 0.1, z), (x, y + tall, z)], r, 'Metal', '#8b9097', seg=8); return y
    # the speed that they weren't doing
    y = pole(3.9, 9.5, 2.45); p.bx((3.9, y + 2.05, 9.45), (0.66, 0.82, 0.02), 'Plain', '#e9e7df', bevel=0.004)
    say(p, 'SPEED', 0.15, (3.9, y + 2.32, 9.437), 'Plain', '#17181a'); say(p, 'LIMIT', 0.15, (3.9, y + 2.17, 9.437), 'Plain', '#17181a'); say(p, '35', 0.40, (3.9, y + 1.88, 9.437), 'Plain', '#17181a')
    # a board by the road
    x, z, a = 12.5, 27.0, 16
    q = M(x, high(x, z), z, 0, a, 0)
    for s in (-1, 0, 1): p.bx((s * 2.7, 1.8, 0.25), (0.20, 4.4, 0.20), 'Bark', '#5b4c3b', m=q)
    p.bx((0, 4.6, 0), (7.4, 3.3, 0.14), 'Plain', '#e7dcbc', m=q); p.bx((0, 2.90, -0.05), (7.6, 0.10, 0.5), 'Metal', '#5c6067', m=q)
    for h, t, s, c in ((5.45, 'NOTHING TO HIDE?', 0.78, '#a02a24'), (4.55, 'BIG LOU\'S BURGERS', 0.58, '#22242a'), (3.70, 'EXIT 9   OPEN LATE   NO QUESTIONS', 0.33, '#22406a')): words(p, t, s, q @ M(0, h, -0.08) @ E(yaw=180), 'Plain', c, deep=0.02)
    for s in (-1, 1): p.pipe([(s * 1.9, 2.95, -0.2), (s * 1.9, 3.00, -1.0)], 0.03, 'Metal', '#5c6067', m=q); p.bx((s * 1.9, 3.03, -1.05), (0.5, 0.10, 0.16), 'Head', '#ffd9a0', turn=(-35, 0, 0), m=q)
    # a town that is far away and says so
    y = pole(3.95, 24.0, 2.2); pole(5.35, 24.0, 2.2); p.bx((4.65, y + 1.75, 23.95), (2.0, 0.95, 0.03), 'Plain', '#1f5a3c', bevel=0.01)
    for h, t in ((2.02, 'NOWHERE   6'), (1.75, 'TOLEDO   410'), (1.48, 'THE SEASIDE   ?')): say(p, t, 0.19, (4.65, y + h, 23.932), 'Plain', '#eceadf')


def pole():
    p = Piece('Pole'); p.part = 'Pole'
    p.lathe([(0.17, -0.5), (0.15, 3.0), (0.11, 8.6), (0.0, 8.62)], 'Bark', worn('#5b4c3b', 0.12, 0.6), seg=10, caps=False)
    for y, w in ((8.0, 1.9), (7.35, 1.5)):
        p.bx((0, y, 0.12), (w, 0.12, 0.10), 'Bark', '#54462f')
        for k in (-1, -0.45, 0.45, 1): p.lathe([(0.035, 0.0), (0.045, 0.03), (0.030, 0.05), (0.040, 0.08), (0.0, 0.11)], 'Glass', '#2c5a52', c=G(k * w * 0.46, y + 0.06, 0.12), seg=8, caps=False)
    return p


POLES = [(9.8, -86 + 30 * k) for k in range(9)]


def wires():
    """What hangs between the poles, and hums."""
    p = Piece('Wires'); p.part = 'Wires'
    for (x0, z0), (x1, z1) in zip(POLES, POLES[1:]):
        for dx, up in ((-0.87, 8.17), (0.87, 8.17), (-0.69, 7.52), (0.69, 7.52)):
            a, b = high(x0, z0) + up, high(x1, z1) + up
            p.pipe([(x0 + dx, a + (b - a) * t - 2.4 * t * (1 - t), z0 + (z1 - z0) * t) for t in steps(0, 1, 9)], 0.012, 'Rubber', '#0d0e11', seg=3)
    return p


def plants():
    """Where everything goes that isn't part of the ground: part, x, y, z, how it's turned, how big. Written down for CauseRoad.cs."""
    out = []
    def put(part, x, z, size, k, sink=0.0): out.append(f'{part} {x:.2f} {high(x, z) - sink:.2f} {z:.2f} {360 * chance(k, 77):.0f} {size:.2f}')
    for k, (x, z) in enumerate(POLES): out.append(f'Pole {x:.2f} {high(x, z):.2f} {z:.2f} 0 1.00')
    for k in range(150):  # woods on both sides, thinner near the road, and none in front of the board
        x, z = 13.5 + 46 * chance(k, 11) ** 1.3, -95 + 215 * chance(k, 12)
        if k % 5 < 2: x = -15.0 - 42 * chance(k, 11) ** 1.2
        if x > 0 and 14 < z < 32 and x < 22 or abs(x - 9.8) < 2.5: continue
        put(f'Pine{k % 3}', x, z, 0.75 + 0.55 * chance(k, 14), k, 0.1)
    for k in range(70):
        x, z = 6.6 + 8 * chance(k, 21), -45 + 95 * chance(k, 22)
        if k % 4 == 0: x = -12.2 - 6 * chance(k, 21)
        put(f'Bush{k % 2}', x, z, 0.7 + 0.7 * chance(k, 24), k, 0.05)
    for k in range(620):
        x, z = 3.75 + 7.5 * chance(k, 31) ** 1.4, -24 + 58 * chance(k, 32)
        if k % 6 == 0: x = -10.9 - 4 * chance(k, 31)
        put(f'Tuft{k % 2}', x, z, 0.7 + 0.8 * chance(k, 34), k, 0.02)
    with open(os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Cause', 'Plants.txt'), 'w') as f: f.write('\n'.join(out) + '\n')
    print(len(out), 'plants and poles')


def tree(n):
    """The storage repository's dark pines, with an eighth of their faces."""
    p = Piece(f'Pine{n}'); p.part = f'Pine{n}'
    leaf = lambda v: mix('#2c3b28', '#43553a', 0.35 + 0.8 * rough(v, 0.8, n))
    stored(p, f'Horror Game/Dark pine {(2, 3, 4)[n]}', lambda mt, col: ('Bark', '#4a3d30') if 'ark' in mt and 'Dark' not in mt else ('Leaf', '#37482f'), thin=(0.20, 0.22, 0.20)[n], size=(1.35, 1.15, 1.1)[n])
    for (part, mat), b in p.bins.items():
        if mat == 'Leaf':
            for k, i in enumerate(i for f in b['f'] for i in f): b['c'][k] = (*leaf(Vector(b['v'][i])), 1.0)
    p.bake(rays=10, reach=1.4, strong=0.8, floor=0.2)
    return p


def bush(n):
    p = Piece(f'Bush{n}'); p.part = f'Bush{n}'
    stored(p, 'Horror Game/Leafy bush (%s) 1' % ('mound', 'upright')[n], lambda mt, col: ('Bark', '#4a3d30') if mt == 'Stem' else ('Leaf', '#3d4c2e' if 'Dark' in mt else '#56663c'), thin=0.6)
    p.bake(rays=10, reach=0.5, strong=0.7, floor=0.25)
    return p


def tuft(n):
    """Long grass, about 60 cm across."""
    p = Piece(f'Tuft{n}'); p.part = f'Tuft{n}'
    for i in range(24):
        s = (n + 5) * 17 + i
        a, r, long = 6.28 * chance(s, 1), 0.30 * math.sqrt(chance(s, 2)), (0.22 + 0.30 * chance(s, 3)) * (1.0, 1.4)[n]
        w = Vector((math.cos(a + chance(s, 4) - 0.5), 0, math.sin(a + chance(s, 4) - 0.5))) * 0.5; side_ = Vector((-w.z, 0, w.x)) * 0.02
        f = Vector((r * math.cos(a), -0.05, r * math.sin(a))); col = mix('#5c6b38', '#a89a5c', chance(s, 5))
        mid, tip = f + w * long * 0.35 + Vector((0, long * 0.62, 0)), f + w * long * 0.9 + Vector((0, long * (0.95 - 0.3 * chance(s, 6)), 0))
        p.mesh([G(*q) for q in (f - side_, f + side_, mid + side_ * 0.7, mid - side_ * 0.7, tip)], [(0, 1, 2, 3), (3, 2, 1, 0), (3, 2, 4), (4, 2, 3)], 'Leaf', lambda v, col=col: kit.shade(col, 0.5 + 0.6 * min(1, v.z / 0.25)), smooth=80)
    return p


def treeline():
    """Woods on the horizon: a dark, ragged edge all the way round, 150 m off."""
    p = Piece('Treeline'); p.part = 'Treeline'
    n = 220
    top_ = lambda i: 7 + 5 * chance(i % n, 1) + 5 * (0.5 + 0.5 * math.sin((i % n) * 0.13)) - (6 if i % 2 else 0)
    vs, fs = [], []
    for i in range(n + 1):
        a = 2 * math.pi * i / n; x, z = 150 * math.cos(a), 150 * math.sin(a)
        gap = 1.0 if abs(x + 5.85) > 12 else 0.25
        vs += [G(x, -3, z), G(x, top_(i) * gap, z)]
    for i in range(n): fs.append((2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2))
    p.mesh(vs, fs + [f[::-1] for f in fs], 'Leaf', '#1c2620', smooth=0)
    return p


def road():
    r = ground(); r.bake(rays=8, reach=0.8, strong=0.5, floor=0.35)
    plants()
    return [r, wires(), light(pole(), rays=8, reach=0.3), tree(0), tree(1), tree(2), bush(0), bush(1), tuft(0), tuft(1), treeline()]


if __name__ == '__main__':
    kit.clear()
    light = lambda p, **k: p
    import wagon
    parts = {'road': ground()}
    p = Piece('All'); p.part = 'All'; p.merge(parts['road'], Matrix.Identity(4), part='All')
    t = [tree(0), tree(1)]
    for k in range(26): p.merge(t[k % 2], M(14 + 22 * chance(k, 1), 0.5, -30 + 80 * chance(k, 2), 0, 360 * chance(k, 3), 0, 0.8 + 0.4 * chance(k, 4)), part='All')
    q = tuft(0); b = bush(0)
    for k in range(200):
        x, z = 3.7 + 6 * chance(k, 5), -14 + 40 * chance(k, 6); p.merge(q, M(x, high(x, z), z, 0, 360 * chance(k, 7), 0), part='All')
    for k in range(3): p.merge(pole(), M(9.8, high(9.8, -26 + k * 30), -26 + k * 30), part='All')
    print(p.faces())
    wagon.looks('road1', p, (0.6, 1.7, -8), (2.5, 1.6, 12), 60, samples=12); wagon.looks('road2', p, (-5, 3.0, -14), (1, 0.8, 4), 60, samples=12)
