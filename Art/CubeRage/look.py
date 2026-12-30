"""Quick previews into work/: python3 look.py room, or python3 look.py fist 0 (a moment from work/scenes.json, and whose eyes; 2: from the side).
The room looks as the shader has it: worked out from Light.png. It lights everything else."""
import json
from base import *
from kit import Quaternion
sys.path.append(os.path.join(HERE, '..', 'Den'))
import bend


def lit_material(name, light):
    m = bpy.data.materials.new('see ' + name); m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links; n.clear()
    out, em = n.new('ShaderNodeOutputMaterial'), n.new('ShaderNodeEmission'); l.new(em.outputs[0], out.inputs[0])
    col = n.new('ShaderNodeVertexColor'); col.layer_name = 'Col'; src = col.outputs['Color']
    if name in ('Planks', 'Plaster', 'Wood'):
        t = n.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.join(OUT, name + '.png'), check_existing=True)
        uv = n.new('ShaderNodeUVMap'); uv.uv_map = 'UVMap'; l.new(uv.outputs[0], t.inputs[0])
        x = n.new('ShaderNodeMix'); x.data_type, x.blend_type = 'RGBA', 'MULTIPLY'; x.inputs['Factor'].default_value = 1
        l.new(t.outputs[0], x.inputs['A']); l.new(src, x.inputs['B']); src = x.outputs['Result']
    if name in ('Glow', 'Chalk'):
        em.inputs['Strength'].default_value = 1.4 if name == 'Glow' else 0.8
    else:
        t = n.new('ShaderNodeTexImage'); t.image = light; uv = n.new('ShaderNodeUVMap'); uv.uv_map = 'Light'; l.new(uv.outputs[0], t.inputs[0])
        sq = n.new('ShaderNodeMix'); sq.data_type, sq.blend_type = 'RGBA', 'MULTIPLY'; sq.inputs['Factor'].default_value = 1; l.new(t.outputs[0], sq.inputs['A']); l.new(t.outputs[0], sq.inputs['B'])
        x = n.new('ShaderNodeMix'); x.data_type, x.blend_type, x.clamp_result = 'RGBA', 'MULTIPLY', False; x.inputs['Factor'].default_value = 1
        l.new(sq.outputs['Result'], x.inputs['A']); l.new(src, x.inputs['B']); src = x.outputs['Result']; em.inputs['Strength'].default_value = 4.0
    l.new(src, em.inputs['Color'])
    return m


def room():
    made = os.path.join(WORK, 'room.blend')
    if os.path.exists(made): bpy.ops.wm.open_mainfile(filepath=made)
    else: bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=os.path.join(OUT, 'Room.fbx')) # as the game has it
    light = bpy.data.images.load(os.path.join(OUT, 'Light.png')); light.colorspace_settings.name = 'Non-Color'
    for o in bpy.data.objects:
        if o.type == 'MESH': o.data.materials.clear(); o.data.materials.append(lit_material(o.name.split('.')[0].split('_')[-1], light))


def shot(name, eye, to, fov, size=(960, 600), samples=8, tall=True):
    """eye, to: in the game's own axes. fov: from top to bottom, as Unity counts it."""
    sc = bpy.context.scene; c = bpy.data.cameras.new('c'); o = bpy.data.objects.new('c', c); sc.collection.objects.link(o)
    c.sensor_fit = 'VERTICAL'; c.angle = math.radians(fov); c.clip_start = 0.01
    o.location = spot(*eye); d = spot(*to) - o.location; o.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    kit.render(os.path.join(WORK, name + '.png'), o, size, samples, (0.25, 0.25, 0.25))



def placed(v):
    """A place and a turn in the game's axes: x, y, z, and a quaternion."""
    x, y, z, qx, qy, qz, qw = v
    return Matrix.Translation((-x, -z, y)) @ Quaternion((qw, qx, qz, -qy)).to_matrix().to_4x4()


LIMBS = 'Hips Chest Head ArmL ArmR ForeL ForeR HandL HandR ThighL ThighR ShinL ShinR FootL FootR Pad'.split()
SKIN, WEAR = ('#e3ab7d', '#f2c9a4'), (('#d8433a', '#f2eee4', '#33415c', '#5a3a22'), ('#2f6fd0', '#f0b429', '#4a4f5a', '#1f1a18'))
stock = {}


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


def show(name, me, where, colour, smooth):
    """colour: what a vertex's own colour is multiplied by, by its alpha."""
    me = me.copy(); col = me.color_attributes[0]; a = np.empty(len(col.data) * 4, np.float32); col.data.foreach_get('color_srgb', a); a = a.reshape(-1, 4)
    k = np.ones((len(a), 3), np.float32)
    for lo, hi, c in colour: k[(a[:, 3] > lo) & (a[:, 3] <= hi)] = rgb(c) if isinstance(c, str) else c
    a[:, :3] *= k; a[:, 3] = 1
    now = me.color_attributes.new('Now', 'FLOAT_COLOR', col.domain); now.data.foreach_set('color_srgb', a.ravel())
    me.materials.clear(); me.materials.append(plastic(smooth)); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); o.matrix_world = where
    return o


