"""Draws a moment of Redline with the game's own shaders and models, without Unity: for the menu's picture, and to look at a change.

    python3 press.py [seconds after green] [place] [how far along]     work/press.png, seen from behind the red car. place: Desert, City, Beach, Lake or Blossom

Same axes as the game: x right, y up, z ahead. Needs glslangValidator and spirv-cross (apt install glslang-tools spirv-cross).
"""
import os, re, subprocess, sys
import numpy as np, moderngl
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('STRIP_WORK', os.path.join(HERE, 'work'))
MADE = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Redline')
os.makedirs(WORK, exist_ok=True)

# ---------------------------------------------------------------- shaders

# As much of Unity's own as they use.
UNITY = '''
#define fixed4 half4
float4 _VP0,_VP1,_VP2,_VP3,_M0,_M1,_M2,_M3; float3 _WorldSpaceCameraPos; float4 _Time;
#define UNITY_MATRIX_VP float4x4(_VP0,_VP1,_VP2,_VP3)
#define unity_ObjectToWorld float4x4(_M0,_M1,_M2,_M3)
float3 UnityObjectToWorldNormal(float3 n){ return normalize(mul((float3x3)unity_ObjectToWorld, n)); }
half3 GammaToLinearSpace(half3 s){ return s*(s*(s*0.305306011h+0.682171111h)+0.012522878h); }
half3 LinearToGammaSpace(half3 l){ l=max(l,half3(0,0,0)); return max(1.055h*pow(l,0.416666667h)-0.055h,0.h); }
#define UNITY_INSTANCING_BUFFER_START(x)
#define UNITY_INSTANCING_BUFFER_END(x)
#define UNITY_DEFINE_INSTANCED_PROP(t,n) t n;
#define UNITY_ACCESS_INSTANCED_PROP(b,n) n
#define UNITY_VERTEX_INPUT_INSTANCE_ID
#define UNITY_SETUP_INSTANCE_ID(v)
#define UNITY_INITIALIZE_OUTPUT(t,o) o=(t)0;
struct v2f_img { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
struct appdata_img { float4 vertex : POSITION; float2 texcoord : TEXCOORD0; };
v2f_img vert_img(appdata_img v){ v2f_img o; o.pos=float4(v.vertex.xy,0,1); o.uv=v.texcoord; return o; }
'''


def parts(name):
    s = open(f'{MADE}/{name}.shader').read()
    shared = re.search(r'CGINCLUDE(.*?)ENDCG', s, re.S)
    return [(shared.group(1) if shared else '') + b for b in re.findall(r'CGPROGRAM(.*?)ENDCG', s, re.S)]


def glsl(src, entry, stage, tag):
    src = re.sub(r'^\s*#pragma.*$', '', src, flags=re.M).replace('#include "Strip.cginc"', open(f'{MADE}/Strip.cginc').read())
    src = re.sub(r'\b(flat|smooth)\b', r'\1_', src)  # words of GLSL
    src = '#define UNITY_COLORSPACE_GAMMA 1\n#define LOD(a, b, c) (a), (c)\n' + src.replace('#include "UnityCG.cginc"', UNITY)
    src = re.sub(r'sampler2D (\w+);', r'Texture2D \1; SamplerState s\1;', src)
    src = re.sub(r'tex2Dlod\((\w+), float4\(', r'\1.SampleLevel(s\1, LOD(', src)
    src = re.sub(r'(SampleLevel\(s\w+, )LOD\((.*?), 0, (0|blur)\)\)', r'\1\2, \3)', src)
    f = os.path.join(WORK, f'{tag}.{stage}.hlsl')
    with open(f, 'w') as out: out.write(src)
    for cmd in (['glslangValidator', '-D', '-V', '-S', stage, '-e', entry, '--source-entrypoint', entry, '--auto-map-locations', '--auto-map-bindings', '-o', f + '.spv', f],
                ['spirv-cross', f + '.spv', '--version', '430', '--no-es', '--glsl-emit-ubo-as-plain-uniforms']):
        r = subprocess.run(cmd, capture_output=True, text=True)
        if r.returncode: raise SystemExit(f'{tag} {stage}\n{r.stdout[-3000:]}{r.stderr[-3000:]}')
    return r.stdout


