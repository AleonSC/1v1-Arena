"""The two gunslingers, larger than life, on a skeleton of 17 bones; their hats and their revolver. TrainPose.cs has the same lengths: change both.

Each has a body of his own, GunmanRed and GunmanBlue, and the hats come off, so those are models of their own. The skirts of the coat aren't
here either: the game hangs them on the belt as cloth (TrainCoat.cs).

The game takes one ink for each material (TrainInk.cs). Only for Leather and Cloth does the colour here count: the dark ones are purple there,
the light ones tan and cream.
"""
from base import *
import people  # Heist's: ../Heist/people.py
from people import limb
from tailor import ramp, shell, stroke, tree

TALL = 1.78
SKIN, HAIR, LINEN, NIGHT, TAN, DARK, GOLD, COAT = '#c68b63', '#2b1b10', '#e4dccf', '#3a3430', '#b98a55', '#2a1c13', '#d9b765', '#f6f0e6'
GRIP, SINK = 0.078, 0.022  # where the gun's handle runs through a fist: along the hand, and into the palm
z = lambda v: v * TALL / 1.8
HEAD = z(1.70)  # the middle of the skull

# How each is built, red and blue: chest, waist and hips (half as wide, half as deep), shoulders, neck, and how thick the limbs are at either end.
# boot, hand, head and hat: how many times as large as anybody else's.
BUILD = (dict(chest=(0.226, 0.150), waist=(0.140, 0.108), hips=(0.142, 0.108), shoulder=0.104, slope=0.070, neck=0.070, arm=(0.086, 0.062), fore=(0.062, 0.064), thigh=0.104, knee=0.072, calf=0.060, jaw=1.18, boot=1.28, hand=1.34, head=1.12, hat=1.26),
         dict(chest=(0.206, 0.134), waist=(0.124, 0.096), hips=(0.132, 0.100), shoulder=0.092, slope=0.056, neck=0.060, arm=(0.074, 0.054), fore=(0.055, 0.058), thigh=0.092, knee=0.064, calf=0.054, jaw=1.08, boot=1.24, hand=1.30, head=1.10, hat=1.26))
HIDE = (DARK, TAN)  # gloves, boots and hats


def skeleton():
    return people.bones(TALL, 0.18, 0.092)


def hand_frame(sk, n):
    """Wrist, and three directions: along the hand, out of its back, towards the thumb. Arms hanging, the thumbs are in front."""
    s = 1 if n == 'L' else -1
    w, e = sk['Hand' + n][:2]
    d = (e - w).normalized()
    back = Vector((s, 0, 0)); back = (back - d * back.dot(d)).normalized()
    thumb = Vector((0, -1, 0)); thumb = (thumb - d * thumb.dot(d) - back * thumb.dot(back)).normalized()
    return w, d, back, thumb


# ---------------------------------------------------------------- hands, legs and boots

def hand(m, sk, n, who):
    """A glove. Right: closed round a handle, the first finger along the gun. Left: half open."""
    w, d, back, thumb = hand_frame(sk, n); k = BUILD[who]['hand']; mid = w + d * GRIP - back * SINK
    spot = lambda a, b, c: mid + (w + d * a + back * b + thumb * c - mid) * k
    bar = lambda ang, r, c: spot(GRIP + math.sin(ang) * r, -SINK + math.cos(ang) * r, c)
    r, shapes = 0.0265, [(w - d * 0.02, spot(0.03, 0.004, 0), 0.030, 0.034 * k), (spot(0.045, 0.004, 0), 0.034 * k)]
    for i in range(4):
        c, t = (1.5 - i) * 0.0218, (0.0128, 0.0132, 0.0128, 0.0116)[i]
        shapes.append((spot(0.030, 0.003, c * 0.8), bar(0.25, r + 0.003, c), 0.0190 * k, 0.0145 * k))
        if n == 'R' and i == 0: p = [bar(0.25, r, c), spot(GRIP + 0.052, -0.004, c + 0.004), spot(GRIP + 0.080, -0.018, c + 0.002), spot(GRIP + 0.090, -0.032, c - 0.006)]
        elif n == 'L': b = 0.62 + 0.10 * i; p = [bar(0.25, r, c), spot(GRIP + 0.048, -0.008, c * 1.05), spot(GRIP + 0.078 - 0.012 * i, -0.014 - 0.026 * b, c * 1.05), spot(GRIP + 0.088 - 0.018 * i, -0.028 - 0.046 * b, c)]
        else: p = [bar(a, r, c) for a in (0.25, 1.05, 1.9, 2.7, 3.45, 4.1)]
        shapes += [(a, b, t * k, t * 0.95 * k) for a, b in zip(p, p[1:])]
    tip = [spot(0.018, -0.008, 0.026), spot(0.05, -0.022, 0.05), spot(0.085, -0.034, 0.056)] if n == 'L' else [spot(0.018, -0.008, 0.026), bar(4.75, r + 0.008, 0.04), bar(3.75, r + 0.004, 0.044), spot(GRIP + 0.036, -0.036, 0.046)]
    shapes += [(p, q, a * k, b * k) for p, q, a, b in zip(tip, tip[1:], (0.0190, 0.0155, 0.0140), (0.0155, 0.0140, 0.0118))]
    m.part = 'Hand' + n
    m.blob(shapes, 'Leather', HIDE[who], 0.0078, 5, 2200)


def gauntlet(m, sk, n, who):
    """Wide open towards the elbow, with a gold edge."""
    el, wr = sk['Fore' + n][0], sk['Hand' + n][0]; d = (wr - el).normalized(); r = BUILD[who]['fore'][1]
    m.part = 'Fore' + n
    m.lathe([(r * 0.80, 0.022), (r * 1.06, 0.004), (r * 1.20, -0.05), (r * 1.62, -0.150), (r * 1.66, -0.156), (r * 1.52, -0.150), (r * 1.0, -0.06)], 'Leather', HIDE[who], tuple(wr), rot=rot_to(d), seg=26, caps=False)
    m.lathe([(r * 1.60, -0.140), (r * 1.70, -0.138), (r * 1.74, -0.157), (r * 1.60, -0.159)], 'Brass', GOLD, tuple(wr), rot=rot_to(d), seg=26, caps=False)


