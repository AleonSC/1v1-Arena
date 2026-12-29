// The shaders of the mockup. HOUSE (models/house.js) is the game's own.

const HEAD = `#version 300 es
precision highp float; precision highp int; precision highp sampler2D;
`;

const POINT = HEAD + `
layout(location=0) in vec4 place; layout(location=1) in vec4 paint; layout(location=2) in vec4 way; layout(location=3) in vec4 tone;
layout(location=4) in vec4 bones; layout(location=5) in vec4 weights;
uniform vec3 low, size, eye; uniform mat4 model, view; uniform sampler2D clip; uniform vec4 pose; // pose: frame, next frame, how far between, 1 if it has bones
uniform float held; uniform vec4 other; // other: frame, next, and how much of them
out vec3 world, nor; out vec4 uv, color; out vec3 rest;

mat4 Bone(float b, float f) {
  int x = int(b + 0.5) * 3, y = int(f + 0.5);
  return transpose(mat4(texelFetch(clip, ivec2(x, y), 0), texelFetch(clip, ivec2(x + 1, y), 0), texelFetch(clip, ivec2(x + 2, y), 0), vec4(0, 0, 0, 1)));
}
mat4 Turn(float b) {
  mat4 m = Bone(b, pose.x) * (1.0 - pose.z) + Bone(b, pose.y) * pose.z;
  return other.z > 0.0 ? m * (1.0 - other.z) + (Bone(b, other.x) * (1.0 - other.w) + Bone(b, other.y) * other.w) * other.z : m;
}
void main() {
  vec3 p = low + place.xyz * size; rest = p;
  mat4 m = model;
  if (pose.w > 0.5) { vec4 w = weights / (weights.x + weights.y + weights.z); m = model * (Turn(bones.x) * w.x + Turn(bones.y) * w.y + Turn(bones.z) * w.z); }
  world = (m * vec4(p, 1)).xyz; nor = mat3(m) * way.xyz; uv = paint; color = tone;
  gl_Position = view * vec4(world, 1);
  world += (world - eye) * held;
}`;

