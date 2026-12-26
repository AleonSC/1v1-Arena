"""The plastic soldiers, one mould for each pose: python3 men.py [picture|NAME] draws them, export.py writes them.

Life-size here. They are cast in one piece, like the real ones: thick limbs, soft edges and an oval base.
"""
from base import *

VOXEL, FACES = 0.0155, 3400


def figure(m, hip, chest, head, look, hands, elbows, feet, knees, toes, pack=None, helmet=True, twist=0, extra=()):
    """hip, chest, head: middles. look: which way the face points. hands, elbows, feet, knees, toes: right, then left; elbows and knees only
    say which way they bend, toes which way the feet point."""
    hip, chest, head = Vector(hip), Vector(chest), Vector(head)
    look = Vector(look).normalized(); up = (chest - hip).normalized()
    side = Vector((-math.cos(math.radians(twist)), -math.sin(math.radians(twist)), 0))  # towards his right shoulder
    side = (side - up * side.dot(up)).normalized(); front = up.cross(side) if up.cross(side).dot(look) > 0 else -up.cross(side)
    hs = Vector((-1, 0, 0)); hs = (hs - up * hs.dot(up) * 0.5).normalized()
    s = []
    # The jacket, with its skirt.
    s += [(hip, (0.165, 0.135, 0.13)), (hip - up * 0.07, chest - up * 0.02, 0.158, 0.15), (chest + up * 0.02 + side * 0.07, 0.135), (chest + up * 0.02 - side * 0.07, 0.135), (hip - up * 0.10, hip + up * 0.02, 0.172, 0.150)]
    neck = chest + up * 0.17
    s += [(neck - up * 0.03, head - up * 0.02, 0.078, 0.066), (neck, 0.095)]
    # The belt, and what hangs on it.
    waist = hip + up * 0.075
    for k in range(10):
        a = k * math.pi / 5; s.append((waist + (side * math.cos(a) * 0.158 + front * math.sin(a) * 0.148), 0.034))
    for k in (-1, 1): s += [(waist + front * 0.135 + side * k * 0.085 - up * 0.01, (0.05, 0.035, 0.055)), (waist + side * k * 0.17 - front * 0.02 - up * 0.05, (0.045, 0.05, 0.07))]
    for sh, hand, elbow in ((side, hands[0], elbows[0]), (-side, hands[1], elbows[1])):
        a = chest + up * 0.095 + sh * 0.185
        e, h = bend(a, hand, 0.27, 0.27, elbow)
        s += [(a, 0.088), (a, e, 0.080, 0.064), (e, h, 0.066, 0.050), (h, 0.062), (h - (h - e).normalized() * 0.07, h - (h - e).normalized() * 0.04, 0.062, 0.062)]
        # Straps over the shoulders.
        s += [(chest + up * 0.135 + sh * 0.095 + front * 0.03, waist + front * 0.135 + sh * 0.085, 0.034, 0.03)]
    for sh, foot, knee, toe in ((hs, feet[0], knees[0], toes[0]), (-hs, feet[1], knees[1], toes[1])):
        a = hip - up * 0.05 + sh * 0.085
        k, f = bend(a, foot, 0.44, 0.45, knee)
        toe = Vector(toe).normalized(); shin = (f - k).normalized(); down = (shin - toe * shin.dot(toe)).normalized()
        s += [(a, k, 0.112, 0.080), (k, f, 0.082, 0.066), (k + (f - k) * 0.45, f - (f - k) * 0.25, 0.086, 0.074), (f, 0.074)]  # trousers tucked into his boots
        s += [(f + down * 0.045 - toe * 0.04, f + down * 0.045 + toe * 0.125, 0.056, 0.054), (f + down * 0.065 + toe * 0.04, (0.05, 0.05, 0.05))]
    # A face with not much in it.
    r = look.cross(Vector((0, 0, 1))).normalized() if abs(look.z) < 0.95 else side; hu = r.cross(look).normalized()
    s += [(head, (0.100, 0.100, 0.115)), (head + look * 0.045 - hu * 0.065, 0.066), (head + look * 0.098 - hu * 0.012, head + look * 0.108 - hu * 0.034, 0.018, 0.024), (head + look * 0.082 + hu * 0.018 - r * 0.04, head + look * 0.082 + hu * 0.018 + r * 0.04, 0.026, 0.026),
          (head + look * 0.088 - hu * 0.068, (0.032, 0.022, 0.014))]
    s += [(head + r * k * 0.098 - hu * 0.015, (0.02, 0.028, 0.036)) for k in (-1, 1)]
    if helmet:
        q = Matrix((r, look, hu)).transposed().to_euler(); q = tuple(math.degrees(v) for v in q)
        s += [(head + hu * 0.045 - look * 0.008, (0.150, 0.168, 0.128), q), (head + hu * 0.028 - look * 0.005, (0.172, 0.196, 0.034), q)]
        s += [(head + r * k * 0.108 + hu * 0.02, head + look * 0.07 - hu * 0.115, 0.014, 0.014) for k in (-1, 1)]
    b = chest - front * 0.19 - up * 0.02
    if pack == 'pack':
        for k in (-1, 1): s += [(b + side * k * 0.065 - up * 0.10, b + side * k * 0.065 + up * 0.07, 0.085, 0.080)]
        s += [(b + up * 0.17 - side * 0.17, b + up * 0.17 + side * 0.17, 0.056, 0.056)]  # his blanket
    if pack == 'box':
        for k in (-1, 1):
            for j in (-1, 1): s += [(b + side * k * 0.09 + up * j * 0.11, 0.07)]
        s += [(b - up * 0.10 - side * 0.08, b + up * 0.10 - side * 0.08, 0.075, 0.075), (b - up * 0.10 + side * 0.08, b + up * 0.10 + side * 0.08, 0.075, 0.075), (b + side * 0.12 + up * 0.15, b + side * 0.12 + up * 0.42, 0.016, 0.013)]
    if pack == 'rockets':
        for k in (-1, 0, 1): s += [(b + side * k * 0.085 - up * 0.16, b + side * k * 0.085 + up * 0.20, 0.044, 0.044), (b + side * k * 0.085 + up * 0.20, b + side * k * 0.085 + up * 0.27, 0.044, 0.012)]
        s += [(b - side * 0.12 - up * 0.04, b + side * 0.12 - up * 0.04, 0.056, 0.056)]
    s += list(extra)
    m.add_mesh(kit.melt(s, VOXEL, 5, FACES), 'Toy', (1, 1, 1), smooth=80)


