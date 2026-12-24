"""The room: a crash-test lab with a fighting floor in the middle. Nothing in here moves, so its light can be baked."""
import copy, functools, random
from base import *
from kit import Model
from textures import CELL
import pieces

W, D, H = ROOM_X, ROOM_Y, HIGH
WALL, PANEL, LOW = '#c3c7ca', '#d5d8da', '#4a4f56'
FLOOR = '#85898d'


@functools.lru_cache
def painted():
    """A dummy whose colour is on it for good, for the ones that only stand about."""
    d = pieces.Dummy()
    for b in d.bins.values(): b['c'] = [tuple(v * (1 - q[3] + q[3] * t) for v, t in zip(q[:3], rgb(SKIN))) + (0.0,) for q in b['c']]
    return d


def cell(name, inset=1):
    x, y, w, h = CELL[name]
    return (x + inset) / 1024, 1 - (y + h - inset) / 1024, (x + w - inset) / 1024, 1 - (y + inset) / 1024


def flat(m, pts, col, h=0.002, z=0.0):
    """Paint on the floor."""
    m.slab(pts, h, 'Floor', col, move(0, 0, z))


def rect(m, x, y, w, d, col, h=0.002, turned=0):
    m.slab([(-w / 2, -d / 2), (w / 2, -d / 2), (w / 2, d / 2), (-w / 2, d / 2)], h, 'Floor', col, at((x, y, 0), (0, 0, turned)))


def hazard(m, x0, y0, x1, y1, wide, step=0.16, h=0.002):
    """A stripe of slanted yellow and black from one point to another."""
    a, b = Vector((x0, y0)), Vector((x1, y1))
    n = max(2, round((b - a).length / step)); n += n % 2
    d = (b - a) / n; side = Vector((-d.y, d.x)).normalized() * wide / 2; slant = d * 0.9
    for i in range(n):
        p, q = a + d * i, a + d * (i + 1)
        e0, e1 = (0 if i == 0 else 1), (0 if i == n - 1 else 1)
        flat(m, [tuple(p - side - slant * 0.5 * e0), tuple(q - side - slant * 0.5 * e1), tuple(q + side + slant * 0.5 * e1), tuple(p + side + slant * 0.5 * e0)], YELLOW if i % 2 else BLACK, h)


