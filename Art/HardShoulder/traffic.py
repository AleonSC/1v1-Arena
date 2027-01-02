"""Who else is on the freeway: cars of the years when films like this were made, all drawn from the same few lines. They drive towards
+y. A car's body is a skin over sections along its length, which step over the wheels; whatever sits on its sides asks side() where
that is. What is 'paint' gets the colour of each car in the game."""
from kit import *
import kit
from rig import loft
import rig

kit.COLOURS.update({'paint': ('#ffffff', .3, 0, .9, .15), 'carblack': ('#0e0f12', .25, 0, .9, .12), 'trim': ('#141416', .6, 0, 0, .25), 'alloy': ('#b4b7bb', .26, 1, 0, .25), 'plate': ('#e8e4d4', .5, 0, .1, .15), 'plateink': ('#1b2f6b', .5, 0, 0, 0),
    'lens_red': ('#8a0f0c', .12, 0, 1, .05), 'lens_amber': ('#c8641a', .12, 0, 1, .05), 'lens_white': ('#c9c6bd', .10, .2, 1, .05), 'wood': ('#7a4a25', .45, 0, .5, .2), 'primer': ('#6b6863', .9, 0, 0, .3), 'rope': ('#b3935c', .9, 0, 0, .2), 'tarp': ('#2f5d6b', .7, 0, .1, .3), 'sticker': ('#e9c529', .5, 0, .1, .1)})
kit.GLOW.update({'glow_tail': ('#ff1d0e', 9), 'glow_lampcar': ('#fff0d2', 16), 'glow_plate': ('#fff3da', .5), 'glow_taxi': ('#ffb52e', 5), 'glow_bar_red': ('#ff1a12', 12), 'glow_bar_blue': ('#2a6bff', 14)})

def small(*a, depth=0, **k): return rig.small(*a, depth=depth, coarse=.024, **k)  # these are only read in passing

AXLES = (1.36, -1.34); R = .315
step = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(max(0., min(1., (x - a) / (b - a))))

