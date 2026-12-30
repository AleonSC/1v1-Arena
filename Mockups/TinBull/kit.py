"""Shapes and materials shared by all the looks."""
import bpy, bmesh, math, random
import numpy as np
from mathutils import Vector as V, Matrix, Quaternion, Euler

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def add(name, me, mat=None, smooth=False):
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    if mat: me.materials.append(mat)
    if smooth: me.shade_smooth()
    return o

def mesh(verts, faces, mat=None, smooth=False, name='m'):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in verts], [], faces); me.update()
    return add(name, me, mat, smooth)

def bevel(o, w, seg=2, angle=.5):
    m = o.modifiers.new('b', 'BEVEL'); m.width = w; m.segments = seg; m.limit_method = 'ANGLE'; m.angle_limit = angle; return o

def box(size, loc=(0, 0, 0), mat=None, rot=(0, 0, 0), bev=0):
    x, y, z = [s / 2 for s in size]
    v = [(a, b, c) for a in (-x, x) for b in (-y, y) for c in (-z, z)]
    o = mesh(v, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], mat)
    o.location = loc; o.rotation_euler = rot
    return bevel(o, bev) if bev else o

def hull(points, mat=None, bev=0, loc=(0, 0, 0)):
    bm = bmesh.new()
    for p in points: bm.verts.new(p)
    r = bmesh.ops.convex_hull(bm, input=bm.verts)
    bmesh.ops.delete(bm, geom=list({g for g in r['geom_interior'] + r['geom_unused'] if isinstance(g, bmesh.types.BMVert)}), context='VERTS')
    bmesh.ops.dissolve_limit(bm, angle_limit=.02, verts=bm.verts, edges=bm.edges)
    me = bpy.data.meshes.new('hull'); bm.to_mesh(me); bm.free()
    o = add('hull', me, mat); o.location = loc
    return bevel(o, bev) if bev else o

def lathe(profile, mat=None, seg=48, smooth=True, loc=(0, 0, 0), rot=(0, 0, 0), sharp=.6):
    v, f, n = [], [], len(profile)
    for i in range(seg):
        a = 2 * math.pi * i / seg
        v += [(r * math.cos(a), r * math.sin(a), z) for r, z in profile]
    for i in range(seg):
        j = (i + 1) % seg
        f += [(i * n + k, j * n + k, j * n + k + 1, i * n + k + 1) for k in range(n - 1)]
    o = mesh(v, f, mat); o.location = loc; o.rotation_euler = rot
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if smooth:
        for e in bm.edges: e.smooth = not (e.is_manifold and e.calc_face_angle(0) > sharp)
        for g in bm.faces: g.smooth = True
    bm.to_mesh(o.data); bm.free(); return o

def aim(a, b):
    d = V(b) - V(a); return V((0, 0, 1)).rotation_difference(d).to_matrix().to_4x4(), d.length

def tube(a, b, r, mat=None, r2=None, seg=16, cap=True):
    m, l = aim(a, b); r2 = r if r2 is None else r2
    o = lathe(([(0, 0)] if cap else []) + [(r, 0), (r2, l)] + ([(0, l)] if cap else []), mat, seg)
    o.matrix_world = Matrix.Translation(a) @ m; return o

def ball(loc, r, mat=None, scale=(1, 1, 1), sub=4):
    me = bpy.data.meshes.new('ball'); bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=r); bm.to_mesh(me); bm.free()
    o = add('ball', me, mat, True); o.location = loc; o.scale = scale; return o

def torus(R, r, mat=None, loc=(0, 0, 0), rot=(0, 0, 0), seg=64, n=12):
    p = [(R + r * math.cos(2 * math.pi * k / n), r * math.sin(2 * math.pi * k / n)) for k in range(n + 1)]
    return lathe(p, mat, seg, loc=loc, rot=rot, sharp=9)

def wire(points, r, mat=None, smooth=True, cyclic=False):
    c = bpy.data.curves.new('wire', 'CURVE'); c.dimensions = '3D'; c.bevel_depth = r; c.bevel_resolution = 3; c.resolution_u = 8
    s = c.splines.new('BEZIER' if smooth else 'POLY')
    if smooth:
        s.bezier_points.add(len(points) - 1)
        for b, p in zip(s.bezier_points, points): b.co = p; b.handle_left_type = b.handle_right_type = 'AUTO'
    else:
        s.points.add(len(points) - 1)
        for b, p in zip(s.points, points): b.co = (*p, 1)
    s.use_cyclic_u = cyclic; c.use_fill_caps = True
    o = bpy.data.objects.new('wire', c); bpy.context.scene.collection.objects.link(o)
    if mat: c.materials.append(mat)
    return o

