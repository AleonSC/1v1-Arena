#!/usr/bin/env python3
"""Packs the models and textures of Last Two Standing into Assets/Resources/LastTwoStanding. Run from anywhere: python3 Art/LastTwoStanding/pack.py

They were made for the mockup (Art/LastTwoStanding/source: make_models.py, make_textures.py), and are read from its art_data.js. The medkit
is made here. In Models.bytes, all of it little-endian and right-handed (z towards you, as in the mockup: StandingLook turns it round):
  the 6 joints of the soldiers' left side (3 floats each): shoulder, elbow, wrist, hip, knee, ankle
  how many models, and for each: a byte with the length of its name, the name; corners, indices, metres per step (int, int, float);
  how many bones a corner hangs on (int: 0, or 2 for the soldiers); how many materials (int), and for each its number in Mats, its first
  index and how many (int x 3); places (int16 x 3), normals (int8 x 3), colours (byte x 3), uv (float x 2),
  bones and weights (byte x 2 each, only the soldiers); indices (int each)
Needs numpy and Pillow.
"""
import base64, io, json, math, pathlib, re, struct
import numpy as np
from PIL import Image

here = pathlib.Path(__file__).resolve().parent
root = here.parent.parent
to = root / 'Assets' / 'Resources' / 'Standing'
Mats = 'brick plaster concrete metal wood cloth bus barrier skin'.split()
Joints = 'LU LF LH LT LS LB'.split()

text = (root / 'Art/LastTwoStanding/source/art_data.js').read_text()
art = json.loads(text[text.index('{'):text.rindex('}') + 1])
raw = lambda name: base64.b64decode(art[name].split(',', 1)[1])
info, data = art['models.json'], raw('models.bin')
if isinstance(info, str):
    info = json.loads(raw('models.json'))
joints = info['joints']


def grip(P, N, bones):
    """Closes the open hands: the fingers bend round towards the palm."""
    K, R, most = .088, .026, 2.1
    for s, bone in ((-1, 5), (1, 8)):
        which = bones[:, 0] == bone
        flip = np.array([-s, 1, 1])
        w, f = np.array(joints['LH']) * flip, np.array(joints['LF']) * flip
        d = (w - f) / np.linalg.norm(w - f)
        u = np.array([-s, 0, 0.]); u = u - d * u.dot(d); u /= np.linalg.norm(u)
        p = P[which] - w
        t, v = p @ d, p @ u
        go = t >= K
        a = np.minimum(most, (t - K) / R); rest = t - K - a * R; c, n = np.cos(a), np.sin(a)
        T, U = K + n * (R - v) + c * rest, R - (R - v) * c + n * rest
        P[which] += np.where(go[:, None], d * (T - t)[:, None] + u * (U - v)[:, None], 0)
        q = N[which]
        nt, nu = q @ d, q @ u
        N[which] += np.where(go[:, None], d * (c * nt - n * nu - nt)[:, None] + u * (n * nt + c * nu - nu)[:, None], 0)


