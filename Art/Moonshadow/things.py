"""What moves: doors, lanterns, weapons and tools. Doors stand on the middle of their foot. Weapons lie along z (their point ahead, a
blade's edge down) with the hand at the middle."""
from base import *

LACQUER, WRAP, BLADE = '#1b1a20', '#2b2f3f', '#c4ccd6'


def frame(m, broken=False):
    """A paper door: a metre by two, a board at the foot. The laths are painted on the paper (see Shoji in textures.py)."""
    r = np.random.default_rng(5)
    for s in (-1, 1): m.block((s * .5 - (.045 if s > 0 else 0), 0, -.02), (s * .5 + (.045 if s < 0 else 0), 2, .02), 'Wood', TIMBER, cut=3)
    for y0, y1 in ((0, .05), (.29, .335), (1.95, 2)): m.block((-.46, y0, -.018), (.46, y1, .018), 'Wood', TIMBER, skip='we', cut=3)
    m.block((-.46, .05, -.007), (.46, .3, .007), 'Boards', BOARD, skip='webt', cut=3)
    if not broken: return
    for x in (-.23, 0, .23):  # what is left of them
        for a, b in ((.33, .33 + r.uniform(.08, .5)), (1.955 - r.uniform(.08, .5), 1.955)): m.bar((x, a, 0), (x + r.uniform(-.05, .05) * (a < 1), b, r.uniform(-.06, .06)), .02, .02, col=TIMBER)
    for i in range(1, 7):
        y = .335 + 1.62 * i / 7
        for s in (-1, 1): m.bar((s * .46, y, 0), (s * (.46 - r.uniform(.04, .3)), y + r.uniform(-.04, .04), r.uniform(-.07, .07)), .02, .02, col=TIMBER)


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
    for i in range(16):
        t = r.uniform(0, 4); k = t % 1; side = int(t); w, l = r.uniform(.07, .15), r.uniform(.1, .34)
        x, y = [(-.467, .36 + 1.56 * k), (.467, .36 + 1.56 * k), (-.44 + .88 * k, .335), (-.44 + .88 * k, 1.955)][side]
        o = [(1, 0), (-1, 0), (0, 1), (0, -1)][side]; s = (o[1], o[0])
        tip = (x + o[0] * l + r.uniform(-.05, .05), y + o[1] * l * (.7 if side == 2 else 1) - .05, r.uniform(-.1, .1))
        sheet(m, [(x - s[0] * w, y - s[1] * w, 0), (x + s[0] * w, y + s[1] * w, 0), tip])
    return m


def DoorWood():
    m = Model('DoorWood', 3)
    m.block((-.46, .03, -.016), (.46, 1.97, .016), 'Boards', BOARD, much=.1, cut=3, skip='webt')
    for y in (.05, 1.0, 1.95): m.block((-.46, y - .05, -.03), (.46, y + .05, .03), 'Wood', TIMBER, cut=3, skip='we')
    for s in (-1, 1): m.block((s * .5 - (.06 if s > 0 else 0), 0, -.031), (s * .5 + (.06 if s < 0 else 0), 2, .031), 'Wood', TIMBER, cut=3)
    m.block((-.07, .94, -.04), (.07, 1.09, .04), 'Iron', IRON)
    return m


# ---------------------------------------------------------------- lanterns: the light is at the middle of LampFloor's paper, 0.42 up

def LampFloor():
    m = Model('LampFloor', 4)
    w, y0, y1 = .15, .2, .66
    m.block((-.2, .04, -.2), (.2, .08, .2), 'Paint', LACQUER)
    for a in (-1, 1):
        for b in (-1, 1): m.block((a * w - .015, 0, b * w - .015), (a * w + .015, y1 + .03, b * w + .015), 'Paint', LACQUER, skip='b')
    for s in (-1, 1):
        for y in (y0, y1): m.block((-w, y - .015, s * w - .013), (w, y + .015, s * w + .013), 'Paint', LACQUER, skip='we'); m.block((s * w - .013, y - .015, -w), (s * w + .013, y + .015, w), 'Paint', LACQUER, skip='ns')
        m.face((-w, y0, s * (w - .004)), (w, y0, s * (w - .004)), (w, y1, s * (w - .004)), (-w, y1, s * (w - .004)), 'Lamp', '#ffd9a0', (0, 0, s)); m.face((s * (w - .004), y0, -w), (s * (w - .004), y0, w), (s * (w - .004), y1, w), (s * (w - .004), y1, -w), 'Lamp', '#ffd9a0', (s, 0, 0))
    for a, b in (((-w, y1, 0), (-w * .5, y1 + .17, 0)), ((-w * .5, y1 + .17, 0), (w * .5, y1 + .17, 0)), ((w * .5, y1 + .17, 0), (w, y1, 0))): m.bar(a, b, .018, .018, 'Paint', LACQUER)
    return m


