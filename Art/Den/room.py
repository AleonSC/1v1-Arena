"""The living room: walls, what hangs on them, the porch, and where everything from props.py stands.

What feeds something that glows is in its alpha: 0 always on, 0.25 the lamps, 0.5 the porch.
"""
from base import *
import cabinet, four, kitchen, nook, props, random
from stored import plant, stored


def block(m, x0, x1, y0, y1, z0, z1, mat, col, **k):
    """A box by its corners on the floor plan: x to the right, y up, z to the TV's wall."""
    m.box((-(x0 + x1) / 2, -(z0 + z1) / 2, (y0 + y1) / 2), (abs(x1 - x0), abs(z1 - z0), abs(y1 - y0)), mat, col, **k)


DOOR_X, DOOR_W, DOOR_H = PLAN['door']
WINDOW = (0.62, 1.16, 1.0, 2.08)  # middle z, width, from, to
RAIL = 0.92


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
            for i in range(n): m.box((a + (i + 0.5) * w, 0.004, RAIL / 2), (w - 0.003, 0.024, RAIL), planks[0], shade(planks[1], 0.9 + 0.2 * ((i * 7 + int(a * 10)) % 5) / 4), bevel=0.004, seg=1)
            m.box(((a + b) / 2, -0.010, 0.05), (b - a, 0.022, 0.10), planks[0], rail, bevel=0.004, seg=1); m.box(((a + b) / 2, -0.014, RAIL), (b - a, 0.036, 0.045), planks[0], rail, bevel=0.008)
    m.box((length / 2, -0.03, tall - 0.035), (length, 0.06, 0.07), 'Paint', '#e9e0c9', bevel=0.02, seg=3)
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
            row.append(bm.verts.new((-(WIDE - out(u, t, held)), -z, top + (low - top) * t - 0.012 * held * math.sin(u * math.pi) + 0.004 * math.sin(u * folds * 2 * math.pi) * (t == 1))))
        rows.append(row)
    for a, b in zip(rows, rows[1:]):
        for i in range(n): bm.faces.new((a[i], a[i + 1], b[i + 1], b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.003); m.add(bm, 'Cloth', col, smooth=80, part='Curtain')
    for i in range(folds + 1): m.ring(spot(WIDE - CURTAIN - (0.012 if i % 2 else 0), side + way * W * (0.008 + 0.984 * i / folds), top + 0.016), 0.017, 0.0025, 'Steel', BRASS, rot=(90, 0, 0), seg=10, sides=4)
    # The band, and the hook that holds it.
    h, half = top + (low - top) * tied, W * 0.32 / 2 + 0.014; mid = side + way * (W * 0.02 + half - 0.014)
    keep, m.place = m.place, m.place @ Matrix.Translation(spot(WIDE - CURTAIN, mid, h)) @ turn(x=way * 9) @ scale(0.044 / half, 1, 2.1)
    m.ring((0, 0, 0), half, 0.0085, 'Cloth', '#c98f2c', seg=44, sides=8); m.place = keep
    end = side - way * 0.012; m.tube([spot(WIDE - CURTAIN, end + way * 0.006, h + 0.012), spot(WIDE - 0.09, end - way * 0.012, h + 0.022), spot(WIDE - 0.03, end - way * 0.014, h + 0.026)], 0.007, 'Cloth', '#c98f2c', seg=8, smooth_path=3)
    m.tube([spot(WIDE, end - way * 0.014, h + 0.020), spot(WIDE - 0.034, end - way * 0.014, h + 0.020), spot(WIDE - 0.042, end - way * 0.014, h + 0.040)], 0.005, 'Steel', BRASS, seg=8, smooth_path=3)


HALL = (-1.9, -0.9, 2.05, 1.5)  # the way to the rest of the house: from where to where, how high, and how far back


def near(m):
    """The wall behind the camera, with the hallway and the nook with the games. The game only shows it once you've turned round: see DenRoom.cs."""
    keep, m.part = m.part, 'Near'; x0, x1, top, back = HALL; mid, z = (x0 + x1) / 2, -DEEP - back
    wall(m, move(-WIDE, DEEP, 0), 2 * WIDE, [(WIDE - b, WIDE - a, 0, t) for a, b, t in (HALL[:3], (nook.LEFT, nook.RIGHT, nook.TOP))])
    for x in (x0 - 0.045, x1 + 0.045): block(m, x - 0.048, x + 0.048, 0, top + 0.09, -DEEP - 0.045, -DEEP + 0.036, 'Paint', '#efe7d2', bevel=0.008)
    block(m, x0 - 0.1, x1 + 0.1, top, top + 0.1, -DEEP - 0.03, -DEEP + 0.040, 'Paint', '#efe7d2', bevel=0.008)
    # Carpet, two walls, and a bedroom door at its end.
    m.quad([spot(x0, -DEEP, 0), spot(x0, z, 0), spot(x1, z, 0), spot(x1, -DEEP, 0)], 'Carpet', NEUTRAL)
    m.quad([spot(x0, -DEEP, 2.3), spot(x0, z, 2.3), spot(x1, z, 2.3), spot(x1, -DEEP, 2.3)][::-1], 'Plaster', '#e6dfce')
    wall(m, move(-x0, DEEP, 0) @ turn(z=-90) @ move(-back, 0, 0), back, []); wall(m, move(-x1, DEEP, 0) @ turn(z=90), back, []); wall(m, move(-x1, -z, 0), x1 - x0, [])
    block(m, mid - 0.42, mid + 0.42, 0, 2.02, z - 0.01, z + 0.035, 'Paint', '#efe7d2', bevel=0.008); block(m, mid - 0.36, mid + 0.36, 0.01, 1.96, z, z + 0.045, 'Paint', '#dcd2ba', bevel=0.004)
    for a, b in ((0.16, 0.84), (0.98, 1.80)):
        for s in (-1, 1): block(m, mid + s * 0.165 - 0.12, mid + s * 0.165 + 0.12, a, b, z + 0.04, z + 0.052, 'Paint', '#e8dfc8', bevel=0.006)
    m.ball(spot(mid + 0.29, z + 0.085, 0.94), 0.028, 'Steel', BRASS, seg=16); picture(m, 'PosterZombies', spot(mid - 0.02, z + 0.054, 1.40), 0.36, 0.54, rot=(0, 3, 0))
    # A switch, and what else hangs here.
    m.box(tuple(spot(-0.70, -DEEP + 0.006, 1.18)), (0.075, 0.012, 0.118), 'Gloss', '#efe7d2', bevel=0.003); m.box(tuple(spot(-0.70, -DEEP + 0.014, 1.186)), (0.012, 0.014, 0.026), 'Gloss', '#ffffff', bevel=0.002, rot=(-22, 0, 0))
    picture(m, 'PosterAces', spot(-2.52, -DEEP + 0.008, 1.74), 0.5, 0.75, rot=(0, 1.6, 0))
    nook.Walls(m, wall, block)
    m.part = keep


def Shell():
    m = Model('Shell'); r = random.Random(1)
    # Floor and ceiling.
    m.quad([(-WIDE, -DEEP, 0), (WIDE, -DEEP, 0), (WIDE, DEEP, 0), (-WIDE, DEEP, 0)], 'Carpet', NEUTRAL, cuts=5)
    m.quad([(WIDE, -DEEP, TALL), (-WIDE, -DEEP, TALL), (-WIDE, DEEP, TALL), (WIDE, DEEP, TALL)], 'Plaster', '#e6dfce', cuts=3)
    # The TV's wall (x runs from the room's right to its left), the right one, and the left one.
    dx0, dx1 = -DOOR_X - DOOR_W / 2, -DOOR_X + DOOR_W / 2
    far = move(WIDE, -DEEP, 0) @ turn(z=180)
    wall(m, far, 2 * WIDE, [(WIDE - dx1, WIDE - dx0, 0, DOOR_H)])
    wz, ww, w0, w1 = WINDOW
    wall(m, move(-WIDE, -DEEP, 0) @ turn(z=90), 2 * DEEP, [(DEEP - wz - ww / 2, DEEP - wz + ww / 2, w0, w1)])
    wall(m, move(WIDE, DEEP, 0) @ turn(z=-90), 2 * DEEP, [(a + DEEP, b + DEEP, y, kitchen.OPEN) for a, b, y in ((kitchen.HATCH0, kitchen.HATCH1, kitchen.BAR - 0.015), (kitchen.WAY0, kitchen.WAY1, 0))])
    kitchen.Room(m, wall, block); near(m)

    # The front door's frame, the step, and the porch behind it.
    for x in (DOOR_X - DOOR_W / 2 - 0.045, DOOR_X + DOOR_W / 2 + 0.045): block(m, x - 0.045, x + 0.045, 0, DOOR_H + 0.09, DEEP - 0.03, DEEP + 0.02, 'Paint', '#efe7d2', bevel=0.008)
    block(m, DOOR_X - DOOR_W / 2 - 0.1, DOOR_X + DOOR_W / 2 + 0.1, DOOR_H, DOOR_H + 0.1, DEEP - 0.034, DEEP + 0.02, 'Paint', '#efe7d2', bevel=0.008)
    for x in (DOOR_X - DOOR_W / 2, DOOR_X + DOOR_W / 2): block(m, x - 0.012, x + 0.012, 0, DOOR_H, DEEP, DEEP + 0.16, 'Paint', '#e4dbc4')
    block(m, DOOR_X - DOOR_W / 2, DOOR_X + DOOR_W / 2, DOOR_H - 0.012, DOOR_H + 0.012, DEEP, DEEP + 0.16, 'Paint', '#e4dbc4'); block(m, DOOR_X - DOOR_W / 2, DOOR_X + DOOR_W / 2, 0, 0.018, DEEP - 0.02, DEEP + 0.17, 'Steel', BRASS, bevel=0.005)
    keep, m.part = m.part, 'Porch'
    for i in range(11): block(m, DOOR_X - 1.5, DOOR_X + 1.9, -0.06, -0.02, DEEP + 0.17 + i * 0.145, DEEP + 0.17 + i * 0.145 + 0.138, 'Wood', shade('#7a6a58', 0.85 + 0.06 * (i * 3 % 5)), bevel=0.004, seg=1)
    for x in (DOOR_X - 1.3, DOOR_X + 0.85): block(m, x - 0.05, x + 0.05, -0.05, 2.5, DEEP + 1.55, DEEP + 1.65, 'Paint', '#e4dbc4', bevel=0.01)
    for a, b in ((DOOR_X - 1.3, DOOR_X - 0.62), (DOOR_X + 0.62, DOOR_X + 1.9)):
        block(m, a, b, 0.78, 0.84, DEEP + 1.56, DEEP + 1.64, 'Paint', '#e4dbc4', bevel=0.012); block(m, a, b, 0.08, 0.13, DEEP + 1.58, DEEP + 1.62, 'Paint', '#e4dbc4')
        for i in range(int((b - a) / 0.11)): block(m, a + 0.05 + i * 0.11, a + 0.075 + i * 0.11, 0.1, 0.8, DEEP + 1.585, DEEP + 1.615, 'Paint', '#e4dbc4')
    block(m, DOOR_X - 1.6, DOOR_X + 1.9, 2.42, 2.5, DEEP + 0.1, DEEP + 1.75, 'Paint', '#c9c0aa')
    m.lathe([(0.05, 0), (0.085, 0.03), (0.09, 0.09), (0.05, 0.12), (0, 0.12)], 'Glow', '#ffd090', c=(-DOOR_X, -DEEP - 0.75, 2.30), seg=20, alpha=0.5)
    m.part = keep

    # The window: frame, sill, curtains and rod.
    for z in (wz - ww / 2, wz + ww / 2, wz): block(m, WIDE - 0.018, WIDE + 0.09, w0, w1, z - 0.024, z + 0.024, 'Paint', '#f0e9d6', bevel=0.006, seg=1)
    for y in (w0, (w0 + w1) / 2, w1): block(m, WIDE - 0.02, WIDE + 0.09, y - 0.024, y + 0.024, wz - ww / 2 - 0.02, wz + ww / 2 + 0.02, 'Paint', '#f0e9d6', bevel=0.006, seg=1)
    block(m, WIDE - 0.13, WIDE + 0.06, w0 - 0.05, w0 - 0.02, wz - ww / 2 - 0.08, wz + ww / 2 + 0.08, 'Paint', '#f0e9d6', bevel=0.008)
    m.tube([spot(WIDE - CURTAIN, wz - ww / 2 - 0.26, w1 + 0.12), spot(WIDE - CURTAIN, wz + ww / 2 + 0.26, w1 + 0.12)], 0.011, 'Steel', BRASS, seg=10)
    for z in (wz - ww / 2 - 0.27, wz + ww / 2 + 0.27): m.ball(spot(WIDE - CURTAIN, z, w1 + 0.12), 0.024, 'Steel', BRASS, seg=14)
    for z in (wz - ww / 2 - 0.246, wz + ww / 2 + 0.246): m.tube([spot(WIDE, z, w1 + 0.085), spot(WIDE - CURTAIN * 0.6, z, w1 + 0.09), spot(WIDE - CURTAIN, z, w1 + 0.112)], 0.007, 'Steel', BRASS, seg=8, smooth_path=4); m.cyl(spot(WIDE - 0.004, z, w1 + 0.085), 0.022, 0.008, 'Steel', BRASS, rot=(0, 90, 0), seg=16)
    curtain(m, wz - ww / 2 - 0.23, wz - 0.10, w1 + 0.09, 0.80, '#a8432f', 1); curtain(m, wz + 0.10, wz + ww / 2 + 0.23, w1 + 0.09, 0.80, '#a8432f', 2)
    for z, c in ((wz - 0.36, '#c0563a'), (wz + 0.30, '#3f7a4d')):  # cactuses
        p = spot(WIDE - 0.05, z, w0 - 0.02); m.lathe([(0.028, 0), (0.038, 0.05), (0.042, 0.052), (0.04, 0.062), (0.03, 0.058), (0, 0.055)], 'Cloth', c, c=p, seg=18)
        m.lathe([(0.018, 0.05), (0.03, 0.075), (0.028, 0.11), (0.012, 0.135), (0, 0.138)], 'Plastic', '#4f8a4a', c=p, seg=20, wave=lambda a, t: 1 + 0.12 * math.cos(a * 10)); m.ball(p + Vector((0, 0, 0.14)), 0.009, 'Cloth', '#e4528f', seg=10)
    return m


def Sky():
    """Where you can see out: the window's glass, and round the porch. What's to be seen there is one picture, see outside.py. alpha: 1 is glass, 0 the open air."""
    m = Model('Sky'); m.part = 'Sky'
    wz, ww, w0, w1 = WINDOW; x, a, b = WIDE + 0.035, wz - ww / 2 - 0.024, wz + ww / 2 + 0.024
    m.quad([spot(x, a, w0 - 0.024), spot(x, b, w0 - 0.024), spot(x, b, w1 + 0.024), spot(x, a, w1 + 0.024)][::-1], 'Pane', '#1c2348', alpha=1)
    x0, x1, z0, z1, low, high = DOOR_X - 1.75, DOOR_X + 2.05, DEEP + 0.16, DEEP + 2.0, -1.3, 2.9
    for (ax, az), (bx, bz) in (((x0, z0), (x0, z1)), ((x0, z1), (x1, z1)), ((x1, z1), (x1, z0))): m.quad([spot(ax, az, low), spot(bx, bz, low), spot(bx, bz, high), spot(ax, az, high)], 'Pane', '#1c2348', alpha=0)
    return m


def Hanging():
    """Posters, clock, switch, fairy lights and what's tacked up beside them."""
    m = Model('Hanging'); r = random.Random(4)
    def pin(name, frame, x, y, w, h, tilt=0.0, tape=True):
        keep, m.place = m.place, m.place @ frame @ at((x, -0.006, y), (0, tilt, 0))
        picture(m, name, (0, 0, 0), w, h)
        if tape:
            for sx, sy in ((-1, 1), (1, 1), (-1, -1), (1, -1)): m.box((sx * (w / 2 - 0.012), -0.002, sy * (h / 2 - 0.012)), (0.05, 0.001, 0.02), 'Plastic', '#e9e2c0', rot=(0, 45 * sx * sy, 0))
        m.place = keep
    far = move(0, -DEEP, 0) @ turn(z=180); right = move(-WIDE, 0, 0) @ turn(z=90)
    # On the far wall x is the room's own; along the right wall it's -z.
    pin('PosterDeadAir', far, 0.06, 1.97, 0.50, 0.75, -1.2); pin('PosterApex', far, 0.72, 2.0, 0.50, 0.75, 0.8); pin('PosterZombies', far, 1.38, 1.96, 0.50, 0.75, 2.0)
    pin('PosterTightrope', right, 0.55, 1.76, 0.5, 0.75, 1.4); pin('PosterMasquerade', right, 1.16, 1.84, 0.48, 0.72, -2.2); pin('Calendar', right, -1.72, 1.62, 0.27, 0.36, 0, False)
    # Clock over the shelf, switch by the door.
    p = Vector((1.02, -DEEP, 2.27)); m.lathe([(0.135, 0), (0.137, 0.016), (0.125, 0.03), (0.119, 0.03), (0.117, 0.014), (0, 0.014)], 'Plastic', '#c0392f', c=p, rot=(-90, 0, 0), seg=36)
    bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv'); u0, v0, u1, v1 = cell('Clock'); n = 36
    ring = [bm.verts.new((math.cos(i * 2 * math.pi / n) * 0.118, math.sin(i * 2 * math.pi / n) * 0.118, 0)) for i in range(n)]; f = bm.faces.new(ring)
    for l in f.loops: l[lay].uv = (u0 + (u1 - u0) * (0.5 + l.vert.co.x / 0.24), v0 + (v1 - v0) * (0.5 + l.vert.co.y / 0.24))
    m.add(bm, 'Decal', (1, 1, 1), move(p.x, p.y + 0.016, p.z) @ turn(z=180) @ turn(x=90), smooth=1, uv='own')
    m.box((1.68, -DEEP + 0.004, 1.18), (0.075, 0.008, 0.118), 'Gloss', '#efe7d2', bevel=0.003); m.box((1.68, -DEEP + 0.011, 1.186), (0.012, 0.014, 0.026), 'Gloss', '#ffffff', bevel=0.002, rot=(-22, 0, 0))
    pts, bulbs = fairies(); m.tube(pts, 0.0028, 'Plastic', '#24482e', seg=5)
    for p, tone in bulbs:
        m.cyl(p + Vector((0, 0, -0.012)), 0.006, 0.016, 'Plastic', '#24482e', seg=8); m.lathe([(0.0055, 0), (0.0095, -0.012), (0.007, -0.028), (0, -0.036)][::-1], 'Glow', tone, c=p + Vector((0, 0, -0.018)), seg=10, alpha=0.0)
    # The wire down to the socket behind the shelf.
    m.tube([spot(-1.68, DEEP - 0.075, 2.5), spot(-1.64, DEEP - 0.02, 2.2), spot(-1.63, DEEP - 0.02, 0.4)], 0.0028, 'Plastic', '#24482e', seg=5)
    return m


def Rug():
    m = Model('Rug'); W, D = (2 * q for q in PLAN['rug'][1:])
    n = 20; bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv'); g = []
    for j in range(n + 1):
        for i in range(n + 1):
            u, v = i / n, j / n; g.append((bm.verts.new(((u - 0.5) * W, (v - 0.5) * D, 0.0138 + 0.0015 * math.sin(i * 1.7 + j) )), (1 - u, 1 - v)))
    for j in range(n):
        for i in range(n):
            q = [g[j * (n + 1) + i], g[j * (n + 1) + i + 1], g[(j + 1) * (n + 1) + i + 1], g[(j + 1) * (n + 1) + i]]; f = bm.faces.new([v for v, _ in q])
            for l, (_, uv) in zip(f.loops, q): l[lay].uv = uv
    m.add(bm, 'Rug', (1, 1, 1), smooth=80, uv='own')
    m.box((0, 0, 0.0055), (W - 0.004, D - 0.004, 0.0105), 'Cloth', '#141b33')
    r = random.Random(3)
    for s in (-1, 1):
        for i in range(86): y = -D / 2 + (i + 0.5) * D / 86; m.box((s * (W / 2 + 0.028), y, 0.004), (0.06, 0.009, 0.005), 'Cloth', '#e8dfc8', rot=(0, 0, r.uniform(-14, 14)))
    return m


def Furniture():
    m = Model('Furniture'); T = PLAN['things']
    def put(model, name, y=0.0, dx=0.0, dz=0.0, dturn=0.0):
        x, z, a = T[name]; m.merge(model, standing(x + dx, z + dz, y, a + dturn))
    put(props.Couch(), 'Couch'); put(props.Beanbag(), 'Beanbag'); put(props.Beanbag(), 'Beanbag2'); put(props.Shelf(), 'Shelf'); put(props.TvStand(), 'TvStand'); put(props.Clutter(), 'TvStand', 0.5)
    x, y, z = PLAN['screen'][:3]
    m.merge(props.Tv(), standing(x, z, y, 180))
    put(props.Console(), 'Console'); put(props.Dresser(), 'Dresser'); put(props.Radiator(), 'Radiator'); put(props.Records(), 'Records'); put(Rug(), 'Rug')
    for name, x, z, a in PLAN['litter']: m.merge(props.litter(name), standing(x, z, ground(x, z), a))
    put(stored('FloorLamp', alpha=0.25), 'FloorLamp'); put(stored('TableLamp', alpha=0.25), 'SideTable'); put(plant(), 'Plant'); put(cabinet.Cabinet(), 'Arcade'); put(stored('Guitar'), 'Guitar')
    x, z, a = T['SideTable']; m.merge(props.Phone(), standing(x - 0.13, z + 0.05, 0.57, 287)); cable(m, [spot(x + 0.03, z - 0.04, 0.006), spot(x + 0.10, z - 0.15, 0.006), spot(x + 0.22, z - 0.10, 0.006), spot(x + 0.42, z - 0.02, 0.006)], 0.0035)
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
    put(four.Table(), 'GameTable'); put(nook.GameShelf(), 'GameShelf'); put(four.Stool(four.CHERRY), 'StoolRed'); put(four.Stool(four.SUN), 'StoolYellow')
    # By the door: the mat, shoes, a bat.
    picture(m, 'Mat', spot(DOOR_X, 1.98, 0.014), 0.72, 0.36, rot=(-90, 0, 180)); m.box(spot(DOOR_X, 1.98, 0.006), (0.74, 0.38, 0.012), 'Cloth', '#5a3e26')
    props.Sneakers(m, spot(-2.84, 1.55), 78, '#24324f', '#e0a93a')
    m.merge(stored('Bat'), Matrix.Translation(spot(-1.67, 2.40, 0.42)) @ turn(x=6) @ turn(y=90))
    # Cables: the console to the TV, everything to a power strip.
    c = PLAN['things']['Console']
    cable(m, [spot(c[0] + 0.06, c[1] + 0.1, 0.02), spot(c[0] + 0.13, c[1] + 0.24, 0.006), spot(c[0] + 0.02, c[1] + 0.40, 0.006), spot(c[0] + 0.10, c[1] + 0.52, 0.006), spot(c[0] + 0.12, c[1] + 0.8, 0.05)], 0.0042)
    cable(m, [spot(c[0] - 0.05, c[1] + 0.1, 0.02), spot(c[0] - 0.12, c[1] + 0.30, 0.006), spot(c[0] - 0.34, c[1] + 0.34, 0.006), spot(-0.03, 1.98, 0.006), spot(-0.02, 2.3, 0.006)], 0.0035)
    p = spot(-0.02, 2.36); m.box(p + Vector((0, 0, 0.018)), (0.05, 0.22, 0.034), 'Plastic', '#e4dcc8', bevel=0.005); m.box(p + Vector((0, 0.09, 0.037)), (0.012, 0.018, 0.006), 'Glow', '#ff5a2a', alpha=0.0)
    x, z, _ = T['FloorLamp']; cable(m, [spot(x + 0.05, z + 0.1, 0.006), spot(x + 0.12, z + 0.2, 0.006), spot(x + 0.02, z + 0.3, 0.12)], 0.0035)
    return m


# Lamps: (set, kind, where, power, size, colour)
def fairies():
    """The string of lights along the top of the far wall and round the corner: its wire, and [(where a bulb hangs from it, colour)]."""
    tones = ['#ff4a3a', '#ffc23a', '#46d66a', '#4a9aff', '#ff6ad0']
    way = [(-1.68, DEEP - 0.075), (3.02, DEEP - 0.075), (3.02, 1.42)]; pts = []
    for (x0, z0), (x1, z1) in zip(way, way[1:]):
        n = round(math.hypot(x1 - x0, z1 - z0) / 0.56)
        for i in range(n):
            for s in range(8): t = (i + s / 8) / n; pts.append(spot(x0 + (x1 - x0) * t, z0 + (z1 - z0) * t, 2.50 - 0.085 * 4 * (s / 8) * (1 - s / 8)))
    pts.append(spot(*way[-1], 2.5))
    return pts, [(p, tones[i % 5]) for i, p in enumerate(pts[2::4])]


def lamps():
    T = PLAN['things']; out = []
    warm = (1.0, 0.66, 0.36)
    out += [('lamps', 'POINT', spot(T['FloorLamp'][0], T['FloorLamp'][1], 1.52), 46, 0.06, warm), ('lamps', 'POINT', spot(T['SideTable'][0], T['SideTable'][1], 0.90), 24, 0.05, warm)]
    out += [('lamps', 'AREA', Vector((0, 0, TALL - 0.03)), 16, 3.2, (1.0, 0.74, 0.48))]  # what comes back from the wall behind the camera
    return out + nook.lights()[0] + kitchen.lights()[0]


def Everything():
    m = Model('Room')
    for x in (Shell(), Hanging(), Furniture(), Sky()): m.merge(x, Matrix.Identity(4))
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


MOVING = [Door]
if __name__ == '__main__':
    kit.clear(); t = Everything(); print(t.faces())
