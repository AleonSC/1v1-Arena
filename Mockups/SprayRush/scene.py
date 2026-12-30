"""Puts the rooftops, the rival and your own hand into Blender. What they are made of comes from a look (see looks.py)."""
import bpy, bmesh, math, os, random
import numpy as np
from mathutils import Matrix, Vector as V
from PIL import Image
from city import *

W = os.environ.get('OUT', 'work')
T = int(os.environ.get('TILE', '256'))  # pixels across one side of a block
SEED = 9


def new():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.device = 'CPU'; s.render.threads_mode = 'FIXED'; s.render.threads = int(os.environ.get('THREADS', '4'))
    return s


def link(o): bpy.context.scene.collection.objects.link(o); return o


# ---------------------------------------------------------------- the city
def faces(city, pieces=False):
    """What each face that can be seen needs to know to draw itself."""
    out = {}
    for x, y, z, f in city.surface():
        n, r, u = FACES[f]; who = int(city.owner[x, y, z]); mask = 0
        for i, s in enumerate((tuple(-q for q in r), r, tuple(-q for q in u), u)):
            a = (x + s[0], y + s[1], z + s[2]); c = tuple(p + q for p, q in zip(a, n))
            same = (city.solid(*c) and city.owner[c] == who) if city.solid(*c) else (not city.solid(*a) or city.owner[a] == who)
            mask |= int(same) << i
        rim = sum(int(not city.solid(x + s[0], y + s[1], z + s[2])) << i for i, s in enumerate((tuple(-q for q in r), r, tuple(-q for q in u), u)))
        a = (x, y, z + 1); over = -1
        if f not in (2, 3) and city.solid(*a) and not city.solid(a[0] + n[0], a[1] + n[1], a[2]): over = int(city.owner[a])
        out[x, y, z, f] = dict(at=(x, y, z), f=f, block=int(city.b[x, y, z]), kind='top' if f == 2 else 'under' if f == 3 else 'side', who=who, mask=mask, rim=rim, over=over if over != who else -1, var=(x * 7919 + y * 104729 + z * 1299709 + f * 15485863 >> 4) % 4, halo=(-1,) * 4, house=int(city.house[x, y, z]), piece=None)
    for (x, y, z, f), me in out.items():  # whose paint lies right beside this one: left, right, down, up
        r, u = FACES[f][1:]; near = [out.get((x + s * d[0], y + s * d[1], z + s * d[2], f)) for d, s in ((r, -1), (r, 1), (u, -1), (u, 1))]
        me['halo'] = tuple(q['who'] if q and q['who'] != me['who'] else -1 for q in near)
    if pieces: join(out)
    return out


