"""What the living room is arranged round: the fireplace, the loveseat, the tables, and what's on them. Everything stands at (0, 0) and faces -y."""
from base import *
import random
from stored import stored

GREEN = '#1f6f6a'  # both couches


def puff(m, c, s, mat, col, r=0.05, bulge=(0, 0, 0), rot=(0, 0, 0), n=14):
    """Upholstery: a box with rounded edges whose sides swell. s: its size, bulge: how far each pair of sides does."""
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=2); bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=n, use_grid_fill=True); h = [q / 2 for q in s]; r = min(r, *(q * 0.98 for q in h))
    for v in bm.verts:
        u = v.co.copy(); p = Vector([math.copysign(abs(u[i]) ** 0.8, u[i]) * h[i] for i in range(3)]); core = Vector([max(-h[i] + r, min(h[i] - r, p[i])) for i in range(3)]); d = p - core
        if d.length > 1e-6: p = core + d.normalized() * r
        for i in range(3):
            j, k = (i + 1) % 3, (i + 2) % 3; p[i] += u[i] * bulge[i] * (1 - u[j] ** 2) * (1 - u[k] ** 2)
        v.co = p
    m.add(bm, mat, col, at(c, rot), smooth=80)


def Loveseat(seats=2, col=GREEN, trim=None, cushions=((-0.42, '#e0a93a', -8), (0.42, '#a8432f', 8)), wide=0.62):
    """To go with the couch: as deep, and you sit as high (Floor.CouchHeight)."""
    m = Model('Loveseat'); W = seats * wide; A = 0.19; trim = trim or shade(col, 0.8)
    for x in (-1, 1):
        for y in (-0.33, 0.33): m.lathe([(0.018, 0), (0.030, 0.10), (0, 0.10)], 'Wood', '#4e2f1d', c=(x * (W / 2 + 0.08), y, 0), seg=16)
        puff(m, (x * (W / 2 + A / 2), -0.01, 0.35), (A, 0.80, 0.52), 'Cloth', col, 0.075, (0.012, 0.01, 0.012))
        m.ring((x * (W / 2 + A / 2), -0.412, 0.50), 0.055, 0.005, 'Cloth', trim, rot=(90, 0, 0), seg=30, sides=6)
    puff(m, (0, 0, 0.25), (W + 0.06, 0.76, 0.30), 'Cloth', shade(col, 0.92), 0.03)
    puff(m, (0, 0.33, 0.55), (W + 0.10, 0.20, 0.82), 'Cloth', col, 0.08, (0, 0.02, 0.01), (-7, 0, 0))
    for i in range(seats):
        x = (i - (seats - 1) / 2) * wide
        puff(m, (x, -0.075, 0.465), (wide - 0.012, 0.66, 0.165), 'Cloth', shade(col, 1.06), 0.05, (0, 0.012, 0.022)); puff(m, (x, 0.185, 0.735), (wide - 0.02, 0.17, 0.46), 'Cloth', shade(col, 1.04), 0.07, (0, 0.035, 0.01), (-10, 0, 0))
    for x, c, a in cushions: puff(m, (x, 0.06, 0.70), (0.36, 0.11, 0.34), 'Cloth', c, 0.05, (0, 0.03, 0), (-16, a, a * 0.8))
    return m


def CoffeeTable(r=0.38):
    """Low and round, on splayed legs, with a shelf under it."""
    m = Model('CoffeeTable'); wood, top = '#7a4a28', '#8f5a34'
    m.lathe([(0, 0.365), (r - 0.03, 0.365), (r, 0.38), (r, 0.395), (r - 0.012, 0.405), (0, 0.405)], 'Wood', top, seg=56); m.lathe([(0, 0.13), (r * 0.72, 0.13), (r * 0.72, 0.15), (0, 0.15)], 'Wood', wood, seg=48)
    for k in range(4): a = math.pi / 4 + k * math.pi / 2; m.tube([(r * 0.62 * math.cos(a), r * 0.62 * math.sin(a), 0.37), (r * 0.80 * math.cos(a), r * 0.80 * math.sin(a), 0)], 0.021, 'Wood', wood, seg=14)
    return m


