"""Ace High's workbench: Heist's (../Heist/kit.py) with what planes and islands need on top.

Same axes: z is up, a model's front looks along -y, its left hand is at +x. Unity shows that with the front along +z and the
right hand at +x. A spot (x, z) in the game is at (-x, -z) here.

Vertex colours are the paint itself. Alpha is how glossy it is, except on the islands (see islands.py).
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('ACES_WORK', os.path.join(HERE, 'work'))
os.environ['HEIST_WORK'] = WORK
sys.path.append(os.path.join(HERE, '..', 'Heist'))
sys.dont_write_bytecode = True
import kit
from kit import bpy, bmesh, math, np, Matrix, Vector, at, rgb
from mathutils.bvhtree import BVHTree

kit.OUT = OUT = os.path.join(os.path.dirname(kit.OUT), 'AceHigh')
os.makedirs(OUT, exist_ok=True)
kit.MATERIALS.update({'Skin': ('', 0.0, 0.5, 0.0), 'Glass': ('', 0.0, 0.9, 0.0), 'Land': ('', 0.0, 0.1, 0.0)})

SUN = Vector((0.62, 0.5, 0.6)).normalized()  # AcesLook.Sun, in these axes


def mix(a, b, t):
    return tuple(x + (y - x) * t for x, y in zip(a, b))


class Craft(kit.Model):
    """A model whose skins can be painted: cut along lines first, so that every colour ends exactly where it should."""

    def skin(self, bm, paint, cuts=(), m=None, smooth=38, part=None, mat='Skin'):
        """paint(p, n) gives (colour, gloss) for a face with its middle at p. cuts: (point, normal) of planes to cut along. All of it before m."""
        for p, n in cuts:
            bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=p, plane_no=n, dist=0.0005)
        bm.normal_update()
        bm.faces.index_update()
        looks = []
        for f in bm.faces:
            c, gloss = paint(f.calc_center_median(), f.normal)
            looks.extend([(rgb(c) if isinstance(c, str) else tuple(c)) + (gloss,)] * len(f.loops))
        self.add(bm, mat, '#ffffff', m, smooth, part=part)
        self.bins[(part or self.part, mat)]['c'][-len(looks):] = looks

    def add(self, bm, mat, col, m=None, smooth=40, alpha=None, **k):
        """col: a colour, or (colour, gloss)."""
        if isinstance(col, tuple) and len(col) == 2:
            col, alpha = col
        super().add(bm, mat, col, m, smooth, alpha=0.5 if alpha is None else alpha, **k)

    def both(self, make):
        """make(+1) once as it is, on the left, and once mirrored, on the right."""
        was = self.place
        make('L')
        self.place = was @ kit.scale(-1, 1, 1)
        make('R')
        self.place = was

    def shadow(self, still, strong=0.75, reach=1.6, rays=40, skip=()):
        """Darkens what is tucked away. still: the parts that throw shade."""
        verts, faces = [], []
        for (part, mat), b in self.bins.items():
            if part.split('-')[0] in still and mat != 'Glass':
                base = len(verts)
                verts.extend(b['v']); faces.extend([i + base for i in f] for f in b['f'])
        tree = BVHTree.FromPolygons(verts, faces)
        rnd = np.random.RandomState(1)
        dirs = []
        for i in range(rays):  # spread evenly over a half ball, thicker round the middle
            r, t = math.sqrt((i + 0.5) / rays), i * 2.39996
            dirs.append(Vector((r * math.cos(t), r * math.sin(t), math.sqrt(max(0, 1 - r * r)))))
        for (part, mat), b in self.bins.items():
            if mat == 'Glass' or part in skip:
                continue
            i, seen = 0, {}
            for f in b['f']:
                p = [Vector(b['v'][j]) for j in f]
                n = kit_normal(p)
                q = n.to_track_quat('Z', 'Y')
                for j in range(len(f)):
                    key = (f[j], round(n.x * 3), round(n.y * 3), round(n.z * 3))
                    if key not in seen:
                        o, hit = p[j] + n * 0.02 + (sum(p, Vector()) / len(p) - p[j]) * 0.08, 0.0
                        for d in dirs:
                            w = q @ d
                            h = tree.ray_cast(o, w, reach)
                            if h[0] is not None:
                                hit += 1 - h[3] / reach * 0.7
                        seen[key] = 1 - strong * hit / rays
                    c = b['c'][i]
                    b['c'][i] = tuple(v * seen[key] ** 0.8 for v in c[:3]) + (c[3],)
                    i += 1


def kit_normal(p):
    n = Vector()
    for i in range(len(p)):
        a, b = p[i], p[(i + 1) % len(p)]
        n += Vector(((a.y - b.y) * (a.z + b.z), (a.z - b.z) * (a.x + b.x), (a.x - b.x) * (a.y + b.y)))
    return n.normalized() if n.length > 1e-9 else Vector((0, 0, 1))


def loft(stations, seg=32, along='y', caps=True):
    """A body through ovals: (y, middle x, middle z, half width, height above the middle, depth below it[, squareness])."""
    bm = bmesh.new()
    rings = []
    for s in stations:
        y, cx, cz, w, up, down = s[:6]
        k = 2 / (s[6] if len(s) > 6 else 2)
        ring = []
        for i in range(seg):
            a = 2 * math.pi * (i + 0.5) / seg
            c, d = math.cos(a), math.sin(a)
            c, d = math.copysign(abs(c) ** k, c), math.copysign(abs(d) ** k, d)
            ring.append(bm.verts.new((cx + c * w, y, cz + d * (up if d > 0 else down))))
        rings.append(ring)
    for a, b in zip(rings, rings[1:]):
        for i in range(seg):
            bm.faces.new((a[i], a[(i + 1) % seg], b[(i + 1) % seg], b[i]))
    if caps:
        bm.faces.new(rings[0]); bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def smoothed(stations, steps=4):
    """More ovals in between, on a smooth curve through the given ones (Catmull-Rom)."""
    s = [tuple(v) + ((2.0,) if len(v) == 6 else ()) for v in stations]
    p = [np.array(v, float) for v in [s[0]] + s + [s[-1]]]
    out = []
    for i in range(1, len(p) - 2):
        for k in range(steps):
            t = k / steps
            a, b, c, d = p[i - 1:i + 3]
            v = 0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)
            v[3:6] = np.maximum(v[3:6], 0.004)
            out.append(tuple(v))
    return out + [tuple(p[-1])]


FOIL = [(0, 0), (0.012, 0.022), (0.04, 0.041), (0.1, 0.062), (0.2, 0.077), (0.32, 0.08), (0.46, 0.073), (0.62, 0.056), (0.78, 0.034), (0.9, 0.016), (1.0, 0.0015)]


def wing(stations, thick=1.0, upright=False):
    """A wing through its ribs: (x, front y, back y, z[, thickness]). upright: a fin, where x and z change places."""
    bm = bmesh.new()
    rings = []
    for s in stations:
        x, y0, y1, z = s[:4]
        t = thick * (s[4] if len(s) > 4 else 1)
        c = y1 - y0
        ring = [(y0 + u * c, v * c * t) for u, v in FOIL] + [(y0 + u * c, -v * c * t * 0.72) for u, v in reversed(FOIL[1:])]
        rings.append([bm.verts.new((v, y, x) if upright else (x, y, z + v)) for y, v in ring])
    for a, b in zip(rings, rings[1:]):
        n = len(a)
        for i in range(n):
            bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    bm.faces.new(rings[0]); bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def carve(bm, planes, keep):
    """The part of a closed shape on the near side of every plane (point, normal), closed again. keep=False: what is left without it."""
    if keep:
        for p, n in planes:
            bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=p, plane_no=n, clear_outer=True, dist=1e-4)
            bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary])
    else:
        for p, n in planes:
            bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=p, plane_no=n, dist=1e-4)
        inside = [f for f in bm.faces if all((f.calc_center_median() - Vector(p)).dot(Vector(n)) < 1e-4 for p, n in planes)]
        bmesh.ops.delete(bm, geom=inside, context='FACES')
        bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary], sides=0)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


# ---------------------------------------------------------------- pictures, to look at while working

def studio(sun=4.0, sky=(0.42, 0.62, 0.9), power=0.9):
    sc = bpy.context.scene
    l = bpy.data.lights.new('sun', 'SUN'); l.energy, l.angle, l.color = sun, 0.02, (1, 0.95, 0.86)
    o = bpy.data.objects.new('sun', l); o.rotation_euler = (-SUN).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(o)
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (*sky, 1); w.node_tree.nodes['Background'].inputs[1].default_value = power


def eye(p, aim, fov):
    sc = bpy.context.scene
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam)
    cam.location, cam.data.angle = p, math.radians(fov)
    cam.rotation_euler = (Vector(aim) - Vector(p)).to_track_quat('-Z', 'Y').to_euler()
    cam.data.clip_end = 9000
    return cam


def shoot(name, cam, size=(960, 600), samples=24, clear=False, view='AgX'):
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'; sc.cycles.samples = samples; sc.cycles.use_denoising = True
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = size[0], size[1], 100
    sc.render.film_transparent = clear
    sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA' if clear else 'RGB'
    sc.view_settings.view_transform = view
    sc.camera = cam
    sc.render.filepath = name if os.path.isabs(name) else os.path.join(WORK, name)
    bpy.ops.render.render(write_still=True)
