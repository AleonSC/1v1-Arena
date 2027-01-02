"""Models from the Model-Storage repository, ready to place: one empty each, standing on z=0, `size` metres at its longest."""
import os, bpy
from mathutils import Vector, Matrix
STORE = os.environ.get('MODEL_STORAGE', os.path.expanduser('~/Model-Storage'))
kept = {}


def load(name, size=None):
    """'Crab' or 'Raft/Raft' is an FBX of the Unity library, 'pirate/x' with a small first letter a GLB of packs/."""
    if name in kept: return kept[name]
    before = set(bpy.data.objects)
    if name[0].islower(): bpy.ops.import_scene.gltf(filepath=f'{STORE}/packs/{name}.glb')
    else:
        folder, _, m = name.rpartition('/')
        bpy.ops.import_scene.fbx(filepath=f"{STORE}/Assets/Models/{folder or 'General'}/{m}/{m}.fbx")
    bpy.context.view_layer.update()
    new = [o for o in bpy.data.objects if o not in before]
    meshes = [o for o in new if o.type == 'MESH']
    pts = [o.matrix_world @ v.co for o in meshes for v in o.data.vertices]
    lo = Vector([min(p[i] for p in pts) for i in range(3)]); hi = Vector([max(p[i] for p in pts) for i in range(3)])
    s = (size or max(hi - lo)) / max(hi - lo)
    fix = Matrix.Scale(s, 4) @ Matrix.Translation(-Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z)))
    parts = [(o.data, fix @ o.matrix_world.copy(), [m.material for m in o.material_slots]) for o in meshes]
    for o in new: bpy.data.objects.remove(o)
    kept[name] = parts
    return parts


def put(name, at=(0, 0, 0), turn=0, size=None, tilt=(0, 0), matrix=None):
    import math
    m = matrix or Matrix.Translation(at) @ Matrix.Rotation(math.radians(turn), 4, 'Z') @ Matrix.Rotation(math.radians(tilt[0]), 4, 'X') @ Matrix.Rotation(math.radians(tilt[1]), 4, 'Y')
    made = []
    for data, w, mats in load(name, size):
        o = bpy.data.objects.new(name, data)
        bpy.context.scene.collection.objects.link(o)
        o.matrix_world = m @ w
        made.append(o)
    return made