def SofaTable(w=1.6):
    """Long and narrow, for behind the couch: its back is all that you'd see of that from the hallway."""
    m = Model('SofaTable'); d, h = 0.30, 0.76; wood, top = '#6b4326', '#8f5a34'
    m.box((0, 0, h - 0.016), (w, d, 0.032), 'Wood', top, bevel=0.008, seg=3); m.box((0, 0, h - 0.085), (w - 0.07, d - 0.05, 0.11), 'Wood', wood, bevel=0.004); m.box((0, 0, 0.16), (w - 0.07, d - 0.04, 0.022), 'Wood', wood, bevel=0.004)
    for x in (-1, 1):
        for y in (-1, 1): m.box((x * (w / 2 - 0.045), y * (d / 2 - 0.035), h / 2 - 0.015), (0.045, 0.045, h - 0.03), 'Wood', wood, bevel=0.007)
    for x in (-w / 3 + 0.01, 0, w / 3 - 0.01): m.box((x, -d / 2 + 0.022, h - 0.085), (w / 3 - 0.06, 0.012, 0.082), 'Wood', shade(top, 0.95), bevel=0.004); m.ball((x, -d / 2 + 0.008, h - 0.085), 0.012, 'Steel', BRASS, seg=14)
    r = random.Random(4); x = -w / 2 + 0.12
    while x < -0.12:
        t = r.uniform(0.022, 0.05); q = r.uniform(0.21, 0.30); m.box((x + t / 2, -0.01, 0.172 + q / 2), (t - 0.002, 0.18, q), 'Leather', r.choice(['#7a2f2a', '#28507a', '#3d6b43', '#c99a3a', '#5a3f7a', '#d9d0b8', '#a8552e']), bevel=0.003, seg=1); x += t
    for x, c in ((0.17, '#b98650'), (w / 2 - 0.22, '#a87440')):  # baskets
        m.box((x, 0, 0.29), (0.36, 0.23, 0.23), 'Cloth', c, bevel=0.03, seg=3); m.box((x, 0, 0.402), (0.375, 0.245, 0.022), 'Cloth', shade(c, 0.8), bevel=0.009); m.box((x, -0.12, 0.33), (0.09, 0.012, 0.03), 'Cloth', INK, bevel=0.01)
    return m


def TableLamp(col='#1f7a80'):
    """It's switched with the lamps: that's what the alpha is for."""
    m = Model('Lamp'); m.lathe([(0.075, 0), (0.078, 0.012), (0.03, 0.03), (0.05, 0.07), (0.072, 0.13), (0.055, 0.20), (0.022, 0.245), (0.018, 0.27), (0, 0.27)], 'Gloss', col, seg=36); m.cyl((0, 0, 0.30), 0.008, 0.08, 'Steel', BRASS)
    shape = [(0.165, 0.29), (0.115, 0.50)]; m.lathe(shape, 'Shade', '#efdcb8', seg=40, caps=False, alpha=0.35); m.lathe([(r - 0.002, z) for r, z in shape][::-1], 'Shade', '#efdcb8', seg=40, caps=False, alpha=0.35); m.ball((0, 0, 0.37), 0.03, 'Glow', '#ffd9a0', seg=14, alpha=0.35); return m


def Framed(name, w, h, col='#3a2417', mount='#f2ecdc'):
    m = Model('Framed'); m.box((0, 0.006, 0), (w + 0.10, 0.024, h + 0.10), 'Wood', col, bevel=0.007); m.box((0, -0.0055, 0), (w + 0.045, 0.004, h + 0.045), 'Paint', mount, bevel=0.001, seg=1); picture(m, name, (0, -0.0085, 0), w, h); return m


# --- the game's name in neon, on the chimney. Every letter is strokes of glass on a height of 1: how wide it is, and where they go. Picked from Mockups/NeonSign.
def arc(x, y, r, a, b, n=10): return [(x + r * math.cos(math.radians(a + (b - a) * i / n)), y + r * math.sin(math.radians(a + (b - a) * i / n))) for i in range(n + 1)]


