"""A quick look, by moonlight or by day: python3 look.py Dojo+Earth 2 1.7 8  9 1.5 11  out.png [day] [draft]
From where, towards where (Unity's metres). Needs the .blend files export.py leaves in work/.
A whole village, with its doors and lanterns, by its name: python3 look.py Lake -24 1.6 -9  0 3 0  out.png"""
import sys
from base import *


def add(n, m=Matrix()):
    with bpy.data.libraries.load(os.path.join(WORK, n + '.blend')) as (src, dst): dst.objects = src.objects
    for o in dst.objects:
        if o: bpy.context.scene.collection.objects.link(o); o.matrix_world = m @ o.matrix_world


def spot(x, y, z, yaw=0.0): return Matrix.Translation(U(x, y, z)) @ Matrix.Rotation(math.radians(-yaw), 4, 'Z')


def whole(name, day):
    """One of the four in places.py, as MoonVillage.cs puts it together."""
    V = village(name); sc = bpy.context.scene
    for part, yaw in (('Earth', 0), ('Side', 0), ('Side', 180), ('Rest', 0), ('Trees', 0))[:4 if name == 'Town' else 5]: add(name + part, spot(0, 0, 0, yaw))
    add(name + 'Far' if name in ('Gorge', 'Temple') else 'Far')
    made = {}
    for n in ('Shoji', 'DoorWood', 'LampFloor', 'LampHanging', 'LampStone', 'LampAfloat'):
        before = set(bpy.data.objects); add(n); made[n] = [o for o in bpy.data.objects if o not in before and o.type == 'MESH']
    def put(n, m):
        for o in made[n]: c = o.copy(); c.parent = None; c.matrix_world = m @ o.matrix_world; sc.collection.objects.link(c)
    for h in V['houses']:
        if h['shut']: continue
        x0, x1, z0, z1 = h['x'], h['x'] + h['wide'], h['z'], h['z'] + h['deep']
        for bays, along, bx, bz in [(h['south'], 1, x0, z0), (h['north'], 1, x0, z1), (h['west'], 0, x0, z0), (h['east'], 0, x1, z0)] + [(b, ax, x0 + s, z0 + a) if ax else (b, ax, x0 + a, z0 + s) for ax, a, s, b in h['inner']]:
            for i, c in enumerate(bays):
                if c in 'SDW': put('DoorWood' if c == 'W' else 'Shoji', spot(bx + i + .5, h['floor'], bz) if along else spot(bx, h['floor'], bz + i + .5, 90))
    for l in V['lamps']:
        x, y, z = l['at']; put('Lamp' + l['kind'], spot(x, y - (.42 if l['kind'] == 'Floor' else 0), z))
        if day: continue
        o = bpy.data.objects.new('lamp', bpy.data.lights.new('lamp', 'POINT')); o.location = U(x, y - (.35 if l['kind'] == 'Hanging' else 0), z); o.data.energy = 26 if l['kind'] in ('Stone', 'Afloat') else 60; o.data.color = (1, .52, .19); o.data.shadow_soft_size = .1; sc.collection.objects.link(o)
    for obs in made.values():
        for o in obs: bpy.data.objects.remove(o)
    # Water, which the game makes itself: lake, river and falls
    m = bpy.data.materials.new('Water'); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (.01, .025, .04, 1); b.inputs['Roughness'].default_value = .15
    w = Model('Sheets', 1)
    if name == 'Lake': w.face((-60, 0, -60), (60, 0, -60), (60, 0, 60), (-60, 0, 60), 'Paint', '#ffffff', (0, 1, 0), cut=999)
    if name == 'Gorge': y = V['water']; w.face((-29, y, -1.6), (60, y, -1.6), (60, y, 5.4), (-29, y, 5.4), 'Paint', '#ffffff', (0, 1, 0), cut=999); w.face((-27.7, y, -.8), (-27.7, y, 3.9), (-28.6, 4.4, 3.4), (-28.6, 4.4, -.3), 'Paint', '#ffffff', (1, 0, 0), cut=999)
    for o in w.objects(False)[1]: o.data.materials[0] = m
    m = bpy.data.materials.get('Lamp')
    if m and not day: next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Emission Strength'].default_value = 3
    m = bpy.data.materials.get('Paper')
    if m and not day: b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); b.inputs['Emission Color'].default_value = (1, .5, .18, 1); b.inputs['Emission Strength'].default_value = .16


def load(names, day=False):
    kit.clear()
    for n in names.split('+'): whole(n, day) if n in ('Lake', 'Gorge', 'Temple', 'Town') else add(n)


def shot(path, eye, to, size=(960, 540), samples=16, day=False, lens=24, threads=0):
    sc = bpy.context.scene
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); cam.data.lens = lens
    cam.location = U(*eye); cam.rotation_euler = (U(*to) - U(*eye)).to_track_quat('-Z', 'Y').to_euler()
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sun.data.energy = 3.4 if day else .5; sun.data.angle = .02
    sun.data.color = (1, .95, .85) if day else (.62, .75, 1)
    sun.rotation_euler = U(-.52, .72, -.46).to_track_quat('Z', 'Y').to_euler()
    for o in (cam, sun): sc.collection.objects.link(o)
    if threads: sc.render.threads_mode, sc.render.threads = 'FIXED', threads
    kit.render(path, cam, size, samples, (.35, .42, .55) if day else (.012, .018, .035), 0 if day else 1.5)


if __name__ == '__main__':
    a = sys.argv
    load(a[1], 'day' in a[9:])
    shot(os.path.abspath(a[8]), [float(x) for x in a[2:5]], [float(x) for x in a[5:8]], day='day' in a[9:], threads=int(a[a.index('threads') + 1]) if 'threads' in a else 0, **(dict(size=(640, 360), samples=8) if 'draft' in a else {}))
