"""The canal and everything along it that never moves, from the start among the fields to the finish in the middle of town.

Everything goes into one model, cut into stretches of 80 metres (parts S00, S01 ...) so that Unity only draws the ones in sight.
places() lists what the game adds itself: onlookers, sails, and the glow round every lamp and bulb.
The other maps (fjord.py, harbour.py, palace.py) are made the same way, with much of what's in here.
"""
from base import *

STRETCH, FIRST, LAST = 80.0, -24.0, 1020.0
TOWN = 500.0          # where the quays begin
STREET, FRONT = 1.12, 12.6  # how high the streets lie, and how far from the middle the houses stand
OPEN, BRIDGES, END = 384.0, (538.0, 682.0), 1011.0  # the drawbridge, the stone ones, and the one that closes the view
MILLS = [(70, -34, 0.5, 1.0), (214, 38, 0.15, 1.08), (330, -46, 0.75, 1.0), (452, 40, 0.3, 0.94)]  # s, x, how far its sails have turned, size

SNOW, ICE = '#e9eef6', '#c9d6e6'
PAINTED = ['#cbbd9c', '#c4c3bb', '#3b3d40', '#a9b3ac', '#d0b28e', '#53423a']
BRICKS = ['#8c4a35', '#7a3f30', '#9a5a3f', '#6b3a32', '#a26a4a', '#5a3a36', '#84503c', '#b08a68', '#6e4a44', '#93422f']
TRIM, DARK, GREEN, RED, BLUE = '#dcd8cc', '#20262b', '#1f4a38', '#7c2220', '#23435f'
WARM, WHITE = '#ffb35a', '#ffd9a0'

lamps, bulbs, folk = [], [], []  # (point, how strong); (point, colour); (s, x, h, face)
fronts = []  # every house front: where it stands, how wide and how high. light.py lays each out flat, with all that's on it
dice = np.random.default_rng(12)


def part(s): return f'S{int((min(max(s, FIRST), LAST - 0.01) - FIRST) // STRETCH):02d}'


class Land(Model):
    def __init__(self):
        super().__init__('Canal')

    def put(self, thing, s, x, h=0.0, face=0.0, size=1): self.join(thing, stand(s, x, h, face, size), part(s))

    def twig(self): pass


def wob(s, k=0.0):
    """A slow wander, -1 to 1."""
    return math.sin(s * 0.043 + k) * 0.5 + math.sin(s * 0.117 + k * 2.3) * 0.3 + math.sin(s * 0.29 + k * 4.1) * 0.2


# ---------------------------------------------------------------- fields and banks

def heaped(s, side):
    """The snow that was shovelled aside, along the edge of the ice."""
    w = wob(s * 2.1, side * 3)
    return [(4.52 - 0.05 * w, -0.03), (4.66 - 0.05 * w, 0.07), (4.9, 0.17 + 0.05 * w), (5.12, 0.15 + 0.04 * w)]


def bank(s, side):
    """The rest of it, up to the horizon. It starts under the heap: the two have rows of their own, and side by side they'd leave gaps."""
    w, v = wob(s, side), wob(s * 0.6, side + 5)
    k = ramp(TOWN - 26, TOWN - 2, s)  # it rises to the quay
    b = [(4.98, 0.04), (5.7, 0.24 + 0.05 * w), (6.5 + 0.2 * w, 0.42 + 0.06 * v), (7.4 + 0.25 * w, 0.78 + 0.06 * w), (8.2, 0.95), (9.2, 0.99 + 0.02 * w), (10.6, 0.98), (11.6 + 0.3 * v, 0.93), (13.6 + 0.5 * v, 0.42 + 0.08 * w), (16, 0.22 + 0.06 * v), (21, 0.24 + 0.12 * w), (30, 0.28 + 0.16 * v), (46, 0.36 + 0.3 * w), (75, 0.6 + 0.4 * v), (120, 1.0)]
    if k > 0: b = [(x, h * (1 - k) + (STREET + 0.02 if x > 5.2 else h) * k if x < 14 else h) for x, h in b]
    return b


def grass(s, x):
    """Snow, and a trodden path on the dike."""
    if 8.7 < x < 10.8: return '#d5d8dc'
    return SNOW


def fields(m):
    for side in (-1, 1):
        s = FIRST
        while s < LAST - 1:
            e = min(s + STRETCH, LAST)
            m.part = part(s)
            step = 2.0
            m.sweep(lambda q: heaped(q, side), s, e, 1.25, 'Snow', SNOW, side)
            if s < TOWN:
                e = min(e, TOWN)
                m.sweep(lambda q: bank(q, side), s, e, step, 'Snow', SNOW, side, tint=grass)
            s += STRETCH
        # Behind the houses, and before the start.
        m.part = part(TOWN)
        m.sweep(lambda q: [(14, 0.2), (40, 0.4), (120, 1.0)], TOWN, TOWN + 40, 20, 'Snow', SNOW, side)
        m.part = part(FIRST)
        m.sweep(lambda q: bank(FIRST, side), FIRST - 60, FIRST, 20, 'Snow', SNOW, side)
        m.sweep(lambda q: heaped(FIRST, side), FIRST - 60, FIRST, 20, 'Snow', SNOW, side)
    # Reeds along the edge, thick here and thin there.
    for s in np.arange(FIRST - 20, TOWN - 8, 0.075):
        for side in (-1, 1):
            if abs(s - OPEN) < 9 or abs(s) < 5: continue
            if wob(s * 1.3, side * 7 + 1) + 0.3 * wob(s * 9, side) > 0.18 and dice.random() < 0.8: reed(m, s, side * (5.2 + 1.1 * dice.random() ** 1.6), 0.18)
            elif dice.random() < 0.10: tuft(m, s, side * dice.uniform(5.7, 8.0))
    # Fences and ditches in the fields.
    for side, s0, s1, x in ((-1, 96, 200, 17), (1, 60, 130, 18), (1, 236, 316, 19), (-1, 244, 300, 16.5), (1, 400, 480, 17.5), (-1, 372, 440, 18)):
        n = int((s1 - s0) / 3.2)
        for i in range(n + 1):
            s = s0 + i * 3.2
            h = 0.22 + 0.06 * wob(s, 2)
            m.part = part(s)
            p = spot(s, side * x, h)
            m.box(tuple(p + Vector((0, 0, 0.45))), (0.12, 0.12, 1.1), 'Twig', '#4a4038', rot=(dice.normal(0, 3), dice.normal(0, 3), 0))
            m.box(tuple(p + Vector((0, 0, 1.02))), (0.16, 0.16, 0.07), 'Twig', SNOW)
            if i:
                for k in (0.42, 0.8): m.tube([q + Vector((0, 0, k)), p + Vector((0, 0, k))], 0.035, 'Twig', '#574b40', seg=4, caps=False)
            q = p


def reed(m, s, x, h):
    m.part = part(s)
    p = spot(s, x, h + 0.35 * max(0.0, abs(x) - 5.6))
    tall, lean = dice.uniform(0.9, 1.9), Vector((dice.normal(0, 0.16), dice.normal(0, 0.16), 0))
    a = dice.uniform(0, math.pi); w = Vector((math.cos(a), math.sin(a), 0)) * 0.016
    top = p + lean * tall + Vector((0, 0, tall))
    col = shade('#a08a5c', dice.uniform(0.65, 1.15))
    bm = bmesh.new()
    vs = [bm.verts.new(v) for v in (p - w, p + w, (p + top) / 2 + w * 0.8 + lean * -0.1, top, (p + top) / 2 - w * 0.8 + lean * -0.1)]
    bm.faces.new(vs)
    m.add(bm, 'Twig', col, smooth=0)
    if dice.random() < 0.22:
        d = (lean + Vector((0, 0, 1))).normalized()
        m.tube([top - d * 0.22, top], 0.026, 'Twig', '#4c3322', seg=4, caps=False); m.tube([top - d * 0.01, top + d * 0.05], [0.032, 0.008], 'Twig', SNOW, seg=4, caps=False)


def tuft(m, s, x):
    """Last summer's grass, coming through the snow."""
    side = 1 if x > 0 else -1
    line = bank(s, side); q = abs(x)
    h = next(a[1] + (b[1] - a[1]) * (q - a[0]) / (b[0] - a[0]) for a, b in zip(line, line[1:]) if a[0] <= q <= b[0])
    m.part = part(s); p = spot(s, x, h - 0.02)
    for i in range(6):
        a, l = dice.uniform(0, 2 * math.pi), dice.uniform(0.16, 0.42)
        d = Vector((math.cos(a), math.sin(a), 0)); w = Vector((-d.y, d.x, 0)) * 0.014
        q = p + Vector((dice.normal(0, 0.09), dice.normal(0, 0.09), 0))
        bm = bmesh.new(); bm.faces.new([bm.verts.new(v) for v in (q - w, q + w, q + d * l * 0.45 + Vector((0, 0, l)))])
        m.add(bm, 'Twig', shade('#8a7a4e', dice.uniform(0.6, 1.2)), smooth=0)


