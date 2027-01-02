"""Everything in the pit that is printed: labels, headlines and warning signs, all on one picture (Resources/DumpsterDive/Print.png).
Where each one is goes into print.json, for the models. Run it with any Python that has Pillow."""
import json, math, os, random
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__))
RES = os.path.join(HERE, '..', '..', 'Assets', 'Resources')
OUT = os.path.join(RES, 'DumpsterDive')
SIZE = 2048
FAT, SEMI = os.path.join(RES, 'Fonts', 'DelaGothicOne-Regular.ttf'), os.path.join(RES, 'Fonts', 'Outfit-SemiBold.ttf')
CARD, CREAM, INK, RED, GREEN, BLUE, YELLOW, WHITE = '#b0916c', '#e6dec9', '#2a2622', '#a8392f', '#4c7a4a', '#3d5f8c', '#d9a42c', '#e4e4de'
rnd = random.Random(3)
pictures = {}


def font(size, fat=True):
    return ImageFont.truetype(FAT if fat else SEMI, size)


def picture(name, w, h, back):
    def make(draw):
        im = Image.new('RGB', (w, h), back)
        draw(ImageDraw.Draw(im), w, h, im)
        pictures[name] = im
        return draw
    return make


def words(d, x, y, text, size, col, fat=True, wide=None, spacing=2):
    """Centred on (x, y); made smaller if it would be wider than `wide`."""
    f = font(size, fat)
    while wide and d.textbbox((0, 0), text, font=f, spacing=spacing)[2] > wide and size > 8:
        size -= 1
        f = font(size, fat)
    d.multiline_text((x, y), text, font=f, fill=col, anchor='mm', align='center', spacing=spacing)


def stripes(d, box, a, b, step=24):
    x0, y0, x1, y1 = box
    d.rectangle(box, fill=a)
    for i in range(-int((y1 - y0) / step) - 2, int((x1 - x0) / step) + 2, 2):
        q = [(x0 + i * step, y1), (x0 + (i + 1) * step, y1), (x0 + (i + 1) * step + (y1 - y0), y0), (x0 + i * step + (y1 - y0), y0)]
        d.polygon([(min(x1, max(x0, x)), y) for x, y in q], fill=b)


@picture('boxFish', 300, 210, CARD)
def _(d, w, h, im):
    d.rectangle((0, h * 0.44, w, h * 0.56), fill='#c9b083')
    words(d, w / 2, 56, 'FRESH FISH', 38, '#5b4030', wide=w - 30)
    words(d, w / 2, 158, 'best before 1998', 24, '#5b4030', False)


@picture('boxUp', 300, 210, CARD)
def _(d, w, h, im):
    d.rectangle((0, h * 0.44, w, h * 0.56), fill='#c9b083')
    for x in (60, 240):
        d.polygon([(x, 24), (x - 26, 54), (x - 9, 54), (x - 9, 82), (x + 9, 82), (x + 9, 54), (x + 26, 54)], fill='#5b4030')
    words(d, w / 2, 54, 'THIS\nWAY UP', 24, '#5b4030')
    words(d, w / 2, 158, 'FRAGILE', 42, RED)


@picture('boxPlain', 300, 210, CARD)
def _(d, w, h, im):
    d.rectangle((w * 0.43, 0, w * 0.57, h), fill='#c9b083')
    d.rectangle((24, 26, 110, 74), fill=WHITE)
    for i in range(5):
        d.line((32, 36 + i * 7, 102 - rnd.randint(0, 30), 36 + i * 7), fill='#777', width=2)


@picture('pizza', 256, 256, CREAM)
def _(d, w, h, im):
    d.rectangle((8, 8, w - 8, h - 8), outline=RED, width=6)
    d.ellipse((58, 74, 198, 214), fill='#d08c3a')
    d.ellipse((70, 86, 186, 202), fill='#d9b455')
    for a, r in ((0.3, 34), (1.6, 40), (2.9, 30), (4.2, 38), (5.3, 34), (0, 0)):
        x, y = 128 + math.cos(a) * r, 144 + math.sin(a) * r
        d.ellipse((x - 13, y - 13, x + 13, y + 13), fill=RED)
    words(d, w / 2, 42, 'PIZZA', 46, RED)
    words(d, w / 2, 232, 'still warm, once', 17, '#6a5a48', False)


