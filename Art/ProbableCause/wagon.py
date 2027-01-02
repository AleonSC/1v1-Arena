"""The driver's car: a tired family estate with wood on its sides, built round the numbers in car.json, inside and out.

Parts: Shell (all that never moves), Glass (windscreen and back window), Window0-3 (they wind down: front left, front right, back left,
back right), Lid0-15 (what opens at every hiding spot, each round a hinge of its own; CauseWagon.cs knows which way), Wheel, SteerWheel,
Dice and Hula (they swing), MirrorGlass and SideGlass (they show what is behind)."""
from layby import *

PAINT, PAINT_DARK = '#8f9a5b', '#6d7742'  # a green nobody would steal
TRIM, VINYL, VINYL_DARK, DASH, CARPET, CREAM, SOOT = '#2a2622', '#8a5a3a', '#6b4229', '#4a3527', '#4c3b2f', '#cdbf9f', '#0c0b0a'
WOOD, WOOD_EDGE = '#8a5d33', '#d8c08a'
FRONT, BACK, ARCH = 1.46, -1.44, 0.375  # the axles, and how big the holes for the wheels are


def belt(z):
    """How high the painted side comes."""
    if z > 1.18: return 1.035 - 0.085 * ((z - 1.18) / 1.24) ** 1.4
    if z < -1.3: return 1.04 - 0.02 * (-1.3 - z)
    return 1.04


def foot(z):
    """Where it ends below: the sill, or the edge of a wheel arch."""
    for c in (FRONT, BACK):
        d = abs(z - c)
        if d < ARCH: return 0.33 + math.sqrt(ARCH * ARCH - d * d)
    return 0.27 if abs(z) < 2.0 else 0.27 + 0.10 * (abs(z) - 2.0) / 0.42


def wide(y, z):
    """Half the width of the body there."""
    t = (y - 0.27) / 0.77
    w = 0.905 - 0.060 * (1 - min(1, t / 0.35)) ** 2 - 0.050 * max(0, (t - 0.62) / 0.38) ** 2
    end = max(0, abs(z) - 2.05) / 0.37
    return w - 0.075 * end * end - 0.012 * max(0, z - 1.2)


def lines():
    zs = steps(-2.42, 2.42, 44) + [1.18, -0.32, -1.24]
    for c in (FRONT, BACK):
        zs = [z for z in zs if abs(z - c) > ARCH + 0.02] + [c + ARCH * math.cos(math.pi * i / 14) for i in range(15)]
    return sorted(set(round(z, 4) for z in zs))


def shell(p):
    p.part = 'Shell'
    zs = lines()
    paint = worn(PAINT, 0.05, 0.5, 2)
    dirty = lambda v: mix(paint(v), '#6b5f4a', max(0, 1 - (v.z - 0.27) / 0.30) * (0.55 + 0.4 * rough(v, 0.12, 4)))
    for s in (-1, 1):
        def skin(z, t, out=0.0):
            lo, hi = foot(z), belt(z)
            y = lo + (hi - lo) * t
            return (s * (wide(y, z) + out), y, z)
        p.sheet3(lambda z, t: skin(z, t), zs, [0, 0.12, 0.25, 0.38, 0.5, 0.62, 0.74, 0.84, 0.92, 0.97, 1.0], 'Paint', dirty, flip=s < 0)
        # wood that isn't, in a frame that is paler
        for a, b in ((-2.30, BACK - ARCH - 0.03), (BACK + ARCH + 0.03, -0.345), (-0.295, FRONT - ARCH - 0.03)):
            def panel(z, t, a=a, b=b):
                y = 0.47 + (0.86 - 0.47) * t
                return (s * (wide(y, z) + 0.004), y, z)
            p.sheet3(panel, steps(a, b, 8), steps(0, 1, 5), 'Wood', WOOD, flip=s < 0)
            for t in (0, 1): p.pipe([panel(z, t) for z in steps(a, b, 6)], 0.011, 'Wood', WOOD_EDGE, seg=6, flat=0.6)
            for z in (a, b): p.pipe([panel(z, t) for t in steps(0, 1, 4)], 0.011, 'Wood', WOOD_EDGE, seg=6, flat=0.6)
        # gaps round the doors, handles, a strip of chrome below the windows
        for z in (1.18, -0.32, -1.24):
            lo = max(0.34, foot(z) + 0.01)
            p.sheet3(lambda q, t: (s * (wide(lo + (1.035 - lo) * t, z) + 0.0055), lo + (1.035 - lo) * t, q), [z - 0.004, z + 0.004], steps(0, 1, 10), 'Rubber', SOOT, flip=s < 0)
        p.sheet3(lambda z, t: (s * (wide(0.34, z) + 0.0055), 0.335 + 0.008 * t, z), steps(-1.05, 1.07, 8), [0, 1], 'Rubber', SOOT, flip=s < 0)
        for z in (-0.16, -1.02):
            p.bx((s * 0.897, 0.925, z), (0.025, 0.028, 0.15), 'Chrome', '#c9ced6', bevel=0.009); p.bx((s * 0.880, 0.925, z), (0.02, 0.05, 0.12), 'Rubber', SOOT, bevel=0.005)
        p.pipe([(s * (wide(belt(z), z) + 0.001), belt(z) - 0.004, z) for z in steps(-2.36, 2.36, 24)], 0.0085, 'Chrome', '#c9ced6', seg=6)
        # the ledge where the windows go down, between the skin and the inside of the doors
        p.sheet3(lambda z, t: (s * (0.835 + (wide(1.04, z) - 0.835) * t), 1.040, z), steps(-1.26, 1.18, 8), [0, 1], 'Rubber', '#1b1917', flip=s > 0)
        p.sheet3(lambda z, t: (s * (0.70 + (wide(belt(z), z) - 0.70) * t), belt(z), z), steps(-2.42, -1.26, 6), [0, 1], 'Rubber', '#1b1917', flip=s > 0)
        # dark behind the wheels
        for c in (FRONT, BACK):
            p.sheet3(lambda a, t: (s * (0.60 + 0.29 * t), 0.33 + ARCH * math.sin(a), c + ARCH * math.cos(a)), steps(0, math.pi, 12), [0, 1], 'Rubber', SOOT, flip=s > 0)
            p.disc((s * 0.60, 0.33, c), ARCH, 0.02, 'Rubber', SOOT, turn=(0, 90, 0))
        roofs(p, s)
    front(p); rear(p); top(p); below(p)


def rail(z, t):
    """The line of a window's post from the ledge (t = 0) up to the roof."""
    return 0.862 - 0.150 * t, 1.04 + 0.435 * t


def roofs(p, s):
    """The posts and the frames round the windows."""
    body = worn(PAINT, 0.05, 0.5, 2)
    def post(z0, z1, w0, w1, thick=0.05, kind='Paint', col=body, inner='Vinyl'):
        """From z0 at the ledge to z1 at the roof, w wide along the car."""
        pts = []
        for t in (0, 1):
            x, y = rail(0, t); z, w = (z0, w0) if t == 0 else (z1, w1)
            pts.append([(x, y, z - w / 2), (x, y, z + w / 2), (x - thick, y, z + w / 2), (x - thick, y, z - w / 2)])
        for k, (a, b) in enumerate(((0, 1), (1, 2), (2, 3), (3, 0))):
            q = [pts[0][a], pts[0][b], pts[1][b], pts[1][a]]
            q = [G(s * x, y, z) for x, y, z in q]
            p.mesh(q, [(0, 1, 2, 3) if s > 0 else (3, 2, 1, 0)], kind if k == 0 else inner, col if k == 0 else CREAM, smooth=20)
    post(1.17, 0.63, 0.075, 0.065, 0.06)
    post(-0.28, -0.29, 0.085, 0.075, 0.05)
    post(-1.33, -1.33, 0.17, 0.15, 0.05)
    post(-2.33, -2.00, 0.12, 0.11, 0.06)
    # rubber round the glass, and the gutter along the roof
    for a, b, c, d in ((1.13, 0.60, -0.235, -0.25), (-0.325, -0.33, -1.24, -1.25), (-1.42, -1.41, -2.27, -1.94)):
        x0, y0 = rail(0, 0.012); x1, y1 = rail(0, 0.985)
        p.pipe([(s * (x0 + 0.004), y0, a), (s * (x1 + 0.004), y1, b), (s * (x1 + 0.004), y1, d), (s * (x0 + 0.004), y0, c), (s * (x0 + 0.004), y0, a)], 0.008, 'Rubber', '#141312', seg=6)
    p.pipe([(s * 0.722, 1.476, z) for z in steps(0.64, -2.04, 6)], 0.012, 'Chrome', '#b9bec6', seg=6)


