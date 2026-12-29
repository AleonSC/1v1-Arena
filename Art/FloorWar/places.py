"""The bedroom and the sandbox, with their light. What stands where comes from maps.json, which Tools/ToyPoses writes. In this order:

    python3 places.py build Bedroom     the room with its light-map coordinates -> work/Bedroom.blend and Bedroom.fbx
    python3 places.py light Bedroom     its light, half a minute to a few -> work/Bedroom.npz
    python3 places.py pack Bedroom      -> BedroomLight.png, BedroomAir.png
    python3 places.py mat               PlayMat.png, before the bedroom is built

Both pictures hold sqrt(light / 4): Light what falls on everything that never moves, by its second texture coordinates; Air what falls on
something small that does, six centimetres up, seen from above. What moves or breaks isn't in here (see gear.py): it gets its light from
Air and its shadow from the game.
"""
import time
from gear import *
_ = sys.modules['base']; sys.modules['base'] = den; sys.path.append(os.path.join(HERE, '..', 'Heist')); import bake; sys.modules['base'] = _
MAPS = json.load(open(os.path.join(HERE, 'maps.json'))) if os.path.exists(os.path.join(HERE, 'maps.json')) else []
NAMES = ('Home', 'Bedroom', 'Sandbox')
SIZE, TOP = 2048, 4.0
# What Air covers: from this x and z, so wide and so deep. ToyPlace.cs has the same.
FROM, SPAN, FINE = (-4.2, -3.2), (8.2, 6.4), .0125
X = lambda x: x + MID
C, HX, HZ, R = -.55, .55, .52, .30  # the railway's loop, as in Sim/Rails.cs


# ---------------------------------------------------------------- the bedroom

def mat():
    """PlayMat.png: a town to drive through, as every child's bedroom had one."""
    from PIL import Image, ImageDraw
    W, H = 2048, 1706; s = 2; im = Image.new('RGB', (W * s, H * s), (96, 158, 78)); d = ImageDraw.Draw(im); r = np.random.default_rng(4); road, line, grass = (92, 96, 104), (240, 232, 200), (96, 158, 78); q = lambda *v: [k * s for k in v]
    for _ in range(1000): x, y = r.integers(0, W), r.integers(0, H); d.ellipse(q(x, y, x + 9, y + 5), (84, 144, 68))
    for lake in ([(1440, 90), (1700, 60), (1880, 170), (1840, 330), (1600, 380), (1450, 260)], [(140, 1330), (330, 1270), (450, 1410), (370, 1560), (180, 1550)]): d.polygon([(x * s, y * s) for x, y in lake], (92, 168, 214)); d.line([(x * s, y * s) for x, y in lake + lake[:2]], (206, 196, 140), 12 * s, 'curve')
    ways = [[(0, 460), (W, 460)], [(0, 1200), (W, 1200)], [(330, 0), (330, H)], [(1720, 460), (1720, H)], [(1024, 0), (1024, 460)], [(1024, 1200), (1024, H)]]
    for (a, b), (c, e) in ways: d.line(q(a, b, c, e), road, 108 * s)
    for (a, b), (c, e) in ways:
        n = int(max(c - a, e - b) / 60)
        for k in range(n): x, y = a + (c - a) * k / n, b + (e - b) * k / n; d.line(q(x, y, x + (30 if c > a else 0), y + (30 if e > b else 0)), line, 7 * s)
    for x, y in ((330, 460), (1720, 460), (330, 1200), (1720, 1200), (1024, 460), (1024, 1200)): d.ellipse(q(x - 88, y - 88, x + 88, y + 88), road); d.ellipse(q(x - 26, y - 26, x + 26, y + 26), (214, 92, 70), line, 5 * s)
    for x, y, c, roof in ((60, 140, (228, 196, 130), (190, 70, 54)), (560, 110, (214, 220, 226), (70, 110, 170)), (1180, 120, (232, 160, 120), (120, 70, 50)), (1840, 700, (236, 222, 170), (170, 60, 90)), (60, 720, (210, 226, 236), (60, 130, 120)), (560, 1350, (240, 206, 140), (200, 90, 40)), (1240, 1380, (226, 180, 190), (110, 80, 150)), (1830, 1360, (220, 224, 214), (60, 100, 150))):
        d.rectangle(q(x, y, x + 160, y + 170), c); d.polygon([(a * s, b * s) for a, b in ((x - 18, y + 50), (x + 80, y - 40), (x + 178, y + 50))], roof); d.rectangle(q(x + 60, y + 105, x + 98, y + 170), (110, 70, 50))
        for w in (18, 112): d.rectangle(q(x + w, y + 70, x + w + 30, y + 100), (150, 200, 226), (250, 246, 236), 3 * s)
    for _ in range(60):
        x, y = r.integers(30, W - 60), r.integers(30, H - 60)
        if all(im.getpixel((int(x + a) * s, int(y + b) * s)) in (grass, (84, 144, 68)) for a in (-26, 0, 26) for b in (-26, 0, 26)): d.ellipse(q(x - 24, y - 24, x + 24, y + 24), (52, 118, 58)); d.ellipse(q(x - 14, y - 18, x + 8, y + 4), (74, 142, 72))
    a = np.asarray(im.resize((W, H), Image.LANCZOS), np.float32); n = r.normal(0, 1, (H, W, 1)); from scipy.ndimage import gaussian_filter; n = gaussian_filter(n, (.8, .8, 0)); a = a * (1 + .05 * n / n.std())  # felt
    Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(os.path.join(OUT, 'PlayMat.png'), optimize=True)


