"""Every model of Golden Parachute.

    python3 models.py [Name ...]      -> Assets/Resources/GoldenParachute/<Name>.fbx, and a picture of each in work/

Pack, Canopy, Goose, Piano, Couch and Bath are made here. Balloon, Blimp, Cow, Plane and what stands in Field come from
AleonSC/Model-Storage (MODEL_STORAGE=its checkout, on a branch that has packs/). Parts are told apart by their names: Part_Surface.
"""
from base import *

GOLD, DEEP, CREAM, RED, DARK = '#ffc62b', '#d98a12', '#fff3d0', '#d8352c', '#33302e'


def pack(m):
    """As it is worn: the origin is in the middle of a player's chest, which looks along -y. It's on their back."""
    y = 0.215
    m.box((0, y, 0.005), (0.285, 0.155, 0.33), 'Cloth', GOLD, bevel=0.055, seg=4)
    m.box((0, y + 0.075, -0.055), (0.21, 0.06, 0.17), 'Cloth', DEEP, bevel=0.028, seg=3)
    m.box((0, y + 0.012, 0.135), (0.292, 0.166, 0.075), 'Cloth', '#ffd75e', bevel=0.034, seg=3)
    # A star on it, so that it's seen from far.
    star = [(math.cos(a) * r, math.sin(a) * r) for k in range(10) for a, r in [(math.pi / 2 + k * math.pi / 5, 0.062 if k % 2 == 0 else 0.027)]]
    m.slab(star, 0.012, 'Shiny', CREAM, m=at((0, y + 0.115, -0.055), (90, 0, 180)), bevel=0.003)
    # Where it's worn: round the shoulders, and across.
    for s in (-1, 1):
        m.tube([(s * 0.085, y - 0.055, 0.155), (s * 0.115, y - 0.13, 0.195), (s * 0.118, 0.02, 0.205), (s * 0.112, -0.095, 0.15), (s * 0.10, -0.128, 0.03), (s * 0.11, -0.112, -0.09), (s * 0.14, 0.0, -0.135), (s * 0.115, y - 0.065, -0.12)], 0.019, 'Cloth', DEEP, flat=0.45, smooth_path=3)
        m.box((s * 0.15, y + 0.03, -0.12), (0.035, 0.05, 0.05), 'Gold', '#ffdf8a', bevel=0.01)
    for k in range(4):
        # Four buckles on the front, each lights up when it's done.
        z = 0.115 - 0.062 * k
        m.box((0, -0.139 - (0.004 if k < 2 else 0), z), (0.20, 0.012, 0.026), 'Cloth', DEEP, bevel=0.004)
        m.box((0, -0.150, z), (0.062, 0.018, 0.044), 'Glow', '#ffffff', bevel=0.007, part='Buckle%d' % k)
    m.ring((0.155, y - 0.02, 0.10), 0.026, 0.007, 'Shiny', RED, rot=(0, 90, 0)) # the one you pull


def canopy(m):
    """Open. The origin is where the lines come together: between the shoulders."""
    gores, high, wide = 16, 3.05, 2.35
    rows = 9
    for g in range(gores):
        bm = bmesh.new(); verts = []
        for i in range(rows + 1):
            k = i / rows; a = k * math.radians(84)
            line = []
            for j in range(5):
                t = (g + j / 4) / gores * 2 * math.pi; bulge = math.sin(j / 4 * math.pi)
                r = wide * math.sin(a) * (1 + 0.035 * bulge * k) + 0.16 * (1 - k)
                z = high + 1.45 * math.cos(a) + 0.10 * bulge * k - (0.16 * (1 - bulge) * max(0, k - 0.86) / 0.14)
                line.append(bm.verts.new((math.cos(t) * r, math.sin(t) * r, z)))
            verts.append(line)
        for i in range(rows):
            for j in range(4): bm.faces.new((verts[i][j], verts[i + 1][j], verts[i + 1][j + 1], verts[i][j + 1]))
        m.add(bm, 'Cloth', GOLD if g % 2 else CREAM, smooth=60, part='Canopy')
        t = g / gores * 2 * math.pi; s = -1 if math.cos(t) < 0 else 1
        rim = (math.cos(t) * wide * math.sin(math.radians(84)), math.sin(t) * wide * math.sin(math.radians(84)), high + 1.45 * math.cos(math.radians(84)) - 0.16)
        m.tube([(s * 0.12, 0.02, 0.05), rim], 0.008, 'Flat', '#f6efe0', seg=4, part='Lines')
    m.lathe([(0.20, high + 1.46), (0.16, high + 1.49), (0.0, high + 1.50)], 'Cloth', DEEP, part='Canopy', seg=16)


