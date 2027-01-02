"""Red, Blue, the can and what flies about in Kick the Can. python3 models.py  ->  Assets/Resources/KickTheCan/Things.bytes

A kid is one mesh that the game bends, like Pop 'Em's (Art/PopEm/toons.py): bone 0 the chest (its middle is the hips), 1 the shorts, 2 the head, 3 and 4 the
hands, 5 and 6 the feet; limbs 0 and 1 the arms, 2 and 3 the legs, where z is how far along it is. part: a piece of a face, by the numbers in PART.
"""
from shapes import *
PART = dict(open=1, shut=2, cross=3, grin=4, oh=5, sly=6, grit=7)
RED, BLUE, WHITE, INK = C('d8261c'), C('2257d2'), C('f6f1e6'), C('17120f')


def put_part(n): return put(part=PART[n])


def shoe(c):
    """Seen from below more often than any other shoe."""
    white = C('f2ecdf')
    ball((0, .075, -.004), .1, c, (.84, 1.5, .72), n=18); ball((0, -.05, .045), .086, c, (.86, 1.05, 1.0), n=14)
    lathe([(.07, -.004), (.094, .0), (.097, .018), (.088, .036)], white, (0, .05, -.082), s=(.94, 1.78, 1), n=22); ball((0, .195, -.02), .066, white, (1.1, .7, .75), n=14)
    for i in range(7): y = -.085 + i * .046; box((0, y, -.092), (.155 * math.sqrt(max(.1, 1 - ((y - .05) / .19) ** 2)), .026, .02), c)
    for i in range(3): tube([(-.042, .05 + i * .036, .066 - i * .010), (0, .052 + i * .036, .083 - i * .011), (.042, .05 + i * .036, .066 - i * .010)], .009, white, each=3, n=5)


def head(skin, hair, hat, own):
    S, H, WH = C(skin), C(hair), C('fbf8f0')
    ball((0, 0, 0), .25, S, (1, .97, .96), n=26); [ball((q * .248, -.01, -.02), .056, S, (.5, 1, 1.1), n=10) for q in (-1, 1)]
    lathe([(.26 * math.sin(math.radians(a)), .26 * math.cos(math.radians(a))) for a in range(118, -1, -10)], H, (0, -.028, .014), (26, 0, 0), n=22, sharp=80)
    if hat == 'cap':  # back to front
        lathe([(.272 * math.sin(math.radians(a)), .25 * math.cos(math.radians(a))) for a in range(90, -1, -10)], own, (0, -.01, .065), (8, 0, 0), n=24, sharp=80)
        with at((0, -.2, .08), (12, 0, 0)): lathe([(.19, 0), (.2, .012), (.19, .026)], own, s=(1, .85, 1), n=22)
        ball((0, -.03, .32), .028, own, n=8)
        for i in range(4): ball((-.09 + i * .06, .219, .091), .034, H, (1, .7, 1.1), (0, -18, 0), n=8)
    else:
        lathe([(.276 * math.sin(math.radians(a)), .27 * math.cos(math.radians(a))) for a in range(90, -1, -10)], own, (0, -.01, .065), (7, 0, 0), n=24, sharp=80)
        torus((0, 0, .079), .26, .034, WH, (-7, 0, 0), n=26, k=7); ball((0, -.045, .37), .066, WH, n=12)
        for i in range(5): ball((-.14 + i * .07, .186 - abs(i - 2) * .011, .046), .042, H, (1, .7, 1.2), n=8)
    for q in (-1, 1):
        with put_part('open'):
            ball((q * .086, .2, 0), .066, WH, (.92, .55, 1.15), n=14); ball((q * .080, .234, -.004), .030, INK, (1, .4, 1.15), n=10); ball((q * .080 + .010, .245, .010), .008, WH, n=6)
        with put_part('shut'): tube([(q * .15, .195, .0), (q * .086, .237, -.024), (q * .03, .24, .0)], .012, INK, each=4, n=5)
        with put_part('cross'): [box((q * .086, .236, 0), (.12, .02, .024), INK, (0, a, q * -14)) for a in (45, -45)]
        tube([(q * .14, .2, .108), (q * .09, .224, .124), (q * .036, .232, .106)], .013, H, each=4, n=6)
        ball((q * .142, .176, -.07), .036, C('e88a78'), (1, .35, .7), (0, 0, -q * 38), n=10)
    ball((0, .256, -.05), .03, S, (1.1, 1, .9), n=10)
    mouth, tongue = C('5a1512'), C('e0655a')
    with put_part('grin'): ball((0, .213, -.118), .083, mouth, (1, .42, .56), (12, 0, 0), n=16); box((0, .243, -.092), (.11, .018, .022), WH, (16, 0, 0)); ball((0, .233, -.146), .036, tongue, (1.1, .5, .5), n=8)
    with put_part('oh'): ball((0, .218, -.128), .05, mouth, (1, .5, 1.25), n=12); ball((0, .238, -.158), .026, tongue, (1.1, .4, .6), n=8)
    with put_part('sly'): tube([(-.09, .212, -.1), (-.02, .24, -.122), (.065, .224, -.1), (.105, .2, -.066)], .013, mouth, each=5, n=6)
    with put_part('grit'): ball((0, .213, -.12), .072, WH, (1.15, .4, .5), n=12); box((0, .2425, -.12), (.15, .006, .009), mouth); [box((x, .242, -.12), (.007, .006, .05), mouth) for x in (-.045, 0, .045)]


