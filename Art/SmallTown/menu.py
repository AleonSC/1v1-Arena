"""The menu's picture, from the street: a kid the size of a tin soldier runs off with a gem, and a giant looks for them through a magnifying glass.
Three pictures from the same eye (the town with the giant behind it, their hand with the glass, the kid), so that GameArt.cs can move them by themselves.
python menu.py draft for a quick look (work/), python menu.py for the real thing; a number after it: only that picture.

Where the laser on their head is and where it burns comes out too: GameArt.cs draws the beam. The kids are Art/Den's. kids.json has two of their poses (Stance.SmallTown.cs) and what they wear (Locker.cs), as Art/Den/people.py likes it."""
import json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('TOWN_WORK', os.path.join(HERE, 'work'))
DEN = os.path.join(HERE, '..', 'Den')
sys.dont_write_bytecode = True


def kids():
    """The runner and the giant, before the town's own workbench comes in: both have a base.py."""
    told = json.load(open(os.path.join(HERE, 'kids.json')))
    os.environ['DEN_WORK'] = os.path.join(WORK, 'den')
    os.makedirs(os.environ['DEN_WORK'], exist_ok=True)
    told['items']['Top'][2]['paint'] = '2f6fd0'  # the giant is blue here
    for name in ('poses', 'items'): json.dump(told[name], open(os.path.join(os.environ['DEN_WORK'], name + '.json'), 'w'))
    sys.path.insert(0, DEN)
    import people
    red, blue = told['outfits']
    red['Top'] = 0
    pose = told['poses']['Loom']
    wears = people.parts({'Pad': 0, 'Loose': 1, **blue})[0]
    # A hand by itself is one at the end of a straight arm, without the arm.
    x, y, z, *turn = pose['hand']
    up = people.Quaternion((turn[3], *turn[:3])) @ people.Vector((0, 1, 0))
    straight = {name + 'R': [*(people.Vector((x, y, z)) + up * far), *turn] for name, far in (('Hand', 0), ('Fore', people.B['fore']), ('Arm', people.B['fore'] + people.B['arm']))}
    hand = people.guest({'Loose': 1, **blue}, dict(pose, angry=False, stub=False, limbs={**pose['limbs'], **straight}), without=[p for p in wears if p != 'HandR'] + [pose['mouth']])
    body = people.guest({'Loose': 1, **blue}, 'Loom', without=['HandL', 'HandR'])
    made = people.guest(red, 'Run'), body, hand, *(people.placed(p) for p in (pose['limbs']['Head'], pose['glass'], pose['hand']))
    sys.path.remove(DEN)
    for name in [n for n, m in sys.modules.items() if os.path.dirname(os.path.abspath(getattr(m, '__file__', None) or '/')) == os.path.abspath(DEN)]: del sys.modules[name]
    return made


RUNNER, GIANT, HAND, HEAD, GLASS, WRIST = kids()
from bench import *
import gear, things, town

EYE, TO, WIDE = (-2.6, 0.55, 0.42), (-12.0, 0.35, 3.9), 97
RUN, LITTLE = (-4.25, 0.35), 0.72        # where the kid is, and how big
STAND, HUGE, FLOOR = (-60.0, 2.0), 100.0, -75.0
SPOT = (-5.9, -0.55)                     # what the laser burns
SKIN = '#9c5932'
MADE = {'Skin': 'Skin', 'Cloth': 'Cloth', 'Denim': 'Cloth', 'Plaid': 'Cloth', 'Glow': 'Glow', 'Rubber': 'Card'}


def dressed(guest, name, without=()):
    """One of the living room's kids, in the town's materials."""
    out = Piece(name)
    for (_, mat), b in guest.bins.items():
        if mat == 'Print': continue
        key = (name, MADE.get(mat, 'Plain'))
        t = out.bins.setdefault(key, {k: type(v)() for k, v in b.items()})
        n = len(t['v']); loops = len(t['c'])
        t['v'] += b['v']; t['f'] += [tuple(i + n for i in f) for f in b['f']]; t['c'] += b['c']; t['uv'] += [(0.0, 0.0)] * len(b['uv'])
        for k in b:
            if k in 'vfc' or k == 'uv': continue
            if k == 'e': t['e'] |= {tuple(i + n for i in e) if isinstance(e, tuple) else e for e in b['e']}
            elif isinstance(b[k], list): t[k] += b[k]
        out.gloss.setdefault(key, []).extend([0.75 if key[1] == 'Plain' else KINDS[key[1]][1]] * (len(t['c']) - loops))
    return out


def part(whole, name):
    q = Piece(name)
    q.bins = {k: v for k, v in whole.bins.items() if k[0] == name}; q.gloss = {k: v for k, v in whole.gloss.items() if k[0] == name}
    return q


