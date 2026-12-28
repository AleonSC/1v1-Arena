"""Paints the arcade's pictures: python3 textures.py [decals carpet looks]"""
import math, os, random, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from base import OUT, WORK, HERE, CELL, GAMES, HALF_W, HALF_L, CORNER

FONTS = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Fonts')
BIG = lambda s: ImageFont.truetype(os.path.join(FONTS, 'DelaGothicOne-Regular.ttf'), s)
SMALL = lambda s: ImageFont.truetype(os.path.join(FONTS, 'Outfit-SemiBold.ttf'), s)
TITLES = dict(Zombies='ZOMBIES', Crown='CROWN CLIMB', Sumo='SUMO RING', Chess='SPEED CHESS', Checkers='CHECKERS', Snipers='SHOWDOWN', Spray='SPRAY RUSH',
              Archery='ARCHERY', Apex='APEX RUSH', Square='SQUARE UP', Sunrise='SUNRISE', Heist='HEIST')
TONES = dict(Zombies=('#0d2b16', '#6dff5a'), Crown=('#3a1a00', '#ffc83a'), Sumo=('#3a0c0c', '#ff7a3a'), Chess=('#1a1030', '#a88aff'), Checkers=('#06301c', '#ffd75a'),
             Snipers=('#101a26', '#ff4a3a'), Spray=('#240a3a', '#5affea'), Archery=('#0c2c10', '#ffe08a'), Apex=('#2a0638', '#ff4ad8'), Square=('#3a1400', '#ffe13a'),
             Sunrise=('#12061e', '#ff8a3a'), Heist=('#06202a', '#8ae8ff'))


