// Draws what Frames.cs wrote down, in Chromium, with the game's own shaders moved over to WebGL: node see.js [width] [height] [scene ...].
// Pictures go to Art/TheCurse/work/<scene>.png. Not in it: sparks, and the scoreboard at the top.
const fs = require('fs'), path = require('path'), http = require('http'), { chromium } = require('playwright');
const root = path.join(__dirname, '..', '..'), work = path.join(root, 'Art', 'TheCurse', 'work'), assets = path.join(root, 'Assets', 'Resources');
const W = +process.argv[2] || 1280, H = +process.argv[3] || 720, only = process.argv.slice(4);

const read = f => fs.readFileSync(path.join(assets, f), 'utf8').replace(/\r/g, '');
const glsl = s => s.replace(/^#.*$/gm, l => /define CURSE_(LAMPS|TALL)/.test(l) ? l : '')
  .replace(/\bfloat([234])\b/g, 'vec$1').replace(/\blerp\b/g, 'mix').replace(/\bfrac\b/g, 'fract').replace(/\bfmod\b/g, 'mod').replace(/\batan2\b/g, 'atan')
  .replace(/\btex2Dlod\(/g, 'Look(').replace(/^sampler2D (.*?);/gm, 'uniform sampler2D $1;').replace(/^((?:vec4|float) _\w+(\[\w+\])?;)/gm, 'uniform $1');
const art = read('ArenaArt.cginc'), cut = (a, b) => art.slice(art.indexOf(a), art.indexOf(b));
const head = `#version 300 es
precision highp float; precision highp int; precision highp sampler2D;
#define saturate(x) clamp(x, 0.0, 1.0)
vec4 Look(sampler2D s, vec4 at) { return textureLod(s, at.xy, at.w); }
`;
const lit = head + glsl(cut('float ArtHash(', '// ---------------------------------------------------------------- colour')) + glsl(cut('float3 ArtLinear(', '/// Filmic curve')) + glsl(cut('struct ArtMatter', '/// How far inside a building'))
  + glsl(read('CurseLit.cginc')).replace('Look(_CurseRay, vec4(turn, (float(c) + 0.5) / 2.0, 0.0, 0.0))', 'texelFetch(_CurseRay, ivec2(int(turn * 1024.0) & 1023, c), 0)'); // some samplers aren't exact enough for this one
const tape = head + glsl(read('CurseTape.cginc'));
const shaders = {
  // The same as in CurseLit.shader and CurseTape.shader.
  houseV: `#version 300 es
precision highp float;
layout(location=0) in vec3 vertex; layout(location=1) in vec3 normal; layout(location=2) in vec4 uvs; layout(location=3) in vec4 col; layout(location=4) in vec4 ids; layout(location=5) in vec4 weights;
uniform mat4 vp, turns[64]; uniform bool skinned; uniform vec3 eye; uniform vec4 _Haunt; out vec3 world, nor; out vec4 uv, color;
void main() {
  mat4 m = skinned ? turns[int(ids.x)] * weights.x + turns[int(ids.y)] * weights.y + turns[int(ids.z)] * weights.z : turns[0];
  world = (m * vec4(vertex, 1)).xyz; gl_Position = vp * vec4(world, 1); world += (world - eye) * _Haunt.w; nor = normalize(mat3(m) * normal); uv = uvs; color = col;
}`,
  houseF: lit + `
in vec3 world, nor; in vec4 uv, color; uniform vec3 eye; out vec4 o;
void main() {
  if (_Haunt.y > 0.0) { vec2 at = vec2(world.x + world.z * 0.7, world.y * 0.6 - _CurseTime.x * 0.35) * 7.0; if (ArtFbm3(at) * 0.8 + 0.2 + world.y * 0.15 - _Haunt.y * 1.35 < 0.0) discard; }
  o = vec4(CurseSurface(world, eye, nor, uv, color, 1.0), 1);
}`,
  ghostF: lit + 'in vec3 world, nor; uniform vec3 eye; uniform vec4 echo; out vec4 o; void main() { o = vec4(CurseGhost(world, eye, nor, echo), 1); }', // CurseEcho.shader
  blitV: `#version 300 es
out vec2 uv; void main() { uv = vec2(gl_VertexID & 1, gl_VertexID >> 1) * 2.0; gl_Position = vec4(uv * 2.0 - 1.0, 0, 1); }`,
  lessF: tape + 'in vec2 uv; uniform sampler2D from; uniform vec2 texel; uniform float least; out vec4 o; void main() { o = vec4(TapeLess(from, uv, texel, least), 1); }',
  filmF: tape + 'in vec2 uv; uniform sampler2D from; out vec4 o; void main() { o = vec4(TapeFilm(from, uv), 1); }',
};
for (const [n, s] of Object.entries(shaders)) if (/tex2D|float3|half/.test(s.replace(/\/\/.*$/gm, ''))) throw new Error('Something was left behind in ' + n);

async function page_(shaders, W, H) {
  const [picture, words] = document.querySelectorAll('canvas'), gl = picture.getContext('webgl2', { antialias: false, preserveDrawingBuffer: true }), get = async f => (await fetch('work/' + f)).arrayBuffer(), json = async f => (await fetch('work/' + f)).json();
  if (!gl.getExtension('EXT_color_buffer_float')) throw 'no float pictures';
  gl.getExtension('OES_texture_float_linear');
  const [table, shots, models, shade, rays] = await Promise.all([json('models.json'), json('shots.json'), get('models.bin'), get('shade.bin'), get('rays.bin')]);
  await document.fonts.load('40px Jersey');
  function program(v, f) {
    const p = gl.createProgram(), at = {};
    for (const [t, s] of [[gl.VERTEX_SHADER, v], [gl.FRAGMENT_SHADER, f]]) { const h = gl.createShader(t); gl.shaderSource(h, s); gl.compileShader(h); if (!gl.getShaderParameter(h, gl.COMPILE_STATUS)) throw gl.getShaderInfoLog(h); gl.attachShader(p, h); }
    gl.linkProgram(p); if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw gl.getProgramInfoLog(p);
    return { p, u: n => n in at ? at[n] : at[n] = gl.getUniformLocation(p, n) };
  }
  const house = program(shaders.houseV, shaders.houseF), ghost = program(shaders.houseV, shaders.ghostF), less = program(shaders.blitV, shaders.lessF), film = program(shaders.blitV, shaders.filmF), empty = gl.createVertexArray();
  const set = (t, filter, wrap = gl.CLAMP_TO_EDGE) => { for (const k of [gl.TEXTURE_MIN_FILTER, gl.TEXTURE_MAG_FILTER]) gl.texParameteri(gl.TEXTURE_2D, k, filter); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, wrap); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE); return t; };
  const shadeT = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, shadeT); gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA8, 512, 512, 0, gl.RGBA, gl.UNSIGNED_BYTE, new Uint8Array(shade)); set(shadeT, gl.LINEAR);
  const rayT = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, rayT); set(rayT, gl.NEAREST);
  const all = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER, all); gl.bufferData(gl.ARRAY_BUFFER, models, gl.STATIC_DRAW);
  const meshes = table.map(m => {
    const a = gl.createVertexArray(); gl.bindVertexArray(a); gl.bindBuffer(gl.ARRAY_BUFFER, all);
    let at = 0; [3, 3, 4, 4, 4, 4].forEach((n, i) => { gl.enableVertexAttribArray(i); gl.vertexAttribPointer(i, n, gl.FLOAT, false, 88, m.points + at * 4); at += n; });
    gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, new Uint8Array(models, m.index, m.corners * 4), gl.STATIC_DRAW);
    return { a, corners: m.corners };
  });
  function sheet(w, h, depth) {
    const t = gl.createTexture(), f = gl.createFramebuffer(); gl.bindTexture(gl.TEXTURE_2D, t); gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA16F, w, h, 0, gl.RGBA, gl.HALF_FLOAT, null); set(t, gl.LINEAR);
    gl.bindFramebuffer(gl.FRAMEBUFFER, f); gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, t, 0);
    if (depth) { const d = gl.createRenderbuffer(); gl.bindRenderbuffer(gl.RENDERBUFFER, d); gl.renderbufferStorage(gl.RENDERBUFFER, gl.DEPTH_COMPONENT24, w, h); gl.framebufferRenderbuffer(gl.FRAMEBUFFER, gl.DEPTH_ATTACHMENT, gl.RENDERBUFFER, d); }
    return { t, f, w, h };
  }
  const pick = (p, n, unit, t) => { gl.activeTexture(gl.TEXTURE0 + unit); gl.bindTexture(gl.TEXTURE_2D, t); gl.uniform1i(p.u(n), unit); };

  /// What CurseTape.cs does.
  function develop(source, eye, x, y) {
    const LINES = 620, aspect = source.w / source.h; gl.disable(gl.DEPTH_TEST); gl.disable(gl.CULL_FACE); gl.bindVertexArray(empty);
    const smaller = (from, lines, least = 0) => { const to = sheet(Math.max(2, Math.round(lines * aspect)), Math.max(2, Math.round(lines))); gl.useProgram(less.p); gl.viewport(0, 0, to.w, to.h); pick(less, 'from', 0, from.t); gl.uniform2f(less.u('texel'), 1 / from.w, 1 / from.h); gl.uniform1f(less.u('least'), least); gl.drawArrays(gl.TRIANGLES, 0, 3); return to; };
    let light = source; while (light.h > LINES) light = smaller(light, Math.max(LINES, light.h / 2));
    const full = Math.min(720, source.h), chain = []; for (let i = 0; i < 6; i++) chain.push(smaller(i ? chain[i - 1] : light, full / (2 << i), i ? 0 : .55));
    gl.bindFramebuffer(gl.FRAMEBUFFER, null); gl.viewport(x, y, source.w, source.h); gl.useProgram(film.p); pick(film, 'from', 0, light.t); [1, 2, 3, 5].forEach((k, i) => pick(film, '_Glow' + (i + 1), i + 1, chain[k].t));
    gl.uniform4fv(film.u('_Tape'), eye.tape); gl.uniform1f(film.u('_TapeWide'), aspect); gl.drawArrays(gl.TRIANGLES, 0, 3);
  }

  function hud(told) {
    const c = words.getContext('2d'), rgba = v => `rgba(${v.slice(0, 3).map(k => Math.round(k * 255))},${v[3]})`; c.setTransform(W / 1920, 0, 0, H / 1080, 0, 0); c.clearRect(0, 0, 1920, 1080);
    for (const o of told) {
      const [x, y, w, h] = o.r, mx = x + w / 2, my = y + h / 2; c.save(); c.fillStyle = rgba(o.c);
      if (o.turn[0]) { c.translate(o.turn[1], o.turn[2]); c.rotate(o.turn[0] * Math.PI / 180); c.translate(-o.turn[1], -o.turn[2]); }
      if (o.what === 'fill') c.fillRect(x, y, w, h);
      else if (o.what === 'circle') { c.beginPath(); c.arc(mx, my, w / 2, 0, 7); c.fill(); }
      else if (o.what === 'triangle') { c.beginPath(); c.moveTo(mx, y); c.lineTo(x + w, y + h); c.lineTo(x, y + h); c.fill(); }
      else if (o.what === 'vignette') { c.translate(mx, my); c.scale(w / 2, h / 2); const g = c.createRadialGradient(0, 0, .5, 0, 0, 1.42); g.addColorStop(0, rgba([...o.c.slice(0, 3), 0])); g.addColorStop(1, rgba(o.c)); c.fillStyle = g; c.fillRect(-1, -1, 2, 2); }
      else if (o.what === 'tile') { const s = 128, k = document.createElement('canvas'); k.width = k.height = s; const q = k.getContext('2d'), d = q.createImageData(s, s); for (let i = 0; i < s * s; i++) { const r = Math.random() * 2 - 1; d.data.fill(r > 0 ? 255 : 0, i * 4, i * 4 + 3); d.data[i * 4 + 3] = r * r * 60; } q.putImageData(d, 0, 0); c.globalAlpha = 1; for (let a = 0; a < 1920; a += s * 2.2) for (let b = 0; b < 1080; b += s * 3) c.drawImage(k, a, b, s * 2.2, s * 3); }
      else {
        const pixels = o.what === 'pixels', left = /Left/.test(o.align), right = /Right/.test(o.align); c.font = pixels ? `${o.size}px Jersey` : `${o.what === 'bold' ? 'bold ' : ''}${o.size}px Liberation Sans, Arial, sans-serif`; c.textBaseline = 'middle';
        const parts = o.text.split(/(<color=#\w+>.*?<\/color>)/).filter(Boolean).map(t => { const m = t.match(/<color=(#\w+)>(.*?)<\/color>/); return m ? [m[2], m[1]] : [t, null]; }), wide = parts.reduce((s, p) => s + c.measureText(p[0]).width, 0);
        let at = left ? x : right ? x + w - wide : mx - wide / 2;
        for (const [t, colour] of parts) { if (!pixels) { c.lineWidth = 4; c.strokeStyle = `rgba(0,0,0,${o.c[3] * .8})`; c.strokeText(t, at, my); } c.fillStyle = colour || rgba(o.c); c.globalAlpha = colour ? o.c[3] : 1; c.fillText(t, at, my); at += c.measureText(t).width; c.globalAlpha = 1; }
      }
      c.restore();
    }
  }

  window.shot = i => {
    const s = shots[i]; gl.bindTexture(gl.TEXTURE_2D, rayT); gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA32F, 1024, 2, 0, gl.RGBA, gl.FLOAT, new Float32Array(rays, i * 1024 * 2 * 16, 1024 * 2 * 4));
    for (const e of s.eyes) {
      const w = Math.round(e.part[2] * W), h = H, to = sheet(w, h, true), m = e.at, t = 1 / Math.tan(e.fov * Math.PI / 360), n = e.near, f = e.far, axis = k => [m[k * 4], m[k * 4 + 1], m[k * 4 + 2]], eye = axis(3), X = axis(0), Y = axis(1), Z = axis(2), dot = a => -(a[0] * eye[0] + a[1] * eye[1] + a[2] * eye[2]), V = [];
      const ax = t / (w / h), za = (f + n) / (f - n), zb = -2 * f * n / (f - n); for (let k = 0; k < 3; k++) V.push(X[k] * ax, Y[k] * t, Z[k] * za, Z[k]); V.push(dot(X) * ax, dot(Y) * t, dot(Z) * za + zb, dot(Z));
      gl.viewport(0, 0, w, h); gl.clearColor(...s.known._CurseAir.slice(0, 3), 1); gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT); gl.enable(gl.DEPTH_TEST); gl.enable(gl.CULL_FACE); gl.frontFace(gl.CW);
      gl.useProgram(house.p); gl.uniformMatrix4fv(house.u('vp'), false, V); gl.uniform3fv(house.u('eye'), eye); gl.uniform1f(house.u('_CurseSelf'), e.self);
      for (const [name, v] of Object.entries(s.known)) if (house.u(name)) gl.uniform4fv(house.u(name), v);
      pick(house, '_CurseShade', 0, shadeT); pick(house, '_CurseRay', 1, rayT);
      for (const o of s.things) { if (o.echo || !(e.mask >> o.layer & 1)) continue; gl.uniform4fv(house.u('_Haunt'), o.haunt); gl.uniform1i(house.u('skinned'), o.skinned ? 1 : 0); gl.uniformMatrix4fv(house.u('turns'), false, o.turns); gl.bindVertexArray(meshes[o.mesh].a); gl.drawElements(gl.TRIANGLES, meshes[o.mesh].corners, gl.UNSIGNED_INT, 0); }
      gl.useProgram(ghost.p); gl.uniformMatrix4fv(ghost.u('vp'), false, V); gl.uniform3fv(ghost.u('eye'), eye); gl.uniform4fv(ghost.u('_CurseTime'), s.known._CurseTime); gl.uniform4f(ghost.u('_Haunt'), 0, 0, 0, 0);
      gl.disable(gl.DEPTH_TEST); gl.enable(gl.BLEND); gl.blendFunc(gl.ONE, gl.ONE);
      for (const o of s.things) { if (!o.echo || !(e.mask >> o.layer & 1)) continue; gl.uniform4fv(ghost.u('echo'), o.echo); gl.uniform1i(ghost.u('skinned'), o.skinned ? 1 : 0); gl.uniformMatrix4fv(ghost.u('turns'), false, o.turns); gl.bindVertexArray(meshes[o.mesh].a); gl.drawElements(gl.TRIANGLES, meshes[o.mesh].corners, gl.UNSIGNED_INT, 0); }
      gl.disable(gl.BLEND);
      develop(to, e, Math.round(e.part[0] * W), 0);
    }
    hud(s.hud); const err = gl.getError(); if (err) throw 'gl ' + err;
    const out = document.createElement('canvas'); out.width = W; out.height = H; const c = out.getContext('2d'); c.drawImage(picture, 0, 0); c.drawImage(words, 0, 0); return out.toDataURL('image/png').slice(22);
  };
  return shots.map(s => s.name);
}

