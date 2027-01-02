"""python paper.py [size .5] [samples 24]: the whole well at once, cut out of paper, with a lamp behind it -> $WELL_WORK/paper.png (and paper.json), for finish.py

Every sheet is drawn flat (x to the right, y up, 16 by 9) and cut a little thick; the further back a sheet, the nearer it is to the lamp, and the paler its paper."""
import os, sys, json, math, random, time
import numpy as np, bpy
from shapely.geometry import Polygon, LineString, Point, box, MultiPolygon
from shapely.ops import unary_union as join
from shapely.affinity import rotate, scale, translate
OUT = os.environ.get('WELL_WORK', '/tmp/well'); os.makedirs(OUT, exist_ok=True)
W, H, MX, WY = 16., 9., 7.6, 7.05   # the picture, the middle of the well, and where the ground is
HALF, SHUT = 1.95, .50              # how wide the well is, how far the lid has come
rgb = lambda h: tuple(int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)); lin = lambda c: tuple(x / 12.92 if x < .04045 else ((x + .055) / 1.055) ** 2.4 for x in c)
V = lambda *a: np.array(a, float)


# ------------------------------------------------------------------ scissors

def line(p, w, cap=1): return LineString([tuple(q) for q in p]).buffer(w, cap_style=cap, join_style=1)
def soft(s, r): return s.buffer(r).buffer(-2 * r).buffer(r)
def limb(pts, rad, n=16):
    """A strip that gets thinner, round at both ends."""
    o = []; pts = [V(*p) for p in pts]
    for (a, b, r, q) in zip(pts, pts[1:], rad, rad[1:]): o.append(join([Point(a).buffer(r), Point(b).buffer(q)]).convex_hull)
    return join(o)
def curve(pts, n=14):
    P = np.array(pts, float); Q = np.concatenate([[2 * P[0] - P[1]], P, [2 * P[-1] - P[-2]]]); o = []
    for i in range(len(P) - 1):
        for t in np.linspace(0, 1, n, endpoint=i == len(P) - 2): a, b, c, d = Q[i:i + 4]; o.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.array(o)
def taper(pts, r0, r1, n=14): c = curve(pts, n); k = len(c); return limb(c, [r0 + (r1 - r0) * i / (k - 1) for i in range(k)])
def wave(seed, amp, f):
    r = random.Random(seed); ph = [(r.uniform(0, 6.3), r.uniform(.7, 1.3) * f * 1.9 ** i, amp * .52 ** i) for i in range(4)]; return lambda t: sum(a * math.sin(t * w + p) for p, w, a in ph)


