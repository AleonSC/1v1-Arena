"""The menu's picture: three layers from one eye, which Core/GameArt.cs moves a little against each other. After export.py or light.py, or a change to a shader:

    python3 menu.py            Menu0.png (the strip), Menu1.png (blue), Menu2.png (red), Menu3.png (what they sound like)
"""
from press import *
from PIL import ImageDraw, ImageFont

SIZE = 1024  # a square, 330 x 330 on the canvas of GameArt.cs, with (0, 0) in its middle
EYE, AIM, FOV = (0.22, 0.62, -3.1), (0.18, 0.96, 4.0), 55.8
RED, BLUE = (0, -1.42, 3.0, 187, 1.6), (1, 1.95, 5.0, 171, 1.6)  # whose, x, z, which way it looks: at us, for once; its nose comes up


def shot(cars, **more): return picture((SIZE, SIZE), EYE, AIM, FOV, cars, dots=7.0, brake=0, **more)


def loud(word, middle=(0, -52), wide=74, big=54):
    """A word in a star, as in StripHud.cs."""
    k = 4 * SIZE / 330; at = lambda x, y: ((x + 165) * k, (y + 165) * k); ink, any_ = (14, 8, 31, 255), np.random.RandomState(7)
    im = Image.new('RGBA', (SIZE * 4, SIZE * 4), (255, 211, 41, 0)); d = ImageDraw.Draw(im); n = 15
    def star(grow, off=0):
        any_.seed(7); out = []
        for i in range(2 * n):
            r = (0.80 + 0.18 * any_.rand() if i % 2 else 0.62 + 0.05 * any_.rand()) * wide + grow * (1.6 if i % 2 else 1); a = i * np.pi / n
            out.append(at(middle[0] + np.cos(a) * r + off, middle[1] + np.sin(a) * (r - grow) * 0.5 + np.sin(a) * grow + off))
        return out
    d.polygon(star(1.6, 2.4), fill=(14, 8, 31, 150)); d.polygon(star(1.6), fill=ink); d.polygon(star(0), fill=(255, 211, 41, 255))
    text = Image.new('RGBA', im.size, (255, 69, 59, 0)); f = ImageFont.truetype(os.path.join(MADE, '..', 'Fonts', 'Bangers-Regular.ttf'), int(big * k * 0.6))
    ImageDraw.Draw(text).text(at(middle[0], middle[1] + 0.5), word, font=f, fill=(255, 69, 59, 255), anchor='mm', stroke_width=int(2.2 * k), stroke_fill=ink)
    im.alpha_composite(text.rotate(6, Image.BICUBIC, center=at(*middle)))
    return im.resize((SIZE, SIZE), Image.LANCZOS)


if __name__ == '__main__':
    loud('VROOM!').save(os.path.join(MADE, 'Menu3.png'), optimize=True)
    # Under the cars there's a shadow and their light, but not they themselves.
    whole = shot([RED, BLUE], tree=4)
    parts_ = []
    white, black = shot([], strip=False, back=(1, 1, 1, 1)), shot([], strip=False, back=(0, 0, 0, 1))
    for name, car in (('Menu1', BLUE), ('Menu2', RED)):
        # In front of white and of black: where that makes no difference, there's the car or its line of ink.
        a, b = shot([car], strip=False, back=(1, 1, 1, 1)), shot([car], strip=False, back=(0, 0, 0, 1))
        clear = np.clip(((a - b) * (white - black)).sum(-1) / ((white - black) ** 2).sum(-1), 0, 1); solid = 1 - clear
        solid[solid < 0.03] = 0
        c = np.where(solid[..., None] > 0, (b - clear[..., None] * black) / np.maximum(solid, 0.05)[..., None], 0)
        save(os.path.join(MADE, name + '.png'), np.concatenate([c, solid[..., None]], -1)); parts_.append((c, solid[..., None]))
    empty = picture((SIZE, SIZE), EYE, AIM, FOV, [], dots=7.0, tree=4)
    save(os.path.join(MADE, 'Menu0.png'), empty)
    for c, solid in parts_: empty = empty * (1 - solid) + c * solid
    save(os.path.join(WORK, 'menu.png'), empty); save(os.path.join(WORK, 'whole.png'), whole)
