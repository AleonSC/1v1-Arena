"""The shaft: walls in pieces 8 m high that are set on top of each other, and the floor. The inside of a wall is flat up to the last
millimetre, since people run along it; whatever is to be seen of it lies behind that."""
from stuff import *

TALL = 8.0


def concrete(seed):
    return lambda v: mix(CONCRETE, CONCRETE_DARK, 0.30 + 0.38 * rough((v.x, v.y, v.z * 0.35), 2.6, seed) + 0.12 * rough(v, 0.5, seed + 1))


def panel(p, x0, x1, z0, z1, seed, holes=True):
    """Cast in one go, with the holes the shuttering was held by."""
    g = 0.035
    p.box(((x0 + x1) / 2, 0.15, (z0 + z1) / 2), (x1 - x0 - g, 0.30, z1 - z0 - g), 'Stone', concrete(seed), bevel=0.035, seg=1, cuts=1)
    if holes:
        for x in (x0 + 0.42, x1 - 0.42):
            for z in (z0 + 0.5, z1 - 0.5):
                p.lathe([(0.0, -0.004), (0.055, -0.004), (0.075, -0.001)], 'Stone', '#2c2e33', c=(x, 0, z), rot=(90, 0, 0), seg=10, caps=False)


def wall(kind):
    """16 m by 8 m. Its inside is at y = 0 and looks along -y; x from -8 to 8, z from 0 to 8."""
    p = Piece(f'Wall{kind}')
    p.part = f'Wall{kind}'
    p.box((0, 0.85, TALL / 2), (16.6, 0.3, TALL), 'Stone', '#34363b')  # behind it all
    slots = (-4.0, 4.0)
    w = 0.42
    edges = [-8.0] + [v for s in slots for v in (s - w, s + w)] + [8.0]
    for i in range(0, len(edges), 2):
        a, b = edges[i], edges[i + 1]
        n = max(1, round((b - a) / 3.7)) if kind != 1 else 1
        high = [0, 4, 8] if kind != 1 else [0, 1.6, 6.4, 8]
        for k in range(n):
            for z in range(len(high) - 1):
                panel(p, a + (b - a) * k / n, a + (b - a) * (k + 1) / n, high[z], high[z + 1], i * 7 + k * 3 + z + kind * 11, holes=high[z + 1] - high[z] > 3)
    for s in slots:
        # In each slot a lamp, pipes, and clamps that hold them.
        for x in (-w, w):
            p.box((s + x * 1.02, 0.34, TALL / 2), (0.05, 0.62, TALL), 'Metal', IRON, bevel=0.01, seg=1)
        p.box((s, 0.60, TALL / 2), (0.16, 0.06, TALL - 0.5), 'Glow', '#ffffff')
        p.box((s, 0.65, TALL / 2), (0.30, 0.06, TALL - 0.2), 'Metal', IRON, bevel=0.01, seg=1)
        p.tube([(s - 0.28, 0.55, 0), (s - 0.28, 0.55, TALL)], 0.075, 'Metal', '#7d4a30', seg=8, caps=False)
        p.tube([(s + 0.28, 0.57, 0), (s + 0.28, 0.57, TALL)], 0.055, 'Metal', STEEL, seg=8, caps=False)
        for z in (1.0, 3.0, 5.0, 7.0):
            p.box((s, 0.46, z), (0.80, 0.07, 0.12), 'Metal', YELLOW if kind == 0 else STEEL, bevel=0.012, seg=1)
    if kind == 2:
        # A grating in the middle, with darkness behind it.
        for i in range(9):
            p.box((-2.4 + i * 0.6, 0.02, 4.0), (0.10, 0.05, 1.7), 'Metal', IRON, bevel=0.01, seg=1)
    p.box((0, 0.10, TALL - 0.0), (16, 0.10, 0.10), 'Metal', IRON, bevel=0.01, seg=1)
    return p


def floor():
    """Sixty-four slabs, one under each column of blocks. Its top is at 0."""
    p = Piece('Floor')
    p.part = 'Floor'
    p.box((0, 0, -0.55), (16.6, 16.6, 0.5), 'Stone', '#26282c')
    for i in range(8):
        for k in range(8):
            x, y = -7 + i * 2, -7 + k * 2
            seed = i * 8 + k
            tone = 0.0 if (i + k) % 2 else 0.18
            p.box((x, y, -0.15), (1.95, 1.95, 0.30), 'Stone', lambda v, s=seed, t=tone: mix('#7e8086', CONCRETE_DARK, 0.25 + t + 0.35 * rough(v, 1.4, 9) + 0.1 * rough(v, 0.3, s)), bevel=0.03, seg=1, cuts=1)
    for i in range(9):
        for k in range(9):
            if (i + k) % 2 == 0:
                p.lathe([(0.115, 0.0), (0.10, 0.006), (0.0, 0.006)], 'Metal', '#b98d3a', c=(-8 + i * 2, -8 + k * 2, 0), seg=10, caps=False)
    return p


def sign():
    """What a number on the wall is made of: the dark board behind it, and one bar of a digit, lying down, 1 m long."""
    board = Piece('Board')
    board.part = 'Board'
    board.box((0, 0.03, 0), (6.4, 0.06, 5.0), 'Metal', '#17191d', bevel=0.02, seg=1)
    for x in (-3.1, 3.1):
        for z in (-2.4, 2.4):
            board.lathe([(0.07, 0.0), (0.06, 0.018), (0.0, 0.02)], 'Metal', STEEL, c=(x, 0, z), rot=(90, 0, 0), seg=6, caps=False)
    bar = Piece('Bar')
    bar.part = 'Bar'
    a, b = 0.5, 0.13
    v = [(-a, 0), (-a + b, -b), (a - b, -b), (a, 0), (a - b, b), (-a + b, b)]
    bar.mesh([(x, -0.03, z) for x, z in v] + [(x, 0.0, z) for x, z in v], [tuple(range(6))] + [(i, i + 6, (i + 1) % 6 + 6, (i + 1) % 6) for i in range(6)], 'Glow', '#ffffff')
    return [board, bar]


def everything():
    walls = [wall(i) for i in range(3)]
    for w in walls:
        w.bake(rays=22, reach=0.8, strong=0.95)
    return walls + [floor().bake(rays=22, reach=0.2, strong=0.8)] + sign()


def look(*_):
    all_ = everything()
    obs = []
    for m in all_:
        print(m.name, m.faces(), 'triangles')
    for i, m in enumerate(all_[:3]):
        root, made = m.objects(show=True)
        root.location = (0, 8, i * 8)
        obs += made
    root, made = all_[3].objects(show=True); obs += made
    root, made = all_[4].objects(show=True); root.location = (0, 7.9, 13); obs += made
    bpy.context.view_layer.update()
    kit.picture(os.path.join(WORK, 'shaft.png'), obs, size=(900, 1100), view=(0.35, -1, 0.35), samples=10, far=38, lens=50, world=0.9)


if __name__ == '__main__':
    kit.clear()
    look()
