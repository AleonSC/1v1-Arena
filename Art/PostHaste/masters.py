"""The two masters of Post Haste: python3 masters.py. They go straight into Assets/Resources/PostHaste."""
import os, sys, time
from concurrent.futures import ProcessPoolExecutor
from sdf import *

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Resources', 'PostHaste')
TORSO, ARM, LEG = 'hips spine chest neck armL armR', 'chest armL foreL', 'hips thighL calfL'

def fist(s=1.):
    """In the frame of the hand: y out along the arm, x to the front (thumb), z the back of the hand."""
    f = [box((0, .04, 0), (.040, .040, .021), .018)]
    for x, l in ((-.030, .076), (-.010, .084), (.011, .086), (.031, .080)):
        f += [cap((x, l - .012, .012), (x, l, -.018), .0125), cap((x, l, -.018), (x * .95, l - .038, -.031), .0118)]
    f += [cap((.040, .022, -.008), (.036, .052, -.034), .0145, .012), cap((.036, .052, -.034), (.004, .062, -.043), .012, .0105)]
    b = su(.006, *f); w = cap((0, -.03, 0), (0, .02, 0), .027, .030); b = su(.02, b, w)
    return S(lambda P: b(P / s) * s, b.lo * s, b.hi * s)

def face(hc, s=1., nose=1., jaw=1., brow=1.):
    """A head without hair. hc: between the ears."""
    p = lambda x, y, z: (hc[0] + x * s, hc[1] + y * s, hc[2] + z * s)
    a = su(.03 * s, ell(p(0, .028, -.012), (.079 * s, .092 * s, .098 * s)), ell(p(0, -.045, .022), (.060 * s * jaw, .078 * s, .070 * s)))
    a = su(.022 * s, a, cap(p(-.022 * jaw, -.106, .062), p(.022 * jaw, -.106, .062), .021 * s), both(ell(p(.047, -.020, .058), (.024 * s, .020 * s, .022 * s))), both(cap(p(.052 * jaw, -.085, .02), p(.066, -.03, -.01), .02 * s)))
    a = cut(a, both(ell(p(.032, .004, .098), (.021 * s, .015 * s, .020 * s))), .014 * s)
    a = su(.013 * s, a, both(cap(p(.010, .023, .088), p(.052, .024, .066), .0115 * s * brow)))
    a = su(.010 * s, a, cap(p(0, .010, .086), p(0, -.026, .086 + .026 * nose), .009 * s, .0135 * s * nose), both(ell(p(.013 * nose, -.032, .092), (.010 * s, .008 * s, .011 * s))))
    a = su(.008 * s, a, cap(p(-.018, -.058, .087), p(.018, -.058, .087), .008 * s), cap(p(-.015, -.073, .085), p(.015, -.073, .085), .009 * s))
    ear = cut(ell(p(.083, -.008, -.012), (.012 * s, .030 * s, .020 * s), rot(0, 18, -8)), ell(p(.093, -.004, -.004), (.008 * s, .017 * s, .010 * s)), .006 * s)
    return su(.006 * s, a, both(ear))

def features(b, hc, s, skin, hair, brows=1., eye='#f2ece0', iris='#20160f', tilt=.010):
    p = lambda x, y, z: (hc[0] + x * s, hc[1] + y * s, hc[2] + z * s)
    b.pair(ell(p(.032, .003, .077), .0145 * s), eye, .003 * s, 'head', mat=5, ex=1, tris=260)
    b.pair(ell(p(.030, .002, .0885), (.0068 * s, .0072 * s, .0045 * s)), iris, .0018 * s, 'head', mat=7, ex=1, tris=140)
    b.pair(ell(p(.032, .003, .078), (.0165 * s, .0150 * s, .0145 * s)), skin, .003 * s, 'head', ex=2, tris=260)
    b.pair(cap(p(.019, .001, .0925), p(.046, .001, .085), .0022 * s), '#1a1010', .0018 * s, 'head', mat=7, ex=2, tris=160)
    b.pair(su(.004, cap(p(.012, .024 - tilt, .098), p(.034, .030, .092), .0062 * s * brows, .0066 * s * brows), cap(p(.034, .030, .092), p(.056, .025, .072), .0066 * s * brows, .003 * s)), hair, .003 * s, 'head', mat=2, tris=260)
    b.add(cap(p(-.021, -.0655, .0935), p(.021, -.0655, .0935), .0024 * s), '#2a100c', .0018 * s, 'head', mat=7, ex=1, tris=180)
    b.add(ell(p(0, -.066, .088), (.021 * s, .017 * s, .013 * s)), '#2a100c', .003 * s, 'head', mat=7, ex=2, tris=240)
    b.add(box(p(0, -.056, .097), (.015 * s, .005 * s, .004 * s), .003 * s), '#efe6d2', .002 * s, 'head', mat=5, ex=2, tris=160)

