// Draws the same hall twice: for the seeker from high up, for the one who hides from among the crowd.
// Both come out as 640 x 360 dots in 55 colours.
const W = 640, H = 360, SUN = new THREE.Vector3(.62, .72, -.34).normalize();
const NEAR = 9.5, MAXNEAR = 90; // people closer than this many metres are drawn cube by cube

const COMMON = `precision highp float; precision highp sampler2D; precision highp sampler3D;`;
const U3 = { // shared by everything that is drawn
  uVP: { value: new THREE.Matrix4() }, uSunVP: { value: new THREE.Matrix4() }, uShadow: { value: null }, uPal: { value: RGB.flat() }, uSun: { value: SUN }, uDoom: { value: SUN },
  uCam: { value: new THREE.Vector3() }, uHider: { value: 0 }, uArrow: { value: null }, uTip: { value: new THREE.Vector3() }, uAx: { value: new THREE.Vector3() }, uAy: { value: new THREE.Vector3() }, uAn: { value: new THREE.Vector3() }, uShade: { value: 1 }, uGlass: { value: 0 }, uPlain: { value: 0 },
};
const STATIC_V = `${COMMON} in vec3 position, normal; in float col; uniform mat4 uModel, uVP; uniform vec3 uPal[55]; out vec3 vW, vN, vC; out float vGlow, vOwn;
void main() { vec4 w = uModel * vec4(position, 1.); vW = w.xyz; vN = normalize(mat3(uModel) * normal); vOwn = 0.; vGlow = step(99.5, col); vC = uPal[int(col - 100. * vGlow + .5)]; gl_Position = uVP * w; }`;
const CROWD_V = `${COMMON} in vec3 position, normal; in vec2 info; in vec4 iPos, iAn, iC0, iC1; uniform mat4 uVP; uniform vec3 uPal[55], uCam; uniform float uSkip; out vec3 vW, vN, vC; out float vGlow, vOwn;
vec2 turn(vec2 v, float a) { float s = sin(a), c = cos(a); return vec2(v.x * c - v.y * s, v.x * s + v.y * c); }
void main() {
  int part = int(info.x + .5), slot = int(info.y + .5);
  vec3 p = position / 30., n = normal; float swing = sin(iAn.x) * iAn.y, a = 0., y0 = .82;
  if (part == 2) a = swing; else if (part == 3) a = -swing;
  else if (part == 4) { a = -swing * .8; y0 = 1.4; } else if (part == 5) { a = swing * .8 + iAn.z; y0 = 1.4; }
  bool mine = iAn.z > 5.; if (mine) a = (part == 4 ? -1. : 1.) * swing * .12 - 1.72 - (iAn.z - 9.) * .7;
  if (mine) { float c = sign(p.x) * .267; p.x = c * 1.15 + (p.x - c) * .7; p.z *= .7; }
  if (part > 1) { p.y -= y0; p.yz = turn(p.yz, a); n.yz = turn(n.yz, a); p.y += y0; }
  if (mine) { p.z += .3; p.y += (iAn.z - 9.) * .62 - .13; } vOwn = mine ? 1. : 0.;
  p.y += abs(cos(iAn.x)) * iAn.y * .07;
  p *= iPos.w; p.xz = turn(p.xz, -iPos.z); n.xz = turn(n.xz, -iPos.z);
  vW = p + vec3(iPos.x, iAn.w, iPos.y); vN = n; vGlow = 0.;
  float id = slot < 4 ? iC0[slot] : slot < 8 ? iC1[slot - 4] : slot == 8 ? 1. : 20.;
  vC = uPal[int(id + .5)];
  gl_Position = uVP * vec4(vW, 1.);
  if (mine && part < 4) gl_Position = vec4(2., 2., 2., 1.);
  if (uSkip > 0. && distance(uCam.xz, iPos.xy) < uSkip) gl_Position = vec4(2., 2., 2., 1.);
}`;
const FRAG = `${COMMON} in vec3 vW, vN, vC; in float vGlow, vOwn; out vec4 o;
uniform sampler2D uShadow, uArrow; uniform mat4 uSunVP; uniform vec3 uSun, uDoom, uCam, uTip, uAx, uAy, uAn; uniform float uBias, uHider, uShade, uGlass, uPlain;
float sun(vec3 n) {
  vec4 q = uSunVP * vec4(vW + n * (.07 + .05 * uHider) + uSun * uBias * uHider, 1.); vec3 p = q.xyz * .5 + .5; if (any(lessThan(p.xy, vec2(0.))) || any(greaterThan(p.xy, vec2(1.)))) return 1.;
  float s = 0.; for (int i = 0; i < 4; i++) s += step(p.z - .0009, texture(uShadow, p.xy + vec2(i & 1, i >> 1) / 3072. - .00016).r); return s * .25;
}
// The pointer's own shadow, which always falls towards whoever hides: follow the light back up to the arrow and look which of its cubes is in the way.
float doom() {
  float s = 0.;
  for (int i = 0; i < 2; i++) {
    vec3 base = uTip + uAn * (i == 0 ? .8 : -.8); float t = dot(base - vW, uAn) / dot(uDoom, uAn); if (t < 0.) continue;
    vec3 r = vW + uDoom * t - base; vec2 g = vec2(dot(r, uAx), dot(r, uAy)) / dot(uAx, uAx);
    if (uGlass > .5) { float y = abs(g.y - 8.); s = max(s, step(y, 8.) * step(abs(g.x), y > 6.3 ? 4.5 : .6 + y * .5)); }
    else if (g.x > 0. && g.y > 0. && g.x < 11. && g.y < 18.) s = max(s, texture(uArrow, vec2(g.x / 11., g.y / 18.)).r);
  }
  return s;
}
void main() {
  vec3 n = normalize(vN), c = vC; float up = n.y * .5 + .5;
  if (uPlain > .5) { float l = max(0., dot(n, normalize(vec3(.6, .6, .7)))); o = vec4(c * mix(.62, 1.1, l), 1.); return; }
  float nl = max(0., dot(n, uSun)), lit = smoothstep(.02, .5, nl) * (vOwn > .5 ? .8 : sun(n)); // their own arms are too near for the shadow map
  if (uHider < .5) {
    vec3 day = c * mix(vec3(.52, .52, .64) * (.72 + .4 * up), vec3(1.1, 1.07, 1.02), lit);
    o = vec4(mix(day, c * 1.05, vGlow), 1.); return;
  }
  float d = distance(vW, uCam), dark = doom() * uShade;
  vec3 low = c * mix(vec3(.5, .48, .64), vec3(.8, .76, .9), up), high = c * vec3(1.14, 1.06, 1.);
  vec3 q = mix(low, high, lit);
  q = mix(q, c * vec3(.3, .25, .42), dark);
  // Their white is what lights the place up.
  q = mix(q, c * mix(.8, 1.12, max(0., n.z * .3 + n.y * .4 + .4)), vGlow);
  float fog = smoothstep(16., 58., d) * (1. - .8 * vGlow);
  o = vec4(mix(q, vec3(.15, .12, .24), fog), 1. - vGlow);
}`;
const QUAD_V = `${COMMON} in vec3 position; out vec2 uv; void main() { uv = position.xy * .5 + .5; gl_Position = vec4(position.xy, 0., 1.); }`;
const POST_F = `${COMMON} in vec2 uv; out vec4 o; uniform sampler2D uCol, uDep; uniform sampler3D uLut; uniform float uHider, uFear, uPlain, uTime; uniform vec2 uNF; uniform vec3 uBack;
float far(ivec2 p) { float d = texelFetch(uDep, clamp(p, ivec2(0), ivec2(639, 359)), 0).r; if (uHider < .5) return mix(uNF.x, uNF.y, d); d = d * 2. - 1.; return 2. * uNF.x * uNF.y / (uNF.y + uNF.x - d * (uNF.y - uNF.x)); }
float bayer(ivec2 p) { int v = 0; for (int i = 0; i < 2; i++) { int a = (p.x >> i) & 1, b = (p.y >> i) & 1; v = v * 4 + (a ^ b) * 2 + b; } return (float(v) + .5) / 16. - .5; }
void main() {
  ivec2 p = ivec2(gl_FragCoord.xy); vec4 t = texelFetch(uCol, p, 0); vec3 c = t.rgb; float raw = texelFetch(uDep, p, 0).r, d = far(p);
  float m = min(min(far(p + ivec2(1, 0)), far(p - ivec2(1, 0))), min(far(p + ivec2(0, 1)), far(p - ivec2(0, 1))));
  float gap = uHider < .5 ? .55 : .12 + d * .035; if (raw < 1. && d - m > gap) c *= uHider < .5 ? .5 : .55;
  if (raw >= 1.) c = uBack;
  if (uHider > .5 && uPlain < .5) {
    if (raw >= 1.) c = mix(vec3(.16, .13, .25), vec3(.085, .07, .14), smoothstep(.42, .85, uv.y));
    vec2 q = (uv - .5) * vec2(1.25, 1.); float v = smoothstep(.42, .82, length(q)); if (raw >= 1.) t.a = 1.; c *= 1. - .5 * v * t.a;
    float edge = smoothstep(.44, .84, length(q)) * uFear; c = mix(c, vec3(.52, .06, .1), edge * t.a * (.55 + .2 * sin(uTime * 9.)));
    c += bayer(p) * .035 * smoothstep(9., 40., raw >= 1. ? 99. : d);
  }
  o = vec4(textureLod(uLut, clamp(c, 0., 1.) * (39. / 40.) + .5 / 40., 0.).rgb, 1.);
}`;

