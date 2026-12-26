"""The cars. The police car, the taxi and the rest of the traffic are RE4R's saloon and van and Hanging Woman's cars from Model-Storage, the
robber's is the Racing Game's supercar. Every body is a part of its own and stands on the floor with its middle at 0; the wheels are apart, with
their middle at 0, for the game to turn."""
from bench import *

BLACK, WHITE = '#15161a', '#e9ebee'


def look(paint, trim='#202227', kind='Paint'):
    """RE4R's names for what a car is made of."""
    def f(mt, col):
        if mt.startswith(('Car paint', 'CarPaint')): return kind, paint
        if mt in ('Auto glass', 'CarGlass', 'Glass'): return 'Glass', '#0a0d12'
        if mt in ('Chrome', 'Rim'): return 'Chrome', '#c9ced6'
        if mt in ('Headlamp', 'Headlight'): return 'Head', '#fff1d0'
        if mt in ('Tail lamp', 'LampRed', 'Taillight'): return 'Tail', '#ff2418'
        if mt == 'LampAmber': return 'Glow', '#6a2f06'
        if mt in ('Tyre', 'Rubber'): return 'Rubber', '#17181b'
        if mt == 'Paper': return 'Plain', '#e8e4d2'
        return 'Plain', trim
    return f


def split(wheels, radius, body='Body'):
    """Takes the wheels off: one of them is kept, the front right one."""
    def f(mid, mt, size):
        for n, (x, y) in enumerate(wheels):
            if abs(mid.x - x) < 0.24 and abs(mid.y - y) < 0.2 and abs(mid.z - radius) < 0.16 and size.z < radius * 2.1 and size.y < radius * 2.1 and size.x < 0.5:
                return 'Wheel' if n == 0 else None
        return body
    return f


def islands(path):
    """Where the wheels of a model are: for whoever sets the numbers below."""
    p = Piece('x')
    seen = []
    stored(p, path, look(WHITE), sort=lambda c, mt, s: seen.append((mt, tuple(round(v, 2) for v in c), tuple(round(v, 2) for v in s))) or 'Body')
    for s in sorted(set(seen)): print(s)


SALOON = 'RE4R/Saloon car 1'
VAN = 'RE4R/Panel van 1'
COUPE = 'Hanging Woman/Car A'
SUPER = 'Racing Game/Supercar (black)'

TURNED = kit.turn(0, 0, 180)  # they look along +y in there


def light(p, rays=16):
    p.bake(rays=rays, reach=0.5, strong=0.8, floor=0.2)
    return p


def wheel(name, path, spots, radius, turned=True):
    """The front right wheel of a model, with its middle at 0. Its outside looks along -x."""
    p = Piece(name)
    f = split(spots, radius)
    q = Piece('all')
    m = TURNED if turned else Matrix.Identity(4)
    stored(q, path, look(WHITE), sort=lambda c, mt, s: 'Wheel' if f(c, mt, s) == 'Wheel' else None, m=m)
    pts = [Vector(v) for b in q.bins.values() for v in b['v']]
    lo, hi = Vector(map(min, zip(*pts))), Vector(map(max, zip(*pts)))
    c = (lo + hi) / 2
    out = -1 if c.x < 0 else 1
    p.part = name
    for (part, mat), b in q.bins.items(): b['v'] = [tuple(Vector(v) - c) for v in b['v']]
    p.merge(q, kit.scale(-out, 1, 1) if out > 0 else Matrix.Identity(4), part=name)
    # Spokes and a brake disc: they are seen going round.
    r = (hi.z - lo.z) / 2
    for i in range(5):
        p.box((-0.09, 0, 0), (0.035, r * 0.16, r * 1.24), 'Metal', '#8d949c', bevel=0.012, seg=1, rot=(i * 36, 0, 0))
    p.cyl((-0.10, 0, 0), r * 0.17, 0.05, 'Chrome', '#c9ced6', seg=12, rot=(0, 90, 0))
    p.cyl((0.02, 0, 0), r * 0.62, 0.03, 'Metal', '#4c5157', seg=20, rot=(0, 90, 0))
    return p


SALOON_WHEELS = ((0.8, 1.32), (-0.8, 1.32), (0.8, -1.31), (-0.8, -1.31))
VAN_WHEELS = ((0.89, 1.6), (-0.89, 1.6), (0.89, -1.55), (-0.89, -1.55))
COUPE_WHEELS = ((0.83, 1.4), (-0.83, 1.4), (0.83, -1.38), (-0.83, -1.38))


