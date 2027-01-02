"""Paints the living room's pictures into Assets/Resources/Den: python3 textures.py [name ...]"""
import math, os, random, sys
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageEnhance, ImageFilter, ImageFont
HERE = os.path.dirname(os.path.abspath(__file__))
RES = os.path.join(HERE, '..', '..', 'Assets', 'Resources')
OUT = os.path.join(RES, 'Den')
os.makedirs(OUT, exist_ok=True)

SHEET = 2048
FONT = lambda name, s: ImageFont.truetype(os.path.join(RES, 'Fonts', name), s)
BIG = lambda s: FONT('DelaGothicOne-Regular.ttf', s)
PLAIN = lambda s: FONT('Outfit-SemiBold.ttf', s)


def hexed(h): return tuple(int(h.lstrip('#')[i:i + 2], 16) for i in (0, 2, 4))


def noise(w, h, seed, scale, wrap=True):
    r = np.random.default_rng(seed).random((max(2, h // scale), max(2, w // scale))).astype(np.float32)
    if wrap: r = np.pad(r, ((2, 2), (2, 2)), 'wrap')
    im = Image.fromarray(r).resize(((w // scale + 4) * scale, (h // scale + 4) * scale) if wrap else (w, h), Image.BICUBIC)
    return np.asarray(im, np.float32)[2 * scale:2 * scale + h, 2 * scale:2 * scale + w] if wrap else np.asarray(im, np.float32)


def ramp(w, h, stops, across=False):
    t = np.linspace(0, 1, w if across else h)
    col = np.array([hexed(c) for _, c in stops], np.float32)
    line = np.stack([np.interp(t, [s[0] for s in stops], col[:, i]) for i in range(3)], -1)
    a = np.broadcast_to(line[None] if across else line[:, None], (h, w, 3))
    return Image.fromarray(a.astype(np.uint8))


def fit(font, words, width, size):
    while size > 6 and font(size).getbbox(words)[2] > width: size -= 2
    return font(size)


def art(game):
    """The picture of a mini-game, from its cover or its menu tile."""
    cover = os.path.join(HERE, '..', 'AirHockey', 'covers', game + '.jpg')
    if os.path.exists(cover): return Image.open(cover).convert('RGB')
    im = None
    for k in range(3):
        if k and not os.path.exists(os.path.join(RES, game, f'Menu{k}.png')): break
        a = Image.open(os.path.join(RES, game, f'Menu{k}.png')).convert('RGBA')
        if im is None: im = a
        else: im.alpha_composite(a)
    return im.convert('RGB')


def filled(im, w, h, x=0.5, y=0.5):
    """Cut to fill a frame; x, y: which part stays."""
    k = max(w / im.width, h / im.height)
    im = im.resize((max(w, round(im.width * k)), max(h, round(im.height * k))), Image.LANCZOS)
    l, t = round((im.width - w) * x), round((im.height - h) * y)
    return im.crop((l, t, l + w, t + h))


def store(name, rgb, alpha=None, size=None):
    im = rgb if isinstance(rgb, Image.Image) else Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8))
    im = im.convert('RGB')
    if alpha is not None:
        im.putalpha(alpha if isinstance(alpha, Image.Image) else Image.fromarray(np.clip(alpha, 0, 255).astype(np.uint8)))
    im.save(os.path.join(OUT, name + '.png'), optimize=True)
    print(name, im.size, os.path.getsize(os.path.join(OUT, name + '.png')) >> 10, 'KB', flush=True)


def bumps(name, height, strength):
    """height: 0 to 1. A normal map that repeats."""
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength
    n = np.stack([-dx, dy, np.ones_like(dx)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True)
    store(name + 'Bumps', n * 127.5 + 127.5)


# ---------------------------------------------------------------- what's on floors, walls and furniture

def Carpet():
    """Beige pile with a fleck of everything that was ever dropped on it."""
    n = 1024
    pile = noise(n, n, 1, 2) * 0.5 + noise(n, n, 2, 4) * 0.5
    big = noise(n, n, 3, 128)
    base = np.array(hexed('#9a8468'), np.float32)
    a = base * (0.72 + 0.42 * pile + 0.12 * (big - 0.5))[..., None]
    fleck = noise(n, n, 4, 2)
    a = np.where((fleck > 0.9)[..., None], a * [0.72, 0.68, 0.68], a); a = np.where((fleck < 0.09)[..., None], a * [1.18, 1.13, 1.05], a)
    store('Carpet', a, 90 + 60 * pile); bumps('Carpet', pile * 0.7 + noise(n, n, 5, 16) * 0.3, 2.2)


def Wallpaper():
    """Cream and sage stripes, with a little shape floating in every other one."""
    n = 1024
    im = Image.new('RGB', (n, n), hexed('#d9cba4')); d = ImageDraw.Draw(im)
    for i in range(8):
        x = i * 128
        if i % 2 == 0: d.rectangle((x, 0, x + 127, n), fill=hexed('#cdbd92'))
        d.line((x + 1, 0, x + 1, n), fill=hexed('#b7a67a'), width=3)
        d.line((x + 8, 0, x + 8, n), fill=hexed('#e6dcbd'), width=2)
    for i in range(4):
        for j in range(8):
            x, y = i * 256 + (64 if j % 2 else 192), j * 128 + 64
            c = hexed(['#a9594a', '#4f7f78', '#a9594a', '#7a6aa0'][(i + j) % 4])
            k = (i * 3 + j) % 3
            if k == 0: d.polygon([(x, y - 15), (x + 14, y + 11), (x - 14, y + 11)], outline=c, width=3)
            elif k == 1: d.line([(x - 21, y + 5), (x - 9, y - 7), (x + 3, y + 5), (x + 15, y - 7), (x + 25, y + 4)], fill=c, width=4, joint='curve')
            else: d.ellipse((x - 9, y - 9, x + 9, y + 9), outline=c, width=3)
    a = np.asarray(im, np.float32) * (0.955 + 0.06 * noise(n, n, 7, 4) + 0.03 * noise(n, n, 8, 128))[..., None]
    store('Wallpaper', a, 128 + 30 * noise(n, n, 9, 64)); bumps('Wallpaper', noise(n, n, 10, 4) * 0.5 + np.asarray(im.convert('L'), np.float32) / 255, 1.2)


def Rug():
    """The bus-seat rug: 2.6 x 1.8 m."""
    w, h = 1536, 1064
    r = random.Random(12)
    im = Image.new('RGB', (w, h), hexed('#1d2a4d')); d = ImageDraw.Draw(im)
    tones = ['#e4528f', '#1fb0a6', '#f0b429', '#7a4fd0', '#e8653a']
    for i in range(230):
        x, y, s, c = r.randrange(w), r.randrange(h), r.uniform(26, 84), hexed(r.choice(tones))
        a = r.uniform(0, 6.28); rot = lambda px, py: (x + px * math.cos(a) - py * math.sin(a), y + px * math.sin(a) + py * math.cos(a))
        k = r.randrange(6)
        if k == 0: d.polygon([rot(0, -s), rot(s * .8, s * .6), rot(-s * .8, s * .6)], fill=c)
        elif k == 1: d.line([rot(-s * 1.3 + j * s * .52, (-1) ** j * s * .3) for j in range(6)], fill=c, width=13, joint='curve')
        elif k == 2: d.ellipse((x - s * .6, y - s * .6, x + s * .6, y + s * .6), outline=c, width=13)
        elif k == 3: d.polygon([rot(-s, -s * .22), rot(s, -s * .22), rot(s, s * .22), rot(-s, s * .22)], fill=c)
        elif k == 4:
            for j in range(9): q = rot((j % 3 - 1) * s * .5, (j // 3 - 1) * s * .5); d.ellipse((q[0] - 7, q[1] - 7, q[0] + 7, q[1] + 7), fill=c)
        else: d.arc((x - s, y - s, x + s, y + s), math.degrees(a), math.degrees(a) + 200, fill=c, width=15)
    for i, (c, m) in enumerate((('#141b33', 0), ('#f0b429', 40), ('#141b33', 54), ('#1fb0a6', 82), ('#1d2a4d', 90))):
        q = 0 if i == 0 else m
        e = [0, 40, 54, 82, 90, 98][i + 1]
        for x0, y0, x1, y1 in ((q, q, w - q, e), (q, h - e, w - q, h - q), (q, q, e, h - q), (w - e, q, w - q, h - q)): d.rectangle((x0, y0, x1, y1), fill=hexed(c))
    a = np.asarray(im.filter(ImageFilter.GaussianBlur(0.8)), np.float32)
    knots = noise(w, h, 21, 2)
    rows = 0.94 + 0.06 * np.sin(np.arange(w) * math.pi / 3)[None]
    store('Rug', a * (0.68 + 0.34 * knots + 0.1 * noise(w, h, 22, 64))[..., None] * rows[..., None], 60 + 60 * knots)


def Plaid():
    """The couch: autumn colours, scratchy."""
    n = 1024
    def lines(seq):
        t = np.zeros((n, 3), np.float32); at = 0
        for wide, c in seq: t[at:at + wide] = hexed(c); at += wide
        assert at == n, at
        return t
    seq = [(180, '#7d3b28'), (24, '#d8b878'), (60, '#3f4a2e'), (24, '#d8b878'), (180, '#7d3b28'), (44, '#4a2417'), (180, '#a4643a'), (24, '#3f4a2e'), (84, '#c98f4c'), (24, '#3f4a2e'), (156, '#a4643a'), (44, '#4a2417')]
    v = lines(seq)
    x, y = np.meshgrid(np.arange(n), np.arange(n))
    over = ((x + y) // 4 % 2)[..., None]  # a twill: threads of one way over those of the other
    a = np.where(over, v[None, :, :], v[:, None, :]) * 0.62 + (v[None] + v[:, None]) * 0.19
    t = noise(n, n, 31, 2)
    store('Plaid', a * (0.8 + 0.34 * t)[..., None], 60 + 60 * t); bumps('Plaid', over[..., 0] * 0.35 + t * 0.6, 1.4)


def Quilt():
    """Patchwork, thrown over the back of the couch."""
    n, k = 1024, 8
    r = random.Random(4)
    im = Image.new('RGB', (n, n)); d = ImageDraw.Draw(im); s = n // k
    tones = ['#b23a2e', '#2f5d8a', '#e0a93a', '#3f7a4d', '#e9ddc0', '#8a4a86', '#d9743a', '#24324f']
    lift = np.ones((n, n), np.float32)
    for i in range(k):
        for j in range(k):
            x, y = i * s, j * s; a, b = r.sample(tones, 2)
            d.rectangle((x, y, x + s, y + s), fill=hexed(a)); kind = (i + j * 3) % 4
            if kind == 0: d.polygon([(x, y), (x + s, y), (x, y + s)], fill=hexed(b))
            elif kind == 1: d.polygon([(x + s / 2, y + 12), (x + s - 12, y + s / 2), (x + s / 2, y + s - 12), (x + 12, y + s / 2)], fill=hexed(b))
            elif kind == 2:
                for q in range(0, s, 32): d.rectangle((x + q, y, x + q + 15, y + s), fill=hexed(b))
            else:
                for qx in range(16, s, 32):
                    for qy in range(16, s, 32): d.ellipse((x + qx - 6, y + qy - 6, x + qx + 6, y + qy + 6), fill=hexed(b))
            u = np.abs(np.linspace(-1, 1, s)); lift[y:y + s, x:x + s] = 1 - 0.5 * np.maximum(u[None], u[:, None]) ** 6
    for i in range(k + 1):
        for j in range(0, n, 18):
            for q in (6, -6): d.line((i * s + q, j, i * s + q, j + 9), fill=hexed('#f4ecd6'), width=2); d.line((j, i * s + q, j + 9, i * s + q), fill=hexed('#f4ecd6'), width=2)
    t = noise(n, n, 41, 2)
    store('Quilt', np.asarray(im, np.float32) * (lift * (0.84 + 0.22 * t))[..., None], 50 + 60 * t)


# ---------------------------------------------------------------- what clothes are made of: colours, or how much of the second colour

def Stripes():
    n = 256; y = np.arange(n) % 128
    m = np.broadcast_to(((y > 26) & (y < 74))[:, None] * 255.0, (n, n))
    store('Stripes', np.repeat(m[..., None], 3, 2))


def Jazz():
    """The paper cup of the decade."""
    n = 1024
    im = Image.new('RGB', (n * 3, n * 3), hexed('#f2efe6')); d = ImageDraw.Draw(im)
    r = random.Random(9)
    for i in range(16):
        x, y = r.randrange(n), r.randrange(n); lean = r.uniform(-0.3, 0.3)
        for c, wide, off, big in (('#1fa9b8', 58, 0, 1.0), ('#6b35a8', 13, 34, 0.9)):
            pts = [(q * 42 - 230, (-1) ** q * 46 * big * (0.5 + q / 14) + q * 42 * lean + off) for q in range(12)]
            for ox in range(3):
                for oy in range(3): d.line([(x + ox * n + a, y + oy * n + b) for a, b in pts], fill=hexed(c), width=wide, joint='curve')
    im = im.crop((n, n, 2 * n, 2 * n)).filter(ImageFilter.GaussianBlur(0.9)).resize((512, 512), Image.LANCZOS)
    store('Jazz', im)


def TieDye():
    """Two swirls, in every colour the bucket had."""
    n = 512; x, y = np.meshgrid(np.arange(n) / n, np.arange(n) / n); wob = noise(n, n, 71, 64) - 0.5; fine = noise(n, n, 72, 16) - 0.5
    near = lambda a, c: (a - c + 0.5) % 1.0 - 0.5
    r1, a1 = np.hypot(near(x, 0.25), near(y, 0.30)), np.arctan2(near(y, 0.30), near(x, 0.25)); r2, a2 = np.hypot(near(x, 0.75), near(y, 0.80)), np.arctan2(near(y, 0.80), near(x, 0.75))
    one = r1 < r2; r, a = np.where(one, r1, r2), np.where(one, a1, -a2); t = (a / (2 * math.pi) * 2 + r * 4.2 + wob * 0.5 + fine * 0.12) % 1.0
    tones = np.array([hexed(c) for c in ('#f7d23a', '#f0862c', '#e23a6a', '#8a3ab8', '#2a6fd8', '#2ab8a8', '#7ac83a', '#f7d23a')], np.float32); at = t * 7; i = at.astype(int) % 7; k = (at - np.floor(at))[..., None]; k = np.clip((k - 0.25) * 2, 0, 1)
    c = tones[i] * (1 - k) + tones[i + 1] * k; seam = np.exp(-((r1 - r2) / 0.03) ** 2)
    streak = np.clip(np.abs(np.sin(a * 9 + wob * 9 + r * 20)) ** 14 + seam * 0.35, 0, 1)[..., None] * 0.55
    store('TieDye', c * (1 - streak) + 246 * streak)


def Camo():
    n = 512; out = np.full((n, n, 3), hexed('#7d8450'), np.float32)
    for seed, c, much in ((81, '#4d5a32', 0.52), (82, '#5e4630', 0.60), (83, '#262b1e', 0.66)): out[noise(n, n, seed, 64) * 0.72 + noise(n, n, seed + 10, 32) * 0.28 > much] = hexed(c)
    im = Image.fromarray(out.astype(np.uint8)).filter(ImageFilter.ModeFilter(9)); store('Camo', np.asarray(im, np.float32) * (0.90 + 0.18 * noise(n, n, 84, 2))[..., None])


def Leopard():
    """Fake."""
    n = 512; r = random.Random(12); spots = []
    while len(spots) < 62:  # not on top of each other
        p = (r.random(), r.random())
        if all(math.hypot((p[0] - q[0] + 0.5) % 1 - 0.5, (p[1] - q[1] + 0.5) % 1 - 0.5) > 0.098 for q in spots): spots.append(p)
    shapes = [[(r.uniform(0, 360), r.uniform(60, 110)) for _ in range(3)] + [r.uniform(0.8, 1.15)] for _ in spots]
    im = Image.new('RGB', (n * 3, n * 3), hexed('#d49a52')); d = ImageDraw.Draw(im)
    for (x, y), (*arcs, size) in zip(spots, shapes):
        for ox in (-1, 0, 1):
            for oy in (-1, 0, 1):
                cx, cy, q = (x + ox) * n * 3, (y + oy) * n * 3, 74 * size
                d.ellipse((cx - q * 0.72, cy - q * 0.62, cx + q * 0.72, cy + q * 0.62), fill=hexed('#a4622a'))
                for a, w in arcs: d.arc((cx - q, cy - q * 0.9, cx + q, cy + q * 0.9), a, a + w, fill=hexed('#26170f'), width=int(30 * size))
    im = im.resize((n, n), Image.LANCZOS); store('Leopard', np.asarray(im, np.float32) * (0.86 + 0.26 * noise(n, n, 91, 2))[..., None]); bumps('Leopard', noise(n, n, 91, 2) * 0.6 + noise(n, n, 92, 4) * 0.4, 1.8)


def Checker():
    """How much of the second colour."""
    n = 256; x, y = np.meshgrid(np.arange(n), np.arange(n)); store('Checker', np.repeat((((x // 64 + y // 64) % 2) * 255.0)[..., None], 3, 2))


def Tartan():
    n = 256; line = np.zeros(n); line[40:104] = 0.55; line[116:124] = 0.9; line[168:176] = 0.55; line[184:192] = 0.55
    x, y = np.meshgrid(np.arange(n), np.arange(n)); a = np.clip(line[None] * 0.62 + line[:, None] * 0.62, 0, 1) * (0.88 + 0.12 * ((x + y) // 2 % 2)); store('Tartan', np.repeat((a * 255.0)[..., None], 3, 2))


def Cow():
    n = 512; a = noise(n, n, 97, 128) * 0.8 + noise(n, n, 98, 32) * 0.2; im = Image.fromarray(((a > 0.56) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(5)).point(lambda v: 255 if v > 127 else 0).filter(ImageFilter.GaussianBlur(0.8))
    store('Cow', np.repeat(np.asarray(im, np.float32)[..., None], 3, 2))


KNIT = [  # one row of stitches after the other: r red, g green, w white, y yellow, b blue
    'rrrrrrrrrrrrrrrr', 'wwrrwwrrwwrrwwrr', 'rwwrrwwrrwwrrwwr', 'rrwwrrwwrrwwrrww', 'rrrrrrrrrrrrrrrr', 'gggggggggggggggg', 'wwwwwwwwwwwwwwww', 'wwwgwwwwwwwgwwww', 'wwgggwwwwwgggwww', 'wwgggwwwwwgggwww', 'wgggggwwwgggggww',
    'wwgggwwwwwgggwww', 'wgggggwwwgggggww', 'gggggggwgggggggw', 'wwwrwwwwwwwrwwww', 'wwwrwwwwwwwrwwww', 'wwwwwwwwwwwwwwww', 'gggggggggggggggg', 'bbbbbbbbbbbbbbbb', 'bbbybbbbbbbwbbbb', 'bybybybbbwbwbwbb', 'bbyyybbbbbwwwbbb', 'byyyyybbbwwwwwbb',
    'bbyyybbbbbwwwbbb', 'bybybybbbwbwbwbb', 'bbbybbbbbbbwbbbb', 'bbbbbbbbbbbbbbbb', 'rrrrrrrrrrrrrrrr', 'yryryryryryryryr', 'ryryryryryryryry', 'rrrrrrrrrrrrrrrr', 'gwgwgwgwgwgwgwgw']


def Knit():
    """Trees, stars and good intentions, stitch by stitch."""
    k = 32; n = 16 * k; tones = dict(r='#b02a2a', g='#1f6b45', w='#f0e8d4', y='#f0b429', b='#22427a'); im = Image.new('RGB', (n * 2, n * 2)); d = ImageDraw.Draw(im); up = np.zeros((n, n), np.float32)
    for j, row in enumerate(KNIT):
        for i, c in enumerate(row):
            x, y, w, h = i * 2 * k, j * k, 2 * k, k; tone = np.array(hexed(tones[c])); d.rectangle((x, y, x + w, y + h), fill=tuple((tone * 0.72).astype(int)))
            for s in (-1, 1): m_ = x + w / 2; d.polygon([(m_ + s * 1, y + h * 0.42), (m_ + s * w * 0.46, y - h * 0.10), (m_ + s * w * 0.46, y + h * 0.62), (m_ + s * 1, y + h * 1.12)], fill=tuple((tone * (1.0 if s > 0 else 0.93)).astype(int)))
    im = im.resize((n, n), Image.LANCZOS); store('Knit', np.asarray(im, np.float32)); g = np.asarray(im.convert('L'), np.float32) / 255; x, y = np.meshgrid(np.arange(n), np.arange(n)); bumps('Knit', np.abs(np.sin(x * math.pi / k)) * 0.7 + 0.3 * np.abs(np.sin(y * math.pi * 2 / k)), 1.8)


def Denim():
    n = 512
    x, y = np.meshgrid(np.arange(n), np.arange(n))
    t = ((x + 2 * y) % 8 < 3) * 0.22 + noise(n, n, 51, 2) * 0.3 + noise(n, n, 52, 32) * 0.3
    v = 104 + 110 * (t - 0.36)
    store('Denim', np.stack([v * 1.0, v * 1.0, v * 1.02], -1)); bumps('Denim', t, 1.6)


def Hair():
    """Strands, running up and down."""
    n = 512
    t = sum(np.asarray(Image.fromarray(np.tile(np.random.default_rng(61 + i).random((max(2, n // tall), n // wide)).astype(np.float32), (1, 1))).resize((n, n), Image.BICUBIC), np.float32) * k for i, (wide, tall, k) in enumerate(((2, 128, 0.4), (4, 256, 0.35), (16, 256, 0.25))))
    v = 128 * (0.62 + 0.76 * t)
    store('Hair', np.stack([v, v, v], -1), 90 + 90 * t); bumps('Hair', t, 2.6)


# ---------------------------------------------------------------- the big picture sheets

import json
CELLS = None


def cells():
    global CELLS
    if CELLS is None:
        # base.py has the list, but needs Blender for the rest: take just that part of it.
        src = open(os.path.join(HERE, 'base.py')).read()
        env = {}
        exec(src[src.index('SHEET = 2048'):src.index('def cell(name')], env)
        CELLS = env['CELL']
    return CELLS


def sheet(kind, makers):
    im = Image.new('RGB', (SHEET, SHEET), (40, 38, 40)); shine = Image.new('L', (SHEET, SHEET), 128)
    for name, (k, x, y, w, h) in cells().items():
        if k != kind: continue
        fn = next((f for key, f in makers if name.startswith(key)), None)
        if fn is None: print('nothing for', name); continue
        made = fn(name, w, h)
        im.paste(made.convert('RGB').resize((w, h), Image.LANCZOS) if made.size != (w, h) else made.convert('RGB'), (x, y))
    return im, shine


FILMS = {  # poster: (title, what it says over it, colour, cut)
    'DeadAir': ('DEAD AIR', 'SOMETHING CAME ABOARD', '#8dffb0', 0.5), 'Broadside': ('BROADSIDE', 'TWO SHIPS. ONE SEA.', '#ffd58a', 0.3), 'Sunrise': ('UNTIL SUNRISE', 'DON\'T LET THE FIRE GO OUT', '#ff9a4a', 0.75),
    'Aces': ('ACE HIGH', 'THE SKY HAS ROOM FOR ONE', '#ffffff', 0.72), 'Apex': ('APEX RUSH', 'NO BRAKES. NO MERCY.', '#ff5ad8', 0.12), 'Zombies': ('GRAVE SHIFT', 'THEY DON\'T TAKE BREAKS', '#8dff5a', 0.62),
    'Tightrope': ('TIGHTROPE', 'LOOK UP. NEVER DOWN.', '#ffe27a', 0.5), 'Masquerade': ('MASQUERADE', 'ONE OF THEM IS YOU', '#ffcf6a', 0.5),
    # On Films.png:
    'Taken': ('TAKEN', 'FIRST IT FLIES. THEN IT LANDS.', '#b8ff5a', 0.5), 'Train': ('LAST TRAIN', 'THREE MOVES. BOTH AT ONCE.', '#ffd24a', 0.2), 'Hang': ('HANG TIME', "IT'S A LONG WAY DOWN", '#ff4a3a', 0.42), 'Dress': ('DRESS CODE', "DON'T BE THERE WHEN IT LANDS", '#5affd2', 0.72),
    'Fair': ("POP 'EM", 'YOU BROUGHT GUNS TO A DART GAME', '#ff5a4a', 0.12), 'Posts': ('POST HASTE', 'TWO OLD MASTERS. FOUR WET POSTS.', '#ff6a4a', 0.5), 'Monologue': ('MONOLOGUE', 'FINISH THE SPEECH. OR STOP IT.', '#ff5a6a', 0.92), 'Shoulder': ('HARD SHOULDER', "DON'T SLOW DOWN. DON'T LOOK UP.", '#ff9a3a', 0.45),
}


def poster(name, w, h):
    g = name[6:]
    title, line, tone, cut = FILMS[g]
    im = Image.new('RGB', (w, h), (238, 233, 220))
    pic = filled(art(g), w - 28, h - 28, cut, 0.5)
    pic = ImageEnhance.Contrast(ImageEnhance.Color(pic).enhance(0.92)).enhance(1.08)
    fade = np.interp(np.arange(h - 28) / (h - 28), [0, 0.16, 0.3, 0.6, 0.8, 1], [0.45, 0.85, 1, 1, 0.22, 0.08])[:, None, None]
    pic = Image.fromarray((np.asarray(pic, np.float32) * fade).astype(np.uint8))
    im.paste(pic, (14, 14)); d = ImageDraw.Draw(im)
    d.text((w / 2, 46), line, font=fit(PLAIN, line, w - 90, 30), fill=(240, 236, 226), anchor='mm')
    f = fit(BIG, title, w - 64, 120); y = h - 168
    for off in (6, 3): d.text((w / 2 + off, y + off), title, font=f, fill=(12, 8, 10), anchor='mm')
    d.text((w / 2, y), title, font=f, fill=hexed(tone), anchor='mm')
    small = PLAIN(15); r = random.Random(g)
    names = ['RED BLUE', 'A. PLAYER', 'P. TWO', 'JOY STICK', 'CART RIDGE', 'S. PLITSCREEN', 'BIT CRUSHER', 'CO-OP GRANT', 'HI SCORE', 'REMY MATCH']
    r.shuffle(names)
    for i, t in enumerate(('AN ARENA PICTURES RELEASE', ' · '.join(names[:3]) + ' IN "' + title + '"', 'MUSIC ' + names[3] + '   PICTURE ' + names[4], 'DIRECTED BY ' + names[5])):
        d.text((w / 2, h - 96 + i * 18), t, font=fit(PLAIN, t, w - 80, 15), fill=(190, 184, 176), anchor='mm')
    a = np.asarray(im, np.float32)
    # Folds, and light catching the paper.
    yy, xx = np.mgrid[0:h, 0:w]
    for at, along in ((h / 2, yy), (w / 2, xx)): a *= (1 - 0.13 * np.exp(-((along - at) / 1.6) ** 2) + 0.08 * np.exp(-((along - at - 5) / 3) ** 2))[..., None]
    return Image.fromarray(np.clip(a * (0.97 + 0.05 * noise(w, h, 60 + len(g), 64, False))[..., None], 0, 255).astype(np.uint8))


def magazine(name, w, h):
    i = int(name[3:]); g = ['Spray', 'Square', 'Archery', 'Dump'][i]
    head, tone, lines = [('LEVEL UP!', '#e4528f', ['50 CHEATS INSIDE', 'SPRAY RUSH: FULL MAPS']), ('PIXEL', '#f0b429', ['WHO HITS HARDER?', 'WIN A CONSOLE']), ('PLAYER TWO', '#1fb0a6', ['BEAT YOUR BROTHER', 'BULLSEYE EVERY TIME']), ('LEVEL UP!', '#7a4fd0', ['TRASH OR TREASURE?', 'FREE POSTER'])][i]
    im = filled(art(g), w, h, 0.5, 0.5); d = ImageDraw.Draw(im)
    d.rectangle((0, 0, w, 96), fill=hexed(tone)); d.text((w / 2, 50), head, font=fit(BIG, head, w - 30, 80), fill='white', anchor='mm', stroke_width=3, stroke_fill=(20, 16, 24))
    for k, t in enumerate(lines): d.text((18, h - 92 + k * 38), t, font=fit(PLAIN, t, w - 40, 34), fill='#fff36a' if k == 0 else 'white', stroke_width=3, stroke_fill=(20, 16, 24), anchor='lm')
    d.ellipse((w - 104, 108, w - 14, 198), fill=hexed('#d8352a')); d.text((w - 59, 153), "'96", font=BIG(34), fill='white', anchor='mm')
    return im


def calendar(name, w, h):
    im = Image.new('RGB', (w, h), (244, 240, 230)); d = ImageDraw.Draw(im)
    im.paste(filled(art('Rainbow'), w, h // 2), (0, 0)); d.rectangle((0, h // 2, w, h // 2 + 46), fill=hexed('#c0392f')); d.text((w / 2, h // 2 + 23), 'JULY 1996', font=BIG(30), fill='white', anchor='mm')
    for i in range(35):
        x, y, n = 20 + i % 7 * 49, h // 2 + 56 + i // 7 * 38, i
        d.rectangle((x, y, x + 47, y + 36), outline=(190, 184, 172))
        if 1 <= n <= 31: d.text((x + 6, y + 3), str(n), font=PLAIN(15), fill=(60, 56, 60))
        if n in (5, 12, 19, 26): d.text((x + 27, y + 23), 'GAME', font=PLAIN(11), fill=hexed('#c0392f'), anchor='mm')
        if n < 18 and n >= 1: d.line((x + 6, y + 30, x + 40, y + 8), fill=hexed('#2f5d8a'), width=3)
    return im


def Posters():
    im, _ = sheet('Paper', (('Poster', poster), ('Mag', magazine), ('Calendar', calendar)))
    store('Posters', im, 128 + 0 * noise(SHEET, SHEET, 1, 512))


def Films():
    im, _ = sheet('Film', (('Poster', poster),)); store('Films', im, 128 + 0 * noise(SHEET, SHEET, 1, 512))


SOLD = [('DEAD AIR', '#10231a', '#8dffb0'), ('BROADSIDE', '#1d3a5f', '#ffd58a'), ('UNTIL SUNRISE', '#2a1230', '#ff9a4a'), ('ACE HIGH', '#2c6fb0', '#ffffff'), ('APEX RUSH', '#2a0638', '#ff5ad8'), ('GRAVE SHIFT', '#0d2b16', '#8dff5a'),
        ('THE CURSE', '#1a0a10', '#ff4a3a'), ('CASTLE SIEGE', '#5a5a66', '#ffe27a'), ('WIZARD DUEL', '#2a1a5a', '#a8e8ff'), ('SABER DUEL', '#0a0a12', '#5affea'), ('CRASH TEST', '#e0a020', '#1c1c20'), ('THIN ICE', '#a8d8ec', '#1d3a5f'),
        ('SKYSUNDER', '#24406a', '#ffffff'), ('MASQUERADE', '#3a1020', '#ffcf6a'), ('SUMO RING', '#a02a20', '#fff0c0'), ('SHOWDOWN', '#101a26', '#ff4a3a'), ('HEIST', '#06202a', '#8ae8ff'), ('TIGHTROPE', '#5a3a1a', '#ffe27a'), ("RAINBOW'S END", '#6a3fa0', '#fff36a'), ('DUMPSTER DIVE', '#3f5a2e', '#fff0c0')]
TAPED = ["Summer '94", 'DO NOT TAPE OVER!!', 'Saturday cartoons', 'Birthday party (Mom)', 'Finals - ALL of it', 'X-mas 1995', 'mystery tape ???', 'Practice match', "Dad's fishing show", 'Movies vol. 3', 'High scores PROOF', "Grandma's 70th",
         'Snow day', 'Music videos', 'School play', 'Sleepover 2!!', 'TAPE THIS SUNDAY', 'Road trip', 'blank?', 'Championship']


def spine(name, w, h):
    i = int(name[5:]); r = random.Random(i * 7 + 1)
    if i % 5 in (0, 1, 3) and i // 2 < len(SOLD):
        t, dark, light = SOLD[(i * 3) % len(SOLD)]
        im = ramp(w, h, ((0, dark), (0.5, '#%02x%02x%02x' % tuple(min(255, int(c * 1.35 + 8)) for c in hexed(dark))), (1, dark))); d = ImageDraw.Draw(im)
        d.text((w * 0.46, h / 2 + 1), t, font=fit(BIG, t, w - 150, 40), fill=hexed(light), anchor='mm')
        d.rectangle((0, 0, 40, h), fill=hexed(light)); d.text((20, h / 2), 'VHS', font=PLAIN(17), fill=hexed(dark), anchor='mm')
        d.ellipse((w - 52, 14, w - 16, 50), fill=hexed(light))
        return im
    t = TAPED[(i * 7) % len(TAPED)]
    im = Image.new('RGB', (w, h), (24, 23, 26)); d = ImageDraw.Draw(im)
    d.rounded_rectangle((26, 9, w - 26, h - 9), 5, fill=(240, 236, 222)); band = hexed(r.choice(['#c0392f', '#2f5d8a', '#e0a93a', '#3f7a4d', '#8a4a86']))
    d.rectangle((26, 9, 48, h - 9), fill=band); d.line((60, h - 18, w - 40, h - 18), fill=(170, 190, 214), width=2)
    pen = Image.new('RGBA', (w, h)); ImageDraw.Draw(pen).text((66, h / 2 - 1), t, font=fit(PLAIN, t, w - 130, 32), fill=(30, 40, 96) if i % 2 else (150, 30, 30), anchor='lm')
    pen = pen.transform((w, h), Image.AFFINE, (1, 0.22, -6, r.uniform(-0.012, 0.012), 1, 0), Image.BICUBIC)
    im.paste(pen, (0, 0), pen)
    return im


def gamebox(name, w, h):
    i = int(name[3:]); g, t, tone = [('Apex', 'APEX RUSH', '#ff5ad8'), ('Zombies', 'GRAVE SHIFT', '#8dff5a'), ('Snipers', 'SHOWDOWN', '#ff4a3a'), ('Crown', 'CROWN CLIMB', '#ffc83a'), ('Sumo', 'SUMO RING', '#ff9a4a'), ('Heist', 'HEIST', '#8ae8ff'), ('Skate', 'THIN ICE', '#ffffff'), ('Rainbow', "RAINBOW'S END", '#fff36a')][i]
    im = Image.new('RGB', (w, h), (22, 20, 26)); im.paste(filled(art(g), w - 40, h - 84), (32, 76)); d = ImageDraw.Draw(im)
    d.rectangle((0, 0, 26, h), fill=hexed('#c0392f'))
    side = Image.new('RGBA', (h, 26)); ImageDraw.Draw(side).text((h / 2, 13), 'DUO-16  VIDEO GAME', font=PLAIN(17), fill='white', anchor='mm'); side = side.rotate(90, expand=True); im.paste(side, (0, 0), side)
    d.text((w / 2 + 12, 40), t, font=fit(BIG, t, w - 44, 48), fill=hexed(tone), anchor='mm')
    d.rounded_rectangle((38, h - 36, 100, h - 14), 5, fill='white'); d.text((69, h - 25), '1-2 P', font=PLAIN(15), fill=(20, 20, 24), anchor='mm')
    return im


def pizza(name, w, h):
    im = Image.new('RGB', (w, h), (226, 214, 190)); d = ImageDraw.Draw(im); red = hexed('#b8281e')
    d.rectangle((22, 22, w - 22, h - 22), outline=red, width=7)
    d.ellipse((w / 2 - 128, 92, w / 2 + 128, 348), fill=red); d.ellipse((w / 2 - 104, 116, w / 2 + 104, 324), fill=hexed('#e8b54a'))
    for x, y in ((-46, -50), (36, -62), (58, 14), (-8, 8), (-62, 36), (18, 66)): d.ellipse((w / 2 + x - 21, 220 + y - 21, w / 2 + x + 21, 220 + y + 21), fill=red)
    d.text((w / 2, 60), "PLAYER ONE'S", font=BIG(38), fill=red, anchor='mm'); d.text((w / 2, 396), 'PIZZA', font=BIG(92), fill=red, anchor='mm'); d.text((w / 2, 464), 'HOT · FRESH · CONTINUE?', font=PLAIN(27), fill=red, anchor='mm')
    a = np.asarray(im, np.float32) * (0.93 + 0.1 * noise(w, h, 71, 4, False))[..., None]
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))


def chips(name, w, h):
    back = name.endswith('1')
    im = ramp(w, h, ((0, '#d8261c'), (0.55, '#f07a1a'), (1, '#8a1410'))); d = ImageDraw.Draw(im); r = random.Random(3)
    for i in range(16):
        a = i / 16 * 2 * math.pi; d.polygon([(w / 2, h * .46), (w / 2 + 600 * math.cos(a), h * .46 + 600 * math.sin(a)), (w / 2 + 600 * math.cos(a + .19), h * .46 + 600 * math.sin(a + .19))], fill=(250, 170, 40))
    if back:
        d.rectangle((60, 90, w - 60, h - 110), fill=(246, 240, 226))
        for i in range(12): d.rectangle((80, 112 + i * 23, w - 80 - r.randrange(120), 118 + i * 23), fill=(120, 110, 110))
    else:
        for i in range(9):
            x, y, s, a = 70 + i % 3 * 122 + r.randrange(-20, 20), h * .60 + i // 3 * 52, 54, r.uniform(0, 6)
            d.polygon([(x + s * math.cos(a + k * 2.09), y + s * math.sin(a + k * 2.09)) for k in range(3)], fill=(244, 178, 60), outline=(180, 96, 20))
        tag = Image.new('RGBA', (w, 200)); td = ImageDraw.Draw(tag); f = fit(BIG, 'BOLT!', w - 60, 120)
        td.text((w / 2, 100), 'BOLT!', font=f, fill=(255, 244, 80), anchor='mm', stroke_width=11, stroke_fill=(30, 10, 60)); tag = tag.rotate(8, resample=Image.BICUBIC); im.paste(tag, (0, 70), tag)
        d.text((w / 2, 268), 'NUCLEAR NACHO', font=BIG(27), fill='white', anchor='mm', stroke_width=4, stroke_fill=(30, 10, 60))
    for y in (0, h - 30): d.rectangle((0, y, w, y + 30), fill=(200, 200, 206)); [d.line((x, y, x, y + 30), fill=(150, 150, 158), width=2) for x in range(0, w, 9)]
    return im


def can(name, w, h):
    lime = name == 'Lime'
    im = ramp(w, h, ((0, '#7a120e'), (0.5, '#d8261c'), (1, '#7a120e')) if not lime else ((0, '#1c5a14'), (0.5, '#5ac22a'), (1, '#1c5a14'))); d = ImageDraw.Draw(im)
    for q in (0, w // 2):
        d.polygon([(q, h * .72), (q + w // 2, h * .28), (q + w // 2, h * .44), (q, h * .88)], fill=(246, 240, 226))
        t = 'BLITZ' if lime else 'VOLT'
        d.text((q + w / 4, h * .40), t, font=fit(BIG, t, w // 2 - 40, 84), fill=(246, 240, 226), anchor='mm', stroke_width=5, stroke_fill=(20, 30, 14) if lime else (40, 6, 10))
        d.text((q + w / 4, h * .74), 'LIME SODA' if lime else 'COLA', font=PLAIN(28), fill=(20, 40, 14) if lime else (90, 10, 14), anchor='mm')
    return im


def bits(name, w, h):
    im = Image.new('RGB', (w, h), (30, 30, 34)); d = ImageDraw.Draw(im)
    if name == 'Cart': im.paste(filled(art('Apex'), w, h, 0.5, 0.7), (0, 0)); d.rectangle((0, 0, w, 36), fill=(20, 14, 30)); d.text((w / 2, 18), 'APEX RUSH', font=BIG(26), fill=hexed('#ff5ad8'), anchor='mm')
    elif name == 'Label': d.rectangle((0, 0, w, h), fill=(12, 12, 14)); d.text((w / 2, h / 2), '12:00', font=PLAIN(84), fill=(70, 255, 190), anchor='mm')
    elif name == 'Buttons': d.rectangle((0, 0, w, h), fill=(196, 192, 184)); d.text((w / 2, h / 2), 'DUO-16', font=BIG(50), fill=(92, 63, 160), anchor='mm')
    else: d.rectangle((0, 0, w, h), fill=(26, 26, 30)); d.text((w / 2, h / 2), 'ORBITRON', font=PLAIN(44), fill=(196, 196, 204), anchor='mm')
    return im


def mat(name, w, h):
    im = Image.new('RGB', (w, h), hexed('#6b4a2c')); d = ImageDraw.Draw(im)
    d.rectangle((20, 20, w - 20, h - 20), outline=(28, 20, 16), width=12)
    d.text((w / 2, 140), 'WELCOME', font=fit(BIG, 'WELCOME', w - 120, 130), fill=(28, 20, 16), anchor='mm'); d.text((w / 2, 268), 'PRESS START TO ENTER', font=fit(PLAIN, 'PRESS START TO ENTER', w - 140, 60), fill=(28, 20, 16), anchor='mm')
    a = np.asarray(im, np.float32) * (0.62 + 0.6 * noise(w, h, 81, 2, False))[..., None]
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))


def popcorn(name, w, h):
    """The badge on the carton: cut out round by props.py."""
    im = Image.new('RGB', (w, h), hexed('#f6c33a')); d = ImageDraw.Draw(im)
    d.ellipse((7, 6, w - 8, h - 7), fill=hexed('#f8efda'), outline=hexed('#24408a'), width=5)
    d.text((w / 2, h * .47), 'POPCORN', font=fit(BIG, 'POPCORN', w - 50, 60), fill=hexed('#c4281f'), anchor='mm', stroke_width=1, stroke_fill=hexed('#7a120e')); d.text((w / 2, h * .74), 'HOT & BUTTERY', font=PLAIN(16), fill=hexed('#24408a'), anchor='mm')
    return im


def clock(name, w, h):
    im = Image.new('RGB', (w, h), (244, 238, 222)); d = ImageDraw.Draw(im); c = w / 2
    for i in range(12):
        a = i * math.pi / 6; d.text((c + math.sin(a) * w * .37, c - math.cos(a) * w * .37), str(i or 12), font=PLAIN(26), fill=(40, 34, 40), anchor='mm')
    for a, l, t in ((math.radians(312), 44, 9), (math.radians(144), 64, 6)): d.line((c, c, c + math.sin(a) * l, c - math.cos(a) * l), fill=(30, 26, 32), width=t)
    d.ellipse((c - 7, c - 7, c + 7, c + 7), fill=hexed('#c0392f'))
    return im


def blank(name, w, h): return Image.new('RGB', (w, h), (232, 226, 210))


def arcade(name, w, h):
    im = filled(art('Square'), w, h); return ImageEnhance.Color(im).enhance(1.2)


def Decals():
    im, shine = sheet('Decal', (('Spine', spine), ('Box', gamebox), ('Pizza', pizza), ('Chips', chips), ('Cola', can), ('Lime', can), ('Cart', bits), ('Label', bits), ('Buttons', bits), ('Dial', bits), ('Mat', mat), ('Popcorn', popcorn), ('Marquee', arcade), ('Arcade', arcade), ('Clock', clock), ('Switch', blank), ('Tag', blank)))
    store('Decals', im, shine)


def Prints():
    """What's on people's chests: eight squares, four across. Alpha: where there's ink."""
    s = 512; im = Image.new('RGBA', (s * 4, s * 2))
    def one(i, fn):
        a = Image.new('RGBA', (s, s)); fn(ImageDraw.Draw(a), a); im.paste(a, (i % 4 * s, i // 4 * s))
    def friends(d, a):  # a heart in two halves, one for each of them; number 8, as 0 is no print at all
        t = np.linspace(0, 2 * math.pi, 120); d.polygon([(256 + 13.2 * 16 * math.sin(v) ** 3, 222 - 13.2 * (13 * math.cos(v) - 5 * math.cos(2 * v) - 2 * math.cos(3 * v) - math.cos(4 * v))) for v in t], fill=(214, 44, 78, 255))
        for x, y, size, text in ((150, 170, 94, 'BE'), (358, 170, 94, 'ST'), (180, 256, 58, 'FRI'), (346, 256, 58, 'ENDS')): d.text((x, y), text, font=BIG(size), fill=(252, 246, 236, 255), anchor='mm')
        d.line([(256, 60), (238, 128), (274, 190), (238, 252), (274, 314), (250, 372), (256, 450)], fill=(0, 0, 0, 0), width=15, joint='curve')
    def smiley(d, a):
        d.ellipse((70, 70, 442, 442), fill=(250, 206, 50, 255), outline=(20, 16, 20, 255), width=12)
        for x in (188, 324): d.ellipse((x - 22, 160, x + 22, 252), fill=(20, 16, 20, 255))
        d.arc((140, 150, 372, 372), 15, 165, fill=(20, 16, 20, 255), width=20)
    def arena(d, a):
        for x, c in ((150, '#c23a30'), (362, '#2c6fb0')): d.ellipse((x - 108, 100, x + 108, 316), fill=hexed(c) + (255,)); d.text((x, 206), '1', font=BIG(170), fill=(250, 246, 236, 255), anchor='mm')
        d.text((256, 206), 'v', font=BIG(100), fill=(240, 180, 40, 255), anchor='mm', stroke_width=9, stroke_fill=(26, 24, 30, 255)); d.text((256, 390), 'ARENA', font=BIG(112), fill=(26, 24, 30, 255), anchor='mm')
    def skull(d, a):
        k = (26, 26, 30, 255); d.ellipse((96, 50, 416, 344), fill=k); d.rounded_rectangle((164, 280, 348, 420), 26, fill=k)
        g = (116, 198, 58, 255)
        for x in (186, 326): d.ellipse((x - 46, 164, x + 46, 262), fill=g)
        d.polygon([(256, 256), (232, 304), (280, 304)], fill=g); [d.line((x, 344, x, 420), fill=g, width=9) for x in (210, 256, 302)]
    def alien(d, a):
        g = (126, 240, 130, 255); d.polygon([(256 + 176 * math.cos(t) * (1 if math.sin(t) < 0 else 1 - 0.55 * math.sin(t)), 210 + (150 if math.sin(t) < 0 else 236) * math.sin(t)) for t in np.linspace(0, 6.283, 60)], fill=g)
        for x, r_ in ((176, 24), (336, -24)):
            e = Image.new('RGBA', (180, 180)); ImageDraw.Draw(e).ellipse((30, 54, 150, 126), fill=(18, 12, 30, 255)); e = e.rotate(-r_, resample=Image.BICUBIC); a.paste(e, (x - 90, 140), e)
    def letter(d, a): d.text((256, 256), 'A', font=BIG(440), fill=(240, 180, 41, 255), anchor='mm', stroke_width=18, stroke_fill=(246, 240, 226, 255))
    def dial(d, a):
        d.rounded_rectangle((60, 90, 452, 360), 24, fill=(198, 194, 184, 255)); d.rectangle((94, 122, 418, 326), fill=(12, 20, 60, 255))
        d.text((256, 224), '56k', font=BIG(130), fill=(90, 240, 255, 255), anchor='mm'); d.text((256, 420), 'ONLINE!', font=BIG(76), fill=(250, 246, 236, 255), anchor='mm')
    def champion(d, a):
        g = (240, 180, 41, 255); d.polygon([(150, 80), (362, 80), (340, 250), (256, 300), (172, 250)], fill=g); d.rectangle((234, 290, 278, 360), fill=g); d.rectangle((180, 356, 332, 396), fill=g)
        for x0, x1 in ((84, 176), (336, 428)): d.arc((x0, 100, x1, 220), 0, 360, fill=g, width=20)
        d.text((256, 180), '1', font=BIG(130), fill=(30, 30, 34, 255), anchor='mm'); d.text((256, 446), 'CHAMPION', font=BIG(66), fill=g, anchor='mm')
    for i, fn in enumerate((friends, smiley, arena, skull, alien, letter, dial, champion)): one(i, fn)
    a = np.asarray(im).copy(); holes = a[..., 3] == 0; a[holes, :3] = 128
    Image.fromarray(a).resize((1024, 512), Image.LANCZOS).save(os.path.join(OUT, 'Prints.png'), optimize=True); print('Prints')


SUITS = ('#c8202c', '#1c1c22', '#d8352a', '#1c1c22')


def suit(size, which, tone=None):
    """A heart, a spade (the same upside down, with a foot), a diamond or a club."""
    k = 4; im = Image.new('L', (size * k, size * k)); d = ImageDraw.Draw(im); c, r = size * k / 2, size * k / 34; way = -1 if which == 1 else 1
    if which < 2: d.polygon([(c + 15.5 * r * math.sin(v) ** 3, c - r * (-1 if which == 0 else 2) - way * r * (12.4 * math.cos(v) - 4.8 * math.cos(2 * v) - 2 * math.cos(3 * v) - math.cos(4 * v)) * 0.94) for v in np.linspace(0, 2 * math.pi, 160)], fill=255)
    elif which == 2:  # its sides bend in a little
        q = [(0, -16), (12.6, 0), (0, 16), (-12.6, 0)]; edge = []
        for (x0, y0), (x1, y1) in zip(q, q[1:] + q[:1]):
            for t in np.linspace(0, 1, 12, endpoint=False): b = 1 - 0.14 * math.sin(t * math.pi); edge.append((c + r * b * (x0 + (x1 - x0) * t), c + r * b * (y0 + (y1 - y0) * t)))
        d.polygon(edge, fill=255)
    else:
        for x, y in ((0, -7.6), (-7.9, 2.6), (7.9, 2.6)): d.ellipse((c + (x - 7.4) * r, c + (y - 7.4) * r, c + (x + 7.4) * r, c + (y + 7.4) * r), fill=255)
        d.polygon([(c - 3 * r, c - 3 * r), (c + 3 * r, c - 3 * r), (c + 3 * r, c + 6 * r), (c - 3 * r, c + 6 * r)], fill=255)
    if which in (1, 3): d.polygon([(c, c + 1 * r), (c + 2 * r, c + 9 * r), (c + 7 * r, c + 15 * r), (c - 7 * r, c + 15 * r), (c - 2 * r, c + 9 * r)], fill=255)
    out = Image.new('RGBA', (size, size), hexed(tone or SUITS[which]) + (0,)); out.putalpha(im.resize((size, size), Image.LANCZOS)); return out


def court(rank, which, w, h):
    """Half a jack, queen or king, down to the middle of the card: a head with what belongs on it, over a coat in the colours of their suit."""
    k = 3; im = Image.new('RGB', (w * k, h * k), hexed('#f3e6c4')); d = ImageDraw.Draw(im); c = w * k / 2; ink = hexed('#1c1c22'); gold = hexed('#e2a92e')
    main, other = [('#c8202c', '#2a4f9e'), ('#2b3a78', '#c0392f'), ('#d8652a', '#1f7a6c'), ('#23614a', '#c0392f')][which]; main, other = hexed(main), hexed(other)
    skin, hair = hexed('#f1c9a0'), hexed(('#8a4a22', '#2a2226', '#c98a2c', '#5a3420')[which])
    P = lambda *q: [(c + x * k, y * k) for x, y in q]
    E = lambda x, y, a, b, **f: d.ellipse((c + (x - a) * k, (y - b) * k, c + (x + a) * k, (y + b) * k), **f)
    d.polygon(P((-58, h + 2), (-52, 92), (-26, 76), (26, 76), (52, 92), (58, h + 2)), fill=main, outline=ink, width=2 * k)
    d.polygon(P((-17, 74), (17, 74), (0, h + 8)), fill=hexed('#f7f0de'), outline=ink, width=2 * k)
    for x in (-1, 1):
        d.polygon(P((x * 17, 74), (x * 34, 80), (x * 20, h + 6), (x * 4, h + 6)), fill=other, outline=ink, width=2 * k)
        for y in range(94, h, 16): E(x * 42, y, 3.6, 3.6, fill=gold)
    if rank == 'Q': E(0, 56, 29, 32, fill=hair, outline=ink, width=2 * k)
    else: d.rounded_rectangle((c - 24 * k, 30 * k, c + 24 * k, 72 * k), 9 * k, fill=hair, outline=ink, width=2 * k)
    d.rounded_rectangle((c - 18 * k, 30 * k, c + 18 * k, 78 * k), 17 * k, fill=skin, outline=ink, width=2 * k)
    if rank == 'K':
        d.pieslice((c - 19 * k, 40 * k, c + 19 * k, 88 * k), 0, 180, fill=hair, outline=ink, width=2 * k); d.rounded_rectangle((c - 11 * k, 58 * k, c + 11 * k, 64 * k), 3 * k, fill=hair); d.line(P((-5, 69), (5, 69)), fill=skin, width=3 * k)
    else: d.arc((c - 6 * k, 58 * k, c + 6 * k, 68 * k), 15, 165, fill=hexed('#b03a30'), width=(4 if rank == 'Q' else 3) * k)
    for x in (-7.5, 7.5): E(x, 48, 2.6, 3.2, fill=ink); d.line(P((x - 4, 42), (x + 4, 42)), fill=ink, width=2 * k)
    d.line(P((0, 49), (-2, 57), (2, 57)), fill=hexed('#c98a62'), width=2 * k)
    if rank == 'K':
        d.polygon(P((-27, 35), (-31, 6), (-16, 20), (0, 2), (16, 20), (31, 6), (27, 35)), fill=gold, outline=ink, width=2 * k); d.rectangle((c - 27 * k, 29 * k, c + 27 * k, 36 * k), fill=main, outline=ink, width=k)
        for x, y in ((-31, 6), (0, 3), (31, 6)): E(x, y, 4, 4, fill=other, outline=ink, width=k)
    elif rank == 'Q':
        d.polygon(P((-23, 34), (-25, 17), (-12, 25), (0, 10), (12, 25), (25, 17), (23, 34)), fill=gold, outline=ink, width=2 * k)
        for x, y in ((-25, 16), (0, 9), (25, 16)): E(x, y, 3.6, 3.6, fill=hexed('#f7f0de'), outline=ink, width=k)
    else:
        d.polygon(P((-28, 34), (-24, 16), (10, 9), (28, 22), (27, 35)), fill=other, outline=ink, width=2 * k); d.rectangle((c - 28 * k, 28 * k, c + 27 * k, 35 * k), fill=gold, outline=ink, width=k)
        d.line([(c + (20 + 17 * math.sin(t * 1.5)) * k, (24 - 20 * t) * k) for t in np.linspace(0, 1, 14)], fill=hexed('#f7f0de'), width=6 * k, joint='curve')
    return im.resize((w, h), Image.LANCZOS)


def Cards():
    """The deck on the shelf in the nook. Large signs, read from across a table; the rank and the suit are along the left, where a card shows that lies under others."""
    im = Image.new('RGB', (SHEET, SHEET), (246, 242, 232))
    for name, (kind, x, y, w, h) in cells().items():
        if kind != 'Card': continue
        n = name[4:]; card = Image.new('RGB', (w, h), (250, 247, 238)); d = ImageDraw.Draw(card)
        if n == 'Back':
            d.rounded_rectangle((11, 11, w - 12, h - 12), 14, fill=hexed('#2a4f9e')); d.rounded_rectangle((20, 20, w - 21, h - 21), 9, outline=hexed('#e8dfc8'), width=4)
            net = Image.new('L', (w, h)); e = ImageDraw.Draw(net)
            for k in range(-h, w + h, 20): e.line((k, 0, k + h, h), fill=70, width=3); e.line((k, h, k + h, 0), fill=70, width=3)
            hole = Image.new('L', (w, h)); ImageDraw.Draw(hole).rounded_rectangle((27, 27, w - 28, h - 28), 6, fill=255)
            card.paste(Image.new('RGB', (w, h), hexed('#e8dfc8')), (0, 0), ImageChops.multiply(net, hole))
            d.ellipse((w / 2 - 58, h / 2 - 58, w / 2 + 58, h / 2 + 58), fill=hexed('#c0392f'), outline=hexed('#e8dfc8'), width=6); d.text((w / 2, h / 2 - 3), '1v1', font=BIG(54), fill=hexed('#f6e7b8'), anchor='mm')
        else:
            i = int(n); rank, which = ['A', '2', '3', '4', '5', '6', '7', '8', '9', '10', 'J', 'Q', 'K'][i >> 2], i & 3; tone = hexed(SUITS[which])
            if rank in 'JQK':  # both halves of the picture, each the right way up for one of them
                box = (62, 26, w - 62, h - 26); a = court(rank, which, box[2] - box[0], (box[3] - box[1]) // 2 + 1)
                card.paste(a.rotate(180), (box[0], h // 2)); card.paste(a, (box[0], box[1])); d.rectangle(box, outline=tone, width=3); d.line((box[0], h // 2, box[2], h // 2), fill=tone, width=3)
            else: s = suit(150 if rank == 'A' else 112, which); card.paste(s, ((w - s.width) // 2, (h - s.height) // 2), s)
            corner = Image.new('RGBA', (w, h))
            size = d.textbbox((0, 0), rank, font=BIG(74)); wide = min(50, size[2] - size[0])  # a wide one is squeezed: there's not much room before the next card
            sign = Image.new('RGBA', (size[2] - size[0] + 2, size[3] - size[1] + 2)); ImageDraw.Draw(sign).text((1 - size[0], 1 - size[1]), rank, font=BIG(74), fill=tone + (255,))
            corner.alpha_composite(sign.resize((wide, sign.height), Image.LANCZOS), (35 - wide // 2, 47 - sign.height // 2))
            corner.alpha_composite(suit(48, which), (11, 88)); card.paste(corner, (0, 0), corner); corner = corner.rotate(180); card.paste(corner, (0, 0), corner)
        im.paste(card, (x, y))
    store('Cards', im, Image.new('L', im.size, 128))


ALL = [Carpet, Wallpaper, Rug, Plaid, Quilt, Stripes, Jazz, Denim, TieDye, Camo, Leopard, Checker, Tartan, Cow, Knit, Hair, Posters, Films, Decals, Prints, Cards]
if __name__ == '__main__':
    for f in ALL:
        if len(sys.argv) < 2 or f.__name__ in sys.argv[1:]: f()