def willow(seed):
    """A pollard: a stout trunk with a knotted head and a season's shoots."""
    r = np.random.default_rng(seed)
    m = Model('w'); m.part = 'x'
    lean = r.normal(0, 0.1, 2); h = r.uniform(1.9, 2.5)
    top = Vector((lean[0], lean[1], h))
    m.tube([(0, 0, -0.2), (0.03, 0, 0.3), tuple(top * 0.55 + Vector((0.05, 0.02, 0))), tuple(top)], [0.36, 0.27, 0.23, 0.30], 'Twig', '#2e2822', seg=9, smooth_path=3)
    m.ball(tuple(top), (0.42, 0.40, 0.30), 'Twig', '#2b2520', seg=10)
    m.ball(tuple(top + Vector((0, 0, 0.17))), (0.36, 0.34, 0.16), 'Twig', SNOW, seg=9)
    for i in range(30):
        a, e = r.uniform(0, 2 * math.pi), r.uniform(0.5, 1.5)
        d = Vector((math.cos(a) * math.cos(e), math.sin(a) * math.cos(e), math.sin(e)))
        p = top + Vector((d.x * 0.33, d.y * 0.33, d.z * 0.2)); l = r.uniform(1.2, 2.3)
        m.tube([p, p + d * l + Vector((0, 0, 0.25 * l))], [0.034, 0.005], 'Twig', shade('#5a3f2c', r.uniform(0.7, 1.2)), seg=3, caps=False, smooth=80)
    return m


def tree(seed, tall=7.5, bulb=False, bark=('#2c2723', '#40372f')):
    """A bare elm. Returns it and where its lights hang. bark: its wood, and its thinnest twigs."""
    r = np.random.default_rng(seed)
    m = Model('t'); m.part = 'x'
    hang = []

    def grow(p, d, l, w, deep):
        q = p + d * l
        mid = (p + q) / 2 + Vector((r.normal(0, 0.05), r.normal(0, 0.05), 0.02)) * l
        if deep == 4:  # the thinnest: a sliver
            e = d.orthogonal().normalized() * w; bm = bmesh.new(); bm.faces.new([bm.verts.new(v) for v in (p - e, p + e, q)]); m.add(bm, 'Twig', bark[1], smooth=0); return
        m.tube([p, mid, q] if deep < 3 else [p, q], [w, w * 0.85, w * 0.68] if deep < 3 else [w, w * 0.5], 'Twig', shade(bark[0], 1.0 + 0.12 * deep), seg=max(3, 7 - 2 * deep), caps=False, smooth=80)
        if deep >= 2 and bulb: hang.extend([tuple(mid), tuple(q)])
        if deep == 4: return
        n = 3 if deep < 3 else 2
        for i in range(n):
            a = i * 2 * math.pi / n + r.uniform(-0.6, 0.6); tilt = r.uniform(0.35, 0.75)
            side = d.orthogonal().normalized(); other = d.cross(side)
            nd = (d * math.cos(tilt) + (side * math.cos(a) + other * math.sin(a)) * math.sin(tilt) + Vector((0, 0, 0.18))).normalized()
            grow(q, nd, l * r.uniform(0.62, 0.8), w * 0.62, deep + 1)
    grow(Vector((0, 0, -0.1)), Vector((r.normal(0, 0.04), r.normal(0, 0.04), 1)).normalized(), tall * 0.33, tall * 0.021, 0)
    return m, hang


# ---------------------------------------------------------------- what stands about

def lamp_post(kind):
    m = Model('l'); m.part = 'x'
    if kind == 'field':  # a wooden post with a lantern on an arm; the lantern hangs over -y
        m.box((0, 0, 1.45), (0.12, 0.12, 3.1), 'Wood', '#4b4036')
        m.box((0, -0.36, 2.88), (0.07, 0.8, 0.07), 'Wood', '#4b4036')
        m.tube([(0, -0.02, 2.45), (0, -0.4, 2.84)], 0.03, 'Wood', '#4b4036', seg=5)
        m.box((0, -0.3, 2.94), (0.13, 0.95, 0.06), 'Snow', SNOW, 0.02, 1)
        lantern(m, (0, -0.66, 2.55), 0.8)
        return m, (0, -0.66, 2.55)
    # Amsterdam's: a fluted iron column with a crowned lantern.
    m.lathe([(0.17, 0), (0.17, 0.10), (0.12, 0.16), (0.11, 0.5), (0.13, 0.54), (0.075, 0.62), (0.045, 2.5), (0.075, 2.54), (0.045, 2.6), (0.09, 2.84)], 'Twig', '#16211f', seg=7, caps=False)
    for a in (0, 90): m.box((0, 0, 2.42), (0.5 if a == 0 else 0.05, 0.05 if a == 0 else 0.05, 0.04), 'Twig', '#16211f')
    lantern(m, (0, 0, 3.12), 1.05)
    return m, (0, 0, 3.12)


def lantern(m, c, k=1.0):
    x, y, z = c
    if k < 0.7:  # by a door
        m.cyl((x, y, z), 0.105 * k, 0.40 * k, 'Glow', WARM, r2=0.165 * k, seg=5)
        m.lathe([(0.21 * k, 0.19 * k), (0.08 * k, 0.36 * k), (0.0, 0.46 * k)], 'Twig', '#121a19', c, seg=5, caps=False); return
    m.cyl((x, y, z), 0.105 * k, 0.40 * k, 'Glow', WARM, r2=0.165 * k, seg=6)
    for i in range(6):
        a = (i + 0.0) * math.pi / 3
        m.tube([(x + math.cos(a) * 0.112 * k, y + math.sin(a) * 0.112 * k, z - 0.2 * k), (x + math.cos(a) * 0.175 * k, y + math.sin(a) * 0.175 * k, z + 0.2 * k)], 0.011 * k, 'Twig', '#121a19', seg=4, caps=False)
    m.lathe([(0.205 * k, 0.19 * k), (0.19 * k, 0.23 * k), (0.09 * k, 0.36 * k), (0.03 * k, 0.40 * k), (0.03 * k, 0.45 * k), (0.0, 0.48 * k)], 'Twig', '#121a19', c, seg=8)
    m.lathe([(0.185 * k, 0.245 * k), (0.12 * k, 0.345 * k), (0.0, 0.40 * k)], 'Twig', SNOW, c, seg=8, caps=False)


def light_up(m, s, x, h, kind, face, strong=1.0):
    p, c = lamp_post(kind)
    m.put(p, s, x, h, face)
    w = stand(s, x, h, face) @ Vector(c)
    lamps.append((w, strong))


def bulb(m, p, r, col):
    bm = bmesh.new()
    vs = [bm.verts.new(Vector(p) + Vector(d) * r) for d in ((1, 0, 0), (0, 1, 0), (-1, 0, 0), (0, -1, 0), (0, 0, 1.25), (0, 0, -1.25))]
    for i in range(4): bm.faces.new((vs[i], vs[(i + 1) % 4], vs[4])); bm.faces.new((vs[(i + 1) % 4], vs[i], vs[5]))
    m.add(bm, 'Glow', col, smooth=100)
    bulbs.append((Vector(p), col))


def garland(m, a, b, sag, n, col=WHITE, r=0.045, wire=True, name=None):
    """A string of bulbs from a to b."""
    a, b = Vector(a), Vector(b)
    pts = [a.lerp(b, i / (n + 1)) - Vector((0, 0, sag * 4 * (i / (n + 1)) * (1 - i / (n + 1)))) for i in range(n + 2)]
    if wire: m.tube(pts, 0.008, 'Twig', '#15181b', seg=3, caps=False)
    for i, p in enumerate(pts[1:-1]):
        c = col if isinstance(col, str) else col[i % len(col)]
        q = p - Vector((0, 0, r * 1.2 if wire else 0))
        bulb(m, q, r, c)


