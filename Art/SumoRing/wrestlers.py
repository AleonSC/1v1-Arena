"""Sumo Ring's two wrestlers: python3 wrestlers.py. They go straight into Assets/Resources/SumoRing.

They have the same bones and take up the same room. Red is ruddy, with whiskers and a plain knot; blue is pale, clean-shaven, and has
his hair in the fan of a champion: on old prints that is how two wrestlers are told apart.
"""
from concurrent.futures import ProcessPoolExecutor
from base import *

TORSO, ARM, LEG = 'hips spine chest neck armL armR belly', 'chest armL foreL', 'hips thighL calfL'

def palm(s=1.):
    """An open hand, for pushing. In the frame of the hand: y out along the arm, x to the thumb, z the back of the hand."""
    f = [box((0, .045, 0), (.046, .048, .022), .02)]
    for x, l in ((-.036, .128), (-.012, .142), (.013, .144), (.037, .130)): f += [cap((x, .085, 0), (x * 1.12, l - .02, -.010), .0165, .0155), cap((x * 1.12, l - .02, -.010), (x * 1.15, l + .006, -.026), .0155, .014)]
    f += [cap((.040, .025, -.004), (.076, .075, -.018), .019, .016)]
    b = su(.008, *f); b = su(.025, b, cap((0, -.04, 0), (0, .02, 0), .036, .038))
    return S(lambda P: b(P / s) * s, b.lo * s, b.hi * s)

def trunk():
    a = su(.10, ell((0, .80, .085), (.43, .33, .40)), ell((0, 1.02, .0), (.41, .24, .30)), ell((0, .63, -.02), (.37, .19, .33)))
    a = su(.05, a, both(ell((.165, 1.045, .215), (.175, .12, .13), rot(0, 18, 0))), both(ell((.36, 1.10, -.005), (.155, .15, .155))))
    a = su(.07, a, both(ell((.165, .585, -.19), (.185, .17, .17))), cap((0, 1.14, -.02), (0, 1.30, .0), .20, .165), both(cap((.10, 1.22, -.03), (.32, 1.17, -.02), .085, .09)))
    return a

def belt(t, y0, y1, out, tilt=.10):
    """A band round the hips, a little lower in front, under the belly."""
    def f(P):
        y = P[:, 1] + tilt * (P[:, 2] - 0.0); d = t(P) - out; e = np.abs(y - (y0 + y1) / 2) - (y1 - y0) / 2; q = np.maximum(.02 - np.abs(d - e), 0) / .02
        return np.maximum(d, e) + q * q * .02 * .25
    return S(f, t.lo - out, t.hi + out)

