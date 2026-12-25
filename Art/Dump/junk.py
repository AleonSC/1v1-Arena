"""The loose rubbish: one model for each Kind in Sim/Junk.cs, some in two or three versions. They have to fit the balls that the
rules know them by, so mind the sizes there. Blender's axes: the rules' (x, y, z) is (-x, -z, y) here."""
from base import *

rnd = np.random.RandomState(5)


def jitter(k):
    return float(rnd.uniform(-k, k))


def curve(sag=0.075, n=9, half=0.165):
    """The way through the middle of a banana, lying on its back like a smile."""
    return [(half * t, 0, 0.045 - sag * (1 - t * t)) for t in np.linspace(-1, 1, n)]


def banana():
    p = Piece('Banana')
    pts = curve()
    rad = [0.020, 0.036, 0.047, 0.053, 0.055, 0.053, 0.047, 0.036, 0.017]

    def paint(v):
        q = v.x / 0.165
        c = mix(BANANA, '#ffe766', max(0, -v.z * 6 - 0.1))
        c = mix(c, '#8fae2e', max(0, (abs(q) - 0.78) * 2.2))
        return mix(c, BANANA_DARK, 1.0 if rough(v, 0.045, 3) > 0.42 and abs(q) < 0.85 else 0.0)
    bm = bmesh.new()
    seg, rings = 7, []
    sp, sr = kit.spline([Vector(q) for q in pts], rad, 2)
    for i, c in enumerate(sp):
        d = (sp[min(i + 1, len(sp) - 1)] - sp[max(i - 1, 0)]).normalized()
        up = Vector((0, 1, 0)).cross(d) * -1
        rings.append([bm.verts.new(c + (Vector((0, 1, 0)) * math.cos(a) + up * math.sin(a)) * sr[i] * (1.0 + 0.05 * math.cos(a * 5))) for a in (j * 2 * math.pi / 10 for j in range(10))])
    for a, b in zip(rings, rings[1:]):
        for j in range(10):
            bm.faces.new((a[j], a[(j + 1) % 10], b[(j + 1) % 10], b[j]))
    bm.faces.new(rings[0]); bm.faces.new(list(reversed(rings[-1])))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    p.add(bm, 'Food', paint, None, smooth=50, gloss=0.55)
    p.tube([(-0.158, 0, 0.040), (-0.185, 0, 0.062), (-0.203, 0, 0.082)], [0.019, 0.013, 0.015], 'Food', lambda v: mix('#a3a53a', BANANA_DARK, (abs(v.x) - 0.17) * 30), seg=6)
    p.ball((0.172, 0, 0.053), (0.013, 0.013, 0.012), 'Food', '#3b2a12', seg=6)
    return [p.bake(reach=0.15, strong=0.5)]


def corn():
    p = Piece('Corn')

    def lump(a, t):
        return 1 + 0.07 * math.cos(a * 9) * (0.6 + 0.4 * math.cos(t * 60))
    prof = [(0.012, -0.19), (0.030, -0.165), (0.042, -0.12), (0.049, -0.05), (0.050, 0.02), (0.046, 0.08), (0.034, 0.14), (0.014, 0.18), (0.0, 0.188)]
    fine = []
    for (r0, z0), (r1, z1) in zip(prof, prof[1:]):
        for k in range(2):
            fine.append((r0 + (r1 - r0) * k / 2, z0 + (z1 - z0) * k / 2))
    fine.append(prof[-1])
    p.lathe(fine, 'Food', lambda v: mix('#a58a3c', '#4e4327', 0.45 + 0.9 * rough(v, 0.06, 8)), rot=(0, 90, 0), seg=18, wave=lump, smooth=70, gloss=0.2)
    for a, l in ((20, 0.24), (140, 0.2), (255, 0.26)):
        m = turn_x(a)
        pts = [(-0.19, 0, 0.02), (-0.13, 0, 0.055), (-0.04, 0, 0.066), (l - 0.17, 0, 0.09)]
        wide = [0.018, 0.05, 0.045, 0.006]
        v = []
        for (x, _, z), w in zip(pts, wide):
            v += [(x, -w, z - w * 0.5), (x, 0, z + 0.004), (x, w, z - w * 0.5)]
        f = [(i * 3 + k, i * 3 + k + 1, i * 3 + k + 4, i * 3 + k + 3) for i in range(3) for k in range(2)]
        for flip in (0, 1):
            p.mesh(v, [q if flip else tuple(reversed(q)) for q in f], 'Food', lambda q: mix('#7d8252', '#6a5a38', 0.5 + rough(q, 0.08, 4)), m=m, gloss=0.15)
    p.place = Matrix.Identity(4)
    return [p.bake(reach=0.15, strong=0.7)]


def turn_x(a):
    return kit.turn(a, 0, 0)


