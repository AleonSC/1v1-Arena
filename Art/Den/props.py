"""What stands and lies around in the living room, each facing -y with its foot at height 0. The rest comes from stored.py."""
from base import *
import random
from stored import stored


def tape(m, i, c, rot=(0, 0, 0), out=0.0):
    """A video tape standing up, its spine to the front."""
    w, h, d = 0.027, 0.187, 0.104
    t = at(c, rot)
    keep, m.place = m.place, m.place @ t
    m.box((0, d / 2 - out, h / 2), (w, d, h), 'Plastic', ['#26242a', '#1c1b20', '#e6dfcc', '#33303a'][i % 4])
    u0, v0, u1, v1 = cell('Spine%d' % (i % 40))
    y = -out - 0.0008
    bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv')  # the words run upwards
    f = bm.faces.new([bm.verts.new(p) for p in ((-w / 2, y, 0.002), (w / 2, y, 0.002), (w / 2, y, h - 0.002), (-w / 2, y, h - 0.002))])
    for l, q in zip(f.loops, ((u0, v1), (u0, v0), (u1, v0), (u1, v1))): l[lay].uv = q
    m.add(bm, 'Decal', (1, 1, 1), smooth=1, uv='own')
    m.place = keep


def gamebox(m, i, c, rot=(0, 0, 0), size=1.0):
    """Its cover to the front."""
    w, h, d = 0.128 * size, 0.192 * size, 0.024 * size
    t = at(c, rot); keep, m.place = m.place, m.place @ t
    m.box((0, d / 2, h / 2), (w, d, h), 'Gloss', '#1c1a22', bevel=0.002, seg=1)
    picture(m, 'Box%d' % (i % 8), (0, -0.0008, h / 2), w - 0.004, h - 0.004)
    m.place = keep


def cartridge(m, c, rot=(0, 0, 0), col='#8d8a86'):
    keep, m.place = m.place, m.place @ at(c, rot)
    m.box((0, 0, 0.034), (0.092, 0.016, 0.068), 'Plastic', col, bevel=0.003, seg=1); m.box((0, 0, 0.004), (0.074, 0.013, 0.012), 'Plastic', INK)
    picture(m, 'Cart', (0, -0.0086, 0.038), 0.076, 0.044)
    m.place = keep


def Shelf():
    m = Model('Shelf'); r = random.Random(5)
    W, D, H = 1.1, 0.32, 1.92
    wood = '#7d4f2c'
    for x in (-1, 1): m.box((x * (W / 2 - 0.012), 0, H / 2), (0.024, D, H), 'Wood', wood, bevel=0.003, seg=1)
    m.box((0, D / 2 - 0.004, H / 2), (W - 0.03, 0.008, H - 0.02), 'Wood', '#5d3a20')
    levels = [0.08, 0.44, 0.82, 1.24, 1.57, 1.90]
    for z in levels: m.box((0, 0, z), (W - 0.048, D - 0.006, 0.022), 'Wood', wood, bevel=0.003, seg=1)
    m.box((0, -D / 2 + 0.03, 0.035), (W - 0.05, 0.02, 0.07), 'Wood', '#5d3a20'); m.box((0, 0, H + 0.012), (W + 0.04, D + 0.03, 0.024), 'Wood', wood, bevel=0.005)
    front = -D / 2 + 0.035
    def tapes(z, x0, x1, start, lean_at=()):
        x, i = x0, start
        while x < x1 - 0.027:
            lean = 0
            if i % 11 in lean_at: lean = -9; x += 0.03
            tape(m, i * 7 + 3 if i % 3 else i, (x + 0.0135, front + r.uniform(-0.004, 0.012), z + 0.011), (0, lean, 0)); x += 0.0278 + (0.004 if lean else 0); i += 1
            if r.random() < 0.045: x += 0.05
        return i
    n = tapes(levels[4], -0.51, 0.15, 0, (7,)); n = tapes(levels[3], -0.51, 0.51, n, (5,)); tapes(levels[2] + 0.0, -0.51, -0.36, n)
    for k in range(3): tape(m, 30 + k * 3, (0.27 - 0.095, front + 0.01, levels[4] + 0.011 + 0.0275 * (k + 1)), (0, 90, r.uniform(-7, 7)))  # lying in a pile
    for k in range(2): tape(m, 21 + k * 5, (-0.2, front + 0.012, levels[3] + 0.011 + 0.187 + 0.0275 * (k + 1)), (0, 90, r.uniform(-5, 5)))
    m.merge(stored('ToyRobot'), move(0.42, -0.02, levels[4] + 0.011) @ turn(z=14) @ scale(0.86))
    m.merge(stored('Boombox'), move(0.07, -0.05, levels[2] + 0.011) @ scale(1.0))
    m.merge(stored('LavaLamp'), move(0.45, 0.0, levels[2] + 0.011) @ scale(0.9))
    # Books and albums, then games.
    x = -0.51
    tones = ['#7a2f2a', '#28507a', '#3d6b43', '#c99a3a', '#5a3f7a', '#d9d0b8', '#2b2b33', '#a8552e', '#4a8a8a']
    while x < 0.12:
        w, h = r.uniform(0.018, 0.05), r.uniform(0.22, 0.315); c = r.choice(tones)
        m.box((x + w / 2, front + 0.085 + r.uniform(0, .012), levels[1] + 0.011 + h / 2), (w - 0.0015, 0.17, h), 'Leather', c, bevel=0.003, seg=1)
        if w > 0.026:
            for q in (0.2, 0.8): m.box((x + w / 2, front + r.uniform(0, .002) - 0.0005, levels[1] + 0.011 + h * q), (w - 0.006, 0.004, 0.006), 'Steel', BRASS)
        x += w
    m.merge(stored('Books'), move(0.33, 0.0, levels[1] + 0.011) @ turn(z=-8) @ scale(1.05))
    for k in range(4): gamebox(m, k, (-0.43 + k * 0.142, front + 0.02 + 0.01 * (k % 2), levels[0] + 0.011), (-7, 0, r.uniform(-3, 3)), 1.05)
    for k in range(5): m.box((0.33 + r.uniform(-.012, .012), 0.0, levels[0] + 0.011 + 0.027 + k * 0.054), (0.36 - k * 0.012, 0.25, 0.052), 'Cloth', ['#b8352c', '#24508a', '#e0a93a', '#2f6b4f', '#5a3f7a'][k], bevel=0.003, seg=1)  # board games
    for k, t in enumerate(('CROWN', 'CHECKERS', 'SUMO', 'BROADSIDE', 'HEIST')): m.text(t, (0.33, -0.127, levels[0] + 0.011 + 0.027 + k * 0.054), 0.032, 'Paint', CREAM, deep=0.0008, fine=1)
    m.merge(stored('Teddy'), move(-0.33, 0.0, H + 0.024) @ turn(z=16) @ scale(0.62))
    m.box((0.02, 0.02, H + 0.07), (0.30, 0.22, 0.09), 'Cloth', '#c8b48a', bevel=0.004, seg=1); m.box((0.02, 0.02, H + 0.115), (0.315, 0.235, 0.022), 'Cloth', '#b8a276', bevel=0.004, seg=1)
    m.ball((0.36, 0.0, H + 0.024 + 0.095), 0.095, 'Rubber', '#d9782e', seg=20)  # the basketball
    for a in (0, 90): m.ring((0.36, 0.0, H + 0.119), 0.0952, 0.0016, 'Rubber', INK, seg=24, sides=4, rot=(90, 0, a))
    m.ring((0.36, 0.0, H + 0.119), 0.0952, 0.0016, 'Rubber', INK, seg=24, sides=4)
    return m


