"""How the ninja moves, without Unity: first `dotnet run` in Tools/MoonPoses, then

    python3 poses.py LightKatana Run    a picture of each strip in work/, seen from the side
    ... front | behind | top            or from there
    ... big                             bigger and cleaner

Needs what export.py leaves in work/."""
import sys
from menu import *

VIEWS = {'side': (1, .12, .12), 'front': (.35, .15, 1), 'behind': (-.35, .3, -1), 'top': (.02, 1, -.02)}


def scarf(neck):
    """The game's flies by itself: here it only hangs down its back."""
    t = [Vector(r) for r in neck]
    at_ = lambda x, y, z: [r[0] * x + r[1] * y + r[2] * z + r[3] for r in t]
    out = []
    for s, l in ((-1, .55), (1, .43)):
        for i in range(10):
            u = i / 9
            for k in (-1, 1): out.append(at_(s * .035 + k * (.03 + .025 * u), -.045 - l * u, -.12 - .06 * u))
    return out


def strip(name, view='side', big=False):
    shots = json.load(open(os.path.join(WORK, 'strips.json')))[name]
    kit.clear()
    sc = bpy.context.scene
    away = U(*VIEWS[view]).normalized()
    side = away.cross(Vector((0, 0, 1))).normalized() if view != 'top' else Vector((0, 1, 0))
    apart, tall = (2.5 if len(shots[0]) > 1 else 1.6), 2.3 if view != 'top' else 3.4
    row = min(len(shots), 7 if len(shots[0]) > 1 else 10); rows = math.ceil(len(shots) / row)
    high = side.cross(away)
    for i, shot in enumerate(shots):
        spot = side * (-(i % row - (row - 1) / 2) * apart) - high * (i // row * tall)
        for k, who in enumerate(shot):
            who['scarf'] = scarf(who['neck'])
            POSES['now'] = who
            ninja('now', RED if k == 0 else BLUE, Matrix.Translation(spot))
    wide, tall = apart * row + .4, tall * rows + .2
    cam = eye((0, 0, 0), (0, 0, 1), 20); cam.data.type = 'ORTHO'; cam.data.ortho_scale = max(wide, tall)
    cam.location = U(0, .98, 0) - high * ((rows - 1) * (tall - .2) / rows / 2) + away * 40; cam.rotation_euler = away.to_track_quat('Z', 'Y').to_euler()
    lamp('SUN', (0, 0, 0), (1, .96, .9), 3.2, .05, tuple(-c for c in (.5, .8, .5)))
    lamp('SUN', (0, 0, 0), (.6, .75, 1), 1.2, .1, (.6, -.3, .8))
    px = min(2400, int(wide * (190 if big else 100)))
    kit.render(os.path.join(WORK, f'{name}-{view}.png'), cam, (px, int(px * tall / wide)), 24 if big else 8, (.4, .42, .47), 0)


if __name__ == '__main__':
    views = [a for a in sys.argv[1:] if a in VIEWS] or ['side']
    for n in [a for a in sys.argv[1:] if a not in VIEWS and a != 'big']:
        for v in views: strip(n, v, 'big' in sys.argv)
