"""Shapes and materials in Blender. Everything that is made is remembered by kind, for the looks that are cut out of paper."""
import math, os, random
import numpy as np, bpy, bmesh
from mathutils import Matrix, Vector, Euler
HERE = os.path.dirname(os.path.abspath(__file__)); WORK = os.environ.get('WORK', '/tmp/hardshoulder'); FONTS = os.path.join(HERE, 'fonts')

def lin(h):
    if not isinstance(h, str): return tuple(h)
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]; return tuple(x / 12.92 if x < .04045 else ((x + .055) / 1.055) ** 2.4 for x in c)

COLOURS = {  # colour, rough, metal, coat, how dirty
    'skin': ('#b87a55', .48, 0, .0, .25), 'pale': ('#d9b49c', .45, 0, 0, .05), 'stubble': ('#7d5743', .7, 0, 0, .1), 'shirt': ('#d8d2c4', .85, 0, 0, .55), 'jeans': ('#2c4a78', .85, 0, 0, .35), 'leather': ('#3a2418', .5, 0, .2, .3), 'steel': ('#b9bcc0', .28, 1, 0, .15), 'boot': ('#a8672f', .6, 0, .1, .3), 'rubber': ('#0c0c0d', .75, 0, 0, .2), 'gauze': ('#e4dcc8', .95, 0, 0, .35),
    'hair_dark': ('#1d120b', .5, 0, .1, 0), 'hair_white': ('#d9d6cc', .38, 0, .2, 0), 'eyewhite': ('#e8e4de', .2, 0, .6, 0), 'iris_blue': ('#1c4f8a', .1, 0, 1, 0), 'iris_ice': ('#7fa6b4', .1, 0, 1, 0), 'lips': ('#8a4a3c', .5, 0, 0, 0), 'suit': ('#15161a', .72, 0, 0, .05), 'satin': ('#0b0b0d', .32, 0, .2, 0), 'redshirt': ('#a30f16', .55, 0, .05, 0), 'glove': ('#0e0d0d', .36, 0, .35, 0), 'patent': ('#080808', .15, 0, .8, 0), 'shades': ('#030305', .05, 0, 1, 0),
    'truck': ('#8f1710', .34, .0, .75, .35), 'chrome': ('#dcdde0', .09, 1, 0, .1), 'black': ('#0d0d0f', .55, 0, .05, .2), 'plastic': ('#1a1b1e', .5, 0, .05, .25), 'dash': ('#23201e', .62, 0, .05, .3), 'vinyl': ('#4a2e22', .55, 0, .15, .35), 'trailer': ('#c9cbcc', .42, .55, 0, .5), 'trailer_rail': ('#8f9296', .35, .9, 0, .4), 'tyre': ('#101011', .85, 0, 0, .3), 'gunmetal': ('#1a1c20', .33, .85, .1, .15), 'wood': ('#6b3d1e', .45, 0, .35, .2), 'batwood': ('#b98a52', .42, 0, .35, .25),
    'concrete': ('#8f8a82', .9, 0, 0, .6), 'white': ('#d9d6cd', .6, 0, .1, .3), 'yellow': ('#e0a11a', .55, 0, .1, .3), 'orange': ('#e2561b', .55, 0, .1, .2), 'signgreen': ('#0d5a3c', .5, 0, .1, .15), 'signwhite': ('#eef0ea', .5, 0, 0, .05), 'scorch': ('#0b0908', .95, 0, 0, 0), 'red': ('#b5141a', .4, 0, .4, .1), 'paper': ('#efe9da', .8, 0, 0, .1), 'cardboard': ('#a07a4e', .85, 0, 0, .2), 'green': ('#2d6a3a', .5, 0, .2, .2), 'carblue': ('#24486b', .3, .3, .8, .2), 'carwhite': ('#cfd0cc', .32, .0, .8, .25), 'carred': ('#a01a16', .3, .1, .8, .2), 'carsilver': ('#8a8f94', .3, .6, .7, .2), 'cargold': ('#a8803c', .32, .4, .7, .2), 'taxi': ('#e0a010', .35, 0, .7, .2), 'carblack': ('#121318', .25, .2, .9, .15), 'copper': ('#c0672c', .25, 1, 0, .1)}