def peel():
    p = Piece('Peel')
    for i in range(4):
        a = i * 90 + 45 + jitter(10)
        m = kit.turn(0, 0, a - 45)
        pts = [(0.0, 0.055, 0.016), (0.04, 0.05, 0.028), (0.085, 0.012, 0.036), (0.13, -0.022, 0.028), (0.165, -0.018 + jitter(0.01), 0.006)]
        out, inn = [], []
        for x, z, w in pts:
            out += [(x, -w, z - w * 0.35), (x, 0, z + 0.006), (x, w, z - w * 0.35)]
            inn += [(x, -w, z - w * 0.35 - 0.004), (x, 0, z - 0.003), (x, w, z - w * 0.35 - 0.004)]
        f = [(k * 3 + j, k * 3 + 3 + j, k * 3 + 4 + j, k * 3 + 1 + j) for k in range(4) for j in range(2)]
        p.mesh(out, f, 'Food', lambda v: mix(BANANA, BANANA_DARK, 0.15 + (0.8 if rough(v, 0.05, 9) > 0.25 else 0)), m=m, smooth=70)
        p.mesh(inn, [tuple(reversed(q)) for q in f], 'Food', '#efe2b0', m=m, smooth=70, gloss=0.1)
    p.tube([(0, 0, 0.055), (0.004, 0.004, 0.08), (0.015, 0.006, 0.1)], [0.016, 0.012, 0.014], 'Food', BANANA_DARK, seg=6)
    return [p.bake(reach=0.15, strong=0.6)]


def bag(name, size, col, faces, seed, tie):
    """A full rubbish bag: lumps under tight plastic, gathered at the top."""
    r = np.random.RandomState(seed)
    p = Piece(name)
    lumps = [((0, 0, -0.03 * size), (0.245 * size, 0.24 * size, 0.215 * size))]
    for i in range(9):
        a = i * 0.7 + r.uniform(-0.2, 0.2)
        lumps.append(((math.cos(a) * 0.15 * size, math.sin(a) * 0.15 * size, r.uniform(-0.12, 0.03) * size), r.uniform(0.09, 0.125) * size))
    lumps.append(((0, 0, 0.12 * size), (0.13 * size, 0.13 * size, 0.12 * size)))
    me = kit.melt(lumps, 0.022 * size, 4, None)
    bm = bmesh.new(); bm.from_mesh(me); bpy.data.meshes.remove(me)
    for v in bm.verts:
        v.co += v.normal * (0.012 * size) * rough(v.co, 0.09 * size, seed, 2)
        q = v.co.z / size
        if q > 0.10:  # pulled together towards the knot
            k = min(1, (q - 0.10) / 0.13)
            a = math.atan2(v.co.y, v.co.x)
            v.co.x *= 1 - 0.45 * k; v.co.y *= 1 - 0.45 * k
            v.co += Vector((math.cos(a), math.sin(a), 0)) * 0.016 * size * k * math.cos(a * 8)
    me = bpy.data.meshes.new('b'); bm.to_mesh(me); bm.free()
    ob = kit.temp(me)
    d = ob.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, faces / max(1, len(me.polygons) * 2))
    me = kit.evaluated(ob)
    p.add_mesh(me, 'Bag', col, smooth=80)
    p.lathe([(0.03 * size, 0.21 * size), (0.022 * size, 0.225 * size), (0.028 * size, 0.24 * size), (0.075 * size, 0.30 * size), (0.09 * size, 0.33 * size)], 'Bag', col, seg=12, wave=lambda a, t: 1 + 0.25 * t * math.cos(a * 4 + 1), caps=True)
    p.ring((0, 0, 0.225 * size), 0.026 * size, 0.008 * size, 'Plain', tie, seg=10, sides=5)
    return p.bake(reach=0.25, strong=0.8)


def box():
    out = []
    for n, (side, end, col) in enumerate((('boxFish', 'boxPlain', CARD), ('boxUp', 'boxPlain', '#9c7d59'))):
        p = Piece('Box' + ('' if n == 0 else str(n + 1)))
        x, y, z = 0.245, 0.195, 0.175
        p.box((0, 0, 0), (x * 2, y * 2, z * 2), 'Card', col, bevel=0.012, seg=1, cuts=0)
        e = 0.0015
        p.sheet([(-x + .014, -y - e, -z + .014), (x - .014, -y - e, -z + .014), (x - .014, -y - e, z - .014), (-x + .014, -y - e, z - .014)], side)
        p.sheet([(x - .014, y + e, -z + .014), (-x + .014, y + e, -z + .014), (-x + .014, y + e, z - .014), (x - .014, y + e, z - .014)], side)
        p.sheet([(-x + .014, -y + .014, z + e), (x - .014, -y + .014, z + e), (x - .014, y - .014, z + e), (-x + .014, y - .014, z + e)], end)
        for s in (-1, 1):  # flaps that came open
            a = 38 if s < 0 else 12
            p.box((0, s * (y + 0.055 * math.cos(math.radians(a))), z + 0.055 * math.sin(math.radians(a))), (x * 1.9, 0.12, 0.006), 'Card', kit.shade(col, 0.92), rot=(a * s, 0, jitter(3)))
        p.tint_uneven(0.10)
        out.append(p.bake(reach=0.3, strong=0.7))
    return out


def uneven(self, k):
    """No two spots quite the same: dirt and dents, in the colour."""
    for (part, mat), b in self.bins.items():
        i = 0
        for f in b['f']:
            for j in f:
                c = b['c'][i]
                q = 1 + k * rough(b['v'][j], 0.18, 21)
                b['c'][i] = (c[0] * q, c[1] * q, c[2] * q, c[3])
                i += 1


