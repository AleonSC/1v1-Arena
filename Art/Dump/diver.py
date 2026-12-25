"""A dumpster diver: wetsuit, snorkel, washing-up gloves and flippers. One mesh for each limb, which DumpBody.cs poses.

Every limb runs along +z of its own axes from the joint it hangs on, with +y to the outside of the elbow or the front of the
knee; torso and head stand upright. Lengths are in DumpBody.cs too. On the suit, red is how much of the player's colour a
spot takes (none below a half, all of it above), and green how bright it is.
"""
from base import *

GLOVE = '#d8697a'
UPPER, FORE, THIGH, SHIN = 0.28, 0.26, 0.42, 0.42


def suit(where, bright=0.5):
    """where(game x, y, z) -> 0..1: how much of the player's colour."""
    def paint(v):
        x, y, z = -v.x, v.z, -v.y
        return (min(1.0, max(0.0, where(x, y, z))), bright * (1 + 0.10 * rough(v, 0.09, 3)), 0.5)
    return paint


def edge(d, soft=0.16):
    """d: metres inside a panel. It fades slowly, and the shader cuts it off sharply half way: that gives clean edges on few faces."""
    return 0.5 + d / soft


def body():
    p = Piece('Diver')

    # ---- torso, from the hips up
    p.part = 'Torso'
    p.soft([((0, 0.0, 0.0), (0.165, 0.12, 0.125)), ((0, 0.13, 0.035), (0.172, 0.15, 0.145)), ((0, 0.30, 0.01), (0.178, 0.16, 0.125)), ((0, 0.40, 0.0), (0.16, 0.10, 0.10)),
            ((0.12, 0.42, 0), (0.205, 0.43, 0), 0.085, 0.078), ((-0.12, 0.42, 0), (-0.205, 0.43, 0), 0.085, 0.078), ((0, 0.42, 0), (0, 0.55, 0.005), 0.075, 0.06)],
           'Suit', suit(lambda x, y, z: max(edge(y - 0.27 - 0.35 * abs(x)), edge(abs(x) - 0.115 - 0.02 * math.cos(y * 12)))),
           voxel=0.017, faces=1300)
    # zip, belt with lead weights, and a pouch
    p.tube([G(0, 0.10, 0.183), G(0, 0.22, 0.176), G(0, 0.34, 0.145), G(0, 0.44, 0.095)], 0.006, 'Metal', STEEL, seg=5, smooth_path=2)
    p.lathe([(0.176, -0.028), (0.186, -0.024), (0.186, 0.024), (0.176, 0.028)], 'Rubber', '#35373b', c=G(0, 0.045, 0.012), seg=26, wave=lambda a, t: 1 - 0.13 * abs(math.sin(a)) ** 2, caps=False)
    for a in (-62, -28, 28, 62):
        q = math.radians(a)
        p.box(G(math.sin(q) * 0.187, 0.045, 0.012 + math.cos(q) * 0.168), (0.062, 0.035, 0.062), 'Metal', '#6d7378', bevel=0.008, seg=1, rot=(0, 0, a))
    p.box(G(0, 0.045, 0.186), (0.06, 0.02, 0.05), 'Metal', STEEL, bevel=0.006, seg=1)

    # ---- head: a hood with a face in it
    p.part = 'Head'
    face = lambda v: mix('#c98d6c', '#a86a50', 0.3 + 0.7 * rough(v, 0.05, 2))
    p.soft([((0, 0.115, 0.0), (0.098, 0.118, 0.112)), ((0, 0.045, 0.028), (0.07, 0.06, 0.075)), ((0, -0.03, -0.005), (0, 0.05, -0.005), 0.062, 0.066)], 'Suit',
           suit(lambda x, y, z: edge(y - 0.150 + 0.25 * z)), voxel=0.012, faces=900)
    p.soft([((0, 0.085, 0.052), (0.066, 0.082, 0.066)), ((0, 0.042, 0.092), (0.026, 0.017, 0.017)), ((0, 0.018, 0.075), (0.036, 0.024, 0.030))], 'Skin', face, voxel=0.009, faces=420)
    # the mask
    p.soft([((0.036, 0.118, 0.095), (0.047, 0.038, 0.034)), ((-0.036, 0.118, 0.095), (0.047, 0.038, 0.034)), ((0, 0.085, 0.112), (0.022, 0.030, 0.022))], 'Rubber', '#24262b', voxel=0.008, faces=420, gloss=0.6)
    for s in (-1, 1):
        p.lathe([(0.0, 0.004), (0.028, 0.003), (0.033, -0.004)], 'Glass', '#8fc3d1', c=G(0.036 * s, 0.119, 0.131), rot=(90, 0, -14 * s), seg=14, wave=lambda a, t: 1 + 0.10 * abs(math.cos(a)), caps=False)
        p.ring(G(0.036 * s, 0.119, 0.129), 0.034, 0.0055, 'Plain', '#d8dcd9', rot=(90, 0, -14 * s), seg=16, sides=5)
        p.ball(G(0.030 * s, 0.119, 0.122), 0.011, 'Plain', '#f2f2ea', seg=8, gloss=0.8); p.ball(G(0.030 * s, 0.119, 0.1315), 0.0055, 'Plain', '#16181c', seg=6, gloss=0.9)
    p.ring(G(0, 0.12, 0.0), 0.106, 0.011, 'Rubber', '#24262b', seg=22, sides=5, rot=(6, 0, 0))
    # the snorkel, on the left
    p.tube([G(0.005, 0.022, 0.108), G(-0.06, 0.014, 0.106), G(-0.115, 0.05, 0.055), G(-0.125, 0.14, 0.02), G(-0.118, 0.29, 0.0)], [0.015, 0.014, 0.0145, 0.0145, 0.0145], 'Suit', (1, 0.5, 0.5), seg=8, smooth_path=3, gloss=0.6)
    p.tube([G(-0.1185, 0.27, 0.0), G(-0.117, 0.315, -0.002)], 0.019, 'Plain', '#d8dcd9', seg=8)
    p.ball(G(0.004, 0.022, 0.104), (0.026, 0.014, 0.014), 'Rubber', '#24262b', seg=8)

    # ---- limbs
    p.part = 'UpperArm'
    p.soft([((0, 0, -0.005), (0, 0, UPPER), 0.071, 0.052), ((0, -0.012, 0.13), (0.054, 0.062, 0.085))], 'Suit', suit(lambda x, y, z: edge(0.19 - z)), voxel=0.012, faces=360)
    p.part = 'Forearm'
    p.soft([((0, 0, 0), (0, 0, FORE), 0.053, 0.036), ((0, 0.004, 0.075), (0.053, 0.053, 0.08))], 'Suit', suit(lambda x, y, z: edge(z - 0.10 + 0.6 * abs(x))), voxel=0.011, faces=360)
    p.part = 'Thigh'
    p.soft([((0, 0, 0), (0, 0, THIGH), 0.098, 0.064), ((0, -0.012, 0.12), (0.092, 0.098, 0.13))], 'Suit', suit(lambda x, y, z: edge(x - 0.022)), voxel=0.015, faces=420)
    p.part = 'Shin'
    p.soft([((0, 0, 0), (0, 0, SHIN), 0.064, 0.042), ((0, -0.022, 0.13), (0.054, 0.056, 0.11)), ((0, 0.036, -0.004), (0.045, 0.032, 0.055))], 'Suit', suit(lambda x, y, z: max(edge(z - 0.20 - 0.5 * y), edge(0.055 - z))), voxel=0.013, faces=420)

    # A flipper: from the ankle, +z ahead, +y up.
    p.part = 'Foot'
    p.soft([((0, -0.012, -0.045), (0, -0.045, 0.10), 0.043, 0.036), ((0, 0.015, 0), 0.044)], 'Suit', (1, 0.42, 0.5), voxel=0.012, faces=260, gloss=0.6)
    v, wide = [], [(0.06, 0.045, -0.052), (0.13, 0.058, -0.058), (0.22, 0.085, -0.060), (0.32, 0.112, -0.052), (0.38, 0.118, -0.040)]
    for z, w, y in wide:
        for up in (0.011, -0.011):
            for t in (-1, -0.5, 0, 0.5, 1):
                rib = 0.007 if abs(t) in (1, 0) else 0
                v.append(G(t * w, y + (up + rib if up > 0 else up) * (1 - 0.5 * (z - 0.06) / 0.32), z + (0.018 * (1 - abs(t) * 0.5) if z == 0.38 else 0)))
    f = []
    for i in range(4):
        a, b = i * 10, i * 10 + 10
        for k in range(4):
            f += [(a + k, a + k + 1, b + k + 1, b + k), (a + 5 + k + 1, a + 5 + k, b + 5 + k, b + 5 + k + 1)]
        f += [(a + 5, a, b, b + 5), (a + 4, a + 9, b + 9, b + 4)]
    f += [(40 + k, 40 + k + 1, 45 + k + 1, 45 + k) for k in range(4)]
    bm = bmesh.new()
    vs = [bm.verts.new(q) for q in v]
    for q in f:
        bm.faces.new([vs[i] for i in q])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    p.add(bm, 'Suit', lambda q: (1.0 if abs(q.x) < 0.09 else 0.35, 0.5, 0.5), None, smooth=30, gloss=0.6)
    p.part = 'Body'
    return p


