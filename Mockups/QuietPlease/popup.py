"""python popup.py cut | book [size .5] [samples 24]: the same moment as a pop-up book. cut draws every piece of card (and the icons), book stands them up and photographs them."""
import json
from looks import *
from press import exr, line_art, srgb, lum
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from scipy import ndimage as nd
_setup = S.setup
def deep(*a): s = _setup(*a); s.cycles.transparent_max_bounces = 60; return s  # cards behind cards
S.setup = deep
CUT = os.path.join(OUT, 'cut'); os.makedirs(CUT, exist_ok=True)
F = lambda n, s: ImageFont.truetype(os.path.join(HERE, 'fonts', n + '.ttf'), s)


def cards():
    """What gets drawn: {name: (model, pixels a metre)}, seen from -y."""
    l = Library.__new__(Library); got = {}; l.r = random.Random(2)
    def catch(part, m=None, name='o'): got.setdefault(name, []).append(part if m is None else part.at(np.asarray(m)))
    l.add = catch; l.mats = None
    l.__init__(None, walls=False, floor=None, rings=None, big=1.0); kid = lambda n, z: got[n][0].at(rot('z', z))
    boy = dict(base='Hoodie', legs='#33405e', extra='#f6efdf')
    return {'full': (thing('bookcase_full'), 220), 'messy': (thing('bookcase_messy'), 220), 'her': (librarian(dress='#3a3350', knit='#8a2f4a', skin='#ead9bd', hair='#c9c4c0').at(rot('z', 34)), 260),
            'you': (human(dict(boy, coat='#2f8fe0', hair='#5a3520', skin='#f0bf95'), 'crouch').at(rot('z', 152)), 330), 'rival': (human(dict(boy, coat='#e5432f', hair='#2a1c18', skin='#b57a50'), 'caught').at(rot('z', 150)), 330),
            'cart': (join([p.at(move(1.25, -1.2, 0)) for p in got['cart'] + got['cartbooks']]), 300), 'clock': (thing('decor_clock_grandfather'), 220), 'globe': (thing('decor_globe'), 500), 'ladder': (thing('decor_ladder').at(rot('z', 28)), 200), 'chandelier': (thing('lamp_chandelier'), 300),
            'chair': (thing('chair_wood').at(rot('z', 130)), 260), 'table': (join([thing('table_dining')] + [got['lamp'][0].at(move(-3.75, -3.0, 0)).at(rot('z', -62)).at(move(.1, 0, 0)), thing('decor_books_stack').at(move(.6, 0, .76) @ size(1.3))]).at(rot('z', 12) @ rot('x', 8)), 260), 'bust': (thing('statue_bust'), 220), 'bell': (tinted(thing('perc_hand_bell'), '#e8862a').at(rot('y', 28)), 1500),
            'alarm': (thing('device_clock_alarm').at(rot('z', 20) @ rot('x', 10)), 1900), 'stapler': (thing('desk_item_stapler').at(rot('z', 52) @ rot('x', 22)), 1900), 'plane': (thing('desk_item_paper_plane').at(rot('z', 120) @ rot('x', 30)), 1500), 'book': (thing('book_blue').at(rot('z', 30) @ rot('x', 48)), 1500)}


