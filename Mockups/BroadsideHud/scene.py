"""What stands behind the HUD: Broadside's own models, seen from where the game puts the camera (ShipView.Look). python3 scene.py [draft] [wheel gun load bail end], into work/"""
import os, sys
MINE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(MINE, '..', '..', 'Art', 'Broadside'))
from base import *
import crew, menu, ship, world
from bpy_extras.object_utils import world_to_camera_view

RED, BLUE = menu.RED, menu.BLUE
C = Matrix(((-1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))  # Unity's axes into Blender's, as S() does


def euler(x, y, z): return Matrix.Rotation(math.radians(y), 4, 'Y') @ Matrix.Rotation(math.radians(x), 4, 'X') @ Matrix.Rotation(math.radians(z), 4, 'Z')


def facing(f, up=(0, 1, 0)):
    f = Vector(f).normalized(); r = Vector(up).cross(f).normalized(); u = f.cross(r)
    m = Matrix((r, u, f)).transposed().to_4x4()
    return m


def unity(m): return C @ m @ C.inverted()
def T(p): return Matrix.Translation(Vector(p))


def way(yaw, pitch=0):
    a, b = math.radians(yaw), math.radians(pitch)
    return Vector((math.sin(a) * math.cos(b), math.sin(b), math.cos(a) * math.cos(b)))


def place(at, yaw, pitch=0, roll=0): return unity(T(at) @ euler(-pitch, yaw, roll))


def sea(size, deep=0.0):
    """The menu's water with a hole in it where our own ship is, and more of it out to the horizon."""
    o = menu.water(bpy.context.scene)
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg)
    n = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('co', n); n = n.reshape(-1, 3)
    mid = (n.max(0) + n.min(0)) / 2; mid[2] = 0
    n -= mid; n[:, 2] *= size
    me.vertices.foreach_set('co', n.ravel())
    if deep is not None:
        inside = {i for i in np.nonzero((abs(n[:, 0]) < 2.7) & (n[:, 1] > -8) & (n[:, 1] < 7.2))[0] if abs(n[i, 0]) < half(-n[i, 1], 0.4) - 0.1}
        bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table()
        bmesh.ops.delete(bm, geom=[bm.verts[i] for i in inside], context='VERTS'); bm.to_mesh(me); bm.free()
    o.modifiers.clear(); o.data = me
    if not me.materials: me.materials.append(bpy.data.materials['sea'])
    for p in me.polygons: p.use_smooth = True
    bpy.ops.mesh.primitive_plane_add(size=6000, location=(0, 0, -0.5 * size)); bpy.context.object.data.materials.append(bpy.data.materials['sea'])
    return o


def lights(squall):
    sc = bpy.context.scene
    menu.sky(sc)
    for n in sc.world.node_tree.nodes:
        if n.type == 'VALTORGB' and len(n.color_ramp.elements) > 3 and squall:
            for e, c in zip(n.color_ramp.elements, ((0.30, 0.34, 0.36), (0.22, 0.27, 0.31), (0.13, 0.17, 0.21), (0.07, 0.1, 0.13), (0.03, 0.05, 0.075))): e.color = (*c, 1)
        if n.type == 'MIX' and squall: n.inputs['B'].default_value = (0.2, 0.235, 0.26, 1)
        if n.type == 'BACKGROUND' and squall: n.inputs[1].default_value = 1.15
    s = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sc.collection.objects.link(s)
    s.data.energy, s.data.color, s.data.angle = (0.9, (0.75, 0.85, 1.0), 0.6) if squall else (7.0, (1.0, 0.62, 0.34), 0.02)
    return s


def hands(eye, bits):
    """bits: (model, where, turned), in the eye's own axes."""
    for model, at, turned in bits: menu.painted(menu.put(model, eye @ unity(T(at) @ turned)), RED)


def stretch(model, a, b, eye):
    a, b = Vector(a), Vector(b)
    menu.put(model, eye @ unity(T(a) @ facing(b - a) @ Matrix.Diagonal((1, 1, (b - a).length, 1))))


def spray(name, col, rough, alpha=1.0):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'][0]
    b.inputs['Base Color'].default_value = (*col, 1); b.inputs['Roughness'].default_value = rough; b.inputs['Alpha'].default_value = alpha
    return m


