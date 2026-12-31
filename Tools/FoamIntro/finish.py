"""Puts see.js's pictures together into the film's frames: the soft background, the glow, the videotape's stripes and the title.
finish.py <work folder> [frame numbers]. Reads frames.json and pictures/, writes final/."""
import json, os, sys
from multiprocessing import Pool
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

work = sys.argv[1]
frames = json.load(open(os.path.join(work, 'frames.json')))
FPS = 30
FONT = '/usr/share/fonts/opentype/inter/InterDisplay-ExtraBold.otf'
if not os.path.exists(FONT): FONT = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
for f in frames: f.pop('kids', None)


def load(n, end=''):
    return Image.open(os.path.join(work, 'pictures', f'{n:04d}{end}.png')).convert('RGBA')


def title(im, since):
    """SOLD SEPARATELY, slammed on top of the yard on the chord: yellow, rimmed in purple, a little askew, as on the box."""
    width, height = im.size
    k = min(1.0, since / 0.16)
    scale = height / 720 * (1.55 - 0.55 * k ** 0.5) * (1 + 0.018 * since)
    card = Image.new('RGBA', (int(900 * scale), int(400 * scale)))
    d = ImageDraw.Draw(card)
    for word, size, y in (('SOLD', 148, 118), ('SEPARATELY', 82, 248)):
        font = ImageFont.truetype(FONT, max(8, int(size * scale)))
        at = (card.width / 2, y * scale)
        d.text((at[0] + 9 * scale, at[1] + 11 * scale), word, font=font, anchor='mm', fill=(30, 8, 60, 190), stroke_width=int(15 * scale), stroke_fill=(30, 8, 60, 190))
        d.text(at, word, font=font, anchor='mm', fill=(106, 48, 170, 255), stroke_width=int(15 * scale), stroke_fill=(106, 48, 170, 255))
        d.text(at, word, font=font, anchor='mm', fill=(255, 220, 40, 255), stroke_width=int(4 * scale), stroke_fill=(255, 106, 19, 255))
    card = card.rotate(5, Image.BICUBIC, expand=True)
    if k < 1: card.putalpha(card.getchannel('A').point(lambda v: int(v * min(1.0, 0.25 + k))))
    im.alpha_composite(card, ((width - card.width) // 2, (height - card.height) // 2))


def one(n):
    f = frames[n]
    im = load(n)
    width, height = im.size
    scale = width / 1280
    if f['hero'] >= 0 and f['blur'] > 0:
        im = im.filter(ImageFilter.GaussianBlur(f['blur'] * scale))
        im.alpha_composite(load(n, '.hero'))
    since = f['since']
    if since >= 0:
        dim = np.asarray(im, np.float32)
        dim[..., :3] *= 1 - 0.22 * min(1, since / 0.3)
        im = Image.fromarray(dim.astype(np.uint8), 'RGBA')
        title(im, since)
    a = np.asarray(im.convert('RGB'), np.float32) / 255

    # What is bright glows a little, and the colours are as loud as a commercial's.
    bright = Image.fromarray((np.clip((a - 0.66) / 0.34, 0, 1) * a * 255).astype(np.uint8))
    glow = bright.resize((width // 4, height // 4), Image.BILINEAR).filter(ImageFilter.GaussianBlur(5 * scale)).resize((width, height), Image.BILINEAR)
    a = 1 - (1 - a) * (1 - np.asarray(glow, np.float32) / 255 * 0.35)
    grey = a @ np.array([0.299, 0.587, 0.114], np.float32)
    a = grey[..., None] + (a - grey[..., None]) * 1.12

    y, x = np.mgrid[0:height, 0:width].astype(np.float32)
    a *= (1 - 0.20 * (((x / width - 0.5) ** 2 + (y / height - 0.5) ** 2) / 0.5) ** 1.5)[..., None]
    if 0 <= since < 0.22: a += (1 - since / 0.22) * 0.6  # the flash of the chord
    clock = n / FPS
    a *= min(1, 0.15 + clock / 0.4) * min(1, (len(frames) / FPS - clock) / 0.5)
    Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)).save(os.path.join(work, 'final', f'{n:04d}.jpg'), quality=94)


if __name__ == '__main__':
    os.makedirs(os.path.join(work, 'final'), exist_ok=True)
    wanted = [int(v) for v in sys.argv[2:]] or range(len(frames))
    with Pool(4) as pool:
        pool.map(one, wanted)
    print(f'{len(list(wanted))} frames put together')
