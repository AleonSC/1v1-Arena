// The shaders. COMMON, SKY, ROCK, WATER, BODY and GLOW are the game's own (Assets/Resources/Skysunder), moved over to WebGL line by line.
// CLEAN, INK, HALO and FLAME are what this mockup adds.
const SHADERS = {};

SHADERS.common = `#version 300 es
precision highp float; precision highp int;
#define saturate(x) clamp(x, 0., 1.)
#define lerp mix
#define frac fract
uniform vec3 eye; uniform mat4 vp;
uniform vec4 sun;                 // which way, and the time
uniform vec4 column[14];
uniform vec4 lampAt[2]; uniform vec4 lamp[2];

vec3 Lin(vec3 c) { return c * (c * (c * .305306011 + .682171111) + .012522878); }
vec4 Out(vec3 c, float a) { c = clamp(c, 0., 8.); return vec4(max(1.055 * pow(c, vec3(.416666667)) - .055, 0.), a); }
float Hash(vec2 p) { p = frac(p * vec2(.1031, .1030) + vec2(.071, .113)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x * 7.31); }
float Noise(vec2 p) { vec2 i = floor(p), f = p - i; f = f * f * (3. - 2. * f);
  return lerp(lerp(Hash(i), Hash(i + vec2(1, 0)), f.x), lerp(Hash(i + vec2(0, 1)), Hash(i + vec2(1, 1)), f.x), f.y); }
float Clouds(vec2 p) { return Noise(p) * .5 + Noise(p * 2.13 + 7.1) * .27 + Noise(p * 4.31 + 3.7) * .15 + Noise(p * 8.9) * .08; }

vec3 Dusk(vec3 way) {
  float up = way.y, s = saturate(dot(normalize(vec3(way.x, .02, way.z)), normalize(vec3(sun.x, .02, sun.z))) * .5 + .5);
  vec3 far = lerp(vec3(.075, .15, .24), vec3(.86, .29, .13), pow(s, 2.6));
  vec3 mid = lerp(vec3(.055, .085, .20), vec3(.42, .13, .22), s * s);
  vec3 c = lerp(far, mid, smoothstep(0., .26, up));
  c = lerp(c, vec3(.012, .018, .062), smoothstep(.12, .85, up));
  float near = saturate(dot(way, sun.xyz));
  return c + vec3(1., .46, .18) * (pow(near, 9.) * .10 + pow(near, 60.) * .22 + pow(near, 900.) * .5);
}
float Sunlit(vec3 p) {
  vec3 d = sun.xyz; float a = max(dot(d.xz, d.xz), 1e-4), lit = 1.;
  for (int i = 0; i < 14; i++) {
    vec4 c = column[i]; vec2 o = p.xz - c.xy; float t = -dot(o, d.xz) / a;
    if (t < .4 || p.y + d.y * t > c.w) continue;
    lit *= smoothstep(-.25, .25, length(o + d.xz * t) - c.z * .94);
  }
  return lit;
}
vec3 Lamps(vec3 p, vec3 n) {
  vec3 c = vec3(0);
  for (int i = 0; i < 2; i++) {
    vec3 to = lampAt[i].xyz - p; float far = length(to), k = saturate(1. - far * lampAt[i].w);
    c += lamp[i].rgb * (k * k * (.35 + .65 * saturate(dot(n, to / max(far, 1e-3)))));
  }
  return c;
}
vec3 Around(vec3 n) { return lerp(vec3(.20, .13, .17), vec3(.20, .25, .44), n.y * .5 + .5) * 1.15; }
const vec3 SUNLIGHT = vec3(2.5, 1.32, .68);
vec3 Haze(vec3 c, vec3 p) {
  vec3 way = p - eye; float far = length(way); way /= max(far, 1e-3);
  return lerp(c, Dusk(vec3(way.x, max(way.y, 0.) * .5, way.z)), 1. - exp(-far * .0042 * lerp(1.25, .45, saturate(p.y / 60.))));
}
`;

SHADERS.full = `out vec2 uv; void main() { uv = vec2(gl_VertexID & 1, gl_VertexID >> 1) * 2.; gl_Position = vec4(uv * 2. - 1., .99999, 1); }`;

