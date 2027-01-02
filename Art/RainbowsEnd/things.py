"""What moves, and what is there more than once. Each is made round its own middle, where the game puts it (see RainView.cs)."""
from base import *
from land import BY, foliage, toadstools


def Stone():
    """A stone that floats: its top is at half the height of the box."""
    s = BY['Stone'][0]
    w, h, d = (v * 2 for v in s['half'])
    m = Piece('Stone'); m.part = 'Stone'
    island(m, 0, 0, h / 2, w, d, seed=3, keel=1.15, path=0, corner=0.7)
    scatter(m, 0, 0, h / 2, w, d, 3, 10, 2, keep=0.75)
    # Runes, which glow a little.
    for i in range(3):
        m.ring(G(0, h / 2 + 0.012, 0), 0.26 + 0.17 * i, 0.017, 'Glow', '#bff3e8', seg=26, sides=5, arc=300 if i % 2 else 360, rot=(0, 0, i * 70))
    return m.bake()


def Log():
    """Lies along the way; it rolls round its own length."""
    s = BY['Log'][0]
    r, half = s['half'][0], s['half'][2]
    m = Piece('Log'); m.part = 'Log'
    n, rings = 40, 34
    verts, faces = [], []
    for j in range(rings + 1):
        z = -half + 2 * half * j / rings
        for i in range(n):
            a = 2 * math.pi * i / n
            k = r * (0.985 + 0.028 * math.sin(a * 13 + 2.0 * rough((z, a, 0), 1.2, 1)) + 0.02 * rough((math.cos(a), math.sin(a), z), 0.6, 2))
            verts.append(G(math.cos(a) * k, math.sin(a) * k, z))
    for j in range(rings):
        for i in range(n):
            a, b = j * n + i, j * n + (i + 1) % n
            faces.append((a, a + n, b + n, b))

    def bark(p):
        a = math.atan2(p.z, -p.x)
        c = mix('#5c4029', '#8d6640', 0.5 + 0.5 * math.sin(a * 13 + 2 * rough((-p.y, a, 0), 1.2, 1)) + 0.25 * rough(p, 0.5, 4))
        c = mix(c, '#7f9a4a', (rough(p, 0.9, 6) - 0.12) * 2.4)
        # Stripes round it, so that its rolling is seen.
        return mix(c, '#d9b277', 0.75 * (abs((a / math.pi * 2.5) % 1 - 0.5) < 0.13) * (0.7 + 0.3 * rough(p, 0.4, 3)))
    m.mesh(verts, faces, 'Wood', bark, smooth=60)
    for end in (-1, 1):
        cap, cf = [G(0, 0, end * half)], []
        for q, rr in enumerate((0.25, 0.5, 0.75, 0.985)):
            cap += [G(math.cos(2 * math.pi * i / n) * r * rr, math.sin(2 * math.pi * i / n) * r * rr, end * (half - 0.02 * (q == 3) + 0.03 * (q < 2))) for i in range(n)]
        for i in range(n):
            t = [0, 1 + i, 1 + (i + 1) % n]
            cf.append(t if end < 0 else t[::-1])
            for q in range(3):
                a, b = 1 + q * n + i, 1 + q * n + (i + 1) % n
                f = (a, a + n, b + n, b)
                cf.append(f if end < 0 else f[::-1])
        m.mesh(cap, cf, 'Wood', lambda p: mix('#e0b878', '#b5803f', 0.5 + 0.5 * math.sin(math.hypot(p.x, p.z) * 42)), smooth=30)
        m.ring(G(0, 0, end * (half - 0.35)), r * 0.985, 0.045, 'Iron', IRON, seg=36, sides=6, rot=(90, 0, 0))
    for a, z, s_ in ((0.6, -3.2, 1), (2.6, 1.4, 0.8), (4.2, 4.4, 1.1), (5.3, -0.8, 0.9)):  # stumps of branches
        d = Vector((math.cos(a), math.sin(a), 0.2)).normalized()
        o = Vector((math.cos(a) * r * 0.9, math.sin(a) * r * 0.9, z))
        beam(m, o, o + d * 0.24 * s_, 0.13 * s_, '#7a5534', 9, r2=0.1 * s_)
    return m.bake(sun=False)


