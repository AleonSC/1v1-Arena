"""What people hold, what drives past, and the cruiser. Things for the hand are gripped at their (0, 0, 0)."""
from layby import *
import cars

KRAFT, TAPE = '#a98250', '#d8c79a'


def package():
    """The contraband: whatever it is, it's wrapped in brown paper and fools nobody. All of it is 'Goods', which the shader prints in yellow."""
    p = Piece('Package'); p.part = 'Package'
    p.bx((0, 0, 0), (0.150, 0.062, 0.100), 'Goods', worn(KRAFT, 0.12, 0.04), bevel=0.012, seg=2)
    p.bx((0, 0, 0), (0.153, 0.065, 0.022), 'Goods', TAPE, bevel=0.006); p.bx((0.028, 0, 0), (0.022, 0.066, 0.103), 'Goods', TAPE, bevel=0.006)
    say(p, 'TOTALLY', 0.020, (-0.028, 0.0330, 0.027), 'Goods', '#22242a', turn=(90, 0, 0), deep=0.001); say(p, 'FLOUR', 0.020, (-0.028, 0.0330, -0.027), 'Goods', '#22242a', turn=(90, 0, 0), deep=0.001)
    say(p, 'NOT DRUGS', 0.019, (-0.020, 0.012, -0.0515), 'Goods', '#a02a24', deep=0.001)
    return light(p, reach=0.03, strong=0.4)


def bag():
    """A gym bag on the seat, open. Its middle is where the hand goes."""
    p = Piece('Bag'); p.part = 'Bag'
    cloth = worn('#23415f', 0.12, 0.08)
    def side(a, t):
        """Round its rim (a) and up its side (t)."""
        x, z = math.copysign(abs(math.cos(a)) ** 0.55, math.cos(a)) * 0.205, math.copysign(abs(math.sin(a)) ** 0.55, math.sin(a)) * 0.125
        k = 0.90 + 0.13 * math.sin(math.pi * min(1, t * 1.15)) - 0.10 * t
        return (x * k, -0.150 + 0.185 * t + 0.014 * t * math.cos(2 * a + 0.4), z * k)
    ring_ = steps(0, 2 * math.pi, 30)
    p.sheet3(side, ring_, steps(0, 1, 7), 'Cloth', cloth); p.sheet3(lambda a, t: tuple(c * (0.965 if i != 1 else 1) for i, c in enumerate(side(a, t))), ring_, steps(0, 1, 7), 'Cloth', '#16222f', flip=True)
    p.sheet3(lambda a, t: tuple((Vector(side(a, 0)) * t + Vector((0, -0.150, 0)) * (1 - t))), ring_, [0, 1], 'Cloth', '#16222f', both=True)
    p.pipe([side(a, 1.0) for a in ring_], 0.006, 'Metal', '#b9bec6', seg=5)
    for s in (-1, 1):
        p.pipe([(-0.10, -0.10, s * 0.122), (-0.095, 0.02, s * 0.118), (-0.075, 0.075, s * 0.135), (0.0, 0.092, s * 0.142), (0.075, 0.070, s * 0.135), (0.095, 0.02, s * 0.118), (0.10, -0.10, s * 0.122)], 0.010, 'Cloth', '#e6ded0', seg=6, flat=0.4, smooth_path=3)
        p.pipe([(s * 0.205, -0.045, 0), (s * 0.232, -0.02, 0), (s * 0.232, 0.01, 0), (s * 0.200, 0.02, 0)], 0.007, 'Cloth', '#e6ded0', seg=6, smooth_path=2)
    say(p, 'GYM', 0.075, (0, -0.045, -0.1285), 'Plain', '#e6ded0', deep=0.004)
    # a sock, and a towel
    p.soft([((-0.12, 0.030, 0.02), (-0.18, 0.045, 0.06), 0.022, 0.019), ((-0.18, 0.045, 0.06), (-0.225, -0.005, 0.07), 0.019, 0.015)], 'Cloth', '#e4e0d6', voxel=0.009, faces=130); p.ring(G(-0.225, 0.000, 0.070), 0.016, 0.003, 'Cloth', '#a02a24', rot=(20, 60, 0), seg=12, sides=4)
    return light(p, reach=0.16, strong=0.9)


