// Draws in a browser what Program.cs wrote down: shadows, solid things, light in the air, glow and smoke, and then what a camera does to it.
'use strict';
const V = { dot: (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], cross: (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]], unit: a => { const l = Math.hypot(...a) || 1; return a.map(v => v / l); }, sub: (a, b) => a.map((v, i) => v - b[i]) };
const M = { // by column; Unity's world is left-handed
  mul(a, b) { const o = new Float32Array(16); for (let c = 0; c < 4; c++) for (let r = 0; r < 4; r++) for (let k = 0; k < 4; k++) o[c * 4 + r] += a[k * 4 + r] * b[c * 4 + k]; return o; },
  look: (p, r, u, f) => new Float64Array([r[0], u[0], f[0], 0, r[1], u[1], f[1], 0, r[2], u[2], f[2], 0, -V.dot(r, p), -V.dot(u, p), -V.dot(f, p), 1]),
  lens(fov, aspect, n, f) { const t = Math.tan(fov * Math.PI / 360); return new Float64Array([1 / (t * aspect), 0, 0, 0, 0, 1 / t, 0, 0, 0, 0, (f + n) / (f - n), 1, 0, 0, -2 * f * n / (f - n), 0]); },
};
const NEAR = 0.06, FAR = 400, SHADE = 1024;

class Film {
  async start(w, h) {
    this.w = w; this.h = h; const canvas = this.canvas = Object.assign(document.createElement('canvas'), { width: w, height: h }); document.body.append(canvas);
    const g = this.g = canvas.getContext('webgl2', { antialias: false, alpha: false, preserveDrawingBuffer: true }); if (!g.getExtension('EXT_color_buffer_float')) throw 'no float pictures'; g.getExtension('OES_texture_float_linear'); g.frontFace(g.CW);
    const p = this.p = {}; const make = (name, v, f) => p[name] = this.program(name, v, f);
    make('shadow', SHADOW_V, SHADOW_F); make('solid', SOLID_V, SOLID_F); make('card', CARD_V, CARD_F);
    for (const [name, f] of Object.entries({ sky: SKY_F, air: AIR_F, soften: SOFTEN_F, add: ADD_F, tile: TILE_F, smear: SMEAR_F, focus: FOCUS_F, down: DOWN_F, up: UP_F, last: LAST_F, title: TITLE_F })) make(name, FULL, f);
    this.table = await (await fetch('table.json')).json(); const all = await (await fetch('meshes.bin')).arrayBuffer(); this.meshes = this.table.meshes.map(m => this.mesh(m, all));
    const grit = new Uint8Array(await (await fetch('grit.bin')).arrayBuffer()), side = Math.sqrt(grit.length / 4); this.grit = this.picture(side, side, g.RGBA8, g.RGBA, g.UNSIGNED_BYTE, grit, true); this.empty = g.createVertexArray();
    // What it's drawn into.
    const buffer = (format) => { const r = g.createRenderbuffer(); g.bindRenderbuffer(g.RENDERBUFFER, r); g.renderbufferStorageMultisample(g.RENDERBUFFER, 4, format, w, h); return r; };
    this.many = g.createFramebuffer(); const a = buffer(g.RGBA16F), b = buffer(g.RG16F), d = buffer(g.DEPTH_COMPONENT24); g.bindFramebuffer(g.FRAMEBUFFER, this.many); g.framebufferRenderbuffer(g.FRAMEBUFFER, g.COLOR_ATTACHMENT0, g.RENDERBUFFER, a); g.framebufferRenderbuffer(g.FRAMEBUFFER, g.COLOR_ATTACHMENT1, g.RENDERBUFFER, b); g.framebufferRenderbuffer(g.FRAMEBUFFER, g.DEPTH_ATTACHMENT, g.RENDERBUFFER, d);
    this.colour = this.target(w, h); this.other = this.target(w, h); this.moves = this.target(w, h, g.RG16F, g.RG, true); this.depth = this.target(w, h, g.DEPTH_COMPONENT24, g.DEPTH_COMPONENT, true);
    const s = Math.ceil(w / 2), u = Math.ceil(h / 2); this.air = this.target(s, u); this.air2 = this.target(s, u); this.TILE = 20; const tw = Math.ceil(w / 20), th = Math.ceil(h / 20); this.t1 = this.target(tw, h, g.RG16F, g.RG, true); this.t2 = this.target(tw, th, g.RG16F, g.RG, true); this.t3 = this.target(tw, th, g.RG16F, g.RG);  this.t4 = this.target(tw, th, g.RG16F, g.RG);
    this.chain = []; for (let i = 1; i <= 6; i++) this.chain.push(this.target(Math.max(2, w >> i), Math.max(2, h >> i)));
    this.shade = g.createTexture(); g.bindTexture(g.TEXTURE_2D_ARRAY, this.shade); g.texStorage3D(g.TEXTURE_2D_ARRAY, 1, g.DEPTH_COMPONENT24, SHADE, SHADE, SHADES); for (const [k, v] of [[g.TEXTURE_MIN_FILTER, g.LINEAR], [g.TEXTURE_MAG_FILTER, g.LINEAR], [g.TEXTURE_WRAP_S, g.CLAMP_TO_EDGE], [g.TEXTURE_WRAP_T, g.CLAMP_TO_EDGE], [g.TEXTURE_COMPARE_MODE, g.COMPARE_REF_TO_TEXTURE], [g.TEXTURE_COMPARE_FUNC, g.LEQUAL]]) g.texParameteri(g.TEXTURE_2D_ARRAY, k, v);
    this.shadeInto = [0, 1, 2, 3].map(i => { const f = g.createFramebuffer(); g.bindFramebuffer(g.FRAMEBUFFER, f); g.framebufferTextureLayer(g.FRAMEBUFFER, g.DEPTH_ATTACHMENT, this.shade, 0, i); g.drawBuffers([g.NONE]); return f; });
    this.cards = g.createVertexArray(); g.bindVertexArray(this.cards); this.cardData = g.createBuffer(); g.bindBuffer(g.ARRAY_BUFFER, this.cardData); for (let i = 0; i < 3; i++) { g.enableVertexAttribArray(i); g.vertexAttribPointer(i, 4, g.FLOAT, false, 48, i * 16); g.vertexAttribDivisor(i, 1); }
    await this.words();
  }

