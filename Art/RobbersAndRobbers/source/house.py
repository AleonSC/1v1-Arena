"""The mansion, its ten rooms, the two thieves and the guards, and who can see what. The looks only say what it's made of and how it's drawn."""
from kit import *
H = 1.3  # the walls are cut off at this height, like a doll's house without its roof
ROOMS = dict(kitchen=(-12, 3, -6, 8), dining=(-6, 3, 0, 8), library=(0, 3, 6, 8), bedroom=(6, 3, 12, 8), gallery=(-12, -2.5, -3, 3), vault=(-3, -2.5, 3, 3), music=(3, -2.5, 12, 3),
             living=(-12, -8, -5, -2.5), hall=(-5, -8, 3.5, -2.5), billiards=(3.5, -8, 12, -2.5))
NAMES = dict(kitchen='Kitchen', dining='Dining room', library='Library', bedroom='Master bedroom', gallery='Gallery', vault='Vault', music='Music room', living='Living room', hall='Grand hall', billiards='Billiards')
# Doors: ('x' or 'y': which way the wall is fixed, where, from, to)
DOORS = [('x', -5, -6.3, -4.1), ('x', 3.5, -6.0, -4.6), ('y', -2.5, -10.2, -8.8), ('y', 3, -10.2, -8.9), ('y', 3, -5.0, -3.8), ('x', -6, 5.0, 6.3), ('x', 0, 5.0, 6.3), ('x', 6, 5.0, 6.3), ('y', -2.5, 8.0, 9.3), ('y', 3, 4.0, 5.3),
         ('y', 3, 9.0, 10.3), ('y', -8, -1.7, 0.1), ('x', -12, -0.4, 0.9), ('x', 12, 0, 1.3)]


def room_of(x, y):
    for n, (a, b, c, d) in ROOMS.items():
        if a < x < c and b < y < d: return n
    return 'outside'


def wall_lines():
    """Every piece of wall between two doors or corners: (axis, where, from, to)."""
    out = []
    for ax in 'xy':
        i = 0 if ax == 'x' else 1; at_ = sorted({r[i] for r in ROOMS.values()} | {r[i + 2] for r in ROOMS.values()})
        for c in at_:
            cuts = {v for r in ROOMS.values() if c in (r[i], r[i + 2]) for v in (r[1 - i], r[3 - i])}; doors = [(a, b) for k, w, a, b in DOORS if k == ax and w == c]
            cuts = sorted(cuts | {v for d in doors for v in d})
            for a, b in zip(cuts, cuts[1:]):
                m = (a + b) / 2; sides = [room_of(*((c - .1, m) if ax == 'x' else (m, c - .1))), room_of(*((c + .1, m) if ax == 'x' else (m, c + .1)))]
                if sides[0] == sides[1] or any(p <= m <= q for p, q in doors): continue
                out.append((ax, c, a, b, sides))
    return out


WALLS = wall_lines()


def sight(px, py, look=None, wide=360, far=60, n=4096):
    """A function that says which spots can be seen from px, py: 1 or 0, past no wall."""
    a = np.linspace(-math.pi, math.pi, n, endpoint=False); dx, dy = np.cos(a), np.sin(a); d = np.full(n, float(far))
    for ax, c, p, q, _ in WALLS:
        u, v, pu, pv = (dx, dy, px, py) if ax == 'x' else (dy, dx, py, px)
        with np.errstate(all='ignore'): t = (c - pu) / u; hit = pv + v * t
        ok = (t > 1e-6) & (hit >= p - .12) & (hit <= q + .12); d = np.where(ok & (t < d), t, d)
    if wide < 360: off = np.abs((a - math.radians(look) + math.pi) % math.tau - math.pi); d = np.where(off < math.radians(wide / 2), d, 0)
    def see(x, y, nor=None, soft=.16):
        if nor is not None: up = np.abs(nor[..., 2]) > .7; x, y, soft = x + np.where(up, 0, nor[..., 0] * .14), y + np.where(up, 0, nor[..., 1] * .14), np.where(up, soft, .03)
        r = np.hypot(x - px, y - py); k = np.rint((np.arctan2(y - py, x - px) + math.pi) / math.tau * n).astype(int) % n; return (r <= d[k] + soft).astype(np.float32)
    see.d, see.a, see.p = d, a, (px, py); return see


def walls():
    t = .11
    for ax, c, a, b, (lo, hi) in WALLS:
        group(); names = ['wall:' + lo, 'wall:' + hi, 'trim']
        # walls that run along x fill the corners; the others stop a hair lower, so no two tops share a spot
        ends = {e for k, w, p, q, _ in WALLS if k == ax and w == c for e in (p, q) if sum(e in (p2, q2) for k2, w2, p2, q2, _ in WALLS if k2 == ax and w2 == c) == 1 and not any(k2 == ax and w2 == c and e in (p2, q2) for k2, w2, p2, q2 in DOORS)}
        A, B, z, cap = (a, b, H - .012, .288) if ax == 'x' else (a - t * (a in ends), b + t * (b in ends), H, .30)
        def P(u, v, h): return (c + v, u, h) if ax == 'x' else (u, c + v, h)
        v = [P(A, -t, 0), P(B, -t, 0), P(B, -t, z), P(A, -t, z), P(A, t, 0), P(B, t, 0), P(B, t, z), P(A, t, z)]
        mesh(v, [(0, 1, 2, 3), (5, 4, 7, 6), (1, 5, 6, 2), (4, 0, 3, 7), (3, 2, 6, 7)], names, False, 0, None, [0, 1, 2, 2, 2])
        for s in (-1, 1):
            if (lo if s < 0 else hi) != 'outside': box(*P((A + B) / 2, s * (t + .015), 0), *((.05, B - A, .13) if ax == 'x' else (B - A, .05, .13)), 'trim', bevel=.01)
        box(*P((A + B) / 2, 0, z), *((cap, B - A, .07) if ax == 'x' else (B - A, cap, .07)), 'walltop', bevel=0)
    for ax, c, a, b in DOORS:
        for e in (a, b):
            group(); x, y = (c, e) if ax == 'x' else (e, c); box(x, y, 0, .34, .34, H + .12, 'trim', bevel=.03); ball((x, y, H + .2), .11, 'trim')
    group(); [box((a + c) / 2, (b + d) / 2, -.12, c - a, d - b, .12, 'floor:' + n, bevel=0) for n, (a, b, c, d) in ROOMS.items()]


