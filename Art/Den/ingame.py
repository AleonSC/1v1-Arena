"""The characters as the game itself shows them, without Unity: its own shaders (Den.shader, ArenaPost.shader), models and baked light.
Blender's pictures (people.py, Mockups/) flatter: they have real shadows and mirrors, and show a face from behind too. This doesn't.

    python3 ingame.py masks [NAME...]    each mask from close by, in the middle of the living room: work/game-masks.png
    python3 ingame.py room               five of them at home: work/game-room.png
    python3 ingame.py lobby              the same from where the lobby is seen from: work/game-lobby.png
    python3 ingame.py paint WALLPAPER TRIM BOARDS    the house in other colours, as rrggbb or - for as it was built: work/game-paint.png
    python3 ingame.py window             the sliding door from close by, shut and open, and from out in the yard: work/game-window.png
    python3 ingame.py kitchen            the kitchen's wall to the bedroom, from close by: work/game-kitchen.png
    python3 ingame.py lamps              two looks at the living room, the nook, the kitchen and the hallway, with all lamps on and then each by itself: work/game-lamps.png
    python3 ingame.py garage             the garage from where the game looks at it, from in there and through its door, at the table, with its lamps off and all the way up: work/game-garage.png
    python3 ingame.py pool               how they hold their cues at the pool table: work/game-pool.png
    python3 ingame.py hockey             the other side of that table: how they play it, and what they see of it: work/game-hockey.png
    python3 ingame.py foosball           the third side: what they see of it from either side, and how they hold the rods: work/game-foosball.png
    python3 ingame.py flip               on the way from one to the other: work/game-flip.png
    python3 ingame.py basement           the basement and its stairs from where the game looks at them, from down there and through the door: work/game-basement.png
    python3 ingame.py attic              the attic over it from where the game looks at it and from in there, its hatch from below, and all nine trophies: work/game-attic.png
    python3 ingame.py yard               two of them out in the yard: work/game-yard.png
    python3 ingame.py street             what you see of the street through the doors and windows (see streetlook.py): work/game-street.png

Needs what Art/TheHandoff/look.py needs: UNITY_CG, the folder with Unity's own UnityCG.cginc, glslang-tools, spirv-cross and moderngl.
"""
import importlib.util
from soft import *
import bend, json, people, pooltable, streetlook
import moderngl
from PIL import Image, ImageDraw
spec = importlib.util.spec_from_file_location('handoff_look', os.path.join(HERE, '..', 'TheHandoff', 'look.py')); game = importlib.util.module_from_spec(spec); spec.loader.exec_module(game)

CS = os.path.join(kit.ROOT, 'Assets', 'Scripts', 'Core', 'Den', 'DenLook.cs')
TABLE = {n: (t, float(s), float(m), float(k)) for n, t, s, m, k in re.findall(r'\["(\w+)"\] = \("([\w/]+)", ([\d.]+)f, ([\d.]+)f, ([\d.]+)f\)', open(CS).read())}  # DenLook.Table
BEYOND = {n for n, _, home, *_ in (l.split(' | ') for l in open(os.path.join(kit.ROOT, 'Assets', 'Resources', 'Den', 'Props.txt')) if l.count('|') > 3) if float(home.split()[2]) < -2.5}  # Decoration.Beyond: in the nook and the hallway
KIND = {'Glow': 1, 'Shade': 2, 'Print': 3, 'Sky': 4}
ROUND = (('Head', 0.19, 0.17), ('Chest', 0.14, 0.15), ('Hips', 0, 0.14), ('ThighL', -0.2, 0.08), ('ThighR', -0.2, 0.08), ('FootL', -0.02, 0.09), ('FootR', -0.02, 0.09))  # DenKid.Balls
MOODS = {'off': (0, 0.20, 0.55, 0.9, 0.62, 0.3, 0.6, (1.6, 0.95, 0.5)), 'cosy': (0.08, 0.11, 0.5, 1.1, 0.6, 0.5, 0.7, (1.5, 1, 0.62)), 'full': (0.25, 0.30, 0.8, 0.35, 0.95, 0.85, 0.8, (1.05, 1, 0.95))}  # DenLook.Off, Cosy, Full
LAMPS = ('Floor', 'Table', 'Nook', 'Kitchen', 'Hall', 'Bed', 'Garage', 'Fan', 'Cellar')  # Sim/Dimmer.cs: Lamp


def lamps(mood, more=1):
    """DenLook.Light: what the shaders are told. mood: one of MOODS, or how bright each of the LAMPS is, 0 to 1. more: that much more light than the lamps really give."""
    e = 1.9; mix = lambda a, b, t: np.concatenate([np.ravel(a), np.ravel(b)]).reshape(2, -1).T @ (1 - t, t); off, cosy, full = (np.array([*m[:7], *m[7]]) for m in MOODS.values())
    def at(v):  # lamps, night, TV, fall, gain, bulbs, mirrors, colour
        m = mix(off, cosy, v * 2) if v < 0.5 else mix(cosy, full, v * 2 - 1); return m
    v = [{'off': 0, 'cosy': 0.5, 'full': 1}[mood]] * len(LAMPS) if isinstance(mood, str) else mood; bulbs = [[*(at(q)[7:] * at(q)[0] * e * more), at(q)[5] * min(1, q * 20)] for q in v]
    rooms = [at(max(0.6 * v[0] + 0.4 * v[1], 0.85 * v[7]))] + [at(q) for q in (*v[2:7], v[8])]; light = [[0.65 * (0.6 * a + 0.4 * b) + 0.35 * c for a, b, c in zip(*bulbs[:2], bulbs[7])]] + bulbs[2:7] + bulbs[8:]
    return {'_DenLampOf': bulbs, '_DenRoomOf': [[m[1] * e, m[2] * e, m[3], m[4]] for m in rooms], '_DenRoomLampOf': [[*l[:3], (0.25 * m[1] + 0.75 * m[0]) * e * m[6]] for l, m in zip(light, rooms)], '_DenPorch': 0.0}


HATS = {i['model']: n for n, i in enumerate(people.ITEMS['Hat'])}


def lit(me, m):
    """game.flat, with the light map's coordinates."""
    a = game.flat(me, m)
    if len(me.uv_layers) == 2:
        n = len(me.loop_triangles); li = np.empty(n * 3, np.int32); me.loop_triangles.foreach_get('loops', li); uv = np.empty(len(me.loops) * 2, np.float32); me.uv_layers[1].data.foreach_get('uv', uv); a[:, 12:14] = uv.reshape(-1, 2)[li]
    return a