def goose(m):
    """On the wing. It flies along -y, 1.5 m from tip to tip."""
    white, grey = '#fbfaf5', '#e4e2da'
    m.lathe([(0.0, -0.36), (0.07, -0.33), (0.135, -0.20), (0.165, 0.0), (0.14, 0.18), (0.07, 0.34), (0.0, 0.42)], 'Flat', white, rot=(90, 0, 180), seg=16)
    m.tube([(0, -0.27, 0.03), (0, -0.45, 0.10), (0, -0.62, 0.12), (0, -0.74, 0.115)], [0.10, 0.062, 0.050, 0.055], 'Flat', white, seg=10, smooth_path=2)
    m.ball((0, -0.78, 0.125), (0.066, 0.088, 0.066), 'Flat', white, seg=14)
    m.cyl((0, -0.885, 0.108), 0.040, 0.13, 'Flat', '#f28a1c', r2=0.018, rot=(90, 0, 0), seg=10)
    for s in (-1, 1):
        m.ball((s * 0.052, -0.81, 0.150), 0.014, 'Shiny', '#141414', seg=8)
        m.box((s * 0.050, -0.80, 0.182), (0.035, 0.07, 0.013), 'Flat', DARK, rot=(24, s * 18, s * -12)) # it means it
        m.tube([(s * 0.05, 0.10, -0.12), (s * 0.05, 0.34, -0.10)], 0.015, 'Flat', '#f28a1c', seg=6)
        m.slab([(-0.045, 0), (0.045, 0), (0.06, 0.12), (0, 0.10), (-0.06, 0.12)], 0.012, 'Flat', '#f28a1c', m=at((s * 0.05, 0.32, -0.10)))
        part = 'WingL' if s > 0 else 'WingR' # its left is at +x, looking along -y
        m.slab([(s * 0.0, -0.17), (s * 0.34, -0.21), (s * 0.40, 0.02), (s * 0.30, 0.17), (s * 0.0, 0.20)], 0.035, 'Flat', white, m=at((s * 0.10, 0, 0.05)), bevel=0.012, part=part)
        m.slab([(s * 0.32, -0.205), (s * 0.60, -0.10), (s * 0.70, 0.06), (s * 0.60, 0.10), (s * 0.52, 0.09), (s * 0.46, 0.15), (s * 0.36, 0.13)], 0.024, 'Flat', DARK, m=at((s * 0.10, 0, 0.05)), bevel=0.008, part=part)
        m.slab([(s * 0.05, -0.05), (s * 0.36, -0.07), (s * 0.34, 0.12), (s * 0.05, 0.16)], 0.045, 'Flat', grey, m=at((s * 0.10, 0, 0.045)), bevel=0.01, part=part)
    m.slab([(-0.05, 0), (0.05, 0), (0.12, 0.20), (0, 0.24), (-0.12, 0.20)], 0.03, 'Flat', white, m=at((0, 0.36, 0.0), (8, 0, 0)), bevel=0.008)


