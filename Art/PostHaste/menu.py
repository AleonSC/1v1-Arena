"""The picture of Post Haste in the menu: python3 menu.py. The game's own shaders draw it (print.mjs), once behind everybody and once
for each of three moments without what is behind them, straight into Assets/Resources/PostHaste. Afterwards: python3 ../Den/tv.py covers"""
import os, subprocess
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'PostHaste')
WORK = os.environ.get('POSTS_WORK', os.path.join(HERE, 'work'))
MOMENTS = 'still-still:menu:1:30', 'duck-hookl:menu:1:46', 'duck-hookl:menu:1:57'  # both wait; red is down already; and over it goes

if __name__ == '__main__':
    white, black = 'men,posts,paint', 'men,posts,paint,black'
    subprocess.run(['node', os.path.join(HERE, 'print.mjs'), '1024', MOMENTS[0] + '/lake,sky', MOMENTS[0] + '/none', *(f'{m}/{only}' for m in MOMENTS for only in (white, black))], check=True)
    def read(moment, only): return np.asarray(Image.open(os.path.join(WORK, moment.replace(':1:', '-').replace(':', '-') + '-' + only.replace(',', '-') + '.png')).convert('RGB'), np.float32) / 255
    paper = read(MOMENTS[0], 'none')
    Image.fromarray((read(MOMENTS[0], 'lake,sky') * 255 + 0.5).astype(np.uint8)).save(os.path.join(OUT, 'Menu0.png'), optimize=True)
    for i, moment in enumerate(MOMENTS):
        # On white and on black: where both are the same, nothing shines through
        on_white, on_black = read(moment, white), read(moment, black)
        solid = 1 - ((on_white - on_black) / paper).mean(-1).clip(0, 1)
        solid[solid < 0.02] = 0
        color = np.where(solid[..., None] > 0, on_black / np.maximum(solid[..., None], 0.02), 0.5).clip(0, 1)
        Image.fromarray((np.dstack((color, solid)) * 255 + 0.5).astype(np.uint8)).save(os.path.join(OUT, f'Menu{i + 1}.png'), optimize=True)
