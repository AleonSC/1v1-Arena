#!/usr/bin/env python3
"""Run It Back's pictures for the menu: a back flip over the ghost, a vault, and the start of a wall run. The menu cuts from one to the next.

    python3 Art/RunItBack/menu.py      into Assets/Resources/RunItBack/Menu0.png to Menu2.png

The game's own view draws them: needs what Tools/ApexPress/draw.js says, and Pillow. What the numbers mean is in Menu() in
Tools/TapesPress/Press.cs. Then: python3 Art/Den/tv.py covers
"""
import os, subprocess
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
PRESS = os.path.join(ROOT, 'Tools', 'TapesPress')
SHOTS = ['3,4.6,-3.2,0.2,2.6,48,0.3', '2,4.15,-3.2,0,3.6,48,0.3', '3,1.7,2.6,0.2,3.4,50,0.4']

subprocess.run(['node', os.path.join(PRESS, 'press.js'), 'menu', '810', '810', '0', '1'] + [f'menu{i}:{s}' for i, s in enumerate(SHOTS)],
               check=True, stdin=subprocess.DEVNULL)
for i in range(3):
    # Three dots of the page are one of the game's
    picture = Image.open(os.path.join(PRESS, 'out', 'menu', f'menu{i}.png')).convert('RGB')
    picture.save(os.path.join(ROOT, 'Assets', 'Resources', 'RunItBack', f'Menu{i}.png'), optimize=True)
