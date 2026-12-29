"""What's printed on things for the bedroom, and the photos of them in the catalogue.

    python3 wares.py                    -> Ware.png: a poster, a race banner, the paint on two slot cars, and the front of two virtual pets
    python3 furniture.py sheet [NAME]   -> Furniture.png: a photo of everything, or only of these
    python3 wares.py arcade             -> ArcadeAd.png: the two pages that the arcade cabinet has to itself
"""
import math, random, sys
from textures import *

W = 2048
R = random.Random(5)


def flames(d, x0, x1, y, long, cols, seed, n=9, down=True):
    """Tongues of fire that come from y, one set over the other."""
    r = random.Random(seed); s = 1 if down else -1
    for k, col in enumerate(cols):
        grow = 1 - 0.27 * k; pts = [(x0, y)]; w = (x1 - x0) / n
        for i in range(n):
            a = x0 + i * w; tip = (0.55 + 0.45 * abs(math.sin(i * 1.9 + seed))) * long * grow; lean = w * r.uniform(-0.5, 0.5)
            for t in range(1, 13):
                u = t / 13; h = math.sin(math.pi * u) ** 1.6 * tip if u < 0.5 else tip * (1 - (2 * u - 1) ** 0.8) ** 1.0
                pts.append((a + u * w + lean * (h / long), y + s * (h + long * 0.10 * grow)))
        d.polygon(pts + [(x1, y)], fill=col)


def text(im, words, box, col, edge=None, thick=0, font=BIG, turn=0):
    x, y, w, h = box; size = int(h)
    while size > 8 and font(size).getbbox(words)[2] > w: size -= 2
    f = font(size); b = f.getbbox(words); t = Image.new('RGBA', (b[2] - b[0] + 4 * thick + 8, b[3] - b[1] + 4 * thick + 8)); ImageDraw.Draw(t).text((2 * thick + 4 - b[0], 2 * thick + 4 - b[1]), words, font=f, fill=col, stroke_width=thick, stroke_fill=edge)
    if turn: t = t.rotate(turn, expand=True, resample=Image.BICUBIC)
    im.paste(t, (int(x + (w - t.width) / 2), int(y + (h - t.height) / 2)), t)


