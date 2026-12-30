"""1902: painted scenery, trap doors and wires, every frame coloured by hand."""
from looks import *
def crag(M, x, y, w, h, seed, shade=1.0, mat=None):
    """A jagged mountain painted on a board."""
    r = random.Random(seed); pts = [(-w / 2, -1.5)]; n = 13
    for i in range(n):
        t = i / (n - 1); e = math.sin(math.pi * min(1, max(0, .06 + t * .88))) ** .7; px = -w / 2 + w * t; top = h * e * r.uniform(.55, 1)
        pts += [(px - w * .022, top * .72), (px - w * .012 + r.uniform(-.1, .1), top), (px + w * .012, top * .97), (px + w * .03, top * .66)]
    pts.append((w / 2, -1.5)); return flat(pts, .12, mat or M['crag'], (x, y, 0))
def lumps(M, spots, seed):
    r = random.Random(seed)
    for x, y, a in spots:
        n = 14; p = [(math.cos(math.pi * i / n) * a * r.uniform(.85, 1.1), math.sin(math.pi * i / n) * a * .42 * r.uniform(.8, 1.15)) for i in range(n + 1)]; flat(p + [(-a, -.8), (a, -.8)], .12, M['crag2'], (x, y, 0))
def star(M, at, r, wire_to=11):
    p = [((r if k % 2 == 0 else r * .46) * math.sin(k * math.pi / 5), (r if k % 2 == 0 else r * .46) * math.cos(k * math.pi / 5)) for k in range(10)]; flat(p, .06, M['star'], at, bev=.02); tube((at[0], at[1] + .05, at[2] + r * .9), (at[0], at[1] + .05, wire_to), .008, M['black'])
def face(M, at, r):
    """The Earth, with an opinion."""
    with group() as g:
        ball((0, 0, 0), 1, M['globe'], (1, .55, 1), 6)
        blend([((-.03, -.52, .22), (0, -.68, -.1), .07, .13), ((0, -.62, -.14), (.09, -.58, -.15), .08, .06), ((0, -.62, -.14), (-.09, -.58, -.15), .08, .06), ((-.5, -.36, -.2), (-.42, -.4, -.24), .2, .2), ((.5, -.36, -.2), (.42, -.4, -.24), .2, .2)], M['cheek'], .02, 8)
        for q in (-1, 1):
            ball((q * .32, -.46, .16), .135, M['eye'], (1.15, .7, .85), 4); ball((q * .32 - .05, -.56, .15), .055, M['black'], (1, .5, 1), 3); wire([(q * .5, -.5, .17), (q * .33, -.6, .28), (q * .16, -.56, .2)], .035, M['cheek']); wire([(q * .54, -.46, .34), (q * .35, -.55, .46), (q * .14, -.55, .38)], .045, M['brow'])
        wire([(-.27, -.5, -.36), (-.1, -.57, -.43), (.1, -.57, -.43), (.3, -.49, -.32)], .03, M['lip']); wire([(-.16, -.53, -.47), (0, -.57, -.51), (.16, -.53, -.46)], .035, M['lip'])
        for k in range(30): a = k * math.tau / 30; p = [(math.cos(a - .07) * .99, math.sin(a - .07) * .99), (math.cos(a) * (1.28 if k % 2 else 1.16), math.sin(a) * (1.28 if k % 2 else 1.16)), (math.cos(a + .07) * .99, math.sin(a + .07) * .99)]; flat(p, .04, M['star'], (0, .12, 0))
    g.put(at, (0, 0, .12), r); tube((at[0] - .5, at[1], at[2] + r * .8), (at[0] - .5, at[1], 13), .015, M['black']); tube((at[0] + .5, at[1], at[2] + r * .8), (at[0] + .5, at[1], 13), .015, M['black'])
