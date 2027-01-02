"""The four rooms, on the numbers of maps.py. Each function builds one: what's round the floor, what stands on it, its lamps, and what's new in it when that's on."""
from stage import *

INKS = ['#e0452f', '#2f7df0', '#ffc21a', '#3fa85a', '#ff7a2a', '#8a4fc0', '#f07aa8']


def each(st):
    """Every thing on the map: (number, model, where it stands, turn, half x, half z)."""
    seen = {}
    for i, (does, model, x, z, turn_, hx, hz, _) in enumerate(st.map.things):
        k = seen.get(model, 0); seen[model] = k + 1
        if model != 'Shoebox': yield i, k, model, x, z, standing(X(x), z, st.ground(X(x), z), turn_), hx, hz


def tipped(h): return move(0, 0, h[0] / 2) @ turn(y=90) @ move(0, 0, -h[1] / 2)  # something h[0] wide and h[1] high, lying on its side


# ---------------------------------------------------------------- kitchen

def kitchen(d, new=False):
    st = Stage(maps.kitchen(), ['ExpressLane/Goods']); m = st.m; dice = np.random.default_rng(5); front = 1.25; cream, green, wood = '#e9e0c6', '#3f7f78', '#b98650'
    st.checks(-3.4, 3.4, -3.0, front + .1, .24, '#e4dcc6', '#474c50')
    st.walls(front + .6, 3.4, (0, .92, 'Paint', '#d9cfb8'), (.92, 1.36, 'Paint', '#b8ae98'), (1.36, 2.8, 'Paint', '#5d938c'))
    for i in range(61):
        for j in range(4): m.box(spot(X(-3.36 + i * .112), front + .592, .975 + j * .112), (.107, .012, .107), 'Gloss', shade('#f0ead8' if (i * 7 + j * 3) % 11 else '#c8402f', dice.uniform(.94, 1.04)), .002, 1)
    # Cupboards along the far wall, the stove among them, and the fridge, open.
    def cupboard(a, b):
        st.slab(a, b, front + .05, front + .6, .10, .86, 'Paint', green); st.slab(a, b, front + .09, front + .5, 0, .10, 'Paint', '#2a2c30'); st.slab(a - .01, b + .01, front - .01, front + .6, .86, .90, 'Panel', wood, .006); n = max(1, round((b - a) / .44)); w = (b - a) / n
        for k in range(n):
            x = a + w * (k + .5); st.slab(x - w / 2 + .012, x + w / 2 - .012, front + .028, front + .055, .13, .66, 'Paint', cream, .006); st.slab(x - w / 2 + .055, x + w / 2 - .055, front + .022, front + .032, .175, .615, 'Paint', shade(cream, .94), .004)
            st.slab(x - w / 2 + .012, x + w / 2 - .012, front + .028, front + .055, .69, .84, 'Paint', cream, .006); m.ball(spot(X(x), front + .012, .765), .017, 'Steel', BRASS, 14); m.ball(spot(X(x + w * .36 * (-1) ** k), front + .012, .58), .017, 'Steel', BRASS, 14)
    cupboard(-3.3, -.75); cupboard(-.05, .98); cupboard(1.72, 3.3)
    a, b = -.73, -.07; st.slab(a, b, front + .02, front + .6, .05, .90, 'Gloss', '#f1ede2', .008); st.slab(a + .02, b - .02, front + .07, front + .5, 0, .05, 'Paint', '#222222'); st.slab(a + .02, b - .02, front, front + .03, .22, .70, 'Gloss', '#f1ede2', .008); st.slab(a + .09, b - .09, front - .004, front + .01, .31, .57, 'Gloss', '#1b181c', .004); st.slab(a + .02, b - .02, front, front + .03, .065, .20, 'Gloss', '#f1ede2', .008)
    m.tube([spot(X(a + .06), front - .035, .645), spot(X(b - .06), front - .035, .645)], .0095, 'Steel', STEEL, 12)
    for k in range(4): m.cyl(spot(X(a + .1 + k * .153), front - .008, .79), .024, .03, 'Plastic', INK, rot=(90, 0, 0), seg=20)
    a, b, red, white = 1.02, 1.68, '#c8402f', '#f0f3f0'
    for p in ((a, a + .04, front, front + .6, .02, 1.7), (b - .04, b, front, front + .6, .02, 1.7), (a, b, front, front + .6, .02, .12)): st.slab(*p, 'Gloss', red, .008)
    st.slab(a + .04, b - .04, front + .55, front + .6, .12, 1.7, 'Gloss', white)
    st.slab(a + .04, b - .04, front + .01, front + .55, .12, .135, 'Gloss', white, .002)
    for h in (.38, .66, .95): st.slab(a + .045, b - .045, front + .04, front + .54, h - .012, h, 'Gloss', '#cfe4e2', .002)
    st.slab(a + .06, b - .06, front + .05, front + .5, .14, .33, 'Gloss', '#a9cfca', .012)
    for (name, x, h, k) in (('08', 1.13, .38, .75), ('04', 1.25, .38, .75), ('07', 1.36, .38, .8), ('10', 1.50, .38, .9), ('10', 1.59, .38, .9), ('09', 1.18, .66, .8), ('29', 1.34, .66, .8), ('18', 1.45, .66, .9), ('05', 1.57, .66, .7)): st.put(name, standing(X(x), front + .17, h, dice.uniform(-15, 15)) @ scale(k))
    door = Model('Door'); door.box((-.33, -.03, .87), (.66, .06, 1.64), 'Gloss', red, .02, 3); door.box((-.33, .006, .87), (.58, .02, 1.54), 'Gloss', white, .006)
    for h in (.30, .62): door.box((-.33, .05, h), (.54, .08, .012), 'Gloss', '#cfe4e2'); door.box((-.33, .088, h + .045), (.54, .006, .07), 'Gloss', '#cfe4e2')
    for k, h, c in ((-.18, .30, '#b3241f'), (-.27, .30, '#e8b820'), (-.42, .30, '#3f7a3a'), (-.20, .62, '#d8702a'), (-.44, .62, '#efe9da')): door.lathe([(.032, 0), (.034, .01), (.034, .10), (.014, .13), (.014, .16), (0, .16)], 'Gloss', c, (k, .05, h + .006), 18)
    # its hinge is on the right as we look at it; from in there the inside faces the floor
    st.own(door, Matrix.Translation(spot(X(b), front - .005)) @ turn(z=68) @ scale(-1, 1, 1))
    # Somebody's table on the left, a chair on the right, the dog's bowl.
    for x, z in ((-2.55, -.2), (-2.55, -1.7)): st.slab(x - .035, x + .035, z - .035, z + .035, 0, .72, 'Panel', '#8a5a34', .006)
    for x, z, h in ((2.25, -.35, .45), (2.62, -.35, .9), (2.25, -.75, .45), (2.62, -.75, .9)): m.cyl(spot(X(x), z, h / 2), .018, h, 'Steel', STEEL, seg=16)
    m.box(spot(X(2.43), -.55, .47), (.44, .46, .05), 'Leather', '#c8402f', .02, 3); m.lathe([(.13, 0), (.115, .055), (.10, .055), (.09, .012), (0, .012)], 'Gloss', '#3f8fc8', spot(X(-2.05), .95), 30); m.lathe([(.088, 0), (.07, .035), (0, .05)], 'Paint', '#7a4a28', spot(X(-2.05), .95, .01), 26, wave=lambda a, t: 1 + .05 * math.sin(a * 9))
    # On the floor.
    for i, k, model, x, z, w, hx, hz in each(st):
        gone = d['broken'] >> i & 1
        if model in ('Soup', 'Beans'): st.put('24' if model == 'Soup' else '25', w @ turn(z=dice.uniform(-30, 30)) @ scale(.65))
        elif model == 'Tuna': st.put('26', w @ scale(.66))
        elif model == 'Cereal': st.put('16', w @ tipped((.215, .32)))
        elif model == 'Pancakes': st.put('19', w @ tipped((.18, .27)))
        elif model == 'Detergent': st.put('14', w @ turn(z=180) @ scale(1.24, 1.4, .92))
        elif model == 'Bread': st.put('32', w @ scale(.88, .80, .72))
        elif model == 'Milk': st.put('08', w @ turn(z=0 if x < 0 else 180) @ tipped((.13 * .88, .31 * .88)) @ scale(.88))
        elif model == 'Eggs' and not gone: st.put('11', w @ scale(1, .88, .72))
        elif model == 'Eggs':  # what's left of them
            for q in range(4):
                p = w @ Vector((dice.uniform(-.09, .09), dice.uniform(-.05, .05), 0)); r = dice.uniform(.028, .036); m.lathe([(r * 1.25, 0), (r, .003), (0, .0045)], 'Gloss', '#f4f1e6', p, 24, wave=lambda a, t, s=q: 1 + .14 * math.sin(a * 3 + s) + .07 * math.sin(a * 5)); m.ball(p + Vector((.004, .003, .005)), (.0125, .0125, .009), 'Gloss', '#f2a21a', 14)
                e = w @ Vector((dice.uniform(-.13, .13), dice.uniform(-.06, .06), .004)); m.lathe([(.004, 0), (.014, .005), (.018, .016)], 'Paint', '#ead9bd', e, 14, (dice.uniform(-50, 50), dice.uniform(-50, 50), 0), caps=False, wave=lambda a, t: 1 + .10 * math.sin(a * 6) * t)
    # What the fighting is about: cookies, cereal, cheese.
    (ax, az), (bx, bz), (cx, cz) = st.map.spots
    for x, z in ((-.11, .10), (.13, .13), (.17, -.06), (-.17, -.08), (.03, -.17), (-.01, .20)):
        p = spot(X(ax + x), az + z, .006); m.cyl(p, .046, .012, 'Paint', '#c98a45', seg=26, bevel=.004)
        for _ in range(7): a, r = dice.uniform(0, 6.28), dice.uniform(0, .034); m.ball(p + Vector((r * math.cos(a), r * math.sin(a), .006)), (.0065, .0065, .004), 'Paint', '#3a2013', 8)
    for _ in range(330):
        a, r = dice.uniform(0, 6.28), abs(dice.normal(0, .17)); x, z = bx + r * math.cos(a) * 1.25, bz + r * math.sin(a)
        m.ring(spot(X(x), z, .006 + (.010 if r < .10 and dice.uniform() < .5 else 0)), .0105, .0052, 'Paint', INKS[dice.integers(7)], 14, 7, rot=(dice.uniform(-14, 14), dice.uniform(-14, 14), 0))
    for x, z, t in ((-.12, .11, 12), (.12, .14, -24), (.15, -.08, 40), (-.13, -.12, -10), (.01, -.19, 25)):
        p = standing(X(cx + x), cz + z, 0, t); m.box(p @ Vector((0, 0, .005)), (.115, .105, .009), 'Paint', '#f6b92c', .002, rot=(0, 0, -t))
        for q in range(4): m.cyl(p @ Vector((dice.uniform(-.04, .04), dice.uniform(-.038, .038), .0097)), dice.uniform(.006, .012), .0008, 'Paint', '#c98412', seg=16)
    for s in (-1, 1): m.lathe([(.12, 0), (.115, .0022), (0, .003)], 'Gloss', '#fbfaf5', spot(X(s * .40), -1.63), 40, size=(1.25, .8, 1), wave=lambda a, t: 1 + .10 * math.sin(a * 3 + 1) + .05 * math.sin(a * 7))  # the milk that ran out
    # The fridge throws its light over the floor; a warm lamp over the stove.
    st.lamp('AREA', spot(X(1.35), front + .10, .95), 26, .55, (.80, .92, 1), spot(X(.35), -.9)); st.lamp('POINT', spot(X(1.35), front + .2, 1.25), 7, .05, (.86, .95, 1)); st.lamp('SPOT', spot(X(-.4), front - .10, 1.75), 70, .10, (1, .66, .34), spot(X(-.62), -.35), 105, .9); st.lamp('AREA', spot(X(-1.9), -2.6, 2.7), 24, 1.6, (.50, .62, 1), spot(X(0), -.4)); st.lamp('AREA', spot(X(.4), -2.4, 2.9), 13, 1.4, (1, .90, .78), spot(X(.1), -.5))
    if new: slippers(st)
    return st, (.03, .034, .05)