def base(m, x=0.40, y=0.47, off=(0, 0), low=-0.035):
    """What they stand on: a flat oval, not quite even."""
    out = []
    for i in range(30):
        a = i * math.pi / 15; w = 1 + 0.035 * math.sin(3 * a + 1) + 0.02 * math.sin(5 * a)
        out.append((off[0] + math.cos(a) * x * w, off[1] + math.sin(a) * y * w))
    m.slab(out, 0.055, 'Toy', (1, 1, 1), move(z=low), bevel=0.016, smooth=50)


def along(a, b, roll=0):
    """Turns a model that lies along -y so that it goes from a to b."""
    d = (Vector(b) - Vector(a)).normalized()
    return Matrix.Translation(Vector(a)) @ d.to_track_quat('-Y', 'Z').to_matrix().to_4x4() @ turn(y=roll)


def rifle(m, grip, muzzle, roll=0):
    """grip: where his right hand is. Thick, or it would break off."""
    m.place = along(grip, muzzle, roll); T, W = 'Toy', (1, 1, 1)
    m.box((0, 0.17, -0.025), (0.052, 0.24, 0.10), T, W, 0.016, rot=(-7, 0, 0)); m.box((0, -0.02, 0.012), (0.056, 0.20, 0.075), T, W, 0.014)
    m.box((0, -0.20, 0.004), (0.060, 0.24, 0.062), T, W, 0.016); m.cyl((0, -0.42, 0.014), 0.019, 0.30, T, W, seg=12, rot=(90, 0, 0)); m.cyl((0, -0.58, 0.014), 0.026, 0.05, T, W, seg=12, rot=(90, 0, 0))
    m.box((0, -0.06, -0.075), (0.040, 0.065, 0.12), T, W, 0.010, rot=(10, 0, 0)); m.box((0, 0.02, 0.062), (0.022, 0.05, 0.032), T, W, 0.006); m.box((0, -0.54, 0.045), (0.014, 0.03, 0.04), T, W, 0.004)
    m.cyl((0, 0.06, -0.05), 0.022, 0.10, T, W, seg=10, rot=(18, 0, 0)); m.place = Matrix.Identity(4)


