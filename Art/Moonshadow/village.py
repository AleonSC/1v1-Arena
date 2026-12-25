"""The village: houses, walls, roofs and everything that stands about, built round village.json (see README.md)."""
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
        for k in sorted(marks): self.box(k - .065, k + .065, 0, self.high, post, 'Wood', DARK)
        self.box(0, n, self.high - .13, self.high, post - .01, 'Wood', DARK)
        self.box(0, n, -.05, .012, post - .02, 'Wood', DARK)
        self.box(0, n, 2.0, 2.09, post - .01, 'Wood', DARK)
        for c, i, j in runs(bays):
            if c in 'PL':
                low = c == 'L'
                top = .8 if low else 2.0
                self.panel(i, j, 0, top, paint)
                if low: self.lattice(i, j)
            self.over(i, j, paint)

    def P(self, s, y, o):
        a = self.at
        return (a[0] + s, a[1] + y, a[2] + o) if self.x else (a[0] + o, a[1] + y, a[2] + s)

    def box(self, s0, s1, y0, y1, thick, mat, col, off=0.0, much=.06, **k):
        a, b = self.P(s0, y0, off - thick / 2), self.P(s1, y1, off + thick / 2)
        self.m.block([min(p) for p in zip(a, b)], [max(p) for p in zip(a, b)], mat, col, much=much, **k)

    def side(self, s0, s1, y0, y1, o, mat, col, cut=1.0):
        """One face of it, looking to where o is."""
        n = self.P(0, 0, math.copysign(1, o)); z = self.P(0, 0, 0)
        self.m.face(self.P(s0, y0, o), self.P(s1, y0, o), self.P(s1, y1, o), self.P(s0, y1, o), mat, col, [n[i] - z[i] for i in range(3)], cut, along=(0, 1, 0))

    def panel(self, i, j, y0, y1, paint):
        t = self.thick * .32
        for d in (-1, 1):
            if d == self.out:
                # Boards at the foot of an outside wall, laid upright
                w = .2
                for k in range(round((j - i) / w)):
                    self.box(i + k * w + .006, i + (k + 1) * w - .006, y0, .78, .03, 'Wood', BOARD, d * (t + .008), .14, skip='bt')
                self.box(i, j, .77, .82, .05, 'Wood', DARK, d * (t + .015))
                if y1 > .85: self.side(i, j, .82, y1, d * t, 'Plaster', paint)
            else: self.side(i, j, y0, y1, d * t, 'Plaster', paint)

    def lattice(self, i, j):
        self.box(i, j, .8, .86, self.thick, 'Wood', DARK)
        for k in range(round((j - i) / .1)):
            self.box(i + k * .1 + .035, i + k * .1 + .065, .86, 2.0, .045, 'Wood', TIMBER, skip='bt', cut=2)
        for y in (1.2, 1.62): self.box(i, j, y, y + .035, .02, 'Wood', DARK)

    def over(self, i, j, paint):
        """Between the lintel and the beam: plaster, or openwork between rooms."""
        y0, y1 = 2.09, self.high - .13
        if y1 - y0 < .05: return
        t = self.thick * .32
        if self.inner and y1 - y0 < 1:
            self.box(i, j, y0, y1, .015, 'Wood', DARK, skip='bt')
            for k in range(round((j - i) / .08)): self.box(i + k * .08 + .03, i + k * .08 + .05, y0, y1, .045, 'Wood', TIMBER, skip='bt', cut=2)
        else:
            for d in (-1, 1): self.side(i, j, y0, y1, d * t, 'Plaster', paint)
            for k in range(i + 1, j): self.box(k - .035, k + .035, y0, y1, self.thick * .8, 'Wood', DARK)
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
            self.side(a, b, -.3, 1.3, self.out * (t + .012), 'Stone', SLATE)
            o, w, step = self.out * (t + .02), .045, .46
            for d in (-1, 1):
                for k in range(-8, int((b - a) / step) + 9):
                    # The part of each slanting joint that lies on the wall
                    s0, s1 = a + k * step, a + k * step + d * 1.6
                    lo, hi = 0.0, 1.0
                    for edge, sign in ((a, 1), (b, -1)):
                        f0, f1 = (s0 - edge) * sign, (s1 - edge) * sign
                        if f0 < 0 and f1 < 0: lo, hi = 1, 0
                        elif f0 < 0: lo = max(lo, f0 / (f0 - f1))
                        elif f1 < 0: hi = min(hi, f0 / (f0 - f1))
                    if hi - lo > .02:
                        p, q = (self.P(s0 + (s1 - s0) * f, -.3 + 1.6 * f, o) for f in (lo, hi))
                        self.m.bar(p, q, w, .03, 'Plaster', WHITE, up=(0, 0, 1) if self.x else (1, 0, 0), ends=False)
            self.box(a, b, 1.28, 1.36, .05, 'Plaster', WHITE, self.out * (t + .015))


def walls(m, h, paint, within):
    x0, z0, x1, z1, y = h['x'], h['z'], h['x'] + h['wide'], h['z'] + h['deep'], h['floor']
    Wall(m, h, h['south'], True, (x0, y, z0), h['thick'], -1, paint)
    Wall(m, h, h['north'], True, (x0, y, z1), h['thick'], 1, paint)
    Wall(m, h, h['west'], False, (x0, y, z0), h['thick'], -1, paint)
    Wall(m, h, h['east'], False, (x1, y, z0), h['thick'], 1, paint)
    for ax, at_, start, bays in h['inner']:
        Wall(m, h, bays, bool(ax), (x0 + start, y, z0 + at_) if ax else (x0 + at_, y, z0 + start), .1, 0, within, inner=True)


# ---------------------------------------------------------------- floors and ceilings

def boards(m, x0, x1, z0, z1, y, wide=.18, along='x', col=FLOOR, mat='Floor', hole=None, thick=.03):
    """Planks side by side, each a single face with its edges in shadow."""
    a0, a1, b0, b1 = (x0, x1, z0, z1) if along == 'x' else (z0, z1, x0, x1)
    n = max(1, round((b1 - b0) / wide)); w = (b1 - b0) / n
    for i in range(n):
        s = a0
        while s < a1 - .01:
            e = min(a1, s + m.dice.uniform(2.2, 3.8) if s > a0 else s + m.dice.uniform(1, 3.4))
            if a1 - e < .5: e = a1
            lo, hi = b0 + i * w + .004, b0 + (i + 1) * w - .004
            q = [(s + .003, lo), (e - .003, lo), (e - .003, hi), (s + .003, hi)]
            q = [(a, y, b) if along == 'x' else (b, y, a) for a, b in q]
            if not hole or not (hole[0] < sum(p[0] for p in q) / 4 < hole[1] and hole[2] < sum(p[2] for p in q) / 4 < hole[3]):
                m.face(*q, mat, m.jitter(col, .12), (0, 1, 0), along=(1, 0, 0) if along == 'x' else (0, 0, 1))
            s = e
    m.face((x0, y - thick, z0), (x1, y - thick, z0), (x1, y - thick, z1), (x0, y - thick, z1), 'Wood', '#1c130c', (0, 1, 0), cut=30) if not hole else None


def tatami(m, x0, x1, z0, z1, y, hole=None):
    """Mats of one by two, laid like bricks."""
    for z in range(int(round(z1 - z0))):
        x = x0 - (z % 2)
        while x < x1 - .01:
            a, b, c, d = max(x, x0), min(x + 2, x1), z0 + z, z0 + z + 1
            x += 2
            if hole:
                if hole[2] < (c + d) / 2 < hole[3] and hole[0] < (a + b) / 2 < hole[1] + 1: a = max(a, hole[1])
                if b - a < .05: continue
            col = m.jitter(RUSH, .09)
            m.face((a, y, c + .035), (b, y, c + .035), (b, y, d - .035), (a, y, d - .035), 'Tatami', col, (0, 1, 0), along=(0, 0, 1))
            for e in (c, d - .035): m.face((a, y + .001, e), (b, y + .001, e), (b, y + .001, e + .035), (a, y + .001, e + .035), 'Cloth', '#2f3a35', (0, 1, 0))
            for e in (a, b): m.face((e - .004, y + .002, c), (e + .004, y + .002, c), (e + .004, y + .002, d), (e - .004, y + .002, d), 'Cloth', '#3a3a2a', (0, 1, 0))


