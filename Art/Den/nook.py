"""The nook behind the near wall: a table for two, a shelf full of games, and a lamp. The games you can really play are in games.py, and it's the game that puts them on the shelf.

All of it but its floor and what stands on it is only shown with that wall, once you look that way: see DenRoom.cs.
"""
import random
from base import *
from stored import plant, stored

LEFT, RIGHT, BACK, HIGH = PLAN['nook']  # Floor.cs: from where to where, how far it goes back, how high it is
MID, TOP = (LEFT + RIGHT) / 2, 2.06     # of the opening
TX, TZ, _ = PLAN['things']['GameTable']
BULB = (TX, 1.76, TZ)
SWITCH = PLAN['switches']['Nook']  # Floor.Switches: x, z and how high
TEAL, FRAME = '#6fa79a', '#efe7d2'
BOX_STEP, BOX_Y, BOX_Z = PLAN['boxes']  # Floor.cs: how far apart the games stand on the shelf, how high up, and where
LEVELS = [0.07, 0.45, BOX_Y - 0.0145, 1.25, 1.66]  # the shelf's boards
DEPTH = 0.26


def Walls(m, wall, block):
    """wall, block: room.py's."""
    import hall
    z = DEEP + BACK
    paper = dict(paper=('Plaster', TEAL), tall=HIGH)
    m.part = 'Near'
    wall(m, move(-LEFT, DEEP, 0) @ turn(z=-90) @ move(-BACK, 0, 0), BACK - 0.02, [], **paper); wall(m, move(-RIGHT, DEEP, 0) @ turn(z=90) @ move(0.02, 0, 0), BACK - 0.02, [], **paper)  # up to the frame round the opening 
    m.quad([spot(RIGHT, -z, 0), spot(LEFT, -z, 0), spot(LEFT, -z, HIGH), spot(RIGHT, -z, HIGH)], 'Plaster', TEAL); block(m, LEFT - 0.02, RIGHT + 0.02, HIGH - 0.085, HIGH + 0.01, -z - 0.01, -z + 0.03, 'Panel', '#7c4f2e', bevel=0.004)  # the shelf hides most of this one
    m.quad([spot(LEFT, -DEEP, HIGH), spot(LEFT, -z, HIGH), spot(RIGHT, -z, HIGH), spot(RIGHT, -DEEP, HIGH)][::-1], 'Plaster', '#e6dfce')
    for q in (-DEEP - 0.55, -DEEP - 1.12): block(m, LEFT - 0.02, RIGHT + 0.02, HIGH - 0.085, HIGH + 0.01, q - 0.045, q + 0.045, 'Panel', '#6b4326', bevel=0.006)
    # Round the opening: a frame, its corners rounded off, and the back of the wall over it.
    for x in (LEFT - 0.042, RIGHT + 0.042): block(m, x - 0.048, x + 0.048, 0, TOP + 0.09, -DEEP - 0.045, -DEEP + 0.036, 'Paint', FRAME, bevel=0.008)  # over the ends of the walls on both sides
    block(m, LEFT - 0.1, RIGHT + 0.1, TOP, TOP + 0.1, -DEEP - 0.03, -DEEP + 0.040, 'Paint', FRAME, bevel=0.008); block(m, LEFT, RIGHT, TOP + 0.05, HIGH, -DEEP - 0.03, -DEEP - 0.012, 'Plaster', TEAL)
    r = 0.30
    for x, s in ((LEFT, 1), (RIGHT, -1)):
        q = [(0, 0)] + [(r - r * math.sin(a), -r + r * math.cos(a)) for a in (math.radians(90 * k / 8) for k in range(9))][::-1]
        q = [(-s * u, v) for u, v in q]
        if sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(q, q[1:] + q[:1])) < 0: q = q[::-1]
        m.slab(q, 0.045, 'Paint', FRAME, m=move(-x, DEEP + 0.022, TOP) @ turn(x=90), bevel=0.004)
    # What it's called.
    c = spot(MID, -DEEP + 0.022, 2.335); m.box(tuple(c), (0.86, 0.030, 0.165), 'Panel', '#8f5f38', bevel=0.010); m.box(tuple(c + Vector((0, -0.0155, 0))), (0.82, 0.004, 0.128), 'Paint', '#274b47', bevel=0.002, seg=1)
    m.text('GAME NOOK', tuple(c + Vector((0.004, -0.0185, -0.003))), 0.096, 'Paint', '#f6d99a', deep=0.0025, fine=4)
    for s in (-1, 1): m.cyl(tuple(c + Vector((s * 0.385, -0.019, 0))), 0.012, 0.005, 'Steel', BRASS, rot=(90, 0, 0), seg=16)
    # Covers worth framing, over the stools.
    for i, (x, q, y, col) in enumerate(((LEFT, -2.80, 1.50, '#3a2417'), (LEFT, -3.36, 1.44, '#26262a'), (RIGHT, -3.36, 1.51, '#7a4a28'), (RIGHT, -2.80, 1.45, '#3a2417'))):
        s = 1 if x == LEFT else -1; w, h = 0.36, 0.48; keep, m.place = m.place, m.place @ Matrix.Translation(spot(x + s * 0.012, q, y)) @ turn(z=-90 * s)
        m.box((0, 0, 0), (w + 0.07, 0.024, h + 0.07), 'Panel', col, bevel=0.006); m.box((0, -0.010, 0), (w + 0.02, 0.008, h + 0.02), 'Paint', '#f2ecdc', bevel=0.002)
        picture(m, 'Mag%d' % i, (0, -0.0155, 0), w - 0.02, h - 0.02); m.place = keep
    Lamp(m)
    hall.plate(m, hall.looks_right(LEFT, -z, -DEEP)[0], z + SWITCH[1], SWITCH[2], 'switch')
    m.part = 'Nook'
    m.quad([spot(LEFT, -DEEP, 0), spot(LEFT, -z, 0), spot(RIGHT, -z, 0), spot(RIGHT, -DEEP, 0)], 'Carpet', NEUTRAL, cuts=2)
    r = 0.72; p = spot(TX, TZ, 0)
    for a, b, col in ((0, 0.20, '#d9a441'), (0.20, 0.34, '#e8dfc8'), (0.34, 0.50, '#b8432f'), (0.50, 0.62, '#e8dfc8'), (0.62, 0.72, '#274b47')):
        m.lathe(([(b + 0.004, 0), (b + 0.004, 0.005)] if b == r else []) + [(b, 0.0105), (a, 0.0105)], 'Cloth', col, c=p, seg=64, caps=False)
    m.part = 'Body'


