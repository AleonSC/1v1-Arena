"""Makes every model of Tightrope, one FBX each, in Assets/Resources/Tightrope:

    python3 export.py               all of them
    python3 export.py Walker Deck   only these
"""
import sys
from base import *
import walker, gorge, people

ALL = {'Walker': walker.Walker, 'Stick': walker.Stick, 'Rope': gorge.Rope, 'Deck': gorge.Deck, 'Gorge': gorge.Gorge}


def follow(coat, trousers):
    """The hem of the jacket goes wherever the trousers under it go, or a bent knee would come through."""
    from mathutils.kdtree import KDTree
    low, high = walker.z(0.99), walker.z(1.06)
    legs = [v for v in trousers.data.vertices if walker.z(0.75) < v.co.z < high]
    tree = KDTree(len(legs))
    for i, v in enumerate(legs): tree.insert(v.co, i)
    tree.balance()
    name = lambda o, g: o.vertex_groups[g.group].name
    for v in coat.data.vertices:
        if v.co.z > high or v.co.z < walker.z(0.75) or abs(v.co.x) > 0.24: continue
        k = min(1.0, (high - v.co.z) / (high - low))
        own = {name(coat, g): g.weight * (1 - k) for g in v.groups}
        for _, i, _ in tree.find_n(v.co, 4):
            for g in legs[i].groups: own[name(trousers, g)] = own.get(name(trousers, g), 0) + g.weight * k / 4
        for n, w in own.items(): (coat.vertex_groups.get(n) or coat.vertex_groups.new(name=n)).add([v.index], w, 'REPLACE')


def make(n):
    """The objects of one model, in the scene."""
    if n != 'Walker':
        model = ALL[n]()
        root, meshes = model.objects()
        return root, meshes
    model, sk = walker.Walker()
    extra = walker.hair_apart(model)
    root, meshes = people.rig(model, sk, 'Walker')
    follow(*(next(o for o in meshes if o.name.split('.')[0] == f'Body_{k}') for k in ('Dyed', 'Cloth')))
    for kind, one in extra.items():
        for (_, mat), b in one.bins.items():
            ob = kit.build(f'{kind}_{mat}', b, mat)
            ob.parent = root
            ob.vertex_groups.new(name='Head').add(list(range(len(b['v']))), 1.0, 'REPLACE')
            mod = ob.modifiers.new('Armature', 'ARMATURE'); mod.object = root
            meshes.append(ob)
    return root, meshes


if __name__ == '__main__':
    for n in sys.argv[1:] or ALL:
        kit.clear()
        root, meshes = make(n)
        kit.export(n, [root] + meshes)
        tris = sum(len(p.vertices) - 2 for o in meshes for p in o.data.polygons)
        print(f'{n:8} {tris:7} triangles  {os.path.getsize(os.path.join(OUT, n + ".fbx")) >> 10:5} KB  ' + ' '.join(o.name for o in meshes), flush=True)
