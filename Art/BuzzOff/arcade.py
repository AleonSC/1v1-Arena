"""The arcade after closing time: BUZZ_MAP=Arcade. See README.md, and Sim/Arcade.cs for the way through it and what moves."""
from base import *
from packs import pack
from garden import put, clear_
from mathutils import noise as nz

PAGE = {'Floor': 0, 'Walls': 0, 'Prizes': 1, 'Claw': 1, 'Skee': 0, 'Moles': 1, 'Row': 2, 'Behind': 2, 'Broken': 2, 'Hockey': 0, 'Hoops': 1, 'Pinball': 1, 'Things': 2, 'Neon': 2}
PLACES = ('Aisle 12', 'Skee 14', 'Target 10', 'Prizes 14', 'Claw 11', 'Moles 6', 'Behind 8', 'Behind 22', 'Inside 8', 'Hockey 14', 'Hoops 12', 'Pinball 14')
PINK, BLUE, LIME, GOLDEN, VIOLET, ORANGE, INK = '#ff2f8e', '#27c8ff', '#7dff4a', '#ffc23a', '#8a4dff', '#ff7a1c', '#17122a'
X1, Y1, H = 110.0, 62.0, 28.0


def lift(a):
    """How dark it is allowed to be: what is dim comes up, what is lit doesn't burn out, and neon keeps its colour."""
    b = np.maximum(a @ np.array((0.30, 0.55, 0.15), np.float32), 1e-6)[..., None]; up = 1.75 * (b + 0.0015) ** 0.74; return (a * 0.90 + b * 0.10) * (up / (1 + 0.55 * np.maximum(up - 0.35, 0)) / b)


# ---------------------------------------------------------------- letters of neon, and pictures of light

STROKES = {   # on a grid 4 wide, 6 high
    'A': ['0004', '0426', '2644', '4440', '0242'], 'C': ['4536', '3616', '1605', '0501', '0110', '1030', '3041'], 'D': ['0006', '0626', '2644', '4442', '4220', '2000'], 'E': ['4606', '0600', '0040', '0333'],
    'G': ['4536', '3616', '1605', '0501', '0110', '1030', '3041', '4143', '4323'], 'I': ['2026'], 'L': ['0600', '0040'], 'M': ['0006', '0623', '2346', '4640'], 'N': ['0006', '0640', '4046'], 'O': ['1030', '3041', '4145', '4536', '3616', '1605', '0501', '0110'],
    'P': ['0006', '0636', '3645', '4544', '4433', '3303'], 'R': ['0006', '0636', '3645', '4544', '4433', '3303', '2340'], 'S': ['4536', '3616', '1605', '0504', '0413', '1333', '3342', '4241', '4130', '3010', '1001'], 'T': ['0646', '2620'],
    'V': ['0620', '2046'], 'Y': ['0623', '4623', '2320'], 'Z': ['0646', '4600', '0040'], '!': ['2622', '2120'], 'H': ['0006', '4046', '0343'], 'U': ['0601', '0110', '1030', '3041', '4146'], 'B': ['0006', '0636', '3645', '4544', '4433', '3303', '3342', '4241', '4130', '3000'], 'K': ['0006', '4602', '1340'], 'W': ['0610', '1023', '2330', '3046'], 'F': ['0600', '0646', '0333'],
}


def neon(m, text, size, col, place, r=0.10, back=True, beat=0):
    """A sign that looks along -y, its middle at the place."""
    u = size / 6; wide = len(text) * 5.6 * u - 1.6 * u
    with m.inside(place):
        for i, ch in enumerate(text):
            x = -wide / 2 + i * 5.6 * u
            for s in STROKES.get(ch, ()):
                a, b = [(x + int(s[k]) * u, 0, int(s[k + 1]) * u - size / 2) for k in (0, 2)]; m.tube([a, b], r, 'Glow', col, seg=6, alpha=beat / 4); m.toy('ball', a, r * 1.02, 'Glow', col, seg=6, fin=beat / 4); m.toy('ball', b, r * 1.02, 'Glow', col, seg=6, fin=beat / 4)
        if back:
            m.box((0, 0.45, 0), (wide + 2.2 * u, 0.2, size + 2.2 * u), 'Toy', '#120e1e', bevel=0.08, alpha=SATIN)
            for s in (-1, 1): m.toy('cyl', (s * wide * 0.4, 0.25, 0), 0.06, 0.4, 'Toy', '#cccccc', rot=(90, 0, 0), seg=8, fin=STEEL)


SPRITES = {
    'bug': ['..x....x..', '...x..x...', '..xxxxxx..', '.xx.xx.xx.', 'xxxxxxxxxx', 'x.xxxxxx.x', 'x.x....x.x', '...xx.xx..'], 'squid': ['...xx...', '..xxxx..', '.xxxxxx.', 'xx.xx.xx', 'xxxxxxxx', '..x..x..', '.x.xx.x.', 'x.x..x.x'],
    'ship': ['....x....', '...xxx...', '...xxx...', '.xxxxxxx.', 'xxxxxxxxx', 'xx.xxx.xx'], 'heart': ['.xx.xx.', 'xxxxxxx', 'xxxxxxx', '.xxxxx.', '..xxx..', '...x...'], 'skull': ['.xxxxx.', 'xxxxxxx', 'x..x..x', 'xxxxxxx', '.xx.xx.', '.x.x.x.'],
}


def pixels(m, rows, x, z, s, col, y=0.0, beat=0):
    """A picture of small bright squares, looking along -y; x, z: its middle."""
    w, h = len(rows[0]), len(rows)
    for j, row in enumerate(rows):
        i = 0
        while i < w:
            if row[i] != 'x': i += 1; continue
            k = i
            while k < w and row[k] == 'x': k += 1
            a, b, c, d = x + (i - w / 2) * s, x + (k - w / 2) * s - s * 0.08, z + (h / 2 - j - 1) * s, z + (h / 2 - j) * s - s * 0.08; m.quad([(a, y, c), (b, y, c), (b, y, d), (a, y, d)], 'Glow', col, alpha=beat / 4); i = k


def screen(m, w, h, kind, place, seed=0):
    """What somebody left running: w by h, looking along -y."""
    r = np.random.default_rng(seed)
    with m.inside(place):
        m.box((0, 0.12, 0), (w, 0.2, h), 'Toy', '#070a16', alpha=CHINA)
        if kind == 'invaders':
            for j, (n, c) in enumerate((('squid', PINK), ('bug', LIME), ('bug', GOLDEN))):
                for i in range(5): pixels(m, SPRITES[n], (i - 2) * w * 0.17, h * (0.30 - j * 0.17), w * 0.0125, c)
            pixels(m, SPRITES['ship'], w * 0.12, -h * 0.40, w * 0.014, BLUE)
            for i in range(3): m.quad([(q, 0, z) for q, z in ((i * w * 0.2 - 0.03 * w, -h * 0.25 + i * 0.1 * h), (i * w * 0.2 - 0.018 * w, -h * 0.25 + i * 0.1 * h), (i * w * 0.2 - 0.018 * w, -h * 0.18 + i * 0.1 * h), (i * w * 0.2 - 0.03 * w, -h * 0.18 + i * 0.1 * h))], 'Glow', '#ffffff', alpha=0)
        elif kind == 'race':
            for i in range(9): z0, z1 = -h * 0.48 + i * i * h * 0.0052, -h * 0.48 + (i * i + i + 0.6) * h * 0.0052; q = lambda z: w * (0.44 - 0.62 * (z / h + 0.48)); m.quad([(-q(z0), 0, z0), (q(z0), 0, z0), (q(z1), 0, z1), (-q(z1), 0, z1)], 'Glow', '#5a2a9a' if i % 2 else '#3a1c78', alpha=0)
            m.quad([(-w * 0.48, 0, -h * 0.0), (w * 0.48, 0, -h * 0.0), (w * 0.48, 0, h * 0.02), (-w * 0.48, 0, h * 0.02)], 'Glow', PINK, alpha=0)
            for i in range(7): z = h * (0.05 + i * 0.05); q = w * 0.17 * math.sqrt(max(0.05, 1 - (z / h / 0.42) ** 2)); m.quad([(-q, 0, z), (q, 0, z), (q, 0, z + h * 0.034), (-q, 0, z + h * 0.034)], 'Glow', GOLDEN if i > 2 else ORANGE, alpha=0)
            m.quad([(-w * 0.1, -0.01, -h * 0.40), (w * 0.1, -0.01, -h * 0.40), (w * 0.08, -0.01, -h * 0.28), (-w * 0.08, -0.01, -h * 0.28)], 'Glow', '#ff3040', alpha=0)
        else:   # a maze
            for i in range(9):
                for j in range(7):
                    x, z = (i - 4) * w * 0.105, (j - 3) * h * 0.125
                    if r.random() < 0.6: m.quad([(x - w * 0.04, 0, z - h * 0.007), (x + w * 0.06, 0, z - h * 0.007), (x + w * 0.06, 0, z + h * 0.007), (x - w * 0.04, 0, z + h * 0.007)], 'Glow', BLUE, alpha=0)
                    else: m.quad([(x - w * 0.006, 0, z - h * 0.05), (x + w * 0.006, 0, z - h * 0.05), (x + w * 0.006, 0, z + h * 0.06), (x - w * 0.006, 0, z + h * 0.06)], 'Glow', BLUE, alpha=0)
            pixels(m, SPRITES['skull'], w * 0.1, h * 0.06, w * 0.014, PINK, -0.01); pixels(m, SPRITES['heart'], -w * 0.21, -h * 0.19, w * 0.013, LIME, -0.01)


def strip(m, pts, col, r=0.07, beat=0): m.tube(pts, r, 'Glow', col, seg=5, alpha=beat / 4)


# ---------------------------------------------------------------- the room