def rail(s):
    """A place on the loop, s from 0 to 1, clockwise from its far end's middle: x and z from the middle, and which way the train looks."""
    a, b, q = HX - R, HZ - R, R * math.pi / 2; legs = [a, q, 2 * b, q, 2 * a, q, 2 * b, q, a]; far = (s % 1) * sum(legs)
    for k, l in enumerate(legs):
        if far <= l or k == 8: break
        far -= l
    if k in (0, 8): return far - (a if k else 0), C + HZ, 90
    if k == 2: return HX, C + b - far, 180
    if k == 4: return a - far, C - HZ, 270
    if k == 6: return -HX, C - b + far, 0
    cx, cz, yaw = {1: (a, C + b, 90), 3: (a, C - b, 180), 5: (-a, C - b, 270), 7: (-a, C + b, 0)}[k]; yaw += 90 * far / l; r = math.radians(yaw - 90); return cx + R * math.sin(r), cz + R * math.cos(r), yaw


def furnish(m, i, high=0.0, skip=('Blocks', 'Weak')):
    """What's on the map and neither moves nor breaks."""
    for what, look, x, z, turn_, hx, hz, breaks in MAPS[i]['things']:
        if what in skip: continue
        w = standing(x, z, high, turn_); keep = m.place
        if what == 'Box': bring(m, 'FloorWar/Things', 'Shoebox%d' % look, standing(x, z, high, 90 - 180 * look), paint=SIDES[look])
        else:
            m.place = w
            if what == 'Wall': Wall(m, hx, look)
            else: STILL[what](m, look)
        m.place = keep


