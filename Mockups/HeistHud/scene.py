"""Four moments of Heist, rendered from the game's own models and lamps (Art/Heist), with nothing drawn over them:

    python3 scene.py cut|run|hunt|screens [scale, 1 = 1920 x 1080] [samples]    -> play/<name>.jpg
"""
import math, os, sys, time
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(HERE)), 'Art', 'Heist'))
os.environ.setdefault('HEIST_WORK', os.path.join(HERE, 'work'))
import bpy
from mathutils import Matrix, Vector
import kit, museum, props, people, bake
from kit import turn

THIEF, GUARD = '#ff5a4d', '#4d9bff'
JEWEL = (12.4, 0.9)  # where the thief cuts the crown out: seen by them, and by the camera in the corner


def dye(model, colour):
    c = kit.rgb(colour)
    for (part, mat), b in model.bins.items():
        if mat != 'Glow':
            b['c'] = [tuple(v * (1 - q[3]) + v * w * q[3] for v, w in zip(q[:3], c)) + (1.0,) for q in b['c']]
    return model


def put(model, M, glow=None):
    root, made = model.objects()
    root.matrix_world = M
    return made


def eye(x, z, tall, yaw, pitch):
    """Where somebody's head is: ahead is -y, their right is -x, as in the models."""
    return Matrix.Translation(museum.spot(x, z, tall)) @ turn(z=-yaw) @ turn(x=pitch)


def hand(E, model, colour, at, rot):
    M = E @ Matrix.Translation((-at[0], -at[2], at[1])) @ turn(z=-rot[1]) @ turn(x=rot[0]) @ turn(y=rot[2])
    return put(dye(model, colour), M)


def person(make, colour, x, z, yaw, pose):
    model, skel = make()
    rig, _ = people.rig(dye(model, colour), skel, make.__name__)
    rig.matrix_world = museum.standing(x, z, pose.pop('up', 0), yaw)
    bpy.context.view_layer.update()
    for n in skel:  # parents come first
        if n not in pose:
            continue
        b = rig.pose.bones[n]
        h = b.matrix.translation.copy()
        b.matrix = Matrix.Translation(h) @ turn(*pose[n]) @ Matrix.Translation(-h) @ b.matrix
        bpy.context.view_layer.update()
    return rig


CROUCH = dict(up=-0.22, Hips=(0, 0, 0), Spine=(22, 0, 0), Head=(-14, 0, 0), LegL=(-62, 0, 0), ShinL=(96, 0, 0), FootL=(-30, 0, 0), LegR=(-30, 0, 0), ShinR=(80, 0, 0), FootR=(-38, 0, 0), ArmL=(-46, 0, 0), ForeL=(-40, 0, 0), ArmR=(-58, 0, 10), ForeR=(-34, 0, 0))
RUN = dict(up=-0.03, Spine=(14, 0, 0), Head=(-8, 0, 20), LegL=(-52, 0, 0), ShinL=(62, 0, 0), LegR=(34, 0, 0), ShinR=(58, 0, 0), FootR=(20, 0, 0), ArmL=(48, 0, 0), ForeL=(-80, 0, 0), ArmR=(-42, 0, 0), ForeR=(-84, 0, 0))


def lamp(kind, at, way, power, colour, size=0.03, cone=50, blend=0.5):
    l = bpy.data.lights.new('x', kind); l.energy, l.color, l.shadow_soft_size = power, colour, size
    if kind == 'SPOT':
        l.spot_size, l.spot_blend = math.radians(cone), blend
    o = bpy.data.objects.new('x', l); o.location = at
    o.visible_transmission = o.visible_glossy = False  # or it hangs in the glass as a white ball
    o.rotation_euler = Vector(way).to_track_quat('-Z', 'Y').to_euler(); bpy.context.scene.collection.objects.link(o)


