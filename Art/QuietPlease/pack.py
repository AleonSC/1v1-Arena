#!/usr/bin/env python3
"""Packs what Quiet Please is drawn with into Assets/Resources/QuietPlease. Run from anywhere: python3 Art/QuietPlease/pack.py (needs numpy and Pillow)

The models were made for the mockup (Art/QuietPlease/source: pack.py, library.py), and are read from what that wrote (models.js).
  PageFine.png, PageBold.png  sheets of print that repeat, for everything in the library: Poe's "The Tell-Tale Heart" in Special Elite
  Words.png                   every word that a sound can be (Words below, and then plain white), each as wide as the sheet
  Models.bytes                all of it little-endian:
    for each of Things: corners, indices (int each); places (int16 x 3, millimetres), normals (int8 x 3), greys (byte), indices (uint16)
    for each of People: corners, indices, poses (int each); greys, indices; for each pose places and normals; and for each pose ten rods that
                        throw their shadow: from, to (3 floats each), how thick at either end (2 floats)
    how wide each word is for its height (float each)
"""
import base64, json, pathlib, struct
import numpy as np
from PIL import Image, ImageDraw, ImageFont

here = pathlib.Path(__file__).resolve().parent
root = here.parent.parent
out_ = root / 'Assets' / 'Resources' / 'Quiet'
Things = ['case', 'messy', 'table', 'chair', 'ladder', 'globe', 'clock', 'bust', 'cart', 'desk', 'book', 'bell', 'alarm', 'stapler', 'plane']
People = ['kid', 'her']
# In the order of Snd in QuietPlease/Sim/Match.cs, and then what the clock says at midnight
Words = ['tap', 'stomp', 'creak', 'hh', 'hh', 'gasp', 'slip', 'stamp', 'ding', 'ring', 'clack', 'fft', 'tick', 'here', 'tick', 'tock', 'jingle', 'hmm', 'shhh', 'dong']
Tell = """TRUE! nervous, very, very dreadfully nervous I had been and am; but why will you say that I am mad? The disease had sharpened my senses, not destroyed, not dulled them. Above all was the sense of hearing acute. I heard all things in the heaven and in the earth. Hearken! and observe how healthily, how calmly, I can tell you the whole story. Now, I say, there came to my ears a low, dull, quick sound, such as a watch makes when enveloped in cotton. I knew that sound well, too. It grew quicker and quicker, and louder and louder every instant. I kept quite still and said nothing. For a whole hour I did not move a muscle, and in the meantime I did not hear him lie down. He was still sitting up in the bed listening. I refrained and kept still. I scarcely breathed.""".split()
font = lambda size: ImageFont.truetype(str(root / 'Assets/Resources/Fonts/SpecialElite-Regular.ttf'), size)


def page(name, size, line, n=2048, fine=2):
    """Row after row of the story, cut off where the sheet ends."""
    N = n * fine; im = Image.new('L', (N, N), 0); d = ImageDraw.Draw(im); f = font(size * fine); rows = round(n / size); i = 0; space = f.getlength(' ')
    for r in range(rows):
        u = 0
        while u < N:
            w = Tell[i % len(Tell)]; i += 1
            d.text((u, (r + .78) * N / rows), w, font=f, fill=255, anchor='ls', stroke_width=line)
            u += f.getlength(w) + space
    im.resize((n, n), Image.LANCZOS).save(out_ / name, optimize=True)


def words():
    """Each word drawn out to the whole width of the sheet, so that it can go round and round."""
    high, wide = 128, 512; aspects = []; im = Image.new('L', (wide, high * 32), 0); f = font(184)
    for i, w in enumerate(Words):
        long = f.getlength(w + ' '); one = Image.new('L', (round(long), high * 2), 0)
        ImageDraw.Draw(one).text((f.getlength(' ') / 2, high + 44), w, font=f, fill=255, anchor='ls'); im.paste(one.resize((wide, high), Image.LANCZOS), (0, high * i)); aspects.append(long / (high * 2))
    im.paste(255, (0, high * 31, wide, high * 32)); im.save(out_ / 'Words.png', optimize=True); return aspects


raw = lambda s, t: np.frombuffer(base64.b64decode(s), t)


Turned = ['desk', 'clock', 'alarm']  # the browser's world is a mirror of Unity's, and these have something to read on them


