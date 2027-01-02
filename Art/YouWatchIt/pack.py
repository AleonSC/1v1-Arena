"""python3 pack.py [0|1]: render.py's pictures with the look on them, into Assets/Resources/YouWatchIt, and where they belong into WatchBoxes.cs.

Whatever stands in the room is kept as what it does to the picture of the room: room * a + rgb. So it goes with whatever your rival is doing
behind it, and its shadow goes along. Those are two pictures in one: rgb on top, GAP rows, and a below."""
import sys, os, json, glob, re
from concurrent.futures import ThreadPoolExecutor
import numpy as np, OpenEXR
from scipy import ndimage as nd
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '..', '..'); WORK = os.environ.get('WATCH_WORK', '/tmp/watch'); OUT = os.path.join(ROOT, 'Assets/Resources/YouWatchIt'); CODE = os.path.join(ROOT, 'Assets/Scripts/Scenarios/YouWatchIt/WatchBoxes.cs')
GAP, MORE, EDGE = 16, 320, 44  # rows between the two halves; how far round a piece of the room the glow is worked out; how wide its edges fade
RIVALS = ['pick0', 'pick1', 'pick2', 'lift', 'watch', 'gone', 'out']

def load(seat, n):
    """The picture, and where it is the dummy."""
    o = {}
    for p in OpenEXR.File(os.path.join(WORK, str(seat), n + '.exr')).parts:
        for k, c in p.channels.items(): o[k] = c.pixels
    return o['ViewLayer.Combined'][..., :3].astype(np.float32), nd.gaussian_filter(np.clip(o['ViewLayer.Object Index.X'], 0, 1).astype(np.float32), .7)

def blur(a, s):
    """Wide ones on a small copy."""
    f = max(1, int(s / 5)); h, w = a.shape[0] // f * f, a.shape[1] // f * f; b = a[:h, :w].reshape(h // f, f, w // f, f, 3).mean((1, 3)) if f > 1 else a; b = nd.gaussian_filter(b, (s / f, s / f, 0))
    return np.stack([np.asarray(Image.fromarray(b[..., i]).resize((a.shape[1], a.shape[0]), Image.BICUBIC)) for i in range(3)], -1) if f > 1 else b

def look(c, k=1.0, size=1.6):
    """A little glow, soft lights, and blue in the dark."""
    hot = np.clip(c - .4, 0, 1.5); c = c + sum(blur(hot, r * size) * a * k for r, a in ((4, .25), (24, .35), (90, .5))); c = np.clip(c / (1 + c * .25), 0, None) ** (1 / 2.2); g = (c @ np.array([.3, .59, .11], np.float32))[..., None]; return np.clip(c + np.array([-.004, .006, .020], np.float32) * (1 - np.clip(g * 3, 0, 1)), 0, 1)

def save(seat, n, c, q=90):
    os.makedirs(os.path.join(OUT, str(seat)), exist_ok=True); d = np.random.RandomState(1).random(c.shape[:2])[..., None]; Image.fromarray((c * 255 + d).clip(0, 255).astype(np.uint8)).save(os.path.join(OUT, str(seat), n + '.jpg'), quality=q, subsampling=0, optimize=True)

def fade(shape, box, W, H):
    """1 in the middle and 0 at the edges, except where that's the edge of the whole picture."""
    m = np.ones(shape, np.float32); r = np.arange(EDGE) / EDGE; r = r * r * (3 - 2 * r)
    if box[0] > 0: m[:, :EDGE] *= r
    if box[2] < W: m[:, -EDGE:] *= r[::-1]
    if box[1] > 0: m[:EDGE] *= r[:, None]
    if box[3] < H: m[-EDGE:] *= r[::-1][:, None]
    return m[..., None]