def glow(obs, colour, strength):
    for o in obs:
        if o.data.materials and o.data.materials[0].name.startswith('Glow'):
            m = bpy.data.materials.new('Lit'); m.use_nodes = True
            b = m.node_tree.nodes['Principled BSDF']; b.inputs['Emission Color'].default_value = (*colour, 1); b.inputs['Emission Strength'].default_value = strength
            o.data.materials[0] = m


def furnish(cut=None):
    """What moves in the game, and so isn't part of the museum."""
    for i, (x, z) in enumerate(museum.PLAN['cases']):
        put(props.Glass(), museum.standing(x, z)); put(props.LOOT[i](), museum.standing(x, z, 1.0, {4: 129 + 180, 6: 200}.get(i, 180)))
    for x, z, face in ((0, -16, 0), (-21, -11.5, 90), (21, 3.6, 270), (-3.2, 16, 180)):
        a = math.radians(face)
        glow(put(props.Exit(), museum.standing(x + math.sin(a) * 0.2, z + math.cos(a) * 0.2, 0, face)), (0.1, 1, 0.35), 5)
        if ALARM:
            lamp('POINT', museum.spot(x + math.sin(a) * 1.1, z + math.cos(a) * 1.1, 2.4), (0, 0, -1), 40, (0.25, 1, 0.45), 0.1)
    for x, z, face in ((-6.5, -6.5, 235), (20.5, -6.5, 225), (-20.5, 5.5, 125), (20.5, -5.5, 308), (-6.5, 6.5, 305), (-5.5, 15.5, 135), (6.5, 15.5, 125)):
        glow(put(props.Watcher(), museum.standing(x, z, 3.4, face) @ turn(x=22)), (1, 0.05, 0.03), 14)


name = sys.argv[1]
k = float(sys.argv[2]) if len(sys.argv) > 2 else 1
samples = int(sys.argv[3]) if len(sys.argv) > 3 else 48
ALARM = name == 'run'
t = time.time()
kit.clear()
for m in museum.Museum():
    m.objects()
furnish()
bake.lights(['moon', 'lamp'])
if ALARM:  # as in the game: the lamps go down, and what turns is red
    lamps = list(bpy.data.lights)
    for l in lamps:
        if l.type != 'SUN' and l.name.startswith('L'):
            l.energy *= 0.3
    bake.lights(['alarm'])
    for l in bpy.data.lights:
        if l not in lamps:
            l.color, l.energy = (1, 0.07, 0.04), l.energy * 3.4

exposure, tint = 0.6, None
if name == 'cut':
    E, fov = eye(*JEWEL, 1.62, 129, 11), 64
    hand(E, people.HandCutter(), THIEF, (0.17, -0.13, 0.8), (0, 0, 0)); hand(E, props.Cutter(), THIEF, (0.17, -0.13, 0.8), (0, 0, 0))
    hand(E, people.HandFree(), THIEF, (-0.3, -0.2, 0.5), (-42, 16, 8))
    lamp('POINT', E @ Vector((-0.28, -0.8, -0.1)), (0, 0, -1), 0.5, (1, 0.6, 0.25), 0.01)
    lamp('POINT', museum.spot(13.2, 0.25, 1.78), (0, 0, -1), 5, (1, 0.84, 0.58), 0.03)
    lamp('SPOT', museum.spot(18.6, -3.6, 2.6), museum.spot(20.5, -5.5, 3.4) - museum.spot(18.6, -3.6, 2.6), 60, (0.7, 0.8, 1), 0.1, 40)
    exposure = 1.2
    lamp('POINT', museum.spot(16.5, -1.5, 3.2), (0, 0, -1), 60, (0.5, 0.6, 1), 0.4)
elif name == 'run':
    E, fov = eye(3.0, -9.4, 1.58, 204, 1), 80
    hand(E, people.HandCutter(), THIEF, (0.25, -0.27, 0.44), (-24, -14, 0)); hand(E, props.Cutter(), THIEF, (0.25, -0.27, 0.44), (-24, -14, 0))
    hand(E, people.HandFree(), THIEF, (-0.27, -0.3, 0.42), (-18, 16, 8))
    exposure = 0.5
