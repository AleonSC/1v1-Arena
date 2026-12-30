"""Winter Palace: through the gardens at dawn, past statues, clipped hedges and a colonnade, and in between the wings of the palace itself.
Built like the canal (canal.py), out of the same pieces where they fit; its own are here.
"""
import canal
from canal import *
from canal import _box

COURT = 790.0                         # the golden gate, and behind it the palace
WALLS = 16.0                          # how far its walls are from the middle of the ice
SPANS, END = (332.0, 690.0), 1011.0
MARBLE, MARBLE2, GOLD, ICE_ = '#d9d5cc', '#c3beb4', '#d8a53a', '#a9cfe2'
WALL, WALL2 = '#6fa6cc', '#5d93ba'
LEAF, LEAF2 = '#2c4036', '#37503f'
WHITE_STONE = ('Paint', '#cfcac0', '#dcd8ce', '#aaa59b')


def up(s): return STREET


# ---------------------------------------------------------------- the grounds

def grounds(m):
    for side in (-1, 1):
        s = FIRST
        while s < LAST - 1:
            e = min(s + STRETCH, LAST); m.part = part(s)
            m.sweep(lambda q: heaped(q, side), s, e, 1.25, 'Snow', SNOW, side)
            m.sweep(lambda q: [(5.20, 0.0), (5.20, STREET - 0.30)], s, e, 1.5, 'Stone', '#a7a29a', side)
            m.sweep(lambda q: [(5.10, STREET - 0.30), (5.08, STREET - 0.10), (5.10, STREET + 0.03), (5.85, STREET + 0.03), (5.85, STREET)], s, e, 2, 'Stone', MARBLE2, side, smooth=20)
            m.sweep(lambda q: [(5.15, STREET + 0.03), (5.24, STREET + 0.12 + 0.02 * wob(q * 2.2, side)), (5.55, STREET + 0.13), (5.82 + 0.05 * wob(q * 4, 1), STREET + 0.03)], s, e, 2, 'Snow', SNOW, side)
            m.sweep(lambda q: [(5.85, STREET), (8.9, STREET + 0.01)], s, e, 2, 'Paving', '#b3aca4', side)
            m.sweep(lambda q: [(8.5 + 0.25 * wob(q * 1.9, side), STREET + 0.012), (9.1, STREET + 0.10), (10.2, STREET + 0.13 + 0.02 * wob(q, 3)), (13, STREET + 0.12), (18, STREET + 0.10), (26, STREET + 0.08 + 0.05 * wob(q * 0.8, side)), (40, STREET), (70, STREET + 0.1), (120, STREET - 0.1)], s, e, 2.5, 'Snow', SNOW, side)
            s = e
        m.part = part(FIRST)
        m.sweep(lambda q: heaped(FIRST, side), FIRST - 60, FIRST, 20, 'Snow', SNOW, side)
        m.sweep(lambda q: [(5.10, 0), (5.10, STREET + 0.03), (5.85, STREET + 0.03), (9, STREET + 0.1), (120, STREET - 0.1)], FIRST - 160, FIRST, 20, 'Snow', SNOW, side)


def hedge(m, s0, s1, x, w=1.1, h=1.35):
    """Clipped yew, with a loaf of snow on top. x: its side towards the ice."""
    side = 1 if x > 0 else -1; x = abs(x); s = s0
    while s < s1 - 0.1:
        e = min(FIRST + STRETCH * (math.floor((s - FIRST) / STRETCH + 1e-6) + 1), s1); m.part = part(s)
        t = STREET + h
        m.sweep(lambda q: [(x, STREET - 0.05), (x + 0.05, t), (x + w - 0.05, t), (x + w, STREET - 0.05)], s, e, 2.0, 'Twig', LEAF, side, smooth=10)
        m.sweep(lambda q: [(x - 0.03, t - 0.05), (x + 0.02, t + 0.10 + 0.02 * wob(q * 2, 1)), (x + w * 0.3, t + 0.18), (x + w * 0.7, t + 0.18), (x + w - 0.02, t + 0.10), (x + w + 0.03, t - 0.05)], s, e, 1.5, 'Snow', SNOW, side)
        s = e
    for q in (s0, s1):  # its ends
        m.join(_box((0, 0, h / 2), (0.16, w - 0.02, h), 'Twig', LEAF2), stand(q, side * (x + w / 2), STREET, 90), part(q - 0.01))


def cone(tall=3.4, r=0.85):
    m = Model('c'); m.part = 'x'
    m.lathe([(r * 0.9, 0.05), (r, 0.35), (r * 0.55, tall * 0.55), (0.06, tall)], 'Twig', LEAF, seg=11)
    m.lathe([(r * 0.78, tall * 0.36), (r * 0.62, tall * 0.50), (r * 0.60, tall * 0.53)], 'Twig', SNOW, seg=11, caps=False); m.lathe([(r * 0.46, tall * 0.66), (0.12, tall * 0.96), (0, tall * 1.03)], 'Twig', SNOW, seg=9, caps=False)
    return m


def globe(tall=2.3):
    m = Model('g'); m.part = 'x'
    m.box((0, 0, 0.32), (1.0, 1.0, 0.64), 'Paint', MARBLE2, 0.03, 1); m.cyl((0, 0, 0.95), 0.06, 0.8, 'Twig', '#4a3b2e', seg=6); m.ball((0, 0, tall - 0.62), 0.62, 'Twig', LEAF2, seg=12); m.ball((0, 0, tall - 0.42), (0.55, 0.55, 0.48), 'Snow', SNOW, seg=12)
    return m


def urn(k=1.0):
    m = Model('u'); m.part = 'x'
    m.box((0, 0, 0.55), (0.72, 0.72, 1.1), 'Paint', MARBLE); m.box((0, 0, 0.08), (0.90, 0.90, 0.16), 'Paint', MARBLE2); m.box((0, 0, 1.14), (0.88, 0.88, 0.10), 'Paint', MARBLE2)
    m.lathe([(0.24, 1.19), (0.10, 1.30), (0.10, 1.38), (0.34, 1.58), (0.42, 1.88), (0.30, 2.02), (0.32, 2.10), (0.44, 2.16)], 'Paint', MARBLE, seg=14, caps=False); m.ball((0, 0, 2.12), (0.40, 0.40, 0.24), 'Snow', SNOW, seg=12)
    for q in (-1, 1): m.ring((q * 0.42, 0, 1.82), 0.13, 0.03, 'Paint', MARBLE2, seg=8, sides=4, rot=(90, 0, 0))
    return m


