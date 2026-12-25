"""The six beasts. They come from Model-Storage (Assets/Models/Top-Down Arena), a repository of its own, where each is one mesh
that doesn't move. Here each is turned to look along -y, set down on the middle and taught one movement.

A movement is two poses, s = 1 and s = -1, either side of the one it was modelled in. The shader (RipBeast) goes from one to the
other as  spot + s * one + s * s * two,  with  s = sin(time - phase),  which passes exactly through all three. It finds them in
the texture coordinates: uv0 = phase, how far up the body; uv1 = one.xy; uv2 = one.z, two.x; uv3 = two.yz.
"""
from base import *
from scipy.spatial import cKDTree

STORE = os.environ.get('MODEL_STORAGE', os.path.join(kit.ROOT, '..', 'Model-Storage'))
SOURCE = os.path.join(STORE, 'Assets', 'Models', 'Top-Down Arena')
# The name there, how far it looks away from -y (None: found out from its two halves being alike, near this), how long it gets, triangles.
FROM = {'Phoenix': ('Phoenix', None, -32, 2.9, 7000), 'Wyvern': ('Wyvern', None, -40, 3.1, 7000), 'Tortoise': ('Tortoise Oracle', -90, 0, 2.5, 11000),
        'Stag': ('Spirit Stag', 0, 0, 2.5, 7000), 'Mammoth': ('Woolly Mammoth', 0, 0, 2.7, 11000), 'Octopus': ('Octopus Familiar', None, -38, 2.1, 11000)}


def load(name):
    here, turned, guess, long, faces = FROM[name]
    with bpy.data.libraries.load(os.path.join(SOURCE, here, 'Source~', here + '.blend')) as (src, dst):
        dst.objects = src.objects
    for o in dst.objects:
        bpy.context.scene.collection.objects.link(o)
    bpy.context.view_layer.update()
    ob = next(o for o in dst.objects if o.type == 'MESH')
    count = sum(len(p.vertices) - 2 for p in ob.data.polygons)
    if count > faces:
        d = ob.modifiers.new('fewer', 'DECIMATE'); d.ratio = faces / count
    dg = bpy.context.evaluated_depsgraph_get(); dg.update()
    me = bpy.data.meshes.new_from_object(ob.evaluated_get(dg), depsgraph=dg)
    me.transform(ob.matrix_world)
    v = spots(me)
    c, turned = middle(v, guess) if turned is None else (np.array([(v[:, 0].min() + v[:, 0].max()) / 2, (v[:, 1].min() + v[:, 1].max()) / 2]), turned)
    me.transform(kit.turn(0, 0, turned) @ Matrix.Translation((-c[0], -c[1], -v[:, 2].min())))
    v = spots(me)
    size = long / max(v[:, 1].max() - v[:, 1].min(), (v[:, 0].max() - v[:, 0].min()) * (0.9 if name in ('Phoenix', 'Wyvern') else 1), v[:, 2].max())
    me.transform(kit.scale(size))
    v = spots(me)
    me.transform(Matrix.Translation((0, -(v[:, 1].min() + v[:, 1].max()) / 2, 0)))
    for o in list(dst.objects):
        bpy.data.objects.remove(o)
    return me


def spots(me):
    v = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('co', v)
    return v.reshape(-1, 3)


def middle(v, guess):
    """Where the plane between its two halves is, and how far it has to be turned to stand at x = 0."""
    best = (9e9,)
    p = v[::3]
    for a in np.arange(guess - 14, guess + 14.1, 1.0):
        r = math.radians(a)
        x, y = p[:, 0] * math.cos(r) - p[:, 1] * math.sin(r), p[:, 0] * math.sin(r) + p[:, 1] * math.cos(r)
        front = y < np.quantile(y, 0.6)  # tails hang where they like
        for m in np.quantile(x, np.arange(0.40, 0.61, 0.02)):
            q = np.stack([x - m, y, p[:, 2]], 1)[front]
            d, _ = cKDTree(q).query(q * [-1, 1, 1])
            if np.minimum(d, 0.2).mean() < best[0]:
                best = (np.minimum(d, 0.2).mean(), a, m, np.median(y))
    _, a, m, y = best
    r = math.radians(-a)
    print('   turned', round(float(a), 1), 'off by', round(float(best[0]), 4))
    return np.array([m * math.cos(r) - y * math.sin(r), m * math.sin(r) + y * math.cos(r)]), a


