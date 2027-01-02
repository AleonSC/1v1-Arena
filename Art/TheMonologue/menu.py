"""The menu's picture: three layers from one eye, which Core/GameArt.cs moves a little against each other.

    python3 menu.py            Menu0.png (the control room), Menu1.png (the villain and Fluffy), Menu2.png (the hero): a minute
    python3 menu.py quick      smaller and rougher, into work/
"""
import sys
from base import *
from film import *

SIZE = 1024  # a square, 330 x 330 on the canvas of GameArt.cs, with (0, 0) in its middle
EYE, AT, FOV, ROLL = (11.3, 21.85, -1.35), (11.95, 22.2, 1.67), 44, -7
BAD = 'point', 0.4, 196, 0.7, 0.9  # his move, how far into it, which way he faces, his mouth and his frown


def menu(size=SIZE, samples=48, out=OUT):
    from PIL import Image
    stage(); furniture()
    bad, at = person('Villain', BAD[0], BAD[1], 12.6, 20.6, 1.67, BAD[2], BLUE, *BAD[3:], hold('Villain', BAD[0]))
    good, head = person('Hero', 'cool', 0.4, 11.3, 20.12, 0.15, 188, RED, 0.1, 0.4, hold('Hero', 'cool'))
    bad += THERE['Podium'] + THERE['Cat']
    moved = {'bad': [key(EYE, at, 1.3)], 'good': [key(EYE, head, 0.9)]}
    room = [o for o in bpy.data.objects if o.type == 'MESH' and o not in bad and o not in good]
    cam = camera(EYE, AT, FOV, ROLL); sc = bpy.context.scene

    def shot(name, seen, lamp, clear):
        for o in room + bad + good: o.visible_camera = o in seen; o.hide_render = o not in seen and o not in room
        for k, l in moved.items():
            for o in l: o.hide_render = k != lamp
        sc.render.film_transparent = clear; sc.render.image_settings.color_mode = 'RGBA' if clear else 'RGB'
        path = os.path.join(WORK, name + '.png'); kit.render(path, cam, (size, size), samples, (0, 0, 0), 0.3)
        im = Image.open(path).convert('RGBA' if clear else 'RGB'); im.save(os.path.join(out, name + '.png'), optimize=True)
        print(name, im.size, flush=True); return im
    a = shot('Menu0', room, None, False); b, c = shot('Menu1', bad, 'bad', True), shot('Menu2', good, 'good', True)
    a = a.convert('RGBA'); a.alpha_composite(b); a.alpha_composite(c); a.convert('RGB').save(os.path.join(WORK, 'Menu.png'))


if __name__ == '__main__':
    if 'quick' in sys.argv: menu(420, 12, WORK)
    else: menu()
