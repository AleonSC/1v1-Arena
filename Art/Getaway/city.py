"""The city itself, from city.json, which the game writes (Tools > 1v1 Arena > Write City Layout For Blender, or see README.md): the same numbers that the cars run into.
Parts:  Block00 to Block35   the ground of a block, and whatever stands on it that isn't a house (those are put there by the game) or a prop
        Canal, Bridges, Rim, Tunnel, Harbour, Highway, Skyline      Road and Water are flat, and have shaders of their own."""
from bench import *
import landmarks as L

HALF, BUILT, KERB = 27.0, 23.0, 0.14
PITCH, EDGE, RIM = CITY['pitch'], CITY['edge'], 215.0
LOW, HIGH = 92.0, 112.0
line = lambda i: PITCH * i - EDGE
LIGHTS = []  # x, y, z, colour, how strong


def place(p, q, x, z, face, y=KERB):
    """A landmark onto its lot."""
    m = put(x, z, 90 * face, y)
    p.merge(q, m, part=p.part)
    for a, b, c, col, strong in q.lights:
        v = m @ G(a, b, c)
        LIGHTS.append((-v.x, v.z, -v.y, col, strong))


def rail(p, a, b, y=0.0, tall=1.0, col='#3a4048'):
    """Railings from a to b."""
    d = math.hypot(b[0] - a[0], b[1] - a[1]); n = max(1, round(d / 2.0))
    at_ = lambda t, h: G(a[0] + (b[0] - a[0]) * t, y + h, a[1] + (b[1] - a[1]) * t)
    for h, r in ((tall, 0.05), (tall * 0.55, 0.03), (0.16, 0.03)): p.tube([at_(0, h), at_(1, h)], r, 'Metal', col, seg=5)
    for i in range(n + 1): p.box(at_(i / n, tall / 2 + 0.03), (0.09, 0.09, tall + 0.10), 'Metal', col); p.ball(at_(i / n, tall + 0.12), 0.08, 'Metal', col, seg=6)


def parapet(p, a, b, y=0.0, tall=1.0, thick=0.5, col='#8b867b'):
    x, z, w, d = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2, abs(a[0] - b[0]) + thick, abs(a[1] - b[1]) + thick
    p.block(x, y, z, w, tall - 0.12, d, 'Stone', col); p.block(x, y + tall - 0.12, z, w + 0.12, 0.14, d + 0.12, 'Stone', kit.shade(col, 1.15))


def slab(p, x0, z0, x1, z1, kind='Paving', col='#6f7075', inner=None):
    """Pavement a hand high, with kerbstones. inner: (kind, colour) of what's inside the ring of pavement."""
    e = 0.32
    for a, b in (((x0, z0), (x1, z0)), ((x1, z0), (x1, z1)), ((x1, z1), (x0, z1)), ((x0, z1), (x0, z0))): p.face(a, b, 0, KERB, 'Stone', '#8d8a84')
    for a, b, c, d in ((x0, z0, x1, z0 + e), (x0, z1 - e, x1, z1), (x0, z0 + e, x0 + e, z1 - e), (x1 - e, z0 + e, x1, z1 - e)): p.flat(a, b, c, d, KERB, 'Stone', '#94918a')
    x0, z0, x1, z1 = x0 + e, z0 + e, x1 - e, z1 - e
    if not inner:
        p.flat(x0, z0, x1, z1, KERB, kind, col); return
    a0, b0, a1, b1 = x0 + 3.68, z0 + 3.68, x1 - 3.68, z1 - 3.68
    for a, b, c, d in ((x0, z0, x1, b0), (x0, b1, x1, z1), (x0, b0, a0, b1), (a1, b0, x1, b1)): p.flat(a, b, c, d, KERB, kind, col)
    p.flat(a0, b0, a1, b1, KERB, inner[0], inner[1])


def line_on(p, x, z, w, d, col='#c9c6b8', y=KERB): p.flat(x - w / 2, z - d / 2, x + w / 2, z + d / 2, y + 0.012, 'Plain', col)


