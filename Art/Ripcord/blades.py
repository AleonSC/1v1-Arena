"""The blades: a layer for each beast, with as many teeth as Arena.Teeth says, the first one along +x; four rings that go under
it and four tips. In the game a blade is one of each, all standing on the same spot, so they have to fit together:
    the tip      z 0 to 0.17      the ring   z 0.15 to 0.27, out to about 0.57      the layer   z 0.25 to 0.45, out to 0.62
"""
from base import *

STEEL, DARK, GUN, GOLD, WHITE = '#c9d2dc', '#2a2f3a', '#6d7683', '#e6b54a', '#ffffff'


def core(m, kind, size=0.15):
    """The middle: a gem in a collar, and the player's colour round it."""
    main, second, trim, glow = BEASTS[kind]
    m.lathe([(size + 0.09, 0.27), (size + 0.085, 0.385), (size + 0.06, 0.405), (size + 0.03, 0.405)], 'Plastic', WHITE, seg=48, alpha=1, smooth=30, caps=False)
    m.lathe([(size + 0.035, 0.38), (size + 0.032, 0.425), (size + 0.012, 0.44), (size - 0.012, 0.425), (size - 0.02, 0.39)], 'Metal', trim, seg=48, smooth=30, caps=False)
    m.lathe([(size - 0.005, 0.395), (size * 0.8, 0.43), (size * 0.45, 0.452), (0, 0.46)], 'Glow', glow, seg=8, smooth=1, part='Gem')
    m.round(6, lambda i: m.cyl((size + 0.062, 0, 0.408), 0.012, 0.012, 'Metal', STEEL, seg=6), 30)


def under(m, n, lobe, deep=0.045, r=0.5, col=DARK, **k):
    """A dark plate under it all, waved with the teeth."""
    m.disc(lambda a: r + deep * math.cos(math.radians(a * n)) ** 3, 0.255, 0.035, 'Metal', col, **k)


def Phoenix():
    m = Piece('Phoenix')
    main, second, trim, glow = BEASTS['Phoenix']
    under(m, 3, 1, 0.05, 0.46)
    m.disc(lambda a: 0.40 + 0.05 * math.cos(math.radians(a * 3 + 40)), 0.285, 0.04, 'Plastic', WHITE, alpha=1)

    def wing(i):
        # Feathers one over the other, the longest in front, all blown back.
        for j, (tip, back, wide, col) in enumerate(((0.62, 0, 0.062, main), (0.585, -17, 0.056, second), (0.545, -34, 0.05, main), (0.50, -50, 0.044, second), (0.455, -66, 0.038, trim))):
            z = 0.368 - j * 0.017
            m.leaf((0.17, back - 62 + j * 4), (tip, back), wide, z, 0.03, 'Plastic', col, bend=0.055, fat=0.62)
            m.leaf((0.26, back - 44 + j * 4), (tip * 0.94, back - 3), wide * 0.26, z + 0.028, 0.009, 'Metal', trim, bend=0.045, bevel=0.002)
        m.leaf((0.42, -26), (0.622, 0.5), 0.022, 0.34, 0.06, 'Metal', GOLD, bend=0.045, bevel=0.004)  # the edge that hits
    m.round(3, wing)
    core(m, 'Phoenix')
    m.round(3, lambda i: m.leaf((0.19, 40), (0.30, 66), 0.028, 0.40, 0.018, 'Glow', glow, bend=0.02, bevel=0.003))
    return m


