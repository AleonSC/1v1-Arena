"""Takes the models in Assets/Resources/Sunder apart for Frames.cs and see.js, into Art/Sunder/work/. Once, or after changing one:
python3 models.py (with Blender's own Python: pip install bpy numpy)

Everything is turned the way Unity turns it: the parts keep Blender's axes, with x the other way round, and lie on their back in
a node that stands them up again. So a shader that mixes up its own axes with the world's looks as wrong here as it does there."""
import json, os
import bpy, numpy as np

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '..', '..')
OUT = os.path.join(ROOT, 'Art', 'Sunder', 'work'); os.makedirs(OUT, exist_ok=True)
FLIP, STAND = np.diag([-1.0, 1, 1, 1]), np.array([[1.0, 0, 0, 0], [0, 0, 1, 0], [0, -1, 0, 0], [0, 0, 0, 1]])
models, blob, size = {}, [], 0


def put(a):
    global size
    data = a.tobytes(); blob.append(data); size += len(data)
    return size - len(data)


def outward(at, normal, tris):
    """Assets/Editor/Sunder/SunderEdge.cs: one way out for all the corners on one spot."""
    big = max(np.abs(at).max(), 1e-6); spot = np.unique(np.round(at * 2000 / big).astype(np.int64), axis=0, return_inverse=True)[1].ravel()
    out = np.zeros((spot.max() + 1, 3))
    for k in range(3):
        a, b, c = at[tris[:, k]], at[tris[:, (k + 1) % 3]], at[tris[:, (k + 2) % 3]]; u, v = (b - a) / big, (c - a) / big
        n = np.cross(u, v); l = np.linalg.norm(n, axis=1); f = n / np.maximum(l, 1e-12)[:, None]; f *= np.where((f * normal[tris].sum(1)).sum(1) < 0, -1, 1)[:, None]
        np.add.at(out, spot[tris[:, k]], f * np.arctan2(l, (u * v).sum(1))[:, None])
    l = np.linalg.norm(out, axis=1)
    return np.where((l > 1e-5)[:, None], out / np.maximum(l, 1e-9)[:, None], 0)[spot].astype(np.float32)


for file in ('Basin', 'Rubble', 'Kiln', 'Tarn'):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(ROOT, 'Assets', 'Resources', 'Sunder', file + '.fbx'), colors_type='SRGB')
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
        corner = np.zeros(n, np.int32); me.loops.foreach_get('vertex_index', corner)
        skinned = False
        F = np.diag([-1.0, 1, 1]).astype(np.float32)
        v, nor = get(me.vertices, 'co', 3, len(me.vertices)), get(me.corner_normals, 'vector', 3, n)
        v, nor = v @ F, nor @ F
        tris = np.zeros(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get('loops', tris); tris = tris.reshape(-1, 3)
        tan = outward(v[corner], nor, tris) if file in ('Kiln', 'Tarn') else np.zeros((n, 3), np.float32)
        c = me.color_attributes[0]; col = get(c.data, 'color_srgb', 4, len(c.data)); col = col[corner] if c.domain == 'POINT' else col
        row = [v[corner], nor, tan, np.ones((n, 1), np.float32), np.zeros((n, 4), np.float32), col]
        data = np.hstack(row).astype(np.float32)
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
