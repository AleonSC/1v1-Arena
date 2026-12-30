"""The garage on the left of the kitchen, where the band practises and the pool table stands. A part of the lobby like the yard, and a model of its own: you see it through its door, and walk in. In this order:

    python3 garage.py build        the garage with its light-map coordinates  -> work/garage.blend and Garage.fbx
    python3 garage.py lamp 128     the light of the lamps over the table, which have a switch, 5 minutes  \\ side by side
    python3 garage.py night 128    what's always on: the sign, and the evening under the big door         /
    python3 garage.py pack         -> GarageLamp.png and GarageNight.png: sqrt(light * 8 / 6), as the living room has them
    python3 garage.py air          the lamps for whatever moves  -> DenGarage.cginc

Where everything stands is in Floor.cs (GarageThings), the table and its lamp in pooltable.py. Parts: 'Near' is the wall that the camera looks through, and the ceiling; 'Lamp' is what hangs over the table,
which isn't there when you look down on that. 'Top...' is a game on that table: each of them is lit as if it were the one that's up, and 'Yoke' is what it hangs in (DenGarage.cs turns them). What's in the street comes from Outside.png: see Yonder in Den.cginc.
"""
import math, time
from base import *
import bake, furniture, hall, kitchen, lounge, pooltable, props, room
from room import wall
from stored import stored

X0, X1, Z0, Z1, HIGH, D0, D1, DTALL, PX, PZ = PLAN['garage']; T = PLAN['garagethings']  # from where to where, and how high; its door from the kitchen; the table's middle
GX, GW, GH = -7.90, 2.70, 2.12  # the big door to the street: its middle, how wide and how high
AHEAD = GX, 1.05, Z1            # and what you look through there: Den.cginc has the same
SIZE, TOP, GAIN = 2048, 6.0, 8.0
SETS = ('lamp', 'night')
BLEND = os.path.join(WORK, 'garage.blend')
TOPS = ('TopPool', 'TopHockey', 'TopFoosball')  # all of them are in the same place
DARK = ('Glow', 'Screen', 'Shade', 'Pane')
WARM, BULBS, SIGN = (1.0, 0.74, 0.46), [(PX + k * 0.62, 1.63, PZ) for k in (-1, 0, 1)], (X0 + 0.25, 1.86, T['Loveseat'][1])


def block(m, x0, x1, y0, y1, z0, z1, mat, col, **k): m.box((-(x0 + x1) / 2, -(z0 + z1) / 2, (y0 + y1) / 2), (abs(x1 - x0), abs(z1 - z0), abs(y1 - y0)), mat, col, **k)


LEFT_, FAR_, RIGHT_, NEAR_ = move(-X0, 0, 0) @ turn(z=-90), move(0, -Z1, 0) @ turn(z=180), move(-X1, 0, 0) @ turn(z=90), move(0, -Z0, 0)
# On these x is: LEFT_ the plan's z, FAR_ the plan's x, RIGHT_ minus the plan's z, NEAR_ minus the plan's x.