Piece.tint_uneven = uneven


def pizza():
    p = Piece('Pizza')
    h = 0.198
    p.box((0, 0, -0.008), (h * 2, h * 2, 0.045), 'Card', CREAM, bevel=0.006, seg=1)
    p.box((0, 0.006, 0.024), (h * 2 - 0.004, h * 2, 0.007), 'Card', CREAM, rot=(3, 0, 0))
    m = kit.turn(3, 0, 0)
    c = [m @ Vector(q) + Vector((0, 0.006, 0.024)) for q in ((-h + .01, -h + .01, 0.0045), (h - .01, -h + .01, 0.0045), (h - .01, h - .01, 0.0045), (-h + .01, h - .01, 0.0045))]
    p.sheet(c, 'pizza')
    p.box((0.05, -h - 0.02, -0.004), (0.13, 0.07, 0.012), 'Food', '#c78f3e', bevel=0.004, seg=1, rot=(12, 0, 20))  # somebody's crust
    return [p.bake(reach=0.2, strong=0.6)]


def can():
    out = []
    for n, name in enumerate(('canBeans', 'canTomato', 'canCat')):
        p = Piece('Can' + ('' if n == 0 else str(n + 1)))
        r = 0.05
        dent = lambda a, t: 1 - 0.10 * max(0, math.cos(a - 0.6)) ** 6 * math.sin(t * math.pi)
        p.lathe([(r * 0.93, -0.083), (r, -0.078), (r, -0.066), (r * 0.97, -0.063)], 'Metal', STEEL, seg=14, caps=True)
        u0, v0, u1, v1 = spot(name)
        verts, uvs, faces, seg = [], [], [], 14
        for i in range(seg + 1):
            a = i / seg * 2 * math.pi
            for k, z in enumerate((-0.063, 0.0, 0.063)):
                q = r * 0.97 * dent(a, k / 2)
                verts.append((math.cos(a) * q, math.sin(a) * q, z)); uvs.append((u0 + (u1 - u0) * i / seg, v0 + (v1 - v0) * k / 2))
        for i in range(seg):
            for k in range(2):
                j = i * 3 + k
                faces.append((j, j + 3, j + 4, j + 1))
        p.mesh(verts, faces, 'Print', '#ffffff', smooth=70, uvs=uvs, gloss=0.35)
        p.lathe([(r * 0.97, 0.063), (r, 0.066), (r, 0.08), (r * 0.9, 0.082), (r * 0.88, 0.05), (r * 0.5, 0.044), (0, 0.044)], 'Metal', STEEL, seg=14, caps=False)
        if n != 1:
            p.cyl((0.03, 0, 0.115), r * 0.86, 0.003, 'Metal', '#b7bfc2', seg=12, rot=(0, 65, 0))  # the lid, still hanging on
        out.append(p.bake(reach=0.12, strong=0.8))
    return out


def bottle():
    out = []
    for n, (label, glass) in enumerate((('bottleBeer', '#4a6b3a'), ('bottlePop', '#7c5a34'))):
        p = Piece('Bottle' + ('' if n == 0 else '2'))
        p.lathe([(0.030, -0.146), (0.044, -0.142), (0.046, -0.13), (0.046, 0.005), (0.040, 0.04), (0.024, 0.075), (0.0165, 0.10), (0.016, 0.145), (0.020, 0.148), (0.020, 0.162), (0.012, 0.163), (0.011, 0.14)], 'Glass', glass, seg=14, smooth=50)
        p.wrap(0.0468, -0.10, -0.015, label, seg=14)
        out.append(p.bake(reach=0.1, strong=0.4))
    return out


def jug():
    out = []
    for n, (label, col, cap) in enumerate((('jugBleach', '#d6d9da', '#2f5d8a'), ('jugSoap', '#8fa889', '#c8bfa8'))):
        p = Piece('Jug' + ('' if n == 0 else '2'))
        squash = kit.scale(1, 0.62, 1)
        p.lathe([(0.085, -0.145), (0.105, -0.138), (0.108, -0.12), (0.104, 0.0), (0.098, 0.05), (0.06, 0.095), (0.032, 0.115), (0.03, 0.13)], 'Plain', col, seg=16, smooth=60, gloss=0.55)
        for k in list(p.bins.values()):
            k['v'] = [tuple(squash @ Vector(v)) for v in k['v']]
        p.cyl((0, 0, 0.148), 0.031, 0.042, 'Plain', cap, seg=12, bevel=0.003)
        p.tube([(0.035, 0, 0.105), (0.095, 0, 0.115), (0.118, 0, 0.07), (0.104, 0, 0.0)], 0.013, 'Plain', col, seg=6, smooth_path=2)
        f = -0.0655
        p.sheet([(-0.055, f - 0.004, -0.115), (0.055, f - 0.004, -0.115), (0.055, f + 0.002, 0.02), (-0.055, f + 0.002, 0.02)], label)
        out.append(p.bake(reach=0.12, strong=0.6))
    return out