def crown(x, z):
    """How high the roof is."""
    return 1.532 - 0.055 * (abs(x) / 0.72) ** 3 - 0.02 * max(0, (z - 0.1) / 0.55) ** 2 - 0.015 * max(0, (-1.6 - z) / 0.45) ** 2


def top(p):
    body = worn(PAINT, 0.05, 0.5, 2)
    xs, zs = steps(-0.72, 0.72, 12), steps(-2.06, 0.64, 14)
    p.sheet3(lambda x, z: (x, crown(x, z), z), xs, zs, 'Paint', body)
    p.sheet3(lambda x, z: (x, 1.466 + 0.006 * math.cos(x * 2), z), xs, zs, 'Cloth', worn('#b9ab8c', 0.06, 0.4, 5), flip=True)  # the headlining
    for z, f in ((0.64, False), (-2.06, True)):
        p.sheet3(lambda x, t: (x, 1.46 + (crown(x, z) - 1.46) * t, z), xs, [0, 1], 'Paint', body, flip=not f)
    for s in (-1, 1): p.sheet3(lambda z, t: (s * 0.72, 1.46 + (crown(0.72, z) - 1.46) * t, z), zs, [0, 1], 'Paint', body, flip=s < 0)
    # a rack, with everything a holiday needs
    for s in (-1, 1):
        p.pipe([(s * 0.56, 1.60, z) for z in steps(-1.92, -0.30, 6)], 0.012, 'Chrome', '#b9bec6')
        for z in (-1.86, -1.1, -0.36): p.pipe([(s * 0.56, 1.52, z), (s * 0.56, 1.60, z)], 0.010, 'Chrome', '#b9bec6', seg=6)
    for z in (-1.92, -1.35, -0.85, -0.30): p.pipe([(-0.56, 1.60, z), (0.56, 1.60, z)], 0.010, 'Chrome', '#b9bec6', seg=6)
    p.bx((-0.20, 1.70, -1.42), (0.62, 0.19, 0.78), 'Leather', worn('#7a4a2b', 0.12, 0.2), bevel=0.035)
    for z in (-1.66, -1.18):
        p.bx((-0.20, 1.70, z), (0.632, 0.202, 0.035), 'Leather', '#c49a5a', bevel=0.005); p.bx((-0.20, 1.804, z), (0.05, 0.012, 0.05), 'Metal', '#b99a52', bevel=0.003)
    p.bx((0.16, 1.69, -1.42), (0.03, 0.03, 0.16), 'Leather', '#3a2416', bevel=0.012)
    p.bx((-0.22, 1.835, -1.40), (0.46, 0.075, 0.52), 'Vinyl', '#2f6f86', bevel=0.030, turn=(0, 7, 0))
    p.lathe([(0.0, -0.46), (0.085, -0.46), (0.098, -0.44), (0.098, 0.44), (0.085, 0.46), (0.0, 0.46)], 'Cloth', worn('#a5563b', 0.14, 0.05), m=M(0.36, 1.71, -1.38) @ kit.turn(90, 0, 0), seg=18, caps=False)  # a sleeping bag
    for z in (-1.62, -1.14): p.ring(G(0.36, 1.71, z), 0.099, 0.008, 'Cloth', '#e8dfc4', rot=(90, 0, 0), seg=20, sides=5)
    # a flamingo rides on top of it all
    pink = '#e8688e'
    p.soft([((-0.22, 1.98, -1.42), (0.10, 0.085, 0.15)), ((-0.22, 1.99, -1.56), (-0.22, 2.03, -1.64), 0.05, 0.015)], 'Plain', pink, voxel=0.014, faces=260)
    p.tube([G(-0.22, 1.99, -1.30), G(-0.22, 2.09, -1.22), G(-0.22, 2.20, -1.27), G(-0.22, 2.26, -1.24), G(-0.22, 2.23, -1.17)], [0.040, 0.026, 0.022, 0.026, 0.022], 'Plain', pink, seg=9, smooth_path=4)
    p.tube([G(-0.22, 2.23, -1.17), G(-0.22, 2.19, -1.135)], [0.018, 0.005], 'Plain', '#22242a', seg=7)
    for s in (-1, 1): p.ball(G(-0.22 + s * 0.022, 2.245, -1.20), 0.007, 'Plain', '#15161a', seg=6)
    # the ropes that keep it there
    for z in (-1.52, -1.30): p.pipe([(-0.56, 1.60, z), (-0.53, 1.80, z), (-0.40, 1.885, z), (-0.03, 1.885, z), (0.20, 1.81, z), (0.46, 1.79, z), (0.56, 1.60, z)], 0.007, 'Cloth', '#d8cfae', seg=5)


def front(p):
    body = worn(PAINT, 0.05, 0.5, 2)
    # bonnet
    xs = steps(-1, 1, 14)
    def hood(u, z):
        w = wide(belt(z), z) - 0.004
        x = u * w
        return (x, belt(z) + 0.035 * (1 - abs(u) ** 2.6) * min(1, (2.42 - z) / 0.12 + 0.35) + 0.012 * math.exp(-((abs(x) - 0.42) / 0.05) ** 2), z)
    p.sheet3(hood, xs, steps(1.17, 2.42, 12), 'Paint', body)
    for s in (-1, 1): p.sheet3(lambda q, z: (s * 0.80 + q, hood(s * 0.80 / 0.86, z)[1] + 0.0025, z), [-0.004, 0.004], steps(1.24, 2.38, 8), 'Rubber', SOOT)
    p.sheet3(lambda x, q: (x, hood(x / 0.86, 1.25)[1] + 0.003, 1.246 + q), steps(-0.80, 0.80, 8), [0, 0.010], 'Rubber', SOOT)
    p.bx((0, 1.055, 1.19), (1.60, 0.03, 0.11), 'Rubber', '#191817', bevel=0.008)  # where the wipers live
    for x, a in ((-0.52, 58), (0.12, 58)):
        p.pipe([(x, 1.075, 1.17), (x + 0.40, 1.115, 1.075)], 0.006, 'Metal', '#22242a', seg=5); p.pipe([(x + 0.06, 1.108, 1.090), (x + 0.52, 1.118, 1.078)], 0.0055, 'Rubber', '#101010', seg=5)
    # the face
    w = wide(0.9, 2.42)
    p.sheet3(lambda u, y: (u * wide(y, 2.42), y, 2.42), steps(-1, 1, 8), steps(0.37, belt(2.42) + 0.013, 5), 'Paint', body, flip=True)
    p.bx((0, 0.765, 2.428), (1.62, 0.21, 0.03), 'Plain', '#17181a', bevel=0.01)
    for i in range(9): p.bx((0, 0.690 + i * 0.019, 2.447), (0.82, 0.006, 0.014), 'Chrome', '#c9ced6')
    for x in (-0.42, 0, 0.42): p.bx((x, 0.765, 2.452), (0.012, 0.19, 0.012), 'Chrome', '#c9ced6')
    for t in (0.665, 0.866): p.bx((0, t, 2.450), (1.64, 0.014, 0.022), 'Chrome', '#c9ced6', bevel=0.004)
    for s in (-1, 1):
        for x in (0.52, 0.705):
            p.disc((s * x, 0.765, 2.452), 0.084, 0.03, 'Chrome', '#c9ced6', r2=0.078, seg=22); p.lathe([(0.069, 0.0), (0.050, 0.012), (0.0, 0.018)], 'Head', '#fff1d0', c=G(s * x, 0.765, 2.468), rot=(90, 0, 0), seg=20, caps=False)
        p.bx((s * 0.62, 0.575, 2.432), (0.22, 0.055, 0.03), 'Glow', '#5a2c07', bevel=0.01)
        p.bx((s * 0.875, 0.60, 2.28), (0.02, 0.05, 0.12), 'Glow', '#5a2c07', bevel=0.006)
    bumper(p, 1)
    plate(p, 'GR4NDM4', 2.566, 0)
    p.pipe([(0, 0.955, 2.36), (0, 0.99, 2.36)], 0.005, 'Chrome', '#c9ced6', seg=6)
    p.soft([((0, 1.005, 2.36), (0.022, 0.016, 0.035)), ((0, 1.012, 2.33), (0.05, 0.006, 0.014)), ((0, 1.020, 2.395), (0.010, 0.010, 0.012))], 'Chrome', '#d9dee4', voxel=0.006, faces=140)  # a duck, about to take off


