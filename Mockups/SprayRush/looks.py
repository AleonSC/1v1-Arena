"""`Now`, the game as it was, and `Blacklight`, the look it got."""
from hud import *
from scipy import ndimage as nd

INK = '#1b1036'
to_srgb = lambda x: np.where(x <= .0031308, x * 12.92, 1.055 * np.clip(x, .0031308, None) ** (1 / 2.4) - .055)
image = lambda a: Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8))
mix = lambda a, b, t: a + (np.asarray(b, np.float32) - a) * (t[..., None] if isinstance(t, np.ndarray) else t)
bits = lambda a: (np.clip(a, 0, 255)).astype(np.uint8)
none = np.zeros((T, T, 3), np.uint8)


class Now(Look):
    def town(self, fs, name): build(fs, self, name, self.bevel, self.inset)

    def key(self, f): return super().key(f) + (f['halo'],)
    def tile(self, q): return super().tile(q[:7])

    def world(self, city, m):
        super().world(city, m); haze = simple('sea', '#d9e2ec', 1); r = random.Random(4); o = cube((1700, 1700, 1), haze, Matrix.Translation((21, 21, -.6)), 0)
        for i in range(46): a, d = i * 2.399963, 200 * math.sqrt((i + .5) / 46); s = r.uniform(14, 24) + d * .25; ball((s / 2, s * .42, 1.2 + d * .025), haze, Matrix.Translation((21 + math.cos(a) * d, 21 + math.sin(a) * d, -.6)))
        self.towers(simple('far', (.8, .81, .83), 1), r)

    def towers(self, mat, r, near=75, far=170, n=30, **k):
        for i in range(n):
            a, d, h, w = (i + r.uniform(-.35, .35)) * 2 * math.pi / n, r.uniform(near, far), r.uniform(10, 46), r.uniform(8, 16); at = Matrix.Translation((21 + math.cos(a) * d, 21 + math.sin(a) * d, h / 2 - 1)); m = mat(i) if callable(mat) else mat; cube((w, w, h), m, at, 0, **k)
            if i % 2 == 0: cube((w * .55, w * .55, 4), m, at @ Matrix.Translation((0, 0, h / 2 + 2)), 0, **k)

    def light(self, path, scale, samples):
        ch = shoot(path + '.exr', scale, samples); return pick(ch, 'Combined.R', 'Combined.G', 'Combined.B').copy(), pick(ch, 'Depth.Z')

    def render(self, path, scale, samples):
        c, z = self.light(path, scale, samples); f = 1 - np.exp(-np.clip(z, 0, 400) * .0045); return image(to_srgb(mix(c, lin((.72, .83, .93)), f * (z < 1e4))))

    def hud(self, im, score, me, theirs): pass
    def jet(self, im): pass

    def onscreen(self, im, p):
        q = self.eye.inverted() @ V(p); f = im.height / 2 / math.tan(math.radians(40)); return im.width / 2 + q.x / q.y * f, im.height / 2 - q.z / q.y * f


CLOCK = dict(roof=31, wall=18)


def aim(im, s, colour, edge):
    cx, cy = im.width / 2, im.height / 2
    def ring(d, o):
        z = s * o; x, y = cx * o, cy * o
        for r, w, c in ((22, 9, edge), (20.2, 4.6, colour)): d.ellipse([x - r * z, y - r * z, x + r * z, y + r * z], outline=c, width=int(w * z))
        for r, c in ((6, edge), (3.8, colour)): d.ellipse([x - r * z, y - r * z, x + r * z, y + r * z], fill=c)
    smoothed(im, ring)