def tyre():
    p = Piece('Tyre')
    prof = [(0.185, -0.055), (0.20, -0.078), (0.25, -0.088), (0.295, -0.078), (0.318, -0.055), (0.324, 0.0), (0.318, 0.055), (0.295, 0.078), (0.25, 0.088), (0.20, 0.078), (0.185, 0.055), (0.21, 0.03), (0.22, 0), (0.21, -0.03), (0.185, -0.055)]
    p.lathe(prof, 'Rubber', '#2b2c2f', seg=26, caps=False, smooth=50)
    for i in range(26):  # tread
        a = i * 360 / 26
        for s in (-1, 1):
            p.box((math.cos(math.radians(a)) * 0.321, math.sin(math.radians(a)) * 0.321, s * 0.034), (0.016, 0.052, 0.04), 'Rubber', '#36373a', rot=(20 * s, 0, a))
    p.ring((0, 0, 0.0885), 0.262, 0.004, 'Rubber', '#8f8d86', seg=26, sides=4)
    return [p.bake(reach=0.2, strong=0.8)]


def bucket():
    p = Piece('Bucket')
    col = '#8d5a50'
    p.lathe([(0.098, -0.155), (0.104, -0.15), (0.128, 0.115), (0.137, 0.12), (0.137, 0.138), (0.124, 0.138), (0.120, 0.11), (0.097, -0.135), (0, -0.135)], 'Plain', lambda v: mix(col, '#5a4a40', 0.35 + 0.8 * rough(v, 0.12, 5)), seg=18, caps=True, smooth=50)
    p.ring((0, 0, 0.045), 0.124, 0.005, 'Plain', col, seg=18, sides=5)
    p.tube([(0.135, 0, 0.12), (0.12, -0.10, 0.10), (0.0, -0.165, 0.085), (-0.12, -0.10, 0.10), (-0.135, 0, 0.12)], 0.006, 'Metal', IRON, seg=5, smooth_path=3)
    p.ball((0.02, 0.01, -0.12), (0.085, 0.085, 0.02), 'Dirt', '#4e4a35', seg=10)
    return [p.bake(reach=0.25, strong=0.85)]


def boot():
    p = Piece('Boot')
    col = '#5a4030'
    p.soft([((0, -0.10, 0.125), (0.052, 0.045, 0.058)), ((0, -0.095, 0.05), (0.05, 0.05, 0.09)), ((0, -0.085, -0.055), (0.05, 0.062, 0.062)), ((0, -0.05, -0.05), (0, 0.13, -0.052), 0.056, 0.062)], 'Rubber', lambda v: mix(col, '#7b6a55', 0.3 + 0.8 * rough(v, 0.1, 3)), voxel=0.012, faces=420, gloss=0.35)
    p.slab([(-0.05, -0.17), (-0.03, -0.192), (0.03, -0.192), (0.05, -0.17), (0.054, -0.09), (0.042, 0.0), (0.05, 0.08), (0.04, 0.115), (-0.04, 0.115), (-0.05, 0.08), (-0.042, 0.0), (-0.054, -0.09)], 0.026, 'Rubber', BLACK, m=kit.move(0, 0, -0.156))
    p.box((0, 0.062, -0.158), (0.09, 0.09, 0.03), 'Rubber', BLACK)
    p.lathe([(0.064, 0.155), (0.068, 0.17), (0.068, 0.19), (0.054, 0.19), (0.05, 0.12), (0, 0.10)], 'Rubber', '#3a2a20', c=(0, 0.052, 0), seg=14, caps=False)
    for i in range(4):
        p.tube([(-0.03, -0.012 + i * 0.012 - 0.016 * i, -0.035 + i * 0.036), (0.03, -0.012 + i * 0.012 - 0.016 * i, -0.02 + i * 0.036)], 0.005, 'Cloth', CREAM, seg=4)
    return [p.bake(reach=0.2, strong=0.85)]


def teddy():
    p = Piece('Teddy')
    col = lambda v: mix('#8f6b46', '#6b5138', 0.35 + 0.8 * rough(v, 0.07, 2))
    p.soft([((0, -0.05, 0), (0.105, 0.115, 0.095)), ((0, 0.125, 0.01), (0.092, 0.085, 0.082)), ((0.068, 0.195, 0), 0.033), ((-0.068, 0.195, 0), 0.033),
            ((0.06, -0.12, 0.03), (0.095, -0.135, 0.10), 0.045, 0.047), ((-0.06, -0.12, 0.03), (-0.095, -0.135, 0.10), 0.045, 0.047),
            ((0.08, 0.03, 0.01), (0.145, -0.02, 0.05), 0.038, 0.04), ((-0.08, 0.03, 0.01), (-0.145, -0.02, 0.05), 0.038, 0.04)], 'Cloth', col, voxel=0.013, faces=700)
    f = lambda x, y, z: G(x, y, z)
    p.ball(f(0, 0.108, 0.083), (0.036, 0.024, 0.028), 'Cloth', '#c4a57c', seg=10)
    p.ball(f(0, 0.122, 0.107), (0.012, 0.008, 0.009), 'Plain', BLACK, seg=6)
    p.ball(f(-0.034, 0.148, 0.079), 0.011, 'Glass', '#141414', seg=8)  # the other eye is gone: a cross of thread
    for s in (-1, 1):
        a, b = f(0.034 - 0.012, 0.148 - 0.012 * s, 0.088), f(0.034 + 0.012, 0.148 + 0.012 * s, 0.084)
        p.tube([a, b], 0.0028, 'Cloth', BLACK, seg=4)
    p.ball(f(0, -0.05, 0.07), (0.066, 0.03, 0.075), 'Cloth', '#a98a62', seg=12)
    p.ball(f(0.1, -0.06, 0.055), (0.02, 0.03, 0.03), 'Cloth', '#ddd6c4', seg=6)  # stuffing
    return [p.bake(reach=0.15, strong=0.9)]


