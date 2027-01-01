// A beam, from winding it up to where it lands: as the game draws it now to the left of the cut, as a storm of ink and light to the right.
const Storm = (() => {
  // PourDrawn and Pour of SunderPose.cs
  const DRAWN = { Kiln: [-.05, 12, 0, 0, 20, 0, 0, -8, 0, 0, 50, 28, 58, 112, 50, 28, 58, 112, 12, 18, -8, 52, 34, 18, -8, 66, 26], Tarn: [0, -6, 52, 0, -6, 38, 0, 0, -84, 0, -66, 38, 10, 92, 88, 14, 0, 4, -16, 10, 0, 34, 44, 6, 0, 74, 54] };
  const POUR = { Kiln: [0, -4, 0, 0, -16, 0, 0, -4, 0, 0, -34, 52, -10, 44, -34, 52, -10, 44, 24, 20, -8, 46, -10, 16, -8, 36, 30], Tarn: [0, 12, -20, 0, 4, -40, 0, -8, 54, 0, 90, 4, 0, 2, 74, 0, 66, 72, -22, 6, 0, 10, 34, 6, 0, 62, 58] };
  const INK = {
    Kiln: { hot: '#fff0d8', mid: '#ff2450', low: '#c20a34', halo: '#5a2cff', line: '#ffe27a', bolt: '#ff8a1e', flare: '#ff3a6c' },
    Tarn: { hot: '#f0ffff', mid: '#1fb4ff', low: '#0a4fd0', halo: '#6a35ff', line: '#c8fff6', bolt: '#3dffd0', flare: '#38a8ff' },
  };
  const LOOP = 7, FIRE = 3.4, END = 5.9;
  const rnd = k => { const s = Math.sin(k * 127.1 + 11.7) * 43758.5453; return s - Math.floor(s); }, sat = x => Math.min(1, Math.max(0, x)), ease = x => { x = sat(x); return x * x * (3 - 2 * x); };
  let K, V, gl;

  async function start(cv) {
    await View.start(cv); K = View.kit(); V = K.V; gl = K.gl;
    const S = SHADERS, c = S.common, s = S.stormCommon;
    K.compile('sSky', s + S.full, s + S.stormSky); K.compile('sRock', s + S.rockV, s + S.rock); K.compile('sWater', s + S.waterV, s + S.water);
    for (const k of ['hero', 'ink', 'halo', 'line']) K.compile('s' + k, s + S.bodyV, s + S[k]);
    for (const k of ['Ink', 'Cut', 'Ring', 'Arc', 'Core', 'Streak', 'Beam', 'Burst']) K.compile('fx' + k, c + S.fxV, c + S['fx' + k]);
    K.compile('fxNow', c + S.fxV, c + S.fxNow); K.compile('stormFinal', S.copyV, S.stormFinal);
  }

  // state: front ('Kiln' or 'Tarn'), cut 0..1, yaw, pitch, time in seconds, calm (no shake, no flash)
  function draw(st) {
    const { cv, use, set, hex, lin, FIGHTERS, models, basin, vao, mul } = K, w = cv.width, h = cv.height, t = st.time, T = t % LOOP; K.resize(w, h);
    const targets = View.kit().targets, tall = w / h < 1, rival = st.front === 'Kiln' ? 'Tarn' : 'Kiln', I = INK[st.front], ink = Object.fromEntries(Object.entries(I).map(([k, v]) => [k, hex(v)]));
    const charge = ease(T / (FIRE - .5)) * (T < END ? 1 : 1 - sat((T - END) / .3)), gone = T - FIRE, on = gone > 0 && T < END + .25, open = on ? sat(gone / .09) * (1 - sat((T - END) / .25)) * (1 + .5 * Math.exp(-gone * 7)) : 0;
    const way = 158 * Math.PI / 180, gap = 15, rise = .17, beam = [Math.sin(way) * Math.cos(rise), Math.sin(rise), Math.cos(way) * Math.cos(rise)], face = 158;
    const swing = gone > 0 ? 1 - Math.exp(-gone * 13) * Math.cos(gone * 17) : 0, back_ = ease((T - END - .2) / .7), mix = swing * (1 - back_);
    const pose = DRAWN[st.front].map((a, i) => a + (POUR[st.front][i] - a) * mix), mine = [-4, 5.4, 9], heart = V.add(mine, [0, 1.05, 0]);
    const mouth = V.add(V.add(mine, [0, 1.3, 0]), [Math.sin(way), 0, Math.cos(way)], 1.15), target = V.add(mouth, beam, gap), theirs = V.add(target, [0, -1.2, 0]);
    const landed = on && gone * 75 > gap, pushed = landed ? .5 * (1 - Math.exp(-(gone - .2) * 3)) : 0;
    const figures = [{ name: st.front, ...K.joints(st.front, mine, face, t, pose) }, { name: rival, ...K.joints(rival, V.add(theirs, beam, pushed), face + 180, t) }];

    // low behind one shoulder, tipped, with the beam going off to the left
    const swingCam = (tall ? 15 : 34) * Math.PI / 180 + st.yaw, yaw = way + swingCam, pitch = .10 - st.pitch, flatDir = [Math.sin(yaw), 0, Math.cos(yaw)], side = [Math.cos(yaw), 0, -Math.sin(yaw)];
    const fov = (tall ? 52 : 44) * Math.PI / 180, oy = Math.tan(fov / 2), ox = oy * w / h, far = (tall ? 6 : 5) - .55 * charge + .9 * open;
    const step12 = Math.floor(t * 12), jolt = st.calm ? 0 : (.012 * charge * charge + .07 * open * Math.exp(-Math.max(gone, 0) * 1.6)), sh = k => (rnd(step12 * 2 + k) - .5) * 2 * jolt;
    const dir = [flatDir[0] * Math.cos(pitch), Math.sin(pitch), flatDir[2] * Math.cos(pitch)];
    let eye = V.add(V.add(heart, dir, -far), side, -Math.min(1.9, ox * far * .47) + sh(0)); eye = V.add(eye, [0, oy * far * (tall ? .26 : .30) + sh(1), 0]); eye[1] = Math.max(.6, eye[1]);
    const roll = (tall ? -.09 : -.15) + sh(2) * .4, r0 = V.unit(V.cross([0, 1, 0], dir)), u0 = V.cross(dir, r0), right = V.add(r0.map(v => v * Math.cos(roll)), u0, Math.sin(roll)), up = V.add(u0.map(v => v * Math.cos(roll)), r0, -Math.sin(roll)), look = dir;
    const n = .1, f = 900, view = new Float32Array([right[0], up[0], look[0], 0, right[1], up[1], look[1], 0, right[2], up[2], look[2], 0, -V.dot(right, eye), -V.dot(up, eye), -V.dot(look, eye), 1]);
    const vp = mul(new Float32Array([1 / ox, 0, 0, 0, 0, 1 / oy, 0, 0, 0, 0, (f + n) / (f - n), 1, 0, 0, -2 * f * n / (f - n), 0]), view);
    const base = { eye, vp, sun: [...K.SUN, t], column: K.COLUMNS, look: new Float32Array([...right, ...up, ...look]), open: [ox, oy], px: [2 / w, 2 * oy / h] }, cutAt = Math.round(w * st.cut);

    gl.bindFramebuffer(gl.FRAMEBUFFER, targets.ms); gl.viewport(0, 0, w, h); gl.disable(gl.BLEND); gl.disable(gl.SCISSOR_TEST); gl.disable(gl.STENCIL_TEST); gl.depthMask(true); gl.stencilMask(255); gl.clearStencil(0);
    gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT | gl.STENCIL_BUFFER_BIT); gl.enable(gl.DEPTH_TEST); gl.depthFunc(gl.LEQUAL); gl.disable(gl.CULL_FACE); gl.enable(gl.SCISSOR_TEST);
    if (cutAt > 0) { gl.scissor(0, 0, cutAt, h); asNow(); }
    if (cutAt < w) { gl.scissor(cutAt, 0, w - cutAt, h); storm(); }
    gl.disable(gl.SCISSOR_TEST); finish();
    const c = [0, 3].map(r => vp[r] * mouth[0] + vp[4 + r] * mouth[1] + vp[8 + r] * mouth[2] + vp[12 + r]); return c[0] / c[1] * .5 + .5;

    function world(all, s) {
      use(s ? 'sRock' : 'rock'); set({ ...all, step_: basin.step }); gl.enable(gl.CULL_FACE); gl.cullFace(gl.BACK);
      for (const p of basin.parts) { gl.bindVertexArray(p.v); gl.drawElements(gl.TRIANGLES, p.n, gl.UNSIGNED_INT, 0); }
      gl.disable(gl.CULL_FACE); gl.bindVertexArray(vao);
      use(s ? 'sWater' : 'water'); set({ ...all, wake: figures.flatMap(q => [q.heart[0], q.heart[2], q.heart[1] - 1, .3]) }); gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
      gl.depthMask(false); use(s ? 'sSky' : 'sky'); set(all); gl.drawArrays(gl.TRIANGLES, 0, 3); gl.depthMask(true);
    }
    function parts(m, q) { for (const p of m.parts) { if (p.forms && !p.forms.includes(0)) continue; set({ joint: q.J[p.part] || q.J.Chest }); gl.bindVertexArray(p.v); gl.drawElements(gl.TRIANGLES, p.n, gl.UNSIGNED_INT, 0); } }
    function light(depth = true) { gl.bindVertexArray(vao); gl.enable(gl.BLEND); gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_ALPHA); gl.depthMask(false); if (!depth) gl.disable(gl.DEPTH_TEST); }
    function dark() { gl.depthMask(true); gl.disable(gl.BLEND); gl.enable(gl.DEPTH_TEST); }

    // ---- as it is: DrawBlast and Ray of SunderView.cs
    function asNow() {
      const a = FIGHTERS[st.front].aura[0], glowing = .75, lampAt = [], lamp = [];
      figures.forEach(q => { lampAt.push(...q.heart, 1 / 11); lamp.push(...lin(FIGHTERS[q.name].aura[0], 1.2), 1); });
      if (landed) { lampAt.splice(4, 4, ...target, 1 / 22); lamp.splice(4, 4, ...lin(a, 3.5), 1); }
      const all = { ...base, lampAt, lamp }; world(all, false);
      figures.forEach(q => { const b = FIGHTERS[q.name], c = b.now[0], k = q.name === 'Tarn', m = models[q.name];
        use('body'); set({ ...all, step_: m.step, wide: [0, 0], paint: c.paint.flatMap(v => [...v, 1]), shine: [...c.shine, c.strength], veins: [c.cracks, k ? .032 : .045, k ? 10 : 7, k ? 1 : 0], edge: [...b.aura[0], .55] }); parts(m, q); });
      light();
      const put = (at, x, y, tint, bright, kind, seed = 0, age = 0, longer = 1) => { set({ a: at, ux: x, uy: y, tint, bright, kind, seed, age, longer }); gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4); };
      const s = (v, k) => v.map(x => x * k), dot = (at, size, tint, b, kind = 0, turn = 0) => { const c = Math.cos(turn * 6.283), z = Math.sin(turn * 6.283); put(at, V.add(s(right, c * size), up, z * size), V.add(s(up, c * size), right, -z * size), tint, b, kind, 0, .5); };
      const pale = k => a.map(v => v + (1 - v) * k);
      figures.forEach(q => { const b = FIGHTERS[q.name], c = b.aura[0], y = k => V.add(q.heart, [0, k, 0]); use('glow'); set({ ...all, a: q.heart, b: q.heart, round_: 1, wide: 1.9, tint: [...c, .16 * glowing], kind: 0, seed: 0 }); gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
        set({ a: y(-1.3), b: y(2.2), round_: 0, wide: 1.3, tint: [...c, .6 * glowing], kind: b.kind, seed: .13 }); gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4); });
      use('fxNow'); set(all);
      if (!on && charge > .02) { const size = .16 + .42 * charge + .03 * Math.sin(t * 40); dot(mouth, size * 2.6, a, .6); dot(mouth, size, pale(.6), 2); dot(mouth, size * 2.4, pale(.6), .9, 9, t * .2); if (charge >= .99) dot(mouth, size * 3, a, .6, 2); }
      if (on) {
        const wide = .75 * Math.min(1, open), reach = Math.min(gap, gone * 75), b = V.add(mouth, beam, reach), mid = V.add(mouth, beam, reach / 2), x = V.unit(V.cross(beam, V.sub(eye, mid)));
        for (const [k, tint, br, sd] of [[1.6, a, .5, .31], [1, pale(.15), 1.2, .77]]) put(mid, s(x, wide * k), s(beam, reach / 2), tint, br, 1, sd, 0, reach / (wide * k));
        dot(mouth, wide * 1.7, a, .8); dot(mouth, wide * .9, pale(.65), 1.6); dot(b, wide * 1.8, a, .7); dot(b, wide * .8, pale(.65), 1.4); dot(b, wide * 2.4, pale(.65), .8, 9, t * .07);
        const s1 = V.unit(V.cross(beam, [0, 1, 0])), s2 = V.cross(s1, beam);
        for (let k = 0; k < 5; k++) { const u = (t * 2.4 + k * .2) % 1, r = wide * (1.3 + .7 * u); put(V.add(mouth, beam, Math.min(reach, u * 14)), s(s1, r), s(s2, r), a, 1 - u, 2, 0, .5); }
      }
      dark();
    }

    // ---- the storm
    function storm() {
      const power = .25 + .75 * charge, blastAt = mouth, flare = ink.flare, C = .14 + .27 * charge + .12 * open, tint = lin(flare);
      const all = { ...base, blast: [...blastAt, power], blastTint: tint, lampAt: [...mouth, 1 / 26, ...(on ? V.add(mouth, beam, Math.min(gap, gone * 75)) : mouth), 1 / 34], lamp: [...tint.map(v => v * 1.7 * power), 1, ...tint.map(v => v * 3 * open), 1] };
      world(all, true);
      const cards = { ...base, ...ink, step12, full: 1 }, s = (v, k) => v.map(x => x * k);
      const put = (at, x, y, more) => { set({ a: at, ux: x, uy: y, ...more }); gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4); };
      const facing = (at, r, more, tip = 0, lean = 0) => put(at, s(V.add(right, look, tip), r), s(V.add(up, look, lean), r), more);
      const kind = (k, more) => { use('fx' + k); set({ ...cards, ...more }); };
      const streak = (p, q, wide, more) => { const along = V.sub(q, p), m = V.add(p, along, .5), x = V.unit(V.cross(along, V.sub(eye, m))); put(m, s(x, wide), s(along, .5), more); };
      const around = (a, r, z) => V.add(V.add(V.add(mouth, right, Math.cos(a) * r), up, Math.sin(a) * r), look, z);

      // behind everybody: the ring, the torn ink, the lines that are drawn in
      light();
      const grow = ease(charge * 1.15), R = 2.25 * (.55 + .45 * grow) * (1 + .25 * open), spent = gone > 0 ? ease(gone * 1.6) : 0, fade = sat(charge * 2.2) * (1 - .8 * spent), dry = Math.max(.002, 1 - .62 * spent) * sat((END + .25 - T) * 4); // ink doesn't fade, it gets thinner
      const mid_ = V.add(V.add(mouth, right, .28), up, .05);
      kind('Ring'); facing(mid_, R * 1.35, { k: [.74, -.35 + Math.sin(t * .7) * .25, 2.15, .085], seed: 3 + Math.floor(t * 8) * .37, full: fade }, .25, .1);
      kind('Ink');
      for (const [r, at, span, thick, sp, sd] of [[2.9, 2.05, 1.15, .30, .22, 1], [3.5, .95, .80, .22, .16, 2], [2.35, 3.5, .60, .17, -.3, 4], [3.3, 4.55, .75, .20, .2, 6]]) facing(mid_, r * 1.5 * (.7 + .3 * grow) * (1 + .5 * open), { k: [.66, at + Math.sin(t * sp * 3 + sd) * .22 + t * sp * .12, span * (.3 + .7 * grow) * (.4 + .6 * dry), thick * grow * dry + .002], seed: sd + Math.floor(t * 4) * .13 }, .15, -.12);
      kind('Cut');
      for (const [r, at, span, sp, sd] of [[2.9, 3.08, .30, .9, 1], [3.45, 1.52, .34, .7, 2], [3.1, .12, .17, 1.3, 3], [3.5, 5.0, .22, 1.1, 4]]) facing(mid_, r * 1.5 * (.7 + .3 * grow) * (1 + .5 * open), { k: [.62, at + Math.sin(t * sp + sd) * .16, span * grow + .01, .024 * grow * dry * (rnd(step12 + sd * 9) > .15 ? 1 : .5) + .0005] }, .15, -.12);
      kind('Streak', { k: [1, 0, 0, 0] });
      for (let k = 0; k < 46; k++) { // in while it winds up, out when it goes off
        const life = .28 + .35 * rnd(k + 3), c = t / life + rnd(k), turn = Math.floor(c), u = c - turn, z = k * 5.1 + turn * 2.7, a = rnd(z) * 6.283, out = on, r = out ? 1 + 9 * u : 6.5 * (1 - u) + .5, long = (.5 + 1.9 * rnd(z + 1)) * (out ? 1.6 : 1);
        const p = around(a, r, rnd(z + 2) * 3 - .6), q = around(a + .1, Math.max(.3, out ? r + long : r - long), rnd(z + 2) * 2 - .4); streak(p, q, .012 + .03 * rnd(z + 3) ** 3, { full: Math.min(1, u * 5) * Math.min(1, (1 - u) * 4) * sat(charge * 1.6 - rnd(k + 70) * .6) * .85 });
      }
      for (let k = 0; k < 150; k++) { // embers, all over the place
        const life = 1.3 + 1.8 * rnd(k + 9), c = t / life + rnd(k + 1), turn = Math.floor(c), u = c - turn, z = k * 3.7 + turn * 1.9, p0 = V.add(V.add(V.add(mouth, right, (rnd(z) - .5) * 13), up, (rnd(z + 1) - .5) * 8), look, (rnd(z + 2) - .35) * 9);
        const v = V.unit(V.add(V.add(right, up, 1.2 * rnd(z + 4) - .2), look, rnd(z + 5) - .5)), drift = (on ? 3.4 : 1.1) * u * life, p = V.add(p0, v, drift), long = (.03 + .11 * rnd(z + 6) ** 2) * (on ? 2.2 : 1);
        streak(p, V.add(p, v, long), .010 + .014 * rnd(z + 7), { k: [rnd(z + 8) > .6 ? 1 : 0, 0, 0, 0], mid: rnd(z + 9) > .86 ? ink.bolt : ink.mid, full: Math.sin(Math.PI * u) * (.45 + .55 * charge) });
      }
      dark();

      // the two of them: the far one first
      const hitNow = landed && !st.calm && gone < .34;
      [1, 0].forEach(i => {
        const q = figures[i], b = FIGHTERS[q.name], c = b.clean[0], m = models[q.name + 'Clean'], line = i ? hex(INK[q.name].line) : ink.line, away = V.unit(V.sub(blastAt, q.heart));
        const key = V.unit(V.add(V.add(V.add(s(up, .62), right, .30), away, .95), look, -.10)), mats = { ...all, step_: m.step, wide: [0, 0], paint: c.paint.flatMap(v => [...v, 1]), shine: [...c.shine, 1], edge: [...line, 1], key, core: ink.hot, flare, white: 0 };
        gl.enable(gl.STENCIL_TEST); gl.stencilFunc(gl.ALWAYS, i + 1, 255); gl.stencilOp(gl.KEEP, gl.KEEP, gl.REPLACE); use('shero'); set({ ...mats, white: i && hitNow ? 1 : 0 }); parts(m, q);
        const thick = h / 1000 * (i ? 1.1 : 1.9) * (tall ? 1 : 1.25); gl.enable(gl.CULL_FACE); gl.cullFace(gl.FRONT); use('sink'); set({ ...mats, wide: [thick, .02] }); parts(m, q);
        gl.stencilFunc(gl.NOTEQUAL, i + 1, 255); light(); use('sline'); set({ ...mats, wide: [thick * 2.7, .3], glow: [...line, 1] }); parts(m, q); use('shalo');
        for (const [k, a, hue] of [[3.6, .45, ink.mid], [5.5, .28, ink.mid], [8, .15, ink.halo]]) { set({ ...mats, wide: [thick * k, .3], glow: [...hue, a * (i ? .7 : .55 + .45 * charge)] }); parts(m, q); }
        dark(); gl.disable(gl.CULL_FACE); gl.disable(gl.STENCIL_TEST);
      });

      light();
      if (on) {
        const reach = Math.min(gap + .3, gone * 75), mid = V.add(mouth, beam, reach / 2), x = V.unit(V.cross(beam, V.sub(eye, mid))), wide = 1.25, end = V.add(mouth, beam, reach), s1 = V.unit(V.cross(beam, [0, 1, 0])), s2 = V.cross(s1, beam);
        if (landed) { kind('Ink'); for (const [r, at, sp, sd] of [[2.6, .4, 2.2, 1], [3.4, 2.6, 1.6, 2], [3, 4.6, 1.9, 3]]) facing(end, r * 1.5, { k: [.66, at + t * sp, .95, .24], seed: sd + Math.floor(t * 6), full: open }); }
        kind('Burst'); facing(end, (landed ? 4.6 : 1.8) * (.85 + .3 * rnd(step12)), { k: [1, 0, 0, 0], seed: 2, full: Math.min(1, open) });
        kind('Beam'); put(mid, s(x, wide * 1.5), s(beam, reach / 2), { k: [reach / wide, 1, .72 * open, 0], seed: 4, full: Math.min(1, open * 1.4) });
        kind('Arc'); for (let k = 0; k < 4; k++) { const u = (t * 1.9 + k * .25) % 1, r = .9 + 2.3 * u; if (u * 13 < reach) put(V.add(mouth, beam, .6 + u * 13), s(s1, r), s(s2, r), { k: [.82, .10, .016, .8], seed: k, full: (1 - u) * Math.min(1, open) }); }
        kind('Cut'); for (let k = 0; k < 5; k++) { const u = (t * 2.6 + k * .2) % 1, r = .8 + 1.5 * u; if (u * 14 < reach) put(V.add(mouth, beam, u * 14), s(s1, r), s(s2, r), { k: [.8, k * 2.4 + t * 9, 1.25, .05], full: (1 - u) * Math.min(1, open) }); }
      }
      // what it holds, and the lightning round it
      if (charge > .01) {
        kind('Core'); facing(mouth, C / .17 * (1 + .03 * (step12 % 2)), { k: [.17, 1, sat(charge * 1.3 - .2) + open * .6, t * 1.4], full: sat(charge * 6) });
        kind('Arc'); facing(mid_, R * 1.02, { k: [.70, .17, .0085, .62 + .2 * open], seed: 1, full: fade }, .25, .1); facing(mouth, R * .62, { k: [.66, .34, .008, .34], seed: 2, full: fade * sat(charge * 2 - 1) });
        kind('Streak', { k: [1, 0, 0, 0] }); // sparks that jump off it
        for (let k = 0; k < 5; k++) { const z = Math.floor(step12 / 2) * 7 + k, a = rnd(z) * 6.283, r = C * (1.2 + rnd(z + 1)); if (rnd(z + 2) < charge) streak(around(a, r, 0), around(a + .25, r + .5 + 1.1 * rnd(z + 3), 0), .035, { mid: ink.halo, full: .95 }); }
      }
      // close to the lens: great torn strokes and hot lines across the corners
      light(false); const near = (x, y, r, more) => put(V.add(V.add(V.add(eye, look, 2), right, x * ox * 2), up, y * oy * 2), s(right, r), s(up, r), more), reach = Math.max(ox, oy) * 2, sway = Math.sin(t * .8) * .05;
      kind('Ink');
      const wet = sat(charge * 1.4) * dry;
      near(tall ? .35 : .15, -.15, reach * 2.1, { k: [tall ? .72 : .62, 3.02 + sway, .72, .17 * wet + .001], seed: 11 + Math.floor(t * 3) * .1 });
      near(.1, .25, reach * 1.9, { k: [tall ? .88 : .60, 4.0 + sway * 1.4, .55, .11 * wet + .001], seed: 15 });
      kind('Streak', { k: [.6, 0, 0, 0], mid: ink.mid });
      for (let k = 0; k < 7; k++) { const u = (t * (1.1 + .5 * rnd(k)) + rnd(k + 5)) % 1, x = -1.35 + 1.1 * u + .3 * rnd(k + 8), y = -.60 - .36 * rnd(k + 2) - .12 * u, at = (x, y) => V.add(V.add(V.add(eye, look, 2), right, x * ox * 2), up, y * oy * 2); streak(at(x + .5, y - .10), at(x, y), .012 * (1 + rnd(k)), { full: Math.sin(Math.PI * u) * fade * .9 }); }
      dark();
    }
    function finish() {
      const T_ = targets; gl.bindVertexArray(vao); gl.disable(gl.BLEND); gl.disable(gl.DEPTH_TEST); gl.disable(gl.CULL_FACE);
      const copy = (to, from, name, more) => { gl.bindFramebuffer(gl.FRAMEBUFFER, to ? to.f : null); gl.viewport(0, 0, to ? to.w : w, to ? to.h : h); use(name); gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, from.t); set({ tex: 0, texel: [1 / from.w, 1 / from.h], ...more }); gl.drawArrays(gl.TRIANGLES, 0, 3); };
      gl.bindFramebuffer(gl.READ_FRAMEBUFFER, T_.ms); gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER, T_.flat.f); gl.blitFramebuffer(0, 0, w, h, 0, 0, w, h, gl.COLOR_BUFFER_BIT, gl.NEAREST);
      copy(T_.down[0], T_.flat, 'bright', { cut: .88, r: 1 }); for (let i = 1; i < T_.down.length; i++) copy(T_.down[i], T_.down[i - 1], 'box', { r: 1, gain: 1 });
      gl.enable(gl.BLEND); gl.blendFunc(gl.ONE, gl.ONE); for (let i = T_.down.length - 1; i > 0; i--) copy(T_.down[i - 1], T_.down[i], 'box', { r: .5, gain: .75 }); gl.disable(gl.BLEND);
      gl.activeTexture(gl.TEXTURE1); gl.bindTexture(gl.TEXTURE_2D, T_.down[0].t);
      copy(null, T_.flat, 'stormFinal', { bloom: 1, cut: cutAt / w, now: [.62, .3, 1.08, .16], clean: [.46, .42, 1.12, .30], hit: !st.calm && gone > 0 && gone < .085 ? 1 : 0, split: st.calm ? 0 : .002 + .010 * open * Math.exp(-Math.max(gone, 0) * 4), ink: [.05, .01, .05] });
    }
  }
  return { start, draw, LOOP, FIRE };
})();
