"""Draws the beasts without Unity, with the game's own shaders, stage and blades: to see what a change looks like.

    python3 see.py out.png                       all six on plain dark
    python3 see.py out.png Phoenix Stag at=0,1.5  only these, at two moments of their movement
    python3 see.py out.png fight Phoenix Mammoth  two in the dish, as in a match (wake: the first one waking up)

Also: view=0.6,0.3 (how far round and how high the eye is), bright=1.6, there=0.5, size=640, file=1 (from the FBX, as Unity gets it)
Needs glslangValidator and spirv-cross (apt install glslang-tools spirv-cross), and pip install moderngl scikit-image.
"""
import re, subprocess, sys, tempfile
import moderngl
from PIL import Image
from base import *

RES = OUT
UNITY = '''
#define half float
#define half2 float2
#define half3 float3
#define half4 float4
#define UNITY_COLORSPACE_GAMMA 1
uniform float4x4 UNITY_MATRIX_VP, UNITY_MATRIX_V, unity_ObjectToWorld; uniform float3 _WorldSpaceCameraPos;
float3 GammaToLinearSpace(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
float3 LinearToGammaSpace(float3 c) { c = max(c, 0); return max(1.055 * pow(c, 0.416666667) - 0.055, 0); }
float3 UnityObjectToWorldNormal(float3 n) { return normalize(mul((float3x3)unity_ObjectToWorld, n)); }
'''
# What each one glows with, as in RipLook.Of
SHINE = {'Phoenix': (1, 0.48, 0.12), 'Wyvern': (0.16, 0.95, 0.76), 'Tortoise': (0.62, 0.95, 0.26), 'Stag': (0.55, 1, 0.80), 'Mammoth': (0.52, 0.80, 1), 'Octopus': (0.76, 0.40, 1)}
PLAYERS = ((1, 0.36, 0.32), (0.28, 0.62, 1))
FIELDS = dict(vertex=3, normal=3, color=4, uv0=2, uv1=2, uv2=2, uv3=2, uv4=2, uv5=2)


