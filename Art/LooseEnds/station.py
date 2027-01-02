"""The station's inside: racks along every wall, hatches, the cupola, lamps, and what the slots are set into. light.py exports it."""
from base import *

rand = np.random.default_rng(12)
W = 1.0333            # how wide a rack is: six to a module's wall
LONG = END - FAR
ALL = (GALLEY, LAB, CARGO)
SIGN = 0.30, 0.147    # of the label over a slot
PLATE = 0.44          # what a tool sits on
SIGN_AT = PLATE / 2 + SIGN[1] / 2 + 0.035

V = lambda *p: Vector(p)
AXIS = {r: Vector(w) for r, w in WAYS.items()}
AXIS[NODE] = V(0, 0, 0)
SIDES = [(V(0, 1, 0), 'ceiling'), (V(0, -1, 0), 'floor'), None, None]

# What the module's light comes from: (room, place, along, how long). light.py puts lamps there.
LAMPS = []
ALARMS = []


def sides(room):
    """Every wall of a module: which way it is from the axis, and which way is up on it."""
    way = AXIS[room]; flat = V(0, 1, 0).cross(way)
    return [('left', -flat, V(0, 1, 0)), ('right', flat, V(0, 1, 0)), ('ceiling', V(0, 1, 0), way), ('floor', V(0, -1, 0), way)]


# ---------------------------------------------------------------- racks. Each is built round its middle: W wide, up to 2.5 high

def base_panel(m, col, high=2.44, deep=0.05):
    m.box((0, 0, -deep / 2 - 0.012), (W - 0.02, high, deep), 'Paint', col, 0.012)


def pads(m, tone, rows=(0.84, 0.76, 0.84), stitch=True):
    """Padded cloth, held on with velcro."""
    y = -sum(rows) / 2
    m.box((0, 0, -0.06), (W, 2.5, 0.03), 'Paint', MID)
    for h in rows:
        m.box((0, y + h / 2, -0.028), (W - 0.03, h - 0.03, 0.056), 'Pad', shade(tone, rand.uniform(0.95, 1.03)), 0.026, 3)
        for s in (-1, 1): m.box((s * (W / 2 - 0.075), y + h / 2, 0.002), (0.055, h - 0.14, 0.006), 'Pad', '#8d99a6', 0.002, 1)
        y += h


def lockers(m, tone, color, cols=2, rows=5):
    base_panel(m, shade(tone, 0.8))
    w, h = (W - 0.06) / cols, 2.40 / rows
    for i in range(cols):
        for j in range(rows):
            x, y = (i - (cols - 1) / 2) * w, (j - (rows - 1) / 2) * h
            m.box((x, y, -0.002), (w - 0.022, h - 0.022, 0.024), 'Paint', shade(tone, rand.uniform(0.94, 1.04)), 0.008)
            m.box((x, y + h * 0.27, 0.014), (w * 0.34, 0.016, 0.018), 'Steel', PALE, 0.005)
            for s in (-1, 1): m.cyl((x + s * (w / 2 - 0.035), y - h * 0.36, 0.012), 0.010, 0.006, 'Steel', GREY, seg=10)
            if rand.random() < 0.45: m.box((x + rand.uniform(-0.08, 0.08), y - h * 0.08, 0.0115), (0.16, 0.055, 0.002), 'Paint', color if rand.random() < 0.5 else '#f3f1ea', 0)


def vent(m, x, y, w, h, n):
    m.box((x, y, -0.004), (w, h, 0.02), 'Paint', DARK, 0.004)
    for i in range(n): m.box((x, y + (i + 0.5 - n / 2) * h / n, 0.010), (w * 0.9, h / n * 0.4, 0.014), 'Steel', GREY, 0.003, 1, rot=(28, 0, 0))


def knobs(m, x, y, n, step=0.075, col=INK):
    for i in range(n):
        p = (x + (i - (n - 1) / 2) * step, y)
        m.cyl((*p, 0.016), 0.021, 0.022, 'Paint', col, r2=0.017, seg=16, bevel=0.003)
        a = rand.uniform(-2, 2); m.box((p[0] + 0.006 * math.sin(a), p[1] + 0.006 * math.cos(a), 0.028), (0.004, 0.018, 0.003), 'Paint', '#f4f4f4', 0, rot=(0, 0, -math.degrees(a)))


def lights(m, x, y, n, step=0.032):
    for i in range(n): m.box((x + (i - (n - 1) / 2) * step, y, 0.004), (0.014, 0.014, 0.008), 'Glow', ('#4dff9a', '#ffc23d', '#4dc8ff', '#4dff9a')[rand.integers(4)], 0.002, 1, alpha=1.0)