def Bedroom():
    m = Model('Bedroom'); dice = np.random.default_rng(6); part = lambda p: setattr(m, 'part', p); slab = lambda x0, x1, z0, z1, h0, h1, mat, col, bevel=.004, **k: m.box(spot(X((x0 + x1) / 2), (z0 + z1) / 2, (h0 + h1) / 2), (x1 - x0, z1 - z0, h1 - h0), mat, col, bevel, **k)
    for i in range(-23, 23):
        cut = dice.uniform(-1.6, 1.2)
        for a, b in ((-3.3, cut), (cut, 2.45)): slab(i * .15 + .001, i * .15 + .149, a + .001, b - .001, -.022, 0, 'Panel', shade('#a8713f', dice.uniform(.86, 1.10)), .0015, seg=1)
    slab(-3.5, 3.5, -3.3, 2.5, -.05, -.004, 'Paint', '#2a1a10', 0)
    q = [spot(X(x), z, .004) for x, z in ((1.62, .80), (-1.62, .80), (-1.62, -1.90), (1.62, -1.90))]; m.quad([tuple(p) for p in q], 'PlayMat', (1, 1, 1), uv=(1, 1, 0, 0)); slab(-1.645, 1.645, -1.925, .825, -.001, .0036, 'Cloth', '#2c5f8a', .001)
    # The railway: wood, with a groove for each wheel.
    N = 128; P = [rail(i / N) for i in range(N)]
    def strip(o0, o1, h0, h1, col):
        bm = bmesh.new(); rows = []
        for x, z, yaw in P: r = math.radians(yaw + 90); rows.append([bm.verts.new(spot(X(x + math.sin(r) * o), z + math.cos(r) * o, h)) for o, h in ((o0, h0), (o0, h1), (o1, h1), (o1, h0))])
        for a, b in zip(rows, rows[1:] + rows[:1]):
            for k in range(3): bm.faces.new((a[k], a[k + 1], b[k + 1], b[k]))
        bm.normal_update()
        if sum(f.normal.z for f in bm.faces) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
        m.add(bm, 'Wood', col, smooth=35)
    strip(-.068, .068, .003, .012, '#b57f48')
    for a, b in ((-.068, -.050), (-.034, .034), (.050, .068)): strip(a, b, .012, .018, '#d9a86c')
    for i in range(12): x, z, yaw = rail((i + .5) / 12); m.box(spot(X(x), z, .0118), (.004, .1365, .0128), 'Paint', '#7a4a28', rot=(0, 0, 90 - yaw))
    # The three spots: a jigsaw, the platform inside the loop, and a comic. ToyMarks.Ground knows how high they are.
    (ax, az), (bx, bz), (cx, cz) = [(x - MID, z) for x, z in MAPS[1]['spots']]; cols = ['#58b7d8', '#8fd12f', '#ffd23c', '#ff8f5a']
    for i in range(4):
        for j in range(4):
            if (i, j) in ((3, 0), (0, 3)): continue
            p = spot(X(ax + (i - 1.5) * .092), az + (j - 1.5) * .092, .0065); c = shade(cols[(i * 2 + j) % 4], dice.uniform(.93, 1.05)); m.box(p, (.0905, .0905, .007), 'Paint', c, .0015, 1)
            if i < 3 and (i + 1, j) != (3, 0): m.cyl(p + Vector((-.050, 0, .0003)), .015, .0074, 'Paint', c, seg=18)
            if j < 3 and (i, j + 1) != (0, 3): m.cyl(p + Vector((0, -.050, .0003)), .015, .0074, 'Paint', c, seg=18)
    for x, z, t in ((ax + .25, az - .19, 30), (ax - .25, az + .18, -50)): m.box(spot(X(x), z, .0065), (.0905, .0905, .007), 'Paint', cols[0 if x > ax else 3], .0015, 1, rot=(0, 0, t))
    for k in range(5): slab(bx - .20, bx + .20, bz - .13 + k * .052 + .0008, bz - .13 + (k + 1) * .052 - .0008, .002, .0115, 'Wood', shade('#c9b8a0', dice.uniform(.9, 1.08)), .0015, seg=1)
    for e in (-1, 1): slab(bx - .20, bx + .20, bz + e * .112 - .008, bz + e * .112 + .008, .0110, .0122, 'Paint', '#ffc21a', 0)
    m.text('STATION', spot(X(bx), bz - .070, .0118), .046, 'Paint', '#7a3f2a', .0005, (0, 0, 180), fine=2)
    for k, x, z, t in ((0, -.05, .02, -14), (2, .10, -.05, 20)): bring(m, 'FloorWar/Things', 'Flat%d' % k, standing(X(cx + x), cz + z, .004 + .0015 * k, t))
    furnish(m, 1, .004)
    # A child's room round it.
    for n, x, z, a in (('RaceCarBed', .10, 1.86, 90), ('ToyChest', 1.66, 1.66, 184), ('GiantTeddy', -2.62, -.78, 108), ('Nightstand', -3.05, 1.45, 90), ('BeanBagChair', 2.62, -.55, 235)): bring(m, 'Den/Furniture', n, standing(X(x), z, 0, a), mats={'Glow': 'Gloss'})
    # The walls, with the door where the living room's is, and the window that the moon comes through. The lamps shine through them.
    part('BedroomWalls'); W, F, D0, D1 = 3.4, 2.45, -2.66, -1.74  # half as wide as the room; its far end; the doorway
    for a, b, h0, h1 in ((-W, D0, 0, 2.8), (D0, D1, 2.05, 2.8), (D1, W, 0, 2.8)): slab(a, b, F, F + .10, max(h0, .12), h1, 'Paint', '#3f5f8c', 0); h0 or slab(a, b, F - .012, F + .10, 0, .12, 'Gloss', '#efe6d2', .003)
    for e in (-1, 1): slab(*sorted((e * W, e * (W + .1))), -3.3, F + .1, .12, 2.8, 'Paint', '#3f5f8c', 0); slab(*sorted((e * (W - .012), e * (W + .1))), -3.3, F + .1, 0, .12, 'Gloss', '#efe6d2', .003)
    for a, b, h0, h1 in ((D0 - .07, D0, 0, 2.12), (D1, D1 + .07, 0, 2.12), (D0 - .07, D1 + .07, 2.05, 2.12)): slab(a, b, F - .025, F + .11, h0, h1, 'Gloss', '#efe6d2', .004)
    for x, h, w, u in ((-.46, 1.42, .06, 1.02), (.46, 1.42, .06, 1.02), (0, 1.42, .03, 1.0)): slab(-1.0 + x - w / 2 + .35, -1.0 + x + w / 2 + .35, F - .03, F, h - u / 2, h + u / 2, 'Gloss', '#f4efe2', .006)
    for h, w in ((.96, .06), (1.42, .03), (1.88, .06)): slab(-1.13, -.17, F - .03, F, h - w / 2, h + w / 2, 'Gloss', '#f4efe2', .006)
    # What shines by itself: the night, the hall behind the door, and stars that glow in the dark.
    part('BedroomLoose'); m.box(spot(X(-.65), F - .003, 1.42), (.92, .004, .92), 'Glow', '#1a2748'); m.cyl(spot(X(-.48), F - .008, 1.62), .085, .004, 'Glow', '#fff3cf', rot=(90, 0, 0), seg=40)
    for i in range(38):
        for j in range(12):
            x, h, r = -3.3 + i * .177 + (j % 2) * .088, .28 + j * .19, dice.uniform(.012, .022)
            if x > W - .05 or D0 - .12 < x < D1 + .12 and h < 2.2 or -1.2 < x < -.1 and .85 < h < 2.0: continue
            m.slab([(math.cos(a) * r * (1 if q % 2 else .45), math.sin(a) * r * (1 if q % 2 else .45)) for q, a in ((q, q * math.pi / 5 + i) for q in range(10))], .001, 'Glow', shade('#8f9a58', dice.uniform(.6, 1)), Matrix.Translation(spot(X(x), F - .001, h)) @ turn(x=90))
    for a, b, z0, z1, h0, h1, c in ((D0 - .3, D1 + .3, F + 1.2, F + 1.25, 0, 2.6, '#b98a58'), (D0 - .35, D0 - .3, F + .1, F + 1.2, 0, 2.6, '#8d6640'), (D1 + .3, D1 + .35, F + .1, F + 1.2, 0, 2.6, '#8d6640'), (D0 - .3, D1 + .3, F + .1, F + 1.2, -.05, 0, '#6e4a2c')): slab(a, b, z0, z1, h0, h1, 'Glow', c, 0)
    part('BedroomDoor'); bring(m, 'Den/Door', 'Body', Matrix.Identity(4), part='BedroomDoor')
    return m


