"""Draws the game without Unity, with its own shaders: to see what a change looks like, and for the menu's pictures.

    python3 look.py things out.png           every thing, from above and turned over
    python3 look.py heights                  what Tools/BeltFrames needs to know -> work/
    dotnet run --project ../../Tools/BeltFrames -c Release -- 7 work/heights.txt work/game.bin
    python3 look.py work/game.bin out.png 20,60,90 [red|blue|x,y,z,x,y,z,angle] [width height]      from there, to there

Needs glslangValidator and spirv-cross (apt install glslang-tools spirv-cross), moderngl, numpy and pillow.
"""
import gzip, importlib.util, os, re, shutil, struct, subprocess, sys, tempfile
import numpy as np
import moderngl
from PIL import Image
from clay import load

HERE = os.path.dirname(os.path.abspath(__file__)); RES = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'MixedSignals')
spec = importlib.util.spec_from_file_location('push_look', os.path.join(HERE, '..', 'Pushover', 'look.py')); push = importlib.util.module_from_spec(spec); spec.loader.exec_module(push)
look_at = push.look_at
RED, BLUE = (1.0, 0.107, 0.084), (0.064, 0.342, 1.0)  # Make.PlayerColors, in linear light
SUN = np.array([-0.30, 1, -0.22]) / np.linalg.norm([-0.30, 1, -0.22])


def program(ctx, name):
    src = open(os.path.join(RES, name + '.shader')).read()
    code = re.search(r'CGINCLUDE(.*?)ENDCG', src, re.S).group(1) + re.search(r'CGPROGRAM(.*?)ENDCG', src, re.S).group(1)
    code = re.sub(r'#include "Belt\.cginc"', lambda m: open(os.path.join(RES, 'Belt.cginc')).read(), code)
    code = re.sub(r'#include "(UnityCG|AutoLight)\.cginc"|#pragma.*', '', code)
    code = re.sub(r'(v2f vert \([^)]*\)\s*\{)', r'\1 unity_ObjectToWorld = _World;', code)
    out = {}
    with tempfile.TemporaryDirectory() as d:
        for stage in ('vert', 'frag'):
            p = os.path.join(d, stage); open(p + '.hlsl', 'w').write(push.SHIM.replace('lerp(1, on / 25.0, 0.86', 'lerp(1, on / 25.0, 0.95') + code)
            r = subprocess.run(['glslangValidator', '-D', '-V', '--auto-map-bindings', '--auto-map-locations', '-S', stage, '-e', stage, '-o', p + '.spv', p + '.hlsl'], capture_output=True, text=True)
            if r.returncode: sys.exit(name + r.stdout[-3000:] + r.stderr)
            r = subprocess.run(['spirv-cross', p + '.spv', '--version', '430', '--no-es'], capture_output=True, text=True)
            if r.returncode: sys.exit(r.stderr)
            out[stage] = r.stdout
    return push.Shader(ctx, ctx.program(vertex_shader=out['vert'], fragment_shader=out['frag']), out)


def people():
    b = gzip.decompress(open(os.path.join(RES, 'People.bytes'), 'rb').read()); n, bones = struct.unpack_from('<ii', b); o = 8; out = []
    def take(kind, count, w):
        nonlocal o
        a = np.frombuffer(b, kind, count * w, o).reshape(count, w); o += a.nbytes; return a
    for _ in range(n):
        take('<f4', bones, 3); c, body, head = struct.unpack_from('<iii', b, o); o += 12
        v = [take('<f4', c, 3), take('<f4', c, 3), take('<f4', c, 2), take('u1', c, 4), take('<f4', c, 4), take('<f4', c, 1)]
        out.append((np.concatenate([x.astype('f4') for x in v], 1), take('<i4', body, 1), take('<i4', head, 1)))
    return out


SHADE = ('#version 330\nin vec3 p; uniform mat4 vp; void main(){ gl_Position=vp*vec4(p,1); }', '#version 330\nvoid main(){}')
BENT = '#version 330\nin vec3 p; in vec4 b, w; uniform mat4 vp; uniform vec4 bones[156]; void main(){ ivec4 k=ivec4(b+0.5)*3; vec3 o=vec3(0); for(int r=0;r<3;r++){ vec4 a=bones[k.x+r]*w.x+bones[k.y+r]*w.y+bones[k.z+r]*w.z+bones[k.w+r]*w.w; o[r]=dot(a,vec4(p,1)); } gl_Position=vp*vec4(o,1); }'
full = lambda m: np.vstack([m, [0, 0, 0, 1]])


