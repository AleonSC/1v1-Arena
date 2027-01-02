"""Builds the models of Loose Ball: Assets/Resources/LooseBall/Giants.bytes. Needs `pip install numpy scikit-image fast-simplification pillow`; README.md says more.

    python3 pack.py            all of it (a few seconds)

Giants.bytes, little-endian: how many meshes; for each a letter count, its name, points, corners, 6 floats (the box it fits in), then all points (3
ushort in that box), normals (3 sbyte and a 0), colours (4 bytes), four more numbers (ushort, 4096 is one), and corners (ushort, or int from 65536
points on). East, up, ahead. A man's colours are what he is made of (KIND in man.py), and how open it is there; his four numbers are a bone each, plus how
much it moves that point. In all else they are red, green, blue and KIND in place.py. Last comes a picture of the digits: width, height, one byte each.
"""
import os, struct, sys
import numpy as np
sys.dont_write_bytecode = True
import man, place
from PIL import Image, ImageDraw, ImageFont
HERE = os.path.dirname(os.path.abspath(__file__)); RES = os.path.join(HERE, '../../Assets/Resources')

def mesh(name, P, N, F, C, M):
    low, high = P.min(0), P.max(0); size = np.maximum(high - low, 1e-5); b = name.encode(); n = np.clip(np.round(N * 127), -127, 127).astype(np.int8)
    return b''.join([bytes([len(b)]), b, struct.pack('<ii6f', len(P), F.size, *low, *(low + size)), np.round((P - low) / size * 65535).astype('<u2').tobytes(), np.column_stack([n, np.zeros(len(n), np.int8)]).tobytes(), np.clip(C, 0, 255).astype(np.uint8).tobytes(),
                     np.clip(np.round(M * 4096), 0, 65535).astype('<u2').tobytes(), F.astype('<u2' if len(P) < 65536 else '<i4').tobytes()])
def digits():
    w, h = 64, 96; pic = Image.new('L', (w * 10, h), 0); d = ImageDraw.Draw(pic); f = ImageFont.truetype(os.path.join(RES, 'Fonts/BarlowCondensed-SemiBold.ttf'), 104)
    for i in range(10): d.text((w * i + w / 2, h / 2 + 2), str(i), 255, f, 'mm', stroke_width=3)
    a = np.asarray(pic)[::-1]; return struct.pack('<ii', w * 10, h) + a.tobytes()
def main():
    all = []; count = 0
    for name, (P, N, F, K, S, W) in man.build().items(): all.append(mesh(name, P, N, man_way(P, N, F), np.column_stack([K * 8, S * 255, np.zeros(len(P)), np.full(len(P), 255)]), W)); count += len(F); print(name, len(P), len(F))
    for name, (P, N, F, C, S, M) in place.build().items(): c = C.astype(float); c[:, :3] *= (.35 + .65 * S)[:, None]; all.append(mesh(name, P, N, F, c, M)); print(name, len(P), len(F))
    out = os.path.join(RES, 'LooseBall'); os.makedirs(out, exist_ok=True)
    with open(os.path.join(out, 'Giants.bytes'), 'wb') as f: f.write(struct.pack('<i', len(all)) + b''.join(all) + digits())
    print(os.path.getsize(os.path.join(out, 'Giants.bytes')) // 1024, 'kB')
def man_way(P, N, F): return place.outward(P, N, F)
if __name__ == '__main__': main()
