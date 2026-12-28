"""Draws the game without Unity, with its own shader: to see what a change looks like, and for the menu's pictures.

    python3 look.py things out.png           every thing, from above and turned over
    dotnet run --project ../../Tools/BeltFrames -c Release -- 7 work/game.bin
    python3 look.py work/game.bin out.png 20,60,90 [red|blue|wide] [width height]

Needs glslangValidator and spirv-cross (apt install glslang-tools spirv-cross), moderngl, numpy and pillow.
"""
import importlib.util, os, re, struct, subprocess, sys, tempfile
import numpy as np
import moderngl
from PIL import Image, ImageDraw
from clay import load

HERE = os.path.dirname(os.path.abspath(__file__))
RES = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Belt')
spec = importlib.util.spec_from_file_location('push_look', os.path.join(HERE, '..', 'Push', 'look.py')); push = importlib.util.module_from_spec(spec); spec.loader.exec_module(push)
look_at = push.look_at
RED, BLUE = (1.0, 0.107, 0.084), (0.064, 0.342, 1.0)  # Make.PlayerColors, in linear light


def program(ctx):
    src = open(os.path.join(RES, 'BeltSolid.shader')).read()
    code = re.search(r'CGINCLUDE(.*?)ENDCG', src, re.S).group(1) + re.search(r'CGPROGRAM(.*?)ENDCG', src, re.S).group(1)
    code = re.sub(r'#include "Belt\.cginc"', lambda m: open(os.path.join(RES, 'Belt.cginc')).read(), code)
    code = re.sub(r'#include "(UnityCG|AutoLight)\.cginc"|#pragma.*', '', code)
    code = re.sub(r'(v2f vert \([^)]*\)\s*\{)', r'\1 unity_ObjectToWorld = _World;', code)
    out = {}
    with tempfile.TemporaryDirectory() as d:
        for stage in ('vert', 'frag'):
            p = os.path.join(d, stage); open(p + '.hlsl', 'w').write(push.SHIM + code)
            r = subprocess.run(['glslangValidator', '-D', '-V', '--auto-map-bindings', '--auto-map-locations', '-S', stage, '-e', stage, '-o', p + '.spv', p + '.hlsl'], capture_output=True, text=True)
            if r.returncode: sys.exit(r.stdout[-3000:] + r.stderr)
            r = subprocess.run(['spirv-cross', p + '.spv', '--version', '430', '--no-es'], capture_output=True, text=True)
            if r.returncode: sys.exit(r.stderr)
            out[stage] = r.stdout
    return push.Shader(ctx, ctx.program(vertex_shader=out['vert'], fragment_shader=out['frag']), out)


