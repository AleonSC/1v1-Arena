"""The menu's picture, from the street: a kid the size of a tin soldier runs off with a gem, and a hand comes down behind them.
Three pictures from the same eye (the town with the giant behind it, the hand, the kid), so that GameArt.cs can move them by themselves.
python menu.py draft for a quick look (work/), python menu.py for the real thing; a number after it: only that picture.

The kids are Art/Den's. kids.json has two of their poses (Stance.SmallTown.cs) and what they wear (Locker.cs), as Art/Den/people.py likes it."""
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
    for limb in ('ArmR', 'ForeR', 'HandR'): told['poses']['Loom']['limbs'][limb][1] -= 5  # out of the way: reach() has a better one
    for name in ('poses', 'items'): json.dump(told[name], open(os.path.join(os.environ['DEN_WORK'], name + '.json'), 'w'))
    sys.path.insert(0, DEN)
    import people
    red, blue = told['outfits']
    red['Top'] = 0
    made = people.guest(red, 'Run'), people.guest(blue, 'Loom')
    sys.path.remove(DEN)
    for name in [n for n, m in sys.modules.items() if os.path.dirname(os.path.abspath(getattr(m, '__file__', None) or '/')) == os.path.abspath(DEN)]: del sys.modules[name]
    return made


RUNNER, GIANT = kids()
from bench import *
import hand, things, town

EYE, TO, WIDE = (-2.6, 0.55, 0.42), (-12.0, 0.35, 3.9), 97
RUN, LITTLE = (-4.25, 0.35), 0.72        # where the kid is, and how big
STAND, HUGE, FLOOR = (-60.0, 2.0), 100.0, -75.0
PALM, TILT = (-11.5, -4.1, 6.5), 14      # the middle of the hand, and how far its fingers are up
SKIN, SLEEVE = '#9c5932', '#2f6fd0'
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


def reach():
    """The giant's right hand and what it hangs on."""
    q, p = Piece('q'), Piece('Reach')
    things.painted(hand.hand(arm=False), 'Skin', SKIN, SKIN, q, Matrix.Identity(4), 'Skin')
    for (_, mat), b in q.bins.items():
        s = rgb(SKIN); b['c'] = [(c[0] * s[0], c[1] * s[1], c[2] * s[2], c[3]) for c in b['c']]
    m = Matrix.Translation(T(*PALM)) @ spun(68) @ kit.turn(-TILT, 0, 0)
    p.merge(q, m, part='Reach')
    p.part = 'Reach'
    wrist, elbow, shoulder = m @ G(0, 1.35, -6.0), T(-31, -12.5, 9.5), T(-60, -15, 16)
    p.tube([m @ G(0, 1.2, -3.4), m @ G(0, 1.3, -5.0), wrist, wrist.lerp(elbow, 0.3), wrist.lerp(elbow, 0.7), elbow, shoulder], [0.6, 1.36, 1.85, 2.1, 2.9, 3.6, 5.5], 'Skin', SKIN, seg=28, smooth_path=4)  # it starts inside the hand
    sleeve = [elbow.lerp(shoulder, t) for t in (0.45, 0.6, 1.0)]
    p.tube(sleeve, [6.6, 6.8, 8.6], 'Cloth', SLEEVE, seg=28)
    return p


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
    big = Piece('Big'); big.merge(dressed(GIANT, 'Big'), Matrix.Translation(T(*STAND, FLOOR)) @ spun(90) @ kit.scale(HUGE), part='Big')
    them = big.objects(show=True)[1]
    back += them
    wall = Piece('Wall'); wall.box((130, 0, 0), (2, 900, 1000), 'Plaster', '#5f8f93'); wall.box((60, 0, -14), (260, 260, 24), 'Wood', '#a8703c'); back += wall.objects(show=True)[1]
    over = reach().objects(show=True)[1]
    kid = Piece('Kid'); kid.merge(dressed(RUNNER, 'Kid'), put(*RUN, 52, 0.03, LITTLE) @ kit.turn(13, 0, 0), part='Kid')
    things.painted(props, 'Gem', '#25d8ff', '#25d8ff', kid, put(RUN[0] + 0.30, RUN[1] + 0.20, 40, 0.42, 0.36) @ kit.turn(12, 14, 0), 'Kid')
    me = kid.objects(show=True)[1]

    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam)
    cam.location, cam.data.angle, cam.data.clip_end, cam.data.clip_start = T(*EYE), math.radians(WIDE), 900, 0.05
    cam.rotation_euler = (T(*TO) - T(*EYE)).to_track_quat('-Z', 'Y').to_euler()
    light('SUN', (30, -34, 46), 3.6, (1.0, 0.90, 0.74), (0, 0, 0), 0.05)
    light('AREA', (10, -4, 9), 900, (0.75, 0.86, 1.0), (-5, 0, 0.5), 8)
    light('AREA', (-4, -30, 60), 60000, (1.0, 0.86, 0.68), (-58, 0, 38), 30)  # the giant's face
    light('AREA', (-1.5, -5, 0.6), 500, (1.0, 0.88, 0.74), PALM, 5)  # so the palm has a light of its own
    bpy.context.view_layer.update()
    sc.view_settings.look = 'AgX - Medium High Contrast'
    for i in range(3) if only is None else [only]:
        for j, layer in enumerate((back, over, me)):
            for o in layer: o.visible_camera = j == i
        for o in them:  # the arm goes into its sleeve, and the sleeve into them
            if i == 1: o.visible_camera = True
            o.is_holdout = i == 1
        for o in back: o.visible_shadow = o.visible_diffuse = o.visible_glossy = i != 1  # the wrist is where the diner's sign is, which would light it from inside
        sc.render.film_transparent = i > 0
        sc.render.image_settings.color_mode = 'RGBA' if i else 'RGB'
        kit.render(os.path.join(out, f'Menu{i}.png'), cam, (size, size), samples, (0.30, 0.40, 0.46), 0.35)


if __name__ == '__main__':
    one = [int(a) for a in sys.argv[1:] if a.isdigit()]
    draw(**(dict(size=420, samples=10, out=WORK) if 'draft' in sys.argv else {}), only=one[0] if one else None)
