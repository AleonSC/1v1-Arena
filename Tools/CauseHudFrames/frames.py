"""What Probable Cause writes over its picture, without Unity: the game's own HUD code at every kind of moment, over a picture of the game's look.

    python3 frames.py                    all of them, to Art/ProbableCause/work/hud
    python3 frames.py driver radio       only those (the names are in Frames.cs)
    ... --size 1440x1080                 on another screen; --to <folder> puts the pictures elsewhere

Needs the .NET 8 SDK and Pillow. What stands behind it is only a stand-in (Mockups/Cause/pictures/3-noir.jpg), so names over places in the car don't
sit on what they name. The scoreboard isn't drawn; a dark box is where it goes."""
import argparse, base64, functools, json, os, re, subprocess
from concurrent.futures import ProcessPoolExecutor
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '..', '..'); FONTS = os.path.join(ROOT, 'Assets', 'Resources', 'Fonts')
a = argparse.ArgumentParser(); a.add_argument('names', nargs='*'); a.add_argument('--size', default='1920x1080'); a.add_argument('--to', default=os.path.join(ROOT, 'Art', 'ProbableCause', 'work', 'hud'))
a = a.parse_args(); W, H = map(int, a.size.split('x')); os.makedirs(a.to, exist_ok=True)
COP = set(re.findall(r'Name = "([\w-]+)", Cop = true', open(os.path.join(HERE, 'Frames.cs')).read()))


@functools.lru_cache(None)
def font(name, size): return ImageFont.truetype(os.path.join(FONTS, name + '.ttf'), size) if name else ImageFont.load_default(size)


def behind(name):
    im = Image.open(os.path.join(ROOT, 'Mockups', 'Cause', 'pictures', '3-noir.jpg')).convert('RGB')
    top = 822 if name in COP else 0; wide = min(1440, round(810 * W / H)); x = (1440 - wide) // 2
    im = im.crop((x, top, x + wide, top + 810)).resize((W, H), Image.LANCZOS)
    k = H / 1080; ImageDraw.Draw(im).rectangle((W / 2 - 310 * k, 18 * k, W / 2 + 310 * k, 82 * k), fill=(20, 18, 34))
    return im.convert('RGBA')


def blend(im, layer, x, y):
    at = (max(0, x), max(0, y), min(W, x + layer.width), min(H, y + layer.height))
    if at[2] <= at[0] or at[3] <= at[1]: return
    im.alpha_composite(layer.crop((at[0] - x, at[1] - y, at[2] - x, at[3] - y)), at[:2])


def draw(name, made):
    im = behind(name)
    for q in json.load(open(os.path.join(a.to, name + '.json'))):
        m, (x, y, w, h), c = q['m'], q['r'], q['c']; k = m[0]; x, y, w, h = x * k + m[4], y * k + m[5], w * k, h * k
        tint = tuple(round(max(0, min(1, v)) * 255) for v in c)
        if 't' in q:
            x0, y0, x1, y1 = round(x), round(y), round(x + w), round(y + h)
            if x1 <= x0 or y1 <= y0: continue
            t = made[q['t']]; px, py, pw, ph = q['p']; size = (x1 - x0, y1 - y0)
            if t.size == (1, 1): blend(im, Image.new('RGBA', size, tint), x0, y0); continue
            if pw < 0: t = t.transpose(Image.FLIP_LEFT_RIGHT); px, pw = 1 - px, -pw
            if ph < 0: t = t.transpose(Image.FLIP_TOP_BOTTOM); py, ph = 1 - py, -ph
            t = t.resize(size, Image.BILINEAR, box=(px * t.width, (1 - py - ph) * t.height, (px + pw) * t.width, (1 - py) * t.height))
            blend(im, Image.merge('RGBA', [b.point([i * v // 255 for i in range(256)]) for b, v in zip(t.split(), tint)]), x0, y0)
        else:
            size = q['size'] * k; f = font(q['font'], round(size)); tall = (q['up'] + q['down']) * size; lines = [q['text']]
            if q['wrap']:
                lines = ['']
                for word in q['text'].split(' '):
                    if lines[-1] and f.getlength(lines[-1] + ' ' + word) > w: lines.append(word)
                    else: lines[-1] = (lines[-1] + ' ' + word).strip()
            col, row = q['align'] % 3, q['align'] // 3
            over = Image.new('RGBA', im.size, tint[:3] + (0,)); pen = ImageDraw.Draw(over)
            for i, text in enumerate(lines): pen.text((x + (w - f.getlength(text)) * col / 2, y + (h - tall * len(lines)) * row / 2 + q['up'] * size + i * tall), text, font=f, fill=tint, anchor='ls')
            im.alpha_composite(over)
    im.convert('RGB').save(os.path.join(a.to, name + '.jpg'), quality=90)


if __name__ == '__main__':
    for f in os.listdir(a.to):
        if f.endswith('.json'): os.remove(os.path.join(a.to, f))
    subprocess.run(['dotnet', 'run', '--project', HERE, '--', os.path.abspath(a.to), str(W), str(H)] + a.names, check=True)
    made = [Image.frombytes('RGBA', (p['w'], p['h']), base64.b64decode(p['px'])).transpose(Image.FLIP_TOP_BOTTOM) for p in json.load(open(os.path.join(a.to, 'pictures.json')))]
    names = [f[:-5] for f in sorted(os.listdir(a.to)) if f.endswith('.json') and f != 'pictures.json']
    with ProcessPoolExecutor() as many: list(many.map(functools.partial(draw, made=made), names))
