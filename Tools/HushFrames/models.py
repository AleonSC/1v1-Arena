"""Takes the models in Assets/Resources/Hush apart for see.js and Frames.cs, into Art/Hush/work/frames/. Once, or after changing one:
python models.py (with Blender's own Python: pip install bpy==5.3.1 numpy)"""
import json, os
import bpy, numpy as np

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '..', '..')
OUT = os.path.join(ROOT, 'Art', 'Hush', 'work', 'frames'); os.makedirs(OUT, exist_ok=True)
PEOPLE = 'Agent Shadow Overcoat Lady Puffer Hoodie Trench Beret Suit Denim Police'.split()
BONES = 'Hips Spine Chest Neck Head UpperArmL ForearmL HandL UpperArmR ForearmR HandR ThighL CalfL FootL ThighR CalfR FootR'.split()
B = np.array([[-1, 0, 0], [0, 0, -1], [0, 1, 0.0]])  # from the game's axes to Blender's: see Art/Hush/menu.py
table, rest = {}, {}
for name in PEOPLE + 'Car Strip Leaf Tube Knife Gun Phone Paper Station Lamp MachinesLit Pane'.split():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(ROOT, 'Assets', 'Resources', 'Hush', name + '.fbx'), colors_type='LINEAR')
    parts = []
    for o in bpy.data.objects:
        if o.type == 'ARMATURE': rest[name] = [[round(float(x), 5) for x in np.array(o.matrix_world @ o.data.bones[b].head_local) @ B] for b in BONES]
        if o.type != 'MESH': continue
        me = o.data; me.calc_loop_triangles(); n = len(me.loops); M = np.array(o.matrix_world)
        def get(a, key, size, count): v = np.zeros(count * size, np.float32); a.foreach_get(key, v); return v.reshape(count, size)
        at = np.zeros(n, np.int32); me.loops.foreach_get('vertex_index', at)
        v = get(me.vertices, 'co', 3, len(me.vertices)) @ M[:3, :3].T + M[:3, 3]
        nor = get(me.corner_normals, 'vector', 3, n) @ np.linalg.inv(M[:3, :3])
        uv = [get(l.uv, 'vector', 2, n) for l in me.uv_layers][:2]; uv += [np.zeros((n, 2), np.float32)] * (2 - len(uv))
        ids, w = np.zeros((len(v), 4), np.float32), np.zeros((len(v), 4), np.float32); names = {g.index: g.name for g in o.vertex_groups}
        for i, q in enumerate(me.vertices):
            for k, g in enumerate(sorted((g for g in q.groups if names[g.group] in BONES), key=lambda g: -g.weight)[:4]): ids[i, k], w[i, k] = BONES.index(names[g.group]), g.weight
        w /= np.maximum(w.sum(1, keepdims=True), 1e-6)
        tris = np.zeros(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get('loops', tris)
        data = np.hstack([v[at] @ B, nor @ B, uv[0], uv[1], get(me.color_attributes[0].data, 'color', 4, n), ids[at], w[at]])[tris].astype(np.float32)
        file = f'{name}.{o.name}.bin'; data.tofile(os.path.join(OUT, file)); parts.append(dict(name=o.name, file=file, count=len(data)))
    table[name] = parts
json.dump(table, open(os.path.join(OUT, 'models.json'), 'w')); json.dump(rest, open(os.path.join(OUT, 'rest.json'), 'w'))