def jet(at, side, size):
    """Water coming in at a hole, and the hole."""
    rng = np.random.default_rng(int(size * 100) + int(at[2] * 10))
    dark, foam = spray('dark', (0.01, 0.008, 0.006), 0.9), spray('foam', (0.72, 0.85, 0.88), 0.15, 0.8)
    bpy.ops.mesh.primitive_circle_add(vertices=15, radius=0.17 * size, fill_type='NGON'); o = bpy.context.object
    for v in o.data.vertices: v.co *= rng.uniform(0.7, 1.25)
    o.matrix_world = unity(T(at) @ euler(0, 90, 0)); o.data.materials.append(dark)
    for i in range(26):
        cu = bpy.data.curves.new('jet', 'CURVE'); cu.dimensions = '3D'; cu.bevel_depth = rng.uniform(0.006, 0.026) * size
        sp = cu.splines.new('POLY'); pts = []
        v = Vector((-side * rng.uniform(1.5, 2.3), rng.uniform(0.0, 0.7), rng.uniform(-0.28, 0.28))); p0 = Vector(at) + Vector((0, *rng.uniform(-0.07, 0.07, 2)))
        for k in range(12):
            t = k * 0.045 * size; pts.append(p0 + v * t + Vector((0, -4.9 * t * t, 0)))
        sp.points.add(len(pts) - 1)
        for q, p in zip(sp.points, pts): q.co = (*S(*p), 1); q.radius = 1.0
        ob = bpy.data.objects.new('jet', cu); cu.materials.append(foam); bpy.context.scene.collection.objects.link(ob)


