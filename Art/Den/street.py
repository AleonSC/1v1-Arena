"""The street in front of the house and everything else round it that's near enough to move past the window frame as you walk: neighbours, trees, lamps, and the cars and people that pass.

    python3 street.py            -> Street.fbx and StreetPlan.txt  (a minute or two)

Street.fbx has each model once, all of it one mesh, so that it's drawn in one go however many there are. StreetPlan.txt says what stands where: Core/Den/DenStreet.cs puts it there. Sim/Traffic.cs
has the traffic. What's further off than NEAR is only a picture: outside.py. Both build on the same lie of the land, land(), which Sim/Traffic.cs has too.

What each corner tells Street.shader: the colour; first pair, what it's made of (KINDS) and how much of the sky it sees; second pair, on leaves where in the sprig it is, on people which limb
it belongs to, on cars where the middle of its wheel is, on houses how much of the light over the door it gets. On windows the colour's alpha says which one it is.
"""
import outside
from outside import *
from mathutils.bvhtree import BVHTree

KINDS = {n: i for i, n in enumerate('Coat Siding Shingle Lawn Tar Leaves Bark Shiny Window Curtain Lit Door CarPaint CarGlass Head Tail Skin Hair Shirt Trousers Shoe Walk'.split())}  # Street.cginc has the same
CAUSE = {0: 'Coat', 1: 'Shiny', 2: 'CarPaint', 3: 'Coat', 4: 'CarGlass', 5: 'Shiny', 14: 'Coat', 18: 'Leaves', 22: 'Head', 23: 'Tail', 24: 'CarPaint', 31: 'Bark'}  # what ProbableCause/Cars.fbx and Road.fbx are made of
kit.MATERIALS.update({n: ('None', 1.0, 0.3, 0.0) for n in KINDS})
kit.material = lambda name: bpy.data.materials.get(name) or bpy.data.materials.new(name)
AFAR = 110.0  # from there on trees have fewer leaves
lines, made_ = [], {}


# ---------------------------------------------------------------- windows

def window(m, r, x, z, w, h, lit, trim, y=0.0, near=True):
    """As in outside.py, but who's at home is up to the shader: it only gets told which window this is."""
    who = (m.__dict__.setdefault('panes', 0) % 60 + 1) / 64; m.panes += 1; e = y - 0.085 if near else y - 0.03
    if near: m.box((x, y - 0.03, z), (w + 0.2, 0.09, h + 0.2), 'Coat', trim); m.box((x, y - 0.07, z - h / 2 - 0.1), (w + 0.32, 0.16, 0.07), 'Coat', trim)
    m.quad([(x - w / 2, e, z - h / 2), (x + w / 2, e, z - h / 2), (x + w / 2, e, z + h / 2), (x - w / 2, e, z + h / 2)], 'Window', '#ffffff', alpha=who)
    if not near: return
    for s in (-1, 1): q = w * r.uniform(0.16, 0.30); a = x + s * (w / 2 - q / 2); m.quad([(a - q / 2, e - 0.006, z - h / 2), (a + q / 2, e - 0.006, z - h / 2), (a + q / 2, e - 0.006, z + h / 2), (a - q / 2, e - 0.006, z + h / 2)], 'Curtain', '#ffffff', alpha=who)
    m.box((x, e - 0.012, z), (0.045, 0.03, h), 'Coat', trim); m.box((x, e - 0.012, z), (w, 0.03, 0.055), 'Coat', trim)
    if w > 1.5: [m.box((x + s * w / 4, e - 0.012, z), (0.035, 0.03, h), 'Coat', trim) for s in (-1, 1)]


outside.window = window


# ---------------------------------------------------------------- one mesh of each

def corners(me, name): return me.uv_layers[name].data


def join(objects):
    for o in bpy.context.selected_objects: o.select_set(False)
    for o in objects: o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    if len(objects) > 1: bpy.ops.object.join()
    return bpy.context.view_layer.objects.active


def tell(me, kind, second=None):
    """Writes down what a mesh is made of."""
    n = len(me.loops); a = np.zeros((n, 2), np.float32); a[:, 0] = kind; a[:, 1] = 1
    for l in list(me.uv_layers): me.uv_layers.remove(l)
    me.uv_layers.new(name='UVMap').data.foreach_set('uv', a.ravel()); b = np.zeros((n, 2), np.float32) if second is None else np.asarray(second, np.float32); me.uv_layers.new(name='More').data.foreach_set('uv', b.ravel())


def finer(me, most):
    """Cuts up what's larger than this, so that the light on it can change along the way."""
    bm = bmesh.new(); bm.from_mesh(me)
    for _ in range(4):
        long = [e for e in bm.edges if e.calc_length() > most]
        if not long: break
        bmesh.ops.subdivide_edges(bm, edges=long, cuts=1, use_grid_fill=True)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4]); bm.to_mesh(me); bm.free()


def shaded(ob, reach=5.0, rays=40, lamp=None, floor=0.0):
    """How much of the sky each corner sees, into the first pair, and what it gets of the lamp there, into the second."""
    me = ob.data; me.calc_loop_triangles(); co = np.array([v.co for v in me.vertices]); tree_ = BVHTree.FromPolygons([tuple(c) for c in co], [tuple(p.vertices) for p in me.polygons]); r = np.random.default_rng(4)
    d = r.normal(size=(rays, 3)); d /= np.linalg.norm(d, axis=1, keepdims=True); a = np.empty(len(me.loops) * 2, np.float32); me.uv_layers['UVMap'].data.foreach_get('uv', a); a = a.reshape(-1, 2); b = np.empty(len(me.loops) * 2, np.float32); me.uv_layers['More'].data.foreach_get('uv', b); b = b.reshape(-1, 2)
    for p in me.polygons:
        n, mid = np.array(p.normal), np.array(p.center); ways = d + n * 1.02; ways /= np.linalg.norm(ways, axis=1, keepdims=True)
        for li in p.loop_indices:
            at_ = co[me.loops[li].vertex_index]; at_ = at_ + (mid - at_) * 0.06 + n * 0.012; start = Vector(at_); free = 0.0
            for w in ways:
                if w[2] < 0 and at_[2] + w[2] * reach < floor: free += 0.55 if at_[2] - floor > 0.3 else 0.35; continue
                hit = tree_.ray_cast(start, Vector(w), reach); free += 1.0 if hit[0] is None else 0.25 * hit[3] / reach
            a[li, 1] = free / rays
            if lamp is not None:
                to = np.array(lamp) - at_; far = np.linalg.norm(to); to /= far; k = max(0.0, float(n @ to))
                if k > 0 and far < 9 and tree_.ray_cast(start, Vector(to), far - 0.2)[0] is None: b[li, 1] = k / (0.4 + far * far)
    me.uv_layers['UVMap'].data.foreach_set('uv', a.ravel()); me.uv_layers['More'].data.foreach_set('uv', b.ravel())


