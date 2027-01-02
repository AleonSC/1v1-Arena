"""What the game will look like, without Unity: draws moments of the Handoff with the game's own shaders.

    dotnet run --project ../../Tools/HandoffPoses      where everything is, first
    python3 look.py talk sold ...                      pictures of those moments, in the work folder (all: every one)
    python3 look.py film [name]                        work/film-name.mp4 of everything, after HandoffPoses -- film
    python3 look.py --linear talk ...                  the same, for a project that's set to linear colour

The shaders are taken from their files: Unity's own includes, glslang and spirv-cross turn them into something that Mesa can run.
UNITY_CG: the folder with UnityCG.cginc (Editor/Data/CGIncludes). Also needed: glslang-tools, spirv-cross, moderngl.
"""
import json, re, struct, subprocess, tempfile
from base import *
from kit import Quaternion
sys.path.append(os.path.join(HERE, '..', 'Den'))
import bend
import moderngl
from PIL import Image

RES = os.path.join(kit.ROOT, 'Assets', 'Resources')
CG = os.environ.get('UNITY_CG', '')
SIZE = (1280, 720)
LINEAR = '--linear' in sys.argv  # a project can be set to either, and it has to look right in both. In gamma, light that's drawn on top of light adds up a good deal faster


# ---------------------------------------------------------------- shaders

def run(*cmd):
    r = subprocess.run(cmd, capture_output=True, text=True)
    if r.returncode: sys.exit(' '.join(cmd) + '\n' + r.stdout[-3000:] + r.stderr[-3000:])
    return r.stdout


def translate(path, number=0):
    """(vertex, fragment) in GLSL, and for each the layout of its uniforms."""
    src = open(os.path.join(RES, path)).read()
    common = ''.join(re.findall(r'CGINCLUDE(.*?)ENDCG', src, re.S))
    body = common + re.findall(r'CGPROGRAM(.*?)ENDCG', src, re.S)[number]
    names = dict(re.findall(r'#pragma\s+(vertex|fragment)\s+(\w+)', body))
    out = []
    with tempfile.TemporaryDirectory() as tmp:
        for stage, short in (('vertex', 'vert'), ('fragment', 'frag')):
            f = os.path.join(tmp, 'x.hlsl'); open(f, 'w').write(re.sub(r'#pragma.*', '', body))
            code = run('cpp', '-P', '-undef', '-nostdinc', '-w', '-x', 'c', '-DSHADER_API_D3D11', '-DSHADER_TARGET=50', '-DUNITY_VERSION=60000030', '-DSHADER_STAGE_' + stage.upper(), *([] if LINEAR else ['-DUNITY_COLORSPACE_GAMMA=1']), '-DUNITY_ENABLE_REFLECTION_BUFFERS',
                       '-I', os.path.dirname(os.path.join(RES, path)), '-I', CG, f)
            # Textures the old way, which glslang has forgotten.
            samplers = set(re.findall(r'\bsampler2D(?:_float|_half)?\s+([\w\s,]+);', code)); samplers = {n.strip() for s in samplers for n in s.split(',')}
            code = re.sub(r'\bsampler2D(?:_float|_half)?\s+([\w\s,]+);', lambda m: ' '.join(f'Texture2D<float4> {n.strip()}; SamplerState sampler{n.strip()};' for n in m[1].split(',')), code)
            for f_, n in re.findall(r'(\w+)\s*\(\s*sampler2D\s+(\w+)\s*,', code):  # one handed to a function is two things now, too
                code = re.sub(r'\b%s\s*\(\s*sampler2D\s+%s\s*,' % (f_, n), f'{f_}(Texture2D<float4> {n}, SamplerState sampler{n},', code)
                for g in samplers: code = re.sub(r'\b%s\s*\(\s*%s\s*,' % (f_, g), f'{f_}({g}, sampler{g},', code)
                samplers = samplers | {n}
            for n in samplers:
                code = re.sub(r'\btex2D\s*\(\s*%s\s*,' % n, f'{n}.Sample(sampler{n},', code)
                code = re.sub(r'\btex2Dlod\s*\(\s*%s\s*,' % n, f'Lod({n}, sampler{n},', code)
            code = 'float4 Lod(Texture2D<float4> t, SamplerState s, float4 uv) { return t.SampleLevel(s, uv.xy, uv.w); }\n' + code
            open(f, 'w').write(code); spv = os.path.join(tmp, short + '.spv')
            run('glslangValidator', '-D', '-S', short, '-e', names[stage], '--source-entrypoint', names[stage], '-V', '--auto-map-bindings', '--auto-map-locations', '-o', spv, f)
            out.append((run('spirv-cross', spv, '--version', '450', '--no-420pack-extension', '--combined-samplers-inherit-bindings'), json.loads(run('spirv-cross', spv, '--reflect'))))
    v, f = out
    # What goes from one to the other goes by its place, not its name.
    return (v[0], v[1]), (f[0], f[1])


