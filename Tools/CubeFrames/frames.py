"""What Cube Rage writes over its picture, without Unity: the game's own HUD code at a few moments.

    python3 frames.py                    all of them, to Art/CubeRage/work/hud
    python3 frames.py threat ready       only those (the names are in Frames.cs)
    ... --size 1440x1080                 on another screen

Needs the .NET 8 SDK, numpy and Pillow. Behind it is what Art/CubeRage/look.py made of build, threat and free with -wide, or else plain grey.
Unity slants the heavy lettering, and draws the game's own score between the two plates: neither is here."""
import argparse, base64, json, os, subprocess
from concurrent.futures import ProcessPoolExecutor
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageOps

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '..', '..'); WORK = os.path.join(ROOT, 'Art', 'CubeRage', 'work'); TO = os.path.join(WORK, 'hud')
BEHIND = {'smash': 'free', 'free': 'free', 'hold': 'free', 'pad': 'free', 'threat': 'threat', 'braced': 'threat', 'numb': 'threat'}


def tinted(im, c):
    a = np.asarray(im, np.float32) * np.array([max(0, min(1, v)) for v in c], np.float32)
    return Image.fromarray(a.astype(np.uint8), 'RGBA')


def draw(job):
    name, W, H = job
    behind = os.path.join(WORK, BEHIND.get(name, 'build') + '0.png')
    im = ImageOps.fit(Image.open(behind).convert('RGBA'), (W, H)) if os.path.exists(behind) else Image.new('RGBA', (W, H), (90, 90, 96, 255))
    pictures = [Image.frombytes('RGBA', (p['w'], p['h']), base64.b64decode(p['px'])).transpose(Image.FLIP_TOP_BOTTOM) for p in json.load(open(os.path.join(TO, 'pictures.json')))]
    for q in json.load(open(os.path.join(TO, name + '.json'))):
        m, (x, y, w, h) = q['m'], q['r']; k = m[0]; x, y, w, h = x * k + m[4], y * k + m[5], w * k, h * k
        if 't' in q:
            x0, y0, x1, y1 = round(x), round(y), round(x + w), round(y + h)
            if x1 <= x0 or y1 <= y0: continue
            t = pictures[q['t']]; px, py, pw, ph = q['p']
            layer = tinted(t.resize((x1 - x0, y1 - y0), Image.BILINEAR, box=(max(0, px * t.width), max(0, (1 - py - ph) * t.height), min(t.width, (px + pw) * t.width), min(t.height, (1 - py) * t.height)), reducing_gap=2), q['c'])
        else:
            f = ImageFont.truetype(os.path.join(ROOT, 'Assets', 'Resources', 'Fonts', q['font'] + '.ttf'), max(1, round(q['size'] * k)))
            col, row = q['align'] % 3, q['align'] // 3; up, down = q['up'] * q['size'] * k, q['down'] * q['size'] * k
            layer = Image.new('RGBA', im.size); x0 = y0 = 0
            ImageDraw.Draw(layer).text((x + (w - f.getlength(q['text'])) * col / 2, y + (h - up - down) * row / 2 + up), q['text'], font=f, fill=tuple(round(max(0, min(1, v)) * 255) for v in q['c']), anchor='ls')
        cut = (max(0, -x0), max(0, -y0)); layer = layer.crop((cut[0], cut[1], min(layer.width, W - x0), min(layer.height, H - y0)))
        if layer.width > 0 and layer.height > 0: im.alpha_composite(layer, (x0 + cut[0], y0 + cut[1]))
    im.convert('RGB').save(os.path.join(TO, name + '.png'))


if __name__ == '__main__':
    a = argparse.ArgumentParser(); a.add_argument('names', nargs='*'); a.add_argument('--size', default='1920x1080'); a = a.parse_args()
    W, H = map(int, a.size.split('x')); os.makedirs(TO, exist_ok=True)
    for f in os.listdir(TO):
        if f.endswith('.json'): os.remove(os.path.join(TO, f))
    subprocess.run(['dotnet', 'run', '--project', HERE, '--', os.path.abspath(TO), str(W), str(H)] + a.names, check=True)
    names = [f[:-5] for f in sorted(os.listdir(TO)) if f.endswith('.json') and f != 'pictures.json']
    with ProcessPoolExecutor() as many: list(many.map(draw, [(n, W, H) for n in names]))