def Floor(m):
    m.part = 'Floor'; r = np.random.default_rng(41); m.box((X1 / 2, Y1 / 2, -0.3), (X1 + 2, Y1 + 2, 0.6), 'Weave', '#1c1636')
    for i in range(520):   # the kind of carpet that only arcades have
        x, y = r.uniform(1, X1 - 1), r.uniform(1, Y1 - 1); c = [PINK, BLUE, LIME, GOLDEN, VIOLET, ORANGE][int(r.integers(6))]; c = shade(c, 0.62); k = int(r.integers(4)); a = r.uniform(0, 6.3); s = r.uniform(0.5, 1.3); z = 0.012 + i * 0.00002
        if k == 0: m.toy('ring', (x, y, 0.0), s, 0.09, 'Weave', c, seg=20, sides=4)
        elif k == 1: q = [(x + math.cos(a + j * 2.094) * s, y + math.sin(a + j * 2.094) * s) for j in range(3)]; m.quad([(q[0][0], q[0][1], z), (q[1][0], q[1][1], z), (q[2][0], q[2][1], z), ((q[2][0] + q[0][0]) / 2, (q[2][1] + q[0][1]) / 2, z)], 'Weave', c)
        elif k == 2: m.tube([(x + math.cos(a) * j * 0.5 + math.sin(a) * 0.4 * (j % 2), y + math.sin(a) * j * 0.5 - math.cos(a) * 0.4 * (j % 2), 0) for j in range(6)], 0.09, 'Weave', c, seg=4)
        else:
            for j in range(2): w = Vector((math.cos(a + j * 1.571), math.sin(a + j * 1.571), 0)); q = Vector((-w.y, w.x, 0)) * 0.14; p = Vector((x, y, z + j * 0.002)); m.quad([p - w * s * 0.6 - q, p + w * s * 0.6 - q, p + w * s * 0.6 + q, p - w * s * 0.6 + q], 'Weave', c)
    for i in range(60):    # what the day left behind: popcorn, coins, and tickets
        x, y = r.uniform(24, 54), r.uniform(50, 57.6)
        if not clear_((x, y, 0.4), 0.3, 0.6): continue
        if i % 3: m.toy('ball', (x, y, 0.2), (0.26, 0.22, 0.2), 'Toy', shade('#f4e6b8', r.uniform(0.85, 1)), seg=6, fin=MATT)
        else: m.toy('cyl', (x, y, 0.05), 0.24, 0.05, 'Toy', BRASS, seg=18, fin=GOLD)
    m.toy('lathe', [(0.42, 0), (0.55, 1.5), (0.5, 1.5), (0.4, 0.1)], 'Toy', '#d8303a', c=(39.5, 56.6, 0.55), rot=(0, 90, 30), seg=20); m.toy('tube', [(40.6, 57.2, 0.6), (41.9, 58.0, 0.5)], 0.07, 'Toy', '#ffffff', seg=8)
    pts = [(33 + i * 0.55, 57.2 + 0.7 * math.sin(i * 0.5), 0.05 + 0.25 * max(0, math.sin(i * 0.9))) for i in range(26)]
    for i, (a, b) in enumerate(zip(pts, pts[1:])): a, b = Vector(a), Vector(b); n = Vector((-(b - a).y, (b - a).x, 0)).normalized() * 0.3; m.print([a - n, b - n, b + n, a + n], 'ticket')


def Walls(m):
    m.part = 'Walls'; dark, r = '#241b40', np.random.default_rng(42)
    m.panel(-1, X1 + 1, 0, H, Y1 + 0.4, 0.8, 'Plaster', dark); m.panel(-1, X1 + 1, 0, H, -0.4, 0.8, 'Plaster', dark); m.panel(-1, Y1 + 1, 0, H, -0.4, 0.8, 'Plaster', '#2c1a44', axis='x'); m.panel(-1, Y1 + 1, 0, H, X1 + 0.4, 0.8, 'Plaster', '#2c1a44', axis='x')
    m.box((X1 / 2, Y1 / 2, H + 0.3), (X1 + 2, Y1 + 2, 0.6), 'Plaster', '#100d1c')
    for z, c in ((21.5, PINK), (22.4, BLUE)):
        for a, b in (((0.4, 0.3), (X1 - 0.4, 0.3)), ((0.3, 0.4), (0.3, Y1 - 0.4)), ((0.4, Y1 - 0.3), (X1 - 0.4, Y1 - 0.3))): strip(m, [(*a, z), (*b, z)], c, 0.11)
    for x, y, w, d in ((55, 0.2, 110, 0.4), (55, 61.8, 110, 0.4), (0.2, 31, 0.4, 62), (109.8, 31, 0.4, 62)): m.box((x, y, 0.9), (w, d, 1.8), 'Toy', '#0d0b16', bevel=0.06, alpha=SATIN)
    for i in range(10): x = 6 + i * 11; m.box((x, Y1 / 2, H - 0.8), (0.9, Y1, 1.6), 'Rough', '#17132a', bevel=0.05)   # beams, a duct, and black lights
    m.tube([(3, 33, 24.6), (60, 33, 24.6), (107, 33, 24.6)], 1.7, 'Sheet', '#6a6a86', seg=26); [m.ring((x, 33, 24.6), 1.75, 0.12, 'Sheet', '#8a8aa0', seg=26, rot=(0, 90, 0)) for x in range(8, 107, 9)]
    for x, y in ((18, 20), (45, 47), (73, 20), (88, 44), (36, 16), (62, 32)): m.box((x, y, H - 1.9), (8, 0.9, 0.5), 'Toy', '#1a1a22', bevel=0.05); strip(m, [(x - 3.7, y, H - 2.25), (x + 3.7, y, H - 2.25)], VIOLET, 0.16)
    m.toy('ball', (66, 47, 22.5), 2.2, 'Toy', '#d8dce8', seg=18, smooth=1, fin=STEEL); m.wire([(66, 47, 24.6), (66, 47, H)], 0.06, 'Toy', '#aaaaaa', seg=6, alpha=STEEL)   # what else hangs there
    # light, for the light maps
    for p, w, c in (((24, 53, 17), 950, '#ff5aa0'), ((44, 55, 18), 900, '#58b8ff'), ((68, 54, 17), 1100, '#ffb45a'), ((101, 52, 18), 700, '#8a6cff'), ((97, 36, 20), 1100, '#ffd9a0'), ((91, 26, 20), 500, '#ff5aa0'), ((76, 20, 17), 900, '#7dff8a'), ((66, 12, 14), 420, '#58c8ff'), ((40, 18, 17), 900, '#5aa8ff'), ((60, 28, 18), 900, '#c0d8ff'), ((74, 34, 18), 800, '#ff6ab0'), ((53, 36, 20), 1100, '#ffb070'), ((32, 32, 18), 900, '#9a6cff'), ((12, 34, 19), 1200, '#ffc890'), ((8, 12, 17), 600, '#ff5aa0'), ((28, 21, 17), 700, '#ff7ad0')): m.lamp(p, w * 2.4, 1.6, c)


def Neon(m):
    m.part = 'Neon'; S, N, W, E = (0, 0, 180), (0, 0, 0), (0, 0, 90), (0, 0, -90)
    neon(m, 'ARCADE', 5.0, PINK, at((44, 60.9, 17.2), N), 0.16); neon(m, 'GAME ON', 3.4, BLUE, at((49.5, 0.9, 24.6), S), 0.12); neon(m, 'PRIZES', 3.6, GOLDEN, at((99.4, 35.5, 25.2), E), 0.13); neon(m, 'PLAY', 4.4, LIME, at((1.0, 40, 17.5), W), 0.15); neon(m, 'YES!', 3.0, ORANGE, at((1.0, 21.5, 17), W), 0.13)
    with m.inside(at((22, 60.8, 17.2), N)): pixels(m, SPRITES['bug'], 0, 0, 0.62, LIME)
    with m.inside(at((72, 60.8, 24.4), N)): pixels(m, SPRITES['squid'], 0, 0, 0.5, VIOLET); pixels(m, SPRITES['bug'], 8, 0, 0.5, PINK); pixels(m, SPRITES['heart'], 16, 0, 0.55, '#ff3040')
    put(m, 'lamp_neon_open', 80.0, 0.9, 16, 180, 12)
    for a, b in (((24, 58, 24), (58, 44, 25)), ((58, 44, 25), (90, 30, 24)), ((36, 14, 24), (68, 26, 24.6))): string(m, [a, b], 1.7, 0.13, sag=2.2)


# ---------------------------------------------------------------- skee-ball

