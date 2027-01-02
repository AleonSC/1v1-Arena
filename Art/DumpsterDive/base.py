"""Dumpster Dive's workbench: Heist's (../Heist/kit.py) with what rubbish needs on top.

A spot (x, y, z) of the pit is at (-x, -z, y) here: G() turns one into the other. A model's front looks along -y, its right
hand is at -x.

One material does for everything (DumpSolid.shader), so that seven hundred pieces of rubbish are a few dozen draw calls. What a
vertex carries besides its place and normal:
    colour  as picked by eye                         alpha  how much light gets there (0 dark corner, 1 open)
    uv      where on Print.png it is (Print only)    uv2    what it is made of (KINDS), and how much it shines
Every mesh is named after its part. DumpLook.cs has nothing to look up: the model says it all.
"""
import json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('DUMP_WORK', os.path.join(HERE, 'work'))
os.environ['HEIST_WORK'] = WORK
sys.path.append(os.path.join(HERE, '..', 'Heist'))
sys.dont_write_bytecode = True
import kit
from kit import bpy, bmesh, math, np, Matrix, Vector, at
from mathutils import noise
from mathutils.bvhtree import BVHTree

kit.OUT = OUT = os.path.join(os.path.dirname(kit.OUT), 'DumpsterDive')
os.makedirs(OUT, exist_ok=True)

# What DumpSolid.shader calls each material, and how much it shines unless told otherwise.
KINDS = {'Plain': (0, 0.35), 'Bag': (1, 0.80), 'Card': (2, 0.08), 'Metal': (3, 0.62), 'Rust': (4, 0.25), 'Rubber': (5, 0.30), 'Cloth': (6, 0.05), 'Glass': (7, 0.95),
         'Wood': (8, 0.15), 'Print': (9, 0.25), 'Suit': (10, 0.45), 'Skin': (11, 0.40), 'Food': (12, 0.45), 'Glow': (13, 0.0), 'Stone': (14, 0.10), 'Dirt': (15, 0.12)}
kit.MATERIALS.clear()
kit.MATERIALS.update({k: ('', 0.0, 0.3, 0.0) for k in KINDS})

# Rubbish is faded and cold, so that a banana is the brightest thing in the pit.
CARD, CARD_DARK, CREAM, STEEL, IRON, RUST, BLACK, WHITE, GREEN, TEAL, PINK, NAVY, WOOD = \
    '#a98a66', '#7b6247', '#d8d0bd', '#9aa3a8', '#4b5157', '#7c4a30', '#22242a', '#d9dcda', '#4f6f58', '#4d7b80', '#a86f78', '#34435f', '#8a6d4f'
BANANA, BANANA_DARK = '#ffd21c', '#6b4a14'


def G(x, y, z):
    return Vector((-x, -z, y))


def mix(a, b, t):
    a, b = (kit.rgb(c) if isinstance(c, str) else c for c in (a, b))
    t = min(1.0, max(0.0, t))
    return tuple(p + (q - p) * t for p, q in zip(a, b))


def rough(p, size=1.0, seed=0, octaves=3):
    """Smooth noise from about -1 to 1."""
    return noise.fractal(Vector(p) / size + Vector((seed * 7.13, seed * 3.71, seed * 1.37)), 1.0, 2.0, octaves, noise_basis='PERLIN_ORIGINAL')


_atlas = None


def spot(name, turn=0):
    """Where a picture is on Print.png: (u0, v0, u1, v1). See textures.py."""
    global _atlas
    if _atlas is None:
        _atlas = json.load(open(os.path.join(HERE, 'print.json')))
    return _atlas[name]


