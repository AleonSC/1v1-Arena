"""Built by two children on a bedroom floor: a bedsheet, cartons, kitchen foil and fairy lights."""
from looks import *
def words(txt, size, mat, at, rot=(math.pi / 2, 0, 0), font='GochiHand-Regular.ttf'):
    c = bpy.data.curves.new('t', 'FONT'); c.body = txt; c.size = size; c.align_x = 'CENTER'; c.align_y = 'CENTER'; c.offset = .004; c.font = bpy.data.fonts.load(os.path.join(HERE, 'fonts', font)); c.materials.append(mat); o = bpy.data.objects.new('t', c); bpy.context.scene.collection.objects.link(o); o.location = at; o.rotation_euler = rot; return o
def lander(M, trim, name):
    with group() as g: up, low = carton(M, trim)
    # the words belong to the upper half
    for t, s, p in ((name, .42, (0, -1.63, 2.02)),):
        o = words(t, .36 if len(t) > 8 else .6, M['ink'], (-1.6, 0, 2.02), (math.pi / 2, 0, -math.pi / 2)); o.parent = low.at
    o = words('THIS WAY UP', .2, M['ink'], (1.8, -.4, 3.32), (math.pi / 2, 0, .06)); o.parent = up.at
    o = words('EGGS', .36, M['ink'], (-1.8, -.4, 3.5), (math.pi / 2, 0, -.06)); o.parent = up.at
    for q in g.all: 
        if q.parent is g.at: q.parent = None
    return up, low
def flames(M, at, r, l, seed=0):
    """Strips of tissue paper with a torch behind them."""
    q = random.Random(seed)
    for k in range(34):
        a = q.uniform(0, 6.28); s = q.uniform(.35, 1); d = V((math.cos(a), math.sin(a), 0)); n = V((-d.y, d.x, 0)); L = l * (1.25 - .7 * s) * q.uniform(.75, 1.1); w = q.uniform(.09, .2) * r * 2.2; v = []
        for j in range(8): t = j / 7; c = V(at) + d * r * s * (1 + .75 * t + .16 * math.sin(t * 9 + a * 3)) - V((0, 0, L * t)) + n * .08 * math.sin(t * 8 + k); ww = w * (1 - t) ** .7; v += [c - n * ww, c + n * ww]
        mesh(v, [(2 * j, 2 * j + 1, 2 * j + 3, 2 * j + 2) for j in range(7)], M[('t1', 't2', 't3')[0 if s > .72 else 1 if s > .5 else 2]], True)
    point((at[0], at[1], at[2] - l * .3), 260 * r, (1, .55, .2), .3)
def wool(M, at, r, seed, n=8):
    q = random.Random(seed)
    for k in range(n):
        s = r * q.uniform(.4, .8); o = ball((at[0] + q.uniform(-r, r) * 1.2, at[1] + q.uniform(-r, r) * .8, at[2] + s * .45 + q.uniform(0, .35) * r), s, M['wool'], (1, 1, .85), 5)
        for sc, st in ((.7, .55), (.12, .09)): t = bpy.data.textures.new('c', 'CLOUDS'); t.noise_scale = s * sc; t.noise_depth = 3; d = o.modifiers.new('d', 'DISPLACE'); d.texture = t; d.strength = s * st; d.texture_coords = 'GLOBAL'