def join(out):
    """Walls that belong to one player get tags several blocks wide."""
    rnd = random.Random(3); done = set()
    for key in sorted(out):
        x, y, z, f = key; me = out[key]
        if me['who'] < 0 or me['kind'] != 'side' or key in done: continue
        r = FACES[f][1]
        for w, h in rnd.choice((((4, 2), (3, 2), (2, 2), (3, 1), (2, 1)), ((3, 3), (3, 2), (2, 2), (2, 1)), ((2, 2), (3, 1), (2, 1)))):
            cells = [(x + r[0] * i, y + r[1] * i, z + j, f) for j in range(h) for i in range(w)]
            if all(c in out and c not in done and out[c]['who'] == me['who'] for c in cells):
                n = rnd.randrange(6)
                for k, c in enumerate(cells): out[c]['piece'] = (w, h, n, k % w, k // w); done.add(c)
                break


def seen(eye, k):
    """Could this face be in the picture? The others needn't be drawn."""
    if eye is None: return True
    x, y, z, f = k; c = V((x + .5, y + .5, z + .5)) + V(FACES[f][0]) * .5; d = c - eye.translation
    if d.dot(V(FACES[f][0])) >= 0: return False
    q = eye.to_3x3().transposed() @ d; return q.y > -.9 and abs(q.x) < max(q.y, 0) * 1.52 + 1.3 and abs(q.z) < max(q.y, 0) * .86 + 1.3


def atlas(fs, look, name):
    """All the different faces, each drawn once. Two pictures: colour, and what a look keeps in the other one."""
    keys, where = {}, {}
    for k, f in fs.items():
        q = look.key(f) if seen(look.eye, k) else ('unseen', f['who']); where[k] = keys.setdefault(q, len(keys))
    n = math.ceil(math.sqrt(len(keys))); a, b = (np.zeros((n * T, n * T, 3), np.uint8) for _ in range(2))
    for q, i in keys.items():
        c, e = look.tile(q) if q[0] != 'unseen' else (np.full((T, T, 3), 190, np.uint8) if q[1] < 0 else np.ones((T, T, 3), np.uint8) * np.array([int(look.paint[q[1]][i:i + 2], 16) for i in (1, 3, 5)], np.uint8), np.zeros((T, T, 3), np.uint8)); s = np.s_[i // n * T:i // n * T + T, i % n * T:i % n * T + T]; a[s], b[s] = c, e
    ims = []
    for tag, d in (('a', a), ('b', b)):
        p = os.path.abspath(f'{W}/{name}_{tag}.png'); Image.fromarray(d).save(p, compress_level=1); im = bpy.data.images.load(p); im.colorspace_settings.name = 'sRGB' if tag == 'a' else 'Non-Color'; ims.append(im)
    print(name, 'tiles', len(keys), flush=True)
    return where, n, ims


def build(fs, look, name, bevel=0.0, inset=0.0):
    where, n, ims = atlas(fs, look, name); vs, ps, uv, ids = [], [], [], []
    def spot(k, a, b): i = where[k]; e = .6 / T; a, b = min(max(a, e), 1 - e), min(max(b, e), 1 - e); return ((i % n + a) / n, 1 - (i // n + 1 - b) / n)
    h, g = .5 - inset, .5 - inset - bevel
    for k, f in fs.items():
        x, y, z, d = k; nn, r, u = (V(q) for q in FACES[d]); c = V((x + .5, y + .5, z + .5)); m = len(vs)
        for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1)): vs.append(c + nn * h + r * a * g + u * b * g); uv.append(spot(k, .5 + a * g, .5 + b * g))
        ps.append((m, m + 1, m + 2, m + 3)); ids.append(look.ident(f))
        if bevel:  # a sloping edge all round: a quarter turn in two steps
            for (a0, b0), (a1, b1), out in (((-1, -1), (1, -1), -u), ((1, -1), (1, 1), r), ((1, 1), (-1, 1), u), ((-1, 1), (-1, -1), -r)):
                m = len(vs); s = .7071
                p0, p1 = c + nn * h + r * a0 * g + u * b0 * g, c + nn * h + r * a1 * g + u * b1 * g; o = out * bevel * s - nn * bevel * (1 - s)
                e0, e1 = (r * a0 + u * b0) - out, (r * a1 + u * b1) - out
                for p in (p0, p1, p1 + o + e1 * bevel * .42, p0 + o + e0 * bevel * .42): vs.append(p)
                q0, q1 = spot(k, .5 + a0 * g, .5 + b0 * g), spot(k, .5 + a1 * g, .5 + b1 * g); uv.extend((q0, q1, q1, q0)); ps.append((m, m + 3, m + 2, m + 1)); ids.append(look.ident(f))
    if bevel: core(fs, .5 - inset - bevel * .55)
    me = bpy.data.meshes.new(name); me.from_pydata(vs, [], ps); l = me.uv_layers.new(name='UVMap'); flat = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', flat); l.data.foreach_set('uv', np.asarray(uv, np.float32)[flat].ravel())
    at = me.attributes.new('ident', 'FLOAT', 'FACE'); at.data.foreach_set('value', np.asarray(ids, np.float32)); me.materials.append(look.surface(ims)); return link(bpy.data.objects.new(name, me))


def core(fs, h):
    """Something dark inside every block, so that no sky shows through where the corners meet."""
    cells = sorted({k[:3] for k in fs}); q = np.array([(x, y, z) for x in (-h, h) for y in (-h, h) for z in (-h, h)], np.float32); f = ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3))
    me = bpy.data.meshes.new('core'); me.from_pydata([tuple(p) for c in cells for p in q + np.array(c, np.float32) + .5], [], [tuple(i * 8 + v for v in p) for i in range(len(cells)) for p in f]); me.materials.append(simple('core', (.12, .10, .10), 1, 0, 0)); link(bpy.data.objects.new('core', me))


