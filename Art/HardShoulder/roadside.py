"""What stands beside the freeway and on the roofs: palms, billboards, water tanks, a bridge over it all. The road is at height 0, the
ground that houses and palms stand on lies 14 metres lower. Whoever drives by comes from -y."""
from kit import *
import kit
from rig import loft
from traffic import small

kit.COLOURS.update({'bark': ('#7d6a55', .95, 0, 0, .5), 'frond': ('#4d6b2c', .6, 0, .15, .2), 'frond_dark': ('#31491f', .65, 0, .1, .2), 'frond_dry': ('#96743f', .9, 0, 0, .3), 'plank': ('#6b4a32', .9, 0, 0, .6), 'tin': ('#8b8f92', .5, .6, 0, .6), 'roofing': ('#55524d', .9, 0, 0, .6),
    'ad_cream': ('#f0dfb6', .7, 0, .05, .25), 'ad_teal': ('#1f7f86', .7, 0, .05, .25), 'ad_navy': ('#16233f', .7, 0, .05, .25), 'ad_red': ('#c5301f', .7, 0, .05, .25), 'ad_sun': ('#f2a63a', .7, 0, .05, .25), 'ad_pink': ('#e0557a', .7, 0, .05, .25), 'ad_black': ('#141214', .7, 0, .05, .25)})
kit.GLOW.update({'glow_sign': ('#ffe9c4', 5), 'glow_beacon': ('#ff2a18', 14)})

def frond(at, turn, droop, long_, m, r):
    """One leaf: a rib that bends down, and leaflets hanging from it on both sides."""
    o = Vector(at); side = Vector((-math.sin(turn), math.cos(turn), 0)); out = Vector((math.cos(turn), math.sin(turn), 0)); n = 8; rib = []
    for i in range(n + 1): t = i / n; a = .75 - droop * t * 1.5; o = o + (out * math.cos(a) + Vector((0, 0, math.sin(a)))) * (long_ / n) if i else o; rib.append(o.copy())
    v, f = [], []
    for s in (-1, 1):
        for i in range(n):
            t = i / n; w = long_ * .23 * math.sin(math.pi * min(1, t * .92 + .10)) ** .7; a, b = rib[i], rib[i + 1]; d = (b - a).normalized()
            tip = a.lerp(b, .9) + side * s * w * r.uniform(.85, 1.1) + d * w * .55 - Vector((0, 0, w * r.uniform(.45, .8))); k = len(v); v += [a, a.lerp(b, .82), tip]; f.append((k, k + 1, k + 2))
    return raw('frond', v, f, m, True)

def palm(high=21.5, lean=.9, seed=1):
    kind('palm'); r = random.Random(seed); P = [Vector((lean * (t ** 2), .25 * lean * math.sin(t * 3), high * t)) for t in np.linspace(0, 1, 8)]
    loft([[(p.x + math.cos(a) * w, p.y + math.sin(a) * w, p.z) for a in np.linspace(0, math.tau, 8)[:-1]] for p, w in zip(P, (.34, .24, .20, .185, .175, .17, .17, .24))], 'bark', 'trunk', 2)
    top = P[-1]
    for i in range(9): t = i / 9 * math.tau + r.uniform(-.2, .2); frond(top - Vector((0, 0, .25)), t, 1.75, 1.7, 'frond_dry', r)
    for i in range(10): frond(top, i / 10 * math.tau + r.uniform(-.2, .2), r.uniform(1.15, 1.4), r.uniform(2.7, 3.2), 'frond_dark', r)
    for i in range(9): frond(top + Vector((0, 0, .1)), i / 9 * math.tau + .3 + r.uniform(-.2, .2), r.uniform(.65, .95), r.uniform(2.5, 3.0), 'frond', r)
    for i in range(4): frond(top + Vector((0, 0, .15)), i / 4 * math.tau + .5, .15, 1.9, 'frond', r)

def disc(x, z, r, y, m, n=40, a0=0, a1=math.tau): raw('disc', [(x + math.cos(a) * r, y, z + math.sin(a) * r) for a in np.linspace(a0, a1, n)[:-1 if a1 - a0 > 6.2 else None]], [tuple(range(n - 1 if a1 - a0 > 6.2 else n))], m)
def flat(pts, y, m): raw('flat', [(x, y, z) for x, z in pts], [tuple(range(len(pts)))], m)

