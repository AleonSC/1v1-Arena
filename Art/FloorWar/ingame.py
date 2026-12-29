"""Floor War as the game itself shows it, without Unity: its own shader (Toy.shader, ArenaPost.shader), models and baked light.

    python3 ingame.py MAP [MOMENT] [x z far]    0 the living room, 1 the bedroom, 2 the sandbox -> work/game-MAP.png
                                                MOMENT: one of those in work/poses*.json, which Tools/ToyPoses writes
    python3 ingame.py MAP peep                  the small picture of who comes through the door

Shadows, rings and smoke are ToyMarks', which only Unity makes: there's a plain dark spot here under everything. Needs what
Art/Den/ingame.py needs.
"""
from base import *
import moderngl
from PIL import Image
import importlib.util
# Some files there have the same names as some here.
base, paths = sys.modules['base'], sys.path[:]; sys.modules['base'] = den; sys.path[:] = [os.path.join(HERE, '..', 'Den')] + [p for p in paths if os.path.abspath(p or '.') != HERE]
sys.modules['people'] = type(sys)('people'); sys.modules['people'].ITEMS = {'Hat': []}; sys.modules['people'].CLOTHS = {}  # nobody from the den is in here
def other(name, *path):
    spec = importlib.util.spec_from_file_location(name, os.path.join(HERE, '..', *path)); m = importlib.util.module_from_spec(spec); spec.loader.exec_module(m); return m
room = other('den_ingame', 'Den', 'ingame.py'); game = room.game; sys.modules['base'] = base; sys.path[:] = paths
for n in ('look', 'house', 'props', 'things', 'menu', 'export', 'light'): sys.modules.pop(n, None)

CS = lambda f: open(os.path.join(kit.ROOT, 'Assets', 'Scripts', 'Scenarios', 'FloorWar', f)).read()
TABLE = {n: (t, float(a), float(b), float(c)) for n, t, a, b, c in re.findall(r'\["(\w+)"\] = \("([\w/]+)", ([\d.]+)f, ([\d.]+)f, ([\d.]+)f\)', CS('ToyLook.cs'))}
KIND = {'Glow': 1, 'Toy': 2, 'Grass': 4}
MAPS = json.load(open(os.path.join(HERE, 'maps.json'))); FILES = ('', 'Bedroom', 'Sandbox')


def numbers(n):
    """What ToyPlace.cs tells the shader about the place."""
    if not n: return {'_ToyPlace': 0.0, '_ToyBulbs': [[0] * 4] * 2, '_ToyBulbColors': [[0] * 4] * 2, '_ToyDoor': [0, 0, 0, 0], '_ToyArea': [0, 0, 1, 1], '_ToyWay': [0, 1, 0, 1], '_ToyLow': [0] * 4, '_ToyHigh': [0] * 4}
    text = CS('ToyPlace.cs'); own = text[text.index('// ' + FILES[n]):].split('// ----')[0]; v = lambda name: [[float(x) for x in re.findall(r'(-?[\d.]+)f', g)] for g in re.findall(name + r' = [^;]*?;', own)][0]
    a = [float(x) for x in re.findall(r'(-?[\d.]+)f', re.search(r'Area = [^;]*;', text).group())]; way = np.array(v('way')); share = way[3]; way = way[:3] / np.linalg.norm(way[:3]); b, c = v('bulbs'), v('burns')
    four = lambda q: [[*q[:3], 0], [*q[3:6], 0]]
    return {'_ToyPlace': 1.0, '_ToyArea': [a[0], a[1], 1 / a[2], 1 / a[3]], '_ToyWay': [*way, share], '_ToyLow': [*v('low'), 0], '_ToyHigh': [*v('high'), 0], '_ToyBulbs': four(b), '_ToyBulbColors': four(c), '_ToyDoor': [-2.3, 1.9, 3.3, 0]}