def floor(m):
    m.part = 'Floor'
    m.quad([(-W, -D, 0), (W, -D, 0), (W, D, 0), (-W, D, 0)], 'Floor', FLOOR, cuts=5)
    # The measured field: a line every metre, a heavier one every fifth.
    for i in range(-6, 7):
        if i: rect(m, i, 0, 0.012 if i % 3 else 0.026, DEEP * 2 - 0.5, '#5f6366', 0.001)
    for j in range(-4, 5):
        if j: rect(m, 0, j, WIDE * 2 - 0.5, 0.012 if j % 2 else 0.026, '#5f6366', 0.001)
    for i in range(-6, 7):
        for s in (-1, 1):
            letters(m, str(abs(i)), (i + 0.09, s * (DEEP - 0.42), 0.0), 0.13, 'Floor', '#43474a', 0.0016, rot=(0, 0, 0 if s < 0 else 180))
    # The big mark in the middle.
    m.slab([(math.cos(a) * 1.18, math.sin(a) * 1.18) for a in (i * 2 * math.pi / 72 for i in range(72))], 0.0022, 'Floor', '#aeb1b3')
    marker(m, (0, 0, 0), 1.08, 'Floor', h=0.0034, seg=72, colors=('#26282b', '#c79400'))
    m.slab([(math.cos(a) * 0.3, math.sin(a) * 0.3) for a in (i * 2 * math.pi / 40 for i in range(40))], 0.0042, 'Floor', '#aeb1b3')
    letters(m, '07', (0, 0, 0.0042), 0.3, 'Floor', '#26282b', 0.0012, rot=(0, 0, 90), font='DelaGothicOne-Regular')
    # Where the two of them start: player 1 (red) at x = +2.6 here, player 2 (blue) opposite.
    for s, col, word in ((1, '#c8433b', 'A'), (-1, '#3a78c8', 'B')):
        for a, b, w, d in ((0, 0.52, 1.1, 0.06), (0, -0.52, 1.1, 0.06), (0.52, 0, 0.06, 0.98), (-0.52, 0, 0.06, 0.98)):
            rect(m, s * 2.6 + a, b, w, d, col, 0.0028)
        letters(m, word, (s * 3.42, 0, 0.0012), 0.5, 'Floor', col, 0.0016, rot=(0, 0, 90 * s), font='DelaGothicOne-Regular')
    # Round each dummy, and the rails some of them ride on.
    for x, z, yaw, ride in DUMMIES:
        if not ride:
            m.slab([(math.cos(a) * 0.52, math.sin(a) * 0.52) for a in (i * 2 * math.pi / 40 for i in range(40))], 0.0018, 'Floor', '#33363a', move(-x, -z, 0))
            m.slab([(math.cos(a) * 0.46, math.sin(a) * 0.46) for a in (i * 2 * math.pi / 40 for i in range(40))], 0.0026, 'Floor', FLOOR, move(-x, -z, 0))
            continue
        back = 0.13 * (1 if yaw == 0 else -1)
        for s in (-1, 1):
            m.box((-x, -z + back + s * 0.1, 0.008), (ride * 2 + 0.75, 0.035, 0.016), 'Steel', '#8b9096', 0.003)
            m.box((-x + s * (ride + 0.43), -z + back, 0.07), (0.08, 0.34, 0.14), 'Paint', YELLOW, 0.012); m.box((-x + s * (ride + 0.385), -z + back, 0.075), (0.03, 0.2, 0.09), 'Rubber', BLACK, 0.01)
        n = int(ride * 2 / 0.4) + 1
        for i in range(n):
            m.box((-x - ride + i * 2 * ride / (n - 1), -z + back, 0.004), (0.06, 0.3, 0.008), 'Paint', '#3b3f45')
    # Skid marks of earlier tests.
    r = random.Random(5)
    for k in range(9):
        x, y, a = r.uniform(-5, 5), r.uniform(-3.4, 3.4), r.uniform(0, 180)
        rect(m, x, y, r.uniform(0.5, 1.5), 0.05, '#63676a', 0.0009, a)
    hazard(m, -WIDE - 0.42, -DEEP - 0.42, WIDE + 0.42, -DEEP - 0.42, 0.14); hazard(m, -WIDE - 0.42, DEEP + 0.42, WIDE + 0.42, DEEP + 0.42, 0.14)
    hazard(m, -WIDE - 0.42, -DEEP - 0.35, -WIDE - 0.42, DEEP + 0.35, 0.14); hazard(m, WIDE + 0.42, -DEEP - 0.35, WIDE + 0.42, DEEP + 0.35, 0.14)


def barrier(m, x, y, long, turned, col, i=0):
    """One padded block of the wall round the floor. Its padded side looks along -y."""
    w = m.place
    m.place = w @ at((x, y, 0), (0, 0, turned))
    m.box((0, 0.13, 0.055), (long - 0.012, 0.3, 0.11), 'Rubber', '#1d1f22', 0.012)
    m.box((0, 0.13, 0.35), (long - 0.012, 0.24, 0.5), 'Vinyl', col, 0.045, 3)
    dark = col == YELLOW
    m.box((0, 0.13, 0.35), (0.12, 0.246, 0.506), 'Vinyl', BLACK if dark else YELLOW, 0.04, 3)
    for s in (-1, 1):
        m.tube([(s * (long / 2 - 0.2), 0.02, 0.5), (s * (long / 2 - 0.2), -0.012, 0.46), (s * (long / 2 - 0.2), -0.012, 0.36), (s * (long / 2 - 0.2), 0.02, 0.32)], 0.012, 'Fabric', '#1d1f22', seg=6, smooth_path=2)
    m.place = w


