"""Probable Cause's workbench: Getaway's (../Getaway/bench.py) with what it takes to build a car from the inside.

A spot (x, y, z) of the game is at (-x, -z, y) here: G() turns one into the other, and M() puts something at a spot, turned as Unity
would (Euler angles in degrees). Everything is drawn by one material (CauseSolid.shader). What a vertex carries besides its place and normal:
    colour  as picked by eye                              alpha  how much light gets there (0 dark corner, 1 open)
    uv      x, y: metres along cloth with a pattern       uv2    what it is made of (KINDS), and how much it shines
"""
import json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('CAUSE_WORK', os.path.join(HERE, 'work'))
os.environ['GETAWAY_WORK'] = WORK
sys.path.append(os.path.join(HERE, '..', 'Getaway'))
sys.dont_write_bytecode = True
import bench
from bench import *

HERE = os.path.dirname(os.path.abspath(__file__))  # bench has one too
kit.OUT = base.OUT = bench.OUT = OUT = os.path.join(kit.ROOT, 'Assets', 'Resources', 'ProbableCause')
os.makedirs(OUT, exist_ok=True)

# What CauseSolid.shader calls each material, and how much it shines unless told otherwise.
KINDS.clear()
KINDS.update({'Plain': (0, 0.35), 'Metal': (1, 0.6), 'Paint': (2, 0.85), 'Rubber': (3, 0.2), 'Glass': (4, 0.95), 'Chrome': (5, 0.95), 'Glow': (6, 0.0), 'Wood': (7, 0.5), 'Cloth': (8, 0.06), 'Skin': (9, 0.35),
              'Hair': (10, 0.2), 'Leather': (11, 0.4), 'Shirt': (12, 0.08), 'Team': (13, 0.2), 'Tar': (14, 0.18), 'Gravel': (15, 0.1), 'Earth': (16, 0.08), 'Grass': (17, 0.06), 'Leaf': (18, 0.22), 'Rust': (19, 0.2),
              'Red': (20, 0.0), 'Blue': (21, 0.0), 'Head': (22, 0.0), 'Tail': (23, 0.0), 'Mine': (24, 0.85), 'Vinyl': (25, 0.45), 'Carpet': (26, 0.03), 'Fur': (27, 0.08), 'Paper': (28, 0.12), 'Lens': (29, 0.6), 'Dial': (30, 0.3), 'Bark': (31, 0.08),
              'Glove': (32, 0.1), 'Goods': (33, 0.1)})  # hands, and the contraband: these two can always be told from everything else
kit.MATERIALS.clear()
kit.MATERIALS.update({k: ('', 0.0, 0.3, 0.0) for k in KINDS})
SHINES['Head'] = (1, 0.95, 0.8); SHINES['Dial'] = (1.0, 0.55, 0.2)
PREVIEW.update({'Wood': (0.0, 0.4), 'Vinyl': (0.0, 0.5), 'Leather': (0.0, 0.5), 'Lens': (0.0, 0.2)})

CAR = json.load(open(os.path.join(HERE, 'car.json')))
SPOTS = {s['name']: s for s in CAR['spots']}

def E(pitch=0.0, yaw=0.0, roll=0.0):
    """Unity's Quaternion.Euler."""
    r = lambda a, way: Matrix.Rotation(math.radians(-a), 4, G(*way))
    return r(yaw, (0, 1, 0)) @ r(pitch, (1, 0, 0)) @ r(roll, (0, 0, 1))


def M(x=0.0, y=0.0, z=0.0, pitch=0.0, yaw=0.0, roll=0.0, size=1.0):
    return Matrix.Translation(G(x, y, z)) @ E(pitch, yaw, roll) @ kit.scale(size)


