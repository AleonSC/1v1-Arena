"""The menu's picture: three layers from one eye, which Core/GameArt.cs moves a little against each other.

    python3 menu.py            Menu0.png (the canal), Menu1.png (blue), Menu2.png (red): three minutes
    python3 menu.py quick      smaller and rougher, into work/
"""
import sys
from base import *
from look_sky import evening
import canal, people, skater
from mathutils import Quaternion

SIZE = 1024  # a square, 330 x 330 on the canvas of GameArt.cs, with (0, 0) in its middle
# Two moments of the stride, as SkaterPose.cs has them: every bone's place and turn (w, x, y, z), in Unity's axes. In the order of Bone in SkaterModel.cs.
BONES = 'Hips Spine Chest Neck Head ArmL ForeL HandL LegL ShinL FootL ArmR ForeR HandR LegR ShinR FootR'.split()
LEFT = [
    (-0.1, 0.709, -0.13, 0.965, 0.247, -0.001, -0.088), (-0.083, 0.795, -0.083, 0.941, 0.325, -0.064, -0.074), (-0.065, 0.941, 0.034, 0.906, 0.399, -0.126, -0.06),
    (-0.06, 1.101, 0.195, 0.968, 0.238, -0.077, -0.038), (-0.06, 1.18, 0.259, 0.997, 0.069, -0.025, -0.015), (-0.227, 1.1, 0.131, -0.853, 0.513, 0.086, -0.044),
    (-0.34, 0.948, 0.345, 0.467, -0.789, 0.074, 0.392), (-0.305, 1.078, 0.557, 0.467, -0.789, 0.074, 0.392), (-0.198, 0.7, -0.14, 0.925, -0.233, 0.019, -0.3),
    (-0.448, 0.396, 0.069, 0.91, 0.28, -0.15, -0.268), (-0.601, 0.13, -0.199, 0.915, 0.103, -0.271, -0.281), (0.103, 1.029, 0.193, 0.907, 0.359, -0.201, 0.09),
    (0.29, 0.849, 0.072, -0.926, -0.316, 0.204, -0.033), (0.405, 0.64, -0.004, -0.926, -0.316, 0.204, -0.033), (-0.011, 0.668, -0.148, 0.845, -0.528, -0.074, 0.049),
    (-0.001, 0.488, 0.259, 0.961, 0.265, 0, 0.084), (0.068, 0.164, 0.023, 1, 0, 0.007, -0.028)]
RIGHT = [
    (0.058, 0.714, -0.13, 0.966, 0.246, -0.01, 0.079), (0.042, 0.8, -0.083, 0.942, 0.324, 0.052, 0.064), (0.026, 0.947, 0.033, 0.909, 0.399, 0.114, 0.047),
    (0.025, 1.108, 0.194, 0.968, 0.237, 0.073, 0.037), (0.024, 1.186, 0.257, 0.997, 0.068, 0.029, 0.025), (-0.141, 1.04, 0.19, 0.915, 0.352, 0.181, -0.078),
    (-0.32, 0.856, 0.064, -0.935, -0.303, -0.185, 0.018), (-0.427, 0.642, -0.012, -0.935, -0.303, -0.185, 0.018), (-0.031, 0.674, -0.15, 0.85, -0.524, 0.048, -0.037),
    (-0.046, 0.489, 0.255, 0.961, 0.269, -0.009, -0.056), (-0.092, 0.164, 0.015, 1, 0, -0.016, -0.002), (0.192, 1.101, 0.132, -0.86, 0.503, -0.071, 0.056),
    (0.296, 0.944, 0.347, 0.478, -0.777, -0.077, -0.402), (0.255, 1.068, 0.561, 0.478, -0.777, -0.077, -0.402), (0.156, 0.702, -0.139, 0.931, -0.09, -0.062, 0.347),
    (0.445, 0.382, -0.029, 0.844, 0.397, 0.135, 0.334), (0.617, 0.218, -0.36, 0.925, 0.234, 0.209, 0.213)]
S = 551.0  # where on the canal
C = Matrix(((-1, 0, 0), (0, 0, 1), (0, -1, 0)))  # Blender's axes to Unity's
WITHOUT = C.inverted()


def pose(rig, moment):
    for n, (x, y, z, *q) in zip(BONES, moment):
        b = rig.pose.bones[n]
        turn = WITHOUT @ Quaternion(q).to_matrix() @ C
        b.matrix = Matrix.Translation(WITHOUT @ Vector((x, y, z))) @ (turn @ b.bone.matrix_local.to_3x3()).to_4x4()
        bpy.context.view_layer.update()


def racer(moment, number, team, s, x, face):
    """A skater as they are drawn, and once more upside down, for the ice."""
    m, sk = skater.Skater()
    rig, objs = people.rig(m, sk, number)
    pose(rig, moment)
    rig.matrix_world = stand(s, x, 0, face)
    bpy.context.view_layer.update()
    graph = bpy.context.evaluated_depsgraph_get()
    out = [[], []]
    for o in objs:
        if o.name.startswith('Body_') and o.name.split('_')[1][:3] in ('One', 'Two') and o.name.split('_')[1][:3] != number: continue
        for k in range(2):
            c = bpy.data.objects.new(number, bpy.data.meshes.new_from_object(o.evaluated_get(graph)))
            c.matrix_world = (Matrix.Diagonal((1, 1, -1, 1)) if k else Matrix.Identity(4)) @ o.matrix_world
            bpy.context.scene.collection.objects.link(c); out[k].append(c)
            for i, slot in enumerate(c.data.materials):
                mat = slot.copy(); c.data.materials[i] = mat
                for n in mat.node_tree.nodes:
                    if n.type == 'MIX' and n.blend_type == 'MULTIPLY': n.inputs['B'].default_value = (*team, 1)
    for o in objs: bpy.data.objects.remove(o)
    return out


