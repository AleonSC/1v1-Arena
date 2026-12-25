"""The picture on the menu, in three layers seen from one eye: the dish and the crowd (Menu0), the two beasts (Menu1) and the
two blades meeting under them (Menu2). Core/GameArt.cs lays them over each other, lets them sway, and adds the sparks.

    python3 menu.py          Menu0-2.png
    python3 menu.py quick    small ones, in the work folder

The beasts need Model-Storage, as in export.py.
"""
from base import *
import beasts, blades, stage
from bpy_extras.object_utils import world_to_camera_view

MENU = 1024  # a square, 330 x 330 on the canvas of Core/GameArt.cs, with (0, 0) in its middle; 300 x 240 of it is always seen
RED, BLUE = '#ff5c52', '#479eff'


def floor(ob):
    """RipBowl.shader paints it in the game; this is the same drawing, near enough."""
    n, wide = 2048, 4.4
    y, x = np.mgrid[0:n, 0:n]
    x, y = (x + 0.5) / n * 2 * wide - wide, (y + 0.5) / n * 2 * wide - wide
    r, turn, px = np.hypot(x, y), np.arctan2(-y, -x), 2 * wide / n
    step = lambda a, b, v: (lambda t: t * t * (3 - 2 * t))(np.clip((v - a) / (b - a), 0, 1))[..., None]
    line = lambda where, half: step(half + px, half - px, np.abs(r - where))
    mix = lambda a, b, t: a * (1 - t) + b * t
    vane = np.abs((turn * 12 / math.tau + r * 0.62) % 1 - 0.5) * 2
    c = mix(np.array((0.03, 0.045, 0.09)), np.array((0.075, 0.115, 0.21)), step(0.48, 0.52, vane))
    c = mix(np.array((0.02, 0.028, 0.05)), c, step(1.05 - px, 1.05 + px, r))
    c = mix(c, np.array((0.12, 0.14, 0.19)), step(3.15 - px, 3.15 + px, r))
    c = mix(c, np.array((0.75, 0.84, 1.0)), np.clip(line(1.05, 0.035) + line(3.15, 0.05) + line(2.18, 0.012) * 0.7, 0, 1))
    star = np.cos(turn * 3 - math.pi / 2) * 0.5 + 0.5
    c = mix(c, np.array((0.9, 0.48, 0.12)), step(px * 1.5, -px * 1.5, r - (0.24 + 0.56 * star ** 5)) * (1 - step(0.13 + px, 0.13 - px, r)))
    gap = np.abs(((turn - math.pi / 2) * 3 / math.tau + 0.5) % 1 - 0.5) * 120
    stripe = np.abs(((turn * 4.3 + r * 0.5) * 1.6) % 1 - 0.5) * 2
    c = mix(c, mix(np.array((0.02, 0.02, 0.03)), np.array((0.95, 0.4, 0.05)), step(0.46, 0.54, stripe)), step(16.6, 15.8, gap) * step(3.62 - px, 3.62 + px, r))
    im = bpy.data.images.new('floor', n, n, float_buffer=True)
    im.colorspace_settings.name = 'Linear Rec.709'
    im.pixels.foreach_set(np.concatenate([c, np.ones((n, n, 1))], 2).astype(np.float32).ravel())
    m = bpy.data.materials.new('floor'); m.use_nodes = True
    nt = m.node_tree; b = nt.nodes['Principled BSDF']
    pos, fit, tex = nt.nodes.new('ShaderNodeNewGeometry'), nt.nodes.new('ShaderNodeMapping'), nt.nodes.new('ShaderNodeTexImage')
    fit.inputs['Scale'].default_value, fit.inputs['Location'].default_value = (0.5 / wide,) * 3, (0.5, 0.5, 0)
    tex.image = im
    nt.links.new(pos.outputs['Position'], fit.inputs['Vector']); nt.links.new(fit.outputs['Vector'], tex.inputs['Vector'])
    nt.links.new(tex.outputs['Color'], b.inputs['Base Color'])
    b.inputs['Metallic'].default_value, b.inputs['Roughness'].default_value = 0.35, 0.3
    ob.data.materials.clear(); ob.data.materials.append(m)


def spirit(name, moment, m):
    """A beast, made of its own light: brightest round its edge, as RipBeast.shader has it."""
    ob = beasts.make(name)
    beasts.posed(ob, moment)
    ob.matrix_world = m
    for p in ob.data.polygons:
        p.use_smooth = True
    s = bpy.data.materials.new(name); s.use_nodes = True
    nt = s.node_tree; n, l = nt.nodes, nt.links
    n.clear()
    col, rim, up, tint, light, thin, both, out = (n.new('ShaderNode' + k) for k in ('VertexColor', 'LayerWeight', 'Math', 'Mix', 'Emission', 'BsdfTransparent', 'MixShader', 'OutputMaterial'))
    col.layer_name = 'Col'; rim.inputs['Blend'].default_value = 0.42
    up.operation = 'MULTIPLY_ADD'; up.inputs[1].default_value, up.inputs[2].default_value = 2.4, 0.42
    tint.data_type = 'RGBA'; tint.inputs['B'].default_value = (*(v ** 2.2 for v in rgb(BEASTS[name][3])), 1)
    l.new(rim.outputs['Facing'], tint.inputs['Factor']); l.new(col.outputs['Color'], tint.inputs['A'])
    l.new(tint.outputs['Result'], light.inputs['Color']); l.new(rim.outputs['Facing'], up.inputs[0]); l.new(up.outputs[0], light.inputs['Strength'])
    both.inputs[0].default_value = 1.0  # what lies behind would show each part through the next
    l.new(thin.outputs[0], both.inputs[1]); l.new(light.outputs[0], both.inputs[2]); l.new(both.outputs[0], out.inputs['Surface'])
    ob.data.materials.clear(); ob.data.materials.append(s)
    return [ob]


