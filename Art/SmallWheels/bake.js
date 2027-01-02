// Takes the room of Small Wheels out of its mockup (Art/SmallWheels/source) for Unity: every picture that is painted there, and the shapes of
// everything but the tops, which Assets/Scripts/Scenarios/SmallWheels/WheelsRoom.cs makes itself from the course in Sim/Park.cs.
//   node bake.js <three.min.js, r128: npm pack three@0.128.0>
// Needs Playwright with Chromium. Writes to Assets/Resources/SmallWheels: *.jpg and *.png, and Models.bytes, read by WheelsLook.cs:
//   how many shapes there are, and for each one: its name and its picture's (a byte for how long, then letters), a byte of flags (1 doesn't
//   shine: no light on it, 2 seen from both sides, 4 an ink line round it, 8 throws a shadow, 16 is in the shade of others, 32 its picture
//   repeats, 64 no haze), how many points and corners, the lowest and the highest place, then for all points: place (3 ushort between those), normal (3
//   sbyte), colour (3 bytes), with a picture where on it (2 floats), with ink which way the line goes out (3 sbyte); then the corners
//   (ushort, or int from 65536 points on). x, y and z are Unity's: three.js has z the other way round.
'use strict';
const fs = require('fs'), path = require('path'), { chromium } = require('playwright');
const root = path.join(__dirname, '../..'), out = path.join(root, 'Assets/Resources/SmallWheels'), fonts = path.join(root, 'Assets/Resources/Fonts');
const css = [['Chango', 'Chango-Regular'], ['Permanent Marker', 'PermanentMarker-Regular'], ['Sedgwick Ave Display', 'SedgwickAveDisplay-Regular']]
  .map(([name, file]) => `@font-face{font-family:"${name}";src:url(data:font/ttf;base64,${fs.readFileSync(path.join(fonts, file + '.ttf')).toString('base64')})}`).join('');

