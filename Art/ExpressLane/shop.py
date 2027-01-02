"""The shop itself: everything that never moves. What's on the shelves isn't in here (goods.py), nor the words on the signs over the
aisles, because those are different every time.

    python3 shop.py [name]     a look at one piece: gondola, chiller, chest, stand, checkout, corner, street, cart, all
"""
from base import *
from goods import LEVELS, COLD, CHEST, shown

WALL, TILE, WHITE_, GREY, PALE, WOODY = '#efe9da', '#d9d4c6', '#f2f4f2', '#8d959c', '#c4cad0', '#b98a55'
LINE, MIDDLE = '#5f9c7c', '#d9a441'  # painted on the floor
MAKER, CLICKER = 'Custom Story Maker/', 'PixelClicker/'


class Room(Model):
    """box() and co. in Unity's x, z and height."""
    def b(self, x0, x1, z0, z1, h0, h1, mat, col, bevel=0.0, **k): self.box((-(x0 + x1) / 2, -(z0 + z1) / 2, (h0 + h1) / 2), (abs(x1 - x0), abs(z1 - z0), h1 - h0), mat, col, bevel=bevel, **k)
    def floor(self, x0, x1, z0, z1, h, mat, col, up=True, cuts=0):
        p = [spot(x1, z1, h), spot(x0, z1, h), spot(x0, z0, h), spot(x1, z0, h)]
        self.quad(p if up else p[::-1], mat, col, cuts=cuts)
    def put(self, m, x, z, face=0.0, h=0.0, size=1): self.merge(m, stand(x, z, face, h, size))
    def picture(self, x, z, face, h, wide, high, uv, mat='Picture', off=0.0):
        """Flat on something: uv is (u0, v0, u1, v1) on the sheet."""
        self.merge(flat(wide, high, uv, mat), stand(x, z, face, h) @ move(0, -off, 0))


def flat(wide, high, uv, mat='Picture'):
    m = Model('p'); w = wide / 2; m.quad([(-w, 0, 0), (w, 0, 0), (w, 0, high), (-w, 0, high)], mat, '#ffffff', uv=uv); return m


def banner(i):
    """Of Posters.png: the shop's name, fruit, drinks, frozen, dairy."""
    return ((0, 7 / 8, 1, 1), (0, 6 / 8, 1, 7 / 8), (0, 5 / 8, 1, 6 / 8), (0, 0.5, 0.5, 5 / 8), (0.5, 0.5, 1, 5 / 8))[i]
def poster(i): return (i / 4, 0, (i + 1) / 4, 0.5)
def digit(n): return ((n - 1) / 8, 0, n / 8, 0.25)


# ---------------------------------------------------------------- what the goods are in (their front along -y, their middle on the origin)

def shelves(long):
    """One side of a row: 4.8 m of shelves with their backs on y = 0.5."""
    m, w = Model('shelves'), long / 2
    m.box((0, 0.27, LEVELS[0] / 2 - 0.005), (long, 0.46, LEVELS[0] - 0.01), 'Paint', '#3c4248'); m.box((0, 0.262, LEVELS[0] - 0.015), (long, 0.476, 0.03), 'Paint', WHITE_)
    for z in LEVELS[1:]: m.box((0, 0.262, z - 0.012), (long, 0.476, 0.024), 'Paint', WHITE_)
    for z in LEVELS: m.box((0, 0.016, z - 0.024), (long, 0.016, 0.048), 'Paint', YELLOW)
    m.box((0, 0.490, SHELF_HIGH / 2), (long, 0.02, SHELF_HIGH), 'Paint', '#cfd3cf')
    for i in range(int(long / 0.6) + 1):
        x = -w + 0.6 * i
        for z in LEVELS:   # price tags
            for d in (0.13, 0.33, 0.47):
                if x + d < w: m.box((x + d, 0.0075, z - 0.024), (0.07, 0.002, 0.034), 'Paint', '#ffffff')
    return m