def strings(p, a, b, n=9, sag=0.8, col='#ffcf8a'):
    """Little lamps on a wire."""
    pts = [(a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t - sag * 4 * t * (1 - t), a[2] + (b[2] - a[2]) * t) for t in [i / (n + 1) for i in range(n + 2)]]
    p.tube([G(*q) for q in pts], 0.012, 'Rubber', '#111214', seg=4)
    for q in pts[1:-1]: p.ball(G(q[0], q[1] - 0.09, q[2]), 0.085, 'Lamp', col, seg=6)
    q = pts[len(pts) // 2]; LIGHTS.append((*q, kit.rgb(col), 0.7))


def block(i):
    p = L.Place('Block%02d' % i); p.part = p.name
    col, row = i % 6, i // 6
    X, Z = line(col) + 34, line(row) + 34
    ward = CITY['wards'][i]
    lots = [b for b in CITY['buildings'] if abs(b['mid'][0] - X) < 28 and abs(b['mid'][1] - Z) < 28]
    ground = {'Lot': ('Tar', '#3a3c40'), 'Gas': ('Concrete', '#6d6e70'), 'Works': ('Concrete', '#7a7266'), 'Docks': ('Concrete', '#66686c'), 'Park': ('Grass', '#2f4a26'), 'Police': ('Tar', '#404247'), 'Diner': ('Tar', '#3a3c40'),
              'Market': ('Paving', '#7a6a5a'), 'AlleyEast': ('Tar', '#36383c'), 'AlleyNorth': ('Tar', '#36383c'), 'Cross': ('Tar', '#36383c')}.get(ward, ('Paving', '#7d7a74'))
    if ward == 'Quay':
        for s, (z0, z1) in ((-1, (75, LOW - 1.2)), (1, (HIGH + 1.2, 129))): slab(p, X - HALF, z0, X + HALF, z1, col='#77736b')
    elif ward == 'Park':
        side = -1 if col == 2 else 1  # the two halves are one: no street between them
        x0, x1 = (X - HALF, 0) if side < 0 else (0, X + HALF)
        e = 4.0
        slab(p, *((x0, Z - HALF, X + HALF + 7, Z + HALF) if side < 0 else (X - HALF - 7, Z - HALF, x1, Z + HALF)), inner=None, col='#77736b')
        a, b = (x0 + e, 0) if side < 0 else (0, x1 - e)
        for z0, z1 in ((Z - HALF + e, Z - 4.5), (Z + 4.5, Z + HALF - e)):
            p.flat(a, z0, b, z1, KERB + 0.05, 'Grass', '#33502a')
            for q in ((a, z0, b, z0), (a, z1, b, z1)): p.block((q[0] + q[2]) / 2, KERB, q[1], b - a, 0.16, 0.16, 'Stone', '#8d8a84')
        p.cyl(G(0, KERB + 0.055, Z), 8.6, 0.05, 'Paving', '#8a8276', seg=40) if side < 0 else None
        for k in range(6): p.ball(G(side * (12 + 7 * k), KERB + 0.35, Z + 5.1), 0.10, 'Lamp', '#ffcf8a', seg=6), p.ball(G(side * (12 + 7 * k), KERB + 0.35, Z - 5.1), 0.10, 'Lamp', '#ffcf8a', seg=6)
        LIGHTS.append((side * 14, 1, Z, kit.rgb('#ffcf8a'), 0.7)); LIGHTS.append((side * 32, 1, Z, kit.rgb('#ffcf8a'), 0.7))
        if side < 0: LIGHTS.append((0, 2, Z, kit.rgb('#4ad8ff'), 2.2))
    else:
        slab(p, X - HALF, Z - HALF, X + HALF, Z + HALF, inner=ground, col='#74726e')
    for b in lots:  # what stands there
        (x, z), n, face = b['mid'], b['look'], b['face']
        if n == 9: place(p, L.tower({(5, 0): 0, (5, 5): 1}.get((col, row), 2 if row == 2 or row == 1 else 3) if (col, row) != (2, 3) else 3, b['tall']), x, z, face)
        elif n in (10, 11, 12, 13, 14, 15): place(p, (L.bank, L.jeweller, L.casino, L.museum, L.depot, L.auction)[n - 10](), x, z, face)
        elif n == 20: place(p, L.gas(), x, z, face)
        elif n == 21: place(p, L.police(), x, z, face)
        elif n == 22: place(p, L.diner(), x, z, face)
        elif n == 30:
            place(p, L.container(int(x + z)), x, z, face)
            if b['tall'] > 3: place(p, L.container(int(x * 3 + z) + 1), x + 0.3, z, face, y=KERB + 2.6)
        elif n == 31:
            q = L.Place('hut'); q.walls(-3, -2, 3, 2, 0, 2.7, 'Plain', '#d8d2c0'); q.block(0, 2.7, 0, 6.6, 0.3, 4.6, 'Metal', '#39424e'); q.face((1.6, 2.02), (-1.6, 2.02), 1.0, 2.3, 'Shop', '#ffe0b0')
            q.sign('24H PARKING', 0, 3.6, 1.8, 0.8, '#5fc8ff', light=1.0, back='#101218', wide=6.6); place(p, q, x, z, face)
        elif n == 32:
            q = L.Place('hall'); w, d = 8, 3; q.walls(-w, -d, w, d, 0, 3.6, 'Brick', '#7a4434'); q.face((w - 0.6, d + 0.02), (-w + 0.6, d + 0.02), 0.6, 3.0, 'Shop', '#ffcf8a'); q.block(0, 3.6, 0, 2 * w + 0.8, 0.4, 2 * d + 0.8, 'Metal', '#2f5a48')
            q.sign('NIGHT MARKET', 0, 4.9, d - 0.3, 1.35, '#ffb52e', light=1.6, seed=0.17); place(p, q, x, z, face)
        elif n == 33: pass  # the pumps are props
    if ward == 'Lot':
        for r in (-9, 9):
            for k in range(7): line_on(p, X - 21 + 7 * k, Z + r, 0.12, 5.0)
        for t in (0, 180): p.sign('P', X + 20, 5.0, Z + 19.8 + (0.12 if t == 0 else -0.12), 2.2, '#5fc8ff', back='#1a3a8a', wide=2.4, light=1.2 * (t == 0), turn=t)
        p.block(X + 20, 0, Z + 19.8, 0.2, 4.2, 0.2, 'Metal', '#4c5157')
        LIGHTS.append((X, 6, Z, kit.rgb('#bcd4ff'), 1.4))
    if ward == 'Gas':
        x, z = X + 8, Z - 7  # a roof over the pumps
        p.block(x, KERB + 4.6, z, 18, 0.9, 13, 'Plain', '#d8dadd', bevel=0.08)
        for y, c in ((4.72, '#38d6ff'), (5.38, '#ff3d4e')): p.neon([(x - 9.05, KERB + y, z - 6.55), (x + 9.05, KERB + y, z - 6.55), (x + 9.05, KERB + y, z + 6.55), (x - 9.05, KERB + y, z + 6.55), (x - 9.05, KERB + y, z - 6.55)], c, 0.06)
        for dx in (-5, 0, 5):
            for dz in (-3, 3): p.block(x + dx, KERB + 4.54, z + dz, 1.6, 0.07, 1.0, 'Lamp', '#e8f4ff'); LIGHTS.append((x + dx, 3, z + dz, kit.rgb('#dcecff'), 1.0))
        for t in (0, 180): p.sign('OCTANE', x, KERB + 5.05, z + (6.55 if t == 0 else -6.55), 0.72, '#ffffff', kind='Glow', turn=t, light=0, fine=1)
        p.block(X + 21, KERB, Z - 21, 0.5, 9.0, 0.5, 'Metal', '#4c5157')
        for t in (90, 180): p.sign(('GAS 1.99', 'OCTANE')[t == 180], X + 21 + (0.5 if t == 90 else 0), KERB + 8.6, Z - 21 - (0.5 if t == 180 else 0), 0.9, '#ff3d4e', back='#101218', wide=5.0, light=0.9, turn=t)
    if ward == 'Police':
        for k in range(6): line_on(p, X - 17.5 + 7 * k, Z - 13, 0.14, 5.2)
        words(p, 'POLICE ONLY', 1.5, put(X, Z - 19.5, 180, KERB + 0.012) @ kit.turn(-90, 0, 0), 'Plain', '#c9c6b8', deep=0.004)
    if ward == 'Diner':
        for k in range(5): line_on(p, X - 19, Z - 17.5 + 7 * k, 5.0, 0.12)
        p.block(X - 21, KERB, Z + 20, 0.4, 7.4, 0.4, 'Metal', '#4c5157'); p.sign('EAT', X - 21, KERB + 8.6, Z + 20, 2.4, '#ff4d7e', light=1.0, turn=180); p.sign('EAT', X - 21, KERB + 8.6, Z + 20.1, 2.4, '#ff4d7e', light=0, turn=0)
    if ward == 'Market':
        for k in range(6):
            x = X - 20 + 7.0 * k
            for z in (Z - 20, Z + 20): p.tube([G(x, KERB, z), G(x, 5.2, z)], 0.05, 'Metal', '#2c3138', seg=6)
            for a, b in ((Z - 20, Z - 7), (Z - 7, Z + 7), (Z + 7, Z + 20)): strings(p, (x, 5.2, a), (x, 5.2, b), n=7, sag=0.7, col=('#ffcf8a', '#ff9a5a', '#ffe6b0')[k % 3])
    if ward == 'Works':
        spots = [q['at'] for q in CITY['posts'] if q['look'] == 4 and abs(q['at'][0] - X) < 27 and abs(q['at'][1] - Z) < 27]
        x0, x1, z0, z1 = min(a for a, b in spots) - 1.4, max(a for a, b in spots) + 1.4, min(b for a, b in spots) - 1.4, max(b for a, b in spots) + 1.4
        for y in (4.8, 9.2):
            p.block((x0 + x1) / 2, y, (z0 + z1) / 2, x1 - x0, 0.45, z1 - z0, 'Concrete', '#8a867c')
            rail(p, (x0, z0), (x1, z0), y + 0.45, 1.0, '#d8a01c'); rail(p, (x0, z1), (x1, z1), y + 0.45, 1.0, '#d8a01c'); rail(p, (x0, z0), (x0, z1), y + 0.45, 1.0, '#d8a01c'); rail(p, (x1, z0), (x1, z1), y + 0.45, 1.0, '#d8a01c')
        for a, b in spots:
            p.block(a, 5.2, b, 0.7, 4.0, 0.7, 'Concrete', '#7c7d80')
            for dx in (-0.2, 0.2):
                for dz in (-0.2, 0.2): p.tube([G(a + dx, 9.5, b + dz), G(a + dx * 1.3, 11.4, b + dz * 1.3)], 0.03, 'Metal', '#6a4630', seg=4)
        for k in range(4): p.block(x0 + 3 + 7 * k, 4.7, z0 + 3 + 5 * k, 1.2, 0.08, 0.4, 'Lamp', '#fff0d0'); LIGHTS.append((x0 + 3 + 7 * k, 3, z0 + 3 + 5 * k, kit.rgb('#ffe9c2'), 0.9))
        cx, cz = X + 20, Z - 14  # a crane
        for k in range(18):
            y = 0.2 + 1.9 * k
            for a, b in (((-0.8, -0.8), (0.8, -0.8)), ((0.8, -0.8), (0.8, 0.8)), ((0.8, 0.8), (-0.8, 0.8)), ((-0.8, 0.8), (-0.8, -0.8))):
                p.tube([G(cx + a[0], y, cz + a[1]), G(cx + b[0], y + 1.9, cz + b[1])], 0.045, 'Metal', '#d8a01c', seg=4); p.tube([G(cx + a[0], y, cz + a[1]), G(cx + a[0], y + 1.9, cz + a[1])], 0.08, 'Metal', '#d8a01c', seg=4)
        for dz in (-0.6, 0.6): p.tube([G(cx + 11, 34.6, cz + dz), G(cx - 34, 34.6, cz + dz)], 0.09, 'Metal', '#d8a01c', seg=4)
        p.tube([G(cx + 11, 35.9, cz), G(cx - 34, 35.4, cz)], 0.09, 'Metal', '#d8a01c', seg=4)
        for k in range(28): x = cx + 11 - 1.6 * k; p.tube([G(x, 34.6, cz - 0.6), G(x - 0.8, 35.8, cz), G(x - 1.6, 34.6, cz + 0.6)], 0.045, 'Metal', '#d8a01c', seg=4)
        p.block(cx + 9, 32.6, cz, 3, 2.2, 1.6, 'Concrete', '#7c7d80'); p.block(cx - 1.6, 33.2, cz, 1.6, 2.0, 1.6, 'Glass', '#20313d'); p.tube([G(cx, 34.6, cz), G(cx, 40, cz)], 0.2, 'Metal', '#d8a01c', seg=5)
        for k in (-34, 11): p.tube([G(cx, 40, cz), G(cx + k * 0.8, 35.6, cz)], 0.04, 'Metal', '#22252a', seg=4); p.ball(G(cx + k, 35.6, cz), 0.3, 'Beacon', '#ff2a1c', seg=8)
        p.ball(G(cx, 40.2, cz), 0.35, 'Beacon', '#ff2a1c', seg=8); p.tube([G(cx - 22, 34.5, cz), G(cx - 22, 14, cz)], 0.03, 'Metal', '#22252a', seg=4); p.block(cx - 22, 12.6, cz, 3.0, 0.3, 0.3, 'Metal', '#d8a01c')
    if ward == 'Docks':  # a crane that stands over the middle row
        for a in (-7, 7):
            for b in (-4.5, 4.5): p.block(X + a, 0, Z + b, 0.9, 13.5, 0.9, 'Metal', '#c8542a', bevel=0.05)
            p.block(X + a, 13.0, Z, 1.0, 1.0, 10, 'Metal', '#c8542a'); p.block(X + a, 6.5, Z, 0.5, 0.5, 9, 'Metal', '#a84420')
        for b in (-3.5, 3.5): p.block(X - 2, 13.9, Z + b, 44, 1.1, 0.8, 'Metal', '#c8542a', bevel=0.05)
        p.block(X + 4, 14.9, Z, 5, 2.6, 5, 'Metal', '#d8dadd', bevel=0.05); p.block(X - 9, 12.2, Z, 2.4, 1.6, 2.4, 'Glass', '#20313d')
        for k in range(4): p.block(X - 18 + 11 * k, 13.75, Z, 1.2, 0.12, 0.6, 'Lamp', '#fff0d0'); LIGHTS.append((X - 18 + 11 * k, 6, Z, kit.rgb('#ffe2b0'), 1.6))
        for s in (-1, 1): p.ball(G(X - 2 + 22 * s, 15.2, Z), 0.3, 'Beacon', '#ff2a1c', seg=8)
        p.tube([G(X - 14, 13.9, Z), G(X - 14, 8.4, Z)], 0.04, 'Metal', '#22252a', seg=4); place(p, L.container(3), X - 14, Z, 1, y=5.6)
    if ward == 'Cross' or ward.startswith('Alley'):  # wires with lamps and washing over the alleys
        for k in (-13, 0, 13):
            a, b = ((X + k, 5.4, Z - 4.4), (X + k, 5.4, Z + 4.4)) if ward != 'AlleyNorth' else ((X - 4.4, 5.4, Z + k), (X + 4.4, 5.4, Z + k))
            strings(p, a, b, n=4, sag=0.4, col=('#ffb56a', '#8affc0', '#ff8a9a')[(i + k) % 3])
    for r in CITY['ramps']:
        if r['bridge'] or abs(r['mid'][0] - X) > 27 or abs(r['mid'][1] - Z) > 27: continue
        ramp(p, r, '#8a6a3a', 'Wood', KERB)
    return p


def ramp(p, r, col, kind, base_=0.0):
    (x, z), (w, d), h = r['mid'], r['half'], r['high'] + 0.02
    s = 1 if r['way'] == 0 else -1  # north or south
    a, b = z - s * d, z + s * d
    v = [(x - w, base_, a), (x + w, base_, a), (x + w, h, b), (x - w, h, b), (x + w, base_, b), (x - w, base_, b)]
    v = [G(*q) for q in v]
    f = [(0, 1, 2, 3), (4, 5, 3, 2), (1, 4, 2), (0, 3, 5)]
    p.mesh(v, f if s > 0 else [q[::-1] for q in f], kind, col, smooth=0)
    n = 8
    for i in range(n):  # stripes up it, and a bright edge
        t = (i + 0.5) / n
        for m in (-1, 1):
            t1 = t + 0.045
            c = [(x + m * w * 0.92, t), (x + m * 0.15, t1), (x + m * 0.15, t1 + 0.05), (x + m * w * 0.92, t + 0.05)]
            c = [G(px, base_ + (h - base_) * min(1, tt) + 0.02, a + (b - a) * min(1, tt)) for px, tt in c]
            up = (c[1] - c[0]).cross(c[2] - c[0]).z > 0
            p.mesh(c if up else c[::-1], [(0, 1, 2, 3)], 'Glow' if kind == 'Metal' else 'Plain', '#8a5a10' if kind == 'Metal' else '#e0a91c', smooth=0)
    for i in range(int(w * 2)): p.block(x - w + 0.5 + i, h - 0.10, b + s * 0.03, 0.9, 0.12, 0.08, 'Beacon', '#ffab2e')


def road():
    """All the streets are one flat thing."""
    p = Piece('Road'); p.part = 'Road'
    n = 6
    for i in range(n):  # in pieces, for the lights that Unity sorts by distance
        a, b = -RIM + 2 * RIM * i / n, -RIM + 2 * RIM * (i + 1) / n
        for z0, z1 in ((-RIM, -100), (-100, 0), (0, LOW), (HIGH, RIM)): p.flat(a, z0, b, z1, 0, 'Tar', '#3a3c40')
    for i in range(7):
        if i not in CITY['jumps']: p.flat(line(i) - 9.5, LOW, line(i) + 9.5, HIGH, 0, 'Tar', '#3a3c40')
    p.flat(-420, -9, -RIM, 9, 0, 'Tar', '#3a3c40'); p.flat(RIM, 127, 520, 145, 0, 'Tar', '#3a3c40'); p.flat(59, -520, 77, -RIM, 0, 'Tar', '#3a3c40')
    return p


def water():
    p = Piece('Water'); p.part = 'Water'
    p.flat(-RIM - 6, LOW - 1, RIM + 2, HIGH + 1, -1.9, 'Glass', '#0c1a22')
    p.flat(RIM, -900, 1100, 900, -1.9, 'Glass', '#0c1a22'); p.flat(-900, -900, RIM, -RIM, -1.9, 'Glass', '#0c1a22')
    return p


def canal():
    p = L.Place('Canal'); p.part = 'Canal'
    for s, z in ((1, LOW), (-1, HIGH)):  # quay walls, and a stone edge on them
        a, b = (-RIM - 6, z), (RIM + 1, z)
        p.face(b, a, -4, 0.0, 'Stone', '#6b675e') if s > 0 else p.face(a, b, -4, 0.0, 'Stone', '#6b675e')
    for w in CITY['walls']:
        if w['look'] != -1 or w['tall'] > 1.01: continue
        (x, z), (hx, hz) = w['mid'], w['half']
        if abs(z - LOW) < 1 or abs(z - HIGH) < 1:  # the railings of the quays stand on a step
            zz = LOW - 0.6 if z < 102 else HIGH + 0.6
            p.block(x, 0, zz, 2 * hx, KERB + 0.12, 1.2, 'Stone', '#8b867b'); rail(p, (x - hx, z), (x + hx, z), KERB + 0.12, 0.95)
            for k in range(int(hx / 6)): xx = x - hx + 6 + 12 * k; p.ring(G(xx, -0.7, zz + (0.62 if z < 102 else -0.62)), 0.34, 0.06, 'Metal', '#3a4048', seg=12, sides=5, rot=(90, 0, 0))
    for i in range(7):
        x = line(i)
        if i in CITY['jumps']:
            for r in [r for r in CITY['ramps'] if r['bridge'] and abs(r['mid'][0] - x) < 1]:
                s = 1 if r['way'] == 0 else -1
                ramp(p, r, '#5d646d', 'Metal')
                a, b = r['mid'][1] - s * r['half'][1], r['mid'][1] + s * r['half'][1]
                for m in (-1, 1):  # girders along both sides, and what pulls it up
                    q = [G(x + m * 7.05, 0.0, a), G(x + m * 7.05, r['high'], b), G(x + m * 7.05, r['high'] + 1.0, b), G(x + m * 7.05, 1.0, a)]
                    p.quad(q if m < 0 == (s > 0) else q[::-1], 'Metal', '#a83a2a'); p.quad(q[::-1] if m < 0 == (s > 0) else q, 'Metal', '#a83a2a')
                    for k in range(6): t = k / 5; p.block(x + m * 7.2, r['high'] * t, a + (b - a) * t, 0.3, 1.15, 0.25, 'Metal', '#c8452f')
                    p.block(x + m * 7.7, 0, a + s * 0.6, 1.6, 7.6, 1.8, 'Stone', '#8b867b', bevel=0.08); p.block(x + m * 7.7, 7.6, a + s * 0.6, 2.0, 0.4, 2.2, 'Stone', '#a09a8c', bevel=0.06)
                    p.ball(G(x + m * 7.7, 8.4, a + s * 0.6), 0.34, 'Beacon', '#ff2a1c', seg=10)
                    p.tube([G(x + m * 7.3, 7.4, a + s * 0.6), G(x + m * 7.2, r['high'] + 0.9, b - s * 0.5)], 0.06, 'Metal', '#22252a', seg=5)
                p.block(x, 6.9, a + s * 0.6, 14.4, 0.7, 0.7, 'Metal', '#a83a2a', bevel=0.05)
                p.block(x, 7.75, a + s * 0.75, 5.4, 1.5, 0.14, 'Metal', '#15161a'); p.sign('JUMP!', x, 8.45, a + s * 0.6, 1.4, '#ffb52e', turn=180 if s > 0 else 0, light=1.6, seed=0.27); LIGHTS.append((x, 3, b, kit.rgb('#ffab2e'), 1.0))
        else:
            for m in (-1, 1):
                p.block(x + m * 8.2, 0, 102, 2.4, KERB, 20, 'Paving', '#77736b'); parapet(p, (x + m * 9.25, 91.6), (x + m * 9.25, 112.4), 0, 1.0)
                for k in range(3): p.block(x + m * 9.25, 1.0, 93.5 + 8.5 * k, 0.6, 0.5, 0.6, 'Stone', '#a09a8c', bevel=0.04); p.ball(G(x + m * 9.25, 1.85, 93.5 + 8.5 * k), 0.26, 'Lamp', '#ffd9a0', seg=10)
                LIGHTS.append((x + m * 9, 2, 102, kit.rgb('#ffd9a0'), 0.7))
                n = 14; arch = [G(x + m * 9.52, -4, 92)] + [G(x + m * 9.52, -3.4 + 2.7 * math.sin(math.pi * k / n), 93 + 18 * k / n) for k in range(n + 1)] + [G(x + m * 9.52, -4, 112), G(x + m * 9.52, 0.05, 112), G(x + m * 9.52, 0.05, 92)]
                fan = [(0, 1, len(arch) - 1)] + [(k, k + 1, len(arch) - 1) for k in range(1, n // 2 + 1)] + [(n // 2 + 1, len(arch) - 2, len(arch) - 1)] + [(k, k + 1, len(arch) - 2) for k in range(n // 2 + 1, n + 2)]
                p.mesh(arch, fan if m < 0 else [q[::-1] for q in fan], 'Stone', '#7a756a', smooth=0)
                p.mesh(arch, fan if m > 0 else [q[::-1] for q in fan], 'Stone', '#5a564e', smooth=0)
    for x in (-RIM - 5.9, ): p.face((x, HIGH), (x, LOW), -4, 0.4, 'Tile', '#08090b')
    return p


def rim():
    """The edge of town: rows of houses west and north, the harbour wall east and south."""
    p = L.Place('Rim'); p.part = 'Rim'
    R = random_(5)
    gate = (-9, 9)
    def row(a, b, along, out):
        u = a
        while u < b - 4:
            w = min(9 + 9 * next(R), b - u); w = b - u if b - u - w < 7 else w
            h = 11 + 3.4 * int(4 * next(R)); d = 12
            col = ('#6e4a3c', '#7d6a55', '#5a5f66', '#7a4a40', '#8a7f6a')[int(5 * next(R))]
            if along == 'z': x0, x1, z0, z1 = -RIM - d, -RIM, u, u + w - 0.05
            else: x0, x1, z0, z1 = u, u + w - 0.05, RIM, RIM + d
            p.walls(x0, z0, x1, z1, 4.2, h, 'Flats', col, cell=3.0); p.walls(x0, z0, x1, z1, 0, 4.2, 'Shop' if next(R) < 0.55 else 'Stone', ('#ffce8a', '#bfe4ff', '#ffb0a0')[int(3 * next(R))])
            p.cornice(x0, z0, x1, z1, h, 0.0, 0.7, kit.shade(col, 1.25)); p.cornice(x0, z0, x1, z1, 4.0, 0.12, 0.35, kit.shade(col, 1.2)); p.flat(x0, z0, x1, z1, h + 0.72, 'Tar', '#2a2c30')
            if next(R) < 0.5: q = ((x0 + x1) / 2, (z0 + z1) / 2); p.block(q[0], h + 0.7, q[1], 2.4, 1.8, 2.4, 'Brick', col)
            if next(R) < 0.45:
                t = ('HOTEL', 'BAR', 'PIZZA', 'KINO', 'PAWN', 'NOODLES', 'TATTOO', 'MOTEL', 'RAMEN', 'DISCO')[int(10 * next(R))]; c = ('#ff3d6e', '#38d6ff', '#ffb52e', '#8affc0', '#c07aff')[int(5 * next(R))]
                if along == 'z': p.sign(t, x1 + 0.25, 5.2, (z0 + z1) / 2, 1.3, c, turn=90, light=1.1, seed=round(next(R), 2) if next(R) < 0.3 else 0.0)
                else: p.sign(t, (x0 + x1) / 2, 5.2, z0 - 0.25, 1.3, c, turn=180, light=1.1)
            u += w
    row(-RIM - 12, -9, 'z', -1); row(9, LOW - 1, 'z', -1); row(HIGH + 1, RIM, 'z', -1); row(-RIM - 12, RIM + 12, 'x', 1)
    # The harbour wall, with a walk along it.
    for w in CITY['walls']:
        (x, z), (hx, hz) = w['mid'], w['half']
        if w['look'] != -1 or w['tall'] > 1.01 or max(abs(x), abs(z)) < RIM - 1 or min(hx, hz) != 0.5 or max(hx, hz) < 33: continue
        a, b = ((x - hx, z), (x + hx, z)) if hx > hz else ((x, z - hz), (x, z + hz))
        parapet(p, a, b, 0, 1.0, 0.7)
        n = int(max(hx, hz) / 9)
        for k in range(n): t = (k + 0.5) / n; q = (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t); p.block(q[0], 1.0, q[1], 0.9, 0.5, 0.9, 'Stone', '#a09a8c', bevel=0.05); p.ball(G(q[0], 1.85, q[1]), 0.28, 'Lamp', '#ffd9a0', seg=10); LIGHTS.append((q[0] - (2 if hz > hx else 0), 2, q[1] + (2 if hx > hz else 0), kit.rgb('#ffd9a0'), 0.55))
    p.face((RIM + 1.05, -RIM - 1), (RIM + 1.05, RIM + 12), -4, 0.05, 'Stone', '#6b675e'); p.face((-RIM - 12, -RIM - 1.05), (RIM + 1.05, -RIM - 1.05), -4, 0.05, 'Stone', '#6b675e')
    p.flat(RIM - 1, -RIM, RIM + 1.05, 127, 0.02, 'Stone', '#7a756a'); p.flat(RIM - 1, 145, RIM + 1.05, RIM + 12, 0.02, 'Stone', '#7a756a'); p.flat(-RIM - 12, -RIM - 1.05, 59, -RIM + 1, 0.02, 'Stone', '#7a756a'); p.flat(77, -RIM - 1.05, RIM, -RIM + 1, 0.02, 'Stone', '#7a756a')
    # The pavement of the ring road, on its far side.
    for x0, z0, x1, z1 in ((-RIM, -RIM + 0, -211, -9), (-RIM, 9, -211, 92), (-RIM, 112, -211, RIM), (-211, 211, 211, RIM), (211, 145, RIM - 1, RIM), (211, 112, RIM - 1, 127), (211, -211, RIM - 1, 92), (77, -RIM + 1, RIM - 1, -211), (-211, -RIM + 1, 59, -211)): slab_plain(p, x0, z0, x1, z1)
    return p


def slab_plain(p, x0, z0, x1, z1):
    p.flat(x0, z0, x1, z1, KERB, 'Paving', '#74726e')
    for a, b in (((x0, z0), (x1, z0)), ((x1, z0), (x1, z1)), ((x1, z1), (x0, z1)), ((x0, z1), (x0, z0))): p.face(a, b, 0, KERB, 'Stone', '#8d8a84')


def random_(seed):
    n = 0
    while True:
        n += 1; yield chance(seed, n)


def exits():
    p = L.Place('Tunnel'); p.part = 'Tunnel'  # west: a hole in the houses with lamps going away in it
    x = -RIM
    p.block(x - 0.3, 6.6, 0, 1.8, 5.6, 22, 'Stone', '#8b867b', bevel=0.08)
    for s in (-1, 1): p.block(x - 0.3, 0, s * 10.1, 1.8, 6.6, 1.8, 'Stone', '#9a9488', bevel=0.08); p.face(*(((-420, 9), (x, 9))), 0, 6.6, 'Tile', '#8d949a') if s > 0 else p.face((x, -9), (-420, -9), 0, 6.6, 'Tile', '#8d949a')
    p.mesh([G(x, 6.6, -9), G(-420, 6.6, -9), G(-420, 6.6, 9), G(x, 6.6, 9)], [(0, 1, 2, 3)], 'Concrete', '#5d6064', smooth=0); p.mesh([G(x, 6.6, -9), G(-420, 6.6, -9), G(-420, 6.6, 9), G(x, 6.6, 9)], [(3, 2, 1, 0)], 'Concrete', '#5d6064', smooth=0)
    p.face((-420, -9), (-420, 9), 0, 6.6, 'Glow', '#000000')
    for k in range(26):
        for s in (-1, 1): p.block(x - 3 - 7.6 * k, 6.2, s * 5, 3.0, 0.14, 0.35, 'Lamp', '#ffb56a')
        if k < 8: LIGHTS.append((x - 3 - 7.6 * k, 4, 0, kit.rgb('#ffb56a'), 1.7))
    for s in (-1, 1): p.block(x - 100, 0, s * 8.6, 200, 0.3, 0.8, 'Concrete', '#8a8b8e'); p.neon([(x + 1, 1.0, s * 8.9), (-420, 1.0, s * 8.9)], '#58ff9a', 0.05)
    p.sign('WEST TUNNEL', x + 0.75, 10.4, 0, 1.7, '#58ff9a', turn=90, light=1.8, back='#101218', wide=18, fine=2); p.sign('EXIT', x + 0.75, 8.2, 0, 1.3, '#58ff9a', turn=90, light=0)

    q = L.Place('Harbour'); q.part = 'Harbour'  # east: a bridge that hangs from two towers
    Z = 136
    for s in (-1, 1):
        q.block(370, 0, Z + s * 9.5, 310, 1.0, 1.0, 'Metal', '#5a6a78'); q.block(370, -2.4, Z + s * 8.6, 310, 2.4, 1.2, 'Metal', '#46535f')
        for tx in (268, 430):
            q.block(tx, -4, Z + s * 10.6, 3.0, 46, 2.2, 'Metal', '#8a4a34', bevel=0.12); q.ball(G(tx, 43, Z + s * 10.6), 0.6, 'Beacon', '#ff2a1c', seg=8)
        pts = lambda x: 8.5 + 32 * ((x - 349) / 81) ** 2 if 268 <= x <= 430 else (40.5 - (268 - x) * 0.75 if x < 268 else 40.5 - (x - 430) * 0.45)
        xs = [217 + 4 * k for k in range(77)]
        q.tube([G(x, max(1, pts(x)), Z + s * 10.4) for x in xs], 0.24, 'Metal', '#8a4a34', seg=6)
        for x in xs[1:-1:2]: q.tube([G(x, 1, Z + s * 10.4), G(x, max(1.1, pts(x)), Z + s * 10.4)], 0.05, 'Metal', '#8a4a34', seg=4); q.ball(G(x, max(1, pts(x)) + 0.4, Z + s * 10.4), 0.17, 'Glow', '#ffd9a0', seg=6)
        for k in range(18): x = 224 + 15 * k; q.block(x, 1.0, Z + s * 9.5, 0.2, 5.4, 0.2, 'Metal', '#4c5157'); q.block(x, 6.4, Z + s * 8.6, 0.3, 0.12, 2.0, 'Lamp', '#ffd9a0'); (LIGHTS.append((x, 4, Z + s * 6, kit.rgb('#ffd9a0'), 1.1)) if k < 3 else None)
    for tx in (268, 430):
        for y in (12, 24, 38): q.block(tx, y, Z, 2.4, 2.0, 21, 'Metal', '#8a4a34', bevel=0.1)
    q.block(221, 0, Z - 10.8, 0.7, 9.4, 0.7, 'Metal', '#4c5157'); q.block(221, 0, Z + 10.8, 0.7, 9.4, 0.7, 'Metal', '#4c5157'); q.block(221, 8.2, Z, 0.5, 0.5, 22, 'Metal', '#4c5157')
    q.sign('HARBOUR BRIDGE', 220.6, 8.6, Z, 1.6, '#58ff9a', turn=270, light=1.8, back='#0f3a2a', wide=19, fine=2)
    q.face((525, 100), (525, 172), -3, 0, 'Stone', '#30343a'); q.flat(520, 60, 700, 220, -0.2, 'Tar', '#1b1d20')

    r = L.Place('Highway'); r.part = 'Highway'  # south: over the water, and gone
    X = 68
    for s in (-1, 1):
        r.block(X + s * 9.5, 0, -367, 1.0, 1.0, 304, 'Concrete', '#8a8b8e'); r.block(X + s * 8.6, -1.6, -367, 1.4, 1.6, 304, 'Concrete', '#6d6e70')
        for k in range(18): z = -224 - 16 * k; r.block(X + s * 9.5, 1.0, z, 0.2, 7.6, 0.2, 'Metal', '#4c5157'); r.block(X + s * 8.2, 8.5, z, 2.8, 0.14, 0.34, 'Lamp', '#e8f0ff'); (LIGHTS.append((X + s * 6, 5, z, kit.rgb('#dfeaff'), 1.3)) if k < 3 else None)
        r.block(X + s * 10.6, 0, -221, 0.8, 10.2, 0.8, 'Metal', '#7d838a')
    for k in range(9): r.block(X, -6, -240 - 32 * k, 14, 6, 2.6, 'Concrete', '#6d6e70')
    r.block(X, 8.6, -221, 21, 0.5, 0.5, 'Metal', '#7d838a'); r.block(X, 10.2, -221, 21, 0.5, 0.5, 'Metal', '#7d838a')
    r.block(X, 5.9, -220.7, 17, 3.6, 0.2, 'Plain', '#0f5a3a', bevel=0.05); r.sign('HIGHWAY 9', X, 8.4, -220.5, 1.25, '#eafff2', kind='Glow', light=1.6, fine=2); r.sign('BORDER 12 KM', X, 6.8, -220.5, 0.85, '#eafff2', kind='Glow', light=0, fine=2)
    r.flat(-100, -700, 240, -515, -0.2, 'Tar', '#1b1d20')
    return [p, q, r]


def skyline():
    """Far away: RE4R's skyscrapers, and plain ones between them."""
    p = Piece('Skyline'); p.part = 'Skyline'
    made = []
    tint = ['#5f8fae', '#8a7a5a', '#5a8a86', '#7a8a9a']
    for n, name in enumerate(('Skyscraper 1 (stepped)', 'Skyscraper 2 (slab)', 'Skyscraper 3 (octagon)', 'Skyscraper 8 (twin)', 'Skyscraper 6 (garden)')):
        q = Piece('s')
        stored(q, 'RE4R/' + name, lambda mt, col: ('Office', tint[n % 4]) if mt.startswith('Scraper') else ('Beacon', '#ff2a1c') if mt == 'Red lamp' else None if mt.startswith(('Leaves', 'Frame wood')) else ('Stone', '#4a4e55'), thin=0.6)
        for (part, mat), b in q.bins.items():  # its windows: metres along whichever way the wall runs
            if mat != 'Office': continue
            i = 0
            for f in b['f']:
                v = [Vector(b['v'][j]) for j in f]; nrm = (v[1] - v[0]).cross(v[2] - v[0])
                along = Vector((-nrm.y, nrm.x, 0)); along = along.normalized() if along.length > 1e-6 else Vector((1, 0, 0))
                for w in v: b['uv'][i] = (w.dot(along) + 64, w.z); i += 1
        made.append(q)
    R = random_(9)
    for k in range(84):
        a = math.tau * (k + 0.6 * next(R)) / 84; far = 330 + 250 * next(R); x, z = far * math.cos(a) * 1.1, far * math.sin(a) * 1.1
        if max(abs(x), abs(z)) < 285: far = 300 / max(abs(math.cos(a)), abs(math.sin(a))); x, z = far * math.cos(a), far * math.sin(a)
        if x > 200 and abs(z - 136) < 45 and x < 540 or z < -200 and abs(x - 68) < 45 and z > -540: continue
        pick = next(R)
        if x > 215 and z > -215: x += 230   # the far side of the harbour
        elif z < -215: z -= 230
        if pick < 0.5: p.merge(made[int(pick * 10)], put(x, z, 90 * int(4 * next(R)), -1, 1.0 + 0.5 * next(R)), part='Skyline')
        else:
            w, d, h = 12 + 14 * next(R), 12 + 14 * next(R), 26 + 70 * next(R) ** 1.5
            p.walls(x - w, z - d, x + w, z + d, -2, h, 'Office', tint[k % 4], cell=1.7); p.block(x, h, z, 2 * w + 1, 1.2, 2 * d + 1, 'Stone', '#4a4e55')
            if h > 55: p.ball(G(x, h + 3, z), 0.8, 'Beacon', '#ff2a1c', seg=6); p.block(x, h + 1, z, 0.4, 2, 0.4, 'Metal', '#4c5157')
    p.flat(445, -700, 900, 700, -1.5, 'Tar', '#1b1d20'); p.flat(-700, -900, 445, -445, -1.5, 'Tar', '#1b1d20')
    p.flat(-900, -RIM - 6, -RIM - 12, 900, -0.5, 'Tar', '#1b1d20'); p.flat(-RIM - 12, RIM + 12, 445, 900, -0.5, 'Tar', '#1b1d20')
    return p


def lamps():
    """Every street lamp's light, for the map of light."""
    for q in CITY['props']:
        a = math.radians(q['yaw'])
        if q['what'] == 'Lamp': yield (q['at'][0] + 2.7 * math.sin(a), 6.7, q['at'][1] + 2.7 * math.cos(a), kit.rgb('#ffc98a'), 1.5)
        elif q['what'] == 'BusStop': yield (q['at'][0], 1.5, q['at'][1], kit.rgb('#58c8e8'), 0.5)
        elif q['what'] == 'Kiosk': yield (q['at'][0], 1.5, q['at'][1], kit.rgb('#ffcf7a'), 0.4)
        elif q['what'] == 'Fruit': yield (q['at'][0], 1.8, q['at'][1], kit.rgb('#ffcf8a'), 0.7)
        elif q['what'] == 'Phone': yield (q['at'][0], 2.0, q['at'][1], kit.rgb('#ffe2b0'), 0.5)


def everything(which=None):
    """All the parts, and all the lights as (x, y, z, colour, how strong)."""
    LIGHTS.clear()
    out = [block(i) for i in range(36)] + [canal(), rim(), road(), water(), skyline()] + exits()
    for p in out:
        if isinstance(p, L.Place) and p.lights: LIGHTS.extend(p.lights)
    LIGHTS.extend(lamps())
    return out


if __name__ == '__main__':
    import time
    kit.clear()
    t = time.time(); out = everything(); print(len(out), 'parts', sum(p.faces() for p in out), 'faces', len(LIGHTS), 'lights', round(time.time() - t, 1), 's')
    for p in out: print(p.name, p.faces(), end='  ')
    print()
    json.dump([(round(x, 2), round(y, 2), round(z, 2), [round(c, 3) for c in col], s) for x, y, z, col, s in LIGHTS], open(os.path.join(WORK, 'lights.json'), 'w'))
    if len(sys.argv) > 1:
        import houses
        q = Piece('all')
        for p in out: q.merge(p, Matrix.Identity(4), part=p.name)
        homes = [houses.house(n) for n in range(6)]
        for n, b in enumerate(CITY['buildings']):
            if b['look'] > 5: continue
            w, d = b['half'] if b['face'] % 2 == 0 else b['half'][::-1]
            q.merge(homes[b['look']], put(*b['mid'], 90 * b['face'], KERB) @ kit.scale(2 * w, 2 * d, b['tall'] / (17.2, 15.2, 18.2, 11.2, 8.2, 8.2)[b['look']]), part='Homes')
        obs = q.objects(show=True)[1]
        for name, at_, to in (('over', (-300, 330, -420), (0, 0, 0)), ('street', (-68, 3.2, -66), (-68, 3, 60))):
            sc = bpy.context.scene; cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); cam.data.lens = 28; cam.data.clip_end = 3000
            cam.location = G(*at_); cam.rotation_euler = (G(*to) - G(*at_)).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(cam)
            if name == 'over': sun = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); sun.data.energy = 2; sun.rotation_euler = (0.7, 0.3, 0.5); sc.collection.objects.link(sun)
            kit.render(os.path.join(WORK, name + '.png'), cam, (1400, 800), 6, (0.3, 0.33, 0.4))