def hand(side, skin):
    S = C(skin); r = .062
    ball((0, 0, 0), r, S, (1, .85, 1), n=12)
    for k in (-1, 0, 1): ball((k * r * .62, .01, r * .95), r * .42, S, (.95, 1, 1.5), (0, k * 18, 0), n=8)
    ball((side * r * .95, .01, r * .1), r * .40, S, (1, 1, 1.5), (0, side * 55, 0), n=8)


def kid(name, own, pants, skin, hair, hat, sole):
    S = C(skin); P = C(pants); W_ = WHITE
    with shape(name):
        with put(bone=0):
            lathe([(.12, -.045), (.214, -.04), (.216, .08), (.202, .2), (.17, .34), (.1, .45), (.06, .49)], own, s=(1, .84, 1), n=22, sharp=80); torus((0, 0, .47), .078, .024, W_, n=18, k=6); cyl((0, 0, .42), (0, 0, .58), .056, S)
        with put(bone=1): lathe([(.07, -.13), (.17, -.1), (.19, -.03), (.185, .0)], P, s=(1, .86, 1), n=20, sharp=80)
        with put(bone=2): head(skin, hair, hat, own)
        for i, q in ((3, 1), (4, -1)):
            with put(bone=i): hand(q, skin)
        for i in (5, 6):
            with put(bone=i): shoe(sole)
        for i in range(4):
            k = 14
            with put(limb=(i,)):
                if i < 2:
                    lathe([(.043, j / k) for j in range(k + 1)], S, n=10, sharp=80)
                    lathe([(.01, .0), (.074, .01), (.08, .12), (.078, .26), (.082, .40), (.05, .405)], own, n=14, sharp=70)
                else:
                    lathe([(.052, .3 + .7 * j / k) for j in range(k + 1)], S, n=10, sharp=80)
                    lathe([(.02, .0), (.092, .01), (.092, .12), (.094, .24), (.098, .36), (.104, .5), (.06, .505)], P, n=14, sharp=70)
                    lathe([(.05, .70), (.061, .71), (.06, .8), (.058, .9), (.056, 1.)], W_, n=12, sharp=70); lathe([(.05, .735), (.066, .74), (.066, .765), (.05, .77)], own, n=12, sharp=80)


