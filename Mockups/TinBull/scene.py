"""python scene.py tap|watch|mash|fury|thrown|tally [size 1] [samples 48]   draws one picture without its HUD into work/"""
from film import *
UP = V((0, 0, 1))
def mats():
    M = film_mats(); c = hexc
    M.update(crag2=paint('crag2', (.52, .48, .4), .45, stroke=.9), far=paint('far', (.24, .27, .3), .4, stroke=.5), star=paint('star', c('#e8bf52'), .3, .5, .2), globe=paint('globe', c('#6f9f96'), .4, stroke=1.6, stretch=(1, 1, 1.6)), cheek=paint('cheek', c('#cf9a78'), .3, stroke=3, stretch=(1, 1, 1)), eye=plain('eye', (.85, .82, .74), .4), brow=paint('brow', c('#5d3b22')), lip=paint('lip', c('#a5402f')), cotton=plain('cotton', (.8, .78, .74), 1, scale=8, bump=.8),
        straw=paint('straw', (.62, .55, .4), .45, stroke=5, stretch=(.4, 3, 3)), hide=paint('hide', (.34, .2, .11), .35, .6), felt=plain('felt', (.55, .47, .36), .95, scale=20), blue=paint('blue', c('#2f6fae'), .3), red=paint('red', c('#c23a2a'), .3), rope=plain('rope', (.6, .52, .38), .9, scale=30), paper=paint('paper', (.7, .66, .56), .3))
    return M

# ------------------------------------------------------------------ the moon has an opinion
def moon(M, at, r, mood):
    with group() as g:
        ball((0, 0, 0), 1, M['globe'], (1, .55, 1), 6); C = M['cheek']
        blend([((-.03, -.52, .22), (0, -.68, -.1), .07, .13), ((0, -.62, -.14), (.09, -.58, -.15), .08, .06), ((0, -.62, -.14), (-.09, -.58, -.15), .08, .06), ((-.5, -.36, -.2), (-.42, -.4, -.24), .2, .2), ((.5, -.36, -.2), (.42, -.4, -.24), .2, .2)], C, .02, 8)
        for q in (-1, 1):
            up = {'smile': 0, 'gasp': .12, 'wince': -.06}[mood]
            if mood == 'wince': wire([(q * .5, -.48, .24), (q * .2, -.6, .14), (q * .5, -.5, .06)], .035, M['brow'], False)
            else: s = 1.25 if mood == 'gasp' else 1; ball((q * .32, -.46, .16), .135 * s, M['eye'], (1.1, .7, .85 * s), 4); ball((q * .32 - .04, -.57 - .03 * (s - 1), .13), .055, M['black'], (1, .5, 1), 3)
            wire([(q * .54, -.46, .34 + up * .7), (q * .35, -.53, .46 + up), (q * .14, -.55, .38 + up * (1.2 if mood == 'gasp' else 3))], .045, M['brow'])
        if mood == 'smile': wire([(-.27, -.5, -.36), (-.1, -.57, -.43), (.1, -.57, -.43), (.3, -.49, -.32)], .03, M['lip']); wire([(-.16, -.53, -.47), (0, -.57, -.51), (.16, -.53, -.46)], .035, M['lip'])
        elif mood == 'gasp': ball((0, -.5, -.5), .13, M['black'], (1, .5, 1.25)); o = torus(.14, .035, M['lip'], (0, -.55, -.5), (math.pi / 2, 0, 0)); o.scale = (1, 1.25, 1)
        else: wire([(-.25, -.5, -.47), (-.12, -.56, -.4), (0, -.57, -.47), (.12, -.56, -.4), (.25, -.5, -.47)], .035, M['lip'])
        for k in range(30): a = k * math.tau / 30; p = [(math.cos(a - .07) * .99, math.sin(a - .07) * .99), (math.cos(a) * (1.28 if k % 2 else 1.16), math.sin(a) * (1.28 if k % 2 else 1.16)), (math.cos(a + .07) * .99, math.sin(a + .07) * .99)]; flat(p, .04, M['star'], (0, .12, 0))
    g.put(at, (0, 0, .12), r)
    for d in (-.5, .5): tube((at[0] + d, at[1], at[2] + r * .8), (at[0] + d, at[1], 13), .015, M['black'])

