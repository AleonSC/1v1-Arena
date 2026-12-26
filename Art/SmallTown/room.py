"""The room round the table, for somebody 0.9 high: a table the size of a town square, and walls as far off as the horizon. One metre of the
town is a centimetre here, so the floor is 75 below."""
from bench import *

FLOOR, WIDE, DEEP, HIGH = -75.0, 250.0, 215.0, 175.0


def table():
    p = Piece('Table')
    p.part = 'TableTop'
    a, b, n = 46.0, 36.0, 72

    def edge(k, r=0.0):
        t = k * 2 * math.pi / n
        c, s = math.cos(t), math.sin(t)
        q = ((abs(c) / (a - r)) ** 6 + (abs(s) / (b - r)) ** 6) ** (-1 / 6)
        return c * q, s * q
    rings = [(0.9, -4.6), (0.0, -4.0), (0.0, -2.3), (0.5, -1.75), (1.2, -1.6), (12, -1.6)]
    v = [T(*edge(k, r), z) for r, z in rings for k in range(n)] + [T(0, 0, -1.6)]
    f = [(i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k) for i in range(len(rings) - 1) for k in range(n)] + [((len(rings) - 1) * n + k, (len(rings) - 1) * n + (k + 1) % n, len(v) - 1) for k in range(n)]
    p.mesh(v, f, 'Wood', worn('#a9764a', 0.12, 9, 5), smooth=30, gloss=0.5)
    for x in (-36, 36):
        for y in (-26, 26): p.cyl(T(x, y, (FLOOR - 4) / 2), 3.0, -FLOOR - 4, 'Wood', '#8f5f39', r2=3.8, seg=16)
    p.block(-37, -27, 37, 27, -10.5, -4.2, 'Wood', '#93623b', bevel=0.4)
    # What the town was made with, left lying about.
    def pot(x, y, col, lid=True):
        p.cyl(T(x, y, 0.6), 1.9, 4.4, 'Plain', '#eef1f0', seg=24, bevel=0.2); p.cyl(T(x, y, 0.5), 1.94, 2.4, 'Card', col, seg=24)
        if lid: p.cyl(T(x, y, 3.2), 2.05, 0.9, 'Plain', col, seg=24, bevel=0.15)
        else: p.cyl(T(x, y, 2.7), 1.6, 0.2, 'Plain', col, seg=20)
    pot(-41.2, 12, '#7fae45'); pot(-41, 7.4, '#d8443a', False); pot(41.2, -8, '#3b76c4'); pot(40.9, -12.8, '#f1c33c')
    def brush(x, y, z, turn_, col, long=17):
        m = put(x, y, turn_, z)
        p.place = m
        p.cyl((0, 0, 0), 0.42, long, 'Plain', col, r2=0.26, seg=10, rot=(90, 0, 0)); p.cyl((0, long / 2 + 0.9, 0), 0.4, 2.2, 'Metal', '#c9ced0', seg=10, rot=(90, 0, 0)); p.ball((0, long / 2 + 3.0, 0), (0.44, 1.5, 0.34), 'Card', '#6b4a30', seg=10)
        p.place = Matrix.Identity(4)
    brush(-41.3, -8, -1.15, 8, '#d8443a'); brush(12, 31.8, -1.15, 96, '#2f6b52'); brush(-14, -31.4, -1.15, 82, '#f1c33c')
    p.place = put(-26, 31.6, 93, -1.6)  # a pencil
    p.cyl((0, 0, 0.45), 0.45, 15, 'Plain', '#f1c33c', seg=6, rot=(90, 0, 0), smooth=1); p.cyl((0, -8.2, 0.45), 0.02, 1.6, 'Wood', '#e2c08a', r2=0.45, seg=10, rot=(-90, 0, 0)); p.cyl((0, 7.9, 0.45), 0.47, 1.0, 'Metal', '#c9ced0', seg=12, rot=(90, 0, 0)); p.cyl((0, 8.9, 0.45), 0.45, 1.2, 'Plain', '#e88a9a', seg=12, rot=(90, 0, 0)); p.place = Matrix.Identity(4)
    p.place = put(24, -31.6, 88, -1.6)  # a ruler
    p.box((0, 0, 0.12), (3.2, 24, 0.24), 'Wood', '#e2c08a', bevel=0.05)
    for k in range(47): p.box((-1.6 + (0.7 if k % 2 else 0.45), -11.5 + k * 0.5, 0.25), (1.0 if k % 2 == 0 else 0.55, 0.07, 0.02), 'Plain', '#3a2f2a')
    p.place = Matrix.Identity(4)
    p.place = put(41, 24, 40, -1.6)  # glue
    p.box((0, 0, 3.2), (3.6, 2.4, 6.4), 'Plain', '#f7f7f2', bevel=0.9, seg=3); p.box((0, -1.22, 3.0), (2.8, 0.1, 3.2), 'Card', '#3b76c4', bevel=0.05); p.cyl((0, 0, 7.1), 0.7, 1.6, 'Plain', '#e88a3c', r2=0.25, seg=14); p.text('GLUE', (0, -1.3, 3.0), 1.1, 'Plain', '#ffffff', deep=0.02, fine=1); p.place = Matrix.Identity(4)
    p.lathe([(2.6, 0.0), (2.9, 0.4), (3.1, 6.2), (2.8, 6.2), (2.6, 0.8), (0, 0.7)], 'Plain', '#e8eef0', c=T(-40.6, 25.6, -1.6), seg=28, caps=False)  # cocoa
    p.cyl(T(-40.6, 25.6, 3.4), 2.7, 0.1, 'Plain', '#6b3f28', seg=24); p.ring(T(-43.4, 24.2, 1.6), 1.7, 0.42, 'Plain', '#e8eef0', seg=18, rot=(90, 0, 26))
    p.bake(rays=18, reach=7, strong=0.8, floor=0.2)
    return p