SHADERS.sky = `in vec2 uv; out vec4 col; uniform mat3 look; uniform vec2 open;
void main() {
  vec3 way = normalize(look * vec3((uv * 2. - 1.) * open, 1.)), c = Dusk(way);
  float up = max(way.y, .001);
  vec2 at = way.xz / (1. + up) * 90., cell = floor(at);
  float one = Hash(cell), far = length(at - cell - .25 - .5 * vec2(Hash(cell + 17.), Hash(cell + 43.)));
  c += step(.86, one) * saturate(1. - far * (5. + 40. * (1. - one))) * smoothstep(.18, .6, up) * (.6 + .4 * sin(sun.w * (1. + one * 3.) + one * 80.)) * vec3(.8, .9, 1.1);
  vec3 moon = normalize(vec3(-sun.x * .8 + .35, .42, -sun.z * .8)), side = normalize(cross(vec3(0, 1, 0), moon));
  vec2 m = vec2(dot(way, side), dot(way, cross(moon, side))) / .055;
  float disc = dot(way, moon) > 0. ? smoothstep(1.02, .98, length(m)) : 0., bright = smoothstep(.93, 1.03, length(m - vec2(.42, -.2)));
  c = lerp(c, c + vec3(.03, .035, .05) + bright * vec3(1., .94, .82) * 1.1, disc);
  vec2 flat_ = way.xz / (up + .16);
  float bank = Clouds(vec2(flat_.x * .55 + sun.w * .006, flat_.y * 1.5)), thick = smoothstep(.50, .78, bank) * smoothstep(.015, .14, up) * smoothstep(1., .45, up);
  float thin = Clouds(vec2(flat_.x * .55 + .05 * sun.x, flat_.y * 1.5 + .09 * sun.z) + .03), s = pow(saturate(dot(way, sun.xyz) * .5 + .5), 3.);
  c = lerp(c, lerp(vec3(.055, .05, .11), vec3(1.25, .42, .24), s * (.35 + .65 * saturate((bank - thin) * 9. + .5))), thick * .85);
  c += vec3(3., 1.9, .9) * smoothstep(.99935, .99965, dot(way, sun.xyz)) * (1. - thick);
  col = Out(c, 1.);
}`;

SHADERS.rockV = `layout(location=0) in vec3 p; layout(location=1) in vec3 nIn; layout(location=3) in vec4 cIn; uniform float step_;
out vec3 world, normal; out vec4 color;
void main() { world = p * step_; normal = nIn; color = vec4(Lin(cIn.rgb), cIn.a); gl_Position = vp * vec4(world, 1); }`;
SHADERS.rock = `in vec3 world, normal; in vec4 color; out vec4 col;
void main() {
  vec3 n = normalize(normal), view = normalize(eye - world);
  vec2 across = abs(n.y) > .6 ? world.xz : vec2(dot(world.xz, vec2(-n.z, n.x)), world.y);
  float grain = Clouds(across * vec2(2.1, .55)) * .7 + Noise(across * 9.) * .3;
  vec3 stone = color.rgb * (.62 + .76 * grain);
  float wet = saturate(color.a + .5 * smoothstep(1.1, .1, world.y));
  stone *= lerp(1., .55, smoothstep(.9, 0., world.y));
  float s = saturate(dot(n, sun.xyz)), lit = s > 0. ? Sunlit(world + n * .05) : 0.;
  vec3 c = stone * (SUNLIGHT * 1.25 * s * lit + Around(n) + Lamps(world, n) * 1.2);
  c += SUNLIGHT * lit * pow(saturate(dot(n, normalize(view + sun.xyz))), 40.) * wet * .35 * grain;
  c += Dusk(reflect(-view, n)) * pow(1. - saturate(dot(n, view)), 4.) * wet * .35;
  col = Out(Haze(c, world), 1.);
}`;

