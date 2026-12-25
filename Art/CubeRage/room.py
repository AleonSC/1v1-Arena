"""Cube club: the classroom from AleonSC/Model-Storage with two of its desks pushed together, and its light.

    MODEL_STORAGE=<folder> python3 room.py build    the room with its light-map coordinates  -> work/room.blend and Room.fbx
    python3 room.py bake [samples]                  -> work/light.npz
    python3 room.py pack                            -> Light.png, as sqrt(light / 4)
"""
import shutil, time
from base import *
import bake  # Heist's

CLASS = os.path.join(STORAGE, 'Assets', 'Models', 'Custom Story Maker', 'Classroom')
BLEND = os.path.join(WORK, 'room.blend')
SIZE, TOP = 2048, 4.0
MID = Vector((0.4, 2.15, 0.1))  # where in the stored classroom the duel takes place, in front of the board
HOME = turn(0, 0, 90) @ Matrix.Translation(-MID)  # the board ends up behind player 2, the windows on player 1's right
TEXTURED = ('Planks', 'Plaster', 'Wood')
DARK = ('Glow', 'Chalk')  # they have no place on the light map: letters are too thin for it
FLOOR, SMALL = 1.3, 0.5


def put(m, ob, where, part='Room', colour=None):
    """Every face of a stored mesh, by its material: those are named like 'Wood 9A6B42 3'."""
    me = ob.data
    for i, mat in enumerate(me.materials):
        kind, col = mat.name.split()[:2]
        if kind == 'Glass':
            continue
        bm = bmesh.new(); bm.from_mesh(me)
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index != i], context='FACES')
        if not bm.faces:
            bm.free(); continue
        lay = bm.loops.layers.uv.active
        if kind not in TEXTURED:
            kind = 'Glow' if kind == 'Glow' else 'Chalk' if ob.name.startswith('Text') else 'Flat'
        col = '#' + col
        m.add(bm, kind, (colour or (lambda c: c))(col), where @ ob.matrix_world, uv='own' if lay else None, part=part, smooth=40)


def desk(m, ob, chair, player):
    """A school desk that is as wide as a player needs it, and its chair a step behind them."""
    top = lambda i: ob.data.materials[i].name.split()
    lo = Vector((1.44, 0.55, 0.1)); wide, deep, high = 0.72, 0.50, 0.74
    turned = turn(0, 0, 90 if player == 0 else -90)  # player 1 looks along +x in the game, -x here
    fit = turned @ Matrix.Translation((0, -0.0005, 0)) @ Matrix.Diagonal((2 * WIDE / wide, (MIDDLE - EDGE) / deep, (HIGH - 0.003) / high, 1)) @ Matrix.Translation((-lo.x - wide / 2, -lo.y - deep, -lo.z))
    back = turned @ at((0.10 if player == 0 else -0.16, -1.23, 0), (0, 0, 14 if player == 0 else -21)) @ Matrix.Translation((-1.80, -0.17, -0.1))
    me = ob.data
    for i, mat in enumerate(me.materials):
        kind, col = mat.name.split()[:2]
        bm = bmesh.new(); bm.from_mesh(me)
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index != i], context='FACES')
        seat = max((ob.matrix_world @ v.co).y for v in bm.verts) < 0.5
        m.add(bm, kind if kind in TEXTURED else 'Flat', '#' + col, (back if seat else fit) @ ob.matrix_world, uv='own', part='Desk', smooth=40)
    # A mat to build on, with an edge in their colour.
    x0, x1, half = 0.018, MIDDLE - EDGE - 0.022, WIDE - 0.03
    side = 1 if player == 0 else -1
    def sheet(inset, r, z, h, col):
        a, b, c = x0 + inset, x1 - inset, half - inset
        pts = []
        for cx, cy, s in ((b - r, c - r, 0), (a + r, c - r, 90), (a + r, -c + r, 180), (b - r, -c + r, 270)):
            pts += [(cx + r * math.cos(math.radians(s + 15 * i)), cy + r * math.sin(math.radians(s + 15 * i))) for i in range(7)]
        m.slab(pts, h, 'Flat', col, turn(0, 0, 0 if side > 0 else 180) @ move(0, 0, z), bevel=0.0008, part='Desk')
    sheet(0, 0.022, HIGH - 0.0031, 0.0025, '#d6463c' if player == 0 else '#3b82e0')
    sheet(0.009, 0.015, HIGH - 0.0031, 0.0031, '#3a3f49')


