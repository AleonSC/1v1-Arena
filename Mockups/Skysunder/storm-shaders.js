// What the storm look adds to shaders.js. Every effect is one flat card with a hard-edged shape worked out on it: no textures.
SHADERS.fxV = `uniform vec3 a, ux, uy; out vec2 q; void main() { q = vec2(gl_VertexID & 1, gl_VertexID >> 1) * 2. - 1.; gl_Position = vp * vec4(a + ux * q.x + uy * q.y, 1); }`;

// The same arena under a storm: other values for the sky's colours and the light, nothing else.
SHADERS.stormCommon = SHADERS.common
  .replace(/vec3 Dusk\(vec3 way\) \{[\s\S]*?\n\}/, `uniform vec4 blast; uniform vec3 blastTint; // where the energy is and how strong; its colour
vec3 Dusk(vec3 way) {
  vec3 c = lerp(vec3(.105, .082, .125), vec3(.022, .018, .040), smoothstep(-.05, .75, way.y));
  float near = saturate(dot(way, normalize(blast.xyz - eye)));
  return c + blastTint * blast.w * (pow(near, 5.) * .07 + pow(near, 40.) * .10);
}`)
  .replace(/const vec3 SUNLIGHT = [^;]+;/, 'const vec3 SUNLIGHT = vec3(.34, .28, .42);')
  .replace(/vec3 Around\(vec3 n\) \{[^}]+\}/, 'vec3 Around(vec3 n) { return lerp(vec3(.10, .06, .10), vec3(.20, .17, .27), n.y * .5 + .5); }');

SHADERS.stormSky = `in vec2 uv; out vec4 col; uniform mat3 look; uniform vec2 open;
void main() {
  vec3 way = normalize(look * vec3((uv * 2. - 1.) * open, 1.)), c = Dusk(way);
  vec2 f = way.xz / (abs(way.y) + .34); float t = sun.w;
  vec2 bend = vec2(Noise(f * 1.1 + t * .03), Noise(f * 1.1 + 9.)) * 1.3;
  float bank = Clouds(f * vec2(1.3, 2.) + bend + t * .05), wisp = Clouds(f * vec2(2.2, 5.) - bend * 1.6 + 4.);
  c *= .55 + 1.5 * smoothstep(.34, .72, bank);
  c += vec3(.075, .062, .092) * smoothstep(.52, .78, wisp) * smoothstep(.0, .3, way.y + .1);
  col = Out(c, 1.);
}`;

// The clean fighter, lit by what it is holding: a hard patch of that light on every side that faces it.
SHADERS.hero = SHADERS.clean.replace('uniform vec3 key, core;', 'uniform vec3 key, core, flare; uniform float white;')
  .replace('col = Out(lerp(c, Haze(c, world), .35), 1.);', `vec3 to = normalize(blast.xyz - world);
  c *= vec3(.74, .56, .76);
  float hit = Edge(dot(n, to), .30), wash = saturate(dot(n, to) * .5 + .5);
  c += Lin(flare) * (base * .9 + .10) * (hit * 1.5 + wash * .28) * blast.w;
  c = lerp(c, Lin(core) * 1.1, Edge(away + .30 * dot(n, to), .93) * blast.w);
  col = Out(lerp(c, vec3(1.), white), 1.);`);

const FX = `in vec2 q; out vec4 col; uniform vec3 hot, mid, low, halo; uniform vec4 k; uniform float seed, full, step12; // k: what each shape needs
const float PI = 3.14159265;
float Hard(float x, float w) { return smoothstep(-w, w, x); }
// How far inside a brush stroke bent round the middle: sharp at both ends, smooth on the inside, torn into feathers on the outside.
float Stroke(vec2 p, float r0, float at, float span, float thick, float teeth, float lean, float s) {
  float r = length(p), a = mod(atan(p.y, p.x) - at + PI, 2. * PI) - PI, u = a / span; if (abs(u) >= 1.) return -1.;
  float body = pow(1. - u * u, .8) * (1. - .45 * u), x = (u * .5 + .5) * teeth + (r - r0) / thick * lean, f = frac(x), h = Hash(vec2(floor(x), s));
  return min(r0 + thick * body * (.30 + (.25 + 1.5 * h) * f * f) - r, r - (r0 - thick * body * .46));
}
`;
const fx = body => FX + `void main() { float d = length(q), w = length(vec2(dFdx(q.x), dFdy(q.x))) * .8, t = sun.w; vec4 o = vec4(0); ${body} col = o * full; }`;

