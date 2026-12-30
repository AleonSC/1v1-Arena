"""The pool table and the lamp over it, by the same numbers as pool.js. The table stands on z = 0 in the middle of itself, its long side along x."""
from base import *

HL, HW, BALL = 0.99, 0.495, 0.0286          # half the cloth between the cushions, a ball
CUT, SIDE = 0.085, 0.066                    # how far from the corner a cushion ends, half the way into a side pocket
CORNER, MIDDLE = (HL + 0.022, HW + 0.022, 0.062), (0.0, HW + 0.043, 0.057)  # where the holes are, and how big
CUSHION, RAIL, HIGH = 0.052, 0.098, 0.74    # how deep, how wide, and how high the cloth is
OUTX, OUTY = HL + CUSHION + RAIL, HW + CUSHION + RAIL
HOLES = [(sx * CORNER[0], sy * CORNER[1], CORNER[2]) for sx in (-1, 1) for sy in (-1, 1)] + [(0, sy * MIDDLE[1], MIDDLE[2]) for sy in (-1, 1)]


def cushions():
    """The six of them, as corners anticlockwise."""
    c, s = math.cos, math.sin; a, b = math.radians(52), math.radians(76); d = CUSHION; out = []
    for sy in (-1, 1):
        for sx in (-1, 1):  # from a corner to a side pocket
            q = [(HL - CUT, HW), (HL - CUT + d * c(a) / s(a), HW + d), (SIDE - d * c(b) / s(b), HW + d), (SIDE, HW)]
            out.append([(sx * x, sy * y) for x, y in q])
    for sx in (-1, 1): q = [(HL, HW - CUT), (HL + d, HW - CUT + d * c(a) / s(a)), (HL + d, -HW + CUT - d * c(a) / s(a)), (HL, -HW + CUT)]; out.append([(sx * x, y) for x, y in q])
    return [q if sum(p[0] * r[1] - r[0] * p[1] for p, r in zip(q, q[1:] + q[:1])) > 0 else q[::-1] for q in out]


def drilled(outline, z0, z1, more=0.0, inner=None, bevel=0.0):
    """A flat shape with the pockets cut out of it, and a hole in the middle if there's one."""
    def solid(q, a, b):
        bm = bmesh.new(); f = bm.faces.new([bm.verts.new((x, y, a)) for x, y in q]); up = bmesh.ops.extrude_face_region(bm, geom=[f]); bmesh.ops.translate(bm, vec=(0, 0, b - a), verts=[v for v in up['geom'] if isinstance(v, bmesh.types.BMVert)])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new('s'); bm.to_mesh(me); bm.free(); return kit.temp(me)
    ob = solid(outline, z0, z1); cut = [solid([(x + (r + more) * math.cos(k * math.tau / 40), y + (r + more) * math.sin(k * math.tau / 40)) for k in range(40)], z0 - 0.1, z1 + 0.1) for x, y, r in HOLES]
    if inner: cut.append(solid(inner, z0 - 0.1, z1 + 0.1))
    for c in cut: k = ob.modifiers.new('b', 'BOOLEAN'); k.operation, k.object, k.solver = 'DIFFERENCE', c, 'EXACT'
    if bevel: k = ob.modifiers.new('r', 'BEVEL'); k.width, k.segments, k.limit_method, k.angle_limit = bevel, 2, 'ANGLE', math.radians(50)
    me = kit.evaluated(ob); [bpy.data.objects.remove(c) for c in cut]; return me