def bumper(p, s):
    z = 2.47 * s
    pts = [(-0.93, 0.47, z - 0.36 * s), (-0.92, 0.47, z - 0.05 * s), (-0.84, 0.47, z + 0.035 * s), (0, 0.47, z + 0.065 * s), (0.84, 0.47, z + 0.035 * s), (0.92, 0.47, z - 0.05 * s), (0.93, 0.47, z - 0.36 * s)]
    for i in range(len(pts) - 1):
        a, b = Vector(pts[i]), Vector(pts[i + 1]); mid = (a + b) / 2; d = b - a
        p.bx(tuple(mid), (0.05, 0.125, d.length + 0.03), 'Chrome', '#c3c8cf', bevel=0.018, turn=(0, math.degrees(math.atan2(d.x, d.z)), 0))
    for x in (-0.45, 0.45): p.bx((x, 0.47, z + 0.085 * s), (0.055, 0.17, 0.05), 'Rubber', '#1a1a1c', bevel=0.014)


def plate(p, text, z, yaw):
    s = 1 if yaw == 0 else -1
    p.bx((0, 0.47, z + 0.004 * s), (0.33, 0.13, 0.012), 'Plain', '#e8dfc0', bevel=0.004)
    say(p, text, 0.088, (0, 0.462, z + 0.011 * s), 'Plain', '#7a2320', turn=(0, 180 if s > 0 else 0, 0)); say(p, 'THE SORRY STATE', 0.020, (0, 0.520, z + 0.011 * s), 'Plain', '#33506b', turn=(0, 180 if s > 0 else 0, 0))


def rear(p):
    body = worn(PAINT, 0.05, 0.5, 2)
    dirty = lambda v: mix(body(v), '#6b5f4a', 0.6 * max(0, 1 - (v.z - 0.37) / 0.4))
    p.sheet3(lambda u, y: (u * wide(y, -2.42), y, -2.42), steps(-1, 1, 8), steps(0.37, 1.02, 6), 'Paint', dirty)
    p.sheet3(lambda u, y: (u, y, -2.425), steps(-0.60, 0.60, 4), steps(0.62, 0.90, 3), 'Wood', WOOD)
    for y in (0.62, 0.90): p.pipe([(-0.60, y, -2.426), (0.60, y, -2.426)], 0.011, 'Wood', WOOD_EDGE, seg=6)
    for x in (-0.60, 0.60): p.pipe([(x, 0.62, -2.426), (x, 0.90, -2.426)], 0.011, 'Wood', WOOD_EDGE, seg=6)
    for s in (-1, 1):
        p.bx((s * 0.735, 0.80, -2.425), (0.15, 0.36, 0.04), 'Chrome', '#c9ced6', bevel=0.012)
        p.bx((s * 0.735, 0.86, -2.442), (0.115, 0.21, 0.025), 'Tail', '#ff2418', bevel=0.01); p.bx((s * 0.735, 0.70, -2.442), (0.115, 0.07, 0.025), 'Glow', '#5a2c07', bevel=0.008)
    p.bx((0, 0.955, -2.432), (0.30, 0.03, 0.025), 'Chrome', '#c9ced6', bevel=0.008)
    say(p, 'COUNTRY COASTER', 0.052, (0.30, 0.585, -2.428), 'Chrome', '#d9dee4')
    bumper(p, -1); plate(p, 'GR4NDM4', -2.566, 180)
    # what it says on the back of it
    p.bx((-0.63, 0.475, -2.543), (0.36, 0.080, 0.006), 'Paper', '#f2d14a', turn=(0, 2, 0)); say(p, 'HONK IF YOU\'RE LATE', 0.030, (-0.63, 0.475, -2.548), 'Plain', '#1b1b1d', turn=(0, 2, 0))
    p.bx((0.64, 0.475, -2.543), (0.36, 0.080, 0.006), 'Paper', '#e9ebee', turn=(0, -2, 1)); say(p, 'MY OTHER CAR IS CLEAN', 0.026, (0.64, 0.475, -2.548), 'Plain', '#a02a24', turn=(0, -2, 1))
    # the exhaust, tied on with wire
    p.pipe([(0.52, 0.28, -1.9), (0.52, 0.27, -2.56)], 0.032, 'Rust', '#7c5a44', seg=10); p.disc((0.52, 0.27, -2.562), 0.026, 0.004, 'Rubber', SOOT, seg=10); p.pipe([(0.485, 0.27, -2.40), (0.50, 0.36, -2.41), (0.53, 0.36, -2.41), (0.555, 0.27, -2.40)], 0.004, 'Metal', '#a9afb5', seg=5)


def below(p):
    p.bx((0, 0.245, 0), (1.66, 0.10, 4.5), 'Rubber', '#0d0e10')
    # floor, with mats and what has gathered there
    p.sheet3(lambda x, z: (x, 0.352, z), steps(-0.84, 0.84, 8), steps(-1.26, 1.20, 10), 'Carpet', worn(CARPET, 0.18, 0.12, 3))
    for x in (-0.44, 0.44): p.bx((x, 0.358, 0.66), (0.48, 0.012, 0.52), 'Rubber', '#1d1b19', bevel=0.005); p.bx((x, 0.358, -0.44), (0.48, 0.012, 0.34), 'Rubber', '#1d1b19', bevel=0.005)
    # the bay behind the back seat, under a blanket
    p.sheet3(lambda x, z: (x, 1.000 + 0.030 * math.sin(x * 9 + z * 4) * math.sin(z * 7) + 0.10 * math.exp(-((x + 0.25) ** 2 + (z + 1.75) ** 2) / 0.05), z), steps(-0.84, 0.84, 18), steps(-2.42, -1.20, 14), 'Shirt', '#9c4a3a', uvs=None)


def cavity(p, at_, size, face=(0, 0, -1)):
    """A dark hole behind a lid: a box without its front, seen from inside."""
    w, h, d = size
    x, y, z = at_
    c = [(x + a * w / 2, y + b * h / 2, z + q * d / 2) for a in (-1, 1) for b in (-1, 1) for q in (-1, 1)]
    quads = {(-1, 0, 0): (0, 1, 3, 2), (1, 0, 0): (4, 6, 7, 5), (0, -1, 0): (0, 4, 5, 1), (0, 1, 0): (2, 3, 7, 6), (0, 0, -1): (0, 2, 6, 4), (0, 0, 1): (1, 5, 7, 3)}
    for n, q in quads.items():
        if n == face: continue
        vs = [G(*c[i]) for i in q]
        a = (vs[1] - vs[0]).cross(vs[2] - vs[0])
        into = -Vector(G(*n))
        p.mesh(vs, [(0, 1, 2, 3) if a.dot(into) > 0 else (3, 2, 1, 0)], 'Rubber', '#241f1b')


def spot(i):
    return CAR['spots'][i]['at']