def away():
    """What of the lobby isn't here (ToyPlace.InTheWay), as DenLook.Moved wants it: names, where each stood, half their sizes. And what goes with the near wall."""
    names, at, half, near = [], [], [], []; limit = [float(v) for v in re.findall(r'< (-?[\d.]+)f', re.search(r'return !p.Hangs.*?;', CS('ToyPlace.cs'), re.S).group())]
    for l in open(os.path.join(kit.ROOT, 'Assets', 'Resources', 'Den', 'Props.txt')):
        p = [x.strip() for x in l.split('|')]
        if len(p) < 6: continue
        (x, y, z, turn_, lean), m, h = [[float(v) for v in q.split()] for q in p[2:5]]; t = math.radians(turn_); s, c = math.sin(t), math.cos(t)
        if p[5] == 'near': near.append(p[0]); continue
        mid = (x + m[0] * c + m[2] * s, y + m[1], z - m[0] * s + m[2] * c); s, c = abs(s), abs(c)
        if y > .9 and h[2] < .03 or p[0] == 'Rug' or mid[1] - h[1] >= limit[0] or abs(mid[0] - MID) - (h[0] * c + h[2] * s) >= limit[1] or mid[2] - (h[0] * s + h[2] * c) >= limit[2]: continue
        names.append(p[0]); at.append([*mid, t]); half.append([*h, 0])
    return names, at, half, near


