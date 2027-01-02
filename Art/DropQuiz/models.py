"""Everything in Drop Quiz that moves.

    python3 models.py [Name ...]      -> Assets/Resources/DropQuiz/<Name>.fbx, and a picture of each in work/

Podium, Bolt, Host, Crowd and Blob. The studio itself is in studio.py. Parts are told apart by their names: Part_Surface.
"""
from base import *

STEEL, DARK, WHITE = '#8d93a6', '#2b2740', '#ffffff'


def podium(m):
    """What a player stands on: the origin is in the middle of the trapdoor. Whatever is Team gets their colour, which goes on top of white."""
    a, b = 0.45, 0.57  # the hole, and the frame round it
    for s in (-1, 1):
        m.box((s * (a + b) / 2, 0.02, -0.06), (b - a, 2 * b - 0.04, 0.12), 'Metal', STEEL, bevel=0.012)
        m.box((s * (a + b) / 2, 0.02, 0.004), (b - a - 0.03, 2 * b - 0.10, 0.012), 'Flat', GOLD, bevel=0.004)
        m.tube([(s * 0.50, 0.46, -0.10), (s * 0.50, 0.55, -0.42), (s * 0.50, EDGE + 0.05, -0.62)], 0.035, 'Metal', STEEL, seg=10, smooth_path=3)
        m.cyl((s * 0.50, EDGE - 0.01, -0.62), 0.075, 0.04, 'Metal', DARK, rot=(90, 0, 0), seg=16, bevel=0.006)
        m.cyl((s * a, 0, -0.03), 0.018, 0.86, 'Metal', DARK, rot=(90, 0, 0), seg=10, part='Hinge')
    m.box((0, (a + b) / 2, -0.06), (2 * a + 0.02, b - a, 0.12), 'Metal', STEEL, bevel=0.012)
    m.box((0, (b + EDGE) / 2 + 0.02, -0.03), (0.92, EDGE - b + 0.10, 0.05), 'Flat', DARK, bevel=0.008)  # over to the stage
    # The front of it, where the bolts are.
    front = -(a + b) / 2
    m.box((0, front, -0.115), (2 * b + 0.06, b - a, 0.25), 'Shiny', WHITE, bevel=0.03, seg=3, part='Team')
    m.box((0, front - 0.052, -0.125), (1.02, 0.03, 0.155), 'Flat', INK, bevel=0.012)
    for k in range(4):
        x = -0.375 + 0.25 * k
        m.ring((x, front - 0.068, -0.125), 0.062, 0.010, 'Glow', WHITE, rot=(90, 0, 0), seg=24, sides=6, part=f'Ring{k}')
        m.cyl((x, front - 0.066, -0.125), 0.052, 0.006, 'Flat', '#050308', rot=(90, 0, 0), seg=20)
    # The stand in front, and the button on it.
    bx, by, bz = BUTTON
    side = [(-0.50, 0.0), (-0.42, 0.0), (-0.40, 0.50), (-0.21, 0.555), (-0.21, 0.60), (-0.47, 0.60), (-0.50, 0.57)]
    m.slab(side, 0.30, 'Shiny', WHITE, m=Matrix(((0, 0, 1, -0.15), (1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 0, 1))), bevel=0.012, part='Team')
    m.box((0, -0.345, 0.603), (0.40, 0.29, 0.022), 'Flat', INK, bevel=0.010)
    m.lathe([(0.115, 0), (0.115, 0.012), (0.10, 0.022), (0.095, 0.022)], 'Metal', GOLD, c=(bx, by, 0.612), seg=28)
    m.lathe([(0.088, -0.02), (0.088, 0.008), (0.078, 0.022), (0.045, 0.034), (0, 0.038)], 'Glow', WHITE, c=(bx, by, 0.628), seg=24, part='Button', smooth=80)
    # A big star on the front of it, that lights up.
    star = [(math.cos(t) * r, math.sin(t) * r) for k in range(10) for t, r in [(math.pi / 2 + k * math.pi / 5, 0.105 if k % 2 == 0 else 0.046)]]
    m.slab(star, 0.014, 'Glow', WHITE, m=at((0, -0.502, 0.33), (90, 0, 0)), part='Star', bevel=0.003)
    for s in (-1, 1): m.box((s * 0.158, -0.45, 0.30), (0.012, 0.02, 0.52), 'Glow', WHITE, bevel=0.004, part='Star')
    # The trapdoor: two halves, each on a hinge at its side.
    for s, name in ((-1, 'DoorL'), (1, 'DoorR')):
        m.box((s * 0.223, 0, -0.03), (0.440, 0.885, 0.045), 'Metal', '#a9adbd', bevel=0.006, part=name)
        m.box((s * 0.223, 0, -0.006), (0.36, 0.80, 0.008), 'Flat', '#54506c', bevel=0.003, part=name)
        for k in range(5):  # stripes along where they meet
            y = -0.35 + 0.175 * k
            m.slab([(0.012, y - 0.06), (0.062, y - 0.02), (0.062, y + 0.06), (0.012, y + 0.02)] if s > 0 else [(-0.012, y + 0.02), (-0.062, y + 0.06), (-0.062, y - 0.02), (-0.012, y - 0.06)], 0.004, 'Flat', GOLD, m=move(0, 0, -0.0025), part=name)
        m.box((s * 0.223, 0, -0.062), (0.30, 0.06, 0.03), 'Metal', DARK, bevel=0.006, part=name)


