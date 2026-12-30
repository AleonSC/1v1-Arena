"""The parking lot: the same moment for every look. You run up the lane (+y), the car waits across its end."""
import math, os, random, functools
import numpy as np, bpy
import folk
from folk import *
from stage import *

FONTS = os.path.join(folk.HERE, 'fonts')
LANE, DEEP, WIDE, GOAL = 4.3, 5.3, 2.85, 23.6  # half the lane, a stall's depth and width, where the ride stands
YOU, RIVAL, MELON = (.75, 0, 0), (-1.75, 5.2, 0), (-.45, 2.6, 2.3)


def tinted(p, new, old=None, tol=.13):
    """The same model with its main colour swapped."""
    q = Part(p.v, p.f, p.c, p.m, p.s); a = np.linalg.norm(np.cross(p.v[p.f[:, 1]] - p.v[p.f[:, 0]], p.v[p.f[:, 2]] - p.v[p.f[:, 0]]), axis=1); a = a * (p.m[:, 3] < .5) * (p.c.max(1) - p.c.min(1) + .02 if old is None else 1)
    if old is None: k = np.round(p.c, 2); u, inv = np.unique(k, axis=0, return_inverse=True); old = u[np.bincount(inv.ravel(), a).argmax()]
    hit = np.linalg.norm(p.c - old, axis=1) < tol; q.c[hit] = rgb(new); return q


def split(p, axis, at):
    """Cut every triangle that crosses a plane, so a piece can be taken out along it."""
    V = [p.v]; n = len(p.v); F, I = [], []
    for i, t in enumerate(p.f):
        d = p.v[t][:, axis] - at; pos = d > 1e-6; neg = d < -1e-6
        if not (pos.any() and neg.any()): F.append(t); I.append(i); continue
        if (np.abs(d) <= 1e-6).any(): k = int(np.argmin(np.abs(d))); a, b, c = t[k], t[(k + 1) % 3], t[(k + 2) % 3]; w = (at - p.v[b][axis]) / (p.v[c][axis] - p.v[b][axis]); V.append((p.v[b] + (p.v[c] - p.v[b]) * w)[None]); F += [[a, b, n], [a, n, c]]; I += [i, i]; n += 1; continue
        k = int(np.argmax(pos)) if pos.sum() == 1 else int(np.argmax(neg)); a, b, c = t[k], t[(k + 1) % 3], t[(k + 2) % 3]
        for o in (b, c): w = (at - p.v[a][axis]) / (p.v[o][axis] - p.v[a][axis]); V.append((p.v[a] + (p.v[o] - p.v[a]) * w)[None])
        F += [[a, n, n + 1], [n, b, c], [n, c, n + 1]]; I += [i] * 3; n += 2
    return Part(np.concatenate(V), np.array(F), p.c[I], p.m[I], p.s[I])


def B(x0, x1, y0, y1, z0, z1, c, m=None):
    """A box between two corners, in Blender's axes."""
    v = np.array([(x, y, z) for x in (x0, x1) for y in (y0, y1) for z in (z0, z1)], float); q = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    return Part(v, [t for a in q for t in ((a[0], a[1], a[2]), (a[0], a[2], a[3]))], rgb(c) if isinstance(c, str) else c, m)


def puddle(rx, ry, c, seed=1, z=.012, m=(.08, 0, 0, 0)):
    r = random.Random(seed); n = 40; ph = [r.uniform(0, 6.3) for _ in range(4)]; v = [(0, 0, z)]
    for i in range(n): a = i * 2 * math.pi / n; k = 1 + .16 * math.sin(2 * a + ph[0]) + .13 * math.sin(3 * a + ph[1]) + .08 * math.sin(5 * a + ph[2]); v.append((rx * k * math.cos(a), ry * k * math.sin(a), z))
    return Part(v, [(0, i + 1, (i + 1) % n + 1) for i in range(n)], rgb(c), m)


