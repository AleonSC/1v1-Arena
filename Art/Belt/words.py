"""The plates that hang over the belts, sixteen in one picture: the twelve words of Sim/Things.cs in the same order, TRASH, and three spare."""
import os
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__)); RES = os.path.join(HERE, '..', '..', 'Assets', 'Resources'); W, H = 768, 288
PLATES = [('KITCHEN', '#d9532c'), ('TOYS', '#e2647c'), ('CLOTHES', '#3a77b5'), ('TOOLS', '#5c6470'), ('BATHROOM', '#2c9a96'), ('FOOD', '#5a9440'), ('MUSIC', '#8a4a9c'), ('SPORTS', '#b8323c'),
          ('ON\nWHEELS', '#30343f'), ('MAKES\nNOISE', '#7d5a3c'), ('YELLOW', '#f2c42e'), ('HOLDS\nWATER', '#2a5fa8'), ('TRASH', '#33302e'), ('', '#efe3c8'), ('', '#efe3c8'), ('', '#efe3c8')]


def main():
    all_ = Image.new('RGB', (W * 4, H * 4))
    for k, (word, colour) in enumerate(PLATES):
        im = Image.new('RGB', (W, H), colour); d = ImageDraw.Draw(im); ink = {'YELLOW': '#2a2118', 'TRASH': '#f2c42e'}.get(word, '#fff4dc')
        d.rounded_rectangle((14, 14, W - 15, H - 15), 26, outline=ink, width=7)
        lines = word.split('\n'); size = 190
        while word:
            f = ImageFont.truetype(os.path.join(RES, 'Fonts', 'DelaGothicOne-Regular.ttf'), size)
            if max(f.getbbox(l)[2] for l in lines) < W - 84 and size * len(lines) * 0.92 < H - 74: break
            size -= 2
        for i, l in enumerate(lines if word else []): d.text((W / 2, H / 2 + (i - (len(lines) - 1) / 2) * size * 0.95), l, ink, f, 'mm')
        all_.paste(im, (k % 4 * W, k // 4 * H))
    all_.save(os.path.join(RES, 'Belt', 'Words.png'), optimize=True)


if __name__ == '__main__': main()
