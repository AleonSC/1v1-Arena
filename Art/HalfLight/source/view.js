// Draws it the PlayStation 1 way: 240 lines, corners that jump to whole pixels, swimming textures, 32 shades with a dither.
// The light is drawn a second time by itself, blurred at full smoothness, and laid under and over those pixels.
const LINES = 240;
const YOU = [.12, .85, 1], RIVAL = [1, .68, .05];

// The light under the track is the speedometer: deep blue, violet, pink, white.
const HEAT = [[0, [.05, .16, .75]], [300, [.16, .2, 1]], [520, [.5, .16, 1]], [720, [1, .12, .82]], [880, [1, .42, .72]], [1000, [1, .86, .96]]];
function heat(v) { let i = 1; while (i < HEAT.length - 1 && v > HEAT[i][0]) i++; const [a, A] = HEAT[i - 1], [b, B] = HEAT[i], t = clamp((v - a) / (b - a), 0, 1); return A.map((c, k) => c + (B[k] - c) * t); }

function paint(w, h, f) {
  const d = new Uint8Array(w * h * 4); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) f(x, y).forEach((c, i) => d[(y * w + x) * 4 + i] = clamp(c * 255, 0, 255));
  const t = new THREE.DataTexture(d, w, h); t.wrapS = t.wrapT = THREE.RepeatWrapping; t.needsUpdate = true; return t;
}
const grain = (x, y) => dice(x * 374 + y * 6682 + 9)();
// Four floor plates in one picture; the last number is how much light comes through.
const plates = () => paint(128, 128, (X, Y) => {
  const tile = (X >> 6) + (Y >> 6) * 2, x = X & 63, y = Y & 63, n = grain(X >> 1, Y >> 1), streak = grain(x >> 1, 900 + tile);
  let c = .17 + .07 * n + .06 * streak, e = 0, blue = 1.35;
  if (x > 60 || y < 1) c *= .45; if (x === 7 || x === 58) c *= 1.25;
  if ((x === 12 || x === 54) && (y % 16 === 6 || y % 16 === 7)) c *= 1.9;
  if (y < 3) e = tile === 1 ? .28 : .5;
  if (tile === 0 || tile === 3) { if (x < 6) e = 1; else if (x < 9) e = .3; }
  if (tile === 2 && y > 14 && y < 50 && x > 18 && x < 48) { c *= .5; if (y % 9 < 3) e = .6; }
  if (tile === 3) { const q = Math.abs(x - 34) + (y - 14); if (y > 10 && y < 56 && Math.abs(x - 34) < 18 && ((q % 18) + 18) % 18 < 5) e = .85; }
  return [c * .92, c, c * blue, e];
});
const windows = () => paint(32, 64, (x, y) => { const lit = x % 4 > 0 && x % 4 < 3 && y % 5 > 1 && grain(x >> 2, y / 5 | 0) > .66, c = .1 + .05 * grain(x, y); return [c * .8, c, c * 1.6, lit ? .4 + .6 * grain(y / 5 | 0, x >> 2) : 0]; });
const hazard = () => paint(32, 32, (x, y) => { if (x < 2 && y < 2) return [.5, .1, .1, 1]; const s = (x + y) % 16 < 8, edge = y > 28 || y < 2; return s || edge ? [.9, .16, .16, edge ? 1 : .75] : [.16, .1, .13, 0]; });
const plain = () => paint(2, 2, () => [1, 1, 1, 1]);
const wallTex = () => paint(8, 32, (x, y) => { const e = y > 27 ? 1 : y < 3 ? .8 : .2 + .32 * y / 32; return [0, 0, 0, e * (x === 0 ? .8 : 1)]; });

