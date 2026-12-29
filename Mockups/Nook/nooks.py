"""Three bigger game nooks next to the one there is, made with the room's own tools (Art/Den). Nothing in there is changed: this only puts other numbers and walls into it for as long as it runs.

    python3 nooks.py now|room|booth|club [wall inside plan ...] [samples] [--small]
"""
import math, os, random, sys
HERE = os.path.dirname(os.path.abspath(__file__)); os.environ.setdefault('DEN_WORK', os.path.join(HERE, 'work')); sys.path.insert(0, os.path.join(HERE, '..', '..', 'Art', 'Den'))
from base import *

# left, right, how deep, how high, the opening's height, the table's middle, how much further back the bathroom is, how high its floor is
SIZE = {'now': (-0.5, 1.84, 1.65, 2.2, 2.06, (0.67, -3.10), 0.0, 0.0), 'room': (-0.5, 4.05, 2.60, 2.5, 2.14, (0.70, -3.72), 1.00, 0.0), 'booth': (-0.5, 2.90, 3.00, 2.44, 2.14, (1.20, -3.85), 1.40, 0.0), 'club': (-0.5, 4.05, 2.20, 2.56, 2.40, (1.25, -3.50), 0.60, 0.14)}
WHICH = next(a for a in sys.argv[1:] if a in SIZE); L, R, BACK, HIGH, TOP, (TX, TZ), AWAY, UP = SIZE[WHICH]; END = -DEEP - BACK; MID = (L + R) / 2; SHELF = {'club': 0.72}.get(WHICH, MID)
if WHICH != 'now':
    T = PLAN['things']; PLAN['nook'] = [L, R, BACK, HIGH]; T['GameTable'] = [TX, TZ, 0]; T['StoolRed'] = [TX - 0.5, TZ, 90]; T['StoolYellow'] = [TX + 0.5, TZ, 270]; T['GameShelf'] = [SHELF, END + 0.13, 0]; PLAN['boxes'][2] = END + 0.16
import four, games, hall, look, lounge, nook, room
from lounge import puff
TONES = ['#b8352c', '#24508a', '#e0a93a', '#2f6b4f', '#5a3f7a', '#e07a3a', '#2a8f96', '#d9d0b8', '#c24a72', '#2b2b33']
WOOD, DARK, FRAME, TEAL = '#9a6a3c', '#2c5a53', nook.FRAME, nook.TEAL


# ---------------------------------------------------------------- pieces

def Pendant(m, x, z, y=1.76, col='#d8543c'):
    keep = nook.BULB, nook.HIGH; nook.BULB, nook.HIGH = (x, y, z), HIGH; k = Model('Lamp'); k.part = m.part; nook.Lamp(k); nook.BULB, nook.HIGH = keep
    for (part, mat), b in k.bins.items():
        if mat == 'Shade': b['c'] = [(*rgb(col), c[3]) for c in b['c']]
    m.merge(k, Matrix.Identity(4))


