"""You're Welcome's workbench: Taken's (../Taken/yard.py), which can bring in models from the Model-Storage repository, with other
materials.

A spot (x, y, z) of the garden is at (-x, -z, y) here: G() turns one into the other. A model's front looks along -y, its right hand
is at -x. One material does for everything (CatsSolid.shader). What a vertex carries besides its place and normal:
    colour  as picked by eye                         alpha  how much light gets there (0 dark corner, 1 open)
    uv      x: how much it sways, y: spare           uv2    what it is made of (KINDS), and how much it shines
"""
import json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('CATS_WORK', os.path.join(HERE, 'work'))
os.environ['TAKEN_WORK'] = WORK
sys.path.append(os.path.join(HERE, '..', 'Taken'))
sys.dont_write_bytecode = True
import yard
from yard import *

HERE = os.path.dirname(os.path.abspath(__file__))  # yard has one too
kit.OUT = yard.base.OUT = OUT = os.path.join(kit.ROOT, 'Assets', 'Resources', 'YoureWelcome')
os.makedirs(OUT, exist_ok=True)

# What CatsSolid.shader calls each material, and how much it shines unless told otherwise.
KINDS.clear()
KINDS.update({'Plain': (0, 0.35), 'Metal': (1, 0.6), 'Paint': (2, 0.3), 'Wood': (3, 0.15), 'Glow': (4, 0.0), 'Cloth': (5, 0.05), 'Skin': (6, 0.35), 'Fur': (7, 0.12),
              'Glass': (8, 0.92), 'Eye': (9, 0.95), 'Stone': (10, 0.12), 'Earth': (11, 0.05), 'Leaf': (12, 0.25), 'Check': (13, 0.05), 'Clay': (14, 0.15), 'Wing': (15, 0.3), 'Scale': (16, 0.8), 'Team': (17, 0.45)})
kit.MATERIALS.clear()
kit.MATERIALS.update({k: ('', 0.0, 0.3, 0.0) for k in KINDS})
yard.WORDS = (('Planks', 'Wood'), ('Wood', 'Wood'), ('Bark', 'Wood'), ('Shingles', 'Clay'), ('Metal', 'Metal'), ('Paint', 'Paint'), ('Fabric', 'Cloth'), ('Checker', 'Check'), ('Carpet', 'Cloth'), ('Glow', 'Glow'),
              ('Glass', 'Glass'), ('Water', 'Glass'), ('Cobblestone', 'Stone'), ('Stone', 'Stone'), ('Bricks', 'Clay'), ('Dirt', 'Earth'), ('Leaves', 'Leaf'), ('Plaster', 'Paint'), ('Tiles', 'Stone'), ('Concrete', 'Stone'))

PLAN = json.load(open(os.path.join(HERE, 'garden.json')))
GRASS, GRASS_DRY, SOIL, WHITE, TIMBER, TIMBER_DARK, CLAY = '#6f8f3c', '#a49a4e', '#5b4433', '#e9e4d6', '#a88358', '#6e5138', '#b5694a'
CLAPBOARD, ROOF, SHED_RED = '#d9d3bf', '#7d5447', '#a34a38'


def leaf(p, mat, col, at, way, up, long, wide, both=False, sway=1.0, **k):
    """One leaf as two triangles, bent along its middle: from at, along way, its face towards up."""
    at, way, up = Vector(at), Vector(way).normalized(), Vector(up)
    side = way.cross(up)
    side = side.normalized() if side.length > 1e-4 else Vector((1, 0, 0))
    up = side.cross(way)
    mid = at + way * long * 0.45 + up * wide * 0.12
    vs = [G(*at), G(*(mid + side * wide / 2)), G(*(at + way * long)), G(*(mid - side * wide / 2))]
    fs = [(0, 1, 2, 3)]
    p.mesh(vs, fs + ([(3, 2, 1, 0)] if both else []), mat, col, smooth=0, **k)