def bolt(m):
    """Its head looks along -y, the origin is where that meets the frame."""
    m.slab(ngon(0.050, 6), 0.036, 'Metal', GOLD, m=at((0, 0, 0), (90, 0, 0)), bevel=0.007)
    m.slab(ngon(0.028, 12), 0.006, 'Metal', '#ffe08a', m=at((0, -0.034, 0), (90, 0, 0)), bevel=0.002)
    m.cyl((0, 0.075, 0), 0.026, 0.15, 'Metal', '#c98a1e', rot=(90, 0, 0), seg=12)
    for k in range(5): m.ring((0, 0.03 + 0.026 * k, 0), 0.026, 0.006, 'Metal', '#a86f12', rot=(90, 0, 0), seg=12, sides=4)


def host(m):
    """A television in a dinner jacket. Head, Body, ArmL and ArmR move by themselves: ArmL is the one at the audience's left."""
    CASE, TRIM, SUIT, LAPEL = '#ff8a3d', '#8a3a1c', '#5b2fae', '#2a1560'
    # The head: a set with rounded corners, which gets narrower at the back.
    m.part = 'Head'; z = 1.30
    m.slab(rounded(0.84, 0.64, 0.12, 6), 0.34, 'Shiny', CASE, m=at((0, 0.16, z), (90, 0, 0)), bevel=0.035)
    m.slab(rounded(0.62, 0.46, 0.10, 5), 0.18, 'Shiny', TRIM, m=at((0, 0.32, z), (90, 0, 0)), bevel=0.04)
    m.slab(rounded(0.70, 0.54, 0.11, 6), 0.03, 'Flat', '#2a1712', m=at((-0.035, -0.165, z), (90, 0, 0)), bevel=0.012)
    for k in range(2):  # its knobs
        m.cyl((0.360, -0.20, z + 0.17 - 0.12 * k), 0.034, 0.045, 'Metal', GOLD, rot=(90, 0, 0), seg=16, bevel=0.008)
    for k in range(4): m.box((0.360, -0.185, z - 0.07 - 0.04 * k), (0.055, 0.012, 0.014), 'Flat', TRIM, bevel=0.004)
    for s in (-1, 1):  # and what it hears with
        m.tube([(s * 0.05, 0.05, z + 0.31), (s * 0.13, 0.05, z + 0.42), (s * 0.27, 0.03, z + 0.56)], 0.010, 'Metal', STEEL, seg=8)
        m.ball((s * 0.27, 0.03, z + 0.57), 0.030, 'Glow', '#ff5a4a', seg=12, part='Tips')
    m.lathe([(0.10, 0), (0.09, 0.03), (0.05, 0.05)], 'Shiny', TRIM, c=(0, 0.05, z + 0.29), seg=20)
    # The picture bulges a bit, as they did.
    n = 10; bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv'); w, h = 0.60, 0.45
    grid = [[bm.verts.new((-0.035 + (i / n - 0.5) * w, -0.196 - 0.028 * (1 - (2 * i / n - 1) ** 2) * (1 - (2 * j / n - 1) ** 2), z + (j / n - 0.5) * h)) for i in range(n + 1)] for j in range(n + 1)]
    for j in range(n):
        for i in range(n):
            f = bm.faces.new((grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]))
            for l, (u, v) in zip(f.loops, ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))): l[lay].uv = (u / n, v / n)
    m.add(bm, 'Face', WHITE, uv='own', part='Screen', smooth=80)
    # The jacket, a shirt, and a bow tie.
    m.part = 'Body'
    m.lathe([(0.055, 0.98), (0.05, 0.94), (0.062, 0.93), (0.05, 0.91), (0.062, 0.90)], 'Metal', STEEL, seg=16)
    jacket = lambda a, t: 1 - 0.22 * abs(math.sin(a))
    m.lathe([(0.13, 0.44), (0.235, 0.47), (0.225, 0.62), (0.255, 0.78), (0.245, 0.87), (0.12, 0.915), (0.05, 0.92)], 'Cloth', SUIT, seg=28, wave=jacket, smooth=60)
    m.slab([(-0.075, 0.885), (0, 0.60), (0.075, 0.885)], 0.02, 'Cloth', '#fff7ea', m=at((0, -0.183, 0), (90, 0, 0)), bevel=0.004)
    for s in (-1, 1):
        pts = [(s * 0.07, 0.895), (s * 0.135, 0.86), (s * 0.12, 0.76), (0.0, 0.585)]
        m.slab(pts if s < 0 else pts[::-1], 0.022, 'Shiny', LAPEL, m=at((0, -0.184, 0), (90, 0, 0)), bevel=0.006)
        bow = [(0, 0.012), (s * 0.085, 0.045), (s * 0.095, 0), (s * 0.085, -0.045), (0, -0.012)]
        m.slab(bow if s < 0 else bow[::-1], 0.03, 'Shiny', '#ff3d5e', m=at((0, -0.200, 0.885), (90, 0, 0)), bevel=0.008)
        m.ball((s * 0.0, -0.215, 0.885), 0.02, 'Shiny', '#c21f3e', seg=10)
    for k in range(2): m.ball((0, -0.196, 0.55 - 0.05 * k), 0.012, 'Metal', GOLD, seg=8)
    m.lathe([(0.05, 0.20), (0.05, 0.46)], 'Metal', STEEL, seg=14)
    m.lathe([(0.20, 0.0), (0.215, 0.02), (0.21, 0.05), (0.12, 0.10), (0.07, 0.20), (0.05, 0.21)], 'Shiny', LAPEL, seg=28)
    m.lathe([(0.217, 0.028), (0.219, 0.034), (0.217, 0.040)], 'Glow', GOLD, seg=28, part='Tips')
    # The arms, from the shoulder: one bent forwards with cards in its hand, one with a microphone.
    for s, part in ((-1, 'ArmL'), (1, 'ArmR')):
        sh = Vector((s * 0.262, 0.0, 0.815)); el = sh + Vector((s * 0.085, 0.02, -0.215)); ha = el + Vector((-s * 0.05, -0.215, 0.045))
        m.ball(sh, 0.062, 'Cloth', SUIT, seg=14, part=part)
        m.tube([sh, sh.lerp(el, 0.6), el, el.lerp(ha, 0.5), ha], [0.058, 0.052, 0.050, 0.047, 0.050], 'Cloth', SUIT, seg=12, smooth_path=3, part=part)
        m.cyl(ha + Vector((0, -0.012, 0.002)), 0.047, 0.03, 'Cloth', '#fff7ea', rot=(80, 0, 0), seg=14, part=part)
        g = ha + Vector((0, -0.065, 0.012))
        m.ball(g, (0.047, 0.055, 0.047), 'Cloth', '#ffffff', seg=14, part=part)
        for k in range(3): m.tube([g + Vector((-s * 0.012, -0.038 + 0.002 * k, 0.028 - 0.026 * k)), g + Vector((-s * 0.038, -0.066, 0.026 - 0.026 * k)), g + Vector((-s * 0.058, -0.050, 0.024 - 0.026 * k))], 0.0145, 'Cloth', '#ffffff', seg=8, part=part)
        if s < 0:
            for k in range(3): m.box(g + Vector((0.055 + 0.004 * k, -0.045, 0.045)), (0.13, 0.006, 0.19), 'Flat', '#fff4d8' if k < 2 else '#ff9ec4', rot=(-14 + 3 * k, 0, 8 - 5 * k), part=part, bevel=0.002)
        else:
            m.tube([g + Vector((-0.03, -0.04, -0.09)), g + Vector((-0.035, -0.05, 0.10))], [0.016, 0.022], 'Metal', DARK, seg=12, part=part)
            m.ball(g + Vector((-0.036, -0.052, 0.125)), 0.036, 'Metal', '#c9ccd8', seg=14, part=part)


