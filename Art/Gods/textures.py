"""All the pictures of Small Gods, tiny on purpose: the game shows every pixel of them (see GodsImport.cs).

    python textures.py       writes Wall, Floor, Wood, Things, Skin, World and Eye.png to Assets/Resources/Gods

Things, Skin and World are sheets: `place` says where on them something is, and GodsLook.cs has the same places for World.
"""
import math, os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Gods')

# name: x, y from the top, width, height, in pixels
THINGS = dict(size=(256, 256),
              Window=(0, 0, 64, 128), Space=(64, 0, 64, 128), Door=(128, 0, 64, 128), Rug=(192, 0, 64, 64), Cloth=(192, 64, 64, 64),
              Sitter=(0, 128, 48, 64), Goose=(48, 128, 48, 64), Eye=(96, 128, 48, 64), Ship=(144, 128, 64, 48), Clock=(208, 128, 48, 48),
              China=(0, 192, 32, 32), Brass=(32, 192, 32, 32), Black=(64, 192, 32, 32), White=(96, 192, 32, 32), Shade=(128, 192, 32, 32), Dial=(160, 192, 32, 32), Ash=(192, 192, 32, 32), Feather=(224, 192, 32, 32),
              Dark=(0, 224, 32, 32), Paper=(32, 224, 32, 32), Iron=(64, 224, 32, 32), Beak=(96, 224, 32, 32), Cloud=(128, 224, 32, 32), Frame=(160, 224, 32, 32))
SKIN = dict(size=(256, 256), Face0=(0, 0, 64, 64), Face1=(0, 64, 64, 64), Hair0=(0, 128, 64, 64), Hair1=(64, 128, 64, 64), Knit0=(128, 128, 64, 64), Knit1=(192, 128, 64, 64),
            Hand0=(0, 192, 32, 32), Hand1=(32, 192, 32, 32), Neck0=(64, 192, 32, 32), Neck1=(96, 192, 32, 32), Shirt0=(128, 192, 32, 32), Shirt1=(160, 192, 32, 32), Skirt0=(192, 192, 32, 32), Skirt1=(224, 192, 32, 32))
WORLD = dict(size=(128, 128), Grass=(0, 0, 32, 32), Dust=(32, 0, 32, 32), Swamp=(64, 0, 32, 32), Sea=(96, 0, 32, 32), Ice=(0, 32, 32, 32), Crater=(32, 32, 32, 32), Cliff=(64, 32, 32, 32), Field=(96, 32, 32, 32),
             Hut=(0, 64, 32, 32), House=(32, 64, 32, 32), Tower=(64, 64, 32, 32), Roof=(96, 64, 32, 32), Rocket=(0, 96, 32, 32), Plain=(32, 96, 32, 32), Lit=(64, 96, 32, 32), Smoke=(96, 96, 32, 32))


def place(sheet, name, inset=0.5):
    """u0, v0, u1, v1, half a pixel in from the edge so that nothing of the neighbours shows."""
    (w, h), (x, y, a, b) = sheet['size'], sheet[name]
    return ((x + inset) / w, 1 - (y + b - inset) / h, (x + a - inset) / w, 1 - (y + inset) / h)


rng = np.random.default_rng(98)


def grain(w, h, cw, ch, smooth=True):
    """Blotches cw by ch pixels big, -0.5 to 0.5, that go on from edge to edge."""
    a = rng.random((max(1, round(h / ch)), max(1, round(w / cw)))).astype(np.float32); a = np.tile(a, (3, 3))
    im = Image.fromarray((a * 255).astype(np.uint8)).resize((w * 3, h * 3), Image.BICUBIC if smooth else Image.NEAREST)
    return np.asarray(im, np.float32)[h:2 * h, w:2 * w] / 255 - 0.5


def paint(base, *layers):
    """A colour, and (how much, towards which colour, where) one after another."""
    c = np.array(base, np.float32)[None, None, :]; h, w = layers[0][2].shape; out = np.broadcast_to(c, (h, w, 3)).copy()
    for k, to, m in layers: m = np.clip(m * k, 0, 1)[..., None]; out = out * (1 - m) + np.array(to, np.float32) * m
    return out