def ceiling(m, x0, x1, z0, z1, y, hole=None):
    n = max(1, round((z1 - z0) / .45)); w = (z1 - z0) / n
    for i in range(n):
        for a, b in ([(x0, x1)] if not hole or not hole[2] < z0 + (i + .5) * w < hole[3] else [(hole[1], x1)]):
            m.face((a, y, z0 + i * w), (b, y, z0 + i * w), (b, y, z0 + (i + 1) * w), (a, y, z0 + (i + 1) * w), 'Wood', m.jitter(BOARD, .08), (0, -1, 0), along=(1, 0, 0))
    k = max(1, round((x1 - x0) / .9))
    for i in range(1, k):
        x = x0 + (x1 - x0) * i / k
        for a, b in ([(z0, z1)] if not hole or not hole[0] < x < hole[1] else [(z0, hole[2]), (hole[3], z1)]): m.block((x - .02, y - .035, a), (x + .02, y, b), 'Wood', TIMBER, skip='t')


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
            for k in range(round(l / .4)): m.rock(g(.2 + k * .4 + m.dice.uniform(-.04, .04), .02, .02), m.dice.uniform(.15, .22), squash=.7)
            m.bar(g(-.02, .3, .02), g(l + .02, .3, .02), .1, .16, col=DARK, up=(0, 1, 0))
    top = y - .06
    def deck(a0, a1, b0, b1, along):
        boards(m, a0, a1, b0, b1, top, .15, along, BOARD, 'Wood')
    if s: deck(x0 - w, x1 + e, z0 - s, z0 - t, 'x')
    if n: deck(x0 - w, x1 + e, z1 + t, z1 + n, 'x')
    if w: deck(x0 - w, x0 - t, z0 - t, z1 + t, 'z')
    if e: deck(x1 + t, x1 + e, z0 - t, z1 + t, 'z')
    X0, X1, Z0, Z1 = x0 - w, x1 + e, z0 - s, z1 + n
    for on, p, q in ((s, (X0, Z0), (X1, Z0)), (n, (X0, Z1), (X1, Z1)), (w, (X0, Z0), (X0, Z1)), (e, (X1, Z0), (X1, Z1))):
        if not on: continue
        m.bar((p[0], top - .075, p[1]), (q[0], top - .075, q[1]), .07, .15, col=TIMBER, much=.04)
        k = max(1, round(math.dist(p, q) / 1.9))
        mx, mz = (X0 + X1) / 2, (Z0 + Z1) / 2
        for i in range(k + 1):
            x, z = p[0] + (q[0] - p[0]) * i / k, p[1] + (q[1] - p[1]) * i / k
            x, z = x + math.copysign(.12, mx - x), z + math.copysign(.12, mz - z)
            m.block((x - .05, .06, z - .05), (x + .05, top - .1, z + .05), 'Wood', TIMBER, skip='bt'); m.rock((x, .02, z), .15, squash=.5)


# ---------------------------------------------------------------- roofs

def vec(*p): return Vector(p)


def tiled(m, a, b, c, d, thick=.22, rafters=.45, lofty=False, eave=0.0, straw=False, ribs=True):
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
    # The slope itself, in strips from the eave up, so that its tiles line up with the ribs
    strips = max(1, round(wide / 1.2)); rows = max(1, round(deep / 1.2))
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
    m.face(*(p + down * .55 for p in (a, b, c, d)), 'Wood', BOARD, -n, along=up)
    if rafters:
        for i in range(int(wide / rafters) + 1):
            s = min(wide - .05, max(.05, i * rafters))
            t1 = hi(s) if lofty else min(hi(s), eave / deep)
            if t1 * deep < .15: continue
            p, q = T(s, .06 / deep) + down * .75, T(s, t1) + down * .75
            m.bar(p, q, .06, .08, col=TIMBER, up=n, ends=True)
    if straw or not ribs: return
    # Ribs of round tiles, each lapping over the one below
    for i in range(int(round(wide / .3)) + 1):
        s = min(wide - .06, max(.06, i * wide / round(wide / .3)))
        l = hi(s) * deep
        if l < .12: continue
        k = max(1, round(l / .6))
        tint = m.jitter(SLATE, .1)
        pts, fs, uv = [], [], []
        for j in range(k):
            t0, t1 = l * j / k / deep, l * (j + 1) / k / deep
            g = len(pts)
            for t, o in ((t0, .016), (t1, 0)):
                for x, y in ((-.075, -.01), (-.045, .04), (.045, .04), (.075, -.01)): pts.append(U(*T(s + x, t, y + o)))
            for x in range(3):
                q = [g + x, g + x + 1, g + x + 5, g + x + 4]
                if (pts[q[1]] - pts[q[0]]).cross(pts[q[2]] - pts[q[0]]).dot(U(*n)) < 0: q.reverse()
                fs.append(q); uv += [((pts[v].x + pts[v].y) / 1.2, pts[v].z / 1.2) for v in q]
            if j or True:
                q = [g, g + 1, g + 2, g + 3]
                if (pts[q[1]] - pts[q[0]]).cross(pts[q[2]] - pts[q[0]]).dot(U(*-up)) < 0: q.reverse()
                fs.append(q); uv += [(.1, .1), (.12, .1), (.12, .12), (.1, .12)]
        m.raw(pts, fs, uv, 'Tile', tint)
        # The round end over the eave
        c0 = T(s, 0, .0)
        m.pole(c0 - up * .035, c0 + up * .03, .068, seg=7, mat='Tile', col=SLATE, smooth=False)


def ridge(m, a, b, wide=.3, high=.16, ends=True):
    a, b = Vector(a), Vector(b)
    d = (b - a).normalized()
    u = Vector((0, 1, 0)); u = (u - d * u.dot(d)).normalized()
    m.bar(a + u * (high * .3), b + u * (high * .3), wide, high, 'Tile', SLATE)
    m.bar(a + u * (high * .85), b + u * (high * .85), wide * .8, high * .25, 'Tile', '#4c525c')
    m.pole(a + u * high, b + u * high, wide * .27, seg=8, mat='Tile', col=SLATE)
    if ends:
        for p, o in ((a, -d), (b, d)):
            q = p + o * .04
            m.bar(q - o * .05 + u * -.02, q + o * .07 + u * -.02, wide * 1.35, high * 2.2, 'Tile', '#4c525c', up=u)
            m.pole(q + o * .05 + u * high * .6, q + o * .1 + u * high * .6, wide * .36, seg=9, mat='Tile', col=SLATE, smooth=False)


def roof(m, h):
    ev, pitch = h['eave'], h['pitch']
    top = h['floor'] + h['high']
    x0, z0, x1, z1 = h['x'] - ev, h['z'] - ev, h['x'] + h['wide'] + ev, h['z'] + h['deep'] + ev
    y = top + .22 - ev * pitch
    out = ev / math.cos(math.atan(pitch))
    if h['roof'] == 'Skirt':
        run = ev + h['inset']; t = y + run * pitch
        a, b, c, d = (x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1)
        e, f, g, i = (x0 + run, t, z0 + run), (x1 - run, t, z0 + run), (x1 - run, t, z1 - run), (x0 + run, t, z1 - run)
        for q in ((a, b, f, e), (b, c, g, f), (c, d, i, g), (d, a, e, i)): tiled(m, *q, eave=out)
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
        tiled(m, P(-along, s * half, y), P(along, s * half, y), r1, r0, eave=out, lofty=h['lofty'])
        if inn: tiled(m, P(s * along, -half, y), P(s * along, half, y), *([r0] * 2 if s < 0 else [r1] * 2), eave=out)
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
            for v in [k * 1.0 for k in range(-int(w), int(w) + 1)]:
                hy = top + (w - abs(v)) * (pk - top) / w
                if hy - top > .25: m.bar(P(u, v, top), P(u, v, hy), .1, h['thick'] + .03, col=DARK, up=n)
            for k in range(1, int((pk - top) / .8) + 1):
                v = w * (1 - k * .8 / (pk - top))
                if v > .3: m.bar(P(u, -v, top + k * .8), P(u, v, top + k * .8), h['thick'] + .06, .12, col=DARK)
            # Barge boards and the hanging ornament under the peak
            e = P(s * (along - .04), 0, 0)
            for d in (-1, 1): m.bar(P(s * (along - .03), d * half, y - .14), P(s * (along - .03), 0, peak - .14), .05, .22, col=DARK)
            m.bar(P(s * (along + .01), 0, peak - .1), P(s * (along + .01), 0, peak - .55), .26, .05, col=DARK, up=n)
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
    n = 14
    for i in range(n):
        a, b = i * 2 * math.pi / n, (i + 1) * 2 * math.pi / n
        prof = [(.86, 0), (.97, .3), (1, .5), (.97, .75), (.88, 1)]
        for (p, y0), (q, y1) in zip(prof, prof[1:]):
            m.face((math.sin(a) * r * p, y0 * h, math.cos(a) * r * p), (math.sin(b) * r * p, y0 * h, math.cos(b) * r * p), (math.sin(b) * r * q, y1 * h, math.cos(b) * r * q), (math.sin(a) * r * q, y1 * h, math.cos(a) * r * q),
                   'Wood', m.jitter(BOARD, .1) if y0 == 0 else BOARD, (math.sin((a + b) / 2), 0, math.cos((a + b) / 2)), along=(0, 1, 0))
    for y, k in ((.14, .935), (.5, 1.01), (.86, .945)): m.ring(U(0, y * h, 0), r * k, .014, 'Straw', ROPE, seg=16, sides=5, alpha=1)
    m.pole((0, h * .9, 0), (0, h * .94, 0), r * .86, seg=14, mat='Wood', col=TIMBER, smooth=False)


