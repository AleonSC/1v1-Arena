// The sixth look, all of it: a neon city in the rain, for a recorded track.
'use strict';
{
  const ink = '#07060f', night = '#0c0a1c', tower = '#141030', edge = '#2b2160', cyan = '#19f0ff', pink = '#ff2a6d', amber = '#ffbe1a', white = '#e9fbff', violet = '#8b3dff', L = LOOKS.sector = {};
  // a neon tube: wide faint light, then the colour, then an almost white core
  const neon = (c, p, col, w = 4, k = 1) => { if (w < 2) return line(c, p, col, w * 1.3); const a = c.globalAlpha; if (w > 2.6) { c.globalAlpha = a * .13 * k; line(c, p, col, w * 5.5); } c.globalAlpha = a * .32 * k; line(c, p, col, w * 2.6); c.globalAlpha = a; line(c, p, col, w); if (w > 2.6) line(c, p, white, w * .32); };
  const bag = () => { const m = new Map(); return { add(col, a, b, d, e) { let p = m.get(col); if (!p) m.set(col, p = new Path2D()); p.moveTo(...a); p.lineTo(...b); p.lineTo(...d); p.lineTo(...e); p.closePath(); }, fill(c) { for (const [col, p] of m) fill(c, p, col); } }; };
  const glow = {}; const light = (c, x, y, r, col, a) => { const v = glow[col] ??= (() => { const v = document.createElement('canvas'); v.width = v.height = 128; const x = v.getContext('2d'), g = x.createRadialGradient(64, 64, 0, 64, 64, 64); g.addColorStop(0, col); g.addColorStop(.35, col + '66'); g.addColorStop(1, col + '00'); x.fillStyle = g; x.fillRect(0, 0, 128, 128); return v; })(); c.save(); c.globalAlpha *= a; c.globalCompositeOperation = 'lighter'; c.drawImage(v, x - r, y - r, r * 2, r * 2); c.restore(); };
  const seven = svg('M-46-62H46L6 62');

  const S2 = col => col === pink ? '#c4164f' : '#0f7f9c';
  const runner = (col, dark, trim) => ({ dark, trim2: trim, hem: col, trim: col,
    skin: '#c98f74', sleeve: '#241d4a', sleeve2: '#181334', leg: '#1b1738', leg2: '#110e26', line: ink, lw: 2, halo: col, haloW: 3, reach: 56, w: { a: [9, 8, 7], l: [11, 9, 8], hand: 6.6 }, vest: S2(col),
    shin(c, S, k, f) { part(c, S, limb([lerp(k[0], f[0], .15) + 4, lerp(k[1], f[1], .15)], [lerp(k[0], f[0], .5) + 4, lerp(k[1], f[1], .5)], [lerp(k[0], f[0], .8) + 4, lerp(k[1], f[1], .8)], 1.6, 1.6, 1.6), col, col, 0); },
    shoe: (c, S) => { part(c, S, svg('M-12-14H7C11-7 27-9 27 0V3H-13Z'), '#2f2760'); part(c, S, box(-13, 0, 40, 4, 1), col, col, 0); },
    behind(c, J, S, i) { const n = [Math.cos(J.lean), Math.sin(J.lean)]; part(c, S, poly(ribbon([J.hip[0] - n[0] * 6, J.hip[1] - 6], 6, 52, 12, 5, i.t, i.wind, 1.1, .3)), S.pass ? 0 : dark); },
    torso(c, J, S) {
      const [hx, hy] = J.hip, [sx, sy] = J.sh, n = [Math.cos(J.lean), Math.sin(J.lean)], q = (u, d) => [lerp(hx, sx, u) + n[0] * d, lerp(hy, sy, u) + n[1] * d];
      part(c, S, poly([q(1.24, -12), q(1.24, 9), q(.9, 16), q(.2, 14), q(-.2, 13), q(-.2, -14), q(.4, -15)]), '#241d4a'); part(c, S, poly([q(1.24, -12), q(1.24, 9), q(1.02, 13), q(1.02, -13)]), col); part(c, S, poly([q(.95, 4), q(.95, 8), q(-.18, 8), q(-.18, 4)]), trim, trim, 0); part(c, S, poly([q(.5, -14), q(.5, 1), q(.36, 1), q(.36, -14.5)]), col, col, 0);
    },
    head(c, S) { part(c, S, box(-6, 8, 12, 13), '#8f5d4c'); part(c, S, svg('M-14-9C-13-23 13-23 15-8L15-1L20 5L14 7L13 14L3 19L-10 14Z'), '#c98f74'); part(c, S, svg('M-4-8H21L19 2L3 4Z'), S.pass ? 0 : col); if (!S.pass) fill(c, svg('M4-6H18L17-3L5-2Z'), white); part(c, S, svg('M6 12C10 13 12 12 13 10'), 0, ink, 1.3); },
    hat(c, S) { part(c, S, svg('M-15 4C-22-22-6-34 10-28C24-26 20-12 15-10C2-16-6-10-8 6Z'), '#1b1738'); part(c, S, svg('M-12-6C-14-20-2-27 10-23'), 0, col, 2); },
    gun(c, S) { part(c, S, svg('M-24-2L-20 12H-11L-9-1Z'), '#2a2354'); part(c, S, svg('M-34-13L-26-18H8L14-13L52-12V-7L14-6L10 0H-32Z'), '#97a0c8'); part(c, S, svg('M14-4H50V0L16 1Z'), '#3b3370'); part(c, S, box(15, -6.5, 38, 2.6), col, col, 0); part(c, S, disc(3, -5, 9, 8), '#2a2354'); part(c, S, disc(3, -5, 4), trim, ink, 1); part(c, S, box(-14, -27, 12, 9, 1), S.pass ? 0 : col, ink, 1); }
  });

  Object.assign(L, {
    id: 'sector', name: 'Sector 7', music: 'Sector 7 Loop', what: 'A neon city in the rain, on your own track', song: SONGS.sector, font: '800 {}px "Tektur", "Arial Narrow", sans-serif', page: ['#0d0a20', white, pink], slant: -.03,
    ui: { ink, paper: white, strip: night, mark: cyan, note: amber, you: cyan, rival: pink, good: cyan, word: white, edge: ink, tierBg: amber, tierInk: ink }, tiers: ['Idle', 'Online', 'Boosted', 'Overclocked', 'Meltdown'],
    signs: ['ラーメン', 'ホテル', '酒場', '電脳', '薬', '質', 'カラオケ'],
    you: runner(cyan, '#0a4c66', amber), rival: runner(pink, '#6b0f3a', violet), bits: [pink, cyan, white, amber], shape: 'neon', cyl: ['#1a1538', ink, cyan, amber, white],
    target(c, h, G, i) { // a guard drone, held up by its own light
      const up = Math.sin(G.beat * Math.PI + i) * 3, col = i % 3 ? pink : violet; c.save(); c.globalAlpha = .2 + G.pulse * .16; fill(c, poly([[-9, -h + 18], [9, -h + 18], [34, 0], [-34, 0]]), col); c.restore(); neon(c, disc(0, 0, 32, 7), col, 2);
      light(c, 0, -h + up, 70, col, .5 + G.pulse * .4); move(c, 0, -h + up, () => {
        for (const s of [-1, 1]) { line(c, svg(`M${s * 20}-8L${s * 44}-22`), ink, 9); line(c, svg(`M${s * 20}-8L${s * 44}-22`), '#4a3f8c', 4); fill(c, disc(s * 44, -26, 19, 4.4), ink); line(c, disc(s * 44, -26, 18, 3.6), cyan, 2); }
        const b = svg('M-30-6L-15-25H15L30-6L18 22H-18Z'); line(c, b, ink, 9); fill(c, b, '#5a4bb0'); fill(c, svg('M-30-6L-15-25H15L30-6Z'), '#a99bf2'); neon(c, disc(0, -1, 14), col, 3.4); fill(c, disc(0, -1, 9 + G.pulse * 2), col); fill(c, disc(0, -1, 4), white);
      }, 1.2 + G.pulse * .12);
    },
    disc(c, r, G) { // a hologram of a target
      fill(c, disc(0, 0, r), 'rgba(9,7,24,.9)'); const col = [cyan, cyan, violet, violet, violet, pink, pink, pink, amber, amber];
      for (let i = 10; i > 0; i--) { const u = r * i / 10; if (i % 2 === 0) { c.save(); c.globalAlpha = .2; fill(c, disc(0, 0, u), col[10 - i]); c.restore(); } i % 5 && i > 1 ? line(c, disc(0, 0, u), col[10 - i], 2.4) : neon(c, disc(0, 0, u), col[10 - i], 5, .8 + G.pulse * .5); }
      for (let i = 0; i < 36; i++) at(c, [0, 0], i / 36 * TAU + G.beat * .04, () => line(c, svg(`M${r * 1.05} 0H${r * (i % 3 ? 1.09 : 1.15)}`), cyan, 3)); fill(c, disc(0, 0, r * .085), white);
      c.save(); c.globalAlpha = .1; for (let y = -r; y < r; y += r / 16) { const w = Math.sqrt(Math.max(0, r * r - y * y)); fill(c, box(-w, y, w * 2, r / 40), white); } c.restore();
    }
  });

  /* the place, through your own eyes */
  L.muzzle = [0, .012, 1.02];
  const ROW = (n, w, lo, hi, s) => { const q = [], win = new Path2D(); let x = -n * w / 2; for (let i = 0; i < n; i++) { const h = lo + rnd(i, s) * (hi - lo), ww = w * (.7 + rnd(i, s + 1) * .5), x0 = x + i * 0; q.push([x0, 0], [x0, -h], [x0 + ww * .3, -h], [x0 + ww * .3, -h - 16 * rnd(i, s + 3)], [x0 + ww * .55, -h - 16 * rnd(i, s + 3)], [x0 + ww * .55, -h], [x0 + ww, -h], [x0 + ww, 0]); for (let a = 8; a < ww - 9; a += 11) for (let b = 12; b < h - 4; b += 13) if (rnd(i * 31 + a, b + s) > .72) win.rect(x0 + a, -b, 5, 6); x += ww; } return [poly(q), win]; };
  let far, near; const koi = (c, x, y, k, t, dir) => { // a fish as long as a street, made of light
    const n = 16, sp = i => [-i * 26, Math.sin(t * 1.6 - i * .42) * (4 + i * 2.6)], wd = i => 46 * Math.sin(Math.min(1, (i + 1.1) / 6) * Math.PI / 2) * Math.pow(1 - i / (n + 1.5), .75); move(c, x, y, () => {
      const A = [], B = []; for (let i = 0; i < n; i++) { const [a, b] = sp(i); A.push([a, b - wd(i)]); B.unshift([a, b + wd(i)]); } const body = poly([[30, 0], ...A, ...B]), [tx, ty] = sp(n - 1), tail = poly([[tx + 12, ty], [tx - 96, ty - 66 + Math.sin(t * 1.6 - 7) * 22], [tx - 58, ty + 4], [tx - 90, ty + 62 + Math.sin(t * 1.6 - 7) * 22]]), fin = svg(`M-96 30C-120 90-170 ${110 + Math.sin(t * 2) * 16}-196 ${104 + Math.sin(t * 2) * 20}C-180 80-170 50-150 30Z`), top = svg('M-90-40C-130-92-210-84-236-52L-200-30Z');
      c.save(); c.globalAlpha = .2; for (const p of [body, tail, fin, top]) fill(c, p, cyan); c.globalAlpha = .34; for (const [i, r] of [[2, 30], [6, 34], [10, 22]]) { const [a, b] = sp(i); fill(c, disc(a, b - 8, r * 1.3, r * .8), pink); } c.globalAlpha = .75; for (const p of [tail, fin, top, body]) line(c, p, cyan, 3); for (let i = 3; i < n - 1; i++) { const [a, b] = sp(i), w = wd(i) * .72, p = new Path2D(); p.moveTo(a + 9, b - w); p.quadraticCurveTo(a - 9, b, a + 9, b + w); line(c, p, cyan, 1.3); } c.globalAlpha = 1; fill(c, disc(4, -12, 5), white); line(c, svg('M26 8C44 16 48 30 40 42M20 16C30 28 30 40 20 50'), cyan, 2); c.restore();
    }, k * dir, k); };
  L.sky = (c, V) => {
    const { W, G } = V, q = V.sun(), h = V.hz; L.now = G; far ??= ROW(46, 58, 40, 190, 3); near ??= ROW(34, 84, 20, 120, 8);
    const g = c.createLinearGradient(0, h - 430, 0, h); for (const [a, col] of [[0, '#070516'], [.35, '#1c0c45'], [.7, '#6a1468'], [.92, '#e0265f'], [1, '#ff7a3a']]) g.addColorStop(a, col); sheet(c, W, -M, h + 2, g); light(c, q[0], h - 30, 380, pink, .5 + G.pulse * .18);
    c.save(); c.translate(q[0], h + 3); fill(c, far[0], '#3d1360'); fill(c, far[1], '#ff6aa0'); c.restore();
    for (const s of [-1, 1]) for (let i = 0; i < 12; i++) { const u = fr(i / 12 + G.t * .035 + (s > 0 ? .04 : 0)), x = q[0] + (u - .5) * 1900 * s, y = h - 214 - s * 24 - Math.sin(u * 3) * 26; fill(c, box(x, y, 22, 3), s > 0 ? amber : cyan); fill(c, box(x + (s > 0 ? -5 : 24), y, 4, 3), white); }
    const kx = fr(G.t * .018 + .2); koi(c, q[0] - 1150 + kx * 2300, h - 236 + Math.sin(G.t * .5) * 20, .7, G.t, 1);
    // the tower the road runs to
    c.save(); c.translate(q[0], h + 3); fill(c, near[0], '#150c33'); fill(c, near[1], '#7be9ff'); fill(c, svg('M-104 0L-84-250H-40L-34-318H34L40-250H84L104 0Z'), ink); line(c, svg('M-104 0L-84-250H-40L-34-318H34L40-250H84L104 0'), violet, 3); for (let i = 0; i < 9; i++) fill(c, box(-78 + i * 2, -40 - i * 9, 5, 4), amber); line(c, svg('M0-318V-392'), ink, 5); fill(c, disc(0, -394, 4 + G.pulse * 4), pink); c.restore();
    light(c, q[0], h - 128, 200, pink, .5 + G.pulse * .4); move(c, q[0], h - 128, () => neon(c, seven, pink, 15, 1 + G.pulse * .8), .84 + G.pulse * .05);
    const f = c.createLinearGradient(0, h, 0, h + 400); for (const [a, col] of [[0, '#8a1c55'], [.1, '#3a1144'], [.4, '#130c2a'], [1, '#090716']]) f.addColorStop(a, col); sheet(c, W, h - 1, H + M, f);
  };
  const rail = (c, V, x, col) => { for (const [w, a] of [[.3, .12], [.14, .3], [.05, 1]]) { c.globalAlpha = a; fill(c, V.strip(x - w, x + w, .02), col); } c.globalAlpha = 1; fill(c, V.strip(x - .015, x + .015, .03), white); };
  const road = (c, V, x0, x1, col, me) => {
    fill(c, V.strip(x0, x1), 'rgba(9,7,22,.72)'); const q = V.sun(); c.save(); c.clip(V.strip(x0, x1)); // the seven, upside down in the wet
    if (me) { c.globalAlpha = .3 + V.G.pulse * .2; for (let i = 0; i < 9; i++) { const y = V.hz + 26 + i * 30, w = 60 + i * 11; fill(c, box(q[0] - w / 2 + Math.sin(V.G.t * 3 + i * 1.7) * 12, y, w, 9), pink); } c.globalAlpha = 1; } c.restore();
    V.rows(2.6, 60, (i, a, b) => { if (a < .3) return; const m = (x0 + x1) / 2, w = (x1 - x0) * .2, on = me && a < 9 && fr(V.G.beat / 4 - i / 4) < .25, p = poly([[m - w, a + .3], [m, a + .9], [m + w, a + .3], [m + w, a + .62], [m, a + 1.22], [m - w, a + .62]].map(([x, z]) => V.p(x, .01, z))); c.globalAlpha = on ? .55 + V.G.pulse * .45 : .22; fill(c, p, on ? amber : col); c.globalAlpha = 1; });
    rail(c, V, x0, col); rail(c, V, x1, col);
  };
  L.ground = (c, V) => {
    V.rows(3.7, 50, (i, a, b) => { for (const s of [0, 1, 2]) { if (rnd(i, s + 20) < .45 || a < .4) continue; const x = [-3.6, -.8, 6.8][s] + rnd(i, s) * 1.4, n = V.p(x, 0, a + 1), k = V.k(a + 1); c.globalAlpha = .16; fill(c, disc(n[0], n[1], k * (.7 + rnd(i, s + 5)), k * .7 * V.eye / (a + 1) * .55), [cyan, pink, violet][(i + s) % 3 < 0 ? 0 : (i + s) % 3]); c.globalAlpha = 1; } });
    road(c, V, 2.95, 5.9, pink); road(c, V, -2.4, 2.4, cyan, 1);
  };
  L.gap = 6.4; L.prop = (c, V, i, side, z) => {
    const x = side < 0 ? -4.4 : 7.8, o = side, P = V.G.pulse, h = 6 + rnd(i, side + 2) * 11, z1 = z + 6, zz = Math.max(z, .3), col = [cyan, pink, amber, violet][((i * 3 + side) % 4 + 4) % 4], alt = col === pink ? cyan : pink;
    fill(c, V.wall(x, 0, h, zz, z1), tower); // the side along the road: a lit shop below, windows above
    { const a = Math.max(zz, z + .7), b = z + 4.9; if (b > .4) { const s = V.wall(x, .25, 2.5, a, b); c.globalAlpha = .5; fill(c, s, col); c.globalAlpha = 1; line(c, s, col, clamp(V.k(a) * .03, 1, 7)); c.globalAlpha = .13; fill(c, V.floor(side < 0 ? x : x - 1.9, side < 0 ? x + 1.9 : x, a, b), col); c.globalAlpha = 1; for (let k = 1; k < 4; k++) { const w = z + .7 + k * 1.05; if (w > .4) fill(c, V.wall(x, .25, 2.5, w, w + .1), ink); } } }
    const wins = bag(); for (let q = 0; q < 4; q++) { const w = z + .5 + q * 1.4; if (w < .4) continue; for (let r = 0; r < h / 1.5 - 2.4; r++) if (rnd(i * 13 + q, r + side) > .5) { const A = V.p(x, 3.5 + r * 1.5, w); if (A[1] < -60) break; wins.add(rnd(i + q, r * 3) > .72 ? alt : '#4b3a9c', A, V.p(x, 4.1 + r * 1.5, w), V.p(x, 4.1 + r * 1.5, w + .95), V.p(x, 3.5 + r * 1.5, w + .95)); } } wins.fill(c);
    if (z < .6) return; const u = V.k(z), X0 = Math.min(x, x + o * 8), X1 = Math.max(x, x + o * 8); fill(c, V.face(X0, X1, 0, h, z), night); line(c, V.face(X0, X1, 0, h, z), edge, clamp(u * .03, 1, 4)); const fw = bag(); for (let q = 0; q < 4; q++) { const A = V.p(x + o * (.7 + q * 1.5), 1, z), w = o * .9 * u; if (A[0] < -200 || A[0] > V.W + 200) break; for (let r = 0; r < h / 1.5 - 1; r++) if (rnd(i * 7 + q, r) > .55) { const y = A[1] - r * 1.5 * u, d = .6 * u; fw.add(rnd(i, r + q) > .8 ? amber : '#3a2d80', [A[0], y], [A[0] + w, y], [A[0] + w, y - d], [A[0], y - d]); } } fw.fill(c);
    // the sign that sticks out over the pavement
    const t = L.signs[((i * 2 + (side > 0 ? 3 : 0)) % 7 + 7) % 7], n = t.length, S = 1.02, y0 = 3 + rnd(i, side + 9) * 1.4, a = V.p(x - o * .12, y0 + n * S + .3, z), b = V.p(x - o * 1.32, y0, z), sx = Math.min(a[0], b[0]), w = Math.abs(b[0] - a[0]), sh = b[1] - a[1], dead = rnd(i, side + 40) > .8 && fr(V.G.t * 7.3) > .6; if (sx > V.W + 200 || sx + w < -200) return;
    if (u > 14) light(c, sx + w / 2, a[1] + sh / 2, sh * .95, col, dead ? .1 : .34 + P * .2); const f = box(sx, a[1], w, sh); fill(c, f, ink); neon(c, f, dead ? edge : col, clamp(u * .045, 1.4, 9)); if (u > 9) { c.font = `400 ${u * .82}px "Dela Gothic One", sans-serif`; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillStyle = dead ? edge : col === amber ? amber : white; for (let k = 0; k < n; k++) { const ch = t[k], yy = a[1] + sh * (k + .5) / n + u * .03; if (ch === 'ー') { c.save(); c.translate(sx + w / 2, yy); c.rotate(Math.PI / 2); c.fillText(ch, 0, 0); c.restore(); } else c.fillText(ch, sx + w / 2, yy); } }
    if (!dead) { const g = V.p(x - o * .72, 0, z)[1], m = g + (g - b[1]) * .55; c.save(); c.globalAlpha = .2 + P * .1; for (let k = 0; k < 5; k++) fill(c, box(sx + Math.sin(V.G.t * 4 + k * 2 + i) * w * .12, m + k * sh * .12, w, sh * .075), col); c.restore(); }
    if (i % 3 === 0) V.stand(c, side < 0 ? -3.4 : 6.9, z, .0125, () => { fill(c, box(-26, -120, 52, 120), '#241d4a'); fill(c, box(-21, -112, 42, 62), alt); fill(c, box(-17, -108, 34, 54), 'rgba(7,6,15,.35)'); for (let k = 0; k < 6; k++) fill(c, box(-14 + k % 3 * 11, -104 + (k / 3 | 0) * 26, 7, 18, 2), [white, amber, pink][k % 3]); fill(c, box(-18, -40, 36, 6), ink); });
  };
  L.overGap = 23; L.over = (c, V, i, z) => { if (z < 1.6) return; const u = V.k(z), a = V.p(-4.4, 6.2, z), b = V.p(7.8, 6.2, z); // a gate across the street
    for (const y of [0, .3]) line(c, svg(`M${a[0]} ${a[1] - y * u}Q${(a[0] + b[0]) / 2} ${a[1] + (.7 - y) * u} ${b[0]} ${b[1] - y * u}`), ink, Math.max(1.5, u * .035)); const x = V.p(1.7, 5.2, z), w = u * 5, h = u * 1.25; if (((i % 2) + 2) % 2) return; light(c, x[0], x[1], w * .55, cyan, .25 + V.G.pulse * .2); const f = box(x[0] - w / 2, x[1] - h / 2, w, h); fill(c, f, 'rgba(7,6,15,.88)'); neon(c, f, cyan, clamp(u * .05, 1.4, 9)); if (u > 8) { c.font = `400 ${u * .84}px "Dela Gothic One", sans-serif`; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillStyle = white; c.fillText('第', x[0] - u * 1.5, x[1] + u * .03); c.fillText('七', x[0], x[1] + u * .03); c.fillText('区', x[0] + u * 1.5, x[1] + u * .03); } };
  L.air = (c, V) => { // rain, coming at you faster the faster you run
    const { W, G } = V, p = new Path2D(), v = V.g.me.vs || 0, x0 = V.cx, y0 = V.hz - 260; for (let i = 0; i < 90; i++) { const u = fr(rnd(i, 1) + G.t * (.9 + rnd(i, 2) * .7)), x = (rnd(i + Math.floor(rnd(i, 1) + G.t * (.9 + rnd(i, 2) * .7)) * 7, 3) * 1.3 - .15) * W, y = u * (H + 160) - 120, l = 34 + v * 3, dx = (x - x0) / W * (.35 + v * .05), n = Math.hypot(dx, 1); p.moveTo(x + dx * (y - y0) * .5, y); p.lineTo(x + dx * (y - y0) * .5 + dx / n * l, y + l / n); } c.save(); c.globalAlpha = .3; line(c, p, '#a9dcff', 1.7); c.restore(); };
  // a block with its left side, top and back showing. w, y: [back, front] half widths and [low, high] at both ends
  const slab = (c, S, T, z0, z1, w, lo, hi, top, side, back, ch = .3) => { const [a, b] = w, [l0, l1] = lo, [h0, h1] = hi, k = 1 - ch; part(c, S, quad(T(-a, l0, z0), T(-a, lerp(l0, h0, .62), z0), T(-b, lerp(l1, h1, .62), z1), T(-b, l1, z1)), side); part(c, S, quad(T(-a, lerp(l0, h0, .62), z0), T(-a * k, h0, z0), T(-b * k, h1, z1), T(-b, lerp(l1, h1, .62), z1)), top[1]); part(c, S, quad(T(-a * k, h0, z0), T(a * k, h0, z0), T(b * k, h1, z1), T(-b * k, h1, z1)), top[0]); if (back) part(c, S, poly([T(-a, l0, z0), T(-a, lerp(l0, h0, .62), z0), T(-a * k, h0, z0), T(a * k, h0, z0), T(a, lerp(l0, h0, .62), z0), T(a, l0, z0)]), back); };
  L.gun = (c, S, T) => { // a rail rifle: split barrel, a drum of six cells, a sight made of light
    const g = L.now, P = g?.pulse || 0, hot = L.heat || 0, col = S.trim, hull = ['#cfd6ee', '#97a0c8'], dark = ['#3b3370', '#2a2354'], steel = { ...S, skin: '#c3cfe2', sleeve: '#66739a', hem: col }, glowing = (p, k, w = 14) => { if (S.pass) return; c.save(); c.globalAlpha = .26 + hot * .3; line(c, p, k, w + P * 8 + hot * 20); c.restore(); fill(c, p, k); };
    part(c, S, pipe(T, [[-.02, -.085, .44], [-.12, -.17, .3], [-.42, -.38, .02]], [.045, .055, .085]), steel.sleeve); part(c, S, pipe(T, [[-.075, -.13, .365], [-.11, -.165, .315]], [.05, .054]), col); part(c, S, pipe(T, [[-.075, -.13, .365], [-.012, -.075, .47]], [.04, .046]), steel.skin);
    // barrel: two jaws with the shot charging between them
    slab(c, S, T, .3, .9, [.05, .036], [-.075, -.048], [-.03, -.018], dark, '#211a45', 0, .1); part(c, S, pipe(T, [[0, .004, .28], [0, .004, .95]], [.04, .032]), ink); glowing(pipe(T, [[0, .004, .28], [0, .004, .96]], [.034, .027]), hot > .3 ? white : col, 18); if (!S.pass) for (let i = 0; i < 5; i++) { const z = .36 + fr(i / 5 + (g?.beat || 0) / 2) * .56; fill(c, pipe(T, [[0, .004, z], [0, .004, z + .02]], .02), white); }
    for (const s of [1, -1]) { const X = (x, y, z) => T(x + s * lerp(.042, .034, clamp((z - .3) / .6)), y, z); slab(c, S, X, .28, .9, [.017, .013], [.022, .017], [.066, .046], hull, '#6f78a6', 0, .35); part(c, S, plate(X, [[-.012, .9], [-.004, 1.02], [.006, 1.02], [.012, .9]], .034), col); for (let i = 0; i < 3; i++) part(c, S, plate(X, [[-.011, .5 + i * .11], [-.011, .53 + i * .11], [.011, .53 + i * .11], [.011, .5 + i * .11]], .058), ink, ink, 0); }
    for (const z of [.46, .7]) part(c, S, pipe(T, [[-.056, .03, z], [-.03, .07, z], [.03, .07, z], [.056, .03, z]], .009), dark[0]);
    // four steel fingers around it from below
    for (let i = 0; i < 4; i++) part(c, S, pipe(T, [[-.03, -.085, .4 + i * .031], [-.074, -.045, .4 + i * .031], [-.062, -.002, .4 + i * .031]], .0145), steel.skin); if (!S.pass) for (let i = 0; i < 4; i++) fill(c, pipe(T, [[-.0745, -.044, .4 + i * .031], [-.0735, -.036, .4 + i * .031]], .004), col);
    // the drum, turning one cell for every shell
    part(c, S, hoop(T, .27, .1, -.005), ink); part(c, S, pipe(T, [[0, -.005, .26], [0, -.005, .13]], .095), dark[1]); for (let i = 0; i < 6; i++) { const a = (i + .5) / 6 * TAU + (g?.beat || 0) * .26, x = Math.cos(a) * .082, y = Math.sin(a) * .082 - .005; if (y < -.05) continue; part(c, S, pipe(T, [[x, y, .25], [x, y, .14]], .021), ink); glowing(pipe(T, [[x, y, .235], [x, y, .155]], .011), amber, 8); } part(c, S, hoop(T, .125, .1, -.005), hull[1]); part(c, S, hoop(T, .122, .08, -.005), dark[0]);
    // body
    slab(c, S, T, -.26, .12, [.052, .06], [-.075, -.07], [.05, .062], hull, '#7a83b3', dark[1]); part(c, S, quad(T(-.0565, -.045, -.2), T(-.0565, .0, -.18), T(-.0615, .004, .08), T(-.0615, -.045, .08)), dark[0]); if (!S.pass) { glowing(quad(T(-.058, -.03, -.17), T(-.058, -.02, -.17), T(-.062, -.018, .06), T(-.062, -.028, .06)), col, 6); } part(c, S, plate(T, [[-.02, -.24], [-.022, .1], [.022, .1], [.02, -.24]], .0665), dark[0]); for (let i = 0; i < 6; i++) part(c, S, plate(T, [[-.017, -.215 + i * .05], [-.017, -.195 + i * .05], [.017, -.195 + i * .05], [.017, -.215 + i * .05]], .068), ink, ink, 0); if (!S.pass) glowing(poly([T(-.026, -.03, -.262), T(-.026, .02, -.262), T(.026, .02, -.262), T(.026, -.03, -.262)]), hot > .3 ? white : amber, 6);
    // the sight: a pane of light in a frame
    const y0 = .058, y1 = .142, zs = .04, pane = quad(T(-.042, y0 + .01, zs), T(-.036, y1, zs), T(.036, y1, zs), T(.042, y0 + .01, zs)); for (const x of [-.036, .036]) part(c, S, pipe(T, [[x * .8, .055, zs - .05], [x, y0 + .02, zs]], .009), dark[0]); if (!S.pass) { c.save(); c.globalAlpha = .2; fill(c, pane, cyan); c.restore(); neon(c, pane, col, 3.2); const q = T(0, .104, zs), k = q[2]; line(c, disc(q[0], q[1], k * .015), amber, 2.4); fill(c, disc(q[0], q[1], k * .004), white); } else part(c, S, pane, 0);
    // your own hand on the grip
    part(c, S, pipe(T, [[0, -.06, -.17], [.006, -.19, -.23]], .034), dark[1]); part(c, S, pipe(T, [[.07, -.2, -.29], [.4, -.42, -.42]], [.06, .1]), S.sleeve); part(c, S, pipe(T, [[.045, -.17, -.262], [.085, -.205, -.3]], [.052, .062]), S.hem); part(c, S, pipe(T, [[.02, -.115, -.21], [.045, -.165, -.255]], [.043, .046]), S.skin); for (let i = 0; i < 3; i++) part(c, S, pipe(T, [[.03, -.1 - i * .03, -.2 - i * .012], [-.036, -.1 - i * .03, -.178 - i * .012], [-.034, -.102 - i * .03, -.215 - i * .012]], .0155), S.skin); part(c, S, pipe(T, [[.04, -.075, -.225], [-.02, -.064, -.235], [-.054, -.06, -.17]], .0155), S.skin);
  };
  // one energy cell. len: how much of its side you see, 0 is straight from behind. dead: 0..1, gone dark
  const cell = (c, x, y, r, a, len, dead = 0) => {
    const e = [x + Math.cos(a) * len, y + Math.sin(a) * len], q = r * (1 - len / 500), body = limb([x, y], [(x + e[0]) / 2, (y + e[1]) / 2], e, r, (r + q) / 2, q), hot = dead ? '#4a3f6c' : amber, k = u => [lerp(x, e[0], u), lerp(y, e[1], u)]; if (!dead) light(c, ...k(.5), r * 3 + len * .5, amber, .55);
    line(c, body, ink, 9); fill(c, body, '#2f2760'); if (len > 8) { fill(c, limb(k(.24), k(.5), k(.76), r * .97, r * .95, q * .97), hot); fill(c, limb(k(.28), k(.5), k(.72), r * .34, r * .33, r * .32), dead ? '#6a5d92' : '#fff2c9'); fill(c, disc(...e, q * .96), '#66739a'); fill(c, disc(...e, q * .6), '#3b3370'); }
    line(c, disc(x, y, r), ink, 4); fill(c, disc(x, y, r), '#c3cfe2'); fill(c, disc(x, y, r * .74), ink); fill(c, disc(x, y, r * .58), hot); if (!dead) fill(c, disc(x, y, r * .27), white);
  };
  L.cells = (c, g, { R, cx, cy, kick }) => { // no hands: the cells circle the drum, line up with the hole and snap in on the beat
    const { me, now, spb } = g, r = R * .24, shut = me.phase === 'shut', spin = shut ? (now - me.shot) ** 2 * 16 : 0, P = g.G.pulse, hole = i => { const a = -Math.PI / 2 + i * TAU / 6 - me.rot + spin; return [cx + Math.cos(a) * R * .6, cy + Math.sin(a) * R * .6]; };
    const last = me.notes.filter(n => n.done && n.q > 0 && n.at).at(-1), age = last ? now - last.at : 9, two = last?.q === 3 && age < .15 && me.shells > 1;
    // where a cell floats, s beats before its turn, on either side
    const orbit = (s, side = 1, w = 0) => { const a = -Math.PI / 2 - side * (.55 + s * .64), d = R * (1.46 + .05 * Math.sin(now * 2.3 + w * 2)); return [cx + Math.cos(a) * d, cy + Math.sin(a) * d + Math.sin(now * 3.1 + w * 1.7) * 7]; };
    light(c, cx, cy, R * 1.9, violet, .4 + P * .2); c.save(); c.globalAlpha = .3; c.setLineDash([3, 13]); c.lineDashOffset = -now * 40; c.strokeStyle = cyan; c.lineWidth = 2.5; c.stroke(disc(cx, cy, R * 1.46)); c.restore();
    move(c, cx, cy, () => { line(c, disc(0, 0, R), ink, 20); fill(c, disc(0, 0, R), '#1a1538'); neon(c, disc(0, 0, R), cyan, 7, 1 + kick * 2); for (let i = 0; i < 6; i++) { const a = -Math.PI / 2 + (i + .5) * TAU / 6 - me.rot + spin; at(c, [0, 0], a, () => { fill(c, svg(`M${R * .5}-9L${R * .9}-16V16L${R * .5} 9Z`), '#3b3370'); fill(c, box(R * .84, -11, 5, 22), i < me.shells ? amber : '#5a4bb0'); }); } fill(c, disc(0, 0, R * .2), '#3b3370'); line(c, disc(0, 0, R * .2), cyan, 3); word(c, L, me.shells, 0, 3, R * .24, white, 0); }, 1 + kick * .12);
    for (let i = 0; i < 6; i++) { const [x, y] = hole(i), full = i < me.shells && !(two && i === me.shells - 1); if (full) cell(c, x, y, r, 0, 0); else { fill(c, disc(x, y, r), ink); line(c, disc(x, y, r), '#5a4bb0', 4); } }
    if (me.phase === 'reload') { const [x, y] = hole(me.shells); neon(c, disc(x, y, r + 11 + P * 7), amber, 5); }
    // the snap: a ring, sparks and a white flash
    if (age < .28 && !shut || shut && age < .28) { const u = age / .28, i = me.shells - (last.q === 3 ? 2 : 1); for (const j of last.q === 3 && age > .1 ? [i, i + 1] : [i]) { const [x, y] = hole(j), v = j > i ? clamp((age - .1) / .18) : u; c.save(); c.globalAlpha = 1 - v; fill(c, disc(x, y, r * (1.1 - v * .5)), white); neon(c, disc(x, y, r * (1.1 + ease(v) * 1.5)), last.q === 3 ? amber : cyan, 7 * (1 - v) + 2); for (let k = 0; k < 9; k++) at(c, [x, y], k / 9 * TAU + j, () => line(c, svg(`M${r * (1.2 + v * 1.4)} 0H${r * (1.5 + v * 2)}`), k & 1 ? amber : white, 4)); c.restore(); } }
    if (two) { const u = ease(age / .15), [x, y] = hole(me.shells - 1), o = orbit(0, -1); cell(c, lerp(o[0], x, u), lerp(o[1], y, u), r * lerp(1.35, 1, u), -Math.PI / 4, 70 * (1 - u)); }
    // dropped: it goes dark and tumbles away
    for (const n of me.notes) if (n.done && n.q === 0 && now - n.at < .9) { const v = now - n.at, [x, y] = hole(me.shells); c.save(); c.globalAlpha = clamp((.9 - v) * 3) * (v < .3 && fr(v * 16) < .4 ? .4 : 1); cell(c, x - v * 230, y - Math.sin(v * 2.6) * 70 + v * v * 260, r, v * 7, 72, 1); c.restore(); }
    if (me.phase !== 'reload') return; const IN = .5;
    for (const n of [...me.notes].reverse()) { if (n.done) continue; const s = (n.t - now) / spb, w = n.b * 1.3; if (s > 3.7) continue; const u = clamp(1 - s / IN), o = orbit(Math.max(0, s - IN), 1, w), [x, y] = hole(me.shells), go = ease(clamp(u / .6)), push = clamp((u - .6) / .4) ** 2, a0 = Math.sin(now * 1.4 + w) * .5 - .9; c.save(); c.globalAlpha = clamp((3.7 - s) * 2);
      if (u > 0) { c.save(); c.globalAlpha *= .35 * go; fill(c, poly([[x - r, y], [x + r, y], [lerp(o[0], x, go) + r * .5, lerp(o[1], y - r * 1.1, go)], [lerp(o[0], x, go) - r * .5, lerp(o[1], y - r * 1.1, go)]]), amber); c.restore(); }
      cell(c, lerp(o[0], x, go), lerp(o[1], y - r * 1.1 * (1 - push), go), r * lerp(lerp(.8, 1.45, go), 1, push), lerp(a0, -Math.PI / 2, go), lerp(56, lerp(58, 0, push), go)); c.restore(); }
  };
  L.rear = (c, S) => { part(c, S, box(-7, -8, 14, 18), '#8f5d4c'); part(c, S, disc(0, -14, 16, 17), '#1b1738'); part(c, S, box(-17, -18, 34, 6, 2), S.trim, S.trim, 0); part(c, S, svg('M-17 2H17L21 14H-21Z'), S.trim); };
}
