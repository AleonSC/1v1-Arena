// The looks. Each one is a kind of music: its place, its clothes, its guns, its targets.
'use strict';
const H = 720;
const LOOKS = {};
const fill = (c, p, col) => { c.fillStyle = col; c.fill(p); };
const line = (c, p, col, w = 2) => { c.strokeStyle = col; c.lineWidth = w; c.lineJoin = c.lineCap = 'round'; c.stroke(p); };
const cut = (c, p, col, dx = 5, dy = 6, a = .24) => { c.save(); c.translate(dx, dy); c.fillStyle = `rgba(20,8,20,${a})`; c.fill(p); c.restore(); c.fillStyle = col; c.fill(p); };
const move = (c, x, y, f, sx = 1, sy = sx, a = 0) => { c.save(); c.translate(x, y); if (a) c.rotate(a); c.scale(sx, sy); f(); c.restore(); };
const star = (r, q, n, a = 0) => poly(Array.from({ length: n * 2 }, (_, i) => { const g = a + i * Math.PI / n, k = i % 2 ? q : r; return [Math.cos(g) * k, Math.sin(g) * k]; }));
const tube = (c, pts, r0, r1, col, grow = 0) => { c.fillStyle = col; const n = 60, p = new Path2D(); for (let i = 0; i <= n; i++) { const u = i / n * (pts.length - 1), k = Math.min(pts.length - 2, u | 0), v = u - k, g = q => pts[clamp(q, 0, pts.length - 1)], cr = d => { const [a, b, e, f] = [g(k - 1)[d], g(k)[d], g(k + 1)[d], g(k + 2)[d]]; return .5 * (2 * b + (e - a) * v + (2 * a - 5 * b + 4 * e - f) * v * v + (3 * b - a - 3 * e + f) * v * v * v); }, r = lerp(r0, r1, Math.pow(i / n, 1.6)) + grow; const x = cr(0), y = cr(1); p.moveTo(x + r, y); p.arc(x, y, r, 0, TAU); } c.fill(p); };

