"""The arcade that they can buy for the bedroom: GALACTIC ARCADE, the cabinet from Pixel Clicker's studio intro, by the numbers of PixelStudioIntro.cs (BuildArcade).

Those are in metres: to the right of whoever plays, up, and away from them. Floor.cs says how large it is here. What's on its
screen is the game's own (Den/VectorPicture.cs). The bulbs round its name are three parts, so that the game can let them chase.
"""
from base import *

SIZE, MID = PLAN['arcade']
PURPLE, PINK, NEON, GOLD, DARK = (0.16, 0.10, 0.35), (1.0, 0.30, 0.75), (0.20, 0.95, 1.0), (1.0, 0.75, 0.20), (0.04, 0.04, 0.06)
RED, BLUE, YELLOW, ALIEN, BULB = (1.0, 0.20, 0.25), (0.20, 0.60, 1.0), (1.0, 0.85, 0.15), (0.35, 0.90, 0.35), (1.0, 0.95, 0.70)
FULL = 1.6  # as much as the neon there glows, a Glow here does by itself


def lit(c, k): return tuple(v * min(1.0, k / FULL) ** 0.4545 for v in c)


def base(): return scale(SIZE) @ move(0, -MID, 0)


def sign(m, words, c, wide):
    """Letters like the intro's, bold and as wide as that; where there's no such font, the arena's own."""
    font = next(f for f in ('/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf', os.path.join(kit.ROOT, 'Assets', 'Resources', 'Fonts', 'Outfit-SemiBold.ttf')) if os.path.exists(f))
    cu = bpy.data.curves.new('sign', 'FONT'); cu.font = bpy.data.fonts.load(font); cu.body, cu.size, cu.extrude, cu.resolution_u = words, 1, 0.01, 3
    me = kit.evaluated(kit.temp(cu)); v = np.array([p.co for p in me.vertices]); lo, hi = v.min(0), v.max(0); k = wide / (hi[0] - lo[0])
    m.add_mesh(me, 'Paint', (0.12, 0.05, 0.25), at(c, (90, 0, 0), k) @ move(-(lo[0] + hi[0]) / 2, -(lo[1] + hi[1]) / 2, 0), smooth=30)