def Hammer():
    """A mallet; its head is at the middle, what it hangs from straight above."""
    s = BY['Hammer'][0]
    r, arm = s['half'][0], s['half'][1]
    m = Piece('Hammer'); m.part = 'Hammer'
    square(m, (0, 0.2, 0), (0, arm + 0.25, 0), 0.24, 0.2, WOOD, bevel=0.03)
    m.cyl(G(0, 0, 0), 0.74, 1.72, 'Wood', WOOD_LIGHT, rot=(0, 90, 0), seg=28, bevel=0.05)
    for x, w in ((-0.78, 0.16), (0.78, 0.16), (-0.34, 0.07), (0.34, 0.07)):
        m.cyl(G(x, 0, 0), 0.775, w, 'Iron', IRON, rot=(0, 90, 0), seg=28, bevel=0.02)
    for sx in (-1, 1):
        m.cyl(G(sx * 0.875, 0, 0), 0.52, 0.03, 'Paint', RED, rot=(0, 90, 0), seg=24)
        m.cyl(G(sx * 0.885, 0, 0), 0.24, 0.03, 'Paint', CREAM, rot=(0, 90, 0), seg=20)
        for k in range(10):
            a = k * 0.628
            m.ball(G(sx * 0.78, math.cos(a) * 0.79, math.sin(a) * 0.79), 0.04, 'Iron', '#6d7683', seg=6)
    m.cyl(G(0, arm, 0), 0.24, 0.34, 'Iron', IRON, rot=(90, 0, 0), seg=18, bevel=0.02)
    for h in (0.95, 1.2, arm - 0.6):
        m.box(G(0, h, 0), (0.29, 0.25, 0.1), 'Iron', IRON, bevel=0.015, seg=1)
    for k in range(9):  # rope round the grip
        m.ring(G(0, 2.2 + k * 0.055, 0), 0.15, 0.028, 'Cloth', ROPE, seg=12, sides=5)
    return m.bake(sun=False)


def Acorn():
    r = BY['Acorn'][0]['half'][0]
    m = Piece('Acorn'); m.part = 'Acorn'
    m.lathe([(0, -1.12), (0.1, -1.05), (0.42, -0.86), (0.72, -0.5), (0.86, -0.05), (0.84, 0.2)], 'Paint', lambda p: mix('#d08a3e', '#8f5522', 0.5 + 0.5 * math.sin(math.atan2(p.y, p.x) * 9)), size=r, seg=26, smooth=70)
    m.lathe([(0.84, 0.12), (1.0, 0.14), (1.02, 0.32), (0.86, 0.62), (0.5, 0.86), (0.12, 0.94), (0.1, 1.2), (0.0, 1.24)], 'Wood', lambda p: mix('#8a6238', '#53381f', 0.5 + 0.5 * math.sin(math.atan2(p.y, p.x) * 14 + p.z * 40)), size=r, seg=26, smooth=50,
            wave=lambda a, t: 1 + 0.035 * math.sin(a * 13 + t * 30))
    return m.bake(sun=False)


