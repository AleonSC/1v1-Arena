"""Paint, light, camera and painted scenery, taken from the film look of Moon Race (branch claude/optimistic-rubin-wfohet)."""
import sys, os
from kit import *
HERE = os.path.dirname(os.path.abspath(__file__)); WORK = os.path.join(HERE, 'work'); os.makedirs(WORK, exist_ok=True)

def paint(name, base, var=.35, rough=.85, metal=0, stroke=2.2, stretch=(1, 1, .25), line=.0):
    """Scene paint on wood and canvas: streaky, uneven, brushed in."""
    m = Mat(name); v = m.n('Mapping', {'Vector': m.co(), 'Scale': stretch}).outputs[0]; a = m.noise(stroke, 7, .7, v, .8); b = m.noise(stroke * 7, 5, .7, v)
    c = m.ramp(a, [(.28, tuple(x * (1 - var) for x in base)), (.52, base), (.76, tuple(min(1, x * (1 + var)) for x in base))]); c = m.mix(c, m.ramp(b, [(.35, (.55, .55, .55)), (.6, (1, 1, 1))]), .5, 'MULTIPLY')
    return m.pbr(c, rough, metal, m.bump(b, .35, .02))
def film_mats():
    bubble = Mat('bubble'); g = bubble.n('Emission', {'Color': (.8, .9, 1), 'Strength': .55}); t = bubble.n('BsdfTransparent'); l = bubble.math('POWER', bubble.n('LayerWeight', {'Blend': .5}).outputs['Facing'], 5); x = bubble.n('MixShader', {0: l}); bubble.set(x.inputs[1], t); bubble.set(x.inputs[2], g); bubble.set(bubble.out.inputs['Surface'], x)
    return dict(bubble=bubble.m, iron=paint('iron', (.07, .065, .06), .5, .5), brass=paint('brass', (.75, .47, .15), .35, .35, .75, stretch=(1, 1, 1)), tin=paint('tin', (.42, .40, .36), .4, .45, .25), lamp=glow('lamp', (1, .72, .3), 3.5), wood=paint('wood', (.3, .17, .08)), skin=plain('skin', (.72, .47, .34), .6, bump=0), hair=plain('hair', (.72, .7, .66), .9, scale=30), shirt=plain('shirt', (.85, .83, .78), .8), cloth=plain('cloth', (.09, .085, .085), .9), black=plain('hat', (.025, .023, .023), .45),
        ground=paint('ground', (.46, .42, .34), .4, stroke=.5, stretch=(1, 2.2, 1)), crag=paint('crag', (.42, .4, .36), .5, stroke=.7, stretch=(1, 1, .4)), plank=paint('plank', (.2, .12, .07), .4, stroke=1.4, stretch=(6, .3, 1)))

def lamp(loc, at, power, size, color=(1, 1, 1), spot=None):
    l = bpy.data.lights.new('lamp', 'SPOT' if spot else 'AREA'); l.energy = power; l.color = color
    if spot: l.spot_size = math.radians(spot); l.shadow_soft_size = size; l.spot_blend = .5
    else: l.size = size
    o = bpy.data.objects.new('lamp', l); bpy.context.scene.collection.objects.link(o); o.location = loc; o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = (V(loc) - V(at)).to_track_quat('Z', 'Y'); return o
def point(loc, power, color, r=.2):
    l = bpy.data.lights.new('p', 'POINT'); l.energy = power; l.color = color; l.shadow_soft_size = r; o = bpy.data.objects.new('p', l); bpy.context.scene.collection.objects.link(o); o.location = loc; return o