# ---------------------------------------------------------------- shapes
COUNT = [500]


def shape(bm, mat, m, smooth=True, ident=None):
    me = bpy.data.meshes.new('part'); bm.to_mesh(me); bm.free(); me.transform(m)
    if smooth: me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))
    if ident is None: COUNT[0] += 1; ident = COUNT[0]
    me.attributes.new('ident', 'FLOAT', 'FACE').data.foreach_set('value', [float(ident)] * len(me.polygons))
    me.materials.append(mat); o = link(bpy.data.objects.new('part', me)); return o


def cube(size, mat, m=Matrix(), r=.02, seg=2, ident=None):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bm.transform(Matrix.Diagonal((*size, 1)))
    if r: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(r, min(size) * .49), segments=seg, affect='EDGES', profile=.5)
    return shape(bm, mat, m, False, ident)


def ball(size, mat, m=Matrix(), n=24, ident=None):
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=n, v_segments=n // 2, radius=1); bm.transform(Matrix.Diagonal((*(size if hasattr(size, '__len__') else (size,) * 3), 1))); return shape(bm, mat, m, True, ident)


def lathe(profile, mat, m=Matrix(), n=40, ident=None, smooth=True):
    """profile: (radius, height) from the bottom up."""
    bm = bmesh.new(); rings = [[bm.verts.new((max(r, 1e-5) * math.cos(2 * math.pi * i / n), max(r, 1e-5) * math.sin(2 * math.pi * i / n), z)) for i in range(n)] for r, z in profile]
    for a, b in zip(rings, rings[1:]):
        for i in range(n): bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    bm.faces.new(rings[0][::-1]); bm.faces.new(rings[-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); o = shape(bm, mat, m, smooth, ident)
    if smooth: o.data.set_sharp_from_angle(angle=math.radians(40))
    return o


def way(a, b, up=(0, 0, 1)):
    """A frame at a whose z points at b."""
    z = (V(b) - V(a)).normalized(); up = V(up); up = up if abs(z.dot(up.normalized())) < .98 else V((0, 1, .1)); x = up.cross(z).normalized(); y = z.cross(x); return Matrix.Translation(V(a)) @ Matrix((x, y, z)).transposed().to_4x4()


def limb(a, b, ra, rb, mat, m=Matrix(), ident=None, n=20):
    d = (V(b) - V(a)).length; e = [(math.cos(t), math.sin(t)) for t in (np.linspace(0, math.pi / 2, 6))]
    return lathe([(ra * s, -ra * c) for c, s in e] + [(rb * c, d + rb * s) for c, s in e], mat, m @ way(a, b), n, ident)


def melt(objs, mat, voxel, smooth=6, ident=None):
    """Several shapes grown together into one."""
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    o = bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.join(); o.data.materials.clear(); o.data.materials.append(mat)
    q = o.modifiers.new('r', 'REMESH'); q.mode = 'VOXEL'; q.voxel_size = voxel; q.use_smooth_shade = True
    q = o.modifiers.new('s', 'SMOOTH'); q.factor, q.iterations = .5, smooth
    bpy.ops.object.modifier_apply(modifier='r'); bpy.ops.object.modifier_apply(modifier='s'); me = o.data
    if ident is None: COUNT[0] += 1; ident = COUNT[0]
    old = me.attributes.get('ident')
    if old: me.attributes.remove(old)
    me.attributes.new('ident', 'FLOAT', 'FACE').data.foreach_set('value', [float(ident)] * len(me.polygons)); me.polygons.foreach_set('use_smooth', [True] * len(me.polygons)); return o


# ---------------------------------------------------------------- your own hand
def spraycan(look, who, m, scale=1.0):
    k = look.kit(who); m = m @ Matrix.Scale(scale, 4); r = .033
    lathe([(r * .93, 0), (r, .004), (r, .008), (r * .985, .010), (r * .985, .150), (r, .152), (r, .156), (r * .9, .162), (r * .62, .172), (r * .55, .175)], k['can'], m)
    lathe([(r * .987 + .0006, .035), (r * .987 + .0006, .125)], k['label'], m)
    lathe([(r * .33, .175), (r * .33, .187), (r * .30, .191), (r * .1, .1915)], k['cap'], m)
    ball(.0032, k['dark'], m @ Matrix.Translation((0, r * .32, .184)), 10)


def hand(look, who, eye, at=(.155, .40, -.185), tilt=(-10, 6, -14), scale=1.0):
    """A right hand round a can, seen by whose it is. eye: x right, y ahead, z up. Returns the nozzle's place."""
    k = look.kit(who); m = eye @ Matrix.Translation(V(at)) @ Matrix.Rotation(math.radians(tilt[2]), 4, 'Z') @ Matrix.Rotation(math.radians(tilt[0]), 4, 'X') @ Matrix.Rotation(math.radians(tilt[1]), 4, 'Y') @ Matrix.Scale(scale, 4)
    spraycan(look, who, m); r = .033; round_ = lambda a, q, z: V((q * math.cos(math.radians(a)), q * math.sin(math.radians(a)), z))
    def finger(pts, ra, rb):
        rs = np.linspace(ra, rb, len(pts)); return [limb(a, b, x, y, k['skin'], m, 0, 14) for a, b, x, y in zip(pts, pts[1:], rs, rs[1:])]
    parts = []
    for i, z in enumerate((.112, .091, .071)):  # three fingers round the far side
        q = r + .0088 - i * .0004; parts.append(finger([round_(a, q + (.006 if a < 0 else 0), z + (.004 if a < 0 else 0)) for a in (-28, 8, 50, 95, 140, 178 - i * 7)], .0106 - i * .0005, .0080 - i * .0004))
    parts.append(finger([round_(-46, r + .016, .092), round_(-72, r + .0125, .108), round_(-108, r + .0095, .121), round_(-142, r + .0085, .131)], .0125, .0092))  # thumb on the near side
    parts.append(finger([round_(-22, r + .013, .130), V((.036, -.006, .172)), V((.024, -.001, .197)), V((.002, .004, .1985))], .0108, .0082))  # one on the button
    palm = [limb(round_(-30, r + .013, .125), round_(-30, r + .014, .070), .0135, .0135, k['skin'], m, 0), limb(round_(-52, r + .020, .108), round_(-48, r + .020, .068), .0140, .0145, k['skin'], m, 0)]
    wrist = V((.058, -.052, .052)); back = V((.125, -.215, -.075)); fore = [limb(round_(-46, r + .020, .080), wrist, .0195, .0205, k['skin'], m, 0)]
    if look.hands == 'soft':
        melt(palm + fore + [q for p in parts for q in p], k['skin'], .0022, 5)
    else:
        for o in palm + fore: bpy.data.objects.remove(o)
        for p in parts:
            for q in p: bpy.data.objects.remove(q)
        look.boxhand(k, m, round_, r)
    w = V((.066, -.070, .043)); lathe([(.026, -.004), (.030, 0), (.031, .012), (.0335, .018), (.044, .20), (.046, .22)], k['sleeve'], m @ way(w, back), 28)
    lathe([(.0315, -.006), (.0335, -.004), (.0335, .013), (.0315, .015)], k['trim'], m @ way(w, back), 28)
    return m @ V((0, r * .34, .184))


# ---------------------------------------------------------------- the rival
def rival(look, who, at, yaw, pose):
    """pose: which way each bone goes (x right, y ahead, z up), left then right."""
    k = look.kit(who); m = Matrix.Translation(V(at)) @ Matrix.Rotation(math.radians(-yaw), 4, 'Z'); lean = pose.get('lean', 8); hips = V((0, 0, pose.get('hip', .84)))
    up = m @ Matrix.Translation(hips) @ Matrix.Rotation(math.radians(-lean), 4, 'X') @ Matrix.Rotation(math.radians(pose.get('roll', 0)), 4, 'Y'); L = lambda *q: Matrix.Translation(V(q))
    look.torso(k, up, L); look.head(k, up @ L(0, .01, .58) @ Matrix.Rotation(math.radians(pose.get('turn', 0)), 4, 'Z') @ Matrix.Rotation(math.radians(lean * .8), 4, 'X'), L)
    for s, (a, b) in zip((-1, 1), pose['arms']):
        q = V((.235 * s, 0, .47)); e = q + V(a).normalized() * .25; w = e + V(b).normalized() * .24; look.arm(k, up, q, e, w, s)
        if s > 0:
            c = up @ way(w + V(b).normalized() * .05, w + V(b).normalized() * .05 + V(pose.get('can', (0, .2, 1))), (0, -1, 0)); spraycan(look, who, c @ L(0, 0, -.10), 1.5)
    for s, (a, b) in zip((-1, 1), pose['legs']):
        q = hips + V((.115 * s, 0, 0)); e = q + V(a).normalized() * .39; w = e + V(b).normalized() * .38; look.leg(k, m, q, e, w, s)


STAND = dict(lean=6, turn=0, arms=[((-.5, .1, -1), (-.1, .7, -.5)), ((.35, .5, -.6), (0, 1, .25))], legs=[((-.14, .35, -1), (-.05, -.1, -1)), ((.16, -.25, -1), (.05, -.35, -1))], can=(0, -.25, 1), hip=.80)
LEAP = dict(lean=22, turn=0, arms=[((-.8, .4, .5), (-.4, .5, .9)), ((.5, .8, -.1), (0, 1, .35))], legs=[((-.1, 1, -.35), (0, -.35, -1)), ((.12, -.7, -.85), (.02, -1, -.35))], can=(0, -.3, 1), hip=.84)


def camera(eye, yaw, pitch, roll=0, fov=80):
    """yaw 0 looks along +y, clockwise. Returns the frame x right, y ahead, z up."""
    m = Matrix.Translation(V(eye)) @ Matrix.Rotation(math.radians(-yaw), 4, 'Z') @ Matrix.Rotation(math.radians(pitch), 4, 'X') @ Matrix.Rotation(math.radians(roll), 4, 'Y')
    c = link(bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))); c.matrix_world = m @ Matrix.Rotation(math.radians(90), 4, 'X'); c.data.sensor_fit = 'VERTICAL'; c.data.angle = math.radians(fov); c.data.clip_start, c.data.clip_end = .02, 3000; bpy.context.scene.camera = c
    return m


