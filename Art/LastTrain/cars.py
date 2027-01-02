"""The train: three carriages to fight on, and the engine with its tender in front. Nought is the middle of a carriage, on its roof;
the rails are at RAIL. The wheels are models of their own, because they turn. TrainLook.cs has the same lengths and axles.

The middle carriage's body, the crates, the barrels and the lanterns are from Model-Storage (stored.py).
"""
from base import *
import stored

LONG = {'Boxcar': 10.6, 'Coach': 11.0, 'Express': 9.4}
WHEEL, GAUGE = 0.42, 0.72
BOGIE = 0.95  # from the middle of a bogie to its axles
OAK, PLANK, PALE, TIMBER = '#6b4a31', '#8d6a48', '#b08a5f', '#4c3524'
IRON, BLACK, STEEL = '#3b3a3a', '#232221', '#8b8c8c'
RED, GREEN, GOLD = '#8f3a28', '#2f5245', '#d3a748'
rnd = np.random.RandomState(8)


def bogies(l): return (-(l / 2 - 2.0), l / 2 - 2.0)


def boards(m, x0, x1, y0, y1, z, across, col, thick=0.05, width=0.16, gap=0.012, along='y', spread=0.10, bevel=0.006):
    """A floor of planks, each a little different."""
    n = max(1, round((x1 - x0) / width)) if along == 'y' else max(1, round((y1 - y0) / width))
    for i in range(n):
        tone = mix(col, BLACK if rnd.rand() < 0.5 else '#e2c9a0', rnd.uniform(0, spread))
        dz = rnd.uniform(-0.004, 0.004)
        if along == 'y':
            w = (x1 - x0) / n
            m.box((x0 + w * (i + 0.5), (y0 + y1) / 2 + rnd.uniform(-0.02, 0.02), z - thick / 2 + dz), (w - gap, y1 - y0, thick), 'Wood', tone, bevel=bevel, seg=1)
        else:
            w = (y1 - y0) / n
            m.box(((x0 + x1) / 2, y0 + w * (i + 0.5), z - thick / 2 + dz), (x1 - x0, w - gap, thick), 'Wood', tone, bevel=bevel, seg=1)


