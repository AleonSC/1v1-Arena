"""What's done after Blender: python finish.py [eye paper], from $WELL_WORK's renders to <look>_done.png there."""
import sys, os, json
HERE = os.path.dirname(os.path.abspath(__file__)); W = os.environ.get('WELL_WORK', '/tmp/well'); os.environ['SHOTGUN_WORK'] = W; sys.path.insert(0, os.path.join(HERE, '../../Art/Shotgun/source'))
from press import *
def glow(c, over, *k): hot = np.clip(c - over, 0, 1.5); return c + sum(blur(hot, r) * a for r, a in k)


def eye():
    c = load('eye.png'); h, w = c.shape[:2]; k = w / 1920; y, x = np.mgrid[0:1:h * 1j, 0:1:w * 1j]; mx, my = [q * k for q in json.load(open(os.path.join(W, 'eye.json')))['moon']]
    # moonlight comes down between you and the stones: the open part of the mouth, smeared away from it
    Y, X = np.mgrid[0:h, 0:w]; d = np.hypot(X - mx, Y - my); hot = np.clip(lum(c) - .30, 0, 1) * (d < 150 * k); ray = np.zeros((h, w)); n = 46
    for i in range(n): z = 1 + 4.6 * (i / n) ** 1.3; ray += nd.map_coordinates(hot, (my + (Y - my) / z, mx + (X - mx) / z), order=1) * (1 - i / n) ** 1.5 / n
    c = c + nd.gaussian_filter(ray, 7 * k)[..., None] * np.array([.50, .68, 1.0]) * .85; c = glow(c, .72, (5 * k, .25), (34 * k, .30), (120 * k, .35))
    g = lum(c)[..., None]; dark = np.clip(1 - g * 2.4, 0, 1); c = c + dark * np.array([-.012, .002, .018]); c = np.clip(c * 1.14, 0, 1); c = c + .16 * c * (1 - c) * (2 * c - 1) * 2; c = c * (1 - 1.5 * (((x - .52) ** 2 + (y - .46) ** 2) ** 1.4))[..., None]; save(c + noise(h, w, .7, 2)[..., None] * .016, 'eye_done.png')


def paper():
    c = load('paper.png'); h, w = c.shape[:2]; k = w / 1920; y, x = np.mgrid[0:1:h * 1j, 0:1:w * 1j]; c = glow(c, .62, (4 * k, .20), (26 * k, .28), (110 * k, .40)); g = lum(c)[..., None]; c = g + (c - g) * 1.10; c = np.clip(c, 0, 1); c = c + .12 * c * (1 - c) * (2 * c - 1) * 2; c = c * (1 - 1.0 * (((x - .48) ** 2 + (y - .5) ** 2) ** 1.5))[..., None]; save(c + noise(h, w, .9, 2)[..., None] * .010, 'paper_done.png')


if __name__ == '__main__':
    for l in sys.argv[1:] or ['eye', 'paper']: globals()[l]()