def piano(m):
    """An upright one, 2.4 m wide, middle at the origin. Its keys look along -y."""
    wood, dark = '#7a3f22', '#5b2c17'
    m.box((0, 0.22, 0.10), (2.30, 0.55, 1.95), 'Shiny', wood, bevel=0.04)
    m.box((0, 0.20, 1.11), (2.44, 0.70, 0.10), 'Shiny', dark, bevel=0.03)
    m.box((0, -0.30, -0.02), (2.30, 0.62, 0.16), 'Shiny', wood, bevel=0.03)
    m.box((0, -0.085, 0.60), (1.95, 0.05, 0.62), 'Shiny', dark, bevel=0.02)
    for s in (-1, 1):
        m.box((s * 1.13, -0.32, 0.08), (0.10, 0.64, 0.24), 'Shiny', dark, bevel=0.03)
        m.cyl((s * 1.05, -0.50, -0.47), 0.055, 0.80, 'Shiny', dark, r2=0.085, seg=14)
        m.cyl((s * 0.62, -0.13, 0.62), 0.028, 0.22, 'Gold', '#ffcf5a', seg=10); m.cyl((s * 0.62, -0.13, 0.80), 0.022, 0.18, 'Flat', CREAM, seg=10)
        m.cyl((s * 1.0, 0.25, -0.93), 0.07, 0.08, 'Gold', '#ffcf5a', rot=(0, 90, 0), seg=12)
    whites = 21
    for k in range(whites):
        w = 2.12 / whites; x = -1.06 + (k + 0.5) * w
        m.box((x, -0.36, 0.085), (w * 0.90, 0.44, 0.05), 'Shiny', '#fdfaf0', bevel=0.008, seg=1)
        if k % 7 not in (2, 6) and k < whites - 1: m.box((x + w / 2, -0.27, 0.125), (w * 0.55, 0.27, 0.06), 'Shiny', '#17161a', bevel=0.008, seg=1)
    m.box((0, -0.14, 0.52), (0.62, 0.03, 0.40), 'Flat', CREAM, rot=(-12, 0, 0)); m.box((0, -0.165, 0.52), (0.012, 0.035, 0.40), 'Flat', '#b9ad92', rot=(-12, 0, 0))
    for k in (-1, 0, 1): m.box((k * 0.09, -0.16, -0.86), (0.05, 0.22, 0.025), 'Gold', '#ffcf5a', bevel=0.008)


def couch(m):
    """2.4 m of it, middle at the origin. You'd sit facing -y."""
    red, dark = '#c93a55', '#a52a45'
    m.box((0, 0.0, -0.28), (2.05, 0.95, 0.36), 'Flat', dark, bevel=0.07, seg=3)
    m.box((0, 0.42, 0.16), (2.20, 0.30, 0.95), 'Flat', red, bevel=0.13, seg=4, rot=(-8, 0, 0))
    for s in (-1, 1):
        m.box((s * 1.10, 0.0, 0.0), (0.30, 1.05, 0.66), 'Flat', red, bevel=0.13, seg=4)
        m.box((s * 0.49, -0.08, 0.0), (0.93, 0.86, 0.26), 'Flat', '#dc5069', bevel=0.10, seg=4)
        m.box((s * 0.49, 0.22, 0.32), (0.90, 0.22, 0.56), 'Flat', '#dc5069', bevel=0.10, seg=4, rot=(-14, 0, 0))
        for y in (-0.36, 0.36): m.cyl((s * 0.92, y, -0.53), 0.035, 0.16, 'Shiny', '#6b4326', r2=0.05, seg=10)
    m.box((-0.72, -0.12, 0.30), (0.46, 0.17, 0.44), 'Flat', '#f5c542', bevel=0.075, seg=3, rot=(-24, 0, 22))
    m.box((0.70, -0.10, 0.30), (0.44, 0.17, 0.42), 'Flat', '#3f7fd0', bevel=0.075, seg=3, rot=(-26, 0, -26))
    for x, z in ((-0.6, 0.45), (0.0, 0.47), (0.6, 0.45)): m.ball((x, 0.245, z), (0.03, 0.015, 0.03), 'Flat', dark, seg=8)