def Cabinet(w, tall, seed, levels, deep=0.26, wood=WOOD, dark=DARK, doors=False):
    """More of the shelf that the games stand on. Its back is at +y. doors: the bottom of it is a cupboard."""
    m = Model('Cabinet'); m.part = 'Near'; r = random.Random(seed); F = -deep / 2
    for x in (-1, 1): m.box((x * (w / 2 - 0.013), 0, tall / 2), (0.026, deep, tall), 'Wood', wood, bevel=0.003, seg=1)
    m.box((0, deep / 2 - 0.004, tall / 2), (w - 0.03, 0.008, tall - 0.02), 'Paint', dark); m.box((0, 0, tall + 0.012), (w + 0.01, deep + 0.03, 0.024), 'Wood', wood, bevel=0.005); m.box((0, F + 0.03, 0.03), (w - 0.05, 0.02, 0.06), 'Wood', shade(wood, 0.7))
    for z in levels: m.box((0, 0, z), (w - 0.052, deep - 0.006, 0.024), 'Wood', wood, bevel=0.003, seg=1)
    names = [('KNIGHTS', 0), ('JUNGLE', 3), ('ROBOTS', 1), ('HAUNTED', 4), ('TREASURE', 5), ('RALLY', 0), ('QUIZ', 6), ('BAKERY', 8), ('OCEAN', 1), ('MOON BASE', 9), ('GOLD RUSH', 2), ('CIRCUS', 5)]; r.shuffle(names)
    for n, (z, over) in enumerate(zip(levels, levels[1:] + [tall])):
        z += 0.012; room_ = over - z - 0.03; x, end = -w / 2 + 0.04, w / 2 - 0.04
        if doors and n == 0:
            for s in (-1, 1):
                c = (s * w / 4, F - 0.006, z + room_ / 2 + 0.01); m.box(c, (w / 2 - 0.022, 0.020, room_ + 0.03), 'Wood', shade(wood, 1.06), bevel=0.004); m.box((c[0], F - 0.018, c[2]), (w / 2 - 0.13, 0.010, room_ - 0.08), 'Wood', shade(wood, 0.92), bevel=0.004); m.ball((s * 0.035, F - 0.034, c[2] + 0.04), 0.013, 'Steel', BRASS, seg=12)
            continue
        side = (n + seed) % 2; pile = min(0.44, (end - x) * 0.55)
        if end - x > 0.55:
            c = end - pile / 2 if side else x + pile / 2; q = z
            while q + 0.07 < z + room_ - 0.02 and names and q - z < 0.24: word, k = names.pop(); h = r.uniform(0.045, 0.065); nook.flat(m, (c, 0.004, q), pile * r.uniform(0.86, 0.98), 0.21, h, TONES[k], word, CREAM if TONES[k] not in ('#e0a93a', '#d9d0b8') else '#2b2b33', r.uniform(-2, 2)); q += h
            if side: end -= pile + 0.03
            else: x += pile + 0.03
        k = r.randrange(10)
        while True:
            q, h = r.uniform(0.034, 0.066), r.uniform(0.78, 1.0) * min(room_ - 0.03, 0.31)
            if x + q > end: break
            nook.upright(m, x, F + 0.12, z, q, 0.2, h, TONES[k % 10], CREAM if TONES[k % 10] != '#d9d0b8' else '#b8352c'); x += q + 0.001; k += 1
    return m


def Dartboard():
    m = Model('Darts'); m.part = 'Near'; face = turn(x=90)
    m.box((0, -0.012, 0), (0.74, 0.024, 0.74), 'Panel', '#4e2f1d', bevel=0.008)
    m.cyl((0, -0.036, 0), 0.232, 0.030, 'Cloth', '#17171a', rot=(90, 0, 0), seg=48)
    def ring(a, b, two, y):
        for k in range(20):
            t0, t1 = math.radians(18 * k + 9), math.radians(18 * k + 27); q = [(b * math.sin(t0 + (t1 - t0) * i / 3), b * math.cos(t0 + (t1 - t0) * i / 3)) for i in range(4)] + [(a * math.sin(t1 - (t1 - t0) * i / 3), a * math.cos(t1 - (t1 - t0) * i / 3)) for i in range(4)]
            m.slab(q[::-1], 0.0015, 'Cloth', two[k % 2], m=move(0, y, 0) @ face, smooth=0)
    ring(0.016, 0.170, ('#e8dfc8', '#1b1b1e'), -0.0515); ring(0.100, 0.110, ('#c0392f', '#2f6b4f'), -0.0528); ring(0.160, 0.170, ('#c0392f', '#2f6b4f'), -0.0528)
    m.cyl((0, -0.053, 0), 0.016, 0.004, 'Cloth', '#2f6b4f', rot=(90, 0, 0), seg=20); m.cyl((0, -0.055, 0), 0.007, 0.004, 'Cloth', '#c0392f', rot=(90, 0, 0), seg=14)
    for k, n in enumerate((20, 1, 18, 4, 13, 6, 10, 15, 2, 17, 3, 19, 7, 16, 8, 11, 14, 9, 12, 5)): a = math.radians(18 * k); m.text(str(n), (0.200 * math.sin(a), -0.0515, 0.200 * math.cos(a) - 0.012), 0.032, 'Paint', '#f2eee4', 0.0008)
    for x, z, c in ((0.03, 0.05, '#c0392f'), (-0.05, -0.02, '#f0b429'), (0.02, 0.128, '#c0392f')): m.cyl((x, -0.095, z), 0.0035, 0.085, 'Steel', BRASS, rot=(94, 0, 0), seg=8); [m.box((x, -0.150, z - 0.004), (0.034, 0.03, 0.001), 'Paint', c, rot=(0, a, 0)) for a in (0, 90)]
    return m


