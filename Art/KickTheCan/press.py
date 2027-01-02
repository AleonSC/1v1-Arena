"""Draws moments of Kick the Can with the game's own rules, drawing, shaders and models, without Unity: to look at a change, and for the menu's pictures.

    python3 press.py <moment> [<moment> ...]      work/<moment>.png
    python3 press.py menu                         Assets/Resources/KickTheCan/Menu*.png

A moment is a second, or what happened and how long ago: 12.5, boot3+0.1, bump+0.8, thumb2, floored, rewind+0.3. Two bots play. SEED, SKILL, WIDE=1.6 for another screen,
HUD=0 without what's written over it, HELD=0 without the small pictures (1: only Red's, 2: only Blue's, 3: both), PAGE=0 for the plain picture, LINES=1080 how high. Needs .NET (Tools/TinPress), glslangValidator, spirv-cross and moderngl.
"""
import os, re, struct, subprocess, sys
import numpy as np, moderngl
from PIL import Image, ImageDraw, ImageFont
HERE = os.path.dirname(os.path.abspath(__file__)); WORK = os.path.join(HERE, 'work'); SHOTS = os.path.join(WORK, 'shots'); os.makedirs(SHOTS, exist_ok=True)
TOOL = os.path.join(HERE, '..', '..', 'Tools', 'TinPress'); DLL = os.path.join(TOOL, 'bin', 'Debug', 'net8.0', 'TinPress.dll'); MADE = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'KickTheCan'); LIST = os.path.join(MADE, 'SignsList.txt')

UNITY = '''
float4 _VP0,_VP1,_VP2,_VP3,_M0,_M1,_M2,_M3; float3 _WorldSpaceCameraPos;
#define UNITY_MATRIX_VP float4x4(_VP0,_VP1,_VP2,_VP3)
#define unity_ObjectToWorld float4x4(_M0,_M1,_M2,_M3)
float3 UnityObjectToWorldNormal(float3 n){ return normalize(mul((float3x3)unity_ObjectToWorld, n)); }
half3 GammaToLinearSpace(half3 s){ return s*(s*(s*0.305306011h+0.682171111h)+0.012522878h); }
struct v2f_img { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
struct appdata_img { float4 vertex : POSITION; float2 texcoord : TEXCOORD0; };
v2f_img vert_img(appdata_img v){ v2f_img o; o.pos=float4(v.vertex.xy,0,1); o.uv=v.texcoord; return o; }
'''


def glsl(src, entry, stage, tag):
    src = re.sub(r'^\s*#pragma.*$', '', src, flags=re.M).replace('#include "Tin.cginc"', open(f'{MADE}/Tin.cginc').read()).replace('#include "UnityCG.cginc"', UNITY)
    src = '#define UNITY_COLORSPACE_GAMMA 1\n' + src; src = re.sub(r'sampler2D (\w+);', r'Texture2D \1; SamplerState s\1;', src)
    src = re.sub(r'tex2Dlod\((\w+), float4\((.*?), 0, 0\)\)', r'\1.SampleLevel(s\1, \2, 0)', src).replace('sfilm', 's##film') # in a macro
    f = os.path.join(WORK, f'{tag}.{stage}.hlsl'); open(f, 'w').write(src)
    for cmd in (['glslangValidator', '-D', '-V', '-S', stage, '-e', entry, '--source-entrypoint', entry, '--auto-map-locations', '--auto-map-bindings', '-o', f + '.spv', f], ['spirv-cross', f + '.spv', '--version', '430', '--no-es', '--glsl-emit-ubo-as-plain-uniforms']):
        r = subprocess.run(cmd, capture_output=True, text=True)
        if r.returncode: raise SystemExit(f'{tag} {stage}\n{r.stdout[-3000:]}{r.stderr[-3000:]}')
    return r.stdout


def program(name):
    src = re.search(r'CGPROGRAM(.*?)ENDCG', open(f'{MADE}/{name}.shader').read(), re.S).group(1)
    v, f = glsl(src, 'vert_img' if 'vert_img' in src else 'vert', 'vert', name), glsl(src, 'frag', 'frag', name)
    for k, word in re.findall(r'layout\(location = (\d+)\) out \w+ (\w+);', v): v = re.sub(rf'\b{word}\b', f'vary{k}', v)
    for k, word in re.findall(r'layout\(location = (\d+)\) in \w+ (\w+);', f): f = re.sub(rf'\b{word}\b', f'vary{k}', f)
    return ctx.program(vertex_shader=v, fragment_shader=f)


