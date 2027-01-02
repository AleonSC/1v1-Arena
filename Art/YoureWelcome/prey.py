"""What there is to catch, and what becomes of it: a mouse, a rat, a sparrow, a butterfly, a fish, and the bow that makes a gift of it.
Every part turns round its own (0, 0, 0): PREY in CatsWild.cs says where they go. Front is z, as in the game."""
from bench import *


def rodent(p, name, k, fur, belly, pink, fat=1.0, tail=1.0):
    """k: how long its body is. Parts: Body (with head), Ear, Foot, Tail (three pieces of it)."""
    def paint(v):
        x, y, z = -v.x / k, v.z / k, -v.y / k
        c = mix(fur, kit.shade(fur, 0.72), max(0, min(1, (y - 0.42) * 3 + 0.4 * rough((x, y, z), 0.12, 2))))
        return mix(c, belly, max(0, min(1, (0.22 - y + 0.03 * rough((x, y, z), 0.1)) * 9)))
    body = [((0, 0.30, -0.18), (0.24 * fat, 0.27 * fat, 0.30)), ((0, 0.27, 0.10), (0.19 * fat, 0.22 * fat, 0.26)), ((0, 0.30, 0.34), (0.150, 0.150, 0.19)), ((0, 0.255, 0.50), (0.080, 0.075, 0.11)), ((0, 0.235, 0.585), (0.042, 0.042, 0.05))]
    p.soft([(tuple(q * k for q in c), tuple(q * k for q in r)) for c, r in body], 'Fur', paint, voxel=0.018 * k, faces=620, smooth=4, part=name)
    p.ball(G(0, 0.245 * k, 0.632 * k), 0.022 * k, 'Skin', pink, seg=8, part=name, gloss=0.8)
    for s in (-1, 1):
        p.ball(G(s * 0.095 * k, 0.335 * k, 0.455 * k), 0.034 * k, 'Plain', '#0a0808', seg=10, part=name, gloss=0.98)
        ear = lambda v: mix(fur, pink, 0.65)
        p.ball(G(s * 0.135 * k, 0.455 * k, 0.285 * k), (0.090 * k, 0.018 * k, 0.095 * k), 'Skin', ear, seg=12, rot=(18, 0, s * 28), part=name)
        for j in range(3):
            a = (s * 0.045 * k, (0.24 - 0.02 * j) * k, 0.56 * k); p.tube([G(*a), G(a[0] + s * 0.20 * k, a[1] + (0.05 - 0.05 * j) * k, a[2] + 0.02 * k)], [0.004 * k, 0.0015 * k], 'Plain', '#d8d0c4', seg=3, caps=False, part=name)
    p.soft([((0, 0.0, 0), (0.030 * k, 0.045 * k, 0.045 * k)), ((0, -0.055 * k, 0.03 * k), (0.030 * k, 0.018 * k, 0.065 * k))], 'Skin', pink, voxel=0.010 * k, faces=90, smooth=2, part=name + 'Foot')
    long = 0.34 * k * tail
    for j in range(3):
        r0, r1 = (0.040 - 0.011 * j) * k * fat, (0.040 - 0.011 * (j + 1)) * k * fat
        p.tube([G(0, 0, 0), G(0, 0, -long * 0.5), G(0, 0, -long)], [r0, (r0 + r1) / 2, r1], 'Skin', kit.shade(pink, 0.85), seg=7, part=f'{name}Tail{j}')


