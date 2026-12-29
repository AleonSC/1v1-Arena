// Draws what Dump.cs wrote down, the way RaceView.cs and PostFx.cs do it in the game.
'use strict';

const V = {
  sub: (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]], add: (a, b) => [a[0] + b[0], a[1] + b[1], a[2] + b[2]], mul: (a, k) => [a[0] * k, a[1] * k, a[2] * k],
  dot: (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], cross: (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]],
  len: a => Math.hypot(a[0], a[1], a[2]), unit: a => { const l = Math.hypot(a[0], a[1], a[2]) || 1; return [a[0] / l, a[1] / l, a[2] / l]; }, mix: (a, b, t) => a.map((v, i) => v + (b[i] - v) * t),
};
// Matrices by column, for a left-handed world like Unity's.
const M = {
  mul(a, b) { const o = new Float64Array(16); for (let c = 0; c < 4; c++) for (let r = 0; r < 4; r++) { let s = 0; for (let k = 0; k < 4; k++) s += a[k * 4 + r] * b[c * 4 + k]; o[c * 4 + r] = s; } return o; },
  place: (x, y, z, p) => new Float64Array([x[0], x[1], x[2], 0, y[0], y[1], y[2], 0, z[0], z[1], z[2], 0, p[0], p[1], p[2], 1]),
  look(eye, to, up) { const f = V.unit(V.sub(to, eye)), r = V.unit(V.cross(up, f)), u = V.cross(f, r); return new Float64Array([r[0], u[0], f[0], 0, r[1], u[1], f[1], 0, r[2], u[2], f[2], 0, -V.dot(r, eye), -V.dot(u, eye), -V.dot(f, eye), 1]); },
  lens(fov, aspect, n, f) { const t = Math.tan(fov * Math.PI / 360); return new Float64Array([1 / (t * aspect), 0, 0, 0, 0, 1 / t, 0, 0, 0, 0, (f + n) / (f - n), 1, 0, 0, -2 * f * n / (f - n), 0]); },
  flat: (w, h, n, f) => new Float64Array([1 / w, 0, 0, 0, 0, 1 / h, 0, 0, 0, 0, 2 / (f - n), 0, 0, 0, -(f + n) / (f - n), 1]),
  invert(m) {
    const a = []; for (let r = 0; r < 4; r++) a.push([m[r], m[4 + r], m[8 + r], m[12 + r], +(r === 0), +(r === 1), +(r === 2), +(r === 3)]);
    for (let c = 0; c < 4; c++) {
      let p = c; for (let r = c + 1; r < 4; r++) if (Math.abs(a[r][c]) > Math.abs(a[p][c])) p = r;
      [a[c], a[p]] = [a[p], a[c]]; const d = a[c][c]; for (let k = 0; k < 8; k++) a[c][k] /= d;
      for (let r = 0; r < 4; r++) if (r !== c) { const f = a[r][c]; for (let k = 0; k < 8; k++) a[r][k] -= f * a[c][k]; }
    }
    const o = new Float64Array(16); for (let r = 0; r < 4; r++) for (let c = 0; c < 4; c++) o[c * 4 + r] = a[r][4 + c]; return o;
  },
};
const NEAR = 0.3, FAR = 4500, SHADOW = 4096;
const lin = c => c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
// Look.cs: paint, second colour, neon, livery, body.
const BLACK = [0.07, 0.07, 0.08], WHITE = [0.93, 0.93, 0.95], CYAN = [0.16, 0.80, 1], PINK = [1, 0.22, 0.62];
const STYLES = [
  [[0.90, 0.07, 0.08], WHITE, [1, 0.20, 0.12], 1, 0], [[0.06, 0.27, 0.92], WHITE, [0.12, 0.50, 1], 1, 0], [[0.97, 0.52, 0.05], BLACK, [1, 0.55, 0.1], 3, 2], [[0.05, 0.62, 0.42], BLACK, [0.2, 1, 0.5], 2, 1],
  [[0.86, 0.86, 0.90], [0.90, 0.10, 0.35], PINK, 4, 2], [[0.48, 0.14, 0.80], BLACK, [0.7, 0.3, 1], 3, 1], [[0.97, 0.83, 0.10], BLACK, [1, 0.85, 0.2], 1, 1], [[0.10, 0.10, 0.12], CYAN, CYAN, 3, 2]];
