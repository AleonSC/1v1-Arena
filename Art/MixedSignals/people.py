"""Whoever works at the belts: eight of the twenty realistic people in Model-Storage (Tokyo Walk). They are Microsoft Rocketbox avatars
under the MIT License, which goes along as Resources/MixedSignals/People-LICENSE.txt.

    export MODEL_STORAGE=/path/to/Model-Storage      with its large files: git lfs pull --include="Assets/Models/Tokyo Walk/**"
    python3 people.py

Writes People.bytes (shapes and bones, read by Sim/People.cs) and their pictures. All of them have the same bones, and Sim/Worker.cs moves
them, so nothing of theirs is animated here. The bones of the face are left out.
"""
import gzip, os, shutil, struct
import bpy
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'MixedSignals')
STORE = os.path.join(os.environ.get('MODEL_STORAGE', os.path.join(HERE, '..', '..', '..', 'Model-Storage')), 'Assets', 'Models', 'Tokyo Walk')
PEOPLE = ['Man in blue hoodie', 'Woman in grey T-shirt', 'Man in argyle cardigan', 'Woman in black hoodie', 'Man in grey blazer', 'Woman in pink jacket', 'Man in grey hoodie', 'Restaurant chef']


def bones():
    """In the order of Worker.cs."""
    out = ['Pelvis', 'Spine', 'Spine1', 'Spine2', 'Neck', 'Head']
    for s in 'LR':
        out += [f'{s} {b}' for b in ('Clavicle', 'UpperArm', 'Forearm', 'Hand')] + [f'{s} Finger{f}{k}' for f in range(5) for k in ('', '1', '2')] + [f'{s} {b}' for b in ('Thigh', 'Calf', 'Foot', 'Toe0')]
    return ['Bip01 ' + b for b in out]


BONES = bones()
unity = lambda v: np.stack([-v[..., 0], v[..., 2], -v[..., 1]], -1)  # Blender's faces -y with z up, Unity's z with y up


def person(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    with bpy.data.libraries.load(os.path.join(STORE, name, 'Source~', name + '.blend')) as (src, dst): dst.objects = src.objects
    for o in dst.objects: bpy.context.scene.collection.objects.link(o)
    bpy.context.view_layer.update()
    rig = next(o for o in dst.objects if o.type == 'ARMATURE'); ob = next(o for o in dst.objects if o.type == 'MESH'); me = ob.data
    at = {b.name: np.array(rig.matrix_world @ b.head_local) for b in rig.data.bones}

    def known(b):
        while b is not None and b.name not in BONES: b = b.parent
        return BONES.index(b.name) if b else 0
    group = {g.index: known(rig.data.bones.get(g.name)) for g in ob.vertex_groups}
    weight = np.zeros((len(me.vertices), len(BONES)))
    for v in me.vertices:
        for g in v.groups: weight[v.index, group[g.group]] += g.weight
    n = len(me.loops); where = np.empty(n, 'i4'); me.loops.foreach_get('vertex_index', where)
    uv = np.empty(n * 2, 'f4'); me.uv_layers.active.data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
    way = np.empty(n * 3, 'f4'); me.corner_normals.foreach_get('vector', way); way = way.reshape(-1, 3)
    spot = np.empty(len(me.vertices) * 3, 'f4'); me.vertices.foreach_get('co', spot); m = np.array(ob.matrix_world); spot = spot.reshape(-1, 3) @ m[:3, :3].T + m[:3, 3]; way = way @ m[:3, :3].T
    me.calc_loop_triangles(); tris = np.array([t.loops[:] for t in me.loop_triangles]); part = np.array([me.materials[t.material_index].name.startswith('Head') for t in me.loop_triangles])
    # Corners that are the same in every way are one
    key = np.concatenate([where[:, None], np.round(uv * 8192), np.round(way * 200)], 1).astype('i8'); _, first, same = np.unique(key, axis=0, return_index=True, return_inverse=True); same = same.reshape(-1)
    tris = same[tris][:, ::-1]; v = where[first]
    w = weight[v]; top = np.argsort(-w, 1)[:, :4]; four = np.take_along_axis(w, top, 1); four /= np.maximum(four.sum(1, keepdims=True), 1e-6)
    hands = [i for i, b in enumerate(BONES) if 'Hand' in b or 'Finger' in b]; glove = np.clip(w[:, hands].sum(1), 0, 1)
    out = b''.join(struct.pack('<3f', *unity(at[b])) for b in BONES)
    out += struct.pack('<iii', len(first), int((~part).sum()) * 3, int(part.sum()) * 3)
    out += unity(spot[v]).astype('<f4').tobytes() + unity(way[first]).astype('<f4').tobytes() + uv[first].astype('<f4').tobytes() + top.astype('u1').tobytes() + four.astype('<f4').tobytes() + glove.astype('<f4').tobytes()
    out += tris[~part].astype('<i4').tobytes() + tris[part].astype('<i4').tobytes()
    print(f'{name}: {len(first)} corners, {len(tris)} triangles, {max(at.values(), key=lambda p: p[2])[2]:.2f} m'); return out


def main():
    data = struct.pack('<ii', len(PEOPLE), len(BONES))
    for k, name in enumerate(PEOPLE):
        data += person(name)
        for part in ('Body', 'Head'):
            for kind in ('Color', 'Normal'):
                im = Image.open(os.path.join(STORE, name, 'Textures', f'{name}_{part}_{kind}.jpg')).convert('RGB')
                im.resize((1024, 1024), Image.LANCZOS).save(os.path.join(OUT, f'Person{k}{part}{kind}.jpg'), quality=88)
    with open(os.path.join(OUT, 'People.bytes'), 'wb') as f: f.write(gzip.compress(data, 9, mtime=0))
    shutil.copy(os.path.join(STORE, PEOPLE[0], 'LICENSE.txt'), os.path.join(OUT, 'People-LICENSE.txt'))


if __name__ == '__main__': main()
