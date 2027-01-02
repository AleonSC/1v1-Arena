"""Pictures of the models, for whoever is working on them: python look.py junk|diver|hands|furnace|pit [name] -> work/*.png"""
from base import *

what = sys.argv[1]
kit.clear()
if what == 'junk':
    import junk
    names = sys.argv[2:]
    all_ = {n: p for n, p in junk.everything().items() if not names or n in names}
    obs, i, total = [], 0, 0
    wide = max(1, math.ceil(len(all_) ** 0.5 * 1.3))
    for name, p in all_.items():
        root, made = p.objects(show=True)
        root.location = (i % wide * 0.72, -(i // wide) * 0.8, 0)
        root.rotation_euler = (0, 0, 0.35)
        obs += made; i += 1; total += p.faces()
        print(f'{name:10} {p.faces():5} triangles')
    print('all', total)
    bpy.context.view_layer.update()
    kit.picture(os.path.join(WORK, 'junk.png'), obs, size=(1700, 1200), view=(0.0, -1, 0.75), samples=20, far=6.6 if not names else None, lens=50, world=0.8)
else:
    module = __import__(what)
    module.look(*sys.argv[2:])
