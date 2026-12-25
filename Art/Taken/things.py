"""What stands about on the farm. Hideouts are models of their own (Props.fbx, by the names in Farm.cs), since the beam can take them;
the rest goes into the farm. All stand on the middle of their feet and face -y. Those marked `stored` come from the Model-Storage
repository, repainted."""
from farm import *

M = lambda k, c: (k, c)
OLD = {'Planks 9A6B42': M('Wood', '#8a6b4c'), 'Wood 5F4029': M('Wood', '#5a4433'), 'Wood 9A6B42': M('Wood', '#84664a'), 'Wood A9784D': M('Wood', '#957353')}


def b(p, x, y, z, w, h, d, mat, col, bevel=0.0, rot=(0, 0, 0), **k):
    """A box in the game's axes: middle, then full width, height, depth."""
    p.box(G(x, y, z), (w, d, h), mat, col, bevel=bevel, seg=1, rot=rot, **k)


def rod(p, a, c, r, mat, col, seg=8, r2=None, **k):
    p.tube([G(*a), G(*c)], r if r2 is None else [r, r2], mat, col, seg=seg, **k)


def straw(p, spots, col=STRAW, long=0.22, seed=0):
    """Loose straws sticking out: (place, way) in game axes."""
    for i, (q, way) in enumerate(spots):
        way = (Vector(way) + Vector((chance(i, seed, 1) - 0.5, chance(i, seed, 2) - 0.45, chance(i, seed, 3) - 0.5)) * 1.7).normalized()
        side = way.cross(Vector((0.3, 1, 0.2))).normalized() * 0.007
        l = long * (0.5 + chance(i, seed, 4))
        q = Vector(q) - way * 0.03
        vs = [G(*(q - side)), G(*(q + side)), G(*(q + way * l + side * 0.4 + Vector((0, -0.25 * l * l, 0)))), G(*(q + way * l - side * 0.4 + Vector((0, -0.25 * l * l, 0))))]
        c = shade_of(col, i, seed, spread=0.5)
        p.mesh(vs, [(0, 1, 2, 3), (3, 2, 1, 0)], 'Hay', c, smooth=1)


# ---------------------------------------------------------------- hideouts

def hay():
    p = Piece('Hay'); p.part = 'Hay'
    col = lambda v: mix(STRAW, STRAW_DARK, 0.35 + 0.9 * rough(v, 0.28, 3) + 0.35 * max(0, 1 - v.z / 0.5))
    p.soft([((0, 0.42, 0), (1.18, 0.62, 1.08)), ((0.25, 0.95, 0.1), (0.72, 0.52, 0.66)), ((-0.4, 0.75, -0.15), (0.68, 0.55, 0.7)), ((-0.65, 0.3, 0.55), (0.55, 0.4, 0.5)), ((0.7, 0.3, -0.5), (0.55, 0.42, 0.55)), ((0, 0.05, 0), (1.22, 0.2, 1.12))], 'Hay', col, voxel=0.07, faces=2200, smooth=3, rough_=0.10)
    bin_ = p.bins[('Hay', 'Hay')]
    spots = []
    for i in range(520):
        f = bin_['f'][int(chance(i, 9) * len(bin_['f']))]
        q = Vector(bin_['v'][f[0]])
        g = Vector((-q.x, q.z, -q.y))
        spots.append((g, Vector((g.x, 0.5, g.z))))
    straw(p, spots, long=0.3)
    # a pitchfork left in it
    rod(p, (0.35, 1.2, 0.2), (0.75, 2.15, 0.6), 0.017, 'Wood', '#9a7b57')
    return p


def crate():
    p = Piece('Crate'); p.part = 'Crate'
    stored('Custom Story Maker/Crate', {'Planks': M('Wood', '#84694d'), 'Wood': M('Wood', '#5b4837')}, kit.scale(1.62, 1.62, 1.74), into=p)
    b(p, 0, 1.02, 0.752, 0.5, 0.22, 0.006, 'Paint', '#b8442e'); straw(p, [((x, 1.58, z), (0, 1, 0)) for x in (-0.5, -0.2, 0.1, 0.4) for z in (-0.4, 0, 0.45)], long=0.14)
    return p


def wardrobe():
    p = Piece('Wardrobe'); p.part = 'Wardrobe'
    return stored('Custom Story Maker/Wardrobe', {'Wood 5F4029': M('Wood', '#4a3527'), 'Wood 9A6B42': M('Wood', '#6b4c35'), 'Wood A9784D': M('Wood', '#7f5c3f'), 'Metal': M('Metal', '#a08748')}, into=p)


def bed():
    p = Piece('Bed'); p.part = 'Bed'
    stored('Custom Story Maker/Bed', {'Wood': M('Wood', '#5a4130'), 'Fabric EFEBE1': M('Cloth', '#cfc7b4'), 'Fabric 7A4B55': M('Cloth', lambda v: mix('#6e3f3c', '#c5b48e', 1.0 if (math.floor(v.x / 0.22) + math.floor(v.y / 0.22)) % 2 else 0.0)), 'Fabric FFFFFF': M('Cloth', '#ddd8cb')}, into=p)
    return p


def tub():
    p = Piece('Tub'); p.part = 'Tub'
    white = lambda v: mix('#d3d1c4', '#8f7d5e', 0.55 * max(0, rough(v, 0.3, 4) - 0.1))
    stored('Custom Story Maker/Bathtub', {'Paint': M('Plain', white), 'Water': M('Cloth', '#8d9a94'), 'Metallic': M('Metal', '#8f7740')}, kit.turn(0, 0, 90), into=p)
    return p


def freezer():
    p = Piece('Freezer'); p.part = 'Freezer'
    white = lambda v: mix('#c7c9c4', '#7a5436', 0.9 * max(0, rough(v, 0.35, 6) - 0.05) + 0.3 * max(0, 0.3 - v.z))
    stored('Custom Story Maker/Freezer', {'Paint F2': M('Paint', white), 'Glass': M('Paint', '#9fb1b4'), 'Paint 3F6F': M('Paint', '#4a6d80'), 'Paint 5BA9': M('Paint', '#4a6d80')}, into=p)
    return p


