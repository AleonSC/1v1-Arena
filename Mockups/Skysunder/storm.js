// A beam from winding it up to where it lands, a guard that is shot at, and gathering energy; storm-moves.js has the other moves. As the game draws them now to the
// left of the cut, as a storm of ink and light to the right.
const Storm = (() => {
  // PourDrawn and Pour of SunderPose.cs
  const DRAWN = { Kiln: [-.05, 12, 0, 0, 20, 0, 0, -8, 0, 0, 50, 28, 58, 112, 50, 28, 58, 112, 12, 18, -8, 52, 34, 18, -8, 66, 26], Tarn: [0, -6, 52, 0, -6, 38, 0, 0, -84, 0, -66, 38, 10, 92, 88, 14, 0, 4, -16, 10, 0, 34, 44, 6, 0, 74, 54] };
  const POUR = { Kiln: [0, -4, 0, 0, -16, 0, 0, -4, 0, 0, -34, 52, -10, 44, -34, 52, -10, 44, 24, 20, -8, 46, -10, 16, -8, 36, 30], Tarn: [0, 12, -20, 0, 4, -40, 0, -8, 54, 0, 90, 4, 0, 2, 74, 0, 66, 72, -22, 6, 0, 10, 34, 6, 0, 62, 58] };
  // CastR, Guard and Gather
  const CAST = { Kiln: [0, 10, 0, 0, 6, -38, 0, -4, 34, 0, 90, 4, 0, 4, 8, 34, 30, 96, -6, 14, 0, 40, 36, 12, 0, 60, 28], Tarn: [0, 6, -10, 0, 2, -34, 0, -2, 40, 0, 90, 8, 0, 6, -20, 36, 10, 50, -18, 6, 0, 16, 36, 6, 0, 66, 56] };
  const GUARD = { Kiln: [0, 10, 0, 0, 12, 0, 0, 10, 0, 0, 78, 2, 34, 112, 84, 0, 34, 104, 22, 12, 0, 48, 40, 12, 0, 72, 24], Tarn: [0, 0, 24, 0, 6, 0, 0, 6, -18, 0, 92, 6, 74, 78, 62, 4, 70, 84, 4, 8, 0, 34, 44, 6, 0, 80, 50] };
  const GATHER = { Kiln: [-.03, 4, 0, 0, -4, 0, 0, 6, 0, 0, 4, 36, 40, 96, 4, 36, 40, 96, 14, 24, -14, 44, 14, 24, -14, 44, 26], Tarn: [.04, -4, 0, 0, -10, 0, 0, -14, 0, 0, 24, 46, -40, 40, 24, 46, -40, 40, -8, 5, 0, 14, 20, 4, 0, 50, 60] };
  const INK = {
    Kiln: { hot: '#fff0d8', mid: '#ff2450', low: '#c20a34', halo: '#5a2cff', line: '#ffe27a', bolt: '#ff8a1e', flare: '#ff3a6c' },
    Tarn: { hot: '#f0ffff', mid: '#1fb4ff', low: '#0a4fd0', halo: '#6a35ff', line: '#c8fff6', bolt: '#3dffd0', flare: '#38a8ff' },
  };
  // the last form of each
  const TOP = {
    Kiln: { hot: '#fffdf0', mid: '#ffb81f', low: '#e0620a', halo: '#ff7a2a', line: '#fff6c8', bolt: '#ff5a1e', flare: '#ffb03c' },
    Tarn: { hot: '#f4fffb', mid: '#14f5b4', low: '#078a80', halo: '#2a7aff', line: '#d8fff2', bolt: '#3da8ff', flare: '#22ffbe' },
  };
  const LOOP = 7, FIRE = 3.4, END = 5.9;
  const BOLTS = [1, 1.35, 1.7], LAND = 2.9, STOP = 4.9; // on the guard: three bolts, then a beam
  const BEAT = .97, FULL = 5.2; // gathering: how often it pulses, and when it is full
  const rnd = k => { const s = Math.sin(k * 127.1 + 11.7) * 43758.5453; return s - Math.floor(s); }, sat = x => Math.min(1, Math.max(0, x)), ease = x => { x = sat(x); return x * x * (3 - 2 * x); };
  let K, V, gl, moves;

  async function start(cv) {
    await View.start(cv); K = View.kit(); V = K.V; gl = K.gl;
    const S = SHADERS, c = S.common, s = S.stormCommon;
    K.compile('sSky', s + S.full, s + S.stormSky); K.compile('sRock', s + S.rockV, s + S.rock); K.compile('sWater', s + S.waterV, s + S.water);
    for (const k of ['hero', 'ink', 'halo', 'line']) K.compile('s' + k, s + S.bodyV, s + S[k]);
    for (const k of ['Ink', 'Cut', 'Ring', 'Arc', 'Core', 'Streak', 'Beam', 'Burst', 'Shield', 'Jet', 'Aura', 'Chip', 'Boom']) K.compile('fx' + k, c + S.fxV, c + S['fx' + k]);
    K.compile('fxNow', c + S.fxV, c + S.fxNow); K.compile('stormFinal', S.copyV, S.stormFinal);
    moves = StormMoves({ K, V, rnd, sat, ease });
  }

  // stage: one of stages.js, in place of the valley. view: a camera of its own ({ at, yaw, pitch, fov, far, x, y, roll }).
  // state: move ('beam', 'block', 'charge' or one of storm-moves.js), front ('Kiln' or 'Tarn'), cut 0..1, yaw, pitch, time in seconds, ki 0..1 (how full the bar is: the aura grows with it), calm (no shake, no flash)
  function draw(st) {
    const { cv, use, set, hex, lin, FIGHTERS, models, basin, vao, mul } = K, w = cv.width, h = cv.height, t = st.time, M = moves[st.move], T = t % (M ? M.loop : LOOP); K.resize(w, h);
    const targets = View.kit().targets, tall = w / h < 1, rival = st.front === 'Kiln' ? 'Tarn' : 'Kiln', own = M && M.scene({ T, t, front: st.front, rival, tall, calm: st.calm, ki: st.ki || 0 }), turned = own && st.view && st.view.foe && (Object.assign(own.figs[0], { face: st.view.face }), Object.assign(own.figs[1], { at: st.view.foe, face: st.view.face + 180 })), I = (own && own.top ? TOP : INK)[st.front], ink = Object.fromEntries(Object.entries(I).map(([k, v]) => [k, hex(v)]));
    const beams = st.move === 'beam', blocks = st.move === 'block', gathers = st.move === 'charge', lerp = (a, b, u) => a.map((v, i) => v + (b[i] - v) * u), spring = (x, k = 13, w = 17) => x > 0 ? 1 - Math.exp(-x * k) * Math.cos(x * w) : 0;
    const charge = beams ? ease(T / (FIRE - .5)) * (T < END ? 1 : 1 - sat((T - END) / .3)) : 0, gone = beams ? T - FIRE : -1, on = gone > 0 && T < END + .25, open = on ? sat(gone / .09) * (1 - sat((T - END) / .25)) * (1 + .5 * Math.exp(-gone * 7)) : 0;
    const guard = blocks ? spring(T - .3, 14, 16) * (1 - ease((T - 5.4) / .5)) : 0, tap = blocks ? Math.max(0, ...BOLTS.map(b => T >= b ? Math.exp(-(T - b) * 7) : 0)) : 0, hold = blocks && T > LAND ? sat((T - LAND) / .05) * (1 - sat((T - STOP) / .2)) : 0;
    const gather = own ? own.gather || 0 : gathers ? ease((T - .2) / 1.1) * (1 - ease((T - FULL - .25) / .7)) : 0, beat = own ? (own.beat ?? 1) : gathers && T > .5 && T < FULL ? ((T - .5) % BEAT) / BEAT : 1, full = own ? (own.full ?? -1) : gathers && T > FULL ? T - FULL : -1, bang = beams ? gone : blocks ? T - LAND : full;
    const way = 158 * Math.PI / 180, gap = 15, rise = gathers ? .05 : .17, beam = [Math.sin(way) * Math.cos(rise), Math.sin(rise), Math.cos(way) * Math.cos(rise)], face = 158, ahead = [Math.sin(way), 0, Math.cos(way)];
    const home = [-4, gathers ? 1.15 : 5.4, 9], knock = blocks ? .16 * tap + .75 * ease((T - LAND) / 1.4) * (1 - ease((T - STOP - .2) / .8)) + .05 * hold * Math.sin(t * 70) : 0, lift = gathers ? .28 * gather + .012 * gather * Math.sin(t * 63) : 0;
    const mine = V.add(V.add(home, beam, -knock), [0, 1, 0], lift), heart = V.add(home, [0, 1.05, 0]), me = own ? V.add(own.figs[0].at, [0, 1.05, 0]) : V.add(mine, [0, 1.05, 0]);
    const pose = beams ? lerp(DRAWN[st.front], POUR[st.front], spring(gone) * (1 - ease((T - END - .2) / .7))) : lerp(K.POSE[st.front], (blocks ? GUARD : GATHER)[st.front], blocks ? guard : spring(T - .1, 9, 9) * (1 - ease((T - FULL - .6) / .7)));
    const mouth = V.add(V.add(mine, [0, 1.3, 0]), ahead, 1.15), target = V.add(V.add(V.add(home, [0, 1.3, 0]), ahead, 1.15), beam, gap), theirs = V.add(target, [0, -1.2, 0]);
    const landed = on && gone * 75 > gap, pushed = landed ? .5 * (1 - Math.exp(-(gone - .2) * 3)) : 0, shot = LAND - .2;
    const foes = !blocks ? K.POSE[rival] : T < 1.9 ? lerp(K.POSE[rival], CAST[rival], spring(T - .5)) : lerp(lerp(CAST[rival], DRAWN[rival], ease((T - 1.9) / .3)), lerp(POUR[rival], K.POSE[rival], ease((T - STOP - .2) / .6)), spring(T - shot));
    const placed = q => { // where a move has put somebody: leaning along `way`, turned over by `spin` degrees
      const b = { ...q, name: q.name, ...K.joints(q.name, q.at, q.face, t, q.pose) }, axis = q.way && V.cross([0, 1, 0], q.way), turns = [];
      if (q.spin) turns.push(K.turn(q.spin, V.unit([Math.cos(q.face * Math.PI / 180), 0, -Math.sin(q.face * Math.PI / 180)])));
      if (axis && V.len(axis) > .01) turns.push(K.turn(Math.acos(Math.min(1, Math.max(-1, q.way[1] / V.len(q.way)))) * 180 / Math.PI * q.lean, V.unit(axis)));
      for (const r of turns) { const m = mul(mul(K.move(...b.heart), r), K.move(...b.heart.map(v => -v))); for (const k in b.J) b.J[k] = mul(m, b.J[k]); }
      return b;
    };
    const figures = own ? own.figs.map(placed) : [{ name: st.front, ...K.joints(st.front, mine, face, t, pose) }, { name: rival, ...K.joints(rival, V.add(theirs, beam, pushed), face + 180, t, foes) }];
    if (own && M.ready) M.ready(own, figures);
    // what comes at the guard: where from, the pane it meets, and the way there
    const theirMouth = V.add(target, ahead, -1.15), pane = V.add(V.add(me, beam, 1.05), [0, .1, 0]), coming = V.unit(V.sub(pane, theirMouth)), span = V.len(V.sub(pane, theirMouth));
    const s1 = V.unit(V.cross(beam, [0, 1, 0])), s2 = V.cross(s1, beam), INK2 = Object.fromEntries(Object.entries(INK[rival]).map(([k, v]) => [k, hex(v)]));

    // low behind one shoulder, tipped, with the beam going off to the left
    const cam = st.view || own && own.cam, swingCam = (gathers ? 24 : tall ? 15 : 34) * Math.PI / 180 + st.yaw, yaw = cam ? cam.yaw + st.yaw : way + swingCam, pitch = (cam ? cam.pitch : gathers ? .06 : .10) - st.pitch, flatDir = [Math.sin(yaw), 0, Math.cos(yaw)], side = [Math.cos(yaw), 0, -Math.sin(yaw)];
    const fov = (cam ? cam.fov : tall ? 52 : 44) * Math.PI / 180, oy = Math.tan(fov / 2), ox = oy * w / h, far = cam ? cam.far : (tall ? 6 : 5) - .55 * charge + .9 * open + (blocks ? .35 + .4 * hold : gathers ? (tall ? 1.1 : .9) - .35 * gather : 0);
    const step12 = Math.floor(t * 12), jolt = st.calm ? 0 : own ? own.jolt : (.012 * charge * charge + .07 * open * Math.exp(-Math.max(gone, 0) * 1.6) + .03 * tap + .03 * hold * (.5 + Math.exp(-Math.max(bang, 0) * 3)) + .008 * gather + .05 * (full > 0 ? Math.exp(-full * 6) : 0)), sh = k => (rnd(step12 * 2 + k) - .5) * 2 * jolt;
    const dir = [flatDir[0] * Math.cos(pitch), Math.sin(pitch), flatDir[2] * Math.cos(pitch)];
    let eye = V.add(V.add(cam ? cam.at : heart, dir, -far), side, (cam ? cam.x * ox * far : -Math.min(1.9, ox * far * .47) * (gathers ? .12 : 1)) + sh(0)); eye = V.add(eye, [0, oy * far * (cam ? cam.y : gathers ? .17 : tall ? .26 : .30) + sh(1), 0]); if (!st.stage) eye[1] = Math.max(.6, eye[1]);
    const roll = (cam ? cam.roll : gathers ? -.05 : tall ? -.09 : -.15) + sh(2) * .4, r0 = V.unit(V.cross([0, 1, 0], dir)), u0 = V.cross(dir, r0), right = V.add(r0.map(v => v * Math.cos(roll)), u0, Math.sin(roll)), up = V.add(u0.map(v => v * Math.cos(roll)), r0, -Math.sin(roll)), look = dir;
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
    function parts(m, q) { for (const p of m.parts) { if (p.forms && !p.forms.includes(q.form || 0)) continue; set({ joint: q.J[p.part] || q.J.Chest }); gl.bindVertexArray(p.v); gl.drawElements(gl.TRIANGLES, p.n, gl.UNSIGNED_INT, 0); } }
    function light(depth = true) { gl.bindVertexArray(vao); gl.enable(gl.BLEND); gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_ALPHA); gl.depthMask(false); if (!depth) gl.disable(gl.DEPTH_TEST); }
    function dark() { gl.depthMask(true); gl.disable(gl.BLEND); gl.enable(gl.DEPTH_TEST); }

    // ---- as it is: DrawBlast and Ray of SunderView.cs
    function asNow() {
      const a = FIGHTERS[st.front].aura[figures[0].form || 0], foe = FIGHTERS[rival].aura[0], glow = own ? own.glow : [.05 + .5 * charge + .9 * gather, .05 + (blocks && T > 1.9 && T < STOP ? .5 : 0)], lampAt = [], lamp = [];
      figures.forEach((q, i) => { lampAt.push(...q.heart, 1 / (7 + 5 * glow[i])); lamp.push(...lin(FIGHTERS[q.name].aura[q.form || 0], .3 + 2 * glow[i]), 1); });
      if (landed) { lampAt.splice(4, 4, ...target, 1 / 22); lamp.splice(4, 4, ...lin(a, 3.5), 1); }
      if (hold > .1) { lampAt.splice(4, 4, ...pane, 1 / 22); lamp.splice(4, 4, ...lin(foe, 3.5), 1); }
      if (own && own.lamp) { const l = own.lamp; lampAt.splice(4, 4, ...l.at, 1 / l.far); lamp.splice(4, 4, ...lin(l.c || a, l.k), 1); }
      const all = { ...base, lampAt, lamp }; world(all, false);
      figures.forEach(q => { if (q.gone) return; const b = FIGHTERS[q.name], c = b.now[q.form || 0], k = q.name === 'Tarn', m = models[q.name];
        use('body'); set({ ...all, step_: m.step, wide: [0, 0], paint: c.paint.flatMap(v => [...v, 1]), shine: [...c.shine, c.strength], veins: [c.cracks, k ? .032 : .045, k ? 10 : 7, k ? 1 : 0], edge: [...b.aura[q.form || 0], .55] }); parts(m, q); });
      light();
      const put = (at, x, y, tint, bright, kind, seed = 0, age = 0, longer = 1) => { set({ a: at, ux: x, uy: y, tint, bright, kind, seed, age, longer }); gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4); };
      const s = (v, k) => v.map(x => x * k), dot = (at, size, tint, b, kind = 0, turn = 0) => { const c = Math.cos(turn * 6.283), z = Math.sin(turn * 6.283); put(at, V.add(s(right, c * size), up, z * size), V.add(s(up, c * size), right, -z * size), tint, b, kind, 0, .5); };
      const pale = (k, c = a) => c.map(v => v + (1 - v) * k);
      figures.forEach((q, i) => { // DrawAura
        if (q.gone) return;
        const b = FIGHTERS[q.name], c = b.aura[q.form || 0], g = glow[i], grow = 1 + .35 * Math.max(0, g - .6), y = k => V.add(q.heart, q.stream || [0, 1, 0], k * grow), fire = b.kind === 4, soft = c.map((v, j) => v + ((fire ? [1, .85, .45] : [1, 1, 1])[j] - v) * (fire ? .55 : .4));
        use('glow'); set({ ...all, a: q.heart, b: q.heart, round_: 1, wide: 1.9 * grow, tint: [...c, .16 * g], kind: 0, seed: 0 }); gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
        const line = (lo, hi, wide, tint, k, seed) => { set({ a: y(lo), b: y(hi), round_: 0, wide: wide * grow, tint: [...tint, k], kind: b.kind, seed }); gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4); };
        if (fire) { line(-1.25, 2.2, 1.25, c, .62 * g, .13); line(-1.1, 1.7, .95, soft, .42 * g, .57); if (g > .7) line(-1.45, 2.2 + 1.1 * g, 1.7, c, .45 * (g - .5), .83); }
        else { line(-1.4, 1.9, 1.35, c, .6 * g, .2); line(-1.5, 2.2, 1.05, soft, .4 * g, .71); if (g > .7) line(-1.7, 1.9 + g, 1.9, c, .4 * (g - .5), .45); }
      });
      use('fxNow'); set(all);
      if (!on && charge > .02) { const size = .16 + .42 * charge + .03 * Math.sin(t * 40); dot(mouth, size * 2.6, a, .6); dot(mouth, size, pale(.6), 2); dot(mouth, size * 2.4, pale(.6), .9, 9, t * .2); if (charge >= .99) dot(mouth, size * 3, a, .6, 2); }
      const ray = (from, along, reach, wide, c, rings) => { // Ray
        const b = V.add(from, along, reach), mid = V.add(from, along, reach / 2), x = V.unit(V.cross(along, V.sub(eye, mid))), x1 = V.unit(V.cross(along, [0, 1, 0])), x2 = V.cross(x1, along);
        for (const [k, tint, br, sd] of [[1.6, c, .5, .31], [1, pale(.15, c), 1.2, .77]]) put(mid, s(x, wide * k), s(along, reach / 2), tint, br, 1, sd, 0, reach / (wide * k));
        dot(from, wide * 1.7, c, .8); dot(from, wide * .9, pale(.65, c), 1.6); dot(b, wide * 1.8, c, .7); dot(b, wide * .8, pale(.65, c), 1.4); dot(b, wide * 2.4, pale(.65, c), .8, 9, t * .07);
        if (rings) for (let k = 0; k < 5; k++) { const u = (t * 2.4 + k * .2) % 1, r = wide * (1.3 + .7 * u); put(V.add(from, along, Math.min(reach, u * 14)), s(x1, r), s(x2, r), c, 1 - u, 2, 0, .5); }
      };
      const sparks = (at, n, c, age, seed) => { if (age < .3) for (let k = 0; k < n; k++) { const z = seed * 9 + k, v = V.unit([rnd(z) - .5, rnd(z + .3) - .5, rnd(z + .6) - .5]), p = V.add(at, v, 5 * age), x = V.unit(V.cross(v, V.sub(eye, p))); put(p, s(x, .035), s(v, .14), c, 1.6 * (1 - age / .3), 0); } };
      if (on) ray(mouth, beam, Math.min(gap, gone * 75), .75 * Math.min(1, open), a, true);
      if (blocks) {
        if (guard > .02) dot(V.add(me, ahead, .45), .95, a, .5 * sat(guard), 7);
        const ripple = (age, seed) => { const u = age / .18; if (u >= 0 && u < 1) dot(me, .5 + .8 * (1 - (1 - u) ** 2), a, .9 * (1 - u) * (1 - u * .5), 7, seed); if (age >= 0) sparks(me, 5, a, age, seed); };
        BOLTS.forEach((b, i) => { const u = (T - b + .32) / .32; if (u > 0 && u < 1) { const p = V.add(theirMouth, coming, span * u), m = V.add(p, coming, -.8), x = V.unit(V.cross(coming, V.sub(eye, m))); put(m, s(x, .3), s(coming, 1.4), foe, 1.3, 0); dot(p, .8, foe, .9); dot(p, .36, pale(.7, foe), 2.2); } ripple(T - b, i); });
        if (T > shot && T < STOP) { ray(theirMouth, coming, Math.min(span + .9, (T - shot) * 75), .75, foe, rival === 'Kiln'); if (hold) for (let k = 0; k < 3; k++) { const c = Math.floor((T - LAND) * 10) - k; if (c >= 0) ripple(T - LAND - c / 10, c); } }
        else if (T > 2 && T < shot) { const size = .16 + .42 * ease((T - 2) / .6); dot(theirMouth, size * 2.6, foe, .6); dot(theirMouth, size, pale(.6, foe), 2); dot(theirMouth, size * 2.4, pale(.6, foe), .9, 9, t * .2); }
      }
      if (own) M.now({ ...own, own, T, t, a, foe, put, dot, s, pale, ray, sparks, right, up, look, eye, figures });
      if (gathers && T > .5 && T < FULL + .3) { // rings that close in, embers that rise
        for (let k = 0; k < 2; k++) { const c = Math.floor(t * 60 / 14) - k, u = (t - c * 14 / 60) / .35; if (u < 1) put(me, [2.6 - 2.1 * (1 - (1 - u) ** 2), 0, 0], [0, 0, 2.6 - 2.1 * (1 - (1 - u) ** 2)], a, .5 * (1 - u) * (1 - u * .5), 2, 0, u); }
        for (let k = 0; k < 26; k++) { const life = .5 + .6 * rnd(k), c = t / life + rnd(k + 2), n = Math.floor(c), u = c - n, z = k * 3 + n * 1.7; dot(V.add(me, [(rnd(z) - .5) * 1.2, rnd(z + 1) * 1.6 - 1 + 2.4 * u * life, (rnd(z + 2) - .5) * 1.2]), .03 + .03 * rnd(z + 3), pale(.3), 2 * (1 - u)); }
      }
      dark();
    }

    // ---- the storm
    function storm() {
      const struck = own ? own.struck || 0 : sat(tap + hold), flare = lerp(ink.flare, INK2.flare, struck), blastAt = own ? own.blastAt : beams ? mouth : blocks ? pane : V.add(me, [0, -1.7, 0]), power = own ? own.power : beams ? .25 + .75 * charge : blocks ? .22 * guard + .8 * struck : .12 + gather * (.62 + .3 * (1 - beat)) + (full > 0 ? .5 * Math.exp(-full * 5) : 0), heat = own ? own.power : beams ? charge : blocks ? .3 * guard + .7 * struck : gather, C = .14 + .27 * charge + .12 * open, tint = lin(flare);
      const all = { ...base, blast: [...blastAt, power], blastTint: tint, lampAt: [...blastAt, 1 / 26, ...(own && own.lamp ? own.lamp.at : on ? V.add(mouth, beam, Math.min(gap, gone * 75)) : mouth), 1 / 34], lamp: [...tint.map(v => v * 1.7 * power), 1, ...(own && own.lamp ? lin(own.lamp.ink ? hex(own.lamp.ink) : flare, own.lamp.k) : tint.map(v => v * 3 * open)), 1] };
      if (st.stage) { Stages.world(all, st, w, h, right, up, look); gl.bindVertexArray(vao); } else world(all, true);
      const cards = { ...base, ...ink, step12, full: 1 }, s = (v, k) => v.map(x => x * k);
      const put = (at, x, y, more) => { set({ a: at, ux: x, uy: y, ...more }); gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4); };
      const facing = (at, r, more, tip = 0, lean = 0) => put(at, s(V.add(right, look, tip), r), s(V.add(up, look, lean), r), more);
      const kind = (k, more) => { use('fx' + k); set({ ...cards, ...more }); };
      const streak = (p, q, wide, more) => { const along = V.sub(q, p), m = V.add(p, along, .5), x = V.unit(V.cross(along, V.sub(eye, m))); put(m, s(x, wide), s(along, .5), more); };
      const around = (a, r, z) => V.add(V.add(V.add(mouth, right, Math.cos(a) * r), up, Math.sin(a) * r), look, z);

      let grow, R, fade, dry, mid_;
      const wash = beams ? charge : Math.max(heat, .2), rush = own ? own.rush : on || hold > 0 || full > 0 && full < .6;
      // behind everybody
      light();
      const g = own && { ...own, own, T, t, ink, INK2, step12, put, facing, kind, streak, s, right, up, look, eye, figures, tall, hex, water: st.front === 'Tarn', chargeBehind, chargeBefore };
      if (own) M.behind(g); else if (beams) beamBehind(); else if (blocks) blockBehind(); else chargeBehind();
      kiBehind(); embers(); dark();
      const hitNow = own ? false : landed && !st.calm && gone < .34; both(); light();
      kiBefore(); if (own) M.before(g); else if (beams) beamBefore(); else if (blocks) blockBefore(); else chargeBefore();
      if (beams) lens(); // the others keep to what is close to the body
      dark();

      // ---- what burns round the fighter all the time: the fuller the bar, the taller, the wilder and the brighter. Where a move has a fire of its own, that one takes over
      function kiNow() { return (st.ki || 0) * (1 - sat(gather * 2)) * (1 - ((own && own.v) || 0)); }
      function kiBehind() {
        const k = kiNow(), h = figures[0].heart; if (k < .01) return;
        const water = st.front === 'Tarn' ? 1 : 0, beat_ = .5 + .5 * Math.sin(t * (3 + 8 * k)), faint = k < .3 ? .45 + .55 * rnd(step12 + 3) * (1 - k) + k : 1, high = (.98 + 1.0 * k) * (1 + .05 * k * beat_), wide = (.90 + .54 * k) * (1 + .05 * k * beat_), stand = V.unit(V.add([0, 1, 0], up, .15)), root = V.add(V.add(h, [0, -1.38 - .12 * k, 0]), look, .5), more = sat((k - .40) / .35), glass = 1 - ease((k - .15) / .7), solid = .22 + .78 * ease(k / .85);
        kind('Aura'); if (more > 0) put(V.add(V.add(root, look, .1), stand, high * 1.16), s(right, wide * 1.38 * (.75 + .25 * more)), s(stand, high * 1.16), { k: [water, 1, glass, 0], seed: 5, full: more * .9 * solid });
        put(V.add(root, stand, high), s(right, wide), s(stand, high), { k: [water, .25 + .75 * k, glass, 0], seed: 1, full: solid * faint });
        kind('Streak', { k: [1, 0, 0, 0] }); for (let j = 0, n = Math.round(4 + 44 * k); j < n; j++) { const life = .35 + .35 * rnd(j), c = t / life + rnd(j + 4), m = Math.floor(c), u = c - m, z = j * 5.1 + m * 2.7, a = rnd(z) * 6.283, d = .35 + .75 * rnd(z + 1) * (.6 + .6 * k), p = V.add(h, [Math.cos(a) * d, -1.3 + (1.6 + 2 * k) * u, Math.sin(a) * d]); streak(p, V.add(p, [0, (.12 + .6 * rnd(z + 2)) * (.4 + k), 0]), .008 + .02 * rnd(z + 3) ** 3, { full: Math.sin(Math.PI * u) * (.4 + .6 * k) }); }
      }
      function kiBefore() {
        const k = kiNow(), h = figures[0].heart, sparks = sat((k - .45) / .3), blaze = sat((k - .72) / .2), brim = sat((k - .93) / .06); if (sparks <= 0) return;
        kind('Arc'); facing(V.add(h, look, -.4), 1.25 + .25 * k, { k: [.70, .40, .010, .12 + .34 * sparks], seed: 2, full: sparks }); if (brim > 0) { facing(V.add(h, [0, .15, 0]), 2.0, { k: [.72, .26, .010, .62], seed: 5, full: brim }); const u = (t * .9) % 1; kind('Cut'); facing(h, .9 + 1.3 * u, { k: [.84, t * 2, 2.6, .05 * (1 - u)], full: brim * (1 - u) }); }
        if (blaze > 0) for (const [y, d, tip, a, sp, sd] of [[-.55, 1.05, .36, 0, 5, 1], [.35, 1.0, -.44, 2.5, -4.4, 2]]) { const x = [d * 1.4, tip * d, 0], z_ = [0, Math.abs(tip) * d, d * 1.4], m = V.add(h, [0, y, 0]); kind('Ink'); put(m, x, z_, { k: [.70, a + t * sp, 1.1 * blaze, .11 * blaze], seed: sd + Math.floor(t * 5) * .1 }); kind('Cut'); put(V.add(m, [0, .04, 0]), x, z_, { k: [.66, a + t * sp + .15 * Math.sign(sp), 1.15 * blaze, .045 * blaze + .001] }); }
      }

      // ---- the beam. Behind: the ring, the torn ink, the lines that are drawn in
      function beamBehind() {
      grow = ease(charge * 1.15); R = 2.25 * (.55 + .45 * grow) * (1 + .25 * open), spent = gone > 0 ? ease(gone * 1.6) : 0; fade = sat(charge * 2.2) * (1 - .8 * spent); dry = Math.max(.002, 1 - .62 * spent) * sat((END + .25 - T) * 4); // ink doesn't fade, it gets thinner
      mid_ = V.add(V.add(mouth, right, .28), up, .05);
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
      }
      function embers() { const tight = beams ? 1 : .45; kind('Streak', { k: [1, 0, 0, 0] });
      for (let k = 0; k < (beams ? 150 : 60); k++) { // all over the place, or round the body
        const life = 1.3 + 1.8 * rnd(k + 9), c = t / life + rnd(k + 1), turn = Math.floor(c), u = c - turn, z = k * 3.7 + turn * 1.9, p0 = V.add(V.add(V.add(own ? own.blastAt : mouth, right, (rnd(z) - .5) * 13 * tight), up, (rnd(z + 1) - .5) * 8 * tight), look, (rnd(z + 2) - .35) * 9 * tight);
        const v = gathers || gather ? V.unit([rnd(z + 4) - .5, 1.6, rnd(z + 5) - .5]) : V.unit(V.add(V.add(right, up, 1.2 * rnd(z + 4) - .2), look, rnd(z + 5) - .5)), drift = (rush ? 3.4 : 1.1) * u * life, p = V.add(p0, v, drift), long = (.03 + .11 * rnd(z + 6) ** 2) * (rush ? 2.2 : 1);
        streak(p, V.add(p, v, long), .010 + .014 * rnd(z + 7), { k: [rnd(z + 8) > .6 ? 1 : 0, 0, 0, 0], mid: rnd(z + 9) > .86 ? ink.bolt : rnd(z + 10) < struck * .6 ? INK2.mid : ink.mid, full: Math.sin(Math.PI * u) * (.45 + .55 * wash) });
      }
      }

      // the two of them: the far one first
      function both() {
      [1, 0].forEach(i => {
        const q = figures[i]; if (q.gone) return; const b = FIGHTERS[q.name], c = b.clean[q.form || 0], m = models[q.name + 'Clean'], line = i ? INK2.line : ink.line, away = V.unit(V.sub(blastAt, q.heart));
        const key = V.unit(V.add(V.add(V.add(s(up, .62), right, .30), away, .95), look, -.10)), mats = { ...all, step_: m.step, wide: [0, 0], paint: c.paint.flatMap(v => [...v, 1]), shine: [...c.shine, 1], edge: [...line, 1], key, core: ink.hot, flare, white: 0 };
        gl.enable(gl.STENCIL_TEST); gl.stencilFunc(gl.ALWAYS, i + 1, 255); gl.stencilOp(gl.KEEP, gl.KEEP, gl.REPLACE); use('shero'); set({ ...mats, white: st.calm ? 0 : q.white || (i && hitNow ? 1 : 0) }); parts(m, q);
        const thick = h / 1000 * (i ? 1.1 : 1.9) * (tall ? 1 : 1.25); gl.enable(gl.CULL_FACE); gl.cullFace(gl.FRONT); use('sink'); set({ ...mats, wide: [thick, .02] }); parts(m, q);
        gl.stencilFunc(gl.NOTEQUAL, i + 1, 255); light(); use('sline'); set({ ...mats, wide: [thick * 2.7, .3], glow: [...line, 1] }); parts(m, q); use('shalo');
        for (const [k, a, hue] of [[3.6, .45, ink.mid], [5.5, .28, ink.mid], [8, .15, ink.halo]]) { set({ ...mats, wide: [thick * k, .3], glow: [...hue, a * (i ? .7 : .55 + .45 * wash)] }); parts(m, q); }
        dark(); gl.disable(gl.CULL_FACE); gl.disable(gl.STENCIL_TEST);
      });
      }

      function beamBefore() {
      if (on) {
        const reach = Math.min(gap + .3, gone * 75), mid = V.add(mouth, beam, reach / 2), x = V.unit(V.cross(beam, V.sub(eye, mid))), wide = 1.25, end = V.add(mouth, beam, reach);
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
      }
      // close to the lens: great torn strokes and hot lines across the corners
      function lens() {
      light(false); const near = (x, y, r, more) => put(V.add(V.add(V.add(eye, look, 2), right, x * ox * 2), up, y * oy * 2), s(right, r), s(up, r), more), reach = Math.max(ox, oy) * 2, sway = Math.sin(t * .8) * .05;
      kind('Ink');
      const wet = sat(charge * 1.4) * dry;
      near(tall ? .35 : .15, -.15, reach * 2.1, { k: [tall ? .72 : .62, 3.02 + sway, .72, .17 * wet + .001], seed: 11 + Math.floor(t * 3) * .1 });
      near(.1, .25, reach * 1.9, { k: [tall ? .88 : .60, 4.0 + sway * 1.4, .55, .11 * wet + .001], seed: 15 });
      kind('Streak', { k: [.6, 0, 0, 0], mid: ink.mid });
      for (let k = 0; k < 7; k++) { const u = (t * (1.1 + .5 * rnd(k)) + rnd(k + 5)) % 1, x = -1.35 + 1.1 * u + .3 * rnd(k + 8), y = -.60 - .36 * rnd(k + 2) - .12 * u, at = (x, y) => V.add(V.add(V.add(eye, look, 2), right, x * ox * 2), up, y * oy * 2); streak(at(x + .5, y - .10), at(x, y), .012 * (1 + rnd(k)), { full: Math.sin(Math.PI * u) * fade * .9 }); }
      }

      // ---- the guard. Behind it, from the side it is shot at: what comes, and how that bursts on it
      function blockBehind() {
        const g = sat(guard), theirs_ = { ...INK2 };
        kind('Streak', { k: [1, 0, 0, 0], ...theirs_ }); // the air that is torn along
        for (let k = 0; k < 34; k++) { const life = .22 + .2 * rnd(k), c = t / life + rnd(k + 4), n = Math.floor(c), u = c - n, z = k * 5.1 + n * 2.7, a = rnd(z) * 6.283, r = .8 + 1.1 * rnd(z + 1), p = V.add(V.add(V.add(pane, beam, 9 * (1 - u) - 1), s1, Math.cos(a) * r), s2, Math.sin(a) * r); streak(p, V.add(p, beam, -.8 - 1.6 * rnd(z + 2)), .012 + .03 * rnd(z + 3) ** 3, { full: Math.sin(Math.PI * u) * sat(struck * 1.3) * .9 }); }
        BOLTS.forEach((b, i) => { const u = (T - b + .32) / .32; if (u <= 0 || u >= 1) return; const p = V.add(theirMouth, coming, span * u); kind('Jet', theirs_); streak(V.add(p, coming, .55), V.add(p, coming, -3.4), .42, { k: [5, 0, 0, 0], seed: i }); kind('Core', theirs_); facing(p, 1.25, { k: [.17, 1, .7, t * 3] }); });
        if (T > 2 && T < STOP + .2) { const c = T < shot ? ease((T - 2) / .6) : 1 - sat((T - STOP) / .2); kind('Core', theirs_); facing(theirMouth, (.14 + .32 * c) / .17, { k: [.17, 1, c, t * 1.4], full: sat(c * 3) }); }
        if (T > shot && T < STOP + .2) {
          const reach = Math.min(span, (T - shot) * 75), m = V.add(theirMouth, coming, reach / 2), x = V.unit(V.cross(coming, V.sub(eye, m))), out = 1 - sat((T - STOP) / .2);
          kind('Beam', theirs_); put(m, s(x, 1.9), s(coming, reach / 2), { k: [reach / 1.25, 1, .72 * out, 0], seed: 4, full: 1 });
          kind('Cut', theirs_); for (let k = 0; k < 5; k++) { const u = (t * 2.6 + k * .2) % 1, r = 2.2 - 1.3 * u; if (T > LAND) put(V.add(pane, beam, 12 * (1 - u)), s(s1, r), s(s2, r), { k: [.8, k * 2.4 + t * 9, 1.25, .05], full: u * out }); }
        }
        if (struck > .03) { kind('Burst', theirs_); facing(V.add(pane, beam, .25), (1.3 * tap + 2.7 * hold) * (.88 + .24 * rnd(step12)), { k: [1, 0, 0, 0], seed: 2 }); }
      }
      // and before: the pane itself, and all that it throws aside
      function blockBefore() {
        const g = sat(guard), last = T - Math.max(-9, ...BOLTS.filter(b => T >= b)), wave = hold > 0 ? (t * 2.2) % 1 : last * 3.2, size = 1.62 * Math.max(0, guard) * (1 + .07 * struck);
        const jets = (n, r, long, wide, seed, full, age) => { kind('Jet', { ...INK2 }); for (let k = 0; k < n; k++) { const z = k * 3.1 + seed * 17, a = (k + .7 * rnd(z)) / n * 6.283, o = V.add(s(s1, Math.cos(a)), s2, Math.sin(a)), v = V.unit(V.add(o, beam, -.35 - .55 * rnd(z + 1))), p = V.add(V.add(pane, o, r + age * 3), beam, .1), l = long * (.45 + .9 * rnd(z + 2)) * (V.dot(v, right) < -.5 ? .4 : 1); streak(p, V.add(p, v, l), wide * (.6 + .6 * rnd(z + 3)), { k: [l / wide, 0, 0, 0], seed: rnd(z + 4) * 5, full }); } };
        if (hold > 0) jets(15, .85, 1.7, .32, Math.floor(step12 / 2), 1, 0);
        BOLTS.forEach((b, i) => { const age = T - b; if (age >= 0 && age < .26) jets(9, .9, 1.2 * (1 - age * 2), .26 * (1 - age / .26), i + 40, 1, age * 2); });
        if (g > .01) {
          kind('Shield'); put(pane, s(s1, size), s(s2, size), { k: [.25 * tap + .8 * hold, wave, 0, 0], full: g });
          kind('Cut'); for (const [at, sp, span_] of [[0, 2.1, .8], [2.3, 2.1, .5], [4.1, -1.6, .7]]) put(V.add(pane, beam, .12), s(s1, size * 1.22), s(s2, size * 1.22), { k: [.80, at + t * sp, span_, .030 + .03 * struck], full: g });
          kind('Arc'); put(pane, s(s1, size * 1.5), s(s2, size * 1.5), { k: [.72, .16, .012, .25 + .6 * struck], seed: 1, full: g * (.4 + .6 * struck) });
        }
        kind('Streak', { k: [1, 0, 0, 0] });
        for (let k = 0; k < 22; k++) { const z = Math.floor(step12 / 2) * 7 + k, a = rnd(z) * 6.283, r = .9 + .8 * rnd(z + 1), o = V.add(s(s1, Math.cos(a)), s2, Math.sin(a)), p = V.add(pane, o, r); if (rnd(z + 2) < struck) streak(p, V.add(V.add(p, o, .5 + .9 * rnd(z + 3)), beam, -.7), .025, rnd(z + 4) > .5 ? { mid: ink.mid } : { mid: INK2.mid }); }
      }

      // ---- gathering. Behind: the fire that stands round the body, what the water does, splinters that rise
      function chargeBehind() {
        const g = gather, kick = 1 - beat, water = st.front === 'Tarn' ? 1 : 0, foot = [me[0], .05, me[2]], flat = (r, more, y = 0) => put(V.add(foot, [0, 1, 0], y), [r, 0, 0], [0, 0, r], more), late = full > 0 ? 1 + 1.1 * (1 - Math.exp(-full * 7)) : 1;
        if (g < .005) return;
        kind('Ring'); flat(2.3 * (.5 + .5 * g) * late, { k: [.74, t * .9, 2.9, .10], seed: 3 + Math.floor(t * 8) * .37, full: g });
        kind('Arc'); flat(1.9 * (.6 + .4 * g), { k: [.76, .2, .016, .8], seed: 4, full: g }, .02);
        kind('Cut'); flat(1.2 + 1.8 * (1 - (1 - beat) ** 2), { k: [.86, t, 3.1, .05], full: g * kick }, .03); if (full > 0) flat(1.5 + 6 * full, { k: [.9, 0, 3.1, .04], full: sat(1 - full * 1.4) }, .04);
        kind('Jet', water ? {} : { hot: ink.hot }); for (let k = 0; k < 20; k++) { const z = k * 3.1 + Math.floor(t / BEAT - .5 / BEAT) * 7, a = (k + rnd(z)) / 20 * 6.283, r = 1 + .6 * beat + .3 * rnd(z + 1), l = (.5 + .8 * rnd(z + 2)) * Math.sin(Math.PI * Math.min(1, beat * 1.3 + .12)) * g, p = V.add(foot, [Math.cos(a) * r, 0, Math.sin(a) * r]); if (l > .05) streak(p, V.add(p, [Math.cos(a) * l * .35, l, Math.sin(a) * l * .35]), .17, { k: [l / .17, 0, 0, 0], seed: rnd(z + 3) * 5 }); }
        const tall_ = 2.05 * (.45 + .55 * g) * (1 + .10 * kick + (full > 0 ? .5 * Math.exp(-full * 4) : 0)), wide = 1.75 * (.6 + .4 * g) * (1 + .06 * kick), stand = V.unit(V.add([0, 1, 0], up, .15)), root = V.add(V.add(me, [0, -1.45, 0]), look, .55);
        if (full > 0 && full < .5) { kind('Burst'); facing(V.add(me, look, .8), 1.2 + 2.3 * sat(full * 5), { k: [1 - full, 0, 0, 0], seed: 2, full: sat((.5 - full) * 5) }); }
        kind('Aura'); put(V.add(root, stand, tall_ * 1.12), s(right, wide * 1.35), s(stand, tall_ * 1.12), { k: [water, 1, 0, 0], seed: 5, full: g * .9 }); put(V.add(V.add(root, look, -.15), stand, tall_ * .86), s(right, wide), s(stand, tall_ * .86), { k: [water, .7, 0, 0], seed: 1, full: g });
        kind('Streak', { k: [1, 0, 0, 0] }); for (let k = 0; k < 44; k++) { const life = .25 + .3 * rnd(k), c = t / life + rnd(k + 4), n = Math.floor(c), u = c - n, z = k * 5.1 + n * 2.7, a = rnd(z) * 6.283, r = .7 + 1.1 * rnd(z + 1), p = V.add(foot, [Math.cos(a) * r, .2 + 5 * u, Math.sin(a) * r]), l = .4 + 1.5 * rnd(z + 2); streak(p, V.add(p, [0, l, 0]), .010 + .025 * rnd(z + 3) ** 3, { full: Math.sin(Math.PI * u) * g * .85 }); }
        chips(false);
      }
      function chips(front) { // the near ones are drawn after the fighter
        kind('Chip'); for (let k = 0; k < 34; k++) { const life = 1.6 + 1.6 * rnd(k), c = t / life + rnd(k + 4), n = Math.floor(c), u = c - n, z = k * 5.3 + n * 2.3, a = rnd(z) * 6.283, r = 1.1 + 1.1 * rnd(z + 1), p = V.add([me[0], 0, me[2]], [Math.cos(a) * r, 4.2 * u * (.5 + .7 * rnd(z + 2)), Math.sin(a) * r]); if (V.dot(V.sub(p, me), look) < 0 !== front || V.len(V.sub(p, eye)) < 2.6) continue;
          const size = (.05 + .19 * rnd(z + 3) ** 2) * Math.min(1, u * 8) * Math.min(1, (1 - u) * 5) * gather, turn = t * (rnd(z + 4) - .5) * 5 + z, co = Math.cos(turn), si = Math.sin(turn), to = V.sub(V.add(me, [0, -1, 0]), p); if (size > .004) put(p, s(V.add(s(right, co), up, si), size), s(V.add(s(up, co), right, -si), size), { k: [Math.atan2(V.dot(to, up), V.dot(to, right)) - turn, 0, 0, 0], seed: Math.floor(rnd(z + 5) * 50) }); }
      }
      // before: strokes that fly round the body, lightning on it
      function chargeBefore() {
        const g = gather, water = st.front === 'Tarn'; if (g < .005) return;
        for (const [y, r, tip, at, sp, sd] of [[-.8, 1.5, .38, 0, 5.2, 1], [-.1, 1.35, -.52, 2, -4.4, 2], [.6, 1.5, .46, 4, 4.8, 3]]) { // flat in the air, so that half of each goes behind the body
          const m = V.add(me, [0, y + .12 * Math.sin(t * 2 + sd), 0]), x = [r * 1.4 * (1.3 - .3 * g), tip * r, 0], z_ = [0, Math.abs(tip) * r * 1.1, r * 1.4 * (1.3 - .3 * g)], a = at + t * sp;
          kind('Ink'); put(m, x, z_, { k: [.70, a, 1.2, water ? .12 : .16], seed: sd + Math.floor(t * 5) * .1, full: sat(g * 2) });
          kind('Cut'); put(V.add(m, [0, .04, 0]), x, z_, { k: [.66, a + .15 * Math.sign(sp), water ? 1.7 : 1.1, water ? .075 : .045], full: g }); if (water) put(V.add(m, [0, .3, 0]), x, z_, { k: [.74, a + 2.6, 1.3, .05], full: g });
        }
        kind('Arc'); facing(V.add(me, look, -.45), 1.75, { k: [.70, .42, .010, .36 + .4 * (1 - beat)], seed: 2, full: g }); facing(V.add(me, [0, .2, 0]), 2.5, { k: [.72, .22, .009, .5], seed: 3, full: g });
        chips(true);
      }
    }
    function finish() {
      const T_ = targets; gl.bindVertexArray(vao); gl.disable(gl.BLEND); gl.disable(gl.DEPTH_TEST); gl.disable(gl.CULL_FACE);
      const copy = (to, from, name, more) => { gl.bindFramebuffer(gl.FRAMEBUFFER, to ? to.f : null); gl.viewport(0, 0, to ? to.w : w, to ? to.h : h); use(name); gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, from.t); set({ tex: 0, texel: [1 / from.w, 1 / from.h], ...more }); gl.drawArrays(gl.TRIANGLES, 0, 3); };
      gl.bindFramebuffer(gl.READ_FRAMEBUFFER, T_.ms); gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER, T_.flat.f); gl.blitFramebuffer(0, 0, w, h, 0, 0, w, h, gl.COLOR_BUFFER_BIT, gl.NEAREST);
      copy(T_.down[0], T_.flat, 'bright', { cut: .88, r: 1 }); for (let i = 1; i < T_.down.length; i++) copy(T_.down[i], T_.down[i - 1], 'box', { r: 1, gain: 1 });
      gl.enable(gl.BLEND); gl.blendFunc(gl.ONE, gl.ONE); for (let i = T_.down.length - 1; i > 0; i--) copy(T_.down[i - 1], T_.down[i], 'box', { r: .5, gain: .75 }); gl.disable(gl.BLEND);
      gl.activeTexture(gl.TEXTURE1); gl.bindTexture(gl.TEXTURE_2D, T_.down[0].t);
      copy(null, T_.flat, 'stormFinal', { bloom: 1, cut: cutAt / w, now: [.62, .3, 1.08, .16], clean: [.46, .42, 1.12, .30], hit: !st.calm && (own ? own.hit_ : !gathers && bang > 0 && bang < .085) ? 1 : 0, split: st.calm ? 0 : own ? .002 + .010 * (own.split || 0) : .002 + .010 * Math.max(open, hold, gathers ? gather : 0) * Math.exp(-Math.max(bang, 0) * 4) * (bang > 0 ? 1 : 0), ink: [.05, .01, .05] });
    }
  }
  return { start, draw, loop: move => moves[move] ? moves[move].loop : LOOP, still: move => moves && moves[move] ? moves[move].still : 3.3, fill: time => moves.aura.ki(time % moves.aura.loop) };
})();
