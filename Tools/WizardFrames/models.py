"""Takes the models in Assets/Resources/WizardDuel apart for Frames.cs and see.js, into Art/WizardDuel/work/. Once, or after changing one:
python3 models.py (with Blender's own Python: pip install bpy numpy)

Everything is turned the way Unity turns it: the parts keep Blender's axes, with x the other way round, and lie on their back in
a node that stands them up again. So a shader that mixes up its own axes with the world's looks as wrong here as it does there."""
import json, os
import bpy, numpy as np

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '..', '..')
OUT = os.path.join(ROOT, 'Art', 'WizardDuel', 'work'); os.makedirs(OUT, exist_ok=True)
FLIP, STAND = np.diag([-1.0, 1, 1, 1]), np.array([[1.0, 0, 0, 0], [0, 0, 1, 0], [0, -1, 0, 0], [0, 0, 0, 1]])
models, blob, size = {}, [], 0


def put(a):
    global size
    data = a.tobytes(); blob.append(data); size += len(data)
    return size - len(data)


for file in ('Props', 'Hall', 'Ember', 'Frost'):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(ROOT, 'Assets', 'Resources', 'WizardDuel', file + '.fbx'), colors_type='SRGB')
    nodes, bones = [], {}
    def node(name, parent, m, **more): nodes.append(dict(name=name, parent=parent, m=[round(float(x), 6) for x in m.T.ravel()], **more)); return len(nodes) - 1
    for o in bpy.data.objects:
        if o.type == 'ARMATURE':
            for b in o.data.bones:
                m = np.eye(4); m[:3, 3] = (STAND @ FLIP @ np.array([*(o.matrix_world @ b.head_local), 1]))[:3]
                bones[b.name] = node(b.name, None, m)
    at = {}
    for o in sorted(bpy.data.objects, key=lambda o: (o.parent is not None, o.name)):
        if o.type == 'ARMATURE': continue
        m = STAND @ FLIP @ np.array(o.matrix_world) @ FLIP
        parent = at.get(o.parent.name) if o.parent else None
        if o.parent_type == 'BONE' and o.parent_bone in bones: parent = bones[o.parent_bone]
        at[o.name] = i = node(o.name, parent, m)
        if o.type != 'MESH': continue
        me = o.data; me.calc_loop_triangles(); n = len(me.loops)
        def get(a, key, k, count): v = np.zeros(count * k, np.float32); a.foreach_get(key, v); return v.reshape(count, k)
        if me.uv_layers: me.calc_tangents(uvmap=me.uv_layers[0].name)
        corner = np.zeros(n, np.int32); me.loops.foreach_get('vertex_index', corner)
        skinned = any(x.type == 'ARMATURE' for x in o.modifiers)
        W = np.array(o.matrix_world); F = np.diag([-1.0, 1, 1]); flip = F
        v, nor, tan = get(me.vertices, 'co', 3, len(me.vertices)), get(me.corner_normals, 'vector', 3, n), get(me.loops, 'tangent', 3, n)
        if skinned:                                   # where it is in the world while the model stands still
            R = (STAND @ FLIP @ W); v = v @ R[:3, :3].T + R[:3, 3]; flip = R[:3, :3].T; nor = nor @ flip; tan = tan @ flip
        else: v, nor, tan = v @ F, nor @ F, tan @ F
        uv = [get(l.uv, 'vector', 2, n) for l in me.uv_layers][:2]; uv += [np.zeros((n, 2), np.float32)] * (2 - len(uv))
        c = me.color_attributes[0]; col = get(c.data, 'color_srgb', 4, len(c.data)); col = col[corner] if c.domain == 'POINT' else col
        row = [v[corner], nor, tan, -get(me.loops, 'bitangent_sign', 1, n), uv[0], uv[1], col]
        if skinned:
            ids, w = np.zeros((len(v), 4), np.float32), np.zeros((len(v), 4), np.float32); names = {g.index: g.name for g in o.vertex_groups}
            for k, q in enumerate(me.vertices):
                for j, g in enumerate(sorted((g for g in q.groups if names[g.group] in bones), key=lambda g: -g.weight)[:4]): ids[k, j], w[k, j] = bones[names[g.group]], g.weight
            w /= np.maximum(w.sum(1, keepdims=True), 1e-6); row += [ids[corner], w[corner]]
        data = np.hstack(row).astype(np.float32)
        tris = np.zeros(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get('loops', tris); tris = tris.reshape(-1, 3)
        mats = np.zeros(len(me.loop_triangles), np.int32); me.loop_triangles.foreach_get('material_index', mats)
        # The same corners only once.
        data, same = np.unique(data, axis=0, return_inverse=True); tris = same.reshape(-1)[tris]
        order = [k for k in range(len(me.materials)) if (mats == k).any()]
        parts = [tris[mats == k][:, ::-1].astype(np.uint32) for k in order]
        nodes[i]['mesh'] = dict(skinned=skinned, points=put(data), count=len(data), wide=data.shape[1], index=put(np.concatenate(parts)), parts=[p.size for p in parts], skins=[me.materials[k].name.split('.')[0] for k in order])
    models[file] = nodes
    print(file, len(nodes), 'parts')
open(os.path.join(OUT, 'models.bin'), 'wb').write(b''.join(blob))
json.dump(models, open(os.path.join(OUT, 'models.json'), 'w'))