def outhouse():
    p = Piece('Outhouse'); p.part = 'Outhouse'
    w = 0.72
    for x0, z0, x1, z1, wx, wz in ((-w, w, w, w, 0, 1), (w, w, w, -w, 1, 0), (w, -w, -w, -w, 0, -1), (-w, -w, -w, w, -1, 0)):
        for i in range(6):
            if wz == 1 and 1 <= i <= 4:
                continue
            a, c = i / 6 + 0.006, (i + 1) / 6 - 0.006
            q, u = Vector((x0 + (x1 - x0) * a, 0.06, z0 + (z1 - z0) * a)), Vector(((x1 - x0) * (c - a), 0, (z1 - z0) * (c - a)))
            top = lambda q: 2.18 + 0.22 * (q.z / w)
            plank(p, 'Wood', shade_of('#80705d', i, wx, wz, spread=0.35), q, (0, top(q) - 0.06, 0), u, (-wx * 0.035, 0, -wz * 0.035), 4)
    for i in range(4):  # the door
        x = -0.48 + 0.24 * i
        plank(p, 'Wood', shade_of('#6f8078', i, 3, spread=0.25), (x + 0.004, 0.10, w + 0.012), (0, 2.02, 0), (0.232, 0, 0), (0, 0, -0.03), 4)
    for y in (0.35, 1.75):
        plank(p, 'Wood', '#5f6f68', (-0.46, y, w + 0.012), (0.92, 0, 0), (0, 0.12, 0), (0, 0, 0.022), 2)
    # a moon cut in the door
    pts = [(0.11 * math.cos(a), 0.11 * math.sin(a)) for a in np.linspace(math.radians(60), math.radians(300), 12)] + [(0.045 + 0.085 * math.cos(a), 0.085 * math.sin(a)) for a in np.linspace(math.radians(280), math.radians(80), 10)]
    p.mesh([G(x, 1.48 + y, w + 0.016) for x, y in pts], [tuple(range(len(pts)))], 'Plain', '#0c0d10', smooth=1)
    p.mesh([G(x, 1.48 + y, w + 0.016) for x, y in pts], [tuple(reversed(range(len(pts))))], 'Plain', '#0c0d10', smooth=1)
    p.ball(G(0.40, 1.02, w + 0.04), 0.028, 'Metal', IRON, seg=8)
    ribbed(p, lambda t, y, o: Vector((t, 2.20 + 0.245 * y / 0.72 * 0.9 + o + 0.02, y)), -0.88, 0.88, lambda t: (-0.92, 0.98), lambda v: mix('#6b7277', '#7a4a33', max(0, rough(v, 0.4, 3))), (0, 1, 0), 3)
    b(p, 0, 2.2, 0, 1.4, 0.05, 1.4, 'Wood', BOARD_DARK, rot=(-11.5, 0, 0)); b(p, 0, 0.04, 0, 1.5, 0.08, 1.5, 'Wood', BOARD_DARK)
    return p


def truck():
    """A farm pickup that was new in 1951. Faces -y, stands about 5 m long."""
    p = Piece('Truck'); p.part = 'Truck'
    body = lambda v: mix(mix('#3f6d73', '#7c4a30', 1.1 * max(0, rough(v, 0.5, 7) - 0.10)), '#5a4a38', 0.55 * max(0, 0.75 - v.z))
    dark = '#25282b'
    # cab: rounded squares, one on top of the other
    cab = [(0.97, 0.46), (1.0, 0.62), (1.02, 0.95), (1.0, 1.14), (0.96, 1.20), (0.85, 1.54), (0.79, 1.64), (0.66, 1.705), (0.40, 1.74), (0.0, 1.75)]
    square = lambda a, t: (abs(math.cos(a)) ** 5 + abs(math.sin(a)) ** 5) ** -0.2
    CW, CD, CZ = 0.80, 0.62, 0.22
    p.lathe(cab, 'Paint', body, c=G(0, 0, CZ), size=(CW, CD, 1), wave=square, seg=48, caps=False, smooth=30, gloss=0.45)
    def on(x, y, z=None, out=0.008):  # a spot on the cab: x and y given, front; or y and z, side (x is which)
        f = next(ra + (rb - ra) * (y - ya) / (yb - ya) for (ra, ya), (rb, yb) in zip(cab, cab[1:]) if ya <= y <= yb)
        return G(x, y, CZ + (CD * f + out)) if z is None else G(x * (CW * f + out), y, z)
    # bonnet and nose
    p.soft([((0, 1.00, 1.1), (0, 0.98, 2.05), 0.36, 0.33), ((0, 0.86, 1.6), (0.42, 0.26, 0.86)), ((0, 0.98, 2.1), (0.36, 0.28, 0.2))], 'Paint', body, voxel=0.035, faces=1200, smooth=3, gloss=0.45)
    # mudguards
    for s in (-1, 1):
        p.soft([((0.74 * s, 0.68, 1.15), (0.76 * s, 0.84, 1.62), 0.17, 0.20), ((0.76 * s, 0.84, 1.62), (0.74 * s, 0.62, 2.12), 0.20, 0.17), ((0.80 * s, 0.42, 0.75), (0.78 * s, 0.60, 1.12), 0.09, 0.15)], 'Paint', body, voxel=0.032, faces=700, smooth=3, gloss=0.45)
        p.soft([((0.86 * s, 0.62, -1.95), (0.88 * s, 0.86, -1.5), 0.10, 0.13), ((0.88 * s, 0.86, -1.5), (0.86 * s, 0.62, -1.05), 0.13, 0.10)], 'Paint', body, voxel=0.032, faces=500, smooth=3, gloss=0.45)
        b(p, 0.86 * s, 0.42, -0.05, 0.28, 0.06, 1.95, 'Paint', '#2f4a4d', 0.015)
        # headlamps
        p.lathe([(0.0, 0.0), (0.09, 0.03), (0.125, 0.14), (0.13, 0.20), (0.115, 0.21)], 'Paint', body, c=G(0.66 * s, 1.00, 1.98), rot=(90, 0, 0), seg=16, caps=False, gloss=0.5)
        p.lathe([(0.114, 0.0), (0.09, 0.022), (0.0, 0.035)], 'Glass', '#cfd0bd', c=G(0.66 * s, 1.00, 2.185), rot=(90, 0, 0), seg=16, caps=False)
        p.ring(G(0.66 * s, 1.0, 2.185), 0.12, 0.012, 'Metal', STEEL, rot=(90, 0, 0), seg=16, sides=5)
        for z in (1.62, -1.5):
            wheel(p, 0.74 * s, 0.38, z, 0.38, 0.2, s)
        # side windows, handles, mirror
        p.mesh([on(s, 1.22, 0.60), on(s, 1.22, -0.10), on(s, 1.52, -0.06), on(s, 1.52, 0.46)], [(0, 1, 2, 3), (3, 2, 1, 0)], 'Glass', '#26343a', smooth=1)
        p.tube([on(s, y, z, 0.006) for y, z in ((1.19, 0.63), (1.19, -0.13), (1.545, -0.09), (1.545, 0.48), (1.19, 0.63))], 0.012, 'Paint', '#2f5257', seg=5)
        p.tube([on(s, y, z, 0.002) for y, z in ((1.12, 0.66), (0.64, 0.66), (0.60, -0.14), (1.12, -0.16))], 0.006, 'Plain', '#1b2a2c', seg=4)
        b(p, 0.835 * s, 1.05, -0.04, 0.03, 0.03, 0.13, 'Metal', STEEL, 0.006)
        rod(p, (0.76 * s, 1.20, 0.68), (0.93 * s, 1.34, 0.74), 0.010, 'Metal', STEEL, seg=5); p.lathe([(0.0, 0.0), (0.075, 0.004), (0.075, 0.018), (0.0, 0.022)], 'Metal', STEEL, c=G(0.95 * s, 1.36, 0.74), rot=(-90, 0, 0), seg=12)
        # the sides of the bed
        for y in (0.78, 0.94, 1.10):
            plank(p, 'Paint', body, (0.74 * s, y - 0.065, -2.42), (0, 0, 2.05), (0, 0.15, 0), (0.035 * s, 0, 0), 5)
        for z in (-2.35, -1.75, -1.1, -0.45):
            b(p, 0.785 * s, 0.94, z, 0.03, 0.48, 0.06, 'Paint', '#2f5257', 0.008)
        # between the guards and the bonnet
        p.soft([((0.50 * s, 0.70, 1.00), (0.50 * s, 0.72, 2.08), 0.22, 0.20)], 'Paint', body, voxel=0.04, faces=260, smooth=3, gloss=0.45)
        p.soft([((0.80 * s, 0.44, 0.85), (0.80 * s, 0.44, -0.95), 0.075, 0.075)], 'Paint', '#2f4a4d', voxel=0.035, faces=160, smooth=3)
    # windscreen, back window, roof visor
    for q in (-1, 1):
        z = [on(0, y).y for y in (1.22, 1.52)]
        p.mesh([Vector((-x * 1.0, z[i], y)) for x, y, i in ((0.02 * q, 1.22, 0), (0.60 * q, 1.22, 0), (0.55 * q, 1.52, 1), (0.02 * q, 1.52, 1))], [(0, 1, 2, 3), (3, 2, 1, 0)], 'Glass', '#2a3a40', smooth=1)
    p.tube([on(x, y) for x, y in ((-0.63, 1.195), (0.63, 1.195), (0.57, 1.55), (-0.57, 1.55), (-0.63, 1.195))], 0.013, 'Paint', '#2f5257', seg=5); p.tube([on(0, 1.195), on(0, 1.55)], 0.013, 'Paint', '#2f5257', seg=5)
    back = lambda x, y: Vector((-x, -(2 * CZ + on(0, y).y), y))
    p.mesh([back(-0.36, 1.26), back(0.36, 1.26), back(0.34, 1.50), back(-0.34, 1.50)], [(0, 1, 2, 3), (3, 2, 1, 0)], 'Glass', '#1d272b', smooth=1)
    # grille and bumper
    b(p, 0, 0.88, 2.26, 0.66, 0.40, 0.06, 'Plain', '#15181a', 0.02)
    for i in range(5):
        b(p, 0, 0.74 + i * 0.075, 2.295, 0.70 - 0.02 * abs(i - 2), 0.028, 0.03, 'Metal', '#8f959a', 0.008)
    p.tube([G(-0.92, 0.55, 2.24), G(-0.6, 0.55, 2.36), G(0.6, 0.55, 2.36), G(0.92, 0.55, 2.24)], 0.055, 'Metal', '#868c90', seg=8, smooth_path=2)
    b(p, 0, 0.60, 2.44, 0.30, 0.13, 0.01, 'Paint', '#c9c08c', 0.004)
    # frame, floor, tailgate
    for s in (-1, 1):
        b(p, 0.36 * s, 0.48, 0, 0.09, 0.12, 4.5, 'Rust', '#3b2f28')
    b(p, 0, 0.72, -1.42, 1.48, 0.05, 2.1, 'Wood', '#6b5a48'); b(p, 0, 0.92, -2.44, 1.5, 0.44, 0.045, 'Paint', '#3f6d73', 0.01); b(p, 0, 0.92, -0.38, 1.5, 0.5, 0.045, 'Paint', '#355d62', 0.01)
    p.box(G(0, 0.38, 1.62), (1.4, 0.10, 0.10), 'Rust', '#3b2f28'); p.box(G(0, 0.38, -1.5), (1.4, 0.10, 0.10), 'Rust', '#3b2f28')
    for s in (-1, 1):
        b(p, 0.82 * s, 0.70, -2.42, 0.08, 0.12, 0.06, 'Plain', '#7e1d18', 0.02)
    # its load: a spare wheel, a milk can, some straw
    p.lathe([(0.12, 0.0), (0.34, 0.0), (0.38, 0.06), (0.38, 0.13), (0.34, 0.19), (0.12, 0.19)], 'Plain', dark, c=G(-0.25, 0.75, -1.9), seg=20, rot=(4, 8, 0), gloss=0.15)
    can(p, 0.45, 0.745, -0.8); straw(p, [((-0.6 + 1.2 * chance(i, 1), 0.75, -2.3 + 1.8 * chance(i, 2)), (0, 0.4, 0)) for i in range(60)], long=0.25)
    return p