def program(name, n):
    src = parts(name)[n]
    v, f = glsl(src, 'vert' if 'v2f_img i' not in src else 'vert_img', 'vert', name + str(n)), glsl(src, 'frag', 'frag', name + str(n))
    for k, word in re.findall(r'layout\(location = (\d+)\) out \w+ (\w+);', v): v = re.sub(rf'\b{word}\b', f'vary{k}', v)
    for k, word in re.findall(r'layout\(location = (\d+)\) (?:flat )?in \w+ (\w+);', f): f = re.sub(rf'\b{word}\b', f'vary{k}', f)
    return ctx.program(vertex_shader=v, fragment_shader=f)


# ---------------------------------------------------------------- models

def models(*names):
    """Every part of these .fbx as place, normal, colour and uv of each corner of its triangles. Kept in work/ until the .fbx changes."""
    all_ = {}
    for name in names:
        fbx, kept = f'{MADE}/{name}.fbx', os.path.join(WORK, name + '.npz')
        if not os.path.exists(kept) or os.path.getmtime(kept) < os.path.getmtime(fbx):
            import bpy
            bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=fbx, use_custom_normals=True)
            made = {}
            for o in bpy.data.objects:
                if o.type != 'MESH': continue
                me = o.data; me.calc_loop_triangles(); n = len(me.loops); w = np.array(o.matrix_world)
                def get(items, what, per, count, kind=np.float32): a = np.empty(count * per, kind); items.foreach_get(what, a); return a.reshape(-1, per) if per > 1 else a
                spot = get(me.vertices, 'co', 3, len(me.vertices)) @ w[:3, :3].T + w[:3, 3]
                out = get(me.corner_normals, 'vector', 3, n) @ np.linalg.inv(w[:3, :3]); out /= np.linalg.norm(out, axis=1, keepdims=True) + 1e-9
                c = get(me.color_attributes[0].data, 'color_srgb', 4, n) if me.color_attributes else np.ones((n, 4), np.float32)
                uv = get(me.uv_layers[0].data, 'uv', 2, n) if me.uv_layers else np.zeros((n, 2), np.float32)
                unity = lambda v: np.stack([-v[:, 0], v[:, 2], -v[:, 1]], 1)
                made[o.name] = np.concatenate([unity(spot[get(me.loops, 'vertex_index', 1, n, np.int32)]), unity(out), c, uv], 1).astype(np.float32)[get(me.loop_triangles, 'loops', 3, len(me.loop_triangles), np.int32).ravel()]
            np.savez(kept, **made)
        all_[name] = dict(np.load(kept))
    return all_


ctx = moderngl.create_context(standalone=True, backend='egl')
P = {n: [program(n, k) for k in range(len(parts(n)))] for n in ('StripSky', 'StripWorld', 'StripGlow', 'StripFolk', 'StripCar', 'StripGround', 'StripFx', 'StripPage')}
geo = models('Racer', 'Tree', 'Folk')