  program(name, v, f) {
    const g = this.g, p = g.createProgram(); for (const [kind, text] of [[g.VERTEX_SHADER, v], [g.FRAGMENT_SHADER, f]]) { const s = g.createShader(kind); g.shaderSource(s, text); g.compileShader(s); if (!g.getShaderParameter(s, g.COMPILE_STATUS)) throw name + ': ' + g.getShaderInfoLog(s); g.attachShader(p, s); }
    g.linkProgram(p); if (!g.getProgramParameter(p, g.LINK_STATUS)) throw name + ': ' + g.getProgramInfoLog(p);
    const at = {}, n = g.getProgramParameter(p, g.ACTIVE_UNIFORMS); for (let i = 0; i < n; i++) { const u = g.getActiveUniform(p, i), key = u.name.replace('[0]', ''); at[key] = { at: g.getUniformLocation(p, u.name), type: u.type }; } return { p, at };
  }
  /** Turns a program on, with everything it wants to know. Pictures are { texture }. */
  use(name, values) {
    const g = this.g, { p, at } = this.p[name]; g.useProgram(p); let unit = 0;
    for (const [key, { at: where, type }] of Object.entries(at)) {
      const v = values[key]; if (v === undefined) throw `${name} wants ${key}`;
      if (type === g.SAMPLER_2D || type === g.SAMPLER_2D_ARRAY_SHADOW) { g.activeTexture(g.TEXTURE0 + unit); g.bindTexture(type === g.SAMPLER_2D ? g.TEXTURE_2D : g.TEXTURE_2D_ARRAY, v.texture || v); g.uniform1i(where, unit++); }
      else if (type === g.FLOAT) g.uniform1f(where, v); else if (type === g.INT) g.uniform1i(where, v); else if (type === g.FLOAT_VEC2) g.uniform2fv(where, v); else if (type === g.FLOAT_VEC3) g.uniform3fv(where, v); else if (type === g.FLOAT_VEC4) g.uniform4fv(where, v); else g.uniformMatrix4fv(where, false, v);
    }
  }
  picture(w, h, format, kind, type, data, repeat, nearest) { const g = this.g, t = g.createTexture(); g.bindTexture(g.TEXTURE_2D, t); g.texImage2D(g.TEXTURE_2D, 0, format, w, h, 0, kind, type, data); const wrap = repeat ? g.REPEAT : g.CLAMP_TO_EDGE; g.texParameteri(g.TEXTURE_2D, g.TEXTURE_WRAP_S, wrap); g.texParameteri(g.TEXTURE_2D, g.TEXTURE_WRAP_T, wrap); if (repeat) g.generateMipmap(g.TEXTURE_2D); g.texParameteri(g.TEXTURE_2D, g.TEXTURE_MIN_FILTER, nearest ? g.NEAREST : repeat ? g.LINEAR_MIPMAP_LINEAR : g.LINEAR); g.texParameteri(g.TEXTURE_2D, g.TEXTURE_MAG_FILTER, nearest ? g.NEAREST : g.LINEAR); return t; }
  target(w, h, format = this.g.RGBA16F, kind = this.g.RGBA, nearest = false) { const g = this.g, deep = format === g.DEPTH_COMPONENT24, texture = this.picture(w, h, format, kind, deep ? g.UNSIGNED_INT : g.HALF_FLOAT, null, false, nearest), into = g.createFramebuffer(); g.bindFramebuffer(g.FRAMEBUFFER, into); g.framebufferTexture2D(g.FRAMEBUFFER, deep ? g.DEPTH_ATTACHMENT : g.COLOR_ATTACHMENT0, g.TEXTURE_2D, texture, 0); return { texture, into, w, h }; }
  mesh(m, all) {
    const g = this.g, a = g.createVertexArray(); g.bindVertexArray(a); const v = g.createBuffer(); g.bindBuffer(g.ARRAY_BUFFER, v); g.bufferData(g.ARRAY_BUFFER, new Uint8Array(all, m.at, m.corners * 36), g.STATIC_DRAW);
    [[3, g.FLOAT, false, 0], [3, g.FLOAT, false, 12], [4, g.UNSIGNED_BYTE, true, 24], [2, g.FLOAT, false, 28]].forEach(([n, type, norm, off], i) => { g.enableVertexAttribArray(i); g.vertexAttribPointer(i, n, type, norm, 36, off); });
    const e = g.createBuffer(); g.bindBuffer(g.ELEMENT_ARRAY_BUFFER, e); g.bufferData(g.ELEMENT_ARRAY_BUFFER, new Uint8Array(all, m.at + m.corners * 36, m.count * 4), g.STATIC_DRAW);
    const own = g.createBuffer(); g.bindBuffer(g.ARRAY_BUFFER, own); for (let i = 0; i < 8; i++) { g.enableVertexAttribArray(4 + i); g.vertexAttribPointer(4 + i, 4, g.FLOAT, false, 128, i * 16); g.vertexAttribDivisor(4 + i, 1); } return { ...m, a, own };
  }
  fill(into, name, values, w, h) { const g = this.g; g.bindFramebuffer(g.FRAMEBUFFER, into ? into.into : null); g.viewport(0, 0, w || into.w, h || into.h); this.use(name, values); g.bindVertexArray(this.empty); g.drawArrays(g.TRIANGLES, 0, 3); }