def crate(m, w, h, d):
    for i in range(5):
        y0, y1 = h * i / 5 + .006, h * (i + 1) / 5 - .006
        m.block((-w / 2 + .02, y0, -d / 2 + .02), (w / 2 - .02, y1, d / 2 - .02), 'Wood', BOARD, skip='' if i == 4 else 'bt', much=.12)
    for a in (-1, 1):
        for b in (-1, 1): m.block((a * w / 2 - (.09 if a > 0 else 0), 0, b * d / 2 - (.09 if b > 0 else 0)), (a * w / 2 + (.09 if a < 0 else 0), h, b * d / 2 + (.09 if b < 0 else 0)), 'Wood', TIMBER)
    for a in (-1, 1): m.block((-w / 2, h - .03, a * d * .32 - .05), (w / 2, h, a * d * .32 + .05), 'Wood', TIMBER)


def table(m, w, h, d):
    m.block((-w / 2, h - .045, -d / 2), (w / 2, h, d / 2), 'Floor', '#5a2f22')
    for a in (-1, 1):
        for b in (-1, 1): m.block((a * (w / 2 - .1) - .03, 0, b * (d / 2 - .08) - .03), (a * (w / 2 - .1) + .03, h - .045, b * (d / 2 - .08) + .03), 'Wood', DARK, skip='bt')
    m.block((-w / 2 + .08, h - .11, -d / 2 + .06), (w / 2 - .08, h - .045, d / 2 - .06), 'Wood', DARK, skip='t')
    # Tea for two
    m.lathe([(.03, 0), (.075, .02), (.085, .06), (.06, .1), (.02, .115)], 'Paint', '#3c5a55', U(.05, h, 0), seg=14, alpha=1)
    m.tube([U(.12, h + .06, 0), U(.17, h + .09, 0), U(.19, h + .115, 0)], [.014, .01, .008], 'Paint', '#3c5a55', seg=6, alpha=1)
    for x, z in ((-.3, .12), (.34, -.2)): m.lathe([(.022, 0), (.036, .045), (.034, .05), (.03, .045)], 'Paint', '#cfd3c6', U(x, h, z), seg=10, alpha=1)


def stove(m, w, h, d):
    """Kamado: clay, with two pots in it."""
    m.block((-w / 2, 0, -d / 2), (w / 2, h - .06, d / 2), 'Plaster', '#b8a386', skip='b')
    m.block((-w / 2 - .03, h - .06, -d / 2 - .03), (w / 2 + .03, h, d / 2 + .03), 'Plaster', '#8d7a62')
    for b in (-1, 1):
        z = b * d * .24
        m.pole((0, h, z), (0, h + .04, z), .27, seg=16, mat='Iron', col=IRON, smooth=False)
        m.lathe([(.25, 0), (.27, .06), (.24, .1), (.2, .12), (.06, .15), (.05, .18), (.0, .19)], 'Wood', BOARD, U(0, h + .03, z), seg=16, alpha=1)
        m.block((w / 2 - .02, .1, z - .17), (w / 2 + .005, .4, z + .17), 'Iron', '#17120f')
        for i in range(3): m.pole((w / 2 - .1, .12, z - .1 + i * .09), (w / 2 + .12, .13, z - .1 + i * .1), .03, seg=5, col=DARK)


def bed(m, w, h, d):
    m.box(U(0, h * .3, 0), (w, d, h * .6), 'Cloth', '#c9c2b0', bevel=.04, alpha=1)
    m.box(U(0, h * .62, -d * .12), (w * .98, d * .74, h * .55), 'Cloth', '#33486b', bevel=.045, alpha=1)
    m.box(U(0, h * .92, d * .2), (w * .98, .3, .05), 'Cloth', '#d8d2c2', bevel=.02, alpha=1)
    m.box(U(0, h * .85, d * .41), (.44, .2, .12), 'Cloth', '#8a3b34', bevel=.045, alpha=1)


def shelf(m, w, h, d):
    for x in (-w / 2 + .02, w / 2 - .02): m.block((x - .02, 0, -d / 2), (x + .02, h, d / 2), 'Wood', TIMBER)
    m.block((-w / 2, 0, -d / 2), (w / 2, h, -d / 2 + .02), 'Wood', DARK)
    r = m.dice
    for i in range(4):
        y = h * (i + .06) / 3.6 if i < 3 else h - .03
        m.block((-w / 2 + .02, y, -d / 2), (w / 2 - .02, y + .03, d / 2), 'Wood', TIMBER)
        x = -w / 2 + .16
        while i < 3 and x < w / 2 - .14:
            s = r.uniform(.06, .1); hh = r.uniform(.12, .3)
            col = ['#5b6e63', '#8c7a5a', '#3f4654', '#a89a80', '#7a4a38'][r.integers(5)]
            m.lathe([(s * .6, 0), (s, hh * .35), (s * .95, hh * .65), (s * .5, hh * .9), (s * .55, hh)], 'Paint', col, U(x, y + .03, r.uniform(-.06, .08)), seg=10, alpha=1)
            x += s * 2 + r.uniform(.03, .14)


def screen(m, w, h, d):
    """Byobu: folding, painted with a branch."""
    n = 4; t = w / n
    for i in range(n):
        x0, x1 = -w / 2 + i * t, -w / 2 + (i + 1) * t
        z0, z1 = (-.1, .1) if i % 2 else (.1, -.1)
        m.bar((x0, h / 2, z0), (x1, h / 2, z1), .02, h, 'Paint', '#b48a45', much=0)
        for y in (.02, h - .02): m.bar((x0, y, z0), (x1, y, z1), .035, .04, col='#2c1a14', much=0)
        for x, z in ((x0, z0), (x1, z1)): m.block((x - .015, 0, z - .015), (x + .015, h, z + .015), 'Wood', '#2c1a14')
    r = m.dice
    for s in (-1, 1):
        for i in range(26):
            x = r.uniform(-w * .45, w * .45); y = h * (.35 + .28 * math.sin(x * 2.2) + r.uniform(-.1, .22))
            k = int((x + w / 2) / t); f = (x + w / 2) / t - k
            z = ((-.1 + .2 * f) if k % 2 else (.1 - .2 * f)) + s * .014
            m.box(U(x, y, z), (.05, .006, .035), 'Paint', ['#e8dfd0', '#c86a62', '#3f5a3a'][r.integers(3)], alpha=1, rot=(0, r.uniform(0, 90), 0), smooth=1)


def rack(m, w, h, d):
    for x in (-w / 2 + .05, w / 2 - .05):
        m.block((x - .04, 0, -.04), (x + .04, h, .04), 'Wood', DARK); m.block((x - .05, 0, -d / 2), (x + .05, .07, d / 2), 'Wood', DARK)
    for y in (h * .35, h * .62, h * .9): m.block((-w / 2, y - .03, -.03), (w / 2, y + .03, .03), 'Wood', TIMBER)
    for i, y in enumerate((h * .42, h * .69, h * .97)):
        for z in (.07,):
            if i == 1: m.pole((-w * .46, y, z), (w * .46, y, z), .018, seg=7, col=BOARD)
            else:
                m.pole((-w * .36, y, z), (w * .12, y + .03, z), .02, seg=7, mat='Paint', col='#1d1a22'); m.pole((w * .13, y + .03, z), (w * .34, y + .055, z), .019, seg=7, mat='Cloth', col='#6e2c2c')


