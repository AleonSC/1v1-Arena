"""Sold Separately's workbench: Heist's (../Heist/kit.py) with this game's own materials and folder.

z is up here and a model's front looks along -y. A spot (x, y, z) of the game, y being up, is at (-x, -z, y) here: see spot().
Models go into the game as they are, with no turning.
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('FOAM_WORK', os.path.join(HERE, 'work'))
os.environ['HEIST_WORK'] = WORK
sys.path.append(os.path.join(HERE, '..', 'Heist'))
sys.dont_write_bytecode = True
import kit
from kit import bpy, bmesh, math, np, Matrix, Vector, Model, at, turn, move, scale, rgb, shade

RESOURCES = os.path.dirname(kit.OUT)
kit.OUT = OUT = os.path.join(RESOURCES, 'SoldSeparately')
os.makedirs(OUT, exist_ok=True)
os.makedirs(WORK, exist_ok=True)

# (texture, metres per tile, smoothness, metalness), as in the kit. FoamLook.cs goes by the names.
kit.MATERIALS.update({'Flat': ('', 0.0, 0.2, 0.0), 'Wood': ('', 0.0, 0.15, 0.0), 'Plastic': ('', 0.0, 0.62, 0.0), 'Gloss': ('', 0.0, 0.9, 0.0), 'Rubber': ('', 0.0, 0.3, 0.0),
                      'Metal': ('', 0.0, 0.7, 0.8), 'Cloth': ('', 0.0, 0.05, 0.0), 'Leaf': ('', 0.0, 0.1, 0.0), 'Water': ('', 0.0, 0.95, 0.0), 'Pane': ('', 0.0, 0.95, 0.0)})

# The yard, in metres. Rules.cs has the same: the middle of each mat, and where the fence stops a dart.
MARK, FENCE_X, FENCE_Z = 3.1, 4.6, 6.4
LAWN = -0.03  # the mats are this thick, and they stand on top of them

YELLOW, ORANGE, PURPLE, BLUE = '#ffc21a', '#ff5a12', '#5b2fa8', '#2f7df0'
HOT, SKY, LIME, RED, WHITE, CREAM = '#ff4f8a', '#28b7e8', '#8fd12f', '#e8352c', '#f7f4ea', '#f3e6c4'


def spot(x, y, z):
    """From the game's axes, y up, to Blender's."""
    return Vector((-x, -z, y))


def stand(x, z, y=LAWN, facing=0.0):
    """Something modelled with its front along -y and its foot at the origin, put there and turned to their right by so many degrees."""
    return Matrix.Translation(spot(x, y, z)) @ turn(z=-facing)


def openness(models, rays=40, far=1.6, keep=0.22, skip=('Leaf', 'Water', 'Pane')):
    """Writes into every vertex alpha how much of the sky it sees, 0 to 1: rays into the half above each corner, against everything and the lawn."""
    from mathutils.bvhtree import BVHTree
    v, f = [], []
    for m in models:
        for (_, mat), b in m.bins.items():
            if mat in skip: continue
            base = len(v); v += [Vector(p) for p in b['v']]; f += [[i + base for i in q] for q in b['f']]
    k = len(v); v += [Vector(p) for p in ((-40, -40, LAWN), (40, -40, LAWN), (40, 40, LAWN), (-40, 40, LAWN))]; f.append([k, k + 1, k + 2, k + 3])
    tree = BVHTree.FromPolygons(v, f)
    rnd = np.random.RandomState(4); ways = rnd.normal(size=(rays, 3)); ways /= np.linalg.norm(ways, axis=1, keepdims=True)
    for m in models:
        for (_, mat), b in m.bins.items():
            if mat in skip: continue
            at_ = 0
            pts, seen = np.array(b['v']), {}
            for q in b['f']:
                p = [Vector(pts[i]) for i in q]; n = (p[1] - p[0]).cross(p[2] - p[0]); mid = sum(p, Vector()) / len(p)
                n = n.normalized() if n.length > 1e-12 else Vector((0, 0, 1))
                key = tuple(round(c, 1) for c in n)
                for j, i in enumerate(q):
                    if (i, key) not in seen:
                        o = p[j].lerp(mid, 0.04) + n * 0.004; w = ways + np.array(n) * 1.02; got = 0.0
                        for d in w:
                            hit = tree.ray_cast(o, Vector(d).normalized(), far)
                            got += 1.0 if hit[0] is None else min(1.0, hit[3] / far) ** 1.5
                        seen[i, key] = keep + (1 - keep) * got / rays
                    c = b['c'][at_ + j]; b['c'][at_ + j] = (c[0], c[1], c[2], seen[i, key])
                at_ += len(q)
