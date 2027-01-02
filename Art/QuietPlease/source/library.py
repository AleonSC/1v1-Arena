"""The library at night, the librarian, and the same moment for every look: you (blue) threw a bell, it rings next to your rival (red), and she has heard it."""
import os, sys, math, random
HERE = os.path.dirname(os.path.abspath(__file__))
os.environ['SHOTGUN_WORK'] = os.environ.get('QUIET_WORK', '/tmp/quiet')  # folk.py and stage.py are the ones from Shotgun's mockup
sys.path.insert(0, os.path.join(HERE, '../../Shotgun/source'))
import folk
from folk import *
from stage import *
from lot import B, tinted
HERE = os.path.dirname(os.path.abspath(__file__))

YOU, RIVAL, BELL, HER = (-.62, .15, 0), (3.35, 6.75, 0), (2.2, 4.9, 0), (.3, 4.1, 0)

POSES['crouch'] = {**arms((R3(('x', -62), ('y', 30)), R3(('x', -50))), (R3(('x', -95), ('y', -62)), R3(('x', -14)))), 'Hips': R3(('x', 26)), 'Chest': R3(('x', 10), ('z', 14)), 'Head': R3(('x', -30), ('z', -14)), 'ThighL': R3(('x', -118), ('y', -8)), 'CalfL': R3(('x', 118)), 'ThighR': R3(('x', -42), ('y', 6)), 'CalfR': R3(('x', 112)), 'FootR': R3(('x', 40))}
POSES['caught'] = {**arms((R3(('x', -128), ('y', 30)), R3(('x', -18))), (R3(('x', -30), ('y', -30)), R3(('x', -78)))), 'Hips': R3(('x', 5)), 'Chest': R3(('z', -30)), 'Head': R3(('z', -58), ('x', 4)), 'ThighL': R3(('x', -10)), 'CalfL': R3(('x', 14)), 'ThighR': R3(('x', 12)), 'CalfR': R3(('x', 12)), 'FootR': R3(('x', 16))}


def tube(path, rad, c, n=14, sub=6, m=(.6, 0, 0, 0), flat=1.0):
    """A round skin along a path. rad: one radius, or (side, front) at each point."""
    P = np.array(path, float); R = np.array([r if np.ndim(r) else (r, r * flat) for r in rad], float); k = len(P)
    Q = np.concatenate([[2 * P[0] - P[1]], P, [2 * P[-1] - P[-2]]]); S = np.concatenate([[R[0]], R, [R[-1]]]); pts, rs = [], []
    for i in range(k - 1):
        for t in np.linspace(0, 1, sub, endpoint=i == k - 2):
            h = [(-t + 2 * t * t - t ** 3) / 2, (2 - 5 * t * t + 3 * t ** 3) / 2, (t + 4 * t * t - 3 * t ** 3) / 2, (t ** 3 - t * t) / 2]
            pts.append(sum(h[j] * Q[i + j] for j in range(4))); rs.append(np.maximum(sum(h[j] * S[i + j] for j in range(4)), .0005))
    pts, rs = np.array(pts), np.array(rs); T = np.gradient(pts, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True) + 1e-9
    u = np.array([1., 0, 0]); V = []
    if abs(T[0] @ u) > .9: u = np.array([0, 1., 0])
    for p, t, r in zip(pts, T, rs):
        u = u - t * (u @ t); u /= np.linalg.norm(u); w = np.cross(t, u); a = np.arange(n) / n * 2 * np.pi; V.append(p + np.outer(np.cos(a) * r[0], u) + np.outer(np.sin(a) * r[1], w))
    N = len(pts); V = np.concatenate(V + [pts[:1], pts[-1:]]); F = []
    for i in range(N - 1):
        for j in range(n): a, b, c_, d = i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j; F += [(a, b, c_), (a, c_, d)]
    for j in range(n): F += [(N * n, (j + 1) % n, j), (N * n + 1, (N - 1) * n + j, (N - 1) * n + (j + 1) % n)]
    return Part(V, F, rgb(c), m, True)