def barriers(m):
    m.part = 'Barrier'
    n = 8; long = WIDE * 2 / n
    for i in range(n):
        x = -WIDE + (i + 0.5) * long
        barrier(m, x, DEEP, long, 0, YELLOW if i % 2 else '#24272b'); barrier(m, -x, -DEEP, long, 180, YELLOW if i % 2 else '#24272b')
    n = 6; long = DEEP * 2 / n
    for i in range(n):
        y = -DEEP + (i + 0.5) * long
        barrier(m, -WIDE, y, long, 90, YELLOW if i % 2 else '#24272b'); barrier(m, WIDE, -y, long, -90, YELLOW if i % 2 else '#24272b')
    for sx in (-1, 1):
        for sy in (-1, 1):
            m.cyl((sx * (WIDE + 0.13), sy * (DEEP + 0.13), 0.37), 0.17, 0.74, 'Vinyl', YELLOW, seg=28, bevel=0.03); m.cyl((sx * (WIDE + 0.13), sy * (DEEP + 0.13), 0.4), 0.173, 0.14, 'Vinyl', BLACK, seg=28)
            m.cyl((sx * (WIDE + 0.13), sy * (DEEP + 0.13), 0.755), 0.05, 0.03, 'Glow', '#ff8a2a', seg=16)


def walls(m):
    m.part = 'Wall'
    long = {0: W, 1: D}
    for k, (a, turned, half, far) in enumerate(((0, 0, W, D), (1, 180, W, D), (2, 90, D, W), (3, -90, D, W))):
        w = m.place
        m.place = w @ kit.turn(0, 0, turned) @ move(0, far, 0)  # each one is built facing -y
        window = k == 0
        n = 8 if half == W else 6
        for i in range(n):
            x0, x1 = -half + i * 2 * half / n, -half + (i + 1) * 2 * half / n
            mid, wide = (x0 + x1) / 2, x1 - x0
            hole = window and 2 <= i <= 5
            m.box((mid, 0.05, 0.6), (wide - 0.012, 0.1, 1.176), 'Paint', LOW, 0.008)
            if not hole:
                m.box((mid, 0.05, 1.95), (wide - 0.012, 0.1, 1.476), 'Paint', PANEL if i % 2 else WALL, 0.008)
            m.box((mid, 0.05, 3.55), (wide - 0.012, 0.1, 1.7), 'Paint', WALL, 0.008)
            for sx in (-1, 1):
                for z in (0.12, 1.08, 1.3, 2.6, 2.8, 3.6):
                    if hole and 1.2 < z < 2.7: continue
                    m.cyl((mid + sx * (wide / 2 - 0.07), -0.002, z), 0.011, 0.006, 'Steel', '#8b9096', rot=(90, 0, 0), seg=8)
        m.box((0, 0.02, 1.2), (half * 2, 0.075, 0.022), 'Paint', '#2b2e33')
        # A measuring strip all along, in quarters of a metre.
        m.box((0, -0.004, 1.12), (half * 2, 0.012, 0.07), 'Paint', WHITE)
        for i in range(int(half * 8) + 1):
            x = -half + i * 0.25
            if i % 2 and abs(x + 0.125) < half: m.box((x, -0.011, 1.12), (0.25, 0.004, 0.034), 'Paint', BLACK)
        m.box((0, -0.03, 0.06), (half * 2, 0.05, 0.12), 'Rubber', '#1d1f22', 0.01)
        if window: behind(m)
        if k == 1: grid(m)
        if k == 2: side_a(m)
        if k == 3: side_b(m)
        m.place = w


