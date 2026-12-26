"""What lies about on the battlefield: python3 things.py NAME... draws one of them. True size, standing on z = 0 with its middle at (0, 0)."""
from base import *

INKS = ['#d8392f', '#2f6fd0', '#f0b429', '#2f9e58', '#e07a2b', '#8a4fc0']
MAPLE = '#dcb27c'
SIDE = 0.048  # of a letter block
# What the walls of blocks say, in the order of Field.Things: from the far end, read from the camera's side.
WORDS = ['SARGE', 'TROOP', 'BOOM', 'DUCK', 'FIRE', 'HOLD', 'MARCH', 'SQUAD']


def block(m, c, letter, k, yaw=0, tilt=0):
    """A wooden letter block: letters on every side, in a frame of paint."""
    keep = m.place; m.place = keep @ at(c, (tilt, 0, yaw)); h = SIDE / 2; ink = INKS[k % len(INKS)]
    m.box((0, 0, 0), (SIDE - 0.001, SIDE - 0.001, SIDE - 0.001), 'Wood', MAPLE, 0.0035, 2)
    # Which way each side looks, and which way is up on it: the top one is read from the camera (+y in here).
    for i, rot in enumerate(((90, 0, 0), (90, 0, 90), (90, 0, 180), (90, 0, 270), (0, 0, 180))):
        q = turn(*rot); n = q @ Vector((0, 0, 1)); col = ink
        for x, y, w, d in ((0, 0.0175, 0.0382, 0.0032), (0, -0.0175, 0.0382, 0.0032), (0.0175, 0, 0.0032, 0.0318), (-0.0175, 0, 0.0032, 0.0318)):
            p = q @ Vector((x, y, h - 0.0008)); m.add(_box((w, d, 0.0016)), 'Paint', col, Matrix.Translation(p) @ q, smooth=1)
        p = q @ Vector((0, -0.0005, h - 0.0003)); m.text(letter, tuple(p), 0.034, 'Paint', col, 0.0009, rot, fine=1)
    m.place = keep


def _box(s):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=s, verts=bm.verts); return bm


def Blocks(n):
    """A wall of them. It runs along the room, far end (+z in the game, -y in here) first, with one more on top."""
    word = WORDS[n]; m = Model('Blocks%d' % n); dice = np.random.default_rng(n + 3); k0 = n
    for i, c in enumerate(word):
        y = (i - (len(word) - 1) / 2) * SIDE
        block(m, (dice.uniform(-0.002, 0.002), y, SIDE / 2), c, k0 + i, dice.uniform(-4, 4))
    y = (dice.integers(0, len(word) - 1) - (len(word) - 2) / 2) * SIDE
    block(m, (0.001, y, SIDE * 1.5), 'ABCXYZQK'[n], k0 + 4, dice.uniform(-16, 16))
    return m


def Block():
    """One by itself, for when a wall comes down."""
    m = Model('Block'); block(m, (0, 0, 0), 'A', 0); return m


def Tape(n):
    """Three cassettes in their cases."""
    m = Model('Tape%d' % n); dice = np.random.default_rng(n + 20)
    for i in range(3):
        z = 0.0085 + i * 0.0172; m.place = at((0, 0, z), (0, 0, dice.uniform(-7, 7)))
        m.box((0, 0, 0), (0.108, 0.069, 0.0165), 'Gloss', shade(BLACK, 1.3) if (i + n) % 2 else '#2b2f3a', 0.0015)
        m.box((0, 0, 0.0001), (0.100, 0.061, 0.0166), 'Paint', ['#e8dfc8', '#e4528f', '#f0b429', '#1f8a86', '#e07a2b', '#d9d6c9'][(i + n * 2) % 6])
        for e in (-1, 1): m.box((0, e * 0.0338, 0), (0.096, 0.0012, 0.011), 'Paint', ['#f0b429', '#e8dfc8', '#1f8a86'][(i + n) % 3])
    m.box((0, -0.004, 0.0083), (0.075, 0.036, 0.0006), 'Paint', INKS[(n * 2 + 1) % 6]); m.box((0, -0.004, 0.0087), (0.042, 0.013, 0.0006), 'Gloss', '#26282e')
    for e in (-1, 1): m.cyl((e * 0.0135, -0.004, 0.0092), 0.0042, 0.0008, 'Paint', WHITE, seg=14)
    m.place = Matrix.Identity(4); return m


