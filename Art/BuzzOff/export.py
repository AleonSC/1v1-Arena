"""Makes whatever moves, one FBX each, in Assets/Resources/BuzzOff, or in the folder of the map in BUZZ_MAP:

    python3 export.py                all of them
    python3 export.py Drone Paw      only these

The house, with its light, is made by light.py.
"""
import sys
from base import *
import pieces

if __name__ == '__main__':
    moving = importlib.import_module(MAP.lower()).MOVING if MAP else pieces.MOVING
    for n in sys.argv[1:] or moving:
        kit.clear(); m = moving[n](); root, meshes = m.objects(); kit.export(n, [root] + meshes)
        print(f'{n:10} {m.faces():6} triangles  {os.path.getsize(os.path.join(OWN, n + ".fbx")) >> 10:5} KB  ' + ' '.join(o.name for o in meshes), flush=True)
