#!/usr/bin/env python3
"""No Picnic's picture for the menu: a raccoon makes off with lunch, as eight pictures that go round: Assets/Resources/NoPicnic/Menu0.png to Menu7.png.

    python3 Art/NoPicnic/menu.py

The game's own view draws them: needs what Tools/ApexPress/draw.js says, and Pillow. Then: python3 Art/Den/tv.py covers
"""
import os, subprocess
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
subprocess.run(['node', 'Tools/PicnicPress/press.js', 'menu', '1100', '1100', '-1', '4', 'menu', '--eye', '-2.6,8.2,-12.4', '--to', '-6.35,0.95,-0.9', '--fov', '17.5'], cwd=ROOT, check=True)
for i in range(8):
    picture = Image.open(os.path.join(ROOT, f'Tools/PicnicPress/out/menu/{i}.png')).convert('RGB').resize((550, 550), Image.LANCZOS)
    picture.quantize(256, method=Image.Quantize.MEDIANCUT, kmeans=2).save(os.path.join(ROOT, f'Assets/Resources/NoPicnic/Menu{i}.png'), optimize=True)
