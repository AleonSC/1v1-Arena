"""Draws moments of Ripcord with the game's own rules, view, shaders and models, without Unity: to look at a change, and for the menu's pictures.

    python3 press.py list                         what happens in this match, and when
    python3 press.py <moment> [<moment> ...]      work/press/<moment>.png

A moment is a second, or something that happened, which one of its kind and how long after: 12.5  shouted3+0.4  read1+0.3  woke1+0.8  power1+0.5  won+2
Two bots play. SEED, PLACE=0 the canyon, 1 the volcano, SKILL (0 to 1), LINES=1080 how high, WIDE=1.7778, LINEAR=1 as Unity does it in linear colour, HUD=0,
VIEWER=0 or 1 whose machine, PAD=1 with a controller, WEARS0= and WEARS1= what they wear (Outfit.ToString), TAG= added to the name.
Needs .NET (Tools/RipPress), glslangValidator, spirv-cross, and pip install moderngl.
"""
import json, os, re, struct, subprocess, sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); E = os.environ.get; WORK = os.path.join(E('RIPCORD_WORK', os.path.join(HERE, 'work')), 'press'); SHOTS, MODELS = os.path.join(WORK, 'shots' + E('TAG', '')), os.path.join(WORK, 'models')
RES = os.path.abspath(os.path.join(HERE, '..', '..', 'Assets', 'Resources')); FONTS = os.path.join(RES, 'Fonts'); TOOL = os.path.join(HERE, '..', '..', 'Tools', 'RipPress'); DLL = os.path.join(TOOL, 'bin', 'Debug', 'net8.0', 'RipPress.dll')
LETTERS = {'DelaGothicOne-Regular': 'DelaGothicOne-Regular.ttf', 'Outfit-SemiBold': 'Outfit-SemiBold.ttf', 'Plain': 'Outfit-SemiBold.ttf'}
for d in (SHOTS, MODELS): os.makedirs(d, exist_ok=True)


def models():
    """The game's .fbx files as Unity has them, for the program and for the pictures: z up, in centimetres, mirrored."""
    files = [f'Ripcord/{f[:-4]}' for f in sorted(os.listdir(f'{RES}/Ripcord')) if f.endswith('.fbx')] + ['Den/Kid', 'Den/Wear', 'Den/Pad']
    to = lambda f: f'{MODELS}/{f.replace("/", ".")}.model'; late = [f for f in files if not os.path.exists(to(f)) or os.path.getmtime(to(f)) < os.path.getmtime(f'{RES}/{f}.fbx')]
    if not late: return
    import bpy
    for name in late:
        bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f'{RES}/{name}.fbx'); bpy.context.view_layer.update(); parts = []
        for o in bpy.data.objects:
            if o.type != 'MESH': continue
            me = o.data; m = o.matrix_world.copy(); p = m.translation.copy(); m.translation = (0, 0, 0); me.transform(m); me.calc_loop_triangles(); n = len(me.loops)
            def take(src, what, size, kind='f4'): a = np.zeros(len(src) * size, kind); src.foreach_get(what, a); return a.reshape(-1, size)
            which = take(me.loops, 'vertex_index', 1, 'i4')[:, 0]; k = min(6, len(me.uv_layers)); hue = me.color_attributes[0] if len(me.color_attributes) else None
            v = np.concatenate([take(me.vertices, 'co', 3)[which] * [-.01, .01, .01], take(me.corner_normals, 'vector', 3) * [-1, 1, 1], take(hue.data, 'color_srgb', 4) if hue else np.ones((n, 4)), *(take(me.uv_layers[i].uv, 'vector', 2) for i in range(k))], 1).astype('f4')
            t = take(me.loop_triangles, 'loops', 3, 'i4'); _, first, back = np.unique(np.round(v, 5).view([('', 'f4')] * v.shape[1]).ravel(), return_index=True, return_inverse=True)
            parts.append((o.name.split('.')[0], (-p.x, p.z, -p.y), v[first], back.reshape(-1)[t][:, ::-1].astype('<i4'), k))
        with open(to(name), 'wb') as f:
            f.write(struct.pack('<i', len(parts)))
            for part, at, v, t, k in parts: word = part.encode(); f.write(struct.pack('<B', len(word)) + word + struct.pack('<3f3i', *at, len(v), t.size, k) + v.astype('<f4').tobytes() + t.tobytes())


