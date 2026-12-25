"""The pictures: python textures.py. Tiles and dots come from Model-Storage's subway station, the two old posters from its kiosk."""
from base import *
from PIL import Image, ImageDraw, ImageFont, ImageFilter

STATION, SHARED = STORE + 'Custom Story Maker/Subway station/Textures/', STORE + 'RE4R/Shared Textures/'
rand = np.random.default_rng(4)


def noise(n, cells, octaves=4):
    out = np.zeros((n, n))
    for o in range(octaves):
        c = cells << o
        g = rand.random((c, c)); g = np.pad(g, (0, 1), 'wrap')
        t = np.arange(n) * c / n; i = t.astype(int); f = t - i; f = f * f * (3 - 2 * f)
        a = g[i][:, i] * (1 - f) + g[i][:, i + 1] * f; b = g[i + 1][:, i] * (1 - f) + g[i + 1][:, i + 1] * f
        out += (a * (1 - f[:, None]) + b * f[:, None]) / (2 << o)
    return out / (1 - 0.5 ** octaves)


def save(name, rgb_, alpha=None):
    a = np.clip(rgb_, 0, 1)
    if alpha is not None: a = np.dstack([a, np.clip(alpha, 0, 1)])
    Image.fromarray((a * 255 + 0.5).astype(np.uint8)).save(os.path.join(OUT, name + '.png'), optimize=True)