def shell(m, col, planks, ceiling):
    """Walls, ceiling, and the holes for both doors."""
    for part, at_, long, holes in (('Body', LEFT_ @ move(Z0, 0, 0), Z1 - Z0, []), ('Body', FAR_ @ move(X0, 0, 0), X1 - X0, [(GX - GW / 2 - X0, GX + GW / 2 - X0, 0, GH)]), ('Body', RIGHT_ @ move(-Z1, 0, 0), Z1 - Z0, [(Z1 - D1, Z1 - D0, 0, DTALL)]), ('Near', NEAR_ @ move(-X1, 0, 0), X1 - X0, [])):
        m.part = part; wall(m, at_, long, holes, paper=('Plaster', col), tall=HIGH, planks=('Panel', planks))
    m.part = 'Near'; m.quad([spot(X0, Z0, HIGH), spot(X0, Z1, HIGH), spot(X1, Z1, HIGH), spot(X1, Z0, HIGH)], 'Plaster', ceiling, cuts=2); m.part = 'Body'
    # The way in: this side of the frame, the other is kitchen.py's. And its door, which stands open.
    mid = kitchen.GARWALL
    for z, s in ((D0, -1), (D1, 1)): block(m, X1 - 0.02, mid, 0, DTALL, z - 0.018, z + 0.018, 'Panel', TIMBER, bevel=0.005); block(m, X1 - 0.024, X1 + 0.024, 0, DTALL + 0.08, z - 0.007 if s > 0 else Z0, z + 0.077 if s > 0 else z + 0.007, 'Panel', TIMBER, bevel=0.008)  # one of them as wide as what's left of the wall
    block(m, X1 - 0.02, mid, DTALL, DTALL + 0.04, D0 - 0.02, D1 + 0.02, 'Panel', TIMBER, bevel=0.005); block(m, X1 - 0.028, X1 + 0.028, DTALL, DTALL + 0.085, D0 - 0.078, D1 + 0.078, 'Panel', TIMBER, bevel=0.008); block(m, X1 - 0.01, mid, 0, 0.014, D0, D1, 'Steel', '#8d9296', bevel=0.004)
    d = Model('Leaf'); w = D1 - D0 - 0.04; d.box((w / 2, 0, DTALL / 2), (w, 0.040, DTALL - 0.02), 'Paint', '#efe5cd', bevel=0.004)
    for z, h in ((0.52, 0.72), (1.46, 0.86)):
        for x in (0.27, 0.73): [d.box((x * w, s * 0.021, z), (w * 0.34, 0.010, h), 'Paint', '#dccfae', bevel=0.004) for s in (-1, 1)]
    for s in (-1, 1): d.cyl((w - 0.07, s * 0.045, 1.0), 0.010, 0.05, 'Steel', BRASS, rot=(90, 0, 0), seg=12); d.ball((w - 0.07, s * 0.075, 1.0), 0.028, 'Steel', BRASS, seg=16)
    m.merge(d, Matrix.Translation(spot(X1 - 0.03, D0 + 0.03)) @ turn(z=-4)); m.box(spot(X1 - 0.003, D1 + 0.24, 1.18), (0.012, 0.075, 0.115), 'Plastic', hall.SWITCH_PLATE, bevel=0.004); m.box(spot(X1 - 0.012, D1 + 0.24, 1.185), (0.012, 0.014, 0.028), 'Plastic', hall.SWITCH_FLIP, bevel=0.002, rot=(0, 15, 0))