def dummy(m, w, h, d):
    m.pole((0, 0, 0), (0, h * .62, 0), .06, seg=8); m.block((-.35, 0, -.05), (.35, .05, .05), 'Wood', DARK); m.block((-.05, 0, -.35), (.05, .05, .35), 'Wood', DARK)
    m.pole((0, h * .36, 0), (0, h * .8, 0), .17, .19, seg=12, mat='Straw', col=STRAW)
    m.pole((-.42, h * .72, 0), (.42, h * .72, 0), .055, seg=8, mat='Straw', col=STRAW)
    m.ball(U(0, h * .92, 0), (.12, .12, .14), 'Straw', STRAW, seg=12, alpha=1)
    for y in (.42, .56, .7, .78): m.ring(U(0, h * y, 0), .185, .014, 'Cloth', ROPE, seg=14, sides=5, alpha=1)


def drum(m, w, h, d):
    y, r = h * .62, w * .47
    m.lathe([(r * .86, -.34), (r, -.12), (r, .12), (r * .86, .34)], 'Floor', '#7a2f22', U(0, y, 0), seg=24, rot=(90, 0, 0), alpha=1)
    for s in (-1, 1):
        m.pole((0, y, s * .335), (0, y, s * .35), r * .87, seg=24, mat='Paint', col='#d9cba6', smooth=False)
        m.pole((0, y, s * .345), (0, y, s * .356), r * .3, seg=16, mat='Paint', col='#2a2320', smooth=False)
        for i in range(16):
            a = i * math.pi / 8
            m.ball(U(math.cos(a) * r * .88, y + math.sin(a) * r * .88, s * .325), .016, 'Iron', IRON, seg=6, alpha=1)
    for z in (-.24, .24):
        m.block((-w / 2, 0, z - .05), (w / 2, .09, z + .05), 'Wood', DARK)
        for x in (-.32, .32): m.bar((x * 1.25, .05, z), (x * .62, y - r * .7, z), .08, .08, col=DARK, up=(0, 0, 1))
    m.block((-.05, .02, -.28), (.05, .1, .28), 'Wood', DARK)


def sacks(m, w, h, d):
    for i, (x, y, z, a) in enumerate(((-.42, .22, 0, 0), (.12, .22, .06, 8), (.58, .22, -.05, -6), (-.14, .58, 0, 4), (.36, .58, .02, -5))):
        m.stand_in = None
        m.lathe([(.05, -.42), (.2, -.36), (.23, -.15), (.23, .15), (.2, .36), (.05, .42)], 'Straw', m.jitter(STRAW, .1), U(x, y, z), seg=12, rot=(90, 0, a), alpha=1)
        for k in (-.2, 0, .2): m.ring(U(x, y, z + k), .232, .012, 'Cloth', ROPE, seg=14, sides=4, rot=(90, 0, 0), alpha=1)


def loft(m, w, h, d):
    boards(m, -w / 2, w / 2, -d / 2, d / 2, h, .2, 'x', BOARD, 'Wood')
    m.face((-w / 2, 0, -d / 2), (w / 2, 0, -d / 2), (w / 2, 0, d / 2), (-w / 2, 0, d / 2), 'Wood', BOARD, (0, -1, 0))
    m.block((-w / 2, -.05, d / 2 - .06), (w / 2, h, d / 2 + .06), 'Wood', DARK)
    for i in range(7): m.block((-w / 2 + .2 + i * .86 - .05, -.12, -d / 2), (-w / 2 + .2 + i * .86 + .05, 0, d / 2), 'Wood', TIMBER)


def stairs(m, w, h, d):
    n = 14
    for i in range(n):
        y, z = h * (i + 1) / n, -d / 2 + d * i / n
        m.block((-w / 2, y - .035, z - .02), (w / 2, y, z + d / n), 'Floor', FLOOR, much=.06)
        m.block((-w / 2 + .03, max(0, y - h / n), z + .02), (w / 2 - .03, y - .035, z + .035), 'Wood', DARK, skip='bt')
    # Drawers underneath
    for i in range(0, n, 2):
        z0, z1, top = -d / 2 + d * i / n, -d / 2 + d * (i + 2) / n, h * (i + 1) / n - .04
        k = max(1, int(top / .42))
        for s in (-1, 1):
            m.face((s * (w / 2 - .02), 0, z0), (s * (w / 2 - .02), 0, z1), (s * (w / 2 - .02), top, z1), (s * (w / 2 - .02), top, z0), 'Wood', DARK, (s, 0, 0), along=(0, 0, 1))
            for j in range(k):
                y0, y1 = top * j / k + .02, top * (j + 1) / k - .02
                if y1 - y0 < .08: continue
                m.block((min(s * (w / 2 - .025), s * w / 2), y0, z0 + .02), (max(s * (w / 2 - .025), s * w / 2), y1, z1 - .02), 'Wood', TIMBER, much=.08)
                m.block((min(s * w / 2, s * (w / 2 + .02)), (y0 + y1) / 2 - .012, (z0 + z1) / 2 - .06), (max(s * w / 2, s * (w / 2 + .02)), (y0 + y1) / 2 + .012, (z0 + z1) / 2 + .06), 'Iron', IRON)


def rail(m, w, h, d):
    m.block((-w / 2, h - .06, -.04), (w / 2, h, .04), 'Wood', DARK); m.block((-w / 2, .3, -.02), (w / 2, .35, .02), 'Wood', TIMBER)
    for i in range(round(w / .55) + 1): m.block((-w / 2 + i * w / round(w / .55) - .03, 0, -.03), (-w / 2 + i * w / round(w / .55) + .03, h - .06, .03), 'Wood', DARK, skip='bt')


def well(m, w, h, d):
    r = w / 2
    for row in range(4):
        for i in range(11):
            a = (i + row * .5) * 2 * math.pi / 11
            m.box(U(math.sin(a) * r * .88, h * (row + .5) / 4, math.cos(a) * r * .88), (.4, .22, h / 4 - .012), 'Stone', m.jitter(STONE, .16), bevel=.03, seg=1, rot=(0, 0, -math.degrees(a)), alpha=1)
    m.pole((0, .1, 0), (0, .16, 0), r * .8, seg=14, mat='Paint', col='#0c1014', smooth=False)
    for s in (-1, 1): m.block((s * r * .98 - .06, 0, -.06), (s * r * .98 + .06, 2.3, .06), 'Wood', TIMBER)
    m.bar((-r * 1.1, 2.2, 0), (r * 1.1, 2.2, 0), .1, .12)
    for s in (-1, 1): m.bar((-r * 1.25, 2.32, s * .33), (r * 1.25, 2.32, s * .33), .75, .06, 'Straw', STRAW, up=(0, 1, s * .75))
    m.lathe([(.1, -.02), (.14, 0), (.14, .05), (.1, .07)], 'Wood', TIMBER, U(0, 2.0, 0), seg=12, rot=(0, 90, 0), alpha=1)
    m.tube([U(0, 2.0, .13), U(0, 1.1, .12)], .012, 'Straw', ROPE, seg=5, alpha=1)
    m.lathe([(.11, 0), (.14, .22), (.125, .22), (.1, .03)], 'Wood', BOARD, U(0, .86, .12), seg=12, alpha=1)


