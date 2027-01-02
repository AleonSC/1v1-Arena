"""Draws moments of Last Train with the game's own rules, view, shaders, models and HUD, without Unity: to look at a change.

    python3 press.py <moment> [<moment> ...]      work/<moment>.png
    python3 press.py menu                         Assets/Resources/LastTrain/Menu0-2.png: the desert, blue and red

A moment is a second, or something that happens (TrainSim's Happening), which one of its kind, and how long after it: 6.5, shot2+0.05, hurt1,
tunnel1, uncouple1+1.2, over1+3. Two bots play; what happened when is in work/shots/log.txt. SEED, SKILL, WHO=solo or client, WIDE=1.333 for another screen, LINES=1080 how high, HUD=0 without what's written over it, PAD=1 for a gamepad's buttons.
Needs .NET (Tools/TrainPress), glslangValidator, spirv-cross and: pip install bpy==5.3.1 numpy pillow moderngl fonttools
"""
import os, re, struct, subprocess, sys, tempfile
import numpy as np
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '..', '..'); WORK = os.path.join(HERE, 'work', 'press'); SHOTS = os.path.join(WORK, 'shots')
os.makedirs(SHOTS, exist_ok=True)
TOOL = os.path.join(ROOT, 'Tools', 'TrainPress'); DLL = os.path.join(TOOL, 'bin', 'Debug', 'net8.0', 'TrainPress.dll')
MADE = os.path.join(ROOT, 'Assets', 'Resources', 'LastTrain'); FONTS = os.path.join(ROOT, 'Assets', 'Resources', 'Fonts'); LETTERS = ('Sancreek-Regular', 'Ultra-Regular', 'Bevan-Regular')
BONES = 'Hips Spine Chest Neck Head ArmL ForeL HandL ArmR ForeR HandR LegL ShinL FootL LegR ShinR FootR'.split()
B = np.array([[-1, 0, 0], [0, 0, -1], [0, 1, 0.0]])  # from the game's axes to Blender's


# ---------------------------------------------------------------- what the game has in Resources

