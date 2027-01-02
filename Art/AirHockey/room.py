"""The arcade round the table. Its cabinets are the arena's other games."""
from base import *
from kit import Model, at, move, turn, bmesh, evaluated, temp

X, Y, HIGH = 4.3, 5.0, 2.35  # half the room, and its ceiling, measured from the ice
TRIM = dict(Zombies='#5cff4a', Crown='#ffc21a', Sumo='#ff5a1a', Chess='#9a7aff', Checkers='#ffd23a', Snipers='#ff3a2a', Spray='#2affe0', Archery='#ffd97a', Apex='#ff2ad0', Square='#ffe01a', Sunrise='#ff7a1a', Heist='#5ad8ff')


def picture(m, corners, name, mat='Decal', flip=False, crop=None):
    u0, v0, u1, v1 = cell(name, flip=flip)
    if crop:
        a, b, c, d = crop
        u0, u1, v0, v1 = u0 + (u1 - u0) * a, u0 + (u1 - u0) * c, v0 + (v1 - v0) * b, v0 + (v1 - v0) * d
    m.quad(corners, mat, '#ffffff', uv=(u0, v0, u1, v1), alpha=0)


SHAPE = [(-0.34, 0.05), (-0.34, 0.76), (-0.45, 0.80), (-0.45, 0.88), (-0.17, 0.99), (-0.02, 1.47), (-0.27, 1.51), (-0.30, 1.76), (-0.26, 1.80), (0.36, 1.80), (0.36, 0.05)]  # (y, height), front to back


