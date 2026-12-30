"""What stands behind the mock-ups: Updraft's evening, near enough, from where its cameras are (FoldView.cs). The town is the menu
picture's (Art/Updraft/menu.py), the players are the living room's (Art/Den/people.py).

    python3 scene.py fold|fly|tally [share of 1920x1080] [samples]      into work/

Needs bpy, numpy and scipy, and `dotnet run` in Tools/KidPoses once, for the poses."""
import math, os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); ART = os.path.join(HERE, '..', '..', 'Art'); WORK = os.path.join(HERE, 'work'); os.makedirs(WORK, exist_ok=True)
sys.dont_write_bytecode = True; sys.path[:0] = [os.path.join(ART, 'Updraft'), os.path.join(ART, 'Den')]
import bpy
import numpy as np
from mathutils import Matrix, Vector
import menu
V = Vector
which = sys.argv[1]; share = float(sys.argv[2]) if len(sys.argv) > 2 else 1.0; samples = int(sys.argv[3]) if len(sys.argv) > 3 else 64
FLOOR, TALL = 74.0, 1.4

bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
link = sc.collection.objects.link


def sun(energy, color, angle, way):
    L = bpy.data.lights.new('sun', 'SUN'); L.energy, L.color, L.angle = energy, color, angle
    o = bpy.data.objects.new('sun', L); o.rotation_euler = V(way).to_track_quat('Z', 'Y').to_euler(); link(o); return L


def lamp(at, to, energy, size, color):
    L = bpy.data.lights.new('lamp', 'AREA'); L.energy, L.size, L.color = energy, size, color
    o = bpy.data.objects.new('lamp', L); o.location = at; o.rotation_euler = (V(to) - V(at)).to_track_quat('-Z', 'Y').to_euler(); link(o)


def eye(at, to, fov, roll=0):
    c = bpy.data.objects.new('eye', bpy.data.cameras.new('eye')); link(c); sc.camera = c
    c.data.sensor_fit = 'VERTICAL'; c.data.angle_y = math.radians(fov); c.data.clip_start, c.data.clip_end = 0.05, 9000
    c.matrix_world = Matrix.Translation(at) @ (V(to) - V(at)).to_track_quat('-Z', 'Y').to_matrix().to_4x4() @ Matrix.Rotation(math.radians(roll), 4, 'Z')


def stuff(name, color, rough=.7, metal=0.0, glow=0.0, glass=False):
    m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*color, 1); b.inputs['Roughness'].default_value, b.inputs['Metallic'].default_value = rough, metal
    if glow: b.inputs['Emission Color'].default_value, b.inputs['Emission Strength'].default_value = (*color, 1), glow
    if glass: b.inputs['Alpha'].default_value = .10
    return m


def box(a, b, m):
    v = [(x, y, z) for z in (a[2], b[2]) for x, y in ((a[0], a[1]), (b[0], a[1]), (b[0], b[1]), (a[0], b[1]))]
    menu.solid(v, [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], [m], [0] * 6)


def tube(points, r, m):
    c = bpy.data.curves.new('way', 'CURVE'); c.dimensions = '3D'; c.bevel_depth = r; s = c.splines.new('POLY'); s.points.add(len(points) - 1)
    for p, q in zip(s.points, points): p.co = (*q, 1)
    c.materials.append(m); o = bpy.data.objects.new('way', c); link(o); return o


def balcony():
    dice = np.random.RandomState(5); boards = [stuff(f'board{i}', tuple(np.array((.27, .13, .06)) * k), .55) for i, k in enumerate((.75, .9, 1.05))]
    dark, brass, glass = stuff('dark', (.03, .03, .035), .4, .5), stuff('brass', (.62, .34, .12), .3, .9), stuff('glass', (.8, .85, .9), .05, 0, 0, True)
    for i in range(80): box((-8 + i * .2 + .006, 0, FLOOR - .05), (-8 + i * .2 + .194, 5, FLOOR), boards[dice.randint(3)])
    for i in range(11): box((-8 + i * 1.6 - .028, 4.9, FLOOR), (-8 + i * 1.6 + .028, 4.956, FLOOR + 1), dark)
    box((-8, 4.87, FLOOR + .97), (8, 4.98, FLOOR + 1.04), brass); box((-8, 4.915, FLOOR + .08), (8, 4.945, FLOOR + .11), dark); box((-8, 4.925, FLOOR + .1), (8, 4.93, FLOOR + .95), glass)
    # A string of lights over their heads.
    bulb = stuff('bulb', (1, .62, .25), .5, 0, 9); wire = []
    for i in range(61):
        t = i / 60 * 4; k = t % 1 if t < 4 else 1; p = V((-7.4 + 3.7 * t, 4.4, FLOOR + 2.72 - .36 * 4 * k * (1 - k))); wire.append(p)
        if i % 3 == 0: bpy.ops.mesh.primitive_uv_sphere_add(radius=.035, segments=12, ring_count=8, location=p - V((0, 0, .05))); bpy.context.object.data.materials.append(bulb)
    tube(wire, .006, dark)