def bath(m):
    """On four feet, with water in it still. Middle at the origin."""
    def shell(size, rise, mat, col, top=0.36, low=-0.40, **k):
        bm = bmesh.new(); rings = []
        for i in range(9):
            t = i / 8; a = t * math.pi / 2; r = 0.30 + 0.70 * math.sin(a) ** 0.8; z = low + (top - low) * (1 - math.cos(a)) + rise
            rings.append([bm.verts.new((0.96 * size * r * math.copysign(abs(math.cos(b)) ** 0.75, math.cos(b)), 0.50 * size * r * math.copysign(abs(math.sin(b)) ** 0.85, math.sin(b)), z + 0.10 * max(0, math.cos(b)) ** 2 * t)) for b in [j / 32 * 2 * math.pi for j in range(32)]])
        for a, b in zip(rings, rings[1:]):
            for j in range(32): bm.faces.new((a[j], a[(j + 1) % 32], b[(j + 1) % 32], b[j]))
        bm.faces.new(list(reversed(rings[0])))
        m.add(bm, mat, col, smooth=60, **k)
    shell(1.0, 0, 'Shiny', '#fbfdff'); shell(0.93, 0.04, 'Shiny', '#dfeaf2')
    m.tube([(0.98 * math.copysign(abs(math.cos(b)) ** 0.75, math.cos(b)), 0.515 * math.copysign(abs(math.sin(b)) ** 0.85, math.sin(b)), 0.37 + 0.10 * max(0, math.cos(b)) ** 2) for b in [j / 40 * 2 * math.pi for j in range(41)]], 0.045, 'Shiny', '#ffffff', seg=10, caps=False)
    water = [(0.86 * math.copysign(abs(math.cos(b)) ** 0.75, math.cos(b)), 0.43 * math.copysign(abs(math.sin(b)) ** 0.85, math.sin(b))) for b in [j / 32 * 2 * math.pi for j in range(32)]]
    m.slab(water, 0.02, 'Shiny', '#79c6e6', m=at((0, 0, 0.20)))
    for x, y, r in ((0.3, 0.1, 0.13), (0.45, -0.12, 0.11), (0.12, -0.16, 0.10), (0.55, 0.08, 0.09), (-0.1, 0.2, 0.09), (0.28, -0.02, 0.12)): m.ball((x, y, 0.25), r, 'Flat', '#ffffff', seg=12)
    m.ball((-0.35, -0.02, 0.29), (0.10, 0.085, 0.07), 'Shiny', '#ffd21f', seg=12); m.ball((-0.42, -0.02, 0.385), 0.055, 'Shiny', '#ffd21f', seg=12); m.cyl((-0.485, -0.02, 0.375), 0.022, 0.04, 'Flat', '#f28a1c', r2=0.01, rot=(0, -90, 0), seg=8) # a duck
    for x in (-0.6, 0.6):
        for s in (-1, 1): m.tube([(x, s * 0.30, -0.26), (x * 1.12, s * 0.40, -0.40), (x * 1.08, s * 0.38, -0.52), (x * 1.16, s * 0.43, -0.56)], [0.05, 0.05, 0.04, 0.055], 'Gold', '#ffcf5a', seg=8, smooth_path=2)
    m.tube([(-0.95, 0, 0.30), (-1.0, 0, 0.62), (-0.86, 0, 0.72), (-0.76, 0, 0.62)], 0.032, 'Gold', '#ffcf5a', seg=10, smooth_path=3)


def balloon(m):
    # Its bag is where they bounce: that's the middle of it.
    stored(m, 'aircraft_balloon_rainbow', scale(15 / 5.1) @ move(0, 0, -6.55), smooth=60)


def blimp(m):
    stored(m, 'aircraft_blimp', scale(11 / 6.6) @ move(0, 0, -3.3), smooth=60, colour=lambda c: tuple(np.array((1.0, 0.36, 0.42)) * (0.75 + 0.25 * max(c))) if min(c) > 0.70 else c)


def cow(m):
    # Lying on the wind, as far as a cow can: the middle of it is at the origin.
    stored(m, 'cattle_cow', scale(1.55) @ move(0, 0.18, -0.85), smooth=30)