def medkit():
    """A canvas bag with a cross on it, as wide as a hand is long. It faces -z, away from whoever holds it."""
    P, N, C, U, X = [], [], [], [], []

    def box(lo, hi, colour, soft=.0):
        lo, hi = np.array(lo, float), np.array(hi, float)
        mid, half = (lo + hi) / 2, (hi - lo) / 2
        k = 7 if soft else 2
        for ax in range(3):
            for sg in (-1, 1):
                b, c = (ax + 1) % 3, (ax + 2) % 3
                first = len(P)
                for i in range(k):
                    for j in range(k):
                        # corners are rounded off, and the sides bulge a little
                        e = np.zeros(3); e[ax] = sg; e[b] = -1 + 2 * i / (k - 1); e[c] = -1 + 2 * j / (k - 1)
                        q = e * half
                        if soft:
                            inner = np.clip(q, -(half - soft), half - soft); n = q - inner
                            n = n / (np.linalg.norm(n) or 1); q = inner + n * soft
                            q[ax] += sg * .008 * (1 - e[b] ** 2) * (1 - e[c] ** 2)
                        else:
                            n = np.zeros(3); n[ax] = sg
                        P.append(mid + q); N.append(n)
                        dirt = 1 - .25 * max(0, -e[1]) * (1 if soft else .3)
                        C.append([min(255, v * dirt) for v in colour]); U.append([(mid + q)[b], (mid + q)[c]])
                for i in range(k - 1):
                    for j in range(k - 1):
                        a = first + i * k + j
                        quad = [a, a + k, a + k + 1, a, a + k + 1, a + 1]
                        X.extend(quad if sg > 0 else quad[::-1])
    green, dark, white, red, steel = (96, 98, 62), (58, 56, 38), (232, 224, 204), (172, 34, 26), (150, 146, 136)
    box((-.135, -.09, -.05), (.135, .09, .05), green, .022)
    box((-.139, .028, -.056), (.139, .096, .054), dark, .016)  # the flap
    box((-.052, -.062, -.0615), (.052, .042, -.054), white)
    box((-.013, -.045, -.0645), (.013, .025, -.058), red); box((-.035, -.023, -.0645), (.035, .003, -.058), red)
    for x in (-.095, .095):
        box((x - .012, -.06, -.0605), (x + .012, .06, -.05), dark); box((x - .015, -.012, -.065), (x + .015, .01, -.056), steel)
    box((-.05, .092, -.008), (-.038, .118, .008), dark); box((.038, .092, -.008), (.05, .118, .008), dark); box((-.05, .112, -.01), (.05, .122, .01), dark)
    return np.array(P), np.array(N), np.array(C), np.array(U), np.array(X)


out = bytearray()
for j in Joints:
    out += struct.pack('<3f', *joints[j])
names = list(info['models'])
out += struct.pack('<i', len(names) + 1)


def write(name, P, N, C, U, X, groups, step, bones=None, weights=None):
    global out
    out += bytes([len(name)]) + name.encode()
    out += struct.pack('<iifii', len(P), len(X), step, 2 if bones is not None else 0, len(groups))
    for mat, first, many in groups:
        out += struct.pack('<iii', Mats.index(mat), first, many)
    out += np.round(P / step).clip(-32767, 32767).astype('<i2').tobytes()
    out += np.round(N / np.maximum(np.linalg.norm(N, axis=1), 1e-6)[:, None] * 127).astype('i1').tobytes()
    out += np.round(C).clip(0, 255).astype('u1').tobytes() + U.astype('<f4').tobytes()
    if bones is not None:
        out += bones.astype('u1').tobytes() + weights.astype('u1').tobytes()
    out += X.astype('<i4').tobytes()
    print(f'{name:10} {len(P):6} corners {len(X) // 3:6} triangles', ' '.join(g[0] for g in groups))


for name in names:
    e = info['models'][name]; n = e['n']
    get = lambda at, kind, many, wide: np.frombuffer(data, kind, many * wide, at).reshape(-1, wide)
    P = get(e['p'], '<i2', n, 3) / 32767 * e['s']; N = get(e['N'], 'i1', n, 3) / 127.; C = get(e['c'], 'u1', n, 3); U = get(e['u'], '<f4', n, 2)
    X = get(e['x'], '<u4' if n > 65535 else '<u2', e['i'], 1)[:, 0]
    bones = weights = None
    if 'b' in e:
        bones, weights = get(e['b'], 'u1', n, 2), get(e['w'], 'u1', n, 2)
        P, N = P.copy(), N.copy(); grip(P, N, bones)
    step = float(np.abs(P).max()) / 32767
    write(name, P, N, C, U, X, [(g if g in Mats else 'skin', a, b) for g, a, b in e['g']], step, bones, weights)
P, N, C, U, X = medkit()
write('medkit', P, N, C, U, X, [('cloth', 0, len(X))], float(np.abs(P).max()) / 32767)

to.mkdir(parents=True, exist_ok=True)
(to / 'Models.bytes').write_bytes(out)
print(len(out) // 1024, 'KB')
total = 0
for name in art:
    if not name.endswith('.webp'):
        continue
    p = to / (name[:-5] + '.jpg')
    Image.open(io.BytesIO(raw(name))).convert('RGB').save(p, quality=90, subsampling=0, optimize=True)
    total += p.stat().st_size
print('textures', total // 1024, 'KB')
