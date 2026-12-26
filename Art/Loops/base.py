"""Again's workbench: shapes in Unity's metres (x right, y up, z ahead) with a line of ink along every edge, and the way out to Unity.

Faces go round clockwise, as seen from the front. A colour's fourth number says what it is: 1 lies flat, 0.5 is round (its rim
gets a line of its own, see Loops.cginc), 0 shines by itself.
"""
import math, os, struct, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.dont_write_bytecode = True
sys.path[:0] = [HERE]
sys.path.append(os.path.join(HERE, '..', 'Heist'))
import numpy as np
import bpy  # mathutils comes with it
from plan import *

WORK = os.environ.get('LOOPS_WORK', os.path.join(HERE, 'work'))
OUT = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Loops')
os.makedirs(WORK, exist_ok=True); os.makedirs(OUT, exist_ok=True)
V = lambda *v: np.array(v if len(v) > 1 else v[0], float)
FLAT, ROUND, SHINES = 1.0, 0.5, 0.0


def rgb(h, k=1.0, a=None):
    if not isinstance(h, str): return tuple(h) if a is None else (*h[:3], a)
    c = [int(h[i:i + 2], 16) / 255 * k for i in (1, 3, 5)]
    return (*[min(1, x) for x in c], FLAT if a is None else a)


def mix(a, b, t): a, b = rgb(a), rgb(b); return tuple(x + (y - x) * t for x, y in zip(a, b))


def turn(axis, deg):
    """Unity's way round: left-handed."""
    a = V(axis) / np.linalg.norm(axis); t = math.radians(deg); c, s = math.cos(t), math.sin(t); x, y, z = a
    return np.array([[c + x * x * (1 - c), x * y * (1 - c) - z * s, x * z * (1 - c) + y * s], [y * x * (1 - c) + z * s, c + y * y * (1 - c), y * z * (1 - c) - x * s], [z * x * (1 - c) - y * s, z * y * (1 - c) + x * s, c + z * z * (1 - c)]])


def facing(out, up=(0, 1, 0)):
    """x to the right, y up, z out of a wall, as seen by whoever looks at it."""
    o = V(out) / np.linalg.norm(out); u = V(up) - o * (V(up) @ o); u /= np.linalg.norm(u)
    return np.stack([np.cross(o, u) * 1.0, u, o], 1)


WHITE_AT = (0.985, 0.015)  # where Signs.png is plain white