class Shader:
    def __init__(self, gl, path, number=0):
        (v, vr), (f, fr) = translate(path, number)
        rename = lambda code, tag: re.sub(r'layout\(binding = \d+, std140\) uniform (\w+)', lambda m: f'layout(std140) uniform {tag}{m[1]}', code)
        v, f = rename(v, 'V'), rename(f, 'F')
        f = re.sub(r'layout\(binding = \d+\) uniform sampler2D', 'uniform sampler2D', f); v = re.sub(r'layout\(binding = \d+\) uniform sampler2D', 'uniform sampler2D', v)
        self.gl, self.prog, self.blocks, self.textures = gl, gl.program(vertex_shader=v, fragment_shader=f), [], []
        for tag, r in (('V', vr), ('F', fr)):
            for u in r.get('ubos', []):
                name = tag + re.sub(r'\W', '_', u['name'])
                if name not in self.prog: sys.exit('No such block: ' + name)
                members = {m['name']: m for m in r['types'][u['type']]['members']}
                b = gl.buffer(reserve=max(16, u['block_size'])); self.prog[name].binding = len(self.blocks); self.blocks.append((members, u['block_size'], b))
        i = 0
        for name in self.prog:
            m = self.prog[name]
            if isinstance(m, moderngl.Uniform) and m.gl_type == 0x8B5E:
                n = re.search(r'SPIRV_Cross_Combined(\w+?)sampler', name)
                m.value = i; self.textures.append((i, n[1] if n else name)); i += 1

    def use(self, values, pictures):
        for i, (members, size, b) in enumerate(self.blocks):
            raw = bytearray(size)
            for n, m in members.items():
                if n not in values: continue
                v = np.asarray(values[n], np.float32)
                if m['type'] == 'mat4': v = v.T
                data = v.astype(np.float32).tobytes(); raw[m['offset']:m['offset'] + len(data)] = data
            b.orphan(); b.write(bytes(raw)); b.bind_to_uniform_block(i)  # a new one each time: nothing has to wait for what was drawn with the last
        for i, n in self.textures: pictures.get(n, pictures['black']).use(i)


# ---------------------------------------------------------------- what's to be drawn

def flat(me, m):
    """position, normal, colour, uv of every corner of every triangle, in the game's own axes."""
    me.calc_loop_triangles(); n = len(me.loop_triangles)
    vi, li = np.empty(n * 3, np.int32), np.empty(n * 3, np.int32); me.loop_triangles.foreach_get('vertices', vi); me.loop_triangles.foreach_get('loops', li)
    co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', co); co = co.reshape(-1, 3)[vi]
    no = np.empty(len(me.loops) * 3, np.float32); me.corner_normals.foreach_get('vector', no); no = no.reshape(-1, 3)[li]
    col = np.empty(len(me.loops) * 4, np.float32); me.color_attributes[0].data.foreach_get('color_srgb', col); col = col.reshape(-1, 4)[li]
    uv = np.empty(len(me.loops) * 2, np.float32); me.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)[li]
    m = np.array(m, np.float32); co = co @ m[:3, :3].T + m[:3, 3]; no = no @ np.linalg.inv(m[:3, :3]); no /= np.linalg.norm(no, axis=1, keepdims=True) + 1e-9
    game = lambda p: np.stack([-p[:, 0], p[:, 2], -p[:, 1]], 1)
    return np.concatenate([game(co), game(no), col, uv, np.zeros((len(co), 2), np.float32)], 1).astype(np.float32)


stock = {}


def fetch(path):
    if path not in stock:
        before = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(RES, path)); new = [o for o in bpy.data.objects if o not in before]
        bpy.context.view_layer.update(); stock[path] = [(re.sub(r'\.\d+$', '', o.name), o.data, o.matrix_world.copy()) for o in new if o.type == 'MESH']
    return stock[path]


def placed(v):
    x, y, z, qx, qy, qz, qw = v
    return Matrix.Translation((-x, -z, y)) @ Quaternion((qw, qx, qz, -qy)).to_matrix().to_4x4()


