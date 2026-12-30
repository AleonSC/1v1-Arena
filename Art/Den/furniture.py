"""What the bedroom can be furnished with, out of the catalogue: one part for each piece in Furniture.cs, to the sizes there (they're in layout.json).

    python3 export.py Furniture            -> Furniture.fbx
    python3 furniture.py NAME...           a look at some of them, into work/
    python3 furniture.py sheet             the poster, and a photo of everything for the catalogue -> Furniture.png

A piece stands on z = 0 in the middle of its footprint and faces -y. Whatever hangs on the wall has the wall at the back of its footprint. The room's light is baked and
they aren't in it: they can stand anywhere, so the game lights them like the players (see AirLight in Den.cginc), with a soft shadow under them.
"""
import random
from base import *
import cabinet, props
from props import loft, rounded
from stored import stored

SIZE = PLAN['pieces']  # half wide, half deep, high, how far up
CHROME, NAVY, ORANGE, LIME, DARKPINE = '#c4c8cb', '#24324f', '#e8792a', '#8fbf3a', '#8f6236'
RAINBOW = (RED, ORANGE, YELLOW, '#3b8f4f', '#2c6aa6', PURPLE)


def smooth_grid(m, nx, ny, at_, mat, col, uv=None, thick=0.0, smooth=80):
    """A sheet: at_(u, v) for u, v from 0 to 1, seen from the side its normals point to. thick: it has another side."""
    bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv'); g = [[bm.verts.new(at_(i / nx, j / ny)) for i in range(nx + 1)] for j in range(ny + 1)]
    for j in range(ny):
        for i in range(nx):
            q = ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)); f = bm.faces.new([g[b][a] for a, b in q])
            for l, (a, b) in zip(f.loops, q): l[lay].uv = uv(a / nx, b / ny) if uv else (a / nx, b / ny)
    if thick:
        bm.normal_update(); s = bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=thick)
    m.add(bm, mat, col, smooth=smooth, uv='own' if uv else None)


def leg(m, c, h, r, mat='Panel', col=PINE):
    """A turned one."""
    m.lathe([(r * 0.62, 0), (r * 0.70, h * 0.05), (r * 0.50, h * 0.10), (r * 0.80, h * 0.45), (r * 0.98, h * 0.70), (r * 0.70, h * 0.78), (r * 0.70, h * 0.80), (r * 1.05, h * 0.84), (r * 1.05, h * 0.88), (r * 0.85, h * 0.91), (r * 0.9, h)], mat, col, c=c, seg=18)


def knob(m, c, r=0.015, mat='Steel', col=BRASS):
    m.lathe([(r * 1.1, 0), (r * 1.1, r * 0.16), (r * 0.45, r * 0.4), (r * 0.45, r * 1.0), (r * 0.95, r * 1.45), (r * 1.0, r * 1.8), (r * 0.6, r * 2.2), (0, r * 2.3)], mat, col, c=c, rot=(90, 0, 0), seg=18)


def cup_pull(m, c, w=0.09, col=BRASS):
    """The kind of handle that you put your fingers under."""
    bm = bmesh.new(); n, k = 14, 6; g = []
    for j in range(k + 1):
        b = math.radians(90 * j / k); g.append([bm.verts.new((w / 2 * math.cos(a) * math.cos(b) ** 0.4, -0.024 * math.sin(b), 0.030 * math.sin(a) * math.cos(b) ** 0.5)) for a in (math.pi * i / n for i in range(n + 1))])
    for a, b in zip(g, g[1:]):
        for i in range(n): bm.faces.new((a[i], b[i], b[i + 1], a[i + 1]))
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bm.normal_update(); bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.0016); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, 'Steel', col, at(c), smooth=60)
    for s in (-1, 1): m.box((c[0] + s * w * 0.46, c[1] - 0.001, c[2] - 0.002), (0.012, 0.003, 0.012), 'Steel', col, bevel=0.001, seg=1)


def drawer(m, x, z, w, h, y, mat, col, pull='knob', out=0.0, metal=BRASS):
    """The front of one, at y, in the frame that it slides out of. out: how far it's open."""
    f = shade(col, 1.06); m.box((x, y - 0.007 - out, z), (w, 0.018, h), mat, f, bevel=0.005); m.box((x, y - 0.0165 - out, z), (w - 0.05, 0.004, h - 0.046), mat, shade(col, 0.97), bevel=0.0018, seg=1)
    if out:
        for s in (-1, 1): m.box((x + s * (w / 2 - 0.012), y - out / 2, z - 0.01), (0.012, out, h - 0.04), 'Panel', '#d9b98a', bevel=0.001, seg=1)
        m.box((x, y - out / 2, z - h / 2 + 0.02), (w - 0.03, out, 0.008), 'Panel', '#d9b98a')
    y = y - 0.0185 - out
    if pull == 'knob':
        for s in ((-1, 1) if w > 0.5 else (0,)): knob(m, (x + s * w * 0.27, y, z), 0.015, 'Steel', metal)
    else: cup_pull(m, (x, y, z), col=metal)


def pillow(m, c, w, d, high, col, trim, rot=(0, 0, 0), stripes=None, seed=0):
    keep, m.place = m.place, m.place @ at(c, rot); n = 18; bm = bmesh.new(); r = random.Random(seed); a = [r.uniform(0, 6) for _ in range(4)]
    for side in (1, -1):
        g = [[bm.verts.new((u * w / 2 * (1 - 0.06 * (1 - v * v)), v * d / 2 * (1 - 0.08 * (1 - u * u)), side * high / 2 * max(0, (1 - abs(u) ** 3.2) * (1 - abs(v) ** 3.2)) ** 0.55 * (1 - 0.16 * math.exp(-(u * u + v * v) * 5) * (side > 0)) + 0.0025 * math.sin(u * 19 + a[0]) * math.sin(v * 13 + a[1]) * (abs(u) + abs(v)))) for u in (i / n * 2 - 1 for i in range(n + 1))] for v in (j / n * 2 - 1 for j in range(n + 1))]
        for j in range(n):
            for i in range(n): q = (g[j][i], g[j][i + 1], g[j + 1][i + 1], g[j + 1][i]); bm.faces.new(q if side > 0 else q[::-1])
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4); since = props.count(m, 'Cloth'); m.add(bm, 'Cloth', col, smooth=80)
    if stripes:
        mine = m.place.inverted(); props.repaint(m, 'Cloth', since, lambda p, mid, c: rgb(stripes) if int(((mine @ mid).x + 5) / (w / n * 1.0)) % 3 == 0 else c)
    edge = [(math.copysign(abs(math.cos(t)) ** 0.18, math.cos(t)), math.copysign(abs(math.sin(t)) ** 0.18, math.sin(t))) for t in (k * math.tau / 48 for k in range(49))]
    m.tube([(u * w / 2 * (1 - 0.06 * (1 - v * v)), v * d / 2 * (1 - 0.08 * (1 - u * u)), 0) for u, v in edge], 0.004, 'Cloth', trim, seg=6); m.place = keep


def bedding(m, w, y0, y1, top, drop, mat, col, uv=None, squares=8, seed=1):
    """A thick quilt over a mattress, from the foot (y0) to where it's turned back (y1). drop: how far it hangs down its sides."""
    whole = w + 2 * drop; long = (y1 - y0) + drop * 0.6
    def at_(u, v):
        s = (u - 0.5) * whole; t = v * long - drop * 0.6; soft = 0.045
        def over(q, half):  # along the top and round the edge: how far out, how far down
            a = abs(q) - (half - soft); 
            if a <= 0: return q, 0.0
            turn_ = a / soft; sgn = 1 if q > 0 else -1
            if turn_ < math.pi / 2: return sgn * (half - soft + soft * math.sin(turn_)), soft * (1 - math.cos(turn_))
            return sgn * (half + 0.004 * math.sin(t * 17 + seed) + 0.012 * min(1, (turn_ - 1.57) / 3)), soft + a - soft * math.pi / 2
        x, down = over(s, w / 2); y, fall = y0 + t, 0.0
        if t < soft: a = soft - t; k = min(a / soft, math.pi / 2); y = y0 + soft - soft * math.sin(k); fall = soft * (1 - math.cos(k)) + max(0, a - soft * math.pi / 2)
        puff = 0.011 * (abs(math.sin(u * squares * math.pi)) * abs(math.sin(v * squares * 1.5 * math.pi))) ** 0.45 + 0.004 * math.sin(s * 9 + t * 5 + seed) + 0.003 * math.sin(s * 21 - t * 13)
        side = min(1, down / 0.06); return (x + math.copysign(puff * side, x), y - puff * min(1, fall / 0.06), top + puff * (1 - max(side, min(1, fall / 0.06))) - max(down, fall))
    smooth_grid(m, 64, 84, at_, mat, col, uv=uv or (lambda u, v: (u, v)) if mat == 'Quilt' else None, smooth=80)


# ---------------------------------------------------------------- a room of your own

def CabinBed(m):
    w, d, h = 0.50, 1.00, 0.98
    # Head and foot: grooved boards between posts with a ball on top.
    for y, high in ((d - 0.005, 0.82), (-d + 0.005, 0.56)):
        for s in (-1, 1):
            x = s * (w - 0.015); m.box((x, y, high / 2), (0.062, 0.050, high), 'Panel', PINE, bevel=0.006); m.box((x, y, high + 0.007), (0.076, 0.050 if y < 0 else 0.056, 0.014), 'Panel', DARKPINE, bevel=0.004)
            m.lathe([(0.018, 0), (0.014, 0.012), (0.026, 0.028), (0.033, 0.050), (0.029, 0.070), (0.014, 0.084), (0, 0.088)], 'Panel', PINE, c=(x, y, high + 0.012), seg=20)
        n = 9
        for k in range(n):
            u = (k - (n - 1) / 2) / ((n - 1) / 2); top = high - 0.045 + (0.075 if y > 0 else 0.03) * math.cos(u * 1.35); m.box((u * (w - 0.099), y, (0.20 + top) / 2), ((2 * w - 0.10) / n - 0.0025, 0.022, top - 0.20), 'Panel', shade(PINE, 1.0 + 0.05 * math.sin(k * 2.3)), bevel=0.004)
        arch = [(u * (w - 0.045), y, high - 0.040 + (0.075 if y > 0 else 0.03) * math.cos(u * 1.35)) for u in (i / 8 - 1 for i in range(17))]
        rail = [[(x, yy, z + zz) for yy, zz in ((y - 0.021, -0.016), (y + 0.021, -0.016), (y + 0.021, 0.010), (y + 0.012, 0.019), (y - 0.012, 0.019), (y - 0.021, 0.010))] for x, _, z in arch]; loft(m, rail, 'Panel', DARKPINE, caps=(True, True))
    # A heart, sawn out of the headboard: a darker one let into it.
    heart = [(0.0045 * 16 * math.sin(t) ** 3 * 0.62, 0.0045 * 0.62 * (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t))) for t in (k * math.tau / 40 for k in range(40))][::-1]
    m.slab(heart, 0.004, 'Panel', WALNUT, m=move(0, d - 0.016, 0.76) @ turn(x=90))
    # The box with its drawers, two on each side.
    for s in (-1, 1):
        x = s * (w - 0.032); m.box((x, 0, 0.245), (0.030, 2 * d - 0.05, 0.31), 'Panel', PINE, bevel=0.004); m.box((x - s * 0.02, 0, 0.055), (0.03, 2 * d - 0.05, 0.07), 'Panel', DARKPINE)
        keep, m.place = m.place, m.place @ turn(z=90 * s)
        for q in (-0.47, 0.47): drawer(m, q, 0.225, 0.86, 0.205, -(w - 0.018), 'Panel', PINE, metal='#6d6e73')
        m.place = keep
    m.box((0, 0, 0.395), (2 * w - 0.10, 2 * d - 0.05, 0.02), 'Panel', PINE); m.box((0, 0, 0.455), (2 * w - 0.08, 2 * d - 0.07, 0.15), 'Cloth', '#f1ece0', bevel=0.040, seg=4)
    for z in (0.415, 0.505): m.tube([(sx * (w - 0.041), sy * (d - 0.037), z) for sx, sy in ((-1, -0.95), (-1, 0.95))], 0.004, 'Cloth', '#7f9cc0', seg=6); m.tube([(sx * (w - 0.041), sy * (d - 0.037), z) for sx, sy in ((1, -0.95), (1, 0.95))], 0.004, 'Cloth', '#7f9cc0', seg=6)
    bedding(m, 2 * w - 0.045, -d + 0.035, 0.52, 0.545, 0.145, 'Quilt', (1, 1, 1), uv=lambda u, v: (u * 0.98 + 0.01, v * 1.35 + 0.01))
    # The sheet, turned back over it.
    smooth_grid(m, 40, 10, lambda u, v: ((u - 0.5) * (2 * w - 0.052), 0.40 + 0.17 * v + 0.006 * math.sin(u * 11), 0.553 + 0.020 * math.sin(math.pi * min(1, v * 1.15)) ** 0.5 + 0.0035 * math.sin(u * 23 + v * 3) - 0.10 * max(0, abs(u - 0.5) * 2 - 0.95) ** 1.0 * 2), 'Cloth', '#dfe8f2')
    pillow(m, (0.0, 0.755, 0.590), 0.70, 0.40, 0.17, '#f4f1ea', '#7f9cc0', (9, 0, 2), '#b9cbe0', 3)
    props.folded(m, (0.02, -0.72, 0.625), 0.74, 0.36, '#a8432f', layers=3, thick=0.020, rot=2, seed=5)
    # Somebody who has always lived here.
    m.merge(stored('Teddy'), at((-0.25, 0.63, 0.655), (-24, 0, 24), 0.62), part=m.part)


def tyre(m, c, r, wide, s, hub=CHROME):
    """A wheel at c, its outside towards s along x."""
    keep, m.place = m.place, m.place @ move(*c) @ turn(y=90 * s); w = wide / 2
    m.lathe([(r * 0.60, -w), (r * 0.93, -w), (r * 0.99, -w * 0.70), (r, -w * 0.3), (r, w * 0.3), (r * 0.99, w * 0.70), (r * 0.93, w), (r * 0.80, w * 1.0), (r * 0.64, w * 0.93), (r * 0.60, w * 0.80)], 'Rubber', BLACK, seg=44, caps=False)
    for k in range(26): m.box((0, 0, 0), (0.007, 0.006, wide * 0.8), 'Rubber', INK, m=None) if False else m.box((r * 0.996 * math.cos(k * math.tau / 26), r * 0.996 * math.sin(k * math.tau / 26), 0), (0.005, r * 0.12, wide * 0.74), 'Rubber', '#262629', rot=(0, 0, k * 360 / 26), bevel=0.001, seg=1)
    m.ring((0, 0, w * 0.965), r * 0.77, r * 0.018, 'Paint', WHITE, seg=44, sides=6); m.lathe([(r * 0.60, w * 0.60), (r * 0.62, w * 0.93), (r * 0.57, w * 0.95), (r * 0.52, w * 0.55), (0, w * 0.50)], 'Steel', hub, seg=36, caps=False)
    for k in range(5): m.box((r * 0.30 * math.cos(k * math.tau / 5), r * 0.30 * math.sin(k * math.tau / 5), w * 0.66), (r * 0.50, r * 0.17, w * 0.30), 'Steel', hub, rot=(0, 0, k * 72), bevel=0.006)
    m.cyl((0, 0, w * 0.82), r * 0.13, w * 0.26, 'Paint', YELLOW, seg=6, bevel=0.003); m.place = keep


