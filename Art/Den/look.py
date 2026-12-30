"""Pictures for whoever works on the room, into work/: python3 look.py room|window|door|NAME [open] [samples]    open: the front door is"""
from base import *
import cabinet, games, lounge, hall, kitchen, nook, polaroid, props, room, shop

# Where from and where to (x, y, z as in Unity), and how wide.
VIEWS = {
    'near': ((1.4, 2.05, 2.0), (0.9, 0.9, -2.2), 62), 'window': ((1.2, 1.55, -0.9), (4.6, 1.0, 0.35), 52), 'door': ((-1.5, 1.7, -1.6), (-2.2, 1.05, 2.4), 45), 'room': ((0.45, 2.35, -5.75), (0.25, 0.65, 0.6), 42), 'left': ((3.6, 1.75, -0.9), (-2.4, 0.8, 0.3), 58), 'right': ((-0.4, 1.7, -1.9), (3.4, 0.7, 0.9), 62),
    'kitchen': ((-3.90, 1.75, -4.35), (-4.02, 0.92, 0.6), 44), 'fridge': ((-3.53, 1.30, 0.99), (-4.81, 0.93, 1.15), 50), 'counter': ((-3.6, 1.65, -1.9), (-4.5, 0.95, 0.6), 62), 'stove': ((-3.35, 1.25, -0.05), (-4.9, 1.05, -0.05), 62), 'table': ((-3.62, 1.55, -1.25), (-4.80, 0.72, -1.90), 52), 'bar': ((-0.9, 1.75, -1.0), (-3.3, 0.85, -0.95), 58), 'stool': ((-2.56, 1.38, -1.80), (-3.6, 0.95, -1.35), 66), 'tiny': ((-2.45, 1.40, -1.35), (-3.12, 1.08, -1.62), 44), 'hall': ((0.2, 1.7, 1.2), (-1.3, 1.0, -2.5), 56), 'couch': ((0.2, 1.6, 1.9), (0.5, 0.6, -1.2), 56),
    'nook': ((1.775, 2.25, -0.35), (1.775, 0.90, -3.5), 56), 'nookfront': ((1.25, 1.94, -4.33), (1.25, -0.14, -2.17), 64), 'games': ((0.72, 1.49, -3.17), (0.72, 1.16, -4.50), 50),
    'club': ((0.75, 1.80, -1.05), (1.75, 0.92, -3.9), 68), 'bench': ((1.05, 1.55, -2.70), (3.05, 0.80, -4.5), 60), 'both': ((0.85, 2.95, -7.45), (0.75, 0.60, -1.3), 42),  # and three to check it by
    'tv': ((1.9, 1.25, -0.3), (3.6, 0.80, 1.6), 52), 'shelf': ((2.7, 1.3, -1.4), (4.5, 1.0, -1.95), 56), 'floor': ((2.2, 1.9, -1.9), (2.1, 0.0, 0.7), 58), 'corner': ((0.4, 1.7, 1.9), (3.2, 0.4, -1.4), 52), 'fire': ((1.7, 1.35, -0.9), (1.85, 0.95, 2.4), 52), 'couch': ((3.4, 1.5, 1.0), (0.6, 0.45, -0.3), 50), 'back': ((-2.2, 1.6, 1.5), (0.2, 0.55, -0.4), 52),
    'hallway': ((-1.40, 1.85, -1.20), (-1.40, 0.33, -3.78), 64), 'hallfront': ((-1.40, 1.70, -5.70), (-1.40, 0.83, -2.83), 64), 'bathroom': ((-1.62, 1.15, -5.70), (0.3, 0.75, -6.35), 60), 'doorway': ((-1.35, 1.15, -4.57), (-4.5, 0.95, -4.77), 66),  # down it, up it, and through its doors
    'bedroom': ((-3.76, 1.62, -9.32), (-3.76, 0.72, -4.54), 46), 'plan': ((-3.76, 2.30, -8.62), (-3.76, 0.10, -6.02), 55), 'closet': ((-2.93, 1.40, -6.12), (-4.86, 0.72, -5.19), 46), 'nest': ((-2.45, 1.75, -6.92), (-4.3, 0.55, -4.67), 66),  # as the game shows them, from outside and to whoever gets changed
}


def camera(at_, to, fov, size):
    sc = bpy.context.scene; c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(c)
    a, b = spot(at_[0], at_[2], at_[1]), spot(to[0], to[2], to[1])
    c.location = a; c.rotation_euler = (b - a).to_track_quat('-Z', 'Y').to_euler()
    c.data.sensor_fit = 'VERTICAL'; c.data.angle = math.radians(fov); c.data.clip_start = 0.02
    if 'Pane' in bpy.data.materials:
        for i in range(3): bpy.data.materials['Pane'].node_tree.nodes['Eye'].inputs[i].default_value = at_[i]
    return c