def statue(kind):
    """Draped in marble, on a plinth: one looks away, one holds up a lamp, one an arrow, one carries a jar."""
    m = Model('s'); m.part = 'x'
    m.box((0, 0, 0.10), (1.25, 1.25, 0.20), 'Paint', MARBLE2); m.box((0, 0, 0.80), (0.95, 0.95, 1.25), 'Paint', MARBLE); m.box((0, 0, 1.47), (1.18, 1.18, 0.12), 'Paint', MARBLE2)
    z = 1.55; lean = (0.05, -0.04, 0.03, -0.05)[kind]
    body = [((0, 0, z + 0.35), (0.30, 0.26, 0.42)), ((lean, -0.03, z + 0.80), (0.23, 0.20, 0.36)), ((lean * 0.5, 0, z + 1.16), (0.18, 0.14, 0.20)), ((0, -0.02, z + 1.42), (0.21, 0.15, 0.20)), ((0, 0, z + 1.62), (0.07, 0.07, 0.10)), ((lean * -0.6, -0.03, z + 1.80), (0.105, 0.125, 0.145)), ((lean * -0.6, 0.06, z + 1.85), (0.11, 0.10, 0.10)), ((0.16, -0.10, z + 0.12), (0.12, 0.20, 0.12))]
    arms = [[(-0.22, 0, 1.50), (-0.36, -0.10, 1.22), (-0.16, -0.26, 1.10)], [(0.22, 0, 1.50), (0.42, -0.10, 1.70), (0.46, -0.18, 2.02)]] if kind == 1 else [[(-0.22, 0, 1.50), (-0.50, -0.05, 1.52), (-0.82, -0.12, 1.60)], [(0.22, 0, 1.50), (0.36, 0.10, 1.40), (0.12, -0.12, 1.46)]] if kind == 2 else [[(-0.22, 0, 1.50), (-0.38, 0, 1.22), (-0.40, -0.12, 0.96)], [(0.22, 0, 1.50), (0.36, 0.02, 1.76), (0.20, 0.0, 2.02)]] if kind == 3 else [[(-0.22, 0, 1.50), (-0.34, -0.06, 1.20), (-0.08, -0.22, 1.16)], [(0.22, 0, 1.50), (0.34, 0.02, 1.20), (0.30, -0.10, 0.92)]]
    for a in arms:
        for p, q in zip(a, a[1:]):
            for t in (0, 0.33, 0.67, 1): body.append((tuple(p[i] + (q[i] - p[i]) * t + (z if i == 2 else 0) for i in range(3)), (0.072, 0.072, 0.085)))
    m.blob(body, 'Paint', '#e4e0d6', 0.045, 3, 640)
    if kind == 1: m.ball((0.46, -0.20, z + 2.16), 0.10, 'Glow', WARM, seg=8)
    if kind == 2: m.tube([(-0.84, -0.12, z + 0.9), (-1.02, -0.13, z + 1.6), (-0.84, -0.12, z + 2.3)], 0.025, 'Metal', GOLD, seg=4, smooth_path=3)
    if kind == 3: m.lathe([(0.05, 0), (0.17, 0.14), (0.15, 0.30), (0.07, 0.38), (0.10, 0.44)], 'Paint', '#e4e0d6', (0.14, 0, z + 2.0), seg=10)
    m.ball((lean * -0.6, 0.0, z + 1.93), (0.10, 0.11, 0.05), 'Snow', SNOW, seg=8); m.ball((0, 0.02, z + 1.57), (0.24, 0.13, 0.05), 'Snow', SNOW, seg=8); m.box((0, 0, 1.55), (1.05, 1.05, 0.07), 'Snow', SNOW, 0.03, 1)
    return m


def frosted(seed):
    """A tree in the woods beyond: a head of twigs, white all over."""
    r = np.random.default_rng(seed); m = Model('f'); m.part = 'x'; tall = r.uniform(7, 11)
    m.tube([(0, 0, -0.2), (r.normal(0, 0.1), 0, tall * 0.5)], [0.20, 0.10], 'Twig', '#5a5452', seg=5, caps=False)
    for i in range(6):
        k = r.uniform(1.1, 2.0); a = i * 1.35 + r.uniform(0, 1); d = 0 if i == 0 else r.uniform(0.9, 1.8)
        bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=2 if i < 2 else 1, radius=k)
        for v in bm.verts: v.co *= r.uniform(0.80, 1.14); v.co.z *= 0.88
        m.add(bm, 'Twig', shade('#b9c4d2', r.uniform(0.88, 1.12)), at((math.cos(a) * d, math.sin(a) * d, tall * (0.86 if i == 0 else r.uniform(0.52, 0.76)))), smooth=80)
    return m


def fountain(m, s, x, k=1.0):
    """Frozen while it played."""
    r = np.random.default_rng(int(s)); f = Model('f'); f.part = 'x'
    f.lathe([(5.2, 0), (5.3, 0.55), (5.0, 0.62), (4.6, 0.60), (4.55, 0.30)], 'Paint', MARBLE2, seg=36, caps=False, smooth=30); f.lathe([(5.22, 0.60), (5.05, 0.72), (4.75, 0.72), (4.6, 0.60)], 'Snow', SNOW, seg=36, caps=False); f.cyl((0, 0, 0.28), 4.6, 0.1, 'Paint', '#8fbdd6', seg=32)
    f.lathe([(0.8, 0.3), (0.55, 0.7), (0.42, 1.5), (0.6, 1.75), (2.1, 2.15), (2.2, 2.3), (0.4, 2.2), (0.30, 3.1), (1.05, 3.45), (1.10, 3.55), (0, 3.5)], 'Paint', MARBLE, seg=24, caps=False)
    for q, z, out, n in ((2.15, 2.25, 0.55, 26), (1.08, 3.5, 0.35, 16), (0.1, 5.0, 0.5, 9)):
        for i in range(n):
            a = 2 * math.pi * i / n + r.normal(0, 0.05); l = min(z - 0.35, r.uniform(0.9, 2.0) if q > 0.5 else 1.4); w = r.uniform(0.05, 0.13)
            p = [Vector((math.cos(a) * (q + out * t * (1 - 0.3 * t)), math.sin(a) * (q + out * t * (1 - 0.3 * t)), z + (0.12 * math.sin(t * 3.1) if q > 0.5 else 0) - l * t * t)) for t in (0, 0.35, 0.7, 1)]
            f.tube(p, [w, w * 1.1, w * 0.7, 0.01], 'Paint', shade(ICE_, r.uniform(0.85, 1.12)), seg=5, caps=False, smooth=80)
    f.lathe([(0.30, 3.5), (0.22, 4.4), (0.10, 5.2), (0, 5.5)], 'Paint', ICE_, seg=8)
    for i in range(6): a = i * math.pi / 3; f.ball((math.cos(a) * 3.0, math.sin(a) * 3.0, 0.42), (0.7, 0.5, 0.28), 'Snow', SNOW, seg=8)
    place = stand(s, x, STREET, 0, k); m.join(f, place, part(s))
    for a in (0.5, 2.6, 4.7): lamps.append((place @ Vector((math.cos(a) * 3.6, math.sin(a) * 3.6, 0.9)), 0.6))