def billboard(which):
    """Ten metres of it on one leg, its lower edge 5.4 metres over the road."""
    kind('board'); z0, z1, w = 5.4, 10.2, 5.2; Y = -.30; F = Y - .012
    rod((0, .35, -14), (0, .35, 5.0), .42, 'tin', seg=14); cube(-4.9, 4.9, .05, .65, 4.6, 5.0, 'tin', .03)
    for x in (-4.2, -1.4, 1.4, 4.2): cube(x - .07, x + .07, -.06, .30, 4.6, z1 - .1, 'tin', 0); rod((x, .9, 4.9), (x, .1, 8.6), .05, 'tin', seg=6)
    cube(-w, w, Y, -.06, z0, z1, 'ad_black', .02); [cube(x0, x1, Y - .07, Y + .02, a, b, 'steel', .02) for x0, x1, a, b in ((-w - .1, w + .1, z0 - .12, z0), (-w - .1, w + .1, z1, z1 + .12), (-w - .12, -w, z0 - .1, z1 + .1), (w, w + .12, z0 - .1, z1 + .1))]
    cube(-w, w, -1.25, -.32, z0 - .42, z0 - .36, 'tin', 0); pipe([(-w, -1.25, z0 - .36), (-w, -1.25, z0 + .30), (w, -1.25, z0 + .30), (w, -1.25, z0 - .36)], .022, 'tin', 1, smooth=False)
    for x in (-3.6, -1.2, 1.2, 3.6): rod((x, -.3, z0 - .3), (x, -1.5, z0 - .22), .025, 'tin', seg=5); cube(x - .30, x + .30, -1.62, -1.42, z0 - .25, z0 - .12, 'black', .02, rot=(25, 0, 0)); cube(x - .26, x + .26, -1.60, -1.44, z0 - .13, z0 - .115, 'glow_sign', 0)
    T = lambda t, size, x, z, m, font='Anton.ttf', al='CENTER': small(t, size, (x, F - .02, z), (90, 0, 0), m, font, al)
    full = lambda m: flat([(-w, z0), (w, z0), (w, z1), (-w, z1)], F, m)
    if which == 0:  # where the truck's load comes from
        full('ad_cream'); flat([(-w, z0), (-.3, z0), (1.3, z1), (-w, z1)], F - .004, 'ad_red'); T('HALCYON', 2.3, -2.25, 8.35, 'ad_cream'); T('SLEEP AT LAST', 1.15, -2.75, 6.45, 'ad_cream'); disc(3.1, 7.9, 1.65, F - .006, 'ad_navy')
        disc(3.1, 7.9, 1.30, F - .010, 'ad_sun'); disc(3.65, 8.25, 1.12, F - .014, 'ad_navy'); [T('Z', s, x, z, 'ad_navy') for s, x, z in ((.55, 4.55, 9.55), (.4, 4.95, 9.0), (.3, 4.5, 8.7))]; T('ASK YOUR DOCTOR. THEN ASK ANOTHER ONE.', .36, 2.75, 5.75, 'ad_navy', 'BarlowCondensed-Bold.ttf')
    elif which == 1:  # motor oil
        full('ad_teal'); flat([(min(w, 2.9 + 3.5 * math.cos(a)), z0 + 3.5 * math.sin(a)) for a in np.linspace(0, math.pi, 30)], F - .004, 'ad_sun')
        for i, k in enumerate((.4, 1.0, 1.55)): h = .16 + .05 * i; e = lambda z: math.sqrt(max(0, 3.5 ** 2 - (z - z0) ** 2)); z = z0 + .35 + k; flat([(2.9 - e(z), z), (min(w, 2.9 + e(z)), z), (min(w, 2.9 + e(z + h)), z + h), (2.9 - e(z + h), z + h)], F - .008, 'ad_teal')
        T('IRON MULE', 2.1, -1.95, 8.95, 'ad_cream'); T('MOTOR OIL', 1.35, -2.75, 7.25, 'ad_sun'); T("WON'T QUIT. WON'T STOP.  CAN'T STOP.", .50, -2.6, 5.95, 'ad_cream', 'BarlowCondensed-Bold.ttf')
        # the mule itself: a head in profile
        flat([(2.0, z0), (2.35, 7.0), (2.0, 8.1), (1.55, 9.5), (2.15, 8.9), (2.45, 9.75), (2.8, 8.75), (3.6, 8.2), (4.35, 7.25), (4.3, 6.85), (3.9, 6.72), (3.35, 6.95), (3.25, 6.3), (3.9, z0)], F - .012, 'ad_black'); disc(2.95, 8.15, .10, F - .016, 'ad_cream', 14)
    else:  # a film, naturally
        full('ad_pink'); flat([(-w, 8.15), (w, 8.15), (w, z1), (-w, z1)], F - .004, 'ad_black'); flat([(-w, z0), (w, z0), (w, z0 + 1.5), (-w, z0 + .8)], F - .004, 'ad_sun'); T('TOTAL RECKONING 4', 1.75, 0, 9.25, 'ad_cream'); T('THIS TIME HE PAYS THE TOLL', .74, 1.9, 7.55, 'ad_black', 'BarlowCondensed-Bold.ttf'); T('SOON', 1.15, 3.9, 6.15, 'ad_black')
        k = lambda q: [((x + 3.5) * 1.45 - 3.3, z0 + (z - z0) * 1.45) for x, z in q]  # he aims at whoever drives on the left
        flat(k([(-4.3, z0), (-4.15, 6.5), (-3.75, 6.75), (-3.72, 7.0), (-3.5, 7.15), (-3.28, 7.0), (-3.25, 6.75), (-2.85, 6.5), (-1.7, 6.72), (-1.7, 6.86), (-1.05, 6.86), (-1.05, 6.74), (-1.5, 6.6), (-2.75, 6.25), (-2.7, z0)]), F - .012, 'ad_black')

