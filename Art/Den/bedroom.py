"""The bedroom's fittings: what's in its walls. The walls themselves are built by the game (Shell.cs), since they can be moved.

    python3 export.py Bedroom       -> Bedroom.fbx
    python3 bedroom.py [NAME ...]   a look at some of them, into work/

Parts: Door, the way in from the hallway with its door open, and what's next to it, all where it belongs; Lamp, the bulb under its rose, hanging from the ceiling
right over the origin; and what goes into the left wall: Closet, WindowNook, ReadingNook and RoundWindow. The wall's face is y = 0 for those, whatever is behind it
has y > 0, and they stand on z = 0 in the middle of their width. Shell.cs leaves a hole for each: HOLES there and here are the same.
"""
import random
from base import *
from hall import *
from furniture import smooth_grid, pillow, CHROME, ORANGE, RAINBOW, NAVY
import props
from props import rounded
from room import block

HOLES = {'Closet': (-(CZ1 - CZ0) / 2, (CZ1 - CZ0) / 2, 0, CTOP), 'WindowNook': (-0.67, 0.67, 0, 2.0), 'ReadingNook': (-0.45, 0.45, 0, 2.0), 'RoundWindow': (-0.302, 0.302, 1.148, 1.752)}
PALE = '#d8d0bf'


def Door(m):
    lining(m, block, BX1, X0, WAY0, WAY1, WAYTOP); frame_round(m, block, BX1, WAY0, WAY1, WAYTOP, -1)
    m.merge(Leaf(WAY1 - WAY0 - 0.02, WAYTOP - 0.02), Matrix.Translation(spot(BX1 - 0.045, WAY0 + 0.010)) @ turn(z=85), part='Door')  # open, right back to the wall
    far, right = looks_out(BZ1, BX0, BX1), looks_left(BX1, BZ0, BZ1)
    for frame, x, z, kind in ((far[0], far[1] - 0.70, 0.30, 'socket'), (right[0], BZ1 - PLAN['switches']['Bed'][1], PLAN['switches']['Bed'][2], 'switch')): plate(m, frame @ move(0, -0.013 if z < 0.8 else 0, 0), x, z, kind)
    vent(m, far[0] @ move(0, -0.013, 0), far[1] - 1.45, 0.24)


def Lamp(m):
    q = Vector((0, 0, BTALL)); m.lathe([(0.215, 0), (0.215, 0.006), (0.200, 0.014), (0.185, 0.010), (0.150, 0.010), (0.140, 0.020), (0.120, 0.024), (0.105, 0.016), (0.070, 0.018), (0.055, 0.028), (0, 0.030)], 'Plaster', WOOD, c=q, rot=(180, 0, 0), seg=48)
    for k in range(16): m.ball(q + turn(z=22.5 * k) @ Vector((0.168, 0, -0.012)), 0.013, 'Plaster', WOOD, seg=8)
    y = BULB[1]; c = Vector((0, 0, 0)); m.lathe([(0.045, 0), (0.045, 0.010), (0.012, 0.024), (0, 0.024)], 'Plastic', WHITEWARE, c=c + Vector((0, 0, BTALL - 0.028)), rot=(180, 0, 0), seg=24); m.tube([c + Vector((0, 0, BTALL - 0.02)), c + Vector((0, 0, y + 0.10))], 0.0035, 'Plastic', INK, seg=8)
    m.cyl(c + Vector((0, 0, y + 0.075)), 0.018, 0.055, 'Plastic', INK, seg=16, bevel=0.004); m.lathe([(0, -0.052), (0.018, -0.048), (0.032, -0.032), (0.036, -0.012), (0.030, 0.012), (0.018, 0.034), (0.015, 0.050)], 'Glow', '#ffe0ae', c=c + Vector((0, 0, y)), seg=24, caps=False, alpha=0.0)


def Closet(m):
    import hall
    keep, m.place = m.place, turn(z=90) @ Matrix.Translation(-spot(BX0, (CZ0 + CZ1) / 2)); hall.Closet(m, block); m.place = keep


