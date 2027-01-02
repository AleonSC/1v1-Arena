"""Everything that stands in the yard, the blaster and its darts.

    python3 models.py            all of it, into Assets/Resources/SoldSeparately
    python3 models.py Blaster    only that
    ... -q                       without the pictures in work/"""
from base import *


# ---------------------------------------------------------------- the blaster and what it shoots

DRUM = (0, -0.215, 0.020)  # the middle of the drum: FoamLook.cs turns it round there


def blaster(m):
    """Its grip's top is at the origin and it looks along -y. The drum holds ten. Stance.Yard.cs knows where hands go and darts come out."""
    S = lambda out, w, mat, col, x=0.0, bev=.008, **k: m.slab(out, w, mat, col, m=Matrix(((0, 0, 1, x - w / 2), (-1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 0, 1))), bevel=bev, **k)
    body, second, dark, tip = YELLOW, ORANGE, PURPLE, ORANGE
    S([(-.13, .005), (.10, .005), (.14, .035), (.33, .035), (.35, .055), (.35, .115), (.31, .135), (-.06, .135), (-.13, .10)], .072, 'Plastic', body, bev=.013)
    S([(-.10, .03), (.08, .03), (.11, .055), (.28, .055), (.28, .088), (-.10, .088)], .080, 'Plastic', second, bev=.006)
    for s in (-1, 1):  # a flash of lightning on each side, and its screws
        S([(-.080, .040), (-.022, .049), (-.030, .062), (.066, .078), (.004, .066), (.014, .054)], .0035, 'Plastic', WHITE, x=s * .0415, bev=0)
        for y, z in ((-.09, .080), (.27, .080), (.27, .062), (-.115, .02)): m.cyl((s * .0405, -y, z), .0045, .003, 'Metal', '#8d8f96', seg=10, rot=(0, 90, 0))
        for k in range(5): m.box((s * .036, -.300 + k * .012, .108), (.004, .005, .026), 'Plastic', dark, bevel=.001)
    S([(-.045, .012), (.022, .012), (.004, -.105), (-.012, -.118), (-.062, -.112), (-.070, -.098)], .046, 'Rubber', dark, bev=.012)
    m.ring((0, -.055, -.026), .034, .0075, 'Plastic', body, rot=(0, 90, 0), seg=24, sides=8)
    m.box((0, -.045, -.018), (.012, .012, .038), 'Plastic', second, bevel=.004, part='Trigger')
    S([(-.13, .095), (-.13, .035), (-.25, -.005), (-.30, -.025), (-.315, -.02), (-.315, .10), (-.30, .108)], .040, 'Plastic', body, bev=.010); S([(-.312, -.032), (-.312, .115), (-.340, .112), (-.340, -.028)], .052, 'Rubber', dark, bev=.008)
    # the barrel, with the loud orange end that all of them have
    m.cyl((0, -.385, .088), .034, .10, 'Plastic', second, seg=28, rot=(90, 0, 0), bevel=.005); m.lathe([(.036, 0), (.043, .006), (.043, .040), (.038, .046), (.026, .046), (.026, .012), (0, .012)], 'Plastic', tip, c=(0, -.4225, .088), rot=(90, 0, 0), seg=28)
    m.cyl((0, -.436, .088), .0255, .003, 'Flat', '#17131c', seg=20, rot=(90, 0, 0))
    m.box((0, .02, .147), (.030, .15, .020), 'Plastic', dark, bevel=.004); m.box((0, -.05, .168), (.012, .018, .028), 'Plastic', second, bevel=.004)
    for s in (-1, 1): m.box((s * .012, .075, .168), (.009, .018, .028), 'Plastic', second, bevel=.003)
    # the drum, and in it whatever is left
    c = DRUM
    m.lathe([(.030, -.031), (.080, -.031), (.088, -.024), (.088, .024), (.080, .031), (.030, .031)], 'Plastic', second, c=c, rot=(90, 0, 0), seg=40, part='Drum'); m.cyl(c, .030, .072, 'Plastic', dark, seg=24, rot=(90, 0, 0), bevel=.004, part='Drum')
    for i in range(10):
        a = math.radians(90 + 36 * i); p = (math.cos(a) * .062, c[1], c[2] + math.sin(a) * .062)
        m.cyl((p[0], c[1] - .0315, p[2]), .0150, .002, 'Flat', '#3a1a10', seg=14, rot=(90, 0, 0), part='Drum')
        m.cyl((p[0], c[1] - .012, p[2]), .0125, .070, 'Rubber', BLUE, seg=12, rot=(90, 0, 0), part=f'Dart{i}'); m.ball((p[0], c[1] - .048, p[2]), (.0128, .011, .0128), 'Rubber', tip, seg=12, part=f'Dart{i}')
        q = math.radians(90 + 36 * i + 18); m.box((c[0] + math.cos(q) * .087, c[1], c[2] + math.sin(q) * .087), (.006, .040, .010), 'Plastic', dark, rot=(0, -math.degrees(q), 0), bevel=.001, part='Drum')
    # the sleeve under the barrel, for the left hand: it slides with every shot
    m.box((0, -.313, .032), (.060, .070, .026), 'Plastic', dark, bevel=.006, part='Slide')
    for k in range(4): m.box((0, -.292 - k * .014, .032), (.066, .005, .030), 'Rubber', dark, bevel=.001, part='Slide')