const V = {};
function geometry(m, instanced) {
  const g = instanced ? new THREE.InstancedBufferGeometry() : new THREE.BufferGeometry();
  g.setAttribute('position', new THREE.BufferAttribute(new Float32Array(m.pos), 3)); g.setAttribute('normal', new THREE.BufferAttribute(new Float32Array(m.nor), 3));
  if (m.col) g.setAttribute('col', new THREE.BufferAttribute(new Float32Array(m.col), 1));
  if (m.info) g.setAttribute('info', new THREE.BufferAttribute(new Float32Array(m.info), 2));
  return g;
}
function material(vs, extra) { return new THREE.RawShaderMaterial({ glslVersion: THREE.GLSL3, vertexShader: vs, fragmentShader: FRAG, uniforms: { ...U3, ...extra }, side: THREE.DoubleSide }); }
const depthOnly = m => new THREE.RawShaderMaterial({ glslVersion: THREE.GLSL3, vertexShader: m.vertexShader, fragmentShader: `precision highp float; out vec4 o; void main() { o = vec4(1.); }`, uniforms: m.uniforms, side: THREE.DoubleSide });

function setUp() {
  const r = V.r = new THREE.WebGLRenderer({ antialias: false, powerPreference: 'high-performance' });
  r.outputColorSpace = THREE.LinearSRGBColorSpace; r.setPixelRatio(1); r.setSize(W, H, false); r.autoClear = false;
  const target = (w, h) => { const t = new THREE.WebGLRenderTarget(w, h, { minFilter: THREE.NearestFilter, magFilter: THREE.NearestFilter }); t.depthTexture = new THREE.DepthTexture(w, h, THREE.UnsignedIntType); return t; };
  V.main = target(W, H); V.shadow = target(3072, 3072); U3.uShadow.value = V.shadow.depthTexture;
  const px = new Uint8Array(11 * 18 * 4); ARROW.forEach((row, j) => [...row].forEach((ch, i) => { if (ch !== ' ') px[(j * 11 + i) * 4] = 255; }));
  U3.uArrow.value = new THREE.DataTexture(px, 11, 18); U3.uArrow.value.needsUpdate = true;
  const lut = new THREE.Data3DTexture(makeLut(), 40, 40, 40); lut.needsUpdate = true;
  V.scene = new THREE.Scene(); V.scene.matrixAutoUpdate = false; V.cam = new THREE.Camera(); V.solids = []; V.crowd = {};
  const add = (geo, mat) => { const o = new THREE.Mesh(geo, mat); o.frustumCulled = false; o.userData.main = mat; o.userData.depth = depthOnly(mat); V.scene.add(o); return o; };
  const still = m => { const model = new THREE.Matrix4(); const o = add(geometry(m), material(STATIC_V, { uModel: { value: model }, uBias: { value: .1 } })); o.userData.model = model; return o; };
  V.hall = still(buildHall()); V.arrow = still(buildArrow()); V.hourglass = still(buildHourglass());
  const t = buildTicket(); V.tickets = Array.from({ length: 15 }, () => still(t));
  for (const k of KIND) {
    const shapes = KINDS[k][1], far = geometry(personMesh(shapes, false), true), near = geometry(personMesh(shapes, true), true);
    V.crowd[k] = { far: add(far, material(CROWD_V, { uSkip: { value: 0 }, uBias: { value: .12 } })), near: add(near, material(CROWD_V, { uSkip: { value: 0 }, uBias: { value: .8 } })) };
  }
  V.post = new THREE.RawShaderMaterial({ glslVersion: THREE.GLSL3, vertexShader: QUAD_V, fragmentShader: POST_F, depthTest: false, depthWrite: false, uniforms: { uCol: { value: V.main.texture }, uDep: { value: V.main.depthTexture }, uLut: { value: lut }, uHider: U3.uHider, uPlain: U3.uPlain, uFear: { value: 0 }, uTime: { value: 0 }, uNF: { value: new THREE.Vector2() }, uBack: { value: new THREE.Vector3(...RGB[P.black]) } } });
  V.screen = new THREE.Scene(); const quad = new THREE.Mesh(new THREE.PlaneGeometry(2, 2), V.post); quad.frustumCulled = false; V.screen.add(quad);
  const sun = new THREE.OrthographicCamera(-58, 58, 58, -58, 1, 160); sun.position.copy(SUN).multiplyScalar(80); sun.lookAt(0, 0, 0); sun.updateMatrixWorld(); U3.uSunVP.value.multiplyMatrices(sun.projectionMatrix, sun.matrixWorldInverse);
}
const ARMS = 9; // in place of how high somebody's arm is: draw only their arms, held out, and up or down with their eyes
const INST = [['iPos', 4], ['iAn', 4], ['iC0', 4], ['iC1', 4]];
function room(geo, n) { for (const [name, size] of INST) { const a = new THREE.InstancedBufferAttribute(new Float32Array(n * size), size); a.setUsage(THREE.DynamicDrawUsage); geo.setAttribute(name, a); } geo.instanceCount = 0; }
function put(geo, i, p) {
  const A = geo.attributes, s = p.scale; let k = i * 4;
  A.iPos.array[k] = p.x; A.iPos.array[k + 1] = p.z; A.iPos.array[k + 2] = p.rot; A.iPos.array[k + 3] = s;
  A.iAn.array[k] = p.phase; A.iAn.array[k + 1] = p.amp; A.iAn.array[k + 2] = p.arm; A.iAn.array[k + 3] = p.y;
  for (let j = 0; j < 4; j++) { A.iC0.array[k + j] = p.look.c[j]; A.iC1.array[k + j] = p.look.c[j + 4]; }
}
function filled(geo, n) { geo.instanceCount = n; for (const [name] of INST) geo.attributes[name].needsUpdate = true; }

