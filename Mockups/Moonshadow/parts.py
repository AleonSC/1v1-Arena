"""What the villages here are put together from: Moonshadow's own houses and props (Art/Moonshadow/village.py), and what it doesn't have yet.

Unity's metres, as in Village.cs: x east, y up, z north."""
import contextlib, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
os.environ.setdefault('MOON_WORK', os.path.join(HERE, 'work'))
sys.path.insert(0, os.path.join(HERE, '..', '..', 'Art', 'Moonshadow'))
import base
from base import *
import village as art, things

base.Model.bake = lambda self, **k: self  # the light is worked out for each picture here
kit.MATERIALS.update({'PaperLit': ('Shoji', 1.0, 0, 0), 'Snow': ('Dirt', 4.0, 0, 0), 'Water': ('Dirt', 1.0, 0, 0), 'Ice': ('Dirt', 1.0, 0, 0), 'Falls': ('Dirt', 1.0, 0, 0), 'Tiny': ('Dirt', 1.0, 0, 0)})
SNOW = '#dfe7f5'


@contextlib.contextmanager
def paints(**k):
    """The village's own colours, changed for a while: with paints(DARK='#8e2b22'): ..."""
    was = {n: getattr(art, n) for n in k}
    for n, v in k.items(): setattr(art, n, v)
    try: yield
    finally:
        for n, v in was.items(): setattr(art, n, v)


@contextlib.contextmanager
def snowed():
    """Every roof made in here has snow on it."""
    was = art.tiled

    def tiled(m, a, b, c, d, thick=.22, straw=False, step=2.4):
        was(m, a, b, c, d, thick, straw, step)
        a, b, c, d = (Vector(p) for p in (a, b, c, d))
        n = (b - a).cross(d - a); n = (n if n.y > 0 else -n).normalized() * min(.13, thick * .6)
        e = (b - a).normalized() * .1
        k = min(.3, .35 / max(.4, (d - a).length))
        lo0, lo1 = a.lerp(d, k) + e, b.lerp(c, k) - e
        hi0, hi1 = (d, c) if (c - d).length < .3 else (d + e, c - e)
        m.face(lo0 + n, lo1 + n, hi1 + n, hi0 + n, 'Snow', SNOW, n, cut=2.4)
        m.face(lo0, lo1, lo1 + n, lo0 + n, 'Snow', '#b9c6de', a - d, cut=2.4)
        for p, q, o in ((lo0, hi0, -e), (lo1, hi1, e)): m.face(p, q, q + n, p + n, 'Snow', '#b9c6de', o, cut=9)
    art.tiled = tiled
    try:
        with paints(SLATE='#aebbd2'): yield
    finally: art.tiled = was


# ---------------------------------------------------------------- the place itself