def wheel(p, x, y, z, r, wide, s, hub='#a9a48c'):
    p.lathe([(r * 0.62, -wide / 2), (r * 0.92, -wide / 2), (r, -wide * 0.32), (r, wide * 0.32), (r * 0.92, wide / 2), (r * 0.62, wide / 2)], 'Plain', lambda v: mix('#1e2022', '#5a4a38', 0.35 * max(0, rough(v, 0.12, 5))), c=G(x, y, z), rot=(0, 90, 0), seg=22, caps=False, gloss=0.12)
    p.lathe([(r * 0.62, wide * 0.44), (r * 0.5, wide * 0.10), (r * 0.26, wide * 0.18), (r * 0.2, wide * 0.32), (0.0, wide * 0.30)], 'Paint', hub, c=G(x, y, z), rot=(0, -90 if s > 0 else 90, 0), seg=18, caps=False, gloss=0.4)
    p.lathe([(r * 0.62, 0.0), (0.0, -0.01)], 'Plain', '#17191b', c=G(x - s * wide * 0.1, y, z), rot=(0, 90 if s > 0 else -90, 0), seg=14, caps=False)


def can(p, x, y, z, k=1.0):
    p.lathe([(0.15, 0.0), (0.155, 0.02), (0.155, 0.34), (0.09, 0.44), (0.085, 0.52), (0.11, 0.53), (0.11, 0.56), (0.03, 0.59), (0.0, 0.60)], 'Metal', '#8d949a', c=G(x, y, z), size=k, seg=16)
    for s in (-1, 1):
        p.ring(G(x + 0.15 * s * k, y + 0.40 * k, z), 0.045 * k, 0.010, 'Metal', '#777e84', seg=10, sides=5, rot=(90, 0, 0))


