"""Puts see.js's pictures together into the film's frames: the glow, the title and the fades, as the game draws them.
finish.py <work folder> [frame numbers]. Reads frames.json and pictures/, writes final/."""
import json, os, sys
from multiprocessing import Pool
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

work = sys.argv[1]
frames = json.load(open(os.path.join(work, 'frames.json')))
FPS = 30
HERE = os.path.dirname(os.path.abspath(__file__))
FONT = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Fonts', 'DelaGothicOne-Regular.ttf')  # as UI.Title
for f in frames: f.pop('kids', None)


def title(im, since):
    """FoamHud.Logo, in its units, 1080 high: SOLD SEPARATELY, yellow, rimmed in purple, a little askew, as on the box."""
    width, height = im.size
    k = min(1.0, since / 0.16)
    unit = height / 1080 * (1.55 - 0.55 * k ** 0.5) * (1 + 0.018 * since)
    size = round(123 * min(1.0, 800 / ImageFont.truetype(FONT, 123).getlength('SEPARATELY')))
    card = Image.new('RGBA', (int(1400 * unit), int(600 * unit)))
    d = ImageDraw.Draw(card)
    for word, px, y in (('SOLD', round(size * 1.8), -size * 0.98), ('SEPARATELY', size, size * 0.6)):
        font = ImageFont.truetype(FONT, max(8, round(px * unit)))
        x, y = card.width / 2, card.height / 2 + y * unit
        dark, wide = (30, 8, 60, 190), round(22 * unit)
        d.text((x + 13 * unit, y + 16 * unit), word, font=font, anchor='mm', fill=dark, stroke_width=wide, stroke_fill=dark)
        d.text((x, y), word, font=font, anchor='mm', fill=(106, 48, 170, 255), stroke_width=wide, stroke_fill=(106, 48, 170, 255))
        d.text((x, y), word, font=font, anchor='mm', fill=(255, 220, 40, 255), stroke_width=round(6 * unit), stroke_fill=(255, 106, 19, 255))
    card = card.rotate(5, Image.BICUBIC, expand=True)
    if k < 1: card.putalpha(card.getchannel('A').point(lambda v: int(v * min(1.0, 0.25 + k))))
    im.alpha_composite(card, ((width - card.width) // 2, (height - card.height) // 2))


def one(n):
    f = frames[n]
    im = Image.open(os.path.join(work, 'pictures', f'{n:04d}.png')).convert('RGB')
    width, height = im.size
    a = np.asarray(im, np.float32) / 255

    # What is bright glows a little, and the colours are as loud as a commercial's.
    bright = Image.fromarray((np.clip((a - 0.66) / 0.34, 0, 1) * a * 255).astype(np.uint8))
    glow = bright.resize((width // 4, height // 4), Image.BILINEAR).filter(ImageFilter.GaussianBlur(5 * width / 1280)).resize((width, height), Image.BILINEAR)
    a = 1 - (1 - a) * (1 - np.asarray(glow, np.float32) / 255 * 0.35)
    grey = a @ np.array([0.299, 0.587, 0.114], np.float32)
    a = grey[..., None] + (a - grey[..., None]) * 1.12
    y, x = np.mgrid[0:height, 0:width].astype(np.float32)
    a *= (1 - 0.20 * (((x / width - 0.5) ** 2 + (y / height - 0.5) ** 2) / 0.5) ** 1.5)[..., None]

    # Over that, what FoamView.DrawFilm draws
    since = f['since']
    if since >= 0:
        a *= 1 - 0.22 * min(1, since / 0.3)
        im = Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)).convert('RGBA')
        title(im, since)
        a = np.asarray(im.convert('RGB'), np.float32) / 255
        if since < 0.22: a = a + (1 - a) * (1 - since / 0.22) * 0.6  # the flash of the chord
    seconds = len(frames) / FPS
    a = a * min(1, f['t'] / 0.4, max(0, seconds - f['t']) / 0.5)
    Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)).save(os.path.join(work, 'final', f'{n:04d}.jpg'), quality=94)


if __name__ == '__main__':
    os.makedirs(os.path.join(work, 'final'), exist_ok=True)
    wanted = [int(v) for v in sys.argv[2:]] or range(len(frames))
    with Pool(4) as pool:
        pool.map(one, wanted)
    print(f'{len(list(wanted))} frames put together')