def image(a): return Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8))


def wall(n=128):
    """Old wallpaper: gold and brown, blotched and streaked by a hundred years of smoke."""
    streak, blot, fine, bits = grain(n, n, 5, 42), grain(n, n, 18, 26), grain(n, n, 2, 7), grain(n, n, 4, 5, False)
    v = 0.52 + 0.55 * streak + 0.42 * blot + 0.55 * fine + 0.16 * bits
    out = paint((0.20, 0.135, 0.05), (1.0, (0.66, 0.48, 0.17), np.clip((v - 0.28) * 1.5, 0, 1)), (0.8, (0.86, 0.68, 0.30), np.clip((v - 0.80) * 3, 0, 1)), (0.55, (0.36, 0.13, 0.05), np.clip(-streak - fine * 0.7 - 0.12, 0, 1) * 2.2),
                (0.55, (0.28, 0.32, 0.10), np.clip(blot + fine * 0.4 - 0.05, 0, 1) * 2))
    y, x = np.mgrid[0:n, 0:n]
    # The pattern can only just be made out: a stripe and a sprig
    stripe = (np.abs((x % 32) - 2) < 1.5) * 0.30; out *= 1 - stripe[..., None]
    sx, sy = (x + (y // 32 % 2) * 16) % 32 - 18, y % 32 - 16
    sprig = ((np.abs(sx) < 1.2) & (np.abs(sy) < 7)) | ((np.abs(np.abs(sx) - 3 - np.abs(sy) * 0.2) < 1.2) & (np.abs(sy + 2) < 3.4)); out = np.where(sprig[..., None] & (fine > -0.15)[..., None], out * 0.55 + np.array((0.10, 0.03, 0.01)), out)
    return image(out)


def floor(n=128):
    out = np.zeros((n, n, 3), np.float32); wide = 16
    for i in range(n // wide):
        c = 0.80 + 0.45 * rng.random(); long = grain(wide, n, 2.5, 50) * 0.55 + grain(wide, n, 1.4, 16) * 0.30 + grain(wide, n, 8, 20) * 0.3
        out[:, i * wide:(i + 1) * wide] = np.array((0.42, 0.29, 0.14)) * c * (1 + 1.1 * long)[..., None]
        out[:, i * wide] *= 0.35; out[:, i * wide + 1] *= 0.75
        cut = int(rng.integers(0, n)); out[cut, i * wide:(i + 1) * wide] *= 0.35
        for s in (-3, 3): out[(cut + s) % n, i * wide + 4] *= 0.4; out[(cut + s) % n, i * wide + 11] *= 0.4
    out *= (1 + 0.5 * grain(n, n, 20, 30))[..., None]
    return image(out)


def wood(n=64):
    return image(np.array((0.36, 0.25, 0.125)) * (1 + 0.9 * grain(n, n, 3, 60) + 0.5 * grain(n, n, 1.5, 18) + 0.4 * grain(n, n, 12, 16))[..., None])


def cell(sheet, im, name):
    x, y, w, h = sheet[name]; im = im.convert('RGBA'); assert im.size == (w, h), (name, im.size); return im, (x, y)


def draw(w, h, bg, seed=0): im = Image.new('RGB', (w, h), bg); return im, ImageDraw.Draw(im)


def dirty(im, k=0.25, cw=6, ch=6):
    a = np.asarray(im.convert('RGB'), np.float32) / 255; h, w = a.shape[:2]
    return image(a * (1 + k * (grain(w, h, cw, ch) + grain(w, h, 2, 2)))[..., None])


def things():
    s = Image.new('RGBA', THINGS['size'], (0, 0, 0, 255))
    def put(name, im): im, at = cell(THINGS, im, name); s.paste(im, at)
    # The window at the end: a dull bright sky, small panes
    y, x = np.mgrid[0:128, 0:64]; sky = np.stack([0.80 - y * 0.0012 + 0 * x, 0.74 - y * 0.0012, 0.56 - y * 0.0010], -1) * (1 + 0.22 * grain(64, 128, 14, 9) + 0.1 * grain(64, 128, 3, 3))[..., None]
    bars = (np.abs(x - 31.5) < 1.6) | (np.abs((y % 21.3) - 0.5) < 1.4) | (x < 3) | (x > 60) | (y < 3) | (y > 124); sky[bars] = (0.23, 0.18, 0.09); put('Window', image(sky))
    # And the door at the other end, with nothing behind it but the night
    im, d = draw(64, 128, (5, 6, 16)); a = np.asarray(im, np.float32) / 255; neb = np.clip(grain(64, 128, 26, 40) + grain(64, 128, 9, 14) * 0.5, 0, 1)[..., None]; im = image(a + neb * np.array((0.18, 0.12, 0.42)) + np.clip(-grain(64, 128, 30, 30), 0, 1)[..., None] * np.array((0.02, 0.16, 0.20))); d = ImageDraw.Draw(im)
    for _ in range(95): b = int(120 + 135 * rng.random()); d.point((int(rng.integers(0, 64)), int(rng.integers(0, 128))), (b, b, int(b * 0.92)))
    d.ellipse((14, 22, 34, 42), fill=(196, 150, 84)); d.ellipse((17, 24, 38, 44), fill=(9, 8, 24)); d.line((6, 46, 44, 20), fill=(150, 120, 88)); put('Space', im)
    # A door
    im, d = draw(64, 128, (74, 50, 26))
    for y0, y1 in ((8, 56), (66, 120)):
        for x0 in (8, 36): d.rectangle((x0, y0, x0 + 20, y1), fill=(52, 34, 17)); d.line((x0, y1, x0 + 20, y1), fill=(104, 74, 40)); d.line((x0 + 20, y0, x0 + 20, y1), fill=(92, 64, 34)); d.rectangle((x0 + 4, y0 + 4, x0 + 16, y1 - 5), fill=(64, 43, 22))
    d.rectangle((56, 60, 59, 66), fill=(168, 128, 52)); put('Door', dirty(im, 0.5, 3, 30))
    # A runner that has been walked on
    im, d = draw(64, 64, (98, 34, 24)); d.rectangle((3, 0, 60, 63), outline=(150, 112, 52)); d.rectangle((6, -2, 57, 66), outline=(44, 26, 30))
    for k in range(-1, 3): d.polygon([(32, k * 32 + 2), (46, k * 32 + 16), (32, k * 32 + 30), (18, k * 32 + 16)], fill=(48, 40, 58), outline=(170, 128, 62)); d.rectangle((29, k * 32 + 13, 35, k * 32 + 19), fill=(160, 104, 44))
    put('Rug', dirty(im, 0.55, 5, 5))
    # The tablecloth: crochet
    im, d = draw(64, 64, (190, 178, 146))
    for i in range(0, 64, 4):
        for j in range(0, 64, 4):
            r = math.hypot((i + 2) % 64 - 32, (j + 2) % 64 - 32)
            if (i + j) // 4 % 2 and int(r / 5) % 2: d.rectangle((i + 1, j + 1, i + 2, j + 2), fill=(118, 102, 72))
            elif (i // 4 + j // 4) % 3 == 0: d.point((i + 1, j + 1), (150, 136, 104))
    d.rectangle((0, 0, 63, 63), outline=(164, 150, 116))
    put('Cloth', dirty(im, 0.3, 14, 14))
    # Whoever hangs on the walls
    def oval(im, d, bg): d.rectangle((0, 0, 47, 63), fill=(58, 38, 18)); d.rectangle((2, 2, 45, 61), outline=(150, 112, 50)); d.rectangle((5, 5, 42, 58), fill=bg)
    im, d = draw(48, 64, 0); oval(im, d, (44, 40, 24)); d.polygon([(10, 58), (15, 44), (33, 44), (38, 58)], fill=(22, 20, 18)); d.ellipse((16, 16, 32, 40), fill=(150, 118, 78)); d.ellipse((15, 12, 33, 24), fill=(30, 22, 14)); d.rectangle((19, 26, 21, 27), fill=(16, 12, 10)); d.rectangle((27, 26, 29, 27), fill=(16, 12, 10)); d.line((21, 35, 27, 35), fill=(92, 50, 38)); put('Sitter', dirty(im, 0.4))
    im, d = draw(48, 64, 0); oval(im, d, (38, 46, 40)); d.ellipse((12, 38, 38, 66), fill=(188, 182, 160)); d.line((25, 46, 23, 24), fill=(196, 190, 168), width=6); d.ellipse((18, 15, 31, 27), fill=(200, 194, 172)); d.polygon([(19, 20), (19, 25), (9, 24)], fill=(206, 120, 34)); d.rectangle((22, 19, 23, 20), fill=(10, 10, 10)); d.rectangle((17, 38, 31, 41), fill=(120, 28, 30)); d.rectangle((0, 59, 47, 63), fill=(58, 38, 18)); d.line((2, 61, 45, 61), fill=(150, 112, 50)); put('Goose', dirty(im, 0.4))
    im, d = draw(48, 64, 0); oval(im, d, (70, 56, 34)); d.polygon([(8, 32), (24, 20), (40, 32), (24, 43)], fill=(204, 194, 160)); d.ellipse((17, 24, 31, 39), fill=(70, 92, 70)); d.ellipse((21, 28, 27, 35), fill=(8, 8, 8)); d.rectangle((25, 28, 26, 29), fill=(240, 240, 230)); d.arc((8, 14, 40, 44), 200, 340, fill=(40, 26, 14), width=2); put('Eye', dirty(im, 0.35))
    im, d = draw(64, 48, (58, 38, 18)); d.rectangle((2, 2, 61, 45), outline=(150, 112, 50)); d.rectangle((5, 5, 58, 42), fill=(66, 84, 84)); d.rectangle((5, 28, 58, 42), fill=(28, 48, 50)); d.ellipse((40, 9, 50, 19), fill=(190, 166, 104)); d.polygon([(16, 29), (36, 29), (32, 34), (20, 34)], fill=(40, 24, 14)); d.polygon([(26, 28), (26, 11), (37, 27)], fill=(190, 178, 144)); put('Ship', dirty(im, 0.4))
    im, d = draw(48, 48, (40, 27, 13)); d.ellipse((2, 2, 45, 45), fill=(206, 192, 152), outline=(120, 86, 36))
    for k in range(12): a = k * math.pi / 6; d.line((23.5 + 16 * math.sin(a), 23.5 - 16 * math.cos(a), 23.5 + 19 * math.sin(a), 23.5 - 19 * math.cos(a)), fill=(30, 22, 14))
    put('Clock', dirty(im, 0.25))
    # Plain stuff, 32 by 32
    def plain(name, c, k=0.3, cw=5, ch=5): put(name, image(np.array(c) * (1 + k * (grain(32, 32, cw, ch) + 0.6 * grain(32, 32, 2, 2)))[..., None]))
    im, d = draw(32, 32, (206, 200, 178)); d.rectangle((0, 0, 31, 3), fill=(58, 82, 128)); d.line((0, 6, 31, 6), fill=(120, 134, 158)); [d.ellipse((x0, 13, x0 + 5, 18), fill=(80, 100, 142)) for x0 in (2, 13, 24)]; put('China', dirty(im, 0.15))
    plain('Brass', (0.62, 0.46, 0.18), 0.7); plain('Black', (0.075, 0.065, 0.06), 0.8); plain('White', (0.92, 0.90, 0.84), 0.10); plain('Iron', (0.17, 0.16, 0.145), 0.9); plain('Ash', (0.36, 0.34, 0.32), 1.2, 2, 2)
    im, d = draw(32, 32, (188, 122, 54)); [d.line((x0, 0, x0, 31), fill=(150, 88, 36)) for x0 in range(0, 32, 4)]; d.rectangle((0, 27, 31, 31), fill=(112, 40, 26)); [d.point((x0, 31), (190, 120, 50)) for x0 in range(0, 32, 2)]; put('Shade', dirty(im, 0.3))
    im, d = draw(32, 32, (16, 14, 13)); d.ellipse((2, 2, 29, 29), fill=(170, 160, 134)); d.ellipse((11, 11, 20, 20), fill=(24, 20, 18)); [d.ellipse((15.5 + 10 * math.cos(k * 0.6) - 1.6, 15.5 + 10 * math.sin(k * 0.6) - 1.6, 15.5 + 10 * math.cos(k * 0.6) + 1.6, 15.5 + 10 * math.sin(k * 0.6) + 1.6), fill=(22, 18, 16)) for k in range(9)]; put('Dial', im)
    f = np.array((0.80, 0.77, 0.68)) * (1 + 0.5 * grain(32, 32, 9, 4) + 0.35 * grain(32, 32, 3, 2))[..., None]; put('Feather', image(f))
    plain('Dark', (0.012, 0.010, 0.008), 0.5); plain('Beak', (0.80, 0.42, 0.10), 0.4); plain('Frame', (0.44, 0.31, 0.13), 0.7, 3, 9)
    im, d = draw(32, 32, (218, 210, 190)); d.rectangle((0, 0, 8, 31), fill=(190, 128, 62)); d.line((9, 0, 9, 31), fill=(160, 120, 60)); d.rectangle((28, 0, 31, 31), fill=(120, 112, 104)); put('Paper', dirty(im, 0.15))
    plain('Cloud', (0.66, 0.68, 0.70), 0.5, 7, 7)
    return s


def skin():
    import faces
    s = Image.new('RGBA', SKIN['size'], (0, 0, 0, 255)); s.paste(faces.sheet().convert('RGBA'), (0, 0))
    def put(name, a): im, at = cell(SKIN, image(a), name); s.paste(im, at)
    for k, w in enumerate((faces.ONE, faces.TWO)):
        hair = np.array(w.hair) ** (1 / 1.35); put('Hair%d' % k, hair * (1.0 + 1.5 * grain(64, 64, 2, 60) + 0.8 * grain(64, 64, 5, 40) + 0.5 * grain(64, 64, 16, 16))[..., None])
        t = np.array(w.tone) ** 1.0; y, x = np.mgrid[0:32, 0:32]
        hand = t * 0.88 * (1 + 0.25 * grain(32, 32, 7, 7) + 0.10 * grain(32, 32, 2, 2))[..., None]; hand *= np.array((1.0, 0.95, 0.90)); hand[(x % 8 == 0) & (y < 14)] *= 0.62; put('Hand%d' % k, hand)
        put('Neck%d' % k, t * 0.80 * (1 + 0.25 * grain(32, 32, 9, 9))[..., None] * (1 - 0.012 * (31 - y))[..., None])
    y, x = np.mgrid[0:64, 0:64]
    for k, (c, dark) in enumerate((((0.56, 0.20, 0.13), (0.24, 0.07, 0.05)), ((0.21, 0.34, 0.45), (0.07, 0.13, 0.19)))):
        knit = 0.84 + 0.10 * ((x + (y // 2 % 2)) % 3 == 0) - 0.11 * (y % 3 == 0) + 0.55 * grain(64, 64, 10, 14) + 0.35 * grain(64, 64, 3, 3)
        a = np.array(c) * knit[..., None]; a = np.where((np.abs(x - 32) < 1.5)[..., None], np.array(dark) * (0.8 + 0.5 * grain(64, 64, 3, 9))[..., None], a)
        for by in range(6, 64, 12): a[by:by + 2, 28:30] = (0.72, 0.62, 0.40) if k == 0 else (0.62, 0.64, 0.62)
        put('Knit%d' % k, a)
    put('Shirt0', np.array((0.70, 0.64, 0.48)) * (1 + 0.3 * grain(32, 32, 4, 12))[..., None]); yy, xx = np.mgrid[0:32, 0:32]
    shirt = np.array((0.70, 0.69, 0.62)) * (1 + 0.25 * grain(32, 32, 4, 12))[..., None]; shirt[np.abs(xx - 16) < 3 + yy // 12] = (0.36, 0.12, 0.10); put('Shirt1', shirt)
    put('Skirt0', np.array((0.24, 0.19, 0.12)) * (1 + 0.7 * grain(32, 32, 3, 30))[..., None]); put('Skirt1', np.array((0.17, 0.16, 0.15)) * (1 + 0.6 * grain(32, 32, 3, 30))[..., None])
    return s


def world():
    """The planets' ground is grey here, or nearly: how green, dry or wet it is comes from the game."""
    s = Image.new('RGBA', WORLD['size'], (0, 0, 0, 255)); y, x = np.mgrid[0:32, 0:32]
    def put(name, a): a = a if isinstance(a, Image.Image) else image(a if a.ndim == 3 else np.repeat(a[..., None], 3, 2)); im, at = cell(WORLD, a, name); s.paste(im, at)
    grass = 0.80 + 0.35 * grain(32, 32, 7, 7) + 0.45 * grain(32, 32, 2, 3) + 0.18 * (rng.random((32, 32)) > 0.90); put('Grass', grass)
    pts = rng.random((16, 2)) * 32; pts = np.concatenate([pts + (i, j) for i in (-32, 0, 32) for j in (-32, 0, 32)]); d = np.sort(np.sqrt(((np.stack([x, y], -1)[:, :, None] - pts) ** 2).sum(-1)), -1); crack = d[..., 1] - d[..., 0]
    put('Dust', np.where(crack < 0.9, 0.42, 0.88 + 0.3 * grain(32, 32, 8, 8) + 0.12 * grain(32, 32, 1, 1)))
    pool = grain(32, 32, 9, 9) + 0.4 * grain(32, 32, 4, 4); a = np.where(pool[..., None] > 0.08, np.array((0.40, 0.50, 0.58)), np.array((0.80, 0.80, 0.72)) * (1 + 0.4 * grain(32, 32, 2, 3))[..., None]); a[(np.abs(pool - 0.22) < 0.03)] = (0.75, 0.85, 0.9); put('Swamp', a)
    sea = 0.72 + 0.30 * grain(32, 32, 10, 5) + 0.18 * ((x + 3 * np.sin(y * 0.8) + (y // 6) * 7) % 15 < 4) * (y % 6 == 0); put('Sea', sea)
    put('Ice', np.array((0.80, 0.92, 1.0)) * (0.92 + 0.25 * grain(32, 32, 9, 9) - 0.25 * (np.abs((x + y * 0.6 + 3 * grain(32, 32, 6, 6)) % 17 - 8) < 0.7))[..., None])
    r = np.sqrt((x - 15.5) ** 2 + (y - 15.5) ** 2); put('Crater', np.array((0.24, 0.20, 0.18)) * (1 + 0.8 * grain(32, 32, 3, 3) + 0.9 * (np.abs(r - 11) < 1.8))[..., None])
    put('Cliff', np.array((0.52, 0.40, 0.27)) * (1 + 0.7 * grain(32, 32, 12, 2) + 0.4 * grain(32, 32, 2, 2))[..., None]); put('Field', (0.92 + 0.3 * grain(32, 32, 6, 6)) * np.where(x % 4 < 2, 1.0, 0.62))
    im, dd = draw(32, 32, (168, 134, 84)); [dd.line((x0, 0, x0 - 4, 31), fill=(126, 96, 56)) for x0 in range(2, 40, 4)]; dd.rectangle((13, 16, 20, 31), fill=(34, 22, 14)); put('Hut', dirty(im))
    im, dd = draw(32, 32, (212, 196, 160)); dd.rectangle((13, 14, 19, 31), fill=(84, 48, 28)); [dd.rectangle((x0, 9, x0 + 5, 15), fill=(246, 206, 110), outline=(80, 62, 44)) for x0 in (4, 23)]; put('House', dirty(im, 0.2))
    im, dd = draw(32, 32, (150, 98, 74)); [dd.line((0, y0, 31, y0), fill=(118, 72, 54)) for y0 in range(0, 32, 4)]; [dd.rectangle((x0, y0, x0 + 4, y0 + 4), fill=(250, 214, 120)) for x0 in (4, 13, 22) for y0 in (4, 12, 20)]; dd.rectangle((13, 26, 18, 31), fill=(40, 26, 20)); put('Tower', dirty(im, 0.2))
    put('Roof', np.array((0.86, 0.84, 0.80)) * (0.86 + 0.4 * grain(32, 32, 4, 4) - 0.32 * (y % 6 == 0))[..., None])
    im, dd = draw(32, 32, (226, 220, 202)); dd.rectangle((0, 0, 31, 6), fill=(196, 62, 44)); dd.rectangle((0, 18, 31, 21), fill=(196, 62, 44)); dd.ellipse((12, 9, 19, 16), fill=(70, 110, 140), outline=(90, 84, 74)); [dd.line((x0, 7, x0, 31), fill=(190, 182, 162)) for x0 in (5, 26)]; put('Rocket', dirty(im, 0.15))
    put('Plain', np.full((32, 32), 1.0) * (0.94 + 0.12 * grain(32, 32, 4, 4))); put('Lit', np.full((32, 32), 1.0)); put('Smoke', 0.85 + 0.35 * grain(32, 32, 7, 7))
    return s


def eye(n=64, h=128):
    """Somebody looks in through the window at the end: open, and shut next to it."""
    y, x = np.mgrid[0:h, 0:n].astype(np.float32); out = []
    for wide in (1.0, 0.0):
        u, v = (x - 31.5) / 34, (y - 66) / 34; lid = 0.62 * (1 - u * u) * wide; low = 0.50 * (1 - u * u) * (0.25 + 0.75 * wide)
        skin = np.array((0.62, 0.44, 0.30)) * (0.62 + 0.30 * np.exp(-((v + 1.25) ** 2) * 1.2)[..., None] + 0.22 * np.exp(-((v - 1.35) ** 2) * 2)[..., None]); skin = skin * (1 + 0.35 * grain(n, h, 6, 6) + 0.12 * grain(n, h, 2, 2))[..., None]
        fold = np.exp(-((v + lid + 0.22 - 0.1 * (1 - wide)) * 9) ** 2) + 0.7 * np.exp(-((v - low - 0.20) * 9) ** 2); skin *= (1 - 0.5 * fold)[..., None]
        r = np.sqrt((u * 1.0 - 0.02) ** 2 + (v + 0.03) ** 2); a = np.arctan2(v, u); iris = r < 0.40
        ball = np.array((0.84, 0.80, 0.66)) * (1.05 - 0.55 * np.clip(np.abs(u) - 0.1, 0, 1) - 0.35 * np.clip(-v + 0.0, 0, 1))[..., None]; ball = np.where((np.abs(np.sin(a * 5 + 2 * np.sin(r * 9))) < 0.08)[..., None] & (r > 0.62)[..., None], ball * np.array((1, 0.62, 0.52)), ball)
        col = np.array((0.38, 0.46, 0.22)) * (0.55 + 0.6 * np.abs(np.sin(a * 9 + 3 * r)) * (r / 0.40) + 0.5 * (r > 0.16) * (r < 0.24))[..., None]; col = np.where((r > 0.35)[..., None], col * 0.4, col); ball = np.where(iris[..., None], col, ball); ball = np.where((r < 0.16)[..., None], 0.015, ball); ball = np.where((np.hypot(u + 0.13, v + 0.17) < 0.075)[..., None], 0.97, ball)
        inside = (v > -lid) & (v < low) & (wide > 0); a = np.where(inside[..., None], ball, skin)
        lash = (np.abs(v + lid) < 0.07 + 0.03 * np.sin(x * 2.1)) if wide else (np.abs(v - low) < 0.06 + 0.04 * np.sin(x * 2.1)); a = np.where((lash & (np.abs(u) < 0.98))[..., None], np.array((0.07, 0.05, 0.03)), a)
        a = a * (1 - 0.35 * np.clip(np.hypot(u, v * 0.55) - 0.6, 0, 1))[..., None]
        bars = (np.abs(x - 31.5) < 1.6) | (np.abs((y % 21.3) - 0.5) < 1.4) | (x < 3) | (x > 60) | (y < 3) | (y > 124); a[bars] = (0.10, 0.08, 0.04); out.append(a)
    return image(np.concatenate(out, 1))


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    for name, im in (('Wall', wall()), ('Floor', floor()), ('Wood', wood()), ('Things', things()), ('Skin', skin()), ('World', world()), ('Eye', eye())):
        im.convert('RGB').save(os.path.join(OUT, name + '.png'), optimize=True); print(name, im.size)
