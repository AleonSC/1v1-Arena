"""The other four villages: a lake, a gorge, a temple in the snow and a town on the night of its festival. Built round their
village-*.json with the walls, roofs and props of village.py, and with what only they have.

Each comes in five models: its Earth, its Side (half of it: the game puts a second one half a turn round the middle), the Rest
(what is there only once), its Trees, and what lies far off."""
import contextlib
import village as art, things
from base import *

NAMES = ('Lake', 'Gorge', 'Temple', 'Town')
SNOW, FROST = '#cfd9ea', '#a9b8d4'
CLOTH = ('#2f4a7a', '#8a2f2b', '#3f6a4a', '#6a4a7a', '#b0762a')
GOLD = '#c79a3a'

# Of each house: its paint, the paint of its inner walls, and the floor of each of its rooms (t: mats, x and z: boards laid that way)
HOUSES = {
    'Lake': dict(Boats=('#a08a6c', None, 'x'), Inn=(OCHRE, PLASTER, 'xt'), InnTop=(OCHRE, PLASTER, 'tt'), Fish=(WHITE, None, 'x'), Home=('#b8956a', '#cfc5a8', 'tz'), Tea=('#cbb98f', None, 't')),
    'Gorge': dict(Inn=(OCHRE, PLASTER, 'xt'), InnTop=(OCHRE, PLASTER, 'tt'), Dojo=(WHITE, PLASTER, 'xt'), Tea=('#b8956a', '#cbb98f', 'tz'), Home=(WHITE, '#cfc5a8', 'tt'), Mill=('#8d7a5e', None, 'x'), Bridge=('#7a5a42', '#7a5a42', 'xx')),
    'Temple': dict(Gallery=('#d9d3c4', '#d9d3c4', 'zz'), Hall=('#ddd6c6', '#cfae62', 'xx'), Monks=(WHITE, '#cfc5a8', 'tz'), Kura=(WHITE, WHITE, 'x')),
    'Town': dict(Shop0=(OCHRE, None, 'x'), Shop0Top=(OCHRE, None, 't'), Shop1=('#b8956a', None, 'x'), Shop2=(WHITE, None, 'x'), Shop2Top=(WHITE, None, 't'), Shop3=(OCHRE, None, 'x'), Shop4=('#b8956a', None, 'x'), Shop4Top=('#b8956a', None, 't'), Row=('#8d7a5e', None, '')),
}
TEMPLE_WOOD = dict(DARK='#7c2a22', TIMBER='#8c3a2c')


@contextlib.contextmanager
def paints(**k):
    """village.py's colours, changed for a while: with paints(DARK='#8e2b22'): ..."""
    was = {n: getattr(art, n) for n in k}
    for n, v in k.items(): setattr(art, n, v)
    try: yield
    finally:
        for n, v in was.items(): setattr(art, n, v)


@contextlib.contextmanager
def snowed(on=True):
    """Every roof made in here has snow on it: thin, as it is the tiles that are walked on."""
    was = art.tiled

    def tiled(m, a, b, c, d, thick=.22, straw=False, step=2.4):
        was(m, a, b, c, d, thick, straw, step)
        a, b, c, d = (Vector(p) for p in (a, b, c, d))
        n = (b - a).cross(d - a); n = (n if n.y > 0 else -n).normalized() * min(.05, thick * .4)
        e = (b - a).normalized() * .1
        k = min(.3, .35 / max(.4, (d - a).length))
        lo0, lo1 = a.lerp(d, k) + e, b.lerp(c, k) - e
        hi0, hi1 = (d, c) if (c - d).length < .3 else (d + e, c - e)
        m.face(lo0 + n, lo1 + n, hi1 + n, hi0 + n, 'Snow', SNOW, n, cut=2.4)
        m.face(lo0, lo1, lo1 + n, lo0 + n, 'Snow', FROST, a - d, cut=9)
        for p, q, o in ((lo0, hi0, -e), (lo1, hi1, e)): m.face(p, q, q + n, p + n, 'Snow', FROST, o, cut=9)
    if on: art.tiled = tiled
    try:
        with paints(**(dict(SLATE='#aebbd2') if on else {})): yield
    finally: art.tiled = was


# ---------------------------------------------------------------- small tools

def mix(a, b, k): a, b = (rgb(c) if isinstance(c, str) else c for c in (a, b)); return tuple(a[i] * (1 - k) + b[i] * k for i in range(3))


def soft(seed, many=9, lo=.15, hi=.9):
    """Something smooth between 0 and 1 over the ground."""
    r = np.random.default_rng(seed); w = [(r.uniform(lo, hi, 2) * r.choice([-1, 1], 2), r.uniform(0, 6.28)) for _ in range(many)]
    return lambda x, z: min(1, max(0, .5 + sum(math.sin(a[0] * x + a[1] * z + p) for a, p in w) / (many * 1.1)))


def steps_to(*marks):
    """Spots along a line: (upto, step) after (upto, step), from the first number on."""
    at_ = [marks[0]]
    for to, step in marks[1:]:
        n = max(1, round((to - at_[-1]) / step)); a = at_[-1]
        at_ += [a + (to - a) * (i + 1) / n for i in range(n)]
    return at_


def land(m, xs, zs, high, paint, mat='Earth', keep=None, part='Ground'):
    """A sheet of ground: high(x, z) and paint(x, z) for its corners."""
    nx, nz = len(xs) - 1, len(zs) - 1
    P = [(x, z) for z in zs for x in xs]
    pts = [U(x, high(x, z), z) for x, z in P]; cols = [paint(x, z) for x, z in P]
    fs, uv, cc = [], [], []
    for j in range(nz):
        for i in range(nx):
            q = [j * (nx + 1) + i, j * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i]
            if keep and not keep(*(sum(P[k][a] for k in q) / 4 for a in (0, 1))): continue
            if (pts[q[1]] - pts[q[0]]).cross(pts[q[2]] - pts[q[0]]).z < 0: q.reverse()
            tile = kit.MATERIALS[mat][1]
            fs.append(q); uv += [(pts[k].x / tile, pts[k].y / tile) for k in q]; cc += [(*cols[k], 1.0) for k in q]
    was, m.part = m.part, part
    n = len(m.bins.get((part, mat), {'c': []})['c'])
    m.raw(pts, fs, uv, mat, '#ffffff'); m.bins[(part, mat)]['c'][n:] = cc
    m.part = was


def path(m, points, w, y=0.0, col=STONE):
    r = m.dice
    for (x0, z0), (x1, z1) in zip(points, points[1:]):
        l = math.dist((x0, z0), (x1, z1)); k = max(1, round(l / (w * 1.25)))
        for i in range(k): f = (i + .5) / k; m.flag((x0 + (x1 - x0) * f + r.uniform(-.09, .09), y, z0 + (z1 - z0) * f + r.uniform(-.09, .09)), w * r.uniform(.46, .58), turn=r.uniform(0, 1), col=col)


def grass(m, many, box, where, y=0.0, col='#7f9148', size=(.22, .42), kind=3):
    r = m.dice; was, m.part = m.part, 'Grass'
    for _ in range(many):
        x, z = r.uniform(box[0], box[1]), r.uniform(box[2], box[3])
        if r.uniform() > where(x, z): continue
        a, s = r.uniform(0, 3.14), r.uniform(*size)
        for k in (0, 1.57): m.card((x, y, z), s * 1.2, s, a + k, kind, m.jitter(col, .2), alpha=.8, below=.02)
    m.part = was


def curtain(m, x0, x1, y0, y1, z, n, cols=('#9c2f2a', '#ddd4c0'), out=1):
    """Striped cloth."""
    for i in range(n): a, b = x0 + (x1 - x0) * i / n, x0 + (x1 - x0) * (i + 1) / n; m.face((a, y0, z), (b, y0, z), (b, y1, z), (a, y1, z), 'Cloth', cols[i % len(cols)], (0, 0, out), along=(0, 1, 0))


def roof(m, x, z, wide, deep, y, high=0.0, **k):
    """A roof with no house under it, its walls' top at y + high."""
    h = dict(name='', x=x, z=z, wide=wide, deep=deep, floor=y, high=high, roof='Hip', eave=.9, pitch=.5, lofty=1, thick=.12, inset=1); h.update(k); art.roof(m, h)


def small(m, at_, big=.62):
    """One of many lanterns on a rope. It always burns, and lights nothing."""
    x, y, z = at_
    m.lathe([(.1, -.2), (.18, 0), (.1, .2)], 'Lamp', '#ffb380', U(x, y, z), seg=6, size=big, caps=False, alpha=1, smooth=50)
    for s in (-.2, .2): m.pole((x, y + (s - .02) * big, z), (x, y + (s + .03) * big, z), .11 * big, seg=6, mat='Paint', col='#241a16', smooth=False)


# ---------------------------------------------------------------- what only they have: x to its right, z ahead, y up from its foot