// What a home from the nineties is made of: painted walls, carpet, a popcorn ceiling, gloss white woodwork.
const HOME = `
void HomeStuff(float kind, vec2 uv, float more, vec3 p, inout ArtMatter m, inout float wrap)
{
    float height = 0.0, blur = fwidth(uv.x) + fwidth(uv.y);
    m.rough = 1.0;
    if (kind > 1.5 && kind < 2.5) // carpet
    {
        float far = smoothstep(0.004, 0.02, blur);
        float tuft = mix(ArtNoise(uv * 150.0) * 0.6 + ArtNoise(uv * 61.0) * 0.4, 0.5, far);
        m.albedo *= (0.45 + 0.9 * tuft) * (0.7 + 0.55 * ArtFbm3(uv * 1.6)) * (0.9 + 0.2 * ArtNoise(uv * 9.0));
        wrap = 0.45;
    }
    else if (kind > 2.5 && kind < 3.5) // paint on plaster
    {
        m.albedo *= 0.72 + 0.35 * ArtFbm3(uv * 1.1 + 3.0) + 0.05 * ArtNoise(uv * 40.0);
        m.albedo *= mix(1.0, 0.75, smoothstep(0.55, 0.8, ArtFbm3(uv * vec2(3.0, 0.7) + 8.0)));
        wrap = 0.12;
    }
    else if (kind > 3.5 && kind < 4.5) { m.albedo *= 0.55 + 0.7 * ArtNoise(p.xz * 55.0); wrap = 0.2; }
    else if (kind > 0.5 && kind < 1.5) { m.albedo *= 0.86 + 0.2 * CurseGrain(uv); m.rough = 0.62; }
    else if (kind > 18.5) // a television that nobody is watching
    {
        vec4 lamp = _CurseLight[int(more + 0.5)];
        vec2 q = uv; float t = floor(_CurseTime.x * 12.0) / 12.0, line = 0.75 + 0.25 * sin(q.y * 380.0);
        // An old cartoon: hills, something round that hops across, a sky.
        float hop = abs(sin(t * 3.1)), hill = 0.33 + 0.10 * sin(q.x * 5.0 + t * 0.9) + 0.03 * sin(q.x * 17.0 + t * 2.0);
        float pic = mix(0.75, 0.22, step(q.y, hill));
        vec2 b = (q - vec2(0.5 + 0.28 * sin(t * 0.7), 0.42 + 0.16 * hop)) * vec2(1.25, 1.0);
        pic = mix(pic, 1.25, step(length(b), 0.15)); pic = mix(pic, 1.25, step(length((b - vec2(0.09, 0.17)) * vec2(1.6, 0.8)), 0.09)); pic = mix(pic, 1.25, step(length((b + vec2(0.09, -0.17)) * vec2(1.6, 0.8)), 0.09));
        pic = mix(pic, 0.05, step(length((b - vec2(0.05, 0.02)) * vec2(1.4, 1.0)), 0.026) + step(length((b + vec2(0.05, -0.02)) * vec2(1.4, 1.0)), 0.026));
        pic *= 0.8 + 0.4 * ArtHash(floor(q * vec2(150.0, 110.0)) + t * 7.0);
        vec2 e = abs(q - 0.5) * 2.0; pic *= smoothstep(1.02, 0.86, max(e.x, e.y));
        m.glow = vec3(0.42, 0.66, 1.25) * lamp.w * pic * line * 3.4;
        m.albedo = vec3(0.01);
    }
    else if (kind > 9.5 && kind < 10.5) // skin: the curse eats the colour out of it from the fingertips, and leaves static
    {
        CurseStuff(10.0, vec2(9.0, uv.y), more, p, m, height, wrap, 0.1, blur);
        float raw = smoothstep(0.0, 0.5, _Haunt.x * 1.25 - uv.x) * step(0.001, _Haunt.x), net = abs(ArtFbm3(vec2(uv.x * 26.0, uv.y * 62.0)) - 0.5);
        m.albedo = mix(m.albedo, vec3(0.006, 0.006, 0.010), raw * 0.94);
        m.glow += vec3(0.10, 0.22, 0.75) * raw * smoothstep(0.03, 0.0, net) * step(0.4, ArtHash(floor(vec2(uv.x * 210.0, uv.y * 210.0)) + floor(_CurseTime.x * 14.0))) * 0.7;
    }
    else if (kind > 10.5 && kind < 11.5) { m.glow = m.albedo * _CurseLight[int(more + 0.5)].w * 60.0; m.albedo *= 0.3; }
    else
    {
        CurseStuff(kind, uv, more, p, m, height, wrap, 0.1, blur);
        if (kind > 13.5 && kind < 14.5) m.albedo *= 0.12; // its hair is only dark
    }
}
`;

const SURFACE = HEAD + HOUSE.replace('//HOME', HOME) + `
uniform vec3 eye; uniform vec4 tint; uniform float lift; uniform float who; uniform float hide; // 1: the left hand and its candle aren't there
in vec3 world, nor; in vec4 uv, color; in vec3 rest;
layout(location=0) out vec4 oLight; layout(location=1) out vec4 oShape;

void main()
{
    if (hide > 0.5 && rest.x < 0.1) discard;
    vec4 c = color; if (tint.w > 0.5) c.rgb = tint.rgb;
    vec3 n = normalize(nor), light = CurseSurface(world, eye, n, uv, c, 1.0) * lift;
    float far = length(world - eye);
    if (look == 1 && who == 2.0 && uv.z < 17.5) light *= 1.0 - 0.97 * smoothstep(2.13, 2.21, rest.y); // the face comes out of the dark, without a forehead
    oLight = vec4(light, who);
    oShape = vec4(n * 0.5 + 0.5, far);
}`;

const QUAD = HEAD + `out vec2 at; void main() { vec2 p = vec2(gl_VertexID & 1, gl_VertexID >> 1); at = p; gl_Position = vec4(p * 2.0 - 1.0, 0, 1); }`;

