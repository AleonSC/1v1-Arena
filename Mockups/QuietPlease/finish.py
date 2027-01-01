"""What's done after Blender: python finish.py [look ...], from $QUIET_WORK's renders to <look>_done.png there."""
import sys, os
HERE = os.path.dirname(os.path.abspath(__file__)); os.environ['SHOTGUN_WORK'] = os.environ.get('QUIET_WORK', '/tmp/quiet'); sys.path.insert(0, os.path.join(HERE, '../Shotgun'))
from press import *
Y, X = np.mgrid[0:1:1080j, 0:1:1920j]; EDGE = ((X - .5) ** 2 + ((Y - .5) * .9) ** 2)[..., None]

def lamplight():
    c = load('lamplight.png'); hot = np.clip(c - .6, 0, 1); c = c + blur(hot, 8) * .35 + blur(hot, 50) * .5; g = lum(c)[..., None]; c = np.clip(c, 0, None) ** .94 * 1.06; cold = np.clip((c[..., 2:] - c[..., :1]) * 1.6, 0, 1); c = c * (1 - .42 * cold) + (lum(c)[..., None] * np.array([.80, .98, 1.20])) * .42 * cold + np.array([-.004, .004, .014]) * (1 - np.clip(g * 2, 0, 1)); c = c * (1 - EDGE * .95); save(c + noise(1080, 1920, .6)[..., None] * .012, 'lamplight_done.png')

def brush(c, r=5):
    """Every spot takes the colour of its calmest neighbourhood, as if it were painted."""
    best = np.full(c.shape[:2], 9.); out = c.copy(); m = nd.uniform_filter(c, (r, r, 0)); v = nd.uniform_filter((c ** 2).sum(-1), r) - (m ** 2).sum(-1)
    for dy in (-1, 1):
        for dx in (-1, 1): q = (dy * r // 2, dx * r // 2); a, b = np.roll(m, q, (0, 1)), np.roll(v, q, (0, 1)); k = b < best; best[k] = b[k]; out[k] = a[k]
    return out

def paperback():
    o = load('paperback.png'); c = brush(o, 4) * .55 + o * .45; hot = np.clip(c - .55, 0, 1); c = c + blur(hot, 12) * .35 + blur(hot, 70) * .5; sky = np.clip(1 - Y / .42, 0, 1)[..., None]; fog = np.clip(noise(1080, 1920, 90, 4) * .5 + noise(1080, 1920, 34, 9) * .22 + .2, 0, 1)[..., None]
    c = c + sky * fog * np.array([.26, .05, .36]) * (lum(c)[..., None] < .25); low = np.clip((Y - .66) / .34, 0, 1)[..., None]; c = c + low * np.clip(noise(1080, 1920, 60, 7) * .4 + .3, 0, 1)[..., None] * np.array([.10, .26, .04]); g = lum(c)[..., None]; c = g + (c - g) * 1.12; c = c * (1 - EDGE * .8) + .015
    c = c + noise(1080, 1920, .8, 2)[..., None] * .016  # the spatter of an airbrush; then a much-read cover
    d = np.minimum(np.minimum(X * 1920, 1919 - X * 1920), np.minimum(Y * 1080, 1079 - Y * 1080)); worn = np.clip((3.5 + noise(1080, 1920, 7, 3) * 2.2 - d) / 2, 0, 1); corner = np.minimum(np.hypot(X * 1920, 1080 - Y * 1080), np.hypot(1920 - X * 1920, Y * 1080)); worn = np.maximum(worn, np.clip((38 + noise(1080, 1920, 4, 5) * 7 - corner) / 4, 0, 1))[..., None]; c = np.clip(c, 0, 1) * (1 - worn) + rgb('#e9dfc8') * worn
    for a, b, k in ((.935, .05, .5), (.028, -.006, .6)): l = np.exp(-((X - a - b * (Y - .5) - .0012 * noise(1080, 1920, 30, 8)) * 1920 / 1.3) ** 2)[..., None] * np.clip(noise(1080, 1920, 9, 6) * .5 + .5, 0, 1)[..., None] * k; c = c * (1 - l) + rgb('#e9dfc8') * l
    save(c, 'paperback_done.png')

def words():
    c = load('words.png'); c = np.clip(c * 1.25, 0, None); hot = np.clip(c - .45, 0, 1); c = c + blur(hot, 6) * .30 + blur(hot, 40) * .45; save(c * (1 - EDGE * .5) + noise(1080, 1920, .7)[..., None] * .006 + np.array([.014, .012, .012]), 'words_done.png')

def popup():
    c = load('popup.png'); hot = np.clip(c - .7, 0, 1); c = c + blur(hot, 30) * .5; c = np.clip(c, 0, None) ** .92 * 1.10; c = c * np.array([1.02, 1, .97]) * (1 - EDGE * .7); save(c + noise(1080, 1920, .6)[..., None] * .008, 'popup_done.png')

if __name__ == '__main__': [globals()[l]() for l in (sys.argv[1:] or ['lamplight', 'popup', 'words', 'paperback'])]