def windmill(m, s, x, turned, k):
    face = 90 if x < 0 else -90
    w = Model('mill'); w.part = 'x'
    eight = lambda r: [(r * math.cos(math.radians(22.5 + 45 * i)), r * math.sin(math.radians(22.5 + 45 * i))) for i in range(8)]
    def frustum(r0, z0, r1, z1, mat, col):
        bm = bmesh.new()
        a, b = [bm.verts.new((*p, z0)) for p in eight(r0)], [bm.verts.new((*p, z1)) for p in eight(r1)]
        for i in range(8): bm.faces.new((a[i], a[(i + 1) % 8], b[(i + 1) % 8], b[i]))
        bm.faces.new(b)
        w.add(bm, mat, col, smooth=1)
    frustum(4.3, -0.4, 4.0, 2.6, 'Brick', '#7a3f30'); frustum(4.15, 2.6, 4.15, 2.8, 'Paint', TRIM)
    frustum(4.05, 2.8, 2.35, 11.2, 'Thatch', '#5b5145'); frustum(2.5, 11.2, 2.5, 11.45, 'Paint', TRIM)
    for z, r in ((6.1, 3.42), (9.0, 2.83)): frustum(r, z, r - 0.02, z + 0.12, 'Paint', '#8d8674')
    # The cap, with its tail beams, and the axle that Sails.fbx sits on.
    w.blob([((0, 0.3, 12.1), (2.1, 2.55, 1.35)), ((0, -1.4, 11.9), (1.4, 1.1, 1.05)), ((0, 0, 11.6), (2.35, 2.35, 0.5))], 'Thatch', '#5b5145', 0.16, 3, 700)
    w.blob([((0, 0.5, 13.0), (1.5, 2.1, 0.62))], 'Snow', SNOW, 0.16, 3, 260)
    w.cyl((0, -2.75, 12.35), 0.32, 1.6, 'Wood', '#4a3a2c', rot=(90, 0, 0), seg=10)
    for q in (-1, 1): w.tube([(q * 1.6, 1.6, 12.0), (q * 0.35, 5.2, 3.2)], 0.12, 'Wood', '#8d8674', seg=5)
    w.tube([(0, 2.4, 12.2), (0, 5.4, 2.4)], 0.17, 'Wood', '#8d8674', seg=6)
    for a, z in ((-22, 1.25), (22, 1.25), (0, 4.3), (-45, 6.9), (45, 4.2), (0, 7.8)):
        r = (4.16 if z < 2.6 else 4.05 - (z - 2.8) * 0.2024) * math.cos(math.radians(22.5)) if a in (0, -45, 45) else (4.16 if z < 2.6 else 4.0)
        q = math.radians(a)
        window(w, at((math.sin(q) * r, -math.cos(q) * r, z), (0 if z < 2.6 else -11.5, 0, a)), 0.75, 1.0, 9 if z < 9 else 8, 1.0)
    w.merge(door(GREEN), at((0, -4.12 * math.cos(math.radians(22.5)), 0)))
    light = at((s_ := 1.2, -4.0, 2.3)); lantern(w, tuple(light.translation), 0.6)
    m.join(w, stand(s, x, 0.25, face, k), part(s))
    lamps.append((stand(s, x, 0.25, face, k) @ Vector((1.2, -4.0, 2.3)), 0.7))


def window(m, place, w, h, cell, lit=1.0, trim=TRIM, sill=True, deep=0.055):
    """One of the sixteen in Panes.png, in its frame. It looks along -y."""
    r, c = divmod(cell, 4)
    e = 0.004
    q = Model('q'); q.part = 'x'
    q.quad([(-w / 2, -0.02, -h / 2), (w / 2, -0.02, -h / 2), (w / 2, -0.02, h / 2), (-w / 2, -0.02, h / 2)], 'Panes', '#ffffff', uv=(c / 4 + e, 1 - (r + 1) / 4 + e, (c + 1) / 4 - e, 1 - r / 4 - e), alpha=lit)
    t = 0.07
    for x, z, sx, sz in ((-w / 2 - t / 2, 0, t, h + 2 * t), (w / 2 + t / 2, 0, t, h + 2 * t), (0, h / 2 + t / 2, w, t)): q.box((x, -deep / 2, z), (sx, deep, sz), 'Paint', trim)
    if sill:
        q.box((0, -0.07, -h / 2 - t / 2), (w + 0.24, 0.16, t), 'Stone', '#b9b4a8'); q.box((0, -0.075, -h / 2 + 0.02), (w + 0.2, 0.14, 0.05), 'Snow', SNOW)
    m.merge(q, place)


def door(col, glass=True, cell=None):
    q = Model('d'); q.part = 'x'
    cell = cell if cell is not None else (14 if col == GREEN else 15)
    r, c = divmod(cell, 4); e = 0.004
    q.quad([(-0.5, -0.03, 0), (0.5, -0.03, 0), (0.5, -0.03, 2.55), (-0.5, -0.03, 2.55)], 'Panes', '#ffffff', uv=(c / 4 + e, 1 - (r + 1) / 4 + e, (c + 1) / 4 - e, 1 - r / 4 - e), alpha=1.0)
    for x in (-0.58, 0.58): q.box((x, -0.06, 1.3), (0.16, 0.12, 2.7), 'Stone', '#c2bcae')
    q.box((0, -0.08, 2.68), (1.4, 0.18, 0.2), 'Stone', '#c2bcae'); q.box((0, -0.09, 2.80), (1.36, 0.17, 0.06), 'Snow', SNOW)
    return q


# ---------------------------------------------------------------- the town

