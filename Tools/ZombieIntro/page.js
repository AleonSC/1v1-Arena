// Does in a browser what the game told Unity to do (Program.cs wrote it down), with the game's own shaders.
'use strict';
class Film {
  async start(w, h, shaders) {
    this.w = w; this.h = h; this.canvas = Object.assign(document.createElement('canvas'), { width: w, height: h }); document.body.append(this.canvas);
    const g = this.g = this.canvas.getContext('webgl2', { antialias: false, alpha: false, preserveDrawingBuffer: true }); if (!g.getExtension('EXT_color_buffer_float')) throw 'no float pictures'; g.getExtension('OES_texture_float_linear');
    this.shaders = shaders; this.ready = {}; this.empty = g.createVertexArray(); this.sheets = {}; this.pictures = {};
    const get = async f => await (await fetch(f)).arrayBuffer(), table = this.table = await (await fetch('table.json')).json(), all = await get('meshes.bin'); this.meshes = table.meshes.map(m => this.mesh(m, all));
    for (const p of table.pictures) this.pictures[p.id] = { ...p, texture: this.texture(p.w, p.h, g.RGBA8, g.RGBA, g.UNSIGNED_BYTE, new Uint8Array(await get(p.id + '.picture')), p.repeat ? 'tiles' : 'smooth') };
  }
  texture(w, h, inside, kind, type, data, how) {
    const g = this.g, t = g.createTexture(); g.bindTexture(g.TEXTURE_2D, t); g.texImage2D(g.TEXTURE_2D, 0, inside, w, h, 0, kind, type, data); const wrap = how === 'tiles' ? g.REPEAT : g.CLAMP_TO_EDGE, fine = how === 'point' ? g.NEAREST : g.LINEAR; if (how === 'tiles') g.generateMipmap(g.TEXTURE_2D);
    for (const [k, v] of [[g.TEXTURE_WRAP_S, wrap], [g.TEXTURE_WRAP_T, wrap], [g.TEXTURE_MIN_FILTER, how === 'tiles' ? g.LINEAR_MIPMAP_LINEAR : fine], [g.TEXTURE_MAG_FILTER, fine]]) g.texParameteri(g.TEXTURE_2D, k, v); return t;
  }
  mesh(m, all) {
    const g = this.g, v = g.createBuffer(), e = g.createBuffer(); g.bindVertexArray(null); g.bindBuffer(g.ARRAY_BUFFER, v); g.bufferData(g.ARRAY_BUFFER, new Uint8Array(all, m.at, m.corners * 36), g.STATIC_DRAW);
    g.bindBuffer(g.ELEMENT_ARRAY_BUFFER, e); g.bufferData(g.ELEMENT_ARRAY_BUFFER, new Uint8Array(all, m.at + m.corners * 36, m.count * 4), g.STATIC_DRAW); return { ...m, v, e, ways: {} };
  }
  /** Something that's drawn into. With more than one dot to a dot, it's mixed when it's first read. */
  sheet([, id, w, h, depth, format, smooth, filter]) {
    if (this.sheets[id]) return; const g = this.g, s = this.sheets[id] = { id, w, h }, buffer = (what, n) => { const r = g.createRenderbuffer(); g.bindRenderbuffer(g.RENDERBUFFER, r); g.renderbufferStorageMultisample(g.RENDERBUFFER, n, what, w, h); return r; };
    s.into = g.createFramebuffer();
    if (format === 'Shadowmap') {
      s.texture = this.texture(w, h, g.DEPTH_COMPONENT24, g.DEPTH_COMPONENT, g.UNSIGNED_INT, null, 'smooth'); g.texParameteri(g.TEXTURE_2D, g.TEXTURE_COMPARE_MODE, g.COMPARE_REF_TO_TEXTURE); g.texParameteri(g.TEXTURE_2D, g.TEXTURE_COMPARE_FUNC, g.LEQUAL);
      g.bindFramebuffer(g.FRAMEBUFFER, s.into); g.framebufferTexture2D(g.FRAMEBUFFER, g.DEPTH_ATTACHMENT, g.TEXTURE_2D, s.texture, 0); g.drawBuffers([g.NONE]); return;
    }
    s.texture = this.texture(w, h, g.RGBA16F, g.RGBA, g.HALF_FLOAT, null, filter); g.bindFramebuffer(g.FRAMEBUFFER, s.into); g.framebufferTexture2D(g.FRAMEBUFFER, g.COLOR_ATTACHMENT0, g.TEXTURE_2D, s.texture, 0);
    if (smooth > 1) { s.mixed = s.into; s.into = g.createFramebuffer(); const c = buffer(g.RGBA16F, smooth); g.bindFramebuffer(g.FRAMEBUFFER, s.into); g.framebufferRenderbuffer(g.FRAMEBUFFER, g.COLOR_ATTACHMENT0, g.RENDERBUFFER, c); }
    if (depth) { const d = buffer(g.DEPTH_COMPONENT24, smooth > 1 ? smooth : 0); g.bindFramebuffer(g.FRAMEBUFFER, s.into); g.framebufferRenderbuffer(g.FRAMEBUFFER, g.DEPTH_ATTACHMENT, g.RENDERBUFFER, d); }
  }
  read(id) {
    const g = this.g, s = this.sheets[id]; if (!s) return this.pictures[id];
    if (s.mixed && s.dirty) { g.bindFramebuffer(g.READ_FRAMEBUFFER, s.into); g.bindFramebuffer(g.DRAW_FRAMEBUFFER, s.mixed); g.blitFramebuffer(0, 0, s.w, s.h, 0, 0, s.w, s.h, g.COLOR_BUFFER_BIT, g.NEAREST); g.bindFramebuffer(g.FRAMEBUFFER, this.target ? this.target.into : null); s.dirty = false; }
    return s;
  }
  program(name, pass) {
    const key = name + pass; if (this.ready[key]) return this.ready[key];
    const g = this.g, p = { ...this.shaders[name][pass], key }, q = p.program = g.createProgram();
    for (const [kind, text] of [[g.VERTEX_SHADER, p.vert], [g.FRAGMENT_SHADER, p.frag]]) { const s = g.createShader(kind); g.shaderSource(s, text); g.compileShader(s); g.attachShader(q, s); if (!g.getShaderParameter(s, g.COMPILE_STATUS)) throw key + ': ' + g.getShaderInfoLog(s); }
    p.attributes.forEach((_, i) => g.bindAttribLocation(q, i, 'corner' + i)); g.linkProgram(q); if (!g.getProgramParameter(q, g.LINK_STATUS)) throw key + ': ' + g.getProgramInfoLog(q);
    p.blocks = []; for (let b = 0; b < g.getProgramParameter(q, g.ACTIVE_UNIFORM_BLOCKS); b++) {
      const list = [...g.getActiveUniformBlockParameter(q, b, g.UNIFORM_BLOCK_ACTIVE_UNIFORM_INDICES)], get = k => g.getActiveUniforms(q, list, k), size = g.getActiveUniformBlockParameter(q, b, g.UNIFORM_BLOCK_DATA_SIZE), off = get(g.UNIFORM_OFFSET), step = get(g.UNIFORM_ARRAY_STRIDE), cols = get(g.UNIFORM_MATRIX_STRIDE), rows = get(g.UNIFORM_IS_ROW_MAJOR);
      p.blocks.push({ buffer: g.createBuffer(), data: new Float32Array(size / 4), fields: list.map((u, i) => { const a = g.getActiveUniform(q, u), name = a.name.replace(/^.*\./, '').replace('[0]', ''); return { name, used: new RegExp('\\.' + name + '\\b').test(p.vert + p.frag), type: a.type, count: a.size, off: off[i] / 4, step: step[i] / 4, col: cols[i] / 4, row: rows[i] }; }) }); g.uniformBlockBinding(q, b, b);
    }
    p.samplers = []; for (let i = 0; i < g.getProgramParameter(q, g.ACTIVE_UNIFORMS); i++) { const a = g.getActiveUniform(q, i); if (a.type === g.SAMPLER_2D || a.type === g.SAMPLER_2D_SHADOW) p.samplers.push([g.getUniformLocation(q, a.name), a.name.replace(/^SPIRV_Cross_Combined/, '').replace(/smp.*$/, '')]); }
    return this.ready[key] = p;
  }
  use(name, pass, own) {
    const g = this.g, p = this.program(name, pass), say = k => own[k] !== undefined ? own[k] : this.said[k]; g.useProgram(p.program);
    p.samplers.forEach(([where, k], i) => { const id = k === '_GritTex' ? this.table.noise : say(k), t = id && this.read(id); if (!t) throw `${p.key} wants ${k}`; g.activeTexture(g.TEXTURE0 + i); g.bindTexture(g.TEXTURE_2D, t.texture); g.uniform1i(where, i); });
    p.blocks.forEach((b, i) => {
      for (const f of b.fields) {
        if (!f.used) continue; const v = say(f.name); if (v === undefined) throw `${p.key} wants ${f.name}`;
        for (let n = 0; n < f.count; n++) if (f.type === g.FLOAT_MAT4) { for (let c = 0; c < 4; c++) for (let r = 0; r < 4; r++) b.data[f.off + n * f.step + (f.row ? r * f.col + c : c * f.col + r)] = v[n * 16 + c * 4 + r]; } // HLSL's rows are GLSL's columns
          else for (let c = 0; c < { [g.FLOAT]: 1, [g.FLOAT_VEC2]: 2, [g.FLOAT_VEC3]: 3, [g.FLOAT_VEC4]: 4 }[f.type]; c++) b.data[f.off + n * f.step + c] = v[n * 4 + c] || 0;
      }
      g.bindBufferBase(g.UNIFORM_BUFFER, i, b.buffer); g.bufferData(g.UNIFORM_BUFFER, b.data, g.STREAM_DRAW);
    });
    if (p.cull !== 'Off') throw p.key + ' has to say Cull Off: pictures may be drawn upside down'; g.disable(g.CULL_FACE);
    g.enable(g.DEPTH_TEST); g.depthMask(p.write); g.depthFunc(p.test ? g.LEQUAL : g.ALWAYS); g.colorMask(!p.unseen, !p.unseen, !p.unseen, !p.unseen); if (p.unseen) { g.enable(g.POLYGON_OFFSET_FILL); g.polygonOffset(1.5, 2); } else g.disable(g.POLYGON_OFFSET_FILL);
    const how = { One: g.ONE, OneMinusSrcAlpha: g.ONE_MINUS_SRC_ALPHA }; if (p.blend) { g.enable(g.BLEND); g.blendFunc(how[p.blend[0]], how[p.blend[1]]); } else g.disable(g.BLEND); return p;
  }
  draw(mesh, p, many) {
    const g = this.g, m = this.meshes[mesh], key = p.attributes.join(); let a = m.ways[key];
    if (!a) {
      g.bindVertexArray(a = m.ways[key] = g.createVertexArray()); g.bindBuffer(g.ARRAY_BUFFER, m.v); g.bindBuffer(g.ELEMENT_ARRAY_BUFFER, m.e); const at = { POSITION: [3, g.FLOAT, false, 0], NORMAL: [3, g.FLOAT, false, 12], COLOR: [4, g.UNSIGNED_BYTE, true, 24], TEXCOORD0: [2, g.FLOAT, false, 28] };
      p.attributes.forEach((k, i) => { const [n, type, norm, off] = at[k]; g.enableVertexAttribArray(i); g.vertexAttribPointer(i, n, type, norm, 36, off); });
    }
    g.bindVertexArray(a); g.drawElementsInstanced(g.TRIANGLES, m.count, g.UNSIGNED_INT, 0, many); if (this.target) this.target.dirty = true;
  }
  aim(id) { const g = this.g, s = this.target = id === null ? null : this.sheets[id]; g.bindFramebuffer(g.FRAMEBUFFER, s ? s.into : null); g.viewport(0, 0, s ? s.w : this.w, s ? s.h : this.h); }