  /** Draws all things of which a ball round them passes `seen`. */
  draw(head, data, seen) {
    const g = this.g, list = head.meshes; let i = 0;
    while (i < list.length) {
      const m = this.meshes[list[i]], keep = []; let j = i;
      for (; j < list.length && list[j] === list[i]; j++) { const o = j * 32, [x, y, z] = m.middle, at = [0, 4, 8].map(r => data[o + r] * x + data[o + r + 1] * y + data[o + r + 2] * z + data[o + r + 3]), big = Math.max(...[0, 1, 2].map(c => Math.hypot(data[o + c], data[o + 4 + c], data[o + 8 + c]))); if (seen(at, m.size * big)) keep.push(j); }
      i = j; if (!keep.length) continue; const own = new Float32Array(keep.length * 32); keep.forEach((k, n) => own.set(data.subarray(k * 32, k * 32 + 32), n * 32));
      g.bindVertexArray(m.a); g.bindBuffer(g.ARRAY_BUFFER, m.own); g.bufferData(g.ARRAY_BUFFER, own, g.DYNAMIC_DRAW); g.drawElementsInstanced(g.TRIANGLES, m.count, g.UNSIGNED_INT, 0, keep.length);
    }
  }

  async frame(file) {
    const g = this.g, raw = await (await fetch(file)).arrayBuffer(), n = new DataView(raw).getInt32(0, true), head = JSON.parse(new TextDecoder().decode(new Uint8Array(raw, 4, n))), data = new Float32Array(raw, 4 + n), { w, h } = this, size = [w, h], near = [NEAR, FAR], t = head.t;
    let now = this.colour, spare = this.other; const swap = () => [now, spare] = [spare, now];
    g.disable(g.BLEND); g.disable(g.DEPTH_TEST); g.disable(g.CULL_FACE);
    if (head.shot === 'title') this.title(t, now);
    else {
      const lens = c => M.mul(M.lens(c.fov, w / h, NEAR, FAR), M.look(c.eye, c.right, c.up, c.ahead)), see = lens(head), was = lens(head.before), ty = Math.tan(head.fov * Math.PI / 360), tx = ty * w / h, ty0 = Math.tan(head.before.fov * Math.PI / 360);
      // The lamps that matter most here, and what stands in their light.
      const lamps = head.lamps.filter(l => l.power > 0.003).map(l => ({ ...l, d: Math.hypot(...V.sub(l.at, head.eye)) })).filter(l => l.d - l.reach < 95).sort((a, b) => (b.power * b.reach / (b.d + 6)) - (a.power * a.reach / (a.d + 6))).slice(0, LAMPS), pack = () => new Float32Array(LAMPS * 4), lAt = pack(), lWay = pack(), lColour = pack(), lMore = pack(), lSee = new Float32Array(16 * SHADES); let shades = 0;
      g.enable(g.DEPTH_TEST); g.depthMask(true); g.depthFunc(g.LEQUAL); g.enable(g.POLYGON_OFFSET_FILL); g.polygonOffset(1.5, 2);
      lamps.forEach((l, i) => {
        let layer = -1; if (l.shadow && l.wide > 0 && shades < SHADES) {
          layer = shades++; const f = V.unit(l.way), r = V.unit(V.cross(Math.abs(f[1]) > 0.95 ? [0, 0, 1] : [0, 1, 0], f)), u = V.cross(f, r), all = M.mul(M.lens(Math.min(l.wide + 4, 140), 1, l.near, l.reach + 1), M.look(l.at, r, u, f)); lSee.set(all, layer * 16);
          g.bindFramebuffer(g.FRAMEBUFFER, this.shadeInto[layer]); g.viewport(0, 0, SHADE, SHADE); g.clear(g.DEPTH_BUFFER_BIT); this.use('shadow', { see: all }); const half = Math.min(l.wide + 4, 140) * Math.PI / 360, sin = Math.sin(half), cos = Math.cos(half);
          this.draw(head, data, (at, size) => { const d = V.sub(at, l.at), far = Math.hypot(...d); if (far > l.reach + size) return false; if (size > 12 && size > l.reach) return false; const a = V.dot(d, f), side = Math.sqrt(Math.max(far * far - a * a, 0)); return side * cos - a * sin < size; });
        }
        lAt.set([...l.at, l.reach], i * 4); const o = Math.cos(l.wide * Math.PI / 360), c = Math.cos(l.wide * l.core * Math.PI / 360); lWay.set([...V.unit(l.way), o], i * 4); lColour.set([...l.colour.map(v => v * l.power), c], i * 4); lMore.set([l.air, layer, l.wide > 0 ? 1 : 0, 0], i * 4);
      });
      g.disable(g.POLYGON_OFFSET_FILL); const light = { lAt, lWay, lColour, lMore, lamps: lamps.length, lSee, shade: this.shade };

      g.bindFramebuffer(g.FRAMEBUFFER, this.many); g.drawBuffers([g.COLOR_ATTACHMENT0, g.COLOR_ATTACHMENT1]); g.viewport(0, 0, w, h); g.clearColor(0, 0, 0, 1); g.clear(g.COLOR_BUFFER_BIT | g.DEPTH_BUFFER_BIT); g.enable(g.CULL_FACE); g.cullFace(g.BACK);
      this.use('solid', { ...light, see, was, grit: this.grit, eye: head.eye, fog: head.fog, sky: head.sky, below: head.below, moon: head.moon, thick: head.thick, wet: 0.07 });
      const nx = Math.hypot(1, tx), ny = Math.hypot(1, ty); this.draw(head, data, (at, size) => { const d = V.sub(at, head.eye), z = V.dot(d, head.ahead), x = Math.abs(V.dot(d, head.right)), y = Math.abs(V.dot(d, head.up)); return z > -size && x - z * tx < size * nx && y - z * ty < size * ny && Math.exp(-((Math.max(0, z - size) * head.thick) ** 2)) > 0.004; });
      g.disable(g.CULL_FACE); g.depthFunc(g.EQUAL); g.bindVertexArray(this.empty); this.use('sky', { right: head.right, up: head.up, ahead: head.ahead, right0: head.before.right, up0: head.before.up, ahead0: head.before.ahead, fog: head.fog, sky: head.sky, lens: [tx, ty, ty0 * w / h, ty0], night: head.night, t, grit: this.grit });
      g.depthRange(1, 1); g.drawArrays(g.TRIANGLES, 0, 3); g.depthRange(0, 1); g.depthFunc(g.LEQUAL);
      const copy = (into, what, bit, which) => { g.bindFramebuffer(g.READ_FRAMEBUFFER, this.many); if (which !== undefined) g.readBuffer(g.COLOR_ATTACHMENT0 + which); g.bindFramebuffer(g.DRAW_FRAMEBUFFER, into); g.blitFramebuffer(0, 0, w, h, 0, 0, w, h, bit, g.NEAREST); };
      copy(now.into, 0, g.COLOR_BUFFER_BIT, 0); copy(this.moves.into, 0, g.COLOR_BUFFER_BIT, 1); copy(this.depth.into, 0, g.DEPTH_BUFFER_BIT); g.disable(g.DEPTH_TEST);

      if (lamps.some(l => l.air > 0) && head.air > 0) {
        this.fill(this.air, 'air', { ...light, depth: this.depth, grit: this.grit, eye: head.eye, right: head.right, up: head.up, ahead: head.ahead, lens: [tx, ty, 0, 0], near, t, dust: head.air, thick: head.thick, seed: Math.round(t * 24) % 64 });
        this.fill(this.air2, 'soften', { air: this.air, depth: this.depth, step_: [1 / this.air.w, 0], near }); this.fill(this.air, 'soften', { air: this.air2, depth: this.depth, step_: [0, 1 / this.air.h], near });
        g.enable(g.BLEND); g.blendFunc(g.ONE, g.ONE); this.fill(now, 'add', { a: this.air }); g.disable(g.BLEND);
      }
      if (head.cards.length) {
        const list = head.cards.map(c => ({ c, z: V.dot(V.sub(c.at, head.eye), head.ahead) })).filter(q => q.z > 0.05).sort((a, b) => b.z - a.z), all = new Float32Array(list.length * 12); list.forEach(({ c }, i) => all.set([...c.at, c.mode, c.wide, c.high, c.seed, c.soft, ...c.colour], i * 12));
        g.bindFramebuffer(g.FRAMEBUFFER, now.into); g.viewport(0, 0, w, h); g.enable(g.BLEND); g.blendFunc(g.ONE, g.ONE_MINUS_SRC_ALPHA); this.use('card', { see, eye: head.eye, up: head.up, ahead: head.ahead, depth: this.depth, grit: this.grit, near, size, t, thick: head.thick, fog: head.fog });
        g.bindVertexArray(this.cards); g.bindBuffer(g.ARRAY_BUFFER, this.cardData); g.bufferData(g.ARRAY_BUFFER, all, g.DYNAMIC_DRAW); g.drawArraysInstanced(g.TRIANGLE_STRIP, 0, 4, list.length); g.disable(g.BLEND);
      }
      // What moved is smeared; what isn't in focus is soft.
      this.fill(this.t1, 'tile', { a: this.moves, dir: [1 / w, 0], n: 20 }); this.fill(this.t2, 'tile', { a: this.t1, dir: [0, 1 / h], n: 20 }); this.fill(this.t3, 'tile', { a: this.t2, dir: [1 / this.t2.w, 0], n: 3 }); this.fill(this.t4, 'tile', { a: this.t3, dir: [0, 1 / this.t2.h], n: 3 });
      if (head.blur > 0.02) { this.fill(spare, 'focus', { a: now, depth: this.depth, size, near, focus: head.focus, blur: head.blur }); swap(); }
      this.fill(spare, 'smear', { a: now, moves: this.moves, tiles: this.t4, depth: this.depth, size, near }); swap();
    }
    let from = now; this.chain.forEach((c, i) => { this.fill(c, 'down', { a: from, px: [1 / from.w, 1 / from.h], first: i ? 0 : 1 }); from = c; });
    g.enable(g.BLEND); g.blendFunc(g.ONE, g.ONE); for (let i = this.chain.length - 1; i > 0; i--) this.fill(this.chain[i - 1], 'up', { a: this.chain[i], px: [1 / this.chain[i].w, 1 / this.chain[i].h], k: 0.85 }); g.disable(g.BLEND);
    this.fill(null, 'last', { a: now, bloom: this.chain[0], size, t, bright: head.shot === 'title' ? 1 : head.bright, black: head.shot === 'title' ? 0 : head.black, grain: 0.05, fringe: 0.012 }, w, h);
    const e = g.getError(); if (e) throw 'WebGL ' + e;
    const blob = await new Promise(r => this.canvas.toBlob(r, 'image/jpeg', 0.96)), bytes = new Uint8Array(await blob.arrayBuffer()); let s = ''; for (let i = 0; i < bytes.length; i += 32768) s += String.fromCharCode.apply(null, bytes.subarray(i, i + 32768)); return btoa(s);
  }