def screen(m, w, h, part='Screen', bulge=0.014, corner=0.05, n=20):
    """The tube's glass: its middle at the origin, bulging towards -y."""
    bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv'); grid = []
    for j in range(n + 1):
        row = []
        for i in range(n + 1):
            u, v = i / n * 2 - 1, j / n * 2 - 1
            # A square whose corners are drawn in.
            x, y = u * w / 2, v * h / 2
            ex, ey = max(0, abs(x) - (w / 2 - corner)), max(0, abs(y) - (h / 2 - corner)); d = math.hypot(ex, ey)
            if d > corner: x -= math.copysign(ex * (1 - corner / d), x); y -= math.copysign(ey * (1 - corner / d), y)
            row.append((bm.verts.new((x, -bulge * (1 - 0.55 * u * u - 0.45 * v * v), y)), (0.5 + x / w, 0.5 + y / h)))
        grid.append(row)
    for j in range(n):
        for i in range(n):
            q = [grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]]
            f = bm.faces.new([v for v, _ in q])
            for l, (_, uv) in zip(f.loops, q): l[lay].uv = uv
    m.add(bm, 'Screen', INK, smooth=80, uv='own', part=part)


def rounded(w, h, r, n=6):
    pts = []
    for cx, cy, a0 in ((w / 2 - r, h / 2 - r, 0), (-w / 2 + r, h / 2 - r, 90), (-w / 2 + r, -h / 2 + r, 180), (w / 2 - r, -h / 2 + r, 270)):
        pts += [(cx + r * math.cos(math.radians(a0 + 90 * i / n)), cy + r * math.sin(math.radians(a0 + 90 * i / n))) for i in range(n + 1)]
    return pts