def candelabra(m, s, x, strong=1.0):
    """White and gold, with three globes."""
    l = Model('l'); l.part = 'x'
    l.lathe([(0.26, 0), (0.26, 0.14), (0.16, 0.24), (0.14, 0.60), (0.18, 0.66), (0.07, 0.80), (0.05, 2.55), (0.10, 2.62), (0.05, 2.72)], 'Twig', '#e2e0da', seg=9, caps=False)
    for z, r in ((0.63, 0.19), (2.62, 0.11)): l.ring((0, 0, z), r, 0.025, 'Twig', GOLD, seg=10, sides=4)
    for q in (-1, 1): l.tube([(0, 0, 2.45), (q * 0.28, 0, 2.38), (q * 0.46, 0, 2.55), (q * 0.46, 0, 2.70)], 0.025, 'Twig', GOLD, seg=5, smooth_path=2); l.ball((q * 0.46, 0, 2.86), 0.15, 'Glow', WARM, seg=9)
    l.ball((0, 0, 3.06), 0.19, 'Glow', WARM, seg=10); l.lathe([(0.08, 3.23), (0.05, 3.33), (0, 3.42)], 'Twig', GOLD, seg=6)
    place = stand(s, x, STREET, 90); m.join(l, place, part(s)); lamps.append((place @ Vector((0, 0, 2.98)), 0.85 * strong))


def balustrade(m, s0, s1, x):
    side = 1 if x > 0 else -1; x = abs(x); s = s0
    while s < s1 - 0.1:
        e = min(FIRST + STRETCH * (math.floor((s - FIRST) / STRETCH + 1e-6) + 1), s1); m.part = part(s)
        for a, b, w in ((0.0, 0.16, 0.17), (0.84, 1.00, 0.19)): m.sweep(lambda q: [(x - w, STREET + a), (x - w, STREET + b), (x + w, STREET + b), (x + w, STREET + a), (x - w, STREET + a)], s, e, 2.0, 'Paint', MARBLE2, side, smooth=10)
        m.sweep(lambda q: [(x - 0.18, STREET + 1.0), (x - 0.12, STREET + 1.09), (x + 0.12, STREET + 1.09), (x + 0.18, STREET + 1.0)], s, e, 2.0, 'Snow', SNOW, side)
        s = e
    b = Model('b'); b.part = 'x'; b.lathe([(0.055, 0.15), (0.11, 0.34), (0.05, 0.62), (0.075, 0.85)], 'Paint', MARBLE, seg=6, caps=False)
    n = max(1, int(round((s1 - s0) / 6)))
    for i in range(n + 1):
        q = s0 + (s1 - s0) * i / n; m.join(_box((0, 0, 0.55), (0.46, 0.46, 1.10), 'Paint', MARBLE), stand(q, side * x, STREET, 90), part(min(q, s1 - 0.1))); m.join(_box((0, 0, 1.15), (0.44, 0.44, 0.10), 'Snow', SNOW), stand(q, side * x, STREET, 90), part(min(q, s1 - 0.1)))
        if i < n:
            for t in np.arange(0.5, (s1 - s0) / n - 0.3, 0.42): m.put(b, q + t, side * x, STREET)


def column(h, r=0.36, seg=12):
    m = Model('c'); m.part = 'x'
    m.box((0, 0, 0.12), (r * 2.7, r * 2.7, 0.24), 'Paint', MARBLE2)
    m.lathe([(r * 1.25, 0.24), (r * 1.25, 0.34), (r * 1.02, 0.44), (r, h * 0.4), (r * 0.84, h - 0.55), (r * 0.98, h - 0.50), (r * 0.86, h - 0.44), (r * 1.25, h - 0.14)], 'Paint', MARBLE, seg=seg, caps=False, smooth=40); m.box((0, 0, h - 0.07), (r * 2.7, r * 2.7, 0.14), 'Paint', MARBLE2)
    return m


def colonnade(m, s0, s1, x):
    """Columns that follow the bend, two deep, and what they carry."""
    side = 1 if x > 0 else -1; x = abs(x); c = column(5.0, 0.36, 10); h = STREET + 5.2
    m.part = part(s0); s = s0
    while s < s1 - 0.1:
        e = min(FIRST + STRETCH * (math.floor((s - FIRST) / STRETCH + 1e-6) + 1), s1); m.part = part(s)
        m.sweep(lambda q: [(x - 0.8, STREET), (x - 0.8, STREET + 0.2), (x + 3.4, STREET + 0.2)], s, e, 2, 'Paint', MARBLE2, side, smooth=10)
        for a in (x, x + 2.6):
            m.sweep(lambda q: [(a + 0.34, h), (a - 0.34, h), (a - 0.34, h + 0.42), (a - 0.40, h + 0.42), (a - 0.40, h + 0.86), (a - 0.66, h + 1.0), (a - 0.66, h + 1.14), (a + 0.5, h + 1.14)], s, e, 2, 'Paint', MARBLE, side, smooth=10)
            m.sweep(lambda q: [(a + 0.40, h + 1.0), (a + 0.40, h), (a + 0.34, h)][::-1], s, e, 2, 'Paint', MARBLE2, side, smooth=10)
        m.sweep(lambda q: [(x + 0.34, h + 0.1), (x + 2.3, h + 0.1)], s, e, 2, 'Paint', '#8f8b84', side)
        m.sweep(lambda q: [(x - 0.64, h + 1.14), (x - 0.50, h + 1.32), (x + 1.3, h + 1.40), (x + 3.0, h + 1.32), (x + 3.1, h + 1.14)], s, e, 2, 'Snow', SNOW, side)
        s = e
    n = int(round((s1 - s0) / 3.6)); u = urn()
    for i in range(n + 1):
        s = s0 + (s1 - s0) * i / n
        for a in (x, x + 2.6): m.put(c, s, side * a, STREET + 0.2, 90)
        if i % 3 == 0: m.join(u, stand(s, side * (x - 0.1), h + 0.55, 90, 0.8), part(min(s, s1 - 0.1)))
        if i % 2 and i < n: lamps.append((spot(s + 1.8, side * (x + 1.3), STREET + 3.9), 0.75)); l = Model('l'); l.part = 'x'; lantern(l, (0, 0, 0), 1.0); l.tube([(0, 0, 0.45), (0, 0, 1.4)], 0.02, 'Twig', GOLD, seg=4); m.join(l, stand(s + 1.8, side * (x + 1.3), STREET + 3.9), part(s))


