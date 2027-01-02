"""Claim Jumpers' workbench: Heist's (../Heist/kit.py) and a way to fetch models from the Model-Storage repository, which the
astronauts, their tools, the ore and much of the ships are made from.

Same axes: z is up, a model's front looks along -y, its left hand is at +x. Unity shows that with the front along +z.

Vertex colours are the paint itself, their alpha how it shines: see finish(). The texture coordinates aren't any: u says what a face
is (SLOTS), v how open it is to the light. ClaimLook.cs and Claim.cginc go by the same numbers.
"""
import os, re, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('CLAIM_WORK', os.path.join(HERE, 'work'))
# A checkout of github.com/AleonSC/Model-Storage, with its large files.
STORE = os.environ.get('MODEL_STORAGE', os.path.join(HERE, '..', '..', '..', 'model-storage')) + '/Assets/Models/'
os.environ['HEIST_WORK'] = WORK
sys.path.append(os.path.join(HERE, '..', 'Heist'))
sys.dont_write_bytecode = True
import kit
from kit import bpy, bmesh, math, np, Matrix, Vector, at, turn, move, scale, rgb, shade
from mathutils.bvhtree import BVHTree

kit.OUT = OUT = os.path.join(os.path.dirname(kit.OUT), 'ClaimJumpers')
os.makedirs(OUT, exist_ok=True); os.makedirs(WORK, exist_ok=True)
kit.MATERIALS.update({'Skin': ('', 1.0, 0.5, 0.0)})

# plain paint; the player's colour; shines by itself; shines in the player's colour; the visor; the gauge on a silo (alpha: how
# full it has to be); crystal; the inside of an intake or a jet; the edge of the hatch, which gets hot; metal in the rock, which
# glimmers so that it can be found
SLOTS = dict(plain=0, team=1, glow=2, teamglow=3, visor=4, gauge=5, crystal=6, mouth=7, hot=8, ore=9)


def finish(smooth, metal=False): return (0.51 if metal else 0.0) + 0.48 * smooth


MATT, CLOTH, SATIN, GLOSS, STEEL, ALLOY, CHROME = finish(0.08), finish(0.2), finish(0.5), finish(0.8), finish(0.5, True), finish(0.68, True), finish(0.88, True)
WHITE, GREY, DARK, INK, FOIL, YELLOW = '#e6e8ea', '#8a939c', '#3a3f46', '#17191d', '#d99a3c', '#f2b51f'


class Model(kit.Model):
    """col: a colour, or (colour, finish). slot: what the faces are."""
    slot = 'plain'

    def add(self, bm, mat, col, m=None, smooth=40, alpha=None, slot=None, **k):
        if isinstance(col, tuple) and len(col) == 2: col, alpha = col
        b = self.bins.get((k.get('part') or self.part, 'Skin')); before = len(b['uv']) if b else 0
        k.pop('uv', None)
        super().add(bm, 'Skin', col, m, smooth, alpha=SATIN if alpha is None else alpha, **k)
        b = self.bins[(k.get('part') or self.part, 'Skin')]
        what = (SLOTS[slot or self.slot] + 0.5) / 16
        for i in range(before, len(b['uv'])): b['uv'][i] = (what, 1.0)

    def shade_corners(self, reach=2.0, strong=0.85, rays=40, others=()):
        """Darkens what is tucked away, corner by corner."""
        verts, faces = [], []
        for b in list(self.bins.values()) + [b for o in others for b in o.bins.values()]:
            base = len(verts); verts.extend(b['v']); faces.extend([i + base for i in f] for f in b['f'])
        tree = BVHTree.FromPolygons(verts, faces)
        dirs = [Vector((math.sqrt((i + .5) / rays) * math.cos(i * 2.39996), math.sqrt((i + .5) / rays) * math.sin(i * 2.39996), math.sqrt(1 - (i + .5) / rays))) for i in range(rays)]
        for b in self.bins.values():
            i, seen = 0, {}
            for f in b['f']:
                p = [Vector(b['v'][j]) for j in f]
                n = sum(((p[k] - p[0]).cross(p[k + 1] - p[0]) for k in range(1, len(p) - 1)), Vector())
                n = n.normalized() if n.length > 1e-12 else Vector((0, 0, 1))
                q = n.to_track_quat('Z', 'Y')
                for j, c in zip(f, p):
                    key = (j, round(n.x, 1), round(n.y, 1), round(n.z, 1))
                    if key not in seen:
                        o, dark = c + n * 0.01 * reach, 0.0
                        for d in dirs:
                            hit = tree.ray_cast(o, q @ d, reach)
                            if hit[0]: dark += 1 - hit[3] / reach
                        seen[key] = 1 - strong * dark / rays
                    b['uv'][i] = (b['uv'][i][0], seen[key]); i += 1