def loft(m, rings, mat, col, caps=(False, False), smooth=40, **k):
    """Skins loops of points that all have the same number, from first to last."""
    bm = bmesh.new(); vs = [[bm.verts.new(p) for p in r] for r in rings]; n = len(vs[0])
    for a, b in zip(vs, vs[1:]):
        for i in range(n): bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    if caps[0]: bm.faces.new(list(reversed(vs[0])))
    if caps[1]: bm.faces.new(vs[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces) if caps[0] or caps[1] else None
    m.add(bm, mat, col, smooth=smooth, **k)


def Tv():
    """The middle of its glass is at the origin."""
    m = Model('Tv'); SW, SH = PLAN['screen'][3], PLAN['screen'][4]
    W, top, low = SW + 0.17, SH / 2 + 0.05, SH / 2 + 0.125
    H, mid = top + low, (top - low) / 2
    shell, dark = '#232326', '#161618'
    def loop(w, h, r, y, dz=0.0): return [(x, y, z + dz) for x, z in rounded(w, h, r)]
    # The front, from the glass outwards, over the edge and back along the case, narrowing round the tube.
    loft(m, [loop(SW - 0.012, SH - 0.012, 0.045, 0.004), loop(SW, SH, 0.05, -0.008), loop(SW + 0.03, SH + 0.03, 0.055, -0.03), loop(SW + 0.045, SH + 0.045, 0.06, -0.032)][::-1], 'Plastic', dark, smooth=50)
    loft(m, [loop(SW + 0.045, SH + 0.045, 0.06, -0.032), loop(W - 0.03, H - 0.03, 0.03, -0.032, mid), loop(W - 0.008, H - 0.008, 0.032, -0.024, mid), loop(W, H, 0.034, -0.008, mid), loop(W, H, 0.034, 0.10, mid), loop(W - 0.02, H - 0.02, 0.034, 0.115, mid),
             loop(W - 0.10, H - 0.07, 0.05, 0.27, mid - 0.012), loop(W - 0.30, H - 0.20, 0.06, 0.40, mid - 0.03), loop(W - 0.36, H - 0.26, 0.06, 0.47, mid - 0.03)], 'Plastic', shell, caps=(False, True), smooth=35)
    z = -SH / 2 - 0.082
    m.box((0, -0.034, z), (W - 0.06, 0.008, 0.062), 'Plastic', dark, bevel=0.003, seg=1)
    for s in (-1, 1):
        for k in range(17): m.box((s * (0.155 + k * 0.0098), -0.0385, z), (0.0045, 0.003, 0.044), 'Plastic', '#050506')
    picture(m, 'Dial', (0, -0.0385, z + 0.008), 0.13, 0.05 * 0.8)
    for k in range(5): m.cyl((-0.052 + k * 0.026, -0.039, z - 0.02), 0.0055, 0.006, 'Plastic', '#3a3a40', seg=12, rot=(90, 0, 0))
    m.cyl((0.105, -0.0385, z), 0.0032, 0.004, 'Glow', '#ff3020', seg=10, rot=(90, 0, 0), alpha=0.0)
    for x in (-1, 1): m.box((x * 0.24, 0.12, -low - 0.006), (0.1, 0.2, 0.016), 'Rubber', INK)
    for k in range(9): m.box((-0.2 + k * 0.05, 0.19, top - 0.002), (0.03, 0.09, 0.004), 'Plastic', '#0a0a0b')
    # Rabbit ears, with foil on one.
    m.lathe([(0.055, 0), (0.058, 0.012), (0.04, 0.03), (0.015, 0.038), (0, 0.04)], 'Plastic', BLACK, c=(-0.06, 0.1, top), seg=24)
    for a, l in ((-34, 0.42), (28, 0.36)):
        d = Vector((math.sin(math.radians(a)), 0.05, math.cos(math.radians(a)))); p = Vector((-0.06, 0.1, top + 0.03))
        m.tube([p, p + d * l * 0.5], 0.0032, 'Steel', STEEL, seg=8); m.tube([p + d * l * 0.5, p + d * l], 0.002, 'Steel', STEEL, seg=8); m.ball(p + d * l, 0.0055, 'Steel', STEEL, seg=10)
    p = Vector((-0.06, 0.1, top + 0.03)) + Vector((math.sin(math.radians(28)), 0.05, math.cos(math.radians(28)))) * 0.33
    m.blob([(tuple(p), (0.021, 0.017, 0.032), (0, 28, 0))], 'Steel', '#c9ced2', voxel=0.006, smooth=1, rough=0.02, faces=300)
    screen(m, SW, SH)
    return m


def Vcr():
    m = Model('Vcr')
    m.box((0, 0, 0.052), (0.43, 0.30, 0.088), 'Plastic', '#1a1a1d', bevel=0.005); m.box((0, -0.151, 0.052), (0.42, 0.006, 0.078), 'Plastic', '#101012', bevel=0.002, seg=1)
    m.box((-0.09, -0.1545, 0.072), (0.20, 0.003, 0.028), 'Gloss', '#050506', bevel=0.001, seg=1); picture(m, 'Label', (0.12, -0.1562, 0.068), 0.075, 0.034)
    for k in range(6): m.box((0.055 + k * 0.026, -0.156, 0.028), (0.02, 0.004, 0.011), 'Plastic', '#4c4c54', bevel=0.001, seg=1)
    m.box((-0.15, -0.155, 0.028), (0.09, 0.003, 0.003), 'Steel', STEEL)
    for x in (-1, 1):
        for y in (-1, 1): m.cyl((x * 0.18, y * 0.11, 0.004), 0.014, 0.008, 'Rubber', INK, seg=12)
    return m


def TvStand():
    m = Model('TvStand'); r = random.Random(8); W, D, H = 1.5, 0.5, 0.5; wood = '#6b4326'
    m.box((0, 0, H - 0.015), (W, D, 0.03), 'Wood', wood, bevel=0.005); m.box((0, 0, 0.06), (W - 0.04, D - 0.03, 0.024), 'Wood', wood)
    for x in (-W / 2 + 0.03, -0.26, 0.26, W / 2 - 0.03): m.box((x, 0.0, H / 2), (0.024, D - 0.03, H - 0.03), 'Wood', wood, bevel=0.002, seg=1)
    m.box((0, D / 2 - 0.02, H / 2), (W - 0.06, 0.008, H - 0.04), 'Wood', '#4a2d18'); m.box((0, -D / 2 + 0.05, 0.03), (W - 0.08, 0.02, 0.06), 'Wood', '#4a2d18')
    m.box((0, 0, 0.275), (0.50, D - 0.05, 0.016), 'Wood', wood)
    m.merge(Vcr(), move(0, -0.05, 0.283))
    for k in range(9): cartridge(m, (-0.20 + k * 0.038, -0.13, 0.072), (0, 0, 90 + r.uniform(-4, 4)), ['#8d8a86', '#3a3a42', '#8d8a86', '#b8352c', '#8d8a86'][k % 5])
    gamebox(m, 5, (0.17, -0.14, 0.072), (-6, 0, -8), 0.98)
    # Doors to both sides: woven speaker cloth.
    for s in (-1, 1):
        x = s * 0.495
        m.box((x, -D / 2 + 0.012, 0.27), (0.44, 0.02, 0.40), 'Wood', wood, bevel=0.004, seg=1); m.box((x, -D / 2 + 0.0005, 0.27), (0.36, 0.006, 0.32), 'Cloth', '#4a3a2a')
        for z in (0.36, 0.20): m.ring((x, -D / 2 - 0.002, z), 0.062, 0.004, 'Plastic', INK, rot=(90, 0, 0), seg=24, sides=6)
        m.ball((x - s * 0.195, -D / 2 - 0.008, 0.28), 0.012, 'Steel', BRASS, seg=12)
    return m


def Clutter():
    """On top of the stand, beside the TV and on it."""
    m = Model('Clutter')
    for k in range(4): tape(m, k * 6 + 1, (-0.54 - 0.09, -0.13, 0.0 + 0.0275 * (k + 1)), (0, 90, (-5, 8, -2, 11)[k]))
    m.lathe([(0.032, 0), (0.034, 0.004), (0.036, 0.085), (0.034, 0.088), (0.031, 0.086), (0.029, 0.01), (0, 0.01)], 'Gloss', '#e6dfcc', c=(0.52, -0.08, 0), seg=24); m.ring((0.52 + 0.036, -0.08, 0.045), 0.022, 0.005, 'Gloss', '#e6dfcc', rot=(90, 0, 0), arc=360, seg=18)
    for k, (dx, c) in enumerate(((-0.012, '#e0a93a'), (0.008, '#c0392f'), (0.0, '#2f5d8a'))): m.cyl((0.52 + dx, -0.08 + 0.008 * (k - 1), 0.09), 0.0036, 0.15, 'Wood', c, seg=6, rot=(8 * (k - 1), 9 * (k - 1), 0))
    m.box((0.62, 0.02, 0.075), (0.012, 0.115, 0.15), 'Wood', '#c99b62', bevel=0.003, seg=1, rot=(0, 0, 78)); picture(m, 'Arcade', (0.6205, 0.0125, 0.075), 0.10, 0.125, rot=(0, 0, -12))
    return m


def Console():
    """DUO-16. Its two ports look towards -y."""
    m = Model('Console'); grey, purple = '#b5b2ab', '#6a4fb0'
    m.box((0, 0, 0.026), (0.25, 0.20, 0.036), 'Plastic', grey, bevel=0.009, seg=3); m.box((0, 0.005, 0.048), (0.235, 0.17, 0.018), 'Plastic', '#c6c3bc', bevel=0.007, seg=2)
    m.box((0, 0.028, 0.0565), (0.115, 0.034, 0.006), 'Plastic', '#7a7772', bevel=0.002, seg=1); cartridge(m, (0, 0.028, 0.035), (0, 0, 0))
    for x in (-0.08, 0.08): m.box((x, -0.032, 0.0595), (0.026, 0.042, 0.010), 'Plastic', purple, bevel=0.003); m.box((x, -0.026, 0.0655), (0.02, 0.012, 0.005), 'Plastic', '#8a72cc', bevel=0.002, seg=1)
    m.box((0, -0.04, 0.0585), (0.05, 0.02, 0.006), 'Plastic', purple, bevel=0.002, seg=1); picture(m, 'Buttons', (0, -0.071, 0.0573), 0.07, 0.024, rot=(-90, 0, 0))
    for k, x in enumerate((-0.045, 0.015)):  # as Unity counts, Player 1's is on the left: this model is turned to face the room
        m.box((-x, -0.1, 0.024), (0.046, 0.006, 0.022), 'Plastic', '#55534f', bevel=0.004, seg=2); m.box((-x, -0.103, 0.024), (0.034, 0.003, 0.012), 'Plastic', INK, bevel=0.003, seg=1)
    m.box((-0.095, -0.1, 0.030), (0.010, 0.004, 0.004), 'Glow', '#ff3a20', alpha=0.0)
    for x in (-1, 1):
        for k in range(5): m.box((x * 0.122, -0.04 + k * 0.022, 0.03), (0.006, 0.010, 0.022), 'Plastic', '#8f8c86')
    return m


OPEN = 0.13  # how far the dresser's top drawer is out


def repaint(m, mat, since, paint):
    """New colours for the faces added to this part after the first ones, `since` of them. paint(corner, the face's middle, its colour) -> colour."""
    b = m.bins[(m.part, mat)]; fs = b['f'][since:]; i = len(b['c']) - sum(map(len, fs))
    for f in fs:
        q = [Vector(b['v'][v]) for v in f]; mid = sum(q, Vector()) / len(q)
        for p in q: b['c'][i] = (*paint(p, mid, b['c'][i][:3]), b['c'][i][3]); i += 1


def count(m, mat): return len(m.bins.get((m.part, mat), dict(f=()))['f'])


def folded(m, c, w, d, col, layers=2, thick=0.013, rot=0.0, seed=0, sag=None):
    """Something folded flat, its folds to the front (-y); c is the middle of its top. sag(x, y): how much lower it lies there."""
    r = random.Random(seed); n = 8
    for k in range(layers):
        bm = bmesh.new(); t = at((c[0] + r.uniform(-0.003, 0.003), c[1] + r.uniform(-0.004, 0.004), 0), (0, 0, rot + r.uniform(-1.5, 1.5))); a = r.uniform(0, 6); z = c[2] - thick * (k + 0.5)
        for side in (1, -1):
            g = []
            for j in range(n + 1):
                for i in range(n + 1):
                    u, v = (math.sin((q / n - 0.5) * math.pi) for q in (i, j)); puff = max(0, (1 - u ** 8) * (1 - v ** 8)) ** 0.5
                    p = t @ Vector((u * w / 2, v * d / 2, 0)); wave = 0.0016 * math.sin(p.x * 61 + a) * math.sin(p.y * 47 + a * 2) + 0.0010 * math.sin(p.x * 140 + p.y * 90 + a)
                    g.append(bm.verts.new((p.x, p.y, z + side * thick * 0.54 * puff + wave - (sag(p.x, p.y) if sag else 0))))
            for j in range(n):
                for i in range(n): q = [g[j * (n + 1) + i], g[j * (n + 1) + i + 1], g[(j + 1) * (n + 1) + i + 1], g[(j + 1) * (n + 1) + i]]; bm.faces.new(q if side > 0 else q[::-1])
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); m.add(bm, 'Cloth', col, smooth=80)


