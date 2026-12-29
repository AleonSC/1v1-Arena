"""The village: houses, walls, roofs and everything that stands about, built round village.json (see README.md).

What is solid is where Village.cs has it; the rest is as plain as it can be. Whatever is smaller than a hand is in the textures."""
from base import *

V = village()
INN, TOP, TEA, KURA, DOJO, HOME = V['houses']


def inside(p, h, slack=0.0):
    return h['x'] - slack < p[0] < h['x'] + h['wide'] + slack and h['z'] - slack < p[2] < h['z'] + h['deep'] + slack


def runs(bays):
    i = 0
    while i < len(bays):
        j = i
        while j < len(bays) and bays[j] == bays[i]: j += 1
        yield bays[i], i, j
        i = j


# ---------------------------------------------------------------- walls

class Wall:
    """One wall of a house: s runs along it, y up from the floor, o out of it."""

    def __init__(self, m, h, bays, along_x, at_, thick, out, paint, inner=False):
        self.m, self.h, self.x, self.at, self.thick, self.out, self.inner = m, h, along_x, at_, thick, out, inner
        self.high, self.kura = h['high'], h['name'] == 'Kura'
        n = len(bays)
        post = thick + (.03 if self.inner else .05)
        if self.kura: self.strong(bays, paint); return
        # The frame: posts where one thing ends and another begins, a sill, a lintel over the openings, a beam on top
        marks = {0, n}
        for c, i, j in runs(bays):
            marks |= {i, j}
            if c in 'PL': marks |= set(range(i, j, 2))
        for k in sorted(marks): self.box(k - .075, k + .075, 0, self.high, post, 'Wood', DARK, cut=3, skip='bt')
        self.box(0, n, self.high - .15, self.high, post - .01, 'Wood', DARK, skip='we' if self.x else 'ns')
        self.box(0, n, -.05, .012, post - .02, 'Wood', DARK, skip='b')
        self.box(0, n, 2.0, 2.11, post - .01, 'Wood', DARK, skip='we' if self.x else 'ns')
        for c, i, j in runs(bays):
            if c in 'PL':
                low = c == 'L'
                self.panel(i, j, 0, .8 if low else 2.0, paint)
                if low: self.lattice(i, j)
            self.over(i, j, paint)

    def P(self, s, y, o):
        a = self.at
        return (a[0] + s, a[1] + y, a[2] + o) if self.x else (a[0] + o, a[1] + y, a[2] + s)

    def box(self, s0, s1, y0, y1, thick, mat, col, off=0.0, much=.06, **k):
        a, b = self.P(s0, y0, off - thick / 2), self.P(s1, y1, off + thick / 2)
        self.m.block([min(p) for p in zip(a, b)], [max(p) for p in zip(a, b)], mat, col, much=much, **k)

    def side(self, s0, s1, y0, y1, o, mat, col, cut=2.05):
        """One face of it, looking to where o is."""
        n = self.P(0, 0, math.copysign(1, o)); z = self.P(0, 0, 0)
        self.m.face(self.P(s0, y0, o), self.P(s1, y0, o), self.P(s1, y1, o), self.P(s0, y1, o), mat, col, [n[i] - z[i] for i in range(3)], cut, along=(0, 1, 0))

    def panel(self, i, j, y0, y1, paint):
        t = self.thick * .32
        for d in (-1, 1):
            if d == self.out:
                # Boards at the foot of an outside wall, laid upright
                self.side(i, j, y0, .78, d * (t + .02), 'Boards', BOARD)
                self.box(i, j, .77, .84, .06, 'Wood', DARK, d * (t + .015), skip='b')
                if y1 > .85: self.side(i, j, .82, y1, d * t, 'Plaster', paint)
            else: self.side(i, j, y0, y1, d * t, 'Plaster', paint)

    def lattice(self, i, j):
        self.box(i, j, .8, .87, self.thick, 'Wood', DARK)
        self.side(i, j, .86, 2.0, self.out * .001, 'Bars', TIMBER)

    def over(self, i, j, paint):
        """Between the lintel and the beam: plaster, or openwork between rooms."""
        y0, y1 = 2.11, self.high - .15
        if y1 - y0 < .05: return
        t = self.thick * .32
        if self.inner and y1 - y0 < 1: self.side(i, j, y0, y1, .001, 'Bars', TIMBER)
        else:
            for d in (-1, 1): self.side(i, j, y0, y1, d * t, 'Plaster', paint)
            for k in range(i + 2, j, 2): self.box(k - .045, k + .045, y0, y1, self.thick * .8, 'Wood', DARK, skip='bt')
            if y1 - y0 > 1: self.box(i, j, 2.9, 3.0, self.thick, 'Wood', DARK)

    def strong(self, bays, paint):
        """The storehouse: a foot thick, white, with slates up to the chest."""
        t = self.thick / 2
        n = len(bays)
        for c, i, j in runs(bays):
            if c in 'PL':
                y1 = self.high if c == 'P' else .8
                a, b = (i - t if i == 0 else i), (j + t if j == n else j)
                self.side(a, b, 0, y1, -self.out * t, 'Plaster', paint)
                self.side(a, b, 1.3 if c == 'P' else 0, y1, self.out * t, 'Plaster', paint)
            if c != 'P':
                self.box(i, j, 2.0, 2.12, self.thick + .06, 'Wood', DARK)
                for d in (-1, 1): self.side(i, j, 2.12, self.high, d * t, 'Plaster', paint)
                for k in (i, j): self.box(k - .06, k + .06, 0, 2.0, self.thick + .06, 'Wood', DARK)
            if c == 'L': self.lattice(i, j)
        # Slates set on their points, with thick white joints
        for c, i, j in runs(bays):
            if c != 'P': continue
            a, b = (i - t if i == 0 else i + .06), (j + t if j == n else j - .06)
            self.side(a, b, -.3, 1.3, self.out * (t + .012), 'Slate', WHITE)
            self.box(a, b, 1.28, 1.38, .06, 'Plaster', WHITE, self.out * (t + .015))


def walls(m, h, paint, within):
    x0, z0, x1, z1, y = h['x'], h['z'], h['x'] + h['wide'], h['z'] + h['deep'], h['floor']
    Wall(m, h, h['south'], True, (x0, y, z0), h['thick'], -1, paint)
    Wall(m, h, h['north'], True, (x0, y, z1), h['thick'], 1, paint)
    Wall(m, h, h['west'], False, (x0, y, z0), h['thick'], -1, paint)
    Wall(m, h, h['east'], False, (x1, y, z0), h['thick'], 1, paint)
    for ax, at_, start, bays in h['inner']:
        Wall(m, h, bays, bool(ax), (x0 + start, y, z0 + at_) if ax else (x0 + at_, y, z0 + start), .1, 0, within, inner=True)


# ---------------------------------------------------------------- floors and ceilings

def round_hole(x0, x1, z0, z1, hole):
    """A floor in the pieces that are left round a hole in it."""
    if not hole: return [(x0, x1, z0, z1)]
    a, b, c, d = max(x0, hole[0]), min(x1, hole[1]), max(z0, hole[2]), min(z1, hole[3])
    if a >= b or c >= d: return [(x0, x1, z0, z1)]
    return [p for p in ((x0, x1, z0, c), (x0, x1, d, z1), (x0, a, c, d), (b, x1, c, d)) if p[1] - p[0] > .01 and p[3] - p[2] > .01]


def boards(m, x0, x1, z0, z1, y, wide=.2, along='x', col=FLOOR, mat='Floor', hole=None, thick=.03):
    for a, b, c, d in round_hole(x0, x1, z0, z1, hole): m.face((a, y, c), (b, y, c), (b, y, d), (a, y, d), mat, m.jitter(col, .06), (0, 1, 0), along=(1, 0, 0) if along == 'x' else (0, 0, 1), shift=(0, 0))


def tatami(m, x0, x1, z0, z1, y, hole=None):
    for a, b, c, d in round_hole(x0, x1, z0, z1, hole): m.face((a, y, c), (b, y, c), (b, y, d), (a, y, d), 'Tatami', RUSH, (0, 1, 0), along=(0, 0, 1))


def ceiling(m, x0, x1, z0, z1, y, hole=None):
    for a, b, c, d in round_hole(x0, x1, z0, z1, hole): m.face((a, y, c), (b, y, c), (b, y, d), (a, y, d), 'Boards', BOARD, (0, -1, 0), along=(1, 0, 0))
    k = max(1, round((x1 - x0) / 1.8))
    for i in range(1, k):
        x = x0 + (x1 - x0) * i / k
        for a, b in ([(z0, z1)] if not hole or not hole[0] < x < hole[1] else [(z0, hole[2]), (hole[3], z1)]): m.block((x - .04, y - .06, a), (x + .04, y, b), 'Wood', TIMBER, skip='tns')