// A line round the body that hides what is behind it, so that it keeps its colour in front of all that light.
SHADERS.line = SHADERS.halo.replace('glow.a, 0.)', 'glow.a, glow.a)');

// Black ink, torn, with a line of heat along its inside. k: radius, where, half its angle, how thick
SHADERS.fxInk = fx(`
  float s = Stroke(q, k.x, k.y, k.z, k.w, 9., 1.1, seed), s2 = Stroke(q, k.x * .93, k.y + k.z * .35, k.z * .6, k.w * .45, 6., 1.4, seed + 3.);
  float in_ = max(s, s2), a = Hard(in_, w);
  float u = (mod(atan(q.y, q.x) - k.y + PI, 2. * PI) - PI) / k.z, lip = saturate(1. - abs(u)), edge = length(q) - (k.x - k.w * .42 * pow(saturate(1. - u * u), .8) * (1. - .45 * u));
  vec3 c = lerp(vec3(.030, .012, .030), low * .30, smoothstep(.10, 0., edge) * lip);
  o = vec4(c * a, a);`);
// A cut of light. k as above
SHADERS.fxCut = fx(`
  float a = mod(atan(q.y, q.x) - k.y + PI, 2. * PI) - PI, u = a / k.z, body = k.w * pow(saturate(1. - u * u), 1.2), off = abs(d - k.x - .25 * body);
  float core = Hard(body * .5 - off, w) * step(abs(u), 1.), rim = Hard(body - off, w) * step(abs(u), 1.), glow = exp(-max(off - body, 0.) * 26.) * saturate(1. - u * u) * .5;
  o = vec4(mid * glow + lerp(mid, hot, core) * rim, rim);`);
// The big ring: dabs of a dry brush, side by side. k: radius, where it is fullest, how far round, how wide
SHADERS.fxRing = fx(`
  float a = mod(atan(q.y, q.x) - k.y + PI, 2. * PI) - PI, round_ = smoothstep(k.z, k.z * .72, abs(a)), across = (d - k.x) / k.w;
  float n = a * 9. + seed, lump = .62 + .38 * Noise(vec2(n, seed)), x = abs(across) / lump, hair = Noise(vec2(a * 95., d * 5. + seed)), gap = smoothstep(.16, .42, Noise(vec2(a * 34. + seed, across * .7)));
  float band = Hard(1. - x - hair * .22, w / k.w) * lerp(.22, 1., gap), heat = smoothstep(.75, .1, x) * smoothstep(.35, .8, hair);
  vec3 c = lerp(low, mid, smoothstep(1., .35, x)); c = lerp(c, lerp(mid, hot, .45), heat * .7);
  float glow = exp(-abs(across) * 1.5) * .42;
  o = vec4(c * band * .92 + mid * glow, band * .72) * round_;`);
// Lightning that runs round in a circle; drawn anew twelve times a second. k: radius, how wild, how thick, how much of it is there
SHADERS.fxArc = fx(`
  const float N = 15.; float x = (atan(q.y, q.x) / (2. * PI) + .5) * N, i = floor(x), f = x - i, e = mod(i + 1., N), z = step12 + seed * 7.;
  float h0 = Hash(vec2(i, z)), h1 = Hash(vec2(e, z)), fine = abs(frac(x * 3.) - .5) * (Hash(vec2(floor(x * 3.), z)) - .5);
  float r = k.x + (lerp(h0, h1, f) - .5) * k.y + fine * k.y * .5, off = abs(d - r), on = step(Hash(vec2(i, floor(step12 / 3.) + seed)), k.w);
  float line = Hard(k.z * (.5 + .9 * abs(f - .5)) - off, w), light = line + .0045 / (off + .006) * .55 * smoothstep(1., .9, d);
  vec3 c = (mid * light + hot * line) * on, stars = vec3(0);
  for (float j = 0.; j < 2.; j++) { // stars where it turns
    float n = j < .5 ? i : e, h = j < .5 ? h0 : h1; if (Hash(vec2(n, z + 5.)) < .62) continue;
    float a = (n / N - .5) * 2. * PI, rr = k.x + (h - .5) * k.y; vec2 p = (q - vec2(cos(a), sin(a)) * rr) / (k.z * 13.); p = vec2(p.x + p.y * .4, p.y - p.x * .4);
    float star = Hard(.09 - abs(p.x) * abs(p.y) * 3. - .09 * dot(p, p), .03) * k.w; stars += (hot + mid) * star;
  }
  o = vec4(c + stars, line * on);`);
