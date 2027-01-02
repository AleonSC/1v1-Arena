// Draws what Frames.cs wrote down, in Chromium: node see.js [width] [height] [name ...]. Pictures go to Art/Skysunder/work/<name>.png.
// The game's own shaders do it. They are compiled as they are, by a real HLSL compiler, so what's wrong with one shows up here:
//   apt-get install glslang-tools spirv-cross
// PART=1/4 draws every fourth picture from the second on, HUD=0 leaves out the HUD. Not in it: shaking, and the clock at the top (only where it will be).
const fs = require('fs'), path = require('path'), http = require('http'), { execFileSync } = require('child_process'), { chromium } = require('playwright');
const root = path.join(__dirname, '..', '..'), work = path.join(root, 'Art', 'Skysunder', 'work'), assets = path.join(root, 'Assets', 'Resources');
const W = +process.argv[2] || 1280, H = +process.argv[3] || 720, only = process.argv.slice(4).map(n => n.split(':')[0]), [PART, PARTS] = (process.env.PART || '0/1').split('/').map(Number), HUD = process.env.HUD !== '0';

// ---------------------------------------------------------------- from Unity's HLSL to WebGL

const unity = `
#define UNITY_COLORSPACE_GAMMA 1
#define fixed float
#define fixed4 float4
#define half float
#define half2 float2
#define half3 float3
#define half4 float4
#define half3x3 float3x3
#define fixed3 float3
#define fixed2 float2
#define UNITY_DECLARE_DEPTH_TEXTURE(n) sampler2D n;
#define SAMPLE_DEPTH_TEXTURE(n, uv) tex2D(n, uv).r
#define Linear01Depth(z) (z)
float4x4 unity_ObjectToWorld, UNITY_MATRIX_VP, UNITY_MATRIX_V, UNITY_MATRIX_P; float4 unity_WorldTransformParams, _ScreenParams, _Time, _ZBufferParams; float3 _WorldSpaceCameraPos;
float4 UnityObjectToClipPos(float4 p) { return mul(UNITY_MATRIX_VP, mul(unity_ObjectToWorld, float4(p.xyz, 1.0))); }
float3 UnityObjectToWorldNormal(float3 n) { return normalize(mul((float3x3)unity_ObjectToWorld, n)); }
float3 UnityObjectToWorldDir(float3 n) { return normalize(mul((float3x3)unity_ObjectToWorld, n)); }
float3 GammaToLinearSpace(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
float3 LinearToGammaSpace(float3 c) { return max(1.055 * pow(max(c, 0.0), 0.416666667) - 0.055, 0.0); }
float3 UnityWorldSpaceViewDir(float3 p) { return _WorldSpaceCameraPos - p; }
struct v2f_img { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
v2f_img vert_img(float4 vertex : POSITION, float2 uv : TEXCOORD0) { v2f_img o; o.pos = vertex; o.uv = uv; return o; }
`;
const read = f => f === 'UnityCG.cginc' ? unity : fs.readFileSync([path.join(assets, 'Skysunder', f), path.join(assets, f)].find(fs.existsSync), 'utf8').replace(/\r/g, '');
const taken = new Set();
function open(text) { return text.replace(/^[ \t]*#include "(.+?)"/gm, (_, f) => { if (taken.has(f)) return ''; taken.add(f); return open(read(f)); }); }

/// One entry point of one pass, as GLSL ES 3.
function compile(code, stage, entry, name) {
  code = code.replace('UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);', 'sampler2D _CameraDepthTexture;').replace(/SAMPLE_DEPTH_TEXTURE\((\w+), ([^;]*?)\)(?=\)| \+|;|\)\))/g, 'tex2D($1, $2).r');
  code = code.replace(/^\s*sampler2D ([^;]+);/gm, (_, n) => n.split(',').map(x => `Texture2D ${x.trim()}; SamplerState sampler${x.trim()};`).join(' '));
  code = code.replace(/\btex2D\((\w+),/g, '$1.Sample(sampler$1,').replace(/\btex2Dlod\((\w+), float4\((.+?), 0\.0, (.+?)\)\)/g, '$1.SampleLevel(sampler$1, $2, $3)');
  code = code.replace(/(fixed|float) facing : VFACE\) : SV_Target\s*\{/g, 'bool facing_ : SV_IsFrontFace) : SV_Target { float facing = facing_ ? 1.0 : -1.0;').replace(/ArtBump\(sampler2D heights,/, 'ArtBump(Texture2D heights, SamplerState samplerheights,').replace(/ArtBump\(_MainTex,/, 'ArtBump(_MainTex, sampler_MainTex,').replace(/^#pragma.*$/gm, '');
  const tmp = path.join(work, 'shaders' + PART), file = path.join(tmp, `${name}.${stage}`); fs.mkdirSync(tmp, { recursive: true }); fs.writeFileSync(file + '.hlsl', code);
  const run = (c, a) => { try { return execFileSync(c, a, { encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] }); } catch (e) { throw new Error(`${name} ${stage}:\n` + (e.stdout + e.stderr).split('\n').filter(l => /ERROR|rror/.test(l)).slice(0, 12).join('\n') + `\nin ${file}.hlsl`); } };
  run('glslangValidator', ['-D', '-V', '--amb', '--aml', '-S', stage, '-e', entry, '-o', file + '.spv', file + '.hlsl']);
  let out = run('spirv-cross', [file + '.spv', '--version', '310', '--es']);
  out = out.replace('#version 310 es', '#version 300 es').replace(/precision mediump float;/, 'precision highp float;').replace(/\b(mediump|lowp) /g, 'highp ').replace(/layout\(binding = \d+, std140\)/g, 'layout(std140)').replace(/layout\(binding = \d+\) /g, '');
  const way = stage === 'vert' ? 'out' : 'in', names = [];
  out = out.replace(new RegExp(`layout\\(location = (\\d+)\\) (flat |)${way} (.*?) (\\w+);`, 'g'), (_, n, flat, t, v) => { names.push([v, 'vary' + n]); return `${flat}${way} ${t} vary${n};`; });
  for (const [a, b] of names) out = out.replace(new RegExp(`\\b${a}\\b`, 'g'), b);
  if (stage === 'vert' && !/highp float/.test(out.slice(0, 200))) out = out.replace('#version 300 es', '#version 300 es\nprecision highp float; precision highp int;');
  return out;
}
function shader(file) {
  taken.clear();
  const s = fs.readFileSync(path.join(assets, file === 'ArenaPost' ? '' : 'Skysunder', file + '.shader'), 'utf8').replace(/\r/g, ''), shared = (s.match(/CGINCLUDE([\s\S]*?)ENDCG/) || ['', ''])[1], head = open(shared), before = new Set(taken);
  // What the whole of it says, and then each pass.
  const state = t => { const g = k => (t.match(new RegExp(`\\b${k} (\\S+)`)) || [])[1], o = {}; if (g('Cull')) o.cull = g('Cull'); if (g('ZWrite')) o.write = g('ZWrite') === 'On'; if (/\bBlend One OneMinusSrcAlpha/.test(t)) o.blend = true; const m = t.match(/Stencil \{(.*?)\}/); if (m) o.stencil = m[1]; return o; };
  const plain = s.replace(/CGINCLUDE[\s\S]*?ENDCG/, '').replace(/\/\/.*$/gm, l => /#/.test(l) ? l : ''), all = state(plain.slice(0, plain.search(/\bPass\b\s*\{/))), [, q, more] = plain.match(/"Queue" = "(\w+)([+-]\d+)?"/) || [];
  const queue = ({ Background: 1000, Geometry: 2000, Transparent: 3000 }[q] || 2000) + +(more || 0);
  return [...plain.matchAll(/\bPass\s*\{([\s\S]*?)CGPROGRAM([\s\S]*?)ENDCG/g)].map(([, own, body], i) => {
    taken.clear(); for (const t of before) taken.add(t);
    const v = body.match(/#pragma vertex (\w+)/)[1], f = body.match(/#pragma fragment (\w+)/)[1], code = head + open(body);
    // Which of the model's numbers go where: the order of the struct that the vertex shader takes.
    const type = (code.match(new RegExp(`\\b${v}\\((\\w+) \\w+\\)`)) || [])[1], fields = type ? [...code.match(new RegExp(`struct ${type}\\s*\\{([\\s\\S]*?)\\}`))[1].matchAll(/: (\w+)\s*;/g)].map(m => m[1]) : [...code.match(new RegExp(`\\b${v}\\(([^)]*)\\)`))[1].matchAll(/: (\w+)/g)].map(m => m[1]);
    return { vert: compile(code, 'vert', v, file + i), frag: compile(code, 'frag', f, file + i), fields, queue, ...all, ...state(own) };
  });
}

// ---------------------------------------------------------------- in the browser

async function page_(shaders, W_, H, HUD) {
  let W = W_;
  const [picture, words] = document.querySelectorAll('canvas'), gl = picture.getContext('webgl2', { antialias: false, preserveDrawingBuffer: true, stencil: true }), get = async f => (await fetch('work/' + f)).arrayBuffer();
  if (!gl.getExtension('EXT_color_buffer_float')) throw 'no float pictures';
  gl.getExtension('OES_texture_float_linear');
  const [shots, kept, made] = await Promise.all([get('shots.json').then(b => JSON.parse(new TextDecoder().decode(b))), get('models.bin'), get('made.bin')]);
  function program({ vert, frag, ...how }) {
    const p = gl.createProgram();
    for (const [t, s] of [[gl.VERTEX_SHADER, vert], [gl.FRAGMENT_SHADER, frag]]) { const h = gl.createShader(t); gl.shaderSource(h, s); gl.compileShader(h); if (!gl.getShaderParameter(h, gl.COMPILE_STATUS)) throw gl.getShaderInfoLog(h) + s; gl.attachShader(p, h); }
    gl.linkProgram(p); if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw gl.getProgramInfoLog(p);
    const block = gl.getUniformBlockIndex(p, '_Global'), at = {}, pictures = {}; let size = 0, buffer = null;
    if (block !== gl.INVALID_INDEX) {
      size = gl.getActiveUniformBlockParameter(p, block, gl.UNIFORM_BLOCK_DATA_SIZE); const ids = gl.getActiveUniformBlockParameter(p, block, gl.UNIFORM_BLOCK_ACTIVE_UNIFORM_INDICES), q = k => gl.getActiveUniforms(p, ids, k), off = q(gl.UNIFORM_OFFSET), step = q(gl.UNIFORM_ARRAY_STRIDE), row = q(gl.UNIFORM_IS_ROW_MAJOR);
      [...ids].forEach((id, i) => { const u = gl.getActiveUniform(p, id); at[u.name.replace(/^.*?\./, '').replace('[0]', '')] = { off: off[i] / 4, step: step[i] / 4, row: row[i], n: u.size, type: u.type }; });
      buffer = gl.createBuffer(); gl.uniformBlockBinding(p, block, 0);
    }
    for (let i = 0; i < gl.getProgramParameter(p, gl.ACTIVE_UNIFORMS); i++) { const u = gl.getActiveUniform(p, i), m = u.name.match(/^SPIRV_Cross_Combined(\w+?)sampler\1$/); if (m) pictures[m[1]] = gl.getUniformLocation(p, u.name); }
    return { ...how, p, at, pictures, size, buffer, data: new Float32Array(size / 4) };
  }
  const programs = {}; for (const [n, s] of Object.entries(shaders)) programs[n] = s.map(program);

  const wide = { [gl.FLOAT]: 1, [gl.FLOAT_VEC2]: 2, [gl.FLOAT_VEC3]: 3, [gl.FLOAT_VEC4]: 4 };
  function use(q, values, pictures) {
    gl.useProgram(q.p); q.data.fill(0);
    for (const [name, u] of Object.entries(q.at)) {
      const v = values[name]; if (!v) continue;
      if (u.type === gl.FLOAT_MAT4) { for (let r = 0; r < 4; r++) for (let c = 0; c < 4; c++) q.data[u.off + (u.row ? c * 4 + r : r * 4 + c)] = v[c * 4 + r]; }
      else for (let i = 0; i < u.n && i * 4 < Math.max(v.length, 1); i++) for (let k = 0; k < wide[u.type]; k++) q.data[u.off + i * u.step + k] = v[(u.n > 1 ? i * 4 : 0) + k] || 0;
    }
    if (q.buffer) { gl.bindBufferBase(gl.UNIFORM_BUFFER, 0, q.buffer); gl.bufferData(gl.UNIFORM_BUFFER, q.data, gl.DYNAMIC_DRAW); }
    let unit = 0; for (const [name, l] of Object.entries(q.pictures)) { gl.activeTexture(gl.TEXTURE0 + unit); gl.bindTexture(gl.TEXTURE_2D, pictures[name] || black); gl.uniform1i(l, unit++); }
  }
  const one = c => { const t = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, t); gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA8, 1, 1, 0, gl.RGBA, gl.UNSIGNED_BYTE, new Uint8Array(c)); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.NEAREST); return t; };
  const black = one([0, 0, 0, 255]), white = one([255, 255, 255, 255]);
  const quad = gl.createVertexArray(); gl.bindVertexArray(quad); gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 0, 1, 0, 0, 3, -1, 0, 1, 2, 0, -1, 3, 0, 1, 0, 2]), gl.STATIC_DRAW); gl.enableVertexAttribArray(0); gl.vertexAttribPointer(0, 4, gl.FLOAT, false, 24, 0); gl.enableVertexAttribArray(1); gl.vertexAttribPointer(1, 2, gl.FLOAT, false, 24, 16);
  function sheet(w, h, { format = gl.RGBA16F, samples = 0, wrap = gl.CLAMP_TO_EDGE } = {}) {
    const f = gl.createFramebuffer(); gl.bindFramebuffer(gl.FRAMEBUFFER, f); let t = null; const extra = [];
    if (samples) for (const [k, at] of [[format, gl.COLOR_ATTACHMENT0], [gl.DEPTH24_STENCIL8, gl.DEPTH_STENCIL_ATTACHMENT]]) { const r = gl.createRenderbuffer(); gl.bindRenderbuffer(gl.RENDERBUFFER, r); gl.renderbufferStorageMultisample(gl.RENDERBUFFER, samples, k, w, h); gl.framebufferRenderbuffer(gl.FRAMEBUFFER, at, gl.RENDERBUFFER, r); extra.push(r); }
    else { t = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, t); gl.texStorage2D(gl.TEXTURE_2D, 1 + (wrap === gl.REPEAT ? Math.log2(w) : 0), format, w, h); for (const [k, v] of [[gl.TEXTURE_MIN_FILTER, wrap === gl.REPEAT ? gl.LINEAR_MIPMAP_LINEAR : gl.LINEAR], [gl.TEXTURE_MAG_FILTER, gl.LINEAR], [gl.TEXTURE_WRAP_S, wrap], [gl.TEXTURE_WRAP_T, wrap]]) gl.texParameteri(gl.TEXTURE_2D, k, v); gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, t, 0); }
    return { t, f, w, h, free() { gl.deleteFramebuffer(f); if (t) gl.deleteTexture(t); extra.forEach(r => gl.deleteRenderbuffer(r)); } };
  }
  /// Graphics.Blit
  function blit(q, from, to, values = {}, pictures = {}, add = false) {
    gl.bindFramebuffer(gl.FRAMEBUFFER, to ? to.f : null); gl.viewport(0, 0, to ? to.w : W, to ? to.h : H); for (const k of [gl.DEPTH_TEST, gl.CULL_FACE, gl.BLEND, gl.STENCIL_TEST, gl.POLYGON_OFFSET_FILL]) gl.disable(k); if (add) { gl.enable(gl.BLEND); gl.blendFunc(gl.ONE, gl.ONE); }
    use(q, { ...values, _MainTex_TexelSize: [1 / from.w, 1 / from.h, from.w, from.h], _ScreenParams: [W, H, 1 + 1 / W, 1 + 1 / H] }, { ...pictures, _MainTex: from.t }); gl.bindVertexArray(quad); gl.drawArrays(gl.TRIANGLES, 0, 3);
  }

  const loaded = { black, white };
  async function load(name) {
    if (loaded[name]) return;
    const i = new Image(); i.src = 'res/' + name + '.png'; await i.decode(); const b = await createImageBitmap(i, { premultiplyAlpha: 'none', colorSpaceConversion: 'none', imageOrientation: 'flipY' }), t = gl.createTexture();
    gl.bindTexture(gl.TEXTURE_2D, t); gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, b); for (const [k, v] of [[gl.TEXTURE_MIN_FILTER, gl.LINEAR], [gl.TEXTURE_MAG_FILTER, gl.LINEAR], [gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE], [gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE]]) gl.texParameteri(gl.TEXTURE_2D, k, v); loaded[name] = t;
  }

  // Meshes: where each of a shader's inputs is, in numbers from the start of a corner.
  const places = { kept: { POSITION: [0, 3], NORMAL: [3, 3], TANGENT: [6, 4], TEXCOORD0: [10, 2], TEXCOORD1: [12, 2], COLOR: [14, 4] }, made: { POSITION: [0, 3], COLOR: [3, 4], TEXCOORD0: [7, 4], TEXCOORD1: [11, 4], TEXCOORD2: [15, 4], TEXCOORD3: [19, 4], TEXCOORD4: [23, 4], NORMAL: [27, 3] } }, buffers = {};
  function mesh(o) {
    const d = o.data, key = d.made ? null : d.points; let b = key === null ? null : buffers[key];
    const bin = d.made ? made : kept, n = d.made ? 30 : d.wide, corners = d.parts.reduce((a, c) => a + c, 0);
    if (!b) { b = { v: gl.createBuffer(), i: gl.createBuffer(), n, place: places[d.made ? 'made' : 'kept'] }; gl.bindVertexArray(null); gl.bindBuffer(gl.ARRAY_BUFFER, b.v); gl.bufferData(gl.ARRAY_BUFFER, new Uint8Array(bin, d.points, d.count * n * 4), gl.DYNAMIC_DRAW); gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, b.i); gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, new Uint8Array(bin, d.index, corners * 4), gl.STATIC_DRAW); if (key !== null) buffers[key] = b; }
    return b;
  }

  function hud(told) {
    const c = words.getContext('2d'), rgba = (v, a = 1) => `rgba(${v.slice(0, 3).map(k => Math.round(Math.min(1, k) * 255))},${v[3] * a})`; c.setTransform(W_ / 1920, 0, 0, H / 1080, 0, 0); c.clearRect(0, 0, 1920, 1080);
    c.fillStyle = 'rgba(0,0,0,.25)'; c.fillRect(960 - 330, 0, 660, 100); // where the game has its clock
    for (const o of told) {
      let [x, y, w, h] = o.r; c.save(); c.fillStyle = rgba(o.c);
      const mx = x + w / 2, my = y + h / 2;
      if (o.what === 'fill') c.fillRect(x, y, w, h);
      else if (o.what === 'slab') { const k = Math.min(Math.abs(o.lean), w / 2), a = o.lean >= 0 ? k : 0, b = k - a; c.beginPath(); c.moveTo(x + a, y); c.lineTo(x + w - b, y); c.lineTo(x + w - a, y + h); c.lineTo(x + b, y + h); c.fill(); }
      else if (o.what === 'title') { const left = /Left/.test(o.align), right = /Right/.test(o.align); c.font = `italic ${o.size}px Dela`; c.textBaseline = 'alphabetic'; c.textAlign = left ? 'left' : right ? 'right' : 'center'; c.fillText(o.text, left ? x : right ? x + w : mx, (/Upper/.test(o.align) ? y + o.size * .6 : my) + o.size * .33); }
      else if (o.what === 'panel') { c.beginPath(); c.roundRect(x, y, w, h, Math.min(14, h / 3)); c.fill(); }
      else if (o.what === 'circle') { c.beginPath(); c.arc(mx, my, w / 2, 0, 7); c.fill(); }
      else if (o.what === 'glow') { c.translate(mx, my); c.scale(w / 2, h / 2); const g = c.createRadialGradient(0, 0, 0, 0, 0, 1); for (let i = 0; i <= 8; i++) g.addColorStop(i / 8, rgba(o.c, (1 - i / 8) ** 2)); c.fillStyle = g; c.fillRect(-1, -1, 2, 2); }
      else if (o.what === 'vignette') { c.translate(mx, my); c.scale(w / 2, h / 2); const g = c.createRadialGradient(0, 0, .5, 0, 0, 1.42); g.addColorStop(0, rgba(o.c, 0)); g.addColorStop(1, rgba(o.c)); c.fillStyle = g; c.fillRect(-1, -1, 2, 2); }
      else if (o.what === 'image') { const i = images[o.text], k = document.createElement('canvas'); k.width = i.width; k.height = i.height; const q = k.getContext('2d'); q.drawImage(i, 0, 0); q.globalCompositeOperation = 'multiply'; q.fillStyle = rgba([...o.c.slice(0, 3), 1]); q.fillRect(0, 0, k.width, k.height); q.globalCompositeOperation = 'destination-in'; q.drawImage(i, 0, 0); c.globalAlpha = o.c[3]; c.drawImage(k, x, y, w, h); }
      else {
        const left = /Left/.test(o.align), right = /Right/.test(o.align); c.font = `${o.what === 'text' ? '' : 'bold '}${o.size}px Liberation Sans, Arial, sans-serif`; c.textBaseline = 'middle'; c.textAlign = left ? 'left' : right ? 'right' : 'center'; const at = left ? x : right ? x + w : mx;
        if (o.outline) { c.lineWidth = o.outline * 2; c.lineJoin = 'round'; c.strokeStyle = `rgba(0,0,0,${o.c[3] * .8})`; c.strokeText(o.text, at, my); } c.fillText(o.text, at, my);
      }
      c.restore();
    }
  }
  const dela = new FontFace('Dela', 'url(res/Fonts/DelaGothicOne-Regular.ttf)'); await dela.load(); document.fonts.add(dela);
  { const c = words.getContext('2d'); c.font = '100px Dela'; window.widths = {}; for (let k = 32; k < 127; k++) widths[String.fromCharCode(k)] = c.measureText(String.fromCharCode(k)).width / 100; }
  const images = {}; for (const s of shots) for (const o of s.hud) if (o.what === 'image' && !images[o.text]) { const i = new Image(); i.src = 'res/' + o.text + '.png'; await i.decode(); images[o.text] = i; }

  window.shot = async n => {
    const s = shots[n], left = Math.round(W_ * s.part[0]); W = Math.round(W_ * s.part[1]); for (const o of s.things) for (const k of o.skins) for (const p of Object.values(k.pictures)) await load(p); for (const p of Object.values(s.shared)) await load(p);
    const m = s.cam, t = 1 / Math.tan(s.fov * Math.PI / 360), near = s.near, far = s.far, axis = k => [m[k * 4], m[k * 4 + 1], m[k * 4 + 2]], eye = axis(3), X = axis(0), Y = axis(1), Z = axis(2), dot = a => -(a[0] * eye[0] + a[1] * eye[1] + a[2] * eye[2]), V = [], ax = t / (W / H), za = (far + near) / (far - near), zb = -2 * far * near / (far - near);
    for (let k = 0; k < 3; k++) V.push(X[k] * ax, Y[k] * t, Z[k] * za, Z[k]); V.push(dot(X) * ax, dot(Y) * t, dot(Z) * za + zb, dot(Z));
    const view = []; for (let k = 0; k < 3; k++) view.push(X[k], Y[k], -Z[k], 0); view.push(dot(X), dot(Y), -dot(Z), 1);
    const lens = [ax, 0, 0, 0, 0, t, 0, 0, 0, 0, -za, -1, 0, 0, zb, 0];
    const many = sheet(W, H, { samples: 4 }), source = sheet(W, H); gl.bindFramebuffer(gl.FRAMEBUFFER, many.f);
    gl.viewport(0, 0, W, H); gl.depthMask(true); gl.clearColor(...s.back); gl.clearStencil(0); gl.stencilMask(255); gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT | gl.STENCIL_BUFFER_BIT); gl.enable(gl.DEPTH_TEST); gl.frontFace(gl.CW); gl.depthFunc(gl.LEQUAL);
    const time = { _Time: [s.time / 20, s.time, s.time * 2, s.time * 3] }, draws = [];
    for (const o of s.things) o.skins.forEach((k, i) => draws.push({ o, k, i, queue: k.queue > 0 ? k.queue : programs[k.shader][0].queue }));
    draws.sort((a, b) => a.queue - b.queue || (a.queue > 2500 ? b.o.far - a.o.far : a.o.far - b.o.far));
    const ready = new Map();
    for (const { o, k, i } of draws) for (const q of programs[k.shader]) {
      if (!ready.has(o)) ready.set(o, mesh(o)); const b = ready.get(o), a = gl.createVertexArray(); gl.bindVertexArray(a); gl.bindBuffer(gl.ARRAY_BUFFER, b.v); gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, b.i);
      q.fields.forEach((f, l) => { const at = b.place[f]; if (at) { gl.enableVertexAttribArray(l); gl.vertexAttribPointer(l, at[1], gl.FLOAT, false, b.n * 4, at[0] * 4); } });
      if (q.cull === 'Off') gl.disable(gl.CULL_FACE); else { gl.enable(gl.CULL_FACE); gl.cullFace(q.cull === 'Front' ? gl.FRONT : gl.BACK); }
      if (q.blend) { gl.enable(gl.BLEND); gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_ALPHA); } else gl.disable(gl.BLEND);
      gl.depthMask(q.write !== false);
      if (q.stencil) { const ref = k.set._Who[0]; gl.enable(gl.STENCIL_TEST); gl.stencilFunc(/NotEqual/.test(q.stencil) ? gl.NOTEQUAL : gl.ALWAYS, ref, 255); gl.stencilOp(gl.KEEP, gl.KEEP, /Replace/.test(q.stencil) ? gl.REPLACE : gl.KEEP); } else gl.disable(gl.STENCIL_TEST);
      // More skins than parts: the last part again, as Unity does it.
      const part = Math.min(i, o.data.parts.length - 1);
      use(q, { ...s.known, ...time, ...k.set, unity_ObjectToWorld: o.turn, UNITY_MATRIX_VP: V, UNITY_MATRIX_V: view, UNITY_MATRIX_P: lens, unity_WorldTransformParams: [1, 1, 1, 1], _WorldSpaceCameraPos: eye, _ScreenParams: [W, H, 1 + 1 / W, 1 + 1 / H] }, {});
      gl.drawElements(gl.TRIANGLES, o.data.parts[part], gl.UNSIGNED_INT, o.data.parts.slice(0, part).reduce((x, c) => x + c, 0) * 4); gl.deleteVertexArray(a);
    }
    gl.depthMask(true); gl.disable(gl.STENCIL_TEST);
    for (const [o, b] of ready) if (o.data.made) { gl.deleteBuffer(b.v); gl.deleteBuffer(b.i); }
    gl.bindFramebuffer(gl.READ_FRAMEBUFFER, many.f); gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER, source.f); gl.blitFramebuffer(0, 0, W, H, 0, 0, W, H, gl.COLOR_BUFFER_BIT, gl.NEAREST);

    // PostFx.cs
    let seen = source; if (s.drawn) { const a = sheet(W, H); seen = sheet(W, H); blit(programs.SunderFrame[0], source, a); blit(programs.SunderFrame[1], a, seen, {}, { _Source: source.t }); a.free(); }
    const P = programs.ArenaPost, values = { ...time, _Dark: [1, 1, 1, 1], _Light: [1, 1, 1, 1] }; for (const [k, v] of Object.entries(s.post)) values[k] = [v];
    const chain = []; for (let i = 0, w = W >> 1, h = H >> 1; i < 5 && w >= 4 && h >= 4; i++, w >>= 1, h >>= 1) { chain.push(sheet(w, h)); blit(P[i ? 1 : 0], i ? chain[i - 1] : seen, chain[i], values); }
    for (let i = chain.length - 1; i > 0; i--) blit(P[2], chain[i], chain[i - 1], values, {}, true);
    blit(P[3], seen, null, values, { _BloomTex: chain[0].t, _ShaftTex: black, _OccludeTex: white });
    if (seen !== source) seen.free();
    [many, source, ...chain].forEach(x => x.free()); const err = gl.getError(); if (err) throw 'gl ' + err;
    hud(HUD ? s.hud : []);
    const out = document.createElement('canvas'); out.width = W_; out.height = H; const c = out.getContext('2d'); c.drawImage(picture, 0, 0, W, H, left, 0, W, H); c.drawImage(words, 0, 0); return out.toDataURL('image/png').slice(22);
  };
  return shots.map(s => s.name);
}

