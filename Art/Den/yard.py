"""The backyard behind the sliding door, on the same evening as in outside.py. It's a place of its own: the game only loads it while you're out there (GameManager.DenYard.cs).

    python3 yard.py build     the yard with its light-map coordinates  -> work/yard.blend, Yard.fbx and YardPlants.fbx
    python3 yard.py light     the light on it                           -> YardLight.png  (coded as light.py does)
    python3 yard.py air       the same for whatever moves                 -> DenYard.cginc
    python3 yard.py garden    what you see of it through the glass from inside -> Garden.png
    python3 yard.py look      a picture of it as the game shows it, into work/

Where everything stands is in Floor.cs (YardThings). Parts: 'YardNear' is the fence that the camera looks over. What's in YardPlants.fbx gets no light of its own: the shader lights it like
whatever moves, since thousands of leaves would take up the whole light map.
"""
import math, random, time
from base import *
import bake, props
from lounge import puff, small
from stored import plant, stored

LEFT, END, NEAR, FAR, DOOR_Z, DOOR_W, DOOR_H, PAVED, PAVED0, PAVED1 = PLAN['yard']
T = PLAN['outdoors']; WALL = LEFT - 0.09; EAVE = 2.72
SIZE, TOP, GAIN, LOUD = 1024, 6.0, 8.0, 4.5  # LOUD: how much brighter the game shows it
BLEND = os.path.join(WORK, 'yard.blend')
DARK = ('Glow', 'Screen', 'Shade', 'Pane')
SIDING, TRIM, CEDAR, GRASS = '#8d9a8a', '#e9e2d0', '#9a734c', '#4d7a35'
POST = 8.3, FAR - 0.09  # what the lights hang from, at the fence
PEAK = T['Shed'][0] - 0.98, T['Shed'][1], 2.36  # and the shed


def block(m, x0, x1, y0, y1, z0, z1, mat, col, **k): m.box((-(x0 + x1) / 2, -(z0 + z1) / 2, (y0 + y1) / 2), (abs(x1 - x0), abs(z1 - z0), abs(y1 - y0)), mat, col, **k)


def Ground():
    m = Model('Ground'); m.part = 'Ground'; r = random.Random(4)
    def lawn(x0, x1, z0, z1, n): m.quad([spot(x1, z0, -0.012), spot(x0, z0, -0.012), spot(x0, z1, -0.012), spot(x1, z1, -0.012)][::-1], 'Cloth', GRASS, cuts=n * 4)
    lawn(PAVED, END + 0.2, NEAR - 0.2, FAR + 0.2, 6); lawn(WALL, PAVED, NEAR - 0.2, PAVED0, 4); lawn(WALL, PAVED, PAVED1, FAR + 0.2, 4)
    # The neighbours', over the fence: grass in the dark, and their bushes.
    for x0, x1, z0, z1 in ((END + 0.2, END + 14, NEAR - 6, FAR + 18), (WALL - 8, END + 0.2, FAR + 0.2, FAR + 18)): m.quad([spot(x1, z0, -0.03), spot(x0, z0, -0.03), spot(x0, z1, -0.03), spot(x1, z1, -0.03)][::-1], 'Cloth', shade(GRASS, 0.6), cuts=8)
    b = random.Random(9)
    for i in range(26): q = b.uniform(0.45, 0.95); x, z = (END + b.uniform(1.4, 6), b.uniform(NEAR, FAR + 5)) if i % 2 else (b.uniform(WALL - 2, END + 2), FAR + b.uniform(1.4, 6)); m.ball(spot(x, z, q * 0.6), (q, q * b.uniform(0.8, 1.2), q * 0.9), 'Cloth', shade('#2c4a26', b.uniform(0.7, 1.1)), seg=10)
    m.quad([spot(PAVED, PAVED0, -0.022), spot(WALL, PAVED0, -0.022), spot(WALL, PAVED1, -0.022), spot(PAVED, PAVED1, -0.022)][::-1], 'Stone', '#5c5348')
    x, row = WALL + 0.02, 0
    while x < PAVED - 0.24:  # flags, each row shifted by half a one
        z = PAVED0 + 0.13 - (0.26 if row % 2 else 0)
        while z < PAVED1 - 0.13:
            a, b = max(z, PAVED0 + 0.12), min(z + 0.52, PAVED1 - 0.12)
            if b - a > 0.05: block(m, x + 0.006, x + 0.394, -0.05, r.uniform(-0.004, 0.001), a + 0.006, b - 0.006, 'Stone', shade(r.choice(['#a39684', '#968a7b', '#b0a290', '#8f8578', '#a08d78']), r.uniform(0.92, 1.08)), bevel=0.008, seg=1)
            z += 0.52
        x += 0.40; row += 1
    for i in range(int((PAVED1 - PAVED0) / 0.105)): z = PAVED0 + 0.05 + i * 0.105; block(m, PAVED - 0.21, PAVED, -0.05, 0.004, z - 0.048, z + 0.048, 'Stone', shade('#9a4a34', r.uniform(0.85, 1.12)), bevel=0.006, seg=1)
    for z in (PAVED0 + 0.055, PAVED1 - 0.055):
        for i in range(int((PAVED - WALL - 0.22) / 0.21)): x = WALL + 0.12 + i * 0.21; block(m, x - 0.1, x + 0.1, -0.05, 0.004, z - 0.05, z + 0.05, 'Stone', shade('#9a4a34', r.uniform(0.85, 1.12)), bevel=0.006, seg=1)
    # Stepping stones to the shed.
    for i in range(6): t = (i + 0.6) / 6; m.cyl(spot(PAVED + 0.2 + 1.9 * t, -1.55 - 1.65 * t + 0.10 * math.sin(i * 2), -0.018), 0.21 + 0.03 * (i % 3), 0.035, 'Stone', shade('#8f8a80', 0.9 + 0.05 * (i % 4)), seg=11, bevel=0.01)
    # Beds along the fence, with an edge of bricks.
    for x0, x1, z0, z1 in ((8.7, 9.7, FAR - 0.32, FAR), (5.1, 7.9, FAR - 0.30, FAR), (END - 0.30, END, -1.9, 1.7)): block(m, x0, x1, -0.03, 0.03, z0, z1, 'Cloth', '#4a3324', bevel=0.02)
    return m


def fence(m, a, b, seed):
    """Boards with their corners cut off, from one place to another on the plan, seen from their right as you go along."""
    r = random.Random(seed); (x0, z0), (x1, z1) = a, b; far = math.hypot(x1 - x0, z1 - z0); way = math.degrees(math.atan2(z0 - z1, x0 - x1)); keep, m.place = m.place, m.place @ Matrix.Translation(spot(x0, z0)) @ turn(z=way)
    n = round(far / 0.148); w = far / n
    for i in range(n):
        h = 1.84 + r.uniform(-0.012, 0.012); c = shade(CEDAR, r.uniform(0.80, 1.12)); q = w / 2 - 0.004
        m.slab([(-q, 0.03), (q, 0.03), (q, h - 0.045), (q - 0.035, h), (-q + 0.035, h), (-q, h - 0.045)], 0.020, 'Panel', c, m=move((i + 0.5) * w, 0.010 + r.uniform(0, 0.003), 0) @ turn(x=90), bevel=0.003)
    for h in (0.32, 1.02, 1.60): m.box((far / 2, 0.045, h), (far, 0.045, 0.085), 'Panel', shade(CEDAR, 0.8), bevel=0.004)
    for i in range(int(far / 2.2) + 1): x = min(far - 0.04, 0.04 + i * far / int(far / 2.2)); m.box((x, 0.06, 0.96), (0.09, 0.09, 1.92), 'Panel', shade(CEDAR, 0.74), bevel=0.006); m.box((x, 0.06, 1.935), (0.115, 0.115, 0.03), 'Panel', shade(CEDAR, 0.68), bevel=0.008)
    m.place = keep


