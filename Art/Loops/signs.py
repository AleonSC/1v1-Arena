"""Signs.png: whatever is written or drawn on something, on one sheet, and Digits.png, the numbers on their backs. Brush.png and
Paper.png are what it is all painted with.   python3 signs.py
"""
import os, sys, math
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Loops')
SHEET = 1024
# name: x, y, wide, high, from the top left
PLACES = dict(pod=(0, 0, 384, 128), hold=(0, 128, 384, 128), stand=(0, 256, 384, 128), lift=(0, 384, 384, 128), turn=(0, 512, 384, 128), mind=(0, 640, 384, 128), hot=(0, 768, 256, 128), clock=(384, 0, 256, 256), pinup=(640, 0, 192, 256), cat=(832, 0, 192, 256),
              one=(384, 256, 160, 192), two=(544, 256, 160, 192), three=(704, 256, 160, 192), chart=(384, 448, 256, 192), again=(640, 448, 384, 128), plan=(384, 640, 384, 192), days=(640, 576, 128, 64), out=(768, 576, 256, 128), sun=(768, 704, 128, 128), moon=(896, 704, 128, 128), note=(256, 768, 128, 128), logo=(384, 832, 256, 192), tank=(640, 832, 256, 128))
INK, CREAM, YELLOW, RED, BLUE, TEAL, ORANGE = '#1b1a2b', '#f3e8cf', '#f2b632', '#d8352a', '#2b62d9', '#2f8f8a', '#e0622e'
FONTS = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Fonts')


def font(size, name='DelaGothicOne-Regular'): return ImageFont.truetype(os.path.join(FONTS, name + '.ttf'), size)