def base_(m, h):
    """What a house stands on: stones, a dark gap, and verandas."""
    x0, z0, x1, z1, y = h['x'], h['z'], h['x'] + h['wide'], h['z'] + h['deep'], h['floor']
    t = h['thick'] / 2
    s, n, w, e = h['porch']
    if h['name'] == 'Kura':
        for a, b, c, d in ((x0 - t, x1 + t, z0 - t, z0 - t + .1), (x0 - t, x1 + t, z1 + t - .1, z1 + t), (x0 - t, x0 - t + .1, z0, z1), (x1 + t - .1, x1 + t, z0, z1)):
            m.block((a - .06, 0, c - .06), (b + .06, .26, d + .06), 'Stone', STONE, skip='b')
        return
    for on, p, q, out in ((s, (x0, z0 - t), (x1, z0 - t), (0, -1)), (n, (x0, z1 + t), (x1, z1 + t), (0, 1)), (w, (x0 - t, z0), (x0 - t, z1), (-1, 0)), (e, (x1 + t, z0), (x1 + t, z1), (1, 0))):
        l = math.dist(p, q); d = ((q[0] - p[0]) / l, (q[1] - p[1]) / l)
        inn = .22 if on else .02
        g = lambda s_, y_, o_: (p[0] + d[0] * s_ + out[0] * o_, y_, p[1] + d[1] * s_ + out[1] * o_)
        m.face(g(0, 0, -inn), g(l, 0, -inn), g(l, y, -inn), g(0, y, -inn), 'Wood', '#2a1d14', (out[0], 0, out[1]), along=(0, 1, 0))
        if not on:
            m.face(g(0, 0, .05), g(l, 0, .05), g(l, .26, .03), g(0, .26, .03), 'Stone', STONE, (out[0], 0, out[1]), along=(0, 1, 0))
            m.bar(g(-.02, .3, .02), g(l + .02, .3, .02), .1, .16, col=DARK, up=(0, 1, 0))
    top = y - .06
    def deck(a0, a1, b0, b1, along):
        boards(m, a0, a1, b0, b1, top, .2, along, BOARD, 'Boards')
    if s: deck(x0 - w, x1 + e, z0 - s, z0 - t, 'x')
    if n: deck(x0 - w, x1 + e, z1 + t, z1 + n, 'x')
    if w: deck(x0 - w, x0 - t, z0 - t, z1 + t, 'z')
    if e: deck(x1 + t, x1 + e, z0 - t, z1 + t, 'z')
    X0, X1, Z0, Z1 = x0 - w, x1 + e, z0 - s, z1 + n
    for on, p, q in ((s, (X0, Z0), (X1, Z0)), (n, (X0, Z1), (X1, Z1)), (w, (X0, Z0), (X0, Z1)), (e, (X1, Z0), (X1, Z1))):
        if not on: continue
        m.bar((p[0], top - .075, p[1]), (q[0], top - .075, q[1]), .07, .15, col=TIMBER, much=.04)
        k = max(1, round(math.dist(p, q) / 2.4))
        mx, mz = (X0 + X1) / 2, (Z0 + Z1) / 2
        for i in range(k + 1):
            x, z = p[0] + (q[0] - p[0]) * i / k, p[1] + (q[1] - p[1]) * i / k
            x, z = x + math.copysign(.12, mx - x), z + math.copysign(.12, mz - z)
            m.block((x - .06, 0, z - .06), (x + .06, top - .1, z + .06), 'Wood', TIMBER, skip='bt')


# ---------------------------------------------------------------- roofs

def vec(*p): return Vector(p)


def tiled(m, a, b, c, d, thick=.22, straw=False, step=2.4):
    """A slope of roof. a to b is the eave; c lies over b and d over a (the same spot for a triangle)."""
    a, b, c, d = (Vector(p) for p in (a, b, c, d))
    e = (b - a); wide = e.length; e = e / wide
    s0, s1 = (d - a).dot(e), (c - a).dot(e)
    up = (d - a) - e * s0; deep = up.length; up = up / deep
    n = e.cross(up); n = n if n.y > 0 else -n
    lo = lambda s: 0.0
    hi = lambda s: 1.0 if s0 - 1e-4 <= s <= s1 + 1e-4 else (s / s0 if s < s0 else (wide - s) / max(1e-6, wide - s1))
    T = lambda s, t, o=0.0: a + e * s + up * (t * deep) + n * o
    mat, col = ('Straw', STRAW) if straw else ('Tile', SLATE)
    # The slope itself, in strips from the eave up, so that its tiles line up
    strips = max(1, round(wide / step)); rows = max(1, round(deep / step))
    pts, fs, uv = [], [], []
    for i in range(strips):
        p, q = wide * i / strips, wide * (i + 1) / strips
        cuts_ = sorted({p, q} | {x for x in (s0, s1) if p < x < q})
        for u0, u1 in zip(cuts_, cuts_[1:]):
            for j in range(rows):
                quad = [(u0, hi(u0) * j / rows), (u1, hi(u1) * j / rows), (u1, hi(u1) * (j + 1) / rows), (u0, hi(u0) * (j + 1) / rows)]
                quad = [x for k, x in enumerate(quad) if math.dist(T(*x), T(*quad[k - 1])) > 1e-4]
                if len(quad) < 3: continue
                k = len(pts); pts += [U(*T(*x)) for x in quad]; f = list(range(k, k + len(quad)))
                want = U(*n)
                if (pts[k + 1] - pts[k]).cross(pts[k + 2] - pts[k]).dot(want) < 0: f.reverse(); quad.reverse()
                fs.append(f); uv += [(x[0] / 1.2, x[1] * deep / 1.2) for x in quad]
    m.raw(pts, fs, uv, mat, col)
    down = Vector((0, -thick, 0))
    # Edges, and boards underneath
    m.face(a, b, b + down * .55, a + down * .55, 'Straw' if straw else 'Wood', STRAW if straw else TIMBER, -up)
    for p, q in ((a, d), (b, c)):
        o = e * (-1 if p is a else 1)
        m.face(p, q, q + down * .8, p + down * .8, 'Straw' if straw else 'Plaster', STRAW if straw else PLASTER, o)
    m.face(*(p + down * .55 for p in (a, b, c, d)), 'Boards', TIMBER, -n, along=up)


def ridge(m, a, b, wide=.3, high=.16, ends=True):
    a, b = Vector(a), Vector(b)
    d = (b - a).normalized()
    u = Vector((0, 1, 0)); u = (u - d * u.dot(d)).normalized()
    m.bar(a + u * (high * .65), b + u * (high * .65), wide, high * 1.7, 'Stone', SLATE, ends=not ends)
    if ends:
        for p, o in ((a, -d), (b, d)): m.bar(p - o * .06, p + o * .1, wide * 1.35, high * 2.6, 'Stone', '#4c525c', up=u)


def roof(m, h):
    ev, pitch = h['eave'], h['pitch']
    top = h['floor'] + h['high']
    x0, z0, x1, z1 = h['x'] - ev, h['z'] - ev, h['x'] + h['wide'] + ev, h['z'] + h['deep'] + ev
    y = top + .22 - ev * pitch
    if h['roof'] == 'Skirt':
        run = ev + h['inset']; t = y + run * pitch
        a, b, c, d = (x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1)
        e, f, g, i = (x0 + run, t, z0 + run), (x1 - run, t, z0 + run), (x1 - run, t, z1 - run), (x0 + run, t, z1 - run)
        for q in ((a, b, f, e), (b, c, g, f), (c, d, i, g), (d, a, e, i)): tiled(m, *q)
        for p, q in ((a, e), (b, f), (c, g), (d, i)): ridge(m, p, q, .22, .1, False)
        for p, q in ((e, f), (f, g), (g, i), (i, e)): m.bar(p, q, .16, .16, 'Tile', SLATE)
        return
    x = h['wide'] >= h['deep']
    half = (h['deep'] if x else h['wide']) / 2 + ev
    peak = y + half * pitch
    inn = half if h['roof'] == 'Hip' else 0
    mx, mz = (x0 + x1) / 2, (z0 + z1) / 2
    along = ((x1 - x0) if x else (z1 - z0)) / 2
    P = lambda u, v, y_: (mx + u, y_, mz + v) if x else (mx + v, y_, mz + u)
    r0, r1 = P(-along + inn, 0, peak), P(along - inn, 0, peak)
    for s in (-1, 1):
        tiled(m, P(-along, s * half, y), P(along, s * half, y), r1, r0)
        if inn: tiled(m, P(s * along, -half, y), P(s * along, half, y), *([r0] * 2 if s < 0 else [r1] * 2))
    if inn:
        for s in (-1, 1):
            for r, k in ((r0, -1), (r1, 1)): ridge(m, P(k * along, s * half, y), r, .22, .1, False)
    else:
        for s in (-1, 1):
            u, t, w = s * (along - ev), h['thick'] * .4, half - ev
            pk = peak - .22
            for d in (-1, 1):
                q = P(u + d * t, 0, 0); n = P(d, 0, 0); n = (n[0] - mx, 0, n[2] - mz)
                m.face(P(u + d * t, -w, top), P(u + d * t, w, top), P(u + d * t, 0, pk), P(u + d * t, 0, pk), 'Plaster', WHITE if h['name'] == 'Kura' else PLASTER, n)
            for v in [k * 1.5 for k in range(-int(w / 1.5), int(w / 1.5) + 1)]:
                hy = top + (w - abs(v)) * (pk - top) / w
                if hy - top > .25: m.bar(P(u, v, top), P(u, v, hy), .1, h['thick'] + .03, col=DARK, up=n)
            v = w * (1 - .9 / (pk - top))
            if v > .3: m.bar(P(u, -v, top + .9), P(u, v, top + .9), h['thick'] + .06, .14, col=DARK)
            # Barge boards
            for d in (-1, 1): m.bar(P(s * (along - .03), d * half, y - .14), P(s * (along - .03), 0, peak - .14), .06, .26, col=DARK)
    ridge(m, r0, r1)
    if not h['lofty']: return
    # The dojo's roof is open from below: posts from beam to ridge, and purlins
    for v in (-half * .33, half * .33):
        yy = peak - .22 - abs(v) * pitch - .16
        m.bar(P(-along + ev, v, yy), P(along - ev, v, yy), .14, .16, col=DARK)
    m.bar(P(-along + ev, 0, peak - .42), P(along - ev, 0, peak - .42), .18, .2, col=DARK)