def behind(m):
    """The control room behind the long window."""
    x0, x1, z0, z1 = -W / 2, W / 2, 1.21, 2.69
    m.box((0, 0.05, z0 - 0.0), (x1 - x0 + 0.1, 0.2, 0.05), 'Paint', '#2b2e33', 0.008); m.box((0, 0.05, z1), (x1 - x0 + 0.1, 0.2, 0.05), 'Paint', '#2b2e33', 0.008)
    for i in range(5):
        x = x0 + i * (x1 - x0) / 4
        m.box((x, 0.05, 1.95), (0.07, 0.18, 1.5), 'Paint', '#2b2e33', 0.008)
    m.part = 'Room'
    c = '#3a4048'
    m.quad([(x0, 2.4, 0.9), (x1, 2.4, 0.9), (x1, 2.4, 2.9), (x0, 2.4, 2.9)], 'Paint', c)
    m.quad([(x0, 0.1, 0.9), (x0, 2.4, 0.9), (x0, 2.4, 2.9), (x0, 0.1, 2.9)], 'Paint', c); m.quad([(x1, 2.4, 0.9), (x1, 0.1, 0.9), (x1, 0.1, 2.9), (x1, 2.4, 2.9)], 'Paint', c)
    m.quad([(x0, 0.1, 0.9), (x1, 0.1, 0.9), (x1, 2.4, 0.9), (x0, 2.4, 0.9)], 'Paint', '#26292e'); m.quad([(x0, 2.4, 2.9), (x1, 2.4, 2.9), (x1, 0.1, 2.9), (x0, 0.1, 2.9)], 'Paint', '#26292e')
    m.box((0, 0.62, 1.22), (x1 - x0 - 0.3, 0.6, 0.06), 'Wood', '#6b5a48', 0.01)
    for i in range(6):
        x = x0 + 0.75 + i * (x1 - x0 - 1.5) / 5
        m.box((x, 0.72, 1.62), (0.62, 0.04, 0.42), 'Rubber', '#121316', 0.012)
        m.box((x, 0.78, 1.36), (0.05, 0.04, 0.25), 'Rubber', '#121316')
        # Seen from the lab, a screen's back; the light falls on whoever sits there.
        m.box((x, 0.745, 1.62), (0.56, 0.006, 0.36), 'Glow', '#4fc6ff')
    for i, (x, s) in enumerate(((-2.7, 'Screen4'), (-0.9, 'Screen3'), (0.9, 'Screen4'), (2.7, 'Screen3'))):
        m.box((x, 2.36, 2.2), (1.44, 0.05, 1.1), 'Rubber', '#101114', 0.012)
        m.quad([(x - 0.68, 2.33, 1.69), (x + 0.68, 2.33, 1.69), (x + 0.68, 2.33, 2.71), (x - 0.68, 2.33, 2.71)], 'Screen', WHITE, cell(s))
    for x in (-2.2, 0.35, 2.5):  # some of the staff are dummies as well
        d = copy.copy(painted()); d.bins = dict(d.bins)
        m.merge(d, at((x, 1.35, 0.28), (0, 0, x * 8)), part='Room')
    m.part = 'Wall'
    m.quad([(x0, 0.06, z0), (x1, 0.06, z0), (x1, 0.06, z1), (x0, 0.06, z1)], 'Glass', WHITE)
    letters(m, 'IMPACT LAB 07', (0, -0.012, 3.35), 0.62, 'Paint', '#24272b', 0.012, font='DelaGothicOne-Regular')
    for s in (-1, 1): marker(m, (s * 3.75, -0.004, 3.35), 0.3, rot=(90, 0, 0), h=0.014)
    for s, p in ((-1, 'Poster2'), (1, 'Poster0')): hang(m, s * 5.4, 2.0, p)


def hang(m, x, z, name, w=0.72, h=1.08):
    m.box((x, -0.008, z), (w + 0.05, 0.02, h + 0.05), 'Paint', '#24272b', 0.004)
    m.quad([(x - w / 2, -0.0195, z - h / 2), (x + w / 2, -0.0195, z - h / 2), (x + w / 2, -0.0195, z + h / 2), (x - w / 2, -0.0195, z + h / 2)], 'Decal', WHITE, cell(name))


def grid(m):
    """The checked wall that high-speed cameras measure against."""
    n, k = 26, 0.25
    m.box((0, -0.012, 2.1), (n * k + 0.1, 0.03, 7 * k + 0.1), 'Paint', '#2b2e33', 0.004)
    for i in range(n):
        for j in range(7):
            m.box((-(n - 1) * k / 2 + i * k, -0.029, 2.1 + (j - 3) * k), (k, 0.004, k), 'Paint', WHITE if (i + j) % 2 else '#202226')
    for i in range(0, n + 1, 4):
        letters(m, f'{i * 25}', (-(n * k) / 2 + i * k, -0.014, 3.16), 0.13, 'Paint', '#24272b', 0.004)
    letters(m, 'SECTOR 7', (0, -0.012, 3.62), 0.42, 'Paint', '#24272b', 0.01, font='DelaGothicOne-Regular')
    for s, p in ((-1, 'Poster1'), (1, 'Poster3')): hang(m, s * 5.4, 2.0, p)