def fetch(path, look, only=None, keep=None, faces=None, m=None, smooth=40, name=None):
    """A model from the store, such as 'Custom Story Maker/Ray gun', as a Model.
    look(material, colour, alpha): (colour, finish[, slot]) for a face, or None to leave it out. only(low, high): which loose pieces to keep.
    keep: names of the objects to take. faces: no more triangles than about this many."""
    out = Model(name or path.split('/')[-1])
    file = os.path.join(STORE, path, 'Source~', path.split('/')[-1] + '.blend')
    if os.path.exists(file):
        with bpy.data.libraries.load(file) as (src, dst): dst.objects = src.objects
        got = [o for o in dst.objects if o]
        for o in got: bpy.context.scene.collection.objects.link(o)
    else:
        was = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(STORE, path, path.split('/')[-1] + '.fbx')); got = [o for o in bpy.data.objects if o not in was]
    bpy.context.view_layer.update()
    for o in got:
        if o.type != 'MESH' or o.hide_render or keep and re.sub(r'\.\d+$', '', o.name) not in keep: continue
        if faces: d = o.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, faces / max(1, sum(len(p.vertices) - 2 for p in o.data.polygons)))
        dg = bpy.context.evaluated_depsgraph_get(); dg.update()
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg)
        bm = bmesh.new(); bm.from_mesh(me); bm.transform(o.matrix_world)
        if o.matrix_world.determinant() < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
        if only:
            seen, drop = set(), []
            for v in bm.verts:
                if v in seen: continue
                stack, piece = [v], []; seen.add(v)
                while stack:
                    x = stack.pop(); piece.append(x)
                    for y in (e.other_vert(x) for e in x.link_edges):
                        if y not in seen: seen.add(y); stack.append(y)
                lo = Vector([min(p.co[i] for p in piece) for i in range(3)]); hi = Vector([max(p.co[i] for p in piece) for i in range(3)])
                if not only(lo, hi): drop += piece
            bmesh.ops.delete(bm, geom=drop, context='VERTS')
        paint = bm.loops.layers.float_color.active or bm.loops.layers.color.active
        kinds = {}
        for f in bm.faces:
            mat = me.materials[f.material_index].name if me.materials else ''
            hexed = re.search(r'([0-9A-F]{6})', mat)
            c = f.loops[0][paint] if paint else None
            col = tuple(min(1, max(0, x)) for x in c[:3]) if c else rgb(hexed[1]) if hexed else (0.8, 0.8, 0.8)
            if c and bm.loops.layers.float_color.active: col = tuple(1.055 * x ** (1 / 2.4) - 0.055 if x > 0.0031308 else 12.92 * x for x in col)
            kinds.setdefault(look(mat, col, c[3] if c else 1.0), set()).add(f.index)
        bm.faces.index_update()
        for want, which in kinds.items():
            if want is None: continue
            part = bm.copy(); part.faces.ensure_lookup_table()
            bmesh.ops.delete(part, geom=[f for f in part.faces if f.index not in which], context='FACES')
            out.add(part, 'Skin', (want[0], want[1]), m, smooth, slot=want[2] if len(want) > 2 else None)
        bm.free(); bpy.data.meshes.remove(me)
    for o in got: bpy.data.objects.remove(o)
    return out