const FEW = HEAD + `
in vec2 at; out vec4 o; uniform float time, over; uniform vec2 full; // full: pixels of the picture
uniform sampler2D words; // what is written over it
uniform vec4 state; // x: 1 when cursed, y: how close it is, z: a jolt, w: seconds since it ended
float Hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float Noise(vec2 p) { vec2 i = floor(p), f = p - i; f = f * f * (3.0 - 2.0 * f); return mix(mix(Hash(i), Hash(i + vec2(1, 0)), f.x), mix(Hash(i + vec2(0, 1)), Hash(i + vec2(1, 1)), f.x), f.y); }
float Fbm(vec2 p) { float s = 0.0, a = 0.5; for (int i = 0; i < 4; i++) { s += a * Noise(p); p = p * 2.03 + 7.1; a *= 0.5; } return s / 0.9375; }
float Grey(vec3 c) { return dot(c, vec3(0.3, 0.59, 0.11)); }
`;

// Halves a picture. The first time round it only keeps what is bright.
const LESS = FEW + `
uniform sampler2D from; uniform float least;
void main() {
  vec2 s = 1.0 / vec2(textureSize(from, 0)); vec3 c = vec3(0);
  for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) c += min(texture(from, at + vec2(x, y) * s * 1.2).rgb, vec3(40.0)) * (x == 0 ? 2.0 : 1.0) * (y == 0 ? 2.0 : 1.0) / 16.0;
  float g = max(c.r, max(c.g, c.b)); o = vec4(c * (least > 0.0 ? smoothstep(least, least * 2.0, g) : 1.0), 1);
}`;

const FINISH = [];

// As it is now: the game's own filmic curve, a little bloom, dark corners.
FINISH[0] = FEW + `
uniform sampler2D light, shape, g1, g2, g3, g4;
void main() {
  vec3 c = texture(light, at).rgb + (texture(g1, at).rgb + texture(g2, at).rgb + texture(g3, at).rgb + texture(g4, at).rgb) * 0.10;
  c *= 1.25; c = clamp(c * (2.51 * c + 0.03) / (c * (2.43 * c + 0.59) + 0.14), 0.0, 1.0);
  float g = Grey(c); c = mix(vec3(g), c, 1.0 - 0.22 * state.x); c = pow(c, vec3(0.4545));
  c *= mix(vec3(1.0), vec3(0.88, 1.03, 0.93), state.x);
  c += (Hash(at * full + fract(time) * 91.0) - 0.5) * 0.05;
  vec2 q = at - 0.5; c *= 1.0 - dot(q, q) * (0.9 + 0.3 * state.x);
  c = mix(c, vec3(0), over); vec4 w = texture(words, vec2(at.x, 1.0 - at.y));
  o = vec4(c * (1.0 - w.a) + w.rgb, 1);
}`;

