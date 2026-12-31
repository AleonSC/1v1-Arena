// Draws what Intro.cs wrote down, in Chromium, with the game's own models and the yard's shaders (and HushBlur's soft background)
// written over in GLSL: node see.js <work folder> [width] [height]. Pictures go to <work>/pictures/0000.png.
// PART=1/4 draws every fourth picture from the second on, ONLY=3,40 just those.
// Not in it: the videotape look and the glow (finish.py has a glow of its own), and nothing moves in the wind.
const fs = require('fs'), path = require('path'), http = require('http'), { chromium } = require('playwright');
const work = path.resolve(process.argv[2]), OUT = path.join(work, 'pictures'), W = +process.argv[3] || 960, H = +process.argv[4] || 540;
const [PART, PARTS] = (process.env.PART || '0/1').split('/').map(Number), ONLY = process.env.ONLY ? process.env.ONLY.split(',').map(Number) : null;

async function page_(W, H) {
  const canvas = document.querySelector('canvas'), gl = canvas.getContext('webgl2', { antialias: false, preserveDrawingBuffer: true, premultipliedAlpha: false });
  const get = async f => (await fetch(f)).json(), bin = async f => new Float32Array(await (await fetch(f)).arrayBuffer());
  const [table, rig, frames, bones] = await Promise.all([get('work/models.json'), get('work/rig.json'), get('work/frames.json'), bin('work/bones.bin')]);

  // ---------------------------------------------------------------- shaders

  const common = `#version 300 es
precision highp float; precision highp int; precision highp sampler2DShadow;
const vec3 SUN = vec3(0.76, 0.60, -0.25); const vec3 SUNNY = vec3(1.72, 1.50, 1.14);
vec3 Pick(vec3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
uniform vec3 eye; uniform mat4 view, sunNear, sunFar; uniform sampler2DShadow near_, far_;
float Look(sampler2DShadow m, vec3 c, float step_) { float s = 0.; for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) s += texture(m, vec3(c.xy + vec2(x, y) * step_, c.z)); return s / 9.; }
float Shadow(vec3 p, vec3 n) {
  vec3 at = p + n * 0.012 + SUN * 0.008, c = (sunNear * vec4(at, 1)).xyz * 0.5 + 0.5;
  if (all(greaterThan(c.xy, vec2(0.01))) && all(lessThan(c.xy, vec2(0.99)))) return Look(near_, c - vec3(0, 0, 0.0006), 1.0 / 2048.);
  c = (sunFar * vec4(at + n * 0.025, 1)).xyz * 0.5 + 0.5;
  if (any(lessThan(c, vec3(0))) || any(greaterThan(c, vec3(1)))) return 1.;
  return Look(far_, c - vec3(0, 0, 0.0009), 1.0 / 4096.);
}
vec3 Air(vec3 n) { return mix(vec3(0.22, 0.24, 0.12), vec3(0.42, 0.54, 0.72), n.y * 0.5 + 0.5); }
vec3 Blue(float up) { return mix(vec3(0.58, 0.80, 0.98), vec3(0.085, 0.32, 0.80), smoothstep(0.0, 0.55, up)); }
vec3 Around(vec3 r) {
  vec3 sky = Blue(r.y) + 0.35 * smoothstep(0.35, 0.9, sin(r.x * 5. + r.z * 2.) * 0.5 + 0.5) * smoothstep(0.05, 0.4, r.y);
  return mix(mix(vec3(0.09, 0.20, 0.03), vec3(0.42, 0.26, 0.13), smoothstep(-0.10, -0.04, r.y)), sky, smoothstep(0.12, 0.17, r.y));
}
vec3 Far(vec3 c, vec3 at) { return mix(vec3(0.60, 0.78, 0.94), c, exp(-max(0., distance(at, eye) - 13.) * 0.013)); }
vec4 Out(vec3 c, float a) { c /= 1. + max(c.r, max(c.g, c.b)) * 0.14; c = min(c, 6.); return vec4(max(1.055 * pow(max(c, 0.), vec3(0.416666667)) - 0.055, 0.), a); }
float Hash(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float Noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3. - 2. * f); return mix(mix(Hash(i), Hash(i + vec2(1, 0)), f.x), mix(Hash(i + vec2(0, 1)), Hash(i + vec2(1, 1)), f.x), f.y); }
float Stripe(float x) { return smoothstep(-0.12, 0.12, sin((x + 9.) * 5.0671)); }`;

  const meshVs = common + `
layout(location=0) in vec3 vertex; layout(location=1) in vec3 normal; layout(location=2) in vec4 col; layout(location=3) in vec4 ids; layout(location=4) in vec4 weights;
uniform mat4 model, bones[38]; uniform bool skinned;
out vec3 world, nor; out vec4 color;
void main() {
  mat4 m = model; if (skinned) m = model * (bones[int(ids.x)] * weights.x + bones[int(ids.y)] * weights.y + bones[int(ids.z)] * weights.z + bones[int(ids.w)] * weights.w);
  world = (m * vec4(vertex, 1)).xyz; nor = mat3(m) * normal; color = vec4(Pick(col.rgb), col.a); gl_Position = view * vec4(world, 1);
}`;
  // kind: 0 solid (FoamSolid), 1 leaf, 2 water, 3 somebody (DenStage.cginc's InYard), 4 shines by itself
  const meshFs = common + `
in vec3 world, nor; in vec4 color; out vec4 o; uniform int kind; uniform vec2 finish;
float Wave(vec2 p) { return sin(p.x * 11. + sin(p.y * 7.)) + sin(p.y * 13. + sin(p.x * 9.)) + 0.6 * sin((p.x + p.y) * 21.); }
void main() {
  vec3 n = normalize(nor), v = normalize(eye - world), paint = color.rgb; float smooth_ = finish.x, facing = clamp(dot(n, v), 0., 1.);
  if (kind == 4) { o = Out(paint * 1.6, 1.); return; }
  if (kind == 2) {
    vec2 p = world.xz; float h = Wave(p), dx = Wave(p + vec2(0.01, 0)) - h, dy = Wave(p + vec2(0, 0.01)) - h;
    n = normalize(vec3(-dx * 0.55, 1, -dy * 0.55)); vec3 r = reflect(-v, n); float shadow = Shadow(world, vec3(0, 1, 0)), net = pow(clamp(1. - abs(sin(p.x * 9. + 1.8 * sin(p.y * 6.)) + sin(p.y * 10. + 1.6 * sin(p.x * 7.))) * 0.8, 0., 1.), 3.);
    vec3 c = vec3(0.10, 0.46, 0.68) * (SUNNY * (0.8 * shadow) + Air(vec3(0, 1, 0))) + vec3(0.55, 0.75, 0.70) * net * shadow * 0.7;
    c = mix(c, Around(vec3(r.x, abs(r.y), r.z)), 0.03 + 0.97 * pow(1. - clamp(dot(n, v), 0., 1.), 5.)) + SUNNY * (6. * pow(clamp(dot(r, SUN), 0., 1.), 260.) * shadow);
    o = Out(Far(c, world), 1.); return;
  }
  if (kind == 1) {
    float shadow = Shadow(world, n), inside = clamp(color.a * 6., 0., 1.), through = clamp(0.55 - 0.45 * dot(n, SUN), 0., 1.) * (0.35 + 0.65 * pow(clamp(dot(v, -SUN) * 0.5 + 0.5, 0., 1.), 2.));
    vec3 light = SUNNY * (clamp(dot(n, SUN) * 0.8 + 0.2, 0., 1.) * (0.25 + 0.75 * shadow)) + SUNNY * vec3(0.9, 1.1, 0.35) * through * (0.35 + 0.65 * shadow) + Air(n) * 0.75;
    o = Out(Far(paint * light * mix(0.42, 1., inside), world), 1.); return;
  }
  if (!gl_FrontFacing && dot(n, v) < 0.) n = -n;
  facing = clamp(dot(n, v), 0., 1.);
  float shadow = Shadow(world, n); vec3 r = reflect(-v, n);
  if (kind == 3) {
    float lit = clamp(dot(n, SUN) * 0.92 + 0.08, 0., 1.) * mix(0.18, 1., shadow);
    vec3 light = SUNNY * lit + Air(n) * 0.95, spec = vec3(0.04), c = paint * light * (1. + 0.45 * pow(1. - facing, 3.));
    c += spec * SUNNY * (pow(clamp(dot(r, SUN), 0., 1.), 5. + 300. * smooth_ * smooth_ * smooth_) * smooth_ * (1. + 9. * smooth_ * smooth_)) * clamp(dot(n, SUN) * 6., 0., 1.) * shadow;
    c += mix(spec, vec3(clamp(smooth_ + 0.04, 0., 1.)), pow(1. - facing, 5.)) * mix(vec3(0.09, 0.20, 0.03), vec3(0.34, 0.56, 0.90), smoothstep(-0.15, 0.25, r.y)) * (smooth_ * (0.25 + 0.75 * smooth_));
    o = Out(c, 1.); return;
  }
  float open = clamp(color.a, 0., 1.), metal = finish.y;
  vec3 light = SUNNY * (clamp(dot(n, SUN), 0., 1.) * shadow) + Air(n) * (open * (0.3 + 0.7 * open)), c = paint * light * (1. - metal * 0.6), spec = mix(vec3(0.04), paint, metal);
  float edge = pow(1. - facing, 5.), sheen = smooth_ * smooth_;
  c += Around(r) * mix(spec, max(vec3(smooth_), spec), edge * 0.8) * (sheen * open);
  c += SUNNY * spec * (pow(clamp(dot(r, SUN), 0., 1.), 5. + 420. * sheen * smooth_) * smooth_ * (1. + 14. * sheen) * shadow * clamp(dot(n, SUN) * 6., 0., 1.));
  o = Out(Far(c, world), 1.);
}`;

  const fullVs = `#version 300 es
out vec2 ndc; void main() { ndc = vec2(gl_VertexID == 1 ? 3 : -1, gl_VertexID == 2 ? 3 : -1); gl_Position = vec4(ndc, 0.99999, 1); }`;
  const skyFs = common + `
in vec2 ndc; out vec4 o; uniform vec3 right, up, ahead;
float Cloud(vec2 p) { float v = 0., much = 0.5; for (int k = 0; k < 5; k++) { v += Noise(p) * much; p = mat2(1.6, -1.2, 1.2, 1.6) * p + 3.7; much *= 0.5; } return v; }
void main() {
  vec3 d = normalize(ahead + right * ndc.x + up * ndc.y), c = Blue(d.y); float sun = clamp(dot(d, SUN), 0., 1.);
  c += SUNNY * (0.30 * pow(sun, 8.) + 0.9 * pow(sun, 90.) + 14. * smoothstep(0.9994, 0.9997, sun));
  vec2 p = d.xz / (max(d.y, 0.) + 0.16) * 0.95; float thick = Cloud(p), there = smoothstep(0.52, 0.66, thick) * smoothstep(0.02, 0.12, d.y), shade = smoothstep(0.50, 0.80, Cloud(p + vec2(0.16, -0.05)));
  o = Out(mix(c, mix(vec3(1.30, 1.24, 1.14), vec3(0.62, 0.70, 0.84), shade * 0.75), there * 0.94), 1.);
}`;

  const groundVs = common + `
out vec3 world; void main() { vec2 p = vec2((gl_VertexID & 1) == 1 ? 90 : -90, (gl_VertexID & 2) == 2 ? 90 : -90); world = vec3(p.x, -0.03, p.y); gl_Position = view * vec4(world, 1); }`;
  const groundFs = common + `
in vec3 world; out vec4 o;
void main() {
  vec2 p = world.xz, out_ = max(abs(p) - vec2(4.65, 6.45), 0.); float yard = step(out_.x + out_.y, 0.), fuzz = Noise(p * 90.) * 0.5 + Noise(p * 23.) * 0.5, blotch = Noise(p * 0.8);
  vec3 c = mix(vec3(0.070, 0.180, 0.020), vec3(0.125, 0.265, 0.034), Stripe(p.x)) * mix(1.1, 0.78, yard);
  c *= (0.55 + 0.75 * fuzz) * (0.85 + 0.3 * blotch);
  vec2 mat_ = abs(vec2(p.x, abs(p.y) - 3.1)) - vec2(1.625, 1.05);
  c = mix(c, vec3(0.17, 0.13, 0.055), yard * 0.45 * smoothstep(0.35, 0.0, max(mat_.x, mat_.y)) * smoothstep(0.35, 0.75, fuzz + 0.3 * blotch));
  o = Out(Far(c * (SUNNY * (0.62 * Shadow(world, vec3(0, 1, 0))) + Air(vec3(0, 1, 0)) * 0.7), world), 1.);
}`;

  const grassVs = common + `
layout(location=0) in vec4 foot; layout(location=1) in vec4 shape; layout(location=2) in vec3 paint;
out vec3 world; out vec4 color;
void main() {
  vec3 at = vec3(foot.x, -0.03, foot.y); vec2 wide = foot.zw; float half_ = max(length(wide), 1e-5); wide *= max(half_, distance(at, eye) * 0.0009) / half_;
  float up = gl_VertexID == 2 ? 1. : 0.;
  world = at + vec3(wide.x, 0, wide.y) * (gl_VertexID == 0 ? -1. : 1.) * (1. - up) + vec3(shape.y, shape.x, shape.z) * up;
  color = vec4(Pick(paint), up); gl_Position = view * vec4(world, 1);
}`;
  const grassFs = common + `
in vec3 world; in vec4 color; out vec4 o;
void main() {
  vec3 v = normalize(eye - world); float shadow = Shadow(world, vec3(0, 1, 0)), tip = color.a, against = clamp(dot(v, -SUN) * 0.5 + 0.5, 0., 1.);
  vec3 light = SUNNY * shadow * (0.62 + vec3(0.9, 1.0, 0.3) * (0.75 * against * against)) + Air(vec3(0, 1, 0)) * 0.8;
  o = Out(Far(color.rgb * light * mix(0.45, 1.25, tip), world), 1.);
}`;
  // Assets/Resources/Hush/HushBlur.shader: what is further off than `sharp` metres goes soft. Sideways first, then up and down
  const softFs = down => `#version 300 es
precision highp float; uniform sampler2D picture, depth; uniform vec2 sharp; out vec4 o;
float Soft(vec2 uv) { float z = texture(depth, uv).r * 2. - 1.; return clamp((2. * 0.05 * 220. / (220.05 - z * 219.95) - sharp.x) / 0.6, 0., 1.); }
void main() {
  vec2 px = 1. / vec2(textureSize(picture, 0)), uv = gl_FragCoord.xy * px; vec4 middle = texture(picture, uv);
  float here = ${down ? 'middle.a' : 'Soft(uv)'}, total = 1.; vec3 sum = middle.rgb;
  for (int k = -6; k <= 6; k++) {
    if (k == 0) continue;
    vec2 at = uv + ${down ? 'vec2(0, float(k) / 6. * sharp.y * here * px.y)' : 'vec2(float(k) / 6. * sharp.y * here * px.x, 0)'}; vec4 there = texture(picture, at);
    float w = exp(-float(k * k) / 14.) * ${down ? 'there.a' : 'Soft(at)'}; sum += there.rgb * w; total += w;
  }
  o = vec4(sum / total, ${down ? '1.' : 'here'});
}`;

  function program(vs, fs_) {
    const p = gl.createProgram();
    for (const [t, s] of [[gl.VERTEX_SHADER, vs], [gl.FRAGMENT_SHADER, fs_]]) { const h = gl.createShader(t); gl.shaderSource(h, s); gl.compileShader(h); if (!gl.getShaderParameter(h, gl.COMPILE_STATUS)) throw gl.getShaderInfoLog(h); gl.attachShader(p, h); }
    gl.linkProgram(p); if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw gl.getProgramInfoLog(p);
    const u = {}; p.u = n => n in u ? u[n] : u[n] = gl.getUniformLocation(p, n);
    gl.useProgram(p); gl.uniform1i(p.u('near_'), 0); gl.uniform1i(p.u('far_'), 1);
    return p;
  }
  const mesh = program(meshVs, meshFs), sky = program(fullVs, skyFs), ground = program(groundVs, groundFs), grass = program(grassVs, grassFs);
  const across = program(fullVs, softFs(false)), down = program(fullVs, softFs(true));
  for (const p of [across, down]) { gl.useProgram(p); gl.uniform1i(p.u('picture'), 4); gl.uniform1i(p.u('depth'), 5); }

  // What the picture is drawn into, smooth-edged, and where it and its depth are read from afterwards
  const buffer = (format, at, samples) => { const r = gl.createRenderbuffer(); gl.bindRenderbuffer(gl.RENDERBUFFER, r); gl.renderbufferStorageMultisample(gl.RENDERBUFFER, samples, format, W, H); gl.framebufferRenderbuffer(gl.FRAMEBUFFER, at, gl.RENDERBUFFER, r); };
  const sheet = (format, unit_, at, filter) => {
    const t = gl.createTexture(); gl.activeTexture(gl.TEXTURE0 + unit_); gl.bindTexture(gl.TEXTURE_2D, t); gl.texStorage2D(gl.TEXTURE_2D, 1, format, W, H);
    for (const [k, v] of [[gl.TEXTURE_MIN_FILTER, filter], [gl.TEXTURE_MAG_FILTER, filter], [gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE], [gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE]]) gl.texParameteri(gl.TEXTURE_2D, k, v);
    gl.framebufferTexture2D(gl.FRAMEBUFFER, at, gl.TEXTURE_2D, t, 0); return t;
  };
  const target = () => { const f = gl.createFramebuffer(); gl.bindFramebuffer(gl.FRAMEBUFFER, f); return f; };
  const smooth = target(); buffer(gl.RGBA8, gl.COLOR_ATTACHMENT0, 4); buffer(gl.DEPTH_COMPONENT24, gl.DEPTH_ATTACHMENT, 4);
  const flat = target(), picture = sheet(gl.RGBA8, 4, gl.COLOR_ATTACHMENT0, gl.LINEAR), depth = sheet(gl.DEPTH_COMPONENT24, 5, gl.DEPTH_ATTACHMENT, gl.NEAREST);
  const half = target(), halfway = sheet(gl.RGBA8, 6, gl.COLOR_ATTACHMENT0, gl.LINEAR);

  // ---------------------------------------------------------------- what there is to draw

  const parts = await Promise.all(table.map(async p => {
    const d = await bin('work/' + p.file), a = gl.createVertexArray(); gl.bindVertexArray(a); gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ARRAY_BUFFER, d, gl.STATIC_DRAW);
    let at = 0; [3, 3, 4, 4, 4].forEach((n, i) => { gl.enableVertexAttribArray(i); gl.vertexAttribPointer(i, n, gl.FLOAT, false, 72, at * 4); at += n; });
    return { ...p, a };
  }));
  const of = g => parts.filter(p => p.group === g);

  // The lawn, blade by blade, as FoamLook.Blades has it
  const BLADES = 110000, blades = new Float32Array(BLADES * 11); let seed = 7;
  const any = (a, b) => { seed = (seed * 1664525 + 1013904223) >>> 0; return a + (b - a) * (seed / 4294967296); };
  for (let k = 0; k < BLADES;) {
    const x = any(-4.62, 4.62), z = any(-5.55, 6.42), near = Math.min(Math.hypot(x, z - 3.6), Math.hypot(x, z + 3.6));
    if (any(0, 1) > Math.min(1, Math.max(0.35, 2.6 / (near + 0.6)))) continue;
    if ((x + 3.05) ** 2 + (z - 0.55) ** 2 < 0.86 ** 2) continue;
    if (Math.abs(x) < 1.635 && Math.abs(Math.abs(z) - 3.1) < 1.06) continue;
    const edge = Math.max(Math.abs(x) - 1.625, Math.abs(Math.abs(z) - 3.1) - 1.05), tall = any(0.040, 0.080) * (0.55 + 0.45 * Math.min(1, Math.max(0, edge * 3))), half = any(0.0030, 0.0055), yaw = any(0, 6.2832), way = any(0, 6.2832), much = any(0, 0.034);
    const c = (Math.sin((x + 9) * 5.0671) > 0 ? [0.17, 0.36, 0.046] : [0.10, 0.26, 0.027]), k_ = any(0.70, 1.32), dry = any(0, 1) < 0.035;
    const shown = c.map((v, i) => { let l = v * k_; if (dry) l += ([0.45, 0.38, 0.10][i] - l) * 0.6; return 1.055 * Math.pow(l, 1 / 2.4) - 0.055; });
    blades.set([x, z, Math.cos(yaw) * half, Math.sin(yaw) * half, tall, Math.cos(way) * much, Math.sin(way) * much, 0, ...shown], k * 11); k++;
  }
  const blade = gl.createVertexArray(); gl.bindVertexArray(blade); gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ARRAY_BUFFER, blades, gl.STATIC_DRAW);
  [[0, 4, 0], [1, 4, 4], [2, 3, 8]].forEach(([i, n, at]) => { gl.enableVertexAttribArray(i); gl.vertexAttribPointer(i, n, gl.FLOAT, false, 44, at * 4); gl.vertexAttribDivisor(i, 1); });
  const empty = gl.createVertexArray();

  // ---------------------------------------------------------------- matrices (by columns)

  const mul = (a, b) => { const r = new Array(16); for (let c = 0; c < 4; c++) for (let w = 0; w < 4; w++) r[c * 4 + w] = a[w] * b[c * 4] + a[4 + w] * b[c * 4 + 1] + a[8 + w] * b[c * 4 + 2] + a[12 + w] * b[c * 4 + 3]; return r; };
  const place = (x, y, z, a, b, c, d, s = 1) => [(1 - 2 * (b * b + c * c)) * s, 2 * (a * b + c * d) * s, 2 * (a * c - b * d) * s, 0, 2 * (a * b - c * d) * s, (1 - 2 * (a * a + c * c)) * s, 2 * (b * c + a * d) * s, 0, 2 * (a * c + b * d) * s, 2 * (b * c - a * d) * s, (1 - 2 * (a * a + b * b)) * s, 0, x, y, z, 1];
  const move = (x, y, z) => [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, x, y, z, 1], tall = s => [1, 0, 0, 0, 0, s, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1];
  const aboutZ = a => { const c = Math.cos(a), s = Math.sin(a); return [c, s, 0, 0, -s, c, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1]; }, one = move(0, 0, 0);
  const minus = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]], dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], unit = a => { const l = Math.hypot(...a); return a.map(v => v / l); };
  const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
  /** From the sun's side, a square of 2 * wide round a spot. */
  function sunView(at, wide) {
    const l = unit([0.76, 0.60, -0.25]), r = unit(cross([0, 1, 0], l)), u = cross(l, r), deep = 14;
    return [r[0] / wide, u[0] / wide, -l[0] / deep, 0, r[1] / wide, u[1] / wide, -l[1] / deep, 0, r[2] / wide, u[2] / wide, -l[2] / deep, 0, -dot(r, at) / wide, -dot(u, at) / wide, dot(l, at) / deep, 1];
  }
  const shadowMap = (unit_, size) => {
    const t = gl.createTexture(), f = gl.createFramebuffer(); gl.activeTexture(gl.TEXTURE0 + unit_); gl.bindTexture(gl.TEXTURE_2D, t); gl.texStorage2D(gl.TEXTURE_2D, 1, gl.DEPTH_COMPONENT24, size, size);
    for (const [k, v] of [[gl.TEXTURE_COMPARE_MODE, gl.COMPARE_REF_TO_TEXTURE], [gl.TEXTURE_MIN_FILTER, gl.LINEAR], [gl.TEXTURE_MAG_FILTER, gl.LINEAR], [gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE], [gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE]]) gl.texParameteri(gl.TEXTURE_2D, k, v);
    gl.bindFramebuffer(gl.FRAMEBUFFER, f); gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.DEPTH_ATTACHMENT, gl.TEXTURE_2D, t, 0); return { f, t, size, unit: unit_ };
  };
  const near = shadowMap(0, 2048), far = shadowMap(1, 4096);

  // ---------------------------------------------------------------- one picture

  const finish = { Flat: [0.2, 0], Wood: [0.15, 0], Plastic: [0.62, 0], Gloss: [0.9, 0], Rubber: [0.3, 0], Metal: [0.7, 0.8], Cloth: [0.05, 0], Pane: [0.97, 0] };
  const worn = { Skin: 0.3, Cloth: 0.1, Hair: 0.35, Paint: 0.3, Gloss: 0.8, Rubber: 0.3, Flat: 0.25 };
  function draw(p, model, kind, fin, skin) {
    gl.uniformMatrix4fv(mesh.u('model'), false, model); gl.uniform1i(mesh.u('kind'), kind); gl.uniform2f(mesh.u('finish'), fin[0], fin[1]);
    gl.uniform1i(mesh.u('skinned'), skin ? 1 : 0); if (skin) gl.uniformMatrix4fv(mesh.u('bones'), false, skin);
    gl.bindVertexArray(p.a); gl.drawArrays(gl.TRIANGLES, 0, p.count);
  }
  function somebody(i, who) {
    const k = frames[i].kids[who], half = k.yaw * Math.PI / 360, root = place(...k.root, 0, Math.sin(half), 0, Math.cos(half));
    const skin = bones.subarray((i * 2 + who) * rig.bones * 16, (i * 2 + who + 1) * rig.bones * 16);
    for (const p of of('kid' + who)) {
      if (['Smile', 'Grin', 'Oh', 'Grit'].includes(p.part) && p.part !== k.mouth) continue;
      if (p.part === 'Scowl' && !k.angry || p.part === 'Brows' && k.angry) continue;
      let model = root;
      if (!p.bent) { const l = k.limbs[p.limb]; model = mul(root, place(...l)); if (p.part === 'Eyes') model = mul(model, mul(move(0, rig.eyes, 0), tall(Math.max(0.05, k.open)))); }
      draw(p, model, p.mat === 'Glow' ? 4 : 3, [worn[p.mat] ?? 0.3, 0], p.bent ? skin : null);
    }
  }
  function blaster(i) {
    const f = frames[i], g = (f.kids[0].gun || f.kids[1].gun); if (!g) return;
    const at = place(...g, 1.24), pivot = (p, turn) => mul(mul(move(...p), turn), move(-p[0], -p[1], -p[2]));
    const drum = mul(at, pivot([0, 0.020, 0.215], aboutZ(f.drum * Math.PI / 180)));
    for (const p of of('gun')) {
      let model = at; const dart = /^Dart(\d)$/.exec(p.part);
      if (dart) { if (+dart[1] >= f.darts) continue; model = drum; }
      if (p.part === 'Drum') model = drum;
      if (p.part === 'Slide') model = mul(at, move(0, 0, -0.034 * f.slide));
      draw(p, model, 0, finish[p.mat] ?? finish.Flat, null);
    }
  }
  function solid() {
    for (const p of of('yard')) if (p.mat !== 'Leaf' && p.mat !== 'Water') draw(p, one, 0, finish[p.mat] ?? finish.Flat, null);
    for (const p of of('yard')) if (p.mat === 'Leaf') draw(p, one, 1, [0, 0], null); else if (p.mat === 'Water') draw(p, one, 2, [0, 0], null);
    for (const who of [0, 1]) for (const p of of('mat' + who)) draw(p, move(0, 0, who ? 3.1 : -3.1), 0, finish[p.mat] ?? finish.Flat, null);
  }

  window.frame = i => {
    const f = frames[i], e = f.eye, ahead = unit(minus(f.target, e)), right = unit(cross(f.up, ahead)), up = cross(ahead, right);
    const t = Math.tan(f.fov * Math.PI / 360), aspect = W / H, n = 0.05, F = 220, a = (F + n) / (F - n), b = -2 * F * n / (F - n);
    const V = [];
    for (let k = 0; k < 3; k++) V.push(right[k] / (t * aspect), up[k] / t, ahead[k] * a, ahead[k]);
    V.push(-dot(right, e) / (t * aspect), -dot(up, e) / t, -dot(ahead, e) * a + b, -dot(ahead, e));
    const close = f.shot === 'gun' || f.shot === 'face' || f.shot === 'full' || f.shot === 'warm';
    const sn = sunView(close ? [f.target[0], 0.6, f.target[2]] : [0, 0.5, 0], close ? 2.4 : 5.2), sf = sunView([0, 0.5, 0], 11);

    // The shadows first
    for (const [map, m] of [[near, sn], [far, sf]]) {
      gl.activeTexture(gl.TEXTURE0 + map.unit); gl.bindTexture(gl.TEXTURE_2D, null);
      gl.bindFramebuffer(gl.FRAMEBUFFER, map.f); gl.viewport(0, 0, map.size, map.size); gl.clear(gl.DEPTH_BUFFER_BIT); gl.enable(gl.DEPTH_TEST);
      gl.useProgram(mesh); gl.uniform1i(mesh.u('near_'), 2); gl.uniform1i(mesh.u('far_'), 3); gl.uniformMatrix4fv(mesh.u('view'), false, m);
      solid(); somebody(i, 0); somebody(i, 1); blaster(i);
      gl.activeTexture(gl.TEXTURE0 + map.unit); gl.bindTexture(gl.TEXTURE_2D, map.t);
    }

    gl.bindFramebuffer(gl.FRAMEBUFFER, smooth); gl.viewport(0, 0, W, H);
    const use = p => { gl.useProgram(p); gl.uniform3fv(p.u('eye'), e); gl.uniformMatrix4fv(p.u('view'), false, V); gl.uniformMatrix4fv(p.u('sunNear'), false, sn); gl.uniformMatrix4fv(p.u('sunFar'), false, sf); gl.uniform1i(p.u('near_'), 0); gl.uniform1i(p.u('far_'), 1); };
    gl.clearColor(0.35, 0.6, 0.95, 1); gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
    use(mesh); solid(); somebody(i, 0); somebody(i, 1); blaster(i);
    use(ground); gl.bindVertexArray(empty); gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
    use(grass); gl.bindVertexArray(blade); gl.drawArraysInstanced(gl.TRIANGLES, 0, 3, BLADES);
    use(sky); gl.uniform3fv(sky.u('right'), right.map(v => v * t * aspect)); gl.uniform3fv(sky.u('up'), up.map(v => v * t)); gl.uniform3fv(sky.u('ahead'), ahead);
    gl.depthFunc(gl.LEQUAL); gl.bindVertexArray(empty); gl.drawArrays(gl.TRIANGLES, 0, 3); gl.depthFunc(gl.LESS);
    gl.bindFramebuffer(gl.READ_FRAMEBUFFER, smooth); gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER, flat);
    gl.blitFramebuffer(0, 0, W, H, 0, 0, W, H, gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT, gl.NEAREST);
    gl.disable(gl.DEPTH_TEST); gl.bindVertexArray(empty);
    const on = (unit_, t) => { gl.activeTexture(gl.TEXTURE0 + unit_); gl.bindTexture(gl.TEXTURE_2D, t); };
    on(4, picture); on(5, depth);
    if (f.soft > 0) {
      gl.bindFramebuffer(gl.FRAMEBUFFER, half); gl.useProgram(across); gl.uniform2f(across.u('sharp'), f.sharp, f.soft * H); gl.drawArrays(gl.TRIANGLES, 0, 3);
      on(4, halfway);
      gl.bindFramebuffer(gl.FRAMEBUFFER, null); gl.useProgram(down); gl.uniform2f(down.u('sharp'), f.sharp, f.soft * H); gl.drawArrays(gl.TRIANGLES, 0, 3);
    } else {
      gl.bindFramebuffer(gl.READ_FRAMEBUFFER, flat); gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER, null);
      gl.blitFramebuffer(0, 0, W, H, 0, 0, W, H, gl.COLOR_BUFFER_BIT, gl.NEAREST);
    }
    const png = canvas.toDataURL('image/png').slice(22);
    const err = gl.getError(); if (err) throw 'gl ' + err;
    return png;
  };
  return frames.length;
}

