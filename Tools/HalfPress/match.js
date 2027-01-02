// Is Half Light what the user picked? Takes the two Daylight pictures of the mock-up afresh, without loss, has the game draw the same two
// moments with its own shaders, and says how far apart they are, pixel by pixel. Without the bikes and their walls of light: those have moved on since
// (HalfBike.cs, HalfLight.shader).
//   node match.js [folder]      writes <shot>-want.png, <shot>-game.png and <shot>-off.png (8 times what is different) there
// Fails if they differ by more than nobody could see. Needs python3 with Pillow and numpy, and what draw.js of ApexPress says.
'use strict';
const { chromium } = require('playwright'), fs = require('fs'), path = require('path'), { execFileSync } = require('child_process');
const dir = path.resolve(process.argv[2] || path.join(__dirname, 'out/match')), mock = path.join(__dirname, '../../Art/HalfLight/source');
(async () => {
  fs.mkdirSync(dir, { recursive: true });
  const shots = [['pipe', 1600, 900], ['tunnel', 988, 900]];
  if (!process.env.KEEP || !fs.existsSync(path.join(dir, 'tunnel-want.png'))) {
    const b = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--ignore-gpu-blocklist', '--allow-file-access-from-files'] }), p = await b.newPage();
    p.on('pageerror', e => console.log('PAGE', e.stack));
    await p.goto('file://' + path.join(mock, 'index.html')); await p.waitForFunction(() => window.mock); await p.addScriptTag({ path: path.join(mock, 'stills.js') }); await p.evaluate(() => { window.mock.view.held = 1; window.roadOnly = true; });
    for (const [k, w, h] of shots) fs.writeFileSync(path.join(dir, k + '-want.png'), Buffer.from((await p.evaluate(([k, w, h]) => still('day', SHOTS[k], w, h), [k, w, h])).split(',')[1], 'base64'));
    await b.close();
  }
  for (const [k, w, h] of shots) { console.log(execFileSync('node', [path.join(__dirname, 'press.js'), 'match', w, h, 0, 1, 'shot:' + k, '--out', dir, '--tag', '-game', ...(k === 'tunnel' ? ['--quick', '1'] : [])], { env: { ...process.env, HALF_ROAD: '1' } }).toString().trim()); }
  console.log(execFileSync('python3', ['-c', `
import sys, numpy as np
from PIL import Image
bad = False
for k in ('pipe', 'tunnel'):
    a, b = [np.asarray(Image.open(f'{sys.argv[1]}/{k}-{n}.png').convert('RGB')).astype(int) for n in ('want', 'game')]
    d = abs(a - b); m = d.max(2)
    Image.fromarray(np.clip(d * 8, 0, 255).astype('uint8')).save(f'{sys.argv[1]}/{k}-off.png')
    print(f'{k}: off by {d.mean():.3f} of 255 on average; {(m <= 2).mean() * 100:.2f}% of the pixels within 2, {(m <= 8).mean() * 100:.2f}% within 8, {(m > 32).sum()} of {m.size} by more than 32')
    bad |= d.mean() > 0.5 or (m <= 8).mean() < 0.99
sys.exit(1 if bad else 0)`, dir]).toString().trim());
})().catch(e => { console.log((e.stdout || '').toString()); console.error(e.stderr ? e.stderr.toString() : e); process.exit(1); });