def cotton(M, at, r, seed, n=7):
    q = random.Random(seed)
    for k in range(n):
        s = r * q.uniform(.45, .8); o = ball((at[0] + q.uniform(-r, r) * 1.1, at[1] + q.uniform(-r, r) * .5, at[2] + q.uniform(-.1, .5) * r + s * .3), s, M['cotton'], (1, 1, .85), 5); t = bpy.data.textures.new('c', 'CLOUDS'); t.noise_scale = s * .55; t.noise_depth = 4; d = o.modifiers.new('d', 'DISPLACE'); d.texture = t; d.strength = s * .65; d.texture_coords = 'GLOBAL'
def flames(M, at, r, l, seed=0):
    q = random.Random(seed)
    for j, (m, s, d) in enumerate((('fire1', 1, .16), ('fire2', .72, 0), ('fire3', .42, -.16))):
        p = [(-r * s, 0)]; n = 7
        for i in range(n): x = -r * s + 2 * r * s * i / (n - 1); e = 1 - .6 * abs(i / (n - 1) * 2 - 1); p += [(x * 1.25, -l * s * e * q.uniform(.8, 1.1)), (x * 1.05 + r * s / n, -l * s * e * .42)]
        flat(p[:-1] + [(r * s, 0)], .04, M[m], (at[0], at[1] + d, at[2]))
def shroom(M, x, y, h, c, seed=0):
    q = random.Random(seed); lathe([(0, 0), (h * .13, 0), (h * .09, h * .3), (h * .085, h * .8), (0, h * .8)], M['stem'], 24, loc=(x, y, 0)); lathe([(0, h * .72), (h * .3, h * .66), (h * .46, h * .6), (h * .47, h * .66), (h * .38, h * .86), (h * .2, h * .98), (0, h * 1.02)], c, 40, loc=(x, y, 0), sharp=9)
    for k in range(9): a = q.uniform(0, 6.28); d = q.uniform(.08, .36) * h; ball((x + math.cos(a) * d, y + math.sin(a) * d, h * (1.0 - 1.6 * (d / h) ** 2 * 1.05)), h * q.uniform(.03, .06), M['stem'], (1, 1, .4), 2)