# ---------------------------------------------------------------- what stands about: x to its right, z ahead, y up from its foot

def barrel(m, w, h, d):
    r = w / 2
    m.lathe([(r * .86, 0), (r, h * .5), (r * .88, h)], 'Boards', BOARD, seg=8, alpha=1, smooth=60)
    for y, k in ((.16, .94), (.84, .96)): m.pole((0, y * h - .035, 0), (0, y * h + .035, 0), r * k, seg=8, mat='Straw', col=ROPE, caps=False)


def crate(m, w, h, d):
    m.block((-w / 2, 0, -d / 2), (w / 2, h, d / 2), 'Boards', BOARD, much=.12, skip='b')
    for y in (.05, h - .05):
        for a in (-1, 1): m.block((-w / 2 - .02, y - .05, a * d / 2 - .02), (w / 2 + .02, y + .05, a * d / 2 + .02), 'Wood', TIMBER, skip='b')


def table(m, w, h, d):
    m.block((-w / 2, h - .06, -d / 2), (w / 2, h, d / 2), 'Paint', '#5a2f22')
    for a in (-1, 1):
        for b in (-1, 1): m.block((a * (w / 2 - .1) - .04, 0, b * (d / 2 - .08) - .04), (a * (w / 2 - .1) + .04, h - .06, b * (d / 2 - .08) + .04), 'Wood', DARK, skip='bt')
    # Tea for two
    m.lathe([(.05, 0), (.095, .05), (.03, .115)], 'Paint', '#3c5a55', U(.05, h, 0), seg=6, alpha=1)
    for x, z in ((-.3, .12), (.34, -.2)): m.pole((x, h, z), (x, h + .055, z), .03, .042, 5, 'Paint', '#cfd3c6')


def stove(m, w, h, d):
    """Kamado: clay, with two pots in it."""
    m.block((-w / 2, 0, -d / 2), (w / 2, h, d / 2), 'Plaster', '#b8a386', skip='b')
    for b in (-1, 1):
        z = b * d * .24
        m.lathe([(.27, 0), (.27, .09), (.07, .16), (.05, .22)], 'Wood', IRON, U(0, h, z), seg=8, alpha=1)
        m.block((w / 2 - .02, .1, z - .17), (w / 2 + .01, .4, z + .17), 'Paint', '#17120f', skip='wb')
        m.pole((w / 2 - .1, .12, z), (w / 2 + .14, .13, z + .04), .045, seg=4, col=DARK)


def bed(m, w, h, d):
    m.block((-w / 2, 0, -d / 2), (w / 2, h * .6, d / 2), 'Cloth', '#c9c2b0', skip='b')
    m.block((-w * .49, h * .35, -d * .49), (w * .49, h * .95, d * .25), 'Cloth', '#33486b', skip='b')
    m.block((-w * .49, h * .6, d * .2), (w * .49, h, d * .3), 'Cloth', '#d8d2c2', skip='b')
    m.block((-.22, h * .6, d * .34), (.22, h * 1.05, d * .47), 'Cloth', '#8a3b34', skip='b')


def shelf(m, w, h, d):
    for x in (-w / 2 + .02, w / 2 - .02): m.block((x - .03, 0, -d / 2), (x + .03, h, d / 2), 'Wood', TIMBER, skip='b')
    m.block((-w / 2, 0, -d / 2), (w / 2, h, -d / 2 + .02), 'Boards', DARK, skip='b')
    r = m.dice
    for i in range(4):
        y = h * (i + .06) / 3.6 if i < 3 else h - .04
        m.block((-w / 2 + .02, y, -d / 2), (w / 2 - .02, y + .04, d / 2), 'Wood', TIMBER, skip='wes')
        x = -w / 2 + .18
        while i < 3 and x < w / 2 - .14:
            s = r.uniform(.07, .11); hh = r.uniform(.16, .3)
            m.lathe([(s * .7, 0), (s, hh * .6), (s * .5, hh)], 'Paint', ['#5b6e63', '#8c7a5a', '#3f4654', '#a89a80', '#7a4a38'][r.integers(5)], U(x, y + .04, r.uniform(-.06, .08)), seg=5, alpha=1)
            x += s * 2 + r.uniform(.06, .2)


def screen(m, w, h, d):
    """Byobu: folding, painted with a branch."""
    n = 4; t = w / n
    r = m.dice
    for i in range(n):
        x0, x1 = -w / 2 + i * t, -w / 2 + (i + 1) * t
        z0, z1 = (-.1, .1) if i % 2 else (.1, -.1)
        m.bar((x0, h / 2, z0), (x1, h / 2, z1), .02, h, 'Paint', '#b48a45', much=0)
        for y in (.03, h - .03): m.bar((x0, y, z0), (x1, y, z1), .04, .06, col='#2c1a14', much=0)
        for s in (-1, 1):
            for k in range(3):
                f = r.uniform(.2, .8); y = h * r.uniform(.3, .8); z = z0 + (z1 - z0) * f + s * .014
                m.box(U(x0 + t * f, y, z), (.12, .006, .09), 'Paint', ['#e8dfd0', '#c86a62', '#3f5a3a'][k], alpha=1, rot=(0, r.uniform(0, 90), 0), smooth=1)


def rack(m, w, h, d):
    for x in (-w / 2 + .05, w / 2 - .05):
        m.block((x - .045, 0, -.045), (x + .045, h, .045), 'Wood', DARK, skip='b'); m.block((x - .05, 0, -d / 2), (x + .05, .07, d / 2), 'Wood', DARK, skip='b')
    for y in (h * .35, h * .62, h * .9): m.block((-w / 2, y - .035, -.035), (w / 2, y + .035, .035), 'Wood', TIMBER)
    for i, y in enumerate((h * .42, h * .69, h * .97)):
        if i == 1: m.pole((-w * .46, y, .07), (w * .46, y, .07), .025, seg=4, col=BOARD)
        else: m.pole((-w * .36, y, .07), (w * .12, y + .03, .07), .028, seg=4, mat='Paint', col='#1d1a22'); m.pole((w * .13, y + .03, .07), (w * .34, y + .055, .07), .027, seg=4, mat='Cloth', col='#6e2c2c')


def dummy(m, w, h, d):
    m.pole((0, 0, 0), (0, h * .62, 0), .07, seg=5); m.block((-.35, 0, -.05), (.35, .06, .05), 'Wood', DARK, skip='b'); m.block((-.05, 0, -.35), (.05, .06, .35), 'Wood', DARK, skip='b')
    m.pole((0, h * .36, 0), (0, h * .8, 0), .17, .2, seg=8, mat='Straw', col=STRAW)
    m.pole((-.42, h * .72, 0), (.42, h * .72, 0), .06, seg=5, mat='Straw', col=STRAW)
    m.ball(U(0, h * .92, 0), (.13, .13, .15), 'Straw', STRAW, alpha=1)
    for y in (.44, .7): m.pole((0, h * y - .02, 0), (0, h * y + .02, 0), .2, seg=8, mat='Cloth', col=ROPE, caps=False)