def street(m, col, up=0.0, trim=TIMBER):
    """The door for cars, in four panels, the top one with windows. up: how far it's open."""
    a, b = GX - GW / 2, GX + GW / 2; q = GH / 4
    for x in (a, b): block(m, x - 0.05, x + 0.05, 0, GH + 0.05, Z1 - 0.03, Z1 + 0.14, 'Panel', trim, bevel=0.008)
    block(m, a - 0.05, b + 0.05, GH, GH + 0.10, Z1 - 0.03, Z1 + 0.14, 'Panel', trim, bevel=0.008)
    for s, x in ((1, a + 0.06), (-1, b - 0.06)): m.tube([spot(x, Z1 - 0.05, 0.02), spot(x, Z1 - 0.05, GH - 0.10), spot(x, Z1 - 0.13, GH + 0.10), spot(x, Z1 - 0.36, GH + 0.17), spot(x, Z1 - 2.3, GH + 0.19)], 0.016, 'Steel', '#a9adb1', seg=8, smooth_path=4); [block(m, x - 0.012, x + 0.012, GH + 0.19, HIGH, Z1 - q_ - 0.01, Z1 - q_ + 0.01, 'Steel', '#a9adb1') for q_ in (0.9, 2.2)]
    for k in range(4):
        y0 = k * q + up
        if y0 + q > GH + 0.02:  # that one lies under the ceiling
            n = (y0 - GH) / q; z = Z1 - 0.40 - n * q; block(m, a + 0.07, b - 0.07, GH + 0.17, GH + 0.21, z - q + 0.01, z, 'Paint', col, bevel=0.006); continue
        z0 = Z1 + 0.012; hole = k == 3
        if not hole: block(m, a + 0.05, b - 0.05, y0 + 0.004, y0 + q - 0.004, z0, z0 + 0.04, 'Paint', col, bevel=0.006)
        for i in range(4):
            u0 = a + 0.05 + (GW - 0.10) * i / 4; u1 = u0 + (GW - 0.10) / 4
            if hole:
                for v0, v1, w0, w1 in ((u0, u1, y0 + 0.004, y0 + 0.10), (u0, u1, y0 + q - 0.10, y0 + q - 0.004), (u0, u0 + 0.06, y0, y0 + q), (u1 - 0.06, u1, y0, y0 + q)): block(m, v0, v1, w0, w1, z0, z0 + 0.04, 'Paint', col, bevel=0.003, seg=1)
                block(m, (u0 + u1) / 2 - 0.010, (u0 + u1) / 2 + 0.010, y0 + 0.09, y0 + q - 0.09, z0 + 0.008, z0 + 0.03, 'Paint', col)
            else: block(m, u0 + 0.05, u1 - 0.05, y0 + 0.075, y0 + q - 0.075, z0 - 0.010, z0 + 0.01, 'Paint', shade(col, 1.05), bevel=0.008)
    m.box(spot(GX, Z1 - 0.012, up + q * 0.9), (0.16, 0.03, 0.035), 'Steel', '#a9adb1', bevel=0.006)
    m.part = 'Sky'; z = Z1 + 2.6; m.quad([spot(GX - 5, z, -1.6), spot(GX + 5, z, -1.6), spot(GX + 5, z, 5), spot(GX - 5, z, 5)], 'Pane', WHITE, alpha=0.0); m.part = 'Body'
    if up: block(m, a - 0.6, b + 0.6, -0.06, -0.012, Z1 + 0.02, Z1 + 2.6, 'Floor', '#77757a'); block(m, a, b, -0.02, 0.0, Z1 - 0.02, Z1 + 0.14, 'Floor', '#6a6870')


def rack(n=5, wood='#5a371f'):
    """For cues, on the wall. Faces -y."""
    m = Model('Rack'); w = 0.13 * n + 0.10
    m.box((0, -0.012, 1.02), (w, 0.024, 1.36), 'Panel', shade(wood, 0.8), bevel=0.008); m.box((0, -0.05, 0.40), (w, 0.10, 0.05), 'Panel', wood, bevel=0.008); m.box((0, -0.04, 1.42), (w, 0.08, 0.035), 'Panel', wood, bevel=0.008); m.box((0, -0.035, 1.70), (w + 0.06, 0.07, 0.05), 'Panel', wood, bevel=0.012)
    for k in range(n):
        x = (k - (n - 1) / 2) * 0.13
        if k != 1: pooltable.cue(m, (x, -0.055, 0.428), (x, -0.055, 1.70 - 0.06), ('#4e2f1d', '#7a2f2a', '#24508a', '#2f6b4f', '#3a2417')[k % 5])
    return m


def posters(m, side, xs, names, y=1.72, w=0.46, h=0.69):
    """side: one of those above. xs: where along the wall."""
    for i, (x, n) in enumerate(zip(xs, names)): m.merge(room.Pinned(n, w, h, True), side @ at((x, -0.006, y), (0, (-1.5, 1.2, 0.6)[i % 3], 0)))


