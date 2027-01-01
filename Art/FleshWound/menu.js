// The menu picture, drawn by the browser mockup itself (Art/FleshWound/source) in three layers that GameArt.cs moves about:
// the room, blue, and red.
//   node Art/FleshWound/menu.js        needs Playwright; writes Assets/Resources/FleshWound/Menu0..2.png
const fs = require('fs'), path = require('path'), { chromium } = require('playwright');
const root = path.join(__dirname, '../..'), from = path.join(root, 'Art/FleshWound/source'), to = path.join(root, 'Assets/Resources/FleshWound');
const SIZE = 1024;

/** Runs inside the mockup's own script, after everything in it. */
function paint(size) {
  frame = () => {}; // the fight on the page can stop
  TRIM[0] = '#e8432f'; TRIM[1] = '#2a6fe0'; // red against blue, as in the game
  duel = new Duel(); playing = false; notes = []; drops = []; stains = []; sparks = []; trails = [[], []]; fallen = [];
  // A moment from a fight between two bots: red's shield is up, blue comes over it, and red has found the leg.
  const bots = [new Bot(duel, 0, 2, 38), new Bot(duel, 1, 2, 538)], [a, b] = duel.fighters;
  for (let i = 0; i <= 2124; i++) { if (i % 10 === 0) for (const bot of bots) bot.think(Rules.step * 10); duel.step(); }
  W = H = size; view.width = view.height = size; g.setTransform(1, 0, 0, 1, 0, 0);
  cam = (a.x + b.x) / 2; mid = 0.5; K = size * 0.335; floor = size * 0.8;
  const shots = [], shoot = draw => { g.clearRect(0, 0, W, H); draw(); shots.push(view.toDataURL('image/png')); };
  shoot(room); shoot(() => fighter(b)); shoot(() => fighter(a));
  const w = b.wounds[0], hole = w && spot(w);
  return { shots, wound: hole && [X(hole[0]) / size, Y(hole[1]) / size], stuck: !!a.stuck, wounds: b.wounds.length };
}

(async () => {
  const browser = await chromium.launch(), page = await browser.newPage({ viewport: { width: SIZE, height: SIZE } });
  const end = '\n}\n</script>', html = fs.readFileSync(path.join(from, 'index.html'), 'utf8'), at = html.lastIndexOf(end);
  if (at < 0) throw new Error("the mockup's script doesn't end as it did");
  const sim = fs.readFileSync(path.join(from, 'sim.js'), 'utf8');
  // Red's shield is gold in the mockup.
  const ours = t => t.replace("who ? TRIM[1] : '#c98a08'", 'TRIM[who]');
  await page.setContent(ours(html.slice(0, at) + `\nwindow.paint = ${paint};` + html.slice(at)).replace('<script src="sim.js"></script>', () => `<script>${sim}</script>`));
  const made = await page.evaluate(size => window.paint(size), SIZE);
  fs.mkdirSync(to, { recursive: true });
  made.shots.forEach((s, i) => fs.writeFileSync(path.join(to, `Menu${i}.png`), Buffer.from(s.split(',')[1], 'base64')));
  console.log(`wound at ${made.wound?.map(v => v.toFixed(3))}, stuck: ${made.stuck}, wounds: ${made.wounds}`); // for GameArt.cs
  await browser.close();
})();