def sparrow(p):
    k = 0.135
    back, breast, cap, white = '#8a5f3c', '#cfc3ad', '#6d6a66', '#ece4d4'
    def paint(v):
        x, y, z = -v.x / k, v.z / k, -v.y / k
        c = mix(back, '#4f3524', max(0, min(1, math.sin(x * 40 + 3 * rough((x, y, z), 0.2)) * 2)) if y > 0.52 else 0)
        c = mix(c, breast, max(0, min(1, (0.56 - y + 0.25 * max(0, z)) * 6)))
        return c
    p.soft([((0, 0.52 * k, -0.02 * k), (0.23 * k, 0.24 * k, 0.33 * k)), ((0, 0.60 * k, 0.16 * k), (0.19 * k, 0.21 * k, 0.21 * k)), ((0, 0.55 * k, -0.32 * k), (0.11 * k, 0.09 * k, 0.16 * k))], 'Fur', paint, voxel=0.022 * k, faces=420, smooth=4, part='Sparrow')
    for j in range(5):  # tail
        a = (j - 2) * 0.13
        q = [(0, 0.54, -0.36), (math.sin(a) * 0.5 - 0.045, 0.50 + 0.012 * j, -0.36 - 0.50 * math.cos(a)), (math.sin(a) * 0.5 + 0.045, 0.50 + 0.012 * j, -0.36 - 0.50 * math.cos(a))]
        q = [(x * k, y * k, z * k) for x, y, z in q]; tag(p2(p, 'Sparrow'), q, [(0, 1, 2)], [kit.shade(back, 0.6), kit.shade(back, 0.45 + 0.08 * j), kit.shade(back, 0.5)], [(0, 1, 0)] * 3, 'Leaf')
    def head(v):
        x, y, z = -v.x / k, v.z / k, -v.y / k
        c = mix(cap, '#7a4a2c', max(0, min(1, (abs(x) - 0.06) * 16)) * (1 if y > 0.03 else 0)); c = mix(c, white, max(0, min(1, (0.02 - y) * 14)) * max(0, min(1, (abs(x) - 0.05) * 20)))
        return mix(c, '#1f1a18', max(0, min(1, (z - 0.06) * 20)) * max(0, min(1, (0.00 - y) * 20)))
    p.soft([((0, 0.02 * k, 0.03 * k), (0.165 * k, 0.16 * k, 0.17 * k)), ((0, -0.07 * k, -0.06 * k), (0.15 * k, 0.14 * k, 0.13 * k))], 'Fur', head, voxel=0.02 * k, faces=260, smooth=4, part='SparrowHead')
    p.lathe([(0.052 * k, 0), (0.030 * k, 0.07 * k), (0.0, 0.14 * k)], 'Plain', '#3a3430', c=G(0, 0.0, 0.185 * k), rot=(90, 0, 0), seg=8, part='SparrowHead')
    for s in (-1, 1):
        p.ball(G(s * 0.125 * k, 0.045 * k, 0.115 * k), 0.026 * k, 'Plain', '#0a0808', seg=8, part='SparrowHead', gloss=0.98)
        # A wing: feathers in a fan, folded along the body when it sits.
        vs, fs, cs = [], [], []
        for j in range(9):
            t = j / 8; long = (0.62 + 0.34 * math.sin(t * 2.2)) * k; a = -0.25 + 1.45 * t; root = Vector((s * 0.36 * k * (1 - t) ** 0.8, 0.004 * k * j, 0.10 * k * (1 - t)))
            d = Vector((s * math.cos(a), 0, -math.sin(a))) if j < 6 else Vector((s * math.cos(a) * 0.7, 0, -math.sin(a)))
            w = Vector((d.z, 0, -d.x)) * 0.065 * k; b = len(vs)
            vs += [root - w * 0.8, root + d * long * 0.8 - w, root + d * long, root + d * long * 0.8 + w, root + w * 0.8]; fs.append((b, b + 1, b + 2, b + 3, b + 4))
            c = mix(back, '#3f2d20', 0.35 + 0.4 * (j % 2)); cs += [kit.shade(back, 1.05), c, kit.shade(c, 0.8), c, kit.shade(back, 1.05)]
        p.part = 'SparrowWing' + ('L' if s < 0 else 'R'); tag(p, vs, fs, cs, [(0, 1, 0)] * len(vs), 'Leaf')
        p.soft([((s * 0.03 * k, -0.005 * k, 0.03 * k), (s * 0.36 * k, 0, 0.08 * k), 0.045 * k, 0.025 * k)], 'Fur', mix(back, white, 0.25), voxel=0.016 * k, faces=70, smooth=2, part=p.part)
    for s in (-1, 1):
        p.tube([G(s * 0.07 * k, 0.33 * k, 0.0), G(s * 0.08 * k, 0.17 * k, 0.03 * k), G(s * 0.08 * k, 0.01 * k, 0.0)], 0.012 * k, 'Skin', '#a8705a', seg=5, part='SparrowLegs')
        for a in (-0.45, 0, 0.45, 3.14):
            p.tube([G(s * 0.08 * k, 0.012 * k, 0), G((s * 0.08 + 0.13 * math.sin(a)) * k, 0.006 * k, 0.13 * math.cos(a) * k)], [0.012 * k, 0.005 * k], 'Skin', '#a8705a', seg=4, part='SparrowLegs')


