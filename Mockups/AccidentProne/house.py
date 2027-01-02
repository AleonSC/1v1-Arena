"""A house at eight minutes to eight, somebody making toast in it, and Death's hand. Blender's axes, metres, everybody faces -y.

The same moment for every look: the tub upstairs runs over, the water comes through the kitchen's ceiling onto the floor, and Death tips the bowling ball off its shelf. It'll land on the ironing board."""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); os.environ.setdefault('WATCH_WORK', os.environ.get('PRONE_WORK', '/tmp/prone'))
sys.path.insert(0, os.path.join(HERE, '../../Art/YouWatchIt/source'))
import figure
from figure import *
HERE = os.path.dirname(os.path.abspath(__file__))

YOU_ = dict(base='Hoodie', coat='#2f78d6', legs='#2f78d6', hair='#3a2415', skin='#e6b48e', extra='#f4f4f4')
W_, D, F1, F2, TOP = 9.6, 3.0, 2.65, 2.85, 5.35  # how wide and deep, the ceiling, the floor above it, and its ceiling
BALL, TAP, LAMP, FEET = (5.20, 2.66, 1.92), (3.62, 1.9, F2 + .92), (3.05, 1.35), (3.0, 1.25, 0)
POSES['toast'] = {**arms((R3(('x', -22), ('y', 30)), R3(('x', -78), ('z', -10))), (R3(('x', -18), ('y', -33)), R3(('x', -82)))), 'Head': R3(('z', 16), ('x', 6))}


