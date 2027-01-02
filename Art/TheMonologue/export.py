"""Makes every model that moves, one FBX each, in Assets/Resources/TheMonologue:

    python3 export.py              all of them, and Moves.txt
    python3 export.py Hero Press   only these

The lair itself, with its light, is made by light.py.
"""
import sys
from base import *
import cast, traps, moves


def one(name):
    kit.clear()
    if name in cast.CAST:
        import people
        root, meshes = people.rig(*cast.CAST[name](), name)
    else:
        m = {**cast.THINGS, **traps.THINGS}[name](); m.name = name
        root, meshes = m.objects()
    kit.export(name, [root] + meshes)
    print(f'{name:10} {sum(len(o.data.polygons) for o in meshes):6} faces  {os.path.getsize(os.path.join(OUT, name + ".fbx")) >> 10:5} KB  ' + ' '.join(o.name for o in meshes), flush=True)


if __name__ == '__main__':
    if len(sys.argv) == 1: moves.write()
    for n in sys.argv[1:] or [*cast.CAST, *cast.THINGS, *traps.THINGS]: one(n)