def bazooka(m, grip, muzzle):
    m.place = along(grip, muzzle); T, W = 'Toy', (1, 1, 1)
    m.lathe([(0.050, -0.72), (0.066, -0.66), (0.066, 0.52), (0.105, 0.60), (0.108, 0.63), (0.07, 0.63), (0.05, 0.50)], T, W, (0, 0, 0.115), 18, (-90, 0, 0), caps=True)
    for y in (-0.52, -0.1, 0.36): m.ring((0, y, 0.115), 0.066, 0.013, T, W, 18, 6, (90, 0, 0))
    m.box((0, 0.0, 0.03), (0.034, 0.05, 0.13), T, W, 0.010); m.box((0, -0.24, 0.03), (0.034, 0.05, 0.13), T, W, 0.010); m.box((0.085, -0.30, 0.17), (0.02, 0.06, 0.09), T, W, 0.006); m.place = Matrix.Identity(4)


def detector(m, grip, plate):
    T, W = 'Toy', (1, 1, 1); g, p = Vector(grip), Vector(plate); back = g + (g - p).normalized() * 0.22
    m.tube([back, g, p + Vector((0, 0, 0.05))], 0.022, T, W, seg=10); m.cyl(p, 0.20, 0.045, T, W, seg=26, bevel=0.014); m.ring(p + Vector((0, 0, 0.022)), 0.135, 0.017, T, W, 24, 6)
    m.box(tuple(g + (p - g) * 0.16), (0.09, 0.10, 0.075), T, W, 0.014, rot=(30, 0, 0))


# ---------------------------------------------------------------- the riflemen

def RifleRun(left=False):
    m = Model('RifleRun')
    a, b = ((0.10, -0.36, 0.13), (-0.10, 0.46, 0.34)) if left else ((-0.10, -0.36, 0.13), (0.10, 0.46, 0.34))
    feet = (b, a) if left else (a, b)
    # Feet are right, then left: the one in front stands flat, the other one is on its way.
    toes = ((0, -0.55, -0.85), (0, -1, 0)) if left else ((0, -1, 0), (0, -0.55, -0.85))
    r, l = Vector((-0.17, -0.20, 0.99)), Vector((0.13, -0.33, 1.14))
    figure(m, (0, 0.02, 0.86), (0, -0.13, 1.17), (0, -0.21, 1.46), (0, -1, -0.10), (r, l), ((-0.6, 0.6, 0.9), (0.7, -0.1, 0.7)), feet, ((0, -2, 0.6), (0, -2, 0.6)), toes, 'pack', twist=-16)
    rifle(m, r + Vector((0.0, -0.01, 0.01)), l + (l - r).normalized() * 0.30 + Vector((0, 0, 0.02))); base(m, 0.38, 0.52, (0, 0.03)); return m


def RifleRun0(): return RifleRun(False)
def RifleRun1(): return RifleRun(True)


def RifleAim():
    m = Model('RifleAim'); r, l = Vector((-0.10, -0.24, 1.33)), Vector((-0.045, -0.50, 1.35))
    figure(m, (0, 0.05, 0.88), (0, 0.0, 1.21), (-0.045, -0.055, 1.50), (0.0, -1, -0.06), (r, l), ((-0.9, 0.1, 1.05), (0.35, -0.35, 0.8)), ((-0.17, 0.30, 0.13), (0.13, -0.22, 0.13)), ((-0.35, -2, 0.6), (0.3, -2, 0.6)), ((-0.45, -1, 0), (0.1, -1, 0)), 'pack', twist=24)
    rifle(m, r, (-0.045, -1.2, 1.385)); base(m, 0.40, 0.50, (0, 0.03)); return m


def RifleKneel():
    m = Model('RifleKneel'); r, l = Vector((-0.10, -0.25, 0.86)), Vector((-0.045, -0.52, 0.88))
    figure(m, (0, 0.12, 0.44), (0, 0.0, 0.76), (-0.045, -0.06, 1.04), (0.0, -1, -0.04), (r, l), ((-0.9, 0.1, 0.6), (0.3, -0.4, 0.2)), ((-0.12, 0.42, 0.13), (0.13, -0.24, 0.13)), ((-0.2, -0.6, -1.6), (0.25, -2, 1.4)), ((0, -0.5, -0.9), (0, -1, 0)), 'pack', twist=20)
    rifle(m, r, (-0.045, -1.2, 0.905)); base(m, 0.38, 0.54, (0, 0.06)); return m


