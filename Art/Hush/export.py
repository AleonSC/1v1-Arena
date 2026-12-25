"""Makes whatever moves or breaks in the station, and what people carry, one FBX each in Assets/Resources/Hush:

    python3 export.py                 all of them
    python3 export.py Gun Lamp        only these

The station and the train, with their light, are made by light.py; the people by people.py; the pictures by textures.py.
"""
from base import *
import station, things

ALL = {f.__name__: f for f in things.THINGS}
ALL.update(Lamp=station.lamp, LampBroken=lambda: station.lamp(False), Pane=station.glass, PaneBroken=lambda: station.glass(False), MachinesLit=lambda: station.machines('lit'),
           Leaf=station.leaf, Strip=station.strip, Tube=station.tube_)

if __name__ == '__main__':
    for n in sys.argv[1:] or ALL:
        kit.clear()
        model = ALL[n](); model.name = n
        root, meshes = model.objects()
        kit.export(n, [root] + meshes)
        v = np.array([p for b in model.bins.values() for p in b['v']])
        print(f'{n:12} {model.faces():6} triangles  {os.path.getsize(os.path.join(OUT, n + ".fbx")) >> 10:5} KB  {v.min(0).round(3)} {v.max(0).round(3)} ' + ' '.join(o.name for o in meshes), flush=True)
        if os.environ.get('SEE'): kit.picture(os.path.join(WORK, 'x' + n + '.png'), meshes, (360, 300), (0.9, -0.7, 0.4), 10)