class Studio(push.Studio):
    def __init__(self, w=1280, h=720, models=None, samples=4):
        self.w, self.h = w, h; c = self.ctx = moderngl.create_standalone_context(backend='egl'); self.solid = program(c)
        self.dark = c.program(vertex_shader='#version 330\nin vec3 p; uniform mat4 vp; void main(){ gl_Position=vp*vec4(p,1); }', fragment_shader='#version 330\nvoid main(){}')
        self.mesh = {k: (c.buffer(np.concatenate([at, way, col, uv, look], 1).astype('f4').tobytes()), c.buffer(tris.astype('i4').tobytes()), at) for k, (at, way, col, look, uv, tris) in load(models or os.path.join(RES, 'Models.bytes')).items()}
        self.white = c.texture((1, 1), 4, b'\xff' * 4); self.words = self.white
        if os.path.exists(os.path.join(RES, 'Words.png')):
            im = Image.open(os.path.join(RES, 'Words.png')).convert('RGBA').transpose(Image.FLIP_TOP_BOTTOM); a = np.asarray(im).astype('f4') / 255; a = np.where(a <= 0.04045, a / 12.92, ((a + 0.055) / 1.055) ** 2.4)
            t = c.texture(im.size, 4, a.astype('f2').tobytes(), dtype='f2'); t.build_mipmaps(); t.anisotropy = 8; t.filter = (moderngl.LINEAR_MIPMAP_LINEAR, moderngl.LINEAR); self.words = t
        self.shadow = c.depth_texture((4096, 4096)); self.shadow.compare_func = ''; self.shadow.filter = (moderngl.LINEAR, moderngl.LINEAR); self.shadow_to = c.framebuffer([], self.shadow)
        self.fbo = c.framebuffer([c.renderbuffer((w, h), 4, samples=samples, dtype='f2')], c.depth_renderbuffer((w, h), samples=samples)); self.out = c.framebuffer([c.texture((w, h), 4, dtype='f2')], c.depth_texture((w, h)))

    def draw(self, things, eye, to, fov, clock=(0, 1, 0, 0), spot=(0, 0, 1, 0), alone=False, back=(0.30, 0.24, 0.18), wide=8):
        """things: (model, 3x4 place, dict of _Kind, _Run, _Tint, _Glow). alone: on nothing."""
        c = self.ctx; way = np.array([-0.45, 1.0, -0.35]); way /= np.linalg.norm(way); r = np.cross([0, 0, 1.0], -way); r /= np.linalg.norm(r); u = np.cross(-way, r)
        sh = np.eye(4); sh[0, :3], sh[1, :3], sh[2, :3] = r / wide, u / wide, -way / 12
        full = lambda m: np.vstack([m, [0, 0, 0, 1]])
        self.shadow_to.use(); self.shadow_to.clear(depth=1.0); c.enable(moderngl.DEPTH_TEST); c.disable(moderngl.CULL_FACE)
        for name, at, how in things:
            vb, ib, _ = self.mesh[name]; self.dark['vp'].write((sh @ full(at)).T.astype('f4').tobytes()); c.vertex_array(self.dark, [(vb, '3f 52x/v', 'p')], ib).render()
        given = dict(UNITY_MATRIX_VP=look_at(eye, to, fov, self.w / self.h), _WorldSpaceCameraPos=eye, _ShadowVP=sh, _Shadowed=1.0, _BeltClock=clock, _BeltSpot=spot)
        self.solid.tex('_Main', 2); self.solid.tex('_ShadowMap', 3); self.shadow.use(3); self.fbo.use(); self.fbo.clear(*back, 0 if alone else 1); c.enable(moderngl.DEPTH_TEST | moderngl.CULL_FACE); c.front_face = 'cw'
        for name, at, how in things:
            self.solid.set(_World=full(at), _Tint=how.get('_Tint', (1, 1, 1, 0)), _Kind=[how.get('_Kind', 0)], _Run=[how.get('_Run', 0)], _Glow=[how.get('_Glow', 0)], **given); self.solid.use(); (self.words if how.get('_Kind', 0) == 2 else self.white).use(2)
            self.array(self.solid, *self.mesh[name][:2], 'mesh').render()
        c.copy_framebuffer(c.framebuffer([self.out.color_attachments[0]]), self.fbo); c.copy_framebuffer(self.out, self.fbo)
        a = np.frombuffer(self.out.color_attachments[0].read(), 'f2').reshape(self.h, self.w, 4)[::-1].astype('f4'); cover = np.clip(a[..., 3:], 0, 1); a = a[..., :3]
        if alone: a = a / np.maximum(cover, 1 / 255)
        else: a = self.after(a, np.frombuffer(self.out.depth_attachment.read(), 'f4').reshape(self.h, self.w)[::-1], fov)
        g = np.clip(a, 0, None); g = np.where(g <= 0.0031308, g * 12.92, 1.055 * np.power(np.maximum(g, 1e-6), 1 / 2.4) - 0.055)
        if alone: g = np.concatenate([g, cover], -1)
        return Image.fromarray((np.clip(g, 0, 1) * 255 + 0.5).astype('u1'))


