"""The figures, each on the bones of the game's own, and pictures of one: python3 look.py farmer/bedtime writes work/farmer-bedtime-front.png,
-face.png and -back.png, printed as the game prints it. farmer/today and alien/today are the ones it had before."""
from sculpt import *
import stand, press, farmers, aliens, before
from PIL import Image


def parts(name):
    """A figure's body and hands, lit; `today` is the one the game had."""
    who, what = name.split('/')
    if what == 'today': return light(getattr(before, who)()), light(getattr(people, who + '_hands')())
    return (light(getattr(farmers, what)()), light(farmers.hands())) if who == 'farmer' else (light(getattr(aliens, what)()), light(aliens.hands(what)))


POSES = {'farmer': ([((-0.45, -1, 0.05), (0.15, -0.75, 0.60), 'Fist'), ((0.42, -0.9, 0.20), (0.10, 0.10, 1), 'Grip')], [((-0.13, -1, 0.02), (-0.06, -1, -0.10)), ((0.16, -1, 0.14), (0.06, -1, -0.16))]),
         'alien': ([((-0.50, -1, 0.10), (-0.10, -0.55, 0.75), 'Open'), ((0.55, -0.8, 0.35), (0.10, 0.30, 1), 'Open')], [((-0.14, -1, -0.02), (-0.05, -1, -0.16)), ((0.15, -1, 0.22), (0.04, -1, -0.15))])}


def posed(name): who = name.split('/')[0]; b, h = parts(name); return people.pose(b, h, FARMER if who == 'farmer' else ALIEN, *POSES[who])


VIEWS = {'front': ((620, 860), 25, 8, True), 'face': ((620, 600), 18, 7, False), 'back': ((620, 760), 200, 8, True)}  # size, from where, all of them or the face

if __name__ == '__main__':
    machine = press.Press(False)
    for name in sys.argv[1:]:
        kit.clear(); a = stand.arrays(posed(name)); who = name.split('/')[0]; alien = who == 'alien'; print(name, sum(len(t) for _, t in a), 'triangles', flush=True)
        for view, (size, yaw, up, whole) in VIEWS.items():
            far, high, fov = (4.2 if alien else 3.8, 1.12 if alien else 0.92, 34) if whole else (1.45, 1.98 if alien else 1.62, 27)
            stand.picture(machine, a, size=size, yaw=yaw, up=up, far=far, at=high, fov=fov, team=(0.05, 0.36, 1.0) if alien else (1.0, 0.09, 0.06)).save(os.path.join(press.WORK, f'{who}-{name.split("/")[1]}-{view}.png'))
