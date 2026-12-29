"""What Moonshadow writes over its picture, without Unity: the game's own HUD code at a few moments, over a picture of a village.

    python3 frames.py                    all of them, to Art/Moonshadow/work/hud
    python3 frames.py fight pick         only those (the names are in Frames.cs)
    ... --size 1440x1080                 on another screen
    ... --look <folder>                  with MoonHud.cs, MoonInk.cs and Armoury.cs from there, to compare; --to <folder> puts the pictures elsewhere

Needs the .NET 8 SDK and Pillow. What stands behind it is only a stand-in: the pictures in Mockups/Moonshadow, in the game's 216 lines."""
import argparse, base64, functools, json, os, subprocess
from concurrent.futures import ProcessPoolExecutor
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '..', '..'); FONTS = os.path.join(ROOT, 'Assets', 'Resources', 'Fonts')
a = argparse.ArgumentParser(); a.add_argument('names', nargs='*'); a.add_argument('--size', default='1920x1080'); a.add_argument('--look'); a.add_argument('--to', default=os.path.join(ROOT, 'Art', 'Moonshadow', 'work', 'hud'))
a = a.parse_args(); W, H = map(int, a.size.split('x')); os.makedirs(a.to, exist_ok=True)
for f in os.listdir(a.to) if __name__ == '__main__' else ():
    if f.endswith('.json'): os.remove(os.path.join(a.to, f))
if __name__ == '__main__': subprocess.run(['dotnet', 'run', '--project', HERE] + ([f'-p:Look={os.path.abspath(a.look)}/'] if a.look else []) + ['--', os.path.abspath(a.to), str(W), str(H)] + a.names, check=True)

PLACES = {'pick': '1-lake', 'weapon': '3-temple', 'ready': '1-lake', 'count': '2-gorge', 'sneak': '4-town', 'fight': '3-temple', 'kill': '1-lake', 'stunned': '2-gorge', 'won': '4-town', 'lost': '3-temple', 'draw': '1-lake'}
RIGHT = {'weapon'}


@functools.lru_cache(None)
def font(name, size): return ImageFont.truetype(os.path.join(FONTS, name + '.ttf'), size)


def behind(name):
    im = Image.open(os.path.join(ROOT, 'Mockups', 'Moonshadow', 'pictures', PLACES.get(name, '4-town') + '.jpg')).convert('RGB')
    x = 772 if name in RIGHT else 0; high = 380; wide = min(760, int(high * W / H))
    im = im.crop((x, 920, x + wide, 920 + high)).resize((round(216 * W / H), 216), Image.LANCZOS)
    return im.resize((W, H), Image.NEAREST).convert('RGBA')


def pictures():
    out = []
    for p in json.load(open(os.path.join(a.to, 'pictures.json'))):
        if p['px']: im = Image.frombytes('RGBA', (p['w'], p['h']), base64.b64decode(p['px'])).transpose(Image.FLIP_TOP_BOTTOM)
        else: im = Image.open(os.path.join(ROOT, 'Assets', 'Resources', p['name'] + '.png')).convert('RGBA')
        out.append(im)
    return out


def draw(name, made):
    im = behind(name)
    for q in json.load(open(os.path.join(a.to, name + '.json'))):
        m, (x, y, w, h), c = q['m'], q['r'], q['c']; k = m[0]; x, y, w, h = x * k + m[4], y * k + m[5], w * k, h * k
        tint = [round(max(0, min(1, v)) * 255) for v in c]
        if 't' in q:
            x0, y0, x1, y1 = round(x), round(y), round(x + w), round(y + h)
            if x1 <= x0 or y1 <= y0: continue
            t = made[q['t']]; px, py, pw, ph = q['p']
            if t.size == (1, 1): layer = Image.new('RGBA', (x1 - x0, y1 - y0), tuple(tint))
            else:
                box = (px * t.width, (1 - py - ph) * t.height, (px + pw) * t.width, (1 - py) * t.height)
                layer = t.resize((x1 - x0, y1 - y0), Image.NEAREST, box=box)
                layer = Image.merge('RGBA', [b.point([i * v // 255 for i in range(256)]) for b, v in zip(layer.split(), tint)])
            over = Image.new('RGBA', im.size); over.paste(layer, (x0, y0)); at = (max(0, x0), max(0, y0), min(W, x1), min(H, y1))
            if at[2] <= at[0] or at[3] <= at[1]: continue
            part = im.crop(at); part.alpha_composite(over.crop(at)); im.paste(part, at[:2])
        else:
            size = q['size'] * k; f = font(q['font'], round(size)); tall = (q['up'] + q['down']) * size; lines = [q['text']]
            if q['wrap']:
                lines = ['']
                for word in q['text'].split(' '):
                    if lines[-1] and f.getlength(lines[-1] + ' ' + word) > w: lines.append(word)
                    else: lines[-1] = (lines[-1] + ' ' + word).strip()
            col, row = q['align'] % 3, q['align'] // 3
            over = Image.new('RGBA', im.size, tuple(tint[:3]) + (0,)); pen = ImageDraw.Draw(over)
            for i, text in enumerate(lines): pen.text((x + (w - f.getlength(text)) * col / 2, y + (h - tall * len(lines)) * row / 2 + q['up'] * size + i * tall), text, font=f, fill=tuple(tint), anchor='ls')
            im.alpha_composite(over)
    im.convert('RGB').save(os.path.join(a.to, name + '.png'))


if __name__ == '__main__':
    made = pictures(); names = [f[:-5] for f in sorted(os.listdir(a.to)) if f.endswith('.json') and f != 'pictures.json']
    with ProcessPoolExecutor() as many: list(many.map(functools.partial(draw, made=made), names))