class Car:
    """line: how high the body is along its length, back to front. glass: where the windows end at the back and in front, below and above, and how high the roof is."""
    def __init__(c, line, glass, w=.875, axles=AXLES, sill=.215, arch=.385, belt=.05):
        c.line, c.glass, c.w, c.axles, c.sill, c.arch, c.belt = line, glass, w, axles, sill, arch, belt; c.y0, c.y1 = line[0][0], line[-1][0]
    def top(c, y): return float(np.interp(y, [p[0] for p in c.line], [p[1] for p in c.line]))
    def wide(c, y): return c.w * (1 - .055 * step(c.y1 - .95, c.y1, y) - .045 * step(c.y0 + .95, c.y0, y))
    def side(c, y, z):
        """How far out the side is there."""
        h = c.top(y); flare = sum(.018 * max(0, 1 - abs(math.hypot(y - a, z - R) - c.arch) / .07) for a in c.axles)
        return c.wide(y) * float(np.interp(z, [.18, .32, .50, .66, max(h - .04, .7), max(h, .74)], [.95, .985, 1., .99, .955, .925])) + flare
    def low(c, y):
        for a in c.axles:
            d = abs(y - a)
            if d < c.arch: return max(c.sill, R + math.sqrt(c.arch ** 2 - d * d))
        return c.sill + .07 * step(c.y1 - .5, c.y1, y) + .09 * step(c.y0 + .5, c.y0, y)
    def body(c, m='paint'):
        ys = {round(float(y), 4) for y in np.linspace(c.y0, c.y1, 15)} | {round(p[0], 4) for p in c.line}
        for a in c.axles: ys = {y for y in ys if abs(y - a) > c.arch + .03} | {round(a + math.cos(t) * c.arch, 4) for t in np.linspace(0, math.pi, 11)} | {round(a + s * (c.arch + .002), 4) for s in (-1, 1)}
        rings = []
        for y in sorted(y for y in ys if c.y0 <= y <= c.y1):
            h, lo = c.top(y), c.low(y); half = [(c.side(y, max(z, lo)), max(z, lo)) for z in (c.sill, .34, .50, .62, .70)]; e = c.side(y, h - .035); half += [(e, h - .035), (e - .035, h - .004)]
            across = [(x * (e - .05), h + .022 * (1 - x * x)) for x in (.66, .33)]; r = half + across; rings.append([(x, y, z) for x, z in r] + [(0, y, h + .022)] + [(-x, y, z) for x, z in r[::-1]])
        loft(rings, m, 'body', .62); cube(-.60, .60, c.y0 + .12, c.y1 - .12, .17, .62, 'trim', 0)
    def patch(c, y0, y1, z0, z1, m, out=.004, n=5):
        """Something flat that lies on both sides, z1 None: up to the edge."""
        for s in (-1, 1):
            ys = np.linspace(y0, y1, n); zs = lambda y: np.linspace(z0, z1 if z1 is not None else c.top(y) - .045, 4); v = [(s * (c.side(y, z) + out), y, z) for y in ys for z in zs(y)]
            f = [(i * 4 + k, i * 4 + k + 1, i * 4 + k + 5, i * 4 + k + 4) for i in range(n - 1) for k in range(3)]; raw('patch', v, [q[::-1] for q in f] if s > 0 else f, m, True)
    def line_(c, pts, m='trim', r=.0045, out=.0):
        for s in (-1, 1): pipe([(s * (c.side(y, z) + out), y, z) for y, z in pts], r, m, 1, smooth=False)
    def box(c, y0, y1, z0, z1, deep, m, b=.006):
        for s in (-1, 1): x = c.side((y0 + y1) / 2, (z0 + z1) / 2); cube(s * x - deep, s * x + deep, y0, y1, z0, z1, m, b)
    def doors(c, cuts, handle=True, zlow=.27):
        for i, (a, b) in enumerate(cuts):
            zt = lambda y: c.top(y) - .03
            c.line_([(a, zt(a)), (a, .5), (a + .02, zlow), (b - .02, zlow), (b, .5), (b, zt(b))])
            if handle: c.box(a + .07, a + .21, c.top(a + .1) - .155, c.top(a + .1) - .125, .012, 'chrome')
    def strip(c, z, m='trim', t=.022, a=None, b=None):
        a, b = a if a is not None else c.y0 + .06, b if b is not None else c.y1 - .06; cut = sorted([a, b] + [x + s * (c.arch + .03) for x in c.axles for s in (-1, 1) if a < x < b] )
        for p, q in zip(cut[::2], cut[1::2]):
            if R + c.arch > z - .03: c.patch(p, q, z - t, z + t, m, .009, 6)
        if R + c.arch <= z - .03: c.patch(a, b, z - t, z + t, m, .009, 12)
    def wheels(c, hub='alloy', style=0):
        for a in c.axles:
            for s in (-1, 1):
                x = s * (c.wide(a) - .125); P = lambda t: (x + s * t, a, R); lathe(P(-.11), P(.11), [(0, .2), (.03, .285), (.13, .312), (.87, .312), (.97, .288), (1, .21)], 'tyre', 40)
                lathe(P(.092), P(.114), [(0, .213), (.9, .213), (1, .198)], hub, 40, cap=False); lathe(P(.02), P(.072), [(0, .205), (1, .20)], 'trim', 40)
                if style == 0: lathe(P(.07), P(.118), [(0, .196), (.35, .185), (.55, .10), (.8, .062), (1, .03)], hub, 36)
                for k in range(5 if style == 1 else 0): t = k / 5 * math.tau; raw('spoke', [(x + s * d, a + math.cos(t + e) * q, R + math.sin(t + e) * q) for d, q, e in ((.112, .03, -.9), (.112, .03, .9), (.104, .20, .24), (.104, .20, -.24))], [(0, 1, 2, 3)], hub)
                if style == 1: lathe(P(.09), P(.122), [(0, .05), (.7, .045), (1, .02)], hub, 20)
                if style == 0:
                    for k in range(8): t = k / 8 * math.tau; rod((x + s * .093, a + math.cos(t) * .145, R + math.sin(t) * .145), (x + s * .0995, a + math.cos(t) * .145, R + math.sin(t) * .145), .018, 'black', seg=10)
    # ---- what has windows
    def house(c, pillars=(), m='paint', thick=.05, rear=True):
        b0, b1, t0, t1, h = c.glass; zb = .03; g = c.w; wb = lambda y: g * .905; wt = g * .735; k = lambda y: c.top(y) - zb
        ring_ = lambda y0, y1, w, za, zb_, r: [(-w, y0 + r, za), (-w + r, y0, za), (w - r, y0, za), (w, y0 + r, za), (w, y1 - r * 1.2, zb_), (w - r, y1, zb_), (-w + r, y1, zb_), (-w, y1 - r * 1.2, zb_)]
        lowR, highR = ring_(b0, b1, wb(0), k(b0), k(b1), .07), ring_(t0, t1, wt, h - .03, h - .035, .07); loft([lowR, highR], 'darkglass', 'glass', .3)
        roof = [ring_(t0 - .025, t1 + .03, wt + .018, h - .045, h - .05, .08), ring_(t0 - .02, t1 + .025, wt + .012, h - .012, h - .018, .09), ring_(t0 + .10, t1 - .10, wt - .10, h + .012, h + .008, .09)]; loft(roof, m, 'roof', .9)
        def at(s, u, q, out=.006): # on the glass of a side: u along it from the back, q up
            a = Vector((s * wb(0), b0 + .07, k(b0))).lerp(Vector((s * wb(0), b1 - .085, k(b1))), u); d = Vector((s * wt, t0 + .07, h - .03)).lerp(Vector((s * wt, t1 - .085, h - .035)), u); p = a.lerp(d, q); p.x += s * out; return p
        c.at = at
        for s in (-1, 1):
            quad = lambda a0, a1, b0_, b1_, m_=m, o=.008: raw('pillar', (lambda v: v if s > 0 else v[::-1])([at(s, a0, 0, o), at(s, a1, 0, o), at(s, b1_, 1, o), at(s, b0_, 1, o)]), [(0, 1, 2, 3)], m_)
            for u, w in pillars: quad(u - w, u + w, u - w, u + w, 'trim' if w < .02 else m)
            quad(0, thick, 0, thick); quad(1 - .025, 1, 1 - .035, 1)
            # the corners: in front and behind, round to the windshield
            for (p, q, p2, q2) in ((4, 5, 4, 5), (0, 1, 0, 1)):
                A, B, C, D = (Vector(x) for x in (lowR[p], lowR[q], highR[q2], highR[p2])) if s > 0 else (Vector((-x[0], x[1], x[2])) for x in (lowR[p], lowR[q], highR[q2], highR[p2]))
                if p == 0: pass
                n = Vector((s, 1 if p == 4 else -1, .6)).normalized() * .007; fx = lambda v: Vector((s * abs(v.x), v.y, v.z)) + n
                raw('corner', [fx(A), fx(B), fx(C), fx(D)], [(0, 1, 2, 3)], m)
            pipe([at(s, 0, 0, .012), at(s, 1, 0, .012)], .009, 'trim', 1, smooth=False); pipe([at(s, 0, 1, .006), at(s, 1, 1, .006)], .008, 'chrome', 1, smooth=False)
        # seals and wipers
        F = lambda x, q, o=.008: Vector((x * (wb(0) * (1 - q) + wt * q - .06), b1 * (1 - q) + t1 * q + o * .8, k(b1) * (1 - q) + (h - .035) * q + o)); c.front = F
        B = lambda x, q, o=.008: Vector((x * (wb(0) * (1 - q) + wt * q - .06), b0 * (1 - q) + t0 * q - o * .8, k(b0) * (1 - q) + (h - .03) * q + o)); c.rear = B
        for P_, yes in ((F, True), (B, rear)):
            if yes: pipe([P_(-1, .03), P_(1, .03), P_(1, .95), P_(-1, .95)], .011, 'trim', 1, smooth=False, closed=True)
        for x in (-.55, .15): rod(F(x, .03, .016), F(x + .55, .13, .016), .006, 'black', seg=5)
        if rear: [pipe([B(-.9, q, .004), B(.9, q, .004)], .0016, 'trim', 1, smooth=False) for q in np.linspace(.18, .82, 7)]
        rod(F(0, .86, .01), F(0, .80, .01) - Vector((0, .05, 0)), .012, 'black', seg=6); cube(-.11, .11, t1 - .005, t1 + .02, h - .16, h - .10, 'black', .008) # the mirror inside
    def mirrors(c, m='paint'):
        b1 = c.glass[1]; y = b1 - .30
        for s in (-1, 1): x = s * (c.w * .93); cube(x - .02, x + .02, y - .02, y + .03, c.top(y) - .05, c.top(y) + .02, 'trim', .004); cube(x + s * .09 - .085, x + s * .09 + .085, y - .03, y + .05, c.top(y) - .005, c.top(y) + .115, m, .02); cube(x + s * .09 - .07, x + s * .09 + .07, y - .036, y - .029, c.top(y) + .01, c.top(y) + .10, 'chrome', 0)
    # ---- its two ends. All of it is bent round afterwards (bend)
    def bumper(c, way, z0, z1, m='trim', out=.07, chrome=False):
        y = c.y1 if way > 0 else c.y0; w = c.wide(y) + .01; xs = np.linspace(-w, w, 9); R_ = []
        for x in xs: e = .02 * step(w - .12, w, abs(x)); R_.append([(x, y - way * .10, z0 + e), (x, y + way * (out - e), z0 + .01 + e), (x, y + way * (out + .012 - e), (z0 + z1) / 2), (x, y + way * (out - e), z1 - .012), (x, y + way * (out - .03), z1), (x, y - way * .10, z1)])
        loft(R_, m, 'bumper', .8)
        for s in (-1, 1): cube(s * (w - .015) - .02, s * (w - .015) + .02, y - way * .42 if way > 0 else y, y if way > 0 else y + .42, z0 + .02, z1 - .005, m, .012)
        if chrome: loft([[(x, y + way * (out + .005), z_) for z_ in ((z0 + z1) / 2 - .018, (z0 + z1) / 2 + .018)] + [(x, y + way * (out + .018), (z0 + z1) / 2 + .012), (x, y + way * (out + .018), (z0 + z1) / 2 - .012)] for x in xs], 'chrome', 'strip', .8)
    def plate(c, way, z, t='3KLM 417', y=None):
        y = (c.y1 if way > 0 else c.y0) + way * .012 if y is None else y; cube(-.165, .165, y - .008, y + .008, z - .08, z + .08, 'plate', .004); a = 0 if way < 0 else 180
        small(t, .088, (0, y + way * .0095, z - .005), (90, 0, a), 'plateink', depth=.0004); small('HARBOR STATE', .030, (0, y + way * .0095, z + .058), (90, 0, a), 'red', depth=.0004)
        if way < 0: cube(-.05, .05, y - .03, y, z + .088, z + .104, 'glow_plate', 0)
    def tail(c, z0, z1, x0, x1, parts, bar=False):
        """Rear lamps: parts are (from, to, what) across each of them, from the outside."""
        y = c.y0
        for s in (-1, 1):
            a, b = s * x1, s * x0; cube(min(a, b) - .008, max(a, b) + .008, y - .012, y + .05, z0 - .008, z1 + .008, 'trim', .004)
            for f, t, m in parts: p, q = s * (x1 + (x0 - x1) * f), s * (x1 + (x0 - x1) * t); cube(min(p, q) + .003, max(p, q) - .003, y - .024, y, z0, z1, m, .008)
        if bar: cube(-x0, x0, y - .014, y + .04, z0, z1, 'trim', .004)
    def head(c, z0, z1, x0, x1, n=2, grille='bars', turnlamp=True):
        y = c.y1; cube(-x1 - .05, x1 + .05, y - .05, y + .010, z0 - .02, z1 + .02, 'trim', .006)
        for s in (-1, 1):
            for i in range(n): w = (x1 - x0) / n; a, b = s * (x0 + w * i + .008), s * (x0 + w * (i + 1) - .008); cube(min(a, b) - .006, max(a, b) + .006, y - .01, y + .016, z0 - .006, z1 + .006, 'chrome', .004); cube(min(a, b) + .006, max(a, b) - .006, y, y + .022, z0 + .008, z1 - .008, 'glow_lampcar', .006)
            if turnlamp: a, b = s * (x1 + .008), s * (x1 + .05); cube(min(a, b), max(a, b), y - .03, y + .014, z0, z1, 'lens_amber', .005)
        g = x0 - .03
        if grille == 'bars': [cube(-g, g, y + .006, y + .018, z, z + .008, 'chrome', 0) for z in np.linspace(z0, z1 - .008, 5)]; cube(-.012, .012, y + .006, y + .022, z0, z1, 'chrome', 0); pipe([(-g, y + .014, z0 - .004), (g, y + .014, z0 - .004), (g, y + .014, z1 + .004), (-g, y + .014, z1 + .004)], .007, 'chrome', 1, smooth=False, closed=True)
        if grille == 'grid': [cube(-g, g, y + .006, y + .016, z, z + .006, 'alloy', 0) for z in np.linspace(z0, z1 - .006, 4)]; [cube(x - .003, x + .003, y + .006, y + .016, z0, z1, 'alloy', 0) for x in np.linspace(-g, g, 13)]
    def pipes(c, xs=(.42,)): [lathe((x, c.y0 + .3, .215), (x, c.y0 - .05, .205), [(0, .028), (1, .028), (.9, .022), (.2, .02)], 'steel', 20) for x in xs]
    def lid(c, y, x=.72, z=None):
        """Where a hood or a trunk opens."""
        pipe([(s * x, a, c.top(a) + .022 * (1 - (x / c.w) ** 2) + .001) for s, a in ((-1, c.y0 + .02), (-1, y), (1, y), (1, c.y0 + .02))] if y < 0 else [(s * x, a, c.top(a) + .022 * (1 - (x / c.w) ** 2) + .001) for s, a in ((-1, c.y1 - .02), (-1, y), (1, y), (1, c.y1 - .02))], .0045, 'trim', 1, smooth=False)

