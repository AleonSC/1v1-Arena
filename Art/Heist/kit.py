"""The workbench: everything the Heist models are made with, on top of Blender's own mesh tools.

Blender's axes are used throughout: z is up, a model's front looks along -y, and its right hand is at -x.
In Unity that comes out as front = +z and right = +x, and a spot (x, z) on the museum's floor plan is at (-x, -z) here.
"""
import math, os
import bpy, bmesh
import numpy as np
from mathutils import Matrix, Vector, Euler, Quaternion

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Heist')
WORK = os.environ.get('HEIST_WORK', os.path.join(HERE, 'work'))
os.makedirs(OUT, exist_ok=True)
os.makedirs(WORK, exist_ok=True)

# How each material looks: (texture, metres per tile, smoothness, metalness). HeistLook.cs has the same table.
MATERIALS = {
    'Marble': ('Marble', 2.0, 0.86, 0.0), 'Tiles': ('Tiles', 2.0, 0.84, 0.0), 'Stone': ('Stone', 1.6, 0.25, 0.0), 'Plaster': ('Plaster', 2.5, 0.18, 0.0),
    'Parquet': ('Parquet', 2.0, 0.62, 0.0), 'Wood': ('Wood', 1.0, 0.55, 0.0), 'Concrete': ('Concrete', 3.0, 0.32, 0.0),
    'Fabric': ('Fabric', 0.2, 0.08, 0.0), 'Leather': ('Leather', 0.16, 0.45, 0.0), 'Bone': ('Stone', 0.5, 0.35, 0.0), 'Skin': ('Plaster', 0.5, 0.4, 0.0),
    'Metal': ('Metal', 0.8, 0.68, 0.9), 'Gold': ('Metal', 0.8, 0.86, 1.0), 'Paint': ('Smooth', 1.0, 0.6, 0.0), 'Jewel': ('Smooth', 1.0, 0.96, 0.3),
    'Art': ('Art', 0.0, 0.35, 0.0), 'Glow': ('Smooth', 1.0, 0.5, 0.0), 'Glass': ('Smooth', 1.0, 0.97, 0.0),
}


def rgb(h):
    h = h.lstrip('#')
    return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))


def shade(c, k):
    c = rgb(c) if isinstance(c, str) else c
    return tuple(min(1.0, max(0.0, v * k)) for v in c)


def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def move(x=0, y=0, z=0):
    return Matrix.Translation((x, y, z))


def turn(x=0, y=0, z=0):
    """Degrees round each axis."""
    return Euler((math.radians(x), math.radians(y), math.radians(z)), 'XYZ').to_matrix().to_4x4()


def scale(x, y=None, z=None):
    return Matrix.Diagonal((x, x if y is None else y, x if z is None else z, 1))


def at(pos, turned=(0, 0, 0), size=1):
    s = size if isinstance(size, (tuple, list)) else (size, size, size)
    return Matrix.Translation(pos) @ turn(*turned) @ scale(*s)


def evaluated(obj):
    """The object's mesh with its modifiers applied; the object itself goes away."""
    dg = bpy.context.evaluated_depsgraph_get()
    dg.update()
    me = bpy.data.meshes.new_from_object(obj.evaluated_get(dg), depsgraph=dg)
    old = obj.data
    bpy.data.objects.remove(obj)
    if old.users == 0:
        (bpy.data.meshes if isinstance(old, bpy.types.Mesh) else bpy.data.curves).remove(old)
    return me


def temp(me, name='temp'):
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


