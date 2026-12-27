"""Draws moments of Pop 'Em with the game's own rules, drawing, shaders and models, without Unity: to look at a change, and for the menu's pictures.

    python3 press.py <hard 0|1> <whose: -1 the shared view, 0 red's, 1 blue's> <second> [<second> ...]     work/<hard>-<whose>-<second>.png
    python3 press.py menu                                                                                 Assets/Resources/Fair/Menu*.png

A second below 0 is during the countdown, which starts at -3. WIDE=.89 for half a screen; HUD=1 for what's written over it. Two bots play. Needs .NET (Tools/FairPress), glslangValidator, spirv-cross (apt install glslang-tools spirv-cross) and moderngl.
"""
import os, re, struct, subprocess, sys
import numpy as np, moderngl
from PIL import Image, ImageDraw, ImageFont
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.path.join(HERE, 'work')
TOOL = os.path.join(HERE, '..', '..', 'Tools', 'FairPress'); DLL = os.path.join(TOOL, 'bin', 'Debug', 'net8.0', 'FairPress.dll')
MADE = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Fair')
os.makedirs(WORK, exist_ok=True)

# As much of Unity's own as the shaders use.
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
    src = re.sub(r'^\s*#pragma.*$', '', src, flags=re.M).replace('#include "Fair.cginc"', open(f'{MADE}/Fair.cginc').read()).replace('#include "UnityCG.cginc"', UNITY)
    src = '#define UNITY_COLORSPACE_GAMMA 1\n#define LOD(a, b, c) (a), (c)\n' + src
    src = re.sub(r'sampler2D (\w+);', r'Texture2D \1; SamplerState s\1;', src)
    src = re.sub(r'tex2Dlod\((\w+), float4\((.*), 0, 0\)\);', r'\1.SampleLevel(s\1, \2, 0);', src)
    f = os.path.join(WORK, f'{tag}.{stage}.hlsl')
    with open(f, 'w') as out: out.write(src)
    for cmd in (['glslangValidator', '-D', '-V', '-S', stage, '-e', entry, '--source-entrypoint', entry, '--auto-map-locations', '--auto-map-bindings', '-o', f + '.spv', f],
                ['spirv-cross', f + '.spv', '--version', '430', '--no-es', '--glsl-emit-ubo-as-plain-uniforms']):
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
    """Every mesh of a .bytes: see write() in kit.py."""
    d = open(os.path.join(MADE, name + '.bytes'), 'rb').read(); at = 4; out = {}
    def take(kind, n, per):
        nonlocal at
        a = np.frombuffer(d, kind, n * per, at).reshape(n, per); at += a.nbytes; return a
    for _ in range(struct.unpack_from('<i', d, 0)[0]):
        k = d[at]; word = d[at + 1:at + 1 + k].decode(); at += 1 + k; nv, ni, rig = struct.unpack_from('<iiB', d, at); at += 9
        v, n, c = take('<f4', nv, 3), take('i1', nv, 3) / 127, take('u1', nv, 4) / 255
        b, t = (take('u1', nv, 2), take('<f4', nv, 1)) if rig else (np.zeros((nv, 2)), np.zeros((nv, 1)))
        i = take('<u2' if nv < 65536 else '<u4', ni, 1); out[word] = np.concatenate([v, n, c, b, t, 0 * t], 1).astype('f4'), i.astype('u4')
    return out


ctx = moderngl.create_context(standalone=True, backend='egl')
P = {n: program(n) for n in ('FairSky', 'FairWorld', 'FairToon', 'FairPage')}
geo = {**read('Places'), **read('Toons')}
buffers = {}


def give(p, values):
    for k in p:
        word = k.split('.')[-1].split('[')[0]
        if word in values: p[k].write(np.asarray(values[word], 'f4').tobytes())


def draw(p, name, values):
    if (name, id(p)) not in buffers:
        v, i = geo[name]; names, kinds = [], []
        for word, n in (('v_vertex', 3), ('v_normal', 3), ('v_color', 4), ('v_uv', 2), ('v_limb', 2)):
            if word in p: kinds.append(f'{n}f'); names.append(word)
            else: kinds.append(f'{n * 4}x')
        buffers[name, id(p)] = ctx.vertex_array(p, [(ctx.buffer(v.tobytes()), ' '.join(kinds), *names)], ctx.buffer(i.tobytes()))
    give(p, values); buffers[name, id(p)].render()