def kennel():
    p = Piece('Kennel'); p.part = 'Kennel'
    w, d, wall = 0.55, 0.70, 0.62
    for s in (-1, 1):
        for i in range(4):
            plank(p, 'Paint', shade_of('#8a3f33', i, s, spread=0.3), (w * s, 0.05 + i * wall / 4, -d), (0, 0, 2 * d), (0, wall / 4 - 0.006, 0), (-0.03 * s, 0, 0), 3)
    for s in (-1, 1):
        for i in range(8):
            x = -w + i * 2 * w / 8
            top = lambda q: 0.05 + wall + 0.42 * (1 - abs(q) / w)
            if s > 0 and abs(x + w / 8) < 0.30:  # the way in, round at the top
                q = x + w / 8
                y0 = 0.42 + math.sqrt(max(0, 0.30 ** 2 - q * q)) * 0.75
                plank(p, 'Paint', shade_of('#8a3f33', i, 7, spread=0.3), (x + 0.004, y0, d * s), (0, min(top(x), top(x + 2 * w / 8)) - y0, 0), (2 * w / 8 - 0.008, 0, 0), (0, 0, -0.03 * s))
            else:
                plank(p, 'Paint', shade_of('#8a3f33', i, 7 + s, spread=0.3), (x + 0.004, 0.05, d * s), (0, min(top(x), top(x + 2 * w / 8)) - 0.05, 0), (2 * w / 8 - 0.008, 0, 0), (0, 0, -0.03 * s), 3)
    b(p, 0, 0.04, 0, 1.1, 0.06, 1.4, 'Wood', '#2a2119'); b(p, 0, 0.35, -0.6, 0.9, 0.6, 0.02, 'Wood', '#120e0b')
    for s in (-1, 1):
        for i in range(5):
            t0, t1 = i / 5, (i + 1.15) / 5
            q = lambda t, z, o=0.0: Vector((s * (w + 0.12) * (1 - t), 0.56 + 0.56 * t + 0.03 + o, z))
            face(p, [q(t0, -d - 0.1, 0.03), q(t0, d + 0.12, 0.03), q(t1, d + 0.12), q(t1, -d - 0.1)], [(0, 1, 2, 3)], 'Wood', shade_of('#5f666b', i, s, spread=0.35), (s, 1.1, 0))
            face(p, [q(t0, d + 0.12, 0.03), q(t0, d + 0.12, -0.05), q(t1, d + 0.12, -0.05), q(t1, d + 0.12, 0.03)], [(0, 1, 2, 3)], 'Paint', CREAM, (0, 0, 1))
    b(p, 0, 0.86, d + 0.012, 0.34, 0.10, 0.015, 'Paint', CREAM)
    p.text('BUSTER', G(0, 0.86, d + 0.022), 0.085, 'Paint', '#3a2c22', deep=0.002)
    p.lathe([(0.10, 0.0), (0.12, 0.05), (0.10, 0.05), (0.08, 0.02)], 'Metal', '#7d8a90', c=G(0.75, 0.02, 0.85), seg=14, caps=False)
    return p


def bale(p, m, tint=1.0):
    stored('Custom Story Maker/Hay bale', {'Carpet': M('Hay', lambda v: kit.shade(mix(STRAW, STRAW_DARK, 0.4 + 0.8 * rough(v, 0.2, 3)), tint)), 'Paint': M('Plain', '#6d5226')}, m, into=p, thin=0.35)


def stack():
    """Round bales, three below and one on top."""
    p = Piece('Stack'); p.part = 'Stack'
    k = 1.06
    bale(p, G_at(-0.66, 0, -0.68, 0, k)); bale(p, G_at(0.68, 0, -0.64, 90, k), 0.92); bale(p, G_at(-0.64, 0, 0.68, 90, k), 0.95); bale(p, G_at(0.66, 0, 0.66, 0, k), 1.04)
    bale(p, G_at(0.05, 0.98, 0.0, 35, 0.9), 1.05)
    straw(p, [((-1.3 + 2.6 * chance(i, 1), 0.02, -1.3 + 2.6 * chance(i, 2)), (0, 0.3, 0)) for i in range(150)], long=0.25)
    return p


def G_at(x, y, z, turn, k=1.0):
    return Matrix.Translation(G(x, y, z)) @ spun(turn) @ kit.scale(k)


HIDEOUTS = (hay, crate, wardrobe, bed, tub, freezer, outhouse, truck, kennel, stack)


# ---------------------------------------------------------------- the rest

def silo(p, m):
    q = Piece('q')
    stave = lambda v: mix('#8f9192', '#5d5a52', 0.4 + 0.9 * rough(v, 1.2, 4) + 0.5 * max(0, 1 - v.z / 1.0))
    q.lathe([(2.45, i * 0.75) for i in range(13)], 'Stone', stave, seg=36, caps=False)
    for i in range(16):
        q.ring((0, 0, 0.35 + i * 0.56), 2.47, 0.025, 'Rust', '#5b4a40', seg=36, sides=5)
    q.lathe([(2.6, 8.9), (2.6, 9.05), (2.35, 9.9), (1.7, 10.7), (0.8, 11.2), (0.0, 11.35)], 'Tin', lambda v: mix('#8a949a', '#7a4a33', 0.8 * max(0, rough(v, 0.8, 9))), seg=24, caps=False, smooth=20)
    q.lathe([(0.35, 11.2), (0.35, 11.5), (0.5, 11.52), (0.0, 11.8)], 'Tin', '#7b858b', seg=12)
    # ladder in its cage, and the chute
    for s in (-0.22, 0.22):
        beam(q, (s, 0.3, 2.62), (s, 9.4, 2.62), 0.04, 0.05, IRON, 'Metal', up=(0, 0, 1), cuts=4)
    for i in range(28):
        rod(q, (-0.22, 0.6 + i * 0.32, 2.62), (0.22, 0.6 + i * 0.32, 2.62), 0.014, 'Metal', IRON, seg=5)
    for i in range(6):
        q.ring(G(0, 3.0 + i * 1.2, 2.62), 0.38, 0.015, 'Metal', IRON, seg=16, sides=4)
    plank(q, 'Tin', '#7b858b', (-1.2, 0, 2.05), (0, 8.9, 0), (0.75, 0, 0), (0, 0, 0.55), 8)
    q.bake(rays=14, reach=1.2, strong=0.6); p.merge(q, m)


def pump(p, m):
    """The wind pump: a tower and its trough. The wheel is a model of its own, since it turns."""
    q = Piece('q')
    top = 7.6
    for sx in (-1, 1):
        for sz in (-1, 1):
            beam(q, (0.62 * sx, 0, 0.62 * sz), (0.12 * sx, top, 0.12 * sz), 0.08, 0.08, '#6b6459', 'Rust', up=(sx, 0, -sz), cuts=8)
    for i in range(6):
        y0, y1 = i * top / 6, (i + 1) * top / 6
        r0, r1 = 0.62 - 0.5 * y0 / top, 0.62 - 0.5 * y1 / top
        for (ax, az), (bx, bz) in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))):
            beam(q, (ax * r0, y0, az * r0), (bx * r1, y1, bz * r1), 0.025, 0.04, '#6b6459', 'Rust'); beam(q, (ax * r1, y1, az * r1), (bx * r1, y1, bz * r1), 0.04, 0.05, '#6b6459', 'Rust')
    rod(q, (0, 0.2, 0), (0, top, 0), 0.03, 'Metal', IRON, seg=6); b(q, 0, top + 0.12, 0, 0.3, 0.28, 0.5, 'Metal', '#5e6a6e', 0.04)
    q.lathe([(0.16, 0.0), (0.16, 0.25), (0.07, 0.35), (0.06, 0.95), (0.09, 1.0), (0.09, 1.1), (0.0, 1.15)], 'Rust', '#4d5b4c', seg=14); q.tube([G(0, 0.85, 0), G(0, 0.9, 0.3), G(0, 0.72, 0.42)], 0.04, 'Rust', '#4d5b4c', seg=8, smooth_path=3)
    q.bake(rays=14, reach=0.6, strong=0.6); p.merge(q, m)


