"""Moonshadow's workbench: Broadside's (../Broadside/base.py), which is Heist's kit with timber, and quick ways to put up walls.

Everything is made as if for the first PlayStation: round things have a handful of sides, nothing is bevelled, and what is small
(boards, tiles, laths, leaves) is painted on by textures.py rather than built.

Everything here is given in Unity's metres (x east, y up, z north), as in Village.cs; U() turns a spot into Blender's axes.
"""
import importlib.util, json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('MOON_WORK', os.path.join(HERE, 'work'))
os.makedirs(WORK, exist_ok=True)
os.environ['SHIPS_WORK'] = WORK
spec = importlib.util.spec_from_file_location('shipbase', os.path.join(HERE, '..', 'Broadside', 'base.py'))
shipbase = importlib.util.module_from_spec(spec)
spec.loader.exec_module(shipbase)
import kit
from kit import bpy, bmesh, math, np, Matrix, Vector, at, turn, move, rgb, shade
from mathutils.bvhtree import BVHTree

SHIPS, HEIST = shipbase.OUT, shipbase.HEIST
kit.OUT = OUT = os.path.join(os.path.dirname(HEIST), 'Moonshadow')
os.makedirs(OUT, exist_ok=True)

# Texture and metres per tile. MoonLook.cs has the same table, with what the shader does with each.
kit.MATERIALS.update({k: (t, m, 0.0, 0.0) for k, (t, m) in {
    'Wood': ('Timber', 1.0), 'Boards': ('Boards', 1.6), 'Floor': ('Planks', 1.6), 'Plaster': ('Plaster', 2.0), 'Tile': ('Kawara', 1.2), 'Tatami': ('Tatami', 2.0),
    'Straw': ('Thatch', 1.0), 'Earth': ('Earth', 2.0), 'Stone': ('Stone', 1.2), 'Slate': ('Slate', 0.92), 'Iron': ('Metal', 0.5), 'Steel': ('Metal', 0.5), 'Cloth': ('Cloth', 0.4),
    'Leaf': ('Leaf', 1.0), 'Bars': ('Lattice', 1.0), 'Paint': ('Dirt', 1.0), 'Paper': ('Shoji', 1.0), 'Lamp': ('Dirt', 1.0), 'Far': ('Dirt', 0.0),
    'Snow': ('Dirt', 4.0), 'Ice': ('Dirt', 3.0)}.items()})

DARK, TIMBER, BOARD, FLOOR = '#4b3627', '#6a4c34', '#8a6746', '#96714a'
PLASTER, OCHRE, WHITE, SLATE = '#d9ceb4', '#c4a673', '#e6e2d6', '#5d646f'
STRAW, RUSH, STONE, EARTH, MOSS = '#c2a565', '#b7ae74', '#8e8d86', '#86705a', '#5f6a3c'
IRON, ROPE, PAPER, RED, BAMBOO = '#3b3d42', '#a88c5c', '#f2e8d0', '#a3302a', '#8b9a55'


def village(name=''): return json.load(open(os.path.join(HERE, f'village-{name.lower()}.json' if name else 'village.json')))
def U(x, y=None, z=None): return Vector((-x[0], -x[2], x[1])) if y is None else Vector((-x, -z, y))


