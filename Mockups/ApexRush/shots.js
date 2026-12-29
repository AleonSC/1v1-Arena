// Takes the pictures:  node shots.js <file with a list of shots, or a list itself>   Each: {key, out, w, h, frame} or {key, out, w, h, eye, to, fov}.
const { chromium } = require('playwright'), http = require('http'), fs = require('fs'), path = require('path');
const here = __dirname, list = JSON.parse(fs.existsSync(process.argv[2]) ? fs.readFileSync(process.argv[2]) : process.argv[2]);
(async () => {
  const server = http.createServer((q, r) => { const f = path.join(here, path.normalize(decodeURIComponent(q.url.split('?')[0]))); if (!f.startsWith(here) || !fs.existsSync(f)) { r.writeHead(404); return r.end(); } r.writeHead(200, { 'content-type': f.endsWith('.html') ? 'text/html' : f.endsWith('.js') ? 'text/javascript' : 'application/octet-stream' }); fs.createReadStream(f).pipe(r); }).listen(0, '127.0.0.1');
  await new Promise(r => server.on('listening', r));
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  const page = await browser.newPage(); page.setDefaultTimeout(600000);
  page.on('console', m => console.log(m.text())); page.on('pageerror', e => console.log('PAGE', e.message));
  await page.goto(`http://127.0.0.1:${server.address().port}/view.html`);
  await page.evaluate(async () => {
    const get = async (n, how) => (await fetch('work/' + n))[how]();
    window.view = new View(document.getElementById('c')); view.noise(new Uint8Array(await get('noise.bin', 'arrayBuffer')));
    window.fetchTrack = async key => { const j = await get(key + '.json', 'json'), b = await get(key + '.bin', 'arrayBuffer'); return [j, b]; };
    const [j, b] = await fetchTrack('city'); let at = 0; const parts = [], from = [];
    for (const p of j.pieces) { const n = p.vertices * 68 + p.indices * 4; if (p.surface === 20) { parts.push(p); from.push(new Uint8Array(b, at, n)); } at += n; }
    const all = new Uint8Array(from.reduce((s, a) => s + a.length, 0)); let k = 0; for (const a of from) { all.set(a, k); k += a.length; }
    view.parts({ pieces: parts }, all.buffer);
  });
  let loaded = '';
  for (const s of list) {
    const t0 = Date.now();
    if (s.key !== loaded) { await page.evaluate(async key => { view.load(...await fetchTrack(key)); }, s.key); loaded = s.key; }
    const url = await page.evaluate(s => {
      view.size(s.w, s.h);
      let [cam, frame] = view.chase(s.frame || 0);
      if (s.lane !== undefined) { // the nearest of the places the field was put
        const l = view.json.stages.filter(t => t.lane === s.lane).sort((a, b) => Math.abs(a.s - s.s) - Math.abs(b.s - s.s))[0]; frame = l.frame;
        cam = { eye: frame.slice(0, 3), to: frame.slice(3, 6), up: V.unit(frame.slice(6, 9)), fov: frame[9], drift: V.mul(V.unit(V.sub(frame.slice(3, 6), frame.slice(0, 3))), 40), rush: s.rush || 0 };
        cam.eye = V.add(cam.eye, V.add(V.mul(cam.up, s.lift || 0), V.mul(V.unit(V.cross(cam.up, V.sub(cam.to, cam.eye))), s.aside || 0))); if (s.fov) cam.fov = s.fov; if (s.tilt) cam.to = V.add(cam.to, V.mul(cam.up, s.tilt));
      }
      if (s.eye) Object.assign(cam, { up: [0, 1, 0], drift: [0, 0, 0], rush: 0 }, s);
      else Object.assign(cam, s.cam || {});
      const g = view.g; view.shoot(cam, s.empty ? null : frame, s.time ?? (s.frame || 0) / 30 + 20, s.flash || 0);
      const e = g.getError(); if (e) console.log('GL error ' + e);
      return view.canvas.toDataURL('image/png');
    }, s);
    fs.mkdirSync(path.dirname(path.resolve(here, s.out)), { recursive: true });
    fs.writeFileSync(path.resolve(here, s.out), Buffer.from(url.split(',')[1], 'base64'));
    console.log(s.out, ((Date.now() - t0) / 1000).toFixed(1) + ' s');
  }
  await browser.close(); server.close();
})().catch(e => { console.error(e); process.exit(1); });