def hamster(w, h):
    """Attack of the 50 Foot Hamster."""
    im = Image.new('RGB', (w, h)); p = np.linspace(0, 1, h)[:, None, None]; sky = np.array(hexed('#2a1147')) * (1 - p) + np.array(hexed('#ff7a2e')) * p; im = Image.fromarray(np.broadcast_to(np.clip(sky * np.array([1, 1, 1]), 0, 255), (h, w, 3)).astype(np.uint8)); d = ImageDraw.Draw(im)
    cx, sun = w / 2, h * 0.47
    for i in range(18): a = math.tau * i / 18; d.polygon([(cx, sun), (cx + 1400 * math.cos(a), sun + 1400 * math.sin(a)), (cx + 1400 * math.cos(a + 0.17), sun + 1400 * math.sin(a + 0.17))], fill=(255, 176, 66))
    im = Image.blend(im, Image.fromarray(np.broadcast_to(sky, (h, w, 3)).astype(np.uint8)), 0.45); d = ImageDraw.Draw(im)
    fur, light, dark, pink = '#d98e3f', '#fbe9c9', '#8a4e1c', '#f39aa0'
    def ell(x, y, a, b, c, o=None, k=0): d.ellipse((x - a, y - b, x + a, y + b), fill=c, outline=o, width=k)
    y = h * 0.42
    for s in (-1, 1): ell(cx + s * 200, y - 205, 78, 82, dark); ell(cx + s * 200, y - 200, 62, 66, fur); ell(cx + s * 200, y - 194, 38, 42, pink)
    ell(cx, y + 330, 356, 400, dark); ell(cx, y + 334, 340, 390, fur); ell(cx, y + 390, 230, 330, light)
    ell(cx, y, 300, 240, dark); ell(cx, y + 2, 286, 228, fur); ell(cx - 130, y + 78, 158, 124, light); ell(cx + 130, y + 78, 158, 124, light); d.polygon([(cx - 34, y - 226), (cx + 34, y - 226), (cx + 70, y + 40), (cx - 70, y + 40)], fill=light)
    for s in (-1, 1):
        ell(cx + s * 128, y - 46, 58, 62, '#1a0c0c'); ell(cx + s * 128, y - 46, 48, 52, '#c21f1f'); ell(cx + s * 124, y - 40, 24, 30, '#1a0505'); ell(cx + s * 128 + 18, y - 70, 13, 14, '#ffffff'); d.line([(cx + s * 60, y - 92), (cx + s * 196, y - 142)], fill='#4a230c', width=26)
        for k in (-1, 0, 1): d.line([(cx + s * 150, y + 66 + k * 16), (cx + s * 330, y + 52 + k * 46)], fill='#fff6e4', width=5)
    ell(cx, y + 32, 34, 24, '#b5414c'); d.chord((cx - 104, y + 30, cx + 104, y + 208), 0, 180, fill='#4d0c12'); d.rectangle((cx - 40, y + 118, cx - 3, y + 178), fill='#fffbe8'); d.rectangle((cx + 3, y + 118, cx + 40, y + 178), fill='#fffbe8'); ell(cx, y + 194, 54, 18, '#e0525e')
    # One paw has a bus in it, the other one swats at a plane.
    for s, py in ((-1, y + 300), (1, y + 210)):
        d.line([(cx + s * 280, y + 330), (cx + s * 392, py)], fill=dark, width=128); d.line([(cx + s * 280, y + 330), (cx + s * 392, py)], fill=fur, width=102)
    bus = Image.new('RGBA', (330, 130)); b = ImageDraw.Draw(bus); b.rounded_rectangle((4, 8, 326, 104), 18, fill='#f4c430', outline='#3a2a08', width=6)
    for i in range(6): b.rounded_rectangle((22 + i * 49, 24, 60 + i * 49, 58), 5, fill='#20384f')
    b.rectangle((6, 70, 324, 78), fill='#1a1a1a')
    for x in (74, 256): b.ellipse((x - 25, 78, x + 25, 128), fill='#161616'); b.ellipse((x - 11, 92, x + 11, 114), fill='#b9b9b9')
    bus = bus.rotate(24, expand=True, resample=Image.BICUBIC); im.paste(bus, (int(cx - 482), int(y + 178)), bus)
    for s, py in ((-1, y + 300), (1, y + 210)):
        for k in range(4): fx, fy = cx + s * 392 + (k - 1.5) * 34, py - 20 + abs(k - 1.5) * 12; ell(fx, fy, 23, 34, dark); ell(fx, fy, 17, 28, pink)
    px, py = cx + 250, y - 300; d.polygon([(px - 100, py + 4), (px + 84, py - 24), (px + 108, py + 2), (px - 84, py + 28)], fill='#9fb4c4'); d.polygon([(px - 24, py), (px + 34, py - 8), (px - 10, py + 100), (px - 48, py + 100)], fill='#7c93a5'); d.polygon([(px - 24, py), (px + 34, py - 8), (px + 34, py - 88), (px + 4, py - 88)], fill='#b9cbd8'); d.polygon([(px - 100, py + 4), (px - 70, py), (px - 96, py - 54), (px - 118, py - 52)], fill='#c0392f')
    # The town, and everybody who runs for it.
    r = random.Random(8); x = -10
    while x < w:
        bw = r.randint(58, 124); bh = r.randint(150, 330) * (1.25 if abs(x + bw / 2 - cx) > 230 else 0.72); top = h * 0.865 - bh; d.rectangle((x, top, x + bw, h), fill=r.choice(('#241536', '#2f1b45', '#1b1029')))
        for wy in range(int(top) + 14, int(h * 0.86), 30):
            for wx in range(int(x) + 11, int(x + bw) - 18, 24):
                if r.random() < 0.6: d.rectangle((wx, wy, wx + 11, wy + 16), fill=r.choice(('#ffd35c', '#ffb43a', '#ffe9a3')))
        x += bw + r.randint(-6, 8)
    flames(d, 0, w, h * 0.89, 170, ('#d4291c', '#ff8a1e', '#ffe05a'), 3, n=12, down=False)
    d.rectangle((0, h * 0.875, w, h), fill='#120a1c')
    for i in range(24):
        qx, qy, c = 30 + i * w / 24 + r.uniform(-9, 9), h * 0.888 + r.uniform(0, 9), r.choice(('#ffffff', '#9be3ff', '#ffd35c', '#ff9ec4')); d.ellipse((qx - 6, qy, qx + 6, qy + 12), fill=c); d.line([(qx, qy + 12), (qx + 3, qy + 30)], fill=c, width=8); [d.line([(qx, qy + 15), (qx + s * 14, qy + 3)], fill=c, width=4) or d.line([(qx + 3, qy + 30), (qx + s * 11, qy + 44)], fill=c, width=4) for s in (-1, 1)]
    text(im, 'ATTACK OF THE', (60, 26, w - 120, 74), '#ffffff', '#1b0a2c', 5); text(im, '50 FOOT', (40, 98, w - 80, 150), '#ffe14d', '#a5161a', 9); text(im, 'HAMSTER', (22, h - 148, w - 44, 120), '#ffe14d', '#a5161a', 9); text(im, 'IN BLOOD-CURDLING COLOR!   IT WANTS YOUR SUNFLOWER SEEDS!', (60, h - 30, w - 120, 24), '#ff9a3c', font=PLAIN)
    a = np.asarray(im, np.float32); half = (np.sin(np.arange(w) * 0.9)[None, :] * np.sin(np.arange(h) * 0.9)[:, None]) * 5; a = a + half[..., None] + noise(w, h, 4, 3, False)[..., None] * 9 - 4; im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)); d = ImageDraw.Draw(im); d.rectangle((0, 0, w - 1, h - 1), outline='#f4ead2', width=15); return im


