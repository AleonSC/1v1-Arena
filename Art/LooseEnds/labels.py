"""The pictures with words on them: python3 labels.py

Labels.png   what is written on things and on where they go: five in a row, from the top left, in the order of Sim/Labels.cs
Prints.png   screens, signs and posters. PLACES says where each is, as (left, top, right, bottom) of 1024; its alpha is how much it shines
"""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
RES = os.path.join(HERE, '..', '..', 'Assets', 'Resources')
OUT = os.path.join(RES, 'LooseEnds')
os.makedirs(OUT, exist_ok=True)
FAT, BOLD = (os.path.join(RES, 'Fonts', f + '.ttf') for f in ('DelaGothicOne-Regular', 'Outfit-SemiBold'))
INK, PAPER = '#15181c', '#f7f5ee'
ORANGE, GREEN, PURPLE, YELLOW = '#f08a24', '#27a566', '#8b5cd6', '#efbe25'

WORDS = ['SOUP', 'SOAP', 'BEANS', 'BEAMS', 'BOB', 'ROB', 'HAM', 'JAM',
         '6', '9', 'LAUNCH', 'LUNCH', 'MOLD', 'GOLD', 'MICE', 'DICE',
         'TRASH', 'STASH', 'PARTS', 'PARTY', 'SOCKS', 'ROCKS', 'WATER', 'WAFER',
         'B8', '8B', '88', 'BB', 'M1', '1M', 'W1', '1W', 'S5', '5S', '55', 'SS', 'E3', '3E', '33', 'EE']
ACROSS, DOWN, WIDE, HIGH = 5, 8, 408, 200


def font(size, file=FAT): return ImageFont.truetype(file, int(size))


def fit(d, box, text, fill, file=FAT, size=400):
    """Centred in a box, as big as fits, by what the letters really take up."""
    x0, y0, x1, y1 = box
    while size > 6:
        b = d.textbbox((0, 0), text, font=font(size, file))
        if b[2] - b[0] <= x1 - x0 and b[3] - b[1] <= y1 - y0: break
        size -= 2
    d.text(((x0 + x1 - b[0] - b[2]) / 2, (y0 + y1 - b[1] - b[3]) / 2), text, fill=fill, font=font(size, file))


