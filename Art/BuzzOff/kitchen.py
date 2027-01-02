"""The kitchen: the cupboard under the sink, the worktop, the table with the gingerbread house, and the way up into the duct."""
from base import *
from stored import stored
from living import boards, crossing, ragged, torn, candy, striped, WHITE, GRILLE, grille
from wall import OUT_

X0, X1, D, H = 54.0, 90.0, 40.0, 25.0
FRONT, TOP = 33.6, 9.0             # of the worktop along the north wall
EAST = 84.2                        # the front of the one along the east wall
DOOR = crossing(1, FRONT, start('Cupboard') + 6, start('Climb') + 3)
VENT = (58.9, 61.9, 17.5, 22.0)
TILE, UNIT = '#dfe6e0', '#8fa89c'


def Kitchen(m):
    m.part = 'Kitchen'; r = np.random.default_rng(91)
    # The floor: big tiles, two colours.
    for i in range(12):
        for j in range(14):
            x, y = X0 + 1.5 + i * 3, -1 + 1.5 + j * 3 - 0.5
            if y > D: continue
            m.toy('box', (x, y, -0.06), (2.95, 2.95, 0.12), 'Toy', '#b8b2a4' if (i + j) % 2 else '#4f5a5a', bevel=0.03, seg=1, fin=finish(0.62))
    m.box(((X0 + X1) / 2, D / 2, -0.14), (X1 - X0, D, 0.08), 'Plaster', '#7a766c')
    # Walls. West is the back of the one with the mouse in it.
    wall = dict(mat='Paper', col='#d9c9a0')
    m.panel(0, D, 0, H, X0 - 0.2, 0.4, holes=[(OUT_.y - 2.0, OUT_.y + 2.0, OUT_.z - 2.0, OUT_.z + 2.0)], axis='x', **wall)
    torn(m, OUT_.z - 2.0, OUT_.z + 2.0, OUT_.y - 2.0, OUT_.y + 2.0, X0 - 0.2, 0.4, ragged(OUT_.y, OUT_.z, 1.42, 17), 'Plaster', '#c9c2b2')
    m.panel(X0, X1, 0, H, -0.2, 0.4, holes=[(70, 79, 0, 20)], **wall); m.panel(X0, X1, 0, H, D + 0.2, 0.4, holes=[(56, 64.4, 13, 22)], **wall); m.panel(0, D, 0, H, X1 + 0.2, 0.4, axis='x', **wall)
    m.panel(X0, X1, 0, D, H + 0.3, 0.6, 'Plaster', '#e6e0d4', [VENT], 'z')
    v = VENT  # its grille hangs down on one hinge
    for a, b, c, d in ((v[0] - 0.35, v[1] + 0.35, v[2] - 0.35, v[2]), (v[0] - 0.35, v[1] + 0.35, v[3], v[3] + 0.35), (v[0] - 0.35, v[0], v[2], v[3]), (v[1], v[1] + 0.35, v[2], v[3])): m.box(((a + b) / 2, (c + d) / 2, H - 0.06), (b - a, d - c, 0.14), 'Sheet', '#c4c8cc', bevel=0.03, seg=1)
    with m.inside(at((v[0] - 0.15, (v[2] + v[3]) / 2, H - 0.05), (0, 100, 0))): grille(m, v[1] - v[0], v[3] - v[2])
    from living import window, night
    window(m, 56, 64.4, 13, 22); night(m, 54, 90, 8)
    tiles(m, r); units(m, r); worktop(m, r); table(m, r)
    m.toy('box', (74.5, 0.1, 10), (9, 0.3, 20), 'Toy', '#6f8a7e', bevel=0.05, fin=SATIN); [m.toy('box', (74.5 + s * 2.1, 0.32, z), (3.3, 0.16, h), 'Toy', '#7f9a8e', bevel=0.07, seg=1, fin=SATIN) for s in (-1, 1) for z, h in ((5.2, 7.6), (14.4, 8.6))]; m.toy('ball', (78.2, 0.7, 9.6), 0.36, 'Toy', BRASS, seg=16, fin=GOLD)
    for x in (69.7, 79.3): m.toy('box', (x, 0.2, 10.2), (0.9, 0.5, 20.8), 'Toy', WHITE, bevel=0.08, fin=SATIN)
    m.toy('box', (74.5, 0.2, 20.5), (10.4, 0.5, 0.9), 'Toy', WHITE, bevel=0.08, fin=SATIN)
    j = lambda n, p, deg=0, size=1: m.join(stored(n), at(p, (0, 0, deg), size))
    j('Fridge', (58.8, 4.4, 0), 180); [m.toy('box', (58.8 + a, 8.62, z), (0.5, 0.06, 0.4), 'Toy', c, rot=(0, q, 0), fin=PLASTIC) for a, z, c, q in ((-1.9, 15.2, '#c8352c', 10), (0.4, 14.2, '#e8b62a', -8), (1.6, 16.4, '#1f5fa8', 5))]
    m.label((57.4, 8.64, 14.2), (1.6, 2.1), 'calendar', rot=(0, -4, 180)); m.label((59.9, 8.64, 15.4), (1.5, 1.2), 'art1', rot=(0, 6, 180)); m.label((58.9, 8.64, 12.4), (1.3, 1.7), 'recipe', rot=(0, 3, 180))
    j('Broom', (67.0, 1.4, 0), 180); m.lamp((75, 22, 22.5), 420, 2.0, '#ffe0b0')
    m.join(stored('Bell'), at((88.6, 6.0, 0), (0, 0, 60), 1.0)) if False else None
    string(m, [(56, 39.3, 23.0), (60, 39.3, 23.2), (64.4, 39.3, 23.0), (72, 39.4, 23.6), (80, 39.4, 23.6), (89.5, 39.4, 23.6)], 1.0, 0.07, sag=0.8); string(m, [(89.6, 39, 23.6), (89.6, 28, 23.6), (89.6, 16, 23.6), (89.6, 2, 23.6)], 1.0, 0.07, sag=0.8, start=2)