def flat(points, depth, mat=None, loc=(0, 0, 0), rot=(0, 0, 0), bev=0):
    """A shape cut out of a sheet: points in x and z, thickness along y."""
    n = len(points); v = [(x, -depth / 2, z) for x, z in points] + [(x, depth / 2, z) for x, z in points]
    o = mesh(v, [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))] + [(i, i + n, (i + 1) % n + n, (i + 1) % n) for i in range(n)], mat)
    o.location = loc; o.rotation_euler = rot; bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free()
    return bevel(o, bev) if bev else o

class group:
    """with group() as g: ...   everything made inside hangs on g.at"""
    def __enter__(self):
        self.old = set(bpy.data.objects); return self
    def __exit__(self, *a):
        self.at = bpy.data.objects.new('at', None); bpy.context.scene.collection.objects.link(self.at)
        self.all = [o for o in bpy.data.objects if o not in self.old and o is not self.at]
        for o in self.all:
            if o.parent is None: o.parent = self.at
    def put(self, loc=(0, 0, 0), rot=(0, 0, 0), scale=1):
        self.at.location = loc; self.at.rotation_euler = rot; self.at.scale = (scale,) * 3; return self
    def tag(self, i):
        for o in self.all: o.pass_index = i
        return self

# ------------------------------------------------------------------ materials
class Mat:
    def __init__(s, name):
        s.m = bpy.data.materials.new(name); s.m.use_nodes = True; s.t = s.m.node_tree; s.p = next(n for n in s.t.nodes if n.type == 'BSDF_PRINCIPLED')
        s.out = next(n for n in s.t.nodes if n.type == 'OUTPUT_MATERIAL')
    def n(s, kind, inputs=None, **k):
        n = s.t.nodes.new('ShaderNode' + kind)
        for a, b in k.items(): setattr(n, a, b)
        for a, b in (inputs or {}).items(): s.set(n.inputs[a], b)
        return n
    def set(s, sock, v):
        if hasattr(v, 'is_output'): s.t.links.new(v, sock)
        elif hasattr(v, 'outputs'): s.t.links.new(v.outputs[0], sock)
        else: sock.default_value = (*v, 1) if isinstance(v, tuple) and len(v) == 3 and sock.type == 'RGBA' else v
    def co(s, kind='Object'): return s.n('TexCoord').outputs[kind]
    def noise(s, scale, detail=6, rough=.55, vec=None, dist=0):
        return s.n('TexNoise', {'Vector': vec or s.co(), 'Scale': scale, 'Detail': detail, 'Roughness': rough, 'Distortion': dist}).outputs['Fac']
    def ramp(s, fac, stops):
        n = s.n('ValToRGB', {'Fac': fac}); e = n.color_ramp.elements
        while len(e) < len(stops): e.new(.5)
        for a, (p, c) in zip(e, stops): a.position = p; a.color = (*c, 1) if len(c) == 3 else c
        return n.outputs['Color']
    def mix(s, a, b, f, mode='MIX'):
        n = s.n('Mix', data_type='RGBA', blend_type=mode); s.set(n.inputs['Factor'], f); s.set(n.inputs[6], a); s.set(n.inputs[7], b); return n.outputs[2]
    def math(s, op, a, b=0):
        n = s.n('Math', operation=op); s.set(n.inputs[0], a); s.set(n.inputs[1], b); return n.outputs[0]
    def bump(s, h, strength=.5, dist=.02, prev=None):
        n = s.n('Bump', {'Height': h, 'Strength': strength, 'Distance': dist})
        if prev: s.set(n.inputs['Normal'], prev)
        return n.outputs[0]
    def pbr(s, base, rough=.6, metal=0, normal=None, **k):
        s.set(s.p.inputs['Base Color'], base); s.set(s.p.inputs['Roughness'], rough); s.set(s.p.inputs['Metallic'], metal)
        if normal: s.set(s.p.inputs['Normal'], normal)
        for a, b in k.items(): s.set(s.p.inputs[a.replace('_', ' ')], b)
        return s.m

def plain(name, base, rough=.6, metal=0, wear=.12, bump=.15, scale=6, **k):
    """A colour with a little life in it."""
    m = Mat(name); f = m.noise(scale); dark = tuple(c * (1 - wear * 2) for c in base); light = tuple(min(1, c * (1 + wear)) for c in base)
    return m.pbr(m.ramp(f, [(.3, dark), (.7, light)]), rough, metal, m.bump(m.noise(scale * 9), bump, .01) if bump else None, **k)

def glow(name, color, power):
    m = Mat(name); e = m.n('Emission', {'Color': color, 'Strength': power}); m.set(m.out.inputs['Surface'], e); return m.m

