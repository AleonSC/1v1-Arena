"""The two players in a picture, in any pose of work/poses.json (Tools/DropPoses writes it).

    python3 kids.py      a sheet of all of them, for whoever changes a pose  -> work/poses.png
    python3 kids.py quiz the same for Drop Quiz's
"""
import json
from base import *
from kit import Quaternion
sys.path.append(os.path.join(HERE, '..', 'Den'))
import bend

LIMBS = 'Hips Chest Head ArmL ArmR ForeL ForeR HandL HandR ThighL ThighR ShinL ShinR FootL FootR Pad'.split()
SKIN, WEAR = ('#e3ab7d', '#f2c9a4'), (('#d8433a', '#f2eee4', '#33415c', '#5a3a22'), ('#2f6fd0', '#f0b429', '#4a4f5a', '#1f1a18'))
stock = {}


def placed(v):
    """A place and a turn in the game's axes: x, y, z, and a quaternion."""
    x, y, z, qx, qy, qz, qw = v
    return Matrix.Translation((-x, -z, y)) @ Quaternion((qw, qx, qz, -qy)).to_matrix().to_4x4()


def fetch(path, tag):
    if tag in stock: return stock[tag]
    before = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=path); new = [o for o in bpy.data.objects if o not in before]
    bpy.context.view_layer.update()
    stock[tag] = [(o.name.split('.')[0], o.data, o.matrix_world.copy()) for o in new if o.type == 'MESH']
    for o in new: bpy.data.objects.remove(o)
    return stock[tag]


def plastic(smooth):
    m = bpy.data.materials.get('p%g' % smooth)
    if m: return m
    m = bpy.data.materials.new('p%g' % smooth); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]; c = n.new('ShaderNodeVertexColor'); c.layer_name = 'Now'; l.new(c.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = 1 - smooth
    return m


def show(name, me, where, colour, smooth=0.3):
    """colour: what a vertex's own colour is multiplied by, by its alpha."""
    me = me.copy(); col = me.color_attributes[0]; a = np.empty(len(col.data) * 4, np.float32); col.data.foreach_get('color_srgb', a); a = a.reshape(-1, 4)
    k = np.ones((len(a), 3), np.float32)
    for lo, hi, c in colour: k[(a[:, 3] > lo) & (a[:, 3] <= hi)] = rgb(c) if isinstance(c, str) else c
    a[:, :3] *= k; a[:, 3] = 1
    now = me.color_attributes.new('Now', 'FLOAT_COLOR', col.domain); now.data.foreach_set('color_srgb', a.ravel())
    me.materials.clear(); me.materials.append(plastic(smooth)); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); o.matrix_world = where
    return o


def kid(who, pose, root):
    """who: 0 is red, 1 is blue. pose: one of poses.json. root: where that is, as a matrix in Blender's axes. Returns its limbs' places too."""
    made, parts = [], fetch(os.path.join(RESOURCES, 'Den', 'Kid.fbx'), 'kid')
    top, trim, legs, hair = WEAR[who]; skin = SKIN[who]; flush = tuple(a * b for a, b in zip(rgb(skin), (1, 0.8, 0.76))); angry = pose['angry']
    want = {'Head': ('Head', skin, flush), 'Eyes': ('Head', skin, flush), ('Scowl' if angry else 'Brows'): ('Head', hair, skin if angry else hair), ('HairSpikes' if who else 'HairCurtains'): ('Head', hair, hair),
            'ChestHoodie': ('Chest', top, trim), 'LegsLong': ('Hips', legs, legs), pose['mouth']: ('Head', '#ffffff', '#ffffff')}
    for s in 'LR':
        want.update({'ArmHoodie' + s: ('Arm' + s, top, trim), 'Hand' + s: ('Hand' + s, skin, skin), 'Foot' + s: ('Foot' + s, '#f2eee4', top)})
    limbs = {n: root @ placed(v) for n, v in zip(LIMBS, pose['limbs'])}; bones = bend.matrices(pose['limbs'], pose.get('long') or (1, 1))
    for part, me, own in parts:
        part = part[:part.rindex('_')]
        if part not in want: continue
        limb, main, second = want[part]
        m = limbs[limb]
        if part == 'Eyes': m = m @ move(0, 0, 0.178) @ scale(1, 1, max(0.05, pose['eyes']))
        if bend.bends(me): me, m, own = bend.bent(me, own, bones), root, Matrix.Identity(4)
        made.append(show('kid', me, m @ own, [(0.25, 0.75, second), (0.75, 1.1, main)]))
    return made, limbs


def poses(game='GoldenParachute'):
    return json.load(open(os.path.join(HERE, '..', game, 'work', 'poses.json')))


def lamp(p, to, size, energy, color):
    L = bpy.data.lights.new('l', 'AREA'); L.energy, L.size, L.color = energy, size, color
    o = bpy.data.objects.new('l', L); o.location = p
    o.rotation_euler = (Vector(to) - Vector(p)).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.collection.objects.link(o)
    return o


if __name__ == '__main__':
    game = 'DropQuiz' if 'quiz' in sys.argv else 'GoldenParachute'
    kit.clear(); P = poses(game)
    names = list(P); wide = 1.75
    for i, n in enumerate(names):
        x, y = (i % 5) * wide, -(i // 5) * 1.9
        kid(i % 2, P[n], Matrix.Translation((x, 0, y)) @ turn(0, 0, 35))
    rows = (len(names) + 4) // 5
    mid = Vector((2 * wide, 0, -(rows - 1) * 0.95 + (0.55 if game == 'DropQuiz' else 0)))
    lamp(mid + Vector((-6, -9, 8)), mid, 5, 1900, (1, 0.95, 0.88)); lamp(mid + Vector((8, -5, 2)), mid, 6, 700, (0.8, 0.88, 1))
    c = bpy.data.cameras.new('c'); o = bpy.data.objects.new('c', c); bpy.context.scene.collection.objects.link(o)
    c.type = 'ORTHO'; c.ortho_scale = 5 * wide + 0.2; o.location = mid + Vector((0, -14, 2)); o.rotation_euler = (mid - o.location).to_track_quat('-Z', 'Y').to_euler()
    print(names)
    kit.render(os.path.join(WORK, 'poses.png'), o, (1500, int(1500 * rows * 1.9 / (5 * wide + 0.2))), 12, (0.35, 0.4, 0.5))