def House():
    """The side of the house with the sliding door, a lit window on either side of it, and what you see of the living room."""
    m = Model('House'); z0, z1 = NEAR - 0.35, FAR + 0.35; a, b = DOOR_Z - DOOR_W / 2, DOOR_Z + DOOR_W / 2; windows = ((-3.35, 0.95, 1.05, 2.05), (4.05, 0.95, 1.05, 2.05))
    holes = [(a, b, 0, DOOR_H)] + [(z - w / 2, z + w / 2, lo, hi) for z, w, lo, hi in windows]
    for k in range(int(EAVE / 0.135) + 1):  # clapboards
        y = 0.12 + k * 0.135
        if y > EAVE: break
        cuts = [z0] + [q for h in sorted(holes) if h[2] < y + 0.07 < h[3] for q in h[:2]] + [z1]
        for p, q in zip(cuts[::2], cuts[1::2]): m.box((-(WALL - 0.008), -(p + q) / 2, y + 0.068), (0.016, q - p, 0.140), 'Paint', shade(SIDING, 0.97 + 0.03 * (k * 5 % 3)), bevel=0.002, seg=1, rot=(0, 5, 0))
    block(m, WALL - 0.12, WALL + 0.012, -0.05, 0.13, z0, a, 'Stone', '#7d756a', bevel=0.006); block(m, WALL - 0.12, WALL + 0.012, -0.05, 0.13, b, z1, 'Stone', '#7d756a', bevel=0.006)
    m.quad([spot(WALL - 0.05, z0, 0), spot(-6, z0, 0), spot(-6, z0, EAVE), spot(WALL - 0.05, z0, EAVE)][::-1], 'Paint', SIDING)  # round the corner
    # Eave, gutter, downpipe and roof.
    block(m, WALL - 0.1, WALL + 0.42, EAVE, EAVE + 0.02, z0 - 0.2, z1 + 0.2, 'Paint', TRIM); block(m, WALL + 0.40, WALL + 0.425, EAVE - 0.02, EAVE + 0.16, z0 - 0.2, z1 + 0.2, 'Paint', TRIM, bevel=0.004)
    m.tube([spot(WALL + 0.48, z0 - 0.2, EAVE + 0.10), spot(WALL + 0.48, z1 + 0.2, EAVE + 0.10)], 0.052, 'Paint', '#d9d2c0', seg=12); m.tube([spot(WALL + 0.48, NEAR + 0.12, EAVE + 0.06), spot(WALL + 0.08, NEAR + 0.12, EAVE - 0.22), spot(WALL + 0.06, NEAR + 0.12, 0.2)], 0.035, 'Paint', '#d9d2c0', seg=10)
    rise = 0.52
    for i in range(13): x = WALL + 0.44 - i * 0.30; y = EAVE + 0.17 + i * 0.30 * rise; m.box((-(x - 0.16), -(z0 + z1) / 2, y + 0.16 * rise), (0.36, z1 - z0 + 0.5, 0.02), 'Stone', shade('#4a403c', 0.92 + 0.08 * (i % 2)), bevel=0.004, seg=1, rot=(0, 2 - math.degrees(math.atan(rise)), 0))
    m.quad([spot(WALL, z0 - 0.02, EAVE), spot(-3, z0 - 0.02, EAVE), spot(1.0, z0 - 0.02, EAVE + 2.0)][::-1], 'Paint', shade(SIDING, 0.95))
    # The door: its frame, the two leaves and the glass. Behind it the living room's lamp, its curtains and the wall across from it.
    for z in (a - 0.045, b + 0.045): block(m, WALL - 0.02, WALL + 0.022, 0, DOOR_H + 0.09, z - 0.05, z + 0.05, 'Paint', TRIM, bevel=0.005)
    block(m, WALL - 0.02, WALL + 0.026, DOOR_H, DOOR_H + 0.10, a - 0.10, b + 0.10, 'Paint', TRIM, bevel=0.005); block(m, WALL - 0.12, WALL + 0.05, -0.01, 0.02, a, b, 'Steel', '#a9adb1', bevel=0.004)
    for x, p, q in ((WALL - 0.012, DOOR_Z - 0.03, b), (WALL - 0.055, a, DOOR_Z + 0.03)):
        for z in (p + 0.032, q - 0.032): block(m, x - 0.018, x + 0.018, 0.02, DOOR_H, z - 0.032, z + 0.032, 'Paint', TRIM, bevel=0.005, seg=1)
        for y, h in ((0.02, 0.09), (DOOR_H - 0.065, 0.065)): block(m, x - 0.016, x + 0.016, y, y + h, p, q, 'Paint', TRIM, bevel=0.005, seg=1)
    m.tube([spot(WALL - 0.03, a + 0.065, 0.90), spot(WALL + 0.02, a + 0.065, 0.92), spot(WALL + 0.02, a + 0.065, 1.14), spot(WALL - 0.03, a + 0.065, 1.16)], 0.008, 'Steel', BRASS, seg=10, smooth_path=4)
    back, side = 2.6, 1.3; q = lambda *p: [spot(*s) for s in p]
    m.quad(q((back, DOOR_Z + side, 0), (back, DOOR_Z - side, 0), (WALL - 0.1, DOOR_Z - side, 0), (WALL - 0.1, DOOR_Z + side, 0)), 'Carpet', NEUTRAL, cuts=2); m.quad(q((back, DOOR_Z - side, 0), (back, DOOR_Z + side, 0), (back, DOOR_Z + side, 2.5), (back, DOOR_Z - side, 2.5)), 'Wallpaper', NEUTRAL, cuts=2)
    m.quad(q((back, DOOR_Z - side, 0), (WALL - 0.1, DOOR_Z - side, 0), (WALL - 0.1, DOOR_Z - side, 2.5), (back, DOOR_Z - side, 2.5))[::-1], 'Wallpaper', NEUTRAL); m.quad(q((back, DOOR_Z + side, 0), (WALL - 0.1, DOOR_Z + side, 0), (WALL - 0.1, DOOR_Z + side, 2.5), (back, DOOR_Z + side, 2.5)), 'Wallpaper', NEUTRAL)
    m.quad(q((back, DOOR_Z - side, 2.5), (back, DOOR_Z + side, 2.5), (WALL - 0.1, DOOR_Z + side, 2.5), (WALL - 0.1, DOOR_Z - side, 2.5)), 'Plaster', '#e6dfce')
    m.merge(props.Beanbag(), standing(3.7, DOOR_Z - 0.66, 0, 0)); m.merge(stored('FloorLamp'), standing(3.0, DOOR_Z + 0.75, 0, 90)); m.box(spot(back + 0.02, DOOR_Z - 0.3, 1.6), (0.03, 0.62, 0.84), 'Wood', '#4e2f1d', bevel=0.006); picture(m, 'PosterMasquerade', spot(back + 0.037, DOOR_Z - 0.3, 1.6), 0.5, 0.72, rot=(0, 0, 90))
    for s, z in ((1, a + 0.13), (-1, b - 0.13)):  # curtains
        for i in range(6): m.cyl(spot(WALL - 0.20 + 0.02 * (i % 2), z + (i - 2.5) * 0.05, 1.08), 0.034, 2.1, 'Cloth', '#a8432f', seg=10)
    for z, w, lo, hi in windows:
        for y, h in ((lo - 0.05, 0.07), (hi - 0.02, 0.09)): block(m, WALL - 0.03, WALL + 0.035, y, y + h, z - w / 2 - 0.09, z + w / 2 + 0.09, 'Paint', TRIM, bevel=0.005)
        for e in (z - w / 2 - 0.04, z, z + w / 2 + 0.04): block(m, WALL - 0.03, WALL + (0.03 if e != z else 0.0), lo, hi, e - (0.045 if e != z else 0.014), e + (0.045 if e != z else 0.014), 'Paint', TRIM, bevel=0.004)
        block(m, WALL - 0.03, WALL, (lo + hi) / 2 - 0.018, (lo + hi) / 2 + 0.018, z - w / 2, z + w / 2, 'Paint', TRIM, bevel=0.004); m.quad(q((WALL - 0.045, z + w / 2, lo), (WALL - 0.045, z - w / 2, lo), (WALL - 0.045, z - w / 2, hi), (WALL - 0.045, z + w / 2, hi))[::-1], 'Glow', '#8a5424', alpha=0.0)
    # The lamp by the door, a mat, and a hose on its reel.
    p = spot(WALL + 0.02, b + 0.30, 1.86); m.box(p, (0.03, 0.11, 0.19), 'Steel', '#2b2b30', bevel=0.006); m.lathe([(0.035, 0), (0.055, 0.02), (0.05, 0.15), (0.02, 0.165), (0, 0.165)], 'Glow', '#ffd090', c=p + Vector((-0.075, 0, -0.08)), seg=16, alpha=0.0); m.cyl(p + Vector((-0.075, 0, 0.10)), 0.065, 0.025, 'Steel', '#2b2b30', seg=16, r2=0.02)
    m.box(spot(WALL + 0.36, DOOR_Z, 0.007), (0.46, 0.82, 0.014), 'Cloth', '#6b4a2c', bevel=0.004)
    p = spot(WALL + 0.10, -2.62, 0.72); m.cyl(p + Vector((0.05, 0, 0)), 0.05, 0.14, 'Steel', '#6d6e73', rot=(0, 90, 0), seg=14); [m.ring(p + Vector((0.01 - 0.024 * i, 0, 0.004 * (i % 2))), 0.17 + 0.012 * (i % 2), 0.013, 'Plastic', '#3f8a4a', rot=(0, 90, 0), seg=30, sides=7) for i in range(4)]
    m.tube([p + Vector((-0.05, 0, -0.17)), p + Vector((-0.12, 0.05, -0.55)), p + Vector((-0.2, 0.18, -0.70)), p + Vector((-0.5, 0.35, -0.71)), p + Vector((-0.65, 0.05, -0.71))], 0.012, 'Plastic', '#3f8a4a', seg=7, smooth_path=6)
    return m