class Sheets:
    def __init__(s): s.mats = {}; s.n = 0
    def paper(s, c, through=.5, glow=0.):
        k = (c, through, glow)
        if k in s.mats: return s.mats[k]
        m = bpy.data.materials.new('paper'); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; N.remove(N['Principled BSDF']); out = N['Material Output']; g = N.new('ShaderNodeNewGeometry'); tex = N.new('ShaderNodeTexNoise'); tex.inputs['Scale'].default_value = 34; tex.inputs['Detail'].default_value = 8; tex.inputs['Roughness'].default_value = .7; L.new(g.outputs['Position'], tex.inputs['Vector'])
        r = N.new('ShaderNodeMapRange'); r.inputs[1].default_value, r.inputs[2].default_value, r.inputs[3].default_value, r.inputs[4].default_value = .3, .7, .86, 1.10; L.new(tex.outputs[0], r.inputs[0]); mx = N.new('ShaderNodeVectorMath'); mx.operation = 'SCALE'; mx.inputs[0].default_value = lin(rgb(c)); L.new(r.outputs[0], mx.inputs['Scale'])
        b = N.new('ShaderNodeBump'); b.inputs['Strength'].default_value = .35; b.inputs['Distance'].default_value = .012; L.new(tex.outputs[0], b.inputs['Height']); d, t, mix = N.new('ShaderNodeBsdfDiffuse'), N.new('ShaderNodeBsdfTranslucent'), N.new('ShaderNodeMixShader'); mix.inputs[0].default_value = through
        for q in (d, t): L.new(mx.outputs[0], q.inputs[0]); L.new(b.outputs[0], q.inputs['Normal'])
        L.new(d.outputs[0], mix.inputs[1]); L.new(t.outputs[0], mix.inputs[2]); last = mix
        if glow: e = N.new('ShaderNodeEmission'); e.inputs[1].default_value = glow; L.new(mx.outputs[0], e.inputs[0]); a = N.new('ShaderNodeAddShader'); L.new(mix.outputs[0], a.inputs[0]); L.new(e.outputs[0], a.inputs[1]); last = a
        L.new(last.outputs[0], out.inputs[0]); m.cycles.emission_sampling = 'NONE'; s.mats[k] = m; return m
    def cut(s, shape, far, c, through=.5, thick=.022, glow=0., name='sheet'):
        """far: how far behind the front sheet."""
        shape = shape.simplify(.0025); cu = bpy.data.curves.new(name, 'CURVE'); cu.dimensions = '2D'; cu.fill_mode = 'BOTH'; cu.extrude = thick / 2; cu.bevel_depth = 0
        for p in (shape.geoms if hasattr(shape, 'geoms') else [shape]):
            if p.is_empty or p.area < 1e-5: continue
            for ring in [p.exterior, *p.interiors]: q = np.array(ring.coords)[:-1]; sp = cu.splines.new('POLY'); sp.points.add(len(q) - 1); sp.points.foreach_set('co', np.c_[q, 0 * q[:, 0], 0 * q[:, 0] + 1].astype(np.float32).ravel()); sp.use_cyclic_u = True
        cu.materials.append(s.paper(c, through, glow)); o = bpy.data.objects.new(name, cu); bpy.context.scene.collection.objects.link(o); o.location = (0, 0, -far); return o


# ------------------------------------------------------------------ what's in the ground

def bone(l=.7, r=.045): return soft(join([box(-l / 2, -r, l / 2, r)] + [Point(x * l / 2, y * r * 1.25).buffer(r * 1.45) for x in (-1, 1) for y in (-1, 1)]), .012)
def skull(k=1.):
    s = join([Point(0, .07).buffer(.21), box(-.115, -.22, .115, 0).buffer(.02)]); s = soft(s, .02)
    for x in (-.085, .085): s = s.difference(scale(Point(x, .03).buffer(.058), 1, 1.12))
    s = s.difference(Polygon([(-.022, -.075), (.022, -.075), (0, -.02)])); s = s.difference(join([box(x - .007, -.25, x + .007, -.145) for x in (-.06, -.02, .02, .06)])); return scale(s, k, k, origin=(0, 0))
def ribs():
    o = [taper([(0, .55), (.02, .2), (0, -.35)], .035, .03)]
    for i in range(5):
        y = .42 - i * .15; w = .30 - .03 * abs(i - 1.5)
        for x in (-1, 1): o.append(taper([(0, y), (x * w * .8, y + .03), (x * w, y - .10), (x * w * .55, y - .17)], .026, .014))
    return join(o)
def coffin(): a = Polygon([(-.20, .95), (.20, .95), (.38, .48), (.22, -.85), (-.22, -.85), (-.38, .48)]); return a.difference(a.buffer(-.055)).union(box(-.03, .08, .03, .68)).union(box(-.14, .42, .14, .48))
def key(): return join([Point(0, .22).buffer(.12).difference(Point(0, .22).buffer(.06)), box(-.022, -.3, .022, .12), box(0, -.3, .11, -.25), box(0, -.2, .085, -.155)])
def bucket(): return join([Polygon([(-.2, .17), (.2, .17), (.145, -.2), (-.145, -.2)]), line(curve([(-.19, .15), (-.12, .42), (.12, .42), (.19, .15)]), .014)])
def shoe(): return soft(Polygon([(-.16, .12), (-.02, .12), (.01, .0), (.20, -.04), (.22, -.12), (-.16, -.12)]), .02)
def at(s, x, y, a=0, k=1): return translate(scale(rotate(s, a, origin=(0, 0)), k, k, origin=(0, 0)), x, y)