def boards_on_posts(m, w, h, d):
    """A boardwalk. With a lot of air under it there are only its posts; else it is closed underneath, for there is no way through."""
    airy = h > 1.7
    m.face((-w / 2, 0, -d / 2), (w / 2, 0, -d / 2), (w / 2, 0, d / 2), (-w / 2, 0, d / 2), 'Boards', m.jitter(BOARD, .08), (0, 1, 0), along=(0, 0, 1) if w > d else (1, 0, 0), shift=(0, 0))
    if airy:
        m.block((-w / 2, -.2, -d / 2), (w / 2, -.015, d / 2), 'Wood', TIMBER, skip='t')
        for a in (-1, 1):
            for b in (-1, 1): m.pole((a * (w / 2 - .15), -h, b * (d / 2 - .15)), (a * (w / 2 - .15), -.2, b * (d / 2 - .15)), .13, .12, 6, caps=False, cut=9)
        return
    i, j = max(1, round(w / 2.4)), max(1, round(d / 2.4)); r = m.dice
    m.block((-w / 2, -.22, -d / 2), (w / 2, -.015, d / 2), 'Wood', TIMBER, skip='tb')
    m.block((-w / 2 + .14, -h, -d / 2 + .14), (w / 2 - .14, -.1, d / 2 - .14), 'Boards', '#3a2a1e', skip='tb')
    for a in range(i + 1):
        for b in range(j + 1):
            if 0 < a < i and 0 < b < j: continue
            x, z = -w / 2 + .1 + (w - .2) * a / i, -d / 2 + .1 + (d - .2) * b / j
            m.pole((x, -h, z), (x, -.2, z), .12, .11, 5, col=m.jitter(TIMBER, .12), caps=False, cut=9)


def railing(m, w, h, d):
    for y in (.38, h - .07): m.bar((-w / 2, y, 0), (w / 2, y, 0), .07, .07, col=DARK)
    n = max(1, round(w / 1.5))
    for i in range(n + 1): x = -w / 2 + .05 + (w - .1) * i / n; m.block((x - .05, 0, -.05), (x + .05, h, .05), 'Wood', DARK, skip='b')


def boat(m, w, h, d, cabin=False):
    """A flat river boat, to hop across on."""
    cut = [(-1, .3, .36, .66), (-.8, .56, .0, .5), (-.3, .64, -.12, .46), (.3, .64, -.12, .46), (.8, .56, .0, .5), (1, .22, .42, .78)]  # along, half as wide, bottom, rim
    for (a, w0, b0, t0), (b, w1, b1, t1) in zip(cut, cut[1:]):
        z0, z1 = a * d / 2, b * d / 2
        m.face((-w0, b0, z0), (w0, b0, z0), (w1, b1, z1), (-w1, b1, z1), 'Boards', BOARD, (0, -1, 0), along=(0, 0, 1))
        for s in (-1, 1):
            for o in (1, -1):
                k = 0 if o > 0 else .05
                m.face((s * (w0 - k), b0, z0), (s * (w1 - k), b1, z1), (s * (w1 + .1 - k), t1, z1), (s * (w0 + .1 - k), t0, z0), 'Boards', TIMBER, (s * o, 0, 0), along=(0, 0, 1))
            m.bar((s * (w0 + .07), t0 - .02, z0), (s * (w1 + .07), t1 - .02, z1), .1, .07, col=DARK, ends=False)
    for a, w0, b, t in (cut[0], cut[-1]):
        for o in (1, -1): m.face((-w0, b, a * d / 2), (w0, b, a * d / 2), (w0 + .1, t, a * d / 2), (-w0 - .1, t, a * d / 2), 'Boards', TIMBER, (0, 0, a * o))
    # The boards one stands on, and what it is propped up with when it is out of the water
    m.block((-.62, .14, -2.2), (.62, .2, 2.2), 'Boards', BOARD, skip='b')
    for z in (-.33, .33): m.block((-w * .48, .3, z * d - .12), (w * .48, .36, z * d + .12), 'Wood', TIMBER)
    for z in (-1.4, 1.4):
        for s in (-1, 1): m.block((s * .45 - .06, -.42, z - .06), (s * .45 + .06, -.05, z + .06), 'Wood', DARK, skip='bt')
        m.block((-.62, -.2, z - .07), (.62, -.1, z + .07), 'Wood', DARK)
    m.pole((.4, .42, -d * .46), (.55, .72, d * .5), .03, seg=4, col=BAMBOO, mat='Paint')
    if not cabin: return
    n = 6; arc = [(math.cos(math.pi * i / n) * .756, .5 + math.sin(math.pi * i / n)) for i in range(n + 1)]
    for (x0, y0), (x1, y1) in zip(arc, arc[1:]): m.face((x0, y0, -1.1), (x1, y1, -1.1), (x1, y1, 1.1), (x0, y0, 1.1), 'Straw', STRAW, (x0 + x1, y0 + y1 - 1, 0), along=(1, 0, 0))
    for s in (-1, 1):  # closed at both ends, as it can't be crept into
        for i in range(n): m.face((0, .3, s * 1.06), (arc[i][0], arc[i][1], s * 1.06), (arc[i + 1][0], arc[i + 1][1], s * 1.06), (arc[i + 1][0], arc[i + 1][1], s * 1.06), 'Boards', '#2b1f17', (0, 0, s))


def lamp_post(m, w, h, d):
    m.pole((0, 0, 0), (0, h, 0), .08, .07, 5); m.bar((0, h - .2, -.05), (0, h - .2, d), .06, .08); m.bar((0, h - .5, 0), (0, h - .22, .3), .05, .05)
    m.pole((0, h - .45, .65), (0, h - .22, .65), .014, seg=3, mat='Iron', col=IRON, cut=9, caps=False)


def net(m, w, h, d):
    """Bamboo poles in the water, and a net between them."""
    n = round(w / 2); r = m.dice
    for i in range(n + 1): x = -w / 2 + w * i / n; m.pole((x, 0, 0), (x + r.uniform(-.06, .06), h + r.uniform(-.04, .3), r.uniform(-.05, .05)), .06, seg=5, mat='Paint', col=m.jitter(BAMBOO, .15), caps=False, cut=9)
    for y in (h - .8, h - .06): m.bar((-w / 2, y, 0), (w / 2, y, 0), .05, .05, 'Paint', BAMBOO, ends=False, cut=9)
    k = round(w / .5)
    for i in range(k):  # its cords, crossed
        a, b = -w / 2 + w * i / k, -w / 2 + w * (i + 1) / k
        for y0, y1 in ((h - .8, h - .06), (h - .06, h - .8)): m.pole((a, y0, 0), (b, y1, 0), .012, seg=3, mat='Straw', col=ROPE, caps=False, cut=9)


RINGS = ((1.12, -.55), (.98, .1), (.86, .62), (.7, .98), (.45, 1.22))  # VillageLake.Rings


def island(m, w, h, d):
    n = 12; r = m.dice
    P = lambda k, i: (math.sin(math.tau * (i + .5) / n) * RINGS[k][0] * w, RINGS[k][1], math.cos(math.tau * (i + .5) / n) * RINGS[k][0] * d)
    was, m.part = m.part, 'Ground'
    for k in range(len(RINGS) - 1):
        for i in range(n): m.face(P(k, i), P(k, i + 1), P(k + 1, i + 1), P(k + 1, i), 'Earth', m.jitter(('#6b5a45', '#6d6a48', MOSS, '#66703f')[k], .12), (P(k, i)[0] + P(k, i + 1)[0], 3, P(k, i)[2] + P(k, i + 1)[2]))
    for i in range(n): m.face((0, h, 0), P(-1, i), P(-1, i + 1), P(-1, i + 1), 'Earth', m.jitter('#66703f', .08), (0, 1, 0))
    m.part = was
    for i in range(30):
        a = i * math.tau / 30; m.rock((math.sin(a) * w * r.uniform(.98, 1.05), r.uniform(-.2, .0), math.cos(a) * d * r.uniform(.98, 1.05)), r.uniform(.25, .55), col='#777a78', seed=i)
    for _ in range(90):
        a, k = r.uniform(0, 6.28), r.uniform(.5, .97); y = float(np.interp(k, [q[0] for q in RINGS[::-1]], [q[1] for q in RINGS[::-1]]))
        x, z, s = math.sin(a) * k * w, math.cos(a) * k * d, r.uniform(.2, .42)
        for t in (0, 1.57): m.card((x, y - .04, z), s * 1.2, s, a + t, 3, m.jitter('#7f9148', .2), alpha=.8, below=.02)


def shrine(m, w, h, d):
    """With a roof of its own over it."""
    art.shrine(m, w, h, d)
    for s in (-1, 1): art.tiled(m, (s * 1.9, 1.9, -1.4), (s * 1.9, 1.9, 1.7), (0, 3.05, 1.7), (0, 3.05, -1.4), .2)
    art.ridge(m, (0, 3.0, -1.4), (0, 3.0, 1.7), .24, .1)


