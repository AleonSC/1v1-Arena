#!/usr/bin/env python3
"""Hard Shoulder's pictures for the menu: the assassin on the cab on a summer evening, the same with a shot, and in the rain. The menu goes from one to the next.

    python3 Art/HardShoulder/menu.py      into Assets/Resources/HardShoulder/Menu0.png to Menu2.png

The game's own view draws them: needs what Tools/ApexPress/draw.js says, and Pillow. Then: python3 Art/Den/tv.py covers
"""
import glob, os, subprocess
from concurrent.futures import ThreadPoolExecutor
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
PRESS = os.path.join(ROOT, 'Tools', 'ShoulderPress')
EYE = ['--eye', '-4.7,1.9,8', '--to', '.1,3.0,0', '--fov', '40']  # in front of the truck, on its left
STANDS = 'place=.7,0 calm aim=-24,-12'  # where the assassin is, and where they look


def shoot(i):
    look, at, more = [('sun', '3.33', ''), ('sun', '3.36', ' shoot'), ('rain', '3.3', '')][i]
    out = os.path.join(PRESS, 'out', f'menu{i}')
    subprocess.run(['node', os.path.join(PRESS, 'press.js'), f'menu{i}', '1024', '1024', 'killer', '5', look, at, '--out', out, *EYE], env={**os.environ, 'HARD_SET': STANDS + more}, check=True)
    picture = Image.open(os.path.join(out, at + '.png')).convert('RGB').crop((50, 50, 974, 974))  # without the black bars
    picture.resize((768, 768), Image.LANCZOS).save(os.path.join(ROOT, 'Assets', 'Resources', 'HardShoulder', f'Menu{i}.png'), optimize=True)


subprocess.run(['dotnet', 'build', '-c', 'Release', '-v', 'q', '--nologo'], cwd=PRESS, check=True)
with ThreadPoolExecutor(3) as pool: list(pool.map(shoot, range(3)))
