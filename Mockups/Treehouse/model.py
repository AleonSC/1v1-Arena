"""One treehouse for the page: its triangles, and a picture of the evening's light on them. Written as a script, so that the page also works when it's opened as a file."""
import base64, time
from parts import *
import bake, xatlas
from light import calm, quiet
from PIL import Image
SIZE, LIGHT, FAR = 4096, 2048, 4.7  # the picture, the light on it (softer, so half as fine), and how much lawn comes along
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'models')
FLAT = ('Glow',)                     # no light falls on these: they are one


def lawn(m, home):
    """A round piece of the yard."""
    n = 72; bm = bmesh.new(); mid = bm.verts.new((0, 0, -0.012)); rings = [[bm.verts.new((q * math.cos(k * math.tau / n), q * math.sin(k * math.tau / n), -0.012)) for k in range(n)] for q in (FAR * i / 9 for i in range(1, 10))]; rings.append([bm.verts.new((v.co.x, v.co.y, -0.20)) for v in rings[-1]])
    for k in range(n): bm.faces.new((mid, rings[0][k], rings[0][(k + 1) % n])); [bm.faces.new((a[k], b[k], b[(k + 1) % n], a[(k + 1) % n])) for a, b in zip(rings, rings[1:])]
    m.add(bm, 'Cloth', yard.GRASS, home, smooth=40)


def srgb(c):
    """The same as yard.save()."""
    c = np.where(c > 0.5, 0.5 + 0.5 * (1 - np.exp(-(c - 0.5) / 0.5)), c); return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.maximum(c, 1e-9) ** (1 / 2.4) - 0.055)


def plain(o):
    """Its triangles as a mesh of their own, with nothing left to work out."""
    tri = o.modifiers.new('tri', 'TRIANGULATE'); tri.keep_custom_normals = True; dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg); me.name = o.name; o.modifiers.clear(); o.data = me


def arrays(me):
    v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v); f = np.empty(len(me.loops), np.uint32); me.loops.foreach_get('vertex_index', f); return v.reshape(-1, 3), f.reshape(-1, 3)


def target(im):
    for m in bpy.data.materials:
        if m.use_nodes: n = m.node_tree.nodes.new('ShaderNodeTexImage'); n.image = im; m.node_tree.nodes.active = n