def Video(n):
    """Two video tapes, standing."""
    m = Model('Video%d' % n)
    for i, (y, x) in enumerate(((-0.0145, 0.004), (0.0145, -0.005))):
        m.box((x, y, 0.0515), (0.187, 0.0255, 0.103), 'Plastic', '#1d1e22', 0.0022)
        s = 'Spine%d' % ((n * 9 + i * 5) % 40); e = -1 if i == 0 else 1
        m.box((x, y + e * 0.0128, 0.060), (0.150, 0.0006, 0.052), 'Paint', [CREAM, '#f0b429', '#e4528f', '#9fd0c8'][(n + i) % 4])
        m.box((x, y, 0.1032), (0.150, 0.019, 0.0006), 'Paint', [CREAM, '#f0b429', '#e4528f', '#9fd0c8'][(n + i) % 4])
        den.picture(m, s, (x, y, 0.1037), 0.145, 0.018, (-90, 0, 180))
        for k in (-1, 1): m.cyl((x + k * 0.052, y + e * 0.0132, 0.030), 0.012, 0.001, 'Plastic', '#0c0c0e', seg=16, rot=(90, 0, 0))
    return m


def Can():
    m = Model('Can'); r, h = 0.033, 0.122
    m.lathe([(0.0, 0.003), (0.024, 0.003), (0.0255, 0.0), (0.030, 0.008)], 'Steel', STEEL, seg=28); m.lathe([(r * 0.86, h - 0.012), (0.0275, h - 0.003), (0.0282, h), (0.0265, h), (0.0255, h - 0.005), (0.0, h - 0.005)], 'Steel', STEEL, seg=28)
    m.lathe([(0.030, 0.008), (r, 0.014)], 'Paint', '#b3241f', seg=28, caps=False); m.lathe([(r, h - 0.022), (r * 0.86, h - 0.012)], 'Paint', '#b3241f', seg=28, caps=False)
    den.wrap(m, 'Cola', (0, 0, (h - 0.008) / 2), r, h - 0.036, 28)
    m.ball((0, -0.008, h - 0.0045), (0.007, 0.010, 0.0012), 'Steel', STEEL, 12); return m


def Comics():
    """Two comics, standing like tents, and three that lie flat."""
    m = Model('Comics'); w, h = 0.085, 0.112
    for i, (x, name, yaw) in enumerate(((0.045, 'Mag0', 5), (-0.047, 'Mag2', -4))):
        m.place = at((x, 0, 0), (0, 0, yaw)); lean = 25; a = math.radians(lean); top = h * math.cos(a); foot = h * math.sin(a)
        for e in (-1, 1):
            t = turn(z=0 if e < 0 else 180)
            q = [t @ Vector(p) for p in ((-w / 2, -foot, 0.001), (w / 2, -foot, 0.001), (w / 2, 0, top), (-w / 2, 0, top))]
            m.quad([tuple(p) for p in q], 'Paper', (1, 1, 1), uv=cell(name if e < 0 else 'Mag1'))
            q = [t @ Vector(p) for p in ((w / 2, -foot + 0.002, 0.001), (-w / 2, -foot + 0.002, 0.001), (-w / 2, 0.001, top - 0.002), (w / 2, 0.001, top - 0.002))]
            m.quad([tuple(p) for p in q], 'Paint', '#d9cfb4')
    m.place = Matrix.Identity(4); return m