def dart(m):
    """As long as a finger, and a little larger than life so that one can see it coming. Its middle is at the origin."""
    m.cyl((0, .012, 0), .0165, .100, 'Rubber', BLUE, seg=16, rot=(90, 0, 0), bevel=.002)
    m.cyl((0, .0625, 0), .0075, .002, 'Flat', '#123a80', seg=12, rot=(90, 0, 0))
    m.lathe([(.0178, 0), (.0182, .014), (.013, .026), (.006, .031), (0, .032)], 'Rubber', ORANGE, c=(0, -.036, 0), rot=(90, 0, 0), seg=16)


# ---------------------------------------------------------------- toys to shoot for a power-up: Rules.cs has their size

BURST = .24


def toy(back, front, icon):
    """A price tag from a shop window, as thick as a book, with the same thing on both sides. Its middle is at the origin."""
    def star(n, out, into): return [(math.sin(math.pi * k / n) * (out if k % 2 == 0 else into), math.cos(math.pi * k / n) * (out if k % 2 == 0 else into)) for k in range(2 * n)][::-1]
    def make(m):
        flat = Matrix.Translation((0, .022, 0)) @ turn(x=90)
        m.slab(star(14, BURST, .200), .044, 'Plastic', back, m=flat, bevel=.005)
        side = Model('side')
        side.cyl((0, -.026, 0), .172, .012, 'Gloss', front, seg=40, rot=(90, 0, 0), bevel=.003); side.ring((0, -.030, 0), .174, .010, 'Plastic', WHITE, seg=40, sides=8, rot=(90, 0, 0)); icon(side)
        m.merge(side, Matrix.Identity(4)); m.merge(side, turn(z=180))
        m.cyl((0, 0, -BURST), .020, .06, 'Metal', '#c9ccd0', seg=14)
    return make


def three(m):
    for a, y in ((-26, -.052), (26, -.052), (0, -.074)):
        d = Model('d'); dart(d); m.merge(d, Matrix.Translation((0, y, -.09)) @ turn(y=a) @ Matrix.Translation((0, 0, .10)) @ turn(x=-90) @ scale(1.55), part='Body')


def more(m):
    m.text('+4', (0, -.036, .030), .20, 'Gloss', WHITE, deep=.010)
    for k in range(4): d = Model('d'); dart(d); m.merge(d, Matrix.Translation((-.066 + .044 * k, -.045, -.085)) @ turn(x=-90) @ scale(.72), part='Body')


def twice(m): m.text('x2', (0, -.036, .0), .24, 'Gloss', WHITE, deep=.012)


def drop(m):
    m.lathe([(0, -.082), (.040, -.074), (.068, -.048), (.076, -.014), (.064, .022), (.036, .066), (.012, .106), (0, .118)], 'Gloss', '#e8fbff', c=(0, -.040, -.005), seg=28, size=1)
    for s in (-1, 1): m.lathe([(0, -.082), (.040, -.074), (.068, -.048), (.076, -.014), (.064, .022), (.036, .066), (.012, .106), (0, .118)], 'Gloss', '#bfefff', c=(s * .100, -.036, -.045), seg=18, size=.42)


def tin(m, r):
    """A trash can's lid with its front along -y: ribs, a rim, a handle and a dent or two."""
    m.lathe([(0, .030), (.30 * r, .029), (.34 * r, .022), (.62 * r, .019), (.66 * r, .010), (.92 * r, .004), (r, .002), (r, -.022), (.96 * r, -.022), (.95 * r, -.004), (0, .012)], 'Metal', '#b4bac0', rot=(90, 0, 0), seg=44)
    m.tube([(-.34 * r, -.024, 0), (-.30 * r, -.060, 0), (.30 * r, -.060, 0), (.34 * r, -.024, 0)], .045 * r + .003, 'Metal', '#8b9299', seg=10, smooth_path=3)
    for k in range(8): a = math.tau * (k + .5) / 8; m.tube([(math.cos(a) * .40 * r, -.021, math.sin(a) * .40 * r), (math.cos(a) * .86 * r, -.007, math.sin(a) * .86 * r)], .006, 'Metal', '#9aa1a8', seg=6)


def lid(m): tin(m, .20)


def cover(m): c = Model('c'); tin(c, .135); m.merge(c, Matrix.Translation((0, -.032, 0)))


def pole(m):
    """One metre of it, from the grass up: the game makes it as long as it has to be."""
    m.cyl((0, 0, .5), .016, 1.0, 'Plastic', WHITE, seg=14)
    for k in range(10): m.cyl((0, 0, .05 + k * .1), .0168, .05, 'Plastic', RED, seg=14)


# ---------------------------------------------------------------- what they stand on

def mat(m):
    """Foam tiles that hook into each other, as every playroom has. The white parts take the player's colour."""
    w, d, n = 1.625, 1.05, (5, 3)
    tx, tz = 2 * w / n[0], 2 * d / n[1]
    def edge(a, b, out):
        """From a to b, with two teeth in it: out says whether they stick out or go in."""
        a, b = np.array(a), np.array(b); u = (b - a) / 5; v = np.array((u[1], -u[0])) / np.linalg.norm(u) * (.045 if out else -.045); pts = [a]
        for k in (1, 3): pts += [a + u * (k + .12), a + u * (k - .08) + v, a + u * (k + 1.08) + v, a + u * (k + .88)]
        return pts
    for i in range(n[0]):
        for j in range(n[1]):
            x, y = -w + i * tx, -d + j * tz; c = [(x, y), (x + tx, y), (x + tx, y + tz), (x, y + tz)]; pts = []
            inside = (j > 0, i < n[0] - 1, j < n[1] - 1, i > 0)
            for k in range(4): pts += edge(c[k], c[(k + 1) % 4], k < 2) if inside[k] else [np.array(c[k])]
            m.slab([tuple(p * .998) for p in pts], .026, 'Cloth', '#ffffff' if (i + j) % 2 else '#c9c9c9', m=move(z=LAWN + .004), bevel=.003, part='Team')
    star = [(math.sin(math.pi * k / 5) * (.36 if k % 2 == 0 else .155), math.cos(math.pi * k / 5) * (.36 if k % 2 == 0 else .155)) for k in range(10)][::-1]
    m.slab(star, .0025, 'Cloth', '#fff6dc', m=move(z=0.0), part='Star')


