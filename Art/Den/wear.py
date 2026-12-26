"""Everything to put on a guest that isn't clothes. Hats and faces are in the head's own space (the neck is at 0), what goes on the back in the chest's.
Colours work as in kid.py: alpha 1 takes the item's Paint, 0.5 its Trim."""
from soft import *
from kid import oval, skin, cap, between, tops, MAIN, TRIM, W
from props import rounded, loft
from stored import stored

# What comes out of storage was made for a head one unit wide: (its size here, where its foot goes: y, z; leaning back).
FITTED = {
    'PartyHat': (0.36, 0.0, 0.338, 0), 'CatEars': (0.40, 0.0, 0.300, 0), 'BunnyEars': (0.44, 0.0, 0.318, 0), 'ChefHat': (0.375, 0.008, 0.270, -4), 'PirateHat': (0.355, 0.0, 0.262, -4),
    'Viking': (0.355, 0.006, 0.212, -5), 'TopHat': (0.50, 0.0, 0.302, -7), 'Crown': (0.44, 0.0, 0.300, -7), 'SpaceHelmet': (1.24, 0.004, -0.045, 0),
}


def Hats(m):
    for name, (size, y, z, lean) in FITTED.items():
        m.part = name
        t = stored(name, part=name, alpha=0.0)
        m.merge(t, move(0, y, z) @ turn(x=-lean) @ scale(size), part=name)
    m.part = 'Halo'; m.ring((0, 0.012, 0.425), 0.110, 0.0125, 'Glow', '#ffe08a', rot=(12, 0, 0), seg=40, sides=10, alpha=0.0)
    m.part = 'Cap'  # worn the wrong way round
    cap(m, lambda a: between(a, (0, 78), (60, 84), (110, 92), (180, 94)), size=(0.181, 0.176, 0.168), mid=(0, 0.006, 0.200), mat='Cloth', thick=0.93)
    for k in range(6):
        a = math.radians(k * 60 + 30); m.tube([(0.1825 * math.sin(f) * math.sin(a), 0.006 - 0.1775 * math.sin(f) * math.cos(a), 0.200 + 0.1695 * math.cos(f)) for f in np.linspace(0.05, 1.36, 9)], 0.0022, 'Cloth', W, seg=5, alpha=TRIM)
    m.ball((0, 0.006, 0.370), (0.012, 0.012, 0.007), 'Cloth', W, seg=12, alpha=TRIM)
    bill = [(0.118 * math.cos(a), 0.120 + 0.125 * max(0, math.sin(a)) ** 0.8) for a in np.linspace(0, math.pi, 17)]
    m.slab(bill, 0.010, 'Cloth', W, m=move(0, 0.018, 0.172) @ turn(x=-14), bevel=0.004, alpha=TRIM)
    m.part = 'Beanie'
    cap(m, lambda a: between(a, (0, 76), (60, 84), (110, 98), (180, 104)), size=(0.183, 0.178, 0.186), mid=(0, 0.008, 0.196), mat='Cloth', thick=0.93, lump=lambda a, t: 0.010 * math.cos(math.radians(a) * 28) * min(1, t * 3), na=112, smooth=70)
    rim = lambda a, out, up: (math.sin(math.radians(a)) * (0.176 + out), 0.008 - math.cos(math.radians(a)) * (0.171 + out), 0.196 + 0.186 * math.cos(math.radians(between(a if a <= 180 else 360 - a, (0, 76), (60, 84), (110, 98), (180, 104)))) + up)
    bm = bmesh.new(); prof = [(0.000, -0.010), (0.018, -0.008), (0.022, 0.004), (0.022, 0.036), (0.016, 0.046), (0.0, 0.046)]; n = 112
    rings = [[bm.verts.new(rim(i * 360 / n, o * (1 + 0.16 * math.cos(math.radians(i * 360 / n) * 28)), u)) for i in range(n)] for o, u in prof]
    for a, b in zip(rings, rings[1:]):
        for i in range(n): bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, 'Cloth', W, smooth=70, alpha=TRIM)
    m.blob([((0, 0.008, 0.402), 0.036)], 'Cloth', W, voxel=0.008, smooth=1, faces=420, rough=0.018, alpha=TRIM)
    m.part = 'Bucket'
    ring = lambda r, z: oval(r, r * 0.975, z, 32, 2.0, 0.006)
    skin(m, [ring(0.170, 0.226), ring(0.236, 0.196), ring(0.240, 0.202), ring(0.184, 0.246), ring(0.176, 0.300), ring(0.158, 0.352), ring(0.148, 0.360)], 'Cloth', MAIN, caps=(False, True), smooth=40)
    skin(m, [ring(0.1845, 0.240), ring(0.1865, 0.244), ring(0.1825, 0.272), ring(0.1795, 0.272)], 'Cloth', TRIM, caps=(False, False))
    m.part = 'Fedora'  # pulled down at the front, pinched above it
    def round_(r, z, front=0.0, side=0.0, back=0.0, pinch=0.0, dent=0.0, n=56):
        out = []
        for i in range(n):
            a = i * 2 * math.pi / n; c, s_ = math.cos(a), math.sin(a); fore, aft = max(0, -s_), max(0, s_)
            x, y = c * r * (0.94 - pinch * fore ** 2), s_ * r * 1.06 + 0.006
            out.append((x, y, z + front * fore ** 2 + side * abs(c) ** 3 + back * aft ** 2 - dent * math.exp(-(x / 0.036) ** 2)))
        return out
    brim = lambda r, up, k: round_(r, 0.232 + up, -0.034 * k, 0.026 * k * k, 0.022 * k)
    skin(m, [brim(0.168, -0.004, 0.0), brim(0.212, -0.004, 0.45), brim(0.262, -0.003, 1.0), brim(0.266, 0.001, 1.02), brim(0.262, 0.005, 1.0), brim(0.212, 0.005, 0.45), brim(0.180, 0.006, 0.05)], 'Cloth', MAIN, caps=(False, False), smooth=60)
    skin(m, [round_(0.1800, 0.234), round_(0.1795, 0.282), round_(0.1750, 0.330, 0.004, pinch=0.10), round_(0.1640, 0.372, 0.016, pinch=0.22), round_(0.1480, 0.392, 0.022, pinch=0.30, dent=0.012), round_(0.1220, 0.396, 0.022, pinch=0.32, dent=0.030), round_(0.0700, 0.390, 0.014, pinch=0.25, dent=0.038), round_(0.0200, 0.386, 0.004, dent=0.040)], 'Cloth', MAIN, caps=(False, True), smooth=60)
    skin(m, [round_(0.1812, 0.238), round_(0.1836, 0.241), round_(0.1830, 0.278), round_(0.1806, 0.281)], 'Cloth', TRIM, caps=(False, False), smooth=40)
    m.box((0.1745, 0.020, 0.260), (0.012, 0.052, 0.034), 'Cloth', W, bevel=0.005, alpha=TRIM); m.box((0.1790, 0.020, 0.260), (0.012, 0.013, 0.038), 'Cloth', W, bevel=0.004, alpha=TRIM)
    m.part = 'WizardHat'  # its tip hangs over
    def hoop(r, z, x=0.0, back=0.0, wave=0.0, n=44): a = np.arange(n) * 2 * math.pi / n; return [(x + r * math.cos(t), 0.006 + back + r * 0.985 * math.sin(t), z + wave * math.cos(2 * t)) for t in a]
    skin(m, [hoop(0.158, 0.270, wave=0.004), hoop(0.205, 0.262, wave=0.008), hoop(0.250, 0.262, wave=0.014), hoop(0.255, 0.266, wave=0.014), hoop(0.250, 0.271, wave=0.014), hoop(0.205, 0.274, wave=0.008), hoop(0.170, 0.281), hoop(0.163, 0.300),
             hoop(0.146, 0.350, 0.002, 0.002), hoop(0.124, 0.410, 0.006, 0.006), hoop(0.101, 0.468, 0.010, 0.012), hoop(0.079, 0.522, 0.012, 0.022), hoop(0.058, 0.572, 0.008, 0.036), hoop(0.039, 0.612, -0.004, 0.054), hoop(0.022, 0.640, -0.022, 0.072), hoop(0.008, 0.654, -0.038, 0.086)], 'Cloth', 0.0, caps=(False, True), smooth=80, col='#7d5fe6')
    skin(m, [hoop(0.1665, 0.283), hoop(0.1705, 0.286), hoop(0.1615, 0.322), hoop(0.1560, 0.324)], 'Cloth', 0.0, caps=(False, False), smooth=50, col='#f2b632')
    for x_, z_, w, h in ((-0.024, 0, 0.008, 0.044), (0.024, 0, 0.008, 0.044), (0, 0.018, 0.056, 0.008), (0, -0.018, 0.056, 0.008)): m.box((x_, -0.1610 + 0.24 * z_, 0.304 + z_), (w, 0.008, h), 'Steel', BRASS, bevel=0.003, seg=2, alpha=0.0)
    m.part = 'Propeller'
    for k in range(6):
        c = ('#d8352a', '#f0b429', '#3a7fe0', '#3fae4a', '#e4528f', '#f2eee4')[k]; bm = bmesh.new(); g = []
        for j in range(9):
            f = math.radians(10 * j + 0.01); row = []
            for i in range(5): a = math.radians(k * 60 + i * 15); row.append(bm.verts.new((0.182 * math.sin(f) * math.sin(a), 0.006 - 0.177 * math.sin(f) * math.cos(a), 0.200 + 0.168 * math.cos(f))))
            g.append(row)
        for a, b in zip(g, g[1:]):
            for i in range(4): bm.faces.new((a[i], b[i], b[i + 1], a[i + 1]))
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        if sum((f.normal.dot(f.calc_center_median() - Vector((0, 0.006, 0.2))) for f in bm.faces)) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
        m.add(bm, 'Cloth', c, smooth=80, alpha=0.0)
    m.ring((0, 0.006, 0.226), 0.1795, 0.006, 'Cloth', '#d8352a', seg=40, sides=6, alpha=0.0); m.cyl((0, 0.006, 0.385), 0.006, 0.04, 'Steel', STEEL, seg=10, alpha=0.0)
    m.part = 'Blades'  # they turn round their own middle
    for s in (0, 180): m.slab([(0.0, -0.008), (0.04, -0.020), (0.088, -0.018), (0.098, 0), (0.088, 0.012), (0.04, 0.010), (0, 0.008)], 0.004, 'Gloss', '#f0b429' if s else '#d8352a', m=turn(z=s) @ turn(x=16), bevel=0.0015, alpha=0.0)
    m.ball((0, 0, 0.004), 0.010, 'Gloss', '#3a7fe0', seg=12, alpha=0.0)
    m.part = 'Headphones'
    m.tube([(0.188 * math.cos(a), 0.004, 0.190 + 0.196 * math.sin(a)) for a in np.linspace(-0.1, math.pi + 0.1, 25)], 0.011, 'Plastic', INK, seg=8, flat=1.6, alpha=0.0)
    for s in (-1, 1):
        m.lathe([(0.030, 0), (0.050, 0.004), (0.054, 0.016), (0.050, 0.028), (0.034, 0.031), (0, 0.031)], 'Rubber', INK, c=(s * 0.158, 0.006, 0.165), rot=(0, s * 90, 0), seg=24, alpha=0.0)
        m.lathe([(0.052, 0), (0.053, 0.018), (0.043, 0.030), (0.022, 0.034), (0, 0.034)], 'Gloss', W, c=(s * 0.184, 0.006, 0.165), rot=(0, s * 90, 0), seg=24, alpha=MAIN)
    # Any hair has to fit under them.
    for name, wider, up in (('Cap', 1.05, 0), ('Beanie', 1.05, 0), ('Propeller', 1.055, 0), ('Bucket', 1.0, 0.008), ('Fedora', 1.0, 0.017)):
        for (part, _), b in m.bins.items():
            if part == name: b['v'] = [(x * wider, 0.006 + (y - 0.006) * wider, z + up) for x, y, z in b['v']]