const HUBS = [[-0.87, 0.36, 1.38], [0.87, 0.36, 1.38], [-0.89, 0.36, -1.38], [0.89, 0.36, -1.38]];

class View {
  constructor(canvas) {
    const g = this.g = canvas.getContext('webgl2', { antialias: false, alpha: false, preserveDrawingBuffer: true, powerPreference: 'high-performance' });
    if (!g) throw new Error('This browser has no WebGL 2');
    if (!g.getExtension('EXT_color_buffer_float') && !g.getExtension('EXT_color_buffer_half_float')) throw new Error('No float pictures');
    this.canvas = canvas; this.none = g.createVertexArray(); this.shadowSize = SHADOW; this.samples = 4;
    g.frontFace(g.CW);
  }

  program(vert, frag, name) {
    const g = this.g, p = g.createProgram();
    for (const [kind, text] of [[g.VERTEX_SHADER, vert], [g.FRAGMENT_SHADER, frag]]) {
      const s = g.createShader(kind); g.shaderSource(s, text); g.compileShader(s); g.attachShader(p, s);
      if (!g.getShaderParameter(s, g.COMPILE_STATUS)) { const log = g.getShaderInfoLog(s); throw new Error(name + ': ' + log + '\n' + [...log.matchAll(/ERROR: 0:(\d+)/g)].slice(0, 4).map(m => m[1] + ': ' + text.split('\n')[m[1] - 1]).join('\n')); }
    }
    g.linkProgram(p);
    if (!g.getProgramParameter(p, g.LINK_STATUS)) throw new Error(name + ': ' + g.getProgramInfoLog(p));
    const at = {}; for (let i = 0, n = g.getProgramParameter(p, g.ACTIVE_UNIFORMS); i < n; i++) { const u = g.getActiveUniform(p, i); at[u.name.replace('[0]', '')] = [g.getUniformLocation(p, u.name), u.type, u.size]; }
    return { p, at };
  }

  use(s, values) {
    const g = this.g; g.useProgram(s.p); this.now = s;
    let unit = 0;
    for (const [name, v] of Object.entries(values)) this.set(name, v);
  }
  set(name, v) {
    const g = this.g, u = this.now.at[name]; if (!u) return;
    const [l, t, n] = u;
    if (t === g.FLOAT) g.uniform1f(l, v); else if (t === g.FLOAT_VEC2) g.uniform2fv(l, v); else if (t === g.FLOAT_VEC3) g.uniform3fv(l, v); else if (t === g.FLOAT_VEC4) g.uniform4fv(l, v); else if (t === g.FLOAT_MAT4) g.uniformMatrix4fv(l, false, v);
    else { g.activeTexture(g.TEXTURE0 + v[0]); g.bindTexture(g.TEXTURE_2D, v[1]); g.uniform1i(l, v[0]); }
  }

