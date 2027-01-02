"""Makes whatever moves, one FBX each, in Assets/Resources/ThinIce:

    python3 export.py                all of them
    python3 export.py Skater Folk    only these

The canal, with its light, is made by light.py.
"""
import sys
from base import *
import people, pieces, skater

ALL = {'Skater': skater.Skater, 'Folk': skater.Folk, **{f.__name__: f for f in pieces.MOVING}}

if __name__ == '__main__':
    for n in sys.argv[1:] or ALL:
        kit.clear()
        m = ALL[n]()
        if n == 'Skater':
            m, sk = m
            root, meshes = people.rig(m, sk, n)
        else: root, meshes = m.objects()
        kit.export(n, [root] + meshes)
        print(f'{n:10} {m.faces():6} triangles  {os.path.getsize(os.path.join(OUT, n + ".fbx")) >> 10:5} KB  ' + ' '.join(o.name for o in meshes), flush=True)
        if n == 'Floes': print('  they stand at', ', '.join(f'({-p.x:.3f}f, {-p.y:.3f}f)' for p in m.spots))
