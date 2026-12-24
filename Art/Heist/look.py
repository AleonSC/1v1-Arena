"""python3 look.py sheet.png Name [Name ...]: a quick picture of some models side by side."""
import sys, time
import kit, props
kit.clear()
out, names = sys.argv[1], sys.argv[2:]
x, all_ = 0, []
for n in names:
    t = time.time()
    m = getattr(props, n)()
    root, made = m.objects()
    lo = min(v.co.x for o in made for v in o.data.vertices); hi = max(v.co.x for o in made for v in o.data.vertices)
    for o in made:
        o.location.x = x - lo
    x += (hi - lo) * 1.12 + 0.02
    all_ += made
    print(f'{n}: {m.faces()} triangles, {hi - lo:.2f} wide, {time.time() - t:.1f}s', flush=True)
kit.bpy.context.view_layer.update()
kit.picture(out, all_, (1500, 700), view=(-0.25, -1, 0.3), samples=16)