def room():
    p = Piece('Room')
    p.part = 'Walls'
    W, D, H, F = WIDE, DEEP, HIGH, FLOOR
    wall, low = worn('#7fa9b0', 0.05, 60, 2), '#efe6d2'

    def plane(corners, mat, col, cuts=10, uv=None):
        p.quad([T(*c) for c in corners], mat, col, uv=uv, cuts=cuts)
    plane([(-W, -D, F), (W, -D, F), (W, D, F), (-W, D, F)], 'Wood', lambda v: shade(mix('#a8764a', '#8f6240', 0.5 + 0.9 * rough((math.floor(v.x / 14), 0, 0), 1.7, 3)), 1.0), 30)
    plane([(-W, D, H), (W, D, H), (W, -D, H), (-W, -D, H)], 'Plaster', '#f0e8d8')
    for a, b in (((-W, D), (W, D)), ((W, D), (W, -D)), ((W, -D), (-W, -D)), ((-W, -D), (-W, D))):
        plane([(*a, F), (*b, F), (*b, H), (*a, H)], 'Plaster', wall)
        A, B = Vector(a), Vector(b); d = (B - A).normalized(); out = Vector((d.y, -d.x))
        c = (A + B) / 2 + out * 1.5
        size = (abs(B.x - A.x) if abs(d.x) > 0.5 else 3, abs(B.y - A.y) if abs(d.y) > 0.5 else 3, 13)
        p.box(T(*c, F + 6.5), size, 'Wood', low, bevel=0.8); p.box(T(*((A + B) / 2 + out * 1), F + 92), (size[0] if size[0] > 3 else 2, size[1] if size[1] > 3 else 2, 5), 'Wood', low, bevel=0.6)
    # The window in the north, with the afternoon behind it, and curtains.
    p.place = put(20, D, 180, 40)
    for x in (-32, 32): p.box((x, 0, 0), (58, 1.0, 118), 'Glow', '#cfe6f7')
    for x in (-32, 32):
        for k in range(5): p.ball((x + (k - 2) * 13, -0.6, -58 + 10 * chance(k, x)), (14, 0.5, 16), 'Leaf', shade('#7fae6a', 0.9 + 0.2 * chance(k)), seg=12)
    for x in (-64, 0, 64): p.box((x, -1.5, 0), (7, 5, 126), 'Wood', '#fbf6ea', bevel=0.8)
    for z in (-62, 0, 62): p.box((0, -1.5, z), (135, 5, 7 if z else 4), 'Wood', '#fbf6ea', bevel=0.8)
    p.box((0, -7, -67), (146, 15, 4), 'Wood', '#fbf6ea', bevel=1)
    for s in (-1, 1):
        for k in range(6): p.cyl((s * (68 + k * 6.5), -9 - 2 * (k % 2), -10), 5.2, 170, 'Cloth', shade('#d98a4a', 0.95 + 0.1 * (k % 2)), seg=12)
    p.tube([(-112, -10, 78), (112, -10, 78)], 1.6, 'Metal', '#c9a24a', seg=10); p.place = Matrix.Identity(4)
    # Shelves full of toys and books in the west.
    p.place = put(-W + 17, 30, 90, F)
    for x in (-90, -30, 30, 90): p.box((x, 0, 90), (4, 32, 180), 'Wood', '#e2c08a', bevel=0.6)
    p.box((0, 15, 90), (184, 2, 180), 'Wood', '#c9a26a')
    for j in range(6):
        z = 3 + j * 35; p.box((0, 0, z), (184, 32, 4), 'Wood', '#e2c08a', bevel=0.6)
        if j == 5: break
        for i in range(3):
            x, end = -90 + i * 60 + 6, -30 + i * 60 - 4
            r = chance(i, j, 9)
            while x < end - 4:
                q = chance(i, j, x); c = pick(['#d8443a', '#3b76c4', '#f1c33c', '#5fa35a', '#e88a3c', '#8a5fb0', '#f3ead8', '#4fa7ad'], i, j, x)
                if r < 0.55: w = 3 + 3 * q; h = 20 + 9 * chance(x, j); p.box((x + w / 2, -4, z + 2 + h / 2), (w - 0.3, 20, h), 'Card', c, bevel=0.4, seg=1); x += w
                elif r < 0.8:
                    s = 14 + 6 * q
                    if q < 0.35: p.ball((x + s / 2, -4, z + 2 + s / 2), s / 2, 'Plain', c, seg=18)
                    else: p.box((x + s / 2, -4, z + 2 + s * 0.4), (s, s, s * 0.8), 'Card', c, bevel=0.8)
                    x += s + 4
                else:  # a bear
                    p.ball((x + 9, -4, z + 11), (7.5, 7, 9), 'Flock', '#b98350', seg=14); p.ball((x + 9, -5, z + 24), 6, 'Flock', '#b98350', seg=14)
                    for s in (-1, 1): p.ball((x + 9 + s * 5, -4, z + 29), 2.3, 'Flock', '#a06f42', seg=8); p.ball((x + 9 + s * 7, -10, z + 5), (3, 6, 3), 'Flock', '#a06f42', seg=8); p.ball((x + 9 + s * 2.3, -10.6, z + 25), 0.8, 'Plain', '#201c1a', seg=6)
                    x += 26
    p.place = Matrix.Identity(4)
    # A bed in the east, a rug, a door in the south, posters.
    p.place = put(W - 55, 60, 180, F)
    p.box((0, 0, 26), (96, 196, 12), 'Wood', '#a8764a', bevel=2); p.box((0, 0, 40), (90, 190, 18), 'Cloth', '#f4efe2', bevel=6); p.box((0, -26, 44), (98, 140, 17), 'Cloth', '#c9544a', bevel=6, cuts=2); p.box((0, 74, 54), (66, 32, 13), 'Cloth', '#ffffff', bevel=6, seg=3)
    for y, h in ((99, 78), (-99, 48)): p.box((0, y, h / 2), (100, 6, h), 'Wood', '#a8764a', bevel=2)
    p.place = Matrix.Identity(4)
    p.cyl(T(0, 0, F + 0.8), 118, 1.6, 'Cloth', '#c9a05c', seg=48); p.cyl(T(0, 0, F + 1.0), 104, 1.6, 'Cloth', '#3f6f8a', seg=48); p.cyl(T(0, 0, F + 1.2), 60, 1.6, 'Cloth', '#e9dcc0', seg=48)
    p.place = put(-90, -D, 0, F)
    p.box((0, 1, 100), (90, 5, 200), 'Wood', '#fbf6ea', bevel=1)
    for z in (50, 145): p.box((0, -2, z), (62, 2, 74), 'Wood', '#efe6d2', bevel=1.2)
    for x in (-50, 50): p.box((x, -1, 103), (10, 6, 206), 'Wood', '#efe6d2', bevel=1)
    p.box((0, -1, 207), (112, 7, 12), 'Wood', '#efe6d2', bevel=1); p.ball((36, -6, 96), 3.6, 'Metal', '#c9a24a', seg=14); p.place = Matrix.Identity(4)
    def poster(x, y, z, face, w, h, draw_):
        p.place = put(x, y, face, z); p.box((0, 0, 0), (w, 1, h), 'Card', '#fbf6ea', bevel=0.2); draw_(); p.place = Matrix.Identity(4)
    def rocket(): p.box((0, -0.6, 0), (64, 0.4, 92), 'Card', '#26305a'); p.ball((0, -0.9, 6), (9, 0.5, 27), 'Card', '#f3ead8', seg=16); p.ball((0, -1.2, 12), (4, 0.5, 4), 'Card', '#4fa7ad', seg=12); [p.ball((s * 10, -1, -14), (5, 0.4, 10), 'Card', '#d8443a', seg=10) for s in (-1, 1)]; p.ball((0, -1, -28), (6, 0.4, 13), 'Card', '#f1c33c', seg=10); [p.ball((chance(k, 1) * 56 - 28, -0.9, chance(k, 2) * 84 - 42), (1, 0.3, 1), 'Card', '#ffffff', seg=6) for k in range(16)]
    def dino(): p.box((0, -0.6, 0), (84, 0.4, 58), 'Card', '#f1c33c'); p.ball((4, -0.9, -4), (22, 0.5, 13), 'Card', '#5fa35a', seg=16); p.ball((-24, -1, 12), (9, 0.4, 7), 'Card', '#5fa35a', seg=12); p.tube([(-22, -1, 10), (-14, -1, 2)], 5, 'Card', '#5fa35a', flat=0.1); [p.box((x, -1, -18), (6, 0.4, 14), 'Card', '#4f8a4c') for x in (-6, 14)]; p.ball((-27, -1.4, 14), (1.2, 0.3, 1.2), 'Card', '#201c1a', seg=8)
    poster(120, -D + 1, 50, 0, 70, 98, rocket); poster(10, -D + 1, 60, 0, 90, 64, dino); poster(W - 1, -80, 60, 270, 70, 98, rocket); poster(-130, D - 1, 60, 180, 90, 64, dino)
    # A lamp on the ceiling.
    p.cyl(T(0, 40, H - 20), 0.6, 40, 'Metal', '#5a4a3a', seg=8); p.lathe([(34, 0), (30, 9), (18, 17), (4, 21), (4, 23)], 'Cloth', '#fff2d4', c=T(0, 40, H - 58), seg=32, caps=False); p.lathe([(33, 0.4), (29, 8.6), (17, 16), (0, 19)][::-1], 'Glow', '#ffe2b0', c=T(0, 40, H - 58), seg=32, caps=False); p.ball(T(0, 40, H - 52), 8, 'Glow', '#fff0d0', seg=16)
    p.bake(rays=16, reach=55, strong=0.8, floor=0.3)
    return p


if __name__ == '__main__':
    kit.clear()
    a = [table(), room()]
    print([(q.name, q.faces()) for q in a])
    look(a, 'room' + (sys.argv[1] if len(sys.argv) > 1 else ''), *{'': ((0, -60, 45), (0, 0, 10), 90), 'n': ((10, -20, 1), (-4, 40, 30), 85), 's': ((10, 20, 1), (0, -40, 25), 85)}[sys.argv[1] if len(sys.argv) > 1 else ''], (700, 450), 6, power=2.0, world=1.2)
