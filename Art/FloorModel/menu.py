#!/usr/bin/env python3
"""Floor Model's pictures for the menu: an armchair walks while the guard looks elsewhere, and stands still in the light.

    python3 Art/FloorModel/menu.py      into Assets/Resources/FloorModel/Menu0.png and Menu1.png (two steps), Menu2.png (caught in the light)

The game's own view draws them: needs what Tools/ApexPress/draw.js says, and Pillow. Then: python3 Art/Den/tv.py covers
"""
import os, subprocess
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
PRESS = os.path.join(ROOT, 'Tools', 'ShowPress')

subprocess.run(['node', os.path.join(PRESS, 'press.js'), 'menu', '1440', '1440', 'hider', '4', '1'], env={**os.environ, 'SHOW_MENU': '1', 'SHOW_KIND': '0'}, check=True)
for i in range(3):
    Image.open(os.path.join(PRESS, 'out', 'menu', f'menu{i}.png')).convert('RGB').resize((900, 900), Image.LANCZOS).save(os.path.join(ROOT, 'Assets', 'Resources', 'FloorModel', f'Menu{i}.png'), optimize=True)
