// Puts a moment on the screen: the two kids, the ghost, its trail of tape, the stickers, dust, and the cameras.
const Show = (() => {
const T = THREE, { Rules, Yard, clamp, turn } = Sim, { sin, cos, min, max, exp, PI, hypot } = Math;
const Tint = ['#ff5a3c', '#1ed3c3'];
const Inks = { 'Vault': '#1d62c4', 'Climb': '#7a3fb3', 'Slide': '#c4441d', 'Roll': '#a0621a', 'Gap': '#c21d57', 'Rail': '#0f7f74', 'Wall run': '#1d62c4', 'Wall kick': '#c21d57', 'Front flip': '#23854a', 'Back flip': '#7a3fb3', 'Side flip': '#c4441d', 'Wall flip': '#c21d57' };

function sticker(text, ink, sub) { // the label off a video tape
  return YardView.paint(512, 216, (g, w, h) => {
    g.translate(w / 2, h / 2); g.rotate(-0.025); g.translate(-w / 2, -h / 2);
    g.fillStyle = '#0006'; g.beginPath(); g.roundRect(22, 26, w - 36, h - 40, 12); g.fill();
    g.fillStyle = '#fbf7ea'; g.beginPath(); g.roundRect(16, 16, w - 36, h - 40, 12); g.fill();
    ['#e0322b', '#f29a2e', '#1ea7a0'].forEach((c, i) => { g.fillStyle = c; g.fillRect(16, 32 + i * 9, w - 36, 7); });
    g.strokeStyle = '#b9c7d6'; g.lineWidth = 2; g.beginPath(); g.moveTo(40, 160); g.lineTo(w - 46, 160); g.stroke();
    g.fillStyle = ink; g.textAlign = 'center'; g.font = `${text.length > 9 ? 70 : 84}px "Permanent Marker",cursive`; g.fillText(text, w / 2, sub ? 134 : 146);
    if (sub) { g.font = '34px "Permanent Marker",cursive'; g.fillText(sub, w / 2, 178); }
  });
}
const made = {}; const label = (t, ink, sub) => made[t + ink + sub] ||= sticker(t, ink, sub);

class Stage {
  constructor(deck) {
    this.deck = deck; this.scene = new T.Scene(); YardView.build(this.scene);
    this.cam = new T.PerspectiveCamera(86, 1, 0.08, 500);
    this.kids = [new Figure(0), new Figure(1)]; this.ghosts = [new Figure(0, true), new Figure(1, true)];
    for (const k of [...this.kids, ...this.ghosts]) { this.scene.add(k.root); k.show = 0; }
    // The trail: a strip of video tape.
    this.trailU = { uNow: { value: 0 }, uT: Figure.time, uTint: { value: new T.Color() } };
    this.trail = new T.Mesh(new T.BufferGeometry(), new T.ShaderMaterial({ transparent: true, depthWrite: false, side: T.DoubleSide, uniforms: this.trailU,
      vertexShader: 'attribute vec2 a; varying vec2 q; void main(){ q=a; gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.); }',
      fragmentShader: `varying vec2 q; uniform float uNow,uT; uniform vec3 uTint; void main(){ float d=q.x-uNow; float al=smoothstep(-.6,.1,d)*smoothstep(3.4,1.6,d); if(al<.01) discard;
        float e=smoothstep(.62,.9,abs(q.y)); float shine=smoothstep(.75,1.,sin(q.x*7.-uT*9.+q.y*1.2)); vec3 c=mix(vec3(.10,.055,.045),vec3(.62,.45,.38),shine); c=mix(c,uTint*1.5,e); gl_FragColor=vec4(c,al*(.62+.38*e)); }` }));
    this.trail.frustumCulled = false; this.trail.visible = false; this.scene.add(this.trail);
    this.marks = [];
    const ring = YardView.paint(128, 128, g => { g.strokeStyle = '#fff'; g.lineWidth = 13; g.beginPath(); g.arc(64, 64, 52, 0, 7); g.stroke(); g.globalAlpha = 0.25; g.fillStyle = '#fff'; g.fill(); });
    this.ringMat = c => new T.MeshBasicMaterial({ map: ring, transparent: true, depthWrite: false, color: c, polygonOffset: true, polygonOffsetFactor: -2 });
    // Dust.
    const soft = YardView.paint(64, 64, g => { const q = g.createRadialGradient(32, 32, 0, 32, 32, 32); q.addColorStop(0, '#fffc'); q.addColorStop(1, '#fff0'); g.fillStyle = q; g.fillRect(0, 0, 64, 64); });
    this.dust = Array.from({ length: 40 }, () => { const s = new T.Sprite(new T.SpriteMaterial({ map: soft, color: 0xdcc9a6, transparent: true, depthWrite: false })); s.visible = false; s.life = 0; this.scene.add(s); return s; }); this.dustAt = 0;
    this.yaw = 0; this.pitch = 0.12; this.still = 9; this.eye = new T.Vector3(0, 2, -18); this.look = new T.Vector3(); this.far = 3.6; this.shake = 0; this.zoom = 1;
    this.v = new T.Vector3();
  }
  size(w, h) { this.cam.aspect = w / h; this.deck.size(w, h); }

  puff(f, n = 5, big = 1) { for (let i = 0; i < n; i++) { const s = this.dust[this.dustAt++ % this.dust.length], a = i / n * 6.3; s.position.set(f.x + cos(a) * 0.2, f.y + 0.12, f.z + sin(a) * 0.2); s.vx = cos(a) * 1.3 * big; s.vz = sin(a) * 1.3 * big; s.life = s.full = 0.45 + 0.2 * Math.random(); s.big = big; s.visible = true; } }

  // What there is to follow. how: 0 everything, 1 only the stickers, 2 nothing.
  tapeOn(tape, how) {
    this.tapeOff(); this.tape = tape; this.how = how;
    if (how === 0) {
      const v = [], a = [], ix = []; let n = 0;
      for (let i = 0; i < tape.frames.length; i += 3) {
        const f = tape.frames[i], g = tape.frames[min(i + 3, tape.frames.length - 1)], b = tape.frames[max(0, i - 3)];
        let dx = g.x - b.x, dz = g.z - b.z; const l = hypot(dx, dz); if (l > 0.02) { this.px = dz / l; this.pz = -dx / l; }
        const sx = (this.px ?? 1) * 0.13, sz = (this.pz ?? 0) * 0.13, y = f.y + 0.07 + (f.mode === 'run' || f.mode === 'slide' ? 0 : 0.35), t = i * Sim.Dt;
        v.push(f.x - sx, y, f.z - sz, f.x + sx, y, f.z + sz); a.push(t, -1, t, 1); if (n) ix.push(n * 2 - 2, n * 2 - 1, n * 2, n * 2 - 1, n * 2 + 1, n * 2); n++;
      }
      const g = new T.BufferGeometry(); g.setAttribute('position', new T.Float32BufferAttribute(v, 3)); g.setAttribute('a', new T.Float32BufferAttribute(a, 2)); g.setIndex(ix);
      this.trail.geometry.dispose(); this.trail.geometry = g; this.trail.visible = true; this.trailU.uTint.value.set(Tint[tape.by]);
    }
    if (how < 2) tape.moves.forEach((m, i) => {
      const known = how === 0 || m.filmed;
      const s = new T.Sprite(new T.SpriteMaterial({ map: known ? label(m.kind, Inks[m.kind], '') : label('? ? ?', '#8a8f98', ''), transparent: true, depthTest: false, depthWrite: false })); s.renderOrder = 5;
      const f = tape.at(m.t), up = m.kind === 'Slide' ? 1.1 : 2.25; s.position.set(m.x, m.y + up, m.z);
      const r = new T.Mesh(new T.PlaneGeometry(1.5, 1.5), this.ringMat(Tint[tape.by]));
      if (m.kind === 'Wall run' || m.kind === 'Wall kick' || m.kind === 'Wall flip') { // on the wall itself
        let best = null, d = 1; for (const b of Yard) if (!b.soft && b.y1 > m.y + 1 && b.y0 < m.y + 1) { const cx = clamp(m.x, b.x0, b.x1), cz = clamp(m.z, b.z0, b.z1), q = hypot(cx - m.x, cz - m.z); if (q < d) { d = q; best = [cx, cz]; } }
        if (best) { const nx = m.x - best[0], nz = m.z - best[1], l = hypot(nx, nz) || 1; r.position.set(best[0] + nx / l * 0.03, m.y + 0.8, best[1] + nz / l * 0.03); r.rotation.y = Math.atan2(nx, nz); }
      } else { r.position.set(m.x, m.y + 0.04, m.z); r.rotation.x = -PI / 2; }
      this.scene.add(s, r); this.marks.push({ s, r, m, i, grade: null, at: 0 });
    });
  }
  tapeOff() { for (const k of this.marks) { this.scene.remove(k.s, k.r); k.s.material.dispose(); k.r.material.dispose(); k.r.geometry.dispose(); } this.marks = []; this.trail.visible = false; this.tape = null; }
  graded(i, grade) { const k = this.marks[i]; if (k) { k.grade = grade; k.at = 0; } }

  // now: seconds on the tape. next: the move that's up.
  tapeStep(now, next, dt) {
    this.trailU.uNow.value = now;
    for (const k of this.marks) {
      k.at += dt; const d = k.s.position.distanceTo(this.cam.position); let a, big = 1;
      if (k.grade) { a = clamp(1 - k.at * 5, 0, 1); k.s.position.y += dt * 4; k.r.material.opacity = 0; }
      else { const n = k.i - next; a = n < 0 ? 0 : n === 0 ? 1 : n === 1 ? 0.75 : n === 2 ? 0.4 : 0.0; big = n === 0 ? 1.15 + 0.06 * sin(Figure.time.value * 7) : 0.85; k.r.material.opacity = a * 0.95; const q = 1 + 0.12 * sin(Figure.time.value * 7); k.r.scale.set(q, q, 1); if (d < 2.2) a *= max(0.25, d / 2.2); }
      const s = big * clamp(d * 0.17, 0.62, 2.8); k.s.scale.set(s * 1.5, s * 0.63, 1); k.s.material.opacity = a; k.s.visible = a > 0.02;
    }
  }

  clear(ax, ay, az, bx, by, bz) { // how much of the way from a to b is free, 0–1
    let best = 1; const pad = 0.18;
    for (const b of Yard) {
      let t0 = 0, t1 = 1, ok = true;
      for (const [p, q, lo, hi] of [[ax, bx, b.x0 - pad, b.x1 + pad], [ay, by, b.y0 - pad, b.y1 + pad], [az, bz, b.z0 - pad, b.z1 + pad]]) { const d = q - p; if (Math.abs(d) < 1e-6) { if (p < lo || p > hi) ok = false; continue; } const u = (lo - p) / d, v = (hi - p) / d; t0 = max(t0, min(u, v)); t1 = min(t1, max(u, v)); }
      if (ok && t0 < t1 && t1 > 0) best = min(best, t0);
    }
    return best;
  }
  aim(dx, dy) { if (dx || dy) { this.yaw = turn(this.yaw - dx); this.pitch = clamp(this.pitch + dy, -0.9, 1.1); this.still = 0; } }
  // Behind the runner, low and close, with a wide lens.
  follow(f, dt, snap) {
    this.still += dt;
    if (snap) { this.yaw = f.yaw; this.pitch = 0.12; }
    if (this.still > 0.9 && f.speed > 2 && f.mode !== 'bail' && f.mode !== 'up' && f.mode !== 'mantle') { const d = turn(Math.atan2(f.vx, f.vz) - this.yaw); if (Math.abs(d) < 2.3) this.yaw = turn(this.yaw + d * (1 - exp(-2.1 * dt))); this.pitch += (0.12 - this.pitch) * (1 - exp(-1.2 * dt)); }
    this.up = (this.up ?? 1.25) + ((f.mode === 'slide' || f.mode === 'bail' ? 0.7 : 1.25) - (this.up ?? 1.25)) * (1 - exp(-16 * dt));
    const tx = f.x, tz = f.z, k = snap ? 1 : 1 - exp(-14 * dt); this.look.lerp(this.v.set(tx, f.y + this.up, tz), k); this.look.x = tx + (this.look.x - tx) * 0.6; this.look.z = tz + (this.look.z - tz) * 0.6;
    const c = cos(this.pitch), far = 3.5, ox = -sin(this.yaw) * c * far, oy = sin(this.pitch) * far + 0.35 * (this.up - 0.45), oz = -cos(this.yaw) * c * far, L = this.look;
    const q = max(0.22, this.clear(L.x, L.y, L.z, L.x + ox, L.y + oy, L.z + oz)); this.dist = snap ? q : min(q, (this.dist ?? 1) + dt * 1.6);
    this.eye.set(L.x + ox * this.dist, max(0.25, L.y + oy * this.dist), L.z + oz * this.dist);
    this.place(this.eye, L, 88 + min(10, max(0, f.speed - 6) * 4), dt);
  }
  // On foot with a camcorder: they keep up by themselves, you point it.
  film(f, dt, snap, help) {
    if (snap) { this.man = new T.Vector3(f.x + 3.2, 1.6, f.z - 3.6); }
    const m = this.man, dx = m.x - f.x, dz = m.z - f.z, d = hypot(dx, dz) || 1, want = 4.7, pull = 1 - exp(-3.2 * dt);
    let nx = m.x + (f.x + dx / d * want - m.x) * pull, nz = m.z + (f.z + dz / d * want - m.z) * pull;
    m.y += (max(1.55, f.y * 0.75 + 1.5) - m.y) * (1 - exp(-3 * dt));
    if (this.clear(f.x, f.y + 1.2, f.z, nx, m.y, nz) < 1) { const s = 2.4 * dt * (this.orbit ||= 1), c = cos(s), q = sin(s), ex = nx - f.x, ez = nz - f.z; nx = f.x + ex * c - ez * q; nz = f.z + ex * q + ez * c; m.y = min(m.y + dt * 3, f.y + 3.4); }
    m.x = clamp(nx, -23.4, 23.4); m.z = clamp(nz, -17.4, 17.4);
    const tx = f.x - m.x, ty = f.y + 1 - m.y, tz = f.z - m.z, ty2 = Math.atan2(tx, tz), tp = -Math.atan2(ty, hypot(tx, tz));
    if (snap) { this.yaw = ty2; this.pitch = tp; }
    const e = 1 - exp(-help * dt); this.yaw = turn(this.yaw + turn(ty2 - this.yaw) * e); this.pitch += (tp - this.pitch) * e;
    const wob = Figure.time.value; const y = this.yaw + sin(wob * 2.1) * 0.008, p = this.pitch + sin(wob * 3.3) * 0.007;
    this.v.set(m.x + sin(y) * cos(p), m.y - sin(p), m.z + cos(y) * cos(p)); const eye = this.eye.copy(m); const free = this.clear(f.x, f.y + 1.2, f.z, m.x, m.y, m.z); if (free < 1) { eye.set(f.x + (m.x - f.x) * max(0.3, free), f.y + 1.2 + (m.y - f.y - 1.2) * free, f.z + (m.z - f.z) * max(0.3, free)); this.v.add(eye).sub(m); }
    this.place(eye, this.v, 74 / this.zoom, dt);
  }
  place(eye, at, fov, dt) {
    this.shake = max(0, this.shake - dt * 2.5); const s = this.shake * this.shake * 0.18, t = Figure.time.value * 40;
    this.cam.position.set(eye.x + sin(t) * s, eye.y + sin(t * 1.3) * s, eye.z); this.cam.lookAt(at);
    const wide = this.cam.aspect < 1 ? fov * 1.12 : fov; this.fov = (this.fov ?? wide) + (wide - (this.fov ?? wide)) * (1 - exp(-6 * dt)); this.cam.fov = this.fov; this.cam.updateProjectionMatrix();
  }
  seen(f) { this.cam.updateMatrixWorld(); const p = this.v.set(f.x, f.y + 0.95, f.z).project(this.cam); return { x: p.x, y: p.y, on: p.z < 1 && Math.abs(p.x) < 0.46 && Math.abs(p.y) < 0.56 }; }

  draw(dt) {
    Figure.time.value += dt;
    for (const s of this.dust) if (s.visible) { s.life -= dt; if (s.life <= 0) { s.visible = false; continue; } const k = 1 - s.life / s.full; s.position.x += s.vx * dt; s.position.z += s.vz * dt; s.position.y += dt * 0.35; s.scale.setScalar((0.25 + k * 0.7) * s.big); s.material.opacity = 0.5 * (1 - k); }
    this.deck.draw(this.scene, this.cam, dt);
  }
}
return { Stage, Tint, Inks };
})();