def Wyvern():
    m = Piece('Wyvern')
    main, second, trim, glow = BEASTS['Wyvern']
    under(m, 4, 1, 0.05, 0.47)
    m.disc(lambda a: 0.36, 0.285, 0.055, 'Plastic', WHITE, alpha=1)

    def wing(i):
        # A sail between four fingers, its edge hanging in between them.
        fingers = [(0.60, 0), (0.575, -22), (0.53, -44), (0.46, -66)]
        edge = []
        for (r0, a0), (r1, a1) in zip(fingers, fingers[1:]):
            for s in range(8):
                t = s / 8
                edge.append(way(a0 + (a1 - a0) * t, r0 + (r1 - r0) * t - 0.075 * math.sin(math.pi * t)))
        edge.append(way(-66, 0.46))
        root = [way(-60, 0.2), way(-20, 0.2)]
        pts = [tuple(p.xy) for p in list(reversed(edge)) + list(reversed(root))]
        area = sum(p[0] * q[1] - q[0] * p[1] for p, q in zip(pts, pts[1:] + pts[:1]))
        m.slab(pts if area > 0 else pts[::-1], 0.022, 'Plastic', second, at((0, 0, 0.345)), bevel=0.005)
        for r, a in fingers:
            m.tube([way(-34 + a * 0.35, 0.2, 0.372), way(-20 + a * 0.62, 0.2 + (r - 0.2) * 0.55, 0.395), way(a, r, 0.362)], [0.022, 0.018, 0.009], 'Plastic', main, seg=8, smooth_path=5)
        m.tube([way(-9, 0.50, 0.345), way(-3, 0.575, 0.352), way(1, 0.62, 0.345), way(6, 0.635, 0.335)], [0.034, 0.028, 0.016, 0.003], 'Metal', trim, seg=8, smooth_path=4)
        m.tube([way(18, 0.24, 0.35), way(23, 0.34, 0.375), way(33, 0.43, 0.352)], [0.026, 0.018, 0.003], 'Metal', trim, seg=8, smooth_path=4)
    m.round(4, wing)
    core(m, 'Wyvern')
    m.round(4, lambda i: m.box((0.292, 0, 0.342), (0.07, 0.02, 0.012), 'Glow', glow, bevel=0.004), 32)
    return m


def Tortoise():
    m = Piece('Tortoise')
    main, second, trim, glow = BEASTS['Tortoise']
    under(m, 6, 1, 0.03, 0.52)
    m.disc(lambda a: 0.40 / max(0.866, math.cos(math.radians((a + 30) % 60 - 30))) ** 1.0, 0.285, 0.05, 'Plastic', WHITE, alpha=1)

    def scute(c, r, high, col, sides=6, rot=0.0):
        rings = [(1.0, 0.0), (0.97, 0.45), (0.8, 0.72), (0.74, 0.70), (0.42, 1.0), (0, 1.02)]
        m.lathe([(r * a, high * z) for a, z in rings], 'Plastic', col, c=c, seg=sides, rot=(0, 0, rot), smooth=1, caps=False)

    def shield(i):
        # Six plates along the rim, blunt and thick, each with a scute on it.
        out = [way(a, r) for a, r in ((-24, 0.44), (-20, 0.565), (-9, 0.605), (0, 0.62), (9, 0.605), (20, 0.565), (24, 0.44), (14, 0.33), (-14, 0.33))]
        m.slab([tuple(p.xy) for p in out], 0.075, 'Metal', trim, at((0, 0, 0.275)), bevel=0.012)
        scute((0.485, 0, 0.345), 0.105, 0.06, main, 6, 30)
    m.round(6, shield)
    m.round(6, lambda i: scute((0.30, 0, 0.33), 0.082, 0.062, second, 6, 0), 30)
    m.round(6, lambda i: m.box((0.545, 0, 0.318), (0.075, 0.014, 0.03), 'Glow', glow, bevel=0.004), 30)
    core(m, 'Tortoise', 0.135)
    return m


def Stag():
    m = Piece('Stag')
    main, second, trim, glow = BEASTS['Stag']
    under(m, 5, 1, 0.04, 0.47)
    m.disc(lambda a: 0.38 + 0.035 * math.cos(math.radians(a * 5 + 180)), 0.285, 0.045, 'Plastic', WHITE, alpha=1)

    def antler(i):
        m.leaf((0.19, -44), (0.60, 0), 0.075, 0.325, 0.03, 'Plastic', main, bend=0.05, fat=0.75)
        m.leaf((0.25, -34), (0.565, -3), 0.030, 0.353, 0.012, 'Plastic', second, bend=0.05, bevel=0.003)
        beam = [way(-40, 0.22, 0.38), way(-27, 0.36, 0.405), way(-13, 0.49, 0.392), way(0, 0.622, 0.36)]
        m.tube(beam, [0.026, 0.024, 0.019, 0.006], 'Plastic', trim, seg=8, smooth_path=5)
        for a, r, b, q in ((-27, 0.36, -8, 0.42), (-17, 0.455, 3, 0.53), (-20, 0.43, -28, 0.545)):
            m.tube([way(a, r, 0.402), way((a + b) / 2, (r + q) / 2 + 0.004, 0.415), way(b, q, 0.392)], [0.018, 0.013, 0.003], 'Plastic', trim, seg=7, smooth_path=4)
    m.round(5, antler)
    core(m, 'Stag')
    m.round(5, lambda i: m.ball((0.315, 0, 0.335), (0.022, 0.022, 0.012), 'Glow', glow, seg=10), 22)
    return m


