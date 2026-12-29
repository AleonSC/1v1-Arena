"""Corn, grass, weeds. Each stands on its own middle; the shader bends whatever is a Leaf the more, the higher up it is."""
from yard import *
from inks import I


def blade(p, mat, col, foot, way, long, wide, droop, steps=3, up=1.0, fold=0.0):
    """A leaf that goes up and out and hangs over. In the game's axes; seen from both sides."""
    foot, way = Vector(foot), Vector(way).normalized()
    side = Vector((way.z, 0, -way.x)).normalized()
    vs = []
    for i in range(steps + 1):
        t = i / steps
        q = foot + way * long * t * (0.75 + 0.25 * (1 - t)) + Vector((0, up * long * t - droop * long * t * t, 0))
        w = wide * (1 - t) ** 0.7 * (0.55 + 0.9 * min(1, t * 3)) if i < steps else 0.0
        if i == steps:
            vs.append(q)
        else:
            vs += [q - side * w / 2 + Vector((0, fold * w, 0)), q + side * w / 2 + Vector((0, fold * w, 0))]
    fs = [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(steps - 1)] + [(2 * steps - 2, 2 * steps - 1, 2 * steps)]
    p.mesh([G(*v) for v in vs], fs + [tuple(reversed(f)) for f in fs], mat, col, smooth=80)


def corn(n):
    """2.4 m of a row, along x: six or seven stalks with their leaves, a cob or two and a tassel."""
    p = Piece(f'Corn{n}'); p.part = f'Corn{n}'
    count = 7
    for i in range(count):
        s = (n + 1) * 31 + i
        x, z = -1.2 + (i + 0.5 + 0.35 * (chance(s, 1) - 0.5)) * 2.4 / count, 0.13 * (chance(s, 2) - 0.5)
        tall = 1.95 + 0.45 * chance(s, 3)
        lean = Vector((0.10 * (chance(s, 4) - 0.5), 0, 0.10 * (chance(s, 5) - 0.5)))
        at_ = lambda t: Vector((x, 0, z)) + lean * t * t + Vector((0, tall * t, 0))
        p.tube([G(*at_(t)) for t in (0, 0.5, 0.95)], [0.022, 0.018, 0.008], 'Leaf', I('corn'), seg=5, caps=False)
        turn = 6.28 * chance(s, 6)
        for k in range(7):
            t = 0.12 + 0.115 * k
            a = turn + k * math.pi + 0.5 * (chance(s, k, 7) - 0.5)
            blade(p, 'Leaf', I('corn') if (k + i) % 3 else I('green'), at_(t), (math.cos(a), 0, math.sin(a)), (0.62 - 0.03 * abs(k - 3)) * (0.85 + 0.3 * chance(s, k, 8)), 0.115, 1.25 + 0.5 * chance(s, k, 9), up=0.95)
        for k in range(3):
            a = turn + 2.1 * k
            blade(p, 'Leaf', I('straw'), at_(0.94), (math.cos(a) * 0.4, 0, math.sin(a) * 0.4), 0.28, 0.035, 0.25, steps=2, up=1.0)
        if chance(s, 11) > 0.35:
            a = turn + 1.2
            q = at_(0.46); w = Vector((math.cos(a) * 0.35, 1, math.sin(a) * 0.35)).normalized()
            p.tube([G(*(q + w * d)) for d in (0.0, 0.07, 0.17, 0.23)], [0.026, 0.040, 0.034, 0.008], 'Leaf', I('gold'), seg=6)
    p.bake(rays=10, reach=0.5, strong=0.35, floor=0.66)
    return p


def grass(n):
    """A tuft, about 70 cm across: long grass, or with flowers in it."""
    p = Piece(f'Grass{n}'); p.part = f'Grass{n}'
    for i in range(13 if n < 2 else 12):
        s = (n + 5) * 17 + i
        a, r = 6.28 * chance(s, 1), 0.34 * math.sqrt(chance(s, 2))
        long = (0.24 + 0.24 * chance(s, 3)) * (1.0, 1.3, 1.0)[n]
        w = Vector((math.cos(a + 1.5 * (chance(s, 4) - 0.5)), 0, math.sin(a + 1.5 * (chance(s, 4) - 0.5))))
        col = I(('green', 'corn', 'corn')[int(chance(s, 5) * 3)])
        blade(p, 'Leaf', col, (r * math.cos(a), -0.02, r * math.sin(a)), w * 0.5, long, 0.042, 0.35 + 0.4 * chance(s, 6), steps=2, up=1.0)
    if n == 2:
        for i in range(7):
            s = 400 + i
            a, r = 6.28 * chance(s, 1), 0.30 * math.sqrt(chance(s, 2)); h = 0.30 + 0.12 * chance(s, 3)
            q = Vector((r * math.cos(a), h, r * math.sin(a)))
            p.tube([G(q.x * 0.9, 0, q.z * 0.9), G(*q)], 0.007, 'Leaf', I('green'), seg=3, caps=False)
            p.lathe([(0.0, -0.006), (0.040, 0.0), (0.016, 0.006)], 'Leaf', I(('white', 'red', 'straw')[i % 3]), c=G(*q), rot=(18, 10, 0), seg=7, caps=False); p.ball(G(q.x, q.y + 0.008, q.z), 0.015, 'Leaf', I('gold'), seg=6)
    p.bake(rays=8, reach=0.12, strong=0.25, floor=0.7)
    return p


def plants():
    p = Piece('Plants')
    for q in (corn(0), corn(1), corn(2), grass(0), grass(1), grass(2)):
        p.merge(q, Matrix.Identity(4))
    return p
