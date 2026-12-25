"""Makes the models, one FBX each, in Assets/Resources/Broadside:

    python3 export.py              all of them
    python3 export.py Ship Bucket  only these
"""
import sys
from base import *
import crew, ship, world

ALL = {'Ship': lambda: ship.Ship().shaded(0.9, 0.3), 'Cannon': lambda: ship.Cannon().shaded(0.35, 0.4), 'Wheel': lambda: ship.Wheel().shaded(0.15, 0.5)}
ALL.update({f.__name__: f for f in (ship.Sail, ship.Flag, ship.Line)})
ALL.update({f.__name__: (lambda f=f: f().shaded(0.12, 0.45)) for f in crew.MOVING})
ALL.update({f.__name__: (lambda f=f: f().shaded(1.6, 0.4)) for f in (world.Rock1, world.Rock2, world.Island)})
ALL.update({f.__name__: f for f in (world.Splinters, world.Scraps, world.Shot, world.Gull)})

if __name__ == '__main__':
    for n in sys.argv[1:] or ALL:
        kit.clear()
        model = ALL[n]()
        model.name = n
        root, meshes = model.objects()
        kit.export(n, [root] + meshes)
        print(f'{n:10} {model.faces():6} triangles  {os.path.getsize(os.path.join(OUT, n + ".fbx")) >> 10:5} KB  ' + ' '.join(o.name for o in meshes), flush=True)
