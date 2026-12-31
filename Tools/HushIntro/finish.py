"""Puts see.js's pictures together into the film's frames: the soft background, the smear of the trains, the glow, the bars,
the title. finish.py <work folder> [frame numbers]. Reads frames.json and pictures/, writes final/."""
import json, os, sys
from multiprocessing import Pool
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

work = sys.argv[1]
frames = json.load(open(os.path.join(work, 'frames.json')))
FPS = 30
BEAT = 5217 * 4 / 32000  # as HushFilm.Beat
FONT = '/usr/share/fonts/opentype/inter/InterDisplay-ExtraBold.otf'
for f in frames: f.pop('bodies', None)


def load(n, end=''):
    return Image.open(os.path.join(work, 'pictures', f'{n:04d}{end}.png')).convert('RGBA')


def smear(layer, long):
    """A box blur along the way the train goes, twice over, on colours weighted by how solid they are."""
    a = np.asarray(layer, np.float32) / 255
    a = np.dstack([a[..., :3] * a[..., 3:], a[..., 3]])
    for size in (long, max(3, long // 3)):
        size = max(1, size) | 1
        half = size // 2
        sums = np.cumsum(np.pad(a, ((0, 0), (half + 1, half), (0, 0)), mode='edge'), axis=1, dtype=np.float64)
        a = ((sums[:, size:] - sums[:, :-size]) / size).astype(np.float32)
    colour = a[..., :3] / np.maximum(a[..., 3:], 1e-4)
    return Image.fromarray((np.clip(np.dstack([colour, a[..., 3]]), 0, 1) * 255 + 0.5).astype(np.uint8), 'RGBA')


def title(width, height, since):
    """HUSH, landing on the blow."""
    k = min(1, since / 0.18)
    size = int(height * 0.27 * (1.16 - 0.16 * k ** 0.5) * (1 + 0.012 * since))
    font = ImageFont.truetype(FONT, size)
    mask = Image.new('L', (width, height))
    d = ImageDraw.Draw(mask)
    space = size * 0.16
    wide = [d.textlength(c, font=font) for c in 'HUSH']
    x = (width - sum(wide) - space * 3) / 2
    for c, w in zip('HUSH', wide):
        d.text((x, height / 2), c, font=font, fill=255, anchor='lm')
        x += w + space
    return mask.point(lambda v: int(v * min(1, k * 1.4)))


def one(n):
    f = frames[n]
    im = load(n)
    width, height = im.size
    scale = width / 1280
    t, shot = f['t'], f['shot']
    clock = n / FPS
    if f.get('layers'):
        soft = 3.6 if shot.endswith('face') else 1.6
        im = im.filter(ImageFilter.GaussianBlur(soft * scale))
        im.alpha_composite(load(n, '.hero'))
    if f.get('apart'):
        e = f['eye']
        far = 13.2 - 9.45 if not f['cut'] else e[1] - 2.7
        across = 2 * far * np.tan(np.radians(e[7]) / 2) * width / height
        im.alpha_composite(smear(load(n, '.train'), int(f['speed'] / FPS * 0.3 / across * width)))
    a = np.asarray(im.convert('RGB'), np.float32) / 255

    # What is bright glows a little.
    bright = Image.fromarray((np.clip((a - 0.62) / 0.38, 0, 1) * a * 255).astype(np.uint8))
    glow = bright.resize((width // 4, height // 4), Image.BILINEAR).filter(ImageFilter.GaussianBlur(5 * scale)).resize((width, height), Image.BILINEAR)
    g = np.asarray(glow, np.float32) / 255
    a = 1 - (1 - a) * (1 - g * 0.75)

    y, x = np.mgrid[0:height, 0:width].astype(np.float32)
    r = ((x / width - 0.5) ** 2 + (y / height - 0.5) ** 2) / 0.5
    a *= (1 - 0.38 * r ** 1.4)[..., None]

    if shot == 'title':
        a *= 1 - 0.42 * min(1, t / 0.5)
        m = np.asarray(title(width, height, t), np.float32)[..., None] / 255
        halo = np.asarray(title(width, height, t).filter(ImageFilter.GaussianBlur(16 * scale)), np.float32)[..., None] / 255
        a = 1 - (1 - a) * (1 - halo * np.array([1.0, 0.62, 0.28], np.float32) * 0.8)
        a = a * (1 - m) + np.array([0.97, 0.94, 0.88], np.float32) * m
        a += max(0, 1 - t / 0.22) * 0.55  # the flash of the blow

    a += np.random.default_rng(n).normal(0, 0.011, (height, width, 1)).astype(np.float32)
    a *= min(1, clock / 0.6) * min(1, (len(frames) / FPS - clock) / 0.8)
    bar = int(round((height - width / 2.39) / 2))
    a[:bar] = 0
    a[-bar:] = 0
    Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)).save(os.path.join(work, 'final', f'{n:04d}.jpg'), quality=94)


if __name__ == '__main__':
    os.makedirs(os.path.join(work, 'final'), exist_ok=True)
    wanted = [int(v) for v in sys.argv[2:]] or range(len(frames))
    with Pool(4) as pool:
        pool.map(one, wanted)
    print(f'{len(list(wanted))} frames put together')
