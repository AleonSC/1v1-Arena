"""Prints the intro's title: Assets/Resources/LastTrain/Title.png, a letter at a time, and where each one is on it (in TrainIntro.cs).

    python3 title.py

LAST and TRAIN are as wide as each other, as on any bill, in the font of the headlines. TrainCut.shader puts them under the train.
"""
import os, re
import numpy as np
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '..', '..'); MADE = os.path.join(ROOT, 'Assets', 'Resources', 'LastTrain')
FILE = os.path.join(ROOT, 'Assets', 'Scripts', 'Scenarios', 'LastTrain', 'TrainIntro.cs')
INK, RED, PAPER = (31, 27, 58), (214, 50, 31), (246, 230, 189)
H = 1496; W = H * 16 // 9             # the screen it's made for
WIDE, TALL, DEEP = 0.66 * W, 0.262 * H, 0.013 * H  # a word, a letter, and how far its shadow falls
PAD = round(DEEP) + 11


def letters():
    """A picture of every letter, and where its left edge is from the word's."""
    font = ImageFont.truetype(os.path.join(ROOT, 'Assets', 'Resources', 'Fonts', 'Sancreek-Regular.ttf'), 600); s = 2
    wear = Image.open(os.path.join(MADE, 'Wear.png')); wear = np.asarray(wear.getchannel('A') if wear.mode in ('RGBA', 'LA') else wear.convert('L')).astype('f4') / 255
    wear = np.asarray(Image.fromarray(np.tile(wear, (2, 2))).resize((wear.shape[1] * 3, wear.shape[0] * 3), Image.BILINEAR))
    for word, gap in (('LAST', 26), ('TRAIN', 14)):
        boxes = [font.getbbox(c) for c in word]; k = WIDE / (sum(b[2] - b[0] for b in boxes) + gap * (len(word) - 1)); x = 0
        for i, (c, b) in enumerate(zip(word, boxes)):
            w, h = round((b[2] - b[0]) * k), round(TALL); m = Image.new('L', (b[2] - b[0], b[3] - b[1])); ImageDraw.Draw(m).text((-b[0], -b[1]), c, 255, font)
            big = np.zeros(((h + 2 * PAD) * s, (w + 2 * PAD) * s), 'f4'); big[PAD * s:(PAD + h) * s, PAD * s:(PAD + w) * s] = np.asarray(m.resize((w * s, h * s), Image.LANCZOS)) / 255
            pale = big; r = 0.0042 * H * s
            for a in np.linspace(0, 2 * np.pi, 24, endpoint=False): pale = np.maximum(pale, np.roll(big, (round(r * np.sin(a)), round(r * np.cos(a))), (0, 1)))
            behind = pale
            for j in range(1, round(DEEP) * s, 2): behind = np.maximum(behind, np.roll(pale, (j, -j), (0, 1)))
            face, pale, behind = (q.reshape(h + 2 * PAD, s, w + 2 * PAD, s).mean((1, 3)) for q in (big, pale, behind))
            ty, tx = np.random.RandomState(ord(c) + i).randint(0, 200, 2); t = np.tile(wear, (4, 4))[ty:ty + face.shape[0], tx:tx + face.shape[1]]
            face = face * np.clip(1.15 - 0.85 * t, 0, 1); rgb = np.zeros((*face.shape, 3), 'f4') + np.array(INK, 'f4')
            rgb += (np.array(PAPER) - rgb) * pale[..., None]; rgb += (np.array(RED) - rgb) * face[..., None]
            yield word, np.dstack([rgb, behind * 255]).round().astype('u1'), x; x += (b[2] - b[0] + gap) * k


if __name__ == '__main__':
    made = list(letters()); gap = 8; rows = [[q for q in made if q[0] == w] for w in ('LAST', 'TRAIN')]; tall = made[0][1].shape[0]
    width = -(-max(sum(q[1].shape[1] + gap for q in r) for r in rows) // 4) * 4; height = -(-(2 * tall + gap) // 4) * 4; sheet = np.zeros((height, width, 4), 'u1'); sheet[..., :3] = INK; lines = []
    for n, r in enumerate(rows):
        x = 0; y = n * (tall + gap)
        for _, pic, left in r:
            w = pic.shape[1]; sheet[y:y + tall, x:x + w] = pic
            lines.append(f'new Vector4({x}f, {y}f, {w}f, {(left - PAD - WIDE / 2) / H:.4f}f)'); x += w + gap
    Image.fromarray(sheet).save(os.path.join(MADE, 'Title.png'), optimize=True)
    text = f'''        /// <summary>Every letter on Title.png: its left and top edge and how wide it is there, and where its left edge belongs, from the middle of the picture and in heights of one.</summary>
        public static readonly Vector4[] Letters = {{ {', '.join(lines)} }};
        /// <summary>How large Title.png is, how tall a letter is on it with its shadow and the room round it, how much of that room is on each side, and how high the screen is that it was made for.</summary>
        public const float SheetWide = {width}f, SheetHigh = {height}f, LetterTall = {tall}f, LetterRoom = {PAD}f, MadeFor = {H}f;
'''
    with open(FILE, encoding='utf-8') as f: old = f.read()
    new = re.sub(r'(// title\.py from here\n).*?( *// to here)', lambda m: m[1] + text + m[2], old, flags=re.S)
    with open(FILE, 'w', encoding='utf-8') as f: f.write(new)
    print(width, 'x', height)
