"""What stands on the play mat and in the sandbox: python3 gear.py NAME... draws one of them. True size, on z = 0, along x unless said
otherwise, as Map.cs has it. export.py puts what moves or breaks into Props.fbx; places.py builds the rest into the rooms."""
from base import *

INKS = ['#e0452f', '#2f7df0', '#ffc21a', '#3fa85a', '#ff7a2a', '#8a4fc0', '#f07aa8']
SAND = '#d8b27c'
kit.MATERIALS.update({'Sand': ('Sand', 0.5, 0.05, 0.0), 'PlayMat': ('PlayMat', 0.0, 0.05, 0.0), 'Grass': ('Smooth', 1.0, 0.25, 0.0), 'Goods': ('Goods', 0.0, 0.5, 0.0), 'Stone': ('Stone', 0.6, 0.25, 0.0)})
den.PICTURES += ('PlayMat', 'Goods')
stock, elsewhere = {}, den.image


def image(name, color=True):
    """Pictures that only this game has, or that the shop has, besides the room's."""
    for path in (os.path.join(OUT, name + '.png'), os.path.join(os.path.dirname(OUT), 'ExpressLane', name + '.png')):
        if name in ('Sand', 'PlayMat', 'Goods') and os.path.exists(path): im = bpy.data.images.get(name + '.png') or bpy.data.images.load(path); im.alpha_mode = 'CHANNEL_PACKED'; return im
    return elsewhere(name, color)


den.image = kit.image = image


def bring(m, path, name, where, paint=None, part='Body', mats=None):
    """Puts a model out of one of the game's own files into m. paint: the colour of whatever takes the player's."""
    if path not in stock:
        before, old, pics = set(bpy.data.objects), set(bpy.data.materials), set(bpy.data.images); bpy.ops.import_scene.fbx(filepath=os.path.join(os.path.dirname(OUT), path + '.fbx')); bpy.context.view_layer.update()
        new = [o for o in bpy.data.objects if o not in before]; stock[path] = {}
        for o in new:
            if o.type != 'MESH': continue
            me = o.data; me.calc_loop_triangles(); w = o.matrix_world.copy(); n = len(me.loops); co = [tuple(w @ v.co) for v in me.vertices]; c = np.empty(n * 4, np.float32); me.color_attributes[0].data.foreach_get('color_srgb', c)
            u = np.empty(n * 2, np.float32); me.uv_layers[0].data.foreach_get('uv', u)
            stock[path][o.name.split('.')[0]] = co, [list(p.vertices) for p in me.polygons], u.reshape(-1, 2).tolist(), c.reshape(-1, 4).tolist(), {tuple(sorted(e.vertices)) for e in me.edges if e.use_edge_sharp}, [p.use_smooth for p in me.polygons]
        for o in new: bpy.data.objects.remove(o)
        for x in set(bpy.data.materials) - old: bpy.data.materials.remove(x)
        for x in set(bpy.data.images) - pics: bpy.data.images.remove(x)
    any_ = False; w = m.place @ where
    for key, (co, faces, uv, col, sharp, smooth) in stock[path].items():
        n, mat = key.rsplit('_', 1)
        if n != name: continue
        any_ = True; out = m.bins.setdefault((part, (mats or {}).get(mat, mat)), dict(v=[], f=[], uv=[], c=[], s=[], e=set(), g=[])); base = len(out['v'])
        out['v'].extend(tuple(w @ Vector(p)) for p in co); out['f'].extend([k + base for k in f] for f in faces); out['uv'].extend(tuple(p) for p in uv); out['e'].update((a + base, b + base) for a, b in sharp); out['s'].extend(smooth)
        tint = rgb(paint) if paint else (1, 1, 1); out['c'].extend((*(a * (1 + (t - 1) * (c[3] if mat != 'Goods' else 0)) for a, t in zip(c, tint)), c[3] if mat == 'Goods' else 0) for c in col)
    assert any_, (path, name)


# ---------------------------------------------------------------- on the mat