def RaceCarBed(m):
    w, d = 0.50, 1.06; red, dark = '#c8241c', '#8f1712'
    # Its sides, with arches for the wheels: (y, z) from the nose on.
    def arch(y, r=0.200, z=0.17): return [(y - r * math.cos(a), max(0.09, z + r * math.sin(a))) for a in (math.radians(-22 + 224 * k / 18) for k in range(19))]
    low = [(-0.98, 0.09)] + arch(-0.66) + arch(0.62) + [(0.98, 0.09)]; high = [(1.00, 0.50), (0.95, 0.56), (0.70, 0.575), (0.35, 0.53), (0.10, 0.505), (-0.25, 0.50), (-0.55, 0.47), (-0.85, 0.40), (-0.98, 0.33), (-1.02, 0.24)]
    for s in (-1, 1):
        bm = bmesh.new(); f = bm.faces.new([bm.verts.new((s * (w + 0.000), y, z)) for y, z in low + high]); g = bmesh.ops.extrude_face_region(bm, geom=[f]); bmesh.ops.translate(bm, vec=(-s * 0.055, 0, 0), verts=[v for v in g['geom'] if isinstance(v, bmesh.types.BMVert)])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bmesh.ops.bevel(bm, geom=[e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > 1.0], offset=0.010, segments=3, affect='EDGES', profile=0.5); m.add(bm, 'Gloss', red, smooth=40)
        for y in (-0.66, 0.62):
            m.tube([(s * (w + 0.004), a, b) for a, b in arch(y, 0.206)], 0.012, 'Gloss', dark, seg=8); tyre(m, (s * (w + 0.050), y, 0.17), 0.17, 0.120, s)
        m.tube([(s * (w + 0.004), y, z - 0.052) for y, z in high[1:9]], 0.010, 'Gloss', WHITE, seg=8, smooth_path=3); m.tube([(s * (w + 0.004), y, z - 0.082) for y, z in high[1:9]], 0.005, 'Gloss', YELLOW, seg=8, smooth_path=3)
        # The number, on a white disc, a vent behind it, and pipes along the sill.
        m.cyl((s * (w + 0.003), 0.02, 0.325), 0.112, 0.008, 'Gloss', WHITE, rot=(0, 90, 0), seg=40, bevel=0.002); m.ring((s * (w + 0.007), 0.02, 0.325), 0.104, 0.003, 'Gloss', BLACK, rot=(0, 90, 0), seg=40, sides=6); m.text('7', (s * (w + 0.009), 0.02, 0.322), 0.185, 'Gloss', BLACK, deep=0.002, rot=(90, 0, 90 * s))
        for k in range(4): m.box((s * (w + 0.002), 0.285 + 0.034 * k, 0.37 + 0.006 * k), (0.010, 0.014, 0.088), 'Paint', INK, rot=(14, 0, 0), bevel=0.003)
        m.tube([(s * (w + 0.012), -0.40, 0.125), (s * (w + 0.030), -0.34, 0.110), (s * (w + 0.034), 0.0, 0.105), (s * (w + 0.034), 0.34, 0.105), (s * (w + 0.040), 0.40, 0.105)], 0.022, 'Steel', CHROME, seg=14, smooth_path=4); m.cyl((s * (w + 0.040), 0.404, 0.105), 0.016, 0.006, 'Paint', INK, rot=(90, 0, 0), seg=14)
    # The nose: across from side to side, round at the front.
    ring_ = lambda y, z0, z1, ww, r: [(x, y, (z0 + z1) / 2 + z) for x, z in rounded(2 * ww, z1 - z0, r, 5)]
    loft(m, [ring_(-0.62, 0.12, 0.462, w - 0.03, 0.03), ring_(-0.80, 0.11, 0.415, w - 0.02, 0.035), ring_(-0.92, 0.10, 0.365, w - 0.005, 0.045), ring_(-1.00, 0.10, 0.315, w - 0.03, 0.060), ring_(-1.045, 0.115, 0.265, w - 0.09, 0.060), ring_(-1.058, 0.14, 0.235, w - 0.15, 0.045)], 'Gloss', red, caps=(True, True), smooth=60)
    for x in (-0.07, 0.07): smooth_grid(m, 2, 14, lambda u, v, x=x: (x + (u - 0.5) * 0.085, -0.625 - 0.40 * v, 0.464 - 0.05 * (v * 0.4 / 0.18 if v < 0.45 else 1) - (0 if v < 0.45 else (0.05 * (v - 0.45) / 0.30 if v < 0.75 else 0.05 + 0.062 * (v - 0.75) / 0.25)) + 0.003), 'Gloss', WHITE)
    m.box((0, -0.985, 0.085), (2 * w - 0.04, 0.12, 0.022), 'Plastic', BLACK, bevel=0.008); m.box((0, -1.056, 0.182), (0.40, 0.012, 0.062), 'Plastic', INK, bevel=0.005)
    for k in range(7): m.box((0, -1.0635, 0.160 + 0.0075 * k), (0.38, 0.004, 0.003), 'Steel', CHROME)
    for s in (-1, 1):
        c = Vector((s * 0.365, -1.018, 0.232)); m.lathe([(0.062, -0.020), (0.064, 0.012), (0.056, 0.020), (0.052, 0.012)], 'Steel', CHROME, c=c, rot=(80, 0, s * 14), seg=30, caps=False); m.lathe([(0.053, 0.010), (0.044, 0.020), (0.025, 0.027), (0, 0.029)], 'Glow', '#fff0c0', c=c, rot=(80, 0, s * 14), seg=30, caps=False)
        m.lathe([(0.024, 0), (0.022, 0.008), (0, 0.012)], 'Glow', ORANGE, c=(s * 0.27, -1.052, 0.128), rot=(90, 0, 0), seg=18, caps=False)
    # A windshield that nobody needs, and a wing to keep the head end on the ground.
    smooth_grid(m, 20, 5, lambda u, v: ((u - 0.5) * (0.90 - 0.10 * v), -0.60 + 0.10 * v - 0.05 * math.cos((u - 0.5) * 2.6), 0.462 + 0.105 * v), 'Gloss', '#5fa6c9', thick=0.006); m.tube([((u - 0.5) * 0.80, -0.50 - 0.05 * math.cos((u - 0.5) * 2.6), 0.569) for u in (k / 12 for k in range(13))], 0.007, 'Steel', CHROME, seg=8)
    m.box((0, d - 0.045, 0.33), (2 * w - 0.10, 0.050, 0.46), 'Gloss', red, bevel=0.012)
    for s in (-1, 1): m.box((s * 0.30, d - 0.045, 0.615), (0.022, 0.090, 0.15), 'Plastic', BLACK, bevel=0.005, rot=(-6, 0, 0)); m.box((s * 0.565, d - 0.065, 0.685), (0.018, 0.150, 0.100), 'Gloss', red, bevel=0.006)
    loft(m, [[(x, d - 0.065 + y, 0.690 + z) for y, z in ((-0.070, -0.004), (-0.055, -0.013), (0.0, -0.014), (0.065, 0.006), (0.068, 0.012), (0.0, 0.006), (-0.055, 0.007))] for x in (-0.558, 0.558)], 'Gloss', red, caps=(True, True)); m.text('TURBO', (0, d - 0.075, 0.700), 0.075, 'Gloss', WHITE, deep=0.0015, rot=(8, 0, 0))
    # The bed in it.
    m.box((0, 0.20, 0.30), (2 * w - 0.10, 1.58, 0.30), 'Panel', '#3a2a20'); m.box((0, 0.20, 0.475), (2 * w - 0.115, 1.59, 0.13), 'Cloth', '#f1ece0', bevel=0.035, seg=4)
    since = props.count(m, 'Cloth'); bedding(m, 2 * w - 0.115, -0.585, 0.44, 0.548, 0.050, 'Cloth', NAVY, squares=7, seed=4)
    props.repaint(m, 'Cloth', since, lambda p, mid, c: rgb('#f2eee4') if 0.235 < abs(mid.x) < 0.355 and (int((mid.x + 5) / 0.030) + int((mid.y + 5) / 0.030)) % 2 else rgb('#17171c') if 0.235 < abs(mid.x) < 0.355 else c)
    smooth_grid(m, 40, 10, lambda u, v: ((u - 0.5) * (2 * w - 0.13), 0.33 + 0.16 * v + 0.006 * math.sin(u * 11), 0.556 + 0.018 * math.sin(math.pi * min(1, v * 1.15)) ** 0.5 + 0.0035 * math.sin(u * 23 + v * 3)), 'Cloth', '#c9d2de')
    pillow(m, (0, 0.735, 0.592), 0.66, 0.38, 0.15, '#f4f1ea', RED, (10, 0, -3), None, 8)


def Nightstand(m):
    w, d, h = 0.24, 0.20, 0.55; col = '#3f6f8c'
    for sx in (-1, 1):
        for sy in (-1, 1): leg(m, (sx * (w - 0.040), sy * (d - 0.038), 0), 0.30, 0.021, 'Paint', WHITE); m.box((sx * (w - 0.040), sy * (d - 0.038), 0.405), (0.040, 0.040, 0.215), 'Paint', WHITE, bevel=0.003)
        m.box((sx * (w - 0.034), 0, 0.42), (0.014, 2 * d - 0.10, 0.17), 'Paint', WHITE)
    m.box((0, d - 0.032, 0.42), (2 * w - 0.10, 0.012, 0.17), 'Paint', WHITE); m.box((0, -d + 0.034, 0.329), (2 * w - 0.10, 0.026, 0.018), 'Paint', WHITE, bevel=0.002, seg=1); m.box((0, -d + 0.034, 0.503), (2 * w - 0.10, 0.026, 0.016), 'Paint', WHITE, bevel=0.002, seg=1); m.box((0, -d + 0.045, 0.415), (2 * w - 0.10, 0.004, 0.16), 'Paint', INK)
    drawer(m, 0, 0.416, 2 * w - 0.112, 0.146, -d + 0.034, 'Paint', col, 'cup'); m.box((0, 0, h - 0.021), (2 * w - 0.004, 2 * d - 0.004, 0.016), 'Panel', PINE, bevel=0.004); m.box((0, 0, h - 0.007), (2 * w, 2 * d, 0.014), 'Panel', PINE, bevel=0.005)
    m.box((0, 0, 0.150), (2 * w - 0.075, 2 * d - 0.07, 0.016), 'Panel', PINE, bevel=0.004)
    # What's being read: comics, and a book with a bookmark.
    r = random.Random(3); z = 0.158
    for k, c in enumerate((RED, YELLOW, TEAL, '#e8dfc8', PURPLE)): m.box((-0.055 + r.uniform(-0.01, 0.01), r.uniform(-0.02, 0.01), z + 0.0025), (0.165, 0.235, 0.004), 'Gloss', c, rot=(0, 0, r.uniform(-7, 7)), bevel=0.0008, seg=1); z += 0.0045
    book(m, (0.075, -0.01, 0.158 + 0.017), 0.034, 0.17, 0.125, '#7a2f2a', rot=(90, 0, 96)); m.box((0.062, -0.105, 0.176), (0.012, 0.055, 0.0008), 'Cloth', YELLOW, rot=(0, 0, 8))


def book(m, c, thick, high, deep, col, rot=(0, 0, 0), bands=2, title=True):
    """One that stands with its back towards -y; c is its middle."""
    keep, m.place = m.place, m.place @ at(c, rot); x, z = thick / 2, high / 2
    m.box((0, 0.003, 0), (thick - 0.004, deep - 0.006, high - 0.007), 'Paint', '#eee5cf')
    for s in (-1, 1): m.box((s * (x - 0.0010), 0, 0), (0.0020, deep, high), 'Leather', col)
    loft(m, [[(-x, -deep / 2 + 0.003, q), (-x * 0.75, -deep / 2 - 0.001, q), (0, -deep / 2 - 0.0028, q), (x * 0.75, -deep / 2 - 0.001, q), (x, -deep / 2 + 0.003, q), (0, -deep / 2 + 0.004, q)] for q in (-z, z)], 'Leather', col, caps=(True, True), smooth=60)
    for k in range(bands): m.box((0, -deep / 2 - 0.0026, z * (0.80 - 1.55 * k)), (thick * 0.96, 0.0024, 0.0045), 'Steel', BRASS)
    if title and thick > 0.018: m.box((0, -deep / 2 - 0.0028, z * 0.28), (thick * 0.62, 0.0016, high * 0.26), 'Paint', shade(col, 1.9) if sum(rgb(col)) < 1.4 else NAVY)
    m.place = keep


def Drawers(m):
    w, d, h = 0.46, 0.23, 0.86; col = '#a9713f'
    m.box((0, 0.006, 0.455), (2 * w - 0.030, 2 * d - 0.034, 0.73), 'Panel', shade(col, 0.55)); m.box((0, 0, h - 0.012), (2 * w, 2 * d, 0.024), 'Panel', col, bevel=0.008); m.box((0, 0, h - 0.031), (2 * w - 0.018, 2 * d - 0.016, 0.014), 'Panel', shade(col, 0.9), bevel=0.004)
    for s in (-1, 1):
        for y in (-d + 0.031, d - 0.024): m.box((s * (w - 0.027), y, 0.455), (0.040, 0.040, 0.77), 'Panel', col, bevel=0.004)
        m.box((s * (w - 0.017), 0, 0.455), (0.008, 2 * d - 0.09, 0.73), 'Panel', shade(col, 0.96))
        for z in (0.125, 0.79): m.box((s * (w - 0.014), 0, z), (0.018, 2 * d - 0.09, 0.055), 'Panel', col, bevel=0.003)
    m.box((0, -d + 0.022, 0.098), (2 * w - 0.02, 0.030, 0.050), 'Panel', col, bevel=0.004); [m.box((0, -d + 0.028, 0.120 + 0.1725 * k), (2 * w - 0.09, 0.028, 0.014), 'Panel', shade(col, 0.92), bevel=0.002, seg=1) for k in range(5)]
    for sx in (-1, 1):  # bracket feet
        for sy in (-1, 1): m.slab([(0, 0), (0.034, 0), (0.044, 0.030), (0.075, 0.055), (0.120, 0.066), (0.120, 0.076), (0, 0.076)] if sx < 0 else [(0, 0), (0, 0.076), (-0.120, 0.076), (-0.120, 0.066), (-0.075, 0.055), (-0.044, 0.030), (-0.034, 0)], 0.026, 'Panel', col, m=move(sx * (w - 0.006), sy * (d - 0.010) + (0.026 if sy < 0 else 0), 0) @ turn(x=90), bevel=0.003)
    for k in range(4): drawer(m, 0, 0.2065 + 0.1725 * k, 2 * w - 0.098, 0.150, -d + 0.026, 'Panel', col, out=0.0)
    # The third one, which sticks: a sock has got into it. And stickers.
    m.tube([(0.10, -d + 0.012, 0.632), (0.102, -d - 0.000, 0.628), (0.106, -d + 0.000, 0.595), (0.112, -d + 0.000, 0.560)], [0.022, 0.024, 0.023, 0.021], 'Cloth', WHITE, seg=12, flat=0.34, smooth_path=4)
    for z in (0.600, 0.588): m.box((0.105, -d - 0.0075, z), (0.044, 0.003, 0.006), 'Cloth', RED, rot=(0, 5, 0))
    star = [(q * math.sin(k * math.pi / 5), q * math.cos(k * math.pi / 5)) for k, q in ((k, 0.022 if k % 2 == 0 else 0.0095) for k in range(10))][::-1]
    for x, z, c, a in ((-0.30, 0.40, YELLOW, 12), (0.33, 0.225, PINK, -18), (-0.02, 0.215, LIME, 30)): m.slab(star, 0.0016, 'Gloss', c, m=move(x, -d + 0.0075, z) @ turn(x=90) @ turn(z=a))