/* ---------- 1. Jazz: a record sleeve from 1959, cut out of coloured paper ---------- */
{
  const cream = '#f3e6cb', ink = '#17120f', red = '#e2452a', gold = '#f0ae24', blue = '#1f55b5', sky = '#8fc1c9';
  const lp = (c, r, a, label = red) => {
    fill(c, disc(0, 0, r), ink); c.save(); c.rotate(a);
    for (let i = 1; i < 10; i++) line(c, disc(0, 0, r * (.1 + i * .09)), i === 5 ? '#6b5d50' : '#3d332c', r * .008 + .4);
    for (const g of [0, Math.PI]) { const p = new Path2D(); p.moveTo(0, 0); p.arc(0, 0, r * .97, g, g + .3); p.closePath(); fill(c, p, 'rgba(243,230,203,.13)'); }
    fill(c, disc(0, 0, r * .3), label); fill(c, box(-r * .3, -r * .02, r * .12, r * .04), cream); fill(c, box(r * .16, -r * .02, r * .12, r * .04), cream); line(c, disc(0, 0, r * .2), cream, r * .008 + .3); fill(c, disc(0, 0, r * .1), cream); fill(c, disc(0, 0, r * .025), ink); c.restore();
  };
  const bass = svg('M0 0C-34 0-44-26-40-54C-37-76-22-84-24-98C-26-112-36-120-32-142C-29-160-16-166-7-172L-5-262C-16-262-15-276-4-276L4-276C15-276 16-262 5-262L7-172C16-166 29-160 32-142C36-120 26-112 24-98C22-84 37-76 40-54C44-26 34 0 0 0Z');
  const suit = (coat, dark, hat, skin) => ({ hem: '#f3e6cb',
    skin, sleeve: coat, sleeve2: dark, leg: dark, leg2: '#0f0c0a', lw: 0, reach: 62, halo: cream, haloW: 3, w: { a: [8.5, 7, 6], l: [11, 8.5, 6.5], hand: 6.5 },
    shoe: (c, S) => { part(c, S, svg('M-7-9L5-9C10-7 22-6 22 1L-8 1Z'), ink); part(c, S, box(-5, -11, 9, 4), cream); },
    torso(c, J, S, i) {
      const [hx, hy] = J.hip, [sx, sy] = J.sh, n = [Math.cos(J.lean), Math.sin(J.lean)], q = (o, u, d) => [lerp(hx, sx, u) + n[0] * d, lerp(hy, sy, u) + n[1] * d];
      const f = i.wind * 16 + Math.sin(i.t * 11) * 3 * i.wind;
      part(c, S, poly([q(0, 1.1, -12), q(0, 1.12, 9), q(0, .8, 17), q(0, 0, 14), q(0, -.42, 13), q(0, -.48 + f * .008, -16 - f), q(0, .1, -14)]), coat);
      part(c, S, poly([q(0, 1.1, 1), q(0, 1.1, 10), q(0, .5, 16.5)]), cream); part(c, S, poly([q(0, 1.02, 7), q(0, .92, 11), q(0, .5, 16), q(0, .74, 9)]), ink);
    },
    head(c, S) { part(c, S, box(-7, 8, 13, 15), skin); part(c, S, svg('M-13-12L12-13L14-3L20 4L14 6L13 13L4 17L-8 14L-14 4Z'), skin); part(c, S, box(-2, -6, 18, 7, 2), ink); part(c, S, box(-13, -5, 14, 3), ink); part(c, S, svg('M6 9L14 7L13 10L7 11Z'), cream); },
    hat(c, S) { part(c, S, svg('M-22-11L22-13L21-17L13-17L11-28C4-32-8-32-12-27L-14-16L-22-15Z'), hat); part(c, S, box(-14, -19, 27, 4), cream); },
    gun(c, S) {
      const g = gold; part(c, S, svg('M-20-9L40-9C50-9 56-14 62-24L66-24L66 10L62 10C56 0 50-5 40-5L-20-5Z'), g);
      part(c, S, svg('M0-6H30A8 8 0 0 1 30 12H0A9 9 0 0 1 0-6ZM0-2A5 5 0 0 0 0 8H30A4 4 0 0 0 30-2Z'), g); part(c, S, box(-25, -11, 6, 8), g);
      for (let i = 0; i < 3; i++) { part(c, S, box(5 + i * 8, -12, 6, 25, 1), '#c98a10'); part(c, S, box(6.5 + i * 8, -19, 3, 8), ink); part(c, S, box(4.5 + i * 8, -21, 7, 3), cream); }
    }
  });
  LOOKS.jazz = {
    name: 'Bebop', music: 'Jazz', what: 'A 1959 record sleeve, cut from coloured paper', song: SONGS.jazz, font: '900 {}px "Archivo Black", Impact, sans-serif', page: ['#1f55b5', cream, red], slant: 0,
    ui: { ink, paper: cream, strip: ink, mark: cream, note: gold, you: blue, rival: red, good: cream, word: cream, edge: ink, tierBg: gold, tierInk: ink, gap: '#173f87' }, tiers: ['Cool', 'Walking', 'Swinging', 'Hot', 'Gone'],
    you: suit(blue, '#173f87', ink, '#7a4a2e'), rival: suit(red, '#a32c16', ink, '#c98d63'), bits: [gold, red, cream, ink], shape: 'paper',
    target(c, h, G, i) { fill(c, box(-2.5, -h, 5, h), ink); fill(c, poly([[-22, 1], [-2, -26], [2, -26], [22, 1], [15, 1], [0, -18], [-15, 1]]), ink); move(c, 0, -h, () => { fill(c, disc(0, 0, 37, 12), ink); fill(c, disc(0, -1, 34, 10), gold); line(c, disc(0, -1, 22, 6), '#c98a10', 2); fill(c, svg('M-10-2C-8-11 8-11 10-2Z'), '#c98a10'); fill(c, box(-2, -14, 4, 7), ink); }, 1, 1, Math.sin(G.beat * TAU + i) * .09 - .12); },
    disc(c, r, G) { move(c, 14, 16, () => fill(c, disc(0, 0, r), 'rgba(23,18,15,.3)')); lp(c, r, G.beat * .25); for (const k of [.4, .7]) line(c, disc(0, 0, r * k), 'rgba(243,230,203,.5)', 2); },
    cyl: [ink, '#3a302a', cream, gold, '#c98a10']
  };
}