def bedroom_light():
    sun = lamp('SUN', (0, 0, 3), 2.1, .010, (.52, .66, 1)); s = Vector((-1.0, .55, -1.35)).normalized(); sun.rotation_euler = s.to_track_quat('-Z', 'Y').to_euler()
    # The window's bars on the floor.
    far = spot(X(.35), -.45) - s * 3.4; b = s.to_track_quat('-Z', 'Y').to_matrix().to_4x4(); b.translation = far
    for x, y, u, v in ((0, 3.8, 9, 6), (0, -3.8, 9, 6), (4.0, 0, 6, 9), (-4.0, 0, 6, 9), (0, 0, .07, 1.7), (0, 0, 2.2, .07)):
        me = bpy.data.meshes.new('bar'); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=(u, v, .01), verts=bm.verts); bmesh.ops.translate(bm, vec=(x, y * .95, 0), verts=bm.verts); bm.to_mesh(me); bm.free()
        o = bpy.data.objects.new('bar', me); o.matrix_world = b; bpy.context.scene.collection.objects.link(o); o.visible_camera = o.visible_glossy = o.visible_diffuse = False
    lamp('AREA', spot(X(-2.5), 1.0, 1.05), 27, .35, (1, .62, .28), spot(X(-.2), -.6)); lamp('AREA', spot(X(.3), -2.7, 2.7), 24, 1.5, (1, .86, .70), spot(X(0), -.4)); lamp('AREA', spot(X(2.6), -.6, 2.5), 18, 1.2, (.62, .72, 1), spot(X(.3), -.4)); return (.03, .035, .055)


# ---------------------------------------------------------------- the sandbox

LOW = -.05  # how high the lawn is


def ground(x, z):
    """How high the sand is: flat where they fight, and piled up against the frame."""
    x = x - MID; y = np.minimum(0, 0 * x); out = np.maximum(np.maximum(np.abs(x) - 1.80, z - .86), -1.96 - z); up = smooth(0, .16, out)
    return -.0015 + up * (.030 + .010 * np.sin(x * 3.1 + 1) + .008 * np.sin(z * 4.7)) + .055 * smooth(.30, 0, np.hypot(np.abs(x) - 1.93, z - .98)) * up + .045 * smooth(.30, 0, np.hypot(np.abs(x) - 1.93, z + 2.08)) * up


