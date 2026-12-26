"""What stands round the canyon and flies over it. The plants, the rocks and the car come from the Model-Storage repository; the
rest is made here. Canyon walls and rocks to build on are different every round: the game makes those itself (GapLand.cs)."""
from bench import *

CSM = 'Custom Story Maker/'


def plant(name, part, looks, thin=1.0):
    p = stored(CSM + name, looks, thin=thin)
    return moved(p, Matrix.Identity(4), part=part, name=part)


def car():
    """It got them this far."""
    looks = {'Car paint': ('Paint', '#d79b35'), 'Carpet': ('Cloth', '#5a4638'), 'Chrome': ('Metal', '#c9cdd0'), 'Dashboard': ('Plain', '#3a2f28'), 'Dials': ('Plain', '#e8e2d0'), 'Headlight': ('Glass', '#f4f0dc'), 'Indicator': ('Paint', '#e07a22'),
             'Number': ('Paint', '#f2efe2'), 'Rust': ('Rust', '#8a4f2e'), 'Seat': ('Cloth', '#8a5a3c'), 'Tail': ('Paint', '#a81f1a'), 'Tinted': ('Glass', '#2c3a3e'), 'Tyre': ('Rubber', '#2a2a2c')}
    p = moved(stored('Forest Horror/Old estate car', looks), Matrix.Identity(4), part='Car', name='Car')
    # What is left of the luggage, on the roof.
    lo, hi = bounds(p)
    for x, y, w, d, h, c in ((-0.28, 0.55, 0.62, 0.42, 0.20, '#8c3f34'), (0.32, 0.50, 0.50, 0.62, 0.24, '#3f5f7c'), (-0.05, 1.15, 0.80, 0.46, 0.18, '#7a6a3c')):
        p.part = 'Car'
        p.box((x, y, hi.z + h / 2 - 0.01), (w, d, h), 'Cloth', worn(c, 0.12, 0.2, 3), bevel=0.03, seg=2)
        p.box((x, y, hi.z + h / 2), (w * 1.01, 0.03, h * 1.01), 'Rubber', '#4a3424', bevel=0.004, seg=1)
    return p


def words(p, text, c, size, col='#2b1d12', **k):
    p.text(text, c, size, 'Paint', col, deep=0.004, **k)


def signpost():
    p = Piece('Signpost'); p.part = 'Signpost'
    p.cyl((0, 0, 1.05), 0.055, 2.1, 'Wood', worn('#8a6a48', 0.15, 0.3, 1, 0.4), seg=10)
    for z, w, r, t in ((1.80, 1.30, 3, 'REST ROOM  25 YDS'), (1.48, 1.18, -4, 'NEXT ONE  50 MI')):
        pts = [(-w / 2, -0.12), (w / 2 - 0.12, -0.12), (w / 2, 0), (w / 2 - 0.12, 0.12), (-w / 2, 0.12)]
        m = Matrix.Translation((0, -0.055, z)) @ kit.turn(0, r, 0) @ kit.turn(90, 0, 0)
        p.slab(pts, 0.035, 'Wood', worn('#d8c39a', 0.12, 0.3, 2, 0.0), m=m, bevel=0.005)
        me = kit.evaluated(kit.temp(_text(t, 0.115)))
        p.add_mesh(me, 'Paint', '#7a2a20', m @ Matrix.Translation((-0.04, 0, 0.037)), smooth=30)
    return p


def _text(t, size):
    cu = bpy.data.curves.new('t', 'FONT')
    cu.body, cu.size, cu.extrude, cu.align_x, cu.align_y, cu.resolution_u = t, size, 0.003, 'CENTER', 'CENTER', 2
    return cu


