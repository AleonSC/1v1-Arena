"""python3 shots.py now|media|lounge|hearth [game eye plan ...] [samples] [--small]"""
from layouts import *
import games, hall, look

EYE = ((-2.25, 1.62, -2.1), (0.85, 0.62, 1.1), 62)  # where the hallway comes in
BACK = {'lounge': ((-0.40, 1.75, 2.30), (0.85, 0.50, -0.9), 66)}  # from the front door, or from behind the shelf that stands in the way there


def shoot(name, views, samples, size):
    for v in views:
        kit.clear(); p = build(name); m = Model('Room')
        for x in (room.Shell(), room.Hanging(), p.m, room.Sky()): m.merge(x, Matrix.Identity(4))
        (x, z, a), (step, y, front) = HOME['things']['GameShelf'], HOME['boxes']
        for k, b in enumerate(games.BOXES): m.merge(games.only(b), standing(x + games.along(k, step), front, y, a), part='Near')
        F, M = HOME['fridge'][:3], HOME['micro']; put = lambda where, *parts: m.merge(kitchen.only(kitchen.Kitchen(), *parts), kitchen.PLACE @ where)
        put(standing(F[0] - F[2] / 2 + 0.012, F[1] - 0.05), 'FridgeDoor'); put(standing(M[0] + M[2] / 2 - 0.010, M[1] - 0.014, M[9 - 4] + 0.012), 'MicroDoor')
        if v == 'game':
            for k in [k for k in m.bins if k[0] in ('Near', 'Bed', 'Hall')]: del m.bins[k]
        _, made = m.objects(); d = room.Door(); r, more = d.objects(); r.location = spot(room.DOOR_X - room.DOOR_W / 2 + 0.015, DEEP + 0.06, 0)
        for o in made:
            if o.name.startswith('Sky'): o.visible_shadow = o.visible_diffuse = False
        s = bpy.data.materials.get('Screen')
        if s: b = [n for n in s.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'][0]; b.inputs['Emission Color'].default_value = (0.3, 0.5, 1, 1); b.inputs['Emission Strength'].default_value = 0.6
        sc = bpy.context.scene
        def lamp(kind, at_, power, big, col, to=None):
            l = bpy.data.lights.new('L', kind); l.energy, l.color = power, col; setattr(l, 'size' if kind == 'AREA' else 'shadow_soft_size', big); o = bpy.data.objects.new('L', l); o.location = at_; sc.collection.objects.link(o)
            if to is not None: o.rotation_euler = (to - o.location).to_track_quat('-Z', 'Y').to_euler()
        for _, kind, at_, e, big, c in room.lamps()[2:]: lamp(kind, at_, e, big, c)
        lamp('POINT', hall.lights()[1], 9, 0.06, (1.0, 0.86, 0.62))
        for at_, e, c, big in p.lights: lamp('POINT', at_, e, big, c)
        if v == 'plan':
            for o in made + more:  # no ceiling, nor what's above your head
                if o.type == 'MESH':
                    bm = bmesh.new(); bm.from_mesh(o.data); w = o.matrix_world; bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=w.inverted() @ Vector((0, 0, 1.96)), plane_no=(0, 0, 1), clear_outer=True); bm.to_mesh(o.data); bm.free()
            lamp('AREA', Vector((0, 0, 5)), 330, 5.0, (1.0, 0.93, 0.84), Vector((0, 0, 0)))
            c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(c); c.location = spot(0, 0, 9); c.rotation_euler = (0, 0, math.pi); c.data.type = 'ORTHO'; c.data.ortho_scale = 6.7
            view, wh = c, (size[1] * 6 // 5, size[1])
        else: view, wh = look.camera(*(look.VIEWS['room'] if v == 'game' else BACK.get(name, ((-2.0, 1.75, 2.05), (0.75, 0.55, -1.0), 62)) if v == 'back' else EYE), size), size
        kit.render(os.path.join(WORK, f'{name}-{v}.png'), view, wh, samples, (0.012, 0.013, 0.02), exposure={'game': 1.0, 'plan': 0.2}.get(v, 1.4))


if __name__ == '__main__':
    a = sys.argv[1:]; size = (720, 405) if "--small" in a else (1440, 810); a = [x for x in a if x[0] != '-']; n = int(a.pop()) if a[-1].isdigit() else 32
    shoot(a[0], a[1:] or ['game', 'eye', 'back', 'plan'], n, size)