def Faces(m):
    y = lambda x: -0.166 + 1.1 * x * x
    def temples(r, z, mat, col, a, x0=0.098):
        for s in (-1, 1): m.tube([(s * x0, y(x0) - 0.004, z), (s * 0.160, -0.085, z + 0.004), (s * 0.176, 0.010, z), (s * 0.168, 0.036, z - 0.022)], r, mat, col, seg=6, smooth_path=4, alpha=a)
    m.part = 'Glasses'
    for s in (-1, 1): m.ring((s * 0.057, y(0.057) - 0.006, 0.180), 0.041, 0.0042, 'Gloss', W, rot=(90, 0, s * 9), seg=30, sides=8, alpha=MAIN)
    m.tube([(-0.018, y(0) + 0.001, 0.187), (0, y(0) - 0.004, 0.192), (0.018, y(0) + 0.001, 0.187)], 0.0036, 'Gloss', W, seg=6, smooth_path=4, alpha=MAIN); temples(0.0034, 0.186, 'Gloss', W, MAIN)
    m.part = 'Glasses3D'
    card = '#f2eee4'
    for s in (-1, 1):
        t = move(s * 0.057, y(0.057) - 0.017, 0.180) @ turn(z=s * 9)
        for x, z, w, h in ((0, 0.036, 0.108, 0.016), (0, -0.036, 0.108, 0.016), (s * 0.046, 0, 0.016, 0.076), (-s * 0.046, 0, 0.016, 0.076)):
            bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); m.add(bm, 'Paint', card, t @ move(x, 0, z) @ scale(w, 0.005, h), smooth=1, alpha=0.0)
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); m.add(bm, 'Gloss', '#d8261c' if s < 0 else '#1a6ae0', t @ scale(0.080, 0.003, 0.060), smooth=1, alpha=0.0)
        m.box((s * 0.142, -0.075, 0.186), (0.004, 0.155, 0.018), 'Paint', card, rot=(0, 0, s * 24), alpha=0.0)
    m.part = 'Shades'
    for s in (-1, 1):
        t = Matrix(((1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))
        lens = [(-0.045, 0.029), (-0.040, -0.014), (-0.022, -0.031), (0.018, -0.031), (0.040, -0.012), (0.049, 0.033)]
        lens = [(p[0] * s, p[1]) for p in lens]; lens = lens if s > 0 else lens[::-1]
        m.slab(lens, 0.010, 'Gloss', W, m=move(s * 0.057, y(0.057) + 0.002, 0.182) @ turn(z=s * 9) @ t, bevel=0.0035, alpha=MAIN)
    m.box((0, y(0) - 0.002, 0.202), (0.03, 0.009, 0.009), 'Gloss', W, bevel=0.003, alpha=MAIN); temples(0.0052, 0.204, 'Gloss', W, MAIN, 0.104)
    m.part = 'Nose'; m.ball((0, -0.176, 0.148), 0.034, 'Gloss', W, seg=22, alpha=MAIN)
    m.part = 'Monocle'
    m.ring((-0.057, y(0.057) - 0.006, 0.180), 0.041, 0.0046, 'Steel', '#d8a83a', rot=(90, 0, -9), seg=30, sides=8, alpha=0.0)
    m.tube([(-0.096, y(0.096) - 0.004, 0.172), (-0.122, -0.112, 0.10), (-0.118, -0.100, 0.03), (-0.095, -0.110, -0.03)], 0.0022, 'Steel', '#d8a83a', seg=5, smooth_path=6, alpha=0.0)
    m.part = 'Mustache'; m.merge(stored('Mustache', part='Mustache', alpha=MAIN), move(0, -0.1555, 0.094) @ scale(0.29, 0.40, 0.30), part='Mustache')


# From behind one shoulder across the chest, under the other arm to the back.
SASH = [(0.105, 0.112, 0.215), (0.100, 0.060, 0.272), (0.090, -0.005, 0.290), (0.066, -0.068, 0.262), (0.024, -0.108, 0.200), (-0.040, -0.112, 0.125), (-0.100, -0.092, 0.060), (-0.138, -0.010, 0.020), (-0.116, 0.080, 0.000), (-0.080, 0.118, 0.000)]


def over(points, out=0.0):
    """Spots of the chest's own space, on whatever top they wear."""
    return [tuple(p) for p in settle(tops, np.array(points, float) + (0, 0, WAIST), 10, out)]


def strap(m, name, points, width, high, mat, col, alpha):
    """A band that bends with the body. It sinks in deep enough for the thinnest shirt."""
    m.part = name + 'Strap'; strip(m, tops, over(points), None, width, high, mat, col, alpha, steps=6, sink=0.013); m.part = name


def Backs(m):
    m.part = 'Backpack'; y = 0.108
    keep = m.place; m.place = move(0, y, 0)
    m.box((0, 0.062, 0.110), (0.225, 0.118, 0.300), 'Cloth', W, bevel=0.036, seg=4, alpha=MAIN); m.box((0, 0.130, 0.055), (0.165, 0.045, 0.135), 'Cloth', W, bevel=0.020, seg=3, alpha=TRIM)
    m.tube([(-0.108, 0.075, 0.175), (-0.060, 0.128, 0.20), (0.060, 0.128, 0.20), (0.108, 0.075, 0.175)], 0.0045, 'Cloth', '#2a2a30', seg=6, smooth_path=5, alpha=0.0); m.box((0.062, 0.128, 0.182), (0.008, 0.005, 0.034), 'Steel', STEEL, bevel=0.002, seg=1, alpha=0.0)
    m.ring((0, 0.030, 0.265), 0.024, 0.006, 'Cloth', '#2a2a30', rot=(0, 90, 90), arc=180, seg=18, sides=6, alpha=0.0)
    m.place = keep
    for s in (-1, 1): strap(m, 'Backpack', [(s * 0.078, 0.116, 0.225), (s * 0.086, 0.062, 0.275), (s * 0.090, -0.010, 0.290), (s * 0.092, -0.070, 0.255), (s * 0.096, -0.105, 0.195), (s * 0.108, -0.100, 0.115), (s * 0.140, -0.030, 0.050), (s * 0.120, 0.070, 0.025), (s * 0.090, 0.112, 0.020)], 0.030, 0.0055, 'Cloth', W, TRIM)
    m.part = 'Cape'
    n, k = 26, 12; bm = bmesh.new(); g = []
    for j in range(k + 1):
        t = j / k; row = []
        for i in range(n + 1):
            u = i / n * 2 - 1; w = 0.135 + 0.10 * t ** 0.8; fold = 0.012 * math.cos(u * 11) * t
            row.append(bm.verts.new((u * w, 0.105 + 0.085 * t - 0.055 * u * u * (1 - 0.45 * t) + fold, 0.272 - 0.58 * t + 0.012 * math.cos(u * 5.5) * t)))
        g.append(row)
    for a, b in zip(g, g[1:]):
        for i in range(n): bm.faces.new((a[i], b[i], b[i + 1], a[i + 1]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); two = bm.copy(); bmesh.ops.reverse_faces(two, faces=two.faces); bmesh.ops.translate(two, vec=(0, -0.004, 0), verts=two.verts)
    m.add(bm, 'Cloth', W, smooth=80, alpha=MAIN); m.add(two, 'Cloth', '#c8c8c8', smooth=80, alpha=MAIN)
    m.part = 'CapeStrap'; m.tube(over([(-0.125, 0.085, 0.235), (-0.112, 0.050, 0.268), (-0.098, 0.0, 0.283), (-0.080, -0.052, 0.270), (-0.044, -0.080, 0.252), (0, -0.090, 0.243), (0.044, -0.080, 0.252), (0.080, -0.052, 0.270), (0.098, 0.0, 0.283), (0.112, 0.050, 0.268), (0.125, 0.085, 0.235)], 0.002), 0.0135, 'Cloth', W, seg=12, smooth_path=4, alpha=MAIN)
    m.ball(over([(0, -0.10, 0.243)], 0.014)[0], (0.020, 0.010, 0.020), 'Steel', '#e0a82e', seg=20, rot=(-28, 0, 0), alpha=0.0)
    m.part = 'Board'; keep = m.place; m.place = move(0, 0.142, 0.085) @ turn(y=-38)
    deck = rounded(0.155, 0.56, 0.077, 8)
    m.slab(deck, 0.010, 'Wood', '#d0a067', m=Matrix(((1, 0, 0, 0), (0, 0, -1, 0.005), (0, 1, 0, 0), (0, 0, 0, 1))), bevel=0.004, alpha=0.0)
    picture(m, 'Marquee', (0, 0.0062, 0), 0.40, 0.125, rot=(0, 90, 180))
    for z in (-0.17, 0.17):
        m.box((0, 0.018, z), (0.05, 0.022, 0.045), 'Steel', STEEL, bevel=0.004, alpha=0.0); m.cyl((0, 0.032, z), 0.006, 0.135, 'Steel', STEEL, rot=(0, 90, 0), seg=10, alpha=0.0)
        for x in (-0.062, 0.062): m.cyl((x, 0.034, z), 0.024, 0.030, 'Rubber', '#e4528f', rot=(0, 90, 0), seg=18, bevel=0.005, alpha=0.0)
    m.place = keep; strap(m, 'Board', [(p[0] * -1, *p[1:]) for p in SASH], 0.026, 0.0045, 'Cloth', INK, 0.0)
    m.part = 'Axe'
    axe = stored('Guitar', part='Axe', alpha=0.0)
    for key, b in axe.bins.items():  # without the stand it's on in the room
        low, keep, i = 0.85 if key[1] == 'Steel' else 0.10, dict(b, f=[], uv=[], c=[], s=[]), 0
        for f, flat in zip(b['f'], b['s']):
            n = len(f); fork = 0.60 < b['v'][f[0]][2] < 0.80 and abs(b['v'][f[0]][0]) > 0.03
            if min(b['v'][v][2] for v in f) > low and not fork: keep['f'].append(f); keep['uv'] += b['uv'][i:i + n]; keep['c'] += b['c'][i:i + n]; keep['s'].append(flat)
            i += n
        axe.bins[key] = keep
    m.merge(axe, move(0.09, 0.165, -0.13) @ turn(y=24) @ turn(z=180) @ scale(0.62), part='Axe')
    strap(m, 'Axe', SASH, 0.026, 0.0045, 'Cloth', '#7a2f2a', 0.0)
    m.part = 'Briefcase'  # on a strap, so that both hands are free to shake
    keep = m.place; m.place = move(0.012, 0.158, 0.075) @ turn(y=-9)
    m.box((0, 0, 0), (0.300, 0.078, 0.212), 'Leather', W, bevel=0.018, seg=3, alpha=MAIN); m.box((0, 0.002, 0), (0.306, 0.0045, 0.218), 'Steel', BRASS, bevel=0.002, seg=1, alpha=0.0)
    for x in (-1, 1):
        for z in (-1, 1): m.box((x * 0.134, 0, z * 0.090), (0.040, 0.086, 0.040), 'Steel', W, bevel=0.009, alpha=TRIM)
        m.box((x * 0.080, 0, 0), (0.022, 0.085, 0.219), 'Leather', '#8a8a8a', bevel=0.004, alpha=MAIN); m.box((x * 0.080, 0.043, 0.030), (0.030, 0.006, 0.024), 'Steel', W, bevel=0.002, seg=1, alpha=TRIM)
    m.tube([(-0.050, 0, 0.104), (-0.046, 0, 0.130), (-0.026, 0, 0.138), (0.026, 0, 0.138), (0.046, 0, 0.130), (0.050, 0, 0.104)], 0.0085, 'Leather', '#8a8a8a', seg=10, smooth_path=4, alpha=MAIN)
    for x in (-1, 1): m.ball((x * 0.050, 0, 0.106), (0.013, 0.013, 0.007), 'Steel', W, seg=12, alpha=TRIM)
    m.place = keep; strap(m, 'Briefcase', [(p[0] * -1, *p[1:]) for p in SASH], 0.024, 0.0050, 'Leather', '#8a8a8a', MAIN)
    m.part = 'Wings'
    for s in (-1, 1):
        for row, (count, long, wide, back) in enumerate(((7, 0.30, 0.052, 0.0), (6, 0.19, 0.046, 0.013), (4, 0.10, 0.040, 0.026))):
            for i in range(count):
                t = i / max(1, count - 1); a = math.radians(8 + 104 * t); root = Vector((s * (0.035 + 0.045 * math.sin(a)), 0.118 + back, 0.165 + 0.055 * math.cos(a))); l = long * (0.72 + 0.42 * math.sin(math.pi * (0.25 + 0.6 * (1 - t)))) ; d = Vector((s * math.sin(a), 0.22, math.cos(a))).normalized()
                n = Vector((0, 1, 0)); n = (n - d * n.dot(d)).normalized(); x = n.cross(d)  # flat side to the back
                q = Matrix(((x.x, n.x, d.x, 0), (x.y, n.y, d.y, 0), (x.z, n.z, d.z, 0), (0, 0, 0, 1))); q.translation = root + d * l * 0.5
                bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=1); m.add(bm, 'Cloth', ('#ffffff', '#eef3fb', '#dfe9f7')[row], q @ scale(wide * 0.62, 0.009, l * 0.55), smooth=80, alpha=0.0)
    m.part = 'Cub'
    m.merge(stored('Teddy', part='Cub', alpha=0.0), move(0, 0.165, -0.035) @ scale(0.60), part='Cub')
    m.part = 'CubStrap'  # its arms, round their neck
    for s in (-1, 1): m.tube([(s * 0.026, 0.168, 0.205), (s * 0.066, 0.146, 0.236)] + over([(s * 0.090, 0.090, 0.262), (s * 0.092, 0.030, 0.290), (s * 0.084, -0.040, 0.272), (s * 0.062, -0.088, 0.225), (s * 0.052, -0.100, 0.190)], 0.010), [0.026, 0.026, 0.026, 0.024, 0.024, 0.026, 0.021], 'Cloth', '#8a5228', seg=12, smooth_path=4, alpha=0.0)


def Wear():
    m = Skin('Wear'); Hats(m); Faces(m); Backs(m); m.stiff |= {part for part, _ in m.bins if not part.endswith('Strap')}
    return m


def Trophy():
    """What's on the board over the couch: two shapes that take any colour, and the stand they share."""
    m = Model('Trophy'); m.part = 'Foot'
    m.box((0, 0, 0.02), (0.085, 0.085, 0.04), 'Wood', '#3a2418', bevel=0.004, alpha=0.0); m.box((0, -0.0435, 0.02), (0.05, 0.002, 0.018), 'Steel', BRASS, alpha=0.0)
    m.part = 'Cup'
    m.lathe([(0.030, 0.04), (0.031, 0.046), (0.012, 0.058), (0.009, 0.080), (0.014, 0.090), (0.036, 0.104), (0.047, 0.130), (0.050, 0.168), (0.053, 0.174), (0.047, 0.172), (0.042, 0.135), (0.020, 0.110), (0, 0.106)], 'Steel', W, seg=30, alpha=MAIN)
    for s in (-1, 1): m.tube([(s * 0.047, 0, 0.162), (s * 0.072, 0, 0.160), (s * 0.074, 0, 0.135), (s * 0.040, 0, 0.112)], 0.0052, 'Steel', W, seg=8, smooth_path=6, alpha=MAIN)
    m.part = 'Star'
    m.lathe([(0.030, 0.04), (0.031, 0.046), (0.010, 0.060), (0.008, 0.095), (0.012, 0.100), (0, 0.104)], 'Steel', W, seg=24, alpha=MAIN)
    pts = [((0.056 if i % 2 == 0 else 0.024) * math.sin(i * math.pi / 5), (0.056 if i % 2 == 0 else 0.024) * math.cos(i * math.pi / 5)) for i in range(10)][::-1]
    m.slab(pts, 0.018, 'Steel', W, m=Matrix(((1, 0, 0, 0), (0, 0, -1, 0.009), (0, 1, 0, 0.148), (0, 0, 0, 1))), bevel=0.004, alpha=MAIN)
    return m
