"""What the big menu on the TV shows, as on a 16-bit console: the sunset behind it, and a moving pixel picture for every game.

python3 tv.py          both
python3 tv.py covers   after adding a game, or changing its picture in GameArt.cs (needs the .NET SDK, 8 or later)
python3 tv.py sky

The covers aren't painted: GameArt.cs itself draws them, on the bit of Unity in tv/Unity.cs, and they are made small here.
"""
import os, re, subprocess, sys
import numpy as np
from PIL import Image, ImageEnhance

HERE = os.path.dirname(os.path.abspath(__file__))
CORE = os.path.join(HERE, '..', '..', 'Assets', 'Scripts', 'Core')
RESOURCES = os.path.join(HERE, '..', '..', 'Assets', 'Resources')
OUT = os.path.join(RESOURCES, 'Den', 'Tv')
WORK = os.environ.get('DEN_WORK', os.path.join(HERE, 'work'))


# ---------------------------------------------------------------- the games

FRAMES, W, H = 12, 60, 45  # as in CoverAt() in GameManager.DenTv.cs
STEP, STEPS = 0.1, 37      # what's drawn to choose from: seconds apart, and how many


def draw(names, art):
    """Every game at every step, drawn four times too large."""
    folder = os.path.join(WORK, 'tv')
    os.makedirs(folder, exist_ok=True)
    with open(os.path.join(folder, 'Games.cs'), 'w') as f:
        f.write('\n'.join(f'public class {n} {{ }}' for n in sorted(set(re.findall(r'typeof\((\w+)\)', art)))))
    code = ''.join(f'<Compile Include="{os.path.abspath(p)}"/>' for p in (
        os.path.join(HERE, 'tv', '*.cs'), os.path.join(folder, 'Games.cs'), os.path.join(CORE, 'MenuArt', '*.cs'), os.path.join(CORE, 'UI.cs'), os.path.join(CORE, 'Pixel.cs'), os.path.join(CORE, 'GameArt.cs')))
    skia = ''.join(f'<PackageReference Include="{p}" Version="3.119.0"/>' for p in ('SkiaSharp', 'SkiaSharp.NativeAssets.Linux.NoDependencies'))
    with open(os.path.join(folder, 'tv.csproj'), 'w') as f:
        f.write('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><RollForward>Major</RollForward>'
                '<LangVersion>latest</LangVersion><EnableDefaultCompileItems>false</EnableDefaultCompileItems><NoWarn>CS0649;CS0169;CS0414;CS8981</NoWarn>'
                f'<InvariantGlobalization>true</InvariantGlobalization></PropertyGroup><ItemGroup>{skia}{code}</ItemGroup></Project>')
    raw = os.path.join(folder, 'covers.raw')
    subprocess.run(['dotnet', 'run', '-c', 'Release', '--project', os.path.join(folder, 'tv.csproj'), '--', os.path.abspath(RESOURCES), raw, str(STEP), str(STEPS), *names], check=True)
    return np.fromfile(raw, np.uint8).reshape(len(names), STEPS, H * 4, W * 4, 4)[..., :3]


def covers():
    """Twelve frames for each game, two games to a row, and their names in the same order."""
    with open(os.path.join(CORE, 'GameArt.cs'), encoding='utf-8') as f: art = f.read()
    names = ['Dice'] + re.findall(r'typeof\((\w+)\), new Entry', art)
    small = draw(names, art).reshape(len(names), STEPS, H, 4, W, 4, 3).mean((3, 5))
    sheet = np.zeros(((len(names) + 1) // 2 * H, 2 * FRAMES * W, 3), np.uint8)
    for i, name in enumerate(names):
        if name == 'Dice': pick = [14] + [round(k * 1.25) for k in range(FRAMES - 1)]  # lying still, then a throw
        else:
            # Goes round after 1.2 to 3.6 seconds: whenever it looks most like the start again.
            loop = min(range(12, STEPS), key=lambda k: ((small[i, k] - small[i, 0]) ** 2).mean())
            pick = [round(k * loop / FRAMES) for k in range(FRAMES)]
        for k, n in enumerate(pick):
            y, x = i // 2 * H, (i % 2 * FRAMES + k) * W
            sheet[y:y + H, x:x + W] = small[i, n].round()
    bold = ImageEnhance.Contrast(ImageEnhance.Color(Image.fromarray(sheet)).enhance(1.35)).enhance(1.15)
    bold.quantize(256, method=Image.Quantize.MEDIANCUT, kmeans=3, dither=Image.Dither.NONE).save(os.path.join(OUT, 'Covers.png'), optimize=True)
    with open(os.path.join(OUT, 'CoverNames.txt'), 'w', newline='\n') as f: f.write('\n'.join(names) + '\n')
    print(len(names) - 1, 'games')


# ---------------------------------------------------------------- the sunset

def color(h): return np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], np.uint8)


def sky():
    w, h = 317, 238
    dice = np.random.default_rng(4)
    im = np.zeros((h, w, 3), np.uint8)
    bands = [color(c) for c in '#1b1246 #2c1a5e #4a2374 #76307f #a83f80 #d65a72 #f07f62 #f9a95c #ffd074'.split()]
    dots = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) / 16  # dithered from one to the next
    for y in range(h):
        for x in range(w):
            t = min(y / 165, 1) * (len(bands) - 1)
            im[y, x] = bands[min(int(t) + (t - int(t) > dots[y % 4, x % 4]), len(bands) - 1)]
    for _ in range(70):
        y, x = int(dice.integers(0, 60)), int(dice.integers(0, w))
        im[y, x] = (255, 240, 220)

    yy, xx = np.mgrid[0:h, 0:w]
    sun = (xx - 158) ** 2 + (yy - 128) ** 2 < 34 ** 2
    im[sun] = color('#fff0a8')
    for k, y in enumerate((132, 139, 146, 153)): im[y:y + k + 1][sun[y:y + k + 1]] = color('#f9a95c')

    def ridge(base, high, fill, edge, seed):
        chance, up = np.random.default_rng(seed), np.zeros(w)
        for often, much in ((2, 1), (5, .6), (11, .35), (23, .2)): up += much * np.abs(((np.arange(w) / w * often + chance.random()) % 1) * 2 - 1)
        for x, top in enumerate((base - high * up).astype(int)):
            im[top:, x] = color(fill)
            im[top:top + 2, x] = color(edge)

    def tree(x, foot, tall, fill):
        for k in range(tall):
            wide = int((k % 7) * .8 + k * .22) + 1
            im[foot - tall + k:foot - tall + k + 1, max(0, x - wide):min(w, x + wide + 1)] = color(fill)

    ridge(178, 34, '#6b2c78', '#a04a8a', 1)
    ridge(196, 26, '#472060', '#6b2c78', 3)
    for _ in range(46): tree(int(dice.integers(0, w)), 214 + int(dice.integers(0, 6)), int(dice.integers(22, 44)), '#2c1550')
    im[210:] = color('#2c1550')
    for _ in range(34): tree(int(dice.integers(0, w)), 242, int(dice.integers(26, 48)), '#170b33')
    Image.fromarray(im).save(os.path.join(OUT, 'Sky.png'), optimize=True)


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    for what in sys.argv[1:] or ['sky', 'covers']: {'sky': sky, 'covers': covers}[what]()