def halves(new, old, mask, m):
    """What makes old into new: rgb over a."""
    a = np.clip(((new + .004) / (old + .004)).min(-1), 0, 1) * (1 - mask); a = 1 - (1 - a[..., None]) * m; rgb = np.clip(new * m + old * (1 - m) - old * a, 0, 1); return np.concatenate([rgb, np.repeat(rgb[-1:], GAP // 2, 0), np.repeat(a[:1], GAP // 2, 0).repeat(3, 2), a.repeat(3, 2)])

def pack(seat):
    room, _ = load(seat, 'room'); H, W = room.shape[:2]; plain = look(room); save(seat, 'room', plain, 91); boxes = {}
    def one(n):
        q = n.split('-')[0]
        if q == 'room': return
        if q == 'grab': save(seat, n, look(load(seat, n)[0], .3, .9), 88); return
        if q == 'down' and n[5] != 'n': save(seat, n, look(load(seat, n)[0], .3, 1), 90); return
        if q == 'down': # somebody over you: half the size
            (p, k), (b, _) = load(seat, n), load(seat, 'down-w0'); s = lambda a: np.stack([np.asarray(Image.fromarray(a[..., i]).resize((960, 540), Image.BOX)) for i in range(a.shape[2])], -1)
            save(seat, n, halves(s(look(p, .3, 1)), s(look(b, .3, 1)), s(np.clip(k, 0, 1)[..., None])[..., 0], 1.), 90); return
        box = json.load(open(os.path.join(WORK, str(seat), n + '.json'))); x0, y0, x1, y1 = box; p, k = load(seat, n); assert p.shape[:2] == (y1 - y0, x1 - x0), (n, p.shape, box); m = fade(p.shape[:2], box, W, H)
        X0, Y0, X1, Y1 = max(0, x0 - MORE), max(0, y0 - MORE), min(W, x1 + MORE), min(H, y1 + MORE); c = room[Y0:Y1, X0:X1].copy(); at = (slice(y0 - Y0, y1 - Y0), slice(x0 - X0, x1 - X0)); old = plain[y0:y1, x0:x1]; c[at] = c[at] * (1 - m) + p * m; new = look(c)[at]
        boxes[n] = [x0, y0, x1 - x0, y1 - y0]
        if q in RIVALS: save(seat, n, new * m + old * (1 - m), 91); return
        # only as much of it as makes a difference
        d = (np.abs(new - old).max(-1) * m[..., 0] > .012); ys, xs = np.nonzero(nd.binary_opening(d, iterations=2)); e = EDGE + 4; a = [max(0, xs.min() - e) // 4 * 4, max(0, ys.min() - e) // 4 * 4]; z = [a[0] + -(-(min(x1 - x0, xs.max() + e) - a[0]) // 4) * 4, a[1] + -(-(min(y1 - y0, ys.max() + e) - a[1]) // 4) * 4]; z = [min(z[0], x1 - x0), min(z[1], y1 - y0)]; a, z = [int(v) for v in a], [int(v) for v in z]
        cut = (slice(a[1], z[1]), slice(a[0], z[0])); box = [x0 + a[0], y0 + a[1], x0 + z[0], y0 + z[1]]; boxes[n] = [box[0], box[1], box[2] - box[0], box[3] - box[1]]; save(seat, n, halves(new[cut], old[cut], np.clip(k[cut], 0, 1), fade(new[cut].shape[:2], box, W, H)), 90)
    have = sorted(os.path.basename(f)[:-4] for f in glob.glob(os.path.join(WORK, str(seat), '*.exr'))); x, y, z, w = json.load(open(os.path.join(WORK, str(seat), 'watch.json'))); boxes['pick0'] = [x, y, z - x, w - y]; save(seat, 'pick0', plain[y:w, x:z], 91)
    with ThreadPoolExecutor(3) as ex: list(ex.map(one, have))
    json.dump(boxes, open(os.path.join(WORK, f'boxes{seat}.json'), 'w')); print(seat, len(have), 'pictures', (W, H)); return W, H

def code(W, H):
    """Where everything is, for WatchView.cs."""
    s = open(os.path.join(HERE, 'render.py')).read(); g = {'np': np}; exec(re.search(r'^PATH = .*$', s, re.M).group(), g); p = np.array(g['PATH']); s = np.r_[0, np.cumsum(np.hypot(*np.diff(p, axis=0).T))]; n = [f'{float(v):.3f}'.rstrip('0').rstrip('.') + 'f' for i in range(21) for v in (np.interp(i / 20 * s[-1], s, p[:, 0]), np.interp(i / 20 * s[-1], s, p[:, 1]))]
    rows = lambda b: ''.join(f'                {{ "{k}", new RectInt({v[0]}, {v[1]}, {v[2]}, {v[3]}) }},\n' for k, v in sorted(b.items()))
    open(CODE, 'w').write('''using System.Collections.Generic;
using UnityEngine;

namespace Watch
{
    /// <summary>Where the pieces of the picture of the room belong, and where it stands. Written by Art/YouWatchIt/pack.py.</summary>
    public static class WatchBoxes
    {
        /// <summary>The whole room: so many dots, this many degrees to either side, and from so far down to so far up.</summary>
        public const int Wide = %d, High = %d, Gap = %d;
        public const float Side = 60f, Low = -47f, Top = 28f;

        /// <summary>Metres to the right of you and ahead of you, for each step it can be away from you: 0 to 20.</summary>
        public static readonly Vector2[] Way =
        {
%s        };

        /// <summary>From the top left corner. First as player 1 sees it, then as player 2 does.</summary>
        public static readonly Dictionary<string, RectInt>[] All =
        {
            new Dictionary<string, RectInt>
            {
%s            },
            new Dictionary<string, RectInt>
            {
%s            },
        };
    }
}
''' % (W, H, GAP, ''.join('            ' + ' '.join(f'new Vector2({n[i * 2]}, {n[i * 2 + 1]}),' for i in range(j, min(21, j + 5))) + '\n' for j in range(0, 21, 5)), *[rows(json.load(open(os.path.join(WORK, f'boxes{k}.json')))) for k in (0, 1)]))

if __name__ == '__main__':
    for s in [int(a) for a in sys.argv[1:]] or [0, 1]: size = pack(s)
    if all(os.path.exists(os.path.join(WORK, f'boxes{k}.json')) for k in (0, 1)): code(*size)
