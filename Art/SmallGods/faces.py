"""The two gods' faces, as pictures of 64 by 64: Skin.png gets them from here.

There's no photo behind them and nobody they look like. Each is a handful of balls melted into one another (sculpted in numbers, see
`head`), lit from above, painted with brows and lips, and shrunk until it looks like something out of 1998.

    python faces.py          work/faces.png, big, to look at
"""
import multiprocessing, os
import numpy as np
from PIL import Image, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('GODS_WORK', os.path.join(HERE, 'work'))
N = 144                       # what it is drawn at
WIDE, LOW, TOP = 0.86, -1.08, 1.02   # what of the head is in the picture: x from -WIDE to WIDE, y from LOW to TOP
CALM, SHUT, OH, UPSET = range(4)     # the looks each of them has


def length(v): return np.sqrt((v * v).sum(-1))
def melt(a, b, k): h = np.clip(0.5 + 0.5 * (b - a) / k, 0, 1); return b * (1 - h) + a * h - k * h * (1 - h)
def carve(a, b, k): return -melt(-a, b, k)
def ball(p, c, r): return length(p - np.array(c)) - r


def egg(p, c, r):
    r = np.array(r); q = p - np.array(c); k0 = length(q / r); k1 = length(q / (r * r)) + 1e-6
    return k0 * (k0 - 1) / k1


def rod(p, a, b, ra, rb=None):
    a, b = np.array(a), np.array(b); rb = ra if rb is None else rb
    t = np.clip(((p - a) @ (b - a)) / ((b - a) @ (b - a)), 0, 1)
    return length(p - a - t[..., None] * (b - a)) - (ra + (rb - ra) * t)


class Who:
    """jaw: how wide, nose, brow, lips, eyes: how big these are. tone: skin. Colours are red, green, blue from 0 to 1."""
    def __init__(s, **k): s.__dict__.update(dict(jaw=1.0, nose=1.0, brow=1.0, lips=1.0, eyes=1.0, cheeks=1.0, old=0.0, tone=(0.78, 0.60, 0.44), lip=(0.55, 0.26, 0.20), hair=(0.16, 0.10, 0.06),
                                                 iris=(0.20, 0.17, 0.10), stubble=0.0, tache=False, line=0.74, part=0.0, browed=1.0, wrinkles=0.0)); s.__dict__.update(k)


def head(p, w, look):
    """How far a spot is from the skin."""
    m = np.stack([np.abs(p[..., 0]), p[..., 1], p[..., 2]], -1)   # both halves at once
    d = egg(m, (0, 0.16, -0.22), (0.70, 0.86, 0.88))
    drop = 0.10 if look == OH else 0.0
    d = melt(d, egg(m, (0, -0.42 - drop * 0.5, -0.02), (0.50 * w.jaw, 0.54, 0.58)), 0.22)
    d = melt(d, ball(m, (0.0, -0.84 - drop, 0.42), 0.17), 0.24)
    d = melt(d, ball(m, (0.38, -0.12, 0.38), 0.21 * w.cheeks), 0.28)
    d = melt(d, rod(m, (0.05, 0.31, 0.56), (0.46, 0.33, 0.38), 0.085 * w.brow), 0.24)
    d = carve(d, ball(m, (0.275, 0.12, 0.88), 0.20), 0.20)
    d = carve(d, ball(m, (0.42, -0.42, 0.90), 0.20), 0.34)
    n = rod(p, (0, 0.24, 0.60), (0, -0.17, 0.80 + 0.05 * w.nose), 0.050, 0.080 * w.nose)
    n = melt(n, ball(m, (0.085 * w.nose, -0.20, 0.72), 0.062 * w.nose), 0.05)
    d = melt(d, n, 0.13)
    d = carve(d, ball(m, (0.05 * w.nose, -0.275, 0.80), 0.026), 0.03)
    # Lips
    open_ = {OH: 0.075, UPSET: 0.02}.get(look, 0.0)
    wide = {OH: 0.10, UPSET: 0.21}.get(look, 0.20)
    d = melt(d, rod(m, (0, -0.475 + open_, 0.645), (wide, -0.505 + (-0.03 if look == UPSET else 0), 0.555), 0.050 * w.lips, 0.022), 0.05)
    d = melt(d, rod(m, (0, -0.585 - open_, 0.625), (wide * 0.8, -0.555 - open_ * 0.6, 0.555), 0.060 * w.lips, 0.03), 0.05)
    if open_: d = carve(d, egg(m, (0, -0.53, 0.70), (wide * 0.8, open_ + 0.012, 0.16)), 0.025)
    else: d = carve(d, rod(m, (0, -0.530, 0.69), (wide, -0.527, 0.60), 0.006), 0.03)
    # The eyelids go over the eyeball and leave a gap
    e = np.array((0.275, 0.115, 0.50)); r = 0.142 * w.eyes
    lid = ball(m, e, r + 0.012)
    gap = {SHUT: 0.0, UPSET: 0.062, OH: 0.066}.get(look, 0.052) * w.eyes
    slit = np.maximum(np.abs(m[..., 1] - e[1] + 0.008) - gap * np.clip(1 - ((m[..., 0] - e[0]) / (0.135 * w.eyes)) ** 2, 0, 1), -0.2)
    if gap: lid = np.maximum(lid, -slit)
    d = np.minimum(d, lid) if not gap else melt(np.maximum(d, -np.maximum(slit, ball(m, e, r + 0.05))), lid, 0.03)
    # Neck and ears
    d = melt(d, rod(p, (0, -0.75, -0.12), (0, -1.6, -0.2), 0.36 * (0.9 + 0.1 * w.jaw)), 0.10)
    return np.minimum(d, 9), ball(m, e, r)