// The ball in the hands: blown out, licked by torn white fire, in a wide violet shine. k: its radius, how far the fire goes, spikes, turn
SHADERS.fxCore = fx(`
  float R = k.x, z = step12, a = atan(q.y, q.x);
  float fire = -1.;
  for (float j = 0.; j < 3.; j++) fire = max(fire, Stroke(q, R * (1.15 + .42 * j) * k.y, k.w + j * 2.3 + z * .21, 1.5 - .2 * j, R * (.46 - .09 * j), 7., 1.2, floor(z / 2.) + j * 5.));
  float n = 21., x = (a / (2. * PI) + .5) * n, i = floor(x), h = Hash(vec2(i, floor(z / 2.) + 3.)), side = abs(frac(x) - .5) * 2.;
  float long_ = R * (1. + k.z * pow(h, 2.) * 3.2), spike = h > .80 ? min((long_ - d) * .10, d * .3) - side * d * .15 : -1.; // few, and thin
  float ball = R * (1. + .05 * sin(a * 5. + z)) - d, in_ = max(max(ball, fire), spike);
  float body = Hard(in_, w), rim = Hard(in_ + R * .13, w * 2.);
  float out_ = max(d - R, 0.) / (1. - R), fade = smoothstep(1., .55, d);
  vec3 shine = halo * (exp(-out_ * 4.2) * .95 + exp(-out_ * 12.) * .5) + mid * exp(-out_ * 6.) * .22;
  vec3 c = lerp(lerp(halo, mid, .10), vec3(1.), body); c = lerp(c, lerp(hot, vec3(1.), .35), Hard(ball, w) * smoothstep(R * .25, 0., ball) * smoothstep(-.3, .9, q.x / d));
  o = vec4(lerp(shine * fade, c, rim), max(rim, .25 * exp(-out_ * 5.) * fade));`);
// A streak, thin at both ends, its head at +y. k.x: 1 is white inside
SHADERS.fxStreak = fx(`
  float y = q.y * .5 + .5, wide = pow(saturate(y * 1.05), 1.4) * pow(saturate((1. - y) * 9.), .6), s = wide - abs(q.x), a = Hard(s, max(w, .08));
  o = vec4(lerp(mid, hot, Hard(s - .45, .2) * k.x) * a, a * .8);`);
// The beam. y runs along it. k: length over width, how far it has got, how wide it is open
SHADERS.fxBeam = fx(`
  float along = (q.y * .5 + .5) * k.x, x = abs(q.x) / max(k.z, .01), side = q.x > 0. ? 1. : -1., run = along - t * 26.;
  float u = run * .42 + x * .8 + side * 3.3, f = frac(u), h = Hash(vec2(floor(u), side + seed)); // barbs, swept back
  float u2 = run * .85 + x * 1.3 + side * 7.1, f2 = frac(u2), h2 = Hash(vec2(floor(u2), side + 9.));
  float open = smoothstep(0., 1.2, along) * .5 + .5, ends = smoothstep(0., .6, k.x - along), e = .03 + w;
  float white = (.20 + .12 * h2 * (1. - f2)) * open, color = (.40 + .30 * h * (1. - f)) * open, dark = (.56 + .62 * h2 * (1. - f2) * (.4 + h)) * open;
  float A = Hard(dark - x, e), B = Hard(color - x, e), C = Hard(white - x, e), vein = smoothstep(.62, .70, Noise(vec2(q.x * 7. + seed, run * .35)));
  vec3 c = lerp(vec3(.04, .012, .04), lerp(mid, low, smoothstep(.35, .7, x)), B); c = lerp(c, hot, B * (1. - C) * vein); c = lerp(c, vec3(1.), C);
  float glow = exp(-max(x - color, 0.) * 3.2) * smoothstep(1., .8, abs(q.x)) * .5;
  o = vec4(c * A + lerp(mid, halo, .5) * glow * (1. - A * .6), A) * ends;`);
