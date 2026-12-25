"""Makes Updraft's props, one FBX each, in Assets/Resources/Updraft:

    python3 export.py                  all of them
    python3 export.py Tank Plant       only these

They come from Model-Storage: put it next to this project, or set MODEL_STORAGE to where it is.
A prop here is one mesh without pictures. Its paint is in the vertices, and the paint's alpha says how it shines: 0 dull, up to
0.5 smooth, 1 glows by itself (see FoldSolid.shader).
"""
import os, re, sys
HERE = os.path.dirname(os.path.abspath(__file__))
os.environ['HEIST_WORK'] = os.environ.get('UPDRAFT_WORK', os.path.join(HERE, 'work'))
sys.path.append(os.path.join(HERE, '..', 'Heist'))
sys.dont_write_bytecode = True
import kit
from kit import bpy, bmesh, math, np, Matrix, Vector
from mathutils.bvhtree import BVHTree

kit.OUT = OUT = os.path.join(os.path.dirname(kit.OUT), 'Updraft')
os.makedirs(OUT, exist_ok=True)
STORE = os.environ.get('MODEL_STORAGE', os.path.join(HERE, '..', '..', '..', 'Model-Storage'))

# From where, how many triangles it may have (it stands on dozens of roofs, far away), how high it is to be in metres (0: as it
# is), and surfaces to leave out.
PROPS = {
    # On the balcony.
    'Plant': ('Custom Story Maker/Potted plant', 1300, 1.35, ()), 'Lounger': ('Custom Story Maker/Sun lounger', 2600, 0, ()),
    'Table': ('Custom Story Maker/Round table', 1200, 0, ()), 'Pole': ('Custom Story Maker/Flagpole', 900, 5.0, ('Fabric',)),
    'Lamp': ('Custom Story Maker/Floor lamp', 512, 0, ()),
    # On the roofs. The game's roofs are small next to real ones, so are these.
    'Tank': ('RE4R/Rooftop water tank', 280, 6.0, ()), 'Tower': ('Custom Story Maker/Water tower', 300, 9.5, ()), 'Cooler': ('RE4R/Air conditioner', 140, 2.0, ()),
    'Vent': ('RE4R/Roof vent', 120, 2.2, ()), 'Dish': ('Custom Story Maker/Satellite dish', 220, 3.4, ()), 'Solar': ('Custom Story Maker/Solar panel', 90, 2.2, ()),
    'Glasshouse': ('Custom Story Maker/Greenhouse', 800, 4.0, ()), 'Tree': ('Custom Story Maker/Tree', 320, 5.2, ()), 'Bush': ('Custom Story Maker/Bush', 120, 1.4, ()),
    'Palm': ('Custom Story Maker/Palm tree', 340, 5.0, ()), 'Stack': ('RE4R/Chimney stack', 180, 3.2, ()),
    # By the water.
    'Lighthouse': ('Custom Story Maker/Lighthouse', 1400, 34.0, ()), 'Crane': ('RE4R/Dockside crane', 900, 30.0, ()), 'Boat': ('Custom Story Maker/Boat hull', 900, 0, ()),
}
# Models from RE4R name their surfaces, not their colours.
NAMED = {'Steel': '8a8f94', 'Unit': 'a8a294', 'Dark': '2a2a2c', 'Copper': '8a5a3a', 'Tank': '7a5236', 'Frame wood': '5f4029', 'Stone': '8f8576', 'Rust': '7d4a2c',
         'Yellow': 'd8a030', 'Kiosk paint': '5b7f8a', 'Mid': '8c4a34', 'Clay': 'a8603c'}
SHINE = {'Metallic': 0.36, 'Glass': 0.5, 'Tiles': 0.30, 'Steel': 0.22, 'Water': 0.5, 'Unit': 0.1}


def paint(name):
    """The colour a material has by its name, and how it shines."""
    name = re.sub(r'\.\d+$', '', name)
    hexes = re.search(r'\b([0-9A-Fa-f]{6})\b', name)
    kind = re.sub(r'\s+\d+$', '', name if not hexes else name[:hexes.start()].strip())
    c = kit.rgb(hexes.group(1) if hexes else NAMED.get(kind, '909090'))
    if kind == 'Glow':
        return (*c, 1.0)
    return (*c, next((v for k, v in SHINE.items() if kind.startswith(k)), 0.0))


