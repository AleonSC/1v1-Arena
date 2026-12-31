"""The station the intro opens on: a small depot beside the track, at the game's -x. Same axes as everything here, with the track at nought.
The two bills on its notice board are printed on it later, by TrainCut.shader: wanted.py makes them, and NOTICE is where they hang
(Bill in TrainIntro.cs says the same in the game's axes).
"""
from base import *
from cars import boards, lantern, bolts, OAK, PLANK, PALE, TIMBER, IRON, BLACK, GOLD, GREEN, RED
import stored

FLOOR = RAIL + 0.55
EDGE, WALL, BACK, HALF = 2.05, 5.2, 9.2, 4.6  # the platform's edge, the front and back wall, and half its length
NOTICE = (WALL - 0.135, 0.0, FLOOR + 1.60)
rnd = np.random.RandomState(27)


def sided(m, x, y0, y1, z0, z1, col, holes=()):
    """Clapboards on a wall that looks at the track. holes: (y0, y1, z0, z1), left open."""
    n = round((z1 - z0) / 0.19); h = (z1 - z0) / n
    for i in range(n):
        z = z0 + h * (i + 0.5); spans = [(y0, y1)]
        for a, b, c, d in holes:
            if c < z < d: spans = [q for p, r in spans for q in ((p, min(r, a)), (max(p, b), r)) if q[1] - q[0] > 0.02]
        for a, b in spans: m.box((x, (a + b) / 2, z), (0.05, b - a, h + 0.012), 'Wood', mix(col, rnd.choice([BLACK, '#e2c9a0', TIMBER]), rnd.uniform(0, 0.16)), rot=(0, 7, 0), bevel=0.004, seg=1)


def opening(m, y, z0, wide, tall, bars=(1, 1), glow=True):
    """A window or the upper half of a door, with a frame round it and a light behind."""
    x = WALL - 0.03
    m.box((x + 0.05, y, z0 + tall / 2), (0.02, wide, tall), 'Glow' if glow else 'Iron', '#f0b658' if glow else BLACK)
    for s in (-1, 1): m.box((x - 0.02, y + s * (wide / 2 + 0.05), z0 + tall / 2), (0.09, 0.11, tall + 0.2), 'Paint', GREEN, bevel=0.01)
    for z, h in ((z0 - 0.06, 0.12), (z0 + tall + 0.06, 0.14)): m.box((x - 0.035, y, z), (0.13, wide + 0.34, h), 'Paint', GREEN, bevel=0.012)
    for i in range(1, bars[0] + 1): m.box((x, y - wide / 2 + wide * i / (bars[0] + 1), z0 + tall / 2), (0.05, 0.045, tall), 'Paint', GREEN)
    for i in range(1, bars[1] + 1): m.box((x, y, z0 + tall * i / (bars[1] + 1)), (0.05, wide, 0.045), 'Paint', GREEN)


def tilted(m, a, b, y0, y1, thick, mat, col):
    """A flat roof from a to b, each (x, z)."""
    d = Vector((b[0] - a[0], 0, b[1] - a[1])); up = Vector((-d.z, 0, d.x)).normalized() * thick
    if up.z < 0: up = -up
    bm = bmesh.new(); c = []
    for y in (y0, y1):
        for p, u in ((a, 0), (b, 0), (b, 1), (a, 1)): c.append(bm.verts.new((p[0] + up.x * u, y, p[1] + up.z * u)))
    for f in ((0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)): bm.faces.new([c[i] for i in f])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    m.add(bm, mat, col, smooth=1)


def shingled(m, a, b, y0, y1, col):
    """Rows of shingles over a slope, from its foot a to its top b."""
    n = max(2, round(math.hypot(b[0] - a[0], b[1] - a[1]) / 0.34))
    for i in range(n):
        p, q = ((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t) for t in (i / n, min(1, (i + 1.12) / n)))
        y = y0
        while y < y1 - 0.01:
            e = min(y1, y + rnd.uniform(0.5, 1.1)); e = y1 if y1 - e < 0.3 else e
            tilted(m, (p[0], p[1] + 0.035 + rnd.uniform(0, 0.012)), (q[0], q[1] + 0.005), y + 0.006, e - 0.006, 0.035, 'Wood', mix(col, rnd.choice([BLACK, '#c98a5a', TIMBER]), rnd.uniform(0.0, 0.30))); y = e