class Model:
    """Meshes gathered by part and material. Every shape added takes a material, a colour and a place."""

    def __init__(self, name):
        self.name = name
        self.bins = {}
        self.place = Matrix.Identity(4)
        self.part = 'Body'
        self.tint = 0.0  # vertex alpha: how much of the player's colour it takes; on Glow, what feeds it (0 a battery, 1 the mains, 0.5 the alarm)

    # ---- putting shapes in

    def add(self, bm, mat, col, m=None, smooth=40, uv=None, part=None, alpha=None, free=True):
        """Take a bmesh. smooth: edges sharper than this many degrees stay sharp."""
        m = self.place @ (m if m is not None else Matrix.Identity(4))
        col = rgb(col) if isinstance(col, str) else tuple(col)
        a = self.tint if alpha is None else alpha
        flip = m.determinant() < 0
        tile = MATERIALS[mat][1] or 1.0
        bm.normal_update()
        layer = bm.loops.layers.uv.active
        out = self.bins.setdefault((part or self.part, mat), dict(v=[], f=[], uv=[], c=[], s=[], e=set(), g=[]))
        base = len(out['v'])
        bm.verts.index_update()
        out['v'].extend(tuple(m @ v.co) for v in bm.verts)
        n3 = m.to_3x3().inverted_safe().transposed()
        limit = math.radians(smooth)
        for e in bm.edges:
            if len(e.link_faces) != 2 or e.calc_face_angle(0) > limit:
                a0, b0 = e.verts[0].index + base, e.verts[1].index + base
                out['e'].add((min(a0, b0), max(a0, b0)))
        for f in bm.faces:
            loops = list(f.loops)
            if flip:
                loops.reverse()
            n = (n3 @ f.normal)
            if flip:
                n = n  # the matrix already mirrors it
            out['f'].append([l.vert.index + base for l in loops])
            ax = max(range(3), key=lambda i: abs(n[i]))
            for l in loops:
                if uv == 'own' and layer:
                    out['uv'].append(tuple(l[layer].uv))
                else:
                    p = m @ l.vert.co
                    q = (p.y, p.z) if ax == 0 else (p.x, p.z) if ax == 1 else (p.x, p.y)
                    out['uv'].append((q[0] / tile, q[1] / tile))
                out['c'].append((col[0], col[1], col[2], a))
            out['s'].append(smooth > 0)
        if free:
            bm.free()

    def add_mesh(self, me, mat, col, m=None, smooth=40, **k):
        bm = bmesh.new()
        bm.from_mesh(me)
        bpy.data.meshes.remove(me)
        self.add(bm, mat, col, m, smooth, **k)

    def box(self, c, s, mat, col, bevel=0.0, seg=2, rot=(0, 0, 0), cuts=0, **k):
        """c: middle, s: full size."""
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1)
        bmesh.ops.scale(bm, vec=s, verts=bm.verts)
        if cuts:
            bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=cuts, use_grid_fill=True)
        if bevel > 0:
            b = min(bevel, min(s) * 0.49)
            bmesh.ops.bevel(bm, geom=bm.edges[:], offset=b, segments=seg, affect='EDGES', profile=0.5)
        self.add(bm, mat, col, at(c, rot), smooth=k.pop('smooth', 50 if bevel > 0 else 1), **k)

    def cyl(self, c, r, h, mat, col, r2=None, seg=24, rot=(0, 0, 0), bevel=0.0, **k):
        """Stands on its middle c; r2: radius at the top."""
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r if r2 is None else max(r2, 1e-4), depth=h)
        if bevel > 0:
            ring = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > 0.7]
            bmesh.ops.bevel(bm, geom=ring, offset=bevel, segments=2, affect='EDGES', profile=0.5)
        self.add(bm, mat, col, at(c, rot), **k)

    def ball(self, c, r, mat, col, seg=20, rot=(0, 0, 0), **k):
        r = r if isinstance(r, (tuple, list)) else (r, r, r)
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=max(6, seg * 2 // 3), radius=1)
        self.add(bm, mat, col, at(c, rot, r), smooth=k.pop('smooth', 80), **k)

    def lathe(self, profile, mat, col, c=(0, 0, 0), seg=32, rot=(0, 0, 0), size=1, wave=None, caps=True, **k):
        """profile: (radius, height) from the bottom up. wave(angle, t): what the radius is multiplied by."""
        bm = bmesh.new()
        rings = []
        for i, (r, z) in enumerate(profile):
            if r < 1e-4:
                rings.append([bm.verts.new((0, 0, z))])
                continue
            t = i / max(1, len(profile) - 1)
            rings.append([bm.verts.new((math.cos(a) * r * (wave(a, t) if wave else 1), math.sin(a) * r * (wave(a, t) if wave else 1), z)) for a in (j * 2 * math.pi / seg for j in range(seg))])
        for a, b in zip(rings, rings[1:]):
            for j in range(seg):
                q = [a[j % len(a)], a[(j + 1) % len(a)], b[(j + 1) % len(b)], b[j % len(b)]]
                u = []
                for v in q:
                    if v not in u:
                        u.append(v)
                if len(u) > 2:
                    bm.faces.new(u)
        for ring, up in ((rings[0], False), (rings[-1], True)):
            if caps and len(ring) > 2:
                bm.faces.new(ring if up else list(reversed(ring)))
        self.add(bm, mat, col, at(c, rot, size), smooth=k.pop('smooth', 45), **k)

    def tube(self, points, radius, mat, col, seg=10, caps=True, flat=1.0, m=None, smooth_path=0, **k):
        """A bent pipe through points. radius: one number, or one for each point. flat: squashes it sideways."""
        pts = [Vector(p) for p in points]
        rad = [radius] * len(pts) if isinstance(radius, (int, float)) else list(radius)
        if smooth_path:
            pts, rad = spline(pts, rad, smooth_path)
        bm = bmesh.new()
        rings, side = [], None
        for i, p in enumerate(pts):
            d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
            if side is None:
                side = d.cross(Vector((0, 0, 1)) if abs(d.z) < 0.9 else Vector((0, 1, 0))).normalized()
            else:
                side = (side - d * side.dot(d)).normalized()
            other = d.cross(side)
            rings.append([bm.verts.new(p + (side * math.cos(a) + other * math.sin(a) * flat) * rad[i]) for a in (j * 2 * math.pi / seg for j in range(seg))])
        for a, b in zip(rings, rings[1:]):
            for j in range(seg):
                bm.faces.new((a[j], a[(j + 1) % seg], b[(j + 1) % seg], b[j]))
        if caps:
            bm.faces.new(list(reversed(rings[0])))
            bm.faces.new(rings[-1])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        self.add(bm, mat, col, m, smooth=k.pop('smooth', 60), **k)

    def ring(self, c, r, thick, mat, col, seg=28, sides=8, rot=(0, 0, 0), arc=360, **k):
        n = max(3, int(seg * arc / 360))
        closed = arc >= 360
        bm = bmesh.new()
        rings = []
        for i in range(n + (0 if closed else 1)):
            a = math.radians(arc) * i / n
            d = Vector((math.cos(a), math.sin(a), 0))
            rings.append([bm.verts.new(d * (r + math.cos(b) * thick) + Vector((0, 0, math.sin(b) * thick))) for b in (j * 2 * math.pi / sides for j in range(sides))])
        for i in range(n):
            a, b = rings[i], rings[(i + 1) % len(rings)]
            for j in range(sides):
                bm.faces.new((a[j], b[j], b[(j + 1) % sides], a[(j + 1) % sides]))
        if not closed:
            bm.faces.new(rings[0]); bm.faces.new(list(reversed(rings[-1])))
        self.add(bm, mat, col, at(c, rot), smooth=60, **k)

    def slab(self, outline, h, mat, col, m=None, bevel=0.0, **k):
        """A flat shape, given by its corners (x, y) anticlockwise, pulled up by h."""
        bm = bmesh.new()
        f = bm.faces.new([bm.verts.new((x, y, 0)) for x, y in outline])
        up = bmesh.ops.extrude_face_region(bm, geom=[f])
        bmesh.ops.translate(bm, vec=(0, 0, h), verts=[v for v in up['geom'] if isinstance(v, bmesh.types.BMVert)])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        if bevel > 0:
            ring = [e for e in bm.edges if e.calc_face_angle(0) > 0.6]
            bmesh.ops.bevel(bm, geom=ring, offset=bevel, segments=2, affect='EDGES', profile=0.5)
        self.add(bm, mat, col, m, smooth=k.pop('smooth', 35), **k)

    def quad(self, corners, mat, col, uv=None, cuts=0, **k):
        """Four corners, anticlockwise from the front. uv: (u0, v0, u1, v1) from the first corner to the third."""
        bm = bmesh.new()
        lay = bm.loops.layers.uv.new('uv')
        f = bm.faces.new([bm.verts.new(c) for c in corners])
        if uv:
            u0, v0, u1, v1 = uv
            for l, q in zip(f.loops, ((u0, v0), (u1, v0), (u1, v1), (u0, v1))):
                l[lay].uv = q
        if cuts:
            bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=cuts, use_grid_fill=True)
        self.add(bm, mat, col, None, smooth=1, uv='own' if uv else None, **k)

    def blob(self, shapes, mat, col, voxel=0.02, smooth=6, faces=None, rough=0.0, m=None, **k):
        """Balls and limbs melted into one skin. shapes: (a, b, ra, rb) for a limb, (centre, radii[, turned]) for a ball."""
        self.add_mesh(melt(shapes, voxel, smooth, faces, rough), mat, col, m, smooth=k.pop('smooth', 80), **k) if not isinstance(smooth, bool) else None

    def text(self, words, c, size, mat, col, deep=0.01, rot=(90, 0, 0), align='CENTER', fine=2, **k):
        """Raised letters. As turned by default they are read from the front (-y)."""
        cu = bpy.data.curves.new('t', 'FONT')
        cu.body, cu.size, cu.extrude = words, size, deep
        cu.align_x, cu.align_y, cu.resolution_u = align, 'CENTER', fine
        me = evaluated(temp(cu))
        self.add_mesh(me, mat, col, at(c, rot), smooth=30, **k)

    def merge(self, other, m, **k):
        """A copy of another model."""
        flip = m.determinant() < 0
        w = self.place @ m
        for (part, mat), src in other.bins.items():
            out = self.bins.setdefault((k.get('part') or part, mat), dict(v=[], f=[], uv=[], c=[], s=[], e=set(), g=[]))
            base = len(out['v'])
            out['v'].extend(tuple(w @ Vector(v)) for v in src['v'])
            out['e'].update((a + base, b + base) for a, b in src['e'])
            i = 0
            for f in src['f']:
                n = len(f)
                order = range(n - 1, -1, -1) if flip else range(n)
                out['f'].append([f[j] + base for j in order])
                out['uv'].extend(src['uv'][i + j] for j in order)
                out['c'].extend(src['c'][i + j] for j in order)
                i += n
            out['s'].extend(src['s'])

    # ---- turning it into Blender objects

    def objects(self, parent=True):
        root = None
        if parent:
            root = bpy.data.objects.new(self.name, None)
            bpy.context.scene.collection.objects.link(root)
        made = []
        for (part, mat), b in sorted(self.bins.items()):
            ob = build(f'{part}_{mat}', b, mat)
            if root:
                ob.parent = root
            made.append(ob)
        return root, made

    def faces(self):
        return sum(len(f) - 2 for b in self.bins.values() for f in b['f'])


