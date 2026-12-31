"""Makes every model of Last Train, one FBX each, in Assets/Resources/Train:

    python3 export.py                 all of them
    python3 export.py GunmanRed Colt  only these
"""
import importlib, sys
from base import *
import people

WHERE = {'station': ('Station',), 'gunman': ('GunmanRed', 'GunmanBlue', 'HatRed', 'HatBlue', 'Colt', 'Bullet'), 'cars': ('Boxcar', 'Coach', 'Express', 'Engine', 'BigWheel', 'Wheels', 'Rod', 'Coupler'),
         'desert': ('Track', 'Desert', 'Ridge', 'Telltale', 'Mesa1', 'Mesa2', 'Mesa3', 'Mesa4', 'Rocks', 'Saguaro', 'Cactus', 'Brush', 'Pole', 'Tower', 'Skull', 'Weed')}


def make(n):
    """The objects of one model, in the scene."""
    home = importlib.import_module(next(k for k, v in WHERE.items() if n in v))
    made = getattr(home, n)()
    return people.rig(*made, n) if n.startswith('Gunman') else made.objects()


if __name__ == '__main__':
    for n in sys.argv[1:] or [n for v in WHERE.values() for n in v]:
        kit.clear()
        root, meshes = make(n)
        kit.export(n, [root] + meshes)
        tris = sum(len(p.vertices) - 2 for o in meshes for p in o.data.polygons)
        print(f'{n:10} {tris:7} triangles  {os.path.getsize(os.path.join(OUT, n + ".fbx")) >> 10:5} KB  ' + ' '.join(o.name for o in meshes), flush=True)
