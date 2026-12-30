"""python looks.py apollo|film|card|sheet|bit land|dig|lift [size 1] [samples 64]   draws one picture without its HUD into work/"""
import sys, os
from kit import *
from things import *
HERE = os.path.dirname(os.path.abspath(__file__)); WORK = os.path.join(HERE, 'work'); os.makedirs(WORK, exist_ok=True)
BLUE, RED = hexc('#1f6fe0'), hexc('#dd2f25')

# ------------------------------------------------------------------ what things are made of
def foil(name, base, scale=5, strength=.9, rough=.22):
    m = Mat(name); a = m.n('TexVoronoi', {'Vector': m.co(), 'Scale': scale}, feature='F1').outputs[0]; b = m.noise(scale * 3, 4, .6, dist=1.5)
    n = m.bump(b, strength * .6, .03, m.bump(a, strength, .05)); return m.pbr(m.ramp(b, [(.25, tuple(c * .55 for c in base)), (.75, base)]), rough, 1, n)

def soil(name, dark, light, tint=None):
    m = Mat(name); a = m.noise(.25, 8, .62); b = m.noise(9, 8, .7); g = m.noise(70, 3, .7); c = m.mix(m.ramp(a, [(.32, dark), (.68, light)]), m.ramp(b, [(.3, dark), (.7, light)]), .45)
    return m.pbr(c, .97, 0, m.bump(g, .45, .012, m.bump(b, .5, .035)), Specular_IOR_Level=.1)

def apollo_mats():
    g = lambda n, c, r=.5, k=0, **a: plain(n, c, r, k, **a)
    return dict(gold=foil('gold', (.95, .56, .16)), orange=foil('orange', (.72, .3, .07), 7), black=g('black', (.018, .018, .02), .55), dark=g('dark', (.075, .075, .08), .5), grey=g('grey', (.33, .33, .34), .45, .35, scale=2), silver=foil('silver', (.62, .62, .63), 3, .25, .35), steel=g('steel', (.55, .55, .57), .3, 1, bump=0), white=g('white', (.8, .8, .78), .5), bell=g('bell', (.12, .11, .11), .4, .7),
        glass=g('glass', (.02, .025, .04), .06, 0, wear=0, bump=0), visor=g('visor', (.95, .55, .12), .07, 1, wear=0, bump=0), suit=g('suit', (.78, .77, .74), .85, scale=10, bump=.5), pack=g('pack', (.72, .71, .68), .8, scale=8, bump=.4), glove=g('glove', (.35, .35, .36), .7), boot=g('boot', (.55, .56, .57), .8),
        soil=soil('soil', (.11, .108, .105), (.2, .196, .19)), rock=soil('rock', (.13, .128, .125), (.26, .255, .245)))

def paint(name, base, var=.35, rough=.85, metal=0, stroke=2.2, stretch=(1, 1, .25), line=.0):
    """Scene paint on wood and canvas: streaky, uneven, brushed in."""
    m = Mat(name); v = m.n('Mapping', {'Vector': m.co(), 'Scale': stretch}).outputs[0]; a = m.noise(stroke, 7, .7, v, .8); b = m.noise(stroke * 7, 5, .7, v)
    c = m.ramp(a, [(.28, tuple(x * (1 - var) for x in base)), (.52, base), (.76, tuple(min(1, x * (1 + var)) for x in base))]); c = m.mix(c, m.ramp(b, [(.35, (.55, .55, .55)), (.6, (1, 1, 1))]), .5, 'MULTIPLY')
    return m.pbr(c, rough, metal, m.bump(b, .35, .02))
def film_mats():
    bubble = Mat('bubble'); g = bubble.n('Emission', {'Color': (.8, .9, 1), 'Strength': .55}); t = bubble.n('BsdfTransparent'); l = bubble.math('POWER', bubble.n('LayerWeight', {'Blend': .5}).outputs['Facing'], 5); x = bubble.n('MixShader', {0: l}); bubble.set(x.inputs[1], t); bubble.set(x.inputs[2], g); bubble.set(bubble.out.inputs['Surface'], x)
    return dict(bubble=bubble.m, iron=paint('iron', (.07, .065, .06), .5, .5), brass=paint('brass', (.75, .47, .15), .35, .35, .75, stretch=(1, 1, 1)), tin=paint('tin', (.42, .40, .36), .4, .45, .25), lamp=glow('lamp', (1, .72, .3), 3.5), wood=paint('wood', (.3, .17, .08)), skin=plain('skin', (.72, .47, .34), .6, bump=0), hair=plain('hair', (.72, .7, .66), .9, scale=30), shirt=plain('shirt', (.85, .83, .78), .8), cloth=plain('cloth', (.09, .085, .085), .9), black=plain('hat', (.025, .023, .023), .45),
        ground=paint('ground', (.46, .42, .34), .4, stroke=.5, stretch=(1, 2.2, 1)), crag=paint('crag', (.42, .4, .36), .5, stroke=.7, stretch=(1, 1, .4)), plank=paint('plank', (.2, .12, .07), .4, stroke=1.4, stretch=(6, .3, 1)))

