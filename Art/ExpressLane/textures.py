"""The pictures: python3 textures.py, or with names: vinyl, goods, signs, posters."""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
RES = os.path.join(HERE, '..', '..', 'Assets', 'Resources')
OUT = os.path.join(RES, 'ExpressLane')
os.makedirs(OUT, exist_ok=True)
BOLD, FAT = (os.path.join(RES, 'Fonts', f + '.ttf') for f in ('Outfit-SemiBold', 'DelaGothicOne-Regular'))
DEPARTMENTS = ('Fruit', 'Drinks', 'Dairy', 'Frozen', 'Breakfast', 'Snacks', 'Tins', 'Pasta', 'Bakery', 'Household', 'Toys', 'Pets')
GREEN, DARK, CREAM, YELLOW, INK = '#1f8a54', '#12573a', '#f6f1e2', '#ffc93c', '#1c2420'
rand = np.random.default_rng(7)


def font(size, file=FAT): return ImageFont.truetype(file, int(size))


def words(d, box, text, fill, file=FAT, size=99, line=None):
    """Centred in a box, as big as fits; a new line for each |."""
    x0, y0, x1, y1 = box
    rows = text.split('|')
    while size > 6:
        f = font(size, file)
        w, h = max(f.getlength(r) for r in rows), size * 1.02 * len(rows)
        if w <= x1 - x0 and h <= y1 - y0: break
        size -= 1
    for i, r in enumerate(rows):
        d.text(((x0 + x1) / 2, (y0 + y1) / 2 + (i - (len(rows) - 1) / 2) * size * 1.02), r, fill=fill, font=f, anchor='mm', stroke_width=line[1] if line else 0, stroke_fill=line[0] if line else None)


# ---------------------------------------------------------------- the floor

def vinyl():
    """Four tiles of half a metre, speckled, painted round mid grey, polished."""
    n, each = 1024, 512
    base = np.full((n, n, 3), 0.5)
    tone = np.kron(np.array([[1.0, 0.975], [0.98, 1.005]]), np.ones((each, each)))
    base *= tone[..., None]
    im = Image.new('L', (n * 2, n * 2), 128); d = ImageDraw.Draw(im)
    for _ in range(5200):
        x, y, r, v = *rand.integers(0, n * 2, 2), rand.integers(1, 6), int(128 + rand.choice([-1, 1], p=[0.7, 0.3]) * rand.integers(8, 34))
        for ox in (0, -2 * n):
            for oy in (0, -2 * n): d.ellipse((x + ox, y + oy, x + ox + r * rand.uniform(1, 2.4), y + oy + r), fill=v)
    speck = np.asarray(im.resize((n, n), Image.LANCZOS), float) / 255 - 0.5
    y, x = np.mgrid[0:n, 0:n] % each
    seam = np.clip(1.6 - np.minimum(np.minimum(x, each - 1 - x), np.minimum(y, each - 1 - y)), 0, 1)
    a = base + speck[..., None] * 0.45
    a = a * (1 - 0.35 * seam[..., None])
    save('Vinyl', a, 0.62 - 0.4 * seam + speck * 0.2)


def save(name, a, alpha=None):
    if alpha is not None: a = np.dstack([a, alpha])
    Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)).save(os.path.join(OUT, name + '.png'), optimize=True)


# ---------------------------------------------------------------- what's printed on the goods