def Cabinet(part='Arcade'):
    m = Model('Arcade'); m.place = base(); m.part = part
    def box(x, y, z, w, h, d, mat, col, tilt=0.0, **k):
        k.setdefault('bevel', min(w, h, d) * 0.2 if min(w, h, d) < 0.03 else 0.006); m.box((x, z, y), (w, d, h), mat, col, rot=(-tilt, 0, 0), seg=k.pop('seg', 1), **k)
    def glow(x, y, z, w, h, d, col, k=FULL, **o): box(x, y, z, w, h, d, 'Glow', lit(col, k), alpha=0.0, bevel=0, **o)
    def cyl(x, y, z, r, h, mat, col, **k): m.cyl((x, z, y), r, h, mat, col, seg=k.pop('seg', 24), **k)
    box(0, 0.95, 0.25, 1.0, 1.9, 0.8, 'Paint', PURPLE, bevel=0.012, seg=2)
    for s in (-1, 1): glow(s * 0.505, 0.95, 0.25, 0.03, 1.9, 0.82, PINK, 0.6)
    box(0, 1.91, 0.25, 1.04, 0.03, 0.84, 'Gloss', shade(PINK, 0.8)); box(0, 1.3, -0.16, 0.9, 0.56, 0.02, 'Plastic', (0.05, 0.05, 0.07))
    q = 0.4, 0.225; m.quad([(-q[0], -0.172, 1.3 - q[1]), (q[0], -0.172, 1.3 - q[1]), (q[0], -0.172, 1.3 + q[1]), (-q[0], -0.172, 1.3 + q[1])], 'Screen', (1, 1, 1), uv=(0, 0, 1, 1))
    for y in (1.588, 1.012): glow(0, y, -0.176, 0.93, 0.012, 0.012, NEON)
    for s in (-1, 1):
        glow(s * 0.459, 1.3, -0.176, 0.012, 0.588, 0.012, NEON); box(s * 0.25, 1.628, -0.156, 0.3, 0.06, 0.012, 'Plastic', DARK)
        for k in range(3): box(s * 0.25, 1.61 + k * 0.018, -0.163, 0.27, 0.006, 0.004, 'Steel', (0.5, 0.5, 0.58), bevel=0)
    # Its name, lit from behind, and the bulbs that run round it.
    glow(0, 1.78, -0.12, 0.96, 0.22, 0.1, GOLD, 1.4)
    sign(m, 'GALACTIC ARCADE', (0, -0.1712, 1.78), 0.86)
    ring = [(-0.44 + i * 0.11, 1.896) for i in range(9)] + [(0.475, 1.84), (0.475, 1.72)] + [(0.44 - i * 0.11, 1.664) for i in range(9)] + [(-0.475, 1.72), (-0.475, 1.84)]
    for i, (x, y) in enumerate(ring): m.part = '%sBulb%d' % (part, i % 3); m.box((x, -0.176, y), (0.022, 0.022, 0.022), 'Glow', BULB, alpha=0.0)
    m.part = part
    # Two players: a stick and three buttons each, and START between them.
    box(0, 0.95, -0.28, 0.96, 0.08, 0.38, 'Paint', shade(PURPLE, 1.25), -12, bevel=0.008, seg=2); glow(0, 0.93, -0.468, 0.98, 0.05, 0.02, PINK, 0.5, tilt=-12)
    for s in (-1, 1):
        cyl(s * 0.38, 1.0, -0.31, 0.035, 0.016, 'Plastic', DARK, bevel=0.003)
        for b, col in enumerate((RED, BLUE, YELLOW)):
            x, y, z = s * (0.26 - b * 0.075), 0.992 + (0.010 if b == 1 else 0), -0.32 + (0.03 if b == 1 else 0)
            cyl(x, y, z, 0.031, 0.022, 'Plastic', DARK, rot=(12, 0, 0), bevel=0.003); cyl(x, y + 0.006, z, 0.024, 0.030, 'Gloss', col, rot=(12, 0, 0), bevel=0.005)
    stick(m, 0.38, BLUE)  # the other one moves: see Stick
    m.part = part + 'Start'; cyl(-0.035, 1.012, -0.22, 0.018, 0.022, 'Glow', (0.95, 0.95, 0.80), alpha=0.0, bevel=0.003); m.part = part; cyl(0.035, 1.012, -0.22, 0.018, 0.022, 'Gloss', (0.85, 0.85, 0.85), bevel=0.003)
    # The coin door, and what kids' feet get to.
    box(0, 0.55, -0.16, 0.32, 0.3, 0.02, 'Steel', (0.42, 0.42, 0.48))
    for s in (-1, 1):
        box(s * 0.07, 0.62, -0.171, 0.08, 0.07, 0.006, 'Steel', (0.2, 0.2, 0.23)); glow(s * 0.07, 0.62, -0.1745, 0.012, 0.045, 0.004, (1.0, 0.3, 0.2), 1.5); box(s * 0.07, 0.48, -0.172, 0.05, 0.035, 0.01, 'Plastic', DARK)
    box(0, 0.06, -0.156, 1.0, 0.12, 0.012, 'Steel', (0.36, 0.36, 0.42)); glow(0, 0.13, -0.158, 1.0, 0.012, 0.012, PINK, 1.0)
    # The intro only ever sees its left side; here you look at the other one.
    for s in (-1, 1):
        for i, col in enumerate((NEON, PINK, GOLD)): glow(s * 0.523, 0.55 + i * 0.13, 0.25, 0.006, 0.035, 0.95 * 0.9, col, 0.9, tilt=32)
        for i, col in enumerate((RED, YELLOW, BLUE, ALIEN, (1, 1, 1), PINK, BLUE, NEON, RED)): glow(s * 0.523, 1.42 + (i // 3 - 1) * 0.085, 0.25 + (i % 3 - 1) * 0.085, 0.006, 0.075, 0.075, col, 0.6)
    m.place = Matrix.Identity(4); m.part = 'Body'
    return m


def stick(m, x, col, at_=(-0.31, 1.0)):
    m.cyl((x, at_[0], at_[1] + 0.045), 0.010, 0.09, 'Plastic', INK, seg=14); m.ball((x, at_[0], at_[1] + 0.09), 0.032, 'Gloss', col, seg=20)


def Stick():
    """The first player's stick: it turns on the origin."""
    m = Model('Stick'); m.place = scale(SIZE); stick(m, 0, RED, (0, 0))
    return m
