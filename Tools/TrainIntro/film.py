"""Prints Last Train's intro. See film.sh for all of it.

    film.py resources                                     what TrainIntro has to know about the game's models
    film.py print <folder> <width> <height> <part>/<of>   the frames TrainIntro wrote there, as <n>.png
    film.py finish <folder> <width> <height>              what takes more than one of them: the whip, and black at both ends. <n>.jpg

Art/Train/press.py draws; what's added here is how the eyes move, the smear of the passing train, the wipe behind it and the title.
"""
import os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy.ndimage import maximum_filter1d

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '..', '..')
sys.path.insert(0, os.path.join(ROOT, 'Art', 'Train'))
import press as bill

RAIL = -4.3                       # TrainLine.Rail
INK, RED, BLUE, PAPER = (31, 27, 58), (214, 50, 31), (31, 85, 170), (246, 230, 189)
smooth = lambda t: (lambda k: k * k * (3 - 2 * k))(min(1.0, max(0.0, t)))


# ---------------------------------------------------------------- eyes

SKULL, SIZE = 1.70 * 1.78 / 1.8, 1.12   # HEAD, and how much larger the head is, in Art/Train/gunman.py: head() has the rest of these numbers
def on(x, y, z): return np.array([x * SIZE, SKULL - 0.11 + (y + 0.11) * SIZE, -0.01 + (z + 0.01) * SIZE])
def line(*pts):
    """A line through three points, finely."""
    a, b, c = map(np.array, pts); t = np.linspace(0, 1, 40)[:, None]; q = 2 * b - (a + c) / 2; return a * (1 - t) ** 2 + 2 * q * t * (1 - t) + c * t ** 2


class Press(bill.Press):
    def __init__(self):
        super().__init__(); self.ctx.gc_mode = 'auto'  # or six hundred frames fill the memory
        self.rest = np.array([[float(x) for x in l.split()[2:]] for l in open(os.path.join(bill.WORK, 'GunmanRed.txt')) if l.startswith('bone')])

    def face(self, part, v, look):
        g = lambda k: look.get(k, [0.0])[0]
        away, down, tight, shut = g('_LookX'), g('_LookY'), g('_Squint'), g('_Blink')
        if not (away or down or tight or shut) or not part.endswith(('_Hair', '_Cloth')): return v
        v = v.copy(); low = 0.0036 * tight; low += (0.0125 - low) * shut
        for s in (-1, 1):
            near = (np.abs(v[:, 0] - on(s * 0.0335, 0, 0)[0]) < 0.050) & (v[:, 1] > SKULL - 0.012) & (v[:, 1] < SKULL + 0.075) & (v[:, 2] > 0.055)
            lash, brow = line(on(s * 0.014, 0.0095, 0.090), on(s * 0.033, 0.0140, 0.0935), on(s * 0.055, 0.0070, 0.078)), line(on(s * 0.0110, 0.0145, 0.1000), on(s * 0.034, 0.0365, 0.1025), on(s * 0.066, 0.0325, 0.076))
            lid = lambda x: np.interp(np.abs(x), np.abs(lash[:, 0]), lash[:, 1]) - low
            i = np.where(near)[0]
            if not len(i): continue
            p = v[i]; ball = np.linalg.norm((p - on(s * 0.0325, 0.0056, 0.0875)) / (np.array([0.0066, 0.0064, 0.0045]) * SIZE), axis=1) < 1.2
            if part.endswith('_Hair'):
                to = lambda l: np.linalg.norm(p[:, None] - l[None], axis=2).min(1)
                a, b = to(lash), to(brow); lashes = ~ball & (a / 0.0046 < b / 0.0098) & (a < 0.009); brows = ~ball & ~lashes & (b < 0.017)
                p[lashes, 1] -= low
                p[brows, 1] -= (0.0052 * tight + 0.002 * shut) * (1.25 - 0.5 * np.clip(np.abs(p[brows, 0]) / 0.07, 0, 1)); p[brows, 0] -= s * 0.0018 * tight
                p[ball, 0] += 0.0060 * away; p[ball, 1] += 0.004 * down; p[ball, 2] -= 0.0012 * abs(away)
                eyes = ball
            else: eyes = np.linalg.norm((p - on(s * 0.0335, 0.0055, 0.079)) / (np.array([0.0150, 0.0066, 0.0105]) * SIZE), axis=1) < 1.2
            under = on(0, 0.0055 - 0.0066, 0)[1] + 0.0030 * tight
            p[eyes, 1] = np.clip(p[eyes, 1], np.minimum(under, lid(p[eyes, 0])), lid(p[eyes, 0])); v[i] = p
        return v