# ---------------------------------------------------------------- the yard

def tree(m, x, z, tall, wide, rnd, n=1500, col=('#3f7d25', '#6fae35', '#2f6a22')):
    """Leaves round a handful of balls, every one of them turned to the light as its ball is."""
    p0 = spot(x, LAWN, z); hub = Vector((p0.x, p0.y, tall))
    m.tube([p0, p0.lerp(hub, .45) + Vector((.05, .04, 0)), hub], [.15, .10, .06], 'Wood', '#6d4a30', seg=9, smooth_path=3)
    lumps = [(hub, wide * .72)] + [(hub + Vector((math.cos(a) * wide * .62, math.sin(a) * wide * .62, wide * (.05 + .38 * math.sin(k * 2.4)))), wide * rnd.uniform(.44, .58)) for k, a in enumerate(np.linspace(0, math.tau, 7)[:-1] + rnd.uniform(0, 1))] + [(hub + Vector((0, 0, wide * .62)), wide * .5)]
    for c, r in lumps: m.ball(c, (r * .82, r * .82, r * .74), 'Leaf', '#2f6a22', seg=14, alpha=0.0)
    total = sum(r * r for _, r in lumps); key = ('Body', 'Leaf'); out = m.bins.setdefault(key, dict(v=[], f=[], uv=[], c=[], s=[], e=set(), g=[])); normals = m.__dict__.setdefault('leaves', {})
    for c, r in lumps:
        for _ in range(int(n * r * r / total)):
            d = Vector(rnd.normal(size=3)).normalized(); d.z = d.z * .85 + .08
            if any((c + d * r - c2).length < r2 * .80 for c2, r2 in lumps if c2 is not c): continue
            p = c + d * r * rnd.uniform(.86, 1.06); a = Vector(rnd.normal(size=3)); a = (a - d * a.dot(d) * .55).normalized(); b = a.cross(d).normalized(); s = rnd.uniform(.10, .165); base = len(out['v'])
            out['v'] += [tuple(p - a * s), tuple(p + b * s * .55), tuple(p + a * s), tuple(p - b * s * .55)]; out['f'].append([base + k for k in range(4)]); hue = rgb(col[rnd.randint(3)]); k = rnd.uniform(.80, 1.18) * (.82 + .25 * d.z)
            out['c'] += [(*shade(hue, k), rnd.uniform(.3, 1.0))] * 4; out['uv'] += [(0, 0)] * 4; out['s'].append(False)
            for e in ((0, 1), (1, 2), (2, 3), (0, 3)): out['e'].add((base + e[0], base + e[1]))
            for k in range(4): normals[base + k] = d.normalized()


def fence(m, rnd, a, b, front):
    """Boards from a to b, (x, z) both; front: which way (x, z) their good side looks."""
    a, b = np.array(a, float), np.array(b, float); L = np.linalg.norm(b - a); n = int(L / .150); u = (b - a) / L; yaw = math.degrees(math.atan2(-front[0], -front[1])) + 180
    for i in range(n):
        x, z = a + u * (L * (i + .5) / n); h = 1.50 + rnd.uniform(-.012, .012); c = shade('#cf9460', rnd.uniform(.80, 1.10)); w = L / n * .47
        m.slab([(-w, 0), (w, 0), (w, h - .05), (w * .5, h), (-w * .5, h), (-w, h - .05)], .022, 'Wood', c, m=stand(x, z, LAWN, yaw) @ move(y=.0) @ turn(x=90, z=rnd.uniform(-.5, .5)))
        for y in (.30, 1.15): m.cyl(stand(x, z, LAWN, yaw) @ Vector((0, -.0235, y)), .006, .003, 'Metal', '#8a7a68', seg=6, rot=(90, 0, -(yaw)))
    mid, back = (a + b) / 2, -np.array(front) * .045
    for y in (.30, 1.15): m.box(spot(mid[0] + back[0], LAWN + y, mid[1] + back[1]), (.045 if abs(u[0]) < .5 else L, L if abs(u[0]) < .5 else .045, .09), 'Wood', '#a8713f', bevel=.004)
    for t in np.arange(0, L + .01, 2.1):
        x, z = a + u * t + back * 1.7; m.box(spot(x, LAWN + .80, z), (.095, .095, 1.60), 'Wood', '#b57d48', bevel=.006); m.box(spot(x, LAWN + 1.615, z), (.13, .13, .03), 'Wood', '#c98d56', bevel=.008)


