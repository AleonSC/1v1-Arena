"""Draws the game without Unity, with its own shaders: for the menu's pictures, and to see what a change looks like.

    dotnet run --project ../../Tools/PushFrames -c Release -- 7 14 work/game.bin      14 seconds of a match
    python3 look.py work/game.bin out.png 60,130 [end|blue|side|low|near|top] [width height]

Needs glslangValidator and spirv-cross (apt install glslang-tools spirv-cross), moderngl, numpy and pillow.
"""
import os, re, struct, subprocess, sys, tempfile
import numpy as np
import moderngl
from PIL import Image, ImageFilter
from mesh import load

HERE = os.path.dirname(os.path.abspath(__file__))
RES = os.path.join(HERE, '..', '..', 'Assets', 'Resources')
WIDE, LONG, END = 4.0, 8.5, 11.4

# As much of Unity as the shaders ask for
SHIM = '''
#define UNITY_COLORSPACE_GAMMA_OFF 1
#define half float
#define half2 float2
#define half3 float3
#define half4 float4
#define fixed4 float4
#define UNITY_INITIALIZE_OUTPUT(t, o) o = (t)0;
uniform float4x4 UNITY_MATRIX_VP; uniform float4x4 _World; uniform float3 _WorldSpaceCameraPos; uniform float4x4 _ShadowVP; uniform float _Shadowed;
static float4x4 unity_ObjectToWorld;
SamplerState _Any;
#define sampler2D Texture2D
#define tex2D(t, u) t.Sample(_Any, u)
#define tex2Dlod(t, u) t.SampleLevel(_Any, (u).xy, (u).w)
sampler2D _ShadowMap;
float3 GammaToLinearSpace(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
float3 LinearToGammaSpace(float3 c) { c = max(c, 0); return max(1.055 * pow(c, 0.416666667) - 0.055, 0); }
float3 UnityObjectToWorldNormal(float3 n) { float4x4 m = unity_ObjectToWorld; float3 a = mul(m, float4(1, 0, 0, 0)).xyz, b = mul(m, float4(0, 1, 0, 0)).xyz, c = mul(m, float4(0, 0, 1, 0)).xyz; return normalize(a * n.x / dot(a, a) + b * n.y / dot(b, b) + c * n.z / dot(c, c)); }
float4 UnityObjectToClipPos(float4 v) { return mul(UNITY_MATRIX_VP, mul(unity_ObjectToWorld, v)); }
float Shade_(float3 p) {
    float4 q = mul(_ShadowVP, float4(p, 1)); float2 uv = q.xy * 0.5 + 0.5; float z = q.z * 0.5 + 0.5 - 0.0012, on = 0;
    for (int x = -2; x <= 2; x++) for (int y = -2; y <= 2; y++) on += tex2Dlod(_ShadowMap, float4(uv + float2(x, y) * 0.0006, 0, 0)).r > z ? 1 : 0;
    return lerp(1, on / 25.0, 0.86 * _Shadowed);
}
#define SHADOW_COORDS(k)
#define TRANSFER_SHADOW(o)
#define UNITY_LIGHT_ATTENUATION(s, i, p) float s = Shade_(p);
#ifdef COINS
#define UNITY_VERTEX_INPUT_INSTANCE_ID float4 m0 : TEXCOORD5; float4 m1 : TEXCOORD6; float4 m2 : TEXCOORD7; float4 coin_ : TEXCOORD8;
#define UNITY_SETUP_INSTANCE_ID(v) unity_ObjectToWorld = float4x4(v.m0, v.m1, v.m2, float4(0, 0, 0, 1)); _Coin = v.coin_;
#define UNITY_INSTANCING_BUFFER_START(n)
#define UNITY_INSTANCING_BUFFER_END(n)
#define UNITY_DEFINE_INSTANCED_PROP(t, n) static t n;
#define UNITY_ACCESS_INSTANCED_PROP(b, n) n
#else
#define UNITY_VERTEX_INPUT_INSTANCE_ID
#endif
'''


