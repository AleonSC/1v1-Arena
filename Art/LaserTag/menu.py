#!/usr/bin/env python3
"""Laser Tag's pictures for the menu: red and blue face to face, red hits blue, blue hits red. The menu fades from one to the next.

    python3 Art/LaserTag/menu.py      into Assets/Resources/LaserTag/Menu0.png to Menu2.png

The game's own view draws them: needs what Tools/ApexPress/draw.js says, and Pillow. Then: python3 Art/Den/tv.py covers
"""
import os, subprocess
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
PRESS = os.path.join(ROOT, 'Tools', 'LaserPress')

subprocess.run(['node', os.path.join(PRESS, 'press.js'), 'menu', '1024', '1024', '0', '3', 'menu'], check=True)
for i in range(3):
    picture = Image.open(os.path.join(PRESS, 'out', 'menu', f'menu{i}.png')).convert('RGB')
    picture.resize((768, 768), Image.LANCZOS).save(os.path.join(ROOT, 'Assets', 'Resources', 'LaserTag', f'Menu{i}.png'), optimize=True)
