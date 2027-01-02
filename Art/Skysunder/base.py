"""Skysunder's workbench: Heist's (../Heist/kit.py) with what armour and rock need on top.

Same axes: z is up, a model's front looks along -y, its left hand is at +x. Unity shows that with the front along +z and the
right hand at +x. A spot (x, z) in the game is at (-x, -z) here.

Colours are not colours here. A fighter changes its colours with every form, so each vertex says which paint it takes:
    red    which of the four paints (see Slot)          green  how light or dark, 0.5 = as it is
    blue   up to 0.6: how many cracks or veins run over it; from there to 1: it shines by itself
    alpha  how polished it is
The paints are in FORMS below, for the pictures made here, and in SunderLook.cs for the game: change both.
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('SUNDER_WORK', os.path.join(HERE, 'work'))
os.environ['HEIST_WORK'] = WORK
sys.path.append(os.path.join(HERE, '..', 'Heist'))
sys.dont_write_bytecode = True
import kit
from kit import bpy, bmesh, math, np, Matrix, Vector, at
from mathutils.bvhtree import BVHTree

kit.OUT = OUT = os.path.join(os.path.dirname(kit.OUT), 'Skysunder')
os.makedirs(OUT, exist_ok=True)
kit.MATERIALS.update({'Shell': ('', 0.0, 0.5, 0.0), 'Rock': ('', 0.0, 0.3, 0.0)})

PLATE, TRIM, UNDER, ACCENT = range(4)  # the four paints

# plate, trim, under, accent, and what shines out of the cracks. One row for each form.
FORMS = {
    'Kiln': (('#f4742a', '#a5281f', '#41374a', '#ffc53d', '#ffa01f'), ('#ee4f22', '#7d1a24', '#392f43', '#ffc22e', '#ff8a14'), ('#8d9cb8', '#c23a1f', '#322d41', '#f2f5fb', '#ff7a1c'),
             ('#3b3150', '#8a1430', '#221c30', '#ff4a2a', '#ff3a1c'), ('#fff0d2', '#d8912c', '#54372c', '#ffc53a', '#ffcf5a')),
    'Tarn': (('#25c4bd', '#f1fbf6', '#27497e', '#ffcb52', '#8dfff0'), ('#1f95e0', '#eef8ff', '#243a78', '#ffcb4a', '#6cecff'), ('#a9e2ff', '#3f8fdc', '#2b3f85', '#f4fbff', '#a5ecff'),
             ('#4058d8', '#b9c9ff', '#221f5c', '#ffd75a', '#a9c8ff'), ('#0f6f78', '#54f0cf', '#12253e', '#8bffe6', '#6cffe0')),
}


def paint(slot, shade=1.0, glow=0.0):
    return ((slot + 0.5) / 4, min(1.0, shade * 0.5), glow)


LIT = 1.0


class Piece(kit.Model):
    """A model whose shapes take (slot, shade, glow, polish) for a colour."""

    def add(self, bm, mat, col, m=None, smooth=40, **k):
        slot, shade, glow, polish = (tuple(col) + (1.0, 0.0, 0.45)[len(col) - 1:])[:4]
        k['alpha'] = polish
        super().add(bm, 'Shell', paint(slot, shade, glow), m, smooth, **k)

    def plate(self, c, r, col, keep=(), thick=0.022, rot=(0, 0, 0), seg=30, bevel=0.007, facets=None, m=None, **k):
        """A piece of armour: the part of an egg's shell that lies on the near side of every plane in keep, ((point), (normal)),
        both measured from the middle of the egg before it is turned."""
        bm = bmesh.new()
        if facets:
            bmesh.ops.create_icosphere(bm, subdivisions=facets, radius=1)
        else:
            bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=seg * 2 // 3, radius=1)
        bmesh.ops.scale(bm, vec=r if isinstance(r, (tuple, list)) else (r, r, r), verts=bm.verts)
        for p, n in keep:
            bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=p, plane_no=n, clear_outer=True)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.002)
        if not bm.faces:
            bm.free(); return
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=thick)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        if bevel:
            rim = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > 1.0]
            bmesh.ops.bevel(bm, geom=rim, offset=min(bevel, thick * 0.45), segments=2, affect='EDGES', profile=0.5)
        self.add(bm, None, col, (m or Matrix.Identity(4)) @ at(c, rot), smooth=k.pop('smooth', 1 if facets else 42), **k)

    def shard(self, a, b, r, col, sides=5, at_=0.35, flat=0.6, turn=0.0, seed=0, m=None, **k):
        """A splinter from a to b, thickest a third of the way along."""
        a, b = Vector(a), Vector(b)
        d = b - a
        q = Matrix.Translation(a) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4()
        rnd = np.random.RandomState(seed + 1)
        bm = bmesh.new()
        low, tip = bm.verts.new((0, 0, 0)), bm.verts.new((0, 0, d.length))
        ring = []
        for i in range(sides):
            t = turn + 2 * math.pi * i / sides
            w = r * rnd.uniform(0.8, 1.15)
            ring.append(bm.verts.new((math.cos(t) * w, math.sin(t) * w * flat, d.length * at_ * rnd.uniform(0.8, 1.2))))
        for i in range(sides):
            bm.faces.new((low, ring[(i + 1) % sides], ring[i])); bm.faces.new((tip, ring[i], ring[(i + 1) % sides]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        self.add(bm, None, col, (m or Matrix.Identity(4)) @ q, smooth=1, **k)

    def fin(self, spine, edge, col, thick=0.012, ribs=None, m=None):
        """A sail stretched between two rows of points of the same length."""
        bm = bmesh.new()
        a = [bm.verts.new(p) for p in spine]
        b = [bm.verts.new(p) for p in edge]
        mid = [bm.verts.new((Vector(p) + Vector(q)) / 2) for p, q in zip(spine, edge)]
        for i in range(len(a) - 1):
            bm.faces.new((a[i], a[i + 1], mid[i + 1], mid[i])); bm.faces.new((mid[i], mid[i + 1], b[i + 1], b[i]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=thick)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        self.add(bm, None, col, m, smooth=30)
        if ribs:
            for p, q in list(zip(spine, edge))[::ribs[1]]:
                self.tube([p, (Vector(p) + Vector(q)) / 2, q], [ribs[0], ribs[0] * 0.8, ribs[0] * 0.3], None, ribs[2], seg=6, m=m)

    def both(self, make):
        """make(side) once as it is, on the left, and once mirrored, on the right."""
        was, part = self.place, self.part
        make('L')
        self.place = was @ kit.scale(-1, 1, 1)
        make('R')
        self.place, self.part = was, part

    def hollow(self, rest, strong=0.62, reach=0.55, rays=28):
        """Darkens what is tucked away. rest: where each part's joint is when the fighter stands still."""
        def spot(part):
            return Vector(rest.get(part.split('-')[0], (0, 0, 0)))
        verts, faces = [], []
        for (part, _), b in self.bins.items():
            if '-' in part or part == 'Orbit':
                continue
            base, o = len(verts), spot(part)
            verts += [Vector(v) + o for v in b['v']]
            faces += [[i + base for i in f] for f in b['f']]
        tree = BVHTree.FromPolygons(verts, faces)
        rnd = np.random.RandomState(4)
        ways = rnd.normal(size=(rays, 3)); ways /= np.linalg.norm(ways, axis=1)[:, None]
        ways = [Vector(w) for w in ways]
        for (part, _), b in self.bins.items():
            if part.startswith('Orbit'):
                continue
            o = spot(part)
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
                if w.length < 1e-12:
                    seen.append(1.0); continue
                w = w.normalized(); p = Vector(v) + o + w * 0.006
                lost = total = 0.0
                for d in ways:
                    k = d.dot(w)
                    if k < 0:
                        d, k = -d, -k
                    total += k
                    hit = tree.ray_cast(p, d, reach)
                    if hit[0] is not None:
                        lost += k * (1 - hit[3] / reach)
                seen.append(1 - strong * min(1.0, 1.5 * lost / max(total, 1e-6)))
            i = 0
            for f in b['f']:
                for j in f:
                    c = b['c'][i]
                    b['c'][i] = (c[0], c[1] * seen[j], c[2], c[3])
                    i += 1