def draped(m, x, path, wide, col, paint=None, seed=0, n=16, hem=lambda u: 0):
    """A piece of cloth over an edge, along path: (y, z) from its hidden end to the hem. wide(t): how wide it is there. paint(t, u): a colour, or None for its own. hem(u): how much higher it ends there."""
    way, _ = kit.spline([Vector((0, y, z)) for y, z in path], [1] * len(path), 4); bm = bmesh.new(); rows, backs, places = [], [], []; last = len(way) - 1
    for j, p in enumerate(way):
        t = j / last; d = (way[min(j + 1, last)] - way[max(0, j - 1)]).normalized(); nrm = Vector((0, d.z, -d.y)); row, back = [], []
        for i in range(n + 1):
            u = i / n; fold = (0.0045 * math.sin(u * 15 + seed + t * 1.5) + 0.002 * math.sin(u * 34 + seed * 3)) * (0.35 + t); q = p + nrm * max(fold, -0.003)
            at_ = Vector((x + (u - 0.5) * wide(t) + 0.004 * math.sin(t * 5 + seed), q.y, q.z + hem(u) * max(0, t * 5 - 4)))
            row.append(bm.verts.new(at_)); back.append(bm.verts.new(at_ - nrm * 0.0035))
        rows.append(row); backs.append(back)
    for j, (a, b, e, f) in enumerate(zip(rows, rows[1:], backs, backs[1:])):
        t = (j + 0.5) / last
        for i in range(n): bm.faces.new((a[i], b[i], b[i + 1], a[i + 1])); bm.faces.new((e[i], e[i + 1], f[i + 1], f[i])); places += [(t, (i + 0.5) / n)] * 2
        bm.faces.new((a[0], e[0], f[0], b[0])); bm.faces.new((a[n], b[n], f[n], e[n])); places += [(t, 0), (t, 1)]
    for i in range(n): bm.faces.new((rows[-1][i], backs[-1][i], backs[-1][i + 1], rows[-1][i + 1])); places.append((1, (i + 0.5) / n))
    since = count(m, 'Cloth'); m.add(bm, 'Cloth', col, smooth=80)
    if paint: each = iter([p for p in places for _ in range(4)]); repaint(m, 'Cloth', since, lambda p, mid, c: paint(*next(each)) or c)


def sock(m, pts, r, col, trim):
    """Dangles, toe last: stripes round it, heel and toe in the second colour."""
    since = count(m, 'Cloth'); way, _ = kit.spline([Vector(p) for p in pts], [1] * len(pts), 5); n = len(way) - 1
    m.tube(way, [r * (0.35 if i == n else 0.8 if i == n - 1 else 1 + 0.05 * math.sin(i * 1.9)) for i in range(n + 1)], 'Cloth', col, seg=12, flat=0.5, smooth=80)
    def paint(p, mid, c):
        k = min(range(n), key=lambda i: ((way[i] + way[i + 1]) / 2 - mid).length)
        return rgb(trim) if k >= n - 4 or k % 4 == 1 else c
    repaint(m, 'Cloth', since, paint)


def rolled(m, c, r, col, trim, rot):
    """A pair of socks, rolled into each other."""
    keep, m.place = m.place, m.place @ at(c, rot); since = count(m, 'Cloth')
    m.lathe([(0.0, -0.80), (0.55, -0.74), (0.88, -0.45), (1.0, 0.0), (0.92, 0.40), (0.74, 0.62), (0.56, 0.66), (0.46, 0.52), (0.36, 0.60), (0.18, 0.62), (0.0, 0.56)], 'Cloth', col, seg=20, size=r, smooth=80, wave=lambda a, t: 1 + 0.03 * math.sin(a * 5 + t * 6)); inv = m.place.inverted()
    repaint(m, 'Cloth', since, lambda p, mid, c: rgb(trim) if abs((inv @ mid).z / r - 0.2) < 0.22 or (inv @ mid).xy.length < 0.45 * r else c); m.place = keep


def Clothes(m, front, rim):
    """What's in the dresser's open drawer, and hangs out of it. front: the outside of the drawer, rim: how high it is."""
    rail = -0.205  # behind here they lie flat enough to go in, in front of it they swell up
    def sag(x, y): t = min(1, max(0, (y - rail + 0.055) / 0.05)); return 0.026 * t * t * (3 - 2 * t)
    mid = (front + 0.024 + 0.10) / 2; d = 0.10 - front - 0.024
    for x, w, tops, a in ((-0.315, 0.150, ('#2f5d8a', '#e8dfc8', '#7a2f2a'), 1.5), (-0.145, 0.165, ('#e0a93a', '#3b7d4f', '#24324f'), -2), (0.035, 0.160, ('#e9e4d6', '#c0392f', '#4d4a57'), 1), (0.205, 0.155, ('#6a3fa0', '#e0a93a', '#2f5d8a'), -1.5)):
        for k, col in enumerate(tops): folded(m, (x, mid + 0.002 * k, rim + 0.026 - 0.028 * k), w, d, col, rot=a * (1 - k * 0.7), seed=int(x * 100) + k * 7 + 90, sag=sag)
    folded(m, (0.335, mid, rim - 0.020), 0.10, d, '#3a4f7a', seed=5, sag=sag)
    rolled(m, (0.330, front + 0.062, rim + 0.012), 0.031, '#efe9da', '#c0392f', (62, 12, 20)); rolled(m, (0.352, front + 0.118, rim + 0.006), 0.029, '#24324f', '#e0a93a', (20, -50, 0))
    # Over the front: a striped shirt, its neck down, a sock, and the sleeve of a jumper.
    over = lambda low, up=0.030: [(front + 0.105, rim + up), (front + 0.060, rim + up + 0.007), (front + 0.022, rim + up * 0.8), (front - 0.006, rim + 0.010), (front - 0.012, rim - 0.022), (front - 0.013, (rim + low) / 2), (front - 0.012, low)]
    draped(m, -0.118, over(rim - 0.172, 0.034), lambda t: float(np.interp(t, (0, 0.76, 0.80, 0.90, 1), (0.150, 0.146, 0.216, 0.196, 0.092))), '#c0392f', lambda t, u: rgb('#8f241c') if t > 0.95 else rgb('#f2eee4') if 0.50 < t < 0.54 or 0.58 < t < 0.62 else None, seed=2, hem=lambda u: 0.026 * (1 - (2 * u - 1) ** 2))
    sock(m, [(0.085, front + 0.09, rim + 0.036), (0.087, front + 0.03, rim + 0.036), (0.090, front - 0.010, rim + 0.008), (0.092, front - 0.017, rim - 0.050), (0.094, front - 0.017, rim - 0.105), (0.104, front - 0.018, rim - 0.135), (0.140, front - 0.018, rim - 0.150)], 0.024, '#efe9da', '#1f8a86')
    since = [(0.355, front + 0.06, rim + 0.030), (0.352, front + 0.022, rim + 0.030), (0.348, front - 0.010, rim + 0.006), (0.345, front - 0.018, rim - 0.050), (0.350, front - 0.018, rim - 0.110), (0.352, front - 0.017, rim - 0.128)]
    m.tube(since, [0.040, 0.040, 0.041, 0.037, 0.036, 0.029], 'Cloth', '#1f8a86', seg=14, flat=0.36, smooth_path=5, smooth=80); m.tube([(0.352, front - 0.017, rim - 0.124), (0.353, front - 0.017, rim - 0.140), (0.354, front - 0.017, rim - 0.156)], [0.031, 0.032, 0.030], 'Cloth', '#e0a93a', seg=14, flat=0.42, smooth=70)