def frame(x, y, w, h, z=.35, art='art1', south=True):
    group(); s = -1 if south else 1; box(x, y + s * .04, z, w, .08, h, 'gold', bevel=.025); box(x, y + s * .075, z + .07, w - .14, .05, h - .14, art, bevel=0)


def window(x, y, w=1.3):
    group(); box(x, y, .42, w, .10, .74, 'trim', bevel=.02); box(x, y - .04, .49, w - .16, .06, .60, 'window', bevel=0); box(x, y - .07, .49, .05, .05, .60, 'trim', bevel=0); box(x, y - .07, .77, w - .16, .05, .05, 'trim', bevel=0)
    for s in (-1, 1): box(x + s * (w / 2 + .09), y - .10, .02, .24, .12, 1.2, 'curtain', bevel=.05)


def rug(x, y, w, d, what='rug', rim='rugrim', round_=False):
    group()
    if round_: cyl(x, y, .0, w, .03, rim, seg=64); cyl(x, y, .01, w - .14, .035, what, seg=64); cyl(x, y, .02, w * .45, .032, rim, seg=64); cyl(x, y, .025, w * .38, .034, what, seg=64)
    else: box(x, y, 0, w, d, .03, rim); box(x, y, .01, w - .24, d - .24, .035, what); box(x, y, .02, w - .55, d - .55, .032, rim); box(x, y, .025, w - .65, d - .65, .034, what)


def chair(x, y, rot, seat='velvet', wood='wood'):
    group()
    with at(x, y, 0, rot):
        for i in (-1, 1):
            for j in (-1, 1): rod((i * .17, j * .17, 0), (i * .17, j * .17, .42), .025, wood)
        box(0, 0, .40, .44, .44, .09, seat, bevel=.04); box(-.2, 0, .48, .06, .42, .52, wood, bevel=.05); box(-.165, 0, .56, .05, .32, .36, seat, bevel=.04)


def armchair(x, y, rot, what='velvet'):
    group()
    with at(x, y, 0, rot):
        box(0, 0, .08, .8, .84, .32, what, bevel=.08); box(.05, 0, .36, .6, .52, .14, what, bevel=.06); box(-.32, 0, .2, .22, .84, .75, what, bevel=.1)
        for s in (-1, 1): box(.05, s * .36, .2, .7, .18, .42, what, bevel=.08)


def sofa(x, y, rot, what='velvet', w=2.4):
    group()
    with at(x, y, 0, rot):
        box(0, 0, .08, .9, w, .32, what, bevel=.08); box(-.36, 0, .2, .24, w, .72, what, bevel=.1)
        for s in (-1, 1): box(0, s * (w / 2 - .1), .2, .86, .2, .42, what, bevel=.09)
        for i in range(3): box(.08, (i - 1) * (w - .4) / 3, .38, .66, (w - .46) / 3, .13, what, bevel=.05)
        box(-.1, w * .3, .5, .16, .42, .36, 'cushion', 12, .08, -20)


def palm(x, y, s=1.0, seed=0):
    group(); r = np.random.default_rng(seed)
    with at(x, y, 0, seed * 40, s):
        lathe([(.16, 0), (.25, .36), (.28, .38), (.28, .44), (.2, .44)], 'pot')
        for i in range(9):
            a = math.tau * i / 9 + r.uniform(-.2, .2); L = r.uniform(.55, .8); top = r.uniform(.5, .85); v, f = [], []; n = 7
            for k in range(n):
                t = k / (n - 1); R = L * t; z = .42 + top * math.sin(t * 2.1) - .1 * t; w = .13 * math.sin(math.pi * min(t * .9 + .08, 1)) + .006
                for s_ in (-1, 0, 1): v.append((R * math.cos(a) - s_ * w * math.sin(a), R * math.sin(a) + s_ * w * math.cos(a), z - abs(s_) * .03))
            for k in range(n - 1): f += [(3 * k + j, 3 * k + j + 1, 3 * k + j + 4, 3 * k + j + 3) for j in range(2)]
            mesh(v, f, 'leaf')


def lamp_(x, y, tall=True):
    group(); z = 1.25 if tall else .0
    if tall: cyl(x, y, 0, .18, .04, 'gold'); rod((x, y, 0), (x, y, 1.2), .02, 'gold')
    lathe([(.24, 0), (.14, .3)], 'shade', x, y, z)


def table_lamp(x, y, z): group(); lathe([(.08, 0), (.09, .03), (.03, .06), (.07, .16), (.02, .26)], 'gold', x, y, z); lathe([(.17, 0), (.1, .2)], 'shade', x, y, z + .24)


def armor(x, y, rot, fallen=False):
    group()
    with at(x, y, 0, rot):
        box(0, 0, 0, .62, .62, .16, 'wooddark', bevel=.03)
        if fallen: return
        for s in (-1, 1):
            limb((0, s * .12, .28), (0, s * .11, .8), .075, .09, 'steel'); ball((.05, s * .12, .22), (.14, .07, .06), 'steel'); limb((0, s * .27, 1.28), (.05, s * .33, .98), .08, .065, 'steel'); ball((0, s * .25, 1.32), (.13, .12, .11), 'steel'); ball((.12, s * .28, .9), .07, 'steel')
        lathe([(.17, .78), (.19, .92), (.15, 1.0), (.24, 1.25), (.2, 1.38), (.08, 1.42)], 'steel', squash=1.05); helmet((0, 0, 1.58)); rod((.16, .3, .16), (.16, .3, 1.95), .02, 'wood'); lathe([(.001, 0), (.09, .1), (.001, .38)], 'steel', .16, .3, 1.92, squash=.3)


def helmet(c, m=None):
    M_ = Matrix.Translation(c) @ (m or Matrix()); T.append(T[-1] @ M_)
    ball((0, 0, 0), (.17, .15, .19), 'steel'); box(.12, 0, -.03, .12, .2, .035, 'black', bevel=.005); box(.13, 0, -.10, .1, .14, .02, 'black', bevel=.004); limb((-.05, 0, .19), (-.24, 0, .26), .04, .06, 'plume'); limb((-.24, 0, .26), (-.36, 0, .1), .06, .03, 'plume'); T.pop()