def house(m, rnd):
    """The kids' own, behind player 1's back: the wall towards the yard, a sliding door, the kitchen window and the patio."""
    z = -FENCE_Z - .20; wide = (-FENCE_X - .12, FENCE_X + .12); W = wide[1] - wide[0]; door, win = (-1.15, 1.05), (2.35, .62)  # middle, half width
    def at_(x, y, d=0.0): return spot(x, y, z + d)
    for k in range(17):
        y = .10 + k * .165; holes = [(door[0] - door[1] - .10, door[0] + door[1] + .10)] if y < 2.12 else []
        if .82 < y < 2.02: holes.append((win[0] - win[1] - .09, win[0] + win[1] + .09))
        x = wide[0]
        for a, b in sorted(holes) + [(wide[1], None)]:
            n = max(1, round((a - x) / 1.2))
            for i in range(n): m.box(at_(x + (a - x) * (i + .5) / n, y, -.045), ((a - x) / n - .003, .09, .163), 'Flat', shade('#fff0c4', rnd.uniform(.965, 1.0)), rot=(4.5, 0, 0), smooth=1)
            x = b
    m.box(at_(0, LAWN + .02, -.03), (W, .16, .12), 'Flat', '#9a938a'); m.box(at_(0, 1.45, -.20), (W, .05, 2.9), 'Flat', '#6b5d42')
    for x in wide: m.box(at_(x, 1.40, -.02), (.12, .14, 2.86), 'Flat', WHITE, bevel=.004)
    # the door, and what one sees of the kitchen behind it
    def frame(x0, x1, y0, y1, w, d, col): 
        m.box(at_((x0 + x1) / 2, y1, d), (x1 - x0 + w, .05, w), 'Flat', col, bevel=.004); m.box(at_((x0 + x1) / 2, y0, d), (x1 - x0 + w, .05, w), 'Flat', col, bevel=.004)
        for x in (x0, x1): m.box(at_(x, (y0 + y1) / 2, d), (w, .05, y1 - y0 + w), 'Flat', col, bevel=.004)
    a, b = door[0] - door[1], door[0] + door[1]; frame(a - .05, b + .05, .02, 2.10, .10, .0, WHITE); frame(a + .02, door[0] + .04, .07, 2.04, .055, -.03, WHITE); frame(door[0] - .04, b - .02, .07, 2.04, .055, -.065, WHITE); m.box(at_(door[0] - .055, 1.02, .005), (.02, .03, .16), 'Metal', '#c8c8cc', bevel=.004)
    m.quad([at_(b, .05, -.07), at_(a, .05, -.07), at_(a, 2.06, -.07), at_(b, 2.06, -.07)], 'Pane', '#3b4a58', uv=(0, 0, 1, 1))
    c, e = win[0] - win[1], win[0] + win[1]; frame(c, e, .92, 1.94, .10, .0, WHITE); frame(c + .05, e - .05, .97, 1.43, .04, -.03, WHITE); m.box(at_(win[0], .86, .05), (win[1] * 2 + .30, .14, .04), 'Flat', WHITE, bevel=.005)
    m.quad([at_(e, .94, -.05), at_(c, .94, -.05), at_(c, 1.92, -.05), at_(e, 1.92, -.05)], 'Pane', '#4a5666', uv=(0, 0, 1, 1))
    for s in (-1, 1):  # gingham curtains
        for k in range(5): m.tube([at_(win[0] + s * (.18 + k * .095), 1.90, -.035), at_(win[0] + s * (.24 + k * .080), 1.55, -.03), at_(win[0] + s * (.33 + k * .062), 1.14 + .02 * k, -.035)], [.045, .05, .042], 'Cloth', '#e8483e' if k % 2 else '#fff4ea', seg=8, smooth_path=3, flat=.4)
    for i, x in enumerate(np.linspace(win[0] - .52, win[0] + .52, 5)):  # geraniums on the sill
        m.cyl(at_(x, .925, .065), .055, .09, 'Flat', '#c1653a', r2=.068, seg=12)
        for k in range(9): m.ball(at_(x, 1.0, .065) + Vector((rnd.uniform(-.06, .06), rnd.uniform(-.045, .045), rnd.uniform(0, .10))), rnd.uniform(.020, .034), 'Flat', ('#e23a3a', '#ff6f8e', '#3f8a35')[k % 3], seg=7)
    # a lamp by the door, the meter, a tap with the hose on it
    m.box(at_(.22, 1.72, .02), (.09, .05, .13), 'Metal', '#3a3532', bevel=.01); m.ball(at_(.22, 1.68, .09), (.055, .055, .075), 'Plastic', '#fff3cf', seg=14); m.cyl(at_(.22, 1.765, .09), .075, .03, 'Metal', '#3a3532', r2=.02, seg=16)
    # the roof's edge and its gutter
    m.box(at_(0, 2.90, .14), (W + .5, .60, .04), 'Flat', WHITE); m.box(at_(0, 2.99, .44), (W + .5, .025, .20), 'Flat', WHITE, bevel=.004); m.tube([at_(-W / 2 - .25, 2.98, .51), at_(W / 2 + .25, 2.98, .51)], .062, 'Metal', '#e9e6dc', seg=10); m.tube([at_(wide[0] + .22, 2.94, .48), at_(wide[0] + .22, 2.72, .10), at_(wide[0] + .22, .10, .06)], .035, 'Metal', '#e9e6dc', seg=8)
    for k in range(9):
        for i in range(26): x = -W / 2 - .25 + (W + .5) * (i + .5 + .5 * (k % 2)) / 26; m.box(at_(x, 3.10 + k * .10, .40 - k * .22), ((W + .5) / 26 - .008, .30, .022), 'Flat', shade('#8f4a3a', rnd.uniform(.82, 1.12)), rot=(24, 0, 0), smooth=1)
    # the patio
    for i in range(8):
        for j in range(2): m.box(spot(wide[0] + .12 + (i + .5) * (W - .24) / 8, LAWN + .006, z + .27 + j * .56), ((W - .24) / 8 - .012, .55, .05), 'Flat', shade('#c9bfae', rnd.uniform(.92, 1.05)), bevel=.008)
    m.box(spot(door[0], .02, z + .22), (1.0, .38, .012), 'Cloth', '#7a5a3a', bevel=.004); m.box(spot(door[0], .028, z + .22), (.86, .26, .004), 'Cloth', '#a8845a')


