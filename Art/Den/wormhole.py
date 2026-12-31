"""Wormhole shipping at the front door as the game shows it, without Unity: its own shaders (Den.shader with Worm.cginc, DenWorm*.shader), models, and every moment of it as the rules have it.

    dotnet run --project ../../Tools/KidPoses     where everything is by when, first: work/worm.json
    python3 wormhole.py 0.5 1.6 2.4 4.1 [small]   those seconds of it, from where the game looks at them: work/game-wormhole.png
    python3 wormhole.py eyes 0.5 2.4              the same through their own eyes: work/game-wormeyes.png

Needs what ingame.py needs. What DenWormhole.cs, DenShop.cs and DenRoom.cs do is done again here: change it in both.
"""
import json
import moderngl, numpy as np
import ingame, people
from ingame import HERE, Image, WORK, game, kit, math, os, sys

FRAMES = json.load(open(os.path.join(WORK, 'worm.json')))
OPENS, LETGO, CAUGHT, SHUT, WALKS = 0.85, 1.30, 4.35, 5.02, 5.30; SWALLOWED, COMES, ARRIVES = LETGO + 0.75, CAUGHT - 0.95, CAUGHT - 0.42  # Sim/Wormhole.cs
C = np.array([-2.30, 1.00, 2.475]); WIDE = 0.415; PARCEL = (0.34, 0.20, 0.25)
ME = dict(Hair=3, Dye=4, Top=8, Legs=1, Shoes=1, Skin=3)
ease = lambda a, b, t: (lambda q: q * q * (3 - 2 * q))(min(1, max(0, (t - a) / (b - a)))); mix = lambda a, b, k: a + (b - a) * k


def turned(q):
    x, y, z, w = q; return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def place(p, r=np.eye(3), size=1.0): m = np.eye(4); m[:3, :3] = r * size; m[:3, 3] = p; return m


def euler(x=0, y=0, z=0):  # Unity's Quaternion.Euler: z first, then x, then y
    cx, sx, cy, sy, cz, sz = [f(math.radians(a)) for a in (x, y, z) for f in (math.cos, math.sin)]
    return np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]) @ np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]]) @ np.array([[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]])


def camera(t, shake):  # DenRoom.Aim: Shot.Wormhole
    v = lambda *p: np.array(p, float)
    if t <= SWALLOWED + 0.02: k = ease(-1, SWALLOWED + 0.6, t); at, to, fov = mix(v(-0.52, 1.30, 0.62), v(-0.72, 1.24, 0.78), k), v(-2.24, 1.00, 2.42), 46.0
    else: k = ease(SWALLOWED - 0.8, WALKS, t); at, to, fov = mix(v(0.62, 1.66, -1.22), v(0.30, 1.56, -0.86), k), mix(v(-1.86, 1.00, 2.10), v(-1.98, 0.99, 2.10), k), mix(52.0, 48.0, k)
    return at, to + shake * np.array([math.sin(t * 61), math.sin(t * 77 + 1), 0]), fov


