"""Light and shapes for the page: see attic.py, which calls these by name."""
import base64
from attic import *  # noqa
import attic, bake, garage

SIZE, GAIN, TOP = 2048, 8.0, 6.0
SHEETS = ('garage', 'attic')                  # one light map each
BLEND = os.path.join(WORK, 'attic.blend')
DARK = ('Glow', 'Screen', 'Shade', 'Pane')
O = np.array([MID, 0.0, 0.0])                 # what the page counts from
FRAMES = ['stand'] + ['walk.%d' % k for k in range(8)] + ['climb.0', 'climb.2', 'emote-wave.5', 'cheer.0']


def which_sheet(name): return 'attic' if name.startswith(('Attic', 'Front', 'Hatch')) else 'garage'


def eyes(): return garage.eyes() + [spot(MID + x, -5.5, 1.9) for x in (-2, 0, 2)] + [spot(-9.6, -1.55, y) for y in (UP + 0.6, UP + 1.2)]


def solid(m):
    """Its objects in triangles, with the corners' own directions kept."""
    made = [kit.build(f'{part}_{mat}', b, mat) for (part, mat), b in sorted(m.bins.items())]
    for o in made: t = o.modifiers.new('tri', 'TRIANGULATE'); t.keep_custom_normals = True
    dg = bpy.context.evaluated_depsgraph_get(); dg.update()
    for o in made: me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg); me.name = o.name; o.modifiers.clear(); o.data = me
    return made


def build(_):
    import xatlas
    from light import pieces_
    kit.clear(); t = time.time(); made = []
    for m in (cached('Below', Below), Attic(), Hatch()): made += solid(m)
    hidden = [o for o in made if not o.name.startswith(('Sky', 'Hatch', 'Cord', 'Attic', 'Front', 'Frame'))]; print(sum(len(o.data.polygons) for o in made), 'triangles', f'{time.time() - t:.0f}s', flush=True)
    gone = bake.seen(hidden, eyes()); print(gone, 'of them hidden', f'{time.time() - t:.0f}s', flush=True)
    for sheet in SHEETS:
        lit = [o for o in made if which_sheet(o.name) == sheet and o.name.split('_')[-1] not in DARK and len(o.data.polygons)]; atlas = xatlas.Atlas()
        for o in lit:
            me = o.data; v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v); f = np.empty(len(me.loops), np.uint32); me.loops.foreach_get('vertex_index', f); v, f = v.reshape(-1, 3), f.reshape(-1, 3)
            which, lo, hi = pieces_(v, f); d = (hi - lo).max(1); k = np.full(len(d), 1.0); k[d < 0.3] = 0.62; k[d < 0.08] = 0.34; k[d < 0.012] = 0.25
            if sheet == 'garage': k[lo[:, 2] > HIGH - 0.1] = 0.5; k[hi[:, 1] < -Z1 - 0.2] = 0.35
            else: k[lo[:, 2] > UP + 1.9] *= 0.7
            atlas.add_mesh(v * k[which][:, None].astype(np.float32), f)
        c, p = xatlas.ChartOptions(), xatlas.PackOptions(); c.max_iterations, c.normal_deviation_weight, c.max_cost = 1, 1.0, 4.0; p.resolution, p.padding, p.bilinear, p.rotate_charts = SIZE, 2, True, True; lo, hi, p.texels_per_unit = 8.0, 300.0, 90.0; best = None
        for _ in range(8):
            atlas.generate(c, p); print(sheet, f'{p.texels_per_unit:.0f} texels a metre: {atlas.atlas_count} page(s), {time.time() - t:.0f}s', flush=True)
            if atlas.atlas_count == 1: lo = best = p.texels_per_unit
            else: hi = p.texels_per_unit
            if hi - lo < 4: break
            p.texels_per_unit = (lo + hi) / 2 if hi < 300 else lo * 1.3
        if atlas.atlas_count != 1: p.texels_per_unit = best; atlas.generate(c, p)
        for i, o in enumerate(lit): _, idx, uv = atlas.get_mesh(i); o.data.uv_layers.new(name='Light').data.foreach_set('uv', uv[idx.ravel()].astype(np.float32).ravel())
    bpy.context.scene['bulbs'] = [list(p) for p in attic.BULBS]; bpy.context.scene['spots'] = [[*p, *q, float(b)] for p, q, b in attic.SPOTS]; bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True); print('built', f'{time.time() - t:.0f}s')


