"""The dollhouse on the blanket chest: in at the gable window, down the stairwell, out of the front door. Its south side is open, as they are."""
from base import *
from living import crossing, picture

X0, X1, Y0, Y1 = 9.3, 19.5, 32.9, 38.1
G, F, R = 6.0, 9.05, 11.95        # ground floor, first floor, where the roof starts
s0 = start('Dollhouse')
WIN = crossing(0, X0, s0 - 2, s0 + 14); DOOR = crossing(0, X1, s0 + 8, s0 + 22); WELL = crossing(2, F, s0 + 6, s0 + 20)
WALLS, TRIM = '#c9707a', '#f4efe4'


def Dollhouse(m):
    m.part = 'Doll'; r = np.random.default_rng(71)
    chest(m)
    p = lambda *a, **k: m.panel(*a, **k)
    w = 0.16
    # Ends with their openings; the back; floors, one with the stairwell in it.
    wh, dh = (WIN.y - 0.95, WIN.y + 0.95, WIN.z - 0.95, WIN.z + 0.98), (DOOR.y - 0.95, DOOR.y + 0.95, G - 0.1, max(DOOR.z + 0.9, G + 2.55))
    toy = dict(alpha=SATIN)
    p(Y0, Y1, G, R, X0, w, 'Toy', WALLS, [wh], 'x', **toy); p(Y0, Y1, G, R, X1, w, 'Toy', WALLS, [dh, (Y0 + 0.6, Y0 + 1.7, F + 0.8, F + 2.1), (Y1 - 1.7, Y1 - 0.6, F + 0.8, F + 2.1)], 'x', **toy)
    p(X0, X1, G, R, Y1, w, 'Toy', WALLS, [(11.0, 12.4, G + 0.9, G + 2.2), (16.6, 18.0, F + 0.8, F + 2.1)], 'y', **toy)
    m.box(((X0 + X1) / 2, (Y0 + Y1) / 2, G - 0.02), (X1 - X0 + 0.5, Y1 - Y0 + 0.5, 0.2), 'Grain', '#8a5a34', bevel=0.03, seg=1)
    well = (WELL.x - 1.75, WELL.x + 1.75, WELL.y - 1.05, WELL.y + 1.05)
    p(X0 + 0.05, X1 - 0.05, Y0, Y1, F, 0.16, 'Grain', '#a87a48', [well], 'z')
    # Paper on the walls, inside: a room of its own on each side.
    for (a, b, c, d), what in (((X0 + 0.1, 13.6, F + 0.1, R), 'paper0'), ((13.6, X1 - 0.1, F + 0.1, R), 'paper2'), ((X0 + 0.1, 13.6, G + 0.1, F - 0.1), 'paper3'), ((13.6, X1 - 0.1, G + 0.1, F - 0.1), 'paper1')):
        for i in range(int((b - a) / 2.05) + 1):
            u0, u1 = a + i * 2.05, min(b, a + (i + 1) * 2.05)
            if u1 - u0 < 0.2 or (u0 < 12.4 and u1 > 11.0 and c < F and d < F + 0.1) or (u0 < 18.0 and u1 > 16.6 and c > F): continue
            m.print([(u1, Y1 - w / 2 - 0.012, c), (u0, Y1 - w / 2 - 0.012, c), (u0, Y1 - w / 2 - 0.012, d), (u1, Y1 - w / 2 - 0.012, d)][::-1] if False else [(u0, Y1 - w / 2 - 0.012, c), (u1, Y1 - w / 2 - 0.012, c), (u1, Y1 - w / 2 - 0.012, d), (u0, Y1 - w / 2 - 0.012, d)], what)
    # Dividing walls, only as far as they aren't in the way.
    m.toy('box', (13.6, Y1 - 0.6, (F + R) / 2), (0.12, 1.1, R - F), 'Toy', TRIM, fin=SATIN); m.toy('box', (13.6, Y1 - 0.6, (G + F) / 2), (0.12, 1.1, F - G), 'Toy', TRIM, fin=SATIN)
    # The roof: two slopes of shingles over a loft, the front one hinged up out of the way, a chimney, bargeboards.
    top = 15.0; ym = (Y0 + Y1) / 2
    for s, yy in ((1, Y1 + 0.45), (-1, Y0 - 0.45)):
        n = 9
        for k in range(n):
            t0, t1 = k / n, (k + 1.25) / n; a, b = Vector((0, yy, R - 0.15)), Vector((0, ym, top)); q0, q1 = a.lerp(b, t0), a.lerp(b, min(1, t1)); c = (q0 + q1) / 2; L = (q1 - q0).length; ang = math.degrees(math.atan2(q1.z - q0.z, (q1.y - q0.y) * -s))
            for i in range(22): x = X0 - 0.35 + (i + 0.5 * (k % 2)) * 0.51; (m.box((x + 0.25, c.y, c.z + 0.05), (0.49, L, 0.05), 'Rough', shade('#6a7f8f', r.uniform(0.8, 1.15)), rot=(ang * -s, 0, 0)) if x < X1 + 0.2 else None)
    for x in (X0 - 0.35, X1 + 0.42):
        for s, yy in ((1, Y1 + 0.5), (-1, Y0 - 0.5)): a, b = Vector((x, yy, R - 0.2)), Vector((x, ym, top + 0.05)); d = b - a; m.toy('box', (a + b) / 2, (0.12, d.length + 0.2, 0.42), 'Toy', TRIM, bevel=0.03, seg=1, rot=(math.degrees(math.atan2(d.z, d.y)), 0, 0), fin=SATIN)
        m.slab([(Y0, R - 0.02), (Y1, R - 0.02), (ym, top - 0.12)], 0.14, 'Toy', WALLS, Matrix(((0, 0, 1, x + (0.24 if x < 12 else -0.42)), (1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 0, 1))), alpha=SATIN)
        m.toy('cyl', (x + (0.2 if x < 12 else -0.2), ym, 13.4), 0.42, 0.3, 'Toy', TRIM, rot=(0, 90, 0), seg=20, fin=SATIN)
    m.box((17.4, 37.0, 14.8), (1.1, 1.0, 2.6), 'Brick', '#a8604a', bevel=0.03, seg=1); m.box((17.4, 37.0, 16.15), (1.35, 1.25, 0.2), 'Brick', '#8a4a3a', bevel=0.03, seg=1); m.toy('cyl', (17.4, 37.0, 16.5), 0.26, 0.6, 'Toy', '#b5603c', r2=0.22, seg=14, fin=MATT)
    # Trim: window and door, corners, a cornice.
    def rim(x, h, s):
        for y in h[:2]: m.toy('box', (x, y, (h[2] + h[3]) / 2), (0.34, 0.2, h[3] - h[2] + 0.2), 'Toy', TRIM, bevel=0.03, seg=1, fin=SATIN)
        m.toy('box', (x, (h[0] + h[1]) / 2, h[3]), (0.34, h[1] - h[0] + 0.2, 0.2), 'Toy', TRIM, bevel=0.03, seg=1, fin=SATIN)
        if h[2] > G: m.toy('box', (x, (h[0] + h[1]) / 2, h[2]), (0.5, h[1] - h[0] + 0.5, 0.16), 'Toy', TRIM, bevel=0.03, seg=1, fin=SATIN)
    rim(X0, wh, -1); rim(X1, dh, 1)
    for s in (-1, 1): m.toy('box', (X0 - 0.35, WIN.y + s * 1.50, WIN.z), (0.08, 0.92, 1.95), 'Toy', '#2f6f7a', bevel=0.02, seg=1, rot=(0, 0, s * 16), fin=SATIN)  # shutters
    with m.inside(at((X1 + 0.05, dh[0], 0), (0, 0, -62))): m.toy('box', (0.95, 0, G + 1.25), (1.82, 0.12, 2.45), 'Toy', '#2f6f7a', bevel=0.03, seg=1, fin=PLASTIC); m.toy('ball', (1.7, -0.12, G + 1.25), 0.09, 'Toy', BRASS, seg=10, fin=GOLD); m.toy('ring', (0.95, -0.1, G + 1.9), 0.36, 0.11, 'Toy', '#2a5f38', rot=(90, 0, 0), seg=18, fin=MATT)
    for x in (X0, X1):
        for y in (Y0, Y1): m.toy('box', (x, y, (G + R) / 2), (0.32, 0.32, R - G), 'Toy', TRIM, bevel=0.04, seg=1, fin=SATIN)
    m.toy('box', ((X0 + X1) / 2, Y0, F), (X1 - X0, 0.26, 0.3), 'Toy', TRIM, bevel=0.04, seg=1, fin=SATIN); m.toy('box', ((X0 + X1) / 2, Y0, R), (X1 - X0, 0.26, 0.26), 'Toy', TRIM, bevel=0.04, seg=1, fin=SATIN)
    string(m, [(X0 - 0.3, Y0 - 0.55, R - 0.2), (12.7, Y0 - 0.55, R - 0.25), (16.1, Y0 - 0.55, R - 0.25), (X1 + 0.3, Y0 - 0.55, R - 0.2)], 0.55, 0.05, sag=0.35)
    # Railing round the stairwell, and the stairs along the back.
    a, b, c, d = well
    for x in np.arange(a, b + 0.01, 0.35): m.toy('cyl', (x, c - 0.06, F + 0.38), 0.035, 0.6, 'Toy', TRIM, seg=6, fin=SATIN)
    m.toy('box', ((a + b) / 2, c - 0.06, F + 0.70), (b - a + 0.1, 0.09, 0.07), 'Toy', '#6b3f24', fin=PLASTIC)
    for i in range(9): m.box((a + 0.15 + i * 0.38, Y1 - 0.42, F - 0.12 - i * 0.33), (0.42, 0.62, 0.07), 'Grain', '#8a5a34'); m.toy('box', (a + 0.32 + i * 0.38, Y1 - 0.42, F - 0.28 - i * 0.33), (0.04, 0.6, 0.30), 'Toy', TRIM, fin=SATIN)
    rooms(m, r)


