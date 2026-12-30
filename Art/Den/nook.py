"""The nook behind the near wall, a clubhouse: a step up, a table for two, a bench to watch from, a shelf full of games, and a lamp. The games you can really play are in games.py, and it's the game that puts them on the shelf.

All of it but its floor and what stands on it is only shown with that wall, once you look that way: see DenRoom.cs.
"""
import random
from base import *
from lounge import puff
from stored import plant, stored

LEFT, RIGHT, BACK, HIGH, TOP, UP, WAY = PLAN['nook']  # Floor.cs: from where to where, how far it goes back, how high it is, also under the beam over the way in, how high its floor is, and where the rail begins
TX, TZ, _ = PLAN['things']['GameTable']
BULB = (TX, 1.76 + UP, TZ)
SWITCH = PLAN['switches']['Nook']  # Floor.Switches: x, z and how high
SAGE = '#8d9a86'
NEON = 3.22, 2.08  # the sign's middle, along the back wall and up
SIGN = ('GAME', 0.295, 3.0, '#ff5a4a', (1.0, 0.32, 0.26)), ('NOOK', -0.295, 2.0, '#4ad0ff', (0.30, 0.75, 1.0))  # what it says, where from there, and what light that gives
BOX_STEP, BOX_Y, BOX_Z = PLAN['boxes']  # Floor.cs: how far apart the games stand on the shelf, how high up on it, and where
LEVELS = [0.07, 0.45, BOX_Y - 0.0145, 1.25, 1.66]  # the shelf's boards
WIDTH, DEPTH = 2.34, 0.26


def Walls(m, wall, block):
    """The clubhouse: open up to a beam and a step up, with a brick wall, posts and a rail. wall, block: room.py's."""
    import hall
    end, dark = -DEEP - BACK, TIMBER; paper = dict(paper=('Plaster', SAGE), tall=HIGH); r = random.Random(8)
    m.part = 'Near'
    wall(m, move(-LEFT, DEEP, 0) @ turn(z=-90) @ move(-BACK, 0, 0), BACK - 0.02, [], **paper); wall(m, move(-RIGHT, DEEP, 0) @ turn(z=90) @ move(0.02, 0, 0), BACK - 0.02, [], **paper)
    m.quad([spot(LEFT, -DEEP, HIGH), spot(LEFT, end, HIGH), spot(RIGHT, end, HIGH), spot(RIGHT, -DEEP, HIGH)][::-1], 'Plaster', '#e6dfce')
    Bricks(m, block, end, r)
    # Beams and posts instead of a frame round the opening, and beams under the ceiling.
    block(m, LEFT - 0.09, RIGHT + 0.09, TOP, TOP + 0.17, -DEEP - 0.09, -DEEP + 0.05, 'Panel', dark, bevel=0.010)
    for x in (LEFT - 0.03, WAY + 0.06, RIGHT + 0.03): block(m, x - 0.065, x + 0.065, 0, TOP, -DEEP - 0.09, -DEEP + 0.05, 'Panel', dark, bevel=0.010)
    for x in (LEFT + 1.25, WAY + 0.06, 3.05): block(m, x - 0.05, x + 0.05, HIGH - 0.13, HIGH + 0.01, end, -DEEP - 0.05, 'Panel', dark, bevel=0.008)
    for x, s in ((LEFT + 0.035, 1), (WAY - 0.005, -1), (WAY + 0.125, 1), (RIGHT - 0.035, -1)): m.tube([spot(x, -DEEP - 0.02, TOP - 0.34), spot(x + s * 0.32, -DEEP - 0.02, TOP - 0.01)], 0.035, 'Panel', dark, seg=4)
    # The rail, right of the way in.
    x0 = WAY + 0.12
    for y in (0.30, 0.94): block(m, x0, RIGHT, UP + y - 0.025, UP + y + 0.025, -DEEP - 0.05, -DEEP + 0.01, 'Panel', '#7c4f2e', bevel=0.008)
    for k in range(13): m.cyl(tuple(spot(x0 + (RIGHT - x0) * (k + 0.5) / 13, -DEEP - 0.02, UP + 0.62)), 0.014, 0.62, 'Panel', '#8f5f38', seg=10)
    # What it's called, in light: see neon().
    c = spot(NEON[0], end + 0.035, NEON[1]); m.box(tuple(c + Vector((0, 0.008, 0))), (1.24, 0.020, 0.32), 'Paint', '#17181b', bevel=0.01)
    for word, x, _, tone, _ in SIGN: m.text(word, tuple(c + Vector((-x, -0.012, 0))), 0.18, 'Glow', tone, deep=0.006, fine=4, alpha=0.0)
    m.merge(Dartboard(), Matrix.Translation(spot(RIGHT, -3.35, 1.55 + UP)) @ turn(z=90)); covers(m, LEFT, (-2.95, -3.50), 1.55 + UP)
    Lamp(m)
    hall.plate(m, hall.looks_right(LEFT, end, -DEEP)[0], SWITCH[1] - end, SWITCH[2], 'switch')
    # Its floor.
    m.part = 'Nook'; n = 17
    for k in range(n):
        a = end + BACK * k / n; q = r.uniform(0.6, 1.8); cuts = [LEFT] + [x for x in (LEFT + q, LEFT + q + 2.0) if x < RIGHT - 0.2] + [RIGHT]
        for a0, a1 in zip(cuts, cuts[1:]): block(m, a0 + 0.001, a1 - 0.001, 0.0, UP, a + 0.001, a + BACK / n - 0.001, 'Panel', shade('#9a6a3c', r.uniform(0.86, 1.10)), bevel=0.002, seg=1)
    block(m, LEFT, WAY, UP - 0.03, UP + 0.004, -DEEP - 0.02, -DEEP + 0.06, 'Panel', dark, bevel=0.010)
    p, big = spot(TX, TZ, UP), 0.80  # Tumble.cs knows how large the rug is, and how thick
    for a, b, col in ((0, 0.28, '#d9a441'), (0.28, 0.47, '#e8dfc8'), (0.47, 0.70, '#b8432f'), (0.70, 0.86, '#e8dfc8'), (0.86, 1.0, '#274b47')):
        m.lathe(([(b * big + 0.004, 0), (b * big + 0.004, 0.005)] if b == 1 else []) + [(b * big, 0.0105), (a * big, 0.0105)], 'Cloth', col, c=p, seg=64, caps=False)
    m.merge(Bench(), standing(*PLAN['things']['Bench'][:2], UP, PLAN['things']['Bench'][2]))
    m.part = 'Body'