def around(m, half, top):
    """Dark wood round a hole in the wall, with a block at each corner."""
    for s in (-1, 1): m.box((s * (half + 0.034), -0.008, top / 2), (0.076, 0.028, top), 'Panel', TIMBER, bevel=0.007); m.box((s * (half + 0.034), -0.012, top + 0.036), (0.088, 0.036, 0.088), 'Panel', TIMBER, bevel=0.006); m.box((s * (half + 0.034), -0.014, 0.075), (0.084, 0.034, 0.150), 'Panel', TIMBER, bevel=0.006); m.lathe([(0.026, 0), (0.026, 0.004), (0.018, 0.008), (0.012, 0.004), (0, 0.007)], 'Panel', TIMBER, c=(s * (half + 0.034), -0.029, top + 0.036), rot=(90, 0, 0), seg=24)
    m.box((0, -0.008, top + 0.036), (2 * half, 0.028, 0.076), 'Panel', TIMBER, bevel=0.007)


def sheet(m, a, b, z0, z1, mat, col, **k):
    """A plain upright wall from a to b, seen with a on the left."""
    m.quad([(a[0], a[1], z0), (b[0], b[1], z0), (b[0], b[1], z1), (a[0], a[1], z1)], mat, col, **k)


def boards(m, a, b, z0, z1, n):
    """Upright boards from a to b, with grooves in between."""
    a, b = Vector((*a, 0)), Vector((*b, 0)); w = (b - a) / n; out = Vector((w.y, -w.x, 0)).normalized()
    for k in range(n): p = a + w * (k + 0.5) + out * 0.003; keep, m.place = m.place, m.place @ Matrix.Translation(p) @ Matrix.Rotation(math.atan2(w.y, w.x), 4, 'Z'); m.box((0, 0, (z0 + z1) / 2), (w.length - 0.003, 0.010, z1 - z0), 'Paint', FIELD, bevel=0.0025, seg=1); m.place = keep


def window(m, a, b, z0, z1, panes=(2, 3)):
    """A window from a to b: glass, with what's outside behind it, bars, a frame, and a catch."""
    a, b = Vector((*a, 0)), Vector((*b, 0)); w = (b - a).length; keep, m.place = m.place, m.place @ Matrix.Translation((a + b) / 2) @ Matrix.Rotation(math.atan2((b - a).y, (b - a).x), 4, 'Z')
    m.quad([(-w / 2, 0, z0), (w / 2, 0, z0), (w / 2, 0, z1), (-w / 2, 0, z1)], 'Pane', (1, 1, 1), alpha=1.0)
    for s in (-1, 1): m.box((s * (w / 2 - 0.024), -0.014, (z0 + z1) / 2), (0.048, 0.034, z1 - z0), 'Panel', TIMBER, bevel=0.005)
    for z in (z0 + 0.026, z1 - 0.026): m.box((0, -0.014, z), (w, 0.034, 0.052), 'Panel', TIMBER, bevel=0.005)
    for i in range(1, panes[0]): m.box((-w / 2 + w * i / panes[0], -0.010, (z0 + z1) / 2), (0.018, 0.022, z1 - z0 - 0.08), 'Panel', TIMBER, bevel=0.004)
    for j in range(1, panes[1]): m.box((0, -0.010, z0 + (z1 - z0) * j / panes[1]), (w - 0.08, 0.022, 0.018), 'Panel', TIMBER, bevel=0.004)
    m.place = keep


