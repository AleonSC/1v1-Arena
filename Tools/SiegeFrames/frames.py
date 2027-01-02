"""What Castle Siege writes over its picture, without Unity: the game's own HUD code at a few moments of a real battle.

    python3 frames.py                    all of them, to Art/CastleSiege/work/hud
    python3 frames.py build war-pad      only those (the names are in Frames.cs)
    ... --size 1440x1080                 on another screen;  --to <folder> puts the pictures elsewhere
    dotnet run -- test                   goes through what the keys and clicks on the bar do

Needs the .NET 8 SDK and Pillow. What stands behind it, and the pictures on the buttons, are the mock-ups' own: only `build` and `war` were
taken at the moment they are shown with. The score in the middle is only a stand-in for the one of GameManager."""
import argparse, base64, functools, json, os, subprocess
from concurrent.futures import ProcessPoolExecutor
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '..', '..'); FONTS = os.path.join(ROOT, 'Assets', 'Resources', 'Fonts'); PICTURES = os.path.join(ROOT, 'Mockups', 'CastleSiege', 'pictures')
a = argparse.ArgumentParser(); a.add_argument('names', nargs='*'); a.add_argument('--size', default='1920x1080'); a.add_argument('--to', default=os.path.join(ROOT, 'Art', 'CastleSiege', 'work', 'hud'))
a = a.parse_args(); W, H = map(int, a.size.split('x')); os.makedirs(a.to, exist_ok=True)


@functools.lru_cache(None)
def font(name, size): return ImageFont.truetype(os.path.join(FONTS, name + '.ttf'), size)


def behind(name):
    im = Image.open(os.path.join(PICTURES, 'behind-' + name.split('-')[0] + '.jpg')).convert('RGB')
    k = max(W / im.width, H / im.height); im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
    x, y = (im.width - W) // 2, (im.height - H) // 2; return im.crop((x, y, x + W, y + H)).convert('RGBA')


def picture(p):
    """One that the HUD made itself, or one that it loaded."""
    if p['name'][:4] == 'Icon': return Image.open(os.path.join(PICTURES, 'icons', p['name'][4:] + '.png')).convert('RGBA')
    if p['name'].startswith('CastleSiege/'): return Image.open(os.path.join(ROOT, 'Assets', 'Resources', p['name'] + '.png')).convert('RGBA')
    return Image.frombytes('RGBA', (p['w'], p['h']), base64.b64decode(p['px'])).transpose(Image.FLIP_TOP_BOTTOM)


def score(im):
    k = H / 1080; d = ImageDraw.Draw(im); x = W / 2; d.rectangle([x - 310 * k, 18 * k, x + 310 * k, 82 * k], fill='#23203a', outline='#0f0d1c', width=round(4 * k))
    d.text((x, 50 * k), 'RED 1 - 0 BLUE', font=font('Outfit-SemiBold', round(30 * k)), fill='#ffffff', anchor='mm')


def lines(shown):
    """Text that goes on below, a line at a time (its text starts at the top)."""
    for q in shown:
        if 'text' not in q or not q['wrap']: yield q; continue
        x, y, w, h = q['r']; f = font(q['font'], 100); now = ''
        for word in q['text'].split(' ') + [None]:
            if word is not None and (not now or f.getlength(now + ' ' + word) * q['size'] / 100 <= w): now = (now + ' ' + word).strip(); continue
            yield {**q, 'text': now, 'r': [x, y, w, h]}; y += (q['up'] + q['down']) * q['size']; now = word


