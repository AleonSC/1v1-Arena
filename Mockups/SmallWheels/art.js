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
  g.save(); g.beginPath(); g.roundRect(X(-13), Y(9.6), 26 * k, 19.2 * k, k); g.clip(); ['#4d2499', '#7a4bd1', '#ff9ec4', '#f7d27c', '#ecd3ad'].forEach((q, i) => { const o = i * .55; g.fillStyle = q; g.beginPath(); g.roundRect(X(-13 + o), Y(9.6 - o), (26 - 2 * o) * k, (19.2 - 2 * o) * k, k * .7); g.fill(); }); g.fillStyle = '#ffffff50'; for (let i = 0; i < 9000; i++) g.fillRect(rnd(X(-13), X(13)), rnd(Y(9.6), Y(-9.6)), 3, 7); g.restore();
  for (let z = -9.4; z < 9.6; z += .4) for (const s of [-1, 1]) line([[s * 13, z], [s * 13.7, z + rnd(-.1, .1)]], '#fff3dc', 7);
  for (const [t, x, z, s, a] of [['send it', -11.2, 13.6, 1.5, .1], ['nose', 20, -8.6, 1.5, -.3], ['heel + toe', 6.4, 15.2, 1.2, 0], ['clean ur room', -7, -15.4, 1.3, .06], ['tiny legs', 20, 9.6, 1.4, .25], ['pinky out', -20, -12, 1.3, -.1]]) put(() => tag(g, t, 0, 0, u * s, pick(['#4d2499', Ink, '#c22b83', '#0f7a4c'])), x, z, a);
  for (const [m, x, z, s] of [['star', -21, 11.4, .7], ['arrow', 10.6, 6.4, .7], ['star', 0, 7.6, .6], ['crown', 8, -7.8, .6]]) put(() => mark(g, m, 0, 0, u * s, pick(['#ffe14a', '#c6ff4d', '#ffb3f0'])), x, z, rnd(-.4, .4));

  // The rim: a blanket off the bed, posters, records, toy track
  const L = Park.Wall.long, ring = f => { g.save(); const r = (Park.Corner - L) * k, x = Park.HalfX - L, z = Park.HalfZ - L; g.beginPath(); g.roundRect(X(-x), Y(z), 2 * x * k, 2 * z * k, r); g.rect(w, 0, -w, h); g.clip('evenodd'); f(); g.restore(); };
  const N = [[-34, 25], [34, 25], [19, 10], [-19, 10]], So = N.map(([x, z]) => [x, -z]), E = [[34, 25], [34, -25], [19, -10], [19, 10]], We = E.map(([x, z]) => [-x, z]);
  ring(() => {
    area(E, () => { box(29, 0, 6, 25, '#3b1466'); const cover = ['#ffe14a', '#ff9ec4', '#8fe3b0', '#ffb067', '#b7a6ff'], word = ['FUZZ', 'LOFI', 'MOTH', 'DUB', 'WAX'];
      for (let i = 0; i < 6; i++) put(() => { g.fillStyle = cover[i % 5]; g.fillRect(-3.1 * k, -3 * k, 6.2 * k, 6 * k); g.strokeStyle = Ink; g.lineWidth = 8; g.strokeRect(-3.1 * k, -3 * k, 6.2 * k, 6 * k); g.fillStyle = Ink; g.beginPath(); g.arc(0, .4 * k, 1.75 * k, 0, 7); g.fill(); g.strokeStyle = '#ffffff55'; g.lineWidth = 3; for (let r = .8; r < 1.7; r += .22) { g.beginPath(); g.arc(0, .4 * k, r * k, 0, 7); g.stroke(); } g.fillStyle = cover[(i + 2) % 5]; g.beginPath(); g.arc(0, .4 * k, .6 * k, 0, 7); g.fill(); piece(g, word[i % 5], 0, 0, 1.25 * k, Fresh[i % 4], -.1, 0); }, 28.5, -15 + i * 6, H + rnd(-.05, .05)); });
    area(We, () => { box(-29, 0, 6, 25, '#ff7a1f'); for (let z = -24; z < 25; z += 3) { line([[-34, z], [-19, z]], '#a8400a', 11); line([[-34, z + .3], [-19, z + .3]], '#ffb067', 9); line([[-34, z - .3], [-19, z - .3]], '#ffb067', 9); for (const x of [-26.8, -30.5]) box(x, z + 1.5, .35, .8, '#4d2499'); } put(() => piece(g, 'ZOOM', 0, 0, u * 2.4, Fresh[1], 0, 0), -28.3, 0, -H); });
    area(So, () => { box(0, -21, 34, 8, '#fff3dc'); const sheets = [['#ffe14a', 'ROLLIN', 2], ['#b7a6ff', 'BOLT', 0], ['#ff9ec4', 'FLICK', 1], ['#8fe3b0', 'LOUD', 2], ['#ffb067', 'YEAH', 4], ['#fffaf0', 'GRIP', 1], ['#c6ff4d', 'MOSH', 2]];
      sheets.forEach(([q, t, f], i) => put(() => { g.fillStyle = q; g.fillRect(-4.9 * k, -4.4 * k, 9.8 * k, 8 * k); g.strokeStyle = Ink; g.lineWidth = 7; g.strokeRect(-4.9 * k, -4.4 * k, 9.8 * k, 8 * k); g.fillStyle = '#ffffff70'; for (let a = 0; a < 24; a += 2) { g.beginPath(); g.moveTo(0, 0); g.arc(0, 0, 4 * k, a * .2618, (a + 1) * .2618); g.fill(); } piece(g, t, 0, 0, u * 1.95, Fresh[f], rnd(-.05, .05), 0); g.fillStyle = '#ffffffcc'; for (const x of [-4.4, 4.4]) { g.save(); g.translate(x * k, 3.3 * k); g.rotate(x > 0 ? .7 : -.7); g.fillRect(-.7 * k, -.25 * k, 1.4 * k, .5 * k); g.restore(); } }, -27 + i * 9, -19.3, 2 * H + rnd(-.04, .04))); });
    area(N, () => quilt(g, 0, 0, w, Y(9), 3 * k));
    [[N, 1], [So, 0], [E, 1], [We, 0]].forEach(([p]) => line([p[0], p[3]], Ink, 9)); line([So[1], So[2]], Ink, 9); line([N[1], N[2]], Ink, 9);
  });
  { const x = Park.HalfX - L, z = Park.HalfZ - L; g.strokeStyle = Ink; g.lineWidth = 9; g.beginPath(); g.roundRect(X(-x), Y(z), 2 * x * k, 2 * z * k, (Park.Corner - L) * k); g.stroke(); }

  // A cardboard box upside down, its four flaps are the ramps
  const bx = Park.BoxHalf + Park.BoxRamp.long, bz = Park.BoxWide + Park.BoxRamp.high, hx = Park.BoxHalf, hz = Park.BoxWide;
  box(0, 0, bx, bz, '#b9854b'); box(0, 0, bx, hz, '#d3a064'); box(0, 0, hx, bz, '#c79358'); box(0, 0, hx, hz, '#dfb27a');
  g.strokeStyle = '#a8733f66'; g.lineWidth = 3; for (let x = -bx; x < bx; x += .16) { g.beginPath(); g.moveTo(X(x), Y(bz)); g.lineTo(X(x), Y(-bz)); g.stroke(); }
  box(0, 0, hx, .75, '#ffe9b8cc'); line([[-bx, -hz], [bx, -hz]], Ink, 6); line([[-bx, hz], [bx, hz]], Ink, 6); line([[-hx, -bz], [-hx, bz]], Ink, 6); line([[hx, -bz], [hx, bz]], Ink, 6); line([[-bx, -bz], [bx, -bz], [bx, bz], [-bx, bz]], Ink, 9, true);
  put(() => piece(g, 'FRAGILE', 0, 0, u * .95, Fresh[4], 0, 0), 0, 2.3); put(() => mark(g, 'arrow', 0, 0, u * .8, '#c22b83'), -1.2, -2.4); put(() => tag(g, 'this way up', 0, 0, u * .7, Ink, -.08), .3, -3.5);
  put(() => piece(g, 'POP', 0, 0, u * 1.5, Fresh[1], 0, 0), -4.5, 0, H); put(() => piece(g, 'DROP', 0, 0, u * 1.4, Fresh[2], 0, 0), 4.5, 0, -H);
  // A book, face down
  const sx = Park.SpineRamp.long + Park.SpineHalf, sl = Park.SpineLong, se = sl + Park.SpineRamp.high * .7, bk = Park.SpineX;
  box(bk, 0, sx, se, '#fff3dc'); for (let z = sl; z < se; z += .13) for (const s of [-1, 1]) line([[bk - sx, s * z], [bk + sx, s * z]], '#b99f7a', 4);
  box(bk, 0, sx, sl, '#0f8f5a'); box(bk, 0, .5, sl, '#0a6a43'); for (const s of [-1, 1]) { g.strokeStyle = '#ffe14a'; g.lineWidth = 9; g.strokeRect(X(bk + (s > 0 ? .8 : -sx + .35)), Y(sl - .35), (sx - 1.15) * k, (2 * sl - .7) * k); } line([[bk - sx, -sl], [bk + sx, -sl], [bk + sx, sl], [bk - sx, sl]], Ink, 9, true);
  put(() => { piece(g, 'HOW TO', 0, -u * .75, u * 1.3, Fresh[0], 0, 0); piece(g, 'FALL', 0, u * .85, u * 1.5, Fresh[2], 0, 0); }, bk + 2.1, 0, -H); put(() => { mark(g, 'star', 0, -u * .3, u * .8, '#ffe14a', .2); tag(g, 'a very big book', 0, u * 1.1, u * .8, '#fff'); }, bk - 2.1, 0, H);
  // A pillow
  const pr = Park.PyrHalf + Park.PyrRamp.long, px = Park.PyrX; g.save(); g.beginPath(); for (let i = 0; i < 80; i++) { const a = i / 80 * 6.2832, q = Math.pow(Math.abs(Math.cos(a)) ** 5 + Math.abs(Math.sin(a)) ** 5, -.2) * pr; g.lineTo(X(px + Math.cos(a) * q), Y(Math.sin(a) * q)); } g.closePath(); g.fillStyle = '#ff9ec4'; g.fill(); g.clip();
  g.fillStyle = '#ffc4dc'; for (let i = -4; i < 5; i++) g.fillRect(X(px + i * 1.6), 0, .8 * k, h); g.strokeStyle = '#d9568f'; g.lineWidth = 6; for (let i = 0; i < 24; i++) { const a = i / 24 * 6.283 + rnd(-.08, .08); g.beginPath(); g.moveTo(X(px + Math.cos(a) * 1.9), Y(Math.sin(a) * 1.9)); g.lineTo(X(px + Math.cos(a) * rnd(2.3, 3.3)), Y(Math.sin(a) * rnd(2.3, 3.3))); g.stroke(); } g.restore(); g.strokeStyle = '#fff'; g.lineWidth = 16; g.stroke(); g.strokeStyle = Ink; g.lineWidth = 5; g.stroke();
  put(() => mark(g, 'star', 0, 0, u * 1.15, '#ffe14a', .2), px, 0);
  // Two comics, bent over
  for (const [x, z] of Park.Rolls) { const a = Park.RollHalf + Park.RollRamp.long, b = Park.RollWide + Park.RollRamp.high; box(x, z, a, b, '#fff3dc'); for (let q = Park.RollWide; q < b; q += .13) for (const s of [-1, 1]) line([[x - a, z + s * q], [x + a, z + s * q]], '#b99f7a', 4); for (const s of [-1, 1]) put(() => comic(g, -Park.RollWide * k, -a / 2 * k, 2 * Park.RollWide * k, a * k), x + s * a / 2, z, -s * H); line([[x - a, z - b], [x + a, z - b], [x + a, z + b], [x - a, z + b]], Ink, 7, true); }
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