def legs(m, sk, who):
    """Dark trousers with a gold stripe, and chaps over them for the blue one. Each leg is a shape of its own: melted into one, they'd stay stuck together."""
    P = BUILD[who]; wide = P['hips'][0] / 0.150; t, k, c = P['thigh'], P['knee'], P['calf']
    seat = lambda s: ((s * 0.07 * wide, 0.034, z(0.965)), (0.078 * wide, 0.080, 0.088))
    m.part = 'Soft'
    m.blob([((0, 0.012, z(1.0)), (0.132 * wide, P['hips'][1] * 0.92, 0.095)), seat(1), seat(-1)], 'Cloth', NIGHT, 0.0135, 4, 1600)
    for n in 'LR':
        s = 1 if n == 'L' else -1; kn, an, hp = (sk[b + n][0] for b in ('Shin', 'Foot', 'Leg'))
        leg = [(hp + Vector((s * 0.008, 0.005, 0.02)), kn + Vector((s * 0.004, 0.002, 0.06)), t, k * 1.02), (kn + Vector((0, -0.010, 0.0)), (k * 0.96, k * 1.02, k * 1.1)), (kn + Vector((s * 0.004, 0.002, 0.06)), kn + Vector((0, 0.010, -0.12)), k, c * 1.08), seat(s)]
        one = Model('leg'); one.part = 'Soft'; one.blob(leg, 'Cloth', NIGHT, 0.0125, 4, 2200)
        for b in one.bins.values(): b['v'] = [(s * max(0.004, s * v[0]), v[1], v[2]) for v in b['v']]
        m.part = 'Soft'; m.merge(one, Matrix.Identity(4))
        stroke(m, tree(one), [hp + Vector((s * 0.2, 0.0, -0.02)), kn + Vector((s * 0.2, 0.0, 0.12)), kn + Vector((s * 0.2, 0.0, -0.08))], 0.0095, 'Brass', GOLD, 0.0015, False, way=(-s, 0, 0))
        if who == 1:
            low = kn.z - 0.24
            big = [(q[0], q[1], q[2] + 0.017, q[3] + 0.015) if len(q) == 4 else (q[0], tuple(v + 0.017 for v in q[1])) for q in leg] + [(kn + Vector((0, 0.010, -0.12)), an + Vector((s * 0.012, 0.014, 0.10)), c * 1.08 + 0.013, 0.095 * P['boot'])]
            shell(m, big, lambda v: min(hp.z + 0.012 + (v.x * s - 0.06) * 0.55 - v.z, v.z - low - 0.015 * math.sin(v.y * 40), (v.x * s - hp.x * s) + 0.045 + 0.03 * ramp(v.z, [low, kn.z, hp.z], [1.2, 0.6, 0.0])), 'Leather', TAN, voxel=0.0125, trim=(0.0035, 'Hair', HAIR))
            for i in range(15):  # tassels down the outside
                up = (hp.z - 0.06) + (low + 0.03 - hp.z + 0.06) * i / 14; base = hp.lerp(kn, min(1, (hp.z - up) / (hp.z - kn.z))) if up > kn.z else kn.lerp(an, (kn.z - up) / (kn.z - an.z))
                q = Vector((base.x + s * ramp(up, [low, kn.z, hp.z], [0.098 * P['boot'], k + 0.012, t + 0.010]), base.y + 0.012, up))
                m.tube([q, q + Vector((s * 0.020, 0.010, -0.022)), q + Vector((s * 0.026, 0.016, -0.062))], [0.0085, 0.0075, 0.003], 'Leather', TAN, seg=5, flat=0.6)
        boot(m, sk, n, who)


def boot(m, sk, n, who):
    """Up to the calf, high in front and behind, with a heel and a spur."""
    P = BUILD[who]; s = 1 if n == 'L' else -1; an, kn = sk['Foot' + n][0], sk['Shin' + n][0]; d = (an - kn).normalized(); b = P['boot']; c = P['calf'] / 0.060; wide = c * (0.5 + 0.5 * b)
    m.part = 'Shin' + n
    bm = bmesh.new(); seg = 32; rings = []
    for r, up, dip in ((0.058, 0.0, 0), (0.064, 0.05, 0), (0.077, 0.13, 0), (0.086, 0.20, 0), (0.100, 0.285, 0.04), (0.086, 0.289, 0.04), (0.070, 0.20, 0)):
        rings.append([bm.verts.new((math.cos(a) * r * wide, math.sin(a) * r * 1.07 * wide, up - dip * math.cos(a) ** 2)) for a in (2 * math.pi * j / seg for j in range(seg))])
    for p, q in zip(rings, rings[1:]):
        for j in range(seg): bm.faces.new((p[j], p[(j + 1) % seg], q[(j + 1) % seg], q[j]))
    m.add(bm, 'Leather', HIDE[who], Matrix.Translation(an + Vector((0, 0.006, -0.005))) @ Vector((0, 0, 1)).rotation_difference(-d).to_matrix().to_4x4(), smooth=60)
    if who == 0:  # stitched in gold, with straps to pull them on by
        one = Model('b'); one.bins[('B', 'Leather')] = m.bins[('Shin' + n, 'Leather')]; on = tree(one)
        for x in (-1, 1):
            stroke(m, on, [an + Vector((x * 0.012, -0.2, 0.05)), an + Vector((x * 0.034, -0.2, 0.12)), an + Vector((x * 0.012, -0.2, 0.19)), an + Vector((0, -0.2, 0.235))], 0.0034, 'Brass', GOLD, way=(0, 1, 0), taper=False)
            m.tube([an + Vector((x * q * b * c, 0.008, up)) for q, up in ((0.079, 0.17), (0.100, 0.222), (0.080, 0.225))], 0.0085, 'Leather', HIDE[who], seg=6, smooth_path=3, flat=0.4)
    m.part = 'Foot' + n; f = lambda x, y, up: an + Vector((x * b, y * b, up * (0.9 + 0.1 * b)))
    m.blob([(f(0, 0.008, 0.03), f(0, 0.022, -0.030), 0.057 * b, 0.050 * b), (f(0, 0.022, -0.036), f(s * 0.004, -0.10, -0.040), 0.044 * b, 0.043 * b), (f(s * 0.004, -0.10, -0.042), f(s * 0.002, -0.172, -0.052), 0.041 * b, 0.022 * b), (f(0, -0.055, -0.010), 0.040 * b)], 'Leather', HIDE[who], 0.0095, 3, 1500)
    low = an.z - 0.0925
    m.slab([(x * b, y * b) for x, y in ((-0.030, -0.02), (-0.045, -0.10), (-0.030, -0.176), (0, -0.206), (0.030, -0.176), (0.045, -0.10), (0.030, -0.02))], 0.013, 'Hair', HAIR, move(an.x + s * 0.003, an.y, low))
    m.slab([(x * b, y * b) for x, y in ((-0.036, 0.070), (-0.034, 0.004), (0.034, 0.004), (0.036, 0.070), (0, 0.082))], 0.040, 'Hair', HAIR, move(an.x, an.y, low))
    m.ring((an.x, an.y + 0.024 * b, an.z - 0.022), 0.060 * b, 0.0062, 'Brass', GOLD, seg=22, sides=6)
    m.tube([f(0, 0.080, -0.022), f(0, 0.116, -0.016)], 0.0065, 'Brass', GOLD, seg=6)
    bm = bmesh.new(); hub = bm.verts.new((0, 0, 0)); wheel = [bm.verts.new((math.cos(i * math.pi / 8) * r * b, math.sin(i * math.pi / 8) * r * b, 0)) for i in range(16) for r in (0.017 if i % 2 else 0.036,)]
    for i in range(16): bm.faces.new((hub, wheel[i], wheel[(i + 1) % 16]))
    m.add(bm, 'Brass', GOLD, Matrix.Translation(f(0, 0.128, -0.014)) @ turn(0, 90, 0), smooth=0)


