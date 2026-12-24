"""Sculpting helpers for build.py: shapes from distance fields, lofts and cloth, all in Unity's axes.

Everything here is written in Unity's space (x right, y up, z ahead, metres) and turned round when it becomes a Blender
object, so the numbers match the C# ones.
"""
import math
import bpy
import numpy as np
from mathutils import Vector


# ---------------------------------------------------------------- axes

def to_blender(p):
    """Unity (x, y, z) -> Blender (-x, -z, y). The FBX importer turns it back."""
    p = np.asarray(p, float)
    return np.stack([-p[..., 0], -p[..., 2], p[..., 1]], -1)


def to_unity(p):
    p = np.asarray(p, float)
    return np.stack([-p[..., 0], p[..., 2], -p[..., 1]], -1)


# ---------------------------------------------------------------- distance fields. P: (..., 3)

def V(*a):
    return np.array(a, float)


def length(p):
    return np.sqrt((p * p).sum(-1))


def ease(a, b, x):
    t = np.clip((x - a) / (b - a), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def hill(x, mid, wide):
    return np.exp(-((x - mid) / wide) ** 2)


def ball(P, c, r):
    """An ellipsoid; r is one radius or three."""
    r = np.broadcast_to(np.asarray(r, float), (3,))
    q = (P - V(*c)) / r
    k = length(q)
    return (k - 1.0) * k / np.maximum(length(q / r), 1e-6) if r.max() - r.min() > 1e-6 else (k - 1.0) * r[0]


def rod(P, a, b, ra, rb=None, flat=1.0, across=None):
    """A round-ended stick that may get thinner. flat < 1 squashes it along `across`."""
    a, b = V(*a), V(*b)
    rb = ra if rb is None else rb
    d = b - a
    q = P - a
    t = np.clip((q @ d) / (d @ d), 0.0, 1.0)
    off = q - t[..., None] * d
    if flat != 1.0:
        n = V(*across) / np.linalg.norm(across)
        off = off + (off @ n)[..., None] * n * (1.0 / flat - 1.0)
        return (length(off) - (ra + (rb - ra) * t)) * min(1.0, flat)
    return length(off) - (ra + (rb - ra) * t)


def box(P, c, half, r=0.0, turn=None):
    q = P - V(*c)
    if turn is not None:
        q = q @ turn
    q = np.abs(q) - (np.asarray(half, float) - r)
    return length(np.maximum(q, 0.0)) + np.minimum(q.max(-1), 0.0) - r


def euler(x=0, y=0, z=0):
    """Columns are the axes of the turned thing. Degrees."""
    x, y, z = (math.radians(v) for v in (x, y, z))
    rx = np.array([[1, 0, 0], [0, math.cos(x), -math.sin(x)], [0, math.sin(x), math.cos(x)]])
    ry = np.array([[math.cos(y), 0, math.sin(y)], [0, 1, 0], [-math.sin(y), 0, math.cos(y)]])
    rz = np.array([[math.cos(z), -math.sin(z), 0], [math.sin(z), math.cos(z), 0], [0, 0, 1]])
    return ry @ rx @ rz


def join(a, b, k):
    """Union, melted together over k metres."""
    h = np.clip(0.5 + 0.5 * (b - a) / k, 0.0, 1.0)
    return b * (1 - h) + a * h - k * h * (1 - h)


def cut(a, b, k=0.002):
    """a without b."""
    return -join(-a, b, k)


def both(a, b, k=0.002):
    return -join(-a, -b, k)


def column(P, stations, axis=1):
    """A soft oval column. stations: (height, middle x, middle z, half width, half depth), bottom up. Returns distance."""
    s = np.array(stations, float)
    y = P[..., axis]
    v = [np.interp(y, s[:, 0], s[:, i]) for i in range(1, 5)]
    # Rounder than straight lines between the stations.
    for i in range(4):
        lo, hi = np.interp(y - 0.025, s[:, 0], s[:, i + 1]), np.interp(y + 0.025, s[:, 0], s[:, i + 1])
        v[i] = 0.5 * v[i] + 0.25 * (lo + hi)
    x, z = (P[..., 0] - v[0]) / v[2], (P[..., 2] - v[1]) / v[3]
    k = np.sqrt(x * x + z * z)
    side = (k - 1.0) * np.minimum(v[2], v[3]) * (1.0 + 0.15 * (k < 1))
    ends = np.maximum(s[0, 0] - y, y - s[-1, 0])
    return np.maximum(side, ends)


def noise(P, size, seed=0):
    """Smooth lumps, -1..1."""
    rng = np.random.default_rng(seed)
    out = np.zeros(P.shape[:-1])
    for _ in range(7):
        d = rng.normal(size=3)
        d *= rng.uniform(0.6, 1.4) / np.linalg.norm(d) * 2 * math.pi / size
        out += np.sin(P @ d + rng.uniform(0, 6.28))
    return out / 4.0


# ---------------------------------------------------------------- distance field -> mesh

def shape(field, low, high, step):
    """Surface nets: one point per crossed cell, one quad per crossed edge. field takes (n, 3) points."""
    low, high = V(*low), V(*high)
    n = np.ceil((high - low) / step).astype(int) + 1
    ax = [low[i] + step * np.arange(n[i]) for i in range(3)]
    d = np.empty(n, np.float32)
    for i in range(0, n[0], 24):
        g = np.stack(np.meshgrid(ax[0][i:i + 24], ax[1], ax[2], indexing="ij"), -1)
        d[i:i + 24] = field(g.reshape(-1, 3)).reshape(g.shape[:3])
    inside = d < 0
    corner = np.stack(np.meshgrid([0, 1], [0, 1], [0, 1], indexing="ij"), -1).reshape(8, 3)
    c = [inside[o[0]:n[0] - 1 + o[0], o[1]:n[1] - 1 + o[1], o[2]:n[2] - 1 + o[2]] for o in corner]
    count = sum(x.astype(np.int8) for x in c)
    cells = np.argwhere((count > 0) & (count < 8))
    index = -np.ones(n - 1, int)
    index[tuple(cells.T)] = np.arange(len(cells))
    total, weight = np.zeros((len(cells), 3)), np.zeros(len(cells))
    for a in range(8):
        for axis in range(3):
            b = corner[a].copy()
            if b[axis]:
                continue
            b[axis] = 1
            pa, pb = cells + corner[a], cells + b
            da, db = d[tuple(pa.T)], d[tuple(pb.T)]
            hit = (da < 0) != (db < 0)
            t = np.where(hit, da / np.where(da == db, 1, da - db), 0)
            total += np.where(hit[:, None], pa + (pb - pa) * t[:, None], 0)
            weight += hit
    points = low + step * total / weight[:, None]
    faces = []
    for axis in range(3):
        u, v = (axis + 1) % 3, (axis + 2) % 3
        a = np.take(inside, range(n[axis] - 1), axis)
        b = np.take(inside, range(1, n[axis]), axis)
        e = np.argwhere(a != b)
        e = e[(e[:, u] > 0) & (e[:, v] > 0) & (e[:, u] < n[u] - 1) & (e[:, v] < n[v] - 1)]
        flip = a[tuple(e.T)]
        q = []
        for du, dv in ((1, 1), (0, 1), (0, 0), (1, 0)):
            k = e.copy()
            k[:, u] -= du
            k[:, v] -= dv
            q.append(index[tuple(k.T)])
        q = np.stack(q, 1)
        q[flip] = q[flip][:, ::-1]
        faces.append(q)
    return points, np.concatenate(faces)


# ---------------------------------------------------------------- Blender objects

materials = {}


def material(name):
    """Named after the Skin it gets in the game (see Skins.cs). The look here is only for Blender's own pictures."""
    if name in materials:
        return materials[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    paint = m.node_tree.nodes.new("ShaderNodeVertexColor")
    paint.layer_name = "Col"
    m.node_tree.links.new(paint.outputs["Color"], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = {"Metal": 0.35, "Leather": 0.5, "Stone": 0.55, "Plain": 0.5}.get(name, 0.85)
    b.inputs["Metallic"].default_value = 1.0 if name == "Metal" else 0.0
    if name == "Lamp":
        m.node_tree.links.new(paint.outputs["Color"], b.inputs["Emission Color"])
        b.inputs["Emission Strength"].default_value = 3.0
    materials[name] = m
    return m


def make(name, points, faces, skin, color, shine=0.36, smooth=True):
    """points in Unity's axes. color: one, or one per point. shine goes into the colour's alpha, as in Sculptor.Use."""
    mesh = bpy.data.meshes.new(name)
    faces = [tuple(int(i) for i in f if i >= 0) for f in faces]
    mesh.from_pydata([tuple(p) for p in to_blender(points)], [], faces)
    mesh.update()
    o = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(o)
    mesh.materials.append(material(skin))
    paint(o, color, shine)
    if smooth:
        mesh.polygons.foreach_set("use_smooth", [True] * len(mesh.polygons))
    return o


def paint(o, color, shine=0.36):
    mesh = o.data
    n = len(mesh.vertices)
    c = np.broadcast_to(np.asarray(color, float), (n, 3))
    layer = mesh.color_attributes.get("Col") or mesh.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
    out = np.empty((n, 4), np.float32)
    out[:, :3] = linear(c)
    out[:, 3] = shine
    layer.data.foreach_set("color", out.ravel())


def linear(c):
    c = np.asarray(c, float)
    return np.where(c <= 0.04045, c / 12.92, ((np.maximum(c, 0) + 0.055) / 1.055) ** 2.4)


def points_of(o):
    p = np.empty(len(o.data.vertices) * 3)
    o.data.vertices.foreach_get("co", p)
    return to_unity(p.reshape(-1, 3))


def colors_of(o):
    layer = o.data.color_attributes["Col"]
    c = np.empty(len(layer.data) * 4)
    layer.data.foreach_get("color", c)
    return c.reshape(-1, 4)


def move_points(o, p):
    o.data.vertices.foreach_set("co", to_blender(p).ravel())
    o.data.update()


def only(o):
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o


def apply(o, kind, **settings):
    """Puts a modifier on and makes it permanent."""
    only(o)
    m = o.modifiers.new(kind, kind)
    for k, v in settings.items():
        setattr(m, k, v)
    bpy.ops.object.modifier_apply(modifier=m.name)
    return o


def thin_out(o, faces):
    """Fewer triangles where it's flat."""
    n = sum(len(p.vertices) - 2 for p in o.data.polygons)
    if n > faces:
        apply(o, "DECIMATE", ratio=faces / n)
    return o


def sculpt(name, field, low, high, step, skin, color, shine=0.36, faces=8000, soften=2):
    p, f = shape(field, low, high, step)
    o = make(name, p, f, skin, (0.5, 0.5, 0.5), shine)
    if soften:
        apply(o, "SMOOTH", factor=0.5, iterations=soften)
    thin_out(o, faces)
    o.data.polygons.foreach_set("use_smooth", [True] * len(o.data.polygons))
    paint(o, color(points_of(o)) if callable(color) else color, shine)
    return o


def slope(f, p, e=0.0015):
    """Which way a field grows."""
    return np.stack([f(p + V(*(e if k == i else 0 for k in range(3)))) - f(p - V(*(e if k == i else 0 for k in range(3)))) for i in range(3)], 1) / (2 * e)


def sheet(name, field, keep, low, high, step, skin, color, shine=0.36, faces=8000, soften=2):
    """The same, but only the part of the surface where keep > 0: cloth, open at a clean edge. Seen from both sides."""
    p, f = shape(field, low, high, step)
    m = keep(p)
    f = f[(m[f] > 0).any(1)]
    used = np.unique(f)
    index = -np.ones(len(p), int)
    index[used] = np.arange(len(used))
    p, f = p[used], index[f]
    for _ in range(4):  # the edge slides along the surface to where it belongs
        m = keep(p)
        n, g = slope(field, p), slope(keep, p)
        n /= np.maximum(length(n), 1e-6)[:, None]
        g -= n * (g * n).sum(1)[:, None]
        push = np.clip(-m / np.maximum((g * g).sum(1), 0.05), 0, step * 1.5)
        p = p + g * push[:, None]
    o = make(name, p, f, skin, (0.5, 0.5, 0.5), shine)
    if soften:
        apply(o, "SMOOTH", factor=0.5, iterations=soften)
    thin_out(o, faces)
    o.data.polygons.foreach_set("use_smooth", [True] * len(o.data.polygons))
    paint(o, color(points_of(o)) if callable(color) else color, shine)
    return o


def merge(name, objects):
    """One object out of several; every skin keeps its own material slot."""
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    if len(objects) > 1:
        bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    o.name = o.data.name = name
    # Joining may leave the same skin in several slots.
    names = [m.name for m in o.data.materials]
    first = {n: names.index(n) for n in names}
    if len(first) < len(names):
        keep = list(first)
        ids = np.empty(len(o.data.polygons), int)
        o.data.polygons.foreach_get("material_index", ids)
        ids = np.array([keep.index(n) for n in names])[ids]
        o.data.materials.clear()
        for n in keep:
            o.data.materials.append(material(n))
        o.data.polygons.foreach_set("material_index", ids)
    return o


# ---------------------------------------------------------------- hard things

def lathe(name, profile, skin, color, shine=0.6, sides=32, at=(0, 0, 0)):
    """profile: (radius, height) from the bottom up (for a disc: from the rim in), turned round +y. Points at radius 0 close it."""
    pts, faces, rows = [], [], []
    for r, y in profile:
        if r <= 1e-6:
            rows.append([len(pts)] * sides)
            pts.append((0, y, 0))
        else:
            rows.append(list(range(len(pts), len(pts) + sides)))
            pts += [(r * math.sin(2 * math.pi * i / sides), y, r * math.cos(2 * math.pi * i / sides)) for i in range(sides)]
    for a, b in zip(rows, rows[1:]):
        for i in range(sides):
            j = (i + 1) % sides
            f = [a[i], a[j], b[j], b[i]]
            f = [v for k, v in enumerate(f) if v not in f[:k]]
            if len(f) > 2:
                faces.append(f[::-1])
    o = make(name, V(*at) + np.array(pts, float), faces, skin, color, shine)
    crease(o)
    return o


def crease(o, angle=38):
    """Smooth, except over sharp edges."""
    if hasattr(o.data, "use_auto_smooth"):
        o.data.use_auto_smooth = True
        o.data.auto_smooth_angle = math.radians(angle)
    else:  # Blender 4.1 and later
        o.data.set_sharp_from_angle(angle=math.radians(angle))


def block(name, at, half, skin, color, shine=0.5, bevel=0.004, turn=None, segments=2):
    p = np.array([(x, y, z) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)], float) * np.asarray(half, float)
    if turn is not None:
        p = p @ turn.T
    o = make(name, p + V(*at), [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], skin, color, shine)
    face_out(o)
    if bevel:
        apply(o, "BEVEL", width=bevel, segments=segments)
        o.data.polygons.foreach_set("use_smooth", [True] * len(o.data.polygons))
        paint(o, color, shine)
    crease(o)
    return o


def face_out(o):
    only(o)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode="OBJECT")


# ---------------------------------------------------------------- cloth

def form(stations, sides=40):
    """What cloth is hung on while it takes its folds. stations: (height, middle z, half width, half depth)."""
    n = len(stations)
    pts = [(w * math.sin(2 * math.pi * i / sides), y, z + d * math.cos(2 * math.pi * i / sides)) for y, z, w, d in stations for i in range(sides)]
    faces = [(r * sides + i, r * sides + (i + 1) % sides, (r + 1) * sides + (i + 1) % sides, (r + 1) * sides + i) for r in range(n - 1) for i in range(sides)]
    o = make("Form", np.array(pts, float), faces, "Cloth", (0.5, 0.5, 0.5))
    face_out(o)
    return o


def drape(name, grid, around, pinned, frames, bump, skin, color, shine=0.36, friction=8.0, bodies=(), stiff=12.0, quality=8, gravity=1.0, wind=None):
    """
    Lets a sheet fall. grid: (rows, columns, 3) points; around: its ends meet; pinned: (rows, columns) how tightly each is held.
    bodies: what it falls on; they are gone afterwards.
    """
    rows, cols = grid.shape[:2]
    faces = []
    for r in range(rows - 1):
        for c in range(cols if around else cols - 1):
            d = (c + 1) % cols
            faces.append((r * cols + c, r * cols + d, (r + 1) * cols + d, (r + 1) * cols + c))
    o = make(name, grid.reshape(-1, 3), faces, skin, (0.5, 0.5, 0.5), shine)
    face_out(o)
    g = o.vertex_groups.new(name="Pin")
    for i, w in enumerate(np.asarray(pinned, float).ravel()):
        if w > 0:
            g.add([i], float(w), "REPLACE")
    for b in bodies:
        b.modifiers.new("Collision", "COLLISION")
        b.collision.thickness_outer = bump
        b.collision.cloth_friction = friction
    m = o.modifiers.new("Cloth", "CLOTH")
    s = m.settings
    s.quality = quality
    s.mass = 0.25
    s.tension_stiffness = s.compression_stiffness = s.shear_stiffness = stiff
    s.bending_stiffness = 0.35
    s.air_damping = 2.0
    s.vertex_group_mass = "Pin"
    s.effector_weights.gravity = gravity
    m.collision_settings.collision_quality = 3
    m.collision_settings.distance_min = 0.003
    m.collision_settings.use_self_collision = False
    m.point_cache.frame_end = frames
    scene = bpy.context.scene
    scene.frame_start, scene.frame_end = 1, frames
    for f in range(1, frames + 1):
        scene.frame_set(f)
    only(o)
    bpy.ops.object.modifier_apply(modifier=m.name)
    scene.frame_set(1)
    for b in bodies:
        bpy.data.objects.remove(b)
    apply(o, "SMOOTH", factor=0.4, iterations=2)
    o.vertex_groups.clear()
    if callable(color):
        paint(o, color(points_of(o)), shine)
    else:
        paint(o, color, shine)
    o.data.polygons.foreach_set("use_smooth", [True] * len(o.data.polygons))
    return o


# ---------------------------------------------------------------- bones

def weigh(o, bones):
    """bones: name -> weight of every point. Keeps the four that matter most."""
    names = list(bones)
    w = np.stack([np.broadcast_to(bones[n], (len(o.data.vertices),)) for n in names], 1).astype(float)
    if w.shape[1] > 4:
        low = np.sort(w, 1)[:, -4][:, None]
        w = np.where(w >= low, w, 0)
    w = np.where(w < 0.01, 0, w)
    w /= np.maximum(w.sum(1, keepdims=True), 1e-9)
    for k, n in enumerate(names):
        g = o.vertex_groups.get(n) or o.vertex_groups.new(name=n)
        for i in np.nonzero(w[:, k])[0]:
            g.add([int(i)], float(w[i, k]), "REPLACE")


def skeleton(name, bones):
    """bones: name -> (parent or None, head, tail) in Unity's axes."""
    a = bpy.data.armatures.new(name)
    o = bpy.data.objects.new(name, a)
    bpy.context.collection.objects.link(o)
    only(o)
    bpy.ops.object.mode_set(mode="EDIT")
    for n, (parent, head, tail) in bones.items():
        b = a.edit_bones.new(n)
        b.head, b.tail = Vector(to_blender(head)), Vector(to_blender(tail))
        if parent:
            b.parent = a.edit_bones[parent]
    bpy.ops.object.mode_set(mode="OBJECT")
    a.display_type = "STICK"
    return o


# ---------------------------------------------------------------- finishing

def unwrap(o):
    """Coordinates in metres, seen from whichever side a face looks to: what the game's tiling skins want."""
    mesh = o.data
    layer = mesh.uv_layers.get("UVMap") or mesh.uv_layers.new(name="UVMap")
    p = points_of(o)
    n = np.empty(len(mesh.polygons) * 3)
    mesh.polygons.foreach_get("normal", n)
    side = np.abs(n.reshape(-1, 3)).argmax(1)  # 0: x, 1: depth, 2: up
    start, total = np.empty(len(mesh.polygons), int), np.empty(len(mesh.polygons), int)
    mesh.polygons.foreach_get("loop_start", start)
    mesh.polygons.foreach_get("loop_total", total)
    v = np.empty(len(mesh.loops), int)
    mesh.loops.foreach_get("vertex_index", v)
    face = np.empty(len(mesh.loops), int)
    for f, (a, k) in enumerate(zip(start, total)):
        face[a:a + k] = side[f]
    q = p[v]
    uv = np.where((face == 0)[:, None], q[:, [2, 1]], np.where((face == 1)[:, None], q[:, [0, 1]], q[:, [0, 2]]))
    layer.data.foreach_set("uv", uv.ravel())


def shade(objects, strength=0.85, reach=0.35, samples=48):
    """Darkens the paint where little light gets in. Everything given stands in everything else's way."""
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = samples
    if scene.world is None:
        scene.world = bpy.data.worlds.new("World")
    scene.world.light_settings.distance = reach
    hidden = [o for o in bpy.data.objects if o.type == "MESH" and o not in objects and not o.hide_render]
    for o in hidden:
        o.hide_render = True
    for o in objects:
        keep = colors_of(o)
        layer = o.data.color_attributes.get("AO") or o.data.color_attributes.new("AO", "FLOAT_COLOR", "POINT")
        o.data.color_attributes.active_color = layer
        o.data.attributes.active_color_name = "AO"
        only(o)
        bpy.ops.object.bake(type="AO", target="VERTEX_COLORS")
        a = np.empty(len(layer.data) * 4)
        layer.data.foreach_get("color", a)
        a = np.clip(a.reshape(-1, 4)[:, 0], 0, 1)
        o.data.color_attributes.remove(o.data.color_attributes["AO"])
        keep[:, :3] *= (1 - strength * (1 - a))[:, None]
        o.data.color_attributes["Col"].data.foreach_set("color", keep.astype(np.float32).ravel())
        o.data.color_attributes.active_color = o.data.color_attributes["Col"]
    for o in hidden:
        o.hide_render = False


def picture(path, look_at, eye, wide=40, size=(700, 900), samples=24, lights=((3, 4, 3, 220), (-3, 2, 2, 90), (0, 3, -4, 160))):
    """A quick render to check on things."""
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = samples
    scene.cycles.use_denoising = False
    scene.render.resolution_x, scene.render.resolution_y = size
    cam = bpy.data.objects.new("Eye", bpy.data.cameras.new("Eye"))
    scene.collection.objects.link(cam)
    a, b = Vector(to_blender(eye)), Vector(to_blender(look_at))
    cam.location = a
    cam.rotation_euler = (b - a).to_track_quat("-Z", "Y").to_euler()
    cam.data.angle = math.radians(wide)
    made = [cam]
    for x, y, z, w in lights:
        l = bpy.data.objects.new("Light", bpy.data.lights.new("Light", "AREA"))
        scene.collection.objects.link(l)
        l.location = Vector(to_blender((x, y, z)))
        l.rotation_euler = (b - l.location).to_track_quat("-Z", "Y").to_euler()
        l.data.energy, l.data.size = w, 1.5
        made.append(l)
    scene.camera = cam
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    for o in made:
        bpy.data.objects.remove(o)