class Pass:
    """One pass of one shader, as something OpenGL can run."""
    def __init__(self, ctx, fbo, name, text, state):
        self.fbo = fbo; self.ctx, self.name, self.state, self.vaos, out = ctx, name, state, {}, {}
        text = re.sub(r'#include "Rip\.cginc"', lambda m: open(os.path.join(RES, 'Rip.cginc')).read(), text)
        entry = {s: re.search(rf'#pragma {w} (\w+)', text).group(1) for s, w in (('vert', 'vertex'), ('frag', 'fragment'))}
        text = UNITY + re.sub(r'#include "UnityCG\.cginc"|#pragma.*', '', text)
        with tempfile.TemporaryDirectory() as d:
            for s, e in entry.items():
                p = os.path.join(d, s); open(p + '.hlsl', 'w').write(text)
                r = subprocess.run(['glslangValidator', '-D', '-V', '--auto-map-bindings', '--auto-map-locations', '-S', s, '-e', e, '--source-entrypoint', e, '-o', p + '.spv', p + '.hlsl'], capture_output=True, text=True)
                if r.returncode: sys.exit(f'{name} {s}\n{r.stdout[-3000:]}{r.stderr}')
                out[s] = subprocess.run(['spirv-cross', p + '.spv', '--version', '430', '--no-es'], capture_output=True, text=True, check=True).stdout
        self.prog = ctx.program(vertex_shader=out['vert'], fragment_shader=out['frag'])
        self.blocks = []
        for i, s in enumerate(out):
            m = re.search(r'layout\(([^)]*std140[^)]*)\) uniform (\w+)\s*\{(.*?)\}\s*(\w*);', out[s], re.S)
            if not m: continue
            at_, fields = 0, {}
            for t, n, a in re.findall(r'(?:layout\(row_major\) )?(\w+) (\w+)(?:\[(\d+)\])?;', m.group(3)):
                al, sz = dict(float=(4, 4), int=(4, 4), vec2=(8, 8), vec3=(16, 12), vec4=(16, 16), mat4=(16, 64))[t]
                at_ = (at_ + al - 1) // al * al; fields[n] = at_; at_ += sz * (int(a) if a else 1)
            self.blocks.append((int(re.search(r'binding = (\d+)', m.group(1)).group(1)), ctx.buffer(reserve=max(16, (at_ + 15) // 16 * 16)), fields))

    def draw(self, mesh, values):
        c = self.ctx
        for bind, buf, fields in self.blocks:
            for k, o in fields.items():
                if k in values:
                    a = np.asarray(values[k], 'f4'); buf.write((a.T if k.lower().startswith('unity') else a).tobytes(), o)  # HLSL keeps them by column
            buf.bind_to_uniform_block(bind)
        if id(mesh) not in self.vaos:
            use = []
            for k, n in mesh['fields'].items():
                name = next((a for a in self.prog if a == 'v_' + k or a == 'v_' + k.replace('uv0', 'uv')), None)
                use.append((f'{n}f' if name else f'{n * 4}x', name))
            self.vaos[id(mesh)] = c.vertex_array(self.prog, [(mesh['buf'], ' '.join(u for u, _ in use), *(n for _, n in use if n))])
        cull, write, mask, blend, most = self.state
        (c.disable if cull == 'Off' else c.enable)(moderngl.CULL_FACE); c.cull_face = 'front' if cull == 'Front' else 'back'
        self.fbo.depth_mask, self.fbo.color_mask = write, (mask,) * 4; self.fbo.use()
        c.enable(moderngl.BLEND) if blend else c.disable(moderngl.BLEND)
        if blend: c.blend_func = blend; c.blend_equation = moderngl.MAX if most else moderngl.FUNC_ADD
        self.vaos[id(mesh)].render()


BLENDS = {'One': moderngl.ONE, 'Zero': moderngl.ZERO, 'SrcAlpha': moderngl.SRC_ALPHA, 'OneMinusSrcAlpha': moderngl.ONE_MINUS_SRC_ALPHA}


def shader(ctx, fbo, name):
    src = open(os.path.join(RES, name + '.shader')).read()
    shared = re.search(r'CGINCLUDE(.*?)ENDCG', src, re.S)
    body = src[shared.end():] if shared else src
    made, start = [], 0
    head = body[:body.index('CGPROGRAM')]
    for m in re.finditer(r'CGPROGRAM(.*?)ENDCG', body, re.S):
        said = head if start == 0 else ''
        said += body[start:m.start()]; start = m.end()
        find = lambda p, other: (re.findall(p, re.sub(r'//.*', '', said)) or [other])[-1]
        b = find(r'Blend (\w+) (\w+)', None)
        made.append(Pass(ctx, fbo, name, (shared.group(1) if shared else '') + m.group(1),
                         (find(r'Cull (\w+)', 'Back'), find(r'ZWrite (\w+)', 'On') == 'On', find(r'ColorMask (\w+)', 'RGBA') != '0', b and tuple(BLENDS[k] for k in b), find(r'BlendOp (\w+)', 'Add') == 'Max')))
    return made


def corners(ob):
    """A Blender object's triangles, one row for each corner, lying as they do in Unity (mirrored, z still up)."""
    me = ob.data; me.calc_loop_triangles()
    n = len(me.loops)
    def get(where, what, k, kind='f4'):
        a = np.empty(len(where) * k, dtype=kind); where.foreach_get(what, a); return a.reshape(-1, k)
    vi = get(me.loops, 'vertex_index', 1, 'i4')[:, 0]
    m = np.array(ob.matrix_world, dtype='f4')
    v = (get(me.vertices, 'co', 3) @ m[:3, :3].T + m[:3, 3])[vi]; nn = get(me.corner_normals, 'vector', 3) @ np.linalg.inv(m[:3, :3])
    nn /= np.linalg.norm(nn, axis=1)[:, None]
    ca = me.color_attributes[0] if len(me.color_attributes) else None
    parts = [v * [-1, 1, 1], nn * [-1, 1, 1], get(ca.data, 'color_srgb', 4) if ca else np.ones((n, 4))]
    for i in range(6):
        parts.append(get(me.uv_layers[i].uv, 'vector', 2) if i < len(me.uv_layers) else np.zeros((n, 2)))
    t = get(me.loop_triangles, 'loops', 3, 'i4')
    return np.concatenate([p.astype('f4') for p in parts], 1)[t.ravel()]


UP = np.array([[1, 0, 0, 0], [0, 0, 1, 0], [0, -1, 0, 0], [0, 0, 0, 1]], float)  # what Unity's importer leaves on the node: z up to y up


def turned(x=0, y=0, z=0):
    """Quaternion.Euler."""
    x, y, z = (math.radians(a) for a in (x, y, z)); c, s = math.cos, math.sin
    X = np.array([[1, 0, 0], [0, c(x), -s(x)], [0, s(x), c(x)]]); Y = np.array([[c(y), 0, s(y)], [0, 1, 0], [-s(y), 0, c(y)]]); Z = np.array([[c(z), -s(z), 0], [s(z), c(z), 0], [0, 0, 1]])
    return Y @ X @ Z


def put(at_=(0, 0, 0), r=np.eye(3), size=1.0):
    m = np.eye(4); m[:3, :3] = r * size; m[:3, 3] = at_
    return m


class Studio:
    def __init__(self, w=1280, h=720):
        self.w, self.h = w, h
        c = self.ctx = moderngl.create_standalone_context(backend='egl')
        c.enable(moderngl.DEPTH_TEST); c.depth_func = '<='; c.front_face = 'ccw'
        self.shaders, self.models, self.glow = {}, {}, []
        self.fbo = c.framebuffer([c.renderbuffer((w, h), 4, samples=4, dtype='f2')], c.depth_renderbuffer((w, h), samples=4))
        self.plain = c.framebuffer([c.texture((w, h), 4, dtype='f2')])

    def mesh(self, a):
        return dict(buf=self.ctx.buffer(np.ascontiguousarray(a, 'f4').tobytes()), fields=FIELDS)

    def model(self, name, file=True):
        """[(part, surface, mesh)]"""
        if name not in self.models:
            kit.clear()
            if name.endswith('Spirit') and not file:
                import beasts
                obs = [beasts.make(name[:-6])]
            else:
                bpy.ops.import_scene.fbx(filepath=os.path.join(OUT, name + '.fbx'))
                obs = [o for o in bpy.context.scene.objects if o.type == 'MESH']
            bpy.context.view_layer.update()
            self.models[name] = [(*o.name.split('.')[0].rsplit('_', 1), self.mesh(corners(o))) for o in obs]
        return self.models[name]

    def begin(self, eye, to, fov, time=2.0, back=0.0, tone=(0.4, 0.45, 0.55), lamps=(), sky=(0.010, 0.013, 0.024)):
        self.fbo.use(); self.fbo.color_mask = (True,) * 4; self.fbo.depth_mask = True
        self.fbo.clear(*sky, 1)
        f = np.array(to, float) - eye; f /= np.linalg.norm(f); r = np.cross([0, 1, 0], f); r /= np.linalg.norm(r); u = np.cross(f, r)
        v = np.eye(4); v[0, :3], v[1, :3], v[2, :3] = r, u, -f; v[:3, 3] = -v[:3, :3] @ eye
        t, near, far = 1 / math.tan(math.radians(fov) / 2), 0.1, 90
        p = np.zeros((4, 4)); p[0, 0], p[1, 1], p[2, 2], p[2, 3], p[3, 2] = t * self.h / self.w, t, -(far + near) / (far - near), -2 * far * near / (far - near), -1
        at_, col = np.zeros((4, 4)), np.zeros((4, 4))
        for i, (pos, reach, c, k) in enumerate(lamps):
            at_[i] = (*pos, 1 / reach); col[i, :3] = np.array(c) ** 2.2 * k
        self.all = dict(UNITY_MATRIX_VP=p @ v, UNITY_MATRIX_V=v, _WorldSpaceCameraPos=np.array(eye, float), _RipTime=(time, 0.5, 1, back), _RipTone=(*tone, 0.3), _RipLampAt=at_, _RipLamp=col)
        self.eye, self.later = np.array(eye, float), []

    def draw(self, name, mesh, m, **values):
        if name not in self.shaders: self.shaders[name] = shader(self.ctx, self.fbo, name)
        for p in self.shaders[name]: p.draw(mesh, {**self.all, 'unity_ObjectToWorld': m, **values})

    def solid(self, name, m, tint=(1, 1, 1), blade=False, **values):
        looks = dict(Metal=(0.78, 1, 0), Plastic=(0.72, 0, 0), Rubber=(0.3, 0, 0), Glow=(0.5, 0, 1.7), Deck=(0.55, 0.3, 0))
        for part, surface, mesh in self.model(name):
            if surface == 'Floor': self.draw('RipBowl', mesh, m @ UP, **values)
            elif surface == 'Crowd': self.draw('RipCrowd', mesh, m @ UP)
            elif surface in looks: self.draw('RipSolid', mesh, m @ UP, _Tint=(*tint, 1.2), _Look=(*looks[surface], 0.75 if blade else 0), _Flash=(1, 1, 1, 0), _Edge=(0, 0, 0, 0))

    def beast(self, name, m, phase=0.0, there=1.0, solid=0.86, bright=0.95, reach=1.0, file=False):
        size = float(np.linalg.norm(m[:3, 0]))
        for _, _, mesh in self.model(name + 'Spirit', file):
            self.draw('RipBeast', mesh, m @ UP, _Shine=(*SHINE[name], 1), _Move=(phase, reach, size, 0), _Show=(there, solid, bright, 0), **BY(name))

    def end(self):
        """Its bloom and grade: ArenaPost.shader, near enough, with what RipView asks of it."""
        self.ctx.copy_framebuffer(self.plain, self.fbo)
        c = np.frombuffer(self.plain.read(components=3, dtype='f2'), 'f2').reshape(self.h, self.w, 3)[::-1].astype('f4')
        half = lambda a: a[:a.shape[0] // 2 * 2, :a.shape[1] // 2 * 2].reshape(a.shape[0] // 2, 2, a.shape[1] // 2, 2, 3).mean((1, 3))
        def grow(a, like):
            for ax in (0, 1): a = np.repeat(a, 2, ax)
            p = np.pad(a, ((1, 1), (1, 1), (0, 0)), 'edge'); a = (p[:-2, 1:-1] + p[2:, 1:-1] + p[1:-1, :-2] + p[1:-1, 2:] + 2 * p[1:-1, 1:-1]) / 6
            return np.pad(a, ((0, max(0, like.shape[0] - a.shape[0])), (0, max(0, like.shape[1] - a.shape[1])), (0, 0)), 'edge')[:like.shape[0], :like.shape[1]]
        b = half(np.minimum(c, 4)); b = b * np.clip((b.max(2, keepdims=True) - 0.9) / 0.1, 0, 1)
        chain = [b]
        for _ in range(4): chain.append(half(chain[-1]))
        for i in range(4, 0, -1): chain[i - 1] = chain[i - 1] + 0.75 * grow(chain[i], chain[i - 1])
        c = c + grow(chain[0], c) * 0.38 * (1 - np.clip(c, 0, 1) * 0.6)
        grey = (c @ [0.299, 0.587, 0.114])[..., None]; c = grey + (c - grey) * 1.12
        s = np.clip(c, 0, 1); c = c + (s * s * (3 - 2 * s) - c) * 0.28
        y, x = np.mgrid[0:self.h, 0:self.w]; d = ((x / self.w - 0.5) ** 2 + (y / self.h - 0.5) ** 2) * 1.3; t = np.clip((d - 0.12) / 0.5, 0, 1)
        return np.clip(c * (1 - 0.42 * t * t * (3 - 2 * t))[..., None], 0, 1)


def BY(name):
    """What burns round it, as RipBeast.cs has it."""
    code = open(os.path.join(os.path.dirname(OUT), '..', 'Scripts', 'Scenarios', 'Ripcord', 'RipBeast.cs')).read(); code = code[code.index('Vector4 Aura('):]
    m = re.search(rf'Beast\.{name} => new Vector4\(([^)]*)\)', code) or re.search(r'_ => new Vector4\(([^)]*)\)', code)
    return dict(_Aura=[float(x.strip(' f')) for x in m.group(1).split(',')])


def save(path, *rows):
    im = np.concatenate([np.concatenate(r, 1) for r in rows], 0)
    Image.fromarray((im * 255 + 0.5).astype('u1')).save(path)


# How far above its blade each one floats and how large it is there, as in RipView.Creature
HIGH = {'Phoenix': (0.95, 0.88), 'Wyvern': (0.95, 0.82), 'Tortoise': (0.72, 0.78), 'Stag': (0.7, 0.78), 'Mammoth': (0.66, 0.84), 'Octopus': (0.70, 0.88)}
TALL = {'Phoenix': 1.55, 'Wyvern': 1.55, 'Tortoise': 1.65, 'Stag': 2.65, 'Mammoth': 1.85, 'Octopus': 2.2}


def match(st, kind, names, phase=0.8, bright=0.95, file=False):
    """The dish with a blade and a beast each, seen the way the game does."""
    a, b = np.array([-1.35, 0, -0.2]), np.array([1.35, 0, 0.35])
    floor = lambda p: 0.055 * (p[0] ** 2 + p[2] ** 2)
    a[1], b[1] = floor(a), floor(b)
    wake = kind == 'wake'
    eye, to, fov = ((0.3, 4.6, -7.4), (0, 1.0, 0), 38) if not wake else (a + [5.2 * 0.40, 1.15 + 5.2 * 0.42, -5.2 * 0.82], a + [0, 1.15, 0], 42)
    lamps = [(p + [0, HIGH[n][0] + TALL[n] * 0.5 * HIGH[n][1], 0], 5.5, SHINE[n], 1.1) for p, n in ((a, names[0]), (b, names[1]))]
    st.begin(np.array(eye), to, fov, back=0.72 if wake else 0, tone=np.array((0.55, 0.6, 0.75)) ** 2.2 * 0.55 + np.array(SHINE[names[0]]) ** 2.2 * 0.45, lamps=lamps[:1] if wake else lamps)
    own = [(*(np.array(SHINE[n]) ** 2.2), 1) for n in names]
    for n in ('Hall', 'Dish', 'Crowd'):
        st.solid(n, np.eye(4), _RipBlade=[(*a, 0.72), (*b, 0.72)], _RipColor=[(c[0] * 0.9, c[1] * 0.9, c[2] * 0.9, 1.2) for c in own], _RipWave=np.zeros((2, 4)), _RipPool=np.zeros((2, 4)), _RipBeast=own)
    for p, n, c in ((a, names[0], PLAYERS[0]), (b, names[1], PLAYERS[1])):
        for part in (n, 'Iron', 'Flat'): st.solid(part, put(p), c, True)
    for i, (p, n, q) in enumerate(((a, names[0], b), (b, names[1], a))):
        if wake and i: continue
        d = (np.array(eye) - p if wake else q - p); yaw = math.degrees(math.atan2(d[0], d[2])) + (-38 if wake else 0)
        high, size = HIGH[n]
        st.beast(n, put(p + [0, high, 0], turned(0, yaw, 0), size), phase + i, bright=bright, file=file)


if __name__ == '__main__':
    opt = dict(a.split('=') for a in sys.argv[2:] if '=' in a); who = [a for a in sys.argv[2:] if '=' not in a]
    kinds = [k for k in who if k in ('fight', 'wake')]; who = [w for w in who if w not in kinds]
    file, bright = 'file' in opt, float(opt.get('bright', 0.95)); phases = [float(x) for x in opt.get('at', '0.8').split(',')]
    if kinds:
        st = Studio(int(opt.get('size', 1280)), int(opt.get('size', 1280)) * 9 // 16)
        match(st, kinds[0], who, phases[0], bright, file)
        save(sys.argv[1], [st.end()])
    else:
        n = int(opt.get('size', 512)); st = Studio(n, n)
        round_, high = (float(x) for x in opt.get('view', '0.6,0.3').split(','))
        rows = []
        for ph in phases:
            row = []
            for w in who or list(SHINE):
                tall = float(opt.get('tall', TALL[w])); far = float(opt.get('far', 5.0)); mid = np.array([0, tall / 2, 0])
                eye = mid + far * np.array([math.sin(round_) * math.cos(high), math.sin(high), math.cos(round_) * math.cos(high)])
                st.begin(eye, mid, 38, time=2 + ph, sky=(0.05, 0.06, 0.09)); st.beast(w, np.eye(4), ph, float(opt.get('there', 1)), bright=bright, file=file); row.append(st.end())
            rows.append(row)
        save(sys.argv[1], *(rows if len(who) != 1 else [sum(rows, [])]))