def glass():
    """Black ice, as SkateIce.shader has it."""
    m = bpy.data.materials.new('Black ice'); m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    t = n.new('ShaderNodeTexImage'); t.image = image('Ice', False)
    uv, by, part = n.new('ShaderNodeTexCoord'), n.new('ShaderNodeVectorMath'), n.new('ShaderNodeSeparateColor')
    by.operation = 'SCALE'; by.inputs['Scale'].default_value = 1 / 7
    l.new(uv.outputs['Object'], by.inputs[0]); l.new(by.outputs[0], t.inputs[0]); l.new(t.outputs['Color'], part.inputs[0])
    white = n.new('ShaderNodeMath'); white.operation, white.use_clamp = 'MULTIPLY_ADD', True
    l.new(part.outputs[0], white.inputs[0]); white.inputs[1].default_value = 0.7; l.new(part.outputs[1], white.inputs[2])
    mix = n.new('ShaderNodeMix'); mix.data_type = 'RGBA'; l.new(white.outputs[0], mix.inputs['Factor'])
    mix.inputs['A'].default_value, mix.inputs['B'].default_value = (0.012, 0.03, 0.045, 1), (0.7, 0.8, 0.9, 1)
    l.new(mix.outputs['Result'], b.inputs['Base Color'])
    rough = n.new('ShaderNodeMath'); rough.operation = 'MULTIPLY_ADD'; l.new(white.outputs[0], rough.inputs[0]); rough.inputs[1].default_value, rough.inputs[2].default_value = 0.5, 0.05
    l.new(rough.outputs[0], b.inputs['Roughness'])
    return m


def lamp(at, aim, watts, size, color):
    d = bpy.data.lights.new('L', 'AREA'); d.energy, d.size, d.color = watts, size, color
    o = bpy.data.objects.new('L', d); o.location = at; o.rotation_euler = (aim - at).to_track_quat('-Z', 'Y').to_euler()
    o.visible_glossy = False  # not in the ice
    bpy.context.scene.collection.objects.link(o)


def menu(size=SIZE, samples=40, out=OUT):
    from PIL import Image
    kit.clear()
    sc = bpy.context.scene
    m = canal.Canal()
    near = {canal.part(S + d) for d in range(-190, 20, 20)}
    m.bins = {k: v for k, v in m.bins.items() if k[0] in near}
    m.objects()
    me = bpy.data.meshes.new('ice'); q = [spot(s, x) for s in np.arange(S - 200, S + 12, 4) for x in (-5.2, 5.2)]
    me.from_pydata(q, [], [(i, i + 1, i + 3, i + 2) for i in range(0, len(q) - 2, 2)]); me.materials.append(glass())
    sc.collection.objects.link(bpy.data.objects.new('ice', me))
    room = [o for o in bpy.data.objects if o.type == 'MESH']
    evening(sc, 0.9)
    for p, k in canal.lamps:
        if (p - spot(S - 40, 0)).length > 90: continue
        l = bpy.data.lights.new('L', 'POINT'); l.energy, l.shadow_soft_size, l.color = 300 * k, 0.12, (1, 0.60, 0.28)
        o = bpy.data.objects.new('L', l); o.location = p; sc.collection.objects.link(o)
    blue = racer(RIGHT, 'Two', (0.03, 0.15, 0.80), S - 1.35, 0.92, -2)
    red = racer(LEFT, 'One', (0.80, 0.045, 0.035), S, -0.42, -2)
    lamp(spot(S + 4.5, -3.2, 3.4), spot(S - 0.6, 0.2, 0.9), 260, 1.6, (1, 0.86, 0.70)); lamp(spot(S - 5, 4, 3.2), spot(S - 1, 0, 1), 420, 1.0, (1, 0.62, 0.32)); lamp(spot(S - 5, -4, 3.0), spot(S - 1, 0, 1), 260, 1.0, (0.45, 0.62, 1))
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam)
    cam.data.lens, cam.data.clip_end = 45, 2000
    cam.location = spot(S + 3.7, 1.75, 0.58); cam.rotation_euler = (spot(S - 0.6, 0.10, 0.74) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    cam.data.dof.use_dof, cam.data.dof.focus_distance, cam.data.dof.aperture_fstop = True, 4.4, 1.6
    every = room + blue[0] + blue[1] + red[0] + red[1]

    def shot(name, seen, there, clear):
        for o in every: o.visible_camera = o in seen; o.hide_render = o not in there
        sc.render.film_transparent = clear
        sc.render.image_settings.color_mode = 'RGBA' if clear else 'RGB'
        path = os.path.join(WORK, name + '.png'); kit.render(path, cam, (size, size), samples, sc.world.node_tree.nodes['Background'].inputs[0].default_value[:3], 0.7)
        print(name, flush=True)
        return Image.open(path)
    shot('Menu0', room, room, False).convert('RGB').save(os.path.join(out, 'Menu0.png'), optimize=True)
    for name, (body, below) in (('Menu1', blue), ('Menu2', red)):
        a, b = shot(name, body, room + body, True), np.asarray(shot(name + 'b', below, body + below, True)).astype(float)
        b[..., 3] *= 0.38  # the ice keeps the rest
        Image.alpha_composite(Image.fromarray(b.astype(np.uint8), 'RGBA'), a.convert('RGBA')).save(os.path.join(out, name + '.png'), optimize=True)


if __name__ == '__main__':
    if 'quick' in sys.argv: menu(384, 12, WORK)
    else: menu()