def Picnic():
    m = Model('Picnic'); w = '#a8763f'
    for i in range(5): m.box((0, (i - 2) * 0.148, 0.735), (1.80, 0.140, 0.035), 'Wood', shade(w, 0.92 + 0.05 * (i * 3 % 4)), bevel=0.005)
    for s in (-1, 1):
        for i in range(2): m.box((0, s * (0.545 + i * 0.148), 0.44), (1.80, 0.140, 0.035), 'Wood', shade(w, 0.95 + 0.04 * i), bevel=0.005)
    for x in (-0.62, 0.62):
        m.box((x, 0, 0.69), (0.05, 0.72, 0.07), 'Wood', shade(w, 0.8), bevel=0.004); m.box((x + 0.05, 0, 0.395), (0.05, 1.40, 0.07), 'Wood', shade(w, 0.8), bevel=0.004)
        for s in (-1, 1): m.box((x, s * 0.36, 0.355), (0.05, 0.09, 0.80), 'Wood', shade(w, 0.82), bevel=0.004, rot=(-s * 27, 0, 0))
    red, white = '#c0392f', '#efe7d2'  # a cloth of squares
    for i in range(12):
        for k in range(7): m.box((-0.66 + i * 0.12, -0.36 + k * 0.12, 0.7555), (0.119, 0.119, 0.003), 'Cloth', red if (i + k) % 2 else white, bevel=0.0004, seg=1)
    m.merge(props.PizzaBox(), move(0.30, 0.02, 0.757) @ turn(z=12)); m.merge(small(plant(), 0.30), move(-0.42, 0.06, 0.757))
    for x, y, n in ((-0.10, -0.20, 'Cola'), (0.02, 0.22, 'Lime'), (0.62, -0.24, 'Cola')): props.can(m, n, (x, y, 0.757))
    for x, y in ((-0.16, 0.16), (0.02, -0.12)): m.lathe([(0.105, 0.012), (0.075, 0.002), (0, 0.002)][::-1], 'Paint', '#f2eee4', c=(x, y, 0.758), seg=26)
    return m


def Grill():
    m = Model('Grill'); red = '#b8302a'
    m.lathe([(0, 0.52), (0.14, 0.53), (0.245, 0.62), (0.27, 0.72), (0.262, 0.72), (0.235, 0.63), (0, 0.55)], 'Gloss', red, c=(-0.08, 0, 0), seg=40); m.cyl((-0.08, 0, 0.655), 0.232, 0.03, 'Stone', '#2a2422', seg=26)
    for i in range(16): a = i * 2.4; q = 0.055 * math.sqrt(i); m.ball((-0.08 + q * math.cos(a), q * math.sin(a), 0.672), 0.030, 'Glow', ('#c8400a', '#8a2404', '#e06a14')[i % 3], seg=6, alpha=0.0)
    m.ring((-0.08, 0, 0.715), 0.255, 0.005, 'Steel', '#a9adb1', seg=36, sides=6); [m.tube([(-0.08 - math.sqrt(0.25 ** 2 - y * y), y, 0.715), (-0.08 + math.sqrt(0.25 ** 2 - y * y), y, 0.715)], 0.003, 'Steel', '#a9adb1', seg=5) for y in (k * 0.034 for k in range(-6, 7))]
    for x, y in ((-0.02, 0.06), (-0.16, -0.05), (0.0, -0.10)): m.cyl((x, y, 0.732), 0.045, 0.022, 'Leather', '#6b3a22', seg=16, bevel=0.007)
    for a in (40, 150, 270): q = math.radians(a); m.tube([(-0.08 + 0.15 * math.cos(q), 0.15 * math.sin(q), 0.56), (-0.08 + 0.27 * math.cos(q), 0.24 * math.sin(q), 0.03)], 0.012, 'Steel', '#a9adb1', seg=8)
    m.box((0.27, 0, 0.70), (0.24, 0.34, 0.022), 'Wood', '#a8763f', bevel=0.004); m.tube([(0.18, 0, 0.69), (0.10, 0, 0.60)], 0.01, 'Steel', '#a9adb1'); m.lathe([(0.026, 0), (0.026, 0.13), (0.011, 0.155), (0, 0.18)], 'Plastic', '#c0392f', c=(0.24, 0.08, 0.711), seg=16); m.lathe([(0.026, 0), (0.026, 0.12), (0.011, 0.145), (0, 0.17)], 'Plastic', '#e8b52c', c=(0.32, 0.06, 0.711), seg=16)
    m.lathe([(0.262, 0), (0.24, 0.07), (0.15, 0.13), (0, 0.15)], 'Gloss', red, c=(-0.08, 0.27, 0.30), rot=(-78, 0, 0), seg=40); return m  # its lid hangs on the back