def start(w, h):
    im = Image.new('RGB', (w, h), '#1f8a3f'); d = ImageDraw.Draw(im); q = h / 4
    for i in range(10):
        for j in range(4): d.rectangle((i * q, j * q, (i + 1) * q, (j + 1) * q), fill='#f4f4f0' if (i + j) % 2 else '#111113'); d.rectangle((w - (i + 1) * q, j * q, w - i * q, (j + 1) * q), fill='#f4f4f0' if (i + j) % 2 else '#111113')
    d.rectangle((4 * q, 0, w - 4 * q, h), fill='#d2261e'); d.rectangle((4 * q, 0, w - 4 * q, 14), fill='#f4f4f0'); d.rectangle((4 * q, h - 14, w - 4 * q, h), fill='#f4f4f0'); text(im, 'START', (4 * q + 20, 26, w - 8 * q - 40, h - 52), '#ffffff', '#5e0d0a', 7); return im


def check(w, h, n=4):
    im = Image.new('RGB', (w, h), '#f0f0ec'); d = ImageDraw.Draw(im)
    for i in range(n):
        for j in range(n):
            if (i + j) % 2: d.rectangle((i * w / n, j * h / n, (i + 1) * w / n, (j + 1) * h / n), fill='#141416')
    return im


def board(w, h, k):
    base, ink, words = (('#f4c430', '#1a1a1a', ('OIL', 'SLICK')), ('#2c6aa6', '#ffffff', ('TURBO', 'POP')), ('#c0392f', '#ffffff', ('GRIP', 'TIRES')))[k]; im = Image.new('RGB', (w, h), base); d = ImageDraw.Draw(im)
    d.rectangle((0, 0, w - 1, h - 1), outline='#f2eee4', width=9); [text(im, t, (18, 26 + i * 74, w - 36, 66), ink) for i, t in enumerate(words)]; d.ellipse((w / 2 - 30, h - 84, w / 2 + 30, h - 24), fill=ink); d.ellipse((w / 2 - 13, h - 67, w / 2 + 13, h - 41), fill=base); return im