def leg(st, x, z, yaw, lift=0.0, pitch=0.0):
    """Dad's, from the knee down: striped pyjamas and a slipper."""
    m = Model('Leg'); blue, plaid, sole = '#41689a', '#8a4a2a', '#d9c39a'; keep = m.place = move(0, 0, lift) @ turn(x=pitch)
    m.blob([((0, .10, .045), (0, -.13, .040), .056, .062), ((0, -.02, .062), (0, -.12, .052), .050, .050)], 'Cloth', plaid, .007, 6, 2600); m.slab([(.062 * math.cos(a) * (1.06 if math.sin(a) < 0 else .92), -.015 + .180 * math.sin(a)) for a in (i * math.tau / 32 for i in range(32))], .024, 'Rubber', sole, bevel=.005)
    m.lathe([(.066, 0), (.074, .012), (.066, .026)], 'Cloth', '#efe6d2', (0, .062, .092), 28, (-8, 0, 0), size=(1, 1.15, 1)); m.tube([(0, .070, .08), (0, .074, .24)], .040, 'Skin', '#dba383', 16); m.place = move(0, 0, lift)
    top = Vector((0, .30 * math.sin(math.radians(-pitch)) * -.4, 0)); rings = [(.088, .17), (.092, .19), (.090, .40), (.100, .75), (.112, 1.25)]
    m.lathe([(r, h) for r, h in rings], 'Cloth', blue, (0, .074, 0), 40, wave=lambda a, t: 1 + .035 * math.sin(a * 5 + t * 4), smooth=80)
    for k in range(14): a = k * math.tau / 14; m.tube([(math.cos(a) * r * 1.012, .074 + math.sin(a) * r * 1.012, h) for r, h in rings], .0035, 'Cloth', '#dfe6ee', 5)
    st.own(m, standing(X(x), z, 0, yaw))


def slippers(st):
    leg(st, .70, .02, -122); leg(st, .03, -.56, -128, .16, 17)
    m = Model('Mark'); o = [(.085 * math.cos(a) * (1.06 if math.sin(a) < 0 else .92), -.015 + .205 * math.sin(a)) for a in (i * math.tau / 40 for i in range(40))]; w = standing(X(-.02), -.60, .007, -128)
    m.tube([w @ Vector((x, y, 0)) for x, y in o + o[:1]], .006, 'Paint', '#ff3a22', 6); st.own(m, mat=paint('Danger', '#ff3018', .5, 5))
    f = Model('Fill'); f.slab([(x * .93, y * .95) for x, y in o], .0008, 'Paint', '#ff3a22'); st.own(f, w, paint('DangerFill', '#ff3018', .5, .5, Alpha=.35))
    for side, k, x, z, yaw in ((0, 0, -.13, -.74, 200), (0, 1, -.21, -.60, 235), (1, 0, .10, -.80, 165), (1, 1, .17, -.68, 130), (0, 0, -.07, -.86, 190)): st.soldier(side, 0, k, X(x), z, yaw, 'Run')


# ---------------------------------------------------------------- bathroom