elif name == 'hunt':
    E, fov = eye(-3.2, 7.4, 1.7, 68, 3), 74
    hand(E, people.HandTorch(), GUARD, (-0.25, -0.21, 0.46), (-3, 4, 0)); hand(E, props.Torch(), GUARD, (-0.25, -0.21, 0.46), (-3, 4, 0))
    hand(E, people.HandPistol(), GUARD, (0.23, -0.22, 0.47), (-2, -3, 0)); hand(E, props.Pistol(), GUARD, (0.23, -0.22, 0.47), (-2, -3, 0))
    person(people.Thief, THIEF, 1.7, 8.55, 80, dict(RUN))
    lamp('SPOT', E @ Vector((0.16, -0.5, -0.2)), E.to_3x3() @ Vector((0, -1, -0.03)), 1500, (1, 0.93, 0.8), 0.02, 40, 0.8)
elif name == 'screens':
    E, fov = eye(20.3, -5.35, 3.4, 312, 24), 62
    person(people.Thief, THIEF, 15.6, -1.0, 60, dict(CROUCH))
    lamp('POINT', museum.spot(16.8, -1.8, 3.6), (0, 0, -1), 90, (1, 1, 1), 0.5)
    for o in bpy.data.objects:
        if o.name.startswith(('Head', 'Light', 'Mount')) and o.parent and (o.parent.matrix_world.translation - museum.spot(20.5, -5.5, 3.4)).length < 0.3:
            o.hide_render = True
    exposure = 1.7

cam = bpy.data.objects.new('eye', bpy.data.cameras.new('eye')); bpy.context.scene.collection.objects.link(cam)
cam.data.sensor_fit, cam.data.angle, cam.data.clip_start = 'VERTICAL', math.radians(fov), 0.02
cam.data.sensor_height = 24; cam.data.angle_y = math.radians(fov)
cam.matrix_world = E @ Matrix.Rotation(math.pi, 4, 'Z') @ Matrix.Rotation(math.pi / 2, 4, 'X')
from bpy_extras.object_utils import world_to_camera_view as see
bpy.context.scene.render.resolution_x, bpy.context.scene.render.resolution_y = 1920, 1080
bpy.context.view_layer.update()
marks = {'front': (0, -16, 2.3), 'dock': (-21, -11.5, 2.3), 'east': (21, 3.6, 2.3), 'north': (-3.2, 16, 2.3), 'astrolabe': (3.8, 13.6, 1.3), 'watcher': (20.5, -5.5, 3.4), 'crown': (13.5, 0, 1.3), 'thief hunted, feet': (1.7, 8.55, 0), 'thief hunted, head': (1.7, 8.55, 1.75), 'thief filmed, feet': (15.6, -1.0, 0), 'thief filmed, head': (15.6, -1.0, 1.2)}
for n, (x, z, y) in marks.items():
    p = see(bpy.context.scene, cam, museum.spot(x, z, y)); print('mark', n, round(p.x * 1920), round((1 - p.y) * 1080), 'ahead' if p.z > 0 else 'behind')
os.makedirs(os.path.join(HERE, 'play'), exist_ok=True); os.makedirs(kit.WORK, exist_ok=True)
png = os.path.join(kit.WORK, name + '.png')
kit.render(png, cam, (int(1920 * k), int(1080 * k)), samples, (0.012, 0.016, 0.03), exposure)
bpy.context.scene.render.image_settings.file_format = 'PNG'
if not os.path.exists(png):
    bpy.ops.render.render(write_still=True)
from PIL import Image
Image.open(png).convert('RGB').resize((1920, 1080), Image.LANCZOS).save(os.path.join(HERE, 'play', name + '.jpg'), quality=88)
print(name, f'{time.time() - t:.0f}s', flush=True)
