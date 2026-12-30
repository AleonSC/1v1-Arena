"""python3 mapsheet.py: puts together what mapshot.py made, as pictures/maps/1-yard.jpg ... and pictures/maps/0-plans.jpg"""
import math
from hud import *
from maps import ALL, SIZE
from sites import LOOKS

INK, PALE, OUT = (12, 9, 24), '#f4efff', 'pictures/maps'


def words(im, xy, text, size, colour, anchor='lm'): put(im, xy, text, font('TiltNeon', size), colour, anchor, max(3, size // 11), INK)


def one(i, n):
    m, edge = ALL[n], LOOKS[n].EDGE; out = Image.new('RGBA', (1920, 1080 + 8 + 536), INK + (255,))
    for kind, at, size in (('over', (0, 0), (1920, 1080)), ('new', (0, 1088), (956, 536)), ('play', (964, 1088), (956, 536))): out.paste(Image.open(f'{W}/{n}-{kind}.png').resize(size, Image.LANCZOS), at)
    words(out, (36, 66), f'{i}  {m.name}', 92, edge); words(out, (24, 1088 + 500), 'new: ' + m.new, 40, edge); out.convert('RGB').save(f'{OUT}/{i}-{n}.jpg', quality=90)


def plan(i, n, w=1000):
    m, look = ALL[n], LOOKS[n]; im = Image.open(f'{W}/{n}-plan.png').convert('RGBA'); h = im.height; im = im.crop(((im.width - h) // 2, 0, (im.width + h) // 2, h)).resize((w, w), Image.LANCZOS)
    def at(x, y, z=9): k = w / 2 / math.tan(math.radians(look.PLANFOV / 2)) / (142 - z); return w / 2 + (x - SIZE / 2) * k, w / 2 - (y - SIZE / 2) * k
    x, y, z = m.start
    for who, (a, b) in enumerate(((x + .5, y + .5), (SIZE - x - .5, SIZE - y - .5))):
        px, py = at(a, b, z); smoothed(im, lambda d, o: (d.ellipse([(px - 17) * o, (py - 17) * o, (px + 17) * o, (py + 17) * o], fill=INK), d.ellipse([(px - 13) * o, (py - 13) * o, (px + 13) * o, (py + 13) * o], fill=(RED, BLUE)[who])))
    for t, a, b in m.labels: words(im, at(a + .5, b + .5), t, 27, PALE, 'mm')
    words(im, (20, 36), f'{i}  {m.name}', 50, look.EDGE); return im


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); all_ = [plan(i + 1, n) for i, n in enumerate(ALL)]; out = Image.new('RGB', (2008, 2008), INK)
    for i, p in enumerate(all_): out.paste(p.convert('RGB'), (i % 2 * 1008, i // 2 * 1008))
    out.save(f'{OUT}/0-plans.jpg', quality=90)
    for i, n in enumerate(ALL): one(i + 1, n)