def Mammoth():
    m = Piece('Mammoth')
    main, second, trim, glow = BEASTS['Mammoth']
    under(m, 4, 1, 0.03, 0.50)
    m.disc(lambda a: 0.42 + 0.025 * math.cos(math.radians(a * 4)), 0.285, 0.05, 'Plastic', WHITE, alpha=1)
    rnd = np.random.RandomState(3)

    def side(i):
        # A tuft of wool, and a tusk that sweeps along the rim.
        for j in range(7):
            a = -74 + j * 11
            m.leaf((0.22, a - 8), (0.42 + rnd.uniform(-0.02, 0.03), a + 6), 0.05, 0.33 + 0.008 * (j % 3), 0.028, 'Plastic', (main, second)[j % 2], bend=0.01, bevel=0.005)
        tusk = [way(-72, 0.40, 0.355), way(-54, 0.515, 0.372), way(-30, 0.572, 0.372), way(-10, 0.585, 0.362), way(2, 0.626, 0.35)]
        m.tube(tusk, [0.046, 0.05, 0.043, 0.030, 0.005], 'Plastic', trim, seg=12, smooth_path=6)
        for a, r, w in ((-70, 0.415, 0.054), (-62, 0.468, 0.056)):
            m.ring((*way(a, r).xy, 0.362), w, 0.009, 'Metal', GOLD, seg=20, sides=6, rot=(90, 0, a + 32))
        for a, r, h in ((14, 0.50, 0.075), (8, 0.46, 0.055), (19, 0.455, 0.05)):  # ice
            m.lathe([(0.026, 0), (0.03, h * 0.6), (0, h)], 'Glow', glow, c=tuple(way(a, r, 0.31)), seg=5, rot=(0, 24, a), smooth=1)
    m.round(4, side)
    core(m, 'Mammoth')
    return m


def Octopus():
    m = Piece('Octopus')
    main, second, trim, glow = BEASTS['Octopus']
    under(m, 8, 1, 0.025, 0.49)
    m.disc(lambda a: 0.37, 0.285, 0.05, 'Plastic', WHITE, alpha=1)

    def arm(i):
        col = main if i % 2 else second
        path = [way(-50, 0.20, 0.355), way(-36, 0.33, 0.385), way(-17, 0.455, 0.378), way(-3, 0.56, 0.355), way(4, 0.60, 0.35), way(9, 0.578, 0.357), way(7, 0.548, 0.362)]
        m.tube(path, [0.055, 0.052, 0.042, 0.03, 0.022, 0.016, 0.007], 'Plastic', col, seg=10, smooth_path=6)
        for t, r in ((-30, 0.375), (-20, 0.44), (-11, 0.50), (-4, 0.55)):
            w = 0.019 - 0.004 * (r - 0.375) / 0.175
            m.ball((*way(t, r).xy, 0.421 - (r - 0.375) * 0.20), (w, w, 0.008), 'Plastic', trim, seg=10)
    m.round(8, arm)
    core(m, 'Octopus', 0.145)
    return m


# ---------------------------------------------------------------- rings

def Iron():
    m = Piece('Iron')
    m.lathe([(0.24, 0.17), (0.50, 0.150), (0.575, 0.175), (0.585, 0.215), (0.57, 0.262), (0.44, 0.272), (0.24, 0.262)], 'Metal', '#8d98a6', seg=64, smooth=25, caps=False)
    m.lathe([(0.588, 0.186), (0.597, 0.196), (0.597, 0.236), (0.586, 0.246)], 'Metal', '#4b535f', seg=64, smooth=25, caps=False)
    m.round(8, lambda i: m.cyl((0.51, 0, 0.268), 0.028, 0.016, 'Metal', DARK, seg=6), 22.5)
    m.round(8, lambda i: m.box((0.585, 0, 0.215), (0.03, 0.05, 0.07), 'Metal', '#aeb8c4', bevel=0.006))
    return m


