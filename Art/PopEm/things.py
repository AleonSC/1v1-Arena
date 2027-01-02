"""Everything in Pop 'Em that moves by itself, or is there more than once. It faces -y, unless it goes somewhere: then +y is ahead."""
from kit import *


def balloon_profile(r):
    return [(.004 * r / .15, -1.36 * r), (.17 * r, -1.34 * r), (.07 * r, -1.2 * r)] + [(r * math.sin(i / 11 * math.pi), -math.cos(i / 11 * math.pi) * r * (1.18 if i < 6 else 1.02)) for i in range(1, 11)] + [(.001, 1.02 * r)]


def eye(x, z, r, look, y=0., pie=40, wide=1.35):
    ball((x, y, z), r, W, (1, .35, wide), n=12); a = math.degrees(math.atan2(look[1], look[0])); d = .33 * r
    with put(plain=True): poly([(0, 0)] + circle(r * .62, 12, .85, 1.15, pie - 20, 340), .004, K, (x + look[0] * d, y - .36 * r - .01, z + look[1] * d * 1.2), (0, -a, 0), thin=True)


def ghost():
    with one(): lathe(balloon_profile(.12), W, n=16, sharp=70)
    torus((0, 0, .17), .07, .012, L, (20, 0, 0), n=14, k=5)
    for q in (-1, 1):
        with one(): [ball((q * (.15 + f * .028), .02, .05 - f * .035), .05 - f * .006, W, (1.35, .3, .6), (0, q * (-24 + f * 12), 0), n=8) for f in range(3)]
        with put(plain=True): [box((q * .038, -.122, .03), (.045, .006, .011), K, (0, a, 0)) for a in (45, -45)]
    with put(plain=True): tube([(-.03, -.122, -.035), (0, -.126, -.047), (.03, -.122, -.035)], .006, K, each=3, n=4)


def word(name, text, size=.21, R_=.34, n=10, wide=1.0):
    with shape(name):
        with at(s=(wide, 1, 1)): poly(star(R_ * 1.12, R_ * .56, n, .12), .012, D, (0, .05, 0)); poly(star(R_, R_ * .5, n, .1), .012, W, (0, .02, 0))
        say(text, size, K, (0, .012, 0), (0, -8, 0))


def bear():
    with one():
        ball((0, 0, .15), .13, C, (1, .9, 1.05), n=12); ball((0, 0, .37), .12, C, n=12)
        for s in (-1, 1): ball((s * .095, 0, .47), .05, C, n=8); ball((s * .12, -.03, .2), .05, C, n=8); ball((s * .07, -.09, .05), .055, C, n=8)
    ball((0, -.1, .34), .055, W, n=8)
    with put(plain=True): ball((0, -.15, .36), .02, K, n=6)
    for s in (-1, 1):
        ball((s * .042, -.112, .415), .024, W, (.8, .5, 1.3), n=7)
        with put(plain=True): ball((s * .04, -.126, .41), .012, K, (.8, .5, 1.5), n=6)


def cup():
    with one(): lathe([(.082, 0), (.112, .225), (.118, .24)], W, n=16)
    lathe([(.0915, .05), (.1035, .13)], M, s=(1.02, 1.02, 1), n=16, caps=False)
    for s in (-1, 1):
        ball((s * .036, -.098, .165), .028, W, (.9, .5, 1.4), n=8)
        with put(plain=True): ball((s * .034, -.115, .16), .014, K, (.9, .5, 1.5), n=6)


def clown():
    ball((0, 0, 0), .2, W, n=18); ball((0, -.2, .02), .045, S, n=10)
    for s in (-1, 1):
        ball((s * .21, .0, .08), .1, S, n=12); ball((s * .07, -.17, .085), .036, W, (.9, .5, 1.5), n=9)
        with put(plain=True): ball((s * .07, -.188, .08), .018, K, (.9, .5, 1.5), n=7)
    lathe([(.12, 0), (.0, .28)], M, (0, 0, .17), n=14); ball((0, 0, .46), .035, W, n=8)