def Lamp(m):
    """Low over the table."""
    x, y, z = BULB; c = spot(x, z, 0); m.tube([c + Vector((0, 0, HIGH)), c + Vector((0, 0, y + 0.13))], 0.0045, 'Plastic', INK, seg=8)
    m.lathe([(0.05, 0), (0.05, 0.012), (0.012, 0.022), (0, 0.022)], 'Steel', BRASS, c=c + Vector((0, 0, HIGH - 0.022)), seg=24)
    out = [(0.205, -0.040), (0.190, 0.010), (0.140, 0.068), (0.070, 0.108), (0.034, 0.120)]
    m.lathe(out, 'Shade', '#d8543c', c=c + Vector((0, 0, y)), seg=40, caps=False); m.lathe([(r - 0.003, h - 0.002) for r, h in out][::-1], 'Paint', '#f6e7c8', c=c + Vector((0, 0, y)), seg=40, caps=False)
    m.ring(c + Vector((0, 0, y - 0.040)), 0.205, 0.004, 'Steel', BRASS, seg=40); m.cyl(c + Vector((0, 0, y + 0.125)), 0.020, 0.030, 'Steel', BRASS, seg=16)
    m.ball(c + Vector((0, 0, y + 0.012)), (0.030, 0.030, 0.036), 'Glow', '#ffd9a0', seg=16, alpha=0.25)


