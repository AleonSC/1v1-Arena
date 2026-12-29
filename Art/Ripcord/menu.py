"""The picture on the menu, in three layers seen from one eye: the canyon (Menu0), the two beasts (Menu1) and the two blades
meeting under them (Menu2). Core/GameArt.cs lays them over each other, lets them sway, and adds the sparks.
It is a moment of a real match, drawn by press.py, with everybody put where they look good.

    python3 menu.py          Menu0-2.png
    python3 menu.py try      all of it in one, in work/press/menu.png
"""
import copy, json, os, sys
os.environ.setdefault('TAG', 'menu')
import numpy as np
from PIL import Image
import press

SEED, WHEN = 9, '60'  # the mammoth against the phoenix, both awake
SIZE = 1024  # a square, 330 x 330 on the canvas of Core/GameArt.cs, with (0, 0) in its middle; 300 x 240 of it is always seen
EYE, TO, LENS = (0.1, 1.75, -6.2), (0.0, 1.27, 0.0), 37
INK = 1.5  # it's shown small: thicker lines than in the game


def turn(x=0, y=0, z=0):
    a, b, c = np.radians([x, y, z]); s, k = np.sin, np.cos
    return (np.array([[k(b), 0, s(b)], [0, 1, 0], [-s(b), 0, k(b)]]) @ np.array([[1, 0, 0], [0, k(a), -s(a)], [0, s(a), k(a)]]) @ np.array([[k(c), -s(c), 0], [s(c), k(c), 0], [0, 0, 1]]))


# Where each of them goes: a player's blade and beast. The beasts in the match look at each other; that is where the turning starts from.
BLADES = [((-0.70, 0.47, -1.35), turn(-15, 0, -13)), ((0.70, 0.49, -1.3), turn(-15, 0, 13))]
BEASTS = [((-1.04, 1.42, 1.3), 0.66, 14), ((0.98, 1.36, 0.9), 0.62, -14)]


def upright(m):
    """What takes away how a blade leaned."""
    u = m[:, 2] / np.linalg.norm(m[:, 2]); v = np.cross(u, [0, 1, 0]); x = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]])
    return np.eye(3) + x + x @ x / (1 + u[1])


def staged(page):
    q = page['cameras'][-1]; page['cameras'] = [q]; page['screen'] = [SIZE * 2] * 2
    eye, to = np.array(EYE), np.array(TO); f = (to - eye) / np.linalg.norm(to - eye); r = np.cross([0, 1, 0], f); r /= np.linalg.norm(r)
    q.update(w=SIZE * 2, h=SIZE * 2, fov=LENS, at=eye.tolist(), ahead=f.tolist(), right=r.tolist(), up=np.cross(f, r).tolist())
    keep, middles, near = [], {}, [np.linalg.norm(np.array(p) - eye) for p, *_ in BEASTS]
    for t in q['things']:
        kind, m = t['shader'].split('/')[-1], np.array(t['at']).reshape(3, 4)
        if kind in ('RipPlace', 'RipSky', 'RipCloud', 'RipLava'): t['layer'] = 0
        elif kind == 'RipBeast':
            i = int(t['values']['_Whose'][0]); at, big, way = BEASTS[i]; was = m[:, :3]
            side = was @ [0, -1, 0]; ang = np.degrees(np.arctan2(side[0], side[2])); m = np.column_stack([turn(y=(90 if i == 0 else -90) - ang + way) @ was * big, at]); t['layer'] = 1; t['values']['_Move'][3] = 0
        elif kind == 'RipSolid':
            red = t['values']['_Tint'][0] > 0.6; i = 0 if red else 1; at, lean = BLADES[i]; mid, up = middles.setdefault(i, (m[:, 3].copy(), upright(m))); lean = lean @ up; m = np.column_stack([lean @ m[:, :3], lean @ (m[:, 3] - mid) + at]); t['layer'] = 2
        else: continue
        t['at'] = m.ravel().tolist(); keep.append(t)
    q['things'] = keep; k = SIZE * 2 / 1080
    for b in q['blits']:
        if b['to']: small = b['to']['w'] < q['blits'][0]['to']['w']; b['small'] = small
        b['values'].update(_Unit=[k * INK, 1 / k / INK, 1080 / INK, 1080 / INK], _AuraFar=[*near, 0, 0], _Grade=[0, 1.06, 0, 0], _Hush=[1, 1, 1, 0], _Lines=[0.5, 0.5, 0, 560], _Cut=[0, 0, 76, 0])
    for b in q['blits']:
        if b['to']: b['to']['w'] = b['to']['h'] = SIZE // 2 if b.pop('small') else SIZE * 2
    return page


def layer(tool, page, n, back):
    page = copy.deepcopy(page); q = page['cameras'][0]
    for t in q['things']: t['hidden'] = t['layer'] != n
    q['things'] = [t for t in q['things'] if t['layer'] == n or n == 0]
    if back is not None: q['back'] = [back] * 3 + [0]
    return np.array(tool.moment('menu', hud=False, page=page).resize((SIZE, SIZE), Image.LANCZOS), 'f4') / 255


if __name__ == '__main__':
    press.run([WHEN], seed=SEED, place=0, wide=1, lines=1080)
    page = staged(json.load(open(f'{press.SHOTS}/{WHEN}.json'))); tool = press.Press()
    if 'try' in sys.argv: tool.moment('menu', hud=False, page=copy.deepcopy(page)).resize((SIZE, SIZE), Image.LANCZOS).save(os.path.join(press.WORK, 'menu.png')); raise SystemExit
    for n in range(3):
        to = os.path.join(press.RES, 'Ripcord', f'Menu{n}.png')
        if n == 0: Image.fromarray((layer(tool, page, 0, None) * 255).round().astype('u1')).save(to); continue
        black, white = layer(tool, page, n, 0.0), layer(tool, page, n, 1.0)  # what lets the back through differs between the two
        a = np.clip(1 - (white - black).mean(2, keepdims=True), 0, 1); c = np.where(a > 0.004, black / np.maximum(a, 0.004), 0)
        Image.fromarray((np.clip(np.dstack([c, a]), 0, 1) * 255).round().astype('u1')).save(to)
