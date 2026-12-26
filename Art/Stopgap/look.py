"""Pictures of the models, for whoever is working on them: python look.py junk|people|outhouse|scenery [name ...] -> work/*.png"""
from bench import *

what = sys.argv[1]
kit.clear()


def sheet(all_, path, wide, step, turn=0.5, **k):
    """All of them in rows."""
    obs, i, total = [], 0, 0
    for name, p in all_.items():
        root, made = p.objects(show=True)
        lo, hi = bounds(p)
        root.location = (i % wide * step[0], -(i // wide) * step[1], -lo.z)
        root.rotation_euler = (0, 0, turn)
        obs += made; i += 1; total += p.faces()
        print(f'{name:12} {p.faces():6} triangles   {hi.x - lo.x:.2f} {hi.z - lo.z:.2f} {hi.y - lo.y:.2f}   middle {-(lo.x + hi.x) / 2:.2f} {(lo.z + hi.z) / 2:.2f} {-(lo.y + hi.y) / 2:.2f}')
    print('all', total)
    bpy.context.view_layer.update()
    kit.picture(path, obs, **k)


if what == 'junk':
    import junk
    names = sys.argv[2:]
    all_ = junk.everything(names or None)
    wide = min(7, max(1, math.ceil(len(all_) ** 0.5 * 1.2)))
    sheet(all_, os.path.join(WORK, 'junk.png'), wide, (2.6, 3.4), turn=1.0, size=(1700, 1300), view=(0.0, -1, 0.9), samples=16, lens=60, world=0.8)
elif what == 'scenery':
    import scenery
    all_ = scenery.everything()
    all_ = {n: p for n, p in all_.items() if not sys.argv[2:] or n in sys.argv[2:]}
    sheet(all_, os.path.join(WORK, 'scenery.png'), 4, (4.6, 5.2), turn=0.5, size=(1600, 1200), view=(0.0, -1, 0.5), samples=16, lens=50, world=0.8)
else:
    __import__(what).look(*sys.argv[2:])