def Wheel():
    """The mill wheel without its seats, turning round x. The first seat is straight ahead."""
    s = BY['Seat'][0]
    R = s['far']
    m = Piece('Wheel'); m.part = 'Wheel'
    beam(m, (-2.35, 0, 0), (2.35, 0, 0), 0.17, IRON, 14, 'Iron')
    for sx in (-1, 1):
        x = sx * 1.78
        for r, w in ((R, 0.16), (R * 0.56, 0.12)):
            n = 36
            for k in range(n):
                a, b = 2 * math.pi * k / n, 2 * math.pi * (k + 1.04) / n
                square(m, (x, math.sin(a) * r, math.cos(a) * r), (x, math.sin(b) * r, math.cos(b) * r), 0.12, w * 1.5, mix(WOOD, WOOD_LIGHT, 0.4 + 0.4 * rough((k, r, sx), 0.7, 1)), bevel=0.01)
        for k in range(6):
            a = math.pi * k / 3
            square(m, (x, math.sin(a) * 0.2, math.cos(a) * 0.2), (x, math.sin(a) * (R + 0.12), math.cos(a) * (R + 0.12)), 0.13, 0.2, WOOD)
            m.cyl(G(x, math.sin(a) * R, math.cos(a) * R), 0.17, 0.2, 'Iron', IRON, rot=(0, 90, 0), seg=14, bevel=0.015)
        m.cyl(G(x, 0, 0), 0.5, 0.2, 'Wood', WOOD_DARK, rot=(0, 90, 0), seg=20, bevel=0.03)
        m.cyl(G(x + sx * 0.08, 0, 0), 0.3, 0.14, 'Iron', IRON, rot=(0, 90, 0), seg=18, bevel=0.02)
    return m.bake(sun=False)


def Seat():
    s = BY['Seat'][0]
    w, h, d = (v * 2 for v in s['half'])
    m = Piece('Seat'); m.part = 'Seat'
    n = 6
    for i in range(n):
        plank(m, (0, h / 2 - 0.05, -d / 2 + d * (i + 0.5) / n), (w, 0.1, d / n - 0.025), 30 + i, WOOD_LIGHT)
    for sx in (-1, 1):
        square(m, (sx * 1.2, h / 2 - 0.17, -d / 2 + 0.06), (sx * 1.2, h / 2 - 0.17, d / 2 - 0.06), 0.14, 0.14, WOOD_DARK)
        square(m, (sx * 1.52, h / 2 - 0.1, -d / 2 + 0.1), (sx * 1.64, h / 2 - 0.03, 0), 0.07, 0.07, IRON, 'Iron')
        square(m, (sx * 1.52, h / 2 - 0.1, d / 2 - 0.1), (sx * 1.64, h / 2 - 0.03, 0), 0.07, 0.07, IRON, 'Iron')
    m.box(G(0, h / 2 + 0.004, 0), (0.95, 0.95, 0.012), 'Cloth', '#c94a35')
    m.box(G(0, h / 2 + 0.008, 0), (0.72, 0.72, 0.012), 'Cloth', '#f1d9a0')
    return m.bake(sun=False)


def Seesaw():
    s = BY['Seesaw'][0]
    w, h, d = (v * 2 for v in s['half'])
    m = Piece('Seesaw'); m.part = 'Seesaw'
    n = 17
    for i in range(n):
        z = -d / 2 + d * (i + 0.5) / n
        end = min(i, n - 1 - i)
        plank(m, (0, h / 2 - 0.045, z), (w + 0.04, 0.09, d / n - 0.025), 60 + i, RED if end == 0 else CREAM if end == 1 else WOOD_LIGHT)
    for sx in (-0.7, 0.7):
        square(m, (sx, -0.05, -d / 2 + 0.05), (sx, -0.05, d / 2 - 0.05), 0.15, 0.16, WOOD_DARK)
    m.box(G(0, -0.12, 0), (1.9, 0.34, 0.12), 'Iron', IRON, bevel=0.02, seg=1)
    return m.bake(sun=False)


