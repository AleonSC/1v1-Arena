"""The two tourists: loud shirt, shorts, sunglasses, socks in sandals. One mesh for each limb, which GapBody.cs poses.

Every limb runs along +z of its own axes from the joint it hangs on, with +y to the outside of the elbow or the front of the
knee; torso and head stand upright. Lengths are in GapPose.cs too. On shirt and cap (Shirt, Team), red is how much of the
player's colour a spot takes, and green how bright it is.
"""
from bench import *
from importlib import util

_spec = util.spec_from_file_location('diver', os.path.join(HERE, '..', 'DumpsterDive', 'diver.py'))
diver = util.module_from_spec(_spec); _spec.loader.exec_module(diver)

UPPER, FORE, THIGH, SHIN = 0.28, 0.26, 0.42, 0.42
SKIN, BURNT, HAIR, SHORTS, SOCK, STRAP = '#e0a27c', '#d9694f', '#6a4326', '#c8b287', '#f1efe6', '#6b4a30'


def skin(v):
    return mix(SKIN, BURNT, 0.22 + 0.5 * rough(v, 0.06, 2))


def shirt(bright=0.5):
    return lambda v: (1.0, bright * (1 + 0.12 * rough(v, 0.09, 3)), 0.5)


def cloth(col, k=0.12):
    return lambda v: kit.shade(kit.rgb(col), 1 + k * rough(v, 0.07, 5)) if False else tuple(c * (1 + k * rough(v, 0.07, 5)) for c in kit.rgb(col))