HUMAN = dict(hip=.95, knee=.50, ankle=.085, spine=1.07, chest=1.22, neck=1.49, head=1.57, sh=(.185, 1.43), up=.285, fore=.262, hw=.095, top=1.83)
TORSO, ARM, LEG = 'hips spine chest neck armL armR', 'chest armL foreL', 'hips thighL calfL'

def trunk(w=1., d=1.):
    a = su(.07, ell((0, 1.33, .005), (.170 * w, .150, .115 * d)), ell((0, 1.13, .010), (.140 * w, .14, .098 * d)), ell((0, .97, 0), (.150 * w, .10, .108 * d)))
    return su(.05, a, both(ell((.170 * w, 1.425, -.012), (.070, .062, .066))), cap((0, 1.42, -.03), (0, 1.53, -.01), .070, .058))

def arms(r, a, b, c, swell=1.):
    J = r.J; e = J['foreL']; h = J['handL']; s = J['armL']; m = s + .45 * (e - s); q = e + .28 * (h - e)
    return su(.03, cap(s, m, a, a * .98 * swell), cap(m, e, a * .94 * swell, b), ell(e, b * 1.02), cap(e, q, b, b * 1.08 * swell), cap(q, h, b * 1.06 * swell, c))

def shoe(r, s=1.):
    f = r.J['footL']; p = lambda x, y, z: f + V(x, y, z) * s
    a = su(.03 * s, ell(p(.004, -.043, .130), (.044 * s, .034 * s, .062 * s)), ell(p(0, -.040, .02), (.037 * s, .042 * s, .068 * s)), cap(p(0, -.03, .08), p(0, .01, .005), .034 * s, .040 * s))
    return above(a, .012, .006)


def slab(s, y0, y1, k=.012):
    """What of it is between two heights."""
    m, h = (y0 + y1) / 2, (y1 - y0) / 2
    def f(P):
        d, e = s(P), np.abs(P[:, 1] - m) - h; q = np.maximum(k - np.abs(d - e), 0) / k; return np.maximum(d, e) + q * q * k * .25
    return S(f, np.maximum(s.lo, V(-9, y0, -9)), np.minimum(s.hi, V(9, y1, 9)))

def onto(s, x, z, out):
    """The spot that far above something, straight up from x and z."""
    y = np.linspace(1.7, 1.2, 800); P = np.stack([np.full(800, x), y, np.full(800, z)], 1).astype(np.float32); d = s(P)
    return P[np.argmax(d < out)]