// Skinamarink: a home video from 1995, at three in the morning, pushed until there is more grain than picture.
// The colours were measured in a still from the film: its black is (57, 37, 66), its brightest carpet (72, 130, 220).
FINISH[1] = FEW + `
uniform sampler2D light, shape, g1, g2, g3, g4;
vec3 See(vec2 p) {
  // Out of focus.
  vec2 s = 1.0 / vec2(1280.0, 720.0); vec3 c = vec3(0); float all = 0.0;
  for (int y = -2; y <= 2; y++) for (int x = -2; x <= 2; x++) { float w = exp(-float(x * x + y * y) * 0.34); c += min(texture(light, p + vec2(x, y) * s * 1.15).rgb, vec3(30.0)) * w; all += w; }
  return c / all;
}
/// Clumps, a little taller than wide, as on a tape that was copied too often. About -1 to 1.
float Grain(vec2 q, float seed) {
  float a = Noise(q * vec2(0.40, 0.27) + seed * 337.0), b = Noise(q * vec2(0.55, 0.36) + 91.0 + seed * 153.0), c = Noise(q * vec2(0.95, 0.70) + seed * 219.0);
  return (a * 0.9 + b * 0.8 + c * 0.45 - 1.075) * 1.5;
}
void main() {
  float tick = floor(time * 24.0), k = 720.0 / full.y, s1 = Hash(vec2(tick, 1.0)), s2 = Hash(vec2(tick, 2.0));
  vec2 q = at * full * k, wide = vec2(1280.0, 720.0) / vec2(full.x * k, 720.0);
  vec2 weave = (vec2(Noise(vec2(tick * 0.31, 1.0)), Noise(vec2(tick * 0.27, 5.0))) - 0.5) * vec2(0.0022, 0.0034) * (1.0 + 7.0 * state.z);
  vec2 p = at + weave, d = p - 0.5;
  p = 0.5 + d * (0.97 + 0.05 * dot(d, d));
  vec3 c = See(p) + texture(g1, p).rgb * 0.06 + texture(g2, p).rgb * 0.10 + texture(g3, p).rgb * 0.16 + texture(g4, p).rgb * 0.22;
  // The chip can only take so much. Whatever is bright burns out to white, and smears up and down.
  for (int i = -6; i <= 6; i++) { float w = exp(-abs(float(i)) * 0.42); c += texture(g1, p + vec2(0, float(i) * 0.012)).rgb * w * 0.10 + texture(g1, p + vec2(float(i) * 0.006, 0)).rgb * w * w * 0.05; }
  c *= 1.0 + 0.06 * (Noise(vec2(tick * 0.7, 3.0)) - 0.5) - 0.10 * step(0.988, Hash(vec2(tick, 8.0)));
  float g = Grey(c), most = max(c.r, max(c.g, c.b));
  vec3 hue = pow(c / max(most, 1e-4), vec3(0.4545)); hue = mix(hue, vec3(1), 0.04);
  float t = pow(1.0 - exp(-most * 2.6), 0.95), hot = smoothstep(1.1, 4.0, g);
  // Grain is thickest where it's nearly dark, and closes in when the thing is near.
  float n = Grain(q, s1), much = mix(1.0, 0.62, smoothstep(0.2, 0.9, t)) * (1.0 - 0.8 * hot);
  t = clamp(t + n * 0.085 * much * (0.35 + 1.5 * t) * (1.0 + 0.8 * state.y), 0.0, 1.0);
  // The black isn't black: wine red at the top and to the right, violet to the left and below.
  vec3 black = mix(vec3(0.205, 0.150, 0.290), vec3(0.262, 0.138, 0.232), smoothstep(0.25, 1.15, at.y * 0.55 + at.x * 0.55 + 0.35 * (Fbm(at * 2.2 + tick * 0.004) - 0.5)));
  vec3 bright = mix(hue * vec3(0.98, 0.98, 0.90), vec3(1.0, 1.0, 0.97), hot);
  vec3 film = mix(black * 0.90, bright, t);
  film *= 1.0 + n * 0.20 * much * (1.0 + 0.5 * state.y);
  film += vec3(Grain(q * 0.7, s2), Grain(q * 0.7 + 40.0, s2) * 0.6, Grain(q * 0.7 + 80.0, s2)) * 0.020 * much;
  // Sparks: single grains that got more light than the rest.
  vec2 cell = floor(q * vec2(0.52, 0.40)); vec2 off = fract(q * vec2(0.52, 0.40)) - 0.5; float spark = smoothstep(0.93, 1.0, Hash(cell + s1 * 311.0)) * exp(-dot(off, off) * 7.0) * Hash(cell + 7.0 + s2 * 97.0) * (0.45 + 0.9 * Noise(q * 0.02 + 9.0 + s2 * 5.0));
  film += spark * vec3(0.25, 0.20, 0.27) * much * (1.0 + 0.6 * state.y);
  // What's written is on the same tape: a little soft, a little smeared, and the grain goes over it.
  film = mix(film, vec3(0.045, 0.030, 0.055) * (1.0 + 0.8 * n), over);
  vec4 w = vec4(0); for (int i = -1; i <= 1; i++) w += texture(words, vec2(at.x + float(i) * 0.0007 - 0.0004 * n, 1.0 - at.y)) / 3.0;
  film = film * (1.0 - w.a) + w.rgb * (0.93 + 0.16 * n);
  // Blocks, a line where the tape is worn.
  film += (Hash(floor(q / 16.0) + floor(tick / 5.0)) - 0.5) * 0.010;
  float when = floor(tick / 9.0), line = step(0.86, Hash(vec2(when, 4.0))) * smoothstep(1.4, 0.0, abs(q.x - Hash(vec2(when, 6.0)) * full.x * k - 2.0 * Noise(vec2(q.y * 0.02, tick))));
  film += line * 0.06;
  vec2 v = at - 0.5; film *= 1.0 - smoothstep(0.20, 0.60, dot(v, v)) * 0.40;
  o = vec4(film, 1);
}`;
