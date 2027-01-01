"""python gingerbread.py [size .5] [samples 24]: the same house baked, iced and covered in sweets. Whoever gets hit loses a bite."""
import sys, kit, house
from house import *
from shapely.geometry import Polygon
W_ = '#fdf6ee'

def make(c, f):
    n = Nodes(c + f); p = n.pos()
    if f in ('glow', 'bulb', 'shade', 'pane', 'mirror'): n.colour(c); n.set(Emission_Color=(*lin(c), 1), Emission_Strength={'glow': 3, 'bulb': 2, 'shade': 1.6, 'pane': 1.5, 'mirror': .2}[f], Roughness=.1, Coat_Weight=1); return n.m
    if f in ('wood', 'boards', 'ply', 'cookie', 'bricks', 'card', 'dough'):   # baked: darker in patches, with holes where it bubbled
        w = n.pos(local=False); a = n.ramp(n.noise(w, 1.1, 5, .6), *(((.32, '#d08a42'), (.55, '#e6a860'), (.75, '#f2c080')) if f == 'dough' else ((.32, '#a3602c'), (.52, '#c98646'), (.72, '#dfa261')))); dark = {'boards': .12, 'card': .0, 'bricks': .4, 'dough': 0}.get(f, .15); a = n.mix(a, '#5e2c10', dark)
        v = n.add('TexVoronoi'); v.inputs['Scale'].default_value = 9; n.L.new(w, v.inputs[0]); h = n.ramp(v.outputs[0], (.05, 0.), (.2, 1.)); g = n.noise(w, 34, 5, .7); n.colour(n.mix(a, '#6b3413', n.ramp(g, (.55, 0.), (.8, .5)))); b = n.bump(h, .28, .03); n.bump(g, .55, .02, b); n.set(Roughness=.78, Subsurface_Weight=.08, Subsurface_Scale=.05); return n.m
    if f in ('snow', 'sugar'): g = n.noise(p, 2.6 if f == 'snow' else 60, 8, .7); n.colour(c); n.set(Roughness=.7, Subsurface_Weight=.4, Subsurface_Scale=.15, Specular_IOR_Level=.5); n.bump(g, .6, .2 if f == 'snow' else .01); return n.m
    if f == 'tree' or f == 'gum':   # gumdrops: clear jelly in a crust of sugar
        g = n.noise(p, 70 if f == 'tree' else 46, 3, .8); n.colour(n.mix(c, '#ffffff', n.ramp(g, (.5, .08), (.72, .75)))); n.set(Roughness=.45, Subsurface_Weight=.35, Subsurface_Scale=.12); n.bump(g, .9, .03); return n.m
    if f == 'dark': n.colour('#3a1a0c'); n.set(Roughness=.35, Coat_Weight=.5); return n.m
    if f == 'swirl':
        s = n.add('SeparateXYZ'); n.L.new(p, s.inputs[0]); m = n.add('Math', operation='MULTIPLY_ADD'); m.inputs[1].default_value = 2.6; n.L.new(s.outputs[2], m.inputs[0]); q = n.add('Math', operation='ARCTAN2'); n.L.new(s.outputs[1], q.inputs[0]); n.L.new(s.outputs[0], q.inputs[1]); d = n.add('Math', operation='DIVIDE'); d.inputs[1].default_value = math.tau; n.L.new(q.outputs[0], d.inputs[0]); n.L.new(d.outputs[0], m.inputs[2]); z = n.add('Math', operation='FRACT'); n.L.new(m.outputs[0], z.inputs[0]); n.colour(n.mix(W_, c, n.ramp(z.outputs[0], (.49, 0.), (.51, 1.)))); n.set(Roughness=.15, Coat_Weight=1, Coat_Roughness=.05, Subsurface_Weight=.2, Subsurface_Scale=.05); return n.m
    if f in ('shiny', 'metal'): n.colour(c); n.set(Roughness=.1, Coat_Weight=1, Coat_Roughness=.04, Subsurface_Weight=.25, Subsurface_Scale=.06, Metallic=.0); return n.m
    if f == 'icing': n.colour(c); n.set(Roughness=.32, Coat_Weight=.35, Coat_Roughness=.2, Subsurface_Weight=.35, Subsurface_Scale=.05); return n.m
    n.colour(c); g = n.noise(p, 7, 3); n.set(Roughness=.5, Subsurface_Weight=.3, Subsurface_Scale=.06, Coat_Weight=.12); n.bump(g, .12, .03); return n.m   # rolled icing
