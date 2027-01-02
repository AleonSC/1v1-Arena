#!/usr/bin/env python3
"""Draws Assets/Resources/HardShoulder/Neon.png, the signs over the street in the rain, and cuts the font of the subtitles down to what they say.
python3 Art/HardShoulder/neon.py  Needs pillow, numpy, scipy and fonttools.

Neon.png: five signs by two, 204 x 512 each and 73 to a metre; red is the tubes, green the light round them, blue the frame. In the order of
ShoulderStreet.Signs. The lettering is Noto Sans TC (SIL Open Font License)."""
import pathlib, re, subprocess
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy.ndimage import gaussian_filter, binary_erosion
here = pathlib.Path(__file__).resolve().parent; root = here.parent.parent; font = root / 'Art/HardShoulder/source/fonts/NotoSansTC-Black.ttf'
WORDS = '大酒店 夜總會 麻雀 海鮮 金龍 電器 大押 茶餐廳 桑拿 酒樓'.split(); M = 73
def face(size):
    f = ImageFont.truetype(str(font), size)
    try: f.set_variation_by_axes([700])
    except OSError: pass
    return f
out = np.zeros((1024, 1024, 3), 'f'); f = face(int(1.9 * M))
for i, w in enumerate(WORDS):
    im, fr = Image.new('L', (204, 512)), Image.new('L', (204, 512)); d, e = ImageDraw.Draw(im), ImageDraw.Draw(fr); high = int(len(w) * 2.3 * M)
    for k, c in enumerate(w): d.text((102, 6 + (k + .5) * 2.3 * M), c, font=f, fill=255, anchor='mm')
    e.rounded_rectangle((16, 12, 187, high - 2), 10, outline=255, width=6)
    a, b = np.asarray(im) / 255, np.asarray(fr) / 255
    tubes = np.clip(a - .55 * gaussian_filter(a, 4) ** 3, 0, 1); halo = gaussian_filter(a, 9) * .8 + gaussian_filter(b, 9) * .7
    x, y = i % 5 * 204, i // 5 * 512; out[y:y + 512, x:x + 204] = np.stack([tubes, np.clip(halo, 0, 1), b], 2)
    out[y + high + 4:y + 512, x:x + 204] = 0
to = root / 'Assets/Resources/HardShoulder/Neon.png'; Image.fromarray((out * 255).astype('u1')).save(to, optimize=True); print(to, to.stat().st_size // 1024, 'KB')
said = ''.join(sorted(set(''.join(re.findall(r'[\u3000-\u9fff\uff00-\uffef]+', (root / 'Assets/Scripts/Scenarios/HardShoulder/ShoulderHud.cs').read_text(encoding='utf8'))) ))) if (root / 'Assets/Scripts/Scenarios/HardShoulder/ShoulderHud.cs').exists() else ''
if said:
    into = root / 'Assets/Resources/Fonts/NotoSansTC-Subtitles.ttf'; subprocess.run(['python3', '-m', 'fontTools.subset', str(font), '--text=' + said + ' !.,', f'--output-file={into}', '--layout-features='], check=True); print(into, into.stat().st_size // 1024, 'KB', said)