def ease(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def swing(v, pivot, axis, angle):
    """Turns each spot round a line through its pivot by its own angle."""
    p, k, a = v - pivot, np.asarray(axis, float) / np.linalg.norm(axis), angle[:, None]
    return pivot + p * np.cos(a) + np.cross(np.broadcast_to(k, p.shape), p) * np.sin(a) + k * (p @ k)[:, None] * (1 - np.cos(a))


def poses(name, v):
    """Returns pose(s) and each spot's phase."""
    x, y, z = v.T
    side = np.sign(x)
    lo, hi = v.min(0), v.max(0)
    rad = math.radians
    if name in ('Phoenix', 'Wyvern'):
        body = 0.20 if name == 'Phoenix' else 0.22
        tail = ease(y, 0.25, hi[1])
        wing = ease(np.abs(x), body, body + 0.28) * (1 - ease(y, 0.55, 0.85) * (np.abs(x) < 0.75) if name == 'Wyvern' else 1 - ease(y, 0.42, 0.62))
        out = np.clip((np.abs(x) - body) / (hi[0] - body), 0, 1)
        level = float(np.median(z[(np.abs(x) < body) & (y < 0.2)]))

        def pose(s):
            a = -side * (rad(34) * s + rad(14)) * wing * (0.75 + 0.45 * out)
            p = swing(v, np.stack([side * body, 0 * x, 0 * x + level + 0.05], 1), (0, 1, 0), a)
            p[:, 2] += (-0.05 * s) * (1 - wing) + 0.16 * s * tail * (1 - wing)
            return p
        return pose, 0.55 * out * wing + 1.9 * tail * (1 - wing)
    if name == 'Tortoise':
        r = np.hypot(x, y)
        head = ease(-y, 0.80, 1.0) * (np.abs(x) < 0.45)
        leg = ease(np.abs(x), 0.48, 0.72) * ease(np.abs(y), 0.30, 0.5) * (z < 0.62) * (1 - head)

        def pose(s):
            p = swing(v, np.stack([side * 0.55, np.sign(y) * 0.45, 0 * x + 0.42], 1), (1, 0, 0), rad(26) * s * leg)
            p[:, 2] += 0.07 * s * head
            p[:, 0] += 0.02 * s * head
            return p
        return pose, np.where(leg > 0, np.where(x * y > 0, 0.0, math.pi), 0.6)
    if name == 'Stag':
        hip = 0.50 * hi[2]
        front = y < 0
        leg = ease(hip - z, -0.06, 0.30)
        head = ease(-y, 0.40, 0.75) * ease(z, 0.55 * hi[2], 0.7 * hi[2])
        tail = ease(y, 0.85, 1.1) * (z > hip)

        def pose(s):
            p = swing(v, np.stack([0 * x, np.where(front, -0.42, 0.50), 0 * x + hip], 1), (1, 0, 0), rad(24) * s * leg)
            p = np.where(head[:, None] > 0, swing(p, np.array([0, -0.40, 0.62 * hi[2]]), (1, 0, 0), rad(5) * s * head), p)
            p[:, 0] += 0.10 * s * tail
            return p
        return pose, np.where(leg > 0, np.where(front, 0.0, 2.2) + 0.7 * (x > 0), 0.8)
    if name == 'Mammoth':
        hip = 0.40 * hi[2]
        front = y < 0.05
        leg = ease(hip - z, 0.0, 0.3) * (y > -0.80)
        head = ease(-y, 0.62, 0.85)
        trunk = ease(-y, 0.95, 1.02) * ease(1.0 - z, 0.0, 0.7) * (np.abs(x) < 0.17)

        def pose(s):
            p = swing(v, np.stack([0 * x, np.where(front, -0.35, 0.55), 0 * x + hip], 1), (1, 0, 0), rad(15) * s * leg)
            p = np.where(head[:, None] > 0, swing(p, np.array([0, -0.6, 1.2]), (1, 0, 0), rad(6) * s * head), p)
            p[:, 0] += 0.13 * s * trunk
            return p
        return pose, np.where(leg > 0, np.where(x * np.where(front, 1, -1) > 0, 0.0, math.pi), 0.0)
    # Octopus: every arm lifts after the one before it.
    r, turn = np.hypot(x, y), np.arctan2(y, x)
    arm = ease(r, 0.34, 0.75) * (1 - ease(z, 0.42, 0.62))

    def pose(s):
        k = np.stack([np.cos(turn), np.sin(turn)], 1)
        a = (rad(20) * s + rad(12)) * arm
        q, h = r - 0.40, z - 0.40
        out, up = 0.40 + q * np.cos(a) - h * np.sin(a), 0.40 + q * np.sin(a) + h * np.cos(a)
        p = v.copy()
        p[:, 0], p[:, 1], p[:, 2] = np.where(arm > 0, k[:, 0] * out, x), np.where(arm > 0, k[:, 1] * out, y), np.where(arm > 0, up, z + 0.035 * s * ease(z, 0.6, 1.2))
        return p
    return pose, np.where(arm > 0, 2 * turn + 1.2 * r, 0.0)


def make(name):
    """The mesh as an object, ready for export."""
    me = load(name)
    v = spots(me)
    n = len(me.loops)
    vi = np.empty(n, dtype=np.int64); me.loops.foreach_get('vertex_index', vi)
    glows = np.array([m is not None and m.name.startswith('Glow') for m in me.materials] or [False])
    mats = np.empty(len(me.polygons), dtype=np.int64); me.polygons.foreach_get('material_index', mats)
    starts = np.empty(len(me.polygons), dtype=np.int64); me.polygons.foreach_get('loop_total', starts)
    glow = np.repeat(glows[mats], starts)
    src = me.color_attributes['Color']
    c = np.empty(n * 4, dtype=np.float32); src.data.foreach_get('color', c)
    c = np.clip(c.reshape(-1, 4), 0, 1)
    c[:, :3] = np.where(c[:, :3] <= 0.0031308, c[:, :3] * 12.92, 1.055 * c[:, :3] ** (1 / 2.4) - 0.055)
    c[:, 3] = glow
    pose, phase = poses(name, v)
    up, down, rest = pose(1.0), pose(-1.0), pose(0.0)
    one, two = (up - down) / 2, (up + down) / 2 - rest
    me.vertices.foreach_set('co', rest.astype(np.float32).ravel())
    while me.uv_layers:
        me.uv_layers.remove(me.uv_layers[0])
    phase = np.broadcast_to(phase, len(v))
    for i, (a, b) in enumerate(((phase, v[:, 2] / v[:, 2].max()), (one[:, 0], one[:, 1]), (one[:, 2], two[:, 0]), (two[:, 1], two[:, 2]))):
        me.uv_layers.new(name=f'UV{i}').data.foreach_set('uv', np.stack([a, b], 1)[vi].astype(np.float32).ravel())
    for a in list(me.color_attributes):
        me.color_attributes.remove(a)
    me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER').data.foreach_set('color_srgb', c.ravel())
    me.materials.clear(); me.materials.append(kit.material('Plastic'))
    me.update()
    ob = bpy.data.objects.new('Beast_Spirit', me)
    bpy.context.scene.collection.objects.link(ob)
    ob['one'], ob['two'] = one.astype(float).ravel().tolist(), two.astype(float).ravel().tolist()
    print(f'   {len(v)} spots, {sum(len(p.vertices) - 2 for p in me.polygons)} triangles, moves up to {np.linalg.norm(one, axis=1).max():.2f}, size', (v.max(0) - v.min(0)).round(2))
    return ob


def posed(ob, s, phased=True):
    """Bends it the way the shader does, for a picture."""
    me = ob.data
    n = len(me.vertices)
    one, two = (np.array(ob[k]).reshape(n, 3) for k in ('one', 'two'))
    uv = np.empty(len(me.loops) * 2, dtype=np.float32); me.uv_layers['UV0'].data.foreach_get('uv', uv)
    vi = np.empty(len(me.loops), dtype=np.int64); me.loops.foreach_get('vertex_index', vi)
    phase = np.zeros(n); phase[vi] = uv.reshape(-1, 2)[:, 0]
    k = np.sin(s - phase)[:, None] if phased else np.full((n, 1), s)
    me.vertices.foreach_set('co', (spots(me) + k * one + k * k * two).astype(np.float32).ravel())
    me.update()


if __name__ == '__main__':  # python3 beasts.py out.png: all of them, in three moments of their movement
    kit.clear()
    objs = []
    for j, name in enumerate(FROM):
        print(name)
        for i, s in enumerate((0.0, 1.57, 4.71)):
            ob = make(name) if len(sys.argv) < 3 or name in sys.argv[2:] else None
            if ob is None:
                continue
            posed(ob, s)
            ob.matrix_world = Matrix.Translation((j * 3.3, 0, -i * 2.7)) @ kit.turn(28, 0, 0) @ kit.turn(0, 0, 32)
            objs.append(ob)
    bpy.context.view_layer.update()
    kit.picture(sys.argv[1], objs, (1800, 800), view=(0, -1, 0), samples=10, far=21, lens=40, world=1.2)