def draw(shot, size, samples):
    M = film_mats(); c = hexc
    M.update(crag2=paint('crag2', (.52, .48, .4), .45, stroke=.9), far=paint('far', (.24, .27, .3), .4, stroke=.5), star=paint('star', c('#e8bf52'), .3, .5, .2), globe=paint('globe', c('#6f9f96'), .4, stroke=1.6, stretch=(1, 1, 1.6)), cheek=paint('cheek', c('#cf9a78'), .3, stroke=3, stretch=(1, 1, 1)), eye=plain('eye', (.85, .82, .74), .4), brow=paint('brow', c('#5d3b22')), lip=paint('lip', c('#a5402f')), cotton=plain('cotton', (.8, .78, .74), 1, scale=8, bump=.8), stem=paint('stem', c('#d9cdb0'), .25), cap1=paint('cap1', c('#c2543a'), .35), cap2=paint('cap2', c('#8a6aa8'), .35), gem=paint('gem', c('#e2a93b'), .3))
    for n, h, e in (('fire1', '#d4481f', .5), ('fire2', '#f08a24', .7), ('fire3', '#f8d560', 1)): m = paint(n, c(h), .3); M[n] = m; p = m.node_tree.nodes['Principled BSDF']; p.inputs['Emission Color'].default_value = (*c(h), 1); p.inputs['Emission Strength'].default_value = e
    b, r = trims('film') if False else (paint('blue', c('#2f6fae'), .3), paint('red', c('#c23a2a'), .3)); sky = Mat('sky'); a = sky.noise(.35, 7, .65, dist=.7); z = sky.n('SeparateXYZ', {0: sky.co()}).outputs[2]; g = sky.math('DIVIDE', z, 14); f = sky.math('ADD', g, sky.math('MULTIPLY', sky.math('SUBTRACT', a, .5), .55)); sky.pbr(sky.ramp(f, [(.12, (.30, .34, .33)), (.4, (.1, .15, .19)), (.8, (.025, .04, .065))]), .95)
    mesh([(-30, 20, -2), (30, 20, -2), (30, 20, 22), (-30, 20, 22)], [(0, 1, 2, 3)], sky.m)
    G = Ground([(-4.9, -2.6, .8), (4.6, -2.4, 1.1), (1, 9, 2)], .12, 8, 26, 14, detail=.6, center=(0, 3)); 
    for x, w, h, k in ((-13, 13, 8.2, 1), (-2, 12, 5.2, 2), (9, 13, 6.6, 3), (18, 10, 9, 4)): crag(M, x, 17.5, w, h, k, mat=M['far'])
    flat([(-30, -2), (30, -2), (30, 1.6), (12, 1.2), (4, 1.9), (-5, 1.3), (-14, 1.8), (-30, 1.4)], .1, M['far'], (0, 17.3, 0))
    for x, w, h, k in ((-14, 9, 7.2, 5), (15, 9, 6.0, 6), (4.5, 7, 2.4, 7)): crag(M, x, 13, w, h, k)
    crag(M, -13.2, 7, 6, 9, 8, mat=M['crag2']); crag(M, 13.4, 7, 6, 8, 9, mat=M['crag2'])
    r0 = random.Random(3)
    for x, z, s in ((-9.4, 8.7, .34), (-6.2, 9.9, .24), (-1.6, 9.2, .3), (2.2, 10.2, .22), (9.6, 9.6, .36), (-3.8, 7.5, .18), (10.9, 7.6, .22), (.6, 7.9, .16), (-11, 7.0, .2)): star(M, (x, 15.5, z), s, 14)
    for q in (-1, 1): lamp((q * 7, -11, 9), (0, 3, 2), 1700 if q < 0 else 800, 1.6, (1, .9, .74))
    lamp((0, 1, 13), (0, 14, 5), 900, 5, (1, .93, .8)); world((.5, .55, .6), .12)
    for k in range(9): point((-10 + k * 2.5, -5.4, .25), 26, (1, .7, .38), .12)
    U = V((0, 0, 1))
    if shot == 'land':
        G.flat(.3, 4.0, 3.2); face(M, (1.9, 14.5, 5.7), 1.6); P = (-2.5, 4.2, 1.45); R = (5.6, 6.4, 2.2)
        for p, t, a in ((P, b, .03), (R, r, -.05)):
            u, l = shell(M, t); s = .64
            for q in (u, l): q.put(p, (0, a, .1 if t is b else -.2), s)
            flames(M, (p[0], p[1] - .1, p[2] + .5), .45, 1.7, 3); [tube((p[0] + d, p[1], p[2] + 3.6), (p[0] + d * 1.5, p[1], 14), .012, M['black']) for d in (-.8, .8)]
        for k, (x, y, q) in enumerate(((-5.4, 3.4, .55), (-6.6, 4.0, .5), (-4.4, 2.9, .4), (4.0, 3.6, .5), (4.9, 4.2, .4), (4.2, 6, .5), (6.4, 6, .5))): cotton(M, (x, y, .05), q, k)
        for a, w in ((1.0, .035), (2.0, .03), (3.0, .025)): ring(G, .3, 4.0, a, w, M['star'], .1)
        lumps(M, ((-8.6, -.8, 1.7), (8.2, -.6, 2.0), (6.2, -2, 1.1), (-6.3, -2.2, 1)), 5); shroom(M, 7.4, 1.6, 1.3, M['cap1']); shroom(M, -8.2, 2, 1.7, M['cap2'], 2); shroom(M, 8.6, 2.2, .8, M['cap2'], 3)
        M['at'] = dict(you=(P[0], P[1], P[2] + 5), rival=(R[0] + 1.9, R[1], R[2] + 3.6), pad=(.3, 4.0, 0)); cam = ((0, -13.8, 4.6), (0, 6, 3.0), 48)
    if shot == 'dig':
        face(M, (-3.9, 14.5, 5.3), 1.5); G.flat(-.4, 1.6, 3.2)
        for q in shell(M, b): q.put((-6.6, 6.2, 0), (0, 0, .25), .92)
        for q in shell(M, r): q.put((7.9, 9.4, 0), (0, 0, -.3), .72)
        a = professor(M, b, 'scoop'); a.put((-2.0, 1.4, G.at(-2, 1.4)), (0, 0, -1.25), 1.5); h = a.J['limbs'][1]['hand']; w = Matrix.Translation((-2, 1.4, 0)) @ Matrix.Rotation(-1.25, 4, 'Z') @ (h * 1.5); tip = V((.35, 1.65, .18)); tube(w + (w - tip) * .35, tip, .035, M['wood']); o = flat([(-.16, 0), (.16, 0), (.16, .3), (0, .42), (-.16, .3)], .03, M['tin']); o.matrix_world = Matrix.Translation(tip) @ (tip - w).to_track_quat('Z', 'Y').to_matrix().to_4x4()
        for k, (x, y, q) in enumerate(((.95, 1.7, .36), (1.4, 1.55, .22), (.75, 2.1, .24))): rock((x, y, G.at(x, y) + q * .55), q, M['gem'], 50 + k, 1.3)
        ring(G, 1.02, 1.75, .95, .025, M['star'], .06); shroom(M, 3.5, 5.0, 2.3, M['cap1'], 1); shroom(M, 4.9, 5.6, 1.5, M['cap2'], 2); shroom(M, -9.4, 3.4, 2.6, M['cap2'], 4); shroom(M, 2.5, 5.2, .9, M['cap2'], 5); shroom(M, -7.9, 2.4, 1.1, M['cap1'], 6)
        a = professor(M, r, 'run', True); a.put((5.4, 2.3, G.at(5.4, 2.3) + .1), (0, 0, 1.2), 1.4); lumps(M, ((-8.4, -3.4, 1.5), (8.4, -3.2, 1.6)), 6)
        for k, (x, y, q) in enumerate(((6.9, 1.2, .3), (-4.9, .7, .3))): G.flat(x, y, .8); rock((x, y, G.at(x, y) + q * .55), q, M['gem'], 70 + k, 1.3); ring(G, x, y, .6, .02, M['star'], .06)
        M['at'] = dict(gem=(1.02, 1.75, .3), you=(-2, 1.4, 3.4), rival=(5.4, 2.3, 3.1), g2=(-4.9, .7, .4), home=(-6.6, 6.2, 6), shroom=(3.6, .8, 2.5)); cam = ((0, -15.2, 4.3), (0, 6, 2.5), 48)
    if shot == 'lift':
        face(M, (4.4, 14.5, 7.2), 1.6); u, l = shell(M, b); l.put((-1.5, 4, 0), (0, 0, .12), .85); u.put((-1.2, 4, 1.75), (0, .07, .12), .85); flames(M, (-1.25, 3.9, 3.35), .75, 3.1, 5)
        for d in (-.9, .9): tube((-.9 + d, 4, 7.4), (-.8 + d * 1.4, 4, 14), .012, M['black'])
        for k, (x, y, q) in enumerate(((-4.1, 3.0, .9), (1.2, 3.0, .85), (-1.5, 1.9, .55), (-5.8, 3.4, .7), (2.6, 3.6, .5), (-2.9, 2.0, .45), (.1, 2, .45))): cotton(M, (x, y, .05), q, k + 20)
        for q in shell(M, r): q.put((7.4, 7.6, 0), (0, 0, -.3), .82)
        a = professor(M, r, 'run', True); a.put((3.6, .9, G.at(3.6, .9) + .12), (0, 0, -.95), 1.3); shroom(M, -8.4, .8, 2.2, M['cap2'], 2); shroom(M, 8.5, .6, 1.4, M['cap1'], 3); lumps(M, ((-7.6, -2.6, 1.7), (7.6, -2.6, 1.9)), 7)
        M['at'] = dict(you=(-2.2, 4, 9), rival=(3.6, .9, 3.0), home=(7, 7.6, 6)); cam = ((0, -13.8, 3.8), (0, 6, 3.5), 48)
    G.build(M['ground'], 420, 40, .06, (0, 2)); camera(*cam); marks('film-' + shot, **M['at']); render('film-' + shot, size, samples, 'AgX', 'None', .2)