kit.make = make

P = dict(wood='#b76c30', white=W_, red='#e2324a', blue='#4fa3e0', green='#58b86a', yellow='#ffc93c', pink='#ff8fb0', mint='#9fe0c6', aqua='#8fdcec', pine='#2f9a55', brick='#c8553a', rug='#e2324a', brown='#a05a28', card='#cf8a48', tape=W_)
plain = kit.box
def piped(pts, r=.035, c=W_, closed=True):
    """Icing out of a bag: never quite the same thickness, never quite straight."""
    out = []
    for a, b in zip(pts, pts[1:] + (pts[:1] if closed else [])):
        m = max(1, round((Vector(b) - Vector(a)).length / .17)); out += [Vector(a).lerp(Vector(b), t / m) + Vector((R.uniform(-1, 1), 0, R.uniform(-1, 1))) * r * .28 for t in range(m)]
    if not closed: out.append(Vector(pts[-1]))
    o = rope(out, r, c, 'icing', True, closed); s = o.data.splines[0]
    for q in s.points: q.radius = R.uniform(.82, 1.2)
    return o
def iced(x0, x1, y0, y1, z0, z1, col, finish='paint', bevel=.035, rot=(0, 0, 0)):
    if finish in ('wood', 'card', 'boards', 'bricks'): bevel = max(bevel, .05)
    o = plain(x0, x1, y0, y1, z0, z1, col, finish, bevel, rot); w, h = x1 - x0, z1 - z0
    if rot == (0, 0, 0) and w > .5 and h > .4 and w < 5 and y0 < 3.35 and finish in ('wood', 'card', 'paint', 'cloth', 'bricks', 'shiny'):
        e = .075; c = W_ if col != W_ else P['pink']; piped([(x0 + e, y0 - .01, z0 + e), (x1 - e, y0 - .01, z0 + e), (x1 - e, y0 - .01, z1 - e), (x0 + e, y0 - .01, z1 - e)], .028, c)
    return o
house.box = iced