def curtain(m, x0, x1, y, z0, z1, col, seed, tie=None, trim=None):
    """Hangs in folds. tie: from which height it's gathered to one side: (how high, towards which x)."""
    r = random.Random(seed); n = 34; f = [r.uniform(0.7, 1.3) for _ in range(6)]
    def at_(u, v):
        z = z1 + (z0 - z1) * v; x = x0 + (x1 - x0) * u; k = 1.0
        if tie: g = math.exp(-((z - tie[0]) / (0.16 if z > tie[0] else 0.42)) ** 2) * 0.72 if z < tie[0] else math.exp(-((z - tie[0]) / 0.50) ** 2) * 0.72; x += (tie[1] - x) * g; k = 1 - 0.35 * g
        return x, y + k * 0.017 * math.sin(u * 40 * f[0] + f[1]) * (0.75 + 0.25 * v) + 0.006 * math.sin(u * 17 + v * 3 * f[2]), z
    smooth_grid(m, 60, n, lambda u, v: at_(u, 1 - v), 'Cloth', col, thick=0.003)
    if tie: x, _, z = at_(0.5, (tie[0] - z1) / (z0 - z1)); m.ring((tie[1] + (x - tie[1]) * 0.6, y, tie[0]), 0.052 + abs(x1 - x0) * 0.03, 0.011, 'Cloth', trim or shade(col, 0.7), seg=26, rot=(8, 6, 0))


def rod(m, x0, x1, y, z):
    m.tube([(x0, y, z), (x1, y, z)], 0.009, 'Steel', BRASS, seg=12)
    for x in (x0, x1): m.ball((x, y, z), 0.017, 'Steel', BRASS, seg=14)
    n = 14
    for k in range(n): x = x0 + (x1 - x0) * ((k % 7) / 6 * 0.17 + 0.02 + (0.79 if k > 6 else 0)); m.ring((x, y, z), 0.0145, 0.0022, 'Steel', BRASS, rot=(0, 90, 0), seg=18, sides=6)


def books(m, x0, x1, y, z, deep, seed, tall=0.21, lean=True):
    """A row of them, with their backs to whoever looks in."""
    r = random.Random(seed); x = x0
    while x < x1 - 0.012:
        w = r.uniform(0.014, 0.040); h = tall * r.uniform(0.70, 1.0); d = deep * r.uniform(0.80, 1.0); col = r.choice(('#8a2f2a', '#24324f', '#2f6b4a', '#c98a2e', '#5b3a78', '#e8dfc8', '#1f6f86', '#b5533a', '#3a3a42', '#d9b98a'))
        if x + w > x1: break
        if lean and x1 - x < 0.09: m.box((x + 0.035, y + d / 2, z + h / 2 - 0.004), (w, d, h), 'Paint', col, bevel=0.003, rot=(0, -14, 0)); break
        m.box((x + w / 2, y + d / 2, z + h / 2), (w - 0.001, d, h), 'Paint', col, bevel=0.003)
        gilt = r.choice((BRASS, '#e8dfc8', '#e8dfc8'))
        for q in ((0.14, 0.82) if r.random() < 0.6 else (0.5,)): m.box((x + w / 2, y - 0.0004, z + h * q), (w * 0.82, 0.0012, 0.006 if q != 0.5 else h * 0.34), 'Paint', gilt)
        x += w


def seat(m, half, y0, y1, z, col, trim, drawers):
    """A bench across the hole: boards, drawers, and a thick cushion."""
    m.box((0, (y0 + y1) / 2, z - 0.014), (2 * half, y1 - y0, 0.028), 'Panel', PINE, bevel=0.004); m.box((0, y0 + 0.010, (z - 0.028) / 2), (2 * half, 0.020, z - 0.028), 'Paint', WOOD); m.box((0, y0 - 0.004, 0.045), (2 * half, 0.016, 0.090), 'Paint', FIELD, bevel=0.003)
    w = 2 * half / drawers
    for k in range(drawers): x = -half + w * (k + 0.5); m.box((x, y0 - 0.004, 0.24 if z > 0.4 else 0.215), (w - 0.040, 0.018, z - 0.17), 'Paint', FIELD, bevel=0.005); m.box((x, y0 - 0.0135, 0.24 if z > 0.4 else 0.215), (w - 0.110, 0.004, z - 0.24), 'Paint', WOOD, bevel=0.0015, seg=1); m.lathe([(0.016, 0), (0.016, 0.003), (0.007, 0.007), (0.007, 0.016), (0.016, 0.024), (0.013, 0.030), (0, 0.032)], 'Steel', BRASS, c=(x, y0 - 0.015, 0.24 if z > 0.4 else 0.215), rot=(90, 0, 0), seg=18)