def blade(parts, color, m, way_round):
    """All its parts on one axle, turning while the picture is taken."""
    PLAYER['now'] = color
    axle = bpy.data.objects.new('axle', None); bpy.context.scene.collection.objects.link(axle)
    hold = bpy.data.objects.new('hold', None); bpy.context.scene.collection.objects.link(hold)
    hold.matrix_world = m; axle.parent = hold
    objs = []
    for part in parts:
        p = {**blades.LAYERS, **blades.RINGS, **blades.TIPS}[part](); p.hollow()
        root, made = p.objects(); root.parent = axle; objs += made
    axle.rotation_euler = (0, 0, 0.3); axle.keyframe_insert('rotation_euler', frame=0)
    axle.rotation_euler = (0, 0, 0.3 + math.radians(56) * way_round); axle.keyframe_insert('rotation_euler', frame=2)
    return objs


def lamp(p, to, size, energy, color):
    L = bpy.data.lights.new('l', 'AREA'); L.energy, L.size, L.color = energy, size, color
    o = bpy.data.objects.new('l', L); o.location = p
    o.rotation_euler = (Vector(to) - Vector(p)).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.collection.objects.link(o)
    return o


def shoot(path, cam, size, samples, exposure, sky):
    sc = bpy.context.scene
    sc.render.engine, sc.cycles.samples, sc.cycles.use_denoising, sc.cycles.max_bounces = 'CYCLES', samples, True, 5
    sc.view_settings.view_transform, sc.view_settings.look, sc.view_settings.exposure = 'Standard', 'None', exposure
    if sc.world is None: sc.world = bpy.data.worlds.new('w')
    sc.world.use_nodes = True
    sc.world.node_tree.nodes['Background'].inputs[0].default_value = (*sky, 1)
    sc.render.filepath, sc.render.image_settings.file_format = path, 'PNG'
    sc.render.image_settings.color_mode = 'RGBA' if sc.render.film_transparent else 'RGB'
    bpy.ops.render.render(write_still=True)


def picture(size=MENU, samples=64):
    kit.clear()
    sc = bpy.context.scene
    PLAYER['now'] = '#dfe6f0'
    back = []
    for n, make in stage.STAGE.items():
        p = make()
        if n != 'Crowd': p.hollow(strong=0.6, reach=1.3, rays=12)
        back += p.objects()[1]
    floor(next(o for o in back if o.name.startswith('Bowl')))
    lean = 13
    red = blade(('Phoenix', 'Saw', 'Flat'), RED, Matrix.Translation((-0.66, 0, 0.07)) @ kit.turn(6, lean, 0), 1)
    blue = blade(('Mammoth', 'Iron', 'Round'), BLUE, Matrix.Translation((0.66, 0.05, 0.07)) @ kit.turn(6, -lean, 0), -1)
    # Each one's front looks along -y: turned so that they face each other, and a little to the eye
    bird = spirit('Phoenix', 1.9, Matrix.Translation((-0.84, 0.75, 0.86)) @ kit.turn(-8, 0, 40) @ kit.scale(0.70))
    bull = spirit('Mammoth', 0.4, Matrix.Translation((0.86, 0.75, 0.70)) @ kit.turn(0, 0, -42) @ kit.scale(0.66))
    glows = [lamp((-1.0, 0.6, 1.9), (-0.6, 0, 0), 0.8, 60, (1, 0.42, 0.10)), lamp((1.0, 0.6, 1.9), (0.6, 0, 0), 0.8, 60, (0.35, 0.72, 1))]
    lamp((-2.2, -3.4, 4.2), (0, 0, 0.3), 1.6, 210, (1, 0.94, 0.86)); lamp((2.5, 4.5, 3.8), (0, 0, 0.2), 1.6, 170, (0.6, 0.78, 1)); lamp((0, -1, 7), (0, 0, 0), 2.5, 200, (1, 1, 1))
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam)
    cam.location = (0.0, -3.35, 1.55)
    cam.rotation_euler = (Vector((0, 0.3, 0.72)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    cam.data.angle = math.radians(50)
    sc.camera = cam
    sc.render.resolution_x = sc.render.resolution_y = size
    sc.frame_set(1)
    sc.render.use_motion_blur, sc.render.motion_blur_shutter = True, 0.6
    bpy.context.view_layer.update()
    for n, p in (('touch', (0, 0, 0.30)), ('red', (-0.66, 0, 0.35)), ('blue', (0.66, 0.05, 0.35)), ('bird', bird[0].matrix_world @ Vector((0, 0, 0.6))), ('bull', bull[0].matrix_world @ Vector((0, 0, 0.6)))):
        v = world_to_camera_view(sc, cam, Vector(p))
        print(f'{n} at {(v.x - 0.5) * 330:.0f}, {(0.5 - v.y) * 330:.0f}', flush=True)
    layers = [back, bird + bull, red + blue]
    for i in range(3):
        for j, k in enumerate(layers):
            for o in k: o.hide_render = j != i and not (i == 0 and j == 2)
        for o in red + blue: o.visible_camera = i == 2  # only their shadow on the floor
        sc.render.film_transparent = i > 0
        shoot(os.path.join(OUT if size == MENU else WORK, f'Menu{i}.png'), cam, size, samples, (-1.15, 0.0, -0.75)[i], (0.03, 0.04, 0.075) if i == 0 else (0.35, 0.4, 0.5))
        print('layer', i, flush=True)


if __name__ == '__main__':
    import time
    t = time.time()
    picture(*((360, 12) if 'quick' in sys.argv else ()))
    print(round(time.time() - t), 's')