def rotunda(m, s, x, k=1.0):
    """A little round temple with a dome."""
    r = Model('r'); r.part = 'x'
    for i in range(3): r.cyl((0, 0, 0.14 + i * 0.28), 4.6 - 0.35 * i, 0.28, 'Paint', (MARBLE2, MARBLE)[i % 2], seg=32)
    r.cyl((0, 0, 0.85), 3.4, 0.04, 'Snow', SNOW, seg=24)
    c = column(4.6, 0.30)
    for i in range(8): a = (i + 0.5) * math.pi / 4; r.merge(c, at((math.cos(a) * 3.2, math.sin(a) * 3.2, 0.84), (0, 0, math.degrees(a))))
    r.lathe([(2.85, 5.44), (3.6, 5.44), (3.6, 6.0), (3.9, 6.15), (3.9, 6.35), (3.4, 6.40), (3.3, 6.8), (3.25, 6.8)], 'Paint', MARBLE, seg=32, caps=False, smooth=20); r.lathe([(2.85, 5.44), (2.4, 6.4), (0, 7.0)], 'Paint', '#8f8b84', seg=24, caps=False)
    r.lathe([(3.3, 6.75), (3.05, 7.7), (2.3, 8.7), (1.1, 9.35), (0, 9.5)], 'Paint', '#4f8f86', seg=32, caps=False); r.lathe([(2.72, 8.38), (2.3, 8.85), (1.1, 9.5), (0, 9.62)], 'Snow', SNOW, seg=24, caps=False); r.lathe([(3.88, 6.35), (3.5, 6.52), (3.3, 6.5)], 'Snow', SNOW, seg=32, caps=False)
    r.lathe([(0.16, 9.5), (0.28, 9.85), (0.10, 10.1), (0, 10.7)], 'Metal', GOLD, seg=10)
    r.merge(statue(1), at((0, 0, 0.8), (0, 0, 0), 0.95))
    place = stand(s, x, STREET, -90 if x > 0 else 90, k); m.join(r, place, part(s)); lamps.append((place @ Vector((0, -1.6, 4.4)), 1.6)); lamps.append((place @ Vector((0, -5.2, 1.6)), 0.8))


def parterre(m, s, x, r):
    """Patterns in low box, drawn in the snow."""
    b = Model('p'); b.part = 'x'
    def low(q, w, n=24, arc=360, c=(0, 0), z=0.42):
        k = [(c[0] + math.cos(math.radians(arc) * i / n) * q, c[1] + math.sin(math.radians(arc) * i / n) * q) for i in range(n + 1)]
        for (a, e), (f, g) in zip(k, k[1:]):
            d = Vector((f - a, g - e)); o = Vector((-d.y, d.x)).normalized() * w / 2
            v = [(a - o.x, e - o.y), (f - o.x, g - o.y), (f + o.x, g + o.y), (a + o.x, e + o.y)]
            b.quad([(*v[0], 0), (*v[1], 0), (*v[1], z), (*v[0], z)], 'Twig', LEAF); b.quad([(*v[2], 0), (*v[3], 0), (*v[3], z), (*v[2], z)], 'Twig', LEAF); b.quad([(*p, z + 0.03) for p in v], 'Twig', SNOW)
    low(r, 0.45, 32); low(r * 0.45, 0.4, 18)
    for i in range(4): a = i * math.pi / 2 + 0.78; low(r * 0.22, 0.32, 12, 360, (math.cos(a) * r * 0.72, math.sin(a) * r * 0.72))
    b.merge(cone(3.0, 0.8), at((0, 0, 0)))
    m.join(b, stand(s, x, STREET + 0.05), part(s))


def arch_window(w_, place, w, h, cell, lit=1.0):
    """Tall, with a round head and a gilded shell above."""
    window(w_, place, w, h, cell, lit, '#e8e5dc')
    q = Model('q'); q.part = 'x'; n = 8; r = w / 2
    ps = [(math.cos(math.pi * i / n) * r, h / 2 + math.sin(math.pi * i / n) * r) for i in range(n + 1)]
    bm = bmesh.new(); bm.faces.new([bm.verts.new((x, -0.02, z)) for x, z in ps]); q.add(bm, 'Glow', '#3a2210', smooth=0)
    for (a, b), (c, d) in zip(ps, ps[1:]):
        k = 1.14; q.quad([(c, -0.07, d), (a, -0.07, b), (a * k, -0.07, h / 2 + (b - h / 2) * k), (c * k, -0.07, h / 2 + (d - h / 2) * k)][::-1], 'Paint', '#e8e5dc')
    for a in (45, 90, 135): t = math.radians(a); q.tube([(0, -0.04, h / 2), (math.cos(t) * r, -0.04, h / 2 + math.sin(t) * r)], 0.03, 'Paint', '#e8e5dc', seg=4)
    q.ball((0, -0.12, h / 2 + r * 1.16), (0.17, 0.08, 0.20), 'Metal', GOLD, seg=8)
    w_.merge(q, place)


