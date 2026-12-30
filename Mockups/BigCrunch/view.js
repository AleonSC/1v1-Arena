// Draws a Sim in one of the looks.
(function (out) {
const { N, FLY, HELD, GONE } = BC, col = c => new THREE.Color(c), V = (x, y, z) => new THREE.Vector3(x, y, z);
const lin = c => { const q = new THREE.Color(); q.setStyle(c, THREE.LinearSRGBColorSpace); return q; }; // colours are used exactly as written
const QUAD = 'varying vec2 vUv; void main(){ vUv=uv; gl_Position=vec4(position.xy,0.,1.); }';
const SKIN = `
#include <common>
#include <skinning_pars_vertex>
attribute float ao; varying float vAo; varying vec3 vN,vW,vL; uniform float push;
void main(){
  #include <skinbase_vertex>
  vec3 objectNormal=normal; vec3 transformed=position;
  #include <skinnormal_vertex>
  #include <skinning_vertex>
  vAo=ao; vL=position; vN=normalize(mat3(modelMatrix)*objectNormal); vec4 w=modelMatrix*vec4(transformed,1.); w.xyz+=vN*push; vW=w.xyz; gl_Position=projectionMatrix*viewMatrix*w;
}`;

class View {
  constructor(canvas) {
    const r = this.r = new THREE.WebGLRenderer({ canvas, antialias: false, powerPreference: 'high-performance', preserveDrawingBuffer: !!window.SHOT });
    r.outputColorSpace = THREE.LinearSRGBColorSpace; r.autoClear = false; THREE.ColorManagement.enabled = false;
    this.cam = new THREE.PerspectiveCamera(30, 1, 5, 400); this.at = V(0, 0, 0); this.dist = 95; this.shake = 0;
    this.time = { value: 0 }; this.dpr = { value: 1 }; this.tri = new THREE.PlaneGeometry(2, 2); this.flat = new THREE.OrthographicCamera(-1, 1, 1, -1, 0, 1);
    this.colr = new Float32Array(N * 3); this.heat = new Float32Array(N); this.cache = {}; this.rings = []; this.ray = new THREE.Raycaster(); this.floor = new THREE.Plane(V(0, 1, 0), 0);
  }
  size(w, h, dpr) {
    this.w = w; this.h = h; this.r.setPixelRatio(dpr); this.r.setSize(w, h, false); this.dpr.value = dpr; this.cam.aspect = w / h; this.cam.updateProjectionMatrix();
    for (const k of ['rt', 'b1', 'b2']) this[k] && this[k].dispose();
    const W = Math.round(w * dpr), Hh = Math.round(h * dpr), o = { type: THREE.HalfFloatType };
    this.rt = new THREE.WebGLRenderTarget(W, Hh, { ...o, samples: 4 }); this.b1 = new THREE.WebGLRenderTarget(W >> 2, Hh >> 2, o); this.b2 = new THREE.WebGLRenderTarget(W >> 2, Hh >> 2, o);
  }
  pass(mat, target) { this.pq = this.pq || new THREE.Mesh(this.tri); this.pq.frustumCulled = false; this.pq.material = mat; this.r.setRenderTarget(target || null); this.r.render(this.pq, this.flat); }
  shader(vs, fs, uniforms, o) { return new THREE.ShaderMaterial({ vertexShader: vs, fragmentShader: fs, uniforms: Object.assign({ time: this.time, dpr: this.dpr }, uniforms), ...o }); }
  look(id) {
    this.id = id; const L = this.L = LOOKS[id]; this.pal = L.pal.map(p => p.map(lin)); this.fresh = true;
    if (!this.cache[id]) this.cache[id] = this.build(L);
    this.C = this.cache[id];
  }
  build(L) {
    const add = L === LOOKS.deep, S = new THREE.Scene(), C = { S }, team = L.team.map(lin), tint = i => i < 2 ? team[i] : lin(L.pal[2][0]);
    C.sky = new THREE.WebGLRenderTarget(2048, 1280, { type: THREE.HalfFloatType });
    const bake = this.shader(QUAD, `varying vec2 vUv; ${NOISE} ${L.sky} void main(){ vec2 p=(vUv-.5)*vec2(3.2,2.); gl_FragColor=vec4(sky(p),1.); }`, {}); this.pass(bake, C.sky); bake.dispose();
    C.back = this.shader(QUAD, 'varying vec2 vUv; uniform sampler2D tx; uniform vec2 off,sc; void main(){ gl_FragColor=texture2D(tx,(vUv-.5)*sc+.5+off); }', { tx: { value: C.sky.texture }, off: { value: new THREE.Vector2() }, sc: { value: new THREE.Vector2(1, 1) } }, { depthTest: false, depthWrite: false });
    // the swarm
    const g = C.geo = new THREE.BufferGeometry(), seed = new Float32Array(N).map((_, i) => (i * .61803) % 1);
    g.setAttribute('position', new THREE.BufferAttribute(new Float32Array(N * 3), 3).setUsage(THREE.DynamicDrawUsage)); g.setAttribute('tone', new THREE.BufferAttribute(this.colr, 3).setUsage(THREE.DynamicDrawUsage)); g.setAttribute('heat', new THREE.BufferAttribute(this.heat, 1).setUsage(THREE.DynamicDrawUsage)); g.setAttribute('size', new THREE.BufferAttribute(new Float32Array(N), 1)); g.setAttribute('seed', new THREE.BufferAttribute(seed, 1));
    const ball = this.shader(`attribute vec3 tone; attribute float size,seed,heat; varying vec3 vCol; varying float vSeed,vHeat,vPx; uniform float px; void main(){ vCol=tone; vSeed=seed; vHeat=heat; vec4 m=viewMatrix*vec4(position,1.); gl_Position=projectionMatrix*m; vPx=max(1.6,size*px/-m.z); gl_PointSize=vPx; if(position.y<-500.) gl_Position=vec4(9.,9.,9.,1.); }`,
      `varying vec3 vCol; varying float vSeed,vHeat,vPx; uniform float time,dpr; ${NOISE} void main(){ vec2 p=gl_PointCoord*2.-1.; p.y=-p.y; float rr=dot(p,p); if(rr>1.) discard; vec3 n=vec3(p,sqrt(1.-rr)); float seed=vSeed,heat=vHeat,px=vPx; vec3 col; ${L.ball} gl_FragColor=vec4(col,1.); }`, { px: { value: 1 } });
    C.ball = ball; const pts = new THREE.Points(g, ball); pts.frustumCulled = false; pts.renderOrder = 3; S.add(pts);
    // streaks behind thrown planets
    const sg = C.streak = new THREE.BufferGeometry(); sg.setAttribute('position', new THREE.BufferAttribute(new Float32Array(3000 * 6), 3).setUsage(THREE.DynamicDrawUsage)); sg.setAttribute('color', new THREE.BufferAttribute(new Float32Array(3000 * 8), 4).setUsage(THREE.DynamicDrawUsage));
    const sl = new THREE.LineSegments(sg, new THREE.LineBasicMaterial({ vertexColors: true, transparent: true, depthWrite: false, toneMapped: false })); sl.frustumCulled = false; sl.renderOrder = 4; S.add(sl);
    // each galaxy: glow or plate below, black hole, ring of a power
    C.gal = [0, 1, 2, 3, 4, 5, 6].map(i => {
      const u = { team: { value: tint(i) }, danger: { value: 0 }, spin: { value: 1 }, look: { value: new THREE.Vector2() }, blink: { value: 1 }, open: { value: 0 }, hr: { value: .1 } }, q = {};
      const plane = (fs, o, order, ring) => { const m = new THREE.Mesh(new THREE.PlaneGeometry(2, 2), this.shader('varying vec2 vUv; void main(){ vUv=uv; gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.); }', `varying vec2 vUv; uniform float time,dpr,danger,spin,blink,open,hr; uniform vec2 look; uniform vec3 team; ${NOISE} void main(){ vec2 p=vUv*2.-1.; vec3 col; float alpha; ${fs} ${add && !ring ? 'gl_FragColor=vec4(col,0.);' : 'gl_FragColor=vec4(col*alpha,alpha);'} }`, u, { transparent: true, depthWrite: false, blending: THREE.CustomBlending, blendSrc: THREE.OneFactor, blendDst: THREE.OneMinusSrcAlphaFactor, ...o })); m.renderOrder = order; S.add(m); return m; };
      const pre = 'float r=length(p); if(r>1.) discard; float a=atan(p.y,p.x);';
      q.disc = plane(pre + L.disc + (add ? ' col*=smoothstep(hr*.96,hr*1.1,r);' : ''), {}, 0); q.disc.rotation.x = -Math.PI / 2;
      q.flat = plane(pre + L.flat, {}, 1); q.flat.rotation.x = -Math.PI / 2;
      q.hole = plane('p*=2.; float r=length(p); ' + L.hole, {}, 2);
      q.ball = new THREE.Mesh(new THREE.SphereGeometry(1, 40, 28), new THREE.MeshBasicMaterial({ color: L === LOOKS.deep ? 0 : 0x0a0512, colorWrite: L === LOOKS.deep })); q.ball.renderOrder = -1; S.add(q.ball);
      if (i < 2) {
        q.ring = plane(`float r=length(p); float a=atan(p.y,p.x); float w=abs(r-.93); col=vec3(0.); alpha=0.;
          if(kind==0.){ alpha=smoothstep(.055,.045,w)*(.55+.45*step(.5,fract(a*18./6.2832+time*.6))); col=mix(team,vec3(1.),.6)*1.3; }
          else if(kind==1.){ alpha=smoothstep(.05,.04,abs(r-.9))*step(.35,fract(a*5./6.2832-time*1.4*spin+r*2.)); col=team*1.2; }
          else if(kind==2.){ float s=abs(fract(a*18./6.2832)-.5)*2., t=fract(time*.9), y=(1.-r)/.2-t*.5; float q=y-s*.55; alpha=step(.0,q)*step(q,.32)*step(r,.99)*step(s,.62)*(.85-t*.5); col=vec3(1.,.16,.24); }
          else { float b=step(.3,fract(a*26./6.2832)); alpha=(smoothstep(.09,.08,w)*b+smoothstep(.012,.006,abs(r-.81)))*.95; col=vec3(.16,.13,.24)+.25*step(.6,fract(a*26./6.2832)); } alpha*=fade;`, {}, 2, true);
        q.ring.material.uniforms.kind = { value: 0 }; q.ring.material.uniforms.fade = { value: 0 }; q.ring.material.fragmentShader = q.ring.material.fragmentShader.replace('uniform vec2 look;', 'uniform vec2 look; uniform float kind,fade;'); q.ring.rotation.x = -Math.PI / 2;
      }
      return Object.assign(q, { u });
    });
    // shock rings
    C.waves = Array.from({ length: 8 }, () => { const m = new THREE.Mesh(new THREE.PlaneGeometry(2, 2), this.shader('varying vec2 vUv; void main(){ vUv=uv; gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.); }', 'varying vec2 vUv; uniform vec3 c; uniform float k; void main(){ float r=length(vUv*2.-1.); float a=smoothstep(.1*k+.01,0.,abs(r-.88))*k; gl_FragColor=vec4(c*a,a*.8); }', { c: { value: col('#fff') }, k: { value: 0 } }, { transparent: true, depthWrite: false, blending: THREE.CustomBlending, blendSrc: THREE.OneFactor, blendDst: THREE.OneMinusSrcAlphaFactor })); m.rotation.x = -Math.PI / 2; m.visible = false; m.renderOrder = 5; S.add(m); return m; });
    // aim dots
    C.aim = Array.from({ length: 14 }, () => { const m = new THREE.Mesh(new THREE.CircleGeometry(1, 20), new THREE.MeshBasicMaterial({ color: L === LOOKS.gumball ? 0xffffff : tint(0), transparent: true, depthWrite: false })); m.rotation.x = -Math.PI / 2; m.visible = false; m.renderOrder = 6; S.add(m); return m; });
    // gods
    C.gods = L.gods.map((spec, t) => {
      const K = L.kinds(t), made = {}, mat = kind => made[kind] || (made[kind] = this.godMat(L, K[kind] || K.metal, team[t], team[1 - t], kind));
      const g = new Gods.God(spec, mat, true); g.root.scale.setScalar(spec.build.baby ? 3.5 : 2.95); g.y = 5; S.add(g.root); g.mats = made; return g;
    });
    // finish
    C.down = this.shader(QUAD, 'varying vec2 vUv; uniform sampler2D tx; uniform vec2 px; void main(){ vec3 c=vec3(0.); for(int x=-1;x<=1;x+=2) for(int y=-1;y<=1;y+=2) c+=min(vec3(6.),texture2D(tx,vUv+px*vec2(float(x),float(y))).rgb); c*=.25; float l=max(c.r,max(c.g,c.b)); gl_FragColor=vec4(c*smoothstep(.55,1.3,l),1.); }', { tx: { value: null }, px: { value: new THREE.Vector2() } });
    C.blur = this.shader(QUAD, 'varying vec2 vUv; uniform sampler2D tx; uniform vec2 d; void main(){ vec3 c=vec3(0.); float s=0.; for(int i=-7;i<=7;i++){ float w=exp(-float(i*i)/16.); c+=w*texture2D(tx,vUv+d*float(i)).rgb; s+=w; } gl_FragColor=vec4(c/s,1.); }', { tx: { value: null }, d: { value: new THREE.Vector2() } });
    C.end = this.shader(QUAD, `varying vec2 vUv; uniform sampler2D tx,bl; uniform float time,dpr,bloomK,asp,lens,dark; uniform vec3 holes[7]; ${NOISE} void main(){ vec2 u=vUv; vec2 q=(vUv-.5)*vec2(asp,1.)*1.15;
      if(lens>0.) for(int i=0;i<7;i++){ vec2 d=(vUv-holes[i].xy)*vec2(asp,1.); float r=length(d),R=holes[i].z; if(R>0.&&r>R*.98&&r<R*7.){ float k=R*R*.36/r*smoothstep(R*7.,R*2.,r)*lens; u-=d/r*k/vec2(asp,1.); } }
      vec3 c=texture2D(tx,u).rgb, bloomC=texture2D(bl,vUv).rgb; if(lens>0.) for(int i=0;i<7;i++){ float r=length((vUv-holes[i].xy)*vec2(asp,1.)),R=holes[i].z; if(R>0.) bloomC*=mix(.12,1.,smoothstep(R*1.1,R*1.34,r)); } ${L.finish} c*=1.-dark; gl_FragColor=vec4(c,1.); }`, { tx: { value: null }, bl: { value: null }, bloomK: { value: L.bloom }, lens: { value: L.lens }, asp: { value: 1 }, dark: { value: 0 }, holes: { value: Array.from({ length: 7 }, () => V(0, 0, 0)) } });
    return C;
  }
  godMat(L, [base, a, glow], team, team2, kind) {
    const u = { base: { value: lin(base) }, team: { value: team }, team2: { value: team2 }, gloss: { value: a }, kindMix: { value: a }, glow: { value: glow }, fade: { value: 0 }, push: { value: 0 } };
    const m = this.shader(SKIN, `varying float vAo; varying vec3 vN,vW,vL; uniform vec3 base,team,team2; uniform float time,dpr,gloss,kindMix,glow,fade; ${NOISE} void main(){ if(fade>0.&&fbm3(vW*.9)<fade*.95) discard; vec3 v=normalize(cameraPosition-vW),n=normalize(vN); ${kind === 'sash' ? 'if(dot(n,v)<0.) n=-n;' : ''} float ao=vAo; vec3 col; ${L.god} ${kind === 'sash' && L.lens ? 'col=team*(.10+.9*pow(1.-abs(dot(n,v)),1.5))*(.5+.9*fbm3(vW*.8+time*.3));' : ''} gl_FragColor=vec4(col,1.); }`, u, Object.assign({ side: kind === 'sash' ? THREE.DoubleSide : THREE.FrontSide }, kind === 'sash' && L.lens ? { transparent: true, depthWrite: false, blending: THREE.AdditiveBlending } : {}));
    if (L.ink && kind !== 'eye' && kind !== 'sash') m.userData.ink = [this.shader(SKIN, 'varying vec3 vW; uniform float fade; ' + NOISE + ' void main(){ if(fade>0.&&fbm3(vW*.9)<fade*.95) discard; gl_FragColor=vec4(.03,.01,.07,1.); }', { push: { value: .085 }, fade: u.fade }, { side: THREE.BackSide })];
    return m;
  }
  wave(x, z, c, size, slow) { this.rings.push({ x, z, c: c.isColor ? c : lin(c), size, k: 1, slow: slow || 1 }); if (this.rings.length > 8) this.rings.shift(); }
  aimAt(px, py) { this.ray.setFromCamera(new THREE.Vector2(px / this.w * 2 - 1, 1 - py / this.h * 2), this.cam); const p = V(0, 0, 0); return this.ray.ray.intersectPlane(this.floor, p) ? p : null; }
  camera(sim, dt, still) {
    const a = sim.G[0], b = sim.G[1], c = this.cam, end = sim.over && sim.over.t > .3;
    let mx = (a.x + b.x) / 2, mz = (a.z + b.z) / 2, half = Math.abs(a.x - b.x) / 2 + 14, dz = Math.abs(a.z - b.z) / 2, tall = 18.5, rim = 11.5;
    if (this.close) { const g = sim.G[this.close - 1]; mx = g.x; mz = g.z; half = 11.5; dz = 0; tall = 14.5; rim = 4; }
    const p = this.close ? .46 : .66, t = Math.tan(c.fov * Math.PI / 360), top = tall * Math.cos(p) + dz * Math.sin(p), bot = (dz + rim) * Math.sin(p) * 1.15; // room for the god above and the rim below
    const need = Math.max(half / (t * c.aspect), (top + bot) / 2 / t, this.close ? 20 : 62) * (end ? 1.12 : 1), k = still ? 1 : 1 - Math.exp(-dt * 1.8);
    this.dist += (need - this.dist) * k; this.at.x += (mx - this.at.x) * k; this.at.z += (mz - this.at.z) * k; this.at.y += ((top - bot) / 2 / Math.cos(p) - this.at.y) * k;
    const s = this.shake; this.shake *= Math.exp(-dt * 5); const jx = Math.sin(this.time.value * 71) * s, jy = this.at.y + Math.sin(this.time.value * 83) * s;
    c.position.set(this.at.x + jx, Math.sin(p) * this.dist + jy, this.at.z + Math.cos(p) * this.dist); c.lookAt(this.at.x + jx, jy, this.at.z); c.updateMatrixWorld();
  }
  draw(sim, dt, still) {
    const C = this.C, L = this.L, G = sim.G, T = this.time.value += dt, r = this.r; this.camera(sim, dt, still);
    // colours follow the owner, so stolen planets slowly change sides
    const cl = this.colr, ht = this.heat, pal = this.pal, kk = this.fresh ? 1 : 1 - Math.exp(-dt * 1.6); this.fresh = false;
    const sp = C.streak.attributes.position.array, sc = C.streak.attributes.color.array; let sn = 0;
    for (let i = 0; i < N; i++) {
      const m = sim.mode[i]; if (m === GONE) continue; const p = pal[Math.min(2, sim.own[i])][i % 5], a = i * 3;
      cl[a] += (p.r - cl[a]) * kk; cl[a + 1] += (p.g - cl[a + 1]) * kk; cl[a + 2] += (p.b - cl[a + 2]) * kk;
      const hot = m === FLY && sim.age[i] < 1.6 && sim.by[i] >= 0 ? 1 : m === HELD ? .8 : 0; ht[i] += (hot - ht[i]) * .2;
      if (hot && m === FLY && sn < 3000 && (i & 1)) { const s = sn * 6, q = sn * 8, w = .055, v = sim.vel, x = sim.pos; sp[s] = x[a]; sp[s + 1] = x[a + 1]; sp[s + 2] = x[a + 2]; sp[s + 3] = x[a] - v[a] * w; sp[s + 4] = x[a + 1] - v[a + 1] * w; sp[s + 5] = x[a + 2] - v[a + 2] * w; for (let e = 0; e < 2; e++) { sc[q + e * 4] = cl[a]; sc[q + e * 4 + 1] = cl[a + 1]; sc[q + e * 4 + 2] = cl[a + 2]; sc[q + e * 4 + 3] = e ? 0 : .75; } sn++; }
    }
    C.streak.setDrawRange(0, sn * 2); C.streak.attributes.position.needsUpdate = C.streak.attributes.color.needsUpdate = true;
    const at = C.geo.attributes; at.position.array.set(sim.pos); at.position.needsUpdate = at.tone.needsUpdate = at.heat.needsUpdate = true; if (C.sim !== sim) { C.sim = sim; at.size.array.set(sim.size); at.size.needsUpdate = true; }
    C.ball.uniforms.px.value = 2 * this.h * this.dpr.value / (2 * Math.tan(this.cam.fov * Math.PI / 360));
    const q = this.cam.quaternion;
    C.gal.forEach((o, i) => {
      const g = G[i], on = g.alive && g.R > .1; for (const k of ['disc', 'flat', 'hole', 'ball']) o[k].visible = on; if (o.ring) o.ring.visible = false; if (!on) return;
      const R = g.R * (1 + g.pulse * .1), full = Math.min(1, g.n / 700); o.disc.visible = full > .03;
      o.disc.position.set(g.x, L.lens ? -.1 : -1.1, g.z); o.disc.scale.setScalar((g.out + .6) * Math.max(.2, full)); o.flat.position.set(g.x, .05, g.z); o.flat.scale.setScalar(R * 2.9); o.ball.position.set(g.x, 0, g.z); o.ball.scale.setScalar(R);
      o.hole.position.set(g.x, 0, g.z).addScaledVector(this.cam.position.clone().sub(o.ball.position).normalize(), L.lens ? 0 : R * 1.03); o.hole.quaternion.copy(q); o.hole.scale.setScalar(R * 2);
      const u = o.u; u.hr.value = R / o.disc.scale.x; u.danger.value = i < 2 ? Math.max(0, Math.min(1, (g.m - 68) / 18)) : 0; u.spin.value = -g.spin; u.open.value += (Math.min(1, g.pulse * 2.2) - u.open.value) * .2; u.blink.value = Math.sin(T * 1.1 + i * 2) > .985 ? 6 : 1;
      const f = G[i === 0 ? 1 : 0]; u.look.value.set(f.x - g.x, -(f.z - g.z) * .6).normalize();
      if (o.ring) { const k = [[0, 0], [1, 1], [3, 2], [4, 3]].find(k => g.on[k[0]] > 0); if (k) { o.ring.visible = true; const u = o.ring.material.uniforms; u.kind.value = k[1]; u.fade.value = Math.min(1, g.on[k[0]] * 3); o.ring.position.set(g.x, 1.1, g.z); o.ring.scale.setScalar(g.out + 1.8); } }
    });
    C.waves.forEach((m, i) => { const w = this.rings[i]; m.visible = !!w; if (!w) return; w.k -= dt * 1.25 / w.slow; m.position.set(w.x, .8, w.z); m.scale.setScalar(w.size * (1.05 - w.k * w.k)); m.material.uniforms.c.value.copy(w.c); m.material.uniforms.k.value = Math.max(0, w.k); }); this.rings = this.rings.filter(w => w.k > 0);
    const me = G[0], show = me.in.hold && !sim.over; C.aim.forEach((m, i) => { m.visible = show; if (show) { const d = me.out + 5 + i * 2.6 + (T * 6 % 2.6); m.position.set(me.x + me.aimx * d, .3, me.z + me.aimz * d); m.scale.setScalar(.34 - i * .015); m.material.opacity = (1 - i / 14) * (.4 + .6 * me.wind); } });
    C.gods.forEach((g, i) => {
      const o = G[i], f = G[1 - i], gone = sim.over && sim.over.loser === i ? Math.min(1, sim.over.t / 2.6) : (sim.over && !o.alive ? 1 : 0);
      g.px = g.px == null || still ? o.x : g.px + (o.x - g.px) * (1 - Math.exp(-dt * 6)); g.pz = g.pz == null || still ? o.z : g.pz + (o.z - g.pz) * (1 - Math.exp(-dt * 6));
      g.root.position.set(g.px, g.y + Math.sin(T * 1.25 + i * 2) * .3 - gone * 5, g.pz - 1.6);
      const dx = f.x - o.x, dz = f.z - o.z, l = Math.hypot(dx, dz) + .01, want = Math.atan2(dx / l * .8, .75 + dz / l * .35); g.yaw = g.yaw == null || still ? want : g.yaw + (want - g.yaw) * .08; g.root.rotation.y = g.yaw;
      const c = Math.cos(g.yaw), s = Math.sin(g.yaw), loc = (x, z) => ({ x: x * c - z * s, z: x * s + z * c });
      g.pose({ push: gone ? { x: 0, z: 0 } : loc(o.gx || 0, o.gz || 0), aim: loc(o.aimx, o.aimz), wind: o.wind, threw: o.threw, cast: o.cast, dead: gone, t: T, dt: still ? .5 : dt, look: 0 });
      for (const k in g.mats) g.mats[k].uniforms.fade.value = gone * 1.1; g.root.visible = gone < 1;
    });
    // draw
    const W = this.rt.width, H = this.rt.height; C.back.uniforms.sc.value.set(Math.min(1, this.cam.aspect / 1.6) * .9, Math.min(1, 1.6 / this.cam.aspect) * .9); C.back.uniforms.off.value.set(this.at.x * .0012, -this.at.z * .0012);
    r.setRenderTarget(this.rt); r.clear(); this.pass(C.back, this.rt); r.render(C.S, this.cam);
    const e = C.end.uniforms; if (L.bloom) { const d = C.down.uniforms; d.tx.value = this.rt.texture; d.px.value.set(1 / W, 1 / H); this.pass(C.down, this.b1); for (let i = 0; i < 2; i++) { const b = C.blur.uniforms; b.tx.value = this.b1.texture; b.d.value.set((1 + i * 1.6) / this.b1.width, 0); this.pass(C.blur, this.b2); b.tx.value = this.b2.texture; b.d.value.set(0, (1 + i * 1.6) / this.b1.height); this.pass(C.blur, this.b1); } }
    e.tx.value = this.rt.texture; e.bl.value = this.b1.texture; e.asp.value = this.cam.aspect; e.dark.value = sim.over && sim.over.how === 'crunch' ? Math.max(0, Math.min(.0, sim.over.t)) : 0;
    G.forEach((g, i) => { const h = e.holes.value[i], p = V(g.x, 0, g.z), d = p.distanceTo(this.cam.position); p.project(this.cam); h.set(p.x * .5 + .5, p.y * .5 + .5, g.alive ? g.R / d / (2 * Math.tan(this.cam.fov * Math.PI / 360)) : 0); });
    this.pass(C.end, null);
  }
}
out.View = View;
})(window);
