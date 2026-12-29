"""The four designs. In each of them the two start with houses or walls between them (shots.py checks it).

South and north are the same place turned round, more or less: what one of them has, the other has too."""
from parts import *

MOON = (-.80, .46, -.22)  # off to the side, so that neither of them has it in their eyes


def both(f):
    """f(s) for the south (1) and the north (-1): (x, z) becomes (-x, -z)."""
    for s in (1, -1): f(s)


def box(s, x, z, wide, deep): return (x, z) if s > 0 else (-x - wide, -z - deep)
def turned(s, south, north, west, east): return (south, north, west, east) if s > 0 else (north[::-1], south[::-1], east[::-1], west[::-1])
def porch(s, p): return p if s > 0 else (p[1], p[0], p[3], p[2])


# ---------------------------------------------------------------- 1

def lake():
    """Houses on posts in a lake, with a great gate in the open water between them."""
    p = Place('Lake', (((-24, 1, -19), 0), ((24, 1, 19), 180)), MOON); m = p.m
    D = 1.0  # how high the decks are
    m.face((-62, 0, -62), (62, 0, -62), (62, 0, 62), (-62, 0, 62), 'Water', '#ffffff', (0, 1, 0), cut=999)

    def side(s):
        S = lambda x: s * x
        d = lambda x0, x1, z0, z1, **k: deck(m, min(S(x0), S(x1)), max(S(x0), S(x1)), min(S(z0), S(z1)), max(S(z0), S(z1)), D, down=2, **k)
        far = lambda sides: ''.join({'w': 'e', 'e': 'w', 's': 'n', 'n': 's'}[c] for c in sides) if s < 0 else sides
        # Where one of them starts: a landing behind the boathouse
        d(-26.4, -21.2, -21, -12.6, rail=far('ws'))
        d(-26.4, 22, -12.6, -10.4)
        for x in (-15.5, 1, 16): d(x - 1, x + 1, -14.4, -12.6, step=1.6)
        x, z = box(s, -21, -21, 9, 8)
        p.house('Boats', x, z, 9, 8, *turned(s, 'PPLLPLLPP', 'PPWWPOOPP', 'PPPPPPPP', 'PPLLLPPP'), porch=porch(s, (0, 0, .2, 0)), floor=D + .06, high=3.2, lofty=1, stands=1.0, paint='#a08a6c', mats='x', lit=s < 0, light=.7)
        x, z = box(s, -6, -21, 13, 7); w = turned(s, 'PSSDDSPSSDDSP', 'PSDDSPOOPSDDP', 'PPLLSSP', 'PSSLLPP')
        if s > 0:  # an inn, with a floor on top
            p.house('Inn', x, z, 13, 7, *w, floor=D + .06, high=2.4, roof='Skirt', pitch=.36, stands=1.0, paint=OCHRE, porch=(0, 1.0, 0, 0))
            p.house('InnTop', x + 1, z + 1, 11, 5, 'PSDDSPSDDSP', 'PSDDSLSDDSP', 'PLLLP', 'PLLLP', floor=D + 2.86, high=2.4, roof='Hip', upper=1, stands=None, paint=OCHRE)
        else: p.house('Fish', x, z, 13, 7, *w, floor=D + .06, high=3.4, lofty=1, stands=1.0, paint=WHITE, mats='x', pitch=.62, porch=(1.0, 0, 0, 0))
        x, z = box(s, 12, -20, 8, 6)
        p.house('Home', x, z, 8, 6, *turned(s, 'PLLPPLLP', 'PSDDSSSP', 'PSDDSP', 'PPLLPP'), floor=D + .06, roof='Hip', stands=1.0, paint='#b8956a', lit=s > 0, porch=porch(s, (0, .8, 0, 0)))
        # Zigzag planks on one side, posts and boats on the other
        for x0, x1, z0, z1 in ((17, 18.4, -10.4, -7.4), (18.4, 19.8, -8.6, -5.4), (17, 18.4, -6.6, -3.6)): deck(m, *( (x0, x1, z0, z1) if s > 0 else (x0, x1, -z1, -z0)), D - .02, down=2, step=1.6)
        for i, (x, z, h) in enumerate(((-21, -8.6, 1.0), (-19.6, -7.2, 1.3), (-20.4, -5.4, 1.1))): p.prop('Post', (x, -1, z * s), (.26, h + 1, .26))
        for x, z, yaw, cabin in ((-9.5, -7.6, 72, True), (4.5, -8.9, 95, False), (10.4, -4.6, 24, False)):
            m.stand((S(x), -.08, S(z)), yaw + (0 if s > 0 else 180)); boat(m, cabin=cabin); m.stand()
        for x, z in ((-21.6, -10.7), (-7.5, -10.7), (8.5, -10.7), (21.7, -10.7)):
            m.pole((S(x), -1, S(z)), (S(x), D + 2.7, S(z)), .08, .07, 5); m.bar((S(x), D + 2.5, S(z)), (S(x) , D + 2.5, S(z + .75)), .06, .08)
            p.lamp('Hanging', S(x), D + 2.05, S(z + .65), x != -21.6, .9, .25)
        for x, z, w in ((-10.6, -14, .7), (10, -15, .8)):
            p.prop('Barrel', (S(x - .2), D, S(-12.1)), (w, .95, w))
        p.prop('Crate', (S(-22), D, S(-14.4)), (1, 1, 1), 8)
        p.prop('Barrel', (S(-25.8), D, S(-17)), (.7, .95, .7))
    both(side)
    # The tea house out on the water, and the island with the shrine
    p.house('Tea', 15, -3, 6, 6, 'PSDDSP', 'PSDDSP', 'SSDDSS', 'PSDDSP', floor=D + .06, roof='Hip', pitch=.66, stands=1.0, porch=(1, 1, 1, 1), paint='#cbb98f', light=1.3)
    hill = soft(5)
    r = lambda x, z: math.hypot((x + 17.5) / 5.6, z / 4.2)
    land(m, -24, -11, -5, 5, lambda x, z: 1.45 * max(0, 1 - r(x, z) ** 3) ** .6 - .12 + .15 * hill(x * 3, z * 3), lambda x, z: mix(MOSS, EARTH, hill(x * 2, z * 2)), .8, keep=lambda x, z: r(x, z) < 1.12)
    for i in range(26): a = i * 6.283 / 26; m.rock((-17.5 + math.cos(a) * 5.4, .05, math.sin(a) * 4.0), m.dice.uniform(.35, .8), col='#777a78', seed=i)
    p.prop('Shrine', (-18.6, 1.2, 0), (2.2, 2.1, 1.8), 90)
    for s in (-1, 1): art.tiled(m, (-20.3, 3.1, s * 1.9), (-17.1, 3.1, s * 1.9), (-17.1, 4.25, 0), (-20.3, 4.25, 0), .2)
    art.ridge(m, (-20.3, 4.2, 0), (-17.1, 4.2, 0), .24, .12)
    p.prop('Torii', (-14.6, 1.1, 0), (3.4, 3.1, .3), 90)
    p.toro(-16.2, 1.7, 1.2); p.toro(-16.2, -1.7, 1.2, False)
    p.trees(1.1, ('Pine', -20.6, 2.6, 6.8, 20, 2.6, 3.9, 5.1), ('Cherry', -20.4, -2.7, 5.0, 60, 2.2, 2.8, 3.4))
    great_torii(m)
    R = m.dice
    for i, (x, z) in enumerate(((-1.6, -5.4), (1.0, -3.4), (-.5, -1.2), (.9, 1.0), (-1.2, 2.9), (.5, 5.2), (2.7, 7.0), (-3.0, 6.8), (6.6, 1.7), (-6.8, -1.9), (8.5, 6.4), (-8.6, 4.6), (12, 1), (-3.7, -7.7))): floating(p, x, z, light=.5 if i in (1, 4, 8, 9) else 0)
    # Reeds and lily pads; a net on poles goes all the way round
    for cx, cz, w in ((-25, -5, 3), (25, 5, 3), (-25.5, 8, 2.5), (25.5, -8, 2.5), (9.5, 20.5, 2), (-9.5, -20.5, 2)):
        grass(m, 90, (cx - w, cx + w, cz - w, cz + w), lambda x, z: math.exp(-((x - cx) ** 2 + (z - cz) ** 2) / w), col='#75864a', size=(1.0, 1.9))
    for _ in range(110):
        c = [(-7, 7.5), (7.5, -7.3), (11, 8), (-11.5, -8.3)][R.integers(4)]; x, z = c[0] + R.normal() * 1.6, c[1] + R.normal() * .8
        m.flag((x, 0, z), R.uniform(.16, .36), 'Paint', '#46603a', R.uniform(0, 6), .02, 7)
    for a, b in (((-28, -22), (28, -22)), ((28, -22), (28, 22)), ((28, 22), (-28, 22)), ((-28, 22), (-28, -22))):
        n = round(math.dist(a, b) / 2)
        for i in range(n): x, z = a[0] + (b[0] - a[0]) * i / n, a[1] + (b[1] - a[1]) * i / n; m.pole((x, -1, z), (x + R.uniform(-.1, .1), 1.5 + R.uniform(-.2, .3), z), .06, seg=5, mat='Paint', col=BAMBOO, caps=False)
        for y in (.35, 1.1): m.bar((a[0], y, a[1]), (b[0], y, b[1]), .05, .05, 'Paint', BAMBOO, ends=False, cut=9)
    for w, x, z in (('boathouse', -16.5, -17.5), ('inn', .5, -17.5), ('home', 16, -17), ('boathouse', 16.5, 17.5), ('fish hall', -.5, 17.5), ('home', -16, 17), ('tea house', 18, 0), ('shrine', -17.5, 0), ('great gate', 0, 0)): p.label(w, x, z)
    return p


