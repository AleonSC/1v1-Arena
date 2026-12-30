"""Four looks for laser tag: python looks.py <look|all> [scale] [samples]   ->  pictures/

mall   a blacklight arena from 1994      vector  a glowing-line arcade game from 1983
disc   a 32-bit console game from 1997   disco   a roller rink from 1978
"""
import os, sys
from scene import *
from PIL import ImageFont, ImageChops
W, H = 1920, 1080
OUT = os.path.join(HERE, 'pictures')
TMP = os.environ['HEIST_WORK']; os.makedirs(TMP, exist_ok=True)
NEON = ['#ff2fa8', '#3dff5a', '#ffe93b', '#27e6ff', '#ff7a1a', '#a45bff']


def font(name, size): return ImageFont.truetype(os.path.join(HERE, 'fonts', name + '.ttf') if os.path.exists(os.path.join(HERE, 'fonts', name + '.ttf')) else os.path.join(HERE, '../../Assets/Resources/Fonts', name + '.ttf'), int(size))


def tiled(size, back, n, mark, seed=1, ss=2):
    """A square picture that repeats: every mark is drawn again over the edges."""
    r = random.Random(seed); s = size * ss
    im = Image.new('RGB', (s, s), back); d = ImageDraw.Draw(im)
    for i in range(n):
        x, y, st = r.random() * s, r.random() * s, r.random()
        for ox in (-s, 0, s):
            for oy in (-s, 0, s): mark(d, x + ox, y + oy, i, random.Random(st), s)
    return im.resize((size, size), Image.LANCZOS)


def carpet():
    def mark(d, x, y, i, r, s):
        c = r.choice(NEON); a = r.random() * 6.283; k = s * r.uniform(.8, 1.2); t = int(s * .007)
        P = lambda u, v: (x + (u * math.cos(a) - v * math.sin(a)) * k, y + (u * math.sin(a) + v * math.cos(a)) * k)
        kind = i % 7
        if kind == 0: d.line([P(u / 60 * .2, .018 * math.sin(u / 60 * 25)) for u in range(61)], fill=c, width=t * 2, joint='curve')
        elif kind == 1: d.line([P(.05 * math.cos(q), .05 * math.sin(q)) for q in (0, 2.094, 4.189, 6.283, 7)], fill=c, width=t, joint='curve')
        elif kind == 2: d.line([P(.0065 * q * math.cos(q), .0065 * q * math.sin(q)) for q in [w / 6 for w in range(0, 66)]], fill=c, width=t, joint='curve')
        elif kind == 3:
            for q in range(5): d.line([P(q * .018, -.022), P(q * .018 + .012, .022)], fill=c, width=t)
        elif kind == 4: d.ellipse([x - .03 * k, y - .03 * k, x + .03 * k, y + .03 * k], fill=c); d.line([P(.055 * math.cos(q / 5), .014 * math.sin(q / 5)) for q in range(33)], fill=r.choice(NEON), width=t, joint='curve')
        elif kind == 5: d.polygon([P((.045 if q % 2 else .018) * math.cos(q * .628), (.045 if q % 2 else .018) * math.sin(q * .628)) for q in range(10)], fill=c)
        else:
            for q in range(7): u, v = r.uniform(-.07, .07), r.uniform(-.07, .07); p = P(u, v); w = t * .7; d.ellipse([p[0] - w, p[1] - w, p[0] + w, p[1] + w], fill=r.choice(NEON))
    return tiled(1024, '#0a0618', 60, mark, 4)


def splat(d, x, y, R, c, r):
    pts = []
    n = 26; h = [r.uniform(.55, 1) * (1.5 if r.random() < .25 else 1) for _ in range(n)]
    for i in range(n * 6):
        u = i / 6; a, b = h[int(u) % n], h[(int(u) + 1) % n]; q = (1 - math.cos((u % 1) * math.pi)) / 2; k = a + (b - a) * q
        pts.append((x + math.cos(u / n * 6.283) * R * k, y + math.sin(u / n * 6.283) * R * k))
    d.polygon(pts, fill=c)
    for _ in range(14):
        a, l = r.random() * 6.283, R * r.uniform(1.2, 2.3); w = R * r.uniform(.03, .13); p, q = x + math.cos(a) * l, y + math.sin(a) * l
        d.ellipse([p - w, q - w, p + w, q + w], fill=c)


def splatter(seed=3):
    r = random.Random(seed)
    return tiled(1024, '#0c0a1c', 13, lambda d, x, y, i, r, s: splat(d, x, y, s * r.uniform(.03, .095), r.choice(NEON), r), seed)


def mural(w, h, seed):
    """Space as painted on the wall of a mall in 1994."""
    r = random.Random(seed); im = Image.new('RGB', (w * 2, h * 2), '#090616'); d = ImageDraw.Draw(im); w *= 2; h *= 2
    for _ in range(420):
        x, y, q = r.random() * w, r.random() * h * .8, r.choice((2, 2, 3, 4, 6)); d.ellipse([x - q, y - q, x + q, y + q], fill=r.choice(['#ffffff'] + NEON))
    hz = h * .72
    for i in range(-40, 41): d.line([(w / 2 + i * w * .02, hz), (w / 2 + i * w * .11, h)], fill='#ff2fa8', width=7)
    for i in range(9): y = hz + (h - hz) * (i / 8) ** 1.8; d.line([(0, y), (w, y)], fill='#ff2fa8', width=7)
    x = -100
    while x < w + 200:  # mountains
        q = r.uniform(220, 520); t = r.uniform(140, 420); d.polygon([(x - q, hz), (x, hz - t), (x + q, hz)], fill='#1b0f3f'); d.line([(x - q, hz), (x, hz - t), (x + q, hz)], fill='#27e6ff', width=9, joint='curve'); d.line([(x, hz - t), (x + q * .2, hz)], fill='#27e6ff', width=5); x += r.uniform(260, 480)
    for (px, py, R, a, b) in ((.17, .3, .17, '#ff7a1a', '#ffe93b'), (.52, .24, .10, '#3dff5a', '#27e6ff'), (.83, .33, .2, '#a45bff', '#ff2fa8')):
        X, Y, R = px * w, py * h, R * h * 1.05
        ball = Image.new('L', (int(R * 2), int(R * 2)), 0); ImageDraw.Draw(ball).ellipse([0, 0, R * 2 - 1, R * 2 - 1], fill=255)
        face = Image.new('RGB', ball.size, a); fd = ImageDraw.Draw(face)
        for i in range(5): y = R * 2 * (i + .3) / 5; fd.line([(q, y + math.sin(q / R * 3 + i) * R * .08) for q in range(0, int(R * 2) + 20, 10)], fill=b, width=int(R * .13), joint='curve')
        im.paste(face, (int(X - R), int(Y - R)), ball)
        ring = [(X + math.cos(q / 40 * 6.283) * R * 1.75, Y + math.sin(q / 40 * 6.283) * R * .36 + math.cos(q / 40 * 6.283) * R * .3) for q in range(0, 41)]
        front = [p for q, p in enumerate(ring) if q <= 20]; d.line(front, fill=b, width=int(R * .12), joint='curve')
        back = ring[20:]; [d.line([p, q], fill=b, width=int(R * .12)) for p, q in zip(back, back[1:]) if (p[0] - X) ** 2 + (p[1] - Y) ** 2 > R * R * 1.05]
    return im.resize((w // 2, h // 2), Image.LANCZOS)


def person(**k): return dict(dict(poly=0, skates=0, flare=0, long=0, head='cap', style='mall', skin='#c98f6c', myskin='#d9a27e', hair='#3a2012', shirt='#ff4fb4', legs='#3d63a8', shoes='#f2f2f2', gear='#15151d', trim='#2c2c3a', gun=('#1b1b24', '#3a3a48', RED), mygun=('#1b1b24', '#3a3a48', BLUE), mysleeve='#27e6ff'), **k)


def people_and_beams(o, thick=.009):
    r, m1, hit = rival(o); me, m0 = mine(o, hit)
    far = m1 + (V((-1.05, .3, 1.62)) - m1).normalized() * 9
    b = beam(m0, hit, BLUE, thick * .8), beam(m1, far, RED, thick)
    return r, me, b, (m0, hit, m1, far)


# ---- finishing

def read(path):
    im = bpy.data.images.load(path); w, h = im.size; a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im)
    return a.reshape(h, w, 4)[::-1, :, :3].copy()


def blur(a, s):
    from scipy.ndimage import gaussian_filter
    return gaussian_filter(a, (s, s, 0), truncate=3)


def bloom(a, k, much, least=.8):
    b = np.clip(a - least, 0, 6)
    return a + much * (blur(b, 4 * k) * .5 + blur(b, 14 * k) * .5 + blur(b, 45 * k) * .45)


def film(a):  # keeps strong colours, and rolls off to white late
    a = np.maximum(a, 0); m = a.max(-1, keepdims=True) + 1e-6; s = 1 - np.exp(-m * 1.25); c = a / m
    w = np.clip((m - 1.6) / 8, 0, .85); c = c * (1 - w) + w
    a = c * s; return np.where(a < .0031308, a * 12.92, 1.055 * np.power(np.maximum(a, 1e-9), 1 / 2.4) - .055)


def picture(a): return Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8))


