"""Boxes, rods, balls, ropes and shapes cut out of a sheet, for Blender (bpy), each in a colour and a finish."""
import bpy, math, os, random
from mathutils import Vector
WORK = os.environ.get('NOBODY_WORK', '/tmp/nobody'); os.makedirs(WORK, exist_ok=True); HERE = os.path.dirname(os.path.abspath(__file__))
_m, _mesh = {}, {}

def new():
    bpy.ops.wm.read_factory_settings(use_empty=True); _m.clear(); _mesh.clear()
    s = bpy.context.scene; s.world = bpy.data.worlds.new('w'); s.world.use_nodes = True; return s
def lin(c):
    c = c.lstrip('#'); return tuple(((v / 12.92) if v <= .04045 else ((v + .055) / 1.055) ** 2.4) for v in (int(c[i:i + 2], 16) / 255 for i in (0, 2, 4)))

class Nodes:
    """Strings a material together in few words."""
    def __init__(s, name): s.m = bpy.data.materials.new(name); s.m.use_nodes = True; s.N, s.L = s.m.node_tree.nodes, s.m.node_tree.links; s.p = s.N['Principled BSDF']
    def add(s, kind, **k):
        n = s.N.new('ShaderNode' + kind)
        for a, v in k.items(): setattr(n, a, v)
        return n
    def set(s, **k):
        for a, v in k.items(): s.p.inputs[a.replace('_', ' ')].default_value = v
    def pos(s, scale=(1, 1, 1), flat=False, local=True):
        g = s.add('TexCoord').outputs['Object'] if local else s.add('NewGeometry').outputs['Position']; m = s.add('Mapping'); m.inputs['Scale'].default_value = scale; s.L.new(g, m.inputs[0])
        if not flat: return m.outputs[0]
        a, b = s.add('SeparateXYZ'), s.add('CombineXYZ'); s.L.new(m.outputs[0], a.inputs[0]); s.L.new(a.outputs[0], b.inputs[0]); s.L.new(a.outputs[2], b.inputs[1]); return b.outputs[0]
    def noise(s, at, scale, detail=4, rough=.5): n = s.add('TexNoise'); n.inputs['Scale'].default_value = scale; n.inputs['Detail'].default_value = detail; n.inputs['Roughness'].default_value = rough; s.L.new(at, n.inputs['Vector']); return n.outputs[0]
    def ramp(s, x, *stops):
        r = s.add('ValToRGB'); e = r.color_ramp.elements
        while len(e) < len(stops): e.new(.5)
        for q, (t, c) in zip(e, stops): q.position = t; q.color = (*(lin(c) if isinstance(c, str) else (c,) * 3), 1)
        s.L.new(x, r.inputs[0]); return r.outputs[0]
    def mix(s, a, b, f, kind='MIX'):
        x = s.add('Mix', data_type='RGBA', blend_type=kind)
        for i, v in ((0, f), (6, a), (7, b)):
            if isinstance(v, str): x.inputs[i].default_value = (*lin(v), 1)
            elif isinstance(v, (int, float)): x.inputs[i].default_value = v
            else: s.L.new(v, x.inputs[i])
        return x.outputs[2]
    def image(s, path, at, data=False): t = s.add('TexImage'); t.image = bpy.data.images.load(path, check_existing=True); s.L.new(at, t.inputs[0]); return t.outputs[0]
    def bump(s, h, k=.3, d=.02, over=None):
        b = s.add('Bump'); b.inputs['Strength'].default_value = k; b.inputs['Distance'].default_value = d; s.L.new(h, b.inputs['Height'])
        if over: s.L.new(over, b.inputs['Normal'])
        s.L.new(b.outputs[0], s.p.inputs['Normal']); return b.outputs[0]
    def colour(s, c):
        if isinstance(c, str): s.p.inputs['Base Color'].default_value = (*lin(c), 1)
        else: s.L.new(c, s.p.inputs['Base Color'])

