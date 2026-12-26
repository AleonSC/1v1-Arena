"""The ship itself, as far as it stands still: a bunk room, and four stretches of corridor, each with a colour of its own."""
from base import *

NAVY, ORANGE, AMBER, CREAM, INK, YELLOW, STEEL, BONE = '#34506a', '#e0622e', '#f0a040', '#f3e8cf', '#1d2130', '#f2b632', '#8fa6b4', '#dfe6e8'
BACK = -4.6
# From z to z: frames, panels, panels, floor, and how long a bay is
ZONES = [(BACK, 0.0, '#4a4480', '#b48fb4', '#93749e', '#766088', 2.3), (0.0, DoorZ, '#3f4c86', '#c79c8c', '#a87c78', '#86707c', 3.4), (DoorZ, GapTo, '#2d585e', '#6aa39c', '#4f8583', '#476670', 2.9),
         (GapTo, ShutterZ, '#46385c', '#9a78a6', '#7d5c8f', '#6a6186', 2.9), (ShutterZ, EndZ, '#6e4a44', '#e6cfa4', '#d3a878', '#8f7668', 3.2)]
LAMPS = []  # (kind, where, which way, how strong, colour, size)
L_LOW, L_UP = math.hypot(WIDE[0] - EDGE[0], WIDE[1] - EDGE[1]), math.hypot(WIDE[0] - TOP[0], TOP[1] - WIDE[1])


def on_wall(side, low, v, z):
    """A place on the lower or upper wall: where, out of the wall, up the wall. v: how far up, 0 to 1."""
    a, b = (EDGE, WIDE) if low else (WIDE, TOP); u = V(side * (b[0] - a[0]), b[1] - a[1], 0); u /= np.linalg.norm(u)
    out = V(-side * u[1] * side * side, side * u[0], 0) if side > 0 else V(u[1], -u[0], 0)
    if out @ V(-side, 0, 0) < 0: out = -out
    return V(side * (a[0] + (b[0] - a[0]) * v), a[1] + (b[1] - a[1]) * v, z), out, u


def windows(z):
    """Which upper walls are open there: left, right."""
    if 3.0 < z < 13.8: return True, False
    if 24.5 < z < GapTo + 0.2: return True, True
    if 17.5 < z < 24.5: return False, False
    if 49 < z < 59: return False, True
    return False, False


def rib(s, z, col, trim, wide=0.30, k=0.905):
    """A frame all round but for the floor."""
    out = [V(p) for p in HEX]; mid = V(0, 1.72); inn = [mid + (p - mid) * k for p in out]; inn[0], inn[-1] = V(-EDGE[0] + 0.16, 0), V(EDGE[0] - 0.16, 0)
    for i in range(5):
        a, b, d, e = out[i], out[i + 1], inn[i + 1], inn[i]
        s.prism([a, b, d, e], z - wide / 2, z + wide / 2, col, 0, caps=(True, True))
        for q in (-1, 1): s.line((*e, z + q * wide / 2), (*d, z + q * wide / 2), 1.0)
        if i in (1, 2, 3, 4): s.line((*e, z - wide / 2), (*e, z + wide / 2), 0.8)
    if trim:
        k2 = k - 0.018; i2 = [mid + (p - mid) * k2 for p in out]
        for i in range(1, 4): s.prism([mid + (out[i] - mid) * (k + .002), mid + (out[i + 1] - mid) * (k + .002), i2[i + 1], i2[i]], z - 0.07, z + 0.07, trim, 0.4)


def panel(s, side, low, z0, z1, col, col2, dice):
    """One bay of wall: a slab, and two plates on it."""
    at, out, up = on_wall(side, low, 0.5, (z0 + z1) / 2); h = L_LOW if low else L_UP; w = z1 - z0; s.wall(at, out, up)
    s.box((0, 0, -0.05), (w, h, 0.1), col, 0, skip='z')
    k = 2 if h > 2 else 1
    for i in range(k):
        y = (i + 0.5) / k * h - h / 2; a = dice.uniform(0.92, 1.08)
        s.box((0, y, 0.012), (w - 0.62, h / k - 0.16, 0.03), (*[min(1, c * a) for c in rgb(col2)[:3]], 1.0), 0.55, skip='z')
        for x in (-1, 1): s.disc((x * (w / 2 - 0.42), y + (h / k / 2 - 0.17), 0.029), 0.022, INK, sides=6)
    s.on()


def hazard(s, c, w, h, out, up=(0, 1, 0), n=None):
    """Yellow and black."""
    f = s.seen(out, up); n = n or max(2, round(w / h * 0.8)); q = lambda x, y: V(c) + f @ V(x * w / 2, y * h / 2, 0)
    s.face([q(-1, -1), q(-1, 1), q(1, 1), q(1, -1)], YELLOW, seen=True)
    lift = f @ V(0, 0, 0.004); d = 1.0 / n
    for i in range(n): x = -1 + 2 * i * d; s.face([p + lift for p in (q(x + d * .1, -1), q(x + d, 1), q(min(1, x + 1.9 * d), 1), q(x + d, -1))], INK, seen=True)