class Shape:
    """One object: faces, each with corners of its own, and lines."""
    def __init__(s, name):
        s.name = name; s.p, s.n, s.uv, s.c = [], [], [], []; s.ink = []; s.on()

    def on(s, at=(0, 0, 0), rot=None, size=1.0):
        """Everything from here on goes there."""
        s.at, s.rot, s.size = V(at), np.eye(3) if rot is None else rot, size
        s.flip = np.linalg.det(s.rot) < 0  # a wall's own terms are the other way round
        return s

    def wall(s, at, out, up=(0, 1, 0)): return s.on(at, facing(out, up))

    def go(s, p): return s.rot @ (V(p) * s.size) + s.at

    def face(s, pts, col, uv=None, normals=None, seen=False):
        """seen: the corners are the right way round already, whatever the terms."""
        if s.flip and not seen: pts = pts[::-1]; uv = uv and uv[::-1]; normals = None if normals is None else normals[::-1]; col = col[::-1] if isinstance(col, list) else col
        q = [s.go(p) for p in pts]
        n = np.cross(q[1] - q[0], q[2] - q[0]); l = np.linalg.norm(n)
        if l < 1e-10 and len(q) > 3: n = np.cross(q[2] - q[0], q[3] - q[0]); l = np.linalg.norm(n)
        if l < 1e-10: return
        n /= l; ns = [n] * len(q) if normals is None else [s.rot @ V(m) / np.linalg.norm(m) for m in normals]
        uv = uv or [WHITE_AT] * len(q); cols = [rgb(c) for c in col] if isinstance(col, list) else [rgb(col)] * len(q)
        for i in range(1, len(q) - 1):
            for k in (0, i, i + 1): s.p.append(q[k]); s.n.append(ns[k]); s.uv.append(uv[k]); s.c.append(cols[k])

    def line(s, a, b, w=1.0, col=None):
        """w: how thick, 1 as usual."""
        a, b = s.go(a), s.go(b); d = np.linalg.norm(b - a)
        if d < 1e-4: return
        k = max(1, int(math.ceil(d / 1.6)))
        for i in range(k): s.ink.append((a + (b - a) * i / k, a + (b - a) * (i + 1) / k, w, col or '#14121f'))

    def loop(s, pts, w=1.0, col=None):
        for i in range(len(pts)): s.line(pts[i], pts[(i + 1) % len(pts)], w, col)

    def box(s, c, size, col, w=0.7, rot=None, skip='', bevel=0.0, tops=None):
        """w: how thick its lines are, 0 for none. skip: faces nobody sees, out of xXyYzZ (capital: the far side)."""
        c, h = V(c), V(size) / 2; r = np.eye(3) if rot is None else rot
        q = lambda x, y, z: c + r @ (h * (x, y, z))
        if bevel:
            # A chamfer all round what looks along z
            k = bevel; poly = [(-1 + k / h[0], -1), (1 - k / h[0], -1), (1, -1 + k / h[1]), (1, 1 - k / h[1]), (1 - k / h[0], 1), (-1 + k / h[0], 1), (-1, 1 - k / h[1]), (-1, -1 + k / h[1])]
            return s.prism([(x * h[0], y * h[1]) for x, y in poly], -h[2], h[2], col, w, c, r)
        faces = {'x': [(-1, -1, 1), (-1, 1, 1), (-1, 1, -1), (-1, -1, -1)], 'X': [(1, -1, -1), (1, 1, -1), (1, 1, 1), (1, -1, 1)], 'y': [(-1, -1, 1), (-1, -1, -1), (1, -1, -1), (1, -1, 1)], 'Y': [(-1, 1, -1), (-1, 1, 1), (1, 1, 1), (1, 1, -1)], 'z': [(-1, -1, -1), (-1, 1, -1), (1, 1, -1), (1, -1, -1)], 'Z': [(1, -1, 1), (1, 1, 1), (-1, 1, 1), (-1, -1, 1)]}
        for k, f in faces.items():
            if k not in skip: s.face([q(*p) for p in f], (tops if tops and k == 'Y' else col))
        if w:
            for i in range(3):
                for a in (-1, 1):
                    for b in (-1, 1):
                        o = [a, b]; e0, e1 = list(o), list(o); e0.insert(i, -1); e1.insert(i, 1)
                        sides = {('xyz'[j] if v < 0 else 'XYZ'[j]) for j, v in enumerate(e0) if j != i}
                        if not sides <= set(skip): s.line(q(*e0), q(*e1), w)

    def prism(s, poly, z0, z1, col, w=0.7, c=(0, 0, 0), r=None, caps=(True, True), round_=False, edges=None):
        """poly: corners in x and y, clockwise or not, pulled along z. round_: smooth all round."""
        poly = [V(p) for p in poly]; n = len(poly); c = V(c); r = np.eye(3) if r is None else r
        if sum(poly[i][0] * poly[(i + 1) % n][1] - poly[(i + 1) % n][0] * poly[i][1] for i in range(n)) > 0: poly = poly[::-1]  # clockwise, seen from -z
        q = lambda p, z: c + r @ V(p[0], p[1], z)
        mid = sum(poly) / n
        for i in range(n):
            a, b = poly[i], poly[(i + 1) % n]
            ns = [r @ V(*(a - mid), 0), r @ V(*(a - mid), 0), r @ V(*(b - mid), 0), r @ V(*(b - mid), 0)] if round_ else None
            s.face([q(a, z1), q(a, z0), q(b, z0), q(b, z1)][::-1], col, normals=None if ns is None else [ns[3], ns[2], ns[1], ns[0]])
            if w and not round_: s.line(q(a, z0), q(a, z1), w)
        capcol = rgb(col, a=FLAT) if round_ else col
        for cap, z, order in ((caps[0], z0, 1), (caps[1], z1, -1)):
            if cap: s.fan([q(p, z) for p in poly][::order], capcol)
            if w and (cap or edges): s.loop([q(p, z) for p in poly], w)

    def fan(s, pts, col):
        """A flat piece with any outline that can be seen whole from its middle."""
        if len(pts) <= 4: return s.face(pts, col)
        m = sum(V(p) for p in pts) / len(pts)
        for i in range(len(pts)): s.face([m, pts[i], pts[(i + 1) % len(pts)]], col)

    def frame(s, outer, inner, z0, z1, col, w=0.7, c=(0, 0, 0), r=None, inside=None):
        """Between two outlines with as many corners, pulled along z."""
        n = len(outer); c = V(c); r = np.eye(3) if r is None else r; q = lambda p, z: c + r @ V(p[0], p[1], z); inside = inside or col
        if sum(outer[i][0] * outer[(i + 1) % n][1] - outer[(i + 1) % n][0] * outer[i][1] for i in range(n)) > 0: outer, inner = outer[::-1], inner[::-1]
        for i in range(n):
            k = (i + 1) % n; a, b, d, e = outer[i], outer[k], inner[k], inner[i]
            s.face([q(a, z0), q(b, z0), q(d, z0), q(e, z0)], col); s.face([q(e, z1), q(d, z1), q(b, z1), q(a, z1)], col)
            s.face([q(a, z0), q(a, z1), q(b, z1), q(b, z0)], col); s.face([q(d, z0), q(d, z1), q(e, z1), q(e, z0)], inside)
        if w:
            for z in (z0, z1): s.loop([q(p, z) for p in outer], w); s.loop([q(p, z) for p in inner], w)

    def tube(s, pts, r, col, sides=10, w=0.0, ends=False):
        """Along a line of points. Round, so the rim gets its line from the shader."""
        pts = [V(p) for p in pts]; col = rgb(col, a=ROUND); rings = []; u = None
        for i, p in enumerate(pts):
            d = pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]; d /= np.linalg.norm(d)
            if u is None: u = np.cross(d, (0, 1, 0) if abs(d[1]) < 0.9 else (1, 0, 0))
            u = u - d * (u @ d); u /= np.linalg.norm(u); v = np.cross(d, u); k = 1.0
            if 0 < i < len(pts) - 1:
                a, b = p - pts[i - 1], pts[i + 1] - p; k = 1 / max(0.6, math.cos(0.5 * math.acos(np.clip(a @ b / np.linalg.norm(a) / np.linalg.norm(b), -1, 1))))
            rings.append([(p + (u * math.cos(t) + v * math.sin(t)) * r * k, u * math.cos(t) + v * math.sin(t)) for t in np.arange(sides) * 2 * math.pi / sides])
        for a, b in zip(rings, rings[1:]):
            for i in range(sides):
                j = (i + 1) % sides; s.face([a[i][0], a[j][0], b[j][0], b[i][0]][::1], col, normals=[a[i][1], a[j][1], b[j][1], b[i][1]])
        if ends:
            for ring, order in ((rings[0], -1), (rings[-1], 1)): s.fan([p for p, _ in ring][::order], rgb(col, a=FLAT)); w and s.loop([p for p, _ in ring], w)

    def disc(s, c, r, col, out=(0, 0, 1), up=(0, 1, 0), sides=20, w=0.0, r0=0.0, uv=None):
        """A flat disc, or a ring if r0 isn't 0."""
        f = s.seen(out, up); at = lambda t, k: V(c) + f @ V(math.sin(t) * k, math.cos(t) * k, 0); ts = np.arange(sides) * 2 * math.pi / sides
        for i in range(sides):
            a, b = ts[i], ts[i] + 2 * math.pi / sides
            s.face([at(a, r0), at(a, r), at(b, r), at(b, r0)] if r0 else [at(0, 0), at(a, r), at(b, r)], col, seen=True)
        if w: s.loop([at(t, r) for t in ts], w); r0 and s.loop([at(t, r0) for t in ts], w)

    def seen(s, out, up):
        f = facing(out, up)
        if s.flip: f[:, 0] *= -1
        return f

    def sign(s, name, c, w, h, out=(0, 0, 1), up=(0, 1, 0), col='#ffffff', line=0.0):
        """A picture from Signs.png, middle at c."""
        from signs import PLACES, SHEET
        x, y, a, b = PLACES[name]; u0, u1, v0, v1 = x / SHEET, (x + a) / SHEET, 1 - (y + b) / SHEET, 1 - y / SHEET; f = s.seen(out, up); q = lambda i, j: V(c) + f @ V(i * w / 2, j * h / 2, 0)
        s.face([q(-1, -1), q(-1, 1), q(1, 1), q(1, -1)], col, [(u0, v0), (u0, v1), (u1, v1), (u1, v0)], seen=True)
        if line: s.loop([q(-1, -1), q(-1, 1), q(1, 1), q(1, -1)], line)