GLOW = {'glow_white': ('#fff1d6', 22), 'glow_red': ('#ff1a0c', 14), 'glow_amber': ('#ff8a1a', 16), 'glow_blue': ('#38b6ff', 26), 'glow_green': ('#35ff7a', 5), 'glow_fire': ('#ff7a1c', 40), 'glow_hot': ('#ffd9a0', 120), 'glow_screen': ('#0b3a4a', 1.2)}
_mats, KIND = {}, 'things'

def nodes(m): m.use_nodes = True; t = m.node_tree; return t.nodes, t.links
def node(N, L, kind, ins={}, **at):
    n = N.new(kind)
    for k, v in at.items(): setattr(n, k, v)
    for k, v in ins.items():
        if hasattr(v, 'is_output') or isinstance(v, bpy.types.NodeSocket): L.new(v, n.inputs[k])
        else: n.inputs[k].default_value = v
    return n

def mat(name):
    if name in _mats: return _mats[name]
    m = bpy.data.materials.new(name); N, L = nodes(m); p = N['Principled BSDF']; _mats[name] = m
    if name in GLOW:
        c, e = GLOW[name]; p.inputs['Base Color'].default_value = (0, 0, 0, 1); p.inputs['Emission Color'].default_value = (*lin(c), 1); p.inputs['Emission Strength'].default_value = e; return m
    if name == 'glass':
        g = node(N, L, 'ShaderNodeBsdfGlossy', {'Roughness': .02, 'Color': (.9, .95, 1, 1)}); t = node(N, L, 'ShaderNodeBsdfTransparent', {'Color': (.86, .9, .88, 1)}); f = node(N, L, 'ShaderNodeFresnel', {'IOR': 1.35}); x = node(N, L, 'ShaderNodeMixShader', {0: f.outputs[0], 1: t.outputs[0], 2: g.outputs[0]}); L.new(x.outputs[0], N['Material Output'].inputs[0]); return m
    if name == 'mirror':
        g = node(N, L, 'ShaderNodeBsdfGlossy', {'Roughness': .0, 'Color': (.95, .96, .98, 1)}); L.new(g.outputs[0], N['Material Output'].inputs[0]); return m
    if name == 'darkglass': p.inputs['Base Color'].default_value = (.01, .013, .016, 1); p.inputs['Roughness'].default_value = .04; p.inputs['Coat Weight'].default_value = 1; return m
    c, r, me, coat, dirt = COLOURS[name]; col = (*lin(c), 1); p.inputs['Metallic'].default_value = me; p.inputs['Coat Weight'].default_value = coat; p.inputs['Coat Roughness'].default_value = .07
    co = node(N, L, 'ShaderNodeTexCoord').outputs['Object']; big = node(N, L, 'ShaderNodeTexNoise', {'Vector': co, 'Scale': 2.3, 'Detail': 7, 'Roughness': .68}).outputs[0]; fine = node(N, L, 'ShaderNodeTexNoise', {'Vector': co, 'Scale': 60, 'Detail': 3}).outputs[0]
    k = node(N, L, 'ShaderNodeMapRange', {0: big, 1: .42, 2: .72, 3: 0, 4: dirt}); grime = tuple(x * .28 + y * .1 for x, y in zip(col[:3], (.35, .25, .16))) + (1,)
    x = node(N, L, 'ShaderNodeMix', {0: k.outputs[0], 6: col, 7: grime}, data_type='RGBA'); L.new(x.outputs[2], p.inputs['Base Color'])
    q = node(N, L, 'ShaderNodeMapRange', {0: big, 1: .3, 2: .7, 3: max(r - .08, .02), 4: min(r + .1 + dirt * .25, 1)}); L.new(q.outputs[0], p.inputs['Roughness'])
    if name in ('skin', 'pale', 'stubble'): p.inputs['Subsurface Weight'].default_value = .12; p.inputs['Subsurface Radius'].default_value = (.012, .004, .002); p.inputs['Subsurface Scale'].default_value = 1
    if name in ('jeans', 'shirt', 'suit', 'gauze', 'concrete', 'vinyl', 'dash', 'glove', 'leather', 'skin'):
        b = node(N, L, 'ShaderNodeBump', {'Height': fine, 'Strength': .35 if name != 'skin' else .12, 'Distance': .0015 if name != 'concrete' else .006}); L.new(b.outputs[0], p.inputs['Normal'])
    return m

def tag(o, kind=None): o['kind'] = kind or KIND; return o
def link(o): bpy.context.scene.collection.objects.link(o); return o
def kind(k):
    global KIND; KIND = k