def torch():
    """A torch as long as a forearm. Gripped in the middle, it points along +z."""
    p = Piece('Torch'); p.part = 'Torch'
    r = kit.turn(90, 0, 0)
    p.lathe([(0.0, -0.17), (0.017, -0.17), (0.019, -0.16), (0.017, -0.15), (0.0165, 0.085), (0.029, 0.115), (0.030, 0.150), (0.027, 0.152), (0.024, 0.138)], 'Metal', '#1d1f24', m=r, seg=22, caps=False)
    for k in range(10): p.ring(G(0, 0, -0.105 + 0.013 * k), 0.0170, 0.0014, 'Metal', '#33363d', rot=(90, 0, 0), seg=16, sides=4)
    p.lathe([(0.025, 0.142), (0.012, 0.147), (0.0, 0.148)], 'Head', '#fff6e0', m=r, seg=20, caps=False); p.bx((0, 0.018, 0.06), (0.012, 0.006, 0.020), 'Rubber', '#101114', bevel=0.002)
    return p


def notebook():
    """Held open in the left hand; its pages look up (+y), and are read from -z."""
    p = Piece('Notebook'); p.part = 'Notebook'
    p.bx((0, -0.005, 0.02), (0.090, 0.008, 0.135), 'Leather', '#23201c', bevel=0.003); p.bx((0, 0.001, 0.02), (0.082, 0.006, 0.127), 'Paper', '#efe9d6')
    for k in range(8): p.bx((0, 0.0045, 0.062 - k * 0.013), (0.066, 0.0006, 0.0012), 'Plain', '#8fa3bf')
    for k in range(3): p.pipe([(-0.028 + 0.008 * i, 0.0050, 0.064 - k * 0.013 + 0.003 * math.sin(i * 2.3 + k)) for i in range(6 - k)], 0.0008, 'Plain', '#22242a', seg=3)
    for k in range(9): p.ring(G(-0.034 + 0.0085 * k, 0.002, 0.086), 0.0055, 0.0009, 'Chrome', '#c9ced6', rot=(0, 90, 0), seg=10, sides=4)
    p.part = 'Pen'; p.lathe([(0.0, -0.045), (0.0035, -0.035), (0.0042, 0.055), (0.0032, 0.085), (0.0, 0.088)], 'Plain', '#22406a', m=kit.turn(90, 0, 0), seg=9, caps=False)
    return p


def crowbar():
    p = Piece('Crowbar'); p.part = 'Crowbar'
    p.tube([G(0, 0, -0.22), G(0, 0, 0.26), G(0, 0.03, 0.33), G(0, 0.075, 0.33), G(0, 0.095, 0.29)], [0.010, 0.010, 0.010, 0.010, 0.004], 'Metal', '#a02a24', seg=7, smooth_path=3); p.bx((0, -0.004, -0.245), (0.026, 0.006, 0.07), 'Metal', '#a9afb5', turn=(12, 0, 0), bevel=0.002)
    return p