def tiles(m, r):
    """Behind the worktop, up to the shelves."""
    for x in np.arange(X0 + 0.75, X1, 1.5):
        for z in np.arange(TOP + 0.55, 13.0 if x < 66 else 15.2, 1.5): m.toy('box', (x, D - 0.06, z + 0.2), (1.44, 0.14, 1.44), 'Toy', shade(TILE, r.uniform(0.93, 1.04)) if r.random() > 0.07 else '#5f8f9a', bevel=0.04, seg=1, fin=CHINA)
    for y in np.arange(14.5, D, 1.5):
        for z in np.arange(TOP + 0.55, 15.2, 1.5): m.toy('box', (X1 - 0.06, y, z + 0.2), (0.14, 1.44, 1.44), 'Toy', shade(TILE, r.uniform(0.93, 1.04)) if r.random() > 0.07 else '#5f8f9a', bevel=0.04, seg=1, fin=CHINA)


def front(m, a, b, z0, z1, y, axis='y', knob=1, col=UNIT, open_=0):
    """A cupboard door with a raised panel, in the plane of its front."""
    w, h = b - a, z1 - z0
    M = at((a, y, 0)) if axis == 'y' else at((y, b, 0), (0, 0, -90))
    with m.inside(M @ (turn(z=open_) if open_ else Matrix.Identity(4))):
        m.box((w / 2, 0, z0 + h / 2), (w - 0.06, 0.24, h - 0.06), 'Toy', col, bevel=0.04, seg=1, alpha=SATIN)
        for x, z, p, q in ((0.35, h / 2, 0.55, h - 0.1), (w - 0.35, h / 2, 0.55, h - 0.1), (w / 2, 0.35, w - 1.1, 0.55), (w / 2, h - 0.35, w - 1.1, 0.55)): m.box((x, -0.16, z0 + z), (p, 0.10, q), 'Toy', shade(col, 1.08), bevel=0.03, seg=1, alpha=SATIN)
        x = w - 0.4 if knob > 0 else 0.4; m.toy('lathe', [(0.09, 0), (0.07, 0.15), (0.2, 0.26), (0.18, 0.38), (0, 0.42)], 'Toy', BRASS, c=(x, -0.2, z0 + (h * 0.62 if h > 3 else h / 2)), rot=(90, 0, 0), seg=16, fin=GOLD)


def units(m, r):
    # North: sink cupboard x 54-66, drawers, the rest. East: from y 14.6 up.
    m.box((60, FRONT + 0.3, 0.45), (12, 0.2, 0.9), 'Grain', shade(UNIT, 0.5)); m.box((78, FRONT + 0.5, 0.45), (24, 0.2, 0.9), 'Grain', shade(UNIT, 0.5)); m.box((EAST + 0.5, 24.2, 0.45), (0.2, 19.2, 0.9), 'Grain', shade(UNIT, 0.5))
    m.box((75.1, 36.9, 4.7), (18.2, 6.2, 7.6), 'Grain', shade(UNIT, 0.8)); m.box((87.3, 24.2, 4.7), (5.5, 19.2, 7.6), 'Grain', shade(UNIT, 0.8))
    for i in range(3): front(m, 66.3, 70.2, 1.0 + i * 2.5, 3.4 + i * 2.5, FRONT)
    for i in range(3): front(m, 70.2 + i * 4.6, 74.8 + i * 4.6, 1.0, 8.4, FRONT, knob=1 if i % 2 else -1)
    for i in range(4): front(m, 14.8 + i * 4.7, 19.5 + i * 4.7, 1.0, 8.4, EAST, 'x', knob=1 if i % 2 else -1)
    m.box((86.9, 14.5, 4.5), (5.8, 0.25, 9), 'Grain', UNIT, bevel=0.03, seg=1)
    # The worktop, and shelves over it.
    bev = dict(bevel=0.10, seg=2)
    m.box((60.4 - 5.1, 36.7, TOP - 0.25), (2.8, 6.9, 0.5), 'Stone', '#5f6468', **bev); m.box((79.0 - 0.7, 36.7, TOP - 0.25), (23.6, 6.9, 0.5), 'Stone', '#5f6468', **bev); m.box((61.6, 34.0, TOP - 0.25), (9.9, 1.5, 0.5), 'Stone', '#5f6468', **bev); m.box((61.6, 39.4, TOP - 0.25), (9.9, 1.4, 0.5), 'Stone', '#5f6468', **bev)
    m.box((87.0, 23.9, TOP - 0.25), (6.1, 19.0, 0.5), 'Stone', '#5f6468', **bev)
    for x0, x1, z in ((67, 88, 16.6),):
        m.box(((x0 + x1) / 2, 38.6, z), (x1 - x0, 2.7, 0.35), 'Grain', '#8a5a34', bevel=0.05); m.box(((x0 + x1) / 2, 38.6, z + 4.4), (x1 - x0, 2.7, 0.35), 'Grain', '#8a5a34', bevel=0.05)
        for x in np.linspace(x0 + 1, x1 - 1, 4): m.toy('tube', [(x, 39.8, z - 1.4), (x, 39.7, z - 0.3), (x, 37.6, z - 0.2)], 0.09, 'Toy', '#1c1c1f', seg=6, fin=IRON)
        x = x0 + 0.9
        while x < x1 - 1:
            w = r.uniform(0.5, 0.9); k = int(r.integers(5)); c = ['#d9c9a0', '#8f3a2c', '#3f6f7a', '#e6e0d4', '#5a7a4a'][k]
            m.toy('lathe', [(w * 0.86, 0), (w, 0.1), (w, 1.5 + k * 0.15), (w * 0.8, 1.75 + k * 0.15), (w * 0.8, 1.85 + k * 0.15)], 'Toy', c, c=(x + w, 38.6, z + 0.18), seg=22, fin=CHINA); m.toy('cyl', (x + w, 38.6, z + 2.1 + k * 0.15), w * 0.86, 0.2, 'Toy', '#a87a48', seg=20, bevel=0.04, fin=SATIN); x += 2 * w + r.uniform(0.15, 0.6)
        x = x0 + 0.6
        for i in range(9): m.toy('cyl', (x + 1, 38.7, z + 4.72 + 0.0), 0.95, 0.12, 'Toy', '#efe9dc', seg=26, bevel=0.03, fin=CHINA) if i % 3 == 0 else m.toy('lathe', [(0.35, 0), (0.7, 0.35), (0.85, 0.9), (0.78, 0.9), (0.6, 0.4), (0, 0.15)], 'Toy', ['#5f8f9a', '#e6e0d4'][i % 2], c=(x + 1, 38.6, z + 4.6), seg=24, fin=CHINA); x += 2.2
    # Hooks under the shelf: mugs in a row, well over the drones.
    for i in range(8): mug(m, (69 + i * 2.35, 37.9, 14.4), ['#c8352c', '#e6e0d4', '#1f5a34', '#3f6f9a'][i % 4], 30 + i * 9, 0.85)