def root(r, p, a, l, w, out):
    q = [V(*p)]; n = 7
    for i in range(n): a += r.uniform(-.42, .42); a = a * .9 + (-1.57) * .1; q.append(q[-1] + V(math.cos(a), math.sin(a)) * l / n)
    out.append(taper(q, w, w * .16, 5))
    if w > .022:
        for i in (2, 3, 5): root(r, q[i], a + r.choice((-1, 1)) * r.uniform(.5, 1.0), l * r.uniform(.35, .6), w * .55, out)
def roots(x, y, seed, n=5, l=2.2, w=.075, spread=1.1): r = random.Random(seed); o = []; [root(r, (x + (i - n / 2) * .10, y), -1.57 + (i - (n - 1) / 2) * spread / n * 2, l * r.uniform(.7, 1.1), w, o) for i in range(n)]; return join(o)
def tree(r, p, a, l, w, o):
    q = V(*p) + V(math.cos(a), math.sin(a)) * l; m = (V(*p) + q) / 2 + V(r.uniform(-.1, .1), r.uniform(-.05, .05)) * l; o.append(taper([p, m, q], w, w * .62, 6))
    if w > .010: [tree(r, q, a + s * r.uniform(.25, .75), l * r.uniform(.62, .82), w * .60, o) for s in (-1, 1)]


# ------------------------------------------------------------------ the two of you, and it

def climber(J, k=1.0):
    """J: where everything is. Gives (sheet, paper) from the back to the front."""
    g = lambda n: V(*J[n]); far = {}; o = []
    coat = lambda s: limb([g('sh' + s), g('el' + s), g('wr' + s)], [.135, .105, .085]); leg = lambda s: limb([g('hip') + V(0, -.02), g('kn' + s), g('an' + s)], [.165, .125, .088])
    def hand(s): w, a = g('wr' + s), math.radians(J['ha' + s]); u, v = V(math.cos(a), math.sin(a)), V(-math.sin(a), math.cos(a)); return join([limb([w, w + u * .13], [.062, .070])] + [limb([w + u * .12 + v * (i - 1.5) * .034, w + u * (.235 - .012 * abs(i - 1.5)) + v * (i - 1.5) * .046], [.021, .016]) for i in range(4)] + [limb([w + u * .05 - v * .05 * J.get('th', 1), w + u * .13 - v * .115 * J.get('th', 1)], [.023, .017])])
    def foot(s): a, t = g('an' + s), math.radians(J['fo' + s]); return translate(rotate(soft(Polygon([(-.09, .07), (.06, .07), (.10, -.01), (.27, -.05), (.29, -.13), (-.10, -.13)]), .022), math.degrees(t), origin=(0, 0)), *a) if J['face'] > 0 else translate(rotate(scale(soft(Polygon([(-.09, .07), (.06, .07), (.10, -.01), (.27, -.05), (.29, -.13), (-.10, -.13)]), .022), -1, 1, origin=(0, 0)), math.degrees(t), origin=(0, 0)), *a)
    body = soft(join([limb([g('hip'), (g('hip') + g('neck')) / 2, g('neck') + V(0, -.16)], [.20, .215, .20]), limb([g('neck') + V(0, -.15), g('neck')], [.15, .09])]), .03); hd = g('head'); f = J['face']
    face = join([scale(Point(hd).buffer(.20), .95, 1.08), limb([g('neck') + V(0, -.02), hd], [.075, .085]), Point(hd + V(f * .185, -.03)).buffer(.042)]); hair = scale(Point(hd + V(-f * .035, .055)).buffer(.222), 1.0, 1.0).difference(Polygon([hd + V(f * .03, .07), hd + V(f * .5, .12), hd + V(f * .5, -.5), hd + V(-f * .05, -.5), hd + V(-f * .05, -.06)]))
    hood = soft(join([limb([g('neck') + V(-f * .16, -.03), g('neck') + V(-f * .05, .07)], [.11, .09])]), .02)
    return [('B', coat('B'), 'coat2'), ('B', leg('B'), 'legs2'), ('B', hand('B'), 'skin2'), ('B', foot('B'), 'shoe2'), ('M', leg('F'), 'legs'), ('M', foot('F'), 'shoe'), ('M', body, 'coat'), ('M', face, 'skin'), ('N', hair, 'hair'), ('N', hood, 'coat2'), ('N', hand('F'), 'skin'), ('N', coat('F'), 'coat')]


