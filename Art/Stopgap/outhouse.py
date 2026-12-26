"""The outhouse: where all this is going. It looks along -y, its door hangs on the left (+x) and opens outwards."""
from bench import *

W, H, D = 0.62, 2.3, 0.62  # half its width, its height, half its depth: Canyon.HouseHalf
WALL, TRIM, ROOF, INSIDE = '#5fb0a8', '#f3ead6', '#b9402f', '#a57a4c'


def planks(p, a, b, z0, z1, n, out, col, thick=0.024, gap=0.006, top=None):
    """Upright boards from a to b (seen from above). out: which side is outside. top(t): how high they go there."""
    a, b, out = Vector((*a, 0)), Vector((*b, 0)), Vector((*out, 0)).normalized()
    d = (b - a) / n
    turn_ = math.degrees(math.atan2(d.y, d.x))
    for i in range(n):
        h = (top((i + 0.5) / n) if top else z1) - z0
        c = a + d * (i + 0.5) - out * thick / 2
        paint = worn(kit.shade(kit.rgb(col) if False else col, 0.9 + 0.2 * chance(i, n, z0)), 0.10, 0.25, i, 0.45, '#8a5a3a', 0.45)
        p.box((c.x, c.y, z0 + h / 2), (d.length - gap, thick, h), 'Wood', paint, bevel=0.004, seg=1, rot=(0, 0, turn_), cuts=2)