def Flat(n):
    """A comic to run over. n: which cover."""
    m = Model('Flat%d' % n); w, h, t = 0.170, 0.226, 0.0022
    m.box((0, 0, t / 2), (w - 0.002, h - 0.002, t), 'Paint', '#e4dcc4'); q = [(w / 2, h / 2, t + 0.0003), (-w / 2, h / 2, t + 0.0003), (-w / 2, -h / 2, t + 0.0003), (w / 2, -h / 2, t + 0.0003)]
    m.quad(q, 'Paper', (1, 1, 1), uv=cell('Mag%d' % n)); return m


def Napkin():
    """With a slice of pizza on it."""
    m = Model('Napkin'); m.box((0, 0, 0.0008), (0.20, 0.20, 0.0016), 'Cloth', '#e9e4d8', rot=(0, 0, 12))
    s = [(0, -0.085), (0.052, 0.045), (0.030, 0.056), (0, 0.060), (-0.030, 0.056), (-0.052, 0.045)]
    m.slab([(x, y) for x, y in s], 0.006, 'Paint', '#e2a63d', move(0.01, 0.0, 0.0018), 0.002); m.tube([(-0.043, 0.047, 0.008), (-0.02, 0.060, 0.010), (0.01, 0.064, 0.010), (0.04, 0.060, 0.010), (0.063, 0.047, 0.008)], 0.0085, 'Paint', '#b5722f', 8)
    for x, y in ((0.012, -0.045), (-0.008, 0.005), (0.030, 0.022), (0.004, 0.036)): m.cyl((x, y, 0.0088), 0.0115, 0.0024, 'Paint', '#b02a20', seg=14, bevel=0.0007)
    return m


def BoardGame():
    """Across from the pizza box: as high, and as much in the way."""
    m = Model('BoardGame'); w, h = 0.392, 0.052
    m.box((0, 0, h / 2), (w - 0.006, w - 0.006, h - 0.004), 'Paint', '#d9cfb4', 0.002); m.box((0, 0, h * 0.62), (w, w, h * 0.76), 'Paint', '#1c3d6e', 0.0025)
    m.box((0, 0, h + 0.0004), (w - 0.022, w - 0.022, 0.0012), 'Paint', '#f0b429'); m.box((0, 0, h + 0.0008), (w - 0.034, w - 0.034, 0.0012), 'Paint', '#234f8f')
    # A board, seen at an angle, and what it's called.
    n = 6; s = 0.030
    for i in range(n):
        for j in range(n): m.box(((i - 2.5) * s * 0.98, 0.0 - (j - 2.5) * s * 0.66 - 0.045, h + 0.0018), (s * 0.98, s * 0.66, 0.0009), 'Paint', CREAM if (i + j) % 2 else '#c0392f')
    for x, y, c in ((-0.05, -0.02, '#17181b'), (0.045, -0.075, '#17181b'), (0.015, -0.03, '#f2eee4'), (-0.03, -0.085, '#f2eee4')): m.cyl((x, y - 0.012, h + 0.005), 0.0115, 0.007, 'Gloss', c, seg=18, bevel=0.0012)
    for y, words, size, c in ((0.112, 'KING ME!', 0.066, '#f7e7b0'), (0.158, 'THE GAME OF CHECKERS', 0.0165, '#f2eee4')): m.text(words, (0, y, h + 0.0016), size, 'Paint', c, 0.0009, (0, 0, 180), fine=2)
    for e in (-1, 1): m.text('KING ME!', (0, e * (w / 2 + 0.0002), h * 0.60), 0.030, 'Paint', '#f7e7b0', 0.0007, (90, 0, 0 if e < 0 else 180), fine=2)
    return m