def bend(objs, c, k=.10):
    """The ends of a car are never flat: the further out, the further back."""
    bpy.context.view_layer.update()
    for o in objs:
        if o.type != 'MESH': continue
        M = o.matrix_world.copy(); I = M.inverted()
        for v in o.data.vertices:
            p = M @ v.co; e = step(c.y1 - .9, c.y1, p.y) - step(c.y0 + .9, c.y0, p.y)
            if e: p.y -= e * k * p.x * p.x; v.co = I @ p
    return objs

def aerial(x, y, z, h=.75): rod((x, y, z), (x + .02, y - .16, z + h), .0035, 'black', seg=5)

def saloon(kind_='Saloon'):
    c = Car([(-2.24, .80), (-2.20, .865), (-1.55, .90), (-1.1, .91), (.72, .90), (.95, .885), (1.6, .835), (2.1, .775), (2.20, .735)], (-1.46, 1.02, -1.02, .36, 1.40)); two = kind_ == 'Police'
    with new() as n:
        c.body('carblack' if two else 'paint'); c.house([(.47, .026)], 'paint', .10)
        if two: c.patch(-.93, .92, .235, None, 'paint', .005, 9)
        c.doors([(-.95, .0), (.02, .92)]); c.strip(.53, 'trim' if kind_ != 'Saloon' else 'chrome', .018); c.wheels('alloy' if kind_ == 'Saloon' else 'steel', 0); c.mirrors('carblack' if two else 'paint')
        c.bumper(1, .30, .50, 'trim', .08, True); c.bumper(-1, .32, .52, 'trim', .08, True)
        c.head(.545, .675, .47, .78, 2); c.tail(.60, .765, .40, .80, [(0, .24, 'lens_amber'), (.24, .78, 'glow_tail'), (.78, 1, 'lens_white')]); cube(-.38, .38, c.y0 - .006, c.y0 + .03, .60, .765, 'trim', .004); c.plate(-1, .665, {'Taxi': 'T 70 417', 'Police': '1 ADAM 12'}.get(kind_, '3KLM 417'), c.y0 - .016); c.plate(1, .40, y=c.y1 + .100)
        c.lid(-1.50); c.lid(.98); c.pipes(); aerial(.70, 1.35, .85); cube(-.13, .13, c.glass[2] - .10, c.glass[2] - .03, 1.285, 1.315, 'lens_red', .004)
        small('CAPRA', .05, (.28, c.y0 - .010, .795), (90, 0, 0), 'chrome', depth=.002); c.box(1.75, 1.84, .60, .63, .012, 'lens_amber'); c.box(-2.10, -2.02, .60, .63, .012, 'lens_red')
        if kind_ == 'Saloon': cube(-.30, -.08, c.y0 - .094, c.y0 - .090, .345, .385, 'sticker', 0); small('I BRAKE FOR MULES', .026, (-.19, c.y0 - .0945, .365), (90, 0, 0), 'black', depth=.0004)
        if kind_ == 'Taxi':
            for s in (-1, 1):
                for i in range(20):
                    for j in (0, 1):
                        y = -1.0 + i * .10 + (j * .05); z = .605 + j * .035; y1 = y + .05
                        if y1 < .97: q = [(s * (c.side(a, b) + .0055), a, b) for a, b in ((y, z), (y1, z), (y1, z + .035), (y, z + .035))]; raw('check', q[::s], [(0, 1, 2, 3)], 'black')
                small('CITY CAB', .135, (s * (c.side(.45, .78) + .006), .45, .775), (90 - 6, 0, 90 * s), 'black', 'Anton.ttf'); small('555-0142', .08, (s * (c.side(-.5, .78) + .006), -.48, .775), (90 - 6, 0, 90 * s), 'black')
            cube(-.24, .24, -.40, -.22, 1.415, 1.56, 'glow_taxi', .03); cube(-.28, .28, -.43, -.19, 1.405, 1.425, 'black', .004); [small('TAXI', .125, (0, y, 1.487), (90, 0, a), 'black', 'Anton.ttf', depth=.001) for y, a in ((-.402, 0), (-.218, 180))]
        if two:
            cube(-.56, .56, -.42, -.20, 1.405, 1.43, 'black', .004); cube(-.10, .10, -.42, -.18, 1.43, 1.50, 'chrome', .01)
            for s, m in ((-1, 'glow_bar_blue'), (1, 'glow_bar_red')): cube(min(s * .11, s * .56), max(s * .11, s * .56), -.43, -.19, 1.432, 1.53, 'lens_red' if s > 0 else 'darkglass', .02); [lathe((s * x, -.31, 1.43), (s * x, -.31, 1.55), [(0, .085), (.8, .08), (1, .05)], m, 20) for x in (.22, .44)]
            for s in (-1, 1): small('POLICE', .20, (s * (c.side(0, .62) + .008), .02, .655), (90 - 2, 0, 90 * s), 'carblack', 'Anton.ttf')
            small('TO PROTECT & TO PURSUE', .05, (.0, c.y0 + .30, c.top(c.y0 + .3) + .024), (0, 0, 0), 'white', depth=.0004)
            for s in (-1, 1): cube(s * .30 - .025, s * .30 + .025, c.y1 + .08, c.y1 + .15, .28, .74, 'black', .01)
            [rod((-.45, c.y1 + .14, z), (.45, c.y1 + .14, z), .02, 'black', seg=8) for z in (.42, .68)]; lathe((.80, .66, 1.02), (.80, .80, 1.02), [(0, .03), (.3, .06), (1, .06)], 'chrome', 20)
    bend(n.objs, c, .085)