def crowd(m):
    """Two rows of heads, seen from behind and against the light. Vertex alpha: who, so that they don't all jump at once."""
    rnd = np.random.RandomState(5)
    for row in range(2):
        for k in range(11):
            x = (k - 5) * 0.62 + (0.31 if row else 0) + rnd.uniform(-0.07, 0.07); y = -5.35 - 0.75 * row + rnd.uniform(-0.05, 0.05); z = -0.26 - 0.10 * row + rnd.uniform(-0.07, 0.07)
            who = 0.02 + 0.96 * rnd.rand(); s = rnd.uniform(0.92, 1.1)
            col = ['#2c2050', '#33204a', '#25204f', '#3a2148'][rnd.randint(4)]; hair = ['#1c1430', '#2a1a22', '#3a2a3c', '#241c3e'][rnd.randint(4)]
            k_ = dict(alpha=who)
            m.ball((x, y, z - 0.30 * s), (0.24 * s, 0.15 * s, 0.21 * s), 'Cloth', col, seg=14, **k_)
            m.ball((x, y, z), (0.135 * s, 0.14 * s, 0.155 * s), 'Cloth', '#4a3048', seg=14, **k_)
            kind = rnd.randint(5)
            m.ball((x, y - 0.018, z + 0.03 * s), (0.150 * s, 0.150 * s, 0.150 * s), 'Cloth', hair, seg=14, **k_)
            if kind == 0:
                for q in (-1, 1): m.ball((x + q * 0.15 * s, y, z + 0.08), 0.06 * s, 'Cloth', hair, seg=10, **k_)
            if kind == 1: m.cyl((x, y, z + 0.16 * s), 0.12 * s, 0.10, 'Cloth', '#4a2a5e', r2=0.10 * s, seg=14, **k_); m.cyl((x, y, z + 0.115 * s), 0.21 * s, 0.015, 'Cloth', '#4a2a5e', seg=16, **k_)
            if kind == 2: m.cyl((x, y, z + 0.24 * s), 0.09 * s, 0.24, 'Cloth', '#6a2a50', r2=0.004, seg=12, **k_)  # somebody's birthday
            if kind == 3: m.ball((x, y, z + 0.18 * s), 0.06 * s, 'Cloth', hair, seg=10, **k_)