def load():
    bpy.ops.wm.open_mainfile(filepath=BLEND); sc = bpy.context.scene; attic.BULBS[:] = [Vector(p) for p in sc['bulbs']]; attic.SPOTS[:] = [(Vector(p[:3]), Vector(p[3:6]), p[6] > 0) for p in sc['spots']]


def one(which, samples):
    t = time.time(); load(); shine_(which); sc = bake.cycles(samples); sc.cycles.use_light_tree = True; sc.world.node_tree.nodes['Background'].inputs[0].default_value = (0.006, 0.007, 0.012, 1) if which == 'home' else (0.002, 0.0015, 0.001, 1); ims = {}
    if which == 'home':   # the hatch is shut
        for o in bpy.data.objects:
            if o.name.startswith(('HatchA', 'HatchB', 'HatchC', 'Cord')): o.hide_render = True
        m = Model('Lid'); block(m, HX0, HX1, HIGH + 0.01, HIGH + 0.03, HZ0, HZ1, 'Paint', '#e6dbc0'); m.objects(parent=False)
    for m in bpy.data.materials:
        if m.use_nodes:
            for b in [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED']: b.inputs['Metallic'].default_value = 0; b.inputs['Specular IOR Level'].default_value = 0; b.inputs['Emission Strength'].default_value = 0
    for sheet in SHEETS[:1] if which == 'home' else SHEETS:
        im = bpy.data.images.new('bake' + sheet, SIZE, SIZE, float_buffer=True, alpha=True); im.colorspace_settings.name = 'Non-Color'
        for m in bpy.data.materials:
            if m.use_nodes: n = m.node_tree.nodes.new('ShaderNodeTexImage'); n.image = im; m.node_tree.nodes.active = n
        bpy.ops.object.select_all(action='DESELECT'); lit = [o for o in bpy.data.objects if o.type == 'MESH' and 'Light' in o.data.uv_layers and which_sheet(o.name) == sheet and not (which == 'home' and o.hide_render)]
        for o in lit: o.data.uv_layers.active = o.data.uv_layers['Light']; o.select_set(True)
        bpy.context.view_layer.objects.active = lit[0]; bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT', 'INDIRECT'}, margin=0, use_clear=True, uv_layer='Light'); ims[sheet] = bake.pixels(im).astype(np.float16); print(which, sheet, f'{time.time() - t:.0f}s', flush=True)
    np.savez_compressed(os.path.join(WORK, f'light-{which}.npz'), **ims)


def home(samples): one('home', samples)
def attic_(samples): one('attic', samples)


def around(samples):
    """What shiny things see: from the middle of the attic, and of the garage."""
    load(); shine_('attic'); garage.shine('lamp'); garage.shine('night'); sc = bpy.context.scene
    for m in bpy.data.materials:
        if m.name == 'Glow': [setattr(b.inputs['Emission Strength'], 'default_value', 1.6) for b in m.node_tree.nodes if b.type == 'BSDF_PRINCIPLED']
    sc.render.engine = 'CYCLES'; sc.cycles.samples, sc.cycles.use_denoising, sc.cycles.max_bounces = samples, True, 4; sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = 1024, 512, 100; sc.render.image_settings.file_format = 'OPEN_EXR'; sc.render.image_settings.color_depth = '16'
    c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(c); c.rotation_euler = (math.radians(90), 0, 0); c.data.type = 'PANO'; sc.camera = c
    try: c.data.panorama_type = 'EQUIRECTANGULAR'
    except Exception: c.data.cycles.panorama_type = 'EQUIRECTANGULAR'
    for name, at_ in (('attic', (MID, UP + 1.15, 0.6)), ('garage', (MID, 1.25, -1.2))): c.location = spot(at_[0], at_[2], at_[1]); sc.render.filepath = os.path.join(WORK, f'around-{name}.exr'); bpy.ops.render.render(write_still=True); print(name)


# ---------------------------------------------------------------- shapes

def b64(a): return base64.b64encode(a.tobytes()).decode()


def corners(o, light=True):
    """(places, directions, picture, colours, light map) of every corner, as the page counts them: x right, y up, z towards you."""
    me = o.data; n = len(me.loops); vi = np.empty(n, np.int64); me.loops.foreach_get('vertex_index', vi); v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v); v = v.reshape(-1, 3)[vi].astype(np.float64)
    nor = np.empty(n * 3, np.float32); me.corner_normals.foreach_get('vector', nor); nor = nor.reshape(-1, 3); uv = np.zeros(n * 2, np.float32); me.uv_layers['UVMap'].data.foreach_get('uv', uv); col = np.empty(n * 4, np.float32); me.color_attributes['Col'].data.foreach_get('color_srgb', col); lm = np.zeros(n * 2, np.float32)
    if light and 'Light' in me.uv_layers: me.uv_layers['Light'].data.foreach_get('uv', lm)
    flip = lambda a: np.stack([-a[:, 0], a[:, 2], a[:, 1]], 1); return flip(v), flip(nor), uv.reshape(-1, 2), col.reshape(-1, 4)[:, :3], lm.reshape(-1, 2)


