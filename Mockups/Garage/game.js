// The pool table on the page: what pool.js works out, in the light that garage.py painted. Needs three.js, pool.js and the three meshes.
(function () {
  'use strict';
  const T = TABLE, R = T.R, HIGH = .74, EYE = 1.28, ROOM = [-2.55, 2.55, -2.65, 2.55, 2.6]; // the garage round the table: x and y from where to where, and how high. EYE: where its picture was taken from
  const TINT = ['#f3efe4', '#f2b01e', '#1d4fae', '#cf2f2a', '#5b2f8f', '#ea7220', '#1c7f4a', '#7c1f2e', '#151517'], V = (x, y, z) => new THREE.Vector3(x, z, -y), clamp = (x, a, b) => Math.min(b, Math.max(a, x));

  const face = n => { // a ball's picture: its band, and its number on two sides
    const c = document.createElement('canvas'); c.width = 512; c.height = 256; const g = c.getContext('2d'), col = TINT[n > 8 ? n - 8 : n]; g.fillStyle = n > 8 ? TINT[0] : col; g.fillRect(0, 0, 512, 256); if (n > 8) { g.fillStyle = col; g.fillRect(0, 62, 512, 132) }
    if (n) for (const x of [128, 384]) { g.fillStyle = '#f7f4ea'; g.beginPath(); g.ellipse(x, 128, 36, 36, 0, 0, 7); g.fill(); g.fillStyle = '#141416'; g.font = '700 42px Rubik, sans-serif'; g.textAlign = 'center'; g.textBaseline = 'middle'; g.fillText(n, x, 131); if (n === 6 || n === 9) g.fillRect(x - 12, 150, 24, 4) }
    else for (const [x, y] of [[128, 128], [384, 128], [256, 128], [2, 128], [200, 10], [300, 246]]) { g.fillStyle = '#c8322c'; g.beginPath(); g.arc(x, y, 7, 0, 7); g.fill() }
    const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8; return t;
  };

  class PoolGame {
    /** box: what it's drawn in. say(kind, data): the page is told of 'state' and 'words'. */
    constructor(box, say) {
      this.box = box; this.say = say; this.pool = new Pool(Date.now() & 0xffff); this.friend = false; this.above = false; this.way = 0; this.tilt = .34; this.power = 0; this.spin = [0, 0]; this.look = null; this.wait = 0; this.plan = null; this.fall = []; this.still = matchMedia('(prefers-reduced-motion: reduce)').matches;
      const r = this.r = new THREE.WebGLRenderer({ antialias: true, powerPreference: 'high-performance' }); r.setPixelRatio(Math.min(2, devicePixelRatio || 1)); box.prepend(r.domElement); r.domElement.style.cssText = 'position:absolute;inset:0;width:100%;height:100%;display:block;touch-action:none;cursor:grab'; r.domElement.setAttribute('aria-label', 'Pool table. Left and right turn the cue, hold Space for power.'); r.domElement.tabIndex = 0;
      const s = this.scene = new THREE.Scene(); this.cam = new THREE.PerspectiveCamera(46, 1.7, .02, 30); this.eye = V(-2, 0, 1.6); this.at = V(0, 0, HIGH); this.load = new THREE.TextureLoader();
      // The room: its picture, thrown from the inside onto walls, floor and ceiling.
      this.around = new THREE.ShaderMaterial({ side: THREE.BackSide, uniforms: { map: { value: null } }, vertexShader: 'varying vec3 p; void main() { p = (modelMatrix * vec4(position, 1.)).xyz; gl_Position = projectionMatrix * viewMatrix * vec4(p, 1.); }', fragmentShader: `uniform sampler2D map; varying vec3 p; void main() { vec3 d = normalize(p - vec3(0., ${EYE}, 0.)); vec2 u = vec2(.5 + atan(d.x, -d.z) / 6.2831853, .5 + asin(clamp(d.y, -1., 1.)) / 3.14159265); gl_FragColor = textureLod(map, u, 0.); #include <colorspace_fragment>\n }`.replace('; #include', ';\n#include') });
      const [x0, x1, y0, y1, h] = ROOM, room = new THREE.Mesh(new THREE.BoxGeometry(x1 - x0, h, y1 - y0), this.around); room.position.copy(V((x0 + x1) / 2, (y0 + y1) / 2, h / 2)); s.add(room);
      this.mats = {}; for (const n of ['top', 'sides', 'lamp']) {
        const q = MESH[n], g = new THREE.BufferGeometry(), p = new Float32Array(q.p.length); for (let i = 0; i < p.length; i += 3) { p[i] = q.p[i] / 1e4; p[i + 1] = q.p[i + 2] / 1e4; p[i + 2] = -q.p[i + 1] / 1e4 }
        g.setAttribute('position', new THREE.BufferAttribute(p, 3)); g.setAttribute('uv', new THREE.BufferAttribute(new Float32Array(q.u.map(v => v / 2e4)), 2)); g.setIndex(q.f); this.mats[n] = new THREE.MeshBasicMaterial({ side: n === 'top' ? THREE.FrontSide : THREE.DoubleSide }); const m = this[n] = new THREE.Mesh(g, this.mats[n]); s.add(m);
      }
      for (const x of [-.62, 0, .62]) { const l = new THREE.PointLight('#ffe8c6', .75, 0, 1.6); l.position.copy(V(x, 0, 1.62)); s.add(l) } s.add(new THREE.HemisphereLight('#fff6e6', '#5a665a', .8));
      const soft = document.createElement('canvas'); soft.width = soft.height = 64; const g = soft.getContext('2d'), k = g.createRadialGradient(32, 32, 0, 32, 32, 32); k.addColorStop(0, 'rgba(0,0,0,.85)'); k.addColorStop(.42, 'rgba(0,0,0,.55)'); k.addColorStop(1, 'rgba(0,0,0,0)'); g.fillStyle = k; g.fillRect(0, 0, 64, 64);
      const dark = new THREE.MeshBasicMaterial({ map: new THREE.CanvasTexture(soft), transparent: true, depthWrite: false }), ball = new THREE.SphereGeometry(R, 40, 28), flat = new THREE.PlaneGeometry(1, 1).rotateX(-Math.PI / 2);
      this.ballMat = []; this.meshes = this.pool.balls.map((b, n) => { const m = new THREE.Mesh(ball, this.ballMat[n] = new THREE.MeshPhysicalMaterial({ map: face(n), roughness: .16, clearcoat: 1, clearcoatRoughness: .04, envMapIntensity: .9 })); m.quaternion.setFromEuler(new THREE.Euler(n * 1.3, n * 2.1, n * .7)); const d = m.userData.dark = new THREE.Mesh(flat, dark); d.renderOrder = 1; s.add(m, d); return m });
      // The cue, and what helps to aim.
      const cue = this.cue = new THREE.Group(), part = (a, b, ra, rb, col, rough = .35) => { const m = new THREE.Mesh(new THREE.CylinderGeometry(ra, rb, b - a, 20).rotateZ(Math.PI / 2), new THREE.MeshStandardMaterial({ color: col, roughness: rough, envMapIntensity: .8 })); m.position.x = -(a + b) / 2; cue.add(m) };
      part(0, .005, .0058, .006, '#2f6fc0', .9); part(.005, .022, .006, .0064, '#f2eee4'); part(.022, .66, .0064, .0106, '#d9b27a'); part(.66, .80, .0106, .0116, '#4e2f1d'); part(.80, 1.02, .0118, .0128, '#26262b', .9); part(1.02, 1.28, .0128, .0142, '#4e2f1d'); part(1.28, 1.31, .0144, .0144, '#111113', .8); cue.children.forEach(m => m.scale.x = -1); s.add(cue);
      const white = o => new THREE.MeshBasicMaterial({ color: '#fff', transparent: true, opacity: o, depthWrite: false }); this.lines = [.62, .8, .4].map(o => { const m = new THREE.Mesh(flat, white(o)); m.renderOrder = 2; s.add(m); return m }); this.ring = new THREE.Mesh(new THREE.RingGeometry(R * .9, R, 40).rotateX(-Math.PI / 2), white(.85)); this.ring.renderOrder = 2; s.add(this.ring); this.held = new THREE.Mesh(new THREE.RingGeometry(R * 1.35, R * 1.6, 40).rotateX(-Math.PI / 2), white(.9)); this.held.renderOrder = 2; s.add(this.held);
      this.hands(r.domElement); new ResizeObserver(() => this.fit()).observe(box); this.fit(); this.last = 0; this.on = false; this.tick = this.tick.bind(this); this.tell();
    }

    /** Which garage it's in. */
    dress(look) {
      if (look === this.look) return Promise.resolve(); this.look = look; const get = n => new Promise((ok, no) => this.load.load(`play/${look}-${n}.jpg`, t => { t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8; ok(t) }, undefined, no));
      return Promise.all(['around', 'top', 'sides', 'lamp'].map(get)).then(([a, ...rest]) => {
        if (look !== this.look) return; a.generateMipmaps = false; a.minFilter = THREE.LinearFilter; a.wrapS = THREE.RepeatWrapping; this.around.uniforms.map.value = a; ['top', 'sides', 'lamp'].forEach((n, i) => { this.mats[n].map = rest[i]; this.mats[n].needsUpdate = true });
        const c = document.createElement('canvas'); c.width = 1024; c.height = 512; const g = c.getContext('2d'); g.drawImage(a.image, -256, 0, 1024, 512); g.drawImage(a.image, 768, 0, 1024, 512); g.fillStyle = '#fff2d2'; for (const x of [-.62, 0, .62]) { const u = Math.atan2(0, x) / 6.2831853 + .5, v = .5 - Math.atan2(.86, Math.abs(x)) / Math.PI; if (x) { g.beginPath(); g.ellipse((u * 1024) % 1024, v * 512, 46, 20, 0, 0, 7); g.fill() } else g.fillRect(0, 0, 1024, 14) }
        const e = new THREE.CanvasTexture(c); e.mapping = THREE.EquirectangularReflectionMapping; e.colorSpace = THREE.SRGBColorSpace; this.scene.environment = e;
      });
    }

    fit() { const w = this.box.clientWidth, h = this.box.clientHeight; if (!w || !h) return; this.r.setSize(w, h, false); this.cam.aspect = w / h; this.cam.updateProjectionMatrix() }
    play(on) { if (on && !this.on) { this.last = 0; requestAnimationFrame(this.tick) } this.on = on }
    get mine() { return !this.pool.moving && this.pool.winner === null && !this.plan && (this.friend || this.pool.turn === 0) }
    tell() { const p = this.pool; this.say('state', { turn: p.turn, group: p.group, balls: p.balls.map(b => b.gone), winner: p.winner, hand: p.hand, mine: this.mine, moving: p.moving, friend: this.friend, above: this.above, opening: p.opening }) }
    again(friend = this.friend) { this.friend = friend; this.pool.rack(0); this.plan = null; this.power = 0; this.fall = []; this.way = 0; this.wait = 0; this.spin = [0, 0]; for (const m of this.meshes) m.visible = true; this.say('words', friend ? 'Player 1 breaks' : 'You break'); this.tell() }
    view(above) { this.above = above; this.tell() }
    shoot(power) { if (!this.mine || power < .03) return; const p = this.pool; this.watch = [this.eye.clone(), this.at.clone()]; p.strike(this.way, power, this.spin[0], this.spin[1]); this.sound('cue', power * 3); this.power = 0; this.spin = [0, 0]; this.stroke = 0; this.tell() }

    hands(el) {
      const ray = new THREE.Raycaster(), cloth = new THREE.Plane(new THREE.Vector3(0, 1, 0), -HIGH), spot = e => { const b = el.getBoundingClientRect(); ray.setFromCamera(new THREE.Vector2((e.clientX - b.left) / b.width * 2 - 1, 1 - (e.clientY - b.top) / b.height * 2), this.cam); const p = ray.ray.intersectPlane(cloth, new THREE.Vector3()); return p && [p.x, -p.z] };
      let how = null, x = 0, y = 0;
      el.addEventListener('pointerdown', e => { el.setPointerCapture(e.pointerId); el.focus({ preventScroll: true }); this.wake(); x = e.clientX; y = e.clientY; const p = spot(e), c = this.pool.balls[0]; how = this.mine && this.pool.hand && p && Math.hypot(p[0] - c.x, p[1] - c.y) < R * 3.2 ? 'ball' : 'aim'; el.style.cursor = 'grabbing'; if (how === 'aim' && this.above) aim(e) });
      const aim = e => { const p = spot(e), c = this.pool.balls[0]; if (p && this.mine && Math.hypot(p[0] - c.x, p[1] - c.y) > R) this.way = Math.atan2(p[1] - c.y, p[0] - c.x) };
      el.addEventListener('pointermove', e => { if (!how) return; const dx = e.clientX - x, dy = e.clientY - y; x = e.clientX; y = e.clientY; if (how === 'ball') { const p = spot(e); if (p) this.pool.place(...p) } else if (this.above) aim(e); else { if (this.mine) this.way -= dx * .0032; this.tilt = clamp(this.tilt + dy * .003, .16, 1.1) } });
      for (const t of ['pointerup', 'pointercancel']) el.addEventListener(t, () => { how = null; el.style.cursor = 'grab' });
      const down = this.down = new Set(); el.addEventListener('keydown', e => { if (!['ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown', ' ', 'v', 'Shift'].includes(e.key)) return; if (e.key !== 'Shift') e.preventDefault(); this.wake(); if (e.key === 'v' && !e.repeat) this.view(!this.above); down.add(e.key) });
      el.addEventListener('keyup', e => { if (e.key === ' ' && down.has(' ')) this.shoot(this.power); down.delete(e.key) }); el.addEventListener('blur', () => { down.clear(); this.power = 0 });
    }

    wake() { try { this.ears = this.ears || new (self.AudioContext || self.webkitAudioContext)(); this.ears.resume() } catch (e) { } }
    sound(what, hard) {
      const a = this.ears; if (!a || a.state !== 'running') return; const t = a.currentTime, g = a.createGain(), v = clamp(hard / 4, .02, 1) * .5, o = a.createOscillator(), [f, long, kind] = { ball: [2100, .05, 'triangle'], cue: [900, .07, 'triangle'], rail: [150, .11, 'sine'], pot: [95, .28, 'sine'] }[what]; o.type = kind; o.frequency.setValueAtTime(f * (1 + hard * .03), t); o.frequency.exponentialRampToValueAtTime(f * .55, t + long); g.gain.setValueAtTime(v * (what === 'ball' ? .5 : 1), t); g.gain.exponentialRampToValueAtTime(.0008, t + long); o.connect(g).connect(a.destination); o.start(t); o.stop(t + long + .02);
    }

    rival(dt) { // looks, turns the cue, draws back, shoots
      const p = this.pool; if (!this.plan) { this.wait += dt; if (this.wait < .55) return; this.plan = { ...p.think(.28), t: 0, from: this.way }; const d = this.plan.way - this.way; this.plan.turn = Math.atan2(Math.sin(d), Math.cos(d)); this.tell() }
      const q = this.plan; q.t += dt; const k = clamp(q.t / .9, 0, 1), s = k * k * (3 - 2 * k); this.way = q.from + q.turn * s; this.power = clamp((q.t - 1.0) / .55, 0, 1) * q.power;
      if (q.t > 1.7) { this.watch = [this.eye.clone(), this.at.clone()]; p.strike(q.way, q.power, q.sx, q.sy); this.sound('cue', q.power * 3); this.plan = null; this.wait = 0; this.power = 0; this.stroke = 0; this.tell() }
    }

    after() {
      const s = this.pool.said, p = this.pool; if (!s) return; const who = i => this.friend ? `Player ${i + 1}` : i ? 'Your rival' : 'You';
      let w = ''; if (s.won) w = `${s.words}. ${p.winner || this.friend ? `${who(p.winner)} won` : 'You won'}!`; else if (s.took) w = `${who(s.me)} ${s.me || this.friend ? 'has' : 'have'} the ${s.words}`; else if (s.words) w = s.words + (s.foul ? ` for ${who(p.turn).replace(/^Y/, 'y')}` : ''); if (!w && p.turn !== s.me) w = p.turn === 0 && !this.friend ? 'Your turn' : `${who(p.turn)}${p.turn && !this.friend ? "'s turn" : "'s turn"}`;
      if (w) this.say('words', w); if (p.winner === null && this.mine) { const c = p.balls[0], own = p.balls.filter(b => !b.gone && p.legal(b.n)).sort((a, b) => Math.hypot(a.x - c.x, a.y - c.y) - Math.hypot(b.x - c.x, b.y - c.y))[0]; if (own) this.way = Math.atan2(own.y - c.y, own.x - c.x) + .06 }
      p.said = null; this.tell();
    }

    tick(now) {
      if (!this.on) return; requestAnimationFrame(this.tick); const dt = Math.min(.05, this.last ? (now - this.last) / 1000 : .016); this.last = now; const p = this.pool, c = p.balls[0];
      if (p.moving) {
        for (const [what, hard, n, hole] of p.run(dt)) { if (what === 'pot') this.fall.push({ n, hole, t: 0, x: p.balls[n].x, y: p.balls[n].y }); if (what !== 'still') this.sound(what, hard) } if (!p.moving) this.after();
      } else if (p.winner === null) {
        if (!this.friend && p.turn === 1) this.rival(dt);
        else { const d = this.down, turn = (d.has('ArrowLeft') ? 1 : 0) - (d.has('ArrowRight') ? 1 : 0); if (turn) this.way += turn * dt * (d.has('Shift') ? .05 : .55); if (d.has('ArrowUp')) this.tilt = clamp(this.tilt - dt * .6, .16, 1.1); if (d.has('ArrowDown')) this.tilt = clamp(this.tilt + dt * .6, .16, 1.1); if (d.has(' ')) this.power = Math.min(1, this.power + dt * .7) }
      }
      // Balls: where they are, how they've turned, and those that are on their way down.
      const q = new THREE.Quaternion(), ax = new THREE.Vector3(); for (const b of p.balls) {
        const m = this.meshes[b.n], d = m.userData.dark, f = this.fall.find(f => f.n === b.n); let z = HIGH + R; const w = Math.hypot(b.wx, b.wy, b.wz);
        if (w > .01 && !b.gone) { ax.set(b.wx / w, b.wz / w, -b.wy / w); m.quaternion.premultiply(q.setFromAxisAngle(ax, w * dt)) }
        if (f && b.gone) { f.t += dt; const k = Math.min(1, f.t / .12); m.position.copy(V(f.x + (f.hole.x - f.x) * k, f.y + (f.hole.y - f.y) * k, z - 4.9 * f.t * f.t)); if (f.t > .22) this.fall.splice(this.fall.indexOf(f), 1); m.visible = true; d.visible = false; continue }
        m.visible = d.visible = !b.gone; m.position.copy(V(b.x, b.y, z)); d.position.copy(V(b.x * 1.012, b.y * 1.016, HIGH + .0013 + b.n * 1e-5)); d.scale.set(R * 3.1, 1, R * 3.1);
      }
      // The cue and the lines.
      const aiming = !p.moving && p.winner === null; if (this.stroke !== undefined) { this.stroke += dt; if (this.stroke > .35) this.stroke = undefined }
      const dx = Math.cos(this.way), dy = Math.sin(this.way); this.cue.visible = aiming || this.stroke !== undefined; if (aiming) { const back = R + .012 + this.power * .26; let near = 9; if (dx) near = Math.min(near, ((dx > 0 ? T.HL : -T.HL) + c.x) / dx); if (dy) near = Math.min(near, ((dy > 0 ? T.HW : -T.HW) + c.y) / dy); const e = clamp(.06 + .035 / Math.max(.05, near + .05), .07, .42); this.cue.position.copy(V(c.x - dx * back * Math.cos(e) - dy * -this.spin[0] * R * .45, c.y - dy * back * Math.cos(e) + dx * -this.spin[0] * R * .45, HIGH + R + this.spin[1] * R * .45 + back * Math.sin(e))); this.cue.rotation.set(0, this.way, -e, 'YXZ') }
      const own = aiming && this.mine, a = own && p.ahead(this.way), bar = (m, x0, y0, x1, y1, w) => { const l = Math.hypot(x1 - x0, y1 - y0); m.visible = l > .002; m.position.copy(V((x0 + x1) / 2, (y0 + y1) / 2, HIGH + .0022)); m.scale.set(l, 1, w); m.rotation.y = Math.atan2(y1 - y0, x1 - x0) };
      this.lines.forEach(m => m.visible = false); this.ring.visible = !!own; this.held.visible = own && p.hand; if (own) {
        const w = this.above ? .005 : .0032; if (a.far > R * 2) bar(this.lines[0], c.x + dx * R * 1.2, c.y + dy * R * 1.2, a.x - dx * R, a.y - dy * R, w); this.ring.position.copy(V(a.x, a.y, HIGH + .0024)); const bad = a.hit && !p.legal(a.hit.n); this.ring.material.color.set(bad ? '#ff5a4a' : '#fff');
        if (a.hit && !bad) { bar(this.lines[1], a.hit.x + a.nx * R, a.hit.y + a.ny * R, a.hit.x + a.nx * (R + .05 + .24 * a.full), a.hit.y + a.ny * (R + .05 + .24 * a.full), w); bar(this.lines[2], a.x + a.tx * R, a.y + a.ty * R, a.x + a.tx * (R + .16 * a.side), a.y + a.ty * (R + .16 * a.side), w) } this.held.position.copy(V(c.x, c.y, HIGH + .002));
      }
      // Who looks from where.
      const wide = this.cam.aspect, eye = this.eye, at = this.at, to = new THREE.Vector3(), goal = new THREE.Vector3(); let up = 0;
      if (this.above) { const tall = wide < 1.1, far = Math.max(tall ? 1.42 / .85 : 1.42 / .85, (tall ? 2.42 : 2.42) / .85 / (tall ? 1 : wide)) ; to.copy(V(0, 0, HIGH + Math.min(far, 1.82))); goal.copy(V(0, 0, HIGH)); up = tall ? 2 : 1; this.cam.fov = 2 * Math.atan((tall ? Math.max(2.42 / 2, 1.42 / 2 / wide) : Math.max(1.42 / 2, 2.42 / 2 / wide)) / Math.min(far, 1.82)) * 180 / Math.PI }
      else { this.cam.fov = wide < 1.1 ? 62 : 46; const d = .84 + this.tilt * .55; if (p.moving) { to.copy(this.watch ? this.watch[0] : eye); to.y = Math.max(to.y, HIGH + .72); goal.copy(V(c.gone ? 0 : c.x * .5, c.gone ? 0 : c.y * .5, HIGH)); } else { to.copy(V(c.x - dx * d * Math.cos(this.tilt), c.y - dy * d * Math.cos(this.tilt), HIGH + .05 + d * Math.sin(this.tilt))); goal.copy(V(c.x + dx * .42, c.y + dy * .42, HIGH + .03)) } to.x = clamp(to.x, -2.4, 2.4); to.z = clamp(to.z, -2.4, 2.4) }
      const jump = up !== this.up || !this.shown; this.up = up; this.shown = true; const s = jump || this.still ? 1 : 1 - Math.exp(-dt * (p.moving ? 2.2 : 9)); eye.lerp(to, s); at.lerp(goal, s); this.cam.up.set(up === 2 ? 1 : 0, up ? 0 : 1, up === 1 ? -1 : 0); this.cam.position.copy(eye); this.cam.lookAt(at); this.cam.updateProjectionMatrix(); this.lamp.visible = !this.above; this.r.render(this.scene, this.cam); this.frames = (this.frames || 0) + 1; this.say('power', this.power);
    }
  }
  self.PoolGame = PoolGame;
})();