def tank():
    """Water, on a roof."""
    kind('roof'); [rod((x, y, 0), (x * .85, y * .85, 2.4), .09, 'gunmetal', seg=6) for x in (-1.2, 1.2) for y in (-1.2, 1.2)]; [rod((x, y, .2), (-x * .9, y * .9 if x * y > 0 else y * .9, 2.2), .035, 'gunmetal', seg=5) for x in (-1.2, 1.2) for y in (-1.2, 1.2)]
    cube(-1.45, 1.45, -1.45, 1.45, 2.35, 2.5, 'plank', .02); lathe((0, 0, 2.5), (0, 0, 5.2), [(0, 1.42), (1, 1.36)], 'plank', 36); [lathe((0, 0, z), (0, 0, z + .07), [(0, 1.43), (1, 1.43)], 'gunmetal', 36) for z in (2.8, 3.5, 4.3, 4.95)]; lathe((0, 0, 5.18), (0, 0, 6.2), [(0, 1.55), (.06, 1.52), (1, .05)], 'roofing', 36); rod((1.4, 0, 0), (1.4, 0, 5.2), .05, 'tin', seg=6)
def cooler():
    kind('roof'); cube(-1.2, 1.2, -.8, .8, .2, 1.6, 'tin', .04); [cube(-1.1 + i * .22, -1.02 + i * .22, -.82, -.8, .4, 1.4, 'black', 0) for i in range(10)]; [lathe((x, 0, 1.6), (x, 0, 1.82), [(0, .48), (1, .48)], 'tin', 28) for x in (-.58, .58)]; [rod((x, 0, 1.821), (x, 0, 1.83), .42, 'black', seg=16) for x in (-.58, .58)]
    pipe([(1.2, .3, .9), (1.9, .3, .9), (1.9, .3, .1), (3.4, .3, .1)], .16, 'tin', 2, smooth=False); [cube(x - .1, x + .1, -.8, .8, 0, .2, 'gunmetal', 0) for x in (-.9, .9)]