def draw(name, size, samples):
    kit.clear()
    sc = bpy.context.scene
    squall = name == 'bail'
    sun = lights(squall)
    low = Vector((-0.62, 0.70, -0.36))
    fov, foe, own, eye, marks = 64, None, Matrix(), None, {}
    if name == 'wheel':
        sea(1.0)
        foe = place((-15, -0.25, 37), 68, 2, -3); low = Vector((0.55, 0.62, -0.42))
        menu.put(world.Island(), place((62, -0.6, 118), 20))
        eye = place((0, 1 + 1.60 - 0.05, -4.95 - 0.28), -7, -5)
    if name in ('gun', 'load'):
        sea(1.0)
        foe = place((47, -0.45, 3.5), 196, 1, 4); low = Vector((0.45, -0.62, -0.42))
        menu.put(world.Rock1(), place((120, -0.6, 60), 20))
        eye = place((1.62 - 1.4, 0.72 + 0.7 - 0.7 * math.sin(math.radians(4)), -0.75), 90, 4 if name == 'gun' else 1); fov = 59
    if name == 'bail':
        sea(1.7); own = Matrix(); foe = place((38, -0.2, 34), 120, -2, 5)
        eye = place((-0.45, 1.58, -1.75), 21, -19)
    if name == 'end':
        sea(1.0, None)
        foe = place((0, -2.3, 0), 60, 26, 17); own = place((-15, -0.2, 30), 95, 1, -2); low = Vector((0.85, -0.3, -0.42))
        menu.put(world.Island(), place((70, -0.6, 130), 20))
        eye = unity(T((9.5, 4.6, -15.5)) @ facing(Vector((-1.0, 1.9, 1.5)) - Vector((9.5, 4.6, -15.5)))); fov = 50
    sun.rotation_euler = low.to_track_quat('-Z', 'Y').to_euler()

    # Our own ship without its sailor: those are our eyes.
    was, menu.crew.standing = crew.standing, (crew.standing if name == 'end' else lambda: [])
    mine = menu.vessel(RED, own, 118 if name == 'wheel' else 20, ((1, GUN_Z[0]),) if name == 'load' else ())
    menu.crew.standing = was
    menu.vessel(BLUE, foe, -20)

    if name == 'wheel':
        for side, f in ((-1, crew.GripL), (1, crew.GripR)):
            a = math.radians(side * 43 - 8)
            turned = euler(0, 0, side * 90 - math.degrees(a)) @ euler(6, side * -6, 0)
            menu.painted(menu.put(f(), unity(T((math.sin(a) * 0.45, 1 + WHEEL_UP + math.cos(a) * 0.45, WHEEL_Z - 0.21)) @ turned)), RED)
    if name == 'gun': hands(eye, [(m, (0.33, -0.28, 0.6), facing((-0.12, 0.045, 0.5))) for m in (crew.Linstock(), crew.PoleR())])
    if name == 'load':
        block = eye.inverted() @ S(2.2, 0.62, -1.42); block = C.inverted() @ block
        r = Vector((0.22, -0.32, 0.62)); f = facing(block - r); l = r + f @ Vector((0, 0, 0.25))
        hands(eye, [(crew.PoleR(), r, f), (crew.PoleL(), l, f)])
        stretch(ship.Line(), r, block, eye); stretch(ship.Line(), r, (0.4, -1.3, 0.5), eye)
    if name == 'bail':
        hands(eye, [(crew.Bucket(), (0.06, -0.40, 0.78), euler(0, 82, 0))])
        for s, f, elbow, spot in ((1, crew.PoleR, (0.36, -0.62, 0.12), (0.06, -0.245, 0.78)), (-1, crew.PoleL, (-0.36, -0.62, 0.12), (-0.09, -0.5, 0.76))):
            hands(eye, [(f(), spot, facing(Vector(spot) - Vector(elbow)) @ euler(0, 0, 8 if s > 0 else -20))])
        jet((2.24, 0.86, 0.75), 1, 1.0); jet((-2.24, 0.8, 1.0), -1, 0.8); jet((2.02, 0.95, 3.25), 1, 0.7)
        # What has gathered in the waist.
        bpy.ops.mesh.primitive_grid_add(x_subdivisions=60, y_subdivisions=100, size=1); o = bpy.context.object
        for v in o.data.vertices:
            z = -3.4 + 7.0 * (v.co.y + 0.5); h = half(z, 0.65) - 0.1
            p = S(v.co.x * 2 * h, 0.64 + 0.02 * math.sin(z * 5 + v.co.x * 9) + 0.012 * math.sin(z * 11 - v.co.x * 21), z); v.co = p
        m = spray('bilge', (0.03, 0.13, 0.14), 0.07); o.data.materials.append(m)
        t = m.node_tree; b = [n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'][0]; b.inputs['Alpha'].default_value = 0.86
        n1, bump = menu.node(t, 'ShaderNodeTexNoise', Scale=5, Detail=5), menu.node(t, 'ShaderNodeBump', Strength=0.35, Distance=0.05)
        t.links.new(n1.outputs[0], bump.inputs['Height']); t.links.new(bump.outputs[0], b.inputs['Normal'])
        bpy.ops.object.shade_smooth()

    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam)
    cam.data.sensor_fit, cam.data.angle, cam.data.clip_start, cam.data.clip_end = 'VERTICAL', math.radians(fov), 0.04, 5000
    # Unity's eye looks along +z with y up: Blender's camera along -z.
    look = eye.to_3x3() @ S(0, 0, 1); up = eye.to_3x3() @ S(0, 1, 0)
    r = look.cross(up); m = Matrix((r, up, -look)).transposed().to_4x4(); m.translation = eye.translation; cam.matrix_world = m
    sc.render.resolution_x, sc.render.resolution_y = size
    bpy.context.view_layer.update()

    def on(p): q = world_to_camera_view(sc, cam, p); return (round(q.x * 1600), round((1 - q.y) * 900))
    marks['foe'] = on(foe @ S(0, 1, 0)); marks['mast'] = on(foe @ S(0, 9.6, 0.8))
    if name in ('gun', 'load'):
        up_ = math.radians(6.2)
        for far in range(10, 125, 5):
            t = far / (math.cos(up_) * 48); marks[far] = on(S(1.62 + 0.95 + far, 0.8 + 48 * math.sin(up_) * t - 6 * t * t, -0.75))
        marks['far'] = round(47 - 2.6)
    print(name, marks, flush=True)
    sc.view_settings.look = 'AgX - Medium High Contrast'
    kit.render(os.path.join(MINE, 'work', name + '.png'), cam, size, samples, (0, 0, 0), 0.95 if squall else 0.35)


if __name__ == '__main__':
    args = sys.argv[1:]; draft = 'draft' in args
    for n in [a for a in args if a != 'draft'] or ['wheel', 'gun', 'load', 'bail', 'end']: draw(n, (800, 450) if draft else (1600, 900), 16 if draft else 48)
