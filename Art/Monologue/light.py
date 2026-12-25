"""Lights the lair once, in Blender, so that Unity only has to look it up. In this order:

    python3 light.py build     everything that stands still, with its light-map coordinates  -> work/lair.blend and Lair.fbx
    python3 light.py still     the light on it                                    \\
    python3 light.py gloss     what its floors and metal mirror, from the front    } side by side if you like
    python3 light.py air       the light where people walk, floor by floor        /
    python3 light.py pack      -> Light.png, Gloss.png, Air.png

All three come out as sqrt(light / 6).
"""
import sys, time
from base import *
import bake  # Heist's: ../Heist/bake.py
import lair

SIZE, MOST = 2048, 6.0
AIR, SPAN = (128, 112), (-22.0, 16.0, -4.0, 30.0)   # texels, and what they cover: x from, to, height from, to
BLEND = os.path.join(WORK, 'lair.blend')
SHINING = ('Glow', 'Sky', 'Screen', 'Water', 'Pane')


def sizes(v, f):
    """How big each loose piece should be on the light map: small things and far-away rock get less."""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    e = np.concatenate([f[:, :2], f[:, 1:]])
    count, which = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(len(v), len(v))), directed=False)
    lo, hi = np.full((count, 3), 1e9), np.full((count, 3), -1e9)
    np.minimum.at(lo, which, v); np.maximum.at(hi, which, v)
    big = (hi - lo).max(1)
    k = np.ones(count)
    k[big < 0.6] = 0.7; k[big < 0.25] = 0.4
    k[lo[:, 1] < -BACK - 0.3] = 0.3                                  # behind the henchmen's doors
    k[lo[:, 1] > 1.35] = 0.1                                         # the face of the cut: black paint
    return k[which][:, None].astype(np.float32)


def build():
    import xatlas
    kit.clear()
    t = time.time()
    m = lair.Lair()
    made = [kit.build(f'{part}_{mat}', b, mat) for (part, mat), b in sorted(m.bins.items())]
    for o in made:
        tri = o.modifiers.new('tri', 'TRIANGULATE'); tri.keep_custom_normals = True
    dg = bpy.context.evaluated_depsgraph_get()
    for o in made:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg)
        me.name = o.name; o.modifiers.clear(); o.data = me
    before = sum(len(o.data.polygons) for o in made)
    # bake.seen keeps what another surface can see: a box round everything stands in for whoever looks in from outside.
    b = Model('Box'); b.box((0, 0, 12), (90, 60, 60), 'Paint', '#000000')
    box = kit.build('Box', b.bins[('Body', 'Paint')], 'Paint'); box.data.flip_normals()
    tri = box.modifiers.new('tri', 'TRIANGULATE'); box.data = bpy.data.meshes.new_from_object(box.evaluated_get(bpy.context.evaluated_depsgraph_get())); box.modifiers.clear()
    whole = {o: o.data.copy() for o in made if o.name.startswith('Rock')}  # it is jagged, and few triangles anyway: keep all of it
    gone = bake.seen([o for o in made if not o.name.startswith('Night')] + [box])
    bpy.data.objects.remove(box)
    for o, me in whole.items(): o.data = me
    print(f'{gone} of {before} triangles hidden and taken out, {time.time() - t:.0f}s', flush=True)
    lit = [o for o in made if o.name.split('_')[-1] not in SHINING]
    atlas = xatlas.Atlas()
    for o in lit:
        me = o.data
        v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v)
        f = np.empty(len(me.loops), np.uint32); me.loops.foreach_get('vertex_index', f)
        v, f = v.reshape(-1, 3), f.reshape(-1, 3)
        atlas.add_mesh(v * (0.2 if o.name.startswith('Rock') else 0.35 if o.name.startswith('Tank') else sizes(v, f)), f)
    c, p = xatlas.ChartOptions(), xatlas.PackOptions()
    c.max_iterations, c.normal_deviation_weight, c.max_cost = 1, 1.0, 4.0
    p.resolution, p.padding, p.bilinear, p.rotate_charts = SIZE, 2, True, True
    lo, hi, p.texels_per_unit = 8.0, 200.0, 26.0
    for _ in range(8):
        atlas.generate(c, p)
        print(f'{p.texels_per_unit:.1f} texels a metre: {atlas.atlas_count} page(s), {atlas.chart_count} charts, {atlas.utilization:.0%} full, {time.time() - t:.0f}s', flush=True)
        if atlas.atlas_count == 1:
            lo = p.texels_per_unit
            if hi - lo < 1.5: break
        else:
            hi = p.texels_per_unit
            if hi - lo < 1.5:
                p.texels_per_unit = lo; atlas.generate(c, p); break
        p.texels_per_unit = (lo + hi) / 2 if hi < 200 else lo * 1.25
    for i, o in enumerate(lit):
        _, idx, uv = atlas.get_mesh(i)
        o.data.uv_layers.new(name='Light').data.foreach_set('uv', uv[idx.ravel()].astype(np.float32).ravel())
    for o in made:
        if 'Light' not in o.data.uv_layers: o.data.uv_layers.new(name='Light')
        o.data.uv_layers['UVMap'].active_render = True
    root = bpy.data.objects.new('Lair', None); bpy.context.scene.collection.objects.link(root)
    for o in made: o.parent = root
    kit.export('Lair', [root] + made)
    print('Lair.fbx', os.path.getsize(os.path.join(OUT, 'Lair.fbx')) >> 10, f'KB, {sum(len(o.data.polygons) for o in made)} triangles, {time.time() - t:.0f}s', flush=True)
    # What throws a shadow but moves in the game: lids and trapdoors, shut.
    import traps
    for f, kind, x in lair.slots():
        for s in (0, 180):
            if kind == 'T': b, w = traps.Hatch(), at(spot(x - HATCH / 2 if s == 0 else x + HATCH / 2, f * PITCH, 0), (0, 0, s))
            elif kind == 'S': b, w = traps.SharkLid(), at(spot(x, f * PITCH, 0), (0, 0, s))
            else: continue
            for (part, mat), q in b.bins.items():
                if mat != 'Pane': kit.build('Lid', q, mat).matrix_world = w
    bpy.context.scene['lamps'] = repr(lair.LAMPS)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)