def Bench(w, col, deep=0.50, high=0.84, back=True):
    """Padded, on a wooden box. It faces -y."""
    m = Model('Bench'); m.part = 'Nook'; n = max(1, round(w / 0.62)); q = w / n
    m.box((0, 0, 0.17), (w, deep, 0.34), 'Panel', '#7c4f2e', bevel=0.006); m.box((0, 0.01, 0.02), (w + 0.01, deep + 0.01, 0.04), 'Panel', '#4e2f1d')
    if back: m.box((0, deep / 2 - 0.02, high / 2), (w, 0.04, high), 'Panel', '#7c4f2e', bevel=0.006); m.box((0, deep / 2 - 0.03, high + 0.012), (w + 0.04, 0.085, 0.035), 'Panel', '#6b4326', bevel=0.010)
    for i in range(n):
        x = (i - (n - 1) / 2) * q; puff(m, (x, -0.02, 0.39), (q - 0.008, deep - 0.03, 0.11), 'Cloth', col, 0.04, (0, 0.006, 0.014))
        if back: puff(m, (x, deep / 2 - 0.075, 0.62), (q - 0.012, 0.085, 0.36), 'Cloth', shade(col, 1.06), 0.04, (0, 0.022, 0))
    return m


def Round(m, x, z, r=0.72, y=0.0, tones=('#d9a441', '#e8dfc8', '#b8432f', '#e8dfc8', '#274b47')):
    for k, (a, b) in enumerate(zip((0, 0.28, 0.47, 0.70, 0.86), (0.28, 0.47, 0.70, 0.86, 1.0))): m.lathe(([(b * r + 0.004, 0), (b * r + 0.004, 0.005)] if b == 1 else []) + [(b * r, 0.0105), (a * r, 0.0105)], 'Cloth', tones[k], c=spot(x, z, y), seg=64, caps=False)


def covers(m, x, zs, y=1.52, w=0.36, h=0.48, first=0):
    """Framed, on one of its side walls."""
    s = 1 if x < MID else -1
    for i, z in enumerate(zs):
        keep, m.place = m.place, m.place @ Matrix.Translation(spot(x + s * 0.012, z, y)) @ turn(z=-90 * s); m.box((0, 0, 0), (w + 0.07, 0.024, h + 0.07), 'Panel', ('#3a2417', '#7a4a28', '#26262a')[i % 3], bevel=0.006); m.box((0, -0.010, 0), (w + 0.02, 0.008, h + 0.02), 'Paint', '#f2ecdc', bevel=0.002)
        picture(m, 'Mag%d' % ((i + first) % 4), (0, -0.0155, 0), w - 0.02, h - 0.02); m.place = keep


def Sign(m, x, y, z=-DEEP + 0.022, k=1.0):
    c = spot(x, z, y); m.box(tuple(c), (0.86 * k, 0.030, 0.165 * k), 'Panel', '#8f5f38', bevel=0.010); m.box(tuple(c + Vector((0, -0.0155, 0))), (0.82 * k, 0.004, 0.128 * k), 'Paint', '#274b47', bevel=0.002, seg=1); m.text('GAME NOOK', tuple(c + Vector((0.004, -0.0185, -0.003 * k))), 0.096 * k, 'Paint', '#f6d99a', deep=0.0025, fine=4)
    for s in (-1, 1): m.cyl(tuple(c + Vector((s * 0.385 * k, -0.019, 0))), 0.012 * k, 0.005, 'Steel', BRASS, rot=(90, 0, 0), seg=16)


