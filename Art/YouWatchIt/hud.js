// node Art/YouWatchIt/hud.js: what lies on the screen of You Watch It, into Assets/Resources/YouWatchIt/Hud. Twice as large as it's shown. Needs Playwright.
'use strict';
const fs = require('fs'), path = require('path'), { chromium } = require('playwright'), ROOT = path.join(__dirname, '../..'), OUT = path.join(ROOT, 'Assets/Resources/YouWatchIt/Hud');
const INK = '#2a1d12', PAPER = '#dcc79c', W = '#fff', font = fs.readFileSync(path.join(ROOT, 'Assets/Resources/Fonts/SpecialElite-Regular.ttf')).toString('base64');
const tape = () => { let t = ''; const TW = 740; for (let i = 0; i <= 40; i++) { const x = i / 40 * TW, b = i % 10 === 0, h = i % 5 === 0; t += `<path d="M${x} 0V${b ? 32 : h ? 24 : 14}" stroke="#241a08" stroke-width="${b ? 4 : 2}"/>`; if (b && i < 40) t += `<text x="${x + 10}" y="60" font-family="Elite" font-size="32" fill="#241a08">${i / 10}${i ? ' m' : ''}</text>`; } return `<defs><linearGradient id="g" x2="0" y2="1"><stop stop-color="#f4d45a"/><stop offset="1" stop-color="#e2b83a"/></linearGradient></defs><rect width="740" height="76" fill="url(#g)"/>${t}`; };
const slots = [0, 1, 2, 3, 4].map(i => 52 + i * 84), all = {
  // the left end of a tag, and the right one; the middle is filled in
  TagLeft: [62, 80, `<path fill-rule="evenodd" d="M34 0H62V80H34L2 60Q0 58.5 0 56V24Q0 21.5 2 20ZM32 30A10 10 0 1 0 32 50A10 10 0 1 0 32 30Z" fill="${PAPER}"/>`],
  TagRight: [12, 80, `<path d="M0 0H6Q12 0 12 6V74Q12 80 6 80H0Z" fill="${PAPER}"/>`],
  Tape: [740, 76, tape()],
  MarkEdge: [64, 56, '<path d="M32 48L8 6H56Z" stroke="#fff6dc" stroke-width="9" stroke-linejoin="round" fill="#fff6dc"/>'], Mark: [64, 56, `<path d="M32 46L10 8H54Z" fill="${W}"/>`],
  Lock: [448, 190, `<defs><linearGradient id="g" x2="0" y2="1"><stop stop-color="#d9a945"/><stop offset="1" stop-color="#8f6420"/></linearGradient></defs><rect width="448" height="190" rx="12" fill="url(#g)"/><rect x="18" y="112" width="412" height="60" rx="6" fill="#b98a33"/><path d="M18 112H430" stroke="#4a3211" stroke-width="4"/>${slots.map(x => `<rect x="${x - 24}" y="16" width="48" height="146" rx="6" fill="#2b1c0c"/>`).join('')}`],
  Driver: [36, 50, `<rect width="36" height="50" rx="4" fill="${W}"/>`], Pin: [36, 52, `<path d="M0 0H36V36L18 52L0 36Z" fill="${W}"/>`],
  Spring: [36, 100, `<path d="M4 2${[1, 2, 3, 4, 5, 6].map(j => `L${j % 2 ? 32 : 4} ${2 + 96 * j / 6}`).join('')}" stroke="#cfd6da" stroke-width="5" stroke-linejoin="round" fill="none"/>`],
  Open: [64, 42, `<g transform="translate(32 21)"><path d="M-28 0Q0 -32 28 0Q0 32 -28 0Z" fill="none" stroke="${W}" stroke-width="5" stroke-linejoin="round"/><circle r="9" fill="${W}"/></g>`],
  Shut: [64, 42, `<path transform="translate(32 21)" d="M-28 -3Q0 23 28 -3M-19 7L-25 15M0 11V20M19 7L25 15" fill="none" stroke="${W}" stroke-width="5" stroke-linecap="round"/>`],
  Bulb: [34, 48, `<g fill="none" stroke="${INK}" stroke-width="4" stroke-linecap="round" stroke-linejoin="round"><path d="M11 34C11 27 4 25 4 16A13 13 0 0 1 30 16C30 25 23 27 23 34Z"/><path d="M12 40H22M14 46H20"/></g>`],
  Stare: [150, 150, '<g transform="translate(75 75)"><circle r="62" fill="#120c07" fill-opacity=".69"/><g stroke="#fff6dc" stroke-width="6" stroke-linecap="round" fill="none"><path d="M-34 0Q0 -38 34 0Q0 38 -34 0Z"/><circle r="11" fill="#fff6dc" stroke="none"/></g></g>'],
  Notch: [10, 16, '<rect x="2" y="1" width="6" height="14" rx="3" fill="#fff6dc"/>'],
  Key: [40, 44, `<rect x="0" y="0" width="40" height="44" rx="6" fill="${INK}"/>`],
  Paint: [4, 4, `<rect width="4" height="4" fill="${W}"/>`],
};
(async () => {
  fs.mkdirSync(OUT, { recursive: true }); const b = await chromium.launch(), p = await b.newPage({ deviceScaleFactor: 2, viewport: { width: 800, height: 300 } });
  for (const [n, [w, h, s]] of Object.entries(all)) {
    await p.setContent(`<style>@font-face{font-family:Elite;src:url(data:font/ttf;base64,${font})}body{margin:0}svg{display:block}</style><svg id="a" width="${w}" height="${h}" viewBox="0 0 ${w} ${h}">${s}</svg>`); await p.evaluate(() => document.fonts.load('32px Elite').then(() => document.fonts.ready));
    await p.screenshot({ path: path.join(OUT, n + '.png'), omitBackground: true, clip: { x: 0, y: 0, width: w, height: h } });
  }
  await b.close(); console.log(Object.keys(all).length, 'pictures');
})();
