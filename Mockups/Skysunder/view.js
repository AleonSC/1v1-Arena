// Draws the same moment of a fight twice: as the game shows it now to the left of the cut, and clean to the right of it.
const View = (() => {
  const V = {
    add: (a, b, k = 1) => [a[0] + b[0] * k, a[1] + b[1] * k, a[2] + b[2] * k], sub: (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]],
    dot: (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], cross: (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]],
    len: a => Math.hypot(...a), unit: a => { const l = Math.hypot(...a) || 1; return [a[0] / l, a[1] / l, a[2] / l]; },
  };
  // Matrices by column. Unity's axes and turns: x right, y up, z ahead.
  const mul = (a, b) => { const o = new Float32Array(16); for (let c = 0; c < 4; c++) for (let r = 0; r < 4; r++) { let s = 0; for (let k = 0; k < 4; k++) s += a[k * 4 + r] * b[c * 4 + k]; o[c * 4 + r] = s; } return o; };
  const move = (x, y, z) => new Float32Array([1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, x, y, z, 1]);
  const turn = (deg, [x, y, z]) => { const a = deg * Math.PI / 180, c = Math.cos(a), s = Math.sin(a), t = 1 - c; return new Float32Array([t * x * x + c, t * x * y + s * z, t * x * z - s * y, 0, t * x * y - s * z, t * y * y + c, t * y * z + s * x, 0, t * x * z + s * y, t * y * z - s * x, t * z * z + c, 0, 0, 0, 0, 1]); };
  const X = [1, 0, 0], Y = [0, 1, 0], Z = [0, 0, 1], chain = (...m) => m.reduce(mul);
  const hex = h => [1, 3, 5].map(i => parseInt(h.slice(i, i + 2), 16) / 255);
  const lin = (c, k = 1) => c.map(v => Math.pow(v, 2.2) * k);

  // ---- who they are. Joints as in SunderFighter.cs; paints now as in SunderLook.cs
  const C = (plate, trim, under, accent, shine, cracks, strength) => ({ paint: [plate, trim, under, accent].map(hex), shine: hex(shine), cracks, strength });
  const FIGHTERS = {
    Kiln: {
      hips: .98, chest: .22, neck: .47, out: .36, up: .33, upper: .32, hip: .15, thigh: .44, shin: .44,
      now: [C('#b5603a', '#6d3a28', '#2b2422', '#d9a066', '#ff7a1e', .1, 1.6), C('#9c4228', '#4a2a24', '#241c1c', '#e2a04a', '#ff6a10', .7, 2.2), C('#59606c', '#8c3a22', '#1d1b1f', '#d8dde6', '#ff5a14', .9, 2.8), C('#17141b', '#3a2630', '#0e0c10', '#c23a24', '#ff2e14', 1.1, 3.6), C('#d3c4a6', '#a8875a', '#33241d', '#e8a23c', '#ffc866', .9, 2)],
      clean: [C('#f4742a', '#a5281f', '#41374a', '#ffc53d', '#ffa01f'), C('#ee4f22', '#7d1a24', '#392f43', '#ffc22e', '#ff8a14'), C('#8d9cb8', '#c23a1f', '#322d41', '#f2f5fb', '#ff7a1c'), C('#3b3150', '#8a1430', '#221c30', '#ff4a2a', '#ff3a1c'), C('#fff0d2', '#d8912c', '#54372c', '#ffc53a', '#ffcf5a')],
      aura: [[1, .42, .1], [1, .37, .1], [1, .32, .1], [1, .16, .07], [1, .8, .42]],
      fire: [['#fff3a8', '#ffb02e', '#ff6a1c'], ['#fff0a0', '#ff9a22', '#ff4f16'], ['#fff0c0', '#ff9630', '#f4441c'], ['#ffd2a0', '#ff4a26', '#b3102a'], ['#ffffff', '#ffe58a', '#ffb83c']],
      core: '#fff6c4', rim: '#ffd86a', kind: 4,
    },
    Tarn: {
      hips: 1.02, chest: .20, neck: .43, out: .245, up: .31, upper: .30, hip: .105, thigh: .47, shin: .46,
      now: [C('#5fb3ad', '#cfe6dc', '#17323a', '#f0c987', '#7df5e0', .1, 1.5), C('#2f8fb0', '#d6eef0', '#122a3c', '#ffd27a', '#4fe6ff', .7, 1.7), C('#bfe2f2', '#5e9cc4', '#14283f', '#eef8ff', '#8fdcff', .7, 1.8), C('#22356b', '#6f8fd0', '#0d1430', '#b9d4ff', '#7ab4ff', 1, 2.6), C('#0a1c26', '#12485a', '#04090d', '#5ff2d8', '#3affd2', 1.1, 2.4)],
      clean: [C('#25c4bd', '#f1fbf6', '#27497e', '#ffcb52', '#8dfff0'), C('#1f95e0', '#eef8ff', '#243a78', '#ffcb4a', '#6cecff'), C('#a9e2ff', '#3f8fdc', '#2b3f85', '#f4fbff', '#a5ecff'), C('#4058d8', '#b9c9ff', '#221f5c', '#ffd75a', '#a9c8ff'), C('#0f6f78', '#54f0cf', '#12253e', '#8bffe6', '#6cffe0')],
      aura: [[.22, .8, .92], [.22, .8, .92], [.58, .88, 1], [.36, .58, 1], [.16, 1, .78]],
      fire: [['#eafffb', '#6ff0e6', '#1fa9c9'], ['#eafcff', '#5fd8ff', '#1f7fe0'], ['#e4f6ff', '#8ed6ff', '#3f8fe0'], ['#eef2ff', '#8fa8ff', '#4a4fe0'], ['#eafff6', '#5dffd4', '#12b39a']],
      core: '#ffffff', rim: '#a8fff2', kind: 5,
    },
  };
  // Hanging in the air, sizing each other up. The same row of angles as in SunderPose.cs:
  // lift, lean, turn, tip | chest | head | arms and legs: forward, out, turned in, bent | toe
  const POSE = {
    Kiln: [0, 2, 6, 0, -3, -4, 0, 3, 4, 0, 2, 17, 22, 30, 10, 15, 22, 24, 2, 9, -6, 16, 16, 8, -6, 34, 40],
    Tarn: [0, 0, 10, 0, -3, -6, 0, 4, -6, 0, 4, 15, 10, 20, 12, 13, 14, 26, -2, 5, 0, 12, 14, 4, 0, 36, 50],
  };

  let gl, cv, prog = {}, models = {}, basin, vao, targets = {}, ok = false;

  function compile(name, v, f) {
    const p = gl.createProgram();
    for (const [type, src] of [[gl.VERTEX_SHADER, v], [gl.FRAGMENT_SHADER, f]]) {
      const s = gl.createShader(type); gl.shaderSource(s, src); gl.compileShader(s);
      if (!gl.getShaderParameter(s, gl.COMPILE_STATUS)) throw Error(name + ': ' + gl.getShaderInfoLog(s));
      gl.attachShader(p, s);
    }
    gl.linkProgram(p);
    if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw Error(name + ': ' + gl.getProgramInfoLog(p));
    const at = {}, n = gl.getProgramParameter(p, gl.ACTIVE_UNIFORMS);
    for (let i = 0; i < n; i++) { const u = gl.getActiveUniform(p, i), key = u.name.replace('[0]', ''); at[key] = { at: gl.getUniformLocation(p, u.name), type: u.type }; }
    prog[name] = { p, at };
  }
  let used;
  const use = name => { used = prog[name]; gl.useProgram(used.p); };
  function set(all) {
    for (const k in all) {
      const u = used.at[k]; if (!u) continue; const v = all[k];
      switch (u.type) {
        case gl.FLOAT: gl.uniform1f(u.at, v); break; case gl.FLOAT_VEC2: gl.uniform2fv(u.at, v); break; case gl.FLOAT_VEC3: gl.uniform3fv(u.at, v); break;
        case gl.FLOAT_VEC4: gl.uniform4fv(u.at, v); break; case gl.FLOAT_MAT3: gl.uniformMatrix3fv(u.at, false, v); break; case gl.FLOAT_MAT4: gl.uniformMatrix4fv(u.at, false, v); break;
        default: gl.uniform1i(u.at, v);
      }
    }
  }

  async function load(name) {
    const m = MODELS[name], raw = Uint8Array.from(atob(m.data), c => c.charCodeAt(0));
    const all = await new Response(new Blob([raw]).stream().pipeThrough(new DecompressionStream('gzip'))).arrayBuffer();
    let at = 0; const parts = [];
    for (const p of m.parts) {
      const v = gl.createVertexArray(); gl.bindVertexArray(v);
      gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ARRAY_BUFFER, new Uint8Array(all, at, p.v * 20), gl.STATIC_DRAW); at += p.v * 20;
      gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, new Uint8Array(all, at, p.i * 4), gl.STATIC_DRAW); at += p.i * 4;
      gl.vertexAttribPointer(0, 3, gl.SHORT, false, 20, 0); gl.vertexAttribPointer(1, 4, gl.INT_2_10_10_10_REV, true, 20, 8); gl.vertexAttribPointer(2, 4, gl.INT_2_10_10_10_REV, true, 20, 12); gl.vertexAttribPointer(3, 4, gl.UNSIGNED_BYTE, true, 20, 16);
      for (let k = 0; k < 4; k++) gl.enableVertexAttribArray(k);
      const [part, forms] = p.name.split('-');
      parts.push({ v, n: p.i, part, forms });
    }
    gl.bindVertexArray(vao);
    delete MODELS[name];
    return { parts, step: 1 / m.step };
  }

  async function start(canvas) {
    cv = canvas; gl = cv.getContext('webgl2', { antialias: false, alpha: false, powerPreference: 'high-performance' });
    if (!gl) throw Error('WebGL 2 is off in this browser.');
    const S = SHADERS, c = S.common;
    compile('sky', c + S.full, c + S.sky); compile('rock', c + S.rockV, c + S.rock); compile('water', c + S.waterV, c + S.water);
    for (const k of ['body', 'clean', 'ink', 'halo']) compile(k, c + S.bodyV, c + S[k]);
    compile('glow', c + S.glowV, c + S.glow); compile('flame', c + S.glowV, c + S.flame);
    compile('bright', S.copyV, S.bright); compile('box', S.copyV, S.box); compile('final', S.copyV, S.final);
    vao = gl.createVertexArray(); gl.bindVertexArray(vao);
    [basin, models.Kiln, models.Tarn, models.KilnClean, models.TarnClean] = await Promise.all(['Basin', 'Kiln', 'Tarn', 'KilnClean', 'TarnClean'].map(n => MODELS[n] ? load(n) : null)); // stages.html brings only the clean ones
    ok = true;
  }

  function resize(w, h) {
    if (targets.w === w && targets.h === h) return;
    const old = targets; if (old.w) { gl.deleteFramebuffer(old.ms); gl.deleteRenderbuffer(old.c); gl.deleteRenderbuffer(old.d); for (const t of [old.flat, ...old.down]) { gl.deleteFramebuffer(t.f); gl.deleteTexture(t.t); } }
    const tex = (w, h) => {
      const t = gl.createTexture(), f = gl.createFramebuffer(); gl.bindTexture(gl.TEXTURE_2D, t); gl.texStorage2D(gl.TEXTURE_2D, 1, gl.RGBA8, w, h);
      for (const [k, v] of [[gl.TEXTURE_MIN_FILTER, gl.LINEAR], [gl.TEXTURE_MAG_FILTER, gl.LINEAR], [gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE], [gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE]]) gl.texParameteri(gl.TEXTURE_2D, k, v);
      gl.bindFramebuffer(gl.FRAMEBUFFER, f); gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, t, 0); return { t, f, w, h };
    };
    const n = Math.min(4, gl.getParameter(gl.MAX_SAMPLES)), ms = gl.createFramebuffer(), c = gl.createRenderbuffer(), d = gl.createRenderbuffer();
    gl.bindFramebuffer(gl.FRAMEBUFFER, ms);
    gl.bindRenderbuffer(gl.RENDERBUFFER, c); gl.renderbufferStorageMultisample(gl.RENDERBUFFER, n, gl.RGBA8, w, h); gl.framebufferRenderbuffer(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.RENDERBUFFER, c);
    gl.bindRenderbuffer(gl.RENDERBUFFER, d); gl.renderbufferStorageMultisample(gl.RENDERBUFFER, n, gl.DEPTH24_STENCIL8, w, h); gl.framebufferRenderbuffer(gl.FRAMEBUFFER, gl.DEPTH_STENCIL_ATTACHMENT, gl.RENDERBUFFER, d);
    const down = []; for (let i = 0, x = w >> 1, y = h >> 1; i < 5 && x >= 4 && y >= 4; i++, x >>= 1, y >>= 1) down.push(tex(x, y));
    targets = { w, h, ms, c, d, flat: tex(w, h), down };
  }

  // ---- where everything is
  function joints(name, at, face, t, pose) {
    const b = FIGHTERS[name], p = (pose || POSE[name]).slice(), slow = Math.sin(t * 1.25 + (name === 'Tarn' ? 2 : 0)), late = Math.sin(t * 1.25 - .7 + (name === 'Tarn' ? 2 : 0));
    p[0] += slow * .05; p[4] += slow * 1.6; p[7] -= slow * 1.2; p[11] += late * 2.5; p[15] += late * 2.5; p[13] += late * 3; p[17] += late * 3; p[21] -= late * 3; p[25] += late * 4;
    const twist = k => chain(turn(p[k + 1], Y), turn(p[k], X), turn(p[k + 2], Z)), limb = (k, s) => chain(turn(-p[k], X), turn(p[k + 1] * s, Z), turn(-p[k + 2] * s, Y));
    const J = {}, root = chain(move(at[0], at[1] + 1.05 + p[0], at[2]), turn(face, Y), twist(1));
    J.Hips = mul(root, move(0, b.hips - 1.05, 0));
    J.Chest = chain(J.Hips, move(0, b.chest, 0), twist(4)); J.Head = chain(J.Chest, move(0, b.neck, 0), twist(7));
    J.Orbit = chain(J.Chest, move(0, .1 + .05 * Math.sin(t * 1.6), 0), turn(t * (name === 'Kiln' ? 46 : -34), Y), turn(7 * Math.sin(t * .9), X));
    for (const [k, S, s] of [[0, 'R', 1], [1, 'L', -1]]) {
      J['Upper' + S] = chain(J.Chest, move(s * b.out, b.up, 0), limb(10 + k * 4, s)); J['Fore' + S] = chain(J['Upper' + S], move(0, -b.upper, 0), turn(-p[13 + k * 4], X));
      J['Thigh' + S] = chain(J.Hips, move(s * b.hip, 0, 0), limb(18 + k * 4, s)); J['Shin' + S] = chain(J['Thigh' + S], move(0, -b.thigh, 0), turn(p[21 + k * 4], X));
      J['Foot' + S] = chain(J['Shin' + S], move(0, -b.shin, 0), turn(p[26], X));
    }
    return { J, heart: [root[12], root[13], root[14]] };
  }

  const COLUMNS = [24, 10, 3.2, 19, -22, 14, 3.6, 24, 6, 31, 2.8, 14, -10, -29, 3.4, 21, 30, -21, 3, 27, -34, -14, 3.2, 16, 45, 22, 4, 31, -30, 41, 3.8, 28, 16, -47, 3.6, 18, -51, 20, 3.4, 22, 53, -10, 3, 15, -43, -41, 4.2, 33, 23, 55, 3.4, 23, 41, -46, 3.2, 20];
  const SUN = V.unit([-.267, .21, -.963]);

  // state: front ('Kiln' or 'Tarn'), form 0..4, cut 0..1 (the part of the picture that shows it as it is now), yaw, pitch, zoom, time, aura 0..1
  function draw(st) {
    if (!ok) return;
    const w = cv.width, h = cv.height, t = st.time; resize(w, h);
    const tall = w / h < 1, rival = st.front === 'Kiln' ? 'Tarn' : 'Kiln', way = 158 * Math.PI / 180, ahead = [Math.sin(way), 0, Math.cos(way)], gap = 9.5;
    const mine = [-4, 5.2, 9], theirs = V.add(V.add(mine, ahead, gap), [0, .75, 0]), face = way * 180 / Math.PI;
    const figures = [{ name: st.front, ...joints(st.front, mine, face, t) }, { name: rival, ...joints(rival, theirs, face + 180, t) }];
    // the camera of the game: behind one shoulder, looking past it at the other
    const focus = figures[0].heart, back = (tall ? 4.9 : 4.5) * st.zoom, home = (st.front === 'Kiln' ? 1 : -1) * (tall ? .95 : 1.5);
    const yaw = way + st.yaw, dir = [Math.sin(yaw), 0, Math.cos(yaw)], right0 = [Math.cos(yaw), 0, -Math.sin(yaw)];
    const free = Math.min(1, Math.abs(st.yaw) * 1.6 + Math.abs(st.pitch) * 1.5);
    let eye = V.add(V.add(V.add(focus, dir, -back * Math.cos(st.pitch)), right0, home * (1 - free)), [0, (.62 + 0 * free) * (1 - free) + back * Math.sin(st.pitch), 0]);
    eye[1] = Math.max(.5, eye[1]);
    const aim = V.add(focus, ahead, (1 - free) * 4.75), look = V.unit(V.sub(V.add(aim, [0, .1 + .2 * (1 - free), 0]), eye));
    const right = V.unit(V.cross(Y, look)), up = V.cross(look, right), fov = (tall ? 46 : 42) * Math.PI / 180, oy = Math.tan(fov / 2), ox = oy * w / h, n = .1, f = 900;
    const view = new Float32Array([right[0], up[0], look[0], 0, right[1], up[1], look[1], 0, right[2], up[2], look[2], 0, -V.dot(right, eye), -V.dot(up, eye), -V.dot(look, eye), 1]);
    const vp = mul(new Float32Array([1 / ox, 0, 0, 0, 0, 1 / oy, 0, 0, 0, 0, (f + n) / (f - n), 1, 0, 0, -2 * f * n / (f - n), 0]), view), lookM = new Float32Array([...right, ...up, ...look]);
    const aura = i => FIGHTERS[figures[i].name].aura[st.form], lampAt = [], lamp = [];
    figures.forEach((q, i) => { lampAt.push(...q.heart, 1 / (7 + 5 * st.aura)); lamp.push(...lin(aura(i), .3 + 2 * st.aura * .6), 1); });
    const all = { eye, vp, sun: [...SUN, t], column: COLUMNS, lampAt, lamp, look: lookM, open: [ox, oy], px: [2 / w, 2 * oy / h] };
    const cutAt = Math.round(w * st.cut);

    gl.bindFramebuffer(gl.FRAMEBUFFER, targets.ms); gl.viewport(0, 0, w, h); gl.disable(gl.BLEND); gl.disable(gl.SCISSOR_TEST); gl.disable(gl.STENCIL_TEST);
    gl.depthMask(true); gl.stencilMask(255); gl.clearStencil(0); gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT | gl.STENCIL_BUFFER_BIT); gl.enable(gl.DEPTH_TEST); gl.depthFunc(gl.LEQUAL); gl.disable(gl.CULL_FACE);
    // the world is the same in both
    use('rock'); set({ ...all, step_: basin.step }); gl.enable(gl.CULL_FACE); gl.cullFace(gl.BACK);
    for (const p of basin.parts) { gl.bindVertexArray(p.v); gl.drawElements(gl.TRIANGLES, p.n, gl.UNSIGNED_INT, 0); }
    gl.disable(gl.CULL_FACE); gl.bindVertexArray(vao);
    use('water'); set({ ...all, wake: figures.flatMap(q => [q.heart[0], q.heart[2], q.heart[1] - 1, .3]) }); gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
    gl.depthMask(false); use('sky'); set(all); gl.drawArrays(gl.TRIANGLES, 0, 3); gl.depthMask(true);

    gl.enable(gl.SCISSOR_TEST);
    if (cutAt > 0) { gl.scissor(0, 0, cutAt, h); asNow(); }
    if (cutAt < w) { gl.scissor(cutAt, 0, w - cutAt, h); clean(); }
    gl.disable(gl.SCISSOR_TEST); gl.bindVertexArray(vao); gl.disable(gl.BLEND); gl.disable(gl.DEPTH_TEST); gl.disable(gl.CULL_FACE);
    finish();
    const c = [0, 3].map(r => vp[r] * focus[0] + vp[4 + r] * focus[1] + vp[8 + r] * focus[2] + vp[12 + r]);
    return c[0] / c[1] * .5 + .5; // where the near one is, from left to right

    function parts(m, q) {
      for (const p of m.parts) { if (p.forms && !p.forms.includes(st.form)) continue; set({ joint: q.J[p.part] || q.J.Chest }); gl.bindVertexArray(p.v); gl.drawElements(gl.TRIANGLES, p.n, gl.UNSIGNED_INT, 0); }
    }
    function asNow() {
      figures.forEach((q, i) => {
        const b = FIGHTERS[q.name], c = b.now[st.form], k = q.name === 'Tarn', m = models[q.name];
        use('body'); set({ ...all, step_: m.step, wide: [0, 0], paint: c.paint.flatMap(v => [...v, 1]), shine: [...c.shine, c.strength], veins: [c.cracks, k ? .032 : .045, k ? 10 : 7, k ? 1 : 0], edge: [...b.aura[st.form], .55 + .0625 * st.form] });
        parts(m, q);
      });
      gl.bindVertexArray(vao); gl.enable(gl.BLEND); gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_ALPHA); gl.depthMask(false);
      figures.forEach((q, i) => {
        const b = FIGHTERS[q.name], a = st.aura, c = b.aura[st.form], grow = 1 + .35 * Math.max(0, a - .6), y = k => V.add(q.heart, [0, k * grow, 0]), pale = c.map((v, j) => v + ((b.kind === 4 ? [1, .85, .45] : [1, 1, 1])[j] - v) * (b.kind === 4 ? .55 : .4));
        use('glow'); set({ ...all, a: q.heart, b: q.heart, round_: 1, wide: 1.9 * grow, tint: [...c, .16 * a], kind: 0, seed: 0 }); gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
        const line = (lo, hi, wide, tint, s, seed) => { set({ a: y(lo), b: y(hi), round_: 0, wide: wide * grow, tint: [...tint, s], kind: b.kind, seed }); gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4); };
        if (b.kind === 4) { line(-1.25, 2.2, 1.25, c, .62 * a, .13); line(-1.1, 1.7, .95, pale, .42 * a, .57); if (a > .7) line(-1.45, 2.2 + 1.1 * a, 1.7, c, .45 * (a - .5), .83); }
        else { line(-1.4, 1.9, 1.35, c, .6 * a, .2); line(-1.5, 2.2, 1.05, pale, .4 * a, .71); if (a > .7) line(-1.7, 1.9 + a, 1.9, c, .4 * (a - .5), .45); }
      });
      gl.depthMask(true); gl.disable(gl.BLEND);
    }
    function clean() {
      // light that comes from above and over one shoulder of whoever looks
      const key = V.unit(V.add(V.add(V.add([0, 0, 0], up, .70), right, .62), look, -.48)), tongues = figures.map(q => fire(q));
      [1, 0].forEach(i => { // far one first: its fire lies behind the near one
        const q = figures[i], b = FIGHTERS[q.name], c = b.clean[st.form], m = models[q.name + 'Clean'], fire_ = b.fire[st.form].map(v => hex(v));
        const mats = { ...all, step_: m.step, wide: [0, 0], paint: c.paint.flatMap(v => [...v, 1]), shine: [...c.shine, 1], edge: [...hex(b.rim), st.aura], key, core: hex(b.core) };
        flames(q, tongues[i].filter(k => k.back), fire_);
        gl.enable(gl.STENCIL_TEST); gl.stencilFunc(gl.ALWAYS, i + 1, 255); gl.stencilOp(gl.KEEP, gl.KEEP, gl.REPLACE);
        use('clean'); set(mats); parts(m, q);
        const thick = h / 1000 * (i ? 1.15 : 1.9) * (tall ? 1 : 1.15);
        gl.enable(gl.CULL_FACE); gl.cullFace(gl.FRONT); use('ink'); set({ ...mats, wide: [thick, .02] }); parts(m, q);
        // a line of its own fire outside the ink, and a soft shine outside that
        gl.stencilFunc(gl.NOTEQUAL, i + 1, 255); gl.stencilOp(gl.KEEP, gl.KEEP, gl.REPLACE); gl.enable(gl.BLEND); gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_ALPHA); gl.depthMask(false);
        use('halo'); if (st.aura > .02) for (const [k, a] of [[2.1, .95], [2.9, .34], [4, .16]]) { set({ ...mats, wide: [thick * k, .2], glow: [...(k < 3 ? hex(b.rim) : fire_[1]), a * Math.min(1, st.aura * 1.6)] }); parts(m, q); }
        gl.depthMask(true); gl.disable(gl.BLEND); gl.disable(gl.CULL_FACE); gl.disable(gl.STENCIL_TEST);
        flames(q, tongues[i].filter(k => !k.back), fire_);
      });
    }
    // Tongues rise round the body, each with a life of its own.
    function fire(q) {
      const all = [], many = Math.round(64 * Math.min(1, st.aura * 1.3)), rnd = k => { const s = Math.sin(k * 127.1 + 11.7) * 43758.5453; return s - Math.floor(s); }, slim = q.name === 'Tarn' ? .82 : 1;
      for (let k = 0; k < many; k++) {
        const life = .75 + .5 * rnd(k + 40), clock = t / life + rnd(k), turn_ = Math.floor(clock), age = clock - turn_, s = k * 7.3 + turn_ * 3.1, a = (k * 2.39996 + rnd(s) * 1.2), low = rnd(s + 1);
        const r = (.40 + .30 * Math.sin(Math.PI * (.18 + .62 * low))) * (.9 + .35 * rnd(s + 2)) * slim, y = -1.15 + 1.75 * low + age * .55, x = Math.cos(a) * r, z = Math.sin(a) * r * .8, long = (.5 + .75 * rnd(s + 3) ** 1.5) * (.75 + .5 * st.aura) * (1 - .2 * low);
        const base = V.add(q.heart, [x, y, z]), tip = V.add(base, [x * .16, long, z * .16]);
        const behind = V.dot([x, 0, z], look) > -.12; if (!behind && Math.abs(V.dot([x, 0, z], right)) < .36) continue; // never over the body
        all.push({ base, tip, wide: .055 + long * (.07 + .05 * rnd(s + 4)), seed: rnd(s + 5), age, back: behind, solid: Math.min(1, age * 7) * Math.min(1, (1 - age) * 3) });
      }
      return all;
    }
    function flames(q, list, c) {
      if (!list.length) return;
      gl.bindVertexArray(vao); gl.enable(gl.BLEND); gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_ALPHA); gl.depthMask(false); use('flame'); set({ ...all, hot: c[0], mid: c[1], low: c[2], round_: 0 });
      const seen = p => { const c = [0, 1, 3].map(r => vp[r] * p[0] + vp[4 + r] * p[1] + vp[8 + r] * p[2] + vp[12 + r]); return [c[0] / c[2] * w / h, c[1] / c[2]]; }, him = seen(figures[1].heart);
      if (q === figures[0]) list = list.filter(k => { const p = seen(V.add(k.base, V.sub(k.tip, k.base), .5)); return Math.hypot((p[0] - him[0]) * 1.6, p[1] - him[1]) > .3; }); // never over the rival
      for (const k of list) { set({ a: k.base, b: k.tip, wide: k.wide * 1.7, seed: k.seed, age: k.age, solid: k.solid * .95 }); gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4); }
      gl.depthMask(true); gl.disable(gl.BLEND);
    }
    function finish() {
      const T = targets, copy = (to, from, name, more) => { gl.bindFramebuffer(gl.FRAMEBUFFER, to ? to.f : null); gl.viewport(0, 0, to ? to.w : w, to ? to.h : h); use(name); gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, from.t); set({ tex: 0, texel: [1 / from.w, 1 / from.h], ...more }); gl.drawArrays(gl.TRIANGLES, 0, 3); };
      gl.bindFramebuffer(gl.READ_FRAMEBUFFER, T.ms); gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER, T.flat.f); gl.blitFramebuffer(0, 0, w, h, 0, 0, w, h, gl.COLOR_BUFFER_BIT, gl.NEAREST);
      copy(T.down[0], T.flat, 'bright', { cut: .92, r: 1 });
      for (let i = 1; i < T.down.length; i++) copy(T.down[i], T.down[i - 1], 'box', { r: 1, gain: 1 });
      gl.enable(gl.BLEND); gl.blendFunc(gl.ONE, gl.ONE); for (let i = T.down.length - 1; i > 0; i--) copy(T.down[i - 1], T.down[i], 'box', { r: .5, gain: .75 }); gl.disable(gl.BLEND);
      gl.activeTexture(gl.TEXTURE1); gl.bindTexture(gl.TEXTURE_2D, T.down[0].t);
      copy(null, T.flat, 'final', { bloom: 1, cut: cutAt / w, now: [.62, .3, 1.08, .16], clean: [.26, .2, 1.06, .1] });
    }
  }
  // storm.js builds on the same pieces
  return { start, draw, kit: () => ({ gl, cv, vao, basin, models, targets, V, mul, hex, lin, compile, use, set, resize, joints, move, turn, FIGHTERS, POSE, COLUMNS, SUN }) };
})();