/** People have to be handed over once a frame. */
function handOver(people, eye, hidden, me) {
  const n = {}, m = {}; for (const k of KIND) n[k] = m[k] = 0;
  for (const p of people) {
    const k = p.look.kind, g = V.crowd[k]; put(g.far.geometry, n[k]++, p);
    if (eye && m[k] < MAXNEAR && Math.hypot(p.x - eye.x, p.z - eye.z) < NEAR && !(hidden && hidden(p))) put(g.near.geometry, m[k]++, p);
  }
  // Of the one looking, only the arms: they show whose look they have on.
  if (eye && me) { const k = me.look.kind, i = Math.min(m[k], MAXNEAR - 1); put(V.crowd[k].near.geometry, i, { ...me, rot: me.yaw, arm: ARMS + me.pitch }); m[k] = i + 1; }
  for (const k of KIND) { filled(V.crowd[k].far.geometry, n[k]); filled(V.crowd[k].near.geometry, m[k]); }
}
function each(f) { for (const o of V.scene.children) f(o); }
function drawShadows() {
  const { r } = V; U3.uVP.value.copy(U3.uSunVP.value); each(o => { o.material = o.userData.depth; });
  V.arrow.visible = V.hourglass.visible = false; for (const t of V.tickets) t.visible = false;
  for (const k of KIND) { V.crowd[k].near.visible = false; V.crowd[k].far.visible = true; V.crowd[k].far.userData.main.uniforms.uSkip.value = 0; }
  r.setRenderTarget(V.shadow); r.clear(); r.render(V.scene, V.cam); each(o => { o.material = o.userData.main; });
}
/** The seeker: at is the middle of the picture on the floor, zoom how many dots a metre is. */
function seekerCamera(at, zoom) {
  const c = new THREE.OrthographicCamera(-W / 2 / zoom, W / 2 / zoom, H / 2 / zoom, -H / 2 / zoom, 1, 260), e2 = Math.PI / 6, k = Math.cos(e2) / Math.SQRT2;
  c.position.set(at.x + 130 * k, 130 * Math.sin(e2), at.z + 130 * k); c.lookAt(at.x, 0, at.z); c.updateMatrixWorld();
  // On whole dots, so that nothing flickers when it moves.
  const mv = c.matrixWorldInverse; for (const i of [12, 13]) mv.elements[i] = Math.round(mv.elements[i] * zoom) / zoom;
  return new THREE.Matrix4().multiplyMatrices(c.projectionMatrix, mv);
}
function show(ctx) { ctx.drawImage(V.r.domElement, 0, 0); }
function drawSeeker(ctx, at, zoom) {
  const { r } = V; U3.uVP.value.copy(V.seekerVP = seekerCamera(at, zoom)); U3.uHider.value = 0; U3.uPlain.value = 0; V.post.uniforms.uNF.value.set(1, 260);
  V.arrow.visible = V.hourglass.visible = false; for (const t of V.tickets) t.visible = false;
  r.setRenderTarget(V.main); r.clear(); r.render(V.scene, V.cam); r.setRenderTarget(null); r.render(V.screen, V.cam); show(ctx);
}
/** The one who hides. ptr: {tip, ax, ay, an, glass}, the pointer over the hall. */
function drawHider(ctx, eye, yaw, pitch, ptr, tickets, fear, time) {
  const { r } = V, c = new THREE.PerspectiveCamera(66, W / H, .12, 130); c.position.copy(eye);
  c.lookAt(eye.x + Math.sin(yaw) * Math.cos(pitch), eye.y + Math.sin(pitch), eye.z + Math.cos(yaw) * Math.cos(pitch)); c.updateMatrixWorld();
  U3.uVP.value.multiplyMatrices(c.projectionMatrix, c.matrixWorldInverse); V.hiderVP = U3.uVP.value.clone(); U3.uHider.value = 1; U3.uPlain.value = 0; U3.uCam.value.copy(eye);
  U3.uTip.value.copy(ptr.tip); U3.uAx.value.copy(ptr.ax); U3.uAy.value.copy(ptr.ay); U3.uAn.value.copy(ptr.an); U3.uDoom.value = ptr.light; U3.uGlass.value = ptr.glass ? 1 : 0;
  const o = ptr.glass ? V.hourglass : V.arrow; o.visible = true; o.userData.model.makeBasis(ptr.ax, ptr.ay, ptr.an.clone().multiplyScalar(ptr.ax.length())).setPosition(ptr.tip);
  V.tickets.forEach((t, i) => { const k = tickets[i]; t.visible = !!k && !k.gone; if (t.visible) t.userData.model.makeRotationY(time * 2 + i).setPosition(k.x, 1.25 + Math.sin(time * 2 + i) * .1, k.z); });
  for (const k of KIND) { V.crowd[k].near.visible = true; V.crowd[k].far.userData.main.uniforms.uSkip.value = NEAR; }
  Object.assign(V.post.uniforms.uNF.value, { x: .12, y: 130 }); V.post.uniforms.uFear.value = fear; V.post.uniforms.uTime.value = time;
  r.setRenderTarget(V.main); r.clear(); r.render(V.scene, V.cam); r.setRenderTarget(null); r.render(V.screen, V.cam); show(ctx);
  for (const k of KIND) { V.crowd[k].near.visible = false; V.crowd[k].far.userData.main.uniforms.uSkip.value = 0; }
}
/** Somebody's picture, for the cards: their head and shoulders, or all of them. */
function portrait(canvas, look, back, whole) {
  const { r } = V, was = V.crowd[look.kind].near.geometry.instanceCount, w = canvas.width, h = canvas.height, ctx = canvas.getContext('2d'), tall = whole ? 2.5 : 1.45, zoom = h / tall, mid = whole ? 1.12 : 1.62;
  const c = new THREE.OrthographicCamera(-W / 2 / zoom, W / 2 / zoom, H / 2 / zoom, -H / 2 / zoom, .1, 20); c.position.set(1.6, mid + .9, 5); c.lookAt(0, mid, 0); c.updateMatrixWorld();
  U3.uVP.value.multiplyMatrices(c.projectionMatrix, c.matrixWorldInverse); U3.uPlain.value = 1; U3.uHider.value = 0; V.post.uniforms.uNF.value.set(.1, 20); V.post.uniforms.uBack.value.set(...RGB[back]);
  const seen = []; each(o => { seen.push(o.visible); o.visible = false; }); const g = V.crowd[look.kind].near; g.visible = true;
  put(g.geometry, 0, { x: 0, z: 0, rot: .1, scale: 1, phase: 0, amp: 0, arm: 0, y: 0, look }); filled(g.geometry, 1);
  r.setRenderTarget(V.main); r.clear(); r.render(V.scene, V.cam); r.setRenderTarget(null); r.render(V.screen, V.cam);
  ctx.drawImage(r.domElement, (W - w) / 2, (H - h) / 2, w, h, 0, 0, w, h);
  g.geometry.instanceCount = was; V.scene.children.forEach((o, i) => { o.visible = seen[i]; }); U3.uPlain.value = 0; V.post.uniforms.uBack.value.set(...RGB[P.black]);
}
/** Where a place in the hall is in a picture, in dots. */
function onScreen(vp, x, y, z) { const v = new THREE.Vector4(x, y, z, 1).applyMatrix4(vp); return { x: (v.x / v.w * .5 + .5) * W, y: (.5 - v.y / v.w * .5) * H, ahead: v.w > 0 }; }
/** What the seeker's cursor is over, at a height of y. */
function onFloor(vp, px, py, y = 0) { const inv = vp.clone().invert(), a = new THREE.Vector3(px / W * 2 - 1, 1 - py / H * 2, -1).applyMatrix4(inv), b2 = new THREE.Vector3(px / W * 2 - 1, 1 - py / H * 2, 1).applyMatrix4(inv), t = (y - a.y) / (b2.y - a.y); return a.lerp(b2, t); }