def grill(m, p):
    leg = lambda a: [p @ Vector((math.cos(a) * .15, math.sin(a) * .15, .52)), p @ Vector((math.cos(a) * .27, math.sin(a) * .27, 0))]
    for k in range(3): m.tube(leg(math.radians(90 + 120 * k)), .012, 'Metal', '#b9b9bd', seg=8)
    prof = [(math.sin(t) * .27, -math.cos(t) * .17) for t in np.linspace(.12, math.pi / 2, 8)]
    q = Model('g'); q.lathe(prof, 'Gloss', '#c22b25', seg=28); q.lathe([(.275, 0), (.285, .008), (.275, .018)], 'Metal', '#c9c9cc', seg=28); q.lathe([(.272, .018)] + [(math.cos(t) * .27, .018 + math.sin(t) * .19) for t in np.linspace(.08, math.pi / 2, 8)], 'Gloss', '#c22b25', seg=28); q.tube([(-.07, 0, .205), (-.06, 0, .25), (.06, 0, .25), (.07, 0, .205)], .013, 'Wood', '#4a2f1c', seg=8, smooth_path=3)
    m.merge(q, p @ move(z=.66)); m.box(p @ Vector((-.42, 0, .66)), (.30, .30, .018), 'Wood', '#b57d48', bevel=.004)
    for k in range(3): m.tube([p @ Vector((-.50 + k * .07, -.06, .685)), p @ Vector((-.50 + k * .07, .08, .685))], .017, 'Flat', '#b5532e', seg=8, smooth_path=0)


def swings(m, x, z, rnd):
    """An A-frame, painted like a barber's pole, with two swings. Part SwingN hangs from where FoamLook.cs has its pivot."""
    L, H, col = 1.15, 1.95, (RED, WHITE, BLUE)
    def pole(a, b, r=.032):
        a, b = Vector(a), Vector(b); n = 9
        for k in range(n): m.tube([a.lerp(b, k / n), a.lerp(b, (k + 1) / n)], r, 'Gloss', col[k % 3], seg=12, caps=k in (0, n - 1))
    pole(spot(x, H, z - L), spot(x, H, z + L), .036)
    for s in (-1, 1):
        for t in (-1, 1): pole(spot(x, H, z + s * L), spot(x + t * .62, LAWN, z + s * (L + .10)))
        m.tube([spot(x - .30, .98, z + s * (L + .05)), spot(x + .30, .98, z + s * (L + .05))], .022, 'Gloss', YELLOW, seg=10); m.ball(spot(x, H, z + s * L), .055, 'Gloss', YELLOW, seg=14)
    for i, s in enumerate((-1, 1)):
        c = z + s * .50; part = f'Swing{i}'
        for t in (-1, 1):
            for k in range(26): m.ring(spot(x, H - .04 - k * .054, c + t * .19), .013, .0035, 'Metal', '#c9ccd0', seg=8, sides=4, rot=(90, 0, 90 * (k % 2)), part=part)
        m.box(spot(x, H - 1.46, c), (.17, .44, .026), 'Gloss', (BLUE, HOT)[i], bevel=.010, part=part)


def table(m, p):
    """A picnic table with everything a commercial needs on it."""
    for k in range(5): m.box(p @ Vector((0, -.29 + k * .145, .60)), (1.50, .135, .032), 'Wood', shade('#c98f5a', (.95, 1.04, .98, 1.06, .93)[k]), rot=(0, 0, math.degrees(p.to_euler().z)), bevel=.005)
    r = math.degrees(p.to_euler().z)
    for s in (-1, 1):
        for k in (0, 1): m.box(p @ Vector((0, s * (.60 + .14 * k), .35)), (1.50, .13, .030), 'Wood', shade('#c98f5a', .9 + .1 * k), rot=(0, 0, r), bevel=.005)
        m.box(p @ Vector((s * .52, 0, .335)), (.05, 1.44, .08), 'Wood', '#a8713f', rot=(0, 0, r), bevel=.005); m.box(p @ Vector((s * .52, 0, .565)), (.05, .66, .07), 'Wood', '#a8713f', rot=(0, 0, r), bevel=.005)
        for t in (-1, 1): m.tube([p @ Vector((s * .52, t * .20, .56)), p @ Vector((s * .52, t * .52, 0))], .040, 'Wood', '#a8713f', seg=6)
    # the lemonade
    j = p @ Vector((.42, .04, .616)); m.lathe([(.062, 0), (.078, .02), (.075, .15), (.060, .19), (.064, .215)], 'Gloss', '#ffe667', c=j, seg=22); m.ring(j + Vector((.085, 0, .11)), .042, .009, 'Gloss', '#e9f3f5', rot=(90, 0, 0), seg=18); m.cyl(j + Vector((0, 0, .200)), .055, .006, 'Gloss', '#fff4a8', seg=18)
    for k, (x, y) in enumerate(((.25, -.12), (.60, -.14), (.22, .16))): g = p @ Vector((x, y, .616)); m.cyl(g + Vector((0, 0, .05)), .028, .10, 'Gloss', '#fff09a', r2=.034, seg=14); m.tube([g + Vector((.0, 0, .03)), g + Vector((.012, .006, .11)), g + Vector((.035, .010, .145))], .004, 'Plastic', (RED, HOT, BLUE)[k], seg=6)
    # the box it all came in
    q = Model('box'); q.box((0, 0, .17), (.56, .15, .34), 'Gloss', '#6a2fc0', bevel=.003); q.box((0, -.0765, .135), (.44, .004, .20), 'Gloss', '#ffe9b8', bevel=.0); 
    q.slab([(-.28, 0), (.28, 0), (.28, .085), (-.28, .045)], .003, 'Gloss', ORANGE, m=Matrix.Translation((0, -.076, .255)) @ turn(x=90)); q.text('FOAM FURY 10', (0, -.0815, .300), .060, 'Gloss', '#fff6d8', deep=.0015)
    b = Model('b'); blaster(b); q.merge(b, Matrix.Translation((-.05, -.088, .125)) @ turn(z=-90) @ scale(.52), part='Body')
    star = [(math.cos(math.pi * k / 10) * (.068 if k % 2 == 0 else .046), math.sin(math.pi * k / 10) * (.068 if k % 2 == 0 else .046)) for k in range(20)]; q.slab(star, .004, 'Gloss', '#ffe92e', m=Matrix.Translation((.215, -.079, .075)) @ turn(x=90)); q.text('10', (.215, -.0845, .085), .055, 'Gloss', RED, deep=.001); q.text('DARTS', (.215, -.0845, .050), .024, 'Gloss', RED, deep=.001)
    m.merge(q, p @ Matrix.Translation((-.32, .03, .616)) @ turn(z=8), part='Body')


