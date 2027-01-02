// Draws what Frames.cs wrote down, in Chromium, with the game's own shaders moved over to WebGL: node see.js [width] [height] [--linear] [--raw] [scene ...].
// --linear: as if the project used linear colours (otherwise gamma). --raw: what the camera sees, before it's a film. Unity's own light isn't in
// here, only something close to it. Pictures go to Art/UntilSunrise/work/<scene>.png, or to $WORK, where Frames.cs's files are then read from too.
const fs = require('fs'), path = require('path'), http = require('http'), { chromium } = require('playwright');
const root = path.join(__dirname, '..', '..'), work = process.env.WORK || path.join(root, 'Art', 'UntilSunrise', 'work'), assets = path.join(root, 'Assets', 'Resources');
const args = process.argv.slice(2), linear = args.includes('--linear'), raw = args.includes('--raw'), plain = args.filter(a => !a.startsWith('--')), sizes = plain.filter(a => /^\d+$/.test(a)), only = plain.filter(a => !/^\d+$/.test(a));
const W = +sizes[0] || 1280, H = +sizes[1] || 720;

const read = f => fs.readFileSync(path.join(assets, f), 'utf8').replace(/\r/g, '');
/// HLSL as GLSL, as far as these shaders go.
const glsl = s => s.replace(/^\s*#(pragma|include).*$/gm, '').replace(/\b(half|fixed)([234]?)\b/g, 'float$2').replace(/\bfloat3x3\b/g, 'mat3').replace(/\bfloat([234])\b/g, 'vec$1')
  .replace(/\blerp\b/g, 'mix').replace(/\(([^()]*)\)\.xxx/g, 'vec3($1)').replace(/\b(\w+)\.xxx/g, 'vec3($1)').replace(/\bfrac\b/g, 'fract').replace(/\batan2\b/g, 'atan').replace(/\btex2Dlod\(/g, 'Look(').replace(/\btex2D\(/g, 'texture(').replace(/\bpow\(/g, 'Pow(').replace(/\(mat3\)(\w+)/g, 'mat3($1)')
  .replace(/\/ STEPS\b/g, '/ float(STEPS)').replace(/\(k \+ jitter\)/g, '(float(k) + jitter)')
  .replace(/abs\(along\) < 0\.00001 \? (.*?) : along;/, 'mix(along, $1, lessThan(abs(along), vec3(0.00001)));')
  .replace(/UNITY_MATRIX_V\[2\]\.xyz/g, 'viewBack').replace(/\s*:\s*(SV_\w+|TEXCOORD\d|POSITION|NORMAL|COLOR)\b/g, '')
  .replace(/^(\s*)(sampler2D|vec4|float) (_\w+(?:, _\w+)*);/gm, '$1uniform $2 $3;').replace(/^\s*UNITY_DECLARE_DEPTH_TEXTURE\((\w+)\);/gm, 'uniform sampler2D $1;')
  .replace(/^(\s*)float _Kind,/gm, '$1uniform float _Kind,').replace(/^(\s*)float _Glossiness,/gm, '$1uniform float _Glossiness,');
const body = (f, name) => { const s = read(f), at = s.search(new RegExp(`\\b${name} ?\\(`)), start = s.lastIndexOf('\n', at) + 1; let i = s.indexOf('{', at), deep = 0; do { if (s[i] === '{') deep++; if (s[i] === '}') deep--; i++; } while (deep); return s.slice(start, i); };
const head = `#version 300 es
precision highp float; precision highp int; precision highp sampler2D;
${linear ? '' : '#define UNITY_COLORSPACE_GAMMA 1'}
#define saturate(x) clamp(x, 0.0, 1.0)
#define clip(x) if ((x) < 0.0) discard
#define mul(a, b) ((a) * (b))
#define INTERNAL_DATA
float Pow(float v, float to) { return pow(v, to); } vec3 Pow(vec3 v, float to) { return pow(v, vec3(to)); } vec3 Pow(vec3 v, vec3 to) { return pow(v, to); }
vec4 Look(sampler2D s, vec4 at) { return textureLod(s, at.xy, at.w); }
vec3 GammaToLinearSpace(vec3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
float LinearToGammaSpaceExact(float v) { return v <= 0.0031308 ? 12.92 * v : 1.055 * pow(v, 1.0 / 2.4) - 0.055; }
uniform mat4 unity_ObjectToWorld, unity_WorldToObject, UNITY_MATRIX_V, UNITY_MATRIX_P; uniform vec3 _WorldSpaceCameraPos, viewBack; uniform vec4 _Time, _ScreenParams, unity_FogParams, unity_FogColor; uniform vec4 _Color;
`.replace(/uniform vec4 _Color;/, '');
const world = `
#define LinearEyeDepth(x) (x)
#define SAMPLE_DEPTH_TEXTURE(t, at) textureLod(t, at, 0.0).r
#define UnityWorldToClipPos(p) (UNITY_MATRIX_P * UNITY_MATRIX_V * vec4(p, 1.0))
vec4 ComputeScreenPos(vec4 p) { return vec4(p.xy * 0.5 + p.w * 0.5, p.zw); }
#define UNITY_FOG_COORDS(n) float fogCoord;
#define UNITY_TRANSFER_FOG(o, p) o.fogCoord = unity_FogParams.x * p.w
#define UNITY_APPLY_FOG_COLOR(f, c, to) c.rgb = mix((to).rgb, c.rgb, saturate(exp2(-(f) * (f))))
#define UNITY_APPLY_FOG(f, c) UNITY_APPLY_FOG_COLOR(f, c, unity_FogColor)
`;
/// One of the shaders with a vert and a frag of their own.
function pass(file) {
  const s = read(file), code = s.slice(s.indexOf('CGPROGRAM') + 9, s.indexOf('ENDCG')), g = glsl(code).replace(/\bout\b(?=\s*[;=.])/g, 'out_');
  const fields = g.match(/struct v2f \{(.*?)\};/s)[1], both = head + world + g.replace(/struct v2f \{(.*?)\};/s, (m) => m);
  // What goes from one to the other is written out by hand: GLSL has no semantics.
  const parts = fields.replace(/UNITY_FOG_COORDS\(\d\)/, 'float fogCoord;').split(';').map(x => x.trim()).filter(x => x && !/ pos$/.test(x));
  const tidy = both.replace(/struct v2f \{.*?\};/s, `struct v2f { vec4 pos; ${parts.join('; ')}; };`);
  const cut = (t, name) => { const at = t.search(new RegExp(`\\b\\w+ ${name} ?\\(`)); let i = t.indexOf('{', at), deep = 0; do { if (t[i] === '{') deep++; if (t[i] === '}') deep--; i++; } while (deep); return t.slice(0, at) + t.slice(i); };
  const normal = /vert \(vec4 vertex, vec3 normal\)/.test(tidy);
  return {
    v: cut(tidy, 'frag') + `\nlayout(location=0) in vec3 atP; layout(location=1) in vec3 atN; ${parts.map(p => 'out ' + p.replace(/ (\w+)$/, ' v_$1')).join('; ')};\nvoid main() { v2f o = vert(vec4(atP, 1.0)${normal ? ', atN' : ''}); gl_Position = o.pos; ${parts.map(p => { const n = p.split(' ').pop(); return `v_${n} = o.${n};`; }).join(' ')} }`,
    f: cut(tidy, 'vert') + `\n${parts.map(p => 'in ' + p.replace(/ (\w+)$/, ' v_$1')).join('; ')}; out vec4 result;\nvoid main() { v2f i; ${parts.map(p => { const n = p.split(' ').pop(); return `i.${n} = v_${n};`; }).join(' ')} result = frag(i); }`,
  };
}
// Something close to Unity's Standard shader: Lambert and GGX, a sky of three colours, and fog.
const lit = head + `
uniform vec4 _Color; uniform float _Kind, _Glossiness, _Metallic; uniform sampler2D _NightNoise;
struct SurfaceOutputStandard { vec3 Albedo, Normal, Emission; float Smoothness, Metallic, Occlusion; };
in vec3 wp, wn, local; in vec4 col; out vec4 result;
struct Input { vec3 worldPos, worldNormal, local, viewDir; vec4 color; };
#define WorldNormalVector(IN, v) (v)
${glsl(body('NightStone.shader', 'half4 grain')).replace(/, *out vec3 bump/, ', out vec3 bump')}
${glsl(body('NightStone.shader', 'void surf')).replace('void surf', 'void surfStone').replace(/inout (\w+) o/, 'inout $1 o').replace(/vec3 tx = .*?;/s, 'vec3 n = normalize(IN.worldNormal);').replace(/o\.Normal = .*?;/, 'o.Normal = bent;').replace(/(\d+\.\d+|1\.0) - in_\b/g, '$1 - in_')}
${glsl(body('NightHide.shader', 'void surf')).replace('void surf', 'void surfHide')}
${glsl(body('NightPlants.shader', 'void surf')).replace('void surf', 'void surfPlants')}
uniform int look, suns, lamps; uniform vec4 lampAt[16], lampColor[16]; uniform vec3 sunWay[2], sunColor[2]; uniform float sunDark[2]; uniform mat4 sunView[2]; uniform sampler2D sunMap0, sunMap1, torchMap;
uniform vec4 torchAt; uniform vec3 torchWay, torchColor; uniform mat4 torchView; uniform float torchCos; uniform vec3 airSky, airSide, airGround; uniform bool receives;
float shade(sampler2D map, mat4 view, vec3 p, float bias) {
  vec4 q = view * vec4(p, 1.0); vec3 s = q.xyz / q.w * 0.5 + 0.5; if (q.w < 0.0 || any(lessThan(s, vec3(0.0))) || any(greaterThan(s, vec3(1.0)))) return 1.0;
  float sum = 0.0; vec2 t = 1.0 / vec2(textureSize(map, 0));
  for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) sum += step(s.z - bias, textureLod(map, s.xy + vec2(x, y) * t * 1.3, 0.0).r) / 9.0;
  return sum;
}
void main() {
  Input i; i.worldPos = wp; i.worldNormal = normalize(wn); i.local = local; i.viewDir = normalize(_WorldSpaceCameraPos - wp); i.color = col;
  if (look == 2 && !gl_FrontFacing) i.worldNormal = i.worldNormal; // plants have two sides, lit as one
  SurfaceOutputStandard o; o.Normal = i.worldNormal; o.Emission = vec3(0); o.Occlusion = 1.0; o.Metallic = 0.0; o.Smoothness = 0.0; o.Albedo = _Color.rgb;
  if (look == 0) surfStone(i, o); else if (look == 1) surfHide(i, o); else if (look == 2) surfPlants(i, o); else { o.Albedo = _Color.rgb; o.Smoothness = _Glossiness; o.Metallic = _Metallic; }
  vec3 n = normalize(o.Normal), v = i.viewDir, base = mix(vec3(${linear ? '0.04' : '0.22'}), o.Albedo, o.Metallic), diffuse = o.Albedo * (1.0 - o.Metallic) * ${linear ? '0.96' : '0.78'}; float rough = max(1.0 - o.Smoothness, 0.05), a = max(rough * rough, 0.002);
  vec3 sum = o.Emission + diffuse * o.Occlusion * (n.y > 0.0 ? mix(airSide, airSky, n.y) : mix(airSide, airGround, -n.y));
  sum += base * o.Occlusion * mix(airSide, reflect(-v, n).y > 0.0 ? airSky : airGround, abs(reflect(-v, n).y)) * (1.0 - rough) * 0.6;
  #define LIGHT(way, power) { vec3 l = way, h = normalize(l + v); float nl = saturate(dot(n, l)), nh = saturate(dot(n, h)), lh = saturate(dot(l, h)), d = nh * nh * (a * a - 1.0) + 1.0; float spec = a * a / (max(0.1, lh * lh) * (rough * rough * 4.0 + 2.0) * d * d) / 1.0; ${linear ? '' : 'spec = sqrt(max(spec, 0.0001));'} sum += (diffuse + base * min(spec, 40.0)) * power * nl; }
  for (int k = 0; k < suns; k++) { float s = receives ? mix(1.0, k == 0 ? shade(sunMap0, sunView[0], wp + n * 0.05, 0.0006) : shade(sunMap1, sunView[1], wp + n * 0.05, 0.0006), sunDark[k]) : 1.0; LIGHT(-sunWay[k], sunColor[k] * s) }
  for (int k = 0; k < lamps; k++) { vec3 to = lampAt[k].xyz - wp; float d2 = dot(to, to), r2 = lampAt[k].w * lampAt[k].w; if (d2 > r2) continue; float q = d2 / r2, fall = 1.0 / (1.0 + 25.0 * q) * saturate((1.0 - q) * 5.0); LIGHT(normalize(to), lampColor[k].rgb * fall) }
  if (torchAt.w > 0.0) { vec3 to = torchAt.xyz - wp, l = normalize(to); float q = dot(to, to) / (torchAt.w * torchAt.w), c = dot(-l, torchWay); if (q < 1.0 && c > torchCos) { float r = tan(acos(clamp(c, -1.0, 1.0))) / tan(acos(torchCos)), cookie = smoothstep(1.0, 0.55, r); LIGHT(l, torchColor * cookie / (1.0 + 25.0 * q) * saturate((1.0 - q) * 5.0) * mix(1.0, shade(torchMap, torchView, wp + n * 0.03, 0.0008), 0.9)) } }
  float f = unity_FogParams.x * dot(wp - _WorldSpaceCameraPos, -viewBack); result = vec4(mix(unity_FogColor.rgb, sum, saturate(exp2(-f * f))), 1.0);
}`;
const film = head + 'uniform float turned;\n' + glsl(read('NightFilm.cginc')).replace(/^\s*#(ifndef|define|endif) NIGHT_FILM.*$/gm, '').replace(/#endif\s*$/, '').replace(/\bround1\b/g, 'round1');
const shaders = {
  litV: `#version 300 es
precision highp float; layout(location=0) in vec3 p; layout(location=1) in vec3 n; layout(location=2) in vec4 c; uniform mat4 unity_ObjectToWorld, view; uniform vec4 _Time; uniform int look; uniform mat3 turn; out vec3 wp, wn, local; out vec4 col;
void main() { vec3 w = (unity_ObjectToWorld * vec4(p, 1)).xyz; if (look == 2) { float gust = sin(_Time.y * 1.3 + w.x * 0.35 + w.z * 0.22) * 0.6 + sin(_Time.y * 3.1 + w.x * 1.7 - w.z * 1.1) * 0.25 + 0.3; w += vec3(gust, 0.0, gust * 0.6) * c.a * 0.09; }
  wp = w; wn = turn * n; local = p * vec3(length(unity_ObjectToWorld[0].xyz), length(unity_ObjectToWorld[1].xyz), length(unity_ObjectToWorld[2].xyz)); col = c; gl_Position = view * vec4(w, 1); }`,
  litF: lit,
  deepF: '#version 300 es\nprecision highp float; in vec3 wp; uniform vec3 eye, ahead; uniform bool map; out vec4 o; void main() { o = vec4(map ? gl_FragCoord.z : dot(wp - eye, ahead), 0, 0, 1); }',
  flatF: head + 'uniform vec4 _Color; in vec4 col; out vec4 o; void main() { o = _Color * col; o.rgb *= o.a; }',
  blitV: '#version 300 es\nout vec2 uv; void main() { uv = vec2(gl_VertexID & 1, gl_VertexID >> 1) * 2.0; gl_Position = vec4(uv * 2.0 - 1.0, 0, 1); }',
  firstF: film + '\nin vec2 uv; uniform sampler2D from; uniform vec2 texel; out vec4 o; void main() { o = FilmFirst(from, uv, texel); }',
  lessF: film + '\nin vec2 uv; uniform sampler2D from; uniform vec2 texel; out vec4 o; void main() { o = FilmLess(from, uv, texel); }',
  filmF: film + '\nin vec2 uv; uniform sampler2D from; out vec4 o; void main() { o = vec4(FilmPicture(from, uv), 1); }',
  rawF: '#version 300 es\nprecision highp float; in vec2 uv; uniform sampler2D from; out vec4 o; void main() { vec3 c = texture(from, uv).rgb; o = vec4(' + (linear ? 'pow(max(c, 0.0), vec3(1.0 / 2.2))' : 'c') + ', 1); }',
};
for (const [k, f] of [['Sky', 'NightSky'], ['Mist', 'GroundMist'], ['Beam', 'LightBeam'], ['Smoke', 'SoftSmoke'], ['Glow', 'SoftGlow']]) { const p = pass(f + '.shader'); shaders[k + 'V'] = p.v; shaders[k + 'F'] = p.f; }
if (args.includes('--dump')) for (const [n, s] of Object.entries(shaders)) fs.writeFileSync(path.join(work, n + '.glsl'), s);

async function start(shaders, W, H, linear, raw) {
  const canvas = document.querySelector('canvas'), gl = canvas.getContext('webgl2', { antialias: false, preserveDrawingBuffer: true }), get = async f => (await fetch('work/' + f)).arrayBuffer();
  if (!gl.getExtension('EXT_color_buffer_float')) throw 'no float pictures'; gl.getExtension('OES_texture_float_linear');
  const tone = v => linear ? Math.pow(Math.max(v, 0), 2.2) : v, tones = c => [tone(c[0]), tone(c[1]), tone(c[2])];
  const programs = {}, pairs = { lit: ['litV', 'litF'], deep: ['litV', 'deepF'], flat: ['litV', 'flatF'], first: ['blitV', 'firstF'], less: ['blitV', 'lessF'], film: ['blitV', 'filmF'], raw: ['blitV', 'rawF'], Sky: ['SkyV', 'SkyF'], Mist: ['MistV', 'MistF'], Beam: ['BeamV', 'BeamF'], Smoke: ['SmokeV', 'SmokeF'], Glow: ['GlowV', 'GlowF'] };
  for (const [name, [v, f]] of Object.entries(pairs)) {
    const p = gl.createProgram(), at = {};
    for (const [t, s, n] of [[gl.VERTEX_SHADER, shaders[v], v], [gl.FRAGMENT_SHADER, shaders[f], f]]) { const h = gl.createShader(t); gl.shaderSource(h, s); gl.compileShader(h); if (!gl.getShaderParameter(h, gl.COMPILE_STATUS)) { const log = gl.getShaderInfoLog(h), line = +(log.match(/0:(\d+)/) || [])[1]; throw n + ': ' + log + '\n' + s.split('\n').slice(line - 3, line + 1).join('\n'); } gl.attachShader(p, h); }
    gl.linkProgram(p); if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw name + ': ' + gl.getProgramInfoLog(p);
    programs[name] = { p, u: n => n in at ? at[n] : at[n] = gl.getUniformLocation(p, n) };
  }
  const set = (t, filter, wrap, mips) => { gl.bindTexture(gl.TEXTURE_2D, t); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, mips ? gl.LINEAR_MIPMAP_LINEAR : filter); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, filter); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, wrap); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, wrap); return t; };
  // The pictures the words are made of. The first is the noise.
  const file = await get('pictures.bin'), look = new DataView(file), pictures = []; let noise;
  for (let at = 0; at < file.byteLength;) { const w = look.getInt32(at, true), h = look.getInt32(at + 4, true), px = new Uint8Array(file, at + 8, w * h * 4); at += 8 + w * h * 4; if (!noise) { noise = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, noise); gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA8, w, h, 0, gl.RGBA, gl.UNSIGNED_BYTE, px); gl.generateMipmap(gl.TEXTURE_2D); set(noise, gl.LINEAR, gl.REPEAT, true); continue; } pictures.push({ w, h, px }); }
  const tinted = {}, tint = (k, c) => { const key = k + ':' + c.slice(0, 3); if (tinted[key]) return tinted[key]; const p = pictures[k], o = new OffscreenCanvas(p.w, p.h), q = o.getContext('2d'), d = q.createImageData(p.w, p.h); for (let y = 0; y < p.h; y++) for (let x = 0; x < p.w; x++) { const a = (y * p.w + x) * 4, b = ((p.h - 1 - y) * p.w + x) * 4; for (let i = 0; i < 3; i++) d.data[b + i] = p.px[a + i] * c[i]; d.data[b + 3] = p.px[a + 3]; } q.putImageData(d, 0, 0); return tinted[key] = o; };
  await Promise.all(['NewRocker-Regular', 'Federant-Regular'].map(f => document.fonts.load(`40px "${f}"`)));
  function draw(ops, back) {
    const o = new OffscreenCanvas(W, H), c = o.getContext('2d'); if (back) c.drawImage(back, 0, 0); c.imageSmoothingQuality = 'high';
    for (const q of ops) {
      const [x, y, w, h] = q.r, k = H / 1080; c.setTransform(q.m[0] / (1080 / 1080) * k / 1, q.m[1] * k, q.m[2] * k, q.m[3] * k, q.m[4] * k, q.m[5] * k); c.globalAlpha = q.c[3];
      if (q.text === undefined) { const p = pictures[q.t], s = tint(q.t, q.c); if (q.p.join() === '0,0,1,1') c.drawImage(s, x, y, w, h); else c.drawImage(s, q.p[0] * p.w, (1 - q.p[1] - q.p[3]) * p.h, q.p[2] * p.w, q.p[3] * p.h, x, y, w, h); }
      else { c.fillStyle = `rgb(${q.c.slice(0, 3).map(v => v * 255)})`; c.font = `${q.size}px "${q.font}"`; c.textAlign = ['left', 'center', 'right'][q.align % 3]; c.textBaseline = 'alphabetic'; const tall = (q.up + q.down) * q.size, top = q.align < 3 ? y : q.align < 6 ? y + h / 2 - tall / 2 : y + h - tall; c.fillText(q.text, x + [0, w / 2, w][q.align % 3], top + q.up * q.size); }
    }
    return o;
  }
  const spent = [], bins = {};
  function sheet(w, h, format, depth) {
    const t = gl.createTexture(), f = gl.createFramebuffer(); spent.push(() => { gl.deleteTexture(t); gl.deleteFramebuffer(f); }); gl.bindTexture(gl.TEXTURE_2D, t); gl.texImage2D(gl.TEXTURE_2D, 0, format, w, h, 0, format === gl.R32F ? gl.RED : gl.RGBA, gl.FLOAT, null); set(t, format === gl.R32F ? gl.NEAREST : gl.LINEAR, gl.CLAMP_TO_EDGE);
    gl.bindFramebuffer(gl.FRAMEBUFFER, f); gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, t, 0);
    if (depth) { const d = gl.createRenderbuffer(); spent.push(() => gl.deleteRenderbuffer(d)); gl.bindRenderbuffer(gl.RENDERBUFFER, d); gl.renderbufferStorage(gl.RENDERBUFFER, gl.DEPTH_COMPONENT24, w, h); gl.framebufferRenderbuffer(gl.FRAMEBUFFER, gl.DEPTH_ATTACHMENT, gl.RENDERBUFFER, d); }
    return { t, f, w, h };
  }
  const pick = (p, n, unit, t) => { if (!p.u(n)) return; gl.activeTexture(gl.TEXTURE0 + unit); gl.bindTexture(gl.TEXTURE_2D, t); gl.uniform1i(p.u(n), unit); };
  // Matrices as columns.
  const mul = (a, b) => { const o = new Array(16).fill(0); for (let c = 0; c < 4; c++) for (let r = 0; r < 4; r++) for (let k = 0; k < 4; k++) o[c * 4 + r] += a[k * 4 + r] * b[c * 4 + k]; return o; };
  const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]], norm = a => { const l = Math.hypot(...a) || 1; return a.map(v => v / l); };
  /// Unity's cameras look along -Z once they're matrices.
  const viewOf = (at, X, Y, Z) => [X[0], Y[0], -Z[0], 0, X[1], Y[1], -Z[1], 0, X[2], Y[2], -Z[2], 0, -dot(X, at), -dot(Y, at), dot(Z, at), 1];
  const lens = (fov, aspect, n, f) => { const t = 1 / Math.tan(fov * Math.PI / 360); return [t / aspect, 0, 0, 0, 0, t, 0, 0, 0, 0, -(f + n) / (f - n), -1, 0, 0, -2 * f * n / (f - n), 0]; };
  const inverse = m => { const x = m.slice(0, 3), y = m.slice(4, 7), z = m.slice(8, 11), d = 1 / (dot(x, cross(y, z)) || 1e-9), a = cross(y, z).map(v => v * d), b = cross(z, x).map(v => v * d), c = cross(x, y).map(v => v * d), at = m.slice(12, 15); return [a[0], b[0], c[0], 0, a[1], b[1], c[1], 0, a[2], b[2], c[2], 0, -dot(a, at), -dot(b, at), -dot(c, at), 1]; };

  window.shot = async name => {
    const s = await (await fetch(`work/${name}.scene.json`)).json();
    if (!bins[s.bin]) { const bytes = await get(s.bin + '.scene.bin'), all = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER, all); gl.bufferData(gl.ARRAY_BUFFER, bytes, gl.STATIC_DRAW); bins[s.bin] = { bytes, all, made: [] }; }
    const { bytes: bin, all, made } = bins[s.bin];
    const meshes = s.meshes.map((m, k) => made[k] || (made[k] = (() => { const a = gl.createVertexArray(); gl.bindVertexArray(a); gl.bindBuffer(gl.ARRAY_BUFFER, all); [[3, 0], [3, 12], [4, 24]].forEach(([n, o], i) => { gl.enableVertexAttribArray(i); gl.vertexAttribPointer(i, n, gl.FLOAT, false, 40, m.points + o); }); gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, new Uint8Array(bin, m.index, m.corners * 4), gl.STATIC_DRAW); gl.bindVertexArray(null); return { a, corners: m.corners }; })()));
    const kinds = { NightStone: 0, NightHide: 1, NightPlants: 2, Lit: 3, Standard: 3 }, solid = s.things.filter(o => o.look in kinds), clear = s.things.filter(o => !(o.look in kinds));
    for (const o of s.things) { const m = o.at, X = m.slice(0, 3), Y = m.slice(4, 7), Z = m.slice(8, 11); o.turn = [...cross(Y, Z), ...cross(Z, X), ...cross(X, Y)]; o.flip = dot(X, cross(Y, Z)) < 0; o.back = inverse(m); }
    const show = (o, p) => { gl.uniformMatrix4fv(p.u('unity_ObjectToWorld'), false, o.at); if (p.u('unity_WorldToObject')) gl.uniformMatrix4fv(p.u('unity_WorldToObject'), false, o.back); if (p.u('turn')) gl.uniformMatrix3fv(p.u('turn'), false, o.turn); if (p.u('_Color')) gl.uniform4f(p.u('_Color'), ...tones(o.color), o.color[3]); if (p.u('look')) gl.uniform1i(p.u('look'), kinds[o.look] ?? 9); gl.bindVertexArray(meshes[o.mesh].a); gl.frontFace(o.flip ? gl.CCW : gl.CW); gl.drawElements(gl.TRIANGLES, meshes[o.mesh].corners, gl.UNSIGNED_INT, 0); };
    /// Unity counts corners the other way round.
    function shadows(view, size, layers) {
      const to = sheet(size, size, gl.R32F, true); gl.viewport(0, 0, size, size); gl.clearColor(1, 1, 1, 1); gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT); gl.enable(gl.DEPTH_TEST); gl.depthMask(true); gl.disable(gl.BLEND); gl.disable(gl.CULL_FACE);
      const p = programs.deep; gl.useProgram(p.p); gl.uniformMatrix4fv(p.u('view'), false, view); gl.uniform1i(p.u('map'), 1); gl.uniform4f(p.u('_Time'), s.time / 20, s.time, s.time * 2, s.time * 3); for (const o of solid) if (o.casts && layers >> o.layer & 1) show(o, p); return to;
    }
    const suns = s.lights.filter(l => l.type === 'Directional'), torches = s.lights.filter(l => l.type === 'Spot'), lamps = s.lights.filter(l => l.type === 'Point').slice(0, 16), power = l => l.color.slice(0, 3).map(v => tone(v * l.power[0]));
    const words = draw(s.ink), ink = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, ink); gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, true); gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL, true); gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA8, gl.RGBA, gl.UNSIGNED_BYTE, words); gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, false); gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL, false); set(ink, gl.LINEAR, gl.CLAMP_TO_EDGE); spent.push(() => gl.deleteTexture(ink));
    for (const e of s.eyes) {
      const w = Math.round(e.part[2] * W), h = H, m = e.at, eye = m.slice(12, 15), X = norm(m.slice(0, 3)), Y = norm(m.slice(4, 7)), Z = norm(m.slice(8, 11)), V = viewOf(eye, X, Y, Z), P = lens(e.fov, w / h, e.near[0], e.far[0]), VP = mul(P, V), seen = o => e.mask >> o.layer & 1;
      const sunMaps = suns.map(l => { const z = l.way, x = norm(cross([0, 1, 0], z)), y = cross(z, x), R = 32, v = viewOf([-z[0] * 80, -z[1] * 80, -z[2] * 80], x, y, z); const view = mul([1 / R, 0, 0, 0, 0, 1 / R, 0, 0, 0, 0, -2 / 160, 0, 0, 0, -1, 1], v); return { view, map: shadows(view, 4096, e.mask) }; });
      const T = torches[0], torch = T && (() => { const z = T.way, y = T.up, x = cross(y, z), view = mul(lens(T.angle, 1, .1, T.range), viewOf(T.at, x, y, z)); return { view, map: shadows(view, 2048, e.mask & T.mask) }; })();
      const deep = sheet(w, h, gl.R32F, true), four = 2, light = sheet(w * four, h * four, gl.RGBA16F, true), common = p => { gl.useProgram(p.p); for (const [n, v] of [['view', VP], ['UNITY_MATRIX_V', V], ['UNITY_MATRIX_P', P]]) if (p.u(n)) gl.uniformMatrix4fv(p.u(n), false, v); gl.uniform3fv(p.u('_WorldSpaceCameraPos'), eye); gl.uniform3f(p.u('viewBack'), -Z[0], -Z[1], -Z[2]); gl.uniform4f(p.u('_Time'), s.time / 20, s.time, s.time * 2, s.time * 3); gl.uniform4f(p.u('_ScreenParams'), w, h, 1 + 1 / w, 1 + 1 / h); gl.uniform4f(p.u('unity_FogParams'), s.thick[0] / Math.sqrt(Math.LN2), 0, 0, 0); gl.uniform4f(p.u('unity_FogColor'), ...tones(s.fog), 1); pick(p, '_NightNoise', 0, noise); pick(p, '_CameraDepthTexture', 1, deep.t); };
      gl.bindFramebuffer(gl.FRAMEBUFFER, deep.f); gl.viewport(0, 0, w, h); gl.clearColor(1000, 0, 0, 1); gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT); gl.enable(gl.DEPTH_TEST); gl.enable(gl.CULL_FACE); gl.cullFace(gl.BACK);
      let p = programs.deep; common(p); gl.uniform1i(p.u('map'), 0); gl.uniform3fv(p.u('eye'), eye); gl.uniform3fv(p.u('ahead'), Z); for (const o of solid) if (seen(o)) { if (o.look === 'NightPlants') gl.disable(gl.CULL_FACE); else gl.enable(gl.CULL_FACE); show(o, p); }
      gl.bindFramebuffer(gl.FRAMEBUFFER, light.f); gl.viewport(0, 0, light.w, light.h); gl.clearColor(...tones(e.back), 1); gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
      p = programs.lit; common(p);
      gl.uniform1i(p.u('suns'), suns.length); suns.forEach((l, i) => { gl.uniform3fv(p.u(`sunWay[${i}]`), l.way); gl.uniform3fv(p.u(`sunColor[${i}]`), power(l)); gl.uniform1f(p.u(`sunDark[${i}]`), l.dark); gl.uniformMatrix4fv(p.u(`sunView[${i}]`), false, sunMaps[i].view); pick(p, 'sunMap' + i, 2 + i, sunMaps[i].map.t); }); if (suns.length < 2) pick(p, 'sunMap1', 3, sunMaps[0] ? sunMaps[0].map.t : deep.t); if (!suns.length) pick(p, 'sunMap0', 2, deep.t);
      gl.uniform1i(p.u('lamps'), lamps.length); lamps.forEach((l, i) => { gl.uniform4f(p.u(`lampAt[${i}]`), ...l.at, l.range); gl.uniform4f(p.u(`lampColor[${i}]`), ...power(l), 1); });
      gl.uniform4f(p.u('torchAt'), ...(T ? [...T.at, T.range] : [0, 0, 0, 0])); if (T) { gl.uniform3fv(p.u('torchWay'), T.way); gl.uniform3fv(p.u('torchColor'), power(T)); gl.uniform1f(p.u('torchCos'), Math.cos(T.angle * Math.PI / 360)); gl.uniformMatrix4fv(p.u('torchView'), false, torch.view); } pick(p, 'torchMap', 4, T ? torch.map.t : deep.t);
      gl.uniform3fv(p.u('airSky'), tones(s.sky)); gl.uniform3fv(p.u('airSide'), tones(s.side)); gl.uniform3fv(p.u('airGround'), tones(s.ground));
      for (const o of solid) if (seen(o)) { if (o.look === 'NightPlants') gl.disable(gl.CULL_FACE); else gl.enable(gl.CULL_FACE); gl.uniform1f(p.u('_Kind'), o.kind[0]); gl.uniform1f(p.u('_Glossiness'), o.kind[1]); gl.uniform1f(p.u('_Metallic'), o.kind[2]); gl.uniform1i(p.u('receives'), 1); show(o, p); }
      // The sky, then whatever can be seen through, by its place in the queue and from the back.
      const queue = { NightSky: 0, GroundMist: 1, 'Sprites/Default': 2, LightBeam: 3, SoftSmoke: 4, SoftGlow: 5 }, programOf = { NightSky: 'Sky', GroundMist: 'Mist', LightBeam: 'Beam', SoftSmoke: 'Smoke', SoftGlow: 'Glow', 'Sprites/Default': 'flat' }, far = o => dot(Z, [o.at[12] - eye[0], o.at[13] - eye[1], o.at[14] - eye[2]]);
      gl.depthMask(false); gl.enable(gl.BLEND);
      for (const o of clear.filter(seen).sort((a, b) => queue[a.look] - queue[b.look] || far(b) - far(a))) {
        if (!(o.look in queue)) throw 'What is ' + o.look; p = programs[programOf[o.look]]; common(p); gl.enable(gl.DEPTH_TEST); gl.disable(gl.CULL_FACE);
        if (o.look === 'NightSky') { gl.disable(gl.BLEND); gl.depthFunc(gl.LEQUAL); const at = [...o.at]; at[0] = at[5] = at[10] = e.far[0]; show({ ...o, at }, p); gl.enable(gl.BLEND); continue; }
        if (o.look === 'GroundMist' || o.look === 'LightBeam') { gl.disable(gl.DEPTH_TEST); gl.enable(gl.CULL_FACE); gl.cullFace(gl.FRONT); }
        if (o.look === 'LightBeam' || o.look === 'SoftGlow') gl.blendFunc(gl.ONE, gl.ONE); else if (o.look === 'Sprites/Default') gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_ALPHA); else gl.blendFuncSeparate(gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA, gl.ONE, gl.ONE);
        show(o, p); gl.cullFace(gl.BACK);
      }
      gl.depthMask(true); gl.disable(gl.BLEND); gl.disable(gl.DEPTH_TEST); gl.disable(gl.CULL_FACE); { const none = gl.createVertexArray(); gl.bindVertexArray(none); spent.push(() => gl.deleteVertexArray(none)); }
      const pass = (p, to, from) => { gl.useProgram(p.p); gl.bindFramebuffer(gl.FRAMEBUFFER, to ? to.f : null); if (to) gl.viewport(0, 0, to.w, to.h); else gl.viewport(Math.round(e.part[0] * W), 0, w, h); pick(p, 'from', 0, from.t); if (p.u('texel')) gl.uniform2f(p.u('texel'), 1 / from.w, 1 / from.h); for (const [n, v] of Object.entries(e.film)) if (p.u(n)) gl.uniform4fv(p.u(n), v); pick(p, '_FilmInk', 1, ink); };
      // Smoothed edges.
      const small = sheet(w, h, gl.RGBA16F); { const q = programs.raw; gl.bindFramebuffer(gl.READ_FRAMEBUFFER, light.f); gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER, small.f); gl.blitFramebuffer(0, 0, light.w, light.h, 0, 0, w, h, gl.COLOR_BUFFER_BIT, gl.LINEAR); }
      if (raw) { pass(programs.raw, null, small); gl.drawArrays(gl.TRIANGLES, 0, 3); continue; }
      const chain = []; for (let i = 0; i < 6; i++) { const tall = Math.max(2, 540 >> i), to = sheet(Math.max(2, Math.round(tall * w / h)), tall, gl.RGBA16F); pass(i ? programs.less : programs.first, to, i ? chain[i - 1] : small); gl.drawArrays(gl.TRIANGLES, 0, 3); chain.push(to); }
      pass(programs.film, null, small); [0, 1, 3, 5].forEach((k, i) => pick(programs.film, '_FilmSoft' + (i + 1), 2 + i, chain[k].t)); gl.drawArrays(gl.TRIANGLES, 0, 3);
    }
    const err = gl.getError(); if (err) throw 'gl ' + err;
    gl.bindFramebuffer(gl.FRAMEBUFFER, null); gl.bindVertexArray(null); spent.splice(0).forEach(f => f());
    const o = new OffscreenCanvas(W, H); o.getContext('2d').drawImage(canvas, 0, 0); const done = draw(s.shown, o), blob = await done.convertToBlob({ type: 'image/png' }), bytes = new Uint8Array(await blob.arrayBuffer()); let text = ''; for (let i = 0; i < bytes.length; i += 32768) text += String.fromCharCode(...bytes.subarray(i, i + 32768)); return btoa(text);
  };
}