# ---------------------------------------------------------------- 2

def gorge():
    """Two halves of a village with a gorge between them, and four ways over it."""
    p = Place('Gorge', (((-14, 0, -18.6), 90), ((14, 0, 18.6), 270)), MOON); m = p.m
    RIM, FOOT, UP = 8.0, -7.0, 2.2
    n1, n2 = soft(11), soft(12, lo=.5, hi=1.6)
    high = lambda x, z: UP if x * (1 if z < 0 else -1) > 5.99 and abs(z) > 8.99 else 0.0
    rock = '#6d6c69'

    def paint(x, z):
        c = mix(EARTH, MOSS, max(0, min(1, (n1(x, z) - .35) * 2.4))); k = .8 + .4 * n2(x, z)
        return tuple(min(1, v * k) for v in c)
    for s in (1, -1):
        z0, z1 = (-46, -RIM) if s > 0 else (RIM, 46)
        land(m, -60, 60, z0, z1, lambda x, z: 0, paint, 1.0, keep=lambda x, z: high(x, z) == 0 or abs(x) > 28 or abs(z) > 22)
        # The cliff, with a ledge halfway to get along and up by
        prof = ((0, 0), (-1.5, .5), (-3.3, .8), (-3.5, 2.0), (-5.3, 2.4), (FOOT - .3, 3.0)); step = 1.5
        P = lambda x, i: Vector((x, prof[i][0] + (0 if i in (0, 5) else (n2(x * 2, i * 7) - .5) * .5), -s * (RIM - prof[i][1] - (0 if i == 0 else (n2(x * 1.7 + s * 9, i * 5) - .5) * .9))))
        for i in range(5):
            for k in range(80):
                a, b = -60 + k * step, -58.5 + k * step
                m.face(P(a, i), P(b, i), P(b, i + 1), P(a, i + 1), 'Stone', shade(rock, m.dice.uniform(.72, 1.1)) if i != 2 else shade(MOSS, 1.0), (0, .8, s), cut=9)
        # A terrace with a wall of large stones, for the tea house and for the house across from it
        x0, x1, z0, z1 = (6, 28, -22, -9) if s > 0 else (-28, -6, 9, 22)
        land(m, x0, x1, z0, z1, lambda x, z: UP, paint)
        zz, xx, o = (z1, x0, 1) if s > 0 else (z0, x1, -1)
        m.face((x0, 0, zz + o * .35), (x1, 0, zz + o * .35), (x1, UP, zz), (x0, UP, zz), 'Stone', '#7d7b76', (0, 0, o), along=(0, 1, 0)); m.face((xx - o * .35, 0, z0), (xx - o * .35, 0, z1), (xx, UP, z1), (xx, UP, z0), 'Stone', '#7d7b76', (-o, 0, 0), along=(0, 1, 0))
        for i in range(10): y0 = UP * (i + 1) / 10; a = 6 - 3.4 + i * .34; m.block((min(s * a, s * 6), 0, min(-s * 12.8, -s * 14.6)), (max(s * a, s * 6), y0, max(-s * 12.8, -s * 14.6)), 'Stone', m.jitter(STONE, .08), skip='b')
    m.face((-60, FOOT, -5.6), (60, FOOT, -5.6), (60, FOOT, 5.6), (-60, FOOT, 5.6), 'Earth', '#4e4a42', (0, 1, 0))
    m.face((-28, FOOT + .35, -1.6), (60, FOOT + .35, -1.6), (60, FOOT + .35, 5.4), (-28, FOOT + .35, 5.4), 'Water', '#ffffff', (0, 1, 0), cut=999)
    for i in range(60): x = m.dice.uniform(-26, 40); m.rock((x, FOOT + .25, m.dice.choice([-1.7, 5.0]) + m.dice.normal() * .5), m.dice.uniform(.25, .9), col='#6b6e6e', seed=i)
    # The falls
    for i in range(6): y0, y1 = FOOT - .3 + i * 1.9, FOOT - .3 + (i + 1) * 1.9; m.face((-28.4 - i * .3, y0, -8.4), (-28.4 - i * .3, y0, 8.4), (-28.7 - i * .3, y1, 8.4), (-28.7 - i * .3, y1, -8.4), 'Stone', shade(rock, .8), (1, 0, 0), cut=2.4)
    m.face((-27.3, FOOT + .3, -1.2), (-27.3, FOOT + .3, 4.6), (-29.2, 4.3, 3.6), (-29.2, 4.3, -.4), 'Falls', '#ffffff', (1, 0, 0), cut=999)
    for i in range(14): m.rock((-27 + m.dice.uniform(-.6, 1.4), FOOT + .4, m.dice.uniform(-2.5, 6)), m.dice.uniform(.5, 1.2), col='#6b6e6e', seed=90 + i)
    for i in range(40): m.rock((-30.2 + m.dice.uniform(-.9, .3), 4.3, m.dice.uniform(-9, 9)), m.dice.uniform(.7, 1.6), col='#5f605e', seed=200 + i)

    # Two big houses that hang out over the drop, on posts. Whoever starts behind one can't see past it.
    p.house('Inn', -20, -15, 13, 9, 'PPLPPWWPPLPPP', 'PSDDSSSSSDDSP', 'PPLLPPSSP', 'PPWWPPSSP', high=2.4, roof='Skirt', pitch=.36, paint=OCHRE, porch=(0, 1.2, 0, 0))
    p.house('InnTop', -19, -14, 11, 7, 'PPLLPPPLLPP', 'PSDDSSSDDSP', 'PPLLLPP', 'PSSDDSP', floor=3.3, high=2.4, roof='Hip', upper=1, stands=None, paint=OCHRE)
    p.house('Dojo', 7, 6, 13, 9, 'PSSDDSSSDDSSP', 'PPPPPPWWPLLPP', 'PSSPPWWPP', 'PSSPPLLPP', high=3.7, lofty=1, paint=WHITE, mats='x', porch=(1.3, 0, 0, 0), pitch=.56, light=1.4)
    posts(m, -20, -7, -7.8, -4.9, FOOT + .6, .2, 2.7); posts(m, 7, 20, 4.8, 7.8, FOOT + .6, .2, 2.7)
    p.house('Tea', 10, -17, 10, 6, 'PLLPPPPLLP', 'PSSDDSSSSP', 'PSDDSP', 'PPWWPP', y=UP, porch=(0, 1.2, 0, 0), paint='#b8956a')
    p.house('Home', -20, 11, 10, 6, 'PSSSSDDSSP', 'PLLPPPPLLP', 'PPWWPP', 'PSDDSP', y=UP, roof='Hip', porch=(1.2, 0, 0, 0), paint=WHITE, lit=False)
    p.house('Mill', 9, -5, 7, 3, 'PPPPPPP', 'PPOOPLP', 'PPP', 'PWW', y=FOOT, high=2.4, stands='stone', paint='#8d7a5e', lit=True, light=.8, mats='x', eave=.6)
    m.stand((15.2, FOOT + 1.75, -.8)); wheel(m); m.stand()
    # Four ways over: in the open, under a roof, along a log, and down through the river
    rope_bridge(m, -RIM, RIM, 0, 1.1)
    bays = 'PLLPLLPLLPLLPLLPLL'
    p.house('Bridge', -25, -9, 3, 18, 'OOO', 'OOO', bays, bays, floor=.12, high=2.4, lofty=1, stands=None, paint='#7a5a42', mats='x', lit=False, eave=.6)
    m.block((-25.1, -.35, -9), (-21.9, .1, 9), 'Wood', TIMBER)
    for s in (-1, 1):
        for x in (-25, -22): m.bar((x, -3.4, s * 6.3), (x, -.3, s * 2.4), .22, .24, col=DARK); m.bar((x, -3.4, s * 6.3), (x, -.3, s * 5.6), .18, .2, col=DARK)
    m.pole((24.6, .1, -10.2), (23.4, .25, 10), .5, .34, 8, 'Wood', '#5b4a3c', caps=True, bend=(0, -.25, 0))
    for i in range(9): z = m.dice.uniform(-8, 8); m.card((24 + m.dice.uniform(-.3, .3), .35, z), .6, .45, m.dice.uniform(0, 3), 3, '#6f8145')
    for i in range(15): x = 27.4 - i * .72; m.block((x - .8, FOOT, -7.6), (x, -.1 - i * .47, -5.9), 'Stone', m.jitter(STONE, .1), skip='b')
    for i in range(15): x = -9 + i * .0 + 15.4 - i * .72 - 8; m.block((x - .8, FOOT, 5.9), (x, -.1 - i * .47, 7.6), 'Stone', m.jitter(STONE, .1), skip='b')
    # Ropes from roof to roof
    for a, b in (((-9.6, 6.6, -9), (8, 6.0, 9)), ((-18, 5.6, -7.6), (-15, 6.1, 11))): m.tube([U(*[a[k] + (b[k] - a[k]) * i / 8 - (2.0 * i / 8 * (1 - i / 8) if k == 1 else 0) for k in range(3)]) for i in range(9)], .03, 'Straw', ROPE, seg=3, alpha=1)
    # The rest of it
    both(lambda s: (p.fence(s * -28, s * -22, s * 28, s * -22, 0 ), p.fence(s * -28, s * -22, s * -28, s * -9), p.fence(s * 28, s * -22, s * 28, s * -9, UP)))
    p.prop('Well', (-4, 0, -17), (1.5, .85, 1.5)); p.prop('Cart', (3.6, 0, 18), (1.5, .95, 2.6), 60)
    for s in (1, -1):
        p.prop('Barrel', (s * -6.4, 0, s * -13.6), (.7, .95, .7)); p.prop('Crate', (s * -21.4, 0, s * -13.5), (1, 1, 1), 8); p.prop('Crate', (s * -21.3, 0, s * -12.3), (.9, .9, .9), -14)
        p.prop('Straw', (s * -23.5, 0, s * -18.6), (2.6, 1.1, 1.6), 15); p.prop('Wood', (s * -9, 0, s * -21), (3, 1.2, .9), 90)
        for x, z, lit in ((-2.2, -9.4, True), (2.2, -9.4, True), (-5.2, -18.8, False)): p.toro(s * x, s * z, lit=lit)
        path(m, [(s * -20, s * -18.6), (s * -1, s * -18.6), (0, s * -16), (0, s * -8.4)], .62); path(m, [(s * -.5, s * -13.7), (s * 2.4, s * -13.7)], .55)
        p.lamp('Hanging', s * -23.5, 2.0, s * -8.7, s > 0, .8, .4)
    p.lamp('Hanging', -13, 2.3, -5.2, True, .8, .4); p.lamp('Hanging', 13.5, 3.1, 5.2, True, .8, .6)
    p.trees(0, ('Pine', -26, -12.5, 7.6, 20, 2.6, 4.1, 5.4), ('Pine', 26, 12.4, 7.6, 200, 2.6, 4.1, 5.4), ('Cherry', 3.6, -20, 5.2, 60, 2.3, 2.9, 3.5), ('Cherry', -3.6, 20, 5.2, 240, 2.3, 2.9, 3.5))
    p.trees(UP, ('Pine', 24.6, -11.6, 7, 120, 2.7, 4, 5.2), ('Pine', -24.6, 11.6, 7, 300, 2.7, 4, 5.2)); p.bamboo(0, (25, 18.6, 4, 7, 5)); p.bamboo(UP, (-24.8, 18.5, 4, 7, 5))
    for s in (1, -1): grass(m, 500, (-28, 28, min(s * -22, s * -8.2), max(s * -22, s * -8.2)), lambda x, z: (max(0, n1(x, z) - .45) * 2 + (.6 if abs(z) < 9 else 0)) * (0 if high(x, z) or -21 < s * x < -6 and abs(z) < 15.5 else 1))
    p.woods(41)
    for w, x, z in (('inn', -13.5, -10.5), ('dojo', 13.5, 10.5), ('tea house', 15, -14), ('home', -15, 14), ('covered bridge', -23.5, 0), ('rope bridge', 0, 0), ('mill', 12.5, -3), ('log', 24, 1)): p.label(w, x, z)
    return p


