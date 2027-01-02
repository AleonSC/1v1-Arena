"""Takes the models in Assets/Resources/ProbableCause apart for Frames.cs and see.py, into Art/ProbableCause/work/frames/. Once, or after changing one:
python models.py [Driver ...] (with Blender's own Python: pip install bpy==5.3.1 numpy)"""
import json, os, sys
import bpy, numpy as np

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '..', '..')
OUT = os.path.join(ROOT, 'Art', 'ProbableCause', 'work', 'frames'); os.makedirs(OUT, exist_ok=True)
FILES = 'Wagon Driver Officer Dog Props Cars Bridge Road'.split()
listed = os.path.join(OUT, 'models.json')
table = json.load(open(listed)) if os.path.exists(listed) else {}
for name in sys.argv[1:] or FILES:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(ROOT, 'Assets', 'Resources', 'ProbableCause', name + '.fbx'), colors_type='LINEAR')
    parts = {}
    for o in bpy.data.objects:
        if o.type != 'MESH': continue
        me = o.data; me.calc_loop_triangles(); n = len(me.loops); M = np.array(o.matrix_world)
        def get(a, key, size, count): v = np.zeros(count * size, np.float32); a.foreach_get(key, v); return v.reshape(count, size)
        at = np.zeros(n, np.int32); me.loops.foreach_get('vertex_index', at)
        # Turned and sized as in the file already, round its own middle. Unity mirrors x when it reads one; z is still up.
        v = get(me.vertices, 'co', 3, len(me.vertices)) @ M[:3, :3].T * (-1, 1, 1)
        nor = get(me.corner_normals, 'vector', 3, n) @ np.linalg.inv(M[:3, :3]) * (-1, 1, 1); nor /= np.maximum(np.linalg.norm(nor, axis=1, keepdims=True), 1e-6)
        uv = [get(l.uv, 'vector', 2, n) for l in me.uv_layers][:2]; uv += [np.zeros((n, 2), np.float32)] * (2 - len(uv))
        tris = np.zeros(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get('loops', tris)
        data = np.hstack([v[at], nor, uv[0], uv[1], get(me.color_attributes[0].data, 'color', 4, n)])[tris].astype(np.float32)
        file = f'{name}.{o.name}.bin'; data.tofile(os.path.join(OUT, file))
        parts[o.name] = dict(file=file, count=len(data), pivot=[round(float(x), 6) for x in (-M[0, 3], M[2, 3], -M[1, 3])])
    table[name] = parts
    print(name, {k: v['count'] // 3 for k, v in parts.items()})
json.dump(table, open(listed, 'w'))