class Stage(ingame.Stage):
    def __init__(self):
        super().__init__(); gl = self.gl; gl.gc_mode = 'auto'
        self.hole, self.glow = game.Shader(gl, 'Den/DenWormHole.shader'), game.Shader(gl, 'Den/DenWormGlow.shader'); self.air = [game.Shader(gl, 'Den/DenWormAir.shader', i) for i in range(4)]
        self.spots = np.array([C + [-0.15 if i % 2 == 0 else 0.15, -0.15 if i < 2 else 0.15, -0.13] for i in range(4)]); t, n, f = 1 / math.tan(math.radians(76)), 0.04, 14.0
        self.sees = [np.array([[t, 0, 0, 0], [0, t, 0, 0], [0, 0, -(f + n) / (f - n), -2 * f * n / (f - n)], [0, 0, -1, 0]]) @ np.array([[-1, 0, 0, s[0]], [0, 1, 0, -s[1]], [0, 0, 1, -s[2]], [0, 0, 0, 1]], float) for s in self.spots]; self.shade = {}
        for name, big in (('_WormStill', 2048), ('_WormMoves', 1536)): tex = gl.texture((big, big), 1, dtype='f4'); tex.filter = moderngl.LINEAR, moderngl.LINEAR; tex.repeat_x = tex.repeat_y = False; self.pictures[name] = tex; self.shade[name] = gl.framebuffer([tex], gl.depth_renderbuffer((big, big)))
        self.cast('_WormStill', [(mesh, np.eye(4)) for (part, mat), mesh in self.furnish() if mat not in ('Sky', 'Pane', 'Glass')])
        self.leaf = [(name.rsplit('_', 1)[1], self.mesh(ingame.lit(me, own))) for name, me, own in game.fetch('Den/Door.fbx')]; self.post_ = {}
        for name, me, own in game.fetch('Den/Mail.fbx'): self.post_.setdefault(name.rsplit('_', 1)[0], []).append((name.rsplit('_', 1)[1], self.mesh(game.flat(me, own))))
        rows = []  # DenWormhole.Sheet: where, which corner, what kind, and which of those
        def quad(kind, i, wide, z): rows.extend([x * wide, y * wide, z, x, y, kind, i] for x, y in ((-1, -1), (1, 1), (1, -1), (-1, -1), (-1, 1), (1, 1)))
        quad(0, 0, 0.62, 0); self.sheet = gl.buffer(np.array(rows, 'f4').tobytes()), len(rows); rows.clear(); quad(0, 0, 1.7, -0.05); [quad(kind, i, 0, -0.05) for kind, n in ((1, 150), (2, 90), (3, 46)) for i in range(n)]; self.around = gl.buffer(np.array(rows, 'f4').tobytes()), len(rows)
        self.whole = gl.buffer(np.array([(x, y, 0, x / 2 + 0.5, y / 2 + 0.5) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, -1), (1, 1), (-1, 1))], 'f4').tobytes()), 6

    def run(self, shader, mesh, stride, offsets, values, pictures={}):
        shader.use(values, dict(self.pictures, **pictures)); names = sorted((offsets[n.replace('v_', '', 1)][0], offsets[n.replace('v_', '', 1)][1], n) for n in shader.prog if isinstance(shader.prog[n], moderngl.Attribute)); fmt, at = [], 0
        for off, size, n in names: fmt += [f'{off - at}x'] * (off > at) + [f'{size}f']; at = off + size * 4
        fmt += [f'{stride - at}x'] * (stride > at); vao = self.gl.vertex_array(shader.prog, [(mesh[0], ' '.join(fmt), *(n for _, _, n in names))]); vao.render(vertices=mesh[1]); vao.release()

    def cast(self, name, meshes):
        gl, fbo = self.gl, self.shade[name]; fbo.use(); fbo.clear(99.0); gl.enable(moderngl.DEPTH_TEST); gl.disable(moderngl.CULL_FACE | moderngl.BLEND); big = fbo.width // 2
        for i, (s, m) in enumerate(zip(self.spots, self.sees)):
            fbo.viewport = fbo.scissor = (i % 2 * big, i // 2 * big, big, big)
            for mesh, at in meshes: self.run(self.air[0], mesh, 56, {'vertex': (0, 3)}, {'_WormSee': m, '_WormFrom': [*s, 1], 'unity_ObjectToWorld': at})
        fbo.scissor = None; fbo.viewport = (0, 0, fbo.width, fbo.height)

    def mail(self, f, axis):
        """[(corners, material, where, glow)] of the envelope and the parcel: DenShop.Carry, and Wormhole.Taken and Given."""
        t = f['t']; out = []; shine = lambda d: [*((np.array(f['inner']) + f['outer']) * 0.5 * (1 - math.exp(-0.55 * d))), 1.0]
        if t < SWALLOWED:
            q = (f if t < LETGO else FRAMES[int(LETGO * 30)])['letter']; at, r, size, d = np.array(q[:3]), turned(q[3:]), 1.0, 0.0
            if t >= LETGO: k = (t - LETGO) / 0.75; d = 5 * (max(0, k - 0.22) / 0.78) ** 2; a = 9 * k * k; at = mix(at, C + axis * d + (0.17 * math.sin(min(1, k * 1.5) * math.pi) + 0.05 * k) * np.array([math.cos(a), math.sin(a), 0]), ease(0, 0.4, k)); r = euler(500 * k * k, 160 * k, 700 * k * k) @ r; size = mix(1, 0.55, k)
            out += [(m, mat, place(at, r, size), shine(d)) for mat, m in self.post_['Envelope']]
        if t > COMES:
            q = f['box']; at, r, size, d = np.array(q[:3]), turned(q[3:]), 1.0, 0.0; up = np.array([0, PARCEL[1] / 2, 0])
            if t < CAUGHT:
                left = 1 - (t - COMES) / (CAUGHT - COMES)
                if t < ARRIVES: k = (t - COMES) / (ARRIVES - COMES); d = 6.5 * (1 - k) ** 1.7; mid = C + axis * d + 0.10 * (1 - k) * np.array([math.cos(9 * k), math.sin(9 * k), 0]); size = 0.55 + 0.45 * k
                else: k = (t - ARRIVES) / (CAUGHT - ARRIVES); mid = mix(C, at + r @ up, k) + [0, 0.30 * k * (1 - k), 0]
                r = r @ euler(620 * left ** 1.2, 260 * left, 330 * left); at = mid - r @ up * size
            root = place(at, r, size); w, h, deep = PARCEL
            for name, m in (('Parcel', np.eye(4)), ('FlapL', place((-w / 2, h, 0))), ('FlapR', place((w / 2, h, 0))), ('FlapF', place((0, h, deep / 2))), ('FlapB', place((0, h, -deep / 2)))): out += [(mesh, mat, root @ m, shine(d)) for mat, mesh in self.post_[name]]
        return out

    def look(self, t, size, eyes=False):
        gl = self.gl; w, h = size; f = FRAMES[min(len(FRAMES) - 1, round(t * 30))]; t = f['t']; open_, power, turn, flown, gives, hot, shake = f['worm']; at_, to, fov = camera(t, shake)
        people.POSES['worm'] = f; things, balls = ingame.guest(ME, 'worm', tuple(f['stands'])); mine = [(*m[:5], self.mesh(m[5])) for m in things]
        if eyes: at_, to, fov = np.array([balls[0][0], balls[0][1] + 0.02, balls[0][2] + 0.13]), C + [0, -0.03, 0], 70.0
        ahead = to - at_; ahead /= np.linalg.norm(ahead); r = np.cross((0, 1, 0), ahead); r /= np.linalg.norm(r); u = np.cross(ahead, r)
        view = np.eye(4); view[0, :3], view[1, :3], view[2, :3] = r, u, -ahead; view[:3, 3] = -view[:3, :3] @ at_; n, fa, k = 0.08, 60.0, 1 / math.tan(math.radians(fov) / 2); proj = np.array([[k * h / w, 0, 0, 0], [0, k, 0, 0], [0, 0, -(fa + n) / (fa - n), -2 * fa * n / (fa - n)], [0, 0, -1, 0]]); VP = proj @ view
        axis = C - at_; axis = axis / np.linalg.norm(axis) * 0.86 + [0, 0, 0.14]; axis /= np.linalg.norm(axis); post = self.mail(f, axis); self.cast('_WormMoves', [(m[-1], np.eye(4)) for m in mine])
        base = {'unity_MatrixVP': VP, 'unity_ObjectToWorld': np.eye(4), 'unity_WorldToObject': np.eye(4), '_WorldSpaceCameraPos': list(at_), '_Time': [1, 20, 40, 60], **ingame.lamps('cosy'), '_DenTv': [0.62, 0.36, 0.45, 0], '_DenTv2': [0.62, 0.36, 0.45, 0], '_DenFlash': [0] * 4, '_DenBox': [0] * 4, '_DenCount': float(len(balls)), '_DenBalls': balls,
                '_DenBed': [-5.5, -6.1, -3.76, -4.36], '_DenStands': 0.0, '_DenMoved': [0] * 4, '_DenDye': self.dye, '_DenStage': [0] * 4, '_DenHearth': 1.0, '_DenGarage': 0.0, '_DenAttic': 0.0, '_DenPool': [[0] * 4] * 24, '_Turned': 0.0, '_DenStowed': 0.0,
                '_WormAt': [*C, power * (5 + 2 * gives)], '_WormIn': [*f['inner'], 0], '_WormOut': [*f['outer'], 0], '_WormTurn': [turn, ease(0.2, 0.9, open_), flown, hot], '_WormHole': [open_, WIDE, WIDE, t], '_WormAxis': [*axis, power], '_WormSlot': [C[0], 0.942, 0.135, 0.013], '_WormTimes': [t - ARRIVES, t - SHUT, 1 - 2 * gives, 0],
                '_WormSpots': [[*s, 1] for s in self.spots], '_WormSees': np.array([m.T for m in self.sees]).T}
        base.update(self.outside(size, at_, view, proj, 1.0)); moved = lambda m: dict(base, unity_ObjectToWorld=m, unity_WorldToObject=np.linalg.inv(m)); sheet = {'vertex': (0, 3), 'corner': (12, 2), 'which': (20, 2)}
        ms = gl.framebuffer([gl.renderbuffer(size, 4, samples=4, dtype='f2')], gl.depth_renderbuffer(size, samples=4)); ms.use(); ms.clear(0.0002, 0.0002, 0.0008, 1); gl.enable(moderngl.DEPTH_TEST); gl.disable(moderngl.BLEND | moderngl.CULL_FACE); gl.front_face = 'ccw'; gl.cull_face = 'back'
        self.run(self.hole, self.sheet, 28, sheet, moved(place(C))); gl.enable(moderngl.CULL_FACE)
        for (part, mat), mesh in self.furnish(): self.thing(base, 'Sky' if part == 'Sky' or mat == 'Pane' else mat, mesh, still=1.0)
        for mat, mesh in self.leaf: self.thing(moved(place((-2.76, 0, 2.54))), 'Sky' if mat == 'Pane' else mat, mesh, still=0.03)
        for mat, cloth, tint, trim, cell, mesh in mine:
            if not eyes or mat not in ('Hair', 'Skin', 'Eyes'): self.thing(base, mat, mesh, cloth, tint, trim, cell)
        for mesh, mat, where, glow in post:
            was = self.draw; self.draw = lambda shader, mesh, values, pictures: was(shader, mesh, dict(values, _Glow=[*glow[:3], values['_Glow'][3]]), pictures); self.thing(moved(where), mat, mesh); self.draw = was
        gl.disable(moderngl.CULL_FACE); gl.enable(moderngl.BLEND); gl.blend_func = moderngl.ONE, moderngl.ONE; ms.depth_mask = False; self.run(self.glow, self.around, 28, sheet, moved(place(C))); ms.depth_mask = True; gl.disable(moderngl.BLEND | moderngl.DEPTH_TEST)
        tex, deep = gl.texture(size, 4, dtype='f2'), gl.depth_texture(size); gl.copy_framebuffer(gl.framebuffer([tex], deep), ms); tex.repeat_x = tex.repeat_y = False; deep.compare_func = ''; full = {'vertex': (0, 3), 'texcoord': (12, 2)}
        half = [gl.texture((w // 2, h // 2), 4, dtype='f2') for _ in range(2)]
        for q in half: q.repeat_x = q.repeat_y = False
        flat = dict(base, unity_MatrixVP=np.eye(4), unity_ObjectToWorld=np.eye(4), _WormBack=np.linalg.inv(VP), _WormAhead=[*ahead, 0], _MainTex_TexelSize=[2 / w, 2 / h, w / 2, h / 2], _ZBufferParams=[(1 - fa / n) / 1, fa / n, (1 - fa / n) / fa, 1 / n])  # Direct3D without its depth turned round, which is what these pictures have
        gl.framebuffer([half[0]]).use(); self.run(self.air[1], self.whole, 20, full, flat, {'_CameraDepthTexture': deep}); gl.framebuffer([half[1]]).use(); self.run(self.air[2], self.whole, 20, full, flat, {'_MainTex': half[0]})
        gl.framebuffer([tex]).use(); gl.enable(moderngl.BLEND); self.run(self.air[3], self.whole, 20, full, flat, {'_MainTex': half[1]}); gl.disable(moderngl.BLEND)
        for m in mine: m[-1][0].release()
        out = self.finish(tex, size, (0.55, 0.8, 0.42, 1.08, 0.18, 0.35), deep, (k, n, fa)); a = np.nan_to_num(np.clip(np.frombuffer(out.read(), np.float16).reshape(h, w, 4)[::-1, :, :3].astype(np.float32), 0, 1)); a = np.where(a < 0.0031308, a * 12.92, 1.055 * np.maximum(a, 1e-9) ** (1 / 2.4) - 0.055)
        return Image.fromarray((a * 255 + 0.5).astype(np.uint8))


if __name__ == '__main__':
    kit.clear(); stage = Stage(); eyes = 'eyes' in sys.argv; times = [float(a) for a in sys.argv[1:] if a not in ('eyes', 'small')] or [0.5, 1.2, 1.7, 2.6, 3.8, 4.1, 4.5, 5.0]
    shots = [stage.look(t, (800, 450) if 'small' in sys.argv else (1280, 720), eyes) for t in times]; ingame.sheet(shots, min(2, len(shots))).save(os.path.join(WORK, 'game-wormeyes.png' if eyes else 'game-wormhole.png'))