LIMBS = 'Hips Chest Head ArmL ArmR ForeL ForeR HandL HandR ThighL ThighR ShinL ShinR FootL FootR Pad'.split()
SKIN, WEAR = ('#e3ab7d', '#f2c9a4'), (('#d8433a', '#f2eee4', '#33415c', '#5a3a22'), ('#2f6fd0', '#f0b429', '#4a4f5a', '#1f1a18'))
BALLS = (('Head', 0.19, 0.17), ('Chest', 0.14, 0.15), ('Hips', 0, 0.14), ('ThighL', -0.2, 0.08), ('ThighR', -0.2, 0.08), ('FootL', -0.02, 0.09), ('FootR', -0.02, 0.09))  # DenKid.Balls


def moment(S, wear=({}, {})):
    """(what, material, tint, trim, corners) of everything that isn't the bridge, and the numbers that light it. wear: {part of Wear.fbx: (limb, main, second)} for each."""
    things, balls, gold = [], [], []
    for p, side in enumerate(S['sides']):
        root = placed(side['root']); top, trim, legs, hair = WEAR[p]; skin = SKIN[p]; flush = '#%02x%02x%02x' % tuple(int(255 * a * b) for a, b in zip(rgb(skin), (1, 0.8, 0.76)))
        want = {'Head': ('Head', skin, flush), 'Eyes': ('Head', skin, flush), ('Scowl' if side['angry'] else 'Brows'): ('Head', hair, skin if side['angry'] else hair), 'ChestHoodie': ('Chest', top, trim), 'LegsLong': ('Hips', legs, legs), side['mouth']: ('Head', '#ffffff', '#ffffff')}
        want['HairSpikes' if p else 'HairCurtains'] = ('Head', hair, hair)
        for s in 'LR': want.update({'ArmHoodie' + s: ('Arm' + s, top, trim), 'Hand' + s: ('Hand' + s, skin, skin), 'Foot' + s: ('Foot' + s, trim, trim)})
        if any(w[0] == 'Head' and not n.startswith('Glass') and n not in ('Shades', 'Mustache') for n, w in wear[p].items()): want.pop('HairSpikes', None)
        if wear[p]: want.update(wear[p])
        limb = {n: root @ placed(v) for n, v in zip(LIMBS, side['limbs'])}; bones = bend.matrices(side['limbs'], side['long'])
        for part, me, own in fetch('Den/Kid.fbx') + (fetch('Den/Wear.fbx') if wear[p] else []):
            part, mat = part.rsplit('_', 1)
            if part not in want: continue
            on, main, second = want[part]; m = limb[on]
            if bend.bends(me): me, m, own = bend.bent(me, own, bones), root, Matrix.Identity(4)
            if part == 'Eyes': m = m @ move(0, 0, 0.178) @ scale(1, 1, max(0.05, side['eyes'][0]))
            things.append((part, mat, main, second, flat(me, m @ own)))
        for n, up, r in BALLS: q = limb[n] @ Vector((0, 0, up)); balls.append((-q.x, q.z, -q.y, r))
    for p, c in enumerate(S['cases']):
        body = placed(c['at']); hinge = Vector((0, -0.012, -0.125)); lid = body @ Matrix.Translation(hinge) @ turn(c['lid'][0], 0, 0) @ Matrix.Translation(-hinge)
        for part, me, own in fetch('TheHandoff/Case.fbx'):
            part, mat = part.rsplit('_', 1)
            if part in ('Gold', 'Note') and not (c['open'] and c['full'] == (part == 'Gold')): continue
            tint = ('#e34236', '#3d7eff')[p]
            things.append((part, mat, tint, tint, flat(me, (lid if part in ('Lid', 'Note') else body) @ own)))
        x, y, z = c['at'][:3]; balls.append((x, y, z, 0.13)); out = body @ Vector((0, -0.05, 0))
        gold.append((-out.x, out.z, -out.y, 1.1 if c['open'] and c['full'] else 0.0))
        if c['open'] and not c['full']:
            m = Matrix.Translation(spot(*c['moth'])) @ turn(70, 0, 30) @ scale(1.5)
            for part, me, own in fetch('TheHandoff/Moth.fbx'):
                part, mat = part.rsplit('_', 1); flap = {'WingL': -40, 'WingR': 40}.get(part, 0); things.append((part, mat, '#ffffff', '#ffffff', flat(me, m @ turn(0, flap, 0) @ own)))
    return things, balls, gold