def b_(v): return (-v[0], -v[2], v[1])


def put(name, p, n, uv, c, uv2=None, uv3=None):
    """Into Blender, corner by corner. What lies in the same place becomes one corner."""
    p = np.asarray(p, float).reshape(-1, 3); key = {}; idx = np.empty(len(p), int); co = []
    for i, k in enumerate(map(tuple, np.round(p, 5))):
        idx[i] = key.setdefault(k, len(co))
        if idx[i] == len(co): co.append(b_(p[i]))
    tris = idx.reshape(-1, 3); ok = np.array([len(set(t)) == 3 for t in tris])
    me = bpy.data.meshes.new(name); me.from_pydata([[round(float(x), 5) for x in q] for q in co], [], [[int(x) for x in t[::-1]] for t in tris[ok]])  # one axis is turned over, so the other way round
    corner = (np.arange(len(tris))[ok][:, None] * 3 + [2, 1, 0]).ravel()
    for nm, u in (('UVMap', uv), ('Light', uv2), ('More', uv3)):
        if u is not None: me.uv_layers.new(name=nm).data.foreach_set('uv', np.asarray(u, np.float32)[corner].ravel())
    me.color_attributes.new('c', 'BYTE_COLOR', 'CORNER').data.foreach_set('color_srgb', np.clip(np.asarray(c, np.float32)[corner], 0, 1).ravel())
    me.normals_split_custom_set([b_(x) for x in np.asarray(n, float)[corner]])
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    return o