def ride(paint, wood, seat):
    """The family car with its front passenger door open. Faces -y; the passenger's side is -x."""
    p = tinted(thing('car_suv'), paint)
    for ax, at in ((1, -.92), (1, .32), (2, .5), (0, -.58)): p = split(p, ax, at)
    if wood: hi = split(split(p, 2, .62), 2, 1.02); p = hi
    c = p.v[p.f].mean(1); side = np.abs(c[:, 0]) > .86
    if wood: p.c[side & (c[:, 2] > .62) & (c[:, 2] < 1.02) & (np.abs(p.c - rgb(paint)).max(1) < .02)] = rgb(wood)
    d = (c[:, 0] < -.58) & (c[:, 1] > -.92) & (c[:, 1] < .32) & (c[:, 2] > .5) & (c[:, 2] < 1.8)
    take = lambda k: Part(p.v, p.f[k], p.c[k], p.m[k], p.s[k]); body, door = take(~d), take(d)
    inner = Part(door.v * np.array([.985, 1, 1]) + np.array([.05, 0, 0]), door.f[:, ::-1], np.where(door.m[:, 3:] > .5, door.c, rgb(seat) * .55), door.m)
    hinge = move(-.88, -.92, 0) @ rot('z', 68) @ move(.88, .92, 0)
    out = [body, door.at(hinge), inner.at(hinge)]
    out += [B(-.84, .84, -.9, 1.9, .45, .52, '#1d1a1c'), B(-.86, .86, -1.02, -.9, .5, 1.12, '#2a2528')]  # floor and dashboard
    for x in (-.44, .44): out += [B(x - .3, x + .3, -.35, .25, .52, .82, seat), B(x - .3, x + .3, .16, .32, .8, 1.42, seat), B(x - .15, x + .15, .18, .3, 1.46, 1.66, seat)]
    out += [B(-.8, .8, 1.1, 1.3, .55, 1.3, seat)]
    return join(out)


def pushed(n=8):
    """A long row of nested carts, pushed towards +x."""
    c = thing('grocery_shopping_cart').at(rot('z', 90)); return join([c.at(move(-i * .3, 0, 0)) for i in range(n)])


def fob(paint='#22242c'):
    """A car key, for the hotbar."""
    return join([B(-.13, .13, -.045, .045, -.2, .16, paint, (.35, 0, 0, 0)), B(-.075, .075, -.06, -.045, .02, .1, '#e8463c'), B(-.075, .075, -.06, -.045, -.1, -.02, '#f2f2ee'), B(-.045, .045, -.018, .018, .16, .25, '#b9bec8', (.3, 1, 0, 0)), B(-.03, .03, -.012, .012, .25, .52, '#d5d9e0', (.25, 1, 0, 0)), B(.03, .055, -.012, .012, .34, .38, '#d5d9e0', (.25, 1, 0, 0)), B(.03, .06, -.012, .012, .42, .47, '#d5d9e0', (.25, 1, 0, 0))])


def words(text, size, m, font='Anton', color='#ffffff', glow=0.0, depth=.03):
    """Raised letters on a wall."""
    c = bpy.data.curves.new('words', 'FONT'); c.body = text; c.font = bpy.data.fonts.load(os.path.join(FONTS, font + '.ttf'), check_existing=True); c.size = size; c.extrude = depth; c.align_x = 'CENTER'; c.align_y = 'CENTER'
    k = bpy.data.materials.new('words'); k.use_nodes = True; p = k.node_tree.nodes['Principled BSDF']; p.inputs['Base Color'].default_value = (*lin(rgb(color)), 1); p.inputs['Emission Color'].default_value = (*lin(rgb(color)), 1); p.inputs['Emission Strength'].default_value = glow; c.materials.append(k); return put(c, m, 'words')


CARS = ['car_sedan', 'car_hatchback', 'car_sedan_gray', 'car_coupe_pink', 'car_suv', 'car_wagon', 'car_sedan_white', 'truck_pickup', 'car_sedan_red', 'car_muscle', 'truck_van', 'truck_pickup_old', 'car_sedan_gray', 'car_wagon', 'car_sedan_white']


