// Draws in a browser what Press.cs wrote down, with the game's own shaders: shadows, depth, solid things, sky, see-through things, and
// then whatever PostFx.cs asked for.
'use strict';
const V = { sub: (a, b) => a.map((v, i) => v - b[i]), dot: (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], cross: (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]], unit: a => { const l = Math.hypot(...a) || 1; return a.map(v => v / l); }, add: (a, b, k = 1) => a.map((v, i) => v + b[i] * k) };
// Matrices by column. Unity's world is left-handed.
const M = {
  mul(a, b) { const o = new Float64Array(16); for (let c = 0; c < 4; c++) for (let r = 0; r < 4; r++) for (let k = 0; k < 4; k++) o[c * 4 + r] += a[k * 4 + r] * b[c * 4 + k]; return o; },
  look: (p, r, u, f) => new Float64Array([r[0], u[0], f[0], 0, r[1], u[1], f[1], 0, r[2], u[2], f[2], 0, -V.dot(r, p), -V.dot(u, p), -V.dot(f, p), 1]),
  lens(fov, aspect, n, f) { const t = Math.tan(fov * Math.PI / 360); return new Float64Array([1 / (t * aspect), 0, 0, 0, 0, 1 / t, 0, 0, 0, 0, (f + n) / (f - n), 1, 0, 0, -2 * f * n / (f - n), 0]); },
  flat: (s, n, f) => new Float64Array([1 / s, 0, 0, 0, 0, 1 / s, 0, 0, 0, 0, 2 / (f - n), 0, 0, 0, -(f + n) / (f - n), 1]),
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
const SHADE = 4096, REACH = 180;

class Press {
  constructor(canvas) {
    const g = this.g = canvas.getContext('webgl2', { antialias: false, alpha: false, preserveDrawingBuffer: true });
    g.getExtension('EXT_color_buffer_float'); g.getExtension('EXT_color_buffer_half_float'); g.getExtension('OES_texture_float_linear');
    this.canvas = canvas; g.frontFace(g.CW); this.ready = {}; this.uploaded = {}; this.blocks = {};
    this.shade = this.depthOnly(SHADE, SHADE);
    this.pictures = { white: this.plain(255), black: this.plain(0) };
    this.quad = this.corners([[-1, -1, 0], [-1, 1, 0], [1, -1, 0], [1, 1, 0]], [[0, 0], [0, 1], [1, 0], [1, 1]], [0, 1, 2, 2, 1, 3]);
    const cube = []; for (let i = 0; i < 8; i++) cube.push([i & 1 ? 1 : -1, i & 2 ? 1 : -1, i & 4 ? 1 : -1]);
    this.cube = this.corners(cube, cube.map(() => [0, 0]), [0, 1, 3, 0, 3, 2, 4, 5, 7, 4, 7, 6, 0, 1, 5, 0, 5, 4, 2, 3, 7, 2, 7, 6, 0, 2, 6, 0, 6, 4, 1, 3, 7, 1, 7, 5]);
  }
  plain(v) { const g = this.g, t = g.createTexture(); g.bindTexture(g.TEXTURE_2D, t); g.texImage2D(g.TEXTURE_2D, 0, g.RGBA8, 1, 1, 0, g.RGBA, g.UNSIGNED_BYTE, new Uint8Array(4).fill(v)); return t; }
  texture(w, h, format, type, base, smooth) {
    const g = this.g, t = g.createTexture(); g.bindTexture(g.TEXTURE_2D, t); g.texImage2D(g.TEXTURE_2D, 0, format, w, h, 0, base, type, null);
    for (const k of [g.TEXTURE_MIN_FILTER, g.TEXTURE_MAG_FILTER]) g.texParameteri(g.TEXTURE_2D, k, smooth ? g.LINEAR : g.NEAREST);
    for (const k of [g.TEXTURE_WRAP_S, g.TEXTURE_WRAP_T]) g.texParameteri(g.TEXTURE_2D, k, g.CLAMP_TO_EDGE);
    return t;
  }
  depthOnly(w, h) { const g = this.g, o = { w, h, tex: this.texture(w, h, g.DEPTH_COMPONENT32F, g.FLOAT, g.DEPTH_COMPONENT, false), fb: g.createFramebuffer() }; g.bindFramebuffer(g.FRAMEBUFFER, o.fb); g.framebufferTexture2D(g.FRAMEBUFFER, g.DEPTH_ATTACHMENT, g.TEXTURE_2D, o.tex, 0); g.drawBuffers([g.NONE]); g.readBuffer(g.NONE); return o; }
  target(w, h, hdr) { const g = this.g, o = { w, h, tex: hdr ? this.texture(w, h, g.RGBA16F, g.HALF_FLOAT, g.RGBA, true) : this.texture(w, h, g.RGBA8, g.UNSIGNED_BYTE, g.RGBA, true), fb: g.createFramebuffer() }; g.bindFramebuffer(g.FRAMEBUFFER, o.fb); g.framebufferTexture2D(g.FRAMEBUFFER, g.COLOR_ATTACHMENT0, g.TEXTURE_2D, o.tex, 0); return o; }
  /** Three numbers across, and how many bytes there are says what's in them: 1, 2, or 4 halves. */
  deep(name, bytes) {
    const g = this.g, [w, h, d] = name.split('.').slice(1).map(Number), t = this.pictures[name] = g.createTexture(), each = bytes.length / (w * h * d), [inside, format, type] = { 1: [g.R8, g.RED, g.UNSIGNED_BYTE], 2: [g.RG8, g.RG, g.UNSIGNED_BYTE], 8: [g.RGBA16F, g.RGBA, g.HALF_FLOAT] }[each];
    g.bindTexture(g.TEXTURE_3D, t); g.pixelStorei(g.UNPACK_ALIGNMENT, 1); g.texImage3D(g.TEXTURE_3D, 0, inside, w, h, d, 0, format, type, each === 8 ? new Uint16Array(bytes.slice().buffer) : bytes); g.pixelStorei(g.UNPACK_ALIGNMENT, 4);
    const how = name.includes('.point') ? g.NEAREST : g.LINEAR; for (const k of [g.TEXTURE_MIN_FILTER, g.TEXTURE_MAG_FILTER]) g.texParameteri(g.TEXTURE_3D, k, how);
    for (const k of [g.TEXTURE_WRAP_S, g.TEXTURE_WRAP_T, g.TEXTURE_WRAP_R]) g.texParameteri(g.TEXTURE_3D, k, g.CLAMP_TO_EDGE);
  }
  image(name, bytes, size, point) {
    if (name.endsWith('.deep')) return this.deep(name, bytes);
    if (name.endsWith('.numbers')) { // one, two or four of them a pixel, as they are
      const g = this.g, t = this.pictures[name] = g.createTexture(), n = +name.split('.')[2]; g.bindTexture(g.TEXTURE_2D, t);
      g.texImage2D(g.TEXTURE_2D, 0, n === 4 ? g.RGBA32F : n === 2 ? g.RG32F : g.R32F, size, bytes.length / 4 / n / size, 0, n === 4 ? g.RGBA : n === 2 ? g.RG : g.RED, g.FLOAT, new Float32Array(bytes.slice().buffer));
      for (const k of [g.TEXTURE_MIN_FILTER, g.TEXTURE_MAG_FILTER]) g.texParameteri(g.TEXTURE_2D, k, g.NEAREST); for (const k of [g.TEXTURE_WRAP_S, g.TEXTURE_WRAP_T]) g.texParameteri(g.TEXTURE_2D, k, g.CLAMP_TO_EDGE); return;
    }
    (this.raw = this.raw || {})[name] = { bytes, size };
    const g = this.g, t = this.pictures[name] = g.createTexture(); g.bindTexture(g.TEXTURE_2D, t); g.texImage2D(g.TEXTURE_2D, 0, g.RGBA8, size, bytes.length / 4 / size, 0, g.RGBA, g.UNSIGNED_BYTE, bytes); g.generateMipmap(g.TEXTURE_2D);
    g.texParameteri(g.TEXTURE_2D, g.TEXTURE_MIN_FILTER, g.LINEAR_MIPMAP_LINEAR); const any = g.getExtension('EXT_texture_filter_anisotropic'); if (any) g.texParameterf(g.TEXTURE_2D, any.TEXTURE_MAX_ANISOTROPY_EXT, 8);
    if (point) { g.texParameteri(g.TEXTURE_2D, g.TEXTURE_MIN_FILTER, g.NEAREST); g.texParameteri(g.TEXTURE_2D, g.TEXTURE_MAG_FILTER, g.NEAREST); if (any) g.texParameterf(g.TEXTURE_2D, any.TEXTURE_MAX_ANISOTROPY_EXT, 1); }
  }

  corners(at, uv, triangles) {
    const n = at.length, b = new ArrayBuffer(n * 76 + triangles.length * 4), f = new Float32Array(b, 0, n * 19);
    at.forEach((p, i) => f.set(p, i * 3)); uv.forEach((p, i) => f.set(p, n * 7 + i * 4));
    new Uint32Array(b, n * 76).set(triangles);
    return this.mesh(new Uint8Array(b), { at: 0, vertices: n, indices: triangles.length });
  }
  mesh(bytes, m) {
    const g = this.g, buffer = g.createBuffer(), ib = g.createBuffer(), n = m.vertices; g.bindVertexArray(null);
    g.bindBuffer(g.ARRAY_BUFFER, buffer); g.bufferData(g.ARRAY_BUFFER, bytes.subarray(m.at, m.at + n * 76), g.STATIC_DRAW);
    g.bindBuffer(g.ELEMENT_ARRAY_BUFFER, ib); g.bufferData(g.ELEMENT_ARRAY_BUFFER, bytes.subarray(m.at + n * 76, m.at + n * 76 + m.indices * 4), g.STATIC_DRAW);
    return { buffer, ib, indices: m.indices, vaos: {}, at: { POSITION: [3, g.FLOAT, false, 0], NORMAL: [3, g.FLOAT, false, n * 12], COLOR: [4, g.UNSIGNED_BYTE, true, n * 24], TEXCOORD0: [4, g.FLOAT, false, n * 28], TEXCOORD1: [4, g.FLOAT, false, n * 44], TEXCOORD2: [4, g.FLOAT, false, n * 60] } };
  }
  draw(mesh, p) {
    const g = this.g, key = p.attributes.join();
    if (!mesh.vaos[key]) {
      g.bindVertexArray(mesh.vaos[key] = g.createVertexArray()); g.bindBuffer(g.ARRAY_BUFFER, mesh.buffer); g.bindBuffer(g.ELEMENT_ARRAY_BUFFER, mesh.ib);
      p.attributes.forEach((a, i) => { const [n, t, norm, off] = mesh.at[a]; g.enableVertexAttribArray(i); g.vertexAttribPointer(i, n, t, norm, 0, off); });
    }
    g.bindVertexArray(mesh.vaos[key]); g.drawElements(g.TRIANGLES, mesh.indices, g.UNSIGNED_INT, 0);
  }

  compile(p) {
    if (p.program) return p;
    const g = this.g, q = p.program = g.createProgram();
    for (const [kind, text] of [[g.VERTEX_SHADER, p.vert], [g.FRAGMENT_SHADER, p.frag]]) { const s = g.createShader(kind); g.shaderSource(s, text); g.compileShader(s); g.attachShader(q, s); if (!g.getShaderParameter(s, g.COMPILE_STATUS)) throw new Error(p.name + ': ' + g.getShaderInfoLog(s)); }
    p.attributes.forEach((_, i) => g.bindAttribLocation(q, i, 'corner' + i));
    g.linkProgram(q); if (!g.getProgramParameter(q, g.LINK_STATUS)) throw new Error(p.name + ': ' + g.getProgramInfoLog(q));
    // Where every number goes in the blocks SPIRV-Cross has put them in.
    p.blocks = []; const blocks = g.getProgramParameter(q, g.ACTIVE_UNIFORM_BLOCKS);
    for (let b = 0; b < blocks; b++) {
      const list = [...g.getActiveUniformBlockParameter(q, b, g.UNIFORM_BLOCK_ACTIVE_UNIFORM_INDICES)], get = k => g.getActiveUniforms(q, list, k), size = g.getActiveUniformBlockParameter(q, b, g.UNIFORM_BLOCK_DATA_SIZE), off = get(g.UNIFORM_OFFSET), step = get(g.UNIFORM_ARRAY_STRIDE), cols = get(g.UNIFORM_MATRIX_STRIDE), rows = get(g.UNIFORM_IS_ROW_MAJOR);
      p.blocks.push({ size, buffer: g.createBuffer(), data: new Float32Array(size / 4), fields: list.map((u, i) => { const a = g.getActiveUniform(q, u); return { name: a.name.replace(/^.*\./, '').replace('[0]', ''), type: a.type, count: a.size, off: off[i] / 4, step: step[i] / 4, col: cols[i] / 4, row: rows[i] }; }) });
      g.uniformBlockBinding(q, b, b);
    }
    p.samplers = []; for (let i = 0, n = g.getProgramParameter(q, g.ACTIVE_UNIFORMS); i < n; i++) { const a = g.getActiveUniform(q, i); if (a.type === g.SAMPLER_2D || a.type === g.SAMPLER_3D) p.samplers.push([g.getUniformLocation(q, a.name), a.name.replace(/^SPIRV_Cross_Combined/, '').replace(/smp.*$/, ''), a.type === g.SAMPLER_3D ? g.TEXTURE_3D : g.TEXTURE_2D]); }
    return p;
  }
  /** Sets a pass up, the first of `from` that knows a number having the last word on it. */
  use(p, from, images) {
    const g = this.g; this.compile(p); g.useProgram(p.program);
    p.blocks.forEach((b, i) => {
      b.data.fill(0);
      for (const f of b.fields) {
        let v; for (const s of from) if (s && s[f.name] !== undefined) { v = s[f.name]; break; }
        if (v === undefined) { this.missing = this.missing || new Set(); if (!this.missing.has(f.name)) { this.missing.add(f.name); if (p.name !== 'ArenaPost' && !this.quiet) console.log('nothing says what ' + f.name + ' is, for ' + p.name); } continue; }
        if (typeof v === 'number') v = [v];
        if (f.type === g.FLOAT_MAT4) { for (let c = 0; c < 4; c++) for (let r = 0; r < 4; r++) b.data[f.off + (f.row ? r * f.col + c : c * f.col + r)] = v[r * 4 + c]; continue; } // HLSL's rows are GLSL's columns
        const n = { [g.FLOAT]: 1, [g.FLOAT_VEC2]: 2, [g.FLOAT_VEC3]: 3, [g.FLOAT_VEC4]: 4 }[f.type], wide = f.count > 1 ? v.length / f.count : n;
        for (let k = 0; k < f.count; k++) for (let c = 0; c < n; c++) b.data[f.off + k * f.step + c] = v[k * wide + c] || 0;
      }
      g.bindBufferBase(g.UNIFORM_BUFFER, i, b.buffer); g.bufferData(g.UNIFORM_BUFFER, b.data, g.STREAM_DRAW);
    });
    p.samplers.forEach(([where, name, kind], i) => { g.activeTexture(g.TEXTURE0 + i); g.bindTexture(kind, images[name] || (kind === g.TEXTURE_2D ? this.pictures.white : null)); g.uniform1i(where, i); });
    const said = k => { for (const s of from) if (s && s[k] !== undefined) return [].concat(s[k])[0]; }, cull = p.cullBy ? ['Off', 'Front', 'Back'][said(p.cullBy)] : p.cull;
    if (cull === 'Off') g.disable(g.CULL_FACE); else { g.enable(g.CULL_FACE); g.cullFace(cull === 'Front' ? g.FRONT : g.BACK); }
    let test = p.test; if (p.testBy) for (const s of from) if (s && s[p.testBy] !== undefined) { test = [].concat(s[p.testBy])[0] !== 8; break; }
    g.colorMask(!p.unseen, !p.unseen, !p.unseen, !p.unseen); g.depthMask(p.write); g.depthFunc(test ? g.LEQUAL : g.ALWAYS);
    const how = { One: g.ONE, OneMinusSrcAlpha: g.ONE_MINUS_SRC_ALPHA, SrcAlpha: g.SRC_ALPHA, Zero: g.ZERO };
    const mix = p.blendBy && p.blendBy.map(k => ({ 0: g.ZERO, 1: g.ONE, 5: g.SRC_ALPHA, 10: g.ONE_MINUS_SRC_ALPHA })[said(k)]);
    if (mix) { g.enable(g.BLEND); g.blendFunc(mix[0], mix[1]); } else if (p.blend) { const [a, b, c = a, d = b] = p.blend; g.enable(g.BLEND); g.blendFuncSeparate(how[a], how[b], how[c || a], how[d || b]); } else g.disable(g.BLEND);
  }

  /** film: numbers and no picture, so nothing may be mixed. It can be larger than the screen. */
  size(w, h, film, cw, ch, smooth) {
    if (this.w === w && this.h === h && this.film === film) return; const g = this.g; this.w = w; this.h = h; this.film = film; this.canvas.width = cw; this.canvas.height = ch;
    if (film) {
      this.fine = this.picture = this.target(w, h, true); g.bindTexture(g.TEXTURE_2D, this.fine.tex); for (const k of [g.TEXTURE_MIN_FILTER, g.TEXTURE_MAG_FILTER]) g.texParameteri(g.TEXTURE_2D, k, smooth ? g.LINEAR : g.NEAREST);
      const r = g.createRenderbuffer(); g.bindRenderbuffer(g.RENDERBUFFER, r); g.renderbufferStorage(g.RENDERBUFFER, g.DEPTH_COMPONENT32F, w, h); g.framebufferRenderbuffer(g.FRAMEBUFFER, g.DEPTH_ATTACHMENT, g.RENDERBUFFER, r);
      this.depth = this.depthOnly(w, h); this.targets = {}; return;
    }
    this.fine = { fb: g.createFramebuffer() }; g.bindFramebuffer(g.FRAMEBUFFER, this.fine.fb);
    for (const [format, at] of [[g.RGBA16F, g.COLOR_ATTACHMENT0], [g.DEPTH_COMPONENT32F, g.DEPTH_ATTACHMENT]]) { const r = g.createRenderbuffer(); g.bindRenderbuffer(g.RENDERBUFFER, r); g.renderbufferStorageMultisample(g.RENDERBUFFER, 4, format, w, h); g.framebufferRenderbuffer(g.FRAMEBUFFER, at, g.RENDERBUFFER, r); }
    this.picture = this.target(w, h, true); this.depth = this.depthOnly(w, h); this.targets = {};
  }

  shoot(scene, shot, bytes, shaders, how) {
    const g = this.g, w = shot.width, h = shot.height; this.size(w, h, shot.film || null, shot.screenWidth, shot.screenHeight, shot.smooth); g.enable(g.DEPTH_TEST);
    let { eye, right, up, ahead, fov } = shot;
    if (how.eye) { eye = how.eye; ahead = V.unit(V.sub(how.to, eye)); right = V.unit(V.cross([0, 1, 0], ahead)); up = V.cross(ahead, right); fov = how.fov || fov; }
    const n = shot.near, f = shot.far, view = M.look(eye, right, up, ahead), all = M.mul(M.lens(fov, w / h, n, f), view), I = new Float64Array([1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1]);
    // One picture of the shadows, round where the camera looks.
    const reach = how.reach || REACH, s = how.shade || reach * 0.62, mid = V.add(eye, ahead, reach * 0.45), sf = shot.sun, sr = V.unit(V.cross(Math.abs(sf[1]) > 0.99 ? [1, 0, 0] : [0, 1, 0], sf)), su = V.cross(sf, sr), pixel = 2 * s / SHADE;
    const snap = V.add(V.add(V.add([0, 0, 0], sr, Math.round(V.dot(mid, sr) / pixel) * pixel), su, Math.round(V.dot(mid, su) / pixel) * pixel), sf, V.dot(mid, sf)), shadeAll = M.mul(M.flat(s, -1200, 400), M.look(snap, sr, su, sf));
    const unity = { unity_MatrixVP: all, unity_MatrixV: view, _WorldSpaceCameraPos: eye, _ZBufferParams: [1 - f / n, f / n, (1 - f / n) / f, 1 / n], _ScreenParams: [w, h, 1 + 1 / w, 1 + 1 / h], _ProjectionParams: [1, n, f, 1 / f], _Time: [0, 0.37, 0, 0], _WorldSpaceLightPos0: [...shot.sun.map(v => -v), 0], press_ToShade: shadeAll, press_ShadeSize: [1 / SHADE, pixel, REACH, 1 / 1600] };
    const globals = { ...shot.globals, ...how.globals }, images = { press_Shade: this.shade.tex, _CameraDepthTexture: this.depth.tex }; for (const k in shot.images) images[k] = this.pictures[shot.images[k]];
    const place = m => ({ unity_ObjectToWorld: m, unity_WorldToObject: M.invert(m) }), queue = t => { const m = shot.materials[t.material]; return m.queue >= 0 ? m.queue : shaders[m.shader].passes[0].queue; };
    const things = shot.things.filter(t => !how.without || !how.without.test(t.name)).map(t => ({ ...t, m: shot.materials[t.material], queue: queue(t), away: Math.hypot(...V.sub(t.middle, eye)) }));
    const planes = [0, 1, 2, 3].map(k => { const a = k >> 1, sg = k & 1 ? -1 : 1, q = [0, 1, 2, 3].map(c => all[c * 4 + 3] + sg * all[c * 4 + a]), l = Math.hypot(q[0], q[1], q[2]); return q.map(v => v / l); });
    const seen = t => t.size > 9000 || planes.every(p => V.dot(p, t.middle) + p[3] > -t.size), mesh = t => this.uploaded[t.mesh] || (this.uploaded[t.mesh] = this.mesh(bytes, scene.meshes[t.mesh]));
    const theirs = m => { if (!m.own) { m.own = Object.create(images); for (const k in m.images) m.own[k] = this.pictures[m.images[k]]; } return m.own; };
    const put = (t, mode, extra) => { const sh = shaders[t.m.shader], block = t.block >= 0 ? scene.blocks[t.block] : null; for (const p of sh.passes) if (p.mode === mode || mode === 'Lit' && p.mode !== 'ShadowCaster') { this.use(p, [extra, place(t.at), block, t.m.values, globals, unity, sh.defaults], t.pictures ? Object.assign(Object.create(theirs(t.m)), Object.fromEntries(Object.entries(t.pictures).map(([k, v]) => [k, this.pictures[v]]))) : theirs(t.m)); this.draw(mesh(t), p); } };
    const solid = things.filter(t => t.queue <= 2500).sort((a, b) => a.queue - b.queue);

    // Shadows only make it dark: what is in the shade is read as a picture, so nothing may be written to it later.
    const nothing = { ...images, press_Shade: null, _CameraDepthTexture: null }; void nothing;
    g.bindFramebuffer(g.FRAMEBUFFER, this.shade.fb); g.viewport(0, 0, SHADE, SHADE); g.depthMask(true); g.clearDepth(1); g.clear(g.DEPTH_BUFFER_BIT);
    images.press_Shade = images._CameraDepthTexture = this.pictures.white;
    for (const t of solid) if (t.casts && Math.hypot(...V.sub(t.middle, mid)) < t.size + s * 1.5 + 900) put(t, 'ShadowCaster', { unity_MatrixVP: shadeAll });
    g.bindFramebuffer(g.FRAMEBUFFER, this.depth.fb); g.viewport(0, 0, w, h); g.depthMask(true); g.clear(g.DEPTH_BUFFER_BIT);
    for (const t of solid) if (seen(t)) put(t, 'ShadowCaster');
    images.press_Shade = this.shade.tex; images._CameraDepthTexture = this.depth.tex;
    if (shot.map) { // a picture from somewhere else, one shader for everything: numbers, white where there is nothing
      const q = shot.map, m = this.maps = this.maps || {}, o = m[q.image] = m[q.image] || (() => {
        const o = this.target(q.size, q.size, true); g.bindTexture(g.TEXTURE_2D, o.tex); g.texImage2D(g.TEXTURE_2D, 0, g.RGBA32F, q.size, q.size, 0, g.RGBA, g.FLOAT, null); for (const k of [g.TEXTURE_MIN_FILTER, g.TEXTURE_MAG_FILTER]) g.texParameteri(g.TEXTURE_2D, k, g.NEAREST);
        const r = g.createRenderbuffer(); g.bindRenderbuffer(g.RENDERBUFFER, r); g.renderbufferStorage(g.RENDERBUFFER, g.DEPTH_COMPONENT32F, q.size, q.size); g.bindFramebuffer(g.FRAMEBUFFER, o.fb); g.framebufferRenderbuffer(g.FRAMEBUFFER, g.DEPTH_ATTACHMENT, g.RENDERBUFFER, r); return o;
      })(), pass = shaders[q.shader].passes[0], from = M.mul(M.lens(q.fov, 1, q.near, q.far), M.look(q.eye, q.right, q.up, q.ahead));
      g.bindFramebuffer(g.FRAMEBUFFER, o.fb); g.viewport(0, 0, q.size, q.size); g.depthMask(true); g.colorMask(true, true, true, true); g.clearColor(1, 1, 1, 1); g.clear(g.COLOR_BUFFER_BIT | g.DEPTH_BUFFER_BIT);
      for (const t of solid) if (!(q.without & 1 << t.layer)) { this.use(pass, [{ unity_MatrixVP: from }, place(t.at), globals, unity], {}); this.draw(mesh(t), pass); }
      images[q.image] = o.tex; g.viewport(0, 0, w, h);
    }

    g.bindFramebuffer(g.FRAMEBUFFER, this.fine.fb); g.depthMask(true); { const [r = 0, gr = 0, b = 0, a = 1] = shot.back || []; g.clearColor(r, gr, b, shot.film ? a : 1); } g.clear(g.COLOR_BUFFER_BIT | g.DEPTH_BUFFER_BIT);
    for (const t of solid) if (seen(t)) put(t, 'Lit', t.takes ? null : { press_ShadeSize: [0, 0, 1, 1] });
    if (shot.sky >= 0) { const sky = shaders[shot.materials[shot.sky].shader]; g.depthRange(1, 1);
    this.use(sky.passes[0], [place(new Float64Array([10, 0, 0, 0, 0, 10, 0, 0, 0, 0, 10, 0, ...eye, 1])), shot.materials[shot.sky].values, globals, unity, sky.defaults], images); this.draw(this.cube, sky.passes[0]); g.depthRange(0, 1); }
    for (const t of things.filter(t => t.queue > 2500).sort((a, b) => a.queue - b.queue || b.away - a.away)) if (seen(t)) put(t, 'Lit');
    g.depthMask(true); g.colorMask(true, true, true, true); if (!shot.film) { g.bindFramebuffer(g.READ_FRAMEBUFFER, this.fine.fb); g.bindFramebuffer(g.DRAW_FRAMEBUFFER, this.picture.fb); g.blitFramebuffer(0, 0, w, h, 0, 0, w, h, g.COLOR_BUFFER_BIT, g.NEAREST); }

    const drawn = { [shot.film || 'picture']: this.picture }; g.disable(g.DEPTH_TEST);
    for (const b of shot.post) {
      const post = shaders[b.shader || 'ArenaPost'];
      const to = b.to && (drawn[b.to] = this.targets[b.to + b.width] = this.targets[b.to + b.width] || this.target(b.width, b.height, b.hdr)), from = drawn[b.from] ? drawn[b.from].tex : this.pictures[b.from];
      const own = { ...images, _MainTex: from }; for (const k in b.textures) own[k] = (drawn[b.textures[k]] || { tex: this.pictures[b.textures[k]] }).tex;
      g.bindFramebuffer(g.FRAMEBUFFER, to ? to.fb : null); g.viewport(0, 0, b.width, b.height);
      this.use(post.passes[b.pass], [b.values, { _MainTex_TexelSize: [1 / b.fromWidth, 1 / b.fromHeight, b.fromWidth, b.fromHeight] }, globals, unity, post.defaults], own); this.draw(this.quad, post.passes[b.pass]);
    }
    if (!shot.post.length) { g.bindFramebuffer(g.READ_FRAMEBUFFER, this.picture.fb); g.bindFramebuffer(g.DRAW_FRAMEBUFFER, null); g.blitFramebuffer(0, 0, w, h, 0, 0, w, h, g.COLOR_BUFFER_BIT, g.NEAREST); } // the picture is ready as it is
    if (shot.film && !shot.post.length) { const t = this.pictures[shot.film] = this.picture.tex; g.bindTexture(g.TEXTURE_2D, t); for (const k of [g.TEXTURE_MIN_FILTER, g.TEXTURE_MAG_FILTER]) g.texParameteri(g.TEXTURE_2D, k, g.LINEAR); this.w = 0; } // a mirror: the next shots show it
    const e = g.getError(); if (e) console.log('GL error ' + e);
  }
}

/** A picture in another colour, upright: Unity keeps them from the bottom up. */
function tinted(name, r, g, b, a) {
  const { bytes, size } = press.raw[name], o = document.createElement('canvas'), n = bytes.length / 4 / size; o.width = size; o.height = n; const d = o.getContext('2d'), px = d.createImageData(size, n);
  for (let y = 0; y < n; y++) for (let x = 0; x < size; x++) { const s = ((n - 1 - y) * size + x) * 4, t = (y * size + x) * 4; px.data[t] = bytes[s] * r; px.data[t + 1] = bytes[s + 1] * g; px.data[t + 2] = bytes[s + 2] * b; px.data[t + 3] = bytes[s + 3] * a; }
  d.putImageData(px, 0, 0); return o;
}

/** Roughly what the HUD puts over it. */
function hud(c, shot, scale) {
  for (const [what, x, y, w, h, r, g, b, a, size, align, line, text, pen, ...more] of shot.hud) {
    if (what === 'image' || what === 'label') { // with a matrix in place of the outline
      c.save(); c.scale(scale, scale); c.transform(...line);
      if (what === 'image') { const full = more[0]; if (full) { c.beginPath(); c.rect(x, y + h * (1 - full), w, h * full); c.clip(); } c.drawImage(tinted(size, r, g, b, a), x, y, w, h); }
      else { c.font = `${size}px Theirs${pen || ''}`; c.textAlign = ['left', 'center', 'right'][align % 3]; c.textBaseline = 'middle'; c.fillStyle = `rgba(${r * 255 | 0},${g * 255 | 0},${b * 255 | 0},${a})`; c.fillText(text, x + w * (align % 3) / 2, y + h / 2); }
      c.restore(); continue;
    }
    if (what === 'type') { // letters of a size with ink round them, turned and grown: size is the size, align the side, line the edge, pen the font, then degrees and how much larger
      const [turn, grow, ink] = more; c.save(); c.scale(scale, scale); c.translate(x, y); c.rotate(turn * Math.PI / 180); c.scale(grow, grow); c.globalAlpha = a;
      c.font = `${size}px Theirs${pen || ''}`; c.textAlign = ['left', 'center', 'right'][align + 1]; c.textBaseline = 'middle'; c.lineJoin = 'round'; c.lineWidth = line * 2; c.strokeStyle = ink; if (line) c.strokeText(text, 0, 0); c.fillStyle = `rgb(${r * 255 | 0},${g * 255 | 0},${b * 255 | 0})`; c.fillText(text, 0, 0); c.restore(); continue;
    }
    if (what === 'panel' || what === 'slant') {
      c.save(); c.scale(scale, scale); c.fillStyle = `rgba(${r * 255 | 0},${g * 255 | 0},${b * 255 | 0},${a})`; c.beginPath();
      if (what === 'panel') c.roundRect(x, y, w, h, Math.min(size, w / 2, h / 2)); else { c.moveTo(x + size, y); c.lineTo(x + w, y); c.lineTo(x + w - size, y + h); c.lineTo(x, y + h); }
      c.fill(); c.restore(); continue;
    }
    const color = o => `rgba(${r * 255 | 0},${g * 255 | 0},${b * 255 | 0},${o})`; c.save(); c.scale(scale, scale); c.fillStyle = color(a);
    if (what === 'fill') c.fillRect(x, y, w, h);
    else if (what === 'triangle') { c.beginPath(); c.moveTo(x + w / 2, y); c.lineTo(x + w, y + h); c.lineTo(x, y + h); c.fill(); }
    else if (what === 'circle') { c.beginPath(); c.ellipse(x + w / 2, y + h / 2, w / 2, h / 2, 0, 0, 7); c.fill(); }
    else if (what === 'vignette') { c.translate(x + w / 2, y + h / 2); c.scale(w / 2, h / 2); const q = c.createRadialGradient(0, 0, 0.55, 0, 0, 1.35); for (let i = 0; i <= 8; i++) { const t = i / 8; q.addColorStop(t, color(a * t * t * (3 - 2 * t))); } c.fillStyle = q; c.fillRect(-1, -1, 2, 2); }
    else if (what === 'spatter') { // as UI.Spatter has it, with noise of its own
      const n = 256, o = document.createElement('canvas'), d = (o.width = o.height = n, o.getContext('2d')), px = d.createImageData(n, n), step = (a, z, v) => Math.min(1, Math.max(0, (v - a) / (z - a)));
      const dot = (i, j) => { const s = Math.sin(i * 127.1 + j * 311.7) * 43758.5453; return s - Math.floor(s); }, noise = (u, v) => { const i = Math.floor(u), j = Math.floor(v), f = u - i, q = v - j, a = f * f * (3 - 2 * f), e = q * q * (3 - 2 * q); return (dot(i, j) * (1 - a) + dot(i + 1, j) * a) * (1 - e) + (dot(i, j + 1) * (1 - a) + dot(i + 1, j + 1) * a) * e; };
      for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) {
        const u = i / (n - 1), v = j / (n - 1), wet = noise(u * 7 + 3, v * 7 + 9) * 0.5 + noise(u * 19, v * 19 + 40) * 0.32 + noise(u * 47 + 70, v * 47) * 0.18 + (Math.hypot(u - 0.5, v - 0.5) * 2 - 1.08) * 0.75, t = step(0.5, 0.58, wet);
        px.data.set([r * 255, g * 255, b * 255, t * t * (3 - 2 * t) * (0.65 + 0.35 * step(0.55, 0.85, wet)) * a * 255], (j * n + i) * 4);
      }
      d.putImageData(px, 0, 0); c.drawImage(o, x, y, w, h);
    }
    else if (what === 'scope') { const cx = x + w / 2, cy = y + h / 2, l = h * 0.435; c.beginPath(); c.rect(x, y, w, h); c.moveTo(cx + l, cy); c.arc(cx, cy, l, 0, Math.PI * 2, true); c.fill('evenodd'); c.fillRect(cx - l, cy - 1, l - 9, 2); c.fillRect(cx + 9, cy - 1, l - 9, 2); c.fillRect(cx - 1, cy - l, 2, l - 9); c.fillRect(cx - 1, cy + 9, 2, l - 9); }
    else if (what === 'glow') { const q = c.createRadialGradient(x + w / 2, y + h / 2, 0, x + w / 2, y + h / 2, w / 2); q.addColorStop(0, color(a)); q.addColorStop(1, color(0)); c.fillStyle = q; c.translate(0, y + h / 2); c.scale(1, h / w); c.translate(0, -(y + h / 2)); c.fillRect(x, y + h / 2 - w / 2, w, w); }
    else { c.font = `bold ${size * 0.8}px sans-serif`; c.textAlign = ['left', 'center', 'right'][align % 3]; c.textBaseline = ['top', 'middle', 'bottom'][align / 3 | 0]; const px = x + w * (align % 3) / 2, py = y + h * (align / 3 | 0) / 2, plain = text.replace(/<.*?>/g, ''); c.lineWidth = line * 2; c.strokeStyle = `rgba(0,0,0,${a})`; if (line) c.strokeText(plain, px, py); c.fillText(plain, px, py); }
    c.restore();
  }
}
