"""The studio of Drop Quiz, and its light.

    python3 studio.py look          a quick picture of it -> work/studio.png
    python3 studio.py build         with its light-map coordinates  -> work/studio.blend and Studio.fbx
    python3 studio.py bake [samples]                -> work/light.npz
    python3 studio.py pack                          -> Light.png, as sqrt(light / 4)
"""
import time
from base import *
import bake  # Heist's

BLEND = os.path.join(WORK, 'studio.blend')
SIZE, TOP = 2048, 4.0
DARK = ('Glow', 'Bulb')  # they shine by themselves
FAR, SIDE = 4.9, 4.3     # the back wall, and how far the tank goes to either side


def polar(m, middle, rings, n, cols, z, mat='Shiny', clip=None):
    """Rays and rings round the host, in turns."""
    for i, (a, b) in enumerate(zip(rings, rings[1:])):
        for k in range(n):
            t0, t1 = 2 * math.pi * k / n, 2 * math.pi * (k + 1) / n
            p = [(middle[0] + r * math.cos(t), middle[1] + r * math.sin(t)) for r, t in ((a, t0), (b, t0), (b, t1), (a, t1)) if r > 0 or t == t0]
            bm = bmesh.new(); bm.faces.new([bm.verts.new((x, y, z)) for x, y in p])
            if clip:  # keep what is on the stage
                for co, no in clip: bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=co, plane_no=no, clear_outer=True)
            if bm.faces: m.add(bm, mat, cols[(i + k) % len(cols)], smooth=0, part='Floor')
            else: bm.free()


def curtain(m, x0, x1, y, z0, z1, col, folds, deep=0.10, part='Curtain'):
    n = folds * 8; bm = bmesh.new(); rows = []
    for z in np.linspace(z0, z1, 7):
        t = (z - z0) / (z1 - z0)
        rows.append([bm.verts.new((x0 + (x1 - x0) * i / n, y - deep * (0.6 + 0.4 * t) * math.sin(i / 8 * 2 * math.pi) - 0.03 * math.sin(i * 0.7 + 3 * t), z)) for i in range(n + 1)])
    for a, b in zip(rows, rows[1:]):
        for i in range(n): bm.faces.new((a[i], a[i + 1], b[i + 1], b[i]))
    m.add(bm, 'Cloth', col, smooth=80, part=part)


def question(m, x, y, z, high, col, lit, tilt):
    """A question mark as tall as a player, with bulbs on it."""
    k = high / 1.0
    pts = [(-0.23, 0.70), (-0.215, 0.83), (-0.12, 0.94), (0.03, 0.965), (0.17, 0.90), (0.235, 0.77), (0.20, 0.62), (0.09, 0.52), (0.02, 0.43), (0.01, 0.30)]
    where = at((x, y, z), (0, tilt, 0))
    path = [where @ Vector((a * k, 0, b * k)) for a, b in pts]
    m.tube(path, [0.088 * k] * len(path), 'Shiny', col, seg=16, smooth_path=4, flat=1.0, part='Marks')
    m.ball(where @ Vector((0.01 * k, 0, 0.105 * k)), 0.105 * k, 'Shiny', col, seg=20, part='Marks')
    bulbs(m, [p + Vector((0, -0.088 * k, 0)) for p in along([Vector(p) for p in kit.spline([Vector(p) for p in path], [1] * len(path), 5)[0]], 0.105, closed=False)], 0.024 * k, lit)
    bulbs(m, [where @ Vector((0.01 * k, -0.105 * k, 0.105 * k))], 0.03 * k, lit)