def side_a(m):
    """Spare dummies on hooks, and a shelf of heads."""
    for i, x in enumerate((-3.4, -2.3, -1.2)):
        m.box((x, -0.06, 2.42), (0.5, 0.05, 0.06), 'Steel', '#5b6066', 0.006); m.tube([(x, -0.06, 2.42), (x, -0.2, 2.4), (x, -0.24, 2.2)], 0.012, 'Steel', '#8b9096', seg=8, smooth_path=3)
        d = copy.copy(painted()); d.bins = dict(d.bins)
        for key in [k for k in d.bins if k[0] == 'Post']: del d.bins[key]
        m.merge(d, at((x, -0.24, 0.42), (6, 0, (-14, 9, -5)[i])), part='Wall')
    for z in (1.62, 2.3):
        m.box((2.4, -0.2, z), (2.4, 0.34, 0.035), 'Steel', '#5b6066', 0.005)
        for s in (-1.05, 0, 1.05): m.box((2.4 + s, -0.15, z - 0.09), (0.03, 0.26, 0.15), 'Steel', '#5b6066')
    for i in range(5):
        k = Model('Head'); d = painted()
        for (part, mat), b in d.bins.items():
            if part == 'Post': continue
            keep = [f for f in range(len(b['f'])) if min(b['v'][v][2] for v in b['f'][f]) > 1.465]
            if keep: some(k, part, mat, b, keep)
        m.merge(k, at((1.5 + i * 0.45, -0.2, 1.64 - 1.468 + (0.68 if i % 2 else 0)), (0, 0, (20, -15, 5, -30, 12)[i])), part='Wall')
    letters(m, 'SPARE PARTS', (2.4, -0.012, 2.9), 0.26, 'Paint', '#24272b', 0.008, font='DelaGothicOne-Regular')
    letters(m, 'STAFF', (-2.3, -0.012, 2.9), 0.26, 'Paint', '#24272b', 0.008, font='DelaGothicOne-Regular')


def some(k, part, mat, b, keep):
    """Some of the faces of one model, in another."""
    out = k.bins.setdefault((part, mat), dict(v=[], f=[], uv=[], c=[], s=[], e=set(), g=[]))
    starts, n = [], 0
    for f in b['f']: starts.append(n); n += len(f)
    new = {}
    for f in keep:
        face = []
        for i, v in enumerate(b['f'][f]):
            if v not in new: new[v] = len(out['v']); out['v'].append(b['v'][v])
            face.append(new[v]); out['uv'].append(b['uv'][starts[f] + i]); out['c'].append(b['c'][starts[f] + i])
        out['f'].append(face); out['s'].append(b['s'][f])
    out['e'].update((min(new[a], new[c]), max(new[a], new[c])) for a, c in b['e'] if a in new and c in new)


def side_b(m):
    """The big door the cars come in by."""
    m.box((0, -0.03, 1.55), (4.4, 0.08, 3.1), 'Paint', '#33373d', 0.01)
    for i in range(10):
        m.box((0, -0.075, 0.2 + i * 0.29), (4.0, 0.03, 0.265), 'Paint', '#8d949b', 0.012)
    for s in (-1, 1):
        for i in range(10):
            m.box((s * 2.1, -0.075, 0.155 + i * 0.31), (0.16, 0.024, 0.155), 'Paint', YELLOW); m.box((s * 2.1, -0.075, 0.31 + i * 0.31), (0.16, 0.024, 0.155), 'Paint', BLACK)
    letters(m, 'SLED BAY', (0, -0.012, 3.5), 0.34, 'Paint', '#24272b', 0.01, font='DelaGothicOne-Regular')
    letters(m, '07', (0, -0.09, 1.6), 1.1, 'Paint', '#eceef0', 0.004, font='DelaGothicOne-Regular')
    for s in (-1, 1): m.ball((s * 2.35, -0.08, 3.25), 0.07, 'Glow', '#ff4a2a', seg=16)
    hang(m, -4.2, 2.0, 'Poster2'); hang(m, 4.2, 2.0, 'Poster0')