def gondola():
    """A row, along x here, both sides, with its ends."""
    m, long = Model('gondola'), FRONT_TO - FRONT_FROM
    for t in (0, 180): m.merge(shelves(long - 0.08), turn(0, 0, t) @ move(0, -ROW_HALF, 0))
    m.box((0, 0, SHELF_HIGH - 0.01), (long, 0.10, 0.05), 'Paint', GREEN, bevel=0.01)
    for s in (-1, 1):
        x = s * (long / 2 - 0.02)
        m.box((x, 0, SHELF_HIGH / 2), (0.04, 2 * ROW_HALF, SHELF_HIGH), 'Wood', WOODY, bevel=0.006); m.box((x + s * 0.003, 0, 0.06), (0.042, 2 * ROW_HALF, 0.12), 'Paint', '#3c4248')
        m.box((s * (long / 2 + 0.008), 0, 0.98), (0.012, 0.66, 1.24), 'Paint', '#2b3034')
    return m


def chiller(long, trim):
    """Open in front, as deep as SIDE or REAR, 2.1 high."""
    m, w = Model('chiller'), long / 2
    m.box((0, 0.55, 0.11), (long, 1.0, 0.22), 'Paint', '#2f353a'); m.box((0, 0.06, 0.20), (long, 0.12, 0.17), 'Paint', WHITE_, bevel=0.02); m.box((0, -0.002, 0.2), (long, 0.01, 0.05), 'Paint', trim)
    m.box((0, 0.90, 1.05), (long, 0.24, 2.1), 'Paint', '#dfe7ea'); m.box((0, 0.46, 2.0), (long, 0.90, 0.20), 'Paint', WHITE_, bevel=0.02); m.box((0, 0.006, 2.0), (long, 0.02, 0.17), 'Paint', trim)
    m.box((0, 0.09, 1.892), (long - 0.1, 0.08, 0.016), 'Glow', '#e6f4ff')
    m.box((0, 0.45, COLD[0] - 0.02), (long, 0.70, 0.04), 'Paint', '#e8eef0')
    for z in COLD[1:]:
        m.box((0, 0.46, z - 0.010), (long, 0.62, 0.02), 'Paint', '#d3dde2'); m.box((0, 0.15, z - 0.018), (long, 0.012, 0.045), 'Paint', '#ffffff')
        m.box((0, 0.162, z - 0.034), (long - 0.1, 0.012, 0.010), 'Glow', '#cfe8ff')
    for x in np.arange(-w, w + 0.01, BAY): m.box((float(np.clip(x, -w + 0.02, w - 0.02)), 0.45, 1.0), (0.04, 0.82, 1.8), 'Paint', WHITE_)
    return m


def chest(long):
    """A row of open freezers, as deep as REAR, 0.92 high."""
    m, w = Model('chest'), long / 2
    m.box((0, 0.53, 0.05), (long - 0.06, 0.98, 0.10), 'Paint', '#2f353a')
    m.box((0, 0.05, 0.50), (long, 0.09, 0.82), 'Paint', WHITE_, bevel=0.02); m.box((0, 1.05, 0.50), (long, 0.09, 0.82), 'Paint', WHITE_, bevel=0.02)
    m.box((0, 0.55, CHEST / 2 + 0.05), (long - 0.02, 0.96, CHEST - 0.10), 'Paint', '#dfe9ee'); m.box((0, 0.002, 0.52), (long, 0.012, 0.16), 'Paint', '#2aa7c9')
    for y in (0.05, 1.05): m.box((0, y, 0.915), (long, 0.11, 0.03), 'Steel', PALE, bevel=0.01)
    m.box((0, 0.103, 0.89), (long - 0.1, 0.012, 0.014), 'Glow', '#bfe9ff')
    for x in np.arange(-w, w + 0.01, BAY): m.box((float(np.clip(x, -w + 0.03, w - 0.03)), 0.55, 0.49), (0.06, 1.0, 0.86), 'Paint', WHITE_, bevel=0.015)
    return m


def fruitstand():
    """The stand from Model-Storage without its fruit: that's in Bays.fbx."""
    m = fetch(MAKER + 'Fruit stand', how=lambda mat: None if mat.startswith("Paint") else (hushed.KINDS[mat.split()[0]], '#' + mat.split()[1]))
    out = Model('stand'); out.merge(m, move(0, 0.5, 0)); return out


