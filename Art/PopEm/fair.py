"""Pop 'Em's fair: builds Assets/Resources/PopEm/{Places,Toons}.bytes. Needs Blender's Python (pip install bpy), only for its letters and for filling outlines.

    python3 fair.py

The places are those of Scenarios/PopEm/Sim/Track.cs. Change both.
"""
import sys
from kit import *
import things, toons
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Resources', 'PopEm')
SHELF, HIGH = 211, 13


def fair(name): return shape(name)


# ---------------------------------------------------------------- what more than one place has

def sign(s, w, loc, rot=(0, 0, 0), size=.36, k=1):
    with at(loc, rot, k):
        poly([(-w / 2 - .22, -.2), (-w / 2 - .06, 0), (-w / 2 - .22, .2), (w / 2 + .22, .2), (w / 2 + .06, 0), (w / 2 + .22, -.2)], .05, S); poly(rect(w, .36), .02, W, (0, -.025, 0)); say(s, size, K, (0, -.03, -.005))


def awning(w, front, back, step=.4, tones=(D, W), drop=.8):
    """From front to back, both as (ahead, up)."""
    ang = math.degrees(math.atan2(back[1] - front[1], back[0] - front[0])); long = math.hypot(back[1] - front[1], back[0] - front[0]); n = int(w / step) | 1; st = w / n
    for i in range(n):
        x = -w / 2 + st * (i + .5); c = tones[i % 2]
        with one(): box((x, (front[0] + back[0]) / 2, (front[1] + back[1]) / 2), (st * .995, long, .03), c, (ang, 0, 0)); poly(circle(st / 2, 9, 1, drop, 180, 360), .025, c, (x, front[0] - .02, front[1]))


def counter(w, y=0, top=.97, deep=.5, tones=(M, W)):
    n = int(w / .33)
    for i in range(n): box((-w / 2 + w / n * (i + .5), y - deep * .3, (top - .08) / 2), (w / n, .03, top - .08), tones[i % 2])
    box((0, y, top - .04), (w + .15, deep, .08), L)


def pole(x, y, h, r=.08, step=.28, z=0):
    for i in range(int(h / step)): lathe([(r, 0), (r, step)], K if i % 2 else W, (x, y, z + step * i), n=10)


def stall(name, text, w=2.6, wall=True):
    """One that nobody stops at. Its front is at y=0."""
    with shape(name):
        if wall: box((0, 1.6, 1.5), (w, .06, 3.0), G(.085))
        counter(w, 0, .97, .5)
        for q in (-1, 1): box((q * w / 2, .8, 1.5), (.03, 1.6, 3.0), M); pole(q * w / 2, -.1, 2.6)
        awning(w + .4, (-.35, 2.5), (.55, 3.1)); sign(text, len(text) * .2 + .3, (0, -.48, 2.92), (-8, -1.5, 0), k=1.2)
        for i in range(3): place('Teddy', (-w * .3 + i * w * .3, .9, 1.0), (0, 0, rnd.uniform(-20, 20)), 1.1, tone=(.55, .8, .35)[i])


def lamp(x, y, h=4.1): cyl((x, y, 0), (x, y, h), .05, D, n=7); ball((x, y, h + .1), .17, W, n=12); lathe([(.13, 0), (.10, .14)], D, (x, y, 0), n=8)


def bunting(a, b, n, sag, k=1):
    a, b = np.array(a, float), np.array(b, float); f = lambda t: a + (b - a) * t - np.array([0, 0, sag * 4 * t * (1 - t)]); d = b - a; y = math.degrees(math.atan2(d[1], d[0]))
    tube([f(i / 8) for i in range(9)], .012 * k, G(.02), each=2, n=5)
    for i in range(n):
        p = f((i + .5) / n); c = W if i % 2 else D
        with one(): poly([(-.13 * k, 0), (.13 * k, 0), (0, -.3 * k)], .01, c, tuple(p), (0, 0, y))


def ferris(x, y, z, r, yaw=0):
    with at((x, y, z), (0, 0, yaw)):
        torus((0, 0, 0), r, r * .028, M, (90, 0, 0), n=40, k=5); torus((0, 0, 0), r * .7, r * .016, G(.26), (90, 0, 0), n=40, k=5)
        for i in range(12):
            a = i / 12 * math.tau; cyl((0, 0, 0), (r * math.cos(a), 0, r * math.sin(a)), r * .011, G(.26), n=5); lathe([(r * .04, -r * .12), (r * .11, -r * .09), (r * .12, 0)], G(.25 if i % 2 else .6), (r * math.cos(a), 0, r * math.sin(a) - r * .06), n=9)
        ball((0, -.1, 0), r * .11, G(.7), n=12)
        for q in (-1, 1): cyl((0, -.4, 0), (q * r * .55, -.4, -z), r * .04, G(.18), n=6)


