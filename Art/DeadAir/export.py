"""Makes every model that moves, one FBX each, in Assets/Resources/DeadAir:

    python3 export.py               all of them
    python3 export.py Crt Boarder   only these

The ship itself, with its lighting, is made by light.py.
"""
from base import *
import crew, props


def lamps(model):
    """White lamps take whatever colour the game gives them: see DeadAirModel.Glow."""
    for (part, mat), b in model.bins.items():
        if mat == 'Glow': b['c'] = [(c[0], c[1], c[2], 1.0 if c[:3] == (1, 1, 1) else 0.0) for c in b['c']]


def one(name, make, skinned=False):
    kit.clear()
    model, skel = make() if skinned else (make(), None)
    model.name = name; lamps(model)
    root, meshes = crew.rig(model, skel, name) if skinned else model.objects()
    kit.export(name, [root] + meshes)
    print(f'{name:10} {sum(len(p.vertices) - 2 for o in meshes for p in o.data.polygons):6} triangles  {os.path.getsize(os.path.join(OUT, name + ".fbx")) >> 10:5} KB  ' + ' '.join(o.name for o in meshes), flush=True)


ALL = {f.__name__: (f, False) for f in props.MOVING + crew.HANDS}
ALL.update(Boarder=(crew.Boarder, True), Operator=(crew.Operator, True))

if __name__ == '__main__':
    for n in sys.argv[1:] or ALL: one(n, *ALL[n])
