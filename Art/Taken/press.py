"""Draws moments of Taken with the game's own rules, view, shaders and models, without Unity: to look at a change, and for the menu's pictures.

    python3 press.py list                         what happens in this round, and when
    python3 press.py <moment> [<moment> ...]      work/<moment>.png

A moment is a second, or something that happened, which one of its kind and how long after: 12.5  ripped1+0.3  landed+1  shot+0.05. With =alien or =farmer
behind it, it's that one's view. Two bots play. SEED, SKILL (0 to 1), LINES=1080 how high, WIDE=1.7778, BOTH=1 split screen, LINEAR=1 as Unity does it
in linear colour, HUD=0, PAGE=0 for what the page is made from. Needs .NET (Tools/TakenPress), glslangValidator, spirv-cross and moderngl.
"""
import base64, os, re, struct, subprocess, sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); WORK = os.environ.get('TAKEN_WORK', os.path.join(HERE, 'work')); SHOTS = os.path.join(WORK, 'shots'); MODELS = os.path.join(WORK, 'models')
MADE = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Taken'); FONTS = os.path.join(MADE, '..', 'Fonts'); TOOL = os.path.join(HERE, '..', '..', 'Tools', 'TakenPress'); DLL = os.path.join(TOOL, 'bin', 'Debug', 'net8.0', 'TakenPress.dll')
FILES = ('Alien', 'Farmer', 'Cow', 'Ship', 'Props', 'Farm', 'Plants'); E = os.environ.get
for d in (SHOTS, MODELS): os.makedirs(d, exist_ok=True)


def models():
    """The game's .fbx files as Unity has them, for the program and for the pictures: z up, in centimetres, mirrored."""
    late = [f for f in FILES if not os.path.exists(f'{MODELS}/{f}.model') or os.path.getmtime(f'{MODELS}/{f}.model') < os.path.getmtime(f'{MADE}/{f}.fbx')]
    if not late: return
    import bpy
    for name in late:
        bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f'{MADE}/{name}.fbx'); bpy.context.view_layer.update(); parts = []
        for o in bpy.data.objects:
            if o.type != 'MESH': continue
            me = o.data; m = o.matrix_world.copy(); p = m.translation.copy(); m.translation = (0, 0, 0); me.transform(m); me.calc_loop_triangles(); n = len(me.loops)
            def take(src, what, size, kind='f4'): a = np.zeros(n * size, kind); src.foreach_get(what, a); return a.reshape(n, size)
            which = take(me.loops, 'vertex_index', 1, 'i4')[:, 0]; co = np.empty(len(me.vertices) * 3, 'f4'); me.vertices.foreach_get('co', co)
            v = np.concatenate([co.reshape(-1, 3)[which] * [-.01, .01, .01], take(me.corner_normals, 'vector', 3) * [-1, 1, 1], *(take(me.uv_layers[k].data, 'uv', 2) for k in ('UVMap', 'Kind')), take(me.color_attributes['Col'].data, 'color_srgb', 4)], 1)
            t = np.empty(len(me.loop_triangles) * 3, 'i4'); me.loop_triangles.foreach_get('loops', t); _, first, back = np.unique(np.round(v, 6), axis=0, return_index=True, return_inverse=True)
            parts.append((o.name.split('.')[0], (-p.x, p.z, -p.y), v[first], back.reshape(-1)[t].reshape(-1, 3)[:, ::-1]))
        with open(f'{MODELS}/{name}.model', 'wb') as f:
            f.write(struct.pack('<i', len(parts)))
            for part, at, v, t in parts:
                word = part.encode(); f.write(struct.pack('<B', len(word)) + word + struct.pack('<3f2i', *at, len(v), t.size)); a = np.zeros(len(v), [('v', '<f4', 10), ('c', 'u1', 4)]); a['v'] = v[:, :10]; a['c'] = np.round(np.clip(v[:, 10:], 0, 1) * 255); f.write(a.tobytes()); f.write(t.astype('<i4').tobytes())


def widths():
    from PIL import ImageFont
    with open(f'{MODELS}/widths.txt', 'w') as f:
        for word, font in LETTERS.items(): q = ImageFont.truetype(os.path.join(FONTS, font), 200, layout_engine=ImageFont.Layout.BASIC); f.write(word + ' ' + ' '.join(f'{q.getlength(chr(i)) / 200 * HIGH[word]:.4f}' for i in range(256)) + '\n')


