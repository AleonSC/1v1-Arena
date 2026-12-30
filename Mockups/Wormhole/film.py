"""The film of wormhole shipping: the game's own room, player, door, envelope and parcel, drawn by the game's own shaders (Art/Den/ingame.py), with the wormhole and its light added.

    dotnet run --project poses                 where everybody is in every picture -> work/film.json
    python3 film.py look 2.2 3.4 [small]       those seconds, side by side -> work/look.png
    python3 film.py part 0 4                   every fourth picture that isn't there yet, from the first on -> work/film/ (run 0 to 3 side by side)
    python3 film.py join                       -> play/film.mp4 with its sound, and pictures/
    python3 film.py mouth                      the wormhole by itself, for the order form -> play/worm.jpg
    python3 film.py sheet                      what the page needs of the catalogue (Den/Shop.png) -> play/

Also needed: UNITY_CG and what Art/Handoff/look.py asks for, Art/Den/work (Tools/KidPoses), ffmpeg.
"""
import json, math, os, re, shutil, subprocess, sys
HERE = os.path.dirname(os.path.abspath(__file__)); WORK = os.path.join(HERE, 'work'); os.makedirs(os.path.join(WORK, 'film'), exist_ok=True)
sys.path.insert(0, os.path.join(HERE, '..', '..', 'Art', 'Den'))
import numpy as np, moderngl
import ingame, people
from ingame import game, kit, Image

FILM = json.load(open(os.path.join(WORK, 'film.json'))); RATE, FRAMES = FILM['rate'], FILM['frames']; LETGO, CAUGHT, OPENED = FILM['letgo'], FILM['caught'], FILM['opened']
C = np.array([-2.30, 1.00, 2.475]); WIDE, TALL = 0.415, 0.415   # its middle, right on the door, and how large it gets
OPENS, SHUTS = 1.30, 5.05                                        # when it starts to open and to shut
ME = dict(Hair=3, Dye=4, Top=8, Legs=1, Shoes=1, Skin=3); HAT = ingame.HATS['Cowboy']
ease = lambda a, b, t: (lambda q: q * q * (3 - 2 * q))(min(1, max(0, (t - a) / (b - a)))); mix = lambda a, b, k: a + (b - a) * k; bump = lambda at, wide, t: math.exp(-((t - at) / wide) ** 2)
ARRIVES = CAUGHT - 0.42                                          # when the parcel comes out of it


def worm(t):
    """How far it's open, how strong its light is, how far it has turned, and which way things go: 1 in, -1 out."""
    up = min(1, max(0, (t - OPENS) / 0.75)); up = 1 - math.exp(-5.5 * up) * math.cos(7.5 * up) if up < 1 else 1; down = ease(SHUTS, SHUTS + 0.42, t); size = max(0, up * (1 - down ** 1.6)) * (1 + 0.018 * math.sin(t * 9) + 0.10 * bump(ARRIVES, 0.12, t) - 0.10 * bump(LETGO + 0.75, 0.12, t))
    flows = mix(1, -1, ease(3.0, 3.9, t)); leak = 0.05 * ease(0.1, 0.6, t) * (0.7 + 0.3 * math.sin(t * 23)) * (t < OPENS + 0.3)
    power = size ** 1.5 * (1 + 0.10 * math.sin(t * 13) + 0.07 * math.sin(t * 31 + 1) + 0.35 * bump(LETGO + 0.78, 0.14, t) + 0.45 * bump(ARRIVES, 0.16, t)) + leak + 0.35 * bump(SHUTS + 0.42, 0.07, t)
    turned = 1.6 * t + 2.2 * math.log1p(math.exp((t - 3.4) * 2)) / 2 * -1.6
    return size, power, turned, flows


def colours(t):
    """At its edge and in its middle: blue and violet as it takes, sea blue and amber as it gives."""
    k = ease(3.1, 4.1, t); return mix(np.array([0.20, 0.30, 1.55]), np.array([0.03, 0.42, 0.72]), k), mix(np.array([0.62, 0.22, 1.35]), np.array([0.88, 0.42, 0.10]), k)


SHOTS = [  # from, to: where the camera is, what it looks at, how wide
    (0.00, 2.52, ((-0.52, 1.30, 0.62), (-2.22, 1.00, 2.42), 46), ((-0.72, 1.24, 0.78), (-2.26, 1.00, 2.42), 45)),
    (2.52, 5.68, ((0.62, 1.66, -1.22), (-1.86, 1.00, 2.10), 52), ((0.30, 1.56, -0.86), (-1.98, 0.99, 2.10), 48)),
    (5.68, 99.0, ((-0.55, 1.20, -1.85), (-1.98, 0.66, 1.05), 45), ((-0.72, 1.08, -1.55), (-1.92, 0.62, 0.80), 43))]


def camera(t):
    a, b, one, two = next(s for s in SHOTS if t < s[1]); k = ease(a - 0.8, min(b, 10.4) + 0.6, t); at, to, fov = [mix(np.array(p, float), np.array(q, float), k) for p, q in zip(one, two)]
    q = 0.010 * (bump(LETGO + 0.8, 0.16, t) + 1.6 * bump(ARRIVES, 0.16, t) + 1.2 * bump(SHUTS + 0.45, 0.08, t)); to = to + q * np.array([math.sin(t * 61), math.sin(t * 77 + 1), 0]); return at, to, float(fov)