def Sandbox():
    m = Model('Sandbox'); dice = np.random.default_rng(9); slab = lambda x0, x1, z0, z1, h0, h1, mat, col, bevel=.004, **k: m.box(spot(X((x0 + x1) / 2), (z0 + z1) / 2, (h0 + h1) / 2), (x1 - x0, z1 - z0, h1 - h0), mat, col, bevel, **k)
    # The sand: fine at the edges, where it goes up and down.
    xs, zs = [np.unique(np.round(np.concatenate([np.arange(a, b, .15), np.arange(a, a + .36, .03), np.arange(b - .36, b + .01, .03)]), 4)) for a, b in ((-1.96, 1.96), (-2.12, 1.01))]; xs, zs = [v[np.concatenate([[True], np.diff(v) > .012])] for v in (xs, zs)]
    bm = bmesh.new(); vs = [[bm.verts.new(spot(X(x), z, float(ground(X(x), z)))) for x in xs] for z in zs]
    for j in range(len(zs) - 1):
        for i in range(len(xs) - 1): bm.faces.new((vs[j][i], vs[j + 1][i], vs[j + 1][i + 1], vs[j][i + 1]))
    bm.normal_update()
    if sum(f.normal.z for f in bm.faces) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
    m.add(bm, 'Sand', SAND, smooth=80)
    # Its frame, with a seat in each corner.
    for a, b, z0, z1 in ((-2.10, 2.10, 1.00, 1.13), (-2.10, 2.10, -2.24, -2.11)): slab(a, b, z0, z1, LOW, .135, 'Panel', '#b9834c', .010)
    for s in (-1, 1): slab(*sorted((s * 1.95, s * 2.08)), -2.11, 1.00, LOW, .135, 'Panel', '#ad7842', .010)
    for sx in (-1, 1):
        for e, zc in ((1, 1.13), (-1, -2.24)):
            bm = bmesh.new(); f = bm.faces.new([bm.verts.new(spot(X(a), b, .135)) for a, b in ((sx * 2.11, zc), (sx * 1.62, zc), (sx * 2.11, zc - e * .49))]); bm.normal_update()
            if f.normal.z < 0: bmesh.ops.reverse_faces(bm, faces=[f])
            up = bmesh.ops.extrude_face_region(bm, geom=[f]); bmesh.ops.translate(bm, vec=(0, 0, .026), verts=[v for v in up['geom'] if isinstance(v, bmesh.types.BMVert)]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
            bmesh.ops.bevel(bm, geom=[e_ for e_ in bm.edges if e_.calc_face_angle(0) > .6], offset=.006, segments=2, affect='EDGES', profile=.5); m.add(bm, 'Panel', '#cf9a5e', smooth=35)
    furnish(m, 2)
    for _ in range(30):
        a, b, r = dice.uniform(-1.85, 1.85), dice.uniform(-2.0, .9), dice.uniform(.004, .009)
        if any(math.hypot(X(a) - t[2], b - t[3]) < max(t[5:7]) + .05 for t in MAPS[2]['things']): continue
        m.ball(spot(X(a), b, float(ground(X(a), b)) + .001), (r * 1.4, r, r * .7), 'Stone', shade('#a89f92', dice.uniform(.6, 1.2)), 10, rot=(0, 0, dice.uniform(0, 180)))
    # The garden: a lawn, a path, the fence, a hedge that Mom comes round, the hose, a watering can and the kennel.
    slab(-4.6, 4.4, -3.4, 3.2, LOW - .04, LOW, 'Paint', '#2f4a20', 0)
    for k in range(9): x = -3.8 + k * .93; m.box(spot(X(x + dice.uniform(-.03, .03)), 1.55, LOW), (.80, .36, .03), 'Stone', shade('#9a958a', dice.uniform(.85, 1.1)), .010, 2, rot=(0, 0, dice.uniform(-4, 4)))
    for i in range(58):
        x, f = -4.3 + i * .15, .95 + .012 * math.sin(i * 5.1); m.slab([(-.066, 0), (.066, 0), (.066, f), (0, f + .07), (-.066, f)], .025, 'Panel', shade('#7a6a58', dice.uniform(.8, 1.12)), Matrix.Translation(spot(X(x), 3.0, LOW)) @ turn(x=90), .004)
    for up in (.2, .72): slab(-4.4, 4.4, 3.03, 3.06, up, up + .07, 'Panel', '#5f5244', .004)
    for _ in range(26): r = dice.uniform(.26, .42); m.ball(spot(X(dice.uniform(-4.35, -3.75)), dice.uniform(1.15, 2.5), LOW + dice.uniform(.1, .75)), r, 'Cloth', shade('#2c5a34', dice.uniform(.6, 1.1)), 10)
    for _ in range(34): x = dice.uniform(-3.4, 4.6); m.ball(spot(X(x), 4.2 + dice.uniform(0, 1.0), .9 + dice.uniform(-.2, .6)), dice.uniform(.35, .62), 'Cloth', shade('#20402a', dice.uniform(.6, 1.1)), 10)
    hose = [(3.2, .9), (2.75, 1.22), (2.35, 1.30), (1.8, 1.24), (1.1, 1.30), (.5, 1.24), (.16, 1.30), (.05, 1.30)]; m.tube([spot(X(a), b, LOW + .017) for a, b in hose], .014, 'Rubber', '#2f8f4a', 10, smooth_path=8)
    c = spot(X(-2.45), 1.30, LOW); m.lathe([(.10, 0), (.115, .02), (.105, .19), (.085, .21), (.078, .20), (0, .17)], 'Steel', '#8fb4bd', c, 30); m.tube([c + Vector(p) for p in ((-.09, 0, .05), (-.19, .02, .12), (-.27, .03, .23))], [.022, .018, .015], 'Steel', '#8fb4bd', 14); m.lathe([(.016, 0), (.040, .035), (0, .040)], 'Steel', '#8fb4bd', c + Vector((-.27, .03, .23)), 18, (0, -45, 0)); m.tube([c + Vector(p) for p in ((.10, 0, .05), (.20, 0, .12), (.17, 0, .24), (.02, 0, .27), (-.06, 0, .21))], .010, 'Steel', '#8fb4bd', 10, smooth_path=5)
    bx, bz = MAPS[2]['basket']; w = Matrix.Translation(spot(bx + .62, bz + .55, LOW)) @ turn(z=32); keep = m.place; m.place = w  # the kennel
    for a, b, c_, s, col in ((0, .30, .26, (.62, .03, .52), '#b5543c'), (-.30, 0, .26, (.03, .62, .52), '#a84c36'), (.30, 0, .26, (.03, .62, .52), '#a84c36'), (-.21, -.30, .26, (.20, .03, .52), '#b5543c'), (.21, -.30, .26, (.20, .03, .52), '#b5543c'), (0, -.30, .46, (.24, .03, .12), '#b5543c'), (0, 0, .012, (.60, .60, .024), '#7a5a3a')): m.box((a, b, c_), s, 'Panel', col, .004)
    for y in (-.31, .285): m.slab([(-.32, 0), (.32, 0), (0, .24)], .026, 'Panel', '#b5543c', Matrix.Translation((0, y + .026, .515)) @ turn(x=90))
    for e in (-1, 1): m.box((e * .185, 0, .655), (.46, .74, .022), 'Panel', '#4c5f78', .004, rot=(0, e * 37, 0))
    m.text('REX', (0, -.318, .60), .10, 'Paint', '#f4efe2', .004); m.place = keep
    # The house, with its lights on, and the sky.
    m.box(spot(X(-1.2), 7.4, 1.5), (3.6, 1.0, 3.0), 'Paint', '#6f7f92', 0); m.slab([(-2.0, 0), (2.0, 0), (0, 1.3)], 1.0, 'Paint', '#3a3440', Matrix.Translation(spot(X(-1.2), 7.9, 3.0)) @ turn(x=90)); m.part = 'SandboxLoose'
    for x, up in ((-2.1, 2.2), (-.4, 2.2), (-.6, 1.35)): m.box(spot(X(x), 6.88, up), (.62, .02, .66), 'Glow', '#c98a3c', 0); m.box(spot(X(x), 6.86, up), (.66, .03, .04), 'Glow', '#4a4238', 0); m.box(spot(X(x), 6.86, up), (.04, .03, .70), 'Glow', '#4a4238', 0)
    for _ in range(90): m.ball(spot(X(dice.uniform(-9, 7)), 11.5, dice.uniform(1.8, 8)), dice.uniform(.008, .020), 'Glow', shade('#cfd8ff', dice.uniform(.5, 1)), 5)
    m.ball(spot(X(-3.9), 11.2, 4.4), .40, 'Glow', '#fff3cf', 32); grass(m, dice); return m


def grass(m, dice, n=15000):
    """Blades, each with a back, round the box and where the picture looks. The shader makes them all look up, or they'd flicker."""
    x, z = dice.uniform(-4.1, 4.1, n * 2), dice.uniform(-3.0, 2.95, n * 2); keep = ~((np.abs(x) < 2.10) & (z > -2.25) & (z < 1.14)) & ((np.abs(z - 1.55) > .21) | (np.abs((x + 3.8) / .93 % 1) - .5 < -.44)) & (dice.uniform(0, 1, n * 2) < np.where(z > .5, 1, .55)); x, z = x[keep][:n], z[keep][:n]; n = len(x)
    h, w, yaw, la, le = dice.uniform(.045, .100, n), dice.uniform(.0045, .0075, n), dice.uniform(0, 6.28, n), dice.uniform(0, 6.28, n), dice.uniform(0, .045, n); a, b, c = np.cos(yaw) * w, np.sin(yaw) * w, dice.uniform(.6, 1.35, n)
    out = m.bins.setdefault((m.part, 'Grass'), dict(v=[], f=[], uv=[], c=[], s=[], e=set(), g=[])); base = len(out['v'])
    for i in range(n):
        p, q, t = (-X(x[i]) - a[i], -z[i] - b[i], LOW), (-X(x[i]) + a[i], -z[i] + b[i], LOW), (-X(x[i]) + math.cos(la[i]) * le[i], -z[i] + math.sin(la[i]) * le[i], LOW + h[i]); k = base + i * 6; lo, hi = shade('#2c5a20', c[i]), shade('#5f9c3a', c[i])
        out['v'] += [p, q, t, p, q, t]; out['f'] += [[k, k + 1, k + 2], [k + 4, k + 3, k + 5]]; out['uv'] += [(0, 0), (.01, 0), (0, .01)] * 2; out['c'] += [(*lo, 0), (*lo, 0), (*hi, 0)] * 2; out['s'] += [False, False]


def sandbox_light():
    s = lamp('SUN', (0, 0, 4), 2.5, .02, (.45, .60, 1)); s.rotation_euler = Vector((.62, .52, -.92)).normalized().to_track_quat('-Z', 'Y').to_euler()
    lamp('SPOT', spot(X(-3.4), 1.0, 2.5), 210, .12, (1, .62, .30), spot(X(-.1), -.55), 82, .7); lamp('AREA', spot(X(.2), -3.0, 2.8), 13, 1.6, (.72, .82, 1), spot(X(0), -.4)); return (.040, .055, .105)


# ---------------------------------------------------------------- light

def lamp(kind, p, power, size, col, to=None, wide=None, blend=.4):
    l = bpy.data.lights.new('L', kind); l.energy, l.color = power, col
    if kind == 'AREA': l.size = size
    elif kind == 'SUN': l.angle = size
    else: l.shadow_soft_size = size
    if kind == 'SPOT': l.spot_size, l.spot_blend = math.radians(wide), blend
    o = bpy.data.objects.new('L', l); o.location = p; bpy.context.scene.collection.objects.link(o)
    if to is not None: o.rotation_euler = (Vector(to) - o.location).to_track_quat('-Z', 'Y').to_euler()
    return o


PLACES = {'Bedroom': (Bedroom, bedroom_light), 'Sandbox': (Sandbox, sandbox_light)}
dark = lambda o: 'Loose' in o.name or 'Door' in o.name


def sizes(v, f):
    """How big each loose piece should be on the light map: what they fight on in full, the rest of the room less, what's far away least."""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    e = np.concatenate([f[:, :2], f[:, 1:]]); count, which = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(len(v), len(v))), directed=False)
    lo, hi = np.full((count, 3), 1e9), np.full((count, 3), -1e9); np.minimum.at(lo, which, v); np.maximum.at(hi, which, v)
    off = np.maximum(np.maximum(np.maximum(lo[:, 0] - (-MID + 1.75), -MID - 1.75 - hi[:, 0]), np.maximum(lo[:, 1] - 2.05, -.95 - hi[:, 1])), 0); big = (hi - lo).max(1); wide = np.sort(hi - lo, 1)[:, 1]
    k = np.where(off > 0, .55, 1.0); k[off > .45] = .34; k[(off > 1.0) | (wide > 5)] = .12; k[big < .05] *= .6; k[hi[:, 1] < -3.5] = .05; return k[which][:, None].astype(np.float32)