def hexc(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]; return tuple(((x + .055) / 1.055) ** 2.4 if x > .04045 else x / 12.92 for x in c)

# ------------------------------------------------------------------ ground
def lattice(p, seed):
    """Smooth random numbers, one for each point of p (n, 2)."""
    i = np.floor(p).astype(np.int64); f = p - i; f = f * f * (3 - 2 * f)
    def h(a, b):
        n = (a * 374761393 + b * 668265263 + seed * 974711) & 0xffffffff; n = ((n ^ (n >> 13)) * 1274126177) & 0xffffffff; return ((n ^ (n >> 16)) & 0xffff) / 65535.0
    x, y = i[:, 0], i[:, 1]; u, v = f[:, 0], f[:, 1]
    return (h(x, y) * (1 - u) + h(x + 1, y) * u) * (1 - v) + (h(x, y + 1) * (1 - u) + h(x + 1, y + 1) * u) * v - .5

def fbm(p, seed, octaves=5, gain=.5):
    s, a = 0, 1.0
    for k in range(octaves): s = s + a * lattice(p * 2 ** k + 17.3 * k, seed + k); a *= gain
    return s

class Ground:
    def __init__(s, craters, rough=.5, seed=3, small=260, spread=90, hills=(), keep=(), detail=1.0, center=(0, 0)):
        rnd = random.Random(seed); s.c = list(craters); s.rough = rough; s.seed = seed; s.hills = hills; s.detail = detail; s.center = center; s.prints = []; s.flats = []
        for _ in range(small):
            r = .25 * (1 - rnd.random()) ** -.75; d = spread * math.sqrt(rnd.random()); a = rnd.random() * 6.283
            x, y = center[0] + d * math.cos(a), center[1] + d * math.sin(a); r = min(r, 5)
            if all(math.hypot(x - kx, y - ky) > kr + r for kx, ky, kr in keep): s.c.append((x, y, r))
    def z(s, p):
        p = np.asarray(p, float).reshape(-1, 2); h = s.rough * (3 * fbm(p / 26, s.seed, 3) + .22 * fbm(p / 3.1, s.seed + 9, 4)) + .05 * s.detail * fbm(p / .45, s.seed + 20, 5, .62)
        for x, y, r in s.c:
            d = np.hypot(p[:, 0] - x, p[:, 1] - y) / r; m = d < 2.6; q = d[m]
            if not m.any(): continue
            q = q + .07 * fbm(p[m] / (r * .5) + x, 77, 3)
            h[m] += r * np.where(q < 1, .34 * (q * q - 1) + .085, .085 * np.exp(-(q - 1) * 2.6)) * np.clip((2.6 - q) * 2, 0, 1)
        for x, y, rx, ry, k in s.hills:
            g = np.exp(-(((p[:, 0] - x) / rx) ** 2 + ((p[:, 1] - y) / ry) ** 2)); h += k * g * (1 + .5 * fbm(p / 22, s.seed + 40, 5))
        for x, y, r, lvl in s.flats:
            k = np.clip((np.hypot(p[:, 0] - x, p[:, 1] - y) / r - .7) / .6, 0, 1); k = k * k * (3 - 2 * k); h = h * k + (lvl + .05 * s.detail * fbm(p / .45, s.seed + 20, 5, .62)) * (1 - k)
        for x, y, a in s.prints:
            q = p - (x, y); m = np.abs(q).max(1) < .4; u = q[m] @ (math.cos(a), math.sin(a)); v = q[m] @ (-math.sin(a), math.cos(a)); e = (u / .075) ** 4 + (v / .17) ** 4
            h[m] += np.where(e < 1, -.045 + .008 * np.sign(np.sin(v * 130)), .02 * np.exp(-(e - 1) * .5))
        return h
    def walk(s, x0, y0, x1, y1, step=.62, wob=.03):
        d = math.hypot(x1 - x0, y1 - y0); a = math.atan2(y1 - y0, x1 - x0) - math.pi / 2; r = random.Random(int(d * 99))
        for k in range(int(d / step)):
            t = (k + .5) * step / d; o = .13 * (-1) ** k; s.prints.append((x0 + (x1 - x0) * t + math.cos(a) * o + r.uniform(-wob, wob), y0 + (y1 - y0) * t + math.sin(a) * o + r.uniform(-wob, wob), a + r.uniform(-.1, .1) - .08 * (-1) ** k))
    def flat(s, x, y, r): s.flats.append((x, y, r, s.at(x, y)))
    def at(s, x, y): return float(s.z([(x, y)])[0])
    def build(s, mat, n=700, far=600, near=.02, center=None):
        """Fine in the middle, coarse far away."""
        c = center or s.center; t = np.linspace(-1, 1, n); k = math.log(far / near / n * 2 + 1); w = np.sign(t) * (np.exp(np.abs(t) * k) - 1) / (math.exp(k) - 1) * far
        w = .28 * t * 60 * (1 - np.abs(t)) + w; X, Y = np.meshgrid(w + c[0], w + c[1]); p = np.stack([X.ravel(), Y.ravel()], 1); z = s.z(p)
        me = bpy.data.meshes.new('ground'); me.vertices.add(n * n); me.vertices.foreach_set('co', np.column_stack([p, z]).astype('f').ravel())
        i = np.arange(n * n).reshape(n, n); q = np.stack([i[:-1, :-1], i[:-1, 1:], i[1:, 1:], i[1:, :-1]], -1).reshape(-1, 4); m = len(q)
        me.loops.add(m * 4); me.loops.foreach_set('vertex_index', q.ravel().astype('i')); me.polygons.add(m); me.polygons.foreach_set('loop_start', (np.arange(m) * 4).astype('i')); me.update(calc_edges=True)
        o = add('ground', me, mat, True); o.pass_index = 1; return o