def one(name, model, light_=False, cut=None, second=None, ao=True, **k):
    """A Model as one mesh. second: gives the second pair for a mesh, from (material, corners' places)."""
    objects = []
    for o in model.objects(False)[1]:
        mat = o.name.split('.')[0].split('_')[1]; part = o.name.split('_')[0]; bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.modifier_apply(modifier='wn'); me = o.data
        if cut and mat in ('Siding', 'Shingle', 'Coat'): finer(me, cut)
        li = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', li); co = np.array([v.co for v in me.vertices], np.float32)[li]
        tell(me, KINDS[mat], second(part, mat, co) if second else None); objects.append(o)
    ob = join(objects); lamp = None
    if light_:
        li = [l.vertex_index for p in ob.data.polygons for l in (ob.data.loops[i] for i in p.loop_indices) if abs(ob.data.uv_layers['UVMap'].data[l.index].uv[0] - KINDS['Lit']) < 0.1 and ob.data.color_attributes[0].data[l.index].color_srgb[3] > 0.9]
        lamp = np.mean([ob.data.vertices[i].co for i in li], 0) + np.array([0, -0.12, 0.1])
    if ao: shaded(ob, lamp=lamp, **k)
    if lamp is not None:  # bushes in front of a house are solid: they've no sprigs
        for a, b in zip(ob.data.uv_layers['UVMap'].data, ob.data.uv_layers['More'].data):
            if abs(a.uv[0] - KINDS['Leaves']) < 0.1: b.uv = (0, 0)
    return finish(name, ob)


def finish(name, ob):
    me = ob.data; me.materials.clear(); me.materials.append(kit.material('Street')); me.polygons.foreach_set('material_index', [0] * len(me.polygons)); ob.name = me.name = name + '_Street'; made_[name] = ob; return ob


# ---------------------------------------------------------------- models

def Home(seed, w, d, floors, roof, trim='#e9e2d0', **k):
    """A neighbour's house. Its walls are painted by whoever puts it there, and so is the door."""
    m = outside.House(seed, w, d, floors, '#ffffff', roof, trim, door='#010203', **k); r = random.Random(seed + 9); keep, m.place = m.place, turn(z=180)
    for f in range(floors):
        for x in (-0.32, 0.02, 0.34): window(m, r, x * w, 0.5 + 1.5 + 2.75 * f, 0.95, 1.2, True, trim, -d / 2)  # the back
    m.place = keep
    for (part, mat), b in list(m.bins.items()):  # the front door
        if mat != 'Shiny': continue
        m.bins[part, 'Door'] = m.bins.pop((part, mat)); m.bins[part, 'Door']['c'] = [(1, 1, 1, 0)] * len(b['c'])
    for (_, mat), b in m.bins.items():
        if mat == 'Lit': b['c'] = [(*c[:3], 1.0 if c[3] > 1 else c[3]) for c in b['c']]
        if mat == 'Leaves': m.bush = True
    return m


def leafy(name, seed, tall, wide, sprigs, tones, wood=True, size=0.36):
    """A tree: sprigs on the outsides of a heap of balls, and the branches that hold them up. Each sprig is a square that the shader cuts leaves out of."""
    r = np.random.default_rng(seed); m = Model('t'); base = tall * 0.30; tips = []; dark = '#54443a'
    for i in range(15):
        a = i * 2.4 + r.uniform(-0.4, 0.4); k = (i + 0.5) / 15; h = base + (tall - base) * (0.12 + 0.76 * k); out = wide * math.sin(math.pi * (0.18 + 0.72 * k)) * r.uniform(0.5, 0.88)
        tips.append((np.array([math.cos(a) * out, math.sin(a) * out, h]), r.uniform(0.34, 0.52) * wide * (1.12 - 0.42 * k)))
    lean = r.uniform(-0.25, 0.25, 2); objects = []
    if wood:
        m.tube([(0, 0, -0.5), (lean[0] * 0.5, lean[1] * 0.5, base), (lean[0], lean[1], tall * 0.72)], [0.036 * tall, 0.024 * tall, 0.008 * tall], 'Bark', dark, seg=8, smooth_path=4)
        for p, _ in tips[::1 if sprigs > 700 else 3]: t = min(0.9, max(0.25, p[2] / tall - 0.18)); m.tube([(lean[0] * t, lean[1] * t, tall * t * 0.8), tuple(p * np.array([0.55, 0.55, 0.92])), tuple(p)], [0.011 * tall, 0.007 * tall, 0.003 * tall], 'Bark', dark, seg=5, smooth_path=3)
        for o in m.objects(False)[1]: bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.modifier_apply(modifier='wn'); tell(o.data, KINDS['Bark']); objects.append(o)
    weight = np.array([q ** 2 for _, q in tips]); which = r.choice(len(tips), sprigs, p=weight / weight.sum()); d = r.normal(size=(sprigs, 3)); d /= np.linalg.norm(d, axis=1, keepdims=True); d[:, 2] = np.where(d[:, 2] < -0.35, -d[:, 2] * 0.6, d[:, 2])
    centre, ball = np.array([tips[i][0] for i in which]), np.array([tips[i][1] for i in which]); deep = r.uniform(0.62, 1.10, sprigs); c = centre + d * (ball * deep)[:, None] * np.array([1, 1, 0.82])
    n = d + r.normal(size=d.shape) * 0.55; n /= np.linalg.norm(n, axis=1, keepdims=True); u = np.cross(n, r.normal(size=d.shape)); u /= np.linalg.norm(u, axis=1, keepdims=True); w = np.cross(n, u); s = (r.uniform(0.75, 1.3, sprigs) * size)[:, None]
    v = np.stack([c - u * s - w * s, c + u * s - w * s, c + u * s + w * s, c - u * s + w * s], 1).reshape(-1, 3); heart = np.array([lean[0], lean[1], base + (tall - base) * 0.45]); out = np.linalg.norm((c - heart) / np.array([wide, wide, (tall - base) * 0.55]), axis=1)
    sky = np.clip(0.22 + 0.55 * ease(0.35, 1.05, out) + 0.28 * ease(-0.4, 0.9, d[:, 2]) * ease(0.6, 1.05, deep), 0, 1); soft = d * 0.75 + (c - heart) / np.linalg.norm(c - heart, axis=1, keepdims=True) * 0.55; soft /= np.linalg.norm(soft, axis=1, keepdims=True)
    pal = np.array([rgb(t) for t in tones]); col = np.clip(pal[r.integers(0, len(pal), sprigs)] * r.uniform(0.8, 1.2, (sprigs, 1)), 0, 1); me = raw_('leaves', v, np.arange(sprigs * 4).reshape(-1, 4), np.repeat(col, 4, 0), np.repeat(soft, 4, 0))
    tell(me, KINDS['Leaves'], np.tile(np.array([(-1, -1), (1, -1), (1, 1), (-1, 1)], np.float32), (sprigs, 1))); a = np.empty(len(me.loops) * 2, np.float32); me.uv_layers['UVMap'].data.foreach_get('uv', a); a[1::2] = np.repeat(sky, 4); me.uv_layers['UVMap'].data.foreach_set('uv', a)
    o = bpy.data.objects.new('leaves', me); bpy.context.scene.collection.objects.link(o); return finish(name, join(objects + [o]))


