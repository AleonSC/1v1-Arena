#!/usr/bin/env python3
"""Guest of Horror's pictures for the menu: a guest in the east passage, and the same when the house looks in, two steps of each.

    python3 Art/GuestOfHorror/menu.py      into Assets/Resources/GuestOfHorror/Menu0.png and Menu1.png (alone), Menu2.png and Menu3.png (not alone)

The game's own view draws them: needs what Tools/ApexPress/draw.js says, and Pillow. Then: python3 Art/Den/tv.py covers
"""
import os, subprocess
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'GuestOfHorror')
PRESS = os.path.join(ROOT, 'Tools', 'ManorPress')

subprocess.run(['node', os.path.join(PRESS, 'press.js'), 'menu', '1280', '720', 'guest', '7', '1'], env={**os.environ, 'MANOR_MENU': '1'}, check=True)
for i, n in enumerate((0, 1, 3, 4)):
    film = Image.open(os.path.join(PRESS, 'out', 'menu', f'menu{n}.png')).convert('RGB').resize((427, 240), Image.LANCZOS)
    square = Image.new('RGB', (300, 300))  # as high as the film is where the menu shows it, and dark beyond
    square.paste(film.crop((62, 0, 362, 240)), (0, 30))
    square.resize((600, 600), Image.NEAREST).save(os.path.join(OUT, f'Menu{i}.png'), optimize=True)