def onscreen(p, size):
    from bpy_extras.object_utils import world_to_camera_view as f
    bpy.context.view_layer.update(); q = f(bpy.context.scene, bpy.context.scene.camera, V(p)); return q.x * size[0], (1 - q.y) * size[1]


def burst(size, p, R, col, seed=1, rays=14):
    """Where a beam lands."""
    w, h = size; im = Image.new('RGB', size); d = ImageDraw.Draw(im); r = random.Random(seed)
    for i in range(rays): a = i / rays * 6.283 + r.uniform(-.15, .15); l = R * r.uniform(.5, 1.5); q = R * .045; d.polygon([(p[0] + math.cos(a + 1.57) * q, p[1] + math.sin(a + 1.57) * q), (p[0] + math.cos(a) * l, p[1] + math.sin(a) * l), (p[0] - math.cos(a + 1.57) * q, p[1] - math.sin(a + 1.57) * q)], fill=col)
    d.ellipse([p[0] - R * .2, p[1] - R * .2, p[0] + R * .2, p[1] + R * .2], fill='#ffffff')
    return np.asarray(im, np.float32) / 255


def words(d, p, s, f, fill, anchor='la', edge=None, w=0): d.text(p, s, font=f, fill=fill, anchor=anchor, stroke_width=w, stroke_fill=edge)


# ---- 1994

