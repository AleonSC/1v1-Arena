"""Probable Cause with hands that float: the car, the bridge, and people without arms, for all the looks.

Everything is given in the game's axes (x to the right, y up, z ahead), as in Art/ProbableCause/layby.py. A look is a module that says what
the people are like and what every kind of material becomes; see felt.py, vinyl.py and noir.py."""
import os, sys, tempfile
HERE = os.path.dirname(os.path.abspath(__file__))
os.environ.setdefault('CAUSE_WORK', os.path.join(tempfile.gettempdir(), 'cause-mockups'))
sys.path.insert(0, os.path.join(HERE, '..', '..', 'Art', 'ProbableCause'))
from layby import *
import people, props, wagon
HERE = os.path.dirname(os.path.abspath(__file__))
MODELS = os.path.join(kit.ROOT, 'Assets', 'Resources', 'ProbableCause')
RED, BLUE = '#e0342b', '#2f6bf0'
C = Matrix(((-1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))  # the game's axes to Blender's
Q = float(next((a for a in sys.argv[1:] if a.replace('.', '').isdigit()), 1))
OUT = os.environ.get('OUT', os.path.join(HERE, 'pictures'))

for k in ('Eye', 'Thread', 'Moon', 'Beam'): KINDS[k] = (0, 0.3); kit.MATERIALS[k] = ('', 0.0, 0.3, 0.0)


def made_of(fn):
    """fn(kind) says what every kind of surface looks like from here on."""
    def material(kind):
        m = bpy.data.materials.get(kind)
        if m is None: m = bpy.data.materials.new(kind); m.use_nodes = True; fn(kind, m.node_tree)
        return m
    kit.material = base.material = bench.material = material


def lin(h):
    return (*[c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in kit.rgb(h)], 1)


# ---------------------------------------------------------------- hands

# How far the fingers spread; for the pointing finger, the middle one and the last one how far each bone bends; where the thumb goes, and how it bends.
POSES = {
    'Open': (13, ((6, 10, 8), (4, 8, 8), (8, 12, 10)), (-0.85, -0.20, 0.50), (4, 8, 8)),
    'Wave': (19, ((-4, 2, 2), (-6, 2, 2), (-2, 4, 4)), (-0.95, 0.05, 0.42), (0, 4, 4)),
    'Grip': (5, ((36, 48, 30), (38, 50, 30), (42, 50, 30)), (-0.55, -0.75, 0.50), (4, 24, 22)),
    'Fist': (1, ((76, 88, 60), (78, 90, 60), (80, 90, 60)), (-0.40, -0.62, 0.60), (4, 50, 36)),
    'Point': (3, ((2, 4, 4), (76, 90, 60), (80, 90, 60)), (-0.42, -0.62, 0.58), (4, 46, 30)),
    'Pinch': (6, ((44, 38, 20), (18, 26, 18), (10, 18, 14)), (-0.35, -0.80, 0.62), (6, 14, 10)),
}


def hand(name, pose, col, fat=0.0165, kind='Skin', size=1.3, sleeve=None, voxel=0.0045, faces=4200):
    """A right hand with three fingers and a thumb: the wrist at (0, 0, 0), fingers along +z, palm down, thumb to the left. sleeve(p): what it comes out of."""
    p = Piece(name); p.part = name
    spread, curls, thumb, bent = POSES[pose]
    s = [((0, 0, -0.012), (0, 0, 0.022), 0.030, 0.034), ((0.002, 0.0, 0.050), (0.047, 0.026, 0.044)), ((-0.022, -0.008, 0.040), (0.024, 0.021, 0.032))]
    for i, (x, l) in enumerate(((-0.0305, 0.93), (0.0, 1.0), (0.0305, 0.84))):
        a = math.radians(spread * (i - 1))
        s += people.finger((x, 0.002, 0.080), (math.sin(a), 0, math.cos(a)), (0, -1, 0), (0.034 * l, 0.027 * l, 0.020 * l), curls[i], fat)
    s += people.finger((-0.030, -0.004, 0.026), thumb, (0.55, -0.55, 0.45), (0.034, 0.028, 0.020), bent, fat * 1.12)
    s = [(tuple(size * q for q in v[0]), tuple(size * q for q in v[1]), v[2] * size, v[3] * size) if len(v) == 4 else (tuple(size * q for q in v[0]), tuple(size * q for q in v[1])) for v in s]
    p.soft(s, kind, col, voxel=voxel, smooth=5, faces=faces)
    if sleeve: sleeve(p)
    return p


def frame(at_, z, y=(0, 1, 0), flip=False, size=1.0):
    """Where a thing goes whose own +z is to look along z and whose +y towards y. flip: a left hand out of a right one."""
    z = Vector(z).normalized(); y = Vector(y); y = (y - z * y.dot(z)).normalized(); x = y.cross(z)
    r = Matrix((x, y, z)).transposed().to_4x4() @ kit.scale(-size if flip else size, size, size)
    return C @ Matrix.Translation(at_) @ r @ C.inverted()


def shown(p, m=None):
    """In the picture. m: where; or None if it was made in its place."""
    obs = p.objects(parent=False, show=True)[1]
    for o in obs:
        if m is not None: o.matrix_world = m @ o.matrix_world
    return obs


# ---------------------------------------------------------------- shapes that hands and heads are made of

def dome(p, mid, radii, cut, kind, col, lining=None, m=None, keep=1, seg=36):
    """An egg cut flat at height `cut` (over its middle); keep: 1 the upper part, -1 the lower one. lining: (kind, colour) of the cut."""
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=seg // 2, radius=1)
    bmesh.ops.transform(bm, verts=bm.verts, matrix=Matrix.Diagonal((radii[0], radii[2], radii[1], 1)))
    got = bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, cut), plane_no=(0, 0, keep), clear_inner=True)
    rim = [q.co.copy() for q in got['geom_cut'] if isinstance(q, bmesh.types.BMVert)]
    m = (m or Matrix.Identity(4)) @ Matrix.Translation(G(*mid))
    p.add(bm, kind, col, m)
    if lining:
        rim.sort(key=lambda v: math.atan2(v.y, v.x)); n = len(rim)
        p.mesh([m @ v for v in rim], [tuple(range(n))[::-1 if keep > 0 else 1]], lining[0], lining[1], smooth=0)


