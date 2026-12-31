// How it's drawn. Look() is Assets/Resources/Grit.cginc written out again, so that everything looks the way it does in the game. The rest is only for the film.
'use strict';
const LAMPS = 14, SHADES = 4;
const HEAD = `#version 300 es
precision highp float; precision highp int; precision highp sampler2DArrayShadow;
`;
const CORNERS = `
layout(location=0) in vec3 aAt; layout(location=1) in vec3 aNormal; layout(location=2) in vec4 aColour; layout(location=3) in vec2 aKind;
layout(location=4) in vec4 n0; layout(location=5) in vec4 n1; layout(location=6) in vec4 n2;
layout(location=7) in vec4 p0; layout(location=8) in vec4 p1; layout(location=9) in vec4 p2;
layout(location=10) in vec4 iTint; layout(location=11) in vec4 iFx;
`;
const FULL = HEAD + `out vec2 uv; void main() { vec2 p = vec2(gl_VertexID & 1, gl_VertexID >> 1) * 2.0; uv = p; gl_Position = vec4(p * 2.0 - 1.0, 0.0, 1.0); }`;

// ---------------------------------------------------------------- lamps, shared by what's solid and by the air
const LIGHT = `
uniform vec4 lAt[${LAMPS}], lWay[${LAMPS}], lColour[${LAMPS}], lMore[${LAMPS}]; uniform int lamps; uniform mat4 lSee[${SHADES}]; uniform sampler2DArrayShadow shade;
float cone(int i, vec3 way) { return lMore[i].z < 0.5 ? 1.0 : pow(smoothstep(lWay[i].w, lColour[i].w, dot(-way, lWay[i].xyz)), 1.4); }
float falls(int i, float d) { float x = d / lAt[i].w; x = clamp(1.0 - x * x * x * x, 0.0, 1.0); return x * x / (d * d + 0.06); }
`;

const SHADOW_V = HEAD + CORNERS + `uniform mat4 see; void main() { vec4 a = vec4(aAt, 1.0); gl_Position = see * vec4(dot(n0, a), dot(n1, a), dot(n2, a), 1.0); }`;
const SHADOW_F = HEAD + `void main() {}`;

const SOLID_V = HEAD + CORNERS + `
uniform mat4 see, was; out vec3 world, normal, local, flatNormal; out vec4 colour, now, then; flat out vec4 tint, fx; out vec2 kind;
void main() {
  vec4 a = vec4(aAt, 1.0); world = vec3(dot(n0, a), dot(n1, a), dot(n2, a));
  vec3 x = vec3(n0.x, n1.x, n2.x), y = vec3(n0.y, n1.y, n2.y), z = vec3(n0.z, n1.z, n2.z);
  vec3 nn = cross(y, z) * aNormal.x + cross(z, x) * aNormal.y + cross(x, y) * aNormal.z; normal = nn * sign(dot(cross(x, y), z));
  local = aAt * vec3(length(x), length(y), length(z)) + iFx.w * vec3(7.3, 3.1, 5.7); flatNormal = aNormal;
  colour = vec4(pow(aColour.rgb, vec3(2.2)), aColour.a); kind = aKind; tint = vec4(pow(iTint.rgb, vec3(2.2)), iTint.a); fx = iFx;
  now = see * vec4(world, 1.0); then = was * vec4(dot(p0, a), dot(p1, a), dot(p2, a), 1.0); gl_Position = now;
}`;