def finger(base, way, down, lengths, curl, r):
    """Three bones, each bent `curl` degrees more than the last. way: where it points; down: where it curls to."""
    out, a, at_ = [], 0.0, Vector(base)
    way, down = Vector(way).normalized(), Vector(down).normalized()
    down = (down - way * down.dot(way)).normalized()
    for i, l in enumerate(lengths):
        a += math.radians(curl[i])
        to = at_ + (way * math.cos(a) + down * math.sin(a)) * l
        out.append((tuple(at_), tuple(to), r * (1 - 0.07 * i), r * (1 - 0.07 * (i + 1))))
        at_ = to
    return out


def hands():
    """The right hand in a washing-up glove: wrist at (0, 0, 0), fingers along +z, palm down, thumb to the left. Three shapes."""
    p = Piece('Hands')
    shapes = {
        # spread of the fingers, how far each joint bends, and the thumb: which way, and how far that bends
        'Open': (9.0, (14, 18, 14), (-0.80, -0.32, 0.62), (8, 14, 10)),
        'Grip': (4.0, (34, 46, 34), (-0.62, -0.74, 0.50), (6, 26, 26)),
        'Fist': (0.5, (76, 92, 62), (-0.42, -0.55, 0.62), (4, 58, 40)),
    }
    for name, (spread, curl, thumb, bent) in shapes.items():
        p.part = 'Hand' + name
        s = [((0, 0, -0.02), (0, 0, 0.03), 0.032, 0.034), ((0.004, 0.002, 0.058), (0.043, 0.021, 0.048)), ((-0.022, -0.008, 0.045), (0.022, 0.018, 0.034)), ((0.0, 0.002, 0.088), (0.043, 0.0165, 0.02))]
        for i, (x, l) in enumerate(((-0.031, 0.90), (-0.0105, 1.0), (0.0105, 0.95), (0.031, 0.76))):
            a = math.radians(spread * (i - 1.5))
            s += finger((x, 0.003 - 0.002 * abs(i - 1.5), 0.096), (math.sin(a), 0, math.cos(a)), (0, -1, 0), (0.044 * l, 0.030 * l, 0.024 * l), curl, 0.0125)
        s += finger((-0.030, -0.006, 0.030), thumb, (0.55, -0.55, 0.45), (0.040, 0.034, 0.028), bent, 0.0145)
        p.soft(s, 'Rubber', lambda v: mix(GLOVE, '#8d4450', 0.25 + 0.7 * rough(v, 0.05, 6)), voxel=0.0052, smooth=4, faces=1500, gloss=0.62)
        # The cuff, turned over.
        p.lathe([(0.0375, 0.0), (0.043, 0.006), (0.050, 0.045), (0.052, 0.05), (0.047, 0.052), (0.040, 0.02)], 'Rubber', GLOVE, c=G(0, 0, -0.005), rot=(-90, 0, 0), seg=20, caps=False, gloss=0.62)
    p.part = 'Body'
    return p