SUN = np.array([-1.1, 1.4, -1.9]) / np.linalg.norm([-1.1, 1.4, -1.9])


def picture(lines, size, over=2, worn=1.0, iris=None, near=.12, far=420, back=None, sun=SUN):
    """What Press wrote down. over: how many pixels there are to one of the picture's, each way."""
    a = [float(x) for x in lines[0].split()]; eye, r, u, f, fov, now = np.array(a[0:3]), a[3:6], a[6:9], a[9:12], a[12], a[13]
    w, h = size[0] * over, size[1] * over; t = 1 / np.tan(np.radians(fov) / 2); v = np.eye(4); v[0, :3], v[1, :3], v[2, :3] = r, u, f; v[:3, 3] = -v[:3, :3] @ eye
    vp = np.array([[t * h / w, 0, 0, 0], [0, t, 0, 0], [0, 0, (far + near) / (far - near), -2 * far * near / (far - near)], [0, 0, 1, 0]]) @ v
    g = dict(_WorldSpaceCameraPos=eye, _VP0=vp[0], _VP1=vp[1], _VP2=vp[2], _VP3=vp[3], _FairSun=(*sun, now), _FairAir=(16, 75, 0, t))
    seen = ctx.texture((w, h), 4); fb = ctx.framebuffer([seen], ctx.depth_renderbuffer((w, h))); fb.use(); fb.clear(*((0, 0, 0, 0) if back is None else (back, 0, 0, 1 / 255))); ctx.disable(moderngl.BLEND); ctx.enable(moderngl.DEPTH_TEST); drawn = 0
    for line in lines[2:]:
        q = line.split()
        if q[0] == 'hud': break
        if q[0] == 'sky': ctx.disable(moderngl.DEPTH_TEST); draw(P['FairSky'], 'Sky', g); ctx.enable(moderngl.DEPTH_TEST); continue
        x = [float(k) for k in q[2:]]; one = dict(g, _M0=x[0:4], _M1=x[4:8], _M2=x[8:12], _M3=(0, 0, 0, 1), _Own=x[12:16]); drawn += len(geo[q[1]][0])
        if q[0] == 'toon': one.update(_Shown=x[16], _Rig=x[17:])
        draw(P['FairToon' if q[0] == 'toon' else 'FairWorld'], q[1], one)
    out = ctx.texture(size, 4); ctx.framebuffer([out]).use(); ctx.disable(moderngl.DEPTH_TEST); seen.repeat_x = seen.repeat_y = False; seen.filter = (moderngl.NEAREST, moderngl.NEAREST); seen.use(0)
    p = P['FairPage']; n = int(now * 12); any_ = lambda k: abs(np.sin(k * 12.9898) * 43.7585 % 1) * 50
    give(p, dict(_MainTex_TexelSize=(1 / w, 1 / h, w, h), _Page=(h / 900 * 2.1, over, worn, 0), _Iris=(.5, .5, 3, size[0] / size[1]) if iris is None else (*iris, size[0] / size[1]), _Odd=(any_(n), any_(n + 7), any_(n + 13) / 50, .37)))
    ctx.vertex_array(p, [(ctx.buffer(np.array([-1, -1, 0, 1, 0, 0, 3, -1, 0, 1, 2, 0, -1, 3, 0, 1, 0, 2], 'f4').tobytes()), '4f 2f', 'v_vertex', 'v_texcoord')]).render()
    return np.frombuffer(out.read(), np.uint8).reshape(size[1], size[0], 4)[::-1, :, :3], drawn


