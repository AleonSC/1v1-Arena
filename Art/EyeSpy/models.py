"""Reads the models of Model-Storage (its GLB library) as plain triangles. No Blender needed."""
import json, os, struct
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
STORAGE = os.environ.get('MODEL_STORAGE', os.path.join(HERE, '..', '..', '..', 'model-storage'))
KINDS = {5120: 'i1', 5121: 'u1', 5122: '<i2', 5123: '<u2', 5125: '<u4', 5126: '<f4'}
WIDE = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}
_paths, _read = {}, {}


def path(name):
    if not _paths:
        packs = os.path.join(STORAGE, 'packs')
        if not os.path.isdir(packs): raise SystemExit('Set MODEL_STORAGE to where the Model-Storage repository is.')
        for d, _, files in os.walk(packs):
            for f in files:
                if f.endswith('.glb'): _paths[f[:-4]] = os.path.join(d, f)
    if name not in _paths: raise KeyError('Not in Model-Storage: ' + name)
    return _paths[name]


def turn(q):
    x, y, z, w = q
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                     [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def load(name, hide=()):
    """(triangles: n x 3 x 3, in metres with y up and facing +z; the palette's slot of each). hide: parts to leave out, by name, or by the colour's slot."""
    key = name, tuple(hide)
    if key in _read: return _read[key]
    with open(path(name), 'rb') as f: raw = f.read()
    size = struct.unpack('<I', raw[12:16])[0]
    j, data = json.loads(raw[20:20 + size]), raw[28 + size:]

    def values(i):
        a = j['accessors'][i]; v = j['bufferViews'][a['bufferView']]; n = WIDE[a['type']]
        kind = np.dtype(KINDS[a['componentType']]); start = v.get('byteOffset', 0) + a.get('byteOffset', 0)
        assert v.get('byteStride', 0) in (0, n * kind.itemsize)
        return np.frombuffer(data, kind, a['count'] * n, start).reshape(-1, n)
    tris, slots = [], []

    def walk(i, m):
        node = j['nodes'][i]
        if node.get('name') in hide: return
        own = np.eye(4)
        if 'matrix' in node: own = np.array(node['matrix']).reshape(4, 4).T
        else:
            own[:3, :3] = turn(node.get('rotation', (0, 0, 0, 1))) * np.array(node.get('scale', (1, 1, 1)))
            own[:3, 3] = node.get('translation', (0, 0, 0))
        m = m @ own
        if 'mesh' in node:
            for p in j['meshes'][node['mesh']]['primitives']:
                at = values(p['attributes']['POSITION']) @ m[:3, :3].T + m[:3, 3]
                uv = values(p['attributes']['TEXCOORD_0']); index = values(p['indices']).reshape(-1, 3)
                tris.append(at[index])
                c = uv[index[:, 0]]
                slots.append(np.clip((c[:, 1] * 16).astype(int), 0, 15) * 16 + np.clip((c[:, 0] * 16).astype(int), 0, 15))
        for k in node.get('children', ()): walk(k, m)
    for i in j['scenes'][j.get('scene', 0)]['nodes']: walk(i, np.eye(4))
    t, s = np.concatenate(tris), np.concatenate(slots)
    big = np.linalg.norm(np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]), axis=1) > 1e-10
    for h in hide:
        if isinstance(h, int): big &= s != h
    _read[key] = t[big], s[big]
    return _read[key]


def palette():
    from PIL import Image
    im = np.asarray(Image.open(os.path.join(STORAGE, 'packs', 'palette.png')).convert('RGB'))
    return im[4::8, 4::8].reshape(-1, 3) / 255.0