def packed(name, mat, p, n, uv, c, l=None, origin=(0, 0, 0), frames=None):
    """One mesh for the page. frames: more (places, directions) of the same corners."""
    p = p - np.array(origin); s = max(np.abs(p).max(), *(np.abs(q).max() for q, _ in frames or [(p, n)])) / 32767; P = np.round(p / s).astype(np.int16); N = np.round(n * 127).astype(np.int8); u0 = np.floor(uv.min(0)); us = max((uv - u0).max(), 1e-6) / 65535; U = np.round((uv - u0) / us).astype(np.uint16); C = np.round(c * 255).astype(np.uint8); rows = [P, N, U, C]
    if l is not None: L = np.round(np.clip(l, 0, 1) * 65535).astype(np.uint16); rows.append(L)
    F = [(np.round(q / s).astype(np.int16), np.round(d * 127).astype(np.int8)) for q, d in frames or []]; rows += [x for f in F for x in f]
    key = np.concatenate([r.astype(np.int32) for r in rows], 1); _, first, back = np.unique(key, axis=0, return_index=True, return_inverse=True); order = np.argsort(first); rank = np.empty_like(order); rank[order] = np.arange(len(order)); keep = first[order]; idx = rank[back.ravel()]
    d = dict(name=name, mat=mat, s=float(s), o=[round(float(x), 5) for x in origin], us=float(us), u0=[float(x) for x in u0], n=len(keep), p=b64(P[keep]), d=b64(N[keep]), u=b64(U[keep]), c=b64(C[keep]), i=b64(idx.astype(np.uint16 if len(keep) < 65536 else np.uint32)))
    if l is not None: d['l'] = b64(L[keep])
    if F: d['f'] = [[b64(q[keep]), b64(w[keep])] for q, w in F]
    return d


def write(name, meshes, **more):
    path = os.path.join(PAGE, name + '.json'); json.dump(dict(meshes=meshes, **more), open(path, 'w'), separators=(',', ':')); print(name, sum(m['n'] for m in meshes), 'corners', os.path.getsize(path) >> 10, 'KB', flush=True)


def shapes(_):
    load(); out = []; w = lambda p: [round(float(v), 4) for v in (-p[0] - MID, p[2], p[1])]
    for o in sorted((o for o in bpy.data.objects if o.type == 'MESH' and len(o.data.polygons)), key=lambda o: o.name):
        part, mat = o.name.split('_')[:2]; p, n, uv, c, l = corners(o); d = packed(part, mat, p - O, n, uv, c, l if 'Light' in o.data.uv_layers else None); d['sheet'] = which_sheet(part); out.append(d)
    a = math.radians(LEAN); e = along(HX1 - HX0 - 0.012 - 0.03, -0.012, -0.30)
    write('rooms', out, hinge=w(spot(HX0, HZ, HIGH)), lean=LEAN, knees=[w(along(LONG, 0.115)), w(along(LONG + FOLD, 0.015))], cord=w(e), long=LONG, fold=FOLD, up=UP, high=HIGH, knee=KNEE, ridge=RIDGE, half=HALF, hole=[HX0 - MID, HX1 - MID, HZ0, HZ1], z=[Z0, Z1], window=[0, WINDOW[1], -Z1, WINDOW[2]],
          spots=[[round(x - MID, 4), round(y + 0.008, 4), round(-z, 4), a_] for x, z, y, a_ in spots()], bulbs=[w(p) for p in attic.BULBS], lamps=[[w(p), w(q)] for p, q, _ in attic.SPOTS])


def tiles(m):
    """{material: (picture, smoothness, metal)} of what's in a model."""
    return {mat: (kit.MATERIALS[mat][0], *kit.MATERIALS[mat][2:4]) for _, mat in m.bins}