def sign(m):
    """DROP QUIZ, by a carpenter who was in a hurry: one letter hangs on a single bolt."""
    y, z = 4.15, 2.62
    m.slab(rounded(4.7, 1.42, 0.30, 8), 0.16, 'Shiny', '#241458', m=at((0, y + 0.16, z), (90, 0, 0)), bevel=0.03, part='Sign')
    m.slab(rounded(4.98, 1.70, 0.40, 8), 0.12, 'Shiny', GOLD, m=at((0, y + 0.29, z), (90, 0, 0)), bevel=0.03, part='Sign')
    bulbs(m, [(p.x, y + 0.165, z + p.z) for p in along([Vector((a, 0, b)) for a, b in rounded(4.84, 1.56, 0.35, 10)], 0.145)], 0.036)
    x = -2.02; letters = 'DROP QUIZ'; wide = dict(D=0.52, R=0.52, O=0.58, P=0.50, Q=0.60, U=0.52, I=0.26, Z=0.48); wide[' '] = 0.22
    for ch in letters:
        w = wide[ch]
        if ch != ' ':
            fall = ch == 'P'
            c = Vector((x + w / 2, y - 0.02, z + 0.01)); turned = (90, 0, 0)
            hang = at(c + Vector((0.05, -0.02, -0.10)), (0, 17, 0)) @ Matrix.Translation(-c) if fall else Matrix.Identity(4)
            col = PINK if letters.index(ch) > 4 or ch in 'QUIZ' else GOLD
            for size, deep, mat, tint, back in ((0.86, 0.055, 'Shiny', INK, 0.02), (0.86, 0.05, 'Glow', col, -0.03)):
                cu = bpy.data.curves.new('t', 'FONT'); cu.body, cu.size, cu.extrude, cu.align_x, cu.align_y, cu.resolution_u = ch, size, deep, 'CENTER', 'CENTER', 4
                cu.offset = 0.046 if mat == 'Shiny' else 0.020
                m.add_mesh(kit.evaluated(kit.temp(cu)), mat, tint, hang @ at(c + Vector((0, back, 0)), turned), smooth=30, part='Sign' if mat == 'Shiny' else 'Letters')
            if fall:
                p = hang @ (c + Vector((-0.17, -0.09, 0.27))); m.slab(ngon(0.035, 6), 0.03, 'Metal', '#c9ccd8', m=at(p, (90, 0, 0)), bevel=0.004, part='Sign')
        x += w


