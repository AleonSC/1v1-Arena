"""Makes every model that moves, one FBX each, in Assets/Resources/Heist:

    python3 export.py            all of them
    python3 export.py Star Thief only these

The museum itself, with its lighting, is made by bake.py.
"""
import sys, os
import bpy
import kit, props, people


def lamps(model):
    """White lamps take whatever colour the game gives them: see HeistModel.Glow."""
    for (part, mat), b in model.bins.items():
        if mat == 'Glow':
            b['c'] = [(c[0], c[1], c[2], 1.0 if c[:3] == (1, 1, 1) else c[3]) for c in b['c']]


def one(name, make, skinned=False):
    kit.clear()
    made = make()
    if skinned:
        model, skel = made
        lamps(model)
        root, meshes = people.rig(model, skel, name)
    else:
        model = made
        model.name = name
        lamps(model)
        root, meshes = model.objects()
    kit.export(name, [root] + meshes)
    print(f'{name:12} {sum(len(o.data.polygons) for o in meshes):6} faces  {os.path.getsize(os.path.join(kit.OUT, name + ".fbx")) >> 10:5} KB  ' + ' '.join(o.name for o in meshes), flush=True)


ALL = {f.__name__: (f, False) for f in props.MOVING + people.HANDS + [people.Bag]}
ALL.update(Thief=(people.Thief, True), Guard=(people.Guard, True))

if __name__ == '__main__':
    for n in sys.argv[1:] or ALL:
        one(n, *ALL[n])
