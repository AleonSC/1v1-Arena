"""The words that slam across the picture, and the jagged balloons: Assets/Resources/Ripcord/Words. RipHud.cs places them.

    python3 Art/Ripcord/words.py            writes them all
    python3 Art/Ripcord/words.py sheet.png  and a picture of all of them to look at
"""
import os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
FONT = os.path.join(ROOT, 'Assets/Resources/Fonts/DelaGothicOne-Regular.ttf')
OUT = os.path.join(ROOT, 'Assets/Resources/Ripcord/Words')
INK, WHITE = '#10121f', '#fffaf0'
ORANGE, YELLOW, BLUE, GREEN = '#ff6a3c', '#ffc62e', '#5aa8ff', '#5fdc7a'
BEASTS = dict(Phoenix='#ff9a2e', Wyvern='#22d8b0', Tortoise='#8fdc46', Stag='#8fe8c4', Mammoth='#6cc4f5', Octopus='#c070ff')
FINE = 2  # everything is drawn larger, for smooth edges

# File name: what it says, how wide it is on a screen 1080 high, and its colour. The names are RipHud's.
SLAMS = dict(
    Attack=('ATTACK!', 1120, ORANGE), Counter=('COUNTERATTACK!', 1500, YELLOW), Defend=('DEFEND!', 1120, BLUE), Flee=('FLEE!', 860, GREEN), Clash=('CLASH!', 1000, YELLOW),
    Slipped=('SLIPPED AWAY!', 700, GREEN), Braced=('BRACED!', 460, BLUE), Saved=('SAVED!', 620, BLUE), RingOut=('RING OUT!', 1200, YELLOW), Lava=('INTO THE LAVA!', 1300, ORANGE), SpunOut=('SPUN OUT!', 1200, YELLOW), TimeUp=('TIME UP!', 1000, YELLOW),
    Power0=('GUST!', 900, BEASTS['Phoenix']), Power1=('DIVE!', 860, BEASTS['Wyvern']), Power2=('SHELL!', 960, BEASTS['Tortoise']), Power3=('SECOND WIND!', 1400, BEASTS['Stag']), Power4=('QUAKE!', 980, BEASTS['Mammoth']), Power5=('WHIRLPOOL!', 1300, BEASTS['Octopus']),
    Wake0=('PHOENIX!', 1100, BEASTS['Phoenix']), Wake1=('WYVERN!', 1100, BEASTS['Wyvern']), Wake2=('TORTOISE!', 1200, BEASTS['Tortoise']), Wake3=('SPIRIT STAG!', 1300, BEASTS['Stag']), Wake4=('MAMMOTH!', 1200, BEASTS['Mammoth']), Wake5=('OCTOPUS!', 1200, BEASTS['Octopus']),
    WakeBoth=('BOTH AWAKE!', 1300, YELLOW),
)
SAYS = dict(SayAttack=('ATTACK!', 54, ORANGE), SayCounter=('COUNTERATTACK!', 42, YELLOW), SayDefend=('DEFEND!', 54, BLUE), SayFlee=('FLEE!', 60, GREEN))


def rgb(h): return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5))


def mask(font, text, size, at, thick, slant):
    im = Image.new('L', size); ImageDraw.Draw(im).text(at, text, font=font, fill=255, anchor='lm', stroke_width=int(round(thick)))
    return np.asarray(im.transform(im.size, Image.AFFINE, (1, slant, -slant * im.height / 2, 0, 1, 0), Image.BICUBIC), np.float32) / 255


def over(im, color, a):
    """Paints a colour where `a` says so: im is premultiplied, with its alpha last."""
    c = np.array([*rgb(color), 255], np.float32) / 255
    return im * (1 - a[..., None]) + c * a[..., None]