def p2(p, part):
    p.part = part
    return p


def butterfly(p):
    """Its wings are Wing: the shader lets the light through. White is what takes the colour of the one it is."""
    k = 0.075
    p.soft([((0, 0, 0.10 * k), (0.045 * k, 0.05 * k, 0.12 * k)), ((0, -0.01 * k, -0.18 * k), (0.035 * k, 0.035 * k, 0.22 * k)), ((0, 0.01 * k, 0.24 * k), (0.045 * k, 0.045 * k, 0.045 * k))], 'Fur', '#2a211c', voxel=0.012 * k, faces=130, smooth=2, part='Butterfly')
    for s in (-1, 1):
        p.tube([G(s * 0.02 * k, 0.03 * k, 0.27 * k), G(s * 0.10 * k, 0.12 * k, 0.45 * k), G(s * 0.14 * k, 0.13 * k, 0.52 * k)], [0.006 * k, 0.005 * k, 0.012 * k], 'Plain', '#2a211c', seg=4, part='Butterfly')
        p.part = 'ButterflyWing' + ('L' if s < 0 else 'R')
        for outline, spots in ((((0.02, 0.12), (0.25, 0.42), (0.62, 0.66), (0.86, 0.62), (0.92, 0.40), (0.78, 0.12), (0.45, -0.02), (0.04, 0.0)), 1), (((0.03, 0.02), (0.42, 0.0), (0.68, -0.08), (0.72, -0.34), (0.52, -0.56), (0.26, -0.50), (0.06, -0.18)), 0)):
            mid = np.mean(outline, axis=0); n = len(outline)
            fine = []
            for i in range(n):  # rounder
                a, b, c, d = (np.array(outline[(i + j) % n]) for j in (-1, 0, 1, 2))
                for t in (0, 0.33, 0.66): fine.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
            vs, cs, fs = [], [], []
            for r, col in ((0.0, '#ffffff'), (0.55, '#ffffff'), (0.80, '#d8d8d8'), (0.86, '#1c1512'), (1.0, '#1c1512')):
                for q in fine: z = mid + (q - mid) * r; vs.append((s * z[0] * k, (0.004 if spots else 0) * k, z[1] * k)); cs.append(kit.rgb(col))
            m = len(fine)
            for j in range(4):
                for i in range(m): a, b = j * m + i, j * m + (i + 1) % m; fs.append((a, b, b + m, a + m) if j else (a, b + m, a + m))
            tag(p, vs, fs, cs, [(0, 1, 0)] * len(vs), 'Wing')
            if spots:
                for q in ((0.80, 0.50), (0.84, 0.40), (0.72, 0.58)):
                    b = [(s * (q[0] + 0.030 * math.cos(6.283 * i / 7)) * k, 0.012 * k, (q[1] + 0.030 * math.sin(6.283 * i / 7)) * k) for i in range(7)]; tag(p, b, [tuple(range(7))], [kit.rgb('#f6efe0')] * 7, [(0, 1, 0)] * 7, 'Wing')


