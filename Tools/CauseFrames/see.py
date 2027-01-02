"""Draws what Frames.cs wrote down, with the game's own shaders, as Unity's built-in renderer would: a depth picture, shadows of the moon, the solid things,
the two spots over that, then the sky and whatever can be seen through. python see.py [folder] [width] [part of parts]
python see.py menu [folder] draws the layers of the menu's picture, after dotnet run -- menu.
Needs moderngl, numpy and pillow, OpenGL 4.5 (Mesa's software one will do), and what shaders.py needs."""
import json, os, re, sys, time
MENU = sys.argv[1:2] == ['menu']
if MENU: del sys.argv[1]
import moderngl, numpy as np
from PIL import Image
import shaders

HERE = os.path.dirname(os.path.abspath(__file__)); WORK = os.path.join(HERE, '..', '..', 'Art', 'ProbableCause', 'work', 'frames')
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(WORK, 'seen'); WIDTH = int(sys.argv[2]) if len(sys.argv) > 2 else 1280
PART, PARTS = (int(x) for x in sys.argv[3].split('/')) if len(sys.argv) > 3 else (0, 1)
BLOCKS = ['UnityPerCamera', 'UnityPerDraw', 'UnityPerFrame', 'UnityLighting', 'UnityShadows', '$Global']
SPLITS = (7.0, 32.0)  # how far the shadows of the moon reach, near and far: ProbableCause.ShadowDistance

gl = moderngl.create_context(standalone=True, backend='egl', require=450)
SAMPLES = min(4, gl.max_samples)


class Pass:
    def __init__(self, name, mode, keys=()):
        made = shaders.build(name, mode, keys); code, self.blocks = {}, {}
        for kind, (glsl, seen) in made.items():
            for u in seen.get('ubos', []):
                block = BLOCKS.index(u['name']); word = re.escape(re.sub(r'\W', '_', u['name']).lstrip('_') if u['name'][0] == '$' else u['name'])
                glsl = re.sub(rf'layout\(binding = \d+, std140\) uniform (_*{word}\w*)', lambda m: f'layout(binding = {block}, std140) uniform {m[1]}', glsl)
                self.blocks[u['name']] = seen['types'][u['type']]['members'], u['block_size']
            code[kind] = glsl
        self.inputs = {re.sub(r'\W', '_', i['name']): i['location'] for i in made['vertex'][1].get('inputs', [])}
        self.prog = gl.program(vertex_shader=code['vertex'], fragment_shader=code['fragment'])
        self.buffers = {b: gl.buffer(reserve=size) for b, (_, size) in self.blocks.items()}
        self.samplers = [n for n in self.prog if isinstance(self.prog[n], moderngl.Uniform)]
        text = open(os.path.join(shaders.FOLDER, name + '.shader')).read(); body = text[text.index('SubShader'):]
        for part in re.finditer(r'Pass\s*\{(.*?)CGPROGRAM', body, re.S):
            if mode == 'Always' or f'"{mode}"' in part[1]: own = part[1]; break
        def state(word, usual):
            m = re.search(rf'\b{word}\s+([^\n/]+)', own) or re.search(rf'\b{word}\s+([^\n/]+)', body[:body.index('Pass')]); return m[1].strip() if m else usual
        self.blend = state('Blend', None); self.write = state('ZWrite', 'On').startswith('On'); self.cull = state('Cull', 'Back').split()[0]; self.test = state('ZTest', 'LEqual').split()[0]
        q = re.search(r'"Queue"\s*=\s*"(\w+)([+-]\d+)?"', body)
        self.queue = {'Background': 1000, 'Geometry': 2000, 'AlphaTest': 2450, 'Transparent': 3000}[q[1]] + int(q[2] or 0) if q else 2000

    def fill(self, block, values):
        if block not in self.blocks: return
        members, size = self.blocks[block]; data = np.zeros(size, np.uint8)
        for m in members:
            v = values.get(m['name'])
            if v is None: continue
            v = np.asarray(v, np.float32); at = m['offset']
            if m['type'] == 'mat4': raw = np.swapaxes(v, -1, -2).tobytes()  # columns one after another
            else: raw = v.tobytes()
            if 'array' in m and m['type'] != 'mat4': raw = raw[:m['array_stride'] * m['array'][0]]
            data[at:at + len(raw)] = np.frombuffer(raw, np.uint8)
        self.buffers[block].write(data.tobytes())

    def use(self):
        for name, b in self.buffers.items(): b.bind_to_uniform_block(BLOCKS.index(name))


