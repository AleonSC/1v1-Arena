// Packs what Guest of Horror is drawn with into Assets/Resources/GuestOfHorror, from its mockup (Art/GuestOfHorror/source), in a browser without a window.
//   node Art/GuestOfHorror/pack.js [part of a room's name]     needs Playwright with Chromium
//
//   <room><camera>.png  what a locked camera sees, 427 x 240, five of them from the top down. Light is added up by ManorRoom.shader, so each
//                       has only one kind of it, as the root of its strength (see Most and ROOT in there):
//                         the evenness that is always there, the steady lamps, the candles, the moon (and the windows),
//                         and how far away everything is: red * 256 + green, in 65535ths of Far metres
//   Cast.png            every texture of whoever moves, 64 x 64 each, eight in a row
//   Cast.bytes          their models, little-endian: for each of Kinds the number of joints, and for each joint its name (a length, then letters), the
//                       joint it hangs on (-1: none), place and turn (3 floats each, turned x, y, z), corners and indices (int each), then
//                       places (3 floats), normals (3 floats), places in Cast.png (2 floats) and indices (uint16)
//   Cards.png           the faces on the cards, 48 x 48 each in a row
// The browser's world is a mirror of Unity's: z is the other way round here already.
'use strict';
const fs = require('fs'), path = require('path'), zlib = require('zlib'), { chromium } = require('playwright');
const root = path.join(__dirname, '../..'), mock = path.join(root, 'Art/GuestOfHorror/source'), out = path.join(root, 'Assets/Resources/GuestOfHorror'), only = process.argv[2] || '';
const W = 427, H = 240;

/** A PNG without anything between our numbers and the file. */
function png(w, h, n, px) {
  const table = png.table || (png.table = Array.from({ length: 256 }, (_, i) => { for (let k = 0; k < 8; k++) i = i & 1 ? 0xEDB88320 ^ i >>> 1 : i >>> 1; return i >>> 0; }));
  const crc = b => { let c = ~0; for (const v of b) c = table[(c ^ v) & 255] ^ c >>> 8; return ~c >>> 0; }, part = (k, d) => { const b = Buffer.alloc(d.length + 12); b.writeUInt32BE(d.length); b.write(k, 4, 'latin1'); d.copy(b, 8); b.writeUInt32BE(crc(b.subarray(4, d.length + 8)), d.length + 8); return b; };
  const head = Buffer.alloc(13); head.writeUInt32BE(w); head.writeUInt32BE(h, 4); head[8] = 8; head[9] = n === 4 ? 6 : 2;
  const row = w * n, all = Buffer.alloc((row + 1) * h); for (let y = 0; y < h; y++) { all[y * (row + 1)] = 4; for (let x = 0; x < row; x++) { const at = y * row + x, a = x >= n ? px[at - n] : 0, b = y ? px[at - row] : 0, c = x >= n && y ? px[at - row - n] : 0, p = a + b - c, pa = Math.abs(p - a), pb = Math.abs(p - b), pc = Math.abs(p - c); all[y * (row + 1) + 1 + x] = px[at] - (pa <= pb && pa <= pc ? a : pb <= pc ? b : c); } }
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), part('IHDR', head), part('IDAT', zlib.deflateSync(all, { level: 9 })), part('IEND', Buffer.alloc(0))]);
}

// ---- in the browser