def widths():
    from PIL import ImageFont
    for word, file in LETTERS.items(): q = ImageFont.truetype(os.path.join(FONTS, file), 200, layout_engine=ImageFont.Layout.BASIC); open(f'{MODELS}/{word}.widths', 'w').write(' '.join(f'{q.getlength(chr(i)) / 200:.4f}' for i in range(256)))


# What the shaders ask of Unity. Depth is OpenGL's; shadows are looked up in a map that Press makes.
UNITY = '''
#define half float
#define half2 float2
#define half3 float3
#define half4 float4
float4 _P0,_P1,_P2,_P3,_VP0,_VP1,_VP2,_VP3,_V0,_V1,_V2,_M0,_M1,_M2,_I0,_I1,_I2; float3 _WorldSpaceCameraPos; float4 _ScreenParams,_ZBufferParams;
#define UNITY_MATRIX_VP float4x4(_VP0,_VP1,_VP2,_VP3)
#define unity_CameraProjection float4x4(_P0,_P1,_P2,_P3)
#define UNITY_MATRIX_V float4x4(_V0,_V1,_V2,float4(0,0,0,1))
#define unity_ObjectToWorld float4x4(_M0,_M1,_M2,float4(0,0,0,1))
#define unity_WorldToObject float4x4(_I0,_I1,_I2,float4(0,0,0,1))
#define UNITY_INITIALIZE_OUTPUT(t,o) o=(t)0
#define UNITY_SHADOW_COORDS(n)
#define UNITY_TRANSFER_SHADOW(o,u)
float LinearEyeDepth(float d){ return 1.0/(_ZBufferParams.z*d+_ZBufferParams.w); }
float3 GammaToLinearSpace(float3 s){ return s*(s*(s*0.305306011+0.682171111)+0.012522878); }
float3 LinearToGammaSpace(float3 l){ return max(1.055*pow(max(l,0.0),0.416666667)-0.055,0.0); }
float3 UnityObjectToWorldNormal(float3 n){ return normalize(mul(n,(float3x3)unity_WorldToObject)); }
struct v2f_img { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
struct appdata_img { float4 vertex : POSITION; float2 texcoord : TEXCOORD0; };
struct appdata_base { float4 vertex : POSITION; float3 normal : NORMAL; float4 texcoord : TEXCOORD0; };
v2f_img vert_img(appdata_img v){ v2f_img o; o.pos=float4(v.vertex.xy,0,1); o.uv=v.texcoord; return o; }
float4 _L0,_L1,_L2,_L3,_LightColor0,_WorldSpaceLightPos0,_Press; sampler2D _PressShadow;
#define V2F_SHADOW_CASTER float4 pos : SV_POSITION
#define TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) o.pos=mul(UNITY_MATRIX_VP,mul(unity_ObjectToWorld,float4(v.vertex.xyz,1)));
#define SHADOW_CASTER_FRAGMENT(i) return 0;
'''
SHADOW = '''
float PressShadow(float3 p, float3 n){
  if(_Press.x<0.5) return 1; float4 q=mul(float4x4(_L0,_L1,_L2,_L3),float4(p+n*_Press.y,1)); float3 c=q.xyz*0.5+0.5; if(any(c.xy<0)||any(c.xy>1)) return 1; float s=0;
  [unroll] for(int i=0;i<9;i++) s+=step(c.z-_Press.z,tex2Dlod(_PressShadow,float4(c.xy+float2(i%3-1,i/3-1)*_Press.w,0,0)).r); return s/9.0; }
#define UNITY_LIGHT_ATTENUATION(a,i,p) float a=PressShadow(p,normalize(i.normal));
'''
FIELDS = {'POSITION': 3, 'NORMAL': 3, 'COLOR': 4, 'TEXCOORD0': 4, 'TEXCOORD1': 4, 'TEXCOORD2': 4, 'TEXCOORD3': 2, 'TEXCOORD4': 2, 'TEXCOORD5': 2}