def awning(long):
    m = Model('awning'); n = int(long / 0.3)
    for i in range(n):
        x = -long / 2 + (i + 0.5) * long / n
        m.box((x, 0.42, 2.42), (long / n, 1.02, 0.025), 'Fabric', GREEN if i % 2 else CREAM, rot=(20, 0, 0)); m.box((x, -0.06, 2.16), (long / n, 0.02, 0.17), 'Fabric', GREEN if i % 2 else CREAM)
    return m


def bouquet(seed):
    """A bucket of flowers."""
    m, r = Model('bouquet'), np.random.default_rng(seed)
    m.lathe([(0.10, 0), (0.14, 0.26), (0.148, 0.262), (0.148, 0.28), (0.13, 0.28)], 'Steel', PALE, seg=12)
    c = ('#e8476a', '#ffc93c', '#f5f2ee', '#a45bd6', '#ff8a3c')[seed % 5]
    for i in range(5): a = i * 1.26 + 0.4; m.ball((math.cos(a) * 0.12, math.sin(a) * 0.12, 0.36), (0.07, 0.07, 0.10), 'Paint', '#3f7f3a', seg=6)
    for i in range(15):
        a, q = i * 2.4, 0.20 * math.sqrt((i + 0.4) / 15); p = (math.cos(a) * q, math.sin(a) * q, 0.52 - 1.6 * q * q + float(r.uniform(-0.02, 0.03)))
        m.ball(p, (0.052, 0.052, 0.036), 'Paint', c if i % 4 else shade(c, 0.85), seg=7); m.ball((p[0], p[1], p[2] + 0.022), 0.02, 'Paint', '#ffe08a' if c != '#ffc93c' else '#a5632e', seg=5)
    return m


def checkout():
    return recolour(thin(fetch(MAKER + 'Checkout', only=lambda lo, hi, mat: not mat.startswith('Paint E8A23A')), 1100), {'#c93a34': GREEN})


def cart():
    """The one the players push: its handle and what else is in their colour is the part Tint."""
    return fetch(MAKER + 'Shopping cart')


def arcade(): return thin(fetch(CLICKER + 'Arcade Cabinet', how=picked), 1500)


# ---------------------------------------------------------------- the building

HOLES = ((-6.0, -1.7, 0.45, 3.0), (-1.4, 1.4, 0.0, 2.6), (1.7, 6.0, 0.45, 3.0))