def Everything():
    m = Model('Studio')
    # The floor: rays round the host, up to the tank.
    m.part = 'Floor'
    stage = [((0, EDGE, 0), (0, -1, 0)), ((SIDE + 0.9, 0, 0), (1, 0, 0)), ((-SIDE - 0.9, 0, 0), (-1, 0, 0)), ((0, FAR + 0.2, 0), (0, 1, 0))]
    polar(m, HOST, [0.0, 1.0, 2.0, 3.0, 4.2, 5.6, 7.2], 24, ['#46309a', '#2d1c70'], 0.0, clip=stage)
    # What he stands on sticks out over the slime.
    for r, h, z, col in ((0.74, 0.07, 0.0, GOLD), (0.66, 0.07, 0.07, '#5b36b8')):
        m.lathe([(r, 0), (r, h - 0.015), (r - 0.015, h)], 'Shiny', col, c=(HOST[0], HOST[1], z), seg=56, smooth=30)
    m.lathe([(0.745, -0.16), (0.76, -0.12), (0.76, 0.0)], 'Shiny', '#241458', c=(HOST[0], HOST[1], 0), seg=56, smooth=30)
    bulbs(m, [(HOST[0] + 0.752 * math.cos(t), HOST[1] + 0.752 * math.sin(t), -0.08) for t in np.linspace(math.pi * 1.02, math.pi * 1.98, 17)], 0.030)
    m.tube([(0, 0.55, -0.16), (0, 0.62, -0.7), (0, EDGE + 0.1, -1.0)], 0.10, 'Metal', '#5b5872', seg=14, smooth_path=3)
    # The front of the stage, down to the slime.
    m.part = 'Front'
    for k in range(-9, 10):
        x = k * 0.55
        m.box((x, EDGE + 0.06, -0.98), (0.53, 0.10, 1.70), 'Flat', '#3a2478' if k % 2 else '#4a2f8e', bevel=0.012)
    m.box((0, EDGE + 0.035, -0.075), (2 * SIDE + 1.8, 0.13, 0.15), 'Shiny', GOLD, bevel=0.02)
    bulbs(m, [(x, EDGE - 0.032, -0.075) for x in np.arange(-SIDE, SIDE + 0.01, 0.20) if abs(x) > 0.74 and not 0.86 < abs(x) < 2.04], 0.028)
    # Somebody made a splash here before: it still runs down from under the edge.
    rnd = np.random.RandomState(4)
    for k in range(34):
        x, d, w = rnd.uniform(-SIDE, SIDE), rnd.uniform(0.06, 0.62) ** 1.3, rnd.uniform(0.020, 0.045)
        if abs(x) < 0.75: continue
        m.tube([(x, EDGE + 0.005, -0.12), (x, EDGE + 0.002, -0.17), (x + rnd.uniform(-0.01, 0.01), EDGE, -0.17 - d * 0.6), (x, EDGE, -0.17 - d)], [w * 2.2, w * 1.5, w * 0.8, w * 0.8], 'Shiny', '#6be032', seg=8, smooth_path=3, flat=0.6)
        m.ball((x, EDGE - 0.002, -0.17 - d), (w * 1.15, w * 0.8, w * 1.5), 'Shiny', '#6be032', seg=10)
    for s in (-1, 1):  # pipes that keep it full
        m.tube([(s * 3.05, EDGE + 0.1, -0.45), (s * 3.05, EDGE - 0.22, -0.45), (s * 3.05, EDGE - 0.32, -0.55), (s * 3.05, EDGE - 0.32, -0.80)], 0.115, 'Metal', '#7d7896', seg=18, smooth_path=4, part='Pipes')
        m.ring((s * 3.05, EDGE - 0.32, -0.80), 0.118, 0.028, 'Metal', '#a49fbc', seg=20, part='Pipes'); m.ring((s * 3.05, EDGE - 0.02, -0.45), 0.12, 0.03, 'Metal', '#a49fbc', rot=(90, 0, 0), seg=20, part='Pipes')
        m.tube([(s * 3.05, EDGE - 0.32, -0.78), (s * 3.05, EDGE - 0.32, SLIME - 0.1)], [0.075, 0.055], 'Shiny', '#6be032', seg=12, part='Pipes')
    # The tank it's all in.
    m.part = 'Tank'
    m.box((0, NEAR, (RIM - 2.4) / 2), (2 * SIDE + 0.3, 0.14, 2.4 + RIM), 'Metal', '#6f6a8c', bevel=0.015)
    for s in (-1, 1): m.box((s * (SIDE + 0.08), (NEAR + EDGE) / 2, -1.2), (0.16, EDGE - NEAR + 0.2, 2.4), 'Flat', '#3a2478', bevel=0.01)
    n = 34
    for k in range(n):  # careful
        w = (2 * SIDE + 0.3) / n; x = -SIDE - 0.15 + w * k
        m.box((x + w / 2, NEAR, RIM + 0.03), (w * 1.002, 0.20, 0.065), 'Flat', GOLD if k % 2 else INK)
    m.box((0, NEAR - 0.09, -1.55), (2 * SIDE + 0.3, 0.04, 0.45), 'Flat', INK, bevel=0.01)
    m.text('DO NOT DRINK', (0, NEAR - 0.115, -1.56), 0.30, 'Glow', '#ffcf4a', deep=0.004, part='Letters')
    m.box((0, -6.0, -2.42), (14, 8.0, 0.04), 'Flat', '#120d22')
    # The back: panels in a bow, light between them.
    m.part = 'Back'
    n = 13
    for k in range(n):
        a = math.radians(-66 + 132 * k / (n - 1)); r = 5.6; mid = Vector((0, FAR - 5.05, 0)); p = mid + Vector((math.sin(a) * r, math.cos(a) * r, 1.95))
        wide = r * math.radians(132 / (n - 1)) - 0.10
        m.box(p, (wide, 0.12, 4.1), 'Flat', ['#45278f', '#5b2f9e', '#38217f'][k % 3], bevel=0.03, rot=(0, 0, -math.degrees(a)))
        inside = Matrix.Translation(p) @ turn(0, 0, -math.degrees(a))
        for j in range(3):  # stars, stamped into them
            if (k + j) % 2 == 0:
                star = [(math.cos(t) * q, math.sin(t) * q) for i in range(10) for t, q in [(math.pi / 2 + i * math.pi / 5, 0.24 if i % 2 == 0 else 0.105)]]
                m.slab(star, 0.035, 'Shiny', '#8a58d8', m=inside @ at((0, -0.055, -1.15 + 1.15 * j), (90, 0, 0)), bevel=0.008)
        if k < n - 1:
            b = a + math.radians(66 / (n - 1)); q = mid + Vector((math.sin(b) * (r - 0.02), math.cos(b) * (r - 0.02), 1.9))
            m.box(q, (0.055, 0.05, 3.6), 'Glow', TEAL if k < (n - 1) / 2 else PINK, bevel=0.012, rot=(0, 0, -math.degrees(b)), part='Strips')
    m.box((0, FAR + 0.6, 1.9), (13, 0.05, 6.0), 'Flat', '#0d0820')
    for s in (-1, 1):
        x0, x1 = sorted((s * 3.55, s * 5.6)); curtain(m, x0, x1, 1.45, -0.02, 4.3, '#a01838', 9)
        question(m, s * 2.72, 3.05, 0.0, 1.95, TEAL if s < 0 else PINK, '#fff0c0', s * 7)
        m.lathe([(0.42, 0), (0.42, 0.05), (0.36, 0.09)], 'Shiny', '#241458', c=(s * 2.72, 3.05, 0.0), seg=36, part='Marks')
    sign(m)
    # What hangs from the ceiling.
    m.part = 'Truss'
    for dy, dz in ((0, 0), (0.28, 0), (0.14, 0.26)): m.tube([(-5.4, 0.1 + dy, 3.55 + dz), (5.4, 0.1 + dy, 3.55 + dz)], 0.028, 'Metal', '#8d89a8', seg=8)
    for k in range(27):
        x = -5.2 + 0.4 * k; a, b, c = (0, 0), (0.28, 0), (0.14, 0.26)
        for p, q in ((a, c), (c, b), (b, a)): m.tube([(x, 0.1 + p[0], 3.55 + p[1]), (x + 0.2, 0.1 + q[0], 3.55 + q[1])], 0.012, 'Metal', '#8d89a8', seg=6)
    for x, aim in ((-2.9, 14), (-1.45, 0), (0, 0), (1.45, 0), (2.9, -14)):
        w = at((x, 0.1, 3.30), (-28, aim, 0))
        bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=20, radius1=0.15, radius2=0.10, depth=0.32); m.add(bm, 'Flat', '#2b2740', w)
        bm = bmesh.new(); bmesh.ops.create_circle(bm, cap_ends=True, segments=20, radius=0.125); m.add(bm, 'Glow', '#fff4d8', w @ move(0, 0, -0.163) @ turn(180, 0, 0), part='Letters')
        m.tube([(x - 0.15, 0.1, 3.32), (x - 0.15, 0.1, 3.52), (x + 0.15, 0.1, 3.52), (x + 0.15, 0.1, 3.32)], 0.014, 'Metal', '#8d89a8', seg=6)
    return m