def toaster():
    p = Piece('Toaster')
    p.box((0, 0, 0.0), (0.305, 0.175, 0.19), 'Metal', '#a9b0b2', bevel=0.032, seg=3)
    p.box((0, 0, -0.09), (0.31, 0.18, 0.026), 'Plain', BLACK, bevel=0.008, seg=1)
    for s in (-1, 1):
        p.box((0, s * 0.036, 0.094), (0.21, 0.026, 0.006), 'Plain', '#17181a')
    p.box((0.01, -0.036, 0.108), (0.13, 0.017, 0.11), 'Food', '#5b3d20', bevel=0.007, seg=1, rot=(0, 7, 0))  # burnt toast
    p.box((-0.158, 0, 0.03), (0.026, 0.045, 0.02), 'Plain', BLACK, bevel=0.005, seg=1)
    p.cyl((-0.154, 0.0, -0.045), 0.017, 0.02, 'Plain', '#b04a3c', seg=10, rot=(0, 90, 0))
    p.tube([(0.15, 0.04, -0.08), (0.19, 0.06, -0.085), (0.18, 0.0, -0.09), (0.21, -0.05, -0.09)], 0.005, 'Rubber', BLACK, seg=4, smooth_path=3)
    p.tint_uneven(0.12)
    return [p.bake(reach=0.2, strong=0.75)]


def tv():
    p = Piece('Tv')
    p.box((0, -0.045, 0), (0.50, 0.30, 0.40), 'Wood', '#6a4d38', bevel=0.022, seg=2)
    p.box((0, 0.145, -0.01), (0.34, 0.12, 0.27), 'Plain', '#2c2b2a', bevel=0.03, seg=1)
    p.box((-0.045, -0.193, 0.0), (0.37, 0.012, 0.335), 'Plain', '#cbc3b0', bevel=0.005, seg=1)
    x0, x1, z0, z1, y = -0.045 - 0.16, -0.045 + 0.16, -0.14, 0.14, -0.2005
    v, uv, n = [], [], 5
    a, b, c, d = spot('screen')
    for j in range(n):
        for i in range(n):
            s, t = i / (n - 1), j / (n - 1)
            v.append((x0 + (x1 - x0) * s, y - 0.026 * (1 - (2 * s - 1) ** 2) * (1 - (2 * t - 1) ** 2) ** 1.0, z0 + (z1 - z0) * t)); uv.append((a + (c - a) * s, b + (d - b) * t))
    p.mesh(v, [(j * n + i, j * n + i + 1, j * n + n + i + 1, j * n + n + i) for j in range(n - 1) for i in range(n - 1)], 'Print', '#ffffff', smooth=80, uvs=uv, gloss=0.95)
    for i in range(2):
        p.cyl((0.195, -0.20, 0.12 - i * 0.075), 0.024, 0.026, 'Plain', '#cbc3b0', seg=10, rot=(90, 0, 0), bevel=0.004)
    for i in range(5):
        p.box((0.195, -0.196, -0.03 - i * 0.022), (0.07, 0.006, 0.008), 'Plain', '#241c16')
    for s in (-1, 1):
        p.tube([(0, 0.02, 0.2), (s * 0.13, 0.05 + 0.03 * s, 0.38 - 0.05 * s)], 0.0045, 'Metal', STEEL, seg=4)
    p.tint_uneven(0.12)
    return [p.bake(reach=0.3, strong=0.7)]


def duck():
    p = Piece('Duck')
    col = '#c9a94e'  # sun-bleached, not to be taken for a banana
    p.soft([((0, -0.03, -0.005), (0.08, 0.058, 0.092)), ((0, 0.06, 0.045), 0.052), ((0, 0.005, 0.03), 0.05), ((0, 0.01, -0.09), (0.03, 0.02, 0.03)), ((0.07, -0.02, -0.01), (0.022, 0.03, 0.05)), ((-0.07, -0.02, -0.01), (0.022, 0.03, 0.05))], 'Plain', col, voxel=0.010, faces=420, gloss=0.6)
    p.ball(G(0, 0.052, 0.098), (0.026, 0.024, 0.009), 'Plain', '#b5603a', seg=8)
    for s in (-1, 1):
        p.ball(G(0.028 * s, 0.076, 0.084), 0.009, 'Plain', BLACK, seg=6)
    return [p.bake(reach=0.12, strong=0.6)]