def grain(w, h, seed, scale):
    r = np.random.default_rng(seed)
    a = Image.fromarray((r.random((max(2, h // scale), max(2, w // scale))) * 255).astype(np.uint8))
    return np.asarray(a.resize((w, h), Image.BICUBIC), np.float32) / 255


def ramp(w, h, stops, way=(1, 0)):
    """A colour gradient. stops: (place 0..1, '#colour')"""
    y, x = np.mgrid[0:h, 0:w]
    t = (x / max(1, w - 1)) * way[0] + (y / max(1, h - 1)) * way[1]
    at = [s[0] for s in stops]
    col = np.array([[int(s[1][i:i + 2], 16) for i in (1, 3, 5)] for s in stops], np.float32)
    return Image.fromarray(np.stack([np.interp(t, at, col[:, c]) for c in range(3)], -1).astype(np.uint8))


def glowing(im, draw, color, wide=10, core='#ffffff', times=2):
    """Neon: whatever draw(d, fill) paints, with a halo in its colour."""
    mask = Image.new('L', im.size); draw(ImageDraw.Draw(mask), 255)
    halo = np.asarray(mask.filter(ImageFilter.GaussianBlur(wide)), np.float32) / 255 * times
    a = np.asarray(im, np.float32)
    c = np.array([int(color[i:i + 2], 16) for i in (1, 3, 5)], np.float32)
    k = np.array([int(core[i:i + 2], 16) for i in (1, 3, 5)], np.float32)
    a = 255 - (255 - a) * np.clip(1 - halo[..., None] * (c / 255), 0, 1)
    m = np.asarray(mask, np.float32)[..., None] / 255
    return Image.fromarray(np.clip(a * (1 - m) + k * m, 0, 255).astype(np.uint8))


def fit(font, words, width, size):
    while font(size).getbbox(words)[2] > width:
        size -= 2
    return font(size)


def title(g):
    dark, light = TONES[g]
    im = ramp(1024, 192, ((0, dark), (0.5, '#%02x%02x%02x' % tuple(min(255, int(int(dark[i:i + 2], 16) * 2.2 + 10)) for i in (1, 3, 5))), (1, dark)))
    f = fit(BIG, TITLES[g], 900, 120)
    im = glowing(im, lambda d, c: d.text((512, 92), TITLES[g], font=f, fill=c, anchor='mm'), light, 16, times=2.4)
    d = ImageDraw.Draw(im)
    d.rectangle((6, 6, 1017, 185), outline=light, width=6)
    return im


def bolt(d, x0, y0, x1, y1, wide, fill, seed):
    r = random.Random(seed)
    n = 7
    pts = [(x0 + (x1 - x0) * i / n + (r.uniform(-1, 1) * wide * 1.6 if 0 < i < n else 0), y0 + (y1 - y0) * i / n + (r.uniform(-1, 1) * wide * 1.6 if 0 < i < n else 0)) for i in range(n + 1)]
    for i, (a, b) in enumerate(zip(pts, pts[1:])):
        d.line((a, b), fill=fill, width=max(2, int(wide * (1 - i / n * 0.7))))


def side():
    """Down both long sides of the table: red runs into blue, with lightning where they meet."""
    w, h = 4096, 512
    im = ramp(w, h, ((0, '#ff2a1c'), (0.3, '#b00e2a'), (0.5, '#2a0b3e'), (0.7, '#0c3bb8'), (1, '#1f8bff')))
    d = ImageDraw.Draw(im)
    for i in range(34):  # speed lines
        x = i * 128 - 100
        k = abs(i / 33 - 0.5) * 2
        d.polygon([(x, h), (x + 52, h), (x + 252, 0), (x + 200, 0)], fill=tuple(int(v * (0.72 if i % 2 else 1.18)) if v * 1.18 < 255 else 255 for v in im.getpixel((min(w - 1, max(0, x + 120)), h // 2))))
    for s in range(6):
        im = glowing(im, lambda dd, c: bolt(dd, w / 2, h * (0.15 + 0.14 * s), w / 2 + (-1) ** s * 1100, h * (0.1 + 0.16 * ((s * 3) % 6)), 13, c, s), '#c9a0ff', 14, times=1.6)
    f = BIG(250)
    for off, c in ((12, '#12041c'), (0, None)):
        if c:
            ImageDraw.Draw(im).text((w / 2 + off, h / 2 + off), 'AIR HOCKEY', font=f, fill=c, anchor='mm', stroke_width=16, stroke_fill=c)
        else:
            im = glowing(im, lambda dd, k: dd.text((w / 2, h / 2), 'AIR HOCKEY', font=f, fill=k, anchor='mm'), '#ffe45a', 20, times=1.2)
    return im


def panel(a, b, seed):
    im = ramp(1024, 352, ((0, a), (1, b)))
    r = random.Random(seed); d = ImageDraw.Draw(im)
    for _ in range(26):
        x, y, s = r.uniform(0, 1024), r.uniform(0, 352), r.uniform(20, 90)
        d.line((x - s, y + s, x + s, y - s), fill=r.choice(('#ffffff', '#ffe13a', '#5affea', '#ff4ad8')), width=r.choice((4, 8, 14)))
    return im


def poster(n):
    im = [ramp(512, 704, ((0, '#1b0638'), (0.6, '#c2185b'), (1, '#ff8a3a')), (0, 1)), ramp(512, 704, ((0, '#03121f'), (1, '#0b5f7a')), (0, 1)), ramp(512, 704, ((0, '#ffcf3a'), (1, '#ff5a1c')), (0, 1))][n]
    d = ImageDraw.Draw(im)
    if n == 0:
        for i in range(14):
            d.line((256 + (i - 6.5) * 26, 430, 256 + (i - 6.5) * 150, 704), fill='#ff6ae0', width=3)
            d.line((0, 430 + (i / 13) ** 2 * 270, 512, 430 + (i / 13) ** 2 * 270), fill='#ff6ae0', width=3)
        d.ellipse((136, 190, 376, 430), fill='#ffd75a')
        for i in range(6): d.rectangle((120, 330 + i * 18, 392, 334 + i * 18 + i), fill='#c2185b')
        im = glowing(im, lambda dd, c: dd.text((256, 110), 'GAME ON', font=fit(BIG, 'GAME ON', 440, 84), fill=c, anchor='mm'), '#5affea', 14)
    elif n == 1:
        d.ellipse((96, 210, 416, 530), fill='#0a0f18', outline='#8ae8ff', width=16); d.ellipse((196, 310, 316, 430), outline='#8ae8ff', width=12)
        for i in range(7): d.line((20 + i * 6, 250 + i * 40, 90 - i * 2, 270 + i * 36), fill='#ffffff', width=6)
        im = glowing(im, lambda dd, c: dd.text((256, 110), 'NO HANDS', font=fit(BIG, 'NO HANDS', 440, 80), fill=c, anchor='mm'), '#ff4a5a', 14)
        ImageDraw.Draw(im).text((256, 610), 'KEEP THEM OFF THE ICE', font=SMALL(38), fill='#ffffff', anchor='mm')
    else:
        d.polygon([(256 + (250 if i % 2 else 130) * math.cos(i * math.pi / 12), 380 + (250 if i % 2 else 130) * math.sin(i * math.pi / 12)) for i in range(24)], fill='#ffffff')
        d.text((256, 380), '1v1', font=BIG(130), fill='#e0202a', anchor='mm')
        d.text((256, 90), 'WINNER', font=fit(BIG, 'WINNER', 440, 86), fill='#1a0a00', anchor='mm'); d.text((256, 660), 'STAYS ON', font=fit(BIG, 'STAYS ON', 440, 72), fill='#1a0a00', anchor='mm')
    ImageDraw.Draw(im).rectangle((0, 0, 511, 703), outline='#0a0a0a', width=10)
    return im


def coin():
    im = Image.new('RGB', (512, 704), '#16161c'); d = ImageDraw.Draw(im)
    d.rounded_rectangle((26, 26, 486, 678), 26, outline='#4a4a58', width=8)
    for x in (150, 362):
        d.rounded_rectangle((x - 78, 120, x + 78, 330), 14, fill='#2c2c36', outline='#5a5a68', width=5)
        d.rounded_rectangle((x - 40, 150, x + 40, 235), 8, fill='#ff3a1c'); d.text((x, 192), '25¢', font=SMALL(44), fill='#fff3c0', anchor='mm')
        d.rectangle((x - 5, 252, x + 5, 312), fill='#000000')
        d.rounded_rectangle((x - 60, 440, x + 60, 590), 12, fill='#050507', outline='#5a5a68', width=5)
    return im


def prize():
    r = random.Random(5); im = Image.new('RGB', (1024, 704), '#1a0c26'); d = ImageDraw.Draw(im)
    for i in range(170):
        x, y, s = r.uniform(0, 1024), r.uniform(60, 704), r.uniform(26, 56)
        c = r.choice(('#ff6a9a', '#ffd23a', '#5affea', '#8a6aff', '#7aff6a', '#ff8a3a', '#ffffff'))
        d.ellipse((x - s, y - s, x + s, y + s), fill=c)
        d.ellipse((x - s * 1.0, y - s * 1.3, x - s * 0.4, y - s * 0.6), fill=c); d.ellipse((x + s * 0.4, y - s * 1.3, x + s * 1.0, y - s * 0.6), fill=c)
        d.ellipse((x - s * 0.4, y - s * 0.2, x - s * 0.15, y + s * 0.1), fill='#101010'); d.ellipse((x + s * 0.15, y - s * 0.2, x + s * 0.4, y + s * 0.1), fill='#101010')
    return im


def decals():
    im = Image.new('RGB', (2048, 2048))
    put = lambda p, name: im.paste(p.resize(CELL[name][2:], Image.LANCZOS), CELL[name][:2])
    for g in GAMES:
        put(Image.open(os.path.join(HERE, 'covers', g + '.jpg')).convert('RGB'), g); put(title(g), g + 'Title')
    put(side(), 'Side'); put(panel('#1a0a3a', '#4a0a4a', 1), 'Panel'); put(panel('#04263a', '#0a3a6a', 2), 'Panel2')
    for n in range(3): put(poster(n), f'Poster{n}')
    put(coin(), 'Coin'); put(prize(), 'Prize')
    im.save(os.path.join(OUT, 'Decals.png'), optimize=True)


def carpet():
    """The carpet every arcade had: black, with neon squiggles, planets and confetti that glow under blacklight."""
    n, k = 1024, 2
    big = Image.new('RGB', (n * k, n * k), '#07060f'); r = random.Random(11)
    tones = ('#ff2ea6', '#19e3ff', '#ffe03a', '#7a3cff', '#3cff8a', '#ff7a1c')
    layer = ImageDraw.Draw(big)

    def wrap(f, x, y, reach):
        for ox in (-n * k, 0, n * k):
            for oy in (-n * k, 0, n * k):
                if -reach < x + ox < n * k + reach and -reach < y + oy < n * k + reach:
                    f(x + ox, y + oy)
    spots = []
    def place(gap):
        for _ in range(400):
            x, y = r.uniform(0, n * k), r.uniform(0, n * k)
            if all(min(abs(x - a), n * k - abs(x - a)) ** 2 + min(abs(y - b), n * k - abs(y - b)) ** 2 > ((gap + g) / 2) ** 2 for a, b, g in spots):
                spots.append((x, y, gap)); return x, y
    for i in range(9):  # planets
        at = place(420)
        if not at: continue
        c, c2, s, tilt = r.choice(tones), r.choice(tones), r.uniform(70, 120), r.uniform(-0.5, 0.5)
        def planet(x, y):
            layer.ellipse((x - s, y - s, x + s, y + s), fill=c)
            layer.pieslice((x - s, y - s, x + s, y + s), 20, 160, fill='#%02x%02x%02x' % tuple(int(int(c[j:j + 2], 16) * 0.55) for j in (1, 3, 5)))
            pts = [(x + math.cos(a) * s * 1.75 * math.cos(tilt) - math.sin(a) * s * 0.42 * math.sin(tilt), y + math.cos(a) * s * 1.75 * math.sin(tilt) + math.sin(a) * s * 0.42 * math.cos(tilt)) for a in np.linspace(-0.5, math.pi + 0.5, 30)]
            layer.line(pts, fill=c2, width=22, joint='curve')
        wrap(planet, *at, 260)
    for i in range(16):  # squiggles
        at = place(300)
        if not at: continue
        c, a0, w = r.choice(tones), r.uniform(0, 6.3), r.choice((16, 24))
        def wave(x, y):
            pts = []
            for t in np.linspace(-1, 1, 40):
                u, v = t * 170, math.sin(t * 7) * 46
                pts.append((x + u * math.cos(a0) - v * math.sin(a0), y + u * math.sin(a0) + v * math.cos(a0)))
            layer.line(pts, fill=c, width=w, joint='curve')
        wrap(wave, *at, 260)
    for i in range(60):  # stars, triangles, rings
        at = place(150)
        if not at: continue
        c, s, a0, kind = r.choice(tones), r.uniform(26, 48), r.uniform(0, 6.3), r.randrange(3)
        def bit(x, y):
            if kind == 0: layer.polygon([(x + math.cos(a0 + j * math.pi / 5) * s * (1.2 if j % 2 else 0.5), y + math.sin(a0 + j * math.pi / 5) * s * (1.2 if j % 2 else 0.5)) for j in range(10)], fill=c)
            elif kind == 1: layer.line([(x + math.cos(a0 + j * 2.0944) * s, y + math.sin(a0 + j * 2.0944) * s) for j in (0, 1, 2, 0, 1)], fill=c, width=11, joint='curve')
            else: layer.ellipse((x - s * 0.8, y - s * 0.8, x + s * 0.8, y + s * 0.8), outline=c, width=11)
        wrap(bit, *at, 80)
    for i in range(420):
        x, y, c, s = r.uniform(0, n * k), r.uniform(0, n * k), r.choice(tones), r.uniform(4, 11)
        layer.ellipse((x - s, y - s, x + s, y + s), fill=c)
    a = np.asarray(big.resize((n, n), Image.LANCZOS), np.float32)
    weave = 0.8 + 0.2 * np.sin(np.arange(n) * math.pi / 2)[None, :, None] * np.sin(np.arange(n) * math.pi / 2 + 1)[:, None, None]
    # Other textures are painted round mid grey (0.5 stands for 1), so this one is halved in linear light.
    a = (np.clip(a / 255, 0, 1) ** 2.2 * weave / 4.6 * 1.5) ** (1 / 2.2) * 255
    Image.fromarray(np.dstack([a, np.full((n, n), 90.0)]).clip(0, 255).astype(np.uint8), 'RGBA').save(os.path.join(OUT, 'Carpet.png'), optimize=True)


def looks():
    """Stand-ins for what the game draws itself, only for Blender's previews: the ice and a scoreboard."""
    s = 700
    w, h = int((HALF_W * 2 + 0.3) * s), int((HALF_L * 2 + 0.3) * s)
    y, x = np.mgrid[0:h, 0:w]
    X, Y = (x + 0.5) / s - w / s / 2, h / s / 2 - (y + 0.5) / s  # Blender's x and y
    a = np.zeros((h, w, 3), np.float32)
    red, blue, white = np.array([1, 0.1, 0.06]), np.array([0.06, 0.32, 1]), np.array([0.75, 0.9, 1])
    end = np.where(Y[..., None] > 0, red, blue)
    a += end * (0.05 + 0.12 * np.clip(np.abs(Y) / HALF_L, 0, 1)[..., None] ** 2)
    def line(d, c, wide=0.004, halo=0.02):
        return c * (np.clip((wide - d) * s + 0.5, 0, 1)[..., None] * 0.9 + 0.18 * np.exp(-np.maximum(d, 0) / halo)[..., None])
    r = np.hypot(X, Y)
    a += line(np.abs(Y), white) + line(np.abs(r - 0.2), white) + line(r - 0.02, white, 0)
    for g in (1, -1):
        a += line(np.abs(np.hypot(X, Y - g * HALF_L) - 0.40), end)
        a += line(np.abs(Y - g * HALF_L * 0.4), end, 0.002)
    hole = np.hypot((X * 40 % 1) - 0.5, (Y * 40 % 1) - 0.5) / 40
    a *= np.where(hole < 0.0016, 0.1, 1)[..., None]
    Image.fromarray((np.clip(a, 0, 1) ** (1 / 2.2) * 255).astype(np.uint8)).save(os.path.join(WORK, 'IceLook.png'))
    b = Image.new('RGB', (96 * 8, 32 * 8), '#050203')
    t = Image.new('L', (96, 32)); d = ImageDraw.Draw(t); f = BIG(24)
    m = Image.new('RGB', (96, 32)); dd = ImageDraw.Draw(m)
    dd.text((22, 15), '3', font=f, fill='#ff3a1c', anchor='mm'); dd.text((74, 15), '2', font=f, fill='#2a8aff', anchor='mm'); dd.text((48, 15), '1:12', font=SMALL(13), fill='#ffc83a', anchor='mm')
    p = np.asarray(m)
    bd = ImageDraw.Draw(b)
    for j in range(32):
        for i in range(96):
            c = tuple(int(max(14, v)) for v in p[j, i]); bd.ellipse((i * 8 + 1, j * 8 + 1, i * 8 + 6, j * 8 + 6), fill=c)
    b.save(os.path.join(WORK, 'BoardLook.png'))


if __name__ == '__main__':
    for n in sys.argv[1:] or ('decals', 'carpet', 'looks'):
        {'decals': decals, 'carpet': carpet, 'looks': looks}[n]()
