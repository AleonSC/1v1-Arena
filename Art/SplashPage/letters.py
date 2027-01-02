"""The letters of Splash Page, as outlines cut into triangles, so that they can be drawn into the page between everything else.

    pip install fonttools mapbox_earcut numpy
    python3 letters.py

Makes Assets/Resources/SplashPage/Letters.bytes out of Dela Gothic One. The game's copy (Assets/Resources/Fonts, with its licence) has
only Latin letters; Katakana.ttf here has the rest, from the npm package @fontsource/dela-gothic-one. Another letter in a sound?
Put it in SOUNDS. y points down, 1000 to the size of the font.
"""
import os, struct
import mapbox_earcut as earcut
import numpy as np
from fontTools.pens.recordingPen import DecomposingRecordingPen
from fontTools.ttLib import TTFont

HERE = os.path.dirname(os.path.abspath(__file__))
RES = os.path.join(HERE, '..', '..', 'Assets', 'Resources')
SOUNDS = 'ドガッダバキズォンシュゴリザギパサ'
WANTED = ''.join(chr(c) for c in range(33, 127)) + SOUNDS

LATIN, KANA = TTFont(os.path.join(RES, 'Fonts', 'DelaGothicOne-Regular.ttf')), TTFont(os.path.join(HERE, 'Katakana.ttf'))


def contours(name):
    pen = DecomposingRecordingPen(glyphs); glyphs[name].draw(pen)
    out, cur = [], []
    for op, a in pen.value:
        if op == 'moveTo': cur = [a[0]]
        elif op == 'lineTo': cur.append(a[0])
        elif op == 'qCurveTo':
            a = list(a); p = cur[-1]
            for i, c in enumerate(a[:-1]):
                e = a[-1] if i == len(a) - 2 else ((c[0] + a[i + 1][0]) / 2, (c[1] + a[i + 1][1]) / 2)
                bend = abs((c[0] - p[0]) * (e[1] - p[1]) - (c[1] - p[1]) * (e[0] - p[0])) / max(1, np.hypot(e[0] - p[0], e[1] - p[1]))
                n = 1 if bend < 4 else 2 if bend < 22 else 3 if bend < 60 else 4
                for k in range(1, n + 1):
                    t = k / n; cur.append(((1 - t) ** 2 * p[0] + 2 * t * (1 - t) * c[0] + t * t * e[0], (1 - t) ** 2 * p[1] + 2 * t * (1 - t) * c[1] + t * t * e[1]))
                p = e
        elif op == 'curveTo':
            p = cur[-1]
            for k in range(1, 5):
                t = k / 4; u = 1 - t; cur.append(tuple(u ** 3 * p[i] + 3 * u * u * t * a[0][i] + 3 * u * t * t * a[1][i] + t ** 3 * a[2][i] for i in (0, 1)))
        elif op in ('closePath', 'endPath'):
            q = [cur[0]]
            for p in cur[1:]:
                if np.hypot(p[0] - q[-1][0], p[1] - q[-1][1]) > 2 * unit / 1000: q.append(p)
            if len(q) > 1 and np.hypot(q[0][0] - q[-1][0], q[0][1] - q[-1][1]) < 2 * unit / 1000: q.pop()
            if len(q) > 2: out.append(np.array(q) * [1000 / unit, -1000 / unit])
    return out


def area(p): return 0.5 * np.sum(p[:, 0] * np.roll(p[:, 1], -1) - np.roll(p[:, 0], -1) * p[:, 1])


def holds(p, q):
    inside = False
    for a, b in zip(p, np.roll(p, -1, 0)):
        if (a[1] > q[1]) != (b[1] > q[1]) and q[0] < (b[0] - a[0]) * (q[1] - a[1]) / (b[1] - a[1]) + a[0]: inside = not inside
    return inside


done = b''; count = 0
for ch in dict.fromkeys(WANTED):
    font = KANA if ord(ch) > 127 else LATIN
    names, glyphs, unit = font.getBestCmap(), font.getGlyphSet(), font['head'].unitsPerEm
    if ord(ch) not in names: print('not in the font:', ch); continue
    name = names[ord(ch)]; c = contours(name)
    if not c: continue
    # Outsides one way round, holes the other: the outline goes by that
    depth = [sum(holds(q, p[0]) for q in c if q is not p) for p in c]
    c = [p if (area(p) > 0) == (d % 2 == 0) else p[::-1] for p, d in zip(c, depth)]
    points, ends, tris = [], [], []
    order = [i for i, d in enumerate(depth) if d % 2 == 0]
    for i in order:
        rings = [c[i]] + [c[j] for j in range(len(c)) if depth[j] == depth[i] + 1 and holds(c[i], c[j][0])]
        flat = np.concatenate(rings); cuts = np.cumsum([len(r) for r in rings])
        tris += (earcut.triangulate_float64(flat, cuts.astype(np.uint32)) + len(points)).tolist()
        for r in rings: points += r.tolist(); ends.append(len(points))
    wide = font['hmtx'][name][0] * 1000 / unit
    done += struct.pack('<Hh', ord(ch), round(wide)) + struct.pack('<HHH', len(points), len(ends), len(tris)) + struct.pack(f'<{len(ends)}H', *ends)
    done += struct.pack(f'<{len(points) * 2}h', *(round(v) for p in points for v in p)) + struct.pack(f'<{len(tris)}H', *tris)
    count += 1
os.makedirs(os.path.join(RES, 'SplashPage'), exist_ok=True)
with open(os.path.join(RES, 'SplashPage', 'Letters.bytes'), 'wb') as f: f.write(struct.pack('<H', count) + done)
print(count, 'letters,', len(done) // 1024, 'KB')