def WindowNook(m):
    """A bay with three windows, a bench along them, and too many cushions."""
    H, T, z = 0.67, 2.0, 0.44; P = [(-H, 0), (-H, 0.22), (-0.40, 0.62), (0.40, 0.62), (H, 0.22), (H, 0)]; sill, up = 0.68, 1.86; cream = '#ddd3bd'
    around(m, H, T); m.slab([(x, y) for x, y in P], 0.02, 'Plaster', CEILING, m=move(0, 0, T)); m.slab([(x, y) for x, y in P], 0.028, 'Panel', PINE, m=move(0, 0, z - 0.028))
    for a, b in ((P[0], P[1]), (P[4], P[5])): boards(m, a, b, z, T, 3)
    for a, b, n, bars in ((P[1], P[2], 5, (2, 3)), (P[2], P[3], 9, (3, 3)), (P[3], P[4], 5, (2, 3))):
        boards(m, a, b, z, sill, n); sheet(m, a, b, up, T, 'Paint', cream); window(m, a, b, sill, up, bars)
        d = Vector((b[0] - a[0], b[1] - a[1], 0)); mid = Vector(((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, 0)); mm = m.place; m.place = mm @ Matrix.Translation(mid) @ Matrix.Rotation(math.atan2(d.y, d.x), 4, 'Z'); m.box((0, -0.030, sill - 0.008), (d.length + 0.010, 0.085, 0.024), 'Panel', TIMBER, bevel=0.006); m.box((0, -0.012, up + 0.034), (d.length, 0.030, 0.070), 'Panel', TIMBER, bevel=0.006); m.place = mm
    seat(m, H, 0.012, 0.030, z, None, None, 3)
    # The cushion follows the bay.
    c = [(-H + 0.012, 0.030), (H - 0.012, 0.030), (H - 0.012, 0.215), (0.392, 0.575), (-0.392, 0.575), (-H + 0.012, 0.215)]; m.slab(c, 0.078, 'Cloth', '#3f6f8f', m=move(0, 0, z), bevel=0.022)
    for h in (0.010, 0.068): m.tube([Vector((x * 0.998, y, z + h)) for x, y in c + c[:1]], 0.0052, 'Cloth', '#e8dfc8', seg=7, caps=False)
    for k in range(4): m.lathe([(0.013, 0), (0.010, 0.005), (0, 0.007)], 'Cloth', '#e8dfc8', c=(-0.42 + 0.28 * k, 0.30, z + 0.076), seg=14)
    s = z + 0.078
    pillow(m, (-0.50, 0.235, s + 0.165), 0.36, 0.36, 0.15, '#e0a93a', '#c0392f', rot=(74, 0, 46)); pillow(m, (-0.34, 0.275, s + 0.140), 0.30, 0.30, 0.13, '#c0392f', '#e8dfc8', rot=(66, 8, 30), stripes='#e8dfc8'); pillow(m, (0.51, 0.235, s + 0.165), 0.36, 0.36, 0.15, '#2f8f86', '#e8dfc8', rot=(74, 0, -46)); pillow(m, (0.33, 0.345, s + 0.120), 0.40, 0.26, 0.12, '#e8dfc8', '#3f6f8f', rot=(64, 0, -16))
    # A book left open, a mug on the sill, and a cactus that has seen things.
    q = m.place; m.place = q @ at((0.02, 0.17, s + 0.004), (0, 0, 14))
    for x in (-1, 1): m.box((x * 0.056, 0, 0.007), (0.110, 0.158, 0.010), 'Paint', '#f4efe2', bevel=0.002, rot=(0, x * -4, 0)); m.box((x * 0.058, 0, 0.0015), (0.116, 0.166, 0.003), 'Paint', '#8a2f2a', bevel=0.001, seg=1); [m.box((x * 0.056, 0.058 - 0.012 * k, 0.0128 + 0.0002 * k), (0.084 if k % 4 != 3 else 0.05, 0.0024, 0.0006), 'Paint', '#8f8a80', rot=(0, x * -4, 0)) for k in range(10)]
    m.place = q; m.lathe([(0.030, 0), (0.034, 0.006), (0.034, 0.078), (0.031, 0.080), (0.030, 0.076), (0.029, 0.010), (0, 0.008)], 'Gloss', '#e8b02a', c=(-0.17, 0.578, sill + 0.004), seg=30); m.ring((-0.17 - 0.040, 0.578, sill + 0.044), 0.020, 0.0052, 'Gloss', '#e8b02a', rot=(90, 0, 0), seg=20)
    m.lathe([(0.026, 0), (0.036, 0.050), (0.040, 0.052), (0.040, 0.064), (0.034, 0.064), (0, 0.058)], 'Paint', '#b5533a', c=(0.23, 0.575, sill + 0.004), seg=26); m.lathe([(0.018, 0), (0.027, 0.025), (0.028, 0.070), (0.020, 0.100), (0, 0.112)], 'Cloth', '#4c7f3f', c=(0.23, 0.575, sill + 0.060), seg=16, wave=lambda a, t: 1 + 0.10 * math.cos(8 * a)); m.lathe([(0, 0), (0.012, 0.006), (0.009, 0.014), (0, 0.016)], 'Cloth', PINK, c=(0.23, 0.575, sill + 0.168), seg=12)
    # Curtains, held back.
    rod(m, -H + 0.015, H - 0.015, 0.055, 1.925)
    for t in (-1, 1): curtain(m, t * (H - 0.035), t * 0.36, 0.055, z + 0.10, 1.915, '#b5432f', 5 + t, tie=(1.12, t * (H - 0.060)), trim=BRASS)
    m.lathe([(0.05, 0), (0.05, 0.006), (0.012, 0.012)], 'Steel', BRASS, c=(0, 0.30, T - 0.001), rot=(180, 0, 0), seg=24); m.tube([(0, 0.30, T - 0.01), (0, 0.30, T - 0.10)], 0.0028, 'Steel', BRASS, seg=8); star(m, (0, 0.30, T - 0.185), 0.088)


def star(m, c, r):
    """A paper star with a light in it."""
    bm = bmesh.new(); top = bm.verts.new((0, 0.036, 0)); low = bm.verts.new((0, -0.036, 0)); ring = [bm.verts.new((r * (1 if k % 2 == 0 else 0.45) * math.sin(math.pi * k / 5), 0, r * (1 if k % 2 == 0 else 0.45) * math.cos(math.pi * k / 5))) for k in range(10)]
    for k in range(10): bm.faces.new((ring[k], ring[(k + 1) % 10], top)); bm.faces.new((ring[(k + 1) % 10], ring[k], low))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, 'Glow', '#d99a4a', at(c), smooth=1)