for name, back, word, sub, col in (('canBeans', '#3d7f86', 'BEANS', 'in more beans', CREAM), ('canTomato', '#a33a30', 'TOMATO', 'peeled', CREAM), ('canCat', '#6f5a86', 'CAT FOOD', 'with real cat hair', YELLOW)):
    @picture(name, 360, 130, back)
    def _(d, w, h, im, word=word, sub=sub, col=col):
        d.rectangle((0, 0, w, 10), fill=col); d.rectangle((0, h - 10, w, h), fill=col)
        for x in (w * 0.25, w * 0.75):
            d.ellipse((x - 76, 18, x + 76, h - 18), fill=ImageChops.multiply(im, im).getpixel((int(x), 60)))
            words(d, x, 58, word, 30, col, wide=136)
            words(d, x, 88, sub, 15, col, False)

for name, back, word, sub, ink in (('bottleBeer', '#c9b26a', 'OLD\nPUDDLE', 'flat ale', INK), ('bottlePop', '#b24c3c', 'FIZZ', 'no fizz left', CREAM)):
    @picture(name, 260, 96, back)
    def _(d, w, h, im, word=word, sub=sub, ink=ink):
        d.rectangle((0, 5, w, 9), fill=ink); d.rectangle((0, h - 9, w, h - 5), fill=ink)
        for x in (w * 0.25, w * 0.75):
            words(d, x, 40, word, 23, ink, wide=110, spacing=-4)
            words(d, x, 74, sub, 13, ink, False)

for name, back, word, sub, ink in (('jugBleach', '#2f5d8a', 'BLITZ', 'thick bleach', WHITE), ('jugSoap', '#4c7a4a', 'SUDS', 'smells of pine, mostly', CREAM)):
    @picture(name, 130, 150, back)
    def _(d, w, h, im, word=word, sub=sub, ink=ink):
        d.polygon([(0, 92), (w, 62), (w, 100), (0, 130)], fill='#d9a42c')
        words(d, w / 2, 40, word, 34, ink, wide=w - 14)
        words(d, w / 2, 136, sub, 13, ink, False, wide=w - 8)


@picture('milk', 400, 210, WHITE)
def _(d, w, h, im):
    for i in range(4):
        x = i * 100
        d.rectangle((x, 130, x + 100, h), fill=BLUE)
        d.arc((x - 8, 108, x + 58, 152), 180, 360, fill=BLUE, width=30); d.arc((x + 46, 112, x + 108, 150), 180, 360, fill=BLUE, width=30)
        if i % 2 == 0:
            words(d, x + 50, 52, 'MILK', 32, BLUE, wide=88)
            words(d, x + 50, 80, 'was fresh', 14, BLUE, False)
        else:
            d.ellipse((x + 24, 26, x + 76, 78), fill='#c9d3dc'); d.ellipse((x + 34, 36, x + 48, 52), fill=INK); d.ellipse((x + 56, 44, x + 66, 56), fill=INK)


@picture('news', 330, 250, '#d3cdbc')
def _(d, w, h, im):
    words(d, w / 2, 26, 'THE DAILY GRIME', 30, INK, wide=w - 24)
    d.line((12, 46, w - 12, 46), fill=INK, width=3)
    words(d, w / 2, 70, 'FIVE BANANAS STILL MISSING', 20, INK, wide=w - 24)
    d.rectangle((16, 92, 160, 190), fill='#8f897b')
    d.polygon([(16, 190), (62, 124), (100, 164), (128, 136), (160, 190)], fill='#5d584e')
    for c, x in enumerate((172, 250)):
        for i in range(17):
            d.line((x, 96 + i * 9, x + 60 - rnd.choice((0, 0, 6, 18)), 96 + i * 9), fill='#6b665b', width=3)
    for i in range(5):
        d.line((16, 200 + i * 9, 158 - rnd.choice((0, 14, 30)), 200 + i * 9), fill='#6b665b', width=3)


@picture('cupCoffee', 300, 100, CREAM)
def _(d, w, h, im):
    d.rectangle((0, 26, w, 76), fill='#7c5a3e')
    for x in (75, 225):
        words(d, x, 50, 'BROWN\nWATER', 17, CREAM, spacing=-3)


@picture('cupSoda', 300, 100, '#b8443a')
def _(d, w, h, im):
    for i in range(0, w, 20):
        d.rectangle((i, 0, i + 9, h), fill=CREAM)
    for x in (75, 225):
        d.ellipse((x - 34, 22, x + 34, 78), fill=BLUE); words(d, x, 50, 'SLURP', 18, WHITE)


