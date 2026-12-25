"""What moves: doors, lanterns, weapons and tools. Doors stand on the middle of their foot. Weapons lie along z (their point ahead, a
blade's edge down) with the hand at the middle."""
from base import *

LACQUER, WRAP, BLADE = '#1b1a20', '#2b2f3f', '#c4ccd6'


def frame(m, broken=False):
    """A paper door: a metre by two, a board at the foot, laths over the paper."""
    r = np.random.default_rng(5)
    for s in (-1, 1): m.block((s * .5 - (.035 if s > 0 else 0), 0, -.017), (s * .5 + (.035 if s < 0 else 0), 2, .017), 'Wood', TIMBER, cut=3)
    for y0, y1 in ((0, .05), (.3, .335), (1.955, 2)): m.block((-.465, y0, -.016), (.465, y1, .016), 'Wood', TIMBER, skip='we', cut=3)
    m.block((-.465, .05, -.007), (.465, .3, .007), 'Wood', BOARD, skip='webt', cut=3)
    for i in range(1, 4):
        x = -.465 + .93 * i / 4
        if not broken: m.block((x - .005, .335, -.009), (x + .005, 1.955, .009), 'Wood', TIMBER, skip='bt', cut=3)
        else:
            for a, b in ((.335, .335 + r.uniform(.05, .5)), (1.955 - r.uniform(.05, .5), 1.955)): m.bar((x, a, 0), (x + r.uniform(-.05, .05) * (a < 1), b, r.uniform(-.06, .06)), .01, .018, col=TIMBER)
    for i in range(1, 8):
        y = .335 + 1.62 * i / 8
        if not broken: m.block((-.465, y - .005, -.009), (.465, y + .005, .009), 'Wood', TIMBER, skip='we', cut=3)
        else:
            for s in (-1, 1):
                l = r.uniform(.03, .3); m.bar((s * .465, y, 0), (s * (.465 - l), y + r.uniform(-.04, .04), r.uniform(-.07, .07)), .01, .018, col=TIMBER)


def sheet(m, corners):
    """Paper: its texture coordinates are the metres across from the middle and up from the foot, so that a cut lands where it was made."""
    p = [U(x, y, z) for x, y, z in corners]
    if (p[1] - p[0]).cross(p[2] - p[0]).y > 0: p.reverse(); corners = corners[::-1]
    m.raw(p, [list(range(len(p)))], [(c[0], c[1]) for c in corners], 'Paper', PAPER)


def Shoji():
    m = Model('Shoji', 1); frame(m)
    sheet(m, [(-.467, .333, 0), (.467, .333, 0), (.467, 1.957, 0), (-.467, 1.957, 0)])
    return m


def ShojiBroken():
    m = Model('ShojiBroken', 2); frame(m, True)
    r = np.random.default_rng(9)
    # Tatters left along the edges
    for i in range(22):
        t = r.uniform(0, 4); k = t % 1; side = int(t); w, l = r.uniform(.05, .13), r.uniform(.08, .34)
        x, y = [(-.467, .36 + 1.56 * k), (.467, .36 + 1.56 * k), (-.44 + .88 * k, .335), (-.44 + .88 * k, 1.955)][side]
        o = [(1, 0), (-1, 0), (0, 1), (0, -1)][side]; s = (o[1], o[0])
        tip = (x + o[0] * l + r.uniform(-.05, .05), y + o[1] * l * (.7 if side == 2 else 1) - .05, r.uniform(-.1, .1))
        sheet(m, [(x - s[0] * w, y - s[1] * w, 0), (x + s[0] * w, y + s[1] * w, 0), tip])
    return m


def DoorWood():
    m = Model('DoorWood', 3)
    for i in range(5): m.block((-.5 + i * .2 + .003, .03, -.016), (-.5 + (i + 1) * .2 - .003, 1.97, .016), 'Wood', BOARD, much=.13, cut=3)
    for y in (.04, .5, 1.0, 1.5, 1.96): m.block((-.5, y - .04, -.026), (.5, y + .04, .026), 'Wood', TIMBER, cut=3)
    for s in (-1, 1): m.block((s * .5 - (.05 if s > 0 else 0), 0, -.027), (s * .5 + (.05 if s < 0 else 0), 2, .027), 'Wood', TIMBER, cut=3)
    m.block((-.06, .95, -.034), (.06, 1.08, .034), 'Iron', IRON)
    return m


# ---------------------------------------------------------------- lanterns: the light is at the middle of LampFloor's paper, 0.42 up