def Table(cloth, wood, dark, metal=BRASS):
    from props import rounded
    m = Model('PoolTable'); R = lambda x, y: [(-x, -y), (x, -y), (x, y), (-x, y)]
    m.add_mesh(drilled(R(HL + 0.058, HW + 0.058), HIGH - 0.03, HIGH), 'Cloth', cloth, smooth=20)
    for q in cushions(): m.slab(q, 0.041, 'Cloth', shade(cloth, 1.08), m=move(0, 0, HIGH - 0.002), bevel=0.006)
    m.add_mesh(drilled(rounded(2 * OUTX, 2 * OUTY, 0.075, 8), HIGH - 0.055, HIGH + 0.045, 0.004, R(HL + CUSHION - 0.002, HW + CUSHION - 0.002), 0.006), 'Panel', wood, smooth=45)
    for x, y, r in HOLES:  # leather round them, and a bucket below
        a0 = math.atan2(y, x) if x else math.copysign(math.pi / 2, y); span = math.radians(134 if x else 88); n = 22; bm = bmesh.new(); rows = []
        for k in range(n + 1):
            a = a0 - span + 2 * span * k / n; rows.append([bm.verts.new((x + q * math.cos(a), y + q * math.sin(a), HIGH + h)) for q, h in ((r + 0.004, -0.11), (r - 0.002, -0.02), (r, 0.040), (r + 0.006, 0.0495), (r + 0.017, 0.0495), (r + 0.021, 0.0445))])
        for p, q in zip(rows, rows[1:]):
            for i in range(5): bm.faces.new((p[i], q[i], q[i + 1], p[i + 1]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, 'Rubber', '#241a16', smooth=70)
        m.lathe([(r + 0.006, -0.02), (r + 0.006, -0.10), (r * 0.7, -0.125), (0, -0.13)], 'Rubber', '#0b0908', c=(x, y, HIGH), seg=32, caps=False); m.lathe([(0, -0.14), (r * 0.75, -0.135), (r + 0.010, -0.10), (r + 0.010, -0.02)], 'Rubber', '#241a16', c=(x, y, HIGH), seg=32, caps=False)
    for k in (-3, -2, -1, 1, 2, 3):  # diamonds
        for s in (-1, 1): m.cyl((k * HL / 4, s * (HW + CUSHION + 0.055), HIGH + 0.0455), 0.0065, 0.002, 'Paint', WHITE, seg=4)
    for k in (-1, 0, 1):
        for s in (-1, 1): m.cyl((s * (HL + CUSHION + 0.055), k * HW / 2, HIGH + 0.0455), 0.0065, 0.002, 'Paint', WHITE, seg=4)
    m.cyl((HL / 2, 0, HIGH + 0.0006), 0.007, 0.001, 'Paint', WHITE, seg=16); m.box((-HL / 2, 0, HIGH + 0.0004), (0.003, 2 * HW, 0.0006), 'Paint', shade(cloth, 1.9), smooth=1)
    for s in (-1, 1):  # what's under the rails
        m.box((0, s * (OUTY - 0.045), HIGH - 0.14), (2 * OUTX - 0.30, 0.034, 0.17), 'Panel', shade(wood, 0.86), bevel=0.006); m.box((0, s * (OUTY - 0.026), HIGH - 0.14), (2 * OUTX - 0.62, 0.012, 0.095), 'Panel', dark, bevel=0.005); m.box((s * (OUTX - 0.045), 0, HIGH - 0.14), (0.034, 2 * OUTY - 0.30, 0.17), 'Panel', shade(wood, 0.86), bevel=0.006); m.box((s * (OUTX - 0.026), 0, HIGH - 0.14), (0.012, 2 * OUTY - 0.56, 0.095), 'Panel', dark, bevel=0.005)
        for t in (-1, 1):
            x, y = s * (OUTX - 0.145), t * (OUTY - 0.145); m.box((x, y, HIGH - 0.215), (0.20, 0.20, 0.14), 'Panel', shade(wood, 0.94), bevel=0.012)
            m.lathe([(0.052, 0.03), (0.060, 0.05), (0.050, 0.075), (0.066, 0.13), (0.083, 0.27), (0.080, 0.36), (0.058, 0.415), (0.074, 0.435), (0.074, 0.465)], 'Panel', wood, c=(x, y, 0), seg=28); m.cyl((x, y, 0.015), 0.045, 0.03, 'Steel', metal, seg=24, bevel=0.004)
    m.box((0, 0, HIGH - 0.10), (2 * HL - 0.20, 2 * HW - 0.18, 0.10), 'Panel', BLACK)
    for x, y, a in ((0.42, HW + CUSHION + 0.055, 12), (-0.62, -HW - CUSHION - 0.052, -20)): m.box((x, y, HIGH + 0.057), (0.024, 0.024, 0.022), 'Paint', '#2f6fc0', bevel=0.002, rot=(0, 0, a)); m.cyl((x, y, HIGH + 0.0685), 0.0085, 0.001, 'Paint', '#8fb8e8', seg=16)
    return m


def Lamp(shades, low=1.60, tall=TALL, metal=BRASS):
    """Three shades on a bar, along x. Its bulbs are at low + 0.05."""
    m = Model('PoolLamp'); y = low + 0.215; m.tube([(-0.80, 0, y), (0.80, 0, y)], 0.013, 'Steel', metal, seg=14)
    for s in (-1, 1): m.ball((s * 0.815, 0, y), 0.024, 'Steel', metal, seg=16); m.tube([(s * 0.46, 0, y), (s * 0.46, 0, tall - 0.01)], 0.006, 'Steel', metal, seg=8); m.cyl((s * 0.46, 0, tall - 0.012), 0.045, 0.024, 'Steel', metal, seg=24, bevel=0.005)
    for k in (-1, 0, 1):
        x = k * 0.62; m.lathe([(0.165, 0), (0.160, 0.012), (0.120, 0.095), (0.052, 0.148), (0.030, 0.155), (0.030, 0.185)], 'Gloss', shades[(k + 1) % len(shades)], c=(x, 0, low), seg=44, caps=False)
        m.lathe([(0.030, 0.150), (0.050, 0.143), (0.117, 0.091), (0.156, 0.010), (0.165, 0)], 'Paint', '#fff0cf', c=(x, 0, low), seg=44, caps=False); m.cyl((x, 0, low + 0.200), 0.020, 0.045, 'Steel', metal, seg=18)
        m.ring((x, 0, low + 0.001), 0.1635, 0.0045, 'Steel', metal, seg=44, sides=6); m.ball((x, 0, low + 0.062), 0.042, 'Glow', '#ffe6b4', seg=20)
    return m