def models():
    """Every model in pieces, as Unity has them: work/press/<model>.<part>.npz, and lines for the tool."""
    lines = []; bpy = None
    for f in sorted(os.listdir(MADE)):
        if not f.endswith('.fbx'): continue
        name, path = f[:-4], os.path.join(MADE, f); note = os.path.join(WORK, name + '.txt')
        if not os.path.exists(note) or os.path.getmtime(note) < os.path.getmtime(path):
            if bpy is None: import bpy
            bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=path, colors_type='LINEAR'); own = [f'model {name}']
            for o in bpy.data.objects:
                if o.type == 'ARMATURE':
                    for b in BONES: own.append('bone ' + b + ' ' + ' '.join(f'{x:.6g}' for x in np.array(o.matrix_world @ o.data.bones[b].head_local) @ B))
                if o.type != 'MESH': continue
                me = o.data; me.calc_loop_triangles(); n = len(me.loops); M = np.array(o.matrix_world)
                def get(a, key, size, count): v = np.zeros(count * size, np.float32); a.foreach_get(key, v); return v.reshape(count, size)
                at = np.zeros(n, np.int32); me.loops.foreach_get('vertex_index', at)
                v = get(me.vertices, 'co', 3, len(me.vertices)) @ M[:3, :3].T + M[:3, 3]; nor = get(me.corner_normals, 'vector', 3, n) @ np.linalg.inv(M[:3, :3]); nor /= np.linalg.norm(nor, axis=1, keepdims=True)
                col = get(me.color_attributes[0].data, 'color', 4, n) if me.color_attributes else np.ones((n, 4), np.float32)
                ids, w = np.zeros((len(v), 4), np.int32), np.zeros((len(v), 4), np.float32); names = {g.index: g.name for g in o.vertex_groups}
                for i, q in enumerate(me.vertices):
                    for k, g in enumerate(sorted((g for g in q.groups if names[g.group] in BONES), key=lambda g: -g.weight)[:4]): ids[i, k], w[i, k] = BONES.index(names[g.group]), g.weight
                w /= np.maximum(w.sum(1, keepdims=True), 1e-6); tris = np.zeros(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get('loops', tris)
                np.savez(os.path.join(WORK, f'{name}.{o.name}.npz'), v=(v[at] @ B).astype('f4'), n=(nor @ B).astype('f4'), c=col, ids=ids[at], w=w[at], tris=tris); own.append(f'part {o.name} {int(bool(names))}')
            open(note, 'w').write('\n'.join(own) + '\n')
        lines += open(note).read().split('\n')[:-1]
    return lines


def resources():
    from fontTools.ttLib import TTFont
    lines = models()
    for f in LETTERS:
        p = os.path.join(FONTS, f + '.ttf')
        if not os.path.exists(p): continue
        t = TTFont(p); u = t['head'].unitsPerEm; lines.append(f'font {f}')
        lines += [f'letter {c} {t["hmtx"][g][0] / u:.5f}' for c, g in t.getBestCmap().items() if c < 0x2200]
    for d, _, fs in os.walk(MADE):
        for f in sorted(fs):
            if f.endswith('.png'): w, h = Image.open(os.path.join(d, f)).size; lines.append(f'picture LastTrain/{os.path.relpath(os.path.join(d, f), MADE)[:-4]} {w} {h}')
    open(os.path.join(WORK, 'resources.txt'), 'w').write('\n'.join(lines) + '\n')


# ---------------------------------------------------------------- the game's shaders

OWN = tempfile.TemporaryDirectory()  # several of these may be at it at once
UNITY = '''
float4 _VP0,_VP1,_VP2,_VP3,_M0,_M1,_M2,_M3,_V0,_V1,_V2; float3 _WorldSpaceCameraPos;
#define UNITY_MATRIX_VP float4x4(_VP0,_VP1,_VP2,_VP3)
#define UNITY_MATRIX_V float4x4(_V0,_V1,_V2,float4(0,0,0,1))
#define unity_ObjectToWorld float4x4(_M0,_M1,_M2,_M3)
float3 UnityObjectToWorldNormal(float3 n){ return normalize(mul((float3x3)unity_ObjectToWorld, n)); }
half3 GammaToLinearSpace(half3 s){ return s*(s*(s*0.305306011h+0.682171111h)+0.012522878h); }
struct v2f_img { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
struct appdata_img { float4 vertex : POSITION; float2 texcoord : TEXCOORD0; };
v2f_img vert_img(appdata_img v){ v2f_img o; o.pos=float4(v.vertex.xy,0,1); o.uv=v.texcoord; return o; }
'''


def glsl(src, entry, stage, tag):
    src = re.sub(r'^\s*#pragma.*$', '', src, flags=re.M).replace('#include "Train.cginc"', open(f'{MADE}/Train.cginc').read()).replace('#include "UnityCG.cginc"', UNITY).replace('unity_ObjectToWorld._m23', '_M2.w')
    src = '#define UNITY_COLORSPACE_GAMMA 1\n' + src; names = re.findall(r'sampler2D ([^;]+);', src)
    src = re.sub(r'sampler2D ([^;]+);', lambda m: ''.join(f'Texture2D {n.strip()}; SamplerState s{n.strip()}; ' for n in m[1].split(',')), src)
    src = re.sub(r'tex2Dlod\((\w+), float4\((.*?), 0, 0\)\)', r'\1.SampleLevel(s\1, float2(\2), 0)', src)
    src = re.sub(r'tex2Dlod\((\w+), float4\((.*?), 0, ([\w.]+)\)\)', r'\1.SampleLevel(s\1, float2(\2), \3)', src)
    f = os.path.join(OWN.name, f'{tag}.{stage}.hlsl'); open(f, 'w').write(src)
    for cmd in (['glslangValidator', '-D', '-V', '-S', stage, '-e', entry, '--source-entrypoint', entry, '--auto-map-locations', '--auto-map-bindings', '-o', f + '.spv', f], ['spirv-cross', f + '.spv', '--version', '430', '--no-es', '--glsl-emit-ubo-as-plain-uniforms']):
        r = subprocess.run(cmd, capture_output=True, text=True)
        if r.returncode: raise SystemExit(f'{tag} {stage}\n{r.stdout[-3000:]}{r.stderr[-3000:]}')
    return r.stdout


class Press:
    def __init__(self):
        import moderngl
        self.gl = moderngl; self.ctx = moderngl.create_context(standalone=True, backend='egl'); self.kept = {}
        self.solid, self.page = self.program('TrainSolid'), self.program('TrainPage')
        inks = open(os.path.join(ROOT, 'Assets', 'Scripts', 'Scenarios', 'LastTrain', 'TrainInk.cs')).read(); t = np.zeros((32, 4, 4), 'u1'); t[..., 3] = 255
        for i, row in enumerate(re.findall(r'\("(\w+)", "(\w{6})", "(\w{6})", "(\w{6})"\)', inks)): t[i, :, :3] = [[int(c[k:k + 2], 16) for k in (0, 2, 4)] for c in (*row[1:], row[3])]
        self.inks = self.ctx.texture((4, 32), 4, t.tobytes()); self.inks.filter = moderngl.NEAREST, moderngl.NEAREST

    def program(self, name):
        src = re.search(r'CGPROGRAM(.*?)ENDCG', open(f'{MADE}/{name}.shader').read(), re.S).group(1)
        v, f = glsl(src, 'vert_img' if 'vert_img' in src else 'vert', 'vert', name), glsl(src, 'frag', 'frag', name)
        for k, word in re.findall(r'layout\(location = (\d+)\) out \w+ (\w+);', v): v = re.sub(rf'\b{word}\b', f'vary{k}', v)
        for k, word in re.findall(r'layout\(location = (\d+)\) in \w+ (\w+);', f): f = re.sub(rf'\b{word}\b', f'vary{k}', f)
        return self.ctx.program(vertex_shader=v, fragment_shader=f)

    def give(self, p, values):
        for k in p:
            word = k.split('.')[-1].split('[')[0]
            if word in values:
                a = np.asarray(values[word], 'f4'); n = p[k].array_length * p[k].dimension; p[k].write(np.resize(a, n).tobytes())

    def hold(self, v, n, c, tris):
        """In the order of the shader's own attributes; loose corners."""
        p = self.solid; parts = dict(v_vertex=np.hstack([v, np.ones((len(v), 1))]), v_normal=n, v_color=c); names = [k for k in parts if k in p]
        data = np.hstack([parts[k][:, :p[k].dimension] for k in names]).astype('f4')
        return self.ctx.vertex_array(p, [(self.ctx.buffer(data.tobytes()), ' '.join(f'{p[k].dimension}f' for k in names), *names)], self.ctx.buffer(np.asarray(tris, 'u4').tobytes()))

    def finish(self, page, keys, line):
        """What's done to a page once it's printed. Here nothing is; Tools/TrainIntro runs TrainCut.shader."""
        return page

    def picture(self, lines, W, H):
        from numpy.linalg import inv
        world = {}; draws = []; own = {}
        def looks(q): return {k: [float(v)] for k, v in (x.split('=') for x in q)}
        for line in lines:
            q = line.split(' ')
            if q[0] == 'global': world[q[1]] = [float(x) for x in q[2:]]
            elif q[0] == 'mesh':
                nv, ni = int(q[2]), int(q[3]); a = np.array(q[4:4 + nv * 10], 'f4'); own[q[1]] = self.hold(a[:nv * 3].reshape(-1, 3), a[nv * 3:nv * 6].reshape(-1, 3), a[nv * 6:].reshape(-1, 4), np.array(q[4 + nv * 10:], 'u4'))
            elif q[0] == 'draw':
                if q[1] not in own and q[1] not in self.kept: d = np.load(os.path.join(WORK, q[1] + '.npz')); self.kept[q[1]] = self.hold(d['v'], d['n'], d['c'], d['tris'])
                m = [float(x) for x in q[2:14]]; draws.append((own.get(q[1]) or self.kept[q[1]], dict(looks(q[14:]), _M0=m[:4], _M1=m[4:8], _M2=m[8:12], _M3=(0, 0, 0, 1))))
            elif q[0] == 'skin':
                d = np.load(os.path.join(WORK, q[1] + '.npz')); n = 17 * 12; bones = np.array(q[2:2 + n], float).reshape(17, 3, 4); rest = self.rest
                turn = bones[:, :, :3]; move = bones[:, :, 3] - np.einsum('bij,bj->bi', turn, rest); R = np.einsum('vk,vkij->vij', d['w'], turn[d['ids']]); T = np.einsum('vk,vki->vi', d['w'], move[d['ids']])
                v = np.einsum('vij,vj->vi', R, d['v']) + T; draws.append((self.hold(v, np.einsum('vij,vj->vi', R, d['n']), d['c'], d['tris']), dict(looks(q[2 + n:]), _M0=(1, 0, 0, 0), _M1=(0, 1, 0, 0), _M2=(0, 0, 1, 0), _M3=(0, 0, 0, 1))))
        ctx = self.ctx; whole = Image.new('RGB', (W, H))
        for line in lines:
            q = line.split(' ')
            if q[0] != 'shot': continue
            a = [float(x) for x in q[1:23]]; rx, ry, rw, rh = a[:4]; eye, r, u, f = (np.array(a[k:k + 3]) for k in (4, 7, 10, 13)); fov, wide, fw, fh, near, far = a[16:22]; fw, fh = int(fw), int(fh); half = np.tan(np.radians(fov / 2))
            v = np.eye(4); v[0, :3], v[1, :3], v[2, :3] = r, u, f; v[:3, 3] = -v[:3, :3] @ eye
            vp = np.array([[1 / half / wide, 0, 0, 0], [0, 1 / half, 0, 0], [0, 0, (far + near) / (far - near), -2 * far * near / (far - near)], [0, 0, 1, 0]]) @ v
            g = dict(world, _WorldSpaceCameraPos=eye, _VP0=vp[0], _VP1=vp[1], _VP2=vp[2], _VP3=vp[3], _V0=v[0], _V1=v[1], _V2=-v[2])
            film = ctx.texture((fw, fh), 4, dtype='f2'); film.filter = self.gl.NEAREST, self.gl.NEAREST; film.repeat_x = film.repeat_y = False
            fb = ctx.framebuffer([film], ctx.depth_renderbuffer((fw, fh))); fb.use(); fb.clear(0, 0, 0, 0); ctx.enable(self.gl.DEPTH_TEST); ctx.disable(self.gl.CULL_FACE); ctx.disable(self.gl.BLEND); self.give(self.solid, g)
            for vao, look in draws: self.give(self.solid, dict(dict(_Flash=[0.0]), **look)); vao.render()
            self.film = np.frombuffer(film.read(), 'f2').reshape(fh, fw, 4)[::-1]
            w, h = round(rw * W), round(rh * H); out = ctx.texture((w, h), 4); ctx.framebuffer([out]).use(); ctx.disable(self.gl.DEPTH_TEST); film.use(0); self.inks.use(1); p = self.page
            for k in p:
                if 'MainTex' in k and 'Texel' not in k: p[k].value = 0
                if '_Inks' in k: p[k].value = 1
            self.give(p, dict(world, _MainTex_TexelSize=(1 / fw, 1 / fh, fw, fh), **{k: [float(x) for x in v.split(',')] for k, v in (x.split('=') for x in q[23:])}))
            ctx.vertex_array(p, [(ctx.buffer(np.array([-1, -1, 0, 1, 0, 0, 3, -1, 0, 1, 2, 0, -1, 3, 0, 1, 0, 2], 'f4').tobytes()), '4f 2f', 'v_vertex', 'v_texcoord')]).render()
            out = self.finish(out, film, next((l for l in lines if l.startswith('cut')), ''))
            whole.paste(Image.fromarray(np.frombuffer(out.read(), np.uint8).reshape(h, w, 4)[::-1, :, :3]), (round(rx * W), round((1 - ry - rh) * H)))
        return whole


# ---------------------------------------------------------------- the HUD

def written(im, lines):
    """The HUD over it: what GUI was asked for, see Tools/TrainPress/Scene.cs."""
    im = im.convert('RGBA'); pictures = {}; W, H = im.size
    for line in lines[lines.index('hud') + 1:]:
        q = line.split(' '); m = np.array([[*map(float, q[2:5])], [*map(float, q[5:8])], [0, 0, 1]]); x, y, w, h, r, g, b, a = map(float, q[8:16]); tint = np.array([r, g, b, a]); up = np.hypot(m[0, 1], m[1, 1])
        if q[0] == 'image':
            if q[1] not in pictures: pictures[q[1]] = Image.new('RGBA', (4, 4), (255,) * 4) if q[1] == 'white' else Image.open(os.path.join(MADE, '..', q[1] + '.png')).convert('RGBA')
            pic = pictures[q[1]]; u, v, uw, uh = map(float, q[16:20]); own = m @ np.array([[w, 0, x], [0, h, y], [0, 0, 1]])  # from 0..1 to the screen
            # texture coordinates go up, the picture goes down
            src = np.array([[uw * pic.width, 0, u * pic.width], [0, uh * pic.height, (1 - v - uh) * pic.height], [0, 0, 1]]); small = max(1, abs(uw) * pic.width / max(abs(w) * up, 1), abs(uh) * pic.height / max(abs(h) * up, 1))
        else:
            size, align, text = int(q[16]), int(q[17]), ' '.join(q[18:]); k = max(1, round(size * up * 2)); font = ImageFont.truetype(os.path.join(FONTS, q[1] + '.ttf'), k); up2, down = font.getmetrics(); tw = font.getlength(text); tall = up2 + down
            pic = Image.new('RGBA', (int(tw) + 2 * k, tall + 2 * k), (255, 255, 255, 0)); ImageDraw.Draw(pic).text((k, k), text, (255,) * 4, font); e = size / k; bw, bh = tw * e, tall * e
            x0 = x + (0, (w - bw) / 2, w - bw)[align % 3] - size; y0 = y + (0, (h - bh) / 2, h - bh)[align // 3] - size
            own = m @ np.array([[pic.width * e, 0, x0], [0, pic.height * e, y0], [0, 0, 1]]); src = np.diag([pic.width, pic.height, 1.0]); small = 2
        c = own @ np.array([[0, 1, 0, 1], [0, 0, 1, 1], [1, 1, 1, 1.0]]); l, t, rr, bb = max(0, int(c[0].min()) - 1), max(0, int(c[1].min()) - 1), min(W, int(c[0].max()) + 2), min(H, int(c[1].max()) + 2)
        if rr <= l or bb <= t or abs(np.linalg.det(own)) < 1e-3: continue
        s = 2; back = src @ np.linalg.inv(own) @ np.array([[1 / s, 0, l], [0, 1 / s, t], [0, 0, 1]])
        fine = pic
        if small > 1.5: f = small / 1.5; n = (max(1, round(pic.width / f)), max(1, round(pic.height / f))); back = np.diag([n[0] / pic.width, n[1] / pic.height, 1.0]) @ back; fine = pic.resize(n, Image.BOX)
        pre = np.asarray(fine).astype('f4') / 255; pre = pre * tint; pre[..., :3] *= pre[..., 3:]; bands = []
        for i in range(4): bands.append(np.asarray(Image.fromarray(pre[..., i]).transform(((rr - l) * s, (bb - t) * s), Image.AFFINE, tuple(back[:2].ravel()), Image.BILINEAR)))
        o = np.stack(bands, 2).reshape(bb - t, s, rr - l, s, 4).mean((1, 3)); box = np.asarray(im.crop((l, t, rr, bb))).astype('f4') / 255
        im.paste(Image.fromarray((np.clip(o[..., :3] + box[..., :3] * (1 - o[..., 3:]), 0, 1) * 255).round().astype('u1')), (l, t))
    return im.convert('RGB')


def shoot(moments, seed=3, skill=.7, wide=16 / 9, high=1080, who='solo', hud=True):
    resources(); subprocess.run(['dotnet', 'build', TOOL, '-v', 'q', '-nologo', '-clp:ErrorsOnly'], check=True); w = int(round(high * wide / 2)) * 2
    subprocess.run(['dotnet', DLL, WORK, str(seed), str(skill), str(w), str(high), who, *moments], check=True)
    press = Press(); press.rest = np.array([[float(x) for x in l.split()[2:]] for l in open(os.path.join(WORK, 'GunmanRed.txt')) if l.startswith('bone')])
    for m in moments:
        f = os.path.join(SHOTS, m + '.txt')
        if not os.path.exists(f): continue
        lines = open(f).read().split('\n')[:-1]; im = press.picture(lines[:lines.index('hud')], w, high)
        yield m, written(im, lines) if hud else im
        os.remove(f)


# ---------------------------------------------------------------- the menu's pictures

MENU = dict(seed=6, moment='shot2+0', eye=(1.6, 1.1, -5.6), look=(-0.25, 1.35, 0), fov=45, low=(-0.12, 0.04, 1), line=1.35, size=1024)


def menu():
    """Red shoots, and blue isn't there any more. In three layers, so they can move apart, and with thicker lines: it's shown small."""
    k = MENU; resources(); subprocess.run(['dotnet', 'build', TOOL, '-v', 'q', '-nologo', '-clp:ErrorsOnly'], check=True)
    n = k['size'] * 2; edge = int(24 * n / 1080 * k['line']); subprocess.run(['dotnet', DLL, WORK, str(k['seed']), '0.7', str(n), str(n), 'solo', k['moment']], check=True)
    press = Press(); press.rest = np.array([[float(x) for x in l.split()[2:]] for l in open(os.path.join(WORK, 'GunmanRed.txt')) if l.startswith('bone')])
    f = os.path.join(SHOTS, k['moment'] + '.txt'); lines = open(f).read().split('\n'); lines = lines[:lines.index('hud')]; os.remove(f)
    eye, look = np.array(k['eye'], float), np.array(k['look'], float); ahead = look - eye; ahead /= np.linalg.norm(ahead); right = np.cross([0, 1, 0], ahead); right /= np.linalg.norm(right); up = np.cross(ahead, right); tall = np.tan(np.radians(k['fov'] / 2)); fov = 2 * np.degrees(np.arctan(tall * (n + 2 * edge) / n)); low = np.array(k['low'], float); low /= np.linalg.norm(low)
    j = lambda v, c=' ': c.join(f'{x:.6g}' for x in v); one = n / 1080 * k['line']; old = next(l for l in lines if l.startswith('shot')); now = float(re.search(r'_Page=([^ ]+)', old)[1].split(',')[2])
    full = n + 2 * edge; tall *= full / n
    shot = f'shot 0 0 1 1 {j(eye)} {j(right)} {j(up)} {j(ahead)} {fov} 1 {full} {full} 0.12 2300 _Page={one:.6g},1,{now},0 _Ahead={j(ahead, ",")},0 _Aside={j(right * tall, ",")},0 _Above={j(up * tall, ",")},0 _Low={j(low, ",")},{2 * tall:.6g}'
    lines = [('global _TrainFlash 0 0 0 0' if l.startswith('global _TrainFlash') else l) for l in lines if not l.startswith('shot')]
    def who(l): return re.search(r'_Who=(\d)', l)[1] if '_Who=' in l else '-'
    def of(w): return [l for l in lines if l.startswith(('global', 'mesh')) or who(l) == w] + [shot]
    def layer(w): im = np.asarray(press.picture(of(w), full, full)).astype('f4') / 255; cut = slice(edge, -edge); return im[cut, cut], press.film[cut, cut, 1] > 0.5  # without the paper's edge
    def save(name, a): a = a.reshape(n // 2, 2, n // 2, 2, -1).mean((1, 3)); a = np.where(a[..., 3:] > 0, np.dstack([a[..., :3] / np.maximum(a[..., 3:], 1e-4), a[..., 3]]), 0) if a.shape[-1] == 4 else a; Image.fromarray((np.clip(a, 0, 1) * 255).round().astype('u1')).save(os.path.join(MADE, name + '.png'), optimize=True)
    save('Menu0', layer('-')[0]); sky = layer('nobody')[0]; ink = np.array([.122, .106, .227])
    for name, w in (('Menu1', '1'), ('Menu2', '0')):
        c, body = layer(w); line = np.clip(((sky - c) * (sky - ink)).sum(-1) / np.maximum(((sky - ink) ** 2).sum(-1), 0.02), 0, 1); line[line < 0.05] = 0  # what there is round them is their line, on the sky
        a = np.where(body, 1, line)[..., None]; c = np.where(body[..., None], c, ink); save(name, np.dstack([c * a, a]))
    gun = next(l for l in lines if l.startswith('draw Colt.') and who(l) == '0').split(' '); m = np.array(gun[2:14], float).reshape(3, 4); p = m @ (0, 0.071, 0.262, 1) - eye; spot = np.array([p @ right, p @ up]) / (p @ ahead) / tall * full / n * 150
    print('The muzzle, for GameArt.cs:', spot.round(1) * (1, -1))


if __name__ == '__main__':
    if sys.argv[1:] == ['menu']: menu(); raise SystemExit
    E = os.environ.get
    for m, im in shoot(sys.argv[1:], int(E('SEED', 3)), float(E('SKILL', .7)), float(E('WIDE', 16 / 9)), int(E('LINES', 1080)), E('WHO', 'solo'), E('HUD', '1') == '1'): im.save(os.path.join(HERE, 'work', E('TAG', '') + m + '.png')); print(m)