class Piece(kit.Model):
    """A model whose vertices can each have their own colour. col may be a colour or a function of the place."""

    def __init__(self, name):
        super().__init__(name)
        self.gloss = {}
        self.pivots = {}  # part: where it turns round, in Blender's axes. Without one that is the model's own (0, 0, 0)

    def add(self, bm, mat, col, m=None, smooth=40, uv=None, part=None, alpha=None, free=True, gloss=None, **_):
        paint = col if callable(col) else None
        key = (part or self.part, mat)
        before = len(self.bins.get(key, {'uv': []})['uv'])
        super().add(bm, mat, (1, 1, 1) if paint else col, m, smooth, uv, part, 1.0, free)
        b = self.bins[key]
        shine = self.gloss.setdefault(key, [])
        shine += [KINDS[mat][1] if gloss is None else gloss] * (len(b['uv']) - len(shine))
        if paint:
            loops = [v for f in b['f'] for v in f]
            for k in range(before, len(loops)):
                b['c'][k] = (*paint(Vector(b['v'][loops[k]])), 1.0)
        if uv != 'own':
            for k in range(before, len(b['uv'])):
                b['uv'][k] = (0.0, 0.0)

    def box(self, c, s, mat, col, bevel=0.0, seg=2, rot=(0, 0, 0), cuts=0, **k):
        """c: middle, s: full size. With cuts, for more colours, only the box's own edges are rounded."""
        if not cuts or bevel <= 0:
            return super().box(c, s, mat, col, bevel, seg, rot, cuts, **k)
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1)
        bmesh.ops.scale(bm, vec=s, verts=bm.verts)
        bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(bevel, min(s) * 0.49), segments=seg, affect='EDGES', profile=0.5)
        big = [f for f in bm.faces if f.calc_area() > 0.02 and len(f.verts) == 4]
        for f in big:
            bmesh.ops.poke(bm, faces=[f])
        if cuts > 1:
            bmesh.ops.poke(bm, faces=[f for f in bm.faces if f.calc_area() > 0.05])
        self.add(bm, mat, col, at(c, rot), smooth=k.pop('smooth', 50), **k)

    def merge(self, other, m, part=None, tint=None, dirt=0.0):
        """A copy of another model. tint: what its colours are multiplied by. dirt: how far they go towards the pit's own brown."""
        before = {k: len(b['uv']) for k, b in self.bins.items()}
        super().merge(other, m, part=part)
        for (p, mat), g in other.gloss.items():
            key = (part or p, mat)
            order = g
            self.gloss.setdefault(key, []).extend([v * (1 - 0.6 * dirt) for v in order])
            if tint is None and dirt <= 0:
                continue
            t = kit.rgb(tint) if isinstance(tint, str) else tint or (1, 1, 1)
            c, brown = self.bins[key]['c'], (0.34, 0.29, 0.24)
            for i in range(before.get(key, 0), len(c)):
                q = c[i]
                c[i] = tuple(q[k] * t[k] * (1 - dirt) + brown[k] * dirt for k in range(3)) + (q[3],)

    def mesh(self, verts, faces, mat, col, smooth=40, m=None, uvs=None, **k):
        """Faces go round anticlockwise as seen from outside, or they are not there in the game."""
        bm = bmesh.new()
        lay = bm.loops.layers.uv.new('uv') if uvs else None
        vs = [bm.verts.new(v) for v in verts]
        for f in faces:
            if len(set(f)) > 2:
                try:
                    made = bm.faces.new([vs[i] for i in f])
                except ValueError:
                    continue
                if uvs:
                    for l, i in zip(made.loops, f):
                        l[lay].uv = uvs[i]
        self.add(bm, mat, col, m, smooth, uv='own' if uvs else None, **k)

    # ---- things that are printed on

    def sheet(self, corners, name, col='#ffffff', both=False, **k):
        """Four corners, anticlockwise from the front, bottom left first, with a picture from Print.png on it."""
        self.quad(corners, 'Print', col, uv=spot(name), **k)
        if both:
            u0, v0, u1, v1 = spot(name)
            self.quad([corners[1], corners[0], corners[3], corners[2]], 'Print', col, uv=(u0, v0, u1, v1), **k)

    def wrap(self, r, z0, z1, name, col='#ffffff', seg=20, m=None, r2=None, arc=(0, 360), **k):
        """A label round something that stands on its middle."""
        u0, v0, u1, v1 = spot(name)
        r2 = r if r2 is None else r2
        verts, uvs, faces = [], [], []
        for i in range(seg + 1):
            t = i / seg
            a = math.radians(arc[0] + (arc[1] - arc[0]) * t)
            for h, q, v in ((z0, r, v0), (z1, r2, v1)):
                verts.append((math.cos(a) * q, math.sin(a) * q, h)); uvs.append((u0 + (u1 - u0) * t, v))
        for i in range(seg):
            faces.append((i * 2, i * 2 + 2, i * 2 + 3, i * 2 + 1))
        self.mesh(verts, faces, 'Print', col, smooth=60, m=m, uvs=uvs, **k)

    def soft(self, shapes, mat, col, voxel=0.016, faces=500, smooth=5, m=None, rough_=0.0, **k):
        """Balls and limbs melted into one skin, in the game's axes: (a, b, ra, rb) or (middle, radii)."""
        out = []
        for s in shapes:
            out.append((G(*s[0]), G(*s[1]), s[2], s[3]) if len(s) == 4 else (G(*s[0]), (s[1][0], s[1][2], s[1][1]) if isinstance(s[1], tuple) else s[1]))
        self.add_mesh(kit.melt(out, voxel, smooth, faces, rough_), mat, col, m, smooth=80, **k)

    # ---- light

    def bake(self, others=(), rays=26, reach=0.35, strong=0.95, floor=0.12, only=None):
        """How much light every vertex gets, as its alpha. others: more models that stand in the way."""
        verts, faces = [], []
        for model in (self, *others):
            for (part, mat), b in model.bins.items():
                if mat == 'Glow' or part.startswith('Ghost'):
                    continue
                base = len(verts)
                verts += b['v']
                faces += [[i + base for i in f] for f in b['f']]
        if not faces:
            return self
        tree = BVHTree.FromPolygons(verts, faces)
        rnd = np.random.RandomState(4)
        ways = rnd.normal(size=(rays, 3)); ways /= np.linalg.norm(ways, axis=1)[:, None]
        ways = [Vector(w) for w in ways]
        for (part, mat), b in self.bins.items():
            if mat == 'Glow' or only and part not in only:
                continue
            n = [Vector() for _ in b['v']]
            for f in b['f']:
                p = [Vector(b['v'][i]) for i in f]
                w = Vector()
                for j in range(1, len(p) - 1):
                    w += (p[j] - p[0]).cross(p[j + 1] - p[0])
                for i in f:
                    n[i] += w
            seen = []
            for v, w in zip(b['v'], n):
                w = Vector((0, 0, 1)) if w.length < 1e-12 else w.normalized()
                p = Vector(v) + w * min(0.02, reach * 0.04)
                lost = total = 0.0
                for d in ways:
                    k = d.dot(w)
                    if k < 0:
                        d, k = -d, -k
                    total += k
                    hit = tree.ray_cast(p, d, reach)
                    if hit[0] is not None:
                        lost += k * (1 - hit[3] / reach) ** 0.7
                seen.append(max(floor, 1 - strong * min(1.0, 1.25 * lost / max(total, 1e-6))))
            i = 0
            for f in b['f']:
                for j in f:
                    c = b['c'][i]
                    b['c'][i] = (c[0], c[1], c[2], seen[j] * (c[3] if b.get('lit') else 1.0))
                    i += 1
            b['lit'] = True
        return self

    # ---- turning it into Blender objects

    def objects(self, parent=True, show=False):
        """One mesh for each part. show: with a material for each kind, for pictures; the game wants just the one."""
        root = None
        if parent:
            root = bpy.data.objects.new(self.name, None)
            bpy.context.scene.collection.objects.link(root)
        made = []
        for part in sorted({p for p, _ in self.bins}):
            v, f, uv, c, s, e, kind, slot, mats = [], [], [], [], [], set(), [], [], []
            for (p, mat), b in sorted(self.bins.items()):
                if p != part:
                    continue
                base = len(v)
                v += b['v']; f += [[i + base for i in q] for q in b['f']]; uv += b['uv']; c += b['c']; s += b['s']
                e |= {(i + base, j + base) for i, j in b['e']}
                kind += [(KINDS[mat][0], g) for g in self.gloss[(p, mat)]]
                slot += [len(mats)] * len(b['f'])
                mats.append(mat)
            me = bpy.data.meshes.new(part)
            pivot = Vector(self.pivots.get(part, (0, 0, 0)))
            me.from_pydata([Vector(q) - pivot for q in v], [], f)
            me.uv_layers.new(name='UVMap').data.foreach_set('uv', np.array(uv, dtype=np.float32).ravel())
            me.uv_layers.new(name='Kind').data.foreach_set('uv', np.array(kind, dtype=np.float32).ravel())
            ca = me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER')
            ca.data.foreach_set('color_srgb', np.clip(np.array(c, dtype=np.float32), 0, 1).ravel())
            me.polygons.foreach_set('use_smooth', s)
            keys = {tuple(sorted(q.vertices)): q.index for q in me.edges}
            for q in e:
                i = keys.get(q)
                if i is not None:
                    me.edges[i].use_edge_sharp = True
            if show:
                me.polygons.foreach_set('material_index', slot)
                for mat in mats:
                    me.materials.append(material(mat))
            else:
                me.materials.append(material('Plain'))
            me.validate()
            ob = bpy.data.objects.new(part, me)
            ob.location = pivot
            bpy.context.scene.collection.objects.link(ob)
            wn = ob.modifiers.new('wn', 'WEIGHTED_NORMAL')
            wn.keep_sharp = True
            if root:
                ob.parent = root
            made.append(ob)
        return root, made