def saloon(name, paint, kind='Paint', panel=None, cuts=()):
    p = Piece(name); p.part = name
    stored(p, SALOON, look(paint, kind=kind), sort=split(SALOON_WHEELS, 0.34, name) and (lambda c, mt, s: name if split(SALOON_WHEELS, 0.34)(c, mt, s) == 'Body' else None), m=TURNED, panel=panel, cuts=cuts)
    p.box((0, 0, 0.36), (1.46, 3.7, 0.22), 'Rubber', '#0d0e10')  # what's under it
    for s in (-1, 1):
        for y in (-1.32, 1.31): p.cyl((s * 0.68, y, 0.36), 0.36, 0.34, 'Rubber', '#0a0a0c', seg=14, rot=(0, 90, 0))  # the dark of the wheel arches
    return p


def police():
    """A cruiser of the old school: black, with white doors and roof."""
    def panel(c, n):
        if c.z > 0.97 and abs(n.z) > 0.6 and abs(c.y) < 1.1: return WHITE  # the roof
        return WHITE if -1.14 < c.y < 0.77 and abs(c.x) > 0.7 and c.z < 0.98 and abs(n.x) > 0.5 else None
    p = saloon('Police', BLACK, panel=panel, cuts=((1, -1.13), (1, 0.76), (1, -0.26)))
    # The bar on the roof.
    p.box((0, 0.10, 1.50), (1.20, 0.30, 0.05), 'Plain', '#1a1b1f', bevel=0.02)
    for x in (-0.42, 0.42): p.box((x, 0.10, 1.465), (0.09, 0.2, 0.05), 'Chrome', '#b9bec6')
    for s, kind in ((1, 'Red'), (-1, 'Blue')):
        for i, x in enumerate((0.21, 0.47)):
            p.box((s * x, 0.10, 1.575), (0.235, 0.25, 0.115), kind, '#ffffff', bevel=0.035, seg=2)
        p.box((s * 0.595, 0.10, 1.575), (0.02, 0.27, 0.12), 'Chrome', '#c9ced6')
    p.box((0, 0.10, 1.57), (0.16, 0.24, 0.10), 'Glow', '#cfe4ff', bevel=0.02)
    # Strobes behind the grille and on the back shelf.
    for s, kind in ((1, 'Red'), (-1, 'Blue')):
        p.box((s * 0.24, -2.175, 0.655), (0.13, 0.03, 0.07), kind, '#ffffff', bevel=0.01, seg=1)
        p.box((s * 0.36, 1.60, 1.045), (0.22, 0.05, 0.05), kind, '#ffffff', bevel=0.01, seg=1)
    # The push bar.
    for s in (-1, 1):
        p.tube([(s * 0.30, -2.16, 0.36), (s * 0.30, -2.33, 0.42), (s * 0.30, -2.35, 0.80), (s * 0.30, -2.27, 0.90)], 0.032, 'Metal', '#24262b', seg=8)
        p.box((s * 0.30, -2.375, 0.60), (0.09, 0.03, 0.40), 'Rubber', '#101114', bevel=0.01, seg=1)
    for z in (0.46, 0.62, 0.80): p.tube([(-0.62 if z < 0.7 else -0.42, -2.34, z), (0.62 if z < 0.7 else 0.42, -2.34, z)], 0.028, 'Metal', '#24262b', seg=8)
    # Spotlight, aerial, words.
    p.cyl((-0.80, -0.78, 1.04), 0.065, 0.12, 'Chrome', '#c9ced6', seg=14, rot=(90, 0, 0)); p.cyl((-0.80, -0.845, 1.04), 0.055, 0.012, 'Glow', '#bcd4ff', seg=14, rot=(90, 0, 0))
    p.tube([(0.5, 1.75, 0.92), (0.5, 1.84, 1.62)], 0.006, 'Plain', '#111214', seg=5)
    for s in (-1, 1):
        words(p, 'POLICE', 0.36, Matrix.Translation((s * 0.905, 0.18, 0.63)) @ kit.turn(0, 0, 90 * s), 'Plain', '#15161a', deep=0.012)
        words(p, 'TO PROTECT AND PURSUE', 0.062, Matrix.Translation((s * 0.905, 0.18, 0.42)) @ kit.turn(0, 0, 90 * s), 'Plain', '#4a4e57', deep=0.012)
        p.box((s * 0.893, 0.18, 0.80), (0.012, 1.78, 0.03), 'Plain', '#c9a13a')
    words(p, 'POLICE', 0.22, Matrix.Translation((0, 2.125, 0.80)) @ kit.turn(0, 0, 180), 'Plain', '#e9ebee', deep=0.02)
    words(p, '07', 0.62, Matrix.Translation((0, 0.62, 1.452)) @ kit.turn(-90, 0, 0) @ kit.turn(0, 0, 0), 'Plain', '#15161a', deep=0.01)
    return light(p)


