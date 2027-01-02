"""Models from the Model-Storage repository (github.com/AleonSC/Model-Storage), in the colours and materials of this place.

They lie in stored/ as they were taken: carriage (RE4R, Railway carriage (wine)), crate (RE4R, Wooden crate), tower, barrel, lantern and
cactus (Custom Story Maker), bush (Forest Horror, Leafy bush (mound) dry).
"""
from base import *

LOOKS = {  # material, as it starts: ours, and its colour
    'carriage': {'Wine': ('Paint', '#7c1f26'), 'Cream': ('Paint', '#d9c394'), 'Gold': ('Brass', '#d0a040'), 'Dark': ('Iron', '#2b2826'), 'Steel': ('Iron', '#5a5d60'), 'Auto glass': ('Glow', '#5c4a30')},
    'crate': {'Crate': ('Wood', '#a87a48'), 'Frame wood': ('Wood', '#7a5433')},
    'tower': {'Metal': ('Iron', '#35383a'), 'Planks 5F4029': ('Wood', '#6b4a30'), 'Planks A9784D': ('Wood', '#a87850'), 'Shingles': ('Wood', '#6a5f52'), 'Wood 5F': ('Wood', '#6b4a30'), 'Wood 9A': ('Wood', '#94683f')},
    'barrel': {'Planks': ('Wood', '#94663d'), 'Metal': ('Iron', '#45423f')},
    'lantern': {'Glow': ('Glow', '#ffc872'), 'Metal': ('Iron', '#3a332c')},
    'cactus': {'Paint E8': ('Leaf', '#e0708a'), 'Stone': ('Rock', '#b98a60'), '': ('Leaf', '#5b8248')},
    'bush': {'': ('Leaf', '#8f8a55')},
}
kept = {}


def pieces(name):
    """The model's faces, sorted by material and by loose piece: (material, colour, corners, faces)."""
    if name in kept: return kept[name]
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(HERE, 'stored', name + '.fbx'))
    new = [o for o in bpy.data.objects if o not in before]
    bpy.context.view_layer.update()
    out = []
    for o in new:
        if o.type != 'MESH': continue
        me, w = o.data, o.matrix_world
        bm = bmesh.new(); bm.from_mesh(me); bm.transform(w)
        # Corners that were split for the engine's sake are put together again, so that shading and light run across them.
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
        bm.faces.ensure_lookup_table()
        seen = set()
        for f in bm.faces:
            if f.index in seen: continue
            mat, todo, part = f.material_index, [f], []
            seen.add(f.index)
            while todo:
                g = todo.pop(); part.append(g)
                for e in g.edges:
                    for h in e.link_faces:
                        if h.index not in seen and h.material_index == mat: seen.add(h.index); todo.append(h)
            title = me.materials[mat].name if me.materials else ''
            look = next(v for k, v in LOOKS[name].items() if title.startswith(k))
            at_ = {}
            for g in part:
                for v in g.verts: at_.setdefault(v, len(at_))
            out.append((*look, [v.co.copy() for v in at_], [[at_[v] for v in g.verts] for g in part]))
        bm.free()
    for o in new: bpy.data.objects.remove(o)
    kept[name] = out
    return out


def take(m, name, place=None, keep=None, smooth=40, tint=None, mats=None, cut=0):
    """Puts one into a model. keep(lowest corner, highest corner, material) says which pieces to take. cut: big faces get corners this far
    apart, for the baked light."""
    for mat, col, v, faces in pieces(name):
        lo, hi = Vector(map(min, zip(*v))), Vector(map(max, zip(*v)))
        if keep and not keep(lo, hi, mat): continue
        bm = bmesh.new()
        vs = [bm.verts.new(p) for p in v]
        for f in faces:
            try: bm.faces.new([vs[i] for i in f])
            except ValueError: pass
        if cut:
            for axis in (0, 1, 2):
                n = Vector((0, 0, 0)); n[axis] = 1
                if hi[axis] - lo[axis] > 2 * cut and (axis != 0 or mat == 'Paint'):
                    steps = round((hi[axis] - lo[axis]) / cut)
                    for k in range(1, steps): bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=n * (lo[axis] + (hi[axis] - lo[axis]) * k / steps), plane_no=n)
        if mats and mat in mats: mat, col = mats[mat]
        m.add(bm, mat, mix(col, tint[0], tint[1]) if tint else col, place, smooth=smooth)
