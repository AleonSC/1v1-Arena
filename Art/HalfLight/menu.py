#!/usr/bin/env python3
"""Half Light's picture for the menu: six moments of the game in a row, forty units of track. Then the lines on the floor are where they were at first.

    python3 Art/HalfLight/menu.py      into Assets/Resources/HalfLight/Menu0.png to Menu5.png

The game's own view draws them: needs what Tools/ApexPress/draw.js says, and Pillow. Then: python3 Art/Den/tv.py covers
"""
import os, subprocess
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'HalfLight')
PRESS = os.path.join(ROOT, 'Tools', 'HalfPress')

subprocess.run(['node', os.path.join(PRESS, 'press.js'), 'menu', '1200', '1200', '0', '1', 'menu'], check=True)
for i in range(6):
    Image.open(os.path.join(PRESS, 'out', 'menu', f'Menu{i}.png')).convert('RGB').resize((600, 600), Image.LANCZOS).save(os.path.join(OUT, f'Menu{i}.png'), optimize=True)