SHADERS.waterV = `out vec3 world; void main() { vec2 q = vec2(gl_VertexID & 1, gl_VertexID >> 1) * 2. - 1.; world = vec3(q.x * 600., 0, q.y * 600.); gl_Position = vp * vec4(world, 1); }`;
SHADERS.water = `in vec3 world; out vec4 col; uniform vec4 wake[2];
vec2 Slope(vec2 p) {
  const float e = .12; float t = sun.w; vec2 a = p * .55 + vec2(t * .22, t * .13), b = p * 1.7 + vec2(-t * .31, t * .24);
  float h = Noise(a) + .35 * Noise(b);
  return vec2(Noise(a + vec2(e, 0)) + .35 * Noise(b + vec2(e * 3., 0)) - h, Noise(a + vec2(0, e)) + .35 * Noise(b + vec2(0, e * 3.)) - h) / e;
}
vec2 Rings(vec2 p, vec4 w, out float foam) {
  vec2 d = p - w.xy; float far = length(d), low = saturate(1. - w.z / 7.) * w.w, reach = low * exp(-far * .2) * saturate(far * .7), wave = sin(far * 3.1 - sun.w * 13.);
  foam = low * smoothstep(.55, 1., wave) * exp(-far * .42) * saturate(far - .4) * smoothstep(.35, .75, Noise(p * 3.3 + sun.w));
  return d / max(far, .05) * cos(far * 3.1 - sun.w * 13.) * reach * .55;
}
void main() {
  vec3 to = world - eye; float far = length(to); vec3 way = to / far; float f0, f1;
  vec2 slope = Slope(world.xz) * .055 / (1. + far * .012) + Rings(world.xz, wake[0], f0) + Rings(world.xz, wake[1], f1);
  vec3 n = normalize(vec3(-slope.x, 1, -slope.y)), back = reflect(way, n);
  back.y = abs(back.y) + .004;
  vec3 mirror = Dusk(normalize(back)); float a = max(dot(back.xz, back.xz), 1e-5), best = 1e4;
  for (int k = 0; k < 14; k++) {
    vec4 c = column[k]; vec2 o = world.xz - c.xy; float b = dot(o, back.xz), d = b * b - a * (dot(o, o) - c.z * c.z * .86);
    if (d < 0.) continue;
    float t = (-b - sqrt(d)) / a; if (t < 0. || t > best) continue;
    if (back.y * t > c.w * .93) continue;
    best = t; vec2 side = normalize(o + back.xz * t);
    vec3 stone = vec3(.055, .045, .062) * (SUNLIGHT * saturate(dot(side, sun.xz)) * 1.2 + .55);
    mirror = lerp(stone, Dusk(normalize(vec3(back.x, .01, back.z))), 1. - exp(-(t + far) * .005));
  }
  for (int l = 0; l < 2; l++) {
    vec3 q = lampAt[l].xyz - world; float gap = length(q), k = saturate(1. - gap * lampAt[l].w);
    mirror += lamp[l].rgb * (pow(saturate(dot(back, q / max(gap, 1e-3))), 60.) * 1.6 + .05) * k;
  }
  float fresnel = .05 + .95 * pow(1. - saturate(dot(-way, n)), 4.), lit = Sunlit(world);
  vec3 deep = vec3(.012, .035, .05) + vec3(.05, .10, .10) * lit * .5, c = lerp(deep, mirror, saturate(fresnel + .18));
  c += SUNLIGHT * pow(saturate(dot(back, sun.xyz)), 420.) * 3. * lit;
  c = lerp(c, vec3(.55, .50, .55), saturate(f0 + f1) * .75);
  col = Out(Haze(c, world), 1.);
}`;

// ---------------------------------------------------------------- the fighters as they are now

