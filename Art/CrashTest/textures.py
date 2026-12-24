"""Paints the lab's posters and screens: python3 textures.py -> Decals.png. Everything else on the walls and floor is modelled."""
import math, os
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'CrashTest')
FONTS = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Fonts')
BIG = lambda s: ImageFont.truetype(os.path.join(FONTS, 'DelaGothicOne-Regular.ttf'), s)
SMALL = lambda s: ImageFont.truetype(os.path.join(FONTS, 'Outfit-SemiBold.ttf'), s)
YELLOW, BLACK, WHITE, RED = '#f2b705', '#17181a', '#eceef0', '#d2352b'
# Where each picture is on the sheet: x, y, width, height out of 1024, from the top left. lab.py reads this too.
CELL = dict(Screen0=(0, 0, 341, 256), Screen1=(341, 0, 341, 256), Screen2=(682, 0, 342, 256), Poster0=(0, 256, 256, 384), Poster1=(256, 256, 256, 384), Poster2=(512, 256, 256, 384), Poster3=(768, 256, 256, 384),
            Screen3=(0, 640, 512, 384), Screen4=(512, 640, 512, 384))


def mark(d, x, y, r, a=BLACK, b=YELLOW):
    for q in range(4):
        d.pieslice((x - r, y - r, x + r, y + r), q * 90, q * 90 + 90, fill=a if q % 2 else b)
    d.ellipse((x - r, y - r, x + r, y + r), outline=BLACK, width=max(2, r // 14))


def figure(d, x, y, k, fill, outline=None):
    """A dummy, as on a warning sign. y: the top of the head."""
    d.ellipse((x - 22 * k, y, x + 22 * k, y + 50 * k), fill=fill)
    d.rounded_rectangle((x - 9 * k, y + 48 * k, x + 9 * k, y + 64 * k), 3, fill=fill)
    d.rounded_rectangle((x - 36 * k, y + 60 * k, x + 36 * k, y + 150 * k), 14 * k, fill=fill)
    for s in (-1, 1):
        d.line([(x + s * 40 * k, y + 74 * k), (x + s * 56 * k, y + 118 * k), (x + s * 60 * k, y + 165 * k)], fill=fill, width=int(17 * k), joint='curve')
        d.line([(x + s * 19 * k, y + 156 * k), (x + s * 24 * k, y + 220 * k), (x + s * 25 * k, y + 288 * k)], fill=fill, width=int(25 * k), joint='curve')


def poster(n):
    w, h = 512, 768
    im = Image.new('RGB', (w, h), (YELLOW, WHITE, '#1c2f4a', WHITE)[n])
    d = ImageDraw.Draw(im)
    if n == 0:
        d.rectangle((0, 0, w, 150), fill=BLACK); d.text((w / 2, 75), 'CAUTION', font=BIG(70), fill=YELLOW, anchor='mm')
        figure(d, w / 2, 190, 1.35, BLACK); mark(d, w / 2, 330, 34, WHITE, RED)
        d.text((w / 2, 655), 'SHARP OBJECTS', font=BIG(42), fill=BLACK, anchor='mm'); d.text((w / 2, 712), 'Dummies at work', font=SMALL(40), fill=BLACK, anchor='mm')
    if n == 1:
        d.text((w / 2, 70), 'WHERE IT HURTS', font=BIG(40), fill=BLACK, anchor='mm')
        figure(d, w / 2, 135, 1.6, '#c9ced4')
        for x, y, t, side in ((256, 170, 'HEAD', 1), (256, 310, 'CHEST', -1), (346, 330, 'ARM', 1), (218, 480, 'LEG', -1), (292, 540, 'LEG', 1)):
            d.ellipse((x - 13, y - 13, x + 13, y + 13), fill=RED); e = 440 if side > 0 else 72
            d.line((x, y, e - side * 30, y), fill=RED, width=5); d.text((e, y - 22), t, font=BIG(28), fill=RED, anchor='mm')
        d.text((w / 2, 712), '3 hits and it stops working', font=SMALL(34), fill=BLACK, anchor='mm')
    if n == 2:
        mark(d, w / 2, 250, 150, '#1c2f4a', WHITE)
        d.text((w / 2, 480), 'KEEP YOUR', font=BIG(64), fill=WHITE, anchor='mm'); d.text((w / 2, 560), 'SHIELD UP', font=BIG(64), fill=YELLOW, anchor='mm')
        d.text((w / 2, 680), 'Impact Lab 07', font=SMALL(40), fill='#9fb6d4', anchor='mm')
    if n == 3:
        d.rectangle((0, 0, w, 120), fill=RED); d.text((w / 2, 60), 'DAYS SINCE', font=BIG(56), fill=WHITE, anchor='mm')
        d.text((w / 2, 175), 'LAST ACCIDENT', font=BIG(42), fill=BLACK, anchor='mm')
        d.rounded_rectangle((120, 250, 392, 590), 24, fill=BLACK); d.text((w / 2, 418), '0', font=BIG(270), fill=YELLOW, anchor='mm')
        d.text((w / 2, 680), 'Nice try, everyone', font=SMALL(42), fill=BLACK, anchor='mm')
    return im


def screen(n, w, h):
    im = Image.new('RGB', (w * 2, h * 2), '#04121a')
    d = ImageDraw.Draw(im)
    W, H = im.size
    r = np.random.default_rng(n)
    for x in range(0, W, W // 12): d.line((x, 0, x, H), fill='#0a2530', width=2)
    for y in range(0, H, H // 8): d.line((0, y, W, y), fill='#0a2530', width=2)
    if n in (0, 2, 4):  # traces
        for k, c in enumerate(('#36e0ff', '#ffb52e', '#ff4d4d')):
            t = np.linspace(0, 1, 260)
            y = H * (0.25 + 0.25 * k) + sum(np.sin(t * f * 6.28 + r.random() * 6) * H * 0.03 / (1 + i) for i, f in enumerate((5, 11, 23, 41))) - H * 0.2 * np.exp(-((t - 0.3 - 0.2 * r.random()) / 0.02) ** 2)
            d.line([(a * W, b) for a, b in zip(t, y)], fill=c, width=5)
        d.text((20, 14), ('IMPACT g', '', 'STRAIN', '', 'CHANNEL 07')[n], font=SMALL(38), fill='#9fe8ff')
    elif n == 1:
        figure(d, W / 2, 40, H / 360, '#1d5a70'); d.text((20, 14), 'DUMMY 03', font=SMALL(38), fill='#9fe8ff')
        for x, y in ((0.5, 0.42), (0.42, 0.72)): d.ellipse((W * x - 24, H * y - 24, W * x + 24, H * y + 24), outline='#ff4d4d', width=8)
    else:
        d.text((W / 2, H * 0.36), 'TEST IN PROGRESS', font=BIG(70), fill=YELLOW, anchor='mm')
        d.text((W / 2, H * 0.6), 'Impact Lab 07', font=SMALL(64), fill='#9fe8ff', anchor='mm')
        for i in range(12): d.polygon([(i * 100 - 40, H), (i * 100 + 10, H), (i * 100 + 60, H - 60), (i * 100 + 10, H - 60)], fill=YELLOW)
    a = np.asarray(im, np.float32); a[::4] *= 0.8
    return Image.fromarray(a.astype(np.uint8))


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    sheet = Image.new('RGB', (1024, 1024), '#808080')
    for name, (x, y, w, h) in CELL.items():
        n = int(name[-1])
        im = poster(n) if name.startswith('Poster') else screen(n, w, h)
        sheet.paste(im.resize((w, h), Image.LANCZOS), (x, y))
    sheet.save(os.path.join(OUT, 'Decals.png'), optimize=True)
    print(os.path.getsize(os.path.join(OUT, 'Decals.png')) >> 10, 'KB')