def raw(name, v, f, m, smooth=False, M=None):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(map(float, x)) for x in v], [], [tuple(map(int, x)) for x in f]); me.update()
    if smooth: me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))
    me.materials.append(mat(m) if isinstance(m, str) else m); o = link(bpy.data.objects.new(name, me)); o['mat'] = m if isinstance(m, str) else m.name
    if M is not None: o.matrix_world = Matrix(M)
    return tag(o)

def bevel(o, w, seg=3):
    if w: b = o.modifiers.new('b', 'BEVEL'); b.width = w; b.segments = seg; b.limit_method = 'ANGLE'; b.angle_limit = .6; b.harden_normals = False; o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons)); n = o.modifiers.new('n', 'WEIGHTED_NORMAL'); n.keep_sharp = False
    return o

def cube(x0, x1, y0, y1, z0, z1, m, b=.01, name='box', rot=None, at=None):
    c = ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2); h = ((x1 - x0) / 2, (y1 - y0) / 2, (z1 - z0) / 2); v = [(sx * h[0], sy * h[1], sz * h[2]) for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]
    o = raw(name, v, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], m); o.location = at or c
    if rot: o.rotation_euler = [math.radians(a) for a in rot]
    return bevel(o, min(b, min(h) * .9) if b else 0)

def prism(pts, axis, a, b, m, bev=.01, name='prism'):
    """A drawn outline, pushed along x, y or z from a to b. pts are the other two axes in order."""
    n = len(pts); put = {'x': lambda p, t: (t, p[0], p[1]), 'y': lambda p, t: (p[0], t, p[1]), 'z': lambda p, t: (p[0], p[1], t)}[axis]; v = [put(p, a) for p in pts] + [put(p, b) for p in pts]; f = [tuple(range(n))[::-1], tuple(range(n, 2 * n))] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)]
    o = raw(name, v, f, m); bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free(); return bevel(o, bev)

def lathe(p0, p1, prof, m, seg=40, name='lathe', smooth=True, cap=True):
    """prof: (how far from p0 to p1, radius)."""
    p0, p1 = Vector(p0), Vector(p1); d = (p1 - p0); q = d.to_track_quat('Z', 'Y'); l = d.length; v, f = [], []
    for t, r in prof:
        for i in range(seg): a = i / seg * math.tau; v.append(p0 + q @ Vector((math.cos(a) * r, math.sin(a) * r, t * l)))
    for k in range(len(prof) - 1):
        for i in range(seg): j = (i + 1) % seg; f.append((k * seg + i, k * seg + j, (k + 1) * seg + j, (k + 1) * seg + i))
    if cap: f += [tuple(range(seg))[::-1], tuple(range((len(prof) - 1) * seg, len(prof) * seg))]
    o = raw(name, v, f, m, smooth)
    if smooth: e = o.modifiers.new('e', 'EDGE_SPLIT'); e.split_angle = .7
    return o
def rod(p0, p1, r, m, r2=None, seg=24, name='rod'): return lathe(p0, p1, [(0, r), (1, r if r2 is None else r2)], m, seg, name)

def pipe(pts, r, m, res=8, name='pipe', smooth=True, closed=False):
    c = bpy.data.curves.new(name, 'CURVE'); c.dimensions = '3D'; c.bevel_depth = r; c.bevel_resolution = 5; c.use_fill_caps = True
    s = c.splines.new('NURBS' if smooth else 'POLY'); s.points.add(len(pts) - 1)
    for a, p in zip(s.points, pts): a.co = (*p, 1)
    if smooth: s.order_u = 3; s.use_endpoint_u = not closed; s.resolution_u = res
    s.use_cyclic_u = closed; c.materials.append(mat(m)); o = link(bpy.data.objects.new(name, c)); o['mat'] = m; return tag(o)

def ring(c, n, R, r, m, name='ring', a0=0, a1=math.tau, k=64):
    q = Vector(n).to_track_quat('Z', 'Y'); full = abs(a1 - a0 - math.tau) < 1e-6; return pipe([Vector(c) + q @ Vector((math.cos(a) * R, math.sin(a) * R, 0)) for a in np.linspace(a0, a1, k, endpoint=not full)], r, m, 1, name, False, full)