(async () => {
  const html = `<link rel=icon href=data:,><style>@font-face{font-family:Jersey;src:url(fonts/Jersey10-Regular.ttf)}</style><canvas width=${W} height=${H}></canvas><canvas width=${W} height=${H}></canvas>`;
  const server = http.createServer((q, a) => { const u = decodeURIComponent(q.url.split('?')[0]), dir = u.startsWith('/work/') ? work : u.startsWith('/fonts/') ? path.join(assets, 'Fonts') : null; if (!dir) { a.setHeader('content-type', 'text/html'); return a.end(html); } fs.readFile(path.join(dir, path.basename(u)), (e, d) => { if (e) a.statusCode = 404; a.end(d); }); }).listen(0, '127.0.0.1');
  await new Promise(r => server.on('listening', r));
  const browser = await chromium.launch({ args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] }), page = await browser.newPage();
  page.on('pageerror', e => console.error(e)); page.on('console', m => m.type() === 'error' && console.error(m.text()));
  try {
    await page.goto(`http://127.0.0.1:${server.address().port}/`);
    const names = await page.evaluate(`(${page_})(${JSON.stringify(shaders)}, ${W}, ${H})`);
    for (const [i, name] of names.entries()) if (!only.length || only.includes(name)) { fs.writeFileSync(path.join(work, name + '.png'), Buffer.from(await page.evaluate(`shot(${i})`), 'base64')); console.log(name); }
  } finally { await browser.close(); server.close(); }
})().catch(e => { console.error(e); process.exit(1); });