def fan():
    """The wheel of the wind pump with its tail. Turns round its own middle; faces -y."""
    p = Piece('Fan'); p.part = 'Fan'
    n = 16
    for i in range(n):
        a = 2 * math.pi * i / n
        d, s = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0))
        q = [d * 0.42 - s * 0.05, d * 1.2 - s * 0.14, d * 1.2 + s * 0.14 + Vector((0, 0, 0.13)), d * 0.42 + s * 0.05 + Vector((0, 0, 0.06))]
        col = lambda v, i=i: mix(shade_of('#a9b0b2', i, 2, spread=0.25), '#7a4a33', 0.8 * max(0, rough(v, 0.3, i)))
        p.mesh([G(*v) for v in q], [(0, 1, 2, 3), (3, 2, 1, 0)], 'Tin', col, smooth=1, gloss=0.3)
        rod(p, (0, 0, 0), tuple(d * 1.18), 0.012, 'Metal', IRON, seg=4)
    for r in (0.45, 1.05):
        p.ring((0, 0, 0), r, 0.014, 'Metal', IRON, seg=24, sides=4, rot=(90, 0, 0))
    p.lathe([(0.0, -0.08), (0.09, -0.06), (0.09, 0.06), (0.0, 0.08)], 'Metal', IRON, rot=(90, 0, 0), seg=10)
    p.part = 'Tail'
    rod(p, (0, 0, -0.1), (0, 0.05, -1.7), 0.02, 'Metal', IRON, seg=5)
    p.mesh([G(0.006 * s, y, z) for s in (1, -1) for y, z in ((-0.22, -1.15), (0.28, -1.15), (0.46, -2.0), (-0.36, -2.0))], [(0, 1, 2, 3), (7, 6, 5, 4)], 'Paint', lambda v: kit.rgb('#9d3a2c' if v.y > 1.45 else '#c9c3b2'), smooth=1)
    return p


def well(p, m):
    q = Piece('q'); stored('Custom Story Maker/Well', {'Cobble': M('Stone', '#84817a'), 'Shingles': M('Wood', '#5c4a3f'), 'Water': M('Glass', '#16222a')}, into=q); q.bake(rays=16, reach=0.7, strong=0.8); p.merge(q, m)