# ------------------------------------------------------------------ the clockwork bull: x is forwards, 0 is the middle of its body
LEGS = {   # hip or shoulder, knee, hoof; front pair, back pair
    'trot': (((.72, -.25), (1.05, -.85), (.72, -1.2)), ((-.95, -.15), (-.85, -.85), (-1.25, -1.2))),
    'kick': (((.72, -.25), (.95, -.9), (.55, -1.15)), ((-1.0, -.05), (-1.75, -.12), (-2.45, .12))),
    'rear': (((.75, -.15), (1.4, -.45), (1.2, -1.0)), ((-.95, -.15), (-.7, -.9), (-1.15, -1.3))) }
PROF = [(0, -1.5), (.3, -1.47), (.52, -1.32), (.63, -1.0), (.62, -.4), (.63, .1), (.71, .55), (.7, .9), (.52, 1.18), (.3, 1.26), (0, 1.27)]
def width(t):
    for (a, b), (c, d) in zip(PROF, PROF[1:]):
        if b <= t <= d: return a + (c - a) * (t - b) / (d - b)
def bull(M, trim, legs='trot', nod=0, lit=False, tail=1):
    T, B, I = M['tin'], M['brass'], M['iron']; S = (1.08, .95, 1); R = (0, math.pi / 2, 0)
    o = lathe(PROF, T, 48, rot=R, sharp=9); o.scale = S
    for t in (-1.08, -.62, .5, .98):
        r = width(t); o = lathe([(r - .02, -.05), (r + .035, -.05), (r + .035, .05), (r - .02, .05)], B, loc=(t, 0, 0), rot=R); o.scale = S
        for k in range(18): a = k * math.pi / 9; ball((t, math.sin(a) * (r + .035) * .95, math.cos(a) * (r + .035) * 1.08), .026, I, sub=1)
    ball((.78, 0, .52), .46, T, (1.05, .75, .75)); 
    for q in (-1, 1):                                                                       # legs like a carousel's
        for (h, k, f), th in zip(LEGS[legs], (.23, .27)):
            k = V((k[0] + (.18 if q > 0 else 0), q * .5, k[1] + (.1 if q > 0 else 0))); f = V((f[0] + (.25 if q > 0 else 0), q * .5, f[1] + (.14 if q > 0 else 0))); h = V((h[0], q * .46, h[1]))
            blend([(h, k, th, .13), (k, f, .125, .085)], T, .025, 6); ball(k, .15, B, (.9, 1.05, .9), 3); d = (f - k).normalized(); o = lathe([(0, -.02), (.1, -.02), (.12, .02), (.17, .22), (0, .22)], I, 24); o.matrix_world = Matrix.Translation(f) @ aim((0, 0, 0), d)[0]
            lathe([(0, -.03), (.2, -.03), (.2, .03), (.1, .06), (0, .06)], B, 32, loc=(h.x, q * (.46 + th * .98), h.z), rot=(-q * math.pi / 2, 0, 0))
    n0, n1 = V((1.12, 0, .18)), V((1.74, 0, .52)); m, l = aim(n0, n1)                        # bellows for a neck
    p = [(0, 0)] + [((.47 - .13 * k / 12) * (1 if k % 2 else .84), l * k / 12) for k in range(13)] + [(0, l)]; o = lathe(p, I, 40, sharp=9); o.matrix_world = Matrix.Translation(n0) @ m
    with group() as h:
        blend([((-.02, -.12, .08), (-.02, .12, .08), .3, .3), ((.1, 0, .04), (.62, 0, -.2), .29, .22), ((.1, 0, -.1), (.55, 0, -.32), .2, .15)], T, .025, 8)
        ball((.72, 0, -.24), .25, M['cheek'], (.72, 1.12, .88)); torus(.13, .028, B, (.9, 0, -.42), (0, math.pi / 2 - .3, .9)); wire([(.72, -.2, -.38), (.84, -.1, -.41), (.84, .1, -.41), (.72, .2, -.38)], .022, M['lip'])
        lathe([(.3, -.035), (.345, -.035), (.345, .035), (.3, .035)], B, loc=(.3, 0, -.05), rot=(0, math.pi / 2 + .42, 0))
        for q in (-1, 1):
            ball((.86, q * .11, -.18), .05, M['black'], (.7, 1, 1), 2); ball((.12, q * .3, -.14), .13, M['lip'], (1, .55, 1), 3)
            if lit: ball((.16, q * .32, .16), .13, M['lamp'], (1, .6, 1), 3); torus(.13, .035, B, (.17, q * .38, .16), (math.pi / 2, 0, 0))
            else: ball((.16, q * .32, .15), .115, M['eye'], (1, .6, 1), 3); ball((.21, q * .385, .14), .052, M['black'], (1, .5, 1), 2)
            wire([(-.02, q * .4, .33), (.16, q * .41, .33 - .03 * lit), (.33, q * .34, .27 - .08 * lit)], .04, M['brow'])
            hp = [V((-.08, q * .26, .3)), V((-.1, q * .52, .36)), V((-.02, q * .76, .56)), V((.12, q * .78, .84)), V((.2, q * .7, 1.02))]; blend([(a, b, .115 - .024 * i, .091 - .024 * i) for i, (a, b) in enumerate(zip(hp, hp[1:]))], B, .014, 4)
            o = ball((-.16, q * .5, .1), .2, T, (.45, 1, .5), 3); o.rotation_euler = (q * -.35, 0, 0)
        blend([((-.05, 0, .42), (.2, .05, .32), .12, .05), ((-.05, 0, .4), (.18, -.1, .28), .1, .04)], M['cloth'], .015, 3, .02, 14)
    h.put((1.95, 0, .62), (0, nod, 0), 1.12)
    p = [V((-1.45, 0, .18)), V((-1.75, 0, .45 * tail)), V((-2.0, -.1, .3 * tail)), V((-2.2, -.12, .75 * tail))]; wire(p, .045, M['rope']); blend([(p[3] + V((.03, 0, -.08)), p[3] + V((-.1, -.02, .3 * tail)), .06, .13), (p[3] + V((-.1, -.02, .3 * tail)), p[3] + V((-.12, 0, .5 * tail)), .13, .02)], M['cloth'], .015, 3, .02, 14)
    tube((-.84, -.6, .12), (-.84, -.98, .12), .045, B)                                       # its key
    for q in (-1, 1): torus(.17, .05, B, (-.84 + q * .2, -.98, .12), (math.pi / 2, 0, 0), 40)
    v = []; f = []; nx, na = 9, 25                                                          # blanket in the rider's colour
    for i in range(nx):
        t = -.5 + .82 * i / (nx - 1)
        for j in range(na): a = -1.45 + 2.9 * j / (na - 1); r = width(t) + .035; v.append((t, math.sin(a) * r * .97, math.cos(a) * r * 1.09))
    f = [(i * na + j, i * na + j + 1, i * na + na + j + 1, i * na + na + j) for i in range(nx - 1) for j in range(na - 1)]; o = mesh(v, f, trim, True); m = o.modifiers.new('s', 'SOLIDIFY'); m.thickness = .035
    for i in range(12): t = -.48 + .78 * i / 11; [box((.035, .02, .13), (t, q * .64, .0), M['star']) for q in (-1, 1)]
    H = M['hide']; blend([((-.32, 0, .73), (.12, 0, .71), .15, .15), ((-.38, -.17, .84), (-.38, .17, .84), .085, .085), ((-.38, -.17, .84), (-.3, -.2, .72), .085, .08), ((-.38, .17, .84), (-.3, .2, .72), .085, .08), ((.12, -.14, .74), (.12, .14, .74), .1, .1)], H, .02, 6)
    tube((.2, 0, .74), (.27, 0, 1.0), .045, H); ball((.275, 0, 1.02), .075, B, (1, 1, .7), 3); tube((0, 0, -.6), (0, 0, -.95), .13, I)