def Dresser():
    m = Model('Dresser'); W, D, H = 0.92, 0.44, 0.84; wood = '#8d5a33'
    m.box((0, 0, H - 0.012), (W + 0.02, D + 0.02, 0.026), 'Wood', wood, bevel=0.007)
    low, back = 0.54, D / 2 - 0.006  # closed up to there; above it the top drawer has a hollow to come out of
    m.box((0, 0.004, (low + 0.07) / 2), (W - 0.02, D - 0.02, low - 0.07), 'Wood', wood, bevel=0.006); m.box((0, back - 0.01, 0.68), (W - 0.04, 0.02, 0.29), 'Wood', '#4a2d18')
    for x in (-1, 1): m.box((x * (W / 2 - 0.021), 0.004, 0.682), (0.022, D - 0.02, 0.296), 'Wood', wood, bevel=0.004)
    m.box((0, -D / 2 + 0.025, 0.796), (W - 0.05, 0.022, 0.04), 'Wood', wood, bevel=0.003)
    for x in (-1, 1):
        for y in (-1, 1): m.lathe([(0.018, 0), (0.026, 0.02), (0.03, 0.05), (0.03, 0.075)], 'Wood', '#6b4326', c=(x * (W / 2 - 0.05), y * (D / 2 - 0.05), 0), seg=14)
    for k in range(3):
        z, out = 0.19 + k * 0.232, OPEN if k == 2 else 0.0
        m.box((0, -D / 2 - 0.002 - out, z), (W - 0.07, 0.022, 0.212), 'Wood', wood, bevel=0.006)
        for x in (-0.25, 0.25): m.lathe([(0.008, 0), (0.007, 0.012), (0.017, 0.02), (0.015, 0.03), (0, 0.033)], 'Steel', BRASS, c=(x, -D / 2 - 0.012 - out, z), rot=(90, 0, 0), seg=14)
    front = -D / 2 - 0.013 - OPEN  # the outside of the open drawer
    for x in (-1, 1): m.box((x * (W / 2 - 0.046), (front + 0.012 + back - 0.03) / 2, 0.652), (0.014, back - 0.042 - front, 0.176), 'Wood', PINE, bevel=0.002, seg=1)
    m.box((0, (front + 0.012 + back - 0.03) / 2, 0.572), (W - 0.09, back - 0.042 - front, 0.010), 'Wood', PINE)
    Clothes(m, front, 0.76)
    # On top: a cap, cassettes, hair gel, a comb in a glass.
    keep, m.place = m.place, move(0.27, -0.03, H) @ turn(z=-28)
    m.lathe([(0.088, 0), (0.089, 0.02), (0.08, 0.06), (0.055, 0.088), (0.02, 0.1), (0, 0.101)], 'Cloth', '#2f5d8a', seg=24); m.ball((0, 0, 0.101), 0.007, 'Cloth', '#e0a93a', seg=10)
    m.slab([(0.075 * math.cos(math.radians(a)) * 1.02, -0.045 - 0.115 * math.sin(math.radians(a))) for a in range(180, -1, -15)], 0.006, 'Cloth', '#e0a93a', m=move(0, 0, 0.004)); m.place = keep
    for k in range(3): m.box((-0.33 + 0.004 * k, -0.06, H + 0.008 + k * 0.0165), (0.108, 0.068, 0.015), 'Gloss', ['#2b2b33', '#c9c4b8', '#7a2f2a'][k], bevel=0.002, seg=1, rot=(0, 0, (9, -6, 14)[k]))
    m.lathe([(0.028, 0), (0.03, 0.004), (0.03, 0.055), (0.031, 0.058), (0.031, 0.074), (0, 0.075)], 'Gloss', '#3fae9a', c=(-0.12, 0.04, H), seg=20); m.lathe([(0.02, 0), (0.021, 0.15), (0.012, 0.165), (0.011, 0.18), (0, 0.181)], 'Steel', '#d65a9a', c=(-0.05, 0.08, H), seg=18)
    # The mirror over it, with snapshots stuck in its frame.
    z = H + 0.46
    m.box((0, D / 2 - 0.004, z), (0.60, 0.022, 0.76), 'Wood', '#6b4326', bevel=0.006); m.box((0, D / 2 - 0.0165, z), (0.52, 0.004, 0.68), 'Mirror', '#dfe6ea')
    for x, y, a in ((-0.235, 0.30, 7), (-0.24, 0.17, -5), (0.235, -0.27, 4)):
        m.box((x, D / 2 - 0.0195, z + y), (0.075, 0.002, 0.09), 'Plastic', WHITE, rot=(0, a, 0)); picture(m, 'Mag%d' % (abs(int(y * 100)) % 4), (x, D / 2 - 0.0208, z + y + 0.008), 0.064, 0.064, rot=(0, a, 0))
    return m


def Radiator():
    m = Model('Radiator')
    for k in range(12):
        x = -0.44 + k * 0.08
        m.box((x, 0, 0.36), (0.066, 0.10, 0.52), 'Gloss', '#e4dcc8', bevel=0.022, seg=3)
        if k: m.cyl((x - 0.04, 0, 0.18), 0.018, 0.04, 'Gloss', '#e4dcc8', rot=(0, 90, 0), seg=12); m.cyl((x - 0.04, 0, 0.54), 0.018, 0.04, 'Gloss', '#e4dcc8', rot=(0, 90, 0), seg=12)
    for x in (-0.36, 0.36): m.box((x, 0, 0.05), (0.03, 0.08, 0.1), 'Gloss', '#d8cfb8', bevel=0.008)
    m.tube([(0.47, 0, 0.18), (0.54, 0, 0.18), (0.54, 0, 0.0)], 0.013, 'Steel', '#b9b3a4', seg=10); m.lathe([(0.02, 0), (0.024, 0.01), (0.022, 0.04), (0, 0.045)], 'Plastic', INK, c=(0.54, 0, 0.2), seg=14)
    return m


def TinyTv():
    """The really small one: a red portable with its knobs beside the glass, whose middle is at the origin."""
    m = Model('TinyTv'); SW, SH = PLAN['screen2'][3], PLAN['screen2'][4]; W, H, D = 0.285, 0.205, 0.17; ox, oz = 0.043, -0.004; red, cream, dark = '#c8322a', '#ece2c6', '#17171a'
    def loop(w, h, r, y, x=0.0, z=0.0): return [(px + x, y, pz + z) for px, pz in rounded(w, h, r)]
    loft(m, [loop(SW - 0.005, SH - 0.005, 0.017, 0.003), loop(SW, SH, 0.018, -0.003), loop(SW + 0.012, SH + 0.012, 0.022, -0.012), loop(SW + 0.018, SH + 0.018, 0.024, -0.013)][::-1], 'Plastic', dark, smooth=50)
    loft(m, [loop(SW + 0.018, SH + 0.018, 0.024, -0.013), loop(W - 0.016, H - 0.016, 0.026, -0.013, ox, oz), loop(W - 0.004, H - 0.004, 0.028, -0.009, ox, oz)], 'Plastic', cream, smooth=35)
    loft(m, [loop(W - 0.004, H - 0.004, 0.028, -0.009, ox, oz), loop(W, H, 0.030, -0.002, ox, oz), loop(W, H, 0.030, D * 0.7, ox, oz), loop(W - 0.02, H - 0.02, 0.03, D * 0.8, ox, oz), loop(W - 0.10, H - 0.07, 0.03, D, ox, oz)], 'Plastic', red, caps=(False, True), smooth=35)
    x = SW / 2 + 0.044
    for z, r in ((0.052, 0.018), (0.008, 0.018)):
        m.cyl((x, -0.017, z), r, 0.010, 'Plastic', dark, seg=24, rot=(90, 0, 0)); m.cyl((x, -0.025, z), r * 0.66, 0.012, 'Steel', '#c9ced2', seg=20, rot=(90, 0, 0)); m.box((x, -0.0325, z + r * 0.3), (0.0025, 0.003, r * 0.55), 'Plastic', dark, rot=(0, 20 if z > 0.03 else -65, 0))
    for k in range(6): m.box((x, -0.0145, -0.028 - k * 0.0075), (0.040, 0.003, 0.0036), 'Plastic', dark)
    m.cyl((x + 0.014, -0.0155, 0.078), 0.0028, 0.004, 'Glow', '#ff3020', seg=10, rot=(90, 0, 0), alpha=0.0)
    top = H / 2 + oz
    # A handle to carry it by, and one long aerial, bent.
    m.tube([(ox - 0.09, 0.06, top - 0.004), (ox - 0.085, 0.06, top + 0.026), (ox - 0.06, 0.06, top + 0.036), (ox + 0.06, 0.06, top + 0.036), (ox + 0.085, 0.06, top + 0.026), (ox + 0.09, 0.06, top - 0.004)], 0.0065, 'Plastic', cream, seg=10)
    p = Vector((ox + 0.115, 0.10, top - 0.004)); m.cyl(p, 0.008, 0.012, 'Plastic', dark, seg=12); q = p + Vector((0.05, 0.02, 0.16)); m.tube([p, q], 0.0024, 'Steel', STEEL, seg=8); m.tube([q, q + Vector((0.085, 0.015, 0.13))], 0.0015, 'Steel', STEEL, seg=8); m.ball(q + Vector((0.085, 0.015, 0.13)), 0.0042, 'Steel', STEEL, seg=10)
    for sx in (-1, 1): m.box((ox + sx * 0.1, 0.07, oz - H / 2 - 0.003), (0.03, 0.10, 0.010), 'Rubber', INK)
    screen(m, SW, SH, 'Screen2', 0.005, 0.018, 12)
    return m


