"""Prints the two bills on the station's notice board, in the intro: Assets/Resources/Train/Wanted.png, red on the left and blue on the right.

    python3 wanted.py

From what the game has already: the sheet and the faces of bills.py, its fonts and its wear.
"""
import os
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '..', '..', 'Assets', 'Resources'); MADE = os.path.join(ROOT, 'Train')
PAPER, INK, RED = '#f6e6bd', '#1f1b3a', '#d8321f'
picture = lambda n: Image.open(os.path.join(MADE, n + '.png')).convert('RGBA')


def fitted(d, words, font, box, col):
    """As large as fits between those edges, and stretched to its height, as wood type is."""
    x0, y0, x1, y1 = box; f = ImageFont.truetype(os.path.join(ROOT, 'Fonts', font + '.ttf'), 300); b = f.getbbox(words)
    m = Image.new('L', (b[2] - b[0], b[3] - b[1])); ImageDraw.Draw(m).text((-b[0], -b[1]), words, 255, f)
    w = min(x1 - x0, round((y1 - y0) * m.width / m.height * 1.25)); m = m.resize((w, y1 - y0), Image.LANCZOS); d.paste(col, ((x0 + x1 - w) // 2, y0), m)


def bill(who, col):
    sheet = picture('Poster'); w, h = sheet.size
    p = ImageChops.multiply(sheet.convert('RGB'), Image.new('RGB', (w, h), PAPER)).point(lambda v: min(255, round(v * 1.07))); d = ImageDraw.Draw(p); l, r = 92, w - 92
    fitted(p, 'WANTED', 'Sancreek-Regular', (l, 92, r, 254), INK)
    d.rectangle((l, 274, r, 279), INK)
    face = picture('Face' + who); k = 500 / face.height; face = face.resize((round(face.width * k), 500), Image.LANCZOS)
    x = (w - face.width) // 2; p.paste(face, (x, 298), face); d.rectangle((x - 3, 295, x + face.width + 2, 800), outline=INK, width=5)
    fitted(p, 'FOR ROBBING TRAINS', 'Ultra-Regular', (l + 20, 818, r - 20, 850), INK)
    fitted(p, 'REWARD $5,000', 'Sancreek-Regular', (l, 866, r, 948), col)
    wear = picture('Wear').getchannel('A').resize((w, h // 2 * 2), Image.BILINEAR); p.paste(PAPER, (0, 0), wear.point(lambda v: round(v * 0.55)))
    return np.dstack([np.asarray(p), np.asarray(sheet.getchannel('A'))])


if __name__ == '__main__':
    out = np.hstack([bill('Red', RED), bill('Blue', RED)]); Image.fromarray(out).save(os.path.join(MADE, 'Wanted.png'), optimize=True); print(out.shape[1], 'x', out.shape[0], os.path.getsize(os.path.join(MADE, 'Wanted.png')) // 1000, 'kB')