  texture(w, h, format, filter, data) {
    const g = this.g, t = g.createTexture(), [a, b, c] = { hdr: [g.RGBA16F, g.RGBA, g.HALF_FLOAT], byte: [g.RGBA8, g.RGBA, g.UNSIGNED_BYTE], depth: [g.DEPTH_COMPONENT32F, g.DEPTH_COMPONENT, g.FLOAT] }[format];
    g.bindTexture(g.TEXTURE_2D, t); g.texImage2D(g.TEXTURE_2D, 0, a, w, h, 0, b, c, data || null);
    g.texParameteri(g.TEXTURE_2D, g.TEXTURE_MIN_FILTER, filter); g.texParameteri(g.TEXTURE_2D, g.TEXTURE_MAG_FILTER, filter === g.NEAREST ? filter : g.LINEAR);
    if (!data) { g.texParameteri(g.TEXTURE_2D, g.TEXTURE_WRAP_S, g.CLAMP_TO_EDGE); g.texParameteri(g.TEXTURE_2D, g.TEXTURE_WRAP_T, g.CLAMP_TO_EDGE); }
    return t;
  }
  target(w, h, format = 'hdr', depth = false) {
    const g = this.g, o = { w, h, tex: this.texture(w, h, format, g.LINEAR), fb: g.createFramebuffer() };
    g.bindFramebuffer(g.FRAMEBUFFER, o.fb); g.framebufferTexture2D(g.FRAMEBUFFER, g.COLOR_ATTACHMENT0, g.TEXTURE_2D, o.tex, 0);
    if (depth) { o.depth = this.texture(w, h, 'depth', g.NEAREST); g.framebufferTexture2D(g.FRAMEBUFFER, g.DEPTH_ATTACHMENT, g.TEXTURE_2D, o.depth, 0); }
    return o;
  }

  noise(bytes) {
    const g = this.g; this.noiseTex = this.texture(256, 256, 'byte', g.LINEAR_MIPMAP_LINEAR, bytes); g.generateMipmap(g.TEXTURE_2D);
    const any = g.getExtension('EXT_texture_filter_anisotropic'); if (any) g.texParameterf(g.TEXTURE_2D, any.TEXTURE_MAX_ANISOTROPY_EXT, 8);
  }

  meshes(json, buffer) {
    const g = this.g, all = []; let at = 0;
    for (const p of json.pieces) {
      const vao = g.createVertexArray(); g.bindVertexArray(vao);
      g.bindBuffer(g.ARRAY_BUFFER, g.createBuffer()); g.bufferData(g.ARRAY_BUFFER, new Uint8Array(buffer, at, p.vertices * 68), g.STATIC_DRAW); at += p.vertices * 68;
      [[3, g.FLOAT, false, 0], [3, g.BYTE, true, 12], [4, g.UNSIGNED_BYTE, true, 16], [4, g.FLOAT, false, 20], [4, g.FLOAT, false, 36], [4, g.FLOAT, false, 52]].forEach(([n, t, norm, off], i) => { g.enableVertexAttribArray(i); g.vertexAttribPointer(i, n, t, norm, 68, off); });
      g.bindBuffer(g.ELEMENT_ARRAY_BUFFER, g.createBuffer()); g.bufferData(g.ELEMENT_ARRAY_BUFFER, new Uint8Array(buffer, at, p.indices * 4), g.STATIC_DRAW); at += p.indices * 4;
      all.push({ ...p, vao });
    }
    g.bindVertexArray(null); return all;
  }

  /** The cars' and item boxes' meshes are in the city's file only. */
  parts(json, buffer) { this.part = {}; for (const m of this.meshes(json, buffer)) this.part[m.name] = m; }

  load(json, buffer) {
    const g = this.g, t = this.theme = THEMES[json.key]; this.json = json;
    if (this.world) for (const m of this.world) g.deleteVertexArray(m.vao);
    this.world = this.meshes(json, buffer).filter(m => m.surface !== 20);
    for (const m of this.world) m.lamps = this.lampsFor(m, json.lamps);
    const head = FRAG(t);
    this.programs = {
      0: this.program(VERT, head + ROAD, 'road'), 1: this.program(VERT, head + SOLID, 'solid'), 2: this.program(VERT, head + TOWER, 'tower'), 8: this.program(VERT, head + LAND, 'land'), 9: this.program(VERT, head + WATER, 'water'),
      car: this.program(VERT, head + CAR, 'car'), glow: this.program(GLOW_VERT, GLOW(t), 'glow'), sky: this.program(SKY_VERT, SKY(t), 'sky'), depth: this.program(VERT, DEPTH_FRAG, 'depth'), weather: this.program(WEATHER_VERT, WEATHER, 'weather'),
    };
    this.programs[3] = this.programs[2];
    if (!this.post) { this.post = {}; for (const k of Object.keys(POST)) if (k !== 'head') this.post[k] = this.program(FULL_VERT, POST.head + POST[k], k); }
    this.stream = null;
  }

