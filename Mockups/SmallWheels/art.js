// Small Wheels: everything that is sprayed. Throw-ups, tags, bricks and splats, all drawn on canvases.
const Art = (() => {
const Ink = '#17101f', Players = ['#ff2d4a', '#1f7bff'], Light = ['#ff8a5c', '#5fe0ff'], Deep = ['#8f0f3d', '#1b2a9c'];
let seed = 7;
const rnd = (a = 0, b = 1) => { seed = (seed * 16807) % 2147483647; return a + (b - a) * seed / 2147483647; };
const pick = a => a[Math.floor(rnd(0, a.length))];
const canvas = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return [c, c.getContext('2d')]; };

/** A cloud of overspray: many fine dots, denser in the middle. */
function mist(g, x, y, r, colour, n = 500, a = .5) {
  g.fillStyle = colour;
  for (let i = 0; i < n; i++) { const d = r * Math.pow(rnd(), .7), t = rnd(0, 6.283); g.globalAlpha = a * (1 - d / r * .8); const s = rnd(.6, 2.6); g.fillRect(x + Math.cos(t) * d, y + Math.sin(t) * d, s, s); }
  g.globalAlpha = 1;
}
function drip(g, x, y, l, w, colour) {
  g.strokeStyle = g.fillStyle = colour; g.lineCap = 'round'; g.lineWidth = w; g.beginPath(); g.moveTo(x, y); g.lineTo(x, y + l); g.stroke();
  g.beginPath(); g.arc(x, y + l, w * .8, 0, 7); g.fill();
}
/** A throw-up: fat letters that lean on each other, block shadow, outline, fade, shine, drips. x, y is its middle. */
function piece(g, word, x, y, size, [top, low, block = Ink, edge = '#fff'], tilt = 0, drips = 5) {
  g.save(); g.translate(x, y); g.rotate(tilt); g.lineJoin = g.lineCap = 'round'; g.textAlign = 'center'; g.textBaseline = 'middle';
  g.font = `${size}px Chango, "Arial Black", sans-serif`;
  const ws = [...word].map(c => c === ' ' ? size * .4 : g.measureText(c).width * .84), total = ws.reduce((a, b) => a + b, 0);
  let at = -total / 2;
  const L = [...word].map((c, i) => { const l = { c, x: at + ws[i] / 2, y: (i % 2 ? .06 : -.05) * size + rnd(-.03, .03) * size, r: rnd(-.13, .13), s: rnd(.95, 1.12) }; at += ws[i]; return l; });
  const each = f => L.forEach(l => { g.save(); g.translate(l.x, l.y); g.rotate(l.r); g.scale(l.s, l.s * 1.12); f(l); g.restore(); });
  for (let i = 0; i < 6; i++) mist(g, rnd(-.5, .5) * total, rnd(-.4, .5) * size, size * .9, top, 260, .5);
  g.strokeStyle = edge; g.lineWidth = size * .36; each(l => g.strokeText(l.c, size * .05, size * .05));
  g.strokeStyle = block; g.lineWidth = size * .2;
  for (let k = 6; k >= 0; k--) each(l => g.strokeText(l.c, size * .022 * k, size * .022 * k));
  for (let i = 0; i < drips; i++) { const dx = rnd(-.45, .45) * total; drip(g, dx, size * .4, size * rnd(.2, .6), size * .035, low); }
  L.forEach((l, i) => {
    g.save(); g.translate(l.x, l.y); g.rotate(l.r); g.scale(l.s, l.s * 1.12);
    g.strokeStyle = block; g.lineWidth = size * .17; g.strokeText(l.c, 0, 0);
    const f = g.createLinearGradient(0, -size * .45, 0, size * .4); f.addColorStop(0, top); f.addColorStop(.48, top); f.addColorStop(.56, low); f.addColorStop(1, low);
    g.fillStyle = f; g.strokeStyle = f; g.lineWidth = size * .05; g.strokeText(l.c, 0, 0); g.fillText(l.c, 0, 0);
    g.strokeStyle = '#fff'; g.lineWidth = size * .035; g.beginPath(); g.arc(-ws[i] * .16, -size * .17, size * .13, 3.4, 4.6); g.stroke();
    g.restore();
  });
  g.restore();
}
/** A quick handstyle tag. */
function tag(g, word, x, y, size, colour, tilt = 0) {
  g.save(); g.translate(x, y); g.rotate(tilt); g.textAlign = 'center'; g.textBaseline = 'middle'; g.fillStyle = colour;
  g.font = `${size}px "Sedgwick Ave Display", "Permanent Marker", cursive`; g.fillText(word, 0, 0);
  const w = g.measureText(word).width; g.strokeStyle = colour; g.lineCap = 'round'; g.lineWidth = size * .07;
  g.beginPath(); g.moveTo(-w * .5, size * .5); g.quadraticCurveTo(0, size * .34, w * .55, size * .46); g.stroke(); g.restore();
}
const marks = {
  crown(g, s) { g.beginPath(); g.moveTo(-s, s * .6); g.lineTo(-s, -s * .5); g.lineTo(-s * .45, s * .05); g.lineTo(0, -s * .85); g.lineTo(s * .45, s * .05); g.lineTo(s, -s * .5); g.lineTo(s, s * .6); g.closePath(); },
  bolt(g, s) { g.beginPath(); g.moveTo(s * .25, -s); g.lineTo(-s * .65, s * .15); g.lineTo(-s * .05, s * .15); g.lineTo(-s * .3, s); g.lineTo(s * .7, -s * .25); g.lineTo(s * .08, -s * .25); g.lineTo(s * .55, -s); g.closePath(); },
  star(g, s) { g.beginPath(); for (let i = 0; i < 10; i++) { const r = i % 2 ? s * .45 : s, a = i * Math.PI / 5 - 1.57; g.lineTo(Math.cos(a) * r, Math.sin(a) * r); } g.closePath(); },
  arrow(g, s) { g.beginPath(); g.moveTo(-s, s * .5); g.quadraticCurveTo(-s * .1, s * .5, s * .2, -s * .1); g.lineTo(-s * .15, -s * .25); g.lineTo(s * .75, -s * .9); g.lineTo(s * .95, s * .2); g.lineTo(s * .6, s * .06); g.quadraticCurveTo(s * .2, s, -s, s); g.closePath(); },
};
function mark(g, kind, x, y, s, fill, tilt = 0, edge = Ink) { g.save(); g.translate(x, y); g.rotate(tilt); marks[kind](g, s); g.lineJoin = 'round'; g.strokeStyle = edge; g.lineWidth = s * .3; g.stroke(); g.fillStyle = fill; g.fill(); g.restore(); }

/** What a spot gets when somebody makes it theirs: a splash in their colour with their mark in it. */
function splat(p) {
  const [c, g] = canvas(512, 512); g.translate(256, 256);
  mist(g, 0, 0, 240, Players[p], 2600, .8);
  g.fillStyle = Players[p]; g.beginPath();
  const n = 26, P = Array.from({ length: n }, (_, i) => { const a = i / n * 6.283, r = i % 2 ? rnd(128, 150) : rnd(150, 222); return [Math.cos(a) * r, Math.sin(a) * r]; });
  P.forEach((q, i) => { const m = P[(i + 1) % n]; g.quadraticCurveTo(q[0], q[1], (q[0] + m[0]) / 2, (q[1] + m[1]) / 2); }); g.closePath(); g.fill();
  for (let i = 0; i < 40; i++) { const a = rnd(0, 6.283), r = rnd(170, 245); g.beginPath(); g.arc(Math.cos(a) * r, Math.sin(a) * r, rnd(2, 11), 0, 7); g.fill(); }
  g.globalAlpha = .55; g.fillStyle = Light[p]; g.beginPath(); g.ellipse(-30, -50, 95, 60, -.5, 0, 7); g.fill(); g.globalAlpha = 1;
  mark(g, p ? 'bolt' : 'crown', 0, 0, 84, '#fff', -.12);
  return c;
}
function dab() { const [c, g] = canvas(64, 64); g.fillStyle = '#fff'; for (let i = 0; i < 900; i++) { const a = rnd(0, 6.283), r = 31 * Math.pow(rnd(), .6); g.globalAlpha = .75 * (1 - r / 34); g.fillRect(32 + Math.cos(a) * r, 32 + Math.sin(a) * r, 2, 2); } return c; }

const Fresh = [['#ffe14a', '#ff8a1f'], ['#c6ff4d', '#17b26a'], ['#ffb3f0', '#c13cff'], ['#fff', '#b7a6ff', '#4a1f8a'], ['#ffd23f', '#e0439b', '#3b1466']];
/** The floor of the park from above. m(x, z) says where a spot of it is on the canvas. */
function floor(WX, WZ, Park) {
  const w = 3072, k = w / (2 * WX), h = Math.round(2 * WZ * k), [c, g] = canvas(w, h), X = x => (x + WX) * k, Y = z => (WZ - z) * k;
  g.fillStyle = '#cdc6d3'; g.fillRect(0, 0, w, h);
  for (let i = 0; i < 26000; i++) { g.fillStyle = rnd() < .5 ? '#bdb5c6' : '#dcd6e0'; g.fillRect(rnd(0, w), rnd(0, h), rnd(1, 4), rnd(1, 4)); }
  g.strokeStyle = '#aca3b8'; g.lineWidth = 3; // slabs
  for (let x = -24; x <= 24; x += 8) { g.beginPath(); g.moveTo(X(x), Y(17)); g.lineTo(X(x), Y(-17)); g.stroke(); }
  for (let z = -16; z <= 16; z += 8) { g.beginPath(); g.moveTo(X(-26), Y(z)); g.lineTo(X(26), Y(z)); g.stroke(); }
  // The wall all round: colour fields first
  const ring = (o, colour) => { const r = (Park.Corner - o) * k, x = Park.HalfX - o, z = Park.HalfZ - o; g.fillStyle = colour; g.beginPath(); g.roundRect(X(-x), Y(z), 2 * x * k, 2 * z * k, Math.max(0, r)); g.rect(w, 0, -w, h); g.fill('evenodd'); };
  ring(Park.Wall.long - .4, '#7a4bd1'); ring(Park.Wall.long - 1.3, '#4d2499');
  for (let i = 0; i < 90; i++) { const a = rnd(0, 6.283), x = Math.cos(a) * 28.5, z = Math.sin(a) * 19.5; mist(g, X(x), Y(z), rnd(40, 110), pick(['#ff9ae8', '#ffe14a', '#9d6bff', '#c6ff4d']), 160, .5); }
  // Ramps
  const rect = (x, z, a, b, colour) => { g.fillStyle = colour; g.fillRect(X(x - a), Y(z + b), 2 * a * k, 2 * b * k); };
  const bx = Park.BoxHalf + Park.BoxRamp.long; rect(0, 0, bx, 6, '#ffb52e'); rect(0, 0, Park.BoxHalf, Park.BoxWide, '#fff0c2');
  const sx = Park.SpineRamp.long; rect(Park.SpineX - sx / 2, 0, sx / 2 + .2, 8.9, '#27c78a'); rect(Park.SpineX + sx / 2, 0, sx / 2 + .2, 8.9, '#c6ff4d');
  const pr = Park.PyrHalf + Park.PyrRamp.long; rect(Park.PyrX, 0, pr, pr, '#ff8fd8');
  g.fillStyle = '#e0439b'; for (const s of [-1, 1]) { g.beginPath(); g.moveTo(X(Park.PyrX), Y(0)); g.lineTo(X(Park.PyrX - pr), Y(s * pr)); g.lineTo(X(Park.PyrX + pr), Y(s * pr)); g.fill(); }
  rect(Park.PyrX, 0, Park.PyrHalf, Park.PyrHalf, '#fff');
  for (const [x, z] of Park.Rolls) { rect(x, z, Park.RollHalf + Park.RollRamp.long, 3.4, '#9d6bff'); rect(x, z, Park.RollHalf, 3.4, '#ffe14a'); }
  // What's written on it. Turned so that it can be read when riding at it
  const put = (f, x, z, turn) => { g.save(); g.translate(X(x), Y(z)); g.rotate(turn); f(); g.restore(); }, u = k;
  const wz = Park.HalfZ - 2.05, wx = Park.HalfX - 2.05, H = Math.PI / 2;
  [['ROLLIN', -10.5, Fresh[0]], ['OLLIE', 10.5, Fresh[1]]].forEach(([t, x, f]) => put(() => piece(g, t, 0, 0, u * 2.3, f, 0, 0), x, wz, 0));
  [['FLICK', 10.5, Fresh[2]], ['GRIPTAPE', -10, Fresh[0]]].forEach(([t, x, f]) => put(() => piece(g, t, 0, 0, u * 2.2, f, 0, 0), x, -wz, 2 * H));
  put(() => piece(g, 'TWO UP', 0, 0, u * 2.3, Fresh[1], 0, 0), wx, 0, H);
  put(() => piece(g, 'SKRRT', 0, 0, u * 2.4, Fresh[4], 0, 0), -wx, 0, -H);
  put(() => piece(g, 'DECK', 0, 0, u * 1.7, ['#c13cff', '#6b1fd1', Ink, '#fff'], 0, 0), 0, 0, 0);
  put(() => piece(g, 'POP', 0, 0, u * 1.5, Fresh[1], 0, 0), -4.6, 0, H); put(() => piece(g, 'POP', 0, 0, u * 1.5, Fresh[1], 0, 0), 4.6, 0, -H);
  put(() => piece(g, 'SPINE', 0, 0, u * 2.1, Fresh[0], 0, 0), Park.SpineX - 1.9, 0, H); put(() => piece(g, 'BONES', 0, 0, u * 2.1, Fresh[2], 0, 0), Park.SpineX + 1.9, 0, -H);
  put(() => mark(g, 'star', 0, 0, u * 1.05, '#ffe14a', .2), Park.PyrX, 0, 0);
  for (const [i, t] of ['YO', 'UP', 'GO', 'HA'].entries()) put(() => tag(g, t, 0, -u * 2.6, u * 1.7, '#fff'), Park.PyrX, 0, i * H);
  for (const [x, z] of Park.Rolls) { put(() => mark(g, 'arrow', 0, 0, u * .8, '#fff'), x - 1.6, z, H); put(() => mark(g, 'arrow', 0, 0, u * .8, '#fff'), x + 1.6, z, -H); }
  // Loose tags on the concrete
  for (const [t, x, z, s, a] of [['send it', -10.4, 9, 1.5, .15], ['nose', 9.8, -5.6, 1.5, -.4], ['heel + toe', 3, 9.2, 1.4, -.08], ['wax me', -5, -8.6, 1.3, .1], ['tiny legs', 10.4, 7.4, 1.4, .3], ['pinky out', -12, -13.4, 1.3, -.1], ['lil park', 14.5, 13.2, 1.3, 0]]) put(() => tag(g, t, 0, 0, u * s, pick(['#4d2499', '#17101f', '#e0439b', '#0f8f5a'])), x, z, a);
  for (const [m, x, z, s] of [['star', -9.6, -3, .7], ['arrow', 9.6, 2.7, .8], ['star', 0, 13.8, .6], ['crown', 0, -14, .6]]) put(() => mark(g, m, 0, 0, u * s, pick(['#ffe14a', '#c6ff4d', '#ffb3f0'])), x, z, rnd(-.5, .5));
  return c;
}
/** The walls of the alley behind the park. */
function wall(words, i) {
  const w = 2048, h = 560, [c, g] = canvas(w, h), base = ['#8a4fa3', '#a5568c', '#7650b0', '#b0616f'][i];
  g.fillStyle = base; g.fillRect(0, 0, w, h);
  for (let y = 0; y < h; y += 14) for (let x = (y / 14 % 2) * 17 - 34; x < w; x += 34) { g.fillStyle = `rgba(${rnd() < .5 ? '20,5,40' : '255,220,200'},${rnd(.02, .13)})`; g.fillRect(x + 1, y + 1, 32, 12); }
  g.fillStyle = '#2b1440'; g.fillRect(0, 0, w, 16);
  for (let k = 0; k < 14; k++) tag(g, pick(['ROACH', 'zip', 'MILO', 'kee', 'DUSTY', 'owl', 'NERVE', 'sho']), rnd(60, w - 60), rnd(60, h - 60), rnd(40, 80), pick(['#ffffff99', '#17101fbb', '#ffe14a99', '#c6ff4d99']), rnd(-.2, .2));
  words.forEach((t, k) => piece(g, t, w * (k + .5) / words.length, h * rnd(.44, .56), t.length > 5 ? 190 : 235, Fresh[(i * 2 + k) % Fresh.length], rnd(-.05, .05), 9));
  for (let k = 0; k < 5; k++) mark(g, pick(['crown', 'star', 'arrow']), w * (k + .02) / 4, rnd(70, 150), 42, '#fff', rnd(-.4, .4));
  return c;
}
/** The underside of a board: what you see when it flips. */
function deck(p) {
  const [c, g] = canvas(256, 900);
  const f = g.createLinearGradient(0, 0, 0, 900); f.addColorStop(0, Light[p]); f.addColorStop(1, Players[p]); g.fillStyle = f; g.fillRect(0, 0, 256, 900);
  g.save(); g.translate(128, 450); g.rotate(-Math.PI / 2); piece(g, p ? 'ZAP' : 'KING', 0, 0, 190, ['#fff', '#ffe14a', Ink, Deep[p]], 0, 0); g.restore();
  mark(g, p ? 'bolt' : 'crown', 128, 110, 60, '#fff'); mark(g, p ? 'bolt' : 'crown', 128, 800, 60, '#fff', 3.14);
  return c;
}
function can(colour, word) {
  const [c, g] = canvas(512, 512); g.fillStyle = '#fff'; g.fillRect(0, 0, 512, 512); g.fillStyle = colour; g.fillRect(0, 120, 512, 330);
  g.fillStyle = Ink; g.fillRect(0, 112, 512, 12); g.fillRect(0, 446, 512, 12);
  for (const x of [128, 384]) piece(g, word, x, 280, 66, ['#fff', '#ffe14a', Ink, '#fff'], -.1, 3);
  return c;
}
return { Ink, Players, Light, Deep, piece, tag, mark, splat, dab, floor, wall, deck, can, canvas, mist, rnd, pick, Fresh };
})();