def still():
    m = Room('Shop')
    # The floor, with green tiles along the cross aisles and in the lanes.
    # Beside each other, never on top: no light gets in between, and that would show along the edges.
    before = 0
    for z, x, c in ((4.75, -WIDE, LINE), (6.25, -WIDE, LINE), (12.4, -WIDE, MIDDLE), (14.0, -WIDE, MIDDLE), (20.5, 1 - WIDE, LINE), (DEEP, 0, '')):
        for x0, x1 in ((-WIDE, 1 - WIDE), (1 - WIDE, WIDE)):
            m.floor(x0, x1, before, z, 0, 'Floor', TILE, cuts=3)
            if c: m.floor(x0, x1, z, z + 0.25, 0, 'Floor', c if x0 >= x else TILE, cuts=3)
        before = z + 0.25
    m.b(-1.3, 1.3, 0.35, 1.45, 0, 0.012, 'Fabric', '#3a4147')
    # The walls: cream over green, with a rail.
    def wall(x0, x1, z0, z1, h0=0.0, h1=HIGH):
        for a, b, mat, c in ((0, 0.14, 'Paint', '#3c4248'), (0.14, 1.0, 'Plaster', '#4f9a76'), (1.0, 1.08, 'Paint', CREAM), (1.08, 3.55, 'Plaster', WALL), (3.55, 3.75, 'Paint', YELLOW), (3.75, HIGH, 'Plaster', GREEN)):
            a, b = max(a, h0), min(b, h1)
            if b > a: m.b(x0, x1, z0, z1, a, b, mat, c)
    wall(-WIDE - 0.2, -WIDE, -0.25, DEEP); wall(WIDE, WIDE + 0.2, -0.25, DEEP); wall(-WIDE, WIDE, DEEP, DEEP + 0.2)
    xs = [-WIDE] + [v for h in HOLES for v in h[:2]] + [WIDE]
    for i in range(0, len(xs), 2): wall(xs[i], xs[i + 1], -0.25, 0)
    for x0, x1, h0, h1 in HOLES:
        if h0: wall(x0, x1, -0.25, 0, 0, h0)
        wall(x0, x1, -0.25, 0, h1)
        for a, b in ((x0, x0 + 0.06), (x1 - 0.06, x1)): m.b(a, b, -0.17, -0.05, h0, h1, 'Steel', '#5c666e')
        for a, b in ((h1 - 0.06, h1),) + (((h0, h0 + 0.06),) if h0 else ()): m.b(x0, x1, -0.17, -0.05, a, b, 'Steel', '#5c666e')
        n = 3 if h0 else 2
        for k in range(1, n): m.b(x0 + (x1 - x0) * k / n - 0.03, x0 + (x1 - x0) * k / n + 0.03, -0.16, -0.06, h0, h1, 'Steel', '#5c666e')
    for s in (-1, 1): m.b(s * 0.10, s * 0.14, -0.05, -0.01, 0.85, 1.45, 'Steel', PALE)
    # The ceiling, and the lights: over the aisles, the registers and the cross aisles.
    m.floor(-WIDE, WIDE, 0, DEEP, HIGH, 'Ceiling', '#e4e6e1', up=False, cuts=4)
    for x, z, w, d in LIGHTS:
        m.b(x - w / 2 - 0.04, x + w / 2 + 0.04, z - d / 2 - 0.04, z + d / 2 + 0.04, HIGH - 0.07, HIGH - 0.001, 'Paint', '#f7f8f6'); m.b(x - w / 2, x + w / 2, z - d / 2, z + d / 2, HIGH - 0.085, HIGH - 0.071, 'Glow', '#fff6e6')
    for x in ROWS: m.b(x - 0.16, x + 0.16, 5.2, 22.0, HIGH - 0.36, HIGH - 0.10, 'Steel', '#c9ced2', bevel=0.05)
    # The rows of shelves.
    g = gondola()
    for x in ROWS:
        for z in HALVES:
            m.put(g, x, z + 2.4, 90)
            i = ROWS.index(x) + 2 * HALVES.index(z)
            m.picture(x, z, 180, 0.38, 0.6, 1.2, poster(i % 4), off=0.016); m.picture(x, z + 4.8, 0, 0.38, 0.6, 1.2, poster((i + 2) % 4), off=0.016)
    # Along the walls: fruit, drinks, dairy, frozen.
    f, a, c = fruitstand(), awning(4.8), chiller(4.8, '#d2452c')
    for z in HALVES:
        for k in range(2): m.put(f, -WIDE + SIDE, z + 1.2 + 2.4 * k, 90)
        m.put(a, -WIDE + SIDE, z + 2.4, 90); m.put(c, WIDE - SIDE, z + 2.4, -90)
        m.picture(-WIDE, z + 2.4, 90, 2.78, 4.8, 0.6, banner(1), off=0.02); m.picture(WIDE, z + 2.4, -90, 2.45, 4.8, 0.6, banner(2), off=0.02)
    m.put(chiller(4 * BAY, '#3a7fd0'), 5.1, DEEP - REAR, 180); m.put(chest(4 * BAY), -5.1, DEEP - REAR, 180)
    for x in (2.7, 7.5): m.picture(x, DEEP, 180, 2.5, 3.2, 0.8, banner(4), off=0.02)
    for x in (-2.7, -7.5): m.picture(x, DEEP, 180, 2.3, 4.0, 1.0, banner(3), off=0.02)
    # Between the fruit, and between the drinks.
    flowers, plant = [bouquet(i) for i in range(5)], thin(fetch(MAKER + 'Potted plant'), 700)
    m.b(-WIDE, -WIDE + 1.0, 12.1, 14.7, 0, 0.5, 'Wood', WOODY, bevel=0.02); m.b(-WIDE, -WIDE + 0.5, 12.1, 14.7, 0.5, 0.95, 'Wood', WOODY, bevel=0.02)
    for i in range(6): m.put(flowers[i % 5], -WIDE + 0.75, 12.35 + 0.42 * i, 40 * i, 0.5); m.put(flowers[(i + 2) % 5], -WIDE + 0.25, 12.35 + 0.42 * i, 70 * i, 0.95)
    for x, z, s in ((-WIDE + 0.5, 6.4, 1.0), (-WIDE + 0.5, 20.45, 1.0), (WIDE - 0.5, 20.5, 1.1), (0.0, DEEP - 0.5, 0.6)): m.put(plant, x, z, 30 * z, 0, s)
    fr = thin(fetch(MAKER + 'Drinks fridge'), 2600)
    for z in (12.68, 14.12): m.put(fr, WIDE - 0.42, z, -90)
    m.b(WIDE - 0.9, WIDE - 0.05, 13.29, 13.51, 0, 2.1, 'Paint', '#3a3d42')
    # The registers, and their numbers.
    k = checkout()
    for x in ROWS: m.put(k, x, (COUNTER_FROM + COUNTER_TO) / 2, 0)
    for i, x in enumerate(LANES):
        m.b(x - 0.34, x + 0.34, 2.97, 3.03, 3.30, 4.20, 'Paint', YELLOW, bevel=0.01)
        for t in (0, 180): m.picture(x, 3.0, t, 3.35, 0.40, 0.80, digit(i + 1), 'Sign', 0.032)
        for s in (-1, 1): m.cyl(spot(x + s * 0.28, 3.0, (4.20 + HIGH) / 2), 0.008, HIGH - 4.20, 'Steel', GREY, seg=6)
    # The corners in front: on the left carts and flowers behind a rail, on the right the machines.
    v, cash, game = thin(fetch(MAKER + 'Vending machine'), 1400), fetch(MAKER + 'Cash machine'), arcade()
    for s in (-1, 1):
        m.b(s * (CORNER_FROM + 0.0), s * (CORNER_FROM + 0.12), 0.0, 4.3, 0, 0.9, 'Plaster', '#4f9a76'); m.b(s * (CORNER_FROM - 0.0), s * (CORNER_FROM + 0.16), 0.0, 4.32, 0.9, 0.95, 'Wood', WOODY, bevel=0.01)
    few = Model('few')
    for (_, mat), b in thin(cart(), 620).bins.items():  # painted, like the players' own
        grey = Model('x'); grey.bins[('Body', 'Paint')] = dict(b, c=[tuple(rgb('#c3c8ce')) + (1,)] * len(b['c'])) if mat in ('Steel', 'Metal') else b; few.merge(grey, Matrix.Identity(4))
    for row in range(3):
        for n in range(6): m.put(few, -9.75 + 1.05 * row, 0.75 + 0.36 * n, 0)
    m.b(-WIDE, -CORNER_FROM - 0.12, 4.2, 4.3, 0, 0.9, 'Plaster', '#4f9a76'); m.b(-WIDE, -CORNER_FROM - 0.16, 4.16, 4.32, 0.9, 0.95, 'Wood', WOODY, bevel=0.01)
    for i in range(8): m.put(flowers[(i * 2) % 5], -10.1 + 0.49 * i, 3.85, 40 * i, 0.55)
    m.b(-WIDE, -CORNER_FROM - 0.1, 3.4, 4.2, 0, 0.55, 'Wood', WOODY)
    m.b(CORNER_FROM - 0.01, WIDE, 3.30, 3.42, 0, 2.35, 'Plaster', '#35597a'); m.b(CORNER_FROM - 0.02, WIDE, 3.28, 3.44, 2.35, 2.42, 'Paint', CREAM)
    for q, x in ((v, 6.95), (cash, 7.95), (game, 8.85), (game, 9.85)): m.put(q, x, 3.88 if q is not game else 3.96, 0)
    m.picture(8.35, 3.42, 0, 1.98, 1.9, 0.30, banner(0), off=0.01)
    can = thin(fetch(MAKER + 'Trash can'), 500)
    for x in (-1.75, 1.75): m.put(can, x, 0.45, 0)
    # Over the doors, and between them.
    m.picture(0, 0, 0, 3.0, 4.6, 0.575, banner(0), off=0.02)
    for x, i in ((-7.2, 1), (-9.2, 3), (7.2, 0), (9.2, 2)): m.picture(x, 0, 0, 1.35, 0.9, 1.8, poster(i), off=0.02)
    # What the words over the aisles hang on, and flags where the aisles cross.
    for x in AISLES:
        for z in HALVES:
            m.b(x - SIGN / 2, x + SIGN / 2, z - 0.23, z - 0.17, SIGN_LOW, SIGN_LOW + 0.84, 'Paint', DARK, bevel=0.012)
            for s in (-1, 1): m.cyl(spot(x + s * 0.8, z - 0.2, (SIGN_LOW + 0.84 + HIGH) / 2), 0.008, HIGH - SIGN_LOW - 0.84, 'Steel', GREY, seg=6)
    for x, i in ((-5.85, 3), (0, 0), (5.85, 2)):
        for t in (0, 180): m.picture(x, 13.4, t, 3.15, 0.575, 1.15, poster(i), off=0.006)
        m.b(x - 0.31, x + 0.31, 13.38, 13.42, 4.30, 4.34, 'Steel', GREY)
    return m