def light(sets=('lamps', 'tv', 'moon')):
    sc = bpy.context.scene
    def lamp(kind, at_, power, size, col, to=None):
        l = bpy.data.lights.new('L', kind); l.energy, l.color = power, col
        if kind == 'AREA': l.size = size
        else: l.shadow_soft_size = size
        o = bpy.data.objects.new('L', l); o.location = at_; sc.collection.objects.link(o)
        if to is not None: o.rotation_euler = (to - o.location).to_track_quat('-Z', 'Y').to_euler()
    if 'lamps' in sets:
        for _, kind, p, e, s, c in room.lamps(): lamp(kind, p, e, s, c)
        lamp('POINT', hall.lights()[1], 9, 0.06, (1.0, 0.86, 0.62))
        for p, e, s, c in nook.neon(): lamp('AREA', p, e, s, c)
        for p, e, s, c in lounge.neon(room.sign_()): lamp('POINT', p, e, s, c)
    lamp('POINT', spot(*room.FIRE), 15, 0.10, (1.0, 0.45, 0.16))
    if 'tv' in sets: lamp('AREA', spot(*room.ahead_(0.03)), 9, 0.45, (0.55, 0.75, 1.0), spot(*room.ahead_(1)))


def scene(near=False, open_=False, fridge=False, closet=False, bed=False):
    kit.clear(); m = room.Everything(); (x, z, a), (step, y, front) = PLAN['things']['GameShelf'], PLAN['boxes']
    for k, b in enumerate(games.BOXES): m.merge(games.only(b), standing(x + games.along(k, step), front, y + nook.UP, a), part='Near')  # as they stand there with none on the table
    if not near:
        for k in [k for k in m.bins if k[0] in (('Near',) if bed else ('Near', 'Bed', 'Hall'))]: del m.bins[k]
    if near or bed: m.merge(hall.ClosetDoor(), Matrix.Translation(spot(hall.BX0 + 0.005, hall.CZ1 - 0.008)) @ turn(z=108 if closet else 0))
    # The fridge's door and the microwave's, and one of everything on the shelves.
    (x, front, wide), (mx, mfront, mwide, *_, top, px, py, pz) = PLAN['fridge'][:3], PLAN['micro']; put = lambda where, *parts: m.merge(kitchen.only(kitchen.Kitchen(), *parts), kitchen.PLACE @ where)
    put(standing(x - wide / 2 + 0.012, front - 0.05, 0, -88 if fridge else 0), 'FridgeDoor'); put(standing(mx + mwide / 2 - 0.010, mfront - 0.014, top + 0.012, 0), 'MicroDoor'); put(standing(px, pz, py - 0.012), 'Turntable')
    for i, f in enumerate(('Pizza0', 'Wings0', 'Cookie0', 'Soda0', 'Mac0', 'Garlic0')):
        y = PLAN['fridge'][7 + i // 2]; q = (x + (0.5 - i % 2) * PLAN['fridge'][5], PLAN['fridge'][6]); up = {'Soda0': 0.052, 'Mac0': 0.036}.get(f, 0.022)
        put(standing(*q, y + up) @ turn(z=0 if f in ('Soda0', 'Mac0') else 200), f)
        if up == 0.022: put(standing(*q, y), 'Plate')
    # The catalogue on the kitchen table, and the savings next to it.
    for parts, name in ((('Book', 'Pencil'), 'Catalogue'), (('Stash', 'Cash0', 'Cash1', 'Cash2', 'Cash3'), 'Stash')): x, z, a = PLAN['things'][name]; m.merge(kitchen.only(shop.Shop(), *parts), standing(x, z, PLAN['table'][2], a))
    _, made = m.objects()
    d = room.Door(); r, more = d.objects(); r.location = spot(room.DOOR_X - room.DOOR_W / 2 + 0.015, DEEP + 0.06, 0); r.rotation_euler = (0, 0, math.radians(-98 if open_ else 0))
    for o in made:
        if o.name.startswith('Sky'): o.visible_shadow = o.visible_diffuse = False
    s = bpy.data.materials.get('Screen')
    if s:
        b = [n for n in s.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'][0]; b.inputs['Emission Color'].default_value = (0.3, 0.5, 1, 1); b.inputs['Emission Strength'].default_value = 0.6
    return made + more


if __name__ == '__main__':
    what = sys.argv[1:] or ['room']; samples = 24
    if what[-1].isdigit(): samples = int(what.pop())
    if what[0] in VIEWS:
        scene(not any(w in ('room', 'both', 'kitchen', 'bedroom', 'plan') for w in what), 'open' in what, 'fridge' in what, 'closet' in what, 'bedroom' in what or 'plan' in what); light(); what = [w for w in what if w != 'open']
        for w in what:
            a, b, f = VIEWS[w]; size = (1280, 720) if len(what) == 1 else (800, 450)
            kit.render(os.path.join(WORK, w + '.png'), camera(a, b, f, size), size, samples, (0.012, 0.013, 0.02), exposure=0.6)
    else:
        for w in what:
            kit.clear(); _, o = (getattr(props, w, None) or getattr(nook, w, None) or getattr(hall, w, None) or getattr(kitchen, w, None) or getattr(cabinet, w, None) or getattr(polaroid, w, None) or getattr(room, w, None) or getattr(lounge, w, None) or (lambda: games.only(*w.split('+'))))().objects(); kit.picture(os.path.join(WORK, w + '.png'), o, (900, 700), samples=samples)