# ---------------------------------------------------------------- the coat and what's under it

def torso(P, g=0.0):
    """Chest, waist and shoulders, everything g larger."""
    (cw, cd), (ww, wd), (hw, hd) = P['chest'], P['waist'], P['hips']
    return [((0, 0.014, z(1.375)), (cw + g, cd + g, 0.150 + g)), ((0, 0.010, z(1.43)), (cw * 0.97 + g, cd * 0.90 + g, 0.09 + g)), ((0, 0.014, z(1.21)), (ww + g, wd + g, 0.16 + g)), ((0, 0.016, z(1.07)), (hw + g, hd + g, 0.09 + g)),
            ((0, 0.034, z(1.535)), (P['neck'] + 0.026 + g, 0.050 + g, 0.040 + g))] + [((s * 0.05, 0.024, z(1.515)), (s * 0.16, 0.014, z(1.465)), P['slope'] + g, P['shoulder'] * 0.80 + g) for s in (-1, 1)]


def shoulder(sk, P, n, g=0.0):
    j = sk['Arm' + n][0]; s = 1 if n == 'L' else -1; r = P['shoulder']
    return [(j + Vector((0, 0, 0.004)), r + g), (j + Vector((s * 0.012, 0, -0.05)), (r * 0.96 + g, r * 0.98 + g, r * 1.3 + g))]