def written(im, lines):
    """The HUD, over a picture: see Tools/FairPress/Hud.cs."""
    im = Image.fromarray(im).convert('RGBA'); k = im.height / 1080; font = os.path.join(MADE, '..', 'Fonts', 'Bangers-Regular.ttf')
    for line in lines[lines.index('hud') + 1:]:
        q = line.split(' '); x, y, w, h, big, turn, r, g, b, a, left, right = map(float, q[1:13]); w, h = w * big * k, h * big * k; s = 3
        dye = tuple(round(255 * c) for c in (r, g, b)); size = max(w, h) if q[0] != 'text' else max(w, h, int(q[13]) * len(line) * .5 * k); n = int(size * 1.1) + 8; mask = Image.new('L', (n * s, n * s)); d = ImageDraw.Draw(mask); c = n * s / 2; ink = None
        box = [c - w / 2 * s, c - h / 2 * s, c + w / 2 * s - 1, c + h / 2 * s - 1]
        if q[0] == 'fill': d.rectangle(box, 255)
        elif q[0] == 'circle': d.ellipse(box, 255)
        elif q[0] == 'shape': v = np.fromfile(os.path.join(WORK, 'shots', f'shape{q[13]}.raw'), np.uint8); e = int(len(v) ** .5); mask.paste(Image.fromarray(v.reshape(e, e)).resize((max(1, round(w * s)), max(1, round(h * s)))), (round(box[0]), round(box[1])))
        else:
            f = ImageFont.truetype(font, max(1, round(int(q[13]) * big * k * s))); text = ' '.join(q[15:]); thick = round(float(q[14]) * k * s)
            if thick: ink = Image.new('L', mask.size); ImageDraw.Draw(ink).text((c, c), text, 255, f, 'mm', stroke_width=thick)
            d.text((c, c), text, 255, f, 'mm')
        for m, dy in ((ink, (14, 8, 31)), (mask, dye)):
            if m is None: continue
            m = m.rotate(-turn, Image.BICUBIC).resize((n, n), Image.LANCZOS).point(lambda v: round(v * a)); px, py = round(x * k - n / 2), round(y * k - n / 2); one = Image.new('L', im.size); one.paste(m, (px, py))
            one.paste(0, (0, 0, max(0, round(left * k)), im.height)); im.paste(dye if isinstance(dy, int) else dy, (0, 0), one)
    return np.asarray(im.convert('RGB'))


def moments(hard, whose, when, wide=16 / 9, seed=5, skill=.8):
    """Plays that round, and gives back what was to be seen at those seconds."""
    shots = os.path.join(WORK, 'shots'); os.makedirs(shots, exist_ok=True)
    subprocess.run(['dotnet', DLL, shots, str(hard), str(seed), str(skill), str(whose), str(wide), *map(str, when)], check=True)
    return [open(os.path.join(shots, f'{w:.2f}.txt')).read().splitlines() for w in when]


def menu(size=1024):
    """Five layers. What isn't there in one of them shows by drawing it on a light canvas and on a dark one."""
    shots = os.path.join(WORK, 'shots'); os.makedirs(shots, exist_ok=True); subprocess.run(['dotnet', DLL, shots, 'menu'], check=True)
    sun = SUN * (-1, 1, -1)  # it looks the other way, and so does the light
    for k in range(5):
        lines = open(os.path.join(shots, f'menu{k}.txt')).read().splitlines()
        if k == 0: im = Image.fromarray(picture(lines, (size, size), worn=.35, sun=sun)[0])
        else:
            on = [picture(lines, (size, size), worn=0, back=b, sun=sun)[0].astype(float) for b in (1, 0)]; off = [picture(lines[:2], (size, size), worn=0, back=b, sun=sun)[0].astype(float) for b in (1, 0)]
            a = np.clip(1 - (on[0] - on[1]).mean(2) / np.maximum(1, (off[0] - off[1]).mean(2)), 0, 1)[..., None]; c = np.where(a > .02, (on[1] - off[1] * (1 - a)) / np.maximum(a, .02), 0)
            im = Image.fromarray(np.concatenate([np.clip(c, 0, 255), a * 255], 2).round().astype(np.uint8), 'RGBA')
        im.save(os.path.join(MADE, f'Menu{k}.png'), optimize=True); print('Menu', k)


def build():
    r = subprocess.run(['dotnet', 'build', TOOL, '-v', 'q', '-nologo'], capture_output=True, text=True)
    if r.returncode: raise SystemExit('\n'.join(sorted({l for l in r.stdout.splitlines() if 'error' in l})[:30]))


if __name__ == '__main__':
    build()
    if sys.argv[1] == 'menu': menu(); sys.exit()
    wide = float(os.environ.get('WIDE', 16 / 9)); size = (int(900 * wide) // 2 * 2, 900)
    hard, whose, when = int(sys.argv[1]), int(sys.argv[2]), [float(x) for x in sys.argv[3:]]
    for w, lines in zip(when, moments(hard, whose, when, wide)):
        im, n = picture(lines, size); im = written(im, lines) if 'HUD' in os.environ else im; name = os.path.join(WORK, f'{hard}-{whose}-{w:g}.png'); Image.fromarray(im).save(name); print(name, lines[0].split()[-3:], lines[1], len(lines), 'draws', n, 'points')