def claw(w, a, k=1., spread=.34, bend=.5, side=1):
    """A hand with too much finger on it, flat as paper."""
    w = V(*w); o = [limb([w, w + V(math.cos(a), math.sin(a)) * .24 * k], [.075 * k, .12 * k])]; p = w + V(math.cos(a), math.sin(a)) * .24 * k
    for i in range(4):
        b = a + (i - 1.5) * spread; q = [p + V(-math.sin(a), math.cos(a)) * (i - 1.5) * .060 * k]
        for j, l in enumerate((.30, .26, .24)): q.append(q[-1] + V(math.cos(b), math.sin(b)) * l * k * (1 - .10 * abs(i - 1.5))); b -= side * bend * (.7 if j else .5)
        o.append(limb(q, [.044 * k, .036 * k, .028 * k, .004 * k])); o += [Point(x).buffer(.046 * k) for x in q[1:2]]
    b = a + side * 1.25; q = [w + V(math.cos(a), math.sin(a)) * .08 * k]; [q.append(q[-1] + V(math.cos(b - side * j * .35), math.sin(b - side * j * .35)) * .24 * k) for j in range(2)]; o.append(limb(q, [.05 * k, .036 * k, .004 * k])); return soft(join(o), .006)
def longarm(P, r=(.13, .10, .085, .07, .06)): r = list(r)[:len(P)]; return soft(join([limb(P, r)] + [Point(p).buffer(q * 1.38) for p, q in zip(P[1:-1], r[1:])]), .03)