def plinth(x, y, top='bust'):
    group(); box(x, y, 0, .52, .52, .08, 'marble'); box(x, y, .08, .4, .4, .62, 'marble'); box(x, y, .7, .5, .5, .07, 'marble')
    if top == 'bust': limb((x, y, .85), (x, y, 1.02), .14, .07, 'marble'); ball((x, y, 1.2), (.12, .11, .16), 'marble'); ball((x, y - .12, 1.18), (.03, .04, .04), 'marble')
    if top == 'vase': vase(x, y, .77)
    if top == 'egg': lathe([(.07, 0), (.03, .05), (.05, .08)], 'gold', x, y, .77); ball((x, y, 1.0), (.12, .12, .17), 'jewel'); ring((x, y, 1.0), .12, .014, 'gold')


def vase(x, y, z, s=1.0, what='china', m=None):
    lathe([(.07 * s, 0), (.13 * s, .14 * s), (.12 * s, .22 * s), (.045 * s, .3 * s), (.07 * s, .37 * s)], what, x, y, z, m=m)


def clock(x, y, rot):
    group()
    with at(x, y, 0, rot): box(0, 0, 0, .36, .5, .4, 'wooddark'); box(0, 0, .4, .28, .38, .8, 'wood'); box(0, 0, 1.2, .38, .54, .5, 'wooddark', bevel=.05); cyl(.18, 0, 1.45, .19, .03, 'white', m=Matrix.Rotation(math.pi / 2, 4, 'Y')); rod((.225, 0, 1.45), (.225, 0, 1.58), .012, 'black'); rod((.225, 0, 1.45), (.225, .09, 1.49), .012, 'black'); box(.15, 0, .5, .02, .22, .6, 'black', bevel=0); cyl(.17, 0, .62, .07, .02, 'gold', m=Matrix.Rotation(math.pi / 2, 4, 'Y'))