def house(seed, w, floors, style, brick, trim=TRIM, shop=False, depth=8.0):
    """A canal house. Its front is at y = 0 and looks along -y."""
    r = np.random.default_rng(seed)
    m = Model('h'); m.part = 'x'
    ground, high = 3.5, 2.95 - 0.12 * floors
    eaves = ground + high * (floors - 1)
    top = eaves + (w * 0.62 if style != 'cornice' else 0.5)
    half = w / 2
    # The front, as one slab with the outline of its gable.
    steps = []
    if style == 'step':
        n = 5
        for i in range(n): steps += [(half - 0.3 - i * (half - 0.75) / n, eaves + i * (top - eaves) / n), (half - 0.3 - i * (half - 0.75) / n, eaves + (i + 1) * (top - eaves) / n)]
        right = [(half, 0), (half, eaves - 0.1), (steps[0][0], eaves - 0.1)] + steps
    elif style == 'neck':
        nw = w * 0.23
        right = [(half, 0), (half, eaves), (nw + 0.55, eaves), (nw + 0.18, eaves + 0.55), (nw, eaves + 1.2), (nw, top), (nw * 0.62, top + 0.3), (0.0, top + 0.62)]
    elif style == 'bell':
        right = [(half, 0), (half, eaves)] + [(half - (half - w * 0.2) * ramp(0, 1, t) ** 0.8, eaves + (top - eaves) * t) for t in np.linspace(0.08, 1, 8)] + [(w * 0.13, top + 0.28), (0, top + 0.4)]
    elif style == 'spout':
        right = [(half, 0), (half, eaves), (0.55, top - 0.2), (0.55, top + 0.35)]
    else:
        right = [(half, 0), (half, top + 0.35)]
    left = [(-x, z) for x, z in reversed(right) if x > 0.001]
    outline = right + left
    m.slab([(x, z) for x, z in outline], 0.35, 'Brick', brick, at((0, 0.35, 0), (90, 0, 0)))
    # Its edge in stone, with snow on every ledge.
    line = right[1 if style != 'cornice' else 1:]
    for q in (1, -1):
        for (xa, za), (xb, zb) in zip(line, line[1:]):
            if abs(zb - za) < 0.02 or style in ('step', 'cornice'):
                if abs(xb - xa) > 0.05 and abs(zb - za) < 0.02: m.box((q * (xa + xb) / 2, 0.14, za + 0.05), (abs(xa - xb) + 0.12, 0.5, 0.1), 'Stone', trim); m.box((q * (xa + xb) / 2, 0.14, za + 0.15), (abs(xa - xb) + 0.06, 0.44, 0.12), 'Snow', SNOW, 0.04, 1)
            else: m.tube([(q * xa, 0.12, za), (q * xb, 0.12, zb)], 0.09, 'Stone', trim, seg=5); m.tube([(q * xa, 0.17, za + 0.09), (q * xb, 0.17, zb + 0.09)], 0.085, 'Snow', SNOW, seg=5)
    if style == 'step': m.box((0, 0.14, top + 0.08), (1.6, 0.5, 0.16), 'Stone', trim); m.box((0, 0.14, top + 0.22), (1.5, 0.44, 0.14), 'Snow', SNOW, 0.05, 1)
    if style == 'neck':
        for q in (1, -1): m.lathe([(0.30, 0), (0.36, 0.1), (0.2, 0.35), (0.09, 0.5), (0.14, 0.62), (0, 0.76)], 'Stone', trim, (q * (half - 0.4), 0.17, eaves + 0.05), seg=8)
        m.box((0, 0.1, top + 0.02), (nw * 2 + 0.3, 0.5, 0.14), 'Stone', trim)
    if style == 'cornice':
        m.box((0, 0.0, top + 0.30), (w + 0.1, 0.75, 0.22), 'Paint', trim, 0.03, 1); m.box((0, 0.06, top + 0.08), (w, 0.55, 0.26), 'Paint', trim); m.box((0, 0.0, top + 0.46), (w + 0.04, 0.72, 0.12), 'Snow', SNOW, 0.04, 1)
        for i in range(int(w / 0.8)): m.box((-half + 0.4 + i * 0.8, -0.16, top + 0.08), (0.12, 0.2, 0.2), 'Paint', trim)
    # The roof, side walls and a chimney.
    if style == 'cornice': ridge, edge = top + 1.6, top - 0.1
    else: ridge, edge = top - 0.3, eaves - 0.15
    for q in (1, -1):
        cs = [(q * half, 0.3, edge), (q * half, depth, edge), (0, depth, ridge), (0, 0.3, ridge)]
        m.quad(cs if q > 0 else cs[::-1], 'Roof' if r.random() < 0.35 else 'Snow', '#cfd6e0')
        ws = [(q * half, 0.0, 0), (q * half, depth, 0), (q * half, depth, edge), (q * half, 0.0, edge)]
        m.quad(ws if q > 0 else ws[::-1], 'Brick', shade(brick, 0.8))
    cx = (0.3 if r.random() < 0.5 else -0.3) * w
    m.box((cx, 3.2, ridge - 0.2), (0.7, 0.9, 1.9), 'Brick', shade(brick, 0.85)); m.box((cx, 3.2, ridge + 0.8), (0.8, 1.0, 0.12), 'Snow', SNOW, 0.04, 1)
    # Windows: fewer the narrower the house, smaller the higher up. Two in three have somebody home.
    n = 2 if w < 5.6 else 3
    gap = w / n
    def cell(f): return int(r.choice([0, 1, 2, 3, 4, 6])) if r.random() < (0.62 if f < 3 else 0.38) else int(r.choice([5, 7]))
    shut = {'step': RED, 'spout': GREEN}.get(style) if r.random() < 0.7 else None
    for f in range(1, floors):
        hh = high * (0.66 if f < floors - 1 else 0.56)
        z = ground + high * (f - 1) + high * 0.5
        for i in range(n):
            x = -half + gap * (i + 0.5)
            window(m, at((x, 0, z)), min(1.12, gap * 0.56), hh, cell(f), r.uniform(0.7, 1.0), trim)
            if shut:
                for q in (-1, 1): m.box((x + q * (min(1.12, gap * 0.56) / 2 + 0.36), -0.03, z), (0.5, 0.06, hh + 0.1), 'Paint', shut)
            else: m.box((x, -0.02, z + hh / 2 + 0.19), (min(1.12, gap * 0.56) + 0.34, 0.06, 0.2), 'Stone', trim)
    # In the gable: a hatch with the beam that furniture is hoisted by.
    if style != 'cornice':
        z = eaves + (top - eaves) * (0.30 if style != 'neck' else 0.40)
        window(m, at((0, 0, z)), 0.8, 1.15, 8 if r.random() < 0.6 else 11, 0.9, trim)
        m.box((0, -0.35, eaves + (top - eaves) * 0.72), (0.14, 0.9, 0.16), 'Wood', '#4b4036'); m.box((0, -0.35, eaves + (top - eaves) * 0.72 + 0.11), (0.15, 0.88, 0.06), 'Snow', SNOW)
        m.ring((0, -0.7, eaves + (top - eaves) * 0.72 - 0.16), 0.05, 0.014, 'Paint', DARK, seg=8, sides=4, rot=(0, 90, 0))
    # The ground floor.
    dx = (-half + gap * 0.5) * (1 if r.random() < 0.5 else -1)
    col = GREEN if r.random() < 0.5 else RED
    rise = 0.0 if shop else 0.62
    m.merge(door(col), at((dx, 0, rise)))
    if rise:
        for i in range(3): m.box((dx, -0.28 - 0.28 * (2 - i) / 1, 0.1 + 0.2 * i - 0.1), (1.7 + 0.2 * (2 - i), 0.32 + 0.0 * i, 0.22), 'Stone', '#8f8b84'); m.box((dx, -0.28 - 0.28 * (2 - i), 0.225 + 0.2 * i - 0.1), (1.6 + 0.2 * (2 - i), 0.28, 0.05), 'Snow', SNOW, 0.015, 1)
        for q in (-1, 1):
            m.tube([(dx + q * 0.92, -0.95, 0.0), (dx + q * 0.92, -0.95, 0.95), (dx + q * 0.88, -0.05, 1.5), (dx + q * 0.88, -0.05, 0.6)], 0.022, 'Twig', DARK, seg=4)
            m.ball((dx + q * 0.92, -0.95, 1.0), 0.05, 'Twig', '#b88a3a', seg=5)
    others = [-half + gap * (i + 0.5) for i in range(n) if abs(-half + gap * (i + 0.5) - dx) > 0.1]
    if shop:
        mid = sum(others) / len(others); wide = gap * len(others) * 0.86
        window(m, at((mid, 0, 1.45)), wide, 1.9, 12 if r.random() < 0.5 else 13, 1.0, shade(col, 1.2))
        a = [RED, BLUE, GREEN, '#a8762a'][int(r.integers(4))]
        k = int(wide / 0.3)
        for i in range(k):  # a striped awning
            x0, x1 = mid - wide / 2 - 0.1 + (wide + 0.2) * i / k, mid - wide / 2 - 0.1 + (wide + 0.2) * (i + 1) / k
            m.quad([(x0, -1.05, 2.45), (x1, -1.05, 2.45), (x1, -0.02, 2.95), (x0, -0.02, 2.95)], 'Paint', a if i % 2 else '#e2ddd0'); m.quad([(x0, -1.05, 2.27), (x1, -1.05, 2.27), (x1, -1.05, 2.45), (x0, -1.05, 2.45)], 'Paint', a if i % 2 else '#e2ddd0')
            m.quad([(x0, -0.02, 2.93), (x1, -0.02, 2.93), (x1, -1.05, 2.43), (x0, -1.05, 2.43)], 'Paint', '#3a3230')
        m.slab([(-wide / 2, -0.7), (wide / 2, -0.75), (wide / 2 + 0.05, -0.05), (-wide / 2 - 0.05, -0.05)], 0.07, 'Snow', SNOW, at((mid, 0, 2.80), (25.5, 0, 0)))
    else:
        for x in others: window(m, at((x, 0, 1.95)), min(1.25, gap * 0.6), 1.85, cell(1), 1.0, trim); m.box((x, -0.02, 3.08), (min(1.25, gap * 0.6) + 0.34, 0.06, 0.22), 'Stone', trim)
    m.box((0, -0.02, 0.3), (w, 0.08, 0.6), 'Stone', '#77736c')
    m.box((0, -0.03, 3.36), (w, 0.1, 0.12), 'Stone', trim)
    # A lamp by the door.
    q = 1 if dx < 0 else -1
    lx = dx + q * 0.85
    m.box((lx, -0.12, 2.45), (0.05, 0.26, 0.05), 'Paint', DARK); lantern(m, (lx, -0.27, 2.25), 0.62)
    return m, Vector((lx, -0.27, 2.25)), top


STYLES = ['step', 'neck', 'bell', 'spout', 'cornice']


def quays(m, TOWN=TOWN, BRIDGES=BRIDGES, seed=40):
    """Quays from TOWN on, with houses, trees and lamps, and bridges over the ice at BRIDGES."""
    for side in (-1, 1):
        s = TOWN
        while s < LAST - 0.5:
            e = min(FIRST + STRETCH * (math.floor((s - FIRST) / STRETCH + 1e-6) + 1), LAST)
            m.part = part(s)
            m.sweep(lambda q: [(5.22, -0.05), (5.22, STREET - 0.16)], s, e, 2, 'Brick', '#6b4a40', side)
            m.sweep(lambda q: [(5.17, STREET - 0.16), (5.17, STREET + 0.02), (5.58, STREET + 0.02), (5.58, STREET - 0.02)], s, e, 2, 'Stone', '#a5a097', side, smooth=20)
            m.sweep(lambda q: [(5.19 + 0.02 * wob(q * 3, side), STREET + 0.02), (5.25, STREET + 0.09 + 0.02 * wob(q * 2.2, side)), (5.42, STREET + 0.10 + 0.02 * wob(q * 1.7, 3)), (5.56 + 0.03 * wob(q * 4, 1), STREET + 0.02)], s, e, 2, 'Snow', SNOW, side)
            m.sweep(lambda q: [(5.58, STREET), (8.2, STREET + 0.05), (10.6, STREET + 0.02), (FRONT + 0.4, STREET)], s, e, 2.5, 'Paving', '#8b8a8c', side)
            m.sweep(lambda q: [(FRONT - 1.55 + 0.18 * wob(q * 2.6, side), STREET - 0.01), (FRONT - 1.1, STREET + 0.12 + 0.04 * wob(q * 3.1, 2)), (FRONT - 0.5, STREET + 0.13), (FRONT + 0.3, STREET + 0.08)], s, e, 2, 'Snow', SNOW, side)
            s = e
        # Where the quay begins: its end wall, in the bank.
        m.part = part(TOWN)
        a = stand(TOWN + 0.05, side * 5.2, 0)
        m.join(_box((0, 0.2, STREET / 2 - 0.05), (0.5, 0.5, STREET + 0.3), 'Stone', '#a5a097'), a, part(TOWN))
        m.join(_box((0, 0.2, STREET + 0.13), (0.46, 0.46, 0.08), 'Snow', SNOW), a, part(TOWN))
        # Houses, shoulder to shoulder except for a few alleys.
        s, i = TOWN + 5.5, 0
        r = np.random.default_rng(seed + side)
        last = None
        while s < LAST + 14:
            w = float(r.uniform(5.0, 7.0))
            near = min(abs(s + w / 2 - b) for b in BRIDGES)
            alley = near < 4.2 and last != 'alley'
            if alley: s += 3.4; last = 'alley'; continue
            style = STYLES[int(r.integers(5))]
            while style == last: style = STYLES[int(r.integers(5))]
            mid = s + w / 2
            # In a bend the fronts fan out or crowd together: as wide as the ground there is.
            room = 1 - bend(mid) * side * FRONT
            tall = int(r.choice([3, 4, 4, 5])) if s < 930 else int(r.choice([4, 5]))
            h, lamp, top = house(1000 + i + (side + 1) * 500, w, tall, style, (BRICKS if r.random() < 0.72 else PAINTED)[int(r.integers(6 if r.random() < 0.3 else 5))], TRIM if r.random() < 0.75 else '#c9b98f', shop=r.random() < 0.34)
            place = stand(mid if mid < LAST else mid, side * FRONT, STREET, -90 * side)
            m.join(h, place, part(mid)); fronts.append((place, w, top + 1.2))
            lamps.append((place @ lamp, 0.35))
            s += w / room + 0.04; last = style; i += 1
        # Lanterns and elms, turn by turn, along the edge.
        for k, s in enumerate(np.arange(TOWN + 9, LAST - 14, 13.0)):
            if min(abs(s - b) for b in BRIDGES) < 5.5: continue
            q = s + (6.5 if side > 0 else 0)
            if (k + (side > 0)) % 2 == 0: light_up(m, q, side * 5.95, STREET, 'town', 0)
            elif abs(q - LENGTH) > 26:
                t, hang = tree(300 + k % 5, 7.0 + (k % 3) * 0.5, True)
                place = stand(q, side * 6.5, STREET, k * 77.0)
                m.join(t, place, part(q))
                for h in hang[::3]:
                    p = place @ Vector(h); m.part = part(q)
                    bulb(m, p, 0.035, WHITE)
        # Bollards, benches, bicycles under the snow.
        for s in np.arange(TOWN + 3, LAST - 4, 4.3):
            if min(abs(s - b) for b in BRIDGES) < 4: continue
            m.part = part(s); p = spot(s, side * 5.75, STREET)
            if r.random() < 0.5: m.lathe([(0.11, 0), (0.10, 0.5), (0.13, 0.55), (0.12, 0.67)], 'Twig', '#1c2422', tuple(p), seg=6, caps=False); m.lathe([(0.115, 0.66), (0.07, 0.74), (0, 0.76)], 'Twig', SNOW, tuple(p), seg=7, caps=False)
            elif r.random() < 0.4: m.put(bicycle(int(r.integers(4))), s, side * 6.6, STREET, 90 * side + r.normal(0, 8))