def bend(a, b, l1, l2, way):
    a, b = V(a), V(b); d = b - a; L = min(d.length, (l1 + l2) * .995); d.normalize(); x = (l1 * l1 - l2 * l2 + L * L) / (2 * L); h = math.sqrt(max(0, l1 * l1 - x * x)); w = V(way); w = (w - d * w.dot(d)).normalized(); return a + d * x + w * h, a + d * L
def hat(M, trim):
    o = lathe([(.128, 0), (.135, .02), (.125, .14), (.105, .2), (.05, .185), (0, .17)], M['felt'], 32, sharp=9); lathe([(.137, .01), (.143, .01), (.14, .06), (.134, .06)], trim)
    n, k = 40, 6; v = [((.12 + .17 * j / k) * math.cos(a) * 1.12, (.12 + .17 * j / k) * math.sin(a), .1 * (j / k) ** 1.6 * math.sin(a) ** 2 - .02 * (j / k) * math.cos(a) ** 2) for j in range(k + 1) for i in range(n) for a in (math.tau * i / n,)]
    o = mesh(v, [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(k) for i in range(n)], M['felt'], True); m = o.modifiers.new('s', 'SOLIDIFY'); m.thickness = .014
def cowboy(M, trim, hip, lean, hands, feet, side=0, knee=(1, 1, .4), look=0, on=True, mouth='flat'):
    """Faces x. hands and feet: right one (nearer the audience, -y) first."""
    hip = V(hip); R = Matrix.Rotation(side, 3, 'X') @ Matrix.Rotation(lean, 3, 'Y'); at = lambda x, y, z: hip + R @ V((x, y, z)); parts = [(at(0, 0, 0), at(0, 0, .26), .155, .175), (at(0, 0, .26), at(.02, 0, .46), .185, .16)]; arms = []; legs = []
    for q, hd, ft in zip((-1, 1), hands, feet):
        s = at(0, q * .2, .5); e, hd = bend(s, hd, .31, .3, R @ V((-.4, q * .8, -.5))); arms.append((q, e, hd)); parts += [(at(0, 0, .46), s, .13, .1), (s, e, .1, .08), (e, hd.lerp(e, .15), .08, .07)]
        l = at(0, q * .11, 0); k, ft = bend(l, ft, .44, .43, (knee[0], q * knee[1], knee[2])); legs.append((q, l, k, ft))
    blend(parts, trim, .015, 5, .01, 8); lathe([(.165, -.03), (.178, -.03), (.178, .03), (.165, .03)], M['black']).matrix_world = Matrix.Translation(at(0, 0, .04)) @ R.to_4x4()
    b = box((.03, .1, .075), (0, 0, 0), M['brass'], bev=.008); b.matrix_world = Matrix.Translation(at(.175, 0, .04)) @ R.to_4x4()
    for q, e, hd in arms: d = (hd - e).normalized(); blend([(hd, hd + d * .07, .055, .045)], M['skin'], .012); band(e, hd, .8, .083, .07, M['shirt'])
    for q, l, k, ft in legs:
        blend([(l, k, .13, .1), (k, ft, .1, .095)], M['hide'], .015, 4, .008, 9)
        for i in range(9):                                                                   # the fringe of the chaps
            t = i / 8; p = l.lerp(k, .3 + t * 1.4) if t < .5 else k.lerp(ft, t * 2 - 1); w = V((-.5, q * 1, -.35)).normalized(); tube(p + w * .09, p + w * .2, .012, M['rope'], .004, 6)
        d = (V((1, q * .25, -.12)) if (ft - k).z < -.05 else V((.35, 0, .9))).normalized(); blend([(ft, ft - UP * .08, .085, .075), (ft - UP * .09 - d * .04, ft - UP * .1 + d * .2, .07, .05)], M['black'], .013); torus(.045, .012, M['brass'], ft - UP * .07 - d * .13, (math.pi / 2, 0, 0), 24, 8)
    with group() as h:
        ball((0, 0, 0), .13, M['skin'], (1, .95, 1.12)); lathe([(.1, -.09), (.126, -.05), (.132, .05), (.1, .1)], M['cloth']).location = (-.018, 0, .03); blend([((.12, 0, .02), (.155, 0, -.015), .022, .03)], M['skin'], .008, 3)
        for q in (-1, 1): ball((.108, q * .045, .035), .024, M['eye'], (.6, 1, 1.1), 2); ball((.122, q * .045, .033), .012, M['black'], sub=2); wire([(.115, q * .075, .07), (.13, q * .045, .083), (.13, q * .018, .072)], .009, M['cloth']); blend([((.135, q * .01, -.04), (.115, q * .06, -.055), .02, .014), ((.115, q * .06, -.055), (.085, q * .11, -.03), .014, .005)], M['cloth'], .006, 2)
        if mouth == 'open': ball((.115, 0, -.09), .032, M['black'], (.6, 1, 1.2), 2)
        if on:
            with group() as c: hat(M, trim)
            c.put((-.01, 0, .06 + (.1 if on == 'lift' else 0)), (0, -.12 - (.5 if on == 'lift' else 0), 0))
    h.at.matrix_world = Matrix.Translation(at(.03, 0, .76)) @ R.to_4x4() @ Matrix.Rotation(-lean * .6, 4, 'Y') @ Matrix.Rotation(look, 4, 'Z')
    torus(.115, .045, M['star'], at(.01, 0, .57)).rotation_euler = (side, lean, 0); hull([at(.12, -.09, .56), at(.12, .09, .56), at(.2, 0, .4), at(.14, 0, .42), at(.1, 0, .56)], M['star'], .01)