def ball(at, r, c, m=(.6, 0, 0, 0), n=18):
    a, r = np.array(at, float), np.broadcast_to(r, 3); u = np.linspace(0, np.pi, n); V = np.array([(np.sin(i) * np.cos(j), np.sin(i) * np.sin(j), np.cos(i)) for i in u for j in np.arange(n) / n * 2 * np.pi]) * r + a
    F = [t for i in range(n - 1) for j in range(n) for t in ((i * n + j, (i + 1) * n + j, (i + 1) * n + (j + 1) % n), (i * n + j, (i + 1) * n + (j + 1) % n, i * n + (j + 1) % n))]; return Part(V, F, rgb(c), m, True)


# how she holds herself: neck, head (where, and turned about x, y, z), then each arm's path and its hand (wrist, pointing, back of the hand, curl, one finger out)
HOLD = {
    'shush': dict(neck=[(0, -.13, 2.17), (.02, -.19, 2.34), (.07, -.33, 2.50), (.13, -.47, 2.60), (.16, -.54, 2.68)], head=((.175, -.60, 2.77), 8, 24, 10),
                  right=[(-.19, -.06, 2.08), (-.36, -.16, 1.72), (-.33, -.34, 1.60), (-.10, -.66, 2.18), (-.02, -.70, 2.34)], rhand=((-.01, -.705, 2.36), (.55, -.12, .9), (0, -1, 0), 1.0, True),
                  left=[(.19, -.06, 2.08), (.42, -.14, 1.80), (.62, -.34, 1.66), (.84, -.72, 1.86), (.92, -.88, 1.92)], lhand=((.93, -.90, 1.925), (.45, -.9, .12), (0, 0, 1), .22, False)),
    'walk': dict(neck=[(0, -.13, 2.17), (0, -.20, 2.36), (0, -.31, 2.53), (0, -.41, 2.65), (0, -.45, 2.73)], head=((0, -.50, 2.83), 6, 0, 0),
                 right=[(-.19, -.06, 2.08), (-.36, -.05, 1.76), (-.37, -.14, 1.48), (-.21, -.33, 1.44), (-.08, -.37, 1.46)], rhand=((-.06, -.375, 1.46), (.9, -.15, -.25), (0, -.4, 1), .5, False),
                 left=[(.19, -.06, 2.08), (.36, -.05, 1.76), (.37, -.14, 1.48), (.21, -.35, 1.50), (.08, -.40, 1.52)], lhand=((.06, -.405, 1.52), (-.9, -.15, -.25), (0, -.4, 1), .5, False)),
    'grab': dict(neck=[(0, -.13, 2.17), (0, -.30, 2.30), (0, -.56, 2.37), (0, -.82, 2.36), (0, -.95, 2.37)], head=((0, -1.02, 2.42), -6, 0, 0),
                 right=[(-.19, -.06, 2.08), (-.42, -.28, 1.98), (-.44, -.68, 1.74), (-.35, -1.12, 1.62), (-.30, -1.32, 1.58)], rhand=((-.30, -1.35, 1.58), (.12, -1, -.1), (0, 0, 1), .32, False),
                 left=[(.19, -.06, 2.08), (.42, -.28, 1.98), (.44, -.68, 1.74), (.35, -1.12, 1.62), (.30, -1.32, 1.58)], lhand=((.30, -1.35, 1.58), (-.12, -1, -.1), (0, 0, 1), .32, False))}