def Station():
    m = Model('Station'); m.part = 'Body'; l = HALF + 1.7
    # The platform, on posts, with a ramp at each end
    boards(m, EDGE + 0.12, WALL + 0.1, -l, l, FLOOR, False, PALE, along='x', width=0.21, spread=0.30)
    m.box((EDGE + 0.05, 0, FLOOR - 0.06), (0.16, 2 * l, 0.16), 'Wood', OAK, bevel=0.015)
    m.box((EDGE + 0.10, 0, FLOOR - 0.52), (0.05, 2 * l - 0.1, 0.80), 'Wood', TIMBER)
    for y in np.linspace(-l + 0.2, l - 0.2, 8): m.box((EDGE + 0.05, y, FLOOR - 0.6), (0.17, 0.17, 1.0), 'Wood', mix(TIMBER, BLACK, 0.3), bevel=0.01)
    for s in (-1, 1): m.slab([(EDGE, 0), (WALL, 0), (WALL, 1.9), (EDGE, 1.9)], 0.06, 'Wood', mix(PALE, TIMBER, 0.3), Matrix.Translation((0, s * l, FLOOR - 0.06)) @ turn(-s * 17, 0, 0) @ scale(1, s, 1))
    # The house. Posters hang between the door and the ticket window
    top = FLOOR + 3.15; door, ticket = 2.75, -2.75
    sided(m, WALL, -HALF, HALF, FLOOR, top, PLANK, ((door - 0.55, door + 0.55, FLOOR, FLOOR + 2.3), (ticket - 0.62, ticket + 0.62, FLOOR + 1.0, FLOOR + 2.2)))
    m.box(((WALL + BACK) / 2 + 0.04, 0, (FLOOR + top) / 2 - 0.4), (BACK - WALL - 0.06, 2 * HALF - 0.06, top - FLOOR + 0.8), 'Wood', TIMBER)
    for s in (-1, 1):
        n = 20
        for i in range(n): m.box((WALL + (BACK - WALL) * (i + 0.5) / n, s * HALF, (FLOOR + top) / 2), ((BACK - WALL) / n - 0.01, 0.05, top - FLOOR), 'Wood', mix(PLANK, rnd.choice([BLACK, '#e2c9a0', TIMBER]), rnd.uniform(0, 0.18)), bevel=0.005, seg=1)
        m.box((WALL - 0.02, s * HALF, (FLOOR + top) / 2), (0.13, 0.15, top - FLOOR), 'Paint', GREEN, bevel=0.012)
    m.box((WALL - 0.035, 0, FLOOR + 0.12), (0.06, 2 * HALF, 0.24), 'Paint', GREEN, bevel=0.01)
    m.box((WALL + 0.02, door, FLOOR + 1.1), (0.05, 1.0, 2.2), 'Paint', RED, bevel=0.008)
    for z, h in ((FLOOR + 0.25, 0.3), (FLOOR + 1.05, 0.16), (FLOOR + 0.65, 0.5)): m.box((WALL - 0.01, door, z), (0.05, 0.8 if h != 0.5 else 0.12, h), 'Paint', mix(RED, BLACK, 0.3), bevel=0.01)
    opening(m, door, FLOOR + 1.28, 0.72, 0.82); opening(m, ticket, FLOOR + 1.08, 1.1, 1.05, (2, 1))
    m.ball((WALL - 0.07, door - 0.38, FLOOR + 1.03), 0.045, 'Brass', GOLD, seg=10)
    m.box((WALL - 0.16, ticket, FLOOR + 0.98), (0.34, 1.4, 0.05), 'Wood', PALE, bevel=0.01)
    for y, z, t, w in ((ticket, FLOOR + 2.45, 'TICKETS', 1.35),): m.box((WALL - 0.07, y, z), (0.04, w, 0.26), 'Paint', RED, bevel=0.008); m.text(t, (WALL - 0.095, y, z), 0.21, 'Glow', '#f0dfb6', 0.010, (90, 0, -90))
    # The notice board
    x, y, z = NOTICE
    m.box((x + 0.045, y, z), (0.05, 2.02, 1.28), 'Wood', mix(TIMBER, BLACK, 0.25))
    for s in (-1, 1): m.box((x + 0.02, y + s * 1.02, z), (0.09, 0.09, 1.40), 'Wood', OAK, bevel=0.012); m.box((x + 0.018, y, z + s * 0.66), (0.10, 2.22, 0.10), 'Wood', OAK, bevel=0.012)
    # The roof over the platform, with the station's name along it
    front, low, high = EDGE + 0.25, FLOOR + 2.62, FLOOR + 3.12
    shingled(m, (front - 0.15, low), (WALL + 0.05, high), -l + 0.3, l - 0.3, '#6d3a2c')
    m.box((front, 0, low - 0.06), (0.13, 2 * l - 0.7, 0.17), 'Wood', OAK, bevel=0.012)
    for y in (-5.55, -1.95, 1.95, 5.55):
        m.box((front, y, (FLOOR + low) / 2 - 0.05), (0.13, 0.13, low - FLOOR), 'Wood', OAK, bevel=0.018); m.box((front, y, FLOOR + 0.12), (0.21, 0.21, 0.24), 'Wood', TIMBER, bevel=0.015)
        for s in (-1, 1): m.tube([(front, y + s * 0.05, low - 0.62), (front, y + s * 0.24, low - 0.30), (front, y + s * 0.58, low - 0.13)], 0.035, 'Wood', OAK, seg=6, smooth_path=3)
        m.tube([(front + 0.05, y, low - 0.6), (front + 0.25, y, low - 0.25), (front + 0.6, y, low - 0.02)], 0.035, 'Wood', OAK, seg=6, smooth_path=3)
        m.box(((front + WALL) / 2, y, (low + high) / 2 - 0.08), (math.hypot(WALL - front, high - low), 0.09, 0.12), 'Wood', TIMBER, rot=(0, -math.degrees(math.atan2(high - low, WALL - front)), 0))
    m.box((front - 0.10, 0, low + 0.46), (0.06, 4.5, 0.66), 'Paint', '#2c1a16', bevel=0.012)
    for s in (-1, 1): m.box((front - 0.12, 0, low + 0.46 + s * 0.31), (0.07, 4.56, 0.05), 'Brass', GOLD); m.box((front - 0.12, s * 2.26, low + 0.46), (0.07, 0.05, 0.67), 'Brass', GOLD); m.box((front + 0.05, s * 1.6, low + 0.35), (0.25, 0.07, 0.07), 'Wood', TIMBER)
    m.text('COPPER CREEK', (front - 0.135, 0, low + 0.46), 0.50, 'Glow', '#f0dfb6', 0.014, (90, 0, -90))
    # And over the house
    mid, ridge = (WALL + BACK) / 2, FLOOR + 5.0; eave = FLOOR + 3.22
    shingled(m, (WALL - 0.25, eave), (mid, ridge), -HALF - 0.35, HALF + 0.35, '#5b3f33'); shingled(m, (BACK + 0.25, eave), (mid, ridge), -HALF - 0.35, HALF + 0.35, '#5b3f33')
    for s in (-1, 1): m.slab([(WALL, 0), (BACK, 0), (mid, ridge - eave - 0.05)], 0.06, 'Wood', PLANK, Matrix.Translation((0, s * HALF + 0.03, eave - 0.05)) @ turn(90, 0, 0))
    m.box((mid, 0, ridge + 0.06), (0.24, 2 * HALF + 0.75, 0.07), 'Iron', IRON, bevel=0.01)
    m.cyl((mid + 0.7, 2.6, ridge + 0.1), 0.12, 1.5, 'Iron', IRON, seg=14); m.cyl((mid + 0.7, 2.6, ridge + 0.95), 0.22, 0.16, 'Iron', IRON, r2=0.05, seg=14)
    # Things that wait
    for y in (0.62, -0.62): m.box((WALL - 0.42, y, FLOOR + 0.21), (0.34, 0.07, 0.42), 'Wood', TIMBER, bevel=0.008)
    for i in range(3): m.box((WALL - 0.55 + 0.13 * i, 0, FLOOR + 0.44), (0.115, 1.7, 0.04), 'Wood', PALE, bevel=0.008)
    for p, a, k in (((3.1, 4.75, 0), 12, 0.9), ((3.95, 5.15, 0), -8, 1.0), ((3.3, 4.85, 1.06), 31, 0.62)): stored.take(m, 'crate', at((p[0], p[1], FLOOR + p[2]), (0, 0, a)) @ scale(k, k, k))
    for p in ((4.72, 4.3), (4.70, -4.35), (4.15, -4.75)): stored.take(m, 'barrel', at((p[0], p[1], FLOOR)))
    for y, x0, s in ((-1.6, 4.55, (0.34, 0.62, 0.42)), (-1.68, 4.5, (0.26, 0.46, 0.30))): # trunks
        z = FLOOR + (0.21 if s[2] > 0.4 else 0.57); m.box((x0, y, z), s, 'Leather', '#7c4526', bevel=0.03)
        for d in (-0.3, 0.3): m.box((x0, y + d * s[1], z), (s[0] + 0.02, 0.045, s[2] + 0.02), 'Leather', '#4a2817', bevel=0.01)
    for y in (-1.95, 1.95): m.tube([(front + 0.06, y, low - 0.10), (front + 0.42, y, low - 0.12)], 0.016, 'Iron', IRON, seg=6); lantern(m, (front + 0.42, y, low - 0.60))
    lit_by(m, tree_of(m), reach=1.3, rays=16, strong=0.62, sun=12, but=('Glow',))
    return m
