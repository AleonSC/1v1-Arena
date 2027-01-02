"""Takes the models of Buzz Off apart for press.js, into out/models/. After changing one:
python3 models.py [Drone Garden/Garden ...], or without a name whatever is newer than what is there (with Blender's own Python: pip install bpy==5.3.1 numpy)"""
import json, os, sys
import bpy, numpy as np

HERE = os.path.dirname(os.path.abspath(__file__)); FROM = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'BuzzOff')
OUT = os.path.join(HERE, 'out', 'models')
UNITY = np.array(((-1, 0, 0), (0, 0, 1), (0, -1, 0)), np.float32)  # as Unity turns them: y up, x the other way
def new(n): p = os.path.join(OUT, n + '.json'); return not os.path.exists(p) or os.path.getmtime(p) < os.path.getmtime(os.path.join(FROM, n + '.fbx'))
every = [os.path.relpath(os.path.join(d, f), FROM)[:-4] for d, _, all_ in os.walk(FROM) for f in all_ if f.endswith('.fbx')]
for name in sys.argv[1:] or [n for n in every if new(n)]:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(FROM, name + '.fbx'), colors_type='LINEAR')
    os.makedirs(os.path.dirname(os.path.join(OUT, name)), exist_ok=True)
    bones, parts, at = [], [], 0
    with open(os.path.join(OUT, name + '.bin'), 'wb') as f:
        for o in bpy.data.objects:
            if o.type != 'ARMATURE': continue
            for b in o.data.bones: bones.append((b.name, (UNITY @ np.array(o.matrix_world @ b.head_local)).tolist()))
        order = [b[0] for b in bones]
        for o in bpy.data.objects:
            if o.type != 'MESH' or not len(o.data.loops): continue
            me = o.data; me.calc_loop_triangles(); n = len(me.loops); M = np.array(o.matrix_world); turn = UNITY @ M[:3, :3]
            def get(a, key, size, count, kind=np.float32): v = np.zeros(count * size, kind); a.foreach_get(key, v); return v.reshape(count, size)
            of = get(me.loops, 'vertex_index', 1, n, np.int32)[:, 0]; middle = np.zeros(3) if order else UNITY @ M[:3, 3]
            v = get(me.vertices, 'co', 3, len(me.vertices)) @ turn.T + UNITY @ M[:3, 3] - middle
            nor = get(me.corner_normals, 'vector', 3, n) @ np.linalg.inv(turn); nor /= np.maximum(np.linalg.norm(nor, axis=1, keepdims=True), 1e-6)
            uv = [get(l.uv, 'vector', 2, n) for l in me.uv_layers][:2]; uv += [np.zeros((n, 2), np.float32)] * (2 - len(uv))
            c = np.clip(get(me.color_attributes[0].data, 'color', 4, n), 0, 1) if len(me.color_attributes) else np.ones((n, 4))
            tris = get(me.loop_triangles, 'loops', 3, len(me.loop_triangles), np.int32)[:, ::-1].ravel()  # the other way round, as x is
            p = v[of]
            for a in (p, nor): f.write(a.astype('<f4').tobytes())
            f.write(np.round(c * 255).astype(np.uint8).tobytes())
            for a in uv: f.write(np.hstack([a, np.zeros_like(a)]).astype('<f4').tobytes())
            f.write(np.zeros((n, 4), '<f4').tobytes()); f.write(tris.astype('<u4').tobytes())
            one = dict(name=o.name, at=at, vertices=n, indices=len(tris), middle=middle.tolist(), low=p.min(0).tolist(), high=p.max(0).tolist())
            at += n * 76 + len(tris) * 4
            if order:  # how much every bone has to say about every corner
                w = np.zeros((len(me.vertices), len(order)), '<f4'); names = [g.name for g in o.vertex_groups]
                for i, q in enumerate(me.vertices):
                    for g in q.groups:
                        if names[g.group] in order: w[i, order.index(names[g.group])] = g.weight
                w /= np.maximum(w.sum(1, keepdims=True), 1e-6); one['weights'] = at; f.write(w[of].tobytes()); at += n * len(order) * 4
            parts.append(one)
    json.dump(dict(bones=[dict(name=b, at=p) for b, p in bones], parts=parts), open(os.path.join(OUT, name + '.json'), 'w'))
    print(name, sum(p['indices'] for p in parts) // 3, 'triangles,', len(bones), 'bones', flush=True)
