"""The menu's picture: the statue on its way over red's edge, and coins that got there first.

    dotnet run -c Release --project ../../Tools/PushFrames -- 7 14 work/game.bin
    python3 menu.py [quick]

Three layers, which GameArt.cs moves a little: the machine, the statue, and what flies past the camera.
"""
import os, sys
import numpy as np
from PIL import Image
import look

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Pushover')
WORK = os.environ.get('PUSH_WORK', os.path.join(HERE, 'work'))
EYE, TO, FOV = (2.3, 2.5, -14.2), (0.15, 1.75, -7.0), 42


def turn(axis, angle):
    a = np.radians(angle) / 2; v = np.array(axis, float); return np.array([*(v / np.linalg.norm(v) * np.sin(a)), np.cos(a)])


def times(a, b):
    x, y, z, w = a; X, Y, Z, W = b
    return np.array([w * X + x * W + y * Z - z * Y, w * Y - x * Z + y * W + z * X, w * Z + x * Y - y * X + z * W, w * W - x * X - y * Y - z * Z])


def main(size):
    d, k = list(look.frames(os.path.join(WORK, 'game.bin')))[-1]
    d, k = d.copy(), k.copy(); k[2:] = 0; k[0, 3] = -20; k[0, 6] = -11.6  # nothing in the way
    # The statue, leaning out over the edge
    d[0, :3] = (0.0, 0.62, -8.35); d[0, 3:7] = times(turn((1, 0, 0), -17), turn((0, 1, 0), 0))
    away = np.linalg.norm(d[:, (0, 2)] - d[0, (0, 2)], axis=1); keep = (away > 1.5) & (d[:, 2] > -8.9); keep[0] = True; d = d[keep]
    pile = len(d) - 1
    # On their way down, and past the camera
    rng = np.random.default_rng(4); fly = []
    for x, y, z in ((-2.4, 0.1, -9.6), (-1.2, -0.5, -9.9), (1.9, 0.2, -9.5), (2.9, -0.4, -9.9), (-3.1, -0.9, -10.0), (0.6, -0.9, -10.1)): fly.append((x, y, z))
    far = len(fly)
    for x, y, z in ((0.55, 3.35, -11.7), (3.05, 2.75, -11.9), (1.05, 1.05, -11.9), (2.75, 1.25, -11.6), (-0.6, 2.2, -11.2)): fly.append((x, y, z))
    new = np.zeros((len(fly), 10), 'f4')
    for n, at in enumerate(fly): new[n] = (*at, *times(turn(rng.normal(size=3), rng.uniform(20, 160)), turn((1, 0, 0), 70)), 0.44, 0.06, 1)
    d = np.concatenate([d, new])
    coins = np.arange(len(d) - 1); front = coins >= pile + far
    st = look.Studio(size, size); how = dict(time=6.0, aim=(-2.9, 1.5), calm=True)
    every = ('Machine', 'Ends', 'Signs', 'Panels', 'Flat', 'Chute')
    st.draw(d, k, EYE, TO, FOV, only=every, coins_too=coins[~front], **how).save(os.path.join(OUT, 'Menu0.png'), optimize=True)
    st.draw(d, k, EYE, TO, FOV, only=('Statue',), coins_too=coins[:0], **how).save(os.path.join(OUT, 'Menu1.png'), optimize=True)
    st.draw(d, k, EYE, TO, FOV, only=(), coins_too=coins[front], **how).save(os.path.join(OUT, 'Menu2.png'), optimize=True)
    a = Image.open(os.path.join(OUT, 'Menu0.png')).convert('RGBA')
    for n in (1, 2): a.alpha_composite(Image.open(os.path.join(OUT, f'Menu{n}.png')))
    a.convert('RGB').save(os.path.join(WORK, 'menu.png'))


if __name__ == '__main__': main(512 if 'quick' in sys.argv else 1024)