def LampFloor():
    m = Model('LampFloor', 4)
    w, y0, y1 = .15, .2, .66
    m.block((-.2, .05, -.2), (.2, .075, .2), 'Paint', LACQUER)
    for a in (-1, 1):
        for b in (-1, 1): m.block((a * w - .011, 0, b * w - .011), (a * w + .011, y1 + .03, b * w + .011), 'Paint', LACQUER)
    for y in (y0, y1):
        for s in (-1, 1): m.block((-w, y - .01, s * w - .009), (w, y + .01, s * w + .009), 'Paint', LACQUER); m.block((s * w - .009, y - .01, -w), (s * w + .009, y + .01, w), 'Paint', LACQUER)
    for s in (-1, 1):
        m.block((-.004, y0, s * w - .006), (.004, y1, s * w + .006), 'Paint', LACQUER); m.block((s * w - .006, y0, -.004), (s * w + .006, y1, .004), 'Paint', LACQUER)
        m.face((-w, y0, s * (w - .004)), (w, y0, s * (w - .004)), (w, y1, s * (w - .004)), (-w, y1, s * (w - .004)), 'Lamp', '#ffd9a0', (0, 0, s)); m.face((s * (w - .004), y0, -w), (s * (w - .004), y0, w), (s * (w - .004), y1, w), (s * (w - .004), y1, -w), 'Lamp', '#ffd9a0', (s, 0, 0))
    m.tube([U(-w, y1, 0), U(-w * .8, y1 + .14, 0), U(0, y1 + .19, 0), U(w * .8, y1 + .14, 0), U(w, y1, 0)], .007, 'Paint', LACQUER, seg=6, smooth_path=4, alpha=1)
    return m


def LampHanging():
    m = Model('LampHanging', 5)
    ribs, prof = 11, []
    for i in range(ribs * 2 + 1):
        t = i / (ribs * 2); prof.append((.075 + .1 * math.sin(math.pi * (.06 + .88 * t)) ** .6 + (.006 if i % 2 else 0), -.2 + .4 * t))
    m.lathe(prof, 'Lamp', '#ffb380', seg=20, caps=False, alpha=1, smooth=20)
    for y, s in ((-.2, -1), (.2, 1)): m.pole((0, y - .015, 0), (0, y + .025, 0), .105, seg=16, mat='Paint', col=LACQUER, smooth=False)
    m.ring(U(0, .24, 0), .03, .005, 'Iron', IRON, seg=10, sides=5, rot=(90, 0, 0), alpha=1)
    m.pole((0, -.36, 0), (0, -.215, 0), .012, .006, 6, 'Cloth', RED)
    return m


def LampStone():
    """Only its window: the lantern itself stands in the village."""
    m = Model('LampStone', 6)
    for s in (-1, 1):
        m.face((-.12, -.15, s * .125), (.12, -.15, s * .125), (.12, .12, s * .125), (-.12, .12, s * .125), 'Lamp', '#ffd29a', (0, 0, s)); m.face((s * .125, -.15, -.12), (s * .125, -.15, .12), (s * .125, .12, .12), (s * .125, .12, -.12), 'Lamp', '#ffd29a', (s, 0, 0))
    return m


# ---------------------------------------------------------------- weapons

def curve(z): return .03 * (z / .7) ** 2  # how far a katana bends back, towards y


def Katana():
    m = Model('Katana', 7)
    n = 16; pts = []
    for i in range(n + 1):
        z = .15 + .7 * i / n; t = i / n
        h, w = .031 - .006 * t, .0068 - .002 * t
        y = curve(z - .15)
        tip = max(0, (t - .92) / .08); lo = -h * .55 + tip * h * .95
        pts.append([(0, y + h * .45, z), (w / 2, y + h * .3, z), (w / 2, y + max(lo, -h * .1), z), (0, y + lo, z), (-w / 2, y + max(lo, -h * .1), z), (-w / 2, y + h * .3, z)])
    for a, b in zip(pts, pts[1:]):
        for j in range(6):
            mid = [(a[j][k] + a[(j + 1) % 6][k]) / 2 for k in range(3)]
            edge = j in (2, 3)
            m.face(a[j], a[(j + 1) % 6], b[(j + 1) % 6], b[j], 'Steel', '#e6ecf4' if edge else BLADE, (mid[0], mid[1] - curve(a[0][2] - .15), 0), cut=9)
    m.pole((0, 0, .128), (0, 0, .142), .04, seg=18, mat='Iron', col='#2f2b2a', smooth=False); m.ring(U(0, 0, .135), .039, .004, 'Steel', '#a88b4c', seg=18, sides=5, rot=(90, 0, 0), alpha=1)
    m.bar((0, 0, .142), (0, 0, .165), .012, .034, 'Steel', '#a88b4c', much=0)
    m.pole((0, .002, -.14), (0, 0, .13), .0165, .017, 10, 'Cloth', WRAP); m.pole((0, .002, -.15), (0, .002, -.135), .018, seg=10, mat='Steel', col='#a88b4c')
    for i in range(9):
        z = -.12 + i * .028
        for s in (-1, 1): m.bar((s * .0165, -.012, z), (s * .0165, .012, z + .014), .007, .004, 'Cloth', '#545a72', up=(1, 0, 0), much=0, ends=False); m.bar((s * .0165, .012, z), (s * .0165, -.012, z + .014), .007, .004, 'Cloth', '#545a72', up=(1, 0, 0), much=0, ends=False)
    return m