def near(a, b, off=0.12): return max(abs(x - y) for x, y in zip(a, rgb(b) if isinstance(b, str) else b)) < off


# ---------------------------------------------------------------- as Blender shows it

TEAM = {'red': '#ff4a3d', 'blue': '#3fa2ff'}


def material(name, team='red'):
    """The same look as the game's shader, near enough, for whoever is modelling and for the menu's picture."""
    m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials.new(name); m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    if name.endswith(('Blue', 'blue')): team = 'blue'
    col = n.new('ShaderNodeVertexColor'); col.layer_name = 'Col'
    uv = n.new('ShaderNodeUVMap'); uv.uv_map = 'UVMap'; split = n.new('ShaderNodeSeparateXYZ'); l.new(uv.outputs[0], split.inputs[0])

    def sums(op, a, v, w=None):
        x = n.new('ShaderNodeMath'); x.operation = op
        for i, q in enumerate((a, v, w)):
            if q is None: continue
            if isinstance(q, (int, float)): x.inputs[i].default_value = q
            else: l.new(q, x.inputs[i])
        return x.outputs[0]

    def blend(t, a, c, how='MIX'):
        x = n.new('ShaderNodeMix'); x.data_type, x.blend_type = 'RGBA', how
        for i, q in zip(('Factor', 'A', 'B'), (t, a, c)):
            if isinstance(q, tuple): x.inputs[i].default_value = q
            elif isinstance(q, (int, float)): x.inputs[i].default_value = q
            else: l.new(q, x.inputs[i])
        return x.outputs['Result']
    slot = sums('FLOOR', sums('MULTIPLY', split.outputs[0], 16), 0)
    def is_(k): return sums('COMPARE', slot, SLOTS[k], 0.1)
    lin = tuple(((c + 0.055) / 1.055) ** 2.4 if c > 0.04 else c / 12.92 for c in rgb(TEAM[team])) + (1,)
    teamed = sums('MAXIMUM', is_('team'), is_('teamglow'))
    paint = blend(teamed, col.outputs['Color'], blend(1.0, col.outputs['Color'], lin, 'MULTIPLY'))
    paint = blend(is_('visor'), paint, (0.45, 0.22, 0.05, 1))
    metal = sums('GREATER_THAN', col.outputs['Alpha'], 0.5)
    shine = sums('DIVIDE', sums('SUBTRACT', col.outputs['Alpha'], sums('MULTIPLY', metal, 0.51)), 0.48)
    glow = sums('MAXIMUM', sums('MAXIMUM', is_('glow'), is_('teamglow')), sums('MAXIMUM', is_('gauge'), sums('ADD', sums('MULTIPLY', is_('crystal'), 0.16), sums('MULTIPLY', is_('ore'), 0.03))))
    dark = blend(1.0, paint, split.outputs[1], 'MULTIPLY')
    l.new(dark, b.inputs['Base Color'])
    l.new(sums('MAXIMUM', metal, is_('visor')), b.inputs['Metallic'])
    l.new(sums('SUBTRACT', 1.0, sums('MAXIMUM', shine, sums('MULTIPLY', is_('visor'), 0.93))), b.inputs['Roughness'])
    l.new(paint, b.inputs['Emission Color']); l.new(sums('MULTIPLY', glow, 6.0), b.inputs['Emission Strength'])
    return m


kit.material = material


def save(model, extra=None):
    """Out to Unity."""
    root, made = model.objects()
    if extra: extra(made)
    kit.export(model.name, [root] + made)
    print(model.name, model.faces(), 'triangles', os.path.getsize(os.path.join(OUT, model.name + '.fbx')) >> 10, 'KB', flush=True)
    return root, made