  lampsFor(m, lamps) {
    const at = new Float32Array(80), color = new Float32Array(60);
    lamps.map(l => { let d = 0; for (let k = 0; k < 3; k++) d += Math.max(m.min[k] - l[k], l[k] - m.max[k], 0) ** 2; return [Math.sqrt(d) / l[3], l]; }).filter(l => l[0] < 1).sort((a, b) => a[0] - b[0] || b[1][3] - a[1][3]).slice(0, 20)
      .forEach(([, l], i) => { at.set(l.slice(0, 4), i * 4); color.set(l.slice(4, 7), i * 3); });
    return { at, color, n: 0 };
  }

  size(w, h) {
    if (this.w === w && this.h === h) return;
    const g = this.g; this.w = this.canvas.width = w; this.h = this.canvas.height = h;
    this.fine = { fb: g.createFramebuffer() }; g.bindFramebuffer(g.FRAMEBUFFER, this.fine.fb);
    for (const [format, at] of [[g.RGBA16F, g.COLOR_ATTACHMENT0], [g.DEPTH_COMPONENT32F, g.DEPTH_ATTACHMENT]]) { const r = g.createRenderbuffer(); g.bindRenderbuffer(g.RENDERBUFFER, r); g.renderbufferStorageMultisample(g.RENDERBUFFER, this.samples, format, w, h); g.framebufferRenderbuffer(g.FRAMEBUFFER, at, g.RENDERBUFFER, r); }
    this.flat = this.target(w, h, 'hdr', true); this.half = [this.target(w >> 1, h >> 1, 'byte'), this.target(w >> 1, h >> 1, 'byte')]; this.quarter = [this.target(w >> 2, h >> 2), this.target(w >> 2, h >> 2)];
    this.chain = []; for (let i = 1; i <= 5; i++) this.chain.push(this.target(Math.max(1, w >> i), Math.max(1, h >> i)));
    this.mirror = this.target(w >> 1, h >> 1, 'hdr', true);
    this.black = this.black || this.texture(1, 1, 'byte', g.NEAREST, new Uint8Array(4)); this.white = this.white || this.texture(1, 1, 'byte', g.NEAREST, new Uint8Array(4).fill(255));
    if (!this.shade) {
      this.shade = { fb: g.createFramebuffer(), depth: this.texture(this.shadowSize, this.shadowSize, 'depth', g.NEAREST) };
      g.texParameteri(g.TEXTURE_2D, g.TEXTURE_COMPARE_MODE, g.COMPARE_REF_TO_TEXTURE); g.texParameteri(g.TEXTURE_2D, g.TEXTURE_MIN_FILTER, g.LINEAR); g.texParameteri(g.TEXTURE_2D, g.TEXTURE_MAG_FILTER, g.LINEAR);
      g.bindFramebuffer(g.FRAMEBUFFER, this.shade.fb); g.framebufferTexture2D(g.FRAMEBUFFER, g.DEPTH_ATTACHMENT, g.TEXTURE_2D, this.shade.depth, 0); g.drawBuffers([g.NONE]); g.readBuffer(g.NONE);
    }
  }