def cloud(x, y, z, r):
    for dx, dz, k in ((0, 0, 1), (1.1, -.2, .7), (-1.1, -.25, .6)): ball((x + r * dx, y, z + r * dz), r * k, G(.86), (1.3, .3, .7), n=14)


def ground(name, y0, y1, n, wide=80):
    with shape(name), put(ink=0):
        box((0, (y0 + y1) / 2, -.25), (wide, y1 - y0, .5), G(.42))
        for i in range(n): poly(circle(rnd.uniform(.3, 1.0), 14, 1, .4), .002, G(.36), (rnd.uniform(-7, 7), rnd.uniform(y0 + 1, y1 - 1), .012), (-90, 0, rnd.uniform(-10, 10)), thin=True)
    with shape(name + 'Bits'), put(plain=True):
        for i in range(n * 2): poly(rect(.11, .06), .002, W if i % 3 else D, (rnd.uniform(-4.5, 4.5), rnd.uniform(y0 + 1, y1 - 1), .02), (-90, 0, rnd.uniform(0, 180)), thin=True)


# ---------------------------------------------------------------- the stops

def booth():
    with fair('Booth'):
        counter(4.1, -.42, .97, .5)
        for s in (-1, 1):
            for i in range(6): box((s * 2.02, -.1 + i * .32, 1.7), (.03, .315, 2.1), M if i % 2 else L)
            for k, z in enumerate((1.45, 2.12)):
                box((s * 1.88, .95, z - .03), (.36, 1.2, .035), D)
                for j in range(3): place('Teddy', (s * 1.87, .55 + j * .4, z), (0, 0, -s * 28), 1.05, tone=(.78, .48, .64, .3, .78, .64)[(j + k * 3 + (s > 0) * 2) % 6])
            pole(s * 1.95, -.42, 2.9, .085, .26); ball((s * 1.95, -.42, 2.93), .12, S)
        awning(4.5, (-.62, 2.5), (.32, 3.12), .41, drop=.72)
        with at((0, -.74, 2.815), (-8, -1.5, 0), .92):
            poly([(-.98, -.22), (-.82, 0), (-.98, .22), (.98, .22), (.82, 0), (.98, -.22)], .05, S); poly(rect(1.56, .36), .02, W, (0, -.025, 0))
            for i, (c, dz, r) in enumerate(zip("POP 'EM", (0, .02, -.01, 0, .02, .0, .015), (-6, 4, -3, 0, 5, -4, 5))):
                if c != ' ': say(c, .44, K, (-.45 + i * .15, -.03, dz - .005), (0, r, 0))
        for s, c in ((-1, R), (1, B)):
            with at((s * 1.4, -.74, 2.77), (-8, s * 4, 0)): poly(rect(.64, .4), .05, c); poly(rect(.51, .28), .02, W, (0, -.025, 0))
        with at((-.62, -.52, .97)):
            lathe([(.06, 0), (.078, .16)], S, n=14)
            for k in range(3):
                with at((0, 0, .08), (14 * (k - 1), 18 * (k - 1), 0)):
                    cyl((0, 0, 0), (0, 0, .2), .009, K, n=6)
                    with one(): [box((0, 0, .21), (.065, .004, .08), [L, M, W][k], (0, 0, a)) for a in (0, 90)]
        with at((.36, -.58, .97), (-12, 0, -4)): poly(rect(.44, .25, (0, .125)), .02, W); say('3 DARTS', .11, K, (0, -.005, .175)); say('5¢', .12, K, (0, -.005, .07))
    with fair('BoothBack'):
        # Its foot is at the origin: it falls over backwards
        with one(): box((0, .06, 1.9), (3.6, .06, 1.76), G(.085))
        box((0, .02, 2.8), (3.7, .07, .07), S); box((0, .02, 1.02), (3.7, .07, .07), S); [box((q * 1.7, .06, .5), (.07, .07, 1.0), S) for q in (-1, 1)]
    with fair('BoothSides'):
        with at((-4.1, 3.2, 0), (0, -2, 0)):
            box((0, 0, 1.72), (.62, .12, 3.44), L); box((0, -.07, 1.7), (.15, .03, 3.2), D)
            for i in range(7): say(str(100 * (i + 1)), .15, K, (.2, -.065, .5 + i * .4)); box((-.2, -.075, .5 + i * .4), (.12, .02, .04), K)
            lathe([(.36, 0), (.3, .06), (.2, .24), (.09, .33)], S, (0, -.05, 3.36))
        with at((4.15, 3.2, 0), (0, 2, 0)):
            cyl((0, .3, 0), (0, .3, 3.2), .06, M); poly(rect(1.1, .8), .05, W, (0, .1, 3.15)); poly(rect(.42, .32), .02, K, (0, .08, 3.05), holes=(rect(.34, .24),)); torus((0, -.14, 2.88), .2, .022, D, k=5)
            for i in range(12): a = i / 12 * math.tau; cyl((.2 * math.cos(a), -.14 + .2 * math.sin(a), 2.88), (.12 * math.cos(a + .4), -.14 + .12 * math.sin(a + .4), 2.55), .008, W, n=4)