def crumple(at, r, mat, seed): o = rock(at, r, mat, seed, .9, 5); t = bpy.data.textures.new('v', 'VORONOI'); t.noise_scale = .55; d = o.modifiers.new('d', 'DISPLACE'); d.texture = t; d.strength = .22; return o
def room(M, cam, eggs):
    mesh([(-120, 34, -4), (120, 34, -4), (120, 34, 70), (-120, 34, 70)], [(0, 1, 2, 3)], M['blanket']) ; r = random.Random(9)
    for row in range(5):                                    # fairy lights in long loops
        p = []; y = 32.5 - row * .1; z0 = 9 + row * 3.4
        for k in range(46): x = -34 + k * 1.55; p.append((x, y, z0 + 1.1 * math.cos((k + row * 3) * .55) + r.uniform(-.3, .3)))
        wire(p, .025, M['flex'])
        for q in p[::2]: ball((q[0], q[1] - .1, q[2] - .15), .085, M[r.choice(('l1', 'l1', 'l1', 'l2'))], (1, 1, 1.6), 2)
    for k in range(16):                                     # stars cut from foil
        x, z, s = r.uniform(-26, 26), r.uniform(8, 21), r.uniform(.35, .8); a = r.uniform(-.4, .4); p = [((s if i % 2 == 0 else s * .45) * math.sin(i * math.pi / 5 + a), (s if i % 2 == 0 else s * .45) * math.cos(i * math.pi / 5 + a)) for i in range(10)]; flat(p, .03, M['foil'], (x, 31, z), (0, 0, r.uniform(-.6, .6))); tube((x, 31, z + s * .8), (x, 31, 40), .012, M['white'])
    for x, y, w, h, a in ((-21, 27, 9, 6, .2), (-12, 29, 7, 4, -.15), (-3.5, 30, 6, 2.6, .05), (12, 30, 8, 3.4, .1), (20, 28, 7, 6.6, -.3), (28, 26, 8, 4.5, -.2), (-30, 25, 8, 8, .3)):   # hills are cartons
        box((w, 4, h), (x, y, h / 2 - .6), M['card' if h > 4 else 'card2'], (0, r.uniform(-.04, .04), a), .03); box((w * .16, 4.03, h + .03), (x, y, h / 2 - .6), M['tape'], (0, 0, a))
    for x, y, a in eggs:                                    # an egg box is a field of craters
        for i in range(5):
            for j in range(3): c, s = math.cos(a), math.sin(a); u, v = (i - 2) * .82, (j - 1) * .82; o = lathe([(.0, .02), (.2, .03), (.3, .2), (.4, .5), (.43, .5), (.36, .2), (.42, 0)], M['egg'], 20, loc=(x + u * c - v * s, y + u * s + v * c, .12))
def globe(M, at, r):
    ball(at, r, M['ballp'], sub=5); tube((at[0], at[1], at[2] + r), (at[0], at[1], at[2] + 40), .02, M['white']); lathe([(0, 0), (r * .1, 0), (r * .08, r * .07), (0, r * .07)], M['white'], 20, loc=(at[0], at[1], at[2] + r))
