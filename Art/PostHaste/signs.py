"""The little pictures in Post Haste's briefing of what lights up before a blow: python3 signs.py. The game's own shaders draw them
(print.mjs), as the player sees them, side by side into Assets/Resources/PostHaste/Signs.png. In the order of Signs in PostHaste.cs."""
import os, subprocess
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'PostHaste', 'Signs.png')
WORK = os.environ.get('POSTS_WORK', os.path.join(HERE, 'work'))
SIZE, HIGH = 128, 1080
# What blue does, at which step, and which part of the picture: its left and top edge, and how wide and high it is
SIGNS = (('jabl', 22, 0.455, 0.150, 0.29), ('kickl', 25, 0.440, 0.490, 0.36), ('hookl', 28, 0.465, 0.165, 0.29),
         ('upper', 24, 0.400, 0.290, 0.29), ('fly', 22, 0.420, 0.090, 0.29), ('clinch', 22, 0.440, 0.150, 0.29))

if __name__ == '__main__':
    subprocess.run(['node', os.path.join(HERE, 'print.mjs'), str(HIGH), *(f'still-{what}:0:1:{step}' for what, step, *_ in SIGNS)], check=True)
    sheet = Image.new('RGB', (SIZE * len(SIGNS), SIZE))
    for i, (what, step, x, y, wide) in enumerate(SIGNS):
        whole = Image.open(os.path.join(WORK, f'still-{what}-0-{step}.png')).convert('RGB')
        part = [round(v * HIGH) for v in (x, y, x + wide, y + wide)]
        sheet.paste(whole.crop(part).resize((SIZE, SIZE), Image.LANCZOS), (i * SIZE, 0))
    sheet.save(OUT, optimize=True)