def car(w, h, k):
    """The skin of a stock car, from its left sill (x = 0) over the roof to the right one, its nose at the top. toys.py has the same places."""
    base, fire, num, plate = (('#17181c', ('#c8241c', '#ff7a1a', '#ffd23e'), '7', '#f4f4f0'), ('#c8241c', ('#ff9a1e', '#ffd23e', '#fff3b0'), '24', '#ffffff'))[k]; im = Image.new('RGB', (w, h), base); d = ImageDraw.Draw(im); Y = lambda v: v * h; X = lambda u: u * w
    flames(d, X(0.0), X(0.25), Y(0.02), Y(0.52), fire, 4 + k, n=3); flames(d, X(0.75), X(1.0), Y(0.02), Y(0.52), fire, 4 + k, n=3); flames(d, X(0.25), X(0.75), Y(0.0), Y(0.34), fire, 9 + k, n=6)
    d.rectangle((X(0), Y(0), X(1), Y(0.035)), fill=shade_(base, 0.75))
    glass = '#0c1016'; shine = '#3b4a5c'
    d.polygon([(X(0.32), Y(0.325)), (X(0.68), Y(0.325)), (X(0.635), Y(0.435)), (X(0.365), Y(0.435))], fill=glass); d.polygon([(X(0.355), Y(0.700)), (X(0.645), Y(0.700)), (X(0.69), Y(0.800)), (X(0.31), Y(0.800))], fill=glass)
    d.polygon([(X(0.40), Y(0.335)), (X(0.46), Y(0.335)), (X(0.43), Y(0.425)), (X(0.39), Y(0.425))], fill=shine)
    for a, s in ((0.25, 1), (0.75, -1)):
        d.polygon([(X(a + s * 0.022), Y(0.40)), (X(a + s * 0.098), Y(0.455)), (X(a + s * 0.098), Y(0.565)), (X(a + s * 0.022), Y(0.575))], fill=glass); d.polygon([(X(a + s * 0.022), Y(0.595)), (X(a + s * 0.098), Y(0.585)), (X(a + s * 0.098), Y(0.685)), (X(a + s * 0.022), Y(0.725))], fill=glass)
        d.line([(X(a - s * 0.012), Y(0.40)), (X(a - s * 0.012), Y(0.74))], fill='#d9dde0', width=4); [d.line([(X(a - s * 0.012), Y(v)), (X(a - s * 0.21), Y(v))], fill=shade_(base, 0.5), width=4) for v in (0.42, 0.64)]
    def roundel(x, y, r, turn): t = Image.new('RGBA', (2 * r, 2 * r)); q = ImageDraw.Draw(t); q.ellipse((0, 0, 2 * r - 1, 2 * r - 1), fill=plate, outline='#111111', width=5); text(t, num, (r * 0.25, r * 0.42, r * 1.5, r * 1.16), '#111111'); t = t.rotate(turn, resample=Image.BICUBIC); im.paste(t, (int(x - r), int(y - r)), t)
    roundel(X(0.5), Y(0.565), 62, 180); roundel(X(0.135), Y(0.53), 52, 90); roundel(X(0.865), Y(0.53), 52, -90)
    for v in (0.215, 0.795):
        for u in (0.055, 0.945): d.ellipse((X(u) - 60, Y(v) - 66, X(u) + 60, Y(v) + 66), fill='#060607')  # the wheels stand in there
    for u in (0.30, 0.63): d.rounded_rectangle((X(u), Y(0.010), X(u + 0.07), Y(0.045)), 8, fill='#fff4c8', outline='#808080', width=3)
    d.rectangle((X(0.40), Y(0.012), X(0.60), Y(0.040)), fill='#0a0a0b'); [d.line([(X(0.40), Y(v)), (X(0.60), Y(v))], fill='#9aa0a5', width=2) for v in (0.019, 0.026, 0.033)]
    for u in (0.28, 0.62): d.rectangle((X(u), Y(0.955), X(u + 0.10), Y(0.985)), fill='#e01a12'); d.rectangle((X(u + 0.035), Y(0.955), X(u + 0.05), Y(0.985)), fill='#ffb400')
    text(im, 'TURBO POP', (X(0.34), Y(0.875), X(0.32), 40), '#ffffff', turn=180); r = random.Random(k)
    for _ in range(7): x, y = X(r.choice((0.17, 0.83))), Y(r.uniform(0.30, 0.38) if _ % 2 else r.uniform(0.66, 0.72)); d.rounded_rectangle((x - 17, y - 11, x + 17, y + 11), 4, fill=r.choice(('#f4c430', '#2c6aa6', '#ffffff', '#3b8f4f')))
    return im


def shade_(c, k): return tuple(int(min(255, v * k)) for v in (hexed(c) if isinstance(c, str) else c))


def pet(w, h, k):
    """The front of the plastic egg, as it's seen, with a hole for the screen that the game draws."""
    a, b, ink = (('#2fb5ac', '#ffd447', '#0f4f4b'), ('#6a3fa0', '#ff7ab8', '#2a1147'))[k]; im = Image.new('RGB', (w, h), a); d = ImageDraw.Draw(im); r = random.Random(3 + k)
    for _ in range(46):
        x, y, s = r.uniform(0, w), r.uniform(0, h), r.uniform(9, 26)
        if k: d.polygon([(x + s * (1 if i % 2 == 0 else 0.4) * math.sin(math.pi * i / 5), y - s * (1 if i % 2 == 0 else 0.4) * math.cos(math.pi * i / 5)) for i in range(10)], fill=r.choice(('#ffe46b', '#ffffff', '#ff9ed0', '#8fd6ff')))
        else: d.ellipse((x - s, y - s, x + s, y + s), fill=r.choice(('#ffffff', '#ffd447', '#ff8f6b', '#7ee0d8')))
    cx, cy = w / 2, h * 0.47; pts = []
    for i in range(48): t = math.tau * i / 48; q = 1 + 0.055 * (i % 4 < 2); pts.append((cx + w * 0.375 * q * math.copysign(abs(math.cos(t)) ** 0.7, math.cos(t)), cy + h * 0.255 * q * math.copysign(abs(math.sin(t)) ** 0.7, math.sin(t))))
    d.polygon(pts, fill=b, outline=ink, width=6); d.rounded_rectangle((cx - w * 0.30, cy - h * 0.165, cx + w * 0.30, cy + h * 0.165), 16, fill='#c9d3b0', outline=ink, width=8)
    text(im, ('POCKET PET', 'SPACE EGG')[k], (w * 0.27, h * 0.112, w * 0.46, h * 0.062), '#ffffff', ink, 6); return im