def shell(m, wall, block, col, ceiling='#e6dfce', back=None, floor=True):
    """Side walls with planks as in the room, the back wall, ceiling and carpet."""
    paper = dict(paper=('Plaster', col), tall=HIGH)
    wall(m, move(-L, DEEP, 0) @ turn(z=-90) @ move(-BACK, 0, 0), BACK - 0.02, [], **paper); wall(m, move(-R, DEEP, 0) @ turn(z=90) @ move(0.02, 0, 0), BACK - 0.02, [], **paper)
    if back is None: wall(m, move(-R, -END, 0), R - L, [], **paper)
    m.quad([spot(L, -DEEP, HIGH), spot(L, END, HIGH), spot(R, END, HIGH), spot(R, -DEEP, HIGH)][::-1], 'Plaster', ceiling)
    if floor: m.part = 'Nook'; m.quad([spot(L, -DEEP, 0), spot(L, END, 0), spot(R, END, 0), spot(R, -DEEP, 0)], 'Carpet', NEUTRAL, cuts=2); m.part = 'Near'


def frame(m, block, r, col):
    """White wood round the opening, its upper corners rounded off by r."""
    for x in (L - 0.042, R + 0.042): block(m, x - 0.048, x + 0.048, 0, TOP + 0.09, -DEEP - 0.045, -DEEP + 0.036, 'Paint', FRAME, bevel=0.008)
    block(m, L - 0.1, R + 0.1, TOP, TOP + 0.1, -DEEP - 0.03, -DEEP + 0.040, 'Paint', FRAME, bevel=0.008); block(m, L, R, TOP + 0.05, HIGH, -DEEP - 0.03, -DEEP - 0.012, 'Plaster', col)
    for x, s in ((L, 1), (R, -1)):
        q = [(0, 0)] + [(r - r * math.sin(a), -r + r * math.cos(a)) for a in (math.radians(90 * k / 12) for k in range(13))][::-1]; q = [(-s * u, v) for u, v in q]
        if sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(q, q[1:] + q[:1])) < 0: q = q[::-1]
        m.slab(q, 0.045, 'Paint', FRAME, m=move(-x, DEEP + 0.022, TOP) @ turn(x=90), bevel=0.004)


# ---------------------------------------------------------------- the three

BULBS = [(TX, TZ)]
def lights():
    warm = (1.0, 0.66, 0.36); sets, fairy = OLD_LIGHTS()
    out = [('lamps', 'POINT', spot(x, z, 1.74 + UP), 26, 0.045, warm) for x, z in BULBS]
    if WHICH == 'club': out += [('lamps', 'AREA', spot(3.05, END + 0.35, 2.05), 5, 0.6, (1.0, 0.45, 0.35))]
    out += [('lamps', 'AREA', spot(MID, TZ, HIGH - 0.05), {'room': 14, 'booth': 24, 'club': 12}[WHICH], 1.8, (1.0, 0.76, 0.50))]
    return out, fairy