def cart(m, w, h, d):
    boards(m, -w / 2 + .12, w / 2 - .12, -d / 2, d / 2, h, .16, 'z', BOARD, 'Wood')
    for s in (-1, 1):
        m.block((s * (w / 2 - .14) - .05, h - .12, -d / 2 - .1), (s * (w / 2 - .14) + .05, h + .01, d / 2 + .9), 'Wood', TIMBER)
        m.ring(U(s * (w / 2 - .03), h * .56, -.1), h * .52, .035, 'Wood', DARK, seg=22, sides=6, rot=(0, 90, 0), alpha=1)
        m.pole((s * (w / 2 - .09), h * .56, -.1), (s * (w / 2 + .04), h * .56, -.1), .09, seg=10, col=DARK, smooth=False)
        for i in range(8):
            a = i * math.pi / 4
            m.bar((s * (w / 2 - .03), h * .56, -.1), (s * (w / 2 - .03), h * .56 + math.sin(a) * h * .5, -.1 + math.cos(a) * h * .5), .045, .035, up=(1, 0, 0), ends=False)
    m.block((-w / 2, h * .53, -.14), (w / 2, h * .6, -.06), 'Wood', DARK)
    m.block((-w / 2 + .1, h - .1, d / 2 + .78), (w / 2 - .1, h - .02, d / 2 + .86), 'Wood', DARK)
    for i in range(3): m.lathe([(.05, -.4), (.18, -.34), (.2, 0), (.18, .34), (.05, .4)], 'Straw', m.jitter(STRAW, .1), U((-.32, .3, 0)[i], h + (.19, .19, .5)[i], (-.5, -.45, -.48)[i]), seg=11, rot=(90, 0, 4 * i), alpha=1)


def stall(m, w, h, d):
    m.block((-w / 2, h - .06, -d / 2), (w / 2, h, d / 2), 'Wood', BOARD)
    for i in range(12): m.block((-w / 2 + i * .2 + .01, 0, d / 2 - .04), (-w / 2 + (i + 1) * .2 - .01, h - .06, d / 2 - .01), 'Wood', BOARD, much=.14)
    for s in (-1, 1): m.block((s * w / 2 - .03, 0, -d / 2), (s * w / 2 + .03, h - .06, d / 2), 'Wood', TIMBER)
    for s in (-1, 1): m.pole((s * 1.25, 0, -.75), (s * 1.25, 2.9, -.75), .05, col=BAMBOO, mat='Paint'); m.pole((s * 1.25, 1.9, -.7), (s * 1.25, 2.68, .85), .03, col=BAMBOO, mat='Paint')
    tiled(m, (-1.4, 2.7, .95), (1.4, 2.7, .95), (1.4, 2.95, -.75), (-1.4, 2.95, -.75), .1, .5, True, straw=True)
    # A striped cloth over the front, and what is for sale
    for i in range(7):
        x0, x1 = -1.35 + i * 2.7 / 7, -1.35 + (i + 1) * 2.7 / 7
        for z in (.955, .965): m.face((x0 + .01, 2.3, z), (x1 - .01, 2.3, z), (x1 - .01, 2.64, z), (x0 + .01, 2.64, z), 'Cloth', ['#8f2f2b', '#d6ccb6'][i % 2], (0, 0, 1 if z > .96 else -1), along=(0, 1, 0))
    r = m.dice
    for x in (-.8, -.1, .65):
        m.lathe([(.2, 0), (.27, .07), (.25, .07), (.19, .02)], 'Straw', STRAW, U(x, h, .05), seg=14, alpha=1)
        c = ['#c9702a', '#5e7a3a', '#b9b09a'][int((x + .8) / .7)]
        for i in range(9): m.ball(U(x + r.uniform(-.14, .14), h + .07 + r.uniform(0, .05), .05 + r.uniform(-.14, .14)), .055, 'Paint', m.jitter(c, .1), seg=8, alpha=1)


def hay(m, w, h, d):
    n = 9
    for i in range(n):
        a = i * 6.28 / n + .2
        x, z = math.cos(a) * w * .25, math.sin(a) * d * .22
        m.lathe([(.5 * w * .45, 0), (.45 * w * .5, h * .35), (.3 * w * .5, h * .75), (.06, h * (1.0 - .06 * (i % 3)))], 'Straw', m.jitter(STRAW, .12), U(x, 0, z), seg=10, smooth=60, alpha=1, wave=lambda g, t: 1 + .1 * math.sin(g * 3 + i))
    r = m.dice
    for i in range(90):
        a, k = r.uniform(0, 6.28), r.uniform(.5, 1.1)
        p = (math.cos(a) * w * .5 * k, h * max(0, 1 - k) * .9 + .02, math.sin(a) * d * .5 * k)
        m.bar(p, (p[0] + r.uniform(-.2, .2), p[1] + r.uniform(0, .12), p[2] + r.uniform(-.2, .2)), .012, .005, 'Straw', STRAW, ends=False)


def logs(m, w, h, d):
    r = .11
    rows = int(h / (r * 1.8))
    for j in range(rows):
        n = int(w / (2 * r)) - j % 2
        for i in range(n):
            x, y = -w / 2 + r * (1 + j % 2) + i * 2 * r, r + j * r * 1.75
            m.pole((x, y, -d / 2 + m.dice.uniform(0, .06)), (x, y, d / 2 - m.dice.uniform(0, .06)), r * m.dice.uniform(.86, 1.0), seg=7, col=DARK, caps=False, cut=2)
            for s in (-1, 1): m.pole((x, y, s * (d / 2 - .07)), (x, y, s * (d / 2 - .06)), r * .9, seg=7, col='#b08d5c', cut=2)
    for s in (-1, 1): m.block((s * (w / 2 + .03) - .04, 0, -.05), (s * (w / 2 + .03) + .04, h + .1, .05), 'Wood', TIMBER)


def toro(m, w, h, d):
    """A stone lantern. Its light burns behind the four openings."""
    m.pole((0, 0, 0), (0, .16, 0), .25, .22, 6, 'Stone', STONE, smooth=False); m.pole((0, .16, 0), (0, .72, 0), .1, .085, 8, 'Stone', STONE, smooth=False)
    m.pole((0, .72, 0), (0, .86, 0), .1, .23, 6, 'Stone', STONE, smooth=False); m.pole((0, .86, 0), (0, .92, 0), .24, .24, 6, 'Stone', STONE, smooth=False)
    for i in range(4):
        a = (i + .5) * math.pi / 2
        m.pole((math.sin(a) * .16, .92, math.cos(a) * .16), (math.sin(a) * .16, 1.2, math.cos(a) * .16), .045, seg=5, mat='Stone', col=STONE, smooth=False)
    m.pole((0, 1.2, 0), (0, 1.25, 0), .2, .31, 6, 'Stone', STONE, smooth=False); m.pole((0, 1.25, 0), (0, 1.42, 0), .32, .09, 6, 'Stone', MOSS, smooth=False)
    m.ball(U(0, 1.47, 0), (.065, .065, .08), 'Stone', STONE, seg=8, alpha=1)


def fence(m, w, h, d):
    tall = h > 2.2
    y = h - .2
    for s in (-1, 1):
        m.face((-w / 2, .35 if tall else 0, s * .16), (w / 2, .35 if tall else 0, s * .16), (w / 2, y, s * .15), (-w / 2, y, s * .15), 'Plaster', PLASTER if tall else OCHRE, (0, 0, s), along=(0, 1, 0))
        if tall:
            for i in range(3): m.block((-w / 2, .9 + i * .42, s * .16 - .006), (w / 2, .93 + i * .42, s * .16 + .006), 'Plaster', '#efeadb', cut=2.4)
            x = -w / 2
            while x < w / 2 - .1:
                l = min(m.dice.uniform(.35, .7), w / 2 - x)
                m.box(U(x + l / 2, .17, s * .15), (l - .015, .12, .36), 'Stone', m.jitter(STONE, .15), bevel=.03, seg=1, alpha=1); x += l
    for s in (-1, 1):  # its ends
        m.face((s * w / 2, 0, -.16), (s * w / 2, 0, .16), (s * w / 2, y, .15), (s * w / 2, y, -.15), 'Plaster', PLASTER if tall else OCHRE, (s, 0, 0))
        tiled(m, (-w / 2, y, s * .3), (w / 2, y, s * .3), (w / 2, h, 0), (-w / 2, h, 0), .06, 0)
    ridge(m, (-w / 2, h - .06, 0), (w / 2, h - .06, 0), .17, .07, False)