class Place:
    """One of the places (Tour.cs), as StripLook.cs loads it. The first has the oldest names."""
    made = {}

    def __init__(self, name):
        first = name == 'Desert'; self.name = name; model = 'Strip' if first else name
        self.geo = models(model)[model]; self.look = {}
        im = Image.open(f"{MADE}/{'' if first else name}Light.png").convert('RGB')
        self.light = t = ctx.texture(im.size, 3, np.asarray(im)[::-1].tobytes()); t.build_mipmaps(); t.filter = (moderngl.LINEAR_MIPMAP_LINEAR, moderngl.LINEAR); t.repeat_x = t.repeat_y = False
        spots = [tuple(map(float, l.split()[1:5])) for l in open(f"{MADE}/{'' if first else name}Places.txt") if l.startswith('folk')]
        self.crowd = crowd([(x, y, z, r) for x, z, y, r in spots]); at = None
        for l in open(MADE + '/Looks.txt'):
            w = l.split()
            if not w or w[0][0] == '#': continue
            if w[0] == 'place': at = w[1]
            elif at == name: self.look['_Strip' + w[0]] = tuple(map(float, w[1:5]))

    @classmethod
    def of(cls, name):
        if name not in cls.made: cls.made[name] = cls(name)
        return cls.made[name]
TEAM = [(0.95, 0.13, 0.12), (0.08, 0.42, 0.97)]  # Paint in StripLook.cs
SEAM, AGAIN = 360, 240                          # and how it makes the strip longer
buffers = {}


def give(p, values):
    for k in p:
        word = k.split('.')[-1]
        if word in values: p[k].write(np.asarray(values[word], 'f4').tobytes())


def draw(p, key, corners, values, m=np.eye(4)):
    if (key, id(p)) not in buffers:
        names, kinds = [], []
        for name, kind, n in (('v_vertex', '3f', 3), ('v_normal', '3f', 3), ('v_color', '4f', 4), ('v_uv', '2f', 2)):
            if name in p: kinds.append(kind); names.append(name)
            else: kinds.append(f'{n * 4}x')
        buffers[key, id(p)] = ctx.vertex_array(p, [(ctx.buffer(np.asarray(corners, 'f4').tobytes()), ' '.join(kinds), *names)])
    give(p, dict(values, _M0=m[0], _M1=m[1], _M2=m[2], _M3=m[3])); buffers[key, id(p)].render()


def stand(x=0, y=0, z=0, turn=0, nod=0):
    c, n = np.cos(np.radians(turn)), np.sin(np.radians(turn)); a = np.array([[c, 0, n, 0], [0, 1, 0, 0], [-n, 0, c, 0], [0, 0, 0, 1.0]])
    c, n = np.cos(np.radians(nod)), np.sin(np.radians(nod)); m = a @ np.array([[1, 0, 0, 0], [0, c, -n, 0], [0, n, c, 0], [0, 0, 0, 1.0]])
    m[:3, 3] = (x, y, z); return m


def camera(eye, to, fov, shape, near=0.15, far=4000):
    f = np.subtract(to, eye).astype(float); f /= np.linalg.norm(f); r = np.cross((0, 1, 0), f); r /= np.linalg.norm(r); u = np.cross(f, r)
    v = np.eye(4); v[0, :3], v[1, :3], v[2, :3] = r, u, f; v[:3, 3] = -v[:3, :3] @ np.asarray(eye, float); t = 1 / np.tan(np.radians(fov) / 2)
    return np.array([[t / shape, 0, 0, 0], [0, t, 0, 0], [0, 0, (far + near) / (far - near), -2 * far * near / (far - near)], [0, 0, 1, 0]]) @ v


dome = np.array([(np.sin(a) * np.cos(h), np.sin(h), np.cos(a) * np.cos(h)) for j in range(18) for i in range(32) for a, h in
                 ((p * 2 * np.pi / 32, (q / 18 - 0.5) * np.pi) for p, q in ((i, j), (i, j + 1), (i + 1, j), (i + 1, j), (i, j + 1), (i + 1, j + 1)))], 'f4')


def crowd(spots):
    spots = [s for s in spots if s[2] <= SEAM] + [(x, y, z + AGAIN, r) for x, y, z, r in spots if z > SEAM - AGAIN]
    any_ = np.random.RandomState(4); shirts = ['c2452f', 'e2b04e', '4a7c8e', 'dcd6c8', '8c3f6c', '48633c', 'd46a48', '39497c', 'ece8de', '24262c', '6fa8a0', 'b85a78']
    return [(s, any_.randint(10), [int(shirts[any_.randint(12)][i:i + 2], 16) / 255 for i in (0, 2, 4)] + [1], any_.uniform(0.55, 1.1)) for s in spots]


