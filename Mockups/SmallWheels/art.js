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
const Cloth = ['#ff9ec4', '#ffe08a', '#a98bff', '#8fe3b0', '#fff3dc', '#ffb067'];
/** Patchwork, each patch k pixels wide. */
function quilt(g, x, y, w, h, k) {
  for (let i = 0; i * k < w; i++) for (let j = 0; j * k < h; j++) {
    const c = Cloth[(i * 2 + j * 3) % 6], d = Cloth[(i * 2 + j * 3 + 2) % 6], X = x + i * k, Y = y + j * k; g.fillStyle = c; g.fillRect(X, Y, k, k); g.fillStyle = d;
    if ((i + j) % 3 === 0) for (let n = 0; n < 9; n++) { g.beginPath(); g.arc(X + (n % 3 + .5) * k / 3, Y + (Math.floor(n / 3) + .5) * k / 3, k * .06, 0, 7); g.fill(); }
    else if ((i + j) % 3 === 1) for (let n = 0; n < 3; n++) g.fillRect(X, Y + (n + .3) * k / 3, k, k * .1);
    else { g.save(); g.translate(X + k / 2, Y + k / 2); marks.star(g, k * .3); g.fill(); g.restore(); }
    g.strokeStyle = '#fff'; g.lineWidth = k * .03; g.setLineDash([k * .09, k * .07]); g.strokeRect(X + k * .05, Y + k * .05, k * .9, k * .9); g.setLineDash([]); g.strokeStyle = '#17101f44'; g.strokeRect(X, Y, k, k);
  }
}
function planks(g, w, h, k) {
  for (let y = 0, j = 0; y < h; y += k, j++) for (let x = -(j * 397 % 900); x < w; x += 900) {
    g.fillStyle = pick(['#e3b880', '#dbab70', '#e9c391', '#d9a566']); g.fillRect(x, y, 900, k); g.strokeStyle = '#a8733f'; g.lineWidth = 3; g.strokeRect(x, y, 900, k);
    g.strokeStyle = '#c08d5455'; for (let n = 0; n < 5; n++) { const v = y + rnd(.15, .85) * k; g.beginPath(); g.moveTo(x + rnd(0, 200), v); g.quadraticCurveTo(x + 450, v + rnd(-.2, .2) * k, x + rnd(600, 880), v); g.stroke(); }
  }
}
/** A page of a comic: panels, dots, balloons. */
function comic(g, x, y, w, h) {
  g.fillStyle = '#fffaf0'; g.fillRect(x, y, w, h);
  const rows = 3, m = w * .04;
  for (let r = 0; r < rows; r++) { const split = rnd(.35, .65), H = h / rows; [[0, split], [split, 1]].forEach(([a, b]) => {
    const X = x + m + a * (w - m), Y = y + m + r * (H - m / 3), W = (b - a) * (w - m) - m, K = H - m * 1.3; g.save(); g.beginPath(); g.rect(X, Y, W, K); g.clip(); g.fillStyle = pick(['#ffe14a', '#ff9ae8', '#8fe3b0', '#ffb067', '#b7a6ff']); g.fillRect(X, Y, W, K);
    g.fillStyle = '#ffffff88'; for (let v = 0; v < K; v += 11) for (let u = 0; u < W; u += 11) { g.beginPath(); g.arc(X + u, Y + v, 3, 0, 7); g.fill(); }
    if (rnd() < .5) mark(g, pick(['star', 'bolt', 'crown']), X + W / 2, Y + K / 2, Math.min(W, K) * .28, '#fff', rnd(-.3, .3)); else piece(g, pick(['POW', 'ZIP', 'BAM', 'YO']), X + W / 2, Y + K / 2, Math.min(W * .36, K * .6), ['#fff', '#ffe14a', Ink, '#fff'], rnd(-.15, .15), 0);
    g.restore(); g.strokeStyle = Ink; g.lineWidth = 5; g.strokeRect(X, Y, W, K); }); }
  g.strokeStyle = Ink; g.lineWidth = 7; g.strokeRect(x, y, w, h);
}
/** The top of one thing on the course, from above, with what lies on it. */
function top(t, Park) {
  const [x0, x1, z0, z1] = t.at, W = x1 - x0, D = z1 - z0, k = Math.min(64, 2048 / Math.max(W, D)), w = Math.round(W * k), h = Math.round(D * k), [c, g] = canvas(w, h), X = x => (x - x0) * k, Y = z => (z1 - z) * k, u = k, H = Math.PI / 2, L = (a) => a * k / 55;
  const put = (f, x, z, turn = 0) => { g.save(); g.translate(X(x), Y(z)); g.rotate(turn); f(); g.restore(); }, box = (a, b, c1, d, colour, edge = 0) => { g.fillStyle = colour; g.fillRect(X(a), Y(d), (b - a) * k, (d - c1) * k); if (edge) { g.strokeStyle = Ink; g.lineWidth = L(edge); g.strokeRect(X(a), Y(d), (b - a) * k, (d - c1) * k); } };
  const line = (pts, colour, wide, shut) => { g.strokeStyle = colour; g.lineWidth = wide; g.lineCap = g.lineJoin = 'round'; g.beginPath(); pts.forEach(([x, z]) => g.lineTo(X(x), Y(z))); if (shut) g.closePath(); g.stroke(); };
  const wood = (base, grain) => { g.fillStyle = base; g.fillRect(0, 0, w, h); g.strokeStyle = grain; g.lineWidth = L(4); for (let i = 0; i < 26; i++) { const p = rnd(0, W > D ? h : w), q = rnd(-.6, .6) * k; g.beginPath(); if (W > D) { g.moveTo(0, p); g.bezierCurveTo(w * .3, p + q, w * .6, p - q, w, p + q); } else { g.moveTo(p, 0); g.bezierCurveTo(p + q, h * .3, p - q, h * .6, p + q, h); } g.stroke(); } };
  const scrawl = (list) => { for (const [q, x, z, s, r, colour] of list) put(() => tag(g, q, 0, 0, u * s, colour || '#4d2499'), x, z, r); }, bug = (m, x, z, s, colour) => put(() => mark(g, m, 0, 0, u * s, colour), x, z, rnd(-.4, .4));
  /** A thick book that kicks up towards the turn. */
  const wedge = (x, z, turn, wide, long, colour, word, f) => put(() => { const a = wide * 2 * k, b = long * k; g.fillStyle = '#fff3dc'; g.fillRect(-a / 2 - .8 * k, 0, a + 1.6 * k, b); g.strokeStyle = '#b99f7a'; g.lineWidth = L(4); for (let i = 0; i < 6; i++) for (const s of [-1, 1]) { g.beginPath(); g.moveTo(s * (a / 2 + i * .13 * k), 0); g.lineTo(s * (a / 2 + i * .13 * k), b); g.stroke(); } g.fillStyle = colour; g.fillRect(-a / 2, 0, a, b); g.strokeStyle = Ink; g.lineWidth = L(8); g.strokeRect(-a / 2, 0, a, b); g.strokeStyle = '#ffe14a'; g.strokeRect(-a / 2 + .25 * k, .25 * k, a - .5 * k, b - .5 * k); piece(g, word, 0, b * .55, u * Math.min(1.25, wide * 2.1 / word.length), f, 0, 0); g.fillStyle = '#ffe14a'; g.fillRect(-a / 2, 0, a, .16 * k); }, x, z, turn);
  const bent = (x, z, wide, turn) => put(() => { const a = Park.Roll.long + .5, b = wide + .9; g.fillStyle = '#fff3dc'; g.fillRect(-b * k, -a * k, 2 * b * k, 2 * a * k); for (const s of [0, 1]) { g.save(); if (s) g.rotate(Math.PI); comic(g, -wide * k, 0, 2 * wide * k, a * k); g.restore(); } g.strokeStyle = Ink; g.lineWidth = L(7); g.strokeRect(-b * k, -a * k, 2 * b * k, 2 * a * k); }, x, z, turn);
  const check = (x, z, wide, turn) => put(() => { const q = .55 * k; for (let i = -Math.floor(wide / .55); i < wide / .55; i++) for (let j = 0; j < 3; j++) { g.fillStyle = (i + j) % 2 ? '#fff' : Ink; g.fillRect(i * q, (j - 1.5) * q, q, q); } }, x, z, turn);
  ({
    case() { wood('#c98a4b', '#a86a30'); check(-47, -32.6, 5, 0); put(() => piece(g, 'GO', 0, 0, u * 2, Fresh[1], 0, 0), -47, -29.4); bent(-47, -22, 2.4, 0); wedge(-47, -8, 0, 3, Park.Kick.long, '#0f8f5a', 'WORDS', Fresh[0]); scrawl([['dust', -50, -16, 1.1, .2], ['up here', -44, -27.4, .9, -.1, '#fff']]); },
    book1() { shelfTop(['#e0439b', '#ffd23f', '#17b26a', '#7a4bd1']); }, book2() { shelfTop(['#ff8a1f', '#fff3dc', '#c13cff', '#17b26a']); }, book3() { shelfTop(['#ffd23f', '#7a4bd1', '#ff9ec4', '#ff8a1f']); },
    dresser() { wood('#fff3dc', '#e2c79b'); g.fillStyle = '#7a4bd1'; g.beginPath(); g.roundRect(X(-52.5), Y(38.5), 17 * k, 17.5 * k, k); g.fill(); g.strokeStyle = '#ffe08a'; g.lineWidth = L(16); g.setLineDash([.5 * k, .3 * k]); g.stroke(); g.setLineDash([]); bug('star', -50, 35.6, .9, '#ffe14a'); bug('crown', -37.6, 22.8, .8, '#ff9ec4'); scrawl([['mind the gap', -44.8, 24, 1.1, .1, '#fff'], ['broom = brave', -42.6, 37.1, 1, 0, '#c6ff4d']]); },
    ruler() { g.fillStyle = '#ffe14a'; g.fillRect(0, 0, w, h); for (let i = 0; i < 71; i++) line([[x0 + i * .2, z1], [x0 + i * .2, z1 - (i % 10 ? i % 5 ? .4 : .65 : 1)]], Ink, L(i % 10 ? 4 : 8)); for (let i = 1; i < 7; i++) put(() => { g.fillStyle = Ink; g.font = `${u}px Chango`; g.textAlign = 'center'; g.fillText(i * 5, 0, 0); }, x0 + i * 2, 29.2); },
    shelf() { wood('#e9b06d', '#c98a4b'); bent(-10, 31, 3, H); wedge(6, 31, H, 3.4, Park.Kick.long, '#e0439b', 'ATLAS', Fresh[1]); scrawl([['bed below', -3.6, 27.2, 1.2, 0], ['zzz', -16, 35.6, 1.4, .2, '#fff']]); bug('star', -3, 35.6, .8, '#c6ff4d'); },
    bed() { quilt(g, 0, 0, w, h, 3 * k); const pr = 1.4 + Park.Pillow.long; g.save(); g.beginPath(); for (let i = 0; i < 80; i++) { const q = i / 80 * 6.2832, r = Math.pow(Math.abs(Math.cos(q)) ** 5 + Math.abs(Math.sin(q)) ** 5, -.2) * pr; g.lineTo(X(35 + Math.cos(q) * r), Y(30 + Math.sin(q) * r)); } g.closePath(); g.fillStyle = '#fff'; g.fill(); g.clip(); g.fillStyle = '#ffc4dc'; for (let i = -4; i < 5; i++) g.fillRect(X(35 + i * 1.6), 0, .8 * k, h); g.restore(); g.strokeStyle = '#ff5fa2'; g.lineWidth = L(18); g.stroke(); g.strokeStyle = Ink; g.lineWidth = L(6); g.stroke(); put(() => mark(g, 'star', 0, 0, u, '#ffe14a', .2), 35, 30); },
    board() { g.fillStyle = '#ffb067'; g.fillRect(0, 0, w, h); box(x0 + .3, x1 - .3, z0, z1, '#2b2333'); g.fillStyle = '#ffffff30'; for (let i = 0; i < 3000; i++) g.fillRect(rnd(0, w), rnd(0, h), 3, 3); put(() => piece(g, 'BIG BRO', 0, 0, u * 1.25, Fresh[0], 0, 0), 45.5, 12, H); for (const z of [8.8, 15.2]) for (const x of [44.8, 46.2]) put(() => { g.fillStyle = '#d9d5e6'; g.beginPath(); g.arc(0, 0, .15 * k, 0, 7); g.fill(); }, x, z); },
    desk() { wood('#dba063', '#bb7d42'); box(35, 53, -28.5, -16.5, '#17b28f', 7); g.strokeStyle = '#ffffff66'; g.lineWidth = L(3); for (let i = 1; i < 18; i++) { g.beginPath(); g.moveTo(X(35 + i), Y(-16.5)); g.lineTo(X(35 + i), Y(-28.5)); g.stroke(); } for (let i = 1; i < 12; i++) { g.beginPath(); g.moveTo(X(35), Y(-28.5 + i)); g.lineTo(X(53), Y(-28.5 + i)); g.stroke(); }
      const R = 5.1, o = .35 + Park.Dough.long, ring = (a, b, q, wob = 0) => { g.fillStyle = q; g.beginPath(); for (const [r, s] of [[b, 1], [a, -1]]) for (let i = 0; i <= 120; i++) { const v = s * i / 120 * 6.2832, e = r + wob * s * Math.sin(v * 9) * (.6 + .4 * Math.sin(v * 4)); g[i ? 'lineTo' : 'moveTo'](X(43.5 + Math.cos(v) * e), Y(-5 + Math.sin(v) * e)); } g.fill(); g.strokeStyle = Ink; g.lineWidth = L(7); g.stroke(); };
      ring(Math.max(.2, R - o), R + o, '#e0a35a'); ring(R - 2.6, R + 2.8, '#ff8fd0', .32); for (let i = 0; i < 120; i++) { const v = rnd(0, 6.283), r = R + rnd(-2, 2.2), q = rnd(0, 3.14), a = 43.5 + Math.cos(v) * r, b = -5 + Math.sin(v) * r, seg = [[a, b], [a + Math.cos(q) * .42, b + Math.sin(q) * .42]]; line(seg, Ink, L(19)); line(seg, pick(['#ffe14a', '#c6ff4d', '#fff', '#7a4bd1', '#ff8a1f']), L(11)); }
      put(() => { const a = 8.8 * k, b = Park.Kick.long * k; g.fillStyle = '#b9b3cc'; g.fillRect(-a / 2 - .8 * k, 0, a + 1.6 * k, b); g.strokeStyle = Ink; g.lineWidth = L(8); g.strokeRect(-a / 2, 0, a, b); for (let i = 0; i < 12; i++) for (let j = 0; j < 4; j++) { g.fillStyle = (i * 7 + j * 3) % 11 ? '#2b2333' : pick(['#ff8a1f', '#c6ff4d', '#e0439b']); g.beginPath(); g.roundRect(-a / 2 + (.35 + i * .68) * k, (.3 + j * .6) * k, .56 * k, .48 * k, .1 * k); g.fill(); } g.fillStyle = '#8d86a3'; g.fillRect(-1.2 * k, b - .75 * k, 2.4 * k, .6 * k); }, 33, -31, -H);
      for (const [q, x, z, r] of [['homework', 51, 4.6, .1], ['tmrw', 36, 4, -.2], ['??', 51.5, -36, .2]]) put(() => { g.fillStyle = pick(['#ffe14a', '#ff9ec4', '#c6ff4d']); g.fillRect(-1.5 * k, -1.5 * k, 3 * k, 3 * k); g.strokeStyle = Ink; g.lineWidth = L(5); g.strokeRect(-1.5 * k, -1.5 * k, 3 * k, 3 * k); tag(g, q, 0, 0, u * (q.length > 5 ? .65 : 1), Ink); }, x, z, r); },
    cereal() { const q = cereal(); g.save(); g.translate(w / 2, h / 2); g.rotate(-H); g.drawImage(q, -h / 2, -w / 2, h, w); g.restore(); },
    track() { g.fillStyle = '#ff7a1f'; g.fillRect(0, 0, w, h); for (const z of [.35, 2.2, 4.05]) line([[x0, z0 + z], [x1, z0 + z]], z === 2.2 ? '#ffb067' : '#a8400a', L(z === 2.2 ? 14 : 18)); for (let x = x0 + 4; x < x1; x += 8.67) box(x, x + .7, z0 + .6, z1 - .6, '#4d2499', 5); },
    shoebox() { g.fillStyle = '#ff9ec4'; g.fillRect(0, 0, w, h); g.strokeStyle = '#fff'; g.lineWidth = L(26); g.strokeRect(.6 * k, .6 * k, w - 1.2 * k, h - 1.2 * k); put(() => piece(g, 'KICKS', 0, 0, u * 2.2, Fresh[4], -.08, 0), -30.5, -34.4); wedge(-30.5, -15, 0, 3.4, Park.Kick.long, '#17b26a', 'LEVEL 9', Fresh[0]); scrawl([['size tiny', -34.6, -23, 1.1, 1.3]]); },
    airbed() { for (let z = z0, i = 0; z < z1; z += 2, i++) { const f = g.createLinearGradient(0, Y(z + 2), 0, Y(z)), [c1, c2] = i % 2 ? ['#6fe0c8', '#2fae98'] : ['#fff6d8', '#e2c98e']; f.addColorStop(0, c2); f.addColorStop(.25, c1); f.addColorStop(.7, c1); f.addColorStop(1, c2); g.fillStyle = f; g.fillRect(0, Y(z + 2), w, 2 * k + 1); line([[x0, z], [x1, z]], '#17101f77', L(5)); }
      const T = Park.TowelLine, q = .35 + Park.Towel.long; line(T, Ink, (2 * q + .3) * k); line(T, '#ff9ec4', 2 * q * k); line(T, '#fff', 1.7 * q * k); line(T, '#ff9ec4', 1.45 * q * k); line(T, '#ffe14a', .5 * q * k); line(T, '#c13cff', .34 * q * k); for (let i = 1; i < T.length; i += 3) for (const s of [-1, 1]) bug(i % 2 ? 'star' : 'bolt', T[i][0] + s * 1.5, T[i][1], .4, i % 2 ? '#c6ff4d' : '#ffb067');
      put(() => piece(g, 'NAP TIME', 0, 0, u * 1.7, Fresh[2], 0, 0), -29.5, 14.6); scrawl([['boing', -26, -7, 1.3, .2]]); },
    atlas() { g.fillStyle = '#8fd6ff'; g.fillRect(0, 0, w, h); g.fillStyle = '#6ecb7a'; for (const [x, z, r] of [[-12, 10.6, 1.7], [-10.6, 6, 1.9], [-6.6, 9.6, 2], [-6, 5, 1.2]]) { g.beginPath(); for (let i = 0; i < 12; i++) { const q = i / 12 * 6.283, e = r * rnd(.7, 1.15); g.lineTo(X(x + Math.cos(q) * e), Y(z + Math.sin(q) * e)); } g.closePath(); g.fill(); g.strokeStyle = Ink; g.lineWidth = L(5); g.stroke(); } g.setLineDash([.4 * k, .3 * k]); line([[-13.6, 8.5], [-9, 9.2], [-4, 8.5]], '#c22b83', L(14)); g.setLineDash([]); put(() => { g.fillStyle = '#17101f33'; g.fillRect(-.2 * k, -h, .4 * k, 2 * h); }, -9, 8.5); },
    rug() { ['#4d2499', '#7a4bd1', '#ff9ec4', '#f7d27c', '#ecd3ad'].forEach((q, i) => box(x0 + i * .8, x1 - i * .8, z0 + i * .8, z1 - i * .8, q)); g.fillStyle = '#ffffff50'; for (let i = 0; i < 9000; i++) g.fillRect(rnd(0, w), rnd(0, h), 3, 6);
      put(() => { const a = 8 * k, b = new Array(1).fill(1.4 / (1 - Math.cos(38 * Math.PI / 180)) * Math.sin(38 * Math.PI / 180) * k)[0]; g.fillStyle = '#b9854b'; g.fillRect(-a / 2 - k, 0, a + 2 * k, b); g.fillStyle = '#fff3dc'; g.fillRect(-a / 2, 0, a, b); g.strokeStyle = Ink; g.lineWidth = L(8); g.strokeRect(-a / 2, 0, a, b); piece(g, 'PIZZA', 0, b * .5, u * 1.6, Fresh[1], 0, 0); }, 8, 8.5, H);
      check(22, 0, 13, H); put(() => piece(g, 'HOME', 0, 0, u * 2.4, Fresh[0], 0, 0), 26, 4, H); put(() => piece(g, 'FRESH', 0, 0, u * 3, Fresh[4], 0, 0), 9, -5, 0); bug('star', 0, -4, 1, '#c6ff4d'); bug('crown', 18, -10, 1, '#ffe14a'); },
  })[t.id]();
  function shelfTop(q) { const n = 6; for (let i = 0; i < n; i++) { const a = x0 + W * i / n, b = a + W / n; box(a, b, z0, z1, q[i % q.length], 7); box(a + .22, b - .22, z0 + .22, z1, '#fff3dc', 4); for (let x = a + .35; x < b - .25; x += .12) line([[x, z0 + .3], [x, z1]], '#cdb48a', L(3)); } }
  // Which way
  for (let d = 5; d < Park.Long - 14; d += 5) { const p = Park.way(d), q = Park.way(d + .5); if (Park.top(p.x, p.z) !== t || t.id === 'track' || t.on.some(f => f.h(p.x, p.z) > .02)) continue; put(() => { g.beginPath(); for (const [x, y] of [[-.75, .35], [0, -.4], [.75, .35], [.75, .8], [0, .05], [-.75, .8]]) g.lineTo(x * k, y * k); g.closePath(); g.strokeStyle = Ink; g.lineWidth = L(10); g.stroke(); g.fillStyle = '#fff'; g.fill(); }, p.x, p.z, Math.atan2(q.x - p.x, q.z - p.z)); }
  g.strokeStyle = Ink; g.lineWidth = L(12); g.strokeRect(0, 0, w, h);
  return c;
}
/** The front of a bookcase, 16 across and 24 high. */
function shelves() {
  const [c, g] = canvas(1024, 1024), kx = 64, ky = 1024 / 24; g.fillStyle = '#7a4a22'; g.fillRect(0, 0, 1024, 1024);
  for (let r = 0; r < 3; r++) { const foot = 1024 - r * 7.8 * ky - 26; for (let x = 24; x < 990;) { const w = rnd(34, 74), h = rnd(4.6, 6.6) * ky; if (rnd() < .12) { mark(g, pick(['star', 'crown']), x + 44, foot - 56, 44, '#ffe14a'); x += 100; continue; } g.fillStyle = pick([...Cloth, '#17b26a', '#c13cff', '#ff8a1f']); g.fillRect(x, foot - h, w, h); g.strokeStyle = Ink; g.lineWidth = 5; g.strokeRect(x, foot - h, w, h); g.fillStyle = '#ffffffaa'; g.fillRect(x + 3, foot - h + 26, w - 6, 9); x += w; } g.fillStyle = '#c98a4b'; g.fillRect(0, foot, 1024, 26); g.strokeRect(-9, foot, 1050, 26); }
  g.fillStyle = '#c98a4b'; g.fillRect(0, 0, 24, 1024); return c;
}
/** Drawers, 16 high. */
function drawers() {
  const [c, g] = canvas(1024, 768); g.fillStyle = '#fff3dc'; g.fillRect(0, 0, 1024, 768); g.lineWidth = 7; g.strokeStyle = Ink; for (let r = 0; r < 3; r++) { g.fillStyle = Cloth[r]; g.fillRect(36, 30 + r * 236, 952, 210); g.strokeRect(36, 30 + r * 236, 952, 210); for (const x of [270, 754]) { g.fillStyle = '#ffd23f'; g.beginPath(); g.arc(x, 135 + r * 236, 24, 0, 7); g.fill(); g.stroke(); } } tag(g, 'socks', 512, 135, 120, '#fff'); tag(g, 'mystery', 512, 371, 120, '#fff'); return c;
}
/** The walls of the bedroom. 0 is behind the bed, 1 by the records, 2 has the window, 3 the door. */
function wall(words, i) {
  const w = 2048, h = 820, [c, g] = canvas(w, h), [base, stripe] = [['#5fc9b0', '#6fd6bd'], ['#f2a65e', '#f7b473'], ['#b58be0', '#c19be8'], ['#e98aa8', '#f09bb6']][i];
  g.fillStyle = base; g.fillRect(0, 0, w, h); g.fillStyle = stripe; for (let x = 0; x < w; x += 90) g.fillRect(x, 0, 45, h);
  for (let k = 0; k < 9; k++) tag(g, pick(['ROACH', 'zip', 'MILO', 'kee', 'DUSTY', 'owl', 'NERVE', 'sho']), rnd(60, w - 60), rnd(120, h - 200), rnd(40, 80), pick(['#ffffffbb', '#17101f99', '#4d249999']), rnd(-.2, .2));
  const poster = (x, y, pw, ph, q, m, t) => { g.save(); g.translate(x, y); g.rotate(rnd(-.05, .05)); g.fillStyle = q; g.fillRect(-pw / 2, -ph / 2, pw, ph); g.strokeStyle = Ink; g.lineWidth = 7; g.strokeRect(-pw / 2, -ph / 2, pw, ph); mark(g, m, 0, -ph * .12, pw * .27, '#fff'); tag(g, t, 0, ph * .34, pw * .24, Ink); g.fillStyle = '#ffffffcc'; g.fillRect(-28, -ph / 2 - 12, 56, 24); g.restore(); };
  if (i === 2) { // evening outside
    const [x, y, W, K] = [700, 60, 650, 470], f = g.createLinearGradient(0, y, 0, y + K); f.addColorStop(0, '#ff7a3c'); f.addColorStop(1, '#ffd95a'); g.fillStyle = f; g.fillRect(x, y, W, K); g.fillStyle = '#ffe98a'; for (let v = 0; v < K; v += 14) for (let q = v / 14 % 2 * 7; q < W; q += 14) { g.beginPath(); g.arc(x + q, y + v, 6 * v / K, 0, 7); g.fill(); }
    g.fillStyle = '#c9508a'; for (let q = 0; q < W; q += 65) { const t = rnd(60, 220); g.fillRect(x + q, y + K - t, 65, t); } g.strokeStyle = '#fff'; g.lineWidth = 26; g.strokeRect(x, y, W, K); g.lineWidth = 14; g.beginPath(); g.moveTo(x + W / 2, y); g.lineTo(x + W / 2, y + K); g.moveTo(x, y + K / 2); g.lineTo(x + W, y + K / 2); g.stroke(); g.strokeStyle = Ink; g.lineWidth = 6; g.strokeRect(x - 14, y - 14, W + 28, K + 28); g.fillStyle = '#fff'; g.fillRect(x - 40, y + K + 10, W + 80, 30); g.strokeRect(x - 40, y + K + 10, W + 80, 30);
  }
  if (i === 3) { g.fillStyle = '#fff3dc'; g.fillRect(1500, 40, 400, h); g.strokeStyle = Ink; g.lineWidth = 8; g.strokeRect(1500, 40, 400, h); for (const y of [90, 430]) g.strokeRect(1550, y, 300, y < 100 ? 290 : 330); g.fillStyle = '#ffd23f'; g.beginPath(); g.arc(1535, 410, 20, 0, 7); g.fill(); g.stroke(); tag(g, 'KEEP OUT', 1700, 230, 78, '#c22b83', -.15); }
  words.forEach(([t, x, y, size], n) => piece(g, t, x, y, size, Fresh[(i * 2 + n) % Fresh.length], rnd(-.05, .05), 7));
  if (i !== 2) poster(i === 3 ? 1290 : 250, 210, 210, 280, pick(Cloth), pick(['star', 'bolt', 'crown']), pick(['zine', 'tour', 'gnar'])); poster(i === 2 ? 230 : 1080, 200, 200, 270, pick(Cloth), 'star', 'skate');
  g.fillStyle = '#fff'; g.fillRect(0, h - 56, i === 3 ? 1490 : w, 56); g.fillStyle = Ink; g.fillRect(0, h - 62, i === 3 ? 1490 : w, 7);
  return c;
}
const patch = () => { const [c, g] = canvas(1024, 512); quilt(g, 0, 0, 1024, 512, 64); return c; };
const boards = () => { const [c, g] = canvas(2048, 2048); planks(g, 2048, 2048, 40); return c; };
/** The back of a book, standing up. */
function spine(colour, word) { const [c, g] = canvas(128, 512); g.fillStyle = colour; g.fillRect(0, 0, 128, 512); g.fillStyle = '#ffe14a'; g.fillRect(0, 40, 128, 12); g.fillRect(0, 460, 128, 12); g.translate(64, 256); g.rotate(H2); piece(g, word, 0, 0, 74, ['#fff', '#ffe9b8', Ink, '#fff'], 0, 0); return c; }
const H2 = Math.PI / 2;
function cereal() { const [c, g] = canvas(512, 720); g.fillStyle = '#ffd23f'; g.fillRect(0, 0, 512, 720); g.fillStyle = '#ffffff80'; for (let a = 0; a < 24; a += 2) { g.beginPath(); g.moveTo(256, 430); g.arc(256, 430, 700, a * .2618, (a + 1) * .2618); g.fill(); } piece(g, 'WHEELIE', 256, 130, 104, Fresh[4], -.06, 0); piece(g, 'O\'S', 256, 250, 120, Fresh[1], -.04, 0); g.fillStyle = '#fff'; g.strokeStyle = Ink; g.lineWidth = 9; g.beginPath(); g.ellipse(256, 530, 170, 110, 0, 0, Math.PI); g.closePath(); g.fill(); g.stroke(); for (let i = 0; i < 9; i++) { g.beginPath(); g.arc(120 + i * 34, 515 - (i % 3) * 16, 20, 0, 7); g.strokeStyle = Ink; g.lineWidth = 20; g.stroke(); g.strokeStyle = pick(['#e0439b', '#17b26a', '#ff8a1f']); g.lineWidth = 11; g.stroke(); } return c; }
function cube() { const [c, g] = canvas(192, 192); g.fillStyle = Ink; g.fillRect(0, 0, 192, 192); for (let i = 0; i < 9; i++) { g.fillStyle = pick(['#fff', '#ffe14a', '#ff8a1f', '#17b26a', '#e0439b', '#7a4bd1']); g.beginPath(); g.roundRect(8 + i % 3 * 61, 8 + Math.floor(i / 3) * 61, 54, 54, 9); g.fill(); } return c; }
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
return { Ink, Players, Light, Deep, piece, tag, mark, splat, dab, top, shelves, drawers, wall, patch, boards, spine, cereal, cube, deck, can, canvas, mist, rnd, pick, Fresh };
})();