def terminal():
    """The computer in the cruiser's window: it looks along -x, at somebody by the driver's door. Its foot is at (0, 0, 0)."""
    p = Piece('Terminal'); p.part = 'Terminal'
    p.pipe([(0.10, -0.04, 0), (0.02, 0.0, 0), (0, 0.05, 0)], 0.014, 'Metal', '#22242a', smooth_path=2); p.bx((-0.05, 0.062, 0), (0.20, 0.022, 0.32), 'Plain', '#24262b', bevel=0.006)
    for a in range(4):
        for b in range(11): p.bx((-0.125 + a * 0.034, 0.076, -0.125 + b * 0.025), (0.026, 0.006, 0.019), 'Plain', '#4b5058')
    p.bx((0.066, 0.175, 0), (0.018, 0.225, 0.32), 'Plain', '#24262b', bevel=0.006, turn=(0, 0, -10))
    p.part = 'Screen'; q = M(0.0555, 0.177, 0, 0, 0, -10)
    p.mesh([q @ G(0, a, b) for a, b in ((-0.098, 0.142), (-0.098, -0.142), (0.098, -0.142), (0.098, 0.142))], [(0, 1, 2, 3), (3, 2, 1, 0)], 'Glow', '#1c3a5c', uvs=[(0, 0), (1, 0), (1, 1), (0, 1)], smooth=0)
    def on(right, high): return (0.0525 + high * math.sin(math.radians(10)), 0.177 + high * math.cos(math.radians(10)), -right)
    def patch(right, high, wide, tall, col): p.bx(on(right, high), (0.001, tall, wide), 'Glow', col, turn=(0, 0, -10))
    patch(0, 0.083, 0.280, 0.026, '#3f6ea6'); say(p, 'COUNTY RECORDS', 0.017, on(0, 0.078), 'Glow', '#e6f2ff', turn=(10, 90, 0), deep=0.001)
    patch(-0.092, 0.012, 0.072, 0.092, '#2f5478'); patch(-0.092, 0.026, 0.026, 0.034, '#7fa6c8'); patch(-0.092, -0.013, 0.050, 0.030, '#7fa6c8')  # whoever it is
    for k, (what, wide) in enumerate((('NAME', 0.105), ('BORN', 0.060), ('CAR', 0.085), ('WANTED', 0.040))):
        y = 0.046 - k * 0.026
        say(p, what, 0.011, on(-0.022, y - 0.004), 'Glow', '#8fb4d6', turn=(10, 90, 0), deep=0.001); patch(0.018 + wide / 2, y, wide, 0.009, '#c9dff2')
    say(p, 'HOLD ON...', 0.014, on(0, -0.078), 'Glow', '#ffd27a', turn=(10, 90, 0), deep=0.001)
    return p


def truck():
    """What thunders by with every light on. Its nose looks along +z, its middle is at (0, 0, 0) on the road."""
    p = Piece('Truck'); p.part = 'Truck'
    red = worn('#a3281f', 0.06, 0.8)
    p.bx((0, 2.35, -1.6), (2.50, 2.75, 10.6), 'Plain', worn('#c9ccd0', 0.05, 0.9), bevel=0.04)
    for k in range(20): p.bx((0, 2.35, -6.6 + k * 0.53), (2.53, 2.60, 0.05), 'Metal', '#a9adb3')
    p.bx((0, 0.86, -0.6), (1.1, 0.24, 12.4), 'Metal', '#1a1b1f'); p.bx((0, 1.75, 4.75), (2.36, 2.10, 1.55), 'Paint', red, bevel=0.12, seg=3); p.bx((0, 1.45, 6.05), (1.70, 1.15, 1.75), 'Paint', red, bevel=0.14, seg=3)
    p.bx((0, 2.35, 5.50), (2.02, 0.66, 0.08), 'Glass', '#0a0d12', turn=(-8, 0, 0), bevel=0.03); p.bx((0, 1.42, 6.94), (1.16, 0.98, 0.06), 'Chrome', '#c9ced6', bevel=0.03)
    for k in range(8): p.bx((-0.49 + 0.14 * k, 1.42, 6.98), (0.05, 0.88, 0.03), 'Plain', '#17181a')
    p.bx((0, 0.66, 6.95), (2.44, 0.40, 0.24), 'Chrome', '#c9ced6', bevel=0.06)
    for s in (-1, 1):
        p.bx((s * 1.185, 2.30, 4.85), (0.03, 0.60, 0.85), 'Glass', '#0a0d12', bevel=0.02); p.pipe([(s * 1.05, 1.2, 3.80), (s * 1.05, 3.95, 3.80)], 0.075, 'Chrome', '#c9ced6', seg=12)
        p.bx((s * 0.98, 1.02, 6.62), (0.42, 0.30, 0.22), 'Plain', '#22242a', bevel=0.05); p.disc((s * 0.98, 1.02, 6.75), 0.125, 0.03, 'Head', '#fff1d0', seg=18); p.bx((s * 0.95, 0.88, 6.05), (0.50, 0.10, 1.5), 'Paint', red, bevel=0.04)
        for z in (5.95, 1.9, 0.75, -4.9, -6.0):
            p.lathe([(0.0, -0.16), (0.40, -0.16), (0.50, -0.12), (0.52, 0.0), (0.50, 0.12), (0.40, 0.16), (0.0, 0.14)], 'Rubber', '#141518', m=M(s * 1.02, 0.52, z, 0, 90, 0) @ kit.turn(90, 0, 0), seg=20, caps=False); p.disc((s * 1.185, 0.52, z), 0.24, 0.03, 'Chrome', '#a9afb5', turn=(0, 90 * s, 0), seg=14)
        for k in range(9): p.bx((s * 1.275, 1.06, -6.4 + k * 1.2), (0.03, 0.06, 0.14), 'Head' if k % 2 else 'Tail', '#ffb040' if k % 2 else '#ff2418')
        say(p, 'BIG LOU\'S BURGERS', 0.78, (s * 1.285, 2.55, -1.5), 'Plain', '#a02a24', turn=(0, -90 * s, 0), deep=0.03); say(p, 'NOBODY ASKS WHAT\'S INSIDE', 0.34, (s * 1.285, 1.75, -1.5), 'Plain', '#22242a', turn=(0, -90 * s, 0), deep=0.03)
        p.bx((s * 0.95, 1.0, -6.93), (0.30, 0.16, 0.05), 'Tail', '#ff2418')
    for k in range(5): p.bx((-0.80 + 0.40 * k, 2.90, 5.30), (0.12, 0.07, 0.08), 'Head', '#ffc060', bevel=0.02)
    say(p, 'HOW\'S MY DRIVING?  DON\'T CARE', 0.13, (0, 2.0, -6.945), 'Plain', '#22242a', deep=0.02)
    return light(p, rays=12, reach=0.7, strong=0.7, floor=0.25)


