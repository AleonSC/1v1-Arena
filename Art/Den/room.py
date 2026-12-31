"""The living room: walls, what hangs on them, the porch, and where everything from props.py stands.

What feeds something that glows is in its alpha: 0 always on, 0.2 the floor lamp, 0.25 the lamp of the room it's in, 0.35 the lamp on the long table, 0.5 the porch. The living room's own is the one under the ceiling fan.
"""
from base import *
import four, hall, kitchen, lounge, nook, props, random
from stored import plant, stored


def block(m, x0, x1, y0, y1, z0, z1, mat, col, **k):
    """A box by its corners on the floor plan: x to the right, y up, z to the TV's wall."""
    m.box((-(x0 + x1) / 2, -(z0 + z1) / 2, (y0 + y1) / 2), (abs(x1 - x0), abs(z1 - z0), abs(y1 - y0)), mat, col, **k)


DOOR_X, DOOR_W, DOOR_H = PLAN['door']
WINDOW = (PLAN['yard'][4], PLAN['yard'][5], 0.0, PLAN['yard'][6])  # the sliding door to the yard: middle z, width, from, to
RAIL = 0.92
FIRE = PLAN['fire'][0], PLAN['fire'][2], PLAN['fire'][1]  # x, z and how high
LAVA = (lambda p: (-p.x, -p.y, p.z))(standing(PLAN['things']['Shelf'][0], PLAN['things']['Shelf'][1], 0, PLAN['things']['Shelf'][2]) @ Vector((0.45, -0.13, 1.05)))  # in front of the lava lamp on the shelf


def ahead_(far):
    """So far in front of the big TV's glass: x, z and how high."""
    (x, y, z), turn = PLAN['screen'][:3], math.radians(PLAN['screen'][5]); return x + far * math.sin(turn), z + far * math.cos(turn), y


BACKING = '#120c08'  # what's between the planks


def wall(m, frame, length, holes, paper=('Wallpaper', NEUTRAL), tall=TALL, planks=('Panel', '#8f5f38'), rail='#6b4326'):
    """One wall, seen from the front (-y), from x = 0 to length: planks below, paper above. holes: (x0, x1, z0, z1)."""
    keep, m.place = m.place, m.place @ frame
    xs = sorted({0, length} | {h[0] for h in holes} | {h[1] for h in holes})
    for a, b in zip(xs, xs[1:]):
        gaps = sorted((h[2], h[3]) for h in holes if h[0] < (a + b) / 2 < h[1])
        z = RAIL
        for lo, hi in gaps + [(tall, tall)]:
            if lo > z: m.quad([(a, 0, z), (b, 0, z), (b, 0, lo), (a, 0, lo)], *paper)
            z = max(z, hi)
        if (not gaps or gaps[0][0] > 0.05) and b - a > 0.2:  # what's narrower is all frame
            n = max(1, round((b - a) / 0.118)); w = (b - a) / n
            for i in range(n + 1): x0, x1 = max(a, a + i * w - 0.002), min(b, a + i * w + 0.002); m.quad([(x0, 0, 0), (x1, 0, 0), (x1, 0, RAIL), (x0, 0, RAIL)], 'Panel', BACKING)  # in between them, or you'd see right through
            for i in range(n): m.box((a + (i + 0.5) * w, 0.004, RAIL / 2), (w - 0.003, 0.024, RAIL), planks[0], shade(planks[1], 0.9 + 0.2 * ((i * 7 + int(a * 10)) % 5) / 4), bevel=0.004, seg=1)
            m.box(((a + b) / 2, -0.010, 0.05), (b - a, 0.022, 0.10), 'Panel', rail, bevel=0.004, seg=1); m.box(((a + b) / 2, -0.014, RAIL), (b - a, 0.036, 0.045), 'Panel', rail, bevel=0.008)
    m.box((length / 2, -0.03, tall - 0.035), (length, 0.06, 0.07), 'Panel', TIMBER, bevel=0.02, seg=3)
    m.place = keep


CURTAIN = 0.175  # how far the rod is from the wall: the folds pass in front of the sill