def program(ctx, name, **defs):
    """The first pass of a shader of ours, as something OpenGL can run."""
    src = open(os.path.join(RES, 'Pushover', name + '.shader')).read()
    shared = re.search(r'CGINCLUDE(.*?)ENDCG', src, re.S)
    first = re.search(r'CGPROGRAM(.*?)ENDCG', src, re.S).group(1)
    code = (shared.group(1) if shared else '') + first
    code = re.sub(r'#include "Push\.cginc"', lambda m: open(os.path.join(RES, 'Pushover', 'Push.cginc')).read(), code)
    code = code.replace('unity_ObjectToWorld._m00_m10_m20', 'mul(unity_ObjectToWorld, float4(1, 0, 0, 0)).xyz')  # glslang can't
    code = re.sub(r'#include "(UnityCG|AutoLight)\.cginc"|#pragma.*', '', code)
    # Everything but instanced things has its place in _World
    if 'COINS' not in defs:
        code = re.sub(r'(v2f vert \([^)]*\)( : POSITION\))?\s*\{)', r'\1 unity_ObjectToWorld = _World;', code)
    out = {}
    with tempfile.TemporaryDirectory() as d:
        for stage, entry in (('vert', 'vert'), ('frag', 'frag')):
            p = os.path.join(d, stage)
            open(p + '.hlsl', 'w').write(''.join(f'#define {k} {v}\n' for k, v in defs.items()) + SHIM + code)
            r = subprocess.run(['glslangValidator', '-D', '-V', '--auto-map-bindings', '--auto-map-locations', '-S', stage, '-e', entry, '-o', p + '.spv', p + '.hlsl'], capture_output=True, text=True)
            if r.returncode: sys.exit(name + ' ' + stage + '\n' + '\n'.join(l for l in (r.stdout + r.stderr).splitlines() if 'rror' in l)[:3000] + '\n' + r.stdout[-1500:])
            r = subprocess.run(['spirv-cross', p + '.spv', '--version', '430', '--no-es'], capture_output=True, text=True)
            if r.returncode: sys.exit(r.stderr)
            out[stage] = r.stdout
    return Shader(ctx, ctx.program(vertex_shader=out['vert'], fragment_shader=out['frag']), out)


class Shader:
    """Sets the numbers in the one block that all of them end up in."""
    def __init__(self, ctx, prog, text):
        self.prog, self.ctx = prog, ctx
        self.blocks = []
        for k in prog:
            m = prog[k]
            if isinstance(m, moderngl.UniformBlock):
                self.blocks.append(m)
        self.fields, self.bufs = {}, []
        for stage in ('vert', 'frag'):
            m = re.search(r'layout\(([^)]*std140[^)]*)\) uniform (\S+)\s*\{(.*?)\}\s*(\w*);', text[stage], re.S)
            if not m: continue
            bind = int(re.search(r'binding = (\d+)', m.group(1)).group(1)); size = 0; fields = {}
            for t, n, a in re.findall(r'(?:layout\(row_major\) )?(\w+) (\w+)(?:\[(\d+)\])?;', m.group(3)):
                al, sz = dict(float=(4, 4), int=(4, 4), vec2=(8, 8), vec3=(16, 12), vec4=(16, 16), mat4=(16, 64))[t]
                size = (size + al - 1) // al * al; fields[n] = (size, 'row_major' in m.group(3)); size += sz * (int(a) if a else 1)
            buf = ctx.buffer(reserve=max(16, (size + 15) // 16 * 16)); self.bufs.append((bind, buf, fields, stage))
        self.text = text

    def set(self, **kw):
        for bind, buf, fields, stage in self.bufs:
            for k, v in kw.items():
                if k in fields:
                    a = np.asarray(v, 'f4'); a = a.T if a.shape == (4, 4) else a  # HLSL keeps them by column
                    buf.write(a.tobytes(), fields[k][0])

    def use(self):
        for bind, buf, fields, stage in self.bufs: buf.bind_to_uniform_block(bind)

    def tex(self, name, unit):
        for k in self.prog:
            if name + '_' in k + '_': self.prog[k].value = unit


def look_at(eye, to, fov, shape, near=0.1, far=120):
    eye = np.array(eye, float); f = np.array(to, float) - eye; f /= np.linalg.norm(f)
    r = np.cross([0, 1, 0], f); r /= np.linalg.norm(r); u = np.cross(f, r)
    v = np.eye(4); v[0, :3], v[1, :3], v[2, :3] = r, u, f; v[:3, 3] = -v[:3, :3] @ eye
    t = 1 / np.tan(np.radians(fov) / 2); p = np.zeros((4, 4))
    p[0, 0], p[1, 1], p[2, 2], p[2, 3], p[3, 2] = t / shape, t, (far + near) / (far - near), -2 * far * near / (far - near), 1
    return p @ v


def frames(path):
    b = open(path, 'rb').read(); o = 0
    while o < len(b):
        n = struct.unpack_from('<i', b, o)[0]; o += 4
        d = np.frombuffer(b, '<f4', n * 10, o).reshape(n, 10); o += n * 40
        k = np.frombuffer(b, '<f4', 28, o).reshape(4, 7); o += 112
        yield d, k


def turned(q):
    x, y, z, w = q
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - w * z), 2 * (x * z + w * y)], [2 * (x * y + w * z), 1 - 2 * (x * x + z * z), 2 * (y * z - w * x)], [2 * (x * z - w * y), 2 * (y * z + w * x), 1 - 2 * (x * x + y * y)]])