LETTERS = {'comic': 'Bangers-Regular.ttf', 'caption': 'ComicNeue-Bold.ttf'}; HIGH = {'comic': .92, 'caption': .90}  # how much smaller than its size Unity draws a letter

# What the shaders ask of Unity. Depth is OpenGL's; shadows are looked up in maps that draw() makes.
UNITY = '''
float4 _VP0,_VP1,_VP2,_VP3,_V0,_V1,_V2,_M0,_M1,_M2,_I0,_I1,_I2; float3 _WorldSpaceCameraPos; float4 _ScreenParams,_ZBufferParams;
#define UNITY_MATRIX_VP float4x4(_VP0,_VP1,_VP2,_VP3)
#define UNITY_MATRIX_V float4x4(_V0,_V1,_V2,float4(0,0,0,1))
#define unity_ObjectToWorld float4x4(_M0,_M1,_M2,float4(0,0,0,1))
#define unity_WorldToObject float4x4(_I0,_I1,_I2,float4(0,0,0,1))
#define UNITY_INITIALIZE_OUTPUT(t,o) o=(t)0
#define UNITY_SHADOW_COORDS(n)
#define UNITY_TRANSFER_SHADOW(o,u)
#define UNITY_DECLARE_DEPTH_TEXTURE(t) sampler2D t
#define SAMPLE_DEPTH_TEXTURE_PROJ(t,u) tex2Dproj_(t##_X,(u))
#define SAMPLE_DEPTH_TEXTURE_LOD(t,u) (tex2Dlod(t,u).r)
#define UNITY_PROJ_COORD(u) (u)
float LinearEyeDepth(float d){ return 1.0/(_ZBufferParams.z*d+_ZBufferParams.w); }
float4 ComputeScreenPos(float4 p){ return float4((p.x+p.w)*0.5,(p.y+p.w)*0.5,p.z,p.w); }
float3 GammaToLinearSpace(float3 s){ return s*(s*(s*0.305306011+0.682171111)+0.012522878); }
float3 LinearToGammaSpace(float3 l){ return max(1.055*pow(max(l,0.0),0.416666667)-0.055,0.0); }
struct v2f_img { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
struct appdata_img { float4 vertex : POSITION; float2 texcoord : TEXCOORD0; };
v2f_img vert_img(appdata_img v){ v2f_img o; o.pos=float4(v.vertex.xy,0,1); o.uv=v.texcoord; return o; }
'''
LIGHT = '''
float4 _L0,_L1,_L2,_L3,_LightColor0,_WorldSpaceLightPos0,_Press; sampler2D _PressShadow;
float PressShadow(float3 p, float3 n){
  float4 q=mul(float4x4(_L0,_L1,_L2,_L3),float4(p+n*_Press.y,1)); if(_Press.x>0.5&&q.w<=0.01) return 0; float3 c=q.xyz/q.w*0.5+0.5; if(any(c.xy<0)||any(c.xy>1)) return _Press.x>0.5?0.0:1.0; float s=0;
  [unroll] for(int i=0;i<9;i++) s+=step(c.z-_Press.z,tex2Dlod(_PressShadow,float4(c.xy+float2(i%3-1,i/3-1)*_Press.w,0,0)).r); s/=9.0;
  if(_Press.x>0.5){ float r=length(c.xy*2-1); float3 to=_WorldSpaceLightPos0.xyz-p; float far=dot(to,to)*_LightColor0.w; s*=saturate((1-r)*4)*saturate(1-far)/(1+25*far); } return s; }
#define UNITY_LIGHT_ATTENUATION(a,i,p) float a=PressShadow(p,normalize(i.normal));
#define V2F_SHADOW_CASTER float4 pos : SV_POSITION
#define TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) o.pos=mul(UNITY_MATRIX_VP,mul(unity_ObjectToWorld,float4(v.vertex.xyz,1)));
#define SHADOW_CASTER_FRAGMENT(i) return 0;
'''