def wagon():
    c = Car([(-2.26, .80), (-2.24, .88), (-1.55, .90), (-1.1, .91), (.72, .90), (.95, .885), (1.6, .835), (2.1, .775), (2.20, .735)], (-2.20, 1.02, -1.98, .36, 1.41))
    with new() as n:
        c.body(); c.house([(.70, .018), (.355, .018)], 'paint', .035); c.doors([(-.95, .0), (.02, .92)]); c.patch(-2.16, -1.34 - c.arch - .02, .36, .80, 'wood', .005); c.patch(-1.34 + c.arch + .02, 1.36 - c.arch - .02, .30, .80, 'wood', .005, 9); c.patch(-1.75, -.93, .72, .80, 'wood', .005); c.patch(.95, 1.9, .72, .775, 'wood', .005)
        c.strip(.815, 'sticker', .007, -2.16, 1.9); c.wheels('alloy', 0); c.mirrors('chrome'); c.bumper(1, .30, .50, 'chrome', .08); c.bumper(-1, .32, .52, 'chrome', .08); c.head(.545, .675, .47, .78, 2); c.tail(.58, .86, .66, .82, [(0, .5, 'glow_tail'), (.5, 1, 'lens_amber')]); c.plate(-1, .65, '2WGN 088'); c.pipes(); c.lid(.98)
        cube(-.62, .62, c.y0 - .004, c.y0 + .01, .55, .84, 'wood', 0); pipe([(-.64, c.y0 - .004, .54), (.64, c.y0 - .004, .54), (.64, c.y0 - .004, .86), (-.64, c.y0 - .004, .86)], .008, 'sticker', 1, smooth=False, closed=True); cube(-.10, .10, c.y0 - .03, c.y0, .775, .80, 'chrome', .006)
        # what a family takes along
        for s in (-1, 1): pipe([(s * .52, -1.75, 1.42), (s * .52, -1.72, 1.475), (s * .52, -.10, 1.475), (s * .52, -.06, 1.42)], .011, 'chrome', 1, smooth=False)
        for y in (-1.55, -.90, -.25): rod((-.52, y, 1.47), (.52, y, 1.47), .010, 'chrome', seg=6)
        cube(-.44, .10, -1.5, -.72, 1.48, 1.66, 'leather', .03); cube(.13, .46, -1.45, -.9, 1.48, 1.62, 'tarp', .04); cube(-.36, .30, -.66, -.28, 1.48, 1.60, 'cardboard', .01); [pipe([(-.52, y, 1.475), (-.45, y, 1.675), (.11, y, 1.68), (.47, y, 1.63), (.52, y, 1.475)], .007, 'rope', 1, smooth=False) for y in (-1.3, -.92)]
        for s, x in ((1, -.44), (1, .1)): cube(x - .004, x + .004, -1.2, -1.02, 1.55, 1.58, 'chrome', .002)
    bend(n.objs, c, .07)