def plane(m):
    """The inside of it, and only that: they never see it from anywhere else. It flies along -y. The floor is at z = 0, and it ends at
    y = 1.6: the open door."""
    end, front, half, wall = 1.6, -9.6, 2.45, 1.15
    skin, rib, floor = '#a9b3a4', '#7f8b7c', '#6f7674'
    # The hull: straight walls, and a round roof.
    arch = [(half, 0.0), (half, wall)] + [(half * math.cos(a), wall + 1.75 * math.sin(a)) for a in [k / 14 * math.pi for k in range(1, 14)]] + [(-half, wall), (-half, 0.0)]
    bm = bmesh.new(); rows = [[bm.verts.new((x, y, z)) for x, z in arch] for y in (front, end - 0.5)]
    for i in range(len(arch) - 1): bm.faces.new((rows[0][i], rows[0][i + 1], rows[1][i + 1], rows[1][i]))
    m.add(bm, 'Flat', skin, smooth=50)
    bm = bmesh.new(); bm.faces.new([bm.verts.new((x, front, z)) for x, z in arch]); m.add(bm, 'Flat', rib)
    for k in range(8):
        y = end - 0.55 - k * 1.45
        thick = 0.13 if k == 0 else 0.07
        m.tube([(x * 0.985, y, z * 0.99) for x, z in arch], thick, 'Flat', '#e2b52c' if k == 0 else rib, seg=6, caps=True, flat=0.8)
    for x, z in ((1.75, 2.52), (-1.75, 2.52), (2.30, 1.75), (-2.30, 1.75)): m.tube([(x, front, z), (x, end - 0.6, z)], 0.035, 'Flat', '#d8d2be' if z > 2 else '#c9553f', seg=6)
    # The floor, with rollers for the freight, and the edge.
    m.box((0, (front + end) / 2, -0.10), (2 * half, end - front, 0.20), 'Flat', floor)
    for x in (-0.55, 0.55):
        for s in (-0.13, 0.13): m.box((x + s, (front + end) / 2 - 0.2, 0.012), (0.03, end - front - 0.9, 0.035), 'Flat', '#8d9492')
        for k in range(26): m.cyl((x, end - 0.7 - k * 0.42, 0.018), 0.026, 0.24, 'Shiny', '#c5cbc9', rot=(0, 90, 0), seg=8)
    for k in range(14):
        x = -half + (k + 0.5) * 2 * half / 14
        m.slab([(-0.175, -0.15), (0.0, -0.15), (0.175, 0.15), (0.0, 0.15)], 0.012, 'Flat', '#e9b91f' if k % 2 == 0 else '#26262a', m=at((x, end - 0.17, 0.0)))
        m.slab([(0.0, -0.15), (0.175, -0.15), (0.35, 0.15), (0.175, 0.15)], 0.012, 'Flat', '#26262a' if k % 2 == 0 else '#e9b91f', m=at((x - 0.0, end - 0.17, 0.0))) if k < 13 else None
    # Benches of red webbing along the walls.
    for s in (-1, 1):
        m.box((s * 2.10, front / 2 - 0.4, 0.46), (0.50, 7.2, 0.04), 'Cloth', '#b8402f', bevel=0.012)
        m.box((s * 2.36, front / 2 - 0.4, 0.86), (0.04, 7.2, 0.55), 'Cloth', '#b8402f', bevel=0.012)
        for k in range(9):
            y = front / 2 - 3.8 + k * 0.85
            m.tube([(s * 1.88, y, 0.44), (s * 1.88, y, 0.02)], 0.018, 'Flat', '#c9ccc5', seg=6); m.box((s * 2.10, y, 0.483), (0.50, 0.05, 0.01), 'Cloth', '#8f2f22')
    # What else goes along.
    for x, y, a, b, c, col in ((-1.35, -7.4, 1.2, 1.1, 1.0, '#b98a52'), (0.1, -8.0, 1.4, 1.2, 1.5, '#a97a45'), (1.45, -7.5, 1.1, 1.1, 0.8, '#b98a52'), (-1.3, -7.5, 0.8, 0.8, 1.65, '#c59a63')):
        z = c / 2 if c < 1.6 else 1.0 + 0.32
        c = c if c < 1.6 else 0.64
        m.box((x, y, z), (a, b, c), 'Flat', col, bevel=0.02)
        for u in (-1, 1): m.box((x + u * (a / 2 - 0.07), y + b / 2 + 0.012, z), (0.12, 0.03, c), 'Flat', shade(col, 0.8)); m.box((x, y + b / 2 + 0.012, z + u * (c / 2 - 0.06)), (a, 0.034, 0.11), 'Flat', shade(col, 0.86))
    # Lamps down the middle, and the one that says when.
    for k in range(4): m.box((0, end - 2.3 - k * 2.1, wall + 1.68), (0.20, 1.0, 0.05), 'Glow', '#fff0cf', bevel=0.015, part='Lamps')
    for s in (-1, 1):
        m.box((s * 1.62, end - 0.42, 2.18), (0.30, 0.12, 0.52), 'Flat', '#2c2f31', bevel=0.03, rot=(0, s * 32, 0))
        for part, z, col in (('Stop', 0.11, '#ff4433'), ('Go', -0.11, '#5aff6a')):
            p = Vector((s * 1.62, end - 0.35, 2.18)) + Matrix.Rotation(math.radians(s * 32), 4, 'Y') @ Vector((0, 0, z))
            m.cyl(p, 0.085, 0.05, 'Glow', col, rot=(90, 0, 0), seg=18, part=part)