def curtain(m, z0, z1, top, low, col, seed):
    """Hangs from rings along the right wall, between two places along it, held to its outer side by a band."""
    n, tied = 56, 0.62; down = (0, 0.12, 0.23, 0.33, 0.41, 0.47, 0.52, 0.56, 0.59, 0.62, 0.65, 0.68, 0.72, 0.76, 0.81, 0.87, 0.93, 1); bm = bmesh.new(); rows = []; side, way = (z0, 1) if seed % 2 else (z1, -1); W = z1 - z0; folds = 8
    def out(u, t, held):  # how far a fold is from the wall
        a = u * folds * 2 * math.pi + 0.5 * math.sin(t * 3 + seed) * t
        return CURTAIN + (0.019 + 0.007 * t) * (1 - 0.4 * held) * math.cos(a) + 0.004 * math.sin(u * 31 + t * 5 + seed) * t
    for t in down:
        held = math.exp(-((t - tied) / (0.20 if t < tied else 0.13)) ** 2); wide = (1 - 0.68 * held) * (1 if t < tied else 0.80 + 0.20 * held); row = []
        for i in range(n + 1):
            u = i / n; z = side + way * W * (0.02 * held + u * wide)
            row.append(bm.verts.new((-(RIGHT - out(u, t, held)), -z, top + (low - top) * t - 0.012 * held * math.sin(u * math.pi) + 0.004 * math.sin(u * folds * 2 * math.pi) * (t == 1))))
        rows.append(row)
    for a, b in zip(rows, rows[1:]):
        for i in range(n): bm.faces.new((a[i], a[i + 1], b[i + 1], b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.003); m.add(bm, 'Cloth', col, smooth=80, part='Curtain')
    for i in range(folds + 1): m.ring(spot(RIGHT - CURTAIN - (0.012 if i % 2 else 0), side + way * W * (0.008 + 0.984 * i / folds), top + 0.016), 0.017, 0.0025, 'Steel', BRASS, rot=(90, 0, 0), seg=10, sides=4)
    # The band, and the hook that holds it.
    h, half = top + (low - top) * tied, W * 0.32 / 2 + 0.014; mid = side + way * (W * 0.02 + half - 0.014)
    keep, m.place = m.place, m.place @ Matrix.Translation(spot(RIGHT - CURTAIN, mid, h)) @ turn(x=way * 9) @ scale(0.044 / half, 1, 2.1)
    m.ring((0, 0, 0), half, 0.0085, 'Cloth', '#c98f2c', seg=44, sides=8); m.place = keep
    end = side - way * 0.012; m.tube([spot(RIGHT - CURTAIN, end + way * 0.006, h + 0.012), spot(RIGHT - 0.09, end - way * 0.012, h + 0.022), spot(RIGHT - 0.03, end - way * 0.014, h + 0.026)], 0.007, 'Cloth', '#c98f2c', seg=8, smooth_path=3)
    m.tube([spot(RIGHT, end - way * 0.014, h + 0.020), spot(RIGHT - 0.034, end - way * 0.014, h + 0.020), spot(RIGHT - 0.042, end - way * 0.014, h + 0.040)], 0.005, 'Steel', BRASS, seg=8, smooth_path=3)


def near(m):
    """The wall behind the camera, with the hallway and the nook with the games. The game only shows it once you've turned round: see DenRoom.cs."""
    keep, m.part = m.part, 'Near'; x0, x1, top = hall.X0, hall.X1, hall.TOP
    wall(m, move(-RIGHT, DEEP, 0), WIDE + RIGHT, [(RIGHT - b, RIGHT - a, 0, t) for a, b, t in ((x0, x1, top), (nook.LEFT, nook.RIGHT, nook.TOP))])
    for x in (x0 - 0.045, x1 + 0.045): block(m, x - 0.048, x + 0.048, 0, top + 0.09, -DEEP - 0.045, -DEEP + 0.036, 'Panel', TIMBER, bevel=0.008)
    block(m, x0 - 0.1, x1 + 0.1, top, top + 0.1, -DEEP - 0.03, -DEEP + 0.040, 'Panel', TIMBER, bevel=0.008)
    m.merge(lounge.Framed('PosterAces', *FILM, '#2b1a10'), Matrix.Translation(spot(-2.52, -DEEP + 0.020, 1.80)), part='Near')
    nook.Walls(m, wall, block); hall.Rooms(m, wall, block)
    m.part = keep


def Shell():
    m = Model('Shell'); r = random.Random(1)
    # Floor and ceiling.
    m.quad([(-RIGHT, -DEEP, 0), (WIDE, -DEEP, 0), (WIDE, DEEP, 0), (-RIGHT, DEEP, 0)], 'Carpet', NEUTRAL, cuts=5)
    m.quad([(WIDE, -DEEP, TALL), (-RIGHT, -DEEP, TALL), (-RIGHT, DEEP, TALL), (WIDE, DEEP, TALL)], 'Plaster', '#e6dfce', cuts=3)
    # The fireplace's wall (x runs from the room's right to its left), the right one, and the left one.
    dx0, dx1 = -DOOR_X - DOOR_W / 2, -DOOR_X + DOOR_W / 2
    far = move(WIDE, -DEEP, 0) @ turn(z=180)
    wall(m, far, WIDE + RIGHT, [(WIDE - dx1, WIDE - dx0, 0, DOOR_H)])
    wz, ww, w0, w1 = WINDOW
    wall(m, move(-RIGHT, -DEEP, 0) @ turn(z=90), 2 * DEEP, [(DEEP - wz - ww / 2, DEEP - wz + ww / 2, w0, w1)])
    wall(m, move(WIDE, DEEP, 0) @ turn(z=-90), 2 * DEEP, [(a + DEEP, b + DEEP, y, kitchen.OPEN) for a, b, y in ((kitchen.HATCH0, kitchen.HATCH1, kitchen.BAR - 0.015), (kitchen.WAY0, kitchen.WAY1, 0))])
    kitchen.Room(m, wall, block); near(m); FanMount(m)
    hall.plate(m, far, PLAN['switches']['Fan'][0] + WIDE, PLAN['switches']['Fan'][2], 'switch')

    # The front door's frame, the step, and the porch behind it.
    for x in (DOOR_X - DOOR_W / 2 - 0.045, DOOR_X + DOOR_W / 2 + 0.045): block(m, x - 0.045, x + 0.045, 0, DOOR_H + 0.09, DEEP - 0.03, DEEP + 0.02, 'Panel', TIMBER, bevel=0.008)
    block(m, DOOR_X - DOOR_W / 2 - 0.1, DOOR_X + DOOR_W / 2 + 0.1, DOOR_H, DOOR_H + 0.1, DEEP - 0.034, DEEP + 0.02, 'Panel', TIMBER, bevel=0.008)
    for x in (DOOR_X - DOOR_W / 2, DOOR_X + DOOR_W / 2): block(m, x - 0.012, x + 0.012, 0, DOOR_H, DEEP, DEEP + 0.16, 'Panel', TIMBER)
    block(m, DOOR_X - DOOR_W / 2, DOOR_X + DOOR_W / 2, DOOR_H - 0.012, DOOR_H + 0.012, DEEP, DEEP + 0.16, 'Panel', TIMBER); block(m, DOOR_X - DOOR_W / 2, DOOR_X + DOOR_W / 2, 0, 0.018, DEEP - 0.02, DEEP + 0.17, 'Steel', BRASS, bevel=0.005)
    keep, m.part = m.part, 'Porch'
    for i in range(11): block(m, DOOR_X - 1.5, DOOR_X + 1.9, -0.06, -0.02, DEEP + 0.17 + i * 0.145, DEEP + 0.17 + i * 0.145 + 0.138, 'Wood', shade('#7a6a58', 0.85 + 0.06 * (i * 3 % 5)), bevel=0.004, seg=1)
    for x in (DOOR_X - 1.3, DOOR_X + 0.85): block(m, x - 0.05, x + 0.05, -0.05, 2.5, DEEP + 1.55, DEEP + 1.65, 'Paint', '#e4dbc4', bevel=0.01)
    for a, b in ((DOOR_X - 1.3, DOOR_X - 0.62), (DOOR_X + 0.62, DOOR_X + 1.9)):
        block(m, a, b, 0.78, 0.84, DEEP + 1.56, DEEP + 1.64, 'Paint', '#e4dbc4', bevel=0.012); block(m, a, b, 0.08, 0.13, DEEP + 1.58, DEEP + 1.62, 'Paint', '#e4dbc4')
        for i in range(int((b - a) / 0.11)): block(m, a + 0.05 + i * 0.11, a + 0.075 + i * 0.11, 0.1, 0.8, DEEP + 1.585, DEEP + 1.615, 'Paint', '#e4dbc4')
    block(m, DOOR_X - 1.6, DOOR_X + 1.9, 2.42, 2.5, DEEP + 0.1, DEEP + 1.75, 'Paint', '#c9c0aa')
    m.lathe([(0.05, 0), (0.085, 0.03), (0.09, 0.09), (0.05, 0.12), (0, 0.12)], 'Glow', '#ffd090', c=(-DOOR_X, -DEEP - 0.75, 2.30), seg=20, alpha=0.5)
    m.part = keep

    # The sliding door: its frame and track, curtains and rod. The two leaves are a model of their own: see Slider().
    for z in (wz - ww / 2, wz + ww / 2): block(m, RIGHT - 0.022, RIGHT + 0.10, w0, w1 + 0.03, z - 0.035, z + 0.035, 'Panel', TIMBER, bevel=0.006, seg=1)
    block(m, RIGHT - 0.026, RIGHT + 0.10, w1, w1 + 0.07, wz - ww / 2 - 0.035, wz + ww / 2 + 0.035, 'Panel', TIMBER, bevel=0.006, seg=1)
    block(m, RIGHT - 0.02, RIGHT + 0.10, 0, 0.022, wz - ww / 2, wz + ww / 2, 'Steel', '#a9adb1', bevel=0.004)
    m.tube([spot(RIGHT - CURTAIN, wz - ww / 2 - 0.26, w1 + 0.12), spot(RIGHT - CURTAIN, wz + ww / 2 + 0.26, w1 + 0.12)], 0.011, 'Steel', BRASS, seg=10)
    for z in (wz - ww / 2 - 0.27, wz + ww / 2 + 0.27): m.ball(spot(RIGHT - CURTAIN, z, w1 + 0.12), 0.024, 'Steel', BRASS, seg=14)
    for z in (wz - ww / 2 - 0.246, wz + ww / 2 + 0.246): m.tube([spot(RIGHT, z, w1 + 0.085), spot(RIGHT - CURTAIN * 0.6, z, w1 + 0.09), spot(RIGHT - CURTAIN, z, w1 + 0.112)], 0.007, 'Steel', BRASS, seg=8, smooth_path=4); m.cyl(spot(RIGHT - 0.004, z, w1 + 0.085), 0.022, 0.008, 'Steel', BRASS, rot=(0, 90, 0), seg=16)
    curtain(m, wz - ww / 2 - 0.23, wz - ww / 2 + 0.16, w1 + 0.09, 0.03, '#a8432f', 1); curtain(m, wz + ww / 2 - 0.16, wz + ww / 2 + 0.23, w1 + 0.09, 0.03, '#a8432f', 2)
    return m


def Sky():
    """What you see round the porch: a picture, see outside.py. alpha: 1 is glass, 0 the open air."""
    m = Model('Sky'); m.part = 'Sky'
    x0, x1, z0, z1, low, high = DOOR_X - 1.75, DOOR_X + 2.05, DEEP + 0.16, DEEP + 2.0, -1.3, 2.9
    for (ax, az), (bx, bz) in (((x0, z0), (x0, z1)), ((x0, z1), (x1, z1)), ((x1, z1), (x1, z0))): m.quad([spot(ax, az, low), spot(bx, bz, low), spot(bx, bz, high), spot(ax, az, high)], 'Pane', '#1c2348', alpha=0)
    return m


def Pinned(name, w, h, tape=True):
    """A poster, taped to the wall."""
    m = Model(name); picture(m, name, (0, 0, 0), w, h)
    if tape:
        for sx, sy in ((-1, 1), (1, 1), (-1, -1), (1, -1)): m.box((sx * (w / 2 - 0.012), -0.002, sy * (h / 2 - 0.012)), (0.05, 0.001, 0.02), 'Plastic', '#e9e2c0', rot=(0, 45 * sx * sy, 0))
    return m


def Framed(name, picture_, w, h):
    m = Model(name); m.merge(lounge.Framed(picture_, w, h, '#2b1a10'), Matrix.Identity(4)); return m


def Clock():
    m = Model('Clock'); m.lathe([(0.135, 0), (0.137, 0.016), (0.125, 0.03), (0.119, 0.03), (0.117, 0.014), (0, 0.014)], 'Plastic', '#c0392f', rot=(90, 0, 0), seg=36)
    bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv'); u0, v0, u1, v1 = cell('Clock'); n = 36
    ring = [bm.verts.new((math.cos(i * 2 * math.pi / n) * 0.118, math.sin(i * 2 * math.pi / n) * 0.118, 0)) for i in range(n)]; f = bm.faces.new(ring)
    for l in f.loops: l[lay].uv = (u0 + (u1 - u0) * (0.5 + l.vert.co.x / 0.24), v0 + (v1 - v0) * (0.5 + l.vert.co.y / 0.24))
    m.add(bm, 'Decal', (1, 1, 1), move(0, -0.016, 0) @ turn(x=90), smooth=1, uv='own')
    return m


def Rug():
    """An oval one, braided."""
    return lounge.Oval(*(2 * q for q in PLAN['rug'][1:]), ['#d9a441', '#a8432f', '#e8dfc8', '#1f4d4a', '#c98f2c', '#7a2f2a', '#e8dfc8', '#1f4d4a'])


def leaning(m):
    """The potted plant, with the leaves that reached into your bedroom bent back from the wall."""
    v = m.bins[('Body', 'Plastic')]['v']; far = DEEP + PLAN['things']['Plant'][1] - 0.10  # from its middle to a hand's width from the wall, which is behind it
    for i, (x, y, z) in enumerate(v):
        if y > far: v[i] = (x, far + 0.09 * math.tanh((y - far) / 0.09), z)
    return m


FAN = PLAN['fan']  # the middle of its blades: x, z and how high
FANLIGHT = spot(FAN[0], FAN[1], FAN[2] - 0.20)  # the middle of the lights under it


def tulips(out):
    """Where its four lights are, from there, and so far further out."""
    return [Vector((math.cos(math.radians(a)) * (0.120 + out), math.sin(math.radians(a)) * (0.120 + out), -0.035 - out * 0.6)) for a in (45, 135, 225, 315)]


def FanMount(m):
    """What doesn't turn of the ceiling fan: its rod, its motor, and four lights in glass tulips. The blades are a model of their own: see Fan()."""
    c = spot(FAN[0], FAN[1], 0); y = FAN[2]; brass = lambda profile, up, **k: m.lathe(profile, 'Steel', BRASS, c=c + Vector((0, 0, up)), seg=36, **k)
    brass([(0.072, 0), (0.070, 0.022), (0.050, 0.050), (0.020, 0.062), (0, 0.062)], TALL, rot=(180, 0, 0)); m.cyl(c + Vector((0, 0, (TALL + y + 0.10) / 2)), 0.012, TALL - y - 0.10, 'Steel', BRASS, seg=14)
    brass([(0, 0.015), (0.098, 0.015), (0.112, 0.030), (0.112, 0.078), (0.092, 0.100), (0.030, 0.116), (0, 0.116)], y); m.ring(c + Vector((0, 0, y + 0.054)), 0.1125, 0.004, 'Steel', shade(BRASS, 0.75), seg=40, sides=6)
    brass([(0, -0.170), (0.030, -0.166), (0.052, -0.146), (0.056, -0.112), (0.046, -0.088), (0.070, -0.062), (0.082, -0.034), (0.076, -0.018), (0, -0.018)], y); m.ball(c + Vector((0, 0, y - 0.176)), 0.012, 'Steel', BRASS, seg=14)
    for p in tulips(0.0):
        way = Vector((p.x, p.y, 0)).normalized(); base = c + Vector((0, 0, y - 0.135)); neck = c + Vector((0, 0, y - 0.20)) + way * 0.094 + Vector((0, 0, 0.020)); m.tube([base + way * 0.045, base + way * 0.078 + Vector((0, 0, 0.012)), neck], 0.009, 'Steel', BRASS, seg=10, smooth_path=4)
        down = (way * 0.62 + Vector((0, 0, -0.78))).normalized(); keep, m.place = m.place, m.place @ Matrix.Translation(neck) @ Vector((0, 0, 1)).rotation_difference(down).to_matrix().to_4x4()
        m.lathe([(0, -0.012), (0.022, -0.010), (0.026, 0.010), (0.024, 0.018)], 'Steel', BRASS, seg=24)
        glass = [(0.022, 0.012), (0.040, 0.028), (0.052, 0.056), (0.053, 0.082), (0.060, 0.104), (0.068, 0.114)]; m.lathe(glass, 'Glow', '#ffe0ae', seg=32, caps=False, alpha=0.25); m.lathe([(q - 0.003, h) for q, h in glass][::-1], 'Glow', '#ffecc8', seg=32, caps=False, alpha=0.25)
        m.place = keep
    # Two chains to pull at.
    for a, low in ((20, 0.36), (200, 0.32)): q = c + Vector((math.cos(math.radians(a)) * 0.050, math.sin(math.radians(a)) * 0.050, y - 0.14)); m.tube([q, q + Vector((0.006, 0, -0.01)), q + Vector((0.006, 0, 0.14 - low))], 0.0016, 'Steel', BRASS, seg=6); m.ball(q + Vector((0.006, 0, 0.135 - low)), (0.007, 0.007, 0.012), 'Wood', OAK, seg=10)


def Fan():
    """The five blades of the ceiling fan and what they're screwed to. They turn round the origin: see DenRoom.cs."""
    m = Model('Fan'); m.part = 'Fan'; m.lathe([(0, -0.016), (0.086, -0.016), (0.096, -0.006), (0.096, 0.010), (0, 0.010)], 'Steel', shade(BRASS, 0.9), seg=36)
    n = 14; side = [(0.170 + 0.45 * i / n, 0.052 + 0.016 * i / n) for i in range(n + 1)]; tip = [(0.62 + 0.032 * math.sin(math.radians(a)), 0.068 * math.cos(math.radians(a))) for a in range(15, 180, 15)]
    outline = [(x, -w) for x, w in side] + [(x, -w) for x, w in tip] + [(x, w) for x, w in side[::-1]]
    for k in range(5):
        keep, m.place = m.place, m.place @ turn(z=k * 72)
        for s in (-1, 1): m.tube([(0.080, s * 0.016, -0.004), (0.125, s * 0.030, -0.010), (0.165, s * 0.036, -0.006), (0.215, s * 0.020, -0.004)], 0.0065, 'Steel', BRASS, seg=8, smooth_path=4)
        m.place = m.place @ turn(x=11); m.slab(outline, 0.007, 'Wood', '#7a4a2a', bevel=0.002)
        m.box((0.200, 0, -0.003), (0.070, 0.062, 0.005), 'Steel', BRASS, bevel=0.002)
        for q in ((0.18, 0.018), (0.18, -0.018), (0.222, 0.0)): m.cyl((*q, -0.0065), 0.0055, 0.003, 'Steel', shade(BRASS, 0.7), seg=10)
        m.place = keep
    return m


def sign_():
    """Where the game's name hangs, over the fireplace."""
    x, z, a = PLAN['things']['Fireplace']; return standing(x, DEEP - 0.232, 0, a)


def Furniture():
    m = Model('Furniture'); T = PLAN['things']
    def put(model, name, y=0.0, dx=0.0, dz=0.0, dturn=0.0):
        x, z, a = T[name]; m.merge(model, standing(x + dx, z + dz, y, a + dturn))
    put(props.TvStand(), 'TvStand'); put(props.Clutter(), 'TvStand', 0.5)
    x, y, z = PLAN['screen'][:3]
    m.merge(props.Tv(), standing(x, z, y, PLAN['screen'][5]))
    put(props.Console(), 'Console'); x, z, a = T['Fireplace']
    m.merge(lounge.Fireplace(), standing(x, DEEP, 0, a)); m.merge(lounge.Mantel(), standing(x, DEEP - 0.20, 1.318, a)); m.merge(lounge.Sign(), sign_())
    # The board over the bar.
    x, y, z = PLAN['cups']; m.merge(props.Trophies(), standing(x + 0.17, z, y, 90))
    # At the left end of the bar: a really small TV, and the console from before. Both plugs are in the side of the hatch.
    x, y, z, *_, a, cx, cy, cz = PLAN['screen2']; end = kitchen.HATCH0; on = lambda x, z, up=0.005: spot(x, z, cy + up)
    m.merge(props.TinyTv(), standing(x, z, y, a)); m.merge(props.Console2(), standing(cx, cz, cy, a))
    cable(m, [on(x - 0.165, z - 0.02, 0.06), on(x - 0.185, z - 0.05, 0.02), on(x - 0.165, z - 0.15), on(cx - 0.125, cz + 0.13), on(cx - 0.13, cz + 0.06, 0.01), on(cx - 0.095, cz + 0.04, 0.02)], 0.0035)
    cable(m, [on(x - 0.165, z + 0.05, 0.05), on(x - 0.19, z + 0.03, 0.01), on(x - 0.195, z - 0.14), on(x - 0.19, z - 0.34), on(-3.27, end + 0.08), on(-3.20, end + 0.040, 0.02), on(-3.185, end + 0.030, 0.10)], 0.0035)
    cable(m, [on(cx - 0.095, cz - 0.06, 0.02), on(cx - 0.12, cz - 0.10), on(cx - 0.06, cz - 0.145), on(-3.155, end + 0.036, 0.02), on(-3.155, end + 0.030, 0.10)], 0.0035)
    m.box(on(-3.17, end + 0.026, 0.115), (0.115, 0.012, 0.075), 'Plastic', '#e4dcc8', bevel=0.004, seg=1)
    # For two who wait: the table in the nook. What stands on it moves, so it's the game that puts it there: see four.py and games.py.
    for model, name in ((four.Table(), 'GameTable'), (nook.GameShelf(), 'GameShelf'), (four.Stool(four.CHERRY), 'StoolRed'), (four.Stool(four.SUN), 'StoolYellow')): put(model, name, nook.UP)
    # Cables: the console to the TV, everything to a power strip. By the numbers of when the TV stood at (0.75, 2.17) and looked straight along the room.
    c = (0.75, 1.42); room_, m = m, Model('cables')
    cable(m, [spot(c[0] + 0.06, c[1] + 0.1, 0.02), spot(c[0] + 0.13, c[1] + 0.24, 0.006), spot(c[0] + 0.02, c[1] + 0.40, 0.006), spot(c[0] + 0.10, c[1] + 0.52, 0.006), spot(c[0] + 0.12, c[1] + 0.8, 0.05)], 0.0042)
    cable(m, [spot(c[0] - 0.05, c[1] + 0.1, 0.02), spot(c[0] - 0.12, c[1] + 0.30, 0.006), spot(c[0] - 0.34, c[1] + 0.34, 0.006), spot(-0.03, 1.98, 0.006), spot(-0.02, 2.3, 0.006)], 0.0035)
    p = spot(-0.02, 2.36); m.box(p + Vector((0, 0, 0.018)), (0.05, 0.22, 0.034), 'Plastic', '#e4dcc8', bevel=0.005); m.box(p + Vector((0, 0.09, 0.037)), (0.012, 0.018, 0.006), 'Glow', '#ff5a2a', alpha=0.0)
    x, z, a = T['TvStand']; room_.merge(m, standing(x, z, 0, a) @ standing(0.75, 2.17, 0, 180).inverted()); m = room_
    for _, _, model, place, part in movable(): m.merge(model, place, part=part)
    return m


FILM = 0.42, 0.63  # how large, without its frame
FILMS_UP = [('Poster' + n, label, x, 1.88) for n, label, x in (('Taken', 'Taken', -0.47), ('Zombies', 'Grave Shift', 0.19), ('Hang', 'Hang Time', 0.85), ('Train', 'Last Train', 2.90), ('Dress', 'Dress Code', 3.53), ('Masquerade', 'Masquerade', 4.16))]


def movable():
    """What the lobby's editor can move (GameManager.DenEdit.cs), and decor.py cuts out of the baked room for it: (name, what the editor calls it, model, where it stands, the part it's baked in).
    Each is made at (0, 0, 0), like everything that's put on the floor plan. A name here is a part of Room.fbx, so it can't be one of the others."""
    T, out = PLAN['things'], []
    def put(name, label, model, place, part='Body'): out.append((name, label, model, place, part))
    def thing(name, label, model, *more):  # more: what belongs to it, but is made where it lies in the room
        x, z, a = T[name]; home = standing(x, z, 0, a)
        for extra in more: model.merge(extra, home.inverted())
        put(name, label, model, home)
    def wires(*ways):
        m = Model('wire')
        for way in ways: cable(m, way, 0.0035)
        return m
    thing('Couch', 'Couch', props.Couch()); thing('Beanbag', 'Bean bag', props.Beanbag()); thing('Loveseat', 'Loveseat', lounge.Loveseat()); thing('CoffeeTable', 'Coffee table', lounge.CoffeeTable()); thing('Shelf', 'Bookshelf', props.Shelf())
    x, z, a = T['SofaTable']; more = Model('more'); more.merge(lounge.OnTable(), standing(x, z, 0, a)); more.merge(props.Phone(), standing(*PLAN['phone'][:2], 0.76, a + 8))
    lx, lz, _ = table_lamp(); thing('SofaTable', 'Long table', lounge.SofaTable(), more, wires([spot(lx + 0.10, lz, 0.77), spot(lx + 0.155, lz + 0.01, 0.74), spot(lx + 0.165, lz + 0.03, 0.30), spot(lx + 0.16, lz + 0.05, 0.006), spot(lx + 0.16, lz + 0.40, 0.006)]))
    x, z, _ = T['FloorLamp']; thing('FloorLamp', 'Floor lamp', stored('FloorLamp', alpha=0.2), wires([spot(x + 0.10, z + 0.05, 0.006), spot(x + 0.20, z + 0.10, 0.006), spot(RIGHT - 0.03, z + 0.12, 0.12)]))
    thing('Rug', 'Rug', Rug()); thing('Plant', 'Potted plant', leaning(plant())); thing('Fern', 'Fern', plant()); thing('Guitar', 'Guitar', stored('Guitar')); thing('Records', 'Records', props.Records()); thing('Coats', 'Coat rack', props.Coats())
    seen = set(); called = {'Cup': 'Popcorn cup', 'Cola': 'Cola can', 'Lime': 'Lime soda', 'Tapes': 'Tapes', 'Mags': 'Magazines', 'Mag': 'Magazine', 'CartGrey': 'Grey cartridge', 'CartBlack': 'Black cartridge'}
    for name, x, z, a in PLAN['litter']: put(name + '2' if name in seen else name, called.get(name, name), props.litter(name), standing(x, z, ground(x, z), a)); seen.add(name)
    # On the round table.
    x, z, _ = T['CoffeeTable']
    for name, was, dx, dz, a in (('Popcorn', 'Popcorn', -0.07, 0.13, 11), ('Lime2', 'Lime', 0.19, 0.02, 200), ('Cola', 'Cola', -0.10, -0.17, 60), ('Mag', 'Mag', 0.10, -0.15, 30)): put(name, called.get(was, was), props.litter(was), standing(x + dx, z + dz, 0.4055, a))
    # By the door: the mat, a bat, and shoes under the coats.
    m = Model('Mat'); picture(m, 'Mat', (0, 0, 0.014), 0.72, 0.36, rot=(-90, 0, 180)); m.box((0, 0, 0.006), (0.74, 0.38, 0.012), 'Cloth', '#5a3e26'); put('Doormat', 'Doormat', m, Matrix.Translation(spot(DOOR_X, 1.98)))
    m = Model('Sneakers'); props.Sneakers(m, (0, 0, 0), 0, '#24324f', '#e0a93a'); put('Sneakers', 'Sneakers', m, Matrix.Translation(spot(T['Coats'][0] + 0.03, 2.32)) @ turn(z=8))
    m = Model('Bat'); m.merge(stored('Bat'), move(0, 0, 0.42) @ turn(x=6) @ turn(y=90)); put('Bat', 'Baseball bat', m, Matrix.Translation(spot(-1.67, 2.40)))
    # On the walls. On the far one x is the room's own; along the right one it's -z.
    far, right, hall_ = move(0, -DEEP, 0) @ turn(z=180), move(-RIGHT, 0, 0) @ turn(z=90), spot(hall.X0 + 0.026, 0)
    behind = move(0, DEEP, 0)  # the near wall: there x is minus the room's
    def pin(name, label, frame, x, y, w, h, tilt=0.0, tape=True, part='Body'): put(name, label, Pinned(name, w, h, tape), frame @ at((x, -0.006, y), (0, tilt, 0)), part)
    # Films, framed and level: one row on either side of the chimney.
    for name, label, x, y in FILMS_UP: put(name, 'Poster: ' + label, Framed(name, name, *FILM), far @ at((x, -0.020, y)))
    # In the kitchen, over the table.
    put('Clock', 'Wall clock', Clock(), move(3.55, -kitchen.FAR, 1.88) @ turn(z=180)); pin('Calendar', 'Calendar', move(0, -kitchen.FAR, 0) @ turn(z=180), -3.55, 1.44, 0.27, 0.36, 0, False)
    # Down the hallway, either side of the bedroom's door but never across it, and the family, across from it.
    for name, label, along in (('PosterApex', 'Apex Rush', 3.62), ('PosterFair', "Pop 'Em", 4.26), ('PosterPosts', 'Post Haste', 4.90), ('PosterMonologue', 'The Monologue', 6.54)): put(name, 'Poster: ' + label, Framed(name, name, 0.40, 0.60), Matrix.Translation(hall_ + Vector((0.006, along, 1.55))) @ turn(z=-90), 'Near')
    for name, z, y, w, h, who in hall.PHOTOS: put(name, 'Photo', hall.Photo(w, h, who), Matrix.Translation(spot(hall.X1 - 0.026, z, y)) @ turn(z=90), 'Near')
    # On the shelf in the nook.
    x, z, a = T['GameShelf']
    for name, label, model, place, size in nook.ornaments(): m = Model(name); m.merge(model, scale(size)); put(name, label, m, standing(x, z, nook.UP, a) @ place, 'Near')
    return out


def table_lamp():
    """The bulb of the lamp on the long table behind the couch: x, z and how high."""
    p = standing(*PLAN['things']['SofaTable'][:2], 0, PLAN['things']['SofaTable'][2]) @ Vector((-0.60, 0, 0.76 + 0.37)); return -p.x, -p.y, p.z


# Lamps: (which one, kind, where, power, size, colour). Each is switched by itself, so light.py also keeps apart what comes from which: LAMPS there.
def lamps():
    T = PLAN['things']; out = []
    warm = (1.0, 0.66, 0.36)
    out += [('floor', 'POINT', spot(T['FloorLamp'][0], T['FloorLamp'][1], 1.52), 46, 0.06, warm), ('table', 'POINT', spot(*table_lamp()), 24, 0.05, warm)]
    out += [('fan', 'POINT', FANLIGHT + p, 11, 0.045, (1.0, 0.72, 0.44)) for p in tulips(0.0)]
    out += [(which, 'AREA', Vector((-(RIGHT - WIDE) / 2, 0, TALL - 0.03)), power, 3.4, (1.0, 0.74, 0.48)) for which, power in (('floor', 12.5), ('table', 6.5))]  # what comes back from the wall behind the camera
    return out + nook.lights()[0] + kitchen.lights()[0] + hall.lights()[0]


def Everything():
    m = Model('Room')
    for x in (Shell(), Furniture(), Sky()): m.merge(x, Matrix.Identity(4))
    return m


# ---------------------------------------------------------------- what moves

def Door():
    """The leaf: its hinge is at the origin, and it reaches to the room's right (-x here). Its inside looks along +y."""
    m = Model('Door'); W, H, D = DOOR_W - 0.03, DOOR_H - 0.025, 0.044; c = '#a8362a'
    m.box((-W / 2, 0, H / 2 + 0.012), (W, D, H), 'Paint', c, bevel=0.004)
    for s in (-1, 1):
        for x0, x1, z0, z1 in ((0.12, 0.44, 0.16, 0.86), (0.49, 0.81, 0.16, 0.86), (0.12, 0.44, 1.0, 1.42), (0.49, 0.81, 1.0, 1.42)):
            m.box((-(x0 + x1) / 2, s * D / 2, (z0 + z1) / 2), (x1 - x0, 0.016, z1 - z0), 'Paint', shade(c, 0.9), bevel=0.008, seg=2); m.box((-(x0 + x1) / 2, s * (D / 2 + 0.004), (z0 + z1) / 2), (x1 - x0 - 0.07, 0.014, z1 - z0 - 0.07), 'Paint', c, bevel=0.006, seg=2)
        # A fan of panes at the top.
        m.box((-W / 2, s * D / 2, 1.72), (0.68, 0.012, 0.34), 'Paint', shade(c, 0.85), bevel=0.005)
        for k in range(3): x = -(0.12 + 0.115 + k * 0.23); q = [(x - 0.095, s * (D / 2 + 0.0095), 1.585), (x + 0.095, s * (D / 2 + 0.0095), 1.585), (x + 0.095, s * (D / 2 + 0.0095), 1.855), (x - 0.095, s * (D / 2 + 0.0095), 1.855)]; m.quad(q[::-s], 'Pane', '#1c2348', part='Sky', alpha=1)
        m.lathe([(0.03, 0), (0.03, 0.006), (0.012, 0.012), (0.012, 0.03), (0.027, 0.04), (0.03, 0.055), (0.02, 0.07), (0, 0.072)], 'Steel', BRASS, c=(-W + 0.07, s * D / 2, 0.98), rot=(-90 if s > 0 else 90, 0, 0), seg=22)
        m.cyl((-W + 0.07, s * (D / 2 + 0.004), 1.12), 0.024, 0.01, 'Steel', BRASS, rot=(90, 0, 0), seg=20)
    m.box((-W + 0.10, D / 2 + 0.012, 1.24), (0.12, 0.006, 0.012), 'Steel', BRASS, bevel=0.002, seg=1)  # the chain's rail
    for z in (0.22, 1.0, 1.82): m.cyl((0.004, D / 2 - 0.004, z), 0.009, 0.09, 'Steel', BRASS, seg=12)
    m.box((-W / 2, 0, 0.93), (0.27, D + 0.012, 0.05), 'Steel', BRASS, bevel=0.004)  # letters
    return m


def Slider():
    """The sliding door's two leaves, where they are when it's shut. 'Slide' is the near one, which the game pushes over 'Fixed' (DenYard.cs). Timber on the inside, painted like the rest of the house on the outside."""
    m = Model('Slider'); wz, ww, w0, w1 = WINDOW; w1 += 0.02  # they reach into the frame, or there'd be light in between
    for part, x, a, b in (('Fixed', RIGHT + 0.115, wz - 0.03, wz + ww / 2), ('Slide', RIGHT + 0.072, wz - ww / 2, wz + 0.03)):
        m.part = part
        for x0, x1, mat, col in ((x - 0.018, x, 'Panel', TIMBER), (x, x + 0.018, 'Paint', '#e9e2d0')):
            for z in (a + 0.040, b - 0.040): block(m, x0, x1, 0.022, w1, z - 0.040, z + 0.040, mat, col, bevel=0.004, seg=1)
            for y, h in ((0.022, 0.09), (w1 - 0.065, 0.065)): block(m, x0 + 0.001, x1 - 0.001, y, y + h, a + 0.06, b - 0.06, mat, col, bevel=0.004, seg=1)
        m.quad([spot(x, a + 0.05, 0.08), spot(x, b - 0.05, 0.08), spot(x, b - 0.05, w1 - 0.04), spot(x, a + 0.05, w1 - 0.04)], 'Glass', '#ffffff')
    z = wz - ww / 2 + 0.050  # a grip on the inside, and a plate on the outside, where there's no room for one: it slides past the other leaf
    m.tube([spot(x - 0.018, z, 0.90), spot(x - 0.052, z, 0.92), spot(x - 0.052, z, 1.14), spot(x - 0.018, z, 1.16)], 0.008, 'Steel', BRASS, seg=10, smooth_path=4); block(m, x + 0.017, x + 0.0205, 0.90, 1.16, z - 0.015, z + 0.015, 'Steel', BRASS)
    return m


MOVING = [Door, Slider]
if __name__ == '__main__':
    kit.clear(); t = Everything(); print(t.faces())
