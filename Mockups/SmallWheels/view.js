// Small Wheels: the picture. Two hands on fingerboards, the course, the paint they leave on it, and a camera behind each hand.
// The rules look from above with z up the page; three.js has z the other way round, so W() turns it.
const View = (() => {
const T = THREE, { Rules, Park, Spots, stand } = Sim, { Ink, Players, Light, Deep } = Art;
const WX = 61, WZ = 45, W = (p, y = 0) => new T.Vector3(p.x, p.y + y, -p.z), clamp = T.MathUtils.clamp, lerp = T.MathUtils.lerp, ease = (s, dt) => 1 - Math.exp(-s * dt);
const steps = new T.DataTexture(new Uint8Array([120, 190, 255]), 3, 1, T.LuminanceFormat); steps.minFilter = steps.magFilter = T.NearestFilter; steps.needsUpdate = true;
const toon = o => new T.MeshToonMaterial({ gradientMap: steps, ...o });
const picture = c => { const t = new T.CanvasTexture(c); t.anisotropy = 8; return t; };

// Ink lines: the same shape again, a little fatter, seen from inside
const inkMat = new T.ShaderMaterial({ side: T.BackSide, uniforms: { w: { value: .007 } },
  vertexShader: 'attribute vec3 out3; uniform float w; void main(){ vec4 p = modelViewMatrix * vec4(position,1.); vec3 n = normalize(normalMatrix * out3); p.xyz += n * w * clamp(-p.z, 2.5, 30.); gl_Position = projectionMatrix * p; }',
  fragmentShader: 'void main(){ gl_FragColor = vec4(.09,.063,.12,1.); }' });
function outward(geo) { // normals shared by all corners at one point, so that the ink has no gaps
  if (geo.attributes.out3) return geo;
  const p = geo.attributes.position, n = geo.attributes.normal, sum = {}, key = i => [p.getX(i), p.getY(i), p.getZ(i)].map(v => Math.round(v * 500)).join();
  for (let i = 0; i < p.count; i++) { const s = sum[key(i)] ||= new T.Vector3(); s.add(new T.Vector3(n.getX(i), n.getY(i), n.getZ(i))); }
  const o = new Float32Array(p.count * 3); for (let i = 0; i < p.count; i++) sum[key(i)].clone().normalize().toArray(o, i * 3);
  geo.setAttribute('out3', new T.BufferAttribute(o, 3)); return geo;
}
function shape(geo, mat, parent, ink = true) {
  const m = new T.Mesh(geo, typeof mat === 'string' ? toon({ color: mat }) : mat); m.castShadow = true;
  if (ink) m.add(new T.Mesh(outward(geo), inkMat));
  parent?.add(m); return m;
}
const capsule = (r, l, r2 = r) => { const p = []; for (let i = 0; i <= 6; i++) { const a = -Math.PI / 2 + i * Math.PI / 12; p.push(new T.Vector2(Math.cos(a) * r, Math.sin(a) * r)); } for (let i = 0; i <= 6; i++) { const a = i * Math.PI / 12; p.push(new T.Vector2(Math.cos(a) * r2, l + Math.sin(a) * r2)); } p[0].x = p[p.length - 1].x = 0; return new T.LatheGeometry(p, 14); };
const up = new T.Vector3(0, 1, 0), v1 = new T.Vector3(), v2 = new T.Vector3();
function bone(m, a, b) { m.position.copy(a); m.quaternion.setFromUnitVectors(up, v1.subVectors(b, a).normalize()); }

// ------------------------------------------------------------ one hand and its board
class Rider {
  constructor(p, scene) {
    this.p = p; this.root = new T.Group(); this.tilt = new T.Group(); this.root.add(this.tilt); scene.add(this.root);
    // The board
    const geo = new T.BoxGeometry(.5, .06, 1.9, 8, 1, 28), q = geo.attributes.position;
    for (let i = 0; i < q.count; i++) { const z = q.getZ(i), a = Math.abs(z), r = .25, past = Math.max(0, a - (.95 - r)); q.setX(i, q.getX(i) * Math.max(.05, Math.sqrt(Math.max(0, 1 - (past / r) ** 2)))); q.setY(i, q.getY(i) + Math.max(0, a - .58) ** 2 * 1.25); }
    geo.computeVertexNormals();
    const wood = toon({ color: '#ffcf8a' }), grip = toon({ color: '#2b2333' }), under = toon({ map: picture(Art.deck(p)) });
    this.board = new T.Group(); this.tilt.add(this.board);
    const deck = shape(geo, [wood, wood, grip, under, wood, wood], this.board); deck.position.y = .26;
    for (const z of [-.5, .5]) {
      shape(new T.BoxGeometry(.4, .07, .12), '#d9d5e6', this.board).position.set(0, .17, z);
      for (const x of [-.22, .22]) { const w = shape(new T.CylinderGeometry(.1, .1, .11, 14), p ? '#c6ff4d' : '#ffe14a', this.board); w.rotation.z = Math.PI / 2; w.position.set(x, .1, z); }
    }
    // The hand: x is its back, z runs from the index finger to the pinky
    const skin = toon({ color: p ? '#f2b48c' : '#9c5f3d' }), glove = toon({ color: Players[p] }), nail = toon({ color: p ? '#c6ff4d' : '#ffe14a' }), sleeve = toon({ color: p ? '#26304f' : '#3a2145' });
    this.hand = new T.Group(); this.tilt.add(this.hand);
    const palm = shape(new T.SphereGeometry(1, 20, 14), glove, this.hand); palm.scale.set(.24, .46, .44); palm.position.set(0, .4, 0);
    const knuckles = shape(capsule(.17, .52), glove, this.hand); knuckles.rotation.x = Math.PI / 2; knuckles.position.set(.03, .1, -.26);
    const wrist = shape(new T.CylinderGeometry(.24, .23, .3, 16), skin, this.hand); wrist.position.y = .84;
    const hem = shape(new T.CylinderGeometry(.33, .31, .2, 18), glove, this.hand); hem.position.y = 1;
    const arm = shape(new T.CylinderGeometry(.46, .34, .75, 18), sleeve, this.hand); arm.position.y = 1.42;
    const cut = shape(new T.CylinderGeometry(.47, .47, .1, 18), glove, this.hand); cut.position.y = 1.82;
    const stamp = Art.canvas(256, 256); stamp[1].translate(128, 128); Art.mark(stamp[1], p ? 'bolt' : 'crown', 0, 0, 78, '#fff');
    const badge = new T.Mesh(new T.PlaneGeometry(.46, .46), new T.MeshBasicMaterial({ map: picture(stamp[0]), transparent: true, side: T.DoubleSide })); badge.rotation.y = Math.PI / 2; badge.position.set(.262, .43, 0); this.hand.add(badge);
    const L = .47; this.L = L;
    this.fingers = [0, 1].map(() => ({ a: shape(capsule(.135, L, .125), skin, this.hand), b: shape(capsule(.125, L - .1, .105), skin, this.hand), n: shape(new T.SphereGeometry(.07, 10, 8), nail, this.hand) }));
    this.fingers.forEach(f => { f.band = shape(new T.CylinderGeometry(.155, .16, .17, 14), glove, f.a); f.band.position.y = .08; f.n.scale.set(.5, 1, .8); });
    this.roots = [new T.Vector3(.03, .06, -.27), new T.Vector3(.03, .03, -.06)];
    // Ring finger and pinky, tucked in
    for (const [z, k] of [[.13, 1], [.29, .85]]) {
      const a = shape(capsule(.125 * k, .3 * k), skin, this.hand), b = shape(capsule(.115 * k, .27 * k), skin, this.hand);
      bone(a, new T.Vector3(.05, .06, z), new T.Vector3(.02, -.24, z)); bone(b, new T.Vector3(.04, .06 - .3 * k, z), new T.Vector3(-.3, .1, z - .02));
    }
    const thumb = shape(capsule(.13, .32), glove, this.hand), tip = shape(capsule(.115, .22, .1), skin, this.hand);
    bone(thumb, new T.Vector3(-.1, .42, -.28), new T.Vector3(-.2, .2, -.55)); bone(tip, new T.Vector3(-.2, .17, -.53), new T.Vector3(-.16, -.05, -.62));
    this.lean = 0; this.squat = 0; this.last = null; this.runs = 0;
    this.loose = { at: new T.Vector3(), v: new T.Vector3(), spin: 0 };
  }
  /** Puts it where the game says it is. */
  pose(r, time, dt) {
    const at = W(r.pos); this.at = at;
    this.root.position.copy(at);
    const s = stand(r), ahead = W(s.ahead), upv = W(s.up), right = v2.crossVectors(ahead, upv).normalize(), m = new T.Matrix4().makeBasis(right.clone(), upv, ahead.clone().negate());
    const turned = new T.Quaternion().setFromRotationMatrix(m);
    if (r.state === 'down') this.root.quaternion.slerp(new T.Quaternion().setFromAxisAngle(up, -r.yaw * Math.PI / 180), ease(6, dt)); else this.root.quaternion.copy(turned);
    const D = Math.PI / 180, air = r.state === 'air', grind = r.state === 'grind', sit = r.crouch;
    if (this.flew && r.state === 'ride') this.squat = 1; this.flew = air; // legs take the landing
    this.squat = lerp(this.squat, r.state === 'ride' || grind ? .1 + sit * .9 : air ? .2 + (r.airTime < .16 ? -.3 : .15) : .2, ease(11, dt));
    this.lean = lerp(this.lean, r.state === 'ride' ? -r.steer * .34 : air ? -clamp(r.held.x, -1, 1) * .22 : 0, ease(14, dt));
    // It leans the way it's steered, and turns under that lean, about the middle of hand and board; level again for the landing
    const T0 = this.tilt, q = new T.Quaternion(), turn = (r.fakie && r.state !== 'down' ? 180 : 0) + (air ? r.spin : 0), level = air ? clamp((r.airLong - r.airTime) / .22, 0, 1) : 0, mid = air ? .85 : 0;
    this.roll = lerp(this.roll || 0, air ? -clamp(r.held.x, -1, 1) * .5 * level - r.spinV * .0005 : this.lean * .5, ease(12, dt)); this.pitch = lerp(this.pitch || 0, air ? -clamp(r.held.y, -1, 1) * .38 * level : 0, ease(12, dt));
    q.setFromEuler(new T.Euler(this.pitch + (r.onTwo ? .3 + Math.sin(time * 9) * .05 : 0), 0, r.state === 'down' ? 0 : this.roll)).multiply(new T.Quaternion().setFromAxisAngle(up, -turn * D));
    T0.quaternion.copy(q); T0.position.set(0, mid + (r.onTwo ? .13 : 0), 0).sub(new T.Vector3(0, mid, 0).applyQuaternion(q));
    if (grind) { T0.rotation.set(0, 0, 0); T0.rotation.y = !Park.Rails[r.rail].along ? 1.35 : 0; T0.rotation.z = Math.sin(time * 11) * .05; T0.position.y = -.05; }

    if (r.state === 'off') { const t = Rules.Off - r.downFor; T0.rotation.set(-t * 5, t * 2, t * 4); }
    // The board under the fingers
    const kp = r.kick >= 0 ? clamp(r.kick / Rules.Kick, 0, 1) : 0, sp = r.shove >= 0 ? clamp(r.shove / Rules.Shove, 0, 1) : 0, off = Math.max(Math.sin(kp * Math.PI), Math.sin(sp * Math.PI)), g = r.stretch;
    const B = this.board, H = this.hand;
    B.visible = true; B.position.set(0, off * .2, 0); B.rotation.set(0, sp * 2 * Math.PI * r.shoveWay, kp * 2 * Math.PI * r.kickWay + g * .75, 'YXZ');
    if (kp > 0) { B.position.y += .26 * Math.cos(kp * 2 * Math.PI) * -1 + .26; }
    if (air && r.hopped && r.airTime < .4) { const u = Math.sin(Math.PI * Math.min(1, r.airTime / .4)) * Math.cos(turn * D); B.rotation.x = .55 * u; B.position.y += .12 * Math.abs(u); } // the tail snaps down, the nose comes up
    H.rotation.set(-.12 - (r.state === 'ride' ? r.speed * .006 : 0), .8, this.lean * Math.cos(turn * D), 'YXZ');
    const tall = .29 + .1 + 2 * this.L * (1 - .5 * clamp(this.squat, -.1, 1)) * .93;
    H.position.set(-g * .3, tall + off * .3 - g * .2, 0);
    if (g > 0) H.rotation.z += g * .55;
    let feet = [new T.Vector3(.02, .36, -.42), new T.Vector3(.02, .36, .4)];
    if (off > 0) { feet[0].add(new T.Vector3(.5 * off, .62 * off, -.18 * off)); feet[1].add(new T.Vector3(-.1 * off, .55 * off, .1 * off)); }
    // Pushing: the back finger steps off, sweeps the ground and comes back
    if (r.state === 'ride' && r.stroke > 0) { const u = 1 - r.stroke / Rules.Stroke, w = Math.sin(Math.PI * u) ** .6, flip = Math.cos(turn * D); feet[1].lerp(new T.Vector3(.48, .1 + .25 * Math.max(0, u - .6), lerp(-.35, .75, u / .6) * flip), w); H.position.y -= .1 * w; }
    if (g > 0) feet[0].lerp(new T.Vector3(.75, .7, -.75), g);

    if (r.state === 'down') {
      // The board shoots off, the hand lands on its side, shakes it off and runs after it on two fingers
      const t = (Rules.Down - r.downFor) * 1.7 / Rules.Down;
      if (!this.wasDown) { this.loose.at.set(0, .3, 0); this.loose.v.set(Art.rnd(-3, 3), 5, -3); }
      const l = this.loose; if (t < 1.1) { l.v.y -= 14 * dt; l.at.addScaledVector(l.v, dt); if (l.at.y < .05) { l.at.y = .05; l.v.multiplyScalar(.55); l.v.y *= -1; } l.spin += l.v.length() * dt * 3; } else { l.at.lerp(new T.Vector3(), ease(9, dt)); l.spin *= .8; }
      B.position.copy(l.at); B.rotation.set(l.spin * .6, l.spin * .4, l.spin);
      const fall = clamp(t * 5, 0, 1) * (1 - clamp((t - .95) * 4, 0, 1)); H.position.set(0, lerp(tall, .32, fall) + Math.abs(Math.sin(t * 16)) * .08, 0); H.rotation.z = -1.5 * fall; H.rotation.y = .8 + t * 2 * fall;
      const w = t * 26; feet = [new T.Vector3(.02 + .3 * fall, .16 + Math.max(0, Math.sin(w)) * .3, Math.cos(w) * .4), new T.Vector3(.02 + .3 * fall, .16 + Math.max(0, -Math.sin(w)) * .3, -Math.cos(w) * .4)];
    }
    this.wasDown = r.state === 'down';
    H.updateMatrix(); const inv = H.matrix.clone().invert();
    this.fingers.forEach((f, i) => {
      const a = this.roots[i], b = feet[i].applyMatrix4(inv), d = v1.subVectors(b, a), L = this.L, far = Math.min(d.length(), 2 * L * .995), way = d.normalize().clone(), foot = a.clone().addScaledVector(way, far);
      const pole = new T.Vector3(1, 0, i ? .15 : -.25); pole.addScaledVector(way, -pole.dot(way)).normalize();
      const knee = a.clone().addScaledVector(way, far / 2).addScaledVector(pole, Math.sqrt(Math.max(0, L * L - far * far / 4)));
      bone(f.a, a, knee); bone(f.b, knee, foot); f.n.position.copy(foot).addScaledVector(v1.subVectors(foot, knee).normalize(), -.06).addScaledVector(pole, .09); f.n.quaternion.copy(f.b.quaternion);
    });
    const blink = r.safe > 0 && r.safe < 4 && r.state !== 'down' && Math.sin(time * 26) > .3; this.root.visible = !blink;
  }
}

// ------------------------------------------------------------ the place
class Eye {
  constructor(p) { this.p = p; this.cam = new T.PerspectiveCamera(60, 1.6, .1, 400); this.eye = new T.Vector3(); this.look = new T.Vector3(); this.far = 5; this.high = 2.6; this.yaw = 0; this.wide = 60; this.set = false; this.shake = 0; this.lap = 0; }
  follow(r, at, dt, won) { // low and close behind the board, a little to one side, on a wide lens
    if (r.state === 'off') { this.lost = true; this.look.lerp(at, ease(9, dt)); return this.place(); }
    if (this.lost) { this.lost = this.set = false; }
    const flat = Math.hypot(r.vel.x, r.vel.z), D = Math.PI / 180;
    const want = flat > 1.5 ? Math.atan2(r.vel.x, r.vel.z) / D : r.state === 'down' ? this.yaw : r.yaw;
    if (!this.set) this.yaw = want;
    let d = (want - this.yaw) % 360; d = d > 180 ? d - 360 : d < -180 ? d + 360 : d;
    this.yaw += d * ease(r.state === 'air' ? 4 : r.state === 'down' ? 0 : 6, dt);
    const over = Math.max(0, r.pos.y - Park.height(r.pos.x, r.pos.z)), speed = clamp(Math.hypot(flat, r.vel.y) / 14, 0, 1), air = r.state === 'air';
    this.far = lerp(this.far, air ? 4.5 + Math.min(2.2, over * .4) : 3.7 + speed * .7, ease(4, dt)); this.high = lerp(this.high, air ? 2 : 1.75 - r.crouch * .35, ease(5, dt));
    if (won) this.lap += 40 * dt;
    if (this.flew && r.state === 'ride') { this.dip = .4; this.shake = Math.max(this.shake, .3); } this.flew = air; this.dip = lerp(this.dip || 0, 0, ease(7, dt)); this.bank = lerp(this.bank || 0, r.state === 'ride' ? -r.steer * .05 : 0, ease(5, dt));
    const a = (this.yaw + this.lap) * D, aside = .6, sx = Math.cos(a) * aside, sz = -Math.sin(a) * aside, spot = { x: r.pos.x - Math.sin(a) * this.far + sx, y: r.pos.y + this.high - this.dip, z: r.pos.z - Math.cos(a) * this.far + sz };
    spot.x = clamp(spot.x, -57.5, 57.5); spot.z = clamp(spot.z, -43.5, 43.5);
    spot.y = Math.max(spot.y, Park.height(spot.x, spot.z) + .9);
    const e = W(spot), aim = at.clone().add(new T.Vector3(Math.sin(a) * (air ? .6 : 1.8) + sx, air ? .75 : 1, -Math.cos(a) * (air ? .6 : 1.8) - sz));
    if (!this.set) { this.eye.copy(e); this.look.copy(aim); }
    this.eye.lerp(e, ease(11, dt)); this.look.lerp(aim, ease(18, dt)); this.set = true;
    this.wide = lerp(this.wide, 64 + 14 * speed, ease(3, dt)); this.shake = Math.max(0, this.shake - dt * 1.6);
    this.place();
  }
  orbit(t, k = 1) { this.eye.set(Math.sin(t) * 24, 30 + 4 * Math.sin(t * .7), Math.cos(t) * 20).multiplyScalar(k); this.look.set(-Math.sin(t) * 24, 6, -Math.cos(t) * 20); this.wide = 66; this.bank = 0; this.set = false; this.place(); }
  place() {
    const c = this.cam, s = this.shake * .25; c.position.copy(this.eye); c.lookAt(this.look); c.rotateZ(this.bank || 0); c.position.x += Math.sin(performance.now() * .09) * s; c.position.y += Math.cos(performance.now() * .11) * s;
    const fit = c.aspect < 1.25 ? Math.min(1.4, 1.25 / c.aspect) : 1; c.fov = Math.min(100, 2 * Math.atan(Math.tan(this.wide * Math.PI / 360) * fit) * 180 / Math.PI); c.updateProjectionMatrix();
  }
}

class World {
  constructor(el) {
    const R = this.gl = new T.WebGLRenderer({ canvas: el, antialias: true }); R.setPixelRatio(Math.min(devicePixelRatio, 1.75)); R.shadowMap.enabled = true; R.shadowMap.type = T.PCFShadowMap; R.autoClear = false;
    const s = this.scene = new T.Scene(); s.background = new T.Color('#fff3dc'); s.fog = new T.Fog('#ffe0b0', 80, 260);
    s.add(new T.AmbientLight('#cdb8ff', .5)); const sun = new T.DirectionalLight('#fff3d6', .72); sun.position.set(-18, 70, 26); sun.castShadow = true; sun.shadow.mapSize.set(4096, 4096); Object.assign(sun.shadow.camera, { left: -62, right: 62, top: 50, bottom: -50, near: 1, far: 130 }); sun.shadow.bias = -.002; sun.shadow.normalBias = .09; s.add(sun);
    this.paint(); this.course(); this.rails(); this.things(); this.room();
    this.riders = [0, 1].map(p => new Rider(p, s)); this.eyes = [0, 1].map(p => new Eye(p));
    this.drops = new T.InstancedMesh(new T.SphereGeometry(1, 7, 5), toon({ color: '#fff' }), 320); this.drops.frustumCulled = false; s.add(this.drops);
    this.d = Array.from({ length: 320 }, (_, i) => { this.drops.setColorAt(i, new T.Color('#fff')); return { life: 0, at: new T.Vector3(), v: new T.Vector3(), r: 0 }; }); this.next = 0; this.time = 0;
  }
  /** A sheet over the whole room that everything sprayed during a match goes on. */
  paint() {
    this.sheet = new T.WebGLRenderTarget(4096, Math.round(4096 * WZ / WX), { depthBuffer: false, generateMipmaps: false });
    this.brush = new T.Scene(); this.from = new T.OrthographicCamera(-WX, WX, WZ, -WZ, 0, 10); this.from.position.z = 5;
    this.splats = [0, 1].map(p => picture(Art.splat(p))); this.dab = picture(Art.dab()); this.queue = [];
    this.clean();
  }
  clean() { const R = this.gl; R.setRenderTarget(this.sheet); R.setClearColor(0, 0); R.clear(); R.setRenderTarget(null); this.queue.length = 0; this.riders?.forEach(r => r.last = null); }
  stamp(map, colour, x, z, w, h, turn, a = 1) { this.queue.push([map, colour, x, z, w, h, turn, a]); }
  spray() {
    if (!this.queue.length) return;
    this.pool ||= [];
    this.queue.forEach(([map, colour, x, z, w, h, turn, a], i) => {
      const q = this.pool[i] ||= new T.Mesh(new T.PlaneGeometry(1, 1), new T.MeshBasicMaterial({ transparent: true, depthTest: false, blending: T.CustomBlending, blendSrc: T.SrcAlphaFactor, blendDst: T.OneMinusSrcAlphaFactor, blendSrcAlpha: T.OneFactor, blendDstAlpha: T.OneMinusSrcAlphaFactor }));
      if (!q.material.map !== !map) q.material.needsUpdate = true;
      q.material.map = map; q.material.color.set(colour); q.material.opacity = a; q.position.set(x, z, 0); q.scale.set(w, h, 1); q.rotation.z = turn; q.visible = true; q.renderOrder = i; this.brush.add(q);
    });
    for (let i = this.queue.length; i < this.pool.length; i++) this.pool[i].visible = false;
    this.gl.setRenderTarget(this.sheet); this.gl.render(this.brush, this.from); this.gl.setRenderTarget(null); this.queue.length = 0;
  }
  /** Spot s is p's now. */
  tag(p, place) {
    const [x, z] = place, r = 6.4, y = Park.height(x, z) + .3;
    this.stamp(this.splats[p], '#fff', x, z, r, r, Art.rnd(-3, 3)); this.burst(new T.Vector3(x, y, -z), Players[p], 24, 6);
  }
  burst(at, colour, n, power) {
    const c = new T.Color(colour);
    for (let i = 0; i < n; i++) { const k = this.next++ % this.d.length, d = this.d[k]; d.life = Art.rnd(.5, 1); d.at.copy(at); d.v.set(Art.rnd(-1, 1), Art.rnd(.4, 1.5), Art.rnd(-1, 1)).multiplyScalar(power); d.r = Art.rnd(.04, .13); this.drops.setColorAt(k, c); }
    this.drops.instanceColor.needsUpdate = true;
  }
  /** Lets a material show the sheet of paint, and a ring right below each hand, whichever way the sun stands: where it comes down. */
  wet(mat) {
    this.under ||= [{ value: new T.Vector4() }, { value: new T.Vector4() }];
    mat.onBeforeCompile = s => {
      s.uniforms.sheet = { value: this.sheet.texture }; s.uniforms.u0 = this.under[0]; s.uniforms.u1 = this.under[1];
      s.vertexShader = s.vertexShader.replace('#include <common>', '#include <common>\nvarying vec2 vP;').replace('#include <begin_vertex>', '#include <begin_vertex>\nvP = position.xz;');
      s.fragmentShader = s.fragmentShader.replace('#include <common>', '#include <common>\nuniform sampler2D sheet; uniform vec4 u0, u1; varying vec2 vP;')
        .replace('#include <map_fragment>', `#include <map_fragment>\n vec4 pt = texture2D(sheet, vec2(vP.x / ${2 * WX}. + .5, .5 - vP.y / ${2 * WZ}.)); diffuseColor.rgb = diffuseColor.rgb * (1. - pt.a) + pt.rgb;`)
        .replace('#include <dithering_fragment>', '#include <dithering_fragment>\n for (int i = 0; i < 2; i++) { vec4 u = i == 0 ? u0 : u1; float d = length(vP - u.xy); if (u.w > 0.) { if (d < u.z) gl_FragColor.rgb *= .45; else if (d < u.z + .07) gl_FragColor.rgb = vec3(1.); } }');
    };
    return mat;
  }
  /** Every top, and what holds it up. */
  course() {
    const s = this.scene, side = (c, wide, high) => { const t = picture(c); t.wrapS = t.wrapT = T.RepeatWrapping; t.repeat.set(1 / wide, 1 / high); return t; };
    const Sides = { // what it looks like from the side, and how thick it is; without that it goes down to the floor
      case: [{ map: side(Art.shelves(), 16, 24) }], book1: [{ map: side(Art.shelves(), 16, 24) }], book2: [{ map: side(Art.shelves(), 16, 24) }], book3: [{ map: side(Art.shelves(), 16, 24) }], dresser: [{ map: side(Art.drawers(), 21, 16) }], ruler: [{ color: '#d9a800' }, .22], shelf: [{ color: '#c98a4b' }, 1.1], bed: [{ map: side(Art.patch(), 48, 24) }],
      board: [{ color: '#ffb067' }, .35], desk: [{ color: '#bb7d42' }, 1.3], cereal: [{ color: '#ffb52e' }, 2.7], track: [{ color: '#a8400a' }, .35], shoebox: [{ color: '#e0709f' }], airbed: [{ color: '#2fae98' }], atlas: [{ color: '#fff3dc' }], rug: [{ color: '#4d2499' }] };
    const line = new T.MeshBasicMaterial({ color: Ink });
    for (const t of Park.Tops) {
      const [a, b, c, d] = t.at, nx = Math.min(200, Math.ceil((b - a) / .2)), nz = Math.min(230, Math.ceil((d - c) / .2)), geo = new T.PlaneGeometry(b - a, d - c, nx, nz); geo.rotateX(-Math.PI / 2); geo.translate((a + b) / 2, 0, -(c + d) / 2);
      const p = geo.attributes.position, n = geo.attributes.normal;
      for (let i = 0; i < p.count; i++) { const x = p.getX(i), z = -p.getZ(i), m = Park.normal(x, z); p.setY(i, Park.of(t, x, z)); n.setXYZ(i, m.x, m.y, -m.z); }
      const top = new T.Mesh(geo, this.wet(toon({ map: picture(Art.top(t, Park)) }))); top.receiveShadow = top.castShadow = true; s.add(top);
      // Round the edge: a strip down, and a line along it
      const [look, thick] = Sides[t.id], rim = [], step = .3, go = (x0, z0, x1, z1) => { const l = Math.hypot(x1 - x0, z1 - z0), m = Math.ceil(l / step); for (let i = 0; i < m; i++) rim.push([x0 + (x1 - x0) * i / m, z0 + (z1 - z0) * i / m]); };
      go(a, c, b, c); go(b, c, b, d); go(b, d, a, d); go(a, d, a, c); rim.push(rim[0]);
      const P = [], N = [], U = [], I = []; let run = 0;
      rim.forEach(([x, z], i) => { const y = Park.of(t, clamp(x, a, b), clamp(z, c, d)), y0 = thick ? (typeof t.y === 'number' ? t.y : t.y(x, z)) - thick : 0; if (i) run += Math.hypot(x - rim[i - 1][0], z - rim[i - 1][1]); const [q, w] = rim[(i + 1) % rim.length], [e, f] = i ? rim[i - 1] : rim[rim.length - 2], ox = w - f, oz = -(q - e), l = Math.hypot(ox, oz) || 1; for (const h of [y, y0]) { P.push(x, h, -z); N.push(ox / l, 0, -oz / l); U.push(run, h); } if (i) { const k = i * 2; I.push(k - 2, k - 1, k, k, k - 1, k + 1); } });
      const wall = new T.BufferGeometry(); wall.setAttribute('position', new T.Float32BufferAttribute(P, 3)); wall.setAttribute('normal', new T.Float32BufferAttribute(N, 3)); wall.setAttribute('uv', new T.Float32BufferAttribute(U, 2)); wall.setIndex(I);
      const m = new T.Mesh(wall, toon({ ...look, side: T.DoubleSide })); m.castShadow = m.receiveShadow = true; s.add(m);
      const path = new T.CurvePath(), v = i => new T.Vector3(P[i * 6], P[i * 6 + 1] + .01, P[i * 6 + 2]); for (let i = 1; i < rim.length; i++) path.add(new T.LineCurve3(v(i - 1), v(i))); s.add(new T.Mesh(new T.TubeGeometry(path, rim.length - 1, .055, 5, false), line));
      for (const [x, z] of [[a, c], [b, c], [b, d], [a, d]]) { const y = Park.of(t, x, z), y0 = thick ? y - thick : 0, e = new T.Mesh(new T.CylinderGeometry(.055, .055, y - y0, 5), line); e.position.set(x, (y + y0) / 2, -z); s.add(e); }
      if (thick) { const u = new T.Mesh(new T.PlaneGeometry(b - a, d - c), toon({ color: '#6b4a5e', side: T.DoubleSide })); u.rotation.x = Math.PI / 2; u.position.set((a + b) / 2, (Park.of(t, a + .1, c + .1) + Park.of(t, b - .1, c + .1)) / 2 - thick, -(c + d) / 2); if (typeof t.y === 'number') s.add(u); }
    }
  }
  rails() {
    const s = this.scene, V3 = (x, y, z) => new T.Vector3(x, y, -z), rail = n => Park.Rails.find(r => r.name === n).p;
    const rod = (a, b, r, colour, sides = 12) => { const m = shape(new T.CylinderGeometry(r, r, a.distanceTo(b), sides), colour, s); m.position.copy(a).lerp(b, .5); m.quaternion.setFromUnitVectors(up, b.clone().sub(a).normalize()); m.receiveShadow = true; return m; }, knob = (at, r, colour) => shape(new T.SphereGeometry(r, 12, 8), colour, s).position.copy(at);
    const block = (x, y, z, a, b, c, colour) => { const m = shape(new T.BoxGeometry(a, b, c), colour, s); m.position.copy(V3(x, y, z)); return m; };
    // A broom from the dresser to the shelf
    const p = rail('broom'); rod(W(p[0], -.15), W(p[1], -.15), .15, '#e0439b'); rod(W(p[1], -.15), W(p[2], -.15), .15, '#e9c391'); knob(W(p[1], -.15), .17, '#e0439b'); knob(W(p[2], -.15), .19, '#e9c391'); block(-38.4, 16.45, 35, .9, .9, 4, '#17b26a'); block(-39.3, 16.4, 35, 1, .8, 3.8, '#ffe14a'); block(-34.8, 16.25, 35, .5, .45, .8, '#c13cff'); block(-19, 13.5, 35, .5, .55, .8, '#c13cff');
    // Headphones stretched over the donut
    const q = rail('headphones'); shape(new T.TubeGeometry(new T.CatmullRomCurve3(q.map(e => W(e, -.16))), 40, .17, 10), '#2b2333', s);
    for (const e of [q[0], q[q.length - 1]]) { const o = Math.sign(e.z + 5), z = e.z + o * .15; const add = (g, c, dz, turn) => { const m = shape(g, c, s); m.rotation.x = turn; m.position.copy(V3(43.5, 9.1, z + o * dz)); }; add(new T.CylinderGeometry(.85, .85, .5, 24), '#c13cff', 0, Math.PI / 2); add(new T.TorusGeometry(.6, .22, 10, 24), '#2b2333', -.35, 0); add(new T.CylinderGeometry(.45, .45, .1, 20), '#ffe14a', .3, Math.PI / 2); }
    // A toothbrush along the cereal box, on toy bricks
    const brick = (x, y, z, colour) => { block(x, y + .2, z, 1.2, .4, 1, colour); for (const [a, c] of [[-.4, -.32], [.4, -.32], [-.4, .32], [.4, .32]]) shape(new T.CylinderGeometry(.15, .15, .1, 12), colour, s).position.copy(V3(x + a, y + .44, z + c)); };
    brick(20, 5.5, -27, '#ff9ae8'); brick(11, 5.5, -27, '#17b26a'); rod(V3(23, 5.98, -27), V3(9, 5.98, -27), .17, '#c6ff4d'); rod(V3(9, 5.98, -27), V3(6, 5.98, -27), .13, '#fff'); knob(V3(23, 5.98, -27), .19, '#c6ff4d'); knob(V3(6, 5.98, -27), .15, '#fff'); for (let i = 0; i < 5; i++) block(6.3 + i * .36, 5.7, -27, .3, .32, .5, i % 2 ? '#fff' : '#ff9ae8');
    // A recorder on the air bed, on two dice
    rod(V3(-35, 2.46, -5), V3(-35, 2.46, 8), .16, '#fff3dc'); rod(V3(-35, 2.46, -5), V3(-35, 2.46, -3.6), .2, '#5a3018'); rod(V3(-35, 2.46, 6.8), V3(-35, 2.46, 8), .2, '#5a3018'); for (let i = 0; i < 7; i++) shape(new T.CylinderGeometry(.07, .07, .04, 10), Ink, s, false).position.copy(V3(-35, 2.62, -2 + i)); for (const z of [-2.6, 5.6]) block(-35, 2.05, z, .5, .5, .5, '#ff8a1f');
  }
  /** What holds things up, and what else is in the room. */
  things() {
    const s = this.scene, V3 = (x, y, z) => new T.Vector3(x, y, -z), block = (x, y, z, a, b, c, colour, turn = 0) => { const m = shape(new T.BoxGeometry(a, b, c), colour, s); m.position.copy(V3(x, y, z)); m.rotation.y = turn; return m; };
    const ball = (r, colour, parent, x, y, z, sx = 1, sy = 1, sz = 1) => { const m = shape(new T.SphereGeometry(r, 22, 16), colour, parent); m.position.set(x, y, z); m.scale.set(sx, sy, sz); return m; };
    const can = (x, y, z, colour, word, k, turn) => { const g = new T.Group(); s.add(g); g.position.copy(V3(x, y, z)); g.scale.setScalar(k); g.rotation.y = turn; const b = shape(new T.CylinderGeometry(1.75, 1.75, 6, 28), [toon({ map: picture(Art.can(colour, word)) }), toon({ color: '#d9d5e6' }), toon({ color: '#d9d5e6' })], g); b.position.y = 3; b.rotation.y = Math.PI / 2; const top = shape(new T.SphereGeometry(1.7, 24, 10, 0, 7, 0, Math.PI / 2), '#d9d5e6', g); top.scale.y = .55; top.position.y = 6; shape(new T.CylinderGeometry(.55, .75, .5, 18), '#fff', g).position.y = 7; shape(new T.CylinderGeometry(.42, .5, .7, 16), colour, g).position.y = 7.5; };
    // Desk legs, shelf brackets, wheels, tins under the track, books under the cereal
    for (const x of [34, 53]) for (const z of [-39, 7]) block(x, 2.9, z, 1.4, 5.8, 1.4, '#bb7d42');
    for (const x of [-15, 1]) block(x, 11, 36.6, .6, 2.6, 2.4, '#d9d5e6'); block(-7, 21, 42.6, 30, 1, 4, '#c98a4b');
    for (const x of [43.4, 47.6]) for (const z of [9.4, 14.6]) { const w = shape(new T.CylinderGeometry(.7, .7, .7, 18), '#ffe14a', s); w.rotation.z = Math.PI / 2; w.position.copy(V3(x, 6.1 + (z - 8) / 8, z)); }
    for (const [x, c] of [[2, '#17b26a'], [-7, '#e0439b'], [-16, '#c13cff']]) { const h = Park.height(x, -31) - .4; const t = shape(new T.CylinderGeometry(1.7, 1.7, h, 24), c, s); t.position.copy(V3(x, h / 2, -31)); const l = shape(new T.CylinderGeometry(1.74, 1.74, h * .45, 24), '#fff3dc', s); l.position.copy(V3(x, h / 2, -31)); }
    block(17.5, .7, -31, 16, 1.4, 10, '#7a4bd1', .05); block(17.5, 2.1, -31, 15, 1.4, 9.4, '#17b26a', -.04);
    // The gate at the end
    can(22, 0, 16.1, '#e0439b', 'GUM', 1.1, -Math.PI / 2); can(22, 0, -16.1, '#ff8a1f', 'TANG', 1.1, -Math.PI / 2);
    const [bc, bg] = Art.canvas(2816, 256); bg.fillStyle = '#ffe14a'; bg.fillRect(0, 0, 2816, 256); for (let i = 0; i < 88; i++) for (const y of [0, 224]) { bg.fillStyle = (i + y / 224) % 2 ? Ink : '#fff'; bg.fillRect(i * 32, y, 32, 32); } Art.piece(bg, 'FINISH', 1408, 128, 150, ['#ff5c7a', '#ff2d4a', Ink, '#fff'], 0, 0);
    const banner = new T.Mesh(new T.PlaneGeometry(32.2, 2.93), new T.MeshBasicMaterial({ map: picture(bc) })); banner.position.copy(V3(21.9, 8, 0)); banner.rotation.y = -Math.PI / 2; s.add(banner); const back = new T.Mesh(new T.PlaneGeometry(32.6, 3.23), new T.MeshBasicMaterial({ color: Ink, side: T.DoubleSide })); back.position.copy(V3(22, 8, 0)); back.rotation.y = -Math.PI / 2; s.add(back);
    // Along the way
    can(-52, 16, 37.5, '#c6ff4d', 'LIME', .8, 2.2); can(-36, 16, 38, '#17b26a', 'MINT', .55, 2.8); can(8.4, 0, 21, '#ff8a1f', 'RUST', 1.2, 0); can(52, 7, -14.5, '#c13cff', 'PLUM', .75, -1.4); can(-25, 0, -9.4, '#ffd23f', 'YOLK', 1, 1);
    ball(1, '#fff', s, 16, 9.6, -38, 5, 2.4, 2.6); ball(1, '#ffc4dc', s, 26, 9.5, -38.4, 5, 2.3, 2.4);
    const bear = new T.Group(); s.add(bear); bear.position.set(49.5, 8, -36.5); bear.rotation.y = -.5; bear.scale.setScalar(.95); const fur = '#b9783f', pale = '#f2cf9a';
    ball(2.3, fur, bear, 0, 2.2, 0, 1, 1.1, .9); ball(1.5, pale, bear, 0, 2.1, 1.05, 1, 1.15, .75); ball(1.9, fur, bear, 0, 5.8, .2); for (const o of [-1, 1]) { ball(.75, fur, bear, o * 1.5, 7.3, 0); ball(.42, pale, bear, o * 1.5, 7.3, .5); ball(1, fur, bear, o * 1.5, .7, 2.2, .9, .9, 1.5); ball(.6, pale, bear, o * 1.55, .8, 3.5, 1, 1, .4); ball(.8, fur, bear, o * 2.4, 3.2, .9, .8, 1.5, .9); ball(.2, Ink, bear, o * .7, 6.2, 1.95); } ball(.85, pale, bear, 0, 5.3, 1.7, 1.1, .8, .8); ball(.3, Ink, bear, 0, 5.6, 2.4, 1.2, .8, .7);
    // On the desk: a screen for the laptop, a mug, a clock, a lamp
    const [sc, sg] = Art.canvas(512, 340); sg.fillStyle = '#4d2499'; sg.fillRect(0, 0, 512, 340); Art.piece(sg, 'GAME ON', 256, 160, 92, ['#c6ff4d', '#17b26a', Ink, '#fff'], -.05, 3); 
    const mug = shape(new T.CylinderGeometry(1.7, 1.6, 4, 28), '#ffd23f', s); mug.position.copy(V3(36.4, 9, -13.2)); const tea = shape(new T.CylinderGeometry(1.5, 1.5, .1, 28), '#5a3018', s, false); tea.position.copy(V3(36.4, 11.02, -13.2)); const ear = shape(new T.TorusGeometry(1, .28, 10, 24), '#ffd23f', mug); ear.position.set(-1.9, 0, 0);
    const show = new T.Mesh(new T.PlaneGeometry(9, 6), new T.MeshBasicMaterial({ map: picture(sc) })), lid = block(37.4, 10.3, -39.4, 9.8, 6.6, .4, '#b9b3cc'); show.position.set(0, 0, -.22); show.rotation.y = Math.PI; lid.add(show);
    const clock = new T.Group(); s.add(clock); clock.position.copy(V3(51.4, 7, -24)); clock.rotation.y = -1.2; clock.scale.setScalar(.62); const [cc, cg] = Art.canvas(256, 256); cg.fillStyle = '#fff'; cg.fillRect(0, 0, 256, 256); cg.fillStyle = cg.strokeStyle = Ink; cg.font = '44px Chango, sans-serif'; cg.textAlign = 'center'; cg.textBaseline = 'middle'; [12, 3, 6, 9].forEach((n, i) => cg.fillText(n, 128 + Math.sin(i * Math.PI / 2) * 86, 132 - Math.cos(i * Math.PI / 2) * 86)); cg.lineCap = 'round'; cg.lineWidth = 13; cg.beginPath(); cg.moveTo(170, 160); cg.lineTo(128, 128); cg.lineTo(128, 62); cg.stroke();
    const body = shape(new T.CylinderGeometry(3.4, 3.4, 2, 32), '#17b26a', clock); body.rotation.x = Math.PI / 2; body.position.y = 5; const face = new T.Mesh(new T.CircleGeometry(2.9, 32), new T.MeshBasicMaterial({ map: picture(cc) })); face.position.set(0, 5, 1.03); clock.add(face); for (const o of [-1, 1]) { const b = ball(1.3, '#ffd23f', clock, o * 2, 8.6, 0, 1, .8, 1); b.rotation.z = -o * .6; const l = shape(capsule(.3, 1.6), '#ffd23f', clock); l.position.set(o * 1.9, .3, 0); }
    // Left lying about on the floor
    const hoop = ball(4.2, '#ff8a1f', s, 1, 4.2, 20.5); for (const [a, b] of [[0, 0], [Math.PI / 2, 0], [0, Math.PI / 2]]) { const l = new T.Mesh(new T.TorusGeometry(4.22, .09, 6, 48), new T.MeshBasicMaterial({ color: Ink })); l.rotation.set(a, b, 0); hoop.add(l); } hoop.rotation.set(.4, .5, .2);
    const cube = shape(new T.BoxGeometry(3.4, 3.4, 3.4), Array.from({ length: 6 }, () => toon({ map: picture(Art.cube()) })), s); cube.position.copy(V3(-12, 1.7, -7)); cube.rotation.y = .5;
    const car = new T.Group(); s.add(car); car.position.copy(V3(-13, 0, -17)); car.rotation.y = .9; shape(new T.BoxGeometry(3.8, 1.3, 9), '#c6ff4d', car).position.y = 1.4; shape(new T.BoxGeometry(3.2, 1.3, 4), '#c6ff4d', car).position.set(0, 2.6, .4); shape(new T.BoxGeometry(3.3, .85, 3.2), '#2b2333', car).position.set(0, 2.6, .4); shape(new T.BoxGeometry(4, .25, 1), Ink, car).position.set(0, 3, 4.3); for (const x of [-1.9, 1.9]) for (const z of [-2.8, 2.8]) { const w = shape(new T.CylinderGeometry(1, 1, .7, 20), '#2b2333', car); w.rotation.z = Math.PI / 2; w.position.set(x, 1, z); const n = shape(new T.CylinderGeometry(.5, .5, .8, 12), '#ffd23f', car); n.rotation.z = Math.PI / 2; n.position.set(x, 1, z); }
    for (let i = 0; i < 16; i++) block(Art.rnd(-10, 6), .3, Art.rnd(18, 24), Art.rnd(.8, 1.8), .6, .9, Art.pick(['#ff9ae8', '#17b26a', '#ff8a1f', '#c13cff', '#ffe14a']), Art.rnd(0, 3)); for (const [x, z, c, a] of [[24, -18, '#ffe14a', .7], [16, -20, '#e0439b', 2.4]]) { const g = new T.Group(); g.position.copy(V3(x, .6, z)); g.rotation.set(Math.PI / 2, 0, a); s.add(g); shape(new T.CylinderGeometry(.6, .6, 5, 16), '#fff', g); shape(new T.CylinderGeometry(.66, .66, 2.4, 16), c, g).position.y = 3.6; }
  }
  room() {
    const s = this.scene, words = [[['FRESH', 640, 330, 200], ['WILD', 1560, 330, 220]], [['STYLE', 640, 420, 190], ['BOMB', 1560, 400, 220]], [['KICKS', 380, 480, 170], ['LOUD', 1690, 420, 200]], [['BUTTER', 660, 440, 190]]];
    [[0, -45, 0, 122], [59, 0, -Math.PI / 2, 92], [0, 45, Math.PI, 122], [-59, 0, Math.PI / 2, 92]].forEach(([x, z, r, w], i) => { const m = new T.Mesh(new T.PlaneGeometry(w, 44), new T.MeshBasicMaterial({ map: picture(Art.wall(words[i], i)), fog: false })); m.position.set(x, 21.6, z); m.rotation.y = r; s.add(m); });
    const floor = new T.Mesh(new T.PlaneGeometry(122, 122), toon({ map: picture(Art.boards()) })); floor.rotation.x = -Math.PI / 2; floor.receiveShadow = true; s.add(floor);
    // Stars on the ceiling
    const [c, g] = Art.canvas(1024, 1024); g.fillStyle = '#4d2499'; g.fillRect(0, 0, 1024, 1024); for (let i = 0; i < 60; i++) Art.mark(g, 'star', Art.rnd(0, 1024), Art.rnd(0, 1024), Art.rnd(7, 17), '#e8ff9a', Art.rnd(0, 3), '#6b3fc0'); const top = new T.Mesh(new T.PlaneGeometry(122, 122), new T.MeshBasicMaterial({ map: picture(c), fog: false })); top.rotation.x = Math.PI / 2; top.position.y = 43; s.add(top);
  }

  /** What happened, for the eyes. */
  happen(e) {
    const at = W(e.at, .2), c = Players[e.who];
    if (e.what === 'tag') this.tag(e.who, e.place);
    else if (e.what === 'land') this.burst(at, c, 10, 3);
    else if (e.what === 'crash') { this.burst(at, c, 40, 6); this.eyes[e.who].shake = 1; this.stamp(this.dab, c, e.at.x, e.at.z, 3.4, 3.4, 0, .9); }
    else if (e.what === 'finish') { for (const q of ['#ffe14a', '#c6ff4d', '#ff9ec4', c]) this.burst(at, q, 40, 9); }
    else if (e.what === 'knock') this.burst(at, '#fff', 30, 7);
    else if (e.what === 'launch' && e.long > .9) this.burst(at, '#fff7e0', 6, 2);
  }
  draw(game, dt, { eyes, orbit, won = -1, blind }) {
    this.time += dt;
    this.riders.forEach((h, p) => {
      const r = game.r[p]; h.pose(r, this.time, dt);
      const over = Math.max(0, r.pos.y - Park.height(r.pos.x, r.pos.z)); this.under[p].value.set(r.pos.x, -r.pos.z, clamp(.42 + over * .05, .4, .75), r.state === 'air' && over > .3 ? 1 : 0);
      // Wet wheels
      const now = r.state === 'ride' ? [r.pos.x, r.pos.z] : null;
      if (now && h.last) { const dx = now[0] - h.last[0], dz = now[1] - h.last[1], l = Math.hypot(dx, dz); if (l > .25) { this.stamp(this.dab, Players[p], (now[0] + h.last[0]) / 2, (now[1] + h.last[1]) / 2, l * 1.7, r.onTwo ? .75 : .34, Math.atan2(dz, dx), r.onTwo ? .95 : .5); h.last = now; } } else h.last = now;
    });
    const m = new T.Matrix4(); this.d.forEach((d, i) => { if (d.life > 0) { d.life -= dt; d.v.y -= 16 * dt; d.at.addScaledVector(d.v, dt); } const k = d.life > 0 ? d.r * Math.min(1, d.life * 4) : 0; m.makeScale(k, k, k).setPosition(d.at); this.drops.setMatrixAt(i, m); }); this.drops.instanceMatrix.needsUpdate = true;
    this.spray(); if (blind) return eyes.forEach(p => this.eyes[p].follow(game.r[p], this.riders[p].at, dt));
    const R = this.gl, el = R.domElement, w = el.clientWidth, h = el.clientHeight, size = R.getSize(new T.Vector2()); if (size.x !== w || size.y !== h) R.setSize(w, h, false);
    R.setScissorTest(true); R.setClearColor('#17101f', 1);
    eyes.forEach((p, i) => {
      const e = this.eyes[p], wide = w >= h || eyes.length < 2, vw = wide ? w / eyes.length : w, vh = wide ? h : h / 2, x = wide ? i * vw : 0, y = wide ? 0 : (1 - i) * vh;
      e.cam.aspect = vw / vh; if (orbit) e.orbit(this.time * .12); else e.follow(game.r[p], this.riders[p].at, dt, won === p);
      R.setViewport(x, y, vw, vh); R.setScissor(x, y, vw, vh); R.clear(); R.render(this.scene, e.cam); R.shadowMap.autoUpdate = i === eyes.length - 1;
    });
  }
  /** Where on the screen a spot is for eye p, 0 to 1. */
  on(p, at) { const v = at.clone().project(this.eyes[p].cam); return v.z < 1 ? [v.x / 2 + .5, .5 - v.y / 2] : null; }
}
return { World };
})();