def cups(_):
    import trophies; out, used = [], {}
    for i in range(9):
        kit.clear(); m = trophies.made(i); used.update(tiles(m))
        for o in solid(m): part, mat = o.name.split('_')[:2]; p, n, uv, c, l = corners(o); d = packed(part, mat, p, n, uv, c); d['trophy'] = i; out.append(d)
        s = os.path.join(WORK, f'sheet{i}.npz')
        if os.path.exists(s): q = np.load(s); v, f = q['v'], q['f']; d = packed('Sheet', 'Cloth', v, q['n'], q['uv'], np.ones((len(v), 3))); d['trophy'] = i; out.append(d)
    write('trophies', out, list=[dict(wins=c, name=n) for c, n, _ in trophies.LIST])


def me(_):
    """Whoever plays, in every pose that's needed here."""
    import trophies; lots = {}; used = {}
    for k in FRAMES:
        kit.clear(); g = trophies.guest_(k); used.update(tiles(g)); _, made = g.objects(parent=False)
        for o in made: t = o.modifiers.new('tri', 'TRIANGULATE'); t.keep_custom_normals = True
        dg = bpy.context.evaluated_depsgraph_get(); dg.update()
        for o in made: x = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg); o.modifiers.clear(); o.data = x; lots.setdefault(o.name.split('_')[-1].split('.')[0], []).append(corners(o))
        print(k, flush=True)
    write('me', [packed('Me', mat, *all_[0][:4], frames=[(p, n) for p, n, *_ in all_]) for mat, all_ in lots.items() if len(all_) == len(FRAMES) and len({len(a[0]) for a in all_}) == 1], frames=FRAMES, tiles=used); print({m: [len(a[0]) for a in v][:3] for m, v in lots.items()})


def drape(i):
    """A dust sheet over what hasn't been won yet: dropped on it, and left to fall."""
    import trophies; kit.clear(); m = trophies.made(i); big = i == 8; objs = solid(m); bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    ob = objs[0]; bpy.context.view_layer.objects.active = ob; bpy.ops.object.join(); r = ob.modifiers.new('r', 'REMESH'); r.mode, r.voxel_size = 'VOXEL', 0.020 if big else 0.0065; t = ob.modifiers.new('d', 'DECIMATE'); t.ratio = 0.35; kit_ = bpy.context.evaluated_depsgraph_get(); kit_.update(); body = bpy.data.meshes.new_from_object(ob.evaluated_get(kit_)); bpy.data.objects.remove(ob); body = kit.temp(body, 'body')
    top = max(v.co.z for v in body.data.vertices); stand = Model('stand'); stand.cyl((0, 0, -0.2), 0.60, 0.4, 'Paint', WHITE, seg=48) if big else stand.box((0, 0, -0.2), (0.53, 0.41, 0.4), 'Paint', WHITE, bevel=0.01); _, st = stand.objects(parent=False)
    for o in [body] + st: c = o.modifiers.new('c', 'COLLISION'); o.collision.thickness_outer = 0.006 if big else 0.004; o.collision.cloth_friction = 18
    n, side = (96, 2.35) if big else (76, 0.66); bpy.ops.mesh.primitive_grid_add(x_subdivisions=n, y_subdivisions=n, size=side, location=(0, 0, top + 0.012), rotation=(0, 0, math.radians(8 + 17 * i % 30))); s = bpy.context.object
    c = s.modifiers.new('cloth', 'CLOTH'); q = c.settings; q.quality = 7; q.mass = 0.22; q.tension_stiffness = q.compression_stiffness = 18; q.shear_stiffness = 6; q.bending_stiffness = 0.06 if not big else 0.4; q.air_damping = 2.0; c.collision_settings.collision_quality = 3; c.collision_settings.distance_min = 0.004; c.collision_settings.use_self_collision = False
    sc = bpy.context.scene; sc.frame_start, sc.frame_end = 1, 70; c.point_cache.frame_end = 70
    for f in range(1, 71): sc.frame_set(f)
    x = s.modifiers.new('s', 'SMOOTH'); x.factor, x.iterations = 0.4, 2; dg = bpy.context.evaluated_depsgraph_get(); dg.update(); me = bpy.data.meshes.new_from_object(s.evaluated_get(dg)); me.transform(s.matrix_world); [p.__setattr__('use_smooth', True) for p in me.polygons]
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.triangulate(bm, faces=bm.faces[:]); bm.to_mesh(me); bm.free(); k = len(me.loops); vi = np.empty(k, np.int64); me.loops.foreach_get('vertex_index', vi); v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v); v = v.reshape(-1, 3); nor = np.empty(k * 3, np.float32); me.corner_normals.foreach_get('vector', nor); nor = nor.reshape(-1, 3); uv = np.stack(np.meshgrid(*[np.linspace(0, side / 0.16, n + 1)] * 2), -1).reshape(-1, 2) if len(v) == (n + 1) ** 2 else v[:, :2] / 0.16
    flip = lambda a: np.stack([-a[:, 0], a[:, 2], a[:, 1]], 1); np.savez_compressed(os.path.join(WORK, f'sheet{i}.npz'), v=flip(v)[vi], n=flip(nor), uv=uv[vi].astype(np.float32), f=np.arange(k)); print('sheet', i, 'from', v[:, 2].min().round(3), 'to', v[:, 2].max().round(3), 'over', round(top, 3), flush=True)