def barrier():
    """BRIDGE OUT, as if nobody could see that."""
    p = Piece('Barrier'); p.part = 'Barrier'
    for x in (-0.85, 0.85):
        for s in (-1, 1):
            p.box((x, s * 0.16, 0.50), (0.07, 0.04, 1.04), 'Wood', worn('#d9d0bb', 0.12, 0.3, 4, 0.5), bevel=0.005, seg=1, rot=(s * 17, 0, 0))
    for z in (0.42, 0.80):
        n = 9
        for i in range(n):
            w = 2.0 / n
            p.mesh([(-1 + i * w + dx, y, z + dz) for y in (-0.165 + (z - .42) * .25, -0.135 + (z - .42) * .25) for dx, dz in ((0, -0.09), (w, -0.09), (w, 0.09), (0, 0.09))],
                   [(0, 1, 2, 3), (7, 6, 5, 4), (3, 2, 6, 7), (1, 0, 4, 5)] + ([(0, 3, 7, 4)] if i == 0 else []) + ([(2, 1, 5, 6)] if i == n - 1 else []), 'Paint', worn('#e0662a' if i % 2 else '#f3ecdb', 0.15, 0.2, i), smooth=1)
    p.box((0, -0.12, 1.22), (1.15, 0.03, 0.52), 'Paint', worn('#e9b02e', 0.12, 0.2, 5), bevel=0.02, seg=2)
    for t, z in (('BRIDGE', 1.32), ('OUT', 1.12)):
        words(p, t, (0, -0.138, z), 0.21, '#201812')
    for x in (-0.4, 0.4):
        p.box((x, -0.09, 0.98), (0.05, 0.03, 0.42), 'Wood', '#b9a782')
    return p


def plane():
    """A little old aeroplane that throws things out. Nose along -y, ten metres from tip to tip."""
    p = Piece('Plane'); p.part = 'Plane'
    red, cream = '#d23f2c', '#f3e8cf'
    hull = [((0, 0, 2.6), 0.42), ((0, 0.02, 1.9), 0.62), ((0, 0.05, 0.8), 0.70), ((0, 0.10, -0.6), 0.62), ((0, 0.16, -2.2), 0.40), ((0, 0.26, -3.7), 0.16)]
    paint = lambda v: kit.rgb(red) if v.z < 0.02 + 0.05 * v.y or v.y < -1.95 else kit.rgb(cream)
    p.tube([G(*c) for c, _ in hull], [r for _, r in hull], 'Paint', paint, seg=16, smooth_path=4, gloss=0.5)
    p.lathe([(0.42, 0), (0.44, 0.05), (0.34, 0.16), (0.12, 0.18)], 'Metal', '#5c6064', c=G(0, 0, 2.58), rot=(90, 0, 0), seg=18)
    p.ball(G(0, 0.62, 0.55), (0.50, 0.85, 0.42), 'Glass', '#2d4250', seg=16)

    def wing(z, y, half, chord, thick, col, sweep=0.0, up=0.0):
        n, sec = 20, [(-0.5, 0.0), (-0.38, 0.5), (0.0, 0.62), (0.5, 0.05), (0.5, -0.05), (0.0, -0.25), (-0.38, -0.3)]
        v, f = [], []
        for i in range(n + 1):
            t = i / n * 2 - 1
            k = 1 - 0.25 * abs(t) ** 3
            for a, b in sec:
                v.append(G(t * half, y + b * thick + up * abs(t), z - a * chord * k - sweep * abs(t)))
        m = len(sec)
        for i in range(n):
            for j in range(m):
                f.append((i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j))
        f += [tuple(range(m)), tuple(n * m + j for j in reversed(range(m)))]
        bm = bmesh.new(); vs = [bm.verts.new(q) for q in v]
        for q in f:
            bm.faces.new([vs[i] for i in q])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        p.add(bm, 'Paint', col, smooth=40, gloss=0.5)
    wing(0.55, 1.05, 5.0, 1.55, 0.20, lambda v: kit.rgb(cream if 2.6 < abs(v.x) < 4.2 else red), up=0.18)
    wing(0.35, -0.42, 4.5, 1.45, 0.18, lambda v: kit.rgb(red), up=0.15)
    wing(-3.35, 0.36, 1.65, 0.85, 0.10, lambda v: kit.rgb(red))
    p.slab([(0, 0), (1.0, 0), (1.05, 0.9), (0.62, 1.15), (0.35, 0.8)], 0.07, 'Paint', red, m=Matrix.Translation(G(0.035, 0.30, -2.85)) @ kit.turn(0, 0, 90) @ kit.turn(90, 0, 0), bevel=0.02)
    for s in (-1, 1):
        for x in (1.3, 3.7):
            for z in (0.95, 0.0):
                p.tube([G(s * x, -0.33 + 0.03 * x, z - 0.1), G(s * x, 1.02 + 0.03 * x, z + 0.05)], 0.035, 'Wood', '#c9a066', seg=6)
        p.tube([G(s * 0.3, -0.5, 1.4), G(s * 0.85, -1.35, 1.5)], 0.045, 'Metal', '#8b8f92', seg=6)
        p.lathe([(0.10, -0.08), (0.33, -0.09), (0.37, 0), (0.33, 0.09), (0.10, 0.08)], 'Rubber', '#232326', c=G(s * 0.92, -1.38, 1.5), rot=(0, 90, 0), seg=20)
    p.tube([G(-0.92, -1.38, 1.5), G(0.92, -1.38, 1.5)], 0.03, 'Metal', '#8b8f92', seg=6)
    p.part = 'Propeller'
    p.pivots['Propeller'] = G(0, 0, 2.82)
    p.ball(G(0, 0, 2.84), (0.13, 0.17, 0.13), 'Paint', red, seg=12)
    for s in (-1, 1):
        p.box(G(0, s * 0.62, 2.80), (0.15, 0.03, 1.15), 'Wood', '#a87642', bevel=0.012, seg=1, rot=(0, 0, 22 * s))
    return p