# ---------------------------------------------------------------- a picture

def picture(size, eye, to, fov, cars, beat=0.0, tree=0, page=(0, 0, 0), burst=(1, 0.85, 0.2, 0.52), brake=0.28, spin=0.0, strip=True, back=(0, 0, 0, 0), dots=None, look=None, place='Desert', time=0.0):
    """cars: (whose, x, z of its middle, which way it looks, nose up). tree: how many lamps are on, 4 is green. strip: False for nothing but `back` behind them.
    dots: how large they are. look: where the page's lines run to."""
    w, h = size; here = Place.of(place)
    seen, deep = ctx.texture(size, 4), ctx.depth_renderbuffer(size); f = ctx.framebuffer([seen], deep); f.use(); f.clear(*back); ctx.enable(moderngl.DEPTH_TEST); ctx.disable(moderngl.BLEND)
    on = [(-99, -999, 1, 0)] * 2
    for who, x, z, turn, up in cars: on[who] = (x, z + 2.3, 1, brake)
    vp = camera(eye, to, fov, w / h)
    g = dict(here.look, _WorldSpaceCameraPos=eye, _StripBeat=(beat, np.exp(-(beat % 1) * 4), dots or h / 150, time), _StripCars=on, _StripGlow=[(*TEAM[0], 0), (*TEAM[1], 0)],
             _StripTree=(0, 0, 0, 0) if tree == 0 else (0.35, 0.22, 0.04, 0) if tree < 4 else (0.05, 0.35, 0.12, 0), _Time=(0, 0, 0, 0), _VP0=vp[0], _VP1=vp[1], _VP2=vp[2], _VP3=vp[3])
    here.light.use(0)
    if strip:
        p = P['StripSky'][0]; give(p, g); ctx.disable(moderngl.DEPTH_TEST); ctx.vertex_array(p, [(ctx.buffer(dome.tobytes()), '3f', 'vertex')]).render(); ctx.enable(moderngl.DEPTH_TEST)
        for k, a in here.geo.items():
            shader = P[{'Lit': 'StripWorld', 'Lamp': 'StripGlow', 'Dirt': 'StripGround'}[k.split('_')[1]]][0]; n = int(k[1:3]) if k[0] == 'S' else -1
            for off in ((0,) if n <= 2 else (0, AGAIN) if n <= 6 else (AGAIN,)): draw(shader, place + k, a, dict(g, _On=1.0), stand(z=off))
        for k, a in geo['Tree'].items():
            if k[0] == 'P': draw(P['StripCar'][0], k, a, dict(g, _Team=(1, 1, 1, 1), _State=(0, 0, 0, 0), _Origin=(0, 0, 8, 0)), stand(z=8))
            else: draw(P['StripGlow'][0], k, a, dict(g, _On=float(int(k[2]) < 2 or int(k[2]) == tree + 1)), stand(z=8))
        for (x, y, z, r), k, shirt, high in here.crowd:
            if -12 < z - eye[2] < 130: draw(P['StripFolk'][0], f'P{k}_Suit', geo['Folk'][f'P{k}_Suit'], dict(g, _Team=shirt, _Origin=(x, y, z, high * 0.8)), stand(x, y, z, r))
    for who, x, z, turn, up in cars:
        q = dict(g, _Team=(*TEAM[who], 1), _State=(brake, 1, 1, spin), _Origin=(x, 0, z, 0)); p = P['StripCar'][0]; m = stand(x, 0, z, turn, -up)
        for k in ('Body_Suit', f'Number{who}_Suit'): draw(p, k, geo['Racer'][k], q, m)
        for k, (a, b, c) in (('Front_Suit', (0.86, 1.38, 0.345)), ('Rear_Suit', (0.90, -1.38, 0.38))):
            for s in (0, 1): draw(p, k, geo['Racer'][k], q, stand(x, 0, z, turn) @ stand((-a, a)[s], c, b, s * 180))
    if strip: fall(here, eye, g, time)
    out = ctx.texture(size, 4); ctx.framebuffer([out]).use(); ctx.disable(moderngl.DEPTH_TEST); seen.repeat_x = seen.repeat_y = False; seen.use(0)
    p = P['StripPage'][0]; give(p, dict(_MainTex_TexelSize=(1 / w, 1 / h, w, h), _Page=(*page, max(1, h / 760)), _Burst=burst, _Odd=(1.3, 7.7, 5.1, 0.5)))
    ctx.vertex_array(p, [(ctx.buffer(np.array([-1, -1, 0, 1, 0, 0, 3, -1, 0, 1, 2, 0, -1, 3, 0, 1, 0, 2], 'f4').tobytes()), '4f 2f', 'v_vertex', 'v_texcoord')]).render()
    return np.frombuffer(out.read(), np.uint8).reshape(h, w, 4)[::-1, :, :3].astype(np.float32) / 255