def sheet():
    k = 2; im = Image.new('RGB', (SHEET * k, SHEET * k), 'white'); d = ImageDraw.Draw(im)
    def box(n, col, edge=INK, w=6, pad=6):
        x, y, a, b = [v * k for v in PLACES[n]]; d.rectangle([x, y, x + a, y + b], fill=col); d.rounded_rectangle([x + pad * k, y + pad * k, x + a - pad * k, y + b - pad * k], 10 * k, outline=edge, width=w)
        return x, y, a, b
    def text(n, s, size, col=INK, dx=0, dy=0, anchor='mm'):
        x, y, a, b = [v * k for v in PLACES[n]]; d.text((x + a / 2 + dx * k, y + b / 2 + dy * k), s, font=font(size * k), fill=col, anchor=anchor, align='center', spacing=2)
    def arrow(x, y, s, col, way=0):
        c, n = math.cos(way), math.sin(way); q = [(-1, -.32), (.1, -.32), (.1, -.85), (1, 0), (.1, .85), (.1, .32), (-1, .32)]
        d.polygon([(x + (a * c - b * n) * s, y + (a * n + b * c) * s) for a, b in q], fill=col)
    box('pod', ORANGE, CREAM); text('pod', 'POD', 74, CREAM, -58, -4); x, y, a, b = [v * k for v in PLACES['pod']]; arrow(x + a * .80, y + b * .5, 44 * k, CREAM)
    box('hold', CREAM); text('hold', 'HOLD', 66, INK, 0, -4)
    box('stand', CREAM); text('stand', 'STAND HERE', 41, INK, 0, -2)
    box('lift', YELLOW); text('lift', 'LIFT', 70, INK, -46, -4); x, y, a, b = [v * k for v in PLACES['lift']]; arrow(x + a * .82, y + b * .5, 42 * k, INK, -math.pi / 2)
    box('turn', CREAM); text('turn', 'TURN', 62, INK, 0, -4)
    box('mind', YELLOW); text('mind', 'MIND THE GAP', 36, INK, 0, -2)
    box('hot', RED, CREAM); text('hot', 'HOT', 62, CREAM, 0, -4)
    box('out', TEAL, CREAM); text('out', 'WAY OUT', 38, CREAM, 0, -2)
    box('again', CREAM); text('again', 'NO RUNNING', 42, INK, 0, -3)
    box('tank', YELLOW, INK); text('tank', 'KEEP STILL', 34, INK, 0, -2)
    for n, s in (('one', '1'), ('two', '2'), ('three', '3')): x, y, a, b = [v * k for v in PLACES[n]]; text(n, s, 170, INK, 0, -12)
    # A clock without a hand: the game draws that
    x, y, a, b = [v * k for v in PLACES['clock']]; c = (x + a / 2, y + b / 2); r = a * .47
    d.ellipse([c[0] - r, c[1] - r, c[0] + r, c[1] + r], fill=CREAM, outline=INK, width=12)
    for i in range(20): t = i / 20 * 2 * math.pi; q = .76 if i % 5 == 0 else .84; d.line([(c[0] + math.sin(t) * r * q, c[1] - math.cos(t) * r * q), (c[0] + math.sin(t) * r * .92, c[1] - math.cos(t) * r * .92)], fill=INK, width=10 if i % 5 == 0 else 5)
    for i, s in enumerate(('40', '10', '20', '30')): t = i * math.pi / 2; d.text((c[0] + math.sin(t) * r * .54, c[1] - math.cos(t) * r * .54), s, font=font(26 * k), fill=INK, anchor='mm')
    # Posters: a rocket, a cat, and a chart that goes round
    x, y, a, b = box('pinup', '#3b2f6b', CREAM); d.ellipse([x + a * .52, y + b * .10, x + a * .86, y + b * .355], fill=CREAM); d.polygon([(x + a * .28, y + b * .72), (x + a * .28, y + b * .42), (x + a * .39, y + b * .24), (x + a * .50, y + b * .42), (x + a * .50, y + b * .72)], fill=RED); d.polygon([(x + a * .33, y + b * .74), (x + a * .39, y + b * .92), (x + a * .45, y + b * .74)], fill=YELLOW); d.ellipse([x + a * .335, y + b * .44, x + a * .445, y + b * .525], fill=CREAM); d.text((x + a * .70, y + b * .80), 'GO\nHOME', font=font(18 * k), fill=CREAM, anchor='mm', align='center')
    x, y, a, b = box('cat', TEAL, CREAM); d.ellipse([x + a * .25, y + b * .36, x + a * .75, y + b * .72], fill=ORANGE); d.polygon([(x + a * .27, y + b * .47), (x + a * .29, y + b * .27), (x + a * .46, y + b * .38)], fill=ORANGE); d.polygon([(x + a * .73, y + b * .47), (x + a * .71, y + b * .27), (x + a * .54, y + b * .38)], fill=ORANGE)
    for q in (.40, .60): d.ellipse([x + a * (q - .035), y + b * .49, x + a * (q + .035), y + b * .56], fill=INK)
    d.text((x + a * .5, y + b * .85), 'MISSED YOU', font=font(17 * k), fill=CREAM, anchor='mm')
    x, y, a, b = box('chart', CREAM); d.arc([x + a * .16, y + b * .22, x + a * .84, y + b * .82], 20, 340, fill=RED, width=14); arrow(x + a * .815, y + b * .66, 18 * k, RED, -1.1); d.text((x + a * .5, y + b * .52), 'YOU ARE\nHERE', font=font(19 * k), fill=INK, anchor='mm', align='center')
    x, y, a, b = box('plan', '#23356e', CREAM)
    for i in range(1, 8): d.line([(x + a * i / 8, y + 14), (x + a * i / 8, y + b - 14)], fill='#35498a', width=2)
    d.rounded_rectangle([x + a * .10, y + b * .38, x + a * .80, y + b * .62], 20, outline=CREAM, width=7); d.ellipse([x + a * .80, y + b * .37, x + a * .90, y + b * .63], outline=YELLOW, width=7)
    for q in (.30, .45, .63): d.line([(x + a * q, y + b * .38), (x + a * q, y + b * .62)], fill=CREAM, width=6)
    x, y, a, b = box('note', '#f6d65c', '#f6d65c'); d.text((x + a / 2, y + b / 2), 'milk\nagain', font=font(24 * k), fill=INK, anchor='mm', align='center')
    x, y, a, b = [v * k for v in PLACES['days']]
    for i in range(3):
        for q in range(4): d.line([(x + 10 + i * 82 + q * 15, y + 22), (x + 14 + i * 82 + q * 15, y + b - 18)], fill=INK, width=6)
        d.line([(x + 2 + i * 82, y + b - 36), (x + 66 + i * 82, y + 40)], fill=INK, width=6)
    x, y, a, b = [v * k for v in PLACES['sun']]; d.ellipse([x + a * .2, y + b * .2, x + a * .8, y + b * .8], fill=YELLOW, outline=INK, width=8)
    x, y, a, b = [v * k for v in PLACES['moon']]; d.ellipse([x + a * .2, y + b * .2, x + a * .8, y + b * .8], fill=CREAM, outline=INK, width=8)
    x, y, a, b = [v * k for v in PLACES['logo']]; c = (x + a / 2, y + b / 2); d.ellipse([c[0] - b * .45, c[1] - b * .45, c[0] + b * .45, c[1] + b * .45], outline=INK, width=16); d.polygon([(c[0] - b * .16, c[1] + b * .2), (c[0], c[1] - b * .34), (c[0] + b * .16, c[1] + b * .2)], fill=ORANGE); d.ellipse([c[0] - b * .55, c[1] - b * .12, c[0] + b * .55, c[1] + b * .16], outline=INK, width=10)
    im.resize((SHEET, SHEET), Image.LANCZOS).save(os.path.join(OUT, 'Signs.png'), optimize=True)