# ---------------------------------------------------------------- the wormhole itself

COMMON = """#version 330
uniform mat4 VP; uniform vec3 eye, mid, inner, outer; uniform float size, now, flow, turned, hot; uniform vec2 full;
float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
// Noise that comes round again every `wrap` in x.
float noise(vec2 p, float wrap) { vec2 i = floor(p), f = fract(p); f = f * f * (3 - 2 * f); float a = mod(i.x, wrap), b = mod(i.x + 1, wrap); return mix(mix(hash(vec2(a, i.y)), hash(vec2(b, i.y)), f.x), mix(hash(vec2(a, i.y + 1)), hash(vec2(b, i.y + 1)), f.x), f.y); }
float cloud(float angle, float y, float n) { float x = angle / 6.2831853, s = 0, w = 0.5; for (int i = 0; i < 4; i++) { s += w * noise(vec2(x * n, y), n); n *= 2; y *= 2.03; w *= 0.5; } return s; }
float edge(float angle) { return 1 + 0.10 * (cloud(angle + turned * 0.7, now * 1.7, 5) - 0.47) + 0.035 * sin(angle * 9 - now * 11); }
"""
PLATE = COMMON + "in vec3 v; out vec3 w; void main() { w = mid + vec3(v.xy * SPAN, v.z); gl_Position = VP * vec4(w, 1); }"
HOLE = COMMON + """
in vec3 w; out vec4 col; uniform vec3 axis;
void main() {
    vec2 q = (w.xy - mid.xy) / full; float r = length(q), a = atan(q.y, q.x); if (size < 0.004 || r > size * edge(a)) discard;
    // A throat that winds away behind the door, towards wherever you look at it from. The ray goes in until it meets the wall.
    vec3 ray = normalize(w - eye), p = w; float d = 0, wide = 1, step = 0.03; vec3 u = normalize(cross(axis, vec3(0, 1, 0))), v = cross(u, axis); vec2 at = vec2(0);
    for (int i = 0; i < 70; i++) {
        vec3 off = p - mid; d = dot(off, axis); vec2 bend = 0.10 * d * vec2(sin(d * 1.3 - now * 1.9), cos(d * 1.1 - now * 1.6)) / (1 + 0.35 * d); at = vec2(dot(off, u), dot(off, v)) - bend; wide = full.x * size * (0.16 + 0.84 / (1 + 0.95 * max(d, 0)));
        float room = wide - length(at); if (room < 0.003 && d > 0.02 || d > 9) break; step = clamp(room * 0.8, 0.012, 0.35); p += ray * step;
    }
    d = max(d, 0); float angle = atan(at.y, at.x), deep = log(1 + 2.2 * d), wind = angle + 2.6 * deep - turned * 1.5;
    float run = deep * 2.2 - flow * now * 2.1, s = cloud(wind, run, 6), fine = cloud(wind * 1.0 + s * 1.2, run * 2.3 + 7, 14), line = pow(clamp(1 - abs(s - 0.47) * 6.5, 0, 1), 3) * (0.35 + 1.3 * fine);
    vec3 c = mix(inner * 0.16, outer * 0.42, smoothstep(0.30, 0.66, s)) + mix(inner, outer, fine) * line * 1.5 + vec3(0.8, 0.95, 1) * pow(fine, 9) * 9;
    c *= 0.75 + 1.1 * exp(-d * 1.1); c += (inner + outer + 0.2) * (0.7 * smoothstep(3.0, 9.0, d) + hot * exp(-3.5 * r / max(size, 0.05)) * 1.6);
    float in_ = (size * edge(a) - r); c += (inner * 1.2 + vec3(0.25, 0.3, 0.35)) * exp(-in_ * 30) * 0.9; c *= smoothstep(0.0, 0.25, size);
    col = vec4(c, 1); gl_FragDepth = 0.99995;
}"""
GLOW = COMMON + """
in vec3 w; out vec4 col; uniform float power;
void main() {
    vec2 q = (w.xy - mid.xy) / full; float r = length(q) + 1e-4, a = atan(q.y, q.x), e = size * edge(a), out_ = r - e; if (power < 0.002) discard;
    float arms = cloud(a + 1.9 * log(r + 0.12) - turned * 1.5, log(r + 0.1) * 2.0 + flow * now * 2.4, 7), wisps = pow(smoothstep(0.40, 0.80, arms), 1.6), big = smoothstep(0.02, 0.5, size);
    vec3 c = (inner * 1.1 + vec3(0.30, 0.36, 0.42)) * exp(-abs(out_) * 30) * 0.7 * big;
    if (out_ > 0) c += mix(inner, outer, arms) * wisps * exp(-out_ * 4.6) * 1.35 * big + mix(outer, inner, 0.7) * 0.16 * exp(-out_ * 2.6) * big;
    // Before it's open and just after it has shut, light only gets out through the slot.
    vec2 slot = (w.xy - vec2(mid.x, 0.942)) / vec2(0.135, 0.013); float s = length(max(abs(slot) - 1, 0) * vec2(0.135, 0.013));
    c += (inner + outer * 0.6 + 0.4) * (exp(-s * 160) * 1.6 + exp(-s * 16) * 0.28) * (1 - big) * min(power * 9, 3);
    float fade = smoothstep(3.0, 2.0, r); col = vec4(c * fade * min(1, 0.4 + power), 0);
}"""
SPARK_V = COMMON + "in vec3 v; in vec2 k; in vec4 tint; out vec2 q; out vec4 c; void main() { q = k; c = tint; gl_Position = VP * vec4(v, 1); }"
SPARK_F = "#version 330\nin vec2 q; in vec4 c; out vec4 col; void main() { float r = 1 - min(1, length(q)); col = vec4(c.rgb * (r * r * 1.2 + pow(r, 8) * 4), 0); }"
FAR_V = "#version 330\nuniform mat4 sees, place; in vec3 v; out vec3 w; void main() { vec4 p = place * vec4(v, 1); w = p.xyz; gl_Position = sees * p; }"
FAR_F = "#version 330\nuniform vec3 from; in vec3 w; out float far; void main() { far = distance(w, from); }"
# What hangs in the air is lit too: that's how you see the beams, and the shadow of whoever stands in them.
AIR = COMMON + """
in vec2 uv; out vec4 col; uniform sampler2D deep, still, moves; uniform mat4 back, sees[4]; uniform vec3 spots[4]; uniform float power;
float open(vec3 p, int i) { vec4 a = sees[i] * vec4(p, 1); vec2 u = a.xy / a.w * 0.5 + 0.5; if (a.w < 0.02 || any(lessThan(u, vec2(0.004))) || any(greaterThan(u, vec2(0.996)))) return 1.0; u = (u + vec2(i % 2, i / 2)) * 0.5; return min(texture(still, u).r, texture(moves, u).r) > distance(p, spots[i]) ? 1.0 : 0.0; }
void main() {
    vec4 e = back * vec4(uv * 2 - 1, texture(deep, uv).r * 2 - 1, 1); vec3 end = e.xyz / e.w, ray = end - eye; float far = min(length(ray), 7.5); ray = normalize(ray);
    float dith = fract(52.9829189 * fract(dot(gl_FragCoord.xy, vec2(0.06711056, 0.00583715)))); vec3 c = vec3(0); const int N = 44;
    for (int i = 0; i < N; i++) {
        vec3 p = eye + ray * far * (i + dith) / N, way = p - mid; if (way.z > -0.02 || p.x < -3.1) continue; float out_ = length(way.xy) / max(-way.z, 0.08), round_ = atan(way.y, way.x);
        float s = clamp(0.5 + 0.34 * sin(3 * round_ + 5.5 * log(out_ + 0.25) + turned * 2.2) + 0.20 * sin(5 * round_ - 3.0 * log(out_ + 0.4) + turned * 1.3 + 1.7), 0, 1), d = length(way);
        c += mix(inner, outer, s) * (open(p, i % 4) * (0.2 + 1.5 * s * s) * clamp(-way.z / d * 1.1 + 0.05, 0, 1) / (d * d * 1.2 + 0.30));
    }
    col = vec4(c * power * far / N * 0.30, 0);
}"""
SMEAR = "#version 330\nin vec2 uv; out vec4 col; uniform sampler2D from; uniform vec2 px; void main() { vec4 c = vec4(0); for (int x = -2; x <= 2; x++) for (int y = -2; y <= 2; y++) c += texture(from, uv + px * vec2(x, y)); col = c / 25; }"
FLAT_V = "#version 330\nin vec2 v; out vec2 uv; void main() { uv = v * 0.5 + 0.5; gl_Position = vec4(v, 0, 1); }"