/* ---------- 2. Metal: the back patch on a denim jacket ---------- */
{
  const red = '#c5161d', dark = '#7d0a12', bone = '#efe6d2', ink = '#0c090a', blue = '#3f8cff';
  const skull = (c, r, G, eye, col = bone, lw = 0, ink = '#0c090a') => {
    const u = r / 50, jaw = G.pulse * 7;
    move(c, 0, 0, () => {
      const j = svg(`M-24 ${30 + jaw}L24 ${30 + jaw}L19 ${54 + jaw}L8 ${60 + jaw}L-8 ${60 + jaw}L-19 ${54 + jaw}Z`), s = svg('M0-50C34-50 48-28 46-4C45 8 38 12 36 22L26 26L24 38L-24 38L-26 26L-36 22C-38 12-45 8-46-4C-48-28-34-50 0-50Z');
      if (lw) { line(c, j, ink, lw * 2); line(c, s, ink, lw * 2); } fill(c, j, col); fill(c, s, col);
      fill(c, svg('M-37-2L-10 4L-13 18L-30 17ZM37-2L10 4L13 18L30 17ZM0 12L6 26L0 24L-6 26Z'), ink); for (const k of [-1, 1]) fill(c, disc(k * 20, 9, 3.4 + G.pulse * 2), eye);
      for (let i = -3; i < 4; i++) line(c, svg(`M${i * 6} 31V38M${i * 5} ${32 + jaw}V${42 + jaw}`), ink, 1.8);
      line(c, svg('M-8-44L-3-30L-10-22M30-30L24-20'), ink, 2);
    }, u);
  };
  const rocker = (vest, eye) => ({ vest, hem: '#0c090a',
    skin: bone, sleeve: bone, sleeve2: '#b9ad98', leg: ink, leg2: ink, line: bone, lw: 2.2, reach: 76, w: { a: [7.5, 6, 5.5], l: [10, 8, 7], hand: 7 },
    behind(c, J, S, i) { part(c, S, poly(ribbon([J.head[0] - 3, J.head[1] - 6], 7, 62, 13, 2, i.t, i.wind, 1.25, .3)), S.pass ? 0 : ink); },
    shoe: (c, S) => { part(c, S, svg('M-9-16H7L8-7C16-6 24-4 24 3H-10Z'), ink); part(c, S, box(-10, 0, 34, 4), bone, bone, 0); },
    shin(c, S, k, f) { for (let u of [.3, .5]) part(c, S, disc(lerp(k[0], f[0], u), lerp(k[1], f[1], u), 1.8), bone, bone, 0); },
    torso(c, J, S) {
      const [hx, hy] = J.hip, [sx, sy] = J.sh, n = [Math.cos(J.lean), Math.sin(J.lean)], q = (u, d) => [lerp(hx, sx, u) + n[0] * d, lerp(hy, sy, u) + n[1] * d];
      part(c, S, poly([q(1.1, -11), q(1.1, 9), q(.75, 16), q(0, 12), q(-.1, 11), q(-.1, -12), q(.4, -13)]), ink);
      part(c, S, poly([q(1.12, -12), q(1.12, 1), q(.6, 5), q(.12, 2), q(.08, -13), q(.6, -16)]), vest); part(c, S, disc(...q(.62, -6), 5), bone, ink, 1); for (let d = -9; d < 12; d += 5) part(c, S, disc(...q(.0, d), 1.6), bone, bone, 0);
      part(c, S, poly([q(1.08, -11), q(1.36, -18), q(1.12, -3)]), bone, ink, 1);
    },
    cuff(c, S, J) { const u = .62, p = [lerp(J.eF[0], J.hF[0], u), lerp(J.eF[1], J.hF[1], u)], a = Math.atan2(J.hF[1] - J.eF[1], J.hF[0] - J.eF[0]); at(c, p, a, () => { part(c, S, box(-7, -8, 15, 16), ink); for (const k of [-5, 0, 5]) part(c, S, poly([[k - 2, -8], [k, -15], [k + 2, -8]]), bone, bone, 0); }); },
    head(c, S) { part(c, S, box(-7, 6, 12, 15), bone); part(c, S, svg('M-14-14C-6-20 10-20 15-10L15-1L20 6L14 8L13 15L3 19L-9 15L-15 2Z'), bone); part(c, S, svg('M2-8L17-9L15 4L10 2L8 12L5 1Z'), ink, ink, 0); part(c, S, disc(11, -4, 2.2), eye, eye, 0); part(c, S, svg('M5 12L15 9L14 13L7 15Z'), ink, ink, 0); part(c, S, svg('M14-14C10-27-10-29-19-16C-26-4-27 14-31 25L-23 21L-24 33L-16 25L-13 35L-8 22L-4 27C-7 14-8 4-5-5L2-9L4-4L8-10L13-6L15-11Z'), ink); },
    gun(c, S) {
      part(c, S, svg('M8-13L-52-30L-44-10L-14-4L-40 20L-24 24L8 2Z'), vest); part(c, S, box(4, -11, 54, 7), ink); part(c, S, svg('M56-12L82-22L72-7L80 0L56-3Z'), vest); for (let i = 0; i < 6; i++) part(c, S, box(12 + i * 8, -11, 1.6, 7), bone, bone, 0); part(c, S, box(-14, -14, 5, 12), bone, ink, 1); part(c, S, box(-2, -13, 5, 11), bone, ink, 1);
    }
  });
  const hand = svg('M-9 80L-8 22L-13 4L-13-16C-13-22-6-22-6-16L-5-2L-3-2L-3-4L6-4L7-20C7-26 14-26 14-20L13 8L9 24L10 80Z');
  LOOKS.metal = {
    skull, name: 'Thrash', music: 'Metal', what: 'Bone and blood, like a back patch on denim', song: SONGS.metal, font: '400 {}px "New Rocker", "Metal Mania", Impact, serif', page: [ink, bone, red], slant: 0,
    ui: { ink, paper: bone, strip: ink, mark: bone, note: bone, you: blue, rival: red, good: bone, word: bone, edge: ink, tierBg: ink, tierInk: bone, gap: ink }, tiers: ['Doom', 'Sludge', 'Heavy', 'Speed', 'Thrash'],
    you: rocker('#1d5fd0', blue), rival: rocker(red, '#ff3b30'), bits: [bone, red, ink, bone], shape: 'bolt',
    target(c, h, G, i) { fill(c, box(-4, -h, 8, h), bone); fill(c, box(-2, -h, 4, h), ink); fill(c, poly([[-24, 2], [0, -14], [24, 2]]), ink); line(c, svg('M-24 1L0-14L24 1'), bone, 2); move(c, 0, -h - 4, () => { fill(c, star(46, 35, 9, G.beat * .3), ink); skull(c, 28, G, red, bone, 4); }, 1, 1, Math.sin(G.beat * Math.PI + i) * .12); },
    disc(c, r, G) {
      for (let i = 0; i < 10; i++) at(c, [0, 0], i / 10 * TAU, () => { fill(c, box(r * .96, -r * .035, r * .13, r * .07), bone); line(c, box(r * .96, -r * .035, r * .13, r * .07), ink, 3); });
      fill(c, disc(0, 0, r * 1.05), ink); line(c, disc(0, 0, r * 1.05), bone, 4); fill(c, disc(0, 0, r), bone); for (let i = 1; i < 10; i++) line(c, disc(0, 0, r * i / 10), i === 7 || i === 4 ? red : '#b3a791', i === 7 || i === 4 ? 5 : 1.6);
      move(c, 0, -r * .02, () => skull(c, r * .4, G, red, ink, 0, bone)); c.globalAlpha = .95; fill(c, disc(0, 0, r * .1), red); line(c, disc(0, 0, r * .1), bone, 3); c.globalAlpha = 1;
    },
    cyl: [ink, '#2a2122', bone, bone, red]
  };
}