def raw_(name, v, f, col, normals=None):
    """A mesh straight from numbers. col: for each corner. normals: for each place."""
    me = bpy.data.meshes.new(name); me.from_pydata(np.asarray(v).tolist(), [], [list(q) for q in f]); a = np.ones((len(me.loops), 4), np.float32); a[:, :np.shape(col)[1]] = col; me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER').data.foreach_set('color_srgb', a.ravel()); me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))
    if normals is not None: me.normals_split_custom_set_from_vertices([tuple(n) for n in normals])
    return me


def pieces(me):
    """Which of the pieces that hang together each vertex belongs to."""
    a = np.arange(len(me.vertices)); e = np.empty(len(me.edges) * 2, np.int32); me.edges.foreach_get('vertices', e); e = e.reshape(-1, 2)
    while True:
        low = np.minimum(a[e[:, 0]], a[e[:, 1]]); b = a.copy(); np.minimum.at(b, e[:, 0], low); np.minimum.at(b, e[:, 1], low); b = b[b]
        if (b == a).all(): return a
        a = b


def borrowed_(name, file, part, wheels=False, **k):
    """One of Cause's, in this street's terms."""
    before = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(CARS, file + '.fbx')); bpy.context.view_layer.update(); new = [o for o in bpy.data.objects if o not in before]; ob = next(o for o in new if re.sub(r'\.\d+$', '', o.name) == part and o.type == 'MESH')
    me = ob.data.copy(); me.transform(ob.matrix_world); [bpy.data.objects.remove(o) for o in new]; n = len(me.loops); kind = np.empty(n * 2, np.float32); me.uv_layers['Kind'].data.foreach_get('uv', kind); kind = np.round(kind[::2]).astype(int); col = np.empty(n * 4, np.float32); c = me.color_attributes[0]; c.data.foreach_get('color_srgb', col); col = col.reshape(-1, 4)
    new_kind = np.array([KINDS[CAUSE.get(int(q), 'Coat')] for q in kind], np.float32); paint = (kind == 24) | (kind == 2) & (col[:, 3] > 0.75); new_kind[(kind == 2) & ~paint] = KINDS['Shiny']; col[paint, :3] = 1.0; second = np.zeros((n, 2), np.float32)
    if wheels:
        li = np.empty(n, np.int32); me.loops.foreach_get('vertex_index', li); co = np.array([v.co for v in me.vertices], np.float32)[li]; rim = kind == 1; low = 0.01; whole = pieces(me)[li]
        for s in (-1, 1):
            mine = rim & (co[:, 1] * s > 0.4); mid, up = ((co[mine, i].min() + co[mine, i].max()) / 2 for i in (1, 2)); rad = up - low; out = np.zeros(whole.max() + 1); np.maximum.at(out, whole, np.hypot(co[:, 1] - mid, co[:, 2] - up)); on_ = out[whole] < rad * 1.02; second[on_] = (-mid, up); print(part, 'wheel', round(float(mid), 3), round(float(up), 3), round(float(rad), 3), int(on_.sum()))
    tell(me, new_kind, second); c.data.foreach_set('color_srgb', col.ravel()); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); shaded(o, reach=2.0, rays=20, **k); return finish(name, o)


LIMBS = {'Body': 0, 'ArmL': 1, 'ArmR': 2, 'LegL': 3, 'LegR': 4, 'Head': 5, 'PawA': 6, 'PawB': 7, 'Tail': 8, 'Lead': 9}  # Street.cginc knows where each is hinged


def hinged(**high):
    """Which limb it is, and how high up that's hinged."""
    def limb(part, mat, co): a = np.zeros((len(co), 2), np.float32); a[:, 0] = LIMBS[part]; a[:, 1] = high.get(part[:3], 0); return a
    return limb