def man(j, y, shirt, kind, bites=(), head=.5):
    s = outline(j, .95 if kind == 'burglar' else 1.06, head, bites); sheet(s, y, y + .26, '#c67a3a', 'dough', .07); inner = s.buffer(-.1, 12); inner = max(inner.geoms, key=lambda g: g.area) if inner.geom_type == 'MultiPolygon' else inner; f = y - .015
    far = [Point(*b[:2]).buffer(b[2] + .13) for b in bites]; pts = [p for p in list(inner.exterior.coords)[:-1:2]]; run, runs = [], []
    for p in pts + pts[:1]:
        if any(q.contains(Point(p)) for q in far): runs.append(run); run = []
        else: run.append((p[0], f, p[1]))
    runs.append(run); [rope(r, .03, W_, 'icing', True) for r in runs if len(r) > 3]
    hip, ch, hd = (Vector((j[k][0], 0, j[k][1])) for k in ('hip', 'chest', 'head')); tl = math.radians(j['tilt']); u, v = Vector((math.cos(tl), 0, -math.sin(tl))), Vector((math.sin(tl), 0, math.cos(tl))); at = lambda a, b, d=0: Vector((hd.x, f - d, hd.z)) + u * a + v * b; d = (ch - hip).normalized(); n = Vector((d.z, 0, -d.x))
    body = s.buffer(-.13, 12).intersection(LineString([(hip.x, hip.z), (ch.x + d.x * .12, ch.z + d.z * .12)]).buffer(.31, 12))
    if kind == 'burglar':
        for i in range(5): q = hip + d * (.02 + i * .19) + Vector((0, f, 0)); w = .27; rope([q - n * w, q + Vector((0, -.02, 0)) + d * .03, q + n * w], .052, shirt if i % 2 else W_, 'icing', True)
        rope([at(-.37, .07), at(-.15, .11), at(.1, .1), at(.38, .07)], .125, '#3a1c12', 'icing', True); hat = [at(-.44, .24), at(-.3, .46), at(0, .56), at(.3, .46), at(.44, .24)]
        cap = Polygon([(p.x, p.z) for p in (at(-.5, .3), at(-.45, .5), at(-.25, .68), at(0, .74), at(.25, .68), at(.45, .5), at(.5, .3))]).buffer(.05); sheet(cap, y - .09, y + .3, shirt, 'cloth', .05); rope([at(-.52, .3, .08), at(-.2, .34, .1), at(.2, .34, .1), at(.52, .3, .08)], .085, W_, 'icing', True); ball(at(0, .82, -.1), .15, W_, 'sugar')
        mouth = [at(-.02 + .13 * math.cos(a), -.25 + .12 * math.sin(a)) for a in [i * .6 for i in range(11)]]; rope(mouth, .03, '#3a1c12', 'icing', True, True)
    else:
        sheet(body, y - .03, y + .02, shirt, 'icing', .02); [ball(hip + d * (.12 + i * .24) + Vector((0, f - .04, 0)), .065, c, 'gum', (1, .7, 1)) for i, c in enumerate((P['yellow'], P['red'], P['green']))]
        for i in range(13): a = -1.35 + i * 2.7 / 12; q = [at(math.sin(a) * .42 + math.cos(k * 1.5) * .07, .05 + math.cos(a) * .42 + math.sin(k * 1.5) * .07, .01 + k * .006) for k in range(6)]; rope(q, .042, '#4a2410', 'icing', True)
        rope([at(-.2 + i * .1, -.2 - .09 * math.sin(i / 4 * math.pi)) for i in range(5)], .03, P['red'], 'icing', True)
    for s_ in (-.17, .17): ball(at(s_ + (.04 if kind == 'burglar' else -.05), .09, .14 if kind == 'burglar' else .02), .1, W_, 'icing', (1, .5, 1.15)); ball(at(s_ + (.07 if kind == 'burglar' else -.08), .08, .19 if kind == 'burglar' else .06), .05, '#2a130a', 'shiny', (1, .6, 1))
    for s_ in (-.33, .33): ball(at(s_, -.12), .07, P['pink'], 'icing', (1, .3, 1))

def cane(x, y, z, h, c, r=.1, s=1): pts = [(x, y, z), (x, y, z + h)] + [(x + s * .3 - s * math.cos(a) * .3, y, z + h + math.sin(a) * .3) for a in [i * math.pi / 8 for i in range(1, 9)]]; striped(pts, r, c)
def striped(pts, r, c, step=.13):
    rope(pts, r, W_, 'shiny'); L = [(Vector(b) - Vector(a)).length for a, b in zip(pts, pts[1:])]; total = sum(L); q, t = [], 0
    def where(t):
        for a, b, l in zip(pts, pts[1:], L):
            if t <= l: d = (Vector(b) - Vector(a)).normalized(); return Vector(a) + d * t, d
            t -= l
        return Vector(pts[-1]), d
    while t < total: p, d = where(t); k = t / step * 2.1; n = Vector((-d.z, 0, d.x)); q.append(p + (n * math.cos(k) + Vector((0, 1, 0)) * math.sin(k)) * r * .72); t += .035
    rope(q, r * .42, c, 'shiny')
def ladder(x, z, c, y=2.6):
    for s in (-.28, .28): striped([(x + s, y, z), (x + s, y, z + 3.2)], .07, P['red'])
    for i in range(8): rod((x - .28, y, z + .3 + i * .38), (x + .28, y, z + .3 + i * .38), .05, W_, 'shiny')
    plain(x - .5, x + .5, y - .35, y + .35, z + 2.78, z + 3.03, '#1a1016', 'dark', .001)
house.ladder = ladder