def mall(k, n):
    material('Carpet', carpet(), 3.2, 1.5, .9); material('Back', mural(2048, 660, 2), 1, 1.0, .8); material('Wall', mural(3000, 660, 9), 1, .8, .8); material('Ceil', None, 1, 0, .9)
    material('Board', splatter(), 1.7, 1.15, .6); material('Edge', None, 1, 3.4, .5); material('Dark', None, 1, 0, .6); material('Tube', None, 1, 9, .5)
    material('Cloth', None, 1, .42, .9); material('Skin', None, 1, .02, .5); material('Hair', None, 1, 0, .6); material('Shoe', None, 1, .55, .6)
    material('Gun', None, 1, 0, .32); material('Lamp', None, 1, 2.2, .4); material('Hit', None, 1, 5, .4); material('Beam', None, 1, 5.5, .4); material('Chrome', None, 1, 0, .15, 1); material('Wheel', None, 1, 0, .4)
    m = Model('Room'); m.part = 'Room'
    m.quad([(-6.5, -3, .0), (6.5, -3, 0), (6.5, 16, 0), (-6.5, 16, 0)], 'Carpet', '#ffffff')
    room(m, 'Dark', 'Wall', 'Ceil'); m.bins.pop(('Room', 'Dark')); m.bins[('Room', 'Ceil')]['c'] = [(.03, .025, .05, 1)] * 4
    panel(m, (-2.75, 3.5, 0), 2.0, 1.45, 'Board', '#3dff5a', 24, holes=[(.1, .85, .24)])
    panel(m, (2.2, 4.75, 0), 2.1, 2.15, 'Board', '#ffe93b', -10, holes=[(-.35, 1.45, .27), (.45, .75, .27)])
    panel(m, (-1.15, 8.6, 0), 2.2, 1.35, 'Board', '#ff7a1a', -14)
    panel(m, (4.6, 8.2, 0), 2.4, 2.4, 'Board', '#27e6ff', -28, holes=[(0, 1.5, .4)])
    panel(m, (-4.7, 7.2, 0), 2.6, 2.6, 'Board', '#ff2fa8', 32, holes=[(.2, 1.5, .4)])
    for x, y, c in ((-2.9, 10.6, '#27e6ff'), (2.6, 10.8, '#3dff5a')):
        m.cyl((x, y, 2.1), .42, 4.2, 'Board', '#ffffff', seg=32)
        for z in (.5, 1.0, 3.2, 3.7): m.ring((x, y, z), .43, .03, 'Edge', c, seg=40)
    # The upper deck and its ramp, with the red base on it.
    m.box((0, 14.2, .75), (6.4, 3, 1.5), 'Board', '#ffffff'); m.tube([(-3.2, 12.68, 1.5), (3.2, 12.68, 1.5)], .03, 'Edge', '#ff2fa8')
    for i in range(9): m.tube([(-3.2 + i * .8, 12.7, 1.5), (-3.2 + i * .8, 12.7, 2.35)], .022, 'Edge', '#ff2fa8')
    m.tube([(-3.2, 12.7, 2.35), (3.2, 12.7, 2.35)], .03, 'Edge', '#ff2fa8')
    m.lathe([(.6, 0), (.42, .5), (.3, 1.5), (0, 1.5)], 'Dark', '#15151d', (-.7, 14, 1.5)); m.ball((-.7, 14, 3.35), .36, 'Lamp', RED)
    for x in (-3.4, 0, 3.4):
        for y in (3.4, 7.4, 11.4): m.cyl((x, y, 4.05), .035, 1.5, 'Tube', '#5a2bff', rot=(90, 0, 0)); m.box((x, y, 4.12), (.2, 1.6, .06), 'Dark', '#101018')
    put(m)
    o = person(shirt='#ffe93b', legs='#5a86e8', shoes='#ffffff', gear='#20202c', trim='#ff7a1a', gun=('#ff7a1a', '#20202c', RED), mygun=('#22c7c0', '#2b1a78', BLUE))
    r, me, beams, spots = people_and_beams(o)
    for q in (r, me, *beams): put(q)
    for x in (-3.4, 0, 3.4):
        for y in (3.4, 9.4): lamp('AREA', (x, y, 3.95), '#6a35ff', 95, (.3, 3.5), (x, y, 0))
    lamp('POINT', spots[0] + V((-.05, .1, .1)), BLUE, 3.5, .05); lamp('POINT', spots[1] + V((0, -.3, .0)), '#3fa0ff', 5, .08); lamp('POINT', spots[2] + V((-.05, -.12, .03)), RED, 14, .05)
    lamp('SPOT', (-2.6, 1.2, 3.6), '#ff8ad8', 420, .2, (.6, 3.7, 1), 34); lamp('SPOT', (3.0, 6.6, 3.8), '#27e6ff', 700, .2, (.5, 3.8, 1.2), 40); lamp('POINT', (.1, .7, 1.7), '#d8c8ff', 20, .4)
    lamp('SPOT', (-.7, 13, 4), RED, 500, .2, (-.7, 11, 0), 70)
    world('#120a30', .25); fog(.02, '#b9a4ff')
    camera('mall'); size = int(W * k), int(H * k); shoot(TMP + '/mall.exr', size, n)
    a = read(TMP + '/mall.exr'); a = bloom(a, k, .5) + burst(size, onscreen(spots[1], size), 70 * k, '#6fb4ff') * 1.6
    im = picture(film(a * 1.25)).resize((W, H), Image.LANCZOS); d = ImageDraw.Draw(im)
    f, g = font('Bungee', 62), font('Bungee', 34)
    def sticker(x, y, w, h, c, tilt, draw):
        t = Image.new('RGBA', (w * 2 + 80, h * 2 + 80)); q = ImageDraw.Draw(t)
        q.polygon([(40, 60), (w * 2 + 20, 40), (w * 2 + 40, h * 2 + 20), (60, h * 2 + 40)], fill='#0a0618', outline=c, width=10); draw(q, w + 40, h + 40)
        t = t.rotate(tilt, Image.BICUBIC).resize((w + 40, h + 40), Image.LANCZOS); im.paste(t, (int(x - w / 2 - 20), int(y - h / 2 - 20)), t)
    F, G = font('Bungee', 128), font('Bungee', 46)
    sticker(205, 100, 300, 120, '#27e6ff', 3, lambda q, x, y: (words(q, (x - 250, y), 'YOU', G, '#27e6ff', 'lm'), words(q, (x + 250, y), '6', F, '#ffffff', 'rm')))
    sticker(W - 205, 100, 300, 120, '#ff2fa8', -3, lambda q, x, y: (words(q, (x - 250, y), 'RIVAL', G, '#ff2fa8', 'lm'), words(q, (x + 250, y), '4', F, '#ffffff', 'rm')))
    sticker(W / 2, 80, 230, 90, '#ffe93b', 0, lambda q, x, y: words(q, (x, y), '1:42', font('Bungee', 100), '#ffe93b', 'mm'))
    sticker(560, 330, 470, 150, '#3dff5a', 6, lambda q, x, y: words(q, (x, y), 'TAGGED!', font('RubikWetPaint', 180), '#3dff5a', 'mm'))
    d.polygon([(36, 926), (384, 914), (376, 1052), (30, 1046)], fill='#0a0618', outline='#27e6ff', width=5)
    for i in range(10): x = 60 + i * 30; d.polygon([(x + 8, 985), (x + 28, 985), (x + 20, 1030), (x, 1030)], fill='#27e6ff' if i < 7 else '#1c1838')
    words(d, (62, 954), 'POWER', font('Bungee', 28), '#27e6ff', 'lm'); cross(d, '#ffffff')
    return im


def cross(d, c, r=17, w=3):
    x, y = W // 2, H // 2
    d.ellipse([x - r, y - r, x + r, y + r], outline=c, width=w); d.ellipse([x - 3, y - 3, x + 3, y + 3], fill=c)


# ---- 1978