def bumps(name, h, strong):
    dx, dy = (np.roll(h, 1, 1) - np.roll(h, -1, 1)) * strong, (np.roll(h, 1, 0) - np.roll(h, -1, 0)) * strong
    n = np.dstack([dx, -dy, np.ones_like(h)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
    save(name, n * 0.5 + 0.5)


def tile():
    """Their four by four tiles, redrawn finer, a little uneven, dirt in the joints. Painted round mid grey."""
    n, each = 1024, 256
    small = np.asarray(Image.open(STATION + 'Tiles.png').convert('L'), float) / 255
    y, x = np.mgrid[0:n, 0:n] % each
    edge = np.minimum(np.minimum(x, each - 1 - x), np.minimum(y, each - 1 - y))
    joint = 1 - np.clip((edge - 3) / 2.5, 0, 1)
    shades = np.array([[small[32 + 64 * j, 32 + 64 * i] for i in range(4)] for j in range(4)])
    tone = np.kron(shades / shades.mean(), np.ones((each, each)))
    dirt = noise(n, 6)
    face = 0.5 * tone * (0.94 + 0.12 * dirt) - 0.05 * np.exp(-edge / 14.0)
    grey = face * (1 - joint) + (0.25 + 0.1 * dirt) * joint
    save('Tile', np.dstack([grey] * 3), (0.62 - 0.35 * np.clip(dirt * 2 - 1, 0, 1)) * (1 - joint) + 0.05 * joint)
    tilt = sum(np.kron(rand.normal(0, 1, (4, 4)), np.ones((each, each))) * (c - 127) / each for c in (x, y)) * 0.12
    bumps('TileBumps', np.clip(edge / 9.0, 0, 1) ** 0.6 * 3.0 + tilt + noise(n, 24, 2) * 0.25, 1.1)


def dots():
    n = 512
    a = np.asarray(Image.open(STATION + 'Dots.png').convert('L').resize((n, n), Image.LANCZOS), float) / 255
    up = np.clip((1 - a) / 0.6, 0, 1)
    d = noise(n, 5)
    save('Dots', np.dstack([0.47 + 0.05 * up + 0.08 * (d - 0.5)] * 3), 0.35 + 0.3 * up)
    soft = np.asarray(Image.fromarray((up * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(3)), float) / 255
    bumps('DotsBumps', soft * 5, 1.0)


def pixel(words, high, color):
    """Letters the way the two old posters have them: big square dots."""
    f = ImageFont.load_default(11)
    w = int(f.getlength(words)) + 2
    im = Image.new('L', (w, 13)); ImageDraw.Draw(im).text((1, 0), words, 255, font=f)
    im = im.point(lambda v: 255 if v > 110 else 0); im = im.crop(im.getbbox())
    k = max(1, round(high / im.height))
    im = im.resize((im.width * k, im.height * k), Image.NEAREST)
    out = Image.new('RGBA', im.size, color); out.putalpha(im)
    return out


def posters():
    """Two across, four down: 512 x 256 each."""
    sheet = Image.new('RGB', (1024, 1024), '#101014')
    sheet.paste(Image.open(SHARED + '94ff7489.png' if 0 else SHARED + '424b75db.png').convert('RGB'), (0, 0)); sheet.paste(Image.open(SHARED + '94ff7489.png').convert('RGB'), (512, 0))

    def ad(i, low, high, big, small, ink='#f0e6cc', draw=None):
        g = np.linspace(0, 1, 256)[:, None, None] * np.ones((1, 512, 1))
        a = np.array(rgb(low)) * (1 - g) + np.array(rgb(high)) * g
        a = a + (rand.random((256, 512, 1)) - 0.5) * 0.03
        im = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)); d = ImageDraw.Draw(im)
        if draw: draw(d)
        for words, h, y in ((big, 66, 92), (small, 22, 196)):
            t = pixel(words, h, ink)
            if t.width > 470: t = t.resize((470, t.height * 470 // t.width), Image.NEAREST)
            im.paste(t, ((512 - t.width) // 2, y - t.height // 2 + (0 if h > 30 else 6)), t)
        d.rectangle((0, 0, 511, 255), outline='#0c0c10', width=6)
        sheet.paste(im, (i % 2 * 512, i // 2 * 256))
    ad(2, '#0d1230', '#3d2a66', 'NOVA AIR', 'LAST SEATS TO LISBON', draw=lambda d: ([d.ellipse((x, y, x + 3, y + 3), fill='#fff6d8') for x, y in rand.integers((10, 10), (500, 150), (40, 2)).tolist()], d.polygon([(400, 40), (470, 22), (430, 52)], fill='#e8e2f4')))
    ad(3, '#e8b23a', '#c9782a', 'MIND THE GAP', 'STAND BEHIND THE YELLOW LINE', '#1c1a18')
    ad(4, '#5a0d14', '#1c0508', 'THE QUIET MAN', 'ROYAL OPERA · EVERY NIGHT', draw=lambda d: (d.ellipse((206, 150, 306, 250), fill='#2a070b'), d.rectangle((0, 226, 512, 256), fill='#120306')))
    ad(5, '#0f4a44', '#0a2926', 'KEEP CALM?', 'SEE SOMETHING · SAY SOMETHING', '#cfeee2')
    ad(6, '#ece7da', '#cfc8b6', 'PENCILS', 'JUST PENCILS', '#23211f', draw=lambda d: (d.rectangle((60, 150, 400, 166), fill='#e0a92e'), d.polygon([(400, 150), (440, 158), (400, 166)], fill='#e8cfa0'), d.polygon([(428, 155), (440, 158), (428, 161)], fill='#23211f')))
    ad(7, '#203a66', '#0e1a33', 'CENTRAL', 'CHANGE HERE FOR EVERYWHERE')
    sheet.save(os.path.join(OUT, 'Posters.png'), optimize=True)


LETTERS = ' 0123456789:ABCDEFGHIJKLMNOPQRSTUVWXYZ.-'


# Five dots by seven: the columns of each letter from the left, the lowest bit on top.
DOTS = """0000000000 3E5149453E 00427F4000 4261514946 2141454B31 1814127F10 2745454539 3C4A494930 0171090503 3649494936 064949291E 0036360000
7E1111117E 7F49494936 3E41414122 7F4141221C 7F49494941 7F09090901 3E4149497A 7F0808087F 00417F4100 2040413F01 7F08142241 7F40404040 7F020C027F
7F0408107F 3E4141413E 7F09090906 3E4151215E 7F09192946 4649494931 01017F0101 3F4040403F 1F2040201F 3F4038403F 6314081463 0708700807 6151494543
0060600000 0808080808""".split()


def board():
    """The departure board's letters, one cell each: 8 across, 5 down. HushStage.cs has the same row of letters."""
    cell = (32, 48)
    sheet = np.zeros((cell[1] * 5, cell[0] * 8))
    yy, xx = np.mgrid[0:cell[1], 0:cell[0]]
    for i, columns in enumerate(DOTS):
        big = np.zeros((cell[1], cell[0]))
        for x, column in enumerate(bytes.fromhex(columns)):
            for y in range(7):
                if column >> y & 1: big = np.maximum(big, np.clip(3.1 - np.hypot(xx - 5 - x * 5.4, yy - 6 - y * 6), 0, 1))
        sheet[i // 8 * cell[1]:(i // 8 + 1) * cell[1], i % 8 * cell[0]:(i % 8 + 1) * cell[0]] = big
    assert len(DOTS) == len(LETTERS)
    Image.fromarray((sheet * 255).astype(np.uint8)).save(os.path.join(OUT, 'Board.png'), optimize=True)


if __name__ == '__main__':
    for w in sys.argv[1:] or ('tile', 'dots', 'posters', 'board'): globals()[w]()
