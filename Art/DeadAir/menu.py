"""The menu's picture: an old monitor, and who the dot on it stands for coming up behind it. Three layers from one eye,
which Core/GameArt.cs moves a little against each other; the dot itself is drawn there.

    python3 menu.py            Menu0.png (the corridor), Menu1.png (the intruder), Menu2.png (the monitor)
    python3 menu.py quick      smaller and rougher, into work/

screen.png is what CrtPicture.cs draws before anybody has been found.
"""
import sys
from base import *
from mathutils import Quaternion
import crew, props, ship

SIZE = 1024  # a square, 330 x 330 on the canvas of GameArt.cs, with (0, 0) in its middle
# A moment of the walk, as DeadAirPeople.cs has it: every bone's place and turn (w, x, y, z), in Unity's axes.
BONES = 'Hips Spine Chest Neck Head ArmL ForeL HandL ArmR ForeR HandR LegL ShinL FootL LegR ShinR FootR'.split()
POSE = [
    (0.0, 0.955, -0.01, 0.999, 0.028, -0.034, 0.001), (0.0, 1.055, -0.004, 0.998, 0.063, -0.005, 0.002), (-0.001, 1.244, 0.019, 0.995, 0.09, 0.029, 0.003),
    (-0.002, 1.472, 0.051, 0.997, 0.077, 0.029, 0.004), (-0.001, 1.568, 0.086, 0.997, 0.066, 0.029, 0.004), (-0.201, 1.419, 0.058, 0.976, -0.168, 0.048, 0.131),
    (-0.241, 1.147, 0.146, 0.732, -0.667, -0.03, 0.136), (-0.297, 1.137, 0.393, 0.732, -0.667, -0.03, 0.136), (0.198, 1.424, 0.036, 0.93, 0.341, 0.071, -0.119),
    (0.237, 1.216, -0.162, 0.967, -0.213, 0.124, -0.062), (0.316, 1.001, -0.054, 0.967, -0.213, 0.124, -0.062), (-0.105, 0.925, -0.019, 0.973, 0.229, -0.033, 0.008),
    (-0.105, 0.516, -0.206, 0.849, 0.527, -0.029, 0.018), (-0.085, 0.366, -0.589, 0.91, 0.413, -0.031, 0.014), (0.105, 0.925, -0.005, 0.966, -0.256, -0.032, -0.009),
    (0.102, 0.542, 0.232, 0.991, -0.129, -0.033, -0.004), (0.103, 0.137, 0.303, 0.993, -0.114, -0.033, -0.004)]
C = Matrix(((-1, 0, 0), (0, 0, 1), (0, -1, 0)))  # Blender's axes to Unity's
WITHOUT = C.inverted()
EYE = 8.0  # how far along the spine


def stage(at, facing, objs):
    for o in objs: o.matrix_world = standing(at[0], at[2], at[1], facing) @ o.matrix_world
    return objs


def intruder(at, facing):
    model, skel = crew.Boarder()
    rig, objs = crew.rig(model, skel, 'Boarder')
    for n, (x, y, z, *q) in zip(BONES, POSE):
        b = rig.pose.bones[n]
        b.matrix = Matrix.Translation(WITHOUT @ Vector((x, y, z))) @ ((WITHOUT @ Quaternion(q).to_matrix() @ C) @ b.bone.matrix_local.to_3x3()).to_4x4()
        bpy.context.view_layer.update()
    rig.matrix_world = standing(at[0], at[2], at[1], facing) @ rig.matrix_world
    return objs


def light(kind, at, aim, watts, size, color, spread=None):
    d = bpy.data.lights.new('L', kind); d.energy, d.color = watts, color
    if kind == 'AREA': d.size = size
    else: d.shadow_soft_size = size
    if spread: d.spot_size = math.radians(spread); d.spot_blend = 0.6
    o = bpy.data.objects.new('L', d); o.location = at; o.rotation_euler = (aim - at).to_track_quat('-Z', 'Y').to_euler(); o.visible_camera = False
    bpy.context.scene.collection.objects.link(o)