def Tunnel(m, n=0, dice=None):
    """The train goes through it along x: wide enough for its wagons, and high enough for whoever stands on them."""
    dice = np.random.default_rng(n + 60); arch = lambda r, up: [(r * math.cos(a), up * math.sin(a)) for a in (q * math.pi / 18 for q in range(19))]
    bm = bmesh.new(); ring = arch(.100, .246) + arch(.082, .226)[::-1]; k = len(ring); cuts = 5
    rows = [[bm.verts.new((-.145 + .29 * i / cuts, a + .0015 * math.sin(i * 7 + q), b + .002 * math.sin(i * 5 + q * 2) * (0 < b))) for q, (a, b) in enumerate(ring)] for i in range(cuts + 1)]
    for a, b in zip(rows, rows[1:]):
        for q in range(k): bm.faces.new((a[q], a[(q + 1) % k], b[(q + 1) % k], b[q]))
    for r in (rows[0], rows[-1]):
        for q in range(18): bm.faces.new((r[q], r[q + 1], r[k - 2 - q], r[k - 1 - q]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, 'Paint', '#4a9a4c', smooth=40)
    for q in range(15): a = dice.uniform(.45, 2.7); m.ball((dice.uniform(-.12, .12), .100 * math.cos(a), .246 * math.sin(a)), (.011, .011, .007), 'Paint', INKS[dice.integers(7)], 10)
    for q in range(7): a = dice.uniform(.3, 2.84); m.ball((dice.uniform(-.11, .11), .099 * math.cos(a), .243 * math.sin(a)), (.030, .022, .014), 'Paint', shade('#3d8742', dice.uniform(.85, 1.2)), 12)
    for e in (-1, 1):
        for q in range(11): a = math.pi * (q + .5) / 11; m.box((e * .147, .093 * math.cos(a), .236 * math.sin(a)), (.014, .034, .026), 'Paint', shade('#b7a78f', dice.uniform(.8, 1.12)), .004, rot=(math.degrees(a) - 90, 0, 0))


def Crayons(m, n=0):
    m.box((0, 0, .015), (.20, .062, .030), 'Paint', '#f2b01e', .002); m.box((0, 0, .0302), (.13, .0625, .0008), 'Paint', '#2f8f4a'); m.box((0, -.0312, .015), (.13, .0006, .029), 'Paint', '#2f8f4a'); m.box((0, .0312, .015), (.13, .0006, .029), 'Paint', '#2f8f4a')
    m.text('CRAYONS', (0, 0, .0307), .024, 'Paint', '#fff8e0', .0005, (0, 0, 180), fine=1); dice = np.random.default_rng(n + 5)
    for q in range(4): m.cyl((-.103 + .002 * q, (q - 1.5) * .0135, .012 + .006 * (q % 2)), .0052, .012, 'Paint', INKS[(q + n) % 7], r2=.0016, rot=(0, -90, 0), seg=12)
    for q in range(4):
        a = dice.uniform(-35, 35); w = at((-.148 + dice.uniform(-.012, .012), (q - 1.5) * .021, .0052), (0, 0, a)); m.cyl(w @ Vector((0, 0, 0)), .0050, .050, 'Paint', INKS[(q * 2 + n + 3) % 7], rot=(0, 90, a), seg=12)
        m.cyl(w @ Vector((.030, 0, 0)), .0050, .010, 'Paint', INKS[(q * 2 + n + 3) % 7], r2=.0014, rot=(0, 90, a), seg=12)


def Pencils(m, n=0):
    for q in range(7):
        y, z, c = (q % 4 - 1.5) * .0145 + (.007 if q > 3 else 0), .0066 + (.0122 if q > 3 else 0), INKS[(q * 3 + n) % 7]; x = .004 * math.sin(q * 5 + n)
        m.cyl((x, y, z), .0066, .176, 'Paint', c, rot=(0, 90, 0), seg=6, smooth=1); m.cyl((x - .095, y, z), .0066, .014, 'Paint', '#e9c9a0', r2=.0022, rot=(0, -90, 0), seg=8); m.cyl((x - .1035, y, z), .0022, .004, 'Paint', c, r2=.0004, rot=(0, -90, 0), seg=8); m.cyl((x + .091, y, z), .0064, .008, 'Paint', '#f2a0a8', rot=(0, 90, 0), seg=10)


def Books(m, n=0):
    """Three of them, on their long side."""
    for q, (t, h, c) in enumerate(((.022, .150, '#b8352c'), (.028, .165, '#2f5d9a'), (.022, .142, '#e0a020'))):
        y = (-.027, 0, .027)[q]; c = [c, ('#3b8f6a', '#8a4fc0', '#d8562f')[q]][n % 2]; e = 1 if q % 2 else -1; m.box((.002, y, h / 2), (.196, t - .006, h - .004), 'Paint', '#efe6cf')
        for s in (-1, 1): m.box((0, y + s * (t / 2 - .0014), h / 2), (.205, .0028, h), 'Paint', c, .001, 1)
        m.box((0, y, .0016), (.205, t, .0032), 'Paint', c, .001, 1)  # their backs are on the floor
        for u in (.25, .75): m.box((0, y + e * (t / 2 + .0002), h * u), (.150 if u > .5 else .09, .0005, .012), 'Paint', '#f4d98a')


def Car(m, n=0):
    c = ('#e0452f', '#ffc21a')[n % 2]; side = [(-.118, .018), (.118, .018), (.120, .036), (.070, .046), (.030, .050), (.008, .072), (-.045, .074), (-.070, .052), (-.116, .050)]
    m.slab(side, .078, 'Gloss', c, move(0, .039, 0) @ turn(x=90), .006); m.slab([(.024, .051), (.006, .069), (-.042, .071), (-.060, .053)], .0795, 'Gloss', '#20303f', move(0, .03975, 0) @ turn(x=90), .001); m.box((-.108, 0, .066), (.022, .090, .005), 'Gloss', '#f7f2e6', .002)
    m.cyl((.055, 0, .0485), .017, .002, 'Paint', '#f7f2e6', seg=24, rot=(0, 4, 0)); m.text(str(n + 1), (.055, 0, .0498), .022, 'Paint', INK, .0004, (0, 0, 180), fine=1)
    for e in (-.022, .022): m.box((-.025, e, .0732), (.035, .008, .0012), 'Paint', '#f7f2e6')
    for x in (-.072, .076):
        for e in (-1, 1): m.cyl((x, e * .040, .021), .021, .018, 'Rubber', '#1b1b1e', rot=(90, 0, 0), seg=24, bevel=.003); m.cyl((x, e * .0495, .021), .011, .002, 'Gloss', '#ffd23c', rot=(90, 0, 0), seg=16)


def Ball(m, n=0): bring(m, 'ExpressLane/Goods', '42', turn(30, 20, 40 + 90 * n) @ scale(.77))
def Teddy(m, n=0): bring(m, 'ExpressLane/Goods', '40', turn(z=180 + 40 * (-1) ** n) @ scale(.66))


# ---------------------------------------------------------------- the train: along -y, as whatever looks somewhere

DECK = .014 + .50 * .205 - .010  # how high its wagons' floor is over the mat. ToyYard.cs has the same


def Engine(): m = Model('Engine'); bring(m, 'TheFloorIsLava/Engine', 'Body', move(z=.014) @ scale(.205)); return m
def Wagon(): m = Model('Wagon'); bring(m, 'TheFloorIsLava/Wagon', 'Body', move(z=.014) @ scale(.205)); return m


# ---------------------------------------------------------------- in the sand

def smooth(a, b, v): t = np.clip((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def heap(m, high, x, y, fine=.0055, sag=-.004, **k):
    """Sand as high as high(x, y) says, from the middle out to x and y. What's below the ground isn't there."""
    nx, ny = math.ceil(2 * x / fine), math.ceil(2 * y / fine); X, Y = np.meshgrid(np.linspace(-x, x, nx + 1), np.linspace(-y, y, ny + 1)); H = high(X, Y); keep = H > sag
    bm = bmesh.new(); vs = {}
    def v(i, j):
        if (i, j) not in vs: vs[i, j] = bm.verts.new((X[j, i], Y[j, i], max(H[j, i], sag)))
        return vs[i, j]
    for j in range(ny):
        for i in range(nx):
            if keep[j:j + 2, i:i + 2].any(): bm.faces.new((v(i, j), v(i + 1, j), v(i + 1, j + 1), v(i, j + 1)))
    m.add(bm, 'Sand', k.pop('col', SAND), smooth=k.pop('edges', 62), **k)


def lumps(seed):
    d = np.random.default_rng(seed); w = [(d.uniform(30, 160), d.uniform(30, 160), d.uniform(0, 6.28)) for _ in range(8)]
    return lambda x, y: sum(np.sin(x * a + y * b + c) for a, b, c in w) / 8


def Wall(m, half=.205, n=0):
    """Patted firm, with crenels all along it."""
    r = lumps(n + 80); count = round(2 * half / .066)
    def high(x, y):
        e = r(x, y); body = smooth(.046 + .004 * e, .030 + .004 * e, np.abs(y)) * smooth(half + .006, half - .014, np.abs(x)); tooth = smooth(-.25, .15, np.cos((x / (2 * half) * count) * math.tau) * -1 + .05) * smooth(.036, .026, np.abs(y))
        foot = .020 * smooth(.062, .036, np.abs(y) + .004 * e) * smooth(half + .02, half - .01, np.abs(x)); return np.maximum(foot, body * (.112 + .003 * e) + tooth * body * .026) - .005
    heap(m, high, half + .024, .066)
    for q in range(2): d = np.random.default_rng(n * 7 + q); m.ball((d.uniform(-half * .8, half * .8), (-1) ** q * .034, d.uniform(.045, .085)), (.009, .006, .009), 'Gloss', ('#f3e3d0', '#eeb79a')[q], 10)


def Weak(n=0, half=.160):
    """Dug out in a hurry, and it shows: lower, crooked and cracked. A bazooka is enough for it."""
    m = Model('Weak%d' % n); r = lumps(n + 95)
    def high(x, y):
        e = r(x, y); body = smooth(.046 + .006 * e, .022 + .008 * e, np.abs(y + .006 * np.sin(x * 24 + n))) * smooth(half + .010, half - .022, np.abs(x)); cracks = sum(smooth(.0065, .0, np.abs(x - c + .010 * np.sin(y * 90 + c * 70))) for c in ((-.085, .012, .098), (-.050, .045, .110))[n])
        return np.maximum(.016 * smooth(.066, .036, np.abs(y)) * smooth(half + .02, half - .01, np.abs(x)), body * (.074 + .010 * np.sin(x * 31 + n * 2) + .006 * e - .026 * np.clip(cracks, 0, 1))) - .005
    heap(m, high, half + .024, .070, col=shade(SAND, 1.05)); return m


def Rubble(n=0, half=.160):
    """What's left of it: low enough to run over."""
    m = Model('Rubble%d' % n); r = lumps(n + 110); heap(m, lambda x, y: .010 * smooth(.075, .0, np.abs(y) + .012 * r(x, y)) * smooth(half + .03, half - .06, np.abs(x)) * (1 + .5 * r(x * 2, y * 2)) - .002, half + .03, .080, .009, -.0005, col=shade(SAND, 1.02)); d = np.random.default_rng(n + 3)
    for _ in range(16): s = d.uniform(.004, .010); m.ball((d.uniform(-half, half), d.normal(0, .032), .004), (s, s * .8, s * .7), 'Sand', shade(SAND, d.uniform(.85, 1.08)), 7, rot=(0, 0, d.uniform(0, 90)))
    return m


def Clod():
    """A handful of it, for when a wall comes down."""
    m = Model('Clod'); bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=2, radius=.017); d = np.random.default_rng(5)
    for v in bm.verts: v.co *= d.uniform(.78, 1.18)
    m.add(bm, 'Sand', shade(SAND, 1.0), smooth=75); return m


def Tower(m, n=0):
    m.lathe([(.108, -.006), (.101, .012), (.090, .150), (.093, .153), (.092, .162), (.070, .162), (.068, .152), (0, .151)], 'Sand', SAND, seg=44, wave=lambda a, t: 1 + .010 * math.sin(a * 5 + n * 2 + t * 9) + .006 * math.sin(a * 13 + t * 20), smooth=40)
    for q in range(7): a = q * math.tau / 7 + n * .3; m.box((math.cos(a) * .080, math.sin(a) * .080, .172), (.021, .034, .026), 'Sand', SAND, .0045, 2, rot=(0, 0, math.degrees(a)))
    d = np.random.default_rng(n + 31)
    for q in range(4): a = d.uniform(3.6, 5.8) if q < 3 else d.uniform(0, 6.28); u = d.uniform(.04, .11); m.ball((math.cos(a) * (.1 - u * .07), math.sin(a) * (.1 - u * .07), u), (.012, .012, .012), 'Gloss', ('#f3e3d0', '#eeb79a')[q % 2], 12)
    m.cyl((0, 0, .200), .0026, .100, 'Wood', '#d9b478', seg=8); m.slab([(0, 0), (-.058, .017), (0, .034)][::-1], .0012, 'Paint', '#ffd23c', move(-.002, 0, .213) @ turn(x=90))


def Bucket(m, n=0):
    m.lathe([(.078, 0), (.080, .004), (.100, .165), (.106, .168), (.106, .178), (.096, .178), (.076, .010), (0, .010)], 'Gloss', ('#e0452f', '#2f7df0')[n % 2], seg=40); m.lathe([(.092, .112), (.060, .126), (.02, .131), (0, .131)], 'Sand', SAND, seg=36, caps=False)
    m.tube([(.103 * math.cos(a), .02 - .100 * abs(math.sin(a)) * .9, .172 + .014 * math.sin(a)) for a in (q * math.pi / 16 for q in range(17))], .005, 'Plastic', '#f7f2e6', 8)
    for q in range(5): a = q * math.tau / 5 + .4; m.ball((.0915 * math.cos(a), .0915 * math.sin(a), .09), (.013, .013, .013), 'Gloss', '#ffd23c', 12)


def Truck(m, n=0):
    y, g = '#ffb81a', '#3a3f46'; B = lambda c, s, col, b=.006, mat='Gloss', r=0: m.box(c, s, mat, col, b, rot=(0, r, 0))
    B((0, 0, .040), (.29, .085, .022), g); B((.105, 0, .092), (.075, .120, .090), y, .010); B((.128, 0, .108), (.034, .104, .040), '#26333d', .004); B((.150, 0, .060), (.020, .124, .030), g, .004); B((-.052, 0, .072), (.205, .110, .020), y, .005, r=4)
    for s in (-1, 1): B((-.052, s * .060, .100), (.215, .010, .070), y, .004, r=4); m.cyl((.1445, s * .040, .080), .010, .004, 'Gloss', '#fff3c8', rot=(0, 90, 0), seg=14)
    B((.050, 0, .110), (.012, .124, .085), y, .004); m.ball((-.050, 0, .092), (.080, .048, .042), 'Sand', SAND, 18)
    for x in (-.105, -.045, .108):
        for s in (-1, 1): m.cyl((x, s * .060, .030), .030, .028, 'Rubber', '#1d1d20', rot=(90, 0, 0), seg=26, bevel=.005); m.cyl((x, s * .0755, .030), .015, .003, 'Gloss', y, rot=(90, 0, 0), seg=16)


def grip(m, c):
    m.tube([(-.02, 0, .016), (.115, 0, .022)], .0085, 'Gloss', c, 12); m.tube([(.115, -.026, .022), (.115, .026, .022)], .008, 'Gloss', c, 10)


def Spade(m, n=0):
    grip(m, '#ffc21a'); m.slab([(-.130, 0), (-.115, -.026), (-.080, -.033), (-.020, -.030), (-.020, .030), (-.080, .033), (-.115, .026)], .007, 'Gloss', '#ffc21a', move(z=.011) @ turn(y=4), .003); m.box((-.060, 0, .0185), (.060, .008, .004), 'Gloss', '#ffc21a', .002, rot=(0, 4, 0))


def Rake(m, n=0):
    grip(m, '#3fa85a'); m.box((-.030, 0, .018), (.018, .072, .012), 'Gloss', '#3fa85a', .004)
    for y in (-.030, -.015, 0, .015, .030): m.tube([(-.030, y, .018), (-.075, y, .014), (-.090, y, .000)], .0045, 'Gloss', '#3fa85a', 8)


def Shell(m, n=0):
    for q in range(9): a = math.radians(-64 + q * 16); m.tube([(0, .030, .006), (math.sin(a) * .026, .030 - math.cos(a) * .036, .026), (math.sin(a) * .046, .030 - math.cos(a) * .064, .008)], [.003, .0075, .0065], 'Gloss', '#f6d9c4' if q % 2 else '#eeb79a', 8, smooth_path=4)


# ---------------------------------------------------------------- behind it

def Sprinkler():
    """What stands in the grass. Its Arm turns about x, 0.115 over the ground."""
    m = Model('Sprinkler'); m.lathe([(.070, 0), (.070, .018), (.024, .030), (.019, .092), (.024, .100), (.024, .104), (0, .104)], 'Gloss', '#ffc21a', seg=30)
    for e in (-1, 1): m.box((e * .040, 0, .100), (.012, .020, .040), 'Gloss', '#ffc21a', .004)
    m.box((0, 0, .100), (.080, .020, .010), 'Gloss', '#ffc21a', .003); return m


def SprinklerArm():
    m = Model('SprinklerArm'); m.cyl((0, 0, .115), .0095, .120, 'Gloss', '#e0452f', rot=(0, 90, 0), seg=18, bevel=.003)
    for q in range(9): m.cyl(((q - 4) * .0125, 0, .1255), .0022, .004, 'Gloss', '#f7f2e6', seg=8)
    return m


ALL = {'Engine': Engine, 'Wagon': Wagon, 'Weak0': lambda: Weak(0), 'Weak1': lambda: Weak(1), 'Rubble0': lambda: Rubble(0), 'Rubble1': lambda: Rubble(1), 'Clod': Clod, 'Sprinkler': Sprinkler, 'SprinklerArm': SprinklerArm}
STILL = {f.__name__: f for f in (Tunnel, Crayons, Pencils, Books, Car, Ball, Teddy, Tower, Bucket, Truck, Spade, Rake, Shell, Wall)}


def sand():
    """Sand.png: half a metre of it, grain by grain. It goes on over its own edges."""
    from PIL import Image
    from scipy.ndimage import gaussian_filter as soft
    n = 1024; d = np.random.default_rng(3); f = lambda r: (lambda a: (a - a.mean()) / a.std())(soft(d.normal(0, 1, (n, n)), r, mode='wrap')); fine, mid, big = f(1.1), f(3.2), f(34); g = .5 + .055 * fine + .030 * mid + .030 * big
    c = np.stack([g * 1.02, g, g * .97], -1); dark = f(1.6) > 3.1; c[dark] *= .55; pale = f(1.4) > 3.0; c[pale] *= 1.35
    a = np.concatenate([np.clip(c, 0, 1), np.full((n, n, 1), .3)], -1); Image.fromarray((a * 255 + .5).astype(np.uint8), 'RGBA').save(os.path.join(OUT, 'Sand.png'), optimize=True)


if __name__ == '__main__':
    if sys.argv[1] == 'sand': sand(); sys.exit()
    kit.clear(); all_ = Model('All')
    for i, name in enumerate(sys.argv[1:]):
        if name in ALL: m = ALL[name]()
        else: m = Model(name); STILL[name](m)
        all_.merge(m, move((i % 4) * -.42, i // 4 * .36))
    _, made = all_.objects(); kit.picture(os.path.join(WORK, 'props.png'), made, (1600, 1100), (.25, 1, .9), 24)
