"""Paints the masks: colours, wrinkles, and the shadows that they throw on themselves, which the game doesn't work out.

    python3 maskbake.py              all twelve, some minutes
    python3 maskbake.py Horse Bag    only these, the others stay as they were
    python3 maskbake.py --rough ...  quicker, with grain in the shadows

masks.py says what each looks like. Out come Masks.png (colour, with smoothness in alpha) and MasksBumps.png for the game, and masks.npz here,
the finished shapes, that Masks() in masks.py reads. After this: python3 export.py Wear. Each mask has squares of its own on the picture.
"""
import subprocess, time
from soft import *
import masks
from masks import NAMES
from PIL import Image
from scipy.ndimage import distance_transform_edt, gaussian_filter

SIZE, CELL_ = 2048, 512
ROOM = dict(Pumpkin=2, Horse=2, Shark=2, Bag=1, Telly=1, Gorilla=2, Frog=1, Duck=1, Luchador=1, Disco=0, Alien=1, Burger=2)  # squares: 16 is all there is
STORE = os.path.join(HERE, 'masks.npz')
to_light = lambda c: np.where(c <= 0.04045, c / 12.92, ((np.maximum(c, 0) + 0.055) / 1.055) ** 2.4)
to_paint = lambda c: np.where(c <= 0.0031308, c * 12.92, 1.055 * np.maximum(c, 1e-9) ** (1 / 2.4) - 0.055)


def unwrap(k, pages):
    """Texture coordinates on `pages` squares side by side, as many texels to a metre as fit."""
    import xatlas
    atlas, V_ = xatlas.Atlas(), []
    for one in k.coats: b = k.m.bins[(one.part, 'Masks')]; f = np.array(b['f'][one.rows[1]:one.rows[3]]); atlas.add_mesh(np.array(b['v'], np.float32), f.astype(np.uint32)); V_.append(f)
    c, p = xatlas.ChartOptions(), xatlas.PackOptions(); c.max_iterations, c.normal_deviation_weight, c.max_cost, c.straightness_weight = 2, 1.0, 6.0, 3.0; p.resolution, p.padding, p.bilinear, p.rotate_charts, p.bruteForce = CELL_, 2, True, True, True
    lo, hi, p.texels_per_unit = 100.0, 0, 700.0
    for _ in range(14):
        atlas.generate(c, p); ok = atlas.atlas_count <= pages
        if ok: lo = p.texels_per_unit
        else: hi = p.texels_per_unit
        if hi and hi - lo < lo * 0.012: break
        p.texels_per_unit = (lo + hi) / 2 if hi else lo * 1.25
    if not ok: p.texels_per_unit = lo; atlas.generate(c, p)
    out = []
    for i in range(len(k.coats)):
        _, idx, uv = atlas.get_mesh(i); page = atlas.get_mesh_vertex_assignment(i)[0]; q = uv * np.array((atlas.width, atlas.height)) / CELL_; q[:, 0] += page; out.append(q[idx].reshape(-1, 3, 2))
        if k.coats[i].alike: out[-1] = np.concatenate([out[-1], out[-1][:, ::-1]])  # the mirror image is on the same spot
    return [np.concatenate([f, f[:, ::-1] + (c.rows[2] - c.rows[0])]) if c.alike else f for f, c in zip(V_, k.coats)], out, lo, atlas.chart_count


def texels(uv, w, h):
    """Which triangle each texel is on, and where on it: (rows, columns, triangle, shares of its corners)."""
    p = uv * CELL_; lo, hi = np.floor(p.min(1) - 0.5).astype(int), np.ceil(p.max(1) + 0.5).astype(int); n = np.maximum(hi - lo, 1); count = n[:, 0] * n[:, 1]; t = np.repeat(np.arange(len(p)), count)
    i = np.arange(count.sum()) - np.repeat(np.cumsum(count) - count, count); x, y = lo[t, 0] + i % n[t, 0], lo[t, 1] + i // n[t, 0]; q = np.stack([x + 0.5, y + 0.5], 1)
    a, b, c = p[t, 0], p[t, 1], p[t, 2]; area = lambda u, v, w_: (v[:, 0] - u[:, 0]) * (w_[:, 1] - u[:, 1]) - (v[:, 1] - u[:, 1]) * (w_[:, 0] - u[:, 0]); d = area(a, b, c); d = np.where(np.abs(d) < 1e-9, 1e-9, d)
    s = np.stack([area(b, c, q) / d, area(c, a, q) / d], 1); s = np.concatenate([s, 1 - s.sum(1, keepdims=True)], 1); worst = s.min(1); ok = (worst > -0.001) & (x >= 0) & (x < w) & (y >= 0) & (y < h); return y[ok], x[ok], t[ok], np.clip(s[ok], 0, 1)