LETTERS = {
    'T': (0.70, [[(0, 1), (0.70, 1)], [(0.35, 0.93), (0.35, 0)]]),
    'H': (0.66, [[(0, 1), (0, 0)], [(0.66, 1), (0.66, 0)], [(0.07, 0.5), (0.59, 0.5)]]),
    'A': (0.76, [[(0, 0), (0.36, 0.97), (0.38, 1), (0.40, 0.97), (0.76, 0)], [(0.20, 0.34), (0.56, 0.34)]]),
    'D': (0.66, [[(0, 0), (0, 1), (0.30, 1)] + arc(0.30, 0.64, 0.36, 90, 0) + arc(0.30, 0.36, 0.36, 0, -90) + [(0.05, 0)]]),
    'I': (0.0, [[(0, 1), (0, 0)]]),
    'N': (0.68, [[(0, 0), (0, 1), (0.68, 0), (0.68, 1)]]),
    "'": (0.02, [[(0.02, 1), (0, 0.76)]]),
    'C': (0.64, [arc(0.34, 0.66, 0.34, 20, 180) + arc(0.34, 0.34, 0.34, 180, 340)]),
    'O': (0.70, [arc(0.35, 0.65, 0.35, 85, 180) + arc(0.35, 0.35, 0.35, 180, 360) + arc(0.35, 0.65, 0.35, 0, 75)]),
    'U': (0.66, [[(0, 1)] + arc(0.33, 0.33, 0.33, 180, 360) + [(0.66, 1)]]),
}
NAME = ('THAT', '#ff5a4a', (1.0, 0.30, 0.22)), ("DIDN'T", '#4ad0ff', (0.30, 0.75, 1.0)), ('COUNT', '#ff5a4a', (1.0, 0.30, 0.22))  # what it says, what colour, and what light that gives
NAME_WIDE, NAME_LOW, NAME_GAP, OFF = 0.94, 1.625, 0.066, 0.045  # every line is that wide; how high up the lowest starts, what's between two, and how far off the bricks the glass is


def lines():
    """From the lowest line up: (words, colour, light, how high it starts, how tall its letters are)."""
    y, out = NAME_LOW, []
    for words, tone, glow in reversed(NAME): tall = NAME_WIDE / (sum(LETTERS[c][0] for c in words) + 0.24 * (len(words) - 1)); out.append((words, tone, glow, y, tall)); y += tall + NAME_GAP
    return out


def bent(s, r=0.018):
    """Glass has no sharp corners."""
    s = [Vector(p) for p in s]; out = [s[0]]
    for a, b, c in zip(s, s[1:], s[2:]):
        u, v = a - b, c - b
        if min(u.length, v.length) < 1e-6 or u.angle(v) > math.radians(150): out.append(b); continue
        p, q = b + u.normalized() * min(r, u.length / 2), b + v.normalized() * min(r, v.length / 2); out += [p * (1 - t) ** 2 + b * 2 * t * (1 - t) + q * t * t for t in (0, 0.25, 0.5, 0.75, 1)]
    return out + [s[-1]]


def Sign():
    """The bricks are at y = 0, and z is the room's."""
    m = Model('Sign'); r = 0.0125
    for words, tone, _, y, tall in lines():
        x = -NAME_WIDE / 2
        for c in words:
            wide, strokes = LETTERS[c]
            for s in strokes:
                s = bent([(x + a * tall, y + b * tall) for a, b in s]); m.tube([(a, -OFF, b) for a, b in s], r, 'Glow', tone, seg=8, alpha=0.0)
                for a, b in (s[0], s[-1]): m.cyl((a, -OFF / 2, b), r * 1.25, OFF + 0.012, 'Plastic', INK, seg=10, rot=(90, 0, 0))
            x += (wide + 0.24) * tall
    m.tube([(0.42, -0.006, NAME_LOW), (0.432, -0.006, 1.47), (0.42, -0.006, 1.32)], 0.004, 'Plastic', INK, seg=6, smooth_path=4)
    return m


def neon(place):
    """What the sign lights up, as nook.neon(). place: where it hangs."""
    return [(place @ Vector((x, -0.30, y + tall / 2)), 1.5, 0.12, glow) for _, _, glow, y, tall in lines() for x in (-0.24, 0.24)]


def Oval(W, D, tones):
    """A braided rug, in rings. W, D: from edge to edge."""
    m = Model('Rug'); n = len(tones); keep, m.place = m.place, scale(W / 2, D / 2, 1); z = 0.0145
    m.lathe([(1.0, 0), (1.0, z - 0.003), (0.985, z)], 'Cloth', tones[-1], seg=90, caps=False)
    for i, c in enumerate(tones): m.lathe([((i + 1) / n - (0.015 if i == n - 1 else 0), z), ((i + 0.5) / n, z + 0.003), (max(i / n, 1e-4), z)], 'Cloth', c, seg=90, caps=False)
    m.place = keep; return m