def Mushroom():
    """Its cap; the middle is where the box of the course is, so that it can be squashed from there."""
    s = BY['Mushroom'][0]
    r, h = s['half'][0], s['half'][2]
    m = Piece('Mushroom'); m.part = 'Cap'
    top = [(1.12, -0.02), (1.10, 0.2), (1.0, 0.42), (0.8, 0.60), (0.55, 0.70), (0.28, 0.75), (0, 0.765)]
    m.lathe([(a * r, h - 0.62 + b * 0.8) for a, b in top], 'Paint', lambda p: mix('#e0452f', '#b02a24', 0.5 - (p.z + 0.1) * 1.6), seg=40, smooth=80, caps=False)
    m.lathe([(0.22 * r, h - 0.78), (0.6 * r, h - 0.74), (1.0 * r, h - 0.68), (1.12 * r, h - 0.635)], 'Paint', lambda p: mix('#f7e6c4', '#d9b98d', 0.5 + 0.5 * math.sin(math.atan2(p.y, p.x) * 36)), seg=72, smooth=20, caps=False)
    rnd = np.random.RandomState(6)
    for k in range(15):
        a, q = k * 2.4, math.sqrt((k + 0.6) / 15) * 0.98
        i = max(j for j in range(len(top)) if top[j][0] >= q * 1.02)
        (r0, y0), (r1, y1) = top[i], top[min(i + 1, len(top) - 1)]
        y = y0 + (y1 - y0) * ((r0 - q) / max(1e-4, r0 - r1)) if r0 != r1 else y0
        s_ = rnd.uniform(0.11, 0.24) * (1.1 - 0.35 * q)
        slope = (y1 - y0) * 0.8 / min(-1e-3, r1 - r0)
        n = Vector((math.cos(a) * -slope, 1, math.sin(a) * -slope)).normalized() if slope < 0 else Vector((math.cos(a) * slope, 1, math.sin(a) * slope)).normalized()
        bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=14, v_segments=8, radius=1)
        m.add(bm, 'Paint', '#fff4dc', Matrix.Translation(G(math.cos(a) * q * r, h - 0.62 + y * 0.8, math.sin(a) * q * r)) @ G(*n).to_track_quat('Z', 'Y').to_matrix().to_4x4() @ kit.scale(s_, s_, 0.03), smooth=80)
    m.part = 'Stem'
    m.lathe([(0.36, -3.3), (0.34, -2.6), (0.29, -1.6), (0.31, -0.9), (0.42, h - 0.72)], 'Paint', lambda p: mix('#f3e4c6', '#cdb08a', 0.45 + 0.4 * math.sin(math.atan2(p.y, p.x) * 11) + 0.3 * rough(p, 0.6, 2)), seg=22, smooth=60, caps=False)
    m.lathe([(0.34, -1.24), (0.66, -1.36), (0.62, -1.3), (0.33, -1.12)], 'Paint', '#f3e0bb', seg=26, smooth=50, caps=False, wave=lambda a, t: 1 + 0.06 * math.sin(a * 9) * t)
    return m.bake(sun=False)


def Flag():
    """Cloth in the colour of whose course it is on; it goes up the pole when they pass."""
    m = Piece('Flag'); m.part = 'Pole'
    beam(m, (0, -0.2, 0), (0, 2.65, 0), 0.05, WOOD_LIGHT, 10)
    m.ball(G(0, 2.7, 0), 0.085, 'Gold', GOLD, seg=12)
    boulder(m, (0, 0.02, 0), (0.24, 0.16, 0.24), 3)
    m.part = 'Cloth'
    verts, faces, n = [], [], 10
    for i in range(n + 1):
        t = i / n
        h = 0.62 * (1 - 0.0 * t)
        cut = 0.22 if i == n else 0
        for k in range(5):
            u = k / 4 - 0.5
            verts.append(G(0.05 + 0.95 * t - (0.09 * (1 - abs(u) * 2) if i == n else 0), u * h, 0))
    for i in range(n):
        for k in range(4):
            a = i * 5 + k
            faces.append((a, a + 1, a + 6, a + 5))
    m.mesh(verts, faces, 'Coat', '#ffffff', smooth=60, loose=lambda p: -p.x)
    return m.bake(sun=False, strong=0.3)