# ---------------------------------------------------------------- how it looks in Blender

now = ['Kiln', 0]


def lin(h):
    return tuple(v ** 2.2 for v in kit.rgb(h)) + (1,)


def shell():
    """The same idea as SunderBody.shader, in Blender's nodes: for pictures only."""
    kind, form = now
    name = f'Shell {kind} {form}'
    m = bpy.data.materials.get(name)
    if m:
        return m
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree; n, l = nt.nodes, nt.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    col = n.new('ShaderNodeVertexColor'); col.layer_name = 'Raw'
    sep = n.new('ShaderNodeSeparateColor'); l.new(col.outputs['Color'], sep.inputs[0])
    ramp = n.new('ShaderNodeValToRGB'); ramp.color_ramp.interpolation = 'CONSTANT'
    e = ramp.color_ramp.elements
    e[0].position, e[1].position = 0.0, 0.25
    e.new(0.5); e.new(0.75)
    for x, h in zip(e, FORMS[kind][form][:4]):
        x.color = lin(h)
    l.new(sep.outputs[0], ramp.inputs[0])
    dark = n.new('ShaderNodeMath'); dark.operation = 'MULTIPLY'; dark.inputs[1].default_value = 2; l.new(sep.outputs[1], dark.inputs[0])
    mul = n.new('ShaderNodeVectorMath'); mul.operation = 'SCALE'; l.new(ramp.outputs[0], mul.inputs[0]); l.new(dark.outputs[0], mul.inputs['Scale'])
    l.new(mul.outputs[0], b.inputs['Base Color'])
    rough = n.new('ShaderNodeMath'); rough.operation = 'SUBTRACT'; rough.inputs[0].default_value = 1.0; l.new(col.outputs['Alpha'], rough.inputs[1])
    l.new(rough.outputs[0], b.inputs['Roughness'])
    # cracks: where two cells meet
    v = n.new('ShaderNodeTexVoronoi'); v.feature = 'DISTANCE_TO_EDGE'; v.inputs['Scale'].default_value = 7.0 if kind == 'Kiln' else 11.0
    tc = n.new('ShaderNodeTexCoord'); l.new(tc.outputs['Object'], v.inputs['Vector'])
    line = n.new('ShaderNodeMapRange'); line.inputs[1].default_value = 0.0; line.inputs[2].default_value = 0.035; line.inputs[3].default_value = 1.0; line.inputs[4].default_value = 0.0
    l.new(v.outputs['Distance'], line.inputs[0])
    amount = n.new('ShaderNodeMath'); amount.operation = 'MULTIPLY'; l.new(line.outputs[0], amount.inputs[0]); l.new(sep.outputs[2], amount.inputs[1])
    heat = n.new('ShaderNodeMath'); heat.operation = 'MULTIPLY'; heat.inputs[1].default_value = (0.15, 1.4, 2.4, 3.2, 2.2)[form]; l.new(amount.outputs[0], heat.inputs[0])
    solid = n.new('ShaderNodeMapRange'); solid.inputs[1].default_value = 0.6; solid.inputs[2].default_value = 1.0; solid.inputs[3].default_value = 0; solid.inputs[4].default_value = (2.0, 3.5, 4.5, 5.5, 6.0)[form]
    l.new(sep.outputs[2], solid.inputs[0])
    both = n.new('ShaderNodeMath'); both.operation = 'ADD'; l.new(heat.outputs[0], both.inputs[0]); l.new(solid.outputs[0], both.inputs[1])
    b.inputs['Emission Color'].default_value = lin(FORMS[kind][form][4])
    l.new(both.outputs[0], b.inputs['Emission Strength'])
    return m


def rock():
    m = bpy.data.materials.get('Rock')
    if m:
        return m
    m = bpy.data.materials.new('Rock')
    m.use_nodes = True
    b = [x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'][0]
    col = m.node_tree.nodes.new('ShaderNodeVertexColor'); col.layer_name = 'Col'
    m.node_tree.links.new(col.outputs['Color'], b.inputs['Base Color'])
    b.inputs['Roughness'].default_value = 0.7
    return m


plain = kit.material
kit.material = lambda name: shell() if name == 'Shell' else rock() if name == 'Rock' else plain(name)

_build = kit.build


def build(name, b, mat):
    ob = _build(name, b, mat)
    # The same numbers once more, but not taken for a colour, for the nodes above.
    raw = ob.data.color_attributes.new('Raw', 'FLOAT_COLOR', 'CORNER')
    raw.data.foreach_set('color', np.array(b['c'], dtype=np.float32).ravel())
    return ob


kit.build = build