# ------------------------------------------------------------------ what it stands on
def gear(M, x, z, r, y, a=0, n=12):
    p = []
    for k in range(n): b = a + k * math.tau / n; w = math.tau / n; p += [(r * q * math.cos(b + w * t), r * q * math.sin(b + w * t)) for t, q in ((-.27, .82), (-.17, 1), (.17, 1), (.27, .82))]
    flat(p, .1, M['brass'], (x, y, z), bev=.012); torus(r * .62, .02, M['iron'], (x, y - .05, z), (math.pi / 2, 0, 0), 40, 8); ball((x, y - .06, z), r * .2, M['iron'], (1, .6, 1), 3)
def stand(M, trim, at, turn=0):
    with group() as g:
        lathe([(0, 0), (1.95, 0), (1.98, .06), (1.9, .12), (1.86, .62), (1.98, .68), (1.98, .78), (1.8, .84), (0, .84)], M['tin'], 64, sharp=.7)
        for z in (.1, .66): torus(1.93, .045, M['brass'], (0, 0, z))
        lathe([(1.885, .3), (1.9, .3), (1.895, .47), (1.88, .47)], trim, 64)
        for k in range(24): a = k * math.pi / 12; ball((1.98 * math.cos(a), 1.98 * math.sin(a), .73), .04, M['brass'], sub=2)
        gear(M, -.5, .42, .42, -1.98, turn); gear(M, .22, .52, .33, -1.98, turn + .2, 10); gear(M, .8, .4, .27, -1.95, turn, 8)
        lathe([(.75, .84), (.75, .9), (.5, .98), (.3, 1.05), (.26, 1.75), (0, 1.75)], M['iron']); ball((0, 0, 1.82), .27, M['brass']); n = 90; wire([(.44 * math.cos(k * .42), .44 * math.sin(k * .42), .92 + .78 * k / n) for k in range(n)], .045, M['brass'])
    g.put(at)