def Sock():
    """It shows which way the wind blows; it points along x."""
    m = Piece('Sock'); m.part = 'Sock'
    n, rows = 14, 12
    verts, faces = [], []
    for j in range(rows + 1):
        t = j / rows
        for i in range(n):
            a = 2 * math.pi * i / n
            r = 0.24 - 0.12 * t
            verts.append(G(0.1 + 1.35 * t, math.cos(a) * r, math.sin(a) * r))
    for j in range(rows):
        for i in range(n):
            a, b = j * n + i, j * n + (i + 1) % n
            faces.append((a, b, b + n, a + n))
    m.mesh(verts, faces, 'Leaf', lambda p: kit.rgb('#e2502f' if int((-p.x - 0.1) / 1.35 * 5.0 - 0.01) % 2 == 0 else '#fff1d6'), smooth=60, loose=lambda p: max(0, -p.x - 0.1) * 0.8)
    m.ring(G(0.1, 0, 0), 0.24, 0.02, 'Iron', IRON, seg=16, sides=6, rot=(0, 90, 0))
    m.part = 'Post'
    beam(m, (0, -2.6, 0), (0, 0.35, 0), 0.055, WOOD_DARK, 10)
    m.ball(G(0, 0.4, 0), 0.07, 'Gold', GOLD, seg=10)
    return m.bake(sun=False)


def Pot():
    r, h = COURSE['potRadius'], COURSE['potHigh']
    m = Piece('Pot'); m.part = 'Pot'
    iron = lambda p: mix('#262a33', '#4a525e', 0.35 + 0.5 * rough(p, 0.5, 3))
    out = [(0.0, 0.1), (0.5, 0.1), (0.86, 0.2), (1.02, 0.44), (1.0, 0.68), (0.88, 0.86), (0.86, 0.92), (0.99, 0.95), (1.01, 1.0), (0.97, 1.04), (0.88, 1.03)]
    m.lathe([(a * r, b * h) for a, b in out], 'Iron', iron, seg=44, smooth=60, caps=False)
    m.lathe([(a * r, b * h) for a, b in ((0.0, 0.3), (0.6, 0.32), (0.86, 0.5), (0.9, 0.7), (0.8, 0.9), (0.88, 1.03))][::-1], 'Iron', '#23252c', seg=44, smooth=60, caps=False)
    m.ring(G(0, h * 0.78, 0), r * 0.955, 0.035, 'Gold', GOLD, seg=44, sides=8)
    for k in range(3):
        a = k * 2.094 + 0.5
        m.tube([G(math.cos(a) * r * 0.7, 0.3, math.sin(a) * r * 0.7), G(math.cos(a) * r * 0.86, 0.12, math.sin(a) * r * 0.86), G(math.cos(a) * r * 0.92, -0.06, math.sin(a) * r * 0.92)], [0.15, 0.12, 0.09], 'Iron', IRON, seg=9)
    for sx in (-1, 1):
        m.ring(G(sx * r * 1.06, h * 0.62, 0), 0.2, 0.04, 'Iron', '#6d7683', seg=18, sides=7, rot=(90, 0, 90))
        m.ball(G(sx * r * 1.01, h * 0.8, 0), 0.075, 'Iron', '#6d7683', seg=10)
    # A clover on its belly.
    for k in range(3):
        a = math.radians(90 + 120 * k)
        m.ball(G(math.cos(a) * 0.17, h * 0.5 + math.sin(a) * 0.17, -r * 1.02), (0.13, 0.03, 0.13), 'Gold', GOLD, seg=14)
    m.box(G(0.03, h * 0.5 - 0.2, -r * 1.0), (0.05, 0.05, 0.24), 'Gold', GOLD, rot=(0, 14, 0))
    return m.bake(sun=False, reach=1.2)


def Heap():
    """The gold in the pot, one metre across: it rises as the pot fills."""
    m = Piece('Heap'); m.part = 'Heap'
    rnd = np.random.RandomState(9)
    m.lathe([(0.5, -0.12), (0.46, 0.0), (0.34, 0.07), (0.18, 0.12), (0, 0.135)], 'Gold', '#c78a1c', seg=28, smooth=50, caps=False)
    for k in range(330):
        a, q = k * 2.39996, math.sqrt((k + 0.5) / 330)
        y = 0.135 - 0.15 * q * q + rnd.uniform(-0.01, 0.018)
        m.cyl(G(math.cos(a) * q * 0.485, y, math.sin(a) * q * 0.485), 0.042, 0.011, 'Gold', mix(GOLD, '#ffd866', rnd.uniform(0, 0.8)), seg=11, rot=(rnd.uniform(-26, 26) - 18 * q * math.sin(a), rnd.uniform(-26, 26) + 18 * q * math.cos(a), 0))
    return m.bake(sun=False, reach=0.12, rays=14, strong=0.7)