# ---------------------------------------------------------------- what the camera sees where

class Shot:
    """The camera of one frame."""
    def __init__(self, lines):
        a = [float(x) for x in next(l for l in lines if l.startswith('shot')).split(' ')[1:23]]
        self.eye, self.r, self.u, self.f = (np.array(a[k:k + 3]) for k in (4, 7, 10, 13)); self.tall = np.tan(np.radians(a[16] / 2)); self.wide = self.tall * a[17]

    def places(self, keys):
        """Where in the world every point of a picture is."""
        h, w = keys.shape[:2]; deep = np.where(keys[..., 1] < 0.5, 900, np.exp2(keys[..., 2]))[..., None]
        x = ((np.arange(w) + 0.5) / w * 2 - 1)[None, :, None] * self.wide; y = (1 - (np.arange(h) + 0.5) / h * 2)[:, None, None] * self.tall
        return self.eye + deep * (self.f + self.r * x + self.u * y)

    def seen(self, p, w, h):
        d = p - self.eye; z = np.maximum(d @ self.f, 0.05); return (d @ self.r / z / self.wide + 1) * w / 2, (1 - d @ self.u / z / self.tall) * h / 2


def aboard(p, keys, up=0.02): return (np.abs(p[..., 0]) < 1.9) & (p[..., 1] > RAIL + up) & (keys[..., 1] > 0.5)