def milk():
    p = Piece('Milk')
    h, z0, z1 = 0.049, -0.125, 0.065
    u0, v0, u1, v1 = spot('milk')
    ring = [(-h, -h), (h, -h), (h, h), (-h, h)]
    for i in range(4):
        (xa, ya), (xb, yb) = ring[i], ring[(i + 1) % 4]
        a, b = u0 + (u1 - u0) * i / 4, u0 + (u1 - u0) * (i + 1) / 4
        p.quad([(xa, ya, z0), (xb, yb, z0), (xb, yb, z1), (xa, ya, z1)], 'Print', '#ffffff', uv=(a, v0, b, v1))
    p.quad([(-h, h, z0), (h, h, z0), (h, -h, z0), (-h, -h, z0)], 'Card', WHITE)
    top = 0.108
    p.quad([(-h, -h, z1), (h, -h, z1), (h, 0, top), (-h, 0, top)], 'Card', '#5d7ba3'); p.quad([(h, h, z1), (-h, h, z1), (-h, 0, top), (h, 0, top)], 'Card', '#5d7ba3')
    for s in (-1, 1):
        t = [(s * h, -h * s, z1), (s * h, h * s, z1), (s * h * 0.55, 0, top - 0.004)]
        p.mesh(t, [(0, 1, 2)], 'Card', WHITE)
        p.mesh([(s * h, -h * s, z1), (s * h * 0.55, 0, top - 0.004), (s * h, 0, top)], [(0, 1, 2)], 'Card', '#5d7ba3'); p.mesh([(s * h * 0.55, 0, top - 0.004), (s * h, h * s, z1), (s * h, 0, top)], [(0, 1, 2)], 'Card', '#5d7ba3')
    p.box((0, 0, top + 0.010), (h * 2, 0.007, 0.026), 'Card', WHITE)
    return [p.bake(reach=0.1, strong=0.5)]


def cup():
    out = []
    for n, name in enumerate(('cupCoffee', 'cupSoda')):
        p = Piece('Cup' + ('' if n == 0 else '2'))
        p.lathe([(0.030, -0.070), (0.031, -0.066)], 'Card', CREAM, seg=14)
        p.wrap(0.0305, -0.068, 0.062, name, r2=0.044, seg=14)
        if n == 0:
            p.lathe([(0.044, 0.060), (0.0475, 0.062), (0.0475, 0.070), (0.043, 0.074), (0.040, 0.070), (0, 0.070)], 'Plain', '#4a4038', seg=14, caps=False)
        else:
            p.lathe([(0.044, 0.060), (0.046, 0.064), (0.042, 0.064), (0.036, 0.0), (0, 0.0)], 'Card', CREAM, seg=14, caps=False)
            p.tube([(0.0, 0.01, 0.0), (0.02, 0.02, 0.11), (0.05, 0.02, 0.135)], 0.005, 'Plain', '#b8443a', seg=5)
        out.append(p.bake(reach=0.1, strong=0.7))
    return out


def fish():
    p = Piece('Fish')
    bone = '#cfc7ae'
    head = lambda v: mix('#7f8f90', bone, 0.15 + 0.4 * rough(v, 0.04, 2))
    # The rules have its head at +x, which is -x here.
    p.soft([((0.145, 0, 0), (0.045, 0.045, 0.022)), ((0.175, -0.006, 0), (0.025, 0.026, 0.016)), ((0.115, 0.004, 0), (0.022, 0.05, 0.02))], 'Food', head, voxel=0.007, faces=260)
    for s in (-1, 1):
        p.ball((-0.158, 0.021 * s, 0.014), (0.012, 0.004, 0.012), 'Plain', '#e8e6da', seg=8); p.ball((-0.158, 0.0245 * s, 0.014), (0.005, 0.003, 0.005), 'Plain', BLACK, seg=6)
    p.tube([(-0.11, 0, 0), (0.0, 0, 0.006), (0.15, 0, 0)], [0.009, 0.007, 0.005], 'Food', bone, seg=6)
    for i in range(7):
        x, l = -0.085 + i * 0.03, 0.052 - 0.005 * i
        for s in (-1, 1):
            p.tube([(x, 0, 0.004), (x + 0.014, 0, l * s * 0.7), (x + 0.03, 0, l * s)], [0.0045, 0.004, 0.0015], 'Food', bone, seg=4)
    v = [(0.145, 0.004, 0), (0.205, 0.003, 0.058), (0.182, 0.002, 0), (0.205, 0.003, -0.058)]
    p.mesh(v, [(0, 1, 2), (0, 2, 3)], 'Food', '#7f8f90'); p.mesh([(a, -b, c) for a, b, c in v], [(2, 1, 0), (3, 2, 0)], 'Food', '#7f8f90')
    return [p.bake(reach=0.1, strong=0.6)]


def cone():
    p = Piece('Cone')
    col, band = '#b5613b', '#d8d3c6'
    p.box((0, 0, -0.19), (0.31, 0.31, 0.03), 'Rubber', '#8a4a30', bevel=0.012, seg=1)
    r = lambda z: 0.112 + (0.024 - 0.112) * (z + 0.175) / 0.385
    cuts = [-0.175, -0.07, 0.0, 0.06, 0.11, 0.21]
    for i, (a, b) in enumerate(zip(cuts, cuts[1:])):
        p.lathe([(r(a), a), (r(b), b)], 'Plain', band if i in (1, 3) else col, seg=16, caps=False)
    p.lathe([(0.024, 0.21), (0.014, 0.21), (0.012, 0.15)], 'Plain', '#5e3323', seg=16, caps=False)
    p.tint_uneven(0.16)
    return [p.bake(reach=0.2, strong=0.7)]


