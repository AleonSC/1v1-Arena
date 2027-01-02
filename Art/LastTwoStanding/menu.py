#!/usr/bin/env python3
"""Last Two Standing's pictures for the menu: the two face to face, Olive fires, Grey fires. The menu fades from one to the next.

    python3 Art/LastTwoStanding/menu.py      into Assets/Resources/LastTwoStanding/Menu0.png to Menu2.png

The game's own view draws them: needs what Tools/ApexPress/draw.js says, and Pillow. Then: python3 Art/Den/tv.py covers
"""
import os, subprocess
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
PRESS = os.path.join(ROOT, 'Tools', 'StandingPress')

subprocess.run(['node', os.path.join(PRESS, 'press.js'), 'menu', '1024', '1024', '0', '3', '2', '-21', '0'], env={**os.environ, 'STANDING_MENU': '1'}, check=True)  # where in the street, and which way they stand
for i in range(3):
    picture = Image.open(os.path.join(PRESS, 'out', 'menu', f'menu{i}.png')).convert('RGB')
    picture.resize((768, 768), Image.LANCZOS).save(os.path.join(ROOT, 'Assets', 'Resources', 'LastTwoStanding', f'Menu{i}.png'), optimize=True)