def great_torii(m, w, h, d):
    """One that stands in the water, each post held up by two smaller ones. Its top can be walked along."""
    w, k = w / 2, '#26211f'
    for s in (-1, 1):
        m.pole((s * w, -.55, 0), (s * w, h - .4, 0), .42, .3, 8, 'Paint', RED, caps=False); m.pole((s * w, -.55, 0), (s * w, .55, 0), .46, .44, 8, 'Paint', k, smooth=False)
        for z in (-1.5, 1.5): m.pole((s * w, -.55, z), (s * w, 3.12, z), .2, .18, 6, 'Paint', RED, caps=False); m.pole((s * w, 3.12, z), (s * w, 3.25, z), .26, .2, 6, 'Paint', k)
        for y in (1.3, 2.5): m.bar((s * w, y, -1.75), (s * w, y, 1.75), .14, .24, 'Paint', RED, much=0)
    m.bar((-w - .55, h - 1.6, 0), (w + .55, h - 1.6, 0), .24, .4, 'Paint', RED, much=0)
    m.block((-.32, h - 1.4, -.14), (.32, h - .55, .14), 'Paint', '#2c2430')
    n, W = 6, 5.05; f = lambda x: .42 * (x / W) ** 2
    for i in range(n):
        a, b = -W + 2 * W * i / n, -W + 2 * W * (i + 1) / n; e = i in (0, n - 1)
        m.bar((a, h - .4 + f(a), 0), (b, h - .4 + f(b), 0), .42, .36, 'Paint', RED, much=0, ends=e); m.bar((a, h - .11 + f(a), 0), (b, h - .11 + f(b), 0), .6, .22, 'Paint', k, much=0, ends=e)


def beam(m, w, h, d): m.block((-w / 2, -h, -d / 2), (w / 2, 0, d / 2), 'Wood', TIMBER, much=.08)


def steps(m, w, h, d):
    """Up from -z to +z, solid."""
    n = max(1, round(h / .22))
    for i in range(n): m.block((-w / 2, 0, -d / 2 + d * i / n), (w / 2, h * (i + 1) / n, d / 2), 'Stone', m.jitter(STONE, .1), skip='b' if i == n - 1 else 'bn')


def landing(m, w, h, d): m.block((-w / 2, 0, -d / 2), (w / 2, h, d / 2), 'Stone', STONE, skip='b')


def stilts(m, w, h, d):
    """A scaffold under a house that hangs out over the drop."""
    n = round(w / 2.6); X = [-w / 2 + w * i / n for i in range(n + 1)]
    for x in X: m.pole((x, 0, 0), (x, h, 0), .14, .13, 6, caps=False, cut=9)
    for r in range(3):
        a, b = h * (r + .12) / 3, h * (r + 1) / 3 - .1
        m.bar((-w / 2 - .25, a, 0), (w / 2 + .25, a, 0), .1, .18, ends=True)
        for k in range(r % 2, n, 2): m.bar((X[k], a, 0), (X[k + 1], b, 0), .07, .1, ends=False)
    m.bar((-w / 2 - .3, h - .1, 0), (w / 2 + .3, h - .1, 0), .2, .2, col=DARK)


def weir(m, w, h, d):
    m.block((-w / 2, -.8, -d / 2), (w / 2, h, d / 2), 'Boards', TIMBER, skip='b')
    for i in range(6): z = -d / 2 + .3 + (d - .6) * i / 5; m.block((-w / 2 - .1, -.8, z - .1), (w / 2 + .1, h + .12, z + .1), 'Wood', DARK, skip='b')


def wheel(m, w, h, d, n=12):
    """A water wheel; its axle lies along x."""
    r = h / 2
    for s in (-1, 1):
        for q in (r, r * .74): m.ring(U(s * w / 2, 0, 0), q, .07, 'Wood', DARK, seg=10, rot=(0, 90, 0), alpha=1)
        for i in range(4): a = i * math.pi / 4; m.bar((s * w / 2, -math.sin(a) * r, -math.cos(a) * r), (s * w / 2, math.sin(a) * r, math.cos(a) * r), .1, .08, up=(1, 0, 0), ends=False)
    for i in range(n):
        a = i * math.tau / n; c, s = math.cos(a), math.sin(a)
        for o in (-1, 1): m.face((-w / 2, s * r * .74, c * r * .74), (w / 2, s * r * .74, c * r * .74), (w / 2, s * r * 1.04, c * r * 1.04), (-w / 2, s * r * 1.04, c * r * 1.04), 'Boards', BOARD, (0, o * c, -o * s))
    m.pole((-w / 2 - .7, 0, 0), (w / 2 + .7, 0, 0), .13, seg=6, col=DARK)


def rope_bridge(m, w, sag, d):
    """Along z. Its boards are what is walked on."""
    e = d / 2; Y = lambda z: -sag * (1 - (z / e) ** 2)
    n = round(d / .42); r = m.dice
    for i in range(n):
        z = -e + d * (i + .5) / n; t = math.atan2(Y(z + .1) - Y(z - .1), .2)
        m.bar((-w / 2, Y(z) - .03 + r.uniform(-.02, 0), z), (w / 2, Y(z) - .03 + r.uniform(-.02, 0), z), .34, .06, 'Wood', BOARD, up=(0, math.cos(t), -math.sin(t)), much=.2)
    k = 14
    for s in (-1, 1):
        for up in (-.05, .95): m.tube([U(s * w / 2, Y(-e + d * i / k) + up, -e + d * i / k) for i in range(k + 1)], .035, 'Straw', ROPE, seg=3, alpha=1)
        for i in range(1, k): z = -e + d * i / k; m.pole((s * w / 2, Y(z), z), (s * w / 2, Y(z) + .95, z), .015, seg=3, mat='Straw', col=ROPE, caps=False)
        for z in (-e, e): m.pole((s * .8, -.4, z), (s * .8, 1.35, z), .14, .12, 6, col=DARK)


def struts(m, w, h, d):
    """What holds a bridge up from the cliffs on either side."""
    for s in (-1, 1):
        for x in (-w / 2, w / 2): m.bar((x, -h, s * d / 2), (x, -.05, s * 2.4), .22, .24, col=DARK, cut=9); m.bar((x, -h, s * d / 2), (x, -.05, s * 5.6), .18, .2, col=DARK, cut=9)
        for z, y in ((2.4, -.12), (5.6, -.12)): m.bar((-w / 2 - .1, y, s * z), (w / 2 + .1, y, s * z), .2, .22, col=DARK)


def log(m, w, h, d):
    m.pole((0, -.05, -d / 2), (0, .05, d / 2), .48, .35, 8, 'Wood', '#5b4a3c')
    r = m.dice
    for _ in range(12): z = r.uniform(-.42, .42) * d; m.card((r.uniform(-.25, .25), .3, z), .5, .3, r.uniform(0, 3), 3, m.jitter('#6f8145', .15))
    for s, l, a in ((-1, .3, 1.1), (1, .12, .7), (-1, -.2, .9)): m.pole((s * .3, .1, l * d), (s * (.3 + a * .6), .1 + a * .4, l * d + .5), .09, .05, 5, 'Wood', '#5b4a3c')


def burner(m, w, h, d):
    """Where incense is burnt, in front of the hall."""
    r = w / 2
    m.lathe([(r * .55, 0), (r * .5, h * .2), (r * .98, h * .55), (r, h * .8), (r * .92, h)], 'Iron', '#5f6a52', seg=8, alpha=1, smooth=40); m.pole((0, h * .8, 0), (0, h * .97, 0), r * .9, seg=8, mat='Paint', col='#8f8a80', smooth=False)
    for i in range(5): a = i * 1.26; m.pole((math.sin(a) * .2, h * .9, math.cos(a) * .2), (math.sin(a) * .22, h + .22, math.cos(a) * .22), .012, seg=3, mat='Paint', col='#7a4a38')


def block(m, w, h, d):
    m.block((-w / 2, 0, -d / 2), (w / 2, h, d / 2), 'Stone', STONE, skip='b')
    m.block((-w / 2 - .3, 0, -d / 2), (-w / 2, h * .5, d / 2), 'Stone', m.jitter(STONE, .06), skip='be')


def pillar(m, w, h, d):
    m.pole((0, 0, 0), (0, h, 0), w / 2, seg=8, mat='Paint', col=RED, caps=False)
    m.pole((0, 0, 0), (0, .14, 0), w * .62, seg=8, mat='Stone', col=STONE, smooth=False); m.block((-w * .8, h - .34, -w * .35), (w * .8, h - .1, w * .35), 'Wood', TIMBER)


def altar(m, w, h, d):
    """Black lacquer and gold: a stepped table with candles, and a golden screen behind it."""
    m.block((-w / 2, 0, -d / 2), (w / 2, h * .6, d / 2), 'Paint', '#1f1512', skip='b'); m.block((-w / 2 + .3, h * .6, -d / 2 + .15), (w / 2, h, d / 2 - .15), 'Paint', '#2a1a14', skip='b')
    m.block((-w / 2 - .02, h * .5, -d / 2 - .01), (w / 2, h * .6, d / 2 + .01), 'Paint', GOLD)
    m.face((-w / 2 - .01, .06, -.9), (-w / 2 - .01, .06, .9), (-w / 2 - .01, h * .48, .9), (-w / 2 - .01, h * .48, -.9), 'Cloth', '#8a3a2a', (-1, 0, 0), along=(0, 1, 0))
    m.lathe([(.32, 0), (.38, .1), (.2, .2), (.24, .4), (.16, .75), (.11, .8), (.13, .95), (.02, 1.1)], 'Paint', GOLD, U(.18, h, 0), seg=7, alpha=1, smooth=50)
    for s in (-1, 1):
        m.lathe([(.09, 0), (.03, .06), (.03, .3), (.08, .34)], 'Paint', GOLD, U(-.1, h, s * .75), seg=5, alpha=1); m.pole((-.1, h + .34, s * .75), (-.1, h + .54, s * .75), .035, seg=5, mat='Paint', col='#e8e0cc')
        m.lathe([(.07, 0), (.11, .12), (.05, .24)], 'Paint', '#3f5a63', U(-.2, h * .6, s * 1.2), seg=6, alpha=1)