def cut(k=1, n=6):
    done = {}
    for name, (p, px) in cards().items():
        s = new(); s.render.film_transparent = True; lo, hi = p.v.min(0), p.v.max(0); w, h = hi[0] - lo[0], hi[2] - lo[2]; pad = 30 / px; W, H = [int((v + 2 * pad) * px) * 2 for v in (w, h)]
        put(mesh(p, [material(glow=.6), material('c')]), None, name); sky('#ffffff', .75); light('SUN', (0, 0, 9), 2.2, '#ffffff', (5, 7, 0), angle=.02); cx, cz = (lo[0] + hi[0]) / 2, (lo[2] + hi[2]) / 2; camera((cx, lo[1] - 20, cz), (cx, 0, cz), ortho=W / 2 / px if W >= H else W / 2 / px, res=(W, H)); S.passes('cut', 1, n); e = exr('cut')
        al, li, a, outer, inner, _ = line_art(e, None, 1, None); sh = np.clip(lum(li) / np.maximum(lum(al), .04), 0, 1.3); tone = np.where(sh < .62, .66, np.where(sh < .92, .88, 1.06))[..., None]; c = al * tone; c = np.where((tone < .7), c * np.array([.92, .9, 1.12]), c); c = .05 + .95 * (c * .86 + .14 * rgb('#f5d9a8')); g = lum(c)[..., None]; c = np.clip(g + (c - g) * 1.18, 0, 1)
        ink = nd.binary_dilation(inner, iterations=1); c[ink] = c[ink] * .35 + rgb('#2b1a2a') * .5; out = nd.distance_transform_edt(~a); white = np.clip(22 - out, 0, 1); c = np.where(a[..., None], c, np.where((out < 3.5)[..., None], rgb('#2b1a2a'), rgb('#f7efdd')))
        im = Image.fromarray((np.dstack([np.clip(c, 0, 1), np.where(a, 1, white)]) * 255).astype(np.uint8)).resize((W // 2, H // 2), Image.LANCZOS); im.save(os.path.join(CUT, name + '.png')); done[name] = [W / 2 / px, H / 2 / px, float(-lo[2] + pad)]; print(name, im.size, flush=True)
    json.dump(done, open(os.path.join(CUT, 'sizes.json'), 'w'))


def paper(img=None, c='#f7efdd', lit=0.0, rough=.85, grain=.25):
    m = bpy.data.materials.new('paper'); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; p = N['Principled BSDF']; p.inputs['Roughness'].default_value = rough; p.inputs['Base Color'].default_value = (*lin(rgb(c)), 1); p.inputs['Specular IOR Level'].default_value = .2
    if img:
        t = N.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(img, check_existing=True); L.new(t.outputs[0], p.inputs['Base Color']); L.new(t.outputs[1], p.inputs['Alpha'])
        if lit: L.new(t.outputs[0], p.inputs['Emission Color']); p.inputs['Emission Strength'].default_value = lit
    n = N.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = 9; n.inputs['Detail'].default_value = 6; b = N.new('ShaderNodeBump'); b.inputs['Strength'].default_value = grain; b.inputs['Distance'].default_value = .03; g = N.new('ShaderNodeNewGeometry'); L.new(g.outputs['Position'], n.inputs['Vector']); L.new(n.outputs[0], b.inputs['Height']); L.new(b.outputs[0], p.inputs['Normal']); return m

def sheet(V, mat, m=None, name='card', uv=((0, 0), (1, 0), (1, 1), (0, 1))):
    me = bpy.data.meshes.new(name); me.from_pydata(V, [], [(0, 1, 2, 3)]); u = me.uv_layers.new(); [setattr(u.data[i], 'uv', q) for i, q in enumerate(uv)]; me.materials.append(mat); return put(me, m, name)

def blank(name):
    """The same outline with nothing printed on it: the card's thickness."""
    f = os.path.join(CUT, name + '_blank.png')
    a = np.asarray(Image.open(os.path.join(CUT, name + '.png')).convert('RGBA')).copy(); a[..., :3] = (222, 208, 184); Image.fromarray(a).save(f); return f

def card(name, at, tall=1.0, yaw=0, lean=-4, flip=False, sizes={}):
    if not sizes: sizes.update(json.load(open(os.path.join(CUT, 'sizes.json'))))
    w, h, foot = [v * tall for v in sizes[name]]; z = -foot + .0; M = move(*at) @ rot('z', yaw) @ rot('x', lean); uv = ((0, 0), (1, 0), (1, 1), (0, 1)) if not flip else ((1, 0), (0, 0), (0, 1), (1, 1)); q = paper(blank(name)); f = paper(os.path.join(CUT, name + '.png'))
    for i in range(5): sheet([(-w / 2, .012 * i, z), (w / 2, .012 * i, z), (w / 2, .012 * i, z + h), (-w / 2, .012 * i, z + h)], f if i == 0 else q, M, name, uv)
    return M

def folded(name, at, w, h, d, yaw, side='#7b4a2c'):
    """A shelf folded out of one piece of card."""
    im = Image.open(os.path.join(CUT, name + '.png')).convert('RGBA'); b = 32; im = im.crop((b, b, im.width - b, im.height - b)); f = os.path.join(CUT, name + '_face.png'); Image.alpha_composite(Image.new('RGBA', im.size, '#4a2d1c'), im).save(f); M = move(*at) @ rot('z', yaw); x = w / 2
    sheet([(-x, 0, 0), (x, 0, 0), (x, 0, h), (-x, 0, h)], paper(f), M); s = paper(c=side); [sheet(v, s, M) for v in ([(-x, d, 0), (-x, 0, 0), (-x, 0, h), (-x, d, h)], [(x, 0, 0), (x, d, 0), (x, d, h), (x, 0, h)], [(-x, 0, h), (x, 0, h), (x, d, h), (-x, d, h)])]
    e = paper(c='#f7efdd'); t = .035; put(mesh(join([B(-x - t, -x + t, -.02, .0, 0, h, '#f7efdd'), B(x - t, x + t, -.02, 0, 0, h, '#f7efdd'), B(-x, x, -.02, 0, h - t, h + t, '#f7efdd')]), [e]), M)


def wall():
    """The back of the scene: upper shelves, and three windows cut right through."""
    px = 150; W, H = int(12.4 * px), int(6.6 * px); im = Image.new('RGB', (W, H), '#4b3158'); d = ImageDraw.Draw(im); r = random.Random(3)
    for x in range(0, W, 62):
        for y in range(0, H, 62): d.polygon([(x + 31, y + 12), (x + 40, y + 31), (x + 31, y + 50), (x + 22, y + 31)], fill='#573a66')
    a = Image.new('L', (W, H), 0); q = ImageDraw.Draw(a); q.rectangle((0, 190, W, H), fill=255); q.ellipse((W * .18, 0, W * .82, 700), fill=255)
    c = Image.open(os.path.join(CUT, 'full.png')).convert('RGBA'); c = c.crop((32, 32, c.width - 32, c.height - 32)).resize((250, 330))
    for x in list(range(20, 560, 262)) + list(range(W - 20 - 250, W - 560, -262)): im.paste(c, (x, 300), c); im.paste(c, (x, 656), c); d.rectangle((x - 20, 632, x + 262, 656), fill='#8a5a34'); d.rectangle((x - 20, 282, x + 262, 300), fill='#8a5a34')
    for cx in (W // 2 - 250, W // 2, W // 2 + 250):
        w, top, low = 86, 250 if cx != W // 2 else 150, 800
        for g, col, to in ((16, '#f0c66a', d), (0, '#1c2b55', d), (0, 0, q)): to.rectangle((cx - w - g, top + w, cx + w + g, low + g), fill=col); to.pieslice((cx - w - g, top - g, cx + w + g, top + 2 * w + g), 180, 360, fill=col)
        for x in (cx - 30, cx + 30): q.line((x, top, x, low), fill=255, width=9); d.line((x, top, x, low), fill='#f0c66a', width=9)
        for y in range(top + w, low, 90): q.line((cx - w, y, cx + w, y), fill=255, width=9); d.line((cx - w, y, cx + w, y), fill='#f0c66a', width=9)
    ed = nd.distance_transform_edt(np.asarray(a) > 128); z = np.asarray(im).copy(); z[ed < 7] = (247, 239, 221); f = os.path.join(CUT, 'wall.png'); Image.fromarray(np.dstack([z, np.asarray(a)])).save(f); return f

NEAR = 5.6  # how deep the near page is
def pages():
    """Both pages, the near one with the rules and the score on it."""
    px = 130; W, out = 14 * px, []
    for near in (0, 1):
        H = int((NEAR if near else 7) * px)
        im = Image.new('RGB', (W, H), '#f4e9cf'); d = ImageDraw.Draw(im); r = random.Random(near); m = 60; low = H - (300 if near else m) ; x = m
        d.rectangle((m, 0 if near else m, W - m, low if near else H), fill='#b98650'); y = 0 if near else m
        while y < (low if near else H):
            x = m - r.randrange(200)
            while x < W - m: w = 260; v = r.randrange(-9, 10); d.rectangle((max(x, m), y, min(x + w, W - m), min(y + 42, low if near else H)), fill=(184 + v, 134 + v, 82 + v), outline='#8f6238', width=2); x += w
            y += 42
        cx = W // 2; d.rectangle((cx - 190, 0 if near else m, cx + 190, low if near else H), fill='#a23b3f'); [d.rectangle((cx + s * 168 - 5, 0 if near else m, cx + s * 168 + 5, low if near else H), fill='#f0c66a') for s in (-1, 1)]; d.rectangle((m, 0 if near else m, W - m, low if near else H), outline='#2b1a2a', width=5)
        if near:
            b, t = '#2b1a2a', F('LondrinaSolid-Regular', 52); d.text((cx, low + 34), 'She can’t see you.', b, F('LondrinaSolid-Black', 92), 'ma'); d.text((cx, low + 136), 'She can hear you.', '#a23b3f', F('LondrinaSolid-Black', 92), 'ma')
            for x0, who, col, k in ((m + 8, 'YOU', '#2f7fc8', 2), (W - m - 430, 'RIVAL', '#d83a2a', 1)):
                d.text((x0, low + 30), who, col, F('LondrinaSolid-Black', 84))
                for i in range(4): x = x0 + i * 92; d.rounded_rectangle((x, low + 136, x + 72, low + 230), 8, fill=col if i < k else '#f4e9cf', outline=b, width=6); d.line((x + 16, low + 136, x + 16, low + 230), fill=b, width=5)
        f = os.path.join(CUT, f'page{near}.png'); im.save(f); out.append(f)
    return out

def leaf(f, near):
    """A page that lifts towards the fold."""
    n = 24; s = -1 if near else 1; V, Q = [], []; D = NEAR if near else 7; ys = np.linspace(0, D, n)
    for y in ys: z = .30 * (1 - math.exp(-y * 2.2)) + .12 * math.sin(y / D * math.pi) - .30; V += [(-7, s * y, z), (7, s * y, z)]
    for i in range(n - 1): a = (i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2); Q.append(a if s > 0 else a[::-1])
    me = bpy.data.meshes.new('leaf'); me.from_pydata(V, [], Q); u = me.uv_layers.new()
    for l in me.loops: v = V[l.vertex_index]; u.data[l.index].uv = ((v[0] + 7) / 14, 1 - abs(v[1]) / D if near else abs(v[1]) / D)
    me.materials.append(paper(f)); put(me, None, 'leaf')

def book(k, n):
    s = new(); sky('#27305a', .35); mats = [material(glow=2), material('c')]; P = pages(); leaf(P[1], True); leaf(P[0], False)
    put(mesh(join([B(-7.05 - i % 2 * .03, 7.05 + i % 3 * .02, -NEAR - .03 - i % 3 * .02, 7.03, -.45 - i * .05, -.415 - i * .05, '#e6d8b8' if i % 2 else '#f4e9cf') for i in range(8)] + [B(-7.45, 7.45, -NEAR - .4, 7.4, -1.0, -.84, '#7a2230')]), mats)); wood = np.array(rgb('#3d2418')); r = random.Random(5); put(mesh(join([B(-40, 40, y * 2.4 - 20, y * 2.4 - 17.62, -1.2, -1.0, wood * r.uniform(.8, 1.15), (.35, 0, 0, 0)) for y in range(24)]), mats))
    sheet([(-6.2, 6.3, 0), (6.2, 6.3, 0), (6.2, 6.5, 6.6), (-6.2, 6.5, 6.6)], paper(wall()), None, 'wall')
    sheet([(-3.2, 7.2, .5), (3.2, 7.2, .5), (3.2, 7.2, 6.3), (-3.2, 7.2, 6.3)], (lambda m: (setattr(m.node_tree.nodes['Principled BSDF'].inputs['Emission Strength'], 'default_value', 1.5), setattr(m.node_tree.nodes['Principled BSDF'].inputs['Emission Color'], 'default_value', (*lin(rgb('#7fb0ff')), 1)), m)[-1])(paper(c='#7fb0ff')), None, 'night')
    for x, y, a, nme, h in ((-5.3, 4.6, 38, 'full', 3.5), (-6.0, 2.0, 62, 'messy', 3.2), (5.5, 4.5, -38, 'messy', 3.5), (6.1, 1.9, -62, 'full', 3.2), (3.3, 4.0, -4, 'full', 2.75)): folded(nme, (x, y, .05), h * .76, h, .42, a)
    card('clock', (-2.5, 5.6, .05), 1.35, 6); card('globe', (-3.6, 2.9, .05), 3.0, 12); card('ladder', (-4.9, .9, .05), 1.35, 20); card('bust', (2.0, 5.5, .05), 1.1); her = card('her', (-.55, 1.5, .05), 1.4, 0, -3); card('rival', (3.35, 2.3, .05), 1.4, -6); card('chair', (3.5, -.7, .05), 1.25, -14); card('table', (4.75, -.15, .05), 1.35, -12); card('cart', (-4.0, -1.7, .05), 1.45, 14); card('you', (-2.35, -2.35, .05), 1.4, 6)
    gold = '#ffc62e'
    for i, q in enumerate((.55, 1.0, 1.5)): put(mesh(join([ring(q, .16, gold, 0).at(size(1, 1, 1)), ring(q + .02, .24, '#f7efdd', -.02)]), [paper(c=gold, rough=.6), paper()]), move(1.45, -.45, .12 + i * .10) @ rot('x', 5 - i * 3) @ rot('y', -4 + i * 4), 'ring')
    for o in s.objects:
        if o.name.startswith('ring'):
            m0, m1 = o.data.materials; o.data.polygons.foreach_set('material_index', [0 if i < len(o.data.polygons) // 2 else 1 for i in range(len(o.data.polygons))])
    card('bell', (1.5, -1.0, .35 + 4.6 * json.load(open(os.path.join(CUT, 'sizes.json')))['bell'][2]), 4.6, -6)
    fnt = bpy.data.fonts.load(os.path.join(HERE, 'fonts/LondrinaSolid-Black.ttf'))  # the noise, on paper springs
    for i, (ch, x, z, t) in enumerate((('D', .62, 1.18, 14), ('I', 1.02, 1.40, 6), ('N', 1.44, 1.48, -2), ('G', 1.98, 1.36, -9), ('!', 2.38, 1.12, -18))):
        im = Image.new('RGBA', (260, 300), (247, 239, 221, 0)); ImageDraw.Draw(im).text((130, 150), ch, gold, F('LondrinaSolid-Black', 210), 'mm', stroke_width=16, stroke_fill='#f7efdd'); f = os.path.join(CUT, f'ding{i}.png'); im.save(f); w, hh = .5, 1.15; q = paper(f)
        for dy in range(4): sheet([(-w, dy * .012, 0), (w, dy * .012, 0), (w, dy * .012, hh), (-w, dy * .012, hh)], q, move(x + .1, -.7, z - .22) @ rot('y', -t) @ rot('x', -5), 'ding')
        h = [(x + .05 * math.cos(a), -.6 + .05 * math.sin(a), .15 + (z - .1) * a / 44) for a in np.linspace(0, 44, 90)]; put(mesh(tube(h, [.012] * 90, '#f7efdd', 5, 2), mats))
    for i, (nme, x, q, lab) in enumerate((('alarm', -2.2, 4.4, 'THROW'), ('stapler', 0, 4.6, 'THROW'), ('plane', 2.2, 3.6, 'THROW'))):  # tabs to pull
        put(mesh(B(x - .82, x + .82, -NEAR - 1.72, -NEAR, -.44, -.40, '#f0c66a', (.8, 0, 0, 0)), mats)); w, h, _ = json.load(open(os.path.join(CUT, 'sizes.json')))[nme]; z = .95 / max(w, h); sheet([(x - w * z / 2, -NEAR - .92 - h * z / 2, -.39), (x + w * z / 2, -NEAR - .92 - h * z / 2, -.39), (x + w * z / 2, -NEAR - .92 + h * z / 2, -.39), (x - w * z / 2, -NEAR - .92 + h * z / 2, -.39)], paper(os.path.join(CUT, nme + '.png')))
        c = bpy.data.curves.new('k', 'FONT'); c.body = str(i + 1); c.font = fnt; c.size = .42; c.align_x = 'CENTER'; c.materials.append(paper(c='#2b1a2a')); put(c, move(x - .62, -NEAR - .5, -.385))
    light('AREA', (-7, -6, 13), 1500, '#ffd9a2', (0, 1, 1), size=2.2); light('AREA', (9, 3, 9), 260, '#8fb0ff', (0, 1, 1), size=4); light('AREA', (0, 9, 5), 700, '#7fa8ff', (0, 0, 0), size=4); light('POINT', (4.55, -.75, 1.9), 28, '#ffdc8a', shadow_soft_size=.1); light('POINT', (1.5, -2.2, 1.3), 9, '#ffd060', shadow_soft_size=.2)
    c = camera((.0, -18.7, 11.9), (.0, -1.3, .45), 47.5); c.data.dof.use_dof = True; c.data.dof.focus_distance = 19.0; c.data.dof.aperture_fstop = .2; S.render('popup', k, n)

if __name__ == '__main__': cut() if sys.argv[1] == 'cut' else book(float(sys.argv[2]) if len(sys.argv) > 2 else .5, int(sys.argv[3]) if len(sys.argv) > 3 else 24)
