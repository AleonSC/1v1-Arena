// The garage and its table: a stand, an axle, and as many games as you like between them. Needs three.js, play/*.json and the pictures tables.py painted.
(function () {
  'use strict';
  const HIGH = .74, MID = .59, EYE = 1.28, ROOM = [-2.55, 2.55, -2.65, 2.55, 2.6], V = (x, y, z) => new THREE.Vector3(x, z, -y), clamp = (x, a, b) => Math.min(b, Math.max(a, x)), smooth = k => k * k * (3 - 2 * k);
  const UP = .24, RISE = .26, TURN = .62, SHOW = .34, DROP = .15; // how far the table rises, and how long everything takes

  // Painted by the lamp while it lay still. While it turns, every side is as bright as the way it now faces.
  const LIT = (map, side) => new THREE.ShaderMaterial({ side, uniforms: { map: { value: map }, back: { value: new THREE.Matrix3() } }, vertexShader: 'varying vec3 p; varying vec2 u; void main() { u = uv; p = (modelMatrix * vec4(position, 1.)).xyz; gl_Position = projectionMatrix * viewMatrix * vec4(p, 1.); }', fragmentShader: 'uniform sampler2D map; uniform mat3 back; varying vec3 p; varying vec2 u;\nfloat lamp(float up) { return .30 + .70 * clamp(up * 1.2 + .15, 0., 1.); }\nvoid main() { vec3 n = normalize(cross(dFdx(p), dFdy(p))); if (dot(n, cameraPosition - p) < 0.) n = -n; float k = clamp(lamp(n.y) / lamp((back * n).y), .22, 1.35); gl_FragColor = vec4(texture2D(map, u).rgb * k, 1.);\n#include <colorspace_fragment>\n}' });

  class Table {
    /** box: what it's drawn in. say(kind, data): the page is told of 'state', 'words' and 'power'. */
    constructor(box, say) {
      this.box = box; this.say = say; this.still = matchMedia('(prefers-reduced-motion: reduce)').matches; this.playing = false; this.above = false; this.down = new Set(); this.games = {}; this.halves = {}; this.inside = []; this.now = 0; this.phase = 'rest'; this.t = 0; this.turns = 0; this.held = false; this.boxes = [];
      const r = this.r = new THREE.WebGLRenderer({ antialias: true, powerPreference: 'high-performance' }), el = r.domElement; r.setPixelRatio(Math.min(2, devicePixelRatio || 1)); box.prepend(el); el.style.cssText = 'position:absolute;inset:0;width:100%;height:100%;display:block;touch-action:none'; el.tabIndex = 0; el.setAttribute('role', 'application'); el.setAttribute('aria-label', 'The games table. F flips it over, hold F to go on to the next ones, P plays.');
      const s = this.scene = new THREE.Scene(); this.cam = new THREE.PerspectiveCamera(46, 1.7, .02, 30); this.eye = V(2.1, -2.2, 1.75); this.at = V(0, 0, .6); this.fov = 50;
      this.around = new THREE.ShaderMaterial({ side: THREE.BackSide, uniforms: { map: { value: null } }, vertexShader: 'varying vec3 p; void main() { p = (modelMatrix * vec4(position, 1.)).xyz; gl_Position = projectionMatrix * viewMatrix * vec4(p, 1.); }', fragmentShader: `uniform sampler2D map; varying vec3 p; void main() { vec3 d = normalize(p - vec3(0., ${EYE}, 0.)); vec2 u = vec2(.5 + atan(d.x, -d.z) / 6.2831853, .5 + asin(clamp(d.y, -1., 1.)) / 3.14159265); gl_FragColor = textureLod(map, u, 0.);\n#include <colorspace_fragment>\n}` });
      const [x0, x1, y0, y1, h] = ROOM, room = new THREE.Mesh(new THREE.BoxGeometry(x1 - x0, h, y1 - y0), this.around); room.position.copy(V((x0 + x1) / 2, (y0 + y1) / 2, h / 2)); s.add(room);
      for (const x of [-.62, 0, .62]) { const l = new THREE.PointLight('#ffe8c6', .75, 0, 1.6); l.position.copy(V(x, 0, 1.62)); s.add(l) } s.add(new THREE.HemisphereLight('#fff6e6', '#5a665a', .8));
      this.axle = new THREE.Group(); this.axle.position.y = MID; this.slots = [0, 1].map(k => { const g = new THREE.Group(); g.rotation.x = k * Math.PI; this.axle.add(g); return g }); this.yoke = new THREE.Group(); s.add(this.axle, this.yoke);
      this.hands(el); new ResizeObserver(() => this.fit()).observe(box); this.fit(); this.last = 0; this.tick = this.tick.bind(this);
    }

    async picture(n, plain) { const t = await new THREE.TextureLoader().loadAsync(`play/${n}.jpg`); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8; if (plain) { t.generateMipmaps = false; t.minFilter = THREE.LinearFilter; t.wrapS = THREE.RepeatWrapping } return t }
    async mesh(n, side = THREE.DoubleSide) {
      const [q, map] = await Promise.all([fetch(`play/${n}.json`).then(r => { if (!r.ok) throw Error(n); return r.json() }), this.picture(n)]), g = new THREE.BufferGeometry(), p = new Float32Array(q.p.length); for (let i = 0; i < p.length; i += 3) { p[i] = q.p[i] / 1e4; p[i + 1] = q.p[i + 2] / 1e4; p[i + 2] = -q.p[i + 1] / 1e4 }
      g.setAttribute('position', new THREE.BufferAttribute(p, 3)); g.setAttribute('uv', new THREE.BufferAttribute(new Float32Array(q.u.map(v => v / 2e4)), 2)); g.setIndex(q.f); return new THREE.Mesh(g, LIT(map, side));
    }
    /** kinds: { name: [its meshes, the game that's played on it or null] } */
    async load(kinds, inside) {
      const [around, feet, yoke, lamp, ...halves] = await Promise.all([this.picture('around', true), this.mesh('feet'), this.mesh('yoke'), this.mesh('lamp'), ...Object.values(kinds).map(k => Promise.all(k[0].map(n => this.mesh(n, n.endsWith('-top') ? THREE.FrontSide : THREE.DoubleSide))))]); this.around.uniforms.map.value = around; this.scene.add(feet, this.lamp = lamp); this.yoke.add(yoke);
      const c = document.createElement('canvas'); c.width = 1024; c.height = 512; const g = c.getContext('2d'); g.drawImage(around.image, -256, 0, 1024, 512); g.drawImage(around.image, 768, 0, 1024, 512); g.fillStyle = '#fff2d2'; g.fillRect(0, 0, 1024, 14); for (const x of [-.62, .62]) { g.beginPath(); g.ellipse(((Math.atan2(0, x) / 6.2831853 + .5) * 1024) % 1024, (.5 - Math.atan2(.86, Math.abs(x)) / Math.PI) * 512, 46, 20, 0, 0, 7); g.fill() }
      const e = new THREE.CanvasTexture(c); e.mapping = THREE.EquirectangularReflectionMapping; e.colorSpace = THREE.SRGBColorSpace; this.scene.environment = e;
      Object.entries(kinds).forEach(([n, k], i) => { const h = this.halves[n] = new THREE.Group(); h.position.y = -MID; h.add(...halves[i]); h.userData.lit = halves[i]; if (k[1]) { this.games[n] = new k[1](this); h.add(this.games[n].group) } }); this.inside = inside; this.fill(); requestAnimationFrame(this.tick); this.tell();
    }

    get name() { return this.inside[this.now] }
    get game() { return this.games[this.name] || null }
    get ready() { return this.phase === 'rest' && this.playing && !!this.game }
    /** The game on top, and below it the one that comes next: whichever that is, it was always there. */
    fill() { const n = this.inside.length, top = this.slots[this.turns % 2], low = this.slots[1 - this.turns % 2]; for (const s of this.slots) while (s.children.length) s.remove(s.children[0]); top.add(this.halves[this.name]); low.add(this.halves[this.inside[(this.now + 1) % n]]) }
    tell() { this.say('state', { name: this.name, playing: this.playing, above: this.above, resting: this.phase === 'rest', inside: this.inside, game: this.game && this.game.info() }) }
    words(w) { this.say('words', w) }

    play(on) { if (this.phase !== 'rest') return; this.playing = on && !!this.game; this.down.clear(); if (this.playing) this.game.begin(); this.wake(); this.tell() }
    view(above) { this.above = above; this.tell() }
    again() { if (this.game) { this.game.again(); this.tell() } }
    /** Pressed: up it goes, and over. As long as it's held it goes on to the next one, and the next. */
    press() { this.wake(); if (this.phase !== 'rest' || !this.inside.length) { this.held = true; return } if (this.game && this.game.busy) { this.words('Wait for the balls'); return } this.held = true; if (this.still) { this.next(); this.sound('clunk', 1); this.land(); return } this.phase = 'up'; this.t = 0; this.sound('lift', 1); this.tell() }
    release() { this.held = false }
    next() { this.now = (this.now + 1) % this.inside.length; this.turns++; this.fill() }
    land() { this.phase = 'rest'; this.t = 0; this.say('name', null); if (!this.game) this.playing = false; else if (this.playing) this.game.begin(); this.words({ pool: 'Pool', hockey: 'Air hockey', foosball: 'Foosball', tennis: 'Table tennis', shuffle: 'Shuffleboard' }[this.name] + (this.game ? '' : ': only to look at here')); this.tell() }
    /** Another game, in a box the size of a matchbox. It goes into the table. */
    add(n) {
      if (this.inside.includes(n) || this.phase !== 'rest') return false; this.wake(); this.inside.splice(this.now + 1, 0, n); const m = new THREE.Mesh(new THREE.BoxGeometry(.10, .035, .065), ['#c79a62', '#c79a62', '#e0b277', '#c79a62', '#b98a52', '#b98a52'].map(c => new THREE.MeshStandardMaterial({ color: c, roughness: .8 }))); this.scene.add(m); const at = { pool: V(1.012, -.517, HIGH), hockey: V(1.06, 0, HIGH) }[this.name] || V(.95, -.4, HIGH); this.boxes.push({ m, at, t: this.still ? .9 : 0 }); this.tell(); return true;
    }

    /** Lifts, turns and drops the table. */
    turn(dt) {
      const T = this; T.t += dt; let rise = 0, a = 0, tip = 0; const n = T.inside.length;
      if (T.phase === 'up') { const k = Math.min(1, T.t / RISE); rise = smooth(k); if (k === 1) { T.phase = 'turn'; T.t = 0; T.tick0 = 0; T.say('name', T.inside[(T.now + 1) % n]) } }
      else if (T.phase === 'turn') { const k = Math.min(1, T.t / TURN), c = k * 14 | 0; rise = 1; a = Math.PI * (k < .5 ? 4 * k * k * k : 1 - Math.pow(2 - 2 * k, 3) / 2); if (c !== T.tick0) { T.tick0 = c; T.sound('tick', .5 + Math.sin(k * Math.PI)); if (Math.random() < .8 && T.inside.includes('pool')) T.sound('ball', .3 + Math.random() * 1.6) } if (k === 1) { T.next(); a = 0; T.phase = 'show'; T.t = 0; T.sound('stop', 1) } }
      else if (T.phase === 'show') { rise = 1; a = .045 * Math.sin(T.t * 26) * Math.exp(-T.t * 11); if (T.t > (T.held ? SHOW : .10)) { if (T.held) { T.phase = 'turn'; T.t = 0; T.tick0 = 0; T.say('name', T.inside[(T.now + 1) % n]) } else { T.phase = 'drop'; T.t = 0 } } }
      else if (T.phase === 'drop') { const k = Math.min(1, T.t / DROP); rise = 1 - k * k; if (k === 1) { T.sound('clunk', 1); T.bump = 0; T.land() } }
      if (T.bump !== undefined) { T.bump += dt; rise += .035 * Math.abs(Math.sin(T.bump * 22)) * Math.exp(-T.bump * 12); tip = .006 * Math.sin(T.bump * 40) * Math.exp(-T.bump * 9); if (T.bump > .6) T.bump = undefined }
      const y = MID + rise * UP; T.axle.position.y = y; T.yoke.position.y = rise * UP; T.axle.rotation.set(T.turns * Math.PI + a, 0, tip); T.angle = a; T.rise = rise;
      T.slots.forEach((s, i) => { const r = T.turns * Math.PI + a + i * Math.PI, c = Math.cos(-r), q = Math.sin(-r); for (const h of s.children) for (const m of h.userData.lit) m.material.uniforms.back.value.set(1, 0, 0, 0, c, -q, 0, q, c) });
    }

    fit() { const w = this.box.clientWidth, h = this.box.clientHeight; if (!w || !h) return; this.r.setSize(w, h, false); this.cam.aspect = w / h }
    hands(el) {
      const ray = new THREE.Raycaster(), cloth = new THREE.Plane(new THREE.Vector3(0, 1, 0), -HIGH), spot = e => { const b = el.getBoundingClientRect(); ray.setFromCamera(new THREE.Vector2((e.clientX - b.left) / b.width * 2 - 1, 1 - (e.clientY - b.top) / b.height * 2), this.cam); const p = ray.ray.intersectPlane(cloth, new THREE.Vector3()); return p && [p.x, -p.z] }; let on = false, x = 0, y = 0;
      el.addEventListener('pointerdown', e => { el.setPointerCapture(e.pointerId); el.focus({ preventScroll: true }); this.wake(); on = true; x = e.clientX; y = e.clientY; if (this.ready) this.game.point('down', spot(e), 0, 0, e.pointerType === 'touch') });
      el.addEventListener('pointermove', e => { const dx = e.clientX - x, dy = e.clientY - y; x = e.clientX; y = e.clientY; if (this.ready) this.game.point(on ? 'drag' : 'over', spot(e), dx, dy, e.pointerType === 'touch') });
      for (const t of ['pointerup', 'pointercancel']) el.addEventListener(t, () => { on = false; if (this.ready) this.game.point('up') });
      el.addEventListener('blur', () => { this.down.clear(); if (this.game && this.game.power) this.game.power = 0 });
    }
    /** Keys, whatever on the page has the focus. */
    key(k, on) { if (on) this.down.add(k); else { if (this.ready && this.down.has(k)) this.game.let(k); this.down.delete(k) } }

    wake() { try { this.ears = this.ears || new (self.AudioContext || self.webkitAudioContext)(); this.ears.resume(); if (!this.hiss) { const b = this.hiss = this.ears.createBuffer(1, 12000, this.ears.sampleRate), d = b.getChannelData(0); for (let i = 0; i < d.length; i++) d[i] = Math.random() * 2 - 1 } } catch (e) { } }
    sound(what, hard) {
      const a = this.ears; if (!a || a.state !== 'running') return; const t = a.currentTime, tone = (f, long, kind, v, to = .55) => { const o = a.createOscillator(), g = a.createGain(); o.type = kind; o.frequency.setValueAtTime(f, t); o.frequency.exponentialRampToValueAtTime(f * to, t + long); g.gain.setValueAtTime(v, t); g.gain.exponentialRampToValueAtTime(.0008, t + long); o.connect(g).connect(a.destination); o.start(t); o.stop(t + long + .02) };
      const noise = (f, long, v, q = 1) => { const o = a.createBufferSource(), w = a.createBiquadFilter(), g = a.createGain(); o.buffer = this.hiss; o.loop = true; w.type = 'bandpass'; w.frequency.value = f; w.Q.value = q; g.gain.setValueAtTime(v, t); g.gain.exponentialRampToValueAtTime(.0008, t + long); o.connect(w).connect(g).connect(a.destination); o.start(t, Math.random() * .1); o.stop(t + long + .02) }, v = clamp(hard / 4, .02, 1) * .5;
      ({ ball: () => tone(2100 * (1 + hard * .03), .05, 'triangle', v * .5), cue: () => tone(900, .07, 'triangle', v), rail: () => tone(150, .11, 'sine', v), pot: () => tone(95, .28, 'sine', v), tick: () => { noise(1500, .035, .10 * hard, 3); tone(320, .03, 'square', .02 * hard) }, lift: () => { tone(110, .24, 'sine', .22, 1.8); noise(700, .22, .07) }, stop: () => { tone(170, .09, 'sine', .25); noise(900, .06, .16) }, clunk: () => { tone(74, .30, 'sine', .7); noise(380, .13, .5); tone(210, .08, 'triangle', .2) }, box: () => { for (let i = 0; i < 5; i++) setTimeout(() => this.sound('tick', 1.3 - i * .2), 70 * i) }, hit: () => { tone(620, .06, 'triangle', v * 1.3); noise(2400, .03, v * .5) }, wall: () => { tone(420, .05, 'triangle', v * .9); noise(1800, .03, v * .4) }, goal: () => { tone(90, .35, 'sine', .5); noise(500, .25, .3); tone(520, .4, 'square', .05, 1.5) } })[what]();
    }

    tick(now) {
      requestAnimationFrame(this.tick); const dt = Math.min(.05, this.last ? (now - this.last) / 1000 : .016); this.last = now; if (!this.box.clientWidth) return; this.turn(dt); for (const [n, g] of Object.entries(this.games)) g.tick(dt, this.ready && g === this.game, n === this.name);
      this.boxes = this.boxes.filter(b => { b.t += dt; const k = Math.min(1, b.t / .75), s = 1 - .45 * k; b.m.position.copy(b.at); b.m.position.y += k < 1 ? .62 * (1 - k * k) : -(b.t - .75) * 1.1; b.m.rotation.set(k * 2.2, k * 5, k * 1.1); b.m.scale.setScalar(s); if (k === 1 && !b.heard) { b.heard = true; this.sound('box', 1) } if (b.t < .93) return true; this.scene.remove(b.m); this.fill(); return false });
      // Who looks from where.
      const wide = this.cam.aspect, tall = wide < 1.1, eye = this.eye, at = this.at; let look; if (this.ready && this.above) { const l = 2.42, w = 1.42, far = 1.82; look = { to: V(0, 0, HIGH + far), at: V(0, 0, HIGH), fov: 2 * Math.atan((tall ? Math.max(l / 2, w / 2 / wide) : Math.max(w / 2, l / 2 / wide)) / far) * 180 / Math.PI, up: tall ? 2 : 1, ease: 9 } } else if (this.ready) look = this.game.look(tall, eye, dt); else look = { to: tall ? V(2.0, -2.35, 1.95) : V(1.75, -2.05, 1.72), at: V(tall ? .05 : .12, 0, tall ? .55 : .60 + this.rise * .12), fov: tall ? 68 : 54, up: 0, ease: 5 };
      const jump = (look.up || 0) !== (this.up || 0) || !this.shown || this.still, s = jump ? 1 : 1 - Math.exp(-dt * look.ease); this.up = look.up || 0; this.shown = true; eye.lerp(look.to, s); at.lerp(look.at, s); this.fov += (look.fov - this.fov) * s; const c = this.cam; c.fov = this.fov; c.up.set(this.up === 2 ? 1 : 0, this.up ? 0 : 1, this.up === 1 ? -1 : 0); c.position.copy(eye); c.lookAt(at); c.updateProjectionMatrix(); this.lamp.visible = !this.up; this.r.render(this.scene, c); this.frames = (this.frames || 0) + 1;
    }
  }
  // A soft shadow, for what moves.
  let soft; const shadow = () => { if (!soft) { const c = document.createElement('canvas'); c.width = c.height = 64; const g = c.getContext('2d'), k = g.createRadialGradient(32, 32, 0, 32, 32, 32); k.addColorStop(0, 'rgba(0,0,0,.85)'); k.addColorStop(.42, 'rgba(0,0,0,.55)'); k.addColorStop(1, 'rgba(0,0,0,0)'); g.fillStyle = k; g.fillRect(0, 0, 64, 64); soft = [new THREE.PlaneGeometry(1, 1).rotateX(-Math.PI / 2), new THREE.MeshBasicMaterial({ map: new THREE.CanvasTexture(c), transparent: true, depthWrite: false })] } const m = new THREE.Mesh(...soft); m.renderOrder = 1; return m };
  Object.assign(self, { Table, FLIP: { V, clamp, HIGH, shadow } });
})();