function prepare(W, H) {
  const T = THREE, Most = 4, Far = 40;
  const canvas = document.createElement('canvas'); canvas.width = W; canvas.height = H;
  // the mockup keeps its renderer to itself, so it is caught on its way out
  const Real = T.WebGLRenderer; let gl; T.WebGLRenderer = function (o) { gl = new Real(o); return gl; }; VIEW.init(canvas); T.WebGLRenderer = Real;
  const fine = new T.WebGLRenderTarget(W, H, { type: T.HalfFloatType, samples: 8 }), plain = new T.WebGLRenderTarget(W, H, { type: T.FloatType, minFilter: T.NearestFilter, magFilter: T.NearestFilter });
  const quad = new T.Mesh(new T.PlaneGeometry(2, 2), new T.ShaderMaterial({ uniforms: { map: { value: null } }, vertexShader: 'varying vec2 u;void main(){u=uv;gl_Position=vec4(position.xy,0.,1.);}', fragmentShader: 'uniform sampler2D map;varying vec2 u;void main(){gl_FragColor=texture2D(map,u);}', depthTest: false })); quad.frustumCulled = false;
  const away = new T.ShaderMaterial({ side: T.DoubleSide, vertexShader: 'varying float d;void main(){vec4 p=modelViewMatrix*vec4(position,1.);d=-p.z;gl_Position=projectionMatrix*p;}', fragmentShader: 'varying float d;void main(){gl_FragColor=vec4(d,0.,0.,1.);}' });
  const read = (scene, cam) => { gl.setRenderTarget(fine); gl.setClearColor(0, 1); gl.clear(); gl.render(scene, cam); quad.material.uniforms.map.value = fine.texture; gl.setRenderTarget(plain); gl.render(quad, cam); const f = new Float32Array(W * H * 4); gl.readRenderTargetPixels(plain, 0, 0, W, H, f); gl.setRenderTarget(null); return f; };

  window.shoot = (name, ci) => {
    const R = VIEW.room(name), C = HOUSE.CAMS[name][ci], L = HOUSE.LOOK[name].L, cam = new T.PerspectiveCamera(C.fov, W / H, .08, 60); cam.position.set(...C.p); cam.lookAt(...C.a); cam.updateMatrixWorld();
    const px = new Uint8Array(W * H * 5 * 3), fire = i => { const k = L[i][6]; return k && k !== 'lamp' && k !== 'desklamp'; };
    // whatever shines by itself: lamps and embers go with the lamps, the night behind the windows with the moon
    const own = new Map(); R.scene.traverse(o => { const m = o.material; if (m && m.isMeshBasicMaterial && !R.flames.some(f => f[0] === o) && !own.has(m)) own.set(m, { c: m.color.clone(), night: !!m.map || m.color.b > m.color.r, black: m.transparent }); });
    const put = (kind, n) => {
      R.hemi.intensity = kind === 'even' ? 1 : 0; R.lighter.intensity = 0; R.spot.intensity = kind === 'moon' ? R.moon : 0;
      R.lamps.forEach((l, i) => { l.color.copy(l.userData.c); l.intensity = kind === (fire(i) ? 'fire' : 'lamp') ? l.userData.i * .62 : 0; });
      R.flames.forEach(([m, s]) => { m.visible = s.visible = kind === 'fire'; m.material.color.set(0xffd890).multiplyScalar(4); s.material.color.set(0xff9a40); s.material.opacity = .62; });
      for (const [m, w] of own) m.color.copy(w.c).multiplyScalar(w.black ? 0 : kind === 'moon' && w.night ? 1.25 : kind === 'lamp' && !w.night ? 1 : 0);
      cam.layers.set(0); cam.layers.enable(1); const f = read(R.scene, cam);
      for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) for (let k = 0; k < 3; k++) px[((n * H + y) * W + x) * 3 + k] = Math.round(Math.pow(Math.min(1, Math.max(0, f[((H - 1 - y) * W + x) * 4 + k]) / Most), 1 / 2.2) * 255);
    };
    put('even', 0); put('lamp', 1); put('fire', 2); put('moon', 3); for (const [m, w] of own) m.color.copy(w.c);
    cam.layers.set(0); const hidden = []; R.scene.traverse(o => { if (o.isMesh && (o.material.transparent || R.flames.some(f => f[0] === o)) && o.visible) { hidden.push(o); o.visible = false; } });
    R.scene.overrideMaterial = away; gl.setRenderTarget(plain); gl.setClearColor(0xffffff, 1); gl.clear(); gl.render(R.scene, cam); R.scene.overrideMaterial = null; hidden.forEach(o => o.visible = true); const f = new Float32Array(W * H * 4); gl.readRenderTargetPixels(plain, 0, 0, W, H, f); gl.setRenderTarget(null); gl.setClearColor(0, 1);
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const d = f[((H - 1 - y) * W + x) * 4], v = Math.round(Math.min(1, d <= 1 && d === 1 ? 1 : d / Far) * 65535), at = ((4 * H + y) * W + x) * 3; px[at] = v >> 8; px[at + 1] = v & 255; }
    let s = ''; for (let i = 0; i < px.length; i += 8192) s += String.fromCharCode(...px.subarray(i, i + 8192)); return btoa(s);
  };

  // ---- whoever moves
  const sheet = document.createElement('canvas'); sheet.width = 512; sheet.height = 256; const pen = sheet.getContext('2d'), places = new Map();
  const place = t => { const im = t.image; if (!places.has(im)) { const n = places.size; places.set(im, n); pen.imageSmoothingEnabled = im.width > 64; pen.drawImage(im, n % 8 * 64, (n / 8 | 0) * 64, 64, 64); if (n >= 32) throw new Error('more textures than fit'); } return places.get(im); };
  const door = () => {
    const t = {}, M = (g, k, x = 0, y = 0, z = 0) => { if (!t[k]) t[k] = ROOMSET.mat(k).map; const o = new T.Mesh(g, CAST.skin(t[k])); o.position.set(x, y, z); return o; }, B = (w, h, d, a = 1, b = 1) => new T.BoxGeometry(w, h, d, a, b, 1);
    const g = new T.Group(), hinge = new T.Group(), knob = new T.Group(); hinge.position.x = -.5; knob.position.set(.9, 1.02, .1); knob.add(M(new T.SphereGeometry(.045, 7, 5), 'brass'), M(B(.13, .03, .03), 'brass', -.04, 0, .02)); hinge.add(M(B(1, 2.15, .07, 5, 9), 'door', .5, 1.075, 0), M(B(.09, .24, .02), 'brass', .9, 1, .045), knob);
    g.add(hinge, M(B(.16, 2.4, .2, 1, 8), 'dark', -.58, 1.2, 0), M(B(.16, 2.4, .2, 1, 8), 'dark', .58, 1.2, 0), M(B(1.5, .2, .2, 6, 1), 'dark', 0, 2.28, 0)); const f = M(new T.PlaneGeometry(4, 4, 10, 10), 'plank', 0, 0, 1); f.rotation.x = -Math.PI / 2; g.add(f); return { g, hinge, knob };
  };
  const star = () => { const s = new T.Shape(); for (let i = 0; i < 8; i++) { const r = i % 2 ? .1 : 1, a = i * Math.PI / 4; s[i ? 'lineTo' : 'moveTo'](Math.sin(a) * r, Math.cos(a) * r); } const m = CAST.M(new T.ShapeGeometry(s), 'white'), g = new T.Group(); g.add(m); return { g }; };
  const sheetOf = () => { const g = new T.Group(), m = CAST.M(new T.PlaneGeometry(1, 1), 'white'); m.rotation.x = -Math.PI / 2; g.add(m); return { g }; };
  const kinds = { door, star, floor: sheetOf };
  window.model = kind => {
    const r = (kinds[kind] || (() => CAST.make(kind)))(), names = new Map(); for (const k in r) if (r[k] && r[k].isObject3D) names.set(r[k], k); r.g.position.set(0, 0, 0); r.g.rotation.set(0, 0, 0); r.g.updateMatrixWorld(true); if (r.teeth) r.teeth.visible = true;
    const joints = []; const walk = (o, j) => { if (names.has(o)) { joints.push({ name: names.get(o), on: j, at: o.position.toArray(), turn: [o.rotation.x, o.rotation.y, o.rotation.z], o, v: [], n: [], u: [], i: [] }); j = joints.length - 1; }
      if (o.isMesh) { const J = joints[j], g = o.geometry, m = new T.Matrix4().copy(J.o.matrixWorld).invert().multiply(o.matrixWorld), nm = new T.Matrix3().getNormalMatrix(m), t = place(o.material.uniforms.map.value), base = J.v.length / 3, p = new T.Vector3(), P = g.attributes.position, N = g.attributes.normal, U = g.attributes.uv, inn = (v, a) => (a * 64 + Math.min(63.98, Math.max(.02, v * 64)));
        for (let i = 0; i < P.count; i++) { p.fromBufferAttribute(P, i).applyMatrix4(m); J.v.push(p.x, p.y, -p.z); p.fromBufferAttribute(N, i).applyMatrix3(nm).normalize(); J.n.push(p.x, p.y, -p.z); J.u.push(inn(U.getX(i), t % 8) / 512, 1 - (inn(1 - U.getY(i), t / 8 | 0)) / 256); }
        const I = g.index ? [...g.index.array] : [...Array(P.count).keys()]; for (let i = 0; i < I.length; i += 3) J.i.push(base + I[i], base + I[i + 2], base + I[i + 1]); }
      o.children.forEach(c => walk(c, j)); }; walk(r.g, -1); return joints.map(({ o, ...j }) => ({ ...j, at: [j.at[0], j.at[1], -j.at[2]] }));
  };
  window.sheet = () => sheet.toDataURL('image/png').split(',')[1];
  window.cards = kinds => { const c = document.createElement('canvas'); c.width = 48 * kinds.length; c.height = 48; const x = c.getContext('2d'); kinds.forEach((k, i) => x.drawImage(VIEW.thumb(k, 48, 48), i * 48, 0)); return c.toDataURL('image/png').split(',')[1]; };
}