  /** Where the eight cars are, out of one of the race's frames. */
  cars(frame) {
    const at = new Float32Array(32), way = new Float32Array(32), glow = new Float32Array(32), list = [];
    for (let i = 0; i < 8; i++) {
      const f = frame && frame.slice(10 + i * 26, 36 + i * 26), pos = f && f[1] > -5000 ? f.slice(0, 3) : [0, -9999, 0];
      at.set(pos, i * 4); at[i * 4 + 3] = f ? f[15] : 0; way.set(f ? f.slice(3, 6) : [0, 0, 1], i * 4); way[i * 4 + 3] = f ? f[16] : 0;
      glow.set(STYLES[i][2].map(lin), i * 4); glow[i * 4 + 3] = f ? f[10] : 0;
      if (!f || pos[1] < -5000) continue;
      const ahead = V.unit(f.slice(3, 6)), right = V.unit(V.cross(f.slice(6, 9), ahead)), up = V.cross(ahead, right), root = M.place(right, up, ahead, pos), style = STYLES[i];
      const common = { uPaint: [...style[0], 1], uSecond: [...style[1], 1], uGlow: [...style[2], 1], uLivery: style[3], uAt: [f[9], f[10], f[11], f[12] > 0.5 ? 6.5 : 9.5], uRight: [...f.slice(20, 23), f[18]], uAhead: [...f.slice(23, 26), f[16]], uState: [f[15], Math.min(1, Math.max(0, (f[17] - 8) / 30)), 0, 0] };
      const solid = [[this.part['Body' + style[4]], root]];
      HUBS.forEach((h, k) => {
        const a = k < 2 ? f[14] : 0, s = f[13], y = [Math.cos(a), 0, -Math.sin(a)], cx = Math.cos(s), sx = Math.sin(s); // turned, then rolled
        const R = M.mul(M.place(y, [0, 1, 0], [Math.sin(a), 0, Math.cos(a)], h), M.place([1, 0, 0], [0, cx, sx], [0, -sx, cx], [0, 0, 0]));
        solid.push([this.part.Wheel, M.mul(root, R)]);
      });
      const light = [];
      if (f[15] > 0.02) for (const side of [-1, 1]) { const k = Math.max(f[15], 0.02); light.push([this.part.Flame, M.mul(root, M.place([1.15 * k, 0, 0], [0, 1.15 * k, 0], [0, 0, 2.1 * k], [side * 0.30, 0.43, -2.34])), 1, [0.16, 0.60, 2.4], Math.min(1, f[15] * 1.3)]); }
      light.push([this.part.HeadGlare, root, 6, [1.6, 1.6, 1.7], 1], [this.part.TailGlare, root, 6, [2, 2, 2], 1], [this.part.CarBeams, root, 2, [0.55, 0.62, 0.72], 0.10 * Math.min(1, this.theme.beam)]);
      list.push({ pos, common, solid, light });
    }
    return { uCar: at, uCarWay: way, uCarGlow: glow, list };
  }

  seen(m, planes) {
    for (const p of planes) { const x = p[0] > 0 ? m.max[0] : m.min[0], y = p[1] > 0 ? m.max[1] : m.min[1], z = p[2] > 0 ? m.max[2] : m.min[2]; if (p[0] * x + p[1] * y + p[2] * z + p[3] < 0) return false; }
    return true;
  }
  planes(m) { const row = r => [m[r], m[4 + r], m[8 + r], m[12 + r]], w = row(3), o = []; for (let i = 0; i < 3; i++) { const r = row(i); o.push(w.map((v, k) => v + r[k]), w.map((v, k) => v - r[k])); } return o; }
  draw(m) { this.g.bindVertexArray(m.vao); this.g.drawElements(this.g.TRIANGLES, m.indices, this.g.UNSIGNED_INT, 0); this.count += m.indices / 3; }

