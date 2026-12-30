"""python looks.py <data|photo> <view> [scale] [samples]"""
import os, sys, time, json
from store import *
from store import ROLES
OUT = os.environ.get('FLOOR_WORK', '/tmp/floormodel'); os.makedirs(OUT, exist_ok=True)

def camera(at, to, lens=None, ortho=None):
    c = bpy.data.cameras.new('c'); o = bpy.data.objects.new('c', c); s = bpy.context.scene; s.collection.objects.link(o); s.camera = o; o.location = at; o.rotation_euler = (V(to) - V(at)).to_track_quat('-Z', 'Y').to_euler(); c.clip_end = 200
    if ortho: c.type = 'ORTHO'; c.ortho_scale = ortho
    else: c.lens = lens
    return o

def setup(k, n, w=1920, h=1080):
    s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = n; s.cycles.use_denoising = False; s.render.resolution_x = int(w * k); s.render.resolution_y = int(h * k); s.render.resolution_percentage = 100; s.view_settings.view_transform = 'Standard'; s.cycles.use_adaptive_sampling = False
    if not s.world: s.world = bpy.data.worlds.new('w')
    s.world.use_nodes = True; return s

def world(color, power):
    b = next(n for n in bpy.context.scene.world.node_tree.nodes if n.type == 'BACKGROUND'); b.inputs[0].default_value = (*color, 1); b.inputs[1].default_value = power

def spot(at, to, power, angle, color=(1, 1, 1), blend=.05, r=.01):
    l = bpy.data.lights.new('torch', 'SPOT'); l.energy = power; l.spot_size = angle; l.spot_blend = blend; l.color = color; l.shadow_soft_size = r; o = bpy.data.objects.new('torch', l); bpy.context.scene.collection.objects.link(o); o.location = at; o.rotation_euler = (V(to) - V(at)).to_track_quat('-Z', 'Y').to_euler(); return o

GUARD = (1.4, 1.95); LOOK = (4.6, 4.0, .6); ANGLE = math.radians(34)
def where(view, points):
    """Where things are in the picture, for the words and arrows drawn on top."""
    from bpy_extras.object_utils import world_to_camera_view as w; s = bpy.context.scene; bpy.context.view_layer.update()
    json.dump({k: [round(w(s, s.camera, V(p)).x * 1920, 1), round((1 - w(s, s.camera, V(p)).y) * 1080, 1)] for k, p in points.items()}, open(os.path.join(OUT, view + '_where.json'), 'w'))

def scene(view):
    if view in ('walk', 'still'):       # small panels: the chair alone in the torch's light
        sbox((9, 9, .1), (0, 0, -.05), 'floor', bev=.001); player(view == 'still').put((0, 0, 0), (0, 0, -.5)); camera((-6, -8, 6.6), (0, 0, .62), ortho=3.4); return V((-2.6, -1.1, 1.7))
    build(view == 'iso')
    a = math.atan2(LOOK[1] - GUARD[1], LOOK[0] - GUARD[0]) + math.pi / 2
    g, tip, d = guard(.03); g.put((*GUARD, 0), (0, 0, a)); player().put((-.95, -1.0, 0), (0, 0, math.pi + .22)); bpy.context.view_layer.update(); tip = g.at.matrix_world @ tip
    if view == 'iso': camera((-8.5, -9.5, 11.2), (.25, 2.75, .4), ortho=16.4)
    else: camera((-1.55, -4.85, 2.1), (.36, 3.0, .66), 27)
    where(view, {'you': (-.95, -1, 1.5), 'feet': (-.95, -1, 0), 'guard': (*GUARD, 1.95), 'tip': tip, 'look': LOOK, 'exit': (-2.35, 8.8, 2.9), 'door': (-2.35, 8.8, 0), 'gap': (-3.3, 1.15, .1), 'gaptop': (-3.3, 1.15, 1.1), 'a1': (-.85, 1.9, 0), 'a2': (-1.3, 4, 0), 'a3': (-1.75, 6.1, 0), 'sofa': (4.35, 4.75, 1)})
    return tip

def exr(name, n, **p):
    s = bpy.context.scene; s.cycles.samples = n; v = s.view_layers[0]; v.use_pass_z = v.use_pass_normal = v.use_pass_object_index = v.use_pass_material_index = v.use_pass_position = True
    i = s.render.image_settings; i.media_type = 'MULTI_LAYER_IMAGE'; i.file_format = 'OPEN_EXR_MULTILAYER'; i.color_depth = '32'; s.cycles.pixel_filter_type = 'BOX'; s.cycles.filter_width = .01 if n == 1 else 1; s.render.filepath = os.path.join(OUT, name + '.exr'); t = time.time(); bpy.ops.render.render(write_still=True); print(name, round(time.time() - t), 's', flush=True)

def data(view, k, n):
    """Who's who, shapes, and what the torch reaches: all the drawn looks start from this."""
    reset(); ROLES.clear(); tip = scene(view); small = view in ('walk', 'still'); look = V((0, 0, .5)) if small else V(LOOK); s = setup(k, 1, *((900, 900) if small else (1920, 1080))); s.cycles.max_bounces = 0; world((1, 1, 1), 0)
    for i, o in enumerate(s.objects): o.pass_index = i + 1
    top = {}
    for o in s.objects:
        p = o
        while p.parent: p = p.parent
        top[o.pass_index] = p.pass_index
    json.dump({'mat': {m.pass_index: r for r, m in ROLES.items()}, 'top': top}, open(os.path.join(OUT, view + '.json'), 'w'))
    exr(view + '_who', 1)
    w = bpy.data.materials.new('white'); w.use_nodes = True; next(x for x in w.node_tree.nodes if x.type == 'BSDF_PRINCIPLED').inputs['Roughness'].default_value = 1; next(x for x in w.node_tree.nodes if x.type == 'BSDF_PRINCIPLED').inputs['Specular IOR Level'].default_value = 0
    v = s.view_layers[0]; v.material_override = w; spot(tip, look, 400, ANGLE); exr(view + '_torch', n)
    # the cone of light itself, alone
    for o in list(s.objects):
        if o.type in ('MESH', 'CURVE', 'FONT'): o.hide_render = True
    a = V(tip); b = look; d = (b - a).normalized(); L = 4.6; m, _ = aim(a, b); c = lathe([(0, 0), (L * math.tan(ANGLE / 2), L)], w, 128); c.matrix_world = Matrix.Translation(a) @ m; c.pass_index = 1; exr(view + '_cone', 1)

if __name__ == '__main__':
    what, view = sys.argv[1:3]; k = float(sys.argv[3]) if len(sys.argv) > 3 else 1; n = int(sys.argv[4]) if len(sys.argv) > 4 else 16
    if what == 'data': data(view, k, n)
    else:
        sys.modules['looks'] = sys.modules['__main__']; import photo; photo.shoot(view, k, n)
