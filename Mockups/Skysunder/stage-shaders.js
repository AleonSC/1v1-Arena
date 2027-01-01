// What the stages add to storm-shaders.js: the void behind everything, and stone, bone and crystal drawn with ink in it.
SHADERS.voidCommon = SHADERS.stormCommon + `
uniform vec3 deep, cloud, edge, keyTint, shade, hot, mid, low; // the stage's colours
uniform vec4 land, lightAt; uniform float seed, far; uniform int kind;                           // the great thing in its sky: which way, how big; which one
const float PI = 3.14159265;
float Hard(float x, float w) { return smoothstep(-w, w, x); }
float H3(vec3 p) { p = frac(p * .1031); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z); }
float N3(vec3 p) { vec3 i = floor(p), f = p - i; f = f * f * (3. - 2. * f); vec2 e = vec2(0, 1);
  return lerp(lerp(lerp(H3(i), H3(i + e.yxx), f.x), lerp(H3(i + e.xyx), H3(i + e.yyx), f.x), f.y), lerp(lerp(H3(i + e.xxy), H3(i + e.yxy), f.x), lerp(H3(i + e.xyy), H3(i + e.yyy), f.x), f.y), f.z); }
float F3(vec3 p) { return N3(p) * .5 + N3(p * 2.1 + 5.) * .27 + N3(p * 4.3 + 9.) * .15 + N3(p * 9.1 + 2.) * .08; }
`;