def noise(rng, size, n=N):
    im = Image.fromarray((rng.random((size, size)) * 255).astype(np.uint8)).resize((n, n), Image.BICUBIC)
    return np.asarray(im, np.float32) / 255 - 0.5


def face(w, look, seed=1):
    rng = np.random.default_rng(seed)
    x = np.linspace(-WIDE, WIDE, N); y = np.linspace(TOP, LOW, N)
    X, Y = np.meshgrid(x, y); p = np.stack([X, Y, np.full_like(X, 1.3)], -1)
    eye = np.zeros(X.shape, bool)
    for _ in range(70):
        a, b = head(p, w, look); d = np.minimum(a, b)
        p[..., 2] -= np.clip(d * 0.75, -0.02, 0.2)
    a, b = head(p, w, look); eye = b < a; hit = np.minimum(a, b) < 0.02
    f = lambda q: np.minimum(*head(q, w, look))
    e = 0.006; g = np.stack([f(p + np.eye(3)[i] * e) - f(p - np.eye(3)[i] * e) for i in range(3)], -1); g /= np.maximum(length(g)[..., None], 1e-6)
    # Light from above and a little from one side, and how shut in every spot is
    key = np.array((-0.35, 0.72, 0.60)); key /= np.linalg.norm(key)
    lit = np.clip(g @ key, 0, 1); fill = np.clip(g @ np.array((0.5, 0.1, 0.85)), 0, 1)
    shut = np.ones(X.shape)
    for s in (0.04, 0.09, 0.16): shut *= np.clip(0.35 + 0.65 * f(p + g * s) / s, 0, 1)
    shade = 0.14 + 0.38 * fill + 0.55 * lit; shade *= 0.45 + 0.55 * shut
    skin = np.array(w.tone) * (1 + 0.10 * noise(rng, 7)[..., None] + 0.06 * noise(rng, 26)[..., None])
    mx, my = np.abs(p[..., 0]), p[..., 1]
    def near(d, soft): return np.clip(1 - d / soft, 0, 1)[..., None]
    red = near(length(np.stack([mx - 0.40, my + 0.16], -1)) - 0.10, 0.22) * 0.22 + near(length(np.stack([mx * 0.8, my + 0.22], -1)) - 0.03, 0.12) * 0.25
    skin = skin * (1 - red) + np.array(w.lip) * 1.25 * red
    lips = near(np.abs(my + 0.53) + mx * 0.12 - 0.052 * w.lips - (0.05 if look == OH else 0), 0.045) * near(mx - (0.11 if look == OH else 0.18), 0.07)
    skin = skin * (1 - 0.8 * lips) + np.array(w.lip) * 0.8 * lips
    under = near(length(np.stack([(mx - 0.27) * 0.6, my - 0.0], -1)) - 0.03, 0.09) * (0.18 + 0.35 * w.old)
    skin = skin * (1 - under * np.array((0.55, 0.65, 0.55)))
    if w.stubble:
        beard = np.clip((-my - 0.22) * 3, 0, 1) * np.clip((mx + 0.55 - 0.0) * 4, 0, 1) * (0.75 + noise(rng, 64)); beard *= np.clip(1 - lips[..., 0], 0, 1)
        skin = skin * (1 - w.stubble * beard[..., None] * np.array((0.42, 0.36, 0.28)))
    col = skin * shade[..., None]
    if w.wrinkles:
        for yy, k in ((0.52, 1), (0.60, 0.8), (0.68, 0.5)): col *= 1 - w.wrinkles * k * 0.25 * near(np.abs(my - yy - 0.03 * np.cos(mx * 5)), 0.022) * near(mx - 0.32, 0.2)
        col *= 1 - w.wrinkles * 0.35 * near(np.abs((my + 0.36) + (mx - 0.26) * 1.6) * 0.6, 0.03) * near(np.abs(my + 0.36) - 0.12, 0.08)
    # Brows: closer together when upset
    lift = {OH: 0.05, UPSET: 0.02}.get(look, 0.0); tilt = {UPSET: 0.42, OH: -0.05}.get(look, 0.10)
    by = 0.345 + lift + (0.17 - mx) * tilt * (1 if look == UPSET else -1) * 0.5 - np.clip(mx - 0.36, 0, 1) * 0.7
    brow = near(np.abs(my - by) - 0.014 * w.browed, 0.040) * near(np.abs(mx - 0.27) - 0.15, 0.05) * (0.85 + 0.35 * noise(rng, 48)[..., None])
    col = col * (1 - np.clip(brow, 0, 1) * 0.85) + np.array(w.hair) * 0.35 * np.clip(brow, 0, 1) * 0.85
    if w.tache:
        t = near(np.abs(my + 0.385 + mx * mx * 0.8 + (0.0 if look != OH else -0.02)) - 0.045, 0.03) * near(mx - 0.22, 0.08) * (0.9 + 0.3 * noise(rng, 48)[..., None]); t = np.clip(t, 0, 1)
        col = col * (1 - t) + np.array(w.hair) * (0.25 + 0.5 * shade[..., None]) * t
    # Eyes
    ex = mx - 0.275 + np.sign(X) * 0.0; ey = my - 0.105; r = np.sqrt((ex + 0.0) ** 2 + ey ** 2)
    white = np.array((0.72, 0.68, 0.58)) * (0.35 + 0.65 * np.clip(shade, 0, 1.1))[..., None] * np.clip(1.15 - np.abs(ex)[..., None] * 3.0, 0.5, 1)
    ball_ = np.where((r < 0.058)[..., None], np.array(w.iris) * (0.6 + 6 * r[..., None]), white); ball_ = np.where((r < 0.026)[..., None], 0.03, ball_)
    glint = (np.abs(X - np.sign(X) * 0.275 + 0.022) < 0.012) & (np.abs(ey - 0.024) < 0.012); ball_ = np.where(glint[..., None], 0.95, ball_)
    ball_ *= np.clip(0.55 + (0.06 - ey)[..., None] * 9, 0.35, 1)                  # the upper lid's shadow
    col = np.where(eye[..., None], ball_, col)
    lash = near(np.abs(my - 0.107 - {SHUT: -0.03, UPSET: 0.054, OH: 0.058}.get(look, 0.044) * np.clip(1 - ((mx - 0.275) / 0.15) ** 2, 0, 1)), 0.018) * near(np.abs(mx - 0.275) - 0.13, 0.03)
    col *= 1 - 0.65 * lash
    # Where the hair begins
    hair = np.clip((my - (w.line - 0.34 * np.clip(mx - 0.30, 0, 1) - 1.1 * np.clip(mx - 0.52, 0, 1) + 0.05 * noise(rng, 24) + (0.10 * (X * w.part) if w.part else 0))) * 16, 0, 1)[..., None]
    strands = 0.55 + 0.55 * np.asarray(Image.fromarray(((noise(rng, 48) + 0.5) * 255).astype(np.uint8)).resize((N, 6)).resize((N, N)), np.float32)[..., None] / 255
    col = col * (1 - hair) + np.array(w.hair) * strands * (0.5 + 0.9 * shade[..., None]) * hair
    col[~hit] = np.array(w.tone) * 0.35
    return np.clip(col, 0, 1)