def Fireplace(tall=TALL):
    """Red brick up to the ceiling, a mantel, and a fire. Its back is at y = 0."""
    m = Model('Fireplace'); keep_ = m.part; r = random.Random(6); mortar = '#8d7f70'; W, H, D = 1.56, 1.16, 0.34; ow, oh = 0.74, 0.70; bh, bw, g = 0.066, 0.205, 0.009
    m.box((0, -0.27, 0.035), (W + 0.16, 0.60, 0.07), 'Stone', '#8f8a84', bevel=0.012)
    def bricks(x0, x1, z0, z1, y, deep, hole=None, side=False):
        z, row = z0, 0
        while z + bh < z1 + 0.02:
            x = x0 - (bw / 2 if row % 2 else 0)
            while x < x1 - 0.01:
                a, b = max(x, x0), min(x + bw - g, x1)
                if b - a > 0.03:
                    spans = [(a, b)]
                    if hole and z < hole[1]: spans = [s for s in ((a, min(b, -hole[0] / 2)), (max(a, hole[0] / 2), b)) if s[1] - s[0] > 0.025]
                    for p, q in spans: m.box(((p + q) / 2, y - r.uniform(0, 0.005), z + bh / 2), (q - p, deep, bh - g), 'Stone', shade(r.choice(['#a8482f', '#9a3f2a', '#b4553a', '#8a3a28', '#a34a34']), r.uniform(0.9, 1.1)), bevel=0.005, seg=1)
                x += bw
            z += bh; row += 1
    for s in (-1, 1): m.box((s * (ow / 2 + (W - ow) / 4), -D / 2, 0.07 + H / 2), ((W - ow) / 2 - 0.012, D - 0.02, H), 'Stone', mortar)
    m.box((0, -D / 2, 0.07 + oh + (H - oh) / 2), (ow, D - 0.02, H - oh), 'Stone', mortar); bricks(-W / 2, W / 2, 0.07, 0.07 + H, -D + 0.012, 0.03, (ow, 0.07 + oh))
    for s in (-1, 1):  # its sides
        keep, m.place = m.place, m.place @ move(s * (W / 2 - 0.012), -D / 2, 0) @ turn(z=90 * s); bricks(-D / 2 + 0.01, D / 2, 0.07, 0.07 + H, 0.0, 0.03); m.place = keep
    m.box((0, -0.02, 0.07 + oh / 2), (ow, 0.03, oh), 'Stone', '#1c1714'); [m.box((s * (ow / 2 + 0.002), -D / 2, 0.07 + oh / 2), (0.02, D - 0.05, oh), 'Stone', '#2a201b') for s in (-1, 1)]
    top = 0.07 + H; m.box((0, -D / 2 - 0.035, top + 0.045), (W + 0.18, D + 0.09, 0.085), 'Wood', '#6b4326', bevel=0.012, seg=3); m.box((0, -D / 2 - 0.01, top - 0.012), (W + 0.06, D + 0.04, 0.04), 'Wood', '#5a371f', bevel=0.008)
    m.box((0, -0.11, (top + 0.08 + tall) / 2), (1.18, 0.20, tall - top - 0.08), 'Stone', mortar); bricks(-0.60, 0.60, top + 0.09, tall - 0.01, -0.215, 0.03)
    for s in (-1, 1): keep, m.place = m.place, m.place @ move(s * 0.59, -0.115, 0) @ turn(z=90 * s); bricks(-0.10, 0.11, top + 0.09, tall - 0.01, 0.0, 0.03); m.place = keep
    # Grate, logs and flames.
    for x in (-0.2, 0, 0.2): m.box((x, -0.18, 0.115), (0.016, 0.22, 0.016), 'Plastic', INK); m.box((x, -0.29, 0.15), (0.016, 0.016, 0.09), 'Plastic', INK)
    for p, a, c in (((0, -0.22, 0.155), 4, '#4a2d1b'), ((0.02, -0.13, 0.155), -5, '#5a3822'), ((-0.02, -0.17, 0.225), 11, '#3a2417')): m.cyl(p, 0.043, 0.46, 'Wood', c, rot=(0, 90, a), seg=14, bevel=0.006)
    m.part = 'Fire'  # the game lets it flicker: see DenRoom.cs
    for x, y, h, w, c in ((-0.14, -0.15, 0.27, 0.060, '#b84c05'), (0.0, -0.14, 0.38, 0.080, '#c05406'), (0.13, -0.15, 0.29, 0.060, '#b84c05'), (-0.07, -0.19, 0.21, 0.042, '#d07a0c'), (0.05, -0.20, 0.25, 0.046, '#d4820e'), (0.20, -0.15, 0.17, 0.040, '#ae4204'), (-0.21, -0.15, 0.16, 0.040, '#ae4204'), (0.01, -0.23, 0.13, 0.030, '#e6b030')):
        way = [Vector((x + 0.022 * math.sin(k * 0.8 + x * 30) * k / 10, y, 0.19 + h * k / 10)) for k in range(11)]; fat = [w * (0.55, 0.85, 1.0, 0.98, 0.86, 0.70, 0.52, 0.36, 0.22, 0.10, 0.02)[k] for k in range(11)]
        for k in range(10): m.cyl((way[k] + way[k + 1]) / 2, fat[k], (way[k + 1] - way[k]).length * 1.01, 'Glow', c, r2=fat[k + 1], seg=10, alpha=0.0)
    m.part = keep_
    for x in (0.60, 0.65): m.tube([(x, -0.40, 0.09), (x, -0.40, 0.72)], 0.006, 'Steel', BRASS, seg=8)
    return m


