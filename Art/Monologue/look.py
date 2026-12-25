"""Quick previews: python3 look.py out.png lair [floor], or the name of anything in traps.py or cast.py."""
import sys, json
from base import *
import lair


def lights():
    for p, w, d, watts, col, face in lair.LAMPS:
        l = bpy.data.lights.new('L', 'AREA'); l.shape, l.size, l.size_y, l.energy, l.color = 'RECTANGLE', w, d, watts, [c ** 2.2 for c in col]
        o = bpy.data.objects.new('L', l); o.location = p; bpy.context.scene.collection.objects.link(o)
        way = Vector((-face[0], face[1], face[2]))
        o.rotation_euler = way.to_track_quat('-Z', 'Y').to_euler(); o.visible_camera = False


def eye(x, h, z, tx, th, tz, fov=40):
    c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); bpy.context.scene.collection.objects.link(c)
    c.data.sensor_fit, c.data.angle, c.data.clip_end = 'VERTICAL', math.radians(fov), 500
    c.location = spot(x, h, z); c.rotation_euler = (spot(tx, th, tz) - c.location).to_track_quat('-Z', 'Y').to_euler()
    return c


def scene(models):
    kit.clear()
    for make in models:
        m = make()
        m.objects(parent=False)
    lights()


if __name__ == '__main__':
    out, what = sys.argv[1], sys.argv[2]
    if what == 'lair':
        scene([lair.Lair])
        f = sys.argv[3] if len(sys.argv) > 3 else 'all'
        s = int(sys.argv[4]) if len(sys.argv) > 4 else 24
        if f == 'all': cam = eye(-1, 12.5, -52, -1, 12.5, 0, 40)
        elif f == 'stage': cam = eye(10.2, 22.2, -6.5, 12.2, 22.4, 1, 48)
        else:
            f, x = float(f.split(',')[0]), float(f.split(',')[1]) if ',' in f else 0
            cam = eye(x, f * PITCH + 2.9, -11.5, x, f * PITCH + 1.9, 0, 40)
        kit.render(out, cam, (1280, 720), s, (0.03, 0.035, 0.05), 0.6)
    elif what == 'props':
        import traps
        kit.clear(); m = Model('All')
        for i, (n, x, z) in enumerate((('Press', -4.6, 0), ('Hatch', -2.8, 0), ('SharkLid', 1.2, 0), ('LaserHead', 1.8, 0), ('Door', 3.0, 1.5), ('Button', 2.2, -1), ('Podium', 3.6, -1), ('Monitor', 5.4, 1), ('Siren', 6.6, 0))):
            m.merge(traps.THINGS[n](), move(*spot(x, 1.4 if n in ('Monitor', 'LaserHead', 'Siren') else 0.2, z)))
        m.merge(traps.ButtonCap(), move(*spot(2.2, 1.16, -1)))
        _, objs = m.objects(); kit.picture(out, objs, (1280, 620), (0.12, 1, 0.3), 16, Vector((-0.8, 0, 1.5)), 13.5, 50, 0.5)
    else:
        import cast
        kit.clear()
        shots = {'hero': (cast.Hero, 1.84), 'villain': (cast.Villain, 1.92), 'henchman': (cast.Henchman, 1.76), 'cat': (cast.Cat, 0.42), 'shark': (cast.Shark, 0.9)}
        make, tall = shots[what]
        m = make(); m = m[0] if isinstance(m, tuple) else m
        if what == 'hero' and 'shades' in sys.argv:
            m.part = 'Head'; m.merge(cast.Shades(), move(0, 0, 1.72 * 1.84 / 1.8), part='Head')
        _, objs = m.objects()
        print(what, m.faces(), 'triangles')
        size = (420, 640)
        if 'face' in sys.argv: kit.picture(out, objs, (560, 560), (0.45, -1, 0.06), 20, Vector((0, -0.02, tall * 0.945 - 0.03)), 1.05, 50, 0.5)
        elif what in ('cat', 'shark'): kit.picture(out, objs, (560, 480), (0.75, -1, 0.35), 20, Vector((0, 0, tall * 0.4 if what == 'cat' else 0)), 1.6 if what == 'cat' else 5, 50, 0.5)
        else: kit.picture(out, objs, size, (0.5 if 'back' not in sys.argv else 0.6, -1 if 'back' not in sys.argv else 1, 0.12), 20, Vector((0, 0, tall / 2)), 4.0, 50, 0.5)