def lamps():
    sc = bpy.context.scene
    def lamp(kind, p, to, power, col, **k):
        l = bpy.data.lights.new('L', kind); l.energy, l.color = power, col
        for n, v in k.items(): setattr(l, n, v)
        o = bpy.data.objects.new('L', l); o.location = p; sc.collection.objects.link(o)
        o.rotation_euler = (Vector(to) - Vector(p)).to_track_quat('-Z', 'Y').to_euler(); return o
    warm, teal, pink, goo = (1.0, 0.90, 0.74), (0.10, 0.80, 0.95), (1.0, 0.22, 0.55), (0.35, 1.0, 0.12)
    for x in (-STAND, 0, STAND):  # on the two of them, and on the host
        lamp('SPOT', (x * 0.9, -2.6, 4.3), (x, 0.3 if x else 1.05, 0), 420, warm, spot_size=math.radians(30), spot_blend=0.6, shadow_soft_size=0.10)
    lamp('AREA', (0, -5.0, 3.8), (0, 1.5, 0.5), 260, (0.80, 0.74, 1.0), shape='RECTANGLE', size=7.0, size_y=1.6)
    # Up and down the back wall.
    for s, c in ((-1, teal), (1, pink)):
        lamp('AREA', (s * 2.9, 3.2, 0.12), (s * 3.1, 4.6, 2.2), 95, c, shape='RECTANGLE', size=3.0, size_y=0.25)
        lamp('SPOT', (s * 1.2, 0.6, 3.6), (s * 3.1, 3.6, 0.6), 420, c, spot_size=math.radians(62), spot_blend=0.9, shadow_soft_size=0.2)
        lamp('SPOT', (s * 2.4, -1.6, 3.9), (s * 4.4, 1.5, 1.6), 260, (1.0, 0.62, 0.48), spot_size=math.radians(48), spot_blend=0.9, shadow_soft_size=0.2)
    lamp('AREA', (0, 3.55, 1.60), (0, 4.2, 2.6), 42, (1.0, 0.80, 0.50), shape='RECTANGLE', size=4.4, size_y=0.2)
    # The slime, which glows.
    lamp('AREA', (0, (NEAR + EDGE) / 2, SLIME + 0.02), (0, (NEAR + EDGE) / 2, 3), 120, goo, shape='RECTANGLE', size=2 * SIDE - 0.2, size_y=EDGE - NEAR - 0.3)