def soft(loc, size, m, r=.02, rot=(0, 0, 0)):
    """A box out of clay: no edge of it is sharp."""
    h = [a / 2 for a in size]; r = min(r, *h); at_ = [[-a, -a + r * .12, -a + r * .5, -a + r, a - r, a - r * .5, a - r * .12, a] for a in h]
    for side in range(3):
        for q in (-1, 1):
            a, b = (side + 1) % 3, (side + 2) % 3; v = []
            for y in at_[b]:
                for x in at_[a]:
                    p = [0, 0, 0]; p[side], p[a], p[b] = q * h[side], x, y; into = [max(-(h[k] - r), min(h[k] - r, p[k])) for k in range(3)]; d = np.array(p) - into; v.append(into + r * d / (np.linalg.norm(d) + 1e-9))
            add(v, [(j * 8 + i, j * 8 + i + 1, j * 8 + i + 9, j * 8 + i + 8)[::q] for j in range(7) for i in range(7)], m, loc, rot, sharp=180)


def can(name, dents):
    """Lies along z, with its middle at 0. Rolled out of cream, with a green band round it and four spots pressed onto that."""
    r, h = .134, .35
    def out(p):
        a, z, R = math.atan2(p[1], p[0]), p[2] / h + .5, math.hypot(p[0], p[1]); R *= 1 + .022 * math.sin(2 * a + .7 + z) + .010 * math.sin(3 * a + 4 * z)
        for da, dz, size, deep in dents:
            q = math.hypot(((a - da + math.pi) % math.tau - math.pi) * r, (z - dz) * h) / (size * h)
            if q < 1: R -= deep * r * (1 - q * q) ** 2 * (R / r) * (1 - min(1, abs(2 * p[2] / h)) ** 5)
        return (R * math.cos(a), R * math.sin(a), p[2])
    green, cream, gold, rim = C('46a24f'), C('f3e8c8'), C('eab23a'), C('c6cacf')
    with shape(name):
        s = kit.now[0]
        lathe([(r, (z / 28 - .5) * h) for z in range(29)], cream, n=48, caps=False, sharp=80)
        def band(z0, z1, m, lift):  # with round edges
            n = 9; lathe([(r + lift * math.sin(math.acos(max(-1, min(1, 1 - 2 * i / n)))) ** .5 - .002, (z0 + (z1 - z0) * i / n - .5) * h) for i in range(n + 1)], m, n=48, caps=False, sharp=80)
        band(.20, .80, green, .010); band(.17, .235, gold, .017); band(.765, .83, gold, .017)
        for k in range(4):  # a ball, pressed flat
            a0, z0 = (k + .5) * math.tau / 4, .045 * (k % 2 * 2 - 1); v, f = [], []
            for i in range(7):
                for j in range(20): q = i / 6; w = .054 * math.sin(q * math.pi / 2) / r; R = r + .007 + .013 * math.cos(q * math.pi / 2) ** .7; a = a0 + w * math.cos(j / 20 * math.tau); v.append((R * math.cos(a), R * math.sin(a), z0 + w * r * 1.08 * math.sin(j / 20 * math.tau)))
            add(v, [(i * 20 + j, (i + 1) * 20 + j, (i + 1) * 20 + (j + 1) % 20, i * 20 + (j + 1) % 20) for i in range(6) for j in range(20)], cream, sharp=80)
        for i in range(len(s.v)): s.v[i] = np.array([out(p) for p in s.v[i]])
        for z in (-h / 2, h / 2): torus((0, 0, z), r * 1.01, r * .105, rim, n=36, k=9)
        for q in (-1, 1): lathe([(r * .98, h * .468), (r * .86, h * .458), (r * .70, h * .478), (r * .001, h * .482)], rim if q > 0 else cream, s=(1, 1, q), n=30, caps=False, sharp=80)
        ball((0, .045, h * .49), .030, rim, (1, .72, .35), n=12)