def blob(m):
    """What's left on somebody's head who has been in the slime."""
    shapes = [((0, 0, 0.02), (0.165, 0.165, 0.085))] + [((0.12 * math.cos(a), 0.12 * math.sin(a), -0.01), (0.07, 0.07, 0.07)) for a in np.linspace(0, 2 * math.pi, 8)[:-1]]
    rnd = np.random.RandomState(2)
    for k in range(9):
        a = k * 2 * math.pi / 9 + rnd.uniform(-0.2, 0.2); d = rnd.uniform(0.07, 0.20)
        shapes.append(((0.150 * math.cos(a), 0.150 * math.sin(a), 0.0), (0.168 * math.cos(a), 0.168 * math.sin(a), -d), 0.034, 0.022))
        shapes.append(((0.169 * math.cos(a), 0.169 * math.sin(a), -d - 0.004), (0.030, 0.030, 0.036)))
    m.blob(shapes, 'Shiny', GOO, voxel=0.009, smooth=5, faces=2600)


ALL = {'Podium': podium, 'Bolt': bolt, 'Host': host, 'Crowd': crowd, 'Blob': blob}

if __name__ == '__main__':
    for name in [a for a in sys.argv[1:] if a[0] != '-'] or ALL:
        kit.clear(); m = Model(name); ALL[name](m)
        root, obs = m.objects(); kit.export(name, [root] + obs)
        print(name, 'triangles', m.faces(), 'parts', sorted('_'.join(k) for k in m.bins), os.path.getsize(os.path.join(OUT, name + '.fbx')) // 1024, 'KB', flush=True)
        if '-q' not in sys.argv: kit.picture(os.path.join(WORK, name + '.png'), obs, (520, 400), samples=8, view=(0.5, -1, 0.35))