def labels():
    k = 2
    im = Image.new('RGB', (ACROSS * WIDE * k, DOWN * HIGH * k), PAPER)
    for i, w in enumerate(WORDS):
        cell = Image.new('RGB', (WIDE * k, HIGH * k), PAPER); d = ImageDraw.Draw(cell)
        color, room = [(ORANGE, 'GALLEY'), (GREEN, 'LAB'), (PURPLE, 'CARGO')][i // 8] if i < 24 else (YELLOW, 'POWER')
        W, H = WIDE * k, HIGH * k
        if w in '69':  # whoever reads it has to know which way up it is
            d.rectangle((0, 0, W, H * 0.12), fill=color); d.rectangle((0, H * 0.88, W, H), fill=color)
            fit(d, (W * 0.1, H * 0.19, W * 0.9, H * 0.81), w, INK)
        else:
            d.rectangle((0, 0, W, H * 0.24), fill=color)
            f = font(H * 0.155, BOLD); d.text((W / 2, H * 0.12), ' '.join(room), fill=INK if color == YELLOW else 'white', font=f, anchor='mm')
            fit(d, (W * 0.06, H * 0.33, W * 0.94, H * 0.90), w, INK)
        im.paste(cell, (i % ACROSS * W, i // ACROSS * H))
    im.resize((ACROSS * WIDE, DOWN * HIGH), Image.LANCZOS).save(os.path.join(OUT, 'Labels.png'), optimize=True)


# ---------------------------------------------------------------- screens, signs, posters

PLACES = {}
K = 2


class Sheet:
    def __init__(self):
        self.im = Image.new('RGB', (1024 * K, 1024 * K), '#808080'); self.glow = Image.new('L', (1024 * K, 1024 * K), 0)

    def put(self, name, box, draw, shine=0.0):
        x0, y0, x1, y1 = box; PLACES[name] = box
        cell = Image.new('RGB', ((x1 - x0) * K, (y1 - y0) * K)); draw(ImageDraw.Draw(cell), cell.width, cell.height, cell)
        self.im.paste(cell, (x0 * K, y0 * K)); self.glow.paste(int(shine * 255), (x0 * K, y0 * K, x1 * K, y1 * K))


def box(*b): return b


def sign(word, color, arrow=None, ink='white'):
    def draw(d, w, h, _):
        d.rectangle((0, 0, w, h), fill=color)
        d.rounded_rectangle((h * 0.07, h * 0.07, w - h * 0.07, h * 0.93), h * 0.12, outline=ink, width=int(h * 0.035))
        side = h * 0.75 if arrow else h * 0.2
        fit(d, (side if arrow == '<' else h * 0.25, h * 0.27, w - (side if arrow == '>' else h * 0.25), h * 0.73), word, ink)
        if arrow:
            x, s = (h * 0.28, -1) if arrow == '<' else (w - h * 0.28, 1)
            d.polygon([(x + s * h * 0.08, h * 0.5), (x - s * h * 0.12, h * 0.3), (x - s * h * 0.12, h * 0.7)], fill=ink)
    return draw


GRID, LINE, SOFT = '#0c2733', '#5fe0c8', '#8ea6b4'
rand = np.random.default_rng(5)


def screen(kind):
    def draw(d, w, h, cell):
        d.rectangle((0, 0, w, h), fill='#071319')
        d.rectangle((0, 0, w, h * 0.13), fill='#12384a')
        small = font(h * 0.085, BOLD)
        title = dict(orbit='ORBIT  408 KM', air='AIR', power='POWER BUS', cam='CAM 3', list='TO DO', heat='THERMAL')[kind]
        d.text((w * 0.03, h * 0.065), title, fill='#cfeef5', font=small, anchor='lm')
        if kind == 'orbit':
            for i in range(1, 12): d.line((w * i / 12, h * 0.13, w * i / 12, h), fill=GRID, width=2)
            for i in range(1, 6): d.line((0, h * (0.13 + 0.87 * i / 6), w, h * (0.13 + 0.87 * i / 6)), fill=GRID, width=2)
            land = land_mask(int(w), int(h * 0.87))
            cell.paste(Image.new('RGB', land.size, '#1f6b62'), (0, int(h * 0.13)), land)
            for shift, col in ((0, '#ffd34d'), (0.07, '#7d6b2c'), (-0.07, '#7d6b2c')):
                pts = [(w * t, h * (0.565 + 0.31 * math.sin((t + shift) * 2 * math.pi))) for t in np.linspace(0, 1, 90)]
                d.line(pts, fill=col, width=5 if shift == 0 else 3)
            x, y = w * 0.62, h * (0.565 + 0.31 * math.sin(0.62 * 2 * math.pi)); d.ellipse((x - 12, y - 12, x + 12, y + 12), fill='#ff6a4d')
        elif kind == 'air':
            for i, (n, v, c) in enumerate((('O2', 0.78, LINE), ('CO2', 0.32, '#ffd34d'), ('N2', 0.86, LINE), ('H2O', 0.55, '#6fb8ff'), ('LUNCH', 0.93, '#ff8a5c'))):
                y = h * (0.24 + 0.15 * i)
                d.text((w * 0.05, y), n, fill=SOFT, font=small, anchor='lm'); d.rectangle((w * 0.36, y - h * 0.035, w * 0.94, y + h * 0.035), fill=GRID); d.rectangle((w * 0.36, y - h * 0.035, w * (0.36 + 0.58 * v), y + h * 0.035), fill=c)
        elif kind in ('power', 'heat'):
            for j, c in enumerate((LINE, '#ffd34d', '#ff8a5c')):
                v = np.convolve(rand.normal(0, 1, 80).cumsum() * 0.12, np.ones(5) / 5, 'same'); v = (v - v.mean()) * 0.5
                d.line([(w * (0.04 + 0.92 * i / 79), h * (0.36 + 0.2 * j) + h * 0.05 * float(x)) for i, x in enumerate(v)], fill=c, width=5)
                d.line((w * 0.04, h * (0.46 + 0.2 * j), w * 0.96, h * (0.46 + 0.2 * j)), fill=GRID, width=2)
        elif kind == 'cam':
            d.rectangle((0, h * 0.13, w, h), fill='#0a0d12')
            d.ellipse((-w * 0.2, h * 0.55, w * 1.2, h * 2.2), fill='#245f94'); d.ellipse((-w * 0.2, h * 0.58, w * 1.2, h * 2.23), fill='#3d86bf')
            d.rectangle((w * 0.30, h * 0.36, w * 0.70, h * 0.44), fill='#c8ccd2'); d.rectangle((w * 0.45, h * 0.28, w * 0.55, h * 0.52), fill='#e4e6ea')
            for s in (0.12, 0.74): d.rectangle((w * s, h * 0.24, w * (s + 0.14), h * 0.56), fill='#c9853a')
        else:
            for i, t in enumerate(('PUT IT BACK', 'PLUG IT IN', 'STRAP IT DOWN', 'HOLD ON', 'EAT BEAMS')):
                y = h * (0.25 + 0.15 * i)
                d.rectangle((w * 0.05, y - h * 0.045, w * 0.05 + h * 0.09, y + h * 0.045), outline='#cfeef5', width=4); d.text((w * 0.05 + h * 0.15, y), t, fill='#cfeef5', font=small, anchor='lm')
                if i in (3,): d.line((w * 0.05, y, w * 0.05 + h * 0.04, y + h * 0.04, w * 0.05 + h * 0.11, y - h * 0.07), fill=LINE, width=7)
    return draw


def land_mask(w, h):
    """The continents, if earth.py has been there before; nothing otherwise."""
    p = os.path.join(HERE, 'work', 'land.png')
    return Image.open(p).convert('L').resize((w, h)) if os.path.exists(p) else Image.new('L', (w, h), 0)


def astronaut(d, x, y, s, suit='#f4f4f0', visor='#253a52', trim='#f08a24', tilt=0.0):
    """One of the crew, in a few shapes, for posters."""
    def P(a, b): c, q = math.cos(tilt), math.sin(tilt); return x + (a * c - b * q) * s, y + (a * q + b * c) * s
    def blob(a, b, r, c): p = P(a, b); d.ellipse((p[0] - r * s, p[1] - r * s, p[0] + r * s, p[1] + r * s), fill=c)
    def limb(a, b, r, c): d.line([P(*a), P(*b)], fill=c, width=int(2 * r * s)); blob(*a, r, c); blob(*b, r, c)
    d.polygon([P(-0.42, -0.25), P(0.42, -0.25), P(0.42, 0.45), P(-0.42, 0.45)], fill='#b9bdc4')
    limb((-0.15, 0.5), (-0.38, 1.05), 0.15, suit); limb((0.15, 0.5), (0.45, 0.95), 0.15, suit)
    limb((-0.3, 0), (-0.85, -0.35), 0.13, suit); limb((0.3, 0), (0.8, 0.3), 0.13, suit)
    limb((0, 0), (0, 0.45), 0.32, suit); blob(-0.85, -0.35, 0.15, trim); blob(0.8, 0.3, 0.15, trim)
    blob(0, -0.55, 0.42, suit); blob(0.04, -0.55, 0.31, visor); blob(0.14, -0.66, 0.08, '#dcecff')


def poster(kind):
    def draw(d, w, h, cell):
        if kind == 'strap':
            d.rectangle((0, 0, w, h), fill='#1c4f72'); d.ellipse((w * 0.05, h * 0.16, w * 0.95, h * 0.16 + w * 0.9), fill='#f3c24a')
            astronaut(d, w * 0.5, h * 0.45, w * 0.33, tilt=0.35)
            fit(d, (w * 0.08, h * 0.80, w * 0.92, h * 0.88), 'IF IT FLOATS', 'white'); fit(d, (w * 0.08, h * 0.90, w * 0.92, h * 0.96), "IT ISN'T DONE", '#f3c24a')
        elif kind == 'patch':
            d.rectangle((0, 0, w, h), fill='#d8d4c8'); r = w * 0.45; c = (w / 2, h / 2)
            for k, col in ((1, '#15253d'), (0.93, '#f3c24a'), (0.88, '#15253d')): d.ellipse((c[0] - r * k, c[1] - r * k, c[0] + r * k, c[1] + r * k), fill=col)
            d.chord((c[0] - r * 0.88, c[1] - r * 0.88, c[0] + r * 0.88, c[1] + r * 0.88), 22, 158, fill='#3d86bf')
            for a in range(9): q = 2.4 * a; s = r * (0.3 + 0.05 * (a % 5) * 2); p = (c[0] + s * math.cos(q), c[1] - r * 0.25 + s * 0.6 * math.sin(q)); d.ellipse((p[0] - 5, p[1] - 5, p[0] + 5, p[1] + 5), fill='white')
            d.arc((c[0] - r * 0.6, c[1] - r * 0.45, c[0] + r * 0.6, c[1] + r * 0.45), 200, 520, fill='#f08a24', width=int(r * 0.06))
            fit(d, (c[0] - r * 0.62, c[1] - r * 0.20, c[0] + r * 0.62, c[1] + r * 0.16), 'LOOSE ENDS', 'white')
        elif kind == 'cat':
            d.rectangle((0, 0, w, h), fill='#e9775b'); d.ellipse((w * 0.22, h * 0.26, w * 0.78, h * 0.26 + w * 0.56), fill='#2c2a33')
            for s in (-1, 1):
                d.polygon([(w * (0.5 + s * 0.26), h * 0.40), (w * (0.5 + s * 0.24), h * 0.20), (w * (0.5 + s * 0.08), h * 0.30)], fill='#2c2a33'); d.ellipse((w * (0.5 + s * 0.12) - w * 0.055, h * 0.42, w * (0.5 + s * 0.12) + w * 0.055, h * 0.42 + w * 0.11), fill='#f3e05a'); d.ellipse((w * (0.5 + s * 0.12) - w * 0.018, h * 0.43, w * (0.5 + s * 0.12) + w * 0.018, h * 0.43 + w * 0.09), fill='#15181c')
            fit(d, (w * 0.08, h * 0.72, w * 0.92, h * 0.82), 'HANG IN', 'white'); fit(d, (w * 0.08, h * 0.84, w * 0.92, h * 0.94), 'EVERYWHERE', 'white')
        elif kind == 'notes':
            d.rectangle((0, 0, w, h), fill='#dfe3e6')
            for i, (x, y, c, t) in enumerate(((0.06, 0.06, '#ffe37a', "WHOSE|SOAP?"), (0.52, 0.10, '#ffb3c1', "NOT|ROB'S"), (0.10, 0.54, '#b8e6a8', "B8 IS|NOT 8B"), (0.54, 0.52, '#a8d8f0', "HAM DAY|FRIDAY"))):
                d.rectangle((w * x, h * y, w * (x + 0.38), h * (y + 0.38)), fill=c)
                for j, row in enumerate(t.split('|')): fit(d, (w * (x + 0.03), h * (y + 0.07 + 0.13 * j), w * (x + 0.35), h * (y + 0.17 + 0.13 * j)), row, '#2c3a4a', BOLD)
        elif kind == 'warn':
            d.rectangle((0, 0, w, h), fill='#f2b51f')
            fit(d, (w * 0.05, h * 0.12, w * 0.95, h * 0.45), 'ENGINE BURN', INK); fit(d, (w * 0.05, h * 0.55, w * 0.95, h * 0.88), 'HOLD ON TO SOMETHING', INK)
        elif kind == 'stripes':
            d.rectangle((0, 0, w, h), fill='#f2b51f')
            for i in range(-2, 12): d.polygon([(w * i / 6, h), (w * (i + 0.5) / 6, h), (w * (i + 0.5) / 6 + h, 0), (w * i / 6 + h, 0)], fill=INK)
        elif kind == 'photo':
            d.rectangle((0, 0, w, h), fill='#f7f5ee'); d.rectangle((w * 0.06, h * 0.06, w * 0.94, h * 0.78), fill='#8fc7e8'); d.rectangle((w * 0.06, h * 0.56, w * 0.94, h * 0.78), fill='#79b36a')
            for x, c in ((0.36, '#e0483a'), (0.62, '#3a7fe0')): d.ellipse((w * x - w * 0.09, h * 0.28, w * x + w * 0.09, h * 0.28 + w * 0.18), fill='#e8b48c'); d.rectangle((w * x - w * 0.11, h * 0.28 + w * 0.17, w * x + w * 0.11, h * 0.78), fill=c)
            fit(d, (w * 0.1, h * 0.83, w * 0.9, h * 0.94), 'MISS YOU!', '#2c3a4a', BOLD)
    return draw


def prints():
    s = Sheet()
    for i, k in enumerate(('orbit', 'air', 'power', 'cam', 'list', 'heat')): s.put(k, box(8 + 252 * (i % 4), 8 + 196 * (i // 4), 8 + 252 * (i % 4) + 244, 8 + 196 * (i // 4) + 188), screen(k), 0.62)
    s.put('warn', box(512, 204, 1016, 292), poster('warn')); s.put('stripes', box(512, 300, 1016, 392), poster('stripes'))
    for i, (w, c, ink) in enumerate((('GALLEY', ORANGE, 'white'), ('LAB', GREEN, 'white'), ('CARGO', PURPLE, 'white'), ('WINDOW', '#4c5661', 'white'), ('POWER', YELLOW, INK))):
        s.put(w, box(8 + 252 * (i % 4), 400 + 92 * (i // 4), 8 + 252 * (i % 4) + 244, 400 + 92 * (i // 4) + 84), sign(w, c, None, ink))
    for i, k in enumerate(('strap', 'cat')): s.put(k, box(8 + 252 * i, 592, 252 + 252 * i, 952), poster(k))
    s.put('patch', box(512, 592, 752, 832), poster('patch')); s.put('notes', box(764, 592, 1004, 832), poster('notes')); s.put('photo', box(512, 840, 652, 1016), poster('photo'))
    im = s.im.resize((1024, 1024), Image.LANCZOS); im.putalpha(s.glow.resize((1024, 1024), Image.NEAREST)); im.save(os.path.join(OUT, 'Prints.png'), optimize=True)


def place(name, pad=1.0):
    """The same as texture coordinates: (u0, v0, u1, v1), from the bottom left."""
    if not PLACES: prints()
    x0, y0, x1, y1 = PLACES[name]
    return (x0 + pad) / 1024, 1 - (y1 - pad) / 1024, (x1 - pad) / 1024, 1 - (y0 + pad) / 1024


if __name__ == '__main__':
    labels(); prints()
    print({n: os.path.getsize(os.path.join(OUT, n + '.png')) >> 10 for n in ('Labels', 'Prints')}, 'KB')