def Console2():
    """The one from before: ribbed black plastic, a strip of wood and four switches. Its ports look towards -y too."""
    m = Model('Console2'); black, wood = '#1d1c1e', '#7a4a26'
    m.box((0, 0.010, 0.020), (0.29, 0.19, 0.030), 'Plastic', black, bevel=0.005, seg=2); m.box((0, 0.045, 0.045), (0.28, 0.11, 0.022), 'Plastic', black, bevel=0.004, seg=2)
    for k in range(13): m.box((0, -0.076 + k * 0.0058, 0.0365), (0.272, 0.0028, 0.004), 'Plastic', '#2b2a2d')
    m.box((0, -0.086, 0.020), (0.284, 0.006, 0.024), 'Wood', wood, bevel=0.002, seg=1)
    for x in (-0.105, -0.075, 0.075, 0.105): m.box((x, 0.045, 0.058), (0.010, 0.026, 0.004), 'Plastic', '#0b0b0c'); m.box((x, 0.050 if x < 0 else 0.040, 0.066), (0.006, 0.006, 0.016), 'Steel', '#d2d6d8', bevel=0.0015, seg=1)
    m.box((0, 0.050, 0.075), (0.082, 0.024, 0.046), 'Plastic', '#26262a', bevel=0.003, seg=1); m.box((0, 0.0372, 0.082), (0.066, 0.002, 0.024), 'Plastic', '#e8a23a', bevel=0.001, seg=1)
    for x in (0.045, -0.015): m.box((x, -0.0895, 0.022), (0.036, 0.004, 0.016), 'Plastic', '#55534f', bevel=0.002, seg=1); m.box((x, -0.0918, 0.022), (0.026, 0.002, 0.009), 'Plastic', INK)
    m.box((0.128, -0.0895, 0.022), (0.006, 0.003, 0.004), 'Glow', '#ff3a20', alpha=0.0)
    return m


def crate(m, W, D, H, c):
    for x in (-1, 1):
        for z in (0.02, 0.1, 0.18, 0.265): m.box((x * W / 2, 0, z), (0.012, D, 0.026), 'Plastic', c, bevel=0.003, seg=1)
        for y in (-1, 1): m.box((x * W / 2, y * D / 2, H / 2), (0.022, 0.022, H), 'Plastic', c, bevel=0.004, seg=1)
    for y in (-1, 1):
        for z in (0.02, 0.1, 0.18, 0.265): m.box((0, y * D / 2, z), (W, 0.012, 0.026), 'Plastic', c, bevel=0.003, seg=1)
        for k in range(5): m.box((-0.13 + k * 0.065, y * D / 2, H / 2), (0.012, 0.01, H - 0.02), 'Plastic', c)
    m.box((0, 0, 0.012), (W, D, 0.01), 'Plastic', c)


def Crate():
    """What the small TV stands on: comics and a few cartridges inside, a board on top."""
    m = Model('Crate'); r = random.Random(12); crate(m, 0.38, 0.32, 0.28, '#2f6fb5')
    z = 0.02
    for k in range(9): m.box((r.uniform(-0.05, 0.02), r.uniform(-0.03, 0.02), z + 0.005), (0.20, 0.27, 0.009), 'Cloth', r.choice(['#d8483a', '#e8b33a', '#3a7ac8', '#efe8d4', '#4aa36a', '#7a4aa8']), rot=(0, 0, r.uniform(-9, 9))); z += 0.0098
    for k in range(4): cartridge(m, (0.125, -0.10 + k * 0.045, 0.06), (0, 0, 90 + r.uniform(-8, 8)), r.choice(['#3a3a3e', '#26262a', '#7a2f2a']))
    m.box((0, 0, 0.318), (0.42, 0.34, 0.014), 'Wood', '#8a5a34', bevel=0.003, seg=1)
    return m


def Records():
    """A milk crate of records with the player on top."""
    m = Model('Records'); r = random.Random(3); W, D, H, c = 0.38, 0.32, 0.28, '#d9743a'; crate(m, W, D, H, c)
    for k in range(16): m.box((-0.165 + k * 0.022, 0.0, 0.165), (0.009, 0.29, 0.29), 'Cloth', r.choice(['#7a2f2a', '#28507a', '#d9d0b8', '#2b2b33', '#c99a3a', '#5a3f7a', '#1f8a86']), rot=(0, r.uniform(-3, 5), 0))
    m.box((0, 0, 0.318), (0.46, 0.36, 0.014), 'Wood', '#a06a3c', bevel=0.003, seg=1)
    m.merge(stored('RecordPlayer'), move(0, 0, 0.325) @ scale(0.92))
    return m


def Phone():
    m = Model('Phone'); m.merge(stored('Telephone'), scale(0.86))
    m.tube([(0.08, 0.05, 0.02), (0.13, 0.02, 0.006), (0.10, -0.07, 0.006), (0.16, -0.10, 0.004)], 0.0035, 'Plastic', INK, seg=6, smooth_path=6)
    return m


def PizzaBox():
    m = Model('PizzaBox'); card, inside = '#c9b48c', '#d8c6a0'
    m.box((0, 0, 0.004), (0.40, 0.40, 0.006), 'Cloth', inside)
    for x in (-1, 1): m.box((x * 0.2, 0, 0.021), (0.005, 0.40, 0.04), 'Cloth', card)
    for y in (-1, 1): m.box((0, y * 0.2, 0.021), (0.40, 0.005, 0.04), 'Cloth', card)
    pie = stored('PizzaPie')
    m.merge(pie, move(0, 0, 0.009) @ turn(z=20) @ scale(0.9))
    # Leaning open.
    keep, m.place = m.place, m.place @ move(0, 0.203, 0.04) @ turn(x=24)
    m.box((0, 0, 0.2), (0.40, 0.005, 0.40), 'Cloth', card); picture(m, 'Pizza', (0, 0.0032, 0.2), 0.39, 0.39, rot=(0, 0, 180)); m.box((0, -0.0032, 0.2), (0.39, 0.002, 0.39), 'Cloth', inside)
    for x in (-1, 1): m.box((x * 0.2, -0.018, 0.2), (0.005, 0.036, 0.40), 'Cloth', card)
    m.place = keep
    m.cyl((0, 0, 0.0092), 0.182, 0.0012, 'Cloth', '#b59a68', seg=32)
    return m


def can(m, which, c, rot=(0, 0, 0)):
    keep, m.place = m.place, m.place @ at(c, rot)
    m.lathe([(0.02, 0.004), (0.026, 0), (0.0325, 0.009), (0.0325, 0.01)], 'Steel', STEEL, seg=24, caps=True); wrap(m, which, (0, 0, 0.0585), 0.0325, 0.097, seg=24)
    m.lathe([(0.0325, 0.107), (0.027, 0.119), (0.0265, 0.122), (0.0245, 0.122), (0.024, 0.117), (0, 0.117)], 'Steel', STEEL, seg=24, caps=False); m.box((0, -0.006, 0.1185), (0.012, 0.02, 0.0015), 'Steel', STEEL, bevel=0.0005, seg=1)
    m.place = keep