def mesa(M, x, y, w, h, seed, mat):
    r = random.Random(seed); p = [(-w * .75, -1.5), (-w * .6, h * .22), (-w * .42, h * .4), (-w * .37, h * .93)]; n = 7
    p += [(-w * .34 + w * .68 * k / n, h * r.uniform(.95, 1.03)) for k in range(n + 1)] + [(w * .38, h * .9), (w * .41, h * .45), (w * .62, h * .2), (w * .78, -1.5)]; flat(p, .12, M[mat], (x, y, 0))
def cactus(M, x, y, h):
    a = lambda cx, z0, z1, w, d=0: flat([(cx - w, z0), (cx + w, z0), (cx + w, z1)] + [(cx + w * math.cos(t), z1 + w * math.sin(t)) for t in np.linspace(.3, 2.84, 6)] + [(cx - w, z1)], .1, M['crag2'], (x, y + d, 0)); w = h * .1; a(0, -.5, h, w)
    for q, z in ((-1, .38), (1, .52)): box((h * .28, .1, w * 1.3), (x + q * h * .17, y + .02, h * z), M['crag2']); a(q * h * .3, h * z - w * .65, h * (z + .26), w * .72, .04)
def crowd(M, y, n, seed, wild):
    r = random.Random(seed)
    for k in range(n):
        x = -10.5 + 21 * (k + r.uniform(.2, .8)) / n; s = r.uniform(.85, 1.05); z = 1.62 + r.uniform(-.1, .2) + (wild * r.uniform(0, .35)); m = M[r.choice(('crag', 'far', 'crag2'))]; f = M['paper']; c = lambda cx, cz, a, mat, d=0: flat([(cx + a * math.cos(t) * .85, cz + a * math.sin(t)) for t in np.linspace(0, 6.0, 20)], .06, mat, (x, y - d, z))
        flat([(-.42 * s, -1.6), (.42 * s, -1.6), (.36 * s, -.3), (.2 * s, -.18), (-.2 * s, -.18), (-.36 * s, -.3)], .06, m, (x, y, z)); c(0, .06, .23 * s, f, .06)
        t = r.randrange(3); q = .2 * s; H = [[(-.45, .5), (.45, .5), (.42, .62), (.2, .6), (.17, .95), (0, .88), (-.17, .95), (-.2, .6), (-.42, .62)], [(-.3, .5), (.3, .5), (.3, .56), (.19, .56), (.19, 1.05), (-.19, 1.05), (-.19, .56), (-.3, .56)], [(-.26, .42), (.26, .42), (.22, .7), (0, .84), (-.22, .7)]][t]; flat([(a * s, (b - .28) * s) for a, b in H], .06, M['black' if t == 1 else 'crag'], (x, y - .1, z))
        for e in (-.08, .08): ball((x + e * s, y - .1, z + .08), .024, M['black'], sub=1)
        (ball((x, y - .1, z - .06), .045 + .02 * wild, M['black'], (1, .4, 1), 2) if wild > .3 else wire([(x - .07, y - .1, z - .04), (x, y - .1, z - .07), (x + .07, y - .1, z - .04)], .012, M['black']))
        if r.random() < wild:
            for e in (-1, 1): tube((x + e * .33 * s, y - .02, z - .35), (x + e * r.uniform(.42, .6), y - .02, z + r.uniform(.4, .7)), .075, m, .06, 8)