def turned(q):
    x, y, z, w = q; return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def place(p, r=np.eye(3), size=1.0): m = np.eye(4); m[:3, :3] = r * size; m[:3, 3] = p; return m


def euler(x=0, y=0, z=0):  # Unity's Quaternion.Euler: z first, then x, then y
    cx, sx, cy, sy, cz, sz = [f(math.radians(a)) for a in (x, y, z) for f in (math.cos, math.sin)]
    return np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]) @ np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]]) @ np.array([[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]])


def patched():
    """The game's shaders, with Worm.cginc in them: a copy, in work/."""
    res = os.path.join(kit.ROOT, 'Assets', 'Resources'); to = os.path.join(WORK, 'shaders', str(os.getpid()))
    for d in ('Den', 'Lava'): shutil.copytree(os.path.join(res, d), os.path.join(to, d), ignore=lambda at, names: [n for n in names if os.path.isdir(os.path.join(at, n)) or not n.endswith(('.cginc', '.shader'))], dirs_exist_ok=True)
    shutil.copy(os.path.join(HERE, 'Worm.cginc'), os.path.join(to, 'Den')); path = os.path.join(to, 'Den', 'Den.cginc'); s = open(path).read()
    head = 'half3 Flash(float3 p, half3 n)\n'; assert s.count(head) == 1; s = s.replace(head, '#include "Worm.cginc"\nhalf3 Camera(float3 p, half3 n);\nhalf3 Flash(float3 p, half3 n) { return Camera(p, n) + Worm(p, n); }\nhalf3 Camera(float3 p, half3 n)\n'); open(path, 'w').write(s)
    path = os.path.join(to, 'Den', 'Den.shader'); s = open(path).read(); mark = 'if (Walled(i.world, _Still)) discard; // it'; assert s.count(mark) == 1; s = s.replace(mark, 'if (_Still > 0.5 && i.world.z > 2.42 || _Still > 0.02 && _Still < 0.05) { if (Torn(i.world)) discard; }\n                ' + mark); mark = '// Guests stand out a little'; assert s.count(mark) == 1; s = s.replace(mark, 'c += WormShine(i.world, plain, n, view, spec, smooth);\n                ' + mark); open(path, 'w').write(s); return os.path.join(to, 'Den', 'Den.shader')