def menu(size=SIZE, samples=32, out=OUT):
    from PIL import Image
    kit.clear()
    sc = bpy.context.scene
    room = [o for m in ship.Ship({1, 2}) for o in m.objects()[1]]
    for which, kind, p, d, power, wide, cone in ship.LIGHTS:
        if which != 'lamp' or p.x > -0.1: continue
        light(kind, p, p + Vector(d), power * (0.55 if -p.x < EYE - 2.5 else 0.05), wide, (0.72, 0.86, 1))
    body = intruder((EYE - 2.15, 0, 0.16), 90)
    screen = bpy.data.images.load(os.path.join(HERE, 'screen.png'))
    desk = stage((EYE - 1.17, 1.04, 0.0), 90, props.Crt().objects()[1]) + stage((EYE - 0.80, 0.70, 0.02), 90, props.Keyboard().objects()[1])
    m = Model('Desk'); m.box((0, 0.35, 0.67), (1.9, 1.3, 0.05), 'Paint', '#0b0d0e', 0.01, 2); desk += stage((EYE - 1.17, 0, 0), 90, m.objects()[1])
    glass = bpy.data.materials['Screen']; n, l = glass.node_tree.nodes, glass.node_tree.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    t = n.new('ShaderNodeTexImage'); t.image = screen; t.interpolation = 'Cubic'
    tint = n.new('ShaderNodeMix'); tint.data_type = 'RGBA'; tint.inputs['A'].default_value, tint.inputs['B'].default_value = (0.002, 0.016, 0.006, 1), (0.10, 1, 0.26, 1)
    l.new(t.outputs['Color'], tint.inputs['Factor']); l.new(tint.outputs['Result'], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 2.6
    # Red from the alarm behind them and to one side, a little cold light from the front, and the screen on the desk.
    chest = spot(EYE - 2.15, 0, 1.4)
    light('AREA', spot(EYE - 4.2, 1.3, 2.3), chest, 66, 0.35, (1, 0.08, 0.035)); light('AREA', spot(EYE - 3.4, -1.3, 2.2), chest, 45, 0.35, (1, 0.12, 0.05))
    light('AREA', spot(EYE + 0.4, -1.1, 2.2), chest, 15, 0.9, (0.55, 0.80, 1)); light('AREA', spot(EYE - 0.1, 0.9, 1.9), spot(EYE - 1.1, 0, 1.0), 6, 0.7, (1, 0.62, 0.36))
    light('AREA', spot(EYE - 0.95, 0, 1.04), spot(EYE, 0, 0.6), 3.2, 0.35, (0.25, 1, 0.45))
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam)
    cam.data.lens, cam.data.sensor_width, cam.data.clip_start = 35, 36, 0.05
    cam.location = spot(EYE, 0, 1.25); cam.rotation_euler = Vector((1, 0, 0)).to_track_quat('-Z', 'Y').to_euler()
    every = room + body + desk

    def shot(name, seen, there, clear, exposure=0.5):
        for o in every: o.visible_camera = o in seen; o.hide_render = o not in there
        sc.render.film_transparent = clear
        sc.render.image_settings.color_mode = 'RGBA' if clear else 'RGB'
        kit.render(os.path.join(out, name + '.png'), cam, (size, size), samples, (0.002, 0.003, 0.005), exposure)
        im = Image.open(os.path.join(out, name + '.png')); im.load(); im.save(os.path.join(out, name + '.png'), optimize=True)
        print(name, flush=True)
    shot('Menu0', room, room, False)
    shot('Menu1', body, room + body, True)
    shot('Menu2', desk, room + desk, True)


if __name__ == '__main__':
    if 'quick' in sys.argv: menu(512, 12, WORK)
    else: menu()