def bones(wrist, out, back, left=False, curl=((.2, .3, .2),) * 4, thumb=(.5, .2, .3), spread=.16, big=1.0, c='#efe9da', dark='#d8cfb8', m=(.55, 0, 0, 0), fat=1.0, n=14):
    """Death's hand: as hand(), but nobody's on it."""
    R, w = frame(wrist, out, back); sx = 1 if left else -1; to = lambda p: R @ (np.array(p, float) * V3(sx, 1, 1) * big) + w; o = []
    def bone(a, b, r, k=1.45):
        a, b = V3(*a), V3(*b); q = [a, a + (b - a) * .16, a + (b - a) * .5, a + (b - a) * .84, b]; r = r * big * fat; o.append(tube([to(x) for x in q], [r * k * .8, r * k * .95, r * .72, r * k * .88, r * k * .7], c, n, 3, m)); o.append(ball(to(a), r * k * 1.02, c, m, n)); o.append(ball(to(b), r * k * .92, c, m, n))
    for i in range(7): a = (i % 4 - 1.5) * .0165; o.append(ball(to((a, -.004 + (i // 4) * .017, 0)), V3(.0105, .0105, .0105) * big * fat, dark, m, n))
    base = [(-.034, .080, .0), (-.011, .090, .003), (.012, .093, .003), (.034, .087, .0)]; L = [(.036, .023, .019), (.043, .028, .022), (.047, .031, .023), (.042, .026, .022)]; tips = []
    for i, b in enumerate(base):
        bone((b[0] * .55, .022, 0), b, .0058); p, a, s = V3(*b) + V3(0, .006, 0), 0, (i - 1.5) * spread * 1.4
        for j in range(3): a += curl[i][j] * 1.57; d = V3(math.sin(s) * math.cos(a), math.cos(s) * math.cos(a), -math.sin(a)); q = p + d * L[i][j]; bone(p, q, .0054 - .0007 * j, 1.5 if j < 2 else 1.25); p = q + d * .004
        tips.append(to(q))
    p = V3(.026, .016, -.006); a, b, c_ = thumb; d = V3(math.sin(a * 1.57) * math.cos(b), math.cos(a * 1.57) * math.cos(b), -math.sin(b * 1.57)); d /= np.linalg.norm(d)
    for j, l in enumerate((.040, .034, .028)): q = p + d * l; bone(p, q, .0062 - .0008 * j); p = q + d * .003; d = d + V3(-c_ * .55, c_ * .35, -c_ * .25); d /= np.linalg.norm(d)
    bones.tip = tips[3]
    for k in (-1, 1): bone((k * .012, -.018, 0), (k * .015, -.12, 0), .0085)  # the forearm
    return join(o)


def sleeve(w, d, c='#17161b', long=.34, big=1.0, step=.006, m=(.9, 0, 0, 0), seed=3, rag=.05, wide=1.0):
    """A wide black sleeve with a ragged end: it floats, like all hands here."""
    d = V3(*d); d /= np.linalg.norm(d); R = np.stack([*frame((0, 0, 0), np.cross(d, V3(0, 0, 1)) + 1e-4, d)[0].T], 1); n = 90; o = []; rs = np.random.RandomState(seed); ph = rs.uniform(0, 6.3, 6)
    for inner in (0, 1):
        V = []; zs = np.linspace(0, 1, 18)
        for t in zs:
            a = np.arange(n) / n * 2 * np.pi; fold = .10 * np.sin(a * 7 + ph[0] + t * 2) + .05 * np.sin(a * 13 + ph[1]); r = wide * (.070 - .012 * t + .026 * math.exp(-t * 7)) * (1 + fold * (1 - .4 * t)) - inner * .004; h = -t * long + (1 - t) ** 3 * rag * (np.sin(a * 5 + ph[2]) * .5 + np.sin(a * 11 + ph[3]) * .5); end = 1 - max(0, t - .80) / .20 * .55 * (1 + .5 * np.sin(a * 9 + ph[4]))
            V.append(np.stack([np.cos(a) * r * end, np.sin(a) * r * end * .86, h], 1))
        V = np.concatenate(V) * big; F = [t for i in range(len(zs) - 1) for j in range(n) for t in ((i * n + j, (i + 1) * n + (j + 1) % n, i * n + (j + 1) % n), (i * n + j, (i + 1) * n + j, (i + 1) * n + (j + 1) % n))]; F = F if not inner else [f[::-1] for f in F]; o.append(Part(V, F, rgb(c if not inner else '#08080a'), m, True))
    M = np.eye(4); M[:3, :3] = R; return join(o).at(np.array(move(*w)) @ M)


def deaths(tip, out=(-.35, .55, -.55), back=(.1, -.5, .85), big=2.0, c='#efe9da', cloth='#17161b', fat=1.1, step=.006, curl=((.62, .5, .3), (.55, .5, .3), (.42, .45, .3), (.02, .06, .04))):
    """The hand with one finger out, its tip where you say. Twice as big as it should be, so it's seen from across the street."""
    out = V3(*out) / np.linalg.norm(out); h = bones((0, 0, 0), out, back, False, curl, (.35, .5, .5), .07, big, c, fat=fat); g = V3(*tip) - bones.tip; return join([h, sleeve(-out * .085 * big, out, cloth, .26, big * 1.0, step, wide=.72)]).at(move(*g))


def ironing(c='#8fc8ea'):
    return thing('decor_iron_board')


def house(R, col, folk_='toast', hand_=True, hide=(), roof=True, big=2.5):
    """R.add(part, matrix, name) gets everything. col: colours by name."""
    K = lambda k, d: col.get(k, d); w = (.85, 0, 0, 0); add = R.add; back = K('kitchen', '#e9dfc4'); e = K('edge', '#3c4654'); t = .14
    # shell: back walls by room, floors, the cut through them
    X1, X2 = 5.55, 4.45
    add(join([B(0, X1, D, D + .1, 0, F1, back, w), ]), None, 'wallA'); add(B(X1, W_, D, D + .1, 0, F1, K('hall', '#cfdccb'), w), None, 'wallB'); add(B(0, X2, D, D + .1, F2, TOP, K('bath', '#bcd9e2'), w), None, 'wallC'); add(B(X2, W_, D, D + .1, F2, TOP, K('bed', '#dccbd6'), w), None, 'wallD')
    add(join([B(-t, 0, 0, D + .1, -.16, TOP + t, K('left', '#d6ccb4'), w), B(W_, W_ + t, 0, D + .1, -.16, TOP + t, K('left', '#d6ccb4'), w), B(X1 - .05, X1 + .05, 1.9, D, 0, F1, back, w), B(X1 - .05, X1 + .05, 0, D, F1 - .28, F1, back, w), B(X2 - .05, X2 + .05, 1.5, D, F2, TOP, K('bath', '#bcd9e2'), w), B(X2 - .05, X2 + .05, 0, D, TOP - .28, TOP, K('bath', '#bcd9e2'), w)]), None, 'walls')
    add(B(0, W_, 0, D + .1, -.16, 0, K('floor', '#b98f5f'), w), None, 'floor'); add(join([B(0, 5.9, 0, D, F1, F2, K('floor2', '#c9a273'), w), B(5.9, W_, 0, 2.0, F1, F2, K('floor2', '#c9a273'), w), B(8.1, W_, 2.0, D, F1, F2, K('floor2', '#c9a273'), w)]), None, 'floor2'); add(B(0, W_, 0, D + .1, TOP, TOP + t, K('roof', '#a9b4bd'), w), None, 'roof')
    cut = lambda *a: B(*a, e, w); f = -.012; add(join([cut(-t, 0, f, 0, -.16, TOP + t), cut(W_, W_ + t, f, 0, -.16, TOP + t), cut(0, W_, f, 0, -.16, 0), cut(0, W_, f, 0, F1, F2), cut(0, W_, f, 0, TOP, TOP + t), cut(X1 - .05, X1 + .05, f, 0, F1 - .28, F1), cut(X2 - .05, X2 + .05, f, 0, TOP - .28, TOP)]), None, 'cut')
    tl = K('tile', '#ffffff'); n = 12; add(join([B(i * .46, i * .46 + .46, j * .5, j * .5 + .5, .001, .004, tl if (i + j) % 2 else K('tile2', '#9db4bf'), (.4, 0, 0, 0)) for i in range(n) for j in range(6)]), None, 'tiles')
    add(join([B(i * .445, i * .445 + .445, j * .5, j * .5 + .5, F2 + .001, F2 + .004, tl if (i + j) % 2 else K('tile3', '#a9cfd8'), (.4, 0, 0, 0)) for i in range(10) for j in range(6)]), None, 'tiles')
    g = lambda n_, x, y, z=0, a=0, k=1, name=None: n_ in hide or R.get(n_, x, y, z, a, k, name)
    # kitchen
    y = D - .32; g('kitchen_fridge_retro', .50, D - .40, 0, 0, 1.06); g('kitchen_counter', 1.22, y); g('kitchen_counter', 1.82, y); g('kitchen_sink', 2.52, y); g('kitchen_stove', 3.24, y); g('kitchen_counter', 3.86, y); g('kitchen_hood', 3.24, D - .24, 1.70); g('kitchen_cabinet_wall', 1.52, D - .18, 1.55); g('kitchen_coffee_machine', 1.22, D - .30, .9); g('kitchen_knife_block', 1.66, D - .25, .9, 20); g('room_window', 2.52, D + .05, 1.32, 0, .70); g('kitchen_kettle', 3.40, D - .22, 1.0, 30)
    add(thing('kitchen_toaster').at(size(1.25)), np.array(move(3.84, D - .36, .9)) @ rot('z', 8), 'toaster'); toast = B(-.055, .055, -.008, .008, -.055, .060, '#d8994f', w); add(join([toast.at(move(0, .024, 0) @ rot('y', 8)), toast.at(move(.01, -.024, .05) @ rot('y', -12))]).at(size(1.25)), move(3.84, D - .36, 1.36), 'toast')
    bx, by, bz = BALL; add(join([B(4.34, 5.34, D - .36, D, bz - .15, bz - .11, K('shelf', '#99693f'), w), B(4.44, 4.48, D - .30, D, bz - .28, bz - .15, K('shelf', '#99693f'), w), B(5.20, 5.24, D - .30, D, bz - .28, bz - .15, K('shelf', '#99693f'), w)]), None, 'shelf'); R.get('decor_trophy_shelf' if False else 'sport_trophy' if 'sport_trophy' in index() else 'decor_plant_pot', 4.52, D - .18, bz - .11, 0, .62 if 'sport_trophy' not in index() else .6)
    for i, x in enumerate((4.74, 4.88)): add(lathe([(0, .0), (0, .032), (.07, .055), (.13, .05), (.20, .022), (.25, .028), (.29, .02), (.30, 0)], ['#ffffff'] * 4 + ['#d8352c'] + ['#ffffff'] * 2, 24, (.3, 0, 0, 0)), move(x, D - .16, bz - .11), 'pin')
    o = [ball((0, 0, 0), .11, K('ball', '#2a2c38'), (.12, 0, 0, 0), 40)] + [ball((.030 * math.cos(a), -.107, .045 + .024 * math.sin(a)), (.012, .008, .012), '#050506', w, 12) for a in (.5, 2.6, 4.7)]; add(join(o), np.array(move(bx + .10, by, bz + .005)) @ rot('y', 25), 'ball')
    add(thing('decor_iron_board'), move(4.72, 2.30, 0), 'board')
    # what's dripping
    lx, ly = LAMP; add(thing('lamp_ceiling'), move(lx, ly, F1 - .70), 'lamp'); wet = K('water', '#4aa3dc'); drop = lambda x, yy, z, r: lathe([(-r, 0), (-r * .7, r * .72), (0, r), (r * .8, r * .62), (r * 1.9, r * .16), (r * 2.3, 0)], wet, 16, (.1, 0, 0, 0)).at(move(x, yy, z))
    add(join([drop(lx + .03, ly, z, r) for z, r in ((1.84, .036), (.62, .044), (.24, .046))] + [drop(lx - .22, ly, 2.44, .034), drop(lx + .26, ly, 2.20, .036), drop(lx + .30, ly, 1.25, .04)]), None, 'drops'); add(spill(FEET[0] + .22, FEET[1] - .05, .006, .80, .46, 3, wet), None, 'puddle'); add(join([spill(lx - .05, ly, F1 - .004, .62, .5, 8, K('damp', '#b9a983')).at(np.diag([1, 1, 1, 1.]))]), None, 'damp')
    # bathroom
    tx, ty = 2.72, 2.1; R.get('bath_bathtub_claw', tx, ty, F2, 0, 1.08, 'tub'); add(join([sheet(tx - .62, tx + .42, ty - .455, F2 + .80, F2 + .01, wet)] + [tube([(tx - .62 + q, ty - .535, F2 + .74 - h), (tx - .61 + q + (.5 - q) * .12, ty - .55, F2 + .5 - h), (tx - .62 + q, ty - .545, F2 + .22 - h)], [.006, .014, .006], '#e6f8ff', 8, 5) for q, h in ((.16, .0), (.34, .12), (.47, .02), (.66, .16), (.83, .04))] + [spill(tx, ty - .6, F2 + .006, 1.15, .42, 5, wet)]), None, 'flood')
    g('bath_toilet', .52, D - .36, F2); g('bath_sink', 1.30, D - .28, F2); g('bath_mirror', 1.30, D - .02, F2 + 1.12, 0, .95); g('bath_towel_rack', 2.6, D - .06, F2 + 1.35, 0, 1); g('decor_duck' if 'decor_duck' in index() else 'bath_soap', 2.2, 2.0, F2 + .70)
    g('bath_rubber_mat', 3.9, 1.0, F2, 90, .8)
    # hall and stairs
    add(thing('room_stairs').at(size(1, 1, F2 / 2.7)), np.array(move(6.95, D - .55, 0)) @ rot('z', 90), 'stairs'); add(thing('shoe_roller_skate').at(move(0, 0, .55)), np.array(move(6.05, 2.25, F2)) @ rot('z', -80) @ size(1.25), 'skate'); g('decor_rug_round', 7.6, .95, .004, 0, .8)
    add(thing('room_door').at(move(-.48, 0, 0)), move(8.95, D - .02, 0), 'door'); g('decor_clock_wall', 8.95, D - .02, 2.22, 0, .8, 'clock'); g('decor_umbrella_stand', 9.35, 1.5, 0); g('storage_coat_rack', 8.18, 2.72, 0, 0, .95); g('decor_door_mat', 8.95, 2.2, 0)
    for x, z, k in ((2.52, 1.32, .70), (8.6, F2 + 1.15, .85)): add(B(x - .58 * k, x + .58 * k, D - .012, D - .006, z + .06, z + 1.16 * k, K('sky', '#bfe3f5'), w), None, 'pane')
    g('decor_vacuum', 6.15, 2.5, 0, -20); g('storage_box_closed', 6.75, 2.35, 0, 12, .8); 
    # bedroom
    g('decor_painting', 7.0, D - .03, F2 + 1.35, 0, .8); g('decor_rug', 7.05, 1.0, F2 + .003, 0, .75); g('decor_guitar_acoustic', 5.72, 2.85, F2, 0, .8)
    g('bed_single', 8.55, 1.15, F2, 90, 1, 'bed'); g('storage_nightstand', 9.3, 2.35, F2, 0, .9); g('device_clock_alarm', 9.3, 2.3, F2 + .58, 10, .9); g('room_window', 8.6, D + .05, F2 + 1.15, 0, .85); add(thing('decor_ceiling_fan'), np.array(move(7.1, 1.3, TOP - .46)) @ rot('y', 7), 'fan'); g('storage_wardrobe', 5.05, D - .36, F2, 0, 1)
    add(join([tube([(6.0, 2.02, F2), (6.0, 2.02, F2 + .9)], [.02, .02], '#f2f2ed', 8, 2, w)] + [tube([(6.0 + i * .30, 2.02, F2), (6.0 + i * .30, 2.02, F2 + .88)], [.011, .011], '#f2f2ed', 6, 2, w) for i in range(1, 7)] + [tube([(6.0, 2.02, F2 + .9), (8.1, 2.02, F2 + .9)], [.022, .022], K('shelf', '#99693f'), 8, 2, w), tube([(8.1, 2.02, F2), (8.1, 2.02, F2 + .9)], [.02, .02], '#f2f2ed', 8, 2, w)]), None, 'rail')
    if folk_: add(human(YOU_, folk_), np.array(move(*FEET)) @ rot('z', 12), 'you'); add(B(-.07, .07, -.011, .011, -.07, .07, '#d8994f', w), np.array(move(FEET[0] - .10, FEET[1] - .44, 1.15)) @ rot('x', -38) @ rot('z', 10), 'slice')
    if hand_: add(deaths((bx - .005, by - .05, bz + .045), (.80, .50, -.30), (.05, -.62, .78), big=big), None, 'death')


def sheet(x0, x1, y, z0, z1, c, m=(.05, 0, 0, 0), n=40):
    """Water over the edge of a tub."""
    V = []
    for t in np.linspace(0, 1, 14):
        for u in np.linspace(0, 1, n): pull = .10 * t * (1 - t) * 4 * np.sign(.5 - u) * abs(u - .5) * 2; V.append((x0 + (x1 - x0) * u + pull + .02 * math.sin(t * 9 + u * 7), y - .05 * math.sin(min(t * 4, 1) * 1.57) - .012 * math.sin(u * 31 + t * 2), z0 + .02 * math.sin(min(t * 8, 1) * 3.1) - (z0 - z1) * t))
    return Part(V, [q for i in range(13) for j in range(n - 1) for q in ((i * n + j, (i + 1) * n + j + 1, i * n + j + 1), (i * n + j, (i + 1) * n + j, (i + 1) * n + j + 1))], rgb(c), m, True)


def spill(x, y, z, rx, ry, seed, c, m=(.05, 0, 0, 0)):
    r = np.random.RandomState(seed); a = np.arange(72) / 72 * 2 * np.pi; k = 1 + sum(r.uniform(.04, .13) * np.sin(a * q + r.uniform(0, 6.3)) for q in (2, 3, 5, 7)); V = [(x, y, z + .004)] + [(x + rx * q * math.cos(t) * s, y + ry * q * math.sin(t) * s, z + (.004 if s < 1 else 0)) for s in (.97, 1) for t, q in zip(a, k)]
    return Part(V, [(0, 1 + i, 1 + (i + 1) % 72) for i in range(72)] + [t for i in range(72) for t in ((1 + i, 73 + i, 73 + (i + 1) % 72), (1 + i, 73 + (i + 1) % 72, 1 + (i + 1) % 72))], rgb(c), m, True)