def glowing(name, ims, strength, rough=.8):
    """Colour from the first picture; the second says how much it shines by itself (red) and how high it stands (green)."""
    m, t, b = material(name); n, l = t.nodes, t.links; a, e = n.new('ShaderNodeTexImage'), n.new('ShaderNodeTexImage'); a.image, e.image = ims; s = n.new('ShaderNodeSeparateColor'); l.new(e.outputs[0], s.inputs[0]); l.new(a.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = rough
    if strength: q = n.new('ShaderNodeMath'); q.operation = 'MULTIPLY'; q.inputs[1].default_value = strength; l.new(s.outputs[0], q.inputs[0]); l.new(q.outputs[0], b.inputs['Emission Strength']); l.new(a.outputs[0], b.inputs['Emission Color'])
    p = n.new('ShaderNodeBump'); p.inputs['Strength'].default_value = .6; p.inputs['Distance'].default_value = .03; l.new(s.outputs[1], p.inputs['Height']); l.new(p.outputs[0], b.inputs['Normal']); return m, t, b, s


def bloom(c, sizes, amounts):
    out = c.copy(); h, w = c.shape[:2]
    for s, a in zip(sizes, amounts):
        k = max(1, int(s * w / 1920 / 3)); small = np.stack([nd.zoom(nd.uniform_filter(c[..., i], k)[::k, ::k], 1, order=1) for i in range(3)], -1); small = nd.gaussian_filter(small, (s * w / 1920 / k,) * 2 + (0,)); yy, xx = np.mgrid[0:h, 0:w].astype(np.float32) / k
        out += a * np.stack([nd.map_coordinates(small[..., i], (yy, xx), order=1, mode='nearest') for i in range(3)], -1)
    return out


def haloed(halo, var, wide=.30, power=1.4):
    """Mist that has drifted over from next door: how much, and whose."""
    a, who = np.zeros((T, T), np.float32), np.full((T, T), -1)
    for i, h in enumerate(halo):
        if h < 0: continue
        d = (XX, 1 - XX, UP, 1 - UP)[i]; q = np.clip(1 - d / wide, 0, 1) ** power; who = np.where(q > a, h, who); a = np.maximum(a, q)
    return a, who


def solid_of(kind):
    """A small ball or a cube, as corners and triangles."""
    bm = bmesh.new()
    if kind == 'ball': bmesh.ops.create_icosphere(bm, subdivisions=1, radius=1)
    else: bmesh.ops.create_cube(bm, size=1)
    bmesh.ops.triangulate(bm, faces=bm.faces[:]); out = np.array([v.co[:] for v in bm.verts], np.float32), np.array([[v.index for v in f.verts] for f in bm.faces], np.int32); bm.free(); return out


BALL, BLOCK = solid_of('ball'), solid_of('cube')


def mist(look, im, colour, a, glow=None):
    """What comes out of the can: a soft cone, denser near the nozzle, with loose drops."""
    x0, y0 = look.onscreen(im, look.nozzle); w, h = im.size; x1, y1 = w / 2, h / 2; s = w / 1920; l = math.hypot(x1 - x0, y1 - y0); yy, xx = np.mgrid[0:h, 0:w].astype(np.float32); dx, dy = (x1 - x0) / l, (y1 - y0) / l; t = ((xx - x0) * dx + (yy - y0) * dy) / l; o = np.abs(-(xx - x0) * dy + (yy - y0) * dx); wide = (2.5 + 30 * np.clip(t, 0, 1)) * s
    n = np.asarray(Image.fromarray(cloud(8, 40, 512, 3)).resize((w, h), Image.BICUBIC)); m = np.exp(-(o / wide) ** 2 * 1.6) * smooth(-.005, .02, t) * (1 - smooth(.94, 1.04, t)) * (1 - .55 * np.clip(t, 0, 1)) * (1 + .35 * n) * a; r = np.random.default_rng(3); k = 260; q = r.uniform(.05, 1, k); off = r.normal(0, 1, k) * (4 + 26 * q) * s
    drop = Image.new('L', (w * 2, h * 2)); d = ImageDraw.Draw(drop)
    for u, v, z in zip(q, off, r.uniform(.8, 2.6, k)): x, y = x0 + dx * l * u - dy * v, y0 + dy * l * u + dx * v; d.ellipse([(x - z * s) * 2, (y - z * s) * 2, (x + z * s) * 2, (y + z * s) * 2], fill=255)
    m = np.clip(np.maximum(m, np.asarray(drop.resize((w, h), Image.LANCZOS), np.float32) / 255 * a * 1.2), 0, 1); base = np.asarray(im.convert('RGB'), np.float32); out = mix(base, rgb(colour), m) if glow is None else 255 - (255 - base) * (1 - m[..., None] * rgb(glow) / 255); im.paste(Image.fromarray(bits(out)))


class Blacklight(Now):
    """Midnight. The town is nearly black, and paint is the only light: whoever paints a roof lights it up in their colour."""
    name, paint, bevel, inset, pieces = 'blacklight', ('#ff2a30', '#1668ff'), .02, .002, False
    CORE = ('#ff9a5c', '#6ff0ff')
    EDGE, LIT, STONE = '#9a4dff', ('#a56cff', '#5a30b0'), {CONCRETE: '#4a4668', PLASTER: '#5a5680', BRICK: '#51456c', WINDOW: '#5a5680', WOOD: '#5a4a62', METAL: '#4d5878', TRIM: '#2c2944', LEAVES: '#2f4a52', PAD: '#c8ff2a'}
    FOV, FOG, HAZE = 80, .010, (.050, .022, .125)  # how wide the camera sees; how thick the air is, and its colour

    def moon(self): return dict(roof=(99, 25), wall=(36, 30))[self.moment]
    def more(self, block, side, kind, var, c, e, h): return c, e, h

    def key(self, f): return (f['block'], f['kind'], f['who'], f['mask'] if f['who'] >= 0 else 0, f['over'] if f['kind'] == 'side' else -1, f['var'], f['halo'], f['piece'], f['rim'] if f['block'] == TRIM and f['kind'] == 'top' and f['who'] < 0 else 15)

    def tile(self, q):
        block, kind, who, mask, over, var, halo, piece, rim = q; side = kind == 'side'; g = cloud(var + 20, 64)
        base = self.STONE[block]
        c = np.ones((T, T, 3), np.float32) * rgb(base); c *= (1 + g * .07 + cloud(var, 5, T, 3) * .16)[..., None]; e = np.zeros((T, T), np.float32); h = np.full((T, T), .5, np.float32)
        def lines(fn, colour, a=1.0, shine=None):
            nonlocal c, e; k = np.asarray(drawn(fn), np.float32) / 255 * a; c = mix(c, rgb(colour) if isinstance(colour, str) else colour, k)
            if shine is not None: e = e * (1 - k) + shine * k
        if block == BRICK and side: m = (((UP * 5) % 1 < .12) | (((XX * 2.5 + (np.floor(UP * 5) % 2) * .5) % 1) < .06)); c[m] *= .7; h[m] -= .3
        if block == WOOD: m = (UP * 3) % 1 < .07; c[m] *= .5; h[m] -= .4
        if block == METAL and side: r = np.sin(XX * 16 * math.pi); h += r * .35; c *= (1 + r * .1)[..., None]
        if block == LEAVES: r = cloud(var, 9, T, 2); c *= (1 + r * .6)[..., None]; h += r * .5
        if block == WINDOW and side:
            lines(lambda d, im, o: d.rectangle([.14 * T * o, .12 * T * o, .86 * T * o, .86 * T * o], fill=255), '#1d1a30'); on = var == 1; lines(lambda d, im, o: d.rectangle([.18 * T * o, .16 * T * o, .82 * T * o, .82 * T * o], fill=255), self.LIT[0] if on else '#141a38', 1, .13 if on else 0)
            if on: lines(lambda d, im, o: d.rectangle([.18 * T * o, .16 * T * o, (.34 + .1 * (var % 2)) * T * o, .82 * T * o], fill=255), self.LIT[1], 1, .04)
            lines(lambda d, im, o: (d.rectangle([.485 * T * o, .16 * T * o, .515 * T * o, .82 * T * o], fill=255), d.rectangle([.18 * T * o, .47 * T * o, .82 * T * o, .50 * T * o], fill=255)), '#1d1a30', 1, 0)
        if block == PAD and kind == 'top': e += .55; lines(lambda d, im, o: [d.polygon([(p[0] * T * o, (p[1] + k) * T * o) for p in ((.2, .55), (.5, .28), (.8, .55), (.8, .72), (.5, .45), (.2, .72))], fill=255) for k in (-.18, .16)], '#101408', 1, 0)
        if block == TRIM and kind == 'top':  # a thin violet tube along the edge of the roof
            for i, d in enumerate((XX, 1 - XX, UP, 1 - UP)):
                if rim >> i & 1 and rim != 15: k = 1 - smooth(.012, .022, np.abs(d - .10)); c = mix(c, rgb(self.EDGE), k); e = np.maximum(e, k * .42)
        c, e, h = self.more(block, side, kind, var, c, e, h)
        def shine(who, a, hot):
            """Fluorescent paint: how much of it there is, and how thick."""
            nonlocal c, e; c = mix(c, mix(np.ones((T, T, 3), np.float32) * rgb(self.paint[who]), rgb(self.CORE[who]), hot), np.clip(a * 1.6, 0, 1)); e = np.maximum(e * (1 - a), a * (.24 + .76 * hot))
        a, near = haloed(halo, var, .42, 1.7); dots = np.zeros((T, T), np.float32)
        if a.max() > 0:
            rr = random.Random(var * 9 + sum(3 ** i * (v + 1) for i, v in enumerate(halo))); pts = [(rr.random(), rr.random(), rr.uniform(.003, .013)) for _ in range(150)]; dots = np.asarray(drawn(lambda d, im, o: [d.ellipse([(x - s) * T * o, (y - s) * T * o, (x + s) * T * o, (y + s) * T * o], fill=255) for x, y, s in pts]), np.float32) / 255 * (a > .10 + .5 * np.abs(cloud(var, 6)))
        if who < 0:
            for w in (0, 1): k = np.where(near == w, np.clip(a * (.42 + .3 * cloud(var + 2, 40, T, 2)) + dots * .8, 0, 1), 0); shine(w, k, np.zeros_like(k)) if k.max() > 0 else None
            if over >= 0: d = drips(var * 7 + 2, 3, .25, .95, .022); k = smooth(-.008, .006, d); shine(over, k, k * .35)
            return bits(c), bits(np.dstack([e, h, np.zeros((T, T))]) * 255)
        d = edges(mask) + cloud(var + 3, 6, T, 3) * .10; k = smooth(-.01, .15, d) * (.90 + .10 * cloud(var + 4, 40, T, 2)); passes = .5 + .5 * np.sin((UP * 3.2 + cloud(1, 3) * .22) * 2 * math.pi); hot = np.clip(.10 + .20 * passes + .22 * cloud(var + 6, 4, T, 3), 0, 1) * k
        shine(who, k, hot); return bits(c), bits(np.dstack([e, h, np.zeros((T, T))]) * 255)

    def surface(self, ims): return glowing('night', ims, 5.2, .62)[0]

    @functools.lru_cache(None)
    def kit(self, who):
        p, core = self.paint[who], self.CORE[who]; g = simple('line', p, .5, 0, .4, 7); return dict(skin=simple('glove', '#4a4470', .5), can=simple('can', '#4a4a66', .3, .7), label=simple('label', p, .5, 0, .4, 1.5), cap=simple('cap', core, .5, 0, .4, 2.5), dark=simple('dark', '#101018'), sleeve=simple('sleeve', '#38335c', .8), trim=g, top=simple('top', '#3a3560', .8), line=g, white=simple('white', core, .5, 0, .4, 9), low=simple('low', '#262244', .8))

    def torso(self, k, m, L):
        S = Matrix.Diagonal((1.12, .78, 1, 1)); lathe([(.10, -.05), (.18, -.04), (.19, .02), (.19, .12), (.20, .30), (.18, .44), (.11, .52), (.02, .54)], k['top'], m @ S); lathe([(.194, 0), (.197, .005), (.197, .022), (.194, .027)], k['line'], m @ S @ L(0, 0, -.02))
        for s in (-1, 1): limb((.07 * s, .150, .06), (.09 * s, .162, .38), .012, .012, k['line'], m); limb((.09 * s, .162, .38), (.15 * s, .05, .47), .012, .012, k['line'], m); limb((.07 * s, -.155, .04), (.10 * s, -.160, .38), .012, .012, k['line'], m)
    def head(self, k, m, L):
        lathe([(.12, -.06), (.17, .0), (.185, .10), (.175, .22), (.13, .31), (.05, .36), (0, .365)], k['top'], m @ L(0, -.02, .02)); ball((.135, .08, .155), k['low'], m @ L(0, .125, .16), 28); q = m @ L(0, .200, .17)
        for s in (-1, 1):
            for a in (45, -45): cube((.075, .018, .017), k['white'], q @ L(.055 * s, 0, .02) @ Matrix.Rotation(math.radians(a), 4, 'Y'), .006)
        cube((.11, .018, .014), k['white'], q @ L(0, -.008, -.065), .005)
        pts = [V((.150 * math.sin(a), .125, .165 + .175 * math.cos(a))) for a in np.linspace(-2.5, 2.5, 18)]
        for a, b in zip(pts, pts[1:]): limb(a, b, .009, .009, k['line'], m, None, 10)
    def arm(self, k, m, a, b, c, s):
        limb(a, b, .075, .068, k['top'], m); limb(b, c, .068, .065, k['top'], m); d = (c - b).normalized(); ball(.062, k['low'], m @ Matrix.Translation(c + d * .05)); lathe([(.068, 0), (.071, .004), (.071, .024), (.068, .028)], k['line'], m @ way(c - d * .02, c + d)); lathe([(.074, 0), (.0775, .004), (.0775, .02), (.074, .024)], k['line'], m @ way(a + (b - a) * .5, b))
    def leg(self, k, m, a, b, c, s):
        limb(a, b, .095, .08, k['low'], m); limb(b, c, .08, .06, k['low'], m); f = (c - b).normalized(); q = m @ Matrix.Translation(c) @ Matrix.Rotation(-math.atan2(-f.y, -f.z), 4, 'X'); cube((.13, .30, .11), k['top'], q @ Matrix.Translation((0, .06, .0)), .04, 3); cube((.14, .31, .03), k['white' if s > 0 else 'line'], q @ Matrix.Translation((0, .06, -.06)), .012); lathe([(.083, 0), (.086, .004), (.086, .02), (.083, .024)], k['line'], m @ way(b + (c - b) * .1, c))

    def world(self, city, eye):
        sky([(-1, '#1a1036'), (-.03, '#3a1d6e'), (.03, '#4b2480'), (.12, '#2a1a5e'), (.35, '#131238'), (1, '#0a0a22')], .55); sun(tuple(-V((self.SUN.x, self.SUN.y, .9))), .42, (.55, .62, 1), .6); m = simple('mist', '#8a70c8', 1, 0, 0); r = random.Random(4); cube((3000, 3000, 1), m, Matrix.Translation((21, 21, -.9)), 0)
        for i in range(70): a, d = i * 2.399963, 6 + 200 * math.sqrt((i + .5) / 70); s = r.uniform(4, 8) + d * .16; ball((s, s * r.uniform(.7, 1), 1.0 + d * .03), m, Matrix.Translation((21 + math.cos(a) * d, 21 + math.sin(a) * d, -.7)), 40)
        dark, lit = simple('far', '#1a1636', 1), [simple(f'lit{i}', c, 1, 0, 0, g) for i, (c, g) in enumerate((('#8a5cff', .9), ('#ff9a5c', .7), ('#5cc8ff', .7)))]; self.towers(dark, r)
        for o in [o for o in bpy.data.objects if o.type == 'MESH' and o.data.materials and o.data.materials[0] == dark]:  # windows, far away
            lo, hi = V([min(v.co[i] for v in o.data.vertices) for i in range(3)]), V([max(v.co[i] for v in o.data.vertices) for i in range(3)]); mid = (lo + hi) / 2; d = (V((21, 21, mid.z)) - mid)
            for _ in range(int((hi.z - lo.z) * .8)):
                ax = 0 if r.random() < abs(d.x) / (abs(d.x) + abs(d.y)) else 1; p = V((0, 0, r.uniform(lo.z + 1, hi.z - 1))); p[ax] = hi[ax] + .02 if d[ax] > 0 else lo[ax] - .02; p[1 - ax] = r.uniform(lo[1 - ax] + .6, hi[1 - ax] - .6); sz = V((.8, .8, .5)); sz[ax] = .04; cube(tuple(sz), r.choice(lit), Matrix.Translation(p), 0)
        for x, y, z in ((5, 27.5, 8.2), (22, 31, 7.2), (14, 29, 1.5), (13, 21, 1.5), (30, 30, 2), (21, 14, 3), (10, 40, 9.5)): lamp((x, y, z), 26, (.42, .12, 1), .5)
        if self.moment == 'wall': lamp((13.4, 32.6, 10.6), 40, (.25, .5, 1), .3)
        lamp(tuple(eye @ V((-.55, -.1, .45))), 3.2, (.55, .45, 1), .25)

    def render(self, path, scale, samples):
        c, z = self.light(path, scale, samples); h, w = z.shape; away = z > 1e6; f = 1 - np.exp(-np.clip(z - 6, 0, 400) * self.FOG); c = np.where(away[..., None], c, mix(c, np.array(self.HAZE, np.float32), f * .85)); r = np.random.default_rng(2)
        R = np.array(self.eye.to_3x3(), np.float32); t = math.tan(math.radians(self.FOV / 2)); yy, xx = np.mgrid[0:h, 0:w].astype(np.float32); D = np.stack([(xx / h * 2 - w / h) * t, np.ones_like(xx), (1 - yy / h * 2) * t], -1); D = D / np.linalg.norm(D, axis=-1, keepdims=True) @ R.T; big = max(1.0, w / 1920)
        S = r.normal(size=(2600, 3)); S[:, 2] = np.abs(S[:, 2]); S /= np.linalg.norm(S, axis=1, keepdims=True); q = S @ R; q = q[q[:, 1] > .1]; X, Y = ((q[:, 0] / q[:, 1] / t + w / h) * h / 2).astype(int), ((1 - q[:, 2] / q[:, 1] / t) * h / 2).astype(int); ok = (X >= 0) & (X < w) & (Y >= 0) & (Y < h); stars = np.zeros((h, w), np.float32); stars[Y[ok], X[ok]] = r.random(ok.sum()) ** 5 * 7 + .15; stars = nd.gaussian_filter(stars, .55 * big) * 1.6; c += (stars * away * smooth(.04, .25, D[..., 2]))[..., None] * np.array([.85, .85, 1.1])
        az, el = map(math.radians, self.moon()); M = np.array([math.sin(az) * math.cos(el), math.cos(az) * math.cos(el), math.sin(el)], np.float32); g = np.arccos(np.clip(D @ M, -1, 1)); disc = 1 - smooth(.060, .0625, g); c = np.where(away[..., None], c * (1 - disc[..., None]) + disc[..., None] * np.array([.95, .88, 1.15]) * (.72 + .25 * np.clip(np.sin(D[..., 0] * 90 + np.sin(D[..., 2] * 70) * 2), -.6, 1))[..., None], c)
        c = bloom(np.minimum(c, 9), (5, 22, 90), (.16, .11, .10)); l = c.max(-1, keepdims=True); c = c * 1.25; peak = c.max(-1, keepdims=True); soft = 1 - np.exp(-peak * 1.15); c = c / np.maximum(peak, 1e-5) * soft; c = mix(c, 1.0, np.clip((peak[..., 0] - 2.0) / 9, 0, .55)); return image(to_srgb(np.clip(c, 0, 1)))

    def jet(self, im): mist(self, im, self.paint[0], 1.0, '#ff5a3c')

    def hud(self, im, score, me, theirs):
        s = im.width / 1920; q = lambda v: int(v * s); a, b = score; cx = im.width // 2; red, blue = self.paint; L_ = layer(im)
        def tubes(d, o):
            z = s * o; y = 132 * z; x0, x1 = cx * o - 330 * z, cx * o + 330 * z; cut = x0 + (x1 - x0) * a / (a + b)
            for l, r_, c, h_ in ((x0, cut - 12 * z, red, '#ffc3a8'), (cut + 12 * z, x1, blue, '#c5f6ff')): d.line([(l, y), (r_, y)], fill=c, width=int(17 * z)); [d.ellipse([e - 8.5 * z, y - 8.5 * z, e + 8.5 * z, y + 8.5 * z], fill=c) for e in (l, r_)]; d.line([(l, y), (r_, y)], fill=h_, width=int(6 * z))
        smoothed(L_, tubes); f = lambda n: font('TiltNeon', q(n))
        for xy, t, n, c, an in (((cx, q(66)), str(CLOCK[self.moment]), 88, '#e6ccff', 'mm'), ((cx - q(362), q(132)), str(a), 60, '#ff8f7d', 'rm'), ((cx + q(362), q(132)), str(b), 60, '#8fc4ff', 'lm'), ((q(60), q(72)), 'red', 80, '#ff8f7d', 'lm')): put(L_, xy, t, f(n), c, an)
        base = np.asarray(im.convert('RGB'), np.float32) / 255; g = np.asarray(L_, np.float32) / 255; light = g[..., :3] * g[..., 3:]; back = nd.gaussian_filter(g[..., 3], 13 * s); base = base * (1 - np.clip(back * 2.2, 0, .82))[..., None]
        for r_, k in ((5, .9), (20, .9)): b_ = nd.gaussian_filter(light, (r_ * s, r_ * s, 0)); base = 1 - (1 - base) * (1 - np.clip(b_ * k, 0, 1))
        base = base * (1 - g[..., 3:]) + light; im.paste(Image.fromarray(bits(base * 255))); aim(im, s, '#ffe14a' if theirs else '#ffffff', '#120c26')