def librarian(dress='#1b1922', knit='#4d2338', skin='#cfc6b4', hair='#b4b0ab', glow=0.0, pose='shush'):
    """Too tall, too thin, and no eyes behind the glasses. Stands on z=0, faces -y; her left ear (+x) is the good one."""
    o = []; sk = (.5, 0, glow, 0); r = random.Random(4); H = HOLD[pose]
    o.append(tube([(0, .05, 0), (0, .04, .35), (0, .02, 1.0), (0, 0, 1.45), (0, -.03, 1.62)], [(.56, .5), (.43, .40), (.27, .25), (.155, .13), (.17, .14)], dress, 28, 8, (.9, 0, 0, 0)))
    for i in range(16): a = i / 16 * 2 * math.pi; x, y = math.cos(a), math.sin(a); o.append(tube([(x * .17, y * .14, 1.42), (x * .30, y * .28, .95), (x * .45, y * .42 + .03, .35), (x * (.58 + r.random() * .06), y * .52 + .05, .005)], [.012, .03, .035, .045], dress, 6, 5, (.9, 0, 0, 0)))  # folds
    o.append(tube([(0, -.01, 1.40), (0, -.02, 1.62), (0, -.03, 1.9), (0, -.08, 2.1), (0, -.14, 2.2)], [(.175, .15), (.185, .155), (.225, .165), (.245, .14), (.09, .085)], knit, 24, 7, (.95, 0, 0, 0)))
    for i in range(6): o.append(ball((0, -.165 - i * .006, 1.48 + i * .095), .014, '#e8dfc8', (.25, 0, 0, 0), 8))
    o.append(tube([(0, -.13, 2.17), (0, -.15, 2.215)], [(.125, .115), (.088, .082)], '#e9e2d0', 20, 4, (.9, 0, 0, 0)))  # collar
    neck = H['neck']; o.append(tube(neck, [.062, .05, .046, .048, .056], skin, 14, 7, sk))
    for k in (-1, 1): o.append(tube([(x + k * d, y + e, z + f) for (x, y, z), (d, e, f) in zip(neck, ((.035, -.04, .03), (.038, -.045, .01), (.03, -.035, -.01), (.03, -.03, -.02)))], [.012, .012, .011, .008], skin, 6, 5, sk))  # sinews
    # the head, made upright round (0, 0, 0) and then cocked
    h = [ball((0, 0, .03), (.112, .135, .155), skin, sk, 26), ball((0, -.035, -.085), (.078, .09, .105), skin, sk, 20), tube([(0, -.125, .045), (0, -.168, -.01), (0, -.178, -.045), (0, -.13, -.055)], [.014, .017, .019, .008], skin, 10, 5, sk)]
    for k in (-1, 1):
        h += [ball((k * .05, -.118, .028), (.036, .022, .034), '#4a403c', (.9, 0, 0, 0), 12), tube([(k * .02, -.139, .066), (k * .055, -.135, .088), (k * .095, -.09, .074)], [.006, .008, .003], skin, 6, 4, sk)]
        t = np.linspace(0, 2 * np.pi, 19); h.append(tube([(k * .056 + .043 * math.cos(a), -.152 - .0 * a, .028 + .041 * math.sin(a)) for a in t], [.0055] * 19, '#0c0b0d', 6, 2, (.2, 0, 0, 0)))
        h.append(ball((k * .056, -.150, .028), (.040, .006, .038), '#08080a', (.04, 0, 0, 0), 16)); h.append(tube([(k * .10, -.15, .03), (k * .122, -.06, .035), (k * .122, .03, .02)], [.004] * 3, '#0c0b0d', 6, 4, (.2, 0, 0, 0)))
        g = 1.5 if k > 0 else 1.0  # an ear that grew
        rim = [(k * .108, .0, -.05), (k * (.118 + .03 * g), .03, -.045 * g), (k * (.125 + .05 * g), .055, .02), (k * (.125 + .05 * g), .05, .075 * g), (k * (.115 + .025 * g), .015, .10 * g), (k * .11, -.01, .055)]
        h.append(tube(rim, [.012, .015, .014, .014, .013, .008], skin, 8, 6, sk)); h.append(ball((k * (.118 + .028 * g), .030, .018 * g), (.034 * g, .020, .088 * g), skin, sk, 16)); h.append(ball((k * (.122 + .028 * g), .016, .012 * g), (.018 * g, .016, .050 * g), '#8d6a60', (.8, 0, 0, 0), 12))
    h += [tube([(-.045, -.108, -.098), (0, -.126, -.094), (.045, -.108, -.10)], [.003, .0065, .003], '#3a1c20', 6, 6), ball((0, .018, .065), (.121, .142, .135), hair, (.75, 0, 0, 0), 22), ball((0, .13, .20), (.075, .075, .07), hair, (.75, 0, 0, 0), 16)]
    for a in np.linspace(-1, 1, 9): h.append(tube([(a * .10, -.095 + abs(a) * .05, .115 - abs(a) * .03), (a * .08, .02, .205 - abs(a) * .03), (a * .03, .11, .2)], [.006, .007, .005], '#8f8b88', 5, 5, (.8, 0, 0, 0)))
    h += [tube([(-.07, .17, .25), (.08, .10, .17)], [.005, .005], '#c9a24a', 6, 3, (.3, .9, 0, 0))]
    o.append(join(h).at(np.array(move(*H['head'][0])) @ rot('z', H['head'][3]) @ rot('y', H['head'][2]) @ rot('x', H['head'][1]) @ size(1.12)))
    def hand(wr, d, up, curl, one=False):
        d = np.array(d, float); d /= np.linalg.norm(d); up = np.array(up, float); up -= d * (up @ d); up /= np.linalg.norm(up); s = np.cross(d, up); w = np.array(wr, float); q = [tube([w, w + d * .06, w + d * .11], [(.026, .02), (.04, .018), (.034, .014)], skin, 10, 4, sk)]
        for i, a in enumerate((-.032, -.011, .011, .032)):
            b = w + d * .10 + s * a; L = (.15, .185, .175, .14)[i]; cu = 0.03 if one and i == 0 else curl
            p = [b, b + d * L * .45 * math.cos(cu) - up * L * .45 * math.sin(cu) + s * a * .5]; e = cu * 2.1; p.append(p[1] + d * L * .35 * math.cos(e) - up * L * .35 * math.sin(e)); e = cu * 2.9; p.append(p[2] + d * L * .3 * math.cos(e) - up * L * .3 * math.sin(e)); q.append(tube(p, [.0125, .0125, .010, .004], skin, 8, 4, sk))
        q.append(tube([w + d * .03 + s * -.03, w + d * .09 - s * .07 - up * .02, w + d * .14 - s * .07 - up * .05], [.013, .012, .005], skin, 8, 4, sk)); return q
    # one finger to her lips, the other hand reaching for the sound
    o.append(tube(H['right'], [.06, .05, .05, .036, .034], knit, 12, 8, (.95, 0, 0, 0))); o += hand(*H['rhand'])
    o.append(tube(H['left'], [.06, .05, .048, .036, .034], knit, 12, 8, (.95, 0, 0, 0))); o += hand(*H['lhand'])
    for i in range(3): o.append(tube([(.16, -.10, 1.42), (.18 + i * .012, -.13, 1.33), (.185 + (i - 1) * .03, -.14, 1.22)], [.004, .007, .010], '#b88c3a', 6, 3, (.3, .9, 0, 0)))  # keys
    return join(o)