def taxi():
    def panel(c, n): return None
    p = saloon('Taxi', '#f0a90c')
    for s in (-1, 1):
        for i in range(18):  # the squares along its side
            for j in range(2):
                if (i + j) % 2: continue
                p.box((s * 0.893, -0.80 + i * 0.10 + 0.05, 0.70 + j * 0.05), (0.01, 0.10, 0.05), 'Plain', '#141416')
        words(p, 'TAXI', 0.24, Matrix.Translation((s * 0.905, 0.62, 0.56)) @ kit.turn(0, 0, 90 * s), 'Plain', '#141416', deep=0.012)
    p.box((0, 0.10, 1.47), (0.62, 0.20, 0.04), 'Plain', '#141416', bevel=0.01, seg=1)
    p.box((0, 0.10, 1.57), (0.56, 0.16, 0.18), 'Glow', '#ffd98a', bevel=0.03)
    for t in (0, 180): words(p, 'TAXI', 0.17, Matrix.Translation((0, 0.10 + (-0.085 if t == 0 else 0.085), 1.57)) @ kit.turn(0, 0, t), 'Plain', '#141416', deep=0.01)
    return light(p)


def plain():
    p = saloon('Saloon', '#ffffff', kind='Mine')
    return light(p)


def van():
    p = Piece('Van'); p.part = 'Van'
    f = split(VAN_WHEELS, 0.37)
    stored(p, VAN, look('#ffffff', kind='Mine'), sort=lambda c, mt, s: 'Van' if f(c, mt, s) == 'Body' else None, m=TURNED)
    for s in (-1, 1):
        for y in (-1.6, 1.55): p.cyl((s * 0.74, y, 0.40), 0.40, 0.34, 'Rubber', '#0a0a0c', seg=14, rot=(0, 90, 0))
        words(p, 'NIGHT BAKERY', 0.20, Matrix.Translation((s * 0.985, 0.95, 1.30)) @ kit.turn(0, 0, 90 * s), 'Plain', '#2a2320', deep=0.012)
    return light(p)


def coupe():
    p = Piece('Coupe'); p.part = 'Coupe'
    f = split(COUPE_WHEELS, 0.33)
    stored(p, COUPE, look('#ffffff', kind='Mine'), sort=lambda c, mt, s: 'Coupe' if f(c, mt, s) == 'Body' else None, m=TURNED)
    return light(p)