def GameRoom(m, wall, block):
    """One wide opening on a room of its own: two tables, and shelves from wall to wall."""
    m.part = 'Near'; shell(m, wall, block, TEAL); frame(m, block, 0.34, TEAL); Sign(m, MID, 2.40, k=1.05)
    for x in (L + 1.13, MID, R - 1.13): block(m, x - 0.05, x + 0.05, HIGH - 0.10, HIGH + 0.01, END, -DEEP - 0.03, 'Panel', '#6b4326', bevel=0.008)
    w = (R - L - 2.33) / 2 - 0.025
    for x, seed in ((L + 0.02 + w / 2, 4), (R - 0.02 - w / 2, 9)): m.merge(Cabinet(w, 1.98, seed, [0.07, 0.62, 0.99, 1.34, 1.68], doors=True), standing(x, END + 0.13))
    covers(m, L, (-2.98, -3.50, -4.02)); m.merge(Dartboard(), Matrix.Translation(spot(R, -3.55, 1.52)) @ turn(z=90))
    m.part = 'Nook'
    for x, tones in ((TX, ('#d9a441', '#e8dfc8', '#b8432f', '#e8dfc8', '#274b47')), (BULBS[1][0], ('#274b47', '#e8dfc8', '#d9a441', '#e8dfc8', '#b8432f'))): Round(m, x, TZ, 0.84, tones=tones)
    m.merge(four.Table(), standing(BULBS[1][0], TZ)); m.merge(four.Stool('#2a8f96'), standing(BULBS[1][0] - 0.5, TZ, 0, 90)); m.merge(four.Stool('#e07a3a'), standing(BULBS[1][0] + 0.5, TZ, 0, 270))
    m.part = 'Near'; Pendant(m, TX, TZ); Pendant(m, BULBS[1][0], TZ, col='#1f7a80'); m.part = 'Body'


def Booth(m, wall, block):
    """Deep, dark green and lined with shelves, with a booth in the middle where the stools were."""
    green, dark = '#35564a', '#7a4a2a'; m.part = 'Near'; shell(m, wall, block, green, ceiling='#8a5a34'); frame(m, block, 0.52, green); Sign(m, MID, 2.40)
    n = 5
    for k in range(1, n): z = -DEEP - BACK * k / n; block(m, L, R, HIGH - 0.09, HIGH + 0.01, z - 0.045, z + 0.045, 'Panel', '#5a371f', bevel=0.006)
    for k in (1, 2, 3): x = L + (R - L) * k / 4; block(m, x - 0.045, x + 0.045, HIGH - 0.085, HIGH + 0.01, END, -DEEP - 0.03, 'Panel', '#5a371f', bevel=0.006)
    # Shelves along both sides, and what's left on both sides of the games.
    w = 1.12
    for i in range(2):
        z = END + 0.33 + w / 2 + i * (w + 0.01)
        for x, a, s in ((L + 0.15, 90, 1), (R - 0.15, 270, 5)): m.merge(Cabinet(w, 1.98, s + i, [0.07, 0.62, 0.99, 1.34, 1.68], wood='#84532d', dark='#263f36', doors=True), standing(x, z, 0, a))
    m.part = 'Nook'; Round(m, TX, TZ, 1.0, tones=('#7a2f2a', '#d9a441', '#7a2f2a', '#e8dfc8', '#24324f'))
    for s in (-1, 1):
        m.merge(Bench(1.16, '#9a3b2e', 0.50, 0.98), standing(TX + s * 0.72, TZ, 0, -90 * s))
    m.part = 'Near'; Pendant(m, TX, TZ, 1.70, '#2f6b4f'); m.part = 'Body'