SHADERS.voidSky = `in vec2 uv; out vec4 col; uniform mat3 look; uniform vec2 open;
// The cloud of the void: flat washes with torn edges, and a line of light where one lies over the next.
vec3 Nebula(vec3 w) {
  float t = sun.w * .006; vec3 tilt = normalize(vec3(.35 * sin(seed * 2.1 + 1.5), .8, .5 * cos(seed * 1.7))); float band = 1. - abs(dot(w, tilt)) * 1.25;
  vec3 q = w * 2.1 + vec3(t, 0, t * .6) + seed * 7.3, bend = vec3(N3(q * 1.3), N3(q * 1.3 + 7.), N3(q * 1.3 + 13.)) - .5;
  float n = F3(q * vec3(1., 1.9, 1.) + bend * 2.2) + band * .30 - .13, hair = (N3(w * vec3(26., 90., 26.)) - .5) * .05; n += hair;
  float px = .006; vec3 c = deep;
  c = lerp(c, lerp(deep, cloud, .45), Hard(n - .42, px)); c = lerp(c, cloud, Hard(n - .55, px)); c = lerp(c, lerp(cloud, edge, .55), Hard(n - .655, px));
  float lip = Hard(n - .55, px) * Hard(.567 - n, px) + Hard(n - .655, px) * Hard(.668 - n, px); c = lerp(c, edge, lip * smoothstep(.35, .7, N3(w * 9. + 3.)));
  return lerp(c, deep * .5, Hard(.30 - n, px) * .8);
}
vec3 Stars(vec3 w) {
  vec3 c = vec3(0);
  for (float k = 0.; k < 3.; k++) {
    float size = k < .5 ? 130. : k < 1.5 ? 62. : 21.; vec3 a = abs(w); vec2 p; float face;
    if (a.x > a.y && a.x > a.z) { p = w.yz / a.x; face = w.x > 0. ? 1. : 2.; } else if (a.y > a.z) { p = w.xz / a.y; face = w.y > 0. ? 3. : 4.; } else { p = w.xy / a.z; face = w.z > 0. ? 5. : 6.; }
    p = p * size * .5; vec2 i = floor(p), f = p - i - .5; float h = Hash(i + face * 37. + k * 11.); float many = N3(w * 4. + 31. + seed * 5.); if (h < (k > 1.5 ? .91 : lerp(.97, .74, smoothstep(.35, .7, many)))) continue;
    f -= (vec2(Hash(i + 3. + face), Hash(i + 9. + face)) - .5) * .5; float d = length(f), m = frac(h * 91.);
    if (k < 1.5) c += Hard((.05 + .09 * m) - d, .03) * lerp(vec3(.55, .6, .8), vec3(1.), m) * (.35 + .65 * m);
    else { float s = .05 - abs(f.x) * abs(f.y) * 7. - .11 * dot(f, f) * 4., beat = .7 + .3 * sin(sun.w * (1. + m * 2.) + m * 40.); c += (Hard(s - .03, .012) * step(d, .42) + Hard(.05 - d, .02)) * beat * lerp(hot, vec3(1.), .5); }
  }
  return c;
}
// Strokes of a dry brush along a ring: hot inside, ink at the edges. r: 0 inside to 1 outside, a: the angle
vec4 Brush(float r, float a, float s) {
  vec2 o = vec2(cos(a), sin(a)); float n = N3(vec3(o * 1.7, r * 9. + s)), fine = N3(vec3(o * 4.5, r * 34. + s)), v = n * .62 + fine * .38, body = sin(PI * saturate(r)) , x = v + body * .75 - .62;
  float A = Hard(x + .02, .02) * step(0., r) * step(r, 1.), B = Hard(x - .10, .02), C = Hard(x - .24 - .25 * r, .02), D = Hard(x - .44 - .30 * r, .02);
  vec3 c = lerp(deep * .35, low, B); c = lerp(c, mid, C); c = lerp(c, hot, D); return vec4(c, A);
}
vec4 Hole(vec2 p) {
  float s = .30; p = mat2(cos(s), sin(s), -sin(s), cos(s)) * p; float d = length(p); vec2 e = vec2(p.x, p.y * 4.4); float re = length(e), t = sun.w * .10, a = atan(e.y, e.x);
  vec3 c = vec3(0); float A = 0.; vec4 b;
  c += mid * exp(-max(d - 1., 0.) * 1.7) * .22; // the shine round it
  b = Brush((re - 1.35) / 2.7, a + t, 1.); if (p.y > 0.) { c = lerp(c, b.rgb, b.a); A = max(A, b.a); }
  b = Brush((d - 1.02) / .62, atan(p.y, p.x) - t, 5.); b.a *= smoothstep(-.9, .1, p.y); c = lerp(c, b.rgb, b.a); A = max(A, b.a); // the far side, bent up over the top
  float hole = Hard(1. - d, .008); c = lerp(c, vec3(.002, .001, .004), hole); A = max(A, hole);
  float ring = Hard(.022 - abs(d - 1.015), .008); c = lerp(c, hot, ring); A = max(A, ring);
  if (p.y <= 0.) { b = Brush((re - 1.35) / 2.7, a + t, 1.); c = lerp(c, b.rgb, b.a); A = max(A, b.a); }
  return vec4(c, A);
}
// A ball of stone at c with radius r: two washes, craters in ink. Returns where it was hit.
float Ball(vec3 w, vec3 c, float r, out vec3 at) { float b = dot(w, c), d = b * b - dot(c, c) + r * r; at = vec3(0); if (d < 0. || b < 0.) return -1.; float t = b - sqrt(d); at = w * t - c; return t; }
vec3 Stone(vec3 n, vec3 base, float size) {
  float bump = F3(n * 3.5 * size), l = dot(n, sun.xyz) + (bump - .5) * .38, lit = Hard(l - .02, .01), half_ = Hard(l + .30, .01);
  vec3 c = base * lerp(shade * .30, shade * .85, half_); c = lerp(c, base * keyTint, lit); c *= .82 + .3 * Hard(F3(n * 2. * size + 4.) - .5, .02);
  for (float k = 0.; k < 2.; k++) { // craters: an inked lip on the dark side, a bright one on the other
    float f = (k < .5 ? 3.2 : 7.5) * size; vec3 p = n * f, i = floor(p); float best = 9.; vec3 to;
    for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++) { vec3 j = i + vec3(x, y, z); float h = H3(j + 3.); if (h < .62) continue; vec3 q = p - j - .2 - .6 * vec3(H3(j), H3(j + 5.), H3(j + 9.)); float d = length(q) / (.22 + .42 * frac(h * 17.)); if (d < best) { best = d; to = q; } }
    float rim = Hard(.13 - abs(best - 1.), .03), side = dot(normalize(to), sun.xyz); c = lerp(c, lerp(deep * .4, base * keyTint * 1.25, step(0., side)), rim * (.35 + .65 * lit)); c *= 1. - .25 * Hard(1. - best, .03);
  }
  return c;
}
vec4 Moon(vec3 w, vec3 x, vec3 y) { // broken in two, and something green still burning in the middle
  vec3 axis = normalize(x * .86 - y * .50), c0 = land.xyz; float R = land.w, tear = 0.; vec3 c = vec3(0), at; float A = 0., near = 1e3, t;
  float glowAt = length(cross(w, c0)); c += mid * exp(-glowAt / R * 3.2) * .55;
  for (float k = -1.; k < 2.; k += 2.) {
    vec3 o = c0 + axis * R * .17 * k + y * R * .05 * k; t = Ball(w, o, R, at); if (t < 0.) continue;
    float torn = (abs(frac(dot(at, normalize(cross(axis, c0))) / R * 3.1) - .5) - .25) * .30 + (N3(at / R * 7.) - .5) * .16, in_ = dot(at, axis) * k / R - torn;
    if (in_ > 0.) { vec3 n = at / R; vec3 s = Stone(n, edge * 2.6, 1.); s = lerp(s, hot, Hard(.030 - in_, .006)); s = lerp(s, mid * .9, Hard(.075 - in_, .006) * (1. - Hard(.030 - in_, .006))); s *= lerp(1., .25, Hard(.10 - in_, .006) * Hard(in_ - .075, .006));
      float cut = abs(N3(n * 4.2 + 3.) - .5); s = lerp(s, mid, Hard(.016 * (1. - saturate(in_ * 1.3)) - cut, .004)); if (t < near) { near = t; c = s; A = 1.; } }
    else if (A < .5 && length(at) > 0.) { float deepIn = saturate(-in_ * 2.4); vec3 s = lerp(mid, hot, Hard(.5 - N3(at / R * 9. + sun.w * .2), .05)); s = lerp(s, low, Hard(N3(at / R * 5.) - .55 + deepIn * .2, .02)); c = s; A = .999; near = min(near, t + R); }
  }
  return vec4(c, A);
}
vec4 Planet(vec3 w, vec3 x, vec3 y) {
  vec3 at, c = vec3(0); float R = land.w, A = 0., t = Ball(w, land.xyz, R, at); vec2 p = vec2(dot(w, x), dot(w, y)) / dot(w, land.xyz) / R; float s = -.42; vec2 e = mat2(cos(s), sin(s), -sin(s), cos(s)) * p; bool front = e.y < 0.; e.y *= 5.2; float re = length(e);
  c += mid * exp(-max(length(p) - 1., 0.) * 4.) * .16 * step(1., length(p));
  vec4 b = vec4(0); float r = (re - 1.45) / 1.15; if (r > 0. && r < 1.) { float v = N3(vec3(r * 26., 1., 2.)) * .7 + N3(vec3(e * 1.3, r * 50.)) * .3; b = vec4(lerp(low * .5, lerp(mid, hot, Hard(v - .70, .03)), Hard(v - .47, .03)), Hard(v - .36, .03)); }
  if (!front) { c = lerp(c, b.rgb, b.a); A = b.a; }
  if (t > 0.) { vec3 n = at / R; float h = dot(at, normalize(y - x * .4)) / R, band = N3(vec3(h * 9. + (F3(n * 3.) - .5) * 1.5, 1., 1.)), l = dot(n, sun.xyz) + (F3(n * 6.) - .5) * .2; vec3 s1 = lerp(low, lerp(mid, low, .45), Hard(band - .5, .02)); s1 = lerp(s1 * .10, s1 * .9, Hard(l - .05, .01)); s1 = lerp(s1, hot, Hard(l - .80, .01) * .8); s1 *= lerp(1., .2, Hard(.06 - abs(l - .05), .01) * .6); c = s1; A = 1.; }
  if (front) { c = lerp(c, b.rgb, b.a); A = max(A, b.a); }
  return vec4(c, A);
}
void main() {
  vec3 w = normalize(look * vec3((uv * 2. - 1.) * open, 1.)), x = normalize(cross(vec3(0, 1, 0), land.xyz)), y = cross(land.xyz, x), c = Nebula(w), s = Stars(w); c += s * lerp(.9, .5, far);
  float ahead = dot(w, land.xyz); vec2 p = vec2(dot(w, x), dot(w, y)) / max(ahead, .01) / land.w; vec4 o = vec4(0);
  if (ahead > .2) { if (kind == 1 && length(p) < 7.) o = Hole(p); else if (kind == 2) o = Moon(w, x, y); else if (kind == 5) o = Planet(w, x, y); }
  c = o.a > 0. ? lerp(c, o.rgb, o.a) : c + o.rgb;
  float near = saturate(dot(w, normalize(blast.xyz - eye))); c += blastTint * blast.w * (1. - far) * (pow(near, 7.) * .05 + pow(near, 40.) * .07);
  col = Out(c, 1.);
}`;