  /** Everything solid, then the sky, then light. */
  scene(cam, shared, cars, clip) {
    const g = this.g, view = M.mul(cam.lens, cam.look), planes = this.planes(view);
    shared = { ...shared, uView: view, uEye: cam.eye, uClip: clip, uModel: M.place([1, 0, 0], [0, 1, 0], [0, 0, 1], [0, 0, 0]) };
    g.enable(g.DEPTH_TEST); g.depthMask(true); g.depthFunc(g.LEQUAL); g.disable(g.BLEND); g.enable(g.CULL_FACE); g.cullFace(g.BACK);
    const solid = this.world.filter(m => (m.surface < 4 || m.surface === 8) && this.seen(m, planes)).sort((a, b) => a.surface - b.surface);
    let kind = -1;
    for (const m of solid) {
      if (m.surface !== kind) { kind = m.surface; this.use(this.programs[kind], shared); if (kind === 3 || kind === 2) { this.set('uStreets', kind - 2); this.set('uGrid', [...this.json.corner, 62, 0]); } }
      this.set('uLampAt', m.lamps.at); this.set('uLampColor', m.lamps.color); this.draw(m);
    }
    this.use(this.programs.car, shared);
    for (const c of cars.list) {
      for (const [k, v] of Object.entries(c.common)) this.set(k, v);
      const l = this.lampsFor({ min: c.pos, max: c.pos }, this.json.lamps); this.set('uLampAt', l.at); this.set('uLampColor', l.color);
      for (const [m, model] of c.solid) { this.set('uModel', model); this.draw(m); }
    }
    g.disable(g.CULL_FACE); g.depthMask(false);
    const still = M.look([0, 0, 0], V.sub(cam.to, cam.eye), cam.up); // the sky is endlessly far
    this.use(this.programs.sky, { ...shared, uUnview: M.invert(M.mul(cam.lens, cam.flip ? M.mul(still, cam.flip) : still)) });
    g.bindVertexArray(this.none); g.drawArrays(g.TRIANGLES, 0, 3);
    if (clip < -1000 && this.world.some(m => m.surface === 9)) {
      g.depthMask(true); this.use(this.programs[9], { ...shared, uMirror: [2, this.mirror.tex], uScreen: [this.w, this.h] });
      for (const m of this.world) if (m.surface === 9 && this.seen(m, planes)) { this.set('uLampAt', this.wet.at); this.set('uLampColor', this.wet.color); this.draw(m); }
      g.depthMask(false);
    }
    g.enable(g.BLEND); g.blendFunc(g.ONE, g.ONE_MINUS_SRC_ALPHA);
    this.use(this.programs.glow, shared);
    const glow = (m, kind, tint, power) => { this.set('uKind', kind); this.set('uTint', tint); this.set('uPower', power); this.draw(m); };
    for (const m of this.world) if (m.surface >= 4 && m.surface <= 6 && this.seen(m, planes)) glow(m, { 4: 6, 5: 7, 6: 2 }[m.surface], m.surface === 5 ? [0.03, 1.5, 0.95] : m.surface === 4 ? [1.6, 1.6, 1.6] : [1, 1, 1], m.surface === 6 ? Math.min(1.4, this.theme.beam) : 1);
    if (this.part.Box) for (const b of this.json.boxes) {
      if (V.len(V.sub(b, cam.eye)) > 320) continue;
      this.set('uModel', M.place([1, 0, 0], [0, 1, 0], [0, 0, 1], b)); glow(this.part.Box, 4, [0.8, 0.8, 0.8], 1);
    }
    for (const c of cars.list) for (const [m, model, kind, tint, power] of c.light) { this.set('uModel', model); glow(m, kind, tint, power); }
    const w = this.theme.weather;
    if (w && clip < -1000 && !cam.dry) { this.use(this.programs.weather, { ...shared, uFall: w.fall, uDrift: cam.drift || [0, 0, 0], uSize: w.size, uKind: w.kind, uTint: w.light }); g.bindVertexArray(this.none); g.drawArraysInstanced(g.TRIANGLE_STRIP, 0, 4, w.count); }
    g.disable(g.BLEND); g.depthMask(true);
  }

