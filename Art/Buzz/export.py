"""Makes whatever moves, one FBX each, in Assets/Resources/Buzz:

    python3 export.py                all of them
    python3 export.py Drone Paw      only these

The house, with its light, is made by light.py.
"""
import sys
from base import *
import pieces

if __name__ == '__main__':
    for n in sys.argv[1:] or pieces.MOVING:
        kit.clear(); m = pieces.MOVING[n](); root, meshes = m.objects(); kit.export(n, [root] + meshes)
        print(f'{n:10} {m.faces():6} triangles  {os.path.getsize(os.path.join(OUT, n + ".fbx")) >> 10:5} KB  ' + ' '.join(o.name for o in meshes), flush=True)