def Bricks(m, block, end, r):
    """The back wall. Behind the shelf there are none."""
    high, wide, gap = 0.075, 0.225, 0.010; s, side = PLAN['things']['GameShelf'][0], WIDTH / 2 - 0.04; z, row = UP, 0
    m.quad([spot(RIGHT, end, 0), spot(LEFT, end, 0), spot(LEFT, end, HIGH), spot(RIGHT, end, HIGH)], 'Stone', '#93877a')
    while z < HIGH - 0.02:
        x = LEFT - (wide / 2 if row % 2 else 0)
        while x < RIGHT - 0.02:
            a, b, out, col = max(x, LEFT), min(x + wide - gap, RIGHT), r.uniform(0, 0.005), shade(r.choice(['#a8482f', '#9a3f2a', '#b4553a', '#8a3a28', '#a34a34']), r.uniform(0.88, 1.08))
            if z < UP + LEVELS[-1]:
                if a < s: b = min(b, s - side)
                else: a = max(a, s + side)
            if b - a > 0.03: block(m, a, b, z, min(z + high - gap, HIGH), end - 0.01, end + 0.012 + out, 'Stone', col)
            x += wide
        z += high; row += 1


def neon():
    """What the sign lights up, for light.py: [(where, power, size, colour)]. No switch turns it off."""
    return [(spot(NEON[0] + x, -DEEP - BACK + 0.35, NEON[1] - 0.03), power, 0.45, glow) for _, x, power, _, glow in SIGN]


def Dartboard():
    """Its back is against a wall at y = 0."""
    m = Model('Darts'); m.part = 'Near'; face = turn(x=90)
    m.box((0, -0.012, 0), (0.74, 0.024, 0.74), 'Panel', '#4e2f1d', bevel=0.008); m.cyl((0, -0.036, 0), 0.232, 0.030, 'Cloth', '#17171a', rot=(90, 0, 0), seg=48)
    def ring(a, b, two, y):
        for k in range(20):
            t0, t1 = math.radians(18 * k + 9), math.radians(18 * k + 27); q = [(b * math.sin(t0 + (t1 - t0) * i / 3), b * math.cos(t0 + (t1 - t0) * i / 3)) for i in range(4)] + [(a * math.sin(t1 - (t1 - t0) * i / 3), a * math.cos(t1 - (t1 - t0) * i / 3)) for i in range(4)]
            m.slab(q[::-1], 0.0015, 'Cloth', two[k % 2], m=move(0, y, 0) @ face, smooth=0)
    ring(0.016, 0.170, ('#e8dfc8', '#1b1b1e'), -0.0515); ring(0.100, 0.110, ('#c0392f', '#2f6b4f'), -0.0528); ring(0.160, 0.170, ('#c0392f', '#2f6b4f'), -0.0528)
    m.cyl((0, -0.053, 0), 0.016, 0.004, 'Cloth', '#2f6b4f', rot=(90, 0, 0), seg=20); m.cyl((0, -0.055, 0), 0.007, 0.004, 'Cloth', '#c0392f', rot=(90, 0, 0), seg=14)
    for k, n in enumerate((20, 1, 18, 4, 13, 6, 10, 15, 2, 17, 3, 19, 7, 16, 8, 11, 14, 9, 12, 5)): a = math.radians(18 * k); m.text(str(n), (0.200 * math.sin(a), -0.0515, 0.200 * math.cos(a) - 0.012), 0.032, 'Paint', '#f2eee4', 0.0008)
    for x, z, c in ((0.03, 0.05, '#c0392f'), (-0.05, -0.02, '#f0b429'), (0.02, 0.128, '#c0392f')):
        m.cyl((x, -0.095, z), 0.0035, 0.085, 'Steel', BRASS, rot=(94, 0, 0), seg=8)
        for a in (0, 90): m.box((x, -0.150, z - 0.004), (0.034, 0.03, 0.001), 'Paint', c, rot=(0, a, 0))
    return m