def _box(c, s, mat, col):
    m = Model('b'); m.part = 'x'; m.box(c, s, mat, col); return m


def bicycle(k):
    """Dutch, leaning on its stand, snow on the saddle."""
    m = Model('bike'); m.part = 'x'
    c = ('#1b1e22', '#23435f', '#5a2420', '#1f4a38')[k]
    for y in (-0.55, 0.55):
        m.ring((0, y, 0.35), 0.33, 0.022, 'Twig', '#121416', rot=(0, 90, 0), seg=14, sides=4)
        for a in (0, 60, 120): q = math.radians(a); m.tube([(0, y + math.cos(q) * 0.32, 0.35 + math.sin(q) * 0.32), (0, y - math.cos(q) * 0.32, 0.35 - math.sin(q) * 0.32)], 0.006, 'Twig', '#8a8f94', seg=3, caps=False)
    for a, b in (((0, 0.55, .35), (0, 0.18, .3)), ((0, 0.18, .3), (0, 0.32, .86)), ((0, 0.18, .3), (0, -0.36, .74)), ((0, .55, .35), (0, .3, .74)), ((0, -.55, .35), (0, -.38, .98)), ((0, .28, .66), (0, -.36, .74))): m.tube([a, b], 0.018, 'Twig', c, seg=4, caps=False)
    m.tube([(-0.27, -0.2, 1.02), (-0.22, -0.36, 1.05), (0, -0.4, 1.0), (0.22, -0.36, 1.05), (0.27, -0.2, 1.02)], 0.014, 'Twig', '#8a8f94', seg=4)
    m.box((0, 0.33, 0.9), (0.16, 0.26, 0.07), 'Twig', '#2a1d16', 0.02, 1); m.box((0, 0.33, 0.96), (0.15, 0.24, 0.06), 'Twig', SNOW, 0.025, 1)
    m.box((0, 0.62, 0.74), (0.12, 0.34, 0.03), 'Twig', '#17191c'); m.box((0, 0.62, 0.78), (0.12, 0.32, 0.05), 'Twig', SNOW, 0.02, 1)
    q = Model('bike'); q.part = 'x'; q.merge(m, at((0, 0, 0), (0, 7, 0))); return q


def bridge(m, s, crowd=False, wide=5.4, look=('Brick', '#7d4636', '#6d3d31', '#5d3a30'), year='1652'):
    """A brick arch over the canal, picked out in bulbs. look: what it's made of, and the colours of its sides, its parapet and its vault."""
    b = Model('b'); b.part = 'x'
    span, low, rise = 5.22, 0.72, 2.85  # half the opening, where the arch springs, how much it rises
    n = 18
    arch = [(span * math.cos(math.pi * i / n), low + rise * math.sin(math.pi * i / n) ** 0.92) for i in range(n + 1)]
    deck = lambda x: STREET + 0.05 + 3.15 * ramp(12.5, 1.5, abs(x)) ** 0.9 if abs(x) < 12.5 else STREET
    y = wide / 2
    xs = sorted(set([round(a[0], 4) for a in arch] + [-12.5, -10.5, -8.5, -6.8, 6.8, 8.5, 10.5, 12.5]))
    under = lambda x: next((za + (zb - za) * (x - xa) / (xb - xa) for (xa, za), (xb, zb) in zip(arch, arch[1:]) if min(xa, xb) - 1e-6 <= x <= max(xa, xb) + 1e-6), None)
    for f in (-1, 1):
        for a, c in zip(xs, xs[1:]):
            inside = abs((a + c) / 2) < span
            la, lc = (under(a), under(c)) if inside else (0.0, 0.0)
            q = [(a, f * y, la), (c, f * y, lc), (c, f * y, deck(c) + 0.0), (a, f * y, deck(a) + 0.0)]
            b.quad(q if f < 0 else q[::-1], look[0], look[1])
        # The ring of stones round the arch, the ledge, the parapet and the snow on it.
        for i in range(n):
            (xa, za), (xb, zb) = arch[i], arch[i + 1]
            k = 1.09
            q = [(xa, f * (y + 0.07), za), (xa * k, f * (y + 0.07), low + (za - low) * 1.10 + 0.03), (xb * k, f * (y + 0.07), low + (zb - low) * 1.10 + 0.03), (xb, f * (y + 0.07), zb)]
            b.quad(q if f < 0 else q[::-1], 'Stone', '#c2bcae' if i % 2 else '#a9a396')
            b.quad([(xa, f * y, za), (xb, f * y, zb), (xb, f * (y + 0.07), zb), (xa, f * (y + 0.07), za)], 'Stone', '#a9a396')
        line = [(x, f * (y + 0.02), deck(x)) for x in np.linspace(-12.4, 12.4, 23)]
        for p, q in zip(line, line[1:]):
            p, q = Vector(p), Vector(q)
            def bar(z0, z1, t, mat, col):
                bm = bmesh.new()
                vs = [bm.verts.new(v + Vector((0, dy, z))) for v in (p, q) for dy, z in ((-t, z0), (t, z0), (t, z1), (-t, z1))]
                for i in range(4): bm.faces.new((vs[i], vs[(i + 1) % 4], vs[4 + (i + 1) % 4], vs[4 + i]))
                bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
                b.add(bm, mat, col, smooth=20)
            bar(-0.06, 0.1, 0.14, 'Stone', '#b9b4a8'); bar(0.1, 0.72, 0.10, look[0], look[2]); bar(0.72, 0.86, 0.16, 'Stone', '#c2bcae'); bar(0.86, 0.96, 0.14, 'Snow', SNOW)
    for a, c in zip(xs, xs[1:]):
        b.quad([(a, -y, deck(a)), (c, -y, deck(c)), (c, y, deck(c)), (a, y, deck(a))], 'Paving', '#8b8a8c')
        if abs((a + c) / 2) < span: b.quad([(a, y, under(a)), (c, y, under(c)), (c, -y, under(c)), (a, -y, under(a))], look[0], look[3])
    for q in (-1, 1): b.quad([(q * span, -y * q, 0), (q * span, y * q, 0), (q * span, y * q, low), (q * span, -y * q, low)], 'Stone', '#8f8b84')
    b.box((0, -y - 0.12, 4.0), (0.8, 0.12, 0.8), 'Stone', '#c2bcae', 0.03, 1); b.text(year, (0, -y - 0.19, 4.0), 0.3, 'Paint', '#3a3632', 0.01, fine=1); b.box((0, y + 0.12, 4.0), (0.8, 0.12, 0.8), 'Stone', '#c2bcae', 0.03, 1)
    place = stand(s, 0, 0, 180)  # whoever comes along sees its front
    m.join(b, place, part(s))
    m.part = part(s)
    for f in (-1, 1):
        for i in range(1, 2 * n):
            t = math.pi * i / (2 * n)
            p = place @ Vector((span * 1.10 * math.cos(t), f * (y + 0.13), low + (rise * math.sin(t) ** 0.92) * 1.13 + 0.05))
            bulb(m, p, 0.05, WHITE)
        for x in (-7.2, 7.2):
            pst, c = lamp_post('town')
            w = place @ at((x, f * (y - 0.55), deck(x)))
            m.join(pst, w, part(s)); lamps.append((w @ Vector(c), 0.8))
    if crowd is not None:
        for x in np.arange(-6.0, 6.1, 0.72 if crowd else 2.1):
            if dice.random() < (0.95 if crowd else 0.7): people_at(s - (wide / 2 - 0.45), x + dice.normal(0, 0.1), deck(x), 180)