  // ---------------------------------------------------------------- the title

  async words() {
    for (const [name, file] of [['Anton', 'zombie.ttf'], ['Stencil', 'survival.ttf']]) { const f = new FontFace(name, `url(${file})`); await f.load(); document.fonts.add(f); }
    let seed = 7; const luck = (a = 0, b = 1) => { seed = (seed * 48271) % 2147483647; return a + (b - a) * seed / 2147483647; }, g = this.g;
    const canvas = (w, h) => { const c = Object.assign(document.createElement('canvas'), { width: w, height: h }); return [c, c.getContext('2d', { willReadFrequently: true })]; };
    const write = (text, font, W, H, wide, high) => { // letters `wide` by `high`, as parts of the picture
      const [c, x] = canvas(W, H); x.fillStyle = '#fff'; x.font = `400px ${font}`; x.textBaseline = 'alphabetic'; const m = x.measureText(text), tw = m.actualBoundingBoxLeft + m.actualBoundingBoxRight, th = m.actualBoundingBoxAscent + m.actualBoundingBoxDescent; x.setTransform(W * wide / tw, 0, 0, H * high / th, W * (1 - wide) / 2, H * (1 - high) / 2); x.fillText(text, m.actualBoundingBoxLeft, m.actualBoundingBoxAscent); x.resetTransform();
      const at = px => { const [d, y] = canvas(W, H); if (px) y.filter = `blur(${px}px)`; y.drawImage(c, 0, 0); return y.getImageData(0, 0, W, H).data; }, a = at(0), b = at(W * 0.0042), e = at(W * 0.018), o = new Uint8Array(W * H * 4);
      for (let y = 0; y < H; y++) for (let q = 0; q < W; q++) { const i = (y * W + q) * 4, j = ((H - 1 - y) * W + q) * 4; o[j] = a[i + 3]; o[j + 1] = b[i + 3]; o[j + 2] = e[i + 3]; o[j + 3] = 255; } return { texture: this.picture(W, H, g.RGBA8, g.RGBA, g.UNSIGNED_BYTE, o, false), o, W, H };
    };
    this.word = write('ZOMBIE', 'Anton', 2048, 1024, 0.80, 0.62); this.second = write('SURVIVAL', 'Stencil', 2048, 384, 0.80, 0.56);
    // Blood runs off the undersides of the letters.
    const { o, W, H } = this.word, drips = []; for (let tries = 0; tries < 900 && drips.length < 24; tries++) { const x = Math.floor(luck(0.1, 0.9) * W), ys = []; for (let y = 1; y < H; y++) if (o[(y * W + x) * 4] > 128 && o[((y - 1) * W + x) * 4] <= 128 && y > H * 0.02) ys.push(y); if (!ys.length) continue; const y = luck() < 0.72 ? ys[0] : ys[Math.floor(luck() * ys.length)], at = [(x / W - 0.5) * 1.5, (y / H - 0.5) * 0.75 + 0.004]; if (drips.some(d => Math.abs(d[0] - at[0]) < 0.022)) continue; const l = luck(); drips.push([...at, 0.02 + 0.16 * l * l, luck()]); } while (drips.length < 24) drips.push([0, 0, 0, 0]); this.drips = new Float32Array(drips.flat());
    // Blood thrown on the wall when the word lands.
    const [c, x] = canvas(1600, 900); x.fillStyle = '#fff'; const drop = (px, py, r, a, long) => { x.save(); x.translate(px, py); x.rotate(a); x.beginPath(); x.ellipse(0, 0, r * long, r, 0, 0, 7); x.fill(); x.restore(); };
    for (let i = 0; i < 430; i++) { const a = luck(0, 6.283), far = 230 + 620 * luck() ** 1.5, px = 800 + Math.cos(a) * far * 1.25, py = 440 + Math.sin(a) * far * 0.62, r = 1 + 13 * luck() ** 6 * (1.3 - far / 900); drop(px, py, Math.max(r, 0.8), Math.atan2(Math.sin(a) * 0.62, Math.cos(a) * 1.25), 1 + luck(0, 3) * far / 700); if (luck() < 0.05) for (let k = 0; k < 9; k++) drop(px + luck(-26, 26), py + luck(-22, 22), luck(1, 4), 0, 1); }
    const px = x.getImageData(0, 0, 1600, 900).data, s = new Uint8Array(px.length); for (let y = 0; y < 900; y++) for (let q = 0; q < 1600; q++) { const v = px[(y * 1600 + q) * 4 + 3]; s[((899 - y) * 1600 + q) * 4] = v; s[((899 - y) * 1600 + q) * 4 + 3] = 255; } this.splat = this.picture(1600, 900, g.RGBA8, g.RGBA, g.UNSIGNED_BYTE, s, false);
    this.sparks = Array.from({ length: 40 }, () => ({ x: luck(-0.55, 0.55), y: luck(-0.36, -0.24), u: luck(-1.1, 1.1), v: luck(0.1, 1.25), size: luck(0.5, 1.1), life: luck(0.35, 1.5) }));
  }
  title(t, into) {
    const b = t - this.table.survival, sparks = new Float32Array(160); if (b >= 0) this.sparks.forEach((s, i) => { const drag = (1 - Math.exp(-b * 1.8)) / 1.8, k = Math.max(0, 1 - b / s.life); sparks.set([s.x + s.u * drag, s.y + s.v * drag - 0.42 * b * b, s.size, k], i * 4); });
    this.fill(into, 'title', { word: this.word, second: this.second, splat: this.splat, grit: this.grit, size: [this.w, this.h], t, a: t - this.table.zombie, b, end: this.table.end, drips: this.drips, sparks });
  }
}
window.film = new Film();