SHADERS.bodyV = `layout(location=0) in vec3 p; layout(location=1) in vec3 nIn; layout(location=2) in vec3 oIn; layout(location=3) in vec4 cIn;
uniform mat4 joint; uniform float step_; uniform vec2 px; uniform vec2 wide; // px: a pixel on the screen; wide: of the ink, in pixels and at most in metres
out vec3 world, local, normal; out vec4 color; out float lit;
void main() {
  local = p * step_; world = (joint * vec4(local, 1)).xyz; normal = mat3(joint) * nIn; color = cIn; lit = Sunlit(world);
  gl_Position = vp * vec4(world, 1);
  if (wide.x > 0.) {
    vec3 away = mat3(joint) * oIn;
    float far = gl_Position.w, metres = min(wide.x * px.y * far, wide.y);
    gl_Position = vp * vec4(world + away * metres, 1);
  }
}`;
const PAINTS = `uniform vec4 paint[4]; uniform vec4 shine, veins, edge; in vec3 world, local, normal; in vec4 color; in float lit; out vec4 col;
vec3 Paint() { int slot = int(clamp(color.r * 4., 0., 3.9)); return Lin(paint[slot].rgb); }
`;
SHADERS.body = PAINTS + `
vec3 Spot(vec3 c) { c = frac(c * vec3(.1031, .1130, .0973)); c += dot(c, c.yxz + 33.33); return frac((c.xxy + c.yxx) * c.zyx); }
float Crack(vec3 p) {
  vec3 cell = floor(p), f = p - cell, near = vec3(0); float best = 8.;
  for (int z = -1; z <= 1; z++) for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { vec3 g = vec3(x, y, z), r = g + Spot(cell + g) - f; float d = dot(r, r); if (d < best) { best = d; near = r; } }
  float e = 8.;
  for (int z = -1; z <= 1; z++) for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { vec3 g = vec3(x, y, z), r = g + Spot(cell + g) - f, apart = r - near; float d = dot(apart, apart); if (d > 1e-4) e = min(e, dot((near + r) * .5, apart / sqrt(d))); }
  return e;
}
void main() {
  vec3 pt = Paint(); float shade = color.g * 2., polish = color.a, glow = color.b;
  vec3 n = normalize(normal) * (gl_FrontFacing ? 1. : -1.), view = normalize(eye - world);
  float vein = 0., soot = 1., many = saturate(glow / .5) * (glow < .65 ? 1. : 0.) * veins.x;
  if (many > .01) {
    vec3 p = local * veins.z;
    if (veins.w > .5) p += .28 * sin(p.yzx * 1.9 + sun.w * vec3(.7, .9, .6));
    float e = Crack(p), wide = veins.y * (.45 + .55 * many), soft = max(fwidth(e), .004);
    vein = 1. - smoothstep(wide - soft, wide + soft, e);
    soot = lerp(1., saturate(e / (wide * 3.5)), .55 * many);
    float beat = veins.w > .5 ? .45 + .55 * pow(.5 + .5 * sin(dot(local, vec3(3, 9, 4)) - sun.w * 3.1), 2.) : .72 + .28 * sin(dot(local, vec3(5, 4, 6)) + sun.w * 2.3);
    vein *= beat * many;
  }
  vec3 base = pt * shade * soot; float s = dot(n, sun.xyz), step_ = smoothstep(-.06, .16, s) * .62 + saturate(s) * .5;
  vec3 light = SUNLIGHT * step_ * lit + Around(n) + Lamps(world, n);
  light /= 1. + .4 * max(0., max(light.r, max(light.g, light.b)) - .7);
  vec3 half_ = normalize(view + sun.xyz); float spec = pow(saturate(dot(n, half_)), exp2(2. + polish * 8.)) * polish * polish * (2. + polish * 5.);
  float away = 1. - saturate(dot(n, view)), rim = pow(away, 3.2);
  vec3 c = base * light;
  c += spec * SUNLIGHT * lit * lerp(vec3(.35), base, .5);
  c += Dusk(reflect(-view, n)) * polish * polish * (.07 + .6 * rim) * lerp(vec3(1), base * 2., .4) * shade;
  c += Lin(edge.rgb) * edge.a * rim * (.35 + .65 * saturate(n.y * .6 + .5)) * min(shade, 1.);
  vec3 hot = Lin(shine.rgb); c += hot * shine.a * vein;
  c = lerp(c, hot * (.9 + shine.a * .75) + .12 * shine.a, saturate((glow - .62) / .36));
  col = Out(Haze(c, world), 1.);
}`;

// ---------------------------------------------------------------- the clean ones

