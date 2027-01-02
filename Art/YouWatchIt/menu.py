#!/usr/bin/env python3
"""You Watch It's pictures for the menu: the same look up from the lock four times, and every time it's nearer.

    python3 Art/YouWatchIt/menu.py      into Assets/Resources/YouWatchIt/Menu0.png to Menu3.png

The game's own view draws them: needs what Tools/ApexPress/draw.js says, and Pillow. Then: python3 Art/Den/tv.py covers
"""
import os, subprocess
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'); PRESS = os.path.join(ROOT, 'Tools', 'WatchPress')
for i, at in enumerate((11, 7, 4, 1)):
    subprocess.run(['node', os.path.join(PRESS, 'press.js'), 'menu', '1024', '1024', '0', '8', '0.5'] + ['--quick', '1'] * (i > 0), env={**os.environ, 'WATCH_AT': f'{at},0', 'WATCH_SCRIPT': 'up:0-9;down:0-9', 'WATCH_LOOK': '5,1'}, check=True)
    Image.open(os.path.join(PRESS, 'out', 'menu', '0.5.png')).convert('RGB').save(os.path.join(ROOT, 'Assets', 'Resources', 'YouWatchIt', f'Menu{i}.png'), optimize=True)
