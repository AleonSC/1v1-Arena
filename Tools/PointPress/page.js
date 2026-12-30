// Does again in a browser what PointEye.cs asked for: the commands that Stand.cs wrote down. Goes on top of page.js of ApexPress.
'use strict';
class PointPress extends Press {
  constructor(canvas) { super(canvas); this.films = {}; this.quiet = true; this.g.disable(this.g.CULL_FACE); }
  film(t) {
    if (this.films[t.name]) return this.films[t.name];
    const g = this.g, real = t.format === 'RFloat', tex = real ? this.texture(t.width, t.height, g.R32F, g.FLOAT, g.RED, false) : this.texture(t.width, t.height, g.RGBA8, g.UNSIGNED_BYTE, g.RGBA, false), depth = g.createRenderbuffer();
    g.bindRenderbuffer(g.RENDERBUFFER, depth); g.renderbufferStorage(g.RENDERBUFFER, g.DEPTH_COMPONENT32F, t.width, t.height);
    this.pictures[t.name] = tex; return this.films[t.name] = { ...t, tex, depth, fbs: {} };
  }
  onto(all) {
    const g = this.g, films = all.map(t => this.film(t)), key = all.map(t => t.name).join();
    if (!films[0].fbs[key]) {
      g.bindFramebuffer(g.FRAMEBUFFER, films[0].fbs[key] = g.createFramebuffer());
      films.forEach((f, i) => g.framebufferTexture2D(g.FRAMEBUFFER, g.COLOR_ATTACHMENT0 + i, g.TEXTURE_2D, f.tex, 0));
      g.framebufferRenderbuffer(g.FRAMEBUFFER, g.DEPTH_ATTACHMENT, g.RENDERBUFFER, films[0].depth); g.drawBuffers(films.map((_, i) => g.COLOR_ATTACHMENT0 + i));
      if (g.checkFramebufferStatus(g.FRAMEBUFFER) !== g.FRAMEBUFFER_COMPLETE) throw new Error('nothing can be drawn onto ' + key);
    }
    g.bindFramebuffer(g.FRAMEBUFFER, films[0].fbs[key]); g.viewport(0, 0, films[0].width, films[0].height);
  }
  still(name, bytes) {
    const [, w, kind] = name.split('.'), g = this.g, real = kind === 'float', t = this.pictures[name] = g.createTexture(), h = bytes.length / w / (real ? 16 : 4);
    (this.raw = this.raw || {})[name] = { bytes, size: +w }; g.bindTexture(g.TEXTURE_2D, t);
    g.texImage2D(g.TEXTURE_2D, 0, real ? g.RGBA32F : g.RGBA8, w, h, 0, g.RGBA, real ? g.FLOAT : g.UNSIGNED_BYTE, real ? new Float32Array(bytes.slice().buffer) : bytes);
    for (const k of [g.TEXTURE_MIN_FILTER, g.TEXTURE_MAG_FILTER]) g.texParameteri(g.TEXTURE_2D, k, g.NEAREST);
    for (const k of [g.TEXTURE_WRAP_S, g.TEXTURE_WRAP_T]) g.texParameteri(g.TEXTURE_2D, k, g.CLAMP_TO_EDGE);
  }
  run(scene, shot, bytes, shaders) {
    const g = this.g, set = this.set = this.set || {}; this.canvas.width = shot.width; this.canvas.height = shot.height; let ink = { values: {}, images: {} };
    g.enable(g.DEPTH_TEST);
    for (const s of shot.steps) {
      const pass = s.shader && shaders[s.shader].passes[s.pass], images = {}; if (pass) for (const k in ink.images) images[k] = this.pictures[ink.images[k]];
      if (s.what === 'ink') ink = s;
      else if (s.what === 'set') set[s.name] = s.value;
      else if (s.what === 'onto') { this.onto(s.to); this.many = s.to.length; }
      else if (s.what === 'clear') { g.depthMask(true); for (let i = 0; i < this.many; i++) g.clearBufferfv(g.COLOR, i, s.color); g.clearBufferfv(g.DEPTH, 0, [1]); }
      else if (s.what === 'draw') {
        const mesh = this.uploaded[s.mesh] || (this.uploaded[s.mesh] = this.mesh(bytes, scene.meshes[s.mesh]));
        for (const k in images) if (shot.steps.length && this.onNow && this.onNow.includes(ink.images[k])) delete images[k];
        this.use(pass, [s.own, { unity_ObjectToWorld: s.at }, ink.values, set], images); this.count = s.count; this.draw(mesh, pass);
      } else {
        if (s.to) this.onto([s.to]); else { g.bindFramebuffer(g.FRAMEBUFFER, null); g.viewport(0, 0, shot.width, shot.height); }
        this.use(pass, [ink.values, set], images); this.count = 1; this.draw(this.quad, pass);
        if (s.to) { const px = new Uint8Array(s.to.width * s.to.height * 4); g.readPixels(0, 0, s.to.width, s.to.height, g.RGBA, g.UNSIGNED_BYTE, px); this.raw[s.to.name] = { bytes: px, size: s.to.width }; }
      }
      this.onNow = s.what === 'onto' ? s.to.map(t => t.name) : this.onNow;
    }
    const e = g.getError(); if (e) console.log('GL error ' + e);
  }
  draw(mesh, p) {
    const g = this.g, key = p.attributes.join();
    if (!mesh.vaos[key]) {
      g.bindVertexArray(mesh.vaos[key] = g.createVertexArray()); g.bindBuffer(g.ARRAY_BUFFER, mesh.buffer); g.bindBuffer(g.ELEMENT_ARRAY_BUFFER, mesh.ib);
      p.attributes.forEach((a, i) => { const [n, t, norm, off] = mesh.at[a]; g.enableVertexAttribArray(i); g.vertexAttribPointer(i, n, t, norm, 0, off); });
    }
    g.bindVertexArray(mesh.vaos[key]); g.drawElementsInstanced(g.TRIANGLES, mesh.indices, g.UNSIGNED_INT, 0, this.count);
  }
}