  async frame(file) {
    const g = this.g, raw = await (await fetch(file)).arrayBuffer(), n = new DataView(raw).getInt32(0, true), head = JSON.parse(new TextDecoder().decode(new Uint8Array(raw, 4, n))); this.said = {};
    for (const l of head.lists) { const old = this.pictures[l.id]; if (old) g.deleteTexture(old.texture); this.pictures[l.id] = { ...l, texture: this.texture(l.w, l.h, l.each === 4 ? g.RGBA32F : g.R32F, l.each === 4 ? g.RGBA : g.RED, g.FLOAT, new Float32Array(raw, 4 + n + l.from * 4, l.w * l.h * l.each), 'point') }; }
    for (const o of head.orders) {
      if (o[0] === 'sheet') this.sheet(o); else if (o[0] === 'set') this.said[o[1]] = o[2]; else if (o[0] === 'target') this.aim(o[1]); else if (o[0] === 'view') g.viewport(o[1], o[2], o[3], o[4]);
      else if (o[0] === 'clear') { g.colorMask(true, true, true, true); g.depthMask(true); g.clearColor(...o[3]); g.clear((o[1] ? g.DEPTH_BUFFER_BIT : 0) | (o[2] ? g.COLOR_BUFFER_BIT : 0)); if (this.target) this.target.dirty = true; }
      else if (o[0] === 'draw') this.draw(o[1], this.use(o[2], o[3], o[5]), o[4]);
      else if (o[0] === 'blit') { this.aim(null); this.use(o[2], o[3], { ...o[4], _MainTex: o[1] }); g.bindVertexArray(this.empty); g.drawArrays(g.TRIANGLES, 0, 3); }
    }
    const e = g.getError(); if (e) throw 'WebGL ' + e;
    const blob = await new Promise(r => this.canvas.toBlob(r, 'image/jpeg', 0.96)), bytes = new Uint8Array(await blob.arrayBuffer()); let s = ''; for (let i = 0; i < bytes.length; i += 32768) s += String.fromCharCode.apply(null, bytes.subarray(i, i + 32768)); return btoa(s);
  }
}
window.film = new Film();
