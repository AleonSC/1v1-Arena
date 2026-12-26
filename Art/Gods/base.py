"""Small Gods' workbench: a few shapes with few corners, in Unity's metres (x right, y up, z ahead), and the way out to Unity.

Faces go round clockwise, as seen from the front. Every face has its own corners, so that each can have a colour and a
normal of its own; smoothing puts together what lies in the same place.
"""
import math, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.dont_write_bytecode = True
sys.path[:0] = [HERE]
import numpy as np
import bpy  # mathutils comes with it
from textures import OUT, THINGS, SKIN, place

WORK = os.environ.get('GODS_WORK', os.path.join(HERE, 'work'))
STORE = os.environ.get('MODEL_STORAGE', os.path.join(HERE, '..', '..', '..', 'model-storage'))
os.makedirs(WORK, exist_ok=True)
V = lambda *v: np.array(v if len(v) > 1 else v[0], float)
FULL = (0, 0, 1, 1)


def turn(axis, deg):
    a = V(axis) / np.linalg.norm(axis); t = math.radians(deg); c, s = math.cos(t), math.sin(t); x, y, z = a
    # Unity turns the other way round than the books: left-handed axes
    return np.array([[c + x * x * (1 - c), x * y * (1 - c) - z * s, x * z * (1 - c) + y * s], [y * x * (1 - c) + z * s, c + y * y * (1 - c), y * z * (1 - c) - x * s], [z * x * (1 - c) - y * s, z * y * (1 - c) + x * s, c + z * z * (1 - c)]])