def gate(m, w, h, d):
    for s in (-1, 1):
        m.block((s * 2.6 - .18, 0, -.18), (s * 2.6 + .18, 3.2, .18), 'Wood', TIMBER); m.block((s * 2.6 - .24, 0, -.24), (s * 2.6 + .24, .22, .24), 'Stone', STONE)
        for z in (-.75, .75): m.block((s * 2.6 - .08, 0, z - .08), (s * 2.6 + .08, 2.6, z + .08), 'Wood', TIMBER); m.bar((s * 2.6, 2.3, 0), (s * 2.6, 2.3, z * 1.1), .1, .12)
        tiled(m, (-3.3, 3.3, s * 1.1), (3.3, 3.3, s * 1.1), (3.3, 3.85, 0), (-3.3, 3.85, 0), .2, .4, True)
        # The leaves, barred and studded
        for i in range(8): m.block((min(s * i * .305, s * (i + 1) * .305) + .008, .06, -.06), (max(s * i * .305, s * (i + 1) * .305) - .008, 2.72, .06), 'Wood', BOARD, much=.1)
        for z in (-1, 1):
            for y in (.5, 1.4, 2.3):
                m.block((min(0, s * 2.42) + .02, y - .07, z * .06 - .025), (max(0, s * 2.42) - .02, y + .07, z * .06 + .025), 'Iron', IRON)
                for i in range(6): m.ball(U(s * (.25 + i * .4), y, z * .09), .03, 'Iron', IRON, seg=7, alpha=1)
    m.block((-3.0, 2.75, -.12), (3.0, 3.05, .12), 'Wood', DARK); m.block((-3.2, 3.1, -.09), (3.2, 3.3, .09), 'Wood', TIMBER)
    ridge(m, (-3.3, 3.8, 0), (3.3, 3.8, 0), .26, .13)


def shrine(m, w, h, d):
    m.block((-w / 2, 0, -d / 2), (w / 2, .3, d / 2), 'Wood', TIMBER)
    for a in (-1, 1):
        for b in (-1, 1): m.pole((a * w * .44, .3, b * d * .42), (a * w * .44, h, b * d * .42), .08, seg=10, col=RED, mat='Paint')
    m.block((-w * .4, .3, -d * .4), (w * .4, h, d * .28), 'Wood', BOARD, skip='bt')
    for s in (-1, 1):
        for i in range(8): m.block((s * w * .19 - w * .17 + i * .05, .4, d * .28), (s * w * .19 - w * .17 + i * .05 + .02, h - .3, d * .28 + .03), 'Wood', DARK)
        m.block((s * w * .19 - w * .18, .9, d * .28), (s * w * .19 + w * .18, .95, d * .28 + .035), 'Wood', DARK)
    m.block((-w * .5, h - .16, -d * .46), (w * .5, h, d * .46), 'Paint', RED)
    m.tube([U(-w * .44, h - .3, d * .46), U(-w * .2, h - .48, d * .48), U(0, h - .34, d * .48), U(w * .2, h - .48, d * .48), U(w * .44, h - .3, d * .46)], [.03, .07, .05, .07, .03], 'Straw', STRAW, seg=8, smooth_path=4, alpha=1)
    for x in (-.45, 0, .45):
        for k in range(3): m.face((x + .05 * (k % 2), h - .62 - k * .12, d * .49), (x + .1 + .05 * (k % 2), h - .62 - k * .12, d * .49), (x + .12 + .05 * (k % 2), h - .5 - k * .12, d * .49), (x + .02 + .05 * (k % 2), h - .5 - k * .12, d * .49), 'Leaf', '#e8e4d8', (0, 0, 1))
    m.block((-.5, 0, d * .5 + .1), (.5, .34, d * .5 + .45), 'Wood', DARK)


def torii(m, w, h, d):
    for s in (-1, 1): m.pole((s * 1.33, 0, 0), (s * 1.22, h - .25, 0), .14, .12, 12, 'Paint', RED); m.pole((s * 1.33, 0, 0), (s * 1.32, .3, 0), .19, .18, 12, 'Paint', '#26211f', smooth=False)
    n = 8
    for i in range(n):
        x0, x1 = -1.95 + 3.9 * i / n, -1.95 + 3.9 * (i + 1) / n
        f = lambda x: .1 * (abs(x) / 1.95) ** 3
        m.bar((x0, h - .19 + f(x0), 0), (x1, h - .19 + f(x1), 0), .24, .16, 'Paint', RED, ends=i in (0, n - 1), much=0); m.bar((x0, h - .055 + f(x0), 0), (x1, h - .055 + f(x1), 0), .3, .1, 'Paint', '#26211f', ends=i in (0, n - 1), much=0)
    m.block((-1.6, h - .85, -.07), (1.6, h - .65, .07), 'Paint', RED); m.block((-.14, h - .65, -.05), (.14, h - .27, .05), 'Paint', RED)


def tower(m, w, h, d):
    y = 5.4
    for a in (-1, 1):
        for b in (-1, 1): m.pole((a * 1.12, 0, b * 1.12), (a * 1.02, 7.3, b * 1.02), .11, .09, 8)
    for lo, hi in ((.5, 2.6), (2.7, 5.0)):
        for s in (-1, 1):
            m.bar((-1.1, lo, s * 1.08), (1.1, hi, s * 1.08), .06, .1); m.bar((1.1, lo, s * 1.1), (-1.1, hi, s * 1.1), .06, .1)
            m.bar((s * 1.08, lo, -1.1), (s * 1.08, hi, 1.1), .06, .1)
    for yy in (2.65, 5.15):
        for s in (-1, 1): m.bar((-1.25, yy, s * 1.1), (1.25, yy, s * 1.1), .1, .14); m.bar((s * 1.1, yy, -1.25), (s * 1.1, yy, 1.25), .1, .14)
    boards(m, -1.3, 1.3, -1.3, 1.3, y, .2, 'x', BOARD, 'Wood', thick=.1)
    m.block((-1.3, y - .16, -1.3), (1.3, y - .04, 1.3), 'Wood', TIMBER)
    for s in (-1, 1):
        m.block((s * 1.2 - .04, y + .68, -1.25), (s * 1.2 + .04, y + .75, 1.25), 'Wood', DARK)
        for i in range(9): m.block((s * 1.2 - .02, y, -1.2 + i * .29), (s * 1.2 + .02, y + .68, -1.1 + i * .29), 'Wood', BOARD, much=.1)
        tiled(m, (-1.7, 7.2, s * 1.7), (1.7, 7.2, s * 1.7), (1.7, 8.0, 0), (-1.7, 8.0, 0), .15, .5, True, straw=True)
    m.pole((-1.75, 8.0, 0), (1.75, 8.0, 0), .1, mat='Straw', col=STRAW)
    # The fire bell, and the ladder up
    m.lathe([(.2, -.34), (.19, -.3), (.17, -.05), (.12, .06), (.03, .1)], 'Iron', '#6f6a45', U(.55, 7.1, .55), seg=16, alpha=1); m.pole((.55, 7.15, .55), (.55, 7.5, .55), .015, seg=5, mat='Iron', col=IRON)
    for s in (-1, 1): m.pole((s * .26, 0, -1.4), (s * .26, y + .7, -1.36), .04, seg=6)
    for i in range(16): m.pole((-.27, .3 + i * .33, -1.38), (.27, .3 + i * .33, -1.38), .025, seg=5)


def bridge(m, w, h, d):
    arch = lambda z: .95 * (1 - z * z / 12.25)
    n = 34
    for i in range(n):
        z0, z1 = -3.5 + 7 * i / n + .006, -3.5 + 7 * (i + 1) / n - .006
        m.bar((-1.4, arch((z0 + z1) / 2) - .03, (z0 + z1) / 2), (1.4, arch((z0 + z1) / 2) - .03, (z0 + z1) / 2), 7 / n - .012, .06, col=BOARD, up=(0, 1, .155 * ((z0 + z1) / 2)), much=.14)
    k = 14
    for s in (-1, 1):
        for i in range(k):
            z0, z1 = -3.5 + 7 * i / k, -3.5 + 7 * (i + 1) / k
            m.bar((s * 1.32, arch(z0) - .2, z0), (s * 1.32, arch(z1) - .2, z1), .12, .28, 'Paint', RED, ends=i in (0, k - 1), much=0)
        # The rail follows the straight pieces it is walked on as
        for i in range(-3, 4):
            z = i + .5 if False else i
        zs = [-2.5 + i for i in range(6)]
        for z0, z1 in zip(zs, zs[1:]):
            m.bar((s * 1.36, arch(z0) + .75, z0), (s * 1.36, arch(z1) + .75, z1), .12, .1, 'Paint', RED, much=0); m.bar((s * 1.36, arch(z0) + .4, z0), (s * 1.36, arch(z1) + .4, z1), .05, .07, 'Paint', RED, much=0)
        for z in zs:
            end = z in (zs[0], zs[-1])
            m.block((s * 1.36 - .07, arch(z) - .3, z - .07), (s * 1.36 + .07, arch(z) + (.86 if end else .72), z + .07), 'Paint', RED)
            if end: m.lathe([(.075, 0), (.085, .03), (.06, .06), (.08, .12), (.05, .18), (0, .23)], 'Iron', '#5f6a45', U(s * 1.36, arch(z) + .86, z), seg=10, alpha=1)
        for z in (-1.4, 1.4): m.pole((s * 1.15, V['bed'], z), (s * 1.15, arch(z) - .2, z), .11, seg=8)
    for z in (-1.4, 1.4): m.bar((-1.3, .35, z), (1.3, .35, z), .1, .14)