def guest(o, pose, at_=None):
    """[(material, cloth, tint, trim, print, corners)] and their balls, as DenKid.cs dresses and places them."""
    P = people.POSES[pose]; want, it = people.parts(o); x, z, a = at_ or P['at']; root = standing(x, z, 0, a); out = []; hat = it['Hat']['model'] or ''
    if hat.startswith('Mask'): P = people.MASKS[hat].get(pose, P)
    else: want[P['mouth']] = ('Head', 'ffffff', 'ffffff')
    bones = bend.matrices(P['limbs'], P.get('long') or (1, 1), P.get('slim', 1), P.get('stub', False)); limb = {n: root @ people.placed(P['limbs'][n]) for n in P['limbs']}
    hexed = lambda c: '#' + c if isinstance(c, str) and c[0] != '#' else c if isinstance(c, str) else '#%02x%02x%02x' % tuple(round(v * 255) for v in c)
    for path in ('Den/Kid.fbx', 'Den/Wear.fbx') + (('Den/Pad.fbx',) if P['pad'] else ()):
        for name, me, own in game.fetch(path):
            part, mat = name.rsplit('_', 1)
            if path == 'Den/Pad.fbx':
                if part != 'Pad': continue
                want[part] = ('Pad', it['Pad']['paint'], it['Pad']['trim'])
            if part not in want: continue
            on, main, trim = want[part]; m = limb[on]
            if bend.bends(me): me, m, own = bend.bent(me, own, bones), root, Matrix.Identity(4)
            if part == 'Eyes': m = m @ move(0, 0, kid_eyes) @ scale(1, 1, max(0.05, P['eyes']))
            slot = 'Top' if part.startswith(('Arm', 'Chest')) else 'Legs' if part.startswith('Legs') else 'Shoes' if part.startswith('Foot') else None
            out.append((mat, it[slot]['cloth'] if slot and mat == 'Cloth' else None, hexed(main), hexed(trim), it['Top']['print'], game.flat(me, m @ own)))
    balls = [(-q.x, q.z, -q.y, r) for q, r in ((limb[n] @ Vector((0, 0, up)), r) for n, up, r in ROUND)]
    return out, balls


kid_eyes = 0.178


def rods(foos):
    """What lies on the foosball's side as DenGarage.cs puts it there: (part, where) for each, and the shade under the men. foos: slid and tilt of either side's rods from its own goal on (parts of the way, radians), the ball (x, y) and the score."""
    G = PLAN['garage']; things, shades = [], []; on = lambda x, y, up=0.0: spot(G[8] - x, G[9] - y, pooltable.HIGH + up)
    for side in (0, 1):
        s = -1 if side == 0 else 1
        for (men, (at, between, far)), by, a in zip(((n, pooltable.RODS[n]) for n in (1, 2, 5, 3)), foos['slid'][side], foos['tilt'][side]):
            x = -s * at * pooltable.APART; things.append((f'Rod{side}{men}', Matrix.Translation(on(x, by * far, pooltable.ROD - pooltable.HIGH)) @ Matrix.Rotation(s * a, 4, 'Y') @ turn(z=180 * side)))
            for m in range(men): foot = x - s * 0.7 * pooltable.LEG * math.sin(a); shades.append([G[8] - foot, 0.060, G[9] - (m - (men - 1) / 2) * between - by * far, 0.75 * min(1, max(0, 1.15 - abs(math.sin(a))))])
        for n in range(5): told = foos['score'][side] > 4 - n; things.append((f'Bead{side}{n}', Matrix.Translation(on(s * (pooltable.OUTX - 0.047), -(s * 0.147 - s * (n * 0.0262 + told * 0.187)), 0.070))))
    x, y = foos['ball']; things.append(('Kicked', Matrix.Translation(on(x, y, pooltable.LOW + pooltable.FBALL - pooltable.HIGH)) @ turn(x=20, z=40))); return things, shades + [[G[8] - x, 0.034, G[9] - y, 1]]