const SOLID_F = HEAD + LIGHT + `
uniform sampler2D grit; uniform vec3 eye, fog, sky, below, moon; uniform float thick, wet;
in vec3 world, normal, local, flatNormal; in vec4 colour, now, then; flat in vec4 tint, fx; in vec2 kind;
layout(location=0) out vec4 o; layout(location=1) out vec2 moves;
#define C(r, g, b) pow(vec3(r, g, b), vec3(2.2))
vec4 noise(vec3 p, vec3 n) { vec3 w = n * n; w *= w; w /= w.x + w.y + w.z + 1e-4; return texture(grit, p.zy) * w.x + texture(grit, p.xz) * w.y + texture(grit, p.xy) * w.z; }
struct Skin { vec3 albedo, glow; float smooth_, metal, height, shine; };
Skin look() {
  vec3 p = local, n = normalize(flatNormal); vec4 a = noise(p * 1.3, n), b = noise(p * 0.21 + 0.37, n); int k = int(kind.x + 0.5);
  Skin s; s.albedo = colour.rgb * mix(vec3(1.0), tint.rgb, colour.a); s.smooth_ = 0.25; s.metal = 0.0; s.shine = 0.4; s.height = a.r * 0.004; s.glow = vec3(0.0);
  if (k == 0) s.albedo *= 0.8 + 0.4 * a.r;
  else if (k == 1) { float weave = noise(p * 6.0, n).a; s.albedo *= 0.78 + 0.3 * weave + 0.24 * (a.r - 0.5); s.albedo = mix(s.albedo, s.albedo * C(0.5, 0.42, 0.33), 0.85 * smoothstep(0.42, 0.72, a.g)); s.smooth_ = 0.08; s.shine = 0.1; s.height = weave * 0.0015 + a.g * 0.03; }
  else if (k == 2) { float vein = 1.0 - smoothstep(0.02, 0.14, a.b); s.albedo *= 0.62 + 0.75 * a.g; s.albedo = mix(s.albedo, s.albedo * C(0.55, 0.35, 0.5), vein * 0.6); s.smooth_ = 0.3 + 0.2 * a.r; s.shine = 0.35; s.height = a.g * 0.014 + a.r * 0.004; }
  else if (k == 3) { s.albedo *= 0.45 + a.g; float pool = n.y > 0.97 ? 1.0 : 0.0; s.smooth_ = 0.82; s.shine = mix(1.0, 0.35, pool); s.height = (a.g * 0.03 + a.r * 0.008) * mix(1.0, 0.12, pool); }
  else if (k == 4) { s.albedo *= 0.7 + 0.6 * a.a; s.metal = 0.75; s.smooth_ = 0.42 + 0.25 * a.r; s.height = a.a * 0.001; s.shine = 0.8; }
  else if (k == 5) { float rust = smoothstep(0.53, 0.62, a.g * 0.55 + b.g * 0.35 + a.r * 0.15); vec3 iron = mix(C(0.24, 0.1, 0.05), C(0.42, 0.2, 0.09), a.r); s.albedo = mix(s.albedo * (0.82 + 0.3 * a.r), iron, rust); s.smooth_ = mix(0.58, 0.12, rust); s.shine = mix(0.9, 0.05, rust); s.height = rust * -0.002 + a.r * 0.002 * rust; }
  else if (k == 6) { s.albedo *= 0.5 + 0.9 * a.a; s.albedo *= 0.85 + 0.35 * a.g; s.smooth_ = 0.14; s.shine = 0.15; s.height = a.a * 0.012; }
  else if (k == 7 || k == 14) {
    float streak = texture(grit, vec2((p.x + p.z) * 0.45, p.y * 0.05)).g * (1.0 - abs(n.y)), crack = 1.0 - smoothstep(0.0, 0.06, b.b);
    s.albedo *= 0.72 + 0.3 * a.r + 0.3 * b.g; s.albedo *= 1.0 - 0.38 * smoothstep(0.5, 0.78, streak); s.albedo *= 1.0 - 0.6 * crack * (k == 7 ? 1.0 : 0.3);
    s.smooth_ = 0.1 + 0.15 * smoothstep(0.5, 0.75, streak); s.shine = 0.15; s.height = a.r * 0.006 - crack * 0.02;
    if (k == 14 && abs(n.y) < 0.5) { // brick
      vec2 q = vec2(abs(n.x) > 0.5 ? p.z : p.x, p.y) / vec2(0.23, 0.077); float row = floor(q.y); q.x += 0.5 * mod(row, 2.0); vec2 f = fract(q), w = fwidth(q);
      vec2 e = smoothstep(vec2(0.0), vec2(0.035, 0.1) + w, f) * smoothstep(vec2(0.0), vec2(0.035, 0.1) + w, 1.0 - f); float joint = mix(1.0 - e.x * e.y, 0.22, clamp(max(w.x, w.y) * 1.2, 0.0, 1.0));
      float own = fract(sin(dot(floor(q), vec2(12.99, 78.23))) * 43758.5); s.albedo *= mix(1.0, 0.65 + 0.7 * own, 1.0 - clamp(w.y, 0.0, 1.0)); s.albedo = mix(s.albedo, C(0.33, 0.31, 0.29) * (0.6 + 0.6 * a.r), joint * 0.8); s.height -= joint * 0.008;
    }
  }
  else if (k == 8) {
    float crack = 1.0 - smoothstep(0.0, 0.05, b.b + (a.r - 0.5) * 0.1), g = texture(grit, p.xz * 0.085 + 0.2).g, pool = smoothstep(0.55 - wet, 0.6 - wet, g + (a.r - 0.5) * 0.04), damp = smoothstep(0.42 - wet * 2.0, 0.6 - wet, g), grain = texture(grit, p.xz * 5.0).r;
    s.albedo *= 0.55 + 0.9 * grain; s.albedo *= (0.8 + 0.4 * b.r) * (1.0 - 0.65 * crack); s.albedo *= 1.0 - 0.45 * damp - 0.3 * pool;
    s.smooth_ = mix(mix(0.22, 0.6, damp), 0.92, pool); s.shine = mix(mix(0.2, 0.7, damp), 1.6, pool); s.height = mix(grain * 0.006 - crack * 0.012, 0.0, pool);
  }
  else if (k == 9) {
    float grass = smoothstep(0.4, 0.6, b.g * 0.7 + a.g * 0.35); vec3 dirt = C(0.2, 0.16, 0.12) * (0.55 + 0.9 * a.r); float blades = texture(grit, p.xz * 4.3).r * 0.6 + texture(grit, p.zx * vec2(1.9, 7.0) + p.y).a * 0.4;
    s.albedo = mix(dirt, s.albedo * (0.3 + 1.4 * blades), grass); float mud = smoothstep(0.5, 0.68, texture(grit, p.zx * 0.17 + 0.6).g) * (1.0 - grass);
    s.smooth_ = 0.06 + 0.42 * mud; s.shine = 0.1 + 0.6 * mud; s.height = (mix(a.r, blades, grass) * 0.013 + a.g * 0.05) * (1.0 - 0.8 * mud);
  }
  else if (k == 10) { float crack = 1.0 - smoothstep(0.0, 0.03, a.b); s.albedo += crack * 0.12; s.smooth_ = 0.94; s.shine = 1.6; s.height = 0.0; }
  else if (k == 13) { s.albedo *= 0.7 + 0.6 * a.r; s.smooth_ = 0.12; s.shine = 0.1; s.height = 0.0; }
  s.glow = s.albedo * kind.y * (k == 13 ? 0.0 : 1.0);
  float soaked = a.g + 0.35 * b.g + (a.r - 0.5) * 0.2, blood = smoothstep(0.0, 0.1, fx.z) * smoothstep(1.16 - 0.65 * fx.z, 1.3 - 0.65 * fx.z, soaked);
  s.albedo = mix(s.albedo, C(0.17, 0.012, 0.01) * (0.6 + 0.8 * a.r), blood * 0.9); s.smooth_ = mix(s.smooth_, 0.62, blood); s.shine = mix(s.shine, 0.5, blood); s.glow *= 1.0 - blood;
  return s;
}
vec3 bump(vec3 at, vec3 n, float h) {
  vec3 dx = dFdx(at), dy = dFdy(at), r1 = cross(dy, n), r2 = cross(n, dx); float det = dot(dx, r1), fade = clamp(1.4 - length(fwidth(at)) * 14.0, 0.0, 1.0);
  return normalize(abs(det) * n - (det < 0.0 ? -1.0 : 1.0) * (dFdx(h) * r1 + dFdy(h) * r2) * fade + n * 1e-9);
}
void main() {
  float there = 1.0 - fx.y; if (there < 0.999 && there < fract(52.9829189 * fract(dot(gl_FragCoord.xy, vec2(0.06711056, 0.00583715)))) * 0.98 + 0.01) discard; // not all of it can be made out yet
  moves = (now.xy / now.w - then.xy / then.w) * 0.5; vec3 to = eye - world; float far = length(to); vec3 v = to / far; float clear = exp(-thick * thick * far * far);
  if (kind.x > 10.5 && kind.x < 12.5) { vec3 lit = colour.rgb * mix(vec3(1.0), tint.rgb, colour.a) * max(kind.y, 1.0); if (kind.x < 11.5) lit = mix(fog, lit * 2.0, sqrt(clear)); else lit = lit * sky * 14.0; o = vec4(lit, 1.0); return; }
  Skin s = look(); vec3 g = normalize(normal); if (!gl_FrontFacing) g = -g; vec3 n = bump(world, g, s.height);
  vec3 spec = mix(vec3(0.04), s.albedo, s.metal), diff = s.albedo * (1.0 - s.metal) * 0.96; float rough = max((1.0 - s.smooth_) * (1.0 - s.smooth_), 0.012), nv = abs(dot(n, v)) + 1e-4;
  float up = reflect(-v, n).y, grazing = pow(1.0 - clamp(dot(n, v), 0.0, 1.0), 4.0);
  vec3 seen = mix(mix(sky * 1.3, fog * 1.1, clamp(1.0 - abs(up) * 5.0, 0.0, 1.0)), below, clamp(-up * 4.0, 0.0, 1.0)) * s.shine * (1.0 - 0.6 * rough);
  vec3 c = diff * mix(below, sky, n.y * 0.5 + 0.5) + seen * mix(spec, vec3(max(s.smooth_, 0.04)), grazing) + s.glow;
  for (int i = 0; i <= lamps; i++) {
    vec3 l, power;
    if (i == lamps) { l = normalize(vec3(-0.45, 0.8, -0.35)); power = moon; if (moon.b < 0.001) break; }
    else {
      vec3 d = lAt[i].xyz - world; float r = length(d); if (r > lAt[i].w) continue; l = d / r; float k = cone(i, l) * falls(i, r); if (k < 0.0002 || dot(g, l) < -0.15 && dot(n, l) <= 0.0) continue;
      if (lMore[i].y > -0.5) {
        vec4 q = lSee[int(lMore[i].y)] * vec4(world + g * (0.02 + 0.004 * r), 1.0); vec3 w = q.xyz / q.w * 0.5 + 0.5; float lit = 0.0, e = 1.3 / 1024.0;
        for (int j = 0; j < 5; j++) { vec2 at = j == 0 ? vec2(0.0) : vec2(j < 3 ? -1.0 : 1.0, (j & 1) == 0 ? -1.0 : 1.0) * e; lit += texture(shade, vec4(w.xy + at, lMore[i].y, w.z - 0.0004)); }
        k *= lit * 0.2; if (k < 0.0002) continue;
      }
      power = lColour[i].rgb * k;
    }
    float nl = clamp(dot(n, l), 0.0, 1.0); vec3 h = normalize(l + v); float nh = clamp(dot(n, h), 0.0, 1.0), lh = clamp(dot(l, h), 0.0, 1.0), a2 = rough * rough, dd = nh * nh * (a2 - 1.0) + 1.0;
    float shine = a2 / (dd * dd) * 0.25 / max(mix(2.0 * nl * nv, nl + nv, rough) * 0.5, 0.02) * 0.5; vec3 fr = spec + (1.0 - spec) * pow(1.0 - lh, 5.0);
    float wrap = (kind.x > 1.5 && kind.x < 2.5) ? clamp((dot(n, l) + 0.25) / 1.25, 0.0, 1.0) * 0.25 : 0.0; // light bleeds through skin
    c += power * (diff * nl + diff * vec3(1.0, 0.45, 0.35) * wrap + min(fr * shine, vec3(12.0)) * nl);
  }
  if (kind.x < 3.5) { float edge = 1.0 - clamp(dot(n, v), 0.0, 1.0); c += edge * edge * edge * (0.35 + 0.65 * clamp(n.y + 0.3, 0.0, 1.0)) * sky * 0.8; }
  o = vec4(mix(fog, min(c, vec3(9.0)), clear * there), 1.0);
}`;