// Where it lands: a star of white, colour and ink. k: how far open
SHADERS.fxBurst = fx(`
  float a = atan(q.y, q.x), n = 23., x = (a / (2. * PI) + .5) * n, z = floor(step12 / 2.) + seed, side = abs(frac(x) - .5) * 2., h = Hash(vec2(floor(x), z));
  float base = k.x * (.30 + .70 * h * h), s = base * (1. - side * .85) - d, s1 = base * .78 * (1. - side * .9) - d, s2 = k.x * (.20 + .34 * h) * (1. - side * .5) - d;
  float A = Hard(s, w), B = Hard(s1, w), C = Hard(s2, w); vec3 c = lerp(lerp(vec3(.05, .012, .04), lerp(low, mid, h), B), vec3(1.), C);
  o = vec4(c * A + lerp(mid, halo, .35) * pow(saturate(1. - d), 2.) * .8, A);`);

// ---- the game's own glow, for the half that shows it as it is now (kinds 0, 1, 2 and 9 of SunderGlow.shader)
SHADERS.fxNow = `in vec2 q; out vec4 col; uniform vec3 tint; uniform float bright, seed, age, longer; uniform int kind;
void main() {
  vec2 p = q; float d = length(p), away = saturate(1. - d), t = sun.w, light, core = 0.;
  if (kind == 0) light = away * away * (.5 + .5 * away);
  else if (kind == 1) {
    float x = abs(p.x), run = Clouds(vec2(p.x * 1.6 + seed * 9., p.y * longer * .5 - t * 9.)), e = .78 + .22 * run;
    core = smoothstep(e * .46, e * .12, x); light = smoothstep(1., e * .45, x) * (.45 + .75 * run) + core * .5;
    float end = saturate((1. - abs(p.y)) * longer * 1.8); light *= end; core *= end;
  } else if (kind == 2) { float r = (d - .86) * lerp(11., 30., age); light = exp(-r * r) * saturate((1. - d) * 14.); }
  else { float star = saturate(1. - abs(p.x) * 22. * (abs(p.y) + .06)) * saturate(1. - abs(p.y)) + saturate(1. - abs(p.y) * 22. * (abs(p.x) + .06)) * saturate(1. - abs(p.x)); light = star * star + away * away * away * away * 1.5; }
  light *= bright; vec3 c = Lin(tint) * light * .6 + core * bright * .34; float top = max(c.r, max(c.g, c.b)); c /= 1. + top * .55;
  vec4 s = Out(c, 0.); s.rgb *= .45 + .55 * saturate(top); col = vec4(s.rgb, saturate(max(s.r, max(s.g, s.b)) * .7));
}`;

// k: bloom, vignette, saturation, contrast. hit: the one drawn frame as it goes off; split: red and blue pulled apart towards the edges
SHADERS.stormFinal = `#version 300 es
precision highp float; in vec2 uv; out vec4 col; uniform sampler2D tex, bloom; uniform float cut, hit, split; uniform vec4 now, clean; uniform vec3 ink;
void main() {
  bool is = uv.x >= cut; vec4 k = is ? clean : now; vec2 o = (uv - .5) * (is ? split : 0.);
  vec3 c = vec3(texture(tex, uv + o).r, texture(tex, uv).g, texture(tex, uv - o).b);
  c += texture(bloom, uv).rgb * k.x * (1. - clamp(c, 0., 1.) * .6);
  float grey = dot(c, vec3(.299, .587, .114)); c = mix(vec3(grey), c, k.z);
  vec3 s = clamp(c, 0., 1.); c = mix(c, s * s * (3. - 2. * s), k.w);
  vec2 v = uv - .5; c *= 1. - k.y * smoothstep(.12, .62, dot(v, v) * 1.3);
  if (is && hit > 0.) c = mix(c, mix(ink, vec3(1., .97, .95), smoothstep(.30, .36, grey)), hit);
  col = vec4(c, 1);
}`;