SIGN, SIGN_LOW = 2.0, 3.34   # over the cameras' heads
LIGHTS = [(x, z, 0.28, 2.0) for x in AISLES for z in (8.0, 10.8, 16.0, 18.8)] + [(x, 13.4, 2.0, 0.28) for x in AISLES] + [(x, 21.4, 2.0, 0.28) for x in AISLES] + [(x, z, 2.0, 0.28) for x in (-3.9, 0, 3.9) for z in (1.1, 4.9)] + [(x, 5.4, 2.0, 0.28) for x in (-7.8, 7.8)] + [(x, 2.2, 0.28, 1.6) for x in (-8.4, 8.4)]


def street():
    """What's in front of the windows."""
    m = Room('street')
    m.b(-26, 26, -3.0, -0.25, -0.12, -0.02, 'Paint', '#c9c4b8'); m.b(-40, 40, -30, -3.0, -0.3, -0.14, 'Paint', '#5d6066')
    for x in range(-14, 15, 3): m.b(x - 0.06, x + 0.06, -8.2, -3.4, -0.14, -0.132, 'Paint', '#f2f0e6')
    m.b(-40, 40, -16.5, -14.5, -0.2, 0.05, 'Paint', '#7da653'); m.b(-40, 40, -34, -24, -0.2, 0.05, 'Paint', '#7da653')
    car = thin(fetch(MAKER + 'Car'), 900)
    for x, z, t, c in ((-4.5, -6.0, 0, '#b8433a'), (1.5, -5.8, 180, '#2f6fb0'), (7.5, -6.1, 0, '#e8b23a'), (-10.5, -6.0, 180, '#f0f0ea'), (10.6, -11.6, 90, '#3f8f5f'), (-7.0, -19.5, -90, '#8a5bb0')):
        m.put(recolour(thin(car, 900), {'#b8433a': c}) if c != '#b8433a' else car, x, z, t, -0.14)
        car = thin(fetch(MAKER + 'Car'), 900)
    tree, lamp = thin(fetch(MAKER + 'Tree'), 700), fetch(MAKER + 'Street lamp')
    for i, x in enumerate((-19, -12.5, -6.5, -1.5, 4.5, 10, 17)): m.put(tree, x, -15.5 - (i % 2), 50 * i, 0, 1.0 + 0.15 * (i % 3))
    for x in (-8.5, 2.5, 13): m.put(lamp, x, -14.8, 0)
    r = np.random.default_rng(5); x = -34.0
    while x < 34:   # houses across the road
        w, h = float(r.uniform(5, 8)), float(r.uniform(4.5, 9.5)); c = ('#c98f6b', '#d9c9a8', '#9fb3bd', '#b56f5a', '#d8d3c6')[int(r.integers(5))]
        m.b(x, x + w, -34, -28, 0, h, 'Paint', c); m.b(x - 0.1, x + w + 0.1, -34, -27.8, h, h + 0.25, 'Paint', '#6b6f75')
        for a in range(int(w / 1.5)):
            for b in range(int((h - 1) / 2.1)): m.b(x + 0.5 + a * 1.5, x + 1.3 + a * 1.5, -28.05, -27.96, 1.1 + b * 2.1, 2.4 + b * 2.1, 'Paint', '#dbe9f2' if r.random() < 0.4 else '#5d7485')
        x += w + 0.4
    out = sunlit(m)
    sky = Model('sky')
    for i in range(8):
        a, b = (i / 8) ** 1.5 * 34, ((i + 1) / 8) ** 1.5 * 34; k = i / 7
        sky.quad([(60, 40, a), (-60, 40, a), (-60, 40, b), (60, 40, b)][::1], 'Outside', shade((0.86, 0.93, 0.97), 1 - 0.18 * k) if k < 0.01 else tuple(v0 * (1 - k) + v1 * k for v0, v1 in zip((0.86, 0.93, 0.97), (0.38, 0.65, 0.90))))
    # Seen from inside, it is behind everything: its front looks at the shop.
    for p, r_ in ((-60, 1), (60, -1)):
        pts = [(p, 0.3, 0), (p, 40, 0), (p, 40, 34), (p, 0.3, 34)]; sky.quad(pts if r_ < 0 else pts[::-1], 'Outside', (0.70, 0.84, 0.95))
    out.merge(sky, Matrix.Identity(4))
    for (part, mat), b in list(out.bins.items()): out.bins[('Out', mat)] = out.bins.pop((part, mat))
    return out


