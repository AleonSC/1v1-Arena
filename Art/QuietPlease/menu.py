#!/usr/bin/env python3
"""Quiet Please's picture for the menu: a bell on the floor of the library, the librarian over it, and somebody who holds their breath, each on a layer of their own.

    python3 Art/QuietPlease/menu.py      into Assets/Resources/QuietPlease/Menu0.png (the library), Menu1.png (her), Menu2.png (player 1)

The game's own view draws them: needs what Tools/ApexPress/draw.js says, and numpy and Pillow. Then: python3 Art/Den/tv.py covers
"""
import os, subprocess
import numpy as np
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'QuietPlease')
PRESS = os.path.join(ROOT, 'Tools', 'QuietPress')

subprocess.run(['node', os.path.join(PRESS, 'press.js'), 'menu', '1024', '1024', '0', '8'], env={**os.environ, 'QUIET_MENU': '1'}, check=True)
read = lambda name: np.asarray(Image.open(os.path.join(PRESS, 'out', 'menu', name + '.png')).convert('RGB')).astype(np.float32) / 255

Image.fromarray((read('hall') * 255).round().astype(np.uint8)).save(os.path.join(OUT, 'Menu0.png'), optimize=True)
bare = (read('none-white') - read('none-black')).mean(2)
for i, name in enumerate(('Librarian', 'Player 1')):
    dark, light = read(name + '-black'), read(name + '-white')
    a = np.clip(1 - (light - dark).mean(2) / np.maximum(bare, 1e-3), 0, 1)
    color = np.clip(dark / np.maximum(a, 1e-3)[..., None], 0, 1) * (a > 0)[..., None]
    Image.fromarray((np.dstack([color, a]) * 255).round().astype(np.uint8)).save(os.path.join(OUT, f'Menu{i + 1}.png'), optimize=True)