def drum(m, w, h, d):
    y, r = h * .62, w * .47
    m.lathe([(r * .88, -.35), (r, 0), (r * .88, .35)], 'Boards', '#7a2f22', U(0, y, 0), seg=8, rot=(90, 0, 0), alpha=1, smooth=60)
    for s in (-1, 1):
        m.pole((0, y, s * .335), (0, y, s * .36), r * .84, seg=8, mat='Paint', col='#d9cba6', smooth=False)
        m.pole((0, y, s * .345), (0, y, s * .366), r * .3, seg=6, mat='Paint', col='#2a2320', smooth=False)
    for z in (-.24, .24):
        m.block((-w / 2, 0, z - .05), (w / 2, .09, z + .05), 'Wood', DARK, skip='b')
        for x in (-.32, .32): m.bar((x * 1.25, .05, z), (x * .62, y - r * .7, z), .08, .08, col=DARK, up=(0, 0, 1))


def sacks(m, w, h, d):
    for i, (x, y, z, a) in enumerate(((-.42, .22, 0, 0), (.12, .22, .06, 8), (.58, .22, -.05, -6), (-.14, .58, 0, 4), (.36, .58, .02, -5))):
        m.lathe([(.12, -.42), (.23, -.28), (.23, .28), (.12, .42)], 'Straw', m.jitter(STRAW, .1), U(x, y, z), seg=7, rot=(90, 0, a), alpha=1, smooth=70)


def loft(m, w, h, d):
    boards(m, -w / 2, w / 2, -d / 2, d / 2, h, .2, 'x', BOARD, 'Boards')
    m.face((-w / 2, 0, -d / 2), (w / 2, 0, -d / 2), (w / 2, 0, d / 2), (-w / 2, 0, d / 2), 'Boards', BOARD, (0, -1, 0))
    m.block((-w / 2, -.05, d / 2 - .06), (w / 2, h, d / 2 + .06), 'Wood', DARK)
    for i in range(4): m.block((-w / 2 + .2 + i * 1.72 - .06, -.14, -d / 2), (-w / 2 + .2 + i * 1.72 + .06, 0, d / 2), 'Wood', TIMBER, skip='t')


def stairs(m, w, h, d):
    n = 14
    for i in range(n):
        y, z = h * (i + 1) / n, -d / 2 + d * i / n
        m.block((-w / 2, y - .05, z - .02), (w / 2, y, z + d / n), 'Wood', FLOOR, much=.06, skip='n')
        m.face((-w / 2, max(0, y - h / n), z + .03), (w / 2, max(0, y - h / n), z + .03), (w / 2, y - .05, z + .03), (-w / 2, y - .05, z + .03), 'Wood', DARK, (0, 0, -1))
    # Drawers underneath
    for i in range(0, n, 2):
        z0, z1, top = -d / 2 + d * i / n, -d / 2 + d * (i + 2) / n, h * (i + 1) / n - .04
        for s in (-1, 1): m.face((s * (w / 2 - .02), 0, z0), (s * (w / 2 - .02), 0, z1), (s * (w / 2 - .02), top, z1), (s * (w / 2 - .02), top, z0), 'Boards', TIMBER, (s, 0, 0), along=(0, 0, 1))


def rail(m, w, h, d):
    m.block((-w / 2, h - .08, -.045), (w / 2, h, .045), 'Wood', DARK); m.block((-w / 2, .3, -.03), (w / 2, .37, .03), 'Wood', TIMBER)
    k = max(1, round(w / .9))
    for i in range(k + 1): m.block((-w / 2 + i * w / k - .04, 0, -.04), (-w / 2 + i * w / k + .04, h - .06, .04), 'Wood', DARK, skip='bt')


def well(m, w, h, d):
    r = w / 2
    m.pole((0, 0, 0), (0, h, 0), r, seg=8, mat='Stone', col=STONE, caps=False, smooth=False)
    for i in range(8):  # the rim, and the dark inside it
        a, b = (i * math.pi / 4 for i in (i, i + 1))
        P = lambda g, k, y: (math.sin(g) * r * k, y, math.cos(g) * r * k)
        m.face(P(a, 1, h), P(b, 1, h), P(b, .72, h), P(a, .72, h), 'Stone', STONE, (0, 1, 0))
        m.face(P(a, .72, h), P(b, .72, h), P(b, .72, .1), P(a, .72, .1), 'Stone', '#4a4b4e', (-math.sin((a + b) / 2), 0, -math.cos((a + b) / 2)))
    m.pole((0, .1, 0), (0, .16, 0), r * .75, seg=8, mat='Paint', col='#0c1014', smooth=False)
    for s in (-1, 1): m.block((s * r * .98 - .07, 0, -.07), (s * r * .98 + .07, 2.3, .07), 'Wood', TIMBER, skip='b')
    m.bar((-r * 1.1, 2.2, 0), (r * 1.1, 2.2, 0), .12, .14)
    for s in (-1, 1): m.bar((-r * 1.25, 2.32, s * .33), (r * 1.25, 2.32, s * .33), .75, .08, 'Straw', STRAW, up=(0, 1, s * .75))
    m.pole((0, 1.1, .12), (0, 2.1, .12), .018, seg=3, mat='Straw', col=ROPE, caps=False)
    m.pole((0, .86, .12), (0, 1.1, .12), .12, .15, 6, 'Boards', BOARD)


def cart(m, w, h, d):
    m.block((-w / 2 + .12, h - .06, -d / 2), (w / 2 - .12, h, d / 2), 'Boards', BOARD)
    for s in (-1, 1):
        m.block((s * (w / 2 - .14) - .05, h - .14, -d / 2 - .1), (s * (w / 2 - .14) + .05, h + .01, d / 2 + .9), 'Wood', TIMBER)
        m.ring(U(s * (w / 2 - .03), h * .56, -.1), h * .5, .05, 'Wood', DARK, seg=10, rot=(0, 90, 0), alpha=1)
        m.pole((s * (w / 2 - .09), h * .56, -.1), (s * (w / 2 + .04), h * .56, -.1), .1, seg=6, col=DARK, smooth=False)
        for i in range(3):
            a = i * math.pi / 3
            m.bar((s * (w / 2 - .03), h * .56 - math.sin(a) * h * .5, -.1 - math.cos(a) * h * .5), (s * (w / 2 - .03), h * .56 + math.sin(a) * h * .5, -.1 + math.cos(a) * h * .5), .06, .04, up=(1, 0, 0), ends=False)
    m.block((-w / 2, h * .53, -.14), (w / 2, h * .6, -.06), 'Wood', DARK)
    m.block((-w / 2 + .1, h - .1, d / 2 + .78), (w / 2 - .1, h - .02, d / 2 + .88), 'Wood', DARK)
    for i in range(3): m.lathe([(.1, -.4), (.2, -.26), (.2, .26), (.1, .4)], 'Straw', m.jitter(STRAW, .1), U((-.32, .3, 0)[i], h + (.19, .19, .5)[i], (-.5, -.45, -.48)[i]), seg=7, rot=(90, 0, 4 * i), alpha=1, smooth=70)


def stall(m, w, h, d):
    m.block((-w / 2, 0, -d / 2), (w / 2, h, d / 2), 'Boards', BOARD, skip='b')
    m.block((-w / 2 - .03, h - .07, -d / 2 - .03), (w / 2 + .03, h + .01, d / 2 + .03), 'Wood', TIMBER)
    for s in (-1, 1): m.pole((s * 1.25, 0, -.75), (s * 1.25, 2.9, -.75), .055, seg=5, col=BAMBOO, mat='Paint'); m.pole((s * 1.25, 1.9, -.7), (s * 1.25, 2.68, .85), .035, seg=4, col=BAMBOO, mat='Paint')
    tiled(m, (-1.4, 2.7, .95), (1.4, 2.7, .95), (1.4, 2.95, -.75), (-1.4, 2.95, -.75), .1, straw=True)
    # A striped cloth over the front, and what is for sale
    for i in range(6): m.face((-1.35 + i * .45, 2.26, .96), (-.9 + i * .45, 2.26, .96), (-.9 + i * .45, 2.64, .96), (-1.35 + i * .45, 2.64, .96), 'Cloth', ['#8f2f2b', '#d6ccb6'][i % 2], (0, 0, 1), along=(0, 1, 0))
    for x, c in ((-.8, '#c9702a'), (-.1, '#5e7a3a'), (.65, '#b9b09a')):
        m.pole((x, h, .05), (x, h + .08, .05), .2, .27, 7, 'Straw', STRAW)
        for i in range(3): m.ball(U(x + math.sin(i * 2.1) * .1, h + .1, .05 + math.cos(i * 2.1) * .1), .08, 'Paint', m.jitter(c, .1), alpha=1)


def hay(m, w, h, d):
    for i in range(4):
        a = i * 1.57 + .5
        x, z = math.cos(a) * w * .2, math.sin(a) * d * .18
        m.lathe([(w * .3, 0), (w * .27, h * .4), (w * .14, h * .8), (.03, h * (1.0 - .07 * i))], 'Straw', m.jitter(STRAW, .12), U(x, 0, z), seg=7, smooth=70, alpha=1)