def build(name, b, mat):
    me = bpy.data.meshes.new(name)
    me.from_pydata(b['v'], [], b['f'])
    me.uv_layers.new(name='UVMap').data.foreach_set('uv', np.array(b['uv'], dtype=np.float32).ravel())
    ca = me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER')
    ca.data.foreach_set('color_srgb', np.array(b['c'], dtype=np.float32).ravel())
    me.polygons.foreach_set('use_smooth', b['s'])
    if b['e']:
        keys = {tuple(sorted(e.vertices)): e.index for e in me.edges}
        for e in b['e']:
            i = keys.get(e)
            if i is not None:
                me.edges[i].use_edge_sharp = True
    me.validate()
    me.materials.append(material(mat))
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    wn = ob.modifiers.new('wn', 'WEIGHTED_NORMAL')
    wn.keep_sharp = True
    return ob


def spline(pts, rad, steps):
    """Smooth the way through points (Catmull-Rom)."""
    p = [pts[0] * 2 - pts[1]] + pts + [pts[-1] * 2 - pts[-2]]
    out, r = [], []
    for i in range(1, len(p) - 2):
        for s in range(steps):
            t = s / steps
            a, b, c, d = p[i - 1], p[i], p[i + 1], p[i + 2]
            out.append(0.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
            r.append(rad[i - 1] * (1 - t) + rad[i] * t)
    out.append(pts[-1]); r.append(rad[-1])
    return out, r


def melt(shapes, voxel=0.02, smooth=6, faces=None, rough=0.0):
    """Joins balls and tapering limbs into one smooth closed mesh with Blender's voxel remesh."""
    bm = bmesh.new()
    for s in shapes:
        if len(s) == 4:
            a, b, ra, rb = Vector(s[0]), Vector(s[1]), s[2], s[3]
            d = b - a
            q = d.to_track_quat('Z', 'Y').to_matrix().to_4x4() if d.length > 1e-6 else Matrix.Identity(4)
            n = 8
            ring_prev = None
            if d.length > 1e-6:
                bmesh.ops.create_cone(bm, cap_ends=True, segments=20, radius1=ra, radius2=rb, depth=d.length, matrix=Matrix.Translation((a + b) / 2) @ q)
            for p, r in ((a, ra), (b, rb)):
                bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=14, radius=r, matrix=Matrix.Translation(p))
        else:
            c, r = s[0], s[1]
            r = r if isinstance(r, (tuple, list)) else (r, r, r)
            bmesh.ops.create_uvsphere(bm, u_segments=24, v_segments=16, radius=1, matrix=at(c, s[2] if len(s) > 2 else (0, 0, 0), r))
    me = bpy.data.meshes.new('melt')
    bm.to_mesh(me)
    bm.free()
    ob = temp(me)
    r = ob.modifiers.new('r', 'REMESH')
    r.mode, r.voxel_size, r.adaptivity = 'VOXEL', voxel, 0
    if smooth:
        sm = ob.modifiers.new('s', 'SMOOTH')
        sm.factor, sm.iterations = 0.5, int(smooth)
    if rough:
        tex = bpy.data.textures.new('n', 'CLOUDS')
        tex.noise_scale = 0.12
        d = ob.modifiers.new('d', 'DISPLACE')
        d.texture, d.strength, d.mid_level = tex, rough, 0.5
    if faces:
        count = len(evaluated_faces(ob))
        if count > faces:
            dec = ob.modifiers.new('dec', 'DECIMATE')
            dec.ratio = faces / count
    return evaluated(ob)


