"""The picture on the menu, in three layers seen from one eye: the ground, far down between the clouds (Menu0), the two of them with one
parachute (Menu1), and what else is up there (Menu2). Core/GameArt.cs lays them over each other and makes them pull.

    dotnet run --project ../../Tools/DropPoses     their poses, first
    python3 menu.py          Menu0-2.png
    python3 menu.py quick    small ones, in the work folder
"""
import random
from kids import *

MENU = 1024  # a square, 330 x 330 on the canvas of Core/GameArt.cs, with (0, 0) in its middle; 300 x 240 of it is always seen


def shoot(path, samples, exposure, clear):
    sc = bpy.context.scene
    sc.render.engine, sc.cycles.samples, sc.cycles.use_denoising, sc.cycles.max_bounces = 'CYCLES', samples, True, 5
    sc.view_settings.view_transform, sc.view_settings.exposure = 'Standard', exposure
    sc.render.film_transparent = clear
    sc.render.filepath, sc.render.image_settings.file_format, sc.render.image_settings.color_mode = path, 'PNG', 'RGBA' if clear else 'RGB'
    bpy.ops.render.render(write_still=True)


def eye(at, to, angle):
    c = bpy.data.objects.new('eye', bpy.data.cameras.new('eye')); bpy.context.scene.collection.objects.link(c)
    c.location = at; c.rotation_euler = (Vector(to) - Vector(at)).to_track_quat('-Z', 'Y').to_euler(); c.data.angle = math.radians(angle); c.data.clip_end = 20000
    bpy.context.scene.camera = c
    return c


def model(name, where, **k):
    return [show(name, me, where @ own, [], **k) for _, me, own in fetch(os.path.join(OUT, name + '.fbx'), name)]


def sun(strength, color, way):
    L = bpy.data.lights.new('sun', 'SUN'); L.energy, L.color, L.angle = strength, color, 0.02
    o = bpy.data.objects.new('sun', L); o.rotation_euler = Vector(way).to_track_quat('-Z', 'Y').to_euler(); bpy.context.scene.collection.objects.link(o)


def sky(color, strength):
    w = bpy.data.worlds.new('w'); bpy.context.scene.world = w; w.use_nodes = True
    b = [n for n in w.node_tree.nodes if n.type == 'BACKGROUND'][0]; b.inputs[0].default_value, b.inputs[1].default_value = (*color, 1), strength


def ground(high):
    """Fields and woods from high up, with the air between: the further, the bluer."""
    m = bpy.data.materials.new('ground'); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; n.clear()
    pic, geo, cut, far, haze, air, mix, out = (n.new('ShaderNode' + t) for t in ('TexImage', 'NewGeometry', 'VectorMath', 'CameraData', 'Math', 'Emission', 'MixShader', 'OutputMaterial'))
    pic.image = bpy.data.images.load(os.path.join(OUT, 'Ground.jpg')); cut.operation = 'SCALE'; cut.inputs['Scale'].default_value = 1 / 2400
    l.new(geo.outputs['Position'], cut.inputs[0]); l.new(cut.outputs[0], pic.inputs[0])
    lit = n.new('ShaderNodeEmission'); lit.inputs[1].default_value = 1.05; l.new(pic.outputs[0], lit.inputs[0])
    haze.operation = 'MULTIPLY'; haze.use_clamp = True; haze.inputs[1].default_value = 1 / 16000; l.new(far.outputs['View Distance'], haze.inputs[0])
    air.inputs[0].default_value, air.inputs[1].default_value = (0.45, 0.70, 0.95, 1), 1
    l.new(haze.outputs[0], mix.inputs[0]); l.new(lit.outputs[0], mix.inputs[1]); l.new(air.outputs[0], mix.inputs[2]); l.new(mix.outputs[0], out.inputs[0])
    bpy.ops.mesh.primitive_plane_add(size=40000); o = bpy.context.object; o.data.materials.append(m); o.visible_shadow = False
    return o