def ring(r, w=.03, c='#ffffff', z=.02, n=96, glow=1):
    a = np.arange(n) / n * 2 * np.pi; V = np.concatenate([np.stack([np.cos(a) * q, np.sin(a) * q, a * 0 + z], 1) for q in (r - w / 2, r + w / 2)]); return Part(V, [t for i in range(n) for t in ((i, n + i, n + (i + 1) % n), (i, n + (i + 1) % n, (i + 1) % n))], rgb(c), (.5, 0, glow, 0))


def window(w=1.7, h=4.2, pane='#9fc4ff', frame='#2a2430'):
    """A tall arched window: a pane that glows, and bars."""
    n = 14; arc = [(w / 2 * math.cos(a), h - w / 2 + w / 2 * math.sin(a)) for a in np.linspace(0, math.pi, n)]; pts = [(w / 2, 0)] + arc + [(-w / 2, 0)]; V = [(x, 0, z) for x, z in pts]; p = [Part(V, [(0, i + 1, i) for i in range(1, len(V) - 1)], rgb(pane), (.5, 0, 1, 0))]
    for x in (-w / 6, w / 6): p.append(B(x - .03, x + .03, -.06, .0, 0, h - .08, frame))
    for z in np.arange(.55, h - .2, .55): q = w / 2 if z < h - w / 2 else math.sqrt(max((w / 2) ** 2 - (z - h + w / 2) ** 2, 0)); p.append(B(-q, q, -.06, 0, z - .02, z + .02, frame))
    p.append(tube([(x, -.05, z) for x, z in pts], [.09] * len(pts), frame, 6, 2)); return join(p)