def leaves(p, lumps, count, cols, size=0.16, seed=0, inside=0.5, mat='Leaf', under=0.35, deep=0.42):
    """Leaves all over a few lumps, (middle, radii) in the game's axes, and something dark inside to look at between them. Their normals
    are those of the lumps, so that the light falls on them as on one soft thing."""
    rnd = np.random.RandomState(seed + 17)
    vs, fs, cs, ns = [], [], [], []
    area = [r[0] * r[1] + r[1] * r[2] + r[0] * r[2] for _, r in lumps]
    for (c, r), a in zip(lumps, area):
        if inside:
            p.ball(G(*c), (r[0] * inside * 1.55, r[2] * inside * 1.55, r[1] * inside * 1.55), mat, kit.shade(cols[0], deep), seg=9)
        n = int(count * a / sum(area))
        for _ in range(n):
            d = rnd.normal(size=3); d /= np.linalg.norm(d)
            if d[1] < -under and rnd.rand() < 0.7:
                d[1] = -d[1]
            q = np.array(c) + d * np.array(r) * rnd.uniform(0.78, 1.04)
            if any(((q - np.array(c2)) / np.array(r2) @ ((q - np.array(c2)) / np.array(r2))) < 0.55 for c2, r2 in lumps if c2 is not c):
                continue
            t = rnd.normal(size=3); t -= d * (t @ d) * 0.75; t[1] -= 0.35; t /= np.linalg.norm(t)
            side = np.cross(d, t); side /= max(1e-6, np.linalg.norm(side))
            L = size * rnd.uniform(0.7, 1.35); W = L * rnd.uniform(0.45, 0.7)
            base = len(vs)
            out = d * W * 0.15
            vs += [q, q + t * L * 0.45 + side * W / 2 + out, q + t * L, q + t * L * 0.45 - side * W / 2 + out]
            fs += [(base, base + 1, base + 2, base + 3)]
            col = mix(cols[rnd.randint(len(cols))], cols[0], rnd.uniform(0, 0.4)); col = kit.shade(col, rnd.uniform(0.82, 1.18) * (0.78 + 0.22 * (d[1] * 0.5 + 0.5)))
            cs += [col] * 4; ns += [d] * 4
    if not fs:
        return
    tag(p, vs, fs, cs, ns, mat)


def tag(p, vs, fs, cs, ns, mat):
    """Faces with a colour and a normal given for each corner, in the game's axes. Drawn from both sides by the shader."""
    key = (p.part, mat)
    p.normals = getattr(p, 'normals', {})
    out = p.bins.setdefault(key, dict(v=[], f=[], uv=[], c=[], s=[], e=set(), g=[]))
    base = len(out['v'])
    out['v'].extend(tuple(p.place @ G(*v)) for v in vs)
    rot = p.place.to_3x3()
    for i, n in enumerate(ns):
        p.normals.setdefault(key, {})[base + i] = tuple((rot @ G(*n)).normalized())
    shine = p.gloss.setdefault(key, [])
    shine += [KINDS[mat][1]] * (len(out['uv']) - len(shine))
    for f in fs:
        a = [Vector(vs[i]) for i in f]; turn = sum(((a[j] - a[0]).cross(a[(j + 1) % len(a)] - a[0]) for j in range(len(a))), Vector())
        if turn.dot(sum((Vector(ns[i]) for i in f), Vector())) < 0:
            f = tuple(reversed(f))  # it has to face the way its normals say
        out['f'].append([i + base for i in f])
        for i in f:
            out['uv'].append((0.0, 0.0)); out['c'].append((*[min(1, max(0, x)) for x in cs[i]], 1.0)); shine.append(KINDS[mat][1])
        out['s'].append(True)


class Piece(yard.Piece):
    """A model whose leaves can have normals of their own, see tag()."""

    def merge(self, other, m, part=None, **k):
        lens = {key: len(b['v']) for key, b in self.bins.items()}
        super().merge(other, m, part=part, **k)
        rot = (self.place @ m).to_3x3()
        for (q, mat), n in getattr(other, 'normals', {}).items():
            key = (part or q, mat)
            self.normals = getattr(self, 'normals', {})
            mine = self.normals.setdefault(key, {})
            for i, d in n.items():
                mine[i + lens.get(key, 0)] = tuple((rot @ Vector(d)).normalized())

    def objects(self, parent=True, show=False):
        root, made = super().objects(parent, show)
        given = getattr(self, 'normals', {})
        for ob in made:
            base, normals = 0, {}
            for (q, mat), b in sorted(self.bins.items()):
                if q != ob.name.split('.')[0]:
                    continue
                for i, n in given.get((q, mat), {}).items():
                    normals[i + base] = n
                base += len(b['v'])
            if not normals:
                continue
            # The smoothing has to be done first, then these corners get their own.
            dg = bpy.context.evaluated_depsgraph_get(); dg.update()
            me = bpy.data.meshes.new_from_object(ob.evaluated_get(dg), depsgraph=dg)
            ob.modifiers.clear(); ob.data = me
            now = [tuple(n.vector) for n in me.corner_normals]
            for l in me.loops:
                if l.vertex_index in normals:
                    now[l.index] = normals[l.vertex_index]
            me.normals_split_custom_set(now)
        return root, made


yard.Piece = Piece  # stored() makes these too