def body():
    p = Piece('Tourist')

    # ---- torso, from the hips up
    p.part = 'Torso'
    p.soft([((0, -0.02, 0.0), (0.160, 0.11, 0.120)), ((0, 0.03, 0.01), (0.168, 0.08, 0.13)), ((0.09, -0.06, 0), 0.095), ((-0.09, -0.06, 0), 0.095)], 'Cloth', cloth(SHORTS), voxel=0.015, faces=420)
    p.soft([((0, 0.085, 0.030), (0.192, 0.085, 0.165)), ((0, 0.17, 0.035), (0.186, 0.13, 0.158)), ((0, 0.30, 0.01), (0.182, 0.16, 0.130)), ((0, 0.40, 0.0), (0.165, 0.09, 0.10)),
            ((0.12, 0.425, 0), (0.205, 0.43, 0), 0.084, 0.080), ((-0.12, 0.425, 0), (-0.205, 0.43, 0), 0.084, 0.080)],
           'Shirt', shirt(), voxel=0.015, faces=1500)
    p.soft([((0, 0.42, 0.005), (0, 0.57, 0.008), 0.062, 0.054), ((0, 0.415, 0.075), (0.040, 0.050, 0.030))], 'Skin', skin, voxel=0.011, faces=240)
    for s in (-1, 1):  # collar, and the row of buttons
        p.mesh([G(0.012 * s, 0.345, 0.150), G(0.075 * s, 0.405, 0.128), G(0.105 * s, 0.470, 0.062), G(0.070 * s, 0.498, 0.028), G(0.050 * s, 0.445, 0.098)],
               [(0, 1, 2, 3, 4), (4, 3, 2, 1, 0)], 'Shirt', (1, 0.62, 0.5), smooth=20)
    for y in (0.07, 0.15, 0.23, 0.31):
        p.ball(G(0.0, y, 0.196 - 0.42 * max(0, y - 0.13) ** 1.35), (0.0085, 0.006, 0.0085), 'Plain', '#f4ecd8', seg=8)
    # A bum bag, worn the wrong way round, and a camera on its strap.
    p.lathe([(0.192, -0.017), (0.200, -0.014), (0.200, 0.014), (0.192, 0.017)], 'Cloth', '#d13c78', c=G(0, 0.005, 0.018), seg=26, wave=lambda a, t: 1 - 0.20 * abs(math.sin(a)) ** 2, caps=False)
    p.box(G(0.02, 0.0, 0.175), (0.20, 0.075, 0.105), 'Cloth', '#e0508a', bevel=0.026, seg=3)
    p.tube([G(-0.07, 0.018, 0.213), G(0.11, 0.018, 0.213)], 0.004, 'Metal', '#d7d9da', seg=5)
    p.box(G(0, 0.235, 0.215), (0.125, 0.055, 0.082), 'Plain', '#2a2b2f', bevel=0.010, seg=2, gloss=0.4)
    p.box(G(0, 0.272, 0.215), (0.05, 0.035, 0.022), 'Metal', '#b9bdc0', bevel=0.005, seg=1)
    p.lathe([(0.034, 0), (0.034, 0.03), (0.030, 0.034), (0.026, 0.028), (0.0, 0.022)], 'Metal', '#4a4c50', c=G(0, 0.232, 0.24), rot=(90, 0, 0), seg=18)
    p.lathe([(0.026, 0.0), (0.0, 0.006)], 'Glass', '#26405c', c=G(0, 0.232, 0.266), rot=(90, 0, 0), seg=16, caps=False)
    for s in (-1, 1):
        p.tube([G(0.058 * s, 0.262, 0.212), G(0.092 * s, 0.345, 0.158), G(0.100 * s, 0.445, 0.092), G(0.085 * s, 0.512, 0.0), G(0.045 * s, 0.500, -0.066), G(0, 0.488, -0.082)], 0.0065, 'Rubber', STRAP, seg=5, smooth_path=4)

    # ---- head
    p.part = 'Head'
    face = lambda v: mix(mix(SKIN, BURNT, 0.16 + 0.35 * rough(v, 0.05, 2)), BURNT, 0.75 * math.exp(-((v.x / 0.05) ** 2 + ((v.z - 0.09) / 0.045) ** 2)) if v.y < -0.02 else 0)
    p.soft([((0, 0.135, 0.0), (0.088, 0.105, 0.102)), ((0, 0.062, 0.030), (0.066, 0.062, 0.072)), ((0, 0.018, 0.052), (0.036, 0.026, 0.036)), ((0, -0.03, -0.002), (0, 0.05, -0.004), 0.054, 0.056),
            ((0, 0.103, 0.092), (0, 0.085, 0.120), 0.016, 0.021), ((0.092, 0.095, -0.005), (0.013, 0.030, 0.020)), ((-0.092, 0.095, -0.005), (0.013, 0.030, 0.020)),
            ((0.045, 0.075, 0.070), (0.030, 0.026, 0.024)), ((-0.045, 0.075, 0.070), (0.030, 0.026, 0.024))], 'Skin', face, voxel=0.0075, faces=1500)
    # Teeth clenched: this is urgent.
    p.ball(G(0, 0.040, 0.088), (0.030, 0.014, 0.0135), 'Plain', '#3a1512', seg=14)
    p.ball(G(0, 0.0405, 0.0905), (0.026, 0.013, 0.0095), 'Plain', '#f7f3e6', seg=14, gloss=0.8)
    p.tube([G(-0.024, 0.0400, 0.1012), G(0, 0.0400, 0.1048), G(0.024, 0.0400, 0.1012)], 0.0012, 'Plain', '#8e6a58', seg=4)
    # Hair round the back and a moustache.
    p.soft([((0, 0.115, -0.045), (0.094, 0.072, 0.072)), ((0.085, 0.112, -0.02), (0.014, 0.05, 0.035)), ((-0.085, 0.112, -0.02), (0.014, 0.05, 0.035))], 'Cloth', cloth(HAIR, 0.35), voxel=0.010, faces=420, rough_=0.004)
    p.soft([((0.006, 0.064, 0.106), (0.040, 0.054, 0.086), 0.0125, 0.007), ((-0.006, 0.064, 0.106), (-0.040, 0.054, 0.086), 0.0125, 0.007)], 'Cloth', cloth(HAIR, 0.35), voxel=0.005, faces=240)
    # Sunglasses, and eyebrows above them.
    for s in (-1, 1):
        p.box(G(0.037 * s, 0.1225, 0.0985), (0.060, 0.010, 0.044), 'Glass', '#1a1d26', bevel=0.012, seg=2, rot=(0, 0, -13 * s))
        p.box(G(0.037 * s, 0.1225, 0.0965), (0.067, 0.010, 0.051), 'Plain', '#e8b23a', bevel=0.012, seg=2, rot=(0, 0, -13 * s), gloss=0.7)
        p.tube([G(0.068 * s, 0.128, 0.088), G(0.090 * s, 0.128, 0.03), G(0.094 * s, 0.118, -0.012)], 0.0038, 'Plain', '#e8b23a', seg=5, gloss=0.7)
        p.tube([G(0.012 * s, 0.170, 0.101), G(0.036 * s, 0.163, 0.096), G(0.064 * s, 0.150, 0.080)], [0.0075, 0.008, 0.004], 'Cloth', HAIR, seg=6, smooth_path=3)
    p.tube([G(-0.012, 0.128, 0.105), G(0.012, 0.128, 0.105)], 0.0045, 'Plain', '#e8b23a', seg=5)
    # The cap.
    dome = [(0.1005, 0.0), (0.1025, 0.02), (0.099, 0.05), (0.083, 0.082), (0.052, 0.102), (0.016, 0.110), (0.0, 0.111)]
    p.lathe(dome, 'Team', lambda v: (1.0, 0.5 * (1 + 0.1 * rough(v, 0.05, 8)), 0.5), c=G(0, 0.163, -0.004), rot=(5, 0, 0), seg=28, wave=lambda a, t: 1 + 0.045 * abs(math.sin(a)), caps=False)
    p.ball(G(0, 0.275, -0.014), (0.010, 0.010, 0.006), 'Team', (1, 0.7, 0.5), seg=8)
    n = 12
    v = []
    for up in (0.004, -0.004):
        for i in range(n + 1):
            a = math.radians(-66 + 132 * i / n)
            for r, y, z in ((0.098, 0.168, 0), (0.098, 0.158, 0.062 * math.cos(a * 1.15) ** 0.7)):
                v.append(G(math.sin(a) * r, y + up - 0.012 * abs(math.sin(a)) * (1 if z else 0), math.cos(a) * r * 1.02 + z))
    w, f = (n + 1) * 2, []
    for i in range(n):
        a, b = i * 2, i * 2 + 2
        f += [(a, a + 1, b + 1, b), (w + b, w + b + 1, w + a + 1, w + a), (a + 1, w + a + 1, w + b + 1, b + 1)]
    bm = bmesh.new(); vs = [bm.verts.new(q) for q in v]
    for q in f:
        bm.faces.new([vs[i] for i in q])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    p.add(bm, 'Team', lambda q: (1.0 if q.z > 0.15 else 0.6, 0.42, 0.5), smooth=40)
    p.slab([(-0.030, -0.020), (0.030, -0.020), (0.030, 0.020), (-0.030, 0.020)], 0.005, 'Paint', '#f6efdc', m=Matrix.Translation(G(0, 0.200, 0.0975)) @ kit.turn(72, 0, 0), bevel=0.004)

    # ---- limbs
    p.part = 'UpperArm'
    p.soft([((0, 0, 0.05), (0, 0, UPPER), 0.050, 0.044), ((0, -0.010, 0.17), (0.047, 0.051, 0.06))], 'Skin', skin, voxel=0.011, faces=260)
    p.soft([((0, 0, -0.005), (0, 0, 0.115), 0.077, 0.070), ((0, 0, 0.13), (0.076, 0.074, 0.028))], 'Shirt', shirt(), voxel=0.012, faces=300)
    p.part = 'Forearm'
    p.soft([((0, 0, 0), (0, 0, FORE), 0.045, 0.031), ((0, 0.004, 0.070), (0.047, 0.047, 0.075))], 'Skin', skin, voxel=0.010, faces=320)
    p.lathe([(0.032, -0.011), (0.0365, -0.009), (0.0365, 0.009), (0.032, 0.011)], 'Rubber', '#2c2d33', c=G(0, 0, 0.225), rot=(90, 0, 0), seg=16, caps=False)
    p.lathe([(0.017, 0), (0.017, 0.007), (0.014, 0.009), (0, 0.009)], 'Metal', '#e5c14e', c=G(0, 0.033, 0.225), seg=14)
    p.part = 'Thigh'
    p.soft([((0, 0, 0.10), (0, 0, THIGH), 0.074, 0.054)], 'Skin', skin, voxel=0.014, faces=220)
    p.soft([((0, 0, 0), (0, 0, 0.21), 0.104, 0.093), ((0, 0, 0.23), (0.100, 0.100, 0.035))], 'Cloth', cloth(SHORTS), voxel=0.015, faces=360)
    p.part = 'Shin'
    p.soft([((0, 0, 0), (0, 0, SHIN), 0.055, 0.036), ((0, -0.024, 0.13), (0.048, 0.050, 0.10)), ((0, 0.026, -0.004), (0.040, 0.034, 0.048))], 'Skin', skin, voxel=0.012, faces=360)
    p.lathe([(0.046, 0.205), (0.053, 0.209), (0.053, 0.225), (0.049, 0.232), (0.045, 0.32), (0.044, 0.42)], 'Cloth', lambda v: kit.rgb('#d13c40' if -0.260 < v.y < -0.246 or -0.283 < v.y < -0.269 else SOCK), c=G(0, 0, 0), rot=(90, 0, 0), seg=18, caps=False, wave=lambda a, t: 1 + 0.02 * math.sin(a * 9))
    p.part = 'Foot'  # from the ankle, +z ahead, +y up
    p.soft([((0, -0.012, -0.035), (0, -0.040, 0.10), 0.046, 0.036), ((0, 0.015, 0), 0.046), ((0, -0.045, 0.135), (0.043, 0.026, 0.045))], 'Cloth', cloth(SOCK, 0.08), voxel=0.011, faces=320)
    sole = [(-0.040, -0.085), (0.040, -0.085), (0.052, -0.05), (0.045, 0.04), (0.056, 0.13), (0.042, 0.19), (0.0, 0.205), (-0.042, 0.19), (-0.056, 0.13), (-0.045, 0.04), (-0.052, -0.05)]
    p.slab([(-x, -z) for x, z in sole], 0.020, 'Rubber', '#3a2a1f', m=Matrix.Translation((0, 0, -0.09)), bevel=0.004)
    for z, w, h in ((0.125, 0.052, -0.012), (0.055, 0.047, 0.004)):
        p.tube([G(-w, -0.072, z + .01), G(-w * 0.86, -0.035, z), G(0, h, z - 0.012), G(w * 0.86, -0.035, z), G(w, -0.072, z + .01)], 0.012, 'Rubber', STRAP, seg=6, smooth_path=4, flat=0.5)
    p.tube([G(0.044, -0.06, -0.01), G(0.045, 0.004, -0.03), G(0, 0.018, -0.057), G(-0.045, 0.004, -0.03), G(-0.044, -0.06, -0.01)], 0.008, 'Rubber', STRAP, seg=6, smooth_path=4)
    p.part = 'Body'
    return p


