"""Pictures for whoever works on the house, into work/:

    python3 look.py sheet NAME...      models side by side (from storage, or made by toys.py)
    python3 look.py VIEW... [samples]  the house, lit the way light.py lights it
"""
from base import *
import things


def made(name):
    try:
        import toys
        f = getattr(toys, name, None)
        if f: return f()
    except ImportError: pass
    return things.stored(name)


def sheet(names, path, samples=12, columns=6, apart=2.6, view=(0.55, -1, 0.75), lens=None):
    kit.clear(); out = []
    for i, n in enumerate(names):
        root, objs = made(n).objects(); root.location = (-(i % columns) * apart, i // columns * apart, 0); out += objs
    bpy.context.view_layer.update()
    rows = (len(names) + columns - 1) // columns
    kit.picture(path, out, (260 * min(columns, len(names)) + 60, 250 * rows + 60), view=view, samples=samples, lens=70)


# Where from and where to (x, y, z as in Unity), and how wide.
VIEWS = {
    'bedroom': ((1.5, 7.2, 0.6), (-0.2, 5.9, 12), 62), 'back': ((-0.5, 7.6, 20.5), (0.4, 5.6, 8), 62), 'hall': ((-3.6, 7.3, 24.2), (6.5, 6.0, 26.2), 62), 'stairs': ((16.9, 7.3, 27.9), (16.9, 2.6, 18), 66), 'up': ((17.4, 2.2, 13.2), (16.6, 3.6, 24), 66),
    'kitchen': ((18.6, 2.4, 12.6), (14.6, 0.9, 3), 64), 'counter': ((15.6, 2.3, 4.6), (11.6, 1.5, 8.2), 60), 'living': ((10.4, 2.7, -0.4), (0, 0.9, -0.6), 66), 'piano': ((7.6, 2.4, -1.2), (2.2, 0.8, 3.4), 62), 'couch': ((-6.2, 2.2, -0.9), (-13.7, 1.2, -0.5), 60),
}


def camera(at_, to, fov, size=None):
    sc = bpy.context.scene; c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(c)
    a, b = spot(at_[0], at_[2], at_[1]), spot(to[0], to[2], to[1]); c.location = a; c.rotation_euler = (b - a).to_track_quat('-Z', 'Y').to_euler()
    c.data.sensor_fit = 'VERTICAL'; c.data.angle = math.radians(fov); c.data.clip_start = 0.02
    return c


def house_scene():
    import house, light
    m, made = light.scene(); light.molten(((1, 0.30, 0.05),) * 3)
    for _, kind, p, e, s, c, to in house.lights(): light.lamp(kind, p, e, s, c, to)
    for o in made:
        if o.name.split('_')[-1] in ('Glow', 'Shade'): o.visible_shadow = False
    for t in house.PLAN['things']:  # what moves, where it starts
        if not t['moves']: continue
        model = made_(t['model']); hang = next((g for g in house.PLAN['grips'] if g['name'] == t['name']), None); at_ = hang['anchor'] if hang else t['at']; turned = t['turn']
        if t['name'] == 'Train':
            s = [s for s in house.PLAN['solids'] if s['name'] == 'Train'][house_scene.car]; house_scene.car += 1; at_, turned = (s['at'][0], s['at'][1] - 0.25, s['at'][2]), s['turn']
        root, _ = model.objects(); root.matrix_world = standing(at_[0], at_[2], at_[1], turned) @ scale(t['size'])


house_scene.car = 0
made_ = made


if __name__ == '__main__':
    what = sys.argv[1:]; samples = int(what.pop()) if what[-1].isdigit() else 12
    if what[0] == 'sheet': sheet(what[1:], os.path.join(WORK, 'sheet.png'), samples)
    else:
        house_scene(); size = (960, 540)
        for w in what: a, b, f = VIEWS[w]; kit.render(os.path.join(WORK, w + '.png'), camera(a, b, f), size, samples, (0, 0, 0), exposure=0.0)