def big_duck():
    with one(): ball((0, 0, .22), .52, W, (.85, 1.25, .62), n=22); ball((0, -.62, .44), .18, W, (1, 1, .8), (35, 0, 0), n=12)
    ball((0, .55, .78), .28, W, n=18)
    with one(): ball((0, .88, .72), .15, S, (1.1, 1.35, .34), n=14); ball((0, .86, .66), .12, S, (1.0, 1.2, .3), n=12)
    for s in (-1, 1):
        ball((s * .235, .66, .85), .085, W, (.45, .8, 1.35), n=10)
        with put(plain=True): ball((s * .272, .69, .85), .042, K, (.4, .8, 1.35), n=8)
        ball((s * .42, -.10, .30), .24, L, (.35, 1.4, .7), n=14)


def small_duck():
    with one(): ball((0, 0, .12), .24, W, (.85, 1.25, .62), n=14)
    ball((0, .2, .4), .15, W, n=12); ball((0, .36, .37), .07, S, (1.2, 1, .4), n=8)
    with put(plain=True): [ball((s * .08, .32, .45), .024, K, n=6) for s in (-1, 1)]


def crest(m, w=.62, wide=15):
    """One row of waves, from side to side: its white edge, and the water under it."""
    n = int(wide / w); top = [(-wide / 2 + (i + t / 5) * w, .02 + .16 * abs(math.sin(t / 5 * math.pi)) ** .8 * (1 if i % 3 else 1.3)) for i in range(n) for t in range(5)]
    for dy, dz, c in ((0, 0, W), (-.02, -.055, m)): poly([(-wide / 2, -.45)] + [(a, b + dz) for a, b in top] + [(-wide / 2 + n * w, -.45)], .01, c, (0, dy, 0), thin=True)


def tent(name, r, low, high, a, b, n=16):
    """From above it's a roof to jump on; Track.Roof has the same curve."""
    with shape(name):
        rings = [(r * q, low + (high - low) * (1 - q) ** 1.35) for q in (1, .8, .6, .4, .2, .02)]
        for i in range(n):
            a0, a1 = i / n * math.tau, (i + 1) / n * math.tau; mid = (a0 + a1) / 2; c = a if i % 2 else b; pt = lambda t, q, z: (q * math.cos(t), q * math.sin(t), z)
            with one():
                add([pt(t, q, z) for q, z in rings for t in (a0, a1)], [(2 * k, 2 * k + 1, 2 * k + 3, 2 * k + 2) for k in range(5)], c, sharp=60)
                add([pt(a0, r * .94, 0), pt(a1, r * .94, 0), pt(a1, r * .94, low), pt(a0, r * .94, low)], [(0, 1, 2, 3)], c)
                poly(circle(r * math.sin(math.pi / n), 9, 1, .9, 180, 360), .02, c, (r * math.cos(math.pi / n) * math.cos(mid), r * math.cos(math.pi / n) * math.sin(mid), low + .02), (0, 0, math.degrees(mid) + 90), thin=True)
        cyl((0, 0, high - .1), (0, 0, high + .55), .03, G(.05), n=6)
        poly([(0, 0), (.6, .17), (0, .34)], .012, G(.12), (0, 0, high + .2))


def splat(seed):
    q = random.Random(seed); lob = [(q.uniform(0, 6.28), q.uniform(.25, .75), q.uniform(9, 30)) for _ in range(9)]; pts = []; r = .115
    for i in range(54): a = i / 54 * math.tau; e = r * (.86 + max(h * math.exp(k * (math.cos(a - b) - 1)) for b, h, k in lob)); pts.append((e * math.cos(a), e * math.sin(a)))
    with one():
        poly(pts, .006, C, thin=True)
        for k in range(5): a = q.uniform(0, 6.28); e = r * q.uniform(1.4, 1.9); poly(circle(r * q.uniform(.08, .2), 9), .006, C, (e * math.cos(a), 0, e * math.sin(a)), thin=True)
        poly([(-.02, 0), (.02, 0), (.012, -r * 1.9), (-.012, -r * 1.9)], .006, C, (r * .3, .001, 0), thin=True)
    with put(plain=True): poly(circle(.028, 10), .004, K, (0, -.006, 0), thin=True)


