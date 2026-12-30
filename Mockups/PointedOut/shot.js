// Takes the pictures: node shot.js [folder]
const { chromium } = require('playwright'), path = require('path'), out = path.resolve(process.argv[2] || 'pictures'), only = process.argv[3];
// The same moment for both sides: where the one who hides stands, and the pointer.
const stage = (o = {}) => {
  G.still = true; const h = G.h, at = { x: 17, z: 21.6, ...o.h }, ptr = { x: 17.6, z: 11.2, ...o.ptr };
  Object.assign(h, at, { yaw: Math.atan2(ptr.x - at.x, ptr.z - at.z) + .1, pitch: .2, got: 3, phase: 1.3, amp: .55, ...o.more }); h.rot = h.yaw + .15;
  const f = { x: Math.sin(h.yaw), z: Math.cos(h.yaw) };
  G.people = G.people.filter(p => { if (p === h) return true; const dx = p.x - h.x, dz = p.z - h.z, a = dx * f.x + dz * f.z, s = Math.abs(dx * f.z - dz * f.x); return !(a > -.6 && a < 3.4 && s < .7 + Math.max(0, a) * .12); });
  h.home = null; Object.assign(G.cur, { x: ptr.x, z: ptr.z, tx: ptr.x, tz: ptr.z, lift: 2.6, turn: Math.atan2(at.x - ptr.x, at.z - ptr.z), ...o.cur });
  sortOut(); for (let i = 0; i < 12; i++) { moveCrowd(.03); G.time += .03; } h.x = at.x; h.z = at.z; sortOut(); G.time = 3.1; G.left = 134; G.fear = o.fear ?? .35; G.at = { x: 3, z: 3 }; G.zoom = 11; G.mouse = null;
};
const SHOTS = {
  '1-seeker': ['seeker', 'stage();'],
  '2-hider': ['hider', 'stage(); G.h.copy = G.people.find(p => p.look.kind === "mushroom").look;'],
  '3-hider-copied': ['hider', 'stage({ h: { x: 17.6, z: 1 }, ptr: { x: 16.4, z: -4.6 }, fear: .85, more: { pitch: .28 } }); G.h.look = G.h.copy = G.people.find(p => p.look.kind === "wizard" && p.look.c[2] === P.blue1).look; G.h.wear = 5.2;'],
  '4-seeker-wrong': ['seeker', 'stage(); G.zoom = 22; G.at = { x: 15, z: 13 }; G.cur.wait = 2.6; G.hint = { x: 13, z: 15, left: 3 };'],
  '5-hider-wrong': ['hider', 'stage(); G.cur.wait = 2.6; G.cur.lift = 0; G.fear = .2;'],
};
(async () => {
  const br = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--allow-file-access-from-files'] }), pg = await br.newPage({ viewport: { width: 1920, height: 1080 } });
  pg.on('console', m => m.type() === 'error' && console.log(m.text().slice(0, 900))); pg.on('pageerror', e => console.log(e.stack));
  await pg.addInitScript(() => { window.HOLD = true; }); await pg.goto('file://' + path.join(__dirname, 'index.html')); await pg.waitForFunction('window.READY', { timeout: 60000 });
  console.log(await pg.evaluate(() => [G.people.length, KIND.map(k => V.crowd[k].far.geometry.attributes.position.count / 3).reduce((a, b) => a + b) / KIND.length, KIND.map(k => V.crowd[k].near.geometry.attributes.position.count / 3).reduce((a, b) => a + b) / KIND.length, V.hall.geometry.attributes.position.count / 3].join(' ')));
  for (const [name, [mode, f]] of Object.entries(SHOTS)) {
    if (only && !name.startsWith(only)) continue;
    await pg.evaluate(([m, s]) => { setMode(m); document.body.classList.add('bare'); start(7); eval(s); ui.looks(); drawAll(); }, [mode, 'const stage = ' + stage + ';' + f]);
    await pg.screenshot({ path: path.join(out, name + '.png') });
  }
  await br.close();
})();