def light(p):
    """Each limb by itself: what stands round it is different in every pose."""
    for part in sorted({k[0] for k in p.bins}):
        one = Piece('one')
        one.bins = {k: b for k, b in p.bins.items() if k[0] == part}
        one.gloss = {k: g for k, g in p.gloss.items() if k[0] == part}
        one.bake(rays=20, reach=0.12, strong=0.8)
    return p


def limb(whole, src, part, at_, z, y, flip=False):
    """Adds one part to a figure. Game axes: where its joint is, which way its +z goes, which way its +y."""
    z = Vector(z).normalized(); y = Vector(y); y = (y - z * y.dot(z)).normalized(); x = y.cross(z)
    r = Matrix((x, y, z)).transposed().to_4x4() @ (kit.scale(-1, 1, 1) if flip else Matrix.Identity(4))
    c = Matrix(((-1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))  # game to Blender
    one = Piece('one')
    one.bins = {k: b for k, b in src.bins.items() if k[0] == part}
    one.gloss = {k: g for k, g in src.gloss.items() if k[0] == part}
    whole.merge(one, c @ Matrix.Translation(at_) @ r @ c.inverted(), part='All')


def pose(p, h):
    """Put together, for a picture. Returns one model."""
    whole = Piece('Posed')
    put = lambda *a: limb(whole, *a)
    hip = 0.93
    put(p, 'Torso', (0, hip, 0), (0, 0, 1), (0, 1, 0)); put(p, 'Head', (0, hip + 0.555, 0.005), (0, 0, 1), (0, 1, 0))
    for s in (-1, 1):
        a = Vector((0.215 * s, hip + 0.43, 0))
        up = Vector((0.25 * s, -0.8, 0.55 if s > 0 else 0.1)).normalized(); fo = Vector((-0.1 * s, 0.1 if s > 0 else -0.7, 1 if s > 0 else 0.5)).normalized()
        put(p, 'UpperArm', a, up, (0, 0, -1), s < 0); b = a + up * UPPER
        put(p, 'Forearm', b, fo, (0, 0.3, -1) if s < 0 else (0, 1, 0), s < 0); c = b + fo * FORE
        put(h, 'HandGrip' if s > 0 else 'HandFist', c, fo, (0, 1, 0.2), s < 0)
        q = Vector((0.095 * s, hip - 0.02, 0)); t = Vector((0.06 * s, -1, 0.12 if s > 0 else -0.10)).normalized(); k = q + t * THIGH; u = Vector((0.02 * s, -1, -0.2)).normalized()
        put(p, 'Thigh', q, t, (0, 0, 1), s < 0); put(p, 'Shin', k, u, (0, 0, 1), s < 0); put(p, 'Foot', k + u * SHIN, (0.2 * s, 0, 1), (0, 1, 0), s < 0)
    return whole


def look(*_):
    p, h = light(body()), light(hands())
    for part in sorted({k[0] for q in (p, h) for k in q.bins}):
        print(part, sum(len(f) - 2 for q in (p, h) for k, b in q.bins.items() if k[0] == part for f in b['f']))
    whole = pose(p, h)
    obs = whole.objects(show=True)[1]
    kit.picture(os.path.join(WORK, 'diver.png'), obs, size=(900, 1200), view=(0.45, -1, 0.12), samples=24, far=3.4, lens=60, world=0.9)
    for o in obs:
        bpy.data.objects.remove(o)
    all_, i = [], 0
    for part in ('HandOpen', 'HandGrip', 'HandFist'):
        one = Piece(part); one.bins = {k: b for k, b in h.bins.items() if k[0] == part}; one.gloss = {k: g for k, g in h.gloss.items() if k[0] == part}
        for turned in (0, 180):
            root, made = one.objects(show=True)
            root.location = (i % 3 * 0.2 if turned == 0 else i % 3 * 0.2, 0 if turned == 0 else 0, 0.16 if turned == 0 else 0)
            root.rotation_euler = (math.radians(60), math.radians(turned), 0)
            all_ += made
        i += 1
    bpy.context.view_layer.update()
    kit.picture(os.path.join(WORK, 'hands.png'), all_, size=(1200, 900), view=(0.1, -1, 0.3), samples=24, far=1.0, lens=60, world=0.9)