def flamingo(m, p):
    m.blob([((0, .02, .50), (.075, .125, .080)), ((0, .10, .52), (0, .19, .545), .035, .012), ((0, -.07, .53), (0, -.15, .60), .034, .022), ((0, -.15, .60), (0, -.10, .70), .022, .020), ((0, -.10, .70), (0, -.13, .79), .020, .020), ((0, -.13, .79), (0, -.175, .80), .026, .024)], 'Plastic', '#ff6fa3', voxel=.012, faces=900, m=p)
    m.tube([p @ Vector((0, -.19, .80)), p @ Vector((0, -.235, .785)), p @ Vector((0, -.245, .75))], [.016, .013, .005], 'Plastic', '#2a2326', seg=8, smooth_path=2)
    for s in (-1, 1): m.tube([p @ Vector((s * .02, .02, .45)), p @ Vector((s * .025, .02, 0))], .005, 'Metal', '#8d8f96', seg=6); m.ball(p @ Vector((s * .020, -.150, .806)), .006, 'Gloss', '#141014', seg=8)


def pool(m, x, z):
    for i, c in enumerate((HOT, '#ffd23c', SKY)): m.ring(spot(x, LAWN + .072 + i * .122, z), .80, .074, 'Gloss', c, seg=56, sides=12)
    m.cyl(spot(x, LAWN + .05, z), .76, .02, 'Gloss', '#5cc9ee', seg=48)
    m.cyl(spot(x, LAWN + .275, z), .745, .004, 'Water', '#45bfe8', seg=48, part='Water')
    # a duck in it
    d = spot(x + .22, LAWN + .30, z - .18); m.ball(d, (.075, .10, .055), 'Gloss', '#ffd62e', seg=18, part='Duck'); m.ball(d + Vector((0, -.055, .085)), .052, 'Gloss', '#ffd62e', seg=16, part='Duck'); m.cyl(d + Vector((0, -.112, .078)), .020, .030, 'Gloss', ORANGE, r2=.010, seg=10, rot=(90, 0, 0), part='Duck'); m.ball(d + Vector((0, .09, .035)), (.03, .045, .03), 'Gloss', '#ffd62e', seg=10, rot=(35, 0, 0), part='Duck')
    for s in (-1, 1): m.ball(d + Vector((s * .024, -.098, .100)), .008, 'Gloss', '#141014', seg=8, part='Duck')