def Chips(m, c, rot):
    """A bag lying on its back, open at one end."""
    keep, m.place = m.place, m.place @ at(c, rot)
    n, W, L = 10, 0.20, 0.29
    for side, name in ((1, 'Chips0'), (-1, 'Chips1')):
        u0, v0, u1, v1 = cell(name)
        bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv'); g = []
        for j in range(n + 1):
            for i in range(n + 1):
                u, v = i / n, j / n; puff = (1 - (2 * u - 1) ** 4) * (1 - (2 * v - 1) ** 6)
                z = 0.036 + side * 0.033 * puff + 0.004 * math.sin(i * 2.7 + j * 1.9) * puff
                g.append((bm.verts.new(((u - 0.5) * W * (1 - 0.05 * puff), (v - 0.5) * L, max(z, 0.002) if j not in (0, n) else 0.03)), (u0 + (u1 - u0) * u, v0 + (v1 - v0) * v)))
        for j in range(n):
            for i in range(n):
                q = [g[j * (n + 1) + i], g[j * (n + 1) + i + 1], g[(j + 1) * (n + 1) + i + 1], g[(j + 1) * (n + 1) + i]]
                if side < 0: q.reverse()
                f = bm.faces.new([v for v, _ in q])
                for l, (_, uv) in zip(f.loops, q): l[lay].uv = uv
        m.add(bm, 'Decal', (1, 1, 1), smooth=80, uv='own')
    r = random.Random(2)
    for k in range(9): a, d = r.uniform(-0.9, 0.9), r.uniform(0.02, 0.13); m.slab([(0.022, 0), (-0.012, 0.019), (-0.012, -0.019)], 0.0025, 'Plastic', '#eea83a', m=at((math.sin(a) * d, L / 2 + math.cos(a) * d, 0.005 + 0.003 * (k % 3)), (r.uniform(-9, 9), r.uniform(-9, 9), r.uniform(0, 360))))
    m.place = keep


popped = {}


def kernel(m, c, r, seed, old=0.0, faces=220, lies=False):
    """One popped piece: a few puffs grown out of each other, brown where they meet. old: how far it's gone yellow. lies: on the floor, wherever c is."""
    kind = seed % 9
    if (kind, faces) not in popped:
        q = random.Random(kind + 40); puffs = []
        while len(puffs) < 6:  # well apart
            d = Vector([q.gauss(0, 1) for _ in range(3)]).normalized()
            if all(d.dot(e) < 0.45 for e, _, _ in puffs): puffs.append((d, q.uniform(0.44, 0.64), q.uniform(0.42, 0.56)))
        bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=4, radius=1)
        for v in bm.verts:
            d = v.co.normalized(); far = 0.40
            for e, out, size in puffs:  # how far that way the puff reaches
                b = d.dot(e) * out; under = size * size - out * out + b * b
                if under > 0 and b > 0: far = max(far, b + math.sqrt(under))
            v.co = d * far
        me = bpy.data.meshes.new('kernel'); bm.to_mesh(me); bm.free(); o = kit.temp(me); few = o.modifiers.new('few', 'DECIMATE'); few.ratio = faces / len(me.polygons); me = kit.evaluated(o)
        popped[kind, faces] = [tuple(v.co) for v in me.vertices], [tuple(f.vertices) for f in me.polygons]; bpy.data.meshes.remove(me)
    vs, fs = popped[kind, faces]; q = random.Random(seed); bm = bmesh.new(); vs = [bm.verts.new(v) for v in vs]
    for f in fs: bm.faces.new([vs[i] for i in f])
    rot = [q.uniform(0, 360) for _ in range(3)]
    if lies: turned = at((0, 0, 0), rot, r); c = (c[0], c[1], -min((turned @ v.co).z for v in bm.verts))
    since = count(m, 'Rubber'); m.add(bm, 'Rubber', WHITE, at(c, rot, r), smooth=80); c = m.place @ Vector(c); husk = Vector([q.gauss(0, 1) for _ in range(3)]).normalized()
    white, butter, brown = (Vector(rgb(x)) for x in ('#fbf1d6', '#efbf55', '#96571f'))
    def paint(p, mid, _):
        d = p - c; t = min(1, max(0, (d.length / r - 0.55) / 0.40)); col = butter.lerp(white, t * (2 - t) * (1 - old)); return tuple(col.lerp(brown, max(0, 0.8 - t * 1.5) if d.normalized().dot(husk) > 0.3 else 0))
    repaint(m, 'Rubber', since, paint)


def Popcorn():
    """A striped carton, heaped, and what fell out of it."""
    m = Model('Popcorn'); r = random.Random(12); low, up, H, n = 0.049, 0.071, 0.165, 7; slant = math.hypot(up - low, H); lean = math.degrees(math.atan2(up - low, H))
    for s in range(4):
        keep, m.place = m.place, m.place @ turn(z=90 * s) @ move(0, -low, 0) @ turn(x=90 + lean)  # its own x along the side, y up it, z out of it
        for k in range(n):
            a, b = 2 * k / n - 1, 2 * (k + 1) / n - 1; mid, half = (a + b) / 2 * up, up / n
            top = [(mid + half * math.cos(q), slant + 0.011 * math.sin(q)) for q in (i * math.pi / 8 for i in range(9))]
            m.slab([(a * low, 0), (b * low, 0)] + top, 0.0014, 'Rubber', '#c8281e' if k % 2 == 0 else '#f6efdd', m=move(0, 0, -0.0014))
        if s % 2 == 0:
            bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv'); u0, v0, u1, v1 = cell('Popcorn'); e = 32; f = bm.faces.new([bm.verts.new((math.cos(i * 2 * math.pi / e) * 0.050, 0.088 + math.sin(i * 2 * math.pi / e) * 0.027, 0.0012)) for i in range(e)])
            for l in f.loops: l[lay].uv = (u0 + (u1 - u0) * (0.5 + l.vert.co.x / 0.105), v0 + (v1 - v0) * (0.5 + (l.vert.co.y - 0.088) / 0.0565))
            m.add(bm, 'Decal', (1, 1, 1), smooth=1, uv='own')
        m.place = keep
    m.box((0, 0, 0.002), (low * 2, low * 2, 0.003), 'Rubber', '#f6efdd')
    # The heap: what's underneath only has to close the gaps.
    dome = lambda x, y: H - 0.006 + 0.052 * max(0, 1 - (abs(x) / 0.074) ** 2.4) * max(0, 1 - (abs(y) / 0.074) ** 2.4)
    g = 10; bm = bmesh.new(); v = [[bm.verts.new((x, y, dome(x, y) - 0.019 + 0.003 * math.sin(i * 2.3 + j * 3.1))) for i, x in enumerate(np.linspace(-0.066, 0.066, g + 1))] for j, y in enumerate(np.linspace(-0.066, 0.066, g + 1))]
    for j in range(g):
        for i in range(g): bm.faces.new((v[j][i], v[j][i + 1], v[j + 1][i + 1], v[j + 1][i]))
    m.add(bm, 'Rubber', '#c4924a', smooth=80)
    put = []
    for _ in range(4000):
        x, y, size = r.uniform(-0.059, 0.059), r.uniform(-0.059, 0.059), r.uniform(0.0150, 0.0185); p = Vector((x, y, dome(x, y) + r.uniform(-0.002, 0.004)))
        if all((p - o).length > (size + s) * 0.55 for o, s in put): put.append((p, size))
    for p, size in ((Vector((0.012, -0.006, 0.226)), 0.0185), (Vector((-0.017, 0.012, 0.223)), 0.017), (Vector((0.066, 0.022, 0.189)), 0.016), (Vector((-0.024, -0.066, 0.190)), 0.0165)): put.append((p, size))  # on top, and about to fall
    for i, (p, size) in enumerate(put): kernel(m, p, size, 100 + i, r.choice((0, 0, 0.15, 0.45)))
    for i, (x, y) in enumerate(((0.071, -0.159), (-0.134, -0.051), (0.141, -0.001), (-0.116, 0.052), (0.150, -0.064), (0.115, -0.112), (0.095, 0.107), (0.013, -0.153), (0.158, 0.060))): kernel(m, (x, y, 0), 0.0145 + 0.0012 * (i % 3), 300 + i, (i % 3) * 0.15, lies=True)
    return m


