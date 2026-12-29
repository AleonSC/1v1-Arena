"""python3 shot.py look moment [scale] [samples]: one picture."""
import sys, time
from moments import *
import looks

if __name__ == '__main__':
    t = time.time(); name, moment = sys.argv[1:3]; scale = float(sys.argv[3]) if len(sys.argv) > 3 else 1; samples = int(sys.argv[4]) if len(sys.argv) > 4 else 64
    s = new(); city, m = setup(moment); look = getattr(looks, name.capitalize())(); look.scale, look.moment, look.SUN = scale, moment, V(m['sun']).normalized()
    eye = camera(m['eye'], m['yaw'], m['pitch'], m['roll']); aim = ray(city, eye); me = m['me']; look.city, look.eye, look.aim = city, eye, aim
    print('aims at', aim[0], 'owner', city.owner[aim[0]], 'distance %.1f' % (aim[2] - eye.translation).length, 'score', city.score(), flush=True)
    fs = faces(city, look.pieces); look.town(fs, f'{name}-{moment}')
    at, yaw, pose = m['rival']; rival(look, 1 - me, at, yaw, dict(stand=STAND, leap=LEAP)[pose]); look.nozzle = hand(look, me, eye, **m['hand'])
    look.world(city, eye); print('built %.0fs' % (time.time() - t), flush=True)
    im = look.render(f'{W}/{name}-{moment}', scale, samples).convert('RGBA'); print('rendered %.0fs' % (time.time() - t), flush=True)
    look.jet(im); look.hud(im, city.score(), me, city.owner[aim[0]] == 1 - me); im.convert('RGB').save(f'{W}/{name}-{moment}.png'); print('done %.0fs' % (time.time() - t), flush=True)