def ball(m, c, r):
    for i in range(6):
        bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=36, v_segments=18, radius=r)
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if int((math.degrees(math.atan2(f.calc_center_median().y, f.calc_center_median().x)) % 360) // 60) != i], context='FACES')
        m.add(bm, 'Gloss', (RED, WHITE, BLUE, WHITE, '#ffd23c', WHITE)[i], Matrix.Translation(c) @ turn(24, 38, 0), smooth=80)


def kennel(m, p):
    r = math.degrees(p.to_euler().z)
    for k in range(6):
        y = .05 + k * .09; w = .34
        for s in (-1, 1): m.box(p @ Vector((s * .34, 0, y)), (.03, .72, .086), 'Wood', shade('#d9493c', .93 + .03 * (k % 3)), rot=(0, 0, r), bevel=.004)
        for s in (-1, 1): m.box(p @ Vector((s * .255, -.35, y)), (.17, .03, .086), 'Wood', shade('#d9493c', .95 + .03 * (k % 2)), rot=(0, 0, r), bevel=.004)
    m.slab([(-.355, 0), (.355, 0), (0, .34)], .03, 'Wood', '#d9493c', m=p @ Matrix.Translation((0, -.335, .545)) @ turn(x=90)); m.box(p @ Vector((0, .33, .30)), (.68, .03, .56), 'Wood', '#a83429', rot=(0, 0, r)); m.box(p @ Vector((0, -.05, .28)), (.62, .5, .54), 'Flat', '#1a1210', rot=(0, 0, r))
    for s in (-1, 1):
        for k in range(4): t = (k + .5) / 4; m.merge(_board(.90, .135, '#f4efe2'), p @ Matrix.Translation((s * (.44 * (1 - t) + .005), 0, .545 + .39 * t)) @ turn(y=s * 43))
    m.text('REX', p @ Vector((0, -.372, .66)), .12, 'Wood', WHITE, deep=.006, rot=(90, 0, r)); m.lathe([(.11, 0), (.10, .055), (.085, .055), (.08, .02), (0, .02)], 'Gloss', BLUE, c=p @ Vector((.42, -.50, 0)), seg=20)


def _board(long, wide, col):
    b = Model('b'); b.box((0, 0, 0), (wide, long, .022), 'Wood', col, bevel=.004); return b


def neighbours(m, rnd):
    """What looks over the fence: another house, and its roof with an aerial."""
    p = stand(-2.6, 13.6, 0, 180); m.box(p @ Vector((0, 0, 1.7)), (6.4, 4, 3.4), 'Flat', '#9fc4c9'); m.slab([(-3.6, 0), (3.6, 0), (0, 2.1)], 4.6, 'Flat', '#8a4b3b', m=p @ Matrix.Translation((0, 2.3, 3.35)) @ turn(x=90)); m.slab([(-3.05, 0), (3.05, 0), (0, 1.74)], .1, 'Flat', '#b4d3d6', m=p @ Matrix.Translation((0, -2.24, 3.40)) @ turn(x=90))
    for x in (-1.5, 1.5): m.box(p @ Vector((x, -2.02, 2.2)), (1.0, .06, 1.1), 'Flat', WHITE); m.box(p @ Vector((x, -2.05, 2.2)), (.84, .04, .94), 'Gloss', '#5b7d92'); m.box(p @ Vector((x, -2.08, 2.2)), (.05, .03, .94), 'Flat', WHITE)
    m.cyl(p @ Vector((0, -2.32, 4.25)), .24, .05, 'Flat', WHITE, rot=(90, 0, 0), seg=24); m.box(p @ Vector((1.7, .2, 5.2)), (.6, .6, 1.4), 'Flat', '#a5563b')
    a = p @ Vector((-.9, 0, 5.2)); m.tube([a, a + Vector((0, 0, 1.6))], .02, 'Metal', '#8d8f96', seg=6)
    for k in range(6): m.tube([a + Vector((-.45 + .05 * k, -.4 + .16 * k, 1.5)), a + Vector((.45 - .05 * k, -.4 + .16 * k, 1.5))], .010, 'Metal', '#8d8f96', seg=5)
    m.tube([a + Vector((0, -.45, 1.5)), a + Vector((0, .5, 1.5))], .012, 'Metal', '#8d8f96', seg=5)
    # a pole with the wires that every street like this one has
    q = spot(7.6, 0, 11.5); m.tube([q, q + Vector((0, 0, 6.6))], .10, 'Wood', '#6d4a30', seg=8); m.box(q + Vector((0, 0, 6.1)), (1.7, .10, .12), 'Wood', '#6d4a30')
    for s in (-.7, 0, .7): m.tube([q + Vector((s, 0, 6.2)) + Vector((t * 24, -t * 3, -4 * t * (1 - t) * 1.1)) for t in np.linspace(0, 1, 13)], .012, 'Rubber', '#2a2326', seg=4)


def yard(m):
    rnd = np.random.RandomState(11); F = FENCE_Z + .05; X = FENCE_X + .05
    fence(m, rnd, (-X, F), (X, F), (0, -1)); fence(m, rnd, (-X, -F), (-X, F), (1, 0)); fence(m, rnd, (X, -F), (X, F), (-1, 0))
    house(m, rnd); neighbours(m, rnd)
    pool(m, -3.05, .55); ball(m, spot(-2.35, LAWN + .19, 2.45), .19); swings(m, 3.35, 1.55, rnd); table(m, stand(3.35, -2.75, LAWN, 78)); grill(m, stand(-3.55, -5.55, .0, 160)); kennel(m, stand(-3.55, 5.35, LAWN, 150))
    flamingo(m, stand(-4.05, -1.75, LAWN, 110)); flamingo(m, stand(-3.75, -2.35, LAWN, 60)); flamingo(m, stand(3.95, 4.9, LAWN, 215))
    # the cooler, the hose and the sprinkler, somebody's skateboard, a bucket, a bat and a ball
    c = stand(-3.75, 2.75, LAWN, 68); r = math.degrees(c.to_euler().z); m.box(c @ Vector((0, 0, .17)), (.52, .34, .34), 'Plastic', RED, rot=(0, 0, r), bevel=.025); m.box(c @ Vector((0, 0, .375)), (.545, .365, .075), 'Plastic', WHITE, rot=(0, 0, r), bevel=.02); m.tube([c @ Vector((-.27, 0, .27)), c @ Vector((-.31, -.13, .24)), c @ Vector((-.31, .13, .24)), c @ Vector((-.27, 0, .27))], .010, 'Plastic', WHITE, seg=6)
    m.tube([spot(x, LAWN + .014, z) for x, z in ((.62, -6.45), (.9, -5.7), (2.0, -5.0), (2.35, -3.9), (1.75, -1.9), (2.05, .1), (1.75, 1.9), (2.15, 3.5), (1.75, 4.55))], .015, 'Rubber', '#2fae4a', smooth_path=8, seg=7)
    s = spot(1.75, LAWN, 4.62); m.cyl(s + Vector((0, 0, .02)), .10, .03, 'Plastic', YELLOW, seg=20, bevel=.006); m.cyl(s + Vector((0, 0, .075)), .022, .09, 'Metal', '#c79a3a', seg=12); m.tube([s + Vector((-.13, 0, .125)), s + Vector((.13, 0, .125))], .012, 'Metal', '#c79a3a', seg=8)
    p = stand(2.55, 3.75, LAWN, 24); r = math.degrees(p.to_euler().z); m.slab([(math.cos(a) * .09 + (0), math.sin(a) * .09 + (.24 if math.sin(a) > 0 else -.24)) for a in np.linspace(0, math.tau, 25)[:-1]], .012, 'Wood', HOT, m=p @ move(z=.075), bevel=.004)
    for y in (-.17, .17):
        m.box(p @ Vector((0, y, .055)), (.12, .03, .02), 'Metal', '#b9b9bd', rot=(0, 0, r))
        for t in (-.075, .075): m.cyl(p @ Vector((t, y, .030)), .030, .032, 'Gloss', YELLOW, rot=(0, 90, r), seg=14)
    b = spot(-2.05, LAWN, -4.35); m.lathe([(.085, 0), (.115, .19), (.122, .19), (.122, .20), (.105, .20), (.08, .03), (0, .03)], 'Gloss', RED, c=b, seg=22); m.ring(b + Vector((.02, .125, .115)), .115, .005, 'Metal', '#d0d0d4', rot=(115, 0, 0), seg=24, arc=180); m.tube([b + Vector((.24, .05, .012)), b + Vector((.40, .18, .012))], [.016, .034], 'Gloss', BLUE, seg=10)
    m.tube([spot(-1.95, LAWN + .035, 5.35), spot(-2.30, LAWN + .035, 5.0), spot(-2.6, LAWN + .028, 4.7)], [.034, .026, .014], 'Plastic', YELLOW, seg=12, smooth_path=3); m.ball(spot(-1.70, LAWN + .045, 5.1), .045, 'Plastic', WHITE, seg=14)
    # a tyre on a rope belongs to the tree; bushes along the house and the fence
    for x, z, k in ((-4.15, -4.6, .34), (-4.2, -3.9, .28), (4.15, -5.1, .40), (4.2, 6.0, .32), (.55, 6.12, .30), (1.15, 6.15, .26), (-1.1, 6.15, .27)): bush(m, x, z, k, rnd)
    for x, z, h, w in ((-6.6, 8.6, 2.9, 1.35), (.9, 9.4, 3.1, 1.45), (4.4, 8.7, 2.7, 1.2), (-6.9, 2.6, 2.8, 1.3), (-7.2, -2.6, 3.2, 1.5), (7.4, 5.0, 2.9, 1.35), (7.3, -.8, 2.4, 1.15), (7.2, -5.4, 3.0, 1.3)): tree(m, x, z, h, w, rnd)


def bush(m, x, z, r, rnd):
    c = spot(x, LAWN + r * .62, z); m.ball(c, (r * .86, r * .80, r * .72), 'Leaf', '#2c6320', seg=12, alpha=0.0); out = m.bins['Body', 'Leaf']; normals = m.__dict__.setdefault('leaves', {})
    for _ in range(260):
        d = Vector(rnd.normal(size=3)).normalized(); d.z = abs(d.z) * 1.0 - .25; p = c + Vector((d.x * r, d.y * r * .93, d.z * r * .85)) * rnd.uniform(.9, 1.08); a = Vector(rnd.normal(size=3)).normalized(); b = a.cross(d).normalized(); s = rnd.uniform(.028, .050); base = len(out['v'])
        out['v'] += [tuple(p - a * s), tuple(p + b * s * .5), tuple(p + a * s), tuple(p - b * s * .5)]; out['f'].append([base + k for k in range(4)]); bloom = rnd.rand() < .07; hue = shade((HOT, '#ffd23c', WHITE)[rnd.randint(3)] if bloom else ('#3f8a2c', '#58a238', '#2f7024')[rnd.randint(3)], rnd.uniform(.85, 1.12))
        out['c'] += [(*hue, rnd.uniform(.3, 1))] * 4; out['uv'] += [(0, 0)] * 4; out['s'].append(False)
        for e in ((0, 1), (1, 2), (2, 3), (0, 3)): out['e'].add((base + e[0], base + e[1]))
        for k in range(4): normals[base + k] = d.normalized()


ALL = {'Yard': yard, 'Blaster': blaster, 'Dart': dart, 'Mat': mat, 'Pole': pole, 'Lid': lid,
       'ToyTriple': toy(ORANGE, PURPLE, three), 'ToyAmmo': toy(YELLOW, '#3f9a1e', more), 'ToyDouble': toy(YELLOW, HOT, twice), 'ToySprinkler': toy(WHITE, '#1787d8', drop), 'ToyLid': toy(YELLOW, RED, cover)}


def made(name):
    """As a Model, with how open to the sky it is in its vertex alpha."""
    m = Model(name); ALL[name](m)
    for (_, mat), b in m.bins.items():
        if name == 'Dart' or mat == 'Pane': b['c'] = [(*c[:3], 1.0) for c in b['c']]
    if name != 'Dart': openness([m], rays=40 if name == 'Yard' else 64, far=1.6 if name == 'Yard' else .10)
    return m


def objects(m):
    """Into Blender. Leaves are lit as the ball they sit on: that is what their normals say."""
    root, obs = m.objects()
    for o in obs:
        if o.name.split('.')[0].endswith('_Leaf') and getattr(m, 'leaves', None):
            me = o.data; n = [tuple(v.normal) for v in me.vertices]
            for i, d in m.leaves.items(): n[i] = tuple(d)
            me.normals_split_custom_set_from_vertices(n)
    return root, obs


if __name__ == '__main__':
    for name in [a for a in sys.argv[1:] if a[0] != '-'] or ALL:
        kit.clear(); m = made(name); root, obs = objects(m); kit.export(name, [root] + obs)
        print(name, 'triangles', m.faces(), 'parts', sorted('_'.join(k) for k in m.bins), os.path.getsize(os.path.join(OUT, name + '.fbx')) // 1024, 'KB', flush=True)
        if '-q' in sys.argv: continue
        if name != 'Yard': kit.picture(os.path.join(WORK, name + '.png'), obs, (760, 520), samples=12, view=(1, -.6, 0.35) if name == 'Blaster' else (.5, -1, .6)); continue