def begin(samples):
    bpy.ops.wm.open_mainfile(filepath=BLEND)
    for im in bpy.data.images: im.alpha_mode = 'CHANNEL_PACKED'
    sc = bake.cycles(samples)
    sc.world.node_tree.nodes['Background'].inputs[0].default_value = (0.01, 0.012, 0.03, 1)
    sc.cycles.use_light_tree = True
    for p, w, d, watts, col, face in eval(sc['lamps']):
        l = bpy.data.lights.new('L', 'AREA'); l.shape, l.size, l.size_y, l.energy, l.color = 'RECTANGLE', w, d, watts, [c ** 2.2 for c in col]
        o = bpy.data.objects.new('L', l); o.location = p; sc.collection.objects.link(o); o.visible_camera = False
        o.rotation_euler = Vector((-face[0], face[1], face[2])).to_track_quat('-Z', 'Y').to_euler()
    # The evening, from the front left, on the mountain and a little on the rooms.
    l = bpy.data.lights.new('Dusk', 'SUN'); l.energy, l.angle, l.color = 0.9, math.radians(20), (1, 0.62, 0.55)
    o = bpy.data.objects.new('Dusk', l); sc.collection.objects.link(o); o.rotation_euler = Vector(spot(0.75, -0.35, 0.6)).to_track_quat('-Z', 'Y').to_euler()
    for o in bpy.data.objects:
        if o.name.split('_')[-1] in ('Sky', 'Water'): o.visible_shadow = o.visible_diffuse = o.visible_glossy = False
    for m in bpy.data.materials:  # bumps and scratches are finer than the light map, and the shader's business
        if m.use_nodes:
            for b in [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED']:
                for name in ('Normal', 'Roughness'):
                    for k in list(b.inputs[name].links): m.node_tree.links.remove(k)
                b.inputs['Roughness'].default_value = 1 - 0.95 * kit.MATERIALS.get(m.name, (0, 0, 0.5, 0))[2]
        if m.name == 'Glow': [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'][0].inputs['Emission Strength'].default_value = 5
    return sc


def dull(sc):
    """Every surface as dull paint: what counts is how much light arrives. What glows doesn't count, the lamps stand in for it."""
    for m in bpy.data.materials:
        if m.use_nodes:
            for b in [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED']:
                for name, v in (('Metallic', 0), ('Specular IOR Level', 0), ('Emission Strength', 0)):
                    for k in list(b.inputs[name].links): m.node_tree.links.remove(k)
                    b.inputs[name].default_value = v


def picture(w, h):
    im = bpy.data.images.new('bake', w, h, float_buffer=True, alpha=True)
    im.colorspace_settings.name = 'Non-Color'
    return im


def onto(objs, im, kind='DIFFUSE', clear=True):
    for o in objs:
        for m in o.data.materials:
            nt = m.node_tree
            n = nt.nodes.get('onto') or nt.nodes.new('ShaderNodeTexImage')
            n.name, n.image = 'onto', im
            nt.nodes.active = n
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True); o.data.uv_layers.active = o.data.uv_layers['Light']
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.bake(type=kind, pass_filter={'DIRECT', 'INDIRECT'}, margin=0, use_clear=clear, uv_layer='Light')
    return im


def lit(part=None):
    return [o for o in bpy.data.objects if o.type == 'MESH' and o.name.split('_')[-1] not in SHINING and o.data.uv_layers.get('Light') and not o.name.startswith('Lid') and (part is None or o.name.startswith(part + '_'))]


def still(samples=64):
    t = time.time()
    dull(begin(samples))
    np.savez_compressed(os.path.join(WORK, 'still.npz'), a=bake.pixels(onto(lit(), picture(SIZE, SIZE))).astype(np.float16))
    print(f'still {time.time() - t:.0f}s', flush=True)


def gloss(samples=32):
    t = time.time()
    sc = begin(samples)
    sc.render.bake.view_from = 'ACTIVE_CAMERA'
    im = picture(SIZE, SIZE)
    for f in range(FLOORS):  # as the game's camera sees each floor, from twice as far, so that both ends look right too
        cam = bpy.data.objects.new('eye', bpy.data.cameras.new('eye')); sc.collection.objects.link(cam); cam.location = spot(0 if f < 4 else 4, f * PITCH + 5.8, -23); sc.camera = cam
        bpy.context.view_layer.update()
        onto(lit(f'F{f}'), im, 'GLOSSY', f == 0)
        print(f'floor {f}: {time.time() - t:.0f}s', flush=True)
    np.savez_compressed(os.path.join(WORK, 'gloss.npz'), a=bake.pixels(im).astype(np.float16))


def air(samples=256):
    t = time.time()
    sc = begin(samples); dull(sc)
    for o in lit('Rock') + lit('Tank'): o.visible_shadow = True
    x0, x1, h0, h1 = SPAN; w, h = AIR
    mat = bpy.data.materials.new('air'); mat.use_nodes = True
    got = []
    for way in ('up', 'front'):
        vs, fs, uv = [], [], []
        for j in range(h):  # one strip of floor for every row, lying at its height, or one sheet for all
            if way == 'front' and j: break
            y = h0 + (h1 - h0) * (j + 0.5) / h
            q = [spot(x0, y, -0.4), spot(x1, y, -0.4), spot(x1, y, 0.4), spot(x0, y, 0.4)] if way == 'up' else [spot(x0, h0, 0), spot(x1, h0, 0), spot(x1, h1, 0), spot(x0, h1, 0)]
            a, b = (j / h, (j + 1) / h) if way == 'up' else (0, 1)
            fs.append([len(vs) + k for k in range(4)]); vs += q; uv += [0, a, 1, a, 1, b, 0, b]
        me = bpy.data.meshes.new('air'); me.from_pydata(vs, [], fs); me.uv_layers.new(name='Light').data.foreach_set('uv', uv); me.materials.append(mat)
        o = bpy.data.objects.new('air', me); sc.collection.objects.link(o)
        for k in ('visible_diffuse', 'visible_glossy', 'visible_transmission', 'visible_shadow', 'visible_volume_scatter'): setattr(o, k, False)
        bpy.context.view_layer.update()
        n = me.polygons[0].normal; print(way, 'faces', tuple(round(v, 2) for v in n))
        got.append(bake.pixels(onto([o], picture(w, h)))[:, :, :3])
    np.savez_compressed(os.path.join(WORK, 'air.npz'), up=got[0].astype(np.float16), front=got[1].astype(np.float16))
    print(f'air {time.time() - t:.0f}s', [g.mean((0, 1)).round(3).tolist() for g in got], flush=True)


def middle(img, cover, rounds):
    """Every texel becomes the middle one of the nine it is among: no speck survives, light or dark, but edges do."""
    v = np.where(cover, img, np.nan).astype(np.float32)
    for _ in range(rounds):
        out = v.copy()
        for y in range(0, SIZE, 256):  # a strip at a time
            strip = np.pad(v, 1, constant_values=np.nan)[y:y + 258]
            near = np.stack([strip[1 + dy:strip.shape[0] - 1 + dy, 1 + dx:SIZE + 1 + dx] for dy in (-1, 0, 1) for dx in (-1, 0, 1)])
            near.sort(0)  # nan goes last
            n = (~np.isnan(near)).sum(0)
            out[y:y + 256] = np.take_along_axis(near, np.maximum(n - 1, 0)[None] // 2, 0)[0]
        v = np.where(cover, out, np.nan)
    return np.nan_to_num(v)


def slivers():
    """Triangles so narrow in the picture that no texel's middle falls in them: where they are in it, and where in it they
    could borrow from."""
    from mathutils.kdtree import KDTree
    bpy.ops.wm.open_mainfile(filepath=BLEND)
    out = []
    for o in bpy.data.objects:
        if o.type != 'MESH' or 'Light' not in o.data.uv_layers or o.name.split('_')[-1] in SHINING or o.name.startswith('Lid'): continue
        me = o.data; n = len(me.polygons)
        uv = np.empty(len(me.loops) * 2, np.float32); me.uv_layers['Light'].data.foreach_get('uv', uv); uv = uv.reshape(n, 3, 2) * SIZE
        at, way, big = np.empty(n * 3, np.float32), np.empty(n * 3, np.float32), np.empty(n, np.float32)
        me.polygons.foreach_get('center', at); me.polygons.foreach_get('normal', way); me.polygons.foreach_get('area', big); at, way = at.reshape(-1, 3), way.reshape(-1, 3)
        # Does the middle of any texel fall inside?
        good = np.zeros(n, bool)
        for i, t in enumerate(uv):
            lo, hi = np.floor(t.min(0)).astype(int), np.ceil(t.max(0)).astype(int)
            if (hi - lo).max() > 24: good[i] = True; continue
            ys, xs = np.mgrid[lo[1]:hi[1] + 1, lo[0]:hi[0] + 1]; p = np.stack([xs.ravel() + 0.5, ys.ravel() + 0.5], 1)
            s = np.stack([(t[(k + 1) % 3] - t[k])[0] * (p - t[k])[:, 1] - (t[(k + 1) % 3] - t[k])[1] * (p - t[k])[:, 0] for k in range(3)])
            good[i] = ((s >= 0).all(0) | (s <= 0).all(0)).any()
        bad = np.flatnonzero(~good & (big > 0.002)); fine = np.flatnonzero(good)
        if not len(bad) or not len(fine): continue
        tree = KDTree(len(fine))
        for k, i in enumerate(fine): tree.insert((*(at[i] + way[i] * 0.6),), k)  # facing the same way counts for a lot
        tree.balance()
        for i in bad: out.append((uv[i], uv[fine[tree.find((*(at[i] + way[i] * 0.6),))[1]]].mean(0)))
    print(len(out), 'triangles were too narrow for the picture')
    return out


def mend(img, cover, narrow):
    """Gives the texels those lie on the light of the nearest neighbour that has some."""
    img, has = img.copy(), cover.copy()
    for t, there in narrow:
        x, y = (np.clip(int(v), 0, SIZE - 1) for v in there)
        lo, hi = np.floor(t.min(0) - 0.6).astype(int), np.ceil(t.max(0) + 0.6).astype(int)
        for v in range(max(0, lo[1]), min(SIZE, hi[1] + 1)):
            for u in range(max(0, lo[0]), min(SIZE, hi[0] + 1)):
                if not cover[v, u]: img[v, u] = img[y, x]; has[v, u] = True
    return img, has


def pack():
    from PIL import Image
    code = lambda a: np.sqrt(np.clip(a / MOST, 0, 1))

    def save(name, a):
        Image.fromarray((np.clip(a[::-1], 0, 1) * 255 + 0.5).astype(np.uint8), 'RGB').save(os.path.join(OUT, name + '.png'), optimize=True)
    narrow = slivers()
    light = np.load(os.path.join(WORK, 'still.npz'))['a'].astype(np.float32); cover = light[..., 3] > 0.5
    for name, src, rounds in (('Light', 'still', 1), ('Gloss', 'gloss', 3)):
        raw = np.load(os.path.join(WORK, src + '.npz'))['a'].astype(np.float32)
        # Where Blender found nothing to mirror, such as out in the open air, plain light will do.
        raw = np.where(raw[..., 3:] > 0.5, raw[..., :3], light[..., :3])
        one = np.stack([bake.denoise(middle(raw[..., i], cover, rounds), cover) for i in range(3)], -1)
        print(name, 'cover', cover.mean().round(2), 'mean', raw[cover].mean(0).round(3), '99%', np.percentile(raw[cover], 99, 0).round(2))
        save(name, bake.spread(*mend(code(one), cover, narrow)))
    z = np.load(os.path.join(WORK, 'air.npz')); a = 0.55 * z['up'].astype(np.float32) + 0.75 * z['front'].astype(np.float32)
    for _ in range(2):
        q = np.pad(a, ((1, 1), (1, 1), (0, 0)), 'edge'); a = (q[1:-1, 1:-1] * 4 + q[1:-1, :-2] * 2 + q[1:-1, 2:] * 2) / 8
    print('air', a.mean((0, 1)).round(3), a.max().round(2)); save('Air', code(a))
    print({n: os.path.getsize(os.path.join(OUT, n + '.png')) >> 10 for n in ('Light', 'Gloss', 'Air')}, 'KB')


if __name__ == '__main__':
    dict(build=build, still=still, gloss=gloss, air=air, pack=pack)[sys.argv[1]](*[int(a) for a in sys.argv[2:]])
