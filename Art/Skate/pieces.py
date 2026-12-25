"""What moves, or isn't always there: sails, the lanterns by thin ice, and the pieces it breaks into."""
from base import *
from canal import SNOW, WHITE


def Sails():
    """A windmill's cross, turning round the y axis; its front looks along -y."""
    m = Model('Sails'); m.part = 'Body'
    for k in range(4):
        m.place = turn(0, k * 90 + 45, 0)
        m.box((0, 0, 5.6), (0.26, 0.24, 11.2), 'Twig', '#6d3a30')
        m.box((0, -0.0, 11.35), (0.27, 0.25, 0.3), 'Twig', '#e8e4d8')
        for x in (0.62, 1.22, 1.85, -0.42): m.box((x, -0.02 - x * 0.05, 6.5), (0.055, 0.06, 9.0), 'Twig', '#8d8674')
        for i in range(21): m.box((0.72, -0.03, 2.0 + i * 0.45), (2.3, 0.045, 0.05), 'Twig', '#8d8674', rot=(0, 3, 0))
        for i in range(10):  # half of it has its cloth set
            z = 2.0 + i * 0.9
            if k % 2 == 0: m.quad([(0.14, -0.06, z), (1.84, -0.13, z), (1.84, -0.13, z + 0.9), (0.14, -0.06, z + 0.9)], 'Twig', shade('#c9b99a', 0.9 + 0.1 * (i % 2)))
    m.place = Matrix.Identity(4)
    m.cyl((0, -0.15, 0), 0.42, 0.7, 'Twig', '#3a2e24', rot=(90, 0, 0), seg=10); m.ball((0, -0.5, 0), 0.24, 'Twig', '#d9a441', seg=8)
    return m


def Lantern():
    """A red light on a stick: thin ice."""
    m = Model('Lantern'); m.part = 'Body'
    m.lathe([(0.13, 0), (0.13, 0.03), (0.03, 0.05), (0.022, 0.42), (0.05, 0.44)], 'Suit', '#22262a', seg=10, alpha=LEATHER)
    for i in range(3): m.lathe([(0.024, 0.10 + i * 0.12), (0.0245, 0.16 + i * 0.12)], 'Suit', '#e8e4d8', seg=10, caps=False, alpha=LEATHER)
    m.cyl((0, 0, 0.53), 0.058, 0.17, 'Glow', '#ff2a14', r2=0.07, seg=10)
    for i in range(5): a = i * 2 * math.pi / 5; m.tube([(math.cos(a) * 0.062, math.sin(a) * 0.062, 0.44), (math.cos(a) * 0.075, math.sin(a) * 0.075, 0.62)], 0.006, 'Suit', '#22262a', seg=4, alpha=LEATHER)
    m.lathe([(0.088, 0.62), (0.08, 0.64), (0.03, 0.69), (0.0, 0.70)], 'Suit', '#22262a', seg=10, alpha=LEATHER)
    m.ring((0, 0, 0.72), 0.035, 0.005, 'Suit', '#22262a', rot=(90, 0, 0), seg=10, sides=4, alpha=LEATHER)
    return m


def Floes():
    """Eight pieces of a broken sheet, F0 to F7, each round its own middle. They fit together once: `places` in SkateIce.cs is printed by export.py."""
    r = np.random.default_rng(8)
    m = Model('Floes')
    n = 8
    ang = np.sort((np.arange(n) + r.uniform(-0.22, 0.22, n)) / n * 2 * math.pi)
    mid = Vector((0.12, -0.05, 0))
    rim = []
    for i in range(n):
        a, b = ang[i], ang[(i + 1) % n] + (2 * math.pi if i == n - 1 else 0)
        rim.append([(math.cos(a + (b - a) * t) * k, math.sin(a + (b - a) * t) * k) for t, k in ((0.03, 0.97), (0.36, 1.03), (0.68, 0.95), (0.97, 1.0))])
    spots = []
    for i, pts in enumerate(rim):
        q = [Vector((*p, 0)) for p in pts] + [mid + (Vector((*pts[2], 0)) - mid) * 0.10 * (1 + i % 3), mid + (Vector((*pts[0], 0)) - mid) * 0.10 * (1 + i % 2)]
        c = sum(q, Vector()) / len(q); spots.append(c)
        q = [c + (p - c) * 0.97 for p in q]
        m.part = f'F{i}'
        m.slab([((p - c).x, (p - c).y) for p in q], 0.085, 'Suit', '#bcd6e6', at((0, 0, -0.085)), bevel=0.012, alpha=SHELL)
    m.spots = spots
    return m


MOVING = [Sails, Lantern, Floes]