function inPage() {
  const T = THREE, w = Wheels.world, pictures = {}, names = new Map(), shapes = new Map(), tops = Sim.Park.Tops.map(t => 'Top-' + t.id);
  const picture = (t, name, clear = false) => { if (!names.has(t.image)) { while (pictures[name]) name = name.replace(/\d*$/, n => +(n || 1) + 1); names.set(t.image, name); const c = t.image; pictures[name] = { clear, wide: c.width, high: c.height, url: clear ? c.toDataURL('image/png') : c.toDataURL('image/jpeg', .88) }; } return names.get(t.image); };
  // The tops come first, in their order: only what is painted on them
  let n = 0; const skip = new Set(); w.scene.children.forEach(m => { if (m.isMesh && m.geometry.type === 'PlaneGeometry' && m.material.map && m.receiveShadow && n < tops.length) { picture(m.material.map, tops[n++]); skip.add(m); } });
  if (n !== tops.length) throw new Error('only ' + n + ' tops');
  const v = new T.Vector3();
  function add(part, mesh, from) {
    if (skip.has(mesh) || !mesh.isMesh || mesh.isInstancedMesh || mesh.material === ink) return;
    const g = mesh.geometry, all = Array.isArray(mesh.material), m = new T.Matrix4().multiplyMatrices(from, mesh.matrixWorld), nm = new T.Matrix3().getNormalMatrix(m), inked = mesh.children.some(c => c.material === ink), p = g.attributes.position, nn = g.attributes.normal, uv = g.attributes.uv, o3 = g.attributes.out3;
    const index = g.index ? g.index.array : Array.from({ length: p.count }, (_, i) => i);
    for (const part3 of all ? g.groups : [{ start: 0, count: index.length, materialIndex: 0 }]) {
      const mat = all ? mesh.material[part3.materialIndex] : mesh.material, flat = mat.isMeshBasicMaterial, map = mat.map && picture(mat.map, 'Paint', mat.transparent), repeats = mat.map && mat.map.wrapS === T.RepeatWrapping;
      const flags = (flat ? 1 : 0) | (mat.side === T.DoubleSide ? 2 : 0) | (inked ? 4 : 0) | (mesh.castShadow ? 8 : 0) | (mesh.receiveShadow ? 16 : 0) | (repeats ? 32 : 0) | (mat.fog ? 0 : 64), key = [part, map || '', flags].join('|');
      if (!shapes.has(key)) shapes.set(key, { part, map: map || '', flags, at: [], normal: [], color: [], uv: [], out: [], turns: [] });
      const s = shapes.get(key), known = new Map(), c = mat.color, rgb = [c.r, c.g, c.b].map(x => Math.round(x * 255));
      const point = i => { if (known.has(i)) return known.get(i); const k = s.at.length / 3; known.set(i, k); v.fromBufferAttribute(p, i).applyMatrix4(m); s.at.push(v.x, v.y, -v.z); v.fromBufferAttribute(nn, i).applyMatrix3(nm).normalize(); s.normal.push(v.x, v.y, -v.z); s.color.push(...rgb); if (map) { const r = mat.map.repeat; s.uv.push(uv.getX(i) * r.x, uv.getY(i) * r.y); } if (inked) { v.fromBufferAttribute(o3, i).applyMatrix3(nm).normalize(); s.out.push(v.x, v.y, -v.z); } return k; };
      for (let i = part3.start; i < part3.start + part3.count; i += 3) s.turns.push(point(index[i]), point(index[i + 2]), point(index[i + 1]));
    }
  }
  let ink; w.scene.traverse(o => { if (o.isMesh && o.material.isShaderMaterial) ink = o.material; });
  // The hands stand still at the middle, without anything they do
  const riders = w.riders, one = new T.Matrix4();
  for (const r of riders) { r.root.visible = true; for (const g of [r.root, r.tilt, r.board, r.hand, ...r.fingers.flatMap(f => [f.a, f.b, f.n])]) { g.position.set(0, 0, 0); g.rotation.set(0, 0, 0); } r.fingers.forEach(f => f.n.scale.set(.5, 1, .8)); }
  w.scene.updateMatrixWorld(true);
  const mine = new Set(); riders.forEach(r => r.root.traverse(o => mine.add(o)));
  w.scene.traverse(o => { if (!mine.has(o)) add('Room', o, one); });
  riders.forEach((r, p) => {
    const f = r.fingers[0], fingers = new Set(); r.fingers.forEach(q => [q.a, q.b, q.n].forEach(o => o.traverse(c => fingers.add(c))));
    r.board.traverse(o => add('Board' + p, o, one)); r.hand.traverse(o => { if (!fingers.has(o)) add('Hand' + p, o, one); });
    f.a.traverse(o => add('Upper' + p, o, one)); f.b.traverse(o => add('Lower' + p, o, one)); f.n.traverse(o => add('Nail' + p, o, one));
  });
  // What is sprayed during a race: both splashes and the dab, side by side
  const sheet = document.createElement('canvas'); sheet.width = 1536; sheet.height = 512; const g = sheet.getContext('2d'); [w.splats[0], w.splats[1], w.dab].forEach((t, i) => g.drawImage(t.image, i * 512, 0, 512, 512)); picture({ image: sheet }, 'Stamps', true);

  const bytes = []; const buf = new ArrayBuffer(4), dv = new DataView(buf), put = (n, set, x) => { dv[set](0, x, true); for (let i = 0; i < n; i++) bytes.push(dv.getUint8(i)); }, int = x => put(4, 'setInt32', x), float = x => put(4, 'setFloat32', x), word = t => { bytes.push(t.length); for (const c of t) bytes.push(c.charCodeAt(0)); }, small = x => put(1, 'setInt8', Math.round(x * 127));
  int(shapes.size); const about = [];
  for (const s of shapes.values()) {
    const n = s.at.length / 3, low = [1e9, 1e9, 1e9], high = [-1e9, -1e9, -1e9]; s.at.forEach((x, i) => { low[i % 3] = Math.min(low[i % 3], x); high[i % 3] = Math.max(high[i % 3], x); });
    word(s.part); word(s.map); bytes.push(s.flags); int(n); int(s.turns.length); low.forEach(float); high.forEach(float);
    s.at.forEach((x, i) => put(2, 'setUint16', Math.round((x - low[i % 3]) / Math.max(1e-6, high[i % 3] - low[i % 3]) * 65535))); s.normal.forEach(small); s.color.forEach(c => bytes.push(c)); s.uv.forEach(float); s.out.forEach(small);
    s.turns.forEach(n < 65536 ? t => put(2, 'setUint16', t) : int); about.push([s.part, s.map, s.flags, n, s.turns.length / 3].join(' '));
  }
  let text = ''; for (let i = 0; i < bytes.length; i += 8192) text += String.fromCharCode(...bytes.slice(i, i + 8192));
  return { shapes: btoa(text), pictures, about };
}

(async () => {
  const three = fs.readFileSync(process.argv[2]), browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] }), page = await browser.newPage({ viewport: { width: 640, height: 360 } });
  page.on('pageerror', e => console.log('PAGE', e.message));
  await page.route('**/three.min.js', r => r.fulfill({ contentType: 'text/javascript', body: three }));
  await page.route('**/fonts.googleapis.com/**', r => r.fulfill({ contentType: 'text/css', body: css }));
  await page.goto('file://' + path.join(root, 'Art/SmallWheels/source/index.html'));
  await page.waitForFunction(() => window.Wheels?.world && document.getElementById('load').hidden, null, { timeout: 120000 });
  await page.evaluate(() => { window.requestAnimationFrame = () => 0; });
  const got = await page.evaluate(inPage);
  fs.mkdirSync(out, { recursive: true }); for (const f of fs.readdirSync(out)) if (/\.(jpg|png|bytes)$/.test(f) && !f.startsWith('Menu')) fs.unlinkSync(path.join(out, f));
  fs.writeFileSync(path.join(out, 'Models.bytes'), Buffer.from(got.shapes, 'base64'));
  let sum = 0; for (const [name, p] of Object.entries(got.pictures)) { const b = Buffer.from(p.url.split(',')[1], 'base64'); sum += b.length; fs.writeFileSync(path.join(out, name + (p.clear ? '.png' : '.jpg')), b); console.log(name, p.wide + 'x' + p.high, (b.length / 1024 | 0) + ' kB', p.clear ? 'png' : 'jpg'); }
  console.log(got.about.join('\n')); console.log('pictures', (sum / 1e6).toFixed(1), 'MB, shapes', (fs.statSync(path.join(out, 'Models.bytes')).size / 1e6).toFixed(1), 'MB');
  await browser.close();
})().catch(e => { console.error(e); process.exit(1); });