class Piece(bench.Piece):
    def mesh(self, verts, faces, *a, **k):
        """As it was, but a face may also be given both ways round, to be seen from both sides."""
        one, two, seen = [], [], set()
        for f in faces:
            (two if frozenset(f) in seen else one).append(f); seen.add(frozenset(f))
        for part in (one, two):
            if part:
                used = sorted({i for f in part for i in f}); new = {i: n for n, i in enumerate(used)}
                uvs = k.get('uvs')
                super().mesh([verts[i] for i in used], [tuple(new[i] for i in f) for f in part], *a, **{**k, **({'uvs': [uvs[i] for i in used]} if uvs else {})})

    def bx(self, at_, size, kind, col, bevel=0.0, turn=(0, 0, 0), seg=None, m=None, **k):
        """A box in the game's axes: its middle, its full size (wide, high, deep), turned as Unity would."""
        w, h, d = size
        self.box((0, 0, 0), (w, d, h), kind, col, bevel=bevel, seg=seg or (1 if bevel < 0.008 else 2), m=(m or Matrix.Identity(4)) @ M(*at_, *turn), **k)

    def pipe(self, pts, r, kind, col, seg=8, **k):
        self.tube([G(*q) for q in pts], r, kind, col, seg=seg, **k)

    def disc(self, at_, r, deep, kind, col, turn=(0, 0, 0), seg=20, r2=None, m=None, **k):
        """A cylinder that looks along z (the game's), by its middle."""
        self.lathe([(0.0, -deep / 2), (r, -deep / 2), (r if r2 is None else r2, deep / 2), (0.0, deep / 2)], kind, col, seg=seg, caps=False, m=(m or Matrix.Identity(4)) @ M(*at_, *turn) @ kit.turn(90, 0, 0), smooth=30, **k)

    def sheet3(self, fn, us, vs, kind, col, both=False, flip=False, **k):
        """A surface: fn(u, v) is a spot in the game."""
        verts = [G(*fn(u, v)) for v in vs for u in us]
        n = len(us)
        faces = [(j * n + i, j * n + i + 1, (j + 1) * n + i + 1, (j + 1) * n + i) for j in range(len(vs) - 1) for i in range(n - 1)]
        if flip: faces = [f[::-1] for f in faces]
        if both: faces += [f[::-1] for f in faces]
        self.mesh(verts, faces, kind, col, **{'smooth': 50, **k})

    def pivot(self, part, x, y, z):
        """From here on everything goes into this part, which turns round that spot."""
        self.part = part
        self.pivots[part] = G(x, y, z)


bench.Piece = Piece  # what stored() and the like make


def steps(a, b, n):
    return [a + (b - a) * i / n for i in range(n + 1)]


def say(p, text, size, at_, kind, col, turn=(0, 0, 0), deep=0.004, **k):
    """Letters that somebody reads who looks along z; turned as Unity would."""
    words(p, text, size, M(*at_, *turn) @ E(yaw=180), kind, col, deep=deep, **k)


def light(p, rays=18, reach=0.35, strong=0.9, floor=0.1, others=()):
    p.bake(others=others, rays=rays, reach=reach, strong=strong, floor=floor)
    return p


if os.environ.get('INSIDE_OUT'):  # shows faces that are the wrong way round in pink
    _plain = bench.material

    def material(name):
        was = bpy.data.materials.get(name)
        mt = _plain(name)
        if was: return mt
        n, l = mt.node_tree.nodes, mt.node_tree.links
        out = [x for x in n if x.type == 'OUTPUT_MATERIAL'][0]
        two = n.new('ShaderNodeMixShader'); e = n.new('ShaderNodeEmission'); e.inputs[0].default_value = (1, 0, 1, 1); g = n.new('ShaderNodeNewGeometry')
        l.new(g.outputs['Backfacing'], two.inputs[0]); l.new(out.inputs[0].links[0].from_socket, two.inputs[1]); l.new(e.outputs[0], two.inputs[2]); l.new(two.outputs[0], out.inputs[0])
        return mt
    kit.material = base.material = bench.material = material


def send(name, *models):
    """Into Resources/ProbableCause. The game looks parts up by name, and Blender puts a number behind a name that is taken: so nothing else may have it."""
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o)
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
