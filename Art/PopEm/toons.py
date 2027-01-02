"""Everybody in Pop 'Em: the two players, the man at the stall, and the crowd. Each is one mesh that the game bends (see FairToon.cs and FairToon.shader).

bone 0 the chest (its middle is the hips), 1 the trousers, 2 the head, 3 and 4 the hands, 5 and 6 the feet. Limbs are 8 left arm, 9 right arm, 10 left leg,
11 right leg: there z is how far along it a point is, 0 to 1.
part: 0 is always there. The others are faces and hands to choose from, by the numbers in PART.
"""
from kit import *
PART = dict(open=1, pupil=2, shut=3, cross=4, flat=5, grin=6, scream=7, brows=8, handL=9, handR=10, gun=11, hat=12, teeth=13)


def glove(side, open_=True):
    r = .082
    with one():
        ball((0, 0, 0), r, W, (1.05, .7, 1), n=12)
        for k in (-1, 0, 1): ball((k * r * .72, 0, r * 1.05), r * .40, W, (.95, 1, 1.9), (0, k * 22, 0), n=8)
        ball((side * r * 1.05, 0, r * .1), r * .38, W, (1, 1, 1.6), (0, side * 62, 0), n=8); torus((0, 0, -r * .95), r * .62, r * .24, W, n=12, k=5)


def gun(f=1.4):
    """A revolver, barrel along +y, grip down, trigger at the origin."""
    cyl((0, .05, .06), (0, .36, .06), .026 * f, S, n=14); cyl((0, .33, .06), (0, .375, .06), .033 * f, L, n=14); cyl((0, .374, .06), (0, .3765, .06), .017 * f, K, n=10)
    box((0, .2, .06 + .03 * f), (.012, .3, .012), S); box((0, .35, .06 + .045 * f), (.01, .03, .022), L); box((0, .1, .03 * f), (.02 * f, .22, .025), S)
    cyl((0, -.045, .05), (0, .055, .05), .05 * f, S, n=16)
    for i in range(6): a = i / 6 * math.tau; cyl((.05 * f * math.cos(a), -.02, .05 + .05 * f * math.sin(a)), (.05 * f * math.cos(a), .058, .05 + .05 * f * math.sin(a)), .013 * f, K, n=6)
    box((0, -.07, .045), (.034 * f, .05, .1), S); box((0, 0, -.01), (.03 * f, .14, .02), S); torus((0, .005, -.03), .03, .006 * f, L, (0, 90, 0), n=12, k=5); box((0, -.105, .1), (.014, .02, .05), L, (-35, 0, 0))
    with at((0, -.1, -.045), (-24, 0, 0)): box((0, 0, 0), (.036 * f, .062, .15), K); ball((0, -.004, -.075), .03 * f, K, (.75, 1.1, .7), n=8)


def armed(side):
    """The hand with the gun in it. Bone 4 has its middle where the trigger is, and the barrel along y."""
    with one():
        ball((0, -.13, -.045), .082, W, (.95, 1.1, 1.1), n=12); ball((side * .05, -.06, .035), .034, W, (.8, 1.7, .8), n=8)
        for f in range(3): ball((side * -.028, -.085, -.02 - f * .048), .038, W, (1.35, 1.2, .72), n=8)
        torus((0, -.2, -.10), .06, .022, W, (-62, 0, 0), n=12, k=5)
    with at(s=1.45): gun()


def head(hat, own, skin, hair):
    WH, SK = W, G(skin)
    with one():
        ball((0, 0, 0), .25, SK, (1, 1, .95), n=24); ball((0, .09, -.08), .2, SK, (1.12, 1, .75), n=16)
        for q in (-1, 1): ball((q * .255, -.01, -.02), .07, SK, (.45, 1, 1), n=10)
    if hat != 'bald': lathe([(.252 * math.sin(math.radians(a)), .252 * math.cos(math.radians(a))) for a in range(128, 0, -16)] + [(.001, .252)], G(hair), (0, -.022, .015), (14, 0, 0), n=20, caps=False, sharp=80)
    with put(part=PART['hat']):
        if hat in ('cap', 'prop'):
            with one(): lathe([(.284 * math.sin(math.radians(a)), .25 * math.cos(math.radians(a))) for a in range(90, -1, -10)], own, (0, -.008, .06), (6, 0, 0), n=22, sharp=80); poly(circle(.22, 14, 1, .8, 0, 180), .026, own, (0, .17, .115), (-76, 0, 0))
            ball((0, .01, .32), .032, K, n=8)
            if hat == 'prop':
                cyl((0, .01, .33), (0, .01, .4), .01, K, n=6)
        if hat == 'boater': boater()
        if hat == 'bowler':
            with one(): lathe([(.31, 0), (.33, .03), (.31, .045)], G(.05), (0, 0, .13), n=20); ball((0, 0, .17), .225, G(.05), (1, 1, 1.05), n=18)
            lathe([(.232, 0), (.232, .045)], L, (0, 0, .18), n=18)
        if hat == 'bow':
            with one(): [ball((q * .1, 0, .29), .09, L, (1.2, .6, .8), (0, q * 18, 0), n=10) for q in (-1, 1)]; ball((0, -.01, .28), .045, L, n=8)
        if hat == 'bun': ball((0, -.05, .31), .12, G(.7), n=12)
    for q in (-1, 1):
        with put(part=PART['open']): ball((q * .085, .222, .01), .076, WH, (.9, .4, 1.35), n=14)
        with put(part=PART['pupil'], plain=True): poly([(0, 0)] + circle(.045, 14, .85, 1.2, 20, 340), .004, K, (q * .082, .264, .01), (0, 0, 180 - q * 8), thin=True)
        with put(part=PART['shut'], plain=True): tube([(q * .15, .215, .055), (q * .05, .252, .01), (q * .15, .215, -.035)], .012, K, each=3, n=5)
        with put(part=PART['cross'], plain=True): [box((q * .085, .245, .01), (.13, .02, .026), K, (0, a, q * -12)) for a in (45, -45)]
        if hat not in ('cap', 'prop'):  # under a cap they'd come through the brim
            with put(part=PART['brows'], plain=True): tube([(q * .15, .2, .12), (q * .09, .225, .165), (q * .035, .235, .14)], .012, K, each=3, n=5)
    ball((0, .3, -.045), .042, K, (1.2, 1, .9), n=10)
    with put(part=PART['scream'], plain=True): ball((0, .235, -.15), .1, K, (.85, .5, 1.05), n=14); ball((0, .279, -.195), .05, G(.45), (1, .4, .6), n=10); box((0, .286, -.075), (.09, .012, .03), WH)
    with put(part=PART['grin'], plain=True): tube([(-.15, .2, -.09), (-.07, .262, -.145), (.07, .262, -.145), (.15, .2, -.09)], .012, K, each=4, n=5)
    with put(part=PART['flat'], plain=True): tube([(-.1, .24, -.13), (0, .27, -.14), (.1, .24, -.13)], .011, K, each=4, n=5)
    with put(part=PART['teeth']): ball((0, .245, -.145), .085, WH, (1.15, .35, .5), n=12)
    with put(part=PART['teeth'], plain=True): box((0, .278, -.145), (.17, .006, .009), K); [box((x, .277, -.145), (.008, .006, .06), K) for x in (-.05, 0, .05)]