def LawnChair(a, b):
    """Folding, of tubes and woven bands."""
    m = Model('Chair'); s = '#c9ccd0'
    for x in (-0.27, 0.27): m.tube([(x, -0.29, 0.01), (x, 0.24, 0.38), (x, 0.32, 0.56)], 0.012, 'Steel', s, seg=8); m.tube([(x, 0.30, 0.01), (x, -0.25, 0.38), (x, -0.27, 0.58)], 0.012, 'Steel', s, seg=8); m.tube([(x, 0.18, 0.37), (x, 0.34, 0.92)], 0.012, 'Steel', s, seg=8); m.box((x, 0.0, 0.585), (0.045, 0.56, 0.022), 'Plastic', '#e8dfc8', bevel=0.008)
    for y, z in ((-0.29, 0.012), (0.30, 0.012), (0.34, 0.92), (-0.25, 0.38), (0.18, 0.37)): m.tube([(-0.27, y, z), (0.27, y, z)], 0.012, 'Steel', s, seg=8)
    for i in range(6): x = -0.215 + i * 0.086; m.box((x, -0.035, 0.383), (0.058, 0.43, 0.004), 'Cloth', a if i % 2 else b); m.box((x, 0.262, 0.645), (0.058, 0.004, 0.565), 'Cloth', a if i % 2 else b, rot=(-16, 0, 0))
    for i in range(5): m.box((0, -0.20 + i * 0.083, 0.387), (0.53, 0.056, 0.003), 'Cloth', b if i % 2 else a)
    for i in range(6): t = (i + 0.5) / 6; m.box((0, 0.18 + 0.16 * t - 0.004, 0.37 + 0.55 * t), (0.53, 0.003, 0.056), 'Cloth', b if i % 2 else a, rot=(-16, 0, 0))
    return m


def Cooler():
    m = Model('Cooler'); m.box((0, 0, 0.17), (0.56, 0.33, 0.32), 'Plastic', '#c0392f', bevel=0.03, seg=3); m.box((0, 0, 0.345), (0.58, 0.35, 0.055), 'Plastic', '#efe7d2', bevel=0.02, seg=3); m.tube([(-0.29, 0, 0.29), (-0.31, 0, 0.385), (0.31, 0, 0.385), (0.29, 0, 0.29)], 0.010, 'Plastic', '#efe7d2', seg=8, smooth_path=3)
    m.box((0, -0.167, 0.20), (0.22, 0.004, 0.09), 'Paint', '#efe7d2', bevel=0.001, seg=1); m.text('ICE', (0, -0.170, 0.20), 0.075, 'Paint', '#28507a', deep=0.001, fine=1); props.can(m, 'Lime', (0.14, 0.02, 0.372)); return m


def Shed():
    m = Model('Shed'); W, D, H = 1.96, 1.86, 1.85; red, r = '#8a3a2c', random.Random(3)
    for y, z in ((-1, 0), (1, 180)):
        for i in range(13): x = -W / 2 + (i + 0.5) * W / 13; h = H + (W / 2 - abs(x)) * 0.62; m.box((x, y * D / 2, h / 2), (W / 13 - 0.004, 0.03, h), 'Panel', shade(red, r.uniform(0.88, 1.1)), bevel=0.003, seg=1)
    for x in (-1, 1):
        for i in range(12): m.box((x * W / 2, -D / 2 + (i + 0.5) * D / 12, H / 2), (0.03, D / 12 - 0.004, H), 'Panel', shade(red, r.uniform(0.88, 1.1)), bevel=0.003, seg=1)
        m.box((x * (W / 4 + 0.05), 0, H + W / 4 * 0.62 + 0.03), (W / 2 / math.cos(math.atan(0.62)) + 0.16, D + 0.24, 0.05), 'Stone', '#4a403c', bevel=0.006, rot=(0, x * math.degrees(math.atan(0.62)), 0))
        m.box((x * (W / 2 + 0.004), -D / 2 - 0.004, H / 2), (0.07, 0.05, H), 'Paint', TRIM, bevel=0.004)
    f = -D / 2 - 0.028
    for x in (-0.33, 0.33):  # its doors, with crosses on them
        for a, b, c, d in ((x, 0.10, 0.62, 0.08), (x, 1.62, 0.62, 0.08), (x, 0.86, 0.62, 0.08)): m.box((a, f, b), (c, 0.022, d), 'Paint', TRIM, bevel=0.003)
        for q in (-0.28, 0.28): m.box((x + q, f, 0.86), (0.07, 0.022, 1.58), 'Paint', TRIM, bevel=0.003)
        for z, s in ((0.48, 1), (1.24, -1)): m.box((x, f + 0.003, z), (0.05, 0.016, 0.88), 'Paint', TRIM, rot=(0, s * (38 if x < 0 else -38), 0))
    m.box((0.03, f - 0.02, 0.95), (0.05, 0.02, 0.10), 'Steel', '#6d6e73', bevel=0.005); m.cyl((0, f - 0.012, 2.12), 0.14, 0.02, 'Paint', TRIM, rot=(90, 0, 0), seg=24); m.cyl((0, f - 0.016, 2.12), 0.11, 0.02, 'Gloss', '#28304a', rot=(90, 0, 0), seg=24)
    m.tube([(0.80, f - 0.03, 0.02), (0.74, f - 0.03, 1.30)], 0.016, 'Wood', '#b98650', seg=8); [m.tube([(0.81 + k * 0.035, f - 0.035, 0.02), (0.81 + k * 0.015, f - 0.03, 0.17)], 0.005, 'Steel', '#6d6e73', seg=5) for k in range(-3, 4)]  # a rake
    return m


def DogHouse():
    m = Model('DogHouse'); W, D, H = 0.74, 0.86, 0.56; blue = '#3b6ea5'
    m.box((0, 0, 0.03), (W + 0.04, D + 0.04, 0.06), 'Wood', '#8a5a34', bevel=0.005)
    for y in (-1, 1): m.slab([(-W / 2, 0.06), (W / 2, 0.06), (W / 2, H), (0, H + 0.27), (-W / 2, H)], 0.03, 'Paint', blue, m=move(0, y * D / 2 + (0.03 if y > 0 else 0), 0) @ turn(x=90), bevel=0.004)
    for x in (-1, 1): m.box((x * W / 2, 0, H / 2 + 0.03), (0.03, D, H), 'Paint', shade(blue, 0.92), bevel=0.004); m.box((x * (W / 4 + 0.03), 0, H + 0.155), (W / 2 / math.cos(0.63) + 0.09, D + 0.16, 0.035), 'Paint', '#a8432f', bevel=0.006, rot=(0, x * 36, 0))
    f = -D / 2 - 0.032; m.slab([(-0.17, 0.07), (0.17, 0.07), (0.17, 0.32)] + [(0.17 * math.cos(a), 0.32 + 0.17 * math.sin(a)) for a in (i * math.pi / 10 for i in range(1, 10))] + [(-0.17, 0.32)], 0.004, 'Plastic', '#0c0c10', m=move(0, f, 0) @ turn(x=90)); m.box((0, f - 0.006, 0.60), (0.30, 0.014, 0.09), 'Paint', TRIM, bevel=0.004); m.text('REX', (0, f - 0.015, 0.60), 0.075, 'Paint', '#7a2f2a', deep=0.002, fine=1)
    m.lathe([(0.11, 0), (0.085, 0.05), (0.075, 0.05), (0.065, 0.02), (0, 0.02)], 'Plastic', '#c0392f', c=(0.34, f - 0.16, 0), seg=26); m.lathe([(0, 0.034), (0.068, 0.034)][::-1], 'Gloss', '#5f8fb0', c=(0.34, f - 0.16, 0), seg=26, caps=False); return m