def ray(city, m, reach=40):
    """The block in the middle of the picture: cell, face, spot."""
    p = m.translation.copy(); d = (m.to_3x3() @ V((0, 1, 0))).normalized(); last = None
    for i in range(int(reach * 200)):
        q = p + d * i * .005; c = tuple(int(math.floor(v)) for v in q)
        if city.solid(*c):
            n = tuple(a - b for a, b in zip(last, c)); f = next((i for i, (w, _, _) in enumerate(FACES) if w == n), 2); return c, f, q
        last = c
    return None


def material(name):
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; return m, t, next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED')


def simple(name, colour, rough=.6, metal=0, spec=.4, glow=0):
    m, t, b = material(name); b.inputs['Base Color'].default_value = (*lin(colour), 1); b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal; b.inputs['Specular IOR Level'].default_value = spec
    if glow: b.inputs['Emission Color'].default_value = (*lin(colour), 1); b.inputs['Emission Strength'].default_value = glow
    return m


def lin(c):
    if isinstance(c, str): c = tuple(int(c[i:i + 2], 16) / 255 for i in (1, 3, 5))
    return tuple(v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4 for v in c)


def sun(way_, power, colour=(1, 1, 1), size=1.0):
    l = bpy.data.lights.new('sun', 'SUN'); l.energy, l.color, l.angle = power, colour, math.radians(size); o = link(bpy.data.objects.new('sun', l)); o.rotation_euler = V(way_).to_track_quat('-Z', 'Y').to_euler(); return o