class Studio(push.Studio):
    def __init__(self, w=1280, h=720, models=None, samples=4):
        self.w, self.h = w, h; c = self.ctx = moderngl.create_standalone_context(backend='egl'); self.solid, self.floor, self.person = [program(c, 'Belt' + k) for k in ('Solid', 'Floor', 'Person')]
        self.dark = c.program(*[None] * 0, vertex_shader=SHADE[0], fragment_shader=SHADE[1]); self.bent = c.program(vertex_shader=BENT, fragment_shader=SHADE[1])
        self.mesh = {k: (c.buffer(np.concatenate([at, way, col, uv, look], 1).astype('f4').tobytes()), c.buffer(tris.astype('i4').tobytes()), at) for k, (at, way, col, look, uv, tris) in load(models or os.path.join(RES, 'Models.bytes')).items()}
        self.white = c.texture((1, 1), 4, b'\xff' * 4); self.words = self.picture('Words.png'); self.lights = [self.picture(n, False) if os.path.exists(os.path.join(RES, n)) else self.white for n in ('Light.png', 'Around.png')]; self.folk = people() if os.path.exists(os.path.join(RES, 'People.bytes')) else []; self.who = {}
        self.shadow = c.depth_texture((4096, 4096)); self.shadow.compare_func = ''; self.shadow.filter = (moderngl.LINEAR, moderngl.LINEAR); self.shadow_to = c.framebuffer([], self.shadow)
        self.fbo = c.framebuffer([c.renderbuffer((w, h), 4, samples=samples, dtype='f2')], c.depth_renderbuffer((w, h), samples=samples)); self.out = c.framebuffer([c.texture((w, h), 4, dtype='f2')], c.depth_texture((w, h)))

    def picture(self, name, colour=True):
        im = Image.open(os.path.join(RES, name)).convert('RGBA').transpose(Image.FLIP_TOP_BOTTOM); a = np.asarray(im).astype('f4') / 255
        if colour: a = np.where(a <= 0.04045, a / 12.92, ((a + 0.055) / 1.055) ** 2.4)
        t = self.ctx.texture(im.size, 4, a.astype('f2').tobytes(), dtype='f2')
        if name not in ('Light.png', 'Around.png'): t.build_mipmaps(); t.anisotropy = 8; t.filter = (moderngl.LINEAR_MIPMAP_LINEAR, moderngl.LINEAR)
        else: t.repeat_x = t.repeat_y = False
        return t

    def somebody(self, k):
        if k not in self.who:
            v, body, head = self.folk[k]; vb = self.ctx.buffer(v.tobytes()); self.who[k] = [(vb, self.ctx.buffer(i.tobytes()), self.picture(f'Person{k}{n}Color.jpg'), self.picture(f'Person{k}{n}Normal.jpg', False), n == 'Head') for n, i in (('Body', body), ('Head', head))]
        return self.who[k]

    def draw(self, things, eye, to, fov, clock=(0, 1, 0, 0), spot=(0, 0, 1, 0), alone=False, back=(0.8, 0.8, 0.8), wide=4.5, folk=(), only_shade=()):
        """things: (model, 3x4 place, dict of _Kind, _Run, _Tint, _Glow). folk: (which, 156 rows in the hall, linear colour). alone: on nothing."""
        c = self.ctx; way = SUN; r = np.cross([0, 0, 1.0], -way); r /= np.linalg.norm(r); u = np.cross(-way, r); sh = np.eye(4); sh[0, :3], sh[1, :3], sh[2, :3] = r / wide, u / wide, -way / 6; sh[:3, 3] = -sh[:3, :3] @ np.array([0, 1.0, 0])
        self.shadow_to.use(); self.shadow_to.clear(depth=1.0); c.enable(moderngl.DEPTH_TEST); c.disable(moderngl.CULL_FACE)
        for name, at, how in things:
            if how.get('_Kind', 0) != 0: continue
            vb, ib, _ = self.mesh[name]; self.dark['vp'].write((sh @ full(at)).T.astype('f4').tobytes()); c.vertex_array(self.dark, [(vb, '3f 52x/v', 'p')], ib).render()
        for k, rows, tint in (*folk, *only_shade):
            self.bent['vp'].write(sh.T.astype('f4').tobytes()); self.bent['bones'].write(rows.astype('f4').tobytes())
            for vb, ib, *_ in self.somebody(k): c.vertex_array(self.bent, [(vb, '3f 20x 4f 4f 4x/v', 'p', 'b', 'w')], ib).render()
        given = dict(UNITY_MATRIX_VP=look_at(eye, to, fov, self.w / self.h), _WorldSpaceCameraPos=eye, _ShadowVP=sh, _BeltClock=clock, _BeltSpot=spot)
        for s in (self.solid, self.floor, self.person): s.tex('_BeltLight', 4); s.tex('_BeltAround', 5); s.tex('_Main', 2); s.tex('_Bumps', 6); s.tex('_ShadowMap', 3)
        self.shadow.use(3); self.lights[0].use(4); self.lights[1].use(5); self.fbo.use(); self.fbo.clear(*back, 0 if alone else 1); c.enable(moderngl.DEPTH_TEST | moderngl.CULL_FACE)

        def all_(mirror):
            m = np.diag([1, -1, 1, 1.0]) if mirror else np.eye(4); c.front_face = 'ccw' if mirror else 'cw'; more = dict(_Mirror=[float(mirror)], _Shadowed=[0.0 if mirror else 1.0])
            for name, at, how in things:
                kind = how.get('_Kind', 0)
                if kind == 4 or mirror and kind == 2 and False: continue
                self.solid.set(_World=m @ full(at), _Tint=how.get('_Tint', (1, 1, 1, 0)), _Kind=[kind], _Run=[how.get('_Run', 0)], _Glow=[how.get('_Glow', 0)], **given, **more); self.solid.use(); (self.words if kind == 2 else self.white).use(2); self.array(self.solid, *self.mesh[name][:2], 'mesh').render()
            c.disable(moderngl.CULL_FACE) if mirror else c.enable(moderngl.CULL_FACE)
            for k, rows, tint in folk:
                for vb, ib, colour, bumps, head in self.somebody(k):
                    self.person.set(_World=m, _Bones=rows, _Tint=(*tint, 1), _Skin=[float(head)], **given, **more); self.person.use(); colour.use(2); bumps.use(6); c.vertex_array(self.person.prog, self.fits(vb), ib).render()
            c.enable(moderngl.CULL_FACE)
        if any(h.get('_Kind', 0) == 4 for _, _, h in things):
            all_(True); c.front_face = 'cw'; c.enable(moderngl.BLEND); c.blend_func = moderngl.ONE, moderngl.SRC_ALPHA, moderngl.ZERO, moderngl.ONE
            for name, at, how in things:
                if how.get('_Kind', 0) == 4: self.floor.set(_World=full(at), _Shadowed=[1.0], **given); self.floor.use(); self.array(self.floor, *self.mesh[name][:2], 'mesh').render()
            c.disable(moderngl.BLEND)
        all_(False)
        c.copy_framebuffer(c.framebuffer([self.out.color_attachments[0]]), self.fbo); c.copy_framebuffer(self.out, self.fbo)
        a = np.frombuffer(self.out.color_attachments[0].read(), 'f2').reshape(self.h, self.w, 4)[::-1].astype('f4'); cover = np.clip(a[..., 3:], 0, 1); a = a[..., :3]
        if alone: a = a / np.maximum(cover, 1 / 255)
        g = np.clip(a, 0, None); g = np.where(g <= 0.0031308, g * 12.92, 1.055 * np.power(np.maximum(g, 1e-6), 1 / 2.4) - 0.055)
        if alone: g = np.concatenate([g, cover], -1)
        return Image.fromarray((np.clip(g, 0, 1) * 255 + 0.5).astype('u1'))

    def fits(self, vb):
        """The corners of a person, for whichever names the shader's inputs got."""
        names = sorted((self.person.prog[k].location, k) for k in self.person.prog if isinstance(self.person.prog[k], moderngl.Attribute)); return [(vb, '3f 3f 2f 4f 4f 1f/v', *[k for _, k in names])]