def Walker(tall, long, hair, skirt=False, cap=False):
    """Somebody out for a walk, about as far from life as the guests are: a large head, and hands without fingers. long: how long the legs are. Arms and legs hang straight down: Street.shader has them walk."""
    m = Model('w'); k = tall / 1.70; hip, neck, wide = long * k, 1.36 * k, 0.17 * k
    m.part = 'Body'
    m.lathe([(0.02, hip - 0.07 * k), (0.13 * k, hip - 0.05 * k), (0.155 * k, hip + 0.03 * k)], 'Trousers', '#ffffff', seg=16, size=1)
    m.lathe([(0.158 * k, hip + 0.0 * k), (0.16 * k, hip + 0.10 * k), (0.165 * k, neck - 0.26 * k), (0.175 * k, neck - 0.12 * k), (0.13 * k, neck - 0.03 * k), (0.055 * k, neck + 0.01 * k), (0.0, neck + 0.015 * k)], 'Shirt', '#ffffff', seg=18)
    if skirt: m.lathe([(0.26 * k, hip - 0.36 * k), (0.21 * k, hip - 0.12 * k), (0.162 * k, hip + 0.04 * k)], 'Trousers', '#ffffff', seg=18, caps=False); m.lathe([(0.15 * k, hip + 0.03 * k), (0.2 * k, hip - 0.12 * k), (0.25 * k, hip - 0.36 * k)], 'Trousers', '#9a9a9a', seg=18, caps=False)
    for s, n in ((1, 'L'), (-1, 'R')):
        m.part = 'Arm' + n; x = s * (wide + 0.035 * k); top = neck - 0.10 * k; m.tube([(x - s * 0.05 * k, 0, top + 0.02 * k), (x, 0, top - 0.10 * k), (x + s * 0.02 * k, 0, top - 0.28 * k), (x + s * 0.02 * k, 0, top - 0.52 * k)], [0.062 * k, 0.058 * k, 0.05 * k, 0.044 * k], 'Shirt', '#f4f4f4', seg=9, smooth_path=3); m.ball((x + s * 0.02 * k, -0.005, top - 0.57 * k), (0.042 * k, 0.05 * k, 0.062 * k), 'Skin', '#ffffff', seg=9)
        m.part = 'Leg' + n; x = s * 0.088 * k; m.tube([(x, 0, hip), (x, 0, hip * 0.72), (x, 0, hip * 0.5), (x, 0, hip * 0.3), (x, 0, 0.09)], [0.085 * k, 0.076 * k, 0.066 * k, 0.058 * k, 0.056 * k], 'Skin' if skirt else 'Trousers', '#ffffff', seg=10, smooth_path=3); m.ball((x, -0.045 * k, 0.045), (0.058 * k, 0.135 * k, 0.055), 'Shoe', '#ffffff', seg=10); m.box((x, -0.045 * k, 0.012), (0.10 * k, 0.24 * k, 0.024), 'Coat', '#d8d4c8', bevel=0.01, seg=1)
    m.part = 'Head'; h = 0.165 * (0.4 + 0.6 * k); c = neck + 0.03 * k + h; m.cyl((0, 0, neck + 0.01 * k), 0.05 * k, 0.12 * k, 'Skin', '#e8e8e8', seg=10); m.ball((0, 0, c), (h * 0.95, h * 0.95, h * 1.04), 'Skin', '#ffffff', seg=18); m.ball((0, -h * 0.97, c - h * 0.12), (h * 0.12, h * 0.14, h * 0.11), 'Skin', '#f2e2dc', seg=8)
    for s in (-1, 1): m.ball((s * h * 0.36, -h * 0.86, c + h * 0.08), (h * 0.10, h * 0.07, h * 0.16), 'Coat', '#1d1a1e', seg=8); m.ball((s * h * 0.95, 0.0, c - h * 0.05), (h * 0.13, h * 0.2, h * 0.24), 'Skin', '#ffffff', seg=8)
    if cap: m.lathe([(h * 1.03, c + h * 0.18), (h * 1.02, c + h * 0.45), (h * 0.8, c + h * 0.88), (0, c + h * 1.12)], 'Shirt', '#d8d8d8', seg=18); m.ball((0, -h * 1.05, c + h * 0.26), (h * 0.72, h * 0.62, h * 0.07), 'Shirt', '#bcbcbc', seg=12)
    else: m.ball((0, h * 0.10, c + h * 0.16), (h * 1.07, h * 1.03, h * 1.02), 'Hair', '#ffffff', seg=16, rot=(18, 0, 0))
    if hair == 'long': m.ball((0, h * 0.52, c - h * 0.42), (h * 0.92, h * 0.6, h * 1.05), 'Hair', '#ffffff', seg=14)
    if hair == 'tail': m.tube([(0, h * 0.9, c + h * 0.45), (0, h * 1.5, c + h * 0.35), (0, h * 1.6, c - h * 0.7)], [h * 0.24, h * 0.32, h * 0.08], 'Hair', '#ffffff', seg=8, smooth_path=3)
    if hair == 'bun': m.ball((0, h * 0.75, c + h * 0.95), h * 0.42, 'Hair', '#ffffff', seg=10)
    return m, dict(Leg=hip, Arm=neck - 0.10 * k)


def Dog():
    m = Model('d'); c = '#ffffff'; m.tube([(0, 0.27, 0.42), (0, 0.10, 0.41), (0, -0.14, 0.43), (0, -0.25, 0.48)], [0.085, 0.105, 0.125, 0.09], 'Hair', c, seg=12, smooth_path=3)
    m.tube([(0, -0.20, 0.48), (0, -0.34, 0.62)], [0.085, 0.07], 'Hair', c, seg=10); m.ball((0, -0.38, 0.68), (0.085, 0.10, 0.085), 'Hair', c, seg=12); m.tube([(0, -0.42, 0.66), (0, -0.55, 0.635)], [0.055, 0.035], 'Hair', c, seg=9); m.ball((0, -0.565, 0.65), 0.022, 'Coat', '#17151a', seg=7); m.ring((0, -0.27, 0.55), 0.088, 0.014, 'Coat', '#c0392f', rot=(48, 0, 0), seg=14, sides=5)
    for s in (-1, 1): m.ball((s * 0.075, -0.35, 0.70), (0.022, 0.05, 0.075), 'Hair', '#b8b8b8', seg=8, rot=(0, s * 20, 0)); m.ball((s * 0.042, -0.455, 0.70), 0.013, 'Coat', '#17151a', seg=6)
    for x, y, p in ((0.06, -0.17, 'PawA'), (-0.06, -0.17, 'PawB'), (0.06, 0.22, 'PawB'), (-0.06, 0.22, 'PawA')): m.part = p; m.tube([(x, y, 0.42), (x, y + 0.02, 0.2), (x, y, 0.035)], [0.05, 0.032, 0.03], 'Hair', c, seg=8); m.ball((x, y - 0.02, 0.025), (0.036, 0.05, 0.028), 'Hair', c, seg=7)
    m.part = 'Tail'; m.tube([(0, 0.26, 0.46), (0, 0.38, 0.56), (0, 0.42, 0.70)], [0.03, 0.024, 0.012], 'Hair', c, seg=7, smooth_path=3)
    m.part = 'Lead'; m.tube([(0, -0.24, 0.62), (0.18, -0.10, 0.62), (0.42, 0.06, 0.80), (0.55, 0.10, 0.90)], 0.008, 'Coat', '#b03a30', seg=5, smooth_path=4); return m


def Stop():
    m = Model('stop'); m.cyl((0, 0, 1.2), 0.03, 2.4, 'Coat', '#8d9092', seg=8); a = [(math.cos(i * math.pi / 4 + math.pi / 8) * 0.36, math.sin(i * math.pi / 4 + math.pi / 8) * 0.36) for i in range(8)]; m.slab(a, 0.015, 'Coat', '#e9e6dc', m=at((0, -0.035, 2.15), (90, 0, 0))); m.slab([(x * 0.92, y * 0.92) for x, y in a], 0.012, 'Coat', '#b8261f', m=at((0, -0.045, 2.15), (90, 0, 0))); m.text('STOP', (0, -0.062, 2.15), 0.22, 'Coat', '#f0ede4', deep=0.004); return m