def bale(M, x, y, a=0, z=0, s=1):
    with group() as g:
        box((1.3, .75, .7), (0, 0, .35), M['straw'], bev=.06)
        for q in (-.35, .35): box((.05, .78, .73), (q, 0, .35), M['rope'], bev=.01)
        r = random.Random(int(x * 99 + y))
        for k in range(26): p = V((r.uniform(-.65, .65), -.38, r.uniform(.02, .7))); tube(p, p + V((r.uniform(-.2, .2), -.08, r.uniform(-.1, .15))), .01, M['straw'], .004, 5)
    g.put((x, y, z), (0, 0, a), s)
def straw(M, at, n, R, seed):
    r = random.Random(seed)
    for k in range(n): p = V(at) + V((r.gauss(0, R), r.gauss(0, R * .5), abs(r.gauss(0, R * .55)))); d = V((r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(-1, 1))) * .13; tube(p - d, p + d, .014, M['star' if k % 3 == 0 else 'straw'], .01, 5)

def setting(M, mood, at, wild):
    sky = Mat('sky'); a = sky.noise(.35, 7, .65, dist=.7); z = sky.n('SeparateXYZ', {0: sky.co()}).outputs[2]; f = sky.math('ADD', sky.math('DIVIDE', z, 14), sky.math('MULTIPLY', sky.math('SUBTRACT', a, .5), .55)); sky.pbr(sky.ramp(f, [(.12, (.30, .34, .33)), (.4, (.1, .15, .19)), (.8, (.025, .04, .065))]), .95); mesh([(-30, 20, -2), (30, 20, -2), (30, 20, 22), (-30, 20, 22)], [(0, 1, 2, 3)], sky.m)
    for x, w, h, k in ((-9.5, 6, 5.2, 1), (-2.8, 4, 3.2, 2), (3.5, 5.5, 3.9, 3), (11, 7, 5.8, 4)): mesa(M, x, 17.5, w, h, k, 'far')
    for x, w, h, k in ((-13, 6, 6.4, 5), (14, 6, 5.6, 6)): mesa(M, x, 13, w, h, k, 'crag')
    for x, y, h in ((-9.4, 9.4, 3.9), (9.3, 9.6, 4.3), (6.9, 11, 3.0), (-6.6, 11, 2.8)): cactus(M, x, y, h)
    for x, z, s in ((-7.4, 8.3, .3), (-4.9, 6.9, .2), (-1.5, 8.6, .26), (1.9, 7.6, .2), (7.8, 8.2, .32), (-9.2, 6.6, .22), (9.6, 6.7, .2)): star(M, (x, 15.5, z), s, 14)
    moon(M, at, 1.35, mood); crowd(M, 7.6, 17, 4, wild); crowd(M, 6.7, 15, 9, wild)
    for k in range(12): x = -11 + 2 * k; box((.22, .16, 1.75), (x, 5.9, .75), M['wood'], (0, .03 * (-1) ** k, 0), .03)
    for z in (.55, 1.05, 1.48): box((24, .1, .2), (0, 5.8, z), M['plank'], (0, .004, 0), .02)
    n = 15                                                                                 # bunting on the fence
    for k in range(n): x = -9.8 + 19.6 * k / (n - 1); flat([(-.42, 0), (.42, 0), (0, -.62)], .03, M[('star', 'paper')[k % 2]], (x, 5.68, 1.55))
    G = Ground([(-5.6, -1.6, .8), (5.4, -2.2, 1.0)], .1, 8, 20, 14, detail=.6, center=(0, 2)); G.flat(0, 1, 4.5); lumps(M, ((-7.4, -3.4, 1.4), (7.4, -3.3, 1.5)), 5)
    for q in (-1, 1): lamp((q * 7, -11, 9), (0, 2, 2.6), 1700 if q < 0 else 800, 1.6, (1, .9, .74))
    lamp((0, 1, 13), (0, 14, 5), 900, 5, (1, .93, .8)); world((.5, .55, .6), .12)
    for k in range(9): point((-10 + k * 2.5, -5.4, .25), 26, (1, .7, .38), .12)
    G.build(M['ground'], 360, 40, .06, (0, 2)); return G