def mug(m, c, col, deg=0, size=1.0, full=None, words=None):
    with m.inside(at(c, (0, 0, deg), size)):
        m.toy('lathe', [(0.40, 0), (0.46, 0.05), (0.46, 0.98), (0.41, 0.98), (0.40, 0.1), (0, 0.08)], 'Toy', col, seg=26, fin=CHINA)
        m.toy('tube', [(0.44, 0, 0.78), (0.68, 0, 0.82), (0.78, 0, 0.55), (0.66, 0, 0.26), (0.44, 0, 0.22)], 0.065, 'Toy', col, seg=8, smooth_path=4, fin=CHINA)
        if full: m.toy('cyl', (0, 0, 0.84), 0.41, 0.02, 'Toy', full, seg=20, fin=CHINA)


def Cupboard(m):
    """Under the sink: pipes, bottles, and one door left open."""
    m.part = 'Cupboard'; r = np.random.default_rng(95); x0, x1, y1 = 54.05, 66.0, 39.8; inside = '#b9a888'
    m.box(((x0 + x1) / 2, (FRONT + y1) / 2 + 0.1, 0.95), (x1 - x0, y1 - FRONT, 0.2), 'Grain', inside); m.box(((x0 + x1) / 2, y1 - 0.05, 4.7), (x1 - x0, 0.2, 7.5), 'Grain', shade(inside, 0.9)); m.box((x1, (FRONT + y1) / 2, 4.7), (0.24, y1 - FRONT, 7.6), 'Grain', inside)
    front(m, 54.1, 59.9, 1.0, 8.4, FRONT, knob=1); m.box((60.05, FRONT + 0.1, 4.7), (0.4, 0.4, 7.5), 'Grain', UNIT); front(m, 60.3, 65.9, 1.0, 8.4, FRONT, knob=1, open_=0) if False else None
    with m.inside(at((65.9, FRONT - 0.36, 0), (0, 0, 0))):  # this one stands open
        with m.inside(at((0, 0, 0), (0, 0, 168)) @ at((-5.6, 0, 0))): front(m, 0, 5.6, 1.0, 8.4, 0.0, knob=-1)
    # The bowl from below, and its bent pipe: over it, under it, or round it.
    m.toy('lathe', [(0.5, 0), (2.0, 0.12), (2.5, 0.6), (2.65, 2.1), (2.9, 2.2)], 'Toy', '#d8dcdf', c=(60.4, 36.9, 6.65), size=(1.25, 0.86, 1), seg=32, fin=STEEL, caps=False)
    trap = [(60.4, 38.1, 6.8), (60.4, 38.1, 4.6), (60.4, 38.1, 3.0), (60.75, 38.2, 2.35), (61.3, 38.3, 2.35), (61.6, 38.4, 3.0), (61.6, 38.4, 3.7), (61.6, 38.9, 4.2), (61.6, 39.8, 4.2)]
    g = min(near(Vector(a).lerp(Vector(b), t), 0.36) for a, b in zip(trap, trap[1:]) for t in np.linspace(0, 1, 12))
    if g < 0.5: print('trap in the way', round(g, 2))
    m.toy('tube', trap, 0.36, 'Toy', '#d4d8d2', seg=16, smooth_path=4, fin=PLASTIC); [m.toy('cyl', p, 0.5, 0.36, 'Toy', '#c2c6c0', seg=10, bevel=0.05, fin=PLASTIC) for p in ((60.4, 38.1, 5.9), (60.4, 38.1, 3.3), (61.6, 38.4, 3.4))]
    for x, c in ((58.6, '#c8352c'), (59.2, '#3a6ab0')): m.toy('tube', [(x, 39.5, 1.1), (x, 39.4, 3.6), (x, 39.0, 5.6), (x + 0.5, 38.6, 7.6)], 0.10, 'Toy', SILVER, seg=8, smooth_path=4, fin=STEEL); m.toy('box', (x, 39.3, 2.9), (0.34, 0.12, 0.5), 'Toy', c, bevel=0.03, fin=PLASTIC)
    m.toy('cyl', (60.4, 38.1, 1.3), 0.9, 0.55, 'Toy', '#3f7fb0', seg=26, r2=1.05, fin=PLASTIC); m.toy('cyl', (60.4, 38.1, 1.56), 0.94, 0.03, 'Toy', '#bcd4dc', seg=24, fin=CHINA)  # a bowl under the drip
    # Bottles to weave between.
    for i, (x, y, k, col, w) in enumerate(((55.6, 38.6, 1.25, '#3f8f5a', 'soap'), (57.4, 38.9, 1.35, '#e0e4e6', 'bleach'), (56.6, 33.6 + 1.0, 1.0, '#c98a2a', 'polish'), (58.9, 34.7, 1.15, '#3a6ab0', 'soap'), (63.4, 38.9, 1.2, '#d8604a', 'polish'), (55.0, 36.9, 0.9, '#8a4a9a', 'soap'))):
        g = near((x, y, 1.05 + 1.6 * k), 0.55 * k)
        if g < 0.45: print('bottle in the way', x, y, round(g, 2)); continue
        bottle(m, (x, y, 1.05), k, col, w, i)
    j = lambda n, p, deg=0, size=1: m.join(stored(n), at(p, (0, 0, deg), size))
    j('Toolbox', (64.4, 38.3, 1.05), 180, 0.9)
    for i, (x, y, a) in enumerate(((58.0, 36.0, 20), (62.6, 35.2, 60))): m.toy('box', (x, y, 1.05 + 0.2), (1.1, 0.7, 0.42), 'Toy', ['#e8d84a', '#5fb0c0'][i], bevel=0.08, rot=(0, 0, a), fin=MATT); m.toy('box', (x, y, 1.05 + 0.45), (1.1, 0.7, 0.1), 'Toy', '#2f7a4a', bevel=0.04, rot=(0, 0, a), fin=MATT)
    with m.inside(at((57.0, 36.4, 1.05), (0, 0, 30))): m.box((0, 0, 0.04), (1.0, 2.0, 0.08), 'Rough', '#c9a26a'); m.toy('tube', [(-0.4, 0.2, 0.12), (-0.4, 0.9, 0.12), (0.4, 0.9, 0.12), (0.4, 0.2, 0.12)], 0.03, 'Toy', SILVER, seg=6, fin=STEEL); m.toy('slab', [(0, 0), (0.42, 0), (0.2, 0.36)], 0.28, 'Toy', '#e8b83a', at((-0.2, -0.6, 0.1)), fin=SATIN); [m.toy('ring', (0, 0.2, 0.12), 0.1, 0.03, 'Toy', SILVER, rot=(0, 90, 0), seg=10, fin=STEEL)]
    m.toy('tube', [(62.0, 39.55, 8.0), (62.0, 39.5, 7.2)], 0.05, 'Toy', '#222222', seg=5, fin=RUBBER); m.toy('box', (62.0, 39.6, 7.0), (1.5, 0.24, 0.24), 'Toy', '#e8e4da', bevel=0.05, fin=PLASTIC); m.box((62.0, 39.46, 6.98), (1.3, 0.06, 0.14), 'Glow', '#ffe8b8', alpha=0)
    m.lamp((62.0, 38.9, 6.6), 26, 0.3, '#ffe0a8'); m.lamp((56.2, 37.6, 5.4), 12, 0.3, '#ffcf90')
    m.label((60.05 - 3.0, y1 - 0.17, 5.6), (1.4, 1.1), 'warning', rot=(0, 5, 0))