def Tree(m):
    """The trunk and the branches. Its leaves are with the plants."""
    x, z, _ = T['Tree']; bark = '#6b5340'; at_ = lambda dx, dz, y: spot(x + dx, z + dz, y)
    m.tube([at_(0, 0, -0.1), at_(0.02, 0, 0.25), at_(-0.03, 0.02, 1.3), at_(0.04, 0.05, 2.6), at_(0.0, 0.1, 3.9), at_(0.1, 0.05, 5.2)], [0.30, 0.215, 0.18, 0.155, 0.11, 0.04], 'Stone', bark, seg=16, smooth_path=4)
    for k in range(6): a = k * math.tau / 6 + 0.3; m.tube([at_(0.1 * math.cos(a), 0.1 * math.sin(a), 0.28), at_(0.26 * math.cos(a), 0.26 * math.sin(a), 0.06), at_(0.46 * math.cos(a), 0.46 * math.sin(a), -0.04)], [0.10, 0.07, 0.03], 'Stone', bark, seg=8, smooth_path=3)
    sx, sz, _ = T['Swing']; ends = [((0, 0, 2.55), (sx - x - 0.35, sz - z, 3.12)), ((0, 0.05, 2.9), (1.1, 0.7, 3.8)), ((0.0, 0.05, 3.2), (-0.7, 1.2, 4.2)), ((0.0, 0.05, 3.3), (0.6, -1.2, 4.2)), ((0.0, 0.1, 3.9), (-1.0, -0.4, 4.9))]
    for (a, b, c), (d, e, f) in ends: m.tube([at_(a, b, c), at_((a + d) * 0.5, (b + e) * 0.5, (c + f) * 0.5 + 0.12), at_(d, e, f)], [0.10, 0.075, 0.035], 'Stone', bark, seg=10, smooth_path=4)
    m.tube([spot(sx, sz, 3.06), spot(sx + 0.01, sz, 2.2), spot(sx, sz, 1.09)], 0.014, 'Cloth', '#c8b48a', seg=7); m.ring(spot(sx, sz, 3.06), 0.075, 0.016, 'Cloth', '#c8b48a', rot=(0, 90, 0), seg=16, sides=6)
    p = spot(sx, sz, 0.76); m.ring(p, 0.245, 0.092, 'Rubber', '#26262a', rot=(90, 0, 24), seg=40, sides=14); [m.ring(p + Vector((s * 0.02, 0, 0)), 0.262, 0.081, 'Rubber', '#1b1b1e', rot=(90, 0, 24), seg=40, sides=10) for s in (-1, 1)]


def lights():
    """The string of bulbs over the yard: wires, and [where a bulb hangs]."""
    (bx, bz), top = POST, PEAK; x, z, _ = T['Tree']; ways = [((WALL + 0.44, -2.3, 2.70), top), ((WALL + 0.44, -0.6, 2.70), (bx, bz, 2.62)), ((WALL + 0.44, 3.1, 2.70), (bx, bz, 2.62)), ((bx, bz, 2.62), (x, z + 0.1, 3.1)), (top, (x, z - 0.1, 2.9))]; wires, bulbs = [], []
    for a, b in ways:
        a, b = np.array(a), np.array(b); far = np.linalg.norm(a - b); n = max(3, round(far / 0.62)); sag = 0.045 * far; p = lambda t: a + (b - a) * t - np.array([0, 0, sag * 4 * t * (1 - t)])
        wires.append([spot(*p(i / 24)) for i in range(25)]); bulbs += [spot(*p((i + 0.5) / n)) for i in range(n)]
    return wires, bulbs


def Yard():
    m = Model('Yard'); m.merge(Ground(), Matrix.Identity(4)); m.merge(House(), Matrix.Identity(4)); e = 0.03
    fence(m, (WALL, FAR + e), (END + e, FAR + e), 1); fence(m, (END + e, FAR + e), (END + e, NEAR - e), 2)
    keep, m.part = m.part, 'YardNear'; fence(m, (END + e, NEAR - e), (WALL, NEAR - e), 3); m.part = keep
    def put(model, name): x, z, a = T[name]; m.merge(model, standing(x, z, 0, a))
    put(Picnic(), 'PicnicTable'); put(Grill(), 'Grill'); put(LawnChair('#3f8a5a', '#efe7d2'), 'LawnChair1'); put(LawnChair('#d9782e', '#efe7d2'), 'LawnChair2'); put(Cooler(), 'Cooler'); put(Shed(), 'Shed'); put(DogHouse(), 'DogHouse'); Tree(m)
    x, z = POST; block(m, x - 0.04, x + 0.04, 0, 2.7, z - 0.04, z + 0.04, 'Panel', shade(CEDAR, 0.8), bevel=0.006)
    wires, bulbs = lights()
    for w in wires: m.tube(w, 0.004, 'Plastic', '#17171a', seg=5)
    for p in bulbs: m.cyl(p + Vector((0, 0, -0.015)), 0.012, 0.035, 'Plastic', '#17171a', seg=8); m.lathe([(0.010, 0), (0.028, -0.025), (0.030, -0.042), (0.018, -0.066), (0, -0.072)][::-1], 'Glow', '#ffc46a', c=p + Vector((0, 0, -0.028)), seg=12, alpha=0.0)
    # What's been left out: a ball, a frisbee, a football, and two flamingos in the bed.
    m.ball(spot(9.6, 0.55, 0.11), 0.115, 'Rubber', '#d8443a', seg=22); m.ring(spot(9.6, 0.55, 0.11), 0.1145, 0.006, 'Rubber', '#efe7d2', seg=30, sides=5, rot=(30, 20, 0)); m.lathe([(0.125, 0), (0.135, 0.012), (0.12, 0.026), (0, 0.03)], 'Plastic', '#f0b429', c=spot(8.6, -0.95, -0.01), seg=30, rot=(4, 0, 0))
    m.ball(spot(9.3, -1.9, 0.075), (0.15, 0.085, 0.085), 'Leather', '#8a4a28', seg=18, rot=(0, 0, 35))
    for x, z, a in ((7.35, FAR - 0.17, 150), (7.72, FAR - 0.14, 215)):
        keep = m.place; m.place = standing(x, z, 0.0, a) @ scale(0.92); pink = '#f0648c'; m.ball((0, 0, 0.62), (0.10, 0.19, 0.10), 'Plastic', pink, seg=16, rot=(-12, 0, 0)); m.tube([(0, -0.15, 0.66), (0, -0.26, 0.80), (0, -0.17, 0.96), (0, -0.23, 1.06), (0, -0.31, 1.01)], [0.036, 0.028, 0.024, 0.036, 0.028], 'Plastic', pink, seg=9, smooth_path=4); m.tube([(0, -0.32, 1.01), (0, -0.38, 0.95)], [0.022, 0.006], 'Plastic', '#26222a', seg=6); [m.tube([(x_, 0, 0.55), (x_, 0.02, 0)], 0.007, 'Steel', '#8a8d90', seg=5) for x_ in (-0.035, 0.035)]; m.place = keep
    # Outside.png all round: see Yonder in Den.cginc.
    m.part = 'Sky'; x0, x1, z0, z1, lo, hi = -14, END + 14, NEAR - 12, FAR + 18, -1.0, 22.0
    for (ax, az), (bx, bz) in (((x0, z0), (x0, z1)), ((x0, z1), (x1, z1)), ((x1, z1), (x1, z0)), ((x1, z0), (x0, z0))): m.quad([spot(ax, az, lo), spot(bx, bz, lo), spot(bx, bz, hi), spot(ax, az, hi)], 'Pane', '#1c2348', alpha=0)
    m.quad([spot(x0, z0, hi), spot(x0, z1, hi), spot(x1, z1, hi), spot(x1, z0, hi)], 'Pane', '#1c2348', alpha=0); m.part = 'Body'; return m


