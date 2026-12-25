"""The station, and the train. Each function gives one Model; export.py and light.py turn them into files.

From Model-Storage come the news-stand, the machines, the seats, the bins, the clock and the train; the hall is new, in the style of
that library's subway station.
"""
from base import *

CSM = 'Custom Story Maker/'
POSTER = lambda i: (i % 2 / 2, 1 - (i // 2 + 1) / 4, i % 2 / 2 + 0.5, 1 - (i // 2) / 4)


def wall(m, a, b, low, high, mat, col, **k):
    """An upright sheet from a to b, both (x, z) in Unity's station. Seen with a on the left."""
    p, q = spot(*a), spot(*b)
    m.quad([(p[0], p[1], low), (q[0], q[1], low), (q[0], q[1], high), (p[0], p[1], high)], mat, col, **k)


def flat(m, x0, x1, z0, z1, h, mat, col, up=True, **k):
    c = [(-x0, -z0, h), (-x1, -z0, h), (-x1, -z1, h), (-x0, -z1, h)]
    m.quad(c if up else c[::-1], mat, col, **k)


def block(m, x0, x1, h0, h1, z0, z1, mat, col, bevel=0.0, **k):
    m.box((-(x0 + x1) / 2, -(z0 + z1) / 2, (h0 + h1) / 2), (abs(x1 - x0), abs(z1 - z0), abs(h1 - h0)), mat, col, bevel, **k)


def poster(m, x, z, face, h, i, size=(1.9, 0.95)):
    """Framed, on a wall. face: which way it looks (Unity degrees)."""
    f = Model('p'); w, t = size
    f.box((0, 0.0, 0), (w + 0.12, 0.05, t + 0.12), 'Steel', '#7c8288', 0.012)
    f.quad([(-w / 2, -0.03, -t / 2), (w / 2, -0.03, -t / 2), (w / 2, -0.03, t / 2), (-w / 2, -0.03, t / 2)], 'Picture', '#ffffff', uv=POSTER(i))
    m.merge(f, stand(x, z, face, h))


def name(m, x, z, face, h, size=0.34, words='CENTRAL', long=2.3):
    """White letters on a blue enamel plate."""
    f = Model('n')
    f.box((0, 0, 0), (long, 0.04, size * 1.55), 'Paint', BLUE, 0.01)
    f.box((0, 0.004, 0), (long + 0.07, 0.03, size * 1.55 + 0.07), 'Paint', '#e9e6da', 0.01)
    f.text(words, (0, -0.02, 0), size, 'Paint', '#f4f2e8', 0.004)
    m.merge(f, stand(x, z, face, h))


# ---------------------------------------------------------------- the hall

def floor():
    m = Model('Floor'); m.part = 'Floor'
    flat(m, -2.72, 2.72, -LONG, LONG, 0, 'Floor', '#a9a596')
    for s in (-1, 1):
        a, b = sorted((s * 2.72, s * 3.88)); flat(m, a, b, -LONG, LONG, 0, 'Floor', '#5f7269')
        a, b = sorted((s * 3.88, s * 5.72)); flat(m, a, b, -LONG, LONG, 0, 'Floor', '#a9a596')
        a, b = sorted((s * 5.72, s * 6.14)); flat(m, a, b, -LONG, LONG, 0.004, 'Dots', YELLOW)
        a, b = sorted((s * 6.14, s * EDGE)); flat(m, a, b, -LONG, LONG, 0, 'Concrete', '#d5d2c6')
    return m


def hall():
    m = Model('Hall'); m.part = 'Hall'
    for s in (-1, 1):
        x = s * EDGE
        ends = ((x, -LONG), (x, LONG)) if s > 0 else ((x, LONG), (x, -LONG))
        wall(m, ends[1], ends[0], -0.16, 0, 'Concrete', '#d5d2c6')
        wall(m, (s * 6.45, ends[1][1]), (s * 6.45, ends[0][1]), -1.1, -0.16, 'Concrete', '#4a4a48')
        a, b = sorted((x, s * 6.45)); flat(m, a, b, -LONG, LONG, -0.16, 'Concrete', '#4a4a48', up=False)
        # The track.
        a, b = sorted((s * 6.4, s * TUNNEL)); flat(m, a, b, -ENDWALL - 6, ENDWALL + 6, -1.1, 'Concrete', '#35332f')
        for z in np.arange(-28, 28.1, 0.8): block(m, s * (TRACK - 1.2), s * (TRACK + 1.2), -1.1, -1.02, z - 0.12, z + 0.12, 'Wood', '#3b2f27')
        for r in (-0.72, 0.72): block(m, s * (TRACK + r) - 0.035, s * (TRACK + r) + 0.035, -1.02, -0.9, -28, 28, 'Steel', '#a8a19a')
        block(m, s * (TRACK + 1.35) - 0.05, s * (TRACK + 1.35) + 0.05, -0.98, -0.86, -28, 28, 'Paint', '#8a5a2c')
        # The wall across it.
        t = s * TUNNEL
        ends = ((t, LONG + 0.3), (t, -LONG - 0.3)) if s > 0 else ((t, -LONG - 0.3), (t, LONG + 0.3))
        face = -90 if s > 0 else 90
        wall(m, *ends, -1.1, 0.05, 'Concrete', '#5b5a55')
        wall(m, *ends, 0.05, 2.32, 'Wall', CREAM); wall(m, *ends, 2.32, 2.86, 'Paint', BLUE); wall(m, *ends, 2.86, CEILING, 'Wall', CREAM)
        for h, c in ((0.05, DARKGREEN), (2.32, '#e9e6da'), (2.86, '#e9e6da')): block(m, t - s * 0.05, t, h - 0.05, h + 0.05, -LONG - 0.3, LONG + 0.3, 'Paint', c)
        for i, z in enumerate((-17.6, -8.8, 0, 8.8, 17.6)):
            f = Model('l'); f.text('CENTRAL', (0, 0, 0), 0.44, 'Paint', '#f4f2e8', 0.012); m.merge(f, stand(t - s * 0.01, z, face, 2.59))
        for i, z in enumerate((-19.6, -15.4, -11.2, -6.6, -2.3, 2.3, 6.6, 11.2, 15.4, 19.6)): poster(m, t - s * 0.04, z, face, 1.2, (i * 3 + (s > 0) * 4) % 8, (2.3, 1.15))
        for h, r, c in ((3.5, 0.05, '#6d5a3c'), (3.64, 0.035, '#4c5458'), (3.36, 0.028, '#20211f')):
            m.cyl((-(t - s * 0.12), 0, h), r, LONG * 2 + 0.6, 'Paint', c, seg=8, rot=(90, 0, 0))
    # The ends: a wall on the platform, a black hole over each track.
    for e in (-1, 1):
        z = e * ENDWALL
        L = lambda a, b: ((b, z), (a, z)) if e < 0 else ((a, z), (b, z))
        wall(m, *L(-EDGE, EDGE), 0, 1.15, 'Wall', GREEN); wall(m, *L(-EDGE, EDGE), 1.15, CEILING, 'Wall', CREAM)
        block(m, -EDGE, EDGE, 1.11, 1.19, z - e * 0.03, z, 'Paint', '#e9e6da')
        flat(m, -EDGE, EDGE, *sorted((e * LONG, z)), 0, 'Floor', '#5f7269')
        for s in (-1, 1):
            a, b = sorted((s * EDGE, s * TUNNEL)); inner, outer = s * 6.55, s * 9.55
            wall(m, *L(a, b), 2.95, CEILING, 'Wall', CREAM)
            wall(m, *L(*sorted((outer, s * TUNNEL))), -1.1, 2.95, 'Concrete', '#6a6862')
            for x0, x1, h0, h1 in ((outer, outer + s * 0.16, -1.1, 3.08), (inner, outer, 2.92, 3.08)): block(m, x0, x1, h0, h1, z - e * 0.1, z + e * 0.1, 'Concrete', '#8d8a80')
            for x0 in (inner, outer): m.quad([(-x0, -z, -1.1), (-x0, -(z + e * 6), -1.1), (-x0, -(z + e * 6), 2.95), (-x0, -z, 2.95)][::1 if (x0 == inner) == (s * e > 0) else -1], 'Concrete', '#2b2a28')
            a, b = sorted((inner, outer)); flat(m, a, b, *sorted((z, z + e * 6)), 2.95, 'Concrete', '#232220', up=False)
            wall(m, *(((b, z + e * 6), (a, z + e * 6)) if e < 0 else ((a, z + e * 6), (b, z + e * 6))), -1.1, 2.95, 'Night', '#030304')
            m.ball((-s * 6.9, -(z - e * 0.12), 2.45), 0.075, 'Glow', '#ff4a30' if s * e > 0 else '#4affa0', seg=12); m.box((-s * 6.9, -(z - e * 0.06), 2.45), (0.24, 0.12, 0.34), 'Paint', INK, 0.02)
        door = Model('door'); door.box((0, 0, 1.05), (1.0, 0.06, 2.1), 'Paint', DARKGREEN, 0.01); door.box((0, 0.01, 1.08), (1.16, 0.06, 2.24), 'Steel', '#7c8288', 0.01)
        door.ball((0.38, -0.07, 1.0), 0.035, 'Metal', '#c9ccd0', seg=10); door.text('STAFF ONLY', (0, -0.035, 1.6), 0.13, 'Paint', '#f4f2e8', 0.004)
        m.merge(door, stand(-3.0 * e, z - e * 0.02, 180 if e > 0 else 0))
        name(m, 1.4 * e, z - e * 0.03, 180 if e > 0 else 0, 2.45, 0.4, long=2.7)
        poster(m, 4.7 * e, z - e * 0.03, 180 if e > 0 else 0, 1.95, 3 if e > 0 else 5)
    # Overhead: beams along the pillars and across them.
    for z0, z1 in ((-LONG - 0.3, -12.4), (-8.0, 8.0), (12.4, LONG + 0.3)): flat(m, -EDGE - 3.6, EDGE + 3.6, z0, z1, CEILING, 'Plaster', '#b5b1a4', up=False)
    for z0, z1 in ((-12.4, -8.0), (8.0, 12.4)):
        for a, b in ((-EDGE - 3.6, -1.23), (1.23, EDGE + 3.6)): flat(m, a, b, z0, z1, CEILING, 'Plaster', '#b5b1a4', up=False)
    for s in (-1, 1):
        x = s * PILLAR_X
        block(m, x - 0.16, x + 0.16, 3.62, CEILING, -LONG - 0.3, LONG + 0.3, 'Paint', DARKGREEN); block(m, x - 0.24, x + 0.24, 3.58, 3.64, -LONG - 0.3, LONG + 0.3, 'Paint', DARKGREEN)
    for z in (-19.2, -16, -13.3, -10.5, -7.0, -5, -1.8, 1.8, 5, 7.0, 10.5, 13.3, 16, 19.2):
        for a, b in ((-TUNNEL, TUNNEL),) if abs(z) < 8 or abs(z) > 15 else ((-TUNNEL, -1.4), (1.4, TUNNEL)): block(m, a, b, 3.76, CEILING, z - 0.09, z + 0.09, 'Paint', '#7f8a80')
    return m


def pillar(high=3.6):
    m = Model('pillar'); h = PILLAR_HALF
    for a in range(4):
        q = turn(0, 0, 90 * a)
        for lo, hi, c in ((0.0, 0.16, INK), (0.16, 2.55, GREEN), (2.55, 2.72, '#e9e6da'), (2.72, high, CREAM)):
            bm = bmesh.new(); bm.faces.new([bm.verts.new(p) for p in ((-h + 0.03, -h, lo), (h - 0.03, -h, lo), (h - 0.03, -h, hi), (-h + 0.03, -h, hi))]); m.add(bm, 'Wall' if hi > 0.2 else 'Paint', c, q, 1)
            bm = bmesh.new(); bm.faces.new([bm.verts.new(p) for p in ((h - 0.03, -h, lo), (h, -h + 0.03, lo), (h, -h + 0.03, hi), (h - 0.03, -h, hi))]); m.add(bm, 'Paint', shade(c, 0.8), q, 1)
    m.box((0, 0, high - 0.06), (h * 2 + 0.14, h * 2 + 0.14, 0.12), 'Paint', DARKGREEN, 0.02)
    return m


def stairs():
    """Their foot is at z = 14.6, and they climb towards the middle."""
    m = Model('stairs'); w = STAIRS_WIDE; near, far = STAIRS_AT - STAIRS_HALF, STAIRS_AT + STAIRS_HALF
    for s in (-1, 1):
        x0, x1 = s * w, s * (w - 0.12)
        out = ((x0, near), (x0, far)) if s > 0 else ((x0, far), (x0, near))
        wall(m, out[1], out[0], 0, 1.15, 'Wall', GREEN); wall(m, out[1], out[0], 1.15, 3.76, 'Wall', CREAM)
        block(m, x0, x0 + s * 0.02, 1.11, 1.19, near, far, 'Paint', '#e9e6da')
        ins = ((x1, far), (x1, near - 1.6)) if s > 0 else ((x1, near - 1.6), (x1, far))
        wall(m, ins[1], ins[0], 0, 6.8, 'Wall', '#c9d2c8')
        block(m, x0, x1, 0, 3.0, far - 0.001, far + 0.05, 'Paint', DARKGREEN, 0.01)
        rail = [(-(x1 - s * 0.09), -z, 0.95 + max(0, (far - z) * STEEP)) for z in (far + 0.15, far, 11.6, near)]
        m.tube(rail, 0.026, 'Metal', '#c4c8cc', seg=10)
        for z in (14.0, 12.4, 10.8, 9.2): m.cyl((-(x1 - s * 0.05), -z, 0.9 + (far - z) * STEEP), 0.012, 0.1, 'Metal', '#9aa0a5', seg=8, rot=(0, 90, 0))
    n = 24; d, u = (far - near) / n, (far - near) * STEEP / n
    for i in range(n):
        z1 = far - i * d
        wall(m, (w, z1), (-w, z1), i * u, (i + 1) * u, 'Concrete', '#77756c'); flat(m, -w, w, z1 - d, z1, (i + 1) * u, 'Concrete', '#9b988c')
        block(m, -w + 0.12, w - 0.12, (i + 1) * u - 0.02, (i + 1) * u + 0.004, z1 - 0.04, z1 + 0.006, 'Paint', YELLOW if i in (0, n - 1) else '#3f3f3c')
    flat(m, -w, w, near - 1.6, near, (far - near) * STEEP, 'Concrete', '#9b988c')
    # The back wall, the lintel and the shaft.
    wall(m, (-w, near), (w, near), 0, 1.15, 'Wall', GREEN); wall(m, (-w, near), (w, near), 1.15, 3.76, 'Wall', CREAM)
    block(m, -w, w, 3.0, CEILING, far - 0.12, far + 0.05, 'Paint', DARKGREEN, 0.01)
    flat(m, -w, w, 12.4, far, CEILING - 0.02, 'Plaster', '#b5b1a4', up=False); wall(m, (w, 12.4), (-w, 12.4), CEILING - 0.02, 6.8, 'Concrete', '#aba89c')
    wall(m, (w, near - 1.6), (-w, near - 1.6), 3.9, 6.8, 'Glow', '#9db4dc')
    sign = Model('s'); sign.box((0, 0, 0), (1.5, 0.12, 0.42), 'Paint', INK, 0.02); sign.text('EXIT', (-0.16, -0.062, 0), 0.32, 'Glow', '#f2f6ee', 0.004)
    sign.slab([(-0.09, 0.0), (0.09, 0.0), (0.0, 0.14)], 0.006, 'Glow', '#58e08c', at((0.45, -0.066, 0.0), (90, 0, 0))); sign.box((0.45, -0.065, -0.06), (0.06, 0.006, 0.14), 'Glow', '#58e08c')
    m.merge(sign, stand(0, far + 0.1, 0, 3.32))
    return m


def bin_():
    return recolour(fetch(CSM + 'Trash can'), {})


def kiosk():
    """Without the pane over the counter, which is glass() here, on both sides."""
    look = {'Kiosk paint': ('Paint', '#1f4d3f'), 'Galv': ('Steel', '#9aa1a6'), 'Dark': ('Paint', '#1d1f22'), 'Frame wood': ('Wood', '#7a5434')}
    m = fetch('RE4R/Newspaper kiosk', lambda lo, hi, mat: not (hi.x < -1.12 and lo.z > 0.92 and hi.z < 2.05), how=lambda mat: look.get(mat, (None, None)))
    for s in (-1, 1):
        poster(m, 0, 0, 0 if s < 0 else 180, 0, 0) if 0 else None
        f = Model('p'); f.quad([(-0.89, 0, 0.95), (0.89, 0, 0.95), (0.89, 0, 1.95), (-0.89, 0, 1.95)], 'Picture', '#ffffff', uv=POSTER(0 if s < 0 else 1))
        m.merge(f, at((0, -1.155, 0)) if s < 0 else turn(0, 0, 180) @ at((0, -1.155, 0)))
    r = np.random.default_rng(3)
    for s in (-1, 1):  # a shelf of papers under each window
        m.box((s * 1.3, 0, 0.9), (0.3, 1.9, 0.05), 'Wood', '#7a5434', 0.01)
        for i in range(7):
            y = -0.78 + i * 0.26
            for k in range(int(r.integers(2, 6))): m.box((s * 1.3 + r.uniform(-0.01, 0.01), y, 0.93 + k * 0.016), (0.24, 0.2, 0.014), 'Paint', ['#e9e4d6', '#d8c9a8', '#c4503c', '#3c6fa4', '#e0b23c', '#e9e4d6'][int(r.integers(6))], rot=(0, 0, float(r.uniform(-5, 5))))
    m.text('NEWS', (0, -1.46, 2.33), 0.09, 'Paint', '#f4f2e8', 0.006); m.text('NEWS', (0, 1.46, 2.33), 0.09, 'Paint', '#f4f2e8', 0.006, rot=(90, 0, 180))
    m.text('PAPERS', (1.47, 0, 2.33), 0.09, 'Paint', '#f4f2e8', 0.006, rot=(90, 0, 90)); m.text('PAPERS', (-1.45, 0, 2.33), 0.09, 'Paint', '#f4f2e8', 0.006, rot=(90, 0, -90))
    return m


def glass(whole=True):
    """The news-stand's lit window, looking along -y; and what is left of it."""
    m = Model('Pane' if whole else 'PaneBroken')
    r = np.random.default_rng(8)
    if whole:
        m.quad([(-0.88, 0, 0.98), (0.88, 0, 0.98), (0.88, 0, 1.95), (-0.88, 0, 1.95)], 'Glow', '#f6d79a')
        for row in range(3):
            x = -0.84
            while x < 0.78:
                w = float(r.uniform(0.1, 0.17)); h = float(r.uniform(0.18, 0.25)); m.box((x + w / 2, -0.012, 1.02 + row * 0.31 + h / 2), (w * 0.92, 0.012, h), 'Paint', ['#b8402f', '#2f5f8f', '#e0b23c', '#4d8a5a', '#3a3440', '#d9c9a4', '#8a4a78'][int(r.integers(7))]); x += w + 0.01
            m.box((0, -0.014, 1.01 + row * 0.31), (1.76, 0.03, 0.018), 'Wood', '#5a3d28')
    else:
        m.quad([(-0.88, 0, 0.98), (0.88, 0, 0.98), (0.88, 0, 1.95), (-0.88, 0, 1.95)], 'Paint', '#0d0c0c')
    for x, z, w, h in ((0, 0.96, 1.84, 0.05), (0, 1.97, 1.84, 0.05), (-0.9, 1.465, 0.05, 1.05), (0.9, 1.465, 0.05, 1.05)): m.box((x, -0.015, z), (w, 0.05, h), 'Steel', '#8d9499', 0.008)
    if not whole:
        for i in range(16):  # teeth along the frame
            a = i / 16 * 2 * math.pi; ex, ez = max(-0.86, min(0.86, 1.3 * math.cos(a))), 1.465 + max(-0.46, min(0.46, 0.7 * math.sin(a)))
            k = float(r.uniform(0.35, 0.8)); t = (-math.sin(a) * 0.09, math.cos(a) * 0.09)
            m.quad([(ex - t[0], -0.02, ez - t[1]), (ex + t[0], -0.02, ez + t[1]), (ex * k, -0.02, 1.465 + (ez - 1.465) * k), (ex * k, -0.02, 1.465 + (ez - 1.465) * k + 0.001)], 'Paint', '#7f8f96')
    return m


def machines(part):
    """The drinks machine and the ticket machine side by side. part: 'dark' what stands there, 'lit' what goes out when it's shot."""
    m = Model({'dark': 'Machines', 'lit': 'MachinesLit'}[part])
    for path, x, y in ((CSM + 'Vending machine', 0.46, 0), (CSM + 'Ticket machine', -0.5, 0.18)):
        def how(mat):
            glow, clear = mat.startswith('Glow'), mat.startswith('Glass')
            if clear: return (None, None)
            word = re.match(r'(\w+) ([0-9A-F]{6})', mat)
            if part == 'lit': return ('Glow', shade('#' + word[2], 0.8)) if glow else (None, None)
            return ('Paint', shade('#' + word[2], 0.18)) if glow else (KINDS[word[1]], '#' + word[2])
        got = fetch(path, how=how)
        m.merge(got, at((x, y - (0.002 if part == 'lit' else 0), 0)))
    return m


def seats():
    return fetch(CSM + 'Waiting seats')


def clock():
    return fetch('Hotel Game/Wall Clock', how=lambda mat: ('Paint', '#%02x%02x%02x' % tuple(int(255 * min(1, max(0, v)) ** (1 / 2.2)) for v in bpy.data.materials[mat].diffuse_color[:3])))


def lamp(whole=True):
    """Hangs from the ceiling: its middle is where Station.Fixtures says, the origin."""
    m = Model('Lamp' if whole else 'LampBroken'); up = CEILING - LAMP_HIGH
    m.cyl((0, 0, (up + 0.2) / 2 + 0.1), 0.014, up - 0.2, 'Metal', '#8d8468', seg=8); m.lathe([(0.0, up - 0.05), (0.07, up - 0.04), (0.08, up)], 'Paint', DARKGREEN, seg=16)
    m.lathe([(0.2, 0.09), (0.215, 0.1), (0.15, 0.2), (0.05, 0.26), (0.03, 0.34), (0.0, 0.34)], 'Paint', DARKGREEN, seg=24)
    m.ring((0, 0, 0.095), 0.2, 0.014, 'Metal', '#b99a52', seg=24, sides=6)
    if whole: m.ball((0, 0, 0.0), 0.185, 'Glow', '#ffe2ae', seg=24)
    else:
        r = np.random.default_rng(5)
        for i in range(9):
            a = i / 9 * 2 * math.pi; d = float(r.uniform(0.05, 0.14)); c = lambda b, z, k=0.19: (math.cos(b) * k, math.sin(b) * k, z)
            for flip in (1, -1): m.quad([c(a - 0.3, 0.09), c(a + 0.3, 0.09), c(a + 0.1, 0.09 - d), c(a - 0.05, 0.09 - d * 0.9)][::flip], 'Paint', '#b8ae98')
        m.cyl((0, 0, 0.06), 0.02, 0.1, 'Metal', '#8d8468', seg=8)
    return m


def board():
    """The departure board's case: two metres and a half wide, read from both sides. HushBoard.cs puts the letters on it."""
    m = Model('Board')
    m.box((0, 0, 0), (2.5, 0.2, 0.56), 'Paint', '#15171b', 0.02)
    for s in (-1, 1):
        m.box((0, s * 0.1, 0.0), (2.4, 0.012, 0.46), 'Paint', '#07080a')
        m.cyl((s * 0.9, 0, 0.4), 0.02, 0.26, 'Steel', '#7c8288', seg=8)
    return m


BOARDS = ((-4.9, -5.1), (4.9, 5.1), (4.9, -5.1), (-4.9, 5.1), (0, -20.2), (0, 20.2))


def props():
    m = Model('Props'); m.part = 'Props'
    p = pillar()
    for s in (-1, 1):
        for i, z in enumerate(PILLAR_Z):
            m.merge(p, stand(s * PILLAR_X, z), part='Props')
            for side in (-1, 1): name(m, s * PILLAR_X, z + side * (PILLAR_HALF + 0.01), 0 if side > 0 else 180, 2.05, 0.115, long=0.68)
            if i % 2: poster(m, s * PILLAR_X + s * (PILLAR_HALF + 0.01), z, 90 * s, 1.35, (i + (s > 0)) % 8, (0.6, 0.3)) if 0 else None
    st = stairs()
    for e in (-1, 1): m.merge(st, stand(0, 0, 0 if e > 0 else 180), part='Props')
    dark = machines('dark'); c = clock()
    for e in (-1, 1):
        m.merge(dark, stand(0, e * MACHINE, 180 if e > 0 else 0), part='Props')
        m.merge(c, stand(0, e * (STAIRS_AT - STAIRS_HALF) - e * 0.03, 180 if e > 0 else 0, 2.35, 1.5), part='Props')
        for s in (-1, 1): poster(m, s * (STAIRS_WIDE + 0.03), e * 11.6, 90 * s, 1.95, (s * e + 1) + 1 + (s > 0) * 3, (2.4, 1.2))
        for s in (-1, 1): name(m, s * (STAIRS_WIDE + 0.03), e * 9.4, 90 * s, 2.6, 0.2, long=1.3)
    m.merge(kiosk(), stand(0, 0, 0), part='Props')
    b = seats()
    for x, way, z in BENCHES: m.merge(b, stand(x, z, 90 * way), part='Props')
    t = bin_()
    for x, z in BINS: m.merge(t, stand(x, z), part='Props')
    bd = board()
    for x, z in BOARDS: m.merge(bd, stand(x, z, 0, 3.24), part='Props')
    for x, z, f in ((-2.9, -13, 20), (2.9, 13, 200), (2.9, -2.4, -60), (-2.9, 2.4, 120)):  # the eyes on the ceiling
        cam = Model('c'); cam.cyl((0, 0, 0.1), 0.02, 0.2, 'Paint', '#d8d6cc', seg=8); cam.box((0, -0.05, -0.02), (0.1, 0.26, 0.09), 'Paint', '#d8d6cc', 0.015, rot=(18, 0, 0)); cam.cyl((0, -0.19, -0.065), 0.035, 0.03, 'Paint', INK, seg=12, rot=(108, 0, 0))
        m.merge(cam, stand(x, z, f, 3.45), part='Props')
    return m


def still():
    m = Model('Still')
    for x in (floor(), hall(), props()): m.merge(x, Matrix.Identity(4))
    return m


# ---------------------------------------------------------------- the train: along y here, along z in Unity. Its floor is at 0.

def leaf():
    """Half a door, shut: it slides along y. Its outside looks along -x here."""
    m = Model('Leaf'); y0, y1 = 0.004, 0.71; mid = (y0 + y1) / 2
    for a, b, z0, z1 in ((y0, y1, 0.0, 0.84), (y0, y1, 1.62, 1.9), (y0, y0 + 0.12, 0.84, 1.62), (y1 - 0.12, y1, 0.84, 1.62)): m.box((0, (a + b) / 2, (z0 + z1) / 2), (0.045, b - a, z1 - z0), 'Steel', '#c8ccd0')
    m.box((0, mid, 1.23), (0.012, y1 - y0 - 0.22, 0.8), 'Glass', '#9fc4d4'); m.box((0, y0 + 0.012, 0.95), (0.06, 0.024, 1.9), 'Paint', INK)
    m.box((-0.026, mid, 0.5), (0.008, y1 - y0, 0.2), 'Paint', '#c93a34')
    return m


def car(shut=False):
    """Their train had doors on one side only: this one has that side twice. Outside faces are kept apart, since daylight there isn't.
    The seats are green: blue is one of the players."""
    keep = lambda lo, hi, mat: not (lo.y > 1.1 or lo.y > 0.7 and hi.y < 1.25 and lo.z > 1.0 and abs(hi.x) < 5.6 and hi.x - lo.x > 1 or hi.x - lo.x < 0.05 and lo.z > 0.9 and abs(lo.y) < 0.1)
    def how(mat):
        if mat.startswith('Dots'): return 'Dots', '#6b6f75'
        if mat.startswith('Fabric'): return 'Fabric', '#37695a'
        return (None, None) if mat.startswith('Glow F2F2EE') else (KINDS[mat.split()[0]], '#' + mat.split()[1])
    raw = fetch(CSM + 'Subway train', keep, how=how)
    half = fetch(CSM + 'Subway train', lambda lo, hi, mat: keep(lo, hi, mat) and hi.y < -0.7, how=how)
    whole = Model('w'); whole.merge(raw, Matrix.Identity(4)); whole.merge(half, scale(1, -1, 1))
    m = Model('Car')
    m.merge(whole, turn(0, 0, 90) @ move(0, 0, -1.0))
    # Poles at the ends of the seats, rails with loops, a line map and adverts over the windows.
    for d in (-4, 0, 4):
        for s in (-1, 1):
            for e in (-1, 1): m.tube([(s * 0.66, d + e * 0.8, 0), (s * 0.66, d + e * 0.8, 2.0), (s * 0.62, d + e * 0.8, 2.31)], 0.019, 'Paint', YELLOW, seg=10)
    for s in (-1, 1):
        m.tube([(s * 0.62, -5.6, 2.3), (s * 0.62, -5.55, 2.02), (s * 0.62, 5.55, 2.02), (s * 0.62, 5.6, 2.3)], 0.017, 'Metal', '#c4c8cc', seg=8)
        for y in np.arange(-5.2, 5.3, 0.52):
            if min(abs(y - d) for d in (-4, 0, 4)) < 0.6: continue
            m.box((s * 0.62, y, 1.94), (0.012, 0.03, 0.14), 'Leather', '#26272b'); m.ring((s * 0.62, y, 1.82), 0.055, 0.011, 'Paint', '#e8e4d8', seg=14, sides=6, rot=(0, 90, 0))
        for i, y in enumerate((-2.0, 2.0)):
            q = Model('a'); q.quad([(-0.55, 0, -0.13), (0.55, 0, -0.13), (0.55, 0, 0.13), (-0.55, 0, 0.13)], 'Picture', '#ffffff', uv=(lambda u: (u[0], u[1] + 0.1, u[2], u[3] - 0.02))(POSTER(2 + i * 2 + (s > 0))))
            m.merge(q, at((s * 1.205, y, 2.08), (0, 0, 90 * -s)))
        for d in (-4, 0, 4):  # the line, over each door
            m.box((s * 1.21, d, 2.06), (0.012, 1.3, 0.2), 'Paint', '#efece2'); m.box((s * 1.2, d, 2.06), (0.01, 1.14, 0.022), 'Paint', '#c93a34')
            for k in range(7): m.cyl((s * 1.198, d - 0.54 + k * 0.18, 2.06), 0.022, 0.012, 'Paint', '#f8f6ee' if k != 3 else YELLOW, seg=12, rot=(0, 90, 0))
    m.box((0, 0, 2.312), (0.34, 11.2, 0.03), 'Steel', '#d8dcde', 0.01)
    if shut:
        for d in (-4, 0, 4):
            for s in (-1, 1):
                for e in (-1, 1): m.merge(leaf(), at((s * 1.335, d, 0)) @ scale(-s, e, 1))
        m.name = 'CarShut'
    # What looks outwards goes into a part of its own.
    out = Model(m.name); out.bins = {}
    for (part, mat), b in m.bins.items():
        i = 0; V = [Vector(v) for v in b['v']]
        split = {k: (dict(v=b['v'], f=[], uv=[], c=[], s=[], e=b['e'], g=[])) for k in ('In', 'Out')}
        for f, s in zip(b['f'], b['s']):
            c = sum((V[k] for k in f), Vector()) / len(f); n = (V[f[1]] - V[f[0]]).cross(V[f[2]] - V[f[0]]); n.normalize()
            o = n.x * (1 if c.x > 0 else -1) > 0.3 and abs(c.x) > 1.285 or c.z > 2.45 or c.z < -0.02 or abs(c.y) > 5.985
            t = split['Out' if o else 'In']; t['f'].append(f); t['uv'] += b['uv'][i:i + len(f)]; t['c'] += b['c'][i:i + len(f)]; t['s'].append(s); i += len(f)
        for k, t in split.items():
            if t['f']: out.bins[(k, mat)] = trim(t)
    return out


def trim(b):
    """Leaves out corners no face uses."""
    used = sorted({i for f in b['f'] for i in f}); new = {o: i for i, o in enumerate(used)}
    return dict(b, v=[b['v'][i] for i in used], f=[[new[i] for i in f] for f in b['f']], e={(new[a], new[c]) for a, c in b['e'] if a in new and c in new})


def strip():
    """The light along the carriage's ceiling."""
    m = Model('Strip'); m.box((0, 0, 2.29), (0.2, 11.0, 0.03), 'Glow', '#f4f7ff'); return m


def tube_():
    """Twelve metres of tunnel, to rush past the windows."""
    m = Model('Tube')
    for s in (-1, 1):
        m.box((s * 2.35, 0, 1.2), (0.1, 12, 5), 'Concrete', '#4a4742')
        for h, r, c in ((0.6, 0.05, '#3a2f22'), (0.8, 0.035, '#22262a'), (2.2, 0.06, '#5a4a30')): m.cyl((s * 2.24, 0, h), r, 12, 'Paint', c, seg=6, rot=(90, 0, 0))
        for y in (-5, -1, 3): m.box((s * 2.27, y, 1.2), (0.1, 0.3, 5), 'Concrete', '#37352f')
        m.box((s * 2.26, 1, 1.55), (0.06, 0.7, 0.12), 'Glow', '#ffc986')
    return m