def coupe():
    c = Car([(-2.16, .84), (-2.12, .895), (-1.3, .905), (-.6, .87), (.5, .835), (.9, .82), (1.6, .74), (2.1, .635), (2.18, .59)], (-1.72, .82, -.80, .02, 1.22), .89, (1.34, -1.30), .19, .39)
    with new() as n:
        c.body(); c.house([(.36, .03)], 'paint', .05); c.doors([(-.56, .78)]); c.strip(.48, 'trim', .03); c.wheels('alloy', 1); c.mirrors(); c.bumper(1, .25, .47, 'paint', .06); c.bumper(-1, .28, .56, 'paint', .06)
        cube(-.84, .84, c.y1 - .02, c.y1 + .012, .485, .55, 'trim', .005); [cube(min(s * .82, s * .60), max(s * .82, s * .60), c.y1, c.y1 + .018, .495, .54, 'lens_amber', .004) for s in (-1, 1)]; [cube(s * .55 - .15, s * .55 + .15, c.y1 - .34, c.y1 - .25, .62, .785, 'paint', .015) for s in (-1, 1)]; [cube(s * .55 - .125, s * .55 + .125, c.y1 - .255, c.y1 - .243, .66, .765, 'glow_lampcar', .006) for s in (-1, 1)]
        cube(-.83, .83, c.y0 - .012, c.y0 + .05, .60, .79, 'trim', .006); [cube(min(s * .80, s * .34), max(s * .80, s * .34), c.y0 - .022, c.y0, .625, .765, 'glow_tail', .008) for s in (-1, 1)]; [cube(-.82, .82, c.y0 - .027, c.y0 - .018, z, z + .010, 'trim', 0) for z in (.655, .69, .725)]; c.plate(-1, .43, 'NGHT 88', c.y0 - .072); c.plate(1, .36, 'NGHT 88', c.y1 + .076)
        for s in (-1, 1): cube(s * .68 - .03, s * .68 + .03, -2.08, -1.92, .88, 1.05, 'paint', .01)
        loft([[(x, -2.16 + .03 * (1 - abs(x)), 1.045), (x, -2.17 + .03 * (1 - abs(x)), 1.075), (x, -1.90, 1.062), (x, -1.89, 1.04)] for x in (-.80, -.6, 0, .6, .80)], 'paint', 'wing', .8); cube(-.15, .15, -2.172, -2.14, 1.052, 1.07, 'lens_red', 0)
        for q in np.linspace(.10, .86, 6): a, b = c.rear(-1, q, .03), c.rear(1, q, .03); raw('slat', [a, b, b + Vector((0, -.10, .015)), a + Vector((0, -.10, .015))], [(0, 1, 2, 3)], 'trim')  # louvres on the rear window
        for i in range(4): c.box(-1.02 + i * .055, -1.00 + i * .055, .56, .76, .004, 'black', 0)
        cube(-.30, .30, 1.0, 1.30, .80, .835, 'paint', .015); cube(-.24, .24, 1.298, 1.306, .795, .822, 'black', 0); c.pipes((.38, .48, -.38, -.48)); c.lid(.80); small('STILETTO', .07, (0, c.y0 - .070, .535), (90, 0, 0), 'trim', 'Anton.ttf', depth=.001)
    bend(n.objs, c, .13)