def Desk(m):
    w, d, h = 0.60, 0.29, 0.75; col, leg_ = '#c79a5e', '#3b4650'
    m.box((0, 0, h - 0.014), (2 * w, 2 * d, 0.028), 'Panel', col, bevel=0.007); m.box((0, -d + 0.004, h - 0.014), (2 * w - 0.03, 0.009, 0.016), 'Panel', shade(col, 0.8), bevel=0.003)
    # Drawers on the left, metal legs on the right.
    x = -w + 0.215; m.box((x, 0.012, 0.415), (0.38, 2 * d - 0.050, 0.60), 'Panel', col, bevel=0.004); m.box((x, 0.012, 0.100), (0.36, 2 * d - 0.09, 0.03), 'Panel', shade(col, 0.55))
    for z, q in ((0.638, 0.128), (0.499, 0.128), (0.273, 0.296)): drawer(m, x, z, 0.350, q, -d + 0.034, 'Panel', shade(col, 1.04), 'cup', metal=STEEL)
    m.box((x, -d + 0.013, 0.655), (0.05, 0.002, 0.020), 'Paint', WHITE)
    for sx in (-1, 1):
        for sy in (-1, 1): m.cyl((x + sx * 0.165, sy * (d - 0.055), 0.045), 0.017, 0.090, 'Steel', CHROME, seg=16, r2=0.021)
    for y in (-d + 0.040, d - 0.040): m.tube([(w - 0.055, y, h - 0.03), (w - 0.040, y, 0.02)], 0.0155, 'Paint', leg_, seg=14); m.cyl((w - 0.040, y, 0.010), 0.020, 0.020, 'Rubber', BLACK, seg=16, bevel=0.004)
    m.tube([(w - 0.043, -d + 0.04, 0.13), (w - 0.043, d - 0.04, 0.13)], 0.011, 'Paint', leg_, seg=12); m.box((0.19, d - 0.035, 0.565), (0.74, 0.014, 0.30), 'Panel', shade(col, 0.92), bevel=0.003); m.box((0.19, -d + 0.050, h - 0.050), (0.76, 0.02, 0.044), 'Panel', shade(col, 0.95), bevel=0.003)
    # Under it: a bin with the homework that went wrong.
    c = Vector((0.36, 0.08, 0)); bin_ = '#2c6aa6'; m.lathe([(0.082, 0), (0.086, 0.004), (0.110, 0.260), (0.115, 0.264), (0.115, 0.274), (0.107, 0.274), (0.080, 0.012), (0, 0.012)], 'Plastic', bin_, c=c, seg=36, caps=False); m.cyl(c + Vector((0, 0, 0.003)), 0.083, 0.004, 'Plastic', bin_, seg=36); r = random.Random(5)
    for k in range(9): a = k * 2.4; q = 0.054 * (k % 3) / 2 + 0.010; m.ball(c + Vector((q * math.cos(a), q * math.sin(a), 0.225 + 0.028 * (k // 3) + r.uniform(-0.01, 0.01))), tuple(r.uniform(0.028, 0.038) for _ in range(3)), 'Paint', shade('#f1ecdf', r.uniform(0.86, 1.0)), seg=7, smooth=12, rot=(r.uniform(0, 90), r.uniform(0, 90), 0))
    m.ball((0.20, -0.02, 0.026), (0.031, 0.027, 0.026), 'Paint', '#f1ecdf', seg=7, smooth=12)


def SwivelChair(m):
    col = '#c0392f'
    for k in range(5):
        a = math.radians(90 + 72 * k); u = Vector((math.cos(a), math.sin(a), 0)); m.tube([Vector((0, 0, 0.115)) + u * 0.03, Vector((0, 0, 0.105)) + u * 0.12, Vector((0, 0, 0.078)) + u * 0.245], [0.021, 0.018, 0.013], 'Plastic', BLACK, seg=12); q = u * 0.247
        m.cyl(q + Vector((0, 0, 0.065)), 0.008, 0.04, 'Steel', CHROME, seg=10)
        for s in (-1, 1): m.cyl(q + Vector((-u.y, u.x, 0)) * s * 0.011 + Vector((0, 0, 0.024)), 0.024, 0.014, 'Rubber', INK, rot=(90, 0, math.degrees(a) + 90 + 90), seg=20, bevel=0.003)
        m.box(q + Vector((0, 0, 0.043)), (0.040, 0.030, 0.016), 'Plastic', BLACK, rot=(0, 0, math.degrees(a)), bevel=0.006)
    m.lathe([(0.036, 0.090), (0.036, 0.150), (0.029, 0.156), (0.029, 0.270), (0.022, 0.274), (0.022, 0.380)], 'Steel', CHROME, seg=24); m.lathe([(0.032, 0.17), (0.034, 0.18), (0.034, 0.25), (0.032, 0.26)], 'Plastic', BLACK, seg=24, caps=False)
    m.box((0, 0.01, 0.392), (0.22, 0.24, 0.030), 'Steel', BLACK, bevel=0.006); m.tube([(0.06, 0, 0.39), (0.20, -0.02, 0.385), (0.235, -0.02, 0.380)], 0.006, 'Steel', CHROME, seg=8); m.ball((0.238, -0.02, 0.380), (0.016, 0.010, 0.010), 'Plastic', BLACK, seg=12)
    # The seat, with piping round it.
    rim = lambda k, z, pull=0.0: [(x * k, y * k - 0.005 - pull * (y < 0) * abs(x), z + 0.010 * (abs(x) / 0.2) ** 2 * (k < 0.95)) for x, y in rounded(0.42, 0.42, 0.10, 8)]
    loft(m, [rim(0.88, 0.402), rim(0.98, 0.410), rim(1.0, 0.426)], 'Plastic', BLACK, caps=(True, False), smooth=60); loft(m, [rim(1.0, 0.426), rim(1.02, 0.445), rim(1.00, 0.468), rim(0.93, 0.484), rim(0.78, 0.490), rim(0.55, 0.484), rim(0.25, 0.476)], 'Cloth', col, caps=(False, True), smooth=80); m.tube(rim(1.018, 0.428) + [rim(1.018, 0.428)[0]], 0.005, 'Cloth', shade(col, 0.6), seg=6)
    for x in (-0.09, 0, 0.09): m.tube([(x, -0.17, 0.4875), (x, 0.0, 0.4815), (x, 0.17, 0.4875)], 0.0022, 'Cloth', shade(col, 0.6), seg=6, smooth_path=4)
    # The back, on its bent bar.
    m.tube([(0, 0.08, 0.385), (0, 0.20, 0.385), (0, 0.262, 0.42), (0, 0.268, 0.54), (0, 0.252, 0.70)], 0.017, 'Steel', CHROME, seg=12, flat=0.55, smooth_path=5)
    def back(k, y): return [(x * k, 0.215 + y + 0.55 * (x * k) ** 2 * -1.0 + 0.02 * (z * k) / 0.16, 0.755 + z * k) for x, z in rounded(0.40, 0.36, 0.11, 8)]
    loft(m, [back(0.90, 0.034), back(1.0, 0.022), back(1.0, 0.006)], 'Plastic', BLACK, caps=(True, False), smooth=60); loft(m, [back(1.0, 0.006), back(1.02, -0.010), back(0.97, -0.028), back(0.80, -0.036), back(0.5, -0.032), back(0.2, -0.026)], 'Cloth', col, caps=(False, True), smooth=80); m.tube(back(1.012, 0.004) + [back(1.012, 0.004)[0]], 0.005, 'Cloth', shade(col, 0.6), seg=6)
    m.cyl((0, 0.262, 0.70), 0.020, 0.03, 'Plastic', BLACK, rot=(90, 0, 0), seg=8, bevel=0.004)


# ---------------------------------------------------------------- somewhere to put it all

def Bookcase(m):
    w, d, h = 0.42, 0.16, 1.70; col = '#8a5a34'; r = random.Random(21)
    for s in (-1, 1): m.box((s * (w - 0.021), 0.002, h / 2 - 0.012), (0.024, 2 * d - 0.016, h - 0.025), 'Panel', col, bevel=0.003); m.box((s * (w - 0.021), -d + 0.012, h / 2 - 0.01), (0.034, 0.016, h - 0.06), 'Panel', shade(col, 1.08), bevel=0.004)
    m.box((0, 0, h - 0.012), (2 * w, 2 * d, 0.024), 'Panel', col, bevel=0.008); m.box((0, -0.002, h - 0.031), (2 * w - 0.022, 2 * d - 0.012, 0.016), 'Panel', shade(col, 1.08), bevel=0.005); m.box((0, d - 0.010, h / 2), (2 * w - 0.05, 0.008, h - 0.06), 'Panel', shade(col, 0.62)); m.box((0, -d + 0.016, 0.040), (2 * w - 0.03, 0.016, 0.080), 'Panel', shade(col, 1.08), bevel=0.004)
    shelves = [0.092, 0.442, 0.760, 1.060, 1.350]
    for z in shelves: m.box((0, 0.002, z - 0.010), (2 * w - 0.062, 2 * d - 0.024, 0.020), 'Panel', col, bevel=0.003)
    cols = ('#7a2f2a', '#24324f', '#2f5d3a', '#c98f2c', '#5a3a6a', '#1f6f74', '#b8482f', '#d9cdb0', '#3a3f4a', '#8c1f3a', '#34699a', '#a86a2c')
    def row(z, x0, x1, tall, lean=False):
        x = x0
        while x < x1 - 0.014:
            t = min(r.uniform(0.014, 0.040), x1 - x); q = tall * r.uniform(0.74, 1.0); dp = r.uniform(0.17, 0.215); book(m, (x + t / 2, -d + 0.040 + dp / 2 + r.uniform(0, 0.012), z + q / 2 + 0.0005), t - 0.0012, q, dp, r.choice(cols), bands=r.choice((0, 1, 2, 2))); x += t
        if lean: q = tall * 0.86; book(m, (x + 0.055, -d + 0.14, z + q / 2 * math.cos(0.24) + 0.004), 0.026, q, 0.19, r.choice(cols), rot=(0, -14, 0))
    I = w - 0.036
    row(shelves[4], -I, 0.02, 0.235, True); row(shelves[3], -0.10, I, 0.235); row(shelves[2], -I, I - 0.32, 0.24); row(shelves[1], -I + 0.30, I, 0.255)
    # In between: a globe, a robot, board games, a ball, and a jar of marbles.
    c = Vector((0.27, 0.0, shelves[4])); m.lathe([(0.055, 0), (0.055, 0.008), (0.020, 0.016), (0.009, 0.030), (0.009, 0.048)], 'Wood', WALNUT, c=c, seg=26); m.ring(c + Vector((0, 0, 0.128)), 0.082, 0.0035, 'Steel', BRASS, rot=(90, 0, 0), seg=36, arc=250) if False else m.tube([c + Vector((0.084 * math.sin(a), 0, 0.128 - 0.084 * math.cos(a))) for a in (math.radians(-28 + 212 * k / 20) for k in range(21))], 0.0035, 'Steel', BRASS, seg=8)
    since = props.count(m, 'Gloss'); m.ball(c + Vector((0, 0, 0.128)), 0.075, 'Gloss', '#2f7fb5', seg=36, rot=(0, 23, 40)); land = lambda q: math.sin(q.x * 47 + 1) + math.sin(q.y * 39 + q.z * 21) + math.sin(q.z * 55 + 2 + q.x * 20); props.repaint(m, 'Gloss', since, lambda p, mid, k: rgb('#f2f2ea') if abs(mid.z - c.z - 0.128) > 0.066 else rgb('#5f9a4a') if land(mid - c) > 0.75 else rgb('#c9b06a') if land(mid - c) > 0.55 else k)
    m.merge(stored('ToyRobot'), at((-0.245, -0.02, shelves[3]), (0, 0, 16), 0.66), part=m.part)
    z = shelves[1]
    for k, (cc, t) in enumerate(((RED, 0.046), ('#2c6aa6', 0.040), (YELLOW, 0.050), ('#3b8f4f', 0.036))): m.box((-I + 0.145 + 0.004 * (k % 2), -0.004, z + t / 2), (0.265, 0.230, t - 0.001), 'Paint', cc, bevel=0.0015, seg=1, rot=(0, 0, (-3, 2, -1, 4)[k])); m.box((-I + 0.145, -0.122 - 0.0004, z + t / 2), (0.150, 0.003, t * 0.5), 'Paint', WHITE, rot=(0, 0, (-3, 2, -1, 4)[k])); z += t
    for k in range(2): m.ball((-I + 0.10 + 0.075 * k, -0.03, z + 0.022), 0.022, 'Gloss', (WHITE, BLACK)[k], seg=16)
    c = Vector((I - 0.165, -0.01, shelves[2])); m.ball(c + Vector((0, 0, 0.105)), 0.105, 'Leather', '#d2692a', seg=36)
    for rt in ((0, 0, 0), (90, 0, 0), (90, 0, 90)): m.ring(c + Vector((0, 0, 0.105)), 0.1048, 0.0022, 'Rubber', INK, rot=rt, seg=44, sides=5)
    for s in (-1, 1): m.tube([c + Vector((s * (0.045 + 0.058 * math.sin(a) ** 2 * 1.0), -0.105 * math.sin(a) * 0.86, 0.105 + 0.105 * math.cos(a) * 0.9)) for a in ()] or [c, c + Vector((0, 0, 0.001))], 0.0001, 'Rubber', INK, seg=3)
    row(shelves[0], -I, 0.06, 0.29); [m.box((0.215, -0.01, shelves[0] + 0.052 + 0.1055 * k), (0.250, 0.235, 0.104), 'Paint', cc, bevel=0.003, seg=1) or m.box((0.215, -0.1285, shelves[0] + 0.052 + 0.1055 * k), (0.085, 0.003, 0.045), 'Paint', WHITE) for k, cc in enumerate(('#3f6f8c', '#a8432f'))]
    for k, words in enumerate(('BUGS', 'CARDS')): m.text(words, (0.215, -0.1305, shelves[0] + 0.052 + 0.1055 * k), 0.028, 'Paint', INK, deep=0.0005)


def ToyChest(m):
    w, d, h = 0.42, 0.24, 0.50; body, lid = '#2f7f8c', YELLOW
    m.box((0, 0, 0.225), (2 * w - 0.050, 2 * d - 0.050, 0.39), 'Panel', shade(body, 0.7))
    for s in (-1, 1):
        for k in range(4): m.box((0, s * (d - 0.022), 0.082 + 0.0955 * k), (2 * w - 0.050, 0.022, 0.0935), 'Paint', shade(body, 1 + 0.04 * (k % 2)), bevel=0.005); m.box((s * (w - 0.022), 0, 0.082 + 0.0955 * k), (0.022, 2 * d - 0.050, 0.0935), 'Paint', shade(body, 1 + 0.04 * (k % 2)), bevel=0.005)
        for q in (-1, 1): m.box((s * (w - 0.026), q * (d - 0.026), 0.225), (0.044, 0.044, 0.400), 'Paint', RED, bevel=0.007); m.ball((s * (w - 0.045), q * (d - 0.045), 0.022), (0.030, 0.030, 0.023), 'Wood', PINE, seg=18)
        # A rope to carry it by, through two holes.
        m.tube([(s * (w - 0.014), -0.075, 0.33), (s * (w - 0.004), -0.072, 0.325), (s * (w - 0.004), -0.045, 0.285), (s * (w - 0.003), 0, 0.270), (s * (w - 0.004), 0.045, 0.285), (s * (w - 0.004), 0.072, 0.325), (s * (w - 0.014), 0.075, 0.33)], 0.0095, 'Cloth', '#c8a874', seg=10, smooth_path=5)
        for y in (-0.075, 0.075): m.ring((s * (w - 0.010), y, 0.33), 0.014, 0.004, 'Steel', BRASS, rot=(0, 90, 0), seg=18)
    m.box((0, 0, h - 0.0345), (2 * w - 0.012, 2 * d - 0.012, 0.031), 'Paint', shade(lid, 0.92), bevel=0.006); m.box((0, 0, h - 0.012), (2 * w, 2 * d, 0.024), 'Paint', lid, bevel=0.009, seg=3)
    for s in (-1, 1): m.box((s * 0.26, -d + 0.004, h - 0.050), (0.030, 0.007, 0.075), 'Steel', BRASS, bevel=0.002); m.cyl((s * 0.26, -d + 0.000, h - 0.075), 0.007, 0.006, 'Steel', shade(BRASS, 0.8), rot=(90, 0, 0), seg=12)
    for k, (c, col) in enumerate(zip('TOYS', (WHITE, YELLOW, '#ff8a5c', LIME))): m.text(c, (-0.195 + 0.130 * k, -d + 0.0095, 0.225 + (0.012 if k % 2 else -0.008)), 0.185, 'Paint', col, deep=0.0035, rot=(90, (-7, 5, -4, 8)[k], 0))
    r = random.Random(4); star = lambda R: [(q * math.sin(k * math.pi / 5), q * math.cos(k * math.pi / 5)) for k, q in ((k, R if k % 2 == 0 else R * 0.43) for k in range(10))][::-1]
    for x, z, R, a in ((-0.335, 0.36, 0.020, 10), (0.335, 0.10, 0.022, -12), (-0.32, 0.09, 0.014, 25), (0.325, 0.335, 0.015, 5)): m.slab(star(R), 0.002, 'Paint', WHITE, m=move(x, -d + 0.0115, z) @ turn(x=90) @ turn(z=a))
    m.tube([(0.10, -d + 0.02, h - 0.052), (0.105, -d - 0.000, h - 0.056), (0.11, -d + 0.002, h - 0.085), (0.115, -d + 0.003, h - 0.105)], [0.012, 0.013, 0.013, 0.015], 'Cloth', '#c98f5a', seg=12, smooth_path=4, flat=0.6)  # somebody's arm that wants out


def BeanBagChair(m):
    col, other = PURPLE, '#4e2d7c'; n, k = 96, 34; bm = bmesh.new(); rows = []; cs = []
    def at_(a, t):
        t = min(1.0, max(0.0, t)); z = 0.56 * t; r = 0.405 * (math.sin(math.pi * (0.10 + 0.90 * min(1, t * 1.03)) ** 0.78) ** 0.62) if t < 0.995 else 0.0
        seam = abs(math.sin(a * 4)); r *= 0.955 + 0.045 * seam ** 0.35; x, y = r * math.cos(a), r * math.sin(a)
        lean = 0.10 * t ** 1.6; dent = math.exp(-((x / 0.24) ** 2 + ((y + 0.10) / 0.22) ** 2)); y = y * (0.96 if y > 0 else 1.0) + lean * (1 - 0.3 * t)
        wr = 0.006 * math.sin(a * 13 + z * 41) * math.sin(z * 30 + a * 5) + 0.003 * math.sin(a * 29 - z * 60)
        z = z - 0.20 * dent * t ** 1.2 + 0.035 * t * max(0, math.sin(a)); return Vector((x * (1 + wr / 0.4), y * (1 + wr / 0.4), max(0.0, z + wr * t)))
    for j in range(k + 1): rows.append([bm.verts.new(at_(i * math.tau / n, j / k)) for i in range(n)])
    for a, b in zip(rows, rows[1:]):
        for i in range(n): bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    bm.faces.new(rows[0][::-1]); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4); since = props.count(m, 'Cloth'); m.add(bm, 'Cloth', col, smooth=80); props.repaint(m, 'Cloth', since, lambda p, mid, c: rgb(other) if int((math.atan2(mid.y - 0.05, mid.x) % math.tau) / (math.pi / 4)) % 2 else c)
    for q in range(8): m.tube([at_(q * math.pi / 4, t / 30) * 1.004 + Vector((0, 0, 0.001)) for t in range(1, 30)], 0.0042, 'Cloth', '#e0a93a', seg=6)
    top = at_(0, 1.0); m.lathe([(0.030, 0), (0.030, 0.006), (0.014, 0.011), (0, 0.012)], 'Cloth', '#e0a93a', c=top + Vector((0, 0, -0.004)), seg=20); m.tube([top + Vector((-0.03, 0.02, 0.005)), top + Vector((-0.026, 0.03, 0.035)), top + Vector((0.026, 0.03, 0.035)), top + Vector((0.03, 0.02, 0.005))], 0.006, 'Cloth', '#e0a93a', seg=8, flat=0.5, smooth_path=5)


def WallShelf(m):
    w, d, h = 0.40, 0.10, 0.42; z = 0.135; iron = '#2b2b30'
    m.box((0, 0, z - 0.011), (2 * w, 2 * d - 0.004, 0.022), 'Wood', '#9a6a3c', bevel=0.004); m.box((0, d - 0.008, z + 0.018), (2 * w - 0.01, 0.012, 0.036), 'Wood', '#9a6a3c', bevel=0.004)
    for s in (-1, 1):
        x = s * 0.27; m.box((x, d - 0.004, z - 0.075), (0.022, 0.008, 0.120), 'Steel', iron, bevel=0.002); m.box((x, 0.015, z - 0.025), (0.018, 0.150, 0.006), 'Steel', iron, bevel=0.002)
        m.tube([(x, d - 0.010, z - 0.125), (x, d - 0.040, z - 0.112), (x, 0.030, z - 0.070), (x, -0.030, z - 0.042), (x, -0.055, z - 0.030)], 0.0055, 'Steel', iron, seg=8, smooth_path=4)
        m.tube([(x, d - 0.016 - 0.020 - 0.017 * math.cos(a) * (1 - a / 12), z - 0.055 + 0.017 * math.sin(a) * (1 - a / 12)) for a in (k * 0.5 for k in range(19))], 0.0035, 'Steel', iron, seg=6)
    # Cups, a rocket, a robot, a rock that may be a fossil, and somebody's portrait.
    def cup(c, size, col):
        keep, m.place = m.place, m.place @ at(c, size=size); m.box((0, 0, 0.014), (0.058, 0.058, 0.028), 'Gloss', '#2a1a14', bevel=0.003); m.box((0, -0.0295, 0.014), (0.036, 0.001, 0.014), 'Steel', BRASS); m.lathe([(0.020, 0.028), (0.020, 0.033), (0.007, 0.042), (0.006, 0.062), (0.012, 0.070), (0.030, 0.092), (0.037, 0.130), (0.041, 0.150), (0.038, 0.150), (0.033, 0.128), (0.020, 0.094), (0, 0.088)], 'Steel', col, seg=30, caps=False)
        for s in (-1, 1): m.tube([(s * 0.036, 0, 0.138), (s * 0.058, 0, 0.140), (s * 0.060, 0, 0.115), (s * 0.044, 0, 0.098), (s * 0.030, 0, 0.096)], 0.003, 'Steel', col, seg=8, smooth_path=4)
        m.place = keep
    cup((-0.325, -0.005, z), 1.25, '#d9a72e'); cup((-0.225, 0.015, z), 0.82, '#b9bdc2')
    m.merge(stored('ToyRobot'), at((-0.125, -0.005, z), (0, 0, -12), 0.60), part=m.part)
    c = Vector((0.125, 0.0, z)); m.lathe([(0.022, 0.030), (0.030, 0.060), (0.034, 0.110), (0.031, 0.165), (0.021, 0.210), (0.008, 0.245), (0, 0.255)], 'Gloss', WHITE, c=c, seg=28); m.lathe([(0.0315, 0.163), (0.0214, 0.2085), (0.0084, 0.2455), (0, 0.262)], 'Gloss', RED, c=c + Vector((0, 0, 0.001)), seg=28, size=1.02, caps=False) if False else m.lathe([(0.0322, 0.162), (0.0222, 0.2095), (0.0092, 0.246), (0, 0.262)], 'Gloss', RED, c=c, seg=28, caps=False)
    m.lathe([(0.0345, 0.080), (0.0352, 0.100), (0.0345, 0.100)], 'Gloss', BLACK, c=c, seg=28, caps=False); m.cyl(c + Vector((0, -0.033, 0.135)), 0.011, 0.006, 'Steel', CHROME, rot=(90, 0, 0), seg=20); m.cyl(c + Vector((0, -0.035, 0.135)), 0.008, 0.005, 'Gloss', '#5fa6c9', rot=(90, 0, 0), seg=20)
    for k in range(4): m.slab([(0.020, 0.085), (0.020, 0.030), (0.062, 0.0), (0.058, 0.042)][::-1], 0.004, 'Gloss', RED, m=Matrix.Translation(c) @ turn(z=45 + 90 * k) @ move(0, 0.002, 0) @ turn(x=90), bevel=0.001)
    c = Vector((0.232, -0.015, z)); m.ball(c + Vector((0, 0, 0.022)), (0.036, 0.028, 0.023), 'Plaster', '#8d8577', seg=9, smooth=20, rot=(0, 0, 20)); m.tube([c + Vector((0.017 * math.cos(a) * (1 - a / 16), -0.026, 0.022 + 0.017 * math.sin(a) * (1 - a / 16))) for a in (k * 0.5 for k in range(24))], 0.0032, 'Plaster', '#c9bfa8', seg=6)
    keep, m.place = m.place, m.place @ at((0.335, 0.040, z + 0.066), (-10, 0, 0)); m.box((0, 0, 0), (0.100, 0.010, 0.130), 'Wood', '#c9a24a', bevel=0.003); m.box((0, -0.0052, 0), (0.082, 0.002, 0.112), 'Gloss', '#9fc4cc'); disc = lambda x, q, rx, rz, col, y: m.slab([(x + rx * math.cos(a), q + rz * math.sin(a)) for a in (k * math.tau / 24 for k in range(24))], 0.0006, 'Paint', col, m=move(0, y, 0) @ turn(x=90))
    m.slab([(0.034 * math.cos(a), -0.056 + 0.045 * math.sin(a)) for a in (k * math.pi / 16 for k in range(17))], 0.0006, 'Paint', '#3b7d4f', m=move(0, -0.0064, 0) @ turn(x=90)); disc(0, 0.008, 0.024, 0.026, '#5a3a26', -0.0070); disc(0, 0.002, 0.020, 0.022, '#e8b48a', -0.0077); [disc(s * 0.007, 0.004, 0.002, 0.003, INK, -0.0084) for s in (-1, 1)]; m.place = keep


def ShagRug(m):
    R = 0.80; r = random.Random(9); bands = (('#e8792a', 0.30), ('#f0b429', 0.52), ('#c8451f', 0.68), ('#7a2f1a', 1.0)); colour = lambda q: next(c for c, e in bands if q <= e + 1e-6)
    for (c, e), (_, e0) in zip(bands, (('', 0.0),) + bands): m.lathe([(R * e0, 0.0), (R * e0, 0.010), (R * e, 0.010), (R * e, 0.0)] if e0 else [(0, 0.010), (R * e, 0.010), (R * e, 0.0)][::-1], 'Cloth', shade(c, 0.62), seg=64, caps=False)
    bm, groups = None, {}
    for i in range(5200):  # threads, each a bent blade
        q = math.sqrt((i + 0.5) / 5200); a = i * 2.39996; x, y = q * R * math.cos(a), q * R * math.sin(a); groups.setdefault((colour(min(1, max(0, q + r.uniform(-0.012, 0.012)))), i % 3), []).append((x, y))
    for (c, v), pts in groups.items():
        bm = bmesh.new()
        for x, y in pts:
            t = r.uniform(0, math.tau); lx, ly = 0.020 * math.cos(t), 0.020 * math.sin(t); wx, wy = -0.0062 * math.sin(t), 0.0062 * math.cos(t); h = r.uniform(0.019, 0.029); lim = min(1.0, 0.815 / max(1e-3, math.hypot(x + lx, y + ly)))
            p = [bm.verts.new((x - wx, y - wy, 0.008)), bm.verts.new((x + wx, y + wy, 0.008)), bm.verts.new((x + lx * 0.35 + wx * 0.9, y + ly * 0.35 + wy * 0.9, h * 0.8)), bm.verts.new((x + lx * 0.35 - wx * 0.9, y + ly * 0.35 - wy * 0.9, h * 0.8)), bm.verts.new(((x + lx) * lim, (y + ly) * lim, h))]
            bm.faces.new((p[0], p[1], p[2], p[3])); bm.faces.new((p[3], p[2], p[4]))
        m.add(bm, 'Cloth', shade(c, (0.86, 1.0, 1.16)[v]), smooth=0)


def CheckerRug(m):
    w, d = 0.92, 0.65; nx, ny = 14, 10; q = 2 * (w - 0.055) / nx; r = random.Random(2); m.box((0, 0, 0.005), (2 * w, 2 * d, 0.010), 'Cloth', '#17171c', bevel=0.004)
    for i in range(nx):
        for j in range(ny):
            c = ('#f2eee4', '#17171c')[(i + j) % 2]; hot = {(3, 6): PINK, (4, 6): TEAL, (10, 3): YELLOW, (9, 2): PINK, (11, 7): TEAL, (2, 2): YELLOW}.get((i, j)); p = ((i - (nx - 1) / 2) * q, (j - (ny - 1) / 2) * (2 * (d - 0.055) / ny)); m.box((*p, 0.0125), (q - 0.0015, 2 * (d - 0.055) / ny - 0.0015, 0.009), 'Cloth', hot or shade(c, r.uniform(0.93, 1.04)), bevel=0.0035, seg=2)
    for s in (-1, 1):
        m.box((0, s * (d - 0.026), 0.0125), (2 * w - 0.02, 0.030, 0.008), 'Cloth', PINK, bevel=0.003); m.box((s * (w - 0.026), 0, 0.0125), (0.030, 2 * d - 0.075, 0.008), 'Cloth', TEAL, bevel=0.003)
        for k in range(64): y = (k - 31.5) * (2 * d - 0.02) / 64; m.tube([(s * (w - 0.004), y, 0.006), (s * (w + 0.012), y + r.uniform(-0.002, 0.002), 0.005), (s * (w + 0.028), y + r.uniform(-0.005, 0.005), 0.003)], 0.0026, 'Cloth', '#f2eee4', seg=5)


# ---------------------------------------------------------------- lights, music, neon

def DeskLamp(m):
    col = '#2f8f6a'; m.lathe([(0.086, 0), (0.088, 0.004), (0.086, 0.014), (0.070, 0.021), (0.024, 0.026), (0.016, 0.034), (0, 0.034)], 'Paint', col, c=(0, 0.080, 0), seg=44); m.ring((0, 0.080, 0.003), 0.084, 0.003, 'Rubber', INK, seg=44, sides=6)
    m.cyl((0.050, 0.060, 0.022), 0.009, 0.010, 'Plastic', RED, seg=16, bevel=0.002); a, b, c = Vector((0, 0.080, 0.040)), Vector((0, 0.150, 0.235)), Vector((0, 0.005, 0.405))
    for p, q in ((a, b), (b, c)):
        for s in (-1, 1): off = Vector((s * 0.011, 0, 0)); m.tube([p + off, q + off], 0.0036, 'Steel', CHROME, seg=10)
        way = (q - p).normalized(); side = Vector((0, -way.z, way.y)) * 0.0; n = 13
        m.tube([p + way * 0.020 + side + Vector((0.0062 * math.cos(k * 0.9), 0, 0)) + Vector((0, way.z, -way.y)) * 0.0062 * math.sin(k * 0.9) + way * 0.080 * k / 90 for k in range(91)], 0.0011, 'Steel', '#8a8d91', seg=5)
    for p in (a, b, c): m.cyl(p, 0.013, 0.030, 'Paint', col, rot=(0, 90, 0), seg=20, bevel=0.003); [m.cyl(p + Vector((s * 0.0185, 0, 0)), 0.009, 0.009, 'Plastic', BLACK, rot=(0, 90, 0), seg=10, bevel=0.002) for s in (-1, 1)]
    keep, m.place = m.place, m.place @ Matrix.Translation(c) @ turn(x=-32); m.lathe([(0.016, 0.052), (0.021, 0.048), (0.026, 0.030), (0.030, 0.012), (0.052, -0.030), (0.074, -0.066), (0.078, -0.072), (0.075, -0.072), (0.050, -0.032), (0.026, 0.008), (0, 0.012)], 'Paint', col, c=(0, -0.045, -0.010), seg=40, caps=False)
    m.ring((0, -0.045, -0.082), 0.0765, 0.0022, 'Steel', CHROME, seg=40, sides=6); m.lathe([(0, -0.068), (0.016, -0.064), (0.027, -0.050), (0.029, -0.036), (0.022, -0.018), (0.014, 0.000)], 'Glow', '#fff0c8', c=(0, -0.045, -0.010), seg=24, caps=False)
    for k in range(6): m.box((0.0245 * math.cos(k * math.pi / 3), -0.045 + 0.0245 * math.sin(k * math.pi / 3), 0.022), (0.003, 0.010, 0.020), 'Paint', INK, rot=(0, 0, 60 * k))
    m.place = keep; m.tube([(0, 0.080 + 0.082, 0.010), (0.01, 0.172, 0.006), (0.04, 0.176, 0.0035), (0.09, 0.172, 0.0035)], 0.003, 'Rubber', INK, seg=6, smooth_path=4); m.tube([c + Vector((0.004, 0.012, 0.012)), c + Vector((0.004, 0.060, -0.03)), b + Vector((0.004, 0.022, 0.020)), b + Vector((0.004, 0.012, -0.02)), a + Vector((0.004, 0.020, 0.015))], 0.0024, 'Rubber', INK, seg=6, smooth_path=6)


def MegaLava(m):
    m.lathe([(0.083, 0), (0.085, 0.006), (0.080, 0.016), (0.060, 0.060), (0.044, 0.105), (0.041, 0.115), (0.046, 0.128), (0.060, 0.165), (0.064, 0.176), (0.061, 0.180)], 'Steel', '#c9ccd2', seg=48, caps=True)
    m.lathe([(0.058, 0.174), (0.0635, 0.200), (0.0655, 0.235), (0.062, 0.300), (0.052, 0.375), (0.041, 0.440), (0.038, 0.452)], 'Glow', '#4a0f9a', seg=48, caps=False); m.lathe([(0.043, 0.443), (0.044, 0.449), (0.036, 0.485), (0.030, 0.505), (0.022, 0.514), (0, 0.518)], 'Steel', '#c9ccd2', seg=48)
    for z in (0.066, 0.140, 0.170): m.ring((0, 0, z), (0.0585, 0.0515, 0.0628)[(0.066, 0.140, 0.170).index(z)], 0.0018, 'Steel', '#8a8d95', seg=48, sides=6)
    out = lambda z: 0.0655 - max(0, z - 0.235) * 0.115 if z > 0.235 else 0.0635
    for a, z, r, s in ((250, 0.215, 0.040, 1.1), (30, 0.205, 0.038, 1.0), (140, 0.212, 0.038, 1.1), (285, 0.300, 0.026, 1.5), (100, 0.285, 0.024, 1.2), (190, 0.330, 0.020, 1.3), (10, 0.345, 0.021, 1.5), (260, 0.385, 0.014, 1.0), (75, 0.400, 0.016, 1.2), (320, 0.412, 0.012, 1.0), (165, 0.420, 0.011, 1.2), (225, 0.260, 0.012, 1.0)):
        q = out(z) - r * 0.93 + 0.0022; m.ball((q * math.cos(math.radians(a)), q * math.sin(math.radians(a)), z), (r, r, r * s), 'Glow', '#ff4f8c' if z > 0.25 else '#ff7a5a', seg=22)
    m.cyl((0, 0.080, 0.012), 0.006, 0.008, 'Plastic', INK, rot=(90, 0, 0), seg=12); m.cyl((0.0, -0.0775, 0.020), 0.006, 0.006, 'Plastic', RED, rot=(75, 0, 0), seg=14)


def NeonSign(m):
    w, h = 0.46, 0.46; board = '#1c1c26'; back = 0.05; y0 = 0.026
    m.slab([(x, z + h / 2) for x, z in rounded(2 * w - 0.01, h - 0.012, 0.05, 8)], 0.012, 'Plastic', board, m=move(0, y0 + 0.012, 0) @ turn(x=90), bevel=0.003)
    for sx in (-1, 1):
        for sz in (0.05, h - 0.05): m.cyl((sx * (w - 0.055), (y0 + back) / 2 + 0.006, sz), 0.009, back - y0 - 0.012, 'Steel', CHROME, rot=(90, 0, 0), seg=14); m.cyl((sx * (w - 0.055), y0 - 0.002, sz), 0.012, 0.006, 'Steel', CHROME, rot=(90, 0, 0), seg=18, bevel=0.002)
    y = -0.010
    def tube(pts, col, r=0.0072, smooth=4, legs=True):
        m.tube([(x, y, z) for x, z in pts], r, 'Glow', col, seg=10, smooth_path=smooth)
        if legs:
            for x, z in (pts[0], pts[-1]): m.tube([(x, y, z), (x, y + 0.012, z), (x, y0, z)], r * 1.06, 'Plastic', INK, seg=10); m.cyl((x, y0 - 0.002, z), r * 1.7, 0.006, 'Plastic', INK, rot=(90, 0, 0), seg=12)
        x, z = pts[len(pts) // 2]; m.tube([(x, y0, z), (x, y + r, z)], 0.0028, 'Gloss', '#b9c4cc', seg=6); m.ring((x, y, z), r + 0.0012, 0.0012, 'Steel', CHROME, rot=(0, 90, 0), seg=12, sides=5)
    # OPEN, by hand, in pink; a moon, a star, a wave below, and two lines round it.
    pink, blue, warm = '#ff3f8e', '#38b8ff', '#ffd24a'; O = lambda cx, cz, a, b, fr=100, to=440, n=22: [(cx + a * math.cos(math.radians(fr + (to - fr) * k / n)), cz + b * math.sin(math.radians(fr + (to - fr) * k / n))) for k in range(n + 1)]
    z = 0.235; tube(O(-0.265, z, 0.062, 0.082), pink, 0.0085, 0)
    tube([(-0.160, z - 0.085), (-0.160, z), (-0.160, z + 0.078), (-0.112, z + 0.083), (-0.078, z + 0.046), (-0.108, z + 0.006), (-0.150, z + 0.002)], pink, 0.0085)
    tube([(0.030, z + 0.040), (0.012, z + 0.080), (-0.030, z + 0.074), (-0.040, z + 0.032), (-0.004, z + 0.004), (-0.044, z - 0.020), (-0.044, z - 0.066), (-0.004, z - 0.086), (0.038, z - 0.052)], pink, 0.0085)
    tube([(0.090, z - 0.085), (0.090, z), (0.092, z + 0.080), (0.130, z + 0.010), (0.168, z - 0.082), (0.170, z), (0.170, z + 0.085)], pink, 0.0085, 3)
    q = lambda a: (0.292 + 0.052 * math.cos(a), z + 0.012 + 0.056 * math.sin(a)); tube([q(math.radians(d)) for d in range(60, 301, 20)] + [(0.300, z - 0.010), (0.288, z + 0.012), (0.300, z + 0.040)] + [q(math.radians(62))], warm, 0.0068, 2)
    star = [(0.356 + R * math.sin(k * math.pi / 5), z + 0.045 + R * math.cos(k * math.pi / 5)) for k, R in ((k, 0.026 if k % 2 == 0 else 0.011) for k in range(11))]; tube(star, warm, 0.0045, 0, False)
    for off, col in ((0.0, blue), (0.020, '#7a4bff')): pts = [(x, zz + h / 2) for x, zz in rounded(2 * w - 0.10 - 2 * off, h - 0.095 - 2 * off, 0.055 - off * 0.6, 8)]; tube(pts[4:] + pts[:3], col, 0.0055, 0)
    tube([(-0.30 + 0.05 * k, 0.098 + (0.012 if k % 2 else -0.012)) for k in range(13)], blue, 0.0055, 4)
    m.box((0, y0 + 0.018, 0.020), (0.16, 0.014, 0.030), 'Plastic', BLACK, bevel=0.003) ; m.tube([(0.07, y0 + 0.017, 0.012), (0.10, y0 + 0.020, 0.006), (0.20, y0 + 0.020, 0.008), (0.30, y0 + 0.020, 0.020)], 0.003, 'Rubber', INK, seg=6, smooth_path=4)


def StringLights(m):
    w, h = 0.95, 0.40; back = 0.036; hooks = [(-w + 0.03, 0.36), (-0.47, 0.37), (0, 0.36), (0.47, 0.37), (w - 0.03, 0.36)]; cols = ('#ff4a3a', '#ffc12e', '#3fd45a', '#38a8ff', '#ff5ac8'); n = 0; r = random.Random(6); line = []
    for (x0, z0), (x1, z1) in zip(hooks, hooks[1:]):
        for k in range(17): t = k / 17; sag = 0.155 + 0.03 * math.sin(x0 * 7); line.append((x0 + (x1 - x0) * t, 0.014 + 0.012 * math.cos(math.tau * t), z0 + (z1 - z0) * t - sag * 4 * t * (1 - t)))
    line.append((hooks[-1][0], 0.026, hooks[-1][1])); m.tube(line, 0.0030, 'Rubber', '#1f5a34', seg=6); m.tube([(x, y - 0.004 * math.sin(i * 1.3), z + 0.004 * math.cos(i * 1.3)) for i, (x, y, z) in enumerate(line)], 0.0022, 'Rubber', '#2a6e42', seg=5)
    for x, z in hooks: m.cyl((x, back - 0.002, z + 0.004), 0.010, 0.004, 'Plastic', WHITE, rot=(90, 0, 0), seg=16); m.tube([(x, back - 0.003, z + 0.004), (x, 0.022, z + 0.002), (x, 0.018, z - 0.006), (x, 0.012, z - 0.004), (x, 0.010, z + 0.005)], 0.0022, 'Steel', BRASS, seg=6, smooth_path=3)
    for i in range(2, len(line) - 1, 3):
        x, y, z = line[i]; a = r.uniform(-16, 16); keep, m.place = m.place, m.place @ at((x, y - 0.004, z), (r.uniform(-8, 4), a, 0)); m.lathe([(0.0055, 0.004), (0.0085, -0.002), (0.0085, -0.020), (0.0070, -0.024)][::-1], 'Plastic', '#1f5a34', seg=14)
        m.lathe([(0, -0.068), (0.0035, -0.062), (0.0095, -0.050), (0.0135, -0.036), (0.0120, -0.026), (0.0075, -0.020)], 'Glow', cols[n % 5], seg=16, caps=False); m.place = keep; n += 1


def StereoTower(m):
    d, h = 0.20, 1.06; dark = '#1d1d21'; face = '#2a2a30'; Y = -d + 0.012
    # The rack: a plinth, sides, a glass door that's open wide enough to see nothing of, and what's in it.
    for s in (-1, 1): m.box((s * 0.213, 0.004, 0.465), (0.018, 2 * d - 0.028, 0.90), 'Panel', '#3a2a22', bevel=0.003)
    m.box((0, 0.004, 0.035), (0.410, 2 * d - 0.03, 0.050), 'Panel', '#3a2a22', bevel=0.003); m.box((0, 0.002, 0.920), (0.450, 2 * d - 0.012, 0.022), 'Panel', '#3a2a22', bevel=0.005); m.box((0, d - 0.018, 0.48), (0.410, 0.008, 0.86), 'Panel', '#241a15'); m.box((0, 0.006, 0.335), (0.410, 2 * d - 0.05, 0.014), 'Panel', '#3a2a22')
    for sx in (-1, 1):
        for sy in (-1, 1): m.cyl((sx * 0.19, sy * 0.16, 0.006), 0.018, 0.012, 'Rubber', INK, seg=14)
    r = random.Random(14); x = -0.198
    while x < 0.185: t = r.uniform(0.0035, 0.006); m.box((x + t / 2, 0.012 + r.uniform(-0.008, 0.006), 0.062 + 0.118), (t - 0.0006, 0.300, 0.236), 'Paint', r.choice((RED, NAVY, '#d9cdb0', TEAL, BLACK, YELLOW, '#6b4326', PINK, '#4a6a3a', WHITE))); x += t
    def unit(z, high, col=face):
        m.box((0, 0.006, z + high / 2), (0.400, 0.340, high - 0.004), 'Plastic', dark, bevel=0.003); m.box((0, Y + 0.004, z + high / 2), (0.402, 0.014, high - 0.004), 'Steel', col, bevel=0.003); [m.cyl((s * 0.19, Y - 0.004, z + q), 0.0035, 0.003, 'Steel', CHROME, rot=(90, 0, 0), seg=8) for s in (-1, 1) for q in (0.010, high - 0.010)]
    y = Y - 0.004
    def dial(x, z, r_, col=CHROME, a=30): m.lathe([(r_ * 1.08, 0), (r_, 0.004), (r_ * 0.94, 0.017), (r_ * 0.86, 0.019), (0, 0.019)], 'Steel', col, c=(x, y, z), rot=(90, 0, 0), seg=26); m.box((x + r_ * 0.55 * math.sin(math.radians(a)), y - 0.0195, z + r_ * 0.55 * math.cos(math.radians(a))), (0.0024, 0.0015, r_ * 0.7), 'Paint', RED, rot=(0, a, 0))
    # An amplifier.
    z = 0.345; unit(z, 0.120); dial(0.135, z + 0.060, 0.030, CHROME, 60); [dial(-0.040 + 0.045 * k, z + 0.038, 0.011, '#8a8d91', (-20, 10, 40)[k]) for k in range(3)]; m.box((-0.125, y - 0.002, z + 0.060), (0.110, 0.004, 0.070), 'Gloss', INK, bevel=0.001, seg=1)
    for s in (0, 1): c = (-0.152 + 0.054 * s, z + 0.040); m.slab([(0.022 * math.cos(a), 0.034 * math.sin(a)) for a in (math.radians(20 + 140 * k / 10) for k in range(11))] , 0.001, 'Glow', '#ffcf7a', m=move(c[0], y - 0.0042, c[1] + 0.006) @ turn(x=90)); m.box((c[0] + 0.006 * (1 if s else -0.6), y - 0.0058, c[1] + 0.022), (0.0014, 0.001, 0.034), 'Paint', INK, rot=(0, 18 if s else -12, 0))
    for k in range(4): m.box((-0.035 + 0.030 * k, y - 0.003, z + 0.085), (0.016, 0.008, 0.008), 'Plastic', '#c9ccd0', bevel=0.001, seg=1)
    # An equalizer: sliders, and lights that dance.
    z = 0.468; unit(z, 0.098)
    for k in range(10):
        x = -0.165 + 0.0205 * k; m.box((x, y - 0.0005, z + 0.049), (0.0025, 0.001, 0.060), 'Plastic', INK); m.box((x, y - 0.004, z + 0.049 + 0.020 * math.sin(k * 0.9 + 1)), (0.0125, 0.008, 0.006), 'Plastic', '#d9dcdf', bevel=0.001, seg=1)
    for k in range(9):
        lit = 2 + int(3.4 + 3 * math.sin(k * 1.25 + 0.5))
        for q in range(8): m.box((0.058 + 0.0145 * k, y - 0.001, z + 0.0215 + 0.0078 * q), (0.0110, 0.0018, 0.0050), 'Glow' if q < lit else 'Plastic', ('#39ff6a' if q < 5 else '#ffc53a' if q < 7 else '#ff4030') if q < lit else '#22302a')
    # Two tape decks.
    z = 0.569; unit(z, 0.150)
    for s in (-1, 1):
        x = s * 0.098; m.box((x, y - 0.003, z + 0.088), (0.150, 0.008, 0.098), 'Gloss', INK, bevel=0.003); m.box((x, y - 0.0075, z + 0.086), (0.104, 0.002, 0.064), 'Plastic', (WHITE, YELLOW)[s > 0], bevel=0.001, seg=1); m.box((x, y - 0.0088, z + 0.082), (0.060, 0.0015, 0.020), 'Gloss', '#2a1a14'); m.box((x, y - 0.0088, z + 0.106), (0.088, 0.001, 0.012), 'Paint', (RED, TEAL)[s > 0])
        for q in (-1, 1): m.ring((x + q * 0.021, y - 0.0096, z + 0.082), 0.0062, 0.0014, 'Plastic', WHITE, rot=(90, 0, 0), seg=14, sides=5)
        for k in range(6): m.box((x - 0.0575 + 0.023 * k, y - 0.005, z + 0.021), (0.0205, 0.013, 0.015), 'Plastic', RED if k == 0 else '#b9bdc2', bevel=0.0015, seg=1, rot=(-8, 0, 0))
    # A CD player, its drawer out.
    z = 0.722; unit(z, 0.085); m.box((-0.080, y - 0.012, z + 0.056), (0.150, 0.026, 0.012), 'Plastic', '#3a3a42', bevel=0.002); m.box((0.055, y - 0.001, z + 0.055), (0.090, 0.002, 0.026), 'Gloss', '#0a1a1a'); m.text('08 3:27', (0.055, y - 0.0025, z + 0.054), 0.020, 'Glow', '#3affd0', deep=0.0004); [m.box((-0.015 + 0.026 * k, y - 0.003, z + 0.022), (0.019, 0.007, 0.009), 'Plastic', '#b9bdc2', bevel=0.001, seg=1) for k in range(5)]; dial(0.160, z + 0.042, 0.013); m.text('COMPACT', (-0.100, y - 0.0006, z + 0.022), 0.010, 'Paint', '#b9bdc2', deep=0.0002)
    z = 0.810; m.box((0, 0.006, z + 0.045), (0.400, 0.330, 0.086), 'Plastic', INK); [m.box((-0.186 + 0.0128 * k, -0.150, z + 0.044), (0.0108, 0.070, 0.066), 'Paint', r.choice(cols_), bevel=0.0008, seg=1) for cols_ in ((RED, NAVY, TEAL, YELLOW, WHITE, PINK, PURPLE, '#3b8f4f'),) for k in range(30)]
    # On top a record player, its lid open, playing.
    z = 0.931; m.box((0, 0.004, z + 0.028), (0.440, 0.350, 0.050), 'Wood', '#6b4326', bevel=0.006); m.box((0, 0.004, z + 0.055), (0.425, 0.336, 0.006), 'Steel', '#9da1a6', bevel=0.002, seg=1); c = Vector((-0.050, 0.000, z + 0.058)); m.cyl(c + Vector((0, 0, 0.006)), 0.150, 0.012, 'Steel', CHROME, seg=60, bevel=0.002); m.cyl(c + Vector((0, 0, 0.0135)), 0.146, 0.003, 'Gloss', INK, seg=60)
    [m.ring(c + Vector((0, 0, 0.0150)), q, 0.0005, 'Gloss', '#2c2c32', seg=60, sides=4) for q in (0.07, 0.083, 0.096, 0.109, 0.122, 0.135)]; m.cyl(c + Vector((0, 0, 0.0155)), 0.050, 0.001, 'Paint', ORANGE, seg=40); m.cyl(c + Vector((0, 0, 0.0165)), 0.018, 0.001, 'Paint', WHITE, seg=24); m.cyl(c + Vector((0, 0, 0.022)), 0.003, 0.014, 'Steel', CHROME, seg=10)
    q = Vector((0.165, 0.105, z + 0.058)); m.cyl(q + Vector((0, 0, 0.012)), 0.024, 0.024, 'Steel', '#8a8d91', seg=24, bevel=0.003); m.cyl(q + Vector((0, 0, 0.030)), 0.012, 0.016, 'Steel', CHROME, seg=18); m.tube([q + Vector((0.004, 0.045, 0.035)), q + Vector((0, 0, 0.036)), q + Vector((-0.010, -0.120, 0.034)), q + Vector((-0.055, -0.165, 0.026))], 0.0042, 'Steel', CHROME, seg=10, smooth_path=4); m.box(q + Vector((-0.064, -0.172, 0.023)), (0.016, 0.030, 0.012), 'Plastic', BLACK, rot=(0, 0, -40), bevel=0.002); m.cyl(q + Vector((0.004, 0.050, 0.035)), 0.012, 0.022, 'Steel', '#8a8d91', rot=(90, 0, 0), seg=18)
    for k in range(2): m.box((0.180, -0.130 + 0.026 * k, z + 0.061), (0.022, 0.014, 0.006), 'Plastic', (RED, BLACK)[k], bevel=0.002)
    # The speakers.
    for s in (-1, 1):
        x = s * 0.337; H = 0.86; m.box((x, 0.006, H / 2 + 0.012), (0.222, 2 * d - 0.026, H), 'Wood', '#5a3a26', bevel=0.005); m.box((x, Y - 0.001, H / 2 + 0.012), (0.202, 0.012, H - 0.024), 'Plastic', dark, bevel=0.003)
        for z, R in ((0.24, 0.086), (0.52, 0.064), (0.72, 0.034)):
            m.ring((x, y - 0.004, z), R, 0.0065, 'Steel' if R > 0.04 else 'Plastic', CHROME if R > 0.04 else GREY, rot=(90, 0, 0), seg=44); m.lathe([(R * 0.98, 0.004), (R * 0.90, 0.009), (R * 0.80, 0.003), (R * 0.34, -0.022), (0.0, -0.022)], 'Rubber', '#26262b', c=(x, y, z), rot=(90, 0, 0), seg=44, caps=False); m.lathe([(R * 0.38, -0.018), (R * 0.30, -0.006), (R * 0.15, 0.001), (0, 0.003)], 'Gloss', ('#c9a24a' if R < 0.07 else '#17171c'), c=(x, y, z), rot=(90, 0, 0), seg=28, caps=False)
            for k in range(6): a = math.radians(30 + 60 * k); m.cyl((x + (R + 0.0005) * math.cos(a), y - 0.0105, z + (R + 0.0005) * math.sin(a)), 0.003, 0.002, 'Steel', '#6d6e73', rot=(90, 0, 0), seg=8)
        m.cyl((x - 0.06, y - 0.0005, 0.085), 0.021, 0.003, 'Paint', INK, rot=(90, 0, 0), seg=24); m.ring((x - 0.06, y - 0.002, 0.085), 0.022, 0.003, 'Plastic', GREY, rot=(90, 0, 0), seg=24); m.box((x + 0.05, y - 0.001, 0.070), (0.060, 0.003, 0.016), 'Steel', BRASS); [m.cyl((x + q * 0.09, w_, 0.006), 0.014, 0.012, 'Rubber', INK, seg=12) for q in (-1, 1) for w_ in (-0.15, 0.15)]


def GuitarAmp(m):
    d = 0.23
    # The amplifier.
    x, w, h = 0.185, 0.46, 0.46; y = -0.10; dp = 0.24; cy = 0.055; m.box((x, cy, h / 2 + 0.022), (w, dp, h), 'Leather', '#1c1c20', bevel=0.016, seg=3); f = cy - dp / 2; m.box((x, f - 0.001, 0.205), (w - 0.044, 0.010, 0.325), 'Cloth', '#6b6354', bevel=0.003); r = random.Random(3)
    for k in range(3): m.box((x, f - 0.0035, 0.0), (0, 0, 0), 'Cloth', WHITE) if False else None
    m.tube([(x - w / 2 + 0.022, f - 0.006, 0.043), (x + w / 2 - 0.022, f - 0.006, 0.043), (x + w / 2 - 0.022, f - 0.006, 0.368), (x - w / 2 + 0.022, f - 0.006, 0.368), (x - w / 2 + 0.022, f - 0.006, 0.043)], 0.0032, 'Paint', WHITE, seg=6); m.box((x, f - 0.002, 0.420), (w - 0.044, 0.010, 0.070), 'Steel', '#c9a24a', bevel=0.002)
    for k in range(6): q = (x - 0.150 + 0.047 * k, f - 0.007, 0.418); m.lathe([(0.0145, 0), (0.0145, 0.003), (0.0105, 0.004), (0.0095, 0.017), (0, 0.018)], 'Plastic', BLACK, c=q, rot=(90, 0, 0), seg=20); a = -120 + 50 * k; m.box((q[0] + 0.006 * math.sin(math.radians(a)), q[1] - 0.0183, q[2] + 0.006 * math.cos(math.radians(a))), (0.0018, 0.0008, 0.008), 'Paint', WHITE, rot=(0, a, 0)); [m.box((q[0] + 0.0185 * math.sin(math.radians(b)), q[1] + 0.0002, q[2] + 0.0185 * math.cos(math.radians(b))), (0.001, 0.0006, 0.004), 'Paint', INK, rot=(0, b, 0)) for b in range(-135, 136, 27)]
    m.cyl((x - 0.196, f - 0.008, 0.418), 0.0085, 0.006, 'Steel', CHROME, rot=(90, 0, 0), seg=8); m.lathe([(0.008, 0), (0.007, 0.006), (0, 0.009)], 'Glow', '#ff3a2a', c=(x + 0.186, f - 0.007, 0.432), rot=(90, 0, 0), seg=16); m.box((x + 0.186, f - 0.009, 0.406), (0.010, 0.008, 0.014), 'Steel', CHROME, bevel=0.002); m.text('ELEVEN', (x + 0.115, f - 0.0085, 0.085), 0.050, 'Steel', '#e4c77a', deep=0.002, rot=(90, 0, 0))
    for sx in (-1, 1):
        for z in (0.022, h + 0.022):
            for sy in (0, 1): m.ball((x + sx * (w / 2 - 0.012), cy + (dp / 2 - 0.012) * (1 if sy else -1), z + (0.012 if z < 0.1 else -0.012)), 0.0175, 'Steel', CHROME, seg=14)
        [m.cyl((x + sx * 0.18, cy + q * 0.09, 0.011), 0.015, 0.022, 'Rubber', INK, seg=14) for q in (-1, 1)]; m.cyl((x + sx * 0.10, cy, h + 0.026), 0.013, 0.010, 'Steel', CHROME, seg=16, bevel=0.002)
    m.tube([(x - 0.105, cy, h + 0.028), (x - 0.085, cy, h + 0.048), (x, cy, h + 0.054), (x + 0.085, cy, h + 0.048), (x + 0.105, cy, h + 0.028)], 0.011, 'Leather', '#2a2a2e', seg=12, flat=0.5, smooth_path=5)
    # The stand, and on it the guitar, leaning back.
    X = -0.235; black = '#22222a'; m.tube([(X, 0.10, 0.62), (X, 0.075, 0.30), (X, 0.060, 0.13)], 0.009, 'Steel', black, seg=10)
    for s in (-1, 1): m.tube([(X, 0.062, 0.15), (X + s * 0.085, 0.00, 0.060), (X + s * 0.155, -0.075, 0.012)], 0.0085, 'Steel', black, seg=10, smooth_path=3); m.ball((X + s * 0.157, -0.078, 0.012), 0.012, 'Rubber', INK, seg=12); m.tube([(X, 0.056, 0.155), (X + s * 0.065, 0.045, 0.150), (X + s * 0.082, 0.00, 0.146), (X + s * 0.084, -0.055, 0.152), (X + s * 0.084, -0.066, 0.170)], 0.0085, 'Rubber', INK, seg=10, smooth_path=4)
    m.tube([(X, 0.062, 0.15), (X, 0.14, 0.07), (X, 0.205, 0.012)], 0.0085, 'Steel', black, seg=10, smooth_path=3); m.ball((X, 0.208, 0.012), 0.012, 'Rubber', INK, seg=12)
    for s in (-1, 1): m.tube([(X, 0.100, 0.62), (X + s * 0.030, 0.095, 0.632), (X + s * 0.036, 0.055, 0.640)], 0.007, 'Rubber', INK, seg=8, smooth_path=3)
    keep, m.place = m.place, m.place @ at((X, -0.012, 0.158), (-7.5, 0, 0)); body = '#d8362a'
    half = [(0.000, 0.000), (0.070, 0.004), (0.135, 0.030), (0.158, 0.085), (0.143, 0.140), (0.112, 0.185), (0.108, 0.225), (0.130, 0.270), (0.150, 0.320), (0.146, 0.365), (0.122, 0.372), (0.090, 0.330), (0.045, 0.306), (0.0, 0.302), (-0.040, 0.308), (-0.075, 0.345), (-0.100, 0.392), (-0.130, 0.402), (-0.150, 0.375), (-0.146, 0.310), (-0.120, 0.255), (-0.108, 0.205), (-0.118, 0.165), (-0.148, 0.120), (-0.156, 0.070), (-0.130, 0.025), (-0.070, 0.003)]
    out_, _ = kit.spline([Vector((x_ * 1.0, 0, z_)) for x_, z_ in half + half[:1]], [1] * (len(half) + 1), 4); outline = [(p.x, p.z) for p in out_[:-1]]
    m.slab(outline, 0.040, 'Gloss', body, m=move(0, 0.020, 0) @ turn(x=90), bevel=0.009); guard = [(-0.055, 0.300), (-0.095, 0.330), (-0.106, 0.300), (-0.092, 0.235), (-0.078, 0.190), (-0.052, 0.170), (0.060, 0.150), (0.105, 0.085), (0.132, 0.080), (0.128, 0.125), (0.095, 0.180), (0.092, 0.230), (0.105, 0.275), (0.095, 0.310), (0.045, 0.292), (-0.02, 0.290)]; g_, _ = kit.spline([Vector((a, 0, b)) for a, b in guard + guard[:1]], [1] * (len(guard) + 1), 3); m.slab([(p.x, p.z) for p in g_[:-1]][::-1], 0.0025, 'Plastic', '#f4f1e6', m=move(0, -0.0195, 0) @ turn(x=90))
    for z, t in ((0.255, 0), (0.205, 0), (0.158, 11)): m.box((0, -0.0245, z), (0.072, 0.008, 0.018), 'Plastic', '#f7f5ee', bevel=0.003, rot=(0, t, 0)); [m.cyl((q, -0.0288, z - q * math.tan(math.radians(t))), 0.0025, 0.0016, 'Steel', '#7a7d82', rot=(90, 0, 0), seg=8) for q in ((k - 2.5) * 0.0105 for k in range(6))]
    m.box((0, -0.0250, 0.112), (0.078, 0.009, 0.030), 'Steel', CHROME, bevel=0.002); [m.box(((k - 2.5) * 0.0105, -0.0305, 0.114), (0.0085, 0.005, 0.020), 'Steel', '#d9dcdf', bevel=0.001, seg=1) for k in range(6)]; m.tube([(0.034, -0.028, 0.110), (0.045, -0.050, 0.120), (0.060, -0.052, 0.200)], 0.0024, 'Steel', CHROME, seg=8, smooth_path=4); m.cyl((0.0608, -0.052, 0.206), 0.0038, 0.022, 'Plastic', WHITE, seg=10)
    for a, b in ((0.072, 0.146), (0.093, 0.120), (0.112, 0.096)): m.lathe([(0.0115, 0), (0.0100, 0.010), (0.0085, 0.012), (0, 0.012)], 'Plastic', WHITE, c=(a, -0.022, b), rot=(90, 0, 0), seg=18)
    m.box((0.035, -0.026, 0.182), (0.0022, 0.010, 0.0022), 'Plastic', WHITE); neck = lambda z: 0.0215 + (0.880 - z) / 0.6 * 0.0058
    loft(m, [[(-neck(z), -0.0215, z), (neck(z), -0.0215, z), (neck(z) * 0.93, -0.0075, z), (neck(z) * 0.45, 0.0015, z), (-neck(z) * 0.45, 0.0015, z), (-neck(z) * 0.93, -0.0075, z)] for z in (0.268, 0.45, 0.65, 0.760)], 'Wood', '#d9a964', caps=(True, True), smooth=50); loft(m, [[(-neck(z), -0.0215, z), (-neck(z) * 0.5, -0.0262, z), (neck(z) * 0.5, -0.0262, z), (neck(z), -0.0215, z)] for z in (0.262, 0.45, 0.65, 0.752)], 'Wood', '#4a2c1c', caps=(True, True), smooth=60)
    L = 0.752 - 0.114
    for k in range(1, 22):
        z = 0.114 + L * 2 ** (-k / 12)
        if z > 0.268: m.box((0, -0.0268, z), (2 * neck(z) * 0.94, 0.0018, 0.0020), 'Steel', CHROME)
        if k in (3, 5, 7, 9, 15, 17): m.cyl((0, -0.0264, (z + 0.114 + L * 2 ** (-(k - 1) / 12)) / 2), 0.0042, 0.0008, 'Paint', '#f4f1e6', rot=(90, 0, 0), seg=12)
    m.box((0, -0.0275, 0.754), (0.043, 0.006, 0.004), 'Plastic', '#f4f1e6'); head = [(-0.0215, 0.756), (0.0215, 0.756), (0.028, 0.775), (0.030, 0.800), (0.050, 0.815), (0.052, 0.842), (0.030, 0.866), (0.006, 0.872), (-0.020, 0.862), (-0.036, 0.800)]; h_, _ = kit.spline([Vector((a, 0, b)) for a, b in head + head[:1]], [1] * (len(head) + 1), 3); m.slab([(p.x, p.z) for p in h_[:-1]], 0.013, 'Wood', '#d9a964', m=move(0, -0.0060, 0) @ turn(x=90), bevel=0.002)
    for k in range(6):
        q = Vector((-0.0235 - 0.0012 * k, -0.0200, 0.778 + 0.0148 * k)); m.cyl(q, 0.0036, 0.010, 'Steel', CHROME, rot=(90, 0, 0), seg=12); m.tube([q + Vector((-0.004, 0.012, 0)), q + Vector((-0.016, 0.012, 0))], 0.0018, 'Steel', CHROME, seg=6); m.ball(q + Vector((-0.021, 0.012, 0)), (0.0065, 0.0035, 0.0050), 'Steel', CHROME, seg=12)
        x_ = (k - 2.5); m.tube([(x_ * 0.0105, -0.0335, 0.114), (x_ * 0.0066, -0.0308, 0.754), tuple(q + Vector((0, -0.003, 0)))], 0.0004 + 0.00010 * (5 - k), 'Steel', '#d9dcdf', seg=4)
    m.place = keep
    # Its lead, on the floor and up to the amplifier, and a pedal to step on.
    m.tube([(X + 0.128, -0.050, 0.200), (X + 0.155, -0.075, 0.150), (X + 0.170, -0.120, 0.030), (X + 0.200, -0.165, 0.004), (X + 0.270, -0.205, 0.004), (X + 0.350, -0.180, 0.004), (X + 0.345, -0.130, 0.006), (X + 0.265, -0.135, 0.010), (X + 0.260, -0.195, 0.008), (X + 0.370, -0.212, 0.004), (X + 0.455, -0.170, 0.004), (X + 0.440, -0.110, 0.08), (X + 0.330, -0.085, 0.33), (X + 0.224, -0.078, 0.418)], 0.0036, 'Rubber', INK, seg=7, smooth_path=6)
    m.box((0.335, -0.160, 0.022), (0.070, 0.115, 0.034), 'Paint', '#f0a020', bevel=0.004, rot=(4, 0, -8)); m.box((0.330, -0.185, 0.041), (0.058, 0.055, 0.006), 'Rubber', INK, bevel=0.002, rot=(4, 0, -8)); [m.cyl((0.340 + 0.022 * k, -0.122 + 0.003 * k, 0.046), 0.007, 0.012, 'Plastic', BLACK, seg=14, bevel=0.001) for k in (-1, 0, 1)]; m.ball((0.337, -0.143, 0.042), 0.003, 'Glow', '#ff3a2a', seg=10)


# ---------------------------------------------------------------- every kid's dream

def HomeComputer(m):
    beige, dark = '#d9cfb6', '#b9ae92'; d = 0.27
    # The case, lying down, with its drives.
    c = Vector((0.0, 0.095, 0.0)); w, dp, h = 0.40, 0.33, 0.105; m.box(c + Vector((0, 0, h / 2 + 0.008)), (w, dp, h), 'Plastic', beige, bevel=0.006); f = c.y - dp / 2; m.box((0, f - 0.003, h / 2 + 0.008), (w - 0.010, 0.012, h - 0.008), 'Plastic', shade(beige, 1.05), bevel=0.004)
    for s in (-1, 1): [m.cyl((s * 0.17, c.y + q * 0.13, 0.005), 0.014, 0.010, 'Rubber', INK, seg=12) for q in (-1, 1)]
    m.box((0.095, f - 0.0095, 0.083), (0.150, 0.003, 0.036), 'Plastic', dark, bevel=0.001, seg=1); m.box((0.095, f - 0.0115, 0.0865), (0.142, 0.003, 0.012), 'Plastic', shade(beige, 1.03), bevel=0.001, seg=1); m.box((0.156, f - 0.0122, 0.0745), (0.012, 0.003, 0.005), 'Plastic', beige); m.ball((0.030, f - 0.011, 0.0725), 0.0018, 'Glow', '#39ff6a', seg=8); m.box((0.095, f - 0.0095, 0.040), (0.100, 0.003, 0.026), 'Plastic', dark, bevel=0.001, seg=1); m.box((0.095, f - 0.0112, 0.0425), (0.088, 0.002, 0.004), 'Plastic', INK); m.box((0.128, f - 0.0120, 0.0335), (0.014, 0.004, 0.006), 'Plastic', beige, bevel=0.001, seg=1)
    m.box((0.095, f - 0.0160, 0.0425), (0.082, 0.010, 0.0032), 'Plastic', '#2c6aa6'); [m.box((-0.170 + 0.0085 * k, f - 0.0085, 0.052), (0.0035, 0.002, 0.062), 'Plastic', shade(dark, 0.55)) for k in range(13)]; m.cyl((-0.030, f - 0.010, 0.040), 0.010, 0.006, 'Plastic', dark, rot=(90, 0, 0), seg=18, bevel=0.001); [m.box((-0.030 + 0.012 * (k - 0.5), f - 0.0095, 0.070), (0.006, 0.002, 0.003), 'Glow', ('#39ff6a', '#ffb02e')[k]) for k in range(2)]; m.box((-0.030, f - 0.0095, 0.088), (0.030, 0.0015, 0.010), 'Steel', CHROME)
    # The monitor.
    z0 = 0.113; m.lathe([(0.090, 0), (0.092, 0.006), (0.070, 0.016), (0.055, 0.022)], 'Plastic', dark, c=(0, 0.085, z0), seg=36); my = 0.010; mz = z0 + 0.190; loop = lambda ww, hh, r, y, dz=0.0: [(x, y, mz + z + dz) for x, z in rounded(ww, hh, r, 5)]
    loft(m, [loop(0.300, 0.250, 0.012, my + 0.012), loop(0.352, 0.316, 0.016, my - 0.030), loop(0.366, 0.330, 0.018, my - 0.024), loop(0.368, 0.334, 0.020, my), loop(0.366, 0.332, 0.020, my + 0.055), loop(0.340, 0.306, 0.024, my + 0.090, -0.002), loop(0.260, 0.230, 0.030, my + 0.180, -0.010), loop(0.205, 0.180, 0.026, my + 0.245, -0.014)], 'Plastic', beige, caps=(False, True), smooth=38)
    for k in range(9): m.box((-0.088 + 0.022 * k, my + 0.140, mz + 0.130), (0.010, 0.060, 0.004), 'Plastic', shade(dark, 0.5), rot=(-24, 0, 0))
    bow = lambda x, z: my + 0.012 + 0.016 * ((x / 0.15) ** 2 + (z / 0.125) ** 2) / 2 - 0.018
    def pane(x, z, w_, h_, col, up=0.0, n=8): smooth_grid(m, n, n, lambda u, v: (x + (u - 0.5) * w_, bow(x + (u - 0.5) * w_, z + (v - 0.5) * h_) - up, mz + z + (v - 0.5) * h_), 'Glow', col)
    m.box((0, my + 0.014, mz), (0.302, 0.004, 0.252), 'Plastic', INK); pane(0, 0, 0.290, 0.240, '#0b5a5a', n=14); pane(0, -0.110, 0.290, 0.020, '#8f8f8f', 0.0006); pane(-0.122, -0.110, 0.036, 0.013, '#b9b9b9', 0.0012, 2)
    for k, col in enumerate(('#c9b04a', '#5a8ad0', '#c04a3a')): pane(-0.120, 0.090 - 0.050 * k, 0.018, 0.018, col, 0.0008, 2); pane(-0.120, 0.074 - 0.050 * k, 0.026, 0.004, '#bfbfbf', 0.0008, 2)
    pane(0.030, 0.012, 0.190, 0.160, '#9a9a9a', 0.0008); pane(0.030, 0.084, 0.184, 0.012, '#10186a', 0.0014, 4); pane(0.117, 0.084, 0.008, 0.008, '#b0b0b0', 0.0020, 2); pane(0.030, -0.001, 0.180, 0.150, '#0a0a18', 0.0014)
    # A little rocket game is on in the window.
    for x, z, a, b, col in ((0.030, -0.040, 0.010, 0.022, '#cfcfcf'), (0.030, -0.055, 0.022, 0.007, '#c04a3a'), (0.030, -0.062, 0.006, 0.008, '#ffa52e'), (0.030, 0.000, 0.002, 0.012, '#6affff'), (-0.020, 0.040, 0.014, 0.010, '#48c848'), (0.010, 0.040, 0.014, 0.010, '#48c848'), (0.040, 0.040, 0.014, 0.010, '#48c848'), (0.070, 0.040, 0.014, 0.010, '#48c848'), (-0.005, 0.022, 0.014, 0.010, '#d048c8'), (0.055, 0.022, 0.014, 0.010, '#d048c8'), (-0.040, 0.064, 0.030, 0.005, '#cfcfcf'), (-0.045, -0.02, 0.002, 0.002, '#fff'), (0.085, -0.03, 0.002, 0.002, '#fff'), (0.075, 0.005, 0.002, 0.002, '#fff'), (-0.030, -0.055, 0.002, 0.002, '#fff')): pane(x, z, a, b, col if len(col) > 4 else '#cfcfcf', 0.0022, 2)
    m.box((0.150, my - 0.027, mz - 0.148), (0.014, 0.006, 0.008), 'Plastic', dark, bevel=0.001, seg=1); m.ball((0.132, my - 0.028, mz - 0.148), 0.0018, 'Glow', '#39ff6a', seg=8); m.box((-0.120, my - 0.0275, mz - 0.148), (0.050, 0.002, 0.008), 'Steel', CHROME); [m.cyl((0.02 + 0.016 * k, my - 0.028, mz - 0.150), 0.0045, 0.006, 'Plastic', dark, rot=(90, 0, 0), seg=12) for k in range(4)]
    m.box((-0.150, my - 0.030, mz + 0.146), (0.034, 0.0008, 0.034), 'Paint', '#ffe75a', rot=(0, 7, 0)); [m.box((-0.150, my - 0.0306, mz + 0.152 - 0.007 * k), (0.022, 0.0004, 0.0014), 'Paint', NAVY, rot=(0, 7, 0)) for k in range(3)]
    # The keyboard, every key of it, and the mouse on its mat.
    keep, m.place = m.place, m.place @ at((-0.055, -0.180, 0.006), (4, 0, 0)); kw, kd = 0.40, 0.140; m.box((0, 0, 0.006), (kw, kd, 0.016), 'Plastic', beige, bevel=0.005); m.box((0, -0.005, 0.0140), (kw - 0.018, kd - 0.034, 0.002), 'Plastic', shade(dark, 0.75))
    for j in range(5):
        x = -0.186
        for wide in ((1,) * 13 + (2,), (1.5,) + (1,) * 12 + (1.5,), (1.8,) + (1,) * 11 + (2.2,), (2.3,) + (1,) * 10 + (2.7,), (1.5, 1.2, 1.4, 6.0, 1.4, 1.2, 2.3))[j]:
            q = wide * 0.01725; m.box((x + q / 2, 0.040 - 0.0205 * j, 0.0195), (q - 0.0022, 0.0180, 0.010), 'Plastic', shade(beige, 1.06) if wide == 1 or wide == 6.0 else dark, bevel=0.0018, seg=1); x += q
        for k in range(4): m.box((0.0645 + 0.0 + 0.0182 * k + 0.0, 0, 0), (0, 0, 0), 'Plastic', beige) if False else None
        [m.box((0.080 + 0.0195 * (k + 0.5) + 0.0, 0.040 - 0.0205 * j, 0.0195), (0.0168, 0.0180, 0.010), 'Plastic', shade(beige, 1.06) if k < 3 else dark, bevel=0.0018, seg=1) for k in range(0)]
    [m.box((0.100 + 0.0190 * k, 0.040 - 0.0205 * j, 0.0195), (0.0168, 0.0180, 0.010), 'Plastic', shade(beige, 1.06) if k < 3 else dark, bevel=0.0018, seg=1) for k in range(1, 5) for j in range(5)]; [m.box((-0.180 + 0.0215 * k + 0.008 * (k // 4), 0.0605, 0.0165), (0.016, 0.009, 0.006), 'Plastic', dark, bevel=0.001, seg=1) for k in range(12)]; m.place = keep
    m.box((0.215, -0.175, 0.002), (0.125, 0.165, 0.004), 'Rubber', '#2c6aa6', bevel=0.001, seg=1, rot=(0, 0, -3)); q = (0.215, -0.170, 0.004); m.ball((q[0], q[1], q[2]), (0.030, 0.050, 0.030), 'Plastic', shade(beige, 1.05), seg=26); [m.box((q[0] + s * 0.0125, q[1] - 0.026, 0.0265), (0.021, 0.030, 0.006), 'Plastic', beige, bevel=0.002, rot=(24, s * 9, 0)) for s in (-1, 1)]
    m.tube([(q[0], q[1] + 0.045, 0.010), (0.210, -0.100, 0.006), (0.235, -0.050, 0.005), (0.232, 0.060, 0.005), (0.215, 0.220, 0.006)], 0.0024, 'Rubber', dark, seg=6, smooth_path=5); m.tube([(-0.20, -0.108, 0.010), (-0.232, -0.090, 0.005), (-0.235, 0.05, 0.005), (-0.215, 0.23, 0.006)], 0.0028, 'Rubber', dark, seg=6, smooth_path=5)


def Telescope(m):
    t = stored('Telescope'); vs = [v for b in t.bins.values() for v in b['v']]; lo, hi = [[f(v[i] for v in vs) for i in range(3)] for f in (min, max)]; size = min(1.355 / hi[2], 0.835 / max(math.hypot(v[0] - (lo[0] + hi[0]) / 2, v[1] - (lo[1] + hi[1]) / 2) * 2 for v in vs))
    m.merge(t, at((-(lo[0] + hi[0]) / 2 * size, -(lo[1] + hi[1]) / 2 * size, 0), size=size), part=m.part)


def drum(m, c, r, h, col, rot=(0, 0, 0), lugs=8, head='#f0ece0', hoop=CHROME, front=None):
    """Standing on its middle c."""
    keep, m.place = m.place, m.place @ at(c, rot); m.lathe([(r * 0.985, -h / 2), (r, -h / 2 + 0.006), (r, h / 2 - 0.006), (r * 0.985, h / 2)], 'Gloss', col, seg=48, caps=False)
    for s in (-1, 1): m.lathe([(0, 0.0), (r * 0.96, 0.0), (r * 0.985, -0.004)][::s], 'Plastic', (front if s < 0 and front else head), c=(0, 0, s * h / 2), seg=48, caps=False, rot=(0 if s > 0 else 180, 0, 0)) if s > 0 else m.lathe([(r * 0.985, -0.004), (r * 0.96, 0.0), (0, 0.0)], 'Plastic', front or head, c=(0, 0, -h / 2), seg=48, caps=False, rot=(180, 0, 0)); m.ring((0, 0, s * (h / 2 - 0.004)), r * 1.004, 0.0075, 'Steel' if hoop == CHROME else 'Gloss', hoop, seg=48, sides=8)
    for k in range(lugs):
        a = math.tau * (k + 0.5) / lugs; u = Vector((math.cos(a), math.sin(a), 0)); m.tube([u * (r + 0.011) + Vector((0, 0, -h / 2)), u * (r + 0.011) + Vector((0, 0, h / 2))], 0.0026, 'Steel', CHROME, seg=6)
        for s in ((-1, 1) if h > 0.16 else (0,)): m.box(u * (r + 0.007) + Vector((0, 0, s * h * 0.24)), (0.014, 0.016, 0.040), 'Steel', CHROME, bevel=0.004, rot=(0, 0, math.degrees(a)))
        [m.cyl(u * (r + 0.011) + Vector((0, 0, s * (h / 2 + 0.002))), 0.0048, 0.008, 'Steel', '#8a8d91', seg=6) for s in (-1, 1)]
    m.place = keep


def cymbal(m, c, r, rot=(0, 0, 0)):
    keep, m.place = m.place, m.place @ at(c, rot); prof = [(r, 0), (r * 0.8, r * 0.028), (r * 0.5, r * 0.060), (r * 0.24, r * 0.080), (r * 0.20, r * 0.110), (r * 0.10, r * 0.155), (0.004, r * 0.165)]; m.lathe(prof, 'Steel', '#d9b04a', seg=52, caps=False); m.lathe([(q, z - 0.0016) for q, z in prof][::-1], 'Steel', '#c79c38', seg=52, caps=False)
    for k in range(1, 9): q = 0.26 + 0.085 * k; z = r * (0.080 + (0.0 - 0.080) * (q - 0.24) / 0.76) + 0.0055; m.ring((0, 0, (0.028 + (0.060 - 0.028) * (0.8 - q) / 0.3) * r if 0.5 <= q <= 0.8 else z * 0.9 if q < 0.5 else 0.028 * r * (1 - q) / 0.2), r * q, 0.0008, 'Steel', '#b58c30', seg=52, sides=4)
    m.cyl((0, 0, r * 0.165 + 0.004), 0.013, 0.010, 'Cloth', '#7a2f2a', seg=14); m.lathe([(0.010, 0), (0.010, 0.004), (0.005, 0.008), (0.005, 0.020), (0, 0.022)], 'Steel', CHROME, c=(0, 0, r * 0.165 + 0.009), seg=12); m.place = keep


def tripod(m, c, top, spread=0.17, turn_=0.0, r=0.009):
    c = Vector(c); m.tube([c + Vector((0, 0, 0.05)), Vector((c.x, c.y, top * 0.55))], r * 1.25, 'Steel', CHROME, seg=12); m.tube([Vector((c.x, c.y, top * 0.54)), Vector((c.x, c.y, top))], r * 0.8, 'Steel', CHROME, seg=12); m.cyl((c.x, c.y, top * 0.55), r * 2.0, 0.028, 'Plastic', BLACK, seg=14, bevel=0.003); m.box((c.x + 0.018, c.y, top * 0.55), (0.026, 0.006, 0.012), 'Steel', CHROME, bevel=0.002)
    for k in range(3): a = math.radians(turn_ + 120 * k); u = Vector((math.cos(a), math.sin(a), 0)); m.tube([Vector((c.x, c.y, 0.20)) + u * 0.012, Vector((c.x, c.y, 0.115)) + u * spread * 0.62, Vector((c.x, c.y, 0.012)) + u * spread], 0.006, 'Steel', CHROME, seg=8); m.tube([Vector((c.x, c.y, 0.072)) + u * 0.010, Vector((c.x, c.y, 0.115)) + u * spread * 0.62], 0.0045, 'Steel', CHROME, seg=8); m.ball(Vector((c.x, c.y, 0.013)) + u * spread, 0.013, 'Rubber', INK, seg=10)
    m.cyl((c.x, c.y, 0.20), r * 2.0, 0.022, 'Plastic', BLACK, seg=14, bevel=0.002)


def DrumKit(m):
    col = '#1f6fb5'; black = BLACK
    # The bass drum at the front, with the band's name on it; the stool is at the back, by the wall.
    c = Vector((0, -0.34, 0.262)); drum(m, c, 0.245, 0.34, col, rot=(90, 0, 0), lugs=10, hoop=col, head='#f0ece0'); f = c.y - 0.17
    m.ring((0, f - 0.001, c.z), 0.205, 0.0035, 'Paint', RED, rot=(90, 0, 0), seg=48, sides=6); m.text('THE', (0, f - 0.002, c.z + 0.098), 0.052, 'Paint', INK, deep=0.001); m.text('HAMSTERS', (0, f - 0.002, c.z + 0.030), 0.082, 'Paint', RED, deep=0.001); m.text('live from the bedroom', (0, f - 0.002, c.z - 0.040), 0.028, 'Paint', INK, deep=0.001); m.slab([(q * math.sin(k * math.pi / 5), q * math.cos(k * math.pi / 5)) for k, q in ((k, 0.045 if k % 2 == 0 else 0.019) for k in range(10))][::-1], 0.001, 'Paint', YELLOW, m=move(0, f - 0.001, c.z - 0.115) @ turn(x=90))
    for s in (-1, 1): m.tube([(s * 0.22, c.y - 0.06, 0.17), (s * 0.30, c.y - 0.11, 0.015)], 0.0075, 'Steel', CHROME, seg=8); m.ball((s * 0.302, c.y - 0.112, 0.014), 0.014, 'Rubber', INK, seg=10); m.box((s * 0.235, c.y - 0.055, 0.195), (0.024, 0.036, 0.036), 'Steel', CHROME, bevel=0.005, rot=(0, s * 20, 0))
    # Two toms on it, one on legs of its own, and the snare.
    m.cyl((0, c.y + 0.03, 0.545), 0.012, 0.12, 'Steel', CHROME, seg=14)
    for s in (-1, 1): m.tube([(0, c.y + 0.03, 0.595), (s * 0.05, c.y + 0.035, 0.610), (s * 0.085, c.y + 0.035, 0.625)], 0.009, 'Steel', CHROME, seg=10); drum(m, (s * 0.175, c.y + 0.055, 0.665), 0.130 if s < 0 else 0.140, 0.20, col, rot=(17, s * 9, 0), lugs=6)
    q = Vector((0.440, 0.120, 0.370)); drum(m, q, 0.185, 0.36, col, lugs=8)
    for k in range(3): a = math.radians(-20 + 120 * k); u = Vector((math.cos(a), math.sin(a), 0)); m.tube([q + u * 0.203 + Vector((0, 0, 0.04)), q + u * 0.203 + Vector((0, 0, -0.26)), q + u * 0.222 + Vector((0, 0, -0.352))], 0.0065, 'Steel', CHROME, seg=8); m.box(q + u * 0.196 + Vector((0, 0, -0.01)), (0.026, 0.026, 0.040), 'Steel', CHROME, bevel=0.005, rot=(0, 0, math.degrees(a))); m.ball(q + u * 0.223 + Vector((0, 0, -0.356)), 0.013, 'Rubber', INK, seg=10)
    q = Vector((-0.300, 0.100, 0)); tripod(m, q, 0.44, 0.17, 50); drum(m, q + Vector((0, 0, 0.525)), 0.165, 0.125, '#c4c8cb', rot=(4, 3, 0), lugs=8); [m.tube([q + Vector((0, 0, 0.42)), q + Vector((0.16 * math.cos(a), 0.16 * math.sin(a), 0.455))], 0.0065, 'Steel', CHROME, seg=8) for a in (0.3, 2.4, 4.5)]
    # Cymbals: a hi-hat with its pedal, a crash and a ride.
    q = Vector((-0.565, -0.03, 0)); tripod(m, q, 0.82, 0.17, 20); cymbal(m, q + Vector((0, 0, 0.765)), 0.150); keep, m.place = m.place, m.place @ at(q + Vector((0, 0, 0.758)), (180, 0, 0)); cymbal(m, (0, 0, 0), 0.150); m.place = keep; m.box(q + Vector((0.0, 0.10, 0.030)), (0.075, 0.18, 0.010), 'Steel', CHROME, bevel=0.003, rot=(8, 0, 0)); [m.box(q + Vector((0, 0.045 + 0.03 * k, 0.029 + 0.0042 * k)), (0.060, 0.010, 0.004), 'Rubber', INK, rot=(8, 0, 0)) for k in range(5)]
    for x, y, z, r, rt in ((-0.475, -0.335, 1.105, 0.200, (12, 10, 0)), (0.475, -0.310, 1.02, 0.225, (12, -9, 0))): tripod(m, (x, y, 0), z, 0.19, 75 if x < 0 else 45); cymbal(m, (x, y, z), r, rt)
    # The stool, and the sticks on the snare.
    q = Vector((0.03, 0.375, 0)); tripod(m, q, 0.40, 0.18, 30, 0.012); m.lathe([(0.120, 0.405), (0.150, 0.415), (0.158, 0.440), (0.150, 0.465), (0.120, 0.476), (0.05, 0.474), (0, 0.472)], 'Leather', black, c=q, seg=40); m.ring(q + Vector((0, 0, 0.440)), 0.158, 0.004, 'Leather', RED, seg=40, sides=6)
    for a, x in ((24, 0.0), (52, 0.03)): keep, m.place = m.place, m.place @ at((-0.300 + x, 0.085, 0.602), (4, 3, a)); m.lathe([(0.0055, -0.19), (0.0070, -0.185), (0.0070, 0.08), (0.0035, 0.17), (0.0055, 0.178), (0.0050, 0.190), (0, 0.194)], 'Wood', '#e0b878', rot=(90, 0, 0), seg=12); m.place = keep
    # The pedal of the bass drum.
    m.box((0, -0.075, 0.028), (0.085, 0.20, 0.010), 'Steel', CHROME, bevel=0.003, rot=(8, 0, 0)); [m.box((0, -0.130 + 0.032 * k, 0.026 + 0.0045 * k), (0.068, 0.012, 0.004), 'Rubber', INK, rot=(8, 0, 0)) for k in range(5)]; [m.tube([(s * 0.050, -0.155, 0.015), (s * 0.050, -0.155, 0.17)], 0.006, 'Steel', CHROME, seg=8) for s in (-1, 1)]; m.tube([(-0.05, -0.155, 0.165), (0.05, -0.155, 0.165)], 0.006, 'Steel', CHROME, seg=8); m.tube([(0, -0.155, 0.165), (0, -0.125, 0.27)], 0.004, 'Steel', CHROME, seg=8); m.ball((0, -0.142, 0.283), (0.022, 0.028, 0.022), 'Cloth', '#f0ece0', seg=14)


def GiantTeddy(m):
    fur, pale, dark = '#b07a45', '#e0bd8c', '#7d5229'
    S = lambda *c: Vector(c)
    m.blob([(S(0, 0.03, 0.30), (0.235, 0.205, 0.285)), (S(0, 0.06, 0.45), (0.19, 0.17, 0.17))], 'Cloth', fur, voxel=0.018, smooth=5, faces=5200, rough=0.004)
    m.blob([(S(0, 0.015, 0.715), (0.215, 0.190, 0.190)), (S(-0.09, 0.0, 0.665), (0.10, 0.12, 0.10)), (S(0.09, 0.0, 0.665), (0.10, 0.12, 0.10))], 'Cloth', fur, voxel=0.017, smooth=5, faces=4600, rough=0.004)
    for s in (-1, 1):
        m.blob([(S(s * 0.170, 0.030, 0.875), (0.080, 0.045, 0.080))], 'Cloth', fur, voxel=0.013, smooth=3, faces=1100, rough=0.003); m.ball((s * 0.172, -0.003, 0.872), (0.052, 0.020, 0.052), 'Cloth', pale, seg=22)
        m.blob([(S(s * 0.195, 0.02, 0.500), S(s * 0.300, -0.09, 0.330), 0.080, 0.088), (S(s * 0.300, -0.09, 0.330), S(s * 0.285, -0.180, 0.250), 0.088, 0.084)], 'Cloth', fur, voxel=0.017, smooth=5, faces=2200, rough=0.004)
        m.blob([(S(s * 0.120, -0.04, 0.115), S(s * 0.215, -0.265, 0.110), 0.112, 0.100), (S(s * 0.222, -0.310, 0.135), (0.100, 0.075, 0.130), (0, 0, 0))], 'Cloth', fur, voxel=0.017, smooth=5, faces=2600, rough=0.004)
        c = S(s * 0.226, -0.366, 0.140); m.ball(c, (0.072, 0.030, 0.094), 'Cloth', pale, seg=26, rot=(0, 0, s * 6)); m.ball(c + S(0, -0.027, -0.022), (0.036, 0.008, 0.034), 'Cloth', dark, seg=18, rot=(0, 0, s * 6)); [m.ball(c + S(q * 0.030, -0.021 if q else -0.025, 0.044 + (0.012 if q == 0 else 0)), (0.013, 0.008, 0.015), 'Cloth', dark, seg=12) for q in (-1, 0, 1)]
        # Eyes: buttons, sewn on.
        e = S(s * 0.078, -0.158, 0.760); m.lathe([(0.0235, 0), (0.0245, 0.005), (0.020, 0.010), (0.015, 0.007), (0, 0.007)], 'Gloss', INK, c=e, rot=(76, 0, s * 20), seg=26); [m.box(e + S(0, -0.0105, 0), (0.002, 0.003, 0.016), 'Cloth', '#c9c2b0', rot=(0, a, s * 20)) for a in (45, -45)]; m.tube([e + S(-0.022, 0.006, 0.040), e + S(0, -0.002, 0.050), e + S(0.022, 0.006, 0.042)], 0.005, 'Cloth', dark, seg=8, smooth_path=4)
    m.blob([(S(0, -0.02, 0.300), (0.165, 0.190, 0.190))], 'Cloth', pale, voxel=0.017, smooth=5, faces=2200, rough=0.003)
    m.blob([(S(0, -0.150, 0.672), (0.098, 0.082, 0.074))], 'Cloth', pale, voxel=0.013, smooth=4, faces=1600, rough=0.003); m.ball((0, -0.226, 0.706), (0.034, 0.020, 0.023), 'Gloss', '#2a1a16', seg=22); m.tube([(0, -0.232, 0.690), (0, -0.236, 0.665)], 0.0034, 'Cloth', '#2a1a16', seg=6); m.tube([(-0.045, -0.212, 0.658), (-0.024, -0.228, 0.646), (0, -0.234, 0.662), (0.024, -0.228, 0.646), (0.045, -0.212, 0.658)], 0.0036, 'Cloth', '#2a1a16', seg=6, smooth_path=5)
    # A big red bow, a patch, and stitches down the middle.
    for s in (-1, 1): m.blob([(S(s * 0.030, -0.165, 0.548), S(s * 0.115, -0.170, 0.562), 0.022, 0.050), (S(s * 0.118, -0.168, 0.556), (0.030, 0.026, 0.058))], 'Cloth', RED, voxel=0.010, smooth=3, faces=1100); m.tube([(s * 0.012, -0.175, 0.535), (s * 0.045, -0.195, 0.485), (s * 0.062, -0.205, 0.440)], [0.014, 0.024, 0.028], 'Cloth', shade(RED, 0.85), seg=12, flat=0.28, smooth_path=4)
    m.ball((0, -0.182, 0.550), (0.030, 0.024, 0.030), 'Cloth', shade(RED, 0.85), seg=18); m.ring((0, 0.020, 0.560), 0.150, 0.020, 'Cloth', RED, seg=40, sides=10)
    for k in range(7): z = 0.215 + 0.030 * k; y = -0.02 - 0.190 * math.sqrt(max(0, 1 - ((z - 0.300) / 0.190) ** 2)) - 0.001; m.tube([(-0.010, y + 0.002, z + 0.003), (0, y - 0.0025, z), (0.010, y + 0.002, z - 0.003)], 0.0022, 'Cloth', dark, seg=5)
    keep, m.place = m.place, m.place @ at((-0.128, -0.128, 0.840), (-38, 0, -22)); m.box((0, 0, 0), (0.060, 0.006, 0.055), 'Plaid', '#808080', bevel=0.002); [m.box((x, -0.004, z), (0.0025, 0.003, 0.012) if abs(z) > 0.02 else (0.012, 0.003, 0.0025), 'Cloth', '#f2eee4') for x, z in ((-0.02, 0.027), (0, 0.027), (0.02, 0.027), (-0.02, -0.027), (0, -0.027), (0.02, -0.027), (-0.03, 0.012), (-0.03, -0.012), (0.03, 0.012), (0.03, -0.012))]; m.place = keep


def MonsterPoster(m):
    w, h = 0.62, 0.88; n = 10
    def at_(u, v): return ((u - 0.5) * w, 0.0085 - 0.006 * (abs(u - 0.5) * 2) ** 6 * (abs(v - 0.5) * 2) ** 3 - 0.0012 * math.sin(v * 9), v * h)
    u0, v0, u1, v1 = cell('Hamster'); smooth_grid(m, n, n, at_, 'Ware', (1, 1, 1), uv=lambda u, v: (u0 + (u1 - u0) * u, v0 + (v1 - v0) * v))
    for sx in (-1, 1):
        for z in (0.022, h - 0.022): m.lathe([(0.008, 0), (0.0075, 0.003), (0.0045, 0.0045), (0, 0.005)], 'Plastic', (RED, YELLOW, '#2c6aa6', '#3b8f4f')[(sx > 0) + 2 * (z > 0.4)], c=(sx * (w / 2 - 0.022), 0.0050, z), rot=(90, 0, 0), seg=16)


def MiniHoop(m):
    w, d = 0.23, 0.21; z0, z1 = 0.185, 0.50; y = d - 0.018; m.slab([(x, z + (z0 + z1) / 2) for x, z in rounded(2 * w, z1 - z0, 0.03, 6)], 0.014, 'Gloss', WHITE, m=move(0, d - 0.006, 0) @ turn(x=90), bevel=0.003); f = d - 0.0205
    line = [(x, z + (z0 + z1) / 2) for x, z in rounded(2 * w - 0.026, z1 - z0 - 0.026, 0.024, 6)]; m.tube([(x, f, z) for x, z in line + line[:1]], 0.0042, 'Paint', RED, seg=6); sq = [(-0.065, 0.262), (0.065, 0.262), (0.065, 0.372), (-0.065, 0.372)]
    for (a, b), (c, e) in zip(sq, sq[1:] + sq[:1]): m.box(((a + c) / 2, f, (b + e) / 2), (abs(c - a) + 0.010, 0.003, abs(e - b) + 0.010), 'Paint', RED)
    m.text('SLAM', (0, f - 0.001, 0.430), 0.062, 'Paint', '#2c6aa6', deep=0.0015); [m.box((s * 0.15, d - 0.004, 0.455), (0.030, 0.008, 0.060), 'Steel', CHROME, bevel=0.002) for s in (-1, 1)]
    R = 0.115; c = Vector((0, d - 0.040 - R - 0.018, 0.245)); m.box((0, d - 0.029, 0.243), (0.110, 0.018, 0.048), 'Steel', ORANGE, bevel=0.004); [m.cyl((s * 0.040, d - 0.040, 0.243 + q * 0.014), 0.005, 0.005, 'Steel', CHROME, rot=(90, 0, 0), seg=6) for s in (-1, 1) for q in (-1, 1)]; m.ring(c, R, 0.0068, 'Steel', ORANGE, seg=52, sides=12); m.tube([(-0.045, d - 0.036, 0.236), (-0.060, c.y + 0.095, 0.241)], 0.005, 'Steel', ORANGE, seg=8); m.tube([(0.045, d - 0.036, 0.236), (0.060, c.y + 0.095, 0.241)], 0.005, 'Steel', ORANGE, seg=8)
    # The net, round the ball that's in it.
    n, rows = 14, 6; prof = lambda t: R * (1 - 0.42 * t ** 0.7) + 0.010 * math.sin(math.pi * t); node = lambda i, j: c + Vector((prof(j / rows) * math.cos((i + j / 2) * math.tau / n), prof(j / rows) * math.sin((i + j / 2) * math.tau / n), -0.006 - 0.205 * j / rows))
    for i in range(n):
        for j in range(rows): p = node(i, j); [m.tube([p, node(i + k, j + 1)], 0.0020, 'Cloth', '#f4f1ea', seg=5) for k in (-1, 0)]; m.ball(p, 0.0036, 'Cloth', '#f4f1ea', seg=6)
    ball = c + Vector((0, 0, -0.055)); m.ball(ball, 0.084, 'Rubber', '#e07a2a', seg=32); [m.ring(ball, 0.0838, 0.0018, 'Rubber', INK, rot=rt, seg=40, sides=5) for rt in ((0, 14, 0), (90, 0, 20), (90, 0, 110))]


def Arcade(m):
    """Its bulbs and its START button are parts of their own, ArcadeBulb0 and so on, for the game to light. The stick that moves is Stick.fbx."""
    m.merge(cabinet.Cabinet('Arcade'), Matrix.Identity(4))


ALL = [globals()[n] for n in SIZE if n in globals()]  # the rest are in toys.py and bedroom.py


def one(f, m=None):
    """A piece as its own part, after a look at whether it's as large as the game thinks."""
    m = m or Model('Furniture'); m.part = name = f.__name__; f(m); m.part = 'Body'
    vs = np.array([v for (p, _), b in m.bins.items() if p == name for v in b['v']]); lo, hi = vs.min(0), vs.max(0); w, d, h, _ = SIZE[name]; far = max(hi[0] - w, -lo[0] - w, hi[1] - d, -lo[1] - d, hi[2] - h, -lo[2])
    print(f'{name:14} {sum(len(q) - 2 for (p, _), b in m.bins.items() if p == name for q in b["f"]):6} triangles  x {lo[0]:+.3f} {hi[0]:+.3f} of {w}  y {lo[1]:+.3f} {hi[1]:+.3f} of {d}  z {lo[2]:+.3f} {hi[2]:+.3f} of {h}' + ('   <-- TOO BIG' if far > 0.012 else ''), flush=True)
    return m


def Furniture():
    m = Model('Furniture'); [one(f, m) for f in ALL]; stray = {p for p, _ in m.bins if not p.startswith('Arcade')} - set(SIZE)
    if stray: raise ValueError(f'{stray} belong to no piece, so the game would show them in the living room all the time: merge() needs part=m.part')
    return m


def look(names, samples=24, size=(900, 700)):
    for n in names:
        kit.clear(); _, o = one(globals()[n]).objects(); kit.picture(os.path.join(WORK, n + '.png'), o, size, view=(0.55, -1, 0.42), samples=samples, far=None)


if __name__ == '__main__':
    what = sys.argv[1:]; s = int(what.pop()) if what and what[-1].isdigit() else 24
    if what[:1] == ['sheet']:
        import wares; wares.sheet(what[1:])
    else: look(what or [f.__name__ for f in ALL], s)