def block(text, at):
    """What stands between the brace at or after `at` and the one that closes it, and where that ends."""
    a = text.index('{', at); deep = 0
    for i in range(a, len(text)):
        deep += (text[i] == '{') - (text[i] == '}')
        if deep == 0: return text[a + 1:i], i + 1


def passes(name):
    """The passes of a shader: what each one is for, how it's put up, and its program."""
    text = re.sub(r'//.*', '', open(f'{RES}/Ripcord/{name}.shader').read()); shared = ''.join(re.findall(r'CGINCLUDE(.*?)ENDCG', text, re.S)); body, _ = block(text, text.index('SubShader')); all_ = []; i = 0; outer = ''
    while True:
        m = re.compile(r'\b(UsePass\s+"(.*?)/(\w+)"|Pass\b)').search(body, i)
        if not m: break
        outer += body[i:m.start()]
        if m.group(2): all_ += [p for p in passes(m.group(2).split('/')[1].replace('Ripcord ', 'Rip')) if p['name'] == m.group(3)]; i = m.end(); continue
        inside, i = block(body, m.end()); src = re.search(r'CGPROGRAM(.*?)ENDCG', inside, re.S).group(1); said = re.sub(r'CGPROGRAM.*?ENDCG', '', outer + inside, flags=re.S)
        find = lambda p, other=None: (re.findall(p, said) or [other])[-1]
        all_.append(dict(name=find(r'Name\s+"(\w+)"'), shades='"ShadowCaster"' in inside, src=shared + src, cull=find(r'Cull (\w+)', 'Back'), write=find(r'ZWrite (\w+)', 'On') == 'On', test=find(r'ZTest (\w+)', 'LEqual'), blend=find(r'Blend (\w+) (\w+)(?:, ?(\w+) (\w+))?')))
    return all_


def glsl(src, entry, stage, tag, linear):
    src = re.sub(r'^\s*#pragma.*$', '', src, flags=re.M)
    for word, what in (('Rip.cginc', open(f'{RES}/Ripcord/Rip.cginc').read()), ('UnityLightingCommon.cginc', ''), ('AutoLight.cginc', SHADOW)): src = re.sub(rf'#include "{re.escape(word)}"', lambda m: what, src)
    src = ('' if linear else '#define UNITY_COLORSPACE_GAMMA 1\n') + UNITY + src.replace('#include "UnityCG.cginc"', '')
    src = re.sub(r'SAMPLE_DEPTH_TEXTURE_LOD\((\w+), ?', r'DEPTHLOD(\1, s\1, ', src.replace('UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);', 'sampler2D _CameraDepthTexture;'))
    src = re.sub(r'sampler2D ([\w, ]+);', lambda m: ' '.join(f'Texture2D {w}; SamplerState s{w};' for w in m.group(1).replace(' ', '').split(',')), src)
    src = re.sub(r'\btex2D(lod|bias)?\((\w+), ?', lambda m: f'TEX{(m.group(1) or "").upper()}({m.group(2)}, s{m.group(2)}, ', src)
    src = '#define TEX(t,s,u) t.Sample(s,u)\n#define TEXLOD(t,s,u) t.SampleLevel(s,(u).xy,(u).w)\n#define TEXBIAS(t,s,u) t.SampleBias(s,(u).xy,(u).w)\n#define DEPTHLOD(t,s,u) t.SampleLevel(s,(u).xy,0).r\n' + src
    f = os.path.join(SHOTS, f'{tag}.{stage}.hlsl'); open(f, 'w').write(src)
    for cmd in (['glslangValidator', '-D', '-V', '-S', stage, '-e', entry, '--source-entrypoint', entry, '--auto-map-locations', '--auto-map-bindings', '-o', f + '.spv', f], ['spirv-cross', f + '.spv', '--version', '430', '--no-es', '--glsl-emit-ubo-as-plain-uniforms']):
        r = subprocess.run(cmd, capture_output=True, text=True)
        if r.returncode: raise SystemExit(f'{tag} {stage}\n' + '\n'.join(l for l in (r.stdout + r.stderr).splitlines() if 'ERROR' in l or 'error' in l)[:3000])
    return r.stdout, src