def supergraphic(w, h, seed=0):
    cols = ['#5b2413', '#c8401a', '#f0851f', '#f9c246', '#fff0cf']; s = 2; im = Image.new('RGB', (w * s, h * s), '#f3e0b8' if seed else '#e9cf9c'); d = ImageDraw.Draw(im); w *= s; h *= s
    im.paste('#4a1d12', (0, 0, w, h)); t = h * .085
    for i, c in enumerate(cols):  # rainbows in the middle, stripes that run on from them
        cx, cy, R = w * .5, h * .98, h * .95 - i * t * 1.02
        d.ellipse([cx - R, cy - R, cx + R, cy + R], fill=c)
    R = h * .95 - 5 * t * 1.02; d.ellipse([w * .5 - R, h * .98 - R, w * .5 + R, h * .98 + R], fill='#4a1d12')
    for i, c in enumerate(cols):
        y = h * .06 + i * t * .9
        for a, b in ((0, w * .5 - h * 1.02), (w * .5 + h * 1.02, w)): d.rectangle([a, h * .5 + i * t * .92, b, h * .5 + (i + 1) * t * .92], fill=c)
    return im.resize((w // s, h // s), Image.LANCZOS)


def disco(k, n):
    COL = ['#ff3b1f', '#ff8a14', '#ffc928', '#ff4f8b', '#8b3dff', '#ff6a1a']
    r = random.Random(12)
    material('Grid', None, 1, 0, .3); material('Pane', None, 1, 1.15, .25, 0, 1); material('Back', supergraphic(2048, 660), 1, .42, .55); material('Wall', supergraphic(3000, 660, 1), 1, .36, .55); material('Ceil', None, 1, 0, .8)
    material('Edge', None, 1, 2.2, .3); material('Wood', None, 1, 0, .35, 0, .6); material('Shag', None, 1, 0, 1); material('Black', None, 1, 0, .6); material('Bulb', None, 1, 8, .4); material('Mirror', None, 1, .06, .16, 1)
    material('Cloth', None, 1, 0, .28, 0, .5); material('Skin', None, 1, 0, .45); material('Hair', None, 1, 0, .85); material('Shoe', None, 1, 0, .3, 0, .6)
    material('Gun', None, 1, 0, .22, 0, 1); material('Lamp', None, 1, 2.2, .4); material('Hit', None, 1, 5, .4); material('Beam', None, 1, 5.5, .4); material('Chrome', None, 1, 0, .1, 1); material('Wheel', None, 1, .05, .3)
    m = Model('Room'); m.part = 'Room'; room(m, 'Grid', 'Wall', 'Ceil')
    m.bins[('Room', 'Grid')]['c'] = [(.09, .04, .03, 1)] * 4; m.bins[('Room', 'Ceil')]['c'] = [(.30, .12, .08, 1)] * 4
    for i in range(-6, 6):
        for j in range(-1, 14):
            on = r.random(); c = COL[(i * 2 + j * 3 + (i * j) % 4) % 6]
            m.box((i + .5, j + .5, .012), (.95, .95, .024), 'Pane', kit.shade(c, 1 if on > .4 else .5))
    def arch(x, y, turned, R, cols, t=.34):  # cover: a rainbow cut out of board, its band in shag and wood
        keep = m.place; m.place = keep @ at((x, y, 0), (0, 0, turned)); w = R / len(cols)
        for i, c in enumerate(cols):
            a, b = R - i * w, R - (i + 1) * w; out = [(math.cos(q / 24 * 3.1416) * a, math.sin(q / 24 * 3.1416) * a) for q in range(25)] + ([(math.cos(q / 24 * 3.1416) * b, math.sin(q / 24 * 3.1416) * b) for q in range(24, -1, -1)] if i < len(cols) - 1 else [])
            m.slab(out, t + (i % 2) * .05, 'Wood', c, at((0, t / 2 + (i % 2) * .025, 0), (90, 0, 0)), .012)
        m.place = keep
    def speakers(x, y, turned, n, s=1.0):
        keep = m.place; m.place = keep @ at((x, y, 0), (0, 0, turned))
        for i in range(n):
            z = (i + .5) * .98 * s; m.box((0, 0, z), (1.15 * s, .7, .95 * s), 'Wood', '#6b3315', .02); m.box((0, -.345, z), (1.03 * s, .03, .83 * s), 'Black', '#140c0a', .01)
            m.cyl((-.0, -.37, z - .06), .3 * s, .03, 'Black', '#2a1d18', rot=(90, 0, 0), seg=40); m.ring((0, -.38, z - .06), .31 * s, .018, 'Chrome', '#ffffff', rot=(90, 0, 0), seg=44); m.ball((0, -.375, z - .06), (.1 * s, .05, .1 * s), 'Chrome', '#ffd9a0')
            for q in (-.33, .33): m.cyl((q * s, -.37, z + .31 * s), .075 * s, .03, 'Chrome', '#ffc27a', rot=(90, 0, 0))
        m.place = keep
    A = ['#c8401a', '#f0851f', '#f9c246', '#fff0cf', '#5b2413']; B = ['#fff0cf', '#f9c246', '#ff4f8b', '#8b3dff', '#3a1430']
    arch(-2.7, 3.7, 20, 1.35, A); speakers(2.15, 5.0, -8, 2, 1.1); speakers(3.38, 5.15, -14, 1, 1.1)
    arch(-1.3, 8.6, -12, 1.25, B); arch(4.6, 8.6, -22, 1.9, A); speakers(-4.9, 7.0, 34, 3, 1.05)
    m.box((0, 14.2, .5), (7, 3, 1.0), 'Wood', '#7a3a18', .02)
    for i in range(24): m.ball((-3.4 + i * .296, 12.68, .9), .05, 'Bulb', '#ffcf70', seg=10); m.ball((-3.4 + i * .296, 12.68, .1), .05, 'Bulb', '#ffcf70', seg=10)
    m.lathe([(.7, 0), (.7, .1), (.12, .2), (.1, 1.3), (.35, 1.5), (0, 1.5)], 'Chrome', '#ffffff', (0, 13.6, 1.0), seg=40); m.ball((0, 13.6, 2.75), .42, 'Lamp', RED)
    # The mirror ball.
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=44, v_segments=24, radius=.62); m.add(bm, 'Mirror', '#ffffff', at((-1.35, 7.0, 3.38)), smooth=0); m.tube([(-1.35, 7, 4.2), (-1.35, 7, 3.9)], .02, 'Chrome', '#ffffff')
    for x in (-4, -1.6, 1.6, 4):
        for y, c in ((5.5, '#ff8a14'), (10.5, '#ff4f8b')): m.cyl((x, y, 3.95), .14, .34, 'Black', '#1a0f0c', rot=(25, 0, 0)); m.cyl((x, y - .075, 3.78), .115, .02, 'Bulb', c, rot=(25, 0, 0))
    ob = put(m)
    o = person(style='disco', head='afro', skates=1, flare=.075, long=1, skin='#9a6040', hair='#1b0f0a', shirt='#0c9a9c', legs='#0c9a9c', shoes='#ffffff', gear='#c8401a', trim='#f9c246', gun=('#e8451c', '#f9c246', RED), mygun=('#f3ead2', '#f0851f', BLUE), mysleeve='#7a2bd0', myskin='#c98f6c')
    q, me, beams, spots = people_and_beams(o)
    for u in (q, me, *beams): put(u)
    lamp('SPOT', (-2.8, .8, 3.8), '#ffe6bd', 1000, .15, (.6, 3.7, 1.1), 34); lamp('SPOT', (3.0, 6.6, 3.8), '#ff4f8b', 1100, .2, (.5, 3.7, 1.2), 44); lamp('SPOT', (-3, 6.2, 3.8), '#ff8a14', 900, .2, (.4, 3.8, .9), 44); lamp('POINT', (.1, .7, 1.7), '#ffe6cc', 30, .3); lamp('SPOT', (-3.2, 3.6, 3.7), '#fff0d0', 500, .1, (-1.35, 7, 3.38), 22); lamp('SPOT', (.8, 4.2, 3.9), '#ffb0d0', 400, .1, (-1.35, 7, 3.38), 22)
    for x, c in ((-4, '#ff8a14'), (-1.6, '#ff4f8b'), (1.6, '#ff8a14'), (4, '#8b3dff')): lamp('SPOT', (x, 10.0, 3.9), c, 900, .12, (x * .8, 15.8, 1.8), 55); lamp('SPOT', (x, 5.5, 3.7), c, 260, .1, (x * 1.5, 5.2, 0), 40)
    lamp('SPOT', (-5, 4, 3.9), '#ffb060', 500, .2, (-6.4, 9, 1.6), 90); lamp('SPOT', (5, 4, 3.9), '#ffb060', 500, .2, (6.4, 9, 1.6), 90)
    lamp('POINT', spots[0] + V((-.05, .1, .1)), BLUE, 3, .05); lamp('POINT', spots[1] + V((0, -.3, .0)), '#3fa0ff', 4, .08); lamp('POINT', spots[2] + V((-.05, -.12, .03)), RED, 12, .05)
    # What the ball throws round the room: a light with spots cut into it.
    l = lamp('POINT', (-1.35, 7.0, 3.38), '#fff3d6', 1, .01); l.data.use_nodes = True; t = l.data.node_tree
    for u in ob: u.visible_shadow = True if 'Mirror' not in u.name else False
    g = t.nodes.new('ShaderNodeTexCoord'); v = t.nodes.new('ShaderNodeTexVoronoi'); v.inputs['Scale'].default_value = 9; v.inputs['Randomness'].default_value = .35
    c = t.nodes.new('ShaderNodeMath'); c.operation = 'LESS_THAN'; c.inputs[1].default_value = .27; q2 = t.nodes.new('ShaderNodeMath'); q2.operation = 'MULTIPLY'; q2.inputs[1].default_value = 2600
    e = t.nodes.get('Emission') or t.nodes.new('ShaderNodeEmission'); t.links.new(g.outputs['Normal'], v.inputs['Vector']); t.links.new(v.outputs['Distance'], c.inputs[0]); t.links.new(c.outputs[0], q2.inputs[0]); t.links.new(q2.outputs[0], e.inputs['Strength'])
    world('#3a1208', .35); fog(.009, '#ffd9b0')
    camera('disco'); size = int(W * k), int(H * k); shoot(TMP + '/disco.exr', size, n)
    a = read(TMP + '/disco.exr'); a = bloom(a, k, .4) + burst(size, onscreen(spots[1], size), 70 * k, '#7fbcff') * 1.6
    a = film(a * 1.2); a = a + .10 * (a - .5) * (1 - np.abs(2 * a - 1)); lum = a.mean(-1, keepdims=True); a = a * .97 + .03 * np.array([1, .72, .45]) * (1 - lum) ** 2 * .8  # a print that has yellowed a little
    a += np.random.default_rng(1).normal(0, .010, a.shape[:2] + (1,)); im = picture(a).resize((W, H), Image.LANCZOS)
    big = Image.new('RGBA', (W * 2, H * 2)); q = ImageDraw.Draw(big); S = lambda *v: [z * 2 for z in v]
    def pill(x0, y0, x1, y1, cols):
        for i, c in enumerate(cols): b = i * 7; q.rounded_rectangle(S(x0 + b, y0 + b, x1 - b, y1 - b), radius=(y1 - y0 - 2 * b), fill=c)
    R3 = ['#5b2413', '#c8401a', '#f0851f', '#f9c246']
    pill(40, 36, 380, 152, R3 + ['#5b2413']); words(q, S(88, 94), 'You', font('Shrikhand', 88), '#fff0cf', 'lm'); words(q, S(334, 92), '6', font('Shrikhand', 130), '#fff0cf', 'rm')
    pill(W - 380, 36, W - 40, 152, R3 + ['#5b2413']); words(q, S(W - 332, 94), 'Rival', font('Shrikhand', 88), '#fff0cf', 'lm'); words(q, S(W - 86, 92), '4', font('Shrikhand', 130), '#fff0cf', 'rm')
    pill(W / 2 - 130, 30, W / 2 + 130, 130, ['#5b2413', '#f9c246', '#5b2413']); words(q, S(W / 2, 80), '1:42', font('Shrikhand', 104), '#f9c246', 'mm')
    for i, c in enumerate(['#5b2413', '#c8401a', '#f0851f', '#f9c246', '#fff0cf']): words(q, S(545 - i * 5 + 10, 320 - i * 5 + 10), 'Tagged!', font('Shrikhand', 250), c, 'mm', '#5b2413' if i == 0 else None, 6 if i == 0 else 0)
    for i in range(10): q.ellipse(S(58 + i * 34, 990, 86 + i * 34, 1018), fill='#f9c246' if i < 7 else '#5b2413', outline='#5b2413', width=6)
    words(q, S(56, 955), 'Power', font('Shrikhand', 64), '#fff0cf', 'lm', '#5b2413', 6)
    big = big.resize((W, H), Image.LANCZOS); im.paste(big, (0, 0), big); cross(ImageDraw.Draw(im), '#fff0cf'); return im


# ---- 1997

def noise(n, seed, lo, hi, cells=4):
    g = np.random.default_rng(seed); a = np.zeros((n, n))
    for i in range(cells):
        s = 2 ** (i + 2); q = g.random((s, s)); a += np.kron(q, np.ones((n // s, n // s))) / (1.6 ** (cells - i - 1)) if s <= n else 0
    a = (a - a.min()) / (a.max() - a.min()); lo, hi = np.array(kit.rgb(lo)), np.array(kit.rgb(hi)); return Image.fromarray(((lo + (hi - lo) * a[..., None]) * 255).astype(np.uint8))


def disc(k, n):
    def plate(seed, lo, hi, bolts=1, stripe=None, light=None):
        im = noise(64, seed, lo, hi, 5); d = ImageDraw.Draw(im); L, D = kit.shade(hi, 1.45), kit.shade(lo, .45); q = lambda c: tuple(int(v * 255) for v in c)
        d.line([(0, 0), (63, 0)], fill=q(L)); d.line([(0, 0), (0, 63)], fill=q(L)); d.line([(0, 63), (63, 63)], fill=q(D)); d.line([(63, 0), (63, 63)], fill=q(D)); d.line([(0, 32), (63, 32)], fill=q(D)); d.line([(0, 33), (63, 33)], fill=q(L))
        if bolts: [d.rectangle([x, y, x + 2, y + 2], fill=q(L), outline=q(D)) for x in (4, 57) for y in (4, 26, 37, 57)]
        if stripe:
            for i in range(-2, 10): d.polygon([(i * 12, 54), (i * 12 + 6, 54), (i * 12, 62), (i * 12 - 6, 62)], fill=stripe)
        if light: d.rectangle([22, 10, 42, 22], fill=light, outline=q(D)); d.rectangle([24, 12, 30, 14], fill='#ffffff')
        return im
    P = dict(pixels=True)
    material('Floor', plate(1, '#3a3d38', '#6a6c5e'), 1.3, 0, 1, **P); material('Wall', plate(2, '#3b2f28', '#7a5d44', 1, '#c79a1c'), 1, 0, 1, **P); material('Back', plate(3, '#2c3a3c', '#58706c'), 1, 0, 1, **P); material('Ceil', plate(4, '#1f2224', '#3a4042'), 1.6, 0, 1, **P)
    material('Crate', plate(5, '#55402a', '#96703f', 1, '#d8b020'), 1.0, 0, 1, **P); material('Steel', plate(6, '#40505a', '#7c919a'), 1.0, 0, 1, **P); material('Sign', plate(7, '#2f3b3f', '#566a6d', 1, None, '#ff5a20'), 1.05, .25, 1, **P)
    material('Edge', None, 1, 1.5, 1); material('Dark', None, 1, 0, 1); material('Cloth', noise(32, 8, '#9a9a9a', '#ffffff', 4), .5, 0, 1, **P); material('Skin', noise(32, 9, '#d0d0d0', '#ffffff', 4), .5, 0, 1, **P)
    material('Hair', None, 1, 0, 1); material('Shoe', None, 1, 0, 1); material('Gun', noise(32, 10, '#a0a0a0', '#ffffff', 4), .2, 0, .8, **P); material('Lamp', None, 1, 1.6, 1); material('Hit', None, 1, 2.5, 1); material('Beam', None, 1, 4, 1); material('Chrome', None, 1, 0, .6); material('Wheel', None, 1, 0, 1)
    m = Model('Room'); m.part = 'Room'; m.quad([(-6.5, -3, 0), (6.5, -3, 0), (6.5, 16, 0), (-6.5, 16, 0)], 'Floor', '#ffffff')
    m.quad([(-6.5, 16, 0), (6.5, 16, 0), (6.5, 16, 4.2), (-6.5, 16, 4.2)], 'Back', '#ffffff', uv=(0, 0, 8, 3)); m.quad([(-6.5, 16, 4.2), (6.5, 16, 4.2), (6.5, -3, 4.2), (-6.5, -3, 4.2)], 'Ceil', '#ffffff')
    m.quad([(-6.5, -3, 0), (-6.5, 16, 0), (-6.5, 16, 4.2), (-6.5, -3, 4.2)], 'Wall', '#ffffff', uv=(0, 0, 12, 3)); m.quad([(6.5, 16, 0), (6.5, -3, 0), (6.5, -3, 4.2), (6.5, 16, 4.2)], 'Wall', '#ffffff', uv=(0, 0, 12, 3))
    for x, y, w, h, t, z, mat in ((-2.75, 3.6, 1.5, 1.4, .9, 18, 'Crate'), (2.2, 4.95, 1.9, 2.1, .6, -8, 'Steel'), (3.6, 5.2, 1.0, 1.0, 1.0, 12, 'Crate'), (-1.2, 8.7, 2.1, 1.2, .8, -12, 'Crate'), (4.7, 8.6, 2.1, 2.4, .6, -22, 'Sign'), (-4.8, 7.2, 2.4, 2.6, .6, 30, 'Sign')): m.box((x, y, h / 2), (w, t, h), mat, '#ffffff', rot=(0, 0, z))
    for x in (-2.9, 2.6): m.cyl((x, 10.7, 2.1), .45, 4.2, 'Steel', '#ffffff', seg=8, smooth=0); m.box((x, 10.7, .2), (1.2, 1.2, .4), 'Crate', '#ffffff')
    m.box((0, 14.2, .75), (6.4, 3, 1.5), 'Steel', '#ffffff'); m.lathe([(.6, 0), (.35, .4), (.3, 1.4), (0, 1.4)], 'Dark', '#30343a', (-.7, 14, 1.5), seg=6); m.ball((-.7, 14, 3.2), .4, 'Lamp', RED, seg=8, smooth=0)
    for y in (6.5, 10, 13.5): m.box((0, y, 4.15), (1.6, .5, .1), 'Lamp', '#d8ffd0')
    for s in (-1, 1): 
        for y in (3, 9): m.box((s * 6.45, y, 2.5), (.1, .8, .3), 'Lamp', '#ff8a20')
    put(m, True)
    o = person(poly=1, shirt='#d8dce4', legs='#7d8250', shoes='#5a4838', gear='#8a2a26', trim='#d04a38', skin='#d09a72', hair='#2a1a10', gun=('#4a4e58', '#2c2e34', RED), mygun=('#5b6472', '#33363e', BLUE), mysleeve='#3a5a8a')
    r, me, beams, spots = people_and_beams(o, .02)
    from kit import evaluated, temp
    for q, much in ((r, .32), (me, .3), (beams[0], 1), (beams[1], 1)):
        for ob in put(q, True):
            if much < 1 and len(ob.data.polygons) > 120:
                x = ob.modifiers.new('d', 'DECIMATE'); x.ratio = max(.05, min(1, (420 if 'Gun' in ob.name else 260) / len(ob.data.polygons)))
    for y in (4, 8, 12): lamp('POINT', (0, y, 3.6), '#e0ffd8', 130, .1)
    for s in (-1, 1):
        for y in (3, 9): lamp('POINT', (s * 5.9, y, 2.5), '#ff8a20', 85, .1)
    lamp('POINT', (-.7, 13, 3.2), RED, 110, .1); lamp('POINT', spots[1] + V((0, -.4, .1)), '#3fa0ff', 4, .05); lamp('POINT', spots[2] + V((-.2, -.3, .1)), RED, 10, .05); lamp('POINT', (-.6, .5, 2.4), '#fff4e0', 70, .1); world('#56605a', .6)
    camera('disc'); size = 384, 216; s = bpy.context.scene; s.cycles.filter_width = .01; s.view_layers[0].use_pass_mist = True; s.render.use_compositing = False
    s.view_layers[0].use_pass_z = True; shoot(TMP + '/disc.exr', size, 64, bounces=1); a = read(TMP + '/disc.exr')
    z = depth(size); f = np.clip((z - 5) / 13, 0, .92)[..., None]; a = np.clip(a * 1.25, 0, 1.4) * (1 - f) + f * lin(kit.rgb('#24302c'))
    # Sprites: the hit and the muzzle flash.
    im = picture(np.clip(np.where(a < .0031, a * 12.92, 1.055 * np.power(np.maximum(a, 1e-9), 1 / 2.4) - .055), 0, 1)); d = ImageDraw.Draw(im)
    for p, R, c1, c2 in ((onscreen(spots[1], size), 11, '#4aa0ff', '#dff0ff'), (onscreen(spots[2], size), 6, '#ff5a30', '#fff0a0')):
        for R, c in ((R, c1), (R * .55, c2)): d.polygon([(p[0] + math.cos(i * .3927) * R * (1 if i % 2 else .42), p[1] + math.sin(i * .3927) * R * (1 if i % 2 else .42)) for i in range(16)], fill=c)
    a = np.asarray(im, np.float32) / 255; bay = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) / 16 - .47
    a = np.round(np.clip(a + np.tile(bay, (54, 96))[..., None] / 24, 0, 1) * 24) / 24; im = picture(a); d = ImageDraw.Draw(im); d.fontmode = '1'
    g, g2 = font('PressStart2P-Regular', 8), font('PressStart2P-Regular', 16)
    def txt(p, s, f, c, an='la'): [d.text((p[0] + x, p[1] + y), s, font=f, fill='#101010', anchor=an) for x in (-1, 0, 1) for y in (-1, 0, 1)]; d.text(p, s, font=f, fill=c, anchor=an)
    txt((10, 9), 'YOU', g, '#7ab8ff'); txt((40, 8), '06', g2, '#ffffff'); txt((374, 9), 'RIVAL', g, '#ff7a6a', 'ra'); txt((328, 8), '04', g2, '#ffffff', 'ra'); txt((192, 8), '1:42', g2, '#ffd84a', 'ma')
    txt((192, 60), 'YOU TAGGED RIVAL', g, '#8aff6a', 'ma')
    d.rectangle([10, 200, 92, 208], fill='#101010', outline='#c0c0c0'); [d.rectangle([12 + i * 8, 202, 18 + i * 8, 206], fill='#4aa0ff' if i < 7 else '#303030') for i in range(10)]; txt((10, 189), 'POWER', g, '#ffffff')
    # The vest, bottom right, as a little map of where you've been hit; and the crosshair.
    x, y = 192, 108; [d.line(l, fill='#8aff6a') for l in ([(x - 6, y), (x - 2, y)], [(x + 2, y), (x + 6, y)], [(x, y - 6), (x, y - 2)], [(x, y + 2), (x, y + 6)])]
    a = np.asarray(im.resize((W, H), Image.NEAREST), np.float32) / 255; soft = np.stack([np.asarray(im.resize((W, H), Image.BILINEAR), np.float32) / 255], 0)[0]; a = a * .7 + soft * .3; a[4::5] *= .84; a[3::5] *= .94
    return picture(a * 1.06 + blur(a, 12) * .07)


def depth(size):
    """How far away each dot of the picture is, by asking the scene."""
    s = bpy.context.scene; dg = bpy.context.evaluated_depsgraph_get(); c = s.camera; bpy.context.view_layer.update(); f = c.data.view_frame(scene=s); M = c.matrix_world; o = M.translation; w, h = size; a = np.full((h, w), 99., np.float32)
    tr, br, bl, tl = [M.to_3x3() @ v for v in f]
    for j in range(h):
        L, R = tl.lerp(bl, (j + .5) / h), tr.lerp(br, (j + .5) / h); fw = (M.to_3x3() @ V((0, 0, -1)))
        for i in range(w):
            v = L.lerp(R, (i + .5) / w).normalized(); hit, p, *_ = s.ray_cast(dg, o, v)
            if hit: a[j, i] = (p - o).dot(fw)
    return a


# ---- 1983

def vector(k, n):
    for x in ('Board', 'Cloth', 'Skin', 'Hair', 'Shoe', 'Gun', 'Lamp', 'Hit', 'Beam', 'Chrome', 'Wheel', 'Edge'): material(x)
    m = Model('Room'); m.part = 'Room'; tone = {}
    def solid(pts, faces, col, deck=()):
        bm = bmesh.new(); v = [bm.verts.new(p) for p in pts]; [bm.faces.new([v[i] for i in f]) for f in faces]; bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, 'Board', col, smooth=20)
    def pyramid(x, y, w, h, top, col, z=0, turned=0):
        R = turn(z=turned); P = [R @ V((sx * q, sy * q, zz)) + V((x, y, z)) for q, zz in ((w, 0), (top, h)) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        solid(P, [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 6, 7), (3, 2, 1, 0)], col)
    G, Y, C, M_, O = '#2dff6a', '#ffe23b', '#22e0ff', '#ff3df0', '#ff8a1e'
    pyramid(-2.75, 3.9, .95, 1.4, .55, G, turned=20); m.box((2.3, 5.0, 1.05), (1.9, .7, 2.1), 'Board', Y, rot=(0, 0, -8)); m.box((2.3, 4.62, 1.05), (1.3, .05, 1.5), 'Board', Y, rot=(0, 0, -8))
    pyramid(-1.5, 9.2, .9, 1.7, .0001, O, turned=30); pyramid(5.0, 9.4, 1.1, 2.6, .7, C, turned=-20); pyramid(-5.4, 8.0, 1.0, 3.0, .5, M_, turned=15); pyramid(2.4, 13, .8, 2.6, .0001, G); pyramid(-4.4, 15, 1.2, 1.6, .8, Y); pyramid(8.5, 15, 1.5, 3.4, 1, M_, turned=20); pyramid(-9.5, 14, 1.5, 2.4, .001, C)
    m.lathe([(1.2, 0), (.8, .7), (.35, 1.6), (.35, 3.2), (.9, 3.8), (.0, 4.4)], 'Board', RED, (-.6, 18, 0), seg=8)
    obs = [(ob, None) for ob in put(m, True)]
    o = person(poly=1, shirt=RED, legs=RED, skin='#ffd23b', shoes=RED, hair=O, gear=RED, trim='#ff7a86', style='vector', gun=('#ffffff', '#ffffff', '#ffffff'), mygun=(C, C, '#ffffff'), mysleeve=BLUE, myskin='#5fb0ff')
    r, me, beams, spots = people_and_beams(o)
    for q in (r, me):
        for ob in put(q, True):
            N = ob.name; cap = 230 if 'Gun' in N and 'Rival' in N else 260 if 'Gun' in N else 60 if 'Hair' in N else 90 if 'Shoe' in N else 150
            if len(ob.data.polygons) > cap and not ('Gun' in N and 'Mine' in N): x = ob.modifiers.new('d', 'DECIMATE'); x.ratio = cap / len(ob.data.polygons)
            obs.append((ob, 'who'))
    camera('vector'); s = bpy.context.scene; s.render.resolution_x, s.render.resolution_y = W, H; bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get(); eye = EYE; lines = []; floor = '#1a49ff'
    def seen(p, slack): d = eye - p; hit, q, *_ = s.ray_cast(dg, p + d.normalized() * slack, d.normalized(), distance=d.length - slack - .03); return not hit
    def stroke(a, b, col, w=1.0, slack=.02, steps=None):
        """A line in the world, with whatever stands in front of it taken out."""
        n_ = steps or max(2, int((a - b).length / max(.02, (eye - a).length * .012))); run = None; pts = [a.lerp(b, i / n_) for i in range(n_ + 1)]
        ok = [(inv @ p).z < -.15 and seen(p, slack) for p in pts]
        for i, y in enumerate(ok + [False]):
            if y and run is None: run = i
            if not y and run is not None:
                if i - 1 > run: lines.append((onscreen2(pts[run]), onscreen2(pts[i - 1]), col, w))
                run = None
    cam = s.camera; inv = cam.matrix_world.inverted(); fl = cam.data.lens / 36 * W
    def onscreen2(p): q = inv @ p; return W / 2 + q.x / -q.z * fl, H / 2 - q.y / -q.z * fl
    for i in range(-14, 15): stroke(V((i * 1.5, .6, 0)), V((i * 1.5, 40, 0)), floor, .7, .03, 90)
    for j in range(1, 27): stroke(V((-24, j * 1.5, 0)), V((24, j * 1.5, 0)), floor, .7, .03, 160)
    for ob, who in obs:
        ev = ob.evaluated_get(dg); me_ = ev.to_mesh(); bm = bmesh.new(); bm.from_mesh(me_); bm.normal_update(); L = bm.loops.layers.float_color.get('Col') or bm.loops.layers.color.get('Col')
        for e in bm.edges:
            fs = e.link_faces
            if not fs: continue
            face = [(eye - f.calc_center_median()).dot(f.normal) > 0 for f in fs]
            if not any(face): continue
            rim = len(fs) < 2 or face[0] != face[1]; bend = len(fs) == 2 and e.calc_face_angle(0) > (.6 if who and 'Gun' not in ob.name else .5)
            if not (rim or bend): continue
            q = e.link_loops[0][L]; col = tuple(q[:3]); col = np.where(np.array(col) < .0031, np.array(col) * 12.92, 1.055 * np.power(np.maximum(col, 1e-9), 1 / 2.4) - .055); a, b = e.verts[0].co.copy(), e.verts[1].co.copy()
            nn = sum((f.normal for f in fs), V()) * .004; stroke(a + nn, b + nn, tuple(col), (1.0 if rim else .38) if who else 1.0, .012 if who else .03, (40 if 'Mine' in ob.name else 6) if who else None)
        bm.free(); ev.to_mesh_clear()
    a = ink(lines); r2 = random.Random(5); extra = []
    for _ in range(90): x, y = r2.random() * W, r2.random() * H * .46; extra.append(((x, y), (x + 1, y), '#8fb0ff', r2.uniform(.3, 1)))
    hz = onscreen2(V((0, 4000, 0)))[1]; pts = [(-40, hz)]  # hills on the horizon, and a moon
    while pts[-1][0] < W + 80: pts.append((pts[-1][0] + r2.uniform(50, 130), hz - r2.uniform(8, 100)))
    s0 = [(p, q, floor, .8) for p, q in zip(pts, pts[1:])] + [((0, hz), (W, hz), floor, .8)]; cx, cy = 1330, 190
    s0 += [((cx + math.cos(i / 24 * 6.283) * 95, cy + math.sin(i / 24 * 6.283) * 95), (cx + math.cos((i + 1) / 24 * 6.283) * 95, cy + math.sin((i + 1) / 24 * 6.283) * 95), '#c8d4ff', .8) for i in range(24)]
    for u, v, R in ((-30, -20, 24), (35, 25, 32), (-20, 50, 13)): s0 += [((cx + u + math.cos(i / 8 * 6.283) * R, cy + v + math.sin(i / 8 * 6.283) * R * .9), (cx + u + math.cos((i + 1) / 8 * 6.283) * R, cy + v + math.sin((i + 1) / 8 * 6.283) * R * .9), '#c8d4ff', .55) for i in range(8)]
    cover = np.asarray(silhouette(s, dg, (W // 4, H // 4)).resize((W, H)), np.float32)[..., None] / 255
    a += ink(extra + s0) * (1 - cover)
    hud = []; m0, hit, m1, far = spots; sp = onscreen2
    far = m1.lerp(far, (m1.y - .9) / (m1.y - far.y))
    hud += [(sp(m0), sp(hit), '#4aa8ff', 3.2), (sp(m1), sp(far), '#ff3a4a', 3.2)]; p = sp(hit)
    for i in range(16): q = (i + .5) / 16 * 6.283; R = (100, 62)[i % 2]; hud.append(((p[0] + math.cos(q) * 30, p[1] + math.sin(q) * 30), (p[0] + math.cos(q) * R, p[1] + math.sin(q) * R), '#ffffff' if i % 2 else '#4aa8ff', 1.5))
    from HersheyFonts import HersheyFonts
    hf = HersheyFonts(); hf.load_default_font('futural')
    def say(t, x, y, h, col, anchor=0, w=1.2):
        hf.normalize_rendering(h); L = [l for l in hf.lines_for_text(t)]; x1 = max(max(u[0], v[0]) for u, v in L); x0 = min(min(u[0], v[0]) for u, v in L); y0 = min(min(u[1], v[1]) for u, v in L); dx = x - (x0 + (x1 - x0) * anchor)
        hud.extend(((u[0] + dx, y + h - (u[1] - y0)), (v[0] + dx, y + h - (v[1] - y0)), col, w) for u, v in L)
    say('YOU', 60, 50, 34, '#4aa8ff'); say('6', 60, 105, 84, '#4aa8ff', 0, 1.7); say('RIVAL', W - 60, 50, 34, RED, 1); say('4', W - 60, 105, 84, RED, 1, 1.7); say('1:42', W / 2, 50, 64, G, .5, 1.5); say('TAGGED', 480, 250, 84, Y, .5, 1.7); say('POWER', 60, 955, 26, '#4aa8ff')
    for i in range(10): x = 60 + i * 30; hud += [((x, 1000), (x + 20, 1000), '#4aa8ff', .8), ((x, 1030), (x + 20, 1030), '#4aa8ff', .8), ((x, 1000), (x, 1030), '#4aa8ff', .8), ((x + 20, 1000), (x + 20, 1030), '#4aa8ff', .8)] + ([((x + 5 * j, 1003), (x + 5 * j, 1027), '#4aa8ff', 1.2) for j in (1, 2, 3)] if i < 7 else [])
    x, y = W / 2, H / 2; hud += [((x + u * 26, y + v * 26), (x + u * 9, y + v * 9), G, 1.1) for u, v in ((1, 0), (-1, 0), (0, 1), (0, -1))]
    a += ink(hud); a = a + blur(a, 5) * .9 + blur(a, 18) * .7 + blur(a, 60) * .5; a += np.array([.006, .008, .016])
    # The tube bulges.
    from scipy.ndimage import map_coordinates
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32); u, v = (xx / W - .5) * 2, (yy / H - .5) * 2; kx, ky = u * (1 + .018 * v * v), v * (1 + .03 * u * u); a = np.stack([map_coordinates(a[..., i], [(ky + 1) / 2 * H, (kx + 1) / 2 * W], order=1, cval=0) for i in range(3)], -1)
    return picture(1 - np.exp(-a * 2.1))


def silhouette(s, dg, size):
    z = depth(size); return Image.fromarray(((z < 60) * 255).astype(np.uint8))


def ink(lines, ss=2):
    """Strokes as a beam draws them: light adds up where they cross, and the ends burn brighter."""
    out = np.zeros((H, W, 3), np.float32)
    by = {}
    for a, b, c, w in lines: by.setdefault((c if isinstance(c, str) else tuple(round(float(v), 3) for v in c), round(w, 1)), []).append((a, b))
    for (c, w), L in by.items():
        m = Image.new('L', (W * ss, H * ss)); d = ImageDraw.Draw(m); t = max(1, round(1.9 * ss * max(.8, w ** .7)))
        for a, b in L:
            d.line([a[0] * ss, a[1] * ss, b[0] * ss, b[1] * ss], fill=int(255 * min(1, .35 + .65 * w)), width=t)
            if w > .7: [d.ellipse([p[0] * ss - t * .75, p[1] * ss - t * .75, p[0] * ss + t * .75, p[1] * ss + t * .75], fill=255) for p in (a, b)]
        out += np.asarray(m.resize((W, H), Image.BOX), np.float32)[..., None] / 255 * (np.array(kit.rgb(c) if isinstance(c, str) else c, np.float32) * .93 + .07)
    return out


LOOKS = dict(mall=mall, vector=vector, disc=disc, disco=disco)
if __name__ == '__main__':
    which = list(LOOKS) if sys.argv[1] == 'all' else [sys.argv[1]]
    k, n = float(sys.argv[2]) if len(sys.argv) > 2 else 1, int(sys.argv[3]) if len(sys.argv) > 3 else 160
    os.makedirs(OUT, exist_ok=True)
    for w in which:
        kit.clear(); MAT.clear(); LOOKS[w](k, n).save(os.path.join(os.environ.get('SHOTS', OUT), f'{list(LOOKS).index(w) + 1}-{w}.jpg'), quality=91)