def vulture():
    """Round and round it goes. Head along -y; the wings turn round where they join."""
    p = Piece('Vulture'); p.part = 'Vulture'
    black, grey = '#2b2421', '#5a4b42'
    p.tube([G(0, 0, 0.26), G(0, 0.02, 0.08), G(0, 0.0, -0.20), G(0, 0.0, -0.36)], [0.055, 0.115, 0.095, 0.03], 'Cloth', black, seg=10, smooth_path=3)
    p.ball(G(0, -0.02, 0.27), (0.065, 0.045, 0.05), 'Cloth', '#e8dfcd', seg=10)
    p.tube([G(0, -0.02, 0.29), G(0, -0.06, 0.40)], 0.028, 'Skin', '#c25a4c', seg=8); p.ball(G(0, -0.065, 0.42), (0.034, 0.05, 0.034), 'Skin', '#c25a4c', seg=10)
    p.tube([G(0, -0.07, 0.455), G(0, -0.09, 0.505)], [0.016, 0.006], 'Plain', '#e8d6a0', seg=6)
    p.mesh([G(-0.04, 0, -0.30), G(0.04, 0, -0.30), G(0.14, 0, -0.56), G(0, 0, -0.60), G(-0.14, 0, -0.56)], [(0, 1, 2, 3, 4), (4, 3, 2, 1, 0)], 'Cloth', black)
    for s, part in ((1, 'WingR'), (-1, 'WingL')):
        p.part = part
        p.pivots[part] = G(s * 0.07, 0.03, 0)
        v = [(0.07, 0.17), (0.45, 0.22), (0.85, 0.12), (0.45, -0.20), (0.07, -0.16)]
        f = [(0, 1, 2, 3, 4)]
        for i in range(5):  # the feathers at the tip stand apart
            a = math.radians(-6 + 17 * i)
            x, z = 0.80 - 0.07 * i, 0.10 - 0.072 * i
            k = len(v)
            v += [(x - 0.03, z + 0.035), (x + math.cos(a) * 0.40, z - math.sin(a) * 0.40 + 0.012), (x + math.cos(a) * 0.40 - .01, z - math.sin(a) * 0.40 - 0.02), (x - 0.03, z - 0.045)]
            f.append((k, k + 1, k + 2, k + 3))
        f = [q[::-1] for q in f] if s < 0 else f
        p.mesh([G(s * x, 0.03 + 0.05 * math.sin(x * 2), z) for x, z in v], f + [q[::-1] for q in f], 'Cloth', lambda v: mix(black, grey, max(0, (abs(v.x) - 0.45) * 1.2)), smooth=5)
    return p