class Stage(room.Stage):
    def __init__(self, n):
        super().__init__(); self.n = n; self.shaders['Toy'] = game.Shader(self.gl, 'FloorWar/Toy.shader'); self.place = numbers(n); self.stock = {}
        self.pictures['_ToyLit'], self.pictures['_ToyAir'] = [self.load('FloorWar/' + FILES[n] + k, False, False) if n else self.pictures['black'] for k in ('Light', 'Air')]
        for t in ('_ToyLit', '_ToyAir'): self.pictures[t].filter = moderngl.LINEAR, moderngl.LINEAR
        self.files = [x for f in ('Men', 'Things', 'House', 'Props') + ((FILES[n],) if n else ()) for x in game.fetch(f'FloorWar/{f}.fbx')]

    def parts(self, name):
        if name not in self.stock: self.stock[name] = [(n.rsplit('_', 1)[1], self.mesh(room.lit(me, own))) for n, me, own in self.files if n.rsplit('_', 1)[0] == name]
        assert self.stock[name], name; return self.stock[name]

    def model(self, base, name, x, z, y=0, turn_=0, size=1, tint='#ffffff', glow=2.0, still=False):
        a = math.radians(turn_); m = np.eye(4); m[0, 0] = m[2, 2] = math.cos(a) * size; m[0, 2] = math.sin(a) * size; m[2, 0] = -m[0, 2]; m[1, 1] = size; m[:3, 3] = x, y, z; back = np.linalg.inv(m)
        for mat, mesh in self.parts(name):
            tex, smooth, metal, flat_ = TABLE.get(mat, ('Heist/Smooth', .5, 0, 0)); kind = 3 if still and mat not in KIND else KIND.get(mat, 0)
            self.draw('Toy', mesh, dict(base, unity_ObjectToWorld=m, unity_WorldToObject=back, _Look=[smooth, metal, flat_, kind], _Tint=game.lin(tint), _Glow=[0, 0, 0, glow], _Foot=[x, y, z, .1], _Melt=0.0, _Show=1.0), {'_Main': self.load(tex, True, True)})

    def shot(self, path, eye, to, fov, size, now=None, fx=(.6, .85, .40, 1.12, .16, .3), train=None, more=()):
        gl = self.gl; w, h = size; eye, to = np.array(eye, float), np.array(to, float); f = to - eye; f /= np.linalg.norm(f); r = np.cross((0, 1, 0), f); r /= np.linalg.norm(r); u = np.cross(f, r)
        view = np.eye(4); view[0, :3], view[1, :3], view[2, :3] = r, u, -f; view[:3, 3] = -view[:3, :3] @ eye; n, fa, t = .05, 14.0, 1 / math.tan(math.radians(fov) / 2); proj = np.array([[t * h / w, 0, 0, 0], [0, t, 0, 0], [0, 0, -(fa + n) / (fa - n), -2 * fa * n / (fa - n)], [0, 0, -1, 0]])
        lamps, night, tv, fall, gain, bulbs, mirrors, warm = room.MOODS['cosy']; e = 1.9
        base = {'unity_MatrixVP': proj @ view, 'unity_ObjectToWorld': np.eye(4), 'unity_WorldToObject': np.eye(4), '_WorldSpaceCameraPos': list(eye), '_Time': [1, 20, 40, 60], '_DenPower': [lamps * e * 1.4, night * e, 0, 0], '_DenMood': [fall, gain, bulbs, mirrors], '_DenWarm': [*warm, 0], '_DenTv': [0] * 4, '_DenTv2': [0] * 4,
                '_DenFlash': [0] * 4, '_DenBox': [0] * 4, '_DenCount': 0.0, '_DenBalls': [[0] * 4], '_DenBed': [-5.5, -6.1, -3.76, -4.36], '_DenStands': 0.0, '_DenMoved': [0] * 4, '_DenStage': [0] * 4, '_ToyFrom': [[0, 1, 0, 0]] * 2, '_ToyPool': [[0, 0, 1, 0]] * 2, '_ToyColor': [[0] * 4] * 2, '_ToyFlash': [[0, 0, 0, 1]] * 4, '_ToyFlashColor': [[0] * 4] * 4, **self.place}
        ms = gl.framebuffer([gl.renderbuffer(size, 4, samples=4, dtype='f2')], gl.depth_renderbuffer(size, samples=4)); ms.use(); ms.clear(*(np.array((.02, .02, .04) if self.n < 2 else (.035, .055, .115)) ** 2.2), 1)
        gl.enable(moderngl.DEPTH_TEST); gl.disable(moderngl.BLEND); gl.front_face = 'ccw'; gl.cull_face = 'back'; gl.enable(moderngl.CULL_FACE); M = MAPS[self.n]; m = lambda *a, **k: self.model(base, *a, **k)
        if self.n:
            for q in [q for q in {x[0].rsplit('_', 1)[0] for x in self.files} if q.startswith(FILES[self.n])]: m(q, *((0, 0) if 'Door' not in q else (-2.745, 2.49)), still='Door' not in q and 'Loose' not in q, glow=1.0)
        else:
            names, at, half, near = away(); base.update(_DenMoved=[len(names), 0, 0, 0], _DenLeftAt=at, _DenLeftHalf=half)
            if self.room is None: self.room = [(n.rsplit('_', 1), self.mesh(room.lit(me, own))) for n, me, own in game.fetch('Den/Room.fbx') if not n.startswith('UnderNear') and not n.rsplit('_', 1)[0].endswith('Rest')]
            for (part, mat), mesh in self.room:
                if not part.startswith(('Near', 'Nook', 'Hall', 'Bed')) and part not in names + near: self.thing(base, 'Sky' if part == 'Sky' or mat == 'Pane' else mat, mesh, still=.6 if part == 'Under' else 1.0)
        gone = [t[4] for t in now['things']] if now else [0] * 99
        for i, (what, look, x, z, turn_, hx, hz, breaks) in enumerate(M['things']):
            if what == 'Blocks': gone[i] or m('Blocks%d' % (look if not self.n else (1, 6, 4, 0)[look % 4]), x, z, .004 if self.n else 0, turn_)
            elif what == 'Weak': m('Rubble%d' % (look % 2) if gone[i] else 'Weak%d' % (look % 2), x, z, 0, turn_)
            elif not self.n: m({'Box': 'Shoebox%d' % look, 'Pizza': 'BoardGame', 'Can': 'Can', 'Comics': 'Comics', 'Lamp': 'Lamp'}.get(what, f'{what}{look}'), x, z, 0, (90 if look == 0 else -90) if what == 'Box' else turn_, tint=SIDES[look] if what == 'Box' else '#ffffff')
        for i, (x, z) in enumerate(M['spots']): o = now['owner'][i] if now else -1; [m(k, x, z, .006 if self.n == 1 else .001, tint='#ccc7b2' if o < 0 else SIDES[o]) for k in ('Flag%d' % i, 'Flag%dCloth' % i)]
        x, z = M['basket']; low = -.05 if self.n == 2 else 0; m('Basket', x, z, low); m('DogSleeps', x, z, low, 20); m('DogSleepsHead', x, z, low, 20)
        if self.n == 2: m('Sprinkler', -.1, 1.30, -.05); m('SprinklerArm', -.1, 1.30, -.05)
        if self.n == 1: self.train(base, now['train'][0] if now else .90, m)
        for k, (side, squad, i, x, z, yaw, act, heat, safe) in enumerate(now['men'] if now else ()):
            if act == 'Held': continue
            up = now['aboard'][k]; pose = [('RifleKneel' if safe or i == 1 else 'RifleAim') if i < 4 else 'Sweeper0', 'RocketAim', 'CrawlAim'][squad]; m(pose, x, z, .1065 if up else .0045 if self.n == 1 else .0012, yaw, .062, tint=SIDES[side])
        for k in more: m(*k[0], **k[1])
        gl.disable(moderngl.CULL_FACE); gl.disable(moderngl.DEPTH_TEST); tex, deep = gl.texture(size, 4, dtype='f2'), gl.depth_texture(size); gl.copy_framebuffer(gl.framebuffer([tex], deep), ms); tex.repeat_x = tex.repeat_y = False
        tex = self.finish(tex, size, fx, deep, (t, n, fa)); a = np.frombuffer(tex.read(), np.float16).reshape(h, w, 4)[::-1, :, :3].astype(np.float32); a = np.nan_to_num(np.clip(a, 0, 1)); a = np.where(a < .0031308, a * 12.92, 1.055 * np.maximum(a, 1e-9) ** (1 / 2.4) - .055); Image.fromarray((a * 255 + .5).astype(np.uint8)).save(path)

    def train(self, base, far, m):
        from places import rail, HX, HZ, R
        whole = 4 * (HX - R) + 4 * (HZ - R) + 2 * math.pi * R
        for name, back in (('Engine', 0), ('Wagon', .240), ('Wagon', .475)): x, z, yaw = rail((far - back) / whole); m(name, x + MID, z, .004, yaw)

    def above(self, path, x, z, far, size=(1600, 900), now=None, **k):
        """ToyCamera.cs."""
        a = math.radians(54); self.shot(path, (x, math.sin(a) * far, z - math.cos(a) * far), (x, 0, z), 46, size, now, **k)


if __name__ == '__main__':
    n = int(sys.argv[1]); kit.clear(); s = Stage(n); out = os.path.join(WORK, f'game-{n}.png'); poses = json.load(open(os.path.join(WORK, 'poses%s.json' % (n or '')))); rest = sys.argv[2:]
    if rest[:1] == ['peep']:
        text = CS('ToyPlace.cs'); own = text[text.index('// ' + FILES[n]) if n else text.index('default:'):].split('// ----')[0].split('break;')[0]; g = lambda k: [float(v) for v in re.findall(r'(-?[\d.]+)f', re.search(k + r' = [^;]*;', own).group())]; a, b = g('PeepAt'), g('PeepTo'); q = g('Inside'); s.shot(os.path.join(WORK, f'game-{n}-peep.png'), a, b, 38, (744, 500), more=[(('Mom', q[0], q[1], 0, 180), {}), *((('Mom' + p, q[0], q[1], 0, 180), {}) for p in ('Head', 'ArmR', 'Lens', 'ArmL', 'FootR', 'FootL'))])
    else:
        now = poses[rest.pop(0)] if rest and rest[0] in poses else None; x, z, far = [float(v) for v in rest] if rest else (MID, -.55, 2.4); s.above(out, x, z, far, now=now)
    print(out)