def pan():
    p = Piece('Pan')
    p.lathe([(0.095, -0.03), (0.10, -0.028), (0.135, 0.022), (0.14, 0.026), (0.134, 0.028), (0.098, -0.018), (0, -0.018)], 'Metal', lambda v: mix('#33363a', RUST, max(0, 0.2 + rough(v, 0.08, 7))), c=(-0.02, 0, 0), seg=20, caps=True, gloss=0.4)
    p.tube([(0.105, 0, 0.018), (0.16, 0, 0.026), (0.30, 0, 0.032)], [0.011, 0.012, 0.015], 'Plain', '#241f1c', seg=6, flat=0.6)
    p.ball((-0.03, 0.01, -0.016), (0.05, 0.042, 0.006), 'Food', '#d9d5c4', seg=10); p.ball((-0.022, 0.012, -0.010), (0.018, 0.018, 0.010), 'Food', '#b98a3c', seg=8)  # an egg, once
    return [p.bake(reach=0.15, strong=0.7)]


def paper():
    p = Piece('Paper')
    # Rolled up, with a loose edge.
    u0, v0, u1, v1 = spot('news')
    n, half, turns = 22, 0.135, 1.6
    verts, uvs, faces = [], [], []
    for i in range(n + 1):
        t = i / n
        a, r = t * turns * 2 * math.pi, 0.030 + 0.014 * t + (0.022 * max(0, t - 0.86) / 0.14)
        for s in (-1, 1):
            verts.append((s * half, math.cos(a) * r, math.sin(a) * r)); uvs.append((u0 + (u1 - u0) * (s + 1) / 2, v0 + (v1 - v0) * (1 - t)))
    out = [(i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2) for i in range(n)]
    p.mesh(verts, out, 'Print', '#ffffff', smooth=70, uvs=uvs, gloss=0.05)
    p.mesh(verts, [tuple(reversed(f)) for f in out], 'Print', '#cfcabb', smooth=70, uvs=uvs, gloss=0.05)
    p.ring((0.02, 0, 0), 0.0465, 0.003, 'Rubber', '#8c4038', seg=14, sides=4, rot=(0, 90, 0))
    return [p.bake(reach=0.1, strong=0.8)]


def crate():
    p = Piece('Crate')
    x, y, z = 0.24, 0.19, 0.17
    w = lambda: kit.shade(WOOD, 1 + jitter(0.14))
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.box((sx * (x - 0.018), sy * (y - 0.018), 0), (0.036, 0.036, z * 2), 'Wood', w())
    for k in range(3):
        h = -z + 0.052 + k * 0.118
        for s in (-1, 1):
            p.box((jitter(0.004), s * (y - 0.004), h), (x * 2, 0.014, 0.092), 'Wood', w(), rot=(0, jitter(1.5), 0))
            p.box((s * (x - 0.004), 0, h), (0.014, y * 2 - 0.02, 0.092), 'Wood', w(), rot=(jitter(1.5), 0, 0))
    for k in range(3):
        p.box((0, -0.125 + k * 0.125, -z + 0.012), (x * 2 - 0.03, 0.10, 0.012), 'Wood', w())
    for s in (-1, 1):
        f, h = s * (y + 0.0035), -z + 0.17
        p.sheet([(0.19 * s, f, h - 0.04), (-0.19 * s, f, h - 0.04), (-0.19 * s, f, h + 0.04), (0.19 * s, f, h + 0.04)], 'crate')
    for i in range(9):  # straw
        a = jitter(3.1)
        c = Vector((jitter(0.13), jitter(0.1), -z + 0.03))
        p.tube([c, c + Vector((math.cos(a) * 0.08, math.sin(a) * 0.08, 0.05 + jitter(0.03)))], 0.004, 'Wood', '#a8935a', seg=3)
    return [p.bake(reach=0.35, strong=0.9)]


def toilet():
    p = Piece('Toilet')
    w = lambda v: mix('#c9ccc6', '#7d7460', max(0, 0.1 + 0.9 * rough(v, 0.16, 6)))
    squash = lambda a, t: 1 + 0.16 * max(0, -math.sin(a))
    p.lathe([(0.11, -0.30), (0.125, -0.295), (0.12, -0.26), (0.085, -0.18), (0.09, -0.12), (0.16, 0.02), (0.19, 0.085), (0.196, 0.105), (0.19, 0.12), (0.15, 0.12), (0.135, 0.09), (0.11, 0.0), (0.05, -0.05), (0, -0.05)], 'Plain', w, c=(0, -0.055, 0), seg=20, wave=squash, smooth=60, gloss=0.85)
    p.ring((0, -0.075, 0.128), 0.165, 0.021, 'Wood', '#6f5238', seg=20, sides=6, arc=285, rot=(0, 0, 110))
    p.box((0, 0.195, 0.165), (0.40, 0.16, 0.26), 'Plain', w, bevel=0.03, seg=2, gloss=0.85)
    p.box((0.02, 0.195, 0.305), (0.42, 0.18, 0.03), 'Plain', w, bevel=0.01, seg=1, rot=(0, 3, 4), gloss=0.85)
    p.tube([(-0.15, 0.10, 0.24), (-0.15, 0.085, 0.24), (-0.10, 0.08, 0.235)], 0.008, 'Metal', STEEL, seg=5)
    p.ball((0, -0.06, -0.035), (0.075, 0.08, 0.012), 'Glass', '#38402a', seg=10)
    return [p.bake(reach=0.3, strong=0.85)]


