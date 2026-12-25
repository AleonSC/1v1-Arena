"""Makes every model of Last Train, one FBX each, in Assets/Resources/Train:

    python3 export.py                 all of them
    python3 export.py Gunman Colt     only these
"""
import importlib, sys
from base import *
import people

WHERE = {'gunman': ('Gunman', 'HatRed', 'HatBlue', 'Colt', 'Bullet'), 'cars': ('Boxcar', 'Coach', 'Express', 'Engine', 'BigWheel', 'Wheels', 'Rod', 'Coupler'),
         'desert': ('Track', 'Desert', 'Ridge', 'Telltale', 'Mesa1', 'Mesa2', 'Mesa3', 'Mesa4', 'Rocks', 'Saguaro', 'Cactus', 'Brush', 'Pole', 'Tower', 'Skull', 'Weed')}


def make(n):
    """The objects of one model, in the scene."""
    home = importlib.import_module(next(k for k, v in WHERE.items() if n in v))
    if n != 'Gunman':
        root, meshes = getattr(home, n)().objects()
        return root, meshes
    model, sk = home.Gunman()
    extra = home.faces_apart(model)
    root, meshes = people.rig(model, sk, 'Gunman')
    for kind, one in extra.items():
        for (_, mat), b in one.bins.items():
            ob = kit.build(f'{kind}_{mat}', b, mat)
            ob.parent = root
            ob.vertex_groups.new(name='Head').add(list(range(len(b['v']))), 1.0, 'REPLACE')
            mod = ob.modifiers.new('Armature', 'ARMATURE'); mod.object = root
            meshes.append(ob)
    return root, meshes


if __name__ == '__main__':
    for n in sys.argv[1:] or [n for v in WHERE.values() for n in v]:
        kit.clear()
        root, meshes = make(n)
        kit.export(n, [root] + meshes)
        tris = sum(len(p.vertices) - 2 for o in meshes for p in o.data.polygons)
        print(f'{n:8} {tris:7} triangles  {os.path.getsize(os.path.join(OUT, n + ".fbx")) >> 10:5} KB  ' + ' '.join(o.name for o in meshes), flush=True)