K = 4   # drawn this much bigger
class Pen:
    """Draws in a square from 0 to 100."""
    def __init__(self, ground):
        self.im = Image.new('RGB', (256 * 2, 256 * 2), ground); self.d = ImageDraw.Draw(self.im)
    def s(self, *v): return [q * 5.12 for q in v]
    def ball(self, x, y, r, c, ry=None): self.d.ellipse(self.s(x - r, y - (ry or r), x + r, y + (ry or r)), fill=c)
    def box(self, x0, y0, x1, y1, c, r=0): self.d.rounded_rectangle(self.s(x0, y0, x1, y1), r * 5.12, fill=c)
    def poly(self, pts, c): self.d.polygon([tuple(self.s(*p)) for p in pts], fill=c)
    def line(self, pts, c, w): self.d.line([tuple(self.s(*p)) for p in pts], fill=c, width=int(w * 5.12), joint='curve')
    def arc(self, x, y, r, a, b, c, w): self.d.arc(self.s(x - r, y - r, x + r, y + r), a, b, fill=c, width=int(w * 5.12))
    def say(self, box, text, c, size=20, file=FAT, line=None): words(self.d, self.s(*box), text, c, file, int(size * 5.12), (line[0], int(line[1] * 5.12)) if line else None)
    def star(self, x, y, r, c, n=12, k=0.8): self.poly([(x + math.cos(a * math.pi / n) * r * (1 if a % 2 else k), y + math.sin(a * math.pi / n) * r * (1 if a % 2 else k)) for a in range(2 * n)], c)


def bubbles(p, c, y0=10, y1=95, n=16, seed=1):
    r = np.random.default_rng(seed)
    for _ in range(n): p.ball(r.uniform(5, 95), r.uniform(y0, y1), r.uniform(1, 3.5), c)