def logs(m, w, h, d):
    r = .155
    for j in range(max(1, round(h / (r * 1.8)))):
        n = int(w / (2 * r)) - j % 2
        for i in range(n):
            x, y = -w / 2 + r * (1 + j % 2) + i * 2 * r, r + j * r * 1.75
            m.pole((x, y, -d / 2), (x, y, d / 2 - .03), r, seg=6, col=DARK, caps=False, cut=4)
            for s in (-1, 1): m.pole((x, y, s * (d / 2 - .05)), (x, y, s * (d / 2 - .02)), r * .86, seg=6, col='#b08d5c', cut=4)
    for s in (-1, 1): m.block((s * (w / 2 + .03) - .05, 0, -.05), (s * (w / 2 + .03) + .05, h + .1, .05), 'Wood', TIMBER, skip='b')


def toro(m, w, h, d):
    """A stone lantern. Its light burns behind the four openings."""
    P = lambda y0, y1, a, b, seg=6, col=STONE: m.pole((0, y0, 0), (0, y1, 0), a, b, seg, 'Stone', col, smooth=False)
    P(0, .16, .25, .22); P(.16, .72, .1, .085, 5); P(.72, .9, .1, .24)
    for i in range(4):
        a = (i + .5) * math.pi / 2
        m.block((math.sin(a) * .16 - .04, .9, math.cos(a) * .16 - .04), (math.sin(a) * .16 + .04, 1.22, math.cos(a) * .16 + .04), 'Stone', STONE, skip='bt')
    P(1.2, 1.26, .2, .32); P(1.26, 1.44, .32, .08, col=MOSS); P(1.42, 1.54, .07, .03, 5)


def fence(m, w, h, d):
    tall = h > 2.2
    y = h - .2
    for s in (-1, 1):
        m.face((-w / 2, .33 if tall else 0, s * .16), (w / 2, .33 if tall else 0, s * .16), (w / 2, y, s * .15), (-w / 2, y, s * .15), 'Plaster', PLASTER if tall else OCHRE, (0, 0, s), along=(0, 1, 0), cut=2.6)
        if tall:
            m.block((-w / 2, 0, min(s * .1, s * .19)), (w / 2, .34, max(s * .1, s * .19)), 'Stone', STONE, cut=2.6, skip='bwe' + ('s' if s > 0 else 'n'))
            m.block((-w / 2, 1.3, s * .16 - .01), (w / 2, 1.38, s * .16 + .01), 'Plaster', '#efeadb', cut=2.6, skip='we' + ('s' if s > 0 else 'n'))
    for s in (-1, 1):  # its ends
        m.face((s * w / 2, 0, -.16), (s * w / 2, 0, .16), (s * w / 2, y, .15), (s * w / 2, y, -.15), 'Plaster', PLASTER if tall else OCHRE, (s, 0, 0))
        tiled(m, (-w / 2, y, s * .3), (w / 2, y, s * .3), (w / 2, h, 0), (-w / 2, h, 0), .06, step=2.6)
    ridge(m, (-w / 2, h - .06, 0), (w / 2, h - .06, 0), .17, .07, False)


def gate(m, w, h, d):
    for s in (-1, 1):
        m.block((s * 2.6 - .18, 0, -.18), (s * 2.6 + .18, 3.2, .18), 'Wood', TIMBER, skip='b'); m.block((s * 2.6 - .24, 0, -.24), (s * 2.6 + .24, .24, .24), 'Stone', STONE, skip='b')
        for z in (-.75, .75): m.block((s * 2.6 - .08, 0, z - .08), (s * 2.6 + .08, 2.6, z + .08), 'Wood', TIMBER, skip='b'); m.bar((s * 2.6, 2.3, 0), (s * 2.6, 2.3, z * 1.1), .1, .12)
        tiled(m, (-3.3, 3.3, s * 1.1), (3.3, 3.3, s * 1.1), (3.3, 3.85, 0), (-3.3, 3.85, 0), .2)
        # The leaves, barred
        m.block((min(0, s * 2.44) + .01, .06, -.06), (max(0, s * 2.44) - .01, 2.72, .06), 'Boards', BOARD, much=.05)
        for y in (.5, 1.4, 2.3): m.block((min(0, s * 2.42) + .02, y - .08, -.085), (max(0, s * 2.42) - .02, y + .08, .085), 'Iron', IRON)
    m.block((-3.0, 2.75, -.12), (3.0, 3.05, .12), 'Wood', DARK); m.block((-3.2, 3.1, -.09), (3.2, 3.3, .09), 'Wood', TIMBER)
    ridge(m, (-3.3, 3.8, 0), (3.3, 3.8, 0), .26, .13)


def shrine(m, w, h, d):
    m.block((-w / 2, 0, -d / 2), (w / 2, .3, d / 2), 'Boards', TIMBER, skip='b')
    for a in (-1, 1):
        for b in (-1, 1): m.pole((a * w * .44, .3, b * d * .42), (a * w * .44, h, b * d * .42), .09, seg=6, col=RED, mat='Paint', caps=False)
    m.block((-w * .4, .3, -d * .4), (w * .4, h, d * .28), 'Boards', BOARD, skip='bt')
    m.block((-w * .4, .4, d * .28), (w * .4, h - .3, d * .29), 'Paint', '#1c1410', skip='bts')
    m.face((-w * .4, .4, d * .3), (w * .4, .4, d * .3), (w * .4, h - .3, d * .3), (-w * .4, h - .3, d * .3), 'Bars', TIMBER, (0, 0, 1), along=(0, 1, 0))
    m.block((-w * .5, h - .16, -d * .46), (w * .5, h, d * .46), 'Paint', RED)
    m.tube([U(-w * .44, h - .3, d * .46), U(-w * .2, h - .48, d * .48), U(0, h - .34, d * .48), U(w * .2, h - .48, d * .48), U(w * .44, h - .3, d * .46)], [.03, .07, .05, .07, .03], 'Straw', STRAW, seg=4, alpha=1)
    for x in (-.45, 0, .45): m.face((x - .07, h - .85, d * .49), (x + .07, h - .85, d * .49), (x + .07, h - .45, d * .49), (x - .07, h - .45, d * .49), 'Cloth', '#e8e4d8', (0, 0, 1))
    m.block((-.5, 0, d * .5 + .1), (.5, .34, d * .5 + .45), 'Wood', DARK, skip='b')


def torii(m, w, h, d):
    for s in (-1, 1): m.pole((s * 1.33, 0, 0), (s * 1.22, h - .25, 0), .15, .12, 6, 'Paint', RED, caps=False); m.pole((s * 1.33, 0, 0), (s * 1.32, .3, 0), .2, .18, 6, 'Paint', '#26211f', smooth=False)
    n = 4
    for i in range(n):
        x0, x1 = -1.95 + 3.9 * i / n, -1.95 + 3.9 * (i + 1) / n
        f = lambda x: .12 * (abs(x) / 1.95) ** 2
        m.bar((x0, h - .19 + f(x0), 0), (x1, h - .19 + f(x1), 0), .24, .16, 'Paint', RED, ends=i in (0, n - 1), much=0); m.bar((x0, h - .055 + f(x0), 0), (x1, h - .055 + f(x1), 0), .3, .1, 'Paint', '#26211f', ends=i in (0, n - 1), much=0)
    m.block((-1.6, h - .85, -.07), (1.6, h - .65, .07), 'Paint', RED); m.block((-.14, h - .65, -.05), (.14, h - .27, .05), 'Paint', RED, skip='bt')


def tower(m, w, h, d):
    y = 5.4
    for a in (-1, 1):
        for b in (-1, 1): m.pole((a * 1.12, 0, b * 1.12), (a * 1.02, 7.3, b * 1.02), .12, .1, 5, caps=False)
    for lo, hi in ((.5, 2.6), (2.7, 5.0)):
        for s in (-1, 1):
            m.bar((-1.1, lo, s * 1.08), (1.1, hi, s * 1.08), .07, .11, ends=False); m.bar((1.1, lo, s * 1.1), (-1.1, hi, s * 1.1), .07, .11, ends=False)
            m.bar((s * 1.08, lo, -1.1), (s * 1.08, hi, 1.1), .07, .11, ends=False)
    for yy in (2.65, 5.15):
        for s in (-1, 1): m.bar((-1.25, yy, s * 1.1), (1.25, yy, s * 1.1), .1, .14); m.bar((s * 1.1, yy, -1.25), (s * 1.1, yy, 1.25), .1, .14)
    m.block((-1.3, y - .14, -1.3), (1.3, y, 1.3), 'Boards', BOARD)
    for s in (-1, 1):
        m.block((s * 1.2 - .05, y + .67, -1.25), (s * 1.2 + .05, y + .75, 1.25), 'Wood', DARK)
        m.block((s * 1.2 - .02, y, -1.25), (s * 1.2 + .02, y + .68, 1.25), 'Boards', BOARD, skip='bt')
        tiled(m, (-1.7, 7.2, s * 1.7), (1.7, 7.2, s * 1.7), (1.7, 8.0, 0), (-1.7, 8.0, 0), .15, straw=True)
    m.pole((-1.75, 8.0, 0), (1.75, 8.0, 0), .1, seg=5, mat='Straw', col=STRAW)
    # The fire bell, and the ladder up
    m.lathe([(.2, -.34), (.16, .0), (.03, .1)], 'Iron', '#6f6a45', U(.55, 7.1, .55), seg=7, alpha=1); m.pole((.55, 7.15, .55), (.55, 7.5, .55), .02, seg=3, mat='Iron', col=IRON, caps=False)
    for s in (-1, 1): m.pole((s * .26, 0, -1.4), (s * .26, y + .7, -1.36), .045, seg=4)
    for i in range(16): m.pole((-.27, .3 + i * .33, -1.38), (.27, .3 + i * .33, -1.38), .03, seg=3, caps=False)