def coat(m, sk, who):
    """Down to the belt, open over a waistcoat and a shirt. Returns where its front is."""
    P = BUILD[who]; J = lambda n: sk[n][0]; k = P['chest'][0] / 0.176; waist, elbow = P['waist'][0], P['arm'][1]
    sleeves = [q for n in 'LR' for q in shoulder(sk, P, n) + [limb(sk, 'Arm' + n, *P['arm']), (J('Fore' + n), elbow * 1.06), limb(sk, 'Fore' + n, *P['fore'], b=1.0)]]
    m.part = 'Soft'; m.blob(torso(P) + sleeves, 'Dyed', COAT, 0.0125, 4, 9500)
    one = Model('t'); one.part = 'x'; one.blob(torso(P), 'Dyed', COAT, 0.0125, 4, 6000); body = tree(one)
    def on(x, up, s):
        hit = body.ray_cast(Vector((x, s, z(up))), Vector((0, -s, 0)))[0]
        return hit if hit else Vector((x, 0.1 * s, z(up)))
    front = lambda x, up, out=0.0: on(x, up, -1) + Vector((0, -out, 0))
    back = lambda x, up, out=0.0: on(x, up, 1) + Vector((0, out, 0))

    def sheet(rows, mat, col, smooth):
        """A strip with these rows of corners."""
        bm = bmesh.new(); rows = [[bm.verts.new(p) for p in r] for r in rows]
        for p, q in zip(rows, rows[1:]):
            for i in range(len(p) - 1):
                if (p[i].co - p[i + 1].co).length + (q[i].co - q[i + 1].co).length > 1e-5: bm.faces.new([p[i], p[i + 1], q[i + 1], q[i]])
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6); bmesh.ops.dissolve_degenerate(bm, dist=1e-6, edges=bm.edges)
        if bm.faces: m.add(bm, mat, col, smooth=smooth)

    # The opening: a shirt, and a waistcoat over it with its buttons and a watch chain
    wide = lambda u: ramp(u, [1.03, 1.10, 1.22, 1.33, 1.42, 1.49, 1.56], [v * k for v in (0.086, 0.066, 0.064, 0.082, 0.088, 0.078, 0.05)])
    neck = lambda u: min(wide(u), ramp(u, [1.24, 1.47], [0.0, 0.074 * k]))
    for part, us in (('Spine', np.linspace(1.03, 1.22, 9)), ('Chest', np.linspace(1.22, 1.55, 15))):
        m.part = part
        for mat, col, l, r, out in (('Cloth', LINEN, lambda u: -neck(u), neck, 0.005), ('Leather', DARK, lambda u: -wide(u), lambda u: -neck(u), 0.010), ('Leather', DARK, neck, wide, 0.010)):
            sheet([[front(l(u) + (r(u) - l(u)) * i / 5, u, out) for i in range(6)] for u in us], mat, col, 60)
    for u in (1.08, 1.13, 1.18, 1.23): m.part = 'Chest' if u >= 1.22 else 'Spine'; m.ball(front(0, u, 0.013), (0.0092, 0.005, 0.0092), 'Brass', GOLD, seg=10)
    m.part = 'Spine'; m.tube([front(0.004, 1.155, 0.017), front(0.034 * k, 1.10, 0.019), front(0.060 * k, 1.145, 0.016)], 0.0042, 'Brass', GOLD, seg=6, smooth_path=5)

    # The coat's edges fold back, broad at the chest and to a point; its collar stands up at the back
    m.part = 'Chest'
    for s in (-1, 1):
        bm = bmesh.new(); rows = [[bm.verts.new(front(s * (wide(u) - 0.006 + out * k * t), u, 0.016 + 0.006 * math.sin(math.pi * t))) for t in (0, 0.33, 0.67, 1)] for u, out in ((1.545, 0.030), (1.50, 0.050), (1.45, 0.064), (1.422, 0.070), (1.418, 0.046), (1.36, 0.040), (1.28, 0.018), (1.21, 0.002))]
        for p, q in zip(rows, rows[1:]):
            for i in range(3): bm.faces.new([p[i], p[i + 1], q[i + 1], q[i]][::s])
        rim = bmesh.ops.extrude_face_region(bm, geom=bm.faces[:]); bmesh.ops.translate(bm, vec=(0, 0.012, 0), verts=[v for v in rim['geom'] if isinstance(v, bmesh.types.BMVert)])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, 'Dyed', COAT, smooth=40)
    r = P['neck'] + 0.034
    m.lathe([(r * 1.10, -0.020), (r * 1.06, 0.010), (r * 1.13, 0.046), (r * 1.20, 0.049), (r * 1.20, 0.004), (r * 1.34, -0.026), (r * 1.62, -0.056)], 'Dyed', COAT, (0, 0.022, z(1.545)), rot=(13, 0, 0), seg=30, caps=False, wave=lambda a, t: 1 - (0.45 * max(0, -math.sin(a)) ** 1.5 if t > 0.75 else 0))
    m.blob([((0, 0.075, z(1.515)), (0.085, 0.045, 0.045))], 'Dyed', COAT, 0.0125, 3, 500)

    # A yoke across the shoulders, edged in gold; behind it comes to three points
    m.part = 'Soft'
    def keep(v):
        up = v.z / z(1); a = abs(v.x)
        hem = 1.32 + 0.10 * abs(math.sin(math.pi * min(1, a / 0.19))) ** 0.8 * (0.45 if a < 0.095 else 0.6) if v.y > 0 else 1.40
        side = a - wide(min(1.55, max(1.05, up))) - (0.074 if up > 1.41 else 0.045) * k if v.y < -0.01 else 1
        return min(v.z - z(hem), side, 0.285 * (0.6 + 0.4 * k) - a)
    shell(m, torso(P, 0.013) + [q for n in 'LR' for q in shoulder(sk, P, n, 0.013)], keep, 'Dyed', COAT, 0.012, voxel=0.0115, faces=9000, trim=(0.0075, 'Brass', GOLD))

    # Creases: inside the elbows, along the forearms, under the arms, at the waist
    all_ = tree(m, 'Dyed'); ink = lambda pts, w=0.0032, **q: stroke(m, all_, pts, w, 'Hair', HAIR, **q); V = lambda *q: Vector(q)
    for n in 'LR':
        s = 1 if n == 'L' else -1; el, wr = J('Fore' + n), J('Hand' + n); r = elbow
        for up, w in ((0.050, 0.8), (0.016, 1.0), (-0.024, 0.75)): ink([el + V(-s * r * w, -r, up), el + V(0, -r * 1.3, up - 0.014), el + V(s * r * w, -r * 0.8, up + 0.016)], 0.0036)
        for up in (0.034, -0.012): ink([el + V(-s * r * 0.5, r, up), el + V(s * r * 0.5, r * 1.2, up + 0.022)])
        ink([wr.lerp(el, a) + V(s * x, y, 0) for a, x, y in ((0.5, 0.05, 0.05), (0.72, 0.05, 0.02), (0.80, 0.03, -0.05))], 0.003)
        ax = V(s * (P['chest'][0] - 0.012), 0, z(1.33))
        for a, b, c in ((-0.02, -0.075, 0.075), (-0.05, -0.105, 0.06)): ink([ax + V(0, 0.10, a), ax + V(-s * 0.035, 0.13, b), ax + V(-s * c, 0.14, b - 0.025)], 0.0036)
        ink([V(s * waist, 0.06, z(1.12)), V(s * waist * 0.72, 0.12, z(1.105)), V(s * waist * 0.45, 0.13, z(1.13))], 0.0036)
        ink([V(s * waist, -0.02, z(1.16)), V(s * waist * 0.9, 0.08, z(1.165)), V(s * waist * 0.6, 0.12, z(1.19))], 0.003)
        p = front(s * min(wide(1.12) + 0.050 * k, waist * 0.80), 1.115); out = body.find_nearest(p)[1]  # a pocket's flap
        m.part = 'Spine'; m.box(p + out * 0.008, (0.070 * k, 0.012, 0.034), 'Dyed', COAT, bevel=0.005, rot=(0, 0, math.degrees(math.atan2(out.x, -out.y)))); m.part = 'Soft'
    ink([back(0, u) for u in (1.32, 1.24, 1.15, 1.06)], 0.0040, taper=False)  # the seam up the back, over the split
    m.part = 'Spine'; w = waist * 0.62  # and a strap across it with two buttons
    sheet([[back(w - 2 * w * i / 10, u, o) for i in range(11)] for u, o in ((1.095, 0.002), (1.098, 0.013), (1.137, 0.013), (1.140, 0.002))], 'Dyed', COAT, 40)
    for s in (-1, 1): m.ball(back(s * w * 0.86, 1.118, 0.015), (0.0125, 0.006, 0.0125), 'Brass', GOLD, seg=12)
    return front