def slabbed(m, c, s, mat, col, zs=(), ys=(), bevel=0.0):
    """A box with extra corners at these heights and lengths, so that the baked light has something to change on."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=s, verts=bm.verts)
    if bevel: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=1, affect='EDGES', profile=0.5)
    for axis, at_, mid in ((2, zs, c[2]), (1, ys, c[1])):
        n = Vector((0, 0, 0)); n[axis] = 1
        for q in at_: bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=n * (q - mid), plane_no=n)
    m.add(bm, mat, col, at(c), smooth=50 if bevel else 1)


def walkway(m, l, half=0.98):
    """What they fight on: planks along the whole roof, on battens, with a strip of iron at each end."""
    n = 12
    w = 2 * half / n
    for i in range(n):
        x = -half + w * (i + 0.5)
        y = -l / 2
        cut = rnd.uniform(1.8, 3.4)
        while y < l / 2 - 0.01:
            e = min(l / 2, y + cut)
            if l / 2 - e < 0.8: e = l / 2
            tone = mix(PALE if i % 2 else '#a57f56', rnd.choice([TIMBER, '#cbb08a', '#8f7a62']), rnd.uniform(0.0, 0.42))
            m.box((x, (y + e) / 2, -0.026 + rnd.uniform(-0.004, 0.001)), (w - 0.013, e - y - 0.012, 0.05), 'Wood', tone, bevel=0.007, seg=1)
            for s in (y + 0.07, e - 0.07): m.cyl((x, s, 0.0015), 0.009, 0.004, 'Iron', IRON, seg=6)
            y, cut = e, rnd.uniform(2.2, 3.6)
    for y in np.arange(-l / 2 + 0.3, l / 2, 1.1): m.box((0, y, -0.075), (2 * half + 0.05, 0.09, 0.05), 'Wood', TIMBER)
    for s in (-1, 1): m.box((0, s * (l / 2 - 0.03), 0.0), (2 * half + 0.02, 0.05, 0.012), 'Iron', IRON, bevel=0.003)


def roof(m, l, col, half=1.46, eave=-0.42, mat='Paint'):
    """Falls away on both sides of the walkway."""
    rows = [(-half - 0.06, eave - 0.05), (-half, eave), (-1.28, -0.255), (-1.05, -0.145), (-0.7, -0.10), (0, -0.09), (0.7, -0.10), (1.05, -0.145), (1.28, -0.255), (half, eave), (half + 0.06, eave - 0.05)]
    bm = bmesh.new()
    ends = [[bm.verts.new((x, s * (l / 2 + 0.06), z)) for x, z in rows] for s in (-1, 1)]
    low = [[bm.verts.new((x, s * (l / 2 + 0.06), z - 0.05)) for x, z in rows] for s in (-1, 1)]
    for i in range(len(rows) - 1):
        bm.faces.new([ends[0][i], ends[0][i + 1], ends[1][i + 1], ends[1][i]]); bm.faces.new([low[0][i], low[1][i], low[1][i + 1], low[0][i + 1]])
        for k in (0, 1): bm.faces.new([ends[k][i], low[k][i], low[k][i + 1], ends[k][i + 1]])
    for i in (0, -1): bm.faces.new([ends[0][i], ends[1][i], low[1][i], low[0][i]])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    m.add(bm, mat, col, smooth=30)
    for y in np.arange(-l / 2 + 0.55, l / 2 - 0.3, 1.05):  # seams
        for s in (-1, 1): m.tube([(s * 1.0, y, -0.118), (s * 1.28, y, -0.243), (s * half, y, eave + 0.012)], 0.013, mat, mix(col, BLACK, 0.25), seg=5)


def under(m, l, col=IRON, rods=True):
    """Frame, bogies, brakes and couplers."""
    z = RAIL + 0.95
    for s in (-1, 1): m.box((s * 1.12, 0, z + 0.06), (0.14, l - 0.1, 0.26), 'Wood', TIMBER, bevel=0.01); m.box((s * 0.4, 0, z + 0.02), (0.16, l - 0.1, 0.24), 'Wood', TIMBER)
    for s in (-1, 1): m.box((0, s * (l / 2 - 0.12), z + 0.05), (2.62, 0.22, 0.30), 'Wood', mix(TIMBER, BLACK, 0.2), bevel=0.012)
    if rods:
        for x in (-0.75, 0.75):
            a = l / 2 - 1.3
            m.tube([(x, -a, z - 0.02), (x, -a * 0.35, z - 0.36), (x, a * 0.35, z - 0.36), (x, a, z - 0.02)], 0.018, 'Iron', IRON, seg=6)
            for y in (-a * 0.35, a * 0.35): m.box((x, y, z - 0.2), (0.07, 0.07, 0.34), 'Iron', IRON)
        m.cyl((0.0, 0.3, z - 0.28), 0.19, 0.95, 'Iron', IRON, seg=18, rot=(90, 0, 0), bevel=0.02)
    for c in bogies(l):
        ax = RAIL + WHEEL
        m.box((0, c, ax + 0.16), (1.9, 0.34, 0.2), 'Iron', IRON, bevel=0.015)
        for s in (-1, 1):
            x = s * (GAUGE + 0.23)
            m.slab([(c - BOGIE - 0.16, ax - 0.09), (c + BOGIE + 0.16, ax - 0.09), (c + BOGIE + 0.16, ax + 0.09), (c + 0.42, ax + 0.27), (c - 0.42, ax + 0.27), (c - BOGIE - 0.16, ax + 0.09)], 0.075, 'Iron', IRON, Matrix.Translation((x - 0.037, 0, 0)) @ turn(90, 0, 90), 0.012)
            for a in (-BOGIE, BOGIE): m.box((x + s * 0.05, c + a, ax), (0.12, 0.24, 0.23), 'Iron', mix(IRON, STEEL, 0.15), bevel=0.02)
            for a in (-0.18, 0, 0.18): m.cyl((x + s * 0.055, c + a, ax + 0.06), 0.065, 0.24, 'Iron', mix(IRON, STEEL, 0.3), seg=10)
    for s in (-1, 1): coupler(m, s * (l / 2), s)


def coupler(m, y, s):
    z = RAIL + 0.93
    m.box((0, y + s * 0.10, z), (0.17, 0.34, 0.17), 'Iron', IRON, bevel=0.02)
    m.box((0.02 * s, y + s * 0.30, z), (0.25, 0.16, 0.24), 'Iron', mix(IRON, STEEL, 0.25), bevel=0.04)
    m.tube([(0.35, y + s * 0.02, z - 0.02), (0.36, y + s * 0.16, z - 0.22), (0.30, y + s * 0.27, z - 0.28)], 0.03, 'Leather', '#26211d', seg=7, smooth_path=4)


def ladder(m, x, y, side, z0, z1, wide=0.4):
    """side: 'x' for one on a flank, 'y' for one on an end wall."""
    n = int((z1 - z0) / 0.34)
    for k in range(n + 1):
        z = z0 + (z1 - z0) * k / n
        if side == 'x':
            s = 1 if x > 0 else -1
            m.tube([(x, y - wide / 2, z), (x + s * 0.07, y - wide / 2, z), (x + s * 0.07, y + wide / 2, z), (x, y + wide / 2, z)], 0.013, 'Iron', IRON, seg=5)
        else:
            s = 1 if y > 0 else -1
            m.tube([(x - wide / 2, y, z), (x - wide / 2, y + s * 0.07, z), (x + wide / 2, y + s * 0.07, z), (x + wide / 2, y, z)], 0.013, 'Iron', IRON, seg=5)


def brake_wheel(m, x, y):
    """Stands up over the end of the roof, out of the way."""
    m.cyl((x, y, -0.6), 0.02, 1.5, 'Iron', IRON, seg=8)
    m.ring((x, y, 0.16), 0.17, 0.016, 'Iron', mix(IRON, RED, 0.3), seg=22, sides=6)
    for a in (0, 60, 120): m.box((x, y, 0.16), (0.33, 0.022, 0.016), 'Iron', IRON, rot=(0, 0, a))


def lantern(m, p, big=1.0):
    m.box((p[0], p[1], p[2] + 0.44 * big), (0.05, 0.05, 0.05), 'Iron', IRON)
    stored.take(m, 'lantern', Matrix.Translation(p) @ scale(big, big, big))


def bolts(m, points, r=0.016, col=IRON, axis='x'):
    for p in points: m.ball(p, (r * 0.6, r, r) if axis == 'x' else (r, r * 0.6, r), 'Iron', col, seg=6)


FLOOR, EAVE = -3.18, -0.46


def Boxcar():
    m = Model('Boxcar')
    l = LONG['Boxcar']; w = 1.4
    m.part = 'Body'
    walkway(m, l); roof(m, l, '#5b3f33'); under(m, l)
    # Upright boards, with a door on each side that stands open.
    door = 1.05
    for s in (-1, 1):
        for y0, y1 in ((-l / 2, -door), (door, l / 2)):
            n = round((y1 - y0) / 0.17); b = (y1 - y0) / n
            for i in range(n):
                tone = mix(RED, rnd.choice([BLACK, '#c98a5a', '#6e2b20']), rnd.uniform(0.0, 0.2))
                slabbed(m, (s * w, y0 + b * (i + 0.5), (FLOOR + EAVE) / 2), (0.05 + rnd.uniform(0, 0.006), b - 0.012, EAVE - FLOOR), 'Wood', tone, (FLOOR + 0.22, FLOOR + 0.8, EAVE - 0.75, EAVE - 0.28), bevel=0.005)
            m.box((s * (w - 0.05), (y0 + y1) / 2, (FLOOR + EAVE) / 2), (0.03, y1 - y0, EAVE - FLOOR), 'Wood', '#3d2219')
        for y in (-l / 2 + 0.06, -door - 0.06, door + 0.06, l / 2 - 0.06): m.box((s * (w + 0.035), y, (FLOOR + EAVE) / 2), (0.05, 0.12, EAVE - FLOOR), 'Wood', mix(RED, BLACK, 0.35), bevel=0.008)
        m.box((s * (w + 0.03), 0, FLOOR + 0.05), (0.06, l, 0.13), 'Wood', mix(RED, BLACK, 0.35), bevel=0.008)
        m.box((s * (w + 0.09), s * 0.6, EAVE - 0.03), (0.05, 5.2, 0.06), 'Iron', IRON, bevel=0.008)  # the door's rail
        dy = s * 1.95
        for i in range(12): m.box((s * (w + 0.10), dy - 1.02 + 0.17 * (i + 0.5), (FLOOR + EAVE) / 2 - 0.02), (0.045, 0.158, EAVE - FLOOR - 0.22), 'Wood', mix('#a1452f', rnd.choice([BLACK, '#c98a5a']), rnd.uniform(0, 0.18)), bevel=0.005, seg=1)
        for z in (FLOOR + 0.28, (FLOOR + EAVE) / 2, EAVE - 0.3): m.box((s * (w + 0.135), dy, z), (0.035, 2.0, 0.13), 'Wood', mix(RED, BLACK, 0.3), bevel=0.006)
        for z0, z1 in ((FLOOR + 0.34, (FLOOR + EAVE) / 2 - 0.06),): m.box((s * (w + 0.135), dy, (z0 + z1) / 2), (0.03, 2.05, 0.11), 'Wood', mix(RED, BLACK, 0.3), rot=(math.degrees(math.atan2(z1 - z0, 1.9)), 0, 0))
        m.text('COPPER CREEK', (s * (w + 0.03), -s * 3.2, -1.25), 0.40, 'Paint', '#e7d9b8', 0.012, (90, 0, 90 * s))
        m.text('No. 27', (s * (w + 0.03), -s * 3.2, -1.80), 0.30, 'Paint', '#e7d9b8', 0.012, (90, 0, 90 * s))
        ladder(m, s * (w + 0.06), s * (l / 2 - 0.36), 'x', FLOOR + 0.1, -0.52)
    m.box((0, 0, FLOOR + 0.02), (2 * w, l, 0.09), 'Wood', OAK)
    for s in (-1, 1):
        for i in range(17): slabbed(m, (-w + 2 * w * (i + 0.5) / 17, s * (l / 2 - 0.02), (FLOOR + EAVE) / 2), (2 * w / 17 - 0.012, 0.05, EAVE - FLOOR), 'Wood', mix(RED, rnd.choice([BLACK, '#c98a5a']), rnd.uniform(0, 0.2)), (FLOOR + 0.3, -1.8, EAVE - 0.4), bevel=0.005)
        m.slab([(-w - 0.02, 0), (w + 0.02, 0), (1.28, 0.2), (1.05, 0.31), (0, 0.36), (-1.05, 0.31), (-1.28, 0.2)], 0.05, 'Wood', mix(RED, BLACK, 0.2), Matrix.Translation((0, s * (l / 2 - 0.02) + 0.025, EAVE)) @ turn(90, 0, 0))
        ladder(m, 0.95 * s, s * (l / 2 + 0.02), 'y', FLOOR + 0.1, -0.35)
        brake_wheel(m, -1.12 * s, s * (l / 2 + 0.13))
    # What's in it, seen through the doors.
    for p, a, k in (((-0.55, 0.05, 0), 8, 0.95), ((0.72, -0.45, 0), -12, 0.80), ((-0.5, 0.0, 1.14), 24, 0.7), ((0.6, 1.0, 0), 5, 0.9), ((-0.6, -1.25, 0), 3, 1.0)): stored.take(m, 'crate', at((p[0], p[1], FLOOR + 0.065 + p[2]), (0, 0, a)) @ scale(k, k, k))
    for p in ((0.85, 0.32, 0), (0.05, -0.75, 0), (0.75, -1.35, 0)): stored.take(m, 'barrel', at((p[0], p[1], FLOOR + 0.065 + p[2])))
    lantern(m, (1.05, l / 2 + 0.16, -1.1)); lantern(m, (-1.05, -l / 2 - 0.16, -1.1))
    lit_by(m, tree_of(m), reach=1.1, rays=16, strong=0.72, sun=9)
    return m


def Coach():
    """The stored carriage: shorter, higher, on wooden-frame bogies, and with a roof to walk on."""
    m = Model('Coach')
    l = LONG['Coach']
    m.part = 'Body'
    walkway(m, l); under(m, l)
    up = (3.10 - 0.0) / 2.6
    place = Matrix.Translation((0, 0, -0.085 - 3.5 * up)) @ turn(0, 0, 90) @ scale(l / 14.72, 0.985, up)
    stored.take(m, 'carriage', place, keep=lambda lo, hi, mat: hi.z > 1.0 and hi.z < 3.55, cut=0.35)
    for s in (-1, 1):
        # Ribs over the roof's edge, a rail for a hand, and a sign.
        for y in np.arange(-l / 2 + 0.55, l / 2 - 0.3, 1.1): m.tube([(s * 1.0, y, -0.075), (s * 1.16, y, -0.095), (s * 1.18, y, -0.34)], 0.016, 'Iron', IRON, seg=5)
        lantern(m, (0.95 * s, s * (l / 2 + 0.16), -1.05))
        ladder(m, -0.92 * s, s * (l / 2 + 0.0), 'y', FLOOR + 0.1, -0.22)
        m.box((s * 1.475, 0, -0.62), (0.03, 3.3, 0.24), 'Paint', '#2c1a16', bevel=0.008)
        m.text('SUNSET LIMITED', (s * 1.49, 0, -0.62), 0.20, 'Brass', GOLD, 0.010, (90, 0, 90 * s))
        # A balcony at each end.
        m.box((0, s * (l / 2 + 0.12), FLOOR + 0.05), (2.5, 0.42, 0.07), 'Wood', OAK, bevel=0.01)
        for x in np.linspace(-1.2, 1.2, 9):
            if abs(x) > 0.4: m.cyl((x, s * (l / 2 + 0.31), FLOOR + 0.53), 0.013, 0.92, 'Iron', IRON, seg=6)
        for a, b in ((-1.2, -0.45), (0.45, 1.2)): m.tube([(a, s * (l / 2 + 0.31), FLOOR + 1.0), (b, s * (l / 2 + 0.31), FLOOR + 1.0)], 0.022, 'Brass', GOLD, seg=8)
    lit_by(m, tree_of(m), reach=1.1, rays=16, strong=0.72, sun=9, but=('Glow',))
    return m


def Express():
    """The last one, right behind the engine: iron, with bars before the windows."""
    m = Model('Express')
    l = LONG['Express']; w = 1.4
    m.part = 'Body'
    walkway(m, l); roof(m, l, '#33403a'); under(m, l)
    ys = np.linspace(-l / 2 + 0.05, l / 2 - 0.05, 9)
    slabbed(m, (0, 0, (FLOOR + EAVE) / 2), (2 * w, l, EAVE - FLOOR), 'Paint', GREEN, (FLOOR + 0.28, FLOOR + 0.6, -2.20, -1.84, -1.2, EAVE - 0.5, EAVE - 0.24), [y + d for y in ys for d in (-0.12, 0.12) if abs(y + d) < l / 2 - 0.05])
    for s in (-1, 1):
        x = s * (w + 0.012)
        for z, h in ((FLOOR + 0.08, 0.16), (-2.02, 0.09), (EAVE - 0.07, 0.14)): m.box((x, 0, z), (0.035, l, h), 'Iron', mix(GREEN, BLACK, 0.35), bevel=0.008)
        for z in (-1.955, -2.085, FLOOR + 0.175, EAVE - 0.155): m.box((x + s * 0.012, 0, z), (0.02, l - 0.06, 0.018), 'Brass', GOLD)
        for y in ys:
            m.box((x, y, (FLOOR + EAVE) / 2), (0.034, 0.10, EAVE - FLOOR), 'Iron', mix(GREEN, BLACK, 0.35), bevel=0.008)
            bolts(m, [(x + s * 0.018, y, z) for z in np.arange(FLOOR + 0.3, EAVE - 0.2, 0.3)], col=mix(GREEN, BLACK, 0.45))
        for k, (a, b) in enumerate(zip(ys, ys[1:])):
            c = (a + b) / 2
            if k in (1, 6):
                m.box((x, c, -1.30), (0.05, 0.72, 0.80), 'Iron', BLACK, bevel=0.01); m.box((x + s * 0.018, c, -1.30), (0.03, 0.60, 0.68), 'Glow', '#c98d45')
                for j in range(5): m.cyl((x + s * 0.045, c - 0.24 + 0.12 * j, -1.30), 0.014, 0.76, 'Iron', IRON, seg=6)
            if k in (3, 4):
                m.box((x + s * 0.01, c, -1.80), (0.05, 0.98, 2.30), 'Iron', mix(GREEN, '#0f1a16', 0.45), bevel=0.012)
                for z in (-2.7, -1.8, -0.9): m.box((x + s * 0.04, c, z), (0.03, 0.96, 0.10), 'Iron', IRON, bevel=0.008)
        m.box((x + s * 0.05, 0, -1.85), (0.06, 0.22, 0.30), 'Iron', IRON, bevel=0.02); m.ring((x + s * 0.09, 0, -1.90), 0.07, 0.012, 'Brass', GOLD, seg=16, sides=6, rot=(0, 90, 0))
        for d in (-1, 1): m.text('EXPRESS', (s * (w + 0.02), d * 2.35, -2.55), 0.30, 'Brass', GOLD, 0.012, (90, 0, 90 * s))
        lantern(m, (0.95 * s, s * (l / 2 + 0.16), -1.05)); ladder(m, -0.92 * s, s * (l / 2 + 0.02), 'y', FLOOR + 0.1, -0.35)
        m.box((0.0, s * (l / 2 + 0.02), -1.75), (0.75, 0.05, 2.1), 'Iron', mix(GREEN, '#0f1a16', 0.45), bevel=0.012)
    lit_by(m, tree_of(m), reach=1.1, rays=16, strong=0.72, sun=9, but=('Glow',))
    return m


# ---------------------------------------------------------------- the engine. Nought is where its coupling is, at the height of the roofs.

TENDER = 5.2
BIG = 0.86  # its driving wheels
DRIVERS = (-TENDER - 2.35, -TENDER - 4.35)
SMALL = 0.40
FRONT = (-TENDER - 6.25, -TENDER - 7.55)
TENDER_AXLES = (-0.85, -1.75, -3.45, -4.35)
CYL_Y = -TENDER - 6.9


def Engine():
    m = Model('Engine')
    m.part = 'Body'
    Y = -TENDER
    # The tender, full of coal.
    m.box((0, Y / 2, -3.02), (2.5, TENDER - 0.55, 0.22), 'Iron', IRON, bevel=0.02)
    for s in (-1, 1):
        m.box((s * 1.18, Y / 2, -2.28), (0.09, TENDER - 0.6, 1.30), 'Paint', '#233a33', bevel=0.025)
        for z in (-2.80, -1.78): m.box((s * 1.232, Y / 2, z), (0.012, TENDER - 1.0, 0.028), 'Brass', GOLD)
        for y in (-0.8, Y + 0.8): m.box((s * 1.232, y, -2.29), (0.012, 0.028, 1.05), 'Brass', GOLD)
        m.text('27', (s * 1.23, Y / 2, -2.28), 0.62, 'Brass', GOLD, 0.012, (90, 0, 90 * s))
        m.tube([(s * 1.21, -0.32, -1.62), (s * 1.21, Y + 0.32, -1.62)], 0.045, 'Iron', IRON, seg=8)
    for y in (-0.32, Y + 0.34): m.box((0, y, -2.35), (2.4, 0.08, 1.2), 'Paint', '#233a33', bevel=0.02)
    lumps = np.random.RandomState(3)
    m.blob([((x, y, -2.05 + 0.32 * math.cos(x * 1.2) * math.cos((y - Y / 2) * 0.55)), (0.42, 0.46, 0.34)) for x in (-0.75, -0.25, 0.25, 0.75) for y in np.arange(Y + 0.7, -0.5, 0.5)], 'Rock', '#1d1c1e', 0.07, 1, 1400, rough=0.07)
    for i in range(110):
        x, y = lumps.uniform(-1.05, 1.05), lumps.uniform(Y + 0.5, -0.5)
        r = lumps.uniform(0.06, 0.15)
        m.ball((x, y, -1.74 + 0.30 * math.cos(x * 1.2) * math.cos((y - Y / 2) * 0.55) + r * 0.2), (r, r * lumps.uniform(0.7, 1.2), r * 0.8), 'Rock', mix('#1b1a1c', '#3d3b40', lumps.rand()), seg=6, rot=tuple(lumps.uniform(0, 180, 3)))
    for c in ((TENDER_AXLES[0] + TENDER_AXLES[1]) / 2, (TENDER_AXLES[2] + TENDER_AXLES[3]) / 2):
        ax = RAIL + WHEEL
        for s in (-1, 1):
            m.box((s * 0.95, c, ax + 0.05), (0.08, 1.35, 0.2), 'Iron', IRON, bevel=0.02)
            for a in (-0.45, 0.45): m.box((s * 1.0, c + a, ax), (0.12, 0.24, 0.24), 'Iron', mix(IRON, STEEL, 0.15), bevel=0.02)
        m.box((0, c, ax + 0.3), (1.8, 0.3, 0.3), 'Iron', IRON)
    coupler(m, 0.0, 1); m.box((0, -0.2, RAIL + 1.0), (2.3, 0.2, 0.3), 'Wood', mix(RED, BLACK, 0.2), bevel=0.02)
    # The frame and the cab.
    bz = -2.42  # the middle of the boiler
    m.box((0, Y - 4.3, RAIL + 1.02), (1.05, 8.3, 0.22), 'Iron', IRON, bevel=0.02)
    cy0, cy1 = Y - 0.25, Y - 1.95
    m.box((0, (cy0 + cy1) / 2, -3.05), (2.6, cy0 - cy1 + 0.2, 0.12), 'Wood', OAK, bevel=0.01)
    for s in (-1, 1):
        m.box((s * 1.27, (cy0 + cy1) / 2, -2.60), (0.07, cy0 - cy1, 0.86), 'Wood', '#8c2f25', bevel=0.015)
        for y in (cy0 - 0.06, (cy0 + cy1) / 2, cy1 + 0.06): m.box((s * 1.27, y, -1.65), (0.08, 0.11, 1.1), 'Wood', '#8c2f25', bevel=0.012)
        m.box((s * 1.27, (cy0 + cy1) / 2, -1.16), (0.07, cy0 - cy1, 0.18), 'Wood', '#8c2f25', bevel=0.012)
        m.box((s * 1.313, (cy0 + cy1) / 2, -2.60), (0.012, cy0 - cy1 - 0.3, 0.55), 'Paint', '#6f231c'); m.text('27', (s * 1.32, (cy0 + cy1) / 2, -2.60), 0.36, 'Brass', GOLD, 0.01, (90, 0, 90 * s))
    m.box((0, cy1 + 0.03, -2.05), (2.5, 0.07, 1.95), 'Wood', '#8c2f25', bevel=0.012)
    for s in (-1, 1): m.box((s * 0.95, cy1 - 0.012, -1.5), (0.42, 0.03, 0.5), 'Glow', '#d99a4c')
    bm = bmesh.new()
    arc = [(x, -0.98 + 0.26 * math.cos(x / 1.52 * math.pi / 2)) for x in np.linspace(-1.52, 1.52, 13)]
    rows = [[bm.verts.new((x, y, z + dz)) for x, z in arc] for y, dz in ((cy0 + 0.35, 0), (cy1 - 0.28, 0), (cy1 - 0.28, -0.05), (cy0 + 0.35, -0.05))]
    for a, b in zip(rows, rows[1:] + rows[:1]):
        for i in range(12): bm.faces.new([a[i], a[i + 1], b[i + 1], b[i]])
    for i in (0, 12): bm.faces.new([r[i] for r in rows])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    m.add(bm, 'Paint', '#2a2523', smooth=30)
    # The boiler with its bands, domes and bell, and the tall stack.
    y0, y1 = cy1 + 0.05, Y - 7.35
    m.lathe([(0.76, -(y0)), (0.76, -(y0 - 1.25)), (0.68, -(y0 - 1.75)), (0.68, -(y1 + 1.0)), (0.70, -(y1 + 0.98)), (0.70, -y1 - 0.0), (0.62, -y1 + 0.03)], 'Paint', '#2c3438', (0, 0, bz), rot=(90, 0, 0), seg=36)
    m.lathe([(0.0, -y1 + 0.05), (0.30, -y1 + 0.075), (0.60, -y1 + 0.03), (0.62, -y1)], 'Iron', '#3a3736', (0, 0, bz), rot=(90, 0, 0), seg=36)
    m.ring((0, y1 - 0.05, bz), 0.50, 0.018, 'Iron', IRON, seg=28, sides=6, rot=(90, 0, 0))
    m.cyl((0, y1 - 0.075, bz), 0.12, 0.05, 'Brass', GOLD, seg=18, rot=(90, 0, 0), bevel=0.012)
    for y in (y0 - 1.9, y0 - 2.8, y0 - 3.7, y1 + 1.0): m.lathe([(0.69, -0.028), (0.70, -0.02), (0.70, 0.02), (0.69, 0.028)], 'Brass', GOLD, (0, y, bz), rot=(90, 0, 0), seg=36)
    for y, h, r in ((y0 - 0.75, 0.62, 0.30), (y0 - 3.2, 0.50, 0.25)):
        z = bz + (0.74 if y > y0 - 1 else 0.66)
        m.lathe([(r * 1.35, -0.08), (r * 1.15, 0.02), (r, 0.07), (r, h * 0.62), (r * 0.92, h * 0.80), (r * 0.6, h * 0.95), (0.0, h)], 'Brass', '#cfa04a', (0, y, z), seg=26)
    by = y0 - 2.2
    for s in (-1, 1): m.tube([(s * 0.20, by, bz + 0.64), (s * 0.20, by, bz + 0.98), (s * 0.14, by, bz + 1.10)], 0.022, 'Iron', IRON, seg=6, smooth_path=3)
    m.tube([(-0.17, by, bz + 1.08), (0.17, by, bz + 1.08)], 0.02, 'Iron', IRON, seg=6)
    m.lathe([(0.17, 0.0), (0.155, 0.03), (0.115, 0.13), (0.10, 0.22), (0.055, 0.27), (0.0, 0.28)], 'Brass', '#dcb04f', (0, by, bz + 0.80), seg=22, caps=False)
    sy = y1 + 0.52
    m.lathe([(0.30, -0.10), (0.24, 0.04), (0.20, 0.14), (0.20, 0.75), (0.24, 0.85), (0.50, 1.30), (0.54, 1.40), (0.52, 1.47), (0.38, 1.66), (0.30, 1.70), (0.29, 1.62), (0.29, 1.0)], 'Iron', '#2b2928', (0, sy, bz + 0.62), seg=34, caps=False)
    m.ring((0, sy, bz + 0.62 + 1.40), 0.54, 0.02, 'Brass', GOLD, seg=32, sides=6)
    # The lamp in front.
    lz = bz + 0.98
    m.box((0, y1 + 0.08, lz - 0.32), (0.34, 0.42, 0.05), 'Iron', IRON, bevel=0.01); m.box((0, y1 + 0.07, lz), (0.44, 0.42, 0.52), 'Paint', '#8c2f25', bevel=0.03)
    m.lathe([(0.21, 0.0), (0.235, 0.02), (0.235, 0.10), (0.20, 0.12)], 'Brass', GOLD, (0, y1 - 0.13, lz), rot=(90, 0, 0), seg=26); m.cyl((0, y1 - 0.25, lz), 0.195, 0.02, 'Glow', '#ffe3a0', seg=26, rot=(90, 0, 0))
    m.lathe([(0.10, 0), (0.12, 0.06), (0.05, 0.13), (0.0, 0.14)], 'Iron', IRON, (0, y1 + 0.07, lz + 0.26), seg=14)
    # Cylinders, running boards, pipes, and the cowcatcher.
    for s in (-1, 1):
        m.cyl((s * 1.02, CYL_Y, RAIL + 0.80), 0.27, 0.86, 'Paint', '#8c2f25', seg=24, rot=(90, 0, 0), bevel=0.02)
        for d in (-1, 1): m.cyl((s * 1.02, CYL_Y + d * 0.45, RAIL + 0.80), 0.285, 0.06, 'Brass', GOLD, seg=24, rot=(90, 0, 0), bevel=0.012)
        m.box((s * 1.00, CYL_Y, RAIL + 1.17), (0.40, 0.66, 0.24), 'Paint', '#8c2f25', bevel=0.02)
        m.box((s * 1.00, Y - 4.4, RAIL + 1.33), (0.42, 4.6, 0.05), 'Wood', PLANK, bevel=0.008)
        for y in DRIVERS:  # guards over the big wheels
            pts = [(s * 0.98, y + math.cos(a) * (BIG + 0.12), RAIL + BIG + math.sin(a) * (BIG + 0.12)) for a in np.linspace(0.45, math.pi - 0.45, 11)]
            for p, q in zip(pts, pts[1:]):
                p, q = Vector(p), Vector(q); d = (q - p)
                m.box((p + q) / 2, (0.34, d.length + 0.02, 0.03), 'Paint', '#8c2f25', rot=(math.degrees(math.atan2(d.z, d.y)), 0, 0), bevel=0.006)
        m.tube([(s * 0.74, y0 - 0.4, bz + 0.34), (s * 0.80, y0 - 2.0, bz + 0.30), (s * 0.78, y1 + 0.9, bz + 0.30)], 0.02, 'Brass', GOLD, seg=6)
        m.box((s * 1.0, Y - 4.4, RAIL + 0.94), (0.07, 1.4, 0.10), 'Iron', STEEL, bevel=0.01)
    ny = y1 - 0.35
    m.box((0, ny, RAIL + 0.92), (2.3, 0.24, 0.30), 'Wood', '#8c2f25', bevel=0.02)
    for i in range(-7, 8):
        x = i * 0.15
        reach = 1.25 * (1 - (abs(i) / 7.6) ** 1.3)
        m.tube([(x, ny - 0.10, RAIL + 0.88), (x * 0.99, ny - 0.14 - reach, RAIL + 0.16)], 0.036, 'Paint', '#a3372a', seg=6)
    m.tube([(x * 0.99, ny - 0.14 - 1.25 * (1 - (abs(i) / 7.6) ** 1.3), RAIL + 0.16) for i, x in ((i, i * 0.15) for i in range(-7, 8))], 0.05, 'Paint', '#7d2a20', seg=6)
    lit_by(m, tree_of(m), reach=1.0, rays=16, strong=0.72, sun=9, but=('Glow',))
    return m


def BigWheel():
    """A pair of driving wheels on their axle, which is nought. The pins for the rods are a quarter turn apart."""
    m = Model('BigWheel')
    r = BIG
    for s in (-1, 1):
        x = s * GAUGE
        m.lathe([(r - 0.10, -0.06), (r, -0.055), (r, 0.03), (r + 0.035, 0.045), (r + 0.035, 0.065), (r - 0.10, 0.07), (r - 0.10, -0.06)], 'Iron', STEEL, (x, 0, 0), rot=(0, -90 * s, 0), seg=44, caps=False)
        m.lathe([(r - 0.17, -0.045), (r - 0.09, -0.05), (r - 0.09, 0.05), (r - 0.17, 0.045), (r - 0.17, -0.045)], 'Paint', '#a3372a', (x, 0, 0), rot=(0, -90 * s, 0), seg=44, caps=False)
        m.cyl((x, 0, 0), 0.15, 0.16, 'Paint', '#a3372a', seg=20, rot=(0, 90, 0), bevel=0.02)
        a0 = 0 if s < 0 else 90
        for k in range(14):
            a = math.radians(a0 + k * 360 / 14)
            m.tube([(x, math.cos(a) * 0.12, math.sin(a) * 0.12), (x, math.cos(a) * (r - 0.13), math.sin(a) * (r - 0.13))], [0.036, 0.026], 'Paint', '#a3372a', seg=6)
        a = math.radians(a0)
        m.cyl((x + s * 0.10, math.cos(a) * 0.33, math.sin(a) * 0.33), 0.055, 0.22, 'Iron', STEEL, seg=12, rot=(0, 90, 0))
        w = [(math.cos(a + math.pi + t) * q, math.sin(a + math.pi + t) * q) for t, q in [(t, r - 0.15) for t in np.linspace(-0.62, 0.62, 9)] + [(0.5, 0.42), (-0.5, 0.42)]]
        m.slab(w, 0.08, 'Paint', '#8c2f25', Matrix.Translation((x - 0.04, 0, 0)) @ turn(90, 0, 90))
    m.cyl((0, 0, 0), 0.08, 2 * GAUGE, 'Iron', IRON, seg=12, rot=(0, 90, 0))
    lit_by(m, tree_of(m), reach=0.3, rays=14, strong=0.55)
    return m


def Wheels():
    """A pair of small ones."""
    m = Model('Wheels')
    r = WHEEL
    for s in (-1, 1):
        m.lathe([(0.0, -0.05), (0.09, -0.06), (0.10, -0.035), (r - 0.08, -0.025), (r - 0.06, -0.055), (r, -0.05), (r, 0.03), (r + 0.03, 0.045), (r + 0.03, 0.06), (r - 0.06, 0.06), (0.1, 0.04), (0, 0.04)], 'Iron', '#5d5c5b', (s * GAUGE, 0, 0), rot=(0, -90 * s, 0), seg=30)
        for k in range(5):
            a = k * 2 * math.pi / 5
            m.cyl((s * (GAUGE + 0.03), math.cos(a) * 0.23, math.sin(a) * 0.23), 0.055, 0.012, 'Iron', BLACK, seg=10, rot=(0, 90, 0))
    m.cyl((0, 0, 0), 0.055, 2 * GAUGE, 'Iron', IRON, seg=10, rot=(0, 90, 0))
    lit_by(m, tree_of(m), reach=0.25, rays=14, strong=0.5)
    return m


def Rod():
    """Joins the driving wheels on one side. Nought is its middle."""
    m = Model('Rod')
    d = abs(DRIVERS[0] - DRIVERS[1]) / 2
    m.box((0, 0, 0), (0.05, 2 * d, 0.10), 'Iron', STEEL, bevel=0.012); m.box((0.026, 0, 0), (0.01, 2 * d - 0.3, 0.045), 'Paint', '#a3372a')
    for s in (-1, 1): m.cyl((0, s * d, 0), 0.10, 0.07, 'Brass', GOLD, seg=18, rot=(0, 90, 0), bevel=0.01)
    lit_by(m, tree_of(m), reach=0.2, rays=12, strong=0.4)
    return m


def Coupler():
    """What's left hanging where a carriage was let go: a chain."""
    m = Model('Coupler')
    for i in range(7):
        m.tube([(math.cos(a) * 0.035, 0, -i * 0.085 + math.sin(a) * 0.058) if i % 2 else (0, math.cos(a) * 0.035, -i * 0.085 + math.sin(a) * 0.058) for a in np.linspace(0, 2 * math.pi, 11)], 0.011, 'Iron', STEEL, seg=5)
    return m