def ceiling(m):
    m.part = 'Ceiling'
    m.quad([(-W, D, H), (W, D, H), (W, -D, H), (-W, -D, H)], 'Concrete', '#6c7073')
    for y in (-4.2, -1.4, 1.4, 4.2):  # trusses
        for z in (H - 0.12, H - 0.5): m.box((0, y, z), (W * 2, 0.07, 0.05), 'Steel', '#4b5056')
        n = 28
        for i in range(n):
            x0, x1 = -W + i * 2 * W / n, -W + (i + 1) * 2 * W / n
            m.tube([(x0, y, H - (0.12 if i % 2 else 0.5)), (x1, y, H - (0.5 if i % 2 else 0.12))], 0.016, 'Steel', '#4b5056', seg=6)
    # The lights: long bright boxes over the floor, as filming at a thousand pictures a second needs.
    for x in (-4.4, 0, 4.4):
        for y in (-2.7, 0, 2.7):
            m.box((x, y, H - 0.62), (2.5, 0.52, 0.12), 'Paint', '#2b2e33', 0.012)
            m.box((x, y, H - 0.683), (2.38, 0.42, 0.012), 'Glow', '#fff6ea')
            for s in (-1, 1): m.tube([(x + s * 1.0, y, H - 0.56), (x + s * 1.0, y, H)], 0.008, 'Steel', '#8b9096', seg=6)
    for y in (-2.05, 2.05):  # cable trays and pipes
        m.box((0, y, H - 0.2), (W * 2, 0.3, 0.05), 'Steel', '#5b6066')
        for k, c in enumerate(('#a11d1d', '#1b4fa0', '#1d1f22', '#c49a1a')): m.tube([(-W, y - 0.1 + k * 0.06, H - 0.16), (W, y - 0.1 + k * 0.06, H - 0.16)], 0.018, 'Rubber', c, seg=6)
    for y in (-5.3, 5.3): m.tube([(-W, y, H - 0.3), (W, y, H - 0.3)], 0.13, 'Steel', '#9aa0a6', seg=18)


def camera(m, x, y, look):
    """A high-speed camera on a tripod, with its lamp."""
    w = m.place
    m.place = w @ at((x, y, 0), (0, 0, look))
    for a in (90, 210, 330):
        q = math.radians(a); m.tube([(0, 0, 1.12), (math.cos(q) * 0.36, math.sin(q) * 0.36, 0.01)], 0.015, 'Steel', '#33373d', seg=8)
    m.cyl((0, 0, 1.18), 0.035, 0.16, 'Steel', '#5b6066', seg=16)
    m.box((0, 0.03, 1.36), (0.15, 0.3, 0.17), 'Paint', '#24272b', 0.014); m.cyl((0, -0.18, 1.36), 0.055, 0.14, 'Rubber', '#131416', rot=(90, 0, 0), seg=24, bevel=0.005); m.cyl((0, -0.252, 1.36), 0.043, 0.006, 'Visor', '#0c1220', rot=(90, 0, 0), seg=24)
    m.box((0, 0.06, 1.5), (0.03, 0.2, 0.04), 'Rubber', '#131416', 0.008); m.ball((0.05, -0.122, 1.42), 0.007, 'Glow', '#ff3a2a', seg=8)
    m.quad([(0.079, -0.015, 1.31), (0.079, 0.115, 1.31), (0.079, 0.115, 1.41), (0.079, -0.015, 1.41)], "Screen", WHITE, cell("Screen0"))
    m.place = w


def tyres(m, x, y, n):
    for i in range(n):
        m.lathe([(0.17, 0), (0.2, -0.005), (0.29, 0.0), (0.315, 0.025), (0.32, 0.06), (0.32, 0.12), (0.315, 0.155), (0.29, 0.18), (0.2, 0.185), (0.17, 0.18), (0.16, 0.09), (0.17, 0)], 'Rubber', '#232529' if i % 2 else '#e2e4e6', (x + (i % 2) * 0.02, y, i * 0.183 + 0.006), seg=36, caps=False)