@picture('keys', 440, 130, '#b9b5a8')
def _(d, w, h, im):
    y = 8
    for row, n in enumerate((15, 15, 14, 13, 1)):
        x = 8 + row * 4
        for i in range(n):
            k = 23 if n > 1 else 150
            x0 = x if n > 1 else 120
            if rnd.random() < 0.07:
                d.rectangle((x0, y, x0 + k - 3, y + 19), fill='#57534b')  # that one is missing
            else:
                d.rounded_rectangle((x0, y, x0 + k - 3, y + 19), 3, fill='#dcd8ca'); d.rectangle((x0 + 2, y + 17, x0 + k - 5, y + 19), fill='#918c7f')
                d.rectangle((x0 + 5, y + 5, x0 + 9, y + 9), fill='#6d685e')
            x += k
        y += 23
    for i in range(15):
        d.rounded_rectangle((370 + i % 3 * 22, 8 + i // 3 * 23, 388 + i % 3 * 22, 27 + i // 3 * 23), 3, fill='#dcd8ca')


@picture('screen', 200, 150, '#1c2524')
def _(d, w, h, im):
    d.ellipse((-20, -40, 150, 90), fill='#2c3a38')
    c = (120, 84)
    for i in range(11):
        a = i * 0.571 + rnd.random() * 0.3
        p = [c]
        for r in (22, 48, 90, 150):
            a += rnd.uniform(-0.16, 0.16)
            p.append((c[0] + math.cos(a) * r, c[1] + math.sin(a) * r))
        d.line(p, fill='#9fb0aa', width=2)
    for r in (20, 38):
        d.regular_polygon((*c, r), 8, rotation=12, outline='#6f817b')


@picture('crate', 300, 90, '#93754f')
def _(d, w, h, im):
    words(d, w / 2, 34, 'BANANA CO.', 42, '#4a3521', wide=w - 20)
    words(d, w / 2, 70, 'empty. sorry.', 18, '#4a3521', False)


@picture('cereal', 200, 280, '#c57a2b')
def _(d, w, h, im):
    words(d, w / 2, 60, 'GRIT', 62, CREAM, wide=w - 20)
    words(d, w / 2, 104, 'breakfast gravel', 20, CREAM, False)
    d.pieslice((30, 120, 170, 260), 0, 180, fill='#e4e4de')
    for i in range(26):
        x, y = rnd.uniform(46, 154), rnd.uniform(172, 194)
        d.ellipse((x - 7, y - 7, x + 7, y + 7), fill=rnd.choice(('#7d5b38', '#a77a45', '#5f4730')))


@picture('sardines', 200, 130, '#b9a24a')
def _(d, w, h, im):
    d.rounded_rectangle((6, 6, w - 6, h - 6), 20, outline=RED, width=5)
    for i in range(3):
        d.ellipse((40, 26 + i * 26, 150, 48 + i * 26), fill='#6f8792'); d.polygon([(144, 37 + i * 26), (168, 27 + i * 26), (168, 47 + i * 26)], fill='#6f8792')
    words(d, w / 2, 112, 'SARDINES', 18, RED)


# ---------------------------------------------------------------- signs

@picture('incinerator', 900, 150, '#2b2d30')
def _(d, w, h, im):
    d.rectangle((8, 8, w - 8, h - 8), outline=YELLOW, width=6)
    words(d, w / 2, h / 2 - 4, 'INCINERATOR', 92, YELLOW, wide=w - 60)


@picture('organic', 420, 150, YELLOW)
def _(d, w, h, im):
    d.rectangle((7, 7, w - 7, h - 7), outline=INK, width=6)
    words(d, w / 2, 52, 'FRUIT', 60, INK)
    words(d, w / 2, 112, 'in the tray, then the button', 26, INK, False, wide=w - 30)


@picture('deep', 380, 280, YELLOW)
def _(d, w, h, im):
    d.rectangle((8, 8, w - 8, h - 8), outline=INK, width=8)
    d.ellipse((168, 28, 212, 72), fill=INK)
    d.line((190, 70, 190, 110), fill=INK, width=18)
    d.line((190, 82, 136, 40), fill=INK, width=14); d.line((190, 82, 244, 40), fill=INK, width=14)
    d.polygon([(40, 150), (90, 118), (130, 140), (190, 104), (246, 138), (300, 116), (342, 150)], fill=INK)
    words(d, w / 2, 192, 'DEEP RUBBISH', 40, INK, wide=w - 40)
    words(d, w / 2, 240, 'no lifeguard on duty', 26, INK, False)


@picture('nodive', 300, 300, WHITE)
def _(d, w, h, im):
    d.line((90, 210, 170, 130), fill=INK, width=26); d.ellipse((176, 86, 220, 130), fill=INK); d.line((170, 130, 214, 176), fill=INK, width=18); d.line((90, 210, 62, 196), fill=INK, width=18)
    d.ellipse((24, 24, 276, 276), outline=RED, width=26)
    d.line((66, 66, 234, 234), fill=RED, width=26)


@picture('hazard', 512, 64, YELLOW)
def _(d, w, h, im):
    stripes(d, (0, 0, w, h), YELLOW, INK, 32)


@picture('burn', 240, 90, '#2b2d30')
def _(d, w, h, im):
    words(d, w / 2, h / 2 - 2, 'BURN', 58, '#e2574a')


@picture('plate', 260, 60, WHITE)
def _(d, w, h, im):
    d.rectangle((3, 3, w - 3, h - 3), outline=INK, width=4)
    words(d, w / 2, h / 2 - 2, 'P1 TT4', 40, INK)


@picture('fridge', 160, 60, '#c9cdc9')
def _(d, w, h, im):
    words(d, w / 2, h / 2, 'Brrr', 38, '#8d2f2a')


@picture('tip', 700, 160, '#4b5a4e')
def _(d, w, h, im):
    words(d, w / 2, 62, 'CITY TIP No. 5', 74, CREAM, wide=w - 40)
    words(d, w / 2, 128, 'please do not feed the gulls', 28, CREAM, False)


@picture('note', 200, 240, '#e7d98a')
def _(d, w, h, im):
    words(d, w / 2, 60, 'LOST', 50, RED)
    words(d, w / 2, 130, '5 bananas\nvery yellow\nreward: glory', 24, INK, False)


def grubby(im, seed):
    """Stains, scuffs and faded ink."""
    r = np.random.RandomState(seed)
    w, h = im.size
    a = np.asarray(im, float) / 255
    soft = lambda n: np.asarray(Image.fromarray(np.uint8(r.rand(max(2, h // n), max(2, w // n)) * 255)).resize((w, h), Image.BICUBIC), float) / 255
    stain = np.clip((soft(40) - 0.55) * 3, 0, 1)[..., None] * 0.35
    a = a * (1 - stain) + np.array([0.36, 0.29, 0.2]) * stain
    scuff = (soft(3) * soft(18) > 0.62)[..., None] * 0.35
    a = a * (1 - scuff) + 0.78 * scuff
    a *= (0.90 + 0.16 * soft(8))[..., None]
    return Image.fromarray(np.uint8(np.clip(a, 0, 1) * 255))


def main():
    sheet = Image.new('RGB', (SIZE, SIZE), '#777777')
    where, shelves, used, pad = {}, [], 0, 6  # a shelf: [how far it's full, its top, how tall]
    for n, (name, im) in enumerate(sorted(pictures.items(), key=lambda p: -p[1].size[1])):
        im = im if name in ('burn', 'incinerator', 'organic') else grubby(im, n)
        w, h = im.size
        shelf = next((q for q in shelves if q[0] + w + pad * 2 <= SIZE and h + pad * 2 <= q[2]), None)
        if shelf is None:
            shelf = [0, used, h + pad * 2]
            shelves.append(shelf)
            used += shelf[2]
        x, y = shelf[0], shelf[1]
        shelf[0] += w + pad * 2
        # A border of its own edge, so that neighbours don't shine through from afar.
        sheet.paste(im.resize((w + pad * 2, h + pad * 2)), (x, y))
        sheet.paste(im, (x + pad, y + pad))
        where[name] = [round(v, 5) for v in ((x + pad) / SIZE, 1 - (y + pad + h) / SIZE, (x + pad + w) / SIZE, 1 - (y + pad) / SIZE)]
    print('used', used, 'of', SIZE)
    tall = 1024 if used <= 1024 + pad else 2048
    if tall != SIZE:  # half as tall will do
        sheet = sheet.crop((0, 0, SIZE, tall))
        where = {k: [v[0], round(1 - (1 - v[1]) * SIZE / tall, 5), v[2], round(1 - (1 - v[3]) * SIZE / tall, 5)] for k, v in where.items()}
    os.makedirs(OUT, exist_ok=True)
    sheet.save(os.path.join(OUT, 'Print.png'), optimize=True)
    json.dump(where, open(os.path.join(HERE, 'print.json'), 'w'), indent=1, sort_keys=True)


if __name__ == '__main__':
    main()