SOLID, SOLID_PLAIN = Pass('CauseSolid', 'ForwardBase', ('DIRECTIONAL', 'SHADOWS_SCREEN')), Pass('CauseSolid', 'ForwardBase', ('DIRECTIONAL',))
MORE, CAST = Pass('CauseSolid', 'ForwardAdd', ('SPOT', 'SHADOWS_DEPTH')), Pass('CauseSolid', 'ShadowCaster', ('SHADOWS_DEPTH',))
OTHER = {n: Pass(n, 'Always') for n in ('CauseSky', 'CauseGlass', 'CauseCone', 'CauseFlare', 'CauseMirror')}
FULL = '#version 450\nout vec2 uv; void main() { uv = vec2(gl_VertexID & 1, gl_VertexID >> 1) * 2.0; gl_Position = vec4(uv * 2.0 - 1.0, 0.0, 1.0); }'
MOON = gl.program(vertex_shader=FULL, fragment_shader='''#version 450
in vec2 uv; out vec4 c; uniform sampler2D depth; uniform sampler2DShadow near, far; uniform mat4 back, nearly, farly; uniform vec3 eye, ahead; uniform vec2 splits;
float Look(sampler2DShadow map, vec4 p) { float s = 0.0; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) s += texture(map, p.xyz * 0.5 + 0.5 + vec3(vec2(x, y) * 0.7 / textureSize(map, 0), 0.0)); return s / 9.0; }
void main() {
    vec4 p = back * vec4(vec3(uv, texture(depth, uv).r) * 2.0 - 1.0, 1.0); p /= p.w;
    float off = dot(p.xyz - eye, ahead), s = off < splits.x ? Look(near, nearly * p) : off < splits.y ? Look(far, farly * p) : 1.0;
    c = vec4(s);
}''')
LAST = gl.program(vertex_shader=FULL, fragment_shader='''#version 450
in vec2 uv; out vec4 o; uniform sampler2D seen; uniform float vignette, grain, fringe, seed;
void main() {
    vec2 v = uv - 0.5, f = v * dot(v, v) * 0.03 * fringe;
    vec3 c = vec3(texture(seen, uv - f).r, texture(seen, uv).g, texture(seen, uv + f).b);
    c *= 1.0 - vignette * smoothstep(0.12, 0.62, dot(v, v) * 1.3);
    c += (fract(sin(dot(floor(gl_FragCoord.xy * 0.75) + seed, vec2(12.9898, 78.233))) * 43758.5453) - 0.5) * grain * (1.0 - c * 0.7);
    o = vec4(c, 1.0);
}''')
EMPTY = gl.vertex_array(MOON, []), gl.vertex_array(LAST, [])
MODES = {'One': moderngl.ONE, 'Zero': moderngl.ZERO, 'SrcAlpha': moderngl.SRC_ALPHA, 'OneMinusSrcAlpha': moderngl.ONE_MINUS_SRC_ALPHA, 'OneMinusSrcColor': moderngl.ONE_MINUS_SRC_COLOR, 'DstColor': moderngl.DST_COLOR}
FORMAT = '3f 3f 2f 2f 4f'; PLACES = {'vertex': 0, 'v_vertex': 0, 'v_normal': 1, 'v_uv': 2, 'v_texcoord': 2, 'v_made': 3, 'v_color': 4}
meshes, arrays = {}, {}


