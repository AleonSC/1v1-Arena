"""Puts the pictures on sheets to look at: python3 sheet.py <out.png> <columns> <name ...>"""
import sys
from PIL import Image, ImageDraw
work = __file__.rsplit("Tools", 1)[0] + "Art/WizardDuel/work/"
out, columns, names = sys.argv[1], int(sys.argv[2]), sys.argv[3:]
w = 1920 // columns; h = w * 9 // 16
s = Image.new("RGB", (w * columns, h * -(-len(names) // columns)))
for i, n in enumerate(names):
    s.paste(Image.open(work + n + ".png").convert("RGB").resize((w, h), Image.LANCZOS), (i % columns * w, i // columns * h)); ImageDraw.Draw(s).text((i % columns * w + 6, i // columns * h + 4), n, (255, 255, 0))
s.save(out)