def done(im, name):
    h, w = (im.shape[0] // (4 * FINE) * 4, im.shape[1] // (4 * FINE) * 4)  # what can be compressed comes in fours
    im = im[:h * FINE, :w * FINE].reshape(h, FINE, w, FINE, 4).mean((1, 3)); a = im[..., 3:]
    im = np.concatenate([np.where(a > 1e-3, im[..., :3] / np.maximum(a, 1e-3), np.array(rgb(INK)) / 255), a], -1)
    im = Image.fromarray((np.clip(im, 0, 1) * 255 + .5).astype(np.uint8)); im.save(os.path.join(OUT, name + '.png'), optimize=True); return im


def slam(name, text, wide, color, slant=.18):
    """Two tones, a white line round it, and a dark block behind it."""
    size = 100 * wide / ImageFont.truetype(FONT, 100).getlength(text) * FINE; font = ImageFont.truetype(FONT, int(size)); k = FINE * min(1.2, wide / 900) ** .5
    white, ink, deep = 8 * k, 15 * k, 17 * k; pad = int(ink + deep + size * .22); full = (int(wide * FINE + 2 * pad), int(size * 1.08 + 2 * (ink + deep))); full = tuple((v + 4 * FINE - 1) // (4 * FINE) * 4 * FINE for v in full); at = (pad, full[1] / 2 - deep / 2)
    im = np.zeros((full[1], full[0], 4), np.float32); block = mask(font, text, full, at, ink, slant); far = block.copy()
    for i in range(1, int(deep) + 1): far = np.maximum(far, np.pad(block, ((i, 0), (i, 0)))[:full[1], :full[0]])
    im = over(im, INK, far); im = over(im, WHITE, mask(font, text, full, at, white, slant)); body = mask(font, text, full, at, 0, slant); im = over(im, color, body)
    upper = np.arange(full[1])[:, None] < at[1] - .02 * size; return done(over(im, WHITE, body * upper * .55), name)


def says(name, text, size, color):
    """What is written in a balloon."""
    size *= FINE; font = ImageFont.truetype(FONT, size); w = font.getlength(text); line = 4 * FINE; full = (int(w + size * .5 + 2 * line), int(size * 1.15 + 2 * line)); full = tuple((v + 4 * FINE - 1) // (4 * FINE) * 4 * FINE for v in full); at = (size * .25 + line, full[1] / 2)
    im = np.zeros((full[1], full[0], 4), np.float32); im = over(im, INK, mask(font, text, full, at, line, .12)); return done(over(im, color, mask(font, text, full, at, 0, .12)), name)


def balloon(name, a, b, seed):
    """Half as wide as a and as high as b, spikes aside; its longest one ends in the lower left corner, at whoever shouts."""
    r = np.random.RandomState(seed); n = 22; a *= FINE; b *= FINE; m = 14 * FINE; tail = np.array([-a * 1.52, b * .95]); W, H = int(a * 2.7 + 2 * m), int(b * 2.36 + 2 * m); W, H = [(v + 4 * FINE - 1) // (4 * FINE) * 4 * FINE for v in (W, H)]; c = np.array([a * 1.52 + m, b * 1.18 + m]); pts = []
    for i in range(2 * n): t = np.pi * i / n; k = 1.0 + .16 * r.rand() if i % 2 == 0 else .80; pts.append([np.cos(t) * a * k, np.sin(t) * b * k])
    aim = np.arctan2(tail[1] / b, tail[0] / a); j = min(range(0, 2 * n, 2), key=lambda i: abs((np.pi * i / n - aim + np.pi) % (2 * np.pi) - np.pi)); pts[j] = tail; pts = np.array(pts) + c
    def draw(p, line):
        im = Image.new('L', (W, H)); d = ImageDraw.Draw(im); q = [tuple(v) for v in p]
        if line: d.line(q + q[:2], fill=255, width=int(line * FINE), joint='curve')
        else: d.polygon(q, fill=255)
        return np.asarray(im, np.float32) / 255
    im = np.zeros((H, W, 4), np.float32); im = over(im, INK, draw(pts + np.array([9, 10]) * FINE, 0) * .35); im = over(im, WHITE, draw(pts, 0)); im = over(im, INK, draw(pts, 6))
    print(f'{name}: {W // FINE} x {H // FINE}, point at {(tail + c) / FINE}, middle at {c / FINE}'); return done(im, name)


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); all = [slam(k, *v) for k, v in SLAMS.items()] + [says(k, *v) for k, v in SAYS.items()] + [balloon('Balloon', 200, 74, 4), balloon('BalloonWide', 300, 66, 7)]
    if len(sys.argv) > 1:
        sheet = Image.new('RGB', (3 * 1100, 11 * 250), '#8a8f9c')
        for i, im in enumerate(all): im = im.copy(); im.thumbnail((1080, 240)); sheet.paste(im, (i % 3 * 1100 + 10, i // 3 * 250 + 5), im)
        sheet.save(sys.argv[1])
    print(len(all), 'pictures,', sum(os.path.getsize(os.path.join(OUT, f)) for f in os.listdir(OUT)) // 1024, 'KB')