def Coin():
    """Lies flat; as wide as the ball the rules take it for, and a little more."""
    m = Piece('Coin'); m.part = 'Coin'
    r = 0.064
    m.lathe([(0, -0.007), (0.78 * r, -0.007), (0.81 * r, -0.0105), (0.95 * r, -0.0105), (r, -0.007), (r, 0.007), (0.95 * r, 0.0105), (0.81 * r, 0.0105), (0.78 * r, 0.007), (0, 0.007)], 'Gold', GOLD, seg=18, smooth=30)
    for s in (-1, 1):  # a clover on either side
        for k in range(3):
            a = math.radians(90 + 120 * k)
            m.cyl((math.cos(a) * 0.019, math.sin(a) * 0.019, s * 0.0085), 0.017, 0.003, 'Gold', '#ffe08a', seg=8)
    return m


def Cord():
    """The sack's string, pulled down by whoever holds it tight: a metre of it, up from the middle, and as thick as a finger."""
    m = Piece('Cord'); m.part = 'Cord'
    n, rows = 7, 12
    verts, faces = [], []
    for j in range(rows + 1):
        for i in range(n):
            a = 2 * math.pi * i / n + j * 0.9
            r = 0.011 * (1.14 if i % 2 else 0.9)
            verts.append(G(math.cos(a) * r, j / rows, math.sin(a) * r))
    for j in range(rows):
        for i in range(n):
            a, b = j * n + i, j * n + (i + 1) % n
            faces.append((a, b, b + n, a + n))
    m.mesh(verts, faces, 'Cloth', '#e8d6a6', smooth=60)
    return m.bake(sun=False)


# ---------------------------------------------------------------- far off

def tree(m, p, size=1.0, seed=0):
    x, y, z = p
    rnd = np.random.RandomState(seed)
    h = 2.2 * size
    m.tube([G(x, y - 0.2, z), G(x + 0.1 * size, y + h * 0.5, z), G(x - 0.05 * size, y + h, z + 0.1)], [0.26 * size, 0.18 * size, 0.1 * size], 'Wood', '#6e5138', seg=8, smooth_path=3)
    lumps = [(x, y + h + 0.5 * size, z, 1.1 * size)] + [(x + math.cos(a) * 0.85 * size, y + h + rnd.uniform(-0.2, 0.7) * size, z + math.sin(a) * 0.85 * size, rnd.uniform(0.6, 0.85) * size) for a in (k * 1.26 + seed for k in range(5))]
    foliage(m, lumps, seed, *(('#3f7d33', '#8fbf45') if seed % 3 else ('#a8562a', '#e8a23c')), size=0.26 * size, many=46 / size)


def pine(m, p, size=1.0, seed=0):
    x, y, z = p
    beam(m, (x, y - 0.2, z), (x, y + 1.0 * size, z), 0.13 * size, '#6e5138', 8)
    for k in range(5):
        r = (1.15 - 0.2 * k) * size
        h = y + (0.7 + 0.62 * k) * size
        m.lathe([(r, 0), (r * 0.62, 0.34 * size), (r * 0.22, 0.9 * size), (0, 1.0 * size)], 'Grass', lambda p, h=h: mix('#28603f', '#5fa05a', (p.z - h) / size * 0.8 + 0.15 * rough(p, 0.4, seed)), G(x, h, z), seg=11, smooth=30, caps=True, wave=lambda a, t: 1 + 0.13 * math.sin(a * 5 + k) * (1 - t))


