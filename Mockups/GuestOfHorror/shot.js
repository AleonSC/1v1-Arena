// node shot.js [folder] [part of a name]: takes the pictures again. Needs playwright and its chromium.
const { chromium } = require('playwright'), path = require('path'), out = process.argv[2] || path.join(__dirname, 'pictures'), only = process.argv[3] || '';
const H = require('./house.js'), SCENES = {
  title: () => { GH.begin('title', 7); GH.run(.5); },
  'guest-staff': () => { GH.begin('guest', 7); const G = GH.G, g = G.guest; GH.bots().house.think = () => { }; g.room = 'west'; g.x = 11.4; g.z = 8.6; g.a = -Math.PI / 2; ['butler', 'hound', 'cook'].forEach((k, i) => G.foes.push({ id: 90 + i, k, room: 'west', x: 9 + [0, 1.3, -1][i], z: 8.2 + [.9, .9, 0][i], a: Math.PI / 2 - .2, hp: 9, s: 'walk', t: 99, v: 0, step: .3, hurt: 0 })); G.look('hall'); GH.keys().KeyF = 1; GH.run(.6); GH.keys().KeyF = 0; },
  'house-ghost': () => { GH.begin('house', 7); const G = GH.G; GH.bots().guest.think = () => ({}); G.look('kitchen', 0); GH.run(5); G.play('butler', 3, 17.6); G.play('snare', 2.2, 15); GH.run(3); G.house.dread = 8.4; GH.aim('hound', 640, 320); GH.run(.1); },
  'house-same': () => { GH.begin('house', 7); const G = GH.G, g = G.guest; g.room = 'study'; g.x = 23; g.z = 13; g.a = 1; GH.bots().guest.think = () => ({}); G.house.dot.t = G.t; G.house.bell.room = 'study'; G.look('study', 1); G.house.dread = 9; GH.run(5); GH.aim('cook', 250, 260); GH.run(.1); },
  'guest-green': () => { GH.begin('guest', 9); const G = GH.G, g = G.guest; GH.bots().house.think = () => { }; g.room = 'bedroom'; g.x = 17.8; g.z = 4.6; g.a = 2.6; G.look('bedroom', 1); GH.run(4); },
  'guest-door': () => { GH.begin('guest', 9); const G = GH.G, g = G.guest; GH.bots().house.think = () => { }; g.x = 11; g.z = 10.6; g.a = Math.PI; GH.run(4); G.use(); GH.run(.85); },
  'guest-dark': () => { GH.begin('guest', 9); const G = GH.G, g = G.guest; GH.bots().house.think = () => { }; g.room = 'kitchen'; g.x = 3; g.z = 16; g.a = 2.2; g.hp = 30; g.keys = [0, 1]; g.ammo = 3; G.dark.kitchen = 9; G.look('hall'); G.foes.push({ id: 90, k: 'butler', room: 'kitchen', x: 4.2, z: 18, a: -2.6, hp: 3, s: 'walk', t: 0, v: 0, step: 0, hurt: 0 }); GH.keys().KeyF = 1; GH.run(.7); GH.keys().KeyF = 0; },
  'guest-map': () => { GH.begin('guest', 9); const G = GH.G; G.guest.room = 'study'; G.guest.x = 23; G.guest.z = 13; G.seen = { hall: 1, kitchen: 1, study: 1, west: 1 }; G.items = G.items.filter(i => i.room !== 'kitchen'); GH.run(4); GH.map(true); GH.run(.1); },
  over: () => { GH.begin('guest', 9); const G = GH.G; GH.run(2); G.guest.hp = 1; G.harm(20, { x: 14, z: 18 }); GH.run(3.4); },
  watch: () => { GH.begin('watch', 12); GH.run(33); },
  'guest-hall': () => { GH.begin('guest', 7); GH.run(5); },
};
// every camera: node shot.js folder cam
for (const r in H.CAMS) H.CAMS[r].forEach((c, i) => SCENES['cam-' + r + i] = `() => { GH.begin('house', 7); GH.G.look('${r}', ${i}); GH.bots().guest.think = () => ({}); GH.run(1); }`);
(async () => {
  const b = await chromium.launch({ args: ['--use-gl=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist', '--allow-file-access-from-files'] }), p = await b.newPage({ viewport: { width: 1708, height: 960 } }); p.setDefaultTimeout(40000); let bad = 0; p.on('pageerror', e => { bad++; console.log('ERR', e.message, (e.stack || '').split('\n').slice(1, 3).join(' ')); }); p.on('console', m => { if (m.type() === 'error') { bad++; console.log(m.text().slice(0, 600)); } });
  await p.goto('file://' + path.join(__dirname, 'index.html') + '?still'); await p.waitForFunction(() => window.GH);
  for (const [name, f] of Object.entries(SCENES)) { if (only ? !name.includes(only) : name.startsWith('cam-')) continue; const t = Date.now(); await p.evaluate(`(${f})()`); await p.evaluate(() => { GH.hush(); GH.draw(); }); await p.screenshot({ path: path.join(out, name + '.jpg'), quality: 90, type: 'jpeg' }); console.log(name, Date.now() - t, 'ms'); }
  await b.close(); process.exitCode = bad ? 1 : 0;
})();
