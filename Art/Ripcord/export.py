"""Makes every model of Ripcord, one FBX each, in Assets/Resources/Ripcord, and the pictures on the cards:

    python3 export.py                  all of them
    python3 export.py Phoenix Canyon   only these
    python3 export.py Cards            only the cards; Cards:Flat+Gum paints only those two anew
"""
from base import *
import beasts, blades, launcher, places

ALL = {**blades.LAYERS, **blades.RINGS, **blades.TIPS, 'Launcher': launcher.Launcher, 'Cord': launcher.Cord, **launcher.CORDS}
ROWS = (list(blades.LAYERS), list(blades.RINGS), list(blades.TIPS), list(launcher.CORDS))  # as the enums in Rules.cs go
CELL = 256


def model(n):
    kit.clear()
    m = ALL[n]()
    m.hollow()
    if n in blades.LAYERS or n in blades.RINGS:
        m.blur(0.0 if n in blades.LAYERS else 0.4)
    root, meshes = m.objects()
    kit.export(n, [root] + meshes)
    print(f'{n:9} {m.faces():6} triangles in {len(meshes):2} parts  {os.path.getsize(os.path.join(OUT, n + ".fbx")) >> 10:5} KB', flush=True)


def place(n):
    kit.clear()
    root = bpy.data.objects.new(n, None)
    bpy.context.scene.collection.objects.link(root)
    made = places.PLACES[n]()
    for ob in made:
        ob.parent = root
    kit.export(n, [root, *made])
    print(f'{n:9} {sum(len(p.vertices) - 2 for o in made for p in o.data.polygons):6} triangles in {len(made):2} parts  {os.path.getsize(os.path.join(OUT, n + ".fbx")) >> 10:5} KB', flush=True)


def spirit(n):
    kit.clear()
    root = bpy.data.objects.new(n + 'Spirit', None)
    bpy.context.scene.collection.objects.link(root)
    ob = beasts.make(n)
    del ob['moves']
    ob.parent = root
    kit.export(n + 'Spirit', [root, ob])
    print(f'{n + "Spirit":14} {os.path.getsize(os.path.join(OUT, n + "Spirit.fbx")) >> 10:5} KB', flush=True)


def card(row, name, path):
    """One picture, on nothing."""
    kit.clear()
    PLAYER['now'] = '#dfe6f0'
    sc = bpy.context.scene
    sc.render.film_transparent = True
    if row == 0:
        ob = beasts.make(name)
        beasts.posed(ob, {'Phoenix': 2.6, 'Wyvern': 1.9, 'Stag': 3.9, 'Octopus': 3.9}.get(name, 0.8))
        beasts.lit(ob, name, 0.16)
        ob.matrix_world = kit.turn(0, 0, 34)
        objs, view = [ob], (0, -1, 0.45 if name in ('Phoenix', 'Wyvern') else 0.30)
    else:
        m = ALL[name]()
        m.hollow()
        root, objs = m.objects()
        view = ((0, -0.8, 1), (0, -1, -0.42), (0.25, -1, 0.12))[row - 1]  # a tip is seen from below
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ v.co for o in objs for v in o.data.vertices]
    d = Vector(view).normalized()
    q = (-d).to_track_quat('-Z', 'Y')
    flat = [q.inverted() @ p for p in pts]
    lo, hi = [min(p[i] for p in flat) for i in range(2)], [max(p[i] for p in flat) for i in range(2)]
    size = max(hi[0] - lo[0], hi[1] - lo[1]) * 1.06
    mid = q @ Vector(((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, sum(p.z for p in flat) / len(flat)))
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
    cam.data.type, cam.data.ortho_scale = 'ORTHO', size
    cam.location, cam.rotation_euler = mid + d * size * 4, q.to_euler()
    sc.collection.objects.link(cam)
    for p, e, c in (((-1, -1.2, 1.4), 30, (1, 0.93, 0.84)), ((1.5, 0.3, 0.7), 26, (0.6, 0.75, 1)), ((0.2, 1.4, 1.2), 34, (1, 1, 1))):
        L = bpy.data.lights.new('l', 'AREA'); L.energy, L.size, L.color = e * size * size, size * 0.7, c
        o = bpy.data.objects.new('l', L); o.location = mid + Vector(p).normalized() * size * 1.4
        o.rotation_euler = (mid - o.location).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(o)
    sc.view_settings.look = 'AgX - Punchy'
    kit.render(path, cam, (CELL, CELL), 48, (0.35, 0.38, 0.45))


def cards(only=None):
    sheet = np.zeros((CELL * len(ROWS), CELL * 6, 4), dtype=np.float32)
    for r, names in enumerate(ROWS):
        for c, n in enumerate(names):
            path = os.path.join(WORK, f'card_{n}.png')
            if not only or n in only or not os.path.exists(path):
                card(r, n, path)
            im = bpy.data.images.load(path)
            px = np.empty(CELL * CELL * 4, dtype=np.float32); im.pixels.foreach_get(px)
            sheet[CELL * (len(ROWS) - 1 - r):CELL * (len(ROWS) - r), CELL * c:CELL * (c + 1)] = px.reshape(CELL, CELL, 4)
    out = bpy.data.images.new('Cards', CELL * 6, CELL * len(ROWS), alpha=True)
    out.pixels.foreach_set(sheet.ravel())
    out.filepath_raw, out.file_format = os.path.join(OUT, 'Cards.png'), 'PNG'
    out.save()
    print('Cards', flush=True)


if __name__ == '__main__':
    names = sys.argv[1:] or list(ALL) + [n + 'Spirit' for n in beasts.FROM] + list(places.PLACES) + ['Cards']
    for n in names:
        if n.startswith('Cards'):
            cards(n[6:].split('+') if ':' in n else None)
        elif n in places.PLACES:
            place(n)
        elif n.endswith('Spirit'):
            spirit(n[:-6])
        else:
            model(n)