(async () => {
  const names = fs.readdirSync(work).filter(f => f.endsWith('.scene.json')).map(f => f.slice(0, -11)).filter(n => !only.length || only.includes(n));
  const html = `<link rel=icon href=data:,><style>${['NewRocker-Regular', 'Federant-Regular'].map(f => `@font-face{font-family:"${f}";src:url(fonts/${f}.ttf)}`).join('')}</style><canvas width=${W} height=${H}></canvas>`;
  const server = http.createServer((q, a) => { const u = decodeURIComponent(q.url.split('?')[0]), dir = u.startsWith('/work/') ? work : u.startsWith('/fonts/') ? path.join(assets, 'Fonts') : null; if (!dir) { a.setHeader('content-type', 'text/html'); return a.end(html); } fs.readFile(path.join(dir, path.basename(u)), (e, d) => { if (e) a.statusCode = 404; a.end(d); }); }).listen(0, '127.0.0.1');
  await new Promise(r => server.on('listening', r));
  const browser = await chromium.launch({ args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  try {
    // A page is good for a few dozen pictures, so that a film doesn't load everything anew for each.
    const todo = [...names].sort(), one = async () => { for (let page, left = 0, name; (name = todo.shift());) {
      if (!left--) {
        if (page) await page.close();
        left = 39; page = await browser.newPage(); page.on('pageerror', e => console.error(e)); page.on('console', m => m.type() === 'error' && console.error(m.text())); page.setDefaultTimeout(280000);
        await page.goto(`http://127.0.0.1:${server.address().port}/`); await page.evaluate(`(${start})(${JSON.stringify(shaders)}, ${W}, ${H}, ${linear}, ${raw})`);
      }
      fs.writeFileSync(path.join(work, name + (linear ? '-linear' : '') + (raw ? '-raw' : '') + '.png'), Buffer.from(await page.evaluate(`shot(${JSON.stringify(name)})`), 'base64')); console.log(name);
    } };
    await Promise.all([one(), one(), one()]);
  } finally { await browser.close(); server.close(); }
})().catch(e => { console.error(e); process.exit(1); });