def draw(p, thing):
    key = id(p), thing['mesh']
    if key not in arrays:
        if thing['mesh'] not in meshes: meshes[thing['mesh']] = gl.buffer(open(os.path.join(WORK, thing['mesh']), 'rb').read())
        names = [None] * 5
        for n in p.inputs:
            if n in p.prog: names[PLACES[n]] = n
        form = ' '.join(f if names[i] else {'3f': '12x', '2f': '8x', '4f': '16x'}[f] for i, f in enumerate(FORMAT.split()))
        arrays[key] = gl.vertex_array(p.prog, [(meshes[thing['mesh']], form, *[n for n in names if n])])
    m = thing['m']; p.fill('UnityPerDraw', dict(unity_ObjectToWorld=m, unity_WorldToObject=thing['back'], unity_WorldTransformParams=[0, 0, 0, thing['side']]))
    if p.now is not None: p.fill('$Global', {**p.now, **thing['own']})
    gl.front_face = 'ccw' if thing['side'] > 0 else 'cw'
    if p.cull == 'Off' or p.cull == '[_Cull]' and thing['own'].get('_Cull') == 0: gl.disable(moderngl.CULL_FACE)
    else: gl.enable(moderngl.CULL_FACE); gl.cull_face = 'front' if p.cull == 'Front' else 'back'
    arrays[key].render()


def begin(p, frame, camera, now, light=None, shadows=None):
    p.fill('UnityPerFrame', frame); p.fill('UnityPerCamera', camera)
    if light: p.fill('UnityLighting', light)
    if shadows is not None: p.fill('UnityShadows', shadows)
    p.now = now; p.use()


def view(at, right, up, ahead):
    m = np.eye(4); m[0, :3], m[1, :3], m[2, :3] = right, up, -np.asarray(ahead, float); m[:3, 3] = -m[:3, :3] @ np.asarray(at, float); return m


def project(fov, aspect, near, far):
    k = 1 / np.tan(np.radians(fov) / 2); m = np.zeros((4, 4)); m[0, 0], m[1, 1], m[2, 2], m[2, 3], m[3, 2] = k / aspect, k, -(far + near) / (far - near), -2 * far * near / (far - near), -1; return m


def flat(half, deep):
    m = np.eye(4); m[0, 0] = m[1, 1] = 1 / half; m[2, 2] = -1 / deep; return m


def frame(V, P): return dict(glstate_matrix_projection=P, unity_MatrixV=V, unity_MatrixInvV=np.linalg.inv(V), unity_MatrixVP=P @ V)


def depth_map(size):
    t = gl.depth_texture((size, size)); t.compare_func = '<='; t.filter = moderngl.LINEAR, moderngl.LINEAR; t.repeat_x = t.repeat_y = False; return t, gl.framebuffer(depth_attachment=t)


moons, spots = [depth_map(3072), depth_map(3072)], [depth_map(1536), depth_map(1536)]
targets, mirrors = {}, {}


def target(w, h):
    if (w, h) not in targets:
        depth = gl.depth_texture((w, h)); depth.compare_func = ''; depth.filter = moderngl.NEAREST, moderngl.NEAREST; shade = gl.texture((w, h), 1, dtype='f1')
        many = gl.framebuffer(gl.renderbuffer((w, h), 4, samples=SAMPLES), gl.depth_renderbuffer((w, h), samples=SAMPLES)); one = gl.texture((w, h), 4); end = gl.texture((w, h), 4)
        targets[w, h] = dict(depth=depth, first=gl.framebuffer(depth_attachment=depth), shade=shade, shaded=gl.framebuffer(shade), many=many, one=one, single=gl.framebuffer(one), end=gl.framebuffer(end))
    return targets[w, h]


def shadow(place, things, V, P, light, lean, camera, now):
    place[1].use(); place[1].clear(depth=1.0); gl.enable(moderngl.DEPTH_TEST); gl.depth_func = '<='; gl.polygon_offset = lean; gl.disable(moderngl.BLEND)
    begin(CAST, frame(V, P), camera, now, light, {})
    for t in things:
        if t['casts'] in (1, 2, 3): draw(CAST, t)
    gl.polygon_offset = 0.0, 0.0


