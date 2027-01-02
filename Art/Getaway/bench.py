"""Getaway's workbench: Dumpster Dive's (../DumpsterDive/base.py) with a city's materials, and a way to bring in models from the
Model-Storage repository.

A spot (x, y, z) of the city is at (-x, -z, y) here: G() turns one into the other. A model's front looks along -y, its right hand
is at -x. Everything but the ground is drawn by one material (GetawaySolid.shader). What a vertex carries besides its place and normal:
    colour  as picked by eye                                          alpha  how much light gets there (0 dark corner, 1 open)
    uv      metres along and up a wall with windows in it, or         uv2    what it is made of (KINDS), and how much it shines
            a number of its own for what flickers
"""
import json, os, re, sys, glob
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('GETAWAY_WORK', os.path.join(HERE, 'work'))
os.environ['DUMP_WORK'] = WORK
os.makedirs(WORK, exist_ok=True)
sys.path.append(os.path.join(HERE, '..', 'DumpsterDive'))
sys.dont_write_bytecode = True
import base
from base import *

HERE = os.path.dirname(os.path.abspath(__file__))  # base has one too
kit.OUT = base.OUT = OUT = os.path.join(kit.ROOT, 'Assets', 'Resources', 'Getaway')
os.makedirs(OUT, exist_ok=True)

# What GetawaySolid.shader calls each material, and how much it shines unless told otherwise.
KINDS.clear()
KINDS.update({'Plain': (0, 0.35), 'Metal': (1, 0.6), 'Paint': (2, 0.9), 'Rubber': (3, 0.2), 'Glass': (4, 0.95), 'Chrome': (5, 0.95), 'Glow': (6, 0.0), 'Brick': (7, 0.12), 'Stone': (8, 0.18),
              'Concrete': (9, 0.12), 'Wood': (10, 0.15), 'Leaf': (11, 0.3), 'Cloth': (12, 0.06), 'Office': (13, 0.85), 'Flats': (14, 0.15), 'Shop': (15, 0.8), 'Neon': (16, 0.0), 'Red': (17, 0.0), 'Blue': (18, 0.0),
              'Team': (19, 0.0), 'Lamp': (20, 0.0), 'Head': (21, 0.0), 'Tail': (22, 0.0), 'Pane': (23, 0.9), 'Tar': (24, 0.1), 'Grass': (25, 0.1), 'Paving': (26, 0.4), 'Tile': (27, 0.6), 'Beacon': (28, 0.0), 'Mine': (29, 0.9)})
kit.MATERIALS.clear()
kit.MATERIALS.update({k: ('', 0.0, 0.3, 0.0) for k in KINDS})

CITY = json.load(open(os.path.join(HERE, 'city.json')))
STORAGE = os.environ.get('MODEL_STORAGE', os.path.join(kit.ROOT, '..', 'Model-Storage'))

WAYS = ((0, 1), (1, 0), (0, -1), (-1, 0))  # City.Ways: north, east, south, west


def spun(turn):
    """How something that faces `turn` degrees (0 north, 90 east) in the city is turned here."""
    return kit.turn(0, 0, -turn)


def put(x, z, turn=0.0, y=0.0, size=1.0):
    return Matrix.Translation(G(x, y, z)) @ spun(turn) @ kit.scale(size)


def chance(*seed):
    """Something from 0 to 1 that is always the same for the same numbers."""
    v = 0.37
    for s in seed:
        v = math.sin(v * 91.7 + s * 12.9898 + 4.1) * 43758.5453
        v -= math.floor(v)
    return v


def worn(col, spread=0.10, size=0.5, seed=0):
    def paint(v):
        n = rough(v, size, seed)
        return tuple(q * (1 + spread * n) for q in kit.rgb(col))
    return paint


kit.rgb = (lambda plain: lambda h: tuple(h) if not isinstance(h, str) else plain(h))(kit.rgb)