def belts(m, who):
    """Two, crossed and full of cartridges, with a holster at each hip."""
    m.part = 'Hips'; P = BUILD[who]; q = P['hips'][0] / 0.150; dy = P['hips'][1] / 0.112 * 0.80; col, sheath = ((TAN, DARK), (DARK, TAN))[who]
    for tilt, up in (((3, -8, 0), 1.0), ((3, 9, 0), 0.985)):
        c = (0, 0.016, z(up)); ring = at(c, tilt)
        m.lathe([(0.152, -0.032), (0.160, -0.029), (0.160, 0.029), (0.152, 0.032)], 'Leather', col, c, seg=44, size=(q, dy, 1), rot=tilt)
        for i in range(-7, 17): a = math.radians(45 + i * 10.6); m.cyl(ring @ Vector((math.cos(a) * 0.1635 * q, math.sin(a) * 0.1635 * dy, 0)), 0.0078, 0.040, 'Brass', GOLD, seg=8)
        if up == 1.0: buckle = ring @ Vector((0, -0.160 * dy, 0))
    m.box(buckle + Vector((0, -0.006, 0)), (0.088, 0.012, 0.066), 'Brass', GOLD, bevel=0.006)
    if who == 0: m.box(buckle + Vector((0, -0.013, 0)), (0.050, 0.008, 0.034), 'Leather', DARK, bevel=0.004)
    else: m.ball(buckle + Vector((0, -0.012, 0)), (0.020, 0.006, 0.020), 'Leather', DARK, seg=12)
    for s in (-1, 1):
        hip = Vector((s * 0.178 * q, 0.006, z(0.975)))
        m.slab([(-0.052, 0.050), (-0.058, -0.06), (-0.042, -0.215), (0.0, -0.24), (0.042, -0.215), (0.052, -0.06), (0.050, 0.050)], 0.014, 'Leather', DARK, Matrix.Translation(hip + Vector((-0.007, 0, 0))) @ turn(90, 0, 90), 0.004)
        m.tube([hip + Vector((s * 0.026, 0, 0.034)), hip + Vector((s * 0.029, -0.002, -0.08)), hip + Vector((s * 0.022, -0.010, -0.215))], [0.036, 0.033, 0.024], 'Leather', sheath, seg=14, flat=0.74, smooth_path=3)
        m.ball(hip + Vector((s * 0.054, -0.001, -0.055)), (0.005, 0.016, 0.016), 'Brass', GOLD, seg=12)


# ---------------------------------------------------------------- heads

def head(m, who):
    P = BUILD[who]; jaw, h = P['jaw'], HEAD; m.part = 'Head'
    b = Model('head'); b.part = 'Head'
    b.blob([((0, 0.012, h + 0.012), (0.083, 0.098, 0.106)), ((0, -0.018, h - 0.056), (0.067 * jaw, 0.070, 0.058)), ((0, -0.056, h - 0.098), (0.036 * jaw, 0.032, 0.024 * jaw)), ((-0.052 * jaw, -0.006, h - 0.078), (0.021, 0.042, 0.028)), ((0.052 * jaw, -0.006, h - 0.078), (0.021, 0.042, 0.028)),
            ((0, 0.018, h - 0.07), (0, 0.022, h - 0.20), P['neck'], P['neck'] * 1.14), ((0, -0.090, h + 0.016), (0, -0.126, h - 0.024), 0.0125, 0.0195), ((-0.015, -0.100, h - 0.028), 0.0112), ((0.015, -0.100, h - 0.028), 0.0112),
            ((0, -0.080, h - 0.056), (0.028, 0.018, 0.010)), ((0, -0.079, h - 0.070), (0.024, 0.017, 0.010)), ((-0.036, -0.074, h + 0.029), (0.036, 0.025, 0.0145)), ((0.036, -0.074, h + 0.029), (0.036, 0.025, 0.0145)),
            ((-0.050, -0.052, h - 0.020), (0.025, 0.027, 0.018)), ((0.050, -0.052, h - 0.020), (0.025, 0.027, 0.018)), ((-0.088, 0.016, h - 0.004), (0.014, 0.025, 0.036)), ((0.088, 0.016, h - 0.004), (0.014, 0.025, 0.036))], 'Skin', SKIN, 0.0072, 3, 6500)
    if who == 1:  # the scarf presses the nose flat
        for q in b.bins.values(): q['v'] = [(v[0], max(v[1], -0.106), v[2]) if v[2] < h - 0.006 else v for v in q['v']]
    on = tree(b); m.merge(b, Matrix.Identity(4))
    ink = lambda pts, w: stroke(m, on, pts, w, 'Hair', HAIR, way=(0, 1, 0))
    for s in (-1, 1):
        m.ball((s * 0.0335, -0.079, h + 0.0055), (0.0150, 0.0105, 0.0066), 'Cloth', LINEN, seg=14); m.ball((s * 0.0325, -0.0875, h + 0.0056), (0.0066, 0.0045, 0.0064), 'Hair', HAIR, seg=10)
        m.tube([(s * 0.014, -0.090, h + 0.0095), (s * 0.033, -0.0935, h + 0.0140), (s * 0.055, -0.078, h + 0.0070)], [0.003, 0.0046, 0.0030], 'Hair', HAIR, seg=6, smooth_path=4)
        m.tube([(s * 0.0110, -0.1000, h + 0.0145), (s * 0.034, -0.1025, h + 0.0365), (s * 0.066, -0.076, h + 0.0325)], [0.0078, 0.0098, 0.0035], 'Hair', HAIR, seg=6, smooth_path=4)
        ink([(s * 0.050, 0, h - 0.030), (s * 0.058, 0, h - 0.050), (s * 0.056, 0, h - 0.072)], 0.0022)
        m.tube([(s * 0.099, 0.024, h + 0.020), (s * 0.103, 0.034, h + 0.004), (s * 0.097, 0.022, h - 0.020)], 0.003, 'Hair', HAIR, seg=5, smooth_path=4)
    ink([(-0.024, 0, h - 0.063), (0, 0, h - 0.0615), (0.024, 0, h - 0.064)], 0.0032)
    # Hair that ends in locks, not in a cap
    rs = np.random.RandomState(3 + who)
    cap = [((0, 0.034, h + 0.03), (0.0915, 0.090, 0.092)), ((0, 0.010, h + 0.052), (0.087, 0.090, 0.078)), ((0, 0.054, h - 0.018), (0.076, 0.062, 0.058)), ((-0.0835, 0.000, h + 0.020), (0.0095, 0.022, 0.046)), ((0.0835, 0.000, h + 0.020), (0.0095, 0.022, 0.046))]
    for i in range(9):
        a = math.radians(-74 + i * 18.5); x, y = math.sin(a), math.cos(a); p = Vector((x * 0.079, 0.032 + y * 0.076, h - 0.045))
        cap.append((p, p + Vector((x * 0.012, 0.012 + y * 0.004, -0.030 * rs.uniform(0.7, 1.25))), 0.0185, 0.005))
    b = Model('hair'); b.part = 'Head'; b.blob(cap, 'Hair', HAIR, 0.0068, 2, 3600); m.merge(b, Matrix.Identity(4))
    (moustache if who == 0 else mask)(m, h, jaw)
    low = Vector((0, 0.01, h - 0.11)); s = P['head']  # larger, about the neck
    for (part, _), q in m.bins.items():
        if part == 'Head': q['v'] = [(low.x + (v[0] - low.x) * s, low.y + (v[1] - low.y) * s, low.z + (v[2] - low.z) * s if v[2] > low.z else v[2]) for v in q['v']]


