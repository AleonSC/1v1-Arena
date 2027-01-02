"""Makes the ice and every model that moves, one FBX each, in Assets/Resources/AirHockey:

    python3 export.py              all of them
    python3 export.py Puck Mallet  only these

The table and the room, with their light, are made by light.py.
"""
import sys
from base import *
import pieces, table

ALL = {f.__name__: f for f in pieces.MOVING + [table.Ice]}

if __name__ == '__main__':
    for n in sys.argv[1:] or ALL:
        kit.clear()
        model = ALL[n]()
        model.name = n
        root, meshes = model.objects()
        kit.export(n, [root] + meshes)
        print(f'{n:12} {sum(len(o.data.polygons) for o in meshes):6} faces  {os.path.getsize(os.path.join(OUT, n + ".fbx")) >> 10:5} KB  ' + ' '.join(o.name for o in meshes), flush=True)