def van():
    c = Car([(-2.27, .98), (-2.26, 1.0), (1.15, 1.0), (1.35, .98), (2.0, .90), (2.15, .86), (2.19, .80)], (-2.24, 1.46, -2.20, .84, 1.98), .90, (1.42, -1.36), .24, .40)
    with new() as n:
        c.body(); wt = c.w * .90; b = c.w * .925
        # The box: nearly upright, so it isn't like the others' glass
        sec = lambda y, z0, z1, e=0: [(-b, y, z0), (-b + .01, y, 1.30), (-wt, y, z1 - .16), (-wt + .05, y, z1 - .05), (-wt + .18, y, z1), (0, y, z1 + .02), (wt - .18, y, z1), (wt - .05, y, z1 - .05), (wt, y, z1 - .16), (b - .01, y, 1.30), (b, y, z0)]
        loft([sec(-2.25, .95, 1.94), sec(-2.20, .95, 1.98), sec(.58, .95, 1.98), sec(.74, .95, 1.96)], 'paint', 'box', .7)
        g = [(-b + .012, .70, .97), (-wt + .012, .70, 1.86), (-.70, .84, 1.92), (.70, .84, 1.92), (wt - .012, .70, 1.86), (b - .012, .70, .97), (.80, 1.44, .96), (-.80, 1.44, .96)]; raw('shield', g, [(1, 2, 3, 4), (2, 7, 6, 3), (1, 0, 7, 2), (4, 3, 6, 5), (0, 1, 4, 5)], 'darkglass')
        for s in (-1, 1): pipe([(s * .80, 1.45, .97), (s * .705, .85, 1.925)], .028, 'paint', 1, smooth=False)
        pipe([(-.70, .85, 1.925), (.70, .85, 1.925)], .03, 'paint', 1, smooth=False); pipe([(-.78, 1.445, .985), (.78, 1.445, .985)], .012, 'trim', 1, smooth=False)
        for x in (-.55, .15): rod((x, 1.445, 1.0), (x + .5, 1.36, 1.12), .006, 'black', seg=5)
        for s in (-1, 1):
            X = lambda z: s * (np.interp(z, [.95, 1.30, 1.82], [b, b - .01, wt]) + .006); pane = lambda y0, y1, z0, z1, m='darkglass', o=0: raw('pane', (lambda v: v[::s])([(X(z0) + s * o, y0, z0), (X(z0) + s * o, y1, z0), (X(z1) + s * o, y1, z1), (X(z1) + s * o, y0, z1)]), [(0, 1, 2, 3)], m)
            pane(-.02, .66, 1.12, 1.74); pipe([(X(z), y, z) for y, z in ((-.10, .99), (-.10, 1.82), (.70, 1.82))], .005, 'trim', 1, smooth=False); pipe([(X(z), y, z) for y, z in ((-1.25, .99), (-1.25, 1.82), (-.14, 1.82))], .005, 'trim', 1, smooth=False)
            for z in (1.18, 1.46): pane(-2.1, -1.32, z, z + .018, 'trim', .001); pane(-1.16, -.20, z, z + .018, 'trim', .001)
            x = X(1.4) + s * .003; small('KOWALSKI & SONS', .15, (x, -1.16, 1.34), (90 - 3, 0, 90 * s), 'redshirt', 'Anton.ttf'); small('PLUMBING · 24 H', .095, (x, -1.16, 1.235), (90 - 3, 0, 90 * s), 'black'); cube(s * .965 - .09, s * .965 + .09, .68, .76, 1.10, 1.36, 'trim', .02); cube(s * .965 - .075, s * .965 + .075, .672, .68, 1.12, 1.34, 'chrome', 0); rod((s * .86, .74, 1.15), (s * .96, .72, 1.15), .012, 'trim', seg=6)
        c.doors([(-.10, .78)], zlow=.30); c.line_([(-1.25, .96), (-1.25, .78)]); c.strip(.60, 'trim', .03); c.wheels('steel', 0); c.bumper(1, .32, .53, 'trim', .08); c.bumper(-1, .32, .50, 'steel', .10); c.head(.60, .75, .55, .80, 1)
        y = -2.262
        for s in (-1, 1):
            raw('win', (lambda v: v[::-s])([(s * .07, y - .004, 1.20), (s * .07, y + .003, 1.76), (s * .68, y + .003, 1.76), (s * .72, y - .004, 1.20)]), [(0, 1, 2, 3)], 'darkglass'); pipe([(s * .07, y - .004, 1.20), (s * .07, y + .003, 1.76), (s * .68, y + .003, 1.76), (s * .72, y - .004, 1.20)], .009, 'trim', 1, smooth=False, closed=True)
            [cube(s * .84 - .03, s * .84 + .03, y - .012, y + .02, z, z + .09, 'trim', .006) for z in (.66, 1.05, 1.66)]; cube(min(s * .74, s * .86), max(s * .74, s * .86), y - .03, y, .745, .99, 'glow_tail', .01); cube(min(s * .74, s * .86), max(s * .74, s * .86), y - .028, y, .66, .738, 'lens_amber', .006); cube(min(s * .74, s * .86), max(s * .74, s * .86), y - .028, y, .58, .653, 'lens_white', .006)
        rod((0, y - .003, .55), (0, y + .006, 1.93), .006, 'trim', seg=5); cube(.03, .14, y - .03, y, 1.03, 1.06, 'chrome', .006); c.plate(-1, .74, '8VAN 551', y - .006); small('HOW AM I DRIVING?', .045, (-.38, y - .006, 1.10), (90, 0, 0), 'redshirt'); small('NO TOOLS LEFT OVERNIGHT', .034, (.38, y - .006, 1.10), (90, 0, 0), 'black'); c.pipes((.5,))
        for s in (-1, 1): rod((s * .55, -2.0, 2.06), (s * .55, .4, 2.06), .015, 'trim', seg=6)
        for y_ in (-1.85, -.75, .25): rod((-.62, y_, 2.055), (.62, y_, 2.055), .015, 'trim', seg=6); [rod((s * .60, y_, 2.055), (s * .66, y_, 1.94), .012, 'trim', seg=6) for s in (-1, 1)]
        for x in (-.42, -.10): rod((x, -2.35, 2.09), (x, .62, 2.09), .020, 'alloy', seg=6)
        for i in range(10): rod((-.42, -2.2 + i * .30, 2.09), (-.10, -2.2 + i * .30, 2.09), .013, 'alloy', seg=6)
        [lathe((x, -2.1, 2.10 + .0), (x, .2, 2.10), [(0, .045), (1, .045), (.99, .036), (.1, .034)], m, 20) for x, m in ((.16, 'white'), (.27, 'white'), (.38, 'copper_'))]
    bend(n.objs, c, .07)