const Kinds = ['guest', 'butler', 'hound', 'cook', 'snare', 'gift', 'chain', 'blob', 'door', 'star', 'floor'];
(async () => {
  fs.mkdirSync(out, { recursive: true });
  const b = await chromium.launch({ args: ['--use-gl=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist', '--allow-file-access-from-files'] }), p = await b.newPage(); p.setDefaultTimeout(60000); p.on('pageerror', e => console.log('ERR', e.message)); p.on('console', m => m.type() === 'error' && console.log(m.text().slice(0, 500)));
  await p.goto('about:blank'); await p.evaluate(() => { let s = 20260; Math.random = () => (s = (s * 16807) % 2147483647) / 2147483647; }); // the same specks every time
  for (const f of ['three.min', 'house', 'sim', 'rooms', 'cast', 'view']) await p.addScriptTag({ path: path.join(mock, f + '.js') });
  await p.evaluate(`(${prepare})(${W}, ${H})`);
  const { CAMS } = require(path.join(mock, 'house.js'));
  if (!only || only === 'cast') {
    const parts = [], int = v => { const a = Buffer.alloc(4); a.writeInt32LE(v); parts.push(a); }, floats = v => parts.push(Buffer.from(new Float32Array(v).buffer)); let corners = 0;
    for (const k of Kinds) { const js = await p.evaluate(k => model(k), k); int(js.length); for (const j of js) { int(j.name.length); parts.push(Buffer.from(j.name, 'latin1')); int(j.on); floats(j.at); floats(j.turn); int(j.v.length / 3); int(j.i.length); floats(j.v); floats(j.n); floats(j.u); parts.push(Buffer.from(new Uint16Array(j.i).buffer)); corners += j.v.length / 3; } }
    fs.writeFileSync(path.join(out, 'Cast.bytes'), Buffer.concat(parts)); fs.writeFileSync(path.join(out, 'Cast.png'), Buffer.from(await p.evaluate(() => sheet()), 'base64')); fs.writeFileSync(path.join(out, 'Cards.png'), Buffer.from(await p.evaluate(() => cards(['butler', 'hound', 'cook', 'snare', 'gift', 'chain'])), 'base64')); console.log('cast', corners, 'corners');
  }
  for (const r in CAMS) for (let i = 0; i < CAMS[r].length; i++) { if (only && !r.includes(only)) continue; const px = Buffer.from(await p.evaluate(([r, i]) => shoot(r, i), [r, i]), 'base64'), f = png(W, H * 5, 3, px); fs.writeFileSync(path.join(out, r + i + '.png'), f); console.log(r + i, f.length >> 10, 'KB'); }
  await b.close();
})();