def tree(seed=1, tall=7.2):
    """An old oak. The leaves are little leaves, turned as if they covered a ball: that lights them softly."""
    p = Piece('Tree')
    bark = lambda v: mix('#5b4a3a', '#3b3027', 0.4 + 0.9 * rough(v, 0.25, seed))
    ends = []

    def grow(a, way, r, l, level, n):
        pts, w = [Vector(a)], Vector(way).normalized()
        for i in range(4):
            w = (w + Vector((chance(seed, n, i, 1) - 0.5, chance(seed, n, i, 2) - 0.35, chance(seed, n, i, 3) - 0.5)) * (0.35 + 0.15 * level)).normalized()
            pts.append(pts[-1] + w * l / 4)
        p.tube([G(*q) for q in pts], [r * (1 - 0.13 * i) for i in range(5)], 'Wood', bark, seg=9 if level == 0 else 6 if level == 1 else 4, caps=False)
        if level >= 2:
            ends.append((pts[-1], l)); ends.append((pts[2], l * 0.8))
            if level == 3:
                return
        kids = (5, 3, 2)[level] if level < 3 else 0
        for k in range(kids):
            t = 0.55 + 0.45 * (k + 1) / kids if level == 0 else 0.45 + 0.55 * (k + 1) / kids
            i = min(3, int(t * 4)); q = pts[i].lerp(pts[i + 1], t * 4 - i) if i < 4 else pts[4]
            a_ = 2 * math.pi * (k / kids + chance(seed, n, k, 5) * 0.6) + n
            out = Vector((math.cos(a_), 0.35 + 0.5 * chance(seed, n, k, 6), math.sin(a_)))
            grow(q, (w * 0.55 + out * 0.8), r * (0.52 - 0.04 * level), l * (0.62 + 0.1 * chance(seed, n, k, 7)), level + 1, n * 7 + k + 1)

    grow((0, -0.1, 0), (0.05, 1, 0.02), 0.36, tall * 0.42, 0, 1)
    for k in range(5):
        a = 2 * math.pi * k / 5 + 0.4
        p.tube([G(0.15 * math.cos(a), 0.55, 0.15 * math.sin(a)), G(0.42 * math.cos(a), 0.12, 0.42 * math.sin(a)), G(0.8 * math.cos(a), -0.08, 0.8 * math.sin(a))], [0.16, 0.13, 0.05], 'Wood', bark, seg=6, smooth_path=2)
    mid = Vector((0, tall * 0.68, 0))
    vs, fs, cs = [], [], []
    per = max(6, 2300 // max(1, len(ends)))
    for n, (e, l) in enumerate(ends):
        for i in range(per):
            d = Vector((chance(n, i, 1) - 0.5, (chance(n, i, 2) - 0.45) * 0.8, chance(n, i, 3) - 0.5)) * 2.0
            q = e + d
            w = Vector((chance(n, i, 4) - 0.5, chance(n, i, 5) - 0.7, chance(n, i, 6) - 0.5)).normalized()
            s = w.cross(Vector((0.2, 1, 0.3))).normalized()
            k = 0.18 + 0.13 * chance(n, i, 7)
            j = len(vs)
            vs += [q, q + w * k + s * k * 0.55, q + w * k * 2.1, q + w * k - s * k * 0.55]
            fs += [(j, j + 1, j + 2, j + 3), (j + 3, j + 2, j + 1, j)]
    col = lambda v: mix('#3d5230', '#66753c', 0.4 + 0.5 * rough(v, 1.1, seed) + 0.5 * chance(round(v.x * 5), round(v.y * 5), round(v.z * 5)) - 0.2)
    p.mesh([G(*v) for v in vs], fs, 'Leaf', col, smooth=1)
    p.bake(rays=8, reach=1.6, strong=0.75, floor=0.25)
    return p


def tractor(p, m):
    q = Piece('q')
    red = lambda v: mix(mix('#a5392a', '#6d3b2a', 1.0 * max(0, rough(v, 0.35, 4) - 0.05)), '#5a4a38', 0.4 * max(0, 0.8 - v.z))
    b(q, 0, 0.92, 0.75, 0.52, 0.52, 1.35, 'Paint', red, 0.09, gloss=0.45); b(q, 0, 0.72, 0.62, 0.34, 0.34, 1.5, 'Metal', '#3a3d40', 0.03)
    b(q, 0, 0.92, 1.45, 0.48, 0.60, 0.05, 'Paint', '#2a2c2e', 0.02)
    for i in range(7):
        b(q, -0.18 + i * 0.06, 0.92, 1.48, 0.018, 0.54, 0.02, 'Metal', '#8f959a')
    b(q, 0, 0.66, -0.35, 0.44, 0.44, 0.9, 'Metal', '#3a3d40', 0.05); q.box(G(0, 0.72, -0.72), (1.3, 0.22, 0.22), 'Metal', '#3a3d40', bevel=0.04)
    for s in (-1, 1):
        big(q, 0.70 * s, 0.72, -0.72, 0.72, 0.32, s)
        wheel(q, 0.52 * s, 0.34, 1.25, 0.34, 0.16, s, '#c9b36a')
        q.soft([((0.66 * s, 1.30, -1.2), (0.66 * s, 1.52, -0.72), 0.10, 0.10), ((0.66 * s, 1.52, -0.72), (0.66 * s, 1.28, -0.22), 0.10, 0.09)], 'Paint', red, voxel=0.04, faces=260, gloss=0.4)
        q.lathe([(0.0, 0.0), (0.07, 0.03), (0.09, 0.10)], 'Metal', '#6d7378', c=G(0.34 * s, 1.18, 1.15), rot=(90, 0, 0), seg=12, caps=False); q.lathe([(0.088, 0.0), (0.0, 0.02)], 'Glass', '#d6d2b2', c=G(0.34 * s, 1.18, 1.25), rot=(90, 0, 0), seg=12, caps=False)
    q.box(G(0, 0.36, 1.25), (0.95, 0.07, 0.09), 'Metal', '#3a3d40')
    rod(q, (0.0, 1.0, 0.2), (0.0, 1.42, -0.16), 0.022, 'Metal', IRON, seg=6); q.ring(G(0, 1.44, -0.18), 0.19, 0.017, 'Plain', '#1b1c1e', seg=20, sides=6, rot=(-38, 0, 0))
    rod(q, (0.16, 1.16, 0.95), (0.16, 1.92, 0.95), 0.035, 'Rust', '#4a3a30', seg=8); q.lathe([(0.02, 0), (0.045, 0.02), (0.02, 0.05)], 'Rust', '#4a3a30', c=G(0.16, 1.9, 0.95), seg=8)
    q.soft([((0, 1.02, -0.62), (0.22, 0.05, 0.2)), ((0, 1.16, -0.80), (0.20, 0.14, 0.05))], 'Metal', '#53585c', voxel=0.025, faces=260); rod(q, (0, 0.8, -0.55), (0, 1.0, -0.62), 0.04, 'Metal', IRON)
    q.bake(rays=18, reach=0.6, strong=0.8); p.merge(q, m)


def big(q, x, y, z, r, wide, s):
    wheel(q, x, y, z, r, wide, s, '#c9b36a')
    for i in range(20):
        for k in (-1, 1):
            a = 2 * math.pi * (i + (0.5 if k > 0 else 0)) / 20
            q.box((0, 0, 0), (wide * 0.52, 0.06, 0.05), 'Plain', '#242628', m=None) if False else None
            c, d = math.cos(a), math.sin(a)
            u = Vector((k * wide * 0.25, d * r, c * r))
            q.mesh([G(x + u.x + dx * wide * 0.24, y + (r + h) * math.sin(a + da + 0.16 * dx * k), z + (r + h) * math.cos(a + da + 0.16 * dx * k)) for h in (-0.01, 0.045) for da, dx in ((-0.04, -1), (0.04, -1), (0.04, 1), (-0.04, 1))],
                   [(4, 5, 6, 7), (7, 6, 5, 4), (0, 1, 5, 4), (4, 5, 1, 0), (2, 3, 7, 6), (6, 7, 3, 2)], 'Plain', '#242628', smooth=1, gloss=0.12)


def sofa(p, m):
    q = Piece('q'); stored('Hotel Game/Sofa', {'VelvetCoral': M('Cloth', '#7f4a3c'), 'Cushion': M('Cloth', '#cbbd9d'), 'VelvetMustard': M('Cloth', '#b08a3c'), 'Brass': M('Wood', '#4a3527')}, into=q); q.bake(rays=16, reach=0.4, strong=0.8); p.merge(q, m)


def table(p, m):
    q = Piece('q')
    for i in range(5):
        plank(q, 'Wood', shade_of('#7b5f45', i, 1, spread=0.25), (-0.8, 0.72, -0.52 + i * 0.208), (1.6, 0, 0), (0, 0, 0.2), (0, 0.035, 0), 4, gloss=0.35)
    for sx in (-1, 1):
        for sz in (-1, 1):
            beam(q, (0.70 * sx, 0, 0.42 * sz), (0.70 * sx, 0.72, 0.42 * sz), 0.07, 0.07, '#5a4433', up=(1, 0, 0), cuts=2)
    b(q, 0, 0.66, 0, 1.4, 0.09, 0.86, 'Wood', '#5a4433')
    for x, z, t in ((-0.3, 0.5, 200), (0.95, 0.05, 95)):
        stored('Forest Horror/Kitchen chair', {'Phantom worn': M('Paint', '#6f7a66'), 'Phantom wood': M('Wood', '#5a4433')}, G_at(x, 0, z + 0.1 if x < 0 else z, t), into=q)
    # supper, left standing
    for x, z in ((-0.35, 0.22), (0.45, 0.05)):
        q.lathe([(0.0, 0.0), (0.09, 0.004), (0.13, 0.02), (0.125, 0.024), (0.085, 0.010), (0.0, 0.008)], 'Plain', '#d6d2c2', c=G(x, 0.755, z), seg=18, gloss=0.7)
        q.lathe([(0.035, 0), (0.038, 0.09), (0.034, 0.09), (0.03, 0.01)], 'Plain', '#8d4a3a', c=G(x + 0.2, 0.755, z - 0.12), seg=12, caps=False, gloss=0.6)
    q.lathe([(0.055, 0.0), (0.06, 0.02), (0.06, 0.16), (0.022, 0.23), (0.022, 0.29), (0.0, 0.29)], 'Glass', '#39503a', c=G(0.05, 0.755, -0.12), seg=14)
    q.bake(rays=16, reach=0.4, strong=0.8); p.merge(q, m)


def simple(path, looks, reach=0.4, m0=None):
    def make(p, m):
        q = Piece('q'); stored(path, looks, m0, into=q); q.bake(rays=16, reach=reach, strong=0.8); p.merge(q, m)
    return make


stove = simple('Custom Story Maker/Stove', {'Paint E9': M('Plain', '#cfccbd'), 'Glow': M('Plain', '#2a2a2c')})
cart = simple('Custom Story Maker/Cart', dict(OLD, Carpet=M('Hay', STRAW)))
barrel_ = simple('Custom Story Maker/Barrel', {'Planks': M('Wood', '#7a6048'), 'Metallic': M('Rust', '#54453b')})
clock = simple('Space Game/Grandfather clock', {'Dark Wood': M('Wood', '#4a3224'), 'Paint': M('Plain', '#d8cfae')})
rocker = simple('Space Game/Rocking chair', {'Wood': M('Wood', '#6b4c35'), 'Fabric': M('Cloth', '#5f7a72')})
sink = simple('Custom Story Maker/Bathroom sink', {'Paint': M('Plain', '#cfccc0')})
fridge = simple('Custom Story Maker/Fridge', {'Paint D5': M('Paint', '#b9c4b4'), 'Paint E4': M('Paint', '#c5cfbf')})
bale_ = lambda p, m: one(p, m, lambda q: (bale(q, None), straw(q, [((-0.8 + 1.6 * chance(i, 1), 0.02, -0.8 + 1.6 * chance(i, 2)), (0, 0.3, 0)) for i in range(60)])))


def one(p, m, make, reach=0.4):
    q = Piece('q'); make(q); q.bake(rays=16, reach=reach, strong=0.8); p.merge(q, m)


def barrel(p, m):
    barrel_(p, m)
    stored('Space Game/Radio', {'Wood': M('Wood', '#7f4f33'), 'Paint': M('Plain', '#cdbf97')}, m @ Matrix.Translation((0, 0.02, 1.0)) @ kit.turn(0, 0, 20) @ kit.scale(0.9), into=p)


def tv(p, m):
    stored('Forest Horror/Old television', {'Phantom rubber': M('Plain', '#1a1a1b'), 'Phantom wood': M('Wood', '#5f432f'), 'Phantom chrome': M('Metal', STEEL), 'Phantom brass': M('Metal', '#9a7a42'), 'Phantom black': M('Plain', '#111214'), 'TV static': M('Glow', '#000001')}, m @ kit.scale(0.8), into=p)


def bench(p, m):
    def make(q):
        for i in range(3):
            plank(q, 'Wood', shade_of('#80664c', i, 4, spread=0.3), (-1.3, 0.86, -0.34 + i * 0.23), (2.6, 0, 0), (0, 0, 0.222), (0, 0.06, 0), 6)
        for x in (-1.15, 0, 1.15):
            for z in (-0.26, 0.26):
                beam(q, (x, 0, z), (x, 0.86, z), 0.09, 0.09, BOARD_DARK, up=(1, 0, 0), cuts=2)
        b(q, 0, 0.28, 0, 2.4, 0.04, 0.55, 'Wood', BOARD_DARK)
        stored('Space Game/Toolbox', {'Accent': M('Metal', STEEL), 'Paint': M('Paint', '#8e3a2c'), 'Wood': M('Wood', '#a5814f')}, G_at(-0.6, 0.92, 0, 15), into=q)
        b(q, 0.75, 1.0, -0.05, 0.16, 0.15, 0.3, 'Metal', '#4d5b66', 0.02); b(q, 0.75, 1.0, 0.18, 0.18, 0.12, 0.05, 'Metal', '#4d5b66', 0.01); rod(q, (0.75, 0.98, 0.2), (0.75, 0.98, 0.42), 0.014, 'Metal', STEEL)
        for i, x in enumerate((-0.9, -0.3, 0.35, 0.9)):
            can(q, x, 0.31, 0.02, 0.6) if i % 2 else q.lathe([(0.12, 0), (0.12, 0.26), (0.0, 0.265)], 'Paint', ('#8a7a3a', '#3f6d73')[i // 2], c=G(x, 0.31, 0.02), seg=14)
    one(p, m, make)


def trough(p, m):
    def make(q):
        tin = lambda v: mix('#7f8a90', '#7a4a33', 0.9 * max(0, rough(v, 0.3, 5)))
        plank(q, 'Tin', tin, (-1.2, 0.12, 0.38), (2.4, 0, 0), (0, 0.45, 0.02), (0, 0, -0.02), 6); plank(q, 'Tin', tin, (-1.2, 0.12, -0.38), (2.4, 0, 0), (0, 0.45, -0.02), (0, 0, 0.02), 6)
        for x in (-1.2, 1.18):
            plank(q, 'Tin', tin, (x, 0.12, -0.38), (0, 0, 0.76), (0, 0.45, 0), (0.02, 0, 0), 2)
        b(q, 0, 0.14, 0, 2.38, 0.03, 0.74, 'Tin', tin); b(q, 0, 0.48, 0, 2.36, 0.01, 0.74, 'Glass', '#1c2a30')
        for x in (-0.9, 0.9):
            b(q, x, 0.07, 0, 0.1, 0.14, 0.8, 'Wood', BOARD_DARK)
        q.tube([G(-1.2, 0.57, 0.4), G(1.2, 0.57, 0.4), G(1.2, 0.57, -0.4), G(-1.2, 0.57, -0.4), G(-1.2, 0.57, 0.4)], 0.018, 'Tin', '#8a949a', seg=5)
    one(p, m, make)


def scarecrow(p, m):
    def make(q):
        beam(q, (0, -0.1, 0), (0, 2.0, 0), 0.07, 0.07, BOARD, up=(1, 0, 0), cuts=4); beam(q, (-0.85, 1.52, 0), (0.85, 1.55, 0), 0.06, 0.06, BOARD)
        shirt = lambda v: mix('#5c6d7a', '#3c4954', 1.0 if (math.floor(v.x / 0.09) % 2) != (math.floor(v.z / 0.09) % 2) else 0.0)
        q.soft([((0, 1.28, 0.02), (0.24, 0.36, 0.15)), ((0.15, 1.5, 0.02), (0.72, 1.5, 0.0), 0.09, 0.08), ((-0.15, 1.5, 0.02), (-0.72, 1.46, 0.0), 0.09, 0.08), ((0, 0.92, 0.02), (0.22, 0.2, 0.15))], 'Cloth', shirt, voxel=0.03, faces=900, smooth=3)
        q.soft([((0, 1.83, 0.02), (0.135, 0.16, 0.135))], 'Cloth', '#b59c6d', voxel=0.02, faces=300)
        for s in (-1, 1):
            for d in (-1, 1):
                beam(q, (0.05 * s - 0.022, 1.86 - 0.022 * d, 0.152), (0.05 * s + 0.022, 1.86 + 0.022 * d, 0.152), 0.008, 0.008, '#1c1512')
        q.tube([G(-0.06, 1.76, 0.140), G(-0.02, 1.745, 0.15), G(0.03, 1.75, 0.15), G(0.065, 1.775, 0.138)], 0.005, 'Plain', '#1c1512', seg=4)
        q.lathe([(0.27, 0.0), (0.24, 0.015), (0.135, 0.02), (0.12, 0.15), (0.06, 0.18), (0.0, 0.175)], 'Hay', '#a5854a', c=G(0, 1.93, 0.0), rot=(6, 7, 0), seg=18, caps=False, wave=lambda a, t: 1 + 0.06 * math.sin(a * 3))
        straw(q, [((s * 0.76, 1.49, 0), (s, 0, 0)) for s in (-1, 1) for _ in range(16)] + [((0.18 * math.cos(i), 0.78, 0.12 * math.sin(i)), (0, -1, 0)) for i in range(26)], long=0.3)
    one(p, m, make)


def rack(p, m):
    """Tools along a wall."""
    def make(q):
        for y in (0.55, 1.35):
            beam(q, (-1.0, y, -0.2), (1.0, y, -0.2), 0.05, 0.12, BOARD)
        for i, x in enumerate((-0.8, -0.45, -0.1, 0.3, 0.7)):
            rod(q, (x, 0.05, -0.02), (x + 0.02, 1.62, -0.15), 0.017, 'Wood', shade_of('#9a7b57', i, spread=0.3), seg=6)
            if i in (0, 3):
                for k in range(4):
                    q.tube([G(x - 0.09 + k * 0.06, 1.68, -0.15), G(x - 0.09 + k * 0.06, 1.86, -0.12), G(x - 0.09 + k * 0.06, 2.0, -0.15)], 0.006, 'Metal', IRON, seg=4)
                rod(q, (x - 0.1, 1.67, -0.15), (x + 0.1, 1.67, -0.15), 0.01, 'Metal', IRON, seg=5)
            elif i in (1, 4):
                q.box(G(x, 0.18, 0.0), (0.21, 0.02, 0.28), 'Rust', '#5b5550', bevel=0.008)
            else:
                q.box(G(x, 1.68, -0.12), (0.5, 0.03, 0.05), 'Wood', '#7b6248')
                for k in range(8):
                    rod(q, (x - 0.22 + k * 0.063, 1.68, -0.12), (x - 0.22 + k * 0.063, 1.62, -0.06), 0.005, 'Metal', IRON, seg=4)
        q.tube([G(0.95 + 0.17 * math.cos(a), 1.15 + 0.2 * math.sin(a), -0.12 + 0.004 * k) for k in range(3) for a in np.linspace(0, 6.1, 14)], 0.012, 'Cloth', '#a58d62', seg=5)
    one(p, m, make)


def pole(p, m):
    def make(q):
        beam(q, (0, -0.2, 0), (0, 7.2, 0), 0.2, 0.2, BOARD_DARK, up=(1, 0, 0), cuts=8)
        rod(q, (0, 6.9, 0), (0, 7.05, 0.85), 0.03, 'Metal', IRON, seg=6)
        q.lathe([(0.09, 0.09), (0.22, 0.0), (0.24, 0.0), (0.10, 0.12), (0.04, 0.16)], 'Tin', '#7f8a8f', c=G(0, 6.88, 0.85), seg=16, caps=False); q.ball(G(0, 6.9, 0.85), 0.085, 'Glow', '#cfeee2', seg=10)
        b(q, 0.12, 1.5, 0, 0.1, 0.3, 0.2, 'Metal', '#7f8a8f', 0.01)
    one(p, m, make)


THINGS = {'Silo': silo, 'Pump': pump, 'Well': well, 'Tractor': tractor, 'Sofa': sofa, 'Table': table, 'Stove': stove, 'Bench': bench, 'Trough': trough, 'Bale': bale_, 'Scarecrow': scarecrow, 'Cart': cart, 'Rack': rack,
          'Barrel': barrel, 'TvStand': tv, 'Fridge': fridge, 'Clock': clock, 'Sink': sink, 'Rocker': rocker, 'Pole': pole}


def yard_():
    """Everything of FARM's list, where it stands; the trees are the same one, turned."""
    p = Piece('Yard'); p.part = 'Yard'
    fences(p)
    p.bake(rays=8, reach=0.5, strong=0.6)
    oaks = [tree(1), tree(5, 6.4)]
    n = 0
    for t in FARM['things']:
        m = put(t['at'][0], t['at'][1], t['turn'])
        x, z = t['at']
        inside = next((h.name for h in HOUSES if h.x0 < x < h.x1 and h.z0 < z < h.z1), None)
        p.part = {'BARN': 'BarnThings', 'FARMHOUSE': 'HouseThings', 'SHED': 'ShedThings'}.get(inside, 'Yard')
        if inside:
            m = Matrix.Translation((0, 0, 0.045 if inside == 'FARMHOUSE' else 0.03)) @ m
        if t['what'] == 'Tree':
            p.merge(oaks[n % 2], m @ kit.scale(0.95 + 0.12 * (n % 3)), part='Trees')
            n += 1
        else:
            q = Piece('T'); THINGS[t['what']](q, m); p.merge(q, Matrix.Identity(4), part=p.part)
    return p


def props():
    p = Piece('Props')
    for make in HIDEOUTS:
        q = make()
        q.bake(rays=20, reach=0.5, strong=0.8)
        p.merge(q, Matrix.Identity(4))
    q = gun(); q.bake(rays=16, reach=0.06, strong=0.6); p.merge(q, Matrix.Identity(4))
    q = torch(); q.bake(rays=16, reach=0.05, strong=0.6); p.merge(q, Matrix.Identity(4))
    q = fan(); p.merge(q, Matrix.Identity(4))
    return p


def gun():
    """The shotgun: the middle of its grip at (0, 0, 0), barrels along +z of the game (-y here). The model is a toy's: made slimmer and shorter."""
    p = Piece('Gun'); p.part = 'Gun'
    stored('Top-Down Arena/Double Barrel', {'Metal': M('Metal', '#4a4f55'), 'Satin': M('Metal', '#7d6a4a'), 'Gloss': M('Wood', '#6d4327')}, Matrix.Diagonal((0.62, 0.72, 0.72, 1)) @ Matrix.Translation((0, -0.24, -0.08)), into=p)
    return p


def torch():
    """The farmer's torch: held at (0, 0, 0), shines along -y."""
    p = Piece('Torch'); p.part = 'Torch'
    p.lathe([(0.0, -0.10), (0.018, -0.10), (0.021, -0.095), (0.021, 0.055), (0.030, 0.085), (0.036, 0.09), (0.036, 0.115), (0.031, 0.116), (0.029, 0.104)], 'Metal', '#8f959a', rot=(90, 0, 0), seg=18, caps=False)
    p.lathe([(0.030, 0.108), (0.0, 0.106)], 'Glow', '#fff2cf', rot=(90, 0, 0), seg=16, caps=False)
    p.ring((0, -0.0, 0), 0.0215, 0.002, 'Plain', '#1b1c1e', rot=(90, 0, 0), seg=16, sides=4); p.box((0, -0.035, 0.022), (0.012, 0.03, 0.008), 'Plain', '#9d2f22', bevel=0.003)
    return p