def handcart():
    """In one Goods mesh and one for whatever has the player's colour."""
    from goods import WHITE
    src, out = cart(), Model('Cart')
    extra = Model('extra')
    extra.box((0, -0.462, 0.70), (0.34, 0.016, 0.15), 'Paint', '#c93a34', bevel=0.006)                         # a plate in front
    extra.tube([(-0.19, 0.50, 0.17), (0.19, 0.50, 0.17)], 0.017, 'Paint', '#c93a34', seg=8)                     # and a bar to stand on
    for s in (-1, 1): extra.tube([(s * 0.21, 0.36, 0.15), (s * 0.20, 0.50, 0.17)], 0.013, 'Steel', '#c8ccd0', seg=6)
    for n in (src, extra):
        for (_, mat), b in n.bins.items():
            red = [abs(c[0] - rgb('#c93a34')[0]) < 0.02 and abs(c[1] - rgb('#c93a34')[1]) < 0.02 for c in b['c']]
            one = Model('x'); a = SHINY if mat in ('Steel', 'Metal') else PLASTIC
            part = 'Tint' if red and red[0] else 'Frame'
            one.bins[(part, 'Goods')] = dict(b, uv=[WHITE] * len(b['uv']), c=[(1, 1, 1, a) if q else (*c[:3], a) for q, c in zip(red, b['c'])])
            out.merge(one, Matrix.Identity(4))
    return out


def out_cart():
    kit.clear(); root, made = handcart().objects(); kit.export('Cart', [root] + made); print('Cart', [(o.name, len(o.data.polygons)) for o in made])


def look(what='all'):
    kit.clear()
    m = {'gondola': gondola, 'chiller': lambda: chiller(4.8, '#d2452c'), 'chest': lambda: chest(4.8), 'stand': fruitstand, 'checkout': checkout, 'cart': handcart, 'street': street, 'arcade': arcade, 'bouquet': lambda: bouquet(1)}[what]()
    print(what, m.faces(), {k: len(b['f']) for k, b in m.bins.items()})
    _, made = m.objects(False)
    shown(made, os.path.join(WORK, f'see_{what}.png'), 640, (0.5, -1, 0.4), 12, 50, False)


if __name__ == '__main__':
    out_cart() if sys.argv[1:] == ['out'] else look(*sys.argv[1:])