def lamp(at, power, colour, size=.2):
    l = bpy.data.lights.new('lamp', 'POINT'); l.energy, l.color, l.shadow_soft_size = power, colour, size; o = link(bpy.data.objects.new('lamp', l)); o.location = V(at); return o


def sky(stops, strength=1):
    """Colours by height: (how far up, -1 to 1; colour)."""
    s = bpy.context.scene; w = s.world = bpy.data.worlds.new('w'); w.use_nodes = True; t = w.node_tree; n, l = t.nodes, t.links; bg = next(q for q in n if q.type == 'BACKGROUND'); bg.inputs[1].default_value = strength
    g, x, r = n.new('ShaderNodeTexCoord'), n.new('ShaderNodeSeparateXYZ'), n.new('ShaderNodeValToRGB'); l.new(g.outputs['Generated'], x.inputs[0]); q = n.new('ShaderNodeMath'); q.operation = 'MULTIPLY_ADD'; q.inputs[1].default_value = q.inputs[2].default_value = .5; l.new(x.outputs[2], q.inputs[0]); l.new(q.outputs[0], r.inputs[0])
    e = r.color_ramp.elements
    while len(e) > 1: e.remove(e[-1])
    for i, (h, c) in enumerate(stops):
        q = e[0] if i == 0 else e.new(h * .5 + .5); q.position = h * .5 + .5; q.color = (*lin(c), 1)
    l.new(r.outputs[0], bg.inputs[0]); return w


