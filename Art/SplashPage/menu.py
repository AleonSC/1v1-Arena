#!/usr/bin/env python3
"""Splash Page's pictures for the menu: face to face, a kick, the panels, and what they were for. The menu cuts from one to the next.

    python3 Art/SplashPage/menu.py      into Assets/Resources/SplashPage/Menu0.png to Menu3.png

The game's own drawing makes them: needs the .NET 8 SDK, and Pillow. Then: python3 Art/Den/tv.py covers
"""
import os, subprocess, tempfile
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')

with tempfile.TemporaryDirectory() as out:
    subprocess.run(['dotnet', 'run', '-c', 'Release', '--project', os.path.join(ROOT, 'Tools', 'SplashFrames'), '--', out, 'menu'], check=True)
    for i in range(4):
        picture = Image.open(os.path.join(out, f'menu{i}.png')).convert('RGB')
        w, h = picture.size
        picture.crop(((w - h) // 2, 0, (w + h) // 2, h)).resize((768, 768), Image.LANCZOS).save(os.path.join(ROOT, 'Assets', 'Resources', 'SplashPage', f'Menu{i}.png'), optimize=True)