def digits():
    """0 to 9 beside each other, as how far it is to the edge of the number: that way an outline can be drawn too."""
    from scipy.ndimage import distance_transform_edt as far
    k = 4; w, h = 96, 128; im = Image.new('L', (w * 10 * k, h * k), 0); d = ImageDraw.Draw(im)
    for i in range(10): d.text(((i + .5) * w * k, h * k * .5), str(i), font=font(104 * k), fill=255, anchor='mm')
    a = np.asarray(im) > 127; q = np.clip(.5 + (far(a) - far(~a)) / k / 24, 0, 1)
    Image.fromarray((q * 255).astype(np.uint8)).resize((w * 10, h), Image.BOX).save(os.path.join(OUT, 'Digits.png'), optimize=True)


def brush(size=512, seed=4):
    """Two things that go on for ever. Red: strokes, all much the same way round, each with a tone of its own. Green: paper. Blue: blotches."""
    r = np.random.default_rng(seed); y, x = np.mgrid[0:size, 0:size].astype(np.float32); out = np.full((size, size), .5, np.float32)
    for i in range(2600):
        big = 1 - i / 2600; l, w = r.uniform(26, 90) * (.5 + big), r.uniform(5, 15) * (.5 + big); a = r.normal(.5, .33); cx, cy = r.uniform(0, size, 2); tone = r.uniform(0, 1); c, s = math.cos(a), math.sin(a); R = int(l + w) + 2
        X, Y = np.meshgrid(np.arange(-R, R + 1), np.arange(-R, R + 1)); u, v = X * c + Y * s, -X * s + Y * c; v = v + (u / l) ** 2 * w * r.uniform(-.6, .6)
        m = np.clip(1.4 - np.maximum(np.abs(u) / l, 0) ** 6 * 1.4 - (np.abs(v) / w) ** 4 * 1.4, 0, 1); hair = .75 + .25 * np.sin(v * r.uniform(1.0, 1.9) + r.uniform(0, 6)); m = np.clip(m * hair * 1.3, 0, 1) * .85
        yy, xx = (int(cy) + Y) % size, (int(cx) + X) % size; out[yy, xx] = out[yy, xx] * (1 - m) + tone * m
    def smooth(cells, seed):
        q = np.random.default_rng(seed).uniform(0, 1, (cells, cells)); f = np.fft.fft2(q, axes=(0, 1)); g = np.zeros((size, size), complex); h = cells // 2
        g[:h, :h], g[:h, -h:], g[-h:, :h], g[-h:, -h:] = f[:h, :h], f[:h, -h:], f[-h:, :h], f[-h:, -h:]; v = np.real(np.fft.ifft2(g)); v = (v - v.min()) / (v.max() - v.min()); return v
    grain = r.normal(0, 1, (size, size)); g = np.fft.fft2(grain); fy, fx = np.meshgrid(np.fft.fftfreq(size), np.fft.fftfreq(size), indexing='ij'); f = np.hypot(fx, fy); paper = np.real(np.fft.ifft2(g * np.exp(-(f / .16) ** 2) * (f > .008))); paper /= paper.std(); paper = np.clip(.5 + paper * .16, 0, 1)
    blot = smooth(12, 1) * .5 + smooth(28, 2) * .3 + smooth(64, 3) * .2; blot = (blot - blot.min()) / (blot.max() - blot.min())
    rank = np.argsort(np.argsort(out.ravel())).reshape(out.shape) / out.size  # every tone as often as any other
    Image.fromarray((np.dstack([rank, paper, blot]) * 255 + .5).astype(np.uint8)).save(os.path.join(OUT, 'Brush.png'), optimize=True)


if __name__ == '__main__': sheet(); digits(); brush()