def hidden(lit):
    """Takes out what nobody can see. bake.seen thinks of rooms, where every way ends at a wall: so there's one all round, for as long as it looks."""
    me = bpy.data.meshes.new('sky'); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=60); bmesh.ops.reverse_faces(bm, faces=bm.faces); bmesh.ops.triangulate(bm, faces=bm.faces); bm.to_mesh(me); bm.free(); me.materials.append(lit[0].data.materials[0])
    o = bpy.data.objects.new('sky', me); bpy.context.scene.collection.objects.link(o); n = bake.seen(lit + [o]); bpy.data.objects.remove(o); return n


def build(name):
    import xatlas
    t = time.time(); kit.clear(); m = PLACES[name][0](); m.bins = {(name if p == 'Body' else p, s): b for (p, s), b in m.bins.items()}; made = [kit.build(f'{p}_{s}', b, s) for (p, s), b in sorted(m.bins.items())]
    for o in made: tri = o.modifiers.new('tri', 'TRIANGULATE'); tri.keep_custom_normals = True
    dg = bpy.context.evaluated_depsgraph_get()
    for o in made: me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg); me.name = o.name; o.modifiers.clear(); o.data = me
    lit = [o for o in made if not dark(o)]; gone = hidden(lit)
    print(f'{gone} hidden triangles taken out, {sum(len(o.data.polygons) for o in made)} left in {len(made)} meshes, {time.time() - t:.0f}s', flush=True); atlas = xatlas.Atlas()
    for o in lit:
        me = o.data; v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v); f = np.empty(len(me.loops), np.uint32); me.loops.foreach_get('vertex_index', f)
        v, f = v.reshape(-1, 3), f.reshape(-1, 3); atlas.add_mesh(v * sizes(v, f), f)
    c, p = xatlas.ChartOptions(), xatlas.PackOptions(); c.max_iterations, c.normal_deviation_weight, c.max_cost = 1, 1.0, 4.0
    p.resolution, p.padding, p.bilinear, p.rotate_charts = SIZE, 2, True, True; lo, hi, p.texels_per_unit = 60.0, 900.0, 260.0
    for _ in range(9):
        atlas.generate(c, p); print(f'{p.texels_per_unit:.0f} texels a metre: {atlas.atlas_count} page(s), {atlas.chart_count} charts, {atlas.utilization:.0%} full, {time.time() - t:.0f}s', flush=True)
        if atlas.atlas_count == 1:
            lo = p.texels_per_unit
            if hi - lo < 8: break
        else:
            hi = p.texels_per_unit
            if hi - lo < 8: p.texels_per_unit = lo; atlas.generate(c, p); break
        p.texels_per_unit = (lo + hi) / 2 if hi < 900 else lo * 1.25
    for i, o in enumerate(lit): _, idx, uv = atlas.get_mesh(i); o.data.uv_layers.new(name='Light').data.foreach_set('uv', uv[idx.ravel()].astype(np.float32).ravel())
    for o in made:
        if 'Light' not in o.data.uv_layers: o.data.uv_layers.new(name='Light')
        o.data.uv_layers['UVMap'].active_render = True
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(WORK, name + '.blend'), compress=True)
    root = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(root)
    for o in made: o.parent = root
    kit.export(name, [root] + made); print(name + '.fbx', os.path.getsize(os.path.join(OUT, name + '.fbx')) >> 10, f'KB, {time.time() - t:.0f}s')