def words(t, size, loc, rot, m, font='Overpass.ttf', depth=.004, align='CENTER', weight=0):
    c = bpy.data.curves.new('words', 'FONT'); c.body = t; c.size = size; c.align_x = align; c.align_y = 'CENTER'; c.extrude = depth; c.offset = weight; p = os.path.join(FONTS, font); c.font = bpy.data.fonts.load(p, check_existing=True) if os.path.exists(p) else c.font; c.materials.append(mat(m)); o = link(bpy.data.objects.new('words', c)); o.location = loc; o.rotation_euler = [math.radians(a) for a in rot]; o['mat'] = m; return tag(o)

def person(P, k):
    out = []
    for m, v, f in P['parts']: o = raw(k, v, f, m, True); out.append(tag(o, k))
    return out

def cloth(root, wind, length, width, m, k, across=None, waves=1.6, amp=.12, phase=0., droop=.15, taper=1., n=36, w=10):
    """A strip of cloth that is held along one edge and flies in the wind. root: the edge's two ends."""
    a, b = Vector(root[0]), Vector(root[1]); wd = Vector(wind).normalized(); e = (b - a); nrm = e.cross(wd).normalized(); v, f = [], []
    for i in range(n + 1):
        t = i / n
        for j in range(w + 1):
            s = j / w; mid = (s - .5) * (1 + (taper - 1) * t) + .5; p = a + e * mid + wd * (length * t) + nrm * (amp * t ** .8 * math.sin(waves * math.tau * t * (1 + .12 * s) - phase + s * 1.1)) + Vector((0, 0, -droop * t * t)); v.append(p)
    for i in range(n):
        for j in range(w): q = i * (w + 1) + j; f.append((q, q + 1, q + w + 2, q + w + 1))
    o = raw('cloth', v, f, m, True); s = o.modifiers.new('s', 'SOLIDIFY'); s.thickness = .006; return tag(o, k)

def group(objs, name='g', M=None):
    e = link(bpy.data.objects.new(name, None)); 
    for o in objs: o.parent = e
    if M is not None: e.matrix_world = Matrix(M)
    return e
class new:
    """with new() as n: ...; n.objs is what was made inside."""
    def __enter__(s): s.old = set(bpy.data.objects); return s
    def __exit__(s, *a): s.objs = [o for o in bpy.data.objects if o not in s.old and o.parent is None]
def basis(at, x, y, z): return Matrix(((x[0], y[0], z[0], at[0]), (x[1], y[1], z[1], at[1]), (x[2], y[2], z[2], at[2]), (0, 0, 0, 1)))

def start(engine='CYCLES'):
    _mats.clear(); bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; s.world = bpy.data.worlds.new('w'); s.world.use_nodes = True; s.render.engine = engine; return s

def camera(loc, look, fov, roll=0, focus=None, fstop=2.8):
    s = bpy.context.scene; c = bpy.data.cameras.new('cam'); o = link(bpy.data.objects.new('cam', c)); s.camera = o; o.location = loc; o.rotation_euler = (Vector(look) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler(); o.rotation_euler.rotate_axis('Z', math.radians(roll)); c.sensor_fit = 'HORIZONTAL'; c.angle = math.radians(fov); c.clip_start = .02; c.clip_end = 4000
    if focus: c.dof.use_dof = True; c.dof.focus_distance = focus; c.dof.aperture_fstop = fstop
    return o

def lamp(kind_, loc, power, col, look=None, **k):
    l = bpy.data.lights.new('l', kind_); l.energy = power; l.color = lin(col)
    for a, b in k.items(): setattr(l, a, b)
    o = link(bpy.data.objects.new('lamp', l)); o.location = loc
    if look is not None: o.rotation_euler = (Vector(look) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    o.visible_camera = False; o.visible_glossy = kind_ != 'AREA'; return o

def draw(path, w, h, samples, scale=1.0, bounces=6, motion=False):
    s = bpy.context.scene; r = s.render; r.resolution_x, r.resolution_y = w, h; r.resolution_percentage = round(scale * 100); c = s.cycles; c.samples = samples; c.use_adaptive_sampling = True; c.adaptive_threshold = .02; c.use_denoising = True; c.denoiser = 'OPENIMAGEDENOISE'; c.max_bounces = bounces; c.diffuse_bounces = 3; c.glossy_bounces = 4; c.transparent_max_bounces = 16; c.sample_clamp_indirect = 5; c.caustics_reflective = c.caustics_refractive = False; r.use_motion_blur = motion; r.motion_blur_shutter = 1.0; r.use_persistent_data = False
    r.filepath = path; r.image_settings.file_format = 'PNG'; r.image_settings.color_depth = '16'; bpy.ops.render.render(write_still=True)