def litter(name):
    """What lies about on the rug and around it: (0, 0, 0) is the middle of it, on whatever it lies on. Where each goes is in Floor.cs."""
    if name == 'Pizza': return PizzaBox()
    if name == 'Popcorn': return Popcorn()
    m = Model(name)
    if name == 'Cup': m.merge(stored('Popcorn', only=lambda p: p[0] < -0.02), move(0.096, 0, 0))  # it came with a popcorn of its own
    elif name in ('Cola', 'Lime'): can(m, name, (0, 0, 0))
    elif name == 'Empty': can(m, 'Cola', (0, 0.061, 0.0325), (90, 0, 0))
    elif name == 'Chips': Chips(m, (0, -0.061, 0), (0, 0, 0))
    elif name == 'Tapes':
        for k in range(3): m.place = turn(z=(4, -6, 14)[k]) @ move(-0.0935, -0.052, 0.0142 + 0.0278 * k); tape(m, 9 + k * 4, (0, 0, 0), (0, 90, 0))
    elif name in ('Mag', 'Mags'):
        for k, (g, x, y, a) in enumerate(((2, 0, 0, 0),) if name == 'Mag' else ((0, 0.05, -0.01, 24), (1, -0.05, 0.005, -14))):
            m.box((x, y, 0.004 + 0.007 * k), (0.21, 0.28, 0.006), 'Gloss', WHITE, rot=(0, 0, a)); picture(m, 'Mag%d' % g, (x, y, 0.0075 + 0.007 * k), 0.208, 0.278, rot=(-90, 0, a))
    else: cartridge(m, (0, -0.033, 0.009), (-90, 0, 0), {'CartGrey': '#8d8a86', 'CartBlack': '#3a3a42'}[name])
    return m


def Sneakers(m, c, a, col, trim):
    for s, da in ((-1, -6), (1, 9)):
        keep, m.place = m.place, m.place @ at(c, (0, 0, a)) @ move(s * 0.055, 0.03 * s, 0) @ turn(z=da)
        m.slab(rounded(0.082, 0.21, 0.04, 5), 0.022, 'Rubber', WHITE, bevel=0.004); m.blob([((0, 0.035, 0.05), (0.036, 0.062, 0.05)), ((0, -0.04, 0.036), (0.036, 0.06, 0.03))], 'Cloth', col, voxel=0.009, smooth=3, faces=500)
        m.ring((0, 0.042, 0.09), 0.026, 0.007, 'Cloth', trim, seg=16, sides=6)
        for k in range(3): m.box((0, -0.012 - k * 0.017, 0.073 - k * 0.006), (0.045, 0.005, 0.004), 'Cloth', WHITE, rot=(20, 0, 0))
        m.place = keep


def cushion(m, c, rot, col, trim, s=0.36):
    keep, m.place = m.place, m.place @ at(c, rot); n = 12; bm = bmesh.new(); sides = []
    for side in (1, -1):
        g = []
        for j in range(n + 1):
            for i in range(n + 1):
                u, v = i / n * 2 - 1, j / n * 2 - 1; p = (1 - u ** 4) * (1 - v ** 4)
                g.append(bm.verts.new((u * s / 2 * (1 - 0.09 * (1 - v * v)), v * s / 2 * (1 - 0.09 * (1 - u * u)), side * 0.075 * p ** 0.6)))
        for j in range(n):
            for i in range(n): q = [g[j * (n + 1) + i], g[j * (n + 1) + i + 1], g[(j + 1) * (n + 1) + i + 1], g[(j + 1) * (n + 1) + i]]; bm.faces.new(q if side > 0 else q[::-1])
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    m.add(bm, 'Cloth', col, smooth=80)
    e = [(-1, -1), (1, -1), (1, 1), (-1, 1), (-1, -1)]
    for (x0, y0), (x1, y1) in zip(e, e[1:]):
        pts = [(x0 + (x1 - x0) * t / 6, y0 + (y1 - y0) * t / 6) for t in range(7)]; m.tube([(u * s / 2 * (1 - 0.09 * (1 - v * v)), v * s / 2 * (1 - 0.09 * (1 - u * u)), 0) for u, v in pts], 0.005, 'Cloth', trim, seg=6)
    m.place = keep


def Couch():
    """From storage, with a quilt over its back and cushions."""
    m = Model('Couch'); m.merge(stored('Sofa'), Matrix.Identity(4))
    n, k, W = 26, 12, 1.12
    path = [Vector((0, y, z)) for y, z in ((0.125, 0.60), (0.155, 0.72), (0.185, 0.86), (0.215, 0.965), (0.27, 1.045), (0.36, 1.05), (0.45, 1.035), (0.505, 0.96), (0.515, 0.80), (0.517, 0.62), (0.517, 0.46))]
    way, _ = kit.spline(path, [1] * len(path), 3); length = [0]
    for a, b in zip(way, way[1:]): length.append(length[-1] + (b - a).length)
    bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv'); rows = []
    for j, p in enumerate(way):
        t = length[j] / length[-1]; d = (way[min(j + 1, len(way) - 1)] - way[max(0, j - 1)]).normalized(); nrm = Vector((0, -d.z, d.y))
        if nrm.dot(Vector((0, -0.2, 1))) < 0 and j < 12: nrm = -nrm
        row = []
        for i in range(n + 1):
            u = i / n; fold = 0.007 * math.sin(u * 23 + t * 2) * (abs(t - 0.5) * 2) + 0.004 * math.sin(u * 51)
            q = p + nrm * (0.012 + fold); row.append((bm.verts.new((0.32 + (u - 0.5) * W + 0.02 * math.sin(t * 9), q.y, q.z + (0.02 * math.sin(u * 7) if j in (0, len(way) - 1) else 0))), (u * 1.0, t * 0.92)))
        rows.append(row)
    for a, b in zip(rows, rows[1:]):
        for i in range(n):
            q = [a[i], a[i + 1], b[i + 1], b[i]]; f = bm.faces.new([v for v, _ in q])
            for l, (_, uv) in zip(f.loops, q): l[lay].uv = uv
    m.add(bm, 'Quilt', (1, 1, 1), smooth=80, uv='own')
    cushion(m, (-0.74, 0.08, 0.64), (-72, 0, 14), '#1f7f7a', '#e0a93a'); cushion(m, (0.80, 0.06, 0.63), (-70, 0, -22), '#c98f2c', '#7a2f2a', 0.33)
    return m


def Beanbag():
    m = Model('Beanbag'); m.merge(stored('BeanBag', {'Cloth': ('Cloth', None)}), Matrix.Identity(4))
    return m


def Trophies():
    """The board over the couch. What stands on it is won: see Locker.Cups."""
    m = Model('TrophyShelf'); W = 1.72
    m.box((0, 0.075, 0), (W, 0.17, 0.026), 'Wood', '#8d5a33', bevel=0.005)
    for x in (-0.62, 0.62): m.tube([(x, 0.15, -0.13), (x, 0.13, -0.05), (x, 0.03, -0.018)], 0.009, 'Steel', BRASS, seg=8, smooth_path=5); m.box((x, 0.157, -0.07), (0.022, 0.006, 0.14), 'Steel', BRASS, bevel=0.002, seg=1)
    for k in range(8): m.box((-0.735 + k * 0.21, -0.0115, 0), (0.075, 0.003, 0.015), 'Steel', BRASS)
    return m