def moustache(m, h, jaw):
    """It sweeps out, and up at the ends. A tuft under the lip, whiskers, and a cigar in the corner of the mouth."""
    k, shapes = 1.4, []
    for s in (-1, 1): shapes += [((s * 0.004, -0.112, h - 0.044), (s * 0.030 * k, -0.105, h - 0.052), 0.0110, 0.0135 * k), ((s * 0.030 * k, -0.105, h - 0.052), (s * 0.050 * k, -0.088, h - 0.070), 0.0135 * k, 0.0100 * k), ((s * 0.050 * k, -0.088, h - 0.070), (s * (0.056 * k + 0.017), -0.080, h - 0.049), 0.0100 * k, 0.0035)]
    m.blob(shapes, 'Hair', HAIR, 0.0050, 2, 1100)
    m.tube([(0, -0.092, h - 0.082), (0, -0.092, h - 0.100)], [0.0085, 0.003], 'Hair', HAIR, seg=6)
    for s in (-1, 1): m.tube([(s * 0.086, 0.000, h + 0.01), (s * 0.084, -0.012, h - 0.030), (s * 0.077, -0.022, h - 0.052)], [0.010, 0.012, 0.004], 'Hair', HAIR, seg=6, smooth_path=3)
    m.tube([(0.020, -0.088, h - 0.062), (0.040, -0.150, h - 0.066)], 0.0082, 'Leather', TAN, seg=8); m.ball((0.0405, -0.152, h - 0.066), 0.0085, 'Glow', '#ffd27a', seg=8)


def mask(m, h, jaw):
    """A scarf over nose and mouth: folds, a point that hangs down in front, and a knot behind."""
    m.lathe([(0.062, -0.112), (0.079, -0.080), (0.086, -0.040), (0.0905, -0.016), (0.0915, -0.004), (0.086, -0.008)], 'Dyed', COAT, (0, 0.002, h - 0.016), seg=44, size=(1.0 + (jaw - 1) * 0.6, 1.32, 1), rot=(-8, 0, 0), caps=False, wave=lambda a, t: 1 + 0.024 * math.sin(a * 9) * (1 - t) + 0.120 * max(0, math.sin(-a)) ** 10 * (0.4 + 0.6 * t))
    m.slab([(-0.062, -0.02), (-0.030, -0.080), (0.004, -0.145), (0.034, -0.078), (0.062, -0.02), (0.036, 0.034), (-0.036, 0.034)], 0.008, 'Dyed', COAT, at((0, -0.094, h - 0.100), (72, 0, 0)), 0.002)
    on = tree(m, 'Dyed')
    for x0, x1, a, c in ((-0.076, -0.022, -0.030, -0.092), (0.076, 0.026, -0.030, -0.088), (-0.080, -0.044, -0.056, -0.104), (0.080, 0.046, -0.058, -0.104)): stroke(m, on, [(x0, 0, h + a), ((x0 + x1) / 2, 0, h + (a + c) / 2 - 0.004), (x1, 0, h + c)], 0.0028, 'Hair', HAIR, way=(0, 1, 0))
    for s in (-1, 1): m.tube([(s * 0.006, 0.122, h - 0.030), (s * 0.030, 0.146, h - 0.062), (s * 0.044, 0.152, h - 0.125)], [0.012, 0.016, 0.006], 'Dyed', COAT, seg=7, smooth_path=4, flat=0.45)
    m.ball((0, 0.122, h - 0.030), (0.018, 0.014, 0.014), 'Dyed', COAT, seg=10)