def clouds(dice):
    m = bpy.data.materials.new('cloud'); m.use_nodes = True; b = [x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'][0]
    b.inputs['Base Color'].default_value = (0.95, 0.96, 1, 1); b.inputs['Roughness'].default_value = 1; b.inputs['Emission Color'].default_value = (0.55, 0.68, 0.9, 1); b.inputs['Emission Strength'].default_value = 0.10
    # Round the edges of the picture, where they don't stand in the way: how far to the right and up it, how far off, how wide.
    for x, y, far, wide in ((-0.92, 0.55, 900, 330), (0.95, 0.35, 1000, 380), (-0.95, -0.55, 700, 230), (0.80, -0.85, 650, 200), (-0.25, 0.90, 1500, 330), (0.40, 0.98, 1300, 260), (0.05, -1.05, 620, 150)):
        c = bpy.context.scene.camera; k = math.tan(c.data.angle / 2)
        mid = c.matrix_world @ Vector((x * k * far, y * k * far, -far)); size = wide * 0.5
        for i in range(34):
            a, r = dice.uniform(0, math.tau), dice.random() ** 0.6; s = size * (0.62 - 0.38 * r) * dice.uniform(0.6, 1)
            bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=3, radius=s, location=mid + Vector((math.cos(a) * r * size, math.sin(a) * r * size * 0.8, dice.uniform(-0.05, 0.32) * size * (1 - r))))
            o = bpy.context.object; o.data.materials.append(m); o.data.shade_smooth()


def below(size, samples):
    kit.clear(); sky((0.42, 0.66, 0.92), 0.55)
    eye((0, 0, 1900), (0, 900, 0), 62); bpy.context.view_layer.update()
    ground(1900); clouds(random.Random(5)); sun(2.7, (1, 0.93, 0.80), (0.45, 0.35, -1))
    bpy.context.scene.render.resolution_x = bpy.context.scene.render.resolution_y = size
    shoot(path(0, size), samples, 0.0, False)


def path(i, size):
    return os.path.join(OUT if size == MENU else WORK, f'Menu{i}.png')


def both(size, samples):
    """One end each, and neither lets go."""
    kit.clear(); stock.clear(); P = poses(); sky((0.62, 0.78, 1.0), 0.55)
    P['tug']['mouth'], P['tug2']['mouth'] = 'MouthGrit', 'MouthOh'; P['tug']['angry'] = True
    a, la = kid(0, P['tug'], move(-0.60, 0, 0) @ turn(0, 0, 78)); b, lb = kid(1, P['tug2'], move(0.60, 0, 0) @ turn(0, 0, -78))
    hold = sum((l[h].to_translation() for l in (la, lb) for h in ('HandL', 'HandR')), Vector()) / 4
    print('hands', [tuple(round(q, 2) for q in l[h].to_translation()) for l in (la, lb) for h in ('HandL', 'HandR')])
    two = a + b + model('Pack', move(*hold) @ turn(0, 0, 196) @ turn(-10, 0, 0) @ scale(1.3, 1.3, 1.3), smooth=0.55)
    rest = model('Goose', move(-1.02, -0.5, 0.80) @ turn(0, 0, 55) @ turn(18, 12, 0) @ scale(0.62, 0.62, 0.62)) + model('Goose', move(-0.52, 1.2, 1.18) @ turn(0, 0, 62) @ turn(10, -10, 0) @ scale(0.5, 0.5, 0.5))
    rest += model('Piano', move(1.42, 1.6, 1.02) @ turn(0, 0, -38) @ turn(22, 24, 0) @ scale(0.62, 0.62, 0.62), smooth=0.6)
    sun(3.6, (1, 0.94, 0.82), (0.55, 0.65, -1)); lamp((-3, -5, -1), (0, 0, 0.2), 4, 130, (0.75, 0.87, 1)); lamp((2.5, 3, 2.5), (0, 0, 0.3), 2, 260, (1, 0.9, 0.7))
    eye((0, -4.0, 1.10), (0, 0, 0.20), 38)
    bpy.context.scene.render.resolution_x = bpy.context.scene.render.resolution_y = size
    for i, k in ((1, two), (2, rest)):
        for o in two + rest: o.hide_render = o not in k
        shoot(path(i, size), samples, 0.1, True)


if __name__ == '__main__':
    size, samples = (400, 12) if 'quick' in sys.argv else (MENU, 48)
    below(size, samples); both(size, samples)