def robber():
    """The racing game's supercar, with its lights in the player's colour."""
    p = Piece('Robber'); p.part = 'Robber'

    def lk(mt, col):
        if mt.startswith('Glow'): return 'Team', '#ffffff'
        if mt == 'Paint': return 'Paint', '#14151b'
        if mt == 'Trim': return 'Plain', '#0c0d10'
        return look('#14151b')(mt, col)
    stored(p, SUPER, lk, skip=('Wheel',))
    for s in (-1, 1):
        for y in (-1.36, 1.40): p.cyl((s * 0.76, y, 0.37), 0.34, 0.24, 'Rubber', '#08080a', seg=16, rot=(0, 90, 0))
        # Lines of light: over the bonnet, along the sides, under the wing and round the back.
        p.tube([(s * 0.16, -2.18, 0.515), (s * 0.24, -1.55, 0.66), (s * 0.34, -1.02, 0.755)], 0.012, 'Team', '#ffffff', seg=5)
        p.box((s * 1.03, 2.14, 1.18), (0.012, 0.42, 0.05), 'Team', '#ffffff')
        p.box((s * 0.985, 1.98, 0.40), (0.02, 0.34, 0.025), 'Team', '#ffffff')
        p.box((s * 0.80, -2.30, 0.17), (0.34, 0.03, 0.02), 'Team', '#ffffff')
        # Ribs over the engine, pipes, fins.
        p.cyl((s * 0.30, 2.33, 0.40), 0.075, 0.16, 'Chrome', '#c9ced6', seg=16, rot=(90, 0, 0)); p.cyl((s * 0.30, 2.415, 0.40), 0.055, 0.004, 'Glow', '#381403', seg=14, rot=(90, 0, 0))
        p.cyl((s * 0.47, 2.33, 0.40), 0.055, 0.14, 'Chrome', '#c9ced6', seg=14, rot=(90, 0, 0))
        for x in (0.14, 0.62, 0.80): p.box((s * x, 2.24, 0.235), (0.02, 0.26, 0.13), 'Plain', '#1b1c21')
        for i in range(3): p.box((s * 0.72, 2.275, 0.52 + i * 0.045), (0.30, 0.02, 0.016), 'Plain', '#26282e')
    for i in range(5): p.box((0, 1.24 + i * 0.17, 0.985 - i * 0.027), (0.92, 0.10, 0.02), 'Plain', '#1d1f25', bevel=0.008, seg=1, rot=(-16, 0, 0))
    p.box((0, 2.14, 1.158), (1.90, 0.02, 0.014), 'Team', '#ffffff')
    p.box((0, 2.285, 0.62), (1.62, 0.02, 0.012), 'Team', '#ffffff')
    p.box((0, 2.29, 0.53), (0.46, 0.02, 0.115), 'Plain', '#e7e4d4', bevel=0.008, seg=1)
    words(p, 'GONE 88', 0.095, Matrix.Translation((0, 2.305, 0.53)) @ kit.turn(0, 0, 180), 'Plain', '#1b2a55', deep=0.008)
    p.box((0, 0, 0.17), (1.7, 3.9, 0.1), 'Plain', '#08080a')
    return light(p)


def racing_wheel():
    p = Piece('RobberWheel'); p.part = 'RobberWheel'
    stored(p, SUPER, look(WHITE), skip=('Body', 'Wheel front left', 'Wheel rear'), stand=False)
    pts = [Vector(v) for b in p.bins.values() for v in b['v']]
    c = (Vector(map(min, zip(*pts))) + Vector(map(max, zip(*pts)))) / 2
    for b in p.bins.values(): b['v'] = [tuple(Vector(v) - c) if c.x < 0 else (c.x - v[0], v[1] - c.y, v[2] - c.z) for v in b['v']]
    if c.x > 0:
        for b in p.bins.values(): b['f'] = [f[::-1] for f in b['f']]
    p.ring((-0.150, 0, 0), 0.255, 0.012, 'Team', '#ffffff', seg=24, sides=5, rot=(0, 90, 0))
    p.cyl((0.02, 0, 0), 0.20, 0.03, 'Metal', '#5c6067', seg=18, rot=(0, 90, 0))
    return light(p)


def haul():
    """What the robber has got: a full bag for the back of the car, and to turn over the ring."""
    p = Piece('Bag'); p.part = 'Bag'
    stored(p, '1v1 Arena/Heist Bag', lambda mt, col: ('Cloth', '#4a3f2c') if mt == 'Fabric' else ('Cloth', '#2b2119', 0.4) if mt == 'Leather' else ('Chrome', '#c9ced6'), thin=0.5, size=2.0)
    top = max(v[2] for b in p.bins.values() for v in b['v'])
    stored(p, 'Hotel Game/Bill Stack 100', lambda mt, col: ('Cloth', '#6f9a6c'), m=Matrix.Translation((0.06, 0, top * 0.80)) @ kit.turn(20, 35, 10), size=2.2)
    stored(p, 'Hotel Game/Bill Stack 100', lambda mt, col: ('Cloth', '#7fae7a'), m=Matrix.Translation((-0.12, 0.03, top * 0.78)) @ kit.turn(-24, 50, 80), size=2.2)
    return light(p)


def cars():
    return [police(), taxi(), plain(), van(), coupe(), robber(), racing_wheel(), haul(), wheel('Wheel', SALOON, SALOON_WHEELS, 0.34), wheel('VanWheel', VAN, VAN_WHEELS, 0.37)]


if __name__ == '__main__':
    kit.clear()
    which = sys.argv[1:]
    for f in (police, taxi, plain, van, coupe, robber, racing_wheel, haul, lambda: wheel('Wheel', SALOON, SALOON_WHEELS, 0.34)):
        if not which or f.__name__ in which:
            p = f(); print(f.__name__, p.faces())
            show(p, f.__name__, view=(0.8, -1, 0.5)); show(p, f.__name__ + '2', view=(-0.9, 1, 0.45))