def pagoda(m, wide, base_high, _, tiers=5, narrower=1.05):
    """Each roof can be climbed to from the one below. The same numbers as in VillageTemple.Pagoda."""
    m0 = m.place.copy()
    def stand(y, yaw=0): m.stand((0, y, 0), yaw); m.place = m0 @ m.place
    stand(0)
    e = wide / 2 + 1.5
    m.block((-e, 0, -e), (e, base_high, e), 'Stone', STONE, skip='b'); m.block((e, 0, -1.2), (e + .5, .35, 1.2), 'Stone', STONE, skip='b')
    y, w = base_high, wide
    for t in range(tiers):
        high, h, last = (3.0 if t == 0 else 1.75), w / 2, t == tiers - 1
        for a in range(4):
            stand(y, a * 90)
            m.face((-h, 0, h), (h, 0, h), (h, high, h), (-h, high, h), 'Plaster', '#e2dccb', (0, 0, 1), along=(0, 1, 0))
            for i in range(4): u = -h + 2 * h * i / 3; m.block((u - .11, 0, h - .06), (u + .11, high, h + .08), 'Paint', RED, skip='b')
            for v in (.06, high - .2): m.block((-h - .08, v, h - .04), (h + .08, v + .18, h + .1), 'Paint', RED)
            u, top = h / 3 - .1, high - .3 if t else 2.3
            m.face((-u, .28, h + .03), (u, .28, h + .03), (u, top, h + .03), (-u, top, h + .03), 'Boards', '#5a3423', (0, 0, 1), along=(0, 1, 0))
            for i in (-1, 1): m.face((i * (h * .66) - u * .7, .5, h + .03), (i * (h * .66) + u * .7, .5, h + .03), (i * (h * .66) + u * .7, top - .2, h + .03), (i * (h * .66) - u * .7, top - .2, h + .03), 'Bars', '#6e4a30', (0, 0, 1), along=(0, 1, 0))
            if t:  # a balcony, just wide enough to stand on
                m.block((-h - .55, -.1, h), (h + .55, 0, h + .55), 'Boards', TIMBER)
                for v in (.32, .6): m.bar((-h - .54, v, h + .5), (h + .54, v, h + .5), .06, .07, 'Paint', RED, much=0)
                for i in range(5): u = -h - .5 + (2 * h + 1) * i / 4; m.block((u - .04, 0, h + .46), (u + .04, .64, h + .54), 'Paint', RED, skip='b')
            for i in range(7): u = -h - .9 + (2 * h + 1.8) * i / 6; m.bar((u, high - .05, h), (u * 1.1, high - .32, h + 1.35), .09, .11, 'Paint', RED, much=0)
        out, inn = h + 1.75, .12 if last else h - .85
        rise = (out - inn) * (.62 if last else .44); lo = high - .22
        stand(y)
        c = lambda r, yy: [(-r, yy, -r), (r, yy, -r), (r, yy, r), (-r, yy, r)]
        a, b = c(out, lo), c(inn, lo + rise)
        for i in range(4): art.tiled(m, a[i], a[(i + 1) % 4], b[(i + 1) % 4], b[i], .2)
        for i in range(4):
            q = Vector(a[i]); o = Vector((q.x, 0, q.z)).normalized()
            art.ridge(m, q, b[i], .2, .08, False); m.bar(q, q + o * .3 + Vector((0, .16, 0)), .18, .16, 'Stone', art.SLATE)  # corners that turn up
            m.pole(q + o * .05 - Vector((0, .45, 0)), q + o * .05 - Vector((0, .12, 0)), .02, .07, 5, 'Iron', '#6f6a45')
        y += lo + rise + (.02 if last else .1); w -= 0 if last else narrower
    stand(y - .15)
    m.block((-.4, 0, -.4), (.4, .35, .4), 'Iron', '#7a6a3a'); m.pole((0, 0, 0), (0, 4.4, 0), .07, .03, 5, 'Iron', '#7a6a3a')
    for i in range(7): m.pole((0, .8 + i * .38, 0), (0, .88 + i * .38, 0), .42 - i * .035, seg=8, mat='Iron', col='#8a7740', smooth=False)
    m.ball(U(0, 4.4, 0), .14, 'Iron', '#a08a48', alpha=1); m.place = m0


def bell(m, w, h, d):
    """The bell, under a roof of its own."""
    e = w / 2
    m.block((-e, 0, -e), (e, .6, e), 'Stone', STONE, skip='b')
    for a in (-1, 1):
        for b in (-1, 1): m.pole((a * 1.55, .6, b * 1.55), (a * 1.55, 4, b * 1.55), .17, .15, 6, 'Paint', RED, caps=False)
    for s in (-1, 1): m.bar((-1.8, 3.7, s * 1.55), (1.8, 3.7, s * 1.55), .16, .24, col=DARK); m.bar((s * 1.55, 3.9, -1.8), (s * 1.55, 3.9, 1.8), .16, .24, col=DARK)
    m.bar((-1.6, 3.9, 0), (1.6, 3.9, 0), .22, .26, col=DARK)
    m.lathe([(.62, 0), (.6, .5), (.5, 1.1), (.3, 1.42), (.06, 1.5)], 'Iron', '#5f6a52', U(0, 2.1, 0), seg=8, alpha=1, smooth=50); m.ring(U(0, 3.7, 0), .12, .04, 'Iron', '#5f6a52', seg=6, rot=(90, 0, 0), alpha=1)
    m.pole((0, 2.1, 0), (0, 2.13, 0), .56, seg=8, mat='Paint', col='#14120f', smooth=False)
    m.pole((.8, 2.6, 0), (2.5, 2.6, 0), .13, seg=6, col=TIMBER)
    for u in (1.1, 2.1): m.pole((u, 2.7, 0), (u, 3.8, 0), .02, seg=3, mat='Straw', col=ROPE, caps=False)
    roof(m, -1.5, -1.5, 3, 3, 3.9, eave=1.4, pitch=.62)


def pond(m, w, h, d):
    """Frozen over."""
    n = 12; P = lambda i, k=1.0, y=h: (math.sin(math.tau * (i + .5) / n) * w * k, y, math.cos(math.tau * (i + .5) / n) * d * k); r = m.dice
    for i in range(n):
        m.face((0, h, 0), P(i, .55), P(i + 1, .55), P(i + 1, .55), 'Ice', '#8fb0c8', (0, 1, 0)); m.face(P(i, .55), P(i, 1), P(i + 1, 1), P(i + 1, .55), 'Ice', m.jitter('#9fbdd2', .06), (0, 1, 0))
        for f in (.2, .6): q = Vector(P(i, 1.03, .0)).lerp(Vector(P(i + 1, 1.03, .0)), f + r.uniform(-.1, .1)); m.rock(q, r.uniform(.16, .4), col='#8d93a0', seed=int(r.integers(1 << 30)), squash=.45)


def noren(m, w, h, d):
    """The cloth over a shop's door."""
    n = 4; col = CLOTH[int(m.dice.integers(5))]
    for i in range(n):
        a, b = -w / 2 + w * i / n + .02, -w / 2 + w * (i + 1) / n - .02
        m.face((a, -h, 0), (b, -h, 0), (b, 0, 0), (a, 0, 0), 'Cloth', m.jitter(col, .06), (0, 0, 1), along=(0, 1, 0))
        if i in (1, 2): m.face((a if i == 1 else a - .04, -h * .68, .006), (b + .04 if i == 1 else b, -h * .68, .006), (b + .04 if i == 1 else b, -h * .3, .006), (a if i == 1 else a - .04, -h * .3, .006), 'Cloth', '#ddd4c0', (0, 0, 1), along=(0, 1, 0))
    m.pole((-w / 2 - .1, .02, 0), (w / 2 + .1, .02, 0), .03, seg=4, mat='Paint', col=BAMBOO)


def sign(m, w, h, d):
    m.block((-w / 2, 0, -d / 2), (w / 2, h, d / 2), 'Wood', DARK); r = m.dice
    for i in range(3):  # what it says is a few strokes
        y = h * (.2 + .26 * i); m.block((-w * .26, y, d / 2), (w * .26, y + .05, d / 2 + .012), 'Paint', '#d9cba6'); m.block((-.03, y - .07, d / 2), (.03, y + .16, d / 2 + .012), 'Paint', '#d9cba6')