def holed(m, w, z0, z1, hole, r, mat, col, place, seg=40, **k):
    """An upright board, from -w/2 to w/2 and z0 to z1, with a round hole at (x, z). Looks along -y."""
    hx, hz = hole; bm = bmesh.new(); inner, outer = [], []
    corners = [math.atan2(b - hz, a - hx) for a in (-w / 2, w / 2) for b in (z0, z1)]; angles = sorted([-math.pi + i * 2 * math.pi / seg for i in range(seg)] + corners)
    for a in angles:
        c, s = math.cos(a), math.sin(a); t = min((w / 2 - hx) / c if c > 1e-9 else (-w / 2 - hx) / c if c < -1e-9 else 1e9, (z1 - hz) / s if s > 1e-9 else (z0 - hz) / s if s < -1e-9 else 1e9); inner.append(bm.verts.new((hx + c * r, 0, hz + s * r))); outer.append(bm.verts.new((hx + c * t, 0, hz + s * t)))
    n = len(angles)
    for i in range(n): bm.faces.new((inner[i], outer[i], outer[(i + 1) % n], inner[(i + 1) % n]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if sum(f.normal.y for f in bm.faces) > 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
    m.add(bm, mat, col, place, smooth=1, **k)


def Skee(m):
    m.part = 'Skee'; r = np.random.default_rng(43); top = lambda x: 5.05 + (x - 53) * 0.018
    for lane, (y, body, trim) in enumerate(((54.0, '#2a56b8', GOLDEN), (47.4, '#b82a4a', BLUE))):
        w = 5.4; x0, x1 = 52.6, 80.5
        m.slab([(x0, 0), (x1, 0), (x1, top(x1)), (x0, top(x0))], w, 'Toy', body, at((0, y, 0), (90, 0, 0)), alpha=SATIN)
        for i in range(9): m.box(((x0 + x1) / 2, y - 2.4 + i * 0.6, top((x0 + x1) / 2) + 0.012), (x1 - x0, 0.58, 0.05), 'Grain', shade('#c08a50', r.uniform(0.86, 1.1)), rot=(0, -1.03, 0), bevel=0.02, seg=1)
        for s in (-1, 1): m.tube([(x0, y + s * 2.85, top(x0) + 0.55), (x1, y + s * 2.85, top(x1) + 0.55), (84.6, y + s * 2.85, 8.4)], 0.26, 'Toy', trim, seg=10, alpha=PLASTIC); strip(m, [(x0 + 0.3, y + s * 2.76, 2.4), (x1, y + s * 2.76, 2.4)], trim, 0.09); m.box(((x0 + x1) / 2, y + s * 2.72, 1.0), (x1 - x0, 0.1, 1.6), 'Toy', shade(body, 0.6), bevel=0.04, alpha=SATIN)
        m.cloth(lambda u, v: (x1 + 4.3 * u, y + (v - 0.5) * 5.4, top(x1) + 2.4 * (1 - math.cos(u * 1.35)) / (1 - math.cos(1.35))), 12, 3, 'Grain', '#b07a44', thick=0.2)   # the ramp
        m.box((88.5, y, 3.2), (11.8, 5.8, 6.4), 'Toy', body, bevel=0.1, alpha=SATIN)
        for s in (-1, 1): m.box((90.4, y + s * 2.95, 13.2), (9.2, 0.22, 14.6), 'Toy', shade(body, 0.75), bevel=0.05, alpha=SATIN); strip(m, [(85.9, y + s * 2.95, 6.8), (85.9, y + s * 2.95, 20.4)], trim, 0.11)
        m.box((90.4, y, 20.6), (9.4, 6.1, 0.3), 'Toy', shade(body, 0.75), bevel=0.05, alpha=SATIN)
        with m.inside(at((87.0, y, 7.6), (-12, 0, -90))):   # local x is -y in the house; it leans back
            hole = (0.0, 5.9); holed(m, 5.7, -0.4, 13.0, hole, 2.05, 'Toy', '#efe6d2', None, alpha=SATIN); m.quad([(-2.85, 0.12, -0.4), (2.85, 0.12, -0.4), (2.85, 0.12, 3.6), (-2.85, 0.12, 3.6)], 'Toy', body, alpha=SATIN)
            m.toy('lathe', [(2.05, -0.1), (2.22, -0.1), (2.22, 0.75), (2.05, 0.75), (2.05, -0.1)], 'Toy', '#e02a34', c=(0, 0.05, hole[1]), rot=(90, 0, 0), seg=44, caps=False); strip(m, [(math.cos(a) * 2.36, -0.06, hole[1] + math.sin(a) * 2.36) for a in np.linspace(0, 2 * math.pi, 45)], '#ff4a50', 0.05)
            for x, z, q, c in ((0, 1.6, 1.0, BLUE), (-1.95, 10.6, 0.7, GOLDEN), (1.95, 10.6, 0.7, GOLDEN), (0, 10.4, 0.85, LIME)): m.toy('cyl', (x, -0.02, z), q, 0.05, 'Toy', '#101010', rot=(90, 0, 0), seg=26, fin=MATT); m.toy('ring', (x, -0.35, z), q + 0.08, 0.10, 'Toy', c, rot=(90, 0, 0), seg=28); m.toy('lathe', [(q, 0), (q + 0.06, 0), (q + 0.06, 0.5), (q, 0.5)], 'Toy', shade(c, 0.8), c=(x, 0.1, z), rot=(90, 0, 0), seg=28, caps=False)
            for t, x, z in (('50', 0, 3.1),): digits(m, t, x, z - 0.1, 0.16, '#d0202c', -0.03, glow=False)
        m.box((85.6, y, 22.2), (1.4, 5.9, 3.0), 'Toy', INK, bevel=0.1, alpha=SATIN)
        with m.inside(at((84.85, y, 22.2), (0, 0, -90))): digits(m, '03200' if lane else '09950', 0, 0, 0.24, '#ff4030')
        m.box((52.3, y, 3.1), (0.8, 5.2, 4.4), 'Toy', shade(body, 0.7), bevel=0.1, alpha=SATIN); m.toy('cyl', (51.86, y - 1.4, 3.8), 0.5, 0.1, 'Toy', '#c0c4cc', rot=(0, 90, 0), seg=20, fin=STEEL); m.toy('cyl', (51.82, y - 1.4, 3.8), 0.36, 0.14, 'Glow', '#ff5040', rot=(0, 90, 0), seg=16, fin=0.0)
        for i in range(4): m.toy('ball', (54.6 + i * 1.1, y + (2.45 if lane == 0 else -2.4), top(55) + 0.5 - 0.0), 0.5, 'Grain', '#8a4a2a', seg=16) if lane else None
    m.box((89.2, 50.7, 11), (0.5, 0.6, 22), 'Toy', INK, bevel=0.1, alpha=SATIN)
    # Behind the targets: the machine's own insides
    for i in range(7): m.wire([(94.6, 56.6 - i * 0.12, 8 + i * 1.4), (93, 56.4, 9 + i), (91.5, 56.7, 7.5)], 0.06, 'Toy', FAIRY[i % 5], seg=5, alpha=RUBBER)
    m.box((92.5, 56.6, 16.6), (3.2, 0.3, 2.4), 'Toy', '#1f6a3c', bevel=0.02, alpha=SATIN); [m.box((91.4 + (i % 4) * 0.7, 56.4, 15.9 + (i // 4) * 0.7), (0.4, 0.16, 0.3), 'Toy', '#15151a', alpha=PLASTIC) for i in range(12)]; m.ball((93.8, 56.3, 17.4), 0.09, 'Glow', LIME, seg=8, alpha=0.25)
    m.lamp((92, 54, 18.5), 160, 0.5, '#ff9a60')


DIGITS = {'0': 'xxx x.x x.x x.x xxx', '1': '.x. xx. .x. .x. xxx', '2': 'xxx ..x xxx x.. xxx', '3': 'xxx ..x xxx ..x xxx', '4': 'x.x x.x xxx ..x ..x', '5': 'xxx x.. xxx ..x xxx', '6': 'xxx x.. xxx x.x xxx', '7': 'xxx ..x ..x .x. .x.', '8': 'xxx x.x xxx x.x xxx', '9': 'xxx x.x xxx ..x xxx', ':': '... .x. ... .x. ...'}


def digits(m, text, x, z, s, col, y=-0.02, glow=True):
    for i, ch in enumerate(text):
        rows = DIGITS[ch].split()
        if glow: pixels(m, rows, x + (i - (len(text) - 1) / 2) * s * 4, z, s, col, y)
        else:
            for j, row in enumerate(rows):
                for k, q in enumerate(row):
                    if q == 'x': cx, cz = x + ((i - (len(text) - 1) / 2) * 4 + k - 1) * s, z + (2 - j) * s; m.quad([(cx - s / 2, y, cz - s / 2), (cx + s / 2, y, cz - s / 2), (cx + s / 2, y, cz + s / 2), (cx - s / 2, y, cz + s / 2)], 'Toy', col, alpha=SATIN)


# ---------------------------------------------------------------- prizes, and what holds on to them

SOFT_TOYS = [('wild_panda', 8), ('safari_elephant_baby', 7), ('bird_penguin', 9), ('sea_octopus', 5), ('sea_octopus_purple', 5), ('cat_orange', 10), ('critter_rabbit_white', 13), ('safari_monkey', 8), ('wild_fox', 8), ('fair_claw_prize_bear', 5.5), ('dino_brontosaurus', 2.4), ('dino_stegosaurus', 2.6), ('dragon_baby', 6), ('ghost_cute', 5), ('ghost_blue', 5), ('toy_duck', 22), ('bird_rubber_duck', 13)]
_size = {}


def plush(m, i, x, y, z, rot, big, r=None, tilt=(0, 0)):
    """A soft toy about so big, standing at z."""
    n, _ = SOFT_TOYS[i % len(SOFT_TOYS)]
    if n not in _size: v = np.array([p for b in pack(n, 10, bevel=0, smooth=75).bins.values() for p in b['v']]); _size[n] = max(v.max(0) - v.min(0)), v[:, 2].min(), v.max(0), v.min(0)
    s = big / _size[n][0] * 10; w = pack(n, s, bevel=0, smooth=75, look={'eye': ('Toy', None, 0.88)}); m.join(soft(w), at((x, y, z - _size[n][1] * s / 10), (*tilt, rot))); return big


_softs = {}


def soft(w):
    """The same, sewn: whatever isn't an eye is cloth."""
    if id(w) in _softs: return _softs[id(w)]
    o = Model('soft', house=False)
    for (part, mat), b in w.bins.items():
        c = dict(b); to = 'Weave' if mat in ('Toy', 'Rough', 'Grain', 'Slab', 'Ginger') and np.mean([q[:3] for q in b['c']]) > 0.02 else mat
        if to == 'Weave': v = b['v']; c['uv'] = [(v[i][0] * 0.62 + v[i][1] * 0.2, v[i][2] * 0.62 + v[i][1] * 0.45) for f in b['f'] for i in f]
        if (part, to) in o.bins: t = o.bins[part, to]; n = len(t['v']); t['v'] = t['v'] + c['v']; t['f'] = t['f'] + [[i + n for i in f] for f in c['f']]; t['uv'] = t['uv'] + c['uv']; t['c'] = t['c'] + c['c']; t['s'] = t['s'] + c['s']
        else: o.bins[part, to] = c
    _softs[id(w)] = o; return o


def Prizes(m):
    m.part = 'Prizes'; r = np.random.default_rng(44); x0, x1, y0, y1 = 99.6, 109.6, 26.6, 44.6
    m.box((109.75, (y0 + y1) / 2, 14), (0.2, y1 - y0, 26), 'Toy', '#3a2a6a', bevel=0.02, alpha=SATIN)
    for z in (3.4, 10.4, 18.4, 25.4):
        m.box(((x0 + x1) / 2, (y0 + y1) / 2, z - 0.2), (x1 - x0, y1 - y0, 0.4), 'Toy', '#e8e4f4', bevel=0.05, alpha=SATIN); strip(m, [(x0 - 0.06, y0, z - 0.2), (x0 - 0.06, y1, z - 0.2)], (PINK, BLUE, GOLDEN, PINK)[int(z) % 4], 0.10)
        for y in (y0, y1): strip(m, [(x0, y + (0.06 if y == y1 else -0.06), z - 0.2), (x1, y + (0.06 if y == y1 else -0.06), z - 0.2)], (PINK, BLUE, GOLDEN, PINK)[int(z) % 4], 0.08)
    for x in (x0 + 0.3, x1 - 0.3):
        for y in (y0 + 0.3, y1 - 0.3): m.box((x, y, 12.7), (0.4, 0.4, 25.4), 'Toy', '#c8c8d8', bevel=0.04, alpha=STEEL)
    k = 0
    for z in (3.4, 10.4, 18.4):
        for _ in range(420):
            x, y = r.uniform(x0 + 1.0, x1 - 1.2), r.uniform(y0 + 1.2, y1 - 1.2); s = r.uniform(2.4, 5.6) if z != 3.4 else r.uniform(2.0, 4.0)
            if not hasattr(Prizes, 'at'): Prizes.at = []
            if any(q[2] == z and math.hypot(q[0] - x, q[1] - y) < (q[3] + s) * 0.46 for q in Prizes.at) or min(near((x, y, z + s * q)) for q in (0.3, 0.6, 0.95)) < s * 0.58 + 0.55 or s > 6.6: continue
            Prizes.at.append((x, y, z, s)); plush(m, k, x, y, z, -90 + r.uniform(-40, 40), s); k += 1
    # The counter in front
    m.box((93.2, 35.5, 1.6), (4.4, 15, 3.2), 'Toy', '#4a2a8a', bevel=0.1, alpha=SATIN); m.box((93.2, 35.5, 8.0), (4.8, 15.4, 0.3), 'Glass', '#d8e8ff'); m.box((91.1, 35.5, 5.6), (0.1, 15, 4.6), 'Glass', '#d8e8ff'); strip(m, [(91.0, 28.2, 3.3), (91.0, 42.8, 3.3)], GOLDEN, 0.09); m.box((95.4, 35.5, 5.6), (0.2, 15, 4.8), 'Toy', '#2a1c50', alpha=SATIN)
    for i in range(26): x, y = 92.0 + (i % 2) * 2.0, 28.8 + (i // 2) * 1.12; n, s = (('match_candy_wrapped', 1.7), ('match_candy_swirl', 1.6), ('pickup_star', 1.4), ('match_candy_bean', 1.6), ('pickup_heart', 1.4), ('toy_yoyo', 9), ('toy_car', 7), ('toy_plane', 6))[int(r.integers(8))]; put(m, n, x, y, 3.25, r.uniform(0, 360), s, smooth=60)
    for n, y, s, z in (('pickup_trophy', 30.0, 3.4, 8.15), ('toy_jack_box', 33.4, 9, 8.15), ('toy_robot', 37.4, 11, 8.15), ('toy_rocket', 41.0, 9, 8.15)): put(m, n, 93.2, y, z, -90, s, smooth=60)


def Claw(m):
    m.part = 'Claw'; r = np.random.default_rng(45); x0, x1, y0, y1, z0, z1 = 84.6, 98.6, 7.4, 22.6, 8.4, 22.2; body = '#e0267a'; cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    m.box((cx, cy, z0 / 2), (x1 - x0, y1 - y0, z0), 'Toy', body, bevel=0.25, alpha=PLASTIC); m.box((cx, cy, z1 + 1.6), (x1 - x0 + 0.4, y1 - y0 + 0.4, 3.2), 'Toy', body, bevel=0.3, alpha=PLASTIC); m.box((cx, cy, z0 + 0.02), (x1 - x0 - 0.8, y1 - y0 - 0.8, 0.1), 'Toy', '#3a1a5a', alpha=SATIN)
    for x in (x0 + 0.35, x1 - 0.35):
        for y in (y0 + 0.35, y1 - 0.35): m.box((x, y, (z0 + z1) / 2), (0.7, 0.7, z1 - z0), 'Toy', '#d8dae4', bevel=0.12, alpha=STEEL); strip(m, [(x, y + (0.4 if y > cy else -0.4), z0), (x, y + (0.4 if y > cy else -0.4), z1)], BLUE, 0.08)
    for y in (y0 + 0.2, y1 - 0.2): m.box((cx, y, (z0 + z1) / 2), (x1 - x0 - 1.4, 0.08, z1 - z0), 'Glass', '#dcecff')
    m.box((x0 - 1.7, 20.6, 6.6), (0.10, 4.4, 13.0), 'Glass', '#dcecff', rot=(0, 7, 0))   # one of the two panes that are out
    for y in (y0 + 1.6, y1 - 1.6): m.box((cx, y, z1 - 0.6), (x1 - x0 - 1, 0.35, 0.35), 'Toy', '#c0c4cc', bevel=0.04, alpha=STEEL)
    m.box((91.0, cy, z1 - 0.9), (0.6, y1 - y0 - 3, 0.4), 'Toy', '#c0c4cc', bevel=0.04, alpha=STEEL); m.box((91.0, 15.2, z1 - 0.95), (1.9, 1.9, 0.8), 'Toy', '#2a2a34', bevel=0.12, alpha=PLASTIC); m.ball((91.0, 14.2, z1 - 1.0), 0.13, 'Glow', '#ff3030', seg=8, alpha=0.25)
    placed = []
    for i in range(900):
        x, y, s = r.uniform(x0 + 1.4, x1 - 1.4), r.uniform(y0 + 1.4, y1 - 1.4), r.uniform(2.2, 3.6); h = 0 if len(placed) < 34 else 1.5
        if x > 95 and y < 11.6: continue
        if any(q[2] == h and math.hypot(q[0] - x, q[1] - y) < (q[3] + s) * 0.33 for q in placed) or min(near((x, y, z0 + h + s * q)) for q in (0.5, 1.0)) < s * 0.55 + 0.4 or len(placed) > 58: continue
        placed.append((x, y, h, s)); plush(m, int(r.integers(17)), x, y, z0 + h, r.uniform(0, 360), s, tilt=(r.uniform(-35, 35), r.uniform(-35, 35)))
    # Where one stands to lose: the panel, the slot and the flap
    m.box((cx, y1 + 1.0, 7.6), (11, 2.4, 0.6), 'Toy', '#2a1440', rot=(-12, 0, 0), bevel=0.12, alpha=SATIN); m.toy('cyl', (cx - 2, y1 + 1.2, 8.8), 0.13, 1.8, 'Toy', '#d0d4da', seg=10, fin=STEEL); m.toy('ball', (cx - 2, y1 + 1.2, 9.8), 0.5, 'Toy', '#e02028', seg=18, fin=CHINA); m.toy('cyl', (cx + 2, y1 + 1.2, 8.1), 0.62, 0.3, 'Glow', LIME, seg=20, fin=0.25)
    m.box((96.0, y1 + 0.02, 3.2), (3.4, 0.2, 3.6), 'Toy', '#20102e', bevel=0.05, alpha=SATIN)
    for i in range(24): a = i / 24; m.bulb((x0 + 0.4 + a * 13.2, y1 + 0.24, z1 + 0.4), [GOLDEN, PINK, BLUE][i % 3], 0.13, i % 3 + 1, cap=False); m.bulb((x0 - 0.24, y0 + 0.6 + a * 14, z1 + 0.4), [GOLDEN, PINK, BLUE][i % 3], 0.13, i % 3 + 1, cap=False)
    neon(m, 'GRAB!', 1.7, '#ffffff', at((cx, y1 + 0.4, z1 + 1.8), (0, 0, 180)), 0.09, back=False); m.lamp((95, 12, 20.4), 420, 0.8, '#ffd8f0'); m.lamp((87, 18, 20.4), 420, 0.8, '#d8e4ff')
    for x in (x0 + 0.9, x1 - 0.9): strip(m, [(x, y0 + 0.8, z1 - 0.12), (x, y1 - 0.8, z1 - 0.12)], '#fff0fa', 0.13)


def Moles(m):
    m.part = 'Moles'; x0, x1, y0, y1, top = 70.4, 81.8, 9.8, 19.0, 7.6; g = '#2f9a4a'
    m.box(((x0 + x1) / 2, (y0 + y1) / 2, 3.4), (x1 - x0 - 0.6, y1 - y0 - 0.6, 6.8), 'Toy', '#8a4a22', bevel=0.15, alpha=SATIN); m.box(((x0 + x1) / 2, (y0 + y1) / 2, 7.15), (x1 - x0, y1 - y0, 0.9), 'Toy', g, bevel=0.25, alpha=SATIN)
    for x, y in ((79.6, 16.6), (79.6, 12.8), (76.0, 14.6), (72.6, 16.4), (72.6, 12.4)): m.toy('cyl', (x, y, top + 0.01), 0.95, 0.03, 'Toy', '#0c0806', seg=28, fin=MATT); m.toy('ring', (x, y, top), 1.02, 0.16, 'Toy', '#6a4322', seg=30, fin=MATT)
    r = np.random.default_rng(46)
    for i in range(26):
        x, y = r.uniform(x0 + 0.5, x1 - 0.5), r.uniform(y0 + 0.5, y1 - 0.5)
        if min(math.hypot(x - a, y - b) for a, b in ((79.6, 16.6), (79.6, 12.8), (76.0, 14.6), (72.6, 16.4), (72.6, 12.4))) > 1.5: m.toy('ball', (x, y, top), (0.34, 0.34, 0.14), 'Toy', shade('#5ac85a', r.uniform(0.7, 1.1)), seg=8, fin=SATIN)
    m.box(((x0 + x1) / 2, 19.8, 14), (x1 - x0, 1.0, 13.4), 'Toy', '#2a56b8', bevel=0.2, alpha=PLASTIC); neon(m, 'WHACK', 1.7, GOLDEN, at((76.1, 19.2, 18.4)), 0.09, back=False)
    with m.inside(at((76.1, 19.26, 13.6))): m.box((0, 0, 0), (6.4, 0.1, 2.6), 'Toy', '#0a0a12', alpha=CHINA); digits(m, '0047', 0, 0, 0.38, '#ff4030', -0.08)
    for i in range(18): a = i / 17; m.bulb((x0 + 0.3 + a * 10.8, 19.2, 20.4), [GOLDEN, '#ffffff'][i % 2], 0.13, i % 3 + 1, cap=False)
    m.tube([(81.4, 10.4, 7.8), (82.6, 9.8, 4.6), (82.2, 10.6, 2.0)], 0.07, 'Toy', '#1a1a1a', seg=6, smooth_path=4, alpha=RUBBER); m.toy('cyl', (82.4, 13.6, 0.95), 0.9, 2.4, 'Toy', '#e02a34', rot=(90, 0, 20), seg=24, bevel=0.15, fin=RUBBER); m.toy('cyl', (83.4, 16.0, 0.6), 0.2, 4.4, 'Toy', '#f0c040', rot=(80, 0, -20), seg=12)


# ---------------------------------------------------------------- the cabinets, before and behind

def Row(m):
    m.part = 'Row'; S = 180
    for x, n in ((41.2, 'cabinet_blue'), (49.6, 'cabinet_purple'), (58.0, 'cabinet_red')): put(m, n, x, 11.2, 0, S, 10)
    for x, c in ((41.2, BLUE), (49.6, VIOLET), (58.0, PINK)): strip(m, [(x - 4.12, 7.0, 0.4), (x - 4.12, 7.0, 19.0)], c, 0.08); strip(m, [(x + 4.12, 7.0, 0.4), (x + 4.12, 7.0, 19.0)], c, 0.08)
    for x, y, c in ((41.4, 18.2, 0), (50.6, 17.6, 40), (58.6, 18.0, 10)): put(m, 'casino_stool', x, y, 0, c, 8.5) if clear_((x, y, 5), 2.0, 0.4) else None
    for y in (6.0, 15.6): put(m, 'cabinet_racing', 9.6, y, 0, 90, 10)
    for x, n in ((25.6, 'cabinet_change'), (33.0, 'cabinet_token')): put(m, n, x, 59.3, 0, 0, 10)
    put(m, 'street_vending', 42.0, 59.0, 0, 0, 9); put(m, 'cabinet_prize_shelf', 1.0 + 1.6, 55.0, 0, 90, 7)
    put(m, 'cabinet_coin_pusher', 80.6, 33.0, 0, -90, 9)


def Behind(m):
    m.part = 'Behind'; r = np.random.default_rng(47); s0, s1 = 38.0, 62.0
    # The fan, on its feet, blowing at the hot side of three machines
    f = Vector((46.0, 3.0, 5.5)); w = 5.5
    for s in (-1, 1): holed(m, w, -w / 2, w / 2, (0, 0), 2.36, 'Toy', '#d8dce0', at(f + Vector((s * 0.55, 0, 0)), (0, 0, 90 * s)), alpha=PLASTIC)
    m.toy('lathe', [(2.36, -0.55), (2.36, 0.55)], 'Toy', '#c4c8cc', c=f, rot=(0, 90, 0), seg=44, caps=False)
    for a, b in (((0, w / 2), (w, 0.1)), ((0, -w / 2), (w, 0.1)), ((w / 2, 0), (0.1, w)), ((-w / 2, 0), (0.1, w))): m.box((f.x, f.y + a[0], f.z + a[1]), (1.1, b[0], b[1]), 'Toy', '#d8dce0', bevel=0.03, alpha=PLASTIC)
    for s in (-1, 1): m.box((f.x, f.y + s * 1.9, 1.4), (2.6, 0.4, 2.8), 'Toy', '#a8acb0', bevel=0.08, alpha=PLASTIC); strip(m, [(f.x + s * 0.62, f.y + math.cos(a) * 2.5, f.z + math.sin(a) * 2.5) for a in np.linspace(0, 2 * math.pi, 33)], GOLDEN, 0.045)
    # cables, plugs, and lights that nobody was meant to see
    for i in range(30):
        x = r.uniform(s0, s1); c = ['#16161c', '#202028', '#c8c8c8', '#d06a1c', '#2a5ab8'][int(r.integers(5))]; y = 5.9; z = r.uniform(2, 15); e = x + r.uniform(-7, 7); pts = [(x, y + 0.3, z), (x + 0.2, y - 0.4, z - 0.8), ((x + e) / 2, r.uniform(4.6, 5.6), max(0.3, z * 0.35 - 1)), (e, r.uniform(0.6, 5.4), 0.18), (e + r.uniform(-2, 2), 0.6, 0.18)]
        full, _ = kit.spline([Vector(p) for p in pts], [1.0] * 5, 6)
        if min(near(p) for p in full) > 0.75: m.tube(full, r.uniform(0.09, 0.17), 'Toy', c, seg=7, alpha=RUBBER)
    for i in range(9):
        x = s0 + 1 + i * 2.8; z = 11 + 2.4 * (i % 3); a, b = (x, 0.4, z + 3), (x + 4, 5.8, z + 1.5); m.wire([a, ((x * 2 + 4) / 2, 3, z + 0.4), b], 0.11, 'Toy', ['#16161c', '#d06a1c', '#26262e'][i % 3], seg=7, alpha=RUBBER)
    for x in (40.5, 51.5, 57): m.box((x, 0.7, 1.0), (3.4, 0.9, 0.5), 'Toy', '#e8e6de', bevel=0.08, alpha=PLASTIC); [m.toy('cyl', (x - 1.2 + i * 0.6, 0.7, 1.26), 0.2, 0.04, 'Toy', '#303030', seg=12) for i in range(4)]; m.ball((x + 1.4, 0.7, 1.32), 0.09, 'Glow', '#ff3a20', seg=8, alpha=0)
    for x in (41.2, 49.6, 58.0):   # each machine's back: a vent, a door that hangs open, a label
        m.box((x, 6.42, 14.0), (5, 0.12, 2.6), 'Toy', '#1a1a20', alpha=SATIN); [m.box((x, 6.34, 13.0 + i * 0.36), (4.6, 0.1, 0.12), 'Toy', '#34343c', alpha=SATIN) for i in range(6)]
        m.box((x, 6.40, 5.4), (5.4, 0.10, 6.6), 'Toy', '#3a2e24', bevel=0.02, alpha=MATT); m.label((x + 1.2, 6.33, 7.4), (2.0, 1.0), 'warning'); m.ball((x - 2.0, 6.3, 8.0), 0.10, 'Glow', LIME if x < 57 else '#ff3a20', seg=8, alpha=0.25)
    m.lamp((41, 2.4, 11.5), 200, 0.5, '#ffb060'); m.lamp((55, 2.4, 11.5), 220, 0.5, '#ff8a50'); m.lamp((62, 3, 12), 150, 0.6, '#60b8ff')
    for x in (41, 55): m.box((x, 0.5, 12.4), (1.2, 0.7, 1.8), 'Toy', '#2a2a2e', bevel=0.08, alpha=IRON); m.ball((x, 1.1, 12.2), 0.42, 'Glow', '#ffc888', seg=12, alpha=0)
    for i in range(40):
        x, y = r.uniform(36, 63), r.uniform(0.6, 5.8); q = r.random()
        if q < 0.3: m.toy('cyl', (x, y, 0.05), 0.24, 0.05, 'Toy', BRASS if i % 2 else '#c4c8cc', seg=18, fin=GOLD if i % 2 else STEEL)
        elif q < 0.7: m.toy('ball', (x, y, 0.12), (r.uniform(0.2, 0.7), r.uniform(0.2, 0.5), 0.14), 'Weave', '#6a6470', seg=8, fin=1.0)
        else: put(m, ('match_candy_wrapped', 'match_candy_bean')[i % 2], x, y, 0.15, r.uniform(0, 360), 1.2, smooth=60)
    plush(m, 10, 52.6, 1.2, 0, 200, 2.0); put(m, 'toy_ball', 60.6, 0.9, 0, 0, 6, smooth=80)


def Broken(m):
    """The big one that is out of order: in at the back, out where its picture was."""
    m.part = 'Broken'; x0, x1, y0, y1, top = 20.4, 34.4, 5.0, 16.0, 23.0; c = '#1f2a6a'; r = np.random.default_rng(48)
    m.panel(x0, x1, 0, top, y0, 0.4, 'Toy', '#2a2230', holes=((28.0, x1 + 1, 2.2, 10.2),), alpha=SATIN); m.panel(y0, y1, 0, top, x0, 0.4, 'Toy', c, axis='x', alpha=PLASTIC); m.panel(y0, y1, 0, top, x1, 0.4, 'Toy', c, holes=((y0 - 1, 7.4, 2.2, 10.2),), axis='x', alpha=PLASTIC)
    m.panel(x0, x1, 0, top, y1, 0.4, 'Toy', '#14101e', holes=((22.4, 32.4, 8.6, 17.2),), alpha=SATIN); m.box(((x0 + x1) / 2, (y0 + y1) / 2, 0.9), (x1 - x0, y1 - y0, 1.8), 'Toy', '#1a1622', alpha=SATIN); m.box(((x0 + x1) / 2, (y0 + y1) / 2, top), (x1 - x0 + 0.5, y1 - y0 + 0.5, 0.5), 'Toy', c, bevel=0.1, alpha=PLASTIC)
    for a, b in (((22.4, 8.6), (32.4, 8.6)), ((32.4, 8.6), (32.4, 17.2)), ((32.4, 17.2), (22.4, 17.2)), ((22.4, 17.2), (22.4, 8.6))): m.tube([(a[0], 16.1, a[1]), (b[0], 16.1, b[1])], 0.28, 'Toy', '#101014', seg=8, alpha=RUBBER)
    m.box((27.4, 17.6, 7.3), (13.6, 3.4, 0.7), 'Toy', '#2a2f48', rot=(-9, 0, 0), bevel=0.14, alpha=SATIN)
    for i, q in enumerate(('#e02a34', GOLDEN, '#38d06a', '#3c8cff')): m.toy('cyl', (29 + (i % 2) * 1.5, 17.0 + (i // 2) * 1.3, 7.95 - (i // 2) * 0.2), 0.48, 0.4, 'Toy', q, seg=20, bevel=0.06)
    m.toy('cyl', (24.4, 17.6, 8.6), 0.13, 1.6, 'Toy', '#c8ccd4', seg=10, fin=STEEL); m.toy('ball', (24.4, 17.6, 9.5), 0.5, 'Toy', '#e02a34', seg=18, fin=CHINA)
    m.box((27.4, 16.6, 20.4), (13.2, 0.9, 3.6), 'Toy', '#0e0c18', bevel=0.1, alpha=SATIN); neon(m, 'SPACE', 2.2, '#5a6a9a', at((27.4, 17.2, 20.4), (0, 0, 180)), 0.10, back=False)
    with m.inside(at((22.8, 16.45, 5.0), (0, 6, 180))): m.box((0, 0, 0), (4.6, 0.06, 2.6), 'Card', '#f0e8d0'); [m.box((0, -0.05, 0.6 - i * 0.55), ((3.6, 2.8, 3.2)[i], 0.02, 0.22), 'Toy', '#c0202a') for i in range(3)]
    # Its insides: boards, a power supply, wires, and a few lights that still try
    for y, z, w, h in ((9.6, 13.6, 5.4, 6.4), (13.0, 5.8, 4.0, 4.6)):
        with m.inside(at((x0 + 0.5, y, z), (0, 0, 90))):
            m.box((0, 0, 0), (w, 0.14, h), 'Toy', '#1c6a3e', bevel=0.02, alpha=SATIN)
            for i in range(int(w * h * 1.1)): a, b = r.uniform(-w / 2 + 0.4, w / 2 - 0.4), r.uniform(-h / 2 + 0.4, h / 2 - 0.4); q = (r.uniform(0.3, 1.0), 0.24, r.uniform(0.25, 0.6)); m.box((a, -0.16, b), q, 'Toy', ['#15151a', '#202028', '#c8a040', '#8a2a2a'][int(r.integers(4))], bevel=0.02, seg=1, alpha=PLASTIC)
            for i in range(5): m.toy('cyl', (r.uniform(-w / 2 + 0.5, w / 2 - 0.5), -0.4, r.uniform(-h / 2 + 0.5, h / 2 - 0.5)), 0.2, 0.7, 'Toy', '#2a4ac0', rot=(90, 0, 0), seg=14)
            for i in range(4): m.ball((-w / 2 + 0.6 + i * 0.4, -0.16, h / 2 - 0.3), 0.08, 'Glow', [LIME, '#ff3a20', GOLDEN][i % 3], seg=6, alpha=0.25 * (i % 3 + 1))
    for i in range(16):
        a, b = Vector((x0 + 0.7, r.uniform(7, 14), r.uniform(4, 16))), Vector((r.uniform(21.5, 33.8), r.uniform(12, 15.4), r.uniform(17.8, 22.6))) if i % 2 else Vector((r.uniform(22, 25), r.uniform(6, 15), 1.9)); full, _ = kit.spline([a, (a + b) / 2 + Vector((1.2, 0, -1.6)), b], [1.0] * 3, 8)
        if min(near(p) for p in full) > 0.7: m.tube(full, 0.09, 'Toy', FAIRY[i % 5], seg=6, alpha=RUBBER)
    m.box((32.6, 13.4, 3.4), (2.6, 3.4, 3.0), 'Sheet', '#b8bcc4', bevel=0.05); m.label((31.25, 13.4, 3.6), (2.2, 1.1), 'warning', rot=(0, 0, -90))
    m.lamp((24, 12, 19.5), 260, 0.5, '#7dffa0'); m.lamp((31.5, 8, 14), 150, 0.4, '#ff8a50'); m.ball((24, 12, 20.6), 0.4, 'Glow', '#b8ffd0', seg=12, alpha=0)
    # what was in the hole now stands in front
    with m.inside(at((17.6, 22.0, 4.4), (-14, 0, 150))): m.box((0, 0, 0), (9, 1.0, 7.6), 'Toy', '#101014', bevel=0.3, alpha=SATIN); m.box((0, -0.5, 0), (7.8, 0.2, 6.4), 'Toy', '#2a3438', bevel=0.3, alpha=CHINA); m.lathe([(3.0, 0), (1.0, 2.6), (0.9, 3.6)], 'Toy', '#4a4e54', c=(0, 0.6, 0), rot=(-90, 0, 0), seg=24, alpha=SATIN)


# ---------------------------------------------------------------- the middle of the room

def Hockey(m):
    m.part = 'Hockey'; x0, x1, y0, y1, z = 40.0, 64.0, 19.2, 29.6, 8.0; a, b, c, d = 41.4, 62.6, 20.6, 28.2; xm, ym = 52.0, 24.4
    m.box((xm, ym, 6.7), (x1 - x0 - 0.4, y1 - y0 - 0.4, 2.3), 'Toy', '#1a2a7a', bevel=0.2, alpha=PLASTIC); m.box((xm, ym, z - 0.06), (b - a + 0.4, d - c + 0.4, 0.12), 'Toy', '#f2f6ff', alpha=CHINA)
    for x in (43, 61): m.box((x, ym, 2.8), (3.0, 7.4, 5.6), 'Toy', '#101a4a', bevel=0.2, alpha=PLASTIC); strip(m, [(x + (1.55 if x > 50 else -1.55), ym - 3, 3), (x + (1.55 if x > 50 else -1.55), ym + 3, 3)], PINK if x > 50 else BLUE, 0.1)
    for y in (y0 + 0.5, y1 - 0.5): m.box((xm, y, z + 0.25), (x1 - x0, 0.95, 0.9), 'Toy', '#d8263a', bevel=0.16, alpha=PLASTIC); strip(m, [(x0 + 0.6, y, z + 0.74), (x1 - 0.6, y, z + 0.74)], BLUE, 0.07)
    for x in (x0 + 0.5, x1 - 0.5):
        for s in (-1, 1): m.box((x, ym + s * 3.7, z + 0.25), (0.95, 2.9, 0.9), 'Toy', '#d8263a', bevel=0.16, alpha=PLASTIC)
        m.box((x, ym, z - 0.2), (0.95, 4.6, 0.3), 'Toy', '#101014', alpha=MATT)
    for x, w, q in ((xm, 0.16, '#e02a34'), (xm - 5.6, 0.12, '#2a5ae0'), (xm + 5.6, 0.12, '#2a5ae0')): m.box((x, ym, z + 0.004), (w, d - c, 0.01), 'Toy', q, alpha=CHINA)
    for x, q, r_ in ((xm, '#e02a34', 1.7), (a, '#2a5ae0', 2.4), (b, '#2a5ae0', 2.4)): pts = [(x + math.cos(t) * r_, ym + math.sin(t) * r_, z + 0.0) for t in np.linspace(0, 2 * math.pi, 41)]; m.tube([p for p in pts if a <= p[0] <= b], 0.045, 'Toy', q, seg=4, alpha=CHINA)
    for i in range(21):
        for j in range(7): m.toy('cyl', (a + 0.6 + i * 1.0, c + 0.8 + j * 1.0, z + 0.003), 0.05, 0.012, 'Toy', '#303848', seg=6, fin=MATT)
    for s in (-1, 1): m.tube([(xm, ym + s * 5.0, z), (xm, ym + s * 5.0, 15.4), (xm, ym + s * 3.6, 16.6), (xm, 24.4, 16.8)], 0.26, 'Toy', '#c8ccd4', seg=12, smooth_path=4, alpha=STEEL)
    m.box((xm, ym, 17.6), (1.4, 5.4, 2.4), 'Toy', '#0c0c14', bevel=0.12, alpha=SATIN)
    for s in (-1, 1):
        with m.inside(at((xm + s * 0.74, ym, 17.6), (0, 0, 90 * s))): digits(m, '6:6', 0, 0, 0.32, '#ff4030')


def Hoops(m):
    m.part = 'Hoops'; r = np.random.default_rng(49); slope = lambda y: 7.4 - 0.95 + (y - 33.6) * 0.29
    for i, (cx, c) in enumerate(((47.8, ORANGE), (57.2, '#2a7ae0'))):
        x0, x1 = cx - 4.5, cx + 4.5
        m.slab([(32.6, 0), (44.6, 0), (44.6, slope(44.6)), (32.6, slope(32.6))], 9.0, 'Toy', '#20202c', at((cx, 0, 0), (90, 0, 90)), alpha=SATIN); m.cloth(lambda u, v: (x0 + 0.3 + u * 8.4, 32.7 + v * 11.8, slope(32.7 + v * 11.8) + 0.05 - 0.10 * math.sin(math.pi * u)), 8, 14, 'Weave', shade(c, 0.75), thick=0)
        m.box((cx, 32.5, 6.3), (9.2, 0.6, 1.6), 'Toy', c, bevel=0.2, alpha=PLASTIC); strip(m, [(x0 + 0.3, 32.1, 5.2), (x1 - 0.3, 32.1, 5.2)], c, 0.10)
        for x in (x0 + 0.15, x1 - 0.15): m.box((x, 38.6, 5.4), (0.3, 12.2, 8.0), 'Toy', shade(c, 0.6), rot=(16.2, 0, 0), bevel=0.05, alpha=PLASTIC); m.tube([(x, 44.4, 5), (x, 44.4, 23.4), (x, 43.6, 24.2), (x, 34, 24.2)], 0.2, 'Toy', '#c8ccd4', seg=10, smooth_path=3, alpha=STEEL); m.tube([(x, 32.8, 7), (x, 32.8, 23.4), (x, 34, 24.2)], 0.2, 'Toy', '#c8ccd4', seg=10, smooth_path=3, alpha=STEEL)
        m.box((cx, 43.5, 18.8), (8.8, 0.3, 6.6), 'Toy', '#f0f0f4', bevel=0.08, alpha=SATIN)
        for a, w, h in (((cx, 19.0), 2.6, 1.8),): [m.box((cx + q[0], 43.32, a[1] + q[1]), (q[2], 0.06, q[3]), 'Toy', '#e02a34') for q in ((0, h / 2, w, 0.14), (0, -h / 2, w, 0.14), (-w / 2, 0, 0.14, h), (w / 2, 0, 0.14, h))]
        for x in ((46.0, 49.6) if i == 0 else (55.4, 59.0)):
            m.toy('ring', (x, 41.5, 16.6), 1.36, 0.10, 'Toy', '#ff6a1c', seg=36, fin=PLASTIC); m.box((x, 43.1, 16.6), (0.6, 0.6, 0.2), 'Toy', '#ff6a1c', bevel=0.04)
            for k in range(14):   # the net
                a0 = k * 2 * math.pi / 14
                for s in (-1, 1): m.tube([(x + math.cos(a0 + s * j * 0.224) * (1.34 - 0.10 * j), 41.5 + math.sin(a0 + s * j * 0.224) * (1.34 - 0.10 * j), 16.55 - j * 0.42) for j in range(4)], 0.03, 'Toy', '#f4f4f4', seg=4, alpha=MATT)
        m.box((cx, 43.6, 22.9), (8.8, 0.8, 1.6), 'Toy', '#0c0c14', bevel=0.08, alpha=SATIN)
        with m.inside(at((cx, 43.18, 22.9))): digits(m, ('0:07', '0:31')[i].replace('0:', ':'), -2, 0, 0.22, '#ff4030'); digits(m, ('42', '88')[i], 2.2, 0, 0.22, GOLDEN)
        for k in range(12): m.bulb((x0 + 0.6 + k * 0.72, 32.72, 24.3), [c, '#ffffff'][k % 2], 0.13, k % 3 + 1, cap=False)
    m.box((52.5, 44.9, 12), (18.4, 0.3, 24), 'Toy', '#16121f', alpha=SATIN)


T_SLOPE, T_TOP, T_FROM = 0.16, 8.0, 25.0


def Pinball(m):
    m.part = 'Pinball'; r = np.random.default_rng(50); x0, x1, y0, y1 = 6.2, 18.6, 24.6, 47.2; t = lambda y: T_TOP + (y - T_FROM) * T_SLOPE; q = math.degrees(math.atan(T_SLOPE)); cx, cy = (x0 + x1) / 2, (y0 + y1) / 2; L = (y1 - y0) / math.cos(math.radians(q))
    with m.inside(at((cx, cy, t(cy)), (q, 0, 0))):   # z is off the table from here on
        m.box((0, 0, -1.5), (x1 - x0, L, 2.96), 'Toy', '#181430', bevel=0.12, alpha=PLASTIC); w, h = (x1 - x0) / 2 - 0.5, L / 2 - 0.5
        def art(p):
            v = nz.noise(Vector((p.x * 0.22, p.y * 0.22, 3))); s = 1 if nz.noise(Vector((p.x * 2.6, p.y * 2.6, 9))) > 0.52 else 0; a = Vector(rgb('#16104a')).lerp(Vector(rgb('#a01c8a')), ramp(-0.35, 0.45, v)); return a.lerp(Vector((1, 0.95, 0.8)), s * 0.8)
        bm = bmesh.new(); g = [[bm.verts.new((-w + 2 * w * i / 40, -h + 2 * h * j / 76, 0.0)) for j in range(77)] for i in range(41)]
        for i in range(40):
            for j in range(76): bm.faces.new((g[i][j], g[i + 1][j], g[i + 1][j + 1], g[i][j + 1]))
        m.add(bm, 'Toy', '#ffffff', None, smooth=1, paint=art, alpha=CHINA)
        for s in (-1, 1): m.box((s * (w + 0.25), 0, 0.3), (0.5, L, 1.1), 'Toy', '#c4c8d0', bevel=0.12, alpha=STEEL); strip(m, [(s * (w - 0.06), -h, 0.5), (s * (w - 0.06), h, 0.5)], PINK if s < 0 else BLUE, 0.07)
        m.box((0, h + 0.25, 0.4), (2 * w + 1, 0.5, 1.2), 'Toy', '#c4c8d0', bevel=0.12, alpha=STEEL); m.box((0, -h - 0.25, 0.3), (2 * w + 1, 0.5, 1.1), 'Toy', '#c4c8d0', bevel=0.12, alpha=STEEL)
        P = lambda x, y: (x - cx, (y - cy) / math.cos(math.radians(q)))
        for x, y, c in ((8.9, 36.0, PINK), (15.4, 38.4, GOLDEN), (9.0, 42.0, BLUE)):   # the bumpers
            a, b = P(x, y); m.toy('lathe', [(1.0, 0), (1.0, 0.9), (1.35, 1.0), (1.4, 1.25), (1.1, 1.5), (0, 1.62)], 'Toy', '#f4f0ff', c=(a, b, 0), seg=32, fin=CHINA); m.toy('ring', (a, b, 0.55), 1.12, 0.14, 'Toy', '#e8e4e0', seg=30, fin=RUBBER); m.toy('ring', (a, b, 1.28), 1.38, 0.06, 'Glow', c, seg=30, fin=0.25); m.toy('cyl', (a, b, 1.62), 0.6, 0.06, 'Glow', c, seg=22, fin=0.5); m.lamp((a, b, 2.4), 26, 0.4, c)
        for x, y, w_, c in ((7.6, 31.2, 1, BLUE), (17.2, 32.6, -1, PINK)):   # what throws it back
            a, b = P(x, y); m.slab([(0, 0), (w_ * 1.5, -2.6), (0, -3.4)][::w_], 0.9, 'Toy', '#e8e4f4', at((a, b, 0.0)), alpha=PLASTIC); strip(m, [(a + w_ * 0.05, b - 0.05, 0.95), (a + w_ * 1.45, b - 2.55, 0.95)], c, 0.09, 1)
        for i, (x, y) in enumerate(((12.5, 29.4), (11.4, 31.2), (13.6, 31.2), (12.5, 33.2), (12.4, 35.2), (11.6, 40.2), (13.4, 41.0), (12.6, 43.6), (7.6, 39.0), (16.8, 42.6), (16.9, 35.0))): a, b = P(x, y); m.toy('cyl', (a, b, 0.012), 0.34, 0.012, 'Glow', [GOLDEN, LIME, PINK, BLUE][i % 4], seg=18 if i % 2 else 3, fin=0.25 * (i % 3 + 1))
        for i in range(7): a, b = P(8.2 + i * 1.45, 45.7); m.toy('tube', [(a, b - 0.5, 0), (a, b - 0.5, 0.8), (a, b + 0.5, 0.8), (a, b + 0.5, 0)], 0.05, 'Toy', '#d0d4da', seg=6, fin=STEEL) if clear_((8.2 + i * 1.45, 45.7, t(45.7) + 0.8), 0.3, 0.5) else None
        for s in (-1, 1):   # a wire ramp that goes round the back
            pts = [P(7.4 + s * 0.35, 33.0) + (0.4,), P(7.3 + s * 0.35, 37) + (2.0,), P(7.3 + s * 0.35, 41) + (2.4,), P(8.0 + s * 0.35, 45.4) + (2.4,)]; m.toy('tube', pts, 0.07, 'Toy', '#d0d4da', seg=8, smooth_path=5, fin=STEEL)
        for i in range(24): a, b = P(8.0 + r.uniform(-1, 1) * 0.2 + (i % 2) * 8.8, 29 + i * 0.62); m.toy('cyl', (a - 1.2 if i % 2 == 0 else a + 1.2, b, 0.4), 0.13, 0.8, 'Toy', '#e8e4e0', seg=10, fin=RUBBER) if clear_((8.0 + (i % 2) * 8.8, 29 + i * 0.62, t(29 + i * 0.62) + 0.5), 0.3, 0.5) else None
        put(m, 'toy_rocket', *P(16.4, 44.2), 0.0, 200, 7, smooth=60) if clear_((16.4, 44.2, t(44.2) + 1), 0.9, 0.5) else None; put(m, 'ghost_cute', *P(9.6, 45.2), 0, 0, 1.6, smooth=70)
        for s in (-1, 1): a, b = P(cx + s * 6.35, 27.4); m.toy('cyl', (a, b, -1.1), 0.36, 0.5, 'Glow', '#ff3a30', rot=(0, 90, 0), seg=16, fin=0.0)
        a, b = P(17.4, 24.2); m.toy('cyl', (a, b, -0.6), 0.16, 1.8, 'Toy', '#c0c4cc', rot=(90, 0, 0), seg=10, fin=STEEL); m.toy('ball', (a, b - 0.9, -0.6), 0.36, 'Toy', '#181818', seg=14)
    for x in (x0 + 0.9, x1 - 0.9):
        for y in (y0 + 1.2, y1 - 1.2): m.box((x, y, t(y) / 2 - 1.3), (0.8, 0.8, t(y) - 2.6), 'Toy', '#a8acb8', bevel=0.1, alpha=STEEL)
    m.box((10.6, 49.2, 17.4), (9.4, 2.8, 11.4), 'Toy', '#181430', bevel=0.16, alpha=PLASTIC); m.box((10.6, 49.4, 6), (7, 2, 12), 'Toy', '#100d20', alpha=SATIN)
    with m.inside(at((10.6, 47.72, 18.4))):
        m.box((0, 0.06, 0), (8.6, 0.1, 8.6), 'Toy', '#1a0f3a', alpha=CHINA); m.toy('cyl', (1.6, 0, 1.6), 1.7, 0.03, 'Glow', ORANGE, rot=(90, 0, 0), seg=36, fin=0); m.toy('ring', (1.6, -0.05, 1.6), 2.5, 0.10, 'Glow', GOLDEN, rot=(70, 0, 20), seg=36, fin=0); pixels(m, SPRITES['ship'], -2.2, -0.4, 0.26, BLUE, -0.05); digits(m, '1984200', 0, -3.2, 0.24, '#ff8a30', -0.05)
        for i in range(22): m.ball((r.uniform(-4, 4), -0.03, r.uniform(-1.8, 4)), 0.05, 'Glow', '#ffffff', seg=5, alpha=0.25 * int(r.integers(4)))
    m.lamp((12.5, 44, 17), 200, 1.0, '#ffb070')


def Things(m):
    """What else stands about."""
    m.part = 'Things'; r = np.random.default_rng(51)
    put(m, 'cabinet_dance', 28.2, 42.6, 0, 0, 6.4)
    for x, y in ((36.0, 51.6), (40.6, 51.0), (46.0, 57.4), (30.0, 57.6), (49.6, 51.4), (24.6, 24.6)): put(m, 'casino_stool', x, y, 0, r.uniform(0, 360), 8.0) if clear_((x, y, 3), 1.9, 0.3) else print('a stool is in the way', x, y)
    for i in range(4): put(m, 'casino_rope_barrier', 92 - i * 9.0, 25.2, 0, 0, 5.4) if clear_((92 - i * 9.0, 25.2, 2), 2, 0.3) and i in (0, 1) else None
    put(m, 'fair_popcorn_cart', 20.6, 57.2, 0, 0, 5.0)
    put(m, 'toy_ball', 66.4, 32.4, 0, 0, 9, smooth=80); plush(m, 9, 88.0, 25.6, 0, 170, 3.4); plush(m, 0, 101.6, 47.0, 0, 200, 3.4); put(m, 'pickup_ticket', 36.5, 48.6, 0.3, 40, 2.0); put(m, 'bug_ant', 44.6, 56.3, 0, 70, 9)
    for x, y, c in ((29.4, 51.8, '#e8c03a'), (47.2, 58.4, '#e8c03a')): m.box((x, y, 1.5), (1.6, 1.4, 3.0), 'Toy', c, rot=(0, 0, 14), bevel=0.05, alpha=PLASTIC) if clear_((x, y, 2.0), 1.3, 0.4) else None
    # A bucket and a mop: whoever does this will be back
    m.lathe([(1.2, 0), (1.5, 2.6), (1.6, 2.6), (1.5, 2.4)], 'Toy', '#f0c030', c=(66.0, 21.6, 0), seg=26, alpha=PLASTIC); m.toy('tube', [(66.6, 21.4, 0.6), (67.4, 20.0, 10.0)], 0.16, 'Rough', '#c89a60', seg=8, fin=1.0) if clear_((67.2, 20.6, 7), 0.3, 0.8) else None


PARTS = {f.__name__: f for f in (Floor, Walls, Neon, Skee, Prizes, Claw, Moles, Row, Behind, Broken, Hockey, Hoops, Pinball, Things)}


# ---------------------------------------------------------------- what moves: forward is y, up is z

def _new(name): m = Model(name); m.part = 'Body'; return m


def SkeeBall():
    m = _new('SkeeBall'); m.toy('ball', (0, 0, 0), 0.52, 'Grain', '#9a5430', seg=30, fin=1.0); m.toy('ring', (0, 0, 0), 0.50, 0.03, 'Toy', '#e8c080', seg=36, sides=6, fin=SATIN); return m


def Mole():
    """Fed up with it: 2.3 high, round, with a helmet."""
    m = _new('Mole'); fur = '#6a4630'; m.blob([((0, 0, 0.7), (0.70, 0.68, 0.9)), ((0, 0, 1.35), (0.68, 0.66, 0.72)), ((0, 0.45, 1.25), (0.34, 0.34, 0.26))], 'Weave', fur, voxel=0.06, smooth=4, faces=1500)
    m.toy('ball', (0, 0.80, 1.32), (0.17, 0.15, 0.15), 'Toy', '#ff7a9a', seg=14, fin=CHINA)
    for s in (-1, 1): m.toy('ball', (s * 0.24, 0.58, 1.62), 0.15, 'Toy', '#ffffff', seg=14, fin=CHINA); m.toy('ball', (s * 0.22, 0.70, 1.62), 0.075, 'Toy', '#101010', seg=10, fin=CHINA); m.toy('box', (s * 0.24, 0.66, 1.79), (0.34, 0.12, 0.08), 'Toy', '#3a2418', rot=(0, s * 22, 0), bevel=0.02, fin=MATT); m.toy('ball', (s * 0.62, 0.42, 0.95), (0.22, 0.26, 0.14), 'Toy', '#ff9ab0', seg=12, rot=(0, s * 30, 0), fin=SKIN)
        # teeth: he means it
    for s in (-1, 1): m.toy('box', (s * 0.07, 0.76, 1.08), (0.12, 0.05, 0.18), 'Toy', '#fffaf0', bevel=0.02, fin=CHINA)
    m.toy('lathe', [(0.84, 0), (0.86, 0.06), (0.70, 0.10), (0.68, 0.32), (0.5, 0.55), (0.2, 0.66), (0, 0.68)], 'Toy', '#f0b020', c=(0, 0, 1.72), rot=(8, 0, 0), seg=30, fin=PLASTIC); m.toy('cyl', (0, 0.62, 2.02), 0.17, 0.2, 'Toy', '#c8ccd0', rot=(90, 0, 0), seg=16, fin=STEEL); m.toy('cyl', (0, 0.73, 2.02), 0.13, 0.03, 'Glow', '#fff0b0', rot=(90, 0, 0), seg=14, fin=0)
    return m


def Blades():
    m = _new('Blades'); m.toy('cyl', (0, 0, 0), 0.36, 0.5, 'Toy', '#20242a', rot=(90, 0, 0), seg=24, bevel=0.06); m.toy('ball', (0, 0.26, 0), (0.2, 0.1, 0.2), 'Toy', '#e02a34', seg=14)
    for i in range(3):
        with m.inside(turn(y=i * 120)): m.cloth(lambda u, v: ((v - 0.5) * (0.62 + 0.42 * math.sin(u * 2.4)), (0.5 - v) * 0.26 * (1.3 - 0.6 * u), 0.28 + u * 1.77), 14, 8, 'Toy', '#f07a20', thick=0.05, alpha=PLASTIC)
    return m


def Puck():
    m = _new('Puck'); m.toy('lathe', [(0, 0.02), (0.74, 0.02), (0.8, 0.07), (0.8, 0.25), (0.74, 0.30), (0.56, 0.30), (0.54, 0.26), (0, 0.26)], 'Toy', '#1fd860', seg=44); m.toy('ring', (0, 0, 0.29), 0.62, 0.035, 'Glow', '#a0ffb8', seg=36, fin=0); return m


def _mallet(name, col): m = _new(name); m.toy('lathe', [(0, 0.02), (0.78, 0.02), (0.85, 0.10), (0.85, 0.42), (0.76, 0.54), (0.50, 0.54), (0.40, 0.46), (0.30, 0.56), (0.28, 1.0), (0.34, 1.2), (0.24, 1.32), (0, 1.34)], 'Toy', col, seg=44, fin=CHINA); return m
def MalletRed(): return _mallet('MalletRed', '#e0202c')
def MalletBlue(): return _mallet('MalletBlue', '#2060e0')


def Basketball():
    m = _new('Basketball'); m.toy('ball', (0, 0, 0), 0.95, 'Toy', '#e0702a', seg=36, fin=RUBBER)
    for rot in ((0, 0, 0), (90, 0, 0)): m.toy('ring', (0, 0, 0), 0.945, 0.022, 'Toy', '#181008', seg=44, sides=6, rot=rot, fin=MATT)
    for s in (-1, 1): m.toy('tube', [(s * math.sqrt(max(0, 0.9025 - (0.78 * math.sin(a)) ** 2 - (0.78 * math.cos(a)) ** 2)), 0.78 * math.cos(a), 0.78 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 33)], 0.022, 'Toy', '#181008', seg=6, fin=MATT)
    return m


def Steel(): m = _new('Steel'); m.toy('ball', (0, 0, 0), 0.5, 'Toy', '#e8ecf4', seg=32, fin=STEEL); return m


def Flipper():
    m = _new('Flipper'); s = [(-0.0 + math.cos(a) * 0.40, math.sin(a) * 0.40) for a in np.linspace(math.pi / 2, math.pi * 1.5, 9)] + [(2.5 + math.cos(a) * 0.24, math.sin(a) * 0.24) for a in np.linspace(-math.pi / 2, math.pi / 2, 9)]
    m.slab(s, 0.5, 'Toy', '#f4f0e8', at((0, 0, 0.12)), alpha=PLASTIC); m.toy('tube', [(x * 1.03, y * 1.12, 0.36) for x, y in s + s[:1]], 0.09, 'Toy', '#e02a34', seg=8, fin=RUBBER); m.toy('cyl', (0, 0, 0.42), 0.22, 0.7, 'Toy', '#c8ccd4', seg=18, bevel=0.04, fin=STEEL); return m


def Claw_():
    """Three fingers, half open; it hangs from its cable."""
    m = _new('Grab'); m.toy('lathe', [(0, 0.62), (0.16, 0.6), (0.34, 0.46), (0.38, 0.1), (0.26, -0.06), (0, -0.08)], 'Toy', '#d8dce4', seg=28, fin=STEEL); m.toy('ring', (0, 0, 0.2), 0.39, 0.05, 'Toy', '#e02a7a', seg=28)
    for i in range(3):
        with m.inside(turn(i * 120)): m.toy('tube', [(0.28, 0, 0.12), (0.62, 0, -0.06), (0.74, 0, -0.44), (0.52, 0, -0.78), (0.24, 0, -0.92)], [0.085, 0.085, 0.08, 0.07, 0.05], 'Toy', '#d8dce4', seg=10, smooth_path=4, fin=STEEL); m.toy('ball', (0.62, 0, -0.06), 0.12, 'Toy', '#8a8e98', seg=12, fin=IRON); m.toy('ball', (0.24, 0, -0.92), 0.09, 'Toy', '#e02a7a', seg=10, fin=RUBBER)
    return m


def ClawArm():
    m = _new('ClawArm'); m.toy('tube', [(0, 0, 0), (0, 1, 0)], 0.075, 'Toy', '#4a4e58', seg=10, fin=IRON); return m


MOVING = dict(SkeeBall=SkeeBall, Mole=Mole, Blades=Blades, Puck=Puck, MalletRed=MalletRed, MalletBlue=MalletBlue, Basketball=Basketball, Steel=Steel, Flipper=Flipper, Grab=Claw_, ClawArm=ClawArm)