def fish(p):
    k = 0.21
    def paint(v):
        x, y, z = -v.x / k, v.z / k, -v.y / k
        n = rough((x, y, z), 0.22, 8)
        c = mix('#f07a24', '#f8efe0', max(0, min(1, (n - 0.02) * 9))); return mix(c, '#fbe9d0', max(0, min(1, (-0.06 - y) * 10)))
    p.soft([((0, 0, 0.12 * k), (0.115 * k, 0.150 * k, 0.26 * k)), ((0, 0, -0.10 * k), (0.085 * k, 0.120 * k, 0.24 * k)), ((0, 0.0, 0.32 * k), (0.080 * k, 0.085 * k, 0.10 * k)), ((0, 0, -0.30 * k), (0.035 * k, 0.055 * k, 0.12 * k))], 'Scale', paint, voxel=0.018 * k, faces=560, smooth=4, part='Fish')
    for s in (-1, 1):
        p.ball(G(s * 0.083 * k, 0.03 * k, 0.335 * k), 0.026 * k, 'Plain', '#0a0808', seg=9, part='Fish', gloss=0.98); p.ball(G(s * 0.069 * k, 0.03 * k, 0.33 * k), 0.033 * k, 'Plain', '#e9d9a0', seg=9, part='Fish', gloss=0.9)
    fin = lambda pts, part, n=(1, 0, 0): tag(p2(p, part), [(x * k, y * k, z * k) for x, y, z in pts], [tuple(range(len(pts)))], [mix('#f59a4a', '#fbe3c4', 0.2 + 0.7 * i / len(pts)) for i in range(len(pts))], [n] * len(pts), 'Wing')
    fin([(0, 0.13, 0.14), (0, 0.27, 0.02), (0, 0.23, -0.14), (0, 0.10, -0.16)], 'Fish'); fin([(0, -0.10, -0.08), (0, -0.20, -0.18), (0, -0.07, -0.20)], 'Fish')
    for s in (-1, 1): fin([(s * 0.09, -0.05, 0.16), (s * 0.26, -0.13, 0.05), (s * 0.20, -0.12, -0.05), (s * 0.09, -0.08, 0.08)], 'Fish', (0, 1, 0))
    fin([(0, 0.02, 0.04), (0, 0.10, -0.12), (0, 0.24, -0.33), (0, 0.10, -0.24), (0, 0.0, -0.19)], 'FishTail'); fin([(0, 0.0, -0.19), (0, -0.10, -0.24), (0, -0.23, -0.33), (0, -0.09, -0.12), (0, -0.02, 0.04)], 'FishTail')


def bow(p):
    """A ribbon with a bow on top, 6 cm across, to be stretched round whatever it is. White takes the player's colour."""
    p.part = 'Bow'
    p.ring(G(0, 0, 0), 0.030, 0.0028, 'Team', '#ffffff', seg=26, sides=6, rot=(90, 0, 0))
    for s in (-1, 1):
        pts = [(0, 0.032, 0), (s * 0.018, 0.047, 0.004), (s * 0.038, 0.052, 0.0), (s * 0.042, 0.040, -0.003), (s * 0.022, 0.033, 0.0), (0, 0.032, 0)]
        for w in (0,):
            vs, fs = [], []
            fine, _ = kit.spline([Vector(q) for q in pts], [1] * len(pts), 4)
            for i, q in enumerate(fine):
                wide = 0.004 + 0.007 * math.sin(math.pi * i / (len(fine) - 1)); vs += [G(q.x, q.y, q.z - wide), G(q.x, q.y, q.z + wide)]
            for i in range(len(fine) - 1): a = 2 * i; fs += [(a, a + 1, a + 3, a + 2), (a + 2, a + 3, a + 1, a)]
            p.mesh(vs, fs[::2], 'Team', '#ffffff', smooth=180); p.mesh(vs, fs[1::2], 'Team', '#c8c8c8', smooth=180)
        a, b, c = (s * 0.004, 0.032, 0.0), (s * 0.026, 0.020, 0.022), (s * 0.038, 0.004, 0.030)
        vs, fs = [], []
        for q, w in ((a, 0.003), (b, 0.007), (c, 0.008)): vs += [G(q[0] - w, q[1], q[2]), G(q[0] + w, q[1], q[2] + 0.003)]
        for i in range(2): k = 2 * i; fs += [(k, k + 1, k + 3, k + 2), (k + 2, k + 3, k + 1, k)]
        p.mesh(vs, fs[::2], 'Team', '#ffffff', smooth=180); p.mesh(vs, fs[1::2], 'Team', '#c8c8c8', smooth=180)
    p.ball(G(0, 0.034, 0), (0.0065, 0.0065, 0.0055), 'Team', '#ffffff', seg=10)