def bottle(m, c, k, col, words, i):
    with m.inside(at(c, (0, 0, (i * 47) % 40 - 20), k)):
        m.toy('lathe', [(0.46, 0), (0.52, 0.08), (0.52, 1.55), (0.40, 1.95), (0.18, 2.2), (0.16, 2.45)], 'Toy', col, seg=24, fin=PLASTIC); m.label((0, -0.525, 0.85), (1.0, 1.05), words, bend=0.527)
        if i % 2: m.toy('cyl', (0, 0, 2.6), 0.22, 0.32, 'Toy', '#c8352c', seg=16, bevel=0.03, fin=PLASTIC)
        else: m.toy('cyl', (0, 0, 2.58), 0.2, 0.28, 'Toy', '#f0f0ea', seg=14, fin=PLASTIC); m.toy('box', (0, -0.2, 2.86), (0.3, 0.8, 0.3), 'Toy', '#f0f0ea', bevel=0.06, fin=PLASTIC); m.toy('tube', [(0, -0.28, 2.72), (0, -0.36, 2.45), (0, -0.28, 2.3)], 0.045, 'Toy', '#c8352c', seg=6, fin=PLASTIC)


def worktop(m, r):
    j = lambda n, p, deg=0, size=1: m.join(stored(n), at(p, (0, 0, deg), size))
    def put(name, p, w):  # says so when something stands in the way
        g = near(p, w)
        if g < 0.45: print(name, 'in the way', p, round(g, 2))
    m.part = 'Kitchen'
    # The sink, taps, a draining rack
    m.toy('lathe', [(0, 0.2), (0.5, 0.2), (1.9, 0.3), (2.35, 0.75), (2.5, 2.25), (2.95, 2.36), (2.9, 2.30), (2.95, 2.28)], 'Toy', '#d8dcdf', c=(60.4, 36.9, 6.75), size=(1.38, 0.72, 1), seg=36, fin=STEEL)
    m.box((56.9, 36.7, TOP - 0.25), (0.9, 4.2, 0.5), 'Stone', '#5f6468'); m.box((65.4, 36.7, TOP - 0.25), (2.4, 4.2, 0.5), 'Stone', '#5f6468')
    m.toy('cyl', (60.4, 39.3, TOP + 0.4), 0.3, 0.9, 'Toy', SILVER, seg=18, bevel=0.05, fin=STEEL); m.toy('tube', [(60.4, 39.3, TOP + 0.7), (60.4, 39.3, TOP + 3.0), (60.4, 38.8, TOP + 3.7), (60.4, 37.9, TOP + 3.6), (60.4, 37.5, TOP + 2.9)], 0.17, 'Toy', SILVER, seg=12, smooth_path=5, fin=STEEL)
    for s in (-1, 1): m.toy('cyl', (60.4 + s * 1.1, 39.3, TOP + 0.35), 0.18, 0.7, 'Toy', SILVER, seg=14, fin=STEEL); m.toy('box', (60.4 + s * 1.1, 39.3, TOP + 0.8), (0.9, 0.2, 0.2), 'Toy', SILVER, bevel=0.06, rot=(0, 0, 30 * s), fin=STEEL)
    for i in range(5): m.toy('cyl', (66.6 + i * 0.5, 37.4, TOP + 1.25), 1.15, 0.10, 'Toy', ['#efe9dc', '#5f8f9a'][i % 2], rot=(0, 82, 0), seg=30, bevel=0.03, fin=CHINA)
    for y in (36.4, 38.4): m.toy('tube', [(66.0, y, TOP + 0.1), (69.2, y, TOP + 0.1)], 0.05, 'Toy', SILVER, seg=6, fin=STEEL)
    # Along the north wall: a tea set, tins, the toaster, the kettle.
    j('TeaSet', (72.6, 37.4, TOP), 200, 0.72); 
    mug(m, (75.0, 34.6, TOP), '#c8352c', 200, full='#4a2a16'); mug(m, (76.0, 38.6, TOP), '#1f5a34', 40, full='#6a3a1c'); put('mug', (75.0, 34.6, TOP + 1), 0.5)
    for (x, y, h, q, w, c) in ((76.8, 38.7, 2.4, 0.85, 'flour', '#efe6d2'), (78.4, 38.9, 1.9, 0.7, 'tea', '#3f6f5a'), (86.2, 38.6, 2.2, 0.75, 'coffee', '#5a2f1c'), (87.9, 38.3, 1.7, 0.75, 'honey', '#d99a2a'), (88.8, 36.2, 1.6, 0.68, 'jam', '#a81e22')):
        put(w, (x, y, TOP + h), q); m.toy('lathe', [(q * 0.94, 0), (q, 0.06), (q, h - 0.1), (q * 0.9, h)], 'Toy', c, c=(x, y, TOP), seg=26, fin=PLASTIC); m.toy('cyl', (x, y, TOP + h + 0.12), q * 0.95, 0.26, 'Toy', BRASS if w in ('honey', 'jam') else shade(c, 0.7), seg=26, bevel=0.05, fin=GOLD if w in ('honey', 'jam') else PLASTIC); m.label((x, y - q - 0.006, TOP + h * 0.48), (q * 1.7, h * 0.7), w, bend=q + 0.006)
    toaster(m)
    # The corner: a kettle. Then the bread, the coffee machine over the way, fruit, and the biscuits for Father Christmas.
    j('Bread', (88.4, 32.6, TOP), 250, 0.72); espresso(m); j('FruitBowl', (88.55, 19.0 - 0.4, TOP), 0, 0.55); j('Doughnuts', (85.0, 29.6, TOP), 20, 0.5) if near((85.0, 29.6, TOP + 0.8), 1.0) > 0.5 else print('doughnuts in the way')
    m.toy('lathe', [(0.5, 0), (1.05, 0.1), (1.15, 0.2), (1.02, 0.14), (0, 0.10)], 'Toy', '#efe9dc', c=(85.4, 20.6, TOP), seg=30, fin=CHINA)
    for i in range(4): m.cyl((85.4 + math.cos(i * 1.6) * 0.45, 20.6 + math.sin(i * 1.6) * 0.45, TOP + 0.22 + 0.04 * i), 0.42, 0.12, 'Ginger', '#c98a4a', seg=18, bevel=0.03, rot=(0, 6 * i, 0)); [m.toy('ball', (85.4 + math.cos(i * 1.6) * 0.45 + r.uniform(-0.25, 0.25), 20.6 + math.sin(i * 1.6) * 0.45 + r.uniform(-0.25, 0.25), TOP + 0.29 + 0.04 * i), 0.05, 'Toy', '#2f1a10', seg=6, fin=SATIN) for _ in range(5)]
    with m.inside(at((89.0, 21.4, TOP + 1.0), (0, 0, 90))): m.toy('box', (0, 0, 0), (1.5, 0.04, 2.0), 'Toy', '#efe6d2', rot=(-10, 0, 0), fin=MATT); m.label((0, -0.03, 0), (1.45, 1.95), 'santa', rot=(-10, 0, 180) if False else (-10, 0, 0))
    m.toy('lathe', [(0.42, 0), (0.46, 0.06), (0.5, 1.5), (0.45, 1.5), (0.42, 0.12), (0, 0.1)], 'Glass', '#e6f0f2', c=(89.0, 23.0 - 0.3, TOP), seg=22) if False else None
    j('Wine', (89.0, 16.2, TOP), 0, 0.62)
    m.lamp((78.5, 38.3, 15.6), 60, 0.5, '#ffd79a'); m.lamp((87.2, 21.0, 15.6), 60, 0.5, '#ffd79a'); m.lamp((87.2, 33.0, 15.6), 40, 0.5, '#ffd79a')
    m.toy('box', (77.5, 38.4, 16.36), (18, 0.24, 0.1), 'Toy', SILVER, fin=STEEL); m.box((77.5, 38.4, 16.29), (17.6, 0.16, 0.05), 'Glow', '#ffe2ae', alpha=0)
    m.box((88.6, 24.5, 16.7), (2.7, 17.5, 0.35), 'Grain', '#8a5a34', bevel=0.05); m.box((88.4, 24.5, 16.49), (0.16, 16.6, 0.05), 'Glow', '#ffe2ae', alpha=0)
    for i in range(7): c = (88.7, 17.4 + i * 2.35, 16.9); m.toy('lathe', [(0.5, 0), (0.85, 0.5), (0.95, 1.3), (0.86, 1.3), (0.75, 0.55), (0, 0.2)], 'Toy', ['#c8352c', '#efe9dc', '#5f8f9a'][i % 3], c=c, seg=24, fin=CHINA)