class Press:
    def __init__(self, linear=False):
        import moderngl
        self.gl = moderngl; self.ctx = moderngl.create_context(standalone=True, backend='egl'); self.linear = linear; self.passes, self.meshes, self.arrays, self.pictures = {}, {}, {}, {}
        for name in ('RipPlace', 'RipSky', 'RipCloud', 'RipLava', 'RipSolid', 'RipSpin', 'RipBeast', 'RipKid', 'RipPuff', 'RipGlow', 'RipPage'):
            self.passes[name] = passes(name)
            for i, p in enumerate(self.passes[name]):
                entry = lambda w: re.search(rf'#pragma {w} (\w+)', p['src']).group(1); tag = f'{name}{i}'; (v, whole), (f, _) = glsl(p['src'], entry('vertex'), 'vert', tag, linear), glsl(p['src'], entry('fragment'), 'frag', tag, linear)
                for k, word in re.findall(r'layout\(location = (\d+)\) out \w+ (\w+);', v): v = re.sub(rf'\b{word}\b', f'vary{k}', v)
                for k, word in re.findall(r'layout\(location = (\d+)\) in \w+ (\w+);', f): f = re.sub(rf'\b{word}\b', f'vary{k}', f)
                p['program'] = self.ctx.program(vertex_shader=v, fragment_shader=f)
                kind, arg = re.search(rf'\b{entry("vertex")}\s*\(\s*(\w+)\s+(\w+)\s*\)', whole).groups(); p['fields'] = {f'{arg}_{a}': b for a, b in re.findall(r'\w+\s+(\w+)\s*:\s*(\w+)\s*;', re.search(rf'struct {kind}\b(.*?)\}}', whole, re.S).group(1))}
        self.quad = self.ctx.buffer(np.array([-1, -1, 0, 1, 0, 0, 3, -1, 0, 1, 2, 0, -1, 3, 0, 1, 0, 2], 'f4').tobytes())
        self.over = self.ctx.program(vertex_shader='#version 330\nin vec2 at, uv; out vec2 u; uniform vec2 size; void main() { u = uv; gl_Position = vec4(at.x / size.x * 2 - 1, 1 - at.y / size.y * 2, 0, 1); }', fragment_shader='#version 330\nin vec2 u; out vec4 c; uniform sampler2D t; uniform vec4 hue; void main() { c = texture(t, u) * hue; }')

    def picture(self, name, folder=None):
        """A texture by the name Press.cs gave it."""
        if name in self.pictures: return self.pictures[name]
        from PIL import Image
        kind, what = name.split(':')
        if kind == 'file': im = Image.open(f'{RES}/{what}.png').convert('RGBA').transpose(Image.FLIP_TOP_BOTTOM); size, data = im.size, im.tobytes()
        else: d = open(f'{SHOTS}/made{what}.rgba', 'rb').read(); size, data = struct.unpack_from('<2i', d), d[8:]
        t = self.ctx.texture(size, 4, data, internal_format=0x8C43 if self.linear else None); t.build_mipmaps(); t.filter = self.gl.LINEAR_MIPMAP_LINEAR, self.gl.LINEAR; t.repeat_x = t.repeat_y = kind == 'file' and not what.startswith('Ripcord'); self.pictures[name] = t
        return t

    def mesh(self, word):
        if word not in self.meshes:
            d = open(f'{SHOTS}/{word}.mesh', 'rb').read(); n, m = struct.unpack_from('<2i', d); self.meshes[word] = self.ctx.buffer(d[8:8 + n * 112]), self.ctx.buffer(d[8 + n * 112:8 + n * 112 + m * 4])
        return self.meshes[word]

    def give(self, p, values):
        for k in p:
            word = k.split('.')[-1].split('[')[0]
            if word in values:
                q = np.asarray(values[word], 'f4').reshape(-1); u = p[k]; size = getattr(u, 'dimension', 1) * getattr(u, 'array_length', 1); q = q[:size] if len(q) >= size else np.pad(q, (0, size - len(q))); u.write(q.tobytes())

    def bind(self, p, textures):
        i = 0
        for k in p:
            m = re.match(r'SPIRV_Cross_Combined(\w+)s(\1)$', k)
            if m and m.group(2) in textures: textures[m.group(2)].use(i); p[k].value = i; i += 1

    def state(self, p):
        c, gl = self.ctx, self.gl; WAYS = {'One': gl.ONE, 'Zero': gl.ZERO, 'SrcAlpha': gl.SRC_ALPHA, 'OneMinusSrcAlpha': gl.ONE_MINUS_SRC_ALPHA}
        (c.disable if p['cull'] == 'Off' else c.enable)(gl.CULL_FACE); c.front_face = 'cw' if p['cull'] == 'Back' else 'ccw'
        c.enable(gl.DEPTH_TEST); c.depth_func = '1' if p['test'] == 'Always' else '<='; c.fbo.depth_mask = p['write']
        if p['blend']: c.enable(gl.BLEND); b = [WAYS[w] for w in p['blend'] if w]; c.blend_func = tuple(b) if len(b) == 4 else tuple(b * 2)
        else: c.disable(gl.BLEND)

    def draw(self, name, i, word, values, textures):
        p = self.passes[name][i]; prog = p['program']; key = (word, name, i)
        if key not in self.arrays:
            v, t = self.mesh(word); kinds, names = [], []
            for sem, n in FIELDS.items():
                w = next((w for w, s in p['fields'].items() if (s == sem or s + '0' == sem) and w in prog), None); have = min(n, prog[w].dimension) if w else 0
                if w: kinds.append(f'{have}f'); names.append(w)
                if n > have: kinds.append(f'{(n - have) * 4}x')
            self.arrays[key] = self.ctx.vertex_array(prog, [(v, ' '.join(kinds), *names)], t)
        self.state(p); self.give(prog, values); self.bind(prog, textures); self.arrays[key].render()

    def camera(self, q, page, named):
        """One camera's picture."""
        ctx, gl = self.ctx, self.gl; w, h, near, far = q['w'], q['h'], q['near'], q['far']; eye, r, u, f = (np.array(q[k]) for k in ('at', 'right', 'up', 'ahead'))
        def rows(eye, r, u, f): m = np.eye(4); m[0, :3], m[1, :3], m[2, :3] = r, u, f; m[:3, 3] = -m[:3, :3] @ eye; return m
        half = np.tan(np.radians(q['fov'] / 2)); lens = np.array([[1 / half / (w / h), 0, 0, 0], [0, 1 / half, 0, 0], [0, 0, (far + near) / (far - near), -2 * far * near / (far - near)], [0, 0, 1, 0]]); vp = lens @ rows(eye, r, u, f)
        give = lambda m: {f'_VP{i}': m[i] for i in range(4)}; pics = {k: self.picture(v) for k, v in page['globalTextures'].items() if ':' in v} if q['name'] else {}
        g = {**page['globals'], **give(vp), '_P0': lens[0], '_P1': lens[1], '_P2': -lens[2], '_P3': -lens[3], '_WorldSpaceCameraPos': eye, '_ScreenParams': (w, h, 1 + 1 / w, 1 + 1 / h), '_ZBufferParams': (1 - far / near, far / near, 1 / far - 1 / near, 1 / near), '_V0': (*r, -r @ eye), '_V1': (*u, -u @ eye), '_V2': (*-f, f @ eye)}
        things = [t for t in q['things'] if t['shader'] != 'none']
        for t in things:
            m = np.array(t['at']).reshape(3, 4); full = np.vstack([m, [0, 0, 0, 1]]); inv = np.linalg.inv(full) if abs(np.linalg.det(full)) > 1e-14 else np.eye(4); t['name'] = t['shader'].split('/')[-1]
            t['all'] = {**g, **t['values'], **{f'_M{i}': m[i] for i in range(3)}, **{f'_I{i}': inv[i] for i in range(3)}}; t['pics'] = {**pics, **{k: self.picture(v) for k, v in t['textures'].items()}}
        shades = lambda t: next((i for i, p in enumerate(self.passes[t['name']]) if p['shades']), None)
        def depths(size, m):
            t = ctx.depth_texture(size); t.compare_func = ''; t.filter = gl.NEAREST, gl.NEAREST; t.repeat_x = t.repeat_y = False; fb = ctx.framebuffer(depth_attachment=t); fb.use(); fb.clear(depth=1.0); return t, fb
        # The sun's own look at it, and then how far away everything is, as Unity does for whoever asks for that.
        s = page['sun']; lr, lu, lf = (np.array(s[k]) for k in ('right', 'up', 'ahead')); wide = 26. if q['seen'] else 3.; mid = np.array([0, 0, 0.]) if q['seen'] else eye + f * 2; m = np.diag([1 / wide, 1 / wide, 1 / 60, 1]) @ rows(mid, lr, lu, lf); sun, _ = depths((4096, 4096), m)
        for t in things:
            i = shades(t)
            if t['casts'] and i is not None: self.draw(t['name'], i, t['mesh'], {**t['all'], **give(m)}, t['pics'])
        depth, _ = depths((w, h), vp)
        for t in things:
            i = shades(t)
            if t['queue'] <= 2500 and i is not None and not t.get('hidden'): self.draw(t['name'], i, t['mesh'], t['all'], t['pics'])
        ctx.fbo.depth_mask = True
        light = {**{f'_L{i}': m[i] for i in range(4)}, '_WorldSpaceLightPos0': (*-lf, 0), '_LightColor0': (*s['color'][:3], 1)}
        srgb = self.linear and q['seen']; seen = ctx.texture((w, h), 4, internal_format=0x8C43 if srgb else None); seen.repeat_x = seen.repeat_y = False; fb = ctx.framebuffer([seen], ctx.depth_renderbuffer((w, h))); fb.use(); fb.clear(*q['back'], depth=1.0)
        if srgb: ctx.enable_direct(0x8DB9)
        for t in sorted(things, key=lambda t: t['queue']):
            for i, p in enumerate(self.passes[t['name']]):
                if not p['shades'] and not t.get('hidden'): self.draw(t['name'], i, t['mesh'], {**t['all'], **light, '_Press': (1 if t['gets'] else 0, .02, .0009, 1 / 4096)}, {**t['pics'], '_PressShadow': sun, '_CameraDepthTexture': depth})
        fb.use(); fb.depth_mask = True; ctx.disable(gl.CULL_FACE); ctx.disable(gl.BLEND); ctx.disable(gl.DEPTH_TEST)
        named[q['source']] = seen
        for b in q['blits']:
            to = b['to']; tw, th = (to['w'], to['h']) if to else (w, h); own = self.linear and (to is None or to['seen']); out = ctx.texture((tw, th), 1 if to and to['one'] else 4, internal_format=0x8C43 if own else None); out.repeat_x = out.repeat_y = False
            t = named[b['from']]; p = self.passes[b['shader'].split('/')[-1]][b['pass']]; prog = p['program']; ctx.framebuffer([out]).use()
            (ctx.enable_direct if own else ctx.disable_direct)(0x8DB9)
            self.bind(prog, {**{k: named[v] if v in named else self.picture(v) for k, v in b['textures'].items() if v in named or ':' in v}, '_MainTex': t, '_CameraDepthTexture': depth}); self.give(prog, {**g, **b['values'], '_MainTex_TexelSize': (1 / t.width, 1 / t.height, t.width, t.height)})
            fields = {s: w_ for w_, s in p['fields'].items()}; ctx.vertex_array(prog, [(self.quad, '4f 2f', fields['POSITION'], fields.get('TEXCOORD0', fields.get('TEXCOORD')))]).render(); named[to['name'] if to else 'null'] = out
        if self.linear: ctx.disable_direct(0x8DB9)

    def moment(self, name, hud=True, raw=None, page=None):
        from PIL import Image
        page = page or json.load(open(f'{SHOTS}/{name}.json')); W, H = page['screen']; named = {}
        for q in page['cameras']: self.camera(q, page, named)
        a = named[raw or 'null'] if raw != 'source' else named[page['cameras'][-1]['source']]; px = np.frombuffer(a.read(), np.uint8).reshape(a.height, a.width, -1)[::-1]
        for t in list(self.arrays): self.arrays.pop(t).release() if not t[0].startswith('mesh') or t[0].split('.')[1] != '1' else None
        if hud and not raw: px = self.hud(px, page['hud'], W, H)
        return Image.fromarray(px[:, :, :3] if raw != 'source' else px)

    def hud(self, px, todo, W, H):
        ctx, gl = self.ctx, self.gl; t = ctx.texture((W, H), 4, np.ascontiguousarray(np.dstack([px[:, :, :3], np.full(px.shape[:2], 255, np.uint8)])[::-1]).tobytes()); fb = ctx.framebuffer([t]); fb.use(); ctx.enable(gl.BLEND); ctx.blend_func = gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA, gl.ZERO, gl.ONE; ctx.disable(gl.CULL_FACE); ctx.disable(gl.DEPTH_TEST); self.over['size'].value = W, H; self.over['t'].value = 0
        def quad(tex, way, x, y, w, h, hue, uv=(0, 0, 1, 1)):
            m = np.array(way).reshape(2, 3); at = [m @ (a, b, 1) for a, b in ((x, y), (x + w, y), (x, y + h), (x + w, y + h))]; u, v, du, dv = uv; k = [(u, v + dv), (u + du, v + dv), (u, v), (u + du, v)]
            tex.use(0); self.over['hue'].value = tuple(hue); b = ctx.buffer(np.array([[*p, *q] for p, q in zip(at, k)], 'f4').tobytes()); a = ctx.vertex_array(self.over, [(b, '2f 2f', 'at', 'uv')]); a.render(gl.TRIANGLE_STRIP); a.release(); b.release()
        was = self.linear; self.linear = False; keep = self.pictures
        if was: self.pictures = {}
        for l in todo:
            if 'image' in l: quad(self.picture(l['image']), l['way'], *l['box'], l['color'], l['uv'])
            else: self.words(quad, l)
        self.linear, self.pictures = was, keep
        return np.frombuffer(t.read(), np.uint8).reshape(H, W, 4)[::-1, :, :3]

    def words(self, quad, l):
        from PIL import Image, ImageDraw, ImageFont
        way = l['way']; k = max(.05, np.hypot(way[0], way[3])) * 2; x, y, w, h = l['box']; f = ImageFont.truetype(os.path.join(FONTS, LETTERS[l['font']]), max(1, round(l['size'] * k)), layout_engine=ImageFont.Layout.BASIC); hue = l['color']; runs, now = [], (1, 1, 1)
        for bit in re.split(r'(<.*?>)', l['words']):
            m = re.match(r'<color=#(\w{6})', bit)
            if m: now = tuple(int(m.group(1)[i:i + 2], 16) / 255 for i in (0, 2, 4))
            elif bit == '</color>': now = (1, 1, 1)
            elif bit and bit[0] != '<': runs.append((bit, now))
        lines = [runs]
        if l['wrap'] and f.getlength(''.join(b for b, _ in runs)) > w * k + 2:
            lines, line, far = [], [], 0
            for bit, c in runs:
                for word in re.findall(r'\S+\s*|\s+', bit):
                    if far and far + f.getlength(word.rstrip()) > w * k: lines.append(line); line, far = [], 0
                    line.append((word, c)); far += f.getlength(word)
            lines.append(line)
        up, down = f.getmetrics(); tall = (up + down) * len(lines); al, row = l['align'] % 3, l['align'] // 3; top = (0, (h * k - tall) / 2, h * k - tall)[row]
        for i, line in enumerate(lines):
            wide = sum(f.getlength(b) for b, _ in line); pad = int(l['size'] * k * .4) + 2; im = Image.new('RGBA', (int(wide) + 2 * pad, up + down + 4), (255, 255, 255, 0)); d = ImageDraw.Draw(im); at = pad
            for b, c in line:
                part = Image.new('L', im.size, 0); ImageDraw.Draw(part).text((at, 0), b, 255, f); at += f.getlength(b); im.paste(tuple(round(255 * v) for v in c), (0, 0), part) if False else im.alpha_composite(Image.merge('RGBA', [Image.new('L', im.size, round(255 * v)) for v in c] + [part]))
            if l['slant']: im = im.transform(im.size, Image.AFFINE, (1, .2126, -.2126 * up, 0, 1, 0), Image.BICUBIC)
            px = np.array(im); solid = px[:, :, 3:] > 0; px[:, :, :3] = np.where(solid, px[:, :, :3], [round(255 * v) for v in line[0][1]] if line else 255); t = self.ctx.texture(im.size, 4, px[::-1].tobytes()); t.build_mipmaps(); t.filter = self.gl.LINEAR_MIPMAP_LINEAR, self.gl.LINEAR; t.repeat_x = t.repeat_y = False
            left = (0, (w * k - wide) / 2, w * k - wide)[al] - pad; quad(t, way, x + left / k, y + (top + i * (up + down)) / k, im.width / k, im.height / k, hue); t.release()