// Everything solid. side: how far it is to the nearest edge of the flat it is on, in metres (1000: no edge). color.a: 0 stone, .5 stone with heat in its cracks, 1 heat itself
SHADERS.solidV = `layout(location=0) in vec3 p; layout(location=1) in vec3 nIn; layout(location=2) in vec3 oIn; layout(location=3) in vec4 cIn; layout(location=4) in float sIn;
uniform vec2 px, wide; out vec3 world; flat out vec3 normal; out vec4 color; out float side;
void main() { world = p; normal = nIn; color = vec4(Lin(cIn.rgb), cIn.a); side = sIn; gl_Position = vp * vec4(p, 1);
  if (wide.x > 0.) gl_Position = vp * vec4(p + oIn * min(wide.x * px.y * gl_Position.w, wide.y), 1); }`;
SHADERS.solid = `in vec3 world; flat in vec3 normal; in vec4 color; in float side; out vec4 col; uniform vec2 px; uniform float glass;
vec3 Fog(vec3 c, float off) { return lerp(c, lerp(deep, cloud, .55), 1. - exp(-max(off - 25., 0.) * .0058)); }
void main() {
  vec3 n = normalize(normal), to = eye - world, key = lightAt.w > .5 ? normalize(lightAt.xyz - world) : sun.xyz; float off = length(to); vec3 v = to / off; float dot_ = px.y * off * .5; // a pixel, in metres
  vec3 a = normalize(abs(n.y) > .8 ? vec3(1, 0, .3) : cross(n, vec3(0, 1, 0))), b = cross(n, a); vec2 q = vec2(dot(world, a), dot(world, b));
  float rough = Clouds(q * .42) * .65 + Noise(q * 2.3) * .35, l = dot(n, key) + (rough - .5) * .50, e = max(.012, dot_ * .12), lit = Hard(l - .16, e), half_ = Hard(l + .22, e);
  vec3 c = color.rgb * shade * lerp(.34, .80, half_) * (.85 + .3 * (n.y * .5 + .5)); c = lerp(c, color.rgb * keyTint, lit);
  c *= .86 + .26 * Hard(Clouds(q * .23 + 7.) - .5, .02);
  float near = saturate(1. - off / 75.), h = frac((q.x * .55 + q.y) * 2.2 + Noise(q * .8) * .5), long_ = Hard(Noise(q * vec2(.9, .35) + 3.) - .46, .05); // strokes of the pen in the half light
  c *= 1. - .55 * near * half_ * (1. - lit) * long_ * Hard(.16 - abs(h - .5), .05);
  float crack = abs(Clouds(q * .30 + 21.) - .5); c *= 1. - .75 * Hard(.008 + dot_ * .05 - crack, .004 + dot_ * .05) * near;
  if (glass > .5) { // crystal: lit from inside, every flat a different strength, with the back edges showing through
    float f = H3(floor(n * 9. + 50.)), through = pow(1. - abs(dot(n, v)), 2.); vec2 r = q + v.xz * 2.4; float bar = Hard(Noise(vec2(r.x * .55 + f * 9., r.y * .05)) - .60, .03), thin = Hard(.05 - abs(frac(r.x * .21 + f) - .5), .02);
    c = lerp(low * .35, mid * .55, smoothstep(.15, .95, f * .7 + .5 * lit)) * color.rgb * 1.5; c = lerp(c, mid * 1.05, bar * .55); c = lerp(c, hot, thin * bar * .8); c += mid * through * .35; c = lerp(c, hot, Hard(pow(saturate(dot(reflect(-v, n), key)), 6.) - .5, .05) * .85);
  }
  vec3 from = normalize(blast.xyz - world); float reach = saturate(1. - length(blast.xyz - world) / 30.), face = dot(n, from) + (rough - .5) * .5; c += (color.rgb * .8 + .08) * blastTint * blast.w * reach * reach * (1.9 * Hard(face - .12, e) + .25);
  if (color.a > .75) c = lerp(mid, hot, Hard(Clouds(q * .9 + sun.w * .25) - .46, .03));
  else if (color.a > .25) { float r = abs(Clouds(q * .17 + 3.) - .5), k = .014 + .018 * Noise(q * .3); c = lerp(c, low, Hard(k * 2.2 - r, .003 + dot_ * .02)); c = lerp(c, mid, Hard(k * 1.3 - r, .003 + dot_ * .02)); c = lerp(c, hot, Hard(k * .55 - r, .002 + dot_ * .02)); }
  // its edges: a light one on the side the light is, ink on the edge itself
  float w = max(.035, dot_ * 1.5) * (.55 + .9 * Noise(q * .8 + 5.)), gleam = glass > .5 ? 1. : lit; c = lerp(c, lerp(keyTint * (color.rgb + .25), hot, glass), gleam * Hard(w * 3.2 - side, dot_) * lerp(.75, .35 + .35 * near, glass));
  c = lerp(c, glass > .5 ? lerp(hot, mid, .3) : deep * .25, Hard(w * (glass > .5 ? .7 : 1.1) - side, dot_ * .8));
  col = Out(Fog(c, off), 1.);
}`;
SHADERS.solidInk = `in vec3 world; flat in vec3 normal; in vec4 color; in float side; out vec4 col; void main() { float off = length(world - eye); vec3 c = color.a > .75 ? low : deep * .22; col = Out(lerp(c, lerp(deep, cloud, .55), (1. - exp(-max(off - 25., 0.) * .0058)) * .7), 1.); }`;