def hollow(v, faces, normals, reach, rays=40, strong=0.62):
    """How open it is around every corner, 0 to 1: what is tucked away is darker."""
    tree = BVHTree.FromPolygons([Vector(p) for p in v], [tuple(f) for f in faces])
    ways = np.random.RandomState(4).normal(size=(rays, 3)); ways /= np.linalg.norm(ways, axis=1)[:, None]
    out = np.ones(len(v))
    for i, (p, n) in enumerate(zip(v, normals)):
        n = Vector(n)
        lost = total = 0.0
        for d in ways:
            d = Vector(d); k = d.dot(n)
            if k < 0:
                d, k = -d, -k
            total += k
            hit = tree.ray_cast(Vector(p) + n * reach * 0.02, d, reach)
            if hit[0] is not None:
                lost += k * (1 - hit[3] / reach)
            elif d.z < 0 and p[2] < reach and p[2] + d.z * reach < 0:
                lost += k * 0.5 * (1 - p[2] / reach)  # the floor it stands on
        out[i] = 1 - strong * min(1.0, 1.3 * lost / max(total, 1e-6))
    return out


def make(name):
    path, most, high, skip = PROPS[name]
    kit.clear()
    bpy.ops.import_scene.fbx(filepath=os.path.join(STORE, 'Assets', 'Models', path, os.path.basename(path) + '.fbx'))
    obs = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    bm = bmesh.new()
    tint = bm.faces.layers.float_vector.new('tint'); shine = bm.faces.layers.float.new('shine')
    for o in obs:
        one = o.data.copy(); one.transform(o.matrix_world)
        was = len(bm.faces)
        bm.from_mesh(one); bm.faces.ensure_lookup_table()
        for f in bm.faces[was:]:
            m = one.materials[f.material_index] if f.material_index < len(one.materials) else None
            if m is None or any(m.name.startswith(s) for s in skip):
                f[shine] = -1; continue
            c = paint(m.name); f[tint] = c[:3]; f[shine] = c[3]
            f.material_index = 0
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f[shine] < 0], context='FACES')
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    zs = [v.co.z for v in bm.verts]; xs = [v.co.x for v in bm.verts]; ys = [v.co.y for v in bm.verts]
    k = high / (max(zs) - min(zs)) if high else 1.0
    bm.transform(Matrix.Scale(k, 4) @ Matrix.Translation((-(max(xs) + min(xs)) / 2 if name != 'Pole' else 0, -(max(ys) + min(ys)) / 2 if name != 'Pole' else 0, -min(zs))))
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new('Prop_Paint', me); bpy.context.scene.collection.objects.link(ob)
    for o in obs:
        bpy.data.objects.remove(o)
    count = sum(len(p.vertices) - 2 for p in me.polygons)
    if count > most:
        mod = ob.modifiers.new('fewer', 'DECIMATE'); mod.ratio = most / count; mod.use_collapse_triangulate = True
        got = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        ob.modifiers.clear(); ob.data = me = got
    me.materials.clear(); me.materials.append(kit.material(next(iter(kit.MATERIALS))))
    for p in me.polygons:
        p.use_smooth = True
    me.set_sharp_from_angle(angle=math.radians(34))
    v = np.array([tuple(p.co) for p in me.vertices]); size = v.max(0) - v.min(0)
    faces = [tuple(p.vertices) for p in me.polygons]
    open_ = hollow(v, faces, [tuple(p.normal) for p in me.vertices], reach=float(size.max()) * 0.22)
    tints = np.array([tuple(a.vector) for a in me.attributes['tint'].data]); shines = np.array([a.value for a in me.attributes['shine'].data])
    dice = np.random.RandomState(7)
    cols = []
    for p in me.polygons:
        own = 0.94 + 0.12 * dice.rand()
        for i in p.vertices:
            cols.append((*np.clip(tints[p.index] * own * open_[i], 0, 1), float(np.round(shines[p.index], 3))))
    for a in ('tint', 'shine'):
        me.attributes.remove(me.attributes[a])
    while me.uv_layers:
        me.uv_layers.remove(me.uv_layers[0])
    for a in list(me.color_attributes):
        me.color_attributes.remove(a)
    me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER').data.foreach_set('color_srgb', np.array(cols, dtype=np.float32).ravel())
    root = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(root)
    ob.parent = root
    kit.export(name, [root, ob])
    print(f'{name:11} {sum(len(p.vertices) - 2 for p in me.polygons):5} triangles  {size.round(2)} m  {os.path.getsize(os.path.join(OUT, name + ".fbx")) >> 10:4} KB', flush=True)


if __name__ == '__main__':
    for n in sys.argv[1:] or PROPS:
        make(n)