class Model(shipbase.Model):
    """raw() is the way in for everything flat: no bmesh, so that a village takes seconds. What it adds has its shade baked by bake()."""

    # The kit's own shapes, with as few corners as will do
    def box(self, c, s, mat, col, bevel=0.0, seg=1, **k): super().box(c, s, mat, col, bevel=0.0, **k)
    def ball(self, c, r, mat, col, seg=6, **k): self.lathe([(math.sin(a) , -math.cos(a)) for a in (0, .95, 1.75, math.pi)], mat, col, c, 6, k.pop('rot', (0, 0, 0)), r, **{'smooth': 80, **k})
    def lathe(self, profile, mat, col, c=(0, 0, 0), seg=8, rot=(0, 0, 0), size=1, **k): super().lathe(profile, mat, col, c, seg=min(seg, 8), rot=rot, size=size, **k)
    def tube(self, points, radius, mat, col, seg=3, smooth_path=0, **k): super().tube(points, radius, mat, col, seg=min(seg, 4), **k)
    def ring(self, c, r, thick, mat, col, seg=8, sides=3, **k): super().ring(c, r, thick, mat, col, seg=min(seg, 10), sides=3, **k)

    def stand(self, spot=(0, 0, 0), yaw=0.0):
        """What follows is given from a spot, x to its right and z ahead of it."""
        self.place = Matrix.Translation(U(*spot)) @ Matrix.Rotation(math.radians(-yaw), 4, 'Z')
        return self

    def raw(self, pts, faces, uvs, mat, col, smooth=False, alpha=1.0):
        """pts: Vectors, in Blender's axes, before `place`. uvs: one for every corner of every face."""
        out = self.bins.setdefault((self.part, mat), dict(v=[], f=[], uv=[], c=[], s=[], e=set(), g=[]))
        base = len(out['v'])
        m = self.place
        out['v'].extend(tuple(m @ p) for p in pts)
        c = (*(rgb(col) if isinstance(col, str) else col), alpha)
        for f in faces:
            out['f'].append([i + base for i in f]); out['s'].append(smooth); out['c'].extend([c] * len(f))
        out['uv'].extend(uvs)

    def face(self, a, b, c, d, mat, col, out=None, cut=2.05, along=None, shift=None, alpha=1.0):
        """Four corners in order. out: the way it faces. along: the way its texture's v runs; else its longer side."""
        p = [U(*q) for q in (a, b, c, d)]
        n = (p[1] - p[0]).cross(p[2] - p[0]) + (p[2] - p[0]).cross(p[3] - p[0])
        if out is not None and n.dot(U(*out)) < 0: p.reverse()
        l, w = max((p[1] - p[0]).length, (p[2] - p[3]).length), max((p[3] - p[0]).length, (p[2] - p[1]).length)
        i, j = max(1, math.ceil(l / cut)), max(1, math.ceil(w / cut))
        tile = kit.MATERIALS[mat][1] or 1.0
        n = ((p[1] - p[0]).cross(p[2] - p[0]) + (p[2] - p[0]).cross(p[3] - p[0])).normalized()
        v = U(*along).normalized() if along is not None else ((p[1] - p[0]) if l > w else (p[3] - p[0])).normalized()
        u = v.cross(n)
        if shift is None: shift = self.dice.uniform(0, 1, 2) if mat in ('Wood', 'Floor') else (0, 0)
        pts = [(p[0].lerp(p[1], s / i)).lerp(p[3].lerp(p[2], s / i), t / j) for t in range(j + 1) for s in range(i + 1)]
        fs, uv = [], []
        for t in range(j):
            for s in range(i):
                q = [t * (i + 1) + s, t * (i + 1) + s + 1, (t + 1) * (i + 1) + s + 1, (t + 1) * (i + 1) + s]
                q = [k for h, k in enumerate(q) if (pts[k] - pts[q[h - 1]]).length > 1e-5]
                if len(q) < 3: continue
                fs.append(q); uv += [(pts[k].dot(u) / tile + shift[0], pts[k].dot(v) / tile + shift[1]) for k in q]
        self.raw(pts, fs, uv, mat, col, alpha=alpha)

    def block(self, lo, hi, mat, col, skip='', cut=2.4, much=0.0):
        """A box square to the axes. skip: sides nobody sees, of 'wensbt' (west, east, north, south, bottom, top)."""
        if much: col = self.jitter(col, much)
        (x0, y0, z0), (x1, y1, z1) = lo, hi
        size = (x1 - x0, y1 - y0, z1 - z0)
        k = max(range(3), key=lambda i: size[i])
        way = [(1, 0, 0), (0, 1, 0), (0, 0, 1)][k]
        sides = {'w': (((x0, y0, z0), (x0, y0, z1), (x0, y1, z1), (x0, y1, z0)), (-1, 0, 0)), 'e': (((x1, y0, z0), (x1, y0, z1), (x1, y1, z1), (x1, y1, z0)), (1, 0, 0)),
                 's': (((x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0)), (0, 0, -1)), 'n': (((x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)), (0, 0, 1)),
                 'b': (((x0, y0, z0), (x1, y0, z0), (x1, y0, z1), (x0, y0, z1)), (0, -1, 0)), 't': (((x0, y1, z0), (x1, y1, z0), (x1, y1, z1), (x0, y1, z1)), (0, 1, 0))}
        shift = self.dice.uniform(0, 1, 2)
        for s, (q, n) in sides.items():
            if s in skip: continue
            own = way if n[k] == 0 else None
            self.face(*q, mat, col, n, cut, own, shift)

    def bar(self, a, b, wide, thick, mat='Wood', col=TIMBER, up=(0, 1, 0), cut=2.6, much=0.08, ends=True):
        """A squared timber from a to b. thick: along `up`."""
        A, B, V = U(*a), U(*b), U(*up)
        n = (B - A).normalized()
        V = V - n * V.dot(n)
        V = V.normalized() if V.length > 1e-5 else n.orthogonal().normalized()
        S = n.cross(V)
        l, k = (B - A).length, max(1, math.ceil((B - A).length / cut))
        ring = [(-.5, -.5), (.5, -.5), (.5, .5), (-.5, .5)]
        pts = [A + n * (l * i / k) + S * (wide * x) + V * (thick * y) for i in range(k + 1) for x, y in ring]
        u0, v0 = self.dice.uniform(0, 1, 2)
        tile = kit.MATERIALS[mat][1] or 1.0
        fs, uv = [], []
        run = [0, wide, wide + thick, 2 * wide + thick, 2 * wide + 2 * thick]
        for i in range(k):
            for j in range(4):
                fs.append([i * 4 + j, i * 4 + (j + 1) % 4, i * 4 + 4 + (j + 1) % 4, i * 4 + 4 + j])
                y0, y1 = l * i / k / tile + v0, l * (i + 1) / k / tile + v0
                uv += [(run[j] / tile + u0, y0), (run[j + 1] / tile + u0, y0), (run[j + 1] / tile + u0, y1), (run[j] / tile + u0, y1)]
        if ends:
            fs += [[3, 2, 1, 0], [k * 4, k * 4 + 1, k * 4 + 2, k * 4 + 3]]
            uv += [(u0 + x * wide / tile, v0 + y * thick / tile) for x, y in ring[::-1] + ring]
        # S, V, n are right-handed or not, whichever way up was given
        if S.cross(V).dot(n) < 0:
            fs = [f[::-1] for f in fs]
            uv = [c for i in range(0, len(uv), 4) for c in uv[i:i + 4][::-1]]
        self.raw(pts, fs, uv, mat, self.jitter(col, much))

    def pole(self, a, b, r, r2=None, seg=6, mat='Wood', col=TIMBER, much=0.06, cut=2.4, bend=(0, 0, 0), caps=True, smooth=True):
        """Round, more or less, from a to b, bending out by `bend` in the middle."""
        seg = min(seg, 8)
        A, B, W = U(*a), U(*b), U(*bend)
        k = max(1, math.ceil((B - A).length / cut))
        r2 = r if r2 is None else r2
        pts, fs, uv = [], [], []
        n = (B - A).normalized(); s = n.orthogonal().normalized(); t = n.cross(s)
        tile = kit.MATERIALS[mat][1] or 1.0
        u0, v0 = self.dice.uniform(0, 1, 2)
        for i in range(k + 1):
            f = i / k
            q, w = A.lerp(B, f) + W * (4 * f * (1 - f)), r + (r2 - r) * f
            pts += [q + (s * math.cos(g) + t * math.sin(g)) * w for g in (j * 2 * math.pi / seg for j in range(seg))]
        for i in range(k):
            for j in range(seg):
                fs.append([i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j])
                l0, l1 = (B - A).length * i / k / tile + v0, (B - A).length * (i + 1) / k / tile + v0
                g0, g1 = j * 6.283 / seg * r / tile + u0, (j + 1) * 6.283 / seg * r / tile + u0
                uv += [(g0, l0), (g1, l0), (g1, l1), (g0, l1)]
        col = self.jitter(col, much)
        if caps:  # they keep vertices of their own, or the ends would be shaded round
            self.raw([pts[j] for j in range(seg - 1, -1, -1)], [list(range(seg))], [(p.dot(s) / tile, p.dot(t) / tile) for p in pts[:seg]][::-1], mat, col)
            self.raw(pts[-seg:], [list(range(seg))], [(p.dot(s) / tile, p.dot(t) / tile) for p in pts[:seg]], mat, col)
        self.raw(pts, fs, uv, mat, col, smooth)

    def flag(self, spot, size, mat='Stone', col=STONE, turn=0.0, high=0.02, seg=6):
        """A flat stone to step on: its top and nothing else."""
        x, y, z = spot
        ways = [(turn + i * 2 * math.pi / seg, size * self.dice.uniform(.85, 1.1)) for i in range(seg)]
        pts = [U(x + math.cos(a) * r, y + high, z + math.sin(a) * r) for a, r in ways]
        self.raw(pts, [list(range(seg))[::1 if (pts[1] - pts[0]).cross(pts[2] - pts[0]).z > 0 else -1]], [(p.x / 1.2, p.y / 1.2) for p in pts], mat, self.jitter(col, .15))

    def card(self, foot, wide, high, yaw, sort, col, lean=(0, 0, 0), alpha=1.0, below=0.0):
        """Leaves on a sheet that is seen from both sides. sort: 0 pine, 1 cherry, 2 bamboo, 3 grass (see textures.py)."""
        c, s = math.cos(yaw) * wide / 2, math.sin(yaw) * wide / 2
        x, y, z = foot; y -= below
        top = (x + lean[0], y + high + lean[1], z + lean[2])
        pts = [U(x - c, y, z - s), U(x + c, y, z + s), U(top[0] + c, top[1], top[2] + s), U(top[0] - c, top[1], top[2] - s)]
        u, v = (sort % 2) * .5, .5 - (sort // 2) * .5
        self.raw(pts, [[0, 1, 2, 3]], [(u, v), (u + .5, v), (u + .5, v + .5), (u, v + .5)], 'Leaf', col, alpha=alpha)

    def rock(self, spot, size, mat='Stone', col=STONE, seed=None, squash=0.6, fine=1):
        r = np.random.default_rng(self.dice.integers(1 << 30) if seed is None else seed)
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=fine, radius=1)
        ways = r.normal(size=(5, 3))
        for v in bm.verts:
            k = 1 + sum(0.13 * math.sin(3 * Vector(w).dot(v.co) + w[0] * 9) for w in ways)
            v.co = Vector((v.co.x * k, v.co.y * k * r.uniform(.93, 1.07), v.co.z * k * squash))
        self.add(bm, mat, self.jitter(col, .15), Matrix.Translation(U(*spot)) @ Matrix.Rotation(r.uniform(0, 6.28), 4, 'Z') @ Matrix.Scale(size, 4), smooth=0, alpha=1.0)

    def bake(self, reach=2.2, rays=20, dark=0.0, skip=('Leaf', 'Far', 'Lamp', 'Bars'), ground=False, also=()):
        """How open the sky is over every corner, kept in the vertices' alpha: the shaders dim everything but direct light by it. also: other models that stand in its light."""
        vs, fs = [], []
        for (_, mat), b in [i for m in (self, *also) for i in m.bins.items()]:
            if mat in skip: continue
            base = len(vs); vs += b['v']; fs += [[i + base for i in f] for f in b['f']]
        if ground:
            base = len(vs); vs += [(-99, -99, 0), (99, -99, 0), (99, 99, 0), (-99, 99, 0)]; fs.append([base, base + 1, base + 2, base + 3])
        tree = BVHTree.FromPolygons(vs, fs)
        ways = [(math.sqrt(u) * math.cos(a), math.sqrt(u) * math.sin(a), math.sqrt(1 - u)) for u, a in (((i + .5) / rays, i * 2.39996) for i in range(rays))]
        cast = tree.ray_cast
        for (_, mat), b in self.bins.items():
            if mat in skip: continue
            got, keys = {}, []
            V = [Vector(v) for v in b['v']]
            for f in b['f']:
                q = [V[i] for i in f]
                mid = sum(q, Vector()) / len(q)
                n = Vector()
                for i in range(len(q)): n += (q[i] - mid).cross(q[(i + 1) % len(q)] - mid)
                if n.length < 1e-14: keys += [None] * len(f); continue
                small = n.length < 0.012  # one answer will do
                n.normalize()
                t = n.orthogonal().normalized(); s = n.cross(t)
                turned = tuple(round(c * 8) for c in n)
                for at_ in ([mid] if small else q):
                    p = at_.lerp(mid, .06) + n * .004
                    v = 0.0
                    for x, y, z in ways:
                        d = cast(p, t * x + s * y + n * z, reach)[3]
                        v += 1.0 if d is None else (d / reach) ** .8
                    v /= rays
                    if small: keys += [v] * len(f); continue
                    key = (round(at_.x * 50), round(at_.y * 50), round(at_.z * 50), turned)  # faces that go on from one another share it
                    g = got.setdefault(key, [0.0, 0]); g[0] += v; g[1] += 1
                    keys.append(key)
            out = []
            for c, key in zip(b['c'], keys):
                v = 1.0 if key is None else key if isinstance(key, float) else got[key][0] / got[key][1]
                out.append((*c[:3], c[3] * (dark + (1 - dark) * min(1.0, v * 1.12))))
            b['c'] = out
        return self