def main(k=.5, n=24):
    bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; s.world = bpy.data.worlds.new('w'); s.world.use_nodes = True; bg = s.world.node_tree.nodes['Background']; bg.inputs[0].default_value = (*lin(rgb('#9fc2e6')), 1); bg.inputs[1].default_value = .10; s.render.engine = 'CYCLES'; s.view_settings.view_transform = 'Standard'
    S = Sheets(); r = random.Random(2); full = box(-1.5, -1.5, W + 1.5, H + 1.5); bottom = -.9
    tone = ('#4f97a0', '#3a7c8c', '#2a6276', '#1d4a5f', '#123247'); gap = (.00, .20, .46, .80, 1.22); deep = (1.95, 1.50, 1.05, .60, .12); tops = (WY + .02, WY - .02, WY - .10, WY - .24, WY - .46); things = [[] for _ in range(5)]
    things[4] += [at(skull(1.7), 2.55, 1.30, 14), at(bone(1.2), 1.15, 2.15, 24), at(coffin(), 1.75, 4.15, -14, 1.25), at(key(), 3.45, 3.15, -24, 1.25), at(shoe(), 3.35, 5.55, 12, 1.3), at(bone(.8), .75, .75, -30), at(ribs(), 14.05, 1.75, 62, 1.5), at(skull(1.25), 12.75, 1.25, -18), at(bone(1.1), 12.35, 2.75, 30), at(bucket(), 15.3, 2.75, 24, 1.3), roots(14.32, WY - .63, 6, 5, 2.3, .070, 1.25)]
    rr = random.Random(11); veins = [[] for _ in range(5)]
    for j in range(5):  # a few thin cracks of light between the strata
        for side in (-1, 1):
            for y in (1.5 + .5 * j, 3.6 + .25 * j, 5.5 - .2 * j):
                x0 = MX + side * (HALF + gap[j] + .55 + rr.uniform(0, .5)); w = wave(rr.random() * 99, .10, 1.6); xs = np.linspace(0, rr.uniform(1.4, 3.2), 24); (veins[j] if j == 4 and abs(y - 3.5) > 9 else []).append(limb([(x0 + side * q, y + w(q)) for q in xs], [.004 + .020 * math.sin(math.pi * i / 23) for i in range(24)]))
    far = [2.3, *deep]; seen = join(things[4]); shine = lambda j: scale(seen, *[(17 + far[j + 1]) / (17 + deep[4])] * 2, origin=(W / 2, H / 2)).buffer(.03 * (4 - j))  # what has to be cut out of sheet j, too, so the lamp gets through
    # from the lamp forwards: sky, hills, then five sheets of ground, each with a narrower strip of it
    S.cut(full, 3.1, '#f3ead0', .8, name='back')
    moon = Point(8.78, 8.02).buffer(.70, 64); sky = box(-1.5, WY - .1, W + 1.5, H + 1.5).difference(moon).difference(join([at(Polygon([(math.cos(a) * q, math.sin(a) * q) for a, q in zip(np.arange(8) * math.pi / 4, (1, .3) * 4)]), x, y, 0, z) for x, y, z in ((1.1, 8.45, .07), (2.7, 7.95, .05), (4.9, 8.72, .05), (7.35, 8.75, .045), (10.6, 8.2, .06), (12.3, 8.5, .07), (12.9, 7.75, .05), (15.1, 8.55, .06))])); S.cut(sky, 2.7, '#3f6f92', .42, name='sky')
    S.cut(join([Point(8.78 + x, 8.02 + y).buffer(q) for x, y, q in ((-.24, .22, .17), (.20, .30, .09), (.28, -.10, .20), (-.16, -.28, .12), (.02, .02, .06), (-.44, -.06, .08), (.12, -.44, .08))]), 2.98, '#f0e8d4', .5, name='craters')
    w1, w2 = wave(3, .20, .8), wave(8, .16, 1.1); hill = lambda w, y: Polygon([(-1.5, 0)] + [(x, y + w(x)) for x in np.linspace(-1.5, W + 1.5, 160)] + [(W + 1.5, 0)]); hole = lambda g, wob_=None, lo=bottom: Polygon([(MX - HALF - g - (wob_(y) if wob_ else 0), y) for y in np.linspace(lo, H + 2, 130)] + [(MX + HALF + g + (wob_(y + 40) if wob_ else 0), y) for y in np.linspace(H + 2, lo, 130)])
    S.cut(hill(w1, WY + .38).difference(hole(-.25)).difference(shine(-1)), 2.3, '#2c5a78', .40, name='hills')
    # the back of the well: stones with light in the joints, paler towards the top
    y = bottom; i = 0
    while y < WY - .1:
        h = r.uniform(.30, .40); x = MX - HALF - .8 + r.uniform(-.3, 0); row = []
        while x < MX + HALF + .8: wd = r.uniform(.42, .78); row.append(box(x + .05, y + .05, x + wd - .022, y + h - .022).buffer(.03)); x += wd
        t = max(0., min(1., (y - .3) / (WY - .6))); c = '#%02x%02x%02x' % tuple(int(255 * (a + (b - a) * t ** 1.2)) for a, b in zip(rgb('#1d5a63'), rgb('#9fd0c4'))); S.cut(join([b for b in row if r.random() > .05]), 2.35 + r.uniform(-.03, .03), c, .50, name='stones'); y += h
    S.cut(box(MX - HALF - 1, bottom, MX + HALF + 1, WY - .05), 2.62, '#bfe0c8', .75, name='light')
    for j in range(5):
        w = wave(20 + j, .05 + .05 * j, 1.7); g = hill(wave(40 + j, .07 + .03 * j, .9), tops[j]); g = join([g.intersection(box(-1.5, 0, W + 1.5, H)), box(-1.5, bottom, W + 1.5, 1)]); g = g.difference(hole(gap[j], w)); g = g.difference(shine(j))
        
        S.cut(g, deep[j], tone[j], .30 if j < 4 else .16, name='ground')
    tufts = join([Polygon([(x - .035, WY - .6), (x + .035, WY - .6), (x + q, WY - .46 + wave(44, .19, .9)(x) + l)]) for x in np.arange(-1, W + 1, .075) for l, q in [(rr.uniform(.10, .34), rr.uniform(-.10, .10))] if abs(x - MX) > HALF + 1.15]); S.cut(tufts, .22, tone[4], .18, name='grass')
    o = []; tree(random.Random(9), (14.42, WY - .35), 1.68, .62, .15, o); S.cut(join(o), .95, '#0b1d2b', .15, name='tree')
    # its mouth: a low wall on both sides, two posts and a roof you can't see, and the lid
    for side in (-1, 1):
        b = join([(lambda a, b: box(min(a, b), WY - .58 + i * .235 + .035, max(a, b), WY - .58 + (i + 1) * .235 - .035).buffer(.025))(MX + side * (HALF + .62 + .08 * (i % 2)), MX + side * (HALF - .06 + .05 * (i % 2))) for i in range(5)]); S.cut(b, 1.28, '#3a7c8c', .25, name='curb')
    lx = MX - HALF - .35; l1 = MX - HALF + 2 * HALF * SHUT; S.cut(join([box(lx - 1.3, WY + .60, l1, WY + .745)] + [box(x, WY + .52, x + .16, WY + .62) for x in (lx - .7, l1 - .6)]), 1.22, '#16323f', .12, name='lid')
    # somebody leans on it
    px, py = lx - 1.35, WY + .15; man = join([limb([(px - .95, py - .65), (px - .78, py - .1), (px - .50, py + .30)], [.085, .10, .15]), limb([(px - .55, py - .65), (px - .22, py - .18), (px - .48, py + .28)], [.085, .10, .15]), limb([(px - .48, py + .30), (px - .12, py + .86)], [.20, .17]), limb([(px - .10, py + .86), (px + .10, py + .62), (px + .32, py + .60)], [.10, .075, .05]), Point(px + .10, py + 1.10).buffer(.155), limb([(px - .14, py + 1.16), (px + .36, py + 1.21)], [.028, .024]), Polygon([(px - .06, py + 1.17), (px + .26, py + 1.20), (px + .22, py + 1.47), (px - .04, py + 1.44)])]); coat = Polygon([(px - .30, py + .85), (px + .02, py + .72), (px - .22, py + .02), (px - .44, py - .42), (px - .92, py - .30), (px - .66, py + .30)]); S.cut(soft(join([man, coat]), .02), 1.12, '#0a1b28', .10, name='somebody')
    # the water, and what lives in it
    for d, y, c, sd in ((2.1, .98, '#3f9a98', 1), (1.72, .74, '#256f78', 2), (1.30, .46, '#164c58', 3)): wv = wave(60 + sd, .055, 3.2); S.cut(Polygon([(MX - HALF - 1, bottom)] + [(x, y + wv(x)) for x in np.linspace(MX - HALF - 1, MX + HALF + 1, 90)] + [(MX + HALF + 1, bottom)]), d, c, .40, name='water')
    ink = '#07131d'; hx, hy = MX - .10, 1.50; hd = soft(join([scale(Point(hx, hy).buffer(.52, 48), .84, 1.12), limb([(hx, hy - .5), (hx, .2)], [.24, .62])]), .06); eyes = [scale(Point(hx + x, hy + .13).buffer(.105), 1, 1.25) for x in (-.19, .19)]; grin = Polygon([(hx - .33, hy - .10), (hx - .17, hy - .20), (hx, hy - .235), (hx + .17, hy - .20), (hx + .33, hy - .10), (hx + .24, hy - .37), (hx, hy - .47), (hx - .24, hy - .37)]); teeth = join([Polygon([(x - .035, hy - .05), (x + .035, hy - .05), (x, hy - .30)]) for x in hx + np.arange(-.28, .3, .078)] + [Polygon([(x - .035, hy - .55), (x + .035, hy - .55), (x, hy - .31)]) for x in hx + np.arange(-.24, .3, .078)])
    hair = join([taper([(hx + x, hy + .50 - abs(x) * .5), (hx + x * 1.75, hy + .1), (hx + x * 2.0 + .06 * math.sin(x * 40), hy - .62)], .045, .012, 6) for x in np.linspace(-.42, .42, 11) if abs(x) > .2]); hd = hd.difference(join(eyes)).difference(grin.difference(teeth)).union(join([Point(hx + x + .03, hy + .17).buffer(.030) for x in (-.19, .19)])); big = lambda q: scale(q, 1.32, 1.32, origin=(hx, hy - .2)); S.cut(big(Point(hx, hy).buffer(.5).intersection(join([hd, *eyes, grin]).buffer(.03)).buffer(-.07).intersection(box(hx - 1, hy - .52, hx + 1, hy + 1))), 1.66, '#ffe48a', .3, glow=1.5, name='lit'); S.cut(big(join([hd, hair])), 1.58, ink, .06, name='it')
    L = MX - HALF; Rr = MX + HALF
    a1 = [(hx + .40, .55), (Rr - .40, 1.25), (Rr - .22, 2.42), (Rr - 1.62, 2.72), (Rr - 1.52, 3.30)]; a2 = [(hx - .40, .55), (L + .44, 1.15), (L + .34, 1.62)]; S.cut(longarm(a1), 1.50, ink, .06, name='it'); S.cut(claw(a1[-1], .95, 1.15, .34, .50, 1), 1.34, ink, .06, name='it'); S.cut(join([longarm(a2, (.13, .10, .08)), claw(a2[-1], 1.62, .85, .30, .25, -1)]), 1.44, ink, .06, name='it')
    # you, on the left wall, and your rival further up on the right
    you = dict(hip=(L + .74, 3.28), neck=(L + .72, 4.00), head=(L + .70, 4.31), face=-1, shB=(L + .74, 3.92), elB=(L + 1.06, 4.34), wrB=(L + .50, 4.76), haB=150, shF=(L + .74, 3.86), elF=(L + .92, 3.50), wrF=(L + .36, 3.78), haF=150, knF=(L + .84, 2.80), anF=(L + .52, 2.52), foF=-4, knB=(L + .34, 3.08), anB=(L + .34, 2.66), foB=-10, th=-1)
    riv = dict(hip=(Rr - .78, 4.66), neck=(Rr - .72, 5.38), head=(Rr - .80, 5.68), face=-1, shB=(Rr - .70, 5.30), elB=(Rr - .86, 5.86), wrB=(Rr - .36, 6.16), haB=32, shF=(Rr - .70, 5.24), elF=(Rr - .72, 4.84), wrF=(Rr - .28, 5.14), haF=30, knF=(Rr - .98, 4.16), anF=(Rr - 1.00, 3.66), foF=14, knB=(Rr - .36, 4.38), anB=(Rr - .34, 3.96), foB=180)
    paint = dict(B=dict(coat='#3f93ff', coat2='#2a6fd0', legs='#2463bd', legs2='#1b4c96', skin='#f6c9a2', skin2='#dba77f', hair='#4a2c18', shoe='#f4f1e6', shoe2='#cfd3d2'), R=dict(coat='#ff4436', coat2='#cf2c24', legs='#b3241f', legs2='#8a1a18', skin='#c98a62', skin2='#a66c4a', hair='#1d1210', shoe='#f4f1e6', shoe2='#d5cec4'))
    for J, p in ((you, 'B'), (riv, 'R')): 
        for i, (d, q, c) in enumerate(climber(J)): S.cut(q, {'B': 1.46, 'M': 1.34, 'N': 1.22}[d] - i * .006, paint[p][c], .22, .016, .16, 'you' if p == 'B' else 'rival')
    # the stones you hold on to
    for J, f in ((you, -1), (riv, -1)): S.cut(Point(J['head'][0] + f * .10, J['head'][1] + .005).buffer(.026), 1.20, '#1a1010', .1, .014, name='eye')
    st = lambda x, y, side, q=.42: soft(Polygon([(x, y), (x + side * q, y - .03), (x + side * q * .9, y - .17), (x + side * q * .3, y - .24), (x, y - .25)]), .03); S.cut(join([st(L - .25, 4.74, 1, .60), st(L - .25, 3.76, 1, .50), st(L - .25, 2.40, 1, .80), st(L - .2, 5.85, 1, .50), st(Rr + .25, 6.14, -1, .50), st(Rr + .25, 5.10, -1, .46), st(Rr + .25, 3.84, -1, .72), st(Rr + .2, 2.95, -1, .40)]), 1.40, '#3a7c8c', .25, name='holds')
    S.cut(join([at(Polygon([(-.06, 0), (-.01, .06), (.06, .02), (.03, -.05)]), x, y, a, q) for x, y, a, q in ((Rr - .52, 3.45, 20, 1.2), (Rr - .66, 3.1, 70, .8), (Rr - .50, 2.75, 130, 1.0), (MX + .1, 2.3, 10, .8), (MX + .3, 3.0, 45, .7))]), 1.28, '#123247', .25, name='grit')
    # lamps: a big one behind everything, strips between the sheets, a little from in front
    def lamp(kind, loc, e, c, rot=(0, 0, 0), **q): l = bpy.data.lights.new('l', kind); l.energy = e; l.color = lin(rgb(c)); [setattr(l, a, b) for a, b in q.items()]; o = bpy.data.objects.new('l', l); s.collection.objects.link(o); o.location = loc; o.rotation_euler = rot; o.visible_camera = False
    back = lambda x, y, e, c, sx, sy, z=-4.0: lamp('AREA', (x, y, z), e, c, (math.pi, 0, 0), shape='RECTANGLE', size=sx, size_y=sy)
    back(MX + 1, 7.6, 1500, '#ffe9b8', 15, 3.0); back(MX, 3.6, 620, '#d6f5dc', 4.4, 6.5); back(W / 2, 3.6, 520, '#8fd0e0', 17, 6.5)
    for z, e, g in ((-1.72, 30, .55), (-1.28, 30, .85), (-.82, 30, 1.25), (-.34, 34, 1.8)):  # strips, behind the edge of each sheet
        for side in (-1, 1): lamp('AREA', (MX + side * (HALF + g + .5), 3.4, z), e, '#ffd9a0', (0, side * math.pi / 2, 0), shape='RECTANGLE', size=.25, size_y=7.)
    lamp('AREA', (2.0, 11.5, 7.5), 1100, '#ffe8c8', (-.50, -.50, 0), size=3.0); lamp('AREA', (MX, 4.5, 9), 260, '#bcd8ff', size=6)
    c = bpy.data.cameras.new('c'); o = bpy.data.objects.new('c', c); s.collection.objects.link(o); s.camera = o; o.location = (W / 2, H / 2, 17.); c.sensor_fit = 'HORIZONTAL'; c.angle = 2 * math.atan(W / 2 / 17.12); c.dof.use_dof = True; c.dof.focus_distance = 18.3; c.dof.aperture_fstop = .28
    s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = 1920, 1080, int(k * 100); y = s.cycles; y.samples = n; y.use_denoising = True; y.use_adaptive_sampling = True; y.adaptive_threshold = .03; y.max_bounces = 8; y.diffuse_bounces = 5; y.transmission_bounces = 6; y.sample_clamp_indirect = 6
    from bpy_extras.object_utils import world_to_camera_view as wc; from mathutils import Vector; bpy.context.view_layer.update(); q = {}
    for a, (px, py, pz) in dict(you=(L + .74, 4.0, -1.3), rival=(Rr - .7, 6.05, -1.3), left=(L, 4, -1.3), right=(Rr, 4, -1.3), top=(MX, WY, -1.3), water=(MX, .9, -1.7), lid=(l1, WY + .7, -1.2)).items(): v = wc(s, s.camera, Vector((px, py, pz))); q[a] = [round(v.x * 1920), round((1 - v.y) * 1080)]
    json.dump(q, open(os.path.join(OUT, 'paper.json'), 'w')); print(q, flush=True); s.render.filepath = os.path.join(OUT, 'paper.png'); s.render.image_settings.file_format = 'PNG'; t = time.time(); bpy.ops.render.render(write_still=True); print('paper', round(time.time() - t), 's')


if __name__ == '__main__': main(float(sys.argv[1]) if len(sys.argv) > 1 else .5, int(sys.argv[2]) if len(sys.argv) > 2 else 24)
