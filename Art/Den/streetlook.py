"""The street as the game shows it, without Unity: its own shaders (Street.shader, StreetSky.shader), models and places, with cars and people wherever Tools/StreetPoses had them.

    python3 streetlook.py NAME...      a few looks at it (LOOKS, below), in work/: street-NAME.png
    python3 streetlook.py all

Needs what ingame.py needs. work/street.json is what Tools/StreetPoses writes: without it the street is empty.
"""
import importlib.util, json
from base import *
import moderngl
from PIL import Image
spec = importlib.util.spec_from_file_location('handoff_look', os.path.join(HERE, '..', 'TheHandoff', 'look.py')); game = importlib.util.module_from_spec(spec); spec.loader.exec_module(game)

# Where from, where to, how wide.
LOOKS = {'door': ((-2.3, 1.55, 2.2), (-3.4, 1.3, 16), 70), 'left': ((-2.6, 1.55, 3.0), (-20, 1.4, 16), 70), 'right': ((-2.0, 1.55, 3.0), (18, 1.0, 14), 70), 'drive': ((-7.9, 1.55, 2.4), (-7.9, 1.2, 16), 70), 'bed': ((-6.0, 1.5, -5.5), (-20, 1.4, -4.5), 70),
         'yard': ((8.5, 1.55, 1.0), (14, 2.4, 9), 70), 'yardback': ((8.5, 1.55, 3.0), (6, 2.6, -12), 70), 'above': ((-2, 9, 4), (-6, 0, 24), 70), 'high': ((0, 45, -40), (0, 0, 20), 60), 'close': ((-6.3, 1.2, 8.6), (-4.2, 0.7, 11.2), 60), 'car': ((-7.5, 1.3, 9.5), (-8.6, 0.4, 14.65), 55), 'mouth': ((-5, 16, 20), (-5.1, 0, 21), 70), 'corner': ((-6, 1.6, 9.5), (-9, 0, 20), 75)}
LEAFY = ('Tree', 'Far', 'Big', 'Bush', 'Flow', 'Pine', 'Boar')


def corners(me, own):
    a = game.flat(me, own); n = len(me.loop_triangles); li = np.empty(n * 3, np.int32); me.loop_triangles.foreach_get('loops', li); uv = np.empty(len(me.loops) * 2, np.float32); me.uv_layers[1].data.foreach_get('uv', uv); a[:, 12:14] = uv.reshape(-1, 2)[li]; return a