def Shoebox(side):
    """A side's base: a shoebox on its side, its open top towards the enemy (the front, -y). White takes the player's colour. Its writing is
    the right way up for the camera, which looks at red's from its right and at blue's from its left."""
    m = Model('Shoebox%d' % side); d, w, h, t = 0.300, 0.350, 0.180, 0.004; card, inside = '#a57a4a', '#8a6238'; e = -1 if side == 0 else 1
    m.box((0, d / 2 - t / 2, h / 2), (w - 2 * t, t, h - 2 * t), 'Paint', card); m.box((0, 0, h - t / 2), (w, d, t), 'Paint', card); m.box((0, 0, t / 2), (w, d, t), 'Paint', inside)
    for k in (-1, 1): m.box((k * (w / 2 - t / 2), 0, h / 2), (t, d, h - 2 * t), 'Paint', card)
    m.box((0, 0.0, h + 0.0004), (w * 0.52, d - 0.03, 0.001), 'Paint', (1, 1, 1), alpha=1); m.text('ARMY MEN', (0, 0.0, h + 0.0012), 0.055, 'Paint', '#f4efe0', 0.0008, (0, 0, 90 * e), fine=2)
    for k in (-1, 1): m.text('*', (e * -0.055, k * 0.10, h + 0.0012), 0.07, 'Paint', '#f4efe0', 0.0008, (0, 0, 90 * e), fine=1)
    m.box((e * (w / 2 + 0.0003), 0, h * 0.5), (0.001, d * 0.74, h * 0.46), 'Paint', (1, 1, 1), alpha=1); m.text('KEEP OUT!', (e * (w / 2 + 0.0008), 0, h * 0.5), 0.040, 'Paint', '#f4efe0', 0.0007, (90, 0, 90 * e), fine=2)
    # The lid, turned up in front like a roof.
    m.place = at((0, -d / 2 - 0.004, h - 0.001), (24, 0, 0)); m.box((0, -0.075, 0), (w + 0.010, 0.148, t), 'Paint', (1, 1, 1), alpha=1); m.box((0, -0.151, -0.009), (w + 0.010, t, 0.022), 'Paint', (0.9, 0.9, 0.9), alpha=1)
    for k in (-1, 1): m.box((k * (w / 2 + 0.003), -0.075, -0.0135), (t, 0.147, 0.022), 'Paint', (0.9, 0.9, 0.9), alpha=1)
    m.place = Matrix.Identity(4)
    for i, (x, y) in enumerate(((-0.11, 0.09), (0.10, 0.07), (-0.02, 0.10))): m.box((x, y, 0.012), (0.07, 0.05, 0.016), 'Paint', '#d8cba8', 0.003, rot=(0, 0, 20 * i))  # tissue paper
    return m


def Lamp():
    """A desk lamp, its foot at (0, 0) and its head 36 cm in front of it (towards the camera: +y in here). Glow is the bulb."""
    m = Model('Lamp'); red, joint = '#c8372c', '#d9d6cc'
    m.lathe([(0.0, 0.0), (0.058, 0.0), (0.060, 0.006), (0.054, 0.016), (0.024, 0.024), (0.015, 0.032), (0.0, 0.032)], 'Gloss', red, seg=32)
    e1, e2, hd = (0, -0.045, 0.235), (0, 0.235, 0.400), (0, 0.318, 0.352)
    for x in (-0.009, 0.009): m.tube([(x, 0, 0.030), (x, *e1[1:])], 0.0042, 'Steel', STEEL, 8); m.tube([(x, *e1[1:]), (x, *e2[1:])], 0.0042, 'Steel', STEEL, 8)
    for c in ((0, 0, 0.032), e1, e2): m.cyl(c, 0.013, 0.030, 'Gloss', joint, seg=18, rot=(0, 90, 0), bevel=0.002)
    m.tube([(0.014, -0.012, 0.06), (0.014, -0.036, 0.19)], 0.0062, 'Steel', '#c9ccd0', 8)
    m.tube([e2, hd], 0.006, 'Steel', STEEL, 8)
    m.place = at((0, 0.360, 0.268), (-7, 0, 0))
    m.lathe([(0.092, 0.0), (0.088, 0.020), (0.066, 0.058), (0.036, 0.082), (0.026, 0.092), (0.026, 0.118), (0.015, 0.126), (0.0, 0.127)], 'Gloss', red, seg=36, caps=False)
    m.lathe([(0.0, 0.080), (0.034, 0.080), (0.063, 0.057), (0.085, 0.019), (0.0895, 0.0), (0.092, 0.0)], 'Paint', '#f3ead2', seg=36, caps=False)
    m.ball((0, 0, 0.036), (0.026, 0.026, 0.032), 'Glow', '#ffdf9a', 16, part='Bulb'); m.cyl((0, 0, 0.072), 0.013, 0.022, 'Steel', BRASS, seg=16); m.place = Matrix.Identity(4)
    m.tube([(0, -0.055, 0.006), (0.03, -0.11, 0.004), (-0.02, -0.17, 0.004), (0.04, -0.25, 0.004), (0.02, -0.34, 0.004)], 0.003, 'Rubber', BLACK, 6, smooth_path=5)
    return m