def main(k, n):
    new()
    c = dict(ground=('#b76c30'), boards='boards', floor='#b76c30', part='#b76c30', partly='cookie', trim=W_, roof='#b76c30', roofed='cookie', chimney=P['brick'], bricks='cookie', attic=('#ffe6bf', 'paint'), pane='#ffc860',
        hall=('#a8dcb8', 'paint'), living=('#9fd9cc', 'paint'), kitchen=('#ffe08a', 'paint'), bath=('#a6e0ee', 'paint'), parents=('#ffc2d2', 'paint'), bedroom=('#8fa8ec', 'paint'),
        windows=dict(hall=[(2.2, 3.5, 1.9, 2.6)], living=[(9.6, 11.2, 1.2, 2.45)], bath=[(1.0, 2.0, 4.5, 5.4)], parents=[(9.9, 11.0, 4.3, 5.4)], bedroom=[(15.0, 16.2, 4.2, 5.4)], kitchen=[]))
    shell(c); furnish(P); pig('#ff7fa6')
    wins = [w for l in c['windows'].values() for w in l]
    # the walls are piped: dots, drops and hearts of icing
    for name, col, how in (('living', W_, 0), ('kitchen', W_, 1), ('bath', W_, 1), ('parents', P['red'], 0), ('bedroom', P['yellow'], 0), ('hall', W_, 2), ('attic', '#e8a25a', 1)):
        z, a, b = ROOMS[name]
        for i in range(int((b - a - .3) / .42)):
            for m in range(6):
                x, h = a + .35 + i * .42 + (.21 if m % 2 and how != 2 else 0), z + .42 + m * .42
                if name == 'attic' and (h > 7.9 + .147 * (10 - abs(x - 10) - 1.5) - .25 or h > 6 + min(x, 20 - x) * 1.0 + .1): continue
                if x > b - .2 or any(w[0] - .25 < x < w[1] + .25 and w[2] - .3 < h < w[3] + .25 for w in wins): continue
                ball((x, Y - .005, h), .05 if how == 0 else .035, col, 'icing', (1, .45, 1)) if how != 2 else rod((x, Y - .01, h - .13), (x, Y - .01, h + .13), .024, col, 'icing')
    for i, (x, z, _) in enumerate(CARS): house.car(x, z, i, [P['red'], P['yellow'], P['blue'], P['green']], .45 + (i % 2) * .22)
    man(BURGLAR, .62, P['red'], 'burglar', head=.55, bites=[(7.0, .58, .2), (6.98, .82, .13), (10.08, 2.02, .2), (9.86, 2.12, .13)]); man(KID, .62, P['blue'], 'kid')
    for i in range(16): a, r = R.uniform(0, 6.3), R.uniform(.1, .5); ball((7.0 + math.cos(a) * r, .6, .4 + math.sin(a) * r), R.uniform(.02, .06), '#c67a3a', 'cookie', (1, .8, .7)); ball((10.3 + math.cos(a) * r, .6, 2.0 + math.sin(a) * r), R.uniform(.02, .05), '#c67a3a', 'cookie', (1, .7, .8))
    kit_can = can('#8a5a34', W_, .5, '#e2324a', 'shiny'); lathe((CAN[0] - .1, .5, CAN[1] - .02), (CAN[0] + .1, .5, CAN[1] + .2), [(0, .2), (.5, .255), (1, .26)], P['red'], 'shiny')
    for i in range(5): ball((CAN[0] - .2 - i * .13, .5 + R.uniform(-.1, .1), CAN[1] - .12 - i * i * .05), .1 - i * .013, P['red'], 'shiny')
    (px, pz), (h1, h2) = PIVOT, KID['hands']; rope([(px, .5, pz - .2), (px, .5, pz + .1), (h2[0], .5, h2[1]), (h1[0], .5, h1[1]), (h1[0] - .25, .5, h1[1] - .5), (h1[0] - .35, .5, 3.06), (h1[0] - .7, .4, 3.05)], .03, P['red'], 'shiny'); ball((px, .5, 2.8), .13, P['yellow'], 'gum')
    t, e = Vector((TORCH[0], .5, TORCH[1])), Vector((-.35, 0, .2)); rod(t, t + e, .08, P['yellow'], 'shiny'); lathe(t, t - e * .5, [(0, .08), (1, .15)], P['yellow'], 'shiny'); ball(t - e * .5, .12, '#fff2c0', 'glow')
    box_ = plain(15.5, 16.2, .8, 1.15, 5.15, 5.3, '#8a5a34', 'shiny', .06); plain(15.55, 16.1, .84, 1.11, 5.28, 5.42, P['red'], 'shiny', .05); rope([(15.62, .97, 5.4), (15.66, .97, 5.62), (16.0, .97, 5.62), (16.06, .97, 5.4)], .05, W_, 'icing', True); rope([(15.84, .97, 5.62), (15.84, .97, 5.98)], .03, P['red'], 'shiny')
    ball((9.4, .9, 6.0), .6, '#e08a2a', 'shiny', (1.1, .7, .1)); ball((9.75, .75, 6.0), .4, '#e08a2a', 'shiny', (1.1, .7, .13))
    # the roof: icing that ran and froze, gumdrops, a peppermint at the top
    cols, i = [P['red'], P['yellow'], P['green'], P['blue'], P['pink']], 0
    for (x0, z0), (x1, z1) in zip(ROOF, ROOF[1:]):
        L = math.hypot(x1 - x0, z1 - z0); a = math.atan2(z1 - z0, x1 - x0); m = round(L / .3); up = Vector((-math.sin(a), 0, math.cos(a)))
        rope([Vector((x0, -.38, z0)).lerp(Vector((x1, -.38, z1)), t / 12) + up * .2 for t in range(13)], .14, W_, 'icing')
        for t in range(m): p = Vector((x0, -.44, z0)).lerp(Vector((x1, -.44, z1)), (t + .5) / m); d = R.uniform(.12, .5); rod(p + up * .15, p + Vector((0, 0, -d)), .1, W_, 'icing', .09, R.uniform(.06, .085)); t % 3 == 1 and (ball(p + up * .42 + Vector((0, .12, 0)), .2, cols[i % 5], 'gum', (1, 1, 1.1)))  ; i += t % 3 == 1
        for t in range(10): f = (t + .5) / 10; ball((x0 + (x1 - x0) * f, 1.6, z0 + (z1 - z0) * f + .24), .9, W_, 'snow', (L / 9, 2.1, .2), (0, -a, 0))
    lathe((10, -.5, 9.75), (10, -.3, 9.75), [(0, .5), (.2, .56), (.8, .56), (1, .5)], W_, 'shiny', 40)
    for q in range(6): a0 = q * math.pi / 3; rope([(10 + math.cos(a0 + t * .16) * (.07 + t * .075), -.5, 9.75 + math.sin(a0 + t * .16) * (.07 + t * .075)) for t in range(7)], .065, P['red'], 'shiny', True)
    ball((14.05, 2.05, 10.34), .75, W_, 'snow', (1, 1, .3)); [rod((13.35 + q * .3, 1.34, 10.3), (13.35 + q * .3, 1.34, 10.3 - R.uniform(.2, .55)), .1, W_, 'icing', .09, .07) for q in range(5)]
    for z in (2.9, 5.9): [rod((x * .36 - .05, -.12, z - .02), (x * .36 - .05, -.12, z - R.uniform(.14, .3)), .075, W_, 'icing', .07, .055) for x in range(56)]; rope([(-.1, -.12, z), (20.1, -.12, z)], .085, W_, 'icing')
    # outside: sugar, canes, gumdrop bushes, and a path of sweets
    ball((10, 2, -1.45), 40, W_, 'snow', (1, 1, .022))
    for x, y, r, s in [(-2.4, 3, 2.1, .35), (22.6, 3, 2.2, .35), (-6, 7, 5, .4), (26, 7, 5, .4), (10, 12, 12, .2)]: ball((x, y, -.7), r, W_, 'snow', (1, .7, s))
    for x, s in ((-1.3, 1), (21.3, -1)): cane(x, -.6, -.7, 2.6, P['red'], .15, s)
    for x, y, h in ((-2.6, 1.9, 3.3), (22.6, 2.2, 3.1), (-5, 6, 4), (25, 6, 4.2)): tree(x, y, -.5, h, P['pine'], dots=(P['red'], P['yellow'], W_))
    for q, x in enumerate((-.4, .25, 19.7, 20.35)): ball((x, -1.1, -.5), .36, cols[q], 'gum', (1, 1, 1.05))
    w = words("NOBODY'S HOME", (10, -2.9, .02), 1.45, '#c67a3a', 'cookie', 'LilitaOne.ttf', .17, .04); words("NOBODY'S HOME", (10, -3.13, .02), 1.45, W_, 'icing', 'LilitaOne.ttf', .01, .012).data.offset = -.035
    sheet(Polygon([(.2, -.8), (2.8, -.8), (2.8, .6), (.2, .6)]).buffer(.12), -2.9, -2.6, '#c67a3a', 'cookie', .07); piped([(.22, -2.94, -.5), (2.78, -2.94, -.5), (2.78, -2.94, .58), (.22, -2.94, .58)], .035); words('0:38', (1.5, -2.95, .03), 1.02, W_, 'icing', 'LilitaOne.ttf', .02, .03)
    for i in range(5):   # five of them, two without a head
        x = 17.0 + i * .74; j = dict(hip=(x, -.3), chest=(x, .0), head=(x, .36), elbows=[(x - .2, .03), (x + .2, .03)], hands=[(x - .3, .1), (x + .3, .1)], knees=[(x - .1, -.5), (x + .1, -.5)], feet=[(x - .15, -.74), (x + .15, -.74)], tilt=0); s = outline(j, .48, .235, [(x + .04, .47, .2), (x - .17, .3, .15), (x + .22, .28, .14)] if i > 2 else ()); sheet(s, -2.9, -2.76, '#c67a3a', 'dough', .04)
        if i < 3: [ball((x + e, -2.92, .4), .035, '#2a130a', 'shiny') for e in (-.08, .08)]; rope([(x - .09, -2.92, .29), (x, -2.93, .25), (x + .09, -2.92, .29)], .016, W_, 'icing', True)
        [ball((x, -2.92, -.1 - b * .17), .04, P['red'], 'gum') for b in range(2)]
    for x, y, z, p, h in ((3.2, .9, 2.5, 60, '#fff0d8'), (9.0, .3, 2.5, 150, '#fff0dc'), (16.9, .9, 2.55, 70, '#fff0d8'), (7.5, 2.6, .5, 40, '#ff8a3a'), (2.5, .9, 5.5, 50, '#fff0e0'), (9, .8, 5.5, 110, '#fff0e0'), (16.8, .8, 5.4, 60, '#fff0e0'), (5.2, .5, 8.0, 90, '#fff0d0'), (13, .8, 8.2, 80, '#fff0d0')): light('POINT', (x, y, z), p, h, shadow_soft_size=.3)
    light('AREA', (-14, -18, 22), 9000, '#fff1e2', (10, 0, 3), size=8); light('AREA', (34, -10, 12), 3000, '#ff9ac0', (12, 0, 3), size=10); light('AREA', (10, 30, 20), 5000, '#8fd0ff', (10, 0, 6), size=14)
    s = bpy.context.scene.world.node_tree; N, L = s.nodes, s.links; g = N.new('ShaderNodeTexCoord'); q = N.new('ShaderNodeSeparateXYZ'); r = N.new('ShaderNodeValToRGB'); L.new(g.outputs['Window'], q.inputs[0]); L.new(q.outputs[1], r.inputs[0]); e = r.color_ramp.elements; e[0].position = .25; e[0].color = (*lin('#ff9db4'), 1); e[1].position = 1; e[1].color = (*lin('#2fa7bd'), 1); L.new(r.outputs[0], N['Background'].inputs[0]); N['Background'].inputs[1].default_value = .75
    for i in range(170): x, y, z = R.uniform(-8, 28), R.uniform(-8, 12), R.uniform(0, 14); ball((x, y, z), R.uniform(.03, .065), '#ffffff', 'icing') if not (-1 < x < 21 and y > -1 and z < 10) else None
    camera((10, -33, 9.0), (10, 0, 4.25), 46.5, .5, 33.6); render('2-gingerbread', k, n, .1, 'AgX - Medium High Contrast')
if __name__ == '__main__': main(float(sys.argv[1]) if len(sys.argv) > 1 else 1, int(sys.argv[2]) if len(sys.argv) > 2 else 96)