def build():
    r = subprocess.run(['dotnet', 'build', TOOL, '-v', 'q', '-nologo'], capture_output=True, text=True)
    if r.returncode: raise SystemExit('\n'.join(sorted({re.sub(r'\s*\[.*', '', l).split('/')[-1] for l in r.stdout.splitlines() if 'error' in l})[:40]) or r.stdout[-2000:] + r.stderr[-2000:])


def run(moments, **set_):
    models(); widths()
    if E('BUILT') != '1': build()
    for f in os.listdir(SHOTS): os.remove(os.path.join(SHOTS, f))
    r = subprocess.run(['dotnet', DLL, MODELS, RES, SHOTS, *(f'{k}={v}' for k, v in set_.items() if v is not None), *moments], capture_output=True, text=True); print(r.stdout.strip() + r.stderr[-3000:], flush=True)


if __name__ == '__main__':
    run(sys.argv[1:], **{k: E(k.upper()) for k in ('seed', 'place', 'skill', 'lines', 'wide', 'linear', 'viewer', 'pad', 'wears0', 'wears1')})
    if sys.argv[1] != 'list':
        press = Press(E('LINEAR') == '1')
        for name in sys.argv[1:]:
            if os.path.exists(f'{SHOTS}/{name}.json'): press.moment(name, E('HUD', '1') == '1', E('RAW')).save(os.path.join(WORK, name + E('TAG', '') + '.png'))