def leaf(bm, c, n, size, r):
    """A folded leaf with two sides."""
    u = n.cross(Vector((r.gauss(0, 1), r.gauss(0, 1), r.gauss(0, 1)))).normalized(); w = n.cross(u); p = [c - u * size, c - w * size * 0.5 + n * size * 0.2, c + u * size, c + w * size * 0.5 + n * size * 0.2]; k = n * 0.002
    a = [bm.verts.new(q) for q in p]; bm.faces.new(a); b = [bm.verts.new(q - k) for q in p]; bm.faces.new(b[::-1])


def Plants():
    m = Model('Plants'); r = random.Random(8); x, z, _ = T['Tree']
    # The tree: clumps, each of them a dark ball with leaves all over.
    clumps = [(0.1, 0.05, 5.3, 0.95), (-1.0, -0.4, 5.0, 0.85), (1.1, 0.7, 4.2, 0.85), (-0.7, 1.2, 4.5, 0.9), (0.6, -1.2, 4.5, 0.85), (0.9, -0.3, 4.9, 0.75), (-1.5, 0.3, 4.15, 0.62), (0.1, 1.3, 5.0, 0.7), (-0.4, -1.2, 5.2, 0.6)]; tones = ['#2f5a2a', '#3d6c2e', '#4d7f34', '#365f30']; sheets = {c: bmesh.new() for c in tones}
    for dx, dz, y, q in clumps:
        c = spot(x + dx, z + dz, y); m.ball(c, (q * 0.80, q * 0.80, q * 0.62), 'Cloth', '#24441f', seg=12)
        for _ in range(int(330 * q)):
            d = Vector((r.gauss(0, 1), r.gauss(0, 1), r.gauss(0, 1))).normalized(); p = c + Vector((d.x * q, d.y * q, d.z * q * 0.80)) * r.uniform(0.72, 1.06); leaf(sheets[r.choice(tones)], p, (d + Vector((r.gauss(0, 0.5), r.gauss(0, 0.5), r.gauss(0, 0.5)))).normalized(), r.uniform(0.07, 0.12), r)
    for c, bm in sheets.items(): m.add(bm, 'Cloth', c, smooth=0)
    # Bushes and flowers in the beds, and grass that has been left standing where the mower doesn't get.
    greens = {c: bmesh.new() for c in ('#3f7a35', '#578f3f', '#6aa04a')}
    def tuft(px, pz, h, n):
        for _ in range(n): a = r.uniform(0, math.tau); bx, bz = px + r.gauss(0, 0.035), pz + r.gauss(0, 0.035); lean = r.uniform(0.02, 0.09); w = Vector((-math.sin(a), math.cos(a), 0)) * 0.006; b = spot(bx, bz, -0.015); t = b + Vector((math.cos(a) * lean, math.sin(a) * lean, h * r.uniform(0.6, 1.1))); bm = greens[r.choice(list(greens))]; bm.faces.new([bm.verts.new(q) for q in (b - w, b + w, t)]); bm.faces.new([bm.verts.new(q) for q in (b + w, b - w, t)])
    for _ in range(150): tuft(r.uniform(LEFT + 0.1, END), r.choice((FAR - 0.03, FAR - 0.06)), 0.16, 7)
    for _ in range(120): tuft(END - 0.04, r.uniform(NEAR, FAR), 0.16, 7)
    for _ in range(60): tuft(PAVED + 0.03, r.uniform(PAVED0, PAVED1), 0.08, 6)
    for _ in range(420):
        px, pz = r.uniform(LEFT, END), r.uniform(NEAR, FAR)
        if not (px < PAVED + 0.05 and PAVED0 - 0.05 < pz < PAVED1 + 0.05): tuft(px, pz, 0.06, 6)
    for a in range(9): q = a * math.tau / 9; tuft(x + 0.36 * math.cos(q), z + 0.36 * math.sin(q), 0.15, 8)
    for c, bm in greens.items(): m.add(bm, 'Cloth', c, smooth=0)
    bed = [(px, FAR - 0.16) for px in (5.3, 5.75, 6.2, 6.7, 8.85, 9.2, 9.5)] + [(END - 0.15, pz) for pz in (-1.7, -1.2, -0.75, -0.2, 0.3, 0.85, 1.4)]
    for i, (px, pz) in enumerate(bed):
        q = r.uniform(0.15, 0.20); c = spot(px, pz, 0.20); m.ball(c, (q * 0.8, q * 0.8, 0.17), 'Cloth', '#2a4d24', seg=10); bm = bmesh.new()
        for _ in range(90): d = Vector((r.gauss(0, 1), r.gauss(0, 1), abs(r.gauss(0, 1)) - 0.3)).normalized(); leaf(bm, c + Vector((d.x * q, d.y * q, d.z * 0.22)), d, r.uniform(0.028, 0.045), r)
        m.add(bm, 'Cloth', ('#4d7f34', '#3d6c2e', '#5a8a3c')[i % 3], smooth=0)
        for _ in range(9): d = Vector((r.gauss(0, 1), r.gauss(0, 1), abs(r.gauss(0, 1)) + 0.2)).normalized(); m.ball(c + Vector((d.x * q * 1.05, d.y * q * 1.05, d.z * 0.235)), 0.022, 'Cloth', ('#e4528f', '#f0b429', '#e8e2d4', '#8a5ac0', '#e0603a')[i % 5], seg=7)
    return m


LEAVES = os.path.join(WORK, 'plants.blend')