def make(T, samples):
    t = time.time(); T.scene(False); kit.clear(); home = T.HOME; it, name = T.IT, T.WHICH  # scene() for the lights over the yard, which end at the treehouse
    m = getattr(it, name.capitalize())(); lawn(m, Matrix.Identity(4)); made = T.place(m).objects()[1]; leaves = T.place(Leaves(it.CLUMPS, thick=330)).objects()[1]
    for o in made: plain(o)
    r = random.Random(2); eyes = [home @ V(q * math.cos(a), q * math.sin(a), h) for q, h in ((4.2, 0.5), (6.5, 1.6), (6.5, 3.4), (6.5, 6.5)) for a in (k * math.tau / 14 for k in range(14))] + [home @ V(x, y, z) for x in (-0.9, 0, 0.8, 1.6) for y in (-1.5, -0.5, 0.3) for z in (0.5, 1.5, 2.8, 3.4)] + [home @ Vector(T.OWN[name]['inside'][0])]
    lit = [o for o in made if o.name.split('_')[-1] not in FLAT]; glow = [o for o in made if o not in lit]; before = sum(len(o.data.polygons) for o in lit); bake.seen(lit, eyes); lit = [o for o in lit if len(o.data.polygons)]; print(f'{before} triangles, {sum(len(o.data.polygons) for o in lit)} of them to be seen, {time.time() - t:.0f}s', flush=True)
    # Room for each on one picture: less for what's small or behind something, and for the lawn.
    atlas = xatlas.Atlas()
    for o in lit:
        v, f = arrays(o.data); k = np.ones(len(v), np.float32); k[v[:, 2] < 0.0] = 0.42; atlas.add_mesh(v * k[:, None], f)
    c, p = xatlas.ChartOptions(), xatlas.PackOptions(); c.max_iterations, c.normal_deviation_weight, c.max_cost = 1, 1.0, 4.0; p.resolution, p.padding, p.bilinear, p.rotate_charts = SIZE, 3, True, True; lo, hi, p.texels_per_unit = 0, 400.0, 170.0
    for _ in range(9):
        atlas.generate(c, p); one = atlas.atlas_count == 1; lo, hi = (p.texels_per_unit, hi) if one else (lo, p.texels_per_unit)
        if one and hi - lo < 8: break
        p.texels_per_unit = (lo + hi) / 2
    if atlas.atlas_count != 1: p.texels_per_unit = lo; atlas.generate(c, p)
    print(f'{p.texels_per_unit:.0f} texels a metre, {atlas.utilization:.0%} full, {time.time() - t:.0f}s', flush=True)
    for i, o in enumerate(lit): _, idx, uv = atlas.get_mesh(i); o.data.uv_layers.new(name='Bake').data.foreach_set('uv', uv[idx.ravel()].astype(np.float32).ravel())
    # What colour it all is, and then the light on it.
    yard.shine(T.yard.LOUD); sc = bake.cycles(1); sc.cycles.use_light_tree = True; sc.world.node_tree.nodes['Background'].inputs[0].default_value = tuple(q * T.yard.LOUD * 1.5 for q in (0.030, 0.026, 0.055)) + (1,)
    for x in bpy.data.materials:
        for b in [n for n in (x.node_tree.nodes if x.use_nodes else []) if n.type == 'BSDF_PRINCIPLED']: b.inputs['Metallic'].default_value = 0; b.inputs['Specular IOR Level'].default_value = 0
    for o in bpy.data.objects: o.select_set(False)
    for o in lit: o.data.uv_layers.active = o.data.uv_layers['Bake']; o.select_set(True)
    bpy.context.view_layer.objects.active = lit[0]
    def run(size, what, n):
        im = bpy.data.images.new('b', size, size, float_buffer=True, alpha=True); im.colorspace_settings.name = 'Non-Color'; target(im); sc.cycles.samples = n; bpy.ops.object.bake(type='DIFFUSE', pass_filter=what, margin=0, use_clear=True, uv_layer='Bake'); a = bake.pixels(im).copy(); print(what, f'{time.time() - t:.0f}s', flush=True); return a
    col = run(SIZE, {'COLOR'}, 2); lamp = run(LIGHT, {'DIRECT', 'INDIRECT'}, samples)
    raw, cover = lamp[..., :3].astype(np.float32), lamp[..., 3] > 0.5; near = bake.spread(raw, cover, 3); all_ = np.ones_like(cover); lamp = bake.spread(calm(np.stack([bake.denoise(quiet(near[..., i], all_), cover) for i in range(3)], -1), cover), cover)
    big = np.stack([np.asarray(Image.fromarray(lamp[..., i]).resize((SIZE, SIZE), Image.BILINEAR)) for i in range(3)], -1); out = srgb(bake.spread(col[..., :3], col[..., 3] > 0.5) * big)
    path = os.path.join(T.yard.WORK, 'model.jpg'); Image.fromarray((np.clip(out[::-1], 0, 1) * 255 + 0.5).astype(np.uint8), 'RGB').save(path, quality=84, optimize=True)
    # The leaves are lit corner by corner.
    for o in lit + glow: o.select_set(False)
    for o in leaves: plain(o); o.data.color_attributes.new('Lit', 'FLOAT_COLOR', 'CORNER'); o.data.color_attributes.active_color = o.data.color_attributes['Lit']; o.select_set(True)
    bpy.context.view_layer.objects.active = leaves[0]; sc.cycles.samples = 48; sc.render.bake.target = 'VERTEX_COLORS'; bpy.ops.object.bake(type='DIFFUSE', pass_filter={'COLOR', 'DIRECT', 'INDIRECT'}); print(f'leaves, {time.time() - t:.0f}s', flush=True)
    back = home.inverted(); where = lambda v: (lambda w: np.stack([w[:, 0], w[:, 2], -w[:, 1]], -1))((np.c_[v, np.ones(len(v))] @ np.array(back).T)[:, :3]); short = lambda a: np.round(a * 3000).clip(-32767, 32767).astype('<i2')
    P, U, F, n = [], [], [], 0
    for i, o in enumerate(lit): v, _ = arrays(o.data); from_, idx, uv = atlas.get_mesh(i); P.append(short(where(v[from_]))); U.append(np.round(uv * 65535).clip(0, 65535).astype('<u2')); F.append(idx.astype('<u4').ravel() + n); n += len(from_)
    Q, C = [], []
    for o in glow: plain(o); v, f = arrays(o.data); c_ = np.empty(len(o.data.loops) * 4, np.float32); o.data.color_attributes['Col'].data.foreach_get('color', c_); Q.append(short(where(v[f.ravel()]))); C.append(srgb(c_.reshape(-1, 4)[:, :3] * 3.2))
    for o in leaves: v, f = arrays(o.data); c_ = np.empty(len(o.data.loops) * 4, np.float32); o.data.color_attributes['Lit'].data.foreach_get('color', c_); Q.append(short(where(v[f.ravel()]))); C.append(srgb(c_.reshape(-1, 4)[:, :3]))
    b64 = lambda a: base64.b64encode(np.concatenate(a).tobytes()).decode(); C = [(np.clip(c, 0, 1) * 255 + 0.5).astype(np.uint8) for c in C]; os.makedirs(OUT, exist_ok=True); path_ = os.path.join(OUT, name + '.js')
    open(path_, 'w').write(f"""// Written by model.py. p: corners (three 16-bit numbers each, 3000 to a metre), u: where on the picture (65535 across), f: which three make a triangle.
// q, c: corners and colours of what lights up and of the leaves, three by three. pic: the picture.
(self.MODELS = self.MODELS || {{}}).{name} = {{
p: '{b64(P)}',
u: '{b64(U)}',
f: '{b64(F)}',
q: '{b64(Q)}',
c: '{b64(C)}',
pic: 'data:image/jpeg;base64,{base64.b64encode(open(path, 'rb').read()).decode()}' }};
"""); print(f'{path_}: {os.path.getsize(path_) >> 10} KB, {n} corners, {sum(map(len, F)) // 3} + {sum(map(len, Q)) // 3} triangles, {time.time() - t:.0f}s')