def bridge(m, w, h, d):
    arch = lambda z: .95 * (1 - z * z / 12.25)
    n = 10
    for i in range(n):
        z0, z1 = -3.5 + 7 * i / n, -3.5 + 7 * (i + 1) / n
        for x0, x1 in ((-1.4, 0), (0, 1.4)):
            m.face((x0, arch(z0), z0), (x1, arch(z0), z0), (x1, arch(z1), z1), (x0, arch(z1), z1), 'Boards', BOARD, (0, 1, 0), along=(1, 0, 0), shift=(0, 0))
        m.face((-1.4, arch(z0) - .08, z0), (1.4, arch(z0) - .08, z0), (1.4, arch(z1) - .08, z1), (-1.4, arch(z1) - .08, z1), 'Boards', DARK, (0, -1, 0), along=(1, 0, 0), cut=3)
        for s in (-1, 1): m.bar((s * 1.34, arch(z0) - .17, z0), (s * 1.34, arch(z1) - .17, z1), .14, .32, 'Paint', RED, ends=i in (0, n - 1), much=0)
    for s in (-1, 1):
        # The rail follows the straight pieces it is walked on as
        zs = [-2.5 + i for i in range(6)]
        for z0, z1 in zip(zs, zs[1:]):
            m.bar((s * 1.36, arch(z0) + .75, z0), (s * 1.36, arch(z1) + .75, z1), .12, .1, 'Paint', RED, much=0, ends=False); m.bar((s * 1.36, arch(z0) + .4, z0), (s * 1.36, arch(z1) + .4, z1), .06, .08, 'Paint', RED, much=0, ends=False)
        for z in zs:
            end = z in (zs[0], zs[-1])
            m.block((s * 1.36 - .08, arch(z) - .3, z - .08), (s * 1.36 + .08, arch(z) + (.86 if end else .72), z + .08), 'Paint', RED, skip='b')
            if end: m.lathe([(.09, 0), (.1, .1), (0, .24)], 'Paint', '#c79a3a', U(s * 1.36, arch(z) + .86, z), seg=5, alpha=1)
        for z in (-1.4, 1.4): m.pole((s * 1.15, V['bed'], z), (s * 1.15, arch(z) - .2, z), .12, seg=5, caps=False)
    for z in (-1.4, 1.4): m.bar((-1.3, .35, z), (1.3, .35, z), .1, .14)


def plank(m, w, h, d):
    for x in (-.25, .25): m.block((x - .235, -.06, -d / 2), (x + .235, h, d / 2), 'Wood', BOARD, much=.1)


def post(m, w, h, d):
    m.pole((0, 0, 0), (0, h, 0), .14, .125, 6, 'Wood', TIMBER)
    m.pole((0, h - .18, 0), (0, h - .08, 0), .145, seg=6, mat='Straw', col=ROPE, caps=False)


MAKE = dict(Barrel=barrel, Crate=crate, Table=table, Stove=stove, Bed=bed, Shelf=shelf, Screen=screen, Rack=rack, Dummy=dummy, Drum=drum, Sacks=sacks, Loft=loft, Stairs=stairs, Rail=rail,
            Well=well, Cart=cart, Stall=stall, Straw=hay, Wood=logs, Toro=toro, Fence=fence, Gate=gate, Shrine=shrine, Torii=torii, Tower=tower, Bridge=bridge, Plank=plank, Post=post)


def props(m, wanted):
    for p in V['props']:
        if p['name'] in MAKE and wanted(p):
            m.stand(p['at'], p['yaw'])
            MAKE[p['name']](m, *p['size'])
    m.stand()


# ---------------------------------------------------------------- the houses

def rooms(m, i, kinds, hole=None):
    mine = [r for r in V['rooms'] if r['house'] == i]
    for r, k in zip(mine, kinds):
        a, b = r['min'], r['max']
        if k == 't': tatami(m, a[0], b[0], a[2], b[2], a[1], hole)
        else: boards(m, a[0], b[0], a[2], b[2], a[1], .22, 'x' if k == 'x' else 'z', hole=hole)


def house(name, i, paint, within, kinds, seed):
    h = V['houses'][i]
    m = Model(name, seed)
    base_(m, h); walls(m, h, paint, within); rooms(m, i, kinds); roof(m, h)
    if not h['lofty'] and h['roof'] != 'Skirt': ceiling(m, h['x'], h['x'] + h['wide'], h['z'], h['z'] + h['deep'], h['floor'] + h['high'] - .02)
    props(m, lambda p: inside(p['at'], h))
    return m


def Inn():
    m = house('Inn', 0, OCHRE, PLASTER, 'zxt', 1)
    hole = (-18, -16.4, -13, -8.5)
    ceiling(m, -19, -5, -16, -7, 3.06, hole)
    walls(m, TOP, OCHRE, PLASTER); rooms(m, 1, 'ttt', hole); roof(m, TOP)
    ceiling(m, -18, -6, -15, -8, 5.68)
    # The edge of the hole the stairs come up through
    for a, b in (((-16.4, 3.0, -13), (-16.4, 3.0, -8.5)), ((-18, 3.0, -13), (-16.4, 3.0, -13)), ((-18, 3.0, -8.5), (-16.4, 3.0, -8.5))): m.bar((a[0], 3.17, a[2]), (b[0], 3.17, b[2]), .1, .27, col=DARK)
    # A sign over the way in from the street
    m.block((-4.98, 2.62, -11.0), (-4.9, 3.05, -9.6), 'Wood', DARK)
    return m.bake()


def Tea(): return house('Tea', 2, '#b8956a', '#cbb98f', 'tz', 2).bake()


def Kura():
    m = house('Kura', 3, WHITE, WHITE, 'x', 3)
    return m.bake()


def Dojo():
    m = house('Dojo', 4, WHITE, PLASTER, 'xtt', 4)
    for b in range(3):
        z = 8.4 + b * 2.6
        m.block((6, 3.3, z - .11), (16, 3.56, z + .11), 'Wood', TIMBER)
        for x in (8.5, 13.5): m.block((x - .07, 3.56, z - .07), (x + .07, 6.9 - abs(z - 11) * .5 - .4, z + .07), 'Wood', DARK, skip='bt')
    return m.bake(reach=2.8)


def Home(): return house('Home', 5, WHITE, '#cfc5a8', 'ttttx'[:len([r for r in V['rooms'] if r['house'] == 5])], 5).bake()


# ---------------------------------------------------------------- out of doors

def Grounds():
    m = Model('Grounds', 6)
    homes = [h for h in V['houses']]
    props(m, lambda p: not any(inside(p['at'], h) for h in homes))
    # The shrine's terrace and roof
    m.block((-26.2, 0, 15.6), (-22.2, .45, 19.6), 'Stone', STONE, skip='b')
    for s in (-1, 1): tiled(m, (-24.2 + s * 1.9, 2.35, 16.3), (-24.2 + s * 1.9, 2.35, 19.4), (-24.2, 3.5, 19.4), (-24.2, 3.5, 16.3), .2)
    ridge(m, (-24.2, 3.46, 16.3), (-24.2, 3.46, 19.4), .24, .12)
    for s in (0, 1): m.block((-24.9, 0, 15.1 + s * .25), (-23.5, .15 + s * .15, 15.6), 'Stone', STONE, skip='b')
    # Ropes and bamboo from roof to roof
    for l in V['lines']:
        a, b = l['a'], l['b']
        if l['kind'] == 'Rope':
            n = 8
            pts = [U(*[a[k] + (b[k] - a[k]) * i / n - (l['sag'] * 4 * i / n * (1 - i / n) if k == 1 else 0) for k in range(3)]) for i in range(n + 1)]
            m.tube(pts, .03, 'Straw', ROPE, seg=3, alpha=1)
        if l['kind'] == 'Pole': m.pole((a[0], a[1] - .055, a[2]), (b[0], b[1] - .055, b[2]), .06, .05, 5, 'Paint', BAMBOO)
    # The hooks the street's lanterns hang from
    for l in V['lamps']:
        if l['kind'] == 'Hanging' and l['room'] < 0: m.pole((l['at'][0], l['at'][1] + .2, l['at'][2]), (l['at'][0], l['at'][1] + .75, l['at'][2]), .014, seg=3, mat='Iron', col=IRON, cut=9, caps=False)
        if l['kind'] == 'Hanging' and l['room'] >= 0: m.pole((l['at'][0], l['at'][1] + .2, l['at'][2]), (l['at'][0], V['rooms'][l['room']]['max'][1], l['at'][2]), .014, seg=3, mat='Iron', col=IRON, cut=9, caps=False)
    m.bake(ground=False)
    return m