ONE = Who(jaw=0.92, nose=0.92, lips=1.15, eyes=1.08, brow=0.8, cheeks=1.05, tone=(0.86, 0.68, 0.48), lip=(0.60, 0.27, 0.22), hair=(0.20, 0.12, 0.07), line=0.72, iris=(0.24, 0.20, 0.10), browed=0.8)
TWO = Who(jaw=1.18, nose=1.18, lips=0.9, eyes=0.94, brow=1.35, cheeks=0.95, tone=(0.80, 0.60, 0.43), lip=(0.52, 0.28, 0.21), hair=(0.13, 0.10, 0.08), line=0.66, iris=(0.16, 0.22, 0.24), stubble=0.7, tache=True, old=0.6, wrinkles=0.8, browed=1.5, part=1.0)


def small(col, n=64):
    im = Image.fromarray((np.clip(col, 0, 1) ** (1 / 1.7) * 255).astype(np.uint8)).resize((n, n), Image.BOX)
    return im


def one(k): return small(face((ONE, TWO)[k // 4], k % 4, 5 + k // 4))


def sheet():
    """Both of them, all four looks: 4 across, 2 down."""
    out = Image.new('RGB', (256, 128))
    with multiprocessing.Pool(4) as pool:
        for k, im in enumerate(pool.map(one, range(8))): out.paste(im, (k % 4 * 64, k // 4 * 64))
    return out


if __name__ == '__main__':
    os.makedirs(WORK, exist_ok=True)
    s = sheet(); s.save(os.path.join(WORK, 'sheet.png')); s.resize((1536, 768), Image.NEAREST).save(os.path.join(WORK, 'faces.png'))
