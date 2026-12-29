"""Puts what shots.py made together:  python3 sheet.py     pictures/1-kitchen.jpg ... and pictures/0-plans.jpg"""
import os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
import maps
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('FLOOR_WORK', os.path.join(HERE, 'work'))
FONT = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Fonts', 'Jersey10-Regular.ttf')
PALE, YELLOW, INK = (246, 240, 224), (255, 210, 74), (14, 14, 20)
NEW = {'kitchen': "Dad's slippers", 'bathroom': 'the tub runs over', 'bedroom': 'the toy train', 'sandbox': 'the sprinkler'}


def font(size): return ImageFont.truetype(FONT, size)


def words(d, at, text, size, col=PALE, anchor='la'): d.text(at, text, col, font(size), anchor, stroke_width=max(2, size // 13), stroke_fill=INK)


def photo(name, size):
    """With a little glow round whatever is bright."""
    im = Image.open(os.path.join(WORK, name + '.png')).convert('RGB').resize(size, Image.LANCZOS); a = np.asarray(im).astype(float) / 255
    hot = Image.fromarray(((a - .80).clip(0, 1) * 5 * 255).clip(0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(size[1] / 70)); a = a + np.asarray(hot).astype(float) / 255 * .16
    return Image.fromarray((a.clip(0, 1) * 255).round().astype(np.uint8))


def one(i, name):
    out = Image.new('RGB', (1536, 864 + 6 + 432), INK); d = ImageDraw.Draw(out)
    out.paste(photo(name + '-over', (1536, 864)), (0, 0)); out.paste(photo(name + '-new', (765, 432)), (0, 870)); out.paste(photo(name + '-close', (765, 432)), (771, 870))
    words(d, (24, 8), f'{i}  {name.upper()}', 76); words(d, (16, 874), 'NEW: ' + NEW[name], 46, YELLOW); words(d, (787, 874), 'as you play it', 46)
    out.save(os.path.join(HERE, 'pictures', f'{i}-{name}.jpg'), quality=88)


def plan(i, name, wide=1024):
    m = maps.ALL[name](); im = photo(name + '-plan', (wide, round(wide * 832 / 1024))); d = ImageDraw.Draw(im); k = wide / 4.3; P = lambda x, z: (im.width / 2 + x * k, im.height / 2 - (z + .42) * k)
    for (x, z), w in zip(m.spots, m.names): words(d, P(x, z - .27), w, 36, YELLOW, 'mt')
    for w, x, z in m.labels: words(d, P(x, z), w, 30, PALE, 'mm')
    words(d, (16, 4), f'{i}  {name.upper()}', 60)
    return im


if __name__ == '__main__':
    names = list(maps.ALL); os.makedirs(os.path.join(HERE, 'pictures'), exist_ok=True)
    for n in sys.argv[1:] or names: one(names.index(n) + 1, n)
    if len(sys.argv) < 2:
        all_ = [plan(i + 1, n) for i, n in enumerate(names)]; w, h = all_[0].size; out = Image.new('RGB', (2 * w + 8, 2 * h + 8), INK)
        for i, p in enumerate(all_): out.paste(p, ((i % 2) * (w + 8), (i // 2) * (h + 8)))
        out.save(os.path.join(HERE, 'pictures', '0-plans.jpg'), quality=88)