def draw(shot, size, samples):
    M = card_mats(); c = hexc; tp = lambda n, h, e: plain(n, c(h), .8, wear=.1, scale=3, Emission_Color=(*c(h), 1), Emission_Strength=e)
    M.update(ink=plain('ink', (.02, .02, .03), .6, bump=0), t1=tp('t1', '#e2401c', .35), t2=tp('t2', '#f58a1e', .6), t3=tp('t3', '#ffd34d', 1), wool=plain('wool', (.9, .9, .9), 1, scale=10, bump=1), flex=plain('flex', (.05, .1, .05), .5, bump=0), white=plain('white', (.85, .85, .83), .6), l1=glow('l1', (1, .8, .45), 16), l2=glow('l2', (.5, .75, 1), 14), gem=foil('gem', (.95, .3, .5), 6, .8), gem2=foil('gem2', (.95, .65, .1), 6, .8), chalk=plain('chalk', c('#f2b52a'), .7))
    bl = Mat('blanket'); w = bl.noise(.35, 3, .5, bl.n('Mapping', {'Vector': bl.co(), 'Scale': (2.4, 1, .3)}).outputs[0], .6); M['blanket'] = bl.pbr(bl.ramp(w, [(.3, (.008, .009, .022)), (.7, (.03, .034, .075))]), .95, 0, bl.bump(w, 1, .8), Sheen_Weight=.25)
    bp = Mat('ballp'); a = bp.noise(.38, 4, .5, dist=.3); M['ballp'] = bp.pbr(bp.ramp(a, [(.5, (.03, .17, .5)), (.52, (.09, .36, .12))]), .42, 0, bp.bump(bp.noise(6), .3, .03)); bp.t.nodes['Color Ramp'].color_ramp.interpolation = 'CONSTANT'
    b, r = plain('blue', c('#2b7de0'), .6, scale=12, bump=.4), plain('red', c('#e0382c'), .6, scale=12, bump=.4); world((.35, .42, .6), .10)
    if shot == 'land':
        g = Ground([(3, 26, 6), (-13, 14, 5), (17, 9, 3), (-9, 4, 2), (15, 22, 4)], .4, 5, 20, 40, detail=1.6, center=(2, 14)); g.flat(2, 13, 6.2); g.build(M['sheet'], 600, 70, .05); room(M, 0, ((9.5, 5.5, .3), (-8, 20, -.2)))
        u, l = lander(M, b, 'MOON OR BUST'); P = (-2, 3, 4.5)
        for q in (u, l): q.put(P, (.04, .08, .5))
        u, l = lander(M, r, "SAM'S")
        for q in (u, l): q.put((12.5, 17, 4.6), (0, -.1, -.55), .95)
        flames(M, (P[0] - .1, P[1], P[2] + .6), .72, 3.2, 1); flames(M, (12.9, 17, 5.2), .7, 3.0, 2)
        for k, (x, y, q) in enumerate(((-4.4, 2.2, .7), (-.2, 1.6, .7), (-2.4, 5.4, .8), (-5.2, 4.4, .5), (.9, 4, .5))): wool(M, (x, y, g.at(x, y)), q, k)
        for a, w in ((1.4, .1), (3.1, .08), (4.8, .07)): ring(g, 2, 13, a, w, M['chalk'], .1)
        rocks(g, M['rock'], 26, 22, 3, ((2, 13, 5.4),), .3, (2, 12), .9); A = dict(you=(P[0], P[1], P[2] + 7), rival=(12.5, 17, 10), pad=(2, 13, g.at(2, 13))); cam = ((-8.5, -13.5, 10.8), (2.6, 9, 4.9), 58, 0, (-2, 3, 8), .3); earth = (.24, .2, 45, 3.0); key = (-26, -8, 22)
    if shot == 'dig':
        g = Ground([(-3.2, 6.5, 1.7), (7, 15, 4), (5.6, 1.6, .7), (-12, 6, 2)], .3, 12, 14, 24, detail=1.2, center=(0, 6)); g.flat(0, .8, 2.4); g.flat(-3.4, 4.3, .9); g.flat(4.5, 4, .9); g.build(M['sheet'], 700, 70, .02, (0, 3)); room(M, 0, ((7.6, 9.2, .4),))
        a = kid(M, b, 'scoop'); z = g.at(-.5, 0); a.put((-.5, 0, z), (0, 0, -1.0)); w = Matrix.Translation((-.5, 0, z)) @ Matrix.Rotation(-1.0, 4, 'Z') @ a.J['limbs'][1]['hand']; tip = V((1.0, 1.05, z + .1)); tube(w + (w - tip) * .3, tip, .016, M['stick']); o = lathe([(0, 0), (.06, .01), (.1, .07), (.095, .08), (.05, .02), (0, .015)], M['steel'], 24); o.matrix_world = Matrix.Translation(tip) @ Matrix.Rotation(.5, 4, 'Y')
        for k, (x, y, q, m) in enumerate(((1.36, 1.35, .2, 'gem'), (1.72, 1.22, .12, 'gem2'), (1.25, 1.72, .11, 'gem'), (-3.4, 4.3, .2, 'gem2'), (4.5, 4.0, .2, 'gem'))): crumple((x, y, g.at(x, y) + q * .6), q, M[m], k)
        ring(g, 1.42, 1.4, .58, .018, M['chalk'], .02); ring(g, -3.4, 4.3, .5, .018, M['chalk'], .02); ring(g, 4.5, 4.0, .5, .018, M['chalk'], .02)
        def bucket(at, t): lathe([(0, 0), (.14, 0), (.19, .32), (.18, .32), (.13, .02), (0, .02)], t, 28, loc=at); wire([(at[0] - .18, at[1], at[2] + .3), (at[0], at[1] - .14, at[2] + .44), (at[0] + .18, at[1], at[2] + .3)], .008, M['steel'])
        bucket((-1.25, .3, g.at(-1.25, .3)), b)
        for q in lander(M, b, 'MOON OR BUST'): q.put((-5.4, 13.5, g.at(-5.4, 13.5)), (0, 0, .35), .74)
        for q in lander(M, r, "SAM'S"): q.put((11.5, 21, g.at(11.5, 21)), (0, 0, -.45), .85)
        a = kid(M, r, 'run'); a.put((5.0, 7.6, g.at(5, 7.6) + .1), (0, 0, .8)); bucket((4.58, 7.4, g.at(5, 7.6) + .62), r); rocks(g, M['rock'], 30, 15, 6, ((0, .8, 2.4), (-5.4, 13.5, 4), (5, 7.6, 1)), .1, (0, 6), .5)
        A = dict(gem=(1.42, 1.4, z + .1), you=(-.5, 0, 1.9), rival=(5, 7.6, g.at(5, 7.6) + 2.25), g2=(-3.4, 4.3, .3), g3=(4.5, 4, .3), home=(-5.4, 13.5, 7)); cam = ((-1.2, -6.6, 2.7), (.95, 4.2, 1.15), 58, 0, (-.2, .6, 1), .6); earth = (.70, .17, 40, 3.1); key = (-20, -6, 15)
    if shot == 'lift':
        g = Ground([(-7, 9, 3), (12, 14, 5), (12.5, -1.5, 1)], .3, 22, 14, 24, detail=1.4, center=(2, 4)); g.build(M['sheet'], 700, 70, .03, (2, -2)); room(M, 0, ((-9.5, 5, -.3),))
        u, l = lander(M, b, 'MOON OR BUST'); z = g.at(0, 0); l.put((0, 0, z), (0, 0, .35)); U = (.4, .2, z + 2.9); u.put(U, (.05, .1, .35)); flames(M, (U[0] + .25, U[1], U[2] + 2.5), .7, 3.0, 4)
        q = random.Random(2)
        for k, (x, y, s) in enumerate(((-3.6, -1.5, .8), (3.4, -1.9, .75), (-1.4, -3.3, .6), (1.4, -3.1, .65), (-4.6, .8, .7), (4.6, .6, .6), (-2.8, 2.6, .8), (3, 2.8, .8), (.2, -3.7, .45))): wool(M, (x, y, g.at(x, y)), s, k + 30)
        for k in range(46): a, d = q.uniform(0, 6.28), q.uniform(1.2, 6.5); box((q.uniform(.1, .3), q.uniform(.06, .2), .008), (math.cos(a) * d, math.sin(a) * d, 3 + q.uniform(-.2, .4) * d), M[q.choice(('foil', 'foil', 't2', 't3', 'card'))], [q.uniform(0, 6) for _ in 'xyz'])
        for q in lander(M, r, "SAM'S"): q.put((16.5, 17, g.at(16.5, 17)), (0, 0, -.4), .9)
        a = kid(M, r, 'run'); a.put((8.6, 1.2, g.at(8.6, 1.2) + .2), (0, 0, -.5), 1.15); rocks(g, M['rock'], 24, 18, 6, ((0, 0, 5), (16.5, 17, 5), (8.6, 1.2, 1)), .12, (2, 3), .6)
        A = dict(you=(.4, .2, 9.6), rival=(8.6, 1.2, g.at(8.6, 1.2) + 2.5), home=(16.5, 17, 7), low=(0, 0, 1)); cam = ((-6.2, -14.2, 1.9), (3.4, 3, 5.6), 63, 0, (1, 0, 5), .3); earth = (.80, .2, 45, 3.5); key = (-20, -16, 17)
    camera(*cam); globe(M, seen(*earth[:3]), earth[3]); lamp(key, (2, 6, 3), 42000, 1.1, (1, .80, .56), 75); lamp((14, -16, 14), (0, 8, 3), 700, 8, (.6, .72, 1)); marks('card-' + shot, **A); render('card-' + shot, size, samples, 'AgX', 'AgX - Medium High Contrast', .25)