class Stage(game.Stage):
    def __init__(self):
        self.gl = gl = moderngl.create_standalone_context(backend='egl'); self.pictures = {}; self.shaders = {'Den': game.Shader(gl, 'Den/Den.shader'), 'Glass': game.Shader(gl, 'Den/DenGlass.shader')}; self.post = [game.Shader(gl, 'ArenaPost.shader', i) for i in range(8)]
        for n, c in (('black', b'\0\0\0\xff'), ('gray', b'\x80\x80\x80\xff'), ('white', b'\xff' * 4), ('flat', b'\x80\x80\xff\xff')): self.pictures[n] = gl.texture((1, 1), 4, c)
        for n in ('Lamps', 'Lamps1', 'Lamps2', 'Night', 'Extra', 'Around', 'Bare', 'YardLight', 'GarageLamp', 'GarageNight', 'AtticLight', 'AtticAround', 'BasementLamp', 'BasementNight'): self.pictures['_Den' + n] = self.load('Den/' + n, False, n.endswith('Around'))
        self.room = self.yard = self.garage = self.cellar = self.upstairs = self.street = None; self.dye = [[0] * 4] * 3  # DenLook.Paint

    def furnish(self):
        """The living room, as it was baked."""
        if self.room is None:
            self.room = [(n.rsplit('_', 1), self.mesh(lit(me, own))) for n, me, own in game.fetch('Den/Room.fbx') if not n.startswith('Under') and 'Rest_' not in n]
            x, z, y = PLAN['fan']; self.fan = [(n.rsplit('_', 1)[1], self.mesh(game.flat(me, Matrix.Translation(spot(x, z, y)) @ turn(z=20) @ own))) for n, me, own in game.fetch('Den/Fan.fbx')]
        return self.room

    def garden(self):
        """[(part and material, corners, still)] of the yard and the sliding door, as DenYard.cs loads them."""
        if self.yard is None: self.yard = [(n.rsplit('_', 1), self.mesh(lit(me, own)), still) for path, still in (('Den/Yard.fbx', 2.0), ('Den/YardPlants.fbx', 0.2), ('Den/Slider.fbx', 0.2)) for n, me, own in game.fetch(path) if len(me.polygons)]
        return self.yard

    def parked(self):
        """The same for the garage: see DenGarage.cs."""
        if self.garage is None: self.garage = [(n.rsplit('_', 1), self.mesh(lit(me, own)), 3.0) for n, me, own in game.fetch('Den/Garage.fbx') if len(me.polygons)]
        return self.garage

    def below(self):
        """The basement, its door and what's kept there, as DenBasement.cs loads them: [(what, part and material, corners)]."""
        if self.cellar is None: self.cellar = [(what, n.rsplit('_', 1), self.mesh(lit(me, own))) for what in ('Basement', 'CellarDoor', 'Storage') for n, me, own in game.fetch(f'Den/{what}.fbx') if len(me.polygons)]
        return self.cellar
    def aloft(self, attic):
        """The attic, its hatch and what stands in there, as DenAttic.cs puts it: [(part, material, corners, where, still, gilded)]. attic: how far the hatch is down, 0 to 1, and for each trophy its place and whether it's under its sheet."""
        if self.upstairs is None: self.upstairs = {path: [(n.rsplit('_', 1), self.mesh(lit(me, own))) for n, me, own in game.fetch(f'Den/{path}.fbx') if len(me.polygons)] for path in ('Attic', 'Hatch', 'Trophies')}
        up, _, _, x0, _, z0, z1, lean, long_, fold = PLAN['attic']; ease = lambda a, b, t: (lambda q: q * q * (3 - 2 * q))(min(1, max(0, (t - a) / (b - a)))); t = attic['down'] * 1.95; a = math.radians(lean); s, c = math.sin(a), math.cos(a)
        along = lambda u, v: np.array([x0 + u * c + v * s, PLAN['garage'][4] - u * s + v * c, (z0 + z1) / 2]); swing, knee, foot = lean * ease(0, 0.85, t), 180 * (1 - ease(0.80, 1.45, t)), 180 * (1 - ease(1.35, 1.95, t))
        def round_(p, by): q = math.radians(by); m = np.eye(4); m[:2, :2] = [[math.cos(q), -math.sin(q)], [math.sin(q), math.cos(q)]]; m[:3, 3] = p - m[:3, :3] @ p; return m
        lid = round_(along(0, 0), lean - swing); b = lid @ round_(along(long_, 0.115), knee); last = b @ round_(along(long_ + fold, 0.015), -foot); end = np.array([*(along(PLAN['attic'][4] - x0 - 0.042, -0.012) - [0, 0, 0.3]), 1]); cord = np.eye(4); cord[:3, 3] = (lid @ end - end)[:3]
        out = [(p, m, mesh, np.eye(4), 4.0) for (p, m), mesh in self.upstairs['Attic']] + [(p, m, mesh, {'HatchA': lid, 'Seam': lid, 'HatchB': b, 'HatchC': last, 'Cord': cord}.get(p, np.eye(4)), 0.0) for (p, m), mesh in self.upstairs['Hatch'] if p != 'Seam' or attic.get('seam')]
        for i, (place, sheet) in enumerate(attic.get('trophies', ())):
            x, z, y, turn_ = PLAN['stands'][place]; size = (1 if place == 8 else 0.30) if i == 8 else 2.1 if place == 8 else 1.12; q = math.radians(turn_); w = np.array([[math.cos(q) * size, 0, math.sin(q) * size, x], [0, size, 0, y], [-math.sin(q) * size, 0, math.cos(q) * size, z], [0, 0, 0, 1]])
            out += [(p, m, mesh, w, 0.0) for (p, m), mesh in self.upstairs['Trophies'] if p == ('Sheet%d' if sheet else 'T%d') % i]
            if i == 8 and not sheet: w = w.copy(); w[1, 3] += 0.10 * size; out += [('Gold', 'Steel', self.mesh(corners), w, 0.0) for *_, corners in guest(attic['who'], attic['pose'], (0, 0, 0))[0]]
        return out

    def outside(self, size, at_, view, proj, own):
        """What Den.cginc is told about the street: DenStreet.Draw, but for how that leaves out what no door shows."""
        if self.street is None: self.street = streetlook.Street(self.gl); path = os.path.join(WORK, 'street.json'); self.moving = json.load(open(path)) if os.path.exists(path) else None
        low = np.array(at_, float); beyond = at_[0] > (RIGHT + PLAN['yard'][0]) / 2
        if not beyond: low[1] += (min(at_[1], 1.15 + (at_[1] - 2.05) * 0.3) - at_[1]) * (1 - own)
        view = view.copy(); view[:3, 3] = -view[:3, :3] @ low; wide = 1 if own == 1 else 2; big = size[0] * wide, size[1] * wide; n, f = 0.1, 1000.0
        lens = np.array([[proj[0, 0] / wide, 0, 0, 0], [0, proj[1, 1] / wide, 0, 0], [0, 0, -(f + n) / (f - n), -2 * f * n / (f - n)], [0, 0, -1, 0]]); self.pictures['_StreetView'] = self.street.seen(big, low, view, lens, self.moving)
        return {'_StreetSees': np.array([[0.5, 0, 0, 0.5], [0, 0.5, 0, 0.5], [0, 0, 1, 0], [0, 0, 0, 1]]) @ lens @ view, '_StreetEye': [*low, 0], '_StreetEdge': [0.5 / big[0], 0.5 / big[1], 1 - 0.5 / big[0], 1 - 0.5 / big[1]]}

    def thing(self, base, mat, mesh, cloth=None, tint='#ffffff', trim='#ffffff', cell=0, still=0.0, gold=False):
        tex, smooth, metal, sort = TABLE.get(mat, ('Heist/Smooth', 0.5, 0, 0)); place = [1, 1, 0, 0]
        if cloth in people.CLOTHS: t, times, smooth, metal, sort = people.CLOTHS[cloth]; tex = ('Heist/' if t == 'Metal' else 'Den/') + t; place = [times, times, 0, 0]
        if mat == 'Print': place = [0.25, 0.5, cell % 8 % 4 * 0.25, 0.5 - 0.5 * (cell % 8 // 4)]
        bumps = mat != 'Mirror' and os.path.exists(os.path.join(game.RES, tex + 'Bumps.png'))
        self.draw('Den', mesh, dict(base, _Look=[0.62, 0.85, 0, -1] if gold else [smooth, metal, sort, KIND.get(mat, 0)], _Tint=game.lin(tint), _Trim=game.lin(trim), _Cell=place, _Still=still, _Dye={'Wallpaper': 1.0, 'Panel': 2.0}.get(mat, 0.0), _Glow=[0, 0, 0, {'Glow': 2.6, 'Sky': 0.75}.get(mat, 1.0)]),
                  {'_Main': self.load(tex, True, True), '_Bumps': self.load(tex + 'Bumps', False, True) if bumps else self.pictures['flat']})

    def shot(self, them, size, at_, to, fov, room=True, mood='cosy', near=False, stage=None, more=(), bed=(-5.5, -7.17), fx=(0.55, 0.8, 0.42, 1.08, 0.18, 0.35), back=(0.02, 0.02, 0.04), cull=True, balls=True, yard=True, tree=(), slid=0.0, lamp=True, pool=(), ice=None, foos=None, axle=(0.0, 0.0, 0.0), own=1.0, door=None, attic=None, below=None, ajar=0.0, kept=None):
        """A picture of `them` (see guest). at_, to: the camera, in the room's own axes. near: with the wall that's behind the camera. mood: see lamps. slid: how far the sliding door is open, 0 to 1. lamp: with what hangs over the pool table. pool: the balls on it, (which, x, z). ice: air hockey's side of it is up, with (what, x, z) on it. foos: foosball's is, see rods. axle: how far round it is and tipped, in degrees, and how much higher than it stands. attic: see aloft. below: with the basement, whose picture is taken from 'cellar' or 'stairs', outside where a wall is missing, from 'in' there, or from the 'house'. ajar: how far its door is open. kept: what's in there, by name, or all of it. stage: the numbers of a face-off instead of the room's light."""
        gl = self.gl; w, h = size; at_, to = np.array(at_, float), np.array(to, float); f = to - at_; f /= np.linalg.norm(f); r = np.cross((0, 1, 0), f); r /= np.linalg.norm(r); u = np.cross(f, r)
        view = np.eye(4); view[0, :3], view[1, :3], view[2, :3] = r, u, -f; view[:3, 3] = -view[:3, :3] @ at_
        n, fa, t = 0.08, 60.0, 1 / math.tan(math.radians(fov) / 2); proj = np.array([[t * h / w, 0, 0, 0], [0, t, 0, 0], [0, 0, -(fa + n) / (fa - n), -2 * fa * n / (fa - n)], [0, 0, -1, 0]])
        round_ = sum((b for _, b in them), []) if balls else []; G = PLAN['garage']; garage = at_[0] < G[1] and at_[2] > G[2] - 2.6 and to[2] > G[2] and at_[1] > 0 and below in (None, 'house'); aloft = attic and at_[1] > G[4] + 0.06  # a camera of the garage's own, or one in there
        base = {'unity_MatrixVP': proj @ view, 'unity_ObjectToWorld': np.eye(4), 'unity_WorldToObject': np.eye(4), '_WorldSpaceCameraPos': list(at_), '_Time': [1, 20, 40, 60],
                **lamps(mood), '_DenTv': [0.62, 0.36, 0.45, 0], '_DenTv2': [0.62, 0.36, 0.45, 0], '_DenFlash': [0, 0, 0, 0], '_DenBox': [0, 0, 0, 0],
                '_DenCount': float(len(round_)), '_DenBalls': round_ or [[0] * 4], '_DenBed': [*bed, (bed[0] - 2.02) / 2, (bed[1] - 3.69) / 2], '_DenStands': 0.0, '_DenMoved': [0] * 4, '_DenDye': self.dye, '_DenStage': [0] * 4, '_DenHearth': 1.0, '_DenGarage': float(garage), '_DenAttic': float(bool(aloft)), '_DenPool': [[x, {'P': 0.052, 'M': 0.068}.get(str(n)[0], 0.044), z, 0.8 if n == 'Puck' else 1] for n, x, z in (() if foos else pool if ice is None else ice) if axle == (0, 0, 0)] + (rods(foos)[1] if foos and axle == (0, 0, 0) else []) + [[0] * 4] * 24, '_Turned': 0.0, **(stage or {})}
        base.update(self.outside(size, at_, view, proj, own)); C = PLAN['cellar']; store = {n: v for n, v in PLAN['storage'].items() if kept is None or n in kept} if below else {}
        low = [(v[4], C[0] + v[6] + v[1] / 2, v[5], math.radians(v[7]), v[0] / 2, v[1] / 2, v[2] / 2, 0) for n, v in store.items() if v[6] < 0.1 and v[1] + v[6] > 0 and not (abs(v[5] - 2.4) < 0.2 and v[4] < -6.6 or v[4] > -5.75 and v[5] > 0.1)]
        base.update({'_DenStowed': float(len(low)), '_DenStowAt': [q[:4] for q in low] + [[0] * 4] * (16 - len(low)), '_DenStowHalf': [q[4:] for q in low] + [[0] * 4] * (16 - len(low))}); room = room and below != 'cellar'
        ms = gl.framebuffer([gl.renderbuffer(size, 4, samples=4, dtype='f2')], gl.depth_renderbuffer(size, samples=4)); ms.use(); ms.clear(*np.power(back, 2.2), 1)
        gl.enable(moderngl.DEPTH_TEST); gl.disable(moderngl.BLEND); gl.front_face = 'ccw'; gl.cull_face = 'back'; (gl.enable if cull else gl.disable)(moderngl.CULL_FACE)
        for (part, mat), mesh in self.furnish() if room and (below not in ('in', 'stairs') or ajar) else ():
            if part.startswith('Near') and not near or part == 'Bed' and below == 'stairs': continue
            if part in BEYOND and not near: continue
            self.thing(base, 'Sky' if part == 'Sky' or mat == 'Pane' else mat, mesh, still=1.0)
        def moved(x, y, z, a, lean=0.0): c, q = math.cos(math.radians(a)), math.sin(math.radians(a)); u, v = math.cos(math.radians(lean)), math.sin(math.radians(lean)); m = np.array([[c, 0, q, x], [0, 1, 0, y], [-q, 0, c, z], [0, 0, 0, 1]], float) @ np.array([[1, 0, 0, 0], [0, u, -v, 0], [0, v, u, 0], [0, 0, 0, 1]], float); return dict(base, unity_ObjectToWorld=m, unity_WorldToObject=np.linalg.inv(m))
        for what, (part, mat), mesh in self.below() if below else ():  # DenBasement.cs: For
            if what == 'Basement' and part in {'cellar': ('Close', 'Stairs', 'Wall', 'Cut'), 'stairs': ('Wall',)}.get(below, ('Cut',)): continue
            if what == 'Basement': self.thing(base, mat, mesh, still=5.0)
            elif what == 'CellarDoor':
                if below != 'cellar': self.thing(moved(C[3] - 0.004, 0, C[8] - 0.004, -86 * ajar), mat, mesh, still=0.2)
            else:
                for piece, v in store.items():
                    if piece.replace(' ', '') == part: self.thing(moved(v[4], C[0] + v[6], v[5], v[7], -v[3]), mat, mesh, still=0.2)
        if room and below != 'stairs': self.furnish(); [self.thing(base, mat, mesh, still=0.2) for mat, mesh in self.fan]
        beyond = at_[0] > (RIGHT + PLAN['yard'][0]) / 2; panes = []
        for (part, mat), mesh, still in self.garden() if yard and below in (None, 'house') else ():
            if part == 'YardNear' and beyond and at_[2] < PLAN['yard'][2] or part in tree: continue
            here = base
            if part == 'Slide': here = dict(base, unity_ObjectToWorld=np.array([[1, 0, 0, 0], [0, 1, 0, 0], [0, 0, 1, 0.72 * slid], [0, 0, 0, 1]], float))
            if mat == 'Glass': panes.append((here, mesh)); continue
            self.thing(here, 'Sky' if mat == 'Pane' else mat, mesh, still=still)
        base['_DenPool'] = base['_DenPool'][:24]
        hinge = np.eye(4); hinge[:3, 3] = (G[8], pooltable.MID, G[9]); up = 'TopFoosball' if foos else 'TopPool' if ice is None else 'TopHockey'
        def turned(by): c, q = np.cos(np.radians((by, axle[1]))), np.sin(np.radians((by, axle[1]))); m = hinge @ np.array([[1, 0, 0, 0], [0, 1, 0, axle[2]], [0, 0, 1, 0], [0, 0, 0, 1]]) @ np.array([[c[1], -q[1], 0, 0], [q[1], c[1], 0, 0], [0, 0, 1, 0], [0, 0, 0, 1]]) @ np.array([[1, 0, 0, 0], [0, c[0], -q[0], 0], [0, q[0], c[0], 0], [0, 0, 0, 1]]) @ np.linalg.inv(hinge); return dict(base, unity_ObjectToWorld=m, unity_WorldToObject=np.linalg.inv(m), _Turned=math.radians(by))
        for (part, mat), mesh, still in self.parked() if yard and (below in (None, 'house') or below == 'in' and ajar and at_[1] > 0.1) else ():
            if part.startswith('Top') and part not in (up, {'TopPool': 'TopHockey', 'TopHockey': 'TopFoosball', 'TopFoosball': 'TopPool'}[up]): continue  # only the next one is under it
            if part.startswith('Top'): self.thing(turned(axle[0] + 180 * (part != up)), mat, mesh, still=still); continue
            if part == 'Yoke': m = np.eye(4); m[1, 3] = axle[2]; self.thing(dict(base, unity_ObjectToWorld=m, unity_WorldToObject=np.linalg.inv(m)), mat, mesh, still=still); continue
            if part == 'Near' and garage and at_[2] < G[2] or part == 'Lamp' and not lamp: continue
            self.thing(base, 'Sky' if mat == 'Pane' else mat, mesh, still=still)
        for part, mat, mesh, where, still in self.aloft(attic) if attic else ():
            if part == 'Front' and at_[2] < G[2]: continue
            self.thing(dict(base, unity_ObjectToWorld=where, unity_WorldToObject=np.linalg.inv(where)), 'Sky' if mat == 'Pane' else mat, mesh, still=still, gold=part == 'Gold', tint='#edad38' if part == 'Gold' else '#ffffff')
        for thing, x, z in ice or ():
            for name, me, own in game.fetch('Den/Pool.fbx'):
                if name.startswith(thing + '_'): mesh = self.mesh(game.flat(me, Matrix.Translation(spot(x, z, 0.74)) @ own)); self.thing(turned(axle[0]), name.split('_')[1], mesh); mesh[0].release()
        for thing, where in rods(foos)[0] if foos else ():
            for name, me, own in game.fetch('Den/Pool.fbx'):
                if name.startswith(thing + '_'): mesh = self.mesh(game.flat(me, where @ own)); self.thing(turned(axle[0]), name.split('_')[1], mesh); mesh[0].release()
        for ball, x, z in pool:
            for name, me, own in game.fetch('Den/Pool.fbx'):
                if name.startswith(f'Ball{ball}_'): mesh = self.mesh(game.flat(me, Matrix.Translation(spot(x, z, 0.74 + 0.0286)) @ turn(x=70 + ball * 40, z=ball * 77) @ own)); self.thing(turned(axle[0] + 180 * (ice is not None or foos is not None)), name.split('_')[1], mesh); mesh[0].release()
        if door is not None:
            c, q = math.cos(math.radians(98 * door)), math.sin(math.radians(98 * door)); m = np.array([[c, 0, q, -2.76], [0, 1, 0, 0], [-q, 0, c, 2.54], [0, 0, 0, 1]], float)
            for name, me, own_ in game.fetch('Den/Door.fbx'): mesh = self.mesh(lit(me, own_)); mat = name.rsplit('_', 1)[1]; self.thing(dict(base, unity_ObjectToWorld=m, unity_WorldToObject=np.linalg.inv(m)), 'Sky' if mat == 'Pane' else mat, mesh); mesh[0].release()
        for mat, corners, still in more: mesh = self.mesh(corners); self.thing(base, mat, mesh, still=still); mesh[0].release()
        for things, _ in them:
            for mat, cloth, tint, trim, cell, corners in things: mesh = self.mesh(corners); self.thing(base, mat, mesh, cloth, tint, trim, cell); mesh[0].release()
        gl.enable(moderngl.BLEND); gl.blend_func = moderngl.SRC_ALPHA, moderngl.ONE_MINUS_SRC_ALPHA; gl.disable(moderngl.CULL_FACE); ms.depth_mask = False
        for here, mesh in panes: self.draw('Glass', mesh, here, {})
        ms.depth_mask = True; gl.disable(moderngl.BLEND); gl.disable(moderngl.DEPTH_TEST); tex, deep = gl.texture(size, 4, dtype='f2'), gl.depth_texture(size); gl.copy_framebuffer(gl.framebuffer([tex], deep), ms); tex.repeat_x = tex.repeat_y = False
        tex = self.finish(tex, size, fx, deep, (t, n, fa)); a = np.frombuffer(tex.read(), np.float16).reshape(h, w, 4)[::-1, :, :3].astype(np.float32); a = np.nan_to_num(np.clip(a, 0, 1))
        a = np.where(a < 0.0031308, a * 12.92, 1.055 * np.maximum(a, 1e-9) ** (1 / 2.4) - 0.055); return Image.fromarray((a * 255 + 0.5).astype(np.uint8))

    def finish(self, source, size, fx, deep, lens):
        """PostFx.cs, with the soft shade in corners."""
        gl = self.gl; tri = gl.buffer(np.array([[-1, -1, 0, 0, 0], [3, -1, 0, 2, 0], [-1, 3, 0, 0, 2]], np.float32).tobytes()); w, h = size; t, n, f = lens; bloom, threshold, vignette, saturation, contrast, occlude = fx
        z = 1 - np.frombuffer(deep.read(alignment=1), np.float32); z = gl.texture(size, 1, z.tobytes(), dtype='f4'); z.filter = moderngl.NEAREST, moderngl.NEAREST; z.repeat_x = z.repeat_y = False  # Unity's runs the other way
        base = {'unity_MatrixVP': np.eye(4), 'unity_ObjectToWorld': np.eye(4), '_Threshold': threshold, '_Bloom': bloom, '_Vignette': vignette, '_Saturation': saturation, '_Contrast': contrast, '_Rush': 0.0, '_Occlusion': occlude, '_Dark': [1] * 4, '_Light': [1] * 4, '_Grain': 0.0, '_Fringe': 0.0,
                '_Time': [1, 20, 40, 60], '_ScreenParams': [w, h, 1 + 1 / w, 1 + 1 / h], '_View': [w / h / t, 1 / t, 1 / w, 1 / h], '_ZBufferParams': [f / n - 1, 1, (f / n - 1) / f, 1 / f]}
        def blit(shader, src, dst, extra={}, add=False, **more):
            sh = self.post[shader]; fbo = gl.framebuffer([dst]); fbo.use(); sh.use(dict(base, _MainTex_TexelSize=[1 / src.width, 1 / src.height, src.width, src.height], **more), dict(self.pictures, _MainTex=src, _ShaftTex=self.pictures['black'], _CameraDepthTexture=z, **extra))
            if add: gl.enable(moderngl.BLEND); gl.blend_func = moderngl.ONE, moderngl.ONE
            names = [n for n in ('v_vertex', 'v_texcoord') if n in sh.prog]; gl.vertex_array(sh.prog, [(tri, '3f 2f', *names)]).render(vertices=3); gl.disable(moderngl.BLEND)
        def sheet(w, h): t = gl.texture((w, h), 4, dtype='f2'); t.repeat_x = t.repeat_y = False; return t
        a, b = sheet(w // 2, h // 2), sheet(w // 2, h // 2); blit(6, source, a); blit(7, a, b, _Step=[2 / w, 0, 0, 0]); blit(7, b, a, _Step=[0, 2 / h, 0, 0]); chain, x, y = [], w // 2, h // 2
        for i in range(5): s = sheet(x, y); blit(0 if i == 0 else 1, source if i == 0 else chain[-1], s); chain.append(s); x //= 2; y //= 2
        for i in range(4, 0, -1): blit(2, chain[i], chain[i - 1], add=True)
        out = sheet(w, h); blit(3, source, out, {'_BloomTex': chain[0], '_OccludeTex': a}); return out


CLOTHES = [dict(Top=3, Legs=1, Skin=1), dict(Top=4, Legs=0, Shoes=1, Skin=3), dict(Top=2, Legs=2, Skin=4), dict(Top=1, Legs=4, Shoes=1, Skin=0), dict(Top=8, Legs=6, Shoes=3, Skin=5), dict(Top=7, Legs=1, Skin=2), dict(Top=9, Legs=2, Shoes=2, Skin=0), dict(Top=0, Legs=3, Skin=1), dict(Top=11, Legs=0, Skin=3), dict(Top=14, Legs=7, Shoes=5, Skin=2), dict(Top=10, Legs=1, Shoes=4, Skin=4), dict(Top=13, Legs=2, Shoes=1, Skin=1)]  # as in Mockups/Masks


def sheet(pictures, columns=4):
    w, h = pictures[0].size; im = Image.new('RGB', (w * columns, h * -(-len(pictures) // columns)))
    for i, p in enumerate(pictures): im.paste(p, (i % columns * w, i // columns * h))
    return im


if __name__ == '__main__':
    import masks
    what, names = sys.argv[1], sys.argv[2:] or list(masks.NAMES); kit.clear(); stage = Stage(); each = {n: dict(CLOTHES[i], Hat=HATS['Mask' + n]) for i, n in enumerate(masks.NAMES)}
    if what == 'room':
        home = [guest(each[n], p, tuple(PLAN['seats'][seat][1:])) for n, p, seat in (('Shark', 'play-couch.1', 4), ('Pumpkin', 'play-couch.0', 5), ('Gorilla', 'play-couch.2', 6), ('Telly', 'play-floor0.1', 0), ('Frog', 'play-floor2.0', 2))]
        stage.shot(home, (1600, 900), (0.45, 1.30, 2.12), (0.55, 0.66, -1.0), 52).save(os.path.join(WORK, 'game-room.png'))
    home = lambda: [guest(each[n], p, tuple(PLAN['seats'][seat][1:])) for n, p, seat in (('Shark', 'play-couch.1', 4), ('Pumpkin', 'play-couch.0', 5), ('Telly', 'play-floor0.1', 0))]
    if what == 'lobby': stage.shot(home(), (1600, 900), (0.45, 2.35, -5.75), (0.25, 0.65, 0.6), 42, own=0.0).save(os.path.join(WORK, 'game-lobby.png'))
    if what == 'lamps':
        views = ((0.3, 1.55, -2.2), (2.6, 0.95, 1.2), 72), ((-2.3, 1.5, 2.0), (1.0, 1.0, -3.0), 72), ((3.4, 1.75, -2.55), (-0.2, 1.05, -3.9), 78), ((-4.75, 1.6, -2.2), (-3.5, 1.05, 1.9), 72), ((-1.40, 1.55, -6.6), (-1.55, 1.15, -2.4), 72)
        sheet([stage.shot([], (640, 420), *v, near=True, mood=[0.5 * (n == i) for n in range(9)] if i < 9 else 'cosy') for i in (9, 0, 1, 7, 2, 3, 4, 5, 6) for v in views], len(views)).save(os.path.join(WORK, 'game-lamps.png'))
    if what == 'paint':
        stage.dye = [[0] * 4 if c == '-' else [*(int(c[i:i + 2], 16) / 255 for i in (0, 2, 4)), 1] for c in (sys.argv[2:] + ['-'] * 3)[:3]]
        views = ((0.45, 2.35, -5.75), (0.25, 0.65, 0.6), 42), ((-2.3, 1.5, 2.0), (1.0, 1.0, -3.0), 72), ((-1.40, 1.55, -6.6), (-1.55, 1.15, -2.4), 72), ((-3.4, 1.55, -1.7), (-6.5, 1.1, -1.8), 60)
        sheet([stage.shot([], (960, 540), *v, near=i > 0, mood='full') for i, v in enumerate(views)], 2).save(os.path.join(WORK, 'game-paint.png'))
    if what == 'window':
        walker = lambda x, z, a: home() + [guest(each['Frog'], 'stand', (x, z, a))]; views = (home(), (1.2, 1.5, -1.6), (4.6, 1.05, 0.3), 60, 0), (walker(4.05, -0.1, 90), (2.0, 1.5, -1.4), (4.6, 1.05, 0.1), 60, 1), (walker(4.75, -0.08, 270), (7.6, 1.55, -1.9), (4.8, 1.0, 0.2), 60, 1), (home(), (5.9, 1.5, -0.6), (4.7, 1.2, 0.2), 70, 0)
        sheet([stage.shot(g, (1280, 720), a, b, f, near=True, slid=s) for g, a, b, f, s in views], 2).save(os.path.join(WORK, 'game-window.png'))
    if what == 'kitchen': sheet([stage.shot([], (1280, 720), a, b, f, near=True, mood='full') for a, b, f in (((-4.0, 1.5, -0.6), (-3.9, 0.6, -2.7), 65), ((-3.65, 0.75, -1.6), (-4.0, 0.45, -2.6), 55))], 2).save(os.path.join(WORK, 'game-kitchen.png'))
    if what == 'yard': stage.shot([guest(each['Shark'], 'stand', (7.2, -1.2, 20)), guest(each['Frog'], 'stand', (9.4, 0.9, 250))], (1600, 900), (8.53, 5.6, -9.4), (8.53, 1.45, 1.0), 44).save(os.path.join(WORK, 'game-yard.png'))
    if what == 'treehouse':  # from Treehouse.Seen, and without what Treehouse.Open leaves out from there
        u = PLAN['treehouse'][2]; rise = lambda g, y: ([(*q[:5], (lambda c: (c.__setitem__((slice(None), 1), c[:, 1] + y), c)[1])(q[5])) for q in g[0]], [(b[0], b[1] + y, b[2], b[3]) for b in g[1]]); up = lambda n, p, x, z, a, y=u: rise(guest(each[n], p, (x, z, a)), y)
        them = [up('Shark', 'emote-wave.4', 10.55, 1.15, 200), up('Frog', 'stand', 8.9, 1.3, 120), up('Pumpkin', 'walk.1', 11.05, 3.05, 340, u * 5 / 11), guest(each['Telly'], 'stand', (9.3, -0.9, 20))]
        # Somebody in the cabin, on the porch, on the stairs' lower half, and then the whole of it from the lawn.
        views = ((10.0, 4.44, -2.94), (10.02, 2.76, 1.41), 28.7, ('TreeRoof', 'TreeNear')), ((9.71, 4.44, -2.92), (9.71, 2.76, 1.43), 28.7, ('TreeRoof', 'TreeNear')), ((10.14, 1.2, -1.5), (10.14, 1.15, 2.6), 38.5, ('TreeRoof', 'TreeNear', 'TreeFar')), ((7.4, 1.4, -3.6), (9.75, 2.35, 2.2), 56, ())
        sheet([stage.shot(them, (1280, 720), a, b, f, tree=off) for a, b, f, off in views], 2).save(os.path.join(WORK, 'game-treehouse.png'))
    if what == 'basement':
        which = [int(i) for i in sys.argv[2:]]  # only these of its pictures
        C = PLAN['cellar']; low = lambda x, y, z: (x, C[0] + y, z); some = [n for i, n in enumerate(PLAN['storage']) if i % 3 != 1]; mid = (PLAN['garage'][0] + PLAN['garage'][1]) / 2
        def down(name, pose, x, z, a, y):  # somebody who stands that low
            things, balls = guest(each[name], pose, (x, z, a)); lift = lambda c: (c.__setitem__((slice(None), 1), c[:, 1] + y), c)[1]; return [(*q[:5], lift(q[5])) for q in things], [(b[0], b[1] + y, b[2], b[3]) for b in balls]
        who = [down('Frog', 'stand', -8.6, -1.3, 60, C[0]), down('Shark', 'stand', -6.6, 0.7, 330, C[0])]; step = [down('Shark', 'stand', -6.55, -3.05, 270, C[0] / 13 * 7)]
        views = [(who, low(mid, 1.88, G_ - 2.35), low(mid, 0.72, 0.40), 2 * math.degrees(math.atan(math.tan(math.radians(43)) / (16 / 9))), dict(below='cellar', mood=m, kept=k)) for G_ in (PLAN['garage'][2],) for m, k in (('cosy', None), ('full', some), ('off', None))]
        views += [(step, (-6.45, C[0] / 13 * 7 + 1.30, -6.67), (-6.55, C[0] / 13 * 7 + 0.95, -2.62), 41, dict(below='stairs', ajar=a, near=False)) for a in (1, 0)]
        views += [([], low(-8.95, 1.45, -2.15), low(-6.95, 0.80, 1.2), 72, dict(below='in', room=False)), (who[1:], low(-9.0, 1.45, 1.35), low(-6.35, 0.72, -1.0), 72, dict(below='in', room=False)), ([], (-4.30, 1.35, -3.12), (-6.80, -1.10, -3.02), 72, dict(below='in', near=True, ajar=1)),
                  ([], low(-8.2, 1.35, -3.05), (-4.4, 0.6, -2.9), 72, dict(below='in', near=True, ajar=1)), ([], (-4.0, 1.4, 0.2), (-4.35, 0.95, -2.6), 66, dict(below='house', near=True)), ([], (-4.0, 1.4, 0.2), (-4.35, 0.95, -2.6), 66, dict(below='house', near=True, ajar=1)), ([], (-3.5, 1.45, -1.5), (-4.9, 0.6, -3.1), 66, dict(below='house', near=True, ajar=1))]
        sheet([stage.shot(g, (1280, 720), a, b, f, **more) for i, (g, a, b, f, more) in enumerate(views) if not which or i in which], 3 if not which else 2).save(os.path.join(WORK, 'game-basement.png'))
    if what == 'garage':
        G = PLAN['garage']; px, pz = G[8], G[9]; rack = [(0, px + 0.5, pz + 0.05)] + [(n, px - 0.495 - 0.0497 * r, pz + (c - r / 2) * 0.0574) for n, r, c in ((1, 0, 0), (9, 1, 0), (2, 1, 1), (3, 2, 0), (8, 2, 1), (10, 2, 2), (11, 3, 0), (7, 3, 1), (14, 3, 2), (4, 3, 3), (5, 4, 0), (13, 4, 1), (15, 4, 2), (6, 4, 3), (12, 4, 4))]
        mid = (G[0] + G[1]) / 2; views = [((mid, 1.95, G[2] - 2.35), (mid, 0.80, pz + 0.35), 55, 'cosy', True), ((-5.9, 1.6, -1.9), (-8.6, 0.9, 1.2), 72, 'cosy', True), ((-3.4, 1.55, -1.7), (-6.5, 1.1, -1.8), 60, 'cosy', True), ((px + 1.42, 1.18, pz + 0.03), (px + 0.1, 0.74, pz + 0.05), 46, 'cosy', True), ((px, 2.3, pz - 0.01), (px, 0.74, pz), 52, 'cosy', False), ((mid, 1.95, G[2] - 2.35), (mid, 0.80, pz + 0.35), 55, [0.5] * 6 + [0, 0.5], True), ((mid, 1.95, G[2] - 2.35), (mid, 0.80, pz + 0.35), 55, 'full', True), ((-3.2, 1.5, 1.6), (-4.6, 0.9, -1.9), 70, 'cosy', True)]
        walkers = [guest(each['Shark'], 'stand', (-6.3, 0.4, 250)), guest(each['Frog'], 'stand', (-9.0, -1.2, 40))]
        sheet([stage.shot(walkers if i < 6 and i != 4 else [], (960, 540), a, b, f, near=True, mood=m, lamp=l, pool=rack) for i, (a, b, f, m, l) in enumerate(views)], 2).save(os.path.join(WORK, 'game-garage.png'))
    if what == 'attic':
        G, U = PLAN['garage'], PLAN['attic'][0]; mid = (G[0] + G[1]) / 2; hx, hz = (PLAN['attic'][3] + PLAN['attic'][4]) / 2, (PLAN['attic'][5] + PLAN['attic'][6]) / 2; who = dict(who=each['Shark'] if 'mask' in sys.argv else CLOTHES[0], pose='emote-flex.2' if 'emote-flex.2' in people.POSES else 'stand')
        full, some = [(i, False) for i in range(9)], [(i, i > 3) for i in range(9)]; all_, new, shut = dict(who, down=1, trophies=full), dict(who, down=1, trophies=some), dict(who, down=0, trophies=some, seam=True)
        shots = [((mid, U + 1.5, G[2] - 2.45), (mid, U + 1.02, -0.1), 55, all_), ((mid, U + 1.5, G[2] - 2.45), (mid, U + 1.02, -0.1), 55, new), ((-9.4, U + 1.15, -1.6), (-7.2, U + 0.75, 1.4), 72, all_), ((-6.7, U + 1.15, 1.2), (-8.6, U + 0.5, -1.6), 72, all_), ((-7.85, U + 1.15, 0.1), (-7.85, U + 0.95, 1.7), 60, all_), ((-9.0, U + 1.05, 0.5), (-10.0, U + 0.6, 0.44), 60, all_),
                 ((mid, 1.95, G[2] - 2.35), (mid, 0.80, G[9] + 0.35), 55, new), ((-6.2, 1.25, -0.6), (-8.6, 1.7, -1.7), 72, new), ((-6.4, 1.25, -0.9), (hx, 2.5, hz), 60, shut), ((-7.3, 1.2, hz), (hx - 0.6, 2.9, hz + 0.3), 72, new), ((-9.5, U + 1.15, -0.7), (hx, U - 0.6, hz), 72, all_), ((-3.4, 1.55, -1.7), (-6.5, 1.1, -1.8), 60, new), ((-4.6, 1.5, -1.75), (-7.5, 2.0, -1.65), 50, new)]
        few = [int(a) for a in sys.argv[2:] if a.isdigit()] or range(len(shots)); walk = lambda up: [guest(each['Frog'], 'stand', (-7.4, 0.2, 200))] if not up else []
        sheet([stage.shot(walk(shots[i][0][1] > U), (960, 540), *shots[i][:3], near=True, attic=shots[i][3]) for i in few], min(len(few), 2)).save(os.path.join(WORK, 'game-attic.png'))
    if what == 'pool':  # how they hold the cue, wherever the ball lies
        px, pz = PLAN['garage'][8:10]; shots = []
        for n, (name, k) in enumerate((('cue', 0), ('break.1', 0), *((q + '.2', 0) for q in ('break', 'middle', 'rail', 'corner', 'long', 'side')), ('break.3', 0), ('end.2', 0), ('end2.2', 0), ('end3.2', 1), ('end4.2', 1), ('corner.3', 0), ('rail.2', 1), ('middle.2', 1))):
            o = each[('Shark', 'Frog', 'Pumpkin', 'Telly')[n % 4]] if n % 2 else CLOTHES[n % 5]; P = people.POSES['pool-' + name] if name != 'cue' else people.POSES['cue']; x, z, a = P.get('stands', (px + 1.6, pz - 0.4, 270)); who = guest(o, 'pool-' + name if name != 'cue' else 'cue', (x, z, a)); more = []
            if 'cue' in P: m = standing(x, z, 0, a) @ people.placed(P['cue']); more = [(q.rsplit('_', 1)[1], game.flat(me, m @ own), 0.0) for q, me, own in game.fetch('Den/Pool.fbx') if q.startswith('Cue0_')]
            f = math.radians(a + (70 if k == 0 else -75)); mx, mz = x + 0.35 * math.sin(math.radians(a)), z + 0.35 * math.cos(math.radians(a)); shots.append(stage.shot([who], (640, 480), (mx + 1.75 * math.sin(f), 1.45, mz + 1.75 * math.cos(f)), (mx, 0.78, mz), 48, near=True, mood='full', lamp=False, pool=[(0, *P['ball'])] if 'ball' in P else (), more=more))
        sheet(shots + shots[-1:] * (-len(shots) % 4), 4).save(os.path.join(WORK, 'game-pool.png'))
    if what == 'foosball':
        px, pz = PLAN['garage'][8:10]; shots = []; play = dict(slid=((0.3, -0.5, 0.6, -0.2), (-0.6, 0.2, -0.4, 0.8)), tilt=((0, 0, -1.0, 1.2), (0, 0.1, 0, 0)), ball=(0.03, 0.12), score=(2, 4))
        for s, above, foos in ((-1, 0, play), (1, 0, play), (-1, 1, play), (-1, 0, dict(play, ball=(0.35, -0.435)))):  # Lookout.Foosball
            n, who = ('across', 'Frog') if s < 0 else ('middle', 'Shark'); wide, tall = (0.72, 0.50) if above else (0.70, 0.46)
            shots.append(stage.shot([guest(each[who], 'foosball-' + n, tuple(people.POSES['foosball-' + n]['stands']))], (960, 540), (px, 2.46 if above else 2.36, pz - s * (0.30 if above else 0.80)), (px, 0.74, pz - s * (0.02 if above else 0.11)), 2 * math.degrees(math.atan(max(tall, wide * 9 / 16))), near=True, lamp=False, foos=foos))
        for n in ('on', 'middle', 'own', 'front', 'pushed', 'pulled', 'across', 'over'):
            P = people.POSES['foosball-' + n]; x, z, a = P['stands']; side, by, at = P['rods']; s = 1 if z > pz else -1; idle = (0.2, -0.3, 0.1, 0.5); rows = [idle, idle]; rows[int(side)] = (by,) * 4
            shots.append(stage.shot([guest(CLOTHES[len(shots) % 5], 'foosball-' + n, (x, z, a))], (960, 540), (x + 1.45, 1.55, z + s * 0.75), (x - 0.1, 0.72, z - s * 0.35), 50, near=True, mood='full', lamp=False, foos=dict(play, slid=rows, tilt=((0,) * 4,) * 2, ball=(at, 0.0))))
        sheet(shots, 2).save(os.path.join(WORK, 'game-foosball.png'))
    if what in ('hockey', 'flip'):
        px, pz = PLAN['garage'][8:10]; near, far = [people.POSES['hockey-' + n] for n in ('home', 'across')]; shots = []; ice = lambda a, b, p=(px + 0.1, pz - 0.08): [('Puck', *p), ('Mallet0', *a['mallets'][0]), ('Mallet1', *b['mallets'][0])]
        if what == 'hockey':
            for s, fov in ((1, 47), (-1, 47)): shots.append(stage.shot([guest(each['Shark'], 'hockey-home', tuple(near['stands'])) if s < 0 else guest(each['Frog'], 'hockey-across', tuple(far['stands']))], (960, 540), (px + s * 2.05, 1.64, pz), (px + s * 0.12, 0.70, pz), fov, near=True, ice=ice(near, far)))
            for n in ('near', 'on', 'home', 'left', 'right', 'far', 'over', 'across'):
                P = people.POSES['hockey-' + n]; x, z, a = P['stands']; s = 1 if x > px else -1; shots.append(stage.shot([guest(CLOTHES[len(shots) % 5], 'hockey-' + n, (x, z, a))], (960, 540), (x - s * 0.5, 1.45, pz - 1.9), (x - s * 0.45, 0.75, pz), 50, near=True, mood='full', lamp=False, ice=[('Mallet0' if s > 0 else 'Mallet1', *P['mallets'][0])]))
        else:
            rack = [(0, px + 0.5, pz + 0.05), (1, px - 0.4, pz), (9, px - 0.45, pz + 0.03), (8, px - 0.45, pz - 0.03)]
            for by, tip, up, top in ((0, 0, 0, 0), (0, 0, 0.24, 0), (40, 1, 0.24, 0), (88, 0, 0.24, 0), (-50, -1, 0.24, 1), (0, 0, 0, 1)): shots.append(stage.shot([], (960, 540), (px + 1.75, 1.70, pz - 1.35), (px, 0.82, pz), 68, near=True, pool=rack, ice=ice(near, far) if top else None, axle=(by, tip, up)))
            for by, up in ((0, 0.24), (70, 0.24)): shots.append(stage.shot([], (960, 540), (px + 1.75, 1.70, pz - 1.35), (px, 0.82, pz), 68, near=True, foos=dict(slid=((1,) * 4, (-1,) * 4), tilt=((0,) * 4,) * 2, ball=(0, 0), score=(1, 0)), axle=(by, 0, up)))  # the rods are pushed in for that
        sheet(shots, 2).save(os.path.join(WORK, f'game-{what}.png'))
    if what == 'masks': sheet([stage.shot([guest(each[n], 'stand', (0, 0, -24))], (520, 560), (0, 1.32, 2.6), (0, 1.085, 0), 15.5) for n in names], min(4, len(names))).save(os.path.join(WORK, 'game-masks.png'))
    if what == 'street':
        looks = [dict(at_=(-1.9, 1.5, 0.6), to=(-3.0, 1.35, 6), door=1.0), dict(at_=(-1.2, 1.5, -1.8), to=(-2.3, 1.2, 2.5), door=1.0), dict(at_=(0.45, 2.35, -5.75), to=(0.25, 0.65, 0.6), fov=42, door=1.0, own=0.0, near=False), dict(at_=(-7.6, 1.5, 0.6), to=(-8.6, 1.3, 6)), dict(at_=(8.5, 1.5, 0.5), to=(12, 2.4, 8)), dict(at_=(3.0, 1.5, 0.9), to=(8, 1.4, 0.2), door=0.0, slid=1.0)]
        sheet([stage.shot([], (960, 540), l.pop('at_'), l.pop('to'), l.pop('fov', 70), **{'near': True, **l}) for l in looks], 3).save(os.path.join(WORK, 'game-street.png'))
