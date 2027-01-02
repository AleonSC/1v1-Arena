#!/usr/bin/env python3
"""Double Time's picture for the menu: a moment of a real run, and the two rings that the menu closes on its target.

    python3 Art/DoubleTime/menu.py      into Assets/Resources/DoubleTime/Menu.png, MenuBand.png and MenuRing.png

The game's own view draws it: needs what Tools/ApexPress/draw.js says, and Pillow. It says where the target is: that goes into Marksman() in
GameArt.cs. Then: python3 Art/Den/tv.py covers
"""
import os, re, subprocess
from PIL import Image, ImageDraw

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
PRESS, OUT = os.path.join(ROOT, 'Tools', 'SectorPress'), os.path.join(ROOT, 'Assets', 'Resources', 'DoubleTime')

said = subprocess.run(['node', os.path.join(PRESS, 'press.js'), 'menu', '1024', '1024', '0', '5', 'menu'], check=True, env={**os.environ, 'FROM': '30'}, capture_output=True, text=True).stdout
Image.open(os.path.join(PRESS, 'out', 'menu', 'menu.png')).convert('RGB').save(os.path.join(OUT, 'Menu.png'), optimize=True)
x, y = map(float, re.search(r'target (\S+) (\S+)', said).groups())
print(f'the target, from the middle: {x - 0.5:.4f}, {0.5 - y:.4f}')

S = 1024  # drawn four times too large
INK, WHITE, AMBER = (7, 6, 15, 255), (232, 250, 255, 255), (255, 190, 26, 255)
def hoop(d, r, wide, color): d.ellipse([S / 2 - r - wide, S / 2 - r - wide, S / 2 + r + wide, S / 2 + r + wide], outline=color, width=round(wide * 2))
def save(picture, name): picture.resize((S // 4, S // 4), Image.LANCZOS).save(os.path.join(OUT, name), optimize=True)

band = Image.new('RGBA', (S, S), (232, 250, 255, 0)); d = ImageDraw.Draw(band)
hoop(d, 400, 78, INK); hoop(d, 400, 46, WHITE); save(band, 'MenuBand.png')
ring = Image.new('RGBA', (S, S), (255, 190, 26, 0)); d = ImageDraw.Draw(ring)
hoop(d, 340, 40, INK); hoop(d, 340, 24, AMBER)
for color, more in ((INK, 14), (AMBER, 0)):
    for a, b in ((1, 1), (1, -1), (-1, 1), (-1, -1)):
        k = 0.70711
        at = lambda far, side: (S / 2 + k * (a * far - b * side), S / 2 + k * (b * far + a * side))
        d.polygon([at(326 - more * 1.6, 0), at(440 + more, 78 + more * 1.4), at(440 + more, -78 - more * 1.4)], fill=color)
save(ring, 'MenuRing.png')