def label(name):
    say = name.upper()
    def new(c): return Pen(c)
    if name == 'Cola':
        p = new('#c9252b'); p.poly([(0, 62), (100, 40), (100, 60), (0, 82)], '#ffffff'); bubbles(p, '#e25a5e', 4, 40); p.say((4, 8, 96, 44), 'ZIP|COLA', '#ffffff', 24)
    elif name == 'Orange juice':
        p = new('#ff9a1f'); p.ball(50, 68, 25, '#ffb950'); p.ball(50, 68, 21, '#ff8a10')
        for a in range(8): p.line([(50, 68), (50 + 20 * math.cos(a * math.pi / 4), 68 + 20 * math.sin(a * math.pi / 4))], '#ffd9a0', 1.6)
        p.say((4, 6, 96, 40), 'ORANGE|JUICE', '#ffffff', 22, line=('#c65a00', 1.2))
    elif name == 'Water':
        p = new('#4db8ea'); p.poly([(0, 78), (22, 52), (36, 68), (58, 40), (80, 66), (100, 54), (100, 100), (0, 100)], '#e8f7ff'); p.say((6, 8, 94, 36), 'WATER', '#ffffff', 26, line=('#1c6fa3', 1.4))
    elif name == 'Lemonade':
        p = new('#ffe23a'); p.ball(50, 66, 24, '#fff7b8', 19); p.ball(50, 66, 20, '#f7cf14', 15)
        for a in range(8): p.line([(50, 66), (50 + 19 * math.cos(a * math.pi / 4), 66 + 14 * math.sin(a * math.pi / 4))], '#fff7b8', 1.5)
        p.say((4, 8, 96, 36), 'LEMONADE', '#2f7d32', 20)
    elif name == 'Milk':
        p = new('#ffffff'); p.box(0, 0, 100, 36, '#2f7fd8'); p.say((8, 4, 92, 34), 'MILK', '#ffffff', 28)
        p.ball(50, 70, 24, '#ffffff'); p.ball(50, 70, 23, '#f0f4f8')
        for x, y, r in ((34, 58, 8), (66, 78, 9), (60, 56, 5)): p.ball(x, y, r, INK)
        p.ball(50, 82, 12, '#f3a6b4', 8); p.ball(45, 82, 2, INK); p.ball(55, 82, 2, INK)
    elif name == 'Cheese':
        p = new('#ffc832')
        for x, y, r in ((20, 20, 8), (70, 14, 6), (84, 48, 9), (36, 88, 9), (12, 66, 6), (68, 84, 5)): p.ball(x, y, r, '#eba51c')
        p.box(12, 36, 88, 66, '#d23b2f', 5); p.say((16, 38, 84, 64), 'CHEESE', '#fff3cf', 20)
    elif name == 'Yoghurt':
        p = new('#fbeef4'); p.box(0, 0, 100, 40, '#e0508c'); p.say((5, 5, 95, 37), 'YOGHURT', '#ffffff', 22)
        for x, y in ((34, 66), (64, 62), (50, 82)): p.poly([(x - 12, y - 6), (x + 12, y - 6), (x, y + 14)], '#d62840'); p.ball(x, y - 5, 11.5, '#d62840', 6); p.poly([(x - 7, y - 12), (x + 7, y - 12), (x, y - 5)], '#3b9b43')
    elif name == 'Eggs':
        p = new('#8f9aa6'); p.box(8, 24, 92, 76, '#ffe9a8', 6); p.say((12, 28, 60, 72), '6|EGGS', '#8a4b1c', 24); p.ball(76, 50, 11, '#ffffff', 15); p.ball(76, 54, 5, '#ffb31a')
    elif name == 'Ice cream':
        p = new('#ff9cc0'); p.ball(34, 66, 17, '#fff6e6'); p.ball(66, 66, 17, '#7a4527'); p.ball(50, 54, 18, '#ffc3d7'); p.poly([(22, 74), (78, 74), (50, 100)], '#e0a45a'); p.say((4, 4, 96, 36), 'ICE CREAM', '#ffffff', 22, line=('#b83a6c', 1.3))
    elif name == 'Pizza':
        p = new('#1f7a4a'); p.ball(50, 62, 34, '#d99848'); p.ball(50, 62, 29, '#f4c24a')
        for x, y in ((38, 52), (62, 50), (50, 66), (34, 72), (66, 74), (52, 84)): p.ball(x, y, 6, '#c5352c')
        p.box(0, 0, 100, 24, '#c5352c'); p.say((6, 2, 94, 23), 'PIZZA', '#ffffff', 20)
    elif name == 'Fish fingers':
        p = new('#1d63b8'); p.ball(46, 70, 26, '#ffb03a', 13); p.poly([(66, 70), (88, 56), (88, 84)], '#ffb03a'); p.ball(32, 66, 3, '#1c2420'); p.arc(24, 72, 6, 300, 60, '#1c2420', 1.4); p.say((4, 6, 96, 48), 'FISH|FINGERS', '#ffffff', 23)
    elif name == 'Peas':
        p = new('#2f9e44')
        for i in range(9): p.ball(16 + (i % 5) * 17, 64 + (i // 5) * 16 + (i % 2) * 4, 9.5, '#8be05a'); p.ball(13 + (i % 5) * 17, 61 + (i // 5) * 16 + (i % 2) * 4, 3, '#d3ffb5')
        p.say((6, 8, 94, 48), 'PEAS', '#ffffff', 32, line=('#17592a', 1.6))
    elif name == 'Cereal':
        p = new('#7a35b8'); p.star(50, 60, 40, '#9b57d8', 14, 0.86); p.ball(50, 74, 32, '#ffffff', 16); p.ball(50, 72, 28, '#fff3d6', 11)
        for x, y, c in ((36, 70, '#ff6b5e'), (48, 74, '#ffc93c'), (60, 69, '#4dc3ff'), (54, 66, '#8be05a'), (42, 64, '#ffc93c'), (66, 74, '#ff6b5e')): p.ball(x, y, 5, c); p.ball(x, y, 1.8, '#fff3d6')
        p.say((4, 6, 96, 44), 'HOOP|LOOPS', '#ffe23a', 24, line=('#3e1266', 1.6))
    elif name == 'Coffee':
        p = new('#4a2a18'); p.box(10, 12, 90, 44, '#e7c79a', 4); p.say((14, 14, 86, 42), 'COFFEE', '#4a2a18', 20)
        for x, y in ((34, 66), (62, 62), (50, 82)): p.ball(x, y, 11, '#8a5330', 8); p.line([(x - 9, y + 2), (x, y - 1), (x + 9, y - 2)], '#33190c', 2)
    elif name == 'Jam':
        p = new('#ffffff'); p.d.rectangle(p.s(0, 0, 100, 100), fill='#fff8ec')
        for i in range(10): p.box(i * 10, 0, i * 10 + 5, 14, '#d62840'); p.box(i * 10, 86, i * 10 + 5, 100, '#d62840')
        p.say((8, 18, 92, 48), 'JAM', '#b31531', 30); p.ball(38, 66, 11, '#d62840'); p.ball(60, 68, 11, '#d62840'); p.line([(38, 58), (50, 48), (60, 58)], '#3b9b43', 2)
    elif name == 'Pancake mix':
        p = new('#ffcf3f'); 
        for i in range(4): p.ball(50, 84 - i * 7, 30, '#c98236', 9); p.ball(50, 82 - i * 7, 30, '#f2bd6b', 8)
        p.box(43, 52, 57, 60, '#fff3a8', 1); p.say((4, 6, 96, 48), 'PANCAKE|MIX', '#c23b22', 22, line=('#ffffff', 1.2))
    elif name == 'Crisps':
        p = new('#e33a2c'); p.poly([(0, 30), (100, 14), (100, 54), (0, 70)], '#ffd23c'); p.say((4, 24, 96, 60), 'CRISPS', '#a81a10', 24)
        for x, y in ((30, 82), (54, 86), (74, 78)): p.ball(x, y, 12, '#ffdf7a', 7); p.arc(x, y + 6, 10, 200, 340, '#e2a92e', 1.2)
    elif name == 'Popcorn':
        p = new('#ffffff')
        for i in range(5): p.box(i * 20, 0, i * 20 + 10, 100, '#e33a2c')
        p.ball(50, 48, 36, '#ffd23c', 20); p.say((18, 36, 82, 60), 'POPCORN', '#a81a10', 16)
    elif name == 'Cookies':
        p = new('#2a6fc2'); p.ball(50, 68, 26, '#c98a4a')
        for x, y in ((42, 58), (60, 62), (46, 78), (62, 80), (34, 70), (52, 68)): p.ball(x, y, 3.6, '#4a2a18')
        p.say((4, 6, 96, 38), 'COOKIES', '#ffffff', 22)
    elif name == 'Gummy bears':
        p = new('#19b3a6')
        for x, c in ((24, '#ff5b5b'), (50, '#ffd23c'), (76, '#a6e04a')): p.ball(x, 76, 9, c, 11); p.ball(x, 60, 7.5, c); p.ball(x - 6, 54, 3, c); p.ball(x + 6, 54, 3, c); p.ball(x - 8, 72, 3.4, c); p.ball(x + 8, 72, 3.4, c); p.ball(x - 5, 87, 4, c); p.ball(x + 5, 87, 4, c)
        p.say((4, 6, 96, 46), 'GUMMY|BEARS', '#ffffff', 21, line=('#0b625b', 1.3))
    elif name == 'Tomato soup':
        p = new('#ffffff'); p.box(0, 0, 100, 50, '#cf2a2a'); p.say((4, 6, 96, 46), 'TOMATO|SOUP', '#ffffff', 20); p.ball(50, 74, 18, '#e33a2c', 15); p.star(50, 61, 8, '#3b9b43', 5, 0.4)
    elif name == 'Beans':
        p = new('#1aa3a3'); p.say((6, 8, 94, 46), 'BEANS', '#ffffff', 28); 
        for x, y in ((24, 66), (48, 62), (72, 68), (36, 82), (60, 84)): p.ball(x, y, 11, '#e07a2c', 7); p.ball(x - 3, y - 2, 3.4, '#f5a55e', 2)
    elif name == 'Tuna':
        p = new('#ffd23c'); p.box(0, 26, 100, 74, '#1d4f91'); p.ball(30, 50, 16, '#a9c6e8', 8); p.poly([(42, 50), (54, 41), (54, 59)], '#a9c6e8'); p.ball(22, 48, 2, INK); p.say((54, 34, 97, 66), 'TUNA', '#ffffff', 18)
    elif name == 'Sweetcorn':
        p = new('#ffd83c'); p.box(0, 0, 100, 40, '#2f8f3c'); p.say((3, 5, 97, 36), 'SWEET|CORN', '#ffe23a', 18)
        for i in range(20): p.ball(20 + (i % 5) * 15, 52 + (i // 5) * 12, 6.4, '#f2b010'); p.ball(18.5 + (i % 5) * 15, 50.5 + (i // 5) * 12, 2, '#fff2a8')
    elif name == 'Spaghetti':
        p = new('#1b5fae'); p.box(16, 0, 84, 100, '#f0cf7a')
        for i in range(17): p.line([(18 + i * 4, 0), (18 + i * 4, 100)], '#dcb257', 0.8)
        p.box(0, 30, 100, 66, '#1b5fae'); p.say((3, 32, 97, 64), 'SPAGHETTI', '#ffffff', 18)
    elif name == 'Ketchup':
        p = new('#ffffff'); p.ball(50, 66, 22, '#d92b1f', 18); p.star(50, 50, 9, '#3b9b43', 5, 0.4); p.say((3, 8, 97, 36), 'KETCHUP', '#c0190f', 20)
    elif name == 'Hot sauce':
        p = new('#ffb21a'); p.poly([(50, 40), (72, 66), (64, 92), (36, 92), (28, 66), (40, 62)], '#e33a2c'); p.poly([(50, 60), (60, 76), (54, 90), (44, 90), (40, 76)], '#ffe23a'); p.say((3, 5, 97, 38), 'HOT|SAUCE', '#7d1208', 20)
    elif name == 'Rice':
        p = new('#f7f3e6'); p.box(0, 0, 100, 46, '#c23b22'); p.say((8, 6, 92, 42), 'RICE', '#ffffff', 30); p.poly([(24, 68), (76, 68), (66, 90), (34, 90)], '#2a6fc2'); p.ball(50, 68, 24, '#ffffff', 11)
    elif name == 'Bread':
        p = new('#f4d79c'); p.box(0, 28, 100, 72, '#e07a2c'); p.say((6, 32, 94, 68), 'BREAD', '#ffffff', 24)
    elif name == 'Toilet paper':
        p = new('#e4f1fb'); p.ball(18, 20, 12, '#ffffff', 8); p.ball(82, 82, 14, '#ffffff', 9); p.box(6, 30, 94, 70, '#4f9fe0', 6); p.say((10, 33, 90, 67), 'SOFT|ROLL', '#ffffff', 19)
    elif name == 'Detergent':
        p = new('#ff7a1a'); p.star(50, 52, 44, '#ffe23a', 16, 0.82); p.ball(50, 52, 30, '#1d63b8'); p.say((24, 36, 76, 68), 'WASH', '#ffffff', 20); bubbles(p, '#ffffff', 2, 98, 12, 4)
    elif name == 'Washing-up liquid':
        p = new('#ffffff'); p.box(0, 0, 100, 40, '#27a567'); p.say((6, 6, 94, 36), 'DISHES', '#ffffff', 22); p.ball(50, 72, 20, '#bfe9f7'); p.ball(43, 65, 5, '#ffffff'); p.ball(76, 58, 7, '#bfe9f7'); p.ball(26, 88, 6, '#bfe9f7')
    elif name == 'Light bulbs':
        p = new('#2b2f55'); p.star(50, 44, 34, '#4a4f86', 10, 0.6); p.ball(50, 42, 20, '#ffe23a'); p.box(42, 58, 58, 72, '#c3c9d4', 2); p.say((6, 76, 94, 97), 'BULBS', '#ffffff', 17)
    elif name == 'Dog food':
        p = new('#c9402e'); p.ball(50, 66, 24, '#c98a4a', 22); p.ball(27, 60, 9, '#7a4527', 16); p.ball(73, 60, 9, '#7a4527', 16); p.ball(41, 60, 3.4, INK); p.ball(59, 60, 3.4, INK); p.ball(50, 74, 7, INK, 5); p.say((4, 5, 96, 40), 'DOG|FOOD', '#ffffff', 20)
    elif name == 'Cat food':
        p = new('#7b4fc0'); p.poly([(28, 66), (30, 38), (48, 54)], '#f2a24a'); p.poly([(72, 66), (70, 38), (52, 54)], '#f2a24a'); p.ball(50, 68, 23, '#f2a24a', 20); p.ball(41, 65, 3.4, INK); p.ball(59, 65, 3.4, INK); p.poly([(46, 72), (54, 72), (50, 77)], '#d6506a')
        for s in (-1, 1):
            for k in (-3, 2): p.line([(50 + s * 10, 75 + k), (50 + s * 30, 73 + k * 2)], '#ffffff', 1)
        p.say((4, 4, 96, 38), 'CAT|FOOD', '#ffffff', 19)
    elif name == 'Football':  # its pattern is in the model: a badge for the box it's in
        p = new('#ffffff')
    else: return None
    return p.im.resize((256, 256), Image.LANCZOS)


PRINTED = ['Cola', 'Orange juice', 'Water', 'Lemonade', 'Milk', 'Cheese', 'Yoghurt', 'Eggs', 'Ice cream', 'Pizza', 'Fish fingers', 'Peas', 'Cereal', 'Coffee', 'Jam', 'Pancake mix', 'Crisps', 'Popcorn', 'Cookies', 'Gummy bears',
           'Tomato soup', 'Beans', 'Tuna', 'Sweetcorn', 'Spaghetti', 'Ketchup', 'Hot sauce', 'Rice', 'Bread', 'Toilet paper', 'Detergent', 'Washing-up liquid', 'Light bulbs', 'Dog food', 'Cat food']
ACROSS = 6  # labels in a row; the last cell of the last row is white, for whatever has its colour in its corners


def cell(i): return (i % ACROSS / ACROSS, 1 - (i // ACROSS + 1) / ACROSS, 1 / ACROSS)


def goods():
    sheet = Image.new('RGB', (256 * ACROSS, 256 * ACROSS), '#ffffff')
    assert len(PRINTED) < ACROSS * ACROSS
    for i, n in enumerate(PRINTED): sheet.paste(label(n), (i % ACROSS * 256, i // ACROSS * 256))
    sheet.save(os.path.join(OUT, 'Goods.png'), optimize=True)


# ---------------------------------------------------------------- signs

TINT = {'Fruit': '#4c9a2f', 'Drinks': '#d2452c', 'Dairy': '#3a7fd0', 'Frozen': '#2aa7c9', 'Breakfast': '#e08a1e', 'Snacks': '#c23b6b', 'Tins': '#5f6f82', 'Pasta': '#b5822a', 'Bakery': '#a5632e', 'Household': '#4b63b5', 'Toys': '#8a45b8', 'Pets': '#2f8f7a'}


def signs():
    """Two across, six down: what hangs over the aisles. Below: 1 to 5, and an arrow, a tick and a cart."""
    im = Image.new('RGB', (1024, 1024), DARK); d = ImageDraw.Draw(im)
    for i, n in enumerate(DEPARTMENTS):
        x, y = i % 2 * 512, i // 2 * 128
        d.rectangle((x, y, x + 511, y + 127), fill=TINT[n]); words(d, (x + 20, y + 10, x + 492, y + 118), n.upper(), '#ffffff', size=74)
    for i in range(5):
        x = i * 128; d.rectangle((x, 768, x + 127, 1023), fill=YELLOW); words(d, (x + 8, 790, x + 120, 1000), str(i + 1), INK, size=170)
    x = 640; d.rectangle((x, 768, 1023, 1023), fill='#000000')
    d.polygon([(x + 64, 990), (x + 8, 900), (x + 44, 900), (x + 44, 790), (x + 84, 790), (x + 84, 900), (x + 120, 900)], fill='#ffffff')
    d.line([(776, 906), (816, 950), (888, 846)], fill='#ffffff', width=22, joint='curve')
    im.save(os.path.join(OUT, 'Signs.png'), optimize=True)


def posters():
    """Four long banners, and four posters under them."""
    im = Image.new('RGB', (1024, 1024), GREEN); d = ImageDraw.Draw(im)
    d.rectangle((0, 0, 1023, 127), fill=GREEN); d.rectangle((0, 112, 1023, 127), fill=YELLOW); words(d, (40, 6, 984, 108), 'ARENA MART', CREAM, size=92)
    d.rectangle((0, 128, 1023, 255), fill='#4c9a2f'); words(d, (30, 138, 994, 246), 'FRESH FRUIT', CREAM, size=84)
    d.rectangle((0, 256, 1023, 383), fill='#d2452c'); words(d, (30, 266, 994, 374), 'ICE COLD DRINKS', CREAM, size=84)
    d.rectangle((0, 384, 511, 511), fill='#2aa7c9'); words(d, (20, 394, 492, 502), 'FROZEN', '#ffffff', size=84)
    d.rectangle((512, 384, 1023, 511), fill='#3a7fd0'); words(d, (532, 394, 1004, 502), 'DAIRY', '#ffffff', size=84)
    p = Pen('#ffc93c'); p.star(50, 40, 44, '#d2452c', 18, 0.84); p.say((14, 22, 86, 58), '2 FOR 1', '#ffffff', 24); p.say((6, 80, 94, 97), 'ON EVERYTHING ROUND', INK, 9, BOLD); im.paste(p.im.resize((256, 512), Image.LANCZOS), (0, 512))
    p = Pen('#f6f1e2'); p.arc(50, 42, 30, 0, 360, '#d2452c', 6); p.line([(30, 30), (36, 30), (44, 52), (66, 52)], INK, 3); p.poly([(38, 34), (70, 34), (66, 48), (43, 48)], '#7d8790'); p.ball(47, 57, 3, INK); p.ball(63, 57, 3, INK); p.line([(30, 21), (71, 63)], '#d2452c', 6)
    p.say((6, 78, 94, 97), 'NO RIDING|THE CARTS', INK, 10); im.paste(p.im.resize((256, 512), Image.LANCZOS), (256, 512))
    p = Pen('#2f7fd8'); p.ball(50, 44, 30, '#ffffff', 22); p.ball(50, 46, 26, '#ffe23a', 17); p.say((20, 34, 80, 56), 'BANANAS', '#1c2420', 14); p.say((6, 76, 94, 97), 'STILL|YELLOW', '#ffffff', 10); im.paste(p.im.resize((256, 512), Image.LANCZOS), (512, 512))
    p = Pen('#d2452c'); p.say((8, 10, 92, 44), 'SALE', '#ffffff', 34); p.say((8, 44, 92, 72), 'EVERYTHING|MUST GO|IN THE CART', '#ffe23a', 9); p.box(20, 80, 80, 92, '#ffffff', 5); p.say((22, 81, 78, 91), 'TODAY ONLY', '#d2452c', 7); im.paste(p.im.resize((256, 512), Image.LANCZOS), (768, 512))
    im.save(os.path.join(OUT, 'Posters.png'), optimize=True)


if __name__ == '__main__':
    for n in sys.argv[1:] or ('vinyl', 'goods', 'signs', 'posters'): globals()[n]()