// Flat paint in two tones with a hard edge between them. The key light goes along with the eye, so a fighter reads the same from every side;
// the real sun only draws a bright edge.
SHADERS.clean = PAINTS + `uniform vec3 key, core;
float Edge(float x, float at) { float w = max(fwidth(x), .004); return smoothstep(at - w, at + w, x); }
vec3 Shadow(vec3 c) { // darker, richer, and a little towards the violet of the sky
  float grey = dot(c, vec3(.3, .55, .15)); return max(lerp(vec3(grey), c, 1.18), 0.) * vec3(.50, .40, .56) + vec3(.004, .003, .012);
}
void main() {
  vec3 pt = Paint(); float shade = color.g * 2., polish = color.a, glow = color.b;
  vec3 n = normalize(normal) * (gl_FrontFacing ? 1. : -1.), view = normalize(eye - world);
  if (glow > .62) { // fire, eyes, lamps: brightest in the middle
    float up = saturate(dot(n, view)); vec3 c = lerp(Lin(shine.rgb) * (shade > 1.1 ? 1.25 : shade < .95 ? .8 : 1.), Lin(core), Edge(up, .62) * (shade > .95 ? 1. : .25));
    col = Out(c * 1.12, 1.); return;
  }
  if (color.g < .09) { col = Out(pt * .07 + vec3(.004, .002, .006), 1.); return; } // a pen stroke
  float open = saturate((shade - .55) / .45), tint = max(shade / max(open * .45 + .55, .01), 1.);
  vec3 base = pt * min(tint, 1.6);
  float s = dot(n, key);
  float on = Edge(s, .17), high = Edge(s, .80) * (.35 + .65 * polish);
  vec3 c = lerp(Shadow(base), base, on);
  c = lerp(c, base * 1.16 + .035, high * .55);
  c *= lerp(.86, 1., smoothstep(-.7, .5, s)) * lerp(.72, 1., open); // the least bit of roundness, and darker where things meet
  float gleam = Edge(dot(n, normalize(view + key)), lerp(.999, .974, polish)) * step(.5, polish) * on;
  c = lerp(c, base * .55 + .62, gleam * polish * .8);
  float away = 1. - saturate(dot(n, view)), rim = Edge(away + .16 * dot(n, sun.xyz) + .06 * n.y, .82) * Edge(dot(n, sun.xyz) * .5 + dot(n, normalize(cross(view, vec3(0, 1, 0)))) * .5 + .22 * n.y, .05);
  c = lerp(c, lerp(Lin(edge.rgb), base, .3), rim * .75 * (.45 + .55 * edge.a));
  col = Out(lerp(c, Haze(c, world), .35), 1.);
}`;
SHADERS.ink = PAINTS + `void main() { vec3 c = Paint(); col = Out(color.b > .62 ? Lin(shine.rgb) * vec3(.42, .22, .2) : c * .06 + vec3(.004, .002, .006), 1.); }`;
SHADERS.halo = PAINTS + `uniform vec4 glow; void main() { col = vec4(Out(Lin(glow.rgb), 0.).rgb * glow.a, 0.); }`;

// ---------------------------------------------------------------- light and fire. A quad from a to b, wide to either side; or round a point