def dashboard(p):
    p.part = 'Shell'
    pad = worn(DASH, 0.07, 0.2, 7)
    def line(t):
        """The dashboard from below, over its edge, to the windscreen."""
        return ((0.60, 0.93), (0.66, 0.845), (0.75, 0.815), (0.92, 0.812), (1.03, 0.800), (1.075, 0.806), (1.105, 0.835), (1.118, 0.92), (1.115, 1.05), (1.095, 1.17))[t]
    # left of the glovebox and the radio, between them, and all of the top
    def strip(x0, x1, ts, n=4): p.sheet3(lambda x, t: (x, *line(t)), steps(x0, x1, n), ts, 'Vinyl', pad)
    strip(-0.845, 0.845, [4, 5, 6, 7, 8, 9], 10)
    strip(-0.845, -0.115, [0, 1, 2, 3, 4], 4); strip(0.115, 0.245, [0, 1, 2, 3, 4], 1); strip(0.595, 0.845, [0, 1, 2, 3, 4], 2); strip(0.245, 0.595, [0, 1, 2], 2); strip(-0.115, 0.115, [0, 1, 2], 1); p.bx((0, 0.795, 0.822), (0.23, 0.105, 0.02), 'Vinyl', pad)
    p.bx((0.42, 0.965, 0.815), (0.36, 0.09, 0.02), 'Vinyl', pad)
    cavity(p, (0.42, 0.84, 0.92), (0.34, 0.165, 0.20)); cavity(p, (0, 0.96, 0.90), (0.20, 0.065, 0.18))
    p.bx((0, 0.885, 0.812), (0.23, 0.085, 0.02), 'Vinyl', '#1f1b18', bevel=0.004); p.bx((0, 1.010, 0.812), (0.23, 0.034, 0.02), 'Vinyl', '#1f1b18', bevel=0.004)
    for x in (-0.110, 0.110): p.bx((x, 0.96, 0.812), (0.022, 0.075, 0.02), 'Vinyl', '#1f1b18')
    for i in range(3): p.bx((-0.045 + 0.045 * i, 0.900, 0.800), (0.030, 0.005, 0.006), 'Plain', '#8b8f94'); p.bx((-0.045 + 0.045 * i + (0.008, -0.006, 0.010)[i], 0.900, 0.796), (0.008, 0.018, 0.010), 'Chrome', '#c9ced6', bevel=0.002)
    p.disc((0.0, 0.866, 0.797), 0.011, 0.02, 'Chrome', '#c9ced6', seg=12)
    p.bx((0.42, 1.042, 0.799), (0.62, 0.010, 0.008), 'Chrome', '#b9bec6'); p.bx((-0.50, 1.042, 0.797), (0.62, 0.010, 0.008), 'Chrome', '#b9bec6')
    p.bx((0.42, 1.018, 0.803), (0.60, 0.032, 0.012), 'Wood', WOOD)
    say(p, 'Country Coaster', 0.026, (0.58, 0.955, 0.803), 'Chrome', '#d9dee4')
    # the clocks behind the wheel
    p.bx((-0.38, 1.02, 0.80), (0.40, 0.15, 0.03), 'Plain', '#171513', bevel=0.012)
    p.sheet3(lambda x, t: (x, 1.115 + 0.035 * (1 - ((x + 0.38) / 0.23) ** 4) - 0.030 * t * t, 0.735 + 0.20 * t), steps(-0.61, -0.15, 10), steps(0, 1, 4), 'Vinyl', pad, both=True)
    for x, r in ((-0.47, 0.060), (-0.29, 0.060)):
        p.disc((x, 1.025, 0.783), r + 0.006, 0.006, 'Chrome', '#9aa0a8', seg=26); p.disc((x, 1.025, 0.779), r, 0.004, 'Dial', '#1a1512', seg=26)
        for k in range(9):
            a = math.radians(-130 + 260 * k / 8)
            p.bx((x + math.sin(a) * r * 0.82, 1.025 + math.cos(a) * r * 0.82, 0.7755), (0.0035, 0.013, 0.001), 'Dial', '#ffb45a', turn=(0, 0, -math.degrees(a)))
        a = math.radians(-130 if x < -0.4 else -72)
        p.bx((x + math.sin(a) * r * 0.36, 1.025 + math.cos(a) * r * 0.36, 0.774), (0.004, r * 0.8, 0.002), 'Dial', '#ff4a22', turn=(0, 0, -math.degrees(a)))
    p.bx((-0.38, 0.985, 0.778), (0.030, 0.012, 0.003), 'Dial', '#ff3a1e'); p.bx((-0.38, 1.050, 0.778), (0.022, 0.012, 0.003), 'Dial', '#5fd06a')
    # vents, and the column that the wheel sits on
    for x in (-0.72, 0.72):
        p.bx((x, 1.00, 0.800), (0.16, 0.070, 0.018), 'Plain', '#171513', bevel=0.006)
        for k in range(4): p.bx((x, 0.978 + k * 0.015, 0.790), (0.14, 0.004, 0.012), 'Plain', '#3a3430', turn=(24, 0, 0))
    p.pipe([(-0.38, 0.995, 0.640), (-0.38, 0.930, 0.86)], 0.042, 'Vinyl', '#2a211b', seg=12)
    p.pipe([(-0.41, 1.00, 0.70), (-0.56, 1.04, 0.665)], 0.006, 'Metal', '#22242a', seg=6); p.ball(G(-0.565, 1.041, 0.664), (0.013, 0.013, 0.013), 'Plain', '#15120f', seg=8)
    # keys, with half the hardware shop on them
    p.pipe([(-0.300, 0.955, 0.77), (-0.290, 0.950, 0.735)], 0.007, 'Chrome', '#c9ced6', seg=8); p.ring(G(-0.288, 0.932, 0.732), 0.016, 0.0018, 'Chrome', '#c9ced6', rot=(90, 0, 0), seg=14, sides=4)
    for k, (dx, dy) in enumerate(((-0.012, -0.045), (0.004, -0.052), (0.016, -0.043))): p.bx((-0.288 + dx, 0.932 + dy + 0.012, 0.732 + k * 0.003), (0.012, 0.045, 0.002), 'Metal', ('#c9a13a', '#a9afb5', '#b0673a')[k], turn=(0, 0, dx * 900))
    # pedals
    for x, w in ((-0.47, 0.09), (-0.30, 0.05)): p.bx((x, 0.47, 0.98), (w, 0.075, 0.014), 'Rubber', '#141312', bevel=0.005, turn=(-28, 0, 0))
    p.bx((0, 0.62, 1.00), (1.66, 0.52, 0.02), 'Carpet', '#2a211b')  # the wall behind it all