  /** The world as the sun sees it. */
  shadows(cam, cars) {
    const g = this.g, sun = V.unit(this.theme.sun), reach = cam.shadow || 110, way = V.unit(V.sub(cam.to, cam.eye)), about = cam.about || V.add(cam.eye, V.mul(V.unit([way[0], way[1] * 0.3, way[2]]), reach * 0.8)), deep = 700;
    const look = M.look(V.add(about, V.mul(sun, deep)), about, Math.abs(sun[1]) > 0.95 ? [0, 0, 1] : [0, 1, 0]), step = 2 * reach / this.shadowSize;
    look[12] = Math.round(look[12] / step) * step; look[13] = Math.round(look[13] / step) * step; // so that edges don't crawl
    const view = M.mul(M.flat(reach, reach, 1, deep * 2), look), planes = this.planes(view), still = M.place([1, 0, 0], [0, 1, 0], [0, 0, 1], [0, 0, 0]);
    g.bindFramebuffer(g.FRAMEBUFFER, this.shade.fb); g.viewport(0, 0, this.shadowSize, this.shadowSize); g.clearDepth(1); g.depthMask(true); g.enable(g.DEPTH_TEST); g.clear(g.DEPTH_BUFFER_BIT);
    g.disable(g.CULL_FACE); g.disable(g.BLEND); g.enable(g.POLYGON_OFFSET_FILL); g.polygonOffset(1.5, 2);
    this.use(this.programs.depth, { uView: view, uModel: still });
    for (const m of this.world) if ((m.surface < 3 || m.surface === 8) && this.seen(m, planes)) this.draw(m);
    for (const c of cars.list) for (const [m, model] of c.solid) { this.set('uModel', model); this.draw(m); }
    g.disable(g.POLYGON_OFFSET_FILL);
    return { uSunView: view, uGrain: step * 1.7 };
  }

  /** cam: eye, to, up, fov; also drift (its speed), rush, shadow (metres), about, dry. */
  shoot(cam, frame, time, flash = 0) {
    const g = this.g, { w, h } = this, cars = this.cars(frame); this.count = 0;
    cam.up = cam.up || [0, 1, 0]; cam.look = M.look(cam.eye, cam.to, cam.up); cam.lens = M.lens(cam.fov, w / h, NEAR, FAR);
    const sun = this.shadows(cam, cars);
    const shared = { uTime: time, uFlash: flash, uNoise: [0, this.noiseTex], uShadow: [1, this.shade.depth], uCar: cars.uCar, uCarWay: cars.uCarWay, uCarGlow: cars.uCarGlow, ...sun };
    if (this.world.some(m => m.surface === 9)) {
      const flip = new Float64Array([1, 0, 0, 0, 0, -1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1]);
      g.bindFramebuffer(g.FRAMEBUFFER, this.mirror.fb); g.viewport(0, 0, this.mirror.w, this.mirror.h); g.clear(g.DEPTH_BUFFER_BIT | g.COLOR_BUFFER_BIT); g.frontFace(g.CCW);
      this.scene({ ...cam, eye: [cam.eye[0], -cam.eye[1], cam.eye[2]], look: M.mul(cam.look, flip), flip }, shared, cars, 0.02);
      g.frontFace(g.CW);
      const f = V.unit(V.sub(cam.to, cam.eye)), reach = f[1] < -0.05 ? Math.min(400, cam.eye[1] / -f[1]) : 120, p = V.add(cam.eye, V.mul(f, reach)); p[1] = 0; this.wet = this.lampsFor({ min: V.sub(p, [90, 0, 90]), max: V.add(p, [90, 0, 90]) }, this.json.lamps);
    }
    g.bindFramebuffer(g.FRAMEBUFFER, this.fine.fb); g.viewport(0, 0, w, h); g.clearColor(0, 0, 0, 1); g.clear(g.DEPTH_BUFFER_BIT | g.COLOR_BUFFER_BIT);
    this.scene(cam, shared, cars, -9000);
    g.bindFramebuffer(g.READ_FRAMEBUFFER, this.fine.fb); g.bindFramebuffer(g.DRAW_FRAMEBUFFER, this.flat.fb); g.blitFramebuffer(0, 0, w, h, 0, 0, w, h, g.COLOR_BUFFER_BIT | g.DEPTH_BUFFER_BIT, g.NEAREST);
    this.finish(cam, time);
  }

  pass(name, to, values, add) {
    const g = this.g; g.bindFramebuffer(g.FRAMEBUFFER, to ? to.fb : null); g.viewport(0, 0, to ? to.w : this.w, to ? to.h : this.h);
    if (add) { g.enable(g.BLEND); g.blendFunc(g.ONE, g.ONE); } else g.disable(g.BLEND);
    this.use(this.post[name], values); g.bindVertexArray(this.none); g.drawArrays(g.TRIANGLES, 0, 3); g.disable(g.BLEND);
  }