def IsleHome():
    """A cottage with a thatched roof."""
    m = Piece('IsleHome'); m.part = 'Home'
    island(m, 0, 0, 0, 13, 11, seed=201, keel=9, path=0.6, corner=4)
    scatter(m, 0, 0, 0, 12, 10, 201, 60, 40, keep=0.8)
    wall = lambda p: mix('#efe2c8', '#cdb694', 0.35 + 0.6 * rough(p, 0.5, 2))
    m.box(G(1.2, 1.2, 1.4), (4.6, 3.2, 2.5), 'Rock', wall, bevel=0.08, cuts=3)
    for sz in (-1, 1):  # thatch
        a, b = G(-1.5, 2.15, 1.4 + sz * 2.05), G(3.9, 2.15, 1.4 + sz * 2.05)
        c, d = G(3.9, 4.35, 1.4), G(-1.5, 4.35, 1.4)
        bm = bmesh.new()
        f = bm.faces.new([bm.verts.new(v) for v in ((a, b, c, d) if sz < 0 else (b, a, d, c))])
        bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=7, use_grid_fill=True)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.28)
        m.add(bm, 'Burlap', lambda p: mix('#c9a04f', '#8a6a34', 0.5 + 0.5 * math.sin(p.x * 23 + 3 * rough(p, 0.6, 1)) * 0.6 + 0.3 * rough(p, 0.4, 2)), smooth=30)
    for sx in (-1.1, 3.5):
        m.mesh([G(sx, 2.4, -0.15), G(sx, 2.4, 2.95), G(sx, 4.05, 1.4)], [(0, 1, 2), (2, 1, 0)], 'Rock', '#e5d5b8', smooth=0)
    m.box(G(2.6, 4.3, 1.9), (0.7, 0.7, 1.7), 'Rock', ROCK, bevel=0.04, cuts=2)
    m.box(G(0.2, 0.95, -0.24), (0.95, 0.1, 1.85), 'Paint', '#4e8a4a', bevel=0.02, seg=1)
    for wx in (1.8, 3.0):
        m.box(G(wx, 1.45, -0.22), (0.7, 0.08, 0.75), 'Glow', '#ffd98c')
        for k in (-0.36, 0, 0.36):
            m.box(G(wx + k, 1.45, -0.26), (0.06, 0.06, 0.82), 'Wood', WOOD_DARK)
        m.box(G(wx, 1.45, -0.26), (0.78, 0.06, 0.06), 'Wood', WOOD_DARK)
        m.box(G(wx, 1.02, -0.36), (0.86, 0.26, 0.2), 'Wood', WOOD, bevel=0.02, seg=1)
    tree(m, (-3.6, 0, 1.8), 1.5, 4); tree(m, (4.9, 0, -2.6), 1.0, 5); pine(m, (-4.4, 0, -1.8), 1.0, 6)
    fence(m, (-4.6, 0, -3.8), (4.0, 0, -4.2), 9)
    return m.bake(rays=16)


def fence(*a, **k):
    from land import fence as f
    f(*a, **k)