def tree_of(p, part=None):
    v, f = [], []
    for (a, _), b in p.bins.items():
        if part in (None, a): n = len(v); v += [Vector(q) for q in b['v']]; f += [[i + n for i in q] for q in b['f']]
    from mathutils.bvhtree import BVHTree
    return BVHTree.FromPolygons(v, f)


def onto(tree, mid, way, out=0.0):
    """Where a look from outside at `mid`, from the side `way`, hits: a matrix whose y (the game's) stands on the surface."""
    mid, way = G(*mid), G(*Vector(way).normalized())
    at_, n, *_ = tree.ray_cast(mid + way * 1.0, -way)
    if at_ is None: return None
    up = Vector((0, 0, 1)) if abs(n.z) < 0.9 else Vector((0, 1, 0))
    x = up.cross(n).normalized(); y = n.cross(x)
    return Matrix.Translation(at_ + n * out) @ Matrix((x, y, n)).transposed().to_4x4()


# ---------------------------------------------------------------- the place

def from_game(name, parts, m=None, keep=None):
    """Parts of one of the game's own models, with a material for each kind of surface. keep(middle): which faces to leave in."""
    was = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(MODELS, name + '.fbx')); bpy.context.view_layer.update()
    kinds = {v[0]: k for k, v in reversed(KINDS.items())}; out = []
    for o in [o for o in bpy.data.objects if o not in was]:
        if o.type != 'MESH' or o.name.split('.')[0] not in parts: continue
        me = o.data.copy(); me.transform(o.matrix_world); uv = me.uv_layers['Kind'].data
        if keep:
            bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.delete(bm, geom=[f for f in bm.faces if not keep(f.calc_center_median())], context='FACES'); bm.to_mesh(me); bm.free(); uv = me.uv_layers['Kind'].data
        me.materials.clear(); slots = {}
        for q in me.polygons:
            k = kinds.get(round(uv[q.loop_start].uv.x), 'Plain')
            if k not in slots: slots[k] = len(slots); me.materials.append(base.material(k))
            q.material_index = slots[k]
        n = bpy.data.objects.new(o.name + '!', me); bpy.context.scene.collection.objects.link(n); out.append(n)
        if m is not None: n.matrix_world = m
    for o in [o for o in bpy.data.objects if o not in was and o not in out]: bpy.data.objects.remove(o)
    return out