class Place:
    """One design: what is in it, and where the two of them start."""

    def __init__(self, name, spawns, moon, far=26):
        self.name, self.spawns, self.moon = name, spawns, moon
        self.m = Model(name, 1)
        self.lamps, self.extra, self.labels, self.rooms = [], [], [], 0

    def lamp(self, kind, x, y, z, lit=True, power=1.0, hook=0.0):
        self.lamps.append((kind, (x, y, z), lit, power))
        if hook: self.m.stand(); self.m.pole((x, y + .2, z), (x, y + .2 + hook, z), .014, seg=3, mat='Iron', col=IRON, cut=9, caps=False)

    def string(self, a, b, sag, n, big=.62, light=0.0):
        """Small lanterns on a rope from a to b, which can be run along."""
        P = lambda t: [a[k] + (b[k] - a[k]) * t - (sag * 4 * t * (1 - t) if k == 1 else 0) for k in range(3)]
        self.m.stand(); self.m.tube([U(*P(i / 10)) for i in range(11)], .025, 'Straw', ROPE, seg=3, alpha=1)
        for i in range(n):
            x, y, z = P((i + .5) / n)
            self.lamps.append(('Small', (x, y - .27 * big - .05, z), True, light))

    def prop(self, name, at_, size, yaw=0.0):
        self.m.stand(at_, yaw); art.MAKE[name](self.m, *size); self.m.stand()

    def toro(self, x, z, y=0.0, lit=True):
        self.prop('Toro', (x, y, z), (.5, 1.5, .5)); self.lamp('Stone', x, y + 1.08, z, lit)

    def label(self, words, x, z): self.labels.append((words, x, z))

    # ---- houses

    def house(self, name, x, z, wide, deep, south, north, west, east, y=0.0, stands='stone', paint=PLASTER, within=None, lit=True, mats='t', light=1.0, shut=False, **k):
        """As in Village.cs, but an O is a door left open. y: what it stands on. stands: 'stone', None, or how far below that its posts go. shut: nobody gets in."""
        h = dict(name=name, x=x, z=z, wide=wide, deep=deep, floor=.5, high=2.6, south=south, north=north, west=west, east=east, inner=[], roof='Gable', eave=.9, pitch=.5,
                 lofty=0, thick=.12, upper=0, porch=(0, 0, 0, 0), inset=1)
        h.update(k)
        for side, n in ((south, wide), (north, wide), (west, deep), (east, deep)): assert len(side) == n, (name, side, n)
        m = self.m
        m.stand((0, y, 0))
        if stands == 'stone': art.base_(m, h)
        elif stands: stilts(m, h, stands)
        art.walls(m, h, paint, within or paint)
        x0, x1, z0, z1, f, top = x, x + wide, z, z + deep, h['floor'], h['floor'] + h['high']
        (art.tatami if mats == 't' else art.boards)(m, x0, x1, z0, z1, f)
        art.roof(m, h)
        if not h['lofty']: art.ceiling(m, x0, x1, z0, z1, top - .02)
        self.doors(h, y, lit)
        if lit and light: self.lamps.append(('Inside', ((x0 + x1) / 2, y + f + 1.5, (z0 + z1) / 2), True, light * max(1, wide * deep / 45)))
        self.rooms += not shut
        m.stand()
        return h

    def doors(self, h, y, lit):
        m, f = self.m, h['floor']
        x0, x1, z0, z1 = h['x'], h['x'] + h['wide'], h['z'], h['z'] + h['deep']
        rows = [(h['south'], True, x0, z0), (h['north'], True, x0, z1), (h['west'], False, x0, z0), (h['east'], False, x1, z0)]
        rows += [(b, bool(ax), x0 + s, z0 + a) if ax else (b, False, x0 + a, z0 + s) for ax, a, s, b in h['inner']]
        for bays, along, bx, bz in rows:
            for i, c in enumerate(bays):
                if c not in 'SDW': continue
                m.stand((bx + i + .5, y + f, bz) if along else (bx, y + f, bz + i + .5), 0 if along else 90)
                if c == 'W':
                    m.block((-.46, .03, -.016), (.46, 1.97, .016), 'Boards', BOARD, much=.1, cut=3)
                    for v in (.05, 1.0, 1.95): m.block((-.46, v - .05, -.03), (.46, v + .05, .03), 'Wood', TIMBER, cut=3)
                    continue
                things.frame(m)
                p = [(-.467, .333), (.467, .333), (.467, 1.957), (-.467, 1.957)]
                m.raw([U(a, b, 0) for a, b in p], [[0, 1, 2, 3]], p, 'PaperLit' if lit else 'Paper', PAPER)
        m.stand()

    def roof(self, x, z, wide, deep, y, high=0.0, **k):
        """A roof with nothing under it, its walls' top at y."""
        h = dict(name='', x=x, z=z, wide=wide, deep=deep, floor=0, high=high, roof='Hip', eave=.9, pitch=.5, lofty=1, thick=.12, inset=1); h.update(k)
        self.m.stand((0, y, 0)); art.roof(self.m, h); self.m.stand()

    def trees(self, y, *all_, snow=0.0):
        """(kind, x, z, height, turn, *how high its branches are)"""
        props, lines = [], []
        for name, x, z, high, yaw, *arms in all_:
            props.append(dict(name=name, at=(x, 0, z), size=(.5, high, .5)))
            for i, b in enumerate(arms):
                a = math.radians(yaw + i * 130); d = (math.sin(a), math.cos(a)); l = 2.5 - i * .35
                lines.append(dict(kind='Branch', a=[x + d[0] * .22, b, z + d[1] * .22], b=[x + d[0] * l, b + .25, z + d[1] * l]))
        was, art.V = art.V, dict(props=props, lines=lines)
        t = art.Trees(); art.V = was
        if snow:
            for (_, mat), b in t.bins.items():
                if mat != 'Leaf': continue
                r, k = np.random.default_rng(4), 0
                for f in b['f']:
                    s = snow if r.uniform() < .7 else snow * .35
                    for _ in f: c = b['c'][k]; b['c'][k] = (*(c[i] * (1 - s) + (.80, .86, .96)[i] * s for i in range(3)), c[3]); k += 1
        self.m.merge(t, Matrix.Translation((0, 0, y)))

    def woods(self, seed, snow=0.0):
        """What grows outside the walls."""
        r = np.random.default_rng(seed); all_ = []
        while len(all_) < 95:
            x, z = r.uniform(-58, 30), r.uniform(-56, 56)
            if abs(x) < 31.5 and abs(z) < 25.5 or any(math.dist((x, z), a[1:3]) < 3 for a in all_): continue
            h = r.uniform(6.5, 11); all_.append(('Pine', x, z, h, r.uniform(0, 360), h * .3, h * .5, h * .68))
        self.trees(0, *all_, snow=snow)

    def bamboo(self, y, *spots):
        was, art.V = art.V, dict(props=[dict(name='Bamboo', at=(x, 0, z), size=(w, h, d)) for x, z, w, h, d in spots])
        t = art.Bamboo(); art.V = was
        self.m.merge(t, Matrix.Translation((0, 0, y)))

    def fence(self, x0, z0, x1, z1, y=0.0, high=2.5):
        x = abs(x1 - x0) > abs(z1 - z0)
        self.prop('Fence', ((x0 + x1) / 2, y, (z0 + z1) / 2), (abs(x1 - x0) if x else abs(z1 - z0), high, .32), 0 if x else 90)