def bike(m, col):
    """A BMX, standing. Its front to +x, on z = 0."""
    r = 0.245; W0, W1 = (-0.46, 0, r), (0.46, 0, r)
    for c in (W0, W1):
        m.ring(c, r - 0.024, 0.025, 'Rubber', BLACK, seg=44, sides=10, rot=(90, 0, 0)); m.ring(c, r - 0.052, 0.009, 'Steel', '#c4c8cb', seg=44, sides=6, rot=(90, 0, 0)); m.cyl(c, 0.022, 0.09, 'Steel', '#c4c8cb', rot=(90, 0, 0), seg=16)
        for k in range(18): a = k * math.tau / 18; m.tube([(c[0], 0.02 * (-1) ** k, c[2]), (c[0] + (r - 0.055) * math.cos(a), 0, c[2] + (r - 0.055) * math.sin(a))], 0.0015, 'Steel', '#d5d9dc', seg=4)
    B, S, H, F = (-0.09, 0, 0.27), (-0.17, 0, 0.56), (0.31, 0, 0.60), (0.335, 0, 0.51); t = lambda a, b, q=0.016: m.tube([a, b], q, 'Gloss', col, seg=12)
    t(B, S); t(S, H); t(B, F); t(H, F, 0.020)
    for s in (-1, 1): t((-0.46, s * 0.045, r), (-0.10, s * 0.02, 0.27), 0.009); t((-0.46, s * 0.045, r), (-0.17, s * 0.015, 0.53), 0.008); m.tube([(0.34, s * 0.02, 0.49), (0.36, s * 0.045, 0.46), (0.46, s * 0.05, r)], 0.012, 'Steel', '#d5d9dc', seg=10); m.tube([(0.285, 0, 0.70), (0.27, s * 0.12, 0.72), (0.25, s * 0.17, 0.86), (0.20, s * 0.32, 0.88)], 0.010, 'Steel', '#d5d9dc', seg=10, smooth_path=3); m.tube([(0.222, s * 0.25, 0.874), (0.20, s * 0.33, 0.88)], 0.016, 'Rubber', INK, seg=10); m.tube([(-0.09, s * 0.05, 0.27), (-0.09 + s * 0.11, s * 0.06, 0.27 - s * 0.10)], 0.008, 'Steel', '#d5d9dc', seg=8); m.box((-0.09 + s * 0.11, s * 0.10, 0.27 - s * 0.10), (0.09, 0.08, 0.018), 'Rubber', INK, bevel=0.004)
    m.tube([(0.31, 0, 0.58), (0.285, 0, 0.71)], 0.014, 'Steel', '#d5d9dc', seg=10); m.tube([S, (-0.19, 0, 0.64)], 0.012, 'Steel', '#d5d9dc', seg=10); m.box((-0.17, 0, 0.66), (0.24, 0.12, 0.04), 'Rubber', BLACK, bevel=0.018, seg=3); m.cyl((-0.09, 0.03, 0.27), 0.075, 0.006, 'Steel', '#c4c8cb', rot=(90, 0, 0), seg=28)
    m.box((0.30, -0.0, 0.79), (0.02, 0.17, 0.13), 'Paint', YELLOW, bevel=0.006); m.text('8', (0.314, 0, 0.79), 0.12, 'Paint', INK, 0.0005, rot=(90, 0, 90)); return m


def oval(m):
    """The rug under the table."""
    n = 60
    for r0, r1, c in ((0, 0.62, '#b8432f'), (0.62, 0.72, '#e8dfc8'), (0.72, 0.84, '#e0a93a'), (0.84, 0.89, '#e8dfc8'), (0.89, 1.0, '#274b47')):
        bm = bmesh.new(); f = lambda r, i: spot(PX + 1.95 * r * math.cos(i * math.tau / n), PZ + 1.42 * r * math.sin(i * math.tau / n), 0.012); A, B = [[bm.verts.new(f(r, i)) for i in range(n)] for r in (max(r0, 0.02), r1)]
        for i in range(n): bm.faces.new((A[i], A[(i + 1) % n], B[(i + 1) % n], B[i]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.normal_update()
        if bm.faces[:][0].normal.z < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
        m.add(bm, 'Cloth', c, smooth=0)


def neon(m, side, x, y, words, col, size):
    keep, m.place = m.place, m.place @ side; w = 0.62 * size * len(words) + 0.2; m.box((x, -0.018, y), (w, 0.024, size * 1.75), 'Paint', '#17181b', bevel=0.01); m.text(words, (x, -0.045, y), size, 'Glow', col, deep=0.007, fine=4, alpha=0.0)
    m.tube([(x + a * (w / 2 - 0.04), -0.045, y + b * (size * 0.875 - 0.04)) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1), (-1, -0.98))], 0.006, 'Glow', '#4ad0ff', seg=8, alpha=0.0); m.place = keep