def washing(m, w, h, d):
    for z in (-d / 2 + .1, d / 2 - .1): m.pole((0, 0, z), (0, h, z), .05, seg=5, mat='Paint', col=BAMBOO)
    m.pole((0, h - .1, -d / 2 - .1), (0, h - .1, d / 2 + .1), .025, seg=4, mat='Paint', col=BAMBOO)
    for i in range(3): a = -d / 2 + .25 + i * .7; m.face((0, h * .5, a), (0, h * .5, a + .56), (0, h - .11, a + .56), (0, h - .11, a), 'Cloth', ('#c9c2b0', '#33486b', '#8a3b34')[i], (1, 0, 0))


def stage(m, w, y, _):
    """The drum's tower in the middle of a festival."""
    w /= 2; m0 = m.place.copy()
    for a in (-1, 1):
        for b in (-1, 1): m.pole((a * w, 0, b * w), (a * w, y + 2.5, b * w), .13, .11, 6, 'Paint', RED, caps=False)
    m.block((-w - .5, y - .16, -w - .5), (w + .5, y, w + .5), 'Boards', BOARD)
    for a in range(4):
        m.stand((0, 0, 0), a * 90); m.place = m0 @ m.place
        m.face((-w, 0, w - .02), (w, 0, w - .02), (w, .55, w - .02), (-w, .55, w - .02), 'Boards', TIMBER, (0, 0, 1), along=(0, 1, 0)); curtain(m, -w, w, .5, y - .16, w + .02, 9)
        for v in (.35, .7): m.bar((-w - .5, y + v, w + .45), (w + .5, y + v, w + .45), .06, .07, 'Paint', RED, much=0)
        for i in range(5): u = -w - .45 + (2 * w + .9) * i / 4; m.block((u - .04, y, w + .41), (u + .04, y + .75, w + .49), 'Paint', RED, skip='b')
        for i in range(5): small(m, (-w + .1 + (2 * w - .2) * i / 4, y + 2.02, w + .62), .7)
    m.place = m0
    roof(m, -2, -2, 4, 4, y + 2.5, eave=.8, pitch=.5)


def car(m, w, h, d):
    """A festival car on four wheels, as high as a roof."""
    for a in (-1, 1):
        for b in (-1, 1): m.ring(U(a * 1.15, .62, b * 1.3), .55, .1, 'Wood', DARK, seg=10, rot=(0, 90, 0), alpha=1); m.pole((a * 1.02, .62, b * 1.3), (a * 1.28, .62, b * 1.3), .3, seg=8, col=TIMBER)
    m.block((-1.0, .3, -2.2), (1.0, 1.1, 2.2), 'Wood', DARK); m.block((-1.25, 1.1, -2.2), (1.25, 1.25, 2.2), 'Paint', RED)
    for s in (-1, 1):
        m.face((s * 1.1, 1.25, -1.7), (s * 1.1, 1.25, 1.7), (s * 1.1, 2.7, 1.7), (s * 1.1, 2.7, -1.7), 'Cloth', '#8a2f3c', (s, 0, 0)); m.face((s * 1.11, 1.7, -1.7), (s * 1.11, 1.7, 1.7), (s * 1.11, 2.1, 1.7), (s * 1.11, 2.1, -1.7), 'Cloth', GOLD, (s, 0, 0))
        m.face((-1.1, 1.25, s * 1.7), (1.1, 1.25, s * 1.7), (1.1, 2.7, s * 1.7), (-1.1, 2.7, s * 1.7), 'Cloth', '#2f4a6e', (0, 0, s))
        for b in (-1, 1): m.pole((s * 1.15, 1.25, b * 1.75), (s * 1.15, 4.7, b * 1.75), .09, seg=5, mat='Paint', col='#1b1a20')
    m.block((-1.35, 2.7, -1.95), (1.35, 2.85, 1.95), 'Boards', BOARD)
    for v in (3.1, 3.41):
        for s in (-1, 1): m.bar((s * 1.3, v, -1.9), (s * 1.3, v, 1.9), .06, .07, 'Paint', RED, much=0)
    roof(m, -1.2, -1.8, 2.4, 3.6, 0, 4.7, roof='Gable', eave=.6, pitch=.6, thick=.1)
    m.pole((0, 5.7, 0), (0, 9.2, 0), .07, .03, 5, 'Paint', GOLD); m.ball(U(0, 9.2, 0), .2, 'Paint', '#d9b04a', alpha=1)
    for a in (-1, 1):
        for b in (-1, 0, 1): small(m, (a * 1.72, 4.22, b * 1.6))


def counter(m, w, h, d):
    """What a shop sells from. A low table has tea on it instead."""
    if h < .6: return art.table(m, w, h, d)
    m.block((-w / 2, 0, -d / 2), (w / 2, h - .06, d / 2), 'Boards', BOARD, skip='b'); m.block((-w / 2 - .02, h - .06, -d / 2 - .02), (w / 2 + .02, h, d / 2 + .02), 'Wood', TIMBER)
    r = m.dice
    for i in range(3):
        x, c = -w * .33 + i * w * .33, ('#c9702a', '#5e7a3a', '#b9b09a', '#8a3b34')[int(r.integers(4))]
        m.pole((x, h, 0), (x, h + .08, 0), .18, .24, 7, 'Straw', STRAW)
        for k in range(3): m.ball(U(x + math.sin(k * 2.1) * .09, h + .1, math.cos(k * 2.1) * .09), .075, 'Paint', m.jitter(c, .1), alpha=1)


def afloat(m, w, h, d): m.merge(things.LampAfloat(), Matrix.Translation(U(0, .26, 0)))


MAKE = {**art.MAKE, **dict(Deck=boards_on_posts, Railing=railing, Boat=boat, Barge=lambda *a: boat(*a, cabin=True), LampPost=lamp_post, Net=net, Island=island, Shrine=shrine, GreatTorii=great_torii, Beam=beam, Steps=steps, Landing=landing,
        Stilts=stilts, Weir=weir, Wheel=wheel, RopeBridge=rope_bridge, Struts=struts, Log=log, Burner=burner, Block=block, Pillar=pillar, Altar=altar, Pagoda=pagoda, Bell=bell, Pond=pond, Noren=noren, Sign=sign, Washing=washing,
        Stage=stage, StageDrum=art.drum, Car=car, Table=counter, Afloat=afloat)}


# ---------------------------------------------------------------- houses

def piles(m, h):
    """What a house stands on in the water: posts, with a deck round it where it has a porch."""
    x0, z0, x1, z1, y, t = h['x'], h['z'], h['x'] + h['wide'], h['z'] + h['deep'], h['floor'], h['thick'] / 2
    s, n, w, e = h['porch']; top = y - .06
    for on, a in ((s, (x0 - w, x1 + e, z0 - s, z0 - t)), (n, (x0 - w, x1 + e, z1 + t, z1 + n)), (w, (x0 - w, x0 - t, z0 - t, z1 + t)), (e, (x1 + t, x1 + e, z0 - t, z1 + t))):
        if on: art.boards(m, *a, top, .2, 'x' if a[1] - a[0] > a[3] - a[2] else 'z', BOARD, 'Boards')
    X0, X1, Z0, Z1 = x0 - (w or t), x1 + (e or t), z0 - (s or t), z1 + (n or t)
    m.block((X0, top - .24, Z0), (X1, top - .01, Z1), 'Wood', TIMBER, skip='tb')
    m.block((x0 - t, top - .1, z0 - t), (x1 + t, y, z1 + t), 'Wood', DARK, skip='tb')
    m.block((X0 + .16, 0, Z0 + .16), (X1 - .16, top - .1, Z1 - .16), 'Boards', '#33251b', skip='tb')
    i, j = round((X1 - X0) / 2.2), round((Z1 - Z0) / 2.2)
    for a in range(i + 1):
        for b in range(j + 1):
            if 0 < a < i and 0 < b < j: continue
            x, z = X0 + .12 + (X1 - X0 - .24) * a / i, Z0 + .12 + (Z1 - Z0 - .24) * b / j
            m.pole((x, 0, z), (x, top - .2, z), .13, .12, 5, col=m.jitter(TIMBER, .1), caps=False, cut=9)


def shut(m, h):
    """Nobody is up: its doors are part of the wall, and behind the lattice it is dark."""
    y = h['floor']
    for bays, along, bx, bz, o in ((h['north'], True, h['x'], h['z'] + h['deep'], 1), (h['south'], True, h['x'], h['z'], -1)):
        for i, c in enumerate(bays):
            if c == 'W':
                m.block((bx + i + .04, y + .03, bz - .016), (bx + i + .96, y + 1.97, bz + .016), 'Boards', BOARD, much=.1, cut=3)
                for v in (.08, 1.0, 1.92): m.block((bx + i + .04, y + v - .05, bz - .03), (bx + i + .96, y + v + .05, bz + .03), 'Wood', TIMBER, cut=3)
            if c == 'L': m.face((bx + i, y + .8, bz - o * .1), (bx + i + 1, y + .8, bz - o * .1), (bx + i + 1, y + 2.05, bz - o * .1), (bx + i, y + 2.05, bz - o * .1), 'Paint', '#15110f', (0, 0, o))