const SKY_F = HEAD + `
uniform vec3 right, up, ahead, right0, up0, ahead0, fog, sky; uniform vec4 lens; uniform float night, t; uniform sampler2D grit; in vec2 uv; layout(location=0) out vec4 o; layout(location=1) out vec2 moves;
void main() {
  vec2 q = uv * 2.0 - 1.0; vec3 d = normalize(ahead + right * q.x * lens.x + up * q.y * lens.y); vec3 w = vec3(dot(d, right0), dot(d, up0), dot(d, ahead0)); moves = (q - w.xy / max(w.z, 0.01) / lens.zw) * 0.5;
  float h = max(d.y, 0.0); vec2 at = d.xz / (h + 0.12); float cloud = texture(grit, at * 0.045 + t * 0.0006).g * 0.65 + texture(grit, at * 0.12 - t * 0.0009).g * 0.35;
  vec3 c = mix(sky * vec3(2.6, 2.0, 1.7), sky * 1.1, sqrt(h)) * (0.55 + 1.2 * smoothstep(0.35, 0.75, cloud)); o = vec4(mix(fog, c, night), 1.0);
}`;

// ---------------------------------------------------------------- light in the air: along the line of sight, closer steps near the lamp
const AIR_F = HEAD + LIGHT + `
uniform sampler2D depth, grit; uniform vec3 eye, right, up, ahead; uniform vec4 lens; uniform vec2 near; uniform float t, dust, thick, seed; in vec2 uv; out vec4 o;
float hash(vec2 p) { return fract(52.9829189 * fract(dot(p, vec2(0.06711056, 0.00583715)))); }
void main() {
  vec2 q = uv * 2.0 - 1.0; vec3 ray = ahead + right * q.x * lens.x + up * q.y * lens.y; float len = length(ray); vec3 d = ray / len;
  float z = texture(depth, uv).r * 2.0 - 1.0, end = min(2.0 * near.x * near.y / (near.y + near.x - z * (near.y - near.x)) * len, 90.0); vec3 sum = vec3(0.0);
  for (int i = 0; i < lamps; i++) {
    float air = lMore[i].x; if (air <= 0.0) continue;
    vec3 c = lAt[i].xyz - eye; float mid = dot(c, d), off = sqrt(max(dot(c, c) - mid * mid, 0.0004)), R = lAt[i].w; if (off > R) continue; float half_ = sqrt(R * R - off * off), a = max(mid - half_, 0.0), b = min(mid + half_, end); if (b <= a) continue;
    float ta = atan((a - mid) / off), tb = atan((b - mid) / off), j = hash(gl_FragCoord.xy + float(i) * 17.3 + seed * 5.588); const float N = 18.0;
    for (float k = 0.0; k < N; k++) {
      float th = mix(ta, tb, (k + j) / N), s = off * tan(th); vec3 at = eye + d * (mid + s), l = lAt[i].xyz - at; float r = length(l); l /= r; float x = r / R; x = clamp(1.0 - x * x * x * x, 0.0, 1.0);
      float w = cone(i, l) * x * x; if (w < 0.001) continue;
      if (lMore[i].y > -0.5) { vec4 v = lSee[int(lMore[i].y)] * vec4(at, 1.0); vec3 m = v.xyz / v.w * 0.5 + 0.5; w *= texture(shade, vec4(m.xy, lMore[i].y, m.z - 0.0005)); if (w < 0.001) continue; }
      float mist = texture(grit, at.xz * 0.055 + vec2(t * 0.011, at.y * 0.06)).g * 0.65 + texture(grit, at.xz * 0.16 + vec2(at.y * 0.13, -t * 0.02)).g * 0.5; mist = 0.25 + 1.5 * smoothstep(0.3, 0.85, mist) + 0.7 * exp(-at.y * 1.6);
      float g = 0.55, face = dot(l, -d), phase = 0.35 + (1.0 - g * g) / pow(1.0 + g * g - 2.0 * g * face, 1.5) * 0.3; float far = mid + s;
      sum += lColour[i].rgb * air * w * mist * phase * (tb - ta) / (N * off) * exp(-thick * thick * far * far * 0.6);
    }
  }
  o = vec4(min(sum * dust * 0.011, vec3(6.0)), 1.0);
}`;
const SOFTEN_F = HEAD + `uniform sampler2D air, depth; uniform vec2 step_, near; in vec2 uv; out vec4 o;
float far(vec2 p) { float z = texture(depth, p).r * 2.0 - 1.0; return 2.0 * near.x * near.y / (near.y + near.x - z * (near.y - near.x)); }
void main() { float me = far(uv), all = 0.0; vec3 c = vec3(0.0); for (float i = -4.0; i <= 4.0; i++) { vec2 p = uv + step_ * i; float w = exp(-i * i * 0.09) / (1.0 + 6.0 * abs(far(p) - me) / me); c += texture(air, p).rgb * w; all += w; } o = vec4(c / all, 1.0); }`;
const ADD_F = HEAD + `uniform sampler2D a; in vec2 uv; out vec4 o; void main() { o = vec4(texture(a, uv).rgb, 0.0); }`;