def Earth():
    """The ground, the stream's bed, stones, moss and grass."""
    m = Model('Earth', 7)
    r = np.random.default_rng(8)
    X, Z, B = V['size'][0] + 6, V['size'][1] + 6, V['bank']
    waves = [(r.uniform(.15, .9, 2) * r.choice([-1, 1], 2), r.uniform(0, 6.28)) for _ in range(9)]
    def n01(x, z): return .5 + sum(math.sin(w[0] * x + w[1] * z + p) for w, p in waves) / 18
    blocks = [(h['x'] - h['porch'][2], h['x'] + h['wide'] + h['porch'][3], h['z'] - h['porch'][0], h['z'] + h['deep'] + h['porch'][1]) for h in V['houses'] if not h['upper']]
    def wall(x, z): return min([max(a - x, x - b, c - z, z - d) for a, b, c, d in blocks] + [V['size'][0] - abs(x), V['size'][1] - abs(z)])
    def paint(x, z):
        path = max(0, 1 - max(0, abs(x) - 2.2) / 1.6)
        near = wall(x, z)
        green = max(0, min(1, (1.6 - near) / 1.3)) * .8 + max(0, 1 - abs(abs(z) - B) / 1.6) * .8 + (n01(x, z) - .5) * 1.4
        green = max(0, min(1, green * (1 - path)))
        a, b, c = rgb(EARTH), rgb(MOSS), rgb('#a08a6c')
        q = [a[i] * (1 - path * .5) + c[i] * path * .5 for i in range(3)]
        k = .82 + .36 * n01(z * 1.7 + 4, x * 1.7)
        return tuple(min(1, (q[i] * (1 - green) + b[i] * green) * k) for i in range(3))
    s = 1.0
    for side in (-1, 1):
        nx, nz = int(2 * X / s), math.ceil((Z - B) / s)
        P = [[(-X + i * s, side * min(Z, B + j * s)) for i in range(nx + 1)] for j in range(nz + 1)]
        pts = [U(x, 0, z) for row in P for x, z in row]
        cols = [paint(x, z) for row in P for x, z in row]
        keep, uv = [], []
        for j in range(nz):
            for i in range(nx):
                q = [j * (nx + 1) + i, j * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i]
                cx, cz = -X + (i + .5) * s, side * (B + (j + .5) * s)
                if wall(cx, cz) < -1.2 and abs(cx) < V['size'][0] and abs(cz) < V['size'][1]: continue
                if (pts[q[1]] - pts[q[0]]).cross(pts[q[2]] - pts[q[0]]).z < 0: q.reverse()
                keep.append(q); uv += [(pts[k].x / 2, pts[k].y / 2) for k in q]
        m.part = 'Ground'
        m.raw(pts, keep, uv, 'Earth', EARTH, smooth=False)
        b_ = m.bins[('Ground', 'Earth')]
        c = [(*cols[k], 1.0) for f in keep for k in f]
        b_['c'][-len(c):] = c
        m.part = 'Body'
        m.face((-X, V['bed'], side * B), (X, V['bed'], side * B), (X, 0, side * B), (-X, 0, side * B), 'Earth', '#6b5a45', (0, 0, -side), cut=2.05, along=(0, 1, 0))
        x = -X
        while x < X:  # stones along the water
            w = r.uniform(.14, .42)
            if abs(x) > 1.9: m.rock((x, r.uniform(-.5, -.12), side * (B - .02 + r.uniform(-.1, .06))), w * 1.25, seed=int(r.integers(1 << 30)))
            x += w * r.uniform(2.6, 4.2)
    m.face((-X, V['bed'], -B), (X, V['bed'], -B), (X, V['bed'], B), (-X, V['bed'], B), 'Earth', '#55503f', (0, 1, 0), cut=2.05)
    for _ in range(16): m.rock((r.uniform(-X, X), V['bed'] + .03, r.uniform(-B, B)), r.uniform(.1, .4), col='#6f7268', seed=int(r.integers(1 << 30)))
    # Flat stones down the street and up to the doors
    def path(points, w):
        for (x0, z0), (x1, z1) in zip(points, points[1:]):
            l = math.dist((x0, z0), (x1, z1)); k = max(1, round(l / (w * 1.25)))
            for i in range(k):
                f = (i + .5) / k
                m.flag((x0 + (x1 - x0) * f + r.uniform(-.09, .09), 0, z0 + (z1 - z0) * f + r.uniform(-.09, .09)), w * r.uniform(.46, .58), turn=r.uniform(0, 1))
    path([(0, -19.4), (0, -3.6)], .62); path([(0, 3.6), (0, 19.4)], .62)
    for p in ([(-.6, -11.5), (-3.7, -11.5)], [(.6, -9.5), (3.7, -9.5)], [(.6, 11), (4.6, 11)], [(-.6, 10.5), (-4.7, 10.5)], [(-24.2, 9.9), (-24.2, 15)]): path(p, .5)
    for _ in range(34):
        x, z = r.uniform(-27, 27), r.uniform(-21, 21)
        if abs(z) > B + .3 and wall(x, z) > .3 and abs(x) > 1: m.rock((x, -.02, z), r.uniform(.05, .16), seed=int(r.integers(1 << 30)))
    # Grass
    m.part = 'Grass'
    def tuft(x, y, z, size, col):
        a = r.uniform(0, 3.14)
        for k in (0, 1.57): m.card((x, y, z), size * r.uniform(1.1, 1.4), size * r.uniform(.8, 1.1), a + k, 3, m.jitter(col, .2), alpha=.8, below=.02)
    for _ in range(1500):
        x, z = r.uniform(-27.8, 27.8), r.uniform(-21.8, 21.8)
        near, w = abs(abs(z) - B), wall(x, z)
        if abs(z) < B + .05 or w < .12: continue
        g = max(0, 1 - w / .7) + max(0, 1 - near / .8) + (n01(x, z) - .62) * 3
        if abs(x) < 2.4 and near > .6: g -= 1
        if r.uniform() < g * .7: tuft(x, 0, z, r.uniform(.22, .42) * (1.3 if near < .5 else 1), '#7f9148')
    for _ in range(70):
        x, s_ = r.uniform(-X, X), r.choice([-1, 1])
        if abs(x) > 3: tuft(x, V['water'] - .15, s_ * (B - r.uniform(.1, .5)), r.uniform(.6, 1.0), '#8c9a55')
    m.part = 'Body'
    # Shade: near walls and under eaves the sky is smaller. The houses are not in this model, so it is worked out from their plans.
    m.bake(reach=1.2, rays=12)
    for (part, mat), b in m.bins.items():
        if mat == 'Leaf': continue
        k = 0
        for f in b['f']:
            for i in f:
                x, y, z = -b['v'][i][0], b['v'][i][2], -b['v'][i][1]
                w = wall(x, z)
                c = b['c'][k]
                b['c'][k] = (*c[:3], c[3] * (.42 + .58 * max(0, min(1, (w + .1) / 1.7)) ** .7 if abs(z) > B - .01 else .8))
                k += 1
    return m


# ---------------------------------------------------------------- trees

def clump(m, c, size, sort, col, r, flat=1.0):
    """Leaves on three sheets that cross, and one that lies."""
    x, y, z = c
    a = r.uniform(0, 3.14)
    for k in range(3): m.card((x, y - size * flat * .5, z), size * 2.1, size * flat * r.uniform(1.25, 1.5), a + k * 1.047, sort, m.jitter(col, .12), alpha=.55 + .15 * k)
    # From above and below: the sheet that lies across it
    c_, s_ = math.cos(a) * size, math.sin(a) * size
    u, v = (sort % 2) * .5, .5
    if sort == 0: u, v = .5, .5  # needles seen from above are a round thing too
    pts = [U(x - c_ + s_, y + size * .1, z - s_ - c_), U(x + c_ + s_, y + size * .1, z + s_ - c_), U(x + c_ - s_, y + size * .1, z + s_ + c_), U(x - c_ - s_, y + size * .1, z - s_ + c_)]
    m.raw(pts, [[0, 1, 2, 3]], [(u, v), (u + .5, v), (u + .5, v + .5), (u, v + .5)], 'Leaf', m.jitter(col, .1), alpha=.8)