const VERT = `attribute vec3 aCol;attribute vec4 aGlow;attribute float aS;uniform vec2 uGrid,uFogR;uniform float uWarp;varying vec3 vC,vT;varying vec4 vG;varying float vF,vS;
void main(){vec4 mv=modelViewMatrix*vec4(position,1.);vec4 p=projectionMatrix*mv;vF=smoothstep(uFogR.x,uFogR.y,length(mv.xyz));
if(p.w>.3){vec2 g=uGrid*.5;p.xy=floor(p.xy/p.w*g+.5)/g*p.w;}
float w=mix(1.,max(p.w,3.),uWarp);vT=vec3(uv*w,w);vC=aCol;vG=aGlow;vS=aS;gl_Position=p;}`;
const FRAG = `uniform sampler2D map;uniform vec3 uUnder,uFog;uniform float uOnly,uPanel,uFlow,uBounce,uGain;varying vec3 vC,vT;varying vec4 vG;varying float vF,vS;
void main(){vec4 t=texture2D(map,vT.xy/vT.z);vec3 e=mix(vG.rgb,uUnder*vG.r,vG.a)*t.a*uGain;
if(vG.a>.5)e*=.62+1.1*step(.7,fract((vS-uFlow)/110.));
vec3 c=t.rgb*vC*uPanel+t.rgb*uUnder*uBounce;
gl_FragColor=vec4(uOnly>.5?e*(1.-vF):mix(c+e,uFog,vF),1.);}`;
const SKY = `varying vec2 vP;uniform mat4 uCam;uniform vec2 uTan;uniform vec3 uFog,uUnder,uEye,uSun;uniform float uOnly;
float h(vec2 p){return fract(sin(dot(p,vec2(12.98,78.23)))*43758.5);}
float n(float x){float i=floor(x),f=fract(x);return mix(h(vec2(i,1.)),h(vec2(i+1.,1.)),f);}
void main(){vec3 d=normalize((uCam*vec4(vP*uTan,-1.,0.)).xyz);float az=atan(d.x,-d.z),y=d.y;vec3 c,e=vec3(0.);
if(y>0.){float k=pow(1.-y,3.);c=mix(vec3(.02,.03,.11),vec3(.16,.07,.3),k);c=mix(c,vec3(.62,.2,.42),pow(1.-y,14.)*.7);
 vec3 q=floor(d*75.);float r=h(q.xy+q.z*7.31);if(r>.988&&y>.1)c+=vec3(.7,.8,1.)*(r-.988)*70.*step(length(fract(d*75.)-.5),.42);
 // an eclipse: a black disc with the light of the sun round it
 float a=acos(clamp(dot(d,uSun),-1.,1.)),R=.23;vec3 v=d-uSun*dot(d,uSun);float ray=n(atan(v.y,v.x-v.z*.3)*9.+20.);
 float cor=smoothstep(.36+.12*ray,0.,a-R)*(.35+.65*smoothstep(.09,0.,a-R));if(a>R){vec3 L=vec3(1.,.82,.72)*cor*cor*1.2;c+=L;e+=L*.75*step(a-R,.05)+L*.12;}else c=vec3(.012,.012,.04);
 float m=.05+.1*n(az*7.)+.05*n(az*21.)+.02*n(az*50.);if(y<m){c=mix(vec3(.13,.05,.22),vec3(.3,.1,.32),clamp((m-y)*5.,0.,1.));e*=0.;if(m-y<.006){c=vec3(.75,.35,.6);}}
}else{float H=uEye.y+900.;vec2 p=uEye.xz+d.xz/max(-y,.0001)*H;float f=exp(-length(p-uEye.xz)/3600.);vec2 g=abs(fract(p/160.)-.5);float w=.03+.02/max(-y,.04);float l=step(.5-w,max(g.x,g.y));
 vec2 cell=floor(p/160.);float lit=step(.86,h(cell));c=mix(vec3(.3,.1,.32),vec3(.03,.03,.1),clamp(-y*3.,0.,1.));vec3 L=uUnder*l*f*.55+vec3(.5,.7,1.)*lit*f*.16;c+=L;e+=L*.5;}
gl_FragColor=vec4(uOnly>.5?e:c,1.);}`;
const QUAD = 'varying vec2 vP;void main(){vP=position.xy;gl_Position=vec4(position.xy,0.,1.);}';
const BLUR = 'varying vec2 vP;uniform sampler2D map;uniform vec2 d;void main(){vec2 u=vP*.5+.5;vec3 c=texture2D(map,u).rgb*.227;c+=(texture2D(map,u+d*1.385).rgb+texture2D(map,u-d*1.385).rgb)*.316;c+=(texture2D(map,u+d*3.231).rgb+texture2D(map,u-d*3.231).rgb)*.0703;gl_FragColor=vec4(c,1.);}';
const JOIN = `varying vec2 vP;uniform sampler2D tPix,tA,tB,tC,tD,tHud;uniform vec2 uLow,uAim;uniform float uShow,uSmear,uFlash,uSplit;uniform vec3 uTint;
float bayer(vec2 p){vec2 a=mod(p,2.),b=mod(floor(p*.5),2.);return (mod(a.x*2.+a.y*3.,4.)*4.+mod(b.x*2.+b.y*3.,4.))/16.;}
vec3 light(vec2 u){return texture2D(tA,u).rgb*.55+texture2D(tB,u).rgb*.6+texture2D(tC,u).rgb*.62+texture2D(tD,u).rgb*.75;}
void main(){vec2 u=vP*.5+.5,q=floor(u*uLow),s=(q+.5)/uLow;vec2 o=(s-uAim)*uSplit;
vec3 c=vec3(texture2D(tPix,s+o).r,texture2D(tPix,s).g,texture2D(tPix,s-o).b);
c=floor(clamp(c,0.,1.)*31.+bayer(q)*.95)/31.;
vec3 g=vec3(0.);for(int i=0;i<8;i++)g+=light(mix(u,uAim,float(i)*uSmear/8.));g/=8.;
if(uShow<.5)g*=0.;if(uShow>1.5)c*=0.;
c=c+g*(1.05-.45*c)+uTint*uFlash;
vec4 h=texture2D(tHud,vec2(s.x,s.y));c=mix(c,h.rgb,h.a);gl_FragColor=vec4(c,1.);}`;