class Piece(base.Piece):
    """m, for any shape: moved by this after it has been made."""
    under = None

    def add(self, bm, mat, col, m=None, *a, **k):
        if self.under is not None:
            m = self.under @ m if m is not None else self.under
        super().add(bm, mat, col, m, *a, **k)

    def _under(self, m, f, a, k):
        was, self.under = self.under, m if self.under is None else self.under @ m
        try: f(*a, **k)
        finally: self.under = was

    def box(self, *a, m=None, **k): super().box(*a, **k) if m is None else self._under(m, super().box, a, k)
    def cyl(self, *a, m=None, **k): super().cyl(*a, **k) if m is None else self._under(m, super().cyl, a, k)
    def ball(self, *a, m=None, **k): super().ball(*a, **k) if m is None else self._under(m, super().ball, a, k)
    def ring(self, *a, m=None, **k): super().ring(*a, **k) if m is None else self._under(m, super().ring, a, k)
    def lathe(self, *a, m=None, **k): super().lathe(*a, **k) if m is None else self._under(m, super().lathe, a, k)

    def face(self, a, b, y0, y1, kind, col, u0=0.0, v0=0.0, **k):
        """A piece of wall that stands on the line from a to b (x, z of the city; the outside is on the right going from a to b), with metres as uv."""
        w = math.hypot(b[0] - a[0], b[1] - a[1])
        self.mesh([G(a[0], y0, a[1]), G(b[0], y0, b[1]), G(b[0], y1, b[1]), G(a[0], y1, a[1])], [(0, 1, 2, 3)], kind, col,
                  uvs=[(u0, v0), (u0 + w, v0), (u0 + w, v0 + y1 - y0), (u0, v0 + y1 - y0)], smooth=0, **k)

    def flat(self, x0, z0, x1, z1, y, kind, col, **k):
        """A piece of floor."""
        self.mesh([G(x0, y, z0), G(x1, y, z0), G(x1, y, z1), G(x0, y, z1)], [(0, 1, 2, 3)], kind, col, uvs=[(x0, z0), (x1, z0), (x1, z1), (x0, z1)], smooth=0, **k)

    def block(self, x, y, z, w, h, d, kind, col, bevel=0.0, m=None, **k):
        """A box by its middle on the floor of it: w along x, h up, d along z."""
        c = G(x, y + h / 2, z)
        self.box(c, (w, d, h), kind, col, bevel=bevel, seg=1 if bevel < 0.05 else 2, m=m, **k)

    def walls(self, x0, z0, x1, z1, y0, y1, kind, col, top=None, topcol=None, cell=1.0, **k):
        """Four walls with metres as uv. The windows start in the middle of every side, so both corners look the same."""
        for a, b in (((x0, z0), (x1, z0)), ((x1, z0), (x1, z1)), ((x1, z1), (x0, z1)), ((x0, z1), (x0, z0))):
            w = math.hypot(b[0] - a[0], b[1] - a[1])
            self.face(a, b, y0, y1, kind, col, u0=-(w / 2) % cell + 64 * cell, **k)
        if top:
            self.flat(x0, z0, x1, z1, y1, top, topcol or col)


def words(p, text, size, m, kind, col, deep=0.06, fine=1, seed=0.0, **k):
    """Letters that stand on the middle of their line, looking along -y."""
    before = {q: len(b['uv']) for q, b in p.bins.items()}
    letters(p, text, size, m, kind, col, deep, fine, **k)
    b = p.bins[(k.get('part') or p.part, kind)]
    for i in range(before.get((k.get('part') or p.part, kind), 0), len(b['uv'])):
        b['uv'][i] = (seed, 1.0)


_letters = {}


def letters(p, text, size, m, kind, col, deep, fine, **k):
    key = (text, fine, round(deep / size, 3))
    if key not in _letters:
        cu = bpy.data.curves.new('t', 'FONT')
        cu.body, cu.size, cu.extrude, cu.resolution_u, cu.align_x, cu.align_y = text, 1.0, deep / size / 2, fine, 'CENTER', 'CENTER'
        ob = bpy.data.objects.new('t', cu); bpy.context.scene.collection.objects.link(ob)
        bpy.context.view_layer.update()
        _letters[key] = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        bpy.data.objects.remove(ob)
    bm = bmesh.new(); bm.from_mesh(_letters[key])
    p.add(bm, kind, col, m @ kit.turn(90) @ kit.scale(size), smooth=30, **k)


# ---------------------------------------------------------------- models from the storage repository

_colours = {}


def colour(folder, name):
    """What a material of the storage repository looks like, from its .mat file."""
    name = re.sub(r'\.\d+$', '', name)
    key = (folder, name)
    if key not in _colours:
        f = os.path.join(folder, 'Materials', name + '.mat')
        found = [f] if os.path.exists(f) else glob.glob(os.path.join(glob.escape(folder), 'Materials', glob.escape(name) + '*.mat'))
        got = None
        if found:
            s = open(found[0]).read()
            m = re.search(r'_BaseColor: \{r: ([\d.e-]+), g: ([\d.e-]+), b: ([\d.e-]+)', s) or re.search(r'_Color: \{r: ([\d.e-]+), g: ([\d.e-]+), b: ([\d.e-]+)', s)
            got = tuple(min(1.0, float(x)) for x in m.groups()) if m else None
        _colours[key] = got or (0.55, 0.55, 0.55)
    return _colours[key]