def people_at(s, x, h, face): folk.append((s, x, h, face))


def drawbridge(m, s):
    """White, wide open, its two halves up against the sky."""
    d = Model('d'); d.part = 'x'
    W, WD = '#d9d7cf', '#8a8b88'
    # This is the right half: the canal is towards -x. The beam on top and the leaf hang together by their chains, so they tilt alike.
    up, hinge, top = 62.0, (-0.45, 1.5), (0.25, 6.7)
    lift = lambda x, z, y=0.0: at((x, y, z), (0, -(90 - up), 0))  # its z runs along the leaf
    d.box((0.45, 0, 0.55), (1.7, 4.4, 1.5), 'Brick', '#6b4a40'); d.box((0.45, 0, 1.36), (1.9, 4.6, 0.14), 'Stone', '#a5a097'); d.box((0.75, 0, 1.47), (1.2, 4.4, 0.1), 'Snow', SNOW, 0.04, 1)
    for y in (-1.75, 1.75):
        d.box((top[0], y, 4.0), (0.32, 0.32, 5.3), 'Paint', W, 0.03, 1)
        d.tube([(top[0], y, 4.8), (2.1, y, 1.4)], 0.1, 'Paint', W, seg=5)
        d.join(_box((0, 0, 0.55), (0.30, 0.24, 8.3), 'Paint', W), lift(*top, y)); d.join(_box((-0.18, 0, 0.55), (0.06, 0.22, 8.2), 'Snow', SNOW), lift(*top, y))
        a, b = lift(*top, y) @ Vector((0, 0, 4.6)), lift(*hinge, y) @ Vector((-0.1, 0, 5.1))
        d.tube([a, b], 0.03, 'Twig', '#17191c', seg=4)
    d.box((top[0], 0, 6.55), (0.32, 3.9, 0.4), 'Paint', W, 0.03, 1); d.box((top[0], 0, 6.8), (0.3, 3.9, 0.1), 'Snow', SNOW, 0.03, 1); d.box((top[0], 0, 5.5), (0.14, 3.4, 0.14), 'Paint', W)
    d.join(_box((0, 0, -3.3), (0.6, 3.8, 0.6), 'Paint', WD), lift(*top))
    leaf = lift(*hinge)
    d.join(_box((0, 0, 2.6), (0.16, 3.7, 5.2), 'Wood', '#6d6459'), leaf)
    for y in (-1.8, 0, 1.8): d.join(_box((0.14, y, 2.6), (0.18, 0.18, 5.2), 'Paint', W), leaf); d.join(_box((-0.14, y, 2.6), (0.14, 0.14, 5.2), 'Paint', W), leaf)
    for z in (0.5, 1.8, 3.1, 4.4): d.join(_box((0.12, 0, z), (0.12, 3.7, 0.16), 'Paint', W), leaf)
    d.join(_box((0, 0, 5.24), (0.24, 3.7, 0.1), 'Snow', SNOW), leaf)
    # The road up to it.
    d.box((5.2, 0, 0.55), (7.8, 4.0, 1.5), 'Brick', '#6b4a40'); d.box((5.2, 0, 1.36), (7.9, 4.2, 0.14), 'Snow', '#d5d8dc', 0.05, 1)
    d.join(_box((1.6, 0, 0), (3.4, 4.0, 0.2), 'Snow', '#d5d8dc'), at((8.9, 0, 1.30), (0, 9, 0)))
    for y in (-1.95, 1.95):
        for x in np.arange(1.9, 9.2, 1.4): d.box((x, y, 1.85), (0.09, 0.09, 0.95), 'Paint', W); d.box((x, y, 2.34), (0.12, 0.12, 0.06), 'Snow', SNOW)
        d.box((5.4, y, 2.22), (7.2, 0.06, 0.09), 'Paint', W); d.box((5.4, y, 1.85), (7.2, 0.05, 0.07), 'Paint', W)
    for side in (-1, 1):
        place = stand(s, side * 5.6, 0, 180 if side > 0 else 0)
        m.join(d, place, part(s)); m.part = part(s)
        for y in (-1.93, 1.93):
            for z in np.arange(1.7, 6.8, 0.42): bulb(m, place @ Vector((top[0], y, z)), 0.045, WHITE)
        for i in range(1, 9): bulb(m, place @ (leaf @ Vector((-0.25, 0, i * 0.6))), 0.045, WHITE)
        for y in (-1.2, 1.2):
            p = place @ Vector((0.05, y, 5.5)); m.ball(tuple(p), 0.13, 'Glow', '#ff3a20', seg=8); bulbs.append((p, '#ff3a20'))
        lamps.append((place @ Vector((-0.6, 0, 5.2)), 0.7))


def gate(m, s, words, col, folk_too=False):
    """A banner over the ice, between two poles, with flags and bulbs. It reads from the start's side."""
    h, w = 4.7, 5.55
    base = lambda x: STREET if s > TOWN else 0.3
    g = Model('g'); g.part = 'x'
    b = base(0)
    for q in (-1, 1):
        for dy in (-0.32, 0.32):
            g.box((q * w, dy, (b + h + 0.9) / 2), (0.09, 0.09, h + 0.9 - b), 'Paint', '#c9ccd0')
        for i in range(9):
            z = b + 0.2 + i * (h + 0.4 - b) / 9; k = (h + 0.4 - b) / 9
            g.tube([(q * w, -0.32, z), (q * w, 0.32, z + k)] if i % 2 else [(q * w, 0.32, z), (q * w, -0.32, z + k)], 0.022, 'Paint', '#aeb3b8', seg=4, caps=False)
        g.box((q * w, 0, h + 0.95), (0.22, 0.8, 0.1), 'Snow', SNOW, 0.03, 1)
    for dy in (-0.32, 0.32):
        for z in (h - 0.02, h + 0.86): g.box((0, dy, z), (2 * w, 0.07, 0.07), 'Paint', '#c9ccd0')
    g.box((0, -0.38, h + 0.42), (9.9, 0.05, 0.98), 'Paint', col)
    g.box((0, 0.38, h + 0.42), (9.9, 0.05, 0.98), 'Paint', col)
    g.box((0, 0, h + 0.93), (10.0, 0.8, 0.07), 'Snow', SNOW, 0.02, 1)
    g.text(words, (0, -0.42, h + 0.42), 0.86, 'Paint', '#f4f1e6', 0.012)
    if words == 'FINISH':
        for q in (-1, 1):
            for i in range(9):
                for j in range(4):
                    if (i + j) % 2: g.box((q * (2.75 + i * 0.245), -0.415, h + 0.055 + j * 0.245), (0.245, 0.02, 0.245), 'Paint', '#f4f1e6')
                    else: g.box((q * (2.75 + i * 0.245), -0.413, h + 0.055 + j * 0.245), (0.245, 0.02, 0.245), 'Paint', '#15171a')
    place = stand(s, 0, 0, 180)
    m.join(g, place, part(s)); m.part = part(s)
    for z in (h - 0.12, h + 0.97):
        for x in np.arange(-4.9, 4.95, 0.35):
            p = place @ Vector((x, -0.44, z)); bulb(m, p, 0.04, WHITE)
    lamps.append((place @ Vector((-2.6, -1.4, h - 0.3)), 1.3)); lamps.append((place @ Vector((2.6, -1.4, h - 0.3)), 1.3))


def flags(m, a, b, n):
    """Paper flags on a line."""
    a, b = Vector(a), Vector(b)
    pts = [a.lerp(b, i / n) - Vector((0, 0, 0.55 * 4 * (i / n) * (1 - i / n))) for i in range(n + 1)]
    m.tube(pts, 0.007, 'Twig', '#d8d8d8', seg=3, caps=False)
    for i, (p, q) in enumerate(zip(pts, pts[1:])):
        c = (p + q) / 2
        bm = bmesh.new(); bm.faces.new([bm.verts.new(v) for v in (p.lerp(q, 0.12), c - Vector((0, 0, 0.34)), p.lerp(q, 0.88))])
        m.add(bm, 'Twig', ('#b3262a', '#e7e3d6', '#2a4f94', '#e0872a')[i % 4], smooth=0)