def RifleThrow():
    m = Model('RifleThrow'); r, l = Vector((-0.40, 0.26, 1.60)), Vector((0.30, -0.42, 1.36))
    figure(m, (0, 0.03, 0.88), (0, 0.06, 1.21), (0.02, 0.0, 1.50), (0.12, -1, 0.10), (r, l), ((-0.9, 0.5, 1.1), (0.7, 0.1, 0.9)), ((-0.16, 0.36, 0.13), (0.14, -0.30, 0.13)), ((-0.3, -2, 0.6), (0.3, -2, 0.7)), ((-0.6, -1, 0), (0.1, -1, 0)), 'pack', twist=38)
    m.ball(tuple(r + Vector((0, 0.01, 0.085))), (0.062, 0.062, 0.075), 'Toy', (1, 1, 1), 14); m.cyl(tuple(r + Vector((0, 0.01, 0.165))), 0.026, 0.04, 'Toy', (1, 1, 1), seg=10)
    m.box((0.02, 0.27, 1.20), (0.05, 0.05, 0.80), 'Toy', (1, 1, 1), 0.014, rot=(8, 24, 0))  # his rifle, over his back
    base(m, 0.40, 0.52, (0, 0.03)); return m


# ---------------------------------------------------------------- the one with the mine detector

def Sweeper(k):
    m = Model('Sweeper'); r, l = Vector((-0.15, -0.26, 0.98)), Vector((0.09, -0.40, 0.88)); s = -0.24 if k == 0 else 0.24
    feet = [((-0.12, -0.26, 0.13), (0.12, 0.30, 0.17)), ((-0.12, 0.30, 0.17), (0.12, -0.26, 0.13))][k]; toes = [((0, -1, 0), (0, -0.85, -0.5)), ((0, -0.85, -0.5), (0, -1, 0))][k]
    phones = [((-0.115, -0.115, 1.42), 0.052), ((0.115, -0.115, 1.42), 0.052)]
    figure(m, (0, 0.05, 0.88), (0, -0.05, 1.20), (0, -0.14, 1.46), (s * 0.5, -1, -0.62), (r, l), ((-0.7, 0.5, 0.9), (0.8, 0.0, 0.8)), feet, ((0, -2, 0.6), (0, -2, 0.6)), toes, 'box', extra=phones)
    detector(m, (r + l) / 2, (s, -0.98, 0.05)); base(m, 0.40, 0.48, (0, 0.02)); return m


def Sweeper0(): return Sweeper(0)
def Sweeper1(): return Sweeper(1)


# ---------------------------------------------------------------- the ones with the bazookas

def RocketRun(k):
    m = Model('RocketRun'); r, l = Vector((-0.20, -0.20, 1.20)), Vector((-0.13, -0.42, 1.24))
    feet = [((-0.10, -0.34, 0.13), (0.10, 0.44, 0.32)), ((-0.10, 0.44, 0.32), (0.10, -0.34, 0.13))][k]; toes = [((0, -1, 0), (0, -0.6, -0.8)), ((0, -0.6, -0.8), (0, -1, 0))][k]
    figure(m, (0, 0.03, 0.85), (0, -0.08, 1.16), (0.05, -0.15, 1.45), (0.05, -1, -0.05), (r, l), ((-0.8, 0.3, 0.7), (0.5, -0.4, 0.6)), feet, ((0, -2, 0.6), (0, -2, 0.6)), toes, 'rockets')
    bazooka(m, r + Vector((-0.01, 0, 0.055)), l + Vector((-0.09, -0.8, 0.14))); base(m, 0.38, 0.52, (0, 0.03)); return m


def RocketRun0(): return RocketRun(0)
def RocketRun1(): return RocketRun(1)


def RocketAim():
    m = Model('RocketAim'); r, l = Vector((-0.17, -0.22, 0.83)), Vector((-0.13, -0.46, 0.85))
    figure(m, (0, 0.12, 0.44), (0, 0.02, 0.76), (0.0, -0.06, 1.06), (0.0, -1, 0.0), (r, l), ((-0.8, 0.1, 0.3), (0.4, -0.4, 0.2)), ((-0.14, 0.42, 0.13), (0.14, -0.26, 0.13)), ((-0.25, -0.6, -1.6), (0.25, -2, 1.4)), ((0, -0.5, -0.9), (0, -1, 0)), 'rockets', twist=8)
    bazooka(m, r + Vector((0, 0, 0.09)), (-0.15, -1.2, 0.98)); base(m, 0.40, 0.56, (0, 0.05)); return m


# ---------------------------------------------------------------- the crawlers