def hands():
    """The right hand: wrist at (0, 0, 0), fingers along +z, palm down, thumb to the left. Three shapes."""
    p = Piece('Hands')
    shapes = {
        'Open': (9.0, (14, 18, 14), (-0.80, -0.32, 0.62), (8, 14, 10)),
        'Grip': (4.0, (34, 46, 34), (-0.62, -0.74, 0.50), (6, 26, 26)),
        'Fist': (0.5, (76, 92, 62), (-0.42, -0.55, 0.62), (4, 58, 40)),
    }
    for name, (spread, curl, thumb, bent) in shapes.items():
        p.part = 'Hand' + name
        s = [((0, 0, -0.03), (0, 0, 0.03), 0.030, 0.031), ((0.004, 0.002, 0.058), (0.041, 0.019, 0.046)), ((-0.022, -0.008, 0.045), (0.021, 0.017, 0.032)), ((0.0, 0.002, 0.088), (0.041, 0.0155, 0.019))]
        for i, (x, l) in enumerate(((-0.030, 0.90), (-0.010, 1.0), (0.010, 0.95), (0.030, 0.76))):
            a = math.radians(spread * (i - 1.5))
            s += diver.finger((x, 0.003 - 0.002 * abs(i - 1.5), 0.096), (math.sin(a), 0, math.cos(a)), (0, -1, 0), (0.044 * l, 0.030 * l, 0.024 * l), curl, 0.0112)
        s += diver.finger((-0.029, -0.006, 0.030), thumb, (0.55, -0.55, 0.45), (0.040, 0.034, 0.028), bent, 0.0132)
        p.soft(s, 'Skin', lambda v: mix(SKIN, BURNT, 0.15 + 0.5 * rough(v, 0.05, 6)), voxel=0.0050, smooth=4, faces=1400)
    p.part = 'Body'
    return p


