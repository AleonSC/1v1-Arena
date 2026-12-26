"""The games on the nook's shelf: their boxes, and what's in them. The game takes them off the shelf and puts them on the table (DenShelf.cs, DenBoards.cs).

Everything lies or stands at the origin. A box's front looks along -y. Boards and cards lie the way they do in the room: side 0's end is at +x here.
"""
from base import *
from four import CHERRY, SUN, disc

BOARD, FLIP, FLIP_R, FLIP_H, MAN, MAN_R, MAN_H, LONG, SHORT = PLAN['boards']  # Floor.cs: how thick a board is, one square of each, the discs, a card
W, D, H = 0.38, 0.055, 0.27  # a box
RACK, CHIP = 0.43, (0.0165, 0.0042)  # CardGame.RackLong, and DenCards.cs: how wide and how thick a chip is
FELT, INKY, IVORY, MAPLE = '#1d7a4c', '#17181d', '#efe8d6', '#d8b483'


def box(m, low, lid):
    m.box((0, 0, H / 2), (W, D, H), 'Paint', low, bevel=0.003); m.box((0, 0, H / 2), (W + 0.004, D * 0.55, H + 0.004), 'Paint', lid, bevel=0.002, seg=1)


def band(m, words, z, high, col, ink, size):
    m.box((0, -D / 2 - 0.0006, z), (W - 0.02, 0.002, high), 'Paint', col, bevel=0.0006, seg=1)
    m.text(words, (0, -D / 2 - 0.0022, z - 0.002), size, 'Paint', ink, deep=0.0012, fine=5)


def dot(m, x, z, r, col, out=0.0, **k): m.cyl((x, -D / 2 - 0.0008 - out, z), r, 0.003, 'Paint', col, rot=(90, 0, 0), **{'seg': 24, **k})


def BoxFour(m):
    m.part = 'BoxFour'; box(m, '#1d3f9e', '#f2ecdc'); band(m, '4 IN A ROW', H * 0.79, 0.072, '#f6d23a', '#c92a24', 0.062)
    for r, row in enumerate(('.r..y..', '.yrryr.', 'ryyrryy')):  # nearly won, on a rack that reaches over the edge of the picture
        for k, c in enumerate(row): dot(m, (k - 3) * 0.050, 0.133 - r * 0.0505, 0.0205, {'.': '#122a6b', 'r': CHERRY, 'y': SUN}[c], seg=20)


def BoxFlip(m):
    m.part = 'BoxFlip'; box(m, FELT, '#f2ecdc'); band(m, 'REVERSI', H * 0.79, 0.072, INKY, IVORY, 0.066)
    for k in range(-3, 4): m.box((k * 0.056, -D / 2 - 0.0004, 0.089), (0.0022, 0.0012, 0.150), 'Paint', '#0f4a2d', smooth=1)
    for z in (0.033, 0.089, 0.145): m.box((0, -D / 2 - 0.0004, z), (W - 0.02, 0.0012, 0.0022), 'Paint', '#0f4a2d', smooth=1)
    for k, c in enumerate('wbbbw'): dot(m, (k - 2) * 0.056 + 0.028, 0.117 if k < 5 else 0, 0.0235, IVORY if c == 'w' else INKY)
    for k, c in ((-2, 'b'), (-1, 'w'), (0, 'w'), (1, 'b')): dot(m, k * 0.056 + 0.028, 0.061, 0.0235, IVORY if c == 'w' else INKY)
    dot(m, 3 * 0.056 - 0.028 + 0.004, 0.117, 0.0205, IVORY, 0.006)  # it's turning over


def BoxDraughts(m):
    m.part = 'BoxDraughts'; box(m, '#b22a24', '#f2ecdc'); band(m, 'CHECKERS', H * 0.79, 0.072, '#f2ecdc', '#1c1a22', 0.060)
    n, s = 7, 0.0505
    for r in range(3):
        for k in range(n): m.box(((k - 3) * s, -D / 2 - 0.0004, 0.133 - r * s), (s, 0.0012, s), 'Paint', '#2a201c' if (r + k) % 2 else MAPLE, smooth=1)
    for k, r, c in ((1, 0, CHERRY), (2, 1, IVORY), (4, 1, CHERRY), (5, 2, IVORY), (0, 1, IVORY)):
        dot(m, (k - 3) * s, 0.133 - r * s, 0.0205, c, 0.0015); dot(m, (k - 3) * s, 0.133 - r * s, 0.0125, shade(c, 0.82), 0.0025)
    m.text('♔' if False else 'K', (s, -D / 2 - 0.0056, 0.133 - s - 0.001), 0.022, 'Paint', SUN, deep=0.0008, fine=3)


def face(m, name, c, w, h, rot, part=None):
    """A picture of a card, with round corners, that looks along -y before it's turned."""
    outline(m, name, at(c, rot) @ turn(x=90), w, h, part)