def draw(name):
    im = behind(name); score(im); made = []
    for p in json.load(open(os.path.join(a.to, name + '.pictures.json'))): made.append(picture(p))
    for q in lines(json.load(open(os.path.join(a.to, name + '.json')))):
        (m00, m10, m01, m11, m03, m13), (x, y, w, h), c = q['m'], q['r'], q['c']
        tint = [round(max(0, min(1, v)) * 255) for v in c]
        to = lambda u, v: (m00 * u + m01 * v + m03, m10 * u + m11 * v + m13)
        if 't' in q:
            t = made[q['t']]; px, py, pw, ph = q['p']; ends = [to(u, v) for u in (x, x + w) for v in (y, y + h)]
            x0, y0 = int(min(e[0] for e in ends)) - 1, int(min(e[1] for e in ends)) - 1; x1, y1 = int(max(e[0] for e in ends)) + 2, int(max(e[1] for e in ends)) + 2
            x0, y0, x1, y1 = max(0, x0), max(0, y0), min(W, x1), min(H, y1)
            if x1 <= x0 or y1 <= y0 or w <= 0 or h <= 0: continue
            # The part of the picture, first made as small as it is drawn: what mip maps do. Then every dot asks where in it it is.
            k = (m00 * m00 + m10 * m10) ** .5; box = (max(0, px * t.width), max(0, (1 - py - ph) * t.height), min(t.width, (px + pw) * t.width), min(t.height, (1 - py) * t.height)); tw, th = max(1, min(round(w * k * 2), t.width)), max(1, min(round(h * k * 2), t.height))
            piece = t.resize((tw, th), Image.BOX, box=box) if t.size != (1, 1) else t.resize((2, 2)); tw, th = piece.size
            d = m00 * m11 - m01 * m10; su, sv = tw / w, th / h; S = 2
            def back(X, Y): X -= m03; Y -= m13; return ((m11 * X - m01 * Y) / d - x) * su, ((m00 * Y - m10 * X) / d - y) * sv
            # Clamped at its edges, and gone beyond them.
            pad = 2; wide = Image.new('RGBA', (tw + 2 * pad, th + 2 * pad)); wide.paste(piece.resize((tw + 2 * pad, th + 2 * pad), Image.NEAREST, box=(0, 0, tw, th))); wide.paste(piece, (pad, pad))
            o, e, f = back(x0, y0), back(x0 + 1 / S, y0), back(x0, y0 + 1 / S); size = ((x1 - x0) * S, (y1 - y0) * S); A = (e[0] - o[0], f[0] - o[0], o[0] + pad, e[1] - o[1], f[1] - o[1], o[1] + pad)
            layer = wide.transform(size, Image.AFFINE, A, Image.BILINEAR); shape = ImageDraw.Draw(cut := Image.new('L', size, 0)); shape.polygon([((X - x0) * S - .5, (Y - y0) * S - .5) for X, Y in (to(x, y), to(x + w, y), to(x + w, y + h), to(x, y + h))], fill=255)
            layer.putalpha(Image.composite(layer.getchannel('A'), Image.new('L', size, 0), cut))
            layer = layer.convert('RGBa').resize((x1 - x0, y1 - y0), Image.BOX).convert('RGBA') if S > 1 else layer
            layer = Image.merge('RGBA', [b.point([i * v // 255 for i in range(256)]) for b, v in zip(layer.split(), tint)])
            part = im.crop((x0, y0, x1, y1)); part.alpha_composite(layer); im.paste(part, (x0, y0))
        else:
            size = q['size'] * m00; f = font(q['font'], round(size)); tall = (q['up'] + q['down']) * size; X, Y = to(x, y); w *= m00; h *= m11; col, row = q['align'] % 3, q['align'] // 3; long = f.getlength(q['text'])
            tx, ty = X + (w - long) * col / 2, Y + (h - tall) * row / 2 + q['up'] * size; at = (max(0, int(tx) - 8), max(0, int(ty - size * 1.2)), min(W, int(tx + long) + 8), min(H, int(ty + size * .5)))
            if at[2] <= at[0] or at[3] <= at[1]: continue
            over = Image.new('RGBA', (at[2] - at[0], at[3] - at[1]), tuple(tint[:3]) + (0,)); ImageDraw.Draw(over).text((tx - at[0], ty - at[1]), q['text'], font=f, fill=tuple(tint), anchor='ls')
            part = im.crop(at); part.alpha_composite(over); im.paste(part, at[:2])
    im.convert('RGB').save(os.path.join(a.to, name + '.png'))


if __name__ == '__main__':
    for f in os.listdir(a.to):
        if f.endswith('.json'): os.remove(os.path.join(a.to, f))
    subprocess.run(['dotnet', 'run', '--project', HERE, '--', os.path.abspath(a.to), str(W), str(H)] + a.names, check=True)
    with ProcessPoolExecutor() as many: list(many.map(draw, [f[:-5] for f in sorted(os.listdir(a.to)) if f.endswith('.json') and not f.endswith('.pictures.json')]))
