"""The words that slam across the picture, the jagged balloons, and a sign for each shout: Assets/Resources/Ripcord/Words. RipHud.cs places them.

    python3 Art/Ripcord/words.py            writes them all
    python3 Art/Ripcord/words.py icons      only the four signs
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


def icon(name, draw):
    """A sign in white, which RipHud.cs gives its colour: 128 across, drawn eight times as large. draw(d, m): on a picture 1 across, m(x, y) being a spot in it."""
    n = 1024; im = Image.new('L', (n, n)); draw(ImageDraw.Draw(im), lambda *p: [(x * n, y * n) for x, y in p]); a = im.resize((128, 128), Image.LANCZOS)
    out = Image.merge('RGBA', [Image.new('L', (128, 128), 255)] * 3 + [a]); out.save(os.path.join(OUT, name + '.png'), optimize=True); return out


def burst(d, m):
    """Attack: a blow."""
    r = [.48 if i % 4 == 0 else .36 if i % 2 == 0 else .19 for i in range(16)]; d.polygon(m(*[(.5 + r[i] * np.sin(np.pi * i / 8 + .2), .5 - r[i] * np.cos(np.pi * i / 8 + .2)) for i in range(16)]), fill=255)


def back(d, m):
    """Counterattack: it comes back at them."""
    d.arc([v for p in m((.12, .20), (.72, .80)) for v in p], 90, 270, fill=255, width=150); d.rectangle([v for p in m((.41, .20), (.62, .3465)) for v in p], fill=255); d.rectangle([v for p in m((.41, .6535), (.88, .80)) for v in p], fill=255); d.polygon(m((.58, .04), (.92, .273), (.58, .51)), fill=255)


def shield(d, m):
    """Defend."""
    side = [(.5 + .40 * w, y) for w, y in ((0, .04), (.55, .14), (1, .17), (1, .45), (.88, .62), (.62, .78), (.30, .90), (0, .97))]; d.polygon(m(*side, *[(1 - x, y) for x, y in side[::-1]]), fill=255)
    inner = [(.5 + (x - .5) * .62, .5 + (y - .5) * .66) for x, y in side]; d.polygon(m(*inner, (.5, .19)), fill=0)


def away(d, m):
    """Flee: gone."""
    for x in (.06, .36): d.polygon(m((x, .12), (x + .22, .12), (x + .54, .5), (x + .22, .88), (x, .88), (x + .30, .5)), fill=255)


ICONS = dict(IconAttack=burst, IconCounter=back, IconDefend=shield, IconFlee=away)


if __name__ == '__main__':
    if sys.argv[1:] == ['icons']: [icon(k, v) for k, v in ICONS.items()]; raise SystemExit
    os.makedirs(OUT, exist_ok=True); all = [slam(k, *v) for k, v in SLAMS.items()] + [says(k, *v) for k, v in SAYS.items()] + [balloon('Balloon', 200, 74, 4), balloon('BalloonWide', 300, 66, 7)] + [icon(k, v) for k, v in ICONS.items()]
    if len(sys.argv) > 1:
        sheet = Image.new('RGB', (3 * 1100, 13 * 250), '#8a8f9c')
        for i, im in enumerate(all): im = im.copy(); im.thumbnail((1080, 240)); sheet.paste(im, (i % 3 * 1100 + 10, i // 3 * 250 + 5), im)
        sheet.save(sys.argv[1])
    print(len(all), 'pictures,', sum(os.path.getsize(os.path.join(OUT, f)) for f in os.listdir(OUT)) // 1024, 'KB')