# The players' colours of PushLook.cs, in linear light
RED, BLUE = (1.0, 0.028, 0.016), (0.014, 0.262, 1.0)
METALS = np.array([(1.0, 0.76, 0.36), (1.0, 0.70, 0.28), (0.98, 0.80, 0.46), (0.95, 0.62, 0.34), (0.90, 0.88, 0.84)])


class Studio:
    def __init__(self, w=1280, h=720, samples=4):
        self.w, self.h = w, h
        c = self.ctx = moderngl.create_standalone_context(backend='egl')
        self.solid, self.coin, self.air = program(c, 'PushSolid'), program(c, 'PushCoin', COINS=1), program(c, 'PushAir')
        self.dark = c.program(vertex_shader='#version 330\nin vec3 p; in vec4 m0; in vec4 m1; in vec4 m2; uniform mat4 vp; void main(){ vec4 q=vec4(p,1); gl_Position=vp*vec4(dot(m0,q),dot(m1,q),dot(m2,q),1); }', fragment_shader='#version 330\nvoid main(){}')
        self.mesh = {}
        for k, (at, way, col, look, uv, tris) in load(os.path.join(RES, 'Pushover', 'Models.bytes')).items():
            self.mesh[k] = (c.buffer(np.concatenate([at, way, col, uv, look], 1).astype('f4').tobytes()), c.buffer(tris.astype('i4').tobytes()), len(tris) * 3)
        def pic(path, srgb):
            im = Image.open(os.path.join(RES, path)).convert('RGBA').transpose(Image.FLIP_TOP_BOTTOM)
            a = np.asarray(im).astype('f4') / 255
            if srgb: a = np.concatenate([np.where(a[..., :3] <= 0.04045, a[..., :3] / 12.92, ((a[..., :3] + 0.055) / 1.055) ** 2.4), a[..., 3:]], -1)
            t = c.texture(im.size, 4, a.astype('f2').tobytes(), dtype='f2'); t.build_mipmaps(); t.anisotropy = 8; t.filter = (moderngl.LINEAR_MIPMAP_LINEAR, moderngl.LINEAR); return t
        self.around, self.sides, self.table, self.sign, self.faces = pic('AirHockey/Around.png', False), pic('Pushover/Panels.png', True), pic('Pushover/Table.png', True), pic('Pushover/Sign.png', True), pic('Pushover/Coin.png', False)
        self.around.repeat_x = True
        self.white = c.texture((1, 1), 4, b'\xff' * 4)
        self.shadow = c.depth_texture((4096, 4096)); self.shadow.compare_func = ''; self.shadow.filter = (moderngl.LINEAR, moderngl.LINEAR); self.shadow_to = c.framebuffer([], self.shadow)
        self.fbo = c.framebuffer([c.renderbuffer((w, h), 4, samples=samples, dtype='f2')], c.depth_renderbuffer((w, h), samples=samples)); self.out = c.framebuffer([c.texture((w, h), 4, dtype='f2')], c.depth_texture((w, h)))
        self.plain = c.framebuffer([c.renderbuffer((w, h), 4, dtype='f2')], self.out.depth_attachment)

    def openness(self, d):
        """How much light gets to each coin: less, the more lies on it. PushView.cs does the same."""
        cell = 0.22; nx, nz = 38, 80
        top = np.zeros((nx, nz)); at = d[:, :3]; r = d[:, 7]
        for i in range(1, len(d)):
            for ox, oz in ((0, 0), (0.6, 0), (-0.6, 0), (0, 0.6), (0, -0.6)):
                a, b = int((at[i, 0] + ox * r[i]) / cell + nx / 2), int((at[i, 2] + oz * r[i]) / cell + nz / 2)
                if 0 <= a < nx and 0 <= b < nz: top[a, b] = max(top[a, b], at[i, 1])
        o = np.ones(len(d))
        for i in range(1, len(d)):
            s = 0
            for ox, oz in ((0, 0), (0.7, 0), (-0.7, 0), (0, 0.7), (0, -0.7), (0.5, 0.5), (-0.5, 0.5), (0.5, -0.5), (-0.5, -0.5)):
                a, b = int((at[i, 0] + ox * r[i]) / cell + nx / 2), int((at[i, 2] + oz * r[i]) / cell + nz / 2)
                if 0 <= a < nx and 0 <= b < nz: s += np.clip((top[a, b] - at[i, 1] - 0.05) / 0.45, 0, 1)
            o[i] = 1 - 0.80 * min(1, s / 9 * 1.5)
        return o

    def scene(self, d, k, time=1.0, aim=(0.0, 0.0), hold=(0, 0), calm=False):
        """What there is: (model, places 3x4, what it is given)."""
        rng = np.random.default_rng(5); metal = METALS[rng.choice(5, 600, p=[0.34, 0.26, 0.24, 0.13, 0.03])] * (0.92 + 0.16 * rng.random((600, 1)))
        o = self.openness(d); m, c = [], []
        for i in range(1, len(d)):
            r = turned(d[i, 3:7]); q = np.zeros((3, 4)); q[:, 0], q[:, 1], q[:, 2], q[:, 3] = r[:, 0] * d[i, 7], r[:, 1] * d[i, 8] / 0.94, r[:, 2] * d[i, 7], d[i, :3]
            m.append(q); c.append((*metal[i % 600], o[i]))
        s = np.zeros((3, 4)); s[:, :3] = turned(d[0, 3:7]); s[:, 3] = d[0, :3] - s[:, 1] * 0.28
        def put(x=0, y=0, z=0, back=False, up=1.0):
            q = np.zeros((3, 4)); g = -1 if back else 1; q[0, 0], q[1, 1], q[2, 2] = g, up, g; q[:, 3] = (x, y, z); return q
        red, blue = RED, BLUE
        things = [('Machine', put(), dict()), ('Rail', put(), dict()), ('Ends', put(), dict(_Kind=2)), ('Signs', put(), dict(_Kind=2, tex=self.sign)), ('Panels', put(), dict(tex=self.sides)), ('Flat', put(), dict(_Kind=1, tex=self.table)), ('Statue', s, dict(_Kind=4))]
        for p in (0, 1):
            t = dict(_Tint=(*(red if p == 0 else blue), 1)); e = -1 if p == 0 else 1
            b = k[p]; front = b[6] if p == 0 else b[3]
            things.append(('Ram', put((b[1] + b[4]) / 2, 0, front, p == 1), dict(_Kind=3, **t)))
            g = k[2 + p]
            if g[0] and g[5] > 0.05: things.append(('Gate', put(0, g[5] - 0.8, (g[3] + g[6]) / 2), t))
            things.append(('Chute', put(aim[p], 0, e * (LONG + 0.2), p == 1), t))
        self.given = dict(_PushClock=(time, 0.3, 0, 1.0), _PushRed=(*RED, 1), _PushBlue=(*BLUE, 1), _PushStatue=(*d[0, :3], 0 if calm else max(0, abs(d[0, 2]) / LONG * 1.6 - 0.8)), _PushHold=(*hold, 0, 0), _PushAim=(*aim, 1, 1), _PushFlashAt=np.zeros((6, 4)), _PushFlash=np.zeros((6, 4)))
        return things, np.array(m, 'f4').reshape(-1, 12), np.array(c, 'f4')

    def draw(self, d, k, eye, to, fov, glow=True, only=None, coins_too=None, **more):
        """A picture. With `only` (names) and `coins_too` (which of them) just that, on nothing; everything still throws its shadow."""
        c = self.ctx; things, places, coins = self.scene(d, k, **more)
        inst = c.buffer(np.concatenate([places, coins], 1).astype('f4').tobytes())
        # What the light from above sees
        way = np.array([0.30, 1.0, -0.12]); way /= np.linalg.norm(way)
        lv = look_at(way * 40, (0, 0, 0), 30, 1.0, 20, 60); lv[3] = [0, 0, 0, 1]
        r = np.cross([0, 0, 1.0], -way); r /= np.linalg.norm(r); u = np.cross(-way, r)
        sh = np.eye(4); sh[0, :3], sh[1, :3], sh[2, :3] = r / 7.5, u / 13.5, -way / 15
        self.shadow_to.use(); self.shadow_to.clear(depth=1.0); c.enable(moderngl.DEPTH_TEST); c.disable(moderngl.CULL_FACE); self.dark['vp'].write(sh.T.astype('f4').tobytes())
        va = c.vertex_array(self.dark, [(self.mesh['Coin'][0], '3f 13x4/v'.replace('13x4', '52x'), 'p'), (inst, '4f 4f 4f 16x/i', 'm0', 'm1', 'm2')], self.mesh['Coin'][1]); va.render(instances=len(places))
        for name, at, how in things:
            if name in ('Statue', 'Ram', 'Gate', 'Chute'):
                b = c.buffer(at.astype('f4').tobytes()); c.vertex_array(self.dark, [(self.mesh[name][0], '3f 52x/v', 'p'), (b, '4f 4f 4f/i', 'm0', 'm1', 'm2')], self.mesh[name][1]).render(instances=1)
        if only is not None: things = [t for t in things if t[0] in only]
        if coins_too is not None: inst = c.buffer(np.concatenate([places, coins], 1)[coins_too].astype('f4').tobytes() or b'0'); places = places[coins_too]
        alone = only is not None and 'Machine' not in only
        shape = self.w / self.h; vp = look_at(eye, to, fov, shape)
        given = dict(self.given, UNITY_MATRIX_VP=vp, _WorldSpaceCameraPos=eye, _ShadowVP=sh, _Shadowed=1.0)
        for s in (self.solid, self.coin, self.air):
            for n, unit in (('_PushAround', 0), ('_PushSides', 1), ('_Main', 2), ('_ShadowMap', 3)): s.tex(n, unit)
        self.around.use(0); self.sides.use(1); self.shadow.use(3)
        for fbo in ((self.fbo, self.plain) if glow else (self.fbo,)):
            fbo.use(); fbo.clear(0, 0, 0, 0 if alone else 1)
            c.disable(moderngl.DEPTH_TEST); self.air.set(_World=np.eye(4), **given); self.air.use()
            cube = np.array([(x, y, z) for a in range(3) for s in (-1, 1) for x, y, z in [np.roll((s, *q), a) for q in ((-1, -1), (1, -1), (1, 1), (-1, -1), (1, 1), (-1, 1))]], 'f4')
            if not alone: self.array(self.air, c.buffer(cube.tobytes()), None, 'pos').render()
            c.enable(moderngl.DEPTH_TEST | moderngl.CULL_FACE); c.front_face = 'cw'
            for name, at, how in things:
                w = np.eye(4); w[:3] = at
                self.solid.set(_World=w, _Tint=how.get('_Tint', (1, 1, 1, 0)), _Glow=(0, 0, 0, 0), _Kind=[how.get('_Kind', 0)], **given); self.solid.use(); how.get('tex', self.white).use(2)
                self.array(self.solid, *self.mesh[name][:2], 'mesh').render()
            self.faces.use(2); self.coin.set(**given); self.coin.use()
            if len(places): self.array(self.coin, *self.mesh['Coin'][:2], 'mesh', inst).render(instances=len(places))
        c.copy_framebuffer(self.out, self.fbo) if not glow else None
        c.copy_framebuffer(c.framebuffer([self.out.color_attachments[0]]), self.fbo)
        a = np.frombuffer(self.out.color_attachments[0].read(), 'f2').reshape(self.h, self.w, 4)[::-1].astype('f4'); cover = np.clip(a[..., 3:], 0, 1); a = a[..., :3] / np.maximum(cover, 1 / 255)
        if glow and not alone: a = self.after(a, np.frombuffer(self.out.depth_attachment.read(), 'f4').reshape(self.h, self.w)[::-1], fov)
        g = np.clip(a, 0, None); g = np.where(g <= 0.0031308, g * 12.92, 1.055 * np.power(np.maximum(g, 1e-6), 1 / 2.4) - 0.055)
        if alone: g = np.concatenate([g, cover], -1)
        return Image.fromarray((np.clip(g, 0, 1) * 255 + 0.5).astype('u1'))

    def after(self, a, depth, fov, near=0.1, far=120):
        """Roughly what PostFx does: shade where things meet, a glow round what is bright, darker corners."""
        from scipy import ndimage
        z = 2 * far * near / (far + near - (depth * 2 - 1) * (far - near)); px = self.h / (2 * np.tan(np.radians(fov) / 2)) / z
        hid = np.zeros_like(z)
        for r in (0.10, 0.22, 0.42):
            size = float(np.median(px) * r); low = ndimage.gaussian_filter(z, size); hid += np.clip((z - low - 0.01) / 0.30, 0, 1) * 0.5
        a = a * (1 - 0.62 * np.clip(hid, 0, 1))[..., None]
        bright = np.minimum(a, 4) * np.clip((a.max(-1, keepdims=True) - 0.72) / 0.28, 0, 1)
        for s, w in ((0.004, 0.30), (0.012, 0.22), (0.035, 0.14)): a = a + w * np.stack([ndimage.gaussian_filter(bright[..., k], s * self.h) for k in range(3)], -1)
        y, x = np.mgrid[-1:1:self.h * 1j, -1:1:self.w * 1j]; a = a * (1 - 0.30 * np.clip((x * x + y * y) / 2, 0, 1)[..., None] ** 1.5)
        grey = a.mean(-1, keepdims=True); return np.maximum(grey + (a - grey) * 1.08, 0)

    def array(self, shader, vb, ib, what, inst=None):
        """Which number of ours goes into which input of the shader: by its order, as they are written in appdata."""
        prog = shader.prog; ins = {a.location: k for k in prog if isinstance((a := prog[k]), moderngl.Attribute)}
        names = lambda *q: [ins.get(i) for i in q]
        c = self.ctx
        if what == 'pos': return c.vertex_array(prog, [(vb, '3f' + ' 1x' * 0, ins[0])])
        coin = inst is not None
        parts = [('3f', 0), ('3f', 1), ('4f', None if coin else 2), ('2f', 2 if coin else 3), ('4f', None if coin else 4)]
        fmt, used = [], []
        for f, loc in parts:
            if loc is not None and loc in ins: fmt.append(f); used.append(ins[loc])
            else: fmt.append(str(int(f[0]) * 4) + 'x')
        lots = [(vb, ' '.join(fmt) + '/v', *used)]
        if coin: lots.append((inst, '4f 4f 4f 4f/i', *names(3, 4, 5, 6)))
        return c.vertex_array(prog, lots, ib)