// A small sun: white, licked by torn fire. q is 1 at the edge of the card; the sun itself goes to .5
SHADERS.fxSun = fx(`
  float a = atan(q.y, q.x), R = .5, fire = -1.; for (float j = 0.; j < 5.; j++) fire = max(fire, Stroke(q, R * (1.02 + .10 * j), j * 1.37 + t * (.10 + .03 * j) * (mod(j, 2.) < .5 ? 1. : -1.), 1.1 - .1 * j, .19 - .02 * j, 7., 1.1, j * 5.));
  float ball = R * (1. + .012 * sin(a * 9. + t * 2.)) - d, in_ = max(ball, fire), A = Hard(in_ + .018, w), B = Hard(in_, w);
  float boil = Clouds(q * 6. + vec2(t * .10, t * .04)) + .45 * (1. - d * 2.); vec3 face = lerp(lerp(low, mid, .55), mid, Hard(boil - .50, .02)); face = lerp(face, lerp(mid, hot, .6), Hard(boil - .68, .02)); face = lerp(face, hot, Hard(boil - .86, .02));
  vec3 c = lerp(low * .25, mid, B); c = lerp(c, face, Hard(ball - .012, w)); c = lerp(c, hot, Hard(fire - .035, w) * (1. - Hard(ball, w))); c = lerp(c, hot, Hard(.010 - abs(ball - .006), w));
  float glow = exp(-max(d - R, 0.) * 6.) * smoothstep(1., .72, d) * .75; o = vec4(c * A + mid * glow * (1. - A), A);`);