// ---------------------------------------------------------------- Haze.shader: glow 1, smoke 2, flame 4, muzzle flash 5
const CARD_V = HEAD + `
layout(location=0) in vec4 a; layout(location=1) in vec4 b; layout(location=2) in vec4 c; uniform mat4 see; uniform vec3 eye, up, ahead; out vec2 at; out vec4 colour; flat out vec4 more; out float far;
void main() { // a: where, mode. b: wide, high, seed, soft. c: colour
  vec2 q = vec2(gl_VertexID & 1, gl_VertexID >> 1) * 2.0 - 1.0; at = q; vec3 away = normalize(a.xyz - eye); bool flame = a.w > 3.5 && a.w < 4.5; vec3 u = flame ? vec3(0, 1, 0) : up, r = normalize(cross(u, away)); if (!flame) u = cross(away, r);
  float s = flame ? 0.0 : sin(b.z * 6.2832), k = flame ? 1.0 : cos(b.z * 6.2832); vec2 p = vec2(q.x * k - q.y * s, q.x * s + q.y * k) * 0.5 * b.xy; vec3 w = a.xyz + r * p.x + u * p.y;
  colour = c; more = vec4(a.w, b.z, b.w, 0.0); far = dot(w - eye, ahead); gl_Position = see * vec4(w, 1.0); }`;