def chalk(m, words, x, z, size, col='#e9efe6'):
    """On the board, as read from the duel. x: to the right of its middle."""
    cu = bpy.data.curves.new('t', 'FONT'); cu.body, cu.size, cu.extrude, cu.align_x, cu.align_y, cu.resolution_u = words, size, 0.0, 'CENTER', 'CENTER', 3
    me = kit.evaluated(kit.temp(cu))
    m.add_mesh(me, 'Chalk', col, HOME @ Matrix.Translation((MID.x + x, 4.2285, z)) @ turn(90, 0, 0), smooth=0, part='Room')


def sketch(m, x, z, s):
    """A cube, drawn with chalk."""
    A, B, C = Vector((0.866, 0, -0.5)), Vector((-0.866, 0, -0.5)), Vector((0, 0, -1))
    o = Vector((MID.x + x, 4.227, z)); rnd = np.random.RandomState(3)
    def line(p, q):
        w = [Vector((rnd.uniform(-1, 1), 0, rnd.uniform(-1, 1))) * 0.004 for _ in range(2)]
        m.tube([p + w[0], (p + q) / 2, q + w[1]], 0.0055, 'Chalk', '#e9efe6', seg=5, m=HOME, flat=0.3, part='Room')
    top = o + Vector((0, 0, s))
    for u, v, base in ((A, B, top), (A, C, top + B * s), (B, C, top + A * s)):
        for i in range(4):
            line(base + u * s * i / 3, base + u * s * i / 3 + v * s); line(base + v * s * i / 3, base + v * s * i / 3 + u * s)


def Everything():
    bpy.ops.import_scene.fbx(filepath=os.path.join(CLASS, 'Classroom.fbx'))
    stored = {o.name: o for o in bpy.context.scene.objects if o.type == 'MESH'}
    bpy.context.view_layer.update()
    m = Model('Room')
    for name, ob in stored.items():
        if name in ('School desk.001', 'School desk.002') or name.startswith('Text Once'):
            continue
        put(m, ob, HOME)
    for player in (0, 1):
        desk(m, stored['School desk.001'], None, player)
    chalk(m, 'CUBE CLUB', -0.45, 2.02, 0.42); chalk(m, 'Rule 1:  be gentle.', -0.45, 1.62, 0.20); chalk(m, 'Rule 2:  no smashing!', -0.45, 1.33, 0.20)
    sketch(m, 1.45, 1.76, 0.30)
    # What's outside the windows, and beyond the door.
    m.quad([HOME @ Vector(p) for p in ((5.05, 3.4, 1.0), (5.05, -3.4, 1.0), (5.05, -3.4, 2.7), (5.05, 3.4, 2.7))], 'Glow', '#cfe6ff', part='Sky')
    m.quad([HOME @ Vector(p) for p in ((-5.05, -4.7, 0.0), (5.05, -4.7, 0.0), (5.05, -4.7, 3.4), (-5.05, -4.7, 3.4))][::-1], 'Flat', '#b8a98c', part='Hall')
    for ob in stored.values():
        bpy.data.objects.remove(ob)
    return m


def sizes(v, f):
    """How big each loose piece should be on the light map: what they lean over gets the most."""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    e = np.concatenate([f[:, :2], f[:, 1:]])
    count, which = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(len(v), len(v))), directed=False)
    lo, hi = np.full((count, 3), 1e9), np.full((count, 3), -1e9)
    np.minimum.at(lo, which, v); np.maximum.at(hi, which, v)
    d = hi - lo; big = d.max(1); near = np.linalg.norm(((lo + hi) / 2)[:, :2], axis=1)
    k = np.ones(count)
    k[big < 0.35] = SMALL; k[lo[:, 2] > 3.0] = 0.4; k[(hi[:, 2] < 0.05) & (big > 5)] = FLOOR
    k[(near < 0.5) & (lo[:, 2] > 0.6) & (hi[:, 2] < HIGH + 0.01) & (big > 0.3)] = 4.0
    return k[which][:, None].astype(np.float32)