def stilts(m, h, down):
    """On posts, with a deck round it as wide as its porch. down: how far below its foot they go."""
    x0, z0, x1, z1, y = h['x'], h['z'], h['x'] + h['wide'], h['z'] + h['deep'], h['floor']
    s, n, w, e = h['porch']
    X0, X1, Z0, Z1, top = x0 - w, x1 + e, z0 - s, z1 + n, y - .06
    for a in ((X0, X1, Z0, z0, s), (X0, X1, z1, Z1, n), (X0, x0, z0, z1, w), (x1, X1, z0, z1, e)):
        if a[4]: art.boards(m, a[0], a[1], a[2], a[3], top, .2, 'x' if a[1] - a[0] > a[3] - a[2] else 'z', BOARD, 'Boards')
    m.block((X0, top - .3, Z0), (X1, top - .02, Z1), 'Wood', TIMBER, skip='t')
    posts(m, X0 + .15, X1 - .15, Z0 + .15, Z1 - .15, -down, top - .3)


def posts(m, x0, x1, z0, z1, lo, hi, step=2.6, brace=True, col=TIMBER):
    """A scaffold under something: posts, and crossed braces on its outside."""
    i, j = max(1, round((x1 - x0) / step)), max(1, round((z1 - z0) / step))
    xs, zs = [x0 + (x1 - x0) * k / i for k in range(i + 1)], [z0 + (z1 - z0) * k / j for k in range(j + 1)]
    for x in xs:
        for z in zs: m.pole((x, lo, z), (x, hi, z), .13, .12, 6, col=col, caps=False, cut=9)
    rows = max(1, round((hi - lo) / 2.6))
    for r in range(rows):
        a, b = lo + (hi - lo) * r / rows, lo + (hi - lo) * (r + 1) / rows
        for z in (zs[0], zs[-1]):
            if r: m.bar((x0 - .2, a, z), (x1 + .2, a, z), .1, .18, col=col, ends=False)
            if brace and hi - lo > 2:
                for k in range(0, i, 2): m.bar((xs[k], a, z), (xs[k + 1], b, z), .06, .1, col=col, ends=False)
        for x in (xs[0], xs[-1]):
            if r: m.bar((x, a, z0 - .2), (x, a, z1 + .2), .1, .18, col=col, ends=False)


def deck(m, x0, x1, z0, z1, y, down=1.0, along=None, rail='', step=2.4):
    """A boardwalk. rail: its sides ('wens') that have one."""
    along = along or ('z' if x1 - x0 > z1 - z0 else 'x')
    m.face((x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1), 'Boards', m.jitter(BOARD, .08), (0, 1, 0), along=(1, 0, 0) if along == 'x' else (0, 0, 1), shift=(0, 0))
    m.block((x0, y - .2, z0), (x1, y - .015, z1), 'Wood', TIMBER, skip='t')
    if down: posts(m, x0 + .14, x1 - .14, z0 + .14, z1 - .14, y - down, y - .2, step, False)
    for s in rail:
        a, b = {'w': ((x0, z0), (x0, z1)), 'e': ((x1, z0), (x1, z1)), 's': ((x0, z0), (x1, z0)), 'n': ((x0, z1), (x1, z1))}[s]
        n = max(1, round(math.dist(a, b) / 1.5))
        for h in (.38, .75): m.bar((a[0], y + h, a[1]), (b[0], y + h, b[1]), .07, .07, col=DARK, ends=False)
        for i in range(n + 1): x, z = a[0] + (b[0] - a[0]) * i / n, a[1] + (b[1] - a[1]) * i / n; m.block((x - .05, y, z - .05), (x + .05, y + .82, z + .05), 'Wood', DARK, skip='b')