def Saw():
    m = Piece('Saw')
    n = 24
    out = []
    for i in range(n):
        out += [tuple(way(360 * i / n, 0.60).xy), tuple(way(360 * (i + 0.22) / n, 0.525).xy), tuple(way(360 * (i + 0.6) / n, 0.535).xy)]
    m.slab(out, 0.03, 'Metal', '#e4e9ef', at((0, 0, 0.205)), bevel=0.004)
    m.lathe([(0.24, 0.165), (0.46, 0.16), (0.49, 0.205), (0.48, 0.262), (0.24, 0.27)], 'Metal', '#5a6470', seg=48, smooth=25, caps=False)
    m.round(6, lambda i: m.leaf((0.30, -14), (0.46, 14), 0.028, 0.258, 0.014, 'Metal', '#d23b2a', bevel=0.003))
    return m


def Rubber():
    m = Piece('Rubber')
    m.ring((0, 0, 0.212), 0.515, 0.062, 'Rubber', '#1d1e23', seg=64, sides=14)
    m.round(36, lambda i: m.box((0.565, 0, 0.212), (0.032, 0.03, 0.10), 'Rubber', '#2b2d34', bevel=0.007))
    m.ring((0, 0, 0.268), 0.49, 0.011, 'Glow', '#b06bff', seg=64, sides=6)
    m.lathe([(0.24, 0.17), (0.46, 0.17), (0.47, 0.258), (0.24, 0.266)], 'Plastic', '#4a4d58', seg=48, smooth=25, caps=False)
    return m


def Wide():
    m = Piece('Wide')
    m.lathe([(0.56, 0.198), (0.655, 0.196), (0.682, 0.21), (0.682, 0.226), (0.655, 0.24), (0.56, 0.238)], 'Metal', '#d8c08a', seg=72, smooth=25, caps=False)
    m.lathe([(0.24, 0.168), (0.40, 0.165), (0.425, 0.2), (0.42, 0.262), (0.24, 0.268)], 'Metal', '#7c6a45', seg=48, smooth=25, caps=False)
    m.round(9, lambda i: m.leaf((0.38, -16), (0.60, 10), 0.034, 0.203, 0.03, 'Metal', '#c9a75e', bend=0.01, fat=0.8, bevel=0.004))
    m.ring((0, 0, 0.24), 0.62, 0.007, 'Glow', '#ffd98a', seg=72, sides=6)
    return m


# ---------------------------------------------------------------- tips

def housing(m, col='#3a404d'):
    m.lathe([(0.10, 0.06), (0.15, 0.085), (0.24, 0.135), (0.27, 0.165), (0.26, 0.175)], 'Plastic', col, seg=32, smooth=30)
    m.round(4, lambda i: m.box((0.2, 0, 0.13), (0.10, 0.034, 0.05), 'Metal', GUN, bevel=0.006, rot=(0, 28, 0)), 45)


def Flat():
    m = Piece('Flat')
    housing(m)
    m.lathe([(0.118, 0), (0.125, 0.008), (0.125, 0.045), (0.09, 0.075)], 'Rubber', '#d8412f', seg=32, smooth=30)
    m.round(8, lambda i: m.box((0.122, 0, 0.026), (0.018, 0.02, 0.05), 'Rubber', '#a82c1f', bevel=0.004))
    return m


def Round():
    m = Piece('Round')
    housing(m)
    m.ball((0, 0, 0.085), 0.085, 'Metal', '#eef3f8', seg=28)
    m.ring((0, 0, 0.088), 0.088, 0.014, 'Metal', GOLD, seg=32)
    return m


def Needle():
    m = Piece('Needle')
    housing(m)
    m.lathe([(0, 0), (0.012, 0.012), (0.035, 0.055), (0.075, 0.09)], 'Metal', '#f2f6fa', seg=24, smooth=30)
    m.ring((0, 0, 0.082), 0.07, 0.01, 'Glow', '#6fd6ff', seg=28)
    return m


def Gum():
    m = Piece('Gum')
    housing(m)
    m.lathe([(0.05, 0), (0.10, 0.006), (0.135, 0.03), (0.13, 0.055), (0.09, 0.08)], 'Rubber', '#ff7fb2', seg=32, smooth=40)
    m.round(10, lambda i: m.ball((0.128, 0, 0.03), (0.018, 0.018, 0.024), 'Rubber', '#e2558f', seg=8))
    return m


LAYERS = {'Phoenix': Phoenix, 'Wyvern': Wyvern, 'Tortoise': Tortoise, 'Stag': Stag, 'Mammoth': Mammoth, 'Octopus': Octopus}
RINGS = {'Iron': Iron, 'Saw': Saw, 'Rubber': Rubber, 'Wide': Wide}
TIPS = {'Flat': Flat, 'Round': Round, 'Needle': Needle, 'Gum': Gum}