CAMS = {
    'end': ((0, 9.2, -15.6), (0, 0.0, -1.6), 46), 'side': ((-9.5, 5.5, -9), (0, 0.6, 0), 45), 'low': ((1.6, 2.2, -7.2), (0, 1.1, 0.6), 46), 'top': ((0, 24, -0.1), (0, 0, 0), 48), 'blue': ((0, 9.2, 15.6), (0, 0, 1.6), 46), 'near': ((0.4, 2.0, -7.0), (0.2, 0.0, -4.2), 40),
}

if __name__ == '__main__':
    fs = list(frames(sys.argv[1])); cam = CAMS[sys.argv[4] if len(sys.argv) > 4 else 'end']
    w, h = (int(sys.argv[5]), int(sys.argv[6])) if len(sys.argv) > 6 else (1280, 720)
    st = Studio(w, h); ims = []
    for n in sys.argv[3].split(','):
        d, k = fs[min(int(n), len(fs) - 1)]
        ims.append(st.draw(d, k, *cam, time=int(n) / 10, aim=((k[0][1] + k[0][4]) / 2, (k[1][1] + k[1][4]) / 2)))
    o = Image.new('RGB', (w * min(2, len(ims)), h * ((len(ims) + 1) // 2)))
    for i, m in enumerate(ims): o.paste(m, (i % 2 * w, i // 2 * h))
    o.save(sys.argv[2])