def sled(m):
    """A cut-open test car on its sled, with somebody in it."""
    w = m.place
    m.place = w @ at((-7.35, -3.3, 0), (0, 0, 90))
    for s in (-1, 1): m.box((0, s * 0.38, 0.05), (2.6, 0.07, 0.1), 'Steel', '#5b6066', 0.01)
    m.box((0, 0, 0.2), (1.9, 1.0, 0.16), 'Paint', YELLOW, 0.02)
    for i in range(9): m.box((-0.8 + i * 0.2, -0.503, 0.2), (0.07, 0.006, 0.17), 'Paint', BLACK, rot=(0, 28, 0))
    m.blob([((0.05, 0, 0.42), (0.3, 0.27, 0.09)), ((-0.3, 0, 0.78), (0.1, 0.26, 0.42), (0, -14, 0)), ((-0.42, 0, 1.28), (0.07, 0.13, 0.11), (0, -14, 0))], 'Leather', '#2b2e33', 0.02, 5, 2200)
    m.box((-0.58, 0, 0.72), (0.07, 0.8, 0.95), 'Steel', '#6d7278', 0.01, rot=(0, -14, 0))
    m.ring((0.62, 0, 0.95), 0.17, 0.016, 'Rubber', '#131416', rot=(0, 62, 0), seg=30); m.tube([(0.62, 0, 0.95), (0.95, 0, 0.7), (0.95, 0, 0.28)], 0.03, 'Steel', '#5b6066', seg=10)
    s_ = [(-0.24, 0, 0.62), (-0.33, 0, 0.98)]
    V = lambda *p: Vector(p)
    m.blob([((-0.2, 0, 0.6), (0.13, 0.16, 0.1)), ((-0.3, 0, 0.95), (0.115, 0.17, 0.16), (0, -14, 0))], 'Vinyl', SKIN, 0.014, 4, 1800); m.blob([((-0.24, 0, 0.75), (0.1, 0.13, 0.1))], 'Rubber', '#1e2023', 0.016, 3, 500)
    m.blob([((-0.33, 0, 1.3), (0.095, 0.08, 0.105)), ((-0.27, 0, 1.24), (0.06, 0.06, 0.05))], 'Vinyl', SKIN, 0.01, 3, 1600); m.cyl((-0.34, 0, 1.15), 0.045, 0.1, 'Rubber', '#1e2023', seg=18)
    marker(m, (-0.33, -0.079, 1.33), 0.024, rot=(90, 0, 0), h=0.004, seg=20)
    for s in (-1, 1):
        m.blob([(V(-0.12, s * 0.1, 0.6), V(0.3, s * 0.12, 0.66), 0.08, 0.058), (V(0.3, s * 0.12, 0.66), V(0.58, s * 0.12, 0.36), 0.055, 0.038), (V(0.58, s * 0.12, 0.33), V(0.7, s * 0.12, 0.36), 0.035, 0.03)], 'Vinyl', SKIN, 0.012, 4, 1300)
        m.blob([(V(-0.3, s * 0.2, 1.05), V(-0.06, s * 0.25, 0.84), 0.05, 0.042), (V(-0.06, s * 0.25, 0.84), V(0.5, s * 0.14, 0.98), 0.04, 0.03), (V(0.5, s * 0.14, 0.98), (0.05, 0.035, 0.04))], 'Vinyl', SKIN, 0.011, 4, 1000)
        m.ball((-0.31, s * 0.2, 1.06), 0.052, 'Rubber', '#1e2023', seg=16)
    m.tube([(-0.42, 0.17, 1.12), (-0.24, 0.1, 1.08), (-0.18, -0.02, 0.9), (-0.14, -0.16, 0.66)], 0.022, 'Fabric', '#24272b', seg=8, flat=0.25, smooth_path=4)
    m.place = w