def flat(m, c, w, d, h, col, words, ink, rot=0.0):
    """A box that lies there, with its name along the front (-y). c: the middle of its underside."""
    keep, m.place = m.place, m.place @ at(c, (0, 0, rot))
    m.box((0, 0, h * 0.34), (w - 0.006, d - 0.006, h * 0.68), 'Paint', shade(col, 0.72), bevel=0.002, seg=1); m.box((0, 0, h * 0.62), (w, d, h * 0.76), 'Paint', col, bevel=0.003, seg=1)
    if words: m.text(words, (0, -d / 2 - 0.0004, h * 0.61), min(h * 0.62, (w - 0.05) / (0.62 * len(words))), 'Paint', ink, deep=0.0009, fine=2)
    m.place = keep


def upright(m, x, y, z, w, d, h, col, tone, lean=0.0):
    """A box on its end, its back to the front, like a book."""
    keep, m.place = m.place, m.place @ at((x, y, z), (0, lean, 0))
    m.box((w / 2, 0, h / 2), (w - 0.002, d, h), 'Paint', col, bevel=0.003, seg=1); m.box((w / 2, -d / 2 - 0.0004, h * 0.62), (w * 0.62, 0.0014, h * 0.46), 'Paint', tone, smooth=1); m.box((w / 2, -d / 2 - 0.0004, h * 0.14), (w * 0.5, 0.0014, w * 0.5), 'Paint', tone, smooth=1)
    m.place = keep


def die(m, c, s, col, dots, rot=(0, 0, 0)):
    keep, m.place = m.place, m.place @ at(c, rot); m.box((0, 0, 0), (s, s, s), 'Plastic', col, bevel=s * 0.12, seg=3); q = s * 0.26
    five = [(0, 0), (-q, -q), (q, q), (-q, q), (q, -q)]
    for x, z in five[:3]: m.cyl((x, -s / 2, z), s * 0.085, s * 0.02, 'Plastic', dots, rot=(90, 0, 0), seg=14)
    for x, y in five: m.cyl((x, y, s / 2), s * 0.085, s * 0.02, 'Plastic', dots, seg=14)
    for y, z in five[1:3]: m.cyl((-s / 2, y, z), s * 0.085, s * 0.02, 'Plastic', dots, rot=(0, 90, 0), seg=14); m.cyl((s / 2, y, z), s * 0.085, s * 0.02, 'Plastic', dots, rot=(0, 90, 0), seg=14)
    m.place = keep


def ornaments():
    """What stands on it that the lobby's editor can move, see movable() in room.py: (name, what it's called, model, where on it, how large)."""
    on, top = LEVELS[3] + 0.012, LEVELS[-1] + 0.036
    return [('ToyRobot', 'Toy robot', stored('ToyRobot'), move(-0.45, 0.0, on) @ turn(z=-10), 0.80), ('BookRow', 'Books', stored('Books'), move(0.34, 0.0, on) @ turn(z=6), 0.95),
            ('LittlePlant', 'Little plant', plant(), move(0.93, 0.0, top), 0.42), ('Teddy', 'Teddy bear', stored('Teddy'), move(-0.88, 0.0, top) @ turn(z=-20), 0.52)]


