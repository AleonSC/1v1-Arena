"""What the plates over the slots say, nine in one picture: the eight words of Sim/Things.cs in the same order, and TRASH."""
import os
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__)); RES = os.path.join(HERE, '..', '..', 'Assets', 'Resources'); W, H = 1024, 384
PLATES = [('KITCHEN', '#c8472a'), ('TOYS', '#d4567c'), ('CLOTHES', '#2f6fb0'), ('TOOLS', '#4b5563'), ('BATHROOM', '#1f918c'), ('FOOD', '#4c8c36'), ('MUSIC', '#7a4396'), ('SPORTS', '#c07a12'), ('TRASH', '#f0b81c')]


def main():
    all_ = Image.new('RGB', (W * 3, H * 3))
    for k, (word, colour) in enumerate(PLATES):
        im = Image.new('RGB', (W, H), colour); d = ImageDraw.Draw(im); ink = '#1d1c1a' if word == 'TRASH' else '#ffffff'; size = 300
        while True:
            f = ImageFont.truetype(os.path.join(RES, 'Fonts', 'Outfit-SemiBold.ttf'), size)
            if d.textlength(word, f) < W - 96: break
            size -= 2
        if word == 'TRASH':
            for x in range(-80, W + 80, 96):
                for y0, y1 in ((0, 44), (H - 44, H)): d.polygon([(x, y1), (x + 48, y1), (x + 48 + y1 - y0, y0), (x + y1 - y0, y0)], ink)
        size = min(size, 236 if word != 'TRASH' else 224); f = ImageFont.truetype(os.path.join(RES, 'Fonts', 'Outfit-SemiBold.ttf'), size)
        d.text((W / 2, H / 2), word, ink, f, 'mm', stroke_width=3, stroke_fill=ink); all_.paste(im, (k % 3 * W, k // 3 * H))
    all_.save(os.path.join(RES, 'MixedSignals', 'Words.png'), optimize=True)


if __name__ == '__main__': main()
