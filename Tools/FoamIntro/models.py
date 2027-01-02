"""Takes the game's models apart for see.js (the yard, the mats, the blaster and the two players) and works out how their skin bends in
every picture of frames.json. With Blender's own Python: pip install bpy numpy.    python3 models.py <work folder>

Everything is written in the game's axes: y up, a player looking along +z."""
import json, os, sys
import bpy, numpy as np

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(os.path.join(HERE, '..', '..'))
sys.path.append(os.path.join(ROOT, 'Art', 'Den')); sys.dont_write_bytecode = True
import bend

WORK = sys.argv[1]
C = np.array([[-1, 0, 0, 0], [0, 0, -1, 0], [0, 1, 0, 0], [0, 0, 0, 1.0]])  # from the game's axes to Blender's
# The two as the menu's picture has them (Art/GoldenParachute/kids.py): top, trim, legs, hair, and skin
WEAR, SKIN = (('#d8433a', '#f2eee4', '#33415c', '#5a3a22'), ('#2f6fd0', '#f0b429', '#4a4f5a', '#1f1a18')), ('#e3ab7d', '#f2c9a4')
TEAM = ('#e8433a', '#2f7bff')


def rgb(h): return np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)])


def load(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(ROOT, 'Assets', 'Resources', path))
    bpy.context.view_layer.update()
    return [o for o in bpy.data.objects if o.type == 'MESH']


def corners(o):
    """One row a corner of a triangle: place (3), normal (3), colour as the file has it (4), bones (4), their share (4)."""
    me = o.data; me.calc_loop_triangles(); n = len(me.loops); own = np.array(o.matrix_world)
    loops = np.empty(n, int); me.loops.foreach_get('vertex_index', loops)
    v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v); v = (v.reshape(-1, 3) @ own[:3, :3].T + own[:3, 3])[loops] @ C[:3, :3]
    nor = np.empty(n * 3, np.float32); me.corner_normals.foreach_get('vector', nor); nor = nor.reshape(-1, 3) @ np.linalg.inv(own[:3, :3]) @ C[:3, :3]
    nor /= np.maximum(np.linalg.norm(nor, axis=1, keepdims=True), 1e-9)
    a = me.color_attributes[0]; col = np.empty(len(a.data) * 4, np.float32); a.data.foreach_get('color_srgb', col); col = col.reshape(-1, 4)
    if a.domain == 'POINT': col = col[loops]
    ids, w = np.zeros((n, 4), np.float32), np.zeros((n, 4), np.float32)
    if bend.bends(me):
        four = np.empty((n, 4)); uv = np.empty(n * 2, np.float32)
        for i in (0, 1): me.uv_layers[i + 1].data.foreach_get('uv', uv); four[:, i * 2:i * 2 + 2] = uv.reshape(-1, 2)
        each = np.empty((len(me.vertices), 4)); each[loops] = four; W = bend.unpacked(each)[loops]
        top = np.argsort(-W, axis=1, kind='stable')[:, :4]; ids, w = top.astype(np.float32), np.take_along_axis(W, top, 1)
        w = w / np.maximum(w.sum(1, keepdims=True), 1e-9)
    tris = np.empty(len(me.loop_triangles) * 3, int); me.loop_triangles.foreach_get('loops', tris)
    return np.hstack([v, nor, col, ids, w])[tris].astype(np.float32)


table = []


def write(group, name, data, **more):
    file = f'{group}.{len(table)}.bin'; data.astype(np.float32).tofile(os.path.join(WORK, file))
    table.append(dict(group=group, name=name, file=file, count=len(data), **more))


for o in load('SoldSeparately/Yard.fbx'):
    name = o.name.split('.')[0]; write('yard', name, corners(o), mat=name.rsplit('_', 1)[1])

mats = load('SoldSeparately/Mat.fbx')
for who in (0, 1):
    for o in mats:
        name = o.name.split('.')[0]; part, mat = name.rsplit('_', 1); data = corners(o)
        if part == 'Team': data[:, 6:9] *= rgb(TEAM[who])
        write(f'mat{who}', name, data, mat=mat)

for o in load('SoldSeparately/Blaster.fbx'):
    name = o.name.split('.')[0]; part, mat = name.rsplit('_', 1); write('gun', name, corners(o), mat=mat, part=part)

parts = load('Den/Kid.fbx')
for who in (0, 1):
    top, trim, legs, hair = (rgb(h) for h in WEAR[who]); skin = rgb(SKIN[who]); flush = skin * (1, 0.8, 0.76)
    want = {'Head': ('Head', skin, flush), 'Eyes': ('Head', skin, flush), 'Scowl': ('Head', hair, skin), 'Brows': ('Head', hair, hair), ('HairSpikes' if who else 'HairCurtains'): ('Head', hair, hair),
            'ChestHoodie': ('Chest', top, trim), 'LegsLong': ('Hips', legs, legs), **{m: ('Head', np.ones(3), np.ones(3)) for m in ('Smile', 'Grin', 'Oh', 'Grit')}}
    for s in 'LR':
        want.update({'ArmHoodie' + s: ('Arm' + s, top, trim), 'Hand' + s: ('Hand' + s, skin, skin), 'Foot' + s: ('Foot' + s, rgb('#f2eee4'), top)})
    for o in parts:
        name = o.name.split('.')[0]; part, mat = name.rsplit('_', 1)
        if part not in want: continue
        limb, main, second = want[part]; data = corners(o); a = data[:, 9].copy()
        data[(a > 0.25) & (a <= 0.75), 6:9] *= second; data[a > 0.75, 6:9] *= main; data[:, 9] = 1
        write(f'kid{who}', name, data, mat=mat, part=part, limb=bend.LIMBS.index(limb), bent=bool(bend.bends(o.data)))

json.dump(table, open(os.path.join(WORK, 'models.json'), 'w'))

frames = json.load(open(os.path.join(WORK, 'frames.json')))
bones = np.zeros((len(frames), 2, len(bend.BONES), 16), np.float32)
back = np.linalg.inv(C)
for i, f in enumerate(frames):
    for who, k in enumerate(f['kids']):
        for b, m in enumerate(bend.matrices(k['limbs'])):
            bones[i, who, b] = (back @ m @ C).T.ravel()  # by columns, as GL wants them
bones.tofile(os.path.join(WORK, 'bones.bin'))
json.dump({'bones': len(bend.BONES), 'eyes': 0.178}, open(os.path.join(WORK, 'rig.json'), 'w'))
print(len(table), 'parts,', len(bend.BONES), 'bones')