def master(who):
    r = Rig(hip=.95, knee=.50, ankle=.085, spine=1.07, chest=1.22, neck=1.49, head=1.57, sh=(.170, 1.42), up=.285, fore=.262, hw=.095, sash=(.072, 1.045, .125), beard=(0, 1.555, .10))
    b = Body(r); J = r.J; black = who == 0; hc = J['head'] + V(0, .100, .020); s = 1.12; d = r.arm
    skin = '#efe6d4'; robe = '#1b1a1c' if black else '#f3efe4'; hair = '#17161a' if black else '#e9e4da'; sash = '#c5281c' if black else '#28508c'; wrap = '#d8d0be' if black else '#3a3a40'
    p = lambda x, y, z: (hc[0] + x * s, hc[1] + y * s, hc[2] + z * s); e, h, a0 = J['foreL'], J['handL'], J['armL']

    # The jacket, down over the hips, and what holds it together
    t = trunk(.95, 1.0); skirt = su(.05, ell((0, .97, .0), (.160, .11, .122)), slab(cap((0, 1.02, 0), (0, .80, .004), .135, .205), .80, 1.02, .02))
    coat = su(.03, grow(t, .016), slab(skirt, .815, 1.2, .02)); coat = cut(coat, cap((0, .70, 0), (0, .83, 0), .150, .150), .02)
    b.add(folds(coat, .007, 32, 1, 3), robe, .0105, TORSO + ' thighL thighR', mat=1, tris=4200, sharp=5)
    b.add(folds(slab(grow(t, .030), 1.006, 1.086, .016), .005, 85, 1, 4), sash, .0065, 'hips spine', mat=8, tris=2000)
    k = J['sash']; b.add(su(.012, ell(k + V(0, 0, .012), (.026, .024, .020)), ell(k + V(.030, .012, .006), (.026, .017, .014), rot(0, 0, 25)), ell(k + V(-.028, .010, .008), (.024, .015, .013), rot(0, 0, -25))), sash, .0045, 'hips spine', mat=8, tris=700)
    for x, l, a in ((.018, .40, 5), (-.012, .33, -4)): b.add(folds(su(.02, box(k + V(x, -l / 2, .010), (.024, l / 2, .006), .006, rot(3, 0, a)), box(k + V(x + l * .5 * np.sin(np.radians(a)), -l + .04, .012), (.028, .045, .006), .006, rot(3, 0, a))), .004, 40, 1, 2), sash, .0065, 'sash', mat=8, tris=560)
    b.add(both(cap((.078, 1.47, .080), (-.045, 1.12, .122), .013)), '#e8e0cf' if black else '#26252a', .006, 'spine chest', mat=1, tris=800)

    # Arms and legs
    sl = su(.03, cap(a0, e, .076, .070), cap(e, e + d * .17, .070, .102)); sl = cut(sl, cap(e + d * .06, e + d * .30, .040, .096), .01)
    b.pair(folds(sl, .006, 45, 1, 2), robe, .009, ARM, mat=1, tris=2200); b.pair(arms(r, .042, .038, .028), skin, .008, ARM, tris=1000); b.pair(r.hand(fist(1.18)), skin, .005, 'handL', tris=1700)
    b.pair(folds(cap(e + d * .19, h + d * .005, .034, .033), .003, 160, 1, 4), wrap, .005, 'foreL handL', mat=1, tris=700)
    t0, k0, f0 = J['thighL'], J['calfL'], J['footL']
    b.pair(folds(su(.05, cap(t0, k0, .105, .100), cap(k0, f0 + V(0, .10, -.01), .100, .088)), .010, 22, 0, 5), robe if black else '#cfc9bb', .010, LEG, mat=1, tris=2200)
    b.pair(folds(cap(f0 + V(0, .10, 0), f0 + V(0, -.005, 0), .043, .038), .003, 140, 1, 2), wrap, .006, 'calfL footL', mat=1, tris=600); b.pair(shoe(r, .98), '#26252a', .008, 'footL', mat=4, tris=700)

    # The head
    b.add(face(hc, s, 1.1, .95, 1.1), skin, .0055, 'head', tris=4400); b.add(cap(J['neck'] + V(0, -.03, 0), J['head'] + V(0, .05, 0), .052, .050), skin, .009, 'chest neck head', tris=400)
    features(b, hc, s, skin, hair, 1.7)
    if black:   # shaved, with beads
        n = 26; be = [ell(onto(coat, .108 * np.sin(a), -.012 + (.112 if np.cos(a) > 0 else .088) * np.cos(a), .009), .0155) for a in np.linspace(0, 2 * np.pi, n + 1)[:-1]]
        b.add(su(.002, *be), sash, .005, 'chest', mat=8, tris=2800)
        b.add(su(.01, both(cap(p(.010, -.043, .105), p(.045, -.062, .086), .007 * s, .004 * s)), cap(p(0, -.098, .086), p(0, -.125, .092), .012 * s, .004 * s)), hair, .0035, 'head', mat=2, tris=600)
    else:     # white hair up in a knot, and a beard down to the chest
        hs = cut(grow(ell(p(0, .032, -.018), (.086 * s, .096 * s, .104 * s)), .004), box(p(0, -.03, .065), (.2, .082 * s, .088 * s), .01), .01)
        b.add(folds(su(.02, hs, ell(p(0, .135, -.035), (.036 * s, .034 * s, .036 * s)), cap(p(0, .10, -.03), p(0, .13, -.035), .02 * s)), .002, 120, 0, 3), hair, .006, 'head', mat=2, tris=1500)
        b.add(cap(p(-.07, .137, -.035), p(.07, .143, -.035), .005 * s), '#17161a', .004, 'head', mat=4, tris=160)
        bd = su(.03, both(cap(p(.058, -.055, .048), p(.030, -.105, .072), .020 * s, .024 * s)), cap(p(0, -.100, .078), p(0, -.215, .092), .032 * s, .020 * s), cap(p(0, -.215, .092), p(.006, -.300, .088), .020 * s, .004 * s))
        b.add(folds(bd, .003, 170, 0, 2), hair, .006, 'head beard', mat=2, tris=1700, sharp=4)
        b.add(both(cap(p(.006, -.042, .106), p(.050, -.085, .084), .009 * s, .004 * s)), hair, .004, 'head', mat=2, tris=500)
    return b

def make(who):
    t = time.time(); os.makedirs(OUT, exist_ok=True); return who, *master(who).write(os.path.join(OUT, f'Master{who}.bytes')), round(time.time() - t, 1)

if __name__ == '__main__':
    with ProcessPoolExecutor(2) as pool:
        for who, n, f, took in pool.map(make, (0, 1)): print(f'Master{who}: {n} corners, {f} triangles, {took} s')