def street():
    with fair('Street'):
        for k, (y, text) in enumerate(((7, 'CORN'), (14.5, 'DUCKS'), (22, 'FUDGE'), (29.5, 'RINGS'), (37, 'PEANUTS'))):
            for q in (-1, 1):
                n = 'Stall' + ('CORN', 'DUCKS', 'FUDGE', 'RINGS', 'PEANUTS')[(k + (q > 0) * 2) % 5]
                place(n, (q * (6.4 + .2 * (k % 2)), y + (1.6 if q > 0 else 0), 0), (0, 0, q * -74), 1.08)
        for i, y in enumerate((5.2, 13, 20.6, 28.2, 35.8, 41.6)):
            lamp(-4.9, y); lamp(4.9, y)
            if i < 5: bunting((-4.9, y, 4.12), (4.9, y, 4.12), 21, .28, 1.05)
        for i in range(8): place(('TentA', 'TentB')[i % 2], ((-1) ** i * (12.5 + (i % 3)), 6 + i * 5.2, 0), s=.95 + .1 * (i % 3))
    with fair('Cups'):
        with at((0, 44.1, 0)):
            counter(5.4, -.1, .97, .5); box((0, .9, 1.13), (5.0, .34, .08), S); [box((q * 1.6, .9, .55), (.08, .3, 1.1), D) for q in (-1, 0, 1)]
            for q in (-1, 1): pole(q * 2.75, -.1, 3.3, .09, .3)
    with fair('CupsBack'):
        box((0, 0, 1.65), (5.6, .06, 3.3), G(.085)); awning(6.0, (-1.95, 3.0), (-1.05, 3.6), .42); sign('CUPS', 1.15, (0, -2.08, 3.45), (-8, -1.5, 0), k=1.6)
        for q in (-1, 1): box((q * 2.85, -.9, 1.6), (.04, 1.7, 3.2), M)


def roofs():
    with fair('Roofs'):
        for i in range(10): place(('TentA', 'TentB')[i % 2], ((-1) ** i * (8.6 + 1.4 * (i % 3)), 47 + i * 3.7, 0), s=1.1 + .12 * (i % 3))
        for i, y in enumerate((49, 58.5, 70, 80)): bunting((-6.2, y, 6.6), (6.2, y + 1.5, 6.6), 19, .5, 1.3); cyl((-6.2, y, 0), (-6.2, y, 6.7), .06, D, n=7); cyl((6.2, y + 1.5, 0), (6.2, y + 1.5, 6.7), .06, D, n=7)
    T = ((0, 50, 2.0, .95, 1.6), (-2.3, 55.6, 2.3, 2.4, 3.7), (2.6, 56.4, 2.0, 2.5, 3.6), (.5, 61.9, 2.2, 2.6, 3.9), (-2.9, 67.2, 2.1, 2.6, 4.0), (3.0, 68.0, 2.1, 2.6, 4.0), (.1, 73.7, 2.2, 2.7, 4.1), (-2.7, 79.4, 2.0, 2.7, 4.1), (2.8, 80.2, 2.0, 2.7, 4.1))
    for i, (x, y, r, lo, hi) in enumerate(T): things.tent(f'Tent{i}', r, lo, hi, D if i % 2 == 0 else M, W, 18)
    with fair('Stage'):
        # Its foot is at z = 84.2; everything in it sinks
        n = 21
        for i in range(n): box((-4.2 + 8.4 / n * (i + .5), 0, 1.45), (8.4 / n, .06, 2.9), M if i % 2 else W)
        for i in range(7): box((0, .45 + i * .886, 2.96), (8.5, .87, .08), L if i % 2 else G(.5))
        with at((0, 6.9, 3), s=1.0):
            counter(8.0, 0, .97, .6, (D, W)); box((0, 3.0, 2.4), (8.2, .06, 4.8), G(.085)); awning(8.8, (-.5, 4.0), (.6, 4.75), .52)
            for q in (-1, 1): box((q * 4.1, 1.4, 2.0), (.05, 3.0, 4.2), M); pole(q * 4.1, -.2, 4.1, .11, .34)
            sign('WATER GUNS', 2.35, (0, -.7, 4.55), (-8, -1.5, 0), k=1.9)
            box((0, 2.1, 1.36), (6.4, .5, .08), S)
            for i in range(5): cyl(((i - 2) * 1.15, 2.1, 1.4), ((i - 2) * 1.15, 2.1, 1.55), .09, D, n=8)
            for i in range(5):
                with at(((i - 2) * 1.5, .02, .97)): cyl((0, .12, 0), (0, .12, .18), .05, D, n=8); cyl((0, -.1, .2), (0, .38, .27), .05, L, n=10); box((0, -.1, .1), (.05, .08, .16), D)