def boater():
    with one(): lathe([(.34, 0), (.34, .025)], L, (0, 0, .17), n=22); lathe([(.21, 0), (.21, .15)], L, (0, 0, .19), n=20)
    lathe([(.216, 0), (.216, .05)], K, (0, 0, .2), n=20)


def toon(name, own, hat, skirt=False, tie=True, skin=.82, hair=.012, shoe=.07, armed_=False):
    with shape(name):
        with put(bone=0):
            with one():
                if skirt: lathe([(.33, -.24), (.30, -.2), (.2, .05), (.17, .3), (.13, .45), (.06, .54)], own, n=20)
                else: lathe([(.09, -.1), (.19, -.04), (.235, .1), (.215, .28), (.16, .44), (.08, .53), (.06, .55)], own, s=(1, .88, 1), n=20, sharp=80)
            if tie: torus((0, 0, .51), .095, .032, W, n=18, k=6)
        if not skirt:
            with put(bone=1): lathe([(.07, -.14), (.17, -.11), (.225, .0), (.23, .03)], K, s=(1.02, .9, 1), n=20, sharp=80)
        with put(bone=2): head(hat, own, skin, hair)
        with put(bone=3, part=PART['handL']): glove(1)
        with put(bone=4, part=PART['handR']): glove(-1)
        if armed_:
            with put(bone=4, part=PART['gun']): armed(-1)
        for i, q in ((5, -1), (6, 1)):
            with put(bone=i), one(): ball((0, .05, -.005), .1, G(shoe), (.85, 1.65, .72), n=14); ball((0, -.06, .02), .07, G(shoe), (.95, 1, 1), n=10)
        for i in range(4):
            arm = i < 2; k = 11
            with put(limb=(i,)):
                n = count(9); r = .034 if arm else .043
                v = [(r * math.cos(a), r * math.sin(a), j / k) for j in range(k + 1) for a in (h / n * math.tau for h in range(n))]
                f = [(j * n + h, j * n + (h + 1) % n, (j + 1) * n + (h + 1) % n, (j + 1) * n + h) for j in range(k) for h in range(n)]
                add(v if not arm else [(x, y, .12 + z * .88) for x, y, z in v], f, K, sharp=80)
                if arm:
                    # The sleeve is part of the shirt: no line in between
                    prof = [(.03, .0), (.075, .01), (.084, .10), (.084, .2), (.088, .36), (.05, .361)]; n = count(12); state['n'] = STAMP[name]; old = state['hold']; state['hold'] = True
                    v = [(r * math.cos(a), r * math.sin(a), z) for r, z in prof for a in (h / n * math.tau for h in range(n))]
                    add(v, [(j * n + h, j * n + (h + 1) % n, (j + 1) * n + (h + 1) % n, (j + 1) * n + h) for j in range(len(prof) - 1) for h in range(n)], own, sharp=80); state['hold'] = old; state['n'] += 40


STAMP = {}
HATS = ('bowler', 'boater', 'bow', 'bald', 'bun')


def everybody():
    def make(name, *a, **k): STAMP[name] = state['n'] + 1; toon(name, *a, **k); state['n'] += 50
    FINE[0] = 1.15
    make('Red', R, 'prop', shoe=.62, armed_=True); make('Blue', B, 'cap', shoe=.62, armed_=True)
    FINE[0] = .72
    for i, h in enumerate(HATS): make(f'Folk{i}', C, h, skirt=h in ('bow', 'bun'), tie=h not in ('bow', 'bun'), skin=(.82, .82, .78, .82, .76)[i], hair=(.012, .012, .2, .012, .012)[i])
    make('Boss', C, 'boater', skin=.82)
    FINE[0] = 1.0
    with shape('Propeller'):
        with one(): [ball((q * .09, 0, 0), .09, W, (1, .35, .16), n=10) for q in (-1, 1)]
    return ['Red', 'Blue', *(f'Folk{i}' for i in range(5)), 'Boss', 'Propeller']


if __name__ == '__main__':
    for n in everybody(): print(n, len(merged(LIBRARY[n])[0]), len(merged(LIBRARY[n])[4]))