def ReadingNook(m):
    """A bed for one, between bookshelves."""
    H, T, D, z = 0.45, 2.0, 0.60, 0.40; night = '#2f4a5f'; around(m, H, T)
    for a, b in (((-H, 0), (-H, D)), ((H, D), (H, 0))): sheet(m, a, b, 0, T, 'Paint', night)
    sheet(m, (-H, D), (H, D), 0, T, 'Paint', night); m.quad([(-H, 0, T), (-H, D, T), (H, D, T), (H, 0, T)], 'Paint', night)
    for s in (-1, 1): m.box((s * (H - 0.012), 0.012, T / 2), (0.026, 0.040, T), 'Panel', TIMBER, bevel=0.004)
    seat(m, H, 0.012, D, z, None, None, 2)
    m.slab([(x, y + D / 2 + 0.010) for x, y in rounded(2 * H - 0.020, D - 0.036, 0.05, 6)], 0.095, 'Cloth', '#d9b25a', m=move(0, 0, z), bevel=0.028); s = z + 0.095
    for h in (0.014, 0.082): e = [(x, y + D / 2 + 0.010, z + h) for x, y in rounded(2 * H - 0.022, D - 0.038, 0.05, 6)]; m.tube(e + e[:1], 0.005, 'Cloth', '#8a2f2a', seg=7, caps=False)
    pillow(m, (-0.30, 0.36, s + 0.165), 0.36, 0.36, 0.15, '#8a2f2a', '#d9b25a', rot=(74, 0, 52)); pillow(m, (-0.10, 0.44, s + 0.145), 0.34, 0.30, 0.13, '#e8dfc8', '#2f4a5f', rot=(70, 0, 8), stripes='#7f9db0'); pillow(m, (0.24, 0.45, s + 0.110), 0.30, 0.22, 0.11, '#2f8f86', '#e8dfc8', rot=(68, 0, -12))
    props.draped(m, 0.27, [(0.30, s + 0.012), (0.10, s + 0.012), (0.004, s - 0.004), (-0.012, s - 0.10), (-0.014, s - 0.21)], lambda t: 0.30, '#c0563f', seed=4)
    # Three shelves across the back, and little ones on the right.
    for k, (h, tall) in enumerate(((1.06, 0.20), (1.34, 0.23), (1.66, 0.22))):
        m.box((0, D - 0.090, h), (2 * H, 0.180, 0.022), 'Panel', PINE, bevel=0.003); y = D - 0.165
        if k == 0: books(m, -H + 0.02, 0.10, y, h + 0.011, 0.14, 11, tall); m.lathe([(0.028, 0), (0.040, 0.030), (0.040, 0.060), (0.026, 0.088), (0.022, 0.110), (0.027, 0.114)], 'Gloss', TEAL, c=(0.21, D - 0.10, h + 0.011), seg=28); [m.tube([(0.21, D - 0.10, h + 0.10), (0.21 + 0.03 * math.cos(a), D - 0.10 + 0.02 * math.sin(a), h + 0.17), (0.21 + 0.075 * math.cos(a), D - 0.10 + 0.05 * math.sin(a), h + 0.20 + 0.02 * math.sin(a * 3))], [0.0016, 0.004, 0.0008], 'Cloth', '#4c7f3f', seg=6, flat=0.5, smooth_path=4) for a in (0.3, 1.4, 2.6, 3.7, 4.6, 5.6)]
        elif k == 1: books(m, -H + 0.02, -0.16, y, h + 0.011, 0.14, 23, tall); globe(m, (-0.055, D - 0.095, h + 0.011)); books(m, 0.06, H - 0.02, y, h + 0.011, 0.14, 31, tall)
        else: books(m, -0.20, H - 0.02, y, h + 0.011, 0.14, 47, tall); [m.box((-0.33, D - 0.09, h + 0.026 + 0.031 * q), (0.17 - 0.012 * q, 0.12, 0.029), 'Paint', c, bevel=0.003, rot=(0, 0, 5 * (q - 1))) for q, c in enumerate(('#5b3a78', '#c98a2e', '#1f6f86'))]
    # A brass lamp on an arm.
    m.lathe([(0.034, 0), (0.034, 0.006), (0.012, 0.012), (0, 0.013)], 'Steel', BRASS, c=(-H, 0.22, 1.30), rot=(0, 90, 0), seg=22); m.tube([(-H + 0.01, 0.22, 1.30), (-H + 0.075, 0.215, 1.315), (-H + 0.105, 0.210, 1.345), (-H + 0.135, 0.205, 1.315)], 0.0055, 'Steel', BRASS, seg=10, smooth_path=6); c = Vector((-H + 0.140, 0.204, 1.300))
    m.lathe([(0.014, 0.012), (0.020, 0.0), (0.052, -0.066), (0.050, -0.066), (0.017, -0.002), (0.012, 0.0)], 'Steel', BRASS, c=c, rot=(0, -12, 0), seg=30, caps=False); m.ball(c + Vector((-0.010, 0, -0.046)), 0.021, 'Glow', '#ffd28a', seg=18)
    # Lights along the top.
    path = [Vector((-H + 0.02 + (2 * H - 0.04) * u, 0.045, T - 0.030 - 0.050 * math.sin(math.pi * ((u * 3) % 1)))) for u in (k / 48 for k in range(49))]; m.tube(path, 0.0020, 'Plastic', '#2c4a33', seg=5)
    for k in range(2, 48, 4): m.ball(path[k] + Vector((0, 0, -0.012)), (0.007, 0.007, 0.011), 'Glow', ('#ffcf7a', '#ff9a6a', '#ffe6b0')[k // 4 % 3], seg=10)


def globe(m, c):
    c = Vector(c); m.lathe([(0.042, 0), (0.042, 0.006), (0.012, 0.014), (0.007, 0.040), (0, 0.041)], 'Panel', WALNUT, c=c, seg=26); q = c + Vector((0, 0, 0.105)); since = props.count(m, 'Gloss'); m.ball(q, 0.062, 'Gloss', '#2c6aa6', seg=30)
    r = random.Random(3); lands = [(Vector((r.gauss(0, 1), r.gauss(0, 1), r.gauss(0, 0.7))).normalized(), r.uniform(0.35, 0.62)) for _ in range(9)]; mine = m.place.inverted()
    props.repaint(m, 'Gloss', since, lambda p, mid, col: rgb('#6fa04a') if any(((mine @ mid) - q).normalized().angle(d) < a for d, a in lands) else col)
    m.ring(q, 0.068, 0.0026, 'Steel', BRASS, rot=(90, 0, 0), seg=40, sides=8, arc=360)


def RoundWindow(m):
    """Like on a ship."""
    zc, r = 1.45, 0.30; ring = lambda R, y: [(R * math.cos(a), y, zc + R * math.sin(a)) for a in (math.tau * k / 48 for k in range(48))]
    m.lathe([(0.300, -0.10), (0.300, 0.012), (0.312, 0.030), (0.336, 0.036), (0.392, 0.036), (0.420, 0.028), (0.430, 0.010), (0.430, -0.004)], 'Panel', PINE, c=(0, 0, zc), rot=(90, 0, 0), seg=64, caps=False, smooth=40)
    m.lathe([(0.300, 0.034), (0.306, 0.046), (0.318, 0.046), (0.324, 0.034)], 'Steel', BRASS, c=(0, 0, zc), rot=(90, 0, 0), seg=64, caps=False)
    for k in range(12): a = math.tau * (k + 0.5) / 12; m.ball((0.372 * math.cos(a), -0.036, zc + 0.372 * math.sin(a)), (0.0095, 0.0055, 0.0095), 'Steel', BRASS, seg=12)
    bm = bmesh.new(); bm.faces.new([bm.verts.new(p) for p in ring(r, 0.085)]); bm.normal_update()
    if bm.faces[:][0].normal.y > 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
    m.add(bm, 'Pane', (1, 1, 1), smooth=1, alpha=1.0)
    m.ring((0, 0.070, zc), r - 0.012, 0.014, 'Steel', BRASS, rot=(90, 0, 0), seg=60, sides=10)
    for a in (0, 90): m.box((0, 0.072, zc), (2 * r - 0.03, 0.018, 0.016), 'Panel', TIMBER, bevel=0.004, rot=(0, a, 0))
    # It opens, if you're strong: a hinge, two wing nuts, and a cord to hang things on.
    m.box((-0.306, -0.046, zc), (0.042, 0.018, 0.090), 'Steel', BRASS, bevel=0.004); m.cyl((-0.324, -0.056, zc), 0.0075, 0.098, 'Steel', BRASS, seg=14)
    for s in (-1, 1): q = Vector((0.312 * math.cos(s * 0.5), -0.050, zc + 0.312 * math.sin(s * 0.5))); m.cyl(q, 0.010, 0.022, 'Steel', BRASS, rot=(90, 0, 0), seg=14); m.box(q + Vector((0, -0.014, 0)), (0.048, 0.006, 0.014), 'Steel', BRASS, bevel=0.0025, rot=(0, 35 * s, 0))
    # A little shelf under it, with a ship in a bottle.
    m.box((0, -0.052, zc - 0.400), (0.40, 0.104, 0.018), 'Panel', PINE, bevel=0.004)
    for s in (-1, 1): m.slab([(0, 0), (0.080, 0), (0.060, -0.022), (0.020, -0.040), (0, -0.078)], 0.014, 'Panel', PINE, m=at((s * 0.15 + 0.007, -0.002, zc - 0.409), (90, 0, -90)), bevel=0.002)
    b = Vector((0.0, -0.056, zc - 0.391 + 0.034)); m.tube([b + Vector((-0.085, 0, 0)), b + Vector((-0.080, 0, 0))], 0.030, 'Gloss', '#9ec7c9', seg=26); m.ring(b + Vector((0.045, 0, 0)), 0.030, 0.0016, 'Gloss', '#9ec7c9', rot=(0, 90, 0), seg=26, sides=6)
    for a in range(0, 360, 30): m.tube([b + Vector((-0.080, 0.031 * math.cos(math.radians(a)), 0.031 * math.sin(math.radians(a)))), b + Vector((0.045, 0.031 * math.cos(math.radians(a)), 0.031 * math.sin(math.radians(a)))), b + Vector((0.075, 0.013 * math.cos(math.radians(a)), 0.013 * math.sin(math.radians(a)))), b + Vector((0.105, 0.012 * math.cos(math.radians(a)), 0.012 * math.sin(math.radians(a))))], 0.0007, 'Gloss', '#d4ecec', seg=4, smooth_path=3)
    m.cyl(b + Vector((0.112, 0, 0)), 0.010, 0.022, 'Cloth', '#b98650', rot=(0, 90, 0), seg=14); m.box(b + Vector((-0.015, 0, -0.019)), (0.115, 0.038, 0.012), 'Gloss', '#2c6aa6', bevel=0.004); m.slab([(-0.040, 0.010), (0.038, 0.010), (0.030, 0), (-0.032, 0)], 0.012, 'Panel', WALNUT, m=at(b + Vector((-0.016, 0.006, -0.014)), (90, 0, 0)), bevel=0.002)
    for x, h in ((-0.034, 0.020), (-0.014, 0.027), (0.004, 0.020)): m.tube([b + Vector((x, 0, -0.006)), b + Vector((x, 0, h))], 0.0007, 'Panel', WALNUT, seg=5); m.box(b + Vector((x + 0.002, 0, h * 0.42)), (0.0016, 0.024, h * 0.66), 'Cloth', '#f2eee4', bevel=0.0005, seg=1)
    for s in (-1, 1): m.box(b + Vector((s * 0.045 - 0.015, 0, -0.030)), (0.010, 0.050, 0.014), 'Panel', WALNUT, bevel=0.002)


ALL = [Door, Lamp, Closet, WindowNook, ReadingNook, RoundWindow]


def Bedroom():
    m = Model('Bedroom')
    for f in ALL: m.part = f.__name__; f(m); print(f'{m.part:14} {sum(len(q) - 2 for (p, _), b in m.bins.items() if p == m.part for q in b["f"]):6} triangles', flush=True)
    m.part = 'Body'; return m


if __name__ == '__main__':
    for f in [f for f in ALL if f.__name__ in sys.argv[1:] or len(sys.argv) < 2 and f not in (Door, Lamp)]:
        kit.clear(); m = Model('Bedroom'); m.part = f.__name__; f(m); x0, x1, z0, z1 = HOLES[m.part]
        for a, b, c, d in ((-1.2, x0, 0, 2.4), (x1, 1.2, 0, 2.4), (x0, x1, z1, 2.4), (x0, x1, 0, z0)):  # the wall
            if d > c: m.quad([(a, 0, c), (b, 0, c), (b, 0, d), (a, 0, d)], 'Plaster', BARE)
        m.quad([(-1.2, -1.2, 0), (1.2, -1.2, 0), (1.2, 0, 0), (-1.2, 0, 0)], 'Carpet', NEUTRAL); _, o = m.objects(); kit.picture(os.path.join(WORK, m.part + '.png'), o, (700, 800), view=(0.35, -1, 0.18), samples=20)