const CARD_F = HEAD + `
uniform sampler2D depth, grit; uniform vec2 near, size; uniform float t, thick; uniform vec3 fog; in vec2 at; in vec4 colour; flat in vec4 more; in float far; out vec4 o;
void main() {
  float mode = more.x, seed = more.y, a = colour.a, inside = clamp(1.0 - dot(at, at), 0.0, 1.0), cover = 0.0; vec2 uv = at * 0.5 + 0.5; vec3 c = colour.rgb;
  if (mode < 1.5) { a *= inside * inside * inside; }
  else if (mode < 2.5) { float n = texture(grit, uv * 0.45 + seed * 7.0 + t * 0.0075).g; a *= smoothstep(0.0, 0.9, inside * (0.35 + 1.5 * n) - 0.25 * (1.0 - inside)); c *= 0.7 + 0.6 * n; cover = 1.0; }
  else if (mode < 4.5) { float n = texture(grit, vec2(at.x * 0.22 + seed, uv.y * 0.28 - t * 0.75)).g, m = texture(grit, vec2(at.x * 0.5 - seed, uv.y * 0.5 - t * 1.3)).r, body = (1.0 - abs(at.x) * (0.95 + uv.y)) * (1.0 - uv.y) * clamp(uv.y * 9.0, 0.0, 1.0), heat = clamp(body * 1.7 + (n - 0.5) * 1.5 * uv.y + (m - 0.5) * 0.7 - 0.12, 0.0, 1.0); c *= mix(vec3(0.9, 0.16, 0.02), vec3(1.1, 0.75, 0.28), heat * heat) * (0.6 + heat) * 2.2; a *= smoothstep(0.02, 0.3, heat); }
  else { float an = atan(at.y, at.x), r = length(at), spikes = 0.42 + 0.4 * pow(abs(cos(an * 2.5 + seed * 9.0)), 5.0) + 0.18 * cos(an * 7.0 + seed * 31.0), flare = clamp(1.0 - r / max(spikes, 0.1), 0.0, 1.0); c *= mix(vec3(1.0, 0.42, 0.1), vec3(1.0, 0.95, 0.8), clamp(flare * 1.8, 0.0, 1.0)) * 3.0; a *= clamp(flare * 2.2, 0.0, 1.0); }
  float z = texture(depth, gl_FragCoord.xy / size).r * 2.0 - 1.0, behind = 2.0 * near.x * near.y / (near.y + near.x - z * (near.y - near.x)); a *= clamp((behind - far) / max(more.z, 0.001), 0.0, 1.0); if (mode > 1.5) a *= clamp((far - 0.5) * 1.2, 0.0, 1.0); a = clamp(a, 0.0, 1.0);
  float clear = exp(-thick * thick * far * far); clear = mix(sqrt(clear), clear, cover); o = vec4(mix(fog * a * cover, c * a, clear), a * cover);
}`;