def glsl(src, entry, stage, tag, linear):
    src = re.sub(r'^\s*#pragma.*$', '', src, flags=re.M).replace('#include "Taken.cginc"', open(f'{MADE}/Taken.cginc').read()).replace('#include "UnityCG.cginc"', UNITY).replace('#include "UnityLightingCommon.cginc"', '').replace('#include "AutoLight.cginc"', LIGHT)
    src = ('' if linear else '#define UNITY_COLORSPACE_GAMMA 1\n') + src
    src = src.replace('SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.screen))', 'tex2Dlod(_CameraDepthTexture, float4(i.screen.xy / i.screen.w, 0, 0)).r').replace('SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(uv, 0, 0))', 'tex2Dlod(_CameraDepthTexture, float4(uv, 0, 0)).r').replace('UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);', 'sampler2D _CameraDepthTexture;')
    src = re.sub(r'sampler2D (\w+);', r'Texture2D \1; SamplerState s\1;', src); src = re.sub(r'tex2Dlod\((\w+), ?float4\(', r'TEXLOD(\1, s\1, float4(', src); src = '#define TEXLOD(t,s,u) t.SampleLevel(s,(u).xy,0)\n' + src
    f = os.path.join(WORK, f'{tag}.{stage}.hlsl'); open(f, 'w').write(src)
    for cmd in (['glslangValidator', '-D', '-V', '-S', stage, '-e', entry, '--source-entrypoint', entry, '--auto-map-locations', '--auto-map-bindings', '-o', f + '.spv', f], ['spirv-cross', f + '.spv', '--version', '430', '--no-es', '--glsl-emit-ubo-as-plain-uniforms']):
        r = subprocess.run(cmd, capture_output=True, text=True)
        if r.returncode: raise SystemExit(f'{tag} {stage}\n{r.stdout[-3000:]}{r.stderr[-3000:]}')
    return r.stdout