def house(m, V, i, look):
    h = V['houses'][i]; paint, within, kinds = look; foot = h['foot']; within = within or paint
    if not h['upper']:
        m.stand((0, foot, 0)); low = dict(h, floor=h['floor'] - foot)
        if h['name'] == 'Bridge': m.block((h['x'] - .1, 0, h['z']), (h['x'] + h['wide'] + .1, low['floor'] - .02, h['z'] + h['deep']), 'Wood', TIMBER)
        elif V['name'] == 'Lake': piles(m, low)
        else: art.base_(m, low)
        m.stand()
    art.walls(m, h, paint, within)
    x0, x1, z0, z1, top = h['x'], h['x'] + h['wide'], h['z'], h['z'] + h['deep'], h['floor'] + h['high']
    a, b, c, d = h['hole']; hole = (a, c, b, d) if c > a else None
    art.rooms(m, i, kinds, hole); art.roof(m, h)
    if h['shut']: return shut(m, h)
    if h['roof'] == 'Skirt':  # under the floor of the one on top
        up = next(u for u in V['houses'] if u['upper'] and x0 < u['x'] < x1 and z0 < u['z'] < z1); a, b, c, d = up['hole']; y = up['floor']
        art.ceiling(m, x0, x1, z0, z1, y - .205, (a, c, b, d))
        for p, q in (((a, b), (c, b)), ((a, d), (c, d)), ((a, b), (a, d)), ((c, b), (c, d))):
            if p[0] == q[0] in (up['x'], up['x'] + up['wide']) or p[1] == q[1] in (up['z'], up['z'] + up['deep']): continue
            m.bar((p[0], y - .115, p[1]), (q[0], y - .115, q[1]), .1, .23, col=DARK)
    elif not h['lofty']: art.ceiling(m, x0, x1, z0, z1, top - .02)


def under(h, x, z):
    """How high the underside of its roof is over a spot, or None beside it."""
    e = h['eave']; u = min(x - h['x'] + e, h['x'] + h['wide'] + e - x); v = min(z - h['z'] + e, h['z'] + h['deep'] + e - z)
    if min(u, v) < 0: return None
    long = h['wide'] >= h['deep']
    if h['roof'] == 'Gable': r = v if long else u
    else: r = min(u, v)
    if h['roof'] == 'Skirt' and r > e + h['inset']: return None
    return h['floor'] + h['high'] + .22 - e * h['pitch'] + r * h['pitch'] - .24


def hook(m, V, l):
    """What a lantern hangs from: up to the roof or the ceiling over it."""
    if l['kind'] != 'Hanging': return
    x, y, z = l['at']
    for p in V['props']:
        if p['name'] == 'LampPost' and math.dist((x, z), (p['at'][0], p['at'][2])) < .8: return
    tops = [t for h in V['houses'] for t in [under(h, x, z)] if t and t > y + .2]
    if l['room'] >= 0: tops.append(V['rooms'][l['room']]['max'][1]) if not V['houses'][V['rooms'][l['room']]['house']]['lofty'] else None
    top = min(tops, default=y + .75)
    m.pole((x, y + .2, z), (x, top, z), .014, seg=3, mat='Iron', col=IRON, cut=9, caps=False)


# ---------------------------------------------------------------- putting it together

def halves(V):
    """What is there twice, half a turn round the middle from one another (the southern one of each), and what is there once. Houses by number."""
    def twin(key, spots):
        x, y, z = spots; return any(k == key and math.dist((x, y, z), (-a, b, -c)) < .02 for k, (a, b, c) in all_)
    side, rest = {}, {}
    for what, key, spot in (('houses', lambda h: (h['name'], h['wide'], h['deep'], h['floor']), lambda h: (h['x'] + h['wide'] / 2, h['floor'], h['z'] + h['deep'] / 2)), ('props', lambda p: (p['name'], *(round(s, 2) for s in p['size'])), lambda p: p['at']),
                           ('lamps', lambda l: (l['kind'], l['room'] < 0), lambda l: l['at'])):
        all_ = [(key(q), spot(q)) for q in V[what]]; side[what], rest[what] = [], []
        for i, q in enumerate(V[what]):
            x, y, z = spot(q)
            if not twin(key(q), (x, y, z)) or math.hypot(x, z) < .01: rest[what].append(i)
            elif (z, x) < (0, 0): side[what].append(i)
    return side, rest


TREES = ('Pine', 'Cherry', 'Bamboo')


def build(name, part):
    V = village(name); m = Model(name + part, NAMES.index(name) * 10 + 20)
    which = halves(V)[part == 'Rest']
    was, art.V = art.V, V
    snow = name == 'Temple'
    try:
        with snowed(snow):
            for i in which['houses']:
                n = V['houses'][i]['name']
                with paints(**(TEMPLE_WOOD if n in ('Gallery', 'Hall') else {})): house(m, V, i, HOUSES[name][n])
            for i in which['props']:
                p = V['props'][i]
                if p['name'] in TREES: continue
                m.stand(p['at'], p['yaw'])
                with paints(**(TEMPLE_WOOD if snow and p['name'] == 'Gate' else {})): MAKE[p['name']](m, *p['size'])
                if snow and p['name'] == 'Toro': m.pole((0, 1.43, 0), (0, 1.56, 0), .3, .12, 6, 'Snow', SNOW, smooth=False)
                if snow and p['name'] in ('Wood', 'Crate') and abs(p['at'][1]) < .1: w, h, d = p['size']; m.block((-w * .46, h - .01, -d * .44), (w * .46, h + .04, d * .44), 'Snow', SNOW, skip='b')
            m.stand()
            for i in which['lamps']: hook(m, V, V['lamps'][i])
    finally: art.V = was
    return m, V


def rope(m, l, lanterns=0):
    P = lambda t: [l['a'][k] + (l['b'][k] - l['a'][k]) * t - (l['sag'] * 4 * t * (1 - t) if k == 1 else 0) for k in range(3)]
    m.tube([U(*P(i / 10)) for i in range(11)], .03, 'Straw', ROPE, seg=3, alpha=1)
    for i in range(lanterns): x, y, z = P((i + .5) / lanterns); small(m, (x, y - .2, z))


def side(name): return build(name, 'Side')[0].bake()


def rest(name):
    m, V = build(name, 'Rest')
    for l in V['lines']:
        if l['kind'] == 'Rope': rope(m, l, round(math.dist(l['a'], l['b']) / 1.25) if name == 'Town' else 0)
    if name == 'Gorge':  # what the two big houses rest on where they hang out over the drop
        for x, z, s in ((-13.5, -6.9, -1), (13.5, 6.9, 1)):
            for i in range(6): u = x - 6.2 + 12.4 * i / 5; m.bar((u, -.1, s * 4.75), (u, -.1, s * 8.4), .16, .2, col=TIMBER)
            m.face((x - 6.6, .0, s * 4.8), (x + 6.6, .0, s * 4.8), (x + 6.6, .0, s * 8.1), (x - 6.6, .0, s * 8.1), 'Boards', '#4a3828', (0, -1, 0), along=(1, 0, 0))
    return m.bake()


def trees(name):
    """village.py's trees, each from where its foot is. In the temple there is snow on them."""
    V = village(name); m = Model(name + 'Trees', 9); r = np.random.default_rng(4); was = art.V
    props = [p for p in V['props'] if p['name'] in TREES]
    if name in ('Gorge', 'Temple'):  # and some beyond the wall
        q = np.random.default_rng(41); spots = []
        while len(spots) < 26:
            x, z = q.uniform(-46, 46), q.uniform(-40, 40)
            if abs(x) < 31.5 and abs(z) < 25.5 or name == 'Gorge' and abs(z) < 12 or any(math.dist((x, z), s) < 5 for s in spots): continue
            spots.append((x, z)); props.append(dict(name='Pine', at=[x, 0, z], size=[.5, q.uniform(6.5, 10), .5]))
    for y in sorted({p['at'][1] for p in props}):
        here = [dict(p, at=[p['at'][0], 0, p['at'][2]]) for p in props if p['at'][1] == y]
        near = lambda l: any(p['name'] != 'Bamboo' and math.hypot(l['a'][0] - p['at'][0], l['a'][2] - p['at'][2]) < .5 for p in here)
        lines = [dict(l, a=[l['a'][0], l['a'][1] - y, l['a'][2]], b=[l['b'][0], l['b'][1] - y, l['b'][2]]) for l in V['lines'] if l['kind'] == 'Branch' and near(l)]
        for p in here:  # those beyond the wall have nothing to run out on
            if p['name'] != 'Bamboo' and not any(math.hypot(l['a'][0] - p['at'][0], l['a'][2] - p['at'][2]) < .5 for l in lines):
                for i, f in enumerate((.35, .55)): a = i * 2.3 + p['at'][0]; d = (math.sin(a), math.cos(a)); b = p['size'][1] * f; lines.append(dict(kind='Branch', a=[p['at'][0] + d[0] * .22, b, p['at'][2] + d[1] * .22], b=[p['at'][0] + d[0] * 2.4, b + .25, p['at'][2] + d[1] * 2.4]))
        art.V = dict(props=here, lines=lines)
        if any(p['name'] != 'Bamboo' for p in here): m.merge(art.Trees(), Matrix.Translation((0, 0, y)))
        if any(p['name'] == 'Bamboo' for p in here): m.merge(art.Bamboo(), Matrix.Translation((0, 0, y)))
    art.V = was
    if name == 'Temple':
        for (_, mat), b in m.bins.items():
            if mat != 'Leaf': continue
            k = 0
            for f in b['f']:
                s = .78 if r.uniform() < .7 else .3
                for _ in f: c = b['c'][k]; b['c'][k] = (*(c[i] * (1 - s) + (.80, .86, .96)[i] * s for i in range(3)), c[3]); k += 1
    return m