class Lot:
    """Puts everything in place. blocky: the pack's own people in place of Hush's. rows: how many rows of cars to each side."""
    def __init__(s, mats, blocky_people=False, paint='#f2b632', wood='#7a4526', seat='#c9803f', rows=2, first=-3, last=6, trees=('tree_oak_large', 'tree_oak_medium', 'tree_oak_small'), grow=1.0, paints=None, big=1.0, seed=7, geese=True):
        s.mats, s.blocky, s.big, s.grow = mats, blocky_people, big, grow; s.cache = {}; s.spots = {}; r = s.r = random.Random(seed); s.paints = paints
        s.first, s.last, s.rows = first, last, rows; s.parked = []
        gap = [(1, 1, 2), (1, -1, 3), (1, 1, 3)]  # stalls with nothing in them: (row, side, place)
        for row in range(1, rows + 1):
            for side in (-1, 1):
                x = side * (LANE + DEEP / 2 if row == 1 else LANE + DEEP * 1.5 + .2 if row == 2 else LANE * 3 + DEEP * 2.5 + .2)
                for k in range(first, last):
                    if (row, side, k) in gap or (row > 1 and r.random() < .18): continue
                    y = (k + .5) * WIDE + 2.4; name = CARS[(k * 5 + row * 3 + (side > 0) * 7) % len(CARS)]; nose = r.random() < .72
                    yaw = (90 if side > 0 else -90) * (1 if nose else -1) + r.uniform(-2, 2); s.car(name, move(x + r.uniform(-.15, .15), y + r.uniform(-.12, .12), 0) @ rot('z', yaw))
        # the ride, with somebody at the wheel
        R = move(.2, GOAL, 0) @ rot('z', 90); s.add(ride(paint, wood, seat), R, 'ride'); s.person(dict(npc='npc_woman_casual', base='Lady', coat='#c8504a', legs='#30343f', hair='#4a2d1a', skin='#e2ab84', extra='#eeeeee'), 'sit', R @ move(.44, -.1, -.13 if not blocky_people else -.15) @ size(.93), 'driver')
        s.spots['seat'] = (R @ np.array([-.9, -.25, 1.0, 1]))[:3]; s.spots['roof'] = (R @ np.array([-.3, -.2, 1.95, 1]))[:3]; s.spots['ride'] = (R @ np.array([0, 0, .9, 1]))[:3]
        # what's in the way
        s.car('car_muscle', move(LANE - .35, 9.6, 0) @ rot('z', 101), 'backing', back=True); s.spots['backing'] = (LANE - 2.6, 9.9, 1.75)
        s.add(pushed(9), move(-1.0, 15.3, 0) @ rot('z', 4), 'carts'); s.spots['carts'] = (-2.4, 15.3, 1.5)
        s.person(dict(npc='worker_builder', base='Denim', coat='#3f9e4d', legs='#2b2d36', hair='#2c1d14', skin='#a56b43', extra='#f2f2ee', wear=['hat_cap_green'], tint={'torso': '#3f9e4d', 'arm_l': '#3f9e4d', 'arm_r': '#3f9e4d'}), 'push', move(-4.05, 15.05, 0) @ rot('z', 94), 'worker')
        s.person(dict(npc='npc_woman_old', base='Lady', coat='#b89be0', legs='#6a4f9c', hair='#d8d8dc', skin='#f0c4a0', extra='#ffffff'), 'push', move(2.75, 13.3, 0) @ rot('z', 180 - 14), 'granny'); s.add(thing('shop_shopping_cart'), move(2.55, 14.25, 0) @ rot('z', 180 - 14), 'grannycart')
        for i, (x, y) in enumerate(((2.65, 4.1), (3.35, 4.7), (2.45, 5.3))): s.add(thing('construction_cone'), move(x, y, 0) @ rot('z', i * 40) @ size(1.05), 'cone')
        s.add(join([puddle(.52, .42, '#141418', 3, .008)]), move(3.0, 4.75, 0), 'hole')
        if geese:
            for i, (x, y, a, an) in enumerate(((-3.1, 1.6, 40, 'peck'), (-3.75, 2.5, 200, 'idle'), (-2.75, 2.75, -60, 'walk'), (-3.5, .7, 100, 'peck'), (-4.1, 1.5, 150, 'idle'))): s.add(thing('bird_goose', an, .35 + i * .1), move(x, y, 0) @ rot('z', a) @ size(1.35), 'goose')
            s.add(thing('meal_fries'), move(-2.9, 1.0, .05) @ rot('y', 80) @ size(2.2), 'fries')
        # what you two do to each other
        s.add(puddle(.95, .6, '#fbfaf5', 5), move(.35, 3.5, 0), 'milk'); s.add(thing('protein_milk_carton'), move(-.35, 3.95, .1) @ rot('y', 90) @ rot('z', 20) @ size(1.5), 'carton'); s.spots['milk'] = (.35, 3.4, .3)
        s.add(thing('kart_item_banana_peel'), move(1.75, 7.0, 0) @ size(.95), 'peel')
        for i, (n, x, y, k) in enumerate((('fruit_orange', -1.0, 4.0, 1.4), ('fruit_apple', -2.4, 3.6, 1.4), ('drink_soda_can', -2.6, 4.4, 1.5), ('fruit_orange', -1.35, 3.1, 1.4))):
            if n in index(): s.add(thing(n), move(x, y, .02) @ rot('z', i * 70) @ size(k), 'spill')
        s.add(thing('fruit_watermelon'), move(*MELON) @ rot('x', 40) @ rot('y', 30) @ size(1.45) @ move(0, 0, -.13), 'melon'); s.spots['melon'] = MELON
        you = dict(npc='npc_man_hoodie', base='Hoodie', coat='#2f7be8', legs='#2a3350', hair='#2c1d14', skin='#e2ab84', extra='#f4f4f0', tint={'torso': '#2f7be8', 'arm_l': '#2f7be8', 'arm_r': '#2f7be8'}); riv = dict(npc='npc_man_casual', base='Denim', coat='#e23b30', legs='#23252e', hair='#7a4a24', skin='#f0c4a0', extra='#f4f4f0', tint={'torso': '#e23b30', 'arm_l': '#e23b30', 'arm_r': '#e23b30'})
        s.person(you, 'run0', move(*YOU) @ rot('z', 180 + 8), 'you', lift=.05); s.person(riv, 'run1', move(*RIVAL) @ rot('z', 180 - 4), 'rival', lift=.08)
        for who, at, a in (('you', YOU, 8), ('rival', RIVAL, -4)): s.add(thing('grocery_paper_bag'), move(*at) @ rot('z', 180 + a) @ size(s.grow) @ (move(.33, -.12, .98) if who == 'you' else move(.27, -.42, 1.0)) @ rot('x', 12) @ size(1.15), who)
        s.spots['you'] = (YOU[0], YOU[1], 1.95); s.spots['rival'] = (RIVAL[0], RIVAL[1], 2.0)
        # around the lot
        for x in (-(LANE + DEEP + .1), LANE + DEEP + .1):
            for y in (4.2, 18.9): s.add(thing('street_lamp_double'), move(x, y, 0), 'lamp')
        end = last * WIDE + 2.4
        for x in (-(LANE + DEEP + .1), LANE + DEEP + .1): s.add(join([B(-DEEP, DEEP, .15, 2.1, 0, .16, '#c9c6bd'), B(-DEEP + .15, DEEP - .15, .3, 1.95, .1, .2, '#6f9a45')]), move(x, end, 0), 'island'); s.add(thing(trees[2]), move(x + 2.4, end + 1.1, .15), 'tree'); s.add(thing('bush_round'), move(x - 1.8, end + 1.1, .15), 'bush'); s.add(thing('bush_flower'), move(x - 3.1, end + 1.15, .15), 'bush')

    def add(s, p, m, name='o', cached=None):
        me = s.cache.get(cached) if cached else None
        if me is None: me = mesh(p, s.mats, name); s.cache[cached] = me
        return put(me, m, name)

    def car(s, name, m, tag='car', back=False):
        p = thing(name)
        if s.paints and tag == 'car': p = tinted(p, s.paints[len(s.parked) % len(s.paints)])
        if tag == 'car': s.parked.append(name)
        if back: lamps = join([B(x - .13, x + .13, 1.86, 1.93, .62, .74, '#fff6df', (.3, 0, 2.2, 0)) for x in (-.55, .55)] + [B(x - .13, x + .13, 1.86, 1.93, .5, .61, '#ff2a1c', (.3, 0, 1.6, 0)) for x in (-.7, .7)]); p = join([p, lamps])
        return s.add(p, m, tag)

    def person(s, spec, pose, m, name, lift=0):
        if s.blocky:
            anim = {'run0': ('run', .12), 'run1': ('run', .62), 'push': ('walk', .2), 'sit': ('sit', .5)}[pose]; b = dict(pack=spec['npc'], wear=[], tint=spec.get('tint'))
            if pose == 'push': b['hold'] = b['hold2'] = None; b['reach'] = True
            if pose == 'run0': b['throw'] = True
            if pose == 'run1': b['look'] = True
            p = blocky(b, anim, s.big)
        else: p = human({k: v for k, v in spec.items() if k not in ('npc', 'tint')}, pose)
        return s.add(p, np.asarray(m) @ move(0, 0, lift) @ size(1 if name == 'driver' else s.grow), name)

    def lines(s, c, m=(.7, 0, 0, 0), w=.11, z=.006, bump='#e8b92c'):
        """What's painted on the ground."""
        o = []; y0, y1 = s.first * WIDE + 2.4, s.last * WIDE + 2.4
        for row in range(1, s.rows + 1):
            for side in (-1, 1):
                a = side * (LANE if row == 1 else LANE + DEEP + .2 if row == 2 else LANE * 3 + DEEP * 2 + .2); b = a + side * DEEP
                for k in range(s.first, s.last + 1): y = k * WIDE + 2.4; o.append(B(min(a, b), max(a, b), y - w / 2, y + w / 2, z - .004, z, c, m))
        for side in (-1, 1): x = side * (LANE + DEEP + .1); o.append(B(x - w / 2, x + w / 2, y0, y1, z - .004, z, c, m))
        for x, y, up in ((2.2, -3.4, 1), (-2.2, -.6, -1), (-2.2, 12.1, -1), (2.2, 19.0, 1)):  # which way to drive
            o.append(B(x - .09, x + .09, y - .9, y + .4, z - .004, z, c, m)); k = up; o.append(Part([(x - .38, y + (.4 if k > 0 else -.9), z), (x + .38, y + (.4 if k > 0 else -.9), z), (x, y + (1.15 if k > 0 else -1.65), z)], [(0, 1, 2) if k > 0 else (0, 2, 1)], rgb(c), m))
        for i in range(12): o.append(B(-LANE + .1 + i * .7, -LANE + .45 + i * .7, 11.35, 11.85, .03, .075, bump if i % 2 else '#2b2b30'))
        return join(o)