def outline(m, name, frame, w, h, part=None, alpha=None, own=None):
    """The same, but lying: it looks along +z, its top at +y. own: the corners of the picture, rather than where it is on the sheet."""
    from props import rounded
    bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv'); u0, v0, u1, v1 = own or cell(name, inset=3)
    f = bm.faces.new([bm.verts.new((x, y, 0)) for x, y in rounded(w, h, w * 0.09, 5)])
    if f.normal.z < 0 or (bm.normal_update() or f.normal.z < 0): f.normal_flip()
    for l in f.loops: l[lay].uv = (u0 + (u1 - u0) * (0.5 + l.vert.co.x / w), v0 + (v1 - v0) * (0.5 + l.vert.co.y / h))
    m.add(bm, 'Card', (1, 1, 1), frame, smooth=1, uv='own', part=part, alpha=alpha)


def BoxCards(m):
    """The deck in its tray, and a few cards to show what's in it: a run up to the ace. Six games are played with it."""
    m.part = 'BoxCards'; w, h = 0.112, 0.157
    m.box((0, 0.0, 0.010), (0.30, 0.10, 0.020), 'Panel', WALNUT, bevel=0.004)
    m.box((0, -0.049, 0.0215), (0.304, 0.010, 0.043), 'Panel', WALNUT, bevel=0.003, seg=1)
    for k, (n, x, tilt) in enumerate(((39, -0.092, -24), (42, -0.050, -13), (47, 0.0, -2), (48, 0.052, 10), (1, 0.094, 21))):
        y, z = 0.020 - 0.0045 * k, 0.108 - 0.010 * abs(k - 2)
        t = at((x, y, z), (-9, 0, 0)) @ turn(y=tilt) @ turn(x=90)
        outline(m, 'Card%d' % n, t, w, h); outline(m, 'CardBack', t @ turn(y=180) @ move(0, 0, 0.0008), w, h)
    # The box they came in, in front.
    m.box((0, -0.020, 0.057), (0.082, 0.026, 0.074), 'Paint', '#2a4f9e', bevel=0.002); m.box((0, -0.0336, 0.057), (0.070, 0.0012, 0.060), 'Paint', '#e8dfc8', smooth=1); m.box((0, -0.0344, 0.057), (0.064, 0.0012, 0.054), 'Paint', '#c0392f', smooth=1)
    m.text('CARDS', (0, -0.0352, 0.0565), 0.0175, 'Paint', '#f6e7b8', deep=0.0006, fine=4)


def FlipBoard(m):
    m.part = 'FlipBoard'; s, n = FLIP, 8; w = n * s
    m.box((0, 0, BOARD / 2 - 0.0006), (w + 0.020, w + 0.020, BOARD - 0.0012), 'Paint', INKY, bevel=0.004); m.box((0, 0, BOARD - 0.0006), (w, w, 0.0012), 'Cloth', FELT, smooth=1)
    for k in range(n + 1):
        p = (k - n / 2) * s
        m.box((p, 0, BOARD - 0.0001), (0.0013, w + 0.0013, 0.0008), 'Paint', '#0e3f27', smooth=1); m.box((0, p, BOARD - 0.0001), (w + 0.0013, 0.0013, 0.0008), 'Paint', '#0e3f27', smooth=1)
    for x in (-1, 1):
        for y in (-1, 1): m.cyl((x * 2 * s, y * 2 * s, BOARD), 0.0032, 0.0012, 'Paint', '#0e3f27', seg=12)


def FlipDisc(m):
    """Black on top, white below: side 1's lie on their backs."""
    m.part = 'FlipDisc'; r, h = FLIP_R, FLIP_H / 2
    m.lathe([(r * 0.985, 0), (r, h * 0.35), (r * 0.985, h * 0.72), (r * 0.93, h), (r * 0.5, h * 0.97), (0, h * 0.94)], 'Gloss', INKY, seg=36, caps=False)
    m.lathe([(r * 0.985, 0), (r, h * 0.35), (r * 0.985, h * 0.72), (r * 0.93, h), (r * 0.5, h * 0.97), (0, h * 0.94)], 'Gloss', IVORY, seg=36, caps=False, rot=(180, 0, 0))


def CheckBoard(m):
    m.part = 'CheckBoard'; s, n = MAN, 8; w = n * s
    m.box((0, 0, BOARD / 2 - 0.0004), (w + 0.022, w + 0.022, BOARD - 0.0008), 'Panel', '#7c4a28', bevel=0.004)
    for r in range(n):
        for f in range(n):  # row 0 is side 0's, at +x here; column 0 is by the shelf, at +y
            m.box((-(r - 3.5) * s, -(f - 3.5) * s, BOARD - 0.0006), (s, s, 0.0012), 'Panel', '#4a2f22' if (r + f) % 2 == 0 else '#e2c08e', smooth=1)