// Quads that change every frame: walls of light, sparks, streaks of air.
class Loose {
  constructor(max, mat) { this.max = max; this.g = new THREE.BufferGeometry(); this.a = {}; for (const [n, k] of [['position', 3], ['uv', 2], ['aCol', 3], ['aGlow', 4], ['aS', 1]]) { this.a[n] = new THREE.BufferAttribute(new Float32Array(max * 6 * k), k); this.g.setAttribute(n, this.a[n]); } this.mesh = new THREE.Mesh(this.g, mat); this.mesh.frustumCulled = false; this.n = 0; }
  start() { this.n = 0; }
  quad(a, b, c, d, L, u0 = 0, u1 = 1) { if (this.n >= this.max) return; let i = this.n++ * 6; for (const [v, x, y] of [[a, u0, 0], [b, u1, 0], [c, u1, 1], [a, u0, 0], [c, u1, 1], [d, u0, 1]]) { this.a.position.setXYZ(i, v.x, v.y, v.z); this.a.uv.setXY(i, x, y); this.a.aGlow.setXYZW(i, L[0], L[1], L[2], 0); i++; } }
  end() { this.g.setDrawRange(0, this.n * 6); for (const k of ['position', 'uv', 'aGlow']) this.a[k].needsUpdate = true; }
}