# ---------------------------------------------------------------- 3

def temple():
    """A temple in the snow: a walled court with a gate at either end, both shut."""
    p = Place('Temple', (((-6, 0, -18), 0), ((6, 0, 18), 180)), MOON); m = p.m
    n1 = soft(21); white = '#cfd9ea'
    wood = dict(DARK='#7c2a22', TIMBER='#8c3a2c')
    pond = lambda x, z: math.hypot((x + 20.5) / 5.2, (z + 14.2) / 3.6)

    def paint(x, z):
        c = mix(white, '#a9b8d4', n1(x, z)); walk = max(0, 1 - max(0, abs(x) - 1.5) / .8) if abs(z) < 22 else 0
        return mix(c, '#9aa3b4', walk * .55)
    land(m, -62, 62, -62, 62, lambda x, z: .16 * n1(x * 1.6, z * 1.6) - .08 + (-.35 if pond(x, z) < .95 else 0) if max(abs(x) / 28, abs(z) / 22) < 1.3 else 0, paint, 1.0, 'Snow')
    m.face((-26, -.2, -18), (-15, -.2, -18), (-15, -.2, -10.4), (-26, -.2, -10.4), 'Ice', '#ffffff', (0, 1, 0), cut=999)
    path(m, [(0, -21), (0, -14)], .62, .08, '#8b93a3'); path(m, [(0, -11.5), (0, 11.5)], .62, .08, '#8b93a3'); path(m, [(0, 14), (0, 21)], .62, .08, '#8b93a3')
    path(m, [(-15.5, 0), (-9.5, 0)], .55, .08, '#8b93a3'); path(m, [(9.5, 0), (15, 0)], .55, .08, '#8b93a3')
    with snowed():
        for s in (1, -1):
            p.fence(-28, s * 22, 28, s * 22); p.fence(s * 28, -22, s * 28, 22)
            # The court's own walls. The gates are shut: over them, or round through the galleries
            p.fence(-11, s * 13, -2.7, s * 13, high=2.9); p.fence(2.7, s * 13, 11, s * 13, high=2.9); m.block((-.1, .06, s * 13 - .05), (.1, 2.7, s * 13 + .05), 'Boards', BOARD)
            with paints(**wood): p.prop('Gate', (0, 0, s * 13), (6, 3.9, 1.8))
            with paints(**wood):
                walls = ('PLLP' * 6, 'POOPPOOPPLLPPLLPPOOPPOOP')
                p.house('Gallery', 11 if s > 0 else -14, -12, 3, 24, 'OOP' if s > 0 else 'POO', 'OOP' if s > 0 else 'POO', *(walls[::-1] if s > 0 else walls), floor=.45, high=2.5, lofty=1, paint='#d9d3c4', mats='x', lit=False, eave=.8, pitch=.6)
                for z in (-8, 0, 8): p.lamp('Hanging', s * 12.5, 2.35, z, z != 0 or s > 0, .8, .5)
        with paints(**wood):
            p.house('Hall', 16, -6, 11, 12, 'PPLLPWWPLLP', 'PPLLPWWPLLP', 'PSSPDDDDPSSP', 'PPPLLPPLLPPP', floor=1.0, high=4.0, roof='Hip', eave=1.5, pitch=.58, porch=(1.5, 1.5, 1.5, 0), paint='#ddd6c6', mats='x', light=2)
            for i in range(5): m.block((13.7 + i * .16, 0, -2), (14.6, .18 * (i + 1), 2), 'Stone', STONE, skip='b')
            pagoda(p, -20.6, 0)
            bell(p, 21, 15.6)
        p.house('Monks', -26, 12, 11, 6, 'PSDDSSSDDSP', 'PPLLPPPLLPP', 'PPWWPP', 'PSDDSP', roof='Hip', pitch=.6, porch=(1.2, 0, 0, 0), paint=WHITE)
        p.house('Kura', 17, -19, 6, 6, 'PPPPPP', 'PPWWPP', 'PPLLPP', 'PPPPPP', floor=.3, high=3.8, thick=.3, eave=.7, pitch=.6, paint=WHITE, within=WHITE, lit=False, mats='x')
    for z in (-10, -6, -2, 2, 6, 10):
        for s in (1, -1): p.toro(s * 3.3, z, lit=(round(z / 2) + (s > 0)) % 3 == 0)
        for s in (1, -1): m.stand((s * 3.3, 1.44, z)); m.pole((0, 0, 0), (0, .12, 0), .3, .16, 6, 'Snow', SNOW, smooth=False); m.stand()
    for s in (1, -1): p.toro(s * -2.6, s * -16, lit=True); p.toro(s * 2.6, s * -16, lit=False); p.prop('Crate', (s * 9.6, 0, s * -15), (1, 1, 1), 8); p.prop('Barrel', (s * 9.8, 0, s * -16.4), (.7, .95, .7)); p.prop('Wood', (s * -8, 0, s * -20.6), (3, 1.2, .9))
    m.lathe([(.5, 0), (.75, .35), (.8, .7), (.66, .75)], 'Iron', '#5f6a52', U(-6.4, 0, 0), seg=8, alpha=1); m.lathe([(.5, 0), (.75, .35), (.8, .7), (.66, .75)], 'Iron', '#5f6a52', U(6.4, 0, 0), seg=8, alpha=1)
    p.trees(0, ('Pine', -8.4, -8.6, 6.8, 20, 2.6, 3.9, 5.1), ('Pine', 8.4, 8.6, 6.8, 200, 2.6, 3.9, 5.1), ('Pine', -25, -10, 7.6, 80, 2.7, 4.1, 5.4), ('Pine', 25.4, 10, 7.2, 140, 2.7, 4.1, 5.4), ('Pine', 12.4, -18, 7, 300, 2.7, 4, 5.2), ('Pine', -11.6, 18.6, 7, 120, 2.7, 4, 5.2), snow=.72)
    for i in range(1500):  # it's still coming down
        x, y, z = m.dice.uniform(-28, 28), m.dice.uniform(.3, 12), m.dice.uniform(-22, 22); a = m.dice.uniform(0, 3.14); c, s = math.cos(a) * .03, math.sin(a) * .03
        m.raw([U(x - c, y - .03, z - s), U(x + c, y - .03, z + s), U(x + c, y + .03, z + s), U(x - c, y + .03, z - s)], [[0, 1, 2, 3]], [(0, 0)] * 4, 'Tiny', '#ffffff')
    p.woods(42, .75)
    for w, x, z in (('pagoda', -20.6, 0), ('great hall', 21.5, 0), ('gallery', -12.5, 6), ('gallery', 12.5, -6), ('bell', 21, 15.6), ('monks', -20.5, 15), ('store', 20, -16), ('ice', -20.5, -14.2), ('gate', 0, -13), ('gate', 0, 13), ('court', 0, 0)): p.label(w, x, z)
    return p