GRIP = (.29, -.05, 1.06)
def mount(M, trim, at, rot, ride, legs, nod, lit=False, tail=1, scale=1):
    """The whole machine. ride(): who sits on it, in the bull's own frame, from its middle."""
    stand(M, trim, at, rot[1] * 3)
    with group() as g:
        with group() as b:
            bull(M, trim, legs, nod, lit, tail)
            if ride: ride()
        b.put((0, 0, .95))
    g.put(V(at) + V((0, 0, 1.82)), rot); bpy.context.view_layer.update(); return b.at.matrix_world.copy()
SIT = lambda x=0: ((-.05 + x, -.66, -.12), (-.05 + x, .66, -.12))
def rider(M, trim, s=1.5, **k):
    with group() as g: cowboy(M, trim, **k)
    g.put((-.12, 0, .9), (0, 0, 0), s)
def inv(p, s=1.5): return ((p[0] + .12) / s, p[1] / s, (p[2] - .9) / s)
def person(M, trim, at, a, s=1.3, **k):
    with group() as g: cowboy(M, trim, **k)
    g.put(at, (0, 0, a), s)

def draw(shot, size, samples):
    M = mats(); B, R = M['blue'], M['red']; F = [inv((.18, -.8, -.22)), inv((.18, .8, -.22))]; hold = inv(GRIP); K = (1, .8, .55); C = ((0, -12.6, 3.7), (0, 6, 3.05), 47); O = (0, 1, 0)
    ST = dict(hip=(0, 0, .97), lean=.03, feet=((.02, -.17, .15), (.1, .18, .15)), knee=(1, .1, 0))
    if shot == 'tap':
        setting(M, 'smile', (-4.9, 14, 6.4), .15); w = mount(M, B, O, (0, .05, -.42), lambda: rider(M, B, hip=(0, 0, 0), lean=-.04, hands=(hold, (.12, .62, .62)), feet=F, knee=K, look=-.35), 'trot', .05)
        bale(M, -4.6, 2.6, .3); bale(M, 3.7, 4.4, -.25); person(M, R, (5.5, 4.3, .05), 3.7, hands=((.22, -.34, .95), (.22, .34, .95)), look=0, **ST)
    if shot == 'watch':
        setting(M, 'smile', (4.8, 14, 6.5), .4); w = mount(M, R, O, (-.3, .12, -.5), lambda: rider(M, R, hip=(0, 0, 0), lean=-.15, side=.38, hands=(hold, (-.1, .75, .85)), feet=F, knee=K, look=-.3, mouth='open'), 'trot', .2, tail=.7)
        bale(M, 3.7, 4.4, -.25); bale(M, -3.6, 4.4, .3); person(M, B, (-5.3, 3.6, .05), -.5, 1.45, hands=((.3, -.45, 1.75), (.25, .5, 1.85)), look=0, mouth='open', **ST)
    if shot == 'mash':
        setting(M, 'gasp', (-5.0, 14, 6.4), .6); w = mount(M, B, O, (.1, .46, -.42), lambda: rider(M, B, hip=(-.03, 0, .04), lean=-.62, hands=(hold, (-.62, .5, .95)), feet=[inv((.5, -.8, -.05)), inv((.5, .8, -.05))], knee=K, look=-.3, mouth='open'), 'kick', .35, tail=1.3)
        bale(M, -4.9, 2.6, .3); bale(M, 3.7, 4.4, -.25); straw(M, (-1.6, .6, .9), 26, .9, 3); [cotton(M, p, q, k) for k, (p, q) in enumerate((((-2.6, .4, .1), .5), ((2.5, .2, .1), .45), ((-3.3, .9, .1), .4)))]; person(M, R, (5.7, 4.3, .05), 3.7, hands=((.35, -.4, 1.7), (.3, .45, 1.55)), look=0, mouth='open', **ST)
    if shot == 'fury':
        setting(M, 'gasp', (-5.0, 14, 6.4), .95); w = mount(M, B, O, (-.22, -.52, -.5), lambda: rider(M, B, hip=(-.02, 0, .06), lean=.5, side=.2, hands=(hold, (-.5, .7, .75)), feet=[inv((-.15, -.85, -.12)), inv((.0, .85, -.05))], knee=K, look=-.4, on='lift', mouth='open'), 'rear', .75, True, tail=1.5)
        h = w @ V((2.85, -.3, .0)); [cotton(M, h + V((.08 + .2 * k, -.1, -.1 - .17 * k)), .1 + .05 * k, 40 + k, 7) for k in range(6)]; point(w @ V((2.5, -.8, .9)), 60, (1, .6, .2), .1)
        bale(M, -4.9, 2.6, .3); bale(M, 3.9, 4.4, -.25); straw(M, (0, .2, .9), 46, 1.8, 5); [cotton(M, p, q, k + 9) for k, (p, q) in enumerate((((-2.7, .3, .1), .7), ((2.6, .1, .1), .65), ((-3.8, .9, .1), .5), ((3.6, .8, .1), .5)))]; person(M, R, (5.8, 4.3, .05), 3.7, hands=((.15, -.2, 1.72), (.15, .2, 1.72)), look=0, mouth='open', **ST)
    if shot == 'thrown':
        O = (-1.7, 1, 0); setting(M, 'wince', (-5.4, 14, 6.4), .9); w = mount(M, B, O, (.08, .5, -.38), None, 'kick', .3, tail=1.4)
        with group() as g: cowboy(M, B, (0, 0, 0), .1, ((.5, -.45, .75), (.3, .6, .85)), ((.35, -.62, -.62), (-.3, .5, -.72)), knee=(1, .6, .3), on=False, mouth='open')
        g.put((2.7, .2, 4.75), (.35, 1.75, -.35), 1.45)
        with group() as g: hat(M, B)
        g.put((4.75, .2, 4.1), (.5, .5, .2), 1.5)
        bale(M, 4.3, 1.4, .15); bale(M, 5.3, 2.4, -.3); bale(M, 4.6, 1.9, .05, .7, .95); bale(M, -5.6, 2.6, .3); straw(M, (2.6, .2, 1.0), 40, 1.1, 5); [cotton(M, p, q, k + 9) for k, (p, q) in enumerate((((-4.2, .4, .1), .6), ((.9, .1, .1), .55)))]
        for k in range(3): z = 3.35 + .34 * k; wire([(.2 + .1 * k, .3, z - .1), (.8 + .1 * k, .3, z + .75), (1.5 + .06 * k, .3, z + 1.15 - .08 * k)], .022, M['paper'])
    if shot == 'tally':
        O = (2.9, 1.4, 0); setting(M, 'smile', (8.3, 14, 6.7), .8); w = mount(M, B, O, (0, .02, -.6), lambda: rider(M, B, hip=(0, 0, 0), lean=-.05, hands=((.15, -.5, 1.0), (.1, .5, 1.02)), feet=F, knee=K, look=-.5, mouth='open'), 'trot', .05)
        bale(M, 5.0, -.75, .3, 0, 1.0); person(M, R, (4.85, -.9, .05), -2.2, 1.3, hip=(0, 0, .62), lean=.45, feet=((.42, -.16, .15), (.45, .18, .15)), hands=((.42, -.12, .95), (.42, .14, .95)), knee=(1, .1, .6)); C = ((0, -13.8, 3.9), (0, 6, 3.2), 47)
    camera(*C); marks(shot, bull=w @ V((0, 0, 0)), head=w @ V((2.1, 0, .6))); render(shot, size, samples, 'AgX', 'None', .2)

if __name__ == '__main__':
    a = sys.argv[1:]; reset(); draw(a[0], float(a[1]) if len(a) > 1 else 1, int(a[2]) if len(a) > 2 else 48)