(async () => {
  const shaders = {}; for (const n of ['SunderBody', 'SunderLine', 'SunderStone', 'SunderSky', 'SunderGlow', 'SunderStorm', 'SunderFrame', 'ArenaPost']) shaders[n] = shader(n);
  if (only[0] === 'compile') return console.log('every shader compiles');
  const html = `<link rel=icon href=data:,><canvas width=${W} height=${H}></canvas><canvas width=${W} height=${H}></canvas>`;
  const server = http.createServer((q, a) => { const u = decodeURIComponent(q.url.split('?')[0]), f = u.startsWith('/work/') ? path.join(work, path.basename(u)) : u.startsWith('/res/') ? path.join(assets, path.normalize(u.slice(5))) : null; if (!f) { a.setHeader('content-type', 'text/html'); return a.end(html); } fs.readFile(f, (e, d) => { if (e) a.statusCode = 404; a.end(d); }); }).listen(0, '127.0.0.1');
  await new Promise(r => server.on('listening', r));
  const browser = await chromium.launch({ args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] }), page = await browser.newPage();
  page.on('pageerror', e => console.error(e)); page.on('console', m => m.type() === 'error' && console.error(m.text()));
  try {
    await page.goto(`http://127.0.0.1:${server.address().port}/`);
    const names = await page.evaluate(`(${page_})(${JSON.stringify(shaders)}, ${W}, ${H}, ${HUD})`);
    fs.writeFileSync(path.join(work, 'widths.json'), JSON.stringify(await page.evaluate('widths')));
    for (const [i, name] of names.entries()) if ((!only.length || only.some(o => name.startsWith(o))) && i % PARTS === PART) { fs.writeFileSync(path.join(work, name + '.png'), Buffer.from(await page.evaluate(`shot(${i})`), 'base64')); console.log(name); }
  } finally { await browser.close(); server.close(); }
})().catch(e => { console.error(String(e.message || e).slice(0, 3000)); process.exit(1); });