def build():
    import xatlas
    kit.clear(); t = time.time()
    m = Everything()
    for name in TEXTURED:
        shutil.copy(os.path.join(CLASS, 'Textures', name + '.png'), os.path.join(OUT, name + '.png'))
    made = [kit.build(f'{part}_{mat}', b, mat) for (part, mat), b in sorted(m.bins.items())]
    for o in made: tri = o.modifiers.new('tri', 'TRIANGULATE'); tri.keep_custom_normals = True
    dg = bpy.context.evaluated_depsgraph_get()
    for o in made:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg); me.name = o.name; o.modifiers.clear(); o.data = me
    # Nobody ever sees the roof or the outside.
    for o in made:
        bm = bmesh.new(); bm.from_mesh(o.data)
        c = lambda f: f.calc_center_median()
        inside = HOME.inverted()
        def gone(f):
            p = inside @ c(f); n = inside.to_3x3() @ f.normal
            return p.z > 3.31 or p.z < 0.09 or abs(p.x) > 4.985 and o.name[:3] != 'Sky' or p.y > 4.32 or p.y < -4.46 and o.name[:4] != 'Hall'
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if gone(f)], context='FACES'); bm.to_mesh(o.data); bm.free()
    print(sum(len(o.data.polygons) for o in made), 'triangles in', [o.name for o in made], f'{time.time() - t:.0f}s', flush=True)
    lit = [o for o in made if o.name.split('_')[-1] not in DARK]
    atlas = xatlas.Atlas()
    for o in lit:
        me = o.data
        v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v)
        f = np.empty(len(me.loops), np.uint32); me.loops.foreach_get('vertex_index', f)
        v, f = v.reshape(-1, 3), f.reshape(-1, 3); atlas.add_mesh(v * sizes(v, f), f)
    c, p = xatlas.ChartOptions(), xatlas.PackOptions()
    c.max_iterations, c.normal_deviation_weight, c.max_cost = 1, 1.0, 4.0
    p.resolution, p.padding, p.bilinear, p.rotate_charts = SIZE, 2, True, True
    lo, hi, p.texels_per_unit = 10.0, 200.0, 45.0
    for _ in range(7):
        atlas.generate(c, p)
        print(f'{p.texels_per_unit:.1f} texels a metre: {atlas.atlas_count} page(s), {atlas.utilization:.0%} full, {time.time() - t:.0f}s', flush=True)
        if atlas.atlas_count == 1: lo = p.texels_per_unit
        else: hi = p.texels_per_unit
        p.texels_per_unit = (lo + hi) / 2 if hi < 200 else lo * 1.25
    p.texels_per_unit = lo; atlas.generate(c, p)
    for i, o in enumerate(lit):
        _, idx, uv = atlas.get_mesh(i); o.data.uv_layers.new(name='Light').data.foreach_set('uv', uv[idx.ravel()].astype(np.float32).ravel())
    for o in made:
        if 'Light' not in o.data.uv_layers: o.data.uv_layers.new(name='Light')
        o.data.uv_layers['UVMap'].active_render = True
    bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)
    root = bpy.data.objects.new('Room', None); bpy.context.scene.collection.objects.link(root)
    for o in made: o.parent = root
    kit.export('Room', [root] + made)
    print('Room.fbx', os.path.getsize(os.path.join(OUT, 'Room.fbx')) >> 10, f'KB, {time.time() - t:.0f}s')