class Street(game.Stage):
    def __init__(self, gl=None):
        self.gl = gl or moderngl.create_standalone_context(backend='egl'); self.pictures = {'black': self.gl.texture((1, 1), 4, b'\0\0\0\xff')}
        self.shaders = {'Street': game.Shader(self.gl, 'Den/Street.shader'), 'Sky': game.Shader(self.gl, 'Den/StreetSky.shader')}
        self.models = {n.split('_')[0]: self.mesh(corners(me, own)) for n, me, own in game.fetch('Den/Street.fbx')}; self.things, self.lamps = [], []
        for l in open(os.path.join(game.RES, 'Den', 'StreetPlan.txt')):
            w = l.split()
            if w[0] == 'lamp': self.lamps.append([*map(float, w[1:4]), 1.0])
            elif w[0] != '#': self.things.append((w[0], [float(v) for v in w[1:6]], '#' + w[6], '#' + w[7], float(w[8]), w[9]))
        self.box = self.mesh(np.array([[*(v[k] * 300 for k in range(3)), 0, 0, 0, 1, 1, 1, 1, 0, 0, 0, 0] for f in range(6) for v in (lambda a, s: [np.insert([q, r], a, s) for q, r in ((-1, -1), (1, -1), (1, 1), (-1, -1), (1, 1), (-1, 1))])(f // 2, f % 2 * 2 - 1)], np.float32))

    def seen(self, size, eye, view, proj, moving=None, t=1.0):
        """What the street's camera draws, as a texture in linear light."""
        gl = self.gl; moving = moving or {'cars': [], 'folk': []}; eye = np.array(eye, float); lamps = sorted(self.lamps, key=lambda l: np.hypot(l[0] - eye[0], l[2] - eye[2]))[:16]; cars, sizes, folk = [], [], []
        def at_(x, y, z, a, k): c, s = math.cos(math.radians(a)) * k, math.sin(math.radians(a)) * k; return np.array([[c, 0, s, x], [0, k, 0, y], [-s, 0, c, z], [0, 0, 0, 1]], float)
        for c in sorted(moving['cars'], key=lambda c: np.hypot(c['at'][0] - eye[0], c['at'][2] - eye[2]))[:8]: cars.append([*c['at'], math.radians(c['turn'])]); sizes.append([0.95, 2.1, 1.0, 1.0])
        for c in sorted(moving['folk'], key=lambda c: np.hypot(c['at'][0] - eye[0], c['at'][2] - eye[2]))[:10]: folk.append([*c['at'], 0.4])
        base = {'unity_MatrixVP': proj @ view, 'unity_ObjectToWorld': np.eye(4), 'unity_WorldToObject': np.eye(4), '_WorldSpaceCameraPos': list(eye), '_Time': [t / 20, t, t * 2, t * 3], '_StreetLamps': lamps, '_StreetCars': cars or [[0] * 4], '_StreetSizes': sizes or [[0] * 4], '_StreetFolk': folk or [[0] * 4]}
        ms = gl.framebuffer([gl.renderbuffer(size, 4, samples=4, dtype='f2')], gl.depth_renderbuffer(size, samples=4)); ms.use(); ms.clear(0, 0, 0, 1); gl.enable(moderngl.DEPTH_TEST); gl.disable(moderngl.BLEND); gl.disable(moderngl.CULL_FACE); gl.front_face = 'ccw'; gl.cull_face = 'back'
        ms.depth_mask = False; self.draw('Sky', self.box, dict(base, unity_ObjectToWorld=np.array([[1, 0, 0, eye[0]], [0, 1, 0, eye[1]], [0, 0, 1, eye[2]], [0, 0, 0, 1]], float)), {'_Main': self.load('Den/Outside', True, True)}); ms.depth_mask = True
        def one(model, m, tint, trim, of, walk): (gl.disable if model[:4] in LEAFY or model[:3] == 'Far' else gl.enable)(moderngl.CULL_FACE); self.draw('Street', self.models[model], dict(base, unity_ObjectToWorld=m, unity_WorldToObject=np.linalg.inv(m), _Tint=game.lin(tint), _Trim=game.lin(trim), _Of=of, _Walk=walk), {})
        yard = 4.86 < eye[0] < 12.2 and -4.4 < eye[2] < 5.2
        for model, (x, y, z, a, k), tint, trim, seed, flag in self.things:
            if flag != 'yard' or not yard: one(model, at_(x, y, z, a, k), tint, trim, [0 if model == 'Land' else seed, 1, 1 if flag == 'parked' else 0, 0], [0] * 4)
        for c in moving['cars']: one(c['model'], at_(*c['at'], c['turn'], 1), c['tint'], '#ffffff', [0.5, c['there'], 1, c['brake']], [c['rolled'], 0, 0, 1])
        for c in moving['folk']: one(c['model'], at_(*c['at'], c['turn'], 1), c['tint'], c['trim'], [c['seed'], c['there'], c['kind'], 0], [c['step'], c['swing'], c['elbow'], 0])
        gl.disable(moderngl.CULL_FACE); tex = gl.texture(size, 4, dtype='f2'); gl.copy_framebuffer(gl.framebuffer([tex]), ms); tex.repeat_x = tex.repeat_y = False; return tex


def camera(size, at_, to, fov, near=0.1, far=1000.0):
    w, h = size; at_, to = np.array(at_, float), np.array(to, float); f = to - at_; f /= np.linalg.norm(f); r = np.cross((0, 1, 0), f); r /= np.linalg.norm(r); u = np.cross(f, r); view = np.eye(4); view[0, :3], view[1, :3], view[2, :3] = r, u, -f; view[:3, 3] = -view[:3, :3] @ at_
    t = 1 / math.tan(math.radians(fov) / 2); return view, np.array([[t * h / w, 0, 0, 0], [0, t, 0, 0], [0, 0, -(far + near) / (far - near), -2 * far * near / (far - near)], [0, 0, -1, 0]])


def save(tex, size, path):
    a = np.frombuffer(tex.read(), np.float16).reshape(size[1], size[0], 4)[::-1, :, :3].astype(np.float32); a = np.nan_to_num(np.clip(a, 0, 1)); a = np.where(a < 0.0031308, a * 12.92, 1.055 * np.maximum(a, 1e-9) ** (1 / 2.4) - 0.055); Image.fromarray((a * 255 + 0.5).astype(np.uint8)).save(path)


if __name__ == '__main__':
    kit.clear(); street = Street(); size = (1280, 720); path = os.path.join(WORK, 'street.json'); moving = json.load(open(path)) if os.path.exists(path) else None
    for name in (LOOKS if 'all' in sys.argv else sys.argv[1:]):
        at_, to, fov = LOOKS[name]; out = os.path.join(WORK, f'street-{name}.png'); save(street.seen(size, at_, *camera(size, at_, to, fov), moving), size, out); print(out, flush=True)