class Library:
    def __init__(s, mats, wood=None, pane='#9fc4ff', wall='#3a3340', floor='#4a3324', tall=6.4, people=True, walls=True, her=None, turn=48, big=1.1, rings='#ffe2a0', loud=1.0):
        s.mats, s.cache, s.spots = mats, {}, {}; r = s.r = random.Random(11); w = lambda n: thing(n) if wood is None else tinted(thing(n), wood)
        case = ['bookcase_full', 'bookcase_full', 'bookcase_messy']
        if floor: s.add(join([B(x * .9 - 11, x * .9 - 10.11, y * 3.0 - 9 + (x % 3), y * 3.0 - 6.02 + (x % 3), -.1, 0, np.clip(rgb(floor) * r.uniform(.82, 1.14), 0, 1), (.38, 0, 0, 0)) for x in range(25) for y in range(11)]), None, 'floor')
        s.add(join([B(-1.35, 1.35, -7, 18, 0, .012, '#6a2030', (.95, 0, 0, 0)), B(-1.22, -1.14, -7, 18, 0, .016, '#c79a4a', (.9, 0, 0, 0)), B(1.14, 1.22, -7, 18, 0, .016, '#c79a4a', (.9, 0, 0, 0))]), None, 'runner')
        for z, rows in ((0, 1), (3.35, 1)):
            for side in (-1, 1):
                for i in range(9):
                    y = 1.0 + i * 2.16; x = -3.5 if side < 0 else 6.7
                    if z == 0 and side < 0 and i in (2, 5): continue  # a way through
                    s.add(w(case[r.randrange(3)]), move(x - .3 * (z > 0) * -side * -1, y, z) @ rot('z', 90 if side < 0 else -90) @ size(1.3, 1.3, 1.32), 'case')
        for side, x in ((-1, -3.5), (1, 6.7)):  # the gallery upstairs
            q = -side; s.add(join([B(min(x - q * .5, x + q * .95), max(x - q * .5, x + q * .95), -1, 20, 3.02, 3.3, '#3b2417'), B(min(x + q * .85, x + q * .95), max(x + q * .85, x + q * .95), -1, 20, 4.18, 4.28, '#5b3822')] + [B(x + q * .9 - .025, x + q * .9 + .025, y * .3 - 1, y * .3 - .95, 3.3, 4.2, '#4a2d1b') for y in range(70)]), None, 'gallery')
        for i, (x, y) in enumerate(((3.1, 8.3), (5.3, 8.3), (4.9, 11.6), (4.9, 14.6))): s.add(w('bookcase_full'), move(x - .1, y, 0) @ rot('z', 0) @ size(1.3, 1.3, 1.12), 'case')
        for i, (x, y) in enumerate(((3.75, 2.9), (5.0, 5.6))):
            s.add(thing('table_dining'), move(x, y, 0) @ rot('z', 90) @ size(1.05), 'table'); s.lamp(x, y + .1)
            for dx, dy, a in ((-.85, -.3, 80), (.85, .4, -95), (-1.0 if i else -.8, .6, 115)): s.add(thing('chair_wood'), move(x + dx, y + dy, 0) @ rot('z', a) @ size(1.05), 'chair')
            s.add(thing('decor_books_stack'), move(x + .1, y - .62, .80) @ rot('z', 20 + 60 * i) @ size(1.2), 'books'); s.add(thing(('book_green', 'book_red')[i]), move(x - .15, y + .65, .80) @ rot('z', 30) @ size(1.4), 'books')
        s.add(thing('decor_ladder'), move(-2.75, 3.35, 0) @ rot('z', 90) @ size(1.45), 'ladder'); s.add(thing('decor_globe'), move(-2.35, 7.2, 0) @ size(2.7), 'globe'); s.add(thing('decor_clock_grandfather'), move(-1.95, 18.9, 0) @ size(1.5), 'clock'); s.add(thing('statue_bust'), move(1.95, 18.3, 0) @ size(1.15), 'bust')
        # what you hide behind
        s.add(join([B(-.62, .62, -.24, .24, z, z + .04, '#7a4b2a') for z in (.16, .56, .96)] + [B(x - .025, x + .025, -.24, .24, .1, 1.12, '#6a3f22') for x in (-.62, .62)] + [tube([(x, y - .02, .05), (x, y + .02, .05)], [.055, .055], '#1a1a1c', 12, 2) for x in (-.55, .55) for y in (-.2, .2)]), move(-1.25, 1.2, 0) @ rot('z', 4), 'cart')
        cols = ['#8a2f2c', '#2e5a4c', '#33466e', '#a8772f', '#5d3a5e', '#c9b78e', '#744a2c']
        for z in (.2, .60, 1.0):
            x = -.58; q = []
            while x < .5: t, h = r.uniform(.03, .065), r.uniform(.2, .31); q.append(B(x, x + t - .004, -.14, .1, z, z + h, r.choice(cols), (.7, 0, 0, 0))); x += t
            s.add(join(q), move(-1.25, 1.2, 0) @ rot('z', 4), 'cartbooks')
        for i in range(9): s.add(thing(['book_red', 'book_blue', 'book_green'][i % 3]), move(r.uniform(-2.2, 2.4), r.uniform(3, 17), .01) @ rot('z', r.uniform(0, 360)) @ size(1.5), 'loose')
        if walls:
            s.add(join([B(-12, 12, 19.6, 19.9, 0, tall + 1.5, wall, (.9, 0, 0, 0)), B(-4.3, -4.1, -3, 20, 0, tall + 1.5, wall, (.9, 0, 0, 0)), B(7.25, 7.45, -3, 20, 0, tall + 1.5, wall, (.9, 0, 0, 0))]), None, 'wall')
            for x in (-.0, 3.1): s.add(window(2.1, 5.0, pane), move(x, 19.52, 1.25), 'window')
        s.add(thing('lamp_chandelier'), move(2.1, 12.5, 4.7) @ size(2.0), 'chandelier')
        s.person(dict(base='Hoodie', coat='#2f78d6', legs='#2a3040', hair='#3a2415', skin='#e0ad88', extra='#f4f4f4'), 'crouch', move(*YOU) @ rot('z', 172) @ size(.94), 'you')
        s.person(dict(base='Hoodie', coat='#d83a34', legs='#33303a', hair='#1b1412', skin='#a9714a', extra='#f4f4f4'), 'caught', move(*RIVAL) @ rot('z', 150) @ size(.94), 'rival')
        s.add(thing('book_blue'), move(3.3, 7.95, 1.62) @ rot('x', 90) @ size(1.4), 'wanted')
        s.add(her or librarian(), move(*HER) @ rot('z', turn) @ size(big), 'her')
        if rings: s.add(join([ring(q, .035 - i * .006, rings, .022, glow=loud) for i, q in enumerate((.45, .85, 1.35, 1.95))]), move(BELL[0], BELL[1], 0), 'rings')
        s.bell(); s.spots.update(you=(YOU[0], YOU[1], 1.3), rival=(RIVAL[0], RIVAL[1], 1.85), bell=(BELL[0], BELL[1], .15), her=(HER[0] + .5, HER[1] - .4, 3.4 * big))

    def add(s, part, m=None, name='o'):
        k = id(part) if not isinstance(part, str) else part; return put(mesh(part, s.mats, name), m, name)
    def person(s, spec, pose, m, name): p = human(spec, pose); return s.add(p, m, name)
    def lamp(s, x, y):
        """A banker's lamp."""
        n = 12; shade = Part([(u, math.sin(a) * .1, .40 + math.cos(a) * .075) for u in (-.2, .2) for a in np.linspace(-1.75, 1.75, n)], [t for i in range(n - 1) for t in ((i, n + i, n + i + 1), (i, n + i + 1, i + 1))], rgb('#1f8a55'), (.15, 0, .55, 0), True)
        s.add(join([shade, tube([(0, 0, 0), (0, 0, .03)], [(.11, .08), (.10, .07)], '#b8893a', 16, 2, (.25, .9, 0, 0)), tube([(0, .03, .02), (0, .06, .2), (0, .03, .42)], [.012] * 3, '#b8893a', 8, 5, (.25, .9, 0, 0)), tube([(-.15, 0, .395), (.15, 0, .395)], [.018, .018], '#ffe9b0', 8, 2, (.5, 0, 1, 0))]), move(x, y, .80) @ rot('z', 90) @ size(1.25), 'lamp'); s.spots.setdefault('lamps', []); s.lamps = getattr(s, 'lamps', []) + [(x, y, 1.22)]
    def bell(s): s.add(thing('perc_hand_bell'), move(BELL[0], BELL[1], .26) @ rot('y', 62) @ rot('z', 20) @ size(1.5), 'bell')