def evaluated_faces(ob):
    dg = bpy.context.evaluated_depsgraph_get()
    dg.update()
    return [len(p.vertices) for p in ob.evaluated_get(dg).data.polygons for _ in range(len(p.vertices) - 2)]


# ---------------------------------------------------------------- materials, as Blender shows them

def image(name, color=True):
    path = os.path.join(OUT, name + '.png')
    if not os.path.exists(path):
        return None
    im = bpy.data.images.get(name + '.png') or bpy.data.images.load(path)
    im.colorspace_settings.name = 'sRGB' if color else 'Non-Color'
    im.alpha_mode = 'CHANNEL_PACKED'  # it holds the smoothness
    return im


def material(name):
    m = bpy.data.materials.get(name)
    if m:
        return m
    tex, tile, smooth, metal = MATERIALS[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    n, l = nt.nodes, nt.links
    n.clear()
    out = n.new('ShaderNodeOutputMaterial')
    b = n.new('ShaderNodeBsdfPrincipled')
    l.new(b.outputs[0], out.inputs[0])
    b.inputs['Metallic'].default_value = metal
    b.inputs['Roughness'].default_value = (1 - smooth) ** 1.0
    col = n.new('ShaderNodeVertexColor')
    col.layer_name = 'Col'
    src = col.outputs['Color']
    im = image(tex)
    if im:
        t = n.new('ShaderNodeTexImage')
        t.image = im
        mix = n.new('ShaderNodeMix')
        mix.data_type, mix.blend_type = 'RGBA', 'MULTIPLY'
        mix.inputs['Factor'].default_value = 1
        l.new(t.outputs['Color'], mix.inputs['A']); l.new(col.outputs['Color'], mix.inputs['B'])
        # The textures are painted round mid grey, so that vertex colours come out as they were picked.
        src = mix.outputs['Result']
        if tex != 'Art':
            g = n.new('ShaderNodeMix')
            g.data_type, g.blend_type, g.clamp_result = 'RGBA', 'MULTIPLY', False
            g.inputs['Factor'].default_value = 1
            g.inputs['B'].default_value = (4.6, 4.6, 4.6, 1)
            l.new(src, g.inputs['A']); src = g.outputs['Result']
        nm = image(tex + 'Bumps', False)
        if nm:
            tn = n.new('ShaderNodeTexImage'); tn.image = nm
            nn = n.new('ShaderNodeNormalMap'); nn.inputs['Strength'].default_value = 0.8
            l.new(tn.outputs['Color'], nn.inputs['Color']); l.new(nn.outputs[0], b.inputs['Normal'])
    l.new(src, b.inputs['Base Color'])
    if name == 'Glow':
        l.new(col.outputs['Color'], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 3
    if name == 'Glass':
        b.inputs['Transmission Weight'].default_value = 1; b.inputs['Roughness'].default_value = 0.02
        b.inputs['Base Color'].default_value = (0.85, 0.95, 0.97, 1)
        for k in list(b.inputs['Base Color'].links):
            l.remove(k)
    return m


# ---------------------------------------------------------------- out to Unity

def export(name, objects):
    """One FBX that Unity reads with no turning or scaling left over."""
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    trim_numbers()
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(OUT, name + '.fbx'), use_selection=True, object_types={'EMPTY', 'MESH', 'ARMATURE'},
        apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
        use_mesh_modifiers=True, mesh_smooth_type='OFF', colors_type='SRGB', add_leaf_bones=False, bake_anim=False,
        use_armature_deform_only=True, path_mode='STRIP', embed_textures=False)


def trim_numbers():
    """FBX keeps every number as a 64-bit one. Rounding them to what matters lets the file squeeze to a third."""
    import io_scene_fbx.export_fbx_bin as fbx
    if hasattr(fbx, 'heist'):
        return
    fbx.heist = plain = fbx.elem_data_single_float64_array
    steps = {b'Vertices': 8192, b'Normals': 256, b'UV': 8192}

    def trimmed(elem, name, value):
        k = steps.get(name)
        return plain(elem, name, np.round(np.asarray(value, dtype=np.float64) * k) / k if k else value)
    fbx.elem_data_single_float64_array = trimmed


def picture(path, objects, size=(900, 700), view=(0.7, -1, 0.45), samples=24, target=None, far=None, lens=50, world=0.35):
    """A quick look at something, for whoever is modelling it."""
    sc = bpy.context.scene
    pts = [o.matrix_world @ Vector(c) for o in objects if o.type == 'MESH' for c in o.bound_box]
    lo = Vector(map(min, zip(*pts))); hi = Vector(map(max, zip(*pts)))
    mid = Vector(target) if target else (lo + hi) / 2
    far = far or (hi - lo).length * 1.25
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
    cam.data.lens = lens
    d = Vector(view).normalized()
    cam.location = mid + d * far
    cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    lights = []
    for p, e, c in (((-1, -1.2, 1.4), 1.0, (1, 0.93, 0.84)), ((1.5, 0.4, 0.8), 0.7, (0.6, 0.75, 1)), ((0.3, 1.4, 1.2), 0.8, (1, 1, 1))):
        L = bpy.data.lights.new('l', 'AREA'); L.energy = e * far * far * 22; L.size = far * 0.5; L.color = c
        o = bpy.data.objects.new('l', L); o.location = mid + Vector(p).normalized() * far
        o.rotation_euler = (mid - o.location).to_track_quat('-Z', 'Y').to_euler(); lights.append(o)
    for o in lights + [cam]:
        sc.collection.objects.link(o)
    render(path, cam, size, samples, (world * 0.5, world * 0.55, world * 0.65))
    for o in lights + [cam]:
        bpy.data.objects.remove(o)


def render(path, cam, size, samples, world=(0, 0, 0), exposure=0.0):
    sc = bpy.context.scene
    sc.camera = cam
    sc.render.engine = 'CYCLES'
    sc.cycles.samples, sc.cycles.use_denoising = samples, True
    sc.cycles.max_bounces = 5
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = size[0], size[1], 100
    sc.view_settings.view_transform, sc.view_settings.exposure = 'AgX', exposure
    if sc.world is None:
        sc.world = bpy.data.worlds.new('w')
    sc.world.use_nodes = True
    bg = sc.world.node_tree.nodes.get('Background')
    if bg:
        bg.inputs[0].default_value = (*world, 1)
    sc.render.filepath = path
    sc.render.image_settings.file_format = 'PNG'
    bpy.ops.render.render(write_still=True)