def wrestler(who):
    r = Wrestler(); b = Figure(r); J = r.J; red = who == 0
    skin = '#e0a27c' if red else '#f3dcc0'; own = '#c8281c' if red else '#1f4f9e'; pale = '#f2b8a4' if red else '#b9cdea'; hair = '#17161a'
    t = trunk()
    b.add(t, skin, .0145, TORSO, mat=SKIN, tris=3600, sharp=4)
    b.add(both(ell((.185, 1.02, .345), (.024, .022, .012))), '#b5654c' if red else '#d99a86', .006, 'chest', mat=CHEEK, tris=120)

    # The belt: four times round, a flap down the front and between the legs, a big knot behind, and the strings
    b.add(folds(belt(t, .535, .800, .052), .006, 95, 1, 2), own, .0115, 'hips spine', mat=OWN, tris=3000, sharp=5)
    b.add(su(.03, box((0, .55, .335), (.115, .115, .030), .02, rot(-14)), cap((0, .46, .30), (0, .42, .02), .085, .075), cap((0, .42, .02), (0, .52, -.33), .075, .07)), own, .011, 'hips', mat=OWN, tris=900)
    k = V(0, .735, -.40)
    b.add(su(.02, ell(k, (.085, .075, .06)), both(ell(k + V(.10, .045, -.01), (.10, .055, .045), rot(0, 0, 28))), both(ell(k + V(.085, -.07, -.005), (.085, .05, .04), rot(0, 0, -38)))), own, .009, 'hips spine', mat=OWN, tris=900)
    for i in range(-3, 4):
        x = i * .043; b.add(cap((x, .60, .385 - abs(i) * .006), (x * 1.12, .345, .395 - abs(i) * .006), .0125, .0145), pale if i % 2 else own, .006, 'strings', mat=FRINGE, tris=70)

    # Arms and legs
    e, h, a0, d = J['foreL'], J['handL'], J['armL'], r.arm
    arm = su(.05, cap(a0, a0 + .6 * (e - a0), .128, .125), cap(a0 + .5 * (e - a0), e, .122, .098), cap(e, e + .4 * (h - e), .102, .100), cap(e + .4 * (h - e), h, .098, .062))
    b.pair(arm, skin, .012, ARM, mat=SKIN, tris=1100); b.pair(r.hand(palm(1.32)), skin, .0075, 'handL', mat=SKIN, tris=1100)
    b.pair(cap(e + d * .150, e + d * .205, .088, .080), own, .009, 'foreL', mat=OWN, tris=260)
    t0, k0, f0 = J['thighL'], J['calfL'], J['footL']
    leg = su(.05, cap(t0 + V(-.005, -.05, 0), k0 + V(0, .02, 0), .180, .150), cap(k0, k0 + V(0, -.10, -.015), .142, .138), cap(k0 + V(0, -.10, -.015), f0, .135, .088))
    b.pair(leg, skin, .013, LEG, mat=SKIN, tris=1300)
    p = lambda x, y, z: f0 + V(x, y, z)
    foot = su(.03, ell(p(0, -.035, .03), (.078, .050, .115)), ell(p(.004, -.045, .125), (.085, .040, .080)), cap(p(0, .03, -.01), p(0, -.03, 0), .085, .080))
    foot = su(.008, foot, *[ell(p(x, -.056, z), (q, q * .95, q * 1.15)) for x, z, q in ((-.056, .200, .031), (-.012, .208, .025), (.024, .200, .023), (.054, .184, .021), (.078, .162, .019))])
    b.pair(above(foot, .0035, .004), skin, .0095, 'footL', mat=SKIN, tris=900)
    b.pair(cap(f0 + V(0, .055, -.004), f0 + V(0, .095, -.004), .100, .108), own, .010, 'calfL footL', mat=OWN, tris=300)

    # The head, large, and a face that can be read from far above
    c = J['head'] + V(0, .195, .025); p = lambda x, y, z: (c[0] + x, c[1] + y, c[2] + z)
    head = su(.06, ell(p(0, .02, -.01), (.196, .205, .200)), both(ell(p(.085, -.085, .055), (.118, .100, .112))), ell(p(0, -.13, .075), (.090, .060, .085)))
    head = cut(head, both(ell(p(.082, .025, .212), (.055, .032, .030))), .03)
    head = su(.018, head, both(cap(p(.030, .068, .190), p(.135, .074, .140), .022)), cap(p(0, .035, .190), p(0, -.018, .212), .016, .026), both(ell(p(.024, -.024, .205), (.019, .015, .018))))
    ear = cut(ell(p(.200, -.005, -.015), (.026, .062, .042), rot(0, 18, -8)), ell(p(.218, .0, .003), (.016, .036, .022)), .01)
    b.add(su(.012, head, both(ear)), skin, .0105, 'head', mat=SKIN, tris=3200); b.add(cap(J['neck'] + V(0, -.05, 0), J['head'] + V(0, .06, 0), .165, .150), skin, .016, 'chest neck head', mat=SKIN, tris=300)
    b.pair(ell(p(.082, .022, .164), (.040, .030, .032)), '#fbf4e4', .0055, 'head', mat=WHITE, ex=1, tris=260)
    b.pair(ell(p(.074, .020, .190), (.020, .024, .012)), '#141014', .004, 'head', mat=BLACK, ex=1, tris=160)
    b.pair(cap(p(.040, .044, .196), p(.128, .056, .150), .0088, .0080), '#141014', .004, 'head', mat=BLACK, ex=1, tris=200)                                       # the lid
    b.pair(su(.004, cap(p(.040, .034, .200), p(.092, .012, .186), .0095), cap(p(.092, .012, .186), p(.132, .034, .150), .0095, .007)), '#141014', .0045, 'head', mat=BLACK, ex=2, tris=240)  # squeezed shut
    fat = 1.35 if red else .85
    b.pair(su(.01, cap(p(.026, .080, .206), p(.088, .112, .186), .019 * fat, .020 * fat), cap(p(.088, .112, .186), p(.150, .100, .130), .020 * fat, .008)), hair, .006, 'head', mat=HAIR, tris=360)
    b.pair(ell(p(.128, -.052, .150), (.036, .026, .016), rot(0, 40, 0)), '#d8553e' if red else '#ee9a8a', .006, 'head', mat=CHEEK, tris=160)
    b.add(su(.004, cap(p(-.044, -.086, .183), p(0, -.080, .197), .0085), cap(p(0, -.080, .197), p(.044, -.086, .183), .0085)), '#7c1a14', .0045, 'head', mat=BLACK, ex=1, tris=200)
    b.add(ell(p(0, -.088, .175), (.062, .034, .028)), '#5a120e', .006, 'head', mat=BLACK, ex=2, tris=260); b.add(box(p(0, -.083, .194), (.050, .016, .010), .007), '#fbf4e4', .005, 'head', mat=WHITE, ex=2, tris=220)

    # Oiled hair, drawn back and up
    cap0 = cut(grow(ell(p(0, .035, -.025), (.200, .205, .202)), .012), box(p(0, -.075, .13), (.30, .185, .165), .06), .03); cap0 = cut(cap0, box(p(0, -.26, 0), (.4, .13, .4), .02), .02)
    b.add(folds(cap0, .004, 70, 0, 3), hair, .0105, 'head', mat=HAIR, tris=1800)
    q = J['knot']; b.add(cap(q + V(0, -.03, .012), q + V(0, .045, .0), .052, .046), hair, .009, 'head knot', mat=HAIR, tris=300); b.add(tor(q + V(0, .030, .004), .047, .014), '#f6efe0', .006, 'knot', mat=CLOTH, tris=300)
    if red: b.add(su(.02, cap(q + V(0, .055, -.045), q + V(0, .080, .05), .046, .044), cap(q + V(0, .080, .05), q + V(0, .055, .150), .044, .036)), hair, .009, 'knot', mat=HAIR, tris=600)
    else: b.add(folds(su(.02, cap(q + V(0, .055, -.05), q + V(0, .085, .04), .046, .046), ell(q + V(0, .082, .120), (.115, .026, .085)), ell(q + V(0, .078, .160), (.135, .020, .040))), .003, 110, 0, 5), hair, .008, 'knot', mat=HAIR, tris=900)
    if red:   # whiskers down to the jaw
        b.pair(su(.02, cap(p(.186, -.02, .035), p(.172, -.095, .065), .030, .036), cap(p(.172, -.095, .065), p(.120, -.140, .110), .034, .014)), hair, .008, 'head', mat=HAIR, tris=420)
    b.write(f'Wrestler{who}')

if __name__ == '__main__':
    with ProcessPoolExecutor(2) as pool: list(pool.map(wrestler, (0, 1)))