# ---------------------------------------------------------------- the ground

def shade_by(V, name):
    """Boxes where the houses are, for the shade they throw on the ground."""
    m = Model('shade', 1)
    for h in V['houses']:
        if h['upper']: continue
        s, n, w, e = h['porch']; x0, x1, z0, z1 = h['x'], h['x'] + h['wide'], h['z'], h['z'] + h['deep']; y = h['floor'] + h['high']; f = h['foot']
        m.block((x0, f, z0), (x1, y, z1), 'Wood', TIMBER, cut=99); m.block((x0 - .8, y, z0 - .8), (x1 + .8, y + .3, z1 + .8), 'Wood', TIMBER, cut=99)
        if any(h['porch']): m.block((x0 - w, f, z0 - s), (x1 + e, h['floor'], z1 + n), 'Wood', TIMBER, cut=99)
    for p in V['props']:
        if p['name'] in ('Fence', 'Pagoda', 'Bell', 'Stage', 'Well', 'Crate', 'Cart', 'Gate', 'Steps', 'Stall', 'Car'):
            w, h, d = p['size']; m.stand(p['at'], p['yaw']); m.block((-w / 2, 0, -d / 2), (w / 2, h, d / 2), 'Wood', TIMBER, cut=99)
    return m.stand()


def distance(V, *extra):
    """How far a spot is from the nearest wall; below 0 inside."""
    b = [(h['x'] - h['porch'][2], h['x'] + h['wide'] + h['porch'][3], h['z'] - h['porch'][0], h['z'] + h['deep'] + h['porch'][1]) for h in V['houses'] if not h['upper']] + list(extra)
    return lambda x, z: min([max(a - x, x - c, d - z, z - e) for a, c, d, e in b] + [28 - abs(x), 22 - abs(z)])


def LakeEarth():
    V = village('Lake'); m = Model('LakeEarth', 71); r = m.dice
    over = [(p['at'][0], p['at'][2], *((p['size'][0], p['size'][2]) if p['yaw'] % 180 == 0 else (p['size'][2], p['size'][0]))) for p in V['props'] if p['name'] == 'Deck'] + [(h['x'] + h['wide'] / 2, h['z'] + h['deep'] / 2, h['wide'] + 3.5, h['deep'] + 3.5) for h in V['houses']]
    free = lambda x, z: abs(x) < 27.7 and abs(z) < 21.7 and all(abs(x - a) > w / 2 + .35 or abs(z - b) > d / 2 + .35 for a, b, w, d in over)
    # Reeds and lily pads, and stones that just show
    for cx, cz, w in ((-25, -6, 3), (25, 6, 3), (-25.5, 6, 2.5), (25.5, -6, 2.5), (9.5, 21, 1.6), (-9.5, -21.3, 1.0), (24.6, 20.6, 1.4), (-24.6, -21.6, .5)):
        grass(m, 70, (cx - w, cx + w, cz - w, cz + w), lambda x, z: math.exp(-((x - cx) ** 2 + (z - cz) ** 2) / w) if free(x, z) else 0, -.15, '#75864a', (1.0, 1.8))
    for _ in range(120):
        c = [(-7, 7.5), (7.5, -7.3), (11, 8), (-11.5, -8.3), (3, -1)][r.integers(5)]; x, z = c[0] + r.normal() * 1.7, c[1] + r.normal() * .9
        if not free(x, z): continue
        m.flag((x, .015, z), r.uniform(.16, .36), 'Paint', '#46603a', r.uniform(0, 6), .02, 7)
        if r.uniform() < .12: m.lathe([(.03, 0), (.12, .06), (.08, .16)], 'Paint', '#d9a3b4', U(x, .04, z), seg=5, alpha=1)
    for i in range(22):
        x, z = r.uniform(-26, 26), r.uniform(-9, 9)
        if abs(x + 17.5) > 7 and abs(x) > 6 and not (13 < x < 23 and abs(z) < 5): m.rock((x, -.25, z), r.uniform(.2, .42), col='#6b706e', seed=i)
    return m.bake(reach=1.2, rays=10)


def GorgeEarth():
    V = village('Gorge'); m = Model('GorgeEarth', 72); r = m.dice
    n1, n2 = soft(11), soft(12, lo=.5, hi=1.6); rock = '#6d6c69'
    RIM, FOOT, BED, LEDGE, UP, EDGE = 8.0, -7.0, -7.75, -3.4, 2.2, 9.6
    wall = distance(V)

    def paint(x, z):
        near = wall(x, z); c = mix(EARTH, MOSS, max(0, min(1, (n1(x, z) - .35) * 2 + max(0, 1.2 - max(0, near)) * .4))); k = .8 + .4 * n2(x, z)
        return tuple(min(1, v * k) for v in c)
    X = steps_to(-60, (-34, 6), (-28, 3), (-6, 1), (6, 1), (28, 1), (34, 3), (60, 6))
    for s in (1, -1):
        Z = [s * z for z in steps_to(-46, (-28, 6), (-22, 2), (-EDGE, .954), (-RIM, .8))]
        up = lambda x, z: s * x > 6 and s * z < -EDGE and abs(x) < 34.1 and abs(z) < 28.1
        land(m, X, sorted(Z), lambda x, z: 0, paint, keep=lambda x, z: not up(x, z))
        land(m, [s * x for x in steps_to(6, (28, 1), (34, 3))][::s], sorted(z for z in Z if abs(z) < 28.1 and abs(z) > EDGE - .01), lambda x, z: UP, paint)
        # The terrace is held by a wall of large stones
        b = .35
        S = lambda x, y, z: (s * x, y, s * z)
        for k in range(14): a0, a1 = 6 + 2 * k, 8 + 2 * k; m.face(S(a0 - (b if k == 0 else 0), 0, -EDGE + b), S(a1, 0, -EDGE + b), S(a1, UP, -EDGE), S(a0, UP, -EDGE), 'Stone', m.jitter('#7d7b76', .08), (0, .2, s), along=(0, 1, 0))
        for k in range(9): a0, a1 = -EDGE - 2 * k, -EDGE - 2 * k - 2; m.face(S(6 - b, 0, a0 + (b if k == 0 else 0)), S(6 - b, 0, a1), S(6, UP, a1), S(6, UP, a0), 'Stone', m.jitter('#7d7b76', .08), (-s, .2, 0), along=(0, 1, 0))
        # The cliff, as it is walked on (VillageGorge.Ground): to a ledge halfway, and on to the bottom
        prof = ((-RIM, 0), (-7.5, -1.5), (-7.2, LEDGE), (-6, LEDGE), (-5.5, -5.4), (-5, FOOT - .4 if s > 0 else BED - .2)); step = 2.0
        def P(x, i):
            z, y = prof[i]; j = i in (1, 4)
            return Vector((x, y + (n2(x * 2, i * 7) - .5) * (.5 if j else 0), s * (z + (n2(x * 1.7 + s * 9, i * 5) - .5) * (.3 if j else 0))))
        for i in range(5):
            for k in range(60):
                a = -60 + k * step
                m.face(P(a, i), P(a + step, i), P(a + step, i + 1), P(a, i + 1), 'Stone' if i != 2 else 'Earth', shade(rock, r.uniform(.72, 1.1)) if i != 2 else MOSS, (0, .8, s), cut=9)
        # Its foot is full of stones that fell
        for _ in range(26): x = r.uniform(-28, 40); m.rock((x, FOOT - .1 if s > 0 else FOOT - .35, -s * r.uniform(4.6, 5.1)), r.uniform(.2, .55), col='#6b6e6e', seed=int(r.integers(1 << 30)))
    # The dry bank by the mill, and the river's bed
    for k in range(47): a = -34 + k * 2; m.face((a, FOOT, -5.2), (a + 2, FOOT, -5.2), (a + 2, FOOT, -1.8), (a, FOOT, -1.8), 'Earth', m.jitter('#6a5c48', .1), (0, 1, 0)); m.face((a, FOOT, -1.8), (a + 2, FOOT, -1.8), (a + 2, BED, -.6), (a, BED, -.6), 'Earth', m.jitter('#57503f', .1), (0, 1, .3))
    m.face((-34, BED, -.7), (60, BED, -.7), (60, BED, 5.2), (-34, BED, 5.2), 'Earth', '#4e4a42', (0, 1, 0), cut=8)
    for i in range(46): x = r.uniform(-26, 40); m.rock((x, BED + .28, r.uniform(-.9, -.3) if r.uniform() < .5 else r.uniform(.6, 4.6)), r.uniform(.2, .5) * (1 if x < 27 else 1.6), col='#6b6e6e', seed=i)
    # In the west it comes over a wall of rock
    for i in range(6):
        y0, y1 = BED - .3 + i * 2.05, BED - .3 + (i + 1) * 2.05
        for k in range(8): z0, z1 = -8.8 + k * 2.2, -6.6 + k * 2.2; m.face((-28.2, y0, z0), (-28.2, y0, z1), (-28.2 - .05 * i, y1, z1), (-28.2 - .05 * i, y1, z0), 'Stone', shade(rock, r.uniform(.6, .95)), (1, 0, 0), cut=9)
    for i in range(14): m.rock((-27.6 + r.uniform(-.3, .9), BED + .3, r.uniform(-1, 5)), r.uniform(.4, .8), col='#6b6e6e', seed=90 + i)
    for i in range(34):
        z = -9 + 18 * i / 33
        if not -.8 < z < 3.9: m.rock((-28.9 + r.uniform(-.4, .1), 4.2, z), r.uniform(.6, 1.0), col='#5f605e', seed=200 + i)
    path(m, [(-20, -18.6), (-1, -18.6), (0, -16), (0, -8.6)], .62); path(m, [(20, 18.6), (1, 18.6), (0, 16), (0, 8.6)], .62)
    for s in (1, -1): path(m, [(s * .5, s * -13.7), (s * 2.3, s * -13.7)], .55)
    for s in (1, -1):
        flat = lambda x, z: -1 if s * x > 5.6 or abs(z) < 8.2 else wall(x, z)
        grass(m, 520, (-28, 28, min(s * -22, s * -8.2), max(s * -22, s * -8.2)), lambda x, z: 0 if flat(x, z) < .1 or abs(x) < 1.4 else max(0, 1 - flat(x, z) / .8) * .8 + max(0, n1(x, z) - .5) * 2 + (.5 if abs(z) < 9 else 0))
        grass(m, 260, (min(s * 6.2, s * 28), max(s * 6.2, s * 28), min(s * -22, s * -9.7), max(s * -22, s * -9.7)), lambda x, z: 0 if wall(x, z) < .1 else max(0, 1 - wall(x, z) / .8) * .8 + max(0, n1(x, z) - .5) * 2, UP)
        grass(m, 90, (-28, 28, min(s * -7.1, s * -6.1), max(s * -7.1, s * -6.1)), lambda x, z: .7, LEDGE)
    return m.bake(reach=1.6, rays=12, also=[shade_by(V, 'Gorge')])