def send(name, *models):
    """Everything in one file, a mesh for each part."""
    root = bpy.data.objects.new('All of ' + name, None)  # with a name of its own: a part called the same would be renamed
    bpy.context.scene.collection.objects.link(root)
    obs = [root]
    for p in models:
        for o in p.objects(parent=False)[1]:
            o.parent = root
            obs.append(o)
    kit.export(name, obs)
    print(name, sum(p.faces() for p in models), 'triangles,', round(os.path.getsize(os.path.join(OUT, name + '.fbx')) / 1e6, 2), 'MB', flush=True)


def material(name):
    """Something like CatsSolid.shader, for pictures only."""
    mt = bpy.data.materials.get('made of ' + name)  # stored models bring materials along that are called Wood, too
    if mt:
        return mt
    mt = bpy.data.materials.new('made of ' + name)
    mt.use_nodes = True
    n, l = mt.node_tree.nodes, mt.node_tree.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    col = n.new('ShaderNodeVertexColor'); col.layer_name = 'Col'
    shade = n.new('ShaderNodeVectorMath'); shade.operation = 'SCALE'
    l.new(col.outputs['Color'], shade.inputs[0])
    dark = n.new('ShaderNodeMapRange'); dark.inputs['To Min'].default_value = 0.25
    l.new(col.outputs['Alpha'], dark.inputs[0]); l.new(dark.outputs[0], shade.inputs['Scale'])
    out = shade.outputs[0]
    if name == 'Team':
        two = n.new('ShaderNodeVectorMath'); two.operation = 'MULTIPLY'; two.inputs[1].default_value = TEAM_NOW[0]
        l.new(out, two.inputs[0]); out = two.outputs[0]
    if name == 'Check':
        geo = n.new('ShaderNodeTexCoord'); sep = n.new('ShaderNodeSeparateXYZ'); l.new(geo.outputs['Object'], sep.inputs[0])
        total = n.new('ShaderNodeMath'); total.operation = 'ADD'
        for i in (0, 1):
            wave = n.new('ShaderNodeMath'); wave.operation = 'PINGPONG'; wave.inputs[1].default_value = 0.08; l.new(sep.outputs[i], wave.inputs[0])
            cut = n.new('ShaderNodeMath'); cut.operation = 'GREATER_THAN'; cut.inputs[1].default_value = 0.04; l.new(wave.outputs[0], cut.inputs[0]); l.new(cut.outputs[0], total.inputs[i])
        to = n.new('ShaderNodeMapRange'); to.inputs['From Max'].default_value = 2; l.new(total.outputs[0], to.inputs[0])
        both = n.new('ShaderNodeMix'); both.data_type = 'RGBA'; both.inputs['A'].default_value = (0.9, 0.87, 0.8, 1); l.new(out, both.inputs['B']); l.new(to.outputs[0], both.inputs['Factor']); out = both.outputs['Result']
    l.new(out, b.inputs['Base Color'])
    shine = KINDS[name][1]
    b.inputs['Roughness'].default_value = 1 - shine * 0.85
    b.inputs['Metallic'].default_value = {'Metal': 0.8}.get(name, 0.0)
    if name == 'Glow':
        l.new(col.outputs['Color'], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 3
    if name in ('Skin', 'Leaf', 'Wing', 'Fur'):
        b.inputs['Subsurface Weight'].default_value = 0.15
    if name == 'Glass':
        b.inputs['Alpha'].default_value = 0.35
    if name in ('Wood', 'Earth', 'Stone', 'Cloth', 'Clay', 'Check', 'Fur'):
        tex = n.new('ShaderNodeTexNoise'); tex.inputs['Scale'].default_value = {'Earth': 9, 'Fur': 90}.get(name, 18)
        bump = n.new('ShaderNodeBump'); bump.inputs['Strength'].default_value = 0.35; bump.inputs['Distance'].default_value = 0.02 if name != 'Fur' else 0.004
        geo = n.new('ShaderNodeTexCoord')
        l.new(geo.outputs['Object'], tex.inputs['Vector'])
        l.new(tex.outputs[0], bump.inputs['Height']); l.new(bump.outputs[0], b.inputs['Normal'])
    return mt


TEAM_NOW = [(0.85, 0.09, 0.07)]  # whose colours the pictures are in
kit.material = yard.material = yard.base.material = material


def show(p, name, view=(0.7, -1, 0.45), size=(700, 560), samples=10, **k):
    """A quick picture of one model in the work folder."""
    obs = p.objects(show=True)[1]
    kit.picture(os.path.join(WORK, name + '.png'), obs, size=size, view=view, samples=samples, world=k.pop('world', 0.9), **k)
    for o in obs:
        bpy.data.objects.remove(o)