def rock(loc, r, mat, seed=0, flatten=.7, sub=4, sharp=.35):
    me = bpy.data.meshes.new('rock'); bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1); rnd = np.random.RandomState(seed)
    cuts = [(V(rnd.normal(size=3)).normalized(), rnd.uniform(.55, .9)) for _ in range(12)]; v = np.array([x.co[:] for x in bm.verts])
    for n, d in cuts:
        over = np.maximum(0, v @ np.array(n) - d); v -= np.outer(over, np.array(n))
    v *= (1 + .16 * fbm(v[:, :2] * 2 + v[:, 2:] * 1.7, seed, 4))[:, None]
    for x, c in zip(bm.verts, v): x.co = c
    bm.to_mesh(me); bm.free(); o = add('rock', me, mat, True); o.location = loc; o.scale = (r, r * rnd.uniform(.75, 1.1), r * flatten); o.rotation_euler = (rnd.uniform(-.2, .2), rnd.uniform(-.2, .2), rnd.uniform(0, 6)); o.pass_index = 2; return o

def rocks(g, mat, n, spread, seed, keep=(), size=.12, center=(0, 0), top=1.6):
    rnd = random.Random(seed)
    for k in range(n):
        d = spread * math.sqrt(rnd.random()); a = rnd.random() * 6.283; x, y = center[0] + d * math.cos(a), center[1] + d * math.sin(a); r = min(top, size * (1 - rnd.random()) ** -.6)
        if any(math.hypot(x - kx, y - ky) < kr + r for kx, ky, kr in keep): continue
        rock((x, y, g.at(x, y) + r * .12), r, mat, seed * 100 + k, sub=3 if r < .3 else 4)

# ------------------------------------------------------------------ limbs
def blend(parts, mat, voxel=.018, smooth=6, folds=0.0, fold_scale=7):
    """Balls and tapering limbs melted into one skin. parts: (a, b, ra, rb)."""
    bm = bmesh.new()
    for a, b, ra, rb in parts:
        a, b = V(a), V(b); m, l = aim(a, b) if (b - a).length > 1e-4 else (Matrix.Identity(4), 0)
        for p, r in ((a, ra), (b, rb)): bmesh.ops.create_icosphere(bm, subdivisions=3, radius=r, matrix=Matrix.Translation(p))
        if l: bmesh.ops.create_cone(bm, cap_ends=True, segments=24, radius1=ra, radius2=rb, depth=l, matrix=Matrix.Translation((a + b) / 2) @ m)
    me = bpy.data.meshes.new('skin'); bm.to_mesh(me); bm.free(); o = add('skin', me, mat, True)
    r = o.modifiers.new('r', 'REMESH'); r.mode = 'VOXEL'; r.voxel_size = voxel; r.use_smooth_shade = True
    s = o.modifiers.new('s', 'SMOOTH'); s.iterations = smooth; s.factor = .5
    if folds:
        t = bpy.data.textures.new('folds', 'CLOUDS'); t.noise_scale = 1 / fold_scale; t.noise_depth = 2; t.noise_basis = 'VORONOI_F2_F1'
        d = o.modifiers.new('d', 'DISPLACE'); d.texture = t; d.strength = folds; d.mid_level = .3; d.texture_coords = 'LOCAL'
    return o

def band(a, b, t, r, w, mat):
    """A ring round a limb from a to b."""
    a, b = V(a), V(b); m, l = aim(a, b); p = a.lerp(b, t); o = lathe([(r * .9, -w / 2), (r, -w / 2), (r, w / 2), (r * .9, w / 2)], mat, 32); o.matrix_world = Matrix.Translation(p) @ m; return o