def handy(p):
    """What the owner holds: a watering can by its handle, and a cup of tea."""
    from garden import can
    q = Piece('can'); q.part = 'Can'; can(q, Matrix.Identity(4)); p.merge(q, Matrix.Identity(4), part='Can')
    p.lathe([(0.0, 0.0), (0.020, 0.0), (0.024, 0.006), (0.036, 0.040), (0.040, 0.062), (0.037, 0.062), (0.033, 0.044), (0.0, 0.040)], 'Paint', '#f3ead8', seg=16, part='Cup', gloss=0.8)
    p.ring(G(0.046, 0.034, 0), 0.015, 0.0038, 'Paint', '#f3ead8', seg=12, sides=5, rot=(90, 0, 0), part='Cup')
    p.cyl(G(0, 0.050, 0), 0.034, 0.004, 'Plain', '#7a4a22', seg=14, part='Cup')


def prey():
    p = Piece('Prey')
    handy(p)
    rodent(p, 'Mouse', 0.082, '#a08568', '#e9ddcb', '#e3a59a')
    rodent(p, 'Rat', 0.185, '#6b5f58', '#b9a996', '#cf9488', fat=0.92, tail=1.25)
    sparrow(p); butterfly(p); fish(p); bow(p)
    p.bake(rays=12, reach=0.05, strong=0.5, floor=0.35, only=[k for k, _ in p.bins if 'Wing' not in k])
    return p


if __name__ == '__main__':
    kit.clear(); p = prey(); print(p.faces(), 'triangles', sorted({k for k, _ in p.bins}))
    if 'see' in sys.argv:
        q = Piece('all')
        def add(names, x, m=Matrix.Identity(4)):
            for n, at_ in names:
                one = Piece('o'); one.bins = {k: b for k, b in p.bins.items() if k[0] == n}; one.gloss = p.gloss; one.normals = getattr(p, 'normals', {})
                r = Piece('r'); r.merge(one, Matrix.Translation(G(*at_)), part='x'); q.merge(r, Matrix.Translation(G(x, 0, 0)) @ m)
        k = 0.082; add([('Mouse', (0, 0, 0)), ('MouseTail0', (0, 0.25 * k, -0.42 * k)), ('MouseTail1', (0, 0.25 * k, -0.76 * k)), ('MouseFoot', (0.12 * k, 0.07 * k, 0.2 * k)), ('MouseFoot', (-0.12 * k, 0.07 * k, 0.2 * k))], -0.27, kit.turn(0, 0, 55))
        k = 0.185; add([('Rat', (0, 0, 0)), ('RatTail0', (0, 0.25 * k, -0.42 * k)), ('RatTail1', (0, 0.25 * k, -0.84 * k)), ('RatFoot', (0.12 * k, 0.07 * k, 0.2 * k)), ('RatFoot', (0.14 * k, 0.07 * k, -0.2 * k))], -0.12, kit.turn(0, 0, 55))
        k = 0.135; add([('Sparrow', (0, 0, 0)), ('SparrowHead', (0, 0.80 * k, 0.24 * k)), ('SparrowLegs', (0, 0, 0)), ('SparrowWingR', (0.16 * k, 0.62 * k, 0.12 * k)), ('SparrowWingL', (-0.16 * k, 0.62 * k, 0.12 * k))], 0.06, kit.turn(0, 0, 40))
        add([('Butterfly', (0, 0.05, 0)), ('ButterflyWingL', (0, 0.05, 0)), ('ButterflyWingR', (0, 0.05, 0))], 0.20, kit.turn(35, 0, 20)); add([('Fish', (0, 0.05, 0)), ('FishTail', (0, 0.05, -0.36 * 0.21)), ('Bow', (0, 0.16, 0))], 0.34, kit.turn(0, 0, 60))
        obs = q.objects(show=True)[1]; kit.picture(os.path.join(WORK, 'prey.png'), obs, size=(1400, 480), view=(0.0, -1, 0.40), samples=12, far=0.95, lens=45, world=0.9)
