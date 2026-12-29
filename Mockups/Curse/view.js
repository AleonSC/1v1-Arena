// Draws the house in one of the looks. Mock.draw(state) makes one picture; see `state` for what goes into it.
const Mock = (() => {
  const canvas = document.getElementById('view'), gl = canvas.getContext('webgl2', { antialias: false, preserveDrawingBuffer: true, powerPreference: 'high-performance' });
  if (!gl || !gl.getExtension('EXT_color_buffer_float') && !gl.getExtension('EXT_color_buffer_half_float')) return null;
  gl.getExtension('OES_texture_float_linear');
  const { sin, cos, tan, atan2, min, max, abs, floor, exp, sqrt, hypot, PI } = Math, rad = PI / 180;
  const clamp = (v, a = 0, b = 1) => min(b, max(a, v)), mix = (a, b, t) => a + (b - a) * t, step3 = (a, b, v) => { const t = clamp((v - a) / (b - a)); return t * t * (3 - 2 * t); };
  const P = PARTS;
  let bytes;

  // ---------------------------------------------------------------- shaders
  const programs = {};
  function program(name, vs, fs) {
    if (programs[name]) return programs[name];
    const p = gl.createProgram();
    for (const [kind, text] of [[gl.VERTEX_SHADER, vs], [gl.FRAGMENT_SHADER, fs]]) {
      const s = gl.createShader(kind); gl.shaderSource(s, text); gl.compileShader(s);
      if (!gl.getShaderParameter(s, gl.COMPILE_STATUS)) throw new Error(name + ': ' + gl.getShaderInfoLog(s));
      gl.attachShader(p, s);
    }
    gl.linkProgram(p);
    if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw new Error(name + ': ' + gl.getProgramInfoLog(p));
    const at = {};
    return programs[name] = { p, u: n => n in at ? at[n] : at[n] = gl.getUniformLocation(p, n) };
  }

  // ---------------------------------------------------------------- models
  const meshes = {}, clips = {};
  function mesh(name) {
    if (meshes[name]) return meshes[name];
    const m = P[name], stride = m.bones ? 32 : 24, vao = gl.createVertexArray();
    gl.bindVertexArray(vao);
    gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ARRAY_BUFFER, new Uint8Array(bytes, m.points, m.count * stride), gl.STATIC_DRAW);
    const put = (i, n, kind, norm, off) => { gl.enableVertexAttribArray(i); gl.vertexAttribPointer(i, n, kind, norm, stride, off); };
    put(0, 4, gl.UNSIGNED_SHORT, true, 0); put(1, 4, gl.HALF_FLOAT, false, 8); put(2, 4, gl.BYTE, true, 16); put(3, 4, gl.UNSIGNED_BYTE, true, 20);
    if (m.bones) { put(4, 4, gl.UNSIGNED_BYTE, false, 24); put(5, 4, gl.UNSIGNED_BYTE, true, 28); }
    gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, new Uint32Array(bytes, m.index, m.corners), gl.STATIC_DRAW);
    gl.bindVertexArray(null);
    return meshes[name] = { vao, n: m.corners, low: m.low, size: m.size };
  }
  function texture(w, h, inside, format, kind, data, filter = gl.NEAREST) {
    const t = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, t);
    gl.texImage2D(gl.TEXTURE_2D, 0, inside, w, h, 0, format, kind, data);
    for (const [k, v] of [[gl.TEXTURE_MIN_FILTER, filter], [gl.TEXTURE_MAG_FILTER, filter], [gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE], [gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE]]) gl.texParameteri(gl.TEXTURE_2D, k, v);
    return t;
  }
  // Two clips that are mixed have to be in one picture: all of a figure's clips are stacked in one, frame under frame.
  const rigs = { it: ['itWalk', 'itReach', 'itStill', 'itScream'], rival: ['rivalStand', 'rivalRun', 'rivalCursed'], hands: ['handsSafe', 'handsCursed', 'handsHeld'] };
  function rig(name) {
    if (clips[name]) return clips[name];
    const all = rigs[name].map(c => P[c]), bones = all[0].bones, rows = all.reduce((n, c) => n + c.frames, 0), data = new Uint16Array(bones * 3 * 4 * rows), first = {};
    let row = 0;
    rigs[name].forEach((c, i) => { data.set(new Uint16Array(bytes, all[i].at, all[i].frames * bones * 12), row * bones * 12); first[c] = row; row += all[i].frames; });
    return clips[name] = { map: texture(bones * 3, rows, gl.RGBA16F, gl.RGBA, gl.HALF_FLOAT, data), first };
  }
  /// Which frames of a clip to mix at t seconds: [frame, next, how far].
  function frame(name, clip, t) { const c = P[clip], f = ((t * c.rate) % c.frames + c.frames) % c.frames, i = floor(f); return [rig(name).first[clip] + i, rig(name).first[clip] + (i + 1) % c.frames, f - i]; }

  // ---------------------------------------------------------------- light: what Mood.cs and Shade.cs do
  const ANGLES = 1024, REACH = 9, rays = new Float32Array(ANGLES * 2 * 4), ways = new Float32Array(ANGLES * 2);
  for (let i = 0; i < ANGLES; i++) { ways[i * 2] = cos((i + 0.5) * PI * 2 / ANGLES) * REACH; ways[i * 2 + 1] = sin((i + 0.5) * PI * 2 / ANGLES) * REACH; }
  /// Where a line from (x, y) along (dx, dy) goes into something and out again, in `enter` and `leave`.
  let enter = 0, leave = 1;
  function meet(s, x, y, dx, dy) {
    const px = x - s[0], py = y - s[1]; enter = 0; leave = 1;
    if (s[5]) { const k = dx * dx + dy * dy, m = px * dx + py * dy, q = m * m - k * (px * px + py * py - s[2] * s[2]); if (q <= 0) return false; const r = sqrt(q); enter = max(0, (-m - r) / k); leave = min(1, (-m + r) / k); return enter < leave; }
    if (abs(dx) < 1e-7) { if (abs(px) >= s[2]) return false; } else { const a = (-s[2] - px) / dx, b = (s[2] - px) / dx; enter = max(enter, min(a, b)); leave = min(leave, max(a, b)); }
    if (abs(dy) < 1e-7) { if (abs(py) >= s[3]) return false; } else { const a = (-s[3] - py) / dy, b = (s[3] - py) / dy; enter = max(enter, min(a, b)); leave = min(leave, max(a, b)); }
    return enter < leave;
  }
  function leaf(i, side, shut) {
    const d = P.doors[i], along = d[2] ? [0, 1] : [1, 0], into = d[2] ? [d[3], 0] : [0, d[3]], a = (1 - shut) * 98 * rad, h = [0, 1].map(k => d[k] + along[k] * side * 0.72 + into[k] * 0.07);
    return [h, [0, 1].map(k => h[k] + (along[k] * -side * cos(a) + into[k] * sin(a)) * 0.71)];
  }
  function look(row, at, solids, shut) {
    const o = row * ANGLES * 4;
    for (let i = 0; i < ANGLES; i++) { rays[o + i * 4] = 1 / 30; rays[o + i * 4 + 1] = rays[o + i * 4 + 2] = rays[o + i * 4 + 3] = 0; }
    const near = s => hypot(max(0, abs(at[0] - s[0]) - s[2]), max(0, abs(at[2] - s[1]) - s[3])) < REACH;
    const mark = (s, tall) => {
      for (let i = 0; i < ANGLES; i++) {
        if (!meet(s, at[0], at[2], ways[i * 2], ways[i * 2 + 1])) continue;
        const from = 1 / max(enter * REACH, 0.05), till = 1 / max(leave * REACH, 0.05), k = o + i * 4;
        if (tall) rays[k] = max(rays[k], from); else if (from > rays[k + 3]) { rays[k + 3] = from; rays[k + 1] = till; rays[k + 2] = s[4]; }
      }
    };
    for (const s of P.walls) if (near(s)) mark(s, true);
    for (const s of solids) if (near(s)) mark(s, s[4] > at[1] - 0.05);
    P.doors.forEach((d, i) => { if (hypot(d[0] - at[0], d[1] - at[2]) > REACH) return; for (const side of [-1, 1]) {
      const [a, b] = leaf(i, side, shut[i]), p = [a[0] - at[0], a[1] - at[2]], l = [b[0] - a[0], b[1] - a[1]];
      for (let k = 0; k < ANGLES; k++) { const t = (k + 0.5) * PI * 2 / ANGLES, x = cos(t), y = sin(t), c = x * l[1] - y * l[0]; if (abs(c) < 1e-5) continue; const far = (p[0] * l[1] - p[1] * l[0]) / c, along = (p[0] * y - p[1] * x) / c; if (far < 0.05 || along < 0 || along > 1) continue; rays[o + k * 4] = max(rays[o + k * 4], 1 / far); }
    } });
  }
  const waver = (t, s) => (sin(t * 1.7 + s * 5.1) + sin(t * 2.9 + s * 11.3) * 0.7 + sin(t * 5.3 + s * 3.7) * 0.4) / 2.1;
  /// A television at the far end of the room: it jumps from shot to shot, and shimmers in between.
  const tube = (t, s) => { const cut = floor(t * 1.3 + s * 3.7), h = v => { const x = sin(v * 127.1 + s * 311.7) * 43758.5453; return x - floor(x); }; return 0.72 + 0.42 * h(cut) + 0.10 * waver(t * 6, s) + 0.06 * h(floor(t * 24)); };
  const bolt = f => { if (f <= 0) return 0; const t = 0.6 - f; return clamp(max(exp(-t * 16), t > 0.13 ? exp(-(t - 0.13) * 9) : 0, t > 0.34 ? 0.7 * exp(-(t - 0.34) * 10) : 0)); };
  const POWER = [[7.5, 4.95, 2.85], [5.2, 3.85, 2.4], [2.6, 1.66, 0.94], [3.6, 2.3, 1.3], [3.6, 2.23, 1.19], [5.5, 2.64, 0.99]];

  // ---------------------------------------------------------------- one picture
  const surface = () => program('surface', POINT, SURFACE);
  let shades = {}, rayMap, targets = {}, scale = 1, lastRays = '';
  const none = [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1];
  const stand = (x, y, z, yaw, k = 1) => { const c = cos(yaw * rad), s = sin(yaw * rad); return [c * k, 0, -s * k, 0, 0, k, 0, 0, s * k, 0, c * k, 0, x, y, z, 1]; };

  function target(name, w, h, count, depth) {
    const old = targets[name]; if (old && old.w === w && old.h === h) return old;
    if (old) { old.maps.forEach(t => gl.deleteTexture(t)); gl.deleteFramebuffer(old.f); if (old.d) gl.deleteRenderbuffer(old.d); }
    const f = gl.createFramebuffer(), maps = []; gl.bindFramebuffer(gl.FRAMEBUFFER, f);
    for (let i = 0; i < count; i++) { maps.push(texture(w, h, gl.RGBA16F, gl.RGBA, gl.HALF_FLOAT, null, gl.LINEAR)); gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0 + i, gl.TEXTURE_2D, maps[i], 0); }
    gl.drawBuffers(maps.map((_, i) => gl.COLOR_ATTACHMENT0 + i));
    let d; if (depth) { d = gl.createRenderbuffer(); gl.bindRenderbuffer(gl.RENDERBUFFER, d); gl.renderbufferStorage(gl.RENDERBUFFER, gl.DEPTH_COMPONENT24, w, h); gl.framebufferRenderbuffer(gl.FRAMEBUFFER, gl.DEPTH_ATTACHMENT, gl.RENDERBUFFER, d); }
    return targets[name] = { f, w, h, maps, d };
  }

  // What's written on the screen, from a canvas; nothing at all without one.
  let sheet, blank;
  function paper(from) {
    if (!from) return blank = blank || texture(1, 1, gl.RGBA8, gl.RGBA, gl.UNSIGNED_BYTE, new Uint8Array(4));
    if (!sheet) sheet = texture(from.width, from.height, gl.RGBA8, gl.RGBA, gl.UNSIGNED_BYTE, null, gl.LINEAR);
    gl.bindTexture(gl.TEXTURE_2D, sheet); gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL, true); gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA8, gl.RGBA, gl.UNSIGNED_BYTE, from); gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL, false);
    return sheet;
  }

  /// s: look (0: as it is now, 1: Skinamarink), eye [x, y, z], yaw, pitch, roll, fov, time, cursed (is it you?), it {x, z, yaw, there, clip, at, to, mix}, rival {x, z, yaw, there, clip, at},
  /// shut (each door), clock (seconds to midnight), near (0 to 1: how close it is), over (seconds since the end), black (0 to 1), jolt, hands, held, arm, words (a canvas)
  function draw(s) {
    const W = canvas.width, H = canvas.height, home = s.look === 1, set = home ? 'home' : 'house', t = s.time;
    const lamps = P[set + 'ShadeLamps'], solids = P[set + 'ShadeSolids'], shut = s.shut;
    const res = s.look === 1 ? min(1, 620 / H) : min(1, 1080 / H), w = Math.round(W * res * scale), h = Math.round(H * res * scale);

    // Where the light is that they carry.
    const ahead = [sin(s.yaw * rad), cos(s.yaw * rad)], mine = home ? [s.eye[0] + ahead[0] * 0.55 * s.arm, s.cursed ? 0.62 : 0.9, s.eye[2] + ahead[1] * 0.55 * s.arm] : [s.eye[0] + ahead[0] * 0.42 * s.arm - ahead[1] * 0.22 * s.arm, 1.38, s.eye[2] + ahead[1] * 0.42 * s.arm + ahead[0] * 0.22 * s.arm];
    const r = s.rival, ra = [sin(r.yaw * rad), cos(r.yaw * rad)], theirs = [r.x + ra[0] * 0.42 - ra[1] * 0.22, home ? 0.8 : 1.38, r.z + ra[1] * 0.42 + ra[0] * 0.22];
    const light = new Float32Array(64), where = new Float32Array(64), room = new Float32Array(64);
    lamps.forEach((l, i) => {
      const far = hypot(l[0] - s.it.x, l[2] - s.it.z), on = l[1] < -10 ? 0 : (s.over > 0 ? 0.35 : 1) * mix(0.035, 1, step3(0, 1, (far - 2.4) / 3.2));
      where.set([l[0], l[1], l[2], on > 0 ? l[3] : 0], i * 4); room.set(P[set + 'ShadeRooms'][i], i * 4);
      const shake = 4 * on * (1 - on); let b = on * (1 + 0.05 * waver(t * 3, i) + (l[4] === 5 && !home ? 0.16 * waver(t * 4.5, i + 0.5) : 0)); if (shake > 0.15) b *= 1 - shake * 0.55 * clamp(waver(t * 9, i * 1.7) * 2.5);
      if (home && l[4] === 5) b *= tube(t, i);
      const p = home ? l[4] === 5 ? [0.42, 1.15, 4.4] : [0.34, 0.27, 0.17] : POWER[l[4]];
      light.set([p[0] * b, p[1] * b, p[2] * b, b], i * 4);
    });
    const carried = (cursed, i, at) => {
      const fear = clamp(1.3 - hypot(at[0] - s.it.x, at[2] - s.it.z) / 5) * (s.it.there ? 1 : 0), b = (1 + 0.10 * waver(t * 5, i + 7)) * (1 - fear * (0.35 + 0.4 * clamp(waver(t * 11, i + 3) * 2)));
      const p = home ? cursed ? [1.4, 4.6, 16].map(v => v * tube(t, 7)) : [1.0, 0.52, 0.22] : cursed ? [0.54, 2.7, 1.13] : [2.9, 1.8, 0.93];
      return [p[0] * b, p[1] * b, p[2] * b, b];
    };
    const now = [set, mine, theirs, shut].flat().map(v => typeof v === 'number' ? v.toFixed(2) : v).join();
    if (now !== lastRays) { lastRays = now; look(0, mine, solids, shut); look(1, theirs, solids, shut); if (!rayMap) rayMap = texture(ANGLES, 2, gl.RGBA32F, gl.RGBA, gl.FLOAT, rays); else { gl.bindTexture(gl.TEXTURE_2D, rayMap); gl.texSubImage2D(gl.TEXTURE_2D, 0, 0, 0, ANGLES, 2, gl.RGBA, gl.FLOAT, rays); } }
    if (!shades[set]) shades[set] = texture(512, 512, gl.RGBA8, gl.RGBA, gl.UNSIGNED_BYTE, new Uint8Array(bytes, P[set + 'Shade'].at, 512 * 512 * 4), gl.LINEAR);

    // The eye. x to the right, y up, z ahead, as in Unity.
    const cy = cos(s.yaw * rad), sy = sin(s.yaw * rad), cp = cos(s.pitch * rad), sp = sin(s.pitch * rad), cr = cos((s.roll || 0) * rad), sr = sin((s.roll || 0) * rad);
    let right = [cy, 0, -sy], up = [-sy * sp, cp, -cy * sp]; const front = [sy * cp, sp, cy * cp];
    [right, up] = [right.map((v, i) => v * cr - up[i] * sr), up.map((v, i) => v * cr + right[i] * sr)];
    const f = 1 / tan(s.fov * rad / 2), n = 0.03, z = 60, a = (z + n) / (z - n), b = -2 * n * z / (z - n), e = s.eye, dot = v => v[0] * e[0] + v[1] * e[1] + v[2] * e[2], fx = f * H / W;
    const view = []; for (let i = 0; i < 3; i++) view.push(right[i] * fx, up[i] * f, front[i] * a, front[i]); view.push(-dot(right) * fx, -dot(up) * f, -dot(front) * a + b, -dot(front));

    const T = target('scene', w, h, 2, true), S = surface();
    gl.bindFramebuffer(gl.FRAMEBUFFER, T.f); gl.viewport(0, 0, w, h); gl.useProgram(S.p);
    const flash = bolt(s.flash || 0), moon = (home ? 0.10 : 0.42) + flash * 9, air = home ? [0.004, 0.004, 0.009, 0.05] : [0.0022 + 0.010 * flash, 0.0030 + 0.013 * flash, 0.0052 + 0.02 * flash, 0.045];
    gl.clearBufferfv(gl.COLOR, 0, [...air.slice(0, 3), 0]); gl.clearBufferfv(gl.COLOR, 1, [0.5, 0.5, 0.5, 60]); gl.enable(gl.DEPTH_TEST); gl.clear(gl.DEPTH_BUFFER_BIT); gl.enable(gl.CULL_FACE); gl.cullFace(gl.FRONT);
    const u = S.u, bind = (i, t, name) => { gl.activeTexture(gl.TEXTURE0 + i); gl.bindTexture(gl.TEXTURE_2D, t); gl.uniform1i(u(name), i); };
    bind(0, shades[set], '_CurseShade'); bind(1, rayMap, '_CurseRay'); bind(2, rig('it').map, 'clip');
    gl.uniform1i(u('look'), s.look); gl.uniform3fv(u('eye'), e); gl.uniformMatrix4fv(u('view'), false, view);
    gl.uniform4fv(u('_CurseLamp'), where); gl.uniform4fv(u('_CurseLight'), light); gl.uniform4fv(u('_CurseRoom'), room);
    gl.uniform4fv(u('_CurseDoor'), Array.from({ length: 16 }, (_, i) => i < 13 ? clamp(1.05 - shut[i] * 1.1) : 0));
    gl.uniform4fv(u('_CurseCandle'), [...mine, home ? 5.6 : 9, ...theirs, r.there ? home ? 6.5 : 9 : 0]); gl.uniform4fv(u('_CurseCandleLight'), [...carried(s.cursed, 0, mine), ...carried(!s.cursed, 1, theirs)]);
    gl.uniform4fv(u('_CurseBody'), [e[0], e[2], 0.21, home ? 0 : 1.78, r.x, r.z, 0.21, r.there ? 1.78 : 0, s.it.x, s.it.z, 0.2, s.it.there ? 2.3 : 0]);
    gl.uniform4f(u('_CurseMoon'), 0.42 * moon, 0.6 * moon, moon, flash); gl.uniform4f(u('_CurseAir'), ...air); gl.uniform4f(u('_CurseTime'), t, 12 - s.clock / 3600, 0, 0);
    const win = new Float32Array(80); P.windows.forEach((v, i) => win.set([v[0], v[1], 1, 0], i * 4)); gl.uniform4fv(u('_CurseWindow'), win);

    const put = (name, model, o = {}) => {
      const m = mesh(name), p = o.pose || [0, 0, 0], q = o.other || [0, 0, 0];
      gl.uniform3fv(u('low'), m.low); gl.uniform3fv(u('size'), m.size); gl.uniformMatrix4fv(u('model'), false, model);
      gl.uniform4f(u('pose'), p[0], p[1], p[2], o.pose ? 1 : 0); gl.uniform4f(u('other'), q[0], q[1], o.mix || 0, q[2]);
      if (o.pose) bind(2, rig(name).map, 'clip');
      gl.uniform4fv(u('_Haunt'), o.haunt || [0, 0, 0, 0]); gl.uniform4fv(u('tint'), o.tint || [0, 0, 0, 0]); gl.uniform1f(u('held'), o.held ? 1 : 0); gl.uniform1f(u('who'), o.who || 0); gl.uniform1f(u('lift'), o.lift || 1); gl.uniform1f(u('hide'), o.hide ? 1 : 0);
      gl.bindVertexArray(m.vao); gl.drawElements(gl.TRIANGLES, m.n, gl.UNSIGNED_INT, 0);
    };
    put(set, none);
    P.doors.forEach((d, i) => { for (const side of [-1, 1]) { const [hinge, edge] = leaf(i, side, shut[i]), l = hypot(edge[0] - hinge[0], edge[1] - hinge[1]), x = (edge[0] - hinge[0]) / l, y = (edge[1] - hinge[1]) / l; put('leaf', [x, 0, y, 0, 0, 1, 0, 0, -y, 0, x, 0, hinge[0], 0, hinge[1], 1], { tint: home ? [0.84, 0.83, 0.80, 1] : null }); } });
    if (s.it.there) put('it', stand(s.it.x, 0, s.it.z, s.it.yaw), { pose: frame('it', s.it.clip || 'itWalk', s.it.at ?? t), other: s.it.mix ? frame('it', s.it.to || 'itReach', s.it.at ?? t) : null, mix: s.it.mix || 0, haunt: [0, 0, 1, 0], who: 2, lift: home ? s.itLift || 3.2 : 1 });
    if (r.there) {
      put('rival', stand(r.x, 0, r.z, r.yaw), { pose: frame('rival', r.clip || 'rivalStand', r.at ?? t), haunt: [s.cursed ? 0 : 0.8, 0, 0, 0], who: 1 });
      if (!home) put('flame1', stand(theirs[0], theirs[1], theirs[2], 0), { who: 1 });
    }
    if (s.hands) {
      // At half size and half as far away, as in the game.
      const k = 0.5, eyeMap = [...right.map(v => v * k), 0, ...up.map(v => v * k), 0, ...front.map(v => v * k), 0, ...e, 1], clip = s.cursed ? 'handsCursed' : 'handsSafe';
      put('hands', eyeMap, { pose: frame('hands', clip, t), other: frame('hands', 'handsHeld', t), mix: s.cursed ? s.held || 0 : 0, held: true, hide: home, haunt: [s.cursed ? 0.8 : 0, 0, 0, 1], who: 3 });
      if (!home) { const wick = [-0.235, -0.225 + 0.205 + sin(t * 1.6) * 0.004, 0.50 + 0.012], at = [0, 1, 2].map(i => e[i] + (right[i] * wick[0] + up[i] * wick[1] + front[i] * wick[2]) * k); put('flame0', [k, 0, 0, 0, 0, k, 0, 0, 0, 0, k, 0, ...at, 1], { held: true, haunt: [0, 0, 0, 1], who: 3 }); }
    }

    // What the look makes of it.
    gl.disable(gl.DEPTH_TEST); gl.disable(gl.CULL_FACE); gl.bindVertexArray(null);
    const quad = (Q, into, maps, more) => {
      gl.bindFramebuffer(gl.FRAMEBUFFER, into ? into.f : null); gl.viewport(0, 0, into ? into.w : W, into ? into.h : H); gl.useProgram(Q.p);
      Object.entries(maps).forEach(([name, m], i) => { gl.activeTexture(gl.TEXTURE0 + i); gl.bindTexture(gl.TEXTURE_2D, m); gl.uniform1i(Q.u(name), i); });
      more(Q.u); gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
    };
    let from = T.maps[0]; const glow = [];
    for (let i = 0; i < 6; i++) { const base = H > 720 ? 720 / H : 1, G = target('glow' + i, max(2, Math.round(W * base / 2 ** (i + 1))), max(2, Math.round(H * base / 2 ** (i + 1))), 1); quad(program('less', QUAD, LESS), G, { from }, v => gl.uniform1f(v('least'), i === 0 ? 0.55 : 0)); glow.push(from = G.maps[0]); }
    quad(program('finish' + (s.finish ?? s.look), QUAD, FINISH[s.finish ?? s.look]), null, { light: T.maps[0], shape: T.maps[1], g1: glow[1], g2: glow[2], g3: glow[3], g4: glow[5], words: paper(s.words) }, v => {
      gl.uniform1f(v('time'), t); gl.uniform1f(v('over'), s.black || 0); gl.uniform2f(v('full'), W, H); gl.uniform4f(v('state'), s.cursed ? 1 : 0, s.near || 0, s.jolt || 0, s.over || 0);
    });
  }

  async function load() {
    const raw = Uint8Array.from(atob(MODELS), c => c.charCodeAt(0));
    bytes = await new Response(new Blob([raw]).stream().pipeThrough(new DecompressionStream('gzip'))).arrayBuffer();
  }
  return { load, draw, canvas, set scale(v) { scale = v; } };
})();