  finish(cam, time) {
    const g = this.g, { w, h, flat, chain } = this, p = this.theme.post, tall = Math.tan(cam.fov * Math.PI / 360), tex = t => [0, t.tex], depth = [1, flat.depth], px = t => [1 / t.w, 1 / t.h];
    g.disable(g.DEPTH_TEST); g.disable(g.CULL_FACE);
    this.pass('occlude', this.half[0], { uTex: tex(flat), uDepth: depth, uA: [tall * w / h, tall, 1 / w, 1 / h], uPixel: px(flat) });
    this.pass('smooth', this.half[1], { uTex: tex(this.half[0]), uDepth: depth, uA: [2 / w, 0, 0, 0] });
    this.pass('smooth', this.half[0], { uTex: tex(this.half[1]), uDepth: depth, uA: [0, 2 / h, 0, 0] });
    this.pass('bright', chain[0], { uTex: tex(flat), uPixel: px(flat), uA: [p.threshold, 0, 0, 0] });
    for (let i = 1; i < 5; i++) this.pass('down', chain[i], { uTex: tex(chain[i - 1]), uPixel: px(chain[i - 1]) });
    for (let i = 4; i > 0; i--) this.pass('up', chain[i - 1], { uTex: tex(chain[i]), uPixel: px(chain[i]) }, true);
    let rays = this.black, strength = 0;
    const s = V.add(cam.eye, V.mul(V.unit(this.theme.sun), 100)), q = M.mul(M.mul(cam.lens, cam.look), M.place([1, 0, 0], [0, 1, 0], [0, 0, 1], s)), at = [q[12] / q[15] * 0.5 + 0.5, q[13] / q[15] * 0.5 + 0.5];
    if (p.shafts > 0 && q[15] > 0) strength = p.shafts * Math.min(1, Math.max(0, 1 - (Math.max(Math.abs(at[0] - 0.5), Math.abs(at[1] - 0.5)) - 0.5) * 2.5));
    if (strength > 0) {
      const [a, b] = this.quarter, from = [...at, strength, w / h];
      this.pass('sky', a, { uTex: tex(flat), uDepth: depth, uPixel: px(flat), uA: from });
      this.pass('shafts', b, { uTex: tex(a), uA: from, uB: [0.11, 0, 0, 0] }); this.pass('shafts', a, { uTex: tex(b), uA: from, uB: [0.018, 0, 0, 0] }); rays = a.tex;
    }
    this.pass('final', null, { uTex: tex(flat), uShade: [1, this.half[0].tex], uBloomTex: [2, chain[0].tex], uRays: [3, rays], uA: [p.bloom, p.vignette, p.saturation, p.contrast], uB: [cam.rush || 0, 0.55, strength, 0.18], uC: [0.18, 0, 0, 0], uDark: p.dark, uLight: p.light, uTime: time });
  }

  /** The chase camera of a frame of the race, and between two of them. */
  chase(i) {
    const F = this.json.race.frames, a = F[Math.max(0, Math.min(F.length - 1, Math.floor(i)))], b = F[Math.min(F.length - 1, Math.floor(i) + 1)], t = i - Math.floor(i), f = t < 0.001 ? a : a.map((v, k) => {
      const j = (k - 10) % 26, base = 10 + 26 * Math.floor((k - 10) / 26);
      return k >= 10 && (Math.abs(b[base + 12] - a[base + 12]) > 0.5 && j >= 9 || j === 11 && Math.abs(b[k] - v) > 100 || j === 13 && Math.abs(b[k] - v) > 3 || Math.abs(b[base] - a[base]) > 60) ? v : v + (b[k] - v) * t;
    });
    const drift = V.mul(V.sub(b.slice(0, 3), a.slice(0, 3)), 30);
    return [{ eye: f.slice(0, 3), to: f.slice(3, 6), up: V.unit(f.slice(6, 9)), fov: f[9], drift, rush: Math.max(0, f[27] / 90 - 0.35) * 0.3 + f[25] * 0.15 }, f];
  }
}
