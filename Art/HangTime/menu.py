#!/usr/bin/env python3
"""Hang Time's picture for the menu: the avenue, The Gumshoe on his line and The Magpie in the middle of a kick, each on a layer of their own.

    python3 Art/HangTime/menu.py      into Assets/Resources/HangTime/Menu0.png (the avenue), Menu1.png (The Magpie), Menu2.png (The Gumshoe)

The game's own view draws them: needs what Tools/ApexPress/draw.js says, and numpy and Pillow. Then: python3 Art/Den/tv.py covers
"""
import os, subprocess
import numpy as np
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'HangTime')
PRESS = os.path.join(ROOT, 'Tools', 'HangPress')

subprocess.run(['node', os.path.join(PRESS, 'press.js'), 'menu', '1024', '1024', '0', '8', '6'], env={**os.environ, 'HANG_MENU': '1'}, check=True)
read = lambda name: np.asarray(Image.open(os.path.join(PRESS, 'out', 'menu', name + '.png')).convert('RGB')).astype(np.float32) / 255

Image.fromarray((read('avenue') * 255).round().astype(np.uint8)).save(os.path.join(OUT, 'Menu0.png'), optimize=True)
bare = (read('none-white') - read('none-black')).mean(2)
for i, name in enumerate(('Magpie', 'Gumshoe')):
    dark, light = read(name + '-black'), read(name + '-white')
    a = np.clip(1 - (light - dark).mean(2) / np.maximum(bare, 1e-3), 0, 1)  # what shows of the paper behind isn't them
    a = np.clip((a - 0.12) / 0.80, 0, 1)
    color = np.clip(dark / np.maximum(a, 1e-3)[..., None], 0, 1) * (a > 0)[..., None]
    Image.fromarray((np.dstack([color, a]) * 255).round().astype(np.uint8)).save(os.path.join(OUT, f'Menu{i + 1}.png'), optimize=True)
