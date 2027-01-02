"""The picture of Sumo Ring in the menu: python3 menu.py. The game's own shaders draw it (print.mjs): four moments of a clash, straight
into Assets/Resources/SumoRing. Afterwards: python3 ../Den/tv.py covers"""
import os, subprocess
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'SumoRing')
WORK = os.environ.get('SUMO_WORK', os.path.join(HERE, 'work'))
MOMENTS = 14, 25, 33, 41  # here they come; nearly there; the clash; and off he goes

if __name__ == '__main__':
    subprocess.run(['node', os.path.join(HERE, 'print.mjs'), '900', f'menu:1:{",".join(map(str, MOMENTS))}:menu'], check=True)
    for i, step in enumerate(MOMENTS):
        # 256 colours are plenty for a print, and a third of the size
        picture = Image.open(os.path.join(WORK, f'menu-{step}-menu.png')).convert('RGB')
        picture.quantize(256, method=Image.Quantize.MEDIANCUT, kmeans=2, dither=Image.Dither.FLOYDSTEINBERG).save(os.path.join(OUT, f'Menu{i}.png'), optimize=True)