class Press:
    def __init__(self, linear):
        import moderngl
        self.gl = moderngl; self.ctx = moderngl.create_context(standalone=True, backend='egl'); self.linear = linear; self.programs, self.meshes, self.buffers = {}, {}, {}
        for name, n in (('TakenSolid', 3), ('TakenSky', 1), ('TakenCone', 1), ('TakenGlass', 1), ('TakenGhost', 1), ('TakenBits', 1), ('TakenPage', 2)):
            text = open(f'{MADE}/{name}.shader').read(); shared = ''.join(re.findall(r'CGINCLUDE(.*?)ENDCG', text, re.S))
            for i, src in enumerate(re.findall(r'CGPROGRAM(.*?)ENDCG', text, re.S)):
                pragma = lambda w: re.search(rf'#pragma {w} (\w+)', src).group(1); tag = name + (str(i) if n > 1 else ''); v, f = glsl(shared + src, pragma('vertex'), 'vert', tag, linear), glsl(shared + src, pragma('fragment'), 'frag', tag, linear)
                for k, word in re.findall(r'layout\(location = (\d+)\) out \w+ (\w+);', v): v = re.sub(rf'\b{word}\b', f'vary{k}', v)
                for k, word in re.findall(r'layout\(location = (\d+)\) in \w+ (\w+);', f): f = re.sub(rf'\b{word}\b', f'vary{k}', f)
                self.programs[name, i] = self.ctx.program(vertex_shader=v, fragment_shader=f)
        self.quad = self.ctx.buffer(np.array([-1, -1, 0, 1, 0, 0, 3, -1, 0, 1, 2, 0, -1, 3, 0, 1, 0, 2], 'f4').tobytes())

    def mesh(self, word):
        if word not in self.meshes:
            if word.startswith('made'):
                d = open(f'{SHOTS}/{word}.mesh', 'rb').read(); n, m = struct.unpack_from('<2i', d); v = np.frombuffer(d, '<f4', n * 18, 8).reshape(n, 18); t = np.frombuffer(d, '<i4', m, 8 + n * 72)
            else:
                name, part = word.split('/'); d = open(f'{MODELS}/{name}.model', 'rb').read(); at = 4
                for _ in range(struct.unpack_from('<i', d)[0]):
                    k = d[at]; one = d[at + 1:at + 1 + k].decode(); at += 1 + k; n, m = struct.unpack_from('<2i', d, at + 12); at += 20; a = np.frombuffer(d, [('v', '<f4', 10), ('c', 'u1', 4)], n, at); at += n * 44; t = np.frombuffer(d, '<i4', m, at); at += m * 4
                    v = np.concatenate([a['v'], a['c'] / 255, np.zeros((n, 4))], 1); self.meshes[f'{name}/{one}'] = self.ctx.buffer(v.astype('f4').tobytes()), self.ctx.buffer(t.astype('u4').tobytes()), v, t
                return self.meshes[word]
            self.meshes[word] = self.ctx.buffer(v.astype('f4').tobytes()), self.ctx.buffer(t.astype('u4').tobytes()), v, t
        return self.meshes[word]

    def give(self, p, values):
        for k in p:
            word = k.split('.')[-1].split('[')[0]
            if word in values:
                q = np.asarray(values[word], 'f4').reshape(-1); size = getattr(p[k], 'dimension', 1) * getattr(p[k], 'array_length', 1); p[k].write(np.resize(q, size).tobytes() if len(q) >= size else np.pad(q, (0, size - len(q))).tobytes())

    def bind(self, p, **textures):
        for i, (word, t) in enumerate(textures.items()):
            for k in p:
                if word in k and 'Combined' in k: t.use(i); p[k].value = i

    def draw(self, key, word, values):
        p = self.programs[key]
        if (word, key) not in self.buffers:
            v, t, _, _ = self.mesh(word); names, kinds = [], []
            for w, n in (('v_vertex', 3), ('v_normal', 3), ('v_uv', 2), ('v_made', 2), ('v_color', 4), ('v_tangent', 4)):
                w = next((x for x in p if x == w or x == 'vertex' and w == 'v_vertex' or x == 'v_more' and w == 'v_made'), None)
                if w: kinds.append(f'{n}f'); names.append(w)
                else: kinds.append(f'{n * 4}x')
            self.buffers[word, key] = self.ctx.vertex_array(p, [(v, ' '.join(kinds), *names)], t)
        self.give(p, values); self.buffers[word, key].render()

    def full(self, key, values, **textures):
        p = self.programs[key]; self.bind(p, **textures); self.give(p, values); self.ctx.vertex_array(p, [(self.quad, '4f 2f', 'v_vertex', 'v_texcoord')]).render()

    def view(self, W, H, lines, page=True):
        """One camera's picture: lines from `camera` to `done`."""
        ctx, gl = self.ctx, self.gl; c = [float(x) for x in lines[0].split(' ')[1].split(',')]; w, h = round(W * c[2]), round(H * c[3]); fov, near, far = c[4:7]; eye, r, u, f = (np.array(c[i:i + 3]) for i in (7, 10, 13, 16))
        def rows(eye, r, u, f): m = np.eye(4); m[0, :3], m[1, :3], m[2, :3] = r, u, f; m[:3, 3] = -m[:3, :3] @ eye; return m
        def lens(half, wide, near, far): return np.array([[1 / half / wide, 0, 0, 0], [0, 1 / half, 0, 0], [0, 0, (far + near) / (far - near), -2 * far * near / (far - near)], [0, 0, 1, 0]])
        give = lambda m: {f'_VP{i}': m[i] for i in range(4)}
        pairs = lambda s: {} if s == '-' else {k: [float(x) for x in v.split(',')] for k, v in (q.split('=') for q in s.split(';'))}
        v = rows(eye, r, u, f); vp = lens(np.tan(np.radians(fov / 2)), w / h, near, far) @ v; g = pairs(lines[1].split(' ', 1)[1]); g.update(give(vp), _WorldSpaceCameraPos=eye, _ScreenParams=(w, h, 1 + 1 / w, 1 + 1 / h), _ZBufferParams=(1 - far / near, far / near, 1 / far - 1 / near, 1 / near), _V0=(*r, -r @ eye), _V1=(*u, -u @ eye), _V2=(*-f, f @ eye))
        shots, blits, lights = [], [], []
        for l in lines[2:]:
            q = l.split(' ')
            if q[0] == 'texture': roofs = ctx.texture((int(q[2]), int(q[3])), 4, base64.b64decode(q[4])); roofs.repeat_x = roofs.repeat_y = False
            elif q[0] == 'light': lights.append((q[1], [float(x) for x in q[2].split(',')]))
            elif q[0] == 'draw':
                m = np.array([float(x) for x in q[6].split(',')]).reshape(3, 4); full = np.vstack([m, [0, 0, 0, 1]]); inv = np.linalg.inv(full) if abs(np.linalg.det(full)) > 1e-14 else np.eye(4)
                shots.append(dict(mesh=q[1], shader=q[2], queue=int(q[3]), casts=int(q[4]), values={**{f'_M{i}': m[i] for i in range(3)}, **{f'_I{i}': inv[i] for i in range(3)}, **pairs(q[7]), **pairs(q[8])}))
            elif q[0] == 'blit': blits.append((q[1], q[2], q[3], int(q[4]), pairs(q[5]), q[6]))
        solid = [s for s in shots if s['shader'] == 'TakenSolid']; ctx.disable(gl.BLEND); ctx.enable(gl.DEPTH_TEST); ctx.disable(gl.CULL_FACE)

        def shadow(m, size, eyeless):
            t = ctx.depth_texture((size, size)); t.compare_func = ''; t.filter = gl.NEAREST, gl.NEAREST; t.repeat_x = t.repeat_y = False; fb = ctx.framebuffer(depth_attachment=t); fb.use(); fb.clear(depth=1.0)
            for s in solid:
                if s['casts'] and not s['mesh'].startswith('Farm/Ground'): self.draw(('TakenSolid', 2), s['mesh'], {**g, **give(m), **s['values']})
            return t
        maps = []
        for kind, l in lights:
            col, power, reach, angle, first, at, lr, lu, lf = l[0:3], l[3], l[4], l[5], l[6], np.array(l[7:10]), *(np.array(l[i:i + 3]) for i in (10, 13, 16))
            raw = np.array(col) * power; shown = np.where(raw <= .04045, raw / 12.92, ((raw + .055) / 1.055) ** 2.4) if self.linear else raw  # Unity takes the product for a colour picked by eye
            if kind == 'Directional':
                half = 42.; mid = eye + f * 18; mid = np.array([np.clip(mid[0], -40, 40), 0, np.clip(mid[2], -34, 34)]); m = np.diag([1 / half, 1 / half, 1 / 120, 1]) @ rows(mid, lr, lu, lf); sun = dict({f'_L{i}': m[i] for i in range(4)}, _WorldSpaceLightPos0=(*-lf, 0), _LightColor0=(*shown, 1), _Press=(0, .03, .0006, 1 / 4096)), shadow(m, 4096, True)
            else: m = lens(np.tan(np.radians(angle / 2)), 1, max(first, .05), reach) @ rows(at, lr, lu, lf); maps.append((dict({f'_L{i}': m[i] for i in range(4)}, _WorldSpaceLightPos0=(*at, 1), _LightColor0=(*shown, 1 / reach ** 2), _Press=(1, .015, .0004, 1 / 1024)), shadow(m, 1024, False)))
        seen = ctx.texture((w, h), 4, internal_format=0x8C43 if self.linear else None); depth = ctx.depth_texture((w, h)); depth.compare_func = ''; depth.filter = gl.NEAREST, gl.NEAREST; depth.repeat_x = depth.repeat_y = False; seen.repeat_x = seen.repeat_y = False
        # First the depth on its own, as Unity does for whoever asks for it
        only = ctx.framebuffer(depth_attachment=depth); only.use(); only.clear(depth=1.0)
        for s in solid:
            if s['casts'] != 3: self.draw(('TakenSolid', 2), s['mesh'], {**g, **s['values']})
        own = ctx.depth_renderbuffer((w, h)); fb = ctx.framebuffer([seen], own); fb.use(); fb.clear(0, 0, 0, 0, depth=1.0)
        if self.linear: ctx.enable_direct(0x8DB9)
        shown = [s for s in solid if s['casts'] != 3]; p = self.programs['TakenSolid', 0]; self.bind(p, _TakenRoofs=roofs, _PressShadow=sun[1])
        ctx.enable(gl.CULL_FACE); ctx.front_face = 'cw'
        for s in shown: self.draw(('TakenSolid', 0), s['mesh'], {**g, **sun[0], **s['values']})
        ctx.enable(gl.BLEND); fb.depth_mask = False; ctx.depth_func = '<='; p = self.programs['TakenSolid', 1]; ctx.blend_func = gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA, gl.ZERO, gl.ONE
        for look, t in maps:
            self.bind(p, _TakenRoofs=roofs, _PressShadow=t)
            for s in shown: self.draw(('TakenSolid', 1), s['mesh'], {**g, **look, **s['values']})
        ctx.disable(gl.CULL_FACE)
        order = {'TakenSky': 0, 'TakenGlass': 1, 'TakenCone': 2, 'TakenBits': 3, 'TakenGhost': 4}
        for s in sorted((s for s in shots if s['shader'] in order), key=lambda s: order[s['shader']]):
            if s['shader'] == 'TakenSky': ctx.disable(gl.BLEND); ctx.enable(gl.DEPTH_TEST)
            else: ctx.enable(gl.BLEND); ctx.blend_func = (gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA, gl.ZERO, gl.ONE_MINUS_SRC_ALPHA if s['shader'] == 'TakenBits' else gl.ONE)
            if s['shader'] in ('TakenCone', 'TakenGhost'): ctx.disable(gl.DEPTH_TEST)
            else: ctx.enable(gl.DEPTH_TEST)
            if s['shader'] in ('TakenCone', 'TakenGlass', 'TakenGhost'): ctx.enable(gl.CULL_FACE); ctx.front_face = 'ccw' if s['shader'] == 'TakenCone' else 'cw'
            else: ctx.disable(gl.CULL_FACE)
            self.bind(self.programs[s['shader'], 0], _TakenRoofs=roofs, _CameraDepthTexture=depth); self.draw((s['shader'], 0), s['mesh'], {**g, **s['values']})
        fb.depth_mask = True; ctx.disable(gl.CULL_FACE); ctx.disable(gl.BLEND); ctx.disable(gl.DEPTH_TEST); ctx.depth_func = '<'
        named = {'source': seen}
        for src, to, shader, n, values, textures in blits if page else ():
            t = named[src.split(':')[0]]; q = to.split(':'); out = ctx.texture((w, h) if to == 'null' else (int(q[1]), int(q[2])), 1 if 'R8' in to else 4, internal_format=0x8C43 if self.linear and to == 'null' else None); out.repeat_x = out.repeat_y = False; named[q[0]] = out
            ctx.framebuffer([out]).use(); self.full((shader, n), {**g, **values, '_MainTex_TexelSize': (1 / t.width, 1 / t.height, t.width, t.height)}, _MainTex=t, _CameraDepthTexture=depth, **{k: named[x.split(':')[0]] for k, x in (y.split('=') for y in textures.split(';') if y) if x.split(':')[0] in named})
        a = named.get('null', seen); return round(W * c[0]), round(H * (1 - c[1] - c[3])), np.frombuffer(a.read(), np.uint8).reshape(h, w, 4)[::-1, :, :3 if page else 4]

    def picture(self, name, hud=True, page=True):
        from PIL import Image
        lines = open(f'{SHOTS}/{name}.txt').read().splitlines(); W, H = map(int, lines[0].split()[1:]); out = np.zeros((H, W, 3 if page else 4), np.uint8); i = 1
        while lines[i] != 'hud':
            j = lines.index('done', i); x, y, a = self.view(W, H, lines[i:j], page); out[y:y + a.shape[0], x:x + a.shape[1]] = a; i = j + 1
        for t in list(self.buffers): self.buffers.pop(t).release() if t[0].startswith('made') else None
        im = Image.fromarray(out); return written(im.convert('RGBA'), lines[i + 1:]).convert('RGB') if hud and page else im