def Garage():
    m = Model('Garage'); shell(m, '#c9803c', '#8f5f38', '#d8cdb4'); street(m, '#b8432f', up=1.06); m.quad([spot(X0, Z1), spot(X0, Z0), spot(X1, Z0), spot(X1, Z1)], 'Floor', '#86776a', cuts=3); oval(m)
    def put(name, model, part='Body'): x, z, a = T[name]; m.merge(model, standing(x, z, 0, a), part=part)
    def made(f): k = Model('K'); f(k); return k
    put('DrumKit', made(furniture.DrumKit)); put('GuitarAmp', made(furniture.GuitarAmp)); put('Guitar', stored('Guitar')); put('Loveseat', lounge.Loveseat(2, '#2f6b4f')); put('StereoTower', made(furniture.StereoTower)); put('Beanbag', props.Beanbag()); put('Bike', made(lambda k: bike(k, '#1f8a86')), 'Near')
    put('PoolTable', pooltable.Feet()); put('PoolTable', pooltable.Yoke(), 'Yoke'); [put('PoolTable', f(), t) for f, t in ((pooltable.PoolTop, 'TopPool'), (pooltable.HockeyTop, 'TopHockey'), (pooltable.FoosballTop, 'TopFoosball'))]; put('PoolTable', pooltable.Lamp(('#c0392f', '#f0b429', '#1f8a86'), tall=HIGH), 'Lamp')
    m.merge(rack(4), RIGHT_ @ move(-1.05, 0, 0)); neon(m, LEFT_, SIGN[2], SIGN[1], 'LOUD', '#ff5a4a', 0.27)
    posters(m, LEFT_, (0.45, 1.10, 1.78), ('PosterAces', 'PosterSunrise', 'PosterBroadside')); posters(m, RIGHT_, (0.55,), ('PosterZombies',)); m.part = 'Near'; posters(m, NEAR_, (9.4, 8.75, 8.1), ('PosterMasquerade', 'PosterApex', 'PosterTightrope')); m.part = 'Body'
    return m


def eyes():
    """Where somebody could be who looks at it all."""
    return [spot(x, z, y) for x in (-10.0, -9.2, -7.85, -6.4, -5.6) for z in (-2.1, -1.2, 0.0, 1.1, 2.2) for y in (0.35, 0.9, 1.5, 2.2)] + [spot(x, z, y) for x in (-10.2, -7.85, -5.5) for z in (-4.85, -4.0) for y in (0.8, 1.95)] + [spot(x, D0 + 0.4, y) for x in (-4.8, -3.6) for y in (0.8, 1.6)] + [spot(PX + x, PZ + z, y) for x in (-0.8, 0, 0.8) for z in (-0.3, 0.3) for y in (0.80, 1.1)] + [spot(PX, PZ, 2.5)]