def shine():
    """For a picture: what's lit by itself is."""
    for o in bpy.data.objects:
        if o.type == 'MESH' and o.name.split('.')[0].split('_')[-1] in DARK:
            for mat in o.data.materials:
                b = next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); src = b.inputs['Base Color'].links
                if src: mat.node_tree.links.new(src[0].from_socket, b.inputs['Emission Color'])
                b.inputs['Emission Strength'].default_value = 1.4


def look(samples=16):
    kit.clear(); m = Everything(); root, obs = m.objects(); lamps(); shine()
    bpy.ops.mesh.primitive_plane_add(size=1, location=(0, (NEAR + EDGE) / 2, SLIME)); s = bpy.context.object; s.scale = (2 * SIDE, EDGE - NEAR, 1); mat = kit.material('Shiny').copy(); s.data.materials.append(mat)
    b = next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    for l in list(b.inputs['Base Color'].links): mat.node_tree.links.remove(l)
    b.inputs['Base Color'].default_value = (0.08, 0.6, 0.02, 1); b.inputs['Emission Color'].default_value = (0.1, 0.7, 0.02, 1); b.inputs['Emission Strength'].default_value = 0.5
    for name, x in (('Podium', -STAND), ('Podium', STAND), ('Host', 0)):
        before = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(OUT, name + '.fbx'))
        for o in [o for o in bpy.data.objects if o not in before and o.parent is None]: o.location += Vector((x, 0, 0)) if name == 'Podium' else Vector(HOST)
    for k, (p, t, lens) in enumerate((((0, -9.8, 1.15), (0, 0.5, 0.95), 34), ((0, -7.2, 1.35), (0, 0.5, 0.42), 58))):
        cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); cam.data.lens = lens; cam.location = p; cam.rotation_euler = (Vector(t) - Vector(p)).to_track_quat('-Z', 'Y').to_euler(); bpy.context.scene.collection.objects.link(cam)
        kit.render(os.path.join(WORK, 'studio%d.png' % k), cam, (960, 540), samples, (0.01, 0.01, 0.02))
    print('faces', m.faces())


def sizes(v, f):
    """How big each loose piece should be on the light map: small ones don't need much."""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    e = np.concatenate([f[:, :2], f[:, 1:]])
    count, which = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(len(v), len(v))), directed=False)
    lo, hi = np.full((count, 3), 1e9), np.full((count, 3), -1e9)
    np.minimum.at(lo, which, v); np.maximum.at(hi, which, v)
    big = (hi - lo).max(1); k = np.ones(count)
    k[big < 0.5] = 0.6; k[lo[:, 2] > 3.2] = 0.35; k[(hi[:, 2] < -2.3) | (lo[:, 1] > FAR + 0.3)] = 0.15
    return k[which][:, None].astype(np.float32)


def build():
    import xatlas
    kit.clear(); t = time.time(); m = Everything()
    made = [kit.build(f'{part}_{mat}', b, mat) for (part, mat), b in sorted(m.bins.items())]
    for o in made: tri = o.modifiers.new('tri', 'TRIANGULATE'); tri.keep_custom_normals = True
    dg = bpy.context.evaluated_depsgraph_get()
    for o in made:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg); me.name = o.name; o.modifiers.clear(); o.data = me
        # Nobody ever sees a back, or what's under the floor.
        bm = bmesh.new(); bm.from_mesh(me)
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.normal.y > 0.75 or f.calc_center_median().z < -2.41], context='FACES'); bm.to_mesh(me); bm.free()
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
    lo, hi, p.texels_per_unit = 20.0, 200.0, 70.0
    for _ in range(6):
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
    root = bpy.data.objects.new('Studio', None); bpy.context.scene.collection.objects.link(root)
    for o in made: o.parent = root
    kit.export('Studio', [root] + made)
    print('Studio.fbx', os.path.getsize(os.path.join(OUT, 'Studio.fbx')) >> 10, f'KB, {time.time() - t:.0f}s')


def one(samples):
    t = time.time(); bpy.ops.wm.open_mainfile(filepath=BLEND); lamps(); sc = bake.cycles(samples)
    sc.world.node_tree.nodes['Background'].inputs[0].default_value = (0.012, 0.010, 0.022, 1)
    for o in bpy.data.objects:
        if o.type == 'MESH' and o.name.split('_')[-1] in DARK: o.visible_shadow = False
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
    {'look': look, 'build': build, 'bake': lambda: one(int(sys.argv[2]) if len(sys.argv) > 2 else 48), 'pack': pack}[what]()
