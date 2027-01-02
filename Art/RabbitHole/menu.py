#!/usr/bin/env python3
"""Rabbit Hole's picture for the menu: the hole, and Alice and the White Rabbit on their way down, each on a layer of their own.

    python3 Art/RabbitHole/menu.py      into Assets/Resources/RabbitHole/Menu0.png (the hole), Menu1.png (him), Menu2.png (her)

The game's own view draws them: needs what Tools/ApexPress/draw.js says, and numpy and Pillow. Then: python3 Art/Den/tv.py covers
"""
import os, subprocess
import numpy as np
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'RabbitHole')
PRESS = os.path.join(ROOT, 'Tools', 'RabbitPress')

subprocess.run(['node', os.path.join(PRESS, 'press.js'), 'menu', '1024', '1024', '-1', '5', '4.2', '--eye', '0,0,-10.5', '--to', '0,0,0', '--fov', '50'],
               env={**os.environ, 'RABBIT_MENU': '1', 'RABBIT_FROM': '300'}, check=True)
read = lambda name: np.asarray(Image.open(os.path.join(PRESS, 'out', 'menu', name + '.png')).convert('RGB')).astype(np.float32) / 255

Image.fromarray((read('hole') * 255).round().astype(np.uint8)).save(os.path.join(OUT, 'Menu0.png'), optimize=True)
for i, name in enumerate(('WhiteRabbit', 'Alice')):
    dark, light = read(name + '-black'), read(name + '-white')
    a = np.clip(1 - (light - dark).mean(2) / max(1e-3, (light[2, 2] - dark[2, 2]).mean()), 0, 1)  # what shows of the paper behind isn't them
    a[a < 0.02] = 0
    color = np.clip(dark / np.maximum(a, 1e-3)[..., None], 0, 1) * (a > 0)[..., None]
    Image.fromarray((np.dstack([color, a]) * 255).round().astype(np.uint8)).save(os.path.join(OUT, f'Menu{i + 1}.png'), optimize=True)