def stored(p, path, look, m=None, thin=1.0, sort=None, skip=(), stand=True, size=1.0, cuts=(), panel=None, ids=None):
    """Puts a model of the storage repository into p. look(material, colour): what it becomes here, as (kind, colour) or (kind, colour, gloss), or None to
    leave it out. sort(middle, material): which part a loose piece of it belongs to, or None to leave it out. stand: on the middle of its feet.
    cuts, panel: cuts the paint along planes (axis, where), and panel(middle of a face) says what colour it then is, or None for the usual one.
    ids: a kind whose loose pieces each get a number of their own as uv."""
    name = path.split('/')[-1]
    folder = os.path.join(STORAGE, 'Assets', 'Models', *path.split('/'))
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(folder, name + '.fbx'))
    bpy.context.view_layer.update()
    new = [o for o in bpy.data.objects if o not in before]
    meshes = [o for o in new if o.type == 'MESH' and not any(o.name.startswith(s) for s in skip)]
    pts = [o.matrix_world @ v.co for o in meshes for v in o.data.vertices]
    lo, hi = Vector(map(min, zip(*pts))), Vector(map(max, zip(*pts)))
    rest = kit.scale(size) @ (Matrix.Translation((-(lo.x + hi.x) / 2, -(lo.y + hi.y) / 2, -lo.z)) if stand else Matrix.Identity(4))
    if thin < 1:
        for o in meshes:
            d = o.modifiers.new('thin', 'DECIMATE'); d.ratio = thin
        bpy.context.view_layer.update()
        dg = bpy.context.evaluated_depsgraph_get()
        for o in meshes:
            me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg); o.modifiers.clear(); o.data = me
    for o in meshes:
        w = rest @ o.matrix_world
        flip = w.determinant() < 0
        me = o.data
        co = [w @ v.co for v in me.vertices]
        # Loose pieces of it, by what hangs together.
        up = list(range(len(co)))

        def top(i):
            while up[i] != i:
                up[i] = up[up[i]]; i = up[i]
            return i
        if sort or ids:
            near = {}
            for i, c in enumerate(co):
                k = (round(c.x, 3), round(c.y, 3), round(c.z, 3))
                if k in near: up[top(i)] = top(near[k])
                near[k] = i
            for q in me.polygons:
                a = top(q.vertices[0])
                for i in q.vertices[1:]: up[top(i)] = a
            boxes = {}
            for i, c in enumerate(co):
                b = boxes.setdefault(top(i), [c.copy(), c.copy()])
                b[0] = Vector(map(min, b[0], c)); b[1] = Vector(map(max, b[1], c))
        groups = {}
        for q in me.polygons:
            mt = me.materials[q.material_index].name if me.materials and me.materials[q.material_index] else ''
            mt = re.sub(r'\.\d+$', '', mt)
            made = look(mt, colour(folder, mt))
            if made is None:
                continue
            part = p.part
            if sort:
                b = boxes[top(q.vertices[0])]
                part = sort((b[0] + b[1]) / 2, mt, b[1] - b[0])
                if part is None:
                    continue
            groups.setdefault((part, made, top(q.vertices[0]) if ids == made[0] else -1), []).append(q)
        for (part, made, one), faces in groups.items():
            bm = bmesh.new()
            at_ = {}
            for q in faces:
                vs = []
                for i in q.vertices:
                    if i not in at_: at_[i] = bm.verts.new(co[i])
                    vs.append(at_[i])
                if len(set(vs)) < 3: continue
                try: bm.faces.new(list(reversed(vs)) if flip else vs)
                except ValueError: pass
            bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0004)
            shine = made[2] if len(made) > 2 else None
            if panel and made[0] in ('Paint', 'Mine'):
                for axis, where in cuts:
                    n = Vector((axis == 0, axis == 1, axis == 2))
                    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=n * where, plane_no=n, dist=0.002)
                other = {}
                for f in bm.faces:
                    c = panel(f.calc_center_median(), f.normal)
                    if c: other.setdefault(c, []).append(f)
                for c, fs in other.items():
                    b2 = bmesh.new(); new_ = {}
                    for f in fs:
                        b2.faces.new([new_.setdefault(v, None) or new_.__setitem__(v, b2.verts.new(v.co)) or new_[v] for v in f.verts])
                    p.add(b2, made[0], c, m, smooth=38, part=part, gloss=shine)
                bmesh.ops.delete(bm, geom=[f for fs in other.values() for f in fs], context='FACES')
            before_ = len(p.bins.get((part, made[0]), {'uv': []})['uv'])
            p.add(bm, made[0], made[1], m, smooth=38, part=part, gloss=shine)
            if one >= 0:
                uv = p.bins[(part, made[0])]['uv']
                for i in range(before_, len(uv)): uv[i] = (round(chance(one, len(co)), 4), 0.0)
    for o in new:
        bpy.data.objects.remove(o)
    return p