def scarf(m, front):
    """The red one's, round the neck; its point lies on the chest."""
    m.part = 'Chest'; r = BUILD[0]['neck'] + 0.016
    m.lathe([(r, -0.034), (r * 1.34, -0.022), (r * 1.40, 0.004), (r * 1.20, 0.030), (r * 0.98, 0.032)], 'Dyed', COAT, (0, 0.006, z(1.548)), rot=(12, 0, 0), seg=32, caps=False, wave=lambda a, t: 1 + 0.05 * math.sin(a * 6 + 5 * t))
    a, b = front(0, 1.525, 0.012), front(0, 1.44, 0.020); a.y = min(a.y, 0.012 - r * 1.36); up = (a - b).normalized(); right = Vector((1, 0, 0))
    m.slab([(-0.058, 0.0), (-0.024, -0.058), (0.0, -0.092), (0.024, -0.058), (0.058, 0.0), (0.03, 0.03), (-0.03, 0.03)], 0.009, 'Dyed', COAT, Matrix.Translation(a) @ Matrix((right, up, right.cross(up))).transposed().to_4x4(), 0.002)


def star(m, front, x, u, size):
    m.part = 'Chest'
    bm = bmesh.new(); hub = bm.verts.new((0, 0, 0.007)); r = [bm.verts.new((math.sin(i * math.pi / 5) * q, math.cos(i * math.pi / 5) * q, 0)) for i in range(10) for q in (size * 0.46 if i % 2 else size,)]
    for i in range(10): bm.faces.new((hub, r[(i + 1) % 10], r[i]))
    m.add(bm, 'Brass', GOLD, Matrix.Translation(front(x, u, 0.034)) @ turn(90, 0, math.degrees(math.atan2(x, 0.34))), smooth=0)


def sunny(m):
    """They turn about, so the sun gets everywhere: that's what alpha says. The shader sees to their shade."""
    for b in m.bins.values(): b['c'] = [(*c[:3], 1.0) for c in b['c']]
    return m


def gunman(who):
    """0 the red one, 1 the blue one. A part named after a bone goes stiffly with it; Soft bends."""
    sk = skeleton(); m = Model(('GunmanRed', 'GunmanBlue')[who])
    legs(m, sk, who); front = coat(m, sk, who); belts(m, who); head(m, who)
    for n in 'LR': gauntlet(m, sk, n, who); hand(m, sk, n, who)
    if who == 0: scarf(m, front); star(m, front, 0.168, 1.375, 0.046)
    return sunny(m), sk


def GunmanRed(): return gunman(0)
def GunmanBlue(): return gunman(1)


# ---------------------------------------------------------------- hats. Nought is the middle of the skull.