def labels():
    im = Image.new('RGB', (W, W), '#808080')
    for name, f in dict(Hamster=hamster, Start=start, Check=check, Grid=lambda w, h: check(w, h, 2), Board0=lambda w, h: board(w, h, 0), Board1=lambda w, h: board(w, h, 1), Board2=lambda w, h: board(w, h, 2), CarA=lambda w, h: car(w, h, 0), CarB=lambda w, h: car(w, h, 1), PetA=lambda w, h: pet(w, h, 0), PetB=lambda w, h: pet(w, h, 1)).items():
        x, y, w, h = PLACES[name]; im.paste(f(w, h), (x, y))
    im.resize((W // 2, W // 2), Image.LANCZOS).save(os.path.join(OUT, 'Ware.png'), optimize=True); print('Ware.png', os.path.getsize(os.path.join(OUT, 'Ware.png')) >> 10, 'KB')


# base.py has the same, but that one needs Blender.
PLACES = {'Hamster': (0, 0, 968, 1374), 'Start': (968, 0, 1080, 216), 'Check': (968, 216, 256, 256), 'Grid': (1224, 216, 256, 256), **{'Board%d' % i: (1480 + 189 * i, 216, 189, 256) for i in range(3)},
          **{n: (968 + 540 * i, 472, 540, 902) for i, n in enumerate(('CarA', 'CarB'))}, **{n: (512 * i, 1374, 512, 674) for i, n in enumerate(('PetA', 'PetB'))}}

# ---------------------------------------------------------------- the photos

BUILT = ('Closet', 'WindowNook', 'ReadingNook', 'RoundWindow')


def kits():
    """What has no model in the game, since it's work and not a thing: what comes in the parcel."""
    from base import kit, Model, Vector, Matrix
    import bedroom
    from furniture import CHROME

    def work(m, hat, tool):
        """An open box with a hard hat, a plan of the room, and something to knock a wall down with."""
        card, dark, w, d, h = '#b98d57', '#8f6a3e', 0.36, 0.27, 0.24
        for s in (-1, 1):
            m.box((s * w, 0, h / 2), (0.010, 2 * d, h), 'Cloth', card); m.box((0, s * d, h / 2), (2 * w, 0.010, h), 'Cloth', card)
            m.box((s * (w + 0.075), 0, h - 0.045), (0.17, 2 * d, 0.007), 'Cloth', card, rot=(0, s * 35, 0)); m.box((0, s * (d + 0.060), h - 0.060), (2 * w, 0.15, 0.007), 'Cloth', card, rot=(-s * 48, 0, 0))
        m.box((0, 0, h * 0.35), (2 * w - 0.02, 2 * d - 0.02, 0.01), 'Cloth', dark); m.box((0.05, -d - 0.006, 0.10), (0.26, 0.002, 0.10), 'Paint', '#f3ead2'); m.box((0.05, -d - 0.008, 0.125), (0.20, 0.002, 0.020), 'Paint', '#c8322a')
        for k in range(3): m.box((0.05 - 0.02 * (k == 2), -d - 0.008, 0.098 - 0.014 * k), (0.20 - 0.04 * (k == 2), 0.002, 0.005), 'Paint', '#5c5348')
        r = random.Random(3)
        for k in range(150): a, b = r.uniform(-w + 0.03, w - 0.03), r.uniform(-d + 0.03, d - 0.03); m.ball((a, b, h * 0.55 + r.uniform(-0.02, 0.03)), (0.030, 0.016, 0.014), 'Cloth', ('#f2ead6', '#e4d8bd')[k % 2], seg=8, rot=(r.uniform(-60, 60), r.uniform(-60, 60), r.uniform(0, 180)))
        c = Vector((-0.15, -0.05, h + 0.005)); keep, m.place = m.place, m.place @ Matrix.Translation(c) @ Matrix.Rotation(math.radians(-14), 4, 'Y') @ Matrix.Rotation(math.radians(20), 4, 'Z')
        m.lathe([(0.142, -0.004), (0.142, 0.004), (0.128, 0.010), (0.126, 0.040), (0.112, 0.082), (0.080, 0.112), (0.040, 0.125), (0, 0.128)], 'Gloss', hat, seg=48); m.slab([(0.075 * math.cos(a), -0.118 - 0.075 * math.sin(a)) for a in [math.pi * k / 12 for k in range(12, -1, -1)]][::-1], 0.007, 'Gloss', hat, bevel=0.002)
        for s in (-1, 0, 1): m.tube([(s * 0.040, 0.124 * math.cos(a), 0.008 + (0.124 - 0.012 * abs(s)) * math.sin(a)) for a in [math.pi * k / 24 for k in range(25)]], 0.008, 'Gloss', hat, seg=10)
        m.place = keep; blue = '#2458a8'
        keep, m.place = m.place, m.place @ Matrix.Translation(Vector((0.14, 0.12, h + 0.08))) @ Matrix.Rotation(math.radians(38), 4, 'X') @ Matrix.Rotation(math.radians(-12), 4, 'Z')  # the plan: the room as it is, and as it's going to be
        m.box((0, 0, 0.02), (0.40, 0.003, 0.28), 'Paint', blue); line = lambda x0, z0, x1, z1, t=0.0035: m.box(((x0 + x1) / 2, -0.003, (z0 + z1) / 2 + 0.02), (abs(x1 - x0) + t, 0.002, abs(z1 - z0) + t), 'Paint', '#eaf2ff')
        far = tool == 'hammer'
        for a in ((-0.02, -0.09, 0.15, -0.09), (0.15, -0.09, 0.15, 0.10), (0.15, 0.10, -0.02, 0.10), (-0.02, 0.10, -0.02, -0.09)): line(*a)
        if far: [line(x, -0.12, x + 0.012, -0.12) for x in np.arange(-0.02, 0.15, 0.024)]
        else: [line(-0.14, z, -0.14, z + 0.012) for z in np.arange(-0.09, 0.10, 0.024)]; [line(x, z, x + 0.012, z) for x in np.arange(-0.14, -0.03, 0.024) for z in (-0.09, 0.10)]; line(-0.12, 0.005, -0.04, 0.005); line(-0.12, 0.005, -0.105, 0.018); line(-0.12, 0.005, -0.105, -0.008)
        for s in (-1, 1): m.lathe([(0.012, -0.14), (0.012, 0.14)], 'Paint', blue, c=(s * 0.206, 0.006, 0.02), seg=16)
        m.place = keep; keep, m.place = m.place, m.place @ Matrix.Translation(Vector((0.08, -0.10, h + 0.02))) @ Matrix.Rotation(math.radians(62), 4, 'Y') @ Matrix.Rotation(math.radians(24), 4, 'X')
        if far: m.lathe([(0.017, -0.30), (0.015, -0.10), (0.013, 0.24)], 'Wood', '#d8a765', seg=20); m.box((0, 0, 0.27), (0.16, 0.070, 0.070), 'Steel', '#8d939c', bevel=0.012); [m.box((s * 0.084, 0, 0.27), (0.014, 0.060, 0.060), 'Steel', '#d8dce2', bevel=0.005) for s in (-1, 1)]
        else: m.tube([(0, 0, -0.32), (0, 0, 0.22), (0.010, 0, 0.27), (0.045, 0, 0.30), (0.080, 0, 0.285), (0.095, 0, 0.24)], [0.0125, 0.0125, 0.0125, 0.012, 0.010, 0.005], 'Gloss', '#c8262a', seg=14, smooth_path=4); m.tube([(0, 0, -0.30), (0, 0, -0.35), (0.020, 0, -0.39)], [0.0125, 0.012, 0.004], 'Steel', CHROME, seg=14)
        m.place = keep

    def wheels(m):
        m.place = Matrix.Translation(Vector((0, -0.10, 0.20))); bedroom.Closet(m); m.place = Matrix.Identity(4)
        m.box((0, 0.20, 0.172), (1.10, 0.76, 0.045), 'Wood', '#c98f4e', bevel=0.006)
        for x in (-0.46, 0.46):
            for y in (-0.12, 0.52): m.cyl((x, y, 0.130), 0.022, 0.044, 'Steel', CHROME, seg=16); m.box((x, y - 0.024, 0.080), (0.060, 0.008, 0.080), 'Steel', CHROME, bevel=0.002); m.box((x, y + 0.024, 0.080), (0.060, 0.008, 0.080), 'Steel', CHROME, bevel=0.002); m.lathe([(0.014, -0.018), (0.052, -0.018), (0.060, -0.010), (0.060, 0.010), (0.052, 0.018), (0.014, 0.018)], 'Rubber', '#e0322c', c=(x, y, 0.060), rot=(90, 0, 0), seg=28)
    return {'Wider Room Kit': lambda m: work(m, '#ffc21a', 'crowbar'), 'Deeper Room Kit': lambda m: work(m, '#f4f1ea', 'hammer'), 'Closet on Wheels': wheels}


PETS = {'PocketPet': """
..##....##..
.#..####..#.
.#........#.
#..........#
#..#....#..#
#..........#
#...#..#...#
#....##....#
.#........#.
..########..
...#....#...""", 'SpaceEgg': """
.#........#.
..#......#..
...######...
.##......##.
#...####...#
#..#.##.#..#
#..#.##.#..#
#...####...#
.##......##.
..#.####.#..
.#..#..#..#."""}


def pixels(m):
    """What's on a pet's screen in its photo. In the game that's up to Pet.cs."""
    from base import Vector
    name = m.part; b = m.bins[(name + 'Screen', 'Paint')]; vs = [Vector(v) for v in b['v']]; x0, x1, z0, z1 = min(v.x for v in vs), max(v.x for v in vs), min(v.z for v in vs), max(v.z for v in vs)
    low, high = min(v.y for v in vs if v.z < (z0 + z1) / 2), min(v.y for v in vs if v.z > (z0 + z1) / 2); at = lambda x, z, up: (x, low + (high - low) * (z - z0) / (z1 - z0) - up, z)
    def dot(x, y, w, h, col, up): a, b_, c, d = x0 + x * dx, x0 + (x + w) * dx, z1 - (y + h) * dz, z1 - y * dz; m.quad([at(a, c, up), at(b_, c, up), at(b_, d, up), at(a, d, up)], 'Paint', col)
    dx, dz = (x1 - x0) / 40, (z1 - z0) / 28; dot(0, 0, 40, 28, '#b9c48e', 0.0003); ink = '#2c3a22'
    for j, row in enumerate(PETS[name].split()):
        for i, c in enumerate(row):
            if c == '#': dot(14 + i, 10 + j, 0.92, 0.92, ink, 0.0006)
    for i, j in ((0, 0), (2, 0), (-1, 1), (0, 1), (1, 1), (2, 1), (3, 1), (0, 2), (1, 2), (2, 2), (1, 3)): dot(29 + i, 6 + j, 0.92, 0.92, ink, 0.0006)  # a heart
    dot(3, 24.5, 34, 0.9, ink, 0.0006)


def sheet(names=()):
    """A photo of everything there is for the bedroom, in the order of the catalogue: 340 pixels each, six in a row, into Furniture.png."""
    import bpy, re
    import furniture, toys, bedroom, shop
    from base import kit, Model, Vector, Matrix, WORK, spot
    made = {f.__name__: f for l in (furniture.ALL, toys.ALL, bedroom.ALL) for f in l}; made.update(kits()); os.makedirs(os.path.join(WORK, 'photos'), exist_ok=True)
    order = [model or name for name, model in re.findall(r'^\s*Make\("([^"]+)", (?:"(\w+)"|null)', open(os.path.join(HERE, '..', '..', 'Assets', 'Scripts', 'Core', 'Den', 'Sim', 'Furniture.cs')).read(), re.M)][:36]; im = Image.new('RGB', (W, W), '#efe6d0')
    for i, name in enumerate(order):
        path = os.path.join(WORK, 'photos', name + '.png')
        if name in names or not names and not os.path.exists(path):
            kit.clear(); m = Model(name); m.part = name; made[name](m)
            if name in toys.TRACKS:  # with a race on
                w = toys.Way(toys.TRACKS[name])
                for f, lane, at in ((toys.CarA, -1, 0.045), (toys.CarB, 1, 0.115)): m.place = w.pose(int(at * w.n), lane * toys.LANE) @ Matrix.Rotation(math.radians(90), 4, 'Z'); f(m)
                m.place = Matrix.Identity(4)
            if name in ('PocketPet', 'SpaceEgg'): pixels(m)
            _, o = m.objects(); o = [x for x in o if x.type == 'MESH']; sc = bpy.context.scene; sc.render.film_transparent = True
            flat = name in toys.TRACKS or 'Rug' in name; built = name in BUILT
            pts = [x.matrix_world @ Vector(c) for x in o for c in x.bound_box]; lo, hi = Vector(map(min, zip(*pts))), Vector(map(max, zip(*pts))); size = hi - lo
            view = (0.30, -1, 1.15) if flat else (0.62, -1, 0.02) if 'Wheels' in name else (0.42, -1, 0.16) if built or size.y < 0.2 else (0.55, -1, 0.42)
            kit.picture(path, o, (510, 510), view=view, samples=32, far=size.length * (1.38 if flat else 1.45), lens=50, world=0.75); sc.render.film_transparent = False
            p = Image.open(path).convert('RGBA'); box = p.getchannel('A').point(lambda v: 255 * (v > 12)).getbbox(); p = p.crop(box); k = 440 / max(p.size); p = p.resize((round(p.width * k), round(p.height * k)), Image.LANCZOS); all_ = Image.new('RGBA', (510, 510)); all_.paste(p, ((510 - p.width) // 2, (510 - p.height) // 2)); all_.save(path)
        im.paste(shop.before(i, path).convert('RGB'), (i % 6 * 340, i // 6 * 340))
    im.save(os.path.join(OUT, 'Furniture.png'), optimize=True); print('Furniture.png', os.path.getsize(os.path.join(OUT, 'Furniture.png')) >> 10, 'KB')


def vectors(w, h):
    """A wave of Vector Sector, for the ad: green lines, pink shapes."""
    im = Image.new('RGB', (w, h), '#03060a'); r = random.Random(12); lines = Image.new('RGB', (w, h)); d = ImageDraw.Draw(lines)
    for i in range(-9, 10): d.line([(w / 2 + i * 70, h * 0.42), (w / 2 + i * 300, h)], fill='#0b5a3c', width=3)
    for k in range(7): y = h * 0.42 + (h * 0.58) * (k / 6) ** 2; d.line([(0, y), (w, y)], fill='#0b5a3c', width=3)
    for _ in range(9):
        x, y, q, n, a = r.uniform(0.08, 0.92) * w, r.uniform(0.16, 0.56) * h, r.uniform(26, 58), r.choice((3, 4, 5, 6)), r.uniform(0, 6); p = [(x + q * math.cos(a + math.tau * i / n), y + q * math.sin(a + math.tau * i / n)) for i in range(n + 1)]
        d.line(p, fill='#ff4fb8', width=6); d.line([(x + (u - x) * 0.45, y + (v - y) * 0.45) for u, v in p], fill='#ff4fb8', width=4)
    x, y = w / 2, h * 0.80; d.line([(x, y - 58), (x + 44, y + 40), (x, y + 18), (x - 44, y + 40), (x, y - 58)], fill='#5cf6ff', width=7); d.line([(x, y - 80), (x + 170, y - 300)], fill='#ffe14d', width=5)
    d.text((26, 16), '042150', font=BIG(44), fill='#5cf6ff'); d.text((w - 26, 16), 'WAVE 7', font=BIG(44), fill='#ffe14d', anchor='ra')
    from PIL import ImageChops, ImageFilter
    return ImageChops.add(ImageChops.add(im, lines), lines.filter(ImageFilter.GaussianBlur(9)))


def arcade():
    """The cabinet, as large as life, for the catalogue."""
    import bpy, furniture
    from base import kit, WORK
    from PIL import ImageFilter
    w, h = 1064, 1480; vectors(1024, 576).save(os.path.join(WORK, 'vectors.png')); kit.clear(); _, o = furniture.one(furniture.Arcade).objects(); o = [x for x in o if x.type == 'MESH']; m = bpy.data.materials.new('on'); m.use_nodes = True; t = m.node_tree; e, i = t.nodes.new('ShaderNodeEmission'), t.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(os.path.join(WORK, 'vectors.png')); e.inputs['Strength'].default_value = 1.3; t.links.new(i.outputs['Color'], e.inputs['Color']); t.links.new(e.outputs[0], t.nodes['Material Output'].inputs[0])
    for x in o:
        if x.name.startswith('Arcade_Screen'): x.data.materials[0] = m
    sc = bpy.context.scene; sc.render.film_transparent = True; path = os.path.join(WORK, 'arcade-cut.png'); kit.picture(path, o, (w, h), view=(0.42, -1, 0.10), samples=48, far=4.6, lens=62, world=0.6); sc.render.film_transparent = False
    im = Image.new('RGB', (w, h)); d = ImageDraw.Draw(im); a = np.linspace(0, 1, h)[:, None, None]; im.paste(Image.fromarray(np.broadcast_to(np.array(hexed('#1c0f45')) * (1 - a) + np.array(hexed('#e23a8c')) * a, (h, w, 3)).astype(np.uint8))); rays = Image.new('L', (w, h)); q = ImageDraw.Draw(rays)
    for k in range(22): b = math.tau * k / 22; q.polygon([(w / 2, h * 0.5)] + [(w / 2 + 1700 * math.cos(b + s), h * 0.5 + 1700 * math.sin(b + s)) for s in (0, 0.14)], fill=58)
    im.paste(Image.new('RGB', (w, h), '#ffd35c'), (0, 0), rays); p = Image.open(path).convert('RGBA'); box = p.getchannel('A').getbbox(); p = p.crop(box); k = min(1130 / p.height, 860 / p.width); p = p.resize((round(p.width * k), round(p.height * k)), Image.LANCZOS); x, y = (w - p.width) // 2, 176
    glow = Image.new('L', (w, h)); glow.paste(p.getchannel('A'), (x, y)); im.paste(Image.new('RGB', (w, h), '#ff9ee0'), (0, 0), glow.filter(ImageFilter.GaussianBlur(34)).point(lambda v: int(v * 0.8))); im.paste(p, (x, y), p)
    text(im, 'THE REAL THING!', (40, 34, w - 80, 118), '#ffe14d', '#a5161a', 8); text(im, 'NO QUARTERS NEEDED', (60, h - 134, w - 120, 92), '#ffffff', '#1b0a2c', 7); im.save(os.path.join(OUT, 'ArcadeAd.png'), optimize=True); print('ArcadeAd.png', os.path.getsize(os.path.join(OUT, 'ArcadeAd.png')) >> 10, 'KB')


if __name__ == '__main__': arcade() if sys.argv[1:] == ['arcade'] else labels()
