"""Golden Parachute's workbench: Heist's (../Heist/kit.py) with this game's own materials and folder.

Same axes: z is up, a model's front looks along -y. A spot (x, y, z) in the game is at (-x, -z, y) here: see spot().
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('CHUTE_WORK', os.path.join(HERE, 'work'))
os.environ['HEIST_WORK'] = WORK
sys.path.append(os.path.join(HERE, '..', 'Heist'))
sys.dont_write_bytecode = True
import kit
from kit import bpy, bmesh, math, np, Matrix, Vector, Model, at, turn, move, scale, rgb, shade

RESOURCES = os.path.dirname(kit.OUT)
kit.OUT = OUT = os.path.join(RESOURCES, 'GoldenParachute')
os.makedirs(OUT, exist_ok=True)
os.makedirs(WORK, exist_ok=True)

# A checkout of AleonSC/Model-Storage, on a branch that has packs/. Only models.py needs it.
STORAGE = os.environ.get('MODEL_STORAGE', os.path.expanduser('~/Model-Storage'))

# (texture, metres per tile, smoothness, metalness), as in the kit. ChuteLook.cs goes by the names.
kit.MATERIALS.update({'Flat': ('', 0.0, 0.25, 0.0), 'Shiny': ('', 0.0, 0.7, 0.0), 'Gold': ('', 0.0, 0.75, 0.6), 'Cloth': ('', 0.0, 0.15, 0.0), 'Glow': ('', 0.0, 0.5, 0.0)})


def spot(x, y, z):
    return Vector((-x, -z, y))


def stored(m, name, where=None, part=None, mat='Flat', smooth=40, colour=None, keep=None):
    """A model of the storage's packs, in its own colours: those are cells of one picture, and become the colours of the corners.
    colour(rgb): changes one. keep(centre): whether a face is wanted."""
    import glob
    path = glob.glob(os.path.join(STORAGE, 'packs', '*', name + '.glb'))[0]
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    bpy.context.view_layer.update()
    palette = bpy.data.images.get('palette') or bpy.data.images.load(os.path.join(STORAGE, 'packs', 'palette.png'))
    palette.name = 'palette'
    w, h = palette.size
    px = np.empty(w * h * 4, np.float32); palette.pixels.foreach_get(px); px = px.reshape(h, w, 4)
    where = where if where is not None else Matrix.Identity(4)
    for o in [o for o in new if o.type == 'MESH']:
        bm = bmesh.new(); bm.from_mesh(o.data)
        lay = bm.loops.layers.uv.active
        by = {}
        for f in bm.faces:
            u, v = f.loops[0][lay].uv
            c = tuple(px[min(h - 1, max(0, int(v * h))), min(w - 1, max(0, int(u * w))), :3])
            if keep is None or keep(o.matrix_world @ f.calc_center_median()): by.setdefault(tuple(round(x, 3) for x in c), []).append(f.index)
        for c, faces in by.items():
            one = bm.copy(); one.faces.ensure_lookup_table()
            mine = set(faces)
            bmesh.ops.delete(one, geom=[f for f in one.faces if f.index not in mine], context='FACES')
            bmesh.ops.remove_doubles(one, verts=one.verts, dist=1e-4)
            m.add(one, mat, colour(c) if colour else c, where @ o.matrix_world, smooth=smooth, part=part)
        bm.free()
    for o in new: bpy.data.objects.remove(o)
    return m


def size(m):
    """What a model measures, all its parts together: the lowest and the highest corner."""
    v = np.concatenate([np.array(b['v'], np.float64).reshape(-1, 3) for b in m.bins.values()])
    return v.min(0), v.max(0)