def corrugated(name, base, freq=95, s=.35):
    m = Mat(name); w = m.n('TexWave', {'Vector': m.co(), 'Scale': freq / 20, 'Distortion': .3}, bands_direction='X').outputs[1]; n = m.noise(3, 8, .65); f = m.noise(60, 3, .6)
    c = m.mix(m.ramp(n, [(.3, tuple(x * .72 for x in base)), (.7, base)]), m.ramp(f, [(.3, (.8, .78, .75)), (.7, (1, 1, 1))]), .6, 'MULTIPLY'); return m.pbr(c, .9, 0, m.bump(f, .2, .01, m.bump(w, s, .012)), Specular_IOR_Level=.2)
def card_mats():
    p = lambda n, c, r=.7, **k: plain(n, c, r, **k); c = hexc
    tape = Mat('tape'); f = tape.noise(5); tp = tape.pbr(tape.ramp(f, [(.3, (.55, .54, .52)), (.7, (.7, .69, .67))]), .42, .25, tape.bump(tape.noise(30, 4, .7), .3, .01))
    sheet = Mat('sheet'); a = sheet.noise(.5, 7, .6); b = sheet.noise(2.4, 8, .62, dist=1.2); w = sheet.n('TexVoronoi', {'Vector': sheet.co(), 'Scale': 1.3}, feature='DISTANCE_TO_EDGE').outputs[0]
    sh = sheet.pbr(sheet.ramp(a, [(.3, (.3, .3, .31)), (.7, (.46, .455, .45))]), .95, 0, sheet.bump(sheet.noise(90, 2), .25, .006, sheet.bump(b, .9, .09, sheet.bump(sheet.ramp(w, [(0, (1, 1, 1)), (.09, (0, 0, 0))]), .55, .05))), Sheen_Weight=.3)
    cup = Mat('cup'); cup.pbr((.75, .1, .06), .45)
    return dict(card=corrugated('card', c('#c8a06c'), 95, .16), card2=corrugated('card2', c('#b48a5c'), 80, .16), tubes=corrugated('tubes', c('#c39a68'), 20, .1), foil=foil('foil', (.86, .87, .89), 5, .8, .2), tape=tp, plate=p('plate', (.85, .84, .81), .7), cup=cup.m, stick=p('stick', c('#dcb880'), .7), dark=p('dark', (.012, .01, .01), .9), cap=p('cap', c('#f0b21e'), .35), cap2=p('cap2', c('#2f9b6a'), .35), pyjama=p('pyjama', (.62, .62, .64), .95, scale=25, bump=.6), mitten=p('mitten', (.82, .82, .8), .95, scale=30, bump=.8), skin=p('skin', c('#e0a883'), .55, bump=0), hair=p('hair', c('#5b3720'), .8, scale=40, bump=.9), steel=p('steel', (.6, .6, .62), .3, metal=1), sheet=sh, rock=corrugated('rock', (.3, .29, .28), 30, .15), egg=p('egg', (.36, .36, .37), .9, scale=30, bump=.6), wood=p('wood', c('#7a5232'), .5))

# ------------------------------------------------------------------ light and camera
def sun(rot, power, angle=.5, color=(1, 1, 1)):
    l = bpy.data.lights.new('sun', 'SUN'); l.energy = power; l.angle = math.radians(angle); l.color = color; o = bpy.data.objects.new('sun', l); bpy.context.scene.collection.objects.link(o); az, el = map(math.radians, rot); d = V((math.cos(el) * math.sin(az), math.cos(el) * math.cos(az), math.sin(el))); o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = d.to_track_quat('Z', 'Y'); return o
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

def plume(at, r, l, color, power, flare=1.6):
    """Burning gas that thins out downwards."""
    m = Mat('plume'); s = m.n('SeparateXYZ', {0: m.co('Object')}); z = m.math('DIVIDE', s.outputs[2], -l); x, y = s.outputs[0], s.outputs[1]; d = m.math('SQRT', m.math('ADD', m.math('MULTIPLY', x, x), m.math('MULTIPLY', y, y))); w = m.math('ADD', r * .8, m.math('MULTIPLY', z, r * flare)); q = m.math('SUBTRACT', 1, m.math('DIVIDE', d, w)); q = m.math('MAXIMUM', q, 0); q = m.math('POWER', q, 1.6); fade = m.math('POWER', m.math('MAXIMUM', m.math('SUBTRACT', 1, z), 0), 1.8)
    e = m.n('Emission', {'Color': color, 'Strength': m.math('MULTIPLY', m.math('MULTIPLY', q, fade), power)}); m.t.links.new(e.outputs[0], m.out.inputs['Volume']); m.t.links.remove(m.out.inputs['Surface'].links[0])
    o = tube((0, 0, -l), (0, 0, 0), r * (1 + flare) * 1.02, m.m, r * 1.1); me = o.data; me.transform(o.matrix_world); o.matrix_world = Matrix.Translation(at); return o