def build():
    import xatlas
    from light import pieces_
    def sizes(v, f): which, lo, hi = pieces_(v, f); d = (hi - lo).max(1); k = np.full(len(d), 1.0); k[d < 0.3] = 0.6; k[d < 0.08] = 0.35; k[(lo[:, 0] < -LEFT - 7.5) | (hi[:, 1] < -FAR - 0.15) & (d > 6)] = 0.25; k[lo[:, 2] > EAVE] = 0.5; return k[which][:, None].astype(np.float32)
    kit.clear(); t = time.time(); made = [kit.build(f'{part}_{mat}', b, mat) for (part, mat), b in sorted(Yard().bins.items())]
    for o in made: tri = o.modifiers.new('tri', 'TRIANGULATE'); tri.keep_custom_normals = True
    dg = bpy.context.evaluated_depsgraph_get()
    for o in made: me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg); me.name = o.name; o.modifiers.clear(); o.data = me
    eyes = [spot(x, z, y) for x in (5.2, 6.4, 7.6, 8.8, 10.0, 11.4) for z in (-3.9, -2.4, -0.8, 0.6, 2.2, 3.8, 4.8) for y in (0.6, 1.3, 2.2)] + [spot(x, z, 4.2) for x in (6.5, 8.4, 10.5) for z in (-8.5, -5)]
    gone = bake.seen([o for o in made if not o.name.startswith(('Sky', 'Ground', 'YardNear'))], eyes); print(f'{gone} hidden triangles taken out, {sum(len(o.data.polygons) for o in made)} left, {time.time() - t:.0f}s', flush=True)
    lit = [o for o in made if o.name.split('_')[-1] not in DARK]; atlas = xatlas.Atlas()
    for o in lit:
        me = o.data; v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v); f = np.empty(len(me.loops), np.uint32); me.loops.foreach_get('vertex_index', f); v, f = v.reshape(-1, 3), f.reshape(-1, 3); atlas.add_mesh(v * sizes(v, f), f)
    c, p = xatlas.ChartOptions(), xatlas.PackOptions(); c.max_iterations, c.normal_deviation_weight, c.max_cost = 1, 1.0, 4.0; p.resolution, p.padding, p.bilinear, p.rotate_charts = SIZE * 2, 2, True, True; lo, hi, p.texels_per_unit = 8.0, 200.0, 60.0
    for _ in range(9):
        atlas.generate(c, p); print(f'{p.texels_per_unit:.1f} texels a metre: {atlas.atlas_count} page(s), {atlas.utilization:.0%} full, {time.time() - t:.0f}s', flush=True)
        if atlas.atlas_count == 1:
            lo = p.texels_per_unit
            if hi - lo < 3: break
        else:
            hi = p.texels_per_unit
            if hi - lo < 3: p.texels_per_unit = lo; atlas.generate(c, p); break
        p.texels_per_unit = (lo + hi) / 2 if hi < 200 else lo * 1.3
    for i, o in enumerate(lit): _, idx, uv = atlas.get_mesh(i); o.data.uv_layers.new(name='Light').data.foreach_set('uv', uv[idx.ravel()].astype(np.float32).ravel())
    for o in made:
        if 'Light' not in o.data.uv_layers: o.data.uv_layers.new(name='Light')
        o.data.uv_layers['UVMap'].active_render = True
    root = bpy.data.objects.new('Yard', None); bpy.context.scene.collection.objects.link(root)
    for o in made: o.parent = root
    kit.export('Yard', [root] + made)
    leaves = Plants(); r, green = leaves.objects(); r.name = 'YardPlants'; kit.export('YardPlants', [r] + green); bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)
    for n in ('Yard', 'YardPlants'): print(n, os.path.getsize(os.path.join(OUT, n + '.fbx')) >> 10, 'KB')


def shine(strong=1.0):
    from light import lamp
    lamp('SUN', (0, 0, 9), 0.10 * strong, 0.02, (0.42, 0.55, 1.0), Vector((9.0, 1.2, 0.0)))  # the moon, over the fence on the right
    for p in lights()[1]: lamp('POINT', p + Vector((0, 0, -0.10)), 1.9 * strong, 0.035, (1.0, 0.68, 0.34))
    lamp('POINT', spot(WALL + 0.17, DOOR_Z + DOOR_W / 2 + 0.30, 1.84), 9 * strong, 0.05, (1.0, 0.72, 0.42)); lamp('POINT', spot(3.0, DOOR_Z + 0.75, 1.52), 38 * strong, 0.08, (1.0, 0.66, 0.36)); lamp('AREA', spot(3.6, DOOR_Z, 2.3), 26 * strong, 0.9, (1.0, 0.72, 0.44), spot(5.4, DOOR_Z, 0))
    for z in (-3.35, 4.05): lamp('AREA', spot(WALL + 0.05, z, 1.55), 5 * strong, 0.8, (1.0, 0.66, 0.36), spot(WALL + 2, z, 0.6))
    x, z, _ = T['Grill']; lamp('POINT', spot(x, z + 0.08, 0.80), 1.6 * strong, 0.08, (1.0, 0.36, 0.10))
    for o in bpy.data.objects:
        if o.name.endswith('_Glow'): o.visible_shadow = False
        if o.name.startswith('Sky'): o.hide_render = True