def camcorder(name):
    """What each of them holds. The lens looks along y, and 0 is in the middle of it."""
    dark, grey, black, glass = C('45474f'), C('b9bcc0'), C('24252b'), C('4f7fb8', SHINY)
    with shape(name):
        soft((0, 0, 0), (.094, .205, .120), dark, .026); soft((0, -.012, .066), (.062, .15, .034), grey, .015); soft((0, -.110, -.004), (.078, .040, .096), black, .018)
        lathe([(.046, 0), (.050, .02), (.049, .05), (.044, .064)], black, (0, .088, .004), (-90, 0, 0), n=20, sharp=80); torus((0, .150, .004), .042, .013, grey, (90, 0, 0), n=20, k=8); ball((0, .146, .004), .036, glass, (1, .5, 1), n=14); ball((-.013, .163, .017), .008, C('f6f1e6'), n=7)
        tube([(.022, -.155, .088), (.022, -.09, .088), (.022, -.03, .086)], .024, black, n=12); torus((.022, -.152, .088), .021, .009, grey, (90, 0, 0), n=14, k=6)
        ball((-.026, .100, .046), .014, C('e8402f'), n=9); soft((.047, -.01, .008), (.010, .11, .030), C('eab23a'), .005)


def pop(name, points):
    """A star for every good kick, cut out by hand: gold, and a smaller one of cream on top."""
    jag = random.Random(4)
    with shape(name):
        for m, big, y0, tall in ((C('f7c93c'), 1, .0, .15), (C('fdf4dc'), .60, -.10, .13)):
            o = [(big * (1 if i % 2 == 0 else .50) * (1 + (jag.uniform(-.13, .13) if i % 2 == 0 else jag.uniform(-.05, .05))), math.tau * (i + jag.uniform(-.12, .12)) / (2 * points)) for i in range(2 * points)]; n = len(o); v = []
            for k, y in ((.93, .06), (1, .02), (.97, -.35), (.80, -.72), (.45, -.94), (.20, -.99)): v += [(r * (k if i % 2 == 0 else k + (1 - k) * .3) * math.sin(a), y0 + (y if y > 0 else y * tall), r * (k if i % 2 == 0 else k + (1 - k) * .3) * math.cos(a)) for i, (r, a) in enumerate(o)]
            add(v, [(j * n + i, (j + 1) * n + i, (j + 1) * n + (i + 1) % n, j * n + (i + 1) % n) for j in range(5) for i in range(n)] + [tuple(5 * n + i for i in range(n))[::-1]], m, sharp=75)   # nobody sees its back


if __name__ == '__main__':
    kid('Red', RED, '3d5478', 'e8b48c', '5a3018', 'cap', C('c92a20')); kid('Blue', BLUE, '6d5d42', '9c613c', '17110f', 'beanie', C('2757c4'))
    can('Can', [(-1.2, .5, .6, .16), (2.0, .75, .35, .12)]); can('Can1', [(-1.2, .5, .62, .30), (2.0, .75, .4, .22), (.6, .3, .45, .24)]); can('Can2', [(-1.2, .45, .7, .42), (2.0, .7, .5, .36), (.5, .3, .5, .36), (3.6, .25, .4, .3), (-2.4, .8, .4, .25)])
    camcorder('Camcorder')
    pop('Pop', 9)
    with shape('Bit'): ball((0, 0, 0), 1, C('ffffff'), n=10)
    with shape('Rod'): lathe([(1, 0), (1, 1)], C('f6efdc'), n=7)
    with shape('Star'): [ball((0, 0, 0), .56, C('f7c93c'), (1, .5, 1), n=12)] + [lathe([(.40, .2), (.30, .55), (.13, .9), (.05, 1.02), (.001, 1.04)], C('f7c93c'), rot=(0, i * 72, 0), n=10, s=(1, .62, 1), sharp=80) for i in range(5)]
    with shape('Sky'):  # from inside
        ball((0, 0, 0), 1, C('ffffff'), n=36); s = kit.now[0]; s.f = [f[:, ::-1] for f in s.f]
    made = {n: coloured(n) for n in kit.LIBRARY}; write(os.path.join(MADE, 'Things.bytes'), made)
    print({n: (len(m[0]), m[4].size // 3) for n, m in made.items()}, os.path.getsize(os.path.join(MADE, 'Things.bytes')))