def camera(loc, at, fov=55, roll=0, focus=None, f=4):
    c = bpy.data.cameras.new('c'); c.angle = math.radians(fov); c.clip_end = 5000; c.clip_start = .05; o = bpy.data.objects.new('c', c); s = bpy.context.scene; s.collection.objects.link(o); s.camera = o; o.location = loc; o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = (V(loc) - V(at)).to_track_quat('Z', 'Y') @ Quaternion((0, 0, 1), roll)
    if focus is not None: c.dof.use_dof = True; c.dof.focus_distance = focus if isinstance(focus, float) else (V(loc) - V(focus)).length; c.dof.aperture_fstop = f
    return o
def world(color, power=1):
    w = bpy.data.worlds.new('w'); bpy.context.scene.world = w; w.use_nodes = True; b = w.node_tree.nodes['Background']; b.inputs[0].default_value = (*color, 1); b.inputs[1].default_value = power

def marks(name, **at):
    """Where things are in the picture, for the HUD."""
    import json; from bpy_extras.object_utils import world_to_camera_view as w; bpy.context.view_layer.update(); s = bpy.context.scene; s.render.resolution_x, s.render.resolution_y = 1920, 1080
    json.dump({k: [round(q.x * 1920), round((1 - q.y) * 1080)] for k, p in at.items() for q in [w(s, s.camera, V(p))]}, open(os.path.join(WORK, name + '.json'), 'w'))
def render(name, size=1, samples=64, view='AgX', look='None', exposure=0, w=1920, h=1080, exr=False):
    s = bpy.context.scene; r = s.render; r.engine = 'CYCLES'; s.cycles.samples = samples; s.cycles.use_adaptive_sampling = True; s.cycles.adaptive_threshold = .03; s.cycles.use_denoising = True; s.cycles.max_bounces = 6; s.cycles.volume_bounces = 0; s.cycles.transparent_max_bounces = 16; s.cycles.sample_clamp_indirect = 4; s.cycles.volume_max_steps = 128
    r.resolution_x, r.resolution_y = w, h; r.resolution_percentage = int(size * 100); r.film_transparent = False; i = r.image_settings
    if exr:
        i.media_type = 'MULTI_LAYER_IMAGE'; i.file_format = 'OPEN_EXR_MULTILAYER'; i.color_depth = '32'; v = s.view_layers[0]; v.use_pass_normal = v.use_pass_z = v.use_pass_object_index = v.use_pass_material_index = True
    else: i.file_format = 'PNG'
    s.view_settings.view_transform = view; s.view_settings.look = look; s.view_settings.exposure = exposure
    r.filepath = os.path.join(WORK, name + ('.exr' if exr else '.png')); bpy.ops.render.render(write_still=True)

def lumps(M, spots, seed):
    r = random.Random(seed)
    for x, y, a in spots:
        n = 14; p = [(math.cos(math.pi * i / n) * a * r.uniform(.85, 1.1), math.sin(math.pi * i / n) * a * .42 * r.uniform(.8, 1.15)) for i in range(n + 1)]; flat(p + [(-a, -.8), (a, -.8)], .12, M['crag2'], (x, y, 0))
def star(M, at, r, wire_to=11):
    p = [((r if k % 2 == 0 else r * .46) * math.sin(k * math.pi / 5), (r if k % 2 == 0 else r * .46) * math.cos(k * math.pi / 5)) for k in range(10)]; flat(p, .06, M['star'], at, bev=.02); tube((at[0], at[1] + .05, at[2] + r * .9), (at[0], at[1] + .05, wire_to), .008, M['black'])
def cotton(M, at, r, seed, n=7):
    q = random.Random(seed)
    for k in range(n):
        s = r * q.uniform(.45, .8); o = ball((at[0] + q.uniform(-r, r) * 1.1, at[1] + q.uniform(-r, r) * .5, at[2] + q.uniform(-.1, .5) * r + s * .3), s, M['cotton'], (1, 1, .85), 5); t = bpy.data.textures.new('c', 'CLOUDS'); t.noise_scale = s * .55; t.noise_depth = 4; d = o.modifiers.new('d', 'DISPLACE'); d.texture = t; d.strength = s * .65; d.texture_coords = 'GLOBAL'