def gear(m, tone, color, screens):
    """An experiment: screens, knobs, sockets and vents."""
    base_panel(m, DARK)
    y = 1.19
    for kind in ['screen', 'knobs', 'vent', 'screen', 'drawer', 'ports', 'vent']:
        h = dict(screen=0.52, knobs=0.20, vent=0.22, drawer=0.36, ports=0.26)[kind]
        if y - h < -1.22: break
        c = y - h / 2; y -= h
        m.box((0, c, 0.0), (W - 0.09, h - 0.018, 0.016), 'Paint', shade(tone, rand.uniform(0.75, 0.95)) if kind != 'screen' else '#2b3036', 0.005)
        if kind == 'screen':
            m.box((-0.13, c, 0.012), (0.60, 0.46, 0.014), 'Paint', INK, 0.006); m.print(screens.pop() if screens else 'cam', (-0.13, c), 0.555, 0.428, 0.0195)
            knobs(m, 0.33, c + 0.15, 2, 0.09); lights(m, 0.33, c + 0.07, 4)
            for k in range(6): m.box((0.27 + 0.06 * (k % 3), c - 0.05 - 0.07 * (k // 3), 0.014), (0.042, 0.048, 0.012), 'Paint', (PALE, color, PALE, PALE, '#e8c547', PALE)[k], 0.004)
        elif kind == 'knobs': knobs(m, -0.2, c, 5); lights(m, 0.22, c, 7)
        elif kind == 'vent': vent(m, 0, c, 0.78, 0.17, 6)
        elif kind == 'drawer': m.box((0, c + 0.02, 0.03), (0.42, 0.02, 0.026), 'Steel', PALE, 0.007); m.box((-0.33, c - 0.09, 0.009), (0.16, 0.06, 0.002), 'Paint', '#f3f1ea', 0)
        else:
            for k in range(5):
                m.cyl((-0.34 + 0.17 * k, c, 0.014), 0.042, 0.016, 'Steel', GREY, seg=18, bevel=0.004); m.cyl((-0.34 + 0.17 * k, c, 0.021), 0.026, 0.006, 'Paint', INK, seg=14)


def cold(m, tone, color):
    """Four round doors with something cold behind them."""
    base_panel(m, shade(tone, 0.9))
    for i in range(4):
        x, y = (i % 2 - 0.5) * 0.48, (i // 2 - 0.5) * 0.62 + 0.25
        m.cyl((x, y, 0.005), 0.205, 0.03, 'Paint', shade(tone, 1.0), seg=36, bevel=0.010); m.ring((x, y, 0.02), 0.175, 0.010, 'Steel', GREY, seg=36, sides=8)
        m.box((x, y, 0.028), (0.20, 0.034, 0.022), 'Paint', color, 0.009); m.cyl((x, y, 0.028), 0.042, 0.022, 'Steel', PALE, seg=20, bevel=0.004)
    m.box((0, -0.72, 0.002), (W - 0.10, 0.62, 0.02), 'Paint', DARK, 0.006); m.print('heat', (-0.17, -0.72), 0.5, 0.385, 0.0125); knobs(m, 0.30, -0.60, 2); lights(m, 0.30, -0.72, 4); knobs(m, 0.30, -0.84, 2)


def netting(m, tone, color):
    """A deep rack with bags behind a net."""
    d = 0.42
    m.box((0, 0, -d), (W, 2.5, 0.02), 'Paint', DARK)
    for s in (-1, 1): m.box((s * (W / 2 - 0.022), 0, -d / 2), (0.044, 2.5, d), 'Steel', GREY, 0.006); m.box((0, s * 1.228, -d / 2), (W, 0.044, d), 'Steel', GREY, 0.006)
    y = -1.19
    while y < 1.0:
        h = rand.uniform(0.34, 0.5); h = min(h, 1.19 - y)
        if rand.random() < 0.5: spans = [(0, 0.86)]
        else: k = rand.uniform(0.36, 0.5); spans = [(-0.43 + k / 2, k - 0.02), (-0.43 + k + (0.86 - k) / 2, 0.86 - k - 0.02)]
        for x, w in spans:
            c = ('#f0ede4', '#f0ede4', '#e6dfcd', '#cfd6d2', shade(color, 0.9))[rand.integers(5)]
            m.box((x, y + h / 2, -d / 2 - 0.03), (w, h - 0.02, d - 0.10), 'Pad', c, 0.045, 3)
            m.box((x, y + h / 2, -0.045), (0.035, h - 0.05, 0.012), 'Pad', INK, 0.004, 1)
            if w > 0.5: m.box((x + w * 0.25, y + h * 0.62, -0.040), (0.15, 0.08, 0.006), 'Paint', '#f7f5ee', 0)
        y += h
    n = 7
    for i in range(1, n): m.box((-W / 2 + 0.03 + (W - 0.06) * i / n, 0, -0.014), (0.010, 2.42, 0.005), 'Pad', '#d9b13a', 0)
    for i in range(1, 15): m.box((0, -1.2 + 2.4 * i / 15, -0.010), (W - 0.06, 0.010, 0.005), 'Pad', '#d9b13a', 0)


def bunk(m, tone, color):
    """Where somebody sleeps: a sleeping bag on the wall, a lamp and a photo."""
    d = 0.34
    m.box((0, 0, -d), (W - 0.02, 2.44, 0.02), 'Pad', shade(tone, 0.92))
    for s in (-1, 1): m.box((s * (W / 2 - 0.03), 0, -d / 2), (0.06, 2.5, d), 'Paint', tone, 0.012); m.box((0, s * 1.22, -d / 2), (W, 0.06, d), 'Paint', tone, 0.012)
    m.box((0.02, -0.18, -d + 0.10), (0.62, 1.75, 0.16), 'Pad', color, 0.075, 4); m.box((0.02, 0.77, -d + 0.09), (0.50, 0.26, 0.12), 'Pad', '#f3f1ea', 0.05, 4)
    m.box((0.02, -0.18, -d + 0.183), (0.018, 1.6, 0.006), 'Steel', PALE, 0)
    for y in (-0.6, 0.15): m.box((0.02, y, -d + 0.185), (0.66, 0.045, 0.010), 'Pad', INK, 0.004, 1)
    m.box((-0.38, 0.86, -d + 0.05), (0.09, 0.16, 0.07), 'Glow', '#ffd9a0', 0.014, alpha=1.0)
    m.print('photo', (-0.38, 0.45), 0.13, 0.163, -d + 0.013, 6); m.print('notes', (0.36, 1.03), 0.18, 0.18, -d + 0.013, -4)


def porthole(m, tone, color):
    """A round window, with nothing behind it but the sky."""
    pads(m, tone, (0.62, 0.62))
    m.box((0, 0.62 + 0.313, -0.03), (W - 0.02, 0.626, 0.06), 'Paint', tone, 0.012); m.box((0, -0.62 - 0.313, -0.03), (W - 0.02, 0.626, 0.06), 'Paint', tone, 0.012)


# ---------------------------------------------------------------- what the jobs are done to

def mount(m, slot):
    """What a tool sits on, with room for its label over it. The label itself, its light and the straps are the game's."""
    kind, room, pos, out, up = slot
    m.on(V(*pos), up, out)
    m.box((0, 0.09, -0.010), (0.60, 0.78, 0.028), 'Paint', '#dfe2e2', 0.012, 3)
    m.box((0, 0, 0.004), (PLATE, PLATE, 0.012), 'Pad', '#5b6670', 0.012, 2)
    for s in (-1, 1):
        m.box((s * 0.262, 0, 0.012), (0.030, 0.13, 0.024), 'Paint', INK, 0.008)  # where the straps come out
        m.box((s * 0.262, 0.115, 0.012), (0.030, 0.07, 0.024), 'Paint', INK, 0.008); m.box((s * 0.262, -0.115, 0.012), (0.030, 0.07, 0.024), 'Paint', INK, 0.008)
        for y in (-0.27, 0.45): m.cyl((s * 0.27, y, 0.006), 0.011, 0.006, 'Steel', GREY, seg=10)
    m.box((0, SIGN_AT, 0.007), (SIGN[0] + 0.03, SIGN[1] + 0.03, 0.014), 'Paint', INK, 0.005)


def sockets(m, slots, roots, up, out, width=2.36):
    """A board with four ports, and where its three cables come from."""
    mid = sum((V(*s[2]) for s in slots), V(0, 0, 0)) / 4
    m.on(mid, up, out)
    m.box((0, 0.06, -0.006), (width, 0.66, 0.03), 'Paint', '#3a4148', 0.014, 3)
    m.box((0, 0.375, 0.002), (width - 0.06, 0.05, 0.020), 'Paint', labels.YELLOW, 0.006)
    for s in slots:
        m.on(V(*s[2]), up, out)
        m.box((0, 0, 0.012), (0.24, 0.24, 0.018), 'Paint', '#58616a', 0.02, 3)
        m.ring((0, 0, 0.022), 0.088, 0.014, 'Steel', PALE, seg=32); m.cyl((0, 0, 0.016), 0.084, 0.010, 'Paint', INK, seg=32)
        for a in range(6): m.cyl((0.045 * math.cos(a * math.pi / 3), 0.045 * math.sin(a * math.pi / 3), 0.022), 0.011, 0.006, 'Steel', GOLD, seg=10)
        m.box((0, 0.232, 0.012), (0.27, 0.142, 0.014), 'Paint', INK, 0.005)
    c = sum((V(*r) for r in roots), V(0, 0, 0)) / 3
    m.on(c, up, out)
    m.box((0, 0, -0.004), (1.5, 0.34, 0.03), 'Paint', '#3a4148', 0.014, 3); m.box((0, -0.150, 0.004), (1.44, 0.028, 0.020), 'Paint', labels.YELLOW, 0.006)
    for r in roots:
        m.on(V(*r), up, out)
        m.cyl((0, 0, 0.02), 0.075, 0.04, 'Steel', PALE, r2=0.055, seg=28, bevel=0.006); m.cyl((0, 0, 0.045), 0.040, 0.03, 'Paint', INK, seg=20, bevel=0.004)


def bay(m, slot):
    """A hole in the wall that a bag just fits, with its label over it."""
    kind, room, pos, out, up = slot
    p = V(*pos); p = p + V(*out) * (abs(pos[2]) - HALF)  # its mouth is flush with the wall
    m.on(p, up, out)
    w, h, d = 0.78, 0.68, 0.36
    m.box((0, 0, -d), (w + 0.1, h + 0.1, 0.02), 'Paint', DARK)
    for s in (-1, 1): m.box((s * (w / 2 + 0.03), 0, -d / 2), (0.06, h + 0.12, d), 'Paint', PALE, 0.012); m.box((0, s * (h / 2 + 0.03), -d / 2), (w + 0.12, 0.06, d), 'Paint', PALE, 0.012)
    for s in (-1, 1):
        for q in (-1, 1): m.box((s * (w / 2 + 0.03), q * 0.14, 0.008), (0.045, 0.10, 0.020), 'Paint', INK, 0.007)
    for s in (-1, 1): m.box((0, s * (h / 2 + 0.155), -0.010), (W * 1.62, 0.19, 0.03), 'Paint', WHITE, 0.01)
    m.box((0, h / 2 + 0.165, 0.008), (0.36, 0.185, 0.012), 'Paint', INK, 0.005)
    m.print('stripes', (-0.52, h / 2 + 0.165), 0.40, 0.09, 0.0065); m.print('stripes', (0.52, h / 2 + 0.165), 0.40, 0.09, 0.0065)


# ---------------------------------------------------------------- the modules

def hatch(m, at_, out, up, name=None, color=PALE, half=HATCH, width=2 * HALF, high=2 * HALF, sign_up=True):
    """The wall round an opening, seen from the side that `out` points to."""
    m.on(V(*at_), up, out); half += 0.012  # clear of the tunnel's walls
    side, top = (width / 2 - half) / 2 + half, (high / 2 - half) / 2 + half
    for s in (-1, 1):
        m.box((s * side, 0, -0.03), (width / 2 - half, high, 0.06), 'Paint', WHITE, 0.006)
        m.box((0, s * top, -0.03), (2 * half, high / 2 - half, 0.06), 'Paint', WHITE, 0.006)
        m.box((s * side, 0, 0.006), (width / 2 - half - 0.16, high - 0.7, 0.03), 'Pad', '#d9dcdc', 0.014, 2)
    # Its rim
    r = 0.16
    pts = []
    for cx, cy, a0 in ((half - r, half - r, 0), (-half + r, half - r, 90), (-half + r, -half + r, 180), (half - r, -half + r, 270)):
        pts += [(cx + (r + 0.035) * math.cos(math.radians(a0 + a)), cy + (r + 0.035) * math.sin(math.radians(a0 + a))) for a in (0, 30, 60, 90)]
    ring = [Vector((x, y, 0.012)) for x, y in pts]
    m.tube(ring + [ring[0], ring[1]], 0.045, 'Paint', color, seg=10, caps=False)
    if name:
        m.print(name, (0, half + 0.30), 0.60, 0.206, 0.012); m.box((0, half + 0.30, 0.003), (0.64, 0.246, 0.014), 'Paint', INK, 0.006)
        for s in (-1, 1):
            m.cyl((s * 0.56, half + 0.30, 0.012), 0.062, 0.03, 'Paint', INK, seg=24, bevel=0.005); m.ball((s * 0.56, half + 0.30, 0.025), (0.047, 0.047, 0.036), 'Glow', '#ff9a2e', alpha=0.5)
            ALARMS.append(V(*at_) + V(*up) * (half + 0.30) + V(*out) * 0.12)
    for s in (-1, 1): m.rail((s * (half + 0.14), -0.42), (s * (half + 0.14), 0.42))


def tunnel(m, way):
    """The short way between two rooms."""
    way = V(*way); up = V(0, 1, 0); mid = way * ((NEAR + FAR) / 2)
    flat = up.cross(way)
    for n, u in ((flat, up), (-flat, up), (up, way), (-up, way)):
        m.on(mid + n * HATCH, u, -n)
        if abs(u.dot(way)) > 0.5: m.box((0, 0, -0.03), (2 * HATCH + 0.12, FAR - NEAR + 0.02, 0.06), 'Paint', '#b9bfc3', 0.004)
        else: m.box((0, 0, -0.03), (FAR - NEAR + 0.02, 2 * HATCH + 0.12, 0.06), 'Paint', '#b9bfc3', 0.004)


def corner_lamps(m, room, tint):
    way = AXIS[room]; flat = V(0, 1, 0).cross(way)
    for s in (-1, 1):
        for k in range(3):
            p = way * (FAR + LONG * (k + 0.5) / 3) + (V(0, 1, 0) + flat * s) * (HALF - 0.055)
            out = (-V(0, 1, 0) - flat * s).normalized()
            m.on(p, way, out)
            m.box((0, 0, -0.03), (0.30, 1.72, 0.10), 'Paint', GREY, 0.02); m.box((0, 0, 0.026), (0.17, 1.52, 0.02), 'Glow', tint, 0.008, alpha=0.0)
            for q in (-1, 1): m.box((0, q * 0.80, 0.030), (0.20, 0.05, 0.03), 'Paint', DARK, 0.008)
            LAMPS.append((room, p + out * 0.06, way, out))
        # below: a pipe, and what goes with it
        p = way * (FAR + LONG / 2) + (-V(0, 1, 0) + flat * s) * (HALF - 0.05)
        m.on(p, way, (V(0, 1, 0) - flat * s).normalized())
        m.box((0, 0, -0.05), (0.26, LONG, 0.08), 'Paint', shade(COLORS[room], 0.8), 0.015)
        for x, r, c in ((-0.05, 0.026, PALE), (0.02, 0.018, GOLD), (0.066, 0.014, INK)): m.tube([(x, -LONG / 2, 0.012), (x, LONG / 2, 0.012)], r, 'Steel' if c != INK else 'Paint', c, seg=8, caps=False)


def module(m, room, tones, racks, tint):
    way, color = AXIS[room], COLORS[room]
    mine = [s for s in SLOTS if s[1] == room and s[0] != 'Plug']
    screens = ['cam', 'power', 'air', 'orbit', 'heat', 'list', 'orbit', 'air', 'cam', 'power']
    for side, n, up in sides(room):
        for i in range(6):
            along = FAR + W * (i + 0.5); c = way * along + n * HALF
            here = [s for s in mine if V(*s[3]).dot(-n) > 0.9 and abs(V(*s[2]).dot(way) - along) < W / 2]
            m.on(c, V(0, 1, 0) if side in ('left', 'right') else way.cross(n), -n)  # racks stand across the module, from corner to corner
            tone = tones[side]
            if any(s[0] == 'Bag' for s in mine) and side in ('left', 'right'): continue
            what = racks[side][i]
            if here and what not in ('pads',): what = 'pads'
            if what == 'pads': pads(m, tone)
            elif what == 'lockers': lockers(m, tone, color)
            elif what == 'gear': gear(m, tone, color, screens)
            elif what == 'cold': cold(m, tone, color)
            elif what == 'net': netting(m, tone, color)
            elif what == 'bunk': bunk(m, tone, color)
            elif what in labels.PLACES or what in ('strap', 'cat', 'patch', 'notes'):
                pads(m, tone); w, h = (0.60, 0.885) if what in ('strap', 'cat') else (0.62, 0.62)
                m.print(what, (0, 0.05), w, h, 0.010); m.box((0, 0.05, 0.003), (w + 0.02, h + 0.02, 0.010), 'Paint', '#f7f5ee', 0.003)
        # Rails near the corners, in pieces
        m.on(way * (FAR + LONG / 2) + n * HALF, up if side in ('ceiling', 'floor') else V(0, 1, 0), -n)
        tall = side in ('ceiling', 'floor')
        for k in range(4):
            a, c = -LONG / 2 + LONG * (k + 0.16) / 4, -LONG / 2 + LONG * (k + 0.84) / 4
            for s in (-1, 1): m.rail((s * 1.17, a) if tall else (a, s * 1.17), (s * 1.17, c) if tall else (c, s * 1.17))
    corner_lamps(m, room, tint)
    # The wall it was come in through, seen from inside
    hatch(m, way * FAR, way, (0, 1, 0), None, color)
    for s in mine:
        if s[0] == 'Item': mount(m, s)


def cap(m, room, kind):
    """What's at the far end."""
    way = AXIS[room]
    m.on(way * END, (0, 1, 0), -way)
    m.box((0, 0, -0.03), (2 * HALF, 2 * HALF, 0.06), 'Paint', WHITE)
    if kind == 'hatch':
        m.box((0, 0, 0.004), (2.2, 2.2, 0.02), 'Pad', '#d9dcdc', 0.01); m.cyl((0, 0, 0.015), 0.92, 0.05, 'Paint', PALE, seg=64, bevel=0.012); m.ring((0, 0, 0.04), 0.88, 0.035, 'Paint', COLORS[room], seg=64)
        m.cyl((0, 0, 0.040), 0.80, 0.03, 'Paint', WHITE, seg=64, bevel=0.01); m.cyl((0, 0.32, 0.058), 0.17, 0.02, 'Steel', GREY, seg=36, bevel=0.005); m.cyl((0, 0.32, 0.066), 0.13, 0.012, 'Paint', '#0c1420', seg=36)
        for a in range(8): q = a * math.pi / 4 + 0.39; m.box((0.86 * math.cos(q), 0.86 * math.sin(q), 0.055), (0.13, 0.09, 0.05), 'Steel', GREY, 0.012, rot=(0, 0, math.degrees(q)))
        m.box((0, -0.22, 0.075), (0.62, 0.05, 0.035), 'Paint', labels.YELLOW, 0.012)
        for s in (-1, 1): m.box((s * 0.29, -0.22, 0.058), (0.05, 0.05, 0.05), 'Paint', labels.YELLOW, 0.01)
        m.print('warn', (0, -0.50), 0.62, 0.108, 0.057)


def node(m):
    for r in (GALLEY, LAB, CARGO, CUPOLA):
        way = AXIS[r]
        hatch(m, way * NEAR, -way, (0, 1, 0), 'WINDOW' if r == CUPOLA else r.upper(), COLORS[r] if r != CUPOLA else PALE, width=2 * NEAR)
        tunnel(m, way)
    for s in (-1, 1):  # ceiling and floor
        n = V(0, s, 0); m.on(n * HALF, (0, 0, 1), -n)
        m.box((0, 0, -0.03), (2 * NEAR, 2 * NEAR, 0.06), 'Paint', WHITE if s > 0 else '#c9cdd0')
        for x in (-1, 1):
            for y in (-1, 1): m.box((x * 0.80, y * 0.80, 0.0), (1.5, 1.5, 0.03), 'Pad', '#e8e6df' if s > 0 else '#aeb6bb', 0.02, 3)
            m.rail((x * 1.42, -0.9), (x * 1.42, 0.9))
        if s < 0: m.print('patch', (0, 0), 1.2, 1.2, 0.024); m.cyl((0, 0, 0.012), 0.66, 0.02, 'Paint', PALE, seg=48, bevel=0.005)
    ports = [s for s in SLOTS if s[0] == 'Plug' and s[1] == NODE]
    sockets(m, ports, ROOTS[:3], (0, 0, 1), (0, -1, 0))
    for x in (-1, 1):  # lamps in the corners, standing
        for z in (-1, 1):
            out = V(-x, 0, -z).normalized(); p = V(x, 0, z) * (NEAR - 0.07)
            m.on(p, (0, 1, 0), out)
            m.box((0, 0, -0.05), (0.34, 2 * HALF, 0.12), 'Paint', PALE, 0.02); m.box((0, 0.55, 0.018), (0.15, 1.2, 0.02), 'Glow', '#fff3df', 0.008, alpha=0.0)
            LAMPS.append((NODE, p + out * 0.06 + V(0, 0.55, 0), V(0, 1, 0), out))


def cupola(m):
    """Seven windows on the Earth."""
    way = AXIS[CUPOLA]
    for n, u in ((V(0, 1, 0), way), (V(0, -1, 0), way), (V(0, 0, 1), V(0, 1, 0)), (V(0, 0, -1), V(0, 1, 0))):
        m.on(way * ((FAR + BAY_END) / 2) + n * BAY, u, -n)
        long = BAY_END - FAR; size = (2 * BAY, long) if abs(n.y) > 0.5 else (long, 2 * BAY)
        m.box((0, 0, -0.03), (*size, 0.06), 'Paint', '#7d868d')
        m.box((0, 0, 0.002), (size[0] - 0.18, size[1] - 0.18, 0.02), 'Pad', '#59636b', 0.014, 3)
        if abs(n.y) > 0.5: m.rail((-0.5, 0.42), (0.5, 0.42), col=labels.YELLOW)
        else: m.rail((0, -0.55), (0, 0.55), col=labels.YELLOW)
    m.on(way * FAR, (0, 1, 0), way)
    t = (BAY - HATCH) / 2 + HATCH
    for s in (-1, 1): m.box((s * t, 0, -0.02), (BAY - HATCH, 2 * BAY, 0.05), 'Paint', PALE, 0.006); m.box((0, s * t, -0.02), (2 * HATCH, BAY - HATCH, 0.05), 'Paint', PALE, 0.006)
    # Out of the square, into a six-sided dome. In the wall's terms z is into the room: the windows lie behind it
    m.on(way * BAY_END, (0, 1, 0), -way)
    big = [(1.02 * math.cos(math.radians(a)), 1.02 * math.sin(math.radians(a)), 0.0) for a in range(30, 390, 60)]
    small = [(0.56 * math.cos(math.radians(a)), 0.56 * math.sin(math.radians(a)), -0.62) for a in range(30, 390, 60)]
    # the square's rest
    rim = [(BAY * x, BAY * y) for x, y in ((1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1), (0, -1), (1, -1))]
    bm = bmesh.new()
    outer = [bm.verts.new((x, y, 0)) for x, y in rim]; inner = [bm.verts.new(p) for p in big]
    def tri(a, c, d):
        f = bm.faces.new((a, c, d)); f.normal_update()
        if f.normal.z < 0: f.normal_flip()
    hexed = [math.radians(a) for a in range(30, 390, 60)]; eight = [math.atan2(y, x) % (2 * math.pi) for x, y in rim]
    i = j = 0; order = sorted([(a, 'h', k) for k, a in enumerate(hexed)] + [(a, 'o', k) for k, a in enumerate(eight)])
    lasth, lasto = inner[5], outer[7]
    for a, w, k in order:
        if w == 'h': tri(lasth, lasto, inner[k]); lasth = inner[k]
        else: tri(lasth, lasto, outer[k]); lasto = outer[k]
    m.add(bm, 'Paint', '#8b949b', smooth=1)
    for k in range(6):
        a, c, d, e = (Vector(p) for p in (big[k], big[(k + 1) % 6], small[(k + 1) % 6], small[k]))
        m.tube([a, e], 0.050, 'Paint', '#9aa3a9', seg=8, caps=False); m.tube([a, c], 0.055, 'Paint', '#9aa3a9', seg=8); m.tube([e, d], 0.050, 'Paint', '#9aa3a9', seg=8)
        mid = (a + c + d + e) / 4; q = [mid + (p - mid) * 0.985 for p in (a, c, d, e)]
        m.quad(q, 'Glass', '#ffffff', part='Out')
        # Shutters, open
        n = (c - a).cross(e - a).normalized(); n = n if n.z < 0 else -n
        up = (a + c) / 2; w = (c - a).length * 0.8
        x, y = (c - a).normalized(), (mid - up).normalized(); z = Vector((up.x, up.y, 0)).normalized()
        M = Matrix((( x.x, 0, z.x, up.x), (x.y, 0, z.y, up.y), (0, 1, 0, -0.10), (0, 0, 0, 1)))
        m.add(slab_box(w, 0.05, 0.62), 'Steel', GREY, M @ move(0, -0.03, 0.42), smooth=30)
    m.quad([Vector(p) for p in small[:4]], 'Glass', '#ffffff', part='Out'); m.quad([Vector(small[k]) for k in (3, 4, 5, 0)], 'Glass', '#ffffff', part='Out')
    m.on(way * BAY_END, (0, 1, 0), -way)
    m.box((0.0, -0.98, 0.03), (0.9, 0.16, 0.10), 'Paint', DARK, 0.02); knobs(m, -0.2, -0.95, 3)
    ALARMS.append(way * 2.6 + V(0, 0.9, 0))


def slab_box(x, y, z):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=(x, y, z), verts=bm.verts)
    bmesh.ops.bevel(bm, geom=bm.edges[:], offset=0.015, segments=2, affect='EDGES', profile=0.5)
    return bm


def shell(m):
    """What's behind the racks: darkness, and not the stars, wherever two of them don't quite meet. Only to be seen from inside."""
    m.part = 'Out'

    def sheet(x0, y0, x1, y1): m.quad([(x0, y0, 0), (x1, y0, 0), (x1, y1, 0), (x0, y1, 0)], 'Paint', '#050607')

    def frame(p, out, w, h):  # with a hole for the hatch
        m.on(p, (0, 1, 0), out); q = HATCH + 0.062
        sheet(-w, -h, -q, h); sheet(q, -h, w, h); sheet(-q, q, q, h); sheet(-q, -h, q, -q)
    y, deep, wide = V(0, 1, 0), HALF + 0.46, NEAR + 0.08
    for s in (-1, 1): m.on(V(0, s * (HALF + 0.07), 0), (0, 0, 1), (0, -s, 0)); sheet(-wide, -wide, wide, wide)
    for r in (*ALL, CUPOLA):
        way = AXIS[r]; flat = y.cross(way)
        frame(way * wide, -way, wide, HALF + 0.07)
        off, start, end = (BAY + 0.07, FAR - 0.07, BAY_END) if r == CUPOLA else (deep, FAR - 0.07, END + 0.07)
        for n in (y, -y, flat, -flat): m.on(way * ((end + start) / 2) + n * off, way, -n); sheet(-off, (start - end) / 2, off, (end - start) / 2)
        frame(way * start, way, off, off)
        if r != CUPOLA: m.on(way * end, (0, 1, 0), -way); sheet(-off, -off, off, off)
    m.part = 'Body'


def outside(m):
    """What can be seen of the station from its own windows: a truss and its solar panels."""
    m.part = 'Out'
    m.place = Matrix.Identity(4)
    def box(p, s, mat, col, **k): c = b(p); m.box(c, (s[0], s[2], s[1]), mat, col, **k)
    for z in (-9.5, 9.5):
        box((-9.5, 5.2, z), (0.5, 0.5, 9.0), 'Steel', PALE, bevel=0.04)
        for dz in (-4.2, 4.2):
            for dy in (-1, 1):
                for i in range(6):
                    box((-9.5, 5.2 + dy * (1.6 + 1.62 * i), z + dz), (0.05, 1.55, 3.4), 'Paint', '#b5792c' if (i % 2) else '#a86f28')
                    box((-9.46, 5.2 + dy * (1.6 + 1.62 * i), z + dz), (0.03, 1.35, 3.1), 'Paint', '#2c2f55')
                box((-9.5, 5.2 + dy * 5.7, z + dz), (0.10, 9.8, 0.10), 'Steel', GREY)
    m.part = 'Body'


GALLEY_TONES = dict(left='#eadfc9', right='#eadfc9', ceiling='#f1ece0', floor='#c9ad86')
LAB_TONES = dict(left='#e3e9e6', right='#e3e9e6', ceiling='#eff2f0', floor='#9fb3a8')
CARGO_TONES = dict(left='#d8d5df', right='#d8d5df', ceiling='#e9e7ec', floor='#a59db4')


def keepsakes(m):
    """What the crew has stuck to the walls, to be found nowhere on the lists. From the Model-Storage repository."""
    def stick(name, room, along, side, x, y, size=1.0, turned=0, lie=True, off=0.01):
        way = AXIS[room]
        n, up = next((n, up) for s, n, up in sides(room) if s == side)
        k = fetch(name)
        pts = [Vector(v) for q in k.bins.values() for v in q['v']]
        lo = Vector([min(p[i] for p in pts) for i in range(3)]); hi = Vector([max(p[i] for p in pts) for i in range(3)])
        # lying: its top faces the room; otherwise its front does
        stand_ = turn(0, 0, turned) if lie else turn(0, 0, turned) @ turn(-90, 0, 0)
        mid = Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z)) if lie else Vector(((lo.x + hi.x) / 2, hi.y, (lo.z + hi.z) / 2))
        m.on(way * along + n * HALF, up, -n)
        m.merge(k, move(x, y, off) @ stand_ @ scale(size) @ move(*-mid))
    stick('interior/decor_guitar_acoustic', GALLEY, 7.72, 'left', 0, 0.05, 1.0, 12, False)
    stick('animals/bird_rubber_duck', GALLEY, 2.55, 'right', 0.25, -0.75, 0.9, 20, False)
    stick('interior/device_camera', LAB, 3.55, 'left', 0.30, 0.86, 1.0, -8, False)
    stick('interior/device_headphones', LAB, 5.70, 'left', 0.2, 0.78, 1.0, 25, True)
    stick('interior/device_tablet', LAB, 6.65, 'right', 0.0, 0.70, 1.1, 6, True)
    stick('interior/decor_fire_extinguisher', CARGO, 7.85, 'ceiling', 0.7, 0.05, 1.0, 90, False)
    stick('interior/decor_fire_extinguisher', LAB, 7.75, 'left', -0.3, 0.75, 1.0, 0, False)


def still():
    LAMPS.clear(); ALARMS.clear()
    if not labels.PLACES: labels.prints()
    m = Model('Station')
    module(m, GALLEY, GALLEY_TONES, dict(left=['strap', 'pads', 'lockers', 'bunk', 'pads', 'gear'], right=['lockers', 'gear', 'pads', 'cat', 'lockers', 'pads'],
                                         ceiling=['pads', 'lockers', 'pads', 'pads', 'lockers', 'pads'], floor=['pads', 'pads', 'lockers', 'pads', 'lockers', 'pads']), '#ffe9c8')
    module(m, LAB, LAB_TONES, dict(left=['gear', 'pads', 'cold', 'gear', 'pads', 'lockers'], right=['cold', 'gear', 'pads', 'gear', 'notes', 'pads'],
                                   ceiling=['pads', 'lockers', 'pads', 'pads', 'lockers', 'pads'], floor=['pads', 'pads', 'lockers', 'pads', 'lockers', 'pads']), '#f4fbff')
    module(m, CARGO, CARGO_TONES, dict(left=[None] * 6, right=[None] * 6, ceiling=['pads', 'net', 'net', 'pads', 'net', 'pads'], floor=['pads', 'net', 'pads', 'net', 'net', 'pads']), '#fbf3ff')
    # The cargo module's side walls: three bays each, with nets between and over them
    for s in SLOTS:
        if s[0] != 'Bag': continue
        bay(m, s)
    for q in (-1, 1):
        up, out = (0, 1, 0), (0, 0, -q)
        for x in (2.45, 4.175, 5.925, 7.68):  # beside the bays
            w = 0.90 if x in (2.45,) else 0.80
            m.on(V(x, 0, q * HALF), up, out)
            wide = {2.45: 0.88, 4.175: 0.82, 5.925: 0.82, 7.68: 1.02}[x]
            m.box((0, 0, -0.02), (wide, 0.80, 0.05), 'Pad', '#d5d1dd', 0.02, 3)
        for y in (-1, 1):
            m.on(V((FAR + END) / 2, y * 0.96, q * HALF), up, out)
            m.box((0, 0, -0.04), (LONG, 0.98, 0.03), 'Paint', DARK)
            for i in range(6):
                x = -LONG / 2 + W * (i + 0.5)
                m.box((x, 0.02 * y, -0.008), (W - 0.03, 0.72, 0.05), 'Pad', shade('#e2dfe8', rand.uniform(0.92, 1.04)), 0.024, 3)
                if rand.random() < 0.5: m.box((x, 0.02 * y, 0.018), (0.05, 0.70, 0.006), 'Pad', '#8b5cd6', 0.002, 1)
    node(m); cupola(m)
    cap(m, GALLEY, 'hatch'); cap(m, CARGO, 'hatch'); cap(m, LAB, 'ports')
    ports = [s for s in SLOTS if s[0] == 'Plug' and s[1] == LAB]
    sockets(m, ports, ROOTS[3:], (0, 1, 0), (0, 0, -1))
    m.on(V(0, -0.10, END), (0, 1, 0), (0, 0, -1))
    for i, n in enumerate(('power', 'orbit', 'air')): m.box(((i - 1) * 0.66, 0, 0.008), (0.60, 0.47, 0.03), 'Paint', INK, 0.01); m.print(n, ((i - 1) * 0.66, 0), 0.55, 0.424, 0.0245)
    m.on(V(0, -1.18, END), (0, 1, 0), (0, 0, -1)); m.print('warn', (0, 0), 0.9, 0.157, 0.004); m.on(V(0, 1.18, END), (0, 1, 0), (0, 0, -1)); m.print('POWER', (0, 0.05), 0.6, 0.206, 0.004)
    keepsakes(m); shell(m); outside(m)
    return m


if __name__ == '__main__':
    kit.clear()
    m = still()
    print(m.faces(), 'triangles', {k: sum(len(f) - 2 for f in v['f']) for k, v in m.bins.items()})
    m.objects()
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(WORK, 'try.blend'), compress=False)