def smear(im, keys, now, before, rush, fps):
    """What moved while the shutter was open: the train, and with the camera everything."""
    a = np.asarray(im).astype('f4'); h, w = a.shape[:2]; k = keys[::keys.shape[0] // h, ::keys.shape[1] // w][:h, :w]; p = now.places(k).astype('f4'); was = p.copy(); was[..., 2] -= aboard(p, k) * rush / fps
    x, y = now.seen(p, w, h); x0, y0 = before.seen(was, w, h); dx, dy = (x - x0) * 0.55, (y - y0) * 0.55; far = np.hypot(dx, dy); top = 0.16 * w; dx *= np.minimum(1, top / np.maximum(far, 1e-3)); dy *= np.minimum(1, top / np.maximum(far, 1e-3))
    X, Y = np.meshgrid(np.arange(w), np.arange(h)); out = np.zeros_like(a); n = 17; edge = round(23 * h / 1080)
    on = aboard(p, k); beside = np.zeros(on.shape, bool)  # what's just in front of or behind the train gets some of it, too
    if on.any():
        far = np.where(on, np.abs(dx), 0); size = int(far.max()) | 1; near = maximum_filter1d(far, size, axis=1); beside = ~on & (near > 1); way = np.sign(np.median(dx[on])) or 1; mx, my = np.where(beside, near * way, dx), np.where(beside, 0, dy)
    else: mx, my = dx, dy
    for i in range(n):
        s = i / (n - 1) - 0.5; at = np.clip((Y + my * s).round().astype(int), edge, h - 1 - edge), np.clip((X + mx * s).round().astype(int), edge, w - 1 - edge); one = a[at]; out += np.where((beside & ~on[at])[..., None], a, one)
    out /= n; rim = np.minimum(np.minimum(X, w - 1 - X), np.minimum(Y, h - 1 - Y)) < edge; out[rim] = a[rim]
    return Image.fromarray(out.round().astype('u1'))


# ---------------------------------------------------------------- the title

def letters(W, H):
    """Every letter as a picture of its own, and where it belongs. Both words are as wide, as on any bill."""
    font = ImageFont.truetype(os.path.join(bill.FONTS, 'Sancreek-Regular.ttf'), 600); made = []; wide, tall = 0.66 * W, 0.262 * H
    wear = np.asarray(Image.open(os.path.join(bill.MADE, 'Wear.png')).convert('RGBA').getchannel('A' if Image.open(os.path.join(bill.MADE, 'Wear.png')).mode in ('RGBA', 'LA') else 'R')).astype('f4') / 255
    for word, ink, left in (('LAST', RED, True), ('TRAIN', RED, False)):
        boxes = [font.getbbox(c) for c in word]; gap = 26 if left else 14; total = sum(b[2] - b[0] for b in boxes) + gap * (len(word) - 1); k = wide / total; x = (W - wide) / 2
        for i, (c, b) in enumerate(zip(word, boxes)):
            w, h = round((b[2] - b[0]) * k), round(tall); s = 3; deep = max(2, round(0.013 * H)); pad = deep + 8
            m = Image.new('L', (b[2] - b[0], b[3] - b[1])); ImageDraw.Draw(m).text((-b[0], -b[1]), c, 255, font); m = m.resize((w * s, h * s), Image.LANCZOS)
            big = np.zeros(((h + 2 * pad) * s, (w + 2 * pad) * s), 'f4'); big[pad * s:pad * s + h * s, pad * s:pad * s + w * s] = np.asarray(m) / 255
            around = np.zeros_like(big); r = round(0.0042 * H * s)
            for a in np.linspace(0, 2 * np.pi, 20, endpoint=False): around = np.maximum(around, np.roll(big, (round(r * np.sin(a)), round(r * np.cos(a))), (0, 1)))
            pale = around; behind = pale.copy()
            for j in range(1, deep * s, 2): behind = np.maximum(behind, np.roll(pale, (j, -j), (0, 1)))
            small = lambda q: q.reshape(h + 2 * pad, s, w + 2 * pad, s).mean((1, 3))
            face, pale, behind = small(big), small(pale), small(behind); off = np.random.RandomState(ord(c) + i); ty, tx = off.randint(0, 200, 2); t = np.resize(wear, wear.shape); t = np.tile(t, (4, 6))[ty:ty + face.shape[0], tx:tx + face.shape[1]]
            face = face * np.clip(1.15 - 0.85 * t, 0.0, 1)
            rgb = np.zeros((*face.shape, 3), 'f4') + np.array(INK, 'f4'); rgb += (np.array(PAPER) - rgb) * pale[..., None]; rgb += (np.array(ink) - rgb) * face[..., None]
            made.append((np.dstack([rgb, behind * 255]), x - pad, left, (len(word) - 1 - i) if left else i, pad)); x += (b[2] - b[0] + gap) * k
    return made


def title(im, keys, shot, t, words, there, W, H):
    """LAST rolls in from the left and TRAIN from the right, a letter at a time, like carriages. They lie on the ground: the train goes over them."""
    a = np.asarray(im).astype('f4'); k = keys[::keys.shape[0] // H, ::keys.shape[1] // W][:H, :W]; over = aboard(shot.places(k), k, 1.0)[..., None]; out = a.copy(); edge = round(23 * H / 1080)
    middle = shot.seen(np.array([[0, 0, 0.0], [1.42, 0, 0], [-1.42, 0, 0]]), W, H)[1]; tuck = 0.014 * H
    for pic, x, left, n, pad in letters.kept:
        came = words + 0.30 + n * (there - words - 0.30) / (3 if left else 4); early = max(0.0, came - t); late = max(0.0, t - came)
        x += (-1 if left else 1) * (early * 1.55 * W - 0.010 * W * np.exp(-late * 9) * np.sin(late * 34)); h, w = pic.shape[:2]
        y = middle[2] + tuck - (h - pad) if left else middle[1] - tuck - pad
        x, y = round(x), round(y); l, r, u, d = max(edge, x), min(W - edge, x + w), max(edge, y), min(H - edge, y + h)
        if r <= l or d <= u: continue
        q = pic[u - y:d - y, l - x:r - x]; m = q[..., 3:] / 255 * (1 - over[u:d, l:r]); out[u:d, l:r] += (q[..., :3] - out[u:d, l:r]) * m
    return Image.fromarray(out.round().astype('u1'))


# ---------------------------------------------------------------- frame by frame

def listed(folder):
    lines = [l.split() for l in open(os.path.join(folder, 'frames.txt')).read().split('\n')[:-1]]; return [float(x) for x in lines[0][1:]], [q for q in lines[1:] if q[0] != 'over'], {q[1]: q for q in lines if q[0] == 'over'}


def show(folder, W, H, part):
    (whip, words, there, end), frames, over = listed(folder); i, n = map(int, part.split('/')); press = Press(); letters.kept = letters(W, H); fps = 30
    read = lambda name: open(os.path.join(folder, name + '.txt')).read().split('\n')[:-1]; before = lambda f, end: Shot(read(f'{f - 1:04d}{end}')) if os.path.exists(os.path.join(folder, f'{f - 1:04d}{end}.txt')) else None
    for q in frames[i::n]:
        f, t, shot, rush, endz = int(q[0]), float(q[1]), q[2], float(q[3]), float(q[4]); lines = read(f'{f:04d}'); im = press.picture(lines, W, H); now = Shot(lines)
        if shot == 'track' and t > 5.7:
            was = before(f, '')
            if was: im = smear(im, press.film, now, was, rush, fps)
        if q[0] in over:
            # The last carriage takes the desert with it, and there are the eyes
            z = float(over[q[0]][3]); lines = read(f'{f:04d}.over'); last = press.picture(lines, W, H); now = Shot(lines); keys = press.film; was = before(f, '.over') or before(f, '') or now; last = smear(last, keys, now, was, float(over[q[0]][2]), fps)
            x = now.seen(np.array([1.35, RAIL + 1.5, z]), W, H)[0]; col = np.arange(W)[None, :, None]; soft = 0.10 * W; m = np.clip((col - x) / soft + 0.5, 0, 1)
            a, b = np.asarray(last).astype('f4'), np.asarray(im).astype('f4'); im = Image.fromarray((b + (a - b) * m).round().astype('u1'))
        if t >= words - 0.01: im = title(im, press.film, now, t, words, there, W, H)
        im.save(os.path.join(folder, f'{f:04d}.png'), compress_level=1)


def finish(folder, W, H):
    (whip, words, there, end), frames, _ = listed(folder); edge = round(23 * H / 1080); load = lambda f: np.asarray(Image.open(os.path.join(folder, f'{f:04d}.png'))).astype('f4'); fps = 30; cut = next(int(q[0]) for q in frames if q[2] == 'blue')
    for q in frames:
        f, t = int(q[0]), float(q[1]); half = 4; to = os.path.join(folder, f'{f:04d}.jpg')
        if cut - half <= f < cut + half and os.path.exists(os.path.join(folder, f'{cut - 1:04d}.png')):
            # From one to the other as quick as a whip
            a, b = load(min(f, cut - 1)), load(max(f, cut)); inner = slice(edge, H - edge), slice(edge, W - edge); wide = np.concatenate([a[inner], b[inner]], 1); w = W - 2 * edge; at = lambda g: smooth((g - cut + half + 0.5) / (2 * half)) * w
            total = 0; n = 24
            for j in range(n): x = int(round(at(f + (j / (n - 1) - 0.5) * 1.1))); total = total + wide[:, x:x + w]
            a = a.copy(); a[inner] = total / n
        else: a = load(f)
        a = a * min(1, t / 0.5) * min(1, max(0, (end - 1 / fps - t) / 0.5)); Image.fromarray(a.round().astype('u1')).save(to, quality=95, subsampling=0)


def main():
    if sys.argv[1] == 'resources': return bill.resources()
    folder, W, H = sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
    if sys.argv[1] == 'finish': finish(folder, W, H)
    else: show(folder, W, H, sys.argv[5])


if __name__ == '__main__': main()