class Stage(ingame.Stage):
    def __init__(self):
        super().__init__(); gl = self.gl; gl.gc_mode = 'auto'; path = patched(); self.shaders['Den'] = game.Shader(gl, path); shutil.rmtree(os.path.dirname(os.path.dirname(path)))
        P = lambda v, f: gl.program(vertex_shader=v, fragment_shader=f); plate = lambda span: PLATE.replace('SPAN', str(span)); self.hole, self.glow, self.spark, self.far, self.air, self.smear = P(plate(0.62), HOLE), P(plate(1.7), GLOW), P(SPARK_V, SPARK_F), P(FAR_V, FAR_F), P(FLAT_V, AIR), P(FLAT_V, SMEAR)
        q = [(-1, -1), (1, -1), (1, 1), (-1, -1), (1, 1), (-1, 1)]; self.quad3 = lambda z: gl.buffer(np.array([(x, y, z) for x, y in q], 'f4').tobytes()); self.sheets = self.quad3(0.0), self.quad3(-0.05); self.quad = gl.buffer(np.array(q, 'f4').tobytes())
        # Who stands in its way. What never moves is only looked at once.
        self.spots = np.array([C + [x, y, -0.13] for x, y in ((-0.15, -0.15), (0.15, -0.15), (-0.15, 0.15), (0.15, 0.15))]); t, n, f = 1 / math.tan(math.radians(76)), 0.04, 14.0; self.sees = []
        for s in self.spots:
            view = np.eye(4); view[0, 0] = -1; view[2, 2] = 1; view[2, 3] = 0; view = np.array([[-1, 0, 0, s[0]], [0, 1, 0, -s[1]], [0, 0, 1, -s[2]], [0, 0, 0, 1]], float); self.sees.append(np.array([[t, 0, 0, 0], [0, t, 0, 0], [0, 0, -(f + n) / (f - n), -2 * f * n / (f - n)], [0, 0, -1, 0]]) @ view)
        self.shade = {}
        for name, big in (('_WormStill', 2048), ('_WormMoves', 1536)): tex = gl.texture((big, big), 1, dtype='f4'); tex.filter = moderngl.LINEAR, moderngl.LINEAR; tex.repeat_x = tex.repeat_y = False; self.pictures[name] = tex; self.shade[name] = gl.framebuffer([tex], gl.depth_renderbuffer((big, big)))
        self.cast('_WormStill', [(mesh, np.eye(4)) for (part, mat), mesh in self.furnish() if mat not in ('Sky', 'Pane', 'Glass')])
        self.leaf = [(name.rsplit('_', 1)[1], self.mesh(ingame.lit(me, own))) for name, me, own in game.fetch('Den/Door.fbx')]; self.post_ = {name.rsplit('_', 1)[0]: [] for name, _, _ in game.fetch('Den/Mail.fbx')}
        for name, me, own in game.fetch('Den/Mail.fbx'): self.post_[name.rsplit('_', 1)[0]].append((name.rsplit('_', 1)[1], self.mesh(game.flat(me, own))))

    def cast(self, name, meshes):
        gl, fbo = self.gl, self.shade[name]; fbo.use(); fbo.clear(99.0); gl.enable(moderngl.DEPTH_TEST); gl.disable(moderngl.CULL_FACE | moderngl.BLEND); big = fbo.width // 2
        for i, (s, m) in enumerate(zip(self.spots, self.sees)):
            fbo.viewport = (i % 2 * big, i // 2 * big, big, big); fbo.scissor = fbo.viewport; self.far['sees'].write(m.T.astype('f4').tobytes()); self.far['from'].value = tuple(s)
            for mesh, at in meshes: self.far['place'].write(np.asarray(at).T.astype('f4').tobytes()); vao = gl.vertex_array(self.far, [(mesh[0], '3f 44x', 'v')]); vao.render(vertices=mesh[1]); vao.release()
        fbo.scissor = None; fbo.viewport = (0, 0, fbo.width, fbo.height)

    def mail(self, t, frame, axis):
        """[(mesh, material, where, glow)] of the envelope and the parcel."""
        out = []; inner, outer = colours(t); deep = lambda d: [*((inner + outer) * 0.5 * (1 - math.exp(-0.55 * d))), 1.0]
        if t < LETGO + 0.75:  # in their hand; then it lets go, goes round, and is gone
            q = frame['letter']; at, r = np.array(q[:3]), turned(q[3:]); d, size = 0, 1
            if t > LETGO:
                q = FRAMES[round(LETGO * RATE)]['letter']; at, r = np.array(q[:3]), turned(q[3:]); k = (t - LETGO) / 0.75; d = 5.0 * max(0, k - 0.22) ** 2 / 0.78 ** 2; a = 9 * k * k; wide = 0.17 * math.sin(min(1, k * 1.5) * math.pi) + 0.05 * k; hole = C + axis * d + wide * np.array([math.cos(a), math.sin(a), 0]); at = mix(at, hole, ease(0, 0.4, k)); r = euler(500 * k * k, 160 * k, 700 * k * k) @ r; size = mix(1.0, 0.55, k)
            out += [(m, mat, place(at, r, size), deep(d)) for mat, m in self.post_['Envelope']]
        come = CAUGHT - 0.95
        if come < t < CAUGHT or frame['boxed']:
            q = frame['box']; at, r, lid, size, d = np.array(q[:3]), turned(q[3:]), frame['lid'], frame['size'], 0
            if t < CAUGHT:  # a dot far down, then the size of the hole, then in their arms
                q = FRAMES[math.ceil(CAUGHT * RATE)]['box']; end = np.array(q[:3]); lid = 0; size = 1; mid = np.array([0, 0.10, 0])
                if t < ARRIVES: k = (t - come) / (ARRIVES - come); d = 6.5 * (1 - k) ** 1.7; at = C + axis * d + 0.10 * (1 - k) * np.array([math.cos(9 * k), math.sin(9 * k), 0]); size = 0.55 + 0.45 * k
                else: k = (t - ARRIVES) / (CAUGHT - ARRIVES); at = mix(C, end + mid, k) + np.array([0, 0.30 * k * (1 - k), 0])
                k = min(1, max(0, (t - come) / (CAUGHT - come))); r = turned(q[3:]) @ euler(620 * (1 - k) ** 1.2, 260 * (1 - k), 330 * (1 - k)); at = at - r @ mid * size
            root = place(at, r, size); big, small = 215 * lid, 128 * ease(0.3, 1, lid); w, h, deep_ = 0.34, 0.20, 0.25; put = lambda name, m: out.extend((mesh, mat, root @ m, deep(d)) for mat, mesh in self.post_[name])
            put('Parcel', np.eye(4)); put('FlapL', place((-w / 2, h, 0), euler(z=big))); put('FlapR', place((w / 2, h, 0), euler(z=-big))); put('FlapF', place((0, h, deep_ / 2), euler(x=small))); put('FlapB', place((0, h, -deep_ / 2), euler(x=-small)))
            for i in range(10) if frame['pop'] >= 0 else ():  # DenShop.Box.Pop
                way = math.radians(i * 137.5); out_, up = 0.45 + 0.35 * (i * 0.618 % 1), 1.9 + 0.9 * (i * 0.377 % 1); lands = (up + math.sqrt(up * up + 14 * 0.19)) / 7; k = min(frame['pop'], lands); put(f'Nut{i}', place((math.cos(way) * out_ * k, h + up * k - 3.5 * k * k, math.sin(way) * out_ * k), euler(k * 500 + i * 25, i * 40 + k * 300, 0)))
        return out

    def sparks(self, t, size, eye):
        """Specks that go round it and in, or out; and what flies off as the parcel comes and as it shuts."""
        rows = []; inner, outer = colours(t); rnd = lambda i, k: math.modf(math.sin(i * 12.9898 + k * 78.233) * 43758.5453)[0] % 1
        def add(p, was, big, c):
            p, was = np.array(p), np.array(was); go = p - was; far = np.linalg.norm(go); go = go / far if far > 1e-5 else np.array([1.0, 0, 0]); side = np.cross(go, p - eye); side /= np.linalg.norm(side) + 1e-6; a, b = go * (big + min(far, 0.16)), side * big
            for x, y in ((-1, -1), (1, -1), (1, 1), (-1, -1), (1, 1), (-1, 1)): rows.append([*(p + a * x + b * y), x, y, *c, 1])
        flow = ease(3.0, 3.9, t)
        for i in range(150 if size > 0.1 else 0):
            speed = 0.55 + 0.5 * rnd(i, 1); k = (t * speed + rnd(i, 2)) % 1
            def at(k):
                k = min(1, max(0, k)); k = 1 - k if flow > 0.5 else k; r = WIDE * mix(2.7 + 1.4 * rnd(i, 4), 0.15, k ** 0.8); a = rnd(i, 3) * 6.283 + 5.5 * k ** 1.5 * (1 if flow < 0.5 else -1) + 1.2; return C + np.array([r * math.cos(a), r * math.sin(a), -(0.10 + 1.0 * rnd(i, 5)) * (1 - k) ** 1.3 - 0.01])
            fade = math.sin(k * math.pi) * size * abs(1 - 2 * flow); add(at(k), at(k - 0.022), 0.0042 + 0.005 * rnd(i, 6), mix(inner, outer, rnd(i, 7)) * 1.8 * fade + 0.25 * fade)
        for start, n, fast, kind in ((ARRIVES, 90, 3.0, 11), (SHUTS + 0.42, 46, 1.7, 23)):
            s = t - start
            for i in range(n if 0 < s < 1.6 else 0):
                a, up, v = rnd(i, kind) * 6.283, rnd(i, kind + 1), fast * (0.35 + 0.65 * rnd(i, kind + 2)); way = np.array([math.cos(a) * 0.75, math.sin(a) * 0.75 + 0.25, -(0.25 + 0.9 * up)]) * v; at = lambda s: np.maximum(C + way * (1 - math.exp(-2.2 * s)) / 2.2 - [0, 1.5 * s * s, 0.03], [-9, 0.012, -9]); life = max(0, 1 - s / (0.7 + 0.9 * rnd(i, kind + 3)))
                if life > 0: add(at(s), at(s - 0.016), 0.0036 + 0.004 * rnd(i, 6), (mix(inner, outer, 0.3 + 0.7 * rnd(i, 7)) * 2.2 + 0.4) * life ** 1.3)
        return np.array(rows, 'f4')

    def film(self, t, size):
        gl = self.gl; w, h = size; i = min(len(FRAMES) - 1, round(t * RATE)); frame = FRAMES[i]; at_, to, fov = camera(t); f = to - at_; f /= np.linalg.norm(f); r = np.cross((0, 1, 0), f); r /= np.linalg.norm(r); u = np.cross(f, r)
        view = np.eye(4); view[0, :3], view[1, :3], view[2, :3] = r, u, -f; view[:3, 3] = -view[:3, :3] @ at_; n, fa, k = 0.08, 60.0, 1 / math.tan(math.radians(fov) / 2); proj = np.array([[k * h / w, 0, 0, 0], [0, k, 0, 0], [0, 0, -(fa + n) / (fa - n), -2 * fa * n / (fa - n)], [0, 0, -1, 0]]); VP = proj @ view
        open_, power, turn, flow = worm(t); inner, outer = colours(t); light = power * (5.0 + 2.0 * ease(3.1, 4.1, t)); axis = C - at_; axis = axis / np.linalg.norm(axis) * 0.86 + np.array([0, 0, 0.14]); axis /= np.linalg.norm(axis)
        o = dict(ME, Hat=HAT) if t >= OPENED else ME; people.POSES['film'] = dict(frame, ground=0.0); things, balls = ingame.guest(o, 'film', tuple(frame['at'])); mine = [(mat, cloth, tint, trim, cell, self.mesh(corners)) for mat, cloth, tint, trim, cell, corners in things]; post = self.mail(t, frame, axis)
        self.cast('_WormMoves', [(m[-1], np.eye(4)) for m in mine] + [(m, p) for m, _, p, _ in post if p[2, 3] < C[2] - 0.22])
        base = {'unity_MatrixVP': VP, 'unity_ObjectToWorld': np.eye(4), 'unity_WorldToObject': np.eye(4), '_WorldSpaceCameraPos': list(at_), '_Time': [1, 20, 40, 60], **ingame.lamps('cosy'), '_DenTv': [0.62, 0.36, 0.45, 0], '_DenTv2': [0.62, 0.36, 0.45, 0], '_DenFlash': [0] * 4, '_DenBox': [0] * 4, '_DenCount': float(len(balls)), '_DenBalls': balls,
                '_DenBed': [-5.5, -6.1, -3.76, -4.36], '_DenStands': 0.0, '_DenMoved': [0] * 4, '_DenDye': self.dye, '_DenStage': [0] * 4, '_DenHearth': 1 + 0.08 * math.sin(t * 9) + 0.06 * math.sin(t * 23), '_DenGarage': 0.0, '_DenAttic': 0.0, '_DenPool': [[0] * 4] * 24, '_Turned': 0.0,
                '_WormAt': [*C, light], '_WormIn': [*inner, 1], '_WormOut': [*outer, 1], '_WormTurn': [turn, ease(0.2, 0.9, open_), 0, 0], '_WormSpots': [[*s, 1] for s in self.spots], '_WormSees': np.array([m.T for m in self.sees]).T, '_WormHole': [open_, WIDE, TALL, t]}
        base.update(self.outside(size, at_, view, proj, 1.0))
        ms = gl.framebuffer([gl.renderbuffer(size, 4, samples=4, dtype='f2')], gl.depth_renderbuffer(size, samples=4)); ms.use(); ms.clear(0.0002, 0.0002, 0.0008, 1); gl.enable(moderngl.DEPTH_TEST | moderngl.CULL_FACE); gl.disable(moderngl.BLEND); gl.front_face = 'ccw'; gl.cull_face = 'back'
        for (part, mat), mesh in self.furnish(): self.thing(base, 'Sky' if part == 'Sky' or mat == 'Pane' else mat, mesh, still=1.0)
        moved = lambda m: dict(base, unity_ObjectToWorld=m, unity_WorldToObject=np.linalg.inv(m)); hinge = place((-2.76, 0, 2.54))
        for mat, mesh in self.leaf: self.thing(moved(hinge), 'Sky' if mat == 'Pane' else mat, mesh, still=0.03)  # 0.03: only so that Torn knows it from the envelope
        for mat, cloth, tint, trim, cell, mesh in mine: self.thing(base, mat, mesh, cloth, tint, trim, cell)
        def run(prog, buf, fmt, names, count, **more):
            for name, v in dict(eye=tuple(at_), mid=tuple(C), inner=tuple(inner), outer=tuple(outer), size=open_, now=t, flow=1.0, turned=turn, full=(WIDE, TALL), hot=0.8 * bump(ARRIVES, 0.16, t) + 0.4 * bump(LETGO + 0.78, 0.12, t), axis=tuple(axis), power=power, **more).items():
                if name in prog: prog[name].value = v
            if 'VP' in prog: prog['VP'].write(VP.T.astype('f4').tobytes())
            vao = gl.vertex_array(prog, [(buf, fmt, *names)]); vao.render(vertices=count); vao.release()
        gl.disable(moderngl.CULL_FACE); run(self.hole, self.sheets[0], '3f', ['v'], 6)
        gl.enable(moderngl.CULL_FACE)
        for mesh, mat, where, glow in post: self.extra(moved(where), mat, mesh, glow)
        gl.disable(moderngl.CULL_FACE); gl.enable(moderngl.BLEND); gl.blend_func = moderngl.ONE, moderngl.ONE; ms.depth_mask = False; run(self.glow, self.sheets[1], '3f', ['v'], 6); rows = self.sparks(t, open_, at_)
        if len(rows): b = gl.buffer(rows.tobytes()); run(self.spark, b, '3f 2f 4f', ['v', 'k', 'tint'], len(rows)); b.release()
        ms.depth_mask = True; gl.disable(moderngl.BLEND | moderngl.DEPTH_TEST); tex, deep = gl.texture(size, 4, dtype='f2'), gl.depth_texture(size); whole = gl.framebuffer([tex], deep); gl.copy_framebuffer(whole, ms); tex.repeat_x = tex.repeat_y = False
        if power > 0.02:
            half = [gl.texture((w // 2, h // 2), 4, dtype='f2') for _ in range(2)]
            for q in half: q.repeat_x = q.repeat_y = False
            deep.compare_func = ''; deep.use(0); self.pictures['_WormStill'].use(1); self.pictures['_WormMoves'].use(2); gl.framebuffer([half[0]]).use(); self.air['back'].write(np.linalg.inv(VP).T.astype('f4').tobytes()); self.air['sees'].write(b''.join(m.T.astype('f4').tobytes() for m in self.sees)); self.air['spots'].write(self.spots.astype('f4').tobytes())
            run(self.air, self.quad, '2f', ['v'], 6, deep=0, still=1, moves=2); half[0].use(0); gl.framebuffer([half[1]]).use(); run(self.smear, self.quad, '2f', ['v'], 6, px=(2 / w, 2 / h), **{'from': 0})
            half[1].use(0); gl.framebuffer([tex]).use(); gl.enable(moderngl.BLEND); gl.blend_func = moderngl.ONE, moderngl.ONE; run(self.smear, self.quad, '2f', ['v'], 6, px=(1 / w, 1 / h), **{'from': 0}); gl.disable(moderngl.BLEND)
        for m in mine: m[-1][0].release()
        out = self.finish(tex, size, (0.55, 0.8, 0.42, 1.08, 0.18, 0.35), deep, (k, n, fa)); a = np.nan_to_num(np.clip(np.frombuffer(out.read(), np.float16).reshape(h, w, 4)[::-1, :, :3].astype(np.float32), 0, 1)); a = np.where(a < 0.0031308, a * 12.92, 1.055 * np.maximum(a, 1e-9) ** (1 / 2.4) - 0.055)
        return Image.fromarray((a * 255 + 0.5).astype(np.uint8))

    def extra(self, base, mat, mesh, glow):
        """thing(), for what glows with the light of where it is."""
        was = self.draw; self.draw = lambda shader, mesh, values, pictures: was(shader, mesh, dict(values, _Glow=[*glow[:3], values['_Glow'][3]]), pictures)
        try: self.thing(base, mat, mesh)
        finally: self.draw = was


def sound(path):
    """What there is to hear: it hums and hisses while it's open, swallows, spits out, and snaps shut."""
    import wave
    rate = 44100; t = np.arange(int(rate * len(FRAMES) / RATE)) / rate; rng = np.random.default_rng(4); noise = rng.normal(size=len(t)); out = np.zeros(len(t)); steps = np.arange(0, t[-1] + 0.02, 0.01); size, power, _, flow = np.array([worm(s) for s in steps]).T; on = lambda v: np.interp(t, steps, v)
    def soft(x, low, high): f = np.fft.rfft(x); q = np.fft.rfftfreq(len(x), 1 / rate); return np.fft.irfft(f * np.exp(-(q / high) ** 2) * (1 - np.exp(-(q / low) ** 2)), len(x))
    after = lambda at: np.maximum(t - at, 0); hit = lambda at, long_: (t >= at) * np.exp(-after(at) / long_)
    pitch = 52 * (1 + 0.18 * on(np.clip(size, 0, 1.1)) - 0.12 * on(flow)); turn = 2 * np.pi * np.cumsum(pitch) / rate; wobble = 1 + 0.35 * np.sin(2 * np.pi * 5.3 * t)
    out += on(np.clip(size, 0, 1.2)) * (0.16 * np.sin(turn) + 0.10 * np.sin(turn * 1.503 + np.sin(t * 3)) + 0.06 * np.sin(turn * 4.01) * wobble + 0.03 * np.sin(turn * 8.03 + 2 * np.sin(t * 7))); hiss = soft(noise, 300, 2600); out += 0.09 * on(np.clip(size, 0, 1.2)) * hiss / hiss.std() * (0.6 + 0.4 * np.sin(2 * np.pi * 2.1 * t))
    rip = soft(noise, 900, 6000); out += 0.16 * rip / rip.std() * hit(OPENS, 0.22) * (1 - hit(OPENS, 0.02))
    whoosh = soft(noise, 200, 1500); rise = np.clip((t - LETGO) / 0.75, 0, 1); out += 0.30 * whoosh / whoosh.std() * rise ** 2 * (t < LETGO + 0.75) + 0.30 * np.sin(2 * np.pi * np.cumsum(200 + 900 * rise ** 2) / rate) * rise ** 2 * (t < LETGO + 0.75) * 0.5
    def boom(at, loud, top, long_): return loud * hit(at, long_) * np.sin(2 * np.pi * np.cumsum(38 + top * np.exp(-after(at) / 0.05)) / rate)
    out += boom(LETGO + 0.75, 0.40, 170, 0.22) + boom(ARRIVES, 0.65, 260, 0.30) + boom(CAUGHT, 0.45, 120, 0.09); come = np.clip((t - (ARRIVES - 0.5)) / 0.5, 0, 1) * (t < ARRIVES); out += 0.22 * whoosh / whoosh.std() * come ** 2
    snap = soft(noise, 2500, 9000); out += 0.20 * snap / snap.std() * hit(SHUTS + 0.42, 0.05) + 0.22 * hit(SHUTS + 0.42, 0.12) * np.sin(2 * np.pi * np.cumsum(300 + 2200 * np.exp(-after(SHUTS + 0.42) / 0.06)) / rate)
    paper = soft(noise, 1200, 5000); rustle = np.abs(np.sin(t * 21)) * np.clip((t - OPENED + 0.95) / 0.2, 0, 1) * (t < OPENED - 0.05); out += 0.07 * paper / paper.std() * rustle + boom(OPENED - 1.4, 0.35, 90, 0.07) + 0.12 * paper / paper.std() * hit(OPENED - 1.22, 0.05)
    for i, note in enumerate((523.25, 659.25, 783.99, 1046.5)): at = OPENED + i * 0.085; out += 0.085 * hit(at, 0.38) * sum(np.sin(2 * np.pi * note * k * t) / k ** 1.6 for k in (1, 2, 3))
    out = np.tanh(out * 1.15) * np.clip(t / 0.02, 0, 1) * np.clip((t[-1] - t) / 0.25, 0, 1); w = wave.open(path, 'wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(rate); w.writeframes((out * 30000).astype('<i2').tobytes()); w.close()


if __name__ == '__main__':
    what = sys.argv[1]
    if what == 'sheet':
        shop = Image.open(os.path.join(kit.ROOT, 'Assets', 'Resources', 'Den', 'Shop.png')).convert('RGBA'); cut = lambda x, y, w, h: shop.crop((x + 1, y + 1, x + w - 1, y + h - 1)); cut(3 * 340, 2 * 340, 340, 340).convert('RGB').save(os.path.join(HERE, 'play', 'hat.jpg'), quality=90)
        for name, box in dict(envelope=(1152, 1770, 448, 256), savings=(1152, 1578, 512, 192), ring=(1664, 1818, 384, 230), bill20=(0, 1360, 512, 218), bill10=(512, 1360, 512, 218), bill5=(1024, 1360, 512, 218), bill1=(1536, 1360, 512, 218), coin25=(0, 1578, 128, 128), coin10=(128, 1578, 128, 128), coin5=(256, 1578, 128, 128), coin1=(384, 1578, 128, 128)).items(): cut(*box).save(os.path.join(HERE, 'play', name + '.png'), optimize=True)
        sys.exit()
    if what == 'join':
        sound(os.path.join(WORK, 'film.wav'))
        subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-framerate', str(RATE), '-i', os.path.join(WORK, 'film', '%04d.png'), '-i', os.path.join(WORK, 'film.wav'), '-c:a', 'aac', '-b:a', '160k', '-c:v', 'libx264', '-crf', '17', '-preset', 'slow', '-pix_fmt', 'yuv420p', '-movflags', '+faststart', os.path.join(HERE, 'play', 'film.mp4')], check=True)
        for name, t in (('slot', 0.2), ('in', 2.05), ('room', 2.9), ('out', CAUGHT - 0.2), ('hat', OPENED + 0.5)): Image.open(os.path.join(WORK, 'film', '%04d.png' % round(t * RATE))).save(os.path.join(HERE, 'pictures', name + '.jpg'), quality=88)
        sys.exit()
    kit.clear(); stage = Stage()
    if what == 'mouth':  # the wormhole by itself, for the order form
        camera = lambda t: (np.array([-2.02, 1.02, 1.55]), C + [0, 0.02, 0], 58.0); FRAMES[round(2.9 * RATE)] = dict(FRAMES[0], at=[3.5, -1.5, 0]); stage.film(2.9, (960, 540)).crop((210, 30, 750, 510)).resize((360, 320), Image.LANCZOS).save(os.path.join(HERE, 'play', 'worm.jpg'), quality=88)
    if what == 'look':
        size = (800, 450) if 'small' in sys.argv else (1280, 720); shots = [stage.film(float(t), size) for t in sys.argv[2:] if t != 'small']; ingame.sheet(shots, min(2, len(shots))).save(os.path.join(WORK, 'look.png'))
    if what == 'part':
        first, every = int(sys.argv[2]), int(sys.argv[3])
        for i in range(first, len(FRAMES), every):
            path = os.path.join(WORK, 'film', '%04d.png' % i)
            if not os.path.exists(path): stage.film(i / RATE, (1280, 720)).save(path + '.part', 'PNG'); os.replace(path + '.part', path)  # goes on where it was