def bathroom(d, new=True):
    st = Stage(maps.bathroom(), []); m = st.m; dice = np.random.default_rng(8); st.checks(-2.5, 2.6, -3.0, 1.95, .19, '#eee8da', '#3a8079', .007, '#b9b4a6', 'Gloss')
    # The tub, the toilet and the sink are the lobby's.
    mid = spot((hall.TX0 + .10 + hall.TX1) / 2, hall.TZ0 + .37); t = Model('Tub'); hall.Tub(t, None); m.merge(t, Matrix.Translation(spot(X(.25), 1.50)) @ turn(z=180) @ Matrix.Translation(-mid) if False else Matrix.Translation(spot(X(.25), 1.50)) @ scale(1.25, 1, 1) @ turn(z=180) @ Matrix.Translation(-mid))
    for f, x, z in ((hall.Toilet, 1.95, 1.92), (hall.Sink, -1.65, 1.92)):
        t = Model('t'); f(t, *(() if f is hall.Toilet else (None,))); m.merge(t, standing(X(x), z) @ standing(hall.TX1, -5.24 if f is hall.Toilet else hall.GLOBE[2], 0, 270).inverted())
    st.walls(1.95, 2.5, (0, .96, 'Paint', '#b9b4a6'), (.96, 1.0, 'Gloss', '#3a8079'), (1.0, 2.8, 'Paint', '#8fc0ba'))
    for i in range(27):
        for j in range(5): m.box(spot(X(-2.47 + i * .19), 1.945, .09 + j * .19), (.183, .02, .183), 'Gloss', shade('#e9e4d6', dice.uniform(.95, 1.04)), .002, 1); [m.box(spot(X(e * 2.495), 1.85 - i * .19, .09 + j * .19), (.02, .183, .183), 'Gloss', shade('#e9e4d6', dice.uniform(.95, 1.04)), .002, 1) for e in (-1, 1)]
    # What stays dry: a towel, the mat, a washcloth, and the ways between them.
    def rug(x0, x1, z0, z1, h, col, stripe=None, fringe=False):
        x, z, w, l = (x0 + x1) / 2, (z0 + z1) / 2, x1 - x0, z1 - z0
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=(w, l, h), verts=bm.verts); bmesh.ops.bevel(bm, geom=[e for e in bm.edges if abs((e.verts[0].co - e.verts[1].co).z) > .001], offset=.02, segments=4, affect='EDGES'); bmesh.ops.bevel(bm, geom=[e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > 1], offset=h * .42, segments=3, affect='EDGES'); m.add(bm, 'Cloth', col, Matrix.Translation(spot(X(x), z, h / 2)), smooth=60)
        for e in stripe or (): m.box(spot(X(x + e * w), z, h + .0004), (.030, l - .012, .0016), 'Cloth', '#e8762a' if col == '#f2eee4' else '#f7f2e6')
        if fringe:
            for s in (-1, 1):
                for k in range(int(l / .012)): m.box(spot(X(x + s * (w / 2 + .010)), z0 + .008 + k * .012, h * .5), (.024, .006, .006), 'Cloth', col, .002, 1, rot=(0, 0, dice.uniform(-12, 12)))
    L = st.map.land; rug(L[2][0], L[2][2], L[2][1], L[2][3], .022, '#f2eee4', (-.40, -.34, .34, .40), True); rug(L[3][0], L[3][2], L[3][1], L[3][3], .026, '#e8b02a'); rug(-.33, .33, -.76, -.34, .029, '#f7f2e6'); rug(L[4][0], L[4][2], L[4][1], L[4][3], .018, '#ef8fa8', (-.42, .42))
    for s in (-1, 1):
        for k in range(3): x = s * (.36 + .097 + k * .194); c = ('#ffd23c', '#8fd12f', '#ff8fb0')[k]; m.box(spot(X(x), .42, .017), (.182, .150, .030), 'Cloth', c, .008, 3); m.box(spot(X(x), .42, .006), (.184, .152, .012), 'Cloth', shade('#3fa85a' if k != 1 else '#d8702a', .9), .003)
        for k in range(3): x = s * (.42 + .087 + k * .174); m.box(spot(X(x), -.55, .012), (.166, .166, .022), 'Rubber', INKS[(k * 2 + (s > 0)) % 6], .006); m.text('LPS'[k] if s < 0 else 'ASH'[k], spot(X(x), -.55, .0235), .15, 'Paint', '#fbf6e8', .0012, (0, 0, 180), fine=2)
        for q in range(5):  # toothbrushes
            for k in range(3):
                z = -1.54 + (q - 2) * .031; x0 = .345 + k * .195; c = INKS[(q + k * 2 + (s > 0)) % 6]; m.box(spot(X(s * (x0 + .075)), z, .012), (.150, .012, .008), 'Gloss', c, .003); m.box(spot(X(s * (x0 + .166)), z, .012), (.040, .016, .007), 'Gloss', c, .003); m.box(spot(X(s * (x0 + .166)), z, .021), (.032, .013, .012), 'Cloth', '#f7f4ea' if q % 2 else '#9fd0f0', .001)
    for z0, z1 in ((-.26, .15), (-1.28, -.84)):  # combs
        m.box(spot(X(-.052), (z0 + z1) / 2, .013), (.034, z1 - z0, .012), 'Gloss', '#e0452f' if z0 > -1 else '#2f7df0', .004)
        for k in range(int((z1 - z0) / .011)): m.box(spot(X(.018), z0 + .010 + k * .011, .013), (.110, .0058, .007), 'Gloss', '#e0452f' if z0 > -1 else '#2f7df0', .0015, 1)
    st.ground = lambda x, z: next((h for (a, b, c, e), h in zip([L[2], L[3], L[4], *L[5:]], (.022, .029, .018, .032, .024, .020, .018, .018)) if a <= x - maps.MID <= c and b <= z <= e and not (h in (.032, .024, .020) and abs(x - maps.MID) > .93)), 0.0)
    if new: flood(st)
    for i, k, model, x, z, w, hx, hz in each(st):
        gone = d['broken'] >> i & 1; w = Matrix.Translation((0, 0, st.ground(X(x), z) - w.translation.z)) @ w
        if model == 'Rolls':
            for e in ((-1, 1) if not gone else ()):
                p = w @ Vector((0, e * .051, 0)); m.lathe([(.021, .001), (.050, 0), (.052, .004), (.052, .096), (.050, .100), (.021, .099)], 'Cloth', '#f7f4ec', p, 32); m.lathe([(.0215, .002), (.0215, .0995)], 'Paint', '#b08a5a', p, 24, caps=False); m.lathe([(0, .02), (.021, .02)], 'Paint', '#3a2c20', p, 20, caps=False)
            if gone: m.box(w @ Vector((0, 0, .003)), (.10, .26, .004), 'Cloth', '#f7f4ec', .001, rot=(0, 0, 20)); m.box(w @ Vector((.02, .06, .008)), (.10, .12, .004), 'Cloth', '#efeadf', .001, rot=(6, 0, -30))
        elif model == 'Soap': m.box(w @ Vector((0, 0, .015)), (.092, .056, .030), 'Gloss', ('#f3b8c4', '#bfe0c8', '#f2e2a6', '#c9c4ec')[k // 2], .012, 4, rot=(0, 0, -st.map.things[i][4])); m.text('SOAP', w @ Vector((0, 0, .0302)), .026, 'Paint', '#fffdf6', .0006, (0, 0, 180 - st.map.things[i][4]), fine=1)
        elif model == 'Shampoo': c = ('#7a45c0', '#2f9e6a')[k % 2]; m.lathe([(.030, 0), (.034, .006), (.034, .135), (.014, .158)], 'Gloss', c, w.translation, 28); m.cyl(w @ Vector((0, 0, .172)), .017, .030, 'Plastic', '#f7f4ea', seg=22, bevel=.003); m.cyl(w @ Vector((0, 0, .075)), .0345, .07, 'Paint', '#f7f4ea', seg=28); m.text('SUDS', w @ Vector((0, .0350, .078)), .024, 'Paint', c, .0008, (90, 0, 180), fine=1)
        elif model == 'Toothpaste':
            loop = lambda t: [w @ Vector((-.090 + .165 * t, math.cos(a) * (.030 - .006 * t), .016 + math.sin(a) * (.003 + .013 * t))) for a in (q * math.tau / 20 for q in range(20))]; props.loft(m, [loop(q / 6) for q in range(7)], 'Gloss', '#f4f6f8', caps=(True, True)); m.cyl(w @ Vector((.088, 0, .016)), .011, .026, 'Plastic', '#e0452f', rot=(0, 90, -st.map.things[i][4]), seg=14)
            for s, c in ((-.3, '#e0452f'), (.35, '#2f7df0')): props.loft(m, [[w @ Vector((-.090 + .165 * t, math.cos(a) * (.0304 - .006 * t), .0164 + math.sin(a) * (.0032 + .013 * t))) for a in (q * math.tau / 20 for q in range(20))] for t in (.5 + s, .62 + s)], 'Gloss', c)
        elif model == 'Duck': duck(m, w @ turn(z=-90 if x < 0 else 90), 1)
    st.lamp('AREA', spot(X(-1.65), 1.55, 1.75), 34, .5, (1, .84, .60), spot(X(-.2), -.5)); st.lamp('AREA', spot(X(2.2), -1.9, 2.5), 38, 1.0, (.50, .68, 1), spot(X(.2), -.4)); st.lamp('AREA', spot(X(-.2), -2.7, 2.6), 15, 1.2, (1, .93, .85), spot(X(0), -.5)); st.lamp('POINT', spot(X(.3), .9, 1.6), 6, .2, (.9, .97, 1))
    for o in bpy.data.objects:
        if o.type == 'LIGHT': o.visible_glossy = False
    return st, (.12, .15, .17)


def duck(m, w, s=1.0):
    y = '#ffc91f'; q = lambda *p: w @ (Vector(p) * s)
    m.add_mesh(kit.melt([(tuple(Vector(p) * s), tuple(Vector(r) * s)) for p, r in (((0, .006, .040), (.056, .072, .042)), ((0, .066, .058), (.026, .034, .022)), ((0, -.030, .100), (.036, .038, .036)))], .005 * s, 6, 2600), 'Gloss', y, w, smooth=80)
    m.add_mesh(kit.melt([(tuple(Vector(p) * s), tuple(Vector(r) * s)) for p, r in (((0, -.070, .094), (.020, .022, .007)), ((0, -.064, .088), (.016, .016, .006)))], .0035 * s, 3, 600), 'Gloss', '#ff7a1a', w, smooth=80)
    for e in (-1, 1): m.ball(q(e * .021, -.056, .112), .0065 * s, 'Gloss', '#17130f', 12); m.ball(q(e * .052, .010, .046), (.012 * s, .034 * s, .022 * s), 'Gloss', shade(y, .94), 16)


def flood(st):
    """The tub runs over: the middle of the floor is under water."""
    wat = water(tint=(.70, .92, .95), size=7, bump=.16); m = Model('Water'); z = [(-3.0 + .06 * i) for i in range(74)]; wave = lambda q, s: .90 + .022 * math.sin(q * 7 + s) + .013 * math.sin(q * 17 + 2 * s)
    left, right = [(X(-wave(q, 1)), q) for q in z if q < 1.13], [(X(wave(q, 4)), q) for q in z if q < 1.13]; bm = bmesh.new(); rows = [[bm.verts.new(spot(*a, .0095)), bm.verts.new(spot(*b, .0095))] for a, b in zip(left, right)]; [bm.faces.new((p[0], p[1], q[1], q[0])) for p, q in zip(rows, rows[1:])]; bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, 'Glass', '#ffffff'); st.own(m, mat=wat)
    # Over the edge it comes.
    fall = Model('Fall'); rows = []; bm = bmesh.new()
    for h, off in ((.528, .10), (.532, .02), (.520, -.012), (.40, -.030), (.20, -.040), (.06, -.052), (.010, -.10)): rows.append([bm.verts.new(spot(X(-.42 + 1.05 * k / 60), 1.13 + off - .010 * math.sin(k * .9 + h * 4) - .007 * math.sin(k * 2.1), h)) for k in range(61)])
    for a, b in zip(rows, rows[1:]):
        for k in range(60): bm.faces.new((a[k], a[k + 1], b[k + 1], b[k]))
    fall.add(bm, 'Glass', '#ffffff', smooth=80); st.own(fall, mat=water('Fall', (.80, .93, .97), 26, .8)); foam = Model('Foam'); dice = np.random.default_rng(3)
    for _ in range(420): r = dice.uniform(.004, .016); foam.ball(spot(X(dice.uniform(-.46, .68)), 1.045 + dice.normal(0, .035), .008 + r * .3), r, 'Gloss', '#ffffff', 8)
    for x, z in ((-.62, .78), (.50, .74), (-.74, .20), (.70, -.20), (-.58, -.95), (.74, -.78), (.40, .16), (-.50, -1.28)):  # suds, drifting
        for _ in range(110): r = dice.uniform(.003, .011); foam.ball(spot(X(x + dice.normal(0, .034)), z + dice.normal(0, .020), .009), (r, r, r * .7), 'Gloss', '#ffffff', 8)
    for k, (side, squad, x, z, yaw) in enumerate(((0, 0, -.52, .22, 60), (1, 0, .46, .04, 200), (0, 2, .56, -.86, 320), (1, 1, -.44, -.90, 130), (1, 0, -.70, -.32, 20))):  # those it caught
        st.put(mould(squad, k, 'Stand', 0), standing(X(x), z, .012, yaw) @ turn(x=-74, y=12) @ scale(TALL), st.sides[side]); q = Model('r'); q.ring(spot(X(x), z, .0095), .062, .0016, 'Gloss', '#ffffff', 40, 5); st.own(q, mat=paint('Ripple', '#eafaff', .1, .1, Alpha=.45))
    st.own(foam, mat=paint('Suds', '#f4fbff', .15, .05, Alpha=.8))
    duck(st.m, standing(X(-.66), -.08, .002, 130), 1.25); duck(st.m, standing(X(.62), -1.05, .002, -50), 1.25)
    for x, z in ((-.66, -.08), (.62, -1.05)):
        for r in (.12, .16): q = Model('r'); q.ring(spot(X(x), z, .0095), r, .0018, 'Gloss', '#ffffff', 40, 5); st.own(q, mat=paint('Ripple', '#eafaff', .1, .1, Alpha=.45))


# ---------------------------------------------------------------- bedroom

def play_mat():
    """A town to drive through, as every child's bedroom had one."""
    from PIL import Image, ImageDraw
    W, H = 2048, 1536; im = Image.new('RGB', (W, H), (96, 158, 78)); d = ImageDraw.Draw(im); r = np.random.default_rng(4); road, line = (92, 96, 104), (240, 232, 200)
    for _ in range(900): x, y = r.integers(0, W), r.integers(0, H); d.ellipse([x, y, x + 9, y + 5], (84, 144, 68))
    d.polygon([(1440, 90), (1700, 60), (1880, 170), (1840, 330), (1600, 380), (1450, 260)], (92, 168, 214)); d.polygon([(150, 1180), (330, 1130), (430, 1260), (350, 1400), (180, 1390)], (92, 168, 214))
    ways = [[(0, 420), (W, 420)], [(0, 1080), (W, 1080)], [(330, 0), (330, H)], [(1720, 420), (1720, H)], [(1024, 0), (1024, 420)], [(1024, 1080), (1024, H)]]
    for w in ways: d.line(w, road, 104)
    for (a, b), (c, e) in ways:
        n = int(max(c - a, e - b) / 60)
        for k in range(n): x, y = a + (c - a) * k / n, b + (e - b) * k / n; d.line([x, y, x + (30 if c > a else 0), y + (30 if e > b else 0)], line, 7)
    for x, y in ((330, 420), (1720, 420), (330, 1080), (1720, 1080), (1024, 420), (1024, 1080)): d.ellipse([x - 84, y - 84, x + 84, y + 84], road); d.ellipse([x - 26, y - 26, x + 26, y + 26], (214, 92, 70), line, 5)
    for x, y, c, roof in ((60, 120, (228, 196, 130), (190, 70, 54)), (560, 90, (214, 220, 226), (70, 110, 170)), (1180, 110, (232, 160, 120), (120, 70, 50)), (1840, 620, (236, 222, 170), (170, 60, 90)), (60, 640, (210, 226, 236), (60, 130, 120)), (560, 1210, (240, 206, 140), (200, 90, 40)), (1240, 1230, (226, 180, 190), (110, 80, 150)), (1830, 1200, (220, 224, 214), (60, 100, 150))):
        d.rectangle([x, y, x + 160, y + 170], c); d.polygon([(x - 18, y + 50), (x + 80, y - 40), (x + 178, y + 50)], roof); d.rectangle([x + 60, y + 105, x + 98, y + 170], (110, 70, 50)); d.rectangle([x + 18, y + 70, x + 48, y + 100], (150, 200, 226)); d.rectangle([x + 112, y + 70, x + 142, y + 100], (150, 200, 226))
    for _ in range(46):
        x, y = r.integers(30, W - 60), r.integers(30, H - 60)
        if tuple(im.getpixel((int(x), int(y)))) in ((96, 158, 78), (84, 144, 68)): d.ellipse([x - 24, y - 24, x + 24, y + 24], (52, 118, 58)); d.ellipse([x - 14, y - 18, x + 8, y + 4], (74, 142, 72))
    p = os.path.join(WORK, 'playmat.png'); im.save(p); m = bpy.data.materials.new('PlayMat'); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; t = n.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(p); b = next(x for x in n if x.type == 'BSDF_PRINCIPLED'); l.new(t.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .95
    no, bu = n.new('ShaderNodeTexNoise'), n.new('ShaderNodeBump'); no.inputs['Scale'].default_value = 420; bu.inputs['Strength'].default_value = .35; bu.inputs['Distance'].default_value = .003; l.new(no.outputs[0], bu.inputs['Height']); l.new(bu.outputs[0], b.inputs['Normal']); return m


HX, HZ, R = .55, .52, .30  # the railway's loop: half, half, how round its corners are


def rail(s):
    """A place on the loop, s from 0 to 1, clockwise from the far end's middle: x, z, and which way the train looks."""
    a, b, q = HX - R, HZ - R, R * math.pi / 2; legs = [a, q, 2 * b, q, 2 * a, q, 2 * b, q, a]; far = (s % 1) * sum(legs); C = -.55
    for k, l in enumerate(legs):
        if far <= l or k == 8: break
        far -= l
    t = far / l
    if k == 0: return far, C + HZ, 90
    if k == 2: return HX, C + b - far, 180
    if k == 4: return a - far, C - HZ, 270
    if k == 6: return -HX, C - b + far, 0
    if k == 8: return -a + far, C + HZ, 90
    (cx, cz, yaw) = {1: (a, C + b, 90), 3: (a, C - b, 180), 5: (-a, C - b, 270), 7: (-a, C + b, 0)}[k]; yaw += 90 * t; r = math.radians(yaw - 90); return cx + R * math.sin(r), cz + R * math.cos(r), yaw


def bedroom(d, new=False):
    st = Stage(maps.bedroom(), ['ExpressLane/Goods', 'Den/Furniture', 'TheFloorIsLava/Engine', 'TheFloorIsLava/Wagon']); m = st.m; dice = np.random.default_rng(6)
    for i in range(46): x = -3.4 + i * .15; m.box(spot(X(x), -.6, -.012), (.148, 5.2, .022), 'Panel', shade('#a8713f', dice.uniform(.88, 1.10)), .002, 1)
    g = Model('Mat'); q = [spot(X(x), z, .004) for x, z in ((-1.62, -1.90), (1.62, -1.90), (1.62, .80), (-1.62, .80))]; g.quad([tuple(p) for p in q][::-1], 'Paint', (1, 1, 1), uv=(1, 1, 0, 0)); bm_mat = play_mat(); st.own(g, mat=bm_mat); st.slab(-1.64, 1.64, -1.92, .82, -.001, .0035, 'Cloth', '#2c5f8a', .001)
    # Wallpaper with stars on it, the window the moon comes through, the bed, the chest, the bear.
    st.walls(2.45, 3.4, (0, .12, 'Gloss', '#efe6d2'), (.12, 2.8, 'Paint', '#3f5f8c')); stars = Model('Stars')
    for i in range(40):
        for j in range(12): r = dice.uniform(.014, .024); stars.slab([(math.cos(a) * r * (1 if q % 2 else .45), math.sin(a) * r * (1 if q % 2 else .45)) for q, a in ((q, q * math.pi / 5) for q in range(10))], .001, 'Paint', '#f2d98a', Matrix.Translation(spot(X(-3.3 + i * .17 + (j % 2) * .085), 2.448, .28 + j * .17)) @ turn(x=90))
    st.own(stars); w = Model('Window'); w.box(spot(X(-1.0), 2.44, 1.42), (.94, .01, .94), 'Paint', '#10192e', 0)
    for a in ((0, .46, 1.02, .06), (0, -.46, 1.02, .06), (0, 0, 1.0, .03)): w.box(spot(X(-1.0), 2.42, 1.42 + a[1]), (a[2], .05, a[3]), 'Gloss', '#f4efe2', .006)
    for a in (-.46, 0, .46): w.box(spot(X(-1.0 + a), 2.42, 1.42), (.06 if a else .03, .05, .98), 'Gloss', '#f4efe2', .006)
    [setattr(o, 'visible_shadow', False) for o in st.own(w)]; w = Model('Moon'); w.cyl(spot(X(-.80), 2.43, 1.63), .085, .004, 'Paint', '#fff6da', rot=(90, 0, 0), seg=40); st.own(w, mat=paint('Moon', '#fff3cf', .5, 6))
    kids = lambda n, x, z, a: st.put(n, standing(X(x), z, 0, a)); kids('RaceCarBed', .05, 1.86, 90); kids('ToyChest', 1.78, 1.42, 180); kids('GiantTeddy', -1.70, 1.42, 160); kids('Nightstand', -2.55, 1.6, 180); kids('BeanBagChair', 2.55, .15, 235)
    # The railway: wood, with a groove for each wheel.
    N = 96; P = [rail(i / N) for i in range(N)]
    def strip(o0, o1, h0, h1, col, mat='Wood'):
        bm = bmesh.new(); rows = []
        for x, z, yaw in P:
            r = math.radians(yaw + 90); rows.append([bm.verts.new(spot(X(x + math.sin(r) * o), z + math.cos(r) * o, h)) for o, h in ((o0, h0), (o1, h0), (o1, h1), (o0, h1))])
        for a, b in zip(rows, rows[1:] + rows[:1]):
            for k in range(4): bm.faces.new((a[k], a[(k + 1) % 4], b[(k + 1) % 4], b[k]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, mat, col, smooth=35)
    strip(-.068, .068, .004, .012, '#c08a52'); strip(-.068, -.050, .012, .018, '#d9a86c'); strip(-.034, .034, .012, .018, '#d9a86c'); strip(.050, .068, .012, .018, '#d9a86c')
    for i in range(0, N, 8): x, z, yaw = P[i]; m.box(spot(X(x), z, .0182), (.136, .003, .0012), 'Paint', '#7a4a28', rot=(0, 0, -yaw))
    near = lambda x, z: min(math.hypot(x - maps.MID - a, z - b) for a, b, _ in P); st.ground = lambda x, z: .018 if near(x, z) < .066 else .004
    # The train, with somebody on it.
    s0 = .262 if new else .955; cars = [('Engine', s0), ('Wagon', s0 - .082), ('Wagon', s0 - .164)]
    for n, s in cars:
        x, z, yaw = rail(s); w = standing(X(x), z, .014, yaw); st.put(n, w @ scale(.205))
        if n == 'Wagon':
            for j, (dx, dz, squad, k, act) in enumerate(((-.022, -.050, 0, 0, 'Stand'), (.024, .004, 1, 0, 'Stand'), (-.022, .056, 0, 2, 'Shoot'))): p = w @ Vector((-dx, -dz, 0)); o = st.soldier(1, squad, k, -p.x, -p.y, yaw + (0, -70, 62)[j], act, 0, h=.014 + .50 * .205 - .010)
    if new:  # get off the rails!
        for k, (side, x, z, yaw) in enumerate(((0, .50, -.86, 215), (0, .42, -.76, 250), (0, .55, -.98, 190), (0, .38, -.93, 230))): st.soldier(side, 0, k, X(x), z, yaw, 'Run')
    # On the mat.
    for i, k, model, x, z, w, hx, hz in each(st):
        gone = d['broken'] >> i & 1; ang = st.map.things[i][4]
        if model == 'Tunnel':
            arch = lambda r, r2: [(r * math.cos(a), r2 * math.sin(a)) for a in (q * math.pi / 14 for q in range(15))]; out, inn = [(.100, 0)] + arch(.100, .175) + [(-.100, 0)], arch(.074, .148); bm = bmesh.new(); rows = [[bm.verts.new(w @ Vector((e * .145, a, b))) for a, b in arch(.100, .178) + arch(.076, .150)[::-1]] for e in (-1, 1)]; n = len(rows[0])
            for q in range(n): bm.faces.new((rows[0][q], rows[0][(q + 1) % n], rows[1][(q + 1) % n], rows[1][q]))
            for r in rows:
                for q in range(14): bm.faces.new((r[q], r[q + 1], r[n - 2 - q], r[n - 1 - q]))
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, 'Wood', '#4fa850', smooth=40)
            for q in range(9): a = dice.uniform(.5, 2.6); m.ball(w @ Vector((dice.uniform(-.11, .11), .100 * math.cos(a), .178 * math.sin(a))), (.012, .012, .006), 'Paint', INKS[dice.integers(7)], 10)
            for e in (-1, 1):
                for q in range(9): a = math.pi * (q + .5) / 9; m.box(w @ Vector((e * .147, .088 * math.cos(a), .164 * math.sin(a))), (.012, .030, .026), 'Paint', '#c9b8a0' if q % 2 else '#a89880', .003, rot=(math.degrees(a) - 90, 0, 0))
        elif model == 'Blocks' and not gone: st.put('Blocks%d' % ((1, 6, 4, 0)[k]), w @ move(z=.004))
        elif model == 'Blocks':
            for q in range(6): st.put('Block', w @ at((dice.uniform(-.09, .09), dice.uniform(-.12, .12), .028), (90 * dice.integers(4), 90 * dice.integers(4), dice.uniform(0, 360))))
        elif model == 'Crayons':
            m.box(w @ Vector((0, 0, .019)), (.20, .062, .030), 'Paint', '#f2b01e', .002, rot=(0, 0, -ang)); m.box(w @ Vector((0, 0, .0345)), (.13, .064, .001), 'Paint', '#2f8f4a', rot=(0, 0, -ang)); m.text('CRAYONS', w @ Vector((0, 0, .0352)), .024, 'Paint', '#fff8e0', .0005, (0, 0, 180 - ang), fine=1)
            for q in range(5): a = dice.uniform(0, 360); p = w @ Vector((-.12 - dice.uniform(0, .05), dice.uniform(-.06, .06), .0085)); m.cyl(p, .0048, .062, 'Paint', INKS[(q + k) % 7], rot=(0, 90, a), seg=12); m.cyl(p + turn(z=a) @ Vector((.037, 0, 0)), .0048, .012, 'Paint', INKS[(q + k) % 7], r2=.0015, rot=(0, 90, a), seg=12)
        elif model == 'Pencils':
            for q in range(7): m.cyl(w @ Vector((0, (q % 4 - 1.5) * .0135 + (.007 if q > 3 else 0), .010 + (.0115 if q > 3 else 0))), .0062, .18, 'Paint', INKS[(q * 3 + k) % 7], rot=(0, 90, -ang), seg=6); m.cyl(w @ Vector((-.096, (q % 4 - 1.5) * .0135 + (.007 if q > 3 else 0), .010 + (.0115 if q > 3 else 0))), .0062, .014, 'Paint', '#e9c9a0', r2=.001, rot=(0, -90, -ang), seg=6)
        elif model == 'Books':
            for q, (t, h, c) in enumerate(((.020, .150, '#b8352c'), (.026, .165, '#2f5d9a'), (.020, .142, '#e0a020'))): y = (-.026, 0, .025)[q]; m.box(w @ Vector((0, y, .004 + h / 2)), (.205, t, h), 'Paint', c, .002, rot=(0, 0, -ang)); m.box(w @ Vector((.003, y, .004 + h / 2 + .001)), (.200, t - .006, h - .001), 'Paint', '#efe6cf', rot=(0, 0, -ang)); [m.box(w @ Vector((-.1035, y, .004 + h * e)), (.0012, t * .8, .010), 'Paint', '#f4d98a', rot=(0, 0, -ang)) for e in (.25, .75)]
        elif model == 'Car': racer(m, w @ move(z=.004), ('#e0452f', '#ffc21a')[k])
        elif model == 'Ball': st.put('42', w @ move(z=.004) @ turn(30, 20, 40 + 90 * k) @ scale(.77))
        elif model == 'Teddy': st.put('40', w @ move(z=.004) @ turn(z=180 + 40 * (-1) ** k) @ scale(.66))
    # Three spots: a jigsaw, the platform in the middle of the loop, a comic.
    (ax, az), (bx, bz), (cx, cz) = st.map.spots; cols = ['#58b7d8', '#8fd12f', '#ffd23c', '#ff8f5a']
    for i in range(4):
        for j in range(4):
            if (i, j) in ((3, 0), (0, 3)): continue
            p = spot(X(ax + (i - 1.5) * .092), az + (j - 1.5) * .092, .0075); c = cols[(i * 2 + j) % 4]; m.box(p, (.090, .090, .007), 'Paint', c, .002, 1)
            if i < 3 and (i + 1, j) not in ((3, 0),): m.cyl(p + Vector((-.050, 0, .0004)), .015, .0074, 'Paint', c, seg=18)
            if j < 3 and (i, j + 1) != (0, 3): m.cyl(p + Vector((0, -.050, .0004)), .015, .0074, 'Paint', c, seg=18)
    for (x, z, t) in ((ax + .24, az - .20, 30), (ax - .25, az + .18, -50)): m.box(spot(X(x), z, .0075), (.090, .090, .007), 'Paint', cols[0 if x > ax else 3], .002, 1, rot=(0, 0, t))
    st.slab(bx - .20, bx + .20, bz - .13, bz + .13, .004, .012, 'Wood', '#c9b8a0', .003); [st.slab(bx - .20, bx + .20, bz + e * .115 - .012, bz + e * .115 + .012, .012, .0135, 'Paint', '#ffc21a', .001) for e in (-1, 1)]; m.text('STATION', spot(X(bx), bz - .066, .0126), .052, 'Paint', '#7a3f2a', .0008, (0, 0, 180), fine=2)
    for k, (x, z, t) in enumerate(((-.05, .02, -14), (.10, -.05, 20))): st.put('Flat%d' % (k * 2), standing(X(cx + x), cz + z, .004 + .003 * k, t))
    # The moon through the window, its bars on the floor, and a night light.
    sun = st.lamp('SUN', (0, 0, 3), 2.0, .012, (.52, .66, 1), spot(X(-1.5), -1.3)); s = Vector((-1.0, .55, -1.35)).normalized(); sun.rotation_euler = s.to_track_quat('-Z', 'Y').to_euler(); w = Model('Bars'); far = spot(X(.35), -.45) - s * 3.4; b = s.to_track_quat('-Z', 'Y').to_matrix().to_4x4(); b.translation = far
    for x, y, u, v in ((0, 3.8, 9, 6), (0, -3.8, 9, 6), (4.0, 0, 6, 9), (-4.0, 0, 6, 9), (0, 0, .07, 1.7), (0, 0, 2.2, .07)): w.box((x * 1.0, y * .95, 0), (u if u < 1 else u - .0, v if v < 1 else v - .0, .01), 'Paint', INK)
    for o in st.own(w, b): o.visible_camera = o.visible_glossy = o.visible_diffuse = False
    st.lamp('AREA', spot(X(-2.3), .9, 1.05), 26, .35, (1, .62, .28), spot(X(-.2), -.6)); st.lamp('AREA', spot(X(.3), -2.7, 2.7), 21, 1.5, (1, .86, .70), spot(X(0), -.4)); st.lamp('AREA', spot(X(2.6), -.6, 2.5), 17, 1.2, (.62, .72, 1), spot(X(.3), -.4))
    x, z, yaw = rail(s0); p = spot(X(x), z, .085); a = math.radians(yaw); w = Vector((-math.sin(a), -math.cos(a), 0)); st.lamp('SPOT', p + w * .12, 5, .01, (1, .85, .5), p + w * .8 - Vector((0, 0, .06)), 60)
    return st, (.03, .035, .055)


def racer(m, w, c):
    prof = [(-.118, .018), (.118, .018), (.120, .036), (.070, .046), (.030, .050), (.008, .072), (-.045, .074), (-.070, .052), (-.116, .050)]; m.slab(prof[::1], .078, 'Gloss', c, w @ move(0, .039, 0) @ turn(x=90), .006)
    m.slab([(.024, .051), (.006, .069), (-.042, .071), (-.060, .053)], .0795, 'Gloss', '#20303f', w @ move(0, .03975, 0) @ turn(x=90), .001); m.box(w @ Vector((-.108, 0, .066)), (.022, .090, .005), 'Gloss', '#f7f2e6', .002, rot=tuple(math.degrees(v) for v in w.to_euler())); a = math.degrees(w.to_euler().z)
    m.cyl(w @ Vector((.055, 0, .0485)), .017, .002, 'Paint', '#f7f2e6', seg=24)
    for x in (-.072, .076):
        for e in (-1, 1): m.cyl(w @ Vector((x, e * .040, .021)), .021, .018, 'Rubber', '#1b1b1e', rot=(90, 0, a), seg=24, bevel=.003); m.cyl(w @ Vector((x, e * .0495, .021)), .011, .002, 'Gloss', '#ffd23c', rot=(90, 0, a), seg=16)


# ---------------------------------------------------------------- sandbox

def sand():
    m = bpy.data.materials.new('Sand'); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; b = next(x for x in n if x.type == 'BSDF_PRINCIPLED'); b.inputs['Roughness'].default_value = .95; geo = n.new('ShaderNodeNewGeometry')
    fine, big, ramp, bump = n.new('ShaderNodeTexNoise'), n.new('ShaderNodeTexNoise'), n.new('ShaderNodeValToRGB'), n.new('ShaderNodeBump'); fine.inputs['Scale'].default_value, fine.inputs['Detail'].default_value = 260, 3; big.inputs['Scale'].default_value = 6; mix = n.new('ShaderNodeMath'); mix.operation = 'MULTIPLY_ADD'; mix.inputs[1].default_value = .55
    e = ramp.color_ramp.elements; e[0].position, e[0].color, e[1].position, e[1].color = .46, (.42, .265, .125, 1), .86, (.80, .60, .345, 1); bump.inputs['Strength'].default_value, bump.inputs['Distance'].default_value = .5, .004
    for a, c in ((geo.outputs['Position'], fine.inputs['Vector']), (geo.outputs['Position'], big.inputs['Vector']), (fine.outputs[0], mix.inputs[0]), (big.outputs[0], mix.inputs[2]), (mix.outputs[0], ramp.inputs[0]), (ramp.outputs[0], b.inputs['Base Color']), (fine.outputs[0], bump.inputs['Height']), (bump.outputs[0], b.inputs['Normal'])): l.new(a, c)
    return m


def ground_of(map_, broken):
    """How high the sand is at (x, z), as numpy does it: ripples, dunes in the corners, trenches, and the castle's walls."""
    dice = np.random.default_rng(12); w = [(dice.uniform(5, 26), dice.uniform(5, 26), dice.uniform(0, 6.28)) for _ in range(9)]; pits = [(dice.uniform(-1.75, 1.75), dice.uniform(-1.9, .8), dice.uniform(.02, .05)) for _ in range(150)]
    smooth = lambda a, b, v: np.clip((v - a) / (b - a), 0, 1) ** 2 * (3 - 2 * np.clip((v - a) / (b - a), 0, 1))
    def h(x, z, walls=True):
        x, z = np.asarray(x, float) - maps.MID, np.asarray(z, float); y = sum(np.sin(x * a + z * b + c) for a, b, c in w) * .0012
        for a, b, r in pits: y = y - .010 * np.exp(-((x - a) ** 2 + (z - b) ** 2) / r ** 2)
        y = y + .085 * smooth(.32, .0, np.hypot(np.abs(x) - 1.88, z - .93)) + .070 * smooth(.30, .0, np.hypot(np.abs(x) - 1.88, z + 2.02)) + .05 * smooth(.09, 0, np.abs(z - .98)) + .04 * smooth(.10, 0, np.abs(np.abs(x) - 1.93))
        q = smooth(.075, .02, np.abs(np.abs(x) - .82)) * smooth(-1.42, -1.30, z) * smooth(.32, .20, z) * (1 - smooth(.13, .07, np.abs(z + .55))); y = y - .030 * q + .012 * smooth(.05, .0, np.abs(np.abs(x) - .915)) * smooth(-1.42, -1.30, z) * smooth(.32, .20, z) * (1 - smooth(.13, .07, np.abs(z + .55)))
        for (sx, sz) in map_.spots: y = y * (1 - .6 * smooth(.26, .12, np.hypot(x - sx, z - sz))) + (.022 if sz == -.55 else .006) * smooth(.20, .10, np.hypot(x - sx, z - sz))
        if not walls: return y
        for i, (does, model, a, b, t, hx, hz, _) in enumerate(map_.things):
            if model not in ('Wall', 'Weak'): continue
            r = math.radians(t); u, v = (x - a) * math.cos(r) - (z - b) * math.sin(r), (x - a) * math.sin(r) + (z - b) * math.cos(r); side = smooth(hz + .012, hz - .010, np.abs(v)) * smooth(hx + .016, hx - .004, np.abs(u))
            if broken >> i & 1: y = y + smooth(hz + .05, 0, np.abs(v)) * smooth(hx + .03, hx - .06, np.abs(u)) * (.020 + .014 * np.sin(u * 61 + i) * np.sin(v * 73)); continue
            top = .118 + .022 * (np.sin(u * math.pi / .034) > 0) if model == 'Wall' else .064 + .012 * np.sin(u * 31 + i) + .006 * np.sin(u * 77); y = np.maximum(y, y * (1 - side) + side * top)
        return y
    return h


def sandbox(d, new=False):
    st = Stage(maps.sandbox(), []); m = st.m; dice = np.random.default_rng(9); h = ground_of(st.map, d['broken']); st.ground = lambda x, z: float(h(x, z, False)); grit = sand()
    x0, x1, z0, z1, n = -1.95, 1.95, -2.10, 1.00, .006; xs, zs = np.arange(x0, x1 + n, n), np.arange(z0, z1 + n, n); gx, gz = np.meshgrid(xs + maps.MID, zs); y = h(gx, gz); v = np.stack([-gx, -gz, y], -1).reshape(-1, 3); w, k = len(xs), np.arange(len(xs) * len(zs)).reshape(len(zs), len(xs))
    f = np.stack([k[:-1, :-1], k[1:, :-1], k[1:, 1:], k[:-1, 1:]], -1).reshape(-1, 4)[:, ::-1]; me = bpy.data.meshes.new('Sand'); me.from_pydata(v.tolist(), [], f.tolist()); me.polygons.foreach_set('use_smooth', [True] * len(f)); me.materials.append(grit); bpy.context.scene.collection.objects.link(bpy.data.objects.new('Sand', me))
    # Its frame, with a seat in each corner.
    for p in ((-2.10, 2.10, 1.00, 1.13), (-2.10, 2.10, -2.24, -2.11)): st.slab(*p, -.05, .135, 'Panel', '#b9834c', .010)
    for s in (-1, 1): st.slab(*sorted((s * 1.95, s * 2.08)), -2.11, 1.00, -.05, .135, 'Panel', '#ad7842', .010)
    for sx in (-1, 1):
        for e, zc in ((1, 1.13), (-1, -2.24)): m.slab([tuple((spot(X(a), b)).xy) for a, b in ((sx * 2.11, zc), (sx * 1.62, zc), (sx * 2.11, zc - e * .49))][::(1 if sx * e > 0 else -1)], .026, 'Panel', '#cf9a5e', move(z=.135), .006); 
    # The garden behind it: a fence, trees, the house with its lights on, stars, grass, a path, the hose.
    back = Model('Back')
    for i in range(62): x = -4.6 + i * .15; f = .80 + .012 * math.sin(i * 5.1); back.slab([(-.066, 0), (.066, 0), (.066, f), (0, f + .07), (-.066, f)], .025, 'Panel', shade('#7a6a58', dice.uniform(.8, 1.12)), Matrix.Translation(spot(X(x), 3.0, -.05)) @ turn(x=90), .004)
    for up in (.2, .62): back.box(spot(X(0), 3.03, up), (9.4, .03, .07), 'Panel', '#5f5244', .004)
    for _ in range(46): x = dice.uniform(-1.6, 7); back.ball(spot(X(x), 4.6 + dice.uniform(0, 1.2), .75 + dice.uniform(-.2, .55)), dice.uniform(.35, .62), 'Cloth', shade('#20402a', dice.uniform(.6, 1.1)), 12)
    back.box(spot(X(-4.6), 6.6, 1.5), (3.6, 1.0, 3.0), 'Paint', '#6f7f92', 0); back.slab([(-2.0, 0), (2.0, 0), (0, 1.3)], 1.0, 'Paint', '#3a3440', Matrix.Translation(spot(X(-4.6), 7.1, 3.0)) @ turn(x=90)); lit = Model('Lit')
    for x, up in ((-5.5, 2.2), (-3.9, 2.2), (-4.1, 1.35)): lit.box(spot(X(x), 6.08, up), (.62, .02, .66), 'Paint', '#ffd27a', 0); back.box(spot(X(x), 6.06, up), (.66, .03, .04), 'Paint', '#e8e4da', 0); back.box(spot(X(x), 6.06, up), (.04, .03, .70), 'Paint', '#e8e4da', 0)
    st.own(lit, mat=paint('Lit', '#ffc766', .5, 2.2)); st.own(back); sky = Model('Sky')
    for _ in range(150): sky.ball(spot(X(dice.uniform(-13, 13)), 14, dice.uniform(1.8, 11)), dice.uniform(.010, .028), 'Paint', '#ffffff', 6)
    sky.ball(spot(X(2.9), 13, 5.0), .52, 'Paint', '#ffffff', 40); st.own(sky, mat=paint('Moon', '#fff3cf', .5, 3))
    lawn(st, dice)
    for k in range(7): x = -2.9 + k * .95; m.box(spot(X(x + dice.uniform(-.04, .04)), 1.55, -.035), (.80, .34, .05), 'Stone', shade('#9a958a', dice.uniform(.85, 1.1)), .02, 3, rot=(0, 0, dice.uniform(-4, 4)))
    hose = [(2.9, 1.0), (2.45, 1.32), (2.2, 1.22), (1.75, 1.30), (1.45, 1.42), (1.2, 1.28)]; m.tube([spot(X(a), b, -.025) for a, b in hose], .017, 'Rubber', '#2f8f4a', 12, smooth_path=8)
    sx, sz = 1.12, 1.30; m.lathe([(.060, -.05), (.060, -.03), (.022, -.02), (.018, .10), (.026, .11), (.026, .16), (.010, .175), (0, .176)], 'Gloss', '#ffc21a', spot(X(sx), sz), 26); m.box(spot(X(sx), sz, .135), (.12, .020, .020), 'Gloss', '#e0452f', .006, rot=(0, 0, 35))
    c = spot(X(-1.72), 1.62, -.03); m.lathe([(.10, 0), (.115, .02), (.105, .19), (.085, .21)], 'Steel', '#8fb4bd', c, 30); m.tube([c + Vector(p) for p in ((-.09, 0, .05), (-.19, .02, .12), (-.27, .03, .23))], [.022, .018, .015], 'Steel', '#8fb4bd', 14); m.lathe([(.016, 0), (.040, .035), (0, .040)], 'Steel', '#8fb4bd', c + Vector((-.27, .03, .23)), 18, (0, -45, 0)); m.tube([c + Vector(p) for p in ((.10, 0, .05), (.20, 0, .12), (.17, 0, .24), (.02, 0, .27), (-.06, 0, .21))], .010, 'Steel', '#8fb4bd', 10, smooth_path=5)
    # The castle's towers, and what was left lying about.
    st.done(); st.m = m = Model('Things'); hard = Model('Towers')
    for i, k, model, x, z, w, hx, hz in each(st):
        if model == 'Tower':
            c = w.translation; hard.lathe([(.106, -.01), (.100, .02), (.088, .150), (.090, .152), (.090, .160), (.070, .160), (.068, .150), (0, .150)], 'Paint', '#ffffff', c, 48)
            for q in range(7): a = q * math.tau / 7; hard.box(c + Vector((math.cos(a) * .079, math.sin(a) * .079, .170)), (.022, .036, .026), 'Paint', '#ffffff', .004, 2, rot=(0, 0, math.degrees(a)))
            for q in range(3): a = dice.uniform(0, 6.28); m.ball(c + Vector((math.cos(a) * .095, math.sin(a) * .095, .07)), (.013, .013, .013), 'Gloss', '#f3e3d0', 12)
            p = c + Vector((0, 0, .150)); m.cyl(p + Vector((0, 0, .055)), .0028, .11, 'Wood', '#d9b478', seg=8); a = Model('Pennant'); a.slab([(0, 0), (-.060, .016), (0, .034)][::-1], .001, 'Paint', '#ffffff', Matrix.Translation(p + Vector((0, 0, .074))) @ turn(x=90)); st.own(a, mat=paint('Pennant', '#ffd23c', .7))
        elif model == 'Bucket':
            m.lathe([(.078, 0), (.080, .004), (.100, .165), (.108, .168), (.108, .178), (.096, .178), (.076, .010), (0, .010)], 'Gloss', ('#e0452f', '#2f7df0')[k], w.translation, 40); m.lathe([(0, .125), (.060, .122), (.092, .110)][::-1], 'Paint', '#d9b27a', w.translation, 36, caps=False); m.tube([w.translation + Vector((.105 * math.cos(a), .02 - .105 * abs(math.sin(a)) * .9, .172 + .012 * math.sin(a))) for a in (q * math.pi / 14 for q in range(15))], .005, 'Plastic', '#f7f2e6', 8)
            for q in range(5): a = q * math.tau / 5 + .4; m.ball(w.translation + Vector((.0925 * math.cos(a), .0925 * math.sin(a), .09)), (.014, .014, .014), 'Gloss', '#ffd23c', 12)
        elif model == 'Truck': truck(m, w @ turn(z=0 if x < 0 else 180))
        elif model in ('Spade', 'Rake'):
            c = ('#ffc21a', '#3fa85a')[model == 'Rake']; e = tuple(math.degrees(v) for v in w.to_euler()); m.tube([w @ Vector((-.02, 0, .022)), w @ Vector((.115, 0, .030))], .0085, 'Gloss', c, 12); m.tube([w @ Vector((.115, -.024, .030)), w @ Vector((.115, .024, .030))], .008, 'Gloss', c, 10)
            if model == 'Spade': m.slab([(-.130, 0), (-.115, -.026), (-.080, -.033), (-.020, -.030), (-.020, .030), (-.080, .033), (-.115, .026)], .007, 'Gloss', c, w @ move(z=.017) @ turn(y=4), .003)
            else: m.box(w @ Vector((-.030, 0, .024)), (.018, .072, .012), 'Gloss', c, .004, rot=e); [m.tube([w @ Vector((-.030, y, .024)), w @ Vector((-.075, y, .020)), w @ Vector((-.090, y, .004))], .0045, 'Gloss', c, 8) for y in (-.030, -.015, 0, .015, .030)]
        elif model == 'Shell':
            for q in range(9): a = math.radians(-64 + q * 16); m.tube([w @ Vector((0, .030, .008)), w @ Vector((math.sin(a) * .026, .030 - math.cos(a) * .036, .026)), w @ Vector((math.sin(a) * .046, .030 - math.cos(a) * .064, .010))], [.003, .0075, .0065], 'Gloss', '#f6d9c4' if q % 2 else '#eeb79a', 8, smooth_path=4)
    st.own(hard, mat=grit)
    for _ in range(26): a, b = dice.uniform(-1.8, 1.8), dice.uniform(-1.9, .8); m.ball(spot(X(a), b, st.ground(X(a), b) + .002), (dice.uniform(.006, .014), dice.uniform(.006, .014), .006), 'Stone', shade('#a89f92', dice.uniform(.7, 1.2)), 10)
    # The moon from behind on the right, the porch lamp from the left.
    s = st.lamp('SUN', (0, 0, 4), 2.3, .02, (.45, .60, 1)); s.rotation_euler = Vector((.62, .52, -.92)).normalized().to_track_quat('-Z', 'Y').to_euler(); st.lamp('SPOT', spot(X(-3.2), 1.3, 2.3), 190, .12, (1, .62, .30), spot(X(-.1), -.6), 75, .7); st.lamp('AREA', spot(X(.2), -3.0, 2.8), 11, 1.6, (.72, .82, 1), spot(X(0), -.4))
    for _ in range(14): a, b, c = dice.uniform(-2.2, 2.2), dice.uniform(.9, 2.0), dice.uniform(.12, .5); q = Model('Fly'); q.ball(spot(X(a), b, c), .006, 'Glow', '#e8ff7a', 8); st.own(q, mat=paint('Firefly', '#e6ff70', .5, 30))
    if new: sprinkler(st, (sx, sz))
    return st, (.035, .05, .10)


def truck(m, w):
    e = tuple(math.degrees(v) for v in w.to_euler()); y, g = '#ffb81a', '#3a3f46'; B = lambda c, s, col, b=.006, mat='Gloss', r=0: m.box(w @ Vector(c), s, mat, col, b, rot=(0, r, e[2]))
    B((0, 0, .040), (.29, .085, .022), g); B((.105, 0, .092), (.075, .120, .090), y, .010); B((.128, 0, .108), (.034, .104, .040), '#26333d', .004); B((.150, 0, .060), (.020, .124, .030), g, .004); B((-.052, 0, .072), (.205, .110, .020), y, .005, r=4)
    for s in (-1, 1): B((-.052, s * .060, .100), (.215, .010, .070), y, .004, r=4)
    B((.050, 0, .110), (.012, .124, .085), y, .004); m.ball(w @ Vector((-.050, 0, .096)), (.078, .046, .036), 'Paint', '#d9b27a', 18, rot=(0, 0, e[2]))
    for x in (-.105, -.045, .108):
        for s in (-1, 1): m.cyl(w @ Vector((x, s * .060, .030)), .030, .028, 'Rubber', '#1d1d20', rot=(90, 0, e[2]), seg=26, bevel=.005); m.cyl(w @ Vector((x, s * .0755, .030)), .015, .003, 'Gloss', y, rot=(90, 0, e[2]), seg=16)


def lawn(st, dice, n=52000):
    """Blades of grass round the box, thicker where the picture looks."""
    x, z = dice.uniform(-3.6, 3.6, n), dice.uniform(-3.0, 3.2, n); keep = ~((np.abs(x) < 2.09) & (z > -2.25) & (z < 1.14)); x, z = x[keep], z[keep]; n = len(x); H = -.05; h, w, yaw, la, le = dice.uniform(.05, .105, n), dice.uniform(.0035, .006, n), dice.uniform(0, 6.28, n), dice.uniform(0, 6.28, n), dice.uniform(0, .045, n); h[(np.abs(z - 1.55) < .19)] *= .25
    X_, Y, L = -(x + maps.MID), -z, np.full(n, H); v = np.stack([np.stack([X_ - np.cos(yaw) * w, Y - np.sin(yaw) * w, L], 1), np.stack([X_ + np.cos(yaw) * w, Y + np.sin(yaw) * w, L], 1), np.stack([X_ + np.cos(la) * le, Y + np.sin(la) * le, L + h], 1)], 1).reshape(-1, 3)
    me = bpy.data.meshes.new('Grass'); me.from_pydata(v.tolist(), [], np.arange(n * 3).reshape(-1, 3).tolist()); a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); c = np.array((.085, .22, .035)) * dice.uniform(.55, 1.5, (n, 1)); c = np.repeat(np.concatenate([c, np.ones((n, 1))], 1), 3, 0); c[2::3, :3] *= 1.5; a.data.foreach_set('color', c.astype(np.float32).ravel())
    m = bpy.data.materials.new('Grass'); m.use_nodes = True; t = m.node_tree; b = next(q for q in t.nodes if q.type == 'BSDF_PRINCIPLED'); q = t.nodes.new('ShaderNodeVertexColor'); q.layer_name = 'Col'; t.links.new(q.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .7; me.materials.append(m); bpy.context.scene.collection.objects.link(bpy.data.objects.new('Grass', me)); st.slab(-5, 5, -4, 5, -.10, -.05, 'Paint', '#2a3a1a', 0)


def sprinkler(st, at_):
    """A sheet of water that swings over the box, and washes sand and soldiers away where it comes down."""
    dice = np.random.default_rng(7); sx, sz = at_; m, wet = Model('Drops'), Model('Splash'); a = spot(X(sx), sz, .17); wat = paint('Drops', '#dff4ff', .05, .35, Alpha=.75)
    for j in range(64):
        k = j / 63; b = spot(X(.62 - 1.02 * k), -1.05 + .72 * k + dice.normal(0, .03)); top = .62 + dice.uniform(-.05, .05); n = 58
        for i in range(n):
            t = (i + dice.uniform(0, 1)) / n
            if dice.uniform() < .30 * (1 - t): continue
            p = a.lerp(b, t) + Vector((0, 0, 4 * top * t * (1 - t) * (1 - .1 * t))) + Vector(dice.normal(0, .004 + .016 * t, 3)); g = Vector((b.x - a.x, b.y - a.y, 4 * top * (1 - 2 * t))).normalized(); r = dice.uniform(.0011, .0028); m.tube([p, p + g * dice.uniform(.012, .045)], [r, r * .3], 'Glass', '#ffffff', 5)
        for _ in range(9): s = Vector((dice.normal(0, .035), dice.normal(0, .035), abs(dice.normal(0, .035)))); wet.ball(b + s + Vector((0, 0, .01)), dice.uniform(.002, .007), 'Glass', '#ffffff', 6)
    st.own(m, mat=wat); st.own(wet, mat=wat)
    for k, (side, u, up, yaw, a, b) in enumerate(((0, .20, .05, 40, -70, 20), (1, .36, .09, 160, -40, 50), (1, .52, .03, 220, 60, -20), (0, .66, .07, 300, -80, 40), (0, .82, .02, 100, -85, 0))): x, z = .62 - 1.02 * u - .05, -1.05 + .72 * u - .05; st.put(mould(0, k, 'Run', 0), standing(X(x), z, st.ground(X(x), z) + up, yaw) @ turn(x=a, y=b) @ scale(TALL), st.sides[side])


ALL = {f.__name__: f for f in (kitchen, bathroom, bedroom, sandbox)}
