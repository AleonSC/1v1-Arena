"""The menu's picture: the farmer goes up into the ship, over the barn, and so does a cow. Printed the way the game prints itself, in three
pictures from the same eye (the farm, the ship with its beam, the farmer), so that GameArt.cs can move them by themselves.

    python3 menu.py            Assets/Resources/Taken/Menu0.png to Menu2.png
    python3 menu.py draft      work/Menu.png: all three at once, to look at

Needs what press.py needs: the farm, its light and its corn are a moment of the game's own."""
from yard import *
import re
import people, press, ship, stand
from PIL import Image
from scipy.ndimage import distance_transform_edt

ALIEN, FARMER = (0.05, 0.36, 1.0), (1.0, 0.09, 0.06)  # whose colours
UNDER, HIGH = Vector((-9.4, 0, -4.4)), 4.3  # the spot under the ship, and how high it hovers
EYE, TO, WIDE = Vector((-7.7, 0.75, -12.2)), Vector((-9.0, 4.75, -4.4)), 80
SIZE, DOTS = 1024, 1.15  # how large, and how much coarser the print is than the game's: a tile on the menu is small
EDGE = 48; FULL = SIZE + 2 * EDGE; WIDER = math.degrees(2 * math.atan(math.tan(math.radians(WIDE / 2)) * FULL / SIZE))  # printed larger, and cut to size: the page has a white border
INK, LINE = (23, 20, 28), 4.5  # round what was cut out, in pixels
FLIP = Matrix(((-1, 0, 0, 0), (0, 0, 1, 0), (0, -1, 0, 0), (0, 0, 0, 1)))  # Blender's axes to the game's
WHOLE = Matrix(((100, 0, 0, 0), (0, 0, 100, 0), (0, -100, 0, 0), (0, 0, 0, 1)))  # what Unity does to a part of one of the .fbx files

way = (TO - EYE).normalized(); right = Vector((0, 1, 0)).cross(way).normalized(); up = way.cross(right)


def words(*q): return ','.join(f'{x:.6g}' for x in q)


def ray(u, v):
    """Which way the picture has u, v, as GameArt.cs counts (165 to each side, down)."""
    k = math.tan(math.radians(WIDE / 2)) / 165; return way + right * (u * k) - up * (v * k)


def before(u, v, far): return EYE + ray(u, v) * far


def spot(p):
    q = p - EYE; k = 165 / math.tan(math.radians(WIDE / 2)) / q.dot(way); return round(q.dot(right) * k), round(-q.dot(up) * k)


def caught():
    """The farmer, on the way up: back first, everything flying."""
    return people.pose(people.light(people.farmer()), people.light(people.farmer_hands()), people.FARMER,
                       [((-0.85, 0.62, 0.35), (-0.45, 0.95, 0.35), 'Open'), ((0.95, 0.15, 0.45), (0.75, 0.75, 0.35), 'Open')],
                       [((-0.35, -0.65, 0.70), (-0.10, -0.95, -0.55)), ((0.35, -0.95, 0.10), (0.15, -0.75, -0.75))])