def car(shut=(1, 2, 3), skip=()):
    """The driver's car with its near window down. Glass is left out."""
    p = Piece('Wagon')
    wagon.shell(p); wagon.dashboard(p); wagon.console(p); wagon.seat(p, -0.38); wagon.seat(p, 0.38); wagon.backseat(p); wagon.doors(p); wagon.lids(p); wagon.loose(p)
    obs = [o for o in shown(p) if o.name.split('.')[0] not in ('Glass', *skip)]
    w = wagon.tyre()
    for s in (-1, 1):
        for z in (wagon.FRONT, wagon.BACK): obs += shown(w, M(s * 0.80, 0.33, z, 0, 0 if s < 0 else 180, 0))
    return obs


def lamp(kind, where, power, color, to=None, size=0.03, spread=None, group=None):
    l = bpy.data.lights.new('light', kind); l.energy, l.color = power, lin(color)[:3]
    if kind == 'SUN': l.angle = size
    elif kind == 'AREA': l.size = size
    else: l.shadow_soft_size = size
    if spread: l.spot_size, l.spot_blend = math.radians(spread), 0.35
    o = bpy.data.objects.new('light', l); o.location = G(*where)
    if to is not None: o.rotation_euler = (G(*to) - G(*where)).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.collection.objects.link(o)
    if group: o['group'] = group
    return o


def camera(at_, to, high, roll=0.0):
    """high: degrees from top to bottom."""
    c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); bpy.context.scene.collection.objects.link(c)
    c.location = G(*at_); c.rotation_euler = (G(*to) - G(*at_)).to_track_quat('-Z', 'Y').to_euler(); c.data.sensor_fit = 'VERTICAL'; c.data.angle = math.radians(high); c.data.clip_start, c.data.clip_end = 0.02, 500
    if roll: c.rotation_euler = (c.rotation_euler.to_matrix() @ Matrix.Rotation(math.radians(roll), 3, 'Z')).to_euler()
    bpy.context.scene.camera = c
    return c


def sky(ramp, stars=0.0, density=60.0):
    """ramp: (height from -1 to 1, colour). stars: how bright."""
    sc = bpy.context.scene; w = sc.world = bpy.data.worlds.new('sky'); w.use_nodes = True
    t = w.node_tree; l = t.links; t.nodes.clear(); N = t.nodes.new
    way, sep, mr, rp, b, o = N('ShaderNodeTexCoord'), N('ShaderNodeSeparateXYZ'), N('ShaderNodeMapRange'), N('ShaderNodeValToRGB'), N('ShaderNodeBackground'), N('ShaderNodeOutputWorld')
    mr.inputs['From Min'].default_value = -1
    e = rp.color_ramp.elements
    e[0].position, e[0].color = (ramp[0][0] + 1) / 2, lin(ramp[0][1]); e[1].position, e[1].color = (ramp[-1][0] + 1) / 2, lin(ramp[-1][1])
    for h, c in ramp[1:-1]: x = e.new((h + 1) / 2); x.color = lin(c)
    l.new(way.outputs['Generated'], sep.inputs[0]); l.new(sep.outputs['Z'], mr.inputs[0]); l.new(mr.outputs[0], rp.inputs[0]); out = rp.outputs[0]
    if stars:
        v, d, s, a = N('ShaderNodeTexVoronoi'), N('ShaderNodeMapRange'), N('ShaderNodeVectorMath'), N('ShaderNodeVectorMath'); v.inputs['Scale'].default_value = density; s.operation, a.operation = 'SCALE', 'ADD'
        for k, x in (('From Min', 0.04), ('From Max', 0.10), ('To Min', stars), ('To Max', 0.0)): d.inputs[k].default_value = x
        s.inputs[0].default_value = (1, 0.97, 0.9); l.new(way.outputs['Generated'], v.inputs['Vector']); l.new(v.outputs['Distance'], d.inputs[0]); l.new(d.outputs[0], s.inputs['Scale']); l.new(out, a.inputs[0]); l.new(s.outputs[0], a.inputs[1]); out = a.outputs[0]
    l.new(out, b.inputs[0]); l.new(b.outputs[0], o.inputs[0])
    return b