def Flag(n):
    """Marks a spot: a crayon, a pencil or a paintbrush in a lump of clay. The paper flag takes the owner's colour."""
    m = Model('Flag%d' % n); high = 0.175; col = ['#f0b429', '#2f9e58', '#8a4fc0'][n]
    m.add_mesh(kit.melt([((0, 0, 0.0), (0.030, 0.028, 0.012)), ((0.012, 0.010, 0.004), (0.014, 0.013, 0.010)), ((0, 0, 0.004), (0, 0, 0.018), 0.018, 0.010)], 0.0016, 5, 700), 'Plastic', ['#e4528f', '#58b7d8', '#e07a2b'][n], smooth=80)
    if n == 0: m.cyl((0, 0, high * 0.47), 0.0052, high * 0.90, 'Paint', col, seg=6); m.cyl((0, 0, high * 0.96), 0.0052, 0.012, 'Paint', '#e9c9a0', r2=0.0016, seg=12); m.cyl((0, 0, high), 0.0017, 0.006, 'Paint', '#2a2a2e', r2=0.0002, seg=8)
    if n == 1: m.cyl((0, 0, high * 0.44), 0.0062, high * 0.84, 'Paint', col, seg=16); m.cyl((0, 0, high * 0.60), 0.0064, high * 0.34, 'Paint', shade(col, 0.55), seg=16); m.cyl((0, 0, high * 0.90), 0.0052, 0.014, 'Paint', col, r2=0.0022, seg=12)
    if n == 2: m.lathe([(0.0035, 0.012), (0.0055, 0.06), (0.0035, 0.135), (0.0045, 0.142), (0.0045, 0.160)], 'Gloss', col, seg=14); m.lathe([(0.0045, 0.160), (0.0062, 0.170), (0.0040, 0.184), (0.0003, 0.196)], 'Hair', '#5a3b22', seg=12)
    # It hangs in a gentle wave from the pole towards -x.
    bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv'); nx, w, h = 9, 0.092, 0.058; vs = []
    for i in range(nx + 1):
        t = i / nx; y = math.sin(t * 5.2) * 0.0075 * t
        vs.append([bm.verts.new((-0.004 - t * w, y, high - 0.018 - k * h - t * 0.007)) for k in (0, 1)])
    for i in range(nx):
        f = bm.faces.new((vs[i][0], vs[i][1], vs[i + 1][1], vs[i + 1][0])); g = bm.faces.new(tuple(reversed([bm.verts.new(v.co + Vector((0, 0.0009, 0))) for v in f.verts])))
    m.add(bm, 'Paint', (1, 1, 1), part='Cloth', alpha=1, smooth=80); return m