def facade(seed, bays, first=False, tall=(4.6, 5.2, 3.2), wide=4.0, deep=9.0, porch=False):
    """A piece of palace: blue and white with gold on it. It stands at y = 0 and looks along -y. Returns it, how wide and how high."""
    r = np.random.default_rng(seed); m = Model('p'); m.part = 'x'; W = bays * wide; H = 0.6 + sum(tall)
    m.box((0, deep / 2, H / 2), (W, deep, H), 'Paint', WALL if not porch else '#e8e5dc'); m.box((0, -0.10, 0.45), (W + 0.02, 0.36, 0.9), 'Paint', MARBLE2)
    base = 0.6 + tall[0]
    for z, d, t, c in ((base, 0.34, 0.34, '#ece9e0'), (H - 0.5, 0.30, 0.42, '#ece9e0'), (H, 0.72, 0.30, '#ece9e0')): m.box((0, -d / 2, z), (W + 0.02, d, t), 'Paint', c)
    m.box((0, -0.34, H - 0.21), (W, 0.03, 0.06), 'Metal', GOLD); m.box((0, -0.36, H + 0.20), (W, 0.64, 0.11), 'Snow', SNOW); m.box((0, -0.18, base + 0.21), (W, 0.30, 0.08), 'Snow', SNOW)
    for i in range(bays + 1):
        x = -W / 2 + i * wide
        if i in (0, bays): x += 0.24 if i == 0 else -0.24
        if porch: # free columns in front
            c = column(H - base - 0.7, 0.40); m.merge(c, at((x, -0.62, base + 0.16))); m.box((x, -0.55, base / 2), (0.95, 1.1, base), 'Paint', '#e2dfd6')
        else: m.box((x, -0.09, (base + H - 0.5) / 2), (0.52, 0.20, H - base - 0.7), 'Paint', '#ece9e0')
        m.box((x, -0.12 if not porch else -0.62, H - 0.95), (0.66, 0.32 if not porch else 1.0, 0.36), 'Metal', GOLD)
        m.box((x, -0.06, base / 2 + 0.3), (0.60, 0.16, base - 0.6), 'Paint', '#dedbd2')
    for i in range(bays):
        x = -W / 2 + (i + 0.5) * wide
        lit = 1.0 if r.random() < 0.75 else 0.0
        arch_window(m, at((x, 0, 0.6 + tall[0] * 0.42)), 1.35, 1.9, int(r.choice([8, 9, 10])) if r.random() < 0.8 else 5)
        arch_window(m, at((x, 0, base + tall[1] * 0.46)), 1.55, 2.7, int(r.choice([8, 9, 10])) if r.random() < 0.8 else 5)
        window(m, at((x, 0, base + tall[1] + tall[2] * 0.42)), 1.2, 1.25, int(r.choice([9, 5, 7])), 1.0, '#ece9e0')
        g = [(-1.05, 0), (1.05, 0), (0, 0.55)]  # a gable over the tall one
        m.box((x, -0.10, base + tall[1] - 0.32), (0.6, 0.10, 0.22), 'Metal', GOLD)
    # Along the roof: a balustrade, urns and figures.
    m.box((0, -0.10, H + 1.10), (W, 0.34, 0.16), 'Paint', '#ece9e0'); m.box((0, -0.10, H + 1.22), (W, 0.30, 0.10), 'Snow', SNOW)
    for x in np.arange(-W / 2 + 0.3, W / 2, 0.55): m.box((x, -0.10, H + 0.62), (0.17, 0.17, 0.85), 'Paint', '#dedbd2')
    for q, z in ((1, deep),): m.quad([(-W / 2, 0.3, H + 0.3), (W / 2, 0.3, H + 0.3), (W / 2, deep * 0.55, H + 2.6), (-W / 2, deep * 0.55, H + 2.6)], 'Snow', SNOW)
    return m, W, H


def wings(m, st):
    """The palace on both sides of the ice."""
    u = urn()
    for side in (-1, 1):
        f, W, H = facade(690 + side, 3)  # its end, which looks at whoever comes along
        for k in range(4): f.merge(st[k] if k % 2 else u, at((-W / 2 + 0.3 + k * (W - 0.6) / 3, -0.10, H + 1.2), (0, 0, 0), 0.78))
        place = stand(COURT + 13.7, side * (WALLS + W / 2 - 0.1), STREET, 180); m.join(f, place, part(COURT + 13.7)); fronts.append((place, W, H + 1.3)); lamps.append((place @ Vector((0, -1.6, 3.6)), 1.0))
        s, i = COURT + 14, 0
        while s < LAST + 4:
            bays = 4 if i % 3 != 1 else 3; porch = i % 3 == 1; W = bays * 4.0; mid = s + W / 2
            f, W, H = facade(700 + i + (side + 1) * 50, bays, porch=porch)
            for k in range(0, bays + 1): f.merge(st[(k + i) % 4] if k % 2 == 0 else u, at((-W / 2 + 0.3 + k * (W - 0.6) / bays, -0.10, H + 1.2), (0, 0, 0), 0.78))
            if porch:
                g = [(-W / 2 - 0.3, H + 0.3), (W / 2 + 0.3, H + 0.3), (0, H + 3.2)]
                f.slab(g, 0.5, 'Paint', '#ece9e0', at((0, -0.55, 0), (90, 0, 0))); f.slab([(x * 0.84, H + 0.3 + (z - H - 0.3) * 0.78 + 0.25) for x, z in g], 0.08, 'Paint', WALL2, at((0, -1.03, 0), (90, 0, 0)))
                for q in (-1, 1): v = [(q * (W / 2 + 0.4), -1.2, H + 0.32), (q * (W / 2 + 0.4), 0.6, H + 0.32), (0, 0.6, H + 3.4), (0, -1.2, H + 3.4)]; f.quad(v if q > 0 else v[::-1], 'Snow', SNOW)
                f.ball((0, -1.10, H + 1.25), (0.62, 0.12, 0.72), 'Metal', GOLD, seg=14); f.box((0, -0.6, 0.6 + 4.6), (W, 1.5, 0.3), 'Paint', '#ece9e0')
            place = stand(mid, side * WALLS, STREET, -90 * side); m.join(f, place, part(mid)); fronts.append((place, W, H + 1.3))
            for q in ((-W / 4, W / 4) if not porch else (-4.0, 4.0)):
                p = place @ Vector((q, -0.5 if not porch else -1.4, 3.6)); l = Model('l'); l.part = 'x'; lantern(l, (0, 0, 0), 0.9); m.join(l, Matrix.Translation(p), part(mid)); lamps.append((p + (place.to_3x3() @ Vector((0, -0.4, 0))), 0.8))
            s += W + 0.02; i += 1
        # Steps, tubs with clipped trees and candelabra before it.
        s = COURT + 14
        for a, b in ((14.6, 0.16), (15.1, 0.32)):
            q = s
            while q < LAST: e = min(FIRST + STRETCH * (math.floor((q - FIRST) / STRETCH + 1e-6) + 1), LAST); m.part = part(q); m.sweep(lambda t: [(a, STREET), (a, STREET + b), (a + 0.6, STREET + b)], q, e, 5, 'Paint', MARBLE2, side, smooth=10); q = e
        g = globe()
        for i, s in enumerate(np.arange(COURT + 18, LAST - 8, 8.0)):
            if abs(s - 940) < 16: continue
            m.put(g, s, side * 13.4, STREET)
        for i, s in enumerate(np.arange(COURT + 10 + (0 if side > 0 else 6), LAST - 14, 16.0)):
            if not 926 < s < 954: candelabra(m, s, side * 7.0)