# ---------------------------------------------------------------- 4

def town():
    """A town on the night of its festival: shop against shop, and a way over the roofs."""
    p = Place('Town', (((-12, 0, -16), 90), ((12, 0, 16), 270)), MOON); m = p.m
    n1, n2 = soft(31), soft(32, lo=.5, hi=1.6)
    def paint(x, z):
        c = mix(mix('#8b7760', '#a08a6c', max(0, 1 - abs(z) / 7)), MOSS, max(0, n1(x, z) - .55) * (1.6 if abs(z) > 14 else .3)); k = .82 + .36 * n2(x, z)
        return tuple(min(1, v * k) for v in c)
    land(m, -60, 60, -60, 60, lambda x, z: 0, paint, 1.0)
    CLOTH = ('#2f4a7a', '#8a2f2b', '#3f6a4a', '#6a4a7a', '#b0762a')

    def side(s):
        shops = (  # from the west, on the south side: where, how wide, a floor on top?, its colour, how its front goes
            (-27, 10, 1, OCHRE, 'PLLPOOPLLP'), (-16, 9, 0, '#b8956a', 'PLLPOOPLP'), (-5, 10, 1, WHITE, 'PSSPOOPSSP'), (7, 8, 0, OCHRE, 'PSSPOOLP'), (16, 11, 1, '#b8956a', 'PLLPOOPLLLP'))
        for i, (x, w, up, col, front) in enumerate(shops):
            X, Z = box(s, x, -14, w, 7)
            back = ('P' * ((w - 4) // 2) + 'PWWP' + 'P' * w)[:w]
            p.house('Shop', X, Z, w, 7, *turned(s, back, front, 'PPPPPPP', 'PPPPPPP'), high=2.4 if up else 2.8, roof='Skirt' if up else 'Gable', pitch=.36 if up else .52, paint=col, mats='x', light=.9, floor=.35)
            if up:
                top = 'P' + 'L' * (w - 4) + 'P'
                p.house('ShopTop', X + 1, Z + 1, w - 2, 5, *turned(s, 'PLLP' + 'P' * (w - 6), top if i != 2 else 'PSDDDDSP', 'PPPPP', 'PPPPP'), floor=3.15, high=2.2, roof='Gable' if i != 2 else 'Hip', upper=1, stands=None, paint=col, lit=i != 0, light=0)
            k = front.index('OO') + 1; cx = s * (x + k)
            noren(m, cx, 2.42, s * -6.82, 1.9, CLOTH[(i + (s < 0) * 2) % 5], s)
            m.block((s * (x + k + 1.6) - .2, 1.2, min(s * -6.85, s * -6.77)), (s * (x + k + 1.6) + .2, 2.4, max(s * -6.85, s * -6.77)), 'Wood', DARK)
            p.lamp('Hanging', s * (x + k - 1.6), 1.95, s * -6.4, True, 0, .4)
        # Behind them a lane, and low houses along the wall. One of them starts there.
        for x, w in ((-27, 11), (-14, 12), (0, 12), (14, 13)):
            X, Z = box(s, x, -22, w, 4)
            f = ('PWWPLL' * 3)[:w - 1] + 'P'
            p.house('Row', X, Z, w, 4, *turned(s, 'P' * w, f, 'PPPP', 'PPPP'), high=2.2, floor=.3, eave=.6, pitch=.5, paint='#8d7a5e', mats='x', lit=False, shut=True)
        p.lamp('Hanging', s * -17.6, 2.0, s * -14.7, True, .7, .35); p.lamp('Hanging', s * -5.6, 2.0, s * -14.7, True, .7, .4)
        p.prop('Barrel', (s * -8.4, 0, s * -14.7), (.7, .95, .7)); p.prop('Barrel', (s * -9.2, 0, s * -14.75), (.7, .95, .7), 30); p.prop('Crate', (s * -6, 0, s * -12), (1, 1, 1), 8); p.prop('Crate', (s * -6.1, 1, s * -12), (.8, .8, .8), 20)
        p.prop('Crate', (s * 6, 0, s * -10), (1, 1, 1), -8); p.prop('Wood', (s * 2, 0, s * -14.8), (3, 1.2, .9), 90 if s < 0 else 90); p.prop('Cart', (s * 21, 0, s * -16), (1.5, .95, 2.6), 90)
        # A deck for drying clothes, over the roof in the middle
        X = s * 0; y = 7.35
        deck(m, -1.9, 1.9, min(s * -12, s * -9.3), max(s * -12, s * -9.3), y, down=1.7, rail='we')
        for z in (-11.8, -9.5): m.pole((-1.8, y, s * z), (-1.8, y + 2, s * z), .05, seg=5, mat='Paint', col=BAMBOO)
        for i in range(3): m.face((-1.8, y + .9, s * (-11.4 + i * .7)), (-1.8, y + .9, s * (-10.95 + i * .7)), (-1.8, y + 1.85, s * (-10.95 + i * .7)), (-1.8, y + 1.85, s * (-11.4 + i * .7)), 'Cloth', ('#c9c2b0', '#33486b', '#8a3b34')[i], (1, 0, 0))
        m.pole((-1.8, y + 1.88, s * -12), (-1.8, y + 1.88, s * -9.2), .025, seg=4, mat='Paint', col=BAMBOO)
        for x, z in ((-22.5, -4.6), (-11.5, -4.8), (8, -4.6), (22, -4.9)): p.prop('Stall', (s * x, 0, s * z), (2.4, .85, .9), 0 if s > 0 else 180); p.lamp('Small', s * (x + 1.1), 2.2, s * (z + .9), True, .5 if x in (-11.5, 22) else 0)
        p.fence(s * -28, s * -22.3, s * 28, s * -22.3); p.fence(s * -28, s * -22, s * -28, s * -3); p.prop('Gate', (s * -28, 0, 0), (6, 3.9, 1.8), 90)
    both(side)
    stage(p)
    for a in range(4):  # lanterns from the drum's tower to the roofs
        for u, v in ((-1, 1), (1, 1)):
            x, z = u * 1.9, v * 1.9
            X, Z = {(-1, 1): (-4.6, 7.0), (1, 1): (4.6, 7.0)}[(u, v)] if a % 2 == 0 else {(-1, 1): (-13, 7), (1, 1): (13, 7)}[(u, v)]
            f = 1 if a < 2 else -1
            p.string((x, 5.0, z * f), (X, 3.05 if a % 2 else 5.35, (Z + .7 - 1.2) * f), .5 if a % 2 == 0 else .9, 5 if a % 2 == 0 else 10, light=0)
    for x0, x1, z0, z1 in ((-20, -20, -6.4, 6.4), (19.5, 19.5, -6.4, 6.4)): p.string((x0, 3.3, z0), (x1, 3.3, z1), .8, 10)
    for x, z in ((-3.4, 3.6), (3.4, 3.6), (-3.4, -3.6), (3.4, -3.6), (-20, 0)): p.lamps.append(('Bare', (x, 3.6, z), True, .9))
    float_(p, 13.6, 1.0, 78)
    p.prop('Tower', (-15.6, 0, -.6), (2.4, 7.6, 2.4)); p.prop('Well', (-8.2, 0, 1.6), (1.5, .85, 1.5))
    p.woods(43)
    for w, x, z in (('drum', 0, 0), ('fire tower', -15.6, -.6), ('float', 13.6, 1), ('roof deck', 0, -10.6), ('roof deck', 0, 10.6), ('back lane', 6, -16.3), ('back lane', -6, 16.3), ('high street', 22, 0)): p.label(w, x, z)
    return p


ALL = {f.__name__: f for f in (lake, gorge, temple, town)}