def flood():
    with fair('Flooded'):
        for i in range(13):
            y = 100 + i * 7.4
            for q in (-1, 1):
                k = (i * 2 + (q > 0)) % 5; x = q * (6.6 + 1.1 * (i % 3))
                if k == 0: place('TentA', (x + q * 1.5, y, -1.9), (rnd.uniform(-9, 9), rnd.uniform(-9, 9), 0), 1.05)
                elif k == 1: place('StallDUCKS', (x, y, -1.25), (0, q * 7, q * -70), 1.1)
                elif k == 2: lamp(x - q * .6, y, 3.2); lamp(x + q * 1.4, y + 2, 2.6)
                elif k == 3: place('TentB', (x + q * 2, y, -1.6), (rnd.uniform(-9, 9), rnd.uniform(-9, 9), 0), 1.1)
                else: place('StallCORN', (x + q * .4, y, -1.5), (0, q * -6, q * -80), 1.1)
    with fair('Sea'), put(ink=0): box((0, 139, -.5), (120, 114, .9), G(.13))
    with fair('Ski'):
        box((0, 199.6, -.02), (11, 8.2, .1), L); [box((0, 196 + i * .82, .035), (11, .03, .02), D) for i in range(10)]
        prof = [(203.0, .02), (203.6, .06), (204.4, .02)] + [(204.4 + i / 8 * 2.8, .02 + 1.15 * (i / 8) ** 2 * (1.6 - .6 * i / 8)) for i in range(1, 9)]
        for i in range(3):
            x = (i - 1) * 2.25
            with one(): add([(x + s * .86, a, b) for a, b in prof for s in (-1, 1)], [(2 * k, 2 * k + 1, 2 * k + 3, 2 * k + 2) for k in range(len(prof) - 1)], W)
            with put(plain=True): poly([(-.16, 0), (0, .3), (.16, 0)], .01, S, (x, 204.0, .05), (-90, 0, 0), thin=True)
            for s in (-1, 1):
                with one(): tube([(x + s * .98, a, b + .1) for a, b in prof[::2] + [prof[-1]]], .1, D, each=2, n=7)
        for x in (-3.35, 3.35): box((x, 205.4, .75), (.12, 4.4, 1.5), M)
        add([(-3.4, 207.2, -.1), (3.4, 207.2, -.1), (3.4, 207.2, 1.13), (-3.4, 207.2, 1.13), (-3.4, 206.6, -.1), (3.4, 206.6, -.1)], [(1, 0, 3, 2)], M)
        for q in (-1, 1): place('TentA', (q * 9.5, 202, 0), s=1.15); place('StallRINGS', (q * 6.0, 199.5, 0), (0, 0, q * -70), 1.1); place('TentB', (q * 8.2, 209.5, 0), s=1.2); lamp(q * 4.6, 197)
    with fair('SkiBack'):
        # From the ramps' top upwards; its foot is at z = 207.4
        for i in range(3):
            with at(((i - 1) * 2.25, .65, 2.25)):
                a = -math.degrees(math.atan2(.52, .86))
                with at((0, 0, .16), (a, 0, 0)):
                    box((0, .06, 0), (1.9, .06, 2.7), G(.3))
                    for r, z, m in ((.80, -.16, W), (.66, -.24, S), (.48, -.32, W)): poly(circle(r, 26), .02, m, (0, .0 - (.8 - r) * .10, z), holes=(circle(r - .06, 26),))
                for up, n, r in ((-.52, '10', .26), (-.06, '20', .21), (.38, '30', .18), (.92, '50', .16)):
                    with at((0, up * .52, up * .86), (a, 0, 0)):
                        torus((0, -.06, 0), r * 1.02, .026, W, (90, 0, 0), n=18, k=5); say(n, .24, W, (r + .24, -.07, 0))
                        with put(plain=True): poly(circle(r, 18), .01, K, (0, -.055, 0), thin=True)
        for i in range(4): box((-3.38 + i * 2.25, .3, 1.75), (.1, 1.9, 3.5), M)
        with one(): poly([(-3.6, 0), (3.6, 0), (3.6, .9), (0, 1.35), (-3.6, .9)], .12, D, (0, 1.2, 3.45))
        sign('SKI BALL', 1.75, (0, .95, 4.25), (-6, 1.5, 0), size=.38, k=2.1); bunting((-3.4, -.7, 3.5), (3.4, -.7, 3.5), 17, .12, .8)