def golden_gate(m, s):
    """Two piers with eagles' lanterns on them, gilded ironwork across, and a crown."""
    g = Model('g'); g.part = 'x'; t = lambda pts, r=0.045, n=2: g.tube(pts, r, 'Metal', GOLD, seg=5, smooth_path=n)
    for q in (-1, 1):
        g.box((q * 6.6, 0, 3.3), (1.5, 1.5, 6.6), 'Paint', MARBLE); g.box((q * 6.6, 0, 0.35), (1.8, 1.8, 0.7), 'Paint', MARBLE2)
        for z, w in ((1.9, 1.62), (5.6, 1.62), (6.6, 1.95)): g.box((q * 6.6, 0, z), (w, w, 0.22), 'Paint', MARBLE2)
        g.box((q * 6.6, 0, 6.78), (1.85, 1.85, 0.14), 'Snow', SNOW, 0.05, 1); g.ball((q * 6.6, -0.78, 3.8), (0.42, 0.10, 0.52), 'Metal', GOLD, seg=12)
        g.lathe([(0.30, 0), (0.18, 0.2), (0.42, 0.5), (0.5, 0.9), (0.2, 1.15), (0.28, 1.3), (0, 1.9)], 'Metal', GOLD, (q * 6.6, 0, 6.84), seg=12)
        l = Model('l'); l.part = 'x'; lantern(l, (0, 0, 0), 1.3); g.merge(l, at((q * 5.45, -0.3, 4.4))); t([(q * 5.85, -0.3, 4.6), (q * 5.7, -0.3, 5.1), (q * 5.45, -0.3, 5.05)], 0.035)
        for i in range(24):  # the fence beside it
            x = q * (7.7 + i * 0.36); h = 3.1 + 0.35 * math.sin(i * 0.52) ** 2; g.tube([(x, 0, 0.35), (x, 0, h)], 0.028, 'Metal', '#23382f', seg=4); g.lathe([(0.055, 0), (0.07, 0.08), (0, 0.32)], 'Metal', GOLD, (x, 0, h), seg=5, caps=False)
        for z in (0.55, 2.65): g.box((q * 11.9, 0, z), (8.7, 0.07, 0.07), 'Metal', '#23382f')
        g.box((q * 11.9, 0, 0.16), (8.8, 0.5, 0.36), 'Paint', MARBLE2)
        for i in range(5): x = q * (8.6 + i * 1.7); g.ring((x, 0, 1.6), 0.42, 0.035, 'Metal', GOLD, seg=14, sides=4, rot=(90, 0, 0))
    top = lambda x: 6.2 + 1.9 * (1 - (x / 5.9) ** 2); low = lambda x: 5.35 + 0.9 * (1 - (x / 5.9) ** 2)
    xs = np.linspace(-5.9, 5.9, 25); t([(x, 0, top(x)) for x in xs], 0.075, 0); t([(x, 0, low(x)) for x in xs], 0.075, 0)
    for i, x in enumerate(xs[1:-1]): g.tube([(x, 0, low(x)), (x, 0, top(x) + (0.28 if i % 2 else 0))], 0.03, 'Metal', GOLD, seg=4)
    for q in (-1, 1):
        for x in (1.3, 3.1, 4.7):  # scrolls along the top
            z = top(x); t([(q * (x + 0.9), 0, top(x + 0.9)), (q * (x + 0.7), 0, z + 0.55), (q * (x + 0.1), 0, z + 0.75), (q * (x - 0.15), 0, z + 0.4), (q * (x + 0.12), 0, z + 0.22), (q * (x + 0.28), 0, z + 0.4)], 0.05, 3)
    g.ball((0, -0.05, 7.3), (0.95, 0.12, 0.72), 'Metal', GOLD, seg=18); g.ball((0, -0.12, 7.3), (0.6, 0.10, 0.46), 'Paint', '#27508f', seg=14)
    for i in range(7): a = (i - 3) * 0.3; t([(math.sin(a) * 0.55, 0, 8.3), (math.sin(a) * 0.95, 0, 8.75), (0, 0, 9.15)], 0.04); g.ball((math.sin(a) * 0.62, 0, 8.32), 0.08, 'Metal', GOLD, seg=6)
    g.ring((0, 0, 8.25), 0.55, 0.08, 'Metal', GOLD, seg=16, sides=5); g.ball((0, 0, 9.3), 0.15, 'Metal', GOLD, seg=8)
    place = stand(s, 0, STREET - 0.1, 180); m.join(g, place, part(s))
    for q in (-1, 1): lamps.append((place @ Vector((q * 5.45, -0.6, 4.4)), 1.4)); lamps.append((place @ Vector((q * 5.45, 0.6, 4.4)), 0.8))


def dome(b, x, y, z, r, tall):
    """An onion of gold on a drum with windows."""
    b.lathe([(r * 1.15, 0), (r * 1.15, tall * 0.08), (r, tall * 0.1), (r, tall * 0.42), (r * 1.18, tall * 0.45), (r * 1.18, tall * 0.49)], 'Paint', '#ece9e0', (x, y, z), seg=24, caps=False, smooth=30)
    for i in range(8): a = i * 45 + 22.5; q = math.radians(a); arch_window(b, at((x + math.sin(q) * r * 0.985, y - math.cos(q) * r * 0.985, z + tall * 0.25), (0, 0, a)), r * 0.42, tall * 0.18, 9)
    b.lathe([(r * 1.02, tall * 0.48), (r * 1.12, tall * 0.58), (r * 1.0, tall * 0.70), (r * 0.62, tall * 0.82), (r * 0.22, tall * 0.92), (r * 0.10, tall * 1.0), (0, tall * 1.22)], 'Metal', GOLD, (x, y, z), seg=28, caps=False)
    b.lathe([(r * 0.72, tall * 0.80), (r * 0.42, tall * 0.885), (r * 0.20, tall * 0.945)], 'Snow', SNOW, (x, y - 0.0, z), seg=20, caps=False)