def grain():
    """The sand is flat, but it doesn't have to look flat: the light makes something of its lumps."""
    sand_ = bpy.data.materials.get('Sand')
    if sand_:
        nt = sand_.node_tree; n, l = nt.nodes, nt.links; b = next(x for x in n if x.type == 'BSDF_PRINCIPLED'); geo, last = n.new('ShaderNodeNewGeometry'), None
        for size, high in ((9, .020), (34, .006), (120, .0016)):
            x, bu = n.new('ShaderNodeTexNoise'), n.new('ShaderNodeBump'); x.inputs['Scale'].default_value, x.inputs['Detail'].default_value = size, 2; bu.inputs['Strength'].default_value, bu.inputs['Distance'].default_value = .8, high; l.new(geo.outputs['Position'], x.inputs['Vector']); l.new(x.outputs[0], bu.inputs['Height'])
            if last: l.new(last.outputs[0], bu.inputs['Normal'])
            last = bu
        l.new(last.outputs[0], b.inputs['Normal'])


def light(name, samples):
    t = time.time(); bpy.ops.wm.open_mainfile(filepath=os.path.join(WORK, name + '.blend'))
    for im in bpy.data.images: im.alpha_mode = 'CHANNEL_PACKED'
    sc = bake.cycles(samples); bake.plain()
    for o in list(bpy.data.objects):
        if 'Grass' in o.name: continue  # it keeps the lamps off the lawn
        if dark(o): o.hide_render = True
        elif 'Walls' in o.name: o.visible_shadow = False
    grain()
    sc.world.node_tree.nodes['Background'].inputs[0].default_value = (*PLACES[name][1](), 1)
    im = bpy.data.images.new('bake', SIZE, SIZE, float_buffer=True, alpha=True); im.colorspace_settings.name = 'Non-Color'
    for m in bpy.data.materials:
        if m.use_nodes: n = m.node_tree.nodes.new('ShaderNodeTexImage'); n.image = im; m.node_tree.nodes.active = n
    # A sheet over the floor that only the bake can see.
    nx, nz = round(SPAN[0] / FINE), round(SPAN[1] / FINE); pic = bpy.data.images.new('air', nx, nz, float_buffer=True); pic.colorspace_settings.name = 'Non-Color'; (x0, z0), (w, d) = FROM, SPAN
    me = bpy.data.meshes.new('air'); me.from_pydata([tuple(p) for p in (spot(x0, z0, .06), spot(x0 + w, z0, .06), spot(x0 + w, z0 + d, .06), spot(x0, z0 + d, .06))], [], [(0, 1, 2, 3)]); me.update(); uv = [(0, 0), (1, 0), (1, 1), (0, 1)]
    if me.polygons[0].normal.z < 0: me.flip_normals(); me.update()
    me.uv_layers.new(name='Light').data.foreach_set('uv', [c for l in me.loops for c in uv[l.vertex_index]]); sheet = bpy.data.objects.new('air', me); sc.collection.objects.link(sheet); mat_ = bpy.data.materials.new('air'); mat_.use_nodes = True
    n = mat_.node_tree.nodes.new('ShaderNodeTexImage'); n.image = pic; mat_.node_tree.nodes.active = n; me.materials.append(mat_)
    for k in ('visible_diffuse', 'visible_glossy', 'visible_transmission', 'visible_shadow', 'visible_volume_scatter', 'visible_camera'): setattr(sheet, k, False)
    def take(objs):
        bpy.ops.object.select_all(action='DESELECT')
        for o in objs: o.select_set(True); o.data.uv_layers.active = o.data.uv_layers['Light']
        bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT', 'INDIRECT'}, margin=0, use_clear=True, uv_layer='Light')
    sc.cycles.samples = samples * 2; take([sheet]); out = {'air': bake.pixels(pic).astype(np.float16)}; sheet.hide_render = True; print(f'air {time.time() - t:.0f}s', flush=True)
    sc.cycles.samples = samples; take([o for o in bpy.data.objects if o.type == 'MESH' and '_' in o.name and not dark(o)]); out['light'] = bake.pixels(im).astype(np.float16)
    np.savez_compressed(os.path.join(WORK, name + '.npz'), **out); print(name, f'lit {time.time() - t:.0f}s', flush=True)