// What is on the other side of the gate: strokes that wind inwards to something too bright to see
SHADERS.fxGate = fx(`
  float a = atan(q.y, q.x), turn = a + 1.9 * log(max(d, .02)) + t * .22; vec2 o2 = vec2(cos(turn), sin(turn)); float n = Noise(o2 * 2.6 + 9.) * .55 + Noise(vec2(o2.x * 7. + o2.y * 5., d * 7. - t * .5)) * .45, x = n + (1. - d) * .40 - .44;
  float in_ = 1. - d - .05 * Noise(vec2(a * 6. + 20., t * .8)), A = Hard(in_, w); vec3 c = low * .30; c = lerp(c, low, Hard(x - .05, .015)); c = lerp(c, mid, Hard(x - .20, .015)); c = lerp(c, hot, Hard(x - .36, .015)); c = lerp(c, vec3(1.), Hard(x - .54, .015));
  vec2 s = q * 9. + vec2(t * .1, 0), i = floor(s), f = s - i - .5; f -= (vec2(Hash(i + 4.), Hash(i + 8.)) - .5) * .7; float star = Hard(.05 - abs(f.x) * abs(f.y) * 5. - .3 * dot(f, f), .02) * step(.80, Hash(i)); c += star * vec3(1.) * step(.35, d); o = vec4(c * A, A);`);
// A thin line, for the edge of the arena seen from afar. k: radius, thickness, dashes
SHADERS.fxLine = fx(`float a = atan(q.y, q.x) / (2. * PI) * k.z, on = Hard(.30 - abs(frac(a) - .5), .03); w = length(vec2(dFdx(d), dFdy(d))); float A = Hard(max(k.y, w) - abs(d - k.x), w) * on; o = vec4(hot * A, A) * .8;`);
// A pin in the map, its point at the bottom of the card
SHADERS.fxPin = fx(`
  vec2 p = q - vec2(0., .38); float ball = .46 - length(p), leg = q.y < .38 && q.y > -1. ? (q.y + 1.) * .29 - abs(q.x) : -1., in_ = max(ball, leg), A = Hard(in_ + .07, w), B = Hard(in_, w), C = Hard(.17 - length(p), w);
  vec3 c = lerp(vec3(.02, .01, .03), mid, B); c = lerp(c, vec3(1.), C); o = vec4(c * A, A);`);