def prizes():
    with fair('Shelf'):
        with at((0, SHELF, 0)):
            box((0, 1.6, HIGH / 2 - .05), (6.2, 2.3, HIGH - .1), G(.085)); box((0, 1.45, HIGH - .04), (6.5, 3.0, .08), L)
            for q in (-1, 1):
                for i in range(13): box((q * 3.12, .25, .5 + i), (.16, .75, .985), W if i % 2 else M)
            for j in range(15):
                z = .1 + j * .86; box((0, .28, z), (6.1, .56, .07), L)
                for i in range(9):
                    if (i * 7 + j * 5) % 11 == 3: continue
                    big = (i * 3 + j) % 7 == 0; x = -2.6 + i * .65 + rnd.uniform(-.05, .05)
                    if (i + j * 2) % 6 == 5: place('Loon', (x, .3, z + .32), s=1.05, tone=(.8, .55, .3)[(i + j) % 3])
                    elif (i * 5 + j) % 9 == 4: place('Ducky', (x, .22, z + .04), (0, 0, 180 + rnd.uniform(-20, 20)), .8)
                    else: place('Teddy', (x, .22, z + .035), (0, 0, rnd.uniform(-16, 16)), 1.3 if big else 1.08, tone=(.55, .8, .35, .68, .22, .75)[(i * 2 + j) % 6])
            sign('PRIZES', 1.35, (0, -.35, 12.55), (-8, 1.5, 0), k=1.7)
        # The hoop hangs on the other side
        with at((0, SHELF + 2.86, 0), (0, 0, 180)):
            with one(): box((0, -.06, 12.45), (2.6, .1, 1.5), W)
            poly(rect(2.4, 1.3), .01, K, (0, -.125, 12.45), holes=(rect(2.28, 1.18),)); poly(rect(.9, .62), .01, K, (0, -.125, 12.3), holes=(rect(.76, .48),))
            box((0, -.12, 12.0), (.24, .2, .06), D)
        torus((0, 214.7, 12), .85, .045, S, n=30, k=6)
        with one():
            n = 12
            for i in range(n):
                a, b, c = i / n * math.tau, (i + 1) / n * math.tau, (i + .5) / n * math.tau; p = lambda r, t, z: (r * math.cos(t), 214.7 + r * math.sin(t), z)
                for s, e in ((a, c), (b, c)): cyl(p(.85, s, 12), p(.70, e, 11.5), .017, W, n=4)
                for s, e in ((c, a), (c, b)): cyl(p(.70, s, 11.5), p(.58, e, 11.0), .017, W, n=4)
    with fair('Plaza'):
        with put(ink=0):
            for i in range(16): a = i / 16 * math.tau; poly([(0, 0)] + [(7.5 * math.cos(a + u), 7.5 * math.sin(a + u)) for u in (0, math.tau / 32)], .002, G(.49), (0, 214.7, .012), (-90, 0, 0), thin=True)
        for i in range(10): q = (-1) ** i; place(('TentA', 'TentB')[i // 2 % 2], (q * (7.6 + i % 3), 213 + i * 2.6, 0), s=1.0 + .1 * (i % 3))
        for q in (-1, 1): place('StallFUDGE', (q * 5.6, 221.5, 0), (0, 0, q * -66), 1.1); lamp(q * 3.9, 219); lamp(q * 4.1, 226); bunting((q * 3.9, 219, 4.1), (q * 4.1, 226, 4.1), 13, .3, 1.1)
    with fair('Hammer'):
        with at((0, 227.6, 0)):
            with one(): poly([(-.86, 0), (.86, 0), (.72, 4.3), (-.72, 4.3)], .16, W, (0, .0, .25))
            poly([(-.11, 0), (.11, 0), (.09, 3.95), (-.09, 3.95)], .02, K, (0, -.03, .42)); box((0, .1, .15), (1.7, .9, .3), S)
            for i, n in enumerate(('WIMP', 'MEH', 'SO-SO', 'HEY', 'OOH', 'WOW')): z = .80 + i * .56; say(str((i + 1) * 100), .27, K, (.44 - .008 * i, -.02, z)); say(n, .25, K, (-.45 + .008 * i, -.02, z), (0, -6, 0))
        lathe([(.34, 0), (.36, .04), (.36, .12), (.32, .16)], M, (0, 226.2, 0), n=22)
        cyl((.55, 225.75, .07), (1.4, 225.5, .07), .035, G(.5), n=8); cyl((1.3, 225.2, .13), (1.5, 225.8, .13), .13, S, n=12)
    with fair('PadTop'): lathe([(.27, 0), (.25, .06)], L, n=20)


def far():
    with fair('Far'), put(ink=0):
        # Painted on the canvas at the back: goes along with whoever looks
        for x, y, s, n in ((-15, 40, 2.0, 'TentA'), (-24, 46, 2.3, 'TentB'), (15, 42, 2.1, 'TentB'), (25, 48, 2.4, 'TentA'), (-6.5, 56, 2.2, 'TentB'), (6, 58, 2.3, 'TentA'), (-34, 52, 2.6, 'TentA'), (35, 54, 2.5, 'TentB'), (1, 66, 2.4, 'TentB'), (-44, 50, 2.8, 'TentB'), (45, 52, 2.8, 'TentA')): place(n, (x, y, -.4), s=s)
        for x, z, r in ((-22, 31, 3.0), (3, 34, 2.6), (24, 30, 3.2), (44, 33, 3), (-46, 33, 3)): cloud(x, 72, z, r)
    with fair('Wheel'), put(ink=0): ferris(0, 0, 0, 13)
    with fair('WheelLegs'), put(ink=0): [cyl((0, -.6, 0), (q * 7.2, -.6, -15), .5, G(.18), n=6) for q in (-1, 1)]


def main():
    toon_names = toons.everybody(); names = things.everything(); toon_set = set(toon_names)
    # What only stands about gets by with fewer corners
    FINE[0] = .8
    with shape('Teddy'): things.bear()
    with shape('Ducky'): things.small_duck()
    FINE[0] = .7
    things.tent('TentA', 2.4, 1.75, 3.9, G(.2), W, 14); things.tent('TentB', 2.4, 1.75, 4.2, D, G(.7), 14)
    for t in ('CORN', 'DUCKS', 'FUDGE', 'RINGS', 'PEANUTS'): stall('Stall' + t, t)
    kept = dict(LIBRARY)
    FINE[0] = 1.0; booth(); street(); roofs(); flood(); prizes(); far()
    ground('GroundA', -40, 82, 60); ground('GroundB', 82, 197, 50); ground('GroundC', 195.5, 330, 60)
    for i in range(10):
        with shape(f'Digit{i}'): say(str(i), .3, K, (0, 0, 0))
    with shape('Sky'): lathe([(math.sin(i / 14 * math.pi), math.cos(i / 14 * math.pi)) for i in range(15)], W, n=24, caps=False, sharp=80)
    world = names + [n for n in LIBRARY if n not in kept]
    os.makedirs(OUT, exist_ok=True); write(os.path.join(OUT, 'Places.bytes'), world); write(os.path.join(OUT, 'Toons.bytes'), toon_names)
    total = {n: len(merged(LIBRARY[n])[0]) for n in world}
    print({k: v for k, v in total.items() if v > 1500}, sum(total.values()), [os.path.getsize(os.path.join(OUT, f)) for f in ('Places.bytes', 'Toons.bytes')])


if __name__ == '__main__': main()