def LampHanging():
    m = Model('LampHanging', 5)
    m.lathe([(.1, -.2), (.16, -.12), (.18, 0), (.16, .12), (.1, .2)], 'Lamp', '#ffb380', seg=8, caps=False, alpha=1, smooth=50)
    for y in (-.2, .2): m.pole((0, y - .02, 0), (0, y + .03, 0), .11, seg=8, mat='Paint', col=LACQUER, smooth=False)
    m.pole((0, .22, 0), (0, .3, 0), .012, seg=3, mat='Iron', col=IRON, caps=False)
    m.pole((0, -.38, 0), (0, -.215, 0), .02, .01, 3, 'Cloth', RED)
    return m


def LampStone():
    """Only its window: the lantern itself stands in the village."""
    m = Model('LampStone', 6)
    for s in (-1, 1):
        m.face((-.12, -.15, s * .125), (.12, -.15, s * .125), (.12, .12, s * .125), (-.12, .12, s * .125), 'Lamp', '#ffd29a', (0, 0, s)); m.face((s * .125, -.15, -.12), (s * .125, -.15, .12), (s * .125, .12, .12), (s * .125, .12, -.12), 'Lamp', '#ffd29a', (s, 0, 0))
    return m


def LampAfloat():
    """A paper lantern set adrift on a bit of wood. Its foot is .26 below the middle of it."""
    m = Model('LampAfloat', 16)
    m.block((-.2, -.27, -.2), (.2, -.19, .2), 'Wood', TIMBER)
    w = .14
    for x, z in ((0, 1), (1, 0), (0, -1), (-1, 0)):
        P = lambda u, y: (x * w + z * u, y, z * w - x * u)
        m.face(P(-w, -.19), P(w, -.19), P(w, .16), P(-w, .16), 'Lamp', '#ffc27a', (x, 0, z))
        m.block([min(a, b) for a, b in zip(P(w - .012, -.19), P(w + .012, .18))], [max(a, b) + .012 for a, b in zip(P(w - .012, -.19), P(w + .012, .18))], 'Paint', LACQUER, skip='b')
    return m


# ---------------------------------------------------------------- weapons

def curve(z): return .03 * (z / .7) ** 2  # how far a katana bends back, towards y


def Katana():
    m = Model('Katana', 7)
    n = 5; pts = []
    for i in range(n + 1):
        z = .15 + .7 * i / n; t = i / n
        h, w = .036 - .008 * t, .011 - .004 * t
        y = curve(z - .15)
        if i == n: pts.append([(0, y + h * .45, z)] * 4); break
        pts.append([(0, y + h * .5, z), (w / 2, y + h * .1, z), (0, y - h * .6, z), (-w / 2, y + h * .1, z)])
    for a, b in zip(pts, pts[1:]):
        for j in range(4):
            mid = [(a[j][k] + a[(j + 1) % 4][k]) / 2 for k in range(3)]
            m.face(a[j], a[(j + 1) % 4], b[(j + 1) % 4], b[j], 'Steel', '#eef3f9' if j in (1, 2) else BLADE, (mid[0], (mid[1] - curve(a[0][2] - .15)) * .3, 0), cut=9)
    m.pole((0, 0, .125), (0, 0, .145), .045, seg=6, mat='Steel', col='#a88b4c', smooth=False)
    m.pole((0, .002, -.15), (0, 0, .13), .02, .02, 5, 'Cloth', WRAP)
    for z in (-.12, -.06, 0, .06): m.pole((0, 0, z), (0, 0, z + .025), .022, seg=5, mat='Cloth', col='#6a7292', caps=False)
    return m


def Saya():
    """The sheath: its mouth at the middle, running ahead."""
    m = Model('Saya', 8)
    n = 4
    for i in range(n):
        z0, z1 = .72 * i / n, .72 * (i + 1) / n
        m.pole((0, curve(z0), z0), (0, curve(z1), z1), .022, .022, 5, 'Paint', LACQUER, caps=i in (0, n - 1), much=0)
    m.pole((0, 0, .0), (0, 0, .03), .026, seg=5, mat='Steel', col='#a88b4c'); m.pole((0, curve(.69), .69), (0, curve(.735), .735), .025, .02, 5, 'Steel', '#a88b4c')
    m.pole((0, curve(.1), .1), (0, curve(.16), .16), .027, seg=5, mat='Cloth', col=RED)
    return m


def Bo():
    m = Model('Bo', 9)
    m.pole((0, 0, -.8), (0, 0, .8), .02, seg=5, mat='Wood', col='#7d5636', cut=.9, caps=False)
    for s in (-1, 1): m.pole((0, 0, s * .79), (0, 0, s * .925), .025, .023, 5, 'Iron', '#6b6f78')
    m.pole((0, 0, -.17), (0, 0, .17), .023, seg=5, mat='Cloth', col='#4b3030', caps=False)
    return m


def Sai():
    m = Model('Sai', 10)
    m.pole((0, 0, .06), (0, 0, .46), .013, .004, 4, 'Steel', '#a7b0bc', much=0)
    for s in (-1, 1):
        for a, b, r0, r1 in (((0, 0, .066), (s * .066, 0, .074), .012, .012), ((s * .066, 0, .074), (s * .074, 0, .2), .012, .004)): m.pole(a, b, r0, r1, 4, 'Steel', '#a7b0bc', much=0)
    m.pole((0, 0, -.07), (0, 0, .066), .016, .016, 5, 'Cloth', '#6a2a2a'); m.pole((0, 0, -.095), (0, 0, -.068), .016, .02, 5, 'Steel', '#a7b0bc')
    return m


