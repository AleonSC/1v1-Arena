"""The menu's picture: red's belt, a duck in the hand, and a banana peel on its way over.

    python3 menu.py [quick]

Three layers, which GameArt.cs moves a little: the station, the hand, and what is thrown.
"""
import os, sys
import numpy as np
from PIL import Image
import look

EYE, TO, FOV = (-1.0, 2.75, -4.6), (0.1, 0.36, 0.25), 44


def at(x, y, z, turn=(0, 0, 0), size=1.0):
    a, b, c = np.radians(turn)
    rx = np.array([[1, 0, 0], [0, np.cos(a), -np.sin(a)], [0, np.sin(a), np.cos(a)]])
    ry = np.array([[np.cos(b), 0, np.sin(b)], [0, 1, 0], [-np.sin(b), 0, np.cos(b)]])
    rz = np.array([[np.cos(c), -np.sin(c), 0], [np.sin(c), np.cos(c), 0], [0, 0, 1]])
    m = np.zeros((3, 4)); m[:, :3] = ry @ rx @ rz * size; m[:, 3] = (x, y, z); return m


def piece(name, m, kind=0, run=0.0, glow=0.0, red=False): return (name, m, dict(_Kind=float(kind), _Run=float(run), _Glow=glow, _Tint=(*look.RED, 1) if red else (1, 1, 1, 0)))


def main(size):
    top = 0.06
    room = [piece('hall', at(3.15, 0, 0)), piece('station', at(0, 0, 0), red=True), piece('belt', at(0, 0, 0), 1, 0.3), piece('sides', at(0, 0, 0), 1, 0.2)]
    # FOOD, MUSIC, TOYS, and the trash
    for k, (x, z, word) in enumerate(((-1.45, 1.89, 5), (-1.45, 0.09, 6), (1.45, 1.89, 1), (1.45, 0.09, 12))):
        m = at(x, 0.62, z, (24, 0, 0)); room += [piece('sign', m)] + [piece(h, m, 2, word, 0.45 if k == 1 else 0) for h in ('upper', 'lower')]
    for name, x, z, y in (('ukulele', 0.02, 1.75, 20), ('skate', -1.35, -0.55, -30), ('boot', 0.05, -1.25, 30), ('cheese', -1.3, 1.25, 10), ('mug', 0.1, 0.95, 200)): room.append(piece(name, at(x, top, z, (0, y, 0))))
    hand = [piece('duck', at(-0.12, 0.60, -0.15, (8, -20, 6), 1.2)), piece('grip', at(-0.10, 1.02, -0.17, (14, 5, 4), 1.15), red=True)]
    thrown = [piece('peel', at(0.72, 1.42, -1.3, (40, 30, -35), 1.1))]
    st = look.Studio(size, size); out = os.path.join(look.RES, 'Menu%d.png'); layers = []
    for n, things in enumerate((room, hand, thrown)):
        im = st.draw(things, EYE, TO, FOV, alone=n > 0); im.save(out % n, optimize=True); layers.append(im.convert('RGBA'))
    for im in layers[1:]: layers[0].alpha_composite(im)
    os.makedirs(os.path.join(look.HERE, 'work'), exist_ok=True); layers[0].convert('RGB').save(os.path.join(look.HERE, 'work', 'menu.png'))


if __name__ == '__main__': main(512 if 'quick' in sys.argv else 1024)
