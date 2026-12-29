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
/** The bedroom floor from above, with everything that lies on it to ride on. */
function floor(WX, WZ, Park) {
  const w = 4096, k = w / (2 * WX), h = Math.round(2 * WZ * k), [c, g] = canvas(w, h), X = x => (x + WX) * k, Y = z => (WZ - z) * k, u = k, H = Math.PI / 2;
  const put = (f, x, z, turn = 0) => { g.save(); g.translate(X(x), Y(z)); g.rotate(turn); f(); g.restore(); }, box = (x, z, a, b, colour) => { g.fillStyle = colour; g.fillRect(X(x - a), Y(z + b), 2 * a * k, 2 * b * k); };
  const area = (pts, f) => { g.save(); g.beginPath(); pts.forEach(([x, z]) => g.lineTo(X(x), Y(z))); g.closePath(); g.clip(); f(); g.restore(); }, line = (pts, colour, wide, shut) => { g.strokeStyle = colour; g.lineWidth = wide; g.lineCap = g.lineJoin = 'round'; g.beginPath(); pts.forEach(([x, z]) => g.lineTo(X(x), Y(z))); if (shut) g.closePath(); g.stroke(); };
  planks(g, w, h, 2 * k);
  // A rug, and what's been scribbled on the floor
  g.save(); g.beginPath(); g.arc(X(Park.DonutX), Y(0), 12 * k, 0, 7); g.clip(); ['#4d2499', '#7a4bd1', '#8fe3b0', '#f7d27c', '#ecd3ad'].forEach((q, i) => { g.fillStyle = q; g.beginPath(); g.arc(X(Park.DonutX), Y(0), (12 - i * .5) * k, 0, 7); g.fill(); }); g.fillStyle = '#ffffff50'; for (let i = 0; i < 9000; i++) g.fillRect(rnd(X(6), X(30)), rnd(Y(12), Y(-12)), 3, 7); g.restore();
  for (let i = 0; i < 150; i++) { const t = i / 150 * 6.283; line([[Park.DonutX + Math.cos(t) * 12, Math.sin(t) * 12], [Park.DonutX + Math.cos(t) * 12.6, Math.sin(t) * 12.6]], '#fff3dc', 7); }
  for (const [t, x, z, s, a] of [['send it', 3.4, 3.4, 1.4, .1], ['nose', -9.6, 13.4, 1.4, -.3], ['clean ur room', -4, -15, 1.3, .06], ['tiny legs', 11, 14.6, 1.3, .1], ['pinky out', -10.4, -9.6, 1.1, 1.4]]) put(() => tag(g, t, 0, 0, u * s, pick(['#4d2499', Ink, '#c22b83', '#0f7a4c'])), x, z, a);
  for (const [m, x, z, s] of [['star', -10, 4.6, .6], ['arrow', 5.4, -1.6, .8], ['star', 7.4, -14.6, .6], ['crown', -10, -4.6, .6]]) put(() => mark(g, m, 0, 0, u * s, pick(['#ffe14a', '#c6ff4d', '#ffb3f0'])), x, z, rnd(-.4, .4));

  // The rim: a blanket off the bed, posters, records, toy track
  const L = Park.Wall.long, ring = f => { g.save(); const r = (Park.Corner - L) * k, x = Park.HalfX - L, z = Park.HalfZ - L; g.beginPath(); g.roundRect(X(-x), Y(z), 2 * x * k, 2 * z * k, r); g.rect(w, 0, -w, h); g.clip('evenodd'); f(); g.restore(); };
  const N = [[-38, 25], [38, 25], [23, 10], [-23, 10]], So = N.map(([x, z]) => [x, -z]), E = [[38, 25], [38, -25], [23, -10], [23, 10]], We = E.map(([x, z]) => [-x, z]);
  ring(() => {
    area(E, () => { box(33, 0, 6, 25, '#3b1466'); const cover = ['#ffe14a', '#ff9ec4', '#8fe3b0', '#ffb067', '#b7a6ff'], word = ['FUZZ', 'LOFI', 'MOTH', 'DUB', 'WAX'];
      for (let i = 0; i < 6; i++) put(() => { g.fillStyle = cover[i % 5]; g.fillRect(-3.1 * k, -3 * k, 6.2 * k, 6 * k); g.strokeStyle = Ink; g.lineWidth = 8; g.strokeRect(-3.1 * k, -3 * k, 6.2 * k, 6 * k); g.fillStyle = Ink; g.beginPath(); g.arc(0, .4 * k, 1.75 * k, 0, 7); g.fill(); g.strokeStyle = '#ffffff55'; g.lineWidth = 3; for (let r = .8; r < 1.7; r += .22) { g.beginPath(); g.arc(0, .4 * k, r * k, 0, 7); g.stroke(); } g.fillStyle = cover[(i + 2) % 5]; g.beginPath(); g.arc(0, .4 * k, .6 * k, 0, 7); g.fill(); piece(g, word[i % 5], 0, 0, 1.25 * k, Fresh[i % 4], -.1, 0); }, 32.5, -15 + i * 6, H + rnd(-.05, .05)); });
    area(We, () => { box(-33, 0, 6, 25, '#ff7a1f'); for (let z = -24; z < 25; z += 3) { line([[-38, z], [-23, z]], '#a8400a', 11); line([[-38, z + .3], [-23, z + .3]], '#ffb067', 9); line([[-38, z - .3], [-23, z - .3]], '#ffb067', 9); for (const x of [-30.8, -34.5]) box(x, z + 1.5, .35, .8, '#4d2499'); } put(() => piece(g, 'ZOOM', 0, 0, u * 2.4, Fresh[1], 0, 0), -32.5, 0, -H); });
    area(So, () => { box(0, -21, 38, 8, '#fff3dc'); const sheets = [['#ffe14a', 'ROLLIN', 2], ['#b7a6ff', 'BOLT', 0], ['#ff9ec4', 'FLICK', 1], ['#8fe3b0', 'LOUD', 2], ['#ffb067', 'YEAH', 4], ['#fffaf0', 'GRIP', 1], ['#c6ff4d', 'MOSH', 2], ['#ffe14a', 'KRK', 1]];
      sheets.forEach(([q, t, f], i) => put(() => { g.fillStyle = q; g.fillRect(-4.9 * k, -4.4 * k, 9.8 * k, 8 * k); g.strokeStyle = Ink; g.lineWidth = 7; g.strokeRect(-4.9 * k, -4.4 * k, 9.8 * k, 8 * k); g.fillStyle = '#ffffff70'; for (let a = 0; a < 24; a += 2) { g.beginPath(); g.moveTo(0, 0); g.arc(0, 0, 4 * k, a * .2618, (a + 1) * .2618); g.fill(); } piece(g, t, 0, 0, u * 1.95, Fresh[f], rnd(-.05, .05), 0); g.fillStyle = '#ffffffcc'; for (const x of [-4.4, 4.4]) { g.save(); g.translate(x * k, 3.3 * k); g.rotate(x > 0 ? .7 : -.7); g.fillRect(-.7 * k, -.25 * k, 1.4 * k, .5 * k); g.restore(); } }, -31.5 + i * 9, -19.3, 2 * H + rnd(-.04, .04))); });
    area(N, () => quilt(g, 0, 0, w, Y(9), 3 * k));
    [[N, 1], [So, 0], [E, 1], [We, 0]].forEach(([p]) => line([p[0], p[3]], Ink, 9)); line([So[1], So[2]], Ink, 9); line([N[1], N[2]], Ink, 9);
  });
  { const x = Park.HalfX - L, z = Park.HalfZ - L; g.strokeStyle = Ink; g.lineWidth = 9; g.beginPath(); g.roundRect(X(-x), Y(z), 2 * x * k, 2 * z * k, (Park.Corner - L) * k); g.stroke(); }

  // An air bed: ribs, a valve, somebody's tag
  { const x0 = Park.BedX + Park.BedRamp.long, x1 = -(Park.HalfX - L), r = (Park.Corner - L) * k; g.save(); g.beginPath(); g.roundRect(X(x1), Y(Park.HalfZ - L), 60 * k, 2 * (Park.HalfZ - L) * k, r); g.clip(); g.beginPath(); g.rect(0, 0, X(x0), h); g.clip();
    for (let z = -20, i = 0; z < 20; z += 2, i++) { const f = g.createLinearGradient(0, Y(z + 2), 0, Y(z)), [c1, c2] = i % 2 ? ['#6fe0c8', '#2fae98'] : ['#fff6d8', '#e2c98e']; f.addColorStop(0, c2); f.addColorStop(.25, c1); f.addColorStop(.7, c1); f.addColorStop(1, c2); g.fillStyle = f; g.fillRect(0, Y(z + 2), X(x0), 2 * k); line([[-34, z], [x0, z]], '#17101f77', 5); }
    g.fillStyle = '#17101f22'; g.fillRect(X(Park.BedX), 0, X(x0) - X(Park.BedX), h); line([[x0, -20], [x0, 20]], Ink, 10); g.restore();
    put(() => piece(g, 'NAP TIME', 0, 0, u * 1.9, Fresh[2], 0, 0), -21.5, 0, -H); put(() => { g.fillStyle = '#ffe14a'; g.strokeStyle = Ink; g.lineWidth = 7; for (const q of [.8, .4]) { g.beginPath(); g.arc(0, 0, q * k, 0, 7); g.fill(); g.stroke(); } }, -27, 11.6); put(() => tag(g, 'boing', 0, 0, u * 1.5, '#4d2499', .2), -20.5, -13.4); }
  // Somebody's real skateboard leans on it
  { const w0 = Park.BoardWide, f = Park.BoardFoot, t = Park.BedX - .4; g.save(); g.beginPath(); g.roundRect(X(t), Y(w0 + .5), (f - t) * k, 2 * (w0 + .5) * k, [.5 * k, 2.2 * k, 2.2 * k, .5 * k]); g.fillStyle = '#ffb067'; g.fill(); g.strokeStyle = Ink; g.lineWidth = 9; g.stroke(); g.beginPath(); g.roundRect(X(t), Y(w0), (f - t - .4) * k, 2 * w0 * k, [.4 * k, 1.9 * k, 1.9 * k, .4 * k]); g.fillStyle = '#2b2333'; g.fill(); g.clip(); g.fillStyle = '#ffffff30'; for (let i = 0; i < 6000; i++) g.fillRect(rnd(X(t), X(f)), rnd(Y(w0), Y(-w0)), 3, 3); g.restore();
    for (const x of [f - 2.6, t + 2]) for (const [p, q] of [[-.3, -.5], [.3, -.5], [-.3, .5], [.3, .5]]) put(() => { g.fillStyle = '#d9d5e6'; g.strokeStyle = Ink; g.lineWidth = 4; g.beginPath(); g.arc(0, 0, .13 * k, 0, 7); g.fill(); g.stroke(); }, x + p, q); put(() => piece(g, 'BIG BRO', 0, 0, u * 1.35, Fresh[0], 0, 0), -11, 0, 0); }
  // A towel, rolled up
  { const T = Park.Towel, wide = Park.TowelHalf + Park.TowelRamp.long; line(T, Ink, (2 * wide + .3) * k); line(T, '#ff9ec4', 2 * wide * k); line(T, '#fff', 1.7 * wide * k); line(T, '#ff9ec4', 1.45 * wide * k); line(T, '#ffe14a', .5 * wide * k); line(T, '#c13cff', .34 * wide * k);
    for (let i = 1; i < T.length; i += 2) { const [x, z] = T[i], [a, b] = T[i - 1], l = Math.hypot(x - a, z - b), nx = -(z - b) / l, nz = (x - a) / l; for (const s of [-1, 1]) put(() => mark(g, i % 4 === 1 ? 'star' : 'bolt', 0, 0, u * .42, i % 4 === 1 ? '#c6ff4d' : '#ffb067', i), x + nx * s * 1.55, z + nz * s * 1.55); } }
  // Last night's pizza
  { const x = Park.PizzaX, z = Park.PizzaZ, q = Park.PizzaHalf, o = q + Park.PizzaRamp.long; box(x, z, o, o, '#b9854b'); box(x, z, q, q, '#fff3dc'); line([[x - o, z - o], [x + o, z - o], [x + o, z + o], [x - o, z + o]], Ink, 8, true); line([[x - q, z - q], [x + q, z - q], [x + q, z + q], [x - q, z + q]], Ink, 6, true); for (const [i, j] of [[-1, -1], [1, -1], [1, 1], [-1, 1]]) line([[x + i * q, z + j * q], [x + i * o, z + j * o]], Ink, 6);
    put(() => { g.fillStyle = '#e8743b'; g.beginPath(); g.arc(0, .7 * k, 2.3 * k, 0, 7); g.fill(); g.lineWidth = 7; g.strokeStyle = Ink; g.stroke(); g.fillStyle = '#ffd23f'; g.beginPath(); g.arc(0, .7 * k, 1.9 * k, 0, 7); g.fill(); for (let i = 0; i < 9; i++) { const t = i * 2.4, r = Math.sqrt(i / 9) * 1.6; g.fillStyle = '#c94a2c'; g.beginPath(); g.arc(Math.cos(t) * r * k, (.7 + Math.sin(t) * r) * k, .27 * k, 0, 7); g.fill(); } piece(g, 'PIZZA', 0, -2.15 * k, u * 1.45, Fresh[1], -.03, 0); }, x, z); }
  // A cushion like a donut: dough, icing, sprinkles
  { const x = Park.DonutX, R = Park.DonutR, o = Park.DonutHalf + Park.DonutRamp.long, ring = (a, b, q, wob = 0) => { g.fillStyle = q; g.beginPath(); for (const [r, s] of [[b, 1], [a, -1]]) for (let i = 0; i <= 120; i++) { const t = s * i / 120 * 6.2832, e = r + wob * s * Math.sin(t * 9) * (.6 + .4 * Math.sin(t * 4)); g[i ? 'lineTo' : 'moveTo'](X(x + Math.cos(t) * e), Y(Math.sin(t) * e)); } g.fill(); g.strokeStyle = Ink; g.lineWidth = 7; g.stroke(); };
    ring(R - o, R + o, '#e0a35a'); ring(R - 2.7, R + 2.9, '#ff8fd0', .32); g.globalAlpha = .5; g.strokeStyle = '#ffd6ef'; g.lineWidth = .5 * k; g.beginPath(); g.arc(X(x), Y(0), (R + 1.2) * k, 2.6, 4.4); g.stroke(); g.globalAlpha = 1;
    for (let i = 0; i < 130; i++) { const t = rnd(0, 6.283), r = R + rnd(-2.1, 2.3), q = rnd(0, 3.14), X0 = x + Math.cos(t) * r, Z0 = Math.sin(t) * r, seg = [[X0, Z0], [X0 + Math.cos(q) * .42, Z0 + Math.sin(q) * .42]]; line(seg, Ink, 19); line(seg, pick(['#ffe14a', '#c6ff4d', '#fff', '#7a4bd1', '#ff8a1f']), 11); } }
  return c;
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
return { Ink, Players, Light, Deep, piece, tag, mark, splat, dab, floor, wall, patch, boards, spine, cereal, cube, deck, can, canvas, mist, rnd, pick, Fresh };
})();