def sheet(path, only=None):
    import things as T
    names = only or [n for n in T.NAMES if n not in ('open', 'grip')]; cols = 8; rows = (len(names) + cols - 1) // cols
    st = Studio(1600, 215 * rows * 1, os.path.join(HERE, 'work', 'things.bytes')); hand = [n for n in ('open', 'grip')] if only is None else []
    out = []
    for back in (False, True):
        for half in range(1):
            put = []
            for k, n in enumerate(names):
                at = st.mesh[n][2]; hi = at[:, 1].max(); m = np.eye(4)[:3].copy()
                if back: m[0, 0] = m[1, 1] = -1; m[1, 3] = hi
                m[0, 3] += (k % cols - (cols - 1) / 2) * 0.85; m[2, 3] += ((rows - 1) / 2 - k // cols) * 0.92; put.append((n, m, {}))
            for j, n in enumerate(hand):
                m = np.eye(4)[:3].copy(); m[0, 3] = (6.3 + j * 0.9 - 3.5) * 0.85; m[2, 3] = ((rows - 1) / 2 - (rows - 1)) * 0.92; m[1, 3] = 0.1; put.append((n, m, dict(_Tint=(*(BLUE if j else RED), 1))))
            out.append(st.draw(put, (0, 9.0, -8.0), (0, 0, 0.0), 26 if rows > 4 else 20, back=(0.12, 0.10, 0.09)))
    o = Image.new('RGB', (out[0].width, out[0].height * 2))
    for k, i in enumerate(out): o.paste(i, (0, k * i.height))
    o.save(path)


def frames(path):
    """(time, box, pieces) of every picture that Tools/BeltFrames wrote down."""
    b = open(path, 'rb').read(); o = 0
    while o < len(b):
        t, box, n = struct.unpack_from('<fii', b, o); o += 12; out = []
        for _ in range(n):
            k = b[o]; name = b[o + 1:o + 1 + k].decode(); o += 1 + k; v = struct.unpack_from('<12f', b, o); o += 48
            m = np.zeros((3, 4)); m[:, :3] = push.turned(v[3:7]) * v[7]; m[:, 3] = v[:3]; of = int(v[9])
            out.append((name, m, dict(_Kind=v[8], _Run=v[10], _Glow=v[11], _Tint=(1, 1, 1, 0) if of < 0 else (*(BLUE if of else RED), 1))))
        yield t, box, out


def eye(p, shape):
    """The same as BeltEye.cs."""
    x = -3.15 if p == 0 else 3.15
    return ((x, 5.0, -4.55), (x, 0.0, 0.18), float(np.degrees(2 * np.arctan(np.tan(np.radians(24.0)) / min(shape, 1.14)))))


def heights():
    with open(os.path.join(HERE, 'work', 'heights.txt'), 'w') as f:
        for k, v in load(os.path.join(RES, 'Models.bytes')).items(): f.write(f'{k} {v[0][:, 1].max():.4f}\n')


if __name__ == '__main__':
    if sys.argv[1] == 'things': sheet(sys.argv[2], sys.argv[3].split(',') if len(sys.argv) > 3 else None)
    elif sys.argv[1] == 'heights': heights()
    else:
        fs = list(frames(sys.argv[1])); who = sys.argv[4] if len(sys.argv) > 4 else 'red'; w, h = (int(sys.argv[5]), int(sys.argv[6])) if len(sys.argv) > 6 else (1280, 720)
        st = Studio(w, h); ims = []
        for n in sys.argv[3].split(','):
            t, box, things = min(fs, key=lambda f: abs(f[0] - float(n))); cam = ((0, 7.5, -8.5), (0, 0, 0.6), 48) if who == 'wide' else eye(who == 'blue', w / h); x = -3.15 if who == 'red' else 3.15
            # As in BeltView.cs: dark for the boxes, and a lamp over the one that is open
            lit = 0 <= box < 4; at = ((-1.18, 1.25), (-1.18, -0.55), (1.18, 1.25), (1.18, -0.55))[box] if lit else (0, 0)
            ims.append(st.draw(things, *cam, clock=(t, 0.42 if lit else 1, 0, 0), spot=(at[0] * 0.75, at[1], 1.9, 0.85 if lit else 0)))
        o = Image.new('RGB', (w * min(2, len(ims)), h * ((len(ims) + 1) // 2)))
        for i, m in enumerate(ims): o.paste(m, (i % 2 * w, i // 2 * h))
        o.save(sys.argv[2])