def light(p):
    for part in sorted({k[0] for k in p.bins}):
        one = Piece('one')
        one.bins = {k: b for k, b in p.bins.items() if k[0] == part}
        one.gloss = {k: g for k, g in p.gloss.items() if k[0] == part}
        one.bake(rays=20, reach=0.10, strong=0.5 if part.startswith('Hand') else 0.8)
    return p


def pose(p, h, arms, legs, hip=0.93, lean=0.0, head=0.0, fist='Fist'):
    """Put together, for a picture. arms, legs: for left and right, which way the upper and the lower half go."""
    whole = Piece('Posed')
    put = lambda *a: diver.limb(whole, *a)
    up = Vector((0, math.cos(lean), math.sin(lean))); f = Vector((0, -math.sin(lean), math.cos(lean)))
    at_ = lambda x, y, z: Vector((x, hip, 0)) + up * y + f * z
    put(p, 'Torso', (0, hip, 0), f, up); put(p, 'Head', at_(0, 0.530, 0.008), (math.sin(head), -0.05, math.cos(head)), (0, 1, 0))
    for i, s in enumerate((-1, 1)):
        a = at_(0.215 * s, 0.43, 0); u, o = Vector(arms[i][0]).normalized(), Vector(arms[i][1]).normalized()
        out = Vector((0.6 * s, -0.4, -1))
        put(p, 'UpperArm', a, u, out, s < 0); b = a + u * UPPER
        put(p, 'Forearm', b, o, out, s < 0); c = b + o * FORE
        put(h, 'Hand' + (fist if isinstance(fist, str) else fist[i]), c, o, arms[i][2] if len(arms[i]) > 2 else (s, 0.2, 0.2), s < 0)
        q = at_(0.095 * s, -0.02, 0); t, n = Vector(legs[i][0]).normalized(), Vector(legs[i][1]).normalized(); k = q + t * THIGH
        put(p, 'Thigh', q, t, (0, 0, 1), s < 0); put(p, 'Shin', k, n, (0, 0, 1), s < 0); put(p, 'Foot', k + n * SHIN, legs[i][2] if len(legs[i]) > 2 else (0.15 * s, 0, 1), (0, 1, 0), s < 0)
    return whole


