"""Quick pictures while modelling: python3 look.py out.png Kiln [forms] [samples]. All five forms side by side, or only those given."""
import sys, time
from base import *
import base, clean, kiln, tarn

MAKE = {'Kiln': (clean.Kiln, kiln.REST), 'Tarn': (clean.Tarn, tarn.REST)}


def stand(model, rest, form, x, turned=0.0, spread=14):
    """Puts the parts of one form on their joints, arms a little out."""
    made = []
    base.now[:] = [model.name, form]
    root, parts = model.objects()
    w = Matrix.Translation((x, 0, 0)) @ Matrix.Rotation(math.radians(turned), 4, 'Z')
    root.matrix_world = w
    for o in parts:
        name = o.name.split('_')[0].split('.')[0]
        part, forms = (name.split('-') + [''])[:2]
        if forms and str(form) not in forms:
            bpy.data.objects.remove(o); continue
        joint = Matrix.Translation(rest.get(part, rest['Chest']))
        if part[:-1] in ('Upper', 'Fore'):
            s = 1 if part[-1] == 'L' else -1
            up = Vector(rest['Upper' + part[-1]])
            swing = Matrix.Translation(up) @ Matrix.Rotation(math.radians(-spread * s), 4, 'Y') @ Matrix.Translation(-up)
            joint = swing @ joint
        o.matrix_parent_inverse = Matrix.Identity(4)
        o.matrix_local = joint
        made.append(o)
    return made


if __name__ == '__main__':
    t = time.time()
    out, who = sys.argv[1], sys.argv[2]
    forms = [int(c) for c in (sys.argv[3] if len(sys.argv) > 3 else '01234')]
    samples = int(sys.argv[4]) if len(sys.argv) > 4 else 24
    kit.clear()
    make, rest = MAKE[who]
    model = make()
    print(who, model.faces(), 'triangles', round(time.time() - t, 1), 's', flush=True)
    objs = []
    for i, f in enumerate(forms):
        objs += stand(model, rest, f, (i - (len(forms) - 1) / 2) * 1.45, 24 if i % 2 == 0 else -24)
    bpy.context.view_layer.update()
    back = 'back' in sys.argv
    kit.picture(out, objs, (380 * len(forms) if len(forms) > 1 else 760, 760), view=(0.05, 1 if back else -1, 0.12), samples=samples, target=(0, 0, 1.05), far=1.0 + 2.1 * len(forms) ** 0.92 if len(forms) > 1 else 3.4, lens=50, world=0.6)
    print(round(time.time() - t, 1), 's')