def ball():
    p = Piece('Ball')
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=3, radius=0.115)
    phi = (1 + 5 ** 0.5) / 2
    spots = [Vector(v).normalized() for a in (-1, 1) for b in (-phi, phi) for v in ((0, a, b), (a, b, 0), (b, 0, a))]

    def paint(v):
        d = max(v.normalized().dot(s) for s in spots)
        return mix('#c8c4b6' if d < 0.93 else '#2b2b2d', '#6b6350', max(0, 0.15 + rough(v, 0.09, 3)))
    p.add(bm, 'Plain', paint, None, smooth=90)
    return [p.bake(reach=0.05, strong=0.2)]


def keyboard():
    p = Piece('Keyboard')
    p.box((0, 0, 0), (0.44, 0.145, 0.024), 'Plain', '#b0ab9c', bevel=0.006, seg=1)
    p.sheet([(-0.212, -0.064, 0.0128), (0.212, -0.064, 0.0128), (0.212, 0.064, 0.0128), (-0.212, 0.064, 0.0128)], 'keys')
    for i in range(6):
        p.box((-0.19 + i * 0.075 + jitter(0.02), jitter(0.05), 0.019), (0.018, 0.018, 0.012), 'Plain', '#d6d2c4', bevel=0.003, seg=1, rot=(jitter(8), jitter(8), jitter(8)))
    p.tube([(0.0, 0.07, 0), (0.02, 0.11, 0.01), (-0.03, 0.14, 0), (-0.09, 0.11, -0.005), (-0.13, 0.13, 0.0)], 0.005, 'Rubber', '#8a8678', seg=4, smooth_path=3)
    return [p.bake(reach=0.1, strong=0.5)]


def cushion():
    p = Piece('Cushion')
    n, v, f = 9, [], []
    for side in (1, -1):
        for j in range(n):
            for i in range(n):
                s, t = i / (n - 1) * 2 - 1, j / (n - 1) * 2 - 1
                puff = (max(0, 1 - s ** 4) * max(0, 1 - t ** 4)) ** 0.5
                pull = 1 - 0.10 * (1 - t * t) * abs(s) ** 3
                pull2 = 1 - 0.10 * (1 - s * s) * abs(t) ** 3
                v.append((s * 0.175 * pull, t * 0.175 * pull2, side * (0.075 * puff - 0.018 * math.exp(-(s * s + t * t) * 12))))
        b = 0 if side == 1 else n * n
        for j in range(n - 1):
            for i in range(n - 1):
                q = (b + j * n + i, b + j * n + i + 1, b + (j + 1) * n + i + 1, b + (j + 1) * n + i)
                f.append(q if side == 1 else tuple(reversed(q)))

    def paint(q):
        k = int(round((q.x + 0.175) / 0.04375)) % 2
        return mix('#74464e' if k else '#b08a74', '#5a4a40', 0.15 + 0.4 * rough(q, 0.12, 4))
    bm = bmesh.new()
    vs = [bm.verts.new(q) for q in v]
    for q in f:
        bm.faces.new([vs[i] for i in q])
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    p.add(bm, 'Cloth', paint, None, smooth=100)
    p.ball((0, 0, 0.06), (0.014, 0.014, 0.007), 'Cloth', '#3c2a2c', seg=6)
    p.ball((0.12, -0.165, 0), (0.03, 0.02, 0.02), 'Cloth', '#d9d3c2', seg=6)
    return [p.bake(reach=0.15, strong=0.6)]


MAKERS = dict(Banana=banana, Corn=corn, Peel=peel, BlackBag=lambda: [bag('BlackBag', 1.0, '#2a2c33', 620, 3, '#9a8f3a'), bag('BlackBag2', 1.0, '#34402f', 620, 8, '#8d4a40')],
              WhiteBag=lambda: [bag('WhiteBag', 0.76, '#b9bfbf', 520, 5, '#a04a40')], Box=box, Pizza=pizza, Can=can, Bottle=bottle, Jug=jug, Tyre=tyre, Bucket=bucket, Boot=boot, Teddy=teddy,
              Toaster=toaster, Tv=tv, Duck=duck, Milk=milk, Cup=cup, Fish=fish, Cone=cone, Pan=pan, Paper=paper, Crate=crate, Toilet=toilet, Ball=ball, Keyboard=keyboard, Cushion=cushion)

_made = None


def everything():
    """name -> model, every version of everything."""
    global _made
    if _made is None:
        _made = {p.name: p for make in MAKERS.values() for p in make()}
        for p in _made.values():
            for (part, mat) in list(p.bins):
                if part != p.name:  # the mesh is called what the thing is called
                    p.bins[(p.name, mat)] = p.bins.pop((part, mat)); p.gloss[(p.name, mat)] = p.gloss.pop((part, mat))
    return _made