def kids(poses, spots, turns):
    import people
    wear = dict(Hat=1, Hair=0, Top=0, Legs=0, Shoes=0, Skin=1), dict(Hair=2, Dye=2, Top=12, Legs=2, Shoes=1, Skin=0)
    for o, pose, at, a in zip(wear, poses, spots, turns):
        old = set(bpy.data.objects); people.guest(o, pose, (0, 0, 0)).objects(parent=False)
        m = Matrix.Translation(at) @ Matrix.Rotation(math.radians(a), 4, 'Z') @ Matrix.Scale(TALL, 4)
        for ob in set(bpy.data.objects) - old: ob.matrix_world = m @ ob.matrix_world


menu.sky(); menu.town()
sun(4.6, (1.0, .60, .30), .02, menu.SUN); sun(1.5, (.62, .62, 1.0), 1.0, (-.3, -1, .9))
RED, BLUE = menu.RED, menu.BLUE
if which == 'fold':
    balcony(); kids(('fold.0', 'fold.1'), ((-1.12, 3.35, FLOOR), (1.12, 3.35, FLOOR)), (0, 0))
    lamp((0, -.6, FLOOR + 3.2), (0, 3.4, FLOOR + 1), 150, 2.5, (1, .78, .60))
    menu.plane(RED, .30, .56, .24, .27, 14, .10, V((-1.12 + .20, 2.72, FLOOR + 1.14)), (38, 0, 205))
    menu.plane(BLUE, .25, .64, .18, .42, 14, .10, V((1.12 - .20, 2.72, FLOOR + 1.14)), (38, 0, 155))
    eye((0, .25, FLOOR + 1.75), (0, 3.2, FLOOR + .80), 46)
elif which == 'fly':
    at = V((3, 96, 58)); menu.plane(RED, .66, .92, .40, .50, 13, .17, at, (-4, 10, -6))
    eye(at + V((-.15, -2.15, .85)), at + V((.45, 5, -.55)), 62, 3)
    # Where it has been, and the gust that has just caught it.
    tube([at + V((-.05 * k * k - .02 * k, -.5 - k * .25, .02 * k)) for k in range(5)], .006, stuff('trail', (1, .36, .32), .5, 0, 1.6))
else:
    bpy.context.view_layer.update(); ground = bpy.context.evaluated_depsgraph_get()
    def way(color, x0, x1, far, sag, waves):
        x1, spot = next((x, p) for d in range(60) for x in (x1 + d, x1 - d) for p in [sc.ray_cast(ground, V((x, far, 300)), V((0, 0, -1)))[1]] if 8 < p.z < 45); end = spot.z + .8; pts = []
        for i in range(121):
            t = i / 120; pts.append(V((x0 + (x1 - x0) * (t * t * (3 - 2 * t)) + 7 * math.sin(t * 5) * t * (1 - t), 4 + (far - 4) * t, FLOOR + (end - FLOOR) * (t ** sag) + waves * math.sin(t * 22) * (1 - t) ** 1.5)))
        tube(pts, .7, stuff('way', color, .5, 0, 1.15)); bpy.ops.mesh.primitive_uv_sphere_add(radius=1.9, location=pts[-1]); bpy.context.object.data.materials.append(stuff('end', (1, .93, .85), .5, 0, 3)); return pts[-1]
    ends = way((1, .10, .07), -.8, -8, 262, 1.15, 3.2), way((.05, .30, 1), .8, 15, 318, 1.5, 1.2); print('ends', ends)
    box((-8.5, -14, 0), (8.5, 5, FLOOR), menu.plain((.36, .27, .22)))
    back = V((.70, -.10, .62)).normalized(); mid = V((3, 165, 10)); eye(mid + back * 265, mid, 46)
sc.render.resolution_x, sc.render.resolution_y = round(1920 * share), round(1080 * share)
menu.shoot(os.path.join(WORK, which + '.png'), samples, False)
if which == 'tally':
    from bpy_extras.object_utils import world_to_camera_view as seen
    print([(round(p.x, 3), round(1 - p.y, 3)) for p in (seen(sc, sc.camera, V(e)) for e in ends)])
