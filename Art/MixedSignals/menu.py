"""The menu's picture: somebody at the belt with a thing in the hand, and a banana peel on its way over from the other side.

    python3 menu.py [quick]

It takes a moment out of a game that Tools/BeltFrames wrote down (work/game.bin, see README.md). Three layers, which GameArt.cs moves a
little: the hall, whoever stands in front, and what is thrown.
"""
import os, sys
import numpy as np
import look

WHEN, EYE, TO, FOV = 33.5, (0.95, 1.95, -2.55), (-0.12, 1.02, -0.62), 48


def at(x, y, z, turn=(0, 0, 0), size=1.0):
    a, b, c = np.radians(turn)
    rx = np.array([[1, 0, 0], [0, np.cos(a), -np.sin(a)], [0, np.sin(a), np.cos(a)]])
    ry = np.array([[np.cos(b), 0, np.sin(b)], [0, 1, 0], [-np.sin(b), 0, np.cos(b)]])
    rz = np.array([[np.cos(c), -np.sin(c), 0], [np.sin(c), np.cos(c), 0], [0, 0, 1]])
    m = np.zeros((3, 4)); m[:, :3] = ry @ rx @ rz * size; m[:, 3] = (x, y, z); return m


def main(size):
    _, _, things, folk, hands = min(look.frames(os.path.join(look.HERE, 'work', 'game.bin')), key=lambda f: abs(f[0] - WHEN))
    held = [t for t in things if t[2]['_Kind'] == 0 and t[1][1, 3] > 1.0 and t[1][2, 3] < -0.08 and abs(t[1][0, 3] - hands[0]) < 0.35]; print('held:', [t[0] for t in held])
    room = [t for t in things if not any(t is h for h in held)]
    peel = [('peel', at(0.62, 1.66, -0.75, (40, 30, -35), 0.62), dict(_Kind=0.0, _Run=0.0, _Glow=0.0, _Tint=(1, 1, 1, 0)))]
    st = look.Studio(size, size); out = os.path.join(look.RES, 'Menu%d.png'); layers = []
    for n, (what, who, shade) in enumerate(((room, folk[1:], folk[:1]), (held, folk[:1], ()), (peel, (), ()))):
        im = st.draw(what, EYE, TO, FOV, clock=(WHEN, 1, 0, 0), alone=n > 0, folk=who, only_shade=shade); im.save(out % n, optimize=True); layers.append(im.convert('RGBA'))
    for im in layers[1:]: layers[0].alpha_composite(im)
    layers[0].convert('RGB').save(os.path.join(look.HERE, 'work', 'menu.png'))


if __name__ == '__main__': main(512 if 'quick' in sys.argv else 1024)