def dust(at, R, h, dens, seed=0, color=(.8, .79, .77), inner=.25):
    """A ring of dust blown away along the ground."""
    m = Mat('dust'); c = m.co('Object'); s = m.n('SeparateXYZ', {0: c}); x, y, z = s.outputs; d = m.math('DIVIDE', m.math('SQRT', m.math('ADD', m.math('MULTIPLY', x, x), m.math('MULTIPLY', y, y))), R)
    v = m.n('Mapping', {'Vector': c, 'Location': (seed, 0, 0)}).outputs[0]; f = m.math('MAXIMUM', m.math('SUBTRACT', m.noise(3.2 / R * 1.6, 7, .62, v, .6), .44), 0); ring = m.math('MULTIPLY', m.math('SMOOTH_MIN', m.math('MULTIPLY', m.math('MAXIMUM', m.math('SUBTRACT', d, inner), 0), 5), 1), m.math('POWER', m.math('MAXIMUM', m.math('SUBTRACT', 1, d), 0), .8))
    hh = m.math('POWER', m.math('MAXIMUM', m.math('SUBTRACT', 1, m.math('DIVIDE', z, h)), 0), 2.2); p = m.n('VolumePrincipled', {'Color': color, 'Density': m.math('MULTIPLY', m.math('MULTIPLY', m.math('MULTIPLY', f, ring), hh), dens), 'Anisotropy': .2}); m.t.links.new(p.outputs[0], m.out.inputs['Volume']); m.t.links.remove(m.out.inputs['Surface'].links[0])
    o = lathe([(0, -.6), (R, -.6), (R, h), (0, h)], m.m, 40); o.location = at; return o

def seen(u, v, dist):
    """The spot that far away which shows at u, v of the picture (0 to 1, from the top left)."""
    c = bpy.context.scene.camera; w = math.tan(c.data.angle / 2); d = V(((u * 2 - 1) * w, (1 - v * 2) * w * 9 / 16, -1)); return c.location + c.rotation_quaternion @ (d * dist)
def marks(name, **at):
    """Where things are in the picture, for the HUD."""
    import json; from bpy_extras.object_utils import world_to_camera_view as w; bpy.context.view_layer.update(); s = bpy.context.scene; s.render.resolution_x, s.render.resolution_y = 1920, 1080
    json.dump({k: [round(q.x * 1920), round((1 - q.y) * 1080)] for k, p in at.items() for q in [w(s, s.camera, V(p))]}, open(os.path.join(WORK, name + '.json'), 'w'))
def ring(g, x, y, r, w, mat, lift=.12, dash=0, n=120):
    p = [(x + r * math.cos(6.2832 * k / n), y + r * math.sin(6.2832 * k / n)) for k in range(n)]; q = [(a, b, g.at(a, b) + lift) for a, b in p]
    if not dash: return [wire(q, w, mat, False, True)]
    return [wire([q[(k + j) % n] for j in range(dash)], w, mat, False) for k in range(0, n, dash * 2)]
def render(name, size=1, samples=64, view='AgX', look='None', exposure=0, w=1920, h=1080, exr=False):
    s = bpy.context.scene; r = s.render; r.engine = 'CYCLES'; s.cycles.samples = samples; s.cycles.use_adaptive_sampling = True; s.cycles.adaptive_threshold = .03; s.cycles.use_denoising = True; s.cycles.max_bounces = 6; s.cycles.volume_bounces = 0; s.cycles.transparent_max_bounces = 16; s.cycles.sample_clamp_indirect = 4; s.cycles.volume_max_steps = 128
    r.resolution_x, r.resolution_y = w, h; r.resolution_percentage = int(size * 100); r.film_transparent = False; i = r.image_settings
    if exr:
        i.media_type = 'MULTI_LAYER_IMAGE'; i.file_format = 'OPEN_EXR_MULTILAYER'; i.color_depth = '32'; v = s.view_layers[0]; v.use_pass_normal = v.use_pass_z = v.use_pass_object_index = v.use_pass_material_index = True
    else: i.file_format = 'PNG'
    s.view_settings.view_transform = view; s.view_settings.look = look; s.view_settings.exposure = exposure
    r.filepath = os.path.join(WORK, name + ('.exr' if exr else '.png')); bpy.ops.render.render(write_still=True)

if __name__ == '__main__':
    import scenes; a = sys.argv[1:]; reset(); scenes.draw(a[0], a[1], float(a[2]) if len(a) > 2 else 1, int(a[3]) if len(a) > 3 else 64)