def shoot(path, scale, samples, view='Standard', exposure=0, look='None'):
    s = bpy.context.scene; s.render.resolution_x, s.render.resolution_y = int(1920 * scale), int(1080 * scale); s.cycles.samples = samples; s.cycles.use_denoising = True; s.cycles.use_adaptive_sampling = True; s.cycles.adaptive_threshold = .03
    s.cycles.max_bounces, s.cycles.diffuse_bounces, s.cycles.glossy_bounces = 5, 3, 3; s.cycles.sample_clamp_indirect = 6; s.cycles.caustics_reflective = s.cycles.caustics_refractive = False
    s.view_settings.view_transform = view; s.view_settings.exposure = exposure; s.view_settings.look = look; vl = s.view_layers[0]; vl.use_pass_z = True
    s.render.image_settings.media_type = 'MULTI_LAYER_IMAGE'; s.render.image_settings.file_format = 'OPEN_EXR_MULTILAYER'; s.render.image_settings.color_depth = '32'
    return read(path)


def read(path):
    import OpenEXR
    s = bpy.context.scene; f = os.path.abspath(path); s.render.filepath = f; bpy.ops.render.render(write_still=True); f = f if os.path.exists(f) else f + '.exr'; ch = {}
    for part in OpenEXR.File(f, separate_channels=True).parts:
        for k, v in part.channels.items(): ch[k] = np.asarray(v.pixels, np.float32)
    os.remove(f); return ch


def pick(ch, *e): return np.stack([next(v for k, v in ch.items() if k.endswith(q)) for q in e], -1).squeeze()