# ---------------------------------------------------------------- ground

def land(m, x0, x1, z0, z1, high, paint, step=1.0, mat='Earth', keep=None, part='Ground'):
    """A sheet of ground: high(x, z) and paint(x, z) for its corners."""
    nx, nz = round((x1 - x0) / step), round((z1 - z0) / step)
    P = [(x0 + (x1 - x0) * i / nx, z0 + (z1 - z0) * j / nz) for j in range(nz + 1) for i in range(nx + 1)]
    pts = [U(x, high(x, z), z) for x, z in P]; cols = [paint(x, z) for x, z in P]
    fs, uv, cc = [], [], []
    for j in range(nz):
        for i in range(nx):
            q = [j * (nx + 1) + i, j * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i]
            if keep and not keep(*(sum(P[k][a] for k in q) / 4 for a in (0, 1))): continue
            if (pts[q[1]] - pts[q[0]]).cross(pts[q[2]] - pts[q[0]]).z < 0: q.reverse()
            fs.append(q); uv += [(pts[k].x / 2, pts[k].y / 2) for k in q]; cc += [(*cols[k], 1.0) for k in q]
    was, m.part = m.part, part
    n = len(m.bins.get((part, mat), {'c': []})['c'])
    m.raw(pts, fs, uv, mat, '#ffffff'); m.bins[(part, mat)]['c'][n:] = cc
    m.part = was


def mix(a, b, k): a, b = (rgb(c) if isinstance(c, str) else c for c in (a, b)); return tuple(a[i] * (1 - k) + b[i] * k for i in range(3))


def soft(seed, many=9, lo=.15, hi=.9):
    """Something smooth between 0 and 1 over the ground."""
    r = np.random.default_rng(seed); w = [(r.uniform(lo, hi, 2) * r.choice([-1, 1], 2), r.uniform(0, 6.28)) for _ in range(many)]
    return lambda x, z: min(1, max(0, .5 + sum(math.sin(a[0] * x + a[1] * z + p) for a, p in w) / (many * 1.1)))


def path(m, points, w, y=0.0, col=STONE):
    for (x0, z0), (x1, z1) in zip(points, points[1:]):
        l = math.dist((x0, z0), (x1, z1)); k = max(1, round(l / (w * 1.25))); r = m.dice
        for i in range(k): f = (i + .5) / k; m.flag((x0 + (x1 - x0) * f + r.uniform(-.09, .09), y, z0 + (z1 - z0) * f + r.uniform(-.09, .09)), w * r.uniform(.46, .58), turn=r.uniform(0, 1), col=col)


def steps(m, x0, x1, z0, z1, y0, y1, n=None, mat='Stone', col=STONE):
    """Up from z0 to z1, solid."""
    n = n or max(1, round(abs(y1 - y0) / .22))
    for i in range(n): a, b = z0 + (z1 - z0) * i / n, z1; m.block((x0, y0, min(a, b)), (x1, y0 + (y1 - y0) * (i + 1) / n, max(a, b)), mat, m.jitter(col, .06), skip='b')


def grass(m, many, box, where, y=0.0, col='#7f9148', size=(.25, .5), kind=3):
    r = m.dice
    for _ in range(many):
        x, z = r.uniform(box[0], box[1]), r.uniform(box[2], box[3])
        if r.uniform() > where(x, z): continue
        a, s = r.uniform(0, 3.14), r.uniform(*size)
        for k in (0, 1.57): m.card((x, y, z), s * 1.2, s, a + k, kind, m.jitter(col, .2), alpha=.8, below=.02)


# ---------------------------------------------------------------- new things