def material(name):
    """Something like DumpSolid.shader, for pictures only."""
    mt = bpy.data.materials.get(name)
    if mt:
        return mt
    mt = bpy.data.materials.new(name)
    mt.use_nodes = True
    n, l = mt.node_tree.nodes, mt.node_tree.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    col = n.new('ShaderNodeVertexColor'); col.layer_name = 'Col'
    out = col.outputs['Color']
    if name == 'Print':
        t = n.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.join(OUT, 'Print.png'), check_existing=True)
        uv = n.new('ShaderNodeUVMap'); uv.uv_map = 'UVMap'
        l.new(uv.outputs[0], t.inputs[0])
        mul = n.new('ShaderNodeVectorMath'); mul.operation = 'MULTIPLY'
        l.new(out, mul.inputs[0]); l.new(t.outputs['Color'], mul.inputs[1])
        out = mul.outputs[0]
    if name == 'Suit':  # red: how much of the player's colour, green: how bright
        sep = n.new('ShaderNodeSeparateColor'); l.new(out, sep.inputs[0])
        two = n.new('ShaderNodeMix'); two.data_type = 'RGBA'
        two.inputs['A'].default_value = (0.012, 0.013, 0.017, 1); two.inputs['B'].default_value = (0.06, 0.28, 0.75, 1)
        cut = n.new('ShaderNodeMapRange'); cut.inputs['From Min'].default_value, cut.inputs['From Max'].default_value = 0.47, 0.53
        l.new(sep.outputs[0], cut.inputs[0]); l.new(cut.outputs[0], two.inputs['Factor'])
        lit = n.new('ShaderNodeVectorMath'); lit.operation = 'SCALE'
        twice = n.new('ShaderNodeMath'); twice.operation = 'MULTIPLY'; twice.inputs[1].default_value = 4.6
        l.new(two.outputs['Result'], lit.inputs[0]); l.new(sep.outputs[1], twice.inputs[0]); l.new(twice.outputs[0], lit.inputs['Scale'])
        out = lit.outputs[0]
    shade = n.new('ShaderNodeVectorMath'); shade.operation = 'SCALE'
    l.new(out, shade.inputs[0])
    dark = n.new('ShaderNodeMapRange'); dark.inputs['To Min'].default_value = 0.25
    l.new(col.outputs['Alpha'], dark.inputs[0]); l.new(dark.outputs[0], shade.inputs['Scale'])
    l.new(shade.outputs[0], b.inputs['Base Color'])
    kind, shine = KINDS[name]
    b.inputs['Roughness'].default_value = 1 - shine * 0.85
    b.inputs['Metallic'].default_value = 0.8 if name == 'Metal' else 0.3 if name == 'Rust' else 0.0
    if name in ('Bag', 'Rust', 'Card', 'Stone', 'Dirt', 'Cloth'):  # creases and grain, which the shader works out
        tex = n.new('ShaderNodeTexNoise'); tex.inputs['Scale'].default_value = {'Bag': 9, 'Dirt': 14}.get(name, 30)
        if name == 'Bag':
            tex.inputs['Distortion'].default_value = 1.6
        bump = n.new('ShaderNodeBump'); bump.inputs['Strength'].default_value = {'Bag': 0.7, 'Dirt': 0.8}.get(name, 0.25); bump.inputs['Distance'].default_value = 0.03
        geo = n.new('ShaderNodeTexCoord')
        l.new(geo.outputs['Object'], tex.inputs['Vector']); l.new(tex.outputs[0], bump.inputs['Height']); l.new(bump.outputs[0], b.inputs['Normal'])
    if name == 'Glow':
        l.new(col.outputs['Color'], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 4
    if name == 'Skin':
        b.inputs['Subsurface Weight'].default_value = 0.2
    return mt


kit.material = material