def build():
    import xatlas
    from light import pieces_
    def sizes(v, f):
        which, lo, hi = pieces_(v, f); d = (hi - lo).max(1); k = np.full(len(d), 1.0); k[d < 0.3] = 0.7; k[d < 0.08] = 0.4; k[lo[:, 2] > HIGH - 0.1] = 0.4; dots = d < 0.01; k[hi[:, 1] < -Z1 - 0.2] = 0.4
        mid = (lo + hi) / 2; on = (np.abs(mid[:, 0] + PX) < 1.2) & (np.abs(mid[:, 1] + PZ) < 0.7) & (hi[:, 2] > pooltable.HIGH - 0.125) & (hi[:, 2] < 1); k[on] = np.maximum(k[on], 1.0) * 1.6; k[dots] = 0.4; return k[which][:, None].astype(np.float32)  # what you look at from close by
    kit.clear(); t = time.time(); made = [kit.build(f'{part}_{mat}', b, mat) for (part, mat), b in sorted(Garage().bins.items())]
    for o in made: tri = o.modifiers.new('tri', 'TRIANGULATE'); tri.keep_custom_normals = True
    dg = bpy.context.evaluated_depsgraph_get()
    for o in made: me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg); me.name = o.name; o.modifiers.clear(); o.data = me
    gone = 0
    for top in TOPS[1:]:  # each as if it were the only one
        rest = [o for o in made if not o.name.startswith(TOPS) and not o.name.startswith('Sky')]; keep = [(o, o.data) for o in rest]; gone += bake.seen(rest + [o for o in made if o.name.startswith(top)], eyes())
        for o, me in keep: o.data = me
    gone += bake.seen([o for o in made if not o.name.startswith(TOPS[1:] + ('Sky',))], eyes()); print(f'{gone} hidden triangles taken out, {sum(len(o.data.polygons) for o in made)} left, {time.time() - t:.0f}s', flush=True)
    lit = [o for o in made if o.name.split('_')[-1] not in DARK]; atlas = xatlas.Atlas()
    for o in lit:
        me = o.data; v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v); f = np.empty(len(me.loops), np.uint32); me.loops.foreach_get('vertex_index', f); v, f = v.reshape(-1, 3), f.reshape(-1, 3); atlas.add_mesh(v * sizes(v, f), f)
    c, p = xatlas.ChartOptions(), xatlas.PackOptions(); c.max_iterations, c.normal_deviation_weight, c.max_cost = 1, 1.0, 4.0; p.resolution, p.padding, p.bilinear, p.rotate_charts = SIZE, 2, True, True; lo, hi, p.texels_per_unit = 8.0, 300.0, 90.0
    for _ in range(9):
        atlas.generate(c, p); print(f'{p.texels_per_unit:.1f} texels a metre: {atlas.atlas_count} page(s), {atlas.utilization:.0%} full, {time.time() - t:.0f}s', flush=True)
        if atlas.atlas_count == 1:
            lo = p.texels_per_unit
            if hi - lo < 3: break
        else:
            hi = p.texels_per_unit
            if hi - lo < 3: p.texels_per_unit = lo; atlas.generate(c, p); break
        p.texels_per_unit = (lo + hi) / 2 if hi < 300 else lo * 1.3
    for i, o in enumerate(lit): _, idx, uv = atlas.get_mesh(i); o.data.uv_layers.new(name='Light').data.foreach_set('uv', uv[idx.ravel()].astype(np.float32).ravel())
    for o in made:
        if 'Light' not in o.data.uv_layers: o.data.uv_layers.new(name='Light')
        o.data.uv_layers['UVMap'].active_render = True
    root = bpy.data.objects.new('Garage', None); bpy.context.scene.collection.objects.link(root)
    for o in made: o.parent = root
    kit.export('Garage', [root] + made); bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True); print('Garage.fbx', os.path.getsize(os.path.join(OUT, 'Garage.fbx')) >> 10, 'KB')


def up_(p): return spot(p[0], p[2], p[1])


def shine(which):
    from light import lamp
    if which == 'lamp':
        lamp('AREA', up_((PX, 2.52, PZ)), 26, 2.4, (1.0, 0.76, 0.50))  # what comes back from the ceiling
        for p in BULBS: lamp('POINT', up_(p), 6, 0.05, WARM)
    else:
        lamp('AREA', up_(SIGN), 6, 0.6, (1.0, 0.35, 0.28), up_((X0 + 2, 1.4, SIGN[2]))); lamp('AREA', up_((GX, 0.6, Z1 + 1.1)), 16, 1.6, (0.80, 0.50, 0.72), up_((GX, 0.3, 0)))
    for o in bpy.data.objects:
        if o.name.endswith('_Glow'): o.visible_shadow = False
        if o.name.startswith('Sky'): o.hide_render = True