def plank(m, w, h, d):
    for x in (-.25, .25): m.block((x - .235, -.06, -d / 2), (x + .235, h, d / 2), 'Wood', BOARD, much=.1)


def post(m, w, h, d):
    m.pole((0, 0, 0), (0, h, 0), .135, .12, 9, 'Wood', TIMBER, smooth=True)
    m.ring(U(0, h - .1, 0), .125, .014, 'Straw', ROPE, seg=12, sides=4, alpha=1); m.ring(U(0, h - .13, 0), .126, .014, 'Straw', ROPE, seg=12, sides=4, alpha=1)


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
    m.text('旅籠', U(-4.88, 2.83, -10.3), .3, 'Paint', '#d8c9a0', rot=(90, 0, -90), alpha=1) if False else None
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
    # A scroll at the far end
    m.block((15.9, 1.2, 10.4), (15.93, 2.0, 11.6), 'Cloth', '#e6dfc9') if False else None
    return m.bake(reach=2.8)


def Home(): return house('Home', 5, WHITE, '#cfc5a8', 'ttttx'[:len([r for r in V['rooms'] if r['house'] == 5])], 5).bake()


# ---------------------------------------------------------------- out of doors

def Grounds():
    m = Model('Grounds', 6)
    homes = [h for h in V['houses']]
    props(m, lambda p: not any(inside(p['at'], h) for h in homes))
    # The shrine's terrace and roof
    m.block((-26.2, 0, 15.6), (-22.2, .45, 19.6), 'Stone', STONE, skip='b')
    for s in (-1, 1): tiled(m, (-24.2 + s * 1.9, 2.35, 16.3), (-24.2 + s * 1.9, 2.35, 19.4), (-24.2, 3.5, 19.4), (-24.2, 3.5, 16.3), .2, .35, True)
    ridge(m, (-24.2, 3.46, 16.3), (-24.2, 3.46, 19.4), .24, .12)
    for s in (0, 1): m.block((-24.9, 0, 15.1 + s * .25), (-23.5, .15 + s * .15, 15.6), 'Stone', STONE, skip='b')
    # Ropes and bamboo from roof to roof
    for l in V['lines']:
        a, b = l['a'], l['b']
        if l['kind'] == 'Rope':
            n = 14
            pts = [U(*[a[k] + (b[k] - a[k]) * i / n - (l['sag'] * 4 * i / n * (1 - i / n) if k == 1 else 0) for k in range(3)]) for i in range(n + 1)]
            m.tube(pts, .022, 'Straw', ROPE, seg=6, alpha=1)
            for p in (a, b): m.ring(U(*p), .09, .025, 'Straw', ROPE, seg=10, sides=5, alpha=1)
        if l['kind'] == 'Pole': m.pole((a[0], a[1] - .055, a[2]), (b[0], b[1] - .055, b[2]), .055, .05, 8, 'Paint', BAMBOO)
    # The hooks the street's lanterns hang from
    for l in V['lamps']:
        if l['kind'] == 'Hanging' and l['room'] < 0: m.pole((l['at'][0], l['at'][1] + .2, l['at'][2]), (l['at'][0], l['at'][1] + .75, l['at'][2]), .008, seg=4, mat='Iron', col=IRON, cut=9)
        if l['kind'] == 'Hanging' and l['room'] >= 0: m.pole((l['at'][0], l['at'][1] + .2, l['at'][2]), (l['at'][0], V['rooms'][l['room']]['max'][1], l['at'][2]), .008, seg=4, mat='Iron', col=IRON, cut=9)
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
    s = .5
    for side in (-1, 1):
        nx, nz = int(2 * X / s), int((Z - B) / s) + 1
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
        m.face((-X, V['bed'], side * B), (X, V['bed'], side * B), (X, 0, side * B), (-X, 0, side * B), 'Earth', '#6b5a45', (0, 0, -side), cut=1.4, along=(0, 1, 0))
        x = -X
        while x < X:  # stones along the water
            w = r.uniform(.14, .42)
            if abs(x) > 1.9: m.rock((x, r.uniform(-.55, -.12), side * (B - .02 + r.uniform(-.12, .06))), w, seed=int(r.integers(1 << 30)))
            x += w * r.uniform(1.0, 1.7)
    m.face((-X, V['bed'], -B), (X, V['bed'], -B), (X, V['bed'], B), (-X, V['bed'], B), 'Earth', '#55503f', (0, 1, 0), cut=1.4)
    for _ in range(60): m.rock((r.uniform(-X, X), V['bed'] + .03, r.uniform(-B, B)), r.uniform(.1, .4), col='#6f7268', seed=int(r.integers(1 << 30)))
    # Flat stones down the street and up to the doors
    def path(points, w):
        for (x0, z0), (x1, z1) in zip(points, points[1:]):
            l = math.dist((x0, z0), (x1, z1)); k = max(1, round(l / (w * 1.25)))
            for i in range(k):
                f = (i + .5) / k
                m.rock((x0 + (x1 - x0) * f + r.uniform(-.09, .09), -.015, z0 + (z1 - z0) * f + r.uniform(-.09, .09)), w * r.uniform(.42, .55), squash=.09, seed=int(r.integers(1 << 30)))
    path([(0, -19.4), (0, -3.6)], .62); path([(0, 3.6), (0, 19.4)], .62)
    for p in ([(-.6, -11.5), (-3.7, -11.5)], [(.6, -9.5), (3.7, -9.5)], [(.6, 11), (4.6, 11)], [(-.6, 10.5), (-4.7, 10.5)], [(-24.2, 9.9), (-24.2, 15)]): path(p, .5)
    for _ in range(90):
        x, z = r.uniform(-27, 27), r.uniform(-21, 21)
        if abs(z) > B + .3 and wall(x, z) > .3 and abs(x) > 1: m.rock((x, -.02, z), r.uniform(.05, .16), seed=int(r.integers(1 << 30)))
    # Grass
    m.part = 'Grass'
    def tuft(x, y, z, size, n, col):
        pts, fs = [], []
        for i in range(n):
            a = r.uniform(0, 6.28); l = size * r.uniform(.5, 1.1); o = r.uniform(.0, .06)
            d, s_ = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0))
            p = U(x, y, z) + d * o
            k = len(pts); w = .012 + size * .012
            pts += [p - s_ * w, p + s_ * w, p + d * l * .35 + s_ * w * .6 + Vector((0, 0, l * .62)), p + d * l * r.uniform(.6, .9) + Vector((0, 0, l * r.uniform(.75, 1)))]
            fs += [[k, k + 1, k + 2], [k, k + 2, k + 3]]
        m.raw(pts, fs, [(0, 0)] * (3 * len(fs)), 'Leaf', m.jitter(col, .2), alpha=.8)
    for _ in range(5200):
        x, z = r.uniform(-27.8, 27.8), r.uniform(-21.8, 21.8)
        near, w = abs(abs(z) - B), wall(x, z)
        if abs(z) < B + .05 or w < .04: continue
        g = max(0, 1 - w / .7) + max(0, 1 - near / .8) + (n01(x, z) - .62) * 3
        if abs(x) < 2.4 and near > .6: g -= 1
        if r.uniform() < g * .8: tuft(x, 0, z, r.uniform(.1, .26) * (1.7 if near < .5 else 1), int(r.integers(4, 8)), '#6d7a3e')
    for _ in range(150):
        x, s_ = r.uniform(-X, X), r.choice([-1, 1])
        if abs(x) > 3: tuft(x, V['water'] - .2, s_ * (B - r.uniform(.1, .5)), r.uniform(.6, 1.1), 7, '#7d8a4c')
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