# ---------------------------------------------------------------- tools

def Kunai():
    m = Model('Kunai', 11)
    a = [(.026, 0, .07), (0, .01, .06), (-.026, 0, .07), (0, -.01, .06)]
    for i in range(4):
        j = (i + 1) % 4
        for tip in ((0, 0, .22), (0, 0, .035)): m.face(a[i], a[j], tip, tip, 'Steel', '#7a838f', (a[i][0] + a[j][0], (a[i][1] + a[j][1]) * 8, 0))
    m.pole((0, 0, -.06), (0, 0, .045), .011, seg=4, mat='Cloth', col='#4a5068', caps=False); m.ring(U(0, 0, -.078), .02, .007, 'Steel', '#7a838f', seg=6, alpha=1)
    return m


def Spike():
    m = Model('Spike', 12)
    for w in ((0, 1, 0), (.94, -.33, 0), (-.47, -.33, .82), (-.47, -.33, -.82)): m.pole((0, .03, 0), (w[0] * .09, .03 + w[1] * .09, w[2] * .09), .016, .001, 3, 'Steel', '#99a1ad', much=0)
    return m


def Cracker():
    m = Model('Cracker', 13)
    for i in range(5):
        a = i * 1.257; x, z = math.cos(a) * .033, math.sin(a) * .033; y = .01 * (i % 3)
        m.pole((x, y, z), (x, y + .1, z), .02, seg=5, mat='Paint', col='#c23a30', smooth=False)
    m.pole((0, .045, 0), (0, .065, 0), .058, seg=6, mat='Straw', col=ROPE, caps=False); m.pole((0, .1, 0), (.045, .165, .01), .006, seg=3, mat='Straw', col=ROPE)
    return m


def Hook():
    m = Model('Hook', 14)
    m.pole((0, 0, -.12), (0, 0, .1), .014, seg=4, mat='Iron', col='#5c6069')
    for i in range(4):
        a = i * math.pi / 2; c, s = math.cos(a), math.sin(a)
        m.pole((0, 0, .09), (c * .085, s * .085, .11), .013, .012, 3, 'Iron', '#5c6069'); m.pole((c * .085, s * .085, .11), (c * .115, s * .115, .015), .012, .002, 3, 'Iron', '#5c6069')
    return m


def Pipe():
    m = Model('Pipe', 15)
    m.pole((0, 0, -.08), (0, 0, .5), .017, seg=5, mat='Paint', col='#9a8f4e')
    for z in (.06, .22, .38): m.pole((0, 0, z - .008), (0, 0, z + .008), .021, seg=5, mat='Paint', col='#5e5530', caps=False)
    m.pole((0, 0, -.1), (0, 0, -.075), .026, .018, 5, 'Paint', LACQUER)
    return m


def Dart():
    m = Model('Dart', 16)
    m.pole((0, 0, 0), (0, 0, .1), .005, .001, 3, 'Steel', BLADE); m.pole((0, 0, -.045), (0, 0, .005), .013, .004, 4, 'Cloth', '#b03845')
    return m


def Bomb():
    m = Model('Bomb', 17)
    m.ball((0, 0, 0), .047, 'Straw', '#6c6255', alpha=1)
    m.pole((0, -.008, 0), (0, .008, 0), .049, seg=6, mat='Cloth', col=ROPE, caps=False); m.pole((0, .04, 0), (.025, .085, 0), .006, seg=3, mat='Straw', col=ROPE)
    return m


def Log():
    """What is left of a double that has been cut down."""
    m = Model('Log', 18)
    m.pole((0, 0, 0), (0, 1.15, 0), .15, .135, 7, 'Wood', '#6b5038', cut=1.2, caps=False)
    for y0, y1 in ((-.004, 0), (1.15, 1.154)): m.pole((0, y0, 0), (0, y1, 0), .147 if y0 < 0 else .134, seg=7, mat='Wood', col='#c29a66', smooth=False)
    m.pole((.1, .7, .02), (.3, .95, .05), .04, .03, 5, 'Wood', '#6b5038'); m.pole((0, .59, 0), (0, .66, 0), .155, .152, 7, 'Cloth', RED, caps=False)
    return m


def Scrap():
    """A bit of paper and a bit of lath, for a door that comes apart."""
    m = Model('Scrap', 19)
    sheet(m, [(-.09, -.06, 0), (.07, -.08, .01), (.1, .05, -.01), (-.03, .09, .01)])
    m.part = 'Lath'; m.bar((-.16, 0, 0), (.16, .01, 0), .02, .022, col=TIMBER)
    return m


ALL = {f.__name__: f for f in (Shoji, ShojiBroken, DoorWood, LampFloor, LampHanging, LampStone, LampAfloat, Katana, Saya, Bo, Sai, Kunai, Spike, Cracker, Hook, Pipe, Dart, Bomb, Log, Scrap)}