def rooms(m, r):
    t = lambda k, *a, f=PLASTIC, **q: m.toy(k, *a, fin=f, **q)
    # Upstairs, west: the bedroom.
    with m.inside(at((10.9, 34.0, F + 0.08))):
        t('box', (0, 0, 0.28), (2.0, 1.25, 0.2), 'Toy', '#8a5a34'); [t('box', (x, 0, 0.45 + h / 2), (0.1, 1.3, 0.5 + h), 'Toy', '#8a5a34', bevel=0.03) for x, h in ((-1.0, 0.5), (1.0, 0.1))]
        m.box((0.1, 0, 0.50), (1.75, 1.2, 0.3), 'Weave', '#5f86b0', bevel=0.12, seg=3); t('box', (-0.72, 0, 0.64), (0.4, 0.8, 0.2), 'Toy', '#f4f1ea', bevel=0.09, f=MATT); doll(m, (-0.55, 0.0, 0.70), '#f4c9a0', '#7a3f1c', lying=True)
        for x in (-0.9, 0.9): [t('cyl', (x, y, 0.1), 0.06, 0.2, 'Toy', '#8a5a34', seg=8) for y in (-0.5, 0.5)]
    t('ring', (11.2, 36.9, F + 0.35), 0.40, 0.05, 'Toy', '#a81e22', rot=(90, 0, 0), arc=180, seg=20); t('box', (11.2, 36.9, F + 0.62), (0.62, 0.22, 0.26), 'Toy', '#e8b62a', bevel=0.07); t('ball', (11.6, 36.9, F + 0.95), (0.2, 0.12, 0.14), 'Toy', '#e8b62a', seg=10)  # a rocking horse
    # Upstairs, east: a bath and a cupboard.
    with m.inside(at((18.5, 36.9, F + 0.08))): t('lathe', [(0.3, 0), (0.55, 0.15), (0.66, 0.5), (0.72, 0.56), (0.6, 0.5), (0.45, 0.2), (0, 0.16)], 'Toy', '#f6f4ee', size=(1.35, 0.85, 1.15), seg=24, f=CHINA); [t('ball', (x, y, 0.60), q, 'Toy', '#eaf4fa', seg=8, f=CHINA) for x, y, q in ((-0.4, 0, 0.17), (-0.1, 0.12, 0.2), (0.25, -0.05, 0.16))]; t('ball', (0.5, 0, 0.72), (0.12, 0.10, 0.1), 'Toy', '#f2c230', seg=8)
    m.box((18.6, 33.6, F + 1.0), (1.0, 0.8, 1.8), 'Grain', '#7a4a28', bevel=0.04); [t('ball', (18.6 + s * 0.08, 33.19, F + 1.0), 0.04, 'Toy', BRASS, seg=6, f=GOLD) for s in (-1, 1)]
    # Downstairs, west: dinner.
    with m.inside(at((11.4, 35.0, G + 0.1))):
        t('cyl', (0, 0, 0.78), 0.95, 0.08, 'Toy', '#8a5a34', seg=24); t('cyl', (0, 0, 0.4), 0.1, 0.8, 'Toy', '#8a5a34', seg=10); t('ball', (0, 0, 0.95), (0.32, 0.24, 0.2), 'Toy', '#a8622a', seg=12); [t('ball', (0.26 + 0.0, s * 0.12, 1.02), (0.13, 0.05, 0.05), 'Toy', '#e9cfa0', seg=6) for s in (-1, 1)]
        for i in range(4):
            a = 0.6 + i * math.pi / 2; x, y = math.cos(a) * 1.35, math.sin(a) * 1.35; t('cyl', (math.cos(a) * 0.62, math.sin(a) * 0.62, 0.83), 0.17, 0.02, 'Toy', '#f6f4ee', seg=14, f=CHINA); t('box', (x, y, 0.42), (0.5, 0.5, 0.08), 'Toy', '#2f6f7a', rot=(0, 0, math.degrees(a))); t('box', (x * 1.17, y * 1.17, 0.85), (0.07, 0.5, 0.85), 'Toy', '#2f6f7a', rot=(0, 0, math.degrees(a)))
            [t('cyl', (x + u * 0.18, y + v * 0.18, 0.2), 0.035, 0.42, 'Toy', '#2f6f7a', seg=6) for u in (-1, 1) for v in (-1, 1)]; doll(m, (x, y, 0.46), ('#f4c9a0', '#8a5a3c', '#e6b48e', '#d9a07a')[i], ('#c8352c', '#3f7f4a', '#4a5fa0', '#c98a2a')[i], math.degrees(a) - 90)
    with m.inside(at((9.95, 33.7, G + 0.1), (0, 0, 90))): t('box', (0, 0, 0.6), (0.9, 0.7, 1.2), 'Toy', '#efe9dc', bevel=0.04); t('box', (0, -0.36, 0.5), (0.6, 0.02, 0.5), 'Toy', '#2a2a30'); [t('cyl', (s * 0.2, 0, 1.22), 0.14, 0.03, 'Toy', '#2a2a30', seg=12) for s in (-1, 1)]
    # Downstairs, east: a tree of their own, an armchair and a doll who waves, clear of the way out.
    x, y = 18.7, 37.3; [t('cyl', (x, y, G + 0.35 + k * 0.38), 0.46 * (1 - k * 0.22), 0.5, 'Toy', '#2a5f38', r2=0.08, seg=12, f=MATT) for k in range(4)]; [m.ball((x + math.cos(i * 2.4) * (0.44 - i * 0.03), y + math.sin(i * 2.4) * (0.44 - i * 0.03), G + 0.3 + i * 0.13), 0.035, 'Glow', FAIRY[i % 5], seg=6, alpha=0.25 * (1 + i % 3)) for i in range(11)]; t('ball', (x, y, G + 2.0), 0.08, 'Toy', BRASS, seg=8, f=GOLD)
    doll(m, (18.6, 33.7, G + 0.1), '#e6b48e', '#a81e22', 40, wave=True); doll(m, (17.6, 33.5, G + 0.1), '#8a5a3c', '#2f5fa0', 10)
    m.box((16.2, 37.35, F - 0.02 + 0.1), (0.001, 0.001, 0.001), 'Toy', TRIM, alpha=SATIN) if False else None
    m.box((15.6, WELL.y, G + 0.09), (3.6, 1.7, 0.02), 'Weave', '#8c2320')
    for p, w in (((11.2, 35.4, R - 0.35), 13), ((17.6, 35.4, R - 0.35), 10), ((11.4, 35.4, F - 0.4), 13), ((17.9, 36.6, F - 0.4), 11)):
        t('cyl', (p[0], p[1], p[2] + 0.2), 0.02, 0.3, 'Toy', BRASS, seg=6, f=GOLD); t('cyl', (p[0], p[1], p[2] + 0.02), 0.24, 0.22, 'Toy', '#f0dfb8', r2=0.12, seg=14, f=MATT); m.ball((p[0], p[1], p[2] - 0.08), 0.09, 'Glow', '#ffd890', seg=8, alpha=0); m.lamp((p[0], p[1], p[2] - 0.35), w, 0.12, '#ffc37a')


