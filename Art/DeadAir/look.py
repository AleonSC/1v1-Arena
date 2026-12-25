"""python3 look.py sheet.png Name [Name ...]: a quick picture of some models side by side."""
from base import *
import crew, props

kit.clear()
out, names, x, every = sys.argv[1], sys.argv[2:], 0, []
view = (-0.3, -1, 0.35)
if names[0].startswith('view='): view = tuple(map(float, names.pop(0)[5:].split(',')))
for n in names:
    m = (getattr(props, n, None) or getattr(crew, n))()
    if isinstance(m, tuple): m = m[0]
    made = m.objects()[1]
    lo = min(v.co.x for o in made for v in o.data.vertices); hi = max(v.co.x for o in made for v in o.data.vertices)
    for o in made: o.location.x = x - lo
    x += (hi - lo) * 1.12 + 0.02; every += made
    print(f'{n}: {m.faces()} triangles, {hi - lo:.2f} wide', flush=True)
bpy.context.view_layer.update()
kit.picture(out, every, (1100, 700), view=view, samples=8)