def scene(which, eyes):
    S = json.load(open(os.path.join(WORK, 'scenes.json')))[which]
    kid = fetch(os.path.join(OUT, '..', 'Den', 'Kid.fbx'), 'kid'); cube = {n: fetch(os.path.join(OUT, n + '.fbx'), n) for n in ('Corner', 'Edge', 'Core')}
    faces = [(x, y, z) for x in (0, 1) for y in (2, 3) for z in (4, 5)]
    on = []
    for i in range(8):
        x, y, z = i & 1, 2 + (i >> 1 & 1), 4 + (i >> 2 & 1); on.append([x, z, y] if (x + y - 2 + z - 4) % 2 else [x, y, z])
    for a in range(6):
        for b in range(a + 1, 6):
            if a // 2 != b // 2: on.append([a, b])
    for p, side in enumerate(S['sides']):
        root = placed((-MIDDLE if p == 0 else MIDDLE, 0, 0, 0, math.sin(math.radians(45 if p == 0 else -45)), 0, math.cos(math.radians(45))))
        top, trim, legs, hair = WEAR[p]; skin = SKIN[p]; flush = tuple(a * b for a, b in zip(rgb(skin), (1, 0.8, 0.76)))
        want = {'Head': ('Head', skin, flush), 'Eyes': ('Head', skin, flush), ('Scowl' if side['angry'] else 'Brows'): ('Head', hair, skin if side['angry'] else hair), ('HairSpikes' if p else 'HairCurtains'): ('Head', hair, hair), 'ChestHoodie': ('Chest', top, trim), 'LegsLong': ('Hips', legs, legs), side['mouth']: ('Head', '#ffffff', '#ffffff')}
        for s in 'LR': want.update({'ArmHoodie' + s: ('Arm' + s, top, trim), 'Hand' + s: ('Hand' + s, skin, skin), 'Foot' + s: ('Foot' + s, trim, trim)})
        bones = bend.matrices(side['limbs'], side['long'])
        for part, me, own in kid:
            part = part[:part.rindex('_')]
            if part not in want: continue
            limb, main, second = want[part]
            if eyes == p and limb in ('Head', 'Chest', 'Hips', 'ThighL', 'ThighR', 'ShinL', 'ShinR', 'FootL', 'FootR'): continue
            m = root @ placed(side['limbs'][LIMBS.index(limb)])
            if bend.bends(me): me, m, own = bend.bent(me, own, bones), root, Matrix.Identity(4)
            if part == 'Eyes': m = m @ move(0, 0, 0.178)
            show(part, me, m @ own, [(0.25, 0.75, second), (0.75, 1.1, main)], 0.3)
        for part, me, own in cube['Core']: show('Core', me, root @ placed(side['core']) @ own, [], 0.6)
        for n, at_ in enumerate(side['pieces']):
            for part, me, own in cube['Corner' if n < 8 else 'Edge']:
                show('Piece', me, root @ placed(at_) @ own, [(a - 0.1, a + 0.1, STICKERS[f]) for a, f in zip((0.25, 0.5, 0.75), on[n])], 0.6)


def eye(p, what):
    """Where a player looks from: Body.Eye() in Sim/Body.cs says so."""
    y, z, down, fov = json.load(open(os.path.join(WORK, 'scenes.json')))[what]['sides'][p]['eye']
    own = lambda x, y, z: (-MIDDLE + z, y, -x) if p == 0 else (MIDDLE - z, y, x)
    return own(0, y, z), own(0, y - math.sin(math.radians(down)), z + math.cos(math.radians(down))), fov


if __name__ == '__main__':
    what = sys.argv[1] if len(sys.argv) > 1 else 'room'; room(); bpy.context.scene.view_settings.view_transform = 'Standard'
    if what == 'room': shot('room1', (-2.6, 1.7, -0.9), (0.6, 0.8, 0.1), 60); shot('room2', (1.6, 1.8, 1.6), (-0.6, 0.6, -0.4), 60)
    else:
        for w in what.split(','):
            who = [int(c) for c in (sys.argv[2] if len(sys.argv) > 2 else '02')]
            for e in who:
                for o in [o for o in bpy.data.objects if o.get('now')]: bpy.data.objects.remove(o)
                before = set(bpy.data.objects); scene(w, e)
                for o in set(bpy.data.objects) - before: o['now'] = 1
                if e < 2: shot(f'{w}{e}', *eye(e, w), (620, 700) if '-tall' in sys.argv else (1920, 1080) if '-wide' in sys.argv else (900, 560), 6)
                else: shot(f'{w}2', (0.15, 1.35, -2.1), (0, 0.85, 0), 45, (900, 560), 6)