def chute():
    """The parachute over a delivery, whose middle is at (0, 0, 0)."""
    p = Piece('Chute'); p.part = 'Chute'
    n, m, r, top = 20, 7, 1.35, 3.15

    def spot_(i, j):
        t, q = j / m, 2 * math.pi * i / n
        a, puff = t * math.radians(82), 1 + 0.045 * math.cos(q * n / 2) * t
        return (math.cos(q) * math.sin(a) * r * puff, math.sin(q) * math.sin(a) * r * puff, top - 0.95 + math.cos(a) * 0.95 + (0.05 * math.cos(q * n / 2) if j == m else 0))
    for i in range(0, n, 2):  # one panel at a time, so that their colours don't run
        bm = bmesh.new()
        vs = [[bm.verts.new(spot_(i + k, j)) for k in range(3)] for j in range(m + 1)]
        for j in range(m):
            for k in range(2):
                bm.faces.new((vs[j + 1][k], vs[j + 1][k + 1], vs[j][k + 1], vs[j][k]))
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.001)
        bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.012)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        p.add(bm, 'Cloth', '#e8552e' if i % 4 else '#f6ecd4', smooth=40)
    for i in range(0, n, 2):
        q = 2 * math.pi * (i + 0.5) / n
        p.tube([(math.cos(q) * r * 0.985, math.sin(q) * r * 0.985, top - 0.80), (0, 0, 0.72)], 0.006, 'Cloth', '#e9e2cf', seg=3, caps=False)
    p.tube([(0, 0, 0.74), (0, 0, 0.30)], 0.014, 'Cloth', '#c9bfa6', seg=5)
    return p


def tape():
    """Two strips of silver tape across a seam. The seam runs along x, and the tape faces up."""
    p = Piece('Tape'); p.part = 'Tape'
    for a, l, h in ((38, 0.46, 0.004), (-34, 0.50, 0.007), (88, 0.40, 0.010)):
        n = 9
        v = []
        for i in range(n + 1):
            for s in (-1, 1):
                t = i / n * 2 - 1
                v.append((t * l / 2 + (0.004 * (i % 2) if abs(t) == 1 else 0), s * 0.030, h + 0.0018 * math.sin(i * 2.1 + a)))
        p.mesh(v, [(i * 2, i * 2 + 2, i * 2 + 3, i * 2 + 1) for i in range(n)], 'Metal', worn('#b4b8bb', 0.18, 0.05, int(a + 90)), m=kit.turn(0, 0, a), smooth=30, gloss=0.45)
    return p


def everything():
    out = {}
    out['Cactus'] = plant('Cactus', 'Cactus', {'Paint 4F': ('Leaf', '#5f9150'), 'Stripes': ('Leaf', '#6f9f58'), 'Paint E8': ('Leaf', '#e86a8a'), 'Stone': ('Stone', '#c98a55')}, thin=0.55)
    out['DeadTree'] = plant('Dead tree', 'DeadTree', {'Bark': ('Bark', '#a08870')})
    out['Boulder'] = plant('Rock', 'Boulder', {'Paint': ('Rock', '#c4704a')})
    out['Rocks'] = plant('Rocks', 'Rocks', {'Stone 85': ('Rock', '#b8603c'), 'Stone 8E': ('Rock', '#c87a50'), 'Stone 9A': ('Rock', '#d08a5c')})
    out['Car'] = car(); out['Signpost'] = signpost(); out['Barrier'] = barrier(); out['Plane'] = plane(); out['Vulture'] = vulture(); out['Chute'] = chute(); out['Tape'] = tape()
    for n, p in out.items():
        if n != 'Tape':
            p.bake(rays=20, reach=0.5, strong=0.85, floor=0.2)
    return out