def render(path, size=(1600, 900), samples=64, look='AgX - Medium High Contrast', exposure=0.0, view='AgX', bounces=5):
    sc = bpy.context.scene; r = sc.render; r.engine = 'CYCLES'; cy = sc.cycles
    cy.device, cy.samples, cy.use_denoising, cy.max_bounces, cy.use_adaptive_sampling = 'CPU', max(4, int(samples)), True, bounces, True
    r.resolution_x, r.resolution_y, r.resolution_percentage = int(size[0] * Q) // 2 * 2, int(size[1] * Q) // 2 * 2, 100
    sc.view_settings.view_transform = view; sc.view_settings.look = look if view == 'AgX' else 'None'; sc.view_settings.exposure = exposure
    r.filepath = path; r.image_settings.file_format = 'PNG'; r.use_persistent_data = True
    bpy.ops.render.render(write_still=True)


# ---------------------------------------------------------------- what people are made of, whatever they are made of

def stitches(p, pts, col, r=0.0022, long=0.011, gap=0.009, kind='Thread', out=None):
    """Thread along a line of spots (Blender's axes)."""
    pts = [Vector(q) for q in pts]; left, pen = long, True; at_ = pts[0]; run = [at_]
    for b in pts[1:]:
        while (b - at_).length > left:
            at_ = at_ + (b - at_).normalized() * left; run.append(at_)
            if pen and len(run) > 1: p.tube(run, r, kind, col, seg=6)
            pen = not pen; left = long if pen else gap; run = [at_]
        left -= (b - at_).length; at_ = b; run.append(at_)


def seam(p, col, part=None, plane=((0, 0, 0), (0, 1, 0)), out=0.0012, **k):
    """Stitches all round something, where a plane (the game's axes: a spot, a way) cuts through it."""
    bm = bmesh.new(); one = {}
    for (a, mat), b in p.bins.items():
        if part not in (None, a) or mat == 'Thread': continue
        vs = [one.setdefault(tuple(round(c, 5) for c in q), None) or one.__setitem__(tuple(round(c, 5) for c in q), bm.verts.new(q)) or one[tuple(round(c, 5) for c in q)] for q in b['v']]
        for f in b['f']:
            try: bm.faces.new([vs[i] for i in f])
            except ValueError: pass
    bm.normal_update()
    got = bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=G(*plane[0]), plane_no=G(*plane[1]))['geom_cut']
    near = {}
    for e in got:
        if isinstance(e, bmesh.types.BMEdge):
            for a, b in (tuple(e.verts), tuple(e.verts)[::-1]): near.setdefault(a, []).append(b)
    bm.normal_update(); seen = set()
    for v in near:
        if v in seen: continue
        line = [v]; seen.add(v)
        while True:
            nxt = next((q for q in near[line[-1]] if q not in seen), None)
            if nxt is None: break
            line.append(nxt); seen.add(nxt)
        if len(line) > 12: stitches(p, [q.co + q.normal * out for q in line + line[:1]], col, **k)


def flower(p, m, r, col, mid, kind='Cloth', thick=0.004):
    for i in range(5):
        a = math.tau * i / 5; p.ball((r * 0.62 * math.cos(a), r * 0.62 * math.sin(a), 0), (r * 0.46, r * 0.46, thick), kind, col, seg=12, m=m)
    p.ball((0, 0, thick * 0.5), (r * 0.30, r * 0.30, thick), kind, mid, seg=10, m=m)