def Mantel():
    """What stands on the mantelpiece, from its middle: candles, a globe and two photos."""
    m = Model('Mantel'); h = 0.0
    for x, t, c in ((-0.70, 0.17, '#e8dfc8'), (-0.60, 0.11, '#a8432f'), (0.68, 0.14, '#e8dfc8')):  # candles
        m.lathe([(0.045, 0), (0.048, 0.008), (0.020, 0.018), (0.020, 0.03), (0, 0.03)], 'Steel', BRASS, c=(x, -0.02, h), seg=20); m.cyl((x, -0.02, h + 0.03 + t / 2), 0.016, t, 'Plastic', c, seg=16, bevel=0.003)
        m.lathe([(0.004, 0), (0.0085, 0.012), (0.005, 0.03), (0, 0.042)], 'Glow', '#ffb24a', c=(x, -0.02, h + 0.034 + t), seg=10, alpha=0.0)
    m.lathe([(0.07, 0), (0.072, 0.012), (0.02, 0.03), (0.012, 0.06), (0, 0.06)], 'Wood', '#6b4326', c=(-0.36, 0, h), seg=24); m.ball((-0.36, 0, h + 0.155), 0.095, 'Gloss', '#2f6fa0', seg=26)
    for a, e, s in ((20, 30, 0.05), (60, 5, 0.04), (110, 35, 0.045), (150, -20, 0.05), (230, 20, 0.055), (290, -25, 0.045), (330, 40, 0.035), (255, -5, 0.04)):  # land
        d = Vector((math.cos(math.radians(a)) * math.cos(math.radians(e)), math.sin(math.radians(a)) * math.cos(math.radians(e)), math.sin(math.radians(e)))); m.ball(Vector((-0.36, 0, h + 0.155)) + d * 0.071, (s * 0.62, s * 0.62, s * 0.55), 'Paint', '#5f8f4a', seg=12)
    m.ring((-0.36, 0, h + 0.155), 0.106, 0.004, 'Steel', BRASS, rot=(90, 0, 25), seg=40, sides=6)
    for x, a, c in ((0.33, -9, '#c99a3a'), (0.47, 7, '#7a2f2a')):  # two photos of the family, on stands
        m.box((x, 0.0, h + 0.075), (0.115, 0.012, 0.15), 'Wood', c, bevel=0.004, rot=(-9, 0, a)); m.box((x + 0.0068 * math.sin(math.radians(a)), -0.0068, h + 0.075), (0.088, 0.002, 0.122), 'Paint', '#efe7d2', bevel=0.0006, seg=1, rot=(-9, 0, a))
    return m


def OnTable():
    """On the long table behind the couch: the lamp, a plant and a bowl for the keys. The phone goes along too, see room.py."""
    m = Model('OnTable'); m.merge(TableLamp(), move(-0.60, 0, 0.76)); m.merge(small(plant_(), 0.42), move(0.62, 0, 0.76))
    m.lathe([(0.04, 0), (0.085, 0.035), (0.09, 0.045), (0.08, 0.038), (0.03, 0.010), (0, 0.010)], 'Gloss', '#c0563a', c=(0.33, -0.03, 0.76), seg=30)
    for k in range(3): m.ring((0.32 + 0.02 * k, -0.03, 0.785 + 0.004 * k), 0.016, 0.0025, 'Steel', '#b9bcc0', rot=(20 * k, 15, 40 * k), seg=16, sides=5)
    return m


def plant_():
    from stored import plant
    return plant()


def small(m, k): out = Model('small'); out.merge(m, scale(k)); return out
