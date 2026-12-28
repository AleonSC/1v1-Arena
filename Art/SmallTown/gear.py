"""What the giant has: a headset with a laser on it, cuffs on the hands that float, and a magnifying glass.

The Headset, the Laser and the Cuff are in the kid's own metres, G(right, up, ahead) from where their neck ends or their hand begins, and a hundred times as big in the
game. The Glass and its Pane are in the town's, before TownPeople.cs makes them
larger: it has the same numbers, change both."""
from bench import *

BRASS, IRON, LEATHER, RED = '#d9a944', '#3b4147', '#7a3f2a', '#c9362c'
MUZZLE = (0.196, 0.250, 0.0)     # what the laser turns round
LENS, HANDLE = 5.85, (0.26, -0.966)  # how wide the glass is from its middle, and which way its handle goes

def headset(p):
    p.part = 'Headset'
    band = lambda y, rx, rz, w=0.017: [G(math.cos(a) * rx, y + 0.012 * math.sin(a), 0.004 + math.sin(a) * rz) for a in np.linspace(0, 2 * math.pi, 40, endpoint=False)]
    q = band(0.250, 0.175, 0.171); p.tube(q + q[:2], 0.017, 'Cloth', LEATHER, seg=8, caps=False, flat=1.5)
    for r in (0.235, 0.266): q = band(r, 0.177, 0.173); p.tube(q + q[:2], 0.004, 'Metal', BRASS, seg=6, caps=False)
    p.tube([G(math.cos(a) * 0.180, 0.250 + math.sin(a) * 0.128, -0.02) for a in np.linspace(0, math.pi, 17)], 0.011, 'Cloth', LEATHER, seg=8, flat=1.6)
    # The mount on their right, a battery on their left, a cable between them.
    p.cyl(G(0.186, 0.250, 0.0), 0.034, 0.030, 'Metal', IRON, seg=20, rot=(0, 90, 0), bevel=0.005); p.cyl(G(-0.200, 0.250, -0.01), 0.040, 0.046, 'Plain', RED, seg=20, rot=(0, 90, 0), bevel=0.008)
    p.cyl(G(-0.226, 0.250, -0.01), 0.026, 0.008, 'Metal', BRASS, seg=16, rot=(0, 90, 0), bevel=0.002); p.box(G(-0.230, 0.252, -0.01), (0.006, 0.010, 0.026), 'Metal', IRON, bevel=0.002)
    p.tube([G(-0.200, 0.246, -0.045), G(-0.165, 0.222, -0.125), G(0, 0.205, -0.190), G(0.165, 0.222, -0.125), G(0.200, 0.243, -0.07)], 0.006, 'Plain', '#26262a', seg=7, smooth_path=4)


def laser(p):
    """Points ahead. Its middle is at MUZZLE."""
    p.part = 'Laser'; c = Vector(G(*MUZZLE)); p.pivots['Laser'] = tuple(c)
    at = lambda x, y, z: tuple(c + Vector(G(x, y, z)))
    p.lathe([(0, -0.085), (0.018, -0.082), (0.026, -0.072), (0.030, -0.055), (0.030, 0.040), (0.026, 0.050), (0.021, 0.056), (0.021, 0.100), (0.030, 0.108), (0.031, 0.128), (0.024, 0.130), (0.019, 0.118), (0, 0.118)], 'Metal', IRON, c=at(0.030, 0, 0), seg=24, rot=(90, 0, 0))
    for z in (-0.045, -0.030, -0.015): p.ring(at(0.030, 0, z), 0.031, 0.0035, 'Metal', BRASS, seg=24, sides=6, rot=(90, 0, 0))
    p.ring(at(0.030, 0, 0.110), 0.029, 0.005, 'Metal', BRASS, seg=24, sides=8, rot=(90, 0, 0))
    p.cyl(at(0.030, 0, 0.120), 0.018, 0.004, 'Glow', '#ff5a30', seg=18, rot=(90, 0, 0))
    p.cyl(at(0.030, 0.034, 0.020), 0.006, 0.014, 'Plain', RED, seg=10); p.box(at(0.030, 0.031, -0.03), (0.010, 0.050, 0.010), 'Glow', '#ffb04a', bevel=0.002)
    for k in range(5): p.box(at(0.030, -0.030, -0.05 + k * 0.018), (0.040, 0.004, 0.012), 'Metal', '#272b2f', bevel=0.001)  # it gets hot


def cuff(p):
    """Goes round either wrist, and closes it: there's no arm."""
    p.part = 'Cuff'
    p.lathe([(0.0225, 0.004), (0.0290, 0.002), (0.0315, 0.008), (0.0335, 0.040), (0.0325, 0.046), (0.0270, 0.050), (0.0150, 0.054), (0, 0.055)], 'Cloth', LEATHER, seg=28)
    for y, r in ((0.010, 0.0318), (0.040, 0.0338)): p.ring(G(0, y, 0), r, 0.0030, 'Metal', BRASS, seg=28, sides=6)
    p.ball(G(0, 0.054, 0), 0.008, 'Metal', BRASS, seg=12)
    for a in range(8): x = math.radians(a * 45 + 22.5); p.ball(G(math.cos(x) * 0.0326, 0.025, math.sin(x) * 0.0326), 0.0032, 'Metal', BRASS, seg=8)


def glass(p):
    """Looked through along what's ahead in the game."""
    p.part = 'Glass'; r = LENS
    p.ring((0, 0, 0), r + 0.12, 0.42, 'Metal', BRASS, seg=56, sides=12, rot=(90, 0, 0))
    for y in (-0.36, 0.36): p.ring((0, y, 0), r + 0.02, 0.14, 'Metal', '#a87c2c', seg=56, sides=6, rot=(90, 0, 0))
    d = Vector(G(HANDLE[0], HANDLE[1], 0)); at = lambda t: tuple(d * t)
    p.tube([at(r + 0.3), at(r + 1.6)], [0.62, 0.48], 'Metal', BRASS, seg=16); p.ball(at(r + 0.75), 0.72, 'Metal', BRASS, seg=16)
    p.tube([at(r + 1.4), at(r + 1.8), at(r + 3.0), at(r + 5.5), at(r + 8.0), at(r + 8.9), at(r + 9.2)], [0.62, 0.74, 0.70, 0.86, 0.98, 0.86, 0.5], 'Wood', '#6a2f22', seg=18, smooth_path=2)
    for t in (1.7, 8.7): p.tube([at(r + t - 0.16), at(r + t + 0.16)], 0.95 if t > 5 else 0.80, 'Metal', BRASS, seg=18)
    p.part = 'Pane'; p.ball((0, 0, 0), (r - 0.1, 0.45, r - 0.1), 'Glass', '#a9cfd8', seg=32)


def gear():
    p = Piece('Gear')
    for f in (headset, laser, cuff, glass): f(p)
    for part, reach in (('Headset', 0.05), ('Laser', 0.04), ('Cuff', 0.02), ('Glass', 0.8)):
        one = Piece(part); one.bins = {k: v for k, v in p.bins.items() if k[0] == part}
        one.bake(rays=16, reach=reach, strong=0.75, floor=0.25)
    return p
