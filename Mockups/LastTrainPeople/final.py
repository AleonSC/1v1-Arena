"""Every picture for the page: python3 final.py <look>   ->   pictures/"""
import os, sys, cast
from PIL import Image
OUT = os.path.join(cast.HERE, 'pictures'); os.makedirs(OUT, exist_ok=True)
look = sys.argv[1]; p = cast.the_press(); N, W, HI = 16, 400, 584
save = lambda im, n: im.save(os.path.join(OUT, n + '.webp'), quality=80, method=4)
for who in (0, 1):
    sheet = Image.new('RGB', (W * 4, HI * 4))
    for i in range(N): sheet.paste(cast.turned(p, look, who, i * 360 / N + 22.5 * (0), W * 3 // 2, HI * 3 // 2).resize((W, HI), Image.LANCZOS), (i % 4 * W, i // 4 * HI))
    save(sheet, f'turn-{look}-{who}')
faces = Image.new('RGB', (1400, 700))
for who, a in ((0, 22), (1, -22)): faces.paste(cast.draw(p, look, f'face:{who}:{a}'), (who * 700, 0))
save(faces, f'faces-{look}')
for n, m in (('pick', '3'), ('duck', 'shot1+0.05'), ('shot', 'hurt1+0.12'), ('end', 'over1+4.5')): save(cast.draw(p, look, 'game:' + m).resize((1600, 900), Image.LANCZOS), f'game-{look}-{n}')
