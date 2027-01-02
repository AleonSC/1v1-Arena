#!/usr/bin/env python3
"""Pointed Out's pictures for the menu: the crowd as the seeker sees it, the pointer over it from in there, the pointer closer, and the cursor.

    python3 Art/PointedOut/menu.py      into Assets/Resources/PointedOut/Menu0.png to Menu3.png

The game's own view draws them: needs what Tools/PointPress/press.js says, and Pillow. Then: python3 Art/Den/tv.py covers
"""
import os, re, subprocess
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
PRESS, INTO = os.path.join(ROOT, 'Tools', 'PointPress'), os.path.join(ROOT, 'Assets', 'Resources', 'PointedOut')

# Whose screen, and where the pointer is: to the right, ahead, which way they look and how far up (PLACE in Press.cs)
for i, (who, place) in enumerate([('seeker', None), ('hider', '-3,16,30,22'), ('hider', '-2,10,30,24')]):
    env = dict(os.environ, **({'PLACE': place} if place else {}))
    subprocess.run(['node', os.path.join(PRESS, 'press.js'), 'menu', '360', '360', who, '7', '0.5', '2.2', '--bare'], check=True, stdin=subprocess.DEVNULL, env=env)
    picture = Image.open(os.path.join(PRESS, 'out', 'menu', '2.2.png')).convert('RGB')
    picture.resize((720, 720), Image.NEAREST).save(os.path.join(INTO, f'Menu{i}.png'), optimize=True)  # a dot of the game is two

# The cursor, from the same drawing as the big one
text = open(os.path.join(ROOT, 'Assets/Scripts/Scenarios/PointedOut/HallShape.cs'), encoding='utf-8').read()
rows = re.findall(r'"([ Xo]+)"', re.search(r'Arrow = \{(.*?)\}', text).group(1))
cursor = Image.new('RGBA', (11, len(rows)))
for y, row in enumerate(rows):
    for x, c in enumerate(row):
        if c != ' ': cursor.putpixel((x, y), (252, 248, 240, 255) if c == 'o' else (10, 10, 18, 255))
whole = Image.new('RGBA', (720, 720))  # as large as the others, the tip in the middle
whole.paste(cursor.resize((11 * 8, len(rows) * 8), Image.NEAREST), (360, 360))
whole.save(os.path.join(INTO, 'Menu3.png'), optimize=True)