SHADERS.glowV = `uniform vec3 a, b; uniform float wide; uniform mat3 look; uniform int round_; out vec2 q;
void main() {
  q = vec2(gl_VertexID & 1, gl_VertexID >> 1) * 2. - 1.; vec3 p;
  if (round_ > 0) p = a + (look[0] * q.x + look[1] * q.y) * wide;
  else { p = mix(a, b, q.y * .5 + .5); p += normalize(cross(normalize(b - a), eye - p)) * q.x * wide; }
  gl_Position = vp * vec4(p, 1);
}`;
SHADERS.glow = `in vec2 q; out vec4 col; uniform vec4 tint; uniform float kind, seed;
void main() {
  float d = length(q), away = saturate(1. - d), light, t = sun.w;
  if (kind < .5) light = away * away * (.5 + .5 * away);
  else if (kind < 4.5) {
    float y = q.y * .5 + .5, lick = Clouds(vec2(q.x * 2.2 + seed * 13., y * 2.4 - t * 3.4)), tall = Noise(vec2(q.x * 5. + seed * 7., t * 5.));
    float wide = (.30 + .62 * sqrt(saturate(y * 3.2))) * (1. - pow(saturate(y), 1.5) * (.62 + .35 * tall)), x = abs(q.x) + (lick - .5) * .42 * y, inside = saturate(x / max(wide, .02));
    light = smoothstep(1., .72, inside) * pow(inside, 2.2) * smoothstep(0., .10, y) * smoothstep(1., .7, y) * (.55 + .9 * lick);
  } else {
    float y = q.y * .5 + .5, wide = .34 + .42 * sin(saturate(y) * 3.), x = q.x / max(wide, .05), turn = asin(clamp(x, -1., 1.));
    float band = sin(turn * 2. + y * 13. - t * 6.5 + seed * 6.), other = sin(-turn * 3. + y * 9. - t * 4.2);
    light = (smoothstep(.86, 1., band) + .55 * smoothstep(.9, 1., other)) * step(abs(x), 1.) + .5 * smoothstep(.8, .98, abs(x)) * step(abs(x), 1.);
    light *= smoothstep(0., .16, y) * smoothstep(1., .55, y);
  }
  light *= tint.a; vec3 c = Lin(tint.rgb) * light * .6; float top = max(c.r, max(c.g, c.b)); c /= 1. + top * .55;
  vec4 s = Out(c, 0.); s.rgb *= .45 + .55 * saturate(top);
  col = vec4(s.rgb, saturate(max(s.r, max(s.g, s.b)) * .7));
}`;
// One drawn tongue of fire: a clean outline, three flat colours. age: 0 to 1
SHADERS.flame = `in vec2 q; out vec4 col; uniform vec3 hot, mid, low; uniform float seed, age, solid;
float Tongue(vec2 p, float s, float t) { // how far inside its outline
  float y = p.y, sway = (Noise(vec2(y * 1.9 - t * 2.3, s * 17.)) - .5) * 1.5 * y + sin(s * 40.) * .5 * y * y;
  return pow(saturate(y * 1.25), .8) * pow(saturate(1. - y), 1.05) * 1.35 - abs(p.x + sway);
}
void main() {
  float y = q.y * .5 + .5, t = sun.w, side = sin(seed * 91.) > 0. ? 1. : -1.;
  float in_ = max(Tongue(vec2(q.x * 1.25, y), seed, t), Tongue(vec2(q.x * 1.9 + side * .62, y * 1.55 - .12), seed + .37, t) * .8);
  in_ -= .30 * smoothstep(.42, .95, Noise(vec2(q.x * 2.6 + seed * 9., y * 3.2 - t * 3.6))) * (.35 + y) + age * age * .42;
  float e = max(fwidth(in_), .012), a = smoothstep(0., e, in_);
  vec3 c = lerp(low, mid, smoothstep(.07 - e, .07 + e, in_)); c = lerp(c, hot, smoothstep(.22 - e, .22 + e, in_) * .85);
  float strong = solid * a * smoothstep(.02, .42, y);
  col = vec4(c * strong, strong * .92);
}`;

// ---------------------------------------------------------------- after it is drawn: as ArenaPost.shader, without grain and shafts

SHADERS.copyV = `#version 300 es
precision highp float; out vec2 uv; void main() { uv = vec2(gl_VertexID & 1, gl_VertexID >> 1) * 2.; gl_Position = vec4(uv * 2. - 1., 0, 1); }`;
const BOX = `#version 300 es
precision highp float; in vec2 uv; out vec4 col; uniform sampler2D tex; uniform vec2 texel; uniform float cut, r, gain;
vec3 Box() { vec2 d = texel * r; return (texture(tex, uv + vec2(-d.x, -d.y)).rgb + texture(tex, uv + vec2(d.x, -d.y)).rgb + texture(tex, uv + vec2(-d.x, d.y)).rgb + texture(tex, uv + d).rgb) * .25; }
`;
SHADERS.bright = BOX + `void main() { vec3 c = Box(); float p = max(c.r, max(c.g, c.b)); col = vec4(c * clamp((p - cut) / max(1. - cut, .001), 0., 1.), 1); }`;
SHADERS.box = BOX + `void main() { col = vec4(Box() * gain, 1); }`;
SHADERS.final = `#version 300 es
precision highp float; in vec2 uv; out vec4 col; uniform sampler2D tex, bloom; uniform float cut; uniform vec4 now, clean; // bloom, vignette, saturation, contrast
void main() {
  vec4 k = uv.x < cut ? now : clean; vec3 c = texture(tex, uv).rgb;
  c += texture(bloom, uv).rgb * k.x * (1. - clamp(c, 0., 1.) * .6);
  float grey = dot(c, vec3(.299, .587, .114)); c = mix(vec3(grey), c, k.z);
  vec3 s = clamp(c, 0., 1.); c = mix(c, s * s * (3. - 2. * s), k.w);
  vec2 v = uv - .5; c *= 1. - k.y * smoothstep(.12, .62, dot(v, v) * 1.3);
  col = vec4(c, 1);
}`;