def sheet(path, only=None):
    import things as T
    names = only or T.NAMES; cols = 8; rows = (len(names) + cols - 1) // cols; st = Studio(1600, 215 * rows, os.path.join(HERE, 'work', 'things.bytes')); out = []
    for back in (False, True):
        put = []
        for k, n in enumerate(names):
            at = st.mesh[n][2]; hi = at[:, 1].max(); m = np.eye(4)[:3].copy()
            if back: m[0, 0] = m[1, 1] = -1; m[1, 3] = hi
            m[0, 3] += (k % cols - (cols - 1) / 2) * 0.85; m[2, 3] += ((rows - 1) / 2 - k // cols) * 0.92; put.append((n, m, {}))
        out.append(st.draw(put, (0, 9.0, -8.0), (0, 0, 0.0), 26 if rows > 4 else 20))
    o = Image.new('RGB', (out[0].width, out[0].height * 2))
    for k, i in enumerate(out): o.paste(i, (0, k * i.height))
    o.save(path)


def frames(path):
    """(time, slot, pieces, people, where the hands are) of every picture that Tools/BeltFrames wrote down."""
    b = open(path, 'rb').read(); o = 0
    while o < len(b):
        t, box, n = struct.unpack_from('<fii', b, o); o += 12; out, folk, hands = [], [], []
        for _ in range(n):
            k = b[o]; name = b[o + 1:o + 1 + k].decode(); o += 1 + k; v = struct.unpack_from('<12f', b, o); o += 48
            m = np.zeros((3, 4)); m[:, :3] = push.turned(v[3:7]) * v[7]; m[:, 3] = v[:3]; of = int(v[9]); out.append((name, m, dict(_Kind=v[8], _Run=v[10], _Glow=v[11], _Tint=(1, 1, 1, 0) if of < 0 else (*(BLUE if of else RED), 1))))
        for p in range(2):
            who, x = struct.unpack_from('<if', b, o); rows = np.frombuffer(b, '<f4', 624, o + 8).reshape(52, 3, 4).copy(); o += 8 + 2496; rows[:, 2, 3] -= 0.74
            if p: rows[:, 0] *= -1; rows[:, 2] *= -1
            folk.append((who, rows.reshape(156, 4), BLUE if p else RED)); hands.append(x)
        yield t, box, out, folk, hands


def eye(p, shape, hand=0.0):
    """The same as BeltEye.cs."""
    x = np.clip(hand, -1.5, 1.5) * 0.32; a, b = np.array([x + 0.72, 2.06, -1.72 - 0.74]), np.array([x - 0.22, 0.98, 0.18 - 0.74]); s = np.array([-1, 1, -1]) if p else 1
    return a * s, b * s, float(np.degrees(2 * np.arctan(np.tan(np.radians(30.0)) / min(shape, 1.30) * (1.25 + 0.3 * max(0, 1.30 - shape)))))


def heights():
    with open(os.path.join(HERE, 'work', 'heights.txt'), 'w') as f:
        for k, v in load(os.path.join(RES, 'Models.bytes')).items(): f.write(f'{k} {v[0][:, 1].max():.4f}\n')
    shutil.copy(os.path.join(RES, 'People.bytes'), os.path.join(HERE, 'work', 'People.bytes'))


if __name__ == '__main__':
    if sys.argv[1] == 'things': sheet(sys.argv[2], sys.argv[3].split(',') if len(sys.argv) > 3 else None)
    elif sys.argv[1] == 'heights': heights()
    else:
        fs = list(frames(sys.argv[1])); who = sys.argv[4] if len(sys.argv) > 4 else 'red'; w, h = (int(sys.argv[5]), int(sys.argv[6])) if len(sys.argv) > 6 else (1280, 720); st = Studio(w, h); ims = []
        for n in sys.argv[3].split(','):
            t, box, things, folk, hands = min(fs, key=lambda f: abs(f[0] - float(n)))
            if ',' in who: v = [float(x) for x in who.split(',')]; cam = v[:3], v[3:6], v[6]
            else: cam = eye(who == 'blue', w / h, hands[who == 'blue'])
            lit = 0 <= box < 6  # as in BeltView.cs: darker for the slots, and a lamp over the one that is open
            ims.append(st.draw(things, *cam, clock=(t, 0.42 if lit else 1, 0, 0), spot=((box - 2.5) * 0.54, 0.3, 0.75, 0.9) if lit else (0, 0, 1, 0), folk=folk))
        cols = 1 if len(ims) == 1 else 2; o = Image.new('RGB', (w * cols, h * ((len(ims) + cols - 1) // cols)))
        for i, m in enumerate(ims): o.paste(m, (i % cols * w, i // cols * h))
        o.save(sys.argv[2])