def light(samples=96):
    from light import calm, quiet
    from PIL import Image
    t = time.time(); bpy.ops.wm.open_mainfile(filepath=BLEND); shine(); sc = bake.cycles(samples); sc.cycles.use_light_tree = True; sc.world.node_tree.nodes['Background'].inputs[0].default_value = (0.030, 0.026, 0.055, 1)
    size = SIZE * 2; im = bpy.data.images.new('bake', size, size, float_buffer=True, alpha=True); im.colorspace_settings.name = 'Non-Color'
    for m in bpy.data.materials:
        if not m.use_nodes: continue
        for b in [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED']: b.inputs['Metallic'].default_value = 0; b.inputs['Specular IOR Level'].default_value = 0; b.inputs['Emission Strength'].default_value = 0
        n = m.node_tree.nodes.new('ShaderNodeTexImage'); n.image = im; m.node_tree.nodes.active = n
    lit = [o for o in bpy.data.objects['Yard'].children if o.name.split('_')[-1] not in DARK and len(o.data.polygons)]; bpy.ops.object.select_all(action='DESELECT')
    for o in lit:
        if o.name.startswith('YardNear'): o.visible_shadow = o.visible_diffuse = o.visible_glossy = False  # it isn't there when the yard is seen from beyond it
    for o in lit: o.data.uv_layers.active = o.data.uv_layers['Light']; o.select_set(True)
    bpy.context.view_layer.objects.active = lit[0]; bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT', 'INDIRECT'}, margin=0, use_clear=True, uv_layer='Light'); d = bake.pixels(im); print(f'baked, {time.time() - t:.0f}s', flush=True)
    raw, cover = d[..., :3].astype(np.float32) * GAIN, d[..., 3] > 0.5; near = bake.spread(raw, cover, 3); all_ = np.ones_like(cover); out = calm(np.stack([bake.denoise(quiet(near[..., i], all_), cover) for i in range(3)], -1), cover)
    print('mean light', raw[cover].mean(0) / GAIN, '99%', np.percentile(raw[cover], 99, 0) / GAIN); a = bake.spread(np.sqrt(np.clip(out / TOP, 0, 1)), cover)
    Image.fromarray((np.clip(a[::-1], 0, 1) * 255 + 0.5).astype(np.uint8), 'RGB').save(os.path.join(OUT, 'YardLight.png'), optimize=True); print('YardLight.png', os.path.getsize(os.path.join(OUT, 'YardLight.png')) >> 10, f'KB, {time.time() - t:.0f}s')


def air():
    """The lamps for whatever moves: the bulbs in a few heaps, and the rest by itself. -> DenYard.cginc. What moves gets light / pi the way the baked picture has it."""
    bulbs = np.array([up_from(p) for p in lights()[1]]); r = np.random.default_rng(1); mid = bulbs[r.choice(len(bulbs), 5, False)]
    for _ in range(40): near = ((bulbs[:, None] - mid[None]) ** 2).sum(-1).argmin(1); mid = np.array([bulbs[near == i].mean(0) if (near == i).any() else mid[i] for i in range(5)])
    k = LOUD / (4 * math.pi ** 2); rows = [(mid[i], 1.9 * (near == i).sum() * k, (1.0, 0.68, 0.34)) for i in range(5)]
    rows += [((WALL + 0.17, 1.84, DOOR_Z + DOOR_W / 2 + 0.30), 9 * k, (1.0, 0.72, 0.42)), ((WALL + 0.10, 1.4, DOOR_Z), 9 * k, (1.0, 0.70, 0.42)), ((T['Grill'][0], 0.80, T['Grill'][1]), 1.6 * k, (1.0, 0.36, 0.10))]
    v = lambda c: ', '.join(f'{q:.3f}' for q in c)
    open(os.path.join(OUT, 'DenYard.cginc'), 'w').write(f"""// Written by Art/Den/yard.py: the light in the backyard, for whatever moves about in it.
#define YARD_LAMPS {len(rows)}
#define YARD_GAIN {LOUD / GAIN}
#define YARD_DARK half3({v(q * LOUD for q in (0.020, 0.018, 0.022))})
#define YARD_SKY half3({v(q * LOUD for q in (0.034, 0.032, 0.060))})
static const float4 YARD_LAMP_AT[{len(rows)}] = {{ {', '.join(f'float4({v(a)}, 0)' for a, _, _ in rows)} }};
static const half4 YARD_LAMP[{len(rows)}] = {{ {', '.join(f'half4({v(w * q for q in c)}, 0)' for _, w, c in rows)} }};
"""); print('DenYard.cginc')


def up_from(p): return -p[0], p[2], -p[1]


def behind(way):
    """What Outside.png has in these directions (n x 3, as in Unity), in linear colours."""
    from PIL import Image
    a = np.asarray(Image.open(os.path.join(OUT, 'Outside.png')).convert('RGB'), np.float32) / 255; h, w = a.shape[:2]; (a0, a1), (e0, e1) = STREET; az = np.degrees(np.arctan2(way[..., 0], way[..., 2])); az = np.where(az < a0, az + 360, az); az = np.where(az > a1, a1 - (az - a1) * (a1 - a0) / (360 - a1 + a0), az); el = np.degrees(np.arctan2(way[..., 1], np.hypot(way[..., 0], way[..., 2])))
    x, y = np.clip((az - a0) / (a1 - a0) * w, 0, w - 1).astype(int), np.clip((1 - (el - e0) / (e1 - e0)) * h, 0, h - 1).astype(int); return np.where(a[y, x] < 0.04045, a[y, x] / 12.92, ((a[y, x] + 0.055) / 1.055) ** 2.4)


def shot(samples, size, pano=None, eye=None, to=None, fov=40, near=False):
    """The yard with Outside.png behind it, in linear colours."""
    bpy.ops.wm.open_mainfile(filepath=BLEND); shine(LOUD); sc = bake.cycles(samples); sc.cycles.use_denoising = True; sc.cycles.use_light_tree = True; sc.world.node_tree.nodes['Background'].inputs[0].default_value = (0.030 * LOUD, 0.026 * LOUD, 0.055 * LOUD, 1)
    for im in bpy.data.images: im.alpha_mode = 'CHANNEL_PACKED'
    for o in bpy.data.objects:
        if o.name.startswith('YardNear'): o.hide_render = not near
    c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(c); sc.camera = c; w, h = size
    if pano:
        (a0, a1), (e0, e1) = pano; c.data.type, c.data.panorama_type = 'PANO', 'EQUIRECTANGULAR'; half = math.radians(a1 - a0) / 2; c.data.longitude_min, c.data.longitude_max, c.data.latitude_min, c.data.latitude_max = -half, half, math.radians(e0), math.radians(e1); c.location, c.rotation_euler = spot(eye[0], eye[2], eye[1]), (math.radians(90), 0, math.radians(180 - (a0 + a1) / 2))
        az, el = np.meshgrid(np.radians(a0 + (np.arange(w) + 0.5) / w * (a1 - a0)), np.radians(e0 + (np.arange(h) + 0.5) / h * (e1 - e0))); way = np.stack([np.sin(az) * np.cos(el), np.sin(el), np.cos(az) * np.cos(el)], -1)
    else:
        a, b = spot(eye[0], eye[2], eye[1]), spot(to[0], to[2], to[1]); c.location = a; c.rotation_euler = (b - a).to_track_quat('-Z', 'Y').to_euler(); c.data.sensor_fit, c.data.angle = 'VERTICAL', math.radians(fov); q = c.rotation_euler.to_matrix(); k = math.tan(math.radians(fov) / 2); u, v = np.meshgrid(((np.arange(w) + 0.5) / w * 2 - 1) * k * w / h, ((np.arange(h) + 0.5) / h * 2 - 1) * k)
        d = np.stack([u, v, -np.ones_like(u)], -1) @ np.array(q).T; way = np.stack([-d[..., 0], d[..., 2], -d[..., 1]], -1)
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = w, h, 100; sc.render.film_transparent = True; sc.render.image_settings.file_format, sc.render.image_settings.color_mode, sc.render.image_settings.color_depth = 'OPEN_EXR', 'RGBA', '16'; sc.view_settings.view_transform = 'Raw'; sc.render.filepath = os.path.join(WORK, 'yard.exr'); bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(sc.render.filepath); im.colorspace_settings.name = 'Non-Color'; im.alpha_mode = 'CHANNEL_PACKED'; p = bake.pixels(im).copy(); return p[..., :3] + behind(way) * (1 - p[..., 3:])


def save(c, path):
    from PIL import Image
    c = np.where(c > 0.5, 0.5 + 0.5 * (1 - np.exp(-(c - 0.5) / 0.5)), c); c = np.where(c <= 0.0031308, c * 12.92, 1.055 * np.maximum(c, 1e-9) ** (1 / 2.4) - 0.055); Image.fromarray((np.clip(c[::-1], 0, 1) * 255 + 0.5).astype(np.uint8), 'RGB').save(path, optimize=True); print(path, os.path.getsize(path) >> 10, 'KB')


VIEWS = {'look': ((8.4, 4.3, -8.6), (8.35, 0.35, 0.7), 44), 'patio': ((8.0, 1.7, -3.6), (5.6, 0.7, 1.6), 62), 'back': ((5.5, 1.5, 0.3), (10.6, 1.1, 0.2), 66)}
if __name__ == '__main__':
    what = sys.argv[1]; n = int(sys.argv[2]) if len(sys.argv) > 2 else 48
    if what == 'build': build()
    elif what == 'light': light(max(n, 96))
    elif what == 'air': air()
    elif what == 'garden': save(shot(n, (2048, 1195), GARDEN, (LEFT + 0.12, 1.2, DOOR_Z), near=True), os.path.join(OUT, 'Garden.png'))
    else: a, b, f = VIEWS[what]; save(shot(n, (1280, 720), None, a, b, f, near=what != 'look'), os.path.join(WORK, f'yard-{what}.png'))