def by_name(mt, col):
    """For the models whose materials are named after what they are and their colour (Paint 2F4F8C)."""
    w = mt.split()
    hexed = [x for x in w if len(x) == 6 and all(ch in '0123456789ABCDEF' for ch in x)]
    c = '#' + hexed[0].lower() if hexed else col
    kind = {'Paint': 'Plain', 'Metal': 'Metal', 'Metallic': 'Metal', 'Glow': 'Glow', 'Glass': 'Glass', 'Wood': 'Wood', 'Planks': 'Wood', 'Bark': 'Wood', 'Shingles': 'Wood', 'Leaves': 'Leaf', 'Fabric': 'Cloth',
            'Bricks': 'Brick', 'Stone': 'Stone', 'Concrete': 'Concrete', 'Water': 'Glass', 'Checker': 'Plain'}.get(w[0] if w else '', 'Plain')
    return kind, c


# ---------------------------------------------------------------- pictures, and out to the game

PREVIEW = {'Metal': (0.8, 0.35), 'Paint': (0.0, 0.12), 'Chrome': (1.0, 0.08), 'Glass': (0.0, 0.05), 'Office': (0.2, 0.1), 'Shop': (0.0, 0.1), 'Pane': (0.0, 0.1), 'Mine': (0.0, 0.12)}
SHINES = {'Glow': None, 'Neon': None, 'Shop': (1.0, 0.75, 0.4), 'Red': (1, 0.05, 0.05), 'Blue': (0.05, 0.2, 1), 'Team': (1.0, 0.3, 0.05), 'Lamp': (1.0, 0.75, 0.45), 'Head': (1, 0.95, 0.8), 'Tail': (0.8, 0.02, 0.02), 'Beacon': (1, 0.05, 0.03)}


def material(name):
    """Something like GetawaySolid.shader, for pictures only."""
    mt = bpy.data.materials.get(name)
    if mt:
        return mt
    mt = bpy.data.materials.new(name)
    mt.use_nodes = True
    n, l = mt.node_tree.nodes, mt.node_tree.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    col = n.new('ShaderNodeVertexColor'); col.layer_name = 'Col'
    shade = n.new('ShaderNodeVectorMath'); shade.operation = 'SCALE'; l.new(col.outputs['Color'], shade.inputs[0])
    dark = n.new('ShaderNodeMapRange'); dark.inputs['To Min'].default_value = 0.2; l.new(col.outputs['Alpha'], dark.inputs[0]); l.new(dark.outputs[0], shade.inputs['Scale'])
    l.new(shade.outputs[0], b.inputs['Base Color'])
    metal, rough_ = PREVIEW.get(name, (0.0, 0.8))
    b.inputs['Metallic'].default_value = metal; b.inputs['Roughness'].default_value = rough_
    if name in SHINES:
        if SHINES[name]: b.inputs['Emission Color'].default_value = (*SHINES[name], 1)
        else: l.new(col.outputs['Color'], b.inputs['Emission Color'])
        b.inputs['Emission Strength'].default_value = 1.5 if name != 'Shop' else 0.8
    return mt


kit.material = base.material = material


def show(p, name, view=(0.7, -1, 0.45), size=(700, 560), samples=10, **k):
    """A quick picture of one model in the work folder."""
    obs = p.objects(show=True)[1]
    kit.picture(os.path.join(WORK, name + '.png'), obs, size=size, view=view, samples=samples, world=k.pop('world', 0.9), **k)
    for o in obs:
        bpy.data.objects.remove(o)


def send(name, *models):
    """Into Resources/Getaway. Every part of every model is a mesh with its own name. The game looks them up by it, and Blender puts a number behind a name that is taken: so nothing else may have it."""
    root = bpy.data.objects.new(name + ' file', None)
    bpy.context.scene.collection.objects.link(root)
    obs = [root]
    for p in models:
        for o in p.objects(parent=False)[1]:
            o.parent = root
            obs.append(o)
    assert not [o.name for o in obs if '.' in o.name], 'two parts of the same name'
    kit.export(name, obs)
    print(name, sum(p.faces() for p in models), 'faces,', round(os.path.getsize(os.path.join(OUT, name + '.fbx')) / 1e6, 2), 'MB', flush=True)