class View {
  constructor(canvas) {
    this.canvas = canvas; this.gl = new THREE.WebGLRenderer({ canvas, antialias: false, preserveDrawingBuffer: true }); this.gl.autoClear = false;
    this.scene = new THREE.Scene(); this.cam = new THREE.PerspectiveCamera(70, 1, .4, 1600); this.cam.matrixAutoUpdate = false;
    const u = this.u = { uGrid: { value: new THREE.Vector2() }, uFogR: { value: new THREE.Vector2(260, 860) }, uFog: { value: V() }, uUnder: { value: V() }, uOnly: { value: 0 }, uFlow: { value: 0 } };
    const mat = (map, o = {}, p = {}) => new THREE.ShaderMaterial({ vertexShader: VERT, fragmentShader: FRAG, side: THREE.DoubleSide, uniforms: { ...u, map: { value: map }, uWarp: { value: .6 }, uPanel: { value: 1 }, uBounce: { value: 0 }, uGain: { value: 1 }, ...o }, ...p });
    const add = { blending: THREE.AdditiveBlending, depthWrite: false, transparent: true };
    this.m = { pipe: mat(plates(), { uBounce: { value: .5 } }), bits: mat(plain(), { uWarp: { value: 0 } }), towers: mat(windows(), { uWarp: { value: .3 } }), gate: mat(hazard()), bike: mat(plain(), { uWarp: { value: 0 }, uBounce: { value: .12 } }), wall: mat(wallTex(), { uWarp: { value: 0 } }, add), air: mat(plain(), { uWarp: { value: 0 } }, add) };
    this.m.wall.uniforms.uFog = this.m.air.uniforms.uFog = { value: V() };
    this.chunks = new Map(); this.slabs = {}; this.gates = new Map();
    this.bikes = [YOU, RIVAL].map(c => { const b = new THREE.Mesh(makeBike(c), this.m.bike); b.matrixAutoUpdate = false; b.frustumCulled = false; this.scene.add(b); return b; });
    this.walls = new Loose(500, this.m.wall); this.air = new Loose(500, this.m.air); this.scene.add(this.walls.mesh, this.air.mesh);
    this.sky = new THREE.Mesh(new THREE.PlaneGeometry(2, 2), new THREE.ShaderMaterial({ vertexShader: QUAD, fragmentShader: SKY, depthTest: false, depthWrite: false, uniforms: { ...u, uCam: { value: this.cam.matrixWorld }, uTan: { value: new THREE.Vector2() }, uEye: { value: V() }, uSun: { value: V(.1, .3, -1).normalize() } } })); this.sky.frustumCulled = false; this.sky.renderOrder = -10; this.scene.add(this.sky);
    this.flat = new THREE.Mesh(new THREE.PlaneGeometry(2, 2)); this.flat.frustumCulled = false; this.one = new THREE.Scene(); this.one.add(this.flat); this.eye = new THREE.Camera();
    this.blur = new THREE.ShaderMaterial({ vertexShader: QUAD, fragmentShader: BLUR, depthTest: false, uniforms: { map: { value: null }, d: { value: new THREE.Vector2() } } });
    this.hud = document.createElement('canvas'); this.hudTex = new THREE.CanvasTexture(this.hud); this.hudTex.minFilter = this.hudTex.magFilter = THREE.NearestFilter; this.hudTex.generateMipmaps = false; this.hudTex.premultiplyAlpha = false;
    this.join = new THREE.ShaderMaterial({ vertexShader: QUAD, fragmentShader: JOIN, depthTest: false, uniforms: { tPix: { value: null }, tA: { value: null }, tB: { value: null }, tC: { value: null }, tD: { value: null }, tHud: { value: this.hudTex }, uLow: { value: new THREE.Vector2() }, uAim: { value: new THREE.Vector2(.5, .5) }, uShow: { value: 1 }, uSmear: { value: 0 }, uFlash: { value: 0 }, uSplit: { value: 0 }, uTint: { value: V(1, 1, 1) } } });
    this.show = 1; this.sparks = []; this.rings = []; this.time = 0; this.streaks = Array.from({ length: 70 }, (_, i) => ({ a: grain(i, 1) * 360, r: 3 + 6 * grain(i, 2), z: grain(i, 3) * 400 }));
    this.camA = null; this.shake = 0; this.flash = 0; this.fov = 66; this.roll = [0, 0];
  }
  size(w, h, scale) {
    const W = Math.round(LINES * w / h / 2) * 2; if (this.w === W && this.pw === w && this.ps === scale) return; this.w = W; this.pw = w; this.ps = scale;
    this.gl.setPixelRatio(scale); this.gl.setSize(w, h, false); this.hud.width = W; this.hud.height = LINES; this.hudTex.dispose();
    const rt = (a, b, depth, f) => new THREE.WebGLRenderTarget(a, b, { minFilter: f, magFilter: f, depthBuffer: depth, type: THREE.HalfFloatType });
    this.pix = rt(W, LINES, true, THREE.NearestFilter); this.lit = rt(W, LINES, true, THREE.LinearFilter);
    this.soft = [1, 2, 4, 8].map(k => [0, 1].map(() => rt(Math.ceil(W / k), Math.ceil(LINES / k), false, THREE.LinearFilter)));
    this.u.uGrid.value.set(W, LINES); this.join.uniforms.uLow.value.set(W, LINES); this.cam.aspect = w / h;
  }
  basis(s, a) { const o = Track.at(s), c = Math.cos(a * D2R), q = Math.sin(a * D2R); return { ...o, up: V().addScaledVector(o.u, c).addScaledVector(o.n, -q), rt: V().addScaledVector(o.n, c).addScaledVector(o.u, q) }; }
  near(s) {
    const a = Math.max(0, Math.floor((s - 60) / CHUNK)), b = Math.floor((s + 900) / CHUNK); let made = 0;
    for (const [k, g] of this.chunks) if (k < a || k > b) { g.children.forEach(m => m.geometry.dispose()); this.scene.remove(g); this.chunks.delete(k); }
    for (let k = a; k <= b; k++) if (!this.chunks.has(k) && (made++ < 2 || this.still)) { const g = new THREE.Group(), q = buildChunk(k); for (const n in q) { const m = new THREE.Mesh(q[n], this.m[n]); m.frustumCulled = false; g.add(m); } this.chunks.set(k, g); this.scene.add(g); }
  }
  tell(e) {
    const mine = e.b?.i === 0;
    if (e.kind === 'smash') for (let i = 0; i < 46; i++) this.sparks.push({ s: e.g.s, a: e.b.a + (Math.random() - .5) * 60, r: 9.5 - Math.random() * 6, v: e.b.v * Track.MPH * (.75 + Math.random() * .6), w: (Math.random() - .5) * 90, f: (Math.random() - .5) * 16, t: .9, q: .25 + Math.random() * .5, c: Math.random() < .3 ? [1, .9, .8] : [1, .16, .16] });
    if (e.kind === 'wall') for (let i = 0; i < 30; i++) this.sparks.push({ s: e.b.s, a: e.b.a, r: 9.6, v: e.b.v * Track.MPH * (.7 + Math.random() * .5), w: (Math.random() - .5) * 160, f: -Math.random() * 14, t: .7, q: .2 + Math.random() * .3, c: mine ? RIVAL : YOU });
    if (e.kind === 'boom') for (let i = 0; i < 3; i++) this.rings.push({ b: e.b, t: -i * .07 });
    if (!mine) return;
    if (e.kind === 'smash') { this.shake = 1; this.flash = .5; this.join.uniforms.uTint.value.set(1, .15, .15); }
    if (e.kind === 'wall') { this.shake = .7; this.flash = .35; this.join.uniforms.uTint.value.set(...RIVAL); }
    if (e.kind === 'pad') { this.flash = .12; this.kick = 1; this.join.uniforms.uTint.value.set(...GO); }
    if (e.kind === 'boom') { this.flash = .55; this.shake = .8; this.join.uniforms.uTint.value.set(1, 1, 1); }
    if (e.kind === 'top') { this.flash = 1; this.shake = .6; this.join.uniforms.uTint.value.set(1, 1, 1); }
  }
  draw(game, dt) {
    const b = game.bikes[0], t = this.time += dt, f = clamp(b.v / TOP, 0, 1), past = ease((b.v - 860) / 130), tun = Track.inTunnel(b.s), J = this.join.uniforms, U = this.u;
    this.near(b.s);
    // The camera sits behind you and rolls round the pipe with you, a little late.
    const want = b.a * (.72 + .28 * ease(tun * 1.6)); if (this.camA === null) this.camA = want; if (b.wrapped) { this.camA += b.wrapped; b.wrapped = 0; }
    if (Math.abs(want - this.camA) > 200) this.camA = want; this.camA += (want - this.camA) * Math.min(1, dt * 7);
    this.kick = Math.max(0, (this.kick || 0) - dt * 2); this.fov += (62 + 46 * f * f + this.kick * 9 - this.fov) * Math.min(1, dt * 4 + (this.still ? 1 : 0)); this.shake = Math.max(0, this.shake - dt * 1.8); this.flash = Math.max(0, this.flash - dt * 2.2);
    const back = 12 - 3.6 * f, k = this.basis(b.s - back, this.camA), h = this.basis(b.s + 16, this.camA + (b.a - this.camA) * .35), sh = this.still ? 0 : this.shake * .5 + f * f * .05, r = () => (Math.random() - .5) * sh;
    const eye = k.p.clone().addScaledVector(k.up, -Track.R + 5.3 - f * .5).addScaledVector(k.rt, r()).addScaledVector(k.up, r()), aim = h.p.clone().addScaledVector(h.up, -Track.R + 3.1);
    const z = V().subVectors(eye, aim).normalize(), x = V().crossVectors(k.up, z).normalize(), y = V().crossVectors(z, x);
    this.cam.matrix.makeBasis(x, y, z).setPosition(eye); this.cam.fov = this.cam.aspect < 1 ? Math.min(125, this.fov + 22) : this.fov; this.cam.updateProjectionMatrix(); this.cam.updateMatrixWorld(true);
    const S = this.sky.material.uniforms, tan = Math.tan(this.cam.fov * D2R / 2); S.uTan.value.set(tan * this.cam.aspect, tan); S.uEye.value.copy(eye);
    const c = heat(b.v); U.uUnder.value.set(...c).multiplyScalar(.75 + .5 * f); U.uFlow.value = t * (120 + b.v * .5); const w = 1 - tun; U.uFog.value.set(.2 * w + c[0] * .16 * tun, .08 * w + c[1] * .1 * tun, .27 * w + c[2] * .2 * tun);
    // At the very top the pixels let go and only the light is left.
    this.m.pipe.uniforms.uPanel.value = 1 - .85 * past; this.m.pipe.uniforms.uBounce.value = .55 * (1 - past * .8); this.m.pipe.uniforms.uGain.value = 1 + past * .5; this.m.towers.uniforms.uPanel.value = 1 - .7 * past;

    game.bikes.forEach((q, i) => { this.roll[i] += (q.w * .32 - this.roll[i]) * Math.min(1, dt * 9 + (this.still ? 1 : 0)); const o = this.basis(q.s, q.a), l = this.roll[i] * D2R, up = o.up.clone().multiplyScalar(Math.cos(l)).addScaledVector(o.rt, Math.sin(l)), rt = o.rt.clone().multiplyScalar(Math.cos(l)).addScaledVector(o.up, -Math.sin(l)), m = this.bikes[i].matrix;
      const long = 1 + .35 * Math.max(0, q.v / TOP - .5) * 2; m.makeBasis(rt, up, o.t.clone().negate()).setPosition(o.p.clone().addScaledVector(o.up, -Track.R + .05)); m.scale(V(1.75, 1.35, 1.2 * long)); this.bikes[i].visible = !(q.hurt > 0 && Math.sin(t * 70) > .3); });

    this.walls.start();
    game.bikes.forEach((q, i) => { const L = [YOU, RIVAL][i], len = trailLen(q.v), n = 90; let last = null; for (let j = 0; j <= n; j++) { const back = 2.9 + Math.pow(j / n, 1.6) * len, s = q.s - back, fi = s / 4, i0 = fi | 0; if (s < 0 || isNaN(q.path[i0])) break; const a0 = j < 2 ? q.a : q.path[i0], a = j < 2 ? q.a : a0 + (isNaN(q.path[i0 + 1]) ? 0 : wrap(q.path[i0 + 1] - a0) * (fi - i0)), fade = 1 - Math.pow(j / n, 3), now = [Track.point(s, a, Track.R - .05), Track.point(s, a, Track.R - 1.9 * Math.min(1, .35 + j * .2) * (.35 + .65 * fade)), fade]; if (last) this.walls.quad(last[0], now[0], now[1], last[1], L.map(c => c * 1.15 * fade)); last = now; } });
    this.walls.end();

    this.air.start();
    if (b.v > 300) for (const q of this.streaks) { q.z -= b.v * Track.MPH * dt * 1.15; if (q.z < -20) { q.z += 420; q.a = Math.random() * 360; q.r = 3 + Math.random() * 6.4; } const s = b.s + q.z, lim = Track.reach(s) + 60; if (Math.abs(wrap(q.a)) > lim) continue; const len = 4 + b.v * .045, k = (b.v - 300) / 700, L = c.map(e => (e * .6 + .4) * k * .8), e = .28; this.air.quad(Track.point(s, q.a, q.r), Track.point(s, q.a + e * 10 / q.r, q.r), Track.point(s + len, q.a + e * 10 / q.r, q.r), Track.point(s + len, q.a, q.r), L); }
    this.sparks = this.sparks.filter(q => (q.t -= dt) > 0); for (const q of this.sparks) { q.s += q.v * dt; q.a += q.w * dt; q.r = Math.min(9.8, q.r + q.f * dt); const L = q.c.map(e => e * Math.min(1, q.t * 2.5)), A = Track.point(q.s, q.a, q.r), k = q.q; this.air.quad(A.clone().addScaledVector(x, -k).addScaledVector(y, -k), A.clone().addScaledVector(x, k).addScaledVector(y, -k), A.clone().addScaledVector(x, k).addScaledVector(y, k), A.clone().addScaledVector(x, -k).addScaledVector(y, k), L); }
    this.rings = this.rings.filter(q => (q.t += dt) < .7); for (const q of this.rings) if (q.t > 0) { const o = this.basis(q.b.s + 2, q.b.a), m = o.p.clone().addScaledVector(o.up, -Track.R + 1.2), R = 1 + q.t * 34, L = [1, 1, 1].map(e => e * (1 - q.t / .7)); for (let i = 0; i < 20; i++) { const P = (i, r) => { const a = i / 20 * 6.2832; return m.clone().addScaledVector(o.rt, Math.cos(a) * r).addScaledVector(o.up, Math.sin(a) * r).addScaledVector(o.t, -q.t * 8); }; this.air.quad(P(i, R), P(i + 1, R), P(i + 1, R + 1.1), P(i, R + 1.1), L); } }
    this.air.end();

    for (const [g, m] of this.gates) if (g.s < b.s - 20 || g.s > b.s + 900 || game.broken.has(g)) { this.scene.remove(m); this.gates.delete(g); }
    for (const g of Track.gates) if (g.s > b.s - 20 && g.s < b.s + 880 && !game.broken.has(g)) { let m = this.gates.get(g); if (!m) { m = new THREE.Group(); m.matrixAutoUpdate = false; const o = Track.at(g.s); m.matrix.makeBasis(o.n, o.u, o.t.clone().negate()).setPosition(o.p); for (const h of g.h) { const q = new THREE.Mesh(this.slabs[Math.round(h)] ||= buildSlab(h), this.m.gate); q.frustumCulled = false; m.add(q); } this.gates.set(g, m); this.scene.add(m); } Track.blocks(g, game.t).forEach(([c], i) => m.children[i].rotation.z = c * D2R); }

    J.uShow.value = this.show; J.uSmear.value = .02 + .2 * f * f; J.uSplit.value = .004 * f * f + this.shake * .01; J.uFlash.value = this.flash; J.uAim.value.set(.5, .5);
    drawHud(this.hud, game, this, tan); this.hudTex.needsUpdate = true;
    this.render();
  }
  pass(mat, to) { this.flat.material = mat; this.gl.setRenderTarget(to); this.gl.render(this.one, this.eye); }
  render() {
    const g = this.gl, J = this.join.uniforms; for (const [i, t] of [this.pix, this.lit].entries()) { this.u.uOnly.value = i; g.setRenderTarget(t); g.clear(); g.render(this.scene, this.cam); }
    let from = this.lit; this.soft.forEach(([a, b], i) => { const w = a.width, h = a.height; for (let k = 0; k < (i ? 2 : 1); k++) { this.blur.uniforms.map.value = from.texture; this.blur.uniforms.d.value.set(1 / w, 0); this.pass(this.blur, a); this.blur.uniforms.map.value = a.texture; this.blur.uniforms.d.value.set(0, 1 / h); this.pass(this.blur, b); from = b; } });
    J.tPix.value = this.pix.texture; ['tA', 'tB', 'tC', 'tD'].forEach((k, i) => J[k].value = this.soft[i][1].texture); this.pass(this.join, null);
  }
}