def field(m):
    """Where they come down. Round the origin there's room; the haystacks are models of their own (Hay)."""
    dice = np.random.default_rng(3)
    put = lambda name, x, y, t=0, s=1.0: stored(m, name, at((x, y, 0), (0, 0, t), s), smooth=30)
    put('windmill', 34, 46, 25, 1.5); put('machine_tractor_red', -13, 17, 130, 1.25); put('cart_hay', 11, 15, -40, 1.25)
    put('monster_scarecrow', 8.5, 5.5, 15, 1.2)
    for x, y, t in ((-19, 6, 40), (-23, 12, -70), (17, 24, 160), (22, 9, -130)): put('cattle_cow' if t > 0 else 'cattle_cow_brown', x, y, t, 1.15)
    for x, y, t in ((14, -5, 200), (16, -8, 250), (12, -10, 120), (-15, -9, 20)): put('farm_sheep', x, y, t, 1.1)
    put('farm_pig', -9, 8.5, 75, 1.2); put('farm_pig', -11, 6.5, 130, 1.1)
    trees = 'tree_oak_medium tree_oak_small tree_oak_large tree_birch_a tree_oak_medium'.split()
    for k in range(30):
        a = k / 30 * 2 * math.pi + dice.uniform(-0.05, 0.05); r = dice.uniform(50, 74)
        put(trees[k % 5], math.cos(a) * r, math.sin(a) * r, dice.uniform(0, 360), dice.uniform(1.3, 2.0))
    for k in range(44):
        a = k / 44 * 2 * math.pi
        if abs(math.cos(a - 1.2)) > 0.985: continue
        put('fence_wood', math.cos(a) * 28.6, math.sin(a) * 28.6, math.degrees(a) + 90, 2.05)
    for k in range(34):
        a, r = dice.uniform(0, 6.28), dice.uniform(7, 45); put(['flower_daisy_white', 'flower_daisy_yellow', 'flower_tulip_red'][k % 3], math.cos(a) * r, math.sin(a) * r, 0, 1.4)


def hay(m):
    """What the one without a parachute ends up in, upside down. 2.3 m wide."""
    dice = np.random.default_rng(5)
    m.lathe([(1.18, 0.0), (1.24, 0.25), (1.08, 0.75), (0.74, 1.15), (0.36, 1.38), (0.30, 1.30), (0.26, 1.05), (0.0, 1.0)], 'Flat', '#e7c257', seg=26, wave=None)
    for k in range(330):
        a, t = dice.uniform(0, 6.283), dice.random() ** 0.7
        z = t * 1.36; r = np.interp(z, [0, 0.25, 0.75, 1.15, 1.38], [1.18, 1.24, 1.08, 0.74, 0.36])
        c = shade('#f0d06a', dice.uniform(0.72, 1.10)); l = dice.uniform(0.10, 0.22)
        m.box((math.cos(a) * r, math.sin(a) * r, z), (0.014, l, 0.014), 'Flat', c, rot=(dice.uniform(-50, 50), dice.uniform(-30, 30), math.degrees(a) + dice.uniform(-90, 90)), seg=1)
    for k in range(60):
        a, r = dice.uniform(0, 6.283), dice.uniform(1.2, 2.2)
        m.box((math.cos(a) * r, math.sin(a) * r, 0.01), (0.014, dice.uniform(0.12, 0.25), 0.012), 'Flat', shade('#e7c257', dice.uniform(0.8, 1.1)), rot=(0, 0, dice.uniform(0, 360)), seg=1)


ALL = dict(Pack=pack, Canopy=canopy, Goose=goose, Piano=piano, Couch=couch, Bath=bath, Balloon=balloon, Blimp=blimp, Cow=cow, Plane=plane, Field=field, Hay=hay)

if __name__ == '__main__':
    for name in [a for a in sys.argv[1:] if a[0] != '-'] or ALL:
        kit.clear(); bpy.data.images.remove(bpy.data.images['palette']) if 'palette' in bpy.data.images else None
        m = Model(name); ALL[name](m); lo, hi = size(m)
        root, obs = m.objects(); kit.export(name, [root] + obs)
        print(name, 'measures', (hi - lo).round(2), 'from', lo.round(2), 'faces', sum(len(b['f']) for b in m.bins.values()), 'parts', sorted('_'.join(k) for k in m.bins), os.path.getsize(os.path.join(OUT, name + '.fbx')) // 1024, 'KB')
        if '-q' not in sys.argv: kit.picture(os.path.join(WORK, name + '.png'), obs, (520, 400), samples=8, view=(0.8, -1, 0.35) if name != 'Pack' else (0.6, 1, 0.35))