def read(name):
    d = open(os.path.join(MADE, name + '.bytes'), 'rb').read(); at = 4; out = {}
    def take(kind, n, per):
        nonlocal at
        a = np.frombuffer(d, kind, n * per, at).reshape(n, per); at += a.nbytes; return a
    for _ in range(struct.unpack_from('<i', d, 0)[0]):
        k = d[at]; word = d[at + 1:at + 1 + k].decode(); at += 1 + k; nv, ni, rig = struct.unpack_from('<iiB', d, at); at += 9
        v, n, c = take('<f4', nv, 3), take('i1', nv, 3) / 127, take('u1', nv, 4) / 255; b, t = (take('u1', nv, 2), take('<f4', nv, 1)) if rig else (np.zeros((nv, 2)), np.zeros((nv, 1)))
        i = take('<u2' if nv < 65536 else '<u4', ni, 1); out[word] = np.concatenate([v, n, c, b, t, 0 * t], 1).astype('f4'), i.astype('u4')
    return out


ctx = moderngl.create_context(standalone=True, backend='egl')
P = {n: program('Tin' + n) for n in ('Sky', 'Street', 'Thing', 'Kid', 'Shade', 'ShadeStill', 'Page')}
geo = {**read('Things'), **read('Street')}; buffers = {}
SUN = np.array([-.50, .86, .62]) / np.linalg.norm([-.50, .86, .62])


def give(p, values):
    for k in p:
        word = k.split('.')[-1].split('[')[0]
        if word in values: p[k].write(np.asarray(values[word], 'f4').tobytes())


def draw(p, name, values):
    p = P[p]
    if (name, id(p)) not in buffers:
        v, i = geo[name]; names, kinds = [], []
        for word, n in (('v_vertex', 3), ('v_normal', 3), ('v_color', 4), ('v_uv', 2), ('v_limb', 2)):
            if word in p: kinds.append(f'{n}f'); names.append(word)
            else: kinds.append(f'{n * 4}x')
        buffers[name, id(p)] = ctx.vertex_array(p, [(ctx.buffer(v.tobytes()), ' '.join(kinds), *names)], ctx.buffer(i.tobytes()))
    give(p, values); buffers[name, id(p)].render()