# ---------------------------------------------------------------- drawing

DEN = {'Leather': ('Leather', 0.45, 0), 'Steel': ('Metal', 0.6, 0.85), 'Gloss': ('Smooth', 0.9, 0), 'Paint': ('Smooth', 0.6, 0), 'Cloth': ('Fabric', 0.06, 0), 'Skin': ('Plaster', 0.4, 0), 'Glow': ('Smooth', 0.5, 0), 'Hair': ('../Den/Hair', 0.42, 0)}


def lin(c):
    c = np.array(rgb(c))
    if not LINEAR: return [*c, 1.0]
    return [*np.where(c < 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4), 1.0]


class Stage:
    def __init__(self):
        self.gl = gl = moderngl.create_standalone_context(backend='egl'); self.pictures = {}
        self.shaders = {'Den': Shader(gl, 'Den/Den.shader'), 'Bridge': Shader(gl, 'TheHandoff/Bridge.shader'), 'Air': Shader(gl, 'TheHandoff/BridgeAir.shader')}
        self.post = [Shader(gl, 'ArenaPost.shader', i) for i in range(4)]
        self.pictures['black'] = gl.texture((1, 1), 4, b'\0\0\0\xff'); self.pictures['gray'] = gl.texture((1, 1), 4, b'\x80\x80\x80\xff'); self.pictures['white'] = gl.texture((1, 1), 4, b'\xff' * 4)
        self.far, self.fog = self.load('TheHandoff/Far', True, False), self.load('TheHandoff/Fog', False, True)
        self.bridge = [(n.rsplit('_', 1)[1], self.mesh(flat(me, own))) for n, me, own in fetch('TheHandoff/Bridge.fbx')]

    def load(self, name, srgb, repeat, bumps=False):
        if name in self.pictures: return self.pictures[name]
        im = Image.open(os.path.join(RES, name + '.png')); im = im.convert('RGBA').transpose(Image.FLIP_TOP_BOTTOM)
        t = self.gl.texture(im.size, 4, im.tobytes(), internal_format=0x8C43 if srgb and LINEAR else None); t.build_mipmaps(); t.filter = (moderngl.LINEAR_MIPMAP_LINEAR, moderngl.LINEAR); t.anisotropy = 8; t.repeat_x = t.repeat_y = repeat
        self.pictures[name] = t; return t

    def mesh(self, a): return self.gl.buffer(a.tobytes()), len(a)

    def draw(self, shader, mesh, values, pictures):
        sh = self.shaders[shader]; sh.use(values, dict(self.pictures, **pictures)); names = [n for n in sh.prog if isinstance(sh.prog[n], moderngl.Attribute)]
        fmt, attrs, pos = [], [], 0
        where = {'v_vertex': ('3f', 0), 'v_normal': ('3f', 12), 'v_color': ('4f', 24), 'v_uv': ('2f', 40), 'v_uv1': ('2f', 48), 'v_texcoord': ('2f', 40)}
        present = [(n, where[n]) for n in names]
        for n, (f, off) in sorted(present, key=lambda x: x[1][1]):
            if off > pos: fmt.append(f'{off - pos}x')
            fmt.append(f); attrs.append(n); pos = off + int(f[0]) * 4
        fmt.append(f'{56 - pos}x' if pos < 56 else ''); vao = self.gl.vertex_array(sh.prog, [(mesh[0], ' '.join(x for x in fmt if x), *attrs)]); vao.render(vertices=mesh[1]); vao.release()

    def picture(self, S, path, size=SIZE, eye=None, wear=({}, {}), post=True):
        gl = self.gl; things, balls, gold = moment(S, wear); w, h = size
        x, y, z, down, fov = eye or S['eye']; a = math.radians(down)
        f, u, r = np.array([0, -math.sin(a), math.cos(a)]), np.array([0, math.cos(a), math.sin(a)]), np.array([1, 0, 0])
        view = np.eye(4); view[0, :3], view[1, :3], view[2, :3] = r, u, -f; view[:3, 3] = -view[:3, :3] @ np.array([x, y, z])
        n, fa, t = 0.1, 60, 1 / math.tan(math.radians(fov) / 2); proj = np.array([[t * h / w, 0, 0, 0], [0, t, 0, 0], [0, 0, -(fa + n) / (fa - n), -2 * fa * n / (fa - n)], [0, 0, -1, 0]])
        base = {'unity_MatrixVP': proj @ view, 'unity_ObjectToWorld': np.eye(4), 'unity_WorldToObject': np.eye(4), '_WorldSpaceCameraPos': [x, y, z],
                '_BridgeBalls': balls, '_BridgeGold': gold, '_BridgeNow': [S['time'][0], 1, 0, 0], '_DenStage': [1, 0, 0, 1], '_DenKey': [0.62 * 0.52, 0.78 * 0.52, 0.52, 0], '_DenLeft': [0.58, 0.62 * 0.58, 0.30 * 0.58, 0], '_DenRight': [0.58, 0.62 * 0.58, 0.30 * 0.58, 0],
                '_DenFire': [(*g[:3], g[3] * 0.055) for g in gold], '_Cell': [1, 1, 0, 0], '_Still': 0.0, '_Glow': [0, 0, 0, 2.6]}
        ms = gl.framebuffer([gl.renderbuffer(size, 4, samples=4, dtype='f2')], gl.depth_renderbuffer(size, samples=4)); ms.use(); ms.clear(*((0.013, 0.022, 0.030) if LINEAR else (0.12, 0.16, 0.19)), 1)
        gl.enable(moderngl.DEPTH_TEST); gl.disable(moderngl.BLEND); gl.disable(moderngl.CULL_FACE)
        quad = lambda c, w_, h_: self.mesh(np.array([[c[0] + sx * w_ / 2, c[1] + sy * h_ / 2, c[2], 0, 0, -1, 1, 1, 1, 1, sx / 2 + 0.5, sy / 2 + 0.5, 0, 0] for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, -1), (1, 1), (-1, 1))], np.float32))
        both = {'_MainTex': self.far, '_Fog': self.fog}
        for mat, mesh in self.bridge: self.draw('Bridge', mesh, dict(base, _Kind={'Iron': 0.0, 'Stone': 1.0, 'Lamp': 2.0}[mat]), both)
        self.draw('Bridge', quad((0, 2.2, 26), 52, 26), dict(base, _Kind=3.0), both)
        for part, mat, main, second, corners in things:
            tex, smooth, metal = DEN.get(mat, ('Smooth', 0.5, 0)); tex = 'Heist/' + tex if '/' not in tex else tex[3:]
            if mat == 'Print': tex = 'Den/Prints'
            mesh = self.mesh(corners); look = [smooth, metal, 1 if mat == 'Print' else 0, 1 if mat == 'Glow' else 3 if mat == 'Print' else 0]
            bumps = os.path.exists(os.path.join(RES, tex + 'Bumps.png')); pics = {'_Main': self.load(tex, True, True), '_Bumps': self.load(tex + 'Bumps', False, True) if bumps else self.pictures['gray']}
            if not bumps: self.pictures.setdefault('flat', gl.texture((1, 1), 4, b'\x80\x80\xff\xff')); pics['_Bumps'] = self.pictures['flat']
            self.draw('Den', mesh, dict(base, _Look=look, _Tint=lin(main), _Trim=lin(second), **({'_Cell': [0.25, 0.5, 0, 0.5]} if mat == 'Print' else {})), pics); mesh[0].release()
        gl.enable(moderngl.BLEND); gl.blend_func = moderngl.ONE, moderngl.ONE_MINUS_SRC_ALPHA; ms.depth_mask = False
        for i, (c, w_, h_) in enumerate((((0, 2, 2.9), 34, 18), ((0, 2, 0.80), 26, 14), ((0, 1.5, -0.95), 22, 12))): self.draw('Air', quad(c, w_, h_), dict(base, _Sheet=float(i)), {'_Fog': self.fog})
        gl.disable(moderngl.BLEND); gl.disable(moderngl.DEPTH_TEST)
        tex = gl.texture(size, 4, dtype='f2'); gl.copy_framebuffer(gl.framebuffer([tex]), ms); tex.repeat_x = tex.repeat_y = False
        if post: tex = self.finish(tex, size)
        a = np.frombuffer(tex.read(), np.float16).reshape(h, w, 4)[::-1, :, :3].astype(np.float32); a = np.nan_to_num(np.clip(a, 0, 1))
        if LINEAR: a = np.where(a < 0.0031308, a * 12.92, 1.055 * np.maximum(a, 1e-9) ** (1 / 2.4) - 0.055)
        Image.fromarray((a * 255 + 0.5).astype(np.uint8)).save(path)

    def finish(self, source, size):
        """PostFx.cs, with the numbers from BridgeView.cs."""
        gl = self.gl; tri = gl.buffer(np.array([[-1, -1, 0, 0, 0], [3, -1, 0, 2, 0], [-1, 3, 0, 0, 2]], np.float32).tobytes())
        srgb = lambda c: [*c, 1.0] if not LINEAR else [*np.where(np.array(c) < 0.04045, np.array(c) / 12.92, ((np.array(c) + 0.055) / 1.055) ** 2.4), 1.0]
        base = {'unity_MatrixVP': np.eye(4), 'unity_ObjectToWorld': np.eye(4), '_Threshold': 1.0 if LINEAR else 0.86, '_Bloom': 0.40 if LINEAR else 0.34, '_Vignette': 0.45, '_Saturation': 1.08, '_Contrast': 0.22, '_Rush': 0.0, '_Occlusion': 0.0, '_Dark': srgb((0.90, 0.98, 1.06)), '_Light': srgb((1.04, 1.0, 0.95)), '_Grain': (0.02 if LINEAR else 0.12) * 0.075, '_Fringe': 0.25, '_Time': [1, 20, 40, 60], '_ScreenParams': [*size, 1 + 1 / size[0], 1 + 1 / size[1]]}
        def blit(shader, src, dst, extra={}, add=False):
            sh = self.post[shader]; fbo = gl.framebuffer([dst]); fbo.use(); sh.use(dict(base, _MainTex_TexelSize=[1 / src.width, 1 / src.height, src.width, src.height]), dict(self.pictures, _MainTex=src, _ShaftTex=self.pictures['black'], _OccludeTex=self.pictures['white'], **extra))
            if add: gl.enable(moderngl.BLEND); gl.blend_func = moderngl.ONE, moderngl.ONE
            names = [n for n in ('v_vertex', 'v_texcoord') if n in sh.prog]; vao = gl.vertex_array(sh.prog, [(tri, '3f 2f', *names)]); vao.render(vertices=3); gl.disable(moderngl.BLEND)
        chain, w, h = [], size[0] // 2, size[1] // 2
        for i in range(5):
            t = gl.texture((w, h), 4, dtype='f2'); t.repeat_x = t.repeat_y = False; blit(0 if i == 0 else 1, source if i == 0 else chain[-1], t); chain.append(t); w //= 2; h //= 2
        for i in range(4, 0, -1): blit(2, chain[i], chain[i - 1], add=True)
        out = gl.texture(size, 4, dtype='f2'); blit(3, source, out, {'_BloomTex': chain[0]}); return out


