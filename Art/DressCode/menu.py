#!/usr/bin/env python3
"""Dress Code's pictures for the menu: a stance, then each strikes once and the other gets under it. The menu fades from one to the next.

    python3 Art/DressCode/menu.py      into Assets/Resources/DressCode/Menu0.png to Menu2.png

The game's own view draws them: needs what Tools/ApexPress/draw.js says, and Pillow. Then: python3 Art/Den/tv.py covers
"""
import os, subprocess
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
PRESS = os.path.join(ROOT, 'Tools', 'DressPress')

subprocess.run(['node', os.path.join(PRESS, 'press.js'), 'menu', '1024', '1024', '0', '3'], env={**os.environ, 'DRESS_MENU': '1', 'DRESS_ROBES': '0,1'}, check=True)
for i in range(3):
    picture = Image.open(os.path.join(PRESS, 'out', 'menu', f'menu{i}.png')).convert('RGB')
    picture.resize((768, 768), Image.LANCZOS).save(os.path.join(ROOT, 'Assets', 'Resources', 'DressCode', f'Menu{i}.png'), optimize=True)