def Man(m):
    """In whoever's colour, with a ribbed edge, and a crown to put on it."""
    m.part = 'Man'; r, h = MAN_R, MAN_H
    m.lathe([(r * 0.94, 0), (r, h * 0.14), (r, h * 0.80), (r * 0.93, h * 0.96), (r * 0.78, h), (r * 0.72, h * 0.88), (r * 0.52, h * 0.88), (r * 0.47, h), (r * 0.40, h), (r * 0.36, h * 0.90), (0, h * 0.90)], 'Plastic', '#ffffff', seg=48, alpha=1.0, wave=lambda a, t: 1 - (0.028 if 0 < t < 0.35 and math.cos(a * 24) < 0 else 0))
    m.part = 'Crown'; n = 7; r0 = MAN_R * 0.60; bm = bmesh.new(); low, top = [], []
    for i in range(n * 2):
        a = math.pi * i / n; up = 0.0125 if i % 2 == 0 else 0.0062; out = 1.16 if i % 2 == 0 else 1.05
        low.append([bm.verts.new((math.cos(a) * r0 * k, math.sin(a) * r0 * k, MAN_H)) for k in (1, 0.86)]); top.append([bm.verts.new((math.cos(a) * r0 * k * out, math.sin(a) * r0 * k * out, MAN_H + up)) for k in (1, 0.86)])
    for i in range(n * 2):
        j = (i + 1) % (n * 2)
        bm.faces.new((low[i][0], low[j][0], top[j][0], top[i][0])); bm.faces.new((low[j][1], low[i][1], top[i][1], top[j][1])); bm.faces.new((top[i][0], top[j][0], top[j][1], top[i][1]))
    m.add(bm, 'Steel', '#f0b830', smooth=30)
    for i in range(n): a = 2 * math.pi * i / n; m.ball((math.cos(a) * r0 * 1.10, math.sin(a) * r0 * 1.10, MAN_H + 0.0132), 0.0017, 'Steel', '#f7cf5a', seg=8)


def Card(m):
    """Face up, its long side along x. The game says which one it is: its picture is the whole sheet here."""
    lie = turn(z=90)  # its top towards side 1
    outline(m, None, move(0, 0, 0.0004) @ lie, SHORT, LONG, 'CardFace', alpha=1.0, own=(0, 0, 1, 1)); outline(m, 'CardBack', move(0, 0, -0.0004) @ lie @ turn(y=180), SHORT, LONG, 'CardBack', alpha=1.0)


def CardRack(m):
    """Side 0's, who sits at +x. The cards stand in its groove, at the origin, and lean back over the table: CardGame.Lean in Cards.cs."""
    m.part = 'CardRack'
    m.slab([(-0.0118, 0), (0.0128, 0), (0.0128, 0.0100), (0.0110, 0.0122), (0.0068, 0.0122), (0.0052, 0.0066), (-0.0004, 0.0066), (-0.0100, 0.0176), (-0.0118, 0.0176)], RACK, 'Panel', WALNUT, m=move(0, RACK / 2, 0) @ turn(x=90), bevel=0.0009)
    for y in (-1, 1): m.box((0.0005, y * (RACK / 2 - 0.0035), 0.0092), (0.0262, 0.0072, 0.0184), 'Panel', shade(WALNUT, 0.72), bevel=0.0018)


def Chip(m):
    """In whatever colour, with white marks round its edge."""
    m.part = 'Chip'; r, h = CHIP
    m.lathe([(0, 0), (r * 0.94, 0), (r, h * 0.16), (r, h * 0.84), (r * 0.94, h), (r * 0.66, h), (r * 0.62, h * 0.88), (0, h * 0.88)], 'Plastic', '#ffffff', seg=30, caps=False, alpha=1.0)
    for k in range(6): m.add(mark(r, h), 'Plastic', '#f6f0e2', turn(z=60 * k), smooth=30)
    m.lathe([(r * 0.44, h * 0.885), (r * 0.44, h * 0.93), (r * 0.36, h * 0.93), (r * 0.36, h * 0.885)], 'Plastic', '#f6f0e2', seg=24, caps=False)


def mark(r, h):
    """A piece of a chip's edge, a hair larger than the chip itself."""
    bm = bmesh.new(); ways = [math.radians(a) for a in (-11, -4, 4, 11)]; e = 0.00012
    rows = [[bm.verts.new((math.cos(a) * x, math.sin(a) * x, z)) for a in ways] for x, z in ((r * 0.68, h + e), (r * 0.945, h + e), (r + e, h * 0.84), (r + e, h * 0.16), (r * 0.945, -e))]
    for a, b in zip(rows, rows[1:]):
        for i in range(3): bm.faces.new((a[i], b[i], b[i + 1], a[i + 1]))
    return bm


def Games():
    m = Model('Games')
    for f in (BoxFour, BoxFlip, BoxDraughts, BoxCards, FlipBoard, FlipDisc, CheckBoard, Man, Card, CardRack, Chip): f(m)
    return m


def only(*parts):
    """Some of it, for a picture."""
    m = Games()
    for k in [k for k in m.bins if k[0] not in parts]: del m.bins[k]
    return m


BOXES = ('BoxFour', 'BoxFlip', 'BoxDraughts', 'BoxCards')