def main_house(m, s, st):
    """The palace's heart, behind the last bridge. st: figures for its roof."""
    for x, y, bays, seed, porch, tall in ((0, 0, 5, 900, True, (5.2, 6.2, 3.8)), (-18.0, 2.5, 4, 901, False, (4.8, 5.6, 3.4)), (18.0, 2.5, 4, 902, False, (4.8, 5.6, 3.4)), (-34, 4, 4, 903, False, (4.6, 5.2, 3.2)), (34, 4, 4, 904, False, (4.6, 5.2, 3.2))):
        f, W, H = facade(seed, bays, porch=porch, tall=tall, deep=14)
        if porch:
            g = [(-W / 2 - 0.4, H + 0.3), (W / 2 + 0.4, H + 0.3), (0, H + 4.2)]; f.slab(g, 0.6, 'Paint', '#ece9e0', at((0, -0.55, 0), (90, 0, 0))); f.slab([(a * 0.86, H + 0.3 + (z - H - 0.3) * 0.8 + 0.3) for a, z in g], 0.08, 'Paint', WALL2, at((0, -1.13, 0), (90, 0, 0))); f.ball((0, -1.25, H + 1.8), (1.1, 0.15, 1.1), 'Metal', GOLD, seg=16)
            dome(f, 0, 7, H + 1.0, 4.2, 14)
            for q in (-1, 1): dome(f, q * 8.0, 6, H + 0.6, 1.9, 7.5)
        elif abs(x) > 30: dome(f, 0, 6, H + 0.6, 2.4, 9)
        for k in range(bays + 1): f.merge(st[(k + seed) % 4], at((-W / 2 + 0.3 + k * (W - 0.6) / bays, -0.10, H + 1.2), (0, 0, 0), 0.85)) if not porch else None
        place = stand(s + y, x, STREET, 180); m.join(f, place, part(LAST - 1)); fronts.append((place, W, H + 1.3))
        for q in (-W * 0.3, W * 0.3): p = place @ Vector((q, -1.6, 3.4)); lamps.append((p, 1.0)); l = Model('l'); l.part = 'x'; lantern(l, (0, 0, 0), 1.0); m.join(l, Matrix.Translation(p), part(LAST - 1))


def orangery(m, s, x):
    """Glass from the ground up, warm inside."""
    b = Model('o'); b.part = 'x'; n = 11; W = n * 3.4
    b.box((0, 3.5, 2.9), (W, 7, 5.8), 'Paint', '#e6d9b4'); b.box((0, -0.1, 0.3), (W + 0.3, 0.4, 0.6), 'Paint', MARBLE2); b.box((0, -0.3, 5.8), (W + 0.6, 1.0, 0.36), 'Paint', '#ece9e0'); b.box((0, -0.3, 6.03), (W + 0.5, 0.9, 0.12), 'Snow', SNOW)
    for i in range(n):
        xx = -W / 2 + (i + 0.5) * 3.4; arch_window(b, at((xx, 0, 2.15)), 2.1, 3.0, (8, 9, 10)[i % 3]); b.box((xx - 1.7, -0.1, 3.1), (0.45, 0.24, 5.0), 'Paint', '#ece9e0')
    b.box((W / 2, -0.1, 3.1), (0.45, 0.24, 5.0), 'Paint', '#ece9e0'); b.quad([(-W / 2, 0, 6.0), (W / 2, 0, 6.0), (W / 2, 4, 8.4), (-W / 2, 4, 8.4)], 'Snow', SNOW)
    u = urn()
    for i in range(0, n + 1, 2): b.merge(u, at((-W / 2 + i * 3.4, -0.2, 5.6), (0, 0, 0), 0.8))
    place = stand(s, x, STREET, -90 if x > 0 else 90); m.join(b, place, part(s)); fronts.append((place, W, 6.2))
    for q in np.linspace(-W * 0.4, W * 0.4, 5): lamps.append((place @ Vector((q, -1.8, 2.4)), 0.9))


def swan(m, s, x, face, k=1.0):
    """Cut from a block of ice."""
    b = Model('s'); b.part = 'x'; b.box((0, 0, 0.45), (1.3, 1.9, 0.9), 'Paint', '#cfe4ee', 0.05, 1); b.box((0, 0, 0.92), (1.35, 1.95, 0.08), 'Snow', SNOW, 0.03, 1)
    neck = [(0, -0.55, 1.35), (0, -0.85, 1.70), (0, -0.78, 2.05), (0, -0.62, 2.30), (0, -0.72, 2.52), (0, -0.92, 2.50)]
    b.blob([((0, 0.05, 1.32), (0.42, 0.72, 0.34)), ((0, 0.75, 1.52), (0.16, 0.34, 0.12)), ((0.36, 0.15, 1.52), (0.12, 0.62, 0.32)), ((-0.36, 0.15, 1.52), (0.12, 0.62, 0.32)), ((0.40, 0.45, 1.80), (0.07, 0.40, 0.22)), ((-0.40, 0.45, 1.80), (0.07, 0.40, 0.22))] + [(p, (0.12, 0.12, 0.13)) for p in neck] + [(tuple((a + c) / 2 for a, c in zip(p, q)), (0.11, 0.11, 0.13)) for p, q in zip(neck, neck[1:])] + [((0, -1.10, 2.46), (0.04, 0.16, 0.04))], 'Paint', ICE_, 0.05, 3, 1100)
    m.put(b, s, x, STREET, face, k); lamps.append((spot(s, x * 0.93, STREET + 1.0), 0.6))


def Make():
    for l in (lamps, bulbs, folk, fronts): l.clear()
    kept, canal.TOWN = canal.TOWN, -100.0  # stalls and gates stand at street level everywhere
    try: return _make()
    finally: canal.TOWN = kept