def look(*_):
    p, h = light(body()), light(hands())
    for part in sorted({k[0] for q in (p, h) for k in q.bins}):
        print(part, sum(len(f) - 2 for q in (p, h) for k, b in q.bins.items() if k[0] == part for f in b['f']))
    walk = pose(p, h, (((-0.25, -0.8, 0.35), (0.1, -0.2, 1)), ((0.25, -0.85, -0.3), (-0.1, -0.7, 0.6))), (((-0.05, -1, 0.35), (0, -1, -0.25)), ((0.05, -1, -0.2), (0, -1, -0.45))))
    hold = pose(p, h, (((-0.45, -0.6, 0.6), (0.5, 0.1, 1)), ((0.45, -0.6, 0.6), (-0.5, 0.1, 1))), (((0.12, -1, 0.10), (0.0, -1, -0.1)), ((-0.12, -1, 0.16), (0.0, -1, -0.12))), lean=0.2, fist='Open')
    obs = []
    for i, (q, a, x) in enumerate(((walk, 0.5, 0), (hold, -0.4, 1.1), (walk, 3.6, 2.2))):
        root, made = q.objects(show=True); root.location = (x, 0, 0); root.rotation_euler = (0, 0, a)
        for o in made:
            o.color = (*TEAMS[i % 2], 1)
        obs += made
    bpy.context.view_layer.update()
    kit.picture(os.path.join(WORK, 'people.png'), obs, size=(1500, 1100), view=(0.1, -1, 0.16), samples=20, far=4.6, lens=50, world=0.9)