def Cabinet(game):
    """An upright machine, 0.64 wide, facing -y."""
    m = Model(game)
    trim, w = TRIM[game], 0.32
    for s in (1, -1):
        bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv')
        pts = SHAPE if s > 0 else SHAPE[::-1]
        f = bm.faces.new([bm.verts.new((s * w, y, z)) for y, z in pts])
        u0, v0, u1, v1 = cell(game)
        for l in f.loops:
            y, z = l.vert.co.y, l.vert.co.z
            u, v = (y + 0.45) / 0.81, (z - 0.05) / 1.75
            l[lay].uv = (u0 + (u1 - u0) * (0.5 + (u - 0.5) * 0.62 * s), v0 + (v1 - v0) * (0.02 + 0.96 * v))
        bm.normal_update()
        if f.normal.x * s < 0: f.normal_flip()
        m.add(bm, 'Decal', '#ffffff', uv='own', smooth=1)
        m.tube([(s * w, y, z) for y, z in SHAPE[:10]], 0.011, 'Glow', kit.shade(trim, 0.8), seg=6, smooth=60, alpha=0)
    black = '#101018'
    def across(a, b, mat='Paint', col=black, name=None, inset=0.0, crop=None):
        (y0, z0), (y1, z1) = a, b
        c = [(-w + inset, y0, z0), (w - inset, y0, z0), (w - inset, y1, z1), (-w + inset, y1, z1)]
        if name: picture(m, c, name, mat, crop=crop)
        else: m.quad(c, mat, col)
    across(SHAPE[0], SHAPE[1])
    across(SHAPE[1], SHAPE[2]); across(SHAPE[2], SHAPE[3], col=trim)
    across(SHAPE[3], SHAPE[4], name='Panel' if hash_(game) % 2 else 'Panel2')
    across(SHAPE[5], SHAPE[6]); across(SHAPE[7], SHAPE[8]); across(SHAPE[8], SHAPE[9])
    # The screen, set back a little behind a dark frame.
    y0, z0, y1, z1 = -0.155, 1.005, -0.03, 1.46
    across((y0, z0), (y1, z1), col='#050508')
    k = lambda t, back: (y0 + (y1 - y0) * t - 0.004 + back, z0 + (z1 - z0) * t)
    across(k(0.07, 0), k(0.95, 0), 'Screen', name=game, inset=0.045)
    # The lit title.
    across((-0.274, 1.525), (-0.303, 1.745), 'Screen', name=game + 'Title', inset=0.012, crop=(0.02, 0.05, 0.98, 0.95))
    # Coin door, joystick and buttons.
    picture(m, [(-0.13, -0.343, 0.16), (0.13, -0.343, 0.16), (0.13, -0.343, 0.52), (-0.13, -0.343, 0.52)], 'Coin')
    up = turn(-math.degrees(math.atan2(0.11, 0.28)) * -1)
    def on(x, t, h=0.0):
        return at((x, -0.45 + 0.28 * t, 0.88 + 0.11 * t)) @ turn(21.4) @ move(0, 0, h)
    for side, c in ((-0.17, '#ff3a2a'), (0.10, '#2a8aff')):
        old = m.place
        m.place = old @ on(side, 0.45)
        m.cyl((0, 0, 0.022), 0.005, 0.05, 'Metal', '#c0c8d4', seg=8); m.ball((0, 0, 0.052), 0.016, 'Paint', c, seg=12)
        for i in range(4):
            m.cyl((0.055 + (i % 2) * 0.042, 0.018 - (i // 2) * 0.042, 0.005), 0.0145, 0.012, 'Glow', kit.shade(('#ff4a3a', '#ffe03a', '#3aff7a', '#4ab8ff')[i], 0.5), seg=12, alpha=0)
        m.place = old
    m.box((0, 0.36, 0.92), (0.62, 0.01, 1.72), 'Paint', black)
    return m


def hash_(s):
    return sum(ord(c) * (i + 1) for i, c in enumerate(s))


def neon(m, words, c, size, col, face=0, thick=0.011, font='DelaGothicOne-Regular', deep=0.05):
    """Glass letters: the outlines of the words as tubes."""
    cu = bpy.data.curves.new('n', 'FONT')
    cu.body, cu.size, cu.align_x, cu.align_y, cu.resolution_u = words, size, 'CENTER', 'CENTER', 3
    path_ = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Fonts', font + '.ttf')
    cu.font = bpy.data.fonts.load(path_, check_existing=True)
    cu.fill_mode, cu.bevel_depth, cu.bevel_resolution = 'NONE' if hasattr(cu, 'fill_mode') else cu.fill_mode, thick, 1
    m.add_mesh(evaluated(temp(cu)), 'Glow', col, at(c, (0, 0, face)) @ turn(90) @ move(0, 0, deep), smooth=70, alpha=0)


def Claw():
    """A machine full of toys nobody has ever won."""
    m = Model('Claw')
    m.box((0, 0, 0.36), (0.84, 0.84, 0.72), 'Paint', '#b0127a', bevel=0.02)
    m.box((0, 0, 1.76), (0.84, 0.84, 0.24), 'Paint', '#b0127a', bevel=0.02)
    for sx in (1, -1):
        for sy in (1, -1):
            m.box((sx * 0.395, sy * 0.395, 1.18), (0.04, 0.04, 0.94), 'Metal', '#ffd0ee', bevel=0.006)
    import random
    r = random.Random(8)
    for i in range(46):
        x, y, s = r.uniform(-0.33, 0.33), r.uniform(-0.33, 0.33), r.uniform(0.05, 0.085)
        z = 0.74 + r.uniform(0, 0.16) + 0.10 * (1 - (x * x + y * y) / 0.2)
        c = r.choice(('#ff6a9a', '#ffd23a', '#5affea', '#8a6aff', '#7aff6a', '#ff8a3a', '#f4f4f4'))
        m.ball((x, y, z), s, 'Paint', c, seg=10)
        for e in (1, -1): m.ball((x + e * s * 0.7, y, z + s * 0.75), s * 0.42, 'Paint', c, seg=8)
    m.tube([(0.05, -0.05, 1.64), (0.05, -0.05, 1.30)], 0.008, 'Metal', '#d0d8e4', seg=6)
    for i in range(3):
        a = i * 2.094
        m.tube([(0.05, -0.05, 1.31), (0.05 + math.cos(a) * 0.07, -0.05 + math.sin(a) * 0.07, 1.25), (0.05 + math.cos(a) * 0.045, -0.05 + math.sin(a) * 0.045, 1.17)], 0.007, 'Metal', '#d0d8e4', seg=6)
    m.box((0, 0, 1.635), (0.7, 0.7, 0.012), 'Glow', '#ffe9ff', alpha=0)
    picture(m, [(-0.34, -0.424, 1.66), (0.34, -0.424, 1.66), (0.34, -0.424, 1.86), (-0.34, -0.424, 1.86)], 'Prize', 'Screen', crop=(0, 0.3, 1, 0.75))
    m.box((0.2, -0.43, 0.24), (0.26, 0.03, 0.24), 'Paint', '#101018', bevel=0.008)
    m.box((0, -0.45, 0.70), (0.84, 0.10, 0.05), 'Paint', '#ffd23a', bevel=0.01)
    for e in (1, -1):
        for a, b, c2, d in (((-0.4, e * 0.415, 0.72), (0.4, e * 0.415, 0.72), (0.4, e * 0.415, 1.64), (-0.4, e * 0.415, 1.64)), ((e * 0.415, -0.4, 0.72), (e * 0.415, 0.4, 0.72), (e * 0.415, 0.4, 1.64), (e * 0.415, -0.4, 1.64))):
            m.quad((a, b, c2, d), 'Glass', '#ffffff')
    return m


def hexagon(m, c, r, col, thick=0.014):
    pts = [(c[0] + r * math.cos(math.radians(60 * i)), c[1] + r * math.sin(math.radians(60 * i)), c[2]) for i in range(6)]
    for a, b in zip(pts, pts[1:] + pts[:1]):
        m.tube([a, b], thick, 'Glow', col, seg=6, alpha=0)


def Room():
    m = Model('Room')
    m.quad([(-X, -Y, FLOOR), (X, -Y, FLOOR), (X, Y, FLOOR), (-X, Y, FLOOR)], 'Carpet', '#ffffff')
    m.quad([(-X, Y, HIGH), (X, Y, HIGH), (X, -Y, HIGH), (-X, -Y, HIGH)], 'Paint', '#0b0b14')
    for s in (1, -1):
        for wall, (a, b) in (('end', ((-s * X, -s * Y), (s * X, -s * Y))), ('side', ((-s * X, s * Y), (-s * X, -s * Y)))):
            (x0, y0), (x1, y1) = a, b
            m.quad([(x1, y1, FLOOR), (x0, y0, FLOOR), (x0, y0, HIGH), (x1, y1, HIGH)], 'Paint', '#20123c')
            d = Vector((x1 - x0, y1 - y0, 0)).normalized(); n = Vector((-d.y, d.x, 0)) * 0.03
            for h, col in ((1.32, '#ff2ea6'), (1.40, '#19d8ff')):
                m.tube([(x0 + n.x, y0 + n.y, h), (x1 + n.x, y1 + n.y, h)], 0.013, 'Glow', col, seg=6, alpha=0)
            m.box(((x0 + x1) / 2, (y0 + y1) / 2, FLOOR + 0.06), (abs(x1 - x0) + 0.05, abs(y1 - y0) + 0.05, 0.12), 'Paint', '#0a0a10')
    # Machines along the walls: rows behind both players, and down both sides.
    def put(game, x, y, face):
        m.merge(Cabinet(game), at((x, y, FLOOR), (0, 0, face)))
    rows = [('Apex Square Heist Zombies Spray', 1), ('Crown Sunrise Sumo Snipers Archery', -1)]
    for names, s in rows:
        for i, g in enumerate(names.split()):
            put(g, (i - 2) * 0.80 * s, s * (Y - 0.55), 0 if s > 0 else 180)
    for i, g in enumerate('Chess Zombies Apex Checkers Heist Spray Square'.split()):
        put(g, X - 0.55, (i - 3) * 0.92, -90)
    for i, g in enumerate('Archery Sumo Crown Snipers Apex Sunrise Chess'.split()):
        put(g, -(X - 0.55), (i - 3) * 0.92, 90)
    for x, y, f in ((-2.9, 4.3, 20), (2.9, 4.3, -20), (2.9, -4.3, 200), (-2.9, -4.3, 160)):
        m.merge(Claw(), at((x, y, FLOOR), (0, 0, f)))
    # Neon on the walls.
    neon(m, 'AIR HOCKEY', (0, Y, 1.86), 0.52, '#ff2ea6', 0)
    neon(m, 'GAME ON', (0, -Y, 1.86), 0.52, '#19d8ff', 180)
    neon(m, 'ARCADE', (X, 0, 1.86), 0.56, '#ffb21a', -90)
    neon(m, 'PLAY LOUD', (-X, 0, 1.86), 0.52, '#7aff5a', 90)
    # Hexagons of light over the table, which the ice mirrors, and beams between them.
    for i, (x, y) in enumerate([(0, 0)] + [(0.95 * math.cos(math.radians(30 + 60 * k)), 0.95 * math.sin(math.radians(30 + 60 * k))) for k in range(6)] + [(0, 1.9), (0, -1.9)]):
        hexagon(m, (x, y, HIGH - 0.12), 0.50, '#dfe8ff' if i == 0 else '#8a5cff' if i < 7 else '#ff5a4a' if y > 0 else '#4a8aff')
    for y in np.linspace(-4, 4, 6):
        m.box((0, y, HIGH - 0.05), (X * 2, 0.10, 0.10), 'Metal', '#30323f', bevel=0.01)
    return m