def Crawl(k):
    m = Model('Crawl'); f = 1 if k == 0 else -1
    r, l = Vector((-0.24, -0.56 - 0.13 * f, 0.15)), Vector((0.24, -0.56 + 0.13 * f, 0.15))
    feet = ((-0.30, 0.86 - 0.24 * f, 0.09), (0.30, 0.86 + 0.24 * f, 0.09))
    figure(m, (0, 0.24, 0.17), (0, -0.09, 0.245), (0, -0.36, 0.40), (0, -1, 0.10), (r, l), ((-0.9, -0.2, 0.0), (0.9, -0.2, 0.0)), feet, ((-1.4, 0.3, 0.1), (1.4, 0.3, 0.1)), ((-0.6, 0.8, -0.1), (0.6, 0.8, -0.1)), None)
    rifle(m, (-0.10, -0.66, 0.23), (0.55, -0.80, 0.25), 0); base(m, 0.40, 0.82, (0, 0.12)); return m


def Crawl0(): return Crawl(0)
def Crawl1(): return Crawl(1)


def CrawlAim():
    m = Model('CrawlAim'); r, l = Vector((-0.09, -0.50, 0.27)), Vector((-0.02, -0.72, 0.25))
    figure(m, (0, 0.24, 0.16), (0, -0.09, 0.225), (-0.03, -0.33, 0.40), (0, -1, 0.0), (r, l), ((-0.8, -0.35, 0.0), (0.7, -0.4, 0.0)), ((-0.30, 0.98, 0.09), (0.32, 0.98, 0.09)), ((-0.5, 0.5, 0.1), (0.5, 0.5, 0.1)), ((-0.7, 0.7, -0.1), (0.7, 0.7, -0.1)), None)
    rifle(m, r + Vector((0, 0, 0.015)), (-0.03, -1.5, 0.305)); base(m, 0.42, 0.84, (0, 0.12)); return m


# ---------------------------------------------------------------- what the lamp leaves of them

def Puddle():
    m = Model('Puddle'); out = []
    s = [((0, 0, 0.0), (0.46, 0.50, 0.075)), ((0.36, 0.22, 0.0), (0.24, 0.20, 0.05)), ((-0.34, -0.28, 0.0), (0.26, 0.22, 0.05)), ((-0.36, 0.32, 0.0), (0.15, 0.13, 0.045)), ((0.30, -0.40, 0.0), (0.14, 0.17, 0.045)), ((0.05, 0.05, 0.06), (0.26, 0.24, 0.12)),
         ((-0.04, 0.10, 0.15), (0.155, 0.175, 0.13), (14, 10, 0)), ((-0.04, 0.10, 0.125), (0.185, 0.205, 0.035), (14, 10, 0)), ((0.20, -0.10, 0.08), (0.44, -0.24, 0.05), 0.045, 0.030), ((-0.22, -0.02, 0.08), (-0.30, -0.16, 0.17), 0.05, 0.04), ((-0.30, -0.16, 0.17), 0.052)]
    m.add_mesh(kit.melt(s, 0.018, 8, 2200), 'Toy', (1, 1, 1), smooth=80); return m


ALL = [RifleRun0, RifleRun1, RifleAim, RifleKneel, RifleThrow, Sweeper0, Sweeper1, RocketRun0, RocketRun1, RocketAim, Crawl0, Crawl1, CrawlAim, Puddle]


def painted(side):
    """The players' plastic, for pictures."""
    m = bpy.data.materials.new('Side%d' % side); m.use_nodes = True
    b = [x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'][0]
    b.inputs['Base Color'].default_value = (*[pow(c, 2.2) for c in rgb(SIDES[side])], 1); b.inputs['Roughness'].default_value = 0.34
    b.inputs['Subsurface Weight'].default_value = 0.25; b.inputs['Subsurface Radius'].default_value = (0.05, 0.03, 0.03)
    return m


if __name__ == '__main__':
    what = sys.argv[1:] or ['picture']
    chosen = ALL if what == ['picture'] else [f for f in ALL if f.__name__ in what]
    kit.clear(); every = []; mats = [painted(0), painted(1)]; wide = 7 if len(chosen) > 7 else len(chosen)
    for i, f in enumerate(chosen):
        m = f(); _, made = m.objects(); print(f.__name__, m.faces())
        for o in made: o.location = ((wide / 2 - i % wide) * 1.25, i // wide * 2.0, 0); o.data.materials.clear(); o.data.materials.append(mats[i // wide % 2]); every.append(o)
    bpy.context.view_layer.update()
    kit.picture(os.path.join(WORK, 'men.png'), every, (1700, 950) if len(chosen) > 3 else (1200, 900), (-0.55, -1, 0.75), 16, lens=70, far=None if len(chosen) > 3 else 5)