def picture(lines, high=1080, open_=1., page=True, bare=False, over=1.4, held=()):
    """held: whose small camera, and the lines it wrote."""
    a = [float(x) for x in lines[0].split()]; insets = np.array(a[22:30] or [0] * 8).reshape(2, 4); small = {}
    for who, q in held: n = round(insets[who][3] * high * 1.8); small[who] = picture(q, n, bare=None, over=1.); per_small = [1 / n] + [float(x) for x in q[0].split()][13:15] + [float(q[0].split()[12])]
    eye, r, u, f = np.array(a[0:3]), a[3:6], a[6:9], a[9:12]; half, per, wide, now, wild, jolt = a[12:18]
    W, H = int(high * wide * over) // 2 * 2, int(high * over) // 2 * 2; near, far = .05, 260; v = np.eye(4); v[0, :3], v[1, :3], v[2, :3] = r, u, f; v[:3, 3] = -v[:3, :3] @ eye
    vp = np.array([[1 / half / wide, 0, 0, 0], [0, 1 / half, 0, 0], [0, 0, (far + near) / (far - near), -2 * far * near / (far - near)], [0, 0, 1, 0]]) @ v
    g = dict(_WorldSpaceCameraPos=eye, _VP0=vp[0], _VP1=vp[1], _VP2=vp[2], _VP3=vp[3], _TinSun=(*SUN, now)); still = dict(_M0=(1, 0, 0, 0), _M1=(0, 1, 0, 0), _M2=(0, 0, 1, 0), _M3=(0, 0, 0, 1))
    many = ctx.framebuffer([ctx.renderbuffer((W, H), 4, samples=4)], ctx.depth_renderbuffer((W, H), samples=4)); many.use(); many.clear(0, 0, 0, 0 if bare else 1); ctx.disable(moderngl.BLEND); ctx.disable(moderngl.CULL_FACE)
    those = [l.split() for l in lines[1:lines.index('hud')]]
    if not bare: ctx.disable(moderngl.DEPTH_TEST); draw('Sky', 'Sky', g); ctx.enable(moderngl.DEPTH_TEST); draw('Street', 'Street', dict(g, **still))
    ctx.enable(moderngl.DEPTH_TEST)
    def one(q): x = [float(k) for k in q[2:]]; return dict(g, _M0=x[0:4], _M1=x[4:8], _M2=x[8:12], _M3=(0, 0, 0, 1), **(dict(_Shown=x[12], _Rig=x[13:]) if q[0] in ('kid', 'shade') else dict(_Own=x[12:16]))), x
    many.color_mask = (False, False, False, True); many.depth_mask = False; ctx.enable(moderngl.BLEND); ctx.blend_equation = moderngl.MIN; ctx.blend_func = moderngl.ONE, moderngl.ONE; ctx.polygon_offset = -1, -1
    for q in () if bare else those:
        if q[0] == 'shade': draw('Shade', q[1], one(q)[0])
        if q[0] == 'thing' and q[-1] == '1': draw('ShadeStill', q[1], one(q)[0])
    many.color_mask = (True,) * 4; many.depth_mask = True; ctx.disable(moderngl.BLEND); ctx.blend_equation = moderngl.FUNC_ADD; ctx.polygon_offset = 0, 0
    for q in those:
        if q[0] in ('kid', 'thing'): draw(q[0].title(), q[1], one(q)[0])
    seen = ctx.texture((W, H), 4); ctx.copy_framebuffer(ctx.framebuffer([seen]), many); seen.repeat_x = seen.repeat_y = False; size = (int(high * wide) // 2 * 2, high)
    if bare is None: return seen
    if bare: return np.frombuffer(seen.read(), np.uint8).reshape(H, W, 4)[::-1], half, per, wide
    if not page: return np.frombuffer(seen.read(), np.uint8).reshape(H, W, 4)[::-1, :, :3]
    out = ctx.texture(size, 4); ctx.framebuffer([out]).use(); ctx.disable(moderngl.DEPTH_TEST); seen.use(0); p = P['Page']
    for who in small:
        small[who].use(1 + who)
        for k in p:
            if '_Held' + 'AB'[who] in k: p[k].value = 1 + who
    give(p, dict(_MainTex_TexelSize=(1 / W, 1 / H, W, H), _Lens=(0, per, wide, half), _Tape=(now, wild, jolt, open_), _Thumbs=a[18:22], **({'_Small': per_small, '_InsetA': insets[0] * (0 in small), '_InsetB': insets[1] * (1 in small)} if small else dict(_InsetA=(0,) * 4, _InsetB=(0,) * 4))))
    ctx.vertex_array(p, [(ctx.buffer(np.array([-1, -1, 0, 1, 0, 0, 3, -1, 0, 1, 2, 0, -1, 3, 0, 1, 0, 2], 'f4').tobytes()), '4f 2f', 'v_vertex', 'v_texcoord')]).render()
    return np.frombuffer(out.read(), np.uint8).reshape(size[1], size[0], 4)[::-1, :, :3]


def written(im, lines):
    """The HUD over it: see Tools/TinPress/Hud.cs."""
    im = Image.fromarray(im).convert('RGBA'); k = im.height / 1080; font = os.path.join(MADE, '..', 'Fonts', 'Bangers-Regular.ttf'); sheet = Image.open(os.path.join(MADE, 'Signs.png')); at = {q[0]: [int(x) for x in q[1:]] for q in map(str.split, open(LIST))}; fine = sheet.width / at['sheet'][2]
    for line in lines[lines.index('hud') + 1:]:
        q = line.split(' '); top = Image.new('RGBA', im.size)
        if q[0] == 'sign':
            X, Y, w, h = at[q[1]]; x, y, big, *c = map(float, q[2:9]); a = np.asarray(sheet.crop([round(v * fine) for v in (X, Y, X + w, Y + h)])).astype(float) * c; w, h = w * big * k, h * big * k
            one = Image.fromarray(np.clip(a, 0, 255).round().astype(np.uint8), 'RGBA').resize((max(1, round(w)), max(1, round(h))), Image.LANCZOS); top.paste(one, (round(x * k - w / 2), round(y * k - h / 2)))
        else:
            x, y, w, h, r, g, b, a = map(float, q[1:9]); al = int(q[10]); ImageDraw.Draw(top).text(((x, x + w / 2, x + w)[al] * k, (y + h / 2) * k), ' '.join(q[11:]), tuple(round(255 * v) for v in (r, g, b, a)), ImageFont.truetype(font, max(1, round(int(q[9]) * k * .92))), ('lm', 'mm', 'rm')[al])
        im = Image.alpha_composite(im, top)
    return np.asarray(im.convert('RGB'))


def menu(high=820):
    """The street with the two of them, and the can on a layer of its own."""
    from scipy.ndimage import map_coordinates
    build(); subprocess.run(['dotnet', DLL, LIST, SHOTS, 'menu'], check=True); lines = open(os.path.join(SHOTS, 'menu.txt')).read().splitlines(); own = lambda l: l.startswith('thing Can') or l.startswith('thing Rod')
    Image.fromarray(picture([l for l in lines if not own(l)], high)).save(os.path.join(MADE, 'Menu0.png'), optimize=True)
    # Bent as TinPage.shader does it, but sharp all over: there'd be nothing to see through
    film, half, per, wide = picture([lines[0]] + [l for l in lines[1:] if own(l) or l == 'hud'], high, bare=True, over=2.5); H, W = film.shape[:2]; k = 2; h, w = high * k, int(high * wide) // 2 * 2 * k
    y, x = np.mgrid[0:h, 0:w]; px, py = ((x + .5) / w * 2 - 1) * wide, 1 - (y + .5) / h * 2; r = np.maximum(np.hypot(px, py), 1e-4); q = np.tan(np.minimum(r * per, 1.45)) / r / half; u, v = (px * q / wide * .5 + .5) * W - .5, (.5 - py * q * .5) * H - .5
    f = film.astype(float); f[..., :3] *= f[..., 3:] / 255; o = np.stack([map_coordinates(f[..., i], [v, u], order=1, mode='constant') for i in range(4)], 2).reshape(h // k, k, w // k, k, 4).mean((1, 3)); o[..., :3] /= np.maximum(o[..., 3:] / 255, 1e-3)
    Image.fromarray(np.clip(o, 0, 255).round().astype(np.uint8), 'RGBA').save(os.path.join(MADE, 'Menu1.png'), optimize=True)


def build():
    r = subprocess.run(['dotnet', 'build', TOOL, '-v', 'q', '-nologo'], capture_output=True, text=True)
    if r.returncode: raise SystemExit('\n'.join(sorted({l for l in r.stdout.splitlines() if 'error' in l})[:30]))


def moments(names, wide=16 / 9, seed=5, skill=.8):
    build()
    for f in os.listdir(SHOTS): os.remove(os.path.join(SHOTS, f))
    print(subprocess.run(['dotnet', DLL, LIST, SHOTS, str(seed), str(skill), str(wide), *names], check=True, capture_output=True, text=True).stdout.strip())
    for n in names:
        if not os.path.exists(os.path.join(SHOTS, n + '.txt')): print('never happened:', n)
    return [open(os.path.join(SHOTS, n + '.txt')).read().splitlines() if os.path.exists(os.path.join(SHOTS, n + '.txt')) else None for n in names]


if __name__ == '__main__':
    if sys.argv[1] == 'menu': menu(); sys.exit()
    E = os.environ.get
    for name, lines in zip(sys.argv[1:], moments(sys.argv[1:], float(E('WIDE', 16 / 9)), int(E('SEED', 5)), float(E('SKILL', .8)))):
        if lines is None: continue
        held = [(p, open(os.path.join(SHOTS, f'{name}.held{p}.txt')).read().splitlines()) for p in (0, 1) if int(E('HELD', 1)) >> p & 1]
        im = picture(lines, int(E('LINES', 1080)), page=E('PAGE', '1') == '1', held=held); im = written(im, [l for l in lines if not any(l.startswith(f'sign window{p}') and p not in dict(held) for p in (0, 1))]) if E('HUD', '1') == '1' else im; Image.fromarray(im).save(os.path.join(WORK, name + '.png'))