/* ---------- 3. Mariachi: Day of the Dead in cut paper ---------- */
{
  const pink = '#f03a78', sun = '#ffc527', teal = '#0fa7a0', deep = '#7a1452', white = '#fff6e6', orange = '#ff7a1c', green = '#1f8a4c', ink = '#2b0d22', blue = '#2464d8', red = '#dc2430';
  const flags = {};
  const picado = (i, col) => flags[col] ??= (() => {
    const v = document.createElement('canvas'); v.width = 300; v.height = 230; const c = v.getContext('2d'); c.scale(2, 2); c.fillStyle = col; c.fillRect(0, 0, 150, 92);
    for (let k = 0; k < 10; k++) { c.beginPath(); c.arc(7.5 + k * 15, 92, 7.5, 0, Math.PI); c.fill(); }
    c.globalCompositeOperation = 'destination-out'; for (let k = 0; k < 10; k++) c.fill(disc(7.5 + k * 15, 91, 2.6));
    const f = p => c.fill(p); for (let k = 0; k < 8; k++) { move(c, 75 + Math.cos(k / 8 * TAU) * 27, 46 + Math.sin(k / 8 * TAU) * 27, () => f(svg('M0-9C5-4 5 4 0 9C-5 4-5-4 0-9Z')), 1, 1, k / 8 * TAU + Math.PI / 2); }
    f(svg('M75 28C88 28 92 38 90 46C89 51 86 52 85 56L82 62H68L65 56C64 52 61 51 60 46C58 38 62 28 75 28ZM68 42A4 4.6 0 1 0 68 51A4 4.6 0 1 0 68 42ZM82 42A4 4.6 0 1 0 82 51A4 4.6 0 1 0 82 42Z'));
    for (const x of [16, 134]) { f(star(11, 5, 6)); move(c, x, 24, () => f(star(11, 4, 8))); move(c, x, 66, () => f(star(11, 4, 8))); f(box(x - 2, 40, 4, 10)); } for (let k = 0; k < 9; k++) f(poly([[15 + k * 15, 7], [19 + k * 15, 12], [15 + k * 15, 17], [11 + k * 15, 12]]));
    return v;
  })();
  const marigold = (c, x, y, r, a = 0, col = orange) => move(c, x, y, () => { fill(c, star(r, r * .74, 11), col); fill(c, star(r * .66, r * .46, 9, .3), sun); fill(c, disc(0, 0, r * .2), col); }, 1, 1, a);
  const charro = (coat, dark, trim) => ({ trim, hem: '#fff6e6',
    skin: white, sleeve: coat, sleeve2: dark, leg: coat, leg2: dark, lw: 0, halo: ink, haloW: 2.6, reach: 66, w: { a: [8, 7, 6], l: [9.5, 8, 9.5], hand: 6 },
    shin(c, S, k, f) { for (const u of [.2, .4, .6, .8]) part(c, S, disc(lerp(k[0], f[0], u) + 3, lerp(k[1], f[1], u), 2), sun); },
    shoe: (c, S) => part(c, S, svg('M-8-10H6C10-6 24-6 24 1L-3 1L-4 3H-9Z'), ink),
    torso(c, J, S) {
      const [hx, hy] = J.hip, [sx, sy] = J.sh, n = [Math.cos(J.lean), Math.sin(J.lean)], q = (u, d) => [lerp(hx, sx, u) + n[0] * d, lerp(hy, sy, u) + n[1] * d];
      part(c, S, poly([q(1.05, -9), q(1.05, 9), q(.7, 14), q(0, 10), q(-.12, 10), q(-.12, -11), q(.4, -10)]), white); for (const u of [.3, .48, .66]) part(c, S, poly([q(u + .05, 2), q(u + .08, 14), q(u - .02, 13), q(u - .03, 2)]), ink);
      part(c, S, poly([q(1.13, -12), q(1.12, 4), q(.7, 6), q(.2, 3), q(.16, -13), q(.7, -15)]), coat); part(c, S, poly([q(1.12, 1), q(1.12, 5), q(.7, 7.5), q(.2, 4.5), q(.2, 1.5), q(.7, 4)]), trim); part(c, S, poly([q(.1, -13), q(.1, 12), q(-.1, 11), q(-.1, -12)]), trim);
      part(c, S, svg(`M${sx + 6} ${sy}l12 -8l2 14z M${sx + 6} ${sy}l4 14l-13 -3z`), trim === sun ? red : sun);
    },
    head(c, S) { part(c, S, box(-4, 8, 7, 14), white); part(c, S, svg('M-14-10C-10-20 10-21 15-10C18-4 16 1 13 5L12 16L1 18L-1 9L-11 7C-16 2-17-4-14-10Z'), white); part(c, S, star(7.4, 5.6, 7), S.pass ? 0 : 0); move(c, 7, -4, () => { part(c, S, star(7.6, 5.8, 7), trim === sun ? orange : teal); part(c, S, disc(0, 0, 4.6), ink); }); part(c, S, svg('M16 4L13 7L12 3Z'), ink); part(c, S, svg('M0 11L12 10L12 13L1 14Z'), ink); for (const x of [3, 6, 9]) part(c, S, box(x, 9.4, 1.4, 6), white); part(c, S, svg('M-8 2C-4 4-4 8-7 9Z'), trim); },
    hat(c, S) { part(c, S, svg('M-46-14C-40-5-20-8 0-9C20-8 40-5 46-15C42-12 24-17 13-18L8-40C5-46-6-46-9-40L-13-18C-26-17-40-12-46-14Z'), coat); part(c, S, svg('M-44-12.5C-38-5-20-8 0-9C20-8 38-5 44-13C36-9 20-12 0-12.6C-20-12-36-9-44-12.5Z'), trim); part(c, S, svg('M-12.6-20L12.6-20L11.4-26L-11.4-26Z'), trim); part(c, S, disc(0, -34, 3), trim); },
    gun(c, S) {
      part(c, S, svg('M-44-7C-46-22-28-26-20-17C-14-22 0-20 2-7C0 6-14 8-20 3C-28 12-46 8-44-7Z'), '#d9772a'); part(c, S, svg('M-39-7C-40-17-28-20-20-12C-13-16-4-15-3-7C-4 1-13 2-20-2C-28 6-40 3-39-7Z'), '#f2a34c'); part(c, S, disc(-14, -7, 5.4), ink); part(c, S, box(-34, -11, 3, 8), ink); part(c, S, box(0, -10, 50, 6), '#7a3512'); part(c, S, svg('M48-12L68-14V0L48-3Z'), '#5a2208'); for (const x of [54, 60]) for (const y of [-16, 1]) part(c, S, disc(x, y, 2), white);
    }
  });
  const cactus = 'M-14 0V-120C-14-142 14-142 14-120V-70H26C32-70 32-76 32-82V-100C32-114 54-114 54-100V-72C54-52 42-46 30-46H14V0ZM-14-84H-24C-30-84-30-90-30-96V-108C-30-122-52-122-52-108V-88C-52-68-40-60-28-60H-14Z';
  LOOKS.mariachi = {
    picado, name: 'Mariachi', music: 'Trumpets and guitars', what: 'Day of the Dead, layered in cut paper', song: SONGS.mariachi, font: '400 {}px "Ranchers", "Rye", Impact, sans-serif', page: [pink, white, sun], slant: -.03,
    ui: { ink, paper: white, strip: deep, mark: white, note: sun, you: blue, rival: red, good: white, word: white, edge: ink, tierBg: sun, tierInk: ink, gap: '#94205f' }, tiers: ['Despacio', 'Ándale', 'Rápido', 'Volando', '¡Fuego!'],
    you: charro(blue, '#173f92', sun), rival: charro(red, '#971520', white), bits: [sun, teal, white, orange], shape: 'petal',
    target(c, h, G, i) { fill(c, box(-2.5, -h, 5, h), white); fill(c, svg('M-20 1C-14-14 14-14 20 1Z'), teal); move(c, 0, -h, () => { const cs = [teal, sun, pink, white]; cut(c, star(44, 17, 7, .2), cs[i % 4], 3, 4); cut(c, disc(0, 0, 25), white, 2, 3); for (let k = 0; k < 3; k++) { c.save(); c.clip(disc(0, 0, 25)); const p = new Path2D(); for (let q = -3; q < 4; q++) { p.moveTo(q * 9 - 4.5, -14 + k * 14); p.lineTo(q * 9 + 4.5, -14 + k * 14); p.lineTo(q * 9, -4 + k * 14); } p.rect(-26, -20 + k * 14, 52, 7); fill(c, p, [cs[(i + 1) % 4], orange, cs[(i + 2) % 4]][k]); c.restore(); } for (let k = 0; k < 7; k++) { const a = .2 + k / 7 * TAU; line(c, svg(`M${Math.cos(a) * 43} ${Math.sin(a) * 43}l${-4 + Math.sin(G.t * 8 + k) * 4} 13`), sun, 3); } }, 1, 1, Math.sin(G.beat * Math.PI + i) * .2); },
    disc(c, r, G) {
      cut(c, star(r * 1.17, r * 1.04, 22), teal, 10, 12); cut(c, disc(0, 0, r), '#f2a34c', 6, 8); fill(c, disc(0, 0, r * .8), white); for (let k = 0; k < 24; k++) move(c, Math.cos(k / 24 * TAU) * r * .7, Math.sin(k / 24 * TAU) * r * .7, () => fill(c, svg('M0-1C.6-.4 .6 .4 0 1C-.6 .4-.6-.4 0-1Z'), k & 1 ? pink : teal), r * .1, r * .1, k / 24 * TAU + Math.PI / 2);
      fill(c, disc(0, 0, r * .6), red); for (let k = 0; k < 16; k++) fill(c, disc(Math.cos(k / 16 * TAU) * r * .5, Math.sin(k / 16 * TAU) * r * .5, r * .045), sun); fill(c, disc(0, 0, r * .4), ink); for (const k of [1, 2, 3, 5, 7, 9]) line(c, disc(0, 0, r * k / 10), 'rgba(255,246,230,.55)', 1.6);
      for (let s = -3; s < 3; s++) { const x = (s + .5) * r * .055, w = Math.sin(G.t * 70 + s) * G.pulse * 3; line(c, svg(`M${x} ${-r}Q${x + w} 0 ${x} ${r}`), white, 1.6); } fill(c, disc(0, 0, r * .1), sun); line(c, disc(0, 0, r * .1), red, 3);
    },
    cyl: [deep, '#a81a5c', white, sun, orange]
  };
}
