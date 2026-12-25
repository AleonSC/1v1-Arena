"""The incinerator: an iron oven with a tray in front, a flap that swallows, a big red button and a chimney. Game axes, in place:
the tray, the button and the mouth are where Sim/Pit.cs says. Parts that move or light up are meshes of their own."""
from base import *

BODY, DARK, TRIM = '#5a4038', '#2c2b2d', '#c79a2c'
TRAY, TW, FRONT, BACK = (-0.9, 0.85, 13.82), 0.85, 13.3, 14.3


def b(p, x0, x1, y0, y1, z0, z1, mat, col, bevel=0.0, **k):
    """A box by its sides in the game's axes."""
    p.box(G((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), (abs(x1 - x0), abs(z1 - z0), abs(y1 - y0)), mat, col, bevel=bevel, **k)


def rust(col, k=0.5):
    def paint(v):
        low = max(0, 0.5 - v.z * 0.35)
        return mix(col, RUST, max(0, min(1, k * (rough(v, 0.55, 3) + 0.15 + low) * 1.4)))
    return paint


def rivets(p, a, c, n, r=0.022, way=(0, 0, -1)):
    a, c = Vector(a), Vector(c)
    for i in range(n):
        q = a + (c - a) * (i / max(1, n - 1))
        d = G(*way)
        p.ball(G(*q), (r, r, r), 'Rust', '#7a5a48', seg=6)


def facing(p, name, x0, x1, y0, y1, z, col='#ffffff', **k):
    """A sign that is read from the pit: looking along +z, with x to the right."""
    p.sheet([G(x0, y0, z), G(x1, y0, z), G(x1, y1, z), G(x0, y1, z)], name, col, **k)


def furnace():
    p = Piece('Furnace')
    p.part = 'Oven'
    iron = rust(BODY, 0.55)
    # The body has a hole in it where the mouth is: x -1.5..-0.3, y 1.12..2.0.
    mx0, mx1, my0, my1, z = -1.55, -0.25, 1.10, 2.02, BACK
    b(p, -3, mx0, 0, 4.4, z, 16.4, 'Rust', iron, 0.03, cuts=5); b(p, mx1, 3, 0, 4.4, z, 16.4, 'Rust', iron, 0.03, cuts=6)
    b(p, mx0, mx1, 0, my0, z, 16.4, 'Rust', iron); b(p, mx0, mx1, my1, 4.4, z, 16.4, 'Rust', iron, cuts=3)
    b(p, -3.15, 3.15, 4.36, 4.62, z - 0.12, 16.4, 'Metal', IRON, 0.03); b(p, -3.12, 3.12, 0, 0.22, z - 0.1, 16.4, 'Metal', IRON, 0.02)
    p.mesh([G(-3, 4.6, z), G(3, 4.6, z), G(1.0, 5.9, 14.9), G(-1.0, 5.9, 14.9), G(-3, 4.6, 16.4), G(3, 4.6, 16.4), G(1.0, 5.9, 16.4), G(-1.0, 5.9, 16.4)], [(0, 1, 2, 3), (1, 5, 6, 2), (4, 0, 3, 7), (3, 2, 6, 7)], 'Rust', iron, smooth=1)
    for x in (-2.95, -1.75, 0.0, 1.5, 2.95):
        b(p, x - 0.06, x + 0.06, 0.2, 4.4, z - 0.05, z, 'Metal', IRON, 0.01)
        rivets(p, (x, 0.45, z - 0.055), (x, 4.2, z - 0.055), 12)
    b(p, -3, 3, 2.94, 3.06, z - 0.045, z, 'Metal', IRON, 0.01)
    # chimney
    p.lathe([(0.62, 5.8), (0.62, 6.0), (0.52, 6.05), (0.50, 8.4), (0.56, 8.42), (0.56, 8.56), (0.49, 8.6), (0.47, 11.2), (0.56, 11.22), (0.58, 11.5), (0.44, 11.5), (0.40, 10.6)], 'Rust', lambda v: mix(rust(BODY, 0.6)(v), '#1a1818', max(0, (v.z - 9.4) * 0.5)), c=G(0, 0, 15.65), seg=20, caps=False)
    # the mouth: a frame and a brick throat
    f = 0.13
    for x0, x1, y0, y1 in ((mx0 - f, mx1 + f, my1, my1 + f), (mx0 - f, mx1 + f, my0 - 0.05, my0), (mx0 - f, mx0, my0, my1), (mx1, mx1 + f, my0, my1)):
        b(p, x0, x1, y0, y1, z - 0.09, z + 0.05, 'Metal', DARK, 0.015)
    soot = '#2a1a14'
    p.mesh([G(mx0, my0, z), G(mx1, my0, z), G(mx1, my1, z), G(mx0, my1, z), G(mx0 + .1, my0, 15.7), G(mx1 - .1, my0, 15.7), G(mx1 - .1, my1 - .1, 15.7), G(mx0 + .1, my1 - .1, 15.7)],
           [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'Stone', soot, smooth=1)
    # pipes and a wheel
    for x, r in ((2.35, 0.09), (2.62, 0.06)):
        p.tube([G(x, 0.2, z - 0.16), G(x, 3.3, z - 0.16), G(x - 0.1, 3.75, z - 0.12), G(x - 0.35, 4.0, z + 0.1)], r, 'Metal', '#7b5a42' if r > 0.07 else STEEL, seg=9, smooth_path=3)
        for y in (0.9, 2.3):
            p.cyl(G(x, y, z - 0.16), r + 0.03, 0.09, 'Metal', IRON, seg=10)
    p.ring(G(2.35, 1.6, z - 0.33), 0.15, 0.018, 'Plain', '#a2392e', rot=(90, 0, 0), seg=16, sides=6)
    for a in (0, 60, 120):
        q = math.radians(a)
        p.tube([G(2.35 + math.cos(q) * 0.15, 1.6 + math.sin(q) * 0.15, z - 0.33), G(2.35 - math.cos(q) * 0.15, 1.6 - math.sin(q) * 0.15, z - 0.33)], 0.011, 'Plain', '#a2392e', seg=5)
    p.tube([G(2.35, 1.6, z - 0.2), G(2.35, 1.6, z - 0.34)], 0.02, 'Metal', STEEL, seg=6)
    # signs
    b(p, -2.3, 2.3, 3.32, 4.13, z - 0.12, z - 0.05, 'Metal', DARK, 0.02)
    facing(p, 'incinerator', -2.25, 2.25, 3.35, 4.10, z - 0.125)
    facing(p, 'organic', -1.72, -0.08, 2.24, 2.82, z - 0.012)
    facing(p, 'hazard', -3.0, -0.0, 0.24, 0.50, z - 0.052); facing(p, 'hazard', 0.0, 3.0, 0.24, 0.50, z - 0.052)

    # ---- the tray
    p.part = 'Tray'
    x0, x1 = TRAY[0] - TW, TRAY[0] + TW
    steel = lambda v: mix(STEEL, '#6f6a62', 0.4 + 0.7 * rough(v, 0.2, 4))
    b(p, x0, x1, 0.78, 0.83, FRONT, BACK, 'Metal', steel, 0.0, cuts=4)
    b(p, x0, x1, 0.70, 1.08, FRONT, FRONT + 0.05, 'Metal', steel, 0.012); b(p, x0, x0 + 0.05, 0.70, 1.08, FRONT, BACK, 'Metal', steel, 0.012); b(p, x1 - 0.05, x1, 0.70, 1.08, FRONT, BACK, 'Metal', steel, 0.012)
    p.tube([G(x0 + 0.02, 1.09, BACK - 0.05), G(x0 + 0.02, 1.09, FRONT + 0.025), G(x1 - 0.02, 1.09, FRONT + 0.025), G(x1 - 0.02, 1.09, BACK - 0.05)], 0.028, 'Metal', '#b9c0c2', seg=7)
    facing(p, 'hazard', x0 + 0.03, x1 - 0.03, 0.80, 0.99, FRONT - 0.002)
    for x in (x0 + 0.12, x1 - 0.12):
        b(p, x - 0.05, x + 0.05, 0, 0.72, FRONT + 0.08, FRONT + 0.18, 'Metal', IRON, 0.01)
        b(p, x - 0.12, x + 0.12, 0, 0.03, FRONT + 0.02, FRONT + 0.24, 'Metal', IRON, 0.01)
    b(p, x0 + 0.1, x1 - 0.1, 0.30, 0.38, FRONT + 0.1, FRONT + 0.16, 'Metal', IRON, 0.01)
    for i in range(5):  # rollers
        p.cyl(G(TRAY[0], 0.835, FRONT + 0.16 + i * 0.18), 0.022, TW * 2 - 0.16, 'Metal', '#aab1b3', seg=8, rot=(0, 90, 0))

    # ---- the desk with the button
    p.part = 'Desk'
    desk = rust('#5f6b60', 0.4)
    b(p, 0.42, 1.28, 0, 0.86, 13.78, BACK, 'Rust', desk, 0.025, cuts=2)
    v = [G(x, y, q) for x in (0.38, 1.32) for y, q in ((0.84, 13.70), (0.90, 13.70), (1.14, BACK), (0.84, BACK))]
    p.mesh(v, [(0, 1, 2, 3), (7, 6, 5, 4), (1, 5, 6, 2), (0, 4, 5, 1), (4, 0, 3, 7)], 'Metal', lambda q: mix('#8b9398', RUST, 0.2 + 0.5 * rough(q, 0.2, 2)), smooth=1)
    n = Vector((0, 0.928, -0.371)).normalized()  # out of the sloping top
    up = Vector((0, 0.371, 0.928)).normalized()
    top = lambda x, t, h=0.0: G(*(Vector((x, 0.90, 13.70)) + up * t + n * h))
    tilt = (21.8, 0, 0)
    p.cyl(top(0.85, 0.235, 0.012), 0.155, 0.03, 'Plain', TRIM, seg=24, rot=tilt, bevel=0.006)
    p.cyl(top(0.85, 0.235, 0.035), 0.112, 0.05, 'Metal', IRON, seg=20, rot=tilt, bevel=0.006)
    p.sheet([top(0.69, 0.455, 0.004), top(1.01, 0.455, 0.004), top(1.01, 0.575, 0.004), top(0.69, 0.575, 0.004)], 'burn')
    for x, c in ((0.48, '#4c7a4a'), (0.55, '#a8392f'), (1.19, '#c79a2c')):
        p.cyl(top(x, 0.2, 0.014), 0.02, 0.028, 'Plain', c, seg=10, rot=tilt)
    # a dial
    p.cyl(G(0.85, 1.75, z - 0.05), 0.24, 0.10, 'Metal', DARK, seg=24, rot=(90, 0, 0), bevel=0.02)
    p.cyl(G(0.85, 1.75, z - 0.103), 0.205, 0.006, 'Plain', '#ddd8c8', seg=24, rot=(90, 0, 0))
    for i in range(9):
        a = math.radians(210 - i * 30)
        o, q = (0.18, 0.145) if i % 2 == 0 else (0.18, 0.16)
        p.tube([G(0.85 + math.cos(a) * o, 1.75 + math.sin(a) * o, z - 0.107), G(0.85 + math.cos(a) * q, 1.75 + math.sin(a) * q, z - 0.107)], 0.006, 'Plain', '#a8392f' if i > 5 else BLACK, seg=4)
    # six bulbs that count, three for each
    b(p, 0.18, 1.52, 2.24, 2.84, z - 0.09, z - 0.02, 'Metal', DARK, 0.02)
    for who in (0, 1):
        for i in range(3):
            p.ring(G(0.42 + i * 0.43 + 0.0, 2.68 - who * 0.28, z - 0.095), 0.075, 0.014, 'Metal', STEEL, seg=14, sides=5, rot=(90, 0, 0))

    # ---- what moves and lights up
    p.part = 'Button'; p.pivots['Button'] = top(0.85, 0.235, 0.06)
    p.lathe([(0.088, 0.0), (0.095, 0.012), (0.095, 0.035), (0.082, 0.052), (0.05, 0.062), (0, 0.065)], 'Glow', '#d63a2c', c=top(0.85, 0.235, 0.055), rot=tilt, seg=22, gloss=0.35)
    p.part = 'Flap'; p.pivots['Flap'] = G((mx0 + mx1) / 2, my1, z - 0.03)
    b(p, mx0 + 0.01, mx1 - 0.01, my0 + 0.02, my1, z - 0.045, z - 0.015, 'Metal', rust('#53575b', 0.5), 0.008, cuts=3)
    for x in (mx0 + 0.18, mx1 - 0.18):
        b(p, x - 0.04, x + 0.04, my0 + 0.06, my1 - 0.02, z - 0.065, z - 0.04, 'Metal', IRON, 0.008)
    facing(p, 'hazard', mx0 + 0.24, mx1 - 0.24, my0 + 0.08, my0 + 0.22, z - 0.048)
    p.part = 'Needle'; p.pivots['Needle'] = G(0.85, 1.75, z - 0.112)
    p.mesh([G(0.85 - 0.012, 1.75 - 0.04, z - 0.113), G(0.85 + 0.012, 1.75 - 0.04, z - 0.113), G(0.85, 1.75 + 0.165, z - 0.113)], [(0, 1, 2)], 'Plain', '#a8392f')
    p.part = 'Fire'
    p.quad([G(mx0 + .1, my0, 15.68), G(mx1 - .1, my0, 15.68), G(mx1 - .1, my1 - .1, 15.68), G(mx0 + .1, my1 - .1, 15.68)], 'Glow', '#ff8a2e')
    p.mesh([G(mx0, my0 + 0.012, z + 0.1), G(mx1, my0 + 0.012, z + 0.1), G(mx1 - .1, my0 + 0.012, 15.68), G(mx0 + .1, my0 + 0.012, 15.68)], [(0, 1, 2, 3)], 'Glow', '#b4420f')
    for who in (0, 1):
        for i in range(3):
            p.part = f'Bulb{who}{i}'
            p.ball(G(0.42 + i * 0.43, 2.68 - who * 0.28, z - 0.09), (0.062, 0.035, 0.062), 'Glow', '#ffffff', seg=12)
    p.part = 'Lamp'; p.pivots['Lamp'] = G(1.75, 4.62, 14.55)
    p.lathe([(0.10, 0.0), (0.10, 0.12), (0.07, 0.19), (0, 0.21)], 'Glow', '#ff9a2a', c=G(1.75, 4.68, 14.55), seg=14)
    p.part = 'Oven'
    p.cyl(G(1.75, 4.65, 14.55), 0.13, 0.08, 'Metal', IRON, seg=14)
    p.part = 'Body'
    return p.bake(rays=22, reach=1.1, strong=0.85)


def look(*_):
    p = furnace()
    print(p.faces())
    obs = p.objects(show=True)[1]
    kit.picture(os.path.join(WORK, 'furnace.png'), obs, size=(1300, 1100), view=(0.25, 1, 0.16), target=G(0, 2.2, 14.3), samples=20, far=8.5, lens=45, world=0.7)