class Mesh:
    """One object with one material. col: 0 to 1, red, green, blue and a fourth number of the game's choice."""
    def __init__(s, name): s.name = name; s.p, s.uv, s.c, s.soft = [], [], [], []; s.at, s.rot, s.size = V(0, 0, 0), np.eye(3), V(1, 1, 1)

    def on(s, at=(0, 0, 0), rot=None, size=(1, 1, 1)):
        """Everything from here on goes there."""
        s.at, s.rot, s.size = V(at), np.eye(3) if rot is None else rot, V(size) if np.ndim(size) else V(size, size, size)
        return s

    def face(s, pts, uvs, col=(1, 1, 1, 1), soft=0):
        pts = [s.rot @ (V(p) * s.size) + s.at for p in pts]
        cols = col if np.ndim(col[0]) else [col] * len(pts)
        cols = [tuple(c) + (1,) if len(c) == 3 else tuple(c) for c in cols]
        if np.prod(s.size) < 0: pts, uvs, cols = pts[::-1], list(uvs)[::-1], cols[::-1]
        for k in range(1, len(pts) - 1):
            for i in (0, k, k + 1): s.p.append(pts[i]); s.uv.append(uvs[i]); s.c.append(cols[i])
            s.soft.append(soft)

    def quad(s, a, b, c, d, uv=FULL, nu=1, nv=1, col=(1, 1, 1, 1), soft=0):
        """a: bottom left, b: top left, c: top right, d: bottom right. Cut into nu by nv, for the light and against the wobble."""
        a, b, c, d = V(a), V(b), V(c), V(d); u0, v0, u1, v1 = uv
        P = lambda u, v: (a * (1 - u) + d * u) * (1 - v) + (b * (1 - u) + c * u) * v
        T = lambda u, v: (u0 + (u1 - u0) * u, v0 + (v1 - v0) * v)
        for i in range(nu):
            for j in range(nv):
                q = [(i / nu, j / nv), (i / nu, (j + 1) / nv), ((i + 1) / nu, (j + 1) / nv), ((i + 1) / nu, j / nv)]
                if (i + j) % 2: q = q[1:] + q[:1]
                s.face([P(*k) for k in q], [T(*k) for k in q], col, soft)

    def box(s, c, size, uv=FULL, col=(1, 1, 1, 1), n=(1, 1, 1), skip='', top=None):
        """skip: which sides to leave out, of l r d u b f. top: another picture for the upper side."""
        x, y, z = c; a, b, d = V(size) / 2; nx, ny, nz = n
        x0, x1, y0, y1, z0, z1 = x - a, x + a, y - b, y + b, z - d, z + d
        if 'b' not in skip: s.quad((x0, y0, z0), (x0, y1, z0), (x1, y1, z0), (x1, y0, z0), uv, nx, ny, col)
        if 'f' not in skip: s.quad((x1, y0, z1), (x1, y1, z1), (x0, y1, z1), (x0, y0, z1), uv, nx, ny, col)
        if 'l' not in skip: s.quad((x0, y0, z1), (x0, y1, z1), (x0, y1, z0), (x0, y0, z0), uv, nz, ny, col)
        if 'r' not in skip: s.quad((x1, y0, z0), (x1, y1, z0), (x1, y1, z1), (x1, y0, z1), uv, nz, ny, col)
        if 'u' not in skip: s.quad((x0, y1, z0), (x0, y1, z1), (x1, y1, z1), (x1, y1, z0), top or uv, nx, nz, col)
        if 'd' not in skip: s.quad((x0, y0, z1), (x0, y0, z0), (x1, y0, z0), (x1, y0, z1), uv, nx, nz, col)

    def rings(s, rings, uv=FULL, col=(1, 1, 1, 1), soft=1, close=True, cols=None, us=None):
        """Skin over rings of as many corners each, from the bottom up. Each ring goes round clockwise as seen from above. us: where on the picture each corner is."""
        n, m = len(rings), len(rings[0]); u0, v0, u1, v1 = uv; g = [s_ for s_ in np.linspace(0, 1, n)]
        L = [0.0]
        for i in range(1, n): L.append(L[-1] + np.mean([np.linalg.norm(V(rings[i][k]) - V(rings[i - 1][k])) for k in range(m)]))
        g = [l / L[-1] for l in L] if L[-1] else g
        k1 = m if close else m - 1
        for i in range(n - 1):
            for k in range(k1):
                j = (k + 1) % m; ua, ub = (us[k], us[k + 1]) if us else (k / k1, (k + 1) / k1)
                U = lambda u, v: (u0 + (u1 - u0) * u, v0 + (v1 - v0) * v)
                pts = [rings[i][j], rings[i + 1][j], rings[i + 1][k], rings[i][k]]; uvs = [U(ub, g[i]), U(ub, g[i + 1]), U(ua, g[i + 1]), U(ua, g[i])]
                c = [cols[i][j], cols[i + 1][j], cols[i + 1][k], cols[i][k]] if cols else [col] * 4
                keep = [q for q in range(4) if not any(np.allclose(pts[q], pts[r]) for r in range(q))]
                if len(keep) > 2: s.face([pts[q] for q in keep], [uvs[q] for q in keep], [c[q] for q in keep], soft)

    def lathe(s, profile, seg=8, uv=FULL, col=(1, 1, 1, 1), soft=1, c=(0, 0, 0), start=0.0, times=1):
        """(how far out, how high) from the bottom up, turned round y."""
        R = [[(c[0] + r * math.sin(start + k * 2 * math.pi / seg), c[1] + h, c[2] + r * math.cos(start + k * 2 * math.pi / seg)) for k in range(seg)] for r, h in profile]
        s.rings(R, uv, col, soft, us=[(k * times / seg) % 1.0001 if times > 1 else k / seg for k in range(seg + 1)] if times == 1 else [abs((k * times / seg) % 2 - 1) for k in range(seg + 1)])

    def tube(s, a, b, ra, rb=None, seg=6, uv=FULL, col=(1, 1, 1, 1), soft=1, caps=True):
        a, b = V(a), V(b); rb = ra if rb is None else rb; w = (b - a) / np.linalg.norm(b - a); x = np.cross(w, (0, 0, 1) if abs(w[2]) < 0.9 else (1, 0, 0)); x /= np.linalg.norm(x); y = np.cross(x, w)
        R = lambda c, r: [c + (x * math.cos(k * 2 * math.pi / seg) + y * math.sin(k * 2 * math.pi / seg)) * r for k in range(seg)]
        q = [R(a, ra), R(b, rb)]
        if np.dot(np.cross(V(q[1][0]) - q[0][0], V(q[1][1]) - q[0][0]), V(q[0][0]) - a) > 0: q = [r[::-1] for r in q]
        s.rings(q, uv, col, soft)
        if caps:
            u0, v0, u1, v1 = uv; m = [((u0 + u1) / 2, (v0 + v1) / 2)] * seg
            if ra > 1e-4: s.face(q[0][::-1], m, col)
            if rb > 1e-4: s.face(q[1], m, col)

    def add(s, o):
        """Another one's faces, moved to where this one is now."""
        t = len(o.p) // 3
        for i in range(t): s.face(o.p[i * 3:i * 3 + 3], o.uv[i * 3:i * 3 + 3], o.c[i * 3:i * 3 + 3], o.soft[i])
        return s

    # ------------------------------------------------------------ what it all comes to

    def arrays(s):
        p = np.array(s.p).reshape(-1, 3, 3); return p

    def normals(s):
        """One for every corner. Soft faces of the same number share them."""
        p = s.arrays(); f = np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]); n = np.repeat(f[:, None], 3, 1); together = {}
        for t, k in enumerate(s.soft):
            if k:
                for i in range(3): together.setdefault((k,) + tuple(np.round(p[t, i], 4)), []).append(t)
        for t, k in enumerate(s.soft):
            if k:
                for i in range(3): n[t, i] = f[together[(k,) + tuple(np.round(p[t, i], 4))]].sum(0)
        return (n / np.maximum(np.linalg.norm(n, axis=-1, keepdims=True), 1e-12)).reshape(-1, 3)