def wall_with_doors(s, z, col, col2, frames, high=2.35):
    """Two doorways, red's and blue's."""
    x0, x1 = LaneX - DoorHalf, LaneX + DoorHalf; hx = lambda y: WIDE[0] - (y - WIDE[1]) * (WIDE[0] - TOP[0]) / (TOP[1] - WIDE[1]); t = WallHalf
    s.box((0, high / 2, z), (2 * x0, high, 2 * t), col, 0.8, skip='yY')
    for q in SIDES: s.prism([(q * x1, 0), (q * EDGE[0], 0), (q * WIDE[0], WIDE[1]), (q * hx(high), high), (q * x1, high)], z - t, z + t, col, 0)
    s.prism([(-hx(high), high), (-TOP[0], TOP[1]), TOP, (hx(high), high)], z - t, z + t, col, 0)
    for q, team in zip(SIDES, (RED, BLUE)):
        c = q * LaneX; f = frames or team
        for w in (-1, 1): s.box((c + w * (DoorHalf + 0.09), high / 2, z), (0.18, high, 2 * t + 0.22), f, 0.9, skip='yY')
        s.box((c, high + 0.11, z), (2 * DoorHalf + 0.36, 0.22, 2 * t + 0.22), f, 0.9)
        s.box((c, 0.012, z), (2 * DoorHalf, 0.03, 2 * t + 0.3), INK, 0.5, skip='y')
        if frames: s.box((c, high + 0.34, z), (0.7, 0.2, 2 * t + 0.16), team, 0.8)
    for d in (-1, 1):
        s.box((0, 1.05, z + d * (t + 0.02)), (1.1, 1.5, 0.05), col2, 0.6)
        s.box((0, 3.05, z + d * (t + 0.03)), (2.7, 0.72, 0.07), col2, 0.6)


def holed(poly, c, r, n=28):
    """For a wall with a round hole: its outline and the hole's, corner by corner."""
    ang = lambda p: math.atan2(p[1] - c[1], p[0] - c[0]); ts = sorted([i / n * 2 * math.pi - math.pi for i in range(n)] + [ang(p) for p in poly]); ts = [t for i, t in enumerate(ts) if i == 0 or t - ts[i - 1] > 1e-3]
    def hit(t):
        d = V(math.cos(t), math.sin(t)); best = 1e9
        for i in range(len(poly)):
            a, b = V(poly[i]), V(poly[(i + 1) % len(poly)]); e = b - a; det = d[0] * -e[1] + d[1] * e[0]
            if abs(det) < 1e-9: continue
            w = a - V(c); k = (w[0] * -e[1] + w[1] * e[0]) / det; u = (d[0] * w[1] - d[1] * w[0]) / det
            if k > 0 and -1e-6 <= u <= 1 + 1e-6: best = min(best, k)
        return V(c) + d * best
    return [hit(t) for t in ts], [V(c) + r * V(math.cos(t), math.sin(t)) for t in ts]


HATCH_Y, HATCH_R, POD_R = 1.16, 0.86, 2.3
WHEEL_Y = 1.22


def end_wall(s):
    z, t, col = EndZ, WallHalf, '#8a5238'
    half = [(0, 0), (EDGE[0], 0), WIDE, TOP, (0, TOP[1])]
    for q, team in zip(SIDES, (RED, BLUE)):
        o, i = holed(half, (HatchX, HATCH_Y), HATCH_R)
        if q < 0: o, i = [V(-p[0], p[1]) for p in o], [V(-p[0], p[1]) for p in i]
        s.frame(o, i, z - t, z + t, col, 0)
        ring = lambda r: [V(q * HatchX + math.cos(a) * r, HATCH_Y + math.sin(a) * r) for a in np.arange(28) * 2 * math.pi / 28]
        s.frame(ring(HATCH_R + 0.17), ring(HATCH_R - 0.02), z - t - 0.13, z + t + 0.05, team, 1.0, inside=ORANGE)
        for a in range(8): p = V(q * HatchX + math.cos(a * math.pi / 4 + .39) * (HATCH_R + 0.08), HATCH_Y + math.sin(a * math.pi / 4 + .39) * (HATCH_R + 0.08), z - t - 0.135); s.disc(p, 0.03, INK, (0, 0, -1), sides=8)
        # Where the wheel sits
        s.disc((q * WheelX, WHEEL_Y, z - t - 0.05), 0.56, '#5a3a34', (0, 0, -1), sides=28, w=0.9); s.tube([(q * WheelX, WHEEL_Y, z - t), (q * WheelX, WHEEL_Y, z - t - 0.05)], 0.56, '#5a3a34', 28)
        s.tube([(q * WheelX, WHEEL_Y, z - t), (q * WheelX, WHEEL_Y, z - t - 0.13)], 0.07, STEEL, 12, ends=True)
        s.tube([(q * WheelX, WHEEL_Y + 0.6, z - t - 0.05), (q * WheelX, 2.35, z - t - 0.05), (q * HatchX, 2.35, z - t - 0.05), (q * HatchX, HATCH_Y + HATCH_R + 0.1, z - t - 0.05)], 0.045, team, 8)
        s.sign('turn', (q * WheelX, 0.42, z - t - 0.02), 0.72, 0.24, (0, 0, -1), line=0.6)
        s.box((q * HatchX, 0.13, z - t - 0.30), (1.5, 0.26, 0.34), '#6d4434', 0.8, skip='yZ')
    s.box((0, 3.0, z - t - 0.05), (3.4, 0.86, 0.1), INK, 0.8); s.sign('pod', (0, 3.0, z - t - 0.105), 2.16, 0.72, (0, 0, -1))
    for q in SIDES: s.box((q * 2.06, 3.0, z - t - 0.12), (0.5, 0.5, 0.1), '#ffd98a', 0.8, tops=None)


