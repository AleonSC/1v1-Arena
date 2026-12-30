"""Puts what look.py and game.py made together: pictures/1-farmer.jpg, 2-alien.jpg, 3-ingame.jpg. See run.sh."""
import os
from PIL import Image, ImageDraw, ImageFont
HERE = os.path.dirname(os.path.abspath(__file__)); WORK = os.environ.get('TAKEN_WORK', os.path.join(HERE, 'work')); FONTS = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Fonts')
PAPER, INK, YELLOW, WHITE = (244, 233, 205), (23, 20, 28), (255, 221, 51), (255, 252, 240)
big, small = ImageFont.truetype(os.path.join(FONTS, 'Bangers-Regular.ttf'), 60), ImageFont.truetype(os.path.join(FONTS, 'ComicNeue-Bold.ttf'), 30)
CAST = {'farmer': (('today', 'Today', 'In the game now'), ('sharper', '1  Sharper', 'Same old man, more character'), ('bedtime', '2  Out of bed', "Long johns in the player's colour"), ('boss', '3  The boss', 'Curlers, apron, no patience')),
        'alien': (('today', 'Today', 'In the game now'), ('sharper', '1  Meaner', 'Same visitor, with a cape'), ('brain', '2  The brain', 'All mind, all teeth'), ('bug', '3  The bug', 'Not a little green man'))}


def caption(d, x, y, wide, title, words, new):
    d.rectangle((x + 6, y + 6, x + wide + 6, y + 126), INK); d.rectangle((x, y, x + wide, y + 120), YELLOW if new else WHITE, INK, 4)
    d.text((x + 22, y + 40), title, INK, big, 'lm'); d.text((x + 22, y + 92), words, INK, small, 'lm')


def sheet(who, file):
    W, tall = 620, (860, 600, 760); im = Image.new('RGB', (4 * W + 40, 160 + sum(tall) + 20), PAPER); d = ImageDraw.Draw(im)
    for i, (what, title, words) in enumerate(CAST[who]):
        x, y = 20 + i * W, 160; caption(d, x + 10, 22, W - 30, title, words, i > 0)
        for view, h in zip(('front', 'face', 'back'), tall): im.paste(Image.open(f'{WORK}/{who}-{what}-{view}.png'), (x, y)); y += h
    im.save(os.path.join(HERE, 'pictures', file), quality=88)


def ingame(file):
    """Cut out of the players' own screens: 1920 by 1080, the part round whoever is there."""
    W, H = 800, 800; rows = (('leap2+0.18=farmer', (570, 130, 1370, 930), "The farmer's screen"), ('leap2+0.18=alien', (560, 262, 1360, 1062), "The alien's screen"))
    im = Image.new('RGB', (4 * (W + 12) + 28, 160 + 2 * (H + 12) + 20), PAPER); d = ImageDraw.Draw(im)
    for i in range(4):
        f, a = CAST['farmer'][i], CAST['alien'][i]; x = 20 + i * (W + 12); y = 160
        caption(d, x, 22, W - 10, f[1] if i == 0 else f'{f[1]}  +  {a[1]}', 'As it is now' if i == 0 else 'Swapped in, same moment, same moves', i > 0)
        for m, box, words in rows: im.paste(Image.open(f'{WORK}/{f[0]}-{a[0]}/{m}.png').crop(box), (x, y)); d.rectangle((x, y, x + W - 1, y + H - 1), None, INK, 5); y += H + 12
    im.save(os.path.join(HERE, 'pictures', file), quality=86)


sheet('farmer', '1-farmer.jpg'); sheet('alien', '2-alien.jpg'); ingame('3-ingame.jpg')