// ---------------------------------------------------------------- the camera
const TILE_F = HEAD + `uniform sampler2D a; uniform vec2 dir; uniform int n; in vec2 uv; out vec4 o; void main() { vec2 best = vec2(0.0); float m = -1.0; for (int i = 0; i < n; i++) { vec2 v = texture(a, uv + dir * (float(i) - float(n - 1) * 0.5)).xy; float l = dot(v, v); if (l > m) { m = l; best = v; } } o = vec4(best, 0.0, 1.0); }`;
const SMEAR_F = HEAD + `uniform sampler2D a, moves, tiles, depth; uniform vec2 size, near; in vec2 uv; out vec4 o;
float far(vec2 p) { float z = texture(depth, p).r * 2.0 - 1.0; return 2.0 * near.x * near.y / (near.y + near.x - z * (near.y - near.x)); }
void main() {
  vec4 me = texture(a, uv); vec2 big = texture(tiles, uv).xy; float pix = length(big * size); if (pix < 0.7) { o = me; return; } big *= min(1.0, 70.0 / pix);
  float j = fract(52.9829189 * fract(dot(gl_FragCoord.xy, vec2(0.06711056, 0.00583715)))) - 0.5, z0 = far(uv), own = length(texture(moves, uv).xy * size); vec3 sum = me.rgb; float all = 1.0; const float N = 16.0;
  for (float i = 0.0; i < N; i++) { float k = (i + 0.5 + j) / N - 0.5; vec2 p = uv + big * k; float z = far(p), v = length(texture(moves, p).xy * size), d = abs(k) * length(big * size); float front = clamp(1.0 - (z - z0) / (0.03 * z0), 0.0, 1.0), back = clamp(1.0 - (z0 - z) / (0.03 * z0), 0.0, 1.0);
    float w = front * smoothstep(d * 0.9 - 1.0, d + 1.0, v * 0.55) + back * smoothstep(d * 0.9 - 1.0, d + 1.0, own * 0.55); w = min(w, 1.0); sum += texture(a, p).rgb * w; all += w; }
  o = vec4(sum / all, 1.0);
}`;
const FOCUS_F = HEAD + `uniform sampler2D a, depth; uniform vec2 size, near; uniform float focus, blur; in vec2 uv; out vec4 o;
float soft(vec2 p) { float z = texture(depth, p).r * 2.0 - 1.0; z = 2.0 * near.x * near.y / (near.y + near.x - z * (near.y - near.x)); return clamp((1.0 - focus / z), -1.2, 1.0) * blur * size.y * 0.013; }
void main() {
  float me = soft(uv); vec3 c = texture(a, uv).rgb; float all = 1.0, big = blur * size.y * 0.0145; float j = fract(52.9829189 * fract(dot(gl_FragCoord.xy, vec2(0.06711056, 0.00583715)))) * 6.283;
  for (float i = 0.0; i < 36.0; i++) { float r = sqrt((i + 0.5) / 36.0) * big, th = i * 2.39996 + j; vec2 p = uv + vec2(cos(th), sin(th)) * r / size; float s = soft(p), reach = s > me ? min(abs(s), abs(me) * 1.5 + 0.5) : abs(s); float w = smoothstep(r - 1.5, r + 0.5, reach) / max(1.0, reach * reach * 0.02 + 0.6); c += min(texture(a, p).rgb, vec3(14.0)) * w; all += w; }
  o = vec4(c / all, 1.0);
}`;
const DOWN_F = HEAD + `uniform sampler2D a; uniform vec2 px; uniform float first; in vec2 uv; out vec4 o; vec3 g(float x, float y) { vec3 c = texture(a, uv + px * vec2(x, y)).rgb; return first > 0.5 ? c / (1.0 + max(c.r, max(c.g, c.b)) * 0.25) : c; }
void main() { o = vec4((g(0.0, 0.0) * 4.0 + g(-1.0, -1.0) + g(1.0, -1.0) + g(-1.0, 1.0) + g(1.0, 1.0) + (g(-2.0, 0.0) + g(2.0, 0.0) + g(0.0, 2.0) + g(0.0, -2.0)) * 0.5) / 10.0, 1.0); }`;
const UP_F = HEAD + `uniform sampler2D a; uniform vec2 px; uniform float k; in vec2 uv; out vec4 o; void main() { vec3 c = vec3(0.0); for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) c += texture(a, uv + px * vec2(x, y)).rgb * float((2 - abs(x)) * (2 - abs(y))); o = vec4(c / 16.0 * k, 1.0); }`;
const LAST_F = HEAD + `uniform sampler2D a, bloom; uniform vec2 size; uniform float t, bright, black, grain, fringe; in vec2 uv; out vec4 o;
vec3 aces(vec3 x) { return clamp(x * (2.51 * x + 0.03) / (x * (2.43 * x + 0.59) + 0.14), 0.0, 1.0); }
float hash(vec3 p) { p = fract(p * vec3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return fract((p.x + p.y) * p.z); }
void main() {
  vec2 q = uv - 0.5; float r = dot(q, q); vec2 off = q * r * fringe; vec3 c = vec3(texture(a, uv - off).r, texture(a, uv).g, texture(a, uv + off).b), b = texture(bloom, uv).rgb; c = c * 0.93 + b * 0.085; c *= bright * (1.0 - black);
  c *= 1.0 - smoothstep(0.12, 0.62, r * 1.25) * 0.75; c = aces(c * 1.05); float l = dot(c, vec3(0.3, 0.59, 0.11)); c = mix(vec3(l), c, 0.92); c = mix(c * vec3(0.93, 1.0, 1.07), c * vec3(1.04, 1.0, 0.95), smoothstep(0.05, 0.6, l)); c = pow(max(c, 0.0), vec3(1.0 / 2.2)); c = c * (0.96 + 0.04 * c);
  float n = hash(vec3(gl_FragCoord.xy * 720.0 / size.y, floor(t * 24.0))) - 0.5; c += n * grain * (0.35 + 0.65 * smoothstep(0.0, 0.25, l)) * (1.0 - 0.6 * l); o = vec4(c, 1.0);
}`;