def giant():
    """Without the hand that has the glass, and that hand. Where the laser comes out, too."""
    g = gear.gear()
    m = Matrix.Translation(T(*STAND, FLOOR)) @ spun(90) @ kit.scale(HUGE)
    big, hand = Piece('Big'), Piece('Hand')
    big.merge(dressed(GIANT, 'Big'), m, part='Big'); big.merge(part(g, 'Headset'), m @ HEAD, part='Big')
    at = m @ HEAD @ Vector(G(*gear.MUZZLE)); way = (T(*SPOT) - at).normalized(); side = way.cross(m.to_3x3() @ HEAD.to_3x3() @ Vector((0, 0, 1))).normalized()
    turn = Matrix((-side, -way, side.cross(way))).transposed().to_4x4()
    aimed = Matrix.Translation(at) @ turn @ kit.scale(HUGE) @ Matrix.Translation(-Vector(G(*gear.MUZZLE)))
    big.merge(part(g, 'Laser'), aimed, part='Big')
    hand.merge(dressed(HAND, 'Hand'), m, part='Hand'); hand.merge(part(g, 'Cuff'), m @ WRIST, part='Hand')
    hold = m @ GLASS @ kit.scale(0.0105)
    hand.merge(part(g, 'Glass'), hold, part='Hand')
    # Their eye, as it looks through that.
    q = Piece('Eye'); q.cyl((0, 0.05, 0), 5.7, 0.1, 'Skin', SKIN, seg=48, rot=(90, 0, 0)); q.ball((0, -0.2, 0), (2.9, 0.5, 4.3), 'Plain', '#0b0a0c', seg=28)
    for x, z, r in ((0.8, 1.6, 1.05), (-0.9, -1.9, 0.5)): q.ball((x, -0.62, z), (r, 0.16, r), 'Glow', '#ffffff', seg=16)
    q.tube([(-3.4, -0.2, 4.2), (0.4, -0.3, 4.6), (3.6, -0.2, 5.0)], [0.3, 0.55, 0.3], 'Plain', '#33261f', seg=8, smooth_path=3)
    hand.merge(q, hold, part='Hand')
    return big, hand, aimed @ Vector(G(gear.MUZZLE[0] + 0.03, gear.MUZZLE[1], 0.13))


def light(kind, where, power, color, to, size):
    l = bpy.data.lights.new('light', kind); l.energy, l.color = power, color
    if kind == 'SUN': l.angle = size
    else: l.size = size
    o = bpy.data.objects.new('light', l); o.location = T(*where)
    o.rotation_euler = (T(*to) - T(*where)).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.collection.objects.link(o)
    return o


def draw(size=900, samples=64, out=OUT, only=None):
    kit.clear()
    sc = bpy.context.scene
    back = []
    props = things.props()
    for p in town.build() + things.placed(props): back += p.objects(show=True)[1]
    big, hand, muzzle = giant()
    them = big.objects(show=True)[1]
    back += them
    wall = Piece('Wall'); wall.box((130, 0, 0), (2, 900, 1000), 'Plaster', '#5f8f93'); wall.box((60, 0, -14), (260, 260, 24), 'Wood', '#a8703c'); back += wall.objects(show=True)[1]
    over = hand.objects(show=True)[1]
    kid = Piece('Kid'); kid.merge(dressed(RUNNER, 'Kid'), put(*RUN, 52, 0.03, LITTLE) @ kit.turn(13, 0, 0), part='Kid')
    things.painted(props, 'Gem', '#25d8ff', '#25d8ff', kid, put(RUN[0] + 0.30, RUN[1] + 0.20, 40, 0.42, 0.36) @ kit.turn(12, 14, 0), 'Kid')
    me = kid.objects(show=True)[1]

    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam)
    cam.location, cam.data.angle, cam.data.clip_end, cam.data.clip_start = T(*EYE), math.radians(WIDE), 900, 0.05
    cam.rotation_euler = (T(*TO) - T(*EYE)).to_track_quat('-Z', 'Y').to_euler()
    light('SUN', (30, -34, 46), 3.6, (1.0, 0.90, 0.74), (0, 0, 0), 0.05)
    light('AREA', (10, -4, 9), 900, (0.75, 0.86, 1.0), (-5, 0, 0.5), 8)
    light('AREA', (-4, -30, 60), 60000, (1.0, 0.86, 0.68), (-58, 0, 38), 30)  # the giant's face
    light('AREA', (SPOT[0], SPOT[1], 1.2), 60, (1.0, 0.45, 0.15), (*SPOT, 0), 0.8)  # where it burns
    sc.render.resolution_x = sc.render.resolution_y = size
    bpy.context.view_layer.update()
    from bpy_extras.object_utils import world_to_camera_view as seen
    for name, q in (('laser', muzzle), ('spot', T(*SPOT, 0.02))): a = seen(sc, cam, q); print(name, round((a.x - 0.5) * 330, 1), round((0.5 - a.y) * 330, 1))
    sc.view_settings.look = 'AgX - Medium High Contrast'
    for i in range(3) if only is None else [only]:
        for j, layer in enumerate((back, over, me)):
            for o in layer: o.visible_camera = j == i
        for o in them:  # what of the hand is behind them isn't to be seen
            if i == 1: o.visible_camera = True
            o.is_holdout = i == 1
        for o in back: o.visible_shadow = o.visible_diffuse = o.visible_glossy = i != 1
        sc.render.film_transparent = i > 0
        sc.render.image_settings.color_mode = 'RGBA' if i else 'RGB'
        kit.render(os.path.join(out, f'Menu{i}.png'), cam, (size, size), samples, (0.30, 0.40, 0.46), 0.35)


if __name__ == '__main__':
    one = [int(a) for a in sys.argv[1:] if a.isdigit()]
    draw(**(dict(size=420, samples=10, out=WORK) if 'draft' in sys.argv else {}), only=one[0] if one else None)