make = None   # the look's own: (colour, finish) -> material
def mat(col, finish):
    if (col, finish) not in _m: _m[col, finish] = make(col, finish)
    return _m[col, finish]
def put(data, col, finish, at=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1)):
    o = bpy.data.objects.new('o', data); bpy.context.collection.objects.link(o); o.location = at; o.rotation_euler = rot; o.scale = scale
    if data is not None and hasattr(data, 'materials'):
        m = mat(col, finish)
        if not data.materials: data.materials.append(m)
        elif data.materials[0] != m: o.material_slots[0].link = 'OBJECT'; o.material_slots[0].material = m
    return o
def smooth(me):
    for p in me.polygons: p.use_smooth = True
    return me

def box(x0, x1, y0, y1, z0, z1, col, finish='paint', bevel=.035, rot=(0, 0, 0)):
    a, b, c = (x1 - x0) / 2, (y1 - y0) / 2, (z1 - z0) / 2; me = bpy.data.meshes.new('b')
    me.from_pydata([(x, y, z) for x in (-a, a) for y in (-b, b) for z in (-c, c)], [], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]); smooth(me)
    o = put(me, col, finish, ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), rot); m = o.modifiers.new('b', 'BEVEL'); m.width = min(bevel, a * .9, b * .9, c * .9); m.segments = 3; m.use_clamp_overlap = True
    w = o.modifiers.new('n', 'WEIGHTED_NORMAL'); w.keep_sharp = False; return o
def lathe(a, b, rings, col, finish='paint', n=28):
    """Turned round the line from a to b. rings: (how far along 0..1, radius)."""
    a, b = Vector(a), Vector(b); L = (b - a).length; v, f = [], []
    for t, r in rings: v += [(r * math.cos(i * math.tau / n), r * math.sin(i * math.tau / n), t * L) for i in range(n)]
    for k in range(len(rings) - 1): f += [(k * n + i, k * n + (i + 1) % n, k * n + n + (i + 1) % n, k * n + n + i) for i in range(n)]
    f += [tuple(reversed(range(n))), tuple(range((len(rings) - 1) * n, len(rings) * n))]; me = bpy.data.meshes.new('l'); me.from_pydata(v, [], f); smooth(me); o = put(me, col, finish, a); o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = (b - a).to_track_quat('Z', 'Y')
    return o
def rod(a, b, r, col, finish='paint', round_=None, r2=None):
    L = (Vector(b) - Vector(a)).length; e = min(round_ if round_ is not None else r * .25, L * .49) ; r2 = r2 or r; q = [(0, r - e), (e * .3 / L, r - e * .3), (e / L, r), (1 - e / L, r2), (1 - e * .3 / L, r2 - e * .3), (1, max(.001, r2 - e))]
    return lathe(a, b, [(t, max(.001, x)) for t, x in q], col, finish)
def ball(p, r, col, finish='paint', scale=(1, 1, 1), rot=(0, 0, 0)):
    if 'ball' not in _mesh:
        import bmesh; me = bpy.data.meshes.new('ball'); b = bmesh.new(); bmesh.ops.create_icosphere(b, subdivisions=4, radius=1); b.to_mesh(me); b.free(); _mesh['ball'] = smooth(me)
    o = put(_mesh['ball'].copy() if finish not in ('bulb',) else _mesh.setdefault((col, finish), _mesh['ball'].copy()), col, finish, p, rot, tuple(r * s for s in scale)); return o
def rope(points, r, col, finish='paint', curl=False, closed=False):
    """A line of dough, string or icing through the points."""
    c = bpy.data.curves.new('r', 'CURVE'); c.dimensions = '3D'; c.bevel_depth = r; c.bevel_resolution = 4; c.use_fill_caps = True
    if curl:
        s = c.splines.new('NURBS'); s.points.add(len(points) - 1); s.order_u = 4; s.use_endpoint_u = True; s.use_cyclic_u = closed
    else: s = c.splines.new('POLY'); s.points.add(len(points) - 1); s.use_cyclic_u = closed
    for q, p in zip(s.points, points): q.co = (*p, 1)
    s.use_smooth = True; s.resolution_u = 6; return put(c, col, finish)