def toaster(m):
    """Its slots are level with Things.Toaster. The toast itself moves."""
    x, y, z = 81.0, 36.3, 10.70; red = '#b8241f'
    with m.inside(at((x, y, 0))):
        for s in (-1, 1): m.toy('box', (0, s * 0.80, (TOP + z) / 2 + 0.04), (2.5, 0.52, z - TOP - 0.1), 'Toy', red, bevel=0.2, seg=4, fin=CHINA)
        m.toy('box', (0, 0, (TOP + z) / 2), (2.4, 0.24, z - TOP - 0.12), 'Toy', SILVER, bevel=0.03, fin=STEEL)
        for s in (-1, 1): m.toy('box', (s * 0.98, 0, (TOP + z) / 2 + 0.02), (0.62, 1.4, z - TOP - 0.1), 'Toy', red, bevel=0.2, seg=4, fin=CHINA); m.box((0, s * 0.31, TOP + 0.6), (1.4, 0.32, 0.05), 'Glow', '#ff5a1c', alpha=0.25)
        m.toy('box', (0, 0, TOP + 0.1), (2.7, 1.9, 0.18), 'Toy', '#1c1c1f', bevel=0.06, fin=PLASTIC); m.toy('box', (1.34, 0, TOP + 1.1), (0.14, 0.16, 0.8), 'Toy', '#1c1c1f', fin=PLASTIC); m.toy('box', (1.48, 0, TOP + 1.3), (0.32, 0.5, 0.18), 'Toy', '#1c1c1f', bevel=0.05, fin=PLASTIC)
        m.toy('cyl', (0.7, -1.09, TOP + 0.55), 0.2, 0.1, 'Toy', SILVER, rot=(90, 0, 0), seg=18, fin=STEEL); m.lamp((0, 0, TOP + 1.9), 4, 0.2, '#ff7a30')


