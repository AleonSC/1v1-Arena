"""The pool table in the garage, the lamp over it, and what moves about on it: the balls and the cues.

The game goes by the same numbers: Pool.cs and PoolTable.cs. The table stands on z = 0 in the middle of itself, its long side along x.

    python3 pooltable.py      Pool.fbx: the balls and the cues. The table and the lamp are part of the garage: see garage.py.
"""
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
    m.add_mesh(drilled(R(HL + 0.058, HW + 0.058), HIGH - 0.03, HIGH), 'Felt', cloth, smooth=20)
    for q in cushions(): m.slab(q, 0.041, 'Felt', shade(cloth, 1.08), m=move(0, 0, HIGH - 0.002), bevel=0.006)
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
        m.ring((x, 0, low + 0.001), 0.1635, 0.0045, 'Steel', metal, seg=44, sides=6); m.ball((x, 0, low + 0.062), 0.042, 'Glow', '#ffe6b4', seg=20, alpha=0.25)
    return m


COLOURS = ['#f3efe4', '#f0b429', '#2456b0', '#c8322c', '#5b2f8f', '#e0701f', '#1f7a48', '#7a2030', '#17171a']  # the cue ball, and 1 to 8. 9 to 15 are striped in those of 1 to 7
LONG = 1.31  # a cue: PoolTable.CueLong


def Ball(n):
    """Number n, 0 is the one you hit. Its stripe runs round its z axis, its numbers are at both ends of x."""
    m = Model(f'Ball{n}'); m.part = f'Ball{n}'; ivory = COLOURS[0]
    if n == 0:  # a few red dots: that way you see it spin
        m.ball((0, 0, 0), BALL, 'Gloss', ivory, seg=32)
        for q in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)): dot(m, Vector(q), 0.0040, '#c8322c')
        return m
    col = COLOURS[n if n < 9 else n - 8]
    if n < 9: m.ball((0, 0, 0), BALL, 'Gloss', col, seg=32)
    else:
        a = math.radians(33); ring_ = lambda lo, hi, k: [(BALL * math.cos(lo + (hi - lo) * i / k), BALL * math.sin(lo + (hi - lo) * i / k)) for i in range(k + 1)]
        m.lathe(ring_(-a, a, 8), 'Gloss', col, seg=32, caps=False); m.lathe(ring_(a, math.pi / 2, 7)[:-1] + [(0, BALL)], 'Gloss', ivory, seg=32, caps=False); m.lathe([(0, -BALL)] + ring_(-math.pi / 2, -a, 7)[1:], 'Gloss', ivory, seg=32, caps=False)
    for s in (-1, 1): dot(m, Vector((s, 0, 0)), 0.0125, ivory); m.text(str(n), (s * (BALL + 0.0002), 0, -0.0001), 0.0150 if n < 10 else 0.0125, 'Paint', INK, 0.0002, rot=(90, 0, 90 * s), fine=3)
    return m


def dot(m, way, r, col):
    """A round spot on the ball, as bent as it is."""
    a = math.asin(r / BALL); q = Vector((0, 0, 1)).rotation_difference(way).to_matrix().to_4x4(); up = BALL + 0.00012; bm = bmesh.new(); top = bm.verts.new((0, 0, up)); rows = [[bm.verts.new((up * math.sin(a * j / 3) * math.cos(i * math.tau / 24), up * math.sin(a * j / 3) * math.sin(i * math.tau / 24), up * math.cos(a * j / 3))) for i in range(24)] for j in (1, 2, 3)]
    for i in range(24):
        bm.faces.new((top, rows[0][i], rows[0][(i + 1) % 24]))
        for a_, b in zip(rows, rows[1:]): bm.faces.new((a_[i], b[i], b[(i + 1) % 24], a_[(i + 1) % 24]))
    m.add(bm, 'Gloss', col, m=q, smooth=80)


def cue(m, a, b, col='#4e2f1d'):
    """From its butt a to its tip b."""
    a, b = Vector(a), Vector(b); at_ = lambda t: a.lerp(b, t)
    m.tube([at_(0), at_(0.02)], 0.0145, 'Rubber', INK, seg=12); m.tube([at_(0.02), at_(0.24)], [0.0142, 0.0128], 'Panel', col, seg=12); m.tube([at_(0.24), at_(0.40)], [0.0129, 0.0118], 'Cloth', '#2b2b33', seg=12); m.tube([at_(0.40), at_(0.50)], [0.0118, 0.0108], 'Panel', col, seg=12); m.tube([at_(0.50), at_(0.985)], [0.0106, 0.0064], 'Panel', '#d9b27a', seg=12); m.tube([at_(0.985), at_(0.997)], 0.0064, 'Paint', WHITE, seg=12); m.tube([at_(0.997), at_(1)], 0.0060, 'Paint', '#2f6fc0', seg=12)


def Pool():
    """Each in a part of its own, in the middle of itself. A cue's tip is at the middle, and it points where a model looks."""
    m = Model('Pool')
    for n in range(16): m.merge(Ball(n), Matrix.Identity(4), part=f'Ball{n}')
    for k, col in enumerate(('#7a2f2a', '#24508a')): c = Model('Cue'); cue(c, (0, LONG, 0), (0, 0, 0), col); m.merge(c, Matrix.Identity(4), part=f'Cue{k}')
    return m


if __name__ == '__main__':
    kit.clear(); root, made = Pool().objects(); kit.export('Pool', [root] + made); print('Pool.fbx', os.path.getsize(os.path.join(OUT, 'Pool.fbx')) >> 10, 'KB', sum(len(o.data.polygons) for o in made), 'faces', sorted(o.name for o in made)[:6])