def Saya():
    """The sheath: its mouth at the middle, running ahead."""
    m = Model('Saya', 8)
    n = 9
    for i in range(n):
        z0, z1 = .72 * i / n, .72 * (i + 1) / n
        m.pole((0, curve(z0), z0), (0, curve(z1), z1), .0185, .0185, 9, 'Paint', LACQUER, caps=i in (0, n - 1), much=0)
    m.pole((0, 0, .0), (0, 0, .025), .021, seg=9, mat='Steel', col='#a88b4c'); m.pole((0, curve(.7), .7), (0, curve(.735), .735), .0205, .016, 9, 'Steel', '#a88b4c')
    for z in (.1, .125, .15): m.ring(U(0, curve(z), z), .02, .005, 'Cloth', RED, seg=10, sides=5, rot=(90, 0, 0), alpha=1)
    return m


def Bo():
    m = Model('Bo', 9)
    m.pole((0, 0, -.92), (0, 0, .92), .0165, seg=9, mat='Floor', col='#6d4a30', cut=.3)
    for s in (-1, 1):
        m.pole((0, 0, s * .8), (0, 0, s * .925), .0195, .0185, 9, 'Iron', IRON); m.pole((0, 0, s * .79), (0, 0, s * .8), .022, seg=9, mat='Steel', col='#a88b4c', smooth=False)
    m.pole((0, 0, -.17), (0, 0, .17), .0185, seg=9, mat='Cloth', col='#3b2a2a')
    return m


def Sai():
    m = Model('Sai', 10)
    m.pole((0, 0, .07), (0, 0, .46), .0095, .0025, 8, 'Steel', '#9aa3af', much=0)
    for s in (-1, 1): m.tube([U(0, 0, .068), U(s * .045, 0, .062), U(s * .07, 0, .09), U(s * .066, 0, .16), U(s * .078, 0, .2)], [.0085, .0085, .008, .006, .002], 'Steel', '#9aa3af', seg=7, smooth_path=4, alpha=1)
    m.pole((0, 0, -.07), (0, 0, .066), .0125, .0125, 9, 'Cloth', '#5a2424')
    for i in range(7): m.ring(U(0, 0, -.06 + i * .019), .0125, .003, 'Cloth', '#3a1717', seg=9, sides=4, rot=(90, 0, 0), alpha=1)
    m.ball(U(0, 0, -.082), .017, 'Steel', '#9aa3af', seg=9, alpha=1)
    return m


# ---------------------------------------------------------------- tools

def Kunai():
    m = Model('Kunai', 11)
    a = [(0, .0, .22), (.022, 0, .07), (0, .006, .06), (-.022, 0, .07), (0, -.006, .06)]
    for i, j in ((1, 2), (2, 3), (3, 4), (4, 1)):
        for tip in ((0, 0, .22), (0, 0, .035)): m.face(a[i], a[j], tip, tip, 'Steel', '#69717d', (a[i][0] + a[j][0], (a[i][1] + a[j][1]) * 8, 0))
    m.pole((0, 0, -.06), (0, 0, .045), .0075, seg=7, mat='Cloth', col='#3a3f52'); m.ring(U(0, 0, -.078), .0165, .004, 'Steel', '#69717d', seg=12, sides=5, alpha=1)
    return m


