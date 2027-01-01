// Pictures out of index.html: node pictures.js <out.jpg> [move:step:yaw:tilt ...]. Needs playwright; THREE=<three.min.js> if the web can't be reached.
const path = require('path'), fs = require('fs'), { chromium } = require('playwright');
(async () => {
  const [out, ...want] = process.argv.slice(2), shots = want.length ? want : ['skid:22:20:10', 'limbo:30:60:12', 'lean:30:20:10', 'dive:16:20:10', 'duck:30:20:10', 'flip:18:70:8'];
  const b = await chromium.launch({ args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--allow-file-access-from-files'] }), p = await b.newPage({ viewport: { width: 760, height: 620 } });
  p.on('pageerror', e => console.log('error', e.message)); p.on('console', m => m.type() === 'error' && console.log(m.text()));
  if (process.env.THREE) await p.route('**/three.min.js', r => r.fulfill({ path: process.env.THREE, contentType: 'text/javascript' }));
  await p.route('**/fonts.googleapis.com/**', r => r.abort());
  await p.emulateMedia({ reducedMotion: 'reduce' }); await p.goto('file://' + path.join(__dirname, 'index.html'), { waitUntil: 'load' });
  await p.addStyleTag({ content: 'header,footer{display:none!important}' });
  const made = [];
  for (const s of shots) { const [m, i, y, t] = s.split(':'); await p.evaluate(([m, i, y, t]) => look(m, +i, +y, +t), [m, i, y, t]); await p.waitForTimeout(500); made.push((await p.screenshot({ type: 'png' })).toString('base64')); }
  const q = await b.newPage({ viewport: { width: 1520, height: 620 * Math.ceil(made.length / 2) } });
  await q.setContent('<body style="margin:0;display:grid;grid-template-columns:1fr 1fr">' + made.map(d => `<img width=760 src="data:image/png;base64,${d}">`).join('')); await q.waitForTimeout(300);
  await q.screenshot({ path: out, type: 'jpeg', quality: 86 }); await b.close();
})();