def Hydrant():
    m = Model('hydrant'); c = '#c23a2a'; m.lathe([(0.15, 0), (0.15, 0.05), (0.10, 0.07), (0.10, 0.48), (0.135, 0.50), (0.135, 0.54), (0.11, 0.62), (0.04, 0.68), (0.04, 0.73), (0, 0.735)], 'Shiny', c, seg=14)
    for s in (-1, 1): m.cyl((s * 0.12, 0, 0.38), 0.045, 0.09, 'Shiny', '#d8d4c8', rot=(0, 90, 0), seg=10)
    m.cyl((0, -0.12, 0.36), 0.06, 0.09, 'Shiny', '#d8d4c8', rot=(90, 0, 0), seg=10); return m


# ---------------------------------------------------------------- the ground

RIBS = []  # what lies on it: (places, faces, colour, what it's made of)


def strip(points, half, mat, col, up, skirt=0.5, off=0.0):
    """A strip over the land through points, this far to each side of the way, with edges that go down into the ground."""
    p = np.array(points, float); d = np.gradient(p, axis=0); d /= np.linalg.norm(d, axis=1, keepdims=True); side = np.stack([d[:, 1], -d[:, 0]], 1); n = len(p); v, k = [], 0
    for q, down in ((-half, skirt), (-half, 0), (0, 0), (half, 0), (half, skirt)):
        if down and not skirt: continue
        at_ = p + side * (off + q); v += [tuple(on(x, z, up - down)) for x, z in at_]; k += 1
    f = [(j * n + i, (j + 1) * n + i, (j + 1) * n + i + 1, j * n + i + 1) for j in range(k - 1) for i in range(n - 1)]; RIBS.append((np.array(v), np.array(f), col, mat))


def roads(x, z):
    """How far from the middle of the nearest street."""
    s, q = along(x, z); return np.minimum(np.abs(np.asarray(z) - 16.4), np.where(s > -3, np.abs(q), 1e3))


def Ground():
    front = [(x, 16.4) for x in np.arange(-190, 191, 2.5)]; hill = [by_street(s, 0) for s in np.arange(-3.6, 191, 2.5)]; later = [by_street(s, 0) for s in np.arange(3.2, 191, 2.5)]
    for way_, first in ((front, True), (later, False)):
        e = 0.0 if first else -0.006; strip(way_, 6.0 if first else 5.7, 'Walk', '#8d877c', 0.05 + e); strip(way_, 4.55, 'Lawn', '#4a6a34', 0.075 + e, 0.3)
    strip(front, 3.65, 'Walk', '#a19b90', 0.10, 0.3); strip([by_street(s, 0) for s in np.arange(2.0, 191, 2.5)], 3.65, 'Walk', '#a19b90', 0.098, 0.3)
    strip(front, 3.45, 'Tar', '#3c3d42', 0.112, 0); strip([by_street(s, 0) for s in np.arange(-2.6, 191, 2.5)], 3.45, 'Tar', '#3c3d42', 0.110, 0)
    # The kerb goes round the corner instead of up to a point.
    for g in (-1, 1):
        a, b = 19.85, 3.45; tip = np.array(by_street((a - 20.0 - RIGHT[1] * g * b) / AHEAD[1], g * b)); out, up = np.array([g, 0.0]), np.array(AHEAD); reach = 3.2; arc = [tip + out * reach * (1 - t) ** 2 + up * reach * t ** 2 for t in np.linspace(0, 1, 9)]
        for h, k, col, mat in ((0.1115, 1.0, '#3c3d42', 'Tar'), (0.101, 1.22, '#a19b90', 'Walk')): p = [tip - out * 0.4 - up * 0.4] + [tip + (q - tip) * k for q in arc]; v = np.array([tuple(on(x, z, h)) for x, z in p]); RIBS.append((v, np.array([(0, i, i + 1, i + 1) for i in range(1, 9)]), col, mat))
    # Where they meet, the kerb is lowered for whoever walks along.
    for q in (-5.1, 5.1): strip([by_street(4.1, q), by_street(5.6, q), by_street(7.0, q)], 0.7, 'Walk', '#8d877c', 0.085, 0.3)
    for s in np.arange(9, 188, 6.0): strip([by_street(s, 0), by_street(s + 1.4, 0), by_street(s + 2.8, 0)], 0.075, 'Tar', '#d8b64a', 0.122, 0)
    for x in np.arange(-187, 187, 6.0):
        if not -12 < x < 0: strip([(x, 16.4), (x + 1.4, 16.4), (x + 2.8, 16.4)], 0.075, 'Tar', '#d8b64a', 0.124, 0)
    strip([by_street(5.6, 0.2), by_street(5.6, 1.8), by_street(5.6, 3.3)], 0.2, 'Tar', '#d8d4c8', 0.122, 0)
    for z0 in (-126, -58, 84, 152): strip([(x, z0) for x in np.arange(max(58, 66 - 0.27 * max(z0 - 20, 0)), 190, 4.0)], 3.4, 'Tar', '#45464c', 0.12)
    for x0 in (70, 163): strip([(x0, z) for z in np.arange(-180, 185, 4.0) if abs(z - 16.4) > 3], 3.4, 'Tar', '#45464c', 0.105)
    # Ours: the drive, and the path to the street.
    strip([(-7.9, z) for z in np.linspace(2.4, 13.0, 9)], 1.55, 'Walk', '#8a857a', 0.083, 0.3)
    az = np.radians(np.arange(0, 360.1, 2.0)); far = np.concatenate([[0.5], np.arange(2, 40, 1.4), np.geomspace(41.5, NEAR * 1.14, 42)]); a, r = np.meshgrid(az, far); x, z = EYE[0] + np.sin(a) * r, EYE[1] + np.cos(a) * r; q = roads(x, z); y = land(x, z) - 0.45 * ease(5.6, 4.2, q) * (np.hypot(x, z) < 186); n = len(az)
    f = [(j * n + i, (j + 1) * n + i, (j + 1) * n + i + 1, j * n + i + 1) for j in range(len(far) - 1) for i in range(n - 1)]; r_ = np.random.default_rng(3); tone = np.array(rgb('#4a6a34')); RIBS.insert(0, (np.stack([-x, -z, y], -1).reshape(-1, 3), np.array(f), '#4a6a34', 'Lawn'))
    # Less of the sky gets to it next to a wall and under a tree.
    dim = np.ones(x.size); gx, gz = x.ravel(), z.ravel()
    for l in lines:
        w = l.split()
        if w[0] == 'lamp': continue
        px, pz, a_, k = float(w[1]), float(w[3]), D(float(w[4])), float(w[5]); dx, dz = gx - px, gz - pz; lx, lz = dx * math.cos(a_) - dz * math.sin(a_), dx * math.sin(a_) + dz * math.cos(a_)
        if w[0][:4] == 'Tree': dim *= 1 - 0.62 * np.exp(-(np.hypot(dx, dz) / (3.0 * k)) ** 2)
        if w[0][:5] == 'House': dim *= 1 - 0.6 * ease(2.2, -0.5, np.hypot(np.maximum(np.abs(lx) - 4.8, 0), np.maximum(np.abs(lz - 0.8) - 5, 0)))
        if w[0] in ('Saloon', 'Van'): dim *= 1 - 0.6 * ease(1.2, 0, np.hypot(np.maximum(np.abs(lx) - 0.8, 0), np.maximum(np.abs(lz) - 2, 0)))
    dim *= 1 - 0.5 * ease(1.5, 0, np.hypot(np.maximum(np.abs(gx - 8.5) - 3.8, 0), np.maximum(np.abs(gz - 0.4) - 5, 0)))
    v, faces, cols, kinds, k = [], [], [], [], 0
    for p, f, c, mat in RIBS: v.append(p); three = len(f) and f[0][2] == f[0][3]; f = f[:, :3] if three else f; faces += (f + k).tolist(); cols += [rgb(c)] * f.size; kinds += [KINDS[mat]] * f.size; k += len(p)
    me = raw_('land', np.concatenate(v), faces, np.array(cols)); bm = bmesh.new(); bm.from_mesh(me); bm.normal_update()
    for f in bm.faces:
        if f.normal.z < -0.05: f.normal_flip()
    bm.to_mesh(me); bm.free(); tell(me, np.array(kinds, np.float32)); o = bpy.data.objects.new('Land', me); bpy.context.scene.collection.objects.link(o)
    li = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', li); a = np.empty(len(me.loops) * 2, np.float32); me.uv_layers['UVMap'].data.foreach_get('uv', a); a[1::2] = np.concatenate([dim, np.ones(len(me.vertices) - len(dim))])[li]; me.uv_layers['UVMap'].data.foreach_set('uv', a)
    # Skirts face out, and nothing on it is round.
    me.polygons.foreach_set('use_smooth', [False] * len(me.polygons)); return finish('Land', o)