# ---------------------------------------------------------------- the two pictures

# What the driver sees: the officer at the window, a hand that has nothing to hide, and one that does.
DRIVER = dict(at_=(-0.33, 1.27, -0.06), to=(-0.62, 1.055, 0.62), high=66)
# And what the officer sees, over the edge of the window.
OFFICER = dict(at_=(-1.40, 1.50, 0.50), to=(-0.30, 1.03, 0.06), high=62)
SCRAPS = [((0.36, 0.835, 0.10), (0, 24, 8)), ((-0.10, 1.165, 0.97), (0, -20, 0)), ((0.30, 0.625, 0.385), (0, 50, 0)), ((0.20, 0.64, -0.60), (4, 12, 0)), ((0.62, 1.165, 0.95), (0, 30, 0))]


def group(name, fn):
    """Everything fn puts in the picture, as a list."""
    was = set(bpy.data.objects); fn(); return [o for o in bpy.data.objects if o not in was]


def show_only(on, off):
    for o in off: o.hide_render = True
    for o in on: o.hide_render = False


def play(L):
    """Both pictures of one look. L has: driver() and officer(), each {'Torso', 'Head', maybe 'Hat'}; mitt(who, pose); light(); package(); size of a head."""
    pack = L.package()
    def held(pose_hand, m, at_=(-0.03, -0.062, 0.115), turn=(0, 90, 90), size=1.0):
        shown(pose_hand, m); shown(pack, m @ M(*at_, *turn, size=size))
    def goods():
        for at_, t in SCRAPS: shown(pack, M(*at_, *t))
    always = group('car', lambda: (car(skip=L.SKIP), goods(), L.light()))
    def driver_sees():
        o = L.officer(); face = Vector((0.80, -0.02, -0.66))
        shown(o['Torso'], frame((-1.30, 0.66, 0.78), (0.80, 0, -0.60), (0.16, 1, -0.10)))
        for k in ('Head', 'Hat'):
            if k in o: shown(o[k], frame((-1.17, 1.315, 0.70), face, (0.10, 1, 0.02), size=L.HEAD))
        shown(L.mitt('officer', 'Grip'), frame((-0.985, 1.115, 0.40), (0.9, -0.25, -0.1), (0.25, 1, 0)))
        way = Vector((0.55, -0.16, -0.62)); m = frame((-0.985, 1.17, 1.005), (0.75, 0.35, 0.3), (-0.4, 0.2, 0.9), flip=True)
        shown(L.mitt('officer', 'Fist'), frame((-1.06, 1.12, 0.985), (0.62, 0.42, 0.10), (-0.6, 0.55, 0.62), flip=True))
        shown(props.torch(), frame((-0.985, 1.160, 0.955), way, size=1.25)); L.beam((-0.985, 1.160, 0.955), way, 'driver')
        shown(L.mitt('driver', 'Fist'), frame((-0.605, 1.030, 0.455), (0.42, 0.80, 0.42), (-0.60, 0.15, -0.78), flip=True))
        held(L.mitt('driver', 'Grip'), frame((-0.155, 0.955, 0.285), (-0.22, 0.50, 0.85), (0.85, 0.45, -0.28)))
    def officer_sees():
        d = L.driver()
        shown(d['Torso'], frame((-0.38, 0.56, -0.03), (-0.45, 0, 0.9), (0.06, 1, 0)))
        shown(d['Head'], frame((-0.40, 1.255, 0.00), (-0.90, 0.10, 0.42), (0.10, 1, 0.06), size=L.HEAD))
        shown(L.mitt('driver', 'Wave'), frame((-0.56, 1.030, 0.40), (-0.16, 1, 0.16), (0.88, 0.10, -0.42), flip=True))
        held(L.mitt('driver', 'Grip'), frame((-0.04, 1.115, 0.245), (0.02, 1, 0.16), (0.72, 0.10, -0.62)))
        a, f = Vector(OFFICER['at_']), (Vector(OFFICER['to']) - Vector(OFFICER['at_'])).normalized(); r = Vector((0, 1, 0)).cross(f).normalized(); u = f.cross(r)
        on = lambda x, y, z: a + r * x + u * y + f * z
        q = on(-0.285, -0.135, 0.46); way = (Vector((-0.42, 1.20, 0.04)) - q).normalized()
        shown(L.mitt('officer', 'Fist'), frame(q - way.normalized() * 0.0 - r * 0.075 - u * 0.045, r * 0.75 + u * 0.35 + f * 0.35, u * 0.8 - r * 0.45 - f * 0.1, flip=True))
        shown(props.torch(), frame(q, way, u, size=1.1)); L.beam(q, way, 'officer')
        shown(L.mitt('officer', 'Point'), frame(on(0.27, -0.235, 0.44), f * 0.9 - r * 0.42 + u * 0.30, u * 0.9 + r * 0.45))
    one, two = group('driver', driver_sees), group('officer', officer_sees)
    return always, one, two


