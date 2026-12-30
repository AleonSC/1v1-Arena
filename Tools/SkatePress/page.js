// Draws in a browser what Press.cs wrote down, with the game's own shaders, in the game's own order: the sky in the ice, whatever stands on
// the banks upside down in it, the ice, everything upright, and what PostFx.cs does to it all. On top of ApexPress/page.js.
'use strict';
class SkatePress extends Press {
  async load(names) {
    this.pictures.grey = this.plain(110); // for light that hasn't been baked yet
    const g = this.g, any = g.getExtension('EXT_texture_filter_anisotropic');
    await Promise.all(names.map(async (n, i) => {
      const p = await createImageBitmap(await (await fetch('/picture/' + i)).blob(), { colorSpaceConversion: 'none', premultiplyAlpha: 'none', imageOrientation: 'flipY' }), t = this.pictures[n] = g.createTexture();
      g.bindTexture(g.TEXTURE_2D, t); g.pixelStorei(g.UNPACK_PREMULTIPLY_ALPHA_WEBGL, false); g.texImage2D(g.TEXTURE_2D, 0, g.RGBA8, g.RGBA, g.UNSIGNED_BYTE, p); g.generateMipmap(g.TEXTURE_2D); g.texParameteri(g.TEXTURE_2D, g.TEXTURE_MIN_FILTER, g.LINEAR_MIPMAP_LINEAR); p.close();
      if (any) g.texParameterf(g.TEXTURE_2D, any.TEXTURE_MAX_ANISOTROPY_EXT, 8);
      // Own pictures of a map don't repeat, those of materials do.
      if (/(Fields|Town|Air|Sky)$/.test(n)) { g.texParameteri(g.TEXTURE_2D, g.TEXTURE_WRAP_T, g.CLAMP_TO_EDGE); if (!/Sky$/.test(n)) g.texParameteri(g.TEXTURE_2D, g.TEXTURE_WRAP_S, g.CLAMP_TO_EDGE); }
    }));
  }
  stencilled(w, h) {
    if (this.w === w && this.h === h) return; const g = this.g; this.w = w; this.h = h; this.canvas.width = w; this.canvas.height = h; this.targets = {};
    this.fine = { fb: g.createFramebuffer() }; g.bindFramebuffer(g.FRAMEBUFFER, this.fine.fb);
    for (const [format, at] of [[g.RGBA16F, g.COLOR_ATTACHMENT0], [g.DEPTH32F_STENCIL8, g.DEPTH_STENCIL_ATTACHMENT]]) { const r = g.createRenderbuffer(); g.bindRenderbuffer(g.RENDERBUFFER, r); g.renderbufferStorageMultisample(g.RENDERBUFFER, 4, format, w, h); g.framebufferRenderbuffer(g.FRAMEBUFFER, at, g.RENDERBUFFER, r); }
    this.picture = this.target(w, h, true);
  }
  paint(scene, shot, files, shaders, how) {
    const g = this.g, w = shot.width, h = shot.height; this.stencilled(w, h); let { eye, right, up, ahead, fov } = shot;
    if (how.eye) { eye = how.eye; ahead = V.unit(V.sub(how.to, eye)); right = V.unit(V.cross([0, 1, 0], ahead)); up = V.cross(ahead, right); fov = how.fov || fov; }
    const n = shot.near, f = shot.far, view = M.look(eye, right, up, ahead), all = M.mul(M.lens(fov, w / h, n, f), view);
    const unity = { unity_MatrixVP: all, unity_MatrixV: view, _WorldSpaceCameraPos: eye, _ScreenParams: [w, h, 1 + 1 / w, 1 + 1 / h], _ProjectionParams: [1, n, f, 1 / f], _ZBufferParams: [1 - f / n, f / n, (1 - f / n) / f, 1 / n], _Time: [shot.time / 20, shot.time, shot.time * 2, shot.time * 3] };
    const place = m => ({ unity_ObjectToWorld: m, unity_WorldToObject: M.invert(m) }), flat = this.flatBump = this.flatBump || (() => { const t = g.createTexture(); g.bindTexture(g.TEXTURE_2D, t); g.texImage2D(g.TEXTURE_2D, 0, g.RGBA8, 1, 1, 0, g.RGBA, g.UNSIGNED_BYTE, new Uint8Array([128, 128, 255, 255])); return t; })();
    const planes = [0, 1, 2, 3].map(k => { const a = k >> 1, s = k & 1 ? -1 : 1, q = [0, 1, 2, 3].map(c => all[c * 4 + 3] + s * all[c * 4 + a]), l = Math.hypot(q[0], q[1], q[2]); return q.map(v => v / l); });
    const seen = t => planes.every(p => V.dot(p, t.middle) + p[3] > -t.size), mesh = i => this.uploaded[i] || (this.uploaded[i] = this.mesh(files[scene.meshes[i].file], scene.meshes[i]));
    const things = shot.things.map(t => { const m = shot.materials[t.material]; return { ...t, m, queue: m.queue >= 0 ? m.queue : shaders[m.shader].passes[0].queue, away: Math.hypot(...V.sub(t.middle, eye)) }; });
    things.sort((a, b) => a.queue - b.queue || (a.queue > 2500 ? b.away - a.away : a.away - b.away));
    g.enable(g.DEPTH_TEST); g.enable(g.STENCIL_TEST); g.bindFramebuffer(g.FRAMEBUFFER, this.fine.fb); g.viewport(0, 0, w, h); g.depthMask(true); g.clearColor(0, 0, 0, 1); g.clearDepth(1); g.clearStencil(0); g.stencilMask(255); g.clear(g.COLOR_BUFFER_BIT | g.DEPTH_BUFFER_BIT | g.STENCIL_BUFFER_BIT);
    let drawn = 0;
    for (const t of things) {
      if (!seen(t) || how.without && how.without.includes(t.m.shader)) continue; const sh = shaders[t.m.shader], images = { _Bumps: flat }; for (const s of [shot.images, t.m.images]) for (const k in s) images[k] = this.pictures[s[k]];
      for (const p of sh.passes) {
        const from = [place(t.at), t.own, t.m.values, shot.globals, how.globals, unity, sh.defaults]; this.use(p, from, images);
        const st = p.stencil, num = v => { if (/^\[/.test(v)) { v = v.slice(1, -1); for (const s of from) if (s && s[v] !== undefined) return [].concat(s[v])[0]; } return v; };
        if (st) { const c = num(st.Comp || 'Always'); g.stencilFunc(c === 'Equal' || c === 3 ? g.EQUAL : g.ALWAYS, Number(num(st.Ref || '0')), 255); g.stencilOp(g.KEEP, g.KEEP, st.Pass === 'Replace' ? g.REPLACE : g.KEEP); }
        else { g.stencilFunc(g.ALWAYS, 0, 255); g.stencilOp(g.KEEP, g.KEEP, g.KEEP); }
        g.colorMask(!p.unseen, !p.unseen, !p.unseen, !p.unseen); this.draw(mesh(t.mesh), p); drawn += scene.meshes[t.mesh].indices / 3;
      }
    }
    g.colorMask(true, true, true, true); g.disable(g.STENCIL_TEST); g.disable(g.BLEND); g.disable(g.DEPTH_TEST); g.depthMask(true);
    g.bindFramebuffer(g.READ_FRAMEBUFFER, this.fine.fb); g.bindFramebuffer(g.DRAW_FRAMEBUFFER, this.picture.fb); g.blitFramebuffer(0, 0, w, h, 0, 0, w, h, g.COLOR_BUFFER_BIT, g.NEAREST);
    const made = { picture: this.picture };
    for (const b of shot.post) {
      const to = b.to && (made[b.to] = this.targets[b.to + b.width] = this.targets[b.to + b.width] || this.target(b.width, b.height, true)), own = { _MainTex: made[b.from].tex };
      for (const k in b.textures) own[k] = made[b.textures[k]] ? made[b.textures[k]].tex : this.pictures[b.textures[k]];
      g.bindFramebuffer(g.FRAMEBUFFER, to ? to.fb : null); g.viewport(0, 0, b.width, b.height);
      this.use(shaders.ArenaPost.passes[b.pass], [b.values, { _MainTex_TexelSize: [1 / b.fromWidth, 1 / b.fromHeight, b.fromWidth, b.fromHeight] }, unity, shaders.ArenaPost.defaults], own); this.draw(this.quad, shaders.ArenaPost.passes[b.pass]);
    }
    const e = g.getError(); if (e) console.log('GL error ' + e); return Math.round(drawn);
  }
}
