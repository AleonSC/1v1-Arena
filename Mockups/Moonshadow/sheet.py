"""Puts what shots.py made together:  python3 sheet.py     pictures/1-lake.jpg ... and pictures/0-plans.jpg"""
import json, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('MOON_WORK', os.path.join(HERE, 'work'))
FONT = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Fonts', 'Jersey10-Regular.ttf')
RED, BLUE, PALE = (255, 92, 78), (96, 160, 255), (236, 230, 214)
NAMES = ('lake', 'gorge', 'temple', 'town')
GRID = np.array([[-4, 0, -3, 1], [2, -2, 3, -1], [-3, 1, -4, 0], [3, -1, 2, -2]]) * .119


def font(size): return ImageFont.truetype(FONT, size)


def screen(path, size, dark=.35):
    """As MoonScreen.shader does it: a glow round the lamps, dark corners, 32 shades of each colour. Then dot by dot to its size."""
    im = Image.open(path).convert('RGB'); w, h = im.size
    a = np.asarray(im).astype(float) / 255
    hot = Image.fromarray((np.clip(a - .62, 0, 1) * 2.4 * 255).clip(0, 255).astype(np.uint8))
    a = a + np.asarray(hot.filter(ImageFilter.GaussianBlur(h / 60))).astype(float) / 255 * .55 * np.array([1, .8, .6])
    y, x = np.mgrid[0:h, 0:w]; e = ((x + .5) / w * 2 - 1) ** 2 + ((y + .5) / h * 2 - 1) ** 2
    a *= (1 - dark * np.clip(e * .5, 0, 1) * np.clip(e * .5 + .35, 0, 1))[..., None]
    a = np.floor(a.clip(0, 1) * 31 + np.tile(GRID, (h // 4 + 1, w // 4 + 1))[:h, :w, None] + .5) / 31
    return Image.fromarray((a.clip(0, 1) * 255).round().astype(np.uint8)).resize(size, Image.NEAREST)


def words(d, at, text, size, col=PALE, anchor='la'): d.text(at, text, col, font(size), anchor, stroke_width=max(1, size // 16), stroke_fill=(8, 10, 20))


def mark(d, x, y, who):
    c = (RED, BLUE)[who]
    d.polygon([(x - 13, y - 22), (x + 13, y - 22), (x, y)], c, (8, 10, 20)); words(d, (x, y - 24), f'P{who + 1}', 40, c, 'ms')


def one(i, name):
    s = json.load(open(os.path.join(WORK, name + '.json')))
    out = Image.new('RGB', (1536, 864 + 6 + 432), (8, 10, 20)); d = ImageDraw.Draw(out)
    out.paste(screen(os.path.join(WORK, name + '-over.png'), (1536, 864)), (0, 0))
    for who, (x, y) in enumerate(s['marks']): mark(d, x * 1536, y * 864, who)
    words(d, (24, 10), f'{i}  {name.upper()}', 72)
    for who, v in enumerate(('one', 'two')):
        out.paste(screen(os.path.join(WORK, f'{name}-{v}.png'), (768, 432)), (768 * who, 870)); words(d, (768 * who + 16, 874), f'P{who + 1} at the start', 44, (RED, BLUE)[who])
    d.rectangle([765, 870, 770, 1302], (8, 10, 20))
    out.save(os.path.join(HERE, 'pictures', f'{i}-{name}.jpg'), quality=88)


def plan(i, name, wide=1024):
    s = json.load(open(os.path.join(WORK, name + '.json')))
    im = Image.open(os.path.join(WORK, name + '-plan.png')).convert('RGB').resize((wide, round(wide * 402 / 512)), Image.LANCZOS); d = ImageDraw.Draw(im)
    k = wide / 60; P = lambda x, z: (im.width / 2 + x * k, im.height / 2 - z * k)
    (a, _), (b, _) = s['spawns']; a, b = (a[0], a[2]), (b[0], b[2]); l = float(np.hypot(b[0] - a[0], b[1] - a[1])); u = ((b[0] - a[0]) / l, (b[1] - a[1]) / l)
    for who, (p, f, far) in enumerate(((a, 1, s['stops'][0][0]), (b, -1, s['stops'][1][0]))):
        q = (p[0] + u[0] * f * far, p[1] + u[1] * f * far); c = (RED, BLUE)[who]; x, y = P(*q)
        d.line([P(*p), (x, y)], c, 5); d.line([x - 10, y - 10, x + 10, y + 10], (255, 255, 255), 6); d.line([x - 10, y + 10, x + 10, y - 10], (255, 255, 255), 6)
        x, y = P(*p); d.ellipse([x - 15, y - 15, x + 15, y + 15], c, (8, 10, 20), 3); d.text((x, y), str(who + 1), (8, 10, 20), font(30), 'mm')
    for w, x, z in s['labels']: words(d, P(x, z), w, 32, PALE, 'mm')
    words(d, (16, 6), f'{i}  {name.upper()}', 56)
    return im


if __name__ == '__main__':
    names = sys.argv[1:] or NAMES
    os.makedirs(os.path.join(HERE, 'pictures'), exist_ok=True)
    for n in names: one(NAMES.index(n) + 1, n)
    if len(names) == 4:
        all_ = [plan(i + 1, n) for i, n in enumerate(NAMES)]; w, h = all_[0].size
        out = Image.new('RGB', (2 * w + 8, 2 * h + 8), (8, 10, 20))
        for i, p in enumerate(all_): out.paste(p, ((i % 2) * (w + 8), (i // 2) * (h + 8)))
        out.save(os.path.join(HERE, 'pictures', '0-plans.jpg'), quality=88)