def light(which, samples):
    t = time.time(); bpy.ops.wm.open_mainfile(filepath=BLEND); shine(which); sc = bake.cycles(samples); sc.cycles.use_light_tree = True; sc.world.node_tree.nodes['Background'].inputs[0].default_value = (0.006, 0.007, 0.012, 1) if which == 'night' else (0, 0, 0, 1)
    im = bpy.data.images.new('bake', SIZE, SIZE, float_buffer=True, alpha=True); im.colorspace_settings.name = 'Non-Color'
    for m in bpy.data.materials:
        if not m.use_nodes: continue
        for b in [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED']: b.inputs['Metallic'].default_value = 0; b.inputs['Specular IOR Level'].default_value = 0; b.inputs['Emission Strength'].default_value = 0
        n = m.node_tree.nodes.new('ShaderNodeTexImage'); n.image = im; m.node_tree.nodes.active = n
    lit = [o for o in bpy.data.objects['Garage'].children if o.name.split('_')[-1] not in DARK and len(o.data.polygons)]; bpy.ops.object.select_all(action='DESELECT')
    for o in lit: o.data.uv_layers.active = o.data.uv_layers['Light']; o.select_set(True)
    # The room with the first game on the table, and then the others where that was.
    for n, top in enumerate(TOPS):
        for o in bpy.data.objects:
            if o.name.startswith(TOPS): o.hide_render = not o.name.startswith(top)
        for o in lit: o.select_set(o.name.startswith(top) or n == 0 and not o.name.startswith(TOPS))
        bpy.context.view_layer.objects.active = next(o for o in lit if o.select_get()); bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT', 'INDIRECT'}, margin=0, use_clear=n == 0, uv_layer='Light')
    np.savez_compressed(os.path.join(WORK, f'garage-{which}.npz'), light=bake.pixels(im).astype(np.float16)); print(which, f'baked, {time.time() - t:.0f}s', flush=True)


def pack():
    from light import calm, quiet
    from PIL import Image
    light_ = {which: np.load(os.path.join(WORK, f'garage-{which}.npz'))['light'].astype(np.float32) for which in SETS}; every = sum(d[..., :3].mean(-1) for d in light_.values())
    for which, d in light_.items():
        raw, cover = d[..., :3] * GAIN, (d[..., 3] > 0.5) & (every > 1e-5); near = bake.spread(raw, cover, 3); all_ = np.ones_like(cover); out = calm(np.stack([bake.denoise(quiet(near[..., i], all_), cover) for i in range(3)], -1), cover)
        print(which, 'mean light', raw[cover].mean(0) / GAIN, '99%', np.percentile(raw[cover], 99, 0) / GAIN); a = bake.spread(np.sqrt(np.clip(out / TOP, 0, 1)), cover); path = os.path.join(OUT, f'Garage{which.title()}.png')
        Image.fromarray((np.clip(a[::-1], 0, 1) * 255 + 0.5).astype(np.uint8), 'RGB').save(path, optimize=True); print(path, os.path.getsize(path) >> 10, 'KB')


def air():
    """What reaches things that move: as in light.py, how strong the lamps are follows from the light on the walls, the floor and the furniture."""
    from PIL import Image
    from scipy.optimize import nnls
    bpy.ops.wm.open_mainfile(filepath=BLEND); P, N, U, dice = [], [], [], np.random.default_rng(4)
    for o in bpy.data.objects:  # 150 places on every square metre
        if o.type != 'MESH' or o.name.split('_')[-1] in DARK or o.name.startswith(('Sky', 'Lamp') + TOPS[1:]): continue
        me = o.data; me.calc_loop_triangles(); uv = me.uv_layers['Light'].data
        for t in me.loop_triangles:
            for _ in range(dice.poisson(t.area * 150)):
                a, b = dice.random(2); a, b = (1 - a, 1 - b) if a + b > 1 else (a, b); k = (1 - a - b, a, b); c = o.matrix_world @ sum((me.vertices[v].co * w for v, w in zip(t.vertices, k)), Vector()); n = t.normal
                if -c.y > Z1 or -c.x > X1: continue
                P.append((-c.x, c.z, -c.y)); N.append((-n.x, n.z, -n.y)); U.append([sum(uv[l].uv[i] * w for l, w in zip(t.loops, k)) for i in (0, 1)])
    P, N, U = map(np.array, (P, N, U)); up = N[:, 1] * 0.5 + 0.5; print(len(P), 'places')
    def seen(name): a = np.asarray(Image.open(os.path.join(OUT, name + '.png')), np.float32)[::-1] / 255; h, w = a.shape[:2]; return a[np.clip((U[:, 1] * h).astype(int), 0, h - 1), np.clip((U[:, 0] * w).astype(int), 0, w - 1)] ** 2 * TOP
    def term(at_, size): d = np.array(at_) - P; far = (d * d).sum(1); return np.clip((N * d).sum(1) / np.sqrt(far) * 0.8 + 0.2, 0, 1) / (far + size)
    def under(at_): d = np.array(at_) - P; q = np.clip((d[:, 1] / np.maximum(np.hypot(d[:, 0], d[:, 2]), 1e-3) - 0.12) / 0.26, 0, 1); return q * q * (3 - 2 * q)
    def fit(name, basis):
        light_ = seen(name); A = np.stack(basis, 1); w = np.ones(len(A))
        for _ in range(12): out = np.stack([nnls(A * w[:, None], light_[:, c] * w)[0] for c in range(3)], 1); off = (light_ - A @ out).mean(1); w = np.where(off < 0, 0.6, 1) / np.sqrt((np.abs(off) + 0.03) * (0.3 + (A @ out).mean(1)))
        print(name, 'off by', np.abs(A @ out - light_).mean().round(3), 'of', light_.mean().round(3)); return out
    sky, street_ = (PX, 2.45, PZ), (GX, 0.6, Z1 + 0.5); lamp_ = fit('GarageLamp', [1 - up, up, sum(term(b, 0.12) * under(b) for b in BULBS), term(sky, 1.5)]); night = fit('GarageNight', [1 - up, up, term(SIGN, 0.15), term(street_, 0.8)])
    v = lambda c: ', '.join(f'{q:.3f}' for q in c)
    open(os.path.join(OUT, 'DenGarage.cginc'), 'w').write(f"""// Written by Art/Den/garage.py: the garage's door, and the light in there for whatever moves about in it.
#define GARAGE_DOOR float4({v((kitchen.GARWALL, D0, D1, DTALL))}) // the wall between the kitchen and the garage, and the hole in it: from where to where along it, and how high
#define GARAGE_NEAR {Z0 - 0.06:.3f} // what has a smaller z is in the bedroom, which goes on past that wall
#define GARAGE_STREET float3({v(AHEAD)}) // what you look out through, under the big door
#define GARAGE_LAMP_LOW half3({v(lamp_[0])})
#define GARAGE_LAMP_HIGH half3({v(lamp_[1])})
#define GARAGE_BULB half3({v(lamp_[2])}) // each of the three over the table
#define GARAGE_CEILING half3({v(lamp_[3])}) // and what comes back from the ceiling
#define GARAGE_CEILING_AT float3({v(sky)})
#define GARAGE_NIGHT_LOW half3({v(night[0])})
#define GARAGE_NIGHT_HIGH half3({v(night[1])})
#define GARAGE_SIGN half3({v(night[2])})
#define GARAGE_SIGN_AT float3({v(SIGN)})
#define GARAGE_EVENING half3({v(night[3])})
#define GARAGE_EVENING_AT float3({v(street_)})
#define GARAGE_TABLE float4({v((PX, PZ, pooltable.OUTX, pooltable.OUTY))}) // the table that flips over: its middle, and half its size
#define GARAGE_AXLE {pooltable.MID:.3f} // how high the axle is that it turns on
static const float3 GARAGE_BULB_AT[3] = {{ {', '.join(f'float3({v(b)})' for b in BULBS)} }};
"""); print('DenGarage.cginc')


if __name__ == '__main__':
    what = sys.argv[1]; n = int(sys.argv[2]) if len(sys.argv) > 2 else 96
    if what in SETS: light(what, n)
    else: {'build': build, 'pack': pack, 'air': air}[what]()