def furnish():
    rnd = np.random.default_rng(4)
    # Grand hall
    rug(-.8, -5.4, 1.75, 0, round_=True); rug(-.8, -7.2, 1.5, 1.5, 'runner', 'runnerrim')
    group(); r = Matrix.Rotation(math.pi / 2, 4, 'X')   # the vault's door
    cyl(0, -2.58, .92, 1.0, .16, 'steeldark', m=r, seg=48); cyl(0, -2.70, .92, .84, .14, 'steel', m=r, seg=48); ring((0, -2.86, .92), .84, .04, 'steeldark', r); ring((0, -2.98, .92), .30, .035, 'gold', r); cyl(0, -2.82, .92, .11, .2, 'gold', m=r)
    for i in range(6): a = math.tau * i / 6; rod((0, -2.98, .92), (.42 * math.cos(a), -2.98, .92 + .42 * math.sin(a)), .022, 'gold')
    for i in range(12): a = math.tau * (i + .5) / 12; ball((.68 * math.cos(a), -2.85, .92 + .68 * math.sin(a)), .05, 'gold', 12)
    armor(-2.2, -3.05, -90); armor(2.0, -3.05, -90); clock(-4.2, -2.85, -90); palm(2.8, -7.05, .95, 1); palm(-4.3, -7.05, .95, 2)
    group(); box(-3.35, -6.95, .0, .5, 1.5, .72, 'wood', bevel=.03); box(-3.35, -6.95, .72, .6, 1.62, .06, 'marble'); table_lamp(-3.35, -7.4, .78)
    chair(2.75, -6.6, 140); frame(-3.2, -2.62, .8, .62, .5, 'art2'); frame(1.15 + 1.9, -2.62, .5, .62, .5, 'art3')
    # Living room
    rug(-8.7, -5.3, 3.8, 2.7, 'rug2', 'rugrim2'); sofa(-8.6, -7.35, 90, 'sofa'); armchair(-11.2, -5.0, 0, 'sofa'); palm(-5.8, -7.05, .9, 3); lamp_(-10.5, -7.4)
    group(); slab([(-9.7 + .75 * math.cos(a) * (1 + .25 * math.cos(2 * a + .6)), -5.85 + .42 * math.sin(a)) for a in np.linspace(0, math.tau, 24, False)], .34, .06, 'wood'); [rod((-9.7 + i * .4, -5.85 + j * .2, .35), (-9.7 + i * .5, -5.85 + j * .27, 0), .022, 'gold') for i in (-1, 1) for j in (-1, 1)]
    group(); box(-6.6, -2.85, 0, 1.7, .46, 1.15, 'marble', bevel=.03); box(-6.6, -3.07, 0, .95, .12, .72, 'black'); box(-6.6, -2.9, 1.15, 1.95, .62, .08, 'marble'); [limb((-6.6 + d - .2, -3.05, .1), (-6.6 + d + .2, -3.0, .16), .05, .05, 'ember') for d in (-.12, .1)]
    group(); box(-11.55, -3.2, 0, .5, 1.0, .5, 'wood'); box(-11.5, -3.2, .5, .5, .8, .56, 'wooddark', bevel=.06); box(-11.24, -3.26, .57, .04, .56, .42, 'screen', bevel=.03); [rod((-11.5, -3.2, 1.05), (-11.5 + .1, -3.2 + s * .3, 1.55), .012, 'gold') for s in (-1, 1)]
    # Billiards
    rug(8, -5.5, 4.2, 3.2, 'rug3', 'rugrim3'); group(); box(8, -5.5, .45, 2.9, 1.65, .28, 'wooddark', bevel=.06); box(8, -5.5, .66, 2.55, 1.3, .085, 'felt', bevel=.01); [cyl(8 + i * 1.2, -5.5 + j * .6, 0, .07, .46, 'wood', .1) for i in (-1, 1) for j in (-1, 1)]
    for i, j in ((1.3, .7), (-1.3, .7), (1.3, -.7), (-1.3, -.7), (0, .72), (0, -.72)): cyl(8 + i, -5.5 + j, .70, .075, .045, 'black')
    for i in range(9): ball((8 + rnd.uniform(-1.0, 1.0), -5.5 + rnd.uniform(-.5, .5), .80), .055, ('white', 'ballA', 'ballB', 'gold')[i % 4], 12)
    rod((7.2, -5.9, .82), (8.6, -4.5, .82), .02, 'wood'); group(); box(11.3, -5.4, 0, .6, 2.6, .95, 'wood', bevel=.03); box(11.25, -5.4, .95, .8, 2.75, .07, 'marble'); [chair(10.45, -6.3 + i * .9, 0, 'velvet') for i in range(3)]
    group(); [lathe([(.05, 0), (.05, .2), (.018, .26), (.018, .34)], ('bottleA', 'bottleB')[i % 2], 11.35, -6.4 + i * .3, 1.02) for i in range(5)]; frame(5.6, -2.62, 1.2, .72, .42, 'art4'); palm(4.3, -7.05, .9, 4); frame(10.6, -2.62, .9, .7, .42, 'art1')
    # Gallery
    rug(-7.5, .1, 6.6, 1.3, 'runner', 'runnerrim')
    for i, (x, w) in enumerate(((-11.2, .9), (-7.9, 1.5), (-6.2, 1.0))): frame(x, 2.88, w, .82, .36, f'art{i + 1}')
    for x, y, t in ((-10.9, 1.9, 'bust'), (-7.0, 1.9, 'egg'), (-5.6, -1.8, 'vase'), (-11.2, -1.7, 'vase'), (-7.7, -1.8, 'bust')): plinth(x, y, t)
    armor(-3.6, .9, 180); armor(-3.6, -1.3, 180); group(); box(-8.9 + .2, .1, .3, 1.5, .5, .12, 'velvet', bevel=.05); [rod((-8.7 + i * .6, .1 + j * .15, 0), (-8.7 + i * .6, .1 + j * .15, .3), .03, 'gold') for i in (-1, 1) for j in (-1, 1)]
    # Vault
    group(); cyl(0, .3, 0, .75, .12, 'steeldark', seg=48); cyl(0, .3, .12, .42, .7, 'steel', seg=48); cyl(0, .3, .82, .52, .07, 'gold', seg=48); box(0, .3, .89, .5, .5, .1, 'velvet', bevel=.04)
    group(); lathe([(.001, 0), (.27, .27), (.19, .39)], 'jewel', 0, .3, .98, seg=8, smooth=False)
    for s in (-1, 1):
        group(); box(s * 2.55, .3, 0, .6, 4.6, 1.2, 'steel', bevel=.02); [box(s * 2.24, -1.7 + i * .5, .08 + k * .28, .04, .44, .24, 'steeldark', bevel=.01) for i in range(9) for k in range(4)]
        group(); [box(s * 1.4 + (i - 1) * .27, 2.45 - k * .0, k * .13, .24, .5, .12, 'gold', bevel=.02) for k in range(3) for i in range(3 - k + 0)]
    # Music room
    rug(7.6, .2, 4.4, 3.4, 'rug2', 'rugrim2'); group(); p = [(0, -.7), (0, .7), (.9, .72), (1.5, .45), (2.0, .4), (2.25, 0), (2.1, -.45), (1.6, -.7)]
    with at(6.6, .4, 0, 0): slab(p, .62, .28, 'piano', .03); box(-.16, 0, .56, .4, 1.36, .2, 'piano', bevel=.03); box(-.2, 0, .745, .26, 1.16, .04, 'white', bevel=.005); [box(-.14, -.53 + i * .0775, .78, .14, .04, .025, 'black', bevel=0) for i in range(14) if i % 7 not in (2, 6)]; [cyl(*q, 0, .06, .62, 'piano') for q in ((.1, -.5), (.1, .5), (1.8, 0))]
    with at(6.6, .4, .92, 0, 1, 0, -50 + 100): mesh([(x, y - .72, 0) for x, y in p] + [(x, y - .72, .04) for x, y in p], [tuple(range(7, -1, -1)), tuple(range(8, 16))] + [(i, (i + 1) % 8, 8 + (i + 1) % 8, 8 + i) for i in range(8)], 'piano', False) if False else None
    group(); box(5.85, .4, .36, .4, .8, .12, 'velvet', bevel=.04); [rod((5.85 + i * .14, .4 + j * .3, 0), (5.85 + i * .14, .4 + j * .3, .36), .025, 'piano') for i in (-1, 1) for j in (-1, 1)]
    group(); limb((10.6, 1.9, .1), (10.6, 1.9, 1.7), .06, .05, 'gold'); limb((10.6, 1.9, 1.7), (11.2, 1.9, 1.45), .05, .04, 'gold'); limb((11.2, 1.9, 1.45), (11.35, 1.9, .5), .045, .07, 'gold'); limb((10.6, 1.9, .12), (11.35, 1.9, .5), .09, .09, 'gold'); [rod((10.68 + i * .075, 1.9, .2 + i * .04), (10.68 + i * .075, 1.9, 1.62 - i * .03), .006, 'white', 6) for i in range(8)]
    [chair(9.6 + (i % 2) * .9, -.9 - (i // 2) * .8, 150 - 20 * (i % 2)) for i in range(4)]; frame(7.2, 2.88, 1.3, .8, .36, 'art4'); palm(3.6, -2.0, 1, 5); palm(11.4, -2.0, 1, 6)
    # Kitchen
    group(); box(-9, 7.6, 0, 5.6, .6, .86, 'cabinet', bevel=.02); box(-9, 7.57, .86, 5.7, .68, .07, 'marble'); box(-11.65, 5.6, 0, .6, 3.2, .86, 'cabinet', bevel=.02); box(-11.62, 5.6, .86, .68, 3.3, .07, 'marble'); [box(-11.5 + i * .62, 7.29, .1, .5, .03, .62, 'trim', bevel=.01) for i in range(9)]
    group(); box(-6.55, 7.4, 0, .85, .8, 1.75, 'fridge', bevel=.1); box(-6.85, 6.98, .7, .04, .05, .5, 'steel'); group(); box(-9.2, 7.45, .1, .9, .72, .85, 'steel', bevel=.03); [cyl(-9.2 + i * .2, 7.5 + j * .15, .95, .12, .02, 'black') for i in (-1, 1) for j in (-1, 1)]; cyl(-9.0, 7.35, .97, .15, .2, 'copper'); group(); box(-8.8, 5.2, 0, 2.2, 1.0, .82, 'cabinet', bevel=.03); box(-8.8, 5.2, .82, 2.4, 1.2, .07, 'wood'); cyl(-9.3, 5.2, .89, .2, .1, 'copper', .26); [ball((-9.3 + .1 * math.cos(a), 5.2 + .1 * math.sin(a), 1.0), .075, 'fruit', 12) for a in (0, 2, 4)]; window(-10.6, 7.87)
    # Dining room
    rug(-3, 5.55, 4.6, 2.9, 'rug3', 'rugrim3'); group(); box(-3, 5.55, .68, 3.3, 1.15, .08, 'wooddark', bevel=.03); [rod((-3 + i * 1.4, 5.55 + j * .4, 0), (-3 + i * 1.4, 5.55 + j * .4, .7), .06, 'wooddark') for i in (-1, 1) for j in (-1, 1)]; box(-3, 5.55, .755, 2.9, .42, .015, 'white', bevel=0)
    for i in range(4): x = -4.2 + i * .8; chair(x, 6.45, -90); chair(x, 4.62, 90); cyl(x, 5.95, .76, .13, .015, 'white'); cyl(x, 5.15, .76, .13, .015, 'white')
    for x in (-3.7, -2.3): group(); lathe([(.09, 0), (.03, .03), (.025, .3)], 'gold', x, 5.55, .77); ring((x, 5.55, 1.07), .13, .015, 'gold'); [cyl(x + .13 * math.cos(a), 5.55 + .13 * math.sin(a), 1.08, .02, .16, 'white') for a in np.linspace(0, math.tau, 5, False)]
    window(-4.6, 7.87); window(-1.4, 7.87); frame(-3, 7.88, 1.0, .8, .36, 'art2')
    # Library
    books = ('bookA', 'bookB', 'bookC', 'bookD')
    for x in (1.15, 3.0, 4.85):
        group(); box(x, 7.68, 0, 1.7, .4, 1.62, 'wooddark', bevel=.02)
        for k in range(3):
            u = x - .74; box(x, 7.47, .1 + k * .5, 1.52, .03, .42, 'black', bevel=0)
            while u < x + .70: w = rnd.uniform(.05, .1); box(u + w / 2, 7.44, .1 + k * .5, w * .92, .1, rnd.uniform(.28, .4), books[rnd.integers(4)], bevel=0); u += w
    group(); [rod((2.2 + s * .16, 6.95, 0), (2.2 + s * .16, 7.4, 1.8), .025, 'wood') for s in (-1, 1)]; [rod((2.04, 6.95 + .45 * k / 6, 1.8 * k / 6), (2.36, 6.95 + .45 * k / 6, 1.8 * k / 6), .018, 'wood') for k in range(1, 6)]
    rug(3, 5.0, 3.4, 2.2, 'rug', 'rugrim'); group(); box(3.1, 5.1, 0, 1.7, .85, .72, 'wood', bevel=.03); box(3.1, 5.1, .72, 1.85, 1.0, .06, 'felt'); table_lamp(3.7, 5.2, .78); chair(3.0, 5.95, -90); group(); lathe([(.2, 0), (.04, .06), (.04, .5)], 'wood', .8, 4.0, 0); ball((.8, 4.0, .78), .28, 'globe'); ring((.8, 4.0, .78), .31, .02, 'gold', Matrix.Rotation(1.2, 4, 'X')); armchair(1.0, 6.5, -30)
    # Bedroom
    rug(9.2, 5.2, 3.6, 2.6, 'rug', 'rugrim'); group(); box(9.4, 6.6, .12, 2.0, 2.2, .36, 'wooddark', bevel=.04); box(9.4, 6.6, .44, 1.85, 2.05, .2, 'white', bevel=.08); box(9.4, 6.3, .50, 1.95, 1.55, .19, 'velvet', bevel=.08); [box(9.4 + s * .45, 7.35, .6, .75, .42, .16, 'white', bevel=.07) for s in (-1, 1)]; box(9.4, 7.72, .1, 2.1, .1, 1.35, 'wooddark', bevel=.04); [(rod((9.4 + i * .95, 6.6 + j * 1.05, 0), (9.4 + i * .95, 6.6 + j * 1.05, 1.9), .045, 'wooddark'), ball((9.4 + i * .95, 6.6 + j * 1.05, 1.95), .08, 'gold')) for i in (-1, 1) for j in (-1, 1)]
    group(); box(11.6, 4.9, 0, .55, 1.6, .85, 'wood', bevel=.03); [box(11.31, 4.5 + i * .8, .1 + k * .25, .03, .7, .2, 'wooddark', bevel=.01) for i in range(2) for k in range(3)]; ball((11.65, 4.9, 1.25), (.06, .42, .42), 'gold'); ball((11.60, 4.9, 1.25), (.06, .36, .36), 'window'); window(7.2, 7.87, 1.0); armchair(6.9, 4.1, 30)


def garden():
    group(); box(0, 0, -.42, 80, 70, .2, 'lawn', bevel=0); box(0, 0, -.22, 25.4, 17.4, .14, 'stone', bevel=.03)
    group(); box(-.8, -10.5, -.215, 2.6, 5, .04, 'path', bevel=0); box(-14.2, .25, -.215, 4.4, 1.8, .04, 'path', bevel=0); box(14.2, .65, -.215, 4.4, 1.8, .04, 'path', bevel=0)
    for k in range(2): group(); box(-.8, -8.45 - k * .35, -.22, 2.6, .36, .16 - k * .07, 'stone', bevel=.02)
    for x0, x1, y in ((-12.4, -2.6, -9.0), (1.0, 12.4, -9.0)): group(); box((x0 + x1) / 2, y, -.24, x1 - x0, .8, .62, 'hedge', bevel=.12)
    for x in (-13.3, 13.3):
        for y in (-6.5, -3.6, 4.2, 7.0): group(); cyl(x, y, -.22, .3, .3, 'pot', .36); ball((x, y, .55), (.55, .55, .58), 'hedge'); ball((x, y, 1.2), (.36, .36, .38), 'hedge')
    group(); box(0, 9.6, -.24, 26, .9, .9, 'hedge', bevel=.12)
    for x in (-2.3, .7): group(); cyl(x, -9.0, -.22, .32, .1, 'stone'); lathe([(.22, 0), (.12, .1), (.1, .5), (.3, .75), (.36, .95), (.3, .95)], 'stone', x, -9.0, -.12); ball((x, -9.0, 1.05), (.34, .34, .3), 'hedge')


def car(x, y, rot, col):
    """A small sixties getaway car."""
    group()
    with at(x, y, -.2, rot, 1.12):
        box(0, 0, .22, 2.7, 1.25, .42, col, bevel=.16); box(-.12, 0, .55, 1.5, 1.12, .52, col, bevel=.2); box(-.12, 0, .64, 1.56, 1.0, .28, 'carglass', bevel=.05); box(-.12, 0, .64, 1.2, 1.17, .28, 'carglass', bevel=.05); box(-.12, 0, 1.0, 1.15, .92, .09, 'white', bevel=.04)
        for i in (-1, 1):
            for j in (-1, 1): cyl(i * .82, j * .6 - (.09 if j < 0 else -.09) , .26, .26, .18, 'black', m=Matrix.Rotation(-j * math.pi / 2, 4, 'X')); cyl(i * .82, j * .60, .26, .14, .115, 'steel', m=Matrix.Rotation(-j * math.pi / 2, 4, 'X'))
            box(i * 1.36, 0, .26, .1, 1.2, .1, 'steel', bevel=.04)
        for j in (-1, 1): ball((1.33, j * .42, .50), (.06, .13, .13), 'headlight'); ball((-1.33, j * .45, .48), (.05, .09, .07), 'taillight')


# --- people

def person(p, body, legs, sleeve, glove, girth=1.0, chest=1.0):
    """Limbs and trunk from where the hands, feet, hip and chest are. Looks along +x; left is +y."""
    hip, top = Vector(p['hip']), Vector(p['chest']); up = (top - hip).normalized(); side = up.cross(Vector((1, 0, 0))).normalized() if 'side' not in p else Vector(p['side']).normalized()
    for s, k in ((1, 'l'), (-1, 'r')):
        h = hip + side * s * .11 * girth; f = Vector(p[k + 'foot']); knee, an = joint(h, f + Vector((0, 0, .09)), .36, .36, p.get(k + 'knee', (1, s * .25, .1))); limb(h, knee, .115 * girth, .085, legs); limb(knee, an, .085, .06, legs)
        w = math.radians(p.get(k + 'toe', s * 14)); u = p.get(k + 'heel', 0); ball(an + Vector((math.cos(w) * .07, math.sin(w) * .07, -.03)), (.16, .08, .065), 'shoe', m=Matrix.Rotation(w, 4, 'Z') @ Matrix.Rotation(math.radians(u), 4, 'Y'))
        sh = top + side * s * .22 * chest - up * .03; el, ha = joint(sh, p[k + 'hand'], .30, .30, p.get(k + 'elbow', (-.3, s, -.7))); limb(sh, el, .088 * chest, .068, sleeve); limb(el, ha, .068, .058, sleeve); d = (ha - el).normalized()
        limb(ha - d * .015, ha + d * .025, .068, .068, glove); ball(ha + d * .09, (.082, .07, .082), glove); limb(ha + d * .06, ha + d * .11 + Vector((0, -s * .07, .05)), .03, .026, glove)
    return hip, top, up


def head(p, top, up, big=1.0):
    c = top + up * .16 + Vector((0, 0, .24 * big)) + Vector(p.get('neck', (0, 0, 0))); yaw, nod, roll = p.get('look', (0, 0, 0))
    return Matrix.Translation(c) @ Matrix.Rotation(math.radians(yaw), 4, 'Z') @ Matrix.Rotation(math.radians(nod), 4, 'Y') @ Matrix.Rotation(math.radians(roll), 4, 'X') @ Matrix.Scale(big, 4)


STAND = dict(hip=(0, 0, .74), chest=(.05, 0, 1.18), lfoot=(.1, .14, 0), rfoot=(-.1, -.14, 0), lhand=(.25, .35, .75), rhand=(.25, -.35, .75))


FOLK = []


def thief(x, y, rot, who, s=1.12, sack=True, z=0, tilt=0, **pose):
    """who: 'red' or 'blue'. A turtleneck, a black mask and a wool hat (red) or a flat cap (blue)."""
    p = {**STAND, **pose}; group(); FOLK.append(GROUP[0])
    with at(x, y, z, rot, s, tilt):
        hip, top, up = person(p, who, 'trousers', who, 'glove')
        limb(hip, hip + (top - hip) * .92, .185, .20, who); limb(hip - up * .05, hip + up * .02, .180, .185, 'trousers'); ring(hip + up * .10, .186, .02, 'black', up.to_track_quat('Z', 'Y').to_matrix().to_4x4()); limb(top, top + up * .15, .12, .105, who)
        T.append(T[-1] @ head(p, top, up, 1.12)); r = .235
        ball((0, 0, 0), (r, r * .93, r * 1.05), 'skin'); ball((0, 0, .015), (r * 1.045, r * .98, r * 1.09), 'black', lo=-.20, hi=.32); ball((r * 1.10, 0, -.055), (.062, .055, .05), 'skin')
        for e in (-1, 1): ball((r * .90, e * .085, .03), (.055, .062, .07), 'eye'); ball((r * .90 + .043, e * .085 + p.get('gaze', 0) * .02, .025), (.018, .024, .032), 'black', 12); ball((0, e * r * .95, -.03), (.05, .03, .06), 'skin', 12)
        g = p.get('mouth', 'smirk')
        if g == 'open': ball((r * .93, 0, -.15), (.04, .06, .05), 'black', 12)
        else: limb((r * .92, -.06, -.150), (r * .92, .05, -.135), .011, .011, 'black', 8)
        if who == 'red': ball((-.02, 0, .05), (r * 1.10, r * 1.05, r * 1.22), 'red', lo=.22); ring((-.02, 0, .125), r * 1.02, .042, 'reddark', Matrix.Rotation(-.10, 4, 'Y')); ball((-.05, 0, .345), .05, 'reddark', 12)
        else: ball((-.02, 0, .10), (r * 1.22, r * 1.16, r * .72), 'blue', lo=.0); ball((.17, 0, .125), (.19, .17, .035), 'bluedark'); ball((-.02, 0, .27), .03, 'bluedark', 12); cyl(-.02, 0, .075, r * 1.06, .05, 'bluedark')
        T.pop()
        if sack: b = top - Vector((.36, 0, .06)); ball(b, (.25, .27, .29), 'sack'); limb(b + Vector((.10, -.05, .22)), top + Vector((-.02, -.17, .15)), .07, .04, 'sack'); ring(b + Vector((.10, -.05, .25)), .06, .016, 'rope', Matrix.Rotation(.6, 4, 'Y'))


def guard(x, y, rot, s=1.22, torch=True, z=0, tilt=0, **pose):
    p = {**STAND, 'hip': (0, 0, .70), 'chest': (.03, 0, 1.18), **pose}; group(); FOLK.append(GROUP[0])
    with at(x, y, z, rot, s, tilt):
        hip, top, up = person(p, 'guard', 'guardlegs', 'guard', 'glove', 1.15, 1.25)
        limb(hip, top, .235, .27, 'guard'); ring(hip + up * .10, .245, .03, 'black', up.to_track_quat('Z', 'Y').to_matrix().to_4x4()); box(*(hip + up * .06 + Vector((.24, 0, 0))), .05, .1, .08, 'gold'); ball(top + Vector((.24, .12, -.05)), (.03, .055, .06), 'gold', 10)
        for i in range(3): ball(top + Vector((.268 - i * .008, -.02, -.02 - i * .12)), .02, 'gold', 8)
        T.append(T[-1] @ head(p, top, up, 1.05)); r = .22
        ball((0, 0, 0), (r, r * .95, r * 1.02), 'skin'); ball((r * 1.06, 0, -.02), (.07, .062, .058), 'skin'); [limb((r * .98, 0, -.085), (r * .80, e * .16, -.12), .045, .018, 'hair') for e in (-1, 1)]
        for e in (-1, 1): ball((0, e * r * .95, -.02), (.05, .03, .06), 'skin', 12); (limb((r * .95, e * .045, .05), (r * .88, e * .12, .05), .010, .010, 'black', 8) if p.get('asleep') else (ball((r * .88, e * .08, .05), (.045, .05, .055), 'eye'), ball((r * .88 + .035, e * .08, .05), (.018, .022, .026), 'black', 10)))
        lathe([(r * 1.02, .09), (r * 1.05, .17), (r * 1.42, .28), (r * 1.30, .325), (r * .4, .345)], 'guard'); cyl(0, 0, .085, r * 1.07, .075, 'black'); ball((r * .92, 0, .10), (.15, .19, .025), 'black', m=Matrix.Rotation(.25, 4, 'Y')); ball((r * 1.18, 0, .20), (.02, .05, .05), 'gold', 10); T.pop()
        if torch: h = Vector(p['rhand']); d = Vector(p.get('aim', (1, 0, -.12))).normalized(); h = h + d * .05; rod(h - d * .16, h + d * .20, .045, 'black'); q = d.to_track_quat('Z', 'Y').to_matrix().to_4x4(); lathe([(.045, 0), (.085, .09), (.085, .13)], 'steel', m=Matrix.Translation(h + d * .20) @ q); lathe([(.075, 0), (.075, .01)], 'bulb', m=Matrix.Translation(h + d * .33) @ q); return T[-1] @ (h + d * .35)


CROUCH = dict(hip=(-.12, 0, .46), chest=(.16, 0, .84), lfoot=(.20, .16, 0), rfoot=(-.24, -.17, 0), rheel=35)


class Play:
    """The picture as you play: you are red, in the hall. You've thrown a vase through the arch, it bursts at blue's feet, and a guard comes to look."""
    you, rival, land = (-2.35, -5.7), (-8.05, -4.75), (-7.0, -3.95)
    guard_, beam = (-9.35, -2.95), (-28, 46, 5.2)
    noise = [(-7.0, -3.95, 1.9, 'crash'), (6.2, 1.9, 1.0, 'step'), (4.4, 6.0, .7, 'step')]
    def __init__(self):
        thief(*self.you, 172, 'red', sack=True, **{**CROUCH, 'chest': (.05, 0, .92), 'hip': (-.05, 0, .52), 'rhand': (.52, -.30, 1.02), 'relbow': (0, -1, .3), 'lhand': (.10, .42, .62), 'look': (30, -22, 0), 'gaze': 1})
        with at(-2.35, -5.7, 0, 172, 1.12): pass
        group(); thief(*self.rival, 200, 'blue', sack=True, hip=(0, 0, .70), chest=(.02, 0, 1.12), lfoot=(.30, .12, .0), rfoot=(-.22, -.14, 0), rheel=40, lhand=(.42, .26, 1.0), rhand=(.42, -.26, 1.0), look=(62, -26, 6), mouth='open', gaze=1)
        # the painting under its arm
        group()
        with at(*self.rival, 0, 200, 1.12): box(.56, 0, .62, .07, .92, .70, 'gold', bevel=.025); box(.60, 0, .69, .03, .78, .56, 'art3', bevel=0)
        self.torch = guard(*self.guard_, -32, lhand=(.20, .42, .9), rhand=(.44, -.24, .98), lfoot=(.26, .16, 0), rfoot=(-.2, -.16, 0), look=(-20, -18, 0), aim=(1, 0, -.30)); shards(*self.land, 7)
        # a guard who sleeps in the hall
        chair(2.55, -4.15, 215); guard(2.5, -4.2, 215, torch=False, hip=(-.02, 0, .50), chest=(-.10, 0, .96), lfoot=(.46, .2, 0), rfoot=(.50, -.2, 0), lhand=(.16, .06, .74), rhand=(.16, -.06, .74), look=(40, 8, 14), asleep=True)
        car(-15.0, -7.2, 82, 'red'); car(15.0, -7.2, 98, 'blue')
        self.see = sight(*self.you); self.shine = sight(self.guard_[0] + .3, self.guard_[1] - .1, self.beam[0], self.beam[1])
    def eye(self, size): return Eye((0, -.75, 0), 60, 54, 62, size)
    def arc(self):
        t = np.linspace(0, 1, 60); a, b = np.array([self.you[0] - .7, self.you[1] + .1]), np.array(self.land); return a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, 1.2 * (1 - t) + 9.4 * t * (1 - t) * .72


class Shove:
    """Close by, in the gallery: red shoves blue into a suit of armour, the loot flies out of the sack, and the guard has seen it."""
    you, rival = (-7.55, -.55), (-5.75, -.35); guard_, beam = (-9.5, -1.75), (24, 44, 6.4); noise = [(-4.6, -.2, 1.7, 'crash')]; land = (-4.6, -.2)
    def __init__(self):
        thief(*self.you, 6, 'red', hip=(.02, 0, .66), chest=(.30, 0, 1.02), lfoot=(.36, .14, 0), rfoot=(-.42, -.15, 0), rheel=38, lhand=(.84, .20, 1.12), rhand=(.84, -.22, 1.10), lelbow=(0, 1, -.2), relbow=(0, -1, -.2), look=(-34, -22, 0), gaze=-1)
        thief(*self.rival, 184, 'blue', sack=False, z=.10, tilt=-20, hip=(0, 0, .72), chest=(-.06, 0, 1.16), lfoot=(.50, .16, .30), rfoot=(.12, -.16, .02), lheel=-40, lhand=(.30, .56, 1.44), rhand=(.12, -.60, 1.46), lelbow=(0, 1, -.4), relbow=(0, -1, -.4), look=(42, -22, 0), mouth='open')
        self.torch = guard(*self.guard_, 26, lhand=(.30, .50, 1.34), lelbow=(0, 1, .2), rhand=(.44, -.24, .98), lfoot=(.42, .14, 0), rfoot=(-.36, -.14, .10), rheel=45, chest=(.12, 0, 1.18), look=(-34, -16, 0), aim=(1, 0, -.22))
        # the armour comes apart
        group(); helmet((-4.35, -.10, 1.95), Matrix.Rotation(.9, 4, 'Y') @ Matrix.Rotation(.5, 4, 'X')); lathe([(.17, 0), (.19, .14), (.15, .22), (.24, .47), (.2, .60), (.08, .64)], 'steel', -4.45, -.45, .55, m=Matrix.Rotation(.7, 4, 'Y') @ Matrix.Rotation(.2, 4, 'X')); limb((-4.0, .35, 1.25), (-3.95, .55, 1.6), .08, .06, 'steel'); limb((-4.9, -1.15, .10), (-4.4, -1.25, .10), .08, .09, 'steel'); limb((-4.1, -.95, .85), (-3.8, -1.1, 1.1), .07, .06, 'steel'); rod((-5.2, .65, .05), (-3.7, 1.15, 1.0), .02, 'wood')
        # what was in the sack
        group(); b = Vector((-5.15, .55, 1.35)); ball(b, (.24, .22, .27), 'sack'); limb(b + Vector((-.05, 0, .2)), b + Vector((-.12, 0, .42)), .06, .11, 'sack'); r = np.random.default_rng(3)
        for i in range(16): c = Vector((-5.4 + r.uniform(-.75, .55), .45 + r.uniform(-.5, .55), r.uniform(.6, 2.0))); cyl(0, 0, 0, .062, .02, 'gold', m=Matrix.Translation(c) @ Matrix.Rotation(r.uniform(0, 3), 4, 'X') @ Matrix.Rotation(r.uniform(0, 3), 4, 'Y'))
        with at(-6.25, .75, 1.35, 20, 1, 60): lathe([(.10, 0), (.03, .04), (.03, .24), (.07, .28), (.05, .32)], 'gold')
        group(); lathe([(.001, 0), (.10, .10), (.07, .145)], 'jewel', -4.75, .75, 1.5, seg=8, smooth=False, m=Matrix.Rotation(.5, 4, 'X'))
        self.see = sight(*self.you); self.shine = sight(self.guard_[0] + .25, self.guard_[1] + .2, self.beam[0], self.beam[1])
    def eye(self, size): return Eye((-6.6, -.05, .55), 21, 43, 62, size, 0)
    def arc(self): return None


class Title:
    """Two burglars back into each other in the light of one torch."""
    you, rival = (-.50, 0), (.50, 0); guard_, beam, noise, land = (0, -5), (90, 60, 20), [], (0, 0)
    def __init__(self):
        group(); box(0, 0, -.1, 60, 60, .1, 'floor:gallery', bevel=0)
        thief(-.52, 0, 180, 'red', sack=False, hip=(-.02, 0, .70), chest=(-.13, 0, 1.13), lfoot=(.34, .15, .0), rfoot=(-.06, -.15, 0), lheel=-28, lhand=(.26, .48, 1.62), rhand=(.44, -.30, 1.50), lelbow=(.3, 1, -.8), relbow=(.6, -.4, -1), look=(62, -4, 0), gaze=1, mouth='open')
        thief(.52, 0, 0, 'blue', sack=False, hip=(-.02, 0, .70), chest=(-.13, 0, 1.13), lfoot=(-.06, .15, .0), rfoot=(.34, -.15, 0), rheel=-28, lhand=(.44, .30, 1.50), rhand=(.26, -.48, 1.62), lelbow=(.6, .4, -1), relbow=(.3, -1, -.8), look=(-62, -4, 0), gaze=-1, mouth='open')
        for x, m in ((-1.55, 1), (1.55, -1)):   # both have dropped their sacks
            group(); FOLK.append(GROUP[0]); ball((x, -.25, .26), (.38, .34, .27), 'sack'); ball((x - m * .05, -.25, .42), (.25, .24, .22), 'sack'); limb((x - m * .08, -.26, .60), (x - m * .16, -.30, .74), .05, .10, 'sack'); ring((x - m * .09, -.26, .63), .07, .022, 'rope'); r = np.random.default_rng(5 + m)
            for i in range(7): cyl(x - m * r.uniform(.25, .8), -.35 - r.uniform(0, .25), .0, .085, .03, 'gold', m=Matrix.Rotation(r.uniform(-.25, .25), 4, 'X'))
        self.see = self.shine = sight(0, -30); self.torch = None
    def eye(self, size): return Eye((0, 0, 1.50), 14, 11, 84, size)
    def arc(self): return None


def shards(x, y, seed):
    group(); r = np.random.default_rng(seed)
    for i in range(16):
        a, d = r.uniform(0, math.tau), r.uniform(.08, .62); z = max(.03, (.62 - d) * r.uniform(.2, 1.5)); s = r.uniform(.06, .13)
        with at(x + d * math.cos(a), y + d * math.sin(a), z, r.uniform(0, 360), s, r.uniform(-70, 70)): mesh([(1, 0, 0), (-.6, .8, 0), (-.7, -.6, 0), (1, 0, .15), (-.6, .8, .15), (-.7, -.6, .15)], [(2, 1, 0), (3, 4, 5), (0, 1, 4, 3), (1, 2, 5, 4), (2, 0, 3, 5)], 'china', False)


def build(which):
    """Everything, for 'play' or 'shove'."""
    clear(); FOLK.clear(); global armor
    if which == 'title': s = Title(); s.name, s.folk = which, list(FOLK); return s
    if which == 'shove':
        real = armor
        def armor(x, y, rot, fallen=False): return real(x, y, rot, fallen or (x == -3.6))
        globals()['armor'] = armor; walls(); furnish(); garden(); globals()['armor'] = real
    else: walls(); furnish(); garden()
    s = (Play if which == 'play' else Shove)(); s.name, s.folk = which, list(FOLK); return s


def quick(path, which='play'):
    s = build(which); e = s.eye((1280, 720)); rnd = np.random.default_rng(1)
    for n, m in STUFF.items(): b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (*({'red': (.8, .05, .05), 'blue': (.05, .15, .8), 'black': (.02, .02, .02), 'gold': (.8, .5, .1)}.get(n) or rnd.uniform(.3, .7, 3)), 1)
    sky('#ffffff', .6); lamp('SUN', (0, 0, 9), 2.5, '#ffffff', .1, (4, 5, 0)); r = take(e, 16); from PIL import Image
    v = s.see(r['pos'][..., 0], r['pos'][..., 1]); a = srgb(r['rgb'] * (.35 + .65 * v[..., None])); Image.fromarray((a * 255).astype(np.uint8)).save(path)


if __name__ == '__main__': quick(sys.argv[2], sys.argv[1])