def Mine():
    """A bottle cap with a drawing pin in it."""
    m = Model('Mine'); r = 0.019
    m.lathe([(r, 0.0), (r * 1.02, 0.001), (r * 0.94, 0.006), (r * 0.80, 0.0085), (0.0, 0.0088)], 'Toy', (1, 1, 1), seg=42, wave=lambda a, t: 1 + (0.05 * math.sin(a * 21) if t < 0.4 else 0)); m.cyl((0, 0, 0.0105), 0.0075, 0.004, 'Glow', '#ff4a30', r2=0.0055, seg=18, bevel=0.0008, part='Light')
    return m


def Rocket():
    """Points along the front."""
    m = Model('Rocket'); m.lathe([(0.0, -0.034), (0.0035, -0.030), (0.0072, -0.018), (0.0072, 0.0), (0.0036, 0.006), (0.0036, 0.026), (0.0, 0.026)], 'Toy', (1, 1, 1), seg=14, rot=(-90, 0, 0))
    for k in range(4): m.add(_box((0.0014, 0.012, 0.0085)), 'Toy', (1, 1, 1), turn(y=45 + 90 * k) @ move(0, 0.021, 0.0062), smooth=1)
    return m


def Grenade():
    m = Model('Grenade'); m.ball((0, 0, 0), (0.0085, 0.0085, 0.0105), 'Toy', (1, 1, 1), 14); m.cyl((0, 0, 0.0115), 0.004, 0.006, 'Toy', (1, 1, 1), seg=10); m.box((0.0055, 0, 0.007), (0.002, 0.004, 0.014), 'Toy', (1, 1, 1), rot=(0, -20, 0)); return m


def Chip():
    """A bit of plastic."""
    m = Model('Chip'); m.box((0, 0, 0), (0.010, 0.007, 0.005), 'Toy', (1, 1, 1), 0.0012, rot=(20, 10, 30)); return m


def Basket():
    m = Model('Basket'); w = '#9a6a3c'
    for k in range(5): m.ring((0, 0, 0.018 + k * 0.021), 0.205 + k * 0.007, 0.0125, 'Wood', shade(w, 0.8 + 0.12 * (k % 2)), 40, 6)
    for k in range(26): a = k * math.pi / 13; m.cyl((math.cos(a) * 0.219, math.sin(a) * 0.219, 0.062), 0.0055, 0.115, 'Wood', shade(w, 0.72), seg=6)
    m.lathe([(0.0, 0.012), (0.196, 0.012), (0.202, 0.040), (0.170, 0.058), (0.0, 0.048)], 'Cloth', '#3f6d8a', seg=36, wave=lambda a, t: 1 + 0.015 * math.sin(a * 7)); return m


ALL = {**{'Blocks%d' % i: (lambda i=i: Blocks(i)) for i in range(8)}, **{'Tape%d' % i: (lambda i=i: Tape(i)) for i in range(4)}, **{'Video%d' % i: (lambda i=i: Video(i)) for i in range(4)}, **{'Flat%d' % i: (lambda i=i: Flat(i)) for i in range(4)},
       **{'Flag%d' % i: (lambda i=i: Flag(i)) for i in range(3)}, **{'Shoebox%d' % i: (lambda i=i: Shoebox(i)) for i in range(2)}, **{f.__name__: f for f in (Block, Can, Comics, Napkin, BoardGame, Lamp, Mine, Rocket, Grenade, Chip, Basket)}}


if __name__ == '__main__':
    names = sys.argv[1:]; kit.clear(); every = []; x = 0
    toy = bpy.data.materials.new('Toy')
    for n in names:
        _, made = ALL[n]().objects(); bpy.context.view_layer.update()
        lo = min((o.matrix_world @ Vector(c)).x for o in made for c in o.bound_box); hi = max((o.matrix_world @ Vector(c)).x for o in made for c in o.bound_box)
        for o in made: o.location.x = x - hi
        x -= hi - lo + 0.03; every += made
    bpy.context.view_layer.update(); kit.picture(os.path.join(WORK, 'things-' + names[0] + '.png'), every, (1300, 700), (0.35, 1, 0.75), 16, lens=44)