def shoot(shot, w, h, layer=None, back=0.0):
    T = target(w, h); right, up, ahead = (np.array(a) for a in shot['axes']); at = np.array(shot['at'])
    V, P = view(at, right, up, ahead), project(shot['fov'], w / h, shot['near'], shot['far']); near, far = shot['near'], shot['far']
    camera = dict(_WorldSpaceCameraPos=at, _ProjectionParams=[1, near, far, 1 / far], _ScreenParams=[w, h, 1 + 1 / w, 1 + 1 / h], _ZBufferParams=[1 - far / near, far / near, (1 - far / near) / far, 1 / near])
    now = shot['globals']; now = {k: np.array(v).reshape(-1, 4) if len(v) > 4 else v for k, v in now.items()}
    # What is out of sight isn't drawn, for speed; it may still throw a shadow.
    for t in shot['things']:
        if 'm' not in t:
            t['m'] = m = np.vstack([np.array(t['at']).reshape(3, 4), [0, 0, 0, 1]]); t['back'] = np.linalg.inv(m); t['side'] = 1.0 if np.linalg.det(m[:3, :3]) > 0 else -1.0
    things = shot['things']; solid = [t for t in things if t['shader'] == 'CauseSolid']; seen = [t for t in solid if t['casts'] != 3 and layer in (None, t['layer'])]

    sun = next(l for l in shot['lights'] if not l['spot']); S = []
    for (place, reach) in zip(moons, SPLITS):
        way, high = np.array(sun['way']), np.array(sun['up']); half = reach * 0.75; mid = at + ahead * reach * 0.5; side = np.cross(high, way); step = half * 2 / 3072
        mid = mid - side * (mid @ side % step) - high * (mid @ high % step)
        L = view(mid, side, high, way), flat(half, 60.0); shadow(place, solid, *L, dict(_WorldSpaceLightPos0=[*(-way), 0]), (1.5, 2.0), camera, now); S.append(L[1] @ L[0])
    beams = [l for l in shot['lights'] if l['spot']]
    for place, l in zip(spots, beams):
        L = view(l['at'], np.cross(l['up'], l['way']), l['up'], l['way']), project(l['angle'], 1, l['near'], l['range']); l['to'] = L[1] @ L[0]
        shadow(place, solid, *L, dict(_WorldSpaceLightPos0=[*l['at'], 1]), (1.2, 2.0), camera, now)

    # The depth picture, and where the moon gets to in it.
    T['first'].use(); T['first'].clear(depth=1.0); F = frame(V, P); begin(CAST, F, camera, now, dict(_WorldSpaceLightPos0=[*(-np.array(sun['way'])), 0]), {})
    for t in seen: draw(CAST, t)
    T['shaded'].use(); gl.disable(moderngl.DEPTH_TEST | moderngl.CULL_FACE | moderngl.BLEND); T['depth'].use(0); moons[0][0].use(1); moons[1][0].use(2)
    for k, v in dict(depth=0, near=1, far=2, eye=tuple(at), ahead=tuple(ahead), splits=SPLITS).items(): MOON[k].value = v
    for k, v in dict(back=np.linalg.inv(P @ V), nearly=S[0], farly=S[1]).items(): MOON[k].write(v.T.astype('f4').tobytes())
    EMPTY[0].render(moderngl.TRIANGLES, 3)

    T['many'].use(); T['many'].clear(back, back, back, 1); gl.enable(moderngl.DEPTH_TEST); gl.depth_func = '<='
    T['shade'].use(0)
    for p, which in ((SOLID, 1), (SOLID_PLAIN, 0)):
        begin(p, F, camera, now, None, {})
        for s in p.samplers: p.prog[s].value = 0
        for t in seen:
            if t['gets'] == which: draw(p, t)
    gl.enable(moderngl.BLEND); T['many'].depth_mask = False
    for place, l in zip(spots, beams):
        gl.blend_func = moderngl.SRC_ALPHA, moderngl.ONE_MINUS_SRC_ALPHA
        half = np.array([[.5, 0, 0, .5], [0, .5, 0, .5], [0, 0, .5, .5], [0, 0, 0, 1]]); place[0].use(0)
        turned = np.stack([half @ l['to']] + [np.eye(4)] * 3)
        begin(MORE, F, camera, now, dict(_WorldSpaceLightPos0=[*l['at'], 1]), dict(unity_WorldToShadow=turned, _LightShadowData=[0, 0, 0, 0]))
        for s in MORE.samplers: MORE.prog[s].value = 0
        for t in seen: draw(MORE, t)
    rest = [t for t in things if t['shader'] != 'CauseSolid' and layer in (None, t['layer'])]
    rest.sort(key=lambda t: (OTHER[t['shader']].queue, -np.linalg.norm(t['m'][:3, 3] - at)))
    for t in rest:
        p = OTHER[t['shader']]; T['many'].depth_mask = p.write; begin(p, F, camera, now)
        if p.blend: a, b = p.blend.split()[:2]; gl.enable(moderngl.BLEND); gl.blend_func = MODES[a], MODES[b]
        else: gl.disable(moderngl.BLEND)
        if t['shader'] == 'CauseMirror':
            number = int(t['own']['_MainTex'][0])
            if number not in mirrors: continue
            mirrors[number].use(0)
        else: T['depth'].use(0)
        for s in p.samplers: p.prog[s].value = 0
        draw(p, t)
    T['many'].depth_mask = True; gl.disable(moderngl.BLEND)
    gl.copy_framebuffer(T['single'], T['many']); return T