def boat(m, long=5.2, wide=1.35, cabin=False):
    """A flat river boat, to hop across on."""
    cut = [(-1, .3, .42, .72), (-.72, .56, .06, .52), (0, .66, 0, .46), (.72, .56, .06, .52), (1, .22, .5, .86)]  # along, half as wide, bottom, rim
    for (a, w0, b0, t0), (b, w1, b1, t1) in zip(cut, cut[1:]):
        z0, z1, w0, w1 = a * long / 2, b * long / 2, w0 * wide / 1.32, w1 * wide / 1.32
        m.face((-w0, b0, z0), (w0, b0, z0), (w1, b1, z1), (-w1, b1, z1), 'Boards', BOARD, (0, 1, 0), along=(0, 0, 1))
        for s in (-1, 1):
            m.face((s * w0, b0, z0), (s * w1, b1, z1), (s * (w1 + .1), t1, z1), (s * (w0 + .1), t0, z0), 'Boards', TIMBER, (s, 0, 0), along=(0, 0, 1))
            m.bar((s * (w0 + .1), t0, z0), (s * (w1 + .1), t1, z1), .08, .07, col=DARK, ends=False)
    for a, w, b, t in (cut[0], cut[-1]): m.face((-w, b, a * long / 2), (w, b, a * long / 2), (w + .1, t, a * long / 2), (-w - .1, t, a * long / 2), 'Boards', TIMBER, (0, 0, a))
    for z in (-.3, .3): m.block((-wide * .5, .3, z * long - .12), (wide * .5, .36, z * long + .12), 'Wood', TIMBER)
    m.pole((.35, .4, -long * .5), (.55, .75, long * .55), .03, seg=4, col=BAMBOO, mat='Paint')
    if cabin:
        n = 6; arc = [(math.cos(math.pi * i / n) * wide * .56, .5 + math.sin(math.pi * i / n) * 1.0) for i in range(n + 1)]
        for (x0, y0), (x1, y1) in zip(arc, arc[1:]): m.face((x0, y0, -1.1), (x1, y1, -1.1), (x1, y1, 1.1), (x0, y0, 1.1), 'Straw', STRAW, ((x0 + x1), (y0 + y1) - 1, 0), along=(1, 0, 0))


def floating(p, x, z, y=0.0, light=0.0):
    """A paper lantern set adrift on a bit of wood."""
    m = p.m; m.stand((x, y, z), m.dice.uniform(0, 90))
    m.block((-.2, .02, -.2), (.2, .07, .2), 'Wood', TIMBER)
    for a, b, n in (((-.13, -.13), (.13, -.13), (0, 0, -1)), ((.13, -.13), (.13, .13), (1, 0, 0)), ((.13, .13), (-.13, .13), (0, 0, 1)), ((-.13, .13), (-.13, -.13), (-1, 0, 0))):
        m.face((a[0], .07, a[1]), (b[0], .07, b[1]), (b[0], .4, b[1]), (a[0], .4, a[1]), 'Lamp', '#ffc27a', n)
    m.stand()
    if light: p.lamps.append(('Bare', (x, y + .5, z), True, light))


def great_torii(m, wide=7.4, high=6.6, down=1.0, col=RED):
    """One that stands in the water, each post held up by two smaller ones."""
    w, k = wide / 2, '#26211f'
    for s in (-1, 1):
        m.pole((s * w, -down, 0), (s * (w - .3), high - .5, 0), .36, .27, 8, 'Paint', col, caps=False); m.pole((s * w, -down, 0), (s * (w - .03), .5, 0), .43, .4, 8, 'Paint', k, smooth=False)
        for z in (-1.5, 1.5):
            m.pole((s * w, -down, z), (s * (w - .12), 3.1, z * .97), .2, .16, 6, 'Paint', col, caps=False); m.pole((s * w, 3.1, z * .97), (s * w, 3.25, z * .97), .26, .2, 6, 'Paint', k)
        for y in (1.3, 2.5): m.bar((s * (w - .05), y, -1.75), (s * (w - .05), y, 1.75), .14, .24, 'Paint', col, much=0)
    m.bar((-w - .55, high - 1.6, 0), (w + .55, high - 1.6, 0), .24, .42, 'Paint', col, much=0)
    m.block((-.32, high - 1.4, -.14), (.32, high - .45, .14), 'Paint', '#2c2430')
    n = 8; W = w + 1.35; f = lambda x: .42 * (abs(x) / W) ** 2.2
    for i in range(n):
        a, b = -W + 2 * W * i / n, -W + 2 * W * (i + 1) / n
        m.bar((a, high - .42 + f(a), 0), (b, high - .42 + f(b), 0), .42, .34, 'Paint', col, much=0, ends=i in (0, n - 1)); m.bar((a, high - .12 + f(a), 0), (b, high - .12 + f(b), 0), .62, .24, 'Paint', k, much=0, ends=i in (0, n - 1))