def film(only):
    """Draws the films with as many at work as there are processors, and puts the pictures together."""
    many = os.cpu_count() or 1; films = json.load(open(os.path.join(WORK, 'film.json'))); rate = films.pop('rate')[0]; names = [n for n in films if not only or n in only]
    for f in os.listdir(WORK):
        if re.fullmatch(r'film-(%s)-\d{4}\.png' % '|'.join(names), f): os.remove(os.path.join(WORK, f))
    work = [subprocess.Popen([sys.executable, __file__, 'reel', str(i), str(many), *names] + ['--linear'] * LINEAR, stdout=subprocess.DEVNULL) for i in range(many)]
    if any([w.wait() for w in work]): sys.exit('Some of the pictures went wrong')
    for name in names:
        subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-framerate', str(rate), '-i', os.path.join(WORK, f'film-{name}-%04d.png'), '-c:v', 'libx264', '-crf', '18', '-pix_fmt', 'yuv420p', os.path.join(WORK, f'film-{name}.mp4')], check=True); print(name, flush=True)


def reel(first, many, *names):
    films = json.load(open(os.path.join(WORK, 'film.json'))); kit.clear(); stage = Stage()
    for name, i in [(n, i) for n in names for i in range(len(films[n]))][int(first)::int(many)]: stage.picture(films[name][i], os.path.join(WORK, f'film-{name}-{i:04d}.png'), (640, 360))


if __name__ == '__main__':
    words = [a for a in sys.argv[1:] if a[0] != '-']
    if words[:1] in (['film'], ['reel']): {'film': lambda *a: film(a), 'reel': reel}[words[0]](*words[1:]); sys.exit()
    all_ = json.load(open(os.path.join(WORK, 'scenes.json'))); kit.clear(); stage = Stage()
    for name in (all_ if 'all' in sys.argv else words): stage.picture(all_[name], os.path.join(WORK, name + '.png')); print(name, flush=True)