def Trees():
    m = Model('Trees', 9)
    r = m.dice
    for p in V['props']:
        if p['name'] not in ('Pine', 'Cherry'): continue
        x, _, z = p['at']; high = p['size'][1]
        arms = [l for l in V['lines'] if l['kind'] == 'Branch' and math.hypot(l['a'][0] - x, l['a'][2] - z) < .5]
        pine = p['name'] == 'Pine'
        bark = '#5a4535' if pine else '#4b3a38'
        top = arms[-1]['a'][1] + .4
        m.pole((x, -.1, z), (x, top, z), .27, .13, 10, 'Wood', bark, cut=.7)
        for i in range(6):
            a = i * 1.05 + r.uniform(-.2, .2)
            m.pole((x + math.cos(a) * .15, .25, z + math.sin(a) * .15), (x + math.cos(a) * .75, -.1, z + math.sin(a) * .75), .1, .03, 6, 'Wood', bark)
        tips = []
        for l in arms:
            a, b = Vector(l['a']), Vector(l['b'])
            d = (b - a).normalized()
            m.pole(a - d * .15 - Vector((0, .07, 0)), b - Vector((0, .05, 0)), .085, .05, 8, 'Wood', bark, cut=.5)
            side = Vector((d.z, 0, -d.x))
            for f, s in ((.55, 1), (.75, -1), (1, 1), (1, -1), (1, 0)):
                q = a.lerp(b, f); e = q + d * r.uniform(.4, .8) * (1.2 if s == 0 else .7) + side * s * r.uniform(.5, .95) + Vector((0, r.uniform(.15, .45), 0))
                m.pole(q - Vector((0, .05, 0)), e, .035, .015, 5, 'Wood', bark, cut=.6, bend=(0, -.05, 0)); tips.append(e)
        for i in range(7 if pine else 9):  # and what is above the branches that can be stood on
            a, h = i * 2.4 + 1, top - .4 + (high - top) * (i / 8)
            k = (1.5 if pine else 1.9) * (1 - i / 11)
            e = Vector((x + math.cos(a) * k, h + r.uniform(.5, .8), z + math.sin(a) * k))
            m.pole((x, min(h, top - .02), z), e, .05, .015, 6, 'Wood', bark, cut=.7, bend=(0, -.12, 0)); tips.append(e)
        if pine:
            tips.append(Vector((x, high - .2, z)))
            m.pole((x, top - .05, z), (x, high - .3, z), .12, .04, 7, 'Wood', bark)
            for t in tips: needles(m, t, r.uniform(.62, .95), r)
        else:
            for t in tips: blossom(m, t, r.uniform(.55, .85), r)
    m.bake(reach=1.5, rays=12, ground=True)
    return m


def needles(m, c, size, r):
    """A flat cushion of pine needles: tufts that all look up and outwards."""
    pts, fs, cols = [], [], []
    n = int(170 * size)
    for i in range(n):
        a, k = r.uniform(0, 6.28), math.sqrt(r.uniform(0, 1))
        h = r.uniform(-.3, 1) * (1 - k * k) * .34 * size
        p = U(c[0] + math.cos(a) * k * size, c[1] + h, c[2] + math.sin(a) * k * size)
        out = Vector((-math.cos(a) * k, -math.sin(a) * k, .75)).normalized()
        for j in range(5):
            w = (out + Vector(r.normal(size=3)) * .42).normalized(); s = w.cross(Vector(r.normal(size=3))).normalized() * .012
            l = r.uniform(.13, .24); q = len(pts)
            pts += [p - s, p + s, p + w * l]; fs.append([q, q + 1, q + 2])
            cols.append((.55 + .45 * max(0, h / (.34 * size)) + .2 * k) * r.uniform(.8, 1.1))
    leaves(m, pts, fs, '#46603c', cols)


def blossom(m, c, size, r):
    pts, fs, cols = [], [], []
    for i in range(int(420 * size)):
        w = Vector(r.normal(size=3)).normalized() * (r.uniform(.15, 1) ** .6) * size
        p = U(*c) + Vector((w.x, w.y, w.z * .62))
        a = (w.normalized() + Vector(r.normal(size=3)) * .7).normalized().orthogonal(); b = a.cross(w).normalized() if w.length > .01 else a
        k = r.uniform(.03, .06); q = len(pts)
        pts += [p - a * k, p - b * k, p + a * k, p + b * k]; fs.append([q, q + 1, q + 2, q + 3])
        cols.append(.6 + .5 * (w.length / size) * (.6 + .4 * (w.z > 0)))
    leaves(m, pts, fs, '#d9a9b0', cols)


def leaves(m, pts, fs, col, shades):
    b0 = m.bins.get((m.part, 'Leaf')); k = len(b0['c']) if b0 else 0
    m.raw(pts, fs, [(0, 0)] * sum(map(len, fs)), 'Leaf', col)
    c = m.bins[(m.part, 'Leaf')]['c']
    for f, s in zip(fs, shades):
        for _ in f: c[k] = (*(min(1, v * s) for v in c[k][:3]), min(1, .45 + s * .5)); k += 1


def Bamboo():
    m = Model('Bamboo', 10)
    r = m.dice
    for p in V['props']:
        if p['name'] != 'Bamboo': continue
        w, h, d = p['size']
        spots = []
        while len(spots) < 46:
            q = (p['at'][0] + r.uniform(-w / 2, w / 2), p['at'][2] + r.uniform(-d / 2, d / 2))
            if all(math.dist(q, s) > .22 for s in spots): spots.append(q)
        for x, z in spots:
            k, l = r.uniform(.028, .05), h * r.uniform(.72, 1.1)
            lean = Vector((r.uniform(-.5, .5), 0, r.uniform(-.5, .5)))
            tip = Vector((x, l, z)) + lean
            m.pole((x, -.1, z), tip, k, k * .35, 7, 'Paint', m.jitter('#7f9150', .14), cut=1.6, bend=-lean * .25)
            for i in range(1, int(l / .42)):
                f = i * .42 / l; q = Vector((x, -.1, z)).lerp(tip, f) - lean * .25 * 4 * f * (1 - f)
                m.pole(q, q + Vector((0, .02, 0)), k * (1.25 - .65 * f), seg=7, mat='Paint', col='#b9c08a', caps=False)
            pts, fs, cols = [], [], []
            for i in range(60):
                f = r.uniform(.42, 1.0); q = Vector((x, -.1, z)).lerp(tip, f) - lean * .25 * 4 * f * (1 - f)
                a = r.uniform(0, 6.28); o = r.uniform(.15, .75)
                e = U(q.x + math.cos(a) * o, q.y + r.uniform(-.1, .2), q.z + math.sin(a) * o)
                for j in range(3):
                    b = a + r.uniform(-.8, .8); way = Vector((-math.cos(b), -math.sin(b), r.uniform(-.9, -.1))).normalized(); s = way.cross(Vector((0, 0, 1))).normalized() * .016
                    n = len(pts); u = r.uniform(.13, .24)
                    pts += [e, e + way * u * .4 + s, e + way * u, e + way * u * .4 - s]; fs.append([n, n + 1, n + 2, n + 3]); cols.append(r.uniform(.6, 1.1))
            leaves(m, pts, fs, '#6f8442', cols)
    return m.bake(reach=1.2, rays=10, ground=True)


def Far():
    """What lies beyond the walls, already in moonlight: forest, hills, a castle, and the mountain."""
    m = Model('Far', 11)
    r = np.random.default_rng(3)
    def ring(rad, base, rough, tall, col, top, seed, seg=220, spike=0.0):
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
    ring(120, 2, 3.1, 10, '#0c121c', '#111a2a', 3, 360, 3.0)
    ring(62, 3.4, 5.0, 3.6, '#070b11', '#0c141f', 4, 420, 1.8)
    # The mountain, far off beyond the north gate, with snow on its shoulders
    c, seg, prof = Vector((-150, 0, 520)), 40, [(0, 150), (18, 148), (60, 104), (110, 66), (190, 28), (300, 0)]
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
    # Dark fields between the wall and the woods
    m.face((-70, -.05, -70), (70, -.05, -70), (70, -.05, 70), (-70, -.05, 70), 'Far', '#070a0e', (0, 1, 0), cut=999)
    return m


ALL = {f.__name__: f for f in (Inn, Tea, Kura, Dojo, Home, Grounds, Earth, Trees, Bamboo, Far)}