def one(name, samples):
    """Makes a mask and paints it: work/mask-NAME.pickle."""
    import pickle
    t0 = time.time(); kit.clear(); m = Skin(name); k = masks.carve(m, name); pages = ROOM[name]; w, h = max(1, pages) * CELL_, CELL_; per = charts = 0
    assert bool(pages) == bool(k.coats), name + ' needs room on the picture'
    if pages:
        F, UV, per, charts = unwrap(k, pages)
        for (part, mat), b in m.bins.items():
            if mat == 'Masks': b['twin'] = np.concatenate([np.arange(len(u) * 3) >= (len(u) * 3 // 2 if c.alike else len(u) * 3) for u, c in zip(UV, k.coats) if c.part == part])
            if mat == 'Masks': b['uv'] = np.concatenate([(u / (pages, 1)).reshape(-1, 2) for u, c in zip(UV, k.coats) if c.part == part]); assert len(b['uv']) == len(b['f']) * 3
    print(f'{name}: made, {m.faces()} triangles, {per:.0f} texels a metre, {charts} charts, {time.time() - t0:.0f}s', flush=True)
    light = shadows(m, w, h, samples); print(f'{name}: lit, {time.time() - t0:.0f}s', flush=True)
    colour, shine, bumps, cover = np.zeros((h, w, 3)), np.zeros((h, w)), np.zeros((h, w, 3)), np.zeros((h, w), bool); bumps[..., 2] = 1; colour[:] = 0.5
    for f, u, c in zip(*(F, UV, k.coats) if pages else ((), (), ())):
        if c.alike: f, u = f[:len(f) // 2], u[:len(u) // 2]
        b, up = m.bins[(c.part, 'Masks')], np.array((0, 0, c.off)); V = np.array(b['v']); have = m.normals[(c.part, 'Masks')]; N_ = np.array([have[i] for i in range(len(V))]); y, x, t, s = texels(u, w, h); T = V[f] - up
        P = np.einsum('ij,ijk->ik', s, T[t]); n = np.einsum('ij,ijk->ik', s, N_[f][t]); n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
        if c.shape: Q_ = settle(c.shape, P, 3); near = np.linalg.norm(Q_ - P, axis=1) < 0.004; Q_ = np.where(near[:, None], Q_, P); true = np.where(near[:, None], slope(c.shape, Q_, 0.0006), n)
        else: Q_, true = P, n
        if c.bump:
            e = 0.0004; g = np.stack([c.bump(Q_ + d) - c.bump(Q_ - d) for d in np.eye(3) * e], 1) / (2 * e); true = true - (g - np.einsum('ij,ij->i', g, true)[:, None] * true); true /= np.linalg.norm(true, axis=1, keepdims=True)
        # The same axes as Bumped() in Den.shader has them.
        e1, e2, d1, d2 = (T[:, 1] - T[:, 0])[t], (T[:, 2] - T[:, 0])[t], (u[:, 1] - u[:, 0])[t], (u[:, 2] - u[:, 0])[t]; a, b_ = np.cross(e2, n), np.cross(n, e1); tu, tv = a * d1[:, :1] + b_ * d2[:, :1], a * d1[:, 1:] + b_ * d2[:, 1:]
        long = np.sqrt(np.maximum(np.einsum('ij,ij->i', tu, tu), np.einsum('ij,ij->i', tv, tv))) * np.sign(np.einsum('ij,ij->i', e1, a)); long = np.where(np.abs(long) < 1e-12, 1e-12, long)[:, None]; tu, tv = tu / long, tv / long
        out = np.maximum(np.einsum('ij,ij->i', true, n), 0.25)[:, None]; q = (true - np.einsum('ij,ij->i', true, n)[:, None] * n) / out; uu, uv_, vv, qu, qv = (np.einsum('ij,ij->i', *v) for v in ((tu, tu), (tu, tv), (tv, tv), (q, tu), (q, tv)))
        det = uu * vv - uv_ * uv_; det = np.where(np.abs(det) < 1e-4, 1e9, det); B_ = np.stack([(qu * vv - qv * uv_) / det, (qv * uu - qu * uv_) / det, np.ones(len(det))], 1); bumps[y, x] = B_ / np.linalg.norm(B_, axis=1, keepdims=True)
        colour[y, x] = to_light(np.clip(c.colour(Q_), 0, 1)); shine[y, x] = c.gloss(Q_); cover[y, x] = True
    if pages:
        l, k_ = light * cover[..., None], cover.astype(float); l = np.stack([gaussian_filter(l[..., i], 0.8) for i in range(3)], -1) / np.maximum(gaussian_filter(k_, 0.8), 1e-3)[..., None]
        colour = colour * np.clip(l, 0, 2.5); shine = shine * (0.35 + 0.65 * np.clip(l.mean(-1) * 1.3, 0, 1)); i = distance_transform_edt(~cover, return_distances=False, return_indices=True); colour, shine, bumps = colour[tuple(i)], shine[tuple(i)], bumps[tuple(i)]
    for b in m.bins.values(): b.pop('twin', None)
    pickle.dump(dict(bins=m.bins, normals=m.normals, stiff=m.stiff, colour=np.clip(to_paint(colour), 0, 1).astype(np.float32), shine=shine.astype(np.float32), bumps=bumps.astype(np.float32)), open(os.path.join(WORK, f'mask-{name}.pickle'), 'wb'))
    print(f'{name}: painted, {time.time() - t0:.0f}s', flush=True)


def shadows(m, w, h, samples):
    """The light that gets to every texel when it comes from all round, with what bounces about in there. What isn't on the picture gets it in its corners' colours."""
    sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = samples; sc.cycles.use_adaptive_sampling = False; sc.cycles.max_bounces = sc.cycles.diffuse_bounces = 5; sc.render.threads_mode, sc.render.threads = 'FIXED', max(1, (os.cpu_count() or 4) // int(os.environ.get('SHARE', 1)))
    world = bpy.data.worlds.new('w'); world.use_nodes = True; world.node_tree.nodes['Background'].inputs[0].default_value = (1, 1, 1, 1); sc.world = world; im = bpy.data.images.new('light', w, h, float_buffer=True); im.colorspace_settings.name = 'Non-Color'; made = []
    for (part, mat), b in sorted(m.bins.items()):
        me = bpy.data.meshes.new(f'{part}_{mat}'); me.from_pydata([(x, y, z + (NECK if part in m.stiff else 0)) for x, y, z in b['v']], [], b['f']); uv = np.array(b['uv'], np.float32); uv[b.get('twin', slice(0))] += 7; me.uv_layers.new(name='UVMap').data.foreach_set('uv', uv.ravel()); me.polygons.foreach_set('use_smooth', [True] * len(b['f']))
        me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER').data.foreach_set('color_srgb', np.array(b['c'], np.float32).ravel()); have = m.normals.get((part, mat))
        ma = bpy.data.materials.new(me.name); ma.use_nodes = True; nt = ma.node_tree; nt.nodes.clear(); col = nt.nodes.new('ShaderNodeVertexColor'); col.layer_name = 'Col'; out = nt.nodes.new('ShaderNodeOutputMaterial')
        if mat == 'Glow': sh = nt.nodes.new('ShaderNodeEmission'); sh.inputs[1].default_value = 1.6
        else: sh = nt.nodes.new('ShaderNodeBsdfDiffuse')
        nt.links.new(col.outputs[0], sh.inputs[0]); nt.links.new(sh.outputs[0], out.inputs[0])
        if mat == 'Masks': n = nt.nodes.new('ShaderNodeTexImage'); n.image = im; nt.nodes.active = n
        me.materials.append(ma); ob = bpy.data.objects.new(me.name, me); sc.collection.objects.link(ob); made.append((ob, part, mat, b))
        if have and mat == 'Masks': me.normals_split_custom_set([have[i] for f in b['f'] for i in f])
    def bake(obs):
        bpy.ops.object.select_all(action='DESELECT')
        for o in obs: o.select_set(True)
        bpy.context.view_layer.objects.active = obs[0]; bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT', 'INDIRECT'}, margin=0, use_clear=True)
    painted = [o for o, _, mat, _ in made if mat == 'Masks']; light = np.ones((h, w, 3))
    if painted: bake(painted); a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); light = a.reshape(h, w, 4)[..., :3].astype(float)
    sc.render.bake.target = 'VERTEX_COLORS'; sc.cycles.samples = max(64, samples)
    for o, part, mat, b in made:
        if mat in ('Masks', 'Glow', 'Mirror'): continue
        me = o.data; ca = me.color_attributes.new('Light', 'FLOAT_COLOR', 'POINT'); me.color_attributes.active_color = ca; bake([o]); a = np.empty(len(me.vertices) * 4, np.float32); me.color_attributes['Light'].data.foreach_get('color', a); l = np.clip(a.reshape(-1, 4)[:, :3], 0.22, 1.0)
        from scipy.sparse import coo_matrix
        from scipy.sparse.csgraph import connected_components
        E_ = np.array([(x, y) for f in b['f'] for x, y in zip(f, f[1:] + f[:1])]); V = np.array(b['v']); _, of = connected_components(coo_matrix((np.ones(len(E_)), E_.T), (len(V), len(V)))); long = np.zeros(of.max() + 1); np.maximum.at(long, of[E_[:, 0]], np.linalg.norm(V[E_[:, 0]] - V[E_[:, 1]], axis=1))
        l[long[of] > 0.034] = 1  # too few corners to show a shadow with
        c = np.array(b['c']); i = np.array([v for f in b['f'] for v in f]); c[:, :3] = to_paint(to_light(c[:, :3]) * l[i]); b['c'] = [tuple(v) for v in c]
    return light


def together():
    """Everything on one picture, and in one file."""
    import pickle
    whole, bumps = np.zeros((SIZE, SIZE, 4), np.float32), np.zeros((SIZE, SIZE, 3), np.float32); bumps[..., 2] = 1; whole[..., :3] = 0.5; at_ = 0; out, stiff = {}, []; n = SIZE // CELL_
    for name in NAMES:
        d = pickle.load(open(os.path.join(WORK, f'mask-{name}.pickle'), 'rb')); stiff += sorted(d['stiff']); place = [divmod(at_ + i, n) for i in range(ROOM[name])]; at_ += ROOM[name]
        for i, (row, col) in enumerate(place): s = slice(row * CELL_, (row + 1) * CELL_), slice(col * CELL_, (col + 1) * CELL_); q = slice(i * CELL_, (i + 1) * CELL_); whole[s] = np.concatenate([d['colour'][:, q], d['shine'][:, q, None]], -1); bumps[s] = d['bumps'][:, q]
        for (part, mat), b in d['bins'].items():
            uv = np.array(b['uv'], np.float32)
            if mat == 'Masks': u = uv.reshape(-1, 3, 2) * (len(place), 1); page = np.clip(np.floor(u.mean(1)[:, 0]).astype(int), 0, len(place) - 1); rc = np.array(place)[page]; uv = ((u + np.stack([rc[:, 1] - page, rc[:, 0]], 1)[:, None]) / n).reshape(-1, 2).astype(np.float32)
            if mat == 'Masks': b['c'] = np.broadcast_to((1.0, 1.0, 1.0, 0.0), (len(b['c']), 4))  # the picture has it all
            have = d['normals'].get((part, mat)) or {}; key = f'{part}|{mat}|'; f = b['f']
            out.update({key + 'v': np.array(b['v'], np.float32), key + 'n': np.array([len(q) for q in f], np.uint8), key + 'f': np.array([i for q in f for i in q], np.uint16 if len(b['v']) < 65536 else np.uint32), key + 'uv': uv, key + 'c': (np.array(b['c']) * 255 + 0.5).clip(0, 255).astype(np.uint8), key + 's': np.array(b['s'], bool), key + 'e': np.array(sorted(b['e']), np.uint32).reshape(-1, 2),
                        key + 'i': np.array(list(have), np.uint32), key + 'o': np.array(list(have.values()), np.float32).reshape(-1, 3)})
    np.savez_compressed(STORE, stiff=np.array(stiff), **out)
    Image.fromarray((np.clip(whole[::-1], 0, 1) * 255 + 0.5).astype(np.uint8), 'RGBA').save(os.path.join(OUT, 'Masks.png'), optimize=True); Image.fromarray(((bumps[::-1] * 0.5 + 0.5) * 255 + 0.5).clip(0, 255).astype(np.uint8), 'RGB').save(os.path.join(OUT, 'MasksBumps.png'), optimize=True)
    print('Masks.png', os.path.getsize(os.path.join(OUT, 'Masks.png')) >> 10, 'KB, MasksBumps.png', os.path.getsize(os.path.join(OUT, 'MasksBumps.png')) >> 10, 'KB, masks.npz', os.path.getsize(STORE) >> 10, 'KB')


if __name__ == '__main__':
    args = sys.argv[1:]; rough = '--rough' in args; chosen = [a for a in args if a[0] != '-'] or list(NAMES)
    if '--one' in args: one(chosen[0], 24 if rough else 160); sys.exit()
    assert sum(ROOM.values()) <= (SIZE // CELL_) ** 2; share = min(len(chosen), os.cpu_count() or 4); todo, running, bad = sorted(chosen, key=lambda n: -ROOM[n]), [], []
    while todo or running:
        while todo and len(running) < share: n = todo.pop(0); running.append((n, subprocess.Popen([sys.executable, __file__, '--one', n] + ['--rough'] * rough, env={**os.environ, 'SHARE': str(share), 'OMP_NUM_THREADS': '1', 'OPENBLAS_NUM_THREADS': '1', 'PYTHONWARNINGS': 'ignore'})))
        for r in list(running):
            if r[1].poll() is not None: running.remove(r); bad += [r[0]] * bool(r[1].returncode)
        time.sleep(0.2)
    if bad: sys.exit('went wrong: ' + ', '.join(bad))
    together()
