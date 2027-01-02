"""python looks.py summer|storm|flyer|card|icons [size .5] [samples 16]: renders into $SHOTGUN_WORK, and where things are on the screen into <look>.json"""
import sys, math, os, time, json, random
import numpy as np, bpy
from mathutils import Matrix, Vector
from bpy_extras.object_utils import world_to_camera_view
import folk
from folk import *
from stage import *
from lot import *

OUT = folk.WORK

def camera(loc, look, fov=62, roll=0, ortho=None, res=(1920, 1080)):
    s = bpy.context.scene; cd = bpy.data.cameras.new('c'); o = bpy.data.objects.new('c', cd); s.collection.objects.link(o); s.camera = o; o.location = loc; cd.clip_end = 900; o.rotation_euler = (Vector(look) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler(); o.rotation_euler.rotate_axis('Z', math.radians(roll)); cd.sensor_fit = 'HORIZONTAL'; cd.angle = math.radians(fov)
    if ortho: cd.type = 'ORTHO'; cd.ortho_scale = ortho
    s.render.resolution_x, s.render.resolution_y = res; return o

def light(kind, loc, power, col, look=None, **k):
    l = bpy.data.lights.new('l', kind); l.energy = power; l.color = lin(rgb(col))
    for a, b in k.items(): setattr(l, a, b)
    o = bpy.data.objects.new('l', l); bpy.context.scene.collection.objects.link(o); o.location = loc
    if look is not None: o.rotation_euler = (Vector(look) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    o.visible_camera = False; return o

def setup(k, n, bounces=4):
    s = bpy.context.scene; s.render.resolution_percentage = int(k * 100); c = s.cycles; c.samples = n; c.use_denoising = True; c.use_adaptive_sampling = True; c.adaptive_threshold = .03; c.max_bounces = bounces; c.diffuse_bounces = 2; c.transparent_max_bounces = 10; c.sample_clamp_indirect = 6; return s

def render(name, k, n):
    s = setup(k, n); s.render.filepath = os.path.join(OUT, name + '.png'); s.render.image_settings.file_format = 'PNG'; t = time.time(); bpy.ops.render.render(write_still=True); print(name, round(time.time() - t), 's', flush=True)

def passes(name, k, n):
    """Colour, light, distance and who's who, for the looks that are printed or drawn afterwards."""
    s = setup(k, n, 2); v = s.view_layers[0]; v.use_pass_z = v.use_pass_normal = v.use_pass_object_index = v.use_pass_diffuse_color = v.use_pass_emit = True; names = {}
    for i, o in enumerate(s.objects): o.pass_index = i + 1; names[i + 1] = o.name.split('.')[0]
    s.render.image_settings.media_type = 'MULTI_LAYER_IMAGE'; s.render.image_settings.file_format = 'OPEN_EXR_MULTILAYER'; s.render.image_settings.color_depth = '32'; s.cycles.pixel_filter_type = 'BOX'; s.cycles.filter_width = .01; s.render.filepath = os.path.join(OUT, name + '.exr'); t = time.time(); bpy.ops.render.render(write_still=True); print(name, round(time.time() - t), 's', flush=True); return names

def where(name, lot, extra=None):
    s = bpy.context.scene; bpy.context.view_layer.update(); o = {}
    for k, p in {**lot.spots, **(extra or {})}.items(): q = world_to_camera_view(s, s.camera, Vector([float(x) for x in p])); o[k] = [q.x * 1920, (1 - q.y) * 1080]
    json.dump(o, open(os.path.join(OUT, name + '.json'), 'w')); return o

def ground(wet=False, tone=.085, size=400, z=0):
    """Asphalt: patches, tar and grit; wet, it's half puddles."""
    me = bpy.data.meshes.new('ground'); me.from_pydata([(-size, -size, z), (size, -size, z), (size, size, z), (-size, size, z)], [], [(0, 1, 2, 3)]); m = bpy.data.materials.new('ground'); m.use_nodes = True; t = m.node_tree; N, L = t.nodes, t.links; p = N['Principled BSDF']; g = N.new('ShaderNodeNewGeometry')
    def noise(sc, det=4, rough=.55): n = N.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = sc; n.inputs['Detail'].default_value = det; n.inputs['Roughness'].default_value = rough; L.new(g.outputs['Position'], n.inputs['Vector']); return n.outputs[0]
    def ramp(v, a, b, lo, hi): r = N.new('ShaderNodeMapRange'); r.inputs[1].default_value, r.inputs[2].default_value, r.inputs[3].default_value, r.inputs[4].default_value = a, b, lo, hi; r.clamp = True; L.new(v, r.inputs[0]); return r.outputs[0]
    def mul(a, b): q = N.new('ShaderNodeMath'); q.operation = 'MULTIPLY'; L.new(a, q.inputs[0]); L.new(b, q.inputs[1]); return q.outputs[0]
    big, grit = noise(.22), noise(42, 2); v = mul(ramp(big, .3, .7, tone * .8, tone * 1.2), ramp(grit, .3, .7, .72, 1.3))
    w = N.new('ShaderNodeTexVoronoi'); w.feature = 'DISTANCE_TO_EDGE'; w.inputs['Scale'].default_value = .16; warp = N.new('ShaderNodeVectorMath'); warp.operation = 'ADD'; wn = N.new('ShaderNodeTexNoise'); wn.inputs['Scale'].default_value = .7; L.new(g.outputs['Position'], wn.inputs['Vector']); sc = N.new('ShaderNodeVectorMath'); sc.operation = 'SCALE'; sc.inputs[3].default_value = 2.2; L.new(wn.outputs[1], sc.inputs[0]); L.new(g.outputs['Position'], warp.inputs[0]); L.new(sc.outputs[0], warp.inputs[1]); L.new(warp.outputs[0], w.inputs['Vector']); v = mul(v, ramp(w.outputs[0], .004, .009, .38, 1))
    c = N.new('ShaderNodeCombineColor'); [L.new(v, c.inputs[i]) for i in range(3)]; mix = N.new('ShaderNodeMix'); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'; mix.inputs[0].default_value = 1; L.new(c.outputs[0], mix.inputs[6]); mix.inputs[7].default_value = (1, .97, .94, 1) if not wet else (.8, .95, 1.1, 1); L.new(mix.outputs[2], p.inputs['Base Color'])
    b = N.new('ShaderNodeBump'); b.inputs['Strength'].default_value = .35; b.inputs['Distance'].default_value = .02
    if wet: pool = noise(.35, 3); L.new(ramp(pool, .44, .56, .34, .03), p.inputs['Roughness']); L.new(mul(ramp(pool, .44, .54, 1, .06), grit), b.inputs['Height'])
    else: L.new(ramp(big, .35, .65, .62, .85), p.inputs['Roughness']); L.new(grit, b.inputs['Height'])
    L.new(b.outputs[0], p.inputs['Normal']); me.materials.append(m); return put(me, None, 'ground')

def beyond(lot, y=36, paint=None, trees=('tree_oak_large', 'tree_oak_medium'), shops=True, sign=True):
    """A verge, the road, the shops across it."""
    r = random.Random(3); lot.add(join([B(-90, 90, y, y + 5, 0, .18, '#6f9a45'), B(-90, 90, y - .3, y, 0, .2, '#c9c6bd'), B(-90, 90, y + 17, y + 90, 0, .16, '#6f9a45'), B(-90, 90, y + 5, y + 6.6, 0, .19, '#bdbab2')]), move(0, 0, 0), 'verge')
    for x in range(-60, 61, 8):
        if abs(x + 2) > 5: lot.add(thing(trees[abs(x) // 8 % 2]), move(x + r.uniform(-2, 2), y + 2.6, .15) @ rot('z', r.uniform(0, 360)) @ size(r.uniform(.85, 1.15)), 'tree')
        lot.add(thing('hedge_box'), move(x, y + 1, .15) @ size(1.2), 'bush')
    if shops:
        row = ['shop_pizza', 'shop_books', 'shop_cafe', 'shop_flowers', 'shop_bakery', 'shop_arcade', 'shop_market']; x = -52
        for i in range(13): n = row[i * 3 % 7]; w = index()[n]['size'][0]; lot.add(thing(n), move(x + w / 2, y + 25, .15), 'shop'); x += w + .4
        for x in range(-70, 71, 9): lot.add(thing(trees[0]), move(x + r.uniform(-3, 3), y + 40, 0) @ rot('z', r.uniform(0, 360)) @ size(r.uniform(1.3, 1.9)), 'tree')
        for x, n in ((-22, 'car_taxi'), (14, 'bus_city'), (-38, 'truck_semi'), (33, 'car_sedan')): lot.add(thing(n), move(x, y + 9 + (x > 0) * 4, 0) @ rot('z', 90 if x < 0 else -90), 'traffic')
        for x in range(-50, 60, 24): lot.add(thing('street_power_pole'), move(x, y + 6, 0) @ rot('z', 0), 'pole')
    if sign:
        lot.add(join([B(-.2, .2, -.2, .2, 0, 8, '#e9e6dd'), B(-2.9, 2.9, -.35, .35, 8, 11.2, paint or '#d8412c'), B(-2.9, 2.9, -.3, .3, 6.7, 7.8, '#f6f1e2')]), move(-14.5, y + 2, -2.6), 'sign'); words('FOODBARN', 1.42, move(-14.5, y + 1.6, 7.0) @ rot('x', 90), 'Anton', '#fff6e0', .6); words('FAMILY PARKING', .62, move(-14.5, y + 1.65, 4.65) @ rot('x', 90), 'Anton', '#3a2a22')

def chase(roll=0, fov=56): return camera((1.7, -6.9, 3.35), (.15, 9.5, .72), fov, roll)


def summer(k, n):
    s = new(); mats = [material(glow=3, coat=.25), material('clear', clear=True, rough=.08), ]; lot = Lot(mats); g = ground(tone=.13); lot.add(lot.lines('#e9e3d2'), np.eye(4), 'lines'); beyond(lot)
    w = s.world.node_tree; N, L = w.nodes, w.links; sky = N.new('ShaderNodeTexSky'); sky.sun_elevation = math.radians(17); sky.sun_rotation = math.radians(-31); sky.sun_disc = False; sky.air_density = 1.4; b = N['Background']; L.new(sky.outputs[0], b.inputs[0]); b.inputs[1].default_value = .2
    a, e = math.radians(-31), math.radians(17); d = Vector((math.sin(a) * math.cos(e), math.cos(a) * math.cos(e), math.sin(e))); light('SUN', d * 50, 17, '#ffbd78', (0, 0, 0), angle=.012)
    light('AREA', (3, -9, 6), 420, '#ffd9b0', (0, 4, 1), size=8)
    chase(); s.view_settings.view_transform = 'AgX'; s.view_settings.look = 'AgX - Medium High Contrast'; s.view_settings.exposure = .1; where('summer', lot); render('summer', k, n)


def storm(k, n):
    s = new(); mats = [material(glow=3, coat=.6, rough=.3), material('clear', clear=True, rough=.05)]; lot = Lot(mats, geese=False, paint='#e9b43a'); ground(True, .045); lot.add(lot.lines('#8f9698', (.25, 0, 0, 0)), np.eye(4), 'lines'); beyond(lot, sign=True)
    b = s.world.node_tree.nodes['Background']; b.inputs[0].default_value = (.03, .085, .12, 1); b.inputs[1].default_value = .55
    hot = material('hot', glow=1); T = hot.node_tree; T.nodes['Principled BSDF'].inputs['Emission Strength'].default_value = 1.7; [T.links.remove(l) for l in list(T.links) if l.to_socket.name == 'Emission Strength']
    boom = thing('fx_explosion_big'); lo, hi = boom.v.min(0), boom.v.max(0); f = 6.5 / (hi - lo).max(); boom.c = np.clip(boom.c * np.array([1, .5, .16]), 0, 1); put(mesh(boom, [hot, hot]), move(-9.6, 18.5, .2) @ size(f), 'boom')
    lot.add(thing('fx_smoke_dark'), move(-11, 20.5, 3.6) @ size(2.6), 'smoke'); lot.add(thing('car_sedan_white'), move(-6.4, 15.2, 4.3) @ rot('y', 38) @ rot('x', -64) @ rot('z', 30), 'flying')
    r = random.Random(2); bits = join([B(-.03, .03, -.03, .03, -.16, .16, '#ffb14a').at(move(-8.5 + r.gauss(0, 3.2), 17 + r.gauss(0, 2.6), abs(r.gauss(2.6, 2.2)) + .2) @ rot('x', r.uniform(0, 180)) @ rot('y', r.uniform(0, 180)) @ size(r.uniform(.2, .8))) for _ in range(170)]); put(mesh(bits, [hot, hot]), None, 'bits')
    light('POINT', (-7.6, 16.5, 3.2), 5200, '#ff7a26', shadow_soft_size=1.2)
    for x in (-(LANE + DEEP + .1), LANE + DEEP + .1):
        for y in (4.2, 18.9):
            for q in (-1.9, 1.9): light('SPOT', (x + q, y, 6.1), 1500, '#ffb066', (x + q * 1.5, y, 0), spot_size=2.4, spot_blend=.8, shadow_soft_size=.25)
    light('AREA', (9, 34, 13), 1900, '#4fd0ff', (0, 4, 1), size=12); light('AREA', (-6, -8, 7), 330, '#6fc4e8', (0, 3, 1), size=6)  # the cold light behind them, and a little from here
    lot.add(thing('aircraft_police', 'fly', .1), move(5.2, 33, 6.3) @ rot('z', 28) @ rot('x', 8) @ size(.85), 'heli'); light('SPOT', (4.6, 31.5, 6.4), 12000, '#eaf6ff', (.1, GOAL, .8), spot_size=.42, spot_blend=.35, shadow_soft_size=.1)
    for dy in (-.62, .62): light('SPOT', (2.7, GOAL + dy, .72), 900, '#fff2d0', (12, GOAL + dy * 1.6, .2), spot_size=1.1, spot_blend=.6, shadow_soft_size=.06)
    light('POINT', (.1, GOAL - .15, 1.45), 45, '#ffd9a0', shadow_soft_size=.2)
    camera((1.8, -8.5, 2.85), (.1, 9.5, 1.32), 53, -3); s.view_settings.view_transform = 'AgX'; s.view_settings.look = 'AgX - High Contrast'; s.view_settings.exposure = .35; where('storm', lot, {'heli': (4.6, 31.5, 6.4), 'boom': (-9.6, 18.5, 3)}); render('storm', k, n)


def flat(s, sun=2.6, sky=.75, rx=38, ry=-30):
    b = s.world.node_tree.nodes['Background']; b.inputs[0].default_value = (1, 1, 1, 1); b.inputs[1].default_value = sky; l = light('SUN', (0, 0, 20), sun, '#ffffff', angle=.02); l.rotation_euler = (math.radians(rx), math.radians(ry), 0)

def flyer(k, n):
    s = new(); mats = [material(glow=1, coat=.5, rough=.35, nometal=True), material('clear', rough=.1)]; paints = ['#2f8fd8', '#f4f1ea', '#e85d9a', '#3aa655', '#3b3f52', '#cfd4da', '#f08a2c', '#e6462e', '#59bfe0']
    lot = Lot(mats, True, paint='#19a7a0', wood='#8a5a34', seat='#f2e4c4', big=1.45, grow=1.3, rows=2, paints=paints, last=7); lot.add(lot.lines('#ffffff'), np.eye(4), 'lines'); flat(s); s.render.film_transparent = True
    camera((1.2, -10.6, 14), (.35, 9.3, 0), 69); w = where('flyer', lot); names = passes('flyer', k, n); json.dump(names, open(os.path.join(OUT, 'flyer_names.json'), 'w'))

def card(k, n):
    s = new(); mats = [material(glow=1, rough=.9, nometal=True), material('clear', rough=.9)]
    lot = Lot(mats, True, paint='#ffffff', wood=None, seat='#cccccc', big=1.25, grow=1.45, rows=2, first=-2, paints=['#e9eef2'], last=6); lot.add(lot.lines('#ffffff'), np.eye(4), 'lines'); flat(s, 2.6, .6, 36, 32)
    lot.add(join([B(-10, 10, -13, -4.4, 0, 3.6, '#dfe6ea'), B(-10.2, 10.2, -13.2, -4.2, 3.6, 3.9, '#f4f7f8'), B(-9.7, 9.7, -12.7, -4.7, 3.89, 3.92, '#dfe6ea'), B(-2.4, 2.4, -4.4, -3.2, 2.5, 2.75, '#f28c28')]), None, 'store'); lot.add(thing('street_ac_unit'), move(5.4, -7, 3.9) @ size(1.5), 'store'); lot.add(thing('street_ac_unit'), move(7.7, -7, 3.9) @ size(1.5), 'store')
    s.render.film_transparent = True; c = np.array([1.2, 9.6, 0]); a = math.radians(47); e = math.radians(36); d = np.array([math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)]); camera(tuple(c + d * 120), tuple(c), ortho=33); s.render.resolution_x, s.render.resolution_y = 3840, 2160
    q = {f'path{i}': p for i, p in enumerate([(0, -2.6, 0), (.75, 0, 0), (1.85, 3.0, 0), (.5, 6.4, 0), (-.5, 10.5, 0), (.7, 15.2, 0), (1.0, 19.5, 0), (.45, 22.0, 0)])}
    where('card', lot, {**q, 'store': (0, -8.5, 3.95), 'store_x': (4, -8.5, 3.95), 'store_y': (0, -4.5, 3.95), 'cones': (2.8, 4.7, .9), 'peel': (1.75, 7, .4), 'granny': (2.75, 13.3, 1.35)}); names = passes('card', k, n); json.dump(names, open(os.path.join(OUT, 'card_names.json'), 'w'))

def icons(k, n):
    """What you can throw, spill and press, one by one."""
    s = new(); m = [material(glow=1, coat=.6, rough=.35), material('clear', clear=True)]; b = s.world.node_tree.nodes['Background']; b.inputs[0].default_value = (1, 1, 1, 1); b.inputs[1].default_value = .7; s.render.film_transparent = True; light('AREA', (-2, -3, 3), 260, '#ffffff', (0, 0, 0), size=2)
    for i, (p, a) in enumerate(((thing('fruit_watermelon'), rot('z', 62) @ rot('x', 12)), (thing('protein_milk_carton'), rot('y', 12) @ rot('z', -28)), (fob(), rot('y', 32) @ rot('x', -8) @ rot('z', 18)))):
        c = (p.v.max(0) + p.v.min(0)) / 2; f = (.86 if i else 1.02) / np.linalg.norm(p.v.max(0) - p.v.min(0)); put(mesh(p, m), move(i, 0, 0) @ a @ size(f) @ move(*-c))
    camera((1, -20, 5), (1, 0, 0), ortho=3, res=(1500, 500)); s.view_settings.view_transform = 'Standard'; render('icons', k, n)


if __name__ == '__main__':
    a = sys.argv + ['.5', '16'][len(sys.argv) - 2:]; globals()[a[1]](float(a[2]), int(a[3]))