# ---------------------------------------------------------------- materials, as Blender shows them

def image(name, color=True):
    for folder in (OUT, SHIPS, HEIST):
        path = os.path.join(folder, name + '.png')
        if os.path.exists(path):
            im = bpy.data.images.get(name + '.png') or bpy.data.images.load(path)
            im.colorspace_settings.name = 'sRGB' if color else 'Non-Color'
            im.alpha_mode = 'CHANNEL_PACKED'
            return im


def material(name):
    """The texture, dot by dot, times the vertex colours; the holes in it are holes."""
    m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials.new(name); m.use_nodes = True
    t = m.node_tree; n, l = t.nodes, t.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    b.inputs['Roughness'].default_value = .9; b.inputs['Specular IOR Level'].default_value = .1
    col = n.new('ShaderNodeVertexColor'); col.layer_name = 'Col'
    im = n.new('ShaderNodeTexImage'); im.image = image(kit.MATERIALS[name][0]); im.interpolation = 'Closest'
    # The textures lie round mid grey, which is 0.214 as light.
    mul, up = n.new('ShaderNodeVectorMath'), n.new('ShaderNodeVectorMath')
    mul.operation, up.operation = 'MULTIPLY', 'SCALE'; up.inputs['Scale'].default_value = 1.6 if name in ('Paper', 'Lamp') else 4.6
    l.new(col.outputs['Color'], mul.inputs[0]); l.new(im.outputs['Color'], mul.inputs[1]); l.new(mul.outputs[0], up.inputs[0])
    paint = col.outputs['Color'] if name == 'Far' else up.outputs[0]
    l.new(paint, b.inputs['Base Color'])
    if name in ('Leaf', 'Bars'): l.new(im.outputs['Alpha'], b.inputs['Alpha'])
    if name in ('Iron', 'Steel'): b.inputs['Metallic'].default_value = .6; b.inputs['Roughness'].default_value = .5
    if name in ('Lamp', 'Far'): l.new(paint, b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 6 if name == 'Lamp' else 1
    return m


kit.image, kit.material = image, material