def mast():
    kind('roof'); h = 11; [rod((math.cos(a) * .55, math.sin(a) * .55, 0), (math.cos(a) * .08, math.sin(a) * .08, h), .045, 'ad_red', seg=5) for a in (0, 2.094, 4.189)]
    for i in range(9): z = i * 1.15; w = .55 - .47 * z / h; q = [(math.cos(a) * w, math.sin(a) * w, z) for a in (0, 2.094, 4.189)]; w2 = .55 - .47 * (z + 1.15) / h; u = [(math.cos(a) * w2, math.sin(a) * w2, z + 1.15) for a in (0, 2.094, 4.189)]; [rod(q[k], u[(k + 1) % 3], .022, 'white', seg=4) for k in range(3)]
    rod((0, 0, h), (0, 0, h + 2.2), .03, 'white', seg=5); lathe((0, 0, h), (0, 0, h + .3), [(0, .12), (.6, .12), (1, .05)], 'glow_beacon', 16); [lathe((.3 * s, 0, 7.5 + s), (.62 * s, -.10, 7.5 + s), [(0, .1), (.5, .5), (1, .58)], 'white', 24) for s in (-1, 1)]
def vents():
    kind('roof'); [(rod((x, y, 0), (x, y, h), .16, 'tin', seg=10), lathe((x, y, h), (x, y, h + .4), [(0, .22), (.4, .30), (1, .05)], 'tin', 16)) for x, y, h in ((-.9, 0, .9), (0, .4, 1.3), (.8, -.2, .8))]; cube(1.5, 3.0, -.7, .7, 0, 2.2, 'roofing', .03); cube(1.48, 1.5, -.35, .35, .05, 1.9, 'gunmetal', 0)

def overpass():
    """Another road, above this one: nobody has to duck, 8.6 metres are free."""
    kind('bridge'); X = 46; lo = 8.6
    cube(-X, X, -4.6, 4.6, lo + 1.3, lo + 1.7, 'concrete', 0); [cube(-X, X, y - .28, y + .28, lo, lo + 1.32, 'concrete', 0) for y in (-3.6, -1.2, 1.2, 3.6)]; [cube(-X, X, y - .42, y + .42, lo - .0, lo + .22, 'concrete', 0) for y in (-3.6, -1.2, 1.2, 3.6)]
    for s in (-1, 1):
        cube(-X, X, s * 4.6 - .18, s * 4.6 + .18, lo + 1.15, lo + 2.6, 'concrete', .03); cube(-X, X, s * 4.72 - .12, s * 4.72 + .12, lo + 1.62, lo + 1.74, 'concrete', 0)
        [rod((x, s * 4.6, lo + 2.6), (x, s * 4.6 - s * .35, lo + 4.4), .035, 'tin', seg=5) for x in np.arange(-21, 21.1, 3)]; [rod((-21, s * (4.6 - .35 * k), lo + 2.6 + 1.8 * k), (21, s * (4.6 - .35 * k), lo + 2.6 + 1.8 * k), .025, 'tin', seg=5) for k in (.33, .66, 1)]
        for x in (-34, -12.4, 12.4, 34): lathe((x, s * 2.4, -14), (x, s * 2.4, lo - .9), [(0, .75), (1, .75)], 'concrete', 30)
    for x in (-34, -12.4, 12.4, 34): cube(x - .8, x + .8, -4.4, 4.4, lo - 1.0, lo, 'concrete', .06)
    for x in (-6, 0, 6): cube(x - .5, x + .5, -4.0, -3.7, lo + .55, lo + .75, 'black', .02); cube(x - .42, x + .42, -3.98, -3.72, lo + .535, lo + .55, 'glow_sign', 0)
    small('TOO LATE', 1.15, (-4.6, -4.79, lo + 2.05), (90, 0, -2), 'ad_pink', 'Anton.ttf'); small('CLEARANCE 28 FT', .42, (4.9, -4.79, lo + 2.1), (90, 0, 0), 'black', 'BarlowCondensed-Bold.ttf')

SCENERY = {'palmA': lambda: palm(), 'palmB': lambda: palm(18.0, -1.3, 4), 'billA': lambda: billboard(0), 'billB': lambda: billboard(1), 'billC': lambda: billboard(2), 'tank': tank, 'cooler': cooler, 'mast': mast, 'vents': vents, 'overpass': overpass}
