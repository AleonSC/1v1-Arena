"""Gets things back out of Strip.fbx: the desert's parked cars, its bus and its palms are wanted in the other places too, and this way they
don't take a Model-Storage. Each was put there by world.py, which is where the numbers are from.
"""
from base import *

_all = {}
PAINTS = ('#7a1f1b', '#24406b', '#c9c4b6', '#3b4a3a', '#17181c', '#b8842c', '#5d6f78', '#6a2f45', '#a7a9a8', '#2f6a66', '#8a4a24')  # as in world.py
# where it stands in the desert: x, z, face, the number of its paint; and how much of what's around there is it: half as wide, half as long, high
WHERE = {
    'coupe': (-14.6, 7, 118, 3, (1.35, 2.6, 2)), 'saloon': (-14.2, 13, 100, 0, (1.3, 2.6, 2)), 'estate': (14.6, 34, -108, 6, (1.3, 2.75, 2)), 'little': (-14.0, 62, 112, 6, (1.3, 2.5, 2)),
    'taxi': (-14.6, 68.5, 96, None, (1.3, 2.5, 2.2)), 'van': (-15.2, 76, 86, 10, (1.4, 2.9, 3)), 'bus': (16.2, 64, -4, None, (1.75, 6.4, 3.6)), 'police': (14.4, 82, -120, None, (1.3, 2.5, 2)),
    'palm': (-19.5, 1, 0, None, (4, 4, 12)),
}


def pieces():
    """Every mesh of Strip.fbx: corners of its triangles, Unity's way round, their colours and their numbers."""
    if _all: return _all
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(OUT, 'Strip.fbx'), use_custom_normals=True)
    for o in [o for o in bpy.data.objects if o not in before]:
        if o.type == 'MESH' and re.match(r'S0[0-2]_L', o.name):
            me = o.data; me.calc_loop_triangles(); n = len(me.loops)
            co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', co)
            m = np.array(o.matrix_world); co = co.reshape(-1, 3) @ m[:3, :3].T + m[:3, 3]
            vi = np.empty(n, np.int32); me.loops.foreach_get('vertex_index', vi)
            tr = np.empty(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get('loops', tr); tr = tr.reshape(-1, 3)
            c = np.empty(n * 4, np.float32); me.color_attributes[0].data.foreach_get('color_srgb', c)
            uv = np.empty(n * 2, np.float32); me.uv_layers[0].data.foreach_get('uv', uv)
            _all[o.name.split('_')[1].split('.')[0] + o.name[:3]] = (co, vi, tr, c.reshape(-1, 4), uv.reshape(-1, 2))
        bpy.data.objects.remove(o)
    return _all


_kept = {}


def get(what, paint=None):
    """One of WHERE by itself, at the origin and with its front along -y. paint: another colour for the car."""
    if (what, paint) in _kept: return _kept[what, paint]
    x, z, face, was, (wide, long_, high) = WHERE[what]
    back = np.array(stand(x, z, face).inverted()); m = Model(what)
    for name, (co, vi, tr, c, uv) in pieces().items():
        mat = name[:-3]; p = co @ back[:3, :3].T + back[:3, 3]
        inside = (np.abs(p[:, 0]) < wide) & (np.abs(p[:, 1]) < long_) & (p[:, 2] > -0.05) & (p[:, 2] < high)
        mine = tr[inside[vi[tr]].all(1)]
        if not len(mine): continue
        if mat == 'Lit':  # its own colour is in the texture coordinates: light.py put it there
            rg = np.floor(uv[:, 0] * 1024); own = np.stack([np.floor(rg / 32), rg % 32, np.floor(uv[:, 1] * 32)], 1) / 31
        else: own = c[:, :3]
        if paint and was is not None and mat == 'Lit':
            a = np.array(rgb(PAINTS[was])); near = np.abs(own - a).max(1) < 0.05; dark = np.abs(own - a * 0.7).max(1) < 0.04
            own = own.copy(); own[near] = rgb(paint); own[dark & ~near] = shade(paint, 0.7)
        used, at_ = np.unique(vi[mine], return_inverse=True); at_ = at_.reshape(-1, 3)
        b = m.bins.setdefault(('Body', mat), dict(v=[], f=[], uv=[], c=[], s=[], e=set(), g=[])); base = len(b['v'])
        v = p[used]; b['v'].extend(map(tuple, v.tolist())); b['f'].extend([[base + int(i) for i in t] for t in at_])
        b['uv'].extend([(0.0, 0.0)] * (len(mine) * 3)); b['c'].extend(map(tuple, np.concatenate([own[mine.ravel()], c[mine.ravel(), 3:]], 1).tolist())); b['s'].extend([True] * len(mine))
        # Hard edges, by how the two sides of them meet.
        n = np.cross(v[at_[:, 1]] - v[at_[:, 0]], v[at_[:, 2]] - v[at_[:, 0]]); n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-12; seen = {}
        for k, t in enumerate(at_):
            for i in range(3): seen.setdefault((min(t[i], t[i - 1]), max(t[i], t[i - 1])), []).append(k)
        for (i, j), k in seen.items():
            if len(k) != 2 or n[k[0]] @ n[k[1]] < 0.77: b['e'].add((base + int(i), base + int(j)))
    _kept[what, paint] = m
    return m