def doll(m, c, skin, dress, deg=0, lying=False, wave=False):
    """A peg doll, one tall."""
    with m.inside(at(c, (90, 0, 90) if lying else (0, 0, deg), 1.0)):
        m.toy('lathe', [(0.20, 0), (0.24, 0.1), (0.20, 0.5), (0.12, 0.72), (0.09, 0.78)], 'Toy', dress, seg=14, fin=PLASTIC); m.toy('ball', (0, 0, 0.95), 0.19, 'Toy', skin, seg=14, fin=PLASTIC); m.toy('ball', (0, 0.035, 1.0), (0.2, 0.19, 0.18), 'Toy', '#3a2214', seg=12, fin=SATIN)
        for s in (-1, 1): m.toy('ball', (s * 0.065, -0.175, 0.96), 0.022, 'Toy', '#141414', seg=6, fin=CHINA); m.toy('tube', [(s * 0.14, 0, 0.62), (s * 0.30, -0.06, 0.85 if wave and s > 0 else 0.42), (s * 0.34, -0.1, 1.12 if wave and s > 0 else 0.32)], 0.04, 'Toy', skin, seg=6, fin=PLASTIC)


def chest(m):
    x0, x1, y0, y1 = 7.6, 22.4, 32.0, 39.3; col = '#3f5f56'; xc, yc = (x0 + x1) / 2, (y0 + y1) / 2
    m.box((xc, yc, 2.9), (x1 - x0 - 0.6, y1 - y0 - 0.6, 4.6), 'Grain', col, bevel=0.06); m.box((xc, yc, 5.65), (x1 - x0, y1 - y0, 0.55), 'Grain', shade(col, 1.2), bevel=0.10, seg=3); m.box((xc, yc, 0.45), (x1 - x0 - 0.2, y1 - y0 - 0.2, 0.9), 'Grain', shade(col, 0.9), bevel=0.08)
    for i in range(3): m.box((x0 + 2.6 + i * 4.8, y0 + 0.27, 3.0), (4.0, 0.12, 3.2), 'Grain', shade(col, 1.15), bevel=0.05, seg=1)
    for s in (-1, 1): m.toy('box', (xc + s * 5.6, y0 + 0.1, 5.2), (0.5, 0.1, 1.4), 'Toy', BRASS, bevel=0.03, fin=GOLD)
    m.box((14.9, 32.75 - 0.25, 5.955), (14.0, 1.1, 0.02), 'Weave', '#efe6d2')