# ---------------------------------------------------------------- what stands where

def put_(model, x, z, facing=0.0, up=0.0, size=1.0, tint='#ffffff', trim='#ffffff', seed=None, flag='-'):
    assert model in made_, model; seed = (len(lines) * 0.618034) % 1 if seed is None else seed; lines.append(f'{model} {x:.3f} {float(land(x, z)) + up:.3f} {z:.3f} {facing % 360:.1f} {size:.3f} {tint[1:]} {trim[1:]} {seed:.3f} {flag}')


def models():
    looks = [('House0', 1, 9.2, 8, 2, '#33343c', {}), ('House1', 2, 9.8, 7.6, 1, '#4a332a', dict(garage=1, porch=False)), ('House2', 3, 8.6, 8.6, 2, '#2f2c30', dict(front=True)), ('House3', 4, 10.0, 8, 2, '#40332e', dict(garage=-1)), ('House4', 5, 9.0, 8, 2, '#3b2f2c', {}), ('House5', 6, 8.8, 8.4, 2, '#2c2b33', dict(front=True))]
    for name, seed, w, d, floors, roof, k in looks: t = time.time(); o = one(name, Home(seed, w, d, floors, roof, **k), True, 1.7); print(name, len(o.data.polygons), f'{time.time() - t:.0f}s', flush=True)
    for i in range(8): one('Hut%d' % i, Hut(i), rays=14)
    summer, dark, light_ = ('#3b5a2a', '#4a6c33', '#5a7c38'), ('#2f4c26', '#3c5f2e', '#4b6f36'), ('#58752f', '#6b8436', '#4b662c')
    for i, (tall, wide, tones) in enumerate(((8.5, 3.0, summer), (10.5, 3.8, dark), (7.0, 2.6, light_), (9.5, 2.9, ('#7a4a30', '#8c5434', '#66402c')))): leafy('Tree%d' % i, i, tall, wide, 1500, tones); leafy('Far%d' % i, i, tall, wide, 260, tones, size=0.78)
    leafy('Big', 11, 11.0, 4.6, 3200, dark, size=0.34); [leafy('Bush%d' % i, 30 + i, 1.7, 0.95, 420, t, False, 0.17) for i, t in enumerate((dark, light_))]
    for i in range(2): borrowed_('Pine%d' % i, 'Road', 'Pine%d' % i)
    borrowed_('Pole', 'Road', 'Pole'); borrowed_('Saloon', 'Cars', 'Saloon', True); borrowed_('Van', 'Cars', 'Van', True)
    m = Lamp()
    for (_, mat), b in m.bins.items():
        if mat == 'Lit': b['c'] = [(*c[:3], 1.0) for c in b['c']]
    one('Lamp', m, ao=False); m = Model('bike'); m.merge(Bike(), move(0, 0, 0.05) @ turn(x=83)); one('Bike', m, ao=False); one('Flamingo', Flamingo(), rays=16); one('Mailbox', Mailbox(), rays=16); one('Stop', Stop(), ao=False); one('Hydrant', Hydrant(), rays=16)
    m = Model('slab'); m.box((0, 0, 0), (1.12, 0.7, 0.12), 'Walk', '#9a9387', bevel=0.02); one('Slab', m, ao=False)
    for name, w in (('Man', Walker(1.76, 0.86, 'short')), ('Woman', Walker(1.66, 0.84, 'long')), ('Runner', Walker(1.70, 0.86, 'tail')), ('Lady', Walker(1.62, 0.80, 'bun', skirt=True)), ('Kid', Walker(1.22, 0.76, 'short', cap=True)), ('Dog', (Dog(), dict(Paw=0.42)))): one(name, w[0], second=hinged(**w[1]), reach=0.6, rays=24)
    tufts = Model('flowers'); r = random.Random(4)
    for _ in range(9): x, y, h = r.uniform(-0.15, 0.15), r.uniform(-0.13, 0.13), r.uniform(0.14, 0.32); tufts.ball((x, y, h), 0.028, 'Walk', '#ffffff', seg=6)
    for (_, mat), b in list(tufts.bins.items()): tufts.bins['Body', 'Shirt'] = tufts.bins.pop(('Body', mat))
    f = one('petals', tufts, ao=False); g = leafy('green', 60, 0.30, 0.17, 90, ('#46683a', '#5a7c40'), False, 0.05); del made_['petals'], made_['green']; finish('Flowers', join([f, g]))
    # The boards of our own yard's fence, as they look from the street.
    m = Model('boards'); r = random.Random(2)
    for (x0, z0), (x1, z1) in (((4.72, 5.36), (12.36, 5.36)), ((12.36, 5.36), (12.36, -4.5)), ((12.36, -4.5), (4.72, -4.5))):
        n = int(math.hypot(x1 - x0, z1 - z0) / 0.15); a = math.atan2(x1 - x0, z1 - z0)
        for i in range(n): t = (i + 0.5) / n; m.box(spot(x0 + (x1 - x0) * t, z0 + (z1 - z0) * t, 0.5), (0.143, 0.018, 1.84), 'Coat', shade('#8a5f3e', r.uniform(0.8, 1.15)), rot=(0, 0, 90 - math.degrees(a)))
    one('Boards', m, ao=False)