def pack(name):
    from PIL import Image
    from scipy.ndimage import gaussian_filter
    D = np.load(os.path.join(WORK, name + '.npz')); code = lambda a: np.sqrt(np.clip(a / TOP, 0, 1)); d = D['light']; raw, cover = d[..., :3].astype(np.float32), d[..., 3] > .5
    def save(n, a): Image.fromarray((np.clip(a[::-1], 0, 1) * 255 + .5).astype(np.uint8), 'RGB').save(os.path.join(OUT, n + '.png'), optimize=True); print(n, a.shape, os.path.getsize(os.path.join(OUT, n + '.png')) >> 10, 'KB')
    lit = np.stack([bake.denoise(bake.quiet(raw[..., i], cover), cover) for i in range(3)], -1); print('cover', cover.mean().round(2), 'mean', raw[cover].mean(0).round(3), '99%', np.percentile(raw[cover], 99, 0).round(2)); save(name + 'Light', bake.spread(code(lit), cover))
    # Nobody stands inside what's in the way: it gets the light of what's next to it.
    a = D['air'][..., :3].astype(np.float32); nz, nx = a.shape[:2]; X_, Z = np.meshgrid(FROM[0] + (np.arange(nx) + .5) * FINE, FROM[1] + (np.arange(nz) + .5) * FINE); free = np.ones(X_.shape, bool)
    for what, look, x, z, turn_, hx, hz, breaks in MAPS[NAMES.index(name)]['things']:
        if breaks or what == 'Tunnel': continue
        r = math.radians(turn_); dx, dz = X_ - x, Z - z; free &= (np.abs(dx * math.cos(r) - dz * math.sin(r)) > hx + .012) | (np.abs(dx * math.sin(r) + dz * math.cos(r)) > hz + .012)
    a = np.stack([bake.denoise(np.minimum(a[..., i], np.percentile(a[..., i], 99.9)), free) for i in range(3)], -1); a = bake.spread(a, free, 24); save(name + 'Air', code(np.stack([gaussian_filter(a[..., i], .8) for i in range(3)], -1)))


if __name__ == '__main__':
    what = sys.argv[1]
    if what == 'mat': mat()
    else:
        for name in [a for a in sys.argv[2:] if a in PLACES] or PLACES: build(name) if what == 'build' else pack(name) if what == 'pack' else light(name, next((int(a) for a in sys.argv if a.isdigit()), 64))