def outhouse():
    p = Piece('Outhouse')
    p.part = 'House'
    slope = lambda t: H - 0.10 + 0.0 * t
    # Corner posts, walls with the roof falling towards the back.
    front, back = H + 0.06, H - 0.18
    for s in (-1, 1):
        p.box((s * (W - 0.035), -D + 0.035, front / 2), (0.07, 0.07, front), 'Wood', worn(TRIM, 0.08, 0.3, 1, 0.4, '#8a5a3a', 0.4), bevel=0.006, seg=1, cuts=3)
        p.box((s * (W - 0.035), D - 0.035, back / 2), (0.07, 0.07, back), 'Wood', worn(TRIM, 0.08, 0.3, 2, 0.4, '#8a5a3a', 0.4), bevel=0.006, seg=1, cuts=3)
        planks(p, (s * W, D - 0.07), (s * W, -D + 0.07), 0.03, 0, 8, (s, 0), WALL, top=lambda t: back + (front - back) * t - 0.02)
    planks(p, (W - 0.07, D), (-W + 0.07, D), 0.03, back - 0.02, 8, (0, 1), WALL)
    # The front: a frame round the door.
    for s in (-1, 1):
        p.box((s * (W - 0.115), -D + 0.02, 1.02), (0.10, 0.03, 2.04), 'Wood', worn(TRIM, 0.08, 0.3, 3, 0.4, '#8a5a3a', 0.4), bevel=0.005, seg=1, cuts=3)
    planks(p, (-W + 0.07, -D), (W - 0.07, -D), 2.02, front - 0.02, 8, (0, -1), WALL)
    p.box((0, -D - 0.005, 2.06), (W * 2, 0.035, 0.09), 'Wood', TRIM, bevel=0.006, seg=1)
    # Roof: boards under corrugated tin, and a pipe for the smell.
    tilt = math.degrees(math.atan2(front - back, 2 * D))
    n, m = 34, 2
    verts, faces = [], []
    for side in (1, -1):
        for i in range(n + 1):
            for j in range(m):
                y = -D - 0.16 + (2 * D + 0.28) * j
                verts.append((-W - 0.14 + (2 * W + 0.28) * i / n, y, front + 0.05 - (y + D) * math.tan(math.radians(tilt)) + 0.014 * math.sin(i * math.pi / 2 * 1.0) + side * 0.003))
    k = (n + 1) * m
    for i in range(n):
        a = i * m
        faces += [(a, a + m, a + m + 1, a + 1), (k + a + 1, k + a + m + 1, k + a + m, k + a)]
    p.mesh(verts, faces, 'Metal', worn(ROOF, 0.18, 0.3, 4), smooth=30, gloss=0.35)
    p.box((0, -D - 0.10, front + 0.035), (2 * W + 0.24, 0.03, 0.05), 'Wood', TRIM, bevel=0.005, seg=1); p.box((0, D + 0.07, back - 0.0), (2 * W + 0.24, 0.03, 0.05), 'Wood', TRIM, bevel=0.005, seg=1)
    p.cyl((-0.34, 0.36, back + 0.36), 0.045, 0.85, 'Metal', '#9ba0a3', seg=12); p.lathe([(0.085, 0), (0.07, 0.03), (0.0, 0.07)], 'Metal', '#8d9295', c=(-0.34, 0.36, back + 0.80), seg=12)
    # Inside: floor, the bench with its hole, a roll of paper.
    p.box((0, 0, 0.03), (2 * W - 0.06, 2 * D - 0.04, 0.06), 'Wood', worn(INSIDE, 0.1, 0.3, 5), bevel=0.004, seg=1)
    p.box((0, 0.28, 0.27), (2 * W - 0.06, 0.03, 0.44), 'Wood', worn(INSIDE, 0.12, 0.3, 6)); p.box((0, 0.42, 0.49), (2 * W - 0.05, 0.34, 0.035), 'Wood', worn('#c79a62', 0.12, 0.3, 7), bevel=0.006, seg=1)
    p.ring((0, 0.42, 0.512), 0.125, 0.026, 'Plain', '#f4f1e6', seg=24, sides=8, gloss=0.7); p.cyl((0, 0.42, 0.509), 0.11, 0.004, 'Plain', '#0c0a09', seg=20)
    p.lathe([(0.018, -0.05), (0.052, -0.05), (0.052, 0.05), (0.018, 0.05)], 'Cloth', '#fbf8ef', c=(W - 0.09, 0.05, 0.86), rot=(90, 0, 0), seg=16, caps=False)
    p.box((W - 0.09, 0.105, 0.79), (0.09, 0.002, 0.14), 'Cloth', '#fbf8ef')
    p.cyl((W - 0.09, 0.05, 0.86), 0.012, 0.14, 'Wood', INSIDE, seg=8, rot=(90, 0, 0))
    # The step, and stones under the corners.
    p.box((0, -D - 0.17, 0.045), (0.86, 0.30, 0.09), 'Wood', worn('#9a7246', 0.12, 0.3, 8, 0.4), bevel=0.01, seg=1, cuts=2)
    p.text('THE  LAST  RESORT', (0, -D - 0.026, 2.185), 0.108, 'Paint', '#fff3d2', deep=0.006)

    # The door, shut. It turns round its hinges.
    p.part = 'Door'
    w = W - 0.165
    p.pivots['Door'] = (w, -D + 0.005, 0)
    planks(p, (-w, -D - 0.004), (w, -D - 0.004), 0.08, 2.0, 6, (0, -1), '#f0e2c0')
    for z in (0.42, 1.66):
        p.box((0, -D - 0.014, z), (2 * w - 0.02, 0.02, 0.12), 'Wood', worn(TRIM, 0.08, 0.3, 9), bevel=0.005, seg=1, cuts=2)
        p.box((w - 0.09, -D - 0.027, z), (0.20, 0.008, 0.035), 'Metal', '#3c3e42', bevel=0.003, seg=1)
    q = math.hypot(2 * w - 0.1, 1.12)
    p.box((0, -D - 0.013, 1.04), (q - 0.10, 0.018, 0.10), 'Wood', worn(TRIM, 0.08, 0.3, 10), bevel=0.005, seg=1, cuts=2, rot=(0, math.degrees(math.atan2(1.12, 2 * w - 0.1)), 0))
    moon = [(math.sin(a) * 0.115, math.cos(a) * 0.115) for a in np.linspace(math.radians(20), math.radians(-200), 20)]
    moon = [(0.115 * math.cos(a), 0.115 * math.sin(a)) for a in np.linspace(math.radians(60), math.radians(300), 22)]
    inner = [(0.095 * math.cos(a) + 0.0535 * 0.9, 0.099 * math.sin(a)) for a in np.linspace(math.radians(285), math.radians(75), 20)]
    p.slab(moon + inner, 0.006, 'Plain', '#1c1410', m=Matrix.Translation((0, -D - 0.006, 1.86)) @ kit.turn(90, 0, 0))
    for s in (-1, 1):
        p.tube([(-w + 0.07, -D - 0.028 * (1 if s < 0 else -1.6), 0.98), (-w + 0.07, -D - 0.066 * (1 if s < 0 else -1.4), 1.0), (-w + 0.07, -D - 0.066 * (1 if s < 0 else -1.4), 1.12), (-w + 0.07, -D - 0.028 * (1 if s < 0 else -1.6), 1.14)], 0.009, 'Metal', '#3c3e42', seg=6)
    # Two signs, of which one is shown.
    for name, words, col in (('Vacant', 'VACANT', '#2f8f4d'), ('Occupied', 'OCCUPIED', '#c22f28')):
        p.part = name; p.pivots[name] = p.pivots['Door']
        p.box((0, -D - 0.027, 1.42), (0.46, 0.012, 0.13), 'Paint', col, bevel=0.006, seg=1)
        p.text(words, (0, -D - 0.035, 1.42), 0.083, 'Paint', '#fdf8ea', deep=0.003)
    return p.bake(rays=30, reach=0.8, strong=0.95)


def look(*_):
    p = outhouse()
    print(p.faces(), 'triangles')
    obs = []
    for x, open_ in ((0, 0), (2.4, 1)):
        root, made = p.objects(show=True)
        root.location = (x, 0, 0); root.rotation_euler = (0, 0, 0.45)
        for o in made:
            if o.name.startswith(('Door', 'Vacant', 'Occupied')) and open_:
                o.rotation_euler = (0, 0, math.radians(100))
            if o.name.startswith('Occupied' if open_ else 'Vacant'):
                o.hide_render = True
        obs += made
    bpy.context.view_layer.update()
    kit.picture(os.path.join(WORK, 'outhouse.png'), obs, size=(1300, 1000), view=(0.1, -1, 0.12), samples=20, far=6.4, lens=50, world=0.9)