def layout():
    r = random.Random(8); walls = ['#7f95a8', '#b99f70', '#a8563f', '#9aa88a', '#d2c6aa', '#77698f', '#8d9a8a', '#c4a78c', '#b8c2c4', '#5f7a74']; doors = ['#a23a2e', '#2f4a6a', '#7c2f28', '#3a5a3a', '#d6a53a', '#2f5a4a', '#ece6da']; paints = ['#8a2f2a', '#3d5c80', '#3f5a44', '#c9bda2', '#1f2430', '#b8bcc2', '#a8742c', '#6a7f86']
    span = {1: (1, 9.8 / 2 + 1.9), 3: (-1, 10.0 / 2 + 1.9)}; count = [0]
    def home(which, x, z, facing, up=0.0, reach=15.2):
        i = count[0]; count[0] += 1; put_('House%d' % which, x, z, facing, up, 1, walls[(i * 7 + 3) % len(walls)], doors[(i * 5 + 1) % len(doors)])
        if which not in span: return
        s, a = span[which]; ox, oz = -s * a, 5.6; c, q = math.cos(D(facing)), math.sin(D(facing)); there = [(x + ox * c + v * q, z - ox * q + v * c) for v in np.linspace(1.9, 8 + 0.1, 6).tolist() + np.linspace(8.6, reach - 3.7, 4).tolist()]; strip(there, 1.45, 'Walk', '#857f75', 0.082, 0.3)
        if i % 3:  # somebody's car, in front of their garage
            put_('Van' if i % 5 == 0 else 'Saloon', x + ox * c + oz * q, z - ox * q + oz * c, facing + 180 * (i % 2), 0.07, 1, paints[i % len(paints)], flag='parked')
    def tree_(k, x, z, size, near=None): put_(('Tree' if math.hypot(x - EYE[0], z - EYE[1]) < AFAR else 'Far') + str(k % 4), x, z, r.uniform(0, 360), 0, size)
    order = [4, 0, 2, 3, 5, 1, 0, 4, 2, 5, 3, 0]
    for i in range(10):
        for q in (-1, 1):
            s = 13.5 + i * 17.0 + (4 if q > 0 else 0); x, z = by_street(s, q * 15.2); home(order[(i + (5 if q > 0 else 0)) % 12], x, z, STREET + (90 if q < 0 else -90))
            if i < 9: tree_(i * 3 + q + 1, *by_street(s + 8.6, q * 8.6), r.uniform(0.75, 1.0))
            tree_((i + 1) % 3, *by_street(s + r.uniform(-3, 3), q * 27), r.uniform(1.0, 1.45))
            if i % 2 == (q > 0): put_('Pine%d' % (i % 2), *by_street(s + 6, q * 24), r.uniform(0, 360), 0, r.uniform(0.9, 1.3))
            strip([by_street(s, q * 5.6), by_street(s, q * 7.4), by_street(s, q * 9.4)], 0.6, 'Walk', '#8d877c', 0.05, 0.3)
    for i, x in enumerate((-46, -65, -84, -103, -122, -141, 26, 45, 64, 83)):
        home((i + 2) % 6, x, 31.5, 180); strip([(x, 25.6), (x, 24), (x, 22.2)], 0.6, 'Walk', '#8d877c', 0.05, 0.3)
        tree_(i, x + 9.4, 25.6, r.uniform(0.75, 1.0)); tree_(i + 1, x + r.uniform(-4, 4), 43 + r.uniform(0, 4), r.uniform(1.0, 1.4))
    for i, x in enumerate((-27, -46, -65, -84, -103, -122, -141, 27, 46, 65, 84)):  # our side
        home((i * 5 + 3) % 6 if i != 7 else 0, x, 0.2, 0, 0, 16.2); strip([(x, 6.2), (x, 8), (x, 10.6)], 0.6, 'Walk', '#8d877c', 0.05, 0.3)
        tree_(i + 2, x + 9.4, 7.0, r.uniform(0.75, 1.0)); tree_(i, x + r.uniform(-4, 4), -13 - r.uniform(0, 4), r.uniform(0.9, 1.3))
    for i, x in enumerate(range(-116, 100, 19)): home((i * 5) % 6, x + r.uniform(-1, 1), -36 + r.uniform(-1, 1), 180, 0, 18); tree_(i, x + 9.5, -22 + r.uniform(-3, 3), r.uniform(0.9, 1.4)); tree_(i + 1, x + 5, -52 - r.uniform(0, 8), r.uniform(1, 1.5))
    for x, z, k in ((-15.5, 6.8, 0.95), (-17.5, -6, 1.15), (20.0, -9.5, 1.0), (-14, -19, 1.2), (13, -14.5, 0.9), (19.6, 26.6, 0.9)): tree_(int(k * 20) % 3, x, z, k)
    for z in np.arange(-9, 6, 1.35): put_('Bush%d' % r.randrange(2), 16.2 + r.uniform(-0.3, 0.4), z, r.uniform(0, 360), -0.35, r.uniform(0.62, 0.95)); put_('Bush%d' % r.randrange(2), -20.2 + r.uniform(-0.3, 0.4), z, r.uniform(0, 360), -0.35, r.uniform(0.62, 0.95))
    # The woods behind, down to where the picture goes on.
    for _ in range(150):
        a, d = r.uniform(150, 350), r.uniform(62, NEAR); x, z = way(a, d); s, q = along(x, z)
        if abs(z - 16.4) < 55 or abs(z + 36) < 14 and abs(x) < 125 or s > 0 and abs(q) < 34: continue
        put_('Pine%d' % r.randrange(2) if r.random() < 0.4 else 'Far%d' % r.randrange(3), x, z, r.uniform(0, 360), 0, r.uniform(1.0, 1.6))
    # The town below begins.
    def free(x, z): return x + 0.27 * max(z - 20, 0) > 52 and not x < 100 and z > -45 and math.hypot(x, z) < NEAR + 4 and not 18 < math.degrees(math.atan2(x - EYE[0], z - EYE[1])) < 35 or x > 58 and (z < -50 or z > 60) and math.hypot(x, z) < NEAR + 4 and not 18 < math.degrees(math.atan2(x - EYE[0], z - EYE[1])) < 35
    for z0 in (-126, -58, 16.4, 84, 152):
        for x in np.arange(58, 175, 15.5):
            for s in (-1, 1):
                x1, z1 = x + r.uniform(-1, 1), z0 + s * (13 + r.uniform(0, 2))
                if r.random() < 0.88 and min(abs(x1 - 70), abs(x1 - 163)) > 9 and free(x1, z1): put_('Hut%d' % r.randrange(8), x1, z1, 0 if s < 0 else 180)
                x1, z1 = x + 7.5 + r.uniform(-2, 2), z0 + s * r.uniform(8, 26)
                if r.random() < 0.8 and free(x1, z1) and min(abs(x1 - 70), abs(x1 - 163)) > 6: tree_(r.randrange(3), x1, z1, r.uniform(0.7, 1.15))
        for x in np.arange(74, 170, 31.0):
            if z0 != 16.4 and free(x, z0): put_('Lamp', x, z0 - 4.4, 0)
    # Lamps: Street.shader wants to know where their light is.
    def lamp(x, z, facing):
        put_('Lamp', x, z, facing); a, b = x + math.sin(D(facing)) * 1.98, z + math.cos(D(facing)) * 1.98
        lines.append(f'lamp {a:.3f} {float(land(x, z)) + 6.95:.3f} {b:.3f}')
    for x in (-24, 14, -62, 48, 84, -100, 122, -138): lamp(x, 11.95, 0)
    for i in range(7): q = 1 if i % 2 == 0 else -1; lamp(*by_street(21 + i * 23.0, q * 4.2), STREET + (90 if q < 0 else -90))
    # Wires, from pole to pole.
    line, down = [(by_street(-3 + 11 + i * 34.0, 6.6), STREET) for i in range(5)], [((x, 23.0), 90) for x in (-165.5, -131.5, -97.5, -63.5, -29.5, 4.5, 38.5, 72.5, 106.5, 140.5, 174.5)]; wires = Model('wires')
    for posts in (line, down):
        for (x, z), a in posts: put_('Pole', x, z, a)
        for ((x0, z0), a), ((x1, z1), _) in zip(posts, posts[1:]):
            for off, h in ((-0.8, 8.35), (0.0, 8.5), (0.8, 8.35), (0.1, 6.6)):
                ox, oz = math.cos(D(a)) * off, -math.sin(D(a)) * off; p, q = on(x0, z0, h), on(x1, z1, h); wires.tube([p.lerp(q, t) + spot(ox, oz, -0.75 * 4 * t * (1 - t)) for t in np.linspace(0, 1, 9)], 0.016 if h > 7 else 0.03, 'Coat', '#15151a', seg=3)
    one('Wires', wires, ao=False)
    put_('Stop', *by_street(5.8, 4.3), STREET); put_('Hydrant', 1.6, 12.3)
    # Our own front yard: the path to the street, and what got left on the lawn.
    path = [(-2.3 - 2.7 * float(ease(4.4, 11, z)), z) for z in np.linspace(3.3, 10.0, 9)]
    for i, (x, z) in enumerate(path): put_('Slab', x, z, -12 * math.sin(math.pi * i / 8) + r.uniform(-3, 3), 0.02)
    for i, z0 in enumerate(np.linspace(3.4, 9.9, 24)):
        for side in (-1, 1): x, z = -2.3 - 2.7 * float(ease(4.4, 11, z0)) + side * r.uniform(0.74, 0.9), z0 + r.uniform(-0.06, 0.06); put_('Flowers', x, z, i * 50, 0, r.uniform(0.9, 1.2), r.choice(['#ffd24a', '#ff7a9c', '#fff2e0', '#d86aff']))
    put_('Mailbox', -3.75, 10.0, 0); put_('Flamingo', -5.4, 6.9, 60); put_('Flamingo', -5.2, 8.3, 118, size=0.92); put_('Bike', 0.6, 7.4, 60, 0.0)
    put_('Boards', 0, 0, up=0.42); put_('Tree1', 10.35, 2.95, 40, 0, 0.62, flag='yard'); put_('Wires', 0, 0, up=0.42); put_('Land', 0, 0, up=0.42)


def build():
    t = time.time(); kit.clear(); RIBS.clear(); lines.clear(); made_.clear(); models(); print(f'models, {time.time() - t:.0f}s', flush=True)
    one_land = Model('x'); made_['Land'] = None; layout(); Ground(); root = bpy.data.objects.new('Street', None); bpy.context.scene.collection.objects.link(root)
    for name, o in made_.items(): o.parent = root
    tris = {n: sum(len(p.vertices) - 2 for p in o.data.polygons) for n, o in made_.items()}; print(tris); total = sum(tris[l.split()[0]] for l in lines if l[:4] != 'lamp'); print(len(lines), 'things,', total, 'triangles in all of it')
    kit.export('Street', [root] + list(made_.values())); path = os.path.join(OUT, 'Street.fbx'); print(path, os.path.getsize(path) >> 10, 'KB', f'{time.time() - t:.0f}s')
    open(os.path.join(OUT, 'StreetPlan.txt'), 'w').write('# What stands where round the house. Written by Art/Den/street.py: model, x y z, turned how far, size, two colours, a number of its own, and "parked" or "yard" (seen from anywhere but there)\n' + '\n'.join(lines) + '\n')


if __name__ == '__main__': build()