def _make():
    m = Land(); r = np.random.default_rng(17)
    grounds(m)
    st = [statue(i) for i in range(4)]; u = urn(); c, g = cone(), globe()
    # Hedges on both sides, with gaps to look through.
    for side in (-1, 1):
        for s0, s1, x in ((-34, -6, 12.0), (28, 58, 12.0), (64, 100, 12.0), (168, 176, 11.6), (240, 248, 11.6), (312, 324, 11.6), (342, 372, 11.6), (378, 424, 11.6), (528, 556, 11.6), (668, 684, 11.6), (698, 730, 11.6), (736, 776, 11.6)): hedge(m, s0, s1, side * x)
        for s0, s1 in ((104, 162), (176, 234), (248, 306), (560, 654)): balustrade(m, s0, s1, side * 9.6)
        for i, s in enumerate((-8, 26, 61, 102, 166, 178, 238, 250, 309, 326, 339, 375, 426, 526, 558, 660, 686, 696, 733, 778)): m.join(st[(i + (side > 0)) % 4] if i % 2 == (side > 0) else u, stand(s, side * 10.4, STREET, -90 * side, 1.15), part(s))
        for i, s in enumerate(np.arange(6 if side > 0 else 14, COURT - 10, 21.0)):
            if min(abs(s - b) for b in SPANS) > 6: candelabra(m, s, side * 8.3)
        for s in np.concatenate([np.arange(32, 100, 6.5), np.arange(346, 424, 6.5), np.arange(530, 556, 6.5), np.arange(700, 776, 6.5)]): m.put(c, s, side * 14.6, STREET, 0, float(r.uniform(0.92, 1.08)))
        for s in np.concatenate([np.arange(107, 162, 9.0), np.arange(179, 234, 9.0), np.arange(251, 306, 9.0), np.arange(563, 654, 9.0)]): m.put(g, s, side * 11.0, STREET)
    # The avenue: frost on every twig.
    elms = [tree(90 + i, 9.5, bark=('#77808a', '#e3ebf2'))[0] for i in range(4)]
    k = 0
    for side in (-1, 1):
        for s in np.concatenate([np.arange(-30, 100, 11.0), np.arange(344, 426, 11.0), np.arange(528, 560, 11.0), np.arange(668, 776, 11.0)]):
            if min(abs(s - b) for b in SPANS) > 5: m.put(elms[k % 4], s, side * 18.0, STREET, r.uniform(0, 360), r.uniform(0.9, 1.15)); k += 1
    woods = [frosted(i) for i in range(6)]
    for i in range(400):
        s, side = float(r.uniform(-90, 1030)), 1 if r.random() < 0.5 else -1; x = 46 + 34 * float(r.random())
        if s > COURT - 10 and x < 40: continue
        m.put(woods[i % 6], s, side * x, STREET, r.uniform(0, 360), r.uniform(0.9, 1.5))
    for s, side in ((133, 1), (133, -1), (205, 1), (277, -1), (610, -1)): parterre(m, s - 12, side * 22, 6.5); parterre(m, s + 12, side * 22, 6.5)
    fountain(m, 205, -24, 1.1); fountain(m, 56, 25, 1.0); fountain(m, 400, -25, 1.0); fountain(m, 742, 25, 0.9)
    rotunda(m, 30, -26, 1.0); rotunda(m, 212, 34, 1.15); rotunda(m, 628, -30, 1.2)
    orangery(m, 277, 25); orangery(m, 598, 24)
    colonnade(m, 430, 520, 12.4); colonnade(m, 430, 520, -12.4)
    for s, x in ((14, 10.6), (14, -10.6), (320, 9.6), (546, -9.4), (672, 9.4)): swan(m, s, x, -90 if x > 0 else 90)
    for s in SPANS: canal.bridge(m, s, False, 5.4, WHITE_STONE, '1754')
    canal.bridge(m, END, True, 6.0, WHITE_STONE, '1754')
    golden_gate(m, COURT); wings(m, st); main_house(m, 1040, st)
    gate(m, 2.0, 'START', BLUE); gate(m, LENGTH, 'FINISH', '#a3201f')
    for s in (-8, 14, 26): m.part = part(s); [m.box(tuple(spot(s, q * 6.2, 2.9)), (0.1, 0.1, 3.6), 'Paint', '#e2e0da') for q in (-1, 1)]; flags(m, spot(s, -6.2, 4.6), spot(s, 6.2, 4.6), 22)
    for s in (812, 834, 858, 882, 906, 922, 958, 978): m.part = part(s); garland(m, spot(s, -WALLS + 0.3, 8.6), spot(s + 1.5, WALLS - 0.3, 8.8), 2.0, 30, (WHITE, WHITE, '#ffb35a'))
    for s in (931, 949, 967): m.part = part(s); flags(m, spot(s, -WALLS + 0.3, 7.6), spot(s, WALLS - 0.3, 7.6), 50)
    stall(m, 44, 9.9, 'CHOCOLAT', -90, BLUE); stall(m, 312, -9.6, 'MARRONS', 90, '#a8762a'); stall(m, 536, 9.6, 'VIN CHAUD', -90, RED); stall(m, 716, -9.6, 'CRÊPES', 90, GREEN); stall(m, 868, 10.4, 'GAUFRES', -90, BLUE); stall(m, 900, -10.4, 'CHOCOLAT', 90, RED)
    stand_rows(m, 928, 952, -1); stand_rows(m, 928, 952, 1)
    m.part = part(LAST - 1); m.sweep(lambda q: [(-90, STREET), (90, STREET)], 1020, 1060, 8, 'Snow', SNOW); m.join(_box((0, 0, 0.5), (10.6, 0.4, 1.3), 'Paint', MARBLE2), stand(1020.2, 0), part(LAST - 1))
    crowds()
    return m


def crowds():
    for side in (-1, 1):
        for s in np.arange(-14, 26, 0.75):
            if dice.random() < 0.5: people_at(s + dice.normal(0, 0.2), side * dice.uniform(6.3, 7.9), STREET + 0.02, -90 * side + dice.normal(0, 20))
        s = 30.0
        while s < COURT - 6:
            for i in range(int(dice.integers(1, 4))):
                if min(abs(s - b) for b in SPANS) > 6: people_at(s + i * 0.65 + dice.normal(0, 0.1), side * dice.uniform(6.3, 7.6), STREET + 0.02, -90 * side + dice.normal(0, 28))
            s += dice.uniform(9, 24)
        s = COURT + 6
        while s < LENGTH - 14:
            for i in range(int(dice.integers(1, 5))): people_at(s + i * 0.62 + dice.normal(0, 0.1), side * dice.uniform(6.2, 7.9), STREET + 0.02, -90 * side + dice.normal(0, 22))
            s += dice.uniform(3, 7)
        for s in np.arange(LENGTH + 36, LAST - 16, 0.9): people_at(s, side * dice.uniform(6.0, 7.6), STREET + 0.03, -90 * side + dice.normal(0, 22))


def places(): return canal.places(mills=())