def espresso(m):
    """The coffee machine: they fly between its spouts and its tray, under Things.Spout."""
    x, y, z = 87.2, 24.6, 11.85; body = '#8f2320'
    with m.inside(at((x, y, 0))):
        m.toy('box', (1.95, 0, TOP + 2.6), (1.4, 4.2, 5.0), 'Toy', body, bevel=0.2, seg=3, fin=CHINA); m.toy('box', (0.45, 0, TOP + 4.55), (3.6, 4.2, 1.2), 'Toy', body, bevel=0.22, seg=3, fin=CHINA)
        m.toy('box', (1.22, 0, TOP + 2.3), (0.06, 3.6, 3.2), 'Toy', SILVER, fin=STEEL); m.toy('box', (0.1, 0, TOP + 0.12), (3.0, 3.8, 0.22), 'Toy', '#2a2a2e', bevel=0.05, fin=IRON); [m.toy('box', (0.1, -1.7 + i * 0.38, TOP + 0.25), (2.7, 0.10, 0.05), 'Toy', SILVER, fin=STEEL) for i in range(10)]
        for s in (0.0,): m.toy('cyl', (0, s, z + 1.25), 0.72, 0.9, 'Toy', SILVER, seg=28, bevel=0.06, fin=STEEL); m.toy('cyl', (0, s, z + 0.66), 0.64, 0.36, 'Toy', '#c2a05a', seg=28, bevel=0.05, fin=GOLD); m.toy('tube', [(-0.5, s, z + 0.66), (-1.4, s, z + 0.60), (-2.4, s, z + 0.45)], 0.17, 'Toy', '#1c1614', seg=12, fin=PLASTIC); m.toy('tube', [(0, s, z + 0.5), (0, s, z + 0.2), (0, s, z - 0.02)], [0.18, 0.13, 0.09], 'Toy', SILVER, seg=10, fin=STEEL)
        m.toy('cyl', (-1.36, 1.0, TOP + 4.6), 0.42, 0.10, 'Toy', '#f4f1ea', rot=(0, 90, 0), seg=24, fin=PLASTIC); m.toy('box', (-1.43, 1.0, TOP + 4.7), (0.03, 0.05, 0.34), 'Toy', RED, rot=(30, 0, 0), fin=PLASTIC); m.ball((-1.36, -0.2, TOP + 4.6), 0.10, 'Glow', '#ff5a2a', seg=8, alpha=0); m.ball((-1.36, -0.6, TOP + 4.6), 0.10, 'Glow', '#6fe07a', seg=8, alpha=0); m.toy('ring', (-1.36, 1.0, TOP + 4.6), 0.42, 0.05, 'Toy', BRASS, rot=(0, 90, 0), seg=24, fin=GOLD)
        m.toy('tube', [(0.4, -1.8, TOP + 4.0), (0.2, -1.95, TOP + 3.2), (0.6, -1.95, TOP + 1.8)], 0.07, 'Toy', SILVER, seg=8, smooth_path=4, fin=STEEL)
        for i in range(4): mug(m, (0.6 - (i % 2) * 1.2, -1.2 + (i // 2) * 1.3, TOP + 5.16), ['#efe9dc', '#2f6f7a'][i % 2], i * 70, 0.6)


# ---------------------------------------------------------------- the table, and the gingerbread house on it

TABLE = (65.2, 84.0 - 0.6, 4.6, 14.4, 7.5)


def table(m, r):
    x0, x1, y0, y1, z = TABLE; j = lambda n, p, deg=0, size=1: m.join(stored(n), at(p, (0, 0, deg), size)); xc, yc = (x0 + x1) / 2, (y0 + y1) / 2
    boards(m, x0, x1, y0, y1, 1.65, 40, '#a8703c', 92, z=z)
    m.box((xc, yc, z - 0.45), (x1 - x0 - 0.5, y1 - y0 - 0.5, 0.5), 'Grain', '#8a5a34'); [m.lathe([(0.36, 0), (0.42, 0.3), (0.3, 0.6), (0.5, 1.4), (0.34, 2.6), (0.52, 4.6), (0.6, 5.4), (0.6, 7.0)], 'Grain', '#8a5a34', c=(x, y, 0), seg=18) for x in (x0 + 0.9, x1 - 0.9) for y in (y0 + 0.9, y1 - 0.9)]
    def runner(u, v): return (x0 - 0.0 + (x1 - x0) * u, yc + (v - 0.5) * 4.2, z + 0.02)
    m.cloth(runner, 2, 2, 'Weave', '#a81e22', thick=0.02); [m.box((xc, yc + s * 1.95, z + 0.045), (x1 - x0, 0.2, 0.012), 'Weave', '#efe2c6') for s in (-1, 1)]
    for x, y, d in ((69, 16.6, 0), (77.5, 17.0, 14), (72, 2.6, 180), (80, 3.0, 170)): j('Chair', (x, y, 0), d)
    # Set for supper: plates, glasses, crackers, candles.
    from mantel import candle
    for x, y in ((80.6, 12.6), (80.4, 6.0), (68.0, 5.7), (67.4, 13.2)):
        m.toy('lathe', [(0.7, 0), (1.2, 0.10), (1.32, 0.18), (1.18, 0.14), (0, 0.08)], 'Toy', '#efe9dc', c=(x, y, z), seg=32, fin=CHINA); m.toy('ring', (x, y, z + 0.17), 1.22, 0.03, 'Toy', BRASS, seg=32, fin=GOLD)
        s = 1 if y > yc else -1; m.toy('tube', [(x + 1.6, y - 0.9, z + 0.05), (x + 1.6, y + 0.5, z + 0.06)], 0.05, 'Toy', SILVER, seg=6, fin=STEEL); m.toy('ball', (x + 1.6, y + 0.75, z + 0.08), (0.14, 0.24, 0.04), 'Toy', SILVER, seg=10, fin=STEEL); cracker(m, (x, y + s * 0.0, z + 0.36), 12 * s, '#1f5a34' if s > 0 else '#a81e22')
    j('Roast', (77.6, 12.6, z), 20, 0.62) if near((77.6, 12.6, z + 1.0), 1.4) > 0.4 else print('roast in the way')
    j('Flowers', (81.9, 9.4 - 1.0, z), 0, 0.5) if near((81.9, 8.4, z + 1.4), 0.6) > 0.5 else print('flowers in the way')
    for x, y, c in ((78.9, 7.4, '#a81e22'), (69.4, 13.3, '#1f5a34'), (67.4, 7.2, '#a81e22')): candle(m, (x, y, z), 2.2, 0.17, c, 'dish', int(x))
    string(m, [(83.0, 11.9, z + 0.08), (80.5, 11.2, z + 0.08), (78.0, 11.5, z + 0.08), (75.9, 12.2, z + 0.08)], 0.6, 0.05)
    # The lamp over it: high, so that there is room for the climb.
    m.join(stored('Lamp'), at((74, 9.5, 14.0), (0, 0, 0), 1.0)) if False else None
    m.toy('tube', [(73.4, 9.5, 25), (73.4, 9.5, 17.4)], 0.06, 'Toy', '#1c1c1f', seg=6, fin=RUBBER); m.toy('lathe', [(2.5, 0), (2.45, 0.1), (1.5, 1.4), (0.45, 2.1), (0.35, 2.5), (0.3, 2.5), (0.4, 2.05), (1.4, 1.3), (2.4, 0.0)], 'Toy', '#2f6f5a', c=(73.4, 9.5, 15.2), seg=40, fin=CHINA, caps=False); m.ball((73.4, 9.5, 15.9), 0.55, 'Glow', '#ffdf9e', seg=18, alpha=0); m.lamp((73.4, 9.5, 14.9), 240, 0.7, '#ffd08a')


def cracker(m, c, deg, col):
    with m.inside(at(c, (0, 0, deg))):
        m.toy('lathe', [(0.24, 0), (0.10, 0.34), (0.22, 0.55), (0.22, 1.35), (0.10, 1.56), (0.24, 1.9)], 'Toy', col, c=(-0.95, 0, 0), rot=(0, 90, 0), seg=18, fin=FOIL); [m.toy('ring', (s * 0.62, 0, 0), 0.10, 0.025, 'Toy', BRASS, rot=(0, 90, 0), seg=12, fin=GOLD) for s in (-1, 1)]


def Ginger(m):
    """In at one gable's door and out at the other's: biscuit walls, icing at the joints, sweets everywhere."""
    m.part = 'Ginger'; r = np.random.default_rng(97); z0 = TABLE[4]; xa, xb = 70.2, 75.6
    a, b = crossing(0, xb, start('Table'), start('Vent')), crossing(0, xa, start('Table'), start('Vent')); yc = (a.y + b.y) / 2; w, h, top = 2.35, 3.0, 5.2; g = z0 + 0.22
    BIS, ICE = '#a8642c', '#fbf7ef'
    m.toy('box', ((xa + xb) / 2, yc, z0 + 0.1), (xb - xa + 4.4, 7.6, 0.2), 'Toy', SILVER, bevel=0.06, fin=STEEL)
    ice = lambda pts, q, **k: m.toy('tube', pts, q, 'Toy', ICE, seg=8, fin=SATIN, **k)
    # Snow: a layer of icing sugar over the board, with a path swept clean.
    def snow(u, v): x, y = xa - 2.0 + (xb - xa + 4.0) * u, yc + (v - 0.5) * 7.2; k = min(1, abs(y - yc) / 1.1) ** 2 * min(1, 8 * min(u, 1 - u, v, 1 - v)); return (x, y, z0 + 0.205 + k * (0.18 + 0.12 * math.sin(x * 2.1) * math.sin(y * 1.7)))
    m.cloth(snow, 36, 26, 'Toy', ICE, thick=0, toward=(0, 0, 1), alpha=MATT)
    # Gables with an arched door each, cut to where the course goes.
    for x, c, s in ((xb, a, 1), (xa, b, -1)):
        dw, dh = 0.92, 2.55; cy = c.y - yc
        arch = [(cy + dw, 0), (cy + dw, dh - dw)] + [(cy + math.cos(t) * dw, dh - dw + math.sin(t) * dw) for t in np.linspace(0, math.pi, 9)[1:-1]] + [(cy - dw, dh - dw), (cy - dw, 0)]
        outline = [(-w, 0)] + arch[::-1] + [(w, 0), (w, h), (0, top), (-w, h)]
        m.slab(outline, 0.24, 'Ginger', BIS, Matrix(((0, 0, 1, x - 0.12), (1, 0, 0, yc), (0, 1, 0, g), (0, 0, 0, 1))))
        X = x + s * 0.15; ice([(X, yc + p, g + q) for p, q in arch], 0.075)
        for i, (p, q) in enumerate(arch[1:-1]): (gum(m, (X + s * 0.05, yc + cy + (p - cy) * 1.22, g + q + (0.18 if q > dh - dw else 0)), i, s) if True else None)
        ice([(X, yc - w - 0.1, g + h - 0.12), (X, yc, g + top - 0.08), (X, yc + w + 0.1, g + h - 0.12)], 0.12)
        for q in (-1, 1):  # drips of icing down from the eaves
            for t in np.linspace(0.1, 0.95, 8): p = (X, yc + q * w * (1 - t), g + h + (top - h) * t - 0.1); m.toy('ball', (p[0], p[1], p[2] - 0.14), (0.05, 0.09, r.uniform(0.12, 0.3)), 'Toy', ICE, seg=8, fin=SATIN)
        m.toy('cyl', (X, yc, g + 3.85), 0.42, 0.14, 'Toy', '#c8352c', rot=(0, 90, 0), seg=26, bevel=0.05, fin=CHINA); swirl(m, (X + s * 0.09, yc, g + 3.85), 0.38, s)
        for q in (-1, 1): m.toy('ball', (X, yc + q * 1.7, g + 1.1), (0.10, 0.24, 0.24), 'Toy', ['#2f8f4a', '#e8b62a'][q > 0], seg=14, fin=CHINA)
        for q in (-1, 1): candy(m, (x + s * 1.35, yc + cy + q * 1.5, z0 + 0.2), 2.2, 0.34, 90 if q < 0 else -90, 0.13)
    # Long walls with windows of melted sugar, and a roof of sweets.
    for s in (-1, 1):
        y = yc + s * (w - 0.12); m.panel(xa + 0.12, xb - 0.12, g, g + h, y, 0.24, 'Ginger', BIS, [(xa + 0.9, xa + 2.0, g + 1.0, g + 2.2), (xb - 2.0, xb - 0.9, g + 1.0, g + 2.2)])
        for x in (xa + 1.45, xb - 1.45): m.box((x, y, g + 1.6), (1.1, 0.06, 1.2), 'Glow', '#c9662a', alpha=0.25); ice([(x - 0.58, y + s * 0.15, g + 0.98), (x + 0.58, y + s * 0.15, g + 0.98), (x + 0.58, y + s * 0.15, g + 2.22), (x - 0.58, y + s * 0.15, g + 2.22), (x - 0.58, y + s * 0.15, g + 0.98)], 0.055); ice([(x, y + s * 0.15, g + 1.0), (x, y + s * 0.15, g + 2.2)], 0.04); ice([(x - 0.55, y + s * 0.15, g + 1.6), (x + 0.55, y + s * 0.15, g + 1.6)], 0.04)
        for x in (xa, xb): ice([(x, yc + s * w, g), (x, yc + s * w, g + h)], 0.14)
        L = math.hypot(w + 0.55, (top - h) * (w + 0.55) / w); ang = math.degrees(math.atan2(top - h, w)); c = Vector((0, yc + s * (w + 0.55) / 2, g + top - (top - h) * (w + 0.55) / w / 2 + 0.1))
        with m.inside(at(((xa + xb) / 2, c.y, c.z), (-ang * s, 0, 0))):
            m.box((0, 0, 0), (xb - xa + 1.1, L, 0.2), 'Ginger', shade(BIS, 0.85), bevel=0.05, seg=1); m.toy('box', (0, 0, 0.12), (xb - xa + 0.9, L - 0.15, 0.07), 'Toy', ICE, bevel=0.03, fin=SATIN)
            for i in range(9):
                for k in range(5): x, q = -2.8 + i * 0.7 + 0.35 * (k % 2) - 0.1, (k - 2) * L / 5.4; (m.toy('ball', (x, q, 0.18), (0.26, 0.26, 0.12), 'Toy', ['#c8352c', '#2f8f4a', '#e8b62a', '#e07ab0', '#5fb0c0'][(i + 2 * k) % 5], seg=12, fin=CHINA) if abs(x) < 3.1 else None)
    striped(m, [(x, yc, g + top + 0.22) for x in np.linspace(xa - 0.6, xb + 0.6, 26)], 0.17)
    m.box((xa + 1.5, yc + 1.0, g + top + 0.1), (0.7, 0.7, 1.6), 'Ginger', BIS, bevel=0.03, seg=1); m.toy('ball', (xa + 1.5, yc + 1.0, g + top + 0.95), (0.48, 0.48, 0.16), 'Toy', ICE, seg=14, fin=SATIN)
    # A warm light in it, gingerbread people in front, sugar trees.
    m.lamp(((xa + xb) / 2, yc, g + 2.7), 26, 0.3, '#ff9a48'); m.ball(((xa + xb) / 2, yc + 1.4, g + 3.0), 0.16, 'Glow', '#ffc070', seg=10, alpha=0.25)
    for x, y, d in ((xb + 1.6, yc + 2.5, 70), (xb + 1.5, yc - 2.6, 110), (xa - 1.4, yc + 2.6, 250)): person(m, (x, y, z0 + 0.25), d)
    for x, y, q in ((xa - 1.5, yc - 2.7, 1.1), (xb + 0.9, yc + 3.2, 0.8), (xa + 1.0, yc + 3.1, 0.7), (xb - 1.2, yc - 3.1, 0.8)):
        for k in range(4): m.toy('cyl', (x, y, z0 + 0.35 + q * (0.25 + k * 0.42)), q * (0.62 - k * 0.14), q * 0.55, 'Toy', '#3f8f5a', r2=q * (0.24 - k * 0.07), seg=10, fin=SATIN)
        m.toy('ball', (x, y, z0 + 0.35 + q * 1.9), 0.09, 'Toy', '#e8b62a', seg=8, fin=CHINA)
    for i in range(18): x, y = r.uniform(xa - 2, xb + 2), yc + r.choice([-1, 1]) * r.uniform(2.6, 3.4); m.toy('ball', (x, y, z0 + 0.42), 0.14, 'Toy', ['#c8352c', '#2f8f4a', '#e8b62a', '#e07ab0'][i % 4], seg=10, fin=CHINA)


def gum(m, c, i, s): m.toy('ball', c, (0.09, 0.15, 0.15), 'Toy', ['#c8352c', '#2f8f4a', '#e8b62a', '#e07ab0', '#5fb0c0'][i % 5], seg=10, fin=CHINA)


def swirl(m, c, r, s):
    m.toy('tube', [(c[0], c[1] + math.cos(t) * r * t / 12, c[2] + math.sin(t) * r * t / 12) for t in np.linspace(0.5, 12, 40)], 0.035, 'Toy', '#fbf7ef', seg=5, fin=CHINA)


def person(m, c, deg):
    with m.inside(at(c, (0, 0, deg))):
        out = [(0.16, 0), (0.42, 0.02), (0.44, 0.24), (0.27, 0.62), (0.3, 0.86), (0.62, 0.94), (0.66, 1.14), (0.52, 1.24), (0.2, 1.2), (0.3, 1.38), (0.31, 1.62), (0.17, 1.8)]; out = [(0, 0.22)] + out + [(-x, y) for x, y in out[::-1]]
        m.slab(out, 0.16, 'Ginger', '#b87238', at((0, 0.08, 0), (90, 0, 0)), bevel=0.04)
        for s in (-1, 1): m.toy('ball', (s * 0.11, -0.10, 1.6), 0.035, 'Toy', '#fbf7ef', seg=6, fin=SATIN); m.toy('tube', [(s * 0.2, -0.1, 0.16), (s * 0.4, -0.1, 0.18)], 0.025, 'Toy', '#fbf7ef', seg=5, fin=SATIN); m.toy('tube', [(s * 0.5, -0.1, 0.98), (s * 0.52, -0.1, 1.18)], 0.025, 'Toy', '#fbf7ef', seg=5, fin=SATIN)
        m.toy('tube', [(-0.12, -0.1, 1.47), (0, -0.1, 1.42), (0.12, -0.1, 1.47)], 0.022, 'Toy', '#fbf7ef', seg=5, fin=SATIN); [m.toy('ball', (0, -0.10, 0.7 + i * 0.2), 0.05, 'Toy', ['#c8352c', '#2f8f4a'][i % 2], seg=8, fin=CHINA) for i in range(3)]