def Club(m, wall, block):
    """Open up to the ceiling and a step up, with a brick wall, posts and a rail."""
    m.part = 'Near'; shell(m, wall, block, '#8d9a86', back='brick', floor=False); r = random.Random(8); bh, bw, g = 0.075, 0.225, 0.010
    m.quad([spot(R, END - 0.0, 0), spot(L, END, 0), spot(L, END, HIGH), spot(R, END, HIGH)], 'Stone', '#93877a')
    z, row = UP, 0
    while z < HIGH - 0.02:
        x = L - (bw / 2 if row % 2 else 0)
        while x < R - 0.02:
            a, b = max(x, L), min(x + bw - g, R)
            if b - a > 0.03: block(m, a, b, z, min(z + bh - g, HIGH), END - 0.01, END + 0.012 + r.uniform(0, 0.005), 'Stone', shade(r.choice(['#a8482f', '#9a3f2a', '#b4553a', '#8a3a28', '#a34a34']), r.uniform(0.88, 1.08)))
            x += bw
        z += bh; row += 1
    # Beams and posts instead of a frame.
    dark = '#5a371f'
    block(m, L - 0.09, R + 0.09, TOP, TOP + 0.17, -DEEP - 0.09, -DEEP + 0.05, 'Panel', dark, bevel=0.010)
    for x in (L - 0.03, 2.00, R + 0.03): block(m, x - 0.065, x + 0.065, 0, TOP, -DEEP - 0.09, -DEEP + 0.05, 'Panel', dark, bevel=0.010)
    for x in (L + 1.25, 2.00, 3.05): block(m, x - 0.05, x + 0.05, HIGH - 0.13, HIGH + 0.01, END, -DEEP - 0.05, 'Panel', dark, bevel=0.008)
    for x, s in ((L + 0.035, 1), (1.935, -1), (2.065, 1), (R - 0.035, -1)): m.tube([spot(x, -DEEP - 0.02, TOP - 0.34), spot(x + s * 0.32, -DEEP - 0.02, TOP - 0.01)], 0.035, 'Panel', dark, seg=4)
    # The rail, right of the way in.
    for y in (0.30, 0.94): block(m, 2.06, R, UP + y - 0.025, UP + y + 0.025, -DEEP - 0.05, -DEEP + 0.01, 'Panel', '#7c4f2e', bevel=0.008)
    for k in range(13): x = 2.06 + (R - 2.06) * (k + 0.5) / 13; m.cyl(tuple(spot(x, -DEEP - 0.02, UP + 0.62)), 0.014, 0.62, 'Panel', '#8f5f38', seg=10)
    # What it's called, in light.
    c = spot(3.22, END + 0.035, 2.08); m.box(tuple(c + Vector((0, 0.008, 0))), (1.24, 0.020, 0.32), 'Paint', '#17181b', bevel=0.01); m.text('GAME', tuple(c + Vector((-0.295, -0.012, 0))), 0.18, 'Glow', '#ff5a4a', deep=0.006, fine=4, alpha=0.0); m.text('NOOK', tuple(c + Vector((0.295, -0.012, 0))), 0.18, 'Glow', '#4ad0ff', deep=0.006, fine=4, alpha=0.0)
    m.merge(Dartboard(), Matrix.Translation(spot(R, -3.35, 1.55 + UP)) @ turn(z=90)); covers(m, L, (-2.95, -3.50), 1.55 + UP)
    # The floor, a step up.
    m.part = 'Nook'; n = 17
    for k in range(n):
        a = END + BACK * k / n; q = r.uniform(0.6, 1.8); cuts = [L] + [x for x in (L + q, L + q + 2.0) if x < R - 0.2] + [R]
        for x0, x1 in zip(cuts, cuts[1:]): block(m, x0 + 0.001, x1 - 0.001, 0.0, UP, a + 0.001, a + BACK / n - 0.001, 'Panel', shade('#9a6a3c', r.uniform(0.86, 1.10)), bevel=0.002, seg=1)
    block(m, L, 1.94, UP - 0.03, UP + 0.004, -DEEP - 0.02, -DEEP + 0.06, 'Panel', dark, bevel=0.010)
    Round(m, TX, TZ, 0.80, UP); m.merge(Bench(1.95, '#24508a', 0.46, 0.84), standing(3.04, END + 0.26, UP, 0))
    for x, c, a in ((2.35, '#e0a93a', 8), (3.72, '#b8432f', -10)): puff(m, tuple(spot(x, END + 0.33, UP + 0.62)), (0.36, 0.11, 0.34), 'Cloth', c, 0.05, (0, 0.03, 0), (-16, a, a * 0.8))
    m.part = 'Near'; Pendant(m, TX, TZ, 1.76 + UP, '#e0a93a'); m.part = 'Body'


def lifted(make, by):
    def f(*a): m = make(*a); out = Model(m.name); out.merge(m, move(0, 0, by)); return out
    return f