def store(name, limit=None):
    """A model from the library next door as triangles in Unity's axes, with as many corners left as `limit` says: [(points, part, colour)]."""
    from PIL import Image
    sheet = np.asarray(Image.open(os.path.join(STORE, 'packs', 'palette.png')).convert('RGB'), float) / 255
    before = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=os.path.join(STORE, 'packs', name + '.glb')); bpy.context.view_layer.update()
    out = []
    for o in [o for o in bpy.data.objects if o not in before]:
        if o.type != 'MESH': continue
        if limit:
            m = o.modifiers.new('few', 'DECIMATE'); m.ratio = limit
        me = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); me.calc_loop_triangles(); M = np.array(o.matrix_world); uv = me.uv_layers.active.data
        co = np.array([v.co for v in me.vertices]) @ M[:3, :3].T + M[:3, 3]
        for t in me.loop_triangles:
            q = np.mean([uv[l].uv for l in t.loops], 0); c = sheet[int(np.clip((1 - q[1]) * len(sheet), 0, len(sheet) - 1)), int(np.clip(q[0] * sheet.shape[1], 0, sheet.shape[1] - 1))]
            out.append((np.stack([-co[t.vertices, 0], co[t.vertices, 2], -co[t.vertices, 1]], 1)[::-1], o.name, c))
    for o in [o for o in bpy.data.objects if o not in before]: bpy.data.objects.remove(o)
    return out


def export(name, meshes, parents=None):
    """One FBX that Unity reads with no turning or scaling left over."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for m in meshes:
        p = m.arrays().reshape(-1, 3); n = m.normals(); key = {}; idx = np.empty(len(p), int); co = []
        for i in range(len(p)):
            k = tuple(np.round(p[i], 5)); idx[i] = key.setdefault(k, len(co))
            if idx[i] == len(co): co.append((-p[i][0], -p[i][2], p[i][1]))
        me = bpy.data.meshes.new(m.name); tris = idx.reshape(-1, 3); ok = [t for t in range(len(tris)) if len(set(tris[t])) == 3]; me.from_pydata([[round(float(x), 5) for x in c] for c in co], [], [[int(x) for x in tris[t][::-1]] for t in ok])  # one axis is turned over, so the other way round
        corner = np.array([[t * 3 + 2, t * 3 + 1, t * 3] for t in ok]).reshape(-1)
        uv = me.uv_layers.new(name='uv'); uv.data.foreach_set('uv', np.array(m.uv, np.float32)[corner].reshape(-1))
        c = me.color_attributes.new('c', 'BYTE_COLOR', 'CORNER'); c.data.foreach_set('color_srgb', np.clip(np.array(m.c, np.float32)[corner], 0, 1).reshape(-1))
        nn = n[corner]; me.normals_split_custom_set([(-x[0], -x[2], x[1]) for x in nn])
        o = bpy.data.objects.new(m.name, me); bpy.context.collection.objects.link(o)
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + '.fbx'), use_selection=True, object_types={'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                             use_mesh_modifiers=False, mesh_smooth_type='OFF', colors_type='SRGB', add_leaf_bones=False, bake_anim=False, path_mode='STRIP', embed_textures=False)
    print(name, len(meshes), 'parts', sum(len(m.soft) for m in meshes), 'triangles', os.path.getsize(os.path.join(OUT, name + '.fbx')) // 1024, 'KB')