def props(m):
    m.part = 'Prop'
    camera(m, 7.3, 5.3, -54); camera(m, -7.3, 5.3, 54); camera(m, 7.3, -5.3, -126); camera(m, 2.0, 5.45, 0); camera(m, -3.2, -5.5, 180)
    tyres(m, -7.7, 0.2, 5); tyres(m, -7.6, 0.92, 3); tyres(m, 7.75, 2.6, 4); tyres(m, 5.6, -5.75, 4)
    sled(m)
    # A bin of arms and legs.
    m.box((7.6, -2.4, 0.4), (1.0, 1.3, 0.05), 'Steel', '#5b6066')
    for a, b, w, d in ((0, 0.63, 1.0, 0.04), (0, -0.63, 1.0, 0.04), (0.48, 0, 0.04, 1.3), (-0.48, 0, 0.04, 1.3)): m.box((7.6 + a, -2.4 + b, 0.62), (w, d, 0.42), 'Paint', '#2f6fb0', 0.008)
    for sx in (-1, 1):
        for sy in (-1, 1): m.cyl((7.6 + sx * 0.42, -2.4 + sy * 0.55, 0.19), 0.03, 0.38, 'Steel', '#5b6066', seg=10)
    r = random.Random(3)
    for i in range(16):
        p = Vector((7.6 + r.uniform(-0.3, 0.3), -2.4 + r.uniform(-0.42, 0.42), 0.62 + i * 0.022)); d = Vector((r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(-0.2, 0.75))).normalized() * r.uniform(0.14, 0.22)
        big = i % 2
        m.blob([(p - d, p + d, 0.07 if big else 0.045, 0.05 if big else 0.034)], 'Vinyl', SKIN, 0.013, 3, 450)
        m.ball(p + d * 1.05, 0.045 if big else 0.03, 'Rubber', '#1e2023', seg=12)
    # Barrels, a tool cart, boxes.
    for x, y, c in ((5.2, 5.7, YELLOW), (5.85, 5.6, '#2f6fb0'), (-5.4, 5.65, YELLOW), (0.4, -5.75, '#b43a30')):
        m.lathe([(0.27, 0), (0.285, 0.01), (0.285, 0.28), (0.297, 0.3), (0.285, 0.32), (0.285, 0.56), (0.297, 0.58), (0.285, 0.6), (0.285, 0.85), (0.27, 0.865), (0.25, 0.85), (0, 0.85)], 'Paint', c, (x, y, 0), seg=36)
        m.lathe([(0.2865, 0), (0.2865, 0.16)], 'Paint', BLACK, (x, y, 0.36), seg=36, caps=False)
    m.box((-1.4, -5.75, 0.5), (0.95, 0.5, 0.75), 'Paint', '#b43a30', 0.015)
    for i in range(4): m.box((-1.4, -5.495, 0.24 + i * 0.175), (0.86, 0.02, 0.15), 'Paint', '#c94a3e', 0.006); m.box((-1.4, -5.475, 0.29 + i * 0.175), (0.5, 0.02, 0.015), 'Steel', STEEL)
    for sx in (-1, 1):
        for sy in (-1, 1): m.cyl((-1.4 + sx * 0.38, -5.75 + sy * 0.17, 0.06), 0.06, 0.035, 'Rubber', '#131416', rot=(0, 90, 0), seg=18)
    d = pieces.Knife(); m.merge(d, at((-1.55, -5.7, 0.885), (0, 90, 60)), part='Prop'); m.merge(d, at((-1.25, -5.8, 0.885), (0, 90, 100)), part='Prop')
    for x, y, s, a in ((-5.0, -5.6, 0.6, 8), (-5.75, -5.7, 0.5, -12), (-5.2, -5.62, 0.42, 25)):
        z = 0.6 if s == 0.42 else 0
        m.box((x, y, z + s / 2), (s, s, s), 'Paint', '#b98f5a', 0.006, rot=(0, 0, a)); m.box((x, y, z + s / 2), (s + 0.003, 0.05, s + 0.003), 'Paint', '#d7c08c', rot=(0, 0, a))


def Lab():
    m = Model('Lab')
    floor(m); barriers(m); walls(m); ceiling(m); props(m)
    return m