def stall(m, s, x, words, face, col):
    """Hot chocolate and pea soup."""
    t = Model('t'); t.part = 'x'
    for a in (-1.6, 1.6):
        for b in (-1.0, 1.0): t.box((a, b, 1.15), (0.09, 0.09, 2.5), 'Wood', '#5a4a3a')
    t.box((0, -1.0, 0.5), (3.3, 0.08, 1.0), 'Wood', '#7a5a3a'); t.box((0, -1.05, 1.04), (3.5, 0.5, 0.07), 'Wood', '#a37a4c')
    t.box((0, 1.0, 1.2), (3.3, 0.06, 2.4), 'Wood', '#5a4a3a')
    n = 11
    for i in range(n):
        a, b = -1.9 + 3.8 * i / n, -1.9 + 3.8 * (i + 1) / n
        for q in (-1, 1):
            v = [(a, q * 1.45, 2.25), (b, q * 1.45, 2.25), (b, 0, 3.0), (a, 0, 3.0)]
            t.quad(v if q < 0 else v[::-1], 'Paint', col if i % 2 else '#e8e2d2'); t.quad(v[::-1] if q < 0 else v, 'Paint', '#40302a')
        t.quad([(a, -1.45, 2.05), (b, -1.45, 2.05), (b, -1.45, 2.25), (a, -1.45, 2.25)], 'Paint', col if i % 2 else '#e8e2d2')
    for q in (-1, 1): t.slab([(-1.8, -1.2), (1.8, -1.15), (1.8, 0), (-1.8, 0)], 0.08, 'Snow', SNOW, at((0, 0, 3.02), (0, 0, 0 if q < 0 else 180)) @ at((0, 0, 0), (27.5, 0, 0)))
    t.box((0, -1.5, 2.62), (2.5, 0.05, 0.5), 'Wood', '#3a2c22', rot=(0, 0, 0)); t.text(words, (0, -1.54, 2.62), 0.3, 'Paint', '#f0dfb0', 0.008, fine=1)
    t.lathe([(0.2, 0), (0.22, 0.05), (0.22, 0.38), (0.19, 0.4), (0.0, 0.42)], 'Metal', '#a8743a', (-0.9, -0.9, 1.08), seg=14); t.lathe([(0.17, 0), (0.19, 0.3), (0.0, 0.33)], 'Metal', '#8f979d', (-0.35, -0.95, 1.08), seg=12)
    for i in range(6): t.cyl((0.35 + (i % 3) * 0.16, -1.1 + (i // 3) * 0.15, 1.12), 0.045, 0.1, 'Paint', ('#e8e2d2', RED, BLUE)[i % 3], seg=8)
    place = stand(s, x, 0.98 if s < TOWN else STREET, face)
    m.join(t, place, part(s)); m.part = part(s)
    garland(m, place @ Vector((-1.9, -1.5, 2.2)), place @ Vector((1.9, -1.5, 2.2)), 0.12, 11, (WHITE, '#ff7a4a', WHITE, '#8fd0ff'))
    p = place @ Vector((0, -0.2, 2.1)); lamps.append((p, 1.1)); m.ball(tuple(p), 0.09, 'Glow', WARM, seg=8)
    people_at(s, x + 0.0, 0.98 if s < TOWN else STREET, face)
    f = math.radians(face)
    for a, b in ((-1.1, -1.9), (0.2, -2.0), (1.2, -1.8), (2.2, -2.3)):
        w = Vector((-a * 1.0, b, 0))
        # Customers: their backs to the ice, or chatting.
        ds, dx = math.cos(f) * -b - math.sin(f) * a, math.sin(f) * -b + math.cos(f) * a
        people_at(s + ds, x + dx, 0.98 if s < TOWN else STREET, face + 180 + dice.normal(0, 30))


def farm(m, s, x, face, k=1.0, seed=0):
    f = Model('f'); f.part = 'x'
    f.box((0, 4.5, 1.3), (8.5, 9, 2.9), 'Brick', '#7a4334')
    f.box((0, -0.02, 0.2), (8.5, 0.1, 0.7), 'Stone', '#6f6a62')
    r = [(-5.0, -0.7, 2.5), (5.0, -0.7, 2.5), (5.0, 9.7, 2.5), (-5.0, 9.7, 2.5)]; a, b = (0, 1.8, 7.2), (0, 7.6, 7.2)
    for q, n in (((r[0], r[1], a), 0), ((r[1], r[2], b, a), 1), ((r[2], r[3], b), 0), ((r[3], r[0], a, b), 1)):
        bm = bmesh.new(); bm.faces.new([bm.verts.new(v) for v in q]); f.add(bm, 'Thatch' if n == 0 else 'Snow', '#63584a' if n == 0 else SNOW, smooth=1)
        bm = bmesh.new(); bm.faces.new([bm.verts.new((v[0], v[1], v[2] - 0.35)) for v in reversed(q)]); f.add(bm, 'Thatch', '#40382f', smooth=1)
    for q in (r[:2], r[1:3], r[2:], (r[3], r[0])): f.quad([tuple(Vector(q[0]) - Vector((0, 0, 0.35))), tuple(Vector(q[1]) - Vector((0, 0, 0.35))), q[1], q[0]], 'Thatch', '#4c4338')
    f.tube([a, b], 0.2, 'Snow', SNOW, seg=6); f.box((0, 3.6, 7.6), (0.7, 0.9, 1.5), 'Brick', '#6b3a32'); f.box((0, 3.6, 8.4), (0.8, 1.0, 0.12), 'Snow', SNOW, 0.04, 1)
    f.merge(door(GREEN), at((0, 0, 0.1)))
    for q, c in ((-2.9, 8), (-1.55, 9), (1.55, 10), (2.9, 9)):
        window(f, at((q, 0, 1.45)), 0.85, 1.25, c, 1.0)
        for e in (-1, 1): f.box((q + e * 0.6, -0.03, 1.45), (0.26, 0.05, 1.3), 'Paint', GREEN)
    window(f, at((0, 0.35, 4.0), (-30, 0, 0)), 0.8, 0.9, 9, 0.9)
    for q, c in ((2.0, 9), (5.5, 8)): window(f, at((4.25, q, 1.45), (0, 0, 90)), 0.85, 1.1, c, 1.0); window(f, at((-4.25, q, 1.45), (0, 0, -90)), 0.85, 1.1, c, 1.0)
    lantern(f, (0.9, -0.25, 2.2), 0.6)
    place = stand(s, x, 0.25, face, k)
    m.join(f, place, part(s)); lamps.append((place @ Vector((0.9, -0.25, 2.2)), 0.8))


def church(m, s, x, face, tall):
    c = Model('c'); c.part = 'x'
    b = '#6e4a40'
    c.box((0, 3, tall * 0.28), (6.4, 6.4, tall * 0.56), 'Brick', b)
    for q in (-1, 1):
        for y in (-0.2, 6.2): c.box((q * 3.2, y, tall * 0.27), (0.8, 0.8, tall * 0.54), 'Stone', '#8f8a80')
    for z in (0.28, 0.42, 0.56): c.box((0, 3, tall * z), (7.0, 7.0, 0.35), 'Stone', '#a9a396'); c.box((0, 3, tall * z + 0.24), (6.9, 6.9, 0.14), 'Snow', SNOW)
    for z, h in ((0.20, 5), (0.35, 3.4), (0.49, 3.4)):
        for q in (-1.3, 1.3): window(c, at((q, -0.2, tall * z)), 1.3, h, 2 if z > 0.3 else 0, 0.75)
    # The clock, lit.
    c.cyl((0, -0.6, tall * 0.60), 1.45, 0.3, 'Stone', '#c2bcae', rot=(90, 0, 0), seg=28); c.cyl((0, -0.77, tall * 0.60), 1.25, 0.05, 'Glow', '#6b5a38', rot=(90, 0, 0), seg=28)
    for a, l in ((35, 0.75), (-58, 1.1)): q = math.radians(a); c.tube([(0, -0.83, tall * 0.60), (math.sin(q) * l, -0.83, tall * 0.60 + math.cos(q) * l)], 0.06, 'Paint', DARK, seg=4)
    eight = lambda r, z: [(r * math.cos(math.radians(22.5 + 45 * i)), 3 + r * math.sin(math.radians(22.5 + 45 * i)), z) for i in range(8)]
    lv = [(3.3, .56), (3.1, .66), (2.6, .67), (2.4, .77), (2.9, .775), (1.7, .83), (1.3, .84), (1.2, .89), (1.5, .895), (0.0, 1.0)]
    for i, ((ra, za), (rb, zb)) in enumerate(zip(lv, lv[1:])):
        bm = bmesh.new()
        A, B = [bm.verts.new(p) for p in eight(ra, za * tall)], [bm.verts.new(p) for p in eight(max(rb, 0.02), zb * tall)]
        for j in range(8): bm.faces.new((A[j], A[(j + 1) % 8], B[(j + 1) % 8], B[j]))
        c.add(bm, 'Snow' if rb < ra - 0.35 and i in (1, 5) else 'Stone' if i < 5 else 'Paint', '#8d99a3' if i > 5 else '#a9a396' if i not in (1, 5) else SNOW, smooth=1)
    c.ball((0, 3, tall + 0.2), 0.25, 'Metal', '#d9a441', seg=10); c.tube([(0, 3, tall), (0, 3, tall + 1.8)], 0.05, 'Metal', '#d9a441', seg=5)
    # The nave behind it.
    c.box((0, 16, 5), (11, 20, 10), 'Brick', b)
    for q in (1, -1): cs = [(q * 6, 6, 9.8), (q * 6, 26, 9.8), (0, 26, 16.5), (0, 6, 16.5)]; c.quad(cs if q > 0 else cs[::-1], 'Snow', '#cfd6e0')
    m.join(c, stand(s, x, 0.6, face), part(s))
    lamps.append((stand(s, x, 0.6, face) @ Vector((0, -4, 3)), 3.0))


def stand_rows(m, s0, s1, side):
    """Benches in rows by the finish."""
    for i in range(4):
        x, h = 7.1 + i * 0.85, STREET + 0.25 + i * 0.42
        for s in np.arange(s0, s1 - 0.1, 3.0):
            b = _box((0, 0, 0), (0.42, 3.0, 0.07), 'Wood', '#7a6248'); b.box((0, 0, -0.22), (0.08, 2.9, 0.4), 'Wood', '#54463a')
            m.join(b, stand(s + 1.5, side * x, h), part(s))
        for s in np.arange(s0 + 0.35, s1, 0.62):
            if dice.random() < 0.88: people_at(s + dice.normal(0, 0.06), side * (x + (0.35 if i else 0.1)), h - 0.28 if i else h - 0.25, -90 * side + dice.normal(0, 14))
    m.part = part(s0)


def onlookers():
    """Everybody else: a few along the dikes, a crowd in town."""
    for side in (-1, 1):
        for s in np.arange(-14, 26, 0.75):  # at the start
            if dice.random() < 0.55: people_at(s + dice.normal(0, 0.2), side * (8.6 + dice.uniform(-0.2, 1.6)), 0.97, -90 * side + dice.normal(0, 20))
        s = 30.0
        while s < TOWN - 10:
            for i in range(int(dice.integers(1, 4))):
                if abs(s - OPEN) > 6: people_at(s + i * 0.65 + dice.normal(0, 0.1), side * dice.uniform(8.5, 9.6), 0.98, -90 * side + dice.normal(0, 28))
            s += dice.uniform(9, 24)
        s = TOWN + 6
        while s < LENGTH - 14:
            k = ramp(TOWN, LENGTH - 60, s)
            for i in range(int(dice.integers(1, 5))):
                if min(abs(s - b) for b in BRIDGES) > 5: people_at(s + i * 0.62 + dice.normal(0, 0.1), side * dice.uniform(6.2, 7.4), STREET + 0.03, -90 * side + dice.normal(0, 22))
            s += dice.uniform(2.5, 5) + (1 - k) * 5
        for s in np.arange(LENGTH + 36, LAST - 16, 0.9): people_at(s, side * dice.uniform(6.0, 7.6), STREET + 0.03, -90 * side + dice.normal(0, 22))


def up(s): return 0.95 if s < TOWN else STREET


def Make():
    for l in (lamps, bulbs, folk, fronts): l.clear()
    m = Land()
    fields(m)
    # Trees along the fields: pollards in rows, a few elms further off.
    pollards = [willow(i) for i in range(6)]
    k = 0
    for side, s0, s1, x, gap in ((-1, 24, 58, 12.4, 8), (1, 100, 196, 12.6, 8.5), (-1, 118, 190, 12.8, 9), (1, 262, 372, 12.6, 8.5), (-1, 262, 300, 12.6, 9), (-1, 398, 486, 12.4, 8.5), (1, 430, 440, 13, 8), (1, -40, 10, 13, 9), (-1, -40, 6, 13, 9)):
        for s in np.arange(s0, s1, gap):
            m.put(pollards[k % 6], s + dice.normal(0, 0.5), side * (x + dice.normal(0, 0.3)), 0.7, dice.uniform(0, 360), dice.uniform(0.9, 1.15)); k += 1
    elms = [tree(50 + i, 9)[0] for i in range(3)]
    for i, (s, x) in enumerate(((20, 42), (44, 50), (120, -44), (150, 45), (168, 52), (186, 40), (262, 48), (288, -60), (300, -48), (366, -36), (392, 38), (418, -40), (470, -30), (484, 28), (492, -24), (505, 30), (-20, -40), (-10, 38), (236, -38), (250, -30))): m.put(elms[i % 3], s, x, 0.2, i * 67, dice.uniform(0.9, 1.35))
    for q in MILLS: windmill(m, *q)
    farm(m, 150, 28, -90, 1.0); farm(m, 284, -30, 90, 0.95); farm(m, 404, 27, -80, 0.9); farm(m, 24, 34, -90, 0.9); farm(m, 462, -26, 90, 0.95)
    for i, s in enumerate(np.arange(8, TOWN - 14, 27)):
        if abs(s - OPEN) < 8: s += 9
        light_up(m, s, (7.9 if i % 2 else -7.9), 0.86, 'field', -90 if i % 2 else 90)
    drawbridge(m, OPEN)
    quays(m)
    for b in BRIDGES: bridge(m, b)
    bridge(m, END, True, 6.0)
    gate(m, 2.0, 'START', BLUE); gate(m, LENGTH, 'FINISH', '#a3201f')
    # Strings of lights and flags.
    for s in (612, 640, 720, 744, 790, 820, 850, 880, 905, 922, 958, 976):
        m.part = part(s); h = STREET + 5.6
        garland(m, spot(s, -FRONT + 0.1, h), spot(s + 1.5, FRONT - 0.1, h + 0.2), 1.5, 26, (WHITE, WHITE, '#ffb35a'))
    for s in (-8, 14, 26): m.part = part(s); post = 3.4; [m.box(tuple(spot(s, q * 6.2, 2.0)), (0.1, 0.1, 3.8), 'Wood', '#5a4a3a') for q in (-1, 1)]; flags(m, spot(s, -6.2, post + 0.4), spot(s, 6.2, post + 0.4), 22)
    for s in (931, 949, 967): m.part = part(s); flags(m, spot(s, -FRONT + 0.1, 6.0), spot(s, FRONT - 0.1, 6.0), 40)
    stall(m, 40, 10.2, 'KOEK & ZOPIE', -90, RED); stall(m, 232, -10.2, 'SNERT', 90, GREEN); stall(m, 590, 9.0, 'GLÜHWEIN', -90, BLUE); stall(m, 772, -9.0, 'CHOCOMEL', 90, '#a8762a'); stall(m, 900, 9.0, 'OLIEBOLLEN', -90, RED)
    stand_rows(m, 928, 952, -1); stand_rows(m, 928, 952, 1)
    church(m, 1046, 25, 180, 40.0); church(m, 640, -62, 90, 34.0)
    # Something behind the last bridge.
    for i, x in enumerate(np.arange(-22, 23, 6.2)):
        h, lamp, _ = house(2000 + i, 6.0, int(dice.integers(3, 6)), STYLES[i % 5], BRICKS[i % 10], shop=i % 3 == 0)
        m.join(h, stand(1036, float(x), STREET, 180), part(LAST - 1)); fronts.append((stand(1036, float(x), STREET, 180), 6.0, _ + 1.2)); lamps.append((stand(1036, float(x), STREET, 180) @ lamp, 0.35))
    m.part = part(LAST - 1)
    m.sweep(lambda q: [(-24, STREET), (24, STREET)], 1020, 1037, 8, 'Paving', '#8b8a8c'); m.join(_box((0, 0, 0.5), (10.6, 0.4, 1.3), 'Brick', '#6b4a40'), stand(1020.2, 0), part(LAST - 1))
    onlookers()
    return m


def places(mills=MILLS):
    """What the game puts there itself, a line each. Places are Unity's."""
    out = []
    for p, k in lamps: out.append(f'lamp {-p.x:.2f} {p.z:.2f} {-p.y:.2f} {k:.2f}')
    for p, c in bulbs: r, g, b = rgb(c); out.append(f'bulb {-p.x:.2f} {p.z:.2f} {-p.y:.2f} {r:.2f} {g:.2f} {b:.2f}')
    for s, x, turned, k in mills:
        q = stand(s, x, 0.25, 90 if x < 0 else -90, k) @ Vector((0, -3.5, 12.35))
        a, b, way = course(s, x)
        out.append(f'sails {-q.x:.2f} {q.z:.2f} {-q.y:.2f} {math.degrees(way) + (90 if x < 0 else -90):.1f} {turned:.2f} {k:.2f}')
    for s, x, h, face in folk: out.append(f'folk {s:.2f} {x:.2f} {h:.2f} {face:.0f}')
    return '\n'.join(out) + '\n'