def TempleEarth():
    V = village('Temple'); m = Model('TempleEarth', 73); r = m.dice; n1 = soft(21); wall = distance(V, (-25.3, -15.9, -4.7, 4.7), (19.2, 23.8, 13.2, 17.8))

    def paint(x, z):
        c = mix(SNOW, FROST, n1(x, z)); walk = max(0, 1 - max(0, abs(x) - 1.5) / .8) if abs(z) < 22 else 0
        for s in (-1, 1): walk = max(walk, max(0, 1 - max(0, abs(z) - .8) / .7) if 9 < s * x < 16 else 0)
        return mix(c, '#8b94a8', walk * .6)
    ice = lambda x, z: math.hypot((x + 20.5) / 5, (z + 14.2) / 3.4)
    E = steps_to(-60, (-34, 6), (-28, 3), (28, 1), (34, 3), (60, 6)); F = steps_to(-52, (-28, 6), (-22, 3), (22, 1), (28, 3), (52, 6))
    land(m, E, F, lambda x, z: -.08 if ice(x, z) < 1 else 0, paint, 'Snow')
    grey = '#8b93a3'
    path(m, [(0, -21), (0, -14)], .62, 0, grey); path(m, [(0, -11.5), (0, 11.5)], .62, 0, grey); path(m, [(0, 14), (0, 21)], .62, 0, grey)
    for s in (-1, 1): path(m, [(s * 9.5, 0), (s * 1.2, 0)], .55, 0, grey); path(m, [(s * 14.2, 0), (s * 15.4, 0)], .5, 0, grey)
    # It has blown against the walls
    for _ in range(170):
        x, z = r.uniform(-27.8, 27.8), r.uniform(-21.8, 21.8); w = wall(x, z)
        if .05 < w < .5 and ice(x, z) > 1.15: m.rock((x, -.06, z), r.uniform(.25, .6), 'Snow', SNOW, seed=int(r.integers(1 << 30)), squash=.28)
    for _ in range(26):
        x, z = r.uniform(-27, 27), r.uniform(-21, 21)
        if wall(x, z) > .5 and abs(x) > 2.4 and ice(x, z) > 1.1: m.rock((x, -.03, z), r.uniform(.1, .24), col='#7e8592', seed=int(r.integers(1 << 30)))
    grass(m, 340, (-28, 28, -22, 22), lambda x, z: 0 if wall(x, z) < .1 or ice(x, z) < 1.05 or abs(x) < 2 else max(0, 1 - wall(x, z) / .8) * .5 + max(0, n1(x, z) - .6) * 1.5 + (.7 if ice(x, z) < 1.3 else 0), 0, '#b3ab86', (.2, .42))
    return m.bake(reach=1.6, rays=12, also=[shade_by(V, 'Temple')])


def TownEarth():
    V = village('Town'); m = Model('TownEarth', 74); r = m.dice; n1, n2 = soft(31), soft(32, lo=.5, hi=1.6); wall = distance(V, (-2.5, 2.5, -2.5, 2.5))

    def paint(x, z):
        street = max(0, 1 - abs(z) / 7.5)
        c = mix(mix('#8b7760', '#a08a6c', street), MOSS, max(0, n1(x, z) - .5) * (1.6 if abs(z) > 14 else .3) + max(0, .8 - max(0, wall(x, z))) * (.7 if abs(z) > 14 else .15)); k = .82 + .36 * n2(x, z)
        return tuple(min(1, v * k) for v in c)
    E = steps_to(-60, (-34, 6), (-28, 3), (28, 1), (34, 3), (60, 6)); F = steps_to(-52, (-28, 6), (-22, 3), (22, 1), (28, 3), (52, 6))
    land(m, E, F, lambda x, z: 0, paint)
    # Flat stones: along the shops, and a gutter with stones over it in the lane
    for s in (-1, 1):
        path(m, [(-27.4, s * 6.2), (27.4, s * 6.2)], .56); path(m, [(-27.4, s * 16.4), (27.4, s * 16.4)], .5)
        for x in range(-27, 28): m.block((x - .5, 0, s * 6.55 - .1), (x + .5, .04, s * 6.55 + .1), 'Stone', m.jitter(STONE, .1), skip='bwe')
    for _ in range(60):
        x, z = r.uniform(-27, 27), r.uniform(-21, 21)
        if wall(x, z) > .25: m.rock((x, -.02, z), r.uniform(.05, .13), seed=int(r.integers(1 << 30)))
    grass(m, 900, (-28, 28, -22, 22), lambda x, z: 0 if wall(x, z) < .08 else (max(0, 1 - wall(x, z) / .5) * (.8 if abs(z) > 13.8 else .25) + max(0, n1(x, z) - .62) * (2 if abs(z) > 14 else .3)))
    # What the festival leaves in the street
    for _ in range(90):
        x, z = r.uniform(-27, 27), r.normal() * 3
        if wall(x, z) > .2: m.flag((x, 0, z), r.uniform(.03, .08), 'Paint', ('#c0453a', '#d8cfb8', '#c79a3a', '#4f6d92')[int(r.integers(4))], r.uniform(0, 6), .012, 4)
    return m.bake(reach=1.4, rays=12, also=[shade_by(V, 'Town')])


# ---------------------------------------------------------------- what lies far off

def far(gorge=False, snow=False):
    m = art.Far(False)
    if gorge:
        for s in (-1, 1): m.face((-75, -.05, s * 8.1), (75, -.05, s * 8.1), (75, -.05, s * 75), (-75, -.05, s * 75), 'Far', '#070a0e', (0, 1, 0), cut=999)
        for x in (-61, 61): m.face((x, -14, -12), (x, -14, 12), (x, 3, 12), (x, 3, -12), 'Far', '#070a0e', (-x, 0, 0), cut=999)
    if snow:
        m.face((-75, -.05, -75), (75, -.05, -75), (75, -.05, 75), (-75, -.05, 75), 'Far', '#1b2433', (0, 1, 0), cut=999)
        b = m.bins[('Body', 'Far')]
        for i, c in enumerate(b['c']): b['c'][i] = (*(min(1, v * 1.25 + a) for v, a in zip(c[:3], (.02, .028, .05))), c[3])
    return m


def GorgeFar(): return far(gorge=True)
def TempleFar(): return far(snow=True)


ALL = {f.__name__: f for f in (LakeEarth, GorgeEarth, TempleEarth, TownEarth, GorgeFar, TempleFar)}
for _n in NAMES:
    for _p, _f in (('Side', side), ('Rest', rest), ('Trees', trees))[:2 if _n == 'Town' else 3]: ALL[_n + _p] = (lambda f, n: lambda: f(n))(_f, _n)