(async () => {
  const server = http.createServer((q, a) => { const u = decodeURIComponent(q.url.split('?')[0]); if (!u.startsWith('/work/')) { a.setHeader('content-type', 'text/html'); return a.end(`<canvas width=${W} height=${H}></canvas>`); } fs.readFile(path.join(work, u.slice(6)), (e, d) => { if (e) a.statusCode = 404; a.end(d); }); }).listen(0, '127.0.0.1');
  await new Promise(r => server.on('listening', r));
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'] }), page = await browser.newPage();
  page.on('pageerror', e => console.error(e)); page.on('console', m => m.type() === 'error' && console.error(m.text()));
  await page.goto(`http://127.0.0.1:${server.address().port}/`);
  try {
    const count = await page.evaluate(`(${page_})(${W}, ${H})`);
    fs.mkdirSync(OUT, { recursive: true });
    let made = 0;
    for (let i = 0; i < count; i++) {
      if (ONLY ? !ONLY.includes(i) : i % PARTS !== PART) continue;
      fs.writeFileSync(path.join(OUT, String(i).padStart(4, '0') + '.png'), Buffer.from(await page.evaluate(`frame(${i})`), 'base64'));
      made++;
    }
    console.log(made + ' pictures');
  } finally { await browser.close(); server.close(); }
})().catch(e => { console.error(e); process.exit(1); });
