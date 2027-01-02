"""Prints everything of paper on Last Train's screen into Assets/Resources/LastTrain: the cards, the posters of the two, and blank bills that the game
writes on itself (TrainHud.cs).    python3 bills.py [name ...]

The printer's shop is the one of the mockup (Mockups/LastTrain/press.py and looks.py). The pictures of the two and of their moves come from there
as well: first run   python3 scene.py red   there, and the same with blue, Shoot, Duck, Kick and Switch; some minutes each. SCENES=... says
where they are, if not in its folder work.
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); MOCK = os.path.join(HERE, '..', '..', 'Mockups', 'LastTrain'); MADE = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'LastTrain')
os.environ['OUT'] = os.environ.get('SCENES', os.path.join(MOCK, 'work')); os.environ['FONTS'] = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Fonts')
sys.path.insert(0, MOCK); sys.dont_write_bytecode = True
from looks import *

U, EDGE = 2.5, 14  # real pixels for one of a screen that's 1080 high, and how much room a bill has round it for its shadow: Bills.Edge in TrainBills.cs
BLANK = '#f2f2f2'  # the game gives it a colour
# (w + 28) and (h + 28) are multiples of 8, so the pictures can be compressed


class Bills(Showbill):
    head, block, plain = 'Sancreek-Regular', 'Ultra-Regular', 'Bevan-Regular'


L = Bills()


def save(name, rgb, a):
    a = np.clip(a, 0, 1); im = Image.fromarray((np.dstack([np.clip(rgb, 0, 1), a]) * 255 + .5).astype('uint8'), 'RGBA'); assert im.width % 4 == 0 and im.height % 4 == 0, (name, im.size)
    im.save(os.path.join(MADE, name + '.png'), optimize=True); print(name, im.size, os.path.getsize(os.path.join(MADE, name + '.png')) // 1000, 'kB')


def stuck(name, s, nail=False, lift=5, shadow=.5):
    """A bill with its shadow round it."""
    if nail: s.nail(s.w / s.u / 2, 9, 4)
    m = int(EDGE * U); W, H = s.w + 2 * m, s.h + 2 * m; a = np.zeros((H, W), np.float32); a[m:m + s.h, m:m + s.w] = s.a; rgb = np.zeros((H, W, 3), np.float32); rgb[m:m + s.h, m:m + s.w] = s.rgb
    dark = nd.shift(nd.gaussian_filter(a, lift * .7 * U), (lift * U, lift * .55 * U), order=0) * shadow; all_ = a + dark * (1 - a); save(name, rgb * (a / np.maximum(all_, 1e-4))[..., None], all_)


def mask(name, m, seed=1, wear=.32):
    """Something in one ink. The game gives it a colour."""
    save(name, np.ones(m.shape + (3,), np.float32), m * worn(m.shape[1], m.shape[0], U, seed, wear))


def hollow(m, wide=2.4): return np.clip(m - nd.grey_erosion(m, size=(max(3, int(wide * U)),) * 2), 0, 1)


def blank(w, h, frame, seed, margin=9, **more): return L.bill(w, h, U, [], seed, BLANK, frame, margin, **more)


def hole(name, r, seed):
    n = int(r * 6.4 * U) // 4 * 4; q = []
    for v in (1, 0): s = Sheet(n / U + .01, n / U + .01, U); s.rgb = np.full((s.h, s.w, 3), v, np.float32); s.hole(s.w / U / 2, s.h / U / 2, r, seed); q.append(s.rgb[:n, :n])
    a = 1 - (q[0] - q[1]).mean(-1); save(name, q[1] / np.maximum(a, 1e-3)[..., None], a)


def plate(who):
    s = L.bill(188, 244, U, [('t', 'WANTED', 36, L.head, None), ('g', 5), ('p', who, 109), ('r',)], 31 + (who == 'blue')); stuck('Plate' + who.title(), s, True)


def face(who):
    rgb, a, _ = L.small_(who, 192, U); w, h = rgb.shape[1] // 4 * 4, rgb.shape[0] // 4 * 4; save('Face' + who.title(), rgb[:h, :w], a[:h, :w])


def back():
    s = L.bill(148, 196, U, [('t', 'SECRET', 29, L.head, None), ('g', 5), ('r',), ('g', 107), ('r',), ('g', 5), ('t', 'NO PEEKING', 14, L.block, None)], 47, '#e2b36a', margin=7); wear = worn(s.w, s.h, U, 5, .32)
    y, x = np.mgrid[0:s.h, 0:s.w].astype(np.float32); dx, dy = x / U - 74, y / U - 102; ray = step(np.cos(np.arctan2(dy, dx) * 16), -.1, .1) * (np.abs(dx) < 59) * (np.abs(dy) < 46); s.ink(ray * wear, 0, 0, '#c9603c', .75)
    for size, c in ((78, L.ink), (64, '#f6e6bd'), (50, L.red)): m = star(size * U); s.ink(m, s.w / 2 - m.shape[1] / 2, 104 * U - m.shape[0] / 2, c)
    stuck('CardBack', s, True)


def cross():
    n = 260; y, x = np.mgrid[0:n, 0:n].astype(np.float32) / U - n / U / 2; wob = noise(n, n, 60, 3, 3); m = 0
    for a in (.72, -.85): u, v = x * np.cos(a) + y * np.sin(a), -x * np.sin(a) + y * np.cos(a); m = np.maximum(m, step(6.5 + 1.8 * wob - np.abs(v), 0, 1) * step(47 + 5 * wob - np.abs(u), 0, 1))
    save('Cross', np.broadcast_to(hexed(L.red), (n, n, 3)), m * worn(n, n, U, 8, .55))


def rope():
    w, h = 520, 12; y, x = np.mgrid[0:int(h * U) // 4 * 4, 0:int(w * U)].astype(np.float32) / U; mask('Rope', np.where((x + y * 1.2) % 9 < 6.2, 1, .25).astype(np.float32), 3)


def spark():
    n = 120; rgb = np.zeros((n, n, 3), np.float32); a = star(n, 9, .42); m = star(n * .54, 9, .5); k = (n - m.shape[0]) // 2; q = np.zeros((n, n), np.float32); q[k:k + m.shape[0], k:k + m.shape[1]] = m
    save('Spark', mix(mix(rgb, hexed(L.red), np.ones((n, n), np.float32)), hexed('#f3b53a'), q), a)


def wear():
    w, h = 640, 320; save('Wear', np.ones((h, w, 3), np.float32), 1 - worn(w, h, U, 77, .36))


EVERY = {
    **{'Card' + m: lambda m=m, k=k: stuck('Card' + m, L.card(m, U, 148, 196, 40 + k), True) for k, m in enumerate(MOVES)},
    **{'Card' + str(k): lambda k=k: stuck(f'Card{k}', L.bill(148, 196, U, [('g', 44), ('t', str(k), 84, L.head, L.red, 1.0, 0)], 43 + k, margin=7)) for k in (1, 2, 3)},
    'CardBack': back, 'PlateRed': lambda: plate('red'), 'PlateBlue': lambda: plate('blue'), 'FaceRed': lambda: face('red'), 'FaceBlue': lambda: face('blue'),
    'Tunnel': lambda: stuck('Tunnel', L.bill(156, 52, U, [('g', 6), ('t', 'TUNNEL', 24, L.block, '#f6e7c0')], 9, L.red, False, 9)),
    'Headline': lambda: stuck('Headline', blank(660, 148, True, 21)), 'Strip': lambda: stuck('Strip', blank(516, 52, False, 12)), 'Key': lambda: stuck('Key', blank(212, 60, False, 50), lift=4), 'Small': lambda: stuck('Small', blank(148, 84, True, 15, 6)),
    'Poster': lambda: stuck('Poster', blank(292, 388, True, 61, 11, folds=3), True, 7), 'Fuse': lambda: stuck('Fuse', blank(556, 28, False, 17), lift=4),
    'Heart': lambda: mask('Heart', heart(120)), 'HeartOut': lambda: mask('HeartOut', hollow(heart(120), 3)), 'Star': lambda: mask('Star', star(100)), 'StarOut': lambda: mask('StarOut', hollow(star(100), 3.6)),
    'Cartridge': lambda: mask('Cartridge', cartridge(60, 120)), 'CartridgeOut': lambda: mask('CartridgeOut', cartridge(60, 120, False)), 'Arch': lambda: mask('Arch', arch(120, 72)), 'Hole': lambda: hole('Hole', 9, 4),
    'Cross': cross, 'Rope': rope, 'Spark': spark, 'Wear': wear,
}

if __name__ == '__main__':
    for n in sys.argv[1:] or EVERY: EVERY[n]()