// ---------------------------------------------------------------- the title
const TITLE_F = HEAD + `
uniform sampler2D word, second, splat, grit; uniform vec2 size; uniform float t, a, b, end; uniform vec4 drips[24]; uniform vec4 sparks[40]; in vec2 uv; out vec4 o;
// word and second: r the letters, g the same blurred a little, b blurred a lot. a, b: seconds since ZOMBIE and SURVIVAL landed.
vec3 get(sampler2D s, vec2 p, vec2 box) { vec2 q = p / box + 0.5; return any(greaterThan(abs(q - 0.5), vec2(0.5))) ? vec3(0.0) : texture(s, vec2(q.x, q.y)).rgb; }
float fbm(vec2 p) { return texture(grit, p).g * 0.55 + texture(grit, p * 2.3 + 0.3).g * 0.3 + texture(grit, p * 5.1).g * 0.15; }
void main() {
  vec2 p = (uv - 0.5) * vec2(size.x / size.y, 1.0); float two = clamp(b / 0.09, 0.0, 1.0); two = b < 0.0 ? 0.0 : 1.0 - (1.0 - two) * (1.0 - two);
  // Both blows shake it.
  float hit = max(exp(-max(a, 0.0) * 8.0) * step(0.0, a), 0.75 * exp(-max(b, 0.0) * 9.0) * step(0.0, b)); vec2 shake = hit * 0.017 * vec2(sin(t * 91.0), cos(t * 77.0)); float push = 1.0 + 0.012 * max(a, 0.0); p = (p + shake) / push;
  float flick = a > 0.42 && a < 0.5 ? 0.35 : a > 0.58 && a < 0.62 ? 0.6 : 0.94 + 0.06 * texture(grit, vec2(t * 0.9, 0.3)).r; if (a > 0.7) flick = max(flick, 0.93);
  vec2 mid = vec2(0.0, mix(0.02, 0.105, two)); vec2 box = vec2(1.5, 0.75); vec3 c = vec3(0.0);
  // Smoke with something red burning behind it.
  float lit = smoothstep(-0.03, 0.0, a), smoke = fbm(p * 0.22 + vec2(t * 0.012, -t * 0.018)), wisps = fbm(p * vec2(0.5, 0.35) + vec2(-t * 0.02, -t * 0.035) + smoke * 0.25);
  float glow = exp(-dot((p - mid) * vec2(1.0, 1.7), (p - mid) * vec2(1.0, 1.7)) * 3.2); c += vec3(0.40, 0.022, 0.012) * glow * (0.15 + 1.7 * smoothstep(0.35, 0.75, wisps)) * lit * (0.55 + 0.45 * flick) * (1.0 - 0.25 * two) * (0.45 + 0.55 * exp(-max(a, 0.0) * 1.2));
  // Dust thrown out by the blow.
  if (a > 0.0) { float r = length((p - mid) * vec2(0.8, 1.5)), ring = 1.35 * (1.0 - exp(-a * 3.0)); c += vec3(0.5, 0.09, 0.05) * exp(-pow((r - ring) * 4.5, 2.0)) * smoothstep(0.3, 0.8, wisps) * exp(-a * 2.4) * 0.9; }
  // Blood on the wall behind.
  float s = a > 0.0 ? texture(splat, p / vec2(1.7778, 1.0) + 0.5).r * step(length((p - mid) * vec2(0.65, 1.0)), 0.18 + a * 9.0) : 0.0; c = mix(c, vec3(0.16, 0.006, 0.004) * (0.25 + 0.75 * glow) * flick, s * 0.85);

  // ZOMBIE: comes from right in front of the lens and hits. Smeared on the way.
  float come = clamp((a + 0.15) / 0.15, 0.0, 1.0), scale = mix(3.4, 1.0, pow(come, 0.7)); scale += 0.05 * exp(-max(a, 0.0) * 11.0) * cos(max(a, 0.0) * 42.0) * step(0.0, a); float blur = a < 0.0 ? 0.5 : 0.10 * exp(-a * 22.0);
  vec2 z = p - mid; vec3 m = vec3(0.0); const float N = 9.0; if (a > -0.15) for (float i = 0.0; i < N; i++) { float k = scale * (1.0 + blur * ((i + fract(52.9829189 * fract(dot(gl_FragCoord.xy, vec2(0.06711056, 0.00583715))))) / N)); m += get(word, z / k, box); if (blur < 0.002) { m *= N; break; } } m /= N;
  vec2 g = z / scale; float eat = texture(grit, g * 0.55 + 0.1).g * 0.62 + texture(grit, g * 1.9).g * 0.26 + texture(grit, g * 3.0).r * 0.12, worn = smoothstep(0.30, 0.42, m.g * 0.62 + eat * 0.55 - 0.18), body = m.r * mix(worn, 1.0, clamp(blur * 6.0, 0.0, 1.0)); float cracks = smoothstep(0.0, 0.035, texture(grit, g * 0.9 + 0.55).b); 
  float run = 0.0, wetEdge = 0.0; if (a > 0.1) for (int i = 0; i < 24; i++) { vec4 d = drips[i]; float long_ = d.z * (1.0 - exp(-max(a - 0.1 - d.w * 0.7, 0.0) * 1.1)); if (long_ < 0.003) continue; vec2 q = g - d.xy; float w = 0.0052 * (0.7 + d.w * 0.6) * mix(1.5, 0.75, clamp(-q.y / long_, 0.0, 1.0)), y = clamp(q.y, -long_, 0.012); float e = length(q - vec2(0.0, y)) - w - 0.0030 * exp(-pow((q.y + long_) * 140.0, 2.0)); run = max(run, smoothstep(0.0015, -0.0015, e)); if (e < 0.0) wetEdge = max(wetEdge, smoothstep(-0.0015, -0.0045, e)); }
  vec2 e = vec2(0.0035, 0.0); vec3 n = normalize(vec3(get(word, g - e.xy, box).g - get(word, g + e.xy, box).g, get(word, g - e.yx, box).g - get(word, g + e.yx, box).g, 0.22) + vec3(texture(grit, g * 1.9 + 0.012).g - texture(grit, g * 1.9 - 0.012).g, texture(grit, g * 1.9 + vec2(-0.012, 0.012)).g - texture(grit, g * 1.9 + vec2(0.012, -0.012)).g, 0.0) * 0.55);
  vec3 L = normalize(vec3(-0.45, 0.75, 0.6)); float dif = max(dot(n, L), 0.0), spe = pow(max(dot(n, normalize(L + vec3(0, 0, 1))), 0.0), 26.0), bleed = smoothstep(0.06, -0.20, g.y + (eat - 0.5) * 0.24);
  vec3 face = mix(vec3(0.62, 0.50, 0.38), vec3(0.42, 0.012, 0.008), clamp(bleed + 0.42 * smoothstep(0.45, 0.62, eat), 0.0, 1.0)) * (0.10 + 1.15 * dif) * (0.6 + 0.6 * eat) * mix(0.3, 1.0, cracks) + spe * mix(vec3(0.28), vec3(0.9, 0.3, 0.25), bleed); face *= flick; face += (a < 0.0 ? vec3(0.55, 0.03, 0.015) : vec3(4.0, 1.1, 0.5) * exp(-a * 14.0));
  c *= 1.0 - 0.75 * get(word, (z + vec2(-0.012, 0.018)) / scale, box).b * lit; c += vec3(0.9, 0.05, 0.02) * m.b * (1.0 - m.r) * 0.10 * lit * flick;
  c = mix(c, vec3(0.30, 0.006, 0.004) * (0.55 + 0.45 * wetEdge) * flick + vec3(0.35, 0.10, 0.08) * wetEdge * 0.25, run); c = mix(c, face, body * smoothstep(0.0, 0.5, come));

  // SURVIVAL: shot into place under it, and still hot.
  if (b >= 0.0) {
    vec2 sm = p - vec2(0.0, -0.30), sb = vec2(1.5, 0.28); float bang = 1.0 + 0.10 * exp(-b * 24.0); vec3 k = get(second, sm / bang, sb); float hot = exp(-b * 2.1), rough = texture(grit, sm * 3.0).r, wear = smoothstep(0.24, 0.36, k.g * 0.6 + texture(grit, sm * 2.6 + 0.7).g * 0.5 - 0.16);
    vec3 sn = normalize(vec3(get(second, sm - e.xy, sb).g - get(second, sm + e.xy, sb).g, get(second, sm - e.yx, sb).g - get(second, sm + e.yx, sb).g, 0.30)); float sd = max(dot(sn, L), 0.0); vec3 steel = vec3(0.62, 0.58, 0.52) * (0.12 + 1.15 * sd) * (0.55 + 0.7 * rough) + 0.3 * pow(max(dot(sn, normalize(L + vec3(0, 0, 1))), 0.0), 22.0);
    vec3 fire = mix(vec3(1.6, 0.16, 0.02), vec3(3.4, 1.9, 0.8), smoothstep(0.45, 0.95, hot + (rough - 0.5) * 0.3)) * smoothstep(0.04, 0.5, hot + (rough - 0.5) * 0.12); c = mix(c, steel * (1.0 - smoothstep(0.1, 0.6, hot)) * flick + fire, k.r * wear); c += vec3(1.0, 0.28, 0.06) * k.b * (1.0 - k.r) * hot * 0.55;
    vec2 f = sm * vec2(0.62, 1.15); float an = atan(f.y, f.x), r = length(f), spikes = 0.26 + 0.75 * pow(abs(cos(an * 2.5 + 0.7)), 14.0) + 0.34 * pow(abs(cos(an * 4.5 + 2.0)), 22.0), flare = clamp(1.0 - r / max(spikes * (0.75 + b * 5.0), 0.05), 0.0, 1.0); c += mix(vec3(1.0, 0.36, 0.08), vec3(1.0, 0.92, 0.75), clamp(flare * 1.6, 0.0, 1.0)) * flare * flare * 5.0 * exp(-b * 20.0);
    for (int i = 0; i < 40; i++) { vec4 q = sparks[i]; if (q.w <= 0.0) continue; vec2 d = p - q.xy; float l = exp(-dot(d, d) * 90000.0 / (q.z * q.z)); c += vec3(3.0, 1.1, 0.25) * l * q.w; }
  }
  c += vec3(1.0, 0.45, 0.3) * 0.8 * exp(-max(a, 0.0) * 19.0) * step(0.0, a) * (0.25 + glow); o = vec4(c * (1.0 - smoothstep(end - 1.5, end - 0.5, t)), 1.0);
}`;
if (typeof module !== 'undefined') module.exports = {};