def brim(m, wide, long, curl, col, dip=0.012):
    bm = bmesh.new()
    seg, steps = 48, 7
    for side in (0, 1):
        rings = []
        for k in range(steps + 1):
            t = k / steps
            ring = []
            for j in range(seg):
                a = 2 * math.pi * j / seg
                c, s = math.cos(a), math.sin(a)
                rx, ry = 0.083 + (wide - 0.083) * t, 0.101 + (long - 0.101) * t
                up = curl * (abs(c) ** 2.5) * t * t - dip * (abs(s) ** 3) * t * t
                ring.append(bm.verts.new((c * rx, s * ry + 0.012, up - (0.0055 if side else 0) * (1 - 0.3 * t))))
            rings.append(ring)
        for a, b in zip(rings, rings[1:]):
            for j in range(seg):
                f = [a[j], a[(j + 1) % seg], b[(j + 1) % seg], b[j]]
                bm.faces.new(f if side else f[::-1])
        if side == 0: rim = rings[-1]
        else:
            for j in range(seg): bm.faces.new([rim[j], rim[(j + 1) % seg], rings[-1][(j + 1) % seg], rings[-1][j]][::-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    m.add(bm, 'Leather', col, move(0, 0, 0.052), smooth=50)


def crown(m, high, col, pinch, dent, top=0.72):
    """pinch: how far the front is pressed in from both sides. dent: how deep the crease on top is."""
    bm = bmesh.new()
    seg, steps = 48, 14
    prof = [(1.0, 0.0), (1.0, 0.012), (0.985, 0.2), (0.96, 0.45), (0.92, 0.7), (0.875, 0.88), (0.80, 0.97), (0.68, 1.0), (0.52, 1.0), (0.34, 1.0), (0.16, 1.0)]
    rings = []
    for r, t in prof:
        ring = []
        for j in range(seg):
            a = 2 * math.pi * j / seg
            c, s = math.cos(a), math.sin(a)
            x, y = c * 0.0865 * r, s * 0.1045 * r + 0.012
            x *= 1 - pinch * t * max(0, -s) ** 1.5 * (0.5 + 0.5 * r)
            zz = high * t * (1 + (0.06 if s < 0 else -0.05) * abs(s) * t)
            if t > 0.9: zz -= dent * math.exp(-(x / 0.024) ** 2) * (1 - max(0, r - 0.6) * 1.6)
            ring.append(bm.verts.new((x, y, zz)))
        rings.append(ring)
    for a, b in zip(rings, rings[1:]):
        for j in range(seg): bm.faces.new([a[j], a[(j + 1) % seg], b[(j + 1) % seg], b[j]])
    bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    m.add(bm, 'Leather', col, move(0, 0, 0.052), smooth=70)


def band(m, col, width=0.02):
    m.lathe([(0.0868, 0.002), (0.0895, 0.004), (0.0888, width), (0.0862, width + 0.002)], 'Dyed', col, (0, 0.012, 0.052), seg=40, size=(1, 1.205, 1))


def worn_by(m, who):
    """Larger, and higher up on a larger head."""
    k = BUILD[who]['hat']; up = (BUILD[who]['head'] - 1) * 0.11
    for b in m.bins.values(): b['v'] = [(v[0] * k, v[1] * k, v[2] * (0.5 + 0.5 * k) + up) for v in b['v']]
    return sunny(m)


def HatRed():
    """Black and tall, with a very wide brim and gold studs."""
    m = Model('HatRed')
    brim(m, 0.212, 0.216, 0.034, DARK, 0.012); crown(m, 0.112, DARK, 0.14, 0.022); band(m, COAT, 0.028)
    for i in range(-4, 5): a = math.radians(-90 + i * 15); m.ball((math.cos(a) * 0.0925, math.sin(a) * 0.1115 + 0.012, 0.069), 0.0080, 'Brass', GOLD, seg=9)
    return worn_by(m, 0)


def HatBlue():
    """Pale felt, creased, the brim rolled up at the sides, and a feather in the band."""
    m = Model('HatBlue')
    brim(m, 0.196, 0.220, 0.086, TAN, 0.016); crown(m, 0.146, TAN, 0.32, 0.040); band(m, COAT, 0.024)
    foot = Vector((0.094, 0.030, 0.062)); bend = lambda t: 0.18 * t + 1.6 * t * t
    bm = bmesh.new(); rows = [[bm.verts.new((x * 0.024 * math.sin(math.pi * (0.10 + 0.86 * i / 8)) ** 0.7, bend(i / 8 * 0.185), i / 8 * 0.185)) for x in (-1, 0, 1)] for i in range(9)]
    for p, q in zip(rows, rows[1:]):
        for i in range(2): bm.faces.new((p[i], p[i + 1], q[i + 1], q[i]))
    m.add(bm, 'Cloth', LINEN, at(foot, (0, 14, 12)), smooth=60)
    m.tube([foot + turn(0, 14, 12).to_3x3() @ Vector((0, bend(t), t)) for t in (0.0, 0.05, 0.1, 0.15)], 0.003, 'Hair', HAIR, seg=5)
    return worn_by(m, 1)


# ---------------------------------------------------------------- the revolver. Nought is where it's held; the muzzle points along -y, the handle down.

MUZZLE = Vector((0, -0.262, 0.071))
CYLINDER = Vector((0, -0.07, 0.057))


def Colt():
    m = Model('Colt')
    steel, blue, nut = '#5b5e63', '#34373d', '#6a3d22'
    m.part = 'Body'
    m.cyl((0, -0.182, 0.071), 0.0092, 0.16, 'Iron', blue, seg=16, rot=(90, 0, 0)); m.cyl((0, -0.261, 0.071), 0.0060, 0.0025, 'Iron', '#08080a', seg=12, rot=(90, 0, 0))
    m.cyl((0.0035, -0.165, 0.053), 0.0052, 0.115, 'Iron', blue, seg=10, rot=(90, 0, 0))
    m.slab([(-0.255, 0.079), (-0.245, 0.0895), (-0.236, 0.079)], 0.0026, 'Iron', blue, Matrix.Translation((-0.0013, 0, 0)) @ turn(90, 0, 90))
    side = Matrix.Translation((-0.0115, 0, 0)) @ turn(90, 0, 90)
    m.slab([(-0.036, 0.036), (-0.018, 0.034), (0.002, 0.027), (0.013, 0.045), (0.006, 0.074), (-0.012, 0.0845), (-0.036, 0.0845)], 0.023, 'Iron', steel, side, 0.0016)
    m.box((0, -0.068, 0.0812), (0.0215, 0.070, 0.0066), 'Iron', steel, bevel=0.0016); m.box((0, -0.068, 0.0338), (0.0215, 0.070, 0.0060), 'Iron', steel, bevel=0.0016)
    m.box((0, -0.100, 0.058), (0.0225, 0.007, 0.047), 'Iron', steel, bevel=0.002)
    m.tube([(0, -0.062, 0.038), (0, -0.058, 0.016), (0, -0.036, 0.008), (0, -0.016, 0.016), (0, -0.010, 0.034)], 0.0034, 'Brass', '#b98f45', seg=8, smooth_path=5, flat=1.6)
    m.tube([(0, -0.040, 0.036), (0, -0.034, 0.024), (0, -0.039, 0.015)], 0.0026, 'Iron', steel, seg=6, smooth_path=4)
    m.part = 'Grip'
    m.tube([(0, -0.006, 0.05), (0, 0.004, 0.024), (0, 0.003, -0.01), (0, 0.010, -0.038), (0, 0.022, -0.052)], [0.0135, 0.0145, 0.0155, 0.0185, 0.0165], 'Wood', nut, seg=14, smooth_path=5, flat=1.0)
    m.tube([(0, -0.0145, 0.046), (0, -0.0095, 0.022), (0, -0.0115, -0.008), (0, -0.007, -0.036), (0, 0.004, -0.058)], 0.0042, 'Brass', '#b98f45', seg=6, smooth_path=5)
    m.part = 'Hammer'
    m.tube([(0, 0.004, 0.066), (0, 0.014, 0.082), (0, 0.026, 0.088), (0, 0.036, 0.084)], [0.0055, 0.005, 0.0042, 0.003], 'Iron', steel, seg=8, smooth_path=4)
    # It turns, so it's a part of its own, about CYLINDER.
    m.part = 'Cylinder'
    c = CYLINDER
    flutes = lambda a, t: 1 - 0.13 * max(0, math.cos(a * 6)) ** 6 * (1 if t < 0.62 else 0)
    m.lathe([(0.0185, -0.0255), (0.0205, -0.0235), (0.0208, 0.004), (0.0208, 0.021), (0.0195, 0.0245)], 'Iron', '#6d7076', tuple(c), seg=48, rot=(-90, 0, 0), wave=flutes)
    for k in range(6):
        a = k * math.pi / 3
        m.cyl(c + Vector((math.cos(a) * 0.0128, 0.0246, math.sin(a) * 0.0128)), 0.0052, 0.0022, 'Brass', '#c99a52', seg=10, rot=(90, 0, 0))
        m.cyl(c + Vector((math.cos(a) * 0.0128, -0.0252, math.sin(a) * 0.0128)), 0.0046, 0.0012, 'Iron', '#0b0b0d', seg=10, rot=(90, 0, 0))
    lit_by(m, tree_of(m), reach=0.05, rays=20, strong=0.55)
    return m


def Bullet():
    """What is pushed into it, a little large."""
    m = Model('Bullet')
    m.lathe([(0.0062, -0.017), (0.0070, -0.0165), (0.0070, -0.0145), (0.0060, -0.014), (0.0060, 0.006), (0.0056, 0.0065), (0.0052, 0.012), (0.0032, 0.0175), (0.0, 0.0195)], 'Brass', '#d8a352', seg=14)
    return m