def menu(size=900, fine=2):
    """Each layer over black and over white: what's the same in both is solid."""
    shots = [s for s in json.load(open(os.path.join(WORK, 'frames.json'))) if s['target'] is None]; shot = shots[0]; big = size * fine; whole = None
    small = lambda a: a.reshape(size, fine, size, fine, -1).mean((1, 3))
    grit = (np.random.default_rng(3).random((size, size, 1)) - 0.5) * shot['grain'] * 255
    taken = lambda s, i, back: small(np.frombuffer(shoot(s, big, big, i, back)['single'].read(), np.uint8).reshape(big, big, 3)[::-1].astype(float))
    for i, (s, layer) in enumerate(((shot, 0), (shot, 1), (shot, 2), (shots[1], 0), (shots[2], 0))):
        dark = taken(s, layer, 0.0); a = np.clip(1 - (taken(s, layer, 1.0) - dark).mean(2, keepdims=True) / 255, 0, 1) if layer else np.ones((size, size, 1))
        c = np.clip(dark / np.maximum(a, 1 / 255) + grit, 0, 255); c[a[..., 0] < 1 / 255] = 0
        Image.fromarray((np.concatenate([c, a * 255], 2) if layer else c).round().astype(np.uint8)).save(os.path.join(OUT, f'Menu{i}.png'), optimize=True)
        if i < 3: whole = c if whole is None else whole * (1 - a) + c * a
    Image.fromarray(whole.round().astype(np.uint8)).save(os.path.join(WORK, 'menu.png'))


if __name__ == '__main__' and MENU:
    os.makedirs(OUT, exist_ok=True); menu()
elif __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); shots = json.load(open(os.path.join(WORK, 'frames.json'))); began = time.time()
    # Mirrors go with the picture after them.
    groups, waiting = [], []
    for s in shots:
        waiting.append(s)
        if s['target'] is None: groups.append(waiting); waiting = []
    for group in groups[PART::PARTS]:
        for shot in group:
            if shot['target']:
                n, w, h = (int(x) for x in shot['target']); T = shoot(shot, w, h)
                if n not in mirrors: mirrors[n] = gl.texture((w, h), 4); mirrors[n].filter = moderngl.LINEAR, moderngl.LINEAR
                gl.copy_framebuffer(mirrors[n], T['single']); continue
            w, h = WIDTH, round(WIDTH / shot['aspect'] / 2) * 2; T = shoot(shot, w, h)
            T['end'].use(); gl.disable(moderngl.DEPTH_TEST | moderngl.CULL_FACE); T['one'].use(0); LAST['seen'].value = 0
            for k in ('vignette', 'grain', 'fringe'): LAST[k].value = shot[k]
            LAST['seed'].value = float(hash(shot['out']) % 997)
            EMPTY[1].render(moderngl.TRIANGLES, 3)
            Image.frombytes('RGB', (w, h), T['end'].read()).transpose(Image.FLIP_TOP_BOTTOM).save(os.path.join(OUT, shot['out'] + '.png'))
    print(f'{len(groups[PART::PARTS])} pictures, {time.time() - began:.0f} s')
