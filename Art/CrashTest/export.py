"""Makes every model that moves, one FBX each, in Assets/Resources/CrashTest:

    python3 export.py               all of them
    python3 export.py Knife Dummy   only these

The room, with its light, is made by light.py.
"""
import sys
from base import *
import pieces, tester, people

ALL = {f.__name__: f for f in pieces.MOVING}

if __name__ == '__main__':
    for n in sys.argv[1:] or list(ALL) + ['Tester']:
        kit.clear()
        if n == 'Tester':
            model, skeleton = tester.Tester()
            root, meshes = people.rig(model, skeleton, 'Tester')
        else:
            model = ALL[n]()
            model.name = n
            root, meshes = model.objects()
        if n in pieces.WOUNDED: rested(meshes)
        kit.export(n, [root] + meshes)
        print(f'{n:12} {sum(len(o.data.polygons) for o in meshes):6} faces  {os.path.getsize(os.path.join(OUT, n + ".fbx")) >> 10:5} KB  ' + ' '.join(o.name for o in meshes), flush=True)
