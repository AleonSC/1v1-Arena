"""Writes the models for this mockup into models/: the fighters as they are in the game, the clean ones, and some of the arena.

    python3 build.py                     all of them
    python3 build.py KilnClean Basin     only these

Needs the same as Art/Skysunder (pip install bpy==5.3.1 numpy pillow). The page's axes are Unity's: y up, front +z, right +x."""
import base64, gzip, json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
os.environ.setdefault('SUNDER_WORK', os.path.join(HERE, 'work'))
sys.path[:0] = [HERE, os.path.join(HERE, '..', '..', 'Art', 'Skysunder')]
sys.dont_write_bytecode = True
from base import *
import base
HERE = os.path.dirname(os.path.abspath(__file__))  # base has one too

SMALL = 6000.0  # steps in a metre


def pack(name, model, step=SMALL):
    kit.clear()
    base.now[:] = [name if name in base.FORMS else 'Kiln', 0]
    _, obs = model.objects(False)
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    parts, blob, tris = [], b'', 0
    for ob in obs:
        me = ob.evaluated_get(dg).to_mesh()
        me.calc_loop_triangles()
        nl, nv, nt = len(me.loops), len(me.vertices), len(me.loop_triangles)
        at_ = np.empty(nl, np.int32); me.loops.foreach_get('vertex_index', at_)
        co = np.empty(nv * 3, np.float32); me.vertices.foreach_get('co', co); co = co.reshape(-1, 3)
        no = np.empty(nl * 3, np.float32); me.corner_normals.foreach_get('vector', no); no = no.reshape(-1, 3)
        col = np.empty(nl * 4, np.float32)
        data = me.color_attributes['Col'].data
        data.foreach_get('color_srgb', col); col = col.reshape(-1, 4)
        tri = np.empty(nt * 3, np.int32); me.loop_triangles.foreach_get('loops', tri)
        # for the ink round it: one way out for all that lie on the same spot
        area = np.empty(nt, np.float32); me.loop_triangles.foreach_get('area', area)
        fn = np.empty(nt * 3, np.float32); me.loop_triangles.foreach_get('normal', fn); fn = fn.reshape(-1, 3)
        spot = np.unique(np.round(co * 2000).astype(np.int32), axis=0, return_inverse=True)[1].ravel()
        out = np.zeros((spot.max() + 1, 3))
        t3 = tri.reshape(-1, 3)
        for k in range(3):
            a, b, c = co[at_[t3[:, k]]], co[at_[t3[:, (k + 1) % 3]]], co[at_[t3[:, (k + 2) % 3]]]
            u, v = b - a, c - a
            ang = np.arccos(np.clip((u * v).sum(1) / np.maximum(np.linalg.norm(u, axis=1) * np.linalg.norm(v, axis=1), 1e-9), -1, 1))
            np.add.at(out, spot[at_[t3[:, k]]], fn * ang[:, None])
        ln = np.linalg.norm(out, axis=1)
        out = np.where(ln[:, None] > 1e-6, out / np.maximum(ln, 1e-9)[:, None], 0)[spot][at_]
        turn = lambda v: np.stack([-v[:, 0], v[:, 2], -v[:, 1]], 1)
        P = np.round(turn(co[at_]) * step).astype(np.int16)
        ten = lambda v: sum((np.round(turn(v)[:, k] * 511).astype(np.int64) & 1023) << (10 * k) for k in range(3)).astype(np.uint32)  # ten bits for each way
        C = np.round(np.clip(col, 0, 1) * 255).astype(np.uint8)
        row = np.zeros(nl, dtype=[('p', '<i2', 3), ('z', '<i2'), ('n', '<u4'), ('o', '<u4'), ('c', 'u1', 4)])
        row['p'], row['c'] = P, C
        row['n'], row['o'] = ten(no), ten(out)
        raw = row.view(np.dtype((np.void, row.dtype.itemsize)))
        only, where = np.unique(raw, return_inverse=True)
        ix = where.ravel()[tri].astype('<u4')
        order = np.full(len(only), -1, np.int64)  # in the order they are used: packs smaller, draws faster
        first = np.unique(ix, return_index=True)
        rank = first[0][np.argsort(first[1])]
        order[rank] = np.arange(len(rank))
        verts = only[rank].tobytes(); ix = order[ix].astype('<u4').tobytes()
        parts.append(dict(name=ob.name.split('_')[0], v=len(rank), i=len(ix) // 4))
        blob += verts + ix; tris += nt
    os.makedirs(os.path.join(HERE, 'models'), exist_ok=True)
    path = os.path.join(HERE, 'models', name + '.js')
    with open(path, 'w') as f:
        f.write('(window.MODELS=window.MODELS||{}).%s=%s;\n' % (name, json.dumps(dict(step=step, parts=parts, data=base64.b64encode(gzip.compress(blob, 9, mtime=0)).decode()), separators=(',', ':'))))
    print(f'{name:10} {tris:6} triangles, {len(parts):3} parts, {os.path.getsize(path) >> 10} KB', flush=True)


def arena():
    import basin
    full = basin.Basin()
    few = kit.Model('Basin')
    few.bins = {k: b for k, b in full.bins.items() if k[0].startswith('Column') or k[0] in ('Rim', 'Flats')}
    return few


def make(name):
    import kiln, tarn
    if name == 'Basin':
        return pack(name, arena(), 100.0)
    if name.endswith('Clean'):
        import clean
        return pack(name, getattr(clean, name[:-5])())
    pack(name, getattr({'Kiln': kiln, 'Tarn': tarn}[name], name)())


if __name__ == '__main__':
    for n in sys.argv[1:] or ('Kiln', 'Tarn', 'KilnClean', 'TarnClean', 'Basin'):
        make(n)