def pictures(L, name, samples=64, **k):
    os.makedirs(OUT, exist_ok=True)
    always, one, two = play(L)
    for which, on, off, view in (('driver', one, two, DRIVER), ('officer', two, one, OFFICER)):
        if any(a in ('driver', 'officer') for a in sys.argv) and which not in sys.argv: continue
        show_only(on, off); camera(**view); L.draw(os.path.join(OUT, f'{name}-{which}.png'), samples * min(1, Q * 1.2))


# ---------------------------------------------------------------- a clip: how little it takes to move them

FPS, LONG = 12, 44


def ease(t, a, b):
    """0 before a, 1 after b; past it a little on the way, as cartoons do."""
    k = min(1.0, max(0.0, (t - a) / (b - a))); return 1 + 2.2 * (k - 1) ** 3 + 1.2 * (k - 1) ** 2 if k > 0 else 0.0


def smooth(t, a, b):
    k = min(1.0, max(0.0, (t - a) / (b - a))); return k * k * (3 - 2 * k)


def mixed(a, b, k):
    """Between two frames given as (spot, fingers, back)."""
    return tuple(Vector(p) * (1 - k) + Vector(q) * k for p, q in zip(a, b))


def clip(L, name, samples=20):
    """The officer looks away for a second, and a package goes into the horn. Every hand is one thing that is put somewhere: no arms, no elbows."""
    always = group('car', lambda: (car(skip=L.SKIP), [shown(L.package(), M(*a, *t)) for a, t in SCRAPS], L.light())); o = L.officer()
    body = shown(o['Torso'], frame((-1.30, 0.66, 0.78), (0.80, 0, -0.60), (0.16, 1, -0.10)))
    heads = [q for k in ('Head', 'Hat') if k in o for q in shown(o[k])]
    ledge = shown(L.mitt('officer', 'Grip'))[0]; torch_hand = shown(L.mitt('officer', 'Fist'))[0]; torch = shown(props.torch())[0]; spot0, way0 = Vector((-0.985, 1.160, 0.955)), Vector((0.55, -0.16, -0.62)); light = L.beam(spot0, way0, 'driver'); bpy.context.view_layer.update(); beam0 = light.matrix_world.copy(); torch0 = frame(spot0, way0, size=1.25)
    left, right = ({k: shown(L.mitt('driver', k))[0] for k in ('Fist', 'Grip', 'Wave', 'Point')} for _ in range(2)); pack = shown(L.package())[0]
    lid = next(q for q in always if q.name.split('.')[0] == 'Lid1'); lid0 = lid.matrix_world.copy()
    rim = ((-0.605, 1.030, 0.455), (0.42, 0.80, 0.42), (-0.60, 0.15, -0.78)); low = ((-0.155, 0.955, 0.285), (-0.22, 0.50, 0.85), (0.85, 0.45, -0.28)); horn = ((-0.275, 1.040, 0.345), (-0.50, 0.12, 0.86), (0.80, 0.50, -0.30)); pat = ((-0.30, 1.05, 0.36), (-0.35, 0.10, 0.90), (0.25, 0.92, 0.05))
    up_l, up_r = ((-0.56, 1.13, 0.40), (-0.22, 1, 0.12), (0.10, 0.12, -1)), ((-0.17, 1.12, 0.40), (0.22, 1, 0.12), (-0.10, 0.12, -1))
    os.makedirs(os.path.join(WORK, name), exist_ok=True); camera(**{**DRIVER, 'to': (-0.55, 1.055, 0.62)})
    def one(hands, which, at_, flip, size=1.0):
        for k, q in hands.items(): q.hide_render = k != which
        hands[which].matrix_world = frame(*at_, flip=flip, size=size)
    mine = [int(a[1:]) for a in sys.argv if a[:1] == '%'] or [0]; of = next((int(a[1:]) for a in sys.argv if a[:1] == '/'), 1)
    for i in range(LONG):
        to = os.path.join(WORK, name, f'{i:03}-driver.png')
        if i % of not in mine or os.path.exists(to): continue
        t = i / FPS; away = smooth(t, 0.35, 0.70) - smooth(t, 2.05, 2.30); hi = ease(t, 2.10, 2.42); wag = math.sin((t - 2.3) * 11) * 0.10 * smooth(t, 2.4, 2.6)
        look = E(yaw=-120 * away); face = C.inverted().to_3x3() @ (look.to_3x3() @ G(0.80, -0.02, -0.66)); bob = Vector((0, 0.008 * math.sin(t * 5), 0))
        for q in heads: q.matrix_world = frame(Vector((-1.17, 1.315, 0.70)) + bob, face, (0.10, 1, 0.02), size=L.HEAD)
        ledge.matrix_world = frame(Vector((-0.985, 1.115, 0.40)), (0.9, -0.25 + 0.10 * max(0, math.sin(t * 9)) * (1 - away), -0.1), (0.25, 1, 0))
        turn = Matrix.Translation(G(*spot0)) @ E(yaw=-75 * away, pitch=-10 * away) @ Matrix.Translation(-G(*spot0))
        torch_hand.matrix_world = turn @ frame((-1.06, 1.12, 0.985), (0.62, 0.42, 0.10), (-0.6, 0.55, 0.62), flip=True); torch.matrix_world = turn @ torch0; light.matrix_world = turn @ beam0
        # the driver: one hand holds on until it's time to look innocent, the other goes up, in, and back with a pat
        go, back, tap = ease(t, 0.80, 1.12), smooth(t, 1.42, 1.60), max(0, math.sin((t - 1.62) * 16)) * (1.62 < t < 2.02)
        h = mixed(low, horn, go); h = mixed(h, pat, back); h = (h[0] + Vector((0, 0.07 * math.sin(math.pi * min(1, max(0, go))) * (go < 1) + 0.035 * tap, 0)), h[1], h[2])
        in_ = smooth(t, 1.12, 1.40)
        if hi > 0:
            a, b = mixed(rim, up_l, hi), mixed(pat, up_r, hi)
            one(left, 'Wave', (a[0], a[1] + Vector((wag * 2.4, 0, 0)), a[2]), True); one(right, 'Wave', (b[0], b[1] - Vector((wag * 2.4, 0, 0)), b[2]), False)
        else: one(left, 'Fist', rim, True); one(right, 'Grip' if back < 0.5 else 'Fist', h, False)
        pack.hide_render = in_ >= 0.98; m = frame(*mixed(low, horn, go)) @ Matrix.Translation(G(0, 0, 0.05 * in_)); pack.matrix_world = m @ M(-0.03, -0.062, 0.115, 0, 90, 90, size=max(0.02, 1 - in_))
        if hi <= 0 and go < 1: pack.location += G(0, 0.07 * math.sin(math.pi * max(0, go)), 0)
        open_ = ease(t, 0.72, 0.95) - ease(t, 1.60, 1.70); lid.matrix_world = lid0 @ E(pitch=-95 * open_)
        L.draw(to, samples)