def cruiser():
    """Getaway's police car, turned to the front of this game, with the ghost of a dog's nose on its windows."""
    q = cars.police(); p = Piece('Cruiser')
    p.merge(q, Matrix.Identity(4), part='Cruiser')
    return p


def traffic():
    out = []
    for f, name in ((cars.plain, 'Saloon'), (cars.van, 'Van')):
        q = f(); p = Piece(name); p.merge(q, Matrix.Identity(4), part=name)
        w = cars.wheel('W', *((cars.SALOON, cars.SALOON_WHEELS, 0.34) if name == 'Saloon' else (cars.VAN, cars.VAN_WHEELS, 0.37)))
        for x, y in (cars.SALOON_WHEELS if name == 'Saloon' else cars.VAN_WHEELS): p.merge(w, Matrix.Translation((x, y, 0.34 if name == 'Saloon' else 0.37)) @ (kit.turn(0, 0, 180) if x > 0 else Matrix.Identity(4)), part=name)
        out.append(p)
    return out


def small(): return [package(), bag(), torch(), notebook(), crowbar(), terminal()]


def big():
    c = cruiser()
    w = cars.wheel('W', cars.SALOON, cars.SALOON_WHEELS, 0.34)
    for x, y in cars.SALOON_WHEELS: c.merge(w, Matrix.Translation((x, y, 0.34)) @ (kit.turn(0, 0, 180) if x > 0 else Matrix.Identity(4)), part='Cruiser')
    return [c, *traffic(), truck()]


if __name__ == '__main__':
    kit.clear()
    which = sys.argv[1:]
    if not which or 'small' in which:
        q = Piece('All'); q.part = 'All'
        for i, p in enumerate(small()): q.merge(p, M((i % 3) * 0.55, 0, -(i // 3) * 0.6, 0, 0, 0), part='All')
        show(q, 'small', view=(0.25, 1, 0.9), size=(900, 700), samples=10)
    if 'big' in which:
        for p in big(): show(p, p.name, view=(0.8, -1, 0.35), size=(500, 380), samples=6)