INKS = {}


def inked(name, lines):
    """Lines go into a file of their own (Ink.bytes), since a model may only have triangles with something in them: a, b, how thick, colour."""
    INKS[name] = [struct.pack('<7f4B', *a, *b, w, *[int(round(min(1, max(0, x)) * 255)) for x in rgb(col)[:3]], 255) for a, b, w, col in lines]


def export(name, objects=None):
    """One FBX that Unity reads with no turning or scaling left over."""
    bpy.ops.object.select_all(action='DESELECT')
    objects = objects or [o for o in bpy.data.objects if o.type == 'MESH']
    for o in objects: o.select_set(True)
    path = os.path.join(OUT, name + '.fbx')
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                             use_mesh_modifiers=False, mesh_smooth_type='OFF', colors_type='SRGB', add_leaf_bones=False, bake_anim=False, path_mode='STRIP', embed_textures=False)
    print(name, len(objects), 'parts', sum(len(o.data.polygons) for o in objects), 'triangles', os.path.getsize(path) // 1024, 'KB', flush=True)


    if INKS:
        with open(os.path.join(OUT, name + 'Ink.bytes'), 'wb') as f:
            f.write(struct.pack('<i', len(INKS)))
            for n, ls in INKS.items(): f.write(struct.pack('<B', len(n)) + n.encode() + struct.pack('<i', len(ls)) + b''.join(ls))
        print(name, 'ink', sum(map(len, INKS.values())), 'lines', flush=True)


def begin(): bpy.ops.wm.read_factory_settings(use_empty=True); INKS.clear()