def sheet(shape, y0, y1, col, finish='paint', bevel=.05, holes=True):
    """Cut out of a sheet: an outline in x and z, and how deep it is."""
    c = bpy.data.curves.new('s', 'CURVE'); c.dimensions = '2D'; c.fill_mode = 'BOTH'; c.bevel_depth = bevel; c.bevel_resolution = 4; c.extrude = max(.001, (y1 - y0) / 2 - bevel)
    rings = [shape] if isinstance(shape, list) else [list(shape.exterior.coords)[:-1]] + ([list(r.coords)[:-1] for r in shape.interiors] if holes else [])
    for pts in rings:
        s = c.splines.new('POLY'); s.points.add(len(pts) - 1); s.use_cyclic_u = True; s.use_smooth = True
        for q, p in zip(s.points, pts): q.co = (p[0], p[1], 0, 1)
    return put(c, col, finish, (0, (y0 + y1) / 2, 0), (math.pi / 2, 0, 0))
def words(text, at, size, col, finish='paint', font=None, deep=.05, bevel=.015, rot=(math.pi / 2, 0, 0), align='CENTER'):
    c = bpy.data.curves.new('t', 'FONT'); c.body = text; c.size = size; c.extrude = deep; c.bevel_depth = bevel; c.bevel_resolution = 3; c.align_x = align; c.align_y = 'CENTER'
    if font: c.font = bpy.data.fonts.load(os.path.join(HERE, 'fonts', font), check_existing=True)
    return put(c, col, finish, at, rot)
def light(kind, at, power, col, to=None, **k):
    d = bpy.data.lights.new('l', kind); d.energy = power; d.color = lin(col)
    for a, v in k.items(): setattr(d, a, v)
    o = bpy.data.objects.new('l', d); bpy.context.collection.objects.link(o); o.location = at
    if to is not None: o.rotation_euler = (Vector(to) - Vector(at)).to_track_quat('-Z', 'Y').to_euler()
    return o
def camera(at, to, lens, fstop=None, focus=None):
    d = bpy.data.cameras.new('c'); d.lens = lens; d.sensor_width = 36; o = bpy.data.objects.new('c', d); bpy.context.collection.objects.link(o); o.location = at; o.rotation_euler = (Vector(to) - Vector(at)).to_track_quat('-Z', 'Y').to_euler(); bpy.context.scene.camera = o
    if fstop: d.dof.use_dof = True; d.dof.aperture_fstop = fstop; d.dof.focus_distance = focus
    return o
def sky(col, k): b = bpy.context.scene.world.node_tree.nodes['Background']; b.inputs[0].default_value = (*lin(col), 1); b.inputs[1].default_value = k
def render(name, size=1, samples=64, exposure=0, look='AgX - Medium High Contrast', bounces=5):
    s = bpy.context.scene; s.render.engine = 'CYCLES'; c = s.cycles; c.device = 'CPU'; c.samples = samples; c.use_adaptive_sampling = True; c.adaptive_threshold = .06; c.use_denoising = True; c.max_bounces = bounces; c.diffuse_bounces = 3; c.glossy_bounces = 2; c.transmission_bounces = 4; c.sample_clamp_indirect = 4; c.caustics_reflective = c.caustics_refractive = False; c.use_light_tree = True
    s.render.resolution_x, s.render.resolution_y = 1920, 1080; s.render.resolution_percentage = int(size * 100); s.render.threads_mode = 'FIXED'; s.render.threads = int(os.environ.get('THREADS', 4)); s.view_settings.view_transform = 'AgX'; s.view_settings.look = look; s.view_settings.exposure = exposure
    s.render.image_settings.file_format = 'PNG'; s.render.filepath = os.path.join(WORK, name + '.png'); bpy.ops.render.render(write_still=True); print(name, 'done', flush=True)
