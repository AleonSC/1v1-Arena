#!/usr/bin/env python3
"""Big Crunch's picture for the menu: six moments of the game in a row, from winding up to a throw that gets there.

    python3 Art/BigCrunch/menu.py      into Assets/Resources/BigCrunch/Menu0.png to Menu5.png

The game's own view draws them: needs what Tools/ApexPress/draw.js says, and Pillow. Then: python3 Art/Den/tv.py covers
"""
import os, subprocess
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'BigCrunch')
PRESS = os.path.join(ROOT, 'Tools', 'CrunchPress')

subprocess.run(['node', os.path.join(PRESS, 'press.js'), 'menu', '1920', '1200', '-1', '5', 'menu'], check=True)
for i in range(6):
    Image.open(os.path.join(PRESS, 'out', 'menu', f'Menu{i}.png')).convert('RGB').crop((360, 0, 1560, 1200)).resize((600, 600), Image.LANCZOS).save(os.path.join(OUT, f'Menu{i}.png'), optimize=True)