def Spike():
    m = Model('Spike', 12)
    for w in ((0, 1, 0), (.94, -.33, 0), (-.47, -.33, .82), (-.47, -.33, -.82)): m.pole((0, .03, 0), (w[0] * .085, .03 + w[1] * .085, w[2] * .085), .012, .001, 6, 'Steel', '#8a919c', much=0)
    return m


def Cracker():
    m = Model('Cracker', 13)
    for i in range(9):
        a = i * 2.4; r_ = .024 * math.sqrt(i); x, z = math.cos(a) * r_, math.sin(a) * r_; y = .008 * (i % 3)
        m.pole((x, y, z), (x, y + .1, z), .0125, seg=7, mat='Paint', col='#b5342c'); m.pole((x, y + .1, z), (x, y + .106, z), .013, seg=7, mat='Paint', col='#d9b25a', smooth=False)
    m.ring(U(0, .055, 0), .062, .004, 'Straw', ROPE, seg=12, sides=4, alpha=1); m.tube([U(0, .11, 0), U(.02, .15, 0), U(.05, .165, .01)], .003, 'Straw', ROPE, seg=4, alpha=1)
    return m


def Hook():
    m = Model('Hook', 14)
    m.pole((0, 0, -.1), (0, 0, .1), .011, seg=7, mat='Iron', col=IRON); m.ring(U(0, 0, -.115), .02, .006, 'Iron', IRON, seg=10, sides=5, alpha=1)
    for i in range(4):
        a = i * math.pi / 2; c, s = math.cos(a), math.sin(a)
        m.tube([U(0, 0, .09), U(c * .05, s * .05, .12), U(c * .1, s * .1, .08), U(c * .115, s * .115, .015)], [.01, .01, .009, .002], 'Iron', IRON, seg=6, smooth_path=3, alpha=1)
    return m


def Pipe():
    m = Model('Pipe', 15)
    m.pole((0, 0, -.08), (0, 0, .5), .013, seg=8, mat='Paint', col='#8d8347')
    for z in (.06, .22, .38): m.ring(U(0, 0, z), .0135, .003, 'Paint', '#5e5530', seg=9, sides=4, rot=(90, 0, 0), alpha=1)
    m.pole((0, 0, -.1), (0, 0, -.075), .02, .014, 9, 'Paint', LACQUER)
    return m


def Dart():
    m = Model('Dart', 16)
    m.pole((0, 0, 0), (0, 0, .1), .003, .0008, 5, 'Steel', BLADE); m.pole((0, 0, -.045), (0, 0, .005), .009, .003, 7, 'Cloth', '#9a2f3a')
    return m


def Bomb():
    m = Model('Bomb', 17)
    m.ball((0, 0, 0), .045, 'Straw', '#5c5348', seg=12, alpha=1)
    for r_ in ((0, 0, 0), (90, 0, 0), (90, 0, 90)): m.ring((0, 0, 0), .045, .004, 'Cloth', ROPE, seg=16, sides=4, rot=r_, alpha=1)
    m.tube([U(0, .04, 0), U(.01, .07, 0), U(.03, .085, 0)], .003, 'Straw', ROPE, seg=4, alpha=1)
    return m


def Log():
    """What is left of a double that has been cut down."""
    m = Model('Log', 18)
    m.pole((0, 0, 0), (0, 1.15, 0), .15, .135, 11, 'Wood', '#6b5038', cut=.3, caps=False, bend=(.03, 0, 0))
    for y0, y1 in ((-.004, 0), (1.15, 1.154)): m.pole((0, y0, 0), (0, y1, 0), .147 if y0 < 0 else .134, seg=11, mat='Wood', col='#c29a66', smooth=False)
    m.pole((.1, .7, .02), (.3, .95, .05), .04, .03, 7, 'Wood', '#6b5038'); m.ring(U(.01, .62, 0), .146, .012, 'Cloth', RED, seg=16, sides=5, alpha=1)
    return m


def Scrap():
    """A bit of paper and a bit of lath, for a door that comes apart."""
    m = Model('Scrap', 19)
    sheet(m, [(-.09, -.06, 0), (.07, -.08, .01), (.1, .05, -.01), (-.03, .09, .01)])
    m.part = 'Lath'; m.bar((-.16, 0, 0), (.16, .01, 0), .012, .018, col=TIMBER)
    return m


ALL = {f.__name__: f for f in (Shoji, ShojiBroken, DoorWood, LampFloor, LampHanging, LampStone, Katana, Saya, Bo, Sai, Kunai, Spike, Cracker, Hook, Pipe, Dart, Bomb, Log, Scrap)}