def pod_inside(s):
    """A round room behind the last wall, seen only through the hatches."""
    z0 = EndZ + WallHalf; c = V(0, 1.35, z0 + 1.9); n, m = 18, 10; pt = lambda i, j: c + POD_R * V(math.sin(j / m * math.pi) * math.cos(i / n * 2 * math.pi), math.sin(j / m * math.pi) * math.sin(i / n * 2 * math.pi) * 0.95, -math.cos(j / m * math.pi))
    for j in range(m):
        for i in range(n):
            p = [pt(i, j), pt(i, j + 1), pt(i + 1, j + 1), pt(i + 1, j)]
            if min(x[2] for x in p) < z0 - 0.02: p = [V(x[0], x[1], max(x[2], z0)) for x in p]
            if j == m - 1: continue  # the window ahead
            col = '#ffeab0' if (i // 3 + j // 2) % 2 else '#ffd98a'
            s.face(p[::-1] if np.cross(p[1] - p[0], p[2] - p[0]) @ (c - p[0]) < 0 else p, rgb(col, a=SHINES))
    s.box((0, -0.35, z0 + 1.9), (3.4, 0.9, 3.6), '#c9793f', 0)
    for q in SIDES: s.box((q * 0.8, 0.45, z0 + 2.4), (0.8, 0.16, 0.8), (RED, BLUE)[q > 0], 0.8); s.box((q * 0.8, 1.0, z0 + 2.85), (0.8, 1.1, 0.16), (RED, BLUE)[q > 0], 0.8)


def lamp(s, z, w=1.25, l=1.5, col='#ffe25a', power=1.0, light='#ffb45e', x=0.0):
    s.box((x, TOP[1] - 0.05, z), (w + 0.22, 0.1, l + 0.22), INK, 0.7, skip='Y')
    s.face([(x - w / 2, TOP[1] - 0.105, z + l / 2), (x - w / 2, TOP[1] - 0.105, z - l / 2), (x + w / 2, TOP[1] - 0.105, z - l / 2), (x + w / 2, TOP[1] - 0.105, z + l / 2)], rgb(col, a=SHINES)); s.loop([(x + a * w / 2, TOP[1] - 0.106, z + b * l / 2) for a, b in ((-1, -1), (-1, 1), (1, 1), (1, -1))], 0.6)
    LAMPS.append(('AREA', (x, TOP[1] - 0.13, z), (0, -1, 0), 46 * power, light, (w, l)))


def zone(s, k, dice):
    z0, z1, FR, PAN, PAN2, FLO, bay = ZONES[k]; n = round((z1 - z0) / bay); bay = (z1 - z0) / n
    for i in range(n):
        a, b = z0 + i * bay, z0 + (i + 1) * bay; mid = (a + b) / 2; hole = GapFrom - 0.05 < mid < GapTo + 0.05; win = windows(mid)
        if i and abs(a - EndZ) > 0.1: rib(s, a, FR, AMBER if (i + k) % 3 == 0 else None)
        for w, side in enumerate(SIDES):
            if not hole: panel(s, side, True, a, b, PAN, PAN2, dice)
            if not win[w]: panel(s, side, False, a, b, PAN2, PAN, dice)
            else:
                # A sill, a lintel and a crossbar
                at, out, up = on_wall(side, False, 0.5, mid); s.wall(at, out, up)
                for y in (-1, 1): s.box((0, y * (L_UP / 2 - 0.11), 0), (bay, 0.22, 0.16), FR, 0.8)
                s.on()
        c = PAN2 if i % 2 else PAN
        s.box((0, TOP[1] + 0.05, mid), (2 * TOP[0], 0.1, bay), mix(c, INK, .25), 0, skip='Y')
        for x in SIDES: s.box((x * 1.62, TOP[1] - 0.012, mid), (1.3, 0.03, bay - 0.7), mix(c, INK, .1), 0.55, skip='Y')
        if not hole:
            floor(s, max(a, z0), b, FLO, dice)
            for side in SIDES: s.box((side * 3.27, .02, mid), (.26, .16, bay), FR, .6, skip='y')  # no light under the walls


def floor(s, a, b, col, dice):
    """Plates to either side, a ribbed walkway in the middle."""
    parts = [(a, min(b, GapFrom))] if a < GapFrom < b else [(max(a, GapTo), b)] if a < GapTo < b else [(a, b)]
    for a, b in parts:
        l, mid = b - a, (a + b) / 2
        s.box((0, -0.09, mid), (2 * EDGE[0], 0.1, l), mix(col, INK, .55), 0)
        for x in SIDES:
            for q in range(2):
                k = dice.uniform(.9, 1.08); s.box((x * 2.02, -0.02, a + l * (q + .5) / 2), (2.26, 0.04, l / 2 - 0.035), (*[min(1, c * k) for c in rgb(col)[:3]], 1.0), 0.5, skip='y')
        s.box((0, -0.03, mid), (1.72, 0.05, l - 0.02), mix(col, INK, .35), 0.6, skip='y')
        n = int(l / 0.24)
        for q in range(n): s.box((0, 0.0, a + l * (q + .5) / n), (1.56, 0.02, 0.09), mix(col, CREAM, .18), 0.35 if q % 2 else 0, skip='y')


def conduit(s, side, pts, z=None):
    """What a station is wired to its gate with, in its colour."""
    s.tube(pts, 0.045, (RED, BLUE)[side > 0], 8)


def pipes(s):
    for x, y, r, col, z0, z1 in ((-2.28, 3.42, .13, '#c05a2c', BACK, 45.8), (-2.0, 3.6, .07, YELLOW, BACK, 45.8), (2.30, 3.40, .10, '#c05a2c', BACK, 45.8), (2.02, 3.58, .14, '#d8743c', BACK, 45.8), (2.2, 3.45, .15, '#b9532c', 46.2, 61.7), (-2.2, 3.45, .12, '#b9532c', 46.2, 61.7), (3.62, .60, .10, '#c05a2c', 0.2, 29), (3.76, .90, .06, '#c9b45a', 0.2, 29), (-3.62, .60, .08, '#c05a2c', 17.3, 29), (-3.6, .62, .11, '#8b4a78', 35.4, 45.7), (3.6, .62, .11, '#8b4a78', 35.4, 45.7)):
        k = max(1, round((z1 - z0) / 5)); s.tube([(x, y, z0 + (z1 - z0) * i / k) for i in range(k + 1)], r, col, 12)
        for z in np.arange(z0 + 0.9, z1, 1.7): s.tube([(x, y, z - .07), (x, y, z + .07)], r * 1.28, INK if r > .08 else NAVY, 12, ends=True, w=0.5)


# ---------------------------------------------------------------- what stands and hangs about

def bunk(s, side):
    team = (RED, BLUE)[side > 0]; x = side * 2.45; z0, z1 = -3.9, -1.7; mid = (z0 + z1) / 2
    for y, blanket in ((0.42, team), (1.62, '#7c83a8')):
        s.box((x, y - 0.06, mid), (1.0, 0.14, z1 - z0), '#cfd3df', 0.9); s.box((x, y + 0.07, mid), (0.92, 0.14, z1 - z0 - 0.1), CREAM, 0.6, skip='y')
        s.box((x - side * 0.03, y + 0.15, mid + 0.28), (0.98, 0.10, 1.5), blanket, 0.8, skip='y'); s.box((x, y + 0.20, z0 + 0.28), (0.66, 0.15, 0.36), '#ffffff', 0.8, bevel=0)
        if y < 1: s.box((x - side * 0.35, y + 0.17, mid - 0.40), (0.35, 0.12, 0.35), mix(blanket, INK, .15), 0.6, turn((0, 1, 0), 25))
    for z in (z0, z1): s.box((x - side * 0.46, 1.05, z), (0.08, 2.1, 0.08), team, 0.9); s.box((x + side * 0.46, 1.05, z), (0.08, 2.1, 0.08), team, 0.9)
    for y in (0.75, 1.05, 1.35): s.tube([(x - side * 0.46, y, z1), (x - side * 0.46, y, z1 - 0.34)], 0.025, team, 6)
    s.box((x - side * 0.46, 1.0, z1 - 0.36), (0.06, 1.4, 0.05), team, 0.7)


def crates(s, at, col, n=2, rot=0):
    s.on(at, turn((0, 1, 0), rot))
    for i in range(n): w = 0.62 - 0.06 * i; s.box((0.03 * i, 0.29 + 0.58 * i, 0.04 * i), (w, 0.56, w), mix(col, CREAM, .1 * i), 0.9); s.box((0.03 * i, 0.29 + 0.58 * i, 0.04 * i), (w + 0.02, 0.09, w + 0.02), INK, 0.5)
    s.on()


def gauge(s, x, y, r, col=CREAM, a=0.6):
    s.tube([(x, y, 0), (x, y, 0.07)], r * 1.15, INK, 16); s.disc((x, y, 0.071), r * 1.15, INK, sides=16, w=0.6); s.disc((x, y, 0.076), r, col, sides=16); s.line((x, y, 0.08), (x + math.cos(a) * r * .8, y + math.sin(a) * r * .8, 0.08), 1.2, '#c0301f')
    for q in range(5): t = -0.5 + q * 1.04; s.line((x + math.cos(t) * r * .75, y + math.sin(t) * r * .75, 0.08), (x + math.cos(t) * r * .93, y + math.sin(t) * r * .93, 0.08), 0.6)


def console(s, side, z, w=1.7, tone='#c8ced6', dice=None):
    at, out, up = on_wall(side, True, 0.62, z); s.wall(at, out, up)
    s.box((0, 0, 0.10), (w, 0.95, 0.22), tone, 0.9, skip='z'); s.box((-w * .24, 0.12, 0.215), (w * .42, 0.52, 0.03), '#1d2b3a', 0.7); s.box((-w * .24, 0.12, 0.232), (w * .36, 0.44, 0.01), rgb('#59d6b8', a=SHINES), 0.3)
    for i in range(3): y = 0.26 - i * .12; s.line((-w * .40, y, 0.24), (-w * .40 + w * dice.uniform(.12, .3), y, 0.24), 1.0, '#0f4a44')
    for i in range(4):
        for j in range(3): c = ('#e8412f', YELLOW, '#59d6b8', CREAM)[int(dice.integers(4))]; s.box((w * (.06 + .115 * i), 0.27 - j * .17, 0.23), (0.09, 0.09, 0.05), rgb(c, a=FLAT if j else 0.25), 0.5, skip='z')
    s.box((w * .22, -0.29, 0.23), (w * .42, 0.16, 0.03), INK, 0.4); s.on()


def locker(s, side, z, col, n=2):
    at, out, up = on_wall(side, True, 0.5, z); s.wall(at, out, up)
    for i in range(n): x = (i - (n - 1) / 2) * 0.72; s.box((x, 0, 0.12), (0.68, 1.6, 0.26), col, 0.9, skip='z'); [s.box((x, 0.6 - .09 * q, 0.255), (0.4, 0.03, 0.02), INK, 0) for q in range(4)]; s.box((x + 0.24, -0.02, 0.27), (0.05, 0.2, 0.05), CREAM, 0.6)
    s.on()


def picture(s, side, z, v, name, w, h, low=False, tilt=0, frame=True):
    at, out, up = on_wall(side, low, v, z); r = facing(out, up) @ np.array([[math.cos(math.radians(tilt)), -math.sin(math.radians(tilt)), 0], [math.sin(math.radians(tilt)), math.cos(math.radians(tilt)), 0], [0, 0, 1]]); s.on(at + V(out) * 0.03, r)
    if frame: s.box((0, 0, 0.0), (w + 0.05, h + 0.05, 0.03), INK, 0)
    s.sign(name, (0, 0, 0.02), w, h, (0, 0, 1), line=0.8); s.on()


def clock(s, at, out, up=(0, 1, 0), r=0.42):
    s.wall(at, out, up); s.tube([(0, 0, 0), (0, 0, 0.08)], r, INK, 24); s.disc((0, 0, 0.08), r, INK, sides=24, w=1.0); s.sign('clock', (0, 0, 0.086), r * 1.86, r * 1.86, (0, 0, 1)); s.on()


CLOCKS = [((0, 3.06, DoorZ - 0.27), (0, 0, -1)), ((0, 3.06, ShutterZ - 0.27), (0, 0, -1)), ((0, 2.75, BACK + 0.12), (0, 0, 1))]


def plant(s, at, size=1.0, seed=1):
    r = np.random.default_rng(seed); s.on(at, None, size); s.prism([(math.cos(a) * .16, math.sin(a) * .16) for a in np.arange(8) * math.pi / 4], 0, 0.3, ORANGE, 0.7, r=np.stack([V(1, 0, 0), V(0, 0, 1), V(0, 1, 0)], 1) @ np.diag([1, 1, 1.0]))
    for i in range(9):
        a = i * 2.4 + r.uniform(-.3, .3); l, up = r.uniform(.3, .5), r.uniform(.35, .8); w = V(math.cos(a), 0, math.sin(a)); side = V(-w[2], 0, w[0]) * .06; p0, p1, p2 = V(0, .3, 0), w * l * .55 + V(0, .3 + up * .75, 0), w * l + V(0, .3 + up * .55, 0); c = ('#3f8f5a', '#57a86a', '#2f7a52')[i % 3]
        for q in ((p0, p1 - side, p1 + side), (p1 - side, p2, p1 + side)): s.face(q, c); s.face([v - (0, .004, 0) for v in q[::-1]], c)  # a leaf has two sides
        s.line(p0, p1 - side, .5); s.line(p1 - side, p2, .7); s.line(p2, p1 + side, .7)
    s.on()


def cable(s, a, b, sag, col=INK, r=0.022, n=8):
    a, b = V(a), V(b); s.tube([a + (b - a) * i / n + V(0, -sag * math.sin(i / n * math.pi), 0) for i in range(n + 1)], r, col, 6)


def grate(s, z):
    """What the fire comes out of, right across."""
    s.box((0, 0.004, z), (5.9, 0.03, 1.12), INK, 0.8, skip='y'); hazard(s, (0, 0.022, z - .66), 5.9, .16, (0, 1, 0), (0, 0, 1), 26); hazard(s, (0, 0.022, z + .66), 5.9, .16, (0, 1, 0), (0, 0, 1), 26)
    for i in range(30): s.box((-2.85 + i * 5.7 / 29, 0.022, z), (0.07, 0.02, 1.0), '#7a4a3a', 0.35, skip='y')
    for q in SIDES: at, out, up = on_wall(q, True, 0.5, z); s.wall(at, out, up); s.box((0, 0, .1), (.9, 1.2, .2), '#5a3a3a', .9, skip='z'); s.sign('hot', (0, .1, .205), .66, .33, line=.6); s.on()


def gap(s):
    """Something went through here. What is left of the floor hangs out over nothing."""
    r = np.random.default_rng(6)
    for z, d in ((GapFrom, 1), (GapTo, -1)):
        x = -3.1
        while x < 3.0:
            w = r.uniform(.25, .7); lane = any(abs(x + w / 2 - q * LaneX) < 1.05 + w / 2 for q in SIDES); l = 0.02 if lane else r.uniform(.1, .55)
            s.box((x + w / 2, -0.05 - (0 if lane else r.uniform(0, .10)), z + d * (l / 2 - .03)), (w * .96, 0.07, l), mix('#476670', INK, r.uniform(0, .4)), 0.8, turn((1, 0, 0), 0 if lane else d * r.uniform(4, 26))); x += w
        s.box((0, -0.42, z - d * 0.1), (6.4, 0.55, 0.2), '#20323c', 0.9)
        for i in range(12): s.tube([(-2.9 + i * .53, -0.25 - (i % 3) * .16, z - d * .1), (-2.9 + i * .53, -0.25 - (i % 3) * .16, z + d * r.uniform(.15, .5))], r.uniform(.02, .06), (ORANGE, STEEL, YELLOW, TEAL_)[i % 4], 7, ends=True)
    hazard(s, (0, 0.006, GapFrom - .28), 1.6, .3, (0, 1, 0), (0, 0, 1), 7); s.sign('mind', (0, 0.012, GapFrom - .95), 1.5, .5, (0, 1, 0), (0, 0, 1), line=.7); hazard(s, (0, 0.006, GapTo + .28), 1.6, .3, (0, 1, 0), (0, 0, 1), 7)
    for x, sag in ((-2.9, 1.1), (-.3, 1.5), (.25, .9), (2.95, 1.3)): cable(s, (x, -.3, GapFrom), (x + .2, -.3, GapTo), sag, (INK, ORANGE, YELLOW, INK)[int(abs(x * 3)) % 4], .03)
    for q in SIDES:
        # Down there the hull goes on underneath, with a hole in it
        for z in (31.5, 34.4): s.tube([(q * 3.15, 0, z), (q * 2.6, -1.3, z), (q * 1.0, -2.0, z)], .07, NAVY, 8)
        s.box((q * 3.55, .85, 32.5), (.12, .16, 5.2), NAVY, .9)


TEAL_ = '#2f8f8a'


def stations(s):
    for q, team in zip(SIDES, (RED, BLUE)):
        i = int(q > 0)
        # The box with the lever: the lever itself moves, see things.py
        x = q * 3.12; s.box((x, .52, LeverZ), (.36, 1.04, .74), '#dfe3e6', 1.0, skip='y'); s.box((x - q * .19, .84, LeverZ), (.03, .34, .62), team, .8); s.box((x, 1.07, LeverZ), (.42, .07, .80), team, .8)
        s.sign('hold', (x - q * .186, .42, LeverZ), .6, .2, (-q, 0, 0), line=.6)
        conduit(s, q, [(q * 3.22, .25, LeverZ + .3), (q * 3.28, .25, 14.6), (q * 3.28, .25, DoorZ - .32)]); s.tube([(q * 3.28, .25, DoorZ - .32), (q * 3.05, .25, DoorZ - .30), (q * 2.96, .25, DoorZ - .30)], .045, team, 8)
        at, out, up = on_wall(q, False, .33, LeverZ); s.wall(at, out, up)
        s.on()
        # The plate's rim, and its cable to the bridge
        s.disc((q * LaneX, .014, PlateZ), .92, INK, (0, 1, 0), (0, 0, 1), 28, .9, .72); conduit(s, q, [(q * (LaneX + .9), .03, PlateZ), (q * 3.06, .03, PlateZ + .2), (q * 3.06, .03, GapFrom - .2), (q * LaneX, .03, GapFrom - .12)])
        s.sign('stand', (q * LaneX, .012, PlateZ - 1.35), 1.26, .42, (0, 1, 0), (0, 0, 1), line=.7)
        for k in range(3): y = PlateZ + 1.45 + k * .55; s.face([(q * LaneX - .3, .008, y - .15), (q * LaneX, .008, y + .15), (q * LaneX, .008, y), (q * LaneX - .3, .008, y - .30)], team); s.face([(q * LaneX, .008, y + .15), (q * LaneX + .3, .008, y - .15), (q * LaneX + .3, .008, y - .30), (q * LaneX, .008, y)], team)
        # Where to stand for the shutter
        s.sign('lift', (q * HoldX, .010, HoldZ - 1.0), 1.14, .38, (0, 1, 0), (0, 0, 1), line=.7)
        for z, w in ((DoorZ + .9, 'two'), (ShutterZ + .9, 'three'), (3.2, 'one')): s.sign(w, (q * LaneX, .010, z), .72, .86, (0, 1, 0), (0, 0, 1), mix(team, CREAM, .35))


def tank_rails(s):
    for z in (TankZ - .75, TankZ + .75): s.box((0, .018, z), (6.3, .03, .14), '#2c2440', .7, skip='y'); [s.box((x, .036, z), (.05, .01, .14), YELLOW, 0, skip='y') for x in np.arange(-3, 3.1, .5)]
    hazard(s, (0, .008, TankZ - 1.42), 5.9, .16, (0, 1, 0), (0, 0, 1), 26); hazard(s, (0, .008, TankZ + 1.42), 5.9, .16, (0, 1, 0), (0, 0, 1), 26)
    for q in SIDES: s.sign('tank', (0, .014, TankZ + q * 1.95), 1.3, .5, (0, 1, 0), (0, 0, 1), line=.6) if q < 0 else None


def furniture(s, dice):
    # The bunk room, and how long they've been here
    s.prism(HEX, BACK - .1, BACK, '#6e5688', 0, caps=(False, True)); [bunk(s, q) for q in SIDES]
    s.box((0, 1.0, BACK + .05), (2.4, 1.9, .06), '#8d6f9e', .8); clock(s, *CLOCKS[2]); s.sign('days', (-.62, 1.45, BACK + .09), .5, .25); s.sign('days', (0, 1.45, BACK + .09), .5, .25); s.sign('days', (.62, 1.45, BACK + .09), .5, .25); s.sign('days', (-.62, 1.12, BACK + .09), .5, .25); s.sign('days', (0.02, 1.13, BACK + .09), .5, .25); s.sign('days', (-.6, .8, BACK + .09), .5, .25)
    crates(s, (-1.15, 0, BACK + .5), '#8d93bd', 1, 12); plant(s, (1.2, 0, BACK + .5), 1.2, 3); s.box((0, .22, BACK + .42), (.8, .44, .5), '#8d93bd', .9)
    picture(s, 1, 1.4, .42, 'pinup', .84, 1.12, tilt=3); picture(s, 1, 2.75, .40, 'note', .34, .34, tilt=-9, frame=False); picture(s, 1, 5.1, .45, 'chart', 1.2, .9, tilt=-2); picture(s, -1, 1.6, .42, 'cat', .84, 1.12, tilt=-3); picture(s, 1, 8.5, .45, 'plan', 1.9, .95); picture(s, 1, 11.9, .42, 'again', 1.5, .5, tilt=1); picture(s, 1, 15.3, .45, 'out', 1.3, .65); picture(s, -1, 15.3, .45, 'logo', 1.2, .9)
    locker(s, 1, 5.1, '#c98a4a', 2); console(s, 1, 8.5, 1.8, dice=dice); locker(s, -1, 5.1, '#6f9aa8', 2); console(s, -1, 8.4, 1.7, dice=dice); locker(s, 1, 1.75, BLUE, 1); locker(s, -1, 1.75, RED, 1)
    crates(s, (3.0, 0, 15.3), '#c98a4a', 1, 8); plant(s, (-3.05, 0, 15.2), 1.1, 5)
    # Behind the first door: greenhouse and gauges
    for q in SIDES:
        at, out, up = on_wall(q, True, .60, 18.5); s.wall(at, out, up); s.box((0, -.32, .16), (1.7, .3, .36), '#c98a4a', .9, skip='z'); s.box((0, .52, .12), (1.7, .08, .3), rgb('#e8a8ff', a=0.2), .7); s.on()
        for i in range(4): plant(s, (q * 3.52, .5, 17.9 + i * .4), .62, 10 + i)
        LAMPS.append(('POINT', (q * 3.3, 1.45, 18.5), None, 7, '#d088ff', .1))
        at, out, up = on_wall(q, True, .6, 24.2); s.wall(at, out, up); s.box((0, 0, .06), (2.2, .8, .12), '#35686c', .9, skip='z'); [gauge(s, -.7 + i * .7, .05, .24, a=dice.uniform(-.3, 2.6)) for i in range(3)]; s.on()
        picture(s, q, 21.3, .45, 'plan' if q < 0 else 'cat', 1.5 if q < 0 else .8, .75 if q < 0 else 1.05, tilt=2 * q)
        # The engine room
        at, out, up = on_wall(q, True, .55, 37.4); s.wall(at, out, up); s.box((0, 0, .13), (1.9, 1.25, .26), '#5c4470', 1.0, skip='z'); [s.box((-.62 + i * .31, 0, .27), (.18, 1.0, .06), rgb('#ff6a3a', a=.22) if i % 2 else INK, .6) for i in range(5)]; s.on()
        at, out, up = on_wall(q, False, .42, 37.4); s.wall(at, out, up); [gauge(s, -.55 + i * .55, .2, .2, a=dice.uniform(-.3, 2.6)) for i in range(3)]; s.box((0, -.42, .05), (1.8, .3, .1), YELLOW, .8, skip='z'); s.on()
        for i in range(3): s.tube([(q * 3.3, .0, 43.2 + i * .42), (q * 3.3, 1.5, 43.2 + i * .42), (q * 3.75, 2.0, 43.2 + i * .42)], .13, ('#8b4a78', ORANGE, '#8b4a78')[i], 10)
        at, out, up = on_wall(q, False, .5, 40.2); s.wall(at, out, up); s.on()
        LAMPS.append(('POINT', (q * 2.9, 2.75, 40.4), None, 70, '#ff3f5e', .1)); s.tube([(q * 3.02, 2.9, 40.4), (q * 2.86, 2.72, 40.4)], .13, rgb('#ff5a6a', a=SHINES), 12, ends=True)
        # Home stretch
        locker(s, q, 48.0, (RED, BLUE)[q > 0], 3); console(s, q, 51.4, 1.9, '#f0d2a8', dice); crates(s, (q * 3.0, 0, 57.2), '#d8743c', 2, 9 * q); plant(s, (q * 3.05, 0, 59.4), 1.35, 20 + int(q)); picture(s, q, 47.7, .45, 'sun' if q < 0 else 'moon', .9, .9)
    picture(s, -1, 51.4, .45, 'pinup', .9, 1.2, tilt=-2); picture(s, -1, 57.4, .45, 'pod', 1.9, .63)
    for z0, z1 in ((13.8, 16.6), (19, 22.5), (36, 39.5), (43.3, 45.6)): cable(s, (dice.uniform(-1.5, 1.5), 3.72, z0), (dice.uniform(-1.8, 1.8), 3.72, z1), dice.uniform(.3, .65), INK, .03)


def still():
    LAMPS.clear(); s = Shape('Ship'); dice = np.random.default_rng(2)
    for k in range(5): zone(s, k, dice)
    rib(s, 0.0, NAVY, AMBER); rib(s, GapTo + .1, '#46385c', None)
    wall_with_doors(s, DoorZ, '#6a4c5e', '#a07a80', None); clock(s, *CLOCKS[0]); wall_with_doors(s, ShutterZ, '#4c3d63', '#6f5080', ORANGE, 2.35); clock(s, *CLOCKS[1])
    for d, n in ((-1, 'two'), (1, 'one')): s.sign(n, (0, 1.05, DoorZ + d * .25), .9, 1.08, (0, 0, d))
    for d, n in ((-1, 'three'), (1, 'two')): s.sign(n, (0, 1.05, ShutterZ + d * .25), .9, 1.08, (0, 0, d))
    for q in SIDES:
        for z in (DoorZ, ShutterZ):
            for d in (-1, 1): s.box((q * 1.75, 3.0, z + d * .24), (.5, .3, .05), INK, .6)
        hazard(s, (q * LaneX, .03, ShutterZ - .38), 2.1, .22, (0, 1, 0), (0, 0, 1), 9)
    end_wall(s); pod_inside(s); pipes(s); gap(s); stations(s); tank_rails(s); grate(s, FireZ0); grate(s, FireZ1); furniture(s, dice)
    for z, p in ((-2.3, .9), (1.7, 1.1), (8.5, 1.6), (15.3, 1.5)): lamp(s, z, power=p)
    for z, p in ((19.5, 1.3), (25.2, 1.25)): lamp(s, z, col='#e8ffb0', light='#d8f4a0', power=p)
    lamp(s, 28.9, 1.25, .8, col='#7c8f90', light='#d8f4a0', power=.08)
    lamp(s, 37.2, .5, 1.6, col='#ff9a9a', light='#ff6a80', power=.8); lamp(s, 43.9, col='#ffd070', light='#ffa060', power=1.4)
    for z in (47.9, 52.6, 57.4): lamp(s, z, power=1.1, col='#fff0a0', light='#ffd49a')
    # Moonlight through the windows, starlight from below, and what the pod's hatches let through
    LAMPS.append(('SUN', (-10, 10, 10), (.86, -.47, .12), 7.0, '#8fb4ff', .02)); LAMPS.append(('AREA', (0, -3.2, 32.5), (0, 1, 0), 520, '#5f7dff', (6, 4.6)))
    LAMPS.append(('AREA', (0, 1.3, EndZ - .5), (0, .05, -1), 170, '#ffb866', (4.4, 1.6))); LAMPS.append(('AREA', (0, 1.6, EndZ + 2.2), (0, 0, 1), 60, '#ffe0a0', (2, 2)))
    for q, z in ((1, 50.8), (1, 54.0), (1, 57.2)): LAMPS.append(('AREA', (q * 4.4, 3.2, z), (-.8, -.55, 0), 60, '#ff9a5e', (2.6, 1.6)))
    return s


if __name__ == '__main__': m = still(); print(len(m.p) // 3, 'triangles', len(m.ink), 'lines', len(LAMPS), 'lamps')
