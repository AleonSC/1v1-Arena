// Small Wheels: the picture. Two hands on fingerboards, the park, the paint they leave on it, and a camera behind each hand.
// The rules look from above with z up the page; three.js has z the other way round, so W() turns it.
const View = (() => {
const T = THREE, { Rules, Park, S, stand } = Sim, { Ink, Players, Light, Deep } = Art;
const WX = Park.HalfX + 3, WZ = Park.HalfZ + 3, W = (p, y = 0) => new T.Vector3(p.x, p.y + y, -p.z), clamp = T.MathUtils.clamp, lerp = T.MathUtils.lerp, ease = (s, dt) => 1 - Math.exp(-s * dt);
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
    this.squat = lerp(this.squat, r.state === 'ride' || grind ? .1 + sit * .85 : air ? .2 + (r.airTime < .16 ? -.3 : .15) : .2, ease(16, dt));
    this.lean = lerp(this.lean, r.state === 'ride' ? -r.held.x * .3 : 0, ease(9, dt));
    // Flips turn about the middle of hand and board
    const T0 = this.tilt; T0.rotation.set(0, 0, 0); T0.position.set(0, 0, 0);
    const mid = .85, q = new T.Quaternion();
    if (air) { q.setFromAxisAngle(up, -r.spin * D).multiply(new T.Quaternion().setFromAxisAngle(new T.Vector3(1, 0, 0), r.flip * D)); T0.quaternion.copy(q); T0.position.set(0, mid, 0).sub(new T.Vector3(0, mid, 0).applyQuaternion(q)); }
    else if (r.state === 'ride') { T0.rotation.set(r.onTwo ? .3 + Math.sin(time * 9) * .05 : 0, -r.swing * D, this.lean * .5); if (r.onTwo) T0.position.set(0, .13, 0); }
    else if (grind) { T0.rotation.y = r.rail > 1 ? 1.35 : 0; T0.rotation.z = Math.sin(time * 11) * .05; T0.position.y = -.05; }

    // The board under the fingers
    const kp = r.kick >= 0 ? clamp(r.kick / Rules.Kick, 0, 1) : 0, sp = r.shove >= 0 ? clamp(r.shove / Rules.Shove, 0, 1) : 0, off = Math.max(Math.sin(kp * Math.PI), Math.sin(sp * Math.PI)), g = r.stretch;
    const B = this.board, H = this.hand;
    B.visible = true; B.position.set(0, off * .2, 0); B.rotation.set(0, sp * 2 * Math.PI, kp * 2 * Math.PI + g * .75, 'YXZ');
    if (kp > 0) { B.position.y += .26 * Math.cos(kp * 2 * Math.PI) * -1 + .26; }
    H.rotation.set(-.12 - (r.state === 'ride' ? r.speed * .006 : 0), .8, this.lean, 'YXZ');
    const tall = .29 + .1 + 2 * this.L * (1 - .5 * clamp(this.squat, -.1, 1)) * .93;
    H.position.set(-g * .3, tall + off * .3 - g * .2, 0);
    if (g > 0) H.rotation.z += g * .55;
    let feet = [new T.Vector3(.02, .36, -.42), new T.Vector3(.02, .36, .4)];
    if (off > 0) { feet[0].add(new T.Vector3(.5 * off, .62 * off, -.18 * off)); feet[1].add(new T.Vector3(-.1 * off, .55 * off, .1 * off)); }
    if (g > 0) feet[0].lerp(new T.Vector3(.75, .7, -.75), g);

    if (r.state === 'down') {
      // The board shoots off, the hand lands on its side, shakes it off and runs after it on two fingers
      const t = Rules.Down - r.downFor;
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
    const blink = r.safe > 0 && r.state !== 'down' && Math.sin(time * 26) > .3; this.root.visible = !blink;
  }
}

// ------------------------------------------------------------ the place
class Eye {
  constructor(p) { this.p = p; this.cam = new T.PerspectiveCamera(60, 1.6, .1, 400); this.eye = new T.Vector3(); this.look = new T.Vector3(); this.far = 5; this.high = 2.6; this.yaw = 0; this.wide = 60; this.set = false; this.shake = 0; this.lap = 0; }
  follow(r, at, dt, won) { // Big Air's camera, further up, because a hand is taller than a bike
    const flat = Math.hypot(r.vel.x, r.vel.z), D = Math.PI / 180, isUp = r.state === 'air' && r.wall;
    const want = isUp ? Math.atan2(r.fromUp.x, r.fromUp.z) / D + 180 : flat > 1.5 ? Math.atan2(r.vel.x, r.vel.z) / D : r.state === 'down' ? this.yaw : r.yaw;
    if (!this.set) this.yaw = want;
    let d = (want - this.yaw) % 360; d = d > 180 ? d - 360 : d < -180 ? d + 360 : d;
    this.yaw += d * ease(r.state === 'air' ? 3 : r.state === 'down' ? 0 : 4.4, dt);
    const over = Math.max(0, r.pos.y - Park.height(r.pos.x, r.pos.z)), speed = clamp(Math.hypot(flat, r.vel.y) / 14, 0, 1), air = r.state === 'air';
    this.far = lerp(this.far, air ? 6.2 + Math.min(2.4, over * .42) : 5.2 + speed * .8, ease(4, dt)); this.high = lerp(this.high, air ? 2.1 : 2.9, ease(5, dt));
    if (won) this.lap += 40 * dt;
    const a = (this.yaw + this.lap) * D, spot = { x: r.pos.x - Math.sin(a) * this.far, y: r.pos.y + this.high, z: r.pos.z - Math.cos(a) * this.far }, i = Park.inside(spot.x, spot.z);
    if (i < .6) { const n = Park.in(spot.x, spot.z); spot.x += n.x * (.6 - i); spot.z += n.z * (.6 - i); }
    spot.y = Math.max(spot.y, Park.height(spot.x, spot.z) + 1.5);
    const e = W(spot), aim = at.clone().add(new T.Vector3(Math.sin(a) * (air ? .2 : 1.4), 1.15 - (isUp ? Math.min(1.5, over * .3) : 0), -Math.cos(a) * (air ? .2 : 1.4)));
    if (!this.set) { this.eye.copy(e); this.look.copy(aim); }
    this.eye.lerp(e, ease(11, dt)); this.look.lerp(aim, ease(18, dt)); this.set = true;
    this.wide = lerp(this.wide, 58 + 11 * speed, ease(3, dt)); this.shake = Math.max(0, this.shake - dt * 1.6);
    this.place();
  }
  orbit(t, k = 1) { this.eye.set(Math.sin(t) * 25, 9 + 2 * Math.sin(t * .7), Math.cos(t) * 17).multiplyScalar(k); this.look.set(0, .5, 0); this.wide = 56; this.set = false; this.place(); }
  place() {
    const c = this.cam, s = this.shake * .25; c.position.copy(this.eye); c.lookAt(this.look); c.position.x += Math.sin(performance.now() * .09) * s; c.position.y += Math.cos(performance.now() * .11) * s;
    const fit = c.aspect < 1.25 ? Math.min(1.4, 1.25 / c.aspect) : 1; c.fov = Math.min(100, 2 * Math.atan(Math.tan(this.wide * Math.PI / 360) * fit) * 180 / Math.PI); c.updateProjectionMatrix();
  }
}

class World {
  constructor(el) {
    const R = this.gl = new T.WebGLRenderer({ canvas: el, antialias: true }); R.setPixelRatio(Math.min(devicePixelRatio, 1.75)); R.shadowMap.enabled = true; R.shadowMap.type = T.PCFShadowMap; R.autoClear = false;
    const s = this.scene = new T.Scene(); s.background = new T.Color('#fff3dc'); s.fog = new T.Fog('#ffe0b0', 80, 260);
    s.add(new T.AmbientLight('#cdb8ff', .5)); const sun = new T.DirectionalLight('#fff3d6', .72); sun.position.set(-16, 34, 13); sun.castShadow = true; sun.shadow.mapSize.set(2048, 2048); Object.assign(sun.shadow.camera, { left: -40, right: 40, top: 30, bottom: -30, near: 1, far: 90 }); sun.shadow.bias = -.002; sun.shadow.normalBias = .06; s.add(sun);
    this.paint(); this.park(); this.things(); this.room();
    this.riders = [0, 1].map(p => new Rider(p, s)); this.eyes = [0, 1].map(p => new Eye(p));
    this.drops = new T.InstancedMesh(new T.SphereGeometry(1, 7, 5), toon({ color: '#fff' }), 320); this.drops.frustumCulled = false; s.add(this.drops);
    this.d = Array.from({ length: 320 }, (_, i) => { this.drops.setColorAt(i, new T.Color('#fff')); return { life: 0, at: new T.Vector3(), v: new T.Vector3(), r: 0 }; }); this.next = 0; this.time = 0;
  }
  /** A sheet over the whole park that everything sprayed during a match goes on. */
  paint() {
    this.sheet = new T.WebGLRenderTarget(2048, Math.round(2048 * WZ / WX), { depthBuffer: false, generateMipmaps: false });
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
  tag(p, s) {
    const all = { [S.Bed]: [[-21, 9, 5], [-21, -8, 5], [-28, 1, 5]], [S.Board]: [[-9, 0, 4.4], [-14, 0, 4.4]], [S.Towel]: [[-1.5, -6.2, 4.6], [4.6, -9.8, 4.6]], [S.Pizza]: [[1, 10, 6.8]], [S.Donut]: [[18, 5.6, 5], [13, -3.4, 5], [23, -3.4, 5]], [S.Headphones]: [[11.6, 0, 3.4], [24.4, 0, 3.4]], [S.Rails]: [[-8, 8, 3.4], [17, -14.2, 4], [-5.4, 12, 3]],
      [S.North]: [[-17, 19, 5], [0, 19, 6], [17, 19, 5]], [S.South]: [[-17, -19, 5], [0, -19, 6], [17, -19, 5]], [S.East]: [[32, -7, 5], [32, 4, 6]], [S.West]: [[-32, 7, 5], [-32, -4, 6]] }[s];
    const base = { [S.South]: Math.PI, [S.East]: -Math.PI / 2, [S.West]: Math.PI / 2 }[s] || 0;
    for (const [x, z, r] of all) { this.stamp(this.splats[p], '#fff', x, z, r * 1.25, r * 1.25, base + Art.rnd(-.3, .3)); this.burst(new T.Vector3(x, Park.height(x, z) + .3, -z), Players[p], 14, 6); }
  }
  burst(at, colour, n, power) {
    const c = new T.Color(colour);
    for (let i = 0; i < n; i++) { const k = this.next++ % this.d.length, d = this.d[k]; d.life = Art.rnd(.5, 1); d.at.copy(at); d.v.set(Art.rnd(-1, 1), Art.rnd(.4, 1.5), Art.rnd(-1, 1)).multiplyScalar(power); d.r = Art.rnd(.04, .13); this.drops.setColorAt(k, c); }
    this.drops.instanceColor.needsUpdate = true;
  }
  park() {
    const nx = 330, nz = Math.round(nx * WZ / WX), geo = new T.PlaneGeometry(2 * WX, 2 * WZ, nx, nz); geo.rotateX(-Math.PI / 2);
    const p = geo.attributes.position, n = geo.attributes.normal;
    for (let i = 0; i < p.count; i++) { const x = p.getX(i), z = -p.getZ(i), m = Park.normal(x, z); p.setY(i, Park.height(x, z)); n.setXYZ(i, m.x, m.y, -m.z); }
    const mat = toon({ map: picture(Art.floor(WX, WZ, Park)) }); this.under = [{ value: new T.Vector4() }, { value: new T.Vector4() }];
    mat.onBeforeCompile = s => {
      s.uniforms.sheet = { value: this.sheet.texture }; s.uniforms.u0 = this.under[0]; s.uniforms.u1 = this.under[1];
      s.vertexShader = s.vertexShader.replace('#include <common>', '#include <common>\nvarying vec2 vP;').replace('#include <begin_vertex>', '#include <begin_vertex>\nvP = position.xz;');
      s.fragmentShader = s.fragmentShader.replace('#include <common>', '#include <common>\nuniform sampler2D sheet; uniform vec4 u0, u1; varying vec2 vP;')
        .replace('#include <map_fragment>', '#include <map_fragment>\n vec4 pt = texture2D(sheet, vUv); diffuseColor.rgb = diffuseColor.rgb * (1. - pt.a) + pt.rgb;')
        // Right below each hand, whichever way the sun stands: where it comes down
        .replace('#include <dithering_fragment>', '#include <dithering_fragment>\n for (int i = 0; i < 2; i++) { vec4 u = i == 0 ? u0 : u1; float d = length(vP - u.xy); if (u.w > 0.) { if (d < u.z) gl_FragColor.rgb *= .45; else if (d < u.z + .07) gl_FragColor.rgb = vec3(1.); } }');
    };
    const ground = new T.Mesh(geo, mat); ground.receiveShadow = true; this.scene.add(ground);
    // A charging cable runs along the rim, and every other edge gets a line to aim for
    const pipe = (pts, r, colour, closed = false) => shape(new T.TubeGeometry(new T.CatmullRomCurve3(pts.map(([x, y, z]) => new T.Vector3(x, y, -z)), closed, 'catmullrom', closed ? .5 : 0), pts.length * (closed ? 3 : 1), r, 8, closed), colour, this.scene);
    const rim = [], c = Park.Corner, hx = Park.HalfX - c, hz = Park.HalfZ - c;
    for (const [sx, sz, a0] of [[1, 1, 0], [-1, 1, 1], [-1, -1, 2], [1, -1, 3]]) for (let i = 0; i <= 8; i++) { const a = (a0 + i / 8) * Math.PI / 2; rim.push([sx * hx + Math.cos(a) * c, Park.Rim + .02, sz * hz + Math.sin(a) * c]); }
    const track = new T.CurvePath(); rim.forEach((q, i) => { const m = rim[(i + 1) % rim.length]; track.add(new T.LineCurve3(new T.Vector3(q[0], q[1], -q[2]), new T.Vector3(m[0], m[1], -m[2]))); });
    shape(new T.TubeGeometry(track, 200, .13, 8, true), '#fff7e0', this.scene);
    pipe([[Park.BedX, 2, 16.6], [Park.BedX, 2, 2.6]], .09, '#fff7e0'); pipe([[Park.BedX, 2, -2.6], [Park.BedX, 2, -16.6]], .09, '#fff7e0');
  }
  things() {
    const s = this.scene, V3 = (x, y, z) => new T.Vector3(Math.abs(x) > 34 ? x + 4 * Math.sign(x) : x, y, -z);
    const rod = (a, b, r, colour, sides = 6) => { const m = shape(new T.CylinderGeometry(r, r, a.distanceTo(b), sides), colour, s); m.position.copy(a).lerp(b, .5); m.quaternion.setFromUnitVectors(up, b.clone().sub(a).normalize()); m.receiveShadow = true; return m; };
    const pencil = (a, b, colour) => { // rubber, metal, wood, lead
      const d = b.clone().sub(a).normalize(), y = new T.Vector3(0, -.17, 0); a = a.clone().add(y); b = b.clone().add(y);
      rod(a, b, .17, colour); rod(a.clone().addScaledVector(d, -.35), a, .175, '#d9d5e6', 12); rod(a.clone().addScaledVector(d, -.7), a.clone().addScaledVector(d, -.35), .17, '#ff9ab8', 12);
      const tip = shape(new T.ConeGeometry(.17, .7, 6), '#ffd9a0', s); tip.position.copy(b).addScaledVector(d, .35); tip.quaternion.setFromUnitVectors(up, d); const lead = shape(new T.ConeGeometry(.06, .25, 6), Ink, s, false); lead.position.copy(b).addScaledVector(d, .59); lead.quaternion.copy(tip.quaternion);
    };
    pencil(V3(-4.5, 1.15, 10), V3(6.5, 1.15, 10), '#ffe14a');
    // Toy bricks hold up what's on the floor
    const brick = (x, y, z, colour) => { const b = shape(new T.BoxGeometry(1.2, .26, 1), colour, s); b.position.copy(V3(x, y + .13, z)); for (const [a, c] of [[-.4, -.32], [.4, -.32], [-.4, .32], [.4, .32]]) { const n = shape(new T.CylinderGeometry(.15, .15, .1, 12), colour, s); n.position.copy(V3(x + a, y + .3, z + c)); } };
    brick(-1.6, .55, 10, '#ff9ae8'); brick(3.6, .55, 10, '#17b26a'); brick(14, 0, -14.2, '#ff8a1f'); brick(21, 0, -14.2, '#c13cff');
    const knob = (x, y, z, r, colour) => { const e = shape(new T.SphereGeometry(r, 12, 8), colour, s); e.position.copy(V3(x, y, z)); };
    // A toothbrush
    rod(V3(24, .45, -14.2), V3(14, .45, -14.2), .17, '#c6ff4d', 14); rod(V3(14, .45, -14.2), V3(11, .45, -14.2), .13, '#fff', 14); knob(24, .45, -14.2, .19, '#c6ff4d'); knob(11, .45, -14.2, .15, '#fff');
    for (let i = 0; i < 5; i++) { const b = shape(new T.BoxGeometry(.3, .32, .5), i % 2 ? '#fff' : '#ff9ae8', s); b.position.copy(V3(11.3 + i * .36, .18, -14.2)); }
    // A broom comes down off the bed, propped up on cotton reels
    const p = Park.Rails[1].p; rod(W(p[0], -.15), W(p[1], -.15), .15, '#e0439b', 12); rod(W(p[1], -.15), W(p[2], -.15), .15, '#e9c391', 12); knob(p[1].x, p[1].y - .15, 8, .17, '#e0439b'); knob(p[2].x, p[2].y - .15, 8, .19, '#e9c391');
    const head = shape(new T.BoxGeometry(.9, .5, 4), '#17b26a', s); head.position.copy(V3(-19, 2.55, 8)); const hair = shape(new T.BoxGeometry(1.1, .5, 3.8), '#ffe14a', s); hair.position.copy(V3(-19.9, 2.5, 8));
    for (const [x, y] of [[-12, 1.65], [-7.2, .75]]) { const h = y - .15; for (const [q, r, c] of [[.07, .42, '#ffb067'], [h / 2, .28, '#c13cff'], [h - .07, .42, '#ffb067']]) { const m = shape(new T.CylinderGeometry(r, r, q === h / 2 ? h : .14, 18), c, s); m.position.copy(V3(x, q, 8)); } }
    // A recorder lies on the bed, on two dice
    rod(V3(-29, 2.44, -9), V3(-19.5, 2.44, -9), .16, '#fff3dc', 14); rod(V3(-29, 2.44, -9), V3(-27.8, 2.44, -9), .19, '#5a3018', 14); rod(V3(-20.6, 2.44, -9), V3(-19.5, 2.44, -9), .2, '#5a3018', 14); for (let i = 0; i < 6; i++) { const m = shape(new T.CylinderGeometry(.07, .07, .04, 10), Ink, s, false); m.position.copy(V3(-26.5 + i * .9, 2.6, -9)); }
    for (const x of [-27, -21.5]) { const d = shape(new T.BoxGeometry(.5, .5, .5), '#ff8a1f', s); d.position.copy(V3(x, 2.05, -9)); }
    // Headphones stretched over the donut
    const arch = new T.CatmullRomCurve3(Park.Rails[0].p.map(q => W(q, -.16)));
    shape(new T.TubeGeometry(arch, 40, .17, 10), '#2b2333', s);
    for (const o of [-1, 1]) { const x = 18 + o * 5.9, y = 2.2, cup = shape(new T.CylinderGeometry(.85, .85, .5, 24), '#c13cff', s); cup.rotation.z = Math.PI / 2; cup.position.copy(V3(x + o * .15, y, 0)); const pad = shape(new T.TorusGeometry(.6, .22, 10, 24), '#2b2333', s); pad.rotation.y = Math.PI / 2; pad.position.copy(V3(x - o * .2, y, 0)); const dot = shape(new T.CylinderGeometry(.45, .45, .1, 20), '#ffe14a', s); dot.rotation.z = Math.PI / 2; dot.position.copy(V3(x + o * .45, y, 0)); }
    // All round it stands what else is in the room. Spray cans first
    const can = (x, z, colour, word, k = 1.3) => {
      const g = new T.Group(); s.add(g); g.position.copy(V3(x, 0, z)); g.scale.setScalar(k); g.rotation.y = Math.abs(x) > 30 ? Math.atan2(-x, z * .35) : Math.atan2(-x * .35, z);
      const b = shape(new T.CylinderGeometry(1.75, 1.75, 6, 28), [toon({ map: picture(Art.can(colour, word)) }), toon({ color: '#d9d5e6' }), toon({ color: '#d9d5e6' })], g); b.position.y = 3; b.rotation.y = Math.PI / 2;
      const top = shape(new T.SphereGeometry(1.7, 24, 10, 0, 7, 0, Math.PI / 2), '#d9d5e6', g); top.scale.y = .55; top.position.y = 6;
      shape(new T.CylinderGeometry(.55, .75, .5, 18), '#fff', g).position.y = 7; shape(new T.CylinderGeometry(.42, .5, .7, 16), colour, g).position.y = 7.5;
    };
    can(-24, -28, '#17b26a', 'MINT'); can(-19.4, -29, '#ff8a1f', 'TANG', 1.1); can(21, -28, '#c13cff', 'PLUM', 1.4); can(37, 17, '#e0439b', 'GUM', 1.2); can(-37, 15, '#c6ff4d', 'LIME', 1.15);
    const at = (m, x, y, z, turn = 0) => { m.position.copy(V3(x, y, z)); m.rotation.y = turn; return m; }, ball = (r, colour, parent, x, y, z, sx = 1, sy = 1, sz = 1) => { const m = shape(new T.SphereGeometry(r, 22, 16), colour, parent); m.position.set(x, y, z); m.scale.set(sx, sy, sz); return m; };
    // The bed that the blanket hangs off, pillows, and a bear
    const cover = toon({ map: picture(Art.patch()) }); cover.map.wrapS = cover.map.wrapT = T.RepeatWrapping; cover.map.repeat.set(25 / 16, 3 / 8); at(shape(new T.BoxGeometry(84, 9, 20), cover, s), 0, 4.5, 34.2);
    ball(1, '#fff', s, -29, 11, -36, 9, 3.4, 5); ball(1, '#ffc4dc', s, -14, 10.6, -38, 7.5, 3.2, 4.4);
    const bear = new T.Group(); s.add(bear); bear.position.set(8, 9, -29); bear.scale.setScalar(1.25); const fur = '#b9783f', pale = '#f2cf9a';
    ball(2.3, fur, bear, 0, 2.2, 0, 1, 1.1, .9); ball(1.5, pale, bear, 0, 2.1, 1.05, 1, 1.15, .75); ball(1.9, fur, bear, 0, 5.8, .2); for (const o of [-1, 1]) { ball(.75, fur, bear, o * 1.5, 7.3, 0); ball(.42, pale, bear, o * 1.5, 7.3, .5); ball(1, fur, bear, o * 1.5, .7, 2.2, .9, .9, 1.5); ball(.6, pale, bear, o * 1.55, .8, 3.5, 1, 1, .4); ball(.8, fur, bear, o * 2.4, 3.2, .9, .8, 1.5, .9); ball(.2, Ink, bear, o * .7, 6.2, 1.95); } ball(.85, pale, bear, 0, 5.3, 1.7, 1.1, .8, .8); ball(.3, Ink, bear, 0, 5.6, 2.4, 1.2, .8, .7);
    // Books standing behind the records, an alarm clock, a mug
    [['#e0439b', 'MOSS'], ['#ffd23f', 'ATLAS'], ['#17b26a', 'FROGS'], ['#7a4bd1', 'SPACE'], ['#ff8a1f', 'KNOTS'], ['#fff3dc', 'GHOST']].forEach(([q, t], i) => { const m = toon({ map: picture(Art.spine(q, t)) }), h = 11 + i * 5 % 4, b = shape(new T.BoxGeometry(6, h, 2.7), [toon({ color: q }), m, toon({ color: '#fff3dc' }), toon({ color: q }), toon({ color: q }), toon({ color: q })], s); at(b, 38, h / 2, 9 - i * 2.8); });
    const clock = new T.Group(); s.add(clock); clock.position.copy(V3(37, 0, -14)); clock.rotation.y = -Math.PI / 2; const [cc, cg] = Art.canvas(256, 256); cg.fillStyle = '#fff'; cg.fillRect(0, 0, 256, 256); cg.fillStyle = cg.strokeStyle = Ink; cg.font = '44px Chango, sans-serif'; cg.textAlign = 'center'; cg.textBaseline = 'middle'; [12, 3, 6, 9].forEach((n, i) => cg.fillText(n, 128 + Math.sin(i * Math.PI / 2) * 86, 132 - Math.cos(i * Math.PI / 2) * 86)); cg.lineCap = 'round'; cg.lineWidth = 13; cg.beginPath(); cg.moveTo(170, 160); cg.lineTo(128, 128); cg.lineTo(128, 62); cg.stroke();
    const body = shape(new T.CylinderGeometry(3.4, 3.4, 2, 32), '#17b26a', clock); body.rotation.x = Math.PI / 2; body.position.y = 5; const face = new T.Mesh(new T.CircleGeometry(2.9, 32), new T.MeshBasicMaterial({ map: picture(cc) })); face.position.set(0, 5, 1.03); clock.add(face); for (const o of [-1, 1]) { const b = ball(1.3, '#ffd23f', clock, o * 2, 8.6, 0, 1, .8, 1); b.rotation.z = -o * .6; const l = shape(capsule(.3, 1.6), '#ffd23f', clock); l.position.set(o * 1.9, .3, 0); }
    // By the posters: cereal, a ball, a cube, markers
    at(shape(new T.BoxGeometry(8, 12, 2.6), [toon({ color: '#ffb52e' }), toon({ color: '#ffb52e' }), toon({ color: '#fff' }), toon({ color: '#fff' }), toon({ map: picture(Art.cereal()) }), toon({ map: picture(Art.cereal()) })], s), -6, 6, -29, -.12);
    const hoop = ball(4.2, '#ff8a1f', s, 7, 4.2, 30); for (const [a, b] of [[0, 0], [Math.PI / 2, 0], [0, Math.PI / 2]]) { const l = new T.Mesh(new T.TorusGeometry(4.22, .09, 6, 48), new T.MeshBasicMaterial({ color: Ink })); l.rotation.set(a, b, 0); hoop.add(l); } hoop.rotation.set(.4, .5, .2);
    at(shape(new T.BoxGeometry(4, 4, 4), Array.from({ length: 6 }, () => toon({ map: picture(Art.cube()) })), s), 14, 5, -27.5, .5); at(shape(new T.BoxGeometry(6, 3, 5), '#7a4bd1', s), 14, 1.5, -27.5, .1);
    for (const [x, z, c, a] of [[-13, -27, '#ffe14a', .2], [-15, -27.4, '#e0439b', -.1], [28, -27, '#c6ff4d', -.2]]) { const g = new T.Group(); g.position.copy(V3(x, 0, z)); g.rotation.z = a * .3; s.add(g); shape(new T.CylinderGeometry(.6, .6, 5, 16), '#fff', g).position.y = 2.5; shape(new T.CylinderGeometry(.66, .66, 2.4, 16), c, g).position.y = 6; }
    // Behind the toy track: the car that belongs on it, on a shoebox, and a mug
    at(shape(new T.BoxGeometry(7, 4, 15), '#ff9ec4', s), -38, 2, -2); at(shape(new T.BoxGeometry(7.4, 1.2, 15.4), '#fff3dc', s), -38, 4.4, -2);
    const car = new T.Group(); s.add(car); car.position.copy(V3(-37, 5, -2)); shape(new T.BoxGeometry(3.8, 1.3, 9), '#c6ff4d', car).position.y = 1.4; shape(new T.BoxGeometry(3.2, 1.3, 4), '#c6ff4d', car).position.set(0, 2.6, .4); shape(new T.BoxGeometry(3.3, .85, 3.2), '#2b2333', car).position.set(0, 2.6, .4); shape(new T.BoxGeometry(4, .25, 1), Ink, car).position.set(0, 3, 4.3); for (const x of [-1.9, 1.9]) for (const z of [-2.8, 2.8]) { const w = shape(new T.CylinderGeometry(1, 1, .7, 20), '#2b2333', car); w.rotation.z = Math.PI / 2; w.position.set(x, 1, z); const n = shape(new T.CylinderGeometry(.5, .5, .8, 12), '#ffd23f', car); n.rotation.z = Math.PI / 2; n.position.set(x, 1, z); }
    const mug = at(shape(new T.CylinderGeometry(2.6, 2.4, 6, 28), '#ffd23f', s), -36.5, 3, -15); at(shape(new T.CylinderGeometry(2.3, 2.3, .1, 28), '#5a3018', s, false), -36.5, 6.02, -15); const ear = shape(new T.TorusGeometry(1.5, .4, 10, 24), '#ffd23f', mug); ear.position.set(0, 0, 2.9); ear.rotation.y = Math.PI / 2;
  }
  room() {
    const s = this.scene, words = [[['FRESH', 640, 330, 200], ['WILD', 1560, 330, 220]], [['STYLE', 640, 420, 190], ['BOMB', 1560, 400, 220]], [['KICKS', 380, 480, 170], ['LOUD', 1690, 420, 200]], [['BUTTER', 660, 440, 190]]];
    [[0, -45, 0, 122], [59, 0, -Math.PI / 2, 92], [0, 45, Math.PI, 122], [-59, 0, Math.PI / 2, 92]].forEach(([x, z, r, w], i) => { const m = new T.Mesh(new T.PlaneGeometry(w, 44), new T.MeshBasicMaterial({ map: picture(Art.wall(words[i], i)), fog: false })); m.position.set(x, 21.6, z); m.rotation.y = r; s.add(m); });
    const floor = new T.Mesh(new T.PlaneGeometry(122, 122), new T.MeshBasicMaterial({ map: picture(Art.boards()), color: '#d8c4d6' })); floor.rotation.x = -Math.PI / 2; floor.position.y = -.4; s.add(floor);
    // Stars on the ceiling
    const [c, g] = Art.canvas(1024, 1024); g.fillStyle = '#4d2499'; g.fillRect(0, 0, 1024, 1024); for (let i = 0; i < 60; i++) Art.mark(g, 'star', Art.rnd(0, 1024), Art.rnd(0, 1024), Art.rnd(7, 17), '#e8ff9a', Art.rnd(0, 3), '#6b3fc0'); const top = new T.Mesh(new T.PlaneGeometry(122, 122), new T.MeshBasicMaterial({ map: picture(c), fog: false })); top.rotation.x = Math.PI / 2; top.position.y = 43; s.add(top);
  }

  /** What happened, for the eyes. */
  happen(e) {
    const at = W(e.at, .2), c = Players[e.who];
    if (e.what === 'tag') this.tag(e.who, e.spot);
    else if (e.what === 'land') this.burst(at, c, 10, 3);
    else if (e.what === 'crash') { this.burst(at, c, 40, 6); this.eyes[e.who].shake = 1; this.stamp(this.dab, c, e.at.x, e.at.z, 3.4, 3.4, 0, .9); }
    else if (e.what === 'knock') this.burst(at, '#fff', 30, 7);
    else if (e.what === 'launch' && e.long > .9) this.burst(at, '#fff7e0', 6, 2);
  }
  draw(game, dt, { eyes, orbit, won = -1, blind }) {
    this.time += dt;
    this.riders.forEach((h, p) => {
      const r = game.r[p]; h.pose(r, this.time, dt);
      const over = Math.max(0, r.pos.y - Park.height(r.pos.x, r.pos.z)); this.under[p].value.set(r.pos.x, -r.pos.z, clamp(.42 + over * .05, .4, .75), r.state === 'air' && over > .3 && Park.normal(r.pos.x, r.pos.z).y > .75 ? 1 : 0);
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