def lamps():
    """Daylight through the windows, a bit of sun on the floor under them, and what's on the ceiling."""
    sc = bpy.context.scene
    def lamp(kind, p, to, power, col, **k):
        l = bpy.data.lights.new('L', kind); l.energy, l.color = power, col
        for n, v in k.items(): setattr(l, n, v)
        o = bpy.data.objects.new('L', l); o.location = HOME @ Vector(p); sc.collection.objects.link(o)
        o.rotation_euler = (HOME.to_3x3() @ (Vector(to) - Vector(p))).to_track_quat('-Z', 'Y').to_euler(); return o
    lamp('AREA', (4.7, 0, 1.9), (0, 0, 1.2), 330, (0.80, 0.90, 1.0), shape='RECTANGLE', size=1.3, size_y=6.2)
    lamp('SUN', (8, 3.2, 6.5), (2.6, 0.6, 0.1), 5.5, (1.0, 0.86, 0.66), angle=math.radians(1.2))
    for o in bpy.data.objects:
        if o.name.startswith('Room_Glow'):  # their panels
            xs = {}
            for f in o.data.polygons:
                p = HOME.inverted() @ (o.matrix_world @ f.center); xs[(round(p.x / 2.2), round(p.y / 2.2))] = None
    for x in (-2.4, 2.4):
        for y in (-2.2, 2.2):
            lamp('AREA', (x, y, 3.17), (x, y, 0), 62, (1.0, 0.97, 0.92), shape='RECTANGLE', size=1.7, size_y=0.3)
    for o in bpy.data.objects:
        if o.name.startswith(('Sky', 'Room_Glow')): o.visible_shadow = False


def one(samples):
    t = time.time(); bpy.ops.wm.open_mainfile(filepath=BLEND); lamps(); sc = bake.cycles(samples)
    sc.world.node_tree.nodes['Background'].inputs[0].default_value = (0.03, 0.035, 0.045, 1)
    for o in bpy.data.objects:
        if o.name.startswith('Sky') or o.name.endswith('_Glow'): o.hide_render = True
    im = bpy.data.images.new('bake', SIZE, SIZE, float_buffer=True, alpha=True); im.colorspace_settings.name = 'Non-Color'
    for m in bpy.data.materials:
        for b in [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED']: b.inputs['Metallic'].default_value = 0; b.inputs['Specular IOR Level'].default_value = 0
        n = m.node_tree.nodes.new('ShaderNodeTexImage'); n.image = im; m.node_tree.nodes.active = n
    lit = [o for o in bpy.data.objects if o.type == 'MESH' and o.name.split('_')[-1] not in DARK]
    bpy.ops.object.select_all(action='DESELECT')
    for o in lit: o.select_set(True); o.data.uv_layers.active = o.data.uv_layers['Light']
    bpy.context.view_layer.objects.active = lit[0]
    bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT', 'INDIRECT'}, margin=0, use_clear=True, uv_layer='Light')
    np.savez_compressed(os.path.join(WORK, 'light.npz'), light=bake.pixels(im).astype(np.float16)); print(f'baked {time.time() - t:.0f}s', flush=True)


def smooth(img, cover):
    """Heist's, but for wider spots as well."""
    v = np.log1p(img * 8)
    for step in (1, 2, 4, 3, 1):
        s, w = v * 1.0, np.ones_like(v)
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1):
                if dx or dy:
                    q = np.roll(v, (dy * step, dx * step), (0, 1)); c = np.roll(cover, (dy * step, dx * step), (0, 1))
                    g = np.exp(-((q - v) / 0.20) ** 2) * c * (0.7 if dx and dy else 1); s += q * g; w += g
        v = s / w
    return np.expm1(v) / 8


def pack():
    from PIL import Image
    d = np.load(os.path.join(WORK, 'light.npz'))['light'].astype(np.float32); raw, cover = d[..., :3], d[..., 3] > 0.5
    lit = np.stack([smooth(bake.quiet(raw[..., i], cover), cover) for i in range(3)], -1)
    print('cover', cover.mean().round(2), 'mean', raw[cover].mean(0), '99%', np.percentile(raw[cover], 99, 0))
    a = bake.spread(np.sqrt(np.clip(lit / TOP, 0, 1)), cover)
    Image.fromarray((np.clip(a[::-1], 0, 1) * 255 + 0.5).astype(np.uint8), 'RGB').save(os.path.join(OUT, 'Light.png'), optimize=True)
    print(os.path.getsize(os.path.join(OUT, 'Light.png')) >> 10, 'KB')


if __name__ == '__main__':
    what = sys.argv[1]
    build() if what == 'build' else pack() if what == 'pack' else one(int(sys.argv[2]) if len(sys.argv) > 2 else 48)