def written(im, lines):
    """What TakenHud.cs puts over it: see Tools/TakenPress/Hud.cs."""
    from PIL import Image, ImageDraw, ImageFont
    k = im.height / 1080; fine = 2; font = lambda word, size: ImageFont.truetype(os.path.join(FONTS, LETTERS[word]), max(1, round(size)), layout_engine=ImageFont.Layout.BASIC)
    for l in lines:
        q = l.split(' '); x, y, w, h, big, turn, r, g, b, a = map(float, q[1:11]); col = tuple(round(255 * min(1, max(0, v))) for v in (r, g, b, a)); s = big * k * fine
        if q[0] in LETTERS:
            size, al, line = int(q[11]), int(q[12]), float(q[13]); text = re.sub('<.*?>', '', ' '.join(q[14:])); f = font(q[0], size * HIGH[q[0]] * s); wide = max(w * s, f.getlength(text)) + 60 * k * fine + 2 * line * s; high = max(h * s, size * 1.4 * s)
            one = Image.new('RGBA', (int(wide), int(high)), col[:3] + (0,)); d = ImageDraw.Draw(one); px = wide / 2 + (0 if al % 3 == 1 else (al % 3 - 1) * w * s / 2); py = high / 2 if al >= 3 else high / 2 - h * s / 2 + size * .6 * s
            if line > 0: d.text((px, py), text, col, f, 'lmr'[al % 3] + 'm', stroke_width=round(line * s), stroke_fill=(23, 20, 28, col[3]))
            d.text((px, py), text, col, f, 'lmr'[al % 3] + 'm')
        else:
            W_, H_ = max(1, w * s), max(1, h * s); one = Image.new('RGBA', (int(W_) + 4, int(H_) + 4), col[:3] + (0,)); d = ImageDraw.Draw(one); box = (2, 2, 1 + W_, 1 + H_)
            if q[0] == 'fill': d.rectangle(box, col)
            elif q[0] == 'circle': d.ellipse(box, col)
            elif q[0].startswith('triangle'): d.polygon([(2 + W_ / 2, 2 if q[0] == 'triangle' else 2 + H_), (2, 2 + H_ if q[0] == 'triangle' else 2), (2 + W_, 2 + H_ if q[0] == 'triangle' else 2)], col)
        if abs(turn) > .05: one = one.rotate(-turn, Image.BICUBIC, expand=True)
        cx, cy = x * k * fine, y * k * fine; x0, y0 = int(np.floor((cx - one.width / 2) / fine)), int(np.floor((cy - one.height / 2) / fine)); full = Image.new('RGBA', (one.width + 2 * fine, one.height + 2 * fine), col[:3] + (0,)); full.paste(one, (round(cx - one.width / 2 - x0 * fine), round(cy - one.height / 2 - y0 * fine)))
        full = full.resize((full.width // fine, full.height // fine), Image.BOX) if full.width >= fine and full.height >= fine else full
        x1, y1 = max(0, -x0), max(0, -y0)
        if x1 < full.width and y1 < full.height and x0 < im.width and y0 < im.height: im.alpha_composite(full.crop((x1, y1, full.width, full.height)), (max(0, x0), max(0, y0)))
    return im


def build():
    r = subprocess.run(['dotnet', 'build', TOOL, '-v', 'q', '-nologo'], capture_output=True, text=True)
    if r.returncode: raise SystemExit('\n'.join(sorted({re.sub(r'\s*\[.*', '', l).split('/')[-1] for l in r.stdout.splitlines() if 'error' in l})[:40]) or r.stdout[-2000:] + r.stderr[-2000:])


def run(names, who=0, lines=1080, wide=16 / 9, linear=False, seed=5, skill=.8):
    models(); widths(); build()
    for f in os.listdir(SHOTS): os.remove(os.path.join(SHOTS, f))
    r = subprocess.run(['dotnet', DLL, MODELS, SHOTS, str(seed), str(skill), str(who), str(lines), str(wide), str(int(linear)), *names], capture_output=True, text=True); print(r.stdout.strip() + r.stderr[-3000:], flush=True)


if __name__ == '__main__':
    linear = E('LINEAR') == '1'; run(sys.argv[1:], -1 if E('BOTH') == '1' else 0, int(E('LINES', 1080)), float(E('WIDE', 16 / 9)), linear, int(E('SEED', 5)), float(E('SKILL', .8)))
    if sys.argv[1] != 'list':
        press = Press(linear)
        for name in sys.argv[1:]:
            if os.path.exists(f'{SHOTS}/{name}.txt'): press.picture(name, E('HUD', '1') == '1', E('PAGE', '1') == '1').save(os.path.join(WORK, name + E('TAG', '') + '.png'))