kit.COLOURS['copper_'] = ('#b8683a', .3, 1, 0, .25)

def pickup():
    c = Car([(-2.27, .93), (-2.25, .95), (-.45, .95), (.55, .95), (.95, .94), (1.5, .915), (2.1, .86), (2.19, .82)], (-.42, 1.0, -.34, .46, 1.56), .89, (1.40, -1.36), .30, .42)
    with new() as n:
        c.body(); c.house([], 'paint', .05); c.doors([(-.36, .86)], zlow=.36); c.strip(.60, 'chrome', .02); c.patch(-2.2, 1.9, .815, .84, 'sticker', .005, 14); c.patch(-2.2, 1.9, .775, .80, 'orange', .005, 14); c.wheels('alloy', 1); c.mirrors('chrome'); c.bumper(1, .38, .58, 'chrome', .09); c.bumper(-1, .38, .56, 'chrome', .11)
        c.head(.625, .775, .52, .79, 1, 'grid'); c.tail(.64, .88, .74, .86, [(0, 1, 'glow_tail')]); cube(-.70, .70, c.y0 - .010, c.y0 + .01, .60, .90, 'paint', .01); small('BRONCHO', .19, (0, c.y0 - .012, .75), (90, 0, 0), 'white', 'Anton.ttf', depth=.001); c.plate(-1, .47, '5PKP 209', c.y0 - .125); c.pipes((.52,)); c.lid(1.02)
        # The bed: a dark hollow with things in it
        cube(-.70, .70, -2.17, -.56, .955, .985, 'trim', 0); [cube(min(s * .70, s * .80), max(s * .70, s * .80), -2.22, -.50, .95, 1.02, 'trim', .01) for s in (-1, 1)]; [cube(-.76, .76, y, y + .05, .95, 1.02, 'trim', .01) for y in (-2.23, -.54)]
        pipe([(-.68, -.50, 1.0), (-.66, -.50, 1.66), (.66, -.50, 1.66), (.68, -.50, 1.0)], .028, 'chrome', 2, smooth=False); [lathe((x, -.50, 1.72), (x, -.41, 1.72), [(0, .05), (.4, .08), (1, .085)], 'black', 20) for x in (-.45, -.15, .15, .45)]; [rod((x, -.408, 1.72), (x, -.404, 1.72), .07, 'glow_lampcar', seg=12) for x in (-.45, -.15, .15, .45)]
        for x, y in ((-.36, -1.0), (.36, -1.05)): lathe((x, y, .98), (x, y, 1.30), [(0, .20), (.1, .29), (.9, .29), (1, .20)], 'tyre', 30); lathe((x, y, 1.27), (x, y, 1.305), [(0, .20), (1, .19)], 'alloy', 24)
        cube(-.55, .05, -1.95, -1.45, .98, 1.22, 'cardboard', .01); cube(-.26, -.24, -1.952, -1.448, .98, 1.222, 'tape', 0); cube(.18, .58, -2.05, -1.5, .98, 1.18, 'red', .03); cube(.16, .60, -2.07, -1.48, 1.18, 1.22, 'white', .02); pipe([(.15, -1.4, 1.1), (-.1, -2.0, 1.24), (.3, -2.1, 1.1)], .012, 'rope', 1, smooth=False)
        c.box(c.axles[1] - .36, c.axles[1] + .36, .745, .765, .03, 'trim', .008)
    bend(n.objs, c, .07)

CARS = {'Saloon': saloon, 'Taxi': lambda: saloon('Taxi'), 'Police': lambda: saloon('Police'), 'Van': van, 'Wagon': wagon, 'Coupe': coupe, 'Pickup': pickup}