class Scene:
    def __init__(self):
        moon = ray(90, -10).normalized(); glsl = press.glsl  # the game's own is somewhere else, and not that large
        press.glsl = lambda src, *a: glsl(f'static const float3 MENU_MOON = float3({words(*moon)});\n' + src.replace('MOON_AT', 'MENU_MOON').replace('/ 0.085', '/ 0.19') if 'MOON_AT' in src else src, *a)
        press.run(['1=alien']); self.machine = press.Press(False); press.glsl = glsl; self.count = 0
        text = open(f'{press.SHOTS}/1=alien.txt').read().splitlines(); self.sky = next(l for l in text if ' TakenSky ' in l); self.cone = next(l for l in text if ' TakenCone ' in l).split(' ')
        gone = ('Ship/', 'Farmer/', 'Props/Gun', 'Farm/Roof2', 'Farm/Roof3', 'Props/Stack', 'Cow/')  # it has been at the roof
        self.farm = [l for l in text if l.startswith('draw ') and ' TakenSolid ' in l and not l.split(' ')[1].startswith(gone) or l.startswith('draw Farm/Roof1') and l.split(' ')[1] != 'Farm/Roof1']
        lit = (EYE + Vector((3.0, 5.0, -3.0)) - UNDER).normalized(); z = -lit; x = Vector((0, 1, 0)).cross(z).normalized(); y = z.cross(x)
        halo = before(-3, -88, 13.5)
        put = {'_TakenMoon': words(*moon, 12.0), '_TakenShip': words(*halo, 0.55), '_TakenShipLook': words(0.36, 0.55, 1.0, 0), '_TakenWalk': words(*[0] * 12), '_TakenFlash': '0,0,0,0', '_TakenEyes': '0,0,0,0'}
        self.head = [f'camera {words(0, 0, 1, 1, WIDER, 0.06, 420, *EYE, *right, *up, *way)}', next(l for l in text if l.startswith('globals '))]
        for k, v in put.items(): self.head[1] = re.sub(rf'(?<=[ ;]){k}=[^;]*', f'{k}={v}', self.head[1])
        self.head += [l for l in text if l.startswith('texture ')]
        for l in text:
            q = l.split(' ')
            if q[0] == 'light' and q[1] == 'Directional': self.head.append('light Directional ' + ','.join(q[2].split(',')[:10] + [words(*x, *y, *z)]))
        k = SIZE / 1080 * DOTS; self.page = []
        for n, to, ink in ((0, f't1:{FULL}:{FULL}:R8', ''), (1, 'null', '_TakenInk=t1')):
            q = next(l for l in text if l.startswith('blit ') and f' TakenPage {n} ' in l).split(' ')
            self.page.append(' '.join(q[:2] + [to] + q[3:5] + [re.sub('_Unit=[^;]*', f'_Unit={words(k, 1 / k, FULL / k, FULL / k)}', re.sub('(_Odd=.*),[^,]*$', r'\1,0', re.sub('_Mood=[^;]*', '_Mood=0,0,0,0', re.sub('_Edge=[^;]*', '_Edge=0,0,0,0', q[5])))), ink]))

    def put(self, piece, at, yaw=0.0, tilt=0.0, roll=0.0, size=1.0, team=ALIEN):
        """A model somewhere, turned the way Unity would: lines for press.py."""
        m = FLIP @ Matrix.Translation(G(*at)) @ Matrix.Rotation(math.radians(-yaw), 4, 'Z') @ Matrix.Rotation(math.radians(tilt), 4, 'X') @ Matrix.Rotation(math.radians(roll), 4, 'Y') @ Matrix.Scale(size, 4) @ FLIP.inverted() @ WHOLE; out = []
        for v, t in stand.arrays(piece):
            word = f'menu{self.count}'; self.count += 1; c = self.machine.ctx; self.machine.meshes[word] = c.buffer(v.tobytes()), c.buffer(t.tobytes()), v, t
            out.append(f'draw {word} TakenSolid 2000 1 1 {words(*[x for r in m[:3] for x in r])} _Tint=1,1,1,0;_Team={words(*team, 1)};_More=0,0,0,0 -')
        return out

    def beam(self, top, wide0, wide1):
        slope = (wide1 - wide0) / (top - 0.03); start = wide0 / slope; far = start + top - 0.03; r = slope * far * 1.04
        q = self.cone[:]; q[6] = words(r, 0, 0, UNDER.x, 0, 0, -far, far + 0.03, 0, r, 0, UNDER.z); q[8] = f'_Color={words(0.36, 0.62, 1.0, 0.05)};_Shape={words(slope, far, 1, start)}'
        return [' '.join(q)]

    def look(self, draws, page=True): return self.machine.view(FULL, FULL, self.head + draws + (self.page if page else []), page)[2][EDGE:-EDGE, EDGE:-EDGE]

    def there(self, draws):
        """Where these are."""
        return self.look(draws, False)[..., 3] > 4


def cut(picture, there):
    """Along its own outline, with ink all round."""
    off = distance_transform_edt(~there); a = np.clip(LINE + 0.5 - off, 0, 1); k = np.clip(off - 1.0, 0, 1)[..., None]
    return np.dstack([picture * (1 - k) + np.array(INK) * k, a * 255]).round().astype(np.uint8)


def draw():
    kit.clear(); s = Scene(); farm = [s.sky] + s.farm
    hatch = HIGH + ship.BELLY
    over = s.put(ship.shown(ship.ship(), folded=True), (UNDER.x, HIGH - 0.75, UNDER.z), 20, 7, -7, 1.3)
    cow = Piece('cow'); cow.merge(people.cow(), Matrix.Translation((0, 0, -0.9)), part='All')
    over += s.put(cow, before(86, -8, 6.4), 112, 12, 24)
    who = Piece('caught'); who.merge(caught(), Matrix.Translation((0, 0, -1.1)), part='All')
    me = s.put(who, before(-18, 40, 4.1), 160, 16, -14, 1.4, FARMER)
    beam = s.beam(hatch, 0.85, 1.75)
    print('hatch', spot(Vector((UNDER.x, hatch, UNDER.z))), 'ground', spot(UNDER), flush=True)
    lit = s.look([s.sky] + s.farm + over + beam); cast = np.any(s.look(farm + beam, False)[..., :3] != s.look(farm, False)[..., :3], 2)
    return [Image.fromarray(s.look(farm)), Image.fromarray(cut(lit, s.there(over) | cast)), Image.fromarray(cut(s.look(farm + over + beam + me), s.there(me)))]


if __name__ == '__main__':
    layers = draw()
    if 'draft' in sys.argv:
        whole = layers[0].convert('RGBA')
        for l in layers[1:]: whole.alpha_composite(l)
        whole.convert('RGB').save(os.path.join(WORK, 'Menu.png'))
    else:
        for i, l in enumerate(layers): l.save(os.path.join(OUT, f'Menu{i}.png'), optimize=True)
