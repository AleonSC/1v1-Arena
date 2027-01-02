"""Puts what the mock-up of Split the Party was made with into the game. Needs `pip install numpy scipy pillow fonttools brotli`; README.md says more.

    python3 Art/SplitTheParty/pack.py

Split.bytes, little-endian: how many models; for each a letter count, its name, how large a step is (float), how many parts; for each part the letter
count and name of its paint (the colours are in SplitLook.cs), how many points and corners (ints), then all points (3 shorts), normals (3 sbytes) with how
much light gets there (a byte), how much of an edge it is (a byte each) and corners (ushort, or int from 65536 points on). They look along z.
Digits.bytes: 640 x 512 dots of a byte, 5 by 4 numbers from 1 to 20 for the die: how far it is to the edge of the letter, 128 at the edge.
"""
import base64, io, json, os, re, struct
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy.ndimage import distance_transform_edt
from fontTools.ttLib import TTFont
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '../..'); FROM = os.path.join(ROOT, 'Art/SplitTheParty/source'); OUT = os.path.join(ROOT, 'Assets/Resources')

# ------------------------------------------------------------------ models
text = open(os.path.join(FROM, 'models.js')).read(); models = json.loads(re.search(r'\{.*\}', text, re.S).group(0)); out = io.BytesIO(); out.write(struct.pack('<i', len(models))); word = lambda s: struct.pack('<B', len(s)) + s.encode('ascii')
for name, m in models.items():
    raw = base64.b64decode(m['data']); at = 0; out.write(word(name) + struct.pack('<fi', m['size'], len(m['parts'])))
    for paint, n, k, big in m['parts']:
        pad = lambda a: a + (4 - a % 4) % 4
        p = np.frombuffer(raw, '<i2', n * 3, at).reshape(-1, 3).copy(); at = pad(at + n * 6); q = np.frombuffer(raw, 'i1', n * 4, at).reshape(-1, 4).copy(); at += n * 4; edge = raw[at:at + n]; at = pad(at + n)
        t = np.frombuffer(raw, '<u4' if big else '<u2', k, at).reshape(-1, 3); at = pad(at + k * (4 if big else 2))
        # three.js counts z the other way, and they should look along it: mirroring x does both
        p[:, 0] *= -1; q[:, 0] = -np.maximum(q[:, 0], -127); t = t[:, ::-1]
        out.write(word(paint) + struct.pack('<ii', n, k) + p.tobytes() + q.tobytes() + edge + t.astype('<u4' if n >= 65536 else '<u2').tobytes())
open(os.path.join(OUT, 'SplitTheParty/Split.bytes'), 'wb').write(out.getvalue()); print('Split.bytes', len(out.getvalue()) // 1024, 'KB')

# ------------------------------------------------------------------ letters
for a, b in (('grenze-latin-500-normal', 'Grenze-Medium'), ('grenze-latin-700-normal', 'Grenze-Bold'), ('grenze-gotisch-latin-700-normal', 'GrenzeGotisch-Bold')):
    f = TTFont(os.path.join(FROM, 'fonts', a + '.woff2')); f.flavor = None; f.save(os.path.join(OUT, 'Fonts', b + '.ttf')); print(b, len(f.getBestCmap()), 'letters', [c for c in '−’“”…·é×' if ord(c) not in f.getBestCmap()])

# ------------------------------------------------------------------ the die's numbers
BIG = 4; im = Image.new('L', (640 * BIG, 512 * BIG)); d = ImageDraw.Draw(im); font = ImageFont.truetype(os.path.join(OUT, 'Fonts/Grenze-Bold.ttf'), 52 * BIG)
for i in range(20):
    x, y = (i % 5 * 128 + 64) * BIG, (i // 5 * 128 + 75) * BIG; d.text((x, y), str(i + 1), 255, font, 'mm')
    if i in (5, 8): d.rectangle((x - 12 * BIG, y + 22 * BIG, x + 12 * BIG, y + 26 * BIG), 255)
a = np.asarray(im) > 127; far = (distance_transform_edt(a) - distance_transform_edt(~a)) / BIG; small = far.reshape(512, BIG, 640, BIG).mean((1, 3))
np.clip(128 + small * 16, 0, 255).astype(np.uint8)[::-1].tofile(os.path.join(OUT, 'SplitTheParty/Digits.bytes')) # the first row is the lowest