def GameShelf():
    """From wall to wall, its back at +y. The third board is left free for the games you can take: see DenGames.cs."""
    m = Model('Shelf'); m.part = 'Near'; r = random.Random(11); W, D, H = RIGHT - LEFT - 0.05, DEPTH, LEVELS[-1] + 0.012; wood, dark = '#9a6a3c', '#2c5a53'
    for x in (-1, 1): m.box((x * (W / 2 - 0.013), 0, H / 2), (0.026, D, H), 'Wood', wood, bevel=0.003, seg=1)
    m.box((0, D / 2 - 0.004, H / 2), (W - 0.03, 0.008, H - 0.02), 'Paint', dark)
    for z in LEVELS: m.box((0, 0, z), (W - 0.052, D - 0.006, 0.024), 'Wood', wood, bevel=0.003, seg=1)
    m.box((0, -D / 2 + 0.03, 0.03), (W - 0.05, 0.02, 0.06), 'Wood', shade(wood, 0.7)); m.box((0, 0, H + 0.012), (W + 0.02, D + 0.03, 0.024), 'Wood', wood, bevel=0.005)
    for x in (-0.375, 0.375):
        for lo, hi in zip(LEVELS[:2], LEVELS[1:3]): m.box((x, 0.004, (lo + hi) / 2), (0.022, D - 0.012, hi - lo - 0.024), 'Wood', wood, smooth=1)
    on = [z + 0.012 for z in LEVELS]; F = -D / 2
    tones = ['#b8352c', '#24508a', '#e0a93a', '#2f6b4f', '#5a3f7a', '#e07a3a', '#2a8f96', '#d9d0b8', '#c24a72', '#2b2b33']
    def row(z, x, x1, high, depth=0.2):
        k = r.randrange(10)
        while True:
            w, h = r.uniform(0.034, 0.066), r.uniform(high - 0.06, high)
            if x + w > x1: return
            upright(m, x, F + 0.014 + depth / 2 + r.uniform(0, 0.012), z, w, depth, h, tones[k % 10], CREAM if tones[k % 10] != '#d9d0b8' else '#b8352c'); x += w + 0.001; k += 1
    def pile(x, z, what, w=0.36, d=0.225):
        for words, col, ink, h in what: flat(m, (x + r.uniform(-0.010, 0.010), 0.002, z), w * r.uniform(0.95, 1.0), d, h, col, words, ink, r.uniform(-2.5, 2.5)); z += h
        return z
    # The bottom two: what's been here for ever.
    pile(-0.75, on[0], (('PUZZLE 1000', '#24508a', CREAM, 0.066), ('PIRATES!', '#b8352c', '#f6d99a', 0.060), ('LUCKY SEVEN', '#2f6b4f', '#f6d99a', 0.052), ('MAZE', '#e0a93a', '#2b2b33', 0.056), ('DOMINO', '#2b2b33', CREAM, 0.038)), 0.56)
    row(on[0], -0.35, 0.30, 0.33)
    b = (0.74, 0.0, on[0]); m.lathe([(0.0, 0.004), (0.150, 0.004), (0.176, 0.150), (0.182, 0.152), (0.182, 0.164), (0.168, 0.162), (0.142, 0.016), (0.0, 0.016)], 'Cloth', '#c39a5c', c=b, seg=28, size=0.70, wave=lambda a, t: 1 + 0.012 * math.cos(a * 28)); 
    for k in range(9): a = k * 2.4; q = 0.030 + 0.007 * k; m.ball((b[0] + math.cos(a) * q, math.sin(a) * q, on[0] + 0.105 + 0.003 * (9 - k)), 0.029, 'Rubber', tones[(k * 3 + 1) % 9], seg=14)
    for x, h in ((0.50, 0.30), (0.93, 0.26)): flat(m, (x + 0.02, 0.03, on[0]), 0.16, 0.15, h * 0.5, tones[5 if h == 0.30 else 6], None, CREAM); flat(m, (x + 0.02, 0.03, on[0] + h * 0.5), 0.145, 0.14, h * 0.32, tones[4 if h == 0.30 else 1], None, CREAM)
    row(on[1], -1.08, -0.42, 0.30)
    z = pile(-0.13, on[1], (('RIDDLES', '#5a3f7a', CREAM, 0.056), ('TOWERS', '#2a8f96', CREAM, 0.056), ('BINGO', '#e07a3a', '#2b2b33', 0.050)), 0.40)
    die(m, (-0.17, -0.02, z + 0.034), 0.066, '#d5302a', '#f6f0e0', (0, 0, 24)); die(m, (-0.075, -0.045, z + 0.028), 0.055, '#f2ecdc', '#1c1a22', (0, 0, -14))
    # An hourglass, and a knight that has lost its board.
    g = (0.22, -0.02, on[1])
    for q in (0.0, 0.178): m.cyl((g[0], g[1], g[2] + q + 0.007), 0.050, 0.014, 'Wood', WALNUT, seg=24, bevel=0.003)
    m.lathe([(0.034, 0.014), (0.037, 0.040), (0.030, 0.070), (0.007, 0.096), (0.030, 0.122), (0.037, 0.152), (0.034, 0.178)], 'Gloss', '#bcd8d4', c=g, seg=24, caps=False); m.lathe([(0.0, 0.0145), (0.0345, 0.0145), (0.0375, 0.034), (0.012, 0.056), (0, 0.060)], 'Cloth', '#e8b04a', c=g, seg=24, size=1.02)
    for k in range(3): a = 2.1 * k + 0.5; m.cyl((g[0] + math.cos(a) * 0.043, g[1] + math.sin(a) * 0.043, g[2] + 0.096), 0.0042, 0.166, 'Wood', WALNUT, seg=8)
    pile(0.74, on[1], (('DRAGONS', '#2f6b4f', '#f6d99a', 0.062), ('SPACE RACE', '#24508a', '#f2ecdc', 0.058), ('WORDS', '#d9d0b8', '#b8352c', 0.050), ('GO!', '#2b2b33', '#f2ecdc', 0.044)), 0.58)
    # A place mat for each of the four, so that you see which one is gone.
    for k in range(4): m.box(((k - 1.5) * BOX_STEP, -0.03, on[2] + 0.001), (0.41, 0.20, 0.003), 'Cloth', '#b8432f' if k % 2 else '#d9a441', bevel=0.001, seg=1)
    # The top ones: small things.
    row(on[3], -1.08, -0.60, 0.25, 0.17)
    z = pile(-0.08, on[3], (('MARBLES', '#c24a72', CREAM, 0.050), ('TIC TAC TOE', '#2a8f96', CREAM, 0.044)), 0.38); m.ball((-0.03, -0.02, z + 0.045), 0.045, 'Gloss', '#2b2b33', seg=20); m.cyl((-0.03, -0.0625, z + 0.050), 0.018, 0.006, 'Paint', '#f2ecdc', rot=(80, 0, 0), seg=18); m.text('8', (-0.03, -0.0663, z + 0.0505), 0.027, 'Paint', INK, deep=0.0006, rot=(80, 0, 0))
    row(on[3], 0.58, 1.09, 0.27, 0.17)
    top = H + 0.024
    pile(-0.30, top, (('CASTLES', '#b8352c', '#f6d99a', 0.060), ('SAFARI', '#e0a93a', '#2b2b33', 0.052)), 0.46)
    die(m, (0.34, 0.0, top + 0.055), 0.11, '#f2ecdc', '#c92a24', (0, 0, 20)); die(m, (0.50, -0.02, top + 0.045), 0.09, '#2a4f9e', '#f2ecdc', (0, 0, -25))
    # Always on, along the edge.
    pts, bulbs = fairies(); m.tube(pts, 0.0024, 'Plastic', '#24482e', seg=5)
    for p, tone in bulbs: m.cyl(p + Vector((0, 0, -0.010)), 0.005, 0.014, 'Plastic', '#24482e', seg=8); m.lathe([(0, -0.030), (0.006, -0.023), (0.008, -0.010), (0.0046, 0)], 'Glow', tone, c=p + Vector((0, 0, -0.015)), seg=10, alpha=0.0)
    return m


def fairies():
    """A short string of lights along the shelf's top edge, in the shelf's own space: its wire, and [(where a bulb hangs from it, colour)]."""
    tones = ['#ff4a3a', '#ffc23a', '#46d66a', '#4a9aff', '#ff6ad0']; x0, n = -1.08, 6; step = -2 * x0 / n; y, z = -DEPTH / 2 - 0.022, LEVELS[-1] + 0.030; pts = []
    for i in range(n):
        for s in range(8): t = s / 8; pts.append(Vector((x0 + (i + t) * step, y, z - 0.052 * 4 * t * (1 - t))))
    pts.append(Vector((-x0, y, z))); return pts, [(p, tones[(i + 2) % 5]) for i, p in enumerate(pts[2::4])]


def lights():
    """For light.py: [(set, kind, where, power, size, colour)]."""
    frame = standing(*PLAN['things']['GameShelf'][:2], 0, PLAN['things']['GameShelf'][2])
    return [('nook', 'POINT', spot(BULB[0], BULB[2], BULB[1]), 22, 0.045, (1.0, 0.66, 0.36))], [(frame @ (p + Vector((0, -0.03, -0.034))), tone) for p, tone in fairies()[1]]