def blot():
    with put(plain=True): poly(circle(1, 24), .01, C, rot=(-90, 0, 0), thin=True)


def nick():
    with put(plain=True): poly(star(.05, .03, 7, .25), .004, M, thin=True); poly(circle(.02, 9), .004, K, (0, -.004, 0), thin=True)


def everything():
    FINE[0] = 1.0
    tones = 4; names = []
    def s(name, f, *a, **k):
        names.append(name)
        with shape(name): f(*a, **k)
    def loon(k):
        r = .185
        with one(): lathe(balloon_profile(r), C, n=20, sharp=70)
        with put(plain=True): poly(circle(.028, 10, .7, 1.5), .004, W, (-r * .55, -r * .70, r * .55), (0, 30, 0), thin=True)
        look = ((.3, -.95), (-.6, -.8), (.7, -.7), (0, 1))[k]
        for q in (-1, 1): eye(q * .058, .045, .056, look, -r * .93)
        with put(plain=True):
            y = -r * 1.02
            if k == 0: poly(circle(.045, 14, .8, 1.15), .004, K, (0, y, -.075), thin=True); poly(circle(.024, 10, 1, .7), .004, L, (0, y - .008, -.1), thin=True)
            elif k == 1: poly([(-.075, -.018), (-.05, .018), (-.025, -.01), (0, .018), (.025, -.01), (.05, .018), (.075, -.018), (.05, -.0), (.025, -.03), (0, -.002), (-.025, -.03), (-.05, -.0)], .004, K, (0, y, -.08), thin=True)
            elif k == 2: poly(circle(.075, 14, 1, .55), .004, K, (0, y, -.082), thin=True); poly(rect(.115, .026), .004, W, (0, y - .008, -.07), thin=True)
            else: poly(circle(.06, 12, 1, .9, 0, 180), .004, K, (0, y, -.105), thin=True)
            for q in (-1, 1): tube([(q * .09, -r * .93, .145), (q * .06, -r * .95, .158), (q * .025, -r * .96, .15)], .007, K, each=3, n=4)
    for k in range(4): s(f'Balloon{k}', loon, k)
    s('Loon', lambda: lathe(balloon_profile(.185), C, n=20, sharp=70))
    for k in range(3): s(f'Splat{k}', splat, k + 3)
    s('Soul', ghost); s('Bear', bear); s('Cup', cup); s('Clown', clown)
    def cross():
        with put(plain=True): [box((q * .07, -.2, .085), (.085, .008, .022), K, (0, a, 0)) for q in (-1, 1) for a in (45, -45)]
    s('Crossed', cross)
    s('Mouth', lambda: ball((0, -.13, -.075), .1, K, (1, .6, 1), n=14))
    from toons import boater
    s('Boater', lambda: at_boater(boater))
    def flash():
        poly(star(.26, .11, 8, .2), .006, K, (0, .03, 0)); poly(star(.22, .095, 8, .18), .006, W)
    s('Flash', flash)
    for name, text, size, r, n, w in (('WordPop', 'POP!', .21, .32, 10, 1), ('WordBonk', 'BONK!', .22, .36, 11, 1.25), ('WordBoing', 'BOING!', .22, .36, 11, 1.3), ('WordDing', 'DING!', .34, .6, 11, 1.1), ('WordSplash', 'SPLASH!', .22, .36, 12, 1.5), ('WordClang', 'CLANG!', .2, .34, 11, 1.3), ('WordSwish', 'SWISH!', .3, .5, 12, 1.25), ('WordPow', 'POW!', .24, .36, 10, 1.05), ('WordMax', 'MAX!', .4, .66, 12, 1.05)):
        names.append(name); word(name, text, size, r, n, w)
    s('Bullseye', lambda: ([poly(circle(r, 30), .01, m, (0, 0, .02 + .012 * i), (-90, 0, 0), thin=True) for i, (r, m) in enumerate(((1.5, W), (1.18, K), (.85, W), (.56, K), (.3, W)))], lathe([(1.52, -.05), (1.52, .015)], M, n=30)))
    def barrel():
        with one(): lathe([(.30, -.4), (.36, .1), (.38, .3), (.36, .5), (.33, .6)], S, n=16)
        for z in (.12, .48): torus((0, 0, z), .375, .02, D, n=16, k=5)
    s('Barrel', barrel)
    def post():
        cyl((0, 0, -.4), (0, 0, 2.7), .055, D, n=8); ball((0, 0, 2.85), .19, W, n=14); lathe([(.12, 0), (.09, .1)], D, (0, 0, 2.6), n=10)
    s('Post', post)
    def roof():
        n = 7
        for i in range(n):
            x = (i - (n - 1) / 2) * .4; c = D if i % 2 else W
            with one():
                box((x, -.42, .62), (.398, 1.05, .04), c, (38, 0, 0)); box((x, .42, .62), (.398, 1.05, .04), c, (-38, 0, 0)); poly(circle(.2, 8, 1, .8, 180, 360), .02, c, (x, -.84, .3), thin=True)
        for q in (-1, 1): poly([(-.8, .25), (.8, .25), (0, .92)], .03, L, (q * 1.36, 0, 0), (0, 0, 90))
    s('Roof', roof)
    def log():
        with one(): cyl((-2.4, 0, .1), (2.4, 0, .1), .3, S, n=14)
        for q in (-1, 1): lathe([(.23, 0), (.23, .012)], L, (q * 2.4, 0, .1), (0, q * 90, 0), n=14); lathe([(.12, 0), (.12, .02)], S, (q * 2.4, 0, .1), (0, q * 90, 0), n=10)
        cyl((-.7, 0, .35), (-.62, .05, .62), .07, S, .05, n=8); ball((1.1, -.02, .42), .13, K, (1, .6, .8), n=8)
    s('Log', log)
    def ramp():
        for i in range(5):
            x = (i - 2) * .37
            with one(): add([(x - .18, -1.2, -.12), (x + .18, -1.2, -.12), (x + .18, 1.2, .62), (x - .18, 1.2, .62), (x - .18, -1.2, -.2), (x + .18, -1.2, -.2), (x + .18, 1.2, .54), (x - .18, 1.2, .54)], [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], L if i % 2 else W)
        with put(plain=True): [poly([(-.3, -.12), (0, .16), (.3, -.12), (.3, .02), (0, .3), (-.3, .02)], .01, K, (0, y, .19 + y * .308), (-90 + 17.2, 0, 0), thin=True) for y in (-.55, .15)]
    s('Ramp', ramp); s('Duck', big_duck); s('Duckling', small_duck)
    def raft():
        with one(): poly([(-.46, -1.0), (.44, -1.05), (.48, .62), (.30, .95), (.02, 1.15), (-.28, .92), (-.47, .60)], .05, W, (0, 0, .03), (-90, 0, 0))
        say('GUNS', .5, K, (.0, -.1, .036), (-90, 0, 90))
    s('Raft', raft)
    def bowl():
        with one(): ball((0, 0, 0), .22, G(.03), n=18)
        for q in (-1, 1): eye(q * .078, .05, .08, (0, -.6), -.195)
        with put(plain=True): tube([(-.1, -.2, -.075), (0, -.222, -.115), (.1, -.2, -.075)], .013, W, each=3, n=5)
    s('Bowl', bowl)
    def gift():
        box((0, 0, 0), (.42, .42, .36), W); box((0, 0, 0), (.08, .43, .37), D); box((0, 0, 0), (.43, .08, .37), D)
        with one(): [ball((q * .09, 0, .23), .09, D, (1.2, .5, .7), (0, q * 24, 0), n=9) for q in (-1, 1)]
    s('Gift', gift)
    def puff():
        q = random.Random(2)
        with one():
            for i in range(5): ball((.16 * math.cos(i * 1.26), .06 * math.sin(i * 2), .16 * math.sin(i * 1.26)), q.uniform(.12, .17), G(.8), n=9)
            ball((0, 0, 0), .17, G(.8), n=9)
    s('Puff', puff)
    s('Drop', lambda: lathe([(.0, -1.9), (.35, -1.0), (.8, -.3), (1, .2), (.8, .7), (.001, 1.0)], W, n=9, sharp=70))
    s('Hoopla', lambda: torus((0, 0, 0), 1, .05, W, n=28, k=5)); s('Star', lambda: poly(star(.10, .045, 5), .012, W, (0, -.006, 0)))
    s('Chip', lambda: poly(rect(.10, .06), .006, C, (0, -.003, 0))); s('Dash', lambda: lathe([(.001, 0), (.018, .05), (.018, .95), (.001, 1)], W, n=6, sharp=70)); s('Disc', blot); s('Nick', nick)
    s('Lid', lambda: (lathe([(1, 0), (1, .1), (.9, .16)], C, rot=(90, 0, 0), n=20), box((0, -.17, 0), (1.2, .05, .16), S, (0, 45, 0)), box((0, -.17, 0), (1.2, .05, .16), S, (0, -45, 0))))
    def puck():
        with one(): lathe([(.14, 0), (.16, .05), (.16, .14), (.14, .19)], D, n=16)
    s('Puck', puck)
    def bell():
        with one(): lathe([(.40, 0), (.36, .05), (.27, .2), (.22, .36), (.10, .44)], L, n=22, sharp=70); torus((0, 0, .5), .07, .025, L, (90, 0, 0), n=12, k=5)
        ball((.05, 0, -.05), .08, K, n=8)
    s('Bell', bell)
    def dizzy():
        for q in (-1, 1):
            ball((q * .1, -.265, .2), .075, W, (.9, .5, 1.25), n=10)
            with put(plain=True): [box((q * .1, -.312, .2), (.085, .008, .02), K, (0, a, 0)) for a in (45, -45)]
        with put(plain=True): ball((0, -.33, .07), .05, K, (1, .4, 1.1), n=8)
    s('Dizzy', dizzy)
    def flag():
        cyl((0, 0, -.2), (0, 0, 1.0), .018, K, n=6); poly([(0, 0), (.28, .04), (.52, -.03), (.52, .32), (.26, .38), (0, .34)], .012, W, (0, 0, .62))
    s('Flag', flag); s('CrestA', crest, G(.30)); s('CrestB', crest, G(.42)); s('CrestC', crest, G(.22))
    def jet():
        with one(): tube([(0, 0, 0), (0, -.5, .2), (0, -1.1, -.5), (0, -1.45, -1.7)], .055, W, radii=[.7, 1, 1.3, 1.8], each=5, n=9)
    s('Jet', jet)
    def parasol():
        n = 8
        for i in range(n):
            a0, a1 = i / n * math.tau, (i + 1) / n * math.tau
            with one(): add([(q * math.cos(t), q * math.sin(t), z) for q, z in ((.8, .0), (.6, .2), (.3, .33), (.01, .38)) for t in (a0, a1)], [(2 * k, 2 * k + 1, 2 * k + 3, 2 * k + 2) for k in range(3)], C if i % 2 else W, sharp=70)
        cyl((0, 0, -.8), (0, 0, .45), .016, K, n=6)
    s('Parasol', parasol)
    def dart():
        # As large as a cartoon's dart has to be, held a bit before its middle
        cyl((0, .10, 0), (0, .26, 0), .008, K, .002, n=6)
        with one(): lathe([(.012, -.07), (.026, -.04), (.028, .06), (.012, .11)], S, rot=(-90, 0, 0), n=12)
        cyl((0, -.20, 0), (0, -.06, 0), .011, D, n=6)
        with one(): [poly([(-.012, -.10), (-.075, -.17), (-.075, -.27), (0, -.23), (.075, -.27), (.075, -.17), (.012, -.10)], .008, C, rot=r) for r in ((-90, 0, 0), (-90, 90, 0))]
    s('Dart', dart)
    return names


def at_boater(f):
    with at((0, 0, -.17)): f()


if __name__ == '__main__':
    for n in everything(): print(n, len(merged(LIBRARY[n])[0]), end='; ')
