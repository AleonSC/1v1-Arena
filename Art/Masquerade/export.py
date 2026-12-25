"""Makes the guests and whatever else moves, one FBX each, in Assets/Resources/Masquerade:

    python3 export.py                all of them
    python3 export.py Bauta Flowers  only these

The room, with its light, is made by light.py.
"""
import sys
from base import *
import ball, guests

ALL = {f.__name__: (lambda f=f: guests.finished(f, 0.62)) for f in guests.LOOKS}
ALL.update({f.__name__: f for f in ball.MOVING})

if __name__ == '__main__':
    for n in sys.argv[1:] or ALL:
        kit.clear()
        model = ALL[n]()
        model.name = n
        root, meshes = model.objects()
        kit.export(n, [root] + meshes)
        print(f'{n:12} {model.faces():6} triangles  {os.path.getsize(os.path.join(OUT, n + ".fbx")) >> 10:5} KB  ' + ' '.join(o.name for o in meshes), flush=True)