def Bench():
    """Padded, on a wooden box, for three to watch from. It faces -y, and its seat is as high as the couch's: Stance.cs has them sit on it in the same way.
    Its back goes with the wall behind it: from out there, where that's missing, you'd only see the back of it."""
    m = Model('Bench'); m.part = 'Nook'; w, deep, high, n = 1.95, 0.52, 0.95, 3; q = w / n; H = PLAN['couch']
    m.box((0, 0, (H - 0.12) / 2), (w, deep, H - 0.12), 'Panel', '#7c4f2e', bevel=0.006); m.box((0, 0.01, 0.02), (w + 0.01, deep + 0.01, 0.04), 'Panel', '#4e2f1d')
    for i in range(n): puff(m, ((i - 1) * q, -0.02, H - 0.072), (q - 0.008, deep - 0.03, 0.12), 'Cloth', '#24508a', 0.04, (0, 0.006, 0.014))
    m.part = 'Near'; m.box((0, deep / 2 - 0.02, (high + H - 0.12) / 2), (w, 0.04, high - H + 0.12), 'Panel', '#7c4f2e', bevel=0.006); m.box((0, deep / 2 - 0.03, high + 0.012), (w + 0.04, 0.085, 0.035), 'Panel', '#6b4326', bevel=0.010)
    for i, col in enumerate(('#b8432f', '#24508a', '#e0a93a')): puff(m, ((i - 1) * q, deep / 2 - 0.075, 0.76), (q - 0.012, 0.085, 0.33), 'Cloth', col, 0.04, (0, 0.022, 0))
    return m


def covers(m, x, zs, y, w=0.36, h=0.48):
    """Covers worth framing, on one of its side walls."""
    s = 1 if x == LEFT else -1
    for i, z in enumerate(zs):
        keep, m.place = m.place, m.place @ Matrix.Translation(spot(x + s * 0.012, z, y)) @ turn(z=-90 * s); m.box((0, 0, 0), (w + 0.07, 0.024, h + 0.07), 'Panel', ('#3a2417', '#7a4a28', '#26262a')[i % 3], bevel=0.006); m.box((0, -0.010, 0), (w + 0.02, 0.008, h + 0.02), 'Paint', '#f2ecdc', bevel=0.002)
        picture(m, 'Mag%d' % i, (0, -0.0155, 0), w - 0.02, h - 0.02); m.place = keep


def Lamp(m):
    """Low over the table."""
    x, y, z = BULB; c = spot(x, z, 0); m.tube([c + Vector((0, 0, HIGH)), c + Vector((0, 0, y + 0.13))], 0.0045, 'Plastic', INK, seg=8)
    m.lathe([(0.05, 0), (0.05, 0.012), (0.012, 0.022), (0, 0.022)], 'Steel', BRASS, c=c + Vector((0, 0, HIGH - 0.022)), seg=24)
    out = [(0.205, -0.040), (0.190, 0.010), (0.140, 0.068), (0.070, 0.108), (0.034, 0.120)]
    m.lathe(out, 'Shade', '#e0a93a', c=c + Vector((0, 0, y)), seg=40, caps=False); m.lathe([(r - 0.003, h - 0.002) for r, h in out][::-1], 'Paint', '#f6e7c8', c=c + Vector((0, 0, y)), seg=40, caps=False)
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
    """Its back at +y. The third board is left free for the games you can take: see DenGames.cs."""
    m = Model('Shelf'); m.part = 'Near'; r = random.Random(11); W, D, H = WIDTH - 0.05, DEPTH, LEVELS[-1] + 0.012; wood, dark = '#9a6a3c', '#2c5a53'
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
    frame = standing(*PLAN['things']['GameShelf'][:2], UP, PLAN['things']['GameShelf'][2])
    return [('nook', 'POINT', spot(BULB[0], BULB[2], BULB[1] - 0.02), 26, 0.045, (1.0, 0.66, 0.36)), ('nook', 'AREA', spot((LEFT + RIGHT) / 2, TZ, HIGH - 0.05), 12, 1.8, (1.0, 0.76, 0.50))], [(frame @ (p + Vector((0, -0.03, -0.034))), tone) for p, tone in fairies()[1]]