def IsleRuin():
    """An old round tower, and pines."""
    m = Piece('IsleRuin'); m.part = 'Ruin'
    island(m, 0, 0, 0, 11, 12, seed=211, keel=10, path=0, corner=4.5)
    scatter(m, 0, 0, 0, 10, 11, 211, 50, 24, keep=0)
    n, rows = 26, 20
    verts, faces = [], []
    broken = lambda a: 6.6 + 2.2 * math.sin(a + 0.6) + 0.5 * math.sin(a * 5)
    for inner in (0, 1):
        for j in range(rows + 1):
            for i in range(n):
                a = 2 * math.pi * i / n
                y = min(j * 0.46, broken(a)) - 0.2
                r = (2.0 - 0.055 * y + 0.05 * ((i + j) % 2)) if not inner else 1.55
                verts.append(G(math.cos(a) * r + 0.6, y, math.sin(a) * r + 1.0))
    w = (rows + 1) * n
    for j in range(rows):
        for i in range(n):
            a, b = j * n + i, j * n + (i + 1) % n
            if 17 <= i <= 19 and 1 <= j < 5 or 5 <= i <= 6 and 9 <= j < 12:
                continue
            faces += [(a, b, b + n, a + n), (a + w, a + n + w, b + n + w, b + w)]
    top = rows * n
    faces += [(top + i, top + (i + 1) % n, top + (i + 1) % n + w, top + i + w) for i in range(n)]
    m.mesh(verts, faces, 'Rock', lambda p: mix(mix(ROCK_DARK, ROCK_LIGHT, 0.5 + 0.6 * rough((p.x * 1.0, p.y, p.z * 2.2), 0.5, 3)), '#6f8a4a', (rough(p, 0.9, 5) - 0.05) * 1.6), smooth=22)
    foliage(m, [(-1.0, 1.0, -0.4, 0.8), (-0.9, 2.3, -0.2, 0.55), (2.5, 0.8, 0.4, 0.7)], 212, '#2f6b34', '#79b548')
    for k, (x, z, s) in enumerate(((-3.6, 2.6, 1.5), (-4.2, 0.2, 1.1), (3.9, 3.4, 1.3), (3.6, -3.2, 0.9), (-2.4, 4.6, 1.2))):
        pine(m, (x, 0, z), s, 213 + k)
    for k in range(6):
        boulder(m, (-2.5 + k, 0.05, -4 + 0.8 * rough((k, 0, 0), 0.7, 1)), 0.35 + 0.1 * (k % 3), 220 + k)
    return m.bake(rays=16)


def IsleGrove():
    """Trees on two rocks with a bridge of rope between them."""
    m = Piece('IsleGrove'); m.part = 'Grove'
    island(m, -3.4, 0, 0, 7.5, 8.0, seed=221, keel=6.5, path=0, corner=3)
    island(m, 5.4, 0.8, 1.2, 5.2, 5.4, seed=222, keel=5, path=0, corner=2.4)
    scatter(m, -3.4, 0, 0, 7, 7.6, 221, 40, 26, keep=0)
    scatter(m, 5.4, 0.8, 1.2, 4.6, 4.8, 222, 20, 10, keep=0)
    tree(m, (-4.6, 0, 1.4), 1.7, 7); tree(m, (-2.2, 0, -1.6), 1.1, 9); tree(m, (5.9, 1.2, 1.2), 1.25, 8); tree(m, (-5.3, 0, -2.0), 0.9, 10)
    toadstools(m, (-1.2, 0, 1.2), 7, 5, 4.0)
    for k in range(7):
        t = (k + 0.5) / 7
        plank(m, (0.35 + 2.5 * t, 0.05 + 1.2 * t - 0.5 * 4 * t * (1 - t) * 0.6, 0.4), (0.28, 0.07, 1.0), k, WOOD_LIGHT)
    for dz in (-0.5, 0.5):
        rope(m, (0.2, 0.9, 0.4 + dz), (3.0, 2.1, 0.4 + dz), 0.35, 0.035)
        for q in ((0.2, 0), (3.0, 1.2)):
            square(m, (q[0], q[1] - 0.2, 0.4 + dz), (q[0], q[1] + 1.0, 0.4 + dz), 0.12, 0.12, WOOD_DARK)
    return m.bake(rays=16)


def Drift():
    """A cloud to float by, about ten metres long."""
    m = Piece('Drift'); m.part = 'Drift'
    rnd = np.random.RandomState(31)
    balls = [(rnd.uniform(-1, 1) * 4.2 * (1 - 0.25 * (k % 3)), 0.6 * rnd.uniform(0, 1) * (k % 3), rnd.uniform(-1.4, 1.4), rnd.uniform(0.8, 1.75)) for k in range(24)]
    cloud(m, balls, 0.3, faces=2200)
    return m.bake(rays=14, reach=5, sun=False, strong=0.6)


ALL = {f.__name__: f for f in (Stone, Log, Hammer, Acorn, Wheel, Seat, Seesaw, Mushroom, Flag, Sock, Pot, Heap, Coin, Cord, IsleHome, IsleRuin, IsleGrove, Drift)}