def thing(d, mirror=False):
    """Flat sides: corners are shared only where the light falls on them the same."""
    v = raw(d['v'], '<i2').reshape(-1, 3).astype(int); c = raw(d['c'], np.uint8).astype(int)
    if mirror: v = (v * [-1, 1, 1]).reshape(-1, 3, 3)[:, [0, 2, 1]].reshape(-1, 3); c = c.reshape(-1, 3)[:, [0, 2, 1]].ravel()
    t = v.reshape(-1, 3, 3).astype(float)
    n = np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]); n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-9; n = np.repeat(np.rint(n * 127).astype(int), 3, axis=0)
    q, i = np.unique(np.c_[v, n, c], axis=0, return_inverse=True); i = i.ravel(); assert len(q) < 65536
    return struct.pack('<ii', len(q), len(i)) + q[:, :3].astype('<i2').tobytes() + q[:, 3:6].astype(np.int8).tobytes() + q[:, 6].astype(np.uint8).tobytes() + i.astype('<u2').tobytes()


def person(name, d):
    k = d['poses']; v = raw(d['v'], '<i2').reshape(k, -1, 3); n = raw(d['n'], np.int8).reshape(k, -1, 3); f = raw(d['f'], '<u2'); c = raw(d['c'], np.uint8); P = v / 1000
    o = struct.pack('<iii', v.shape[1], len(f), k) + c.tobytes() + f.astype('<u2').tobytes()
    for i in range(k): o += v[i].astype('<i2').tobytes() + n[i].tobytes()
    for i in range(k):
        for a, b, ra, rb in (kid if name == 'kid' else her)(P, i): o += struct.pack('<8f', *a, *b, ra, rb)
    return o


def kid(P, i):
    """Where the joints of somebody are, from the corners that are round them in the first pose, in which they stand up straight."""
    x, y = P[0][:, 0], P[0][:, 1]; at = lambda m: P[i][m].mean(0); band = lambda a, b: (y > a) & (y < b); o = []
    o += [(at(band(1.40, 1.47)), at(band(1.58, 1.66)), .07, .115), (at(band(.80, .95) & (abs(x) < .14)), at(band(1.18, 1.32) & (abs(x) < .14)), .14, .15)]
    for s in (-1, 1):
        u = x * s; hip, knee, foot = at(band(.62, .75) & (u > .03) & (u < .14)), at(band(.40, .48) & (u > 0)), at(band(.05, .16) & (u > 0)); arm, elbow, hand = at(band(1.25, 1.35) & (u > .13)), at(band(1.0, 1.1) & (u > .17)), at(band(.72, .84) & (u > .19))
        o += [(hip, knee, .085, .06), (knee, foot, .06, .05), (arm, elbow, .06, .05), (elbow, hand, .05, .055)]
    return o


def her(P, i):
    """The same for her: her body from the pose in which she walks, and her arms from the one in which they are stretched out."""
    W, G = P[0], P[2]; at = lambda m: P[i][m].mean(0); by = lambda p, r=.13: np.linalg.norm(G - np.array(p), axis=1) < r; mid = abs(W[:, 0]) < .2
    hips, chest = at((W[:, 1] > 1.5) & (W[:, 1] < 1.7) & mid & (W[:, 2] < .2)), at((W[:, 1] > 2.0) & (W[:, 1] < 2.15) & mid); neck = at((W[:, 1] > 2.4) & (W[:, 1] < 2.5)); head = at(W[:, 1] > 2.75)
    o = [(hips, np.array([0, .02, -.03]), .15, .56), (hips, chest, .15, .17), (chest, neck, .09, .05), (neck, head, .05, .19), (head, head + np.array([0, .14, -.06]), .18, .13)]
    for s in (-1, 1):
        arm, elbow, wrist = at(by((s * .24, 2.05, .10))), at(by((s * .44, 1.74, .68))), at(by((s * .30, 1.58, 1.33), .16)); o += [(arm, elbow, .075, .055), (elbow, wrist, .055, .05)]
    return o + [(chest, chest, .1, .1)]


if __name__ == '__main__':
    text = (root / 'Art/QuietPlease/source/models.js').read_text(); models = json.loads(text[text.index('{'):text.rindex('}') + 1])
    page('PageFine.png', 40, 1); page('PageBold.png', 56, 2); wide = words()
    o = b''.join(thing(models[k], k in Turned) for k in Things) + b''.join(person(k, models[k]) for k in People) + struct.pack(f'<{len(wide)}f', *wide)
    (out_ / 'Models.bytes').write_bytes(o)
    for f in sorted(out_.glob('*')): print(f.name, f.stat().st_size // 1024, 'KB')