def console(p):
    p.part = 'Shell'
    dark = worn('#33271f', 0.08, 0.15, 9)
    p.bx((0, 0.525, 0.38), (0.21, 0.35, 0.90), 'Vinyl', dark, bevel=0.018)
    p.bx((0, 0.703, 0.44), (0.17, 0.010, 0.62), 'Wood', WOOD, bevel=0.003)
    # the cup holders, the gear lever
    for z in (0.42, 0.29): p.ring(G(0, 0.710, z), 0.050, 0.006, 'Chrome', '#b9bec6', seg=22, sides=6); p.disc((0, 0.7095, z), 0.046, 0.002, 'Rubber', SOOT, turn=(90, 0, 0), seg=20)
    p.lathe([(0.040, 0.0), (0.030, 0.022), (0.016, 0.050), (0.0, 0.052)], 'Leather', '#1f1915', c=G(0, 0.708, 0.66), seg=14, caps=False)
    p.pipe([(0, 0.74, 0.66), (0.0, 0.86, 0.635)], 0.007, 'Chrome', '#c9ced6'); p.ball(G(0, 0.875, 0.632), (0.024, 0.024, 0.026), 'Plain', '#f1ead6', seg=16, gloss=0.8); say(p, '8', 0.026, (0, 0.876, 0.608), 'Plain', '#1a1a1c')
    # the box under the armrest
    p.bx((0, 0.615, 0.02), (0.20, 0.17, 0.30), 'Vinyl', VINYL_DARK, bevel=0.014); p.bx((0, 0.7015, 0.02), (0.17, 0.003, 0.27), 'Rubber', SOOT)
    # coins, a crumpled receipt
    for k in range(5): p.disc((0.045 - 0.022 * (k % 3), 0.7105 + 0.002 * (k // 3), 0.545 + 0.02 * (k % 2)), 0.010, 0.002, 'Metal', ('#b0673a', '#c9ced6', '#c9a13a')[k % 3], turn=(90, 0, 0), seg=10)


def seat(p, x):
    hide = worn(VINYL, 0.07, 0.25, 11 + x)
    p.part = 'Shell'
    for k in range(5): p.bx((x + (k - 2) * 0.098, 0.520, 0.145), (0.100, 0.105, 0.54), 'Vinyl', hide, bevel=0.022, seg=2)
    p.bx((x, 0.505, 0.14), (0.53, 0.09, 0.55), 'Vinyl', VINYL_DARK, bevel=0.03)
    for k in range(5): p.bx((x + (k - 2) * 0.092, 0.90, -0.142), (0.094, 0.62, 0.085), 'Vinyl', hide, bevel=0.022, seg=2, turn=(-6, 0, 0))
    p.bx((x, 0.90, -0.175), (0.51, 0.64, 0.11), 'Vinyl', VINYL_DARK, bevel=0.035, turn=(-6, 0, 0))
    p.pipe([(x - 0.25, 1.19, -0.150), (x + 0.25, 1.19, -0.150)], 0.012, 'Vinyl', CREAM, seg=7)
    p.bx((x, 0.41, 0.02), (0.44, 0.10, 0.16), 'Metal', '#22201e'); p.bx((x, 0.375, 0.12), (0.46, 0.03, 0.50), 'Metal', '#2c2a28')  # what it stands on
    # a pocket on its back with a map in it
    p.bx((x, 0.80, -0.245), (0.40, 0.24, 0.018), 'Vinyl', '#54331f', bevel=0.007, turn=(-6, 0, 0)); p.bx((x + 0.06, 0.915, -0.240), (0.13, 0.12, 0.012), 'Paper', '#d9d2b0', turn=(-6, 0, 5))
    # belt and buckle
    s = -1 if x < 0 else 1
    p.pipe([(s * 0.79, 1.36, -0.29), (s * 0.79, 0.62, -0.31), (s * 0.70, 0.42, -0.24)], 0.018, 'Cloth', '#2a2826', seg=6, flat=0.18); p.bx((s * 0.785, 1.37, -0.28), (0.02, 0.06, 0.04), 'Plain', '#22201e', bevel=0.006)


def backseat(p):
    p.part = 'Shell'
    hide = worn(VINYL, 0.07, 0.25, 21)
    for k in range(13): p.bx(((k - 6) * 0.100, 0.515, -0.80), (0.101, 0.13, 0.50), 'Vinyl', hide, bevel=0.024); p.bx(((k - 6) * 0.100, 0.87, -1.10), (0.101, 0.60, 0.09), 'Vinyl', hide, bevel=0.024, turn=(-8, 0, 0))
    p.bx((0, 0.46, -0.80), (1.34, 0.18, 0.46), 'Vinyl', VINYL_DARK, bevel=0.02); p.bx((0, 0.80, -1.17), (1.36, 0.74, 0.10), 'Vinyl', VINYL_DARK, bevel=0.03, turn=(-8, 0, 0))
    for s in (-1, 1): p.bx((s * 0.76, 0.66, -0.95), (0.16, 0.62, 0.60), 'Vinyl', VINYL_DARK, bevel=0.03)
    # what children, and grown men, leave behind
    for k in range(4): p.bx((-0.46, 0.600 + k * 0.034, -0.80), (0.34, 0.032, 0.34), 'Paper', worn(('#c9a878', '#d5b98c')[k % 2], 0.06, 0.1), turn=(0, (4, -7, 12, 2)[k], 0), bevel=0.003)
    say(p, 'PIZZA PETE', 0.052, (-0.46, 0.7345, -0.80), 'Plain', '#a02a24', turn=(90, 2, 0))
    for x, z, a, c in ((-0.30, -0.42, 20, '#c33b2e'), (0.55, -0.40, -35, '#d8d2c0'), (0.60, 0.72, 50, '#3d7fb0')): p.lathe([(0.0, -0.055), (0.030, -0.055), (0.033, -0.050), (0.033, 0.045), (0.027, 0.055), (0.0, 0.055)], 'Metal', c, m=M(x, 0.398, z, 90, a, 0) @ kit.turn(90, 0, 0), seg=14, caps=False)
    for x, z, r in ((0.30, -0.44, 0.045), (-0.62, -0.46, 0.038), (0.34, 0.80, 0.035), (-0.12, -0.50, 0.03)): p.soft([((x, 0.385, z), (r, r * 0.8, r * 0.9)), ((x + r * 0.5, 0.390, z + r * 0.3), (r * 0.6, r * 0.6, r * 0.5))], 'Paper', '#cfc7b4', voxel=0.012, faces=70, rough_=0.012)
    p.bx((0.62, 0.372, 0.52), (0.12, 0.010, 0.20), 'Paper', '#b9c7cf', turn=(0, 24, 0)); say(p, 'SPEEDING TICKET', 0.016, (0.62, 0.378, 0.56), 'Plain', '#1b1b1d', turn=(90, 24, 0))


def doors(p):
    """Their insides. The panels of the front ones come off: Lid7 and Lid13."""
    for s in (-1, 1):
        for front_, a, b in ((True, -0.25, 1.16), (False, -1.24, -0.34)):
            p.part = 'Shell'
            hide = worn(VINYL, 0.07, 0.25, 31 + s)
            hole = front_
            ys, zs = [0.345, 0.67, 0.93, 1.045], [a, 0.20, 0.64, b] if hole else [a, (a + b) / 2, b]
            for j in range(3):
                for i in range(len(zs) - 1):
                    if hole and j == 1 and i == 1: continue
                    p.sheet3(lambda z, y: (s * 0.838, y, z), [zs[i], zs[i + 1]], [ys[j], ys[j + 1]], 'Vinyl', hide, flip=s > 0)
            if hole: cavity(p, (s * 0.854, 0.80, 0.42), (0.032, 0.26, 0.44), face=(-s, 0, 0))
            if front_: p.sheet3(lambda z, y: (s * 0.836, y, z), [-0.36, -0.24], [0.345, 1.045], 'Vinyl', VINYL_DARK, flip=s > 0)
            p.pipe([(s * 0.838, 1.045, a), (s * 0.838, 1.045, b)], 0.014, 'Vinyl', VINYL_DARK, seg=7)
            m = (a + b) / 2
            p.bx((s * 0.832, 0.965, m), (0.012, 0.035, (b - a) * 0.9), 'Wood', WOOD, bevel=0.003)
            z = 0.79 if front_ else -0.47
            p.bx((s * 0.826, 0.885, z), (0.012, 0.030, 0.090), 'Chrome', '#c9ced6', bevel=0.004); p.bx((s * 0.820, 0.885, z + 0.01), (0.014, 0.014, 0.060), 'Chrome', '#e0e4ea', bevel=0.004)
            z = 0.12 if front_ else -0.98  # the crank
            p.disc((s * 0.825, 0.80, z), 0.022, 0.022, 'Chrome', '#c9ced6', turn=(0, 90, 0), seg=14); p.bx((s * 0.812, 0.77, z + 0.02), (0.010, 0.085, 0.016), 'Chrome', '#c9ced6', bevel=0.004, turn=(35, 0, 0)); p.ball(G(s * 0.795, 0.738, z + 0.043), (0.016, 0.012, 0.012), 'Plain', '#15120f', seg=9)
            z = 0.93 if front_ else -0.66
            p.bx((s * 0.815, 0.66, z - (0.12 if front_ else 0)), (0.055, 0.045, 0.22 if front_ else 0.34), 'Vinyl', VINYL_DARK, bevel=0.016)
            p.pipe([(s * 0.834, 0.42, a + 0.1), (s * 0.815, 0.50, m), (s * 0.834, 0.42, b - 0.1)], 0.010, 'Vinyl', VINYL_DARK, seg=6)


def lids(p):
    """One part for each hiding spot, round the hinge that it opens on. The order is Car.Spots'."""
    def hinge(i, dx=0.0, dy=0.0, dz=0.0):
        x, y, z = spot(i); p.pivot(f'Lid{i}', x + dx, y + dy, z + dz); return x, y, z
    # 0 the sun visor: hangs from its front edge
    x, y, z = hinge(0, 0, 0.030, 0.085)
    p.bx((x, y + 0.016, z - 0.005), (0.34, 0.018, 0.165), 'Vinyl', worn('#b3a27f', 0.05, 0.1), bevel=0.008, turn=(-9, 0, 0)); p.bx((x + 0.02, y + 0.003, z - 0.01), (0.12, 0.004, 0.07), 'Chrome', '#c9d2da', turn=(-9, 0, 0)); p.bx((x - 0.10, y + 0.004, z), (0.075, 0.003, 0.10), 'Paper', '#e8e2c8', turn=(-9, 6, 0)); p.pipe([(x - 0.17, y + 0.030, z + 0.078), (x + 0.17, y + 0.030, z + 0.078)], 0.006, 'Chrome', '#c9ced6', seg=6)
    # 1 the horn: the middle of the wheel pops out
    x, y, z = hinge(1)
    p.lathe([(0.060, -0.010), (0.060, 0.0), (0.052, 0.012), (0.030, 0.020), (0.0, 0.022)], 'Vinyl', '#241b15', m=M(x, y, z, 20) @ kit.turn(-90, 0, 0), seg=28, caps=False)
    p.lathe([(0.018, 0.018), (0.016, 0.024), (0.0, 0.026)], 'Chrome', '#c9ced6', m=M(x, y, z, 20) @ kit.turn(-90, 0, 0), seg=20, caps=False)
    # 2 the radio slides out
    x, y, z = hinge(2)
    p.bx((x, y, z + 0.045), (0.188, 0.056, 0.10), 'Metal', '#2a2c30'); p.bx((x, y, z - 0.004), (0.196, 0.062, 0.012), 'Chrome', '#aab0b7', bevel=0.003); p.bx((x, y + 0.008, z - 0.012), (0.108, 0.026, 0.006), 'Dial', '#b86a1e')
    for k in range(7): p.bx((x - 0.045 + 0.015 * k, y + 0.010, z - 0.0155), (0.0018, 0.010 if k % 2 else 0.015, 0.001), 'Plain', '#1a1512')
    p.bx((x + 0.012, y + 0.008, z - 0.0165), (0.0025, 0.024, 0.001), 'Dial', '#ff3a1e')
    for s in (-1, 1): p.disc((x + s * 0.076, y + 0.002, z - 0.022), 0.016, 0.028, 'Plain', '#17181a', seg=16); p.ring(G(x + s * 0.076, y + 0.002, z - 0.012), 0.019, 0.002, 'Chrome', '#c9ced6', rot=(90, 0, 0), seg=18, sides=4)
    for k in range(5): p.bx((x - 0.040 + 0.020 * k, y - 0.017, z - 0.014), (0.016, 0.010, 0.012), 'Plain', '#d8d0ba', bevel=0.002)
    # 3 the glovebox: down round its lower edge
    x, y, z = hinge(3, 0, -0.082, 0.012)
    p.bx((x, y, z + 0.008), (0.345, 0.165, 0.020), 'Vinyl', worn(DASH, 0.07, 0.2, 7), bevel=0.006); p.bx((x, y + 0.045, z - 0.005), (0.075, 0.026, 0.012), 'Chrome', '#c9ced6', bevel=0.005); p.disc((x, y + 0.045, z - 0.013), 0.007, 0.006, 'Chrome', '#8b9199', seg=10)
    # 4 the burger box
    x, y, z = spot(4); p.part = 'Shell'
    box = '#e2b93a'
    p.lathe([(0.0, -0.058), (0.062, -0.058), (0.086, 0.0), (0.082, 0.0), (0.058, -0.053), (0.0, -0.053)], 'Paper', box, c=G(x, y, z), seg=4, rot=(0, 0, 45), caps=False, smooth=10)
    p.ball(G(x, y - 0.018, z), (0.050, 0.050, 0.030), 'Paper', '#b9743a', seg=14)
    p.pivot('Lid4', x, y, z + 0.060)
    p.lathe([(0.086, 0.0), (0.066, 0.045), (0.0, 0.050)], 'Paper', box, c=G(x, y + 0.001, z), seg=4, rot=(0, 0, 45), caps=False, smooth=10); p.lathe([(0.0, 0.046), (0.062, 0.041), (0.082, 0.0)], 'Paper', '#efe6cf', c=G(x, y + 0.001, z), seg=4, rot=(0, 0, 45), caps=False, smooth=10)
    say(p, 'BIG LOU', 0.026, (x, y + 0.022, z - 0.0585), 'Plain', '#a02a24', turn=(24, 0, 0))
    # 5 the dome light: hangs down on one side
    x, y, z = spot(5); p.part = 'Shell'; p.bx((x, 1.462, z), (0.155, 0.010, 0.105), 'Chrome', '#b9bec6', bevel=0.004)
    p.pivot('Lid5', x + 0.07, 1.458, z); p.bx((x, y - 0.006, z), (0.138, 0.028, 0.088), 'Lens', '#fff2cf', bevel=0.010, seg=2); p.bx((x - 0.050, y - 0.022, z), (0.016, 0.006, 0.020), 'Plain', '#d8d0ba', bevel=0.002)
    # 6 the armrest's lid
    x, y, z = hinge(6, 0, 0.0, -0.145)
    p.bx((x, y + 0.012, z), (0.205, 0.044, 0.31), 'Vinyl', worn(VINYL, 0.07, 0.2, 5), bevel=0.018, seg=3); p.bx((x, y - 0.002, z + 0.15), (0.05, 0.016, 0.014), 'Chrome', '#c9ced6', bevel=0.004)
    # 7, 13 the panels in the front doors: down round the lower edge, and out
    for i, s in ((7, -1), (13, 1)):
        x, y, z = hinge(i, 0, -0.13, 0)
        p.bx((s * 0.836, y, z), (0.014, 0.262, 0.442), 'Vinyl', worn(VINYL_DARK, 0.07, 0.2, i), bevel=0.005)
        p.disc((s * 0.826, y + 0.005, z), 0.098, 0.010, 'Plain', '#1a1714', turn=(0, 90, 0), seg=26); p.ring(G(s * 0.822, y + 0.005, z), 0.100, 0.006, 'Chrome', '#b9bec6', rot=(0, 90, 0), seg=28, sides=6)
        for k in range(9): p.bx((s * 0.820, y + 0.005 + (k - 4) * 0.020, z), (0.004, 0.006, 2 * math.sqrt(max(0.0, 0.094 ** 2 - ((k - 4) * 0.020) ** 2))), 'Plain', '#4a443c')
        for a in (-1, 1):
            for b in (-1, 1): p.ball(G(s * 0.828, y + a * 0.115, z + b * 0.20), 0.006, 'Chrome', '#c9ced6', seg=8)
    # 8, 9 the skirts below the front seats: up round the upper edge
    for i, xx in ((8, -0.38), (9, 0.38)):
        p.pivot(f'Lid{i}', xx, 0.478, 0.405)
        p.bx((xx, 0.425, 0.408), (0.46, 0.115, 0.014), 'Vinyl', VINYL_DARK, bevel=0.005)
        for k in range(9): p.pipe([(xx - 0.20 + 0.05 * k, 0.372, 0.408), (xx - 0.20 + 0.05 * k, 0.355, 0.410)], 0.007, 'Cloth', CREAM, seg=4)
    # 10 the headrest over there: up along its rods (the driver's own is part of the car)
    x, y, z = hinge(10)
    for part, xx in (('Lid10', x), ('Shell', -0.38)):
        p.part = part
        p.bx((xx, y, z), (0.27, 0.16, 0.095), 'Vinyl', worn(VINYL, 0.07, 0.2, 3), bevel=0.035, seg=3); p.pipe([(xx - 0.135, y, z), (xx - 0.135, y - 0.001, z)], 0.02, 'Vinyl', VINYL_DARK)
        for s in (-1, 1): p.pipe([(xx + s * 0.07, y - 0.05, z), (xx + s * 0.07, y - 0.17, z - 0.01)], 0.007, 'Chrome', '#c9ced6', seg=7)
    # 11 Mr. Huggles: his head tips back
    x, y, z = spot(11); p.part = 'Shell'
    fur = lambda v: mix('#a9743f', '#c48f56', 0.5 + 0.8 * rough(v, 0.05, 2))
    p.soft([((x, y - 0.130, z), (0.115, 0.135, 0.100)), ((x, y - 0.03, z), (0.080, 0.05, 0.075)), ((x - 0.085, y - 0.235, z + 0.05), (x - 0.115, y - 0.235, z + 0.17), 0.050, 0.047), ((x + 0.085, y - 0.235, z + 0.05), (x + 0.115, y - 0.235, z + 0.17), 0.050, 0.047), ((x - 0.095, y - 0.06, z + 0.02), (x - 0.165, y - 0.15, z + 0.08), 0.038, 0.034), ((x + 0.095, y - 0.06, z + 0.02), (x + 0.165, y - 0.15, z + 0.08), 0.038, 0.034)], 'Fur', fur, voxel=0.011, faces=900)
    p.soft([((x, y - 0.135, z + 0.045), (0.080, 0.095, 0.068))], 'Fur', '#e2c79a', voxel=0.012, faces=200)
    for s in (-1, 1): p.ball(G(x + s * 0.117, y - 0.235, z + 0.213), (0.030, 0.012, 0.030), 'Fur', '#e2c79a', seg=12)
    p.disc((x, y + 0.012, z), 0.060, 0.004, 'Rubber', SOOT, turn=(90, 0, 0), seg=18)
    p.ring(G(x, y + 0.002, z), 0.074, 0.011, 'Cloth', '#b3322c', seg=22, sides=6)
    for s in (-1, 1): p.soft([((x + s * 0.018, y - 0.008, z + 0.080), (x + s * 0.050, y - 0.004 + 0.010 * s, z + 0.078), 0.010, 0.022)], 'Cloth', '#b3322c', voxel=0.007, faces=70)
    p.pivot('Lid11', x, y + 0.012, z - 0.065)
    h = y + 0.105
    p.soft([((x, h, z), (0.102, 0.092, 0.090)), ((x, h - 0.025, z + 0.072), (0.048, 0.040, 0.042)), ((x - 0.078, h + 0.072, z), (0.034, 0.034, 0.020)), ((x + 0.078, h + 0.072, z), (0.034, 0.034, 0.020)), ((x, h - 0.08, z), (0.066, 0.02, 0.060))], 'Fur', fur, voxel=0.0095, faces=900)
    p.soft([((x, h - 0.027, z + 0.092), (0.036, 0.029, 0.030))], 'Fur', '#e2c79a', voxel=0.008, faces=130)
    p.ball(G(x, h - 0.008, z + 0.121), (0.014, 0.010, 0.010), 'Plain', '#1a1412', seg=10, gloss=0.8)
    p.ball(G(x - 0.036, h + 0.020, z + 0.080), (0.0135, 0.010, 0.0135), 'Plain', '#15100e', seg=10, gloss=0.95)
    for a in (-45, 45): p.bx((x + 0.036, h + 0.020, z + 0.090), (0.030, 0.006, 0.004), 'Cloth', '#22190f', turn=(0, 0, a))  # he has seen things
    p.pipe([(x - 0.020, h - 0.044, z + 0.115), (x, h - 0.038, z + 0.121), (x + 0.020, h - 0.044, z + 0.115)], 0.0028, 'Cloth', '#22190f', seg=4)
    # 12 the soda: its lid with the straw
    x, y, z = spot(12); p.part = 'Shell'
    p.lathe([(0.0, -0.09), (0.036, -0.09), (0.048, 0.085), (0.044, 0.085), (0.033, -0.082), (0.0, -0.082)], 'Paper', '#c23a30', c=G(x, y, z), seg=24, caps=False); p.lathe([(0.0395, -0.045), (0.0455, 0.045)], 'Paper', '#f0ead8', c=G(x, y, z), seg=24, caps=False); p.disc((x, y + 0.050, z), 0.043, 0.002, 'Glass', '#2a0d06', turn=(90, 0, 0), seg=20)
    say(p, 'HUGE', 0.030, (x, y, z - 0.0435), 'Plain', '#a02a24', turn=(4, 0, 0))
    p.pivot('Lid12', x, y + 0.086, z + 0.045)
    p.lathe([(0.051, -0.004), (0.052, 0.006), (0.046, 0.010), (0.044, 0.007), (0.0, 0.008)], 'Plain', '#e9ebee', c=G(x, y + 0.086, z), seg=24, caps=False); p.lathe([(0.0, -0.002), (0.049, -0.004)], 'Plain', '#c9cbd0', c=G(x, y + 0.086, z), seg=24, caps=False)
    p.pipe([(x + 0.005, y + 0.08, z), (x + 0.008, y + 0.155, z - 0.004), (x - 0.012, y + 0.190, z - 0.032)], 0.0045, 'Plain', '#d8453a', seg=6)
    # 14 the cool box
    x, y, z = spot(14); p.part = 'Shell'
    p.bx((x, y - 0.075, z), (0.36, 0.205, 0.23), 'Plain', '#2d6fa8', bevel=0.022, seg=3, gloss=0.6); p.bx((x, y + 0.0285, z), (0.31, 0.003, 0.18), 'Rubber', '#11202c'); p.bx((x, y - 0.07, z + 0.1155), (0.12, 0.05, 0.004), 'Plain', '#e9ebee', bevel=0.002); say(p, 'BAIT', 0.040, (x, y - 0.071, z + 0.1185), 'Plain', '#2a5a80', turn=(0, 180, 0))
    p.pivot('Lid14', x, y + 0.030, z - 0.115)
    p.bx((x, y + 0.055, z), (0.375, 0.050, 0.245), 'Plain', '#e4e6e8', bevel=0.018, seg=3, gloss=0.6); p.pipe([(x - 0.195, y + 0.045, z), (x - 0.190, y + 0.105, z), (x + 0.190, y + 0.105, z), (x + 0.195, y + 0.045, z)], 0.010, 'Plain', '#c9ccd0', seg=8, smooth_path=2)
    # 15 the mirror swings round
    x, y, z = spot(15); p.part = 'Shell'
    p.pipe([(x, y + 0.02, z + 0.015), (x, 1.44, z + 0.075), (x, 1.464, z + 0.08)], 0.008, 'Metal', '#22242a', seg=7); p.bx((x, 1.458, z + 0.08), (0.07, 0.016, 0.05), 'Plain', '#1a1a1c', bevel=0.005)
    p.pivot('Lid15', x, y, z + 0.012)
    m = M(x, y, z, 0, 0, 0)
    p.bx((x, y, z + 0.006), (0.262, 0.074, 0.030), 'Plain', '#1a1a1c', bevel=0.013, seg=2); p.bx((x, y, z - 0.0085), (0.250, 0.062, 0.003), 'Chrome', '#8b9199', bevel=0.001)
    p.pivot('MirrorGlass', x, y, z)  # its uv is the picture's: 0..1, the other way round as in any mirror
    p.mesh([G(x - 0.120, y - 0.027, z - 0.0106), G(x + 0.120, y - 0.027, z - 0.0106), G(x + 0.120, y + 0.027, z - 0.0106), G(x - 0.120, y + 0.027, z - 0.0106)], [(0, 1, 2, 3)], 'Chrome', '#c9d2da', uvs=[(1, 0), (0, 0), (0, 1), (1, 1)], smooth=0)


def loose(p):
    """What swings, turns or rattles, and the mirrors on the doors."""
    x, y, z = spot(1)
    p.pivot('SteerWheel', x, y, z)
    m = M(x, y, z, 20)
    p.ring((0, 0, 0), 0.190, 0.0135, 'Leather', worn('#1d1713', 0.1, 0.1), m=m @ kit.turn(90, 0, 0), seg=44, sides=10)
    for a in (-90, 90, 180): p.bx((0, 0, 0), (0.030, 0.150, 0.014), 'Chrome', '#aab0b7', bevel=0.004, m=m @ E(0, 0, a) @ Matrix.Translation(G(0, 0.115, 0.006)))
    p.lathe([(0.0, -0.018), (0.056, -0.018), (0.064, -0.006), (0.058, 0.0), (0.0, 0.0)], 'Plain', '#17120e', m=m @ kit.turn(-90, 0, 0), seg=26, caps=False)
    # fluffy dice
    p.pivot('Dice', 0, 1.318, 0.52)
    for k, (dx, dy, a) in enumerate(((-0.026, -0.115, 14), (0.030, -0.150, -22))):
        p.pipe([(0, 1.318, 0.52), (dx, 1.318 + dy + 0.024, 0.52)], 0.0015, 'Cloth', '#e9ebee', seg=4)
        p.bx((dx, 1.318 + dy, 0.52), (0.048, 0.048, 0.048), 'Fur', '#e8688e', bevel=0.010, seg=3, turn=(0, a, 6 * (1 - 2 * k)))
        q = M(dx, 1.318 + dy, 0.52, 0, a, 6 * (1 - 2 * k))
        for u, v in ((-0.013, -0.013), (0.013, 0.013), (0, 0)) if k == 0 else ((-0.012, -0.012), (-0.012, 0.012), (0.012, -0.012), (0.012, 0.012)):
            for t in (0, 90, 180): p.disc((0, 0, 0), 0.0048, 0.002, 'Plain', '#f4eee2', seg=8, m=q @ E(0, t, 0) @ Matrix.Translation(G(u, v, -0.0245)))
    # a hula girl on the dashboard: from the hips up
    p.part = 'Shell'
    hx, hy, hz = -0.02, 1.118, 0.93
    p.disc((hx, hy + 0.006, hz), 0.026, 0.012, 'Plain', '#2f6f4a', turn=(90, 0, 0), seg=16); p.soft([((hx - 0.007, hy + 0.012, hz), (hx - 0.007, hy + 0.045, hz), 0.006, 0.009), ((hx + 0.007, hy + 0.012, hz), (hx + 0.007, hy + 0.045, hz), 0.006, 0.009)], 'Skin', '#b57a52', voxel=0.004, faces=80)
    p.pivot('Hula', hx, hy + 0.045, hz)
    p.lathe([(0.027, -0.027), (0.020, -0.010), (0.013, 0.006), (0.0, 0.007)], 'Leaf', '#a9b04a', c=G(hx, hy + 0.045, hz), seg=16, caps=False, wave=lambda a, t: 1 + 0.12 * math.sin(a * 9))
    p.soft([((hx, hy + 0.052, hz), (hx, hy + 0.082, hz), 0.0105, 0.0125), ((hx, hy + 0.105, hz), (0.0115, 0.013, 0.0115)), ((hx - 0.012, hy + 0.084, hz), (hx - 0.030, hy + 0.068, hz - 0.006), 0.0045, 0.0038), ((hx + 0.012, hy + 0.084, hz), (hx + 0.026, hy + 0.104, hz - 0.006), 0.0045, 0.0038)], 'Skin', '#b57a52', voxel=0.0036, faces=260)
    p.soft([((hx, hy + 0.110, hz + 0.004), (0.0145, 0.013, 0.013)), ((hx, hy + 0.085, hz + 0.010), (0.013, 0.024, 0.006))], 'Hair', '#1d1310', voxel=0.004, faces=120); p.ring(G(hx, hy + 0.083, hz), 0.0135, 0.0035, 'Cloth', '#e8688e', seg=14, sides=5, rot=(12, 0, 0)); p.ball(G(hx + 0.012, hy + 0.115, hz - 0.006), 0.0045, 'Cloth', '#f2d14a', seg=7)
    # mirrors on the doors
    p.part = 'Shell'
    for s in (-1, 1):
        p.pipe([(s * 0.865, 1.045, 0.99), (s * 0.955, 1.085, 0.985)], 0.013, 'Chrome', '#c9ced6', seg=8); p.bx((s * 0.985, 1.112, 0.985), (0.150, 0.100, 0.045), 'Chrome', '#c3c8cf', bevel=0.018, seg=3, turn=(0, s * 14, 0))
        if s > 0: p.bx((s * 0.980, 1.112, 0.961), (0.125, 0.078, 0.003), 'Chrome', '#8b9199', turn=(0, s * 14, 0))
    p.pivot('SideGlass', -0.985, 1.112, 0.985)
    q = M(-0.985, 1.112, 0.985, 0, -14, 0)
    p.mesh([q @ G(-0.063, -0.040, -0.0245), q @ G(0.063, -0.040, -0.0245), q @ G(0.063, 0.040, -0.0245), q @ G(-0.063, 0.040, -0.0245)], [(0, 1, 2, 3)], 'Chrome', '#c9d2da', uvs=[(1, 0), (0, 0), (0, 1), (1, 1)], smooth=0)


def panes(p):
    """All the glass. Thin, seen from both sides."""
    def pane(part, corners, col='#ffffff'):
        p.part = part
        vs = [G(*c) for c in corners]
        p.mesh(vs, [(0, 1, 2, 3), (3, 2, 1, 0)], 'Glass', col, uvs=[(0, 0), (1, 0), (1, 1), (0, 1)], smooth=0)
    a, b = rail(0, 0.0), rail(0, 0.99)
    pane('Glass', [(-0.80, 1.060, 1.175), (0.80, 1.060, 1.175), (0.695, 1.470, 0.640), (-0.695, 1.470, 0.640)])
    pane('Glass', [(0.79, 1.025, -2.395), (-0.79, 1.025, -2.395), (-0.68, 1.468, -2.060), (0.68, 1.468, -2.060)])
    for s in (-1, 1):
        x0, y0 = rail(0, 0); x1, y1 = rail(0, 1); x0 -= 0.012; x1 -= 0.012
        pane('Glass', [(s * x0, y0, -1.42), (s * x0, y0, -2.27), (s * x1, y1, -1.94), (s * x1, y1, -1.41)])
        k = 0 if s < 0 else 1
        pane(f'Window{k}', [(s * x0, y0 - 0.02, 1.13), (s * x0, y0 - 0.02, -0.24), (s * x1, y1, -0.25), (s * x1, y1, 0.61)])
        pane(f'Window{k + 2}', [(s * x0, y0 - 0.02, -0.32), (s * x0, y0 - 0.02, -1.25), (s * x1, y1, -1.25), (s * x1, y1, -0.33)])


def tyre():
    """A wheel with its middle at 0; its outside looks along -x (the game's), to the left."""
    p = Piece('WagonWheel'); p.part = 'WagonWheel'
    m = kit.turn(0, 90, 0)  # the lathe's axis comes to lie along +x here, which is the game's -x
    p.lathe([(0.0, -0.09), (0.20, -0.095), (0.30, -0.088), (0.325, -0.070), (0.330, -0.04), (0.330, 0.04), (0.325, 0.070), (0.300, 0.088), (0.215, 0.092), (0.205, 0.070)], 'Rubber', '#17181b', m=m, seg=30, caps=False)
    p.lathe([(0.262, 0.0905), (0.236, 0.0925)], 'Rubber', '#d8d2c2', m=m, seg=30, caps=False)
    p.lathe([(0.207, 0.075), (0.196, 0.090), (0.150, 0.078), (0.120, 0.090), (0.070, 0.102), (0.0, 0.106)], 'Chrome', '#c3c8cf', m=m, seg=30, caps=False)
    for k in range(12):
        a = 2 * math.pi * k / 12
        p.box((0.084, math.cos(a) * 0.168, math.sin(a) * 0.168), (0.010, 0.030, 0.022), 'Plain', '#2a2c30', rot=(math.degrees(a), 0, 0))
    return p


def wagon():
    p = Piece('Wagon')
    shell(p); dashboard(p); console(p); seat(p, -0.38); seat(p, 0.38); backseat(p); doors(p); lids(p); loose(p)
    light(p, rays=22, reach=0.42, strong=0.85, floor=0.10)
    panes(p)
    return p


def looks(name, p, at_, to, fov=70, size=(900, 600), hide=(), samples=16, lamp=None):
    obs = p.objects(show=True)[1]
    for o in obs:
        if o.name in hide or o.name.startswith('Window') or o.name == 'Glass': o.hide_render = True
    sc = bpy.context.scene
    c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera = c
    c.location = G(*at_); c.rotation_euler = (G(*to) - c.location).to_track_quat('-Z', 'Y').to_euler(); c.data.angle = math.radians(fov); c.data.clip_start = 0.02
    l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'SUN')); l.data.energy = 2.2; l.data.angle = 0.2; l.rotation_euler = (0.7, 0.35, 0.5); sc.collection.objects.link(l)
    extra = [c, l]
    if lamp:
        q = bpy.data.objects.new('q', bpy.data.lights.new('q', 'POINT')); q.data.energy = 14; q.data.shadow_soft_size = 0.1; q.location = G(*lamp); sc.collection.objects.link(q); extra.append(q)
    kit.render(os.path.join(WORK, name + '.png'), c, size, samples, world=(0.55, 0.6, 0.68))
    for o in obs + extra: bpy.data.objects.remove(o)


SHOTS = {'wagon1': ((-3.4, 1.9, 4.4), (0, 0.75, 0), 45, None), 'wagon2': ((3.2, 2.1, -4.6), (0, 0.8, -0.2), 45, None), 'inside1': ((-0.38, 1.26, 0.02), (-0.1, 1.05, 0.9), 85, 1), 'inside2': ((-0.14, 1.28, -0.02), (0.35, 0.75, -0.9), 85, 1),
         'window': ((-1.36, 1.66, 0.28), (0.1, 0.8, 0.3), 70, 1), 'low': ((0.30, 1.2, 0.0), (-0.75, 0.55, 0.5), 80, 1), 'left': ((-0.38, 1.26, 0.02), (-0.8, 0.85, 0.5), 80, 1), 'behind': ((-0.4, 1.7, -3.6), (0, 0.8, -1.5), 60, None)}

if __name__ == '__main__':  # python3 wagon.py [draft] [names of SHOTS]
    kit.clear()
    if 'draft' in sys.argv: light = lambda p, **k: p
    p = wagon(); print(p.faces(), 'faces')
    w = tyre()
    for s in (-1, 1):
        for z in (FRONT, BACK): p.merge(w, M(s * 0.80, 0.33, z, 0, 0 if s < 0 else 180, 0), part='Wheels')
    for n in [a for a in sys.argv[1:] if a in SHOTS] or SHOTS:
        at_, to, fov, lamp = SHOTS[n]; looks(n, p, at_, to, fov, lamp=(0, 1.38, 0.1) if lamp else None, samples=10)