def rope_bridge(m, z0, z1, y, sag, wide=1.5):
    """Along z. Its boards are what is walked on."""
    Y = lambda z: y - sag * (1 - ((2 * z - z0 - z1) / (z1 - z0)) ** 2)
    n = round((z1 - z0) / .42); r = m.dice
    for i in range(n):
        z = z0 + (z1 - z0) * (i + .5) / n
        if i in (n // 3, n // 3 + 1, 2 * n // 3): continue  # some are gone
        m.bar((-wide / 2, Y(z) + r.uniform(-.02, .02), z), (wide / 2, Y(z) + r.uniform(-.02, .02), z), .3, .06, 'Wood', BOARD, much=.2)
    k = 14
    for s in (-1, 1):
        for up, thick in ((0, .035), (.95, .035)): m.tube([U(s * wide / 2, Y(z0 + (z1 - z0) * i / k) + up, z0 + (z1 - z0) * i / k) for i in range(k + 1)], thick, 'Straw', ROPE, seg=3, alpha=1)
        for i in range(1, k): z = z0 + (z1 - z0) * i / k; m.pole((s * wide / 2, Y(z), z), (s * wide / 2, Y(z) + .95, z), .015, seg=3, mat='Straw', col=ROPE, caps=False)
        for z in (z0, z1): m.pole((s * wide / 2, y - .4, z), (s * wide / 2, y + 1.35, z), .14, .12, 6, col=DARK)


def wheel(m, r=2.2, wide=.9, n=12):
    """A water wheel; its axle lies along x."""
    for s in (-1, 1):
        for q in (r, r * .74): m.ring(U(s * wide / 2, 0, 0), q, .07, 'Wood', DARK, seg=10, rot=(0, 90, 0), alpha=1)
        for i in range(4): a = i * math.pi / 4; m.bar((s * wide / 2, -math.sin(a) * r, -math.cos(a) * r), (s * wide / 2, math.sin(a) * r, math.cos(a) * r), .1, .08, up=(1, 0, 0), ends=False)
    for i in range(n):
        a = i * 2 * math.pi / n; c, s = math.cos(a), math.sin(a)
        m.face((-wide / 2, s * r * .74, c * r * .74), (wide / 2, s * r * .74, c * r * .74), (wide / 2, s * r * 1.06, c * r * 1.06), (-wide / 2, s * r * 1.06, c * r * 1.06), 'Boards', BOARD, (0, c, -s))
    m.pole((-wide / 2 - .7, 0, 0), (wide / 2 + .7, 0, 0), .13, seg=6, col=DARK)


def pagoda(p, x, z, y=0.0, tiers=5, wide=6.4, lit=(1, 3)):
    """Each roof can be climbed to from the one below."""
    m = p.m
    m.block((x - wide / 2 - 1.5, y, z - wide / 2 - 1.5), (x + wide / 2 + 1.5, y + .7, z + wide / 2 + 1.5), 'Stone', STONE, skip='b')
    for s in (0, 1): m.block((x + wide / 2 + 1.5, y, z - 1.2), (x + wide / 2 + 2.3 - s * .4, y + .35 + s * .35, z + 1.2), 'Stone', STONE, skip='b')
    at_, w = y + .7, wide
    for t in range(tiers):
        high, h, last = (3.0 if t == 0 else 1.75), w / 2, t == tiers - 1
        for a in range(4):
            m.stand((x, at_, z), a * 90)
            m.face((-h, 0, h), (h, 0, h), (h, high, h), (-h, high, h), 'Plaster', '#e2dccb', (0, 0, 1), along=(0, 1, 0))
            for i in range(4): u = -h + 2 * h * i / 3; m.block((u - .11, 0, h - .06), (u + .11, high, h + .1), 'Paint', RED, skip='b')
            for v in (.06, high - .2): m.block((-h - .1, v, h - .04), (h + .1, v + .18, h + .12), 'Paint', RED)
            u, top = h / 3 - .1, high - .3 if t else 2.3
            m.face((-u, .28, h + .03), (u, .28, h + .03), (u, top, h + .03), (-u, top, h + .03), 'PaperLit' if t in lit else 'Boards', PAPER if t in lit else '#5a3423', (0, 0, 1), along=(0, 1, 0))
            if t:  # a balcony, just wide enough to stand on
                m.block((-h - .55, -.1, h), (h + .55, 0, h + .55), 'Boards', TIMBER)
                for v in (.32, .6): m.bar((-h - .5, v, h + .5), (h + .5, v, h + .5), .06, .07, 'Paint', RED, much=0)
                for i in range(5): u = -h - .5 + (2 * h + 1) * i / 4; m.block((u - .04, 0, h + .46), (u + .04, .64, h + .54), 'Paint', RED, skip='b')
            for i in range(7): u = -h - .9 + (2 * h + 1.8) * i / 6; m.bar((u, high - .05, h), (u * 1.12, high - .28, h + 1.35), .09, .11, 'Paint', RED, much=0)
        out, inn = h + 1.75, .12 if last else h - .85
        rise = (out - inn) * (.62 if last else .44); lo = high - .22
        m.stand((x, at_, z))
        c = lambda r, yy: [(-r, yy, -r), (r, yy, -r), (r, yy, r), (-r, yy, r)]
        a, b = c(out, lo), c(inn, lo + rise)
        for i in range(4): art.tiled(m, a[i], a[(i + 1) % 4], b[(i + 1) % 4], b[i], .2)
        for i in range(4):
            q = Vector(a[i]); e = Vector((q.x, 0, q.z)).normalized()
            art.ridge(m, q, b[i], .2, .1, False); m.bar(q, q + e * .4 + Vector((0, .26, 0)), .18, .16, 'Stone', SLATE)  # corners that turn up
            m.pole(q + e * .1 - Vector((0, .45, 0)), q + e * .1 - Vector((0, .12, 0)), .02, .07, 5, 'Iron', '#6f6a45')
        at_ += lo + rise + (.02 if last else .1); w -= 1.05 if not last else 0
    m.stand((x, at_ - .15, z))
    m.block((-.4, 0, -.4), (.4, .35, .4), 'Iron', '#7a6a3a'); m.pole((0, 0, 0), (0, 4.4, 0), .07, .03, 5, 'Iron', '#7a6a3a')
    for i in range(7): m.pole((0, .8 + i * .38, 0), (0, .88 + i * .38, 0), .42 - i * .035, seg=8, mat='Iron', col='#8a7740', smooth=False)
    m.ball(U(0, 4.4, 0), .14, 'Iron', '#a08a48', alpha=1); m.stand()
    return at_


def bell(p, x, z, y=0.0):
    """The bell, under a roof of its own."""
    m = p.m
    m.block((x - 2.3, y, z - 2.3), (x + 2.3, y + .6, z + 2.3), 'Stone', STONE, skip='b')
    for a in (-1, 1):
        for b in (-1, 1): m.pole((x + a * 1.7, y + .6, z + b * 1.7), (x + a * 1.4, y + 4, z + b * 1.4), .17, .15, 6, 'Paint', RED, caps=False)
    for s in (-1, 1): m.bar((x - 1.7, y + 3.7, z + s * 1.42), (x + 1.7, y + 3.7, z + s * 1.42), .16, .24, col=DARK); m.bar((x + s * 1.42, y + 3.9, z - 1.7), (x + s * 1.42, y + 3.9, z + 1.7), .16, .24, col=DARK)
    m.bar((x - 1.5, y + 3.9, z), (x + 1.5, y + 3.9, z), .22, .26, col=DARK)
    m.lathe([(.62, 0), (.6, .5), (.5, 1.1), (.3, 1.42), (.06, 1.5)], 'Iron', '#5f6a52', U(x, y + 2.1, z), seg=8, alpha=1, smooth=50); m.ring(U(x, y + 3.7, z), .12, .04, 'Iron', '#5f6a52', seg=6, rot=(90, 0, 0), alpha=1)
    m.pole((x + .8, y + 2.6, z), (x + 2.5, y + 2.6, z), .13, seg=6, col=TIMBER)
    for u in (1.1, 2.1): m.pole((x + u, y + 2.7, z), (x + u, y + 3.8, z), .02, seg=3, mat='Straw', col=ROPE, caps=False)
    p.roof(x - 1.5, z - 1.5, 3, 3, y + 3.9, eave=1.4, pitch=.62)


def curtain(m, x0, x1, y0, y1, z, n, cols=('#9c2f2a', '#ddd4c0'), out=1):
    """Striped cloth."""
    for i in range(n): a, b = x0 + (x1 - x0) * i / n, x0 + (x1 - x0) * (i + 1) / n; m.face((a, y0, z), (b, y0, z), (b, y1, z), (a, y1, z), 'Cloth', cols[i % len(cols)], (0, 0, out), along=(0, 1, 0))


def stage(p, y=2.6, w=1.9):
    """The drum's tower in the middle of a festival."""
    m = p.m
    for a in (-1, 1):
        for b in (-1, 1): m.pole((a * w, 0, b * w), (a * w, y + 2.5, b * w), .13, .11, 6, 'Paint', RED, caps=False)
    m.block((-w - .5, y - .16, -w - .5), (w + .5, y, w + .5), 'Boards', BOARD)
    for a in range(4):
        m.stand((0, 0, 0), a * 90)
        curtain(m, -w, w, .5, y - .16, w + .02, 9)
        for v in (.35, .7): m.bar((-w - .45, y + v, w + .45), (w + .45, y + v, w + .45), .06, .07, 'Paint', RED, much=0)
        for i in range(5): u = -w - .45 + (2 * w + .9) * i / 4; m.block((u - .04, y, w + .41), (u + .04, y + .75, w + .49), 'Paint', RED, skip='b')
    m.stand((0, y, 0), 30); art.drum(m, 1.3, 1.7, 1.3); m.stand()
    p.roof(-w, -w, 2 * w, 2 * w, y + 2.5, eave=.8, pitch=.5)


def float_(p, x, z, yaw=0.0):
    """A festival car on four wheels, as high as a roof."""
    m = p.m; m.stand((x, 0, z), yaw)
    for a in (-1, 1):
        for b in (-1, 1): m.ring(U(a * 1.15, .62, b * 1.3), .55, .1, 'Wood', DARK, seg=10, rot=(0, 90, 0), alpha=1); m.pole((a * 1.02, .62, b * 1.3), (a * 1.28, .62, b * 1.3), .3, seg=8, col=TIMBER)
    m.block((-1.0, .7, -2.2), (1.0, 1.1, 2.2), 'Wood', DARK); m.block((-1.25, 1.1, -1.9), (1.25, 1.25, 1.9), 'Paint', RED)
    for s in (-1, 1):
        m.stand((x, 0, z), yaw); m.face((s * 1.1, 1.25, -1.7), (s * 1.1, 1.25, 1.7), (s * 1.1, 2.7, 1.7), (s * 1.1, 2.7, -1.7), 'Cloth', '#8a2f3c', (s, 0, 0)); m.face((s * 1.11, 1.7, -1.7), (s * 1.11, 1.7, 1.7), (s * 1.11, 2.1, 1.7), (s * 1.11, 2.1, -1.7), 'Cloth', '#c79a3a', (s, 0, 0))
        m.face((-1.1, 1.25, s * 1.7), (1.1, 1.25, s * 1.7), (1.1, 2.7, s * 1.7), (-1.1, 2.7, s * 1.7), 'Cloth', '#2f4a6e', (0, 0, s))
        for b in (-1, 1): m.pole((s * 1.15, 1.25, b * 1.75), (s * 1.15, 4.7, b * 1.75), .09, seg=5, mat='Paint', col='#1b1a20')
    m.block((-1.35, 2.7, -1.95), (1.35, 2.85, 1.95), 'Boards', BOARD)
    for v in (3.1, 3.4):
        for s in (-1, 1): m.bar((s * 1.3, v, -1.9), (s * 1.3, v, 1.9), .06, .06, 'Paint', RED, much=0)
    art.roof(m, dict(name='', x=-1.2, z=-1.8, wide=2.4, deep=3.6, floor=0, high=4.7, roof='Gable', eave=.6, pitch=.6, lofty=1, thick=.1, inset=1))
    m.pole((0, 5.8, 0), (0, 9.2, 0), .07, .03, 5, 'Paint', '#c79a3a'); m.ball(U(0, 9.2, 0), .2, 'Paint', '#d9b04a', alpha=1); m.stand()
    c, s = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
    for a in (-1, 1):
        for b in (-1, 0, 1): u, v = a * 1.75, b * 1.6; p.lamps.append(('Small', (x + u * c + v * s, 4.1, z - u * s + v * c), True, .35 if b == 0 else 0))


def noren(m, x, y, z, wide, col, out):
    """The cloth over a shop's door."""
    n = 4
    for i in range(n): a, b = x - wide / 2 + wide * i / n + .02, x - wide / 2 + wide * (i + 1) / n - .02; m.face((a, y - .75, z), (b, y - .75, z), (b, y, z), (a, y, z), 'Cloth', m.jitter(col, .06), (0, 0, out), along=(0, 1, 0))
    m.pole((x - wide / 2 - .1, y + .02, z), (x + wide / 2 + .1, y + .02, z), .03, seg=4, mat='Paint', col=BAMBOO)


# ---------------------------------------------------------------- the two in it

def models():
    """Lanterns, and what menu.py's ninja is put together from, as .blend files in work/. The game's own files stay as they are."""
    import ninja as n
    n.OUT = WORK
    for name, make in {'Ninja': n.NinjaModel, 'Katana': things.Katana, 'Saya': things.Saya, 'Far': art.Far}.items():
        path_ = os.path.join(WORK, name + '.blend')
        if os.path.exists(path_): continue
        kit.clear(); model = make(); model.name = name; _, meshes = model.objects()
        if hasattr(model, 'rig'): model.rig(meshes)
        bpy.ops.wm.save_as_mainfile(filepath=path_, compress=True)


if __name__ == '__main__': models()