# ---------------------------------------------------------------- pictures

def pack(_):
    from PIL import Image
    from light import calm, quiet
    L = {w: np.load(os.path.join(WORK, f'light-{w}.npz')) for w in ('home', 'attic')}
    for sheet in SHEETS:
        every = sum(L[w][sheet][..., :3].astype(np.float32).mean(-1) for w in L if sheet in L[w])
        for w in L:
            if sheet not in L[w]: continue
            d = L[w][sheet].astype(np.float32); raw = d[..., :3] * GAIN; cover = (d[..., 3] > 0.5) & (every > 1e-5)
            if raw.max() < 1e-4: continue
            near = bake.spread(raw, cover, 3); all_ = np.ones_like(cover); out = calm(np.stack([bake.denoise(quiet(near[..., i], all_), cover) for i in range(3)], -1), cover); a = bake.spread(np.sqrt(np.clip(out / TOP, 0, 1)), cover, 8)
            path = os.path.join(PAGE, f'{sheet}-{w}.jpg'); Image.fromarray((np.clip(a[::-1], 0, 1) * 255 + 0.5).astype(np.uint8), 'RGB').save(path, quality=90, subsampling=0); print(sheet, w, 'mean', raw[cover].mean(0).round(3), '99%', np.percentile(raw[cover], 99, 0).round(2), os.path.getsize(path) >> 10, 'KB', flush=True)


def pictures(_):
    """The game's own pictures, small enough for a page."""
    from PIL import Image
    HEIST_, DEN = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Heist'), kit.OUT
    for n, size, q in (('Wood', 1024, 86), ('Concrete', 1024, 86), ('Plaster', 512, 86), ('Fabric', 512, 86), ('Metal', 512, 84), ('Leather', 512, 84), ('Smooth', 128, 90), ('Posters', 2048, 84), ('Decals', 1024, 82), ('Denim', 512, 86), ('WoodBumps', 512, 86), ('ConcreteBumps', 512, 86), ('PlasterBumps', 512, 86)):
        path = next((p for p in (os.path.join(d, n + '.png') for d in (DEN, HEIST_)) if os.path.exists(p)), None)
        if path: im = Image.open(path).convert('RGB'); im.thumbnail((size, size)); im.save(os.path.join(PAGE, n + '.jpg'), quality=q)
        else: print('no', n)
    im = Image.open(os.path.join(DEN, 'Outside.png')).convert('RGB'); im.resize((2048, 672), Image.LANCZOS).save(os.path.join(PAGE, 'Outside.jpg'), quality=84); im = Image.open(os.path.join(DEN, 'Prints.png')); im.thumbnail((512, 512)); im.save(os.path.join(PAGE, 'Prints.png'), optimize=True)
    import bpy
    for n in ('attic', 'garage'):
        im = bpy.data.images.load(os.path.join(WORK, f'around-{n}.exr')); a = np.empty(im.size[0] * im.size[1] * 4, np.float32); im.pixels.foreach_get(a); a = a.reshape(im.size[1], im.size[0], 4)[::-1, :, :3] * GAIN; print(n, a.mean((0, 1)).round(3), np.percentile(a, 99.5).round(2)); Image.fromarray((np.sqrt(np.clip(a / 24, 0, 1)) * 255 + 0.5).astype(np.uint8)).save(os.path.join(PAGE, f'around-{n}.jpg'), quality=90, subsampling=0)