def Trees():
    m = Model('Trees', 9)
    r = m.dice
    for p in V['props']:
        if p['name'] not in ('Pine', 'Cherry'): continue
        x, _, z = p['at']; high = p['size'][1]
        arms = [l for l in V['lines'] if l['kind'] == 'Branch' and math.hypot(l['a'][0] - x, l['a'][2] - z) < .5]
        pine = p['name'] == 'Pine'
        bark = '#6a5240' if pine else '#5b4744'
        top = arms[-1]['a'][1] + .4
        m.pole((x, -.1, z), (x, .5, z), .42, .26, 6, 'Wood', bark, caps=False); m.pole((x, .5, z), (x, top, z), .26, .14, 6, 'Wood', bark)
        tips = []
        for l in arms:
            a, b = Vector(l['a']), Vector(l['b'])
            d = (b - a).normalized()
            m.pole(a - d * .15 - Vector((0, .07, 0)), b - Vector((0, .05, 0)), .09, .055, 5, 'Wood', bark, caps=False)
            side = Vector((d.z, 0, -d.x))
            for f, s in ((.6, 1), (.8, -1), (1, .2)):
                q = a.lerp(b, f); e = q + d * r.uniform(.4, .8) * (1.2 if s == .2 else .7) + side * s * r.uniform(.6, .95) + Vector((0, r.uniform(.15, .4), 0))
                m.pole(q - Vector((0, .05, 0)), e, .04, .02, 3, 'Wood', bark, caps=False); tips.append((e, r.uniform(.75, 1.05)))
        for i in range(5):  # and what is above the branches that can be stood on
            a, h = i * 2.4 + 1, top - .4 + (high - top) * (i / 5)
            k = (1.4 if pine else 1.8) * (1 - i / 7)
            e = Vector((x + math.cos(a) * k, h + r.uniform(.5, .8), z + math.sin(a) * k))
            m.pole((x, min(h, top - .02), z), e, .06, .025, 3, 'Wood', bark, caps=False); tips.append((e, r.uniform(.95, 1.2)))
        if pine: tips.append((Vector((x, high - .3, z)), 1.0)); m.pole((x, top - .05, z), (x, high - .3, z), .13, .05, 5, 'Wood', bark, caps=False)
        for e, k in tips: clump(m, e, k * (1.0 if pine else .95), 0 if pine else 1, '#4f7046' if pine else '#e0a4b0', r, .62 if pine else .95)
    m.bake(reach=1.5, rays=12, ground=True)
    return m


def Bamboo():
    m = Model('Bamboo', 10)
    r = m.dice
    for p in V['props']:
        if p['name'] != 'Bamboo': continue
        w, h, d = p['size']
        spots = []
        while len(spots) < 34:
            q = (p['at'][0] + r.uniform(-w / 2, w / 2), p['at'][2] + r.uniform(-d / 2, d / 2))
            if all(math.dist(q, s) > .24 for s in spots): spots.append(q)
        for x, z in spots:
            k, l = r.uniform(.035, .055), h * r.uniform(.72, 1.1)
            lean = Vector((r.uniform(-.5, .5), 0, r.uniform(-.5, .5)))
            tip = Vector((x, l, z)) + lean
            m.pole((x, -.1, z), tip, k, k * .5, 4, 'Paint', m.jitter('#8fa257', .14), cut=2.6, caps=False)
            for i in range(4):
                f = (.5, .68, .84, 1.0)[i] + r.uniform(-.05, .05); q = Vector((x, -.1, z)).lerp(tip, f)
                m.card(q - Vector((0, .75, 0)), 1.25, 1.05, r.uniform(0, 3.14), 2, m.jitter('#7c9447', .15), (r.uniform(-.2, .2), 0, r.uniform(-.2, .2)), alpha=r.uniform(.6, .9))
    return m.bake(reach=1.2, rays=10, ground=True)


def Far(fields=True):
    """What lies beyond the walls, already in moonlight: forest, hills, a castle, and the mountain."""
    m = Model('Far', 11)
    r = np.random.default_rng(3)
    def ring(rad, base, rough, tall, col, top, seed, seg=48, spike=0.0):
        q = np.random.default_rng(seed); ph = q.uniform(0, 6.28, 12)
        pts, fs, uv, cc = [], [], [], []
        for i in range(seg + 1):
            a = i / seg * 2 * math.pi
            h = base + tall * (.5 + .5 * sum(math.sin(a * (k + 2) * rough + ph[k]) / (k + 1.4) for k in range(12)) / 2.0) + (q.uniform(0, spike) if spike else 0)
            pts += [U(math.sin(a) * rad, -6, math.cos(a) * rad), U(math.sin(a) * rad, h, math.cos(a) * rad)]
        for i in range(seg):
            f = [2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2]
            c = sum((pts[k] for k in f), Vector()) / 4
            if (pts[f[1]] - pts[f[0]]).cross(pts[f[2]] - pts[f[0]]).dot(-c) < 0: f.reverse()
            fs.append(f); cc += [rgb(top) if k % 2 else rgb(col) for k in f]
        k = len(m.bins.get(('Body', 'Far'), {'c': []})['c'])
        m.raw(pts, fs, [(0, 0)] * (4 * len(fs)), 'Far', col)
        for j, c in enumerate(cc): m.bins[('Body', 'Far')]['c'][k + j] = (*c, 1.0)
    ring(420, 10, 1.4, 44, '#1b2536', '#22304a', 1)
    ring(260, 4, 2.2, 26, '#131b29', '#18233a', 2)
    ring(120, 2, 3.1, 10, '#0c121c', '#111a2a', 3, 64, 3.0)
    ring(62, 3.4, 5.0, 3.6, '#070b11', '#0c141f', 4, 72, 1.8)
    # The mountain, far off beyond the north gate, with snow on its shoulders
    c, seg, prof = Vector((-150, 0, 520)), 14, [(0, 150), (18, 148), (70, 96), (150, 44), (300, 0)]
    for (r0, y0), (r1, y1) in zip(prof, prof[1:]):
        for i in range(seg):
            a, b = i / seg * 6.2832, (i + 1) / seg * 6.2832
            jag = lambda g, rr: 1 + .05 * math.sin(g * 7 + rr) + .03 * math.sin(g * 17)
            q = [c + Vector((math.sin(g) * rr * jag(g, rr), yy, math.cos(g) * rr * jag(g, rr))) for g, rr, yy in ((a, r0, y0), (b, r0, y0), (b, r1, y1), (a, r1, y1))]
            lit = max(0, math.sin((a + b) / 2) * -.52 + math.cos((a + b) / 2) * -.46 + .55)
            snow = y0 > 90 or (y0 > 60 and i % 3)
            col = tuple(v * (.45 + .75 * lit) for v in (rgb('#4d6186') if snow else rgb('#1f2c44')))
            m.face(*q, 'Far', col, (q[0] + q[2]) / 2 - c + Vector((0, 60, 0)), cut=999)
    # A castle on a hill, three lights in its windows
    k = Vector((170, 22, 250))
    for i, (w, h) in enumerate(((26, 9), (20, 8), (14, 8), (9, 7))):
        y = k.y + i * 8.5
        m.block((k.x - w / 2, y - 3, k.z - w / 2), (k.x + w / 2, y + h - 3, k.z + w / 2), 'Far', '#24324c', cut=999)
        for a, b in ((-1, 0), (1, 0), (0, -1), (0, 1)):
            o = w / 2 + 3; n = Vector((a, 0, b)); s = Vector((b, 0, -a)); t = Vector((k.x, y + h - 3.5, k.z))
            m.face(t + n * o + s * o, t + n * o - s * o, t + n * (o - 5) - s * (o - 5) + Vector((0, 3.4, 0)), t + n * (o - 5) + s * (o - 5) + Vector((0, 3.4, 0)), 'Far', '#101827', n + Vector((0, 1, 0)), cut=999)
    for x, y in ((-5, 24), (3, 24), (-1, 41)): m.block((k.x + x - .7, y, k.z - 14.2), (k.x + x + .7, y + 1.6, k.z - 9), 'Far', '#ffb765', cut=999)
    # Dark fields between the wall and the woods, on either side of the stream
    for s in (-1, 1) if fields else (): m.face((-70, -.05, s * 2.4), (70, -.05, s * 2.4), (70, -.05, s * 70), (-70, -.05, s * 70), 'Far', '#070a0e', (0, 1, 0), cut=999)
    return m


ALL = {f.__name__: f for f in (Inn, Tea, Kura, Dojo, Home, Grounds, Earth, Trees, Bamboo, Far)}
