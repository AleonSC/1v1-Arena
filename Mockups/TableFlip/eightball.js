// Eight ball on the table: what pool.js works out, drawn. From ../Garage/game.js, on a table that turns over.
(function () {
  'use strict';
  const T = TABLE, R = T.R, { V, clamp, HIGH, shadow } = FLIP, TINT = ['#f3efe4', '#f2b01e', '#1d4fae', '#cf2f2a', '#5b2f8f', '#ea7220', '#1c7f4a', '#7c1f2e', '#151517'];

  const face = n => { // a ball's picture: its band, and its number on two sides
    const c = document.createElement('canvas'); c.width = 512; c.height = 256; const g = c.getContext('2d'), col = TINT[n > 8 ? n - 8 : n]; g.fillStyle = n > 8 ? TINT[0] : col; g.fillRect(0, 0, 512, 256); if (n > 8) { g.fillStyle = col; g.fillRect(0, 62, 512, 132) }
    if (n) for (const x of [128, 384]) { g.fillStyle = '#f7f4ea'; g.beginPath(); g.ellipse(x, 128, 36, 36, 0, 0, 7); g.fill(); g.fillStyle = '#141416'; g.font = '700 42px Rubik, sans-serif'; g.textAlign = 'center'; g.textBaseline = 'middle'; g.fillText(n, x, 131); if (n === 6 || n === 9) g.fillRect(x - 12, 150, 24, 4) }
    else for (const [x, y] of [[128, 128], [384, 128], [256, 128], [2, 128], [200, 10], [300, 246]]) { g.fillStyle = '#c8322c'; g.beginPath(); g.arc(x, y, 7, 0, 7); g.fill() }
    const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8; return t;
  };

  self.EightBall = class {
    constructor(table) {
      this.table = table; this.pool = new Pool(Date.now() & 0xffff); this.way = 0; this.tilt = .34; this.power = 0; this.spin = [0, 0]; this.wait = 0; this.plan = null; this.fall = []; const s = this.group = new THREE.Group(), ball = new THREE.SphereGeometry(R, 40, 28), flat = new THREE.PlaneGeometry(1, 1).rotateX(-Math.PI / 2);
      this.ballMat = []; this.meshes = this.pool.balls.map((b, n) => { const m = new THREE.Mesh(ball, this.ballMat[n] = new THREE.MeshPhysicalMaterial({ map: face(n), roughness: .16, clearcoat: 1, clearcoatRoughness: .04, envMapIntensity: .9 })); m.quaternion.setFromEuler(new THREE.Euler(n * 1.3, n * 2.1, n * .7)); const d = m.userData.dark = shadow(); s.add(m, d); return m });
      // The cue, and what helps to aim.
      const cue = this.cue = new THREE.Group(), part = (a, b, ra, rb, col, rough = .35) => { const m = new THREE.Mesh(new THREE.CylinderGeometry(ra, rb, b - a, 20).rotateZ(Math.PI / 2), new THREE.MeshStandardMaterial({ color: col, roughness: rough, envMapIntensity: .8 })); m.position.x = -(a + b) / 2; cue.add(m) };
      part(0, .005, .0058, .006, '#2f6fc0', .9); part(.005, .022, .006, .0064, '#f2eee4'); part(.022, .66, .0064, .0106, '#d9b27a'); part(.66, .80, .0106, .0116, '#4e2f1d'); part(.80, 1.02, .0118, .0128, '#26262b', .9); part(1.02, 1.28, .0128, .0142, '#4e2f1d'); part(1.28, 1.31, .0144, .0144, '#111113', .8); cue.children.forEach(m => m.scale.x = -1); s.add(cue);
      const white = o => new THREE.MeshBasicMaterial({ color: '#fff', transparent: true, opacity: o, depthWrite: false }); this.lines = [.62, .8, .4].map(o => { const m = new THREE.Mesh(flat, white(o)); m.renderOrder = 2; s.add(m); return m }); this.ring = new THREE.Mesh(new THREE.RingGeometry(R * .9, R, 40).rotateX(-Math.PI / 2), white(.85)); this.ring.renderOrder = 2; s.add(this.ring); this.held = new THREE.Mesh(new THREE.RingGeometry(R * 1.35, R * 1.6, 40).rotateX(-Math.PI / 2), white(.9)); this.held.renderOrder = 2; s.add(this.held);
    }
    get busy() { return this.pool.moving }
    get mine() { const p = this.pool; return !p.moving && p.winner === null && !this.plan && p.turn === 0 }
    info() { const p = this.pool; return { kind: 'pool', turn: p.turn, group: p.group, balls: p.balls.map(b => b.gone), winner: p.winner, mine: this.mine, moving: p.moving } }
    again() { this.pool.rack(0); this.plan = null; this.power = 0; this.fall = []; this.way = 0; this.wait = 0; this.spin = [0, 0]; for (const m of this.meshes) m.visible = true; this.table.words('You break') }
    begin() { this.plan = null; this.wait = 0; this.power = 0 }
    shoot(power) { if (!this.mine || power < .03) return; const p = this.pool; this.watch = [this.table.eye.clone(), this.table.at.clone()]; p.strike(this.way, power, this.spin[0], this.spin[1]); this.table.sound('cue', power * 3); this.power = 0; this.spin = [0, 0]; this.stroke = 0; this.table.tell() }
    let(k) { if (k === ' ') this.shoot(this.power) }
    point(what, p, dx, dy) {
      const c = this.pool.balls[0], aim = () => { if (p && this.mine && Math.hypot(p[0] - c.x, p[1] - c.y) > R) this.way = Math.atan2(p[1] - c.y, p[0] - c.x) };
      if (what === 'up') this.how = null; else if (what === 'down') { this.how = this.mine && this.pool.hand && p && Math.hypot(p[0] - c.x, p[1] - c.y) < R * 3.2 ? 'ball' : 'aim'; if (this.how === 'aim' && this.table.above) aim() }
      else if (what === 'drag' && this.how) { if (this.how === 'ball') { if (p) this.pool.place(...p) } else if (this.table.above) aim(); else { if (this.mine) this.way -= dx * .0032; this.tilt = clamp(this.tilt + dy * .003, .16, 1.1) } }
    }

    rival(dt) { // looks, turns the cue, draws back, shoots
      const p = this.pool; if (!this.plan) { this.wait += dt; if (this.wait < .55) return; this.plan = { ...p.think(.28), t: 0, from: this.way }; const d = this.plan.way - this.way; this.plan.turn = Math.atan2(Math.sin(d), Math.cos(d)); this.table.tell() }
      const q = this.plan; q.t += dt; const k = clamp(q.t / .9, 0, 1), s = k * k * (3 - 2 * k); this.way = q.from + q.turn * s; this.power = clamp((q.t - 1.0) / .55, 0, 1) * q.power;
      if (q.t > 1.7) { this.watch = [this.table.eye.clone(), this.table.at.clone()]; p.strike(q.way, q.power, q.sx, q.sy); this.table.sound('cue', q.power * 3); this.plan = null; this.wait = 0; this.power = 0; this.stroke = 0; this.table.tell() }
    }

    after() {
      const s = this.pool.said, p = this.pool; if (!s) return; const who = i => i ? 'Your rival' : 'You';
      let w = ''; if (s.won) w = `${s.words}. ${who(p.winner)} won!`; else if (s.took) w = `${who(s.me)} ${s.me ? 'has' : 'have'} the ${s.words}`; else if (s.words) w = s.words + (s.foul ? ` for ${p.turn ? 'your rival' : 'you'}` : ''); if (!w && p.turn !== s.me) w = p.turn ? "Your rival's turn" : 'Your turn';
      if (w) this.table.words(w); if (p.winner === null && this.mine) { const c = p.balls[0], own = p.balls.filter(b => !b.gone && p.legal(b.n)).sort((a, b) => Math.hypot(a.x - c.x, a.y - c.y) - Math.hypot(b.x - c.x, b.y - c.y))[0]; if (own) this.way = Math.atan2(own.y - c.y, own.x - c.x) + .06 }
      p.said = null; this.table.tell();
    }

    /** on: it's being played. top: it's the game on top. */
    tick(dt, on, top) {
      const p = this.pool, c = p.balls[0], turning = this.table.phase === 'turn' ? .0035 : 0, rattle = () => (Math.random() - .5) * 2 * turning;
      if (p.moving) {
        if (top) for (const [what, hard, n, hole] of p.run(dt)) { if (what === 'pot') this.fall.push({ n, hole, t: 0, x: p.balls[n].x, y: p.balls[n].y }); if (what !== 'still') this.table.sound(what, hard) } if (!p.moving) this.after();
      } else if (p.winner === null && on) {
        if (p.turn === 1) this.rival(dt);
        else { const d = this.table.down, turn = (d.has('ArrowLeft') ? 1 : 0) - (d.has('ArrowRight') ? 1 : 0); if (turn) this.way += turn * dt * (d.has('Shift') ? .05 : .55); if (d.has('ArrowUp')) this.tilt = clamp(this.tilt - dt * .6, .16, 1.1); if (d.has('ArrowDown')) this.tilt = clamp(this.tilt + dt * .6, .16, 1.1); if (d.has(' ')) this.power = Math.min(1, this.power + dt * .7) }
      }
      // Balls: where they are, how they've turned, and those that are on their way down.
      const q = new THREE.Quaternion(), ax = new THREE.Vector3(); for (const b of p.balls) {
        const m = this.meshes[b.n], d = m.userData.dark, f = this.fall.find(f => f.n === b.n); let z = HIGH + R; const w = Math.hypot(b.wx, b.wy, b.wz);
        if (w > .01 && !b.gone) { ax.set(b.wx / w, b.wz / w, -b.wy / w); m.quaternion.premultiply(q.setFromAxisAngle(ax, w * dt)) }
        if (f && b.gone) { f.t += dt; const k = Math.min(1, f.t / .12); m.position.copy(V(f.x + (f.hole.x - f.x) * k, f.y + (f.hole.y - f.y) * k, z - 4.9 * f.t * f.t)); if (f.t > .22) this.fall.splice(this.fall.indexOf(f), 1); m.visible = true; d.visible = false; continue }
        m.visible = d.visible = !b.gone; m.position.copy(V(b.x + rattle(), b.y + rattle(), z)); d.position.copy(V(b.x * 1.012, b.y * 1.016, HIGH + .0013 + b.n * 1e-5)); d.scale.set(R * 3.1, 1, R * 3.1);
      }
      // The cue and the lines.
      const aiming = !p.moving && p.winner === null; if (this.stroke !== undefined) { this.stroke += dt; if (this.stroke > .35) this.stroke = undefined }
      const dx = Math.cos(this.way), dy = Math.sin(this.way); this.cue.visible = on && (aiming || this.stroke !== undefined); if (aiming) { const back = R + .012 + this.power * .26; let near = 9; if (dx) near = Math.min(near, ((dx > 0 ? T.HL : -T.HL) + c.x) / dx); if (dy) near = Math.min(near, ((dy > 0 ? T.HW : -T.HW) + c.y) / dy); const e = clamp(.06 + .035 / Math.max(.05, near + .05), .07, .42); this.cue.position.copy(V(c.x - dx * back * Math.cos(e) - dy * -this.spin[0] * R * .45, c.y - dy * back * Math.cos(e) + dx * -this.spin[0] * R * .45, HIGH + R + this.spin[1] * R * .45 + back * Math.sin(e))); this.cue.rotation.set(0, this.way, -e, 'YXZ') }
      const own = aiming && on && this.mine, a = own && p.ahead(this.way), bar = (m, x0, y0, x1, y1, w) => { const l = Math.hypot(x1 - x0, y1 - y0); m.visible = l > .002; m.position.copy(V((x0 + x1) / 2, (y0 + y1) / 2, HIGH + .0022)); m.scale.set(l, 1, w); m.rotation.y = Math.atan2(y1 - y0, x1 - x0) };
      this.lines.forEach(m => m.visible = false); this.ring.visible = !!own; this.held.visible = own && p.hand; if (own) {
        const w = this.table.above ? .005 : .0032; if (a.far > R * 2) bar(this.lines[0], c.x + dx * R * 1.2, c.y + dy * R * 1.2, a.x - dx * R, a.y - dy * R, w); this.ring.position.copy(V(a.x, a.y, HIGH + .0024)); const bad = a.hit && !p.legal(a.hit.n); this.ring.material.color.set(bad ? '#ff5a4a' : '#fff');
        if (a.hit && !bad) { bar(this.lines[1], a.hit.x + a.nx * R, a.hit.y + a.ny * R, a.hit.x + a.nx * (R + .05 + .24 * a.full), a.hit.y + a.ny * (R + .05 + .24 * a.full), w); bar(this.lines[2], a.x + a.tx * R, a.y + a.ty * R, a.x + a.tx * (R + .16 * a.side), a.y + a.ty * (R + .16 * a.side), w) } this.held.position.copy(V(c.x, c.y, HIGH + .002));
      }
      if (on) this.table.say('power', this.power);
    }

    look(tall, eye) {
      const p = this.pool, c = p.balls[0], dx = Math.cos(this.way), dy = Math.sin(this.way), d = .84 + this.tilt * .55, to = new THREE.Vector3(); let at;
      if (p.moving) { to.copy(this.watch ? this.watch[0] : eye); to.y = Math.max(to.y, HIGH + .72); at = V(c.gone ? 0 : c.x * .5, c.gone ? 0 : c.y * .5, HIGH) } else { to.copy(V(c.x - dx * d * Math.cos(this.tilt), c.y - dy * d * Math.cos(this.tilt), HIGH + .05 + d * Math.sin(this.tilt))); at = V(c.x + dx * .42, c.y + dy * .42, HIGH + .03) }
      to.x = clamp(to.x, -2.4, 2.4); to.z = clamp(to.z, -2.4, 2.4); return { to, at, fov: tall ? 62 : 46, ease: p.moving ? 2.2 : 7 };
    }
  };
})();