if WHICH != 'now':
    OLD_LIGHTS = nook.lights; nook.lights = lights; nook.BULB = (TX, 1.76 + UP, TZ); nook.TOP, nook.HIGH = TOP, HIGH; nook.Walls = {'room': GameRoom, 'booth': Booth, 'club': Club}[WHICH]
    if WHICH == 'room': BULBS.append((R - (TX - L), TZ))
    shelf, width = nook.GameShelf, (nook.LEFT, nook.RIGHT)
    def GameShelf():  # as wide as it has always been
        nook.LEFT, nook.RIGHT = -1.17, 1.17
        try: m = shelf()
        finally: nook.LEFT, nook.RIGHT = width
        out = Model('Shelf'); out.merge(m, move(0, 0, UP)); return out
    nook.GameShelf = GameShelf
    if UP:
        four.Table, four.Stool = lifted(four.Table, UP), lifted(four.Stool, UP); PLAN['boxes'][1] += UP; own = nook.ornaments
        nook.ornaments = lambda: [(n, label, model, move(0, 0, UP) @ place, k) for n, label, model, place, k in own()]
    if WHICH == 'booth':  # benches, not stools
        stool = four.Stool
        def none(col): m = Model('None'); return m
        four.Stool = none
    # The hallway is longer, and the bathroom goes with its end.
    end, gaps, globe = hall.END, (hall.GAP0, hall.GAP1), hall.GLOBE
    def Rooms(m, wall, block):
        hall.END, hall.GAP0, hall.GAP1, hall.GLOBE = end - AWAY, gaps[0] - AWAY, gaps[1] - AWAY, globe; hall.Hallway(m, wall, block); hall.Bedroom(m, block)
        hall.END, hall.GAP0, hall.GAP1 = end, *gaps; b = Model('Bath'); hall.Bathroom(b, block); m.merge(b, move(0, AWAY, 0)); hall.GLOBE = (globe[0], globe[1], globe[2] - AWAY)
    hall.Rooms = Rooms

VIEWS = {'wall': ((1.15, 1.95, 2.25), (1.05, 1.02, -2.6), 60), 'inside': {'now': ((0.67, 1.62, -1.05), (0.67, 0.86, -3.4), 62), 'room': ((MID, 1.72, -1.35), (MID, 0.80, -4.2), 66), 'booth': ((MID, 1.70, -1.55), (MID, 0.86, -4.2), 66), 'club': ((0.75, 1.80, -1.05), (1.75, 0.92, -3.9), 68)}[WHICH]}


def plan(made, size):
    """From above, without what's over your head."""
    for o in made:
        if o.type != 'MESH': continue
        bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=o.matrix_world.inverted() @ Vector((0, 0, 1.70)), plane_no=(0, 0, 1), clear_outer=True); bm.to_mesh(o.data); bm.free()
    l = bpy.data.lights.new('L', 'AREA'); l.energy, l.size, l.color = 900, 8.0, (1.0, 0.94, 0.86); o = bpy.data.objects.new('L', l); o.location = spot(0, -2.6, 7); bpy.context.scene.collection.objects.link(o)
    c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); bpy.context.scene.collection.objects.link(c); c.location = spot(-0.35, -2.75, 9); c.rotation_euler = (0, 0, math.pi); c.data.type = 'ORTHO'; c.data.sensor_fit = 'VERTICAL'; c.data.ortho_scale = 10.9; return c


if __name__ == '__main__':
    a = [x for x in sys.argv[1:] if x[0] != '-' and x != WHICH]; size = (640, 360) if '--small' in sys.argv else (1280, 720); samples = int(a.pop()) if a and a[-1].isdigit() else 32
    made = look.scene(True); look.light()
    for v in sorted(a or ['wall', 'inside', 'plan'], key=lambda v: v == 'plan'):
        wh = (size[1], size[1]) if v == 'plan' else size; kit.render(os.path.join(WORK, f'{WHICH}-{v}.png'), plan(made, wh) if v == 'plan' else look.camera(*VIEWS[v], wh), wh, samples, (0.012, 0.013, 0.02), exposure=0.25 if v == 'plan' else 1.2)