def fall(here, eye, g, time):
    """Snow and petals: Weather in StripFx.cs."""
    much, how = here.look['_StripFall'], here.look['_StripHow']
    if much[3] <= 0: return
    any_ = np.random.RandomState(8); n = int(260 * much[3]); box = np.array((26, 11, 30.0)); drop = how[1] * any_.uniform(0.7, 1.3, n)
    at = any_.uniform(0, 1, (n, 3)) * box; at[:, 1] -= drop * time; at[:, 0] += how[2] * time; corner = np.array(eye) + (-13, -2.0, 1.0)
    at = corner + (at - corner) % box; quads = []
    for p, s, k in zip(at, any_.uniform(0.6, 1.3, n) * how[0], any_.uniform(0, 0.97, n)):
        for u, v in ((-1, -1), (-1, 1), (1, 1), (-1, -1), (1, 1), (1, -1)): quads.append((*p, *much[:3], 1, u, v, s, how[3] + k))
    p = P['StripFx'][1]; ctx.enable(moderngl.BLEND); f = ctx.fbo; f.color_mask = (True, True, True, False); f.depth_mask = False; f.use(); give(p, dict(g, _M0=(1, 0, 0, 0), _M1=(0, 1, 0, 0), _M2=(0, 0, 1, 0), _M3=(0, 0, 0, 1)))
    here.light.use(0); ctx.vertex_array(p, [(ctx.buffer(np.array(quads, 'f4').tobytes()), '3f 4f 2f 2f', 'v_vertex', 'v_color', 'v_uv', 'v_uv1')]).render()
    f.color_mask = (True, True, True, True); f.depth_mask = True; f.use(); ctx.disable(moderngl.BLEND)


def save(name, a): Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)).save(name, optimize=True)


if __name__ == '__main__':
    t = float(sys.argv[1]) if len(sys.argv) > 1 else 0.0; v = 5.5 * t; z = float(sys.argv[3]) if len(sys.argv) > 3 else 2.75 * t * t - 2.3; fast = min(1, v / 72)
    save(os.path.join(WORK, 'press.png'), picture((1600, 900), (-1.65, 1.95 - 0.5 * fast, z - 6.4 + 0.9 * fast), (-1.45, 1.02 - 0.7, z + 12), 50 + 20 * fast,
         [(0, -2.7, z, 0, 1.2 * min(v, 1)), (1, 2.7, z - 0.1 * t, 0, 1.2 * min(v, 1))], beat=t * 2.03, tree=4 if t < 1.5 else 0, page=(max(0, fast - 0.3), 0, 0), spin=min(1, v / 18), place=sys.argv[2] if len(sys.argv) > 2 else 'Desert', time=t))
