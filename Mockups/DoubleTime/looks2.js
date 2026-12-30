'use strict';
/* ---------- 4. Orchestra: you run through the printed music itself ---------- */
{
  const paper = '#fbf6e9', ink = '#16130f', grey = '#8f877a', pale = '#d9d1bf', blue = '#1c4fc4', red = '#c81e2b', far = '#cfc6b2', near = '#aea592';
  const hatch = {}; const hatched = (c, col, gap = 6, a = -.9) => hatch[col + gap] ??= (() => { const v = document.createElement('canvas'); v.width = v.height = gap * 4; const x = v.getContext('2d'); x.strokeStyle = col; x.lineWidth = 2; x.beginPath(); for (let i = -4; i < 8; i++) { x.moveTo(i * gap, gap * 4); x.lineTo(i * gap + gap * 4, 0); } x.stroke(); const p = c.createPattern(v, 'repeat'); p.setTransform(new DOMMatrix().scale(.5)); return p; })();
  const glyph = (c, s, x, y, z, col = ink) => { c.font = `${z}px "Noto Music", "Segoe UI Symbol", serif`; c.fillStyle = col; c.textAlign = 'center'; c.textBaseline = 'alphabetic'; c.fillText(s, x, y); };
  const gent = (coat, dark) => ({ dark, hem: '#fbf6e9',
    skin: paper, sleeve: coat, sleeve2: dark, leg: paper, leg2: pale, line: ink, lw: 2, reach: 54, w: { a: [7.5, 6.5, 6], l: [10, 7.5, 5.5], hand: 5.6 },
    behind(c, J, S, i) { const n = [Math.cos(J.lean), Math.sin(J.lean)]; for (const k of [-9, -3]) part(c, S, poly(ribbon([J.hip[0] + n[0] * k, J.hip[1] - 8], 6, 62, 9, 4, i.t, i.wind, 1.1, .35)), S.pass ? 0 : dark); },
    shoe: (c, S) => { part(c, S, svg('M-6-8H6C8-4 22-5 21 1L-2 1L-3 4H-7Z'), ink); part(c, S, box(3, -9, 6, 5), paper, ink, 1); },
    torso(c, J, S) {
      const [hx, hy] = J.hip, [sx, sy] = J.sh, n = [Math.cos(J.lean), Math.sin(J.lean)], q = (u, d) => [lerp(hx, sx, u) + n[0] * d, lerp(hy, sy, u) + n[1] * d];
      part(c, S, poly([q(1.1, -11), q(1.1, 8), q(.75, 15), q(.2, 11), q(-.12, 10), q(-.12, -12), q(.4, -12)]), coat); part(c, S, poly([q(1.08, 1), q(1.08, 9), q(.75, 15.5), q(.12, 11), q(.5, 7)]), paper, ink, 1.2); for (const u of [.3, .5, .7]) part(c, S, disc(...q(u, 6), 1.6), ink, ink, 0);
      if (!S.pass) fill(c, poly([q(1, -10), q(.9, -4), q(-.1, -5), q(-.1, -12), q(.4, -12)]), hatched(c, ink, 6)); part(c, S, svg(`M${sx + 4} ${sy - 5}c12 0 14 8 10 12c5 2 4 9-1 9c-5 0-9-8-9-21z`), paper, ink, 1.4);
    },
    head(c, S, i) {
      part(c, S, box(-5, 8, 10, 13), paper); part(c, S, svg('M-10-14L12-14L15-4L21 4L14 6L14 14L4 18L-8 13Z'), paper); part(c, S, svg('M7-5L14-6M8-2.6H13'), 0, ink, 1.2); part(c, S, svg('M7 11L13 10'), 0, ink, 1);
      part(c, S, svg('M14-14C12-28-12-30-17-16C-22-12-20 0-17 4C-14 8-6 8-5 2L-4-7C2-7 8-8 14-14Z'), paper); for (const y of [-2, 4]) part(c, S, svg(`M-17 ${y}C-14 ${y + 5}-8 ${y + 5}-5 ${y}`), 0, ink, 1); part(c, S, svg('M-15 6L-24 2L-23 14L-15 9L-19 22L-12 20Z'), ink, ink, 0);
    },
    hat(c, S) { part(c, S, svg('M-24-14C-16-20-8-34 4-33C12-32 18-22 27-17C16-14-10-12-24-14Z'), ink); part(c, S, svg('M-20-15C-10-18 12-19 23-17'), 0, coat, 1.6); },
    gun(c, S) {
      part(c, S, svg('M-36-7C-38-19-26-20-20-15C-14-21-2-17 0-7C-2 3-14 7-20 1C-26 6-38 5-36-7Z'), '#fff'); if (!S.pass) fill(c, svg('M-36-7C-38 5-26 6-20 1C-14 7-2 3 0-7Z'), hatched(c, ink, 5)); part(c, S, svg('M-19-12C-22-8-16-6-19-2'), 0, ink, 1); part(c, S, box(-14, -9, 50, 4.6), ink); part(c, S, svg('M34-10C44-14 52-9 50-3C48 1 43-1 44-5L34-4Z'), paper); part(c, S, svg('M-42-17L58-13'), 0, ink, 1.5); part(c, S, svg('M-42-14L58-11'), 0, grey, .8);
    }
  });
  LOOKS.orchestra = {
    hatch: hatched, maestro(c, G) { const a = Math.sin(G.beat * Math.PI), a2 = Math.cos(G.beat * Math.PI); const col = hatched(c, '#a59c8a', 7), arm = (s, u) => limb([s * 78, 236], [s * (190 + u * 10), 210 - u * 46], [s * (170 + u * 70), 104 - u * 70], 34, 25, 17);
      const body = svg('M-96 470C-130 330-120 226-60 206L-24 196V160H24V196L60 206C120 226 130 330 96 470Z'), bits = [arm(-1, a2), arm(1, a), body, disc(0, 116, 52, 60), svg('M-60 120C-80 40-30 18 4 30C50 14 84 60 62 124C54 92 40 74 8 72C-24 74-50 88-60 120Z')];
      for (const p of bits) line(c, p, '#a59c8a', 5); for (const p of bits) { fill(c, p, paper); fill(c, p, col); } fill(c, disc(-170 - a2 * 70, 100 - a2 * 70, 20), paper); line(c, disc(-170 - a2 * 70, 100 - a2 * 70, 20), '#a59c8a', 2.4); line(c, svg(`M${170 + a * 70} ${104 - a * 70}l${70 + a * 30} ${-90 - a * 30}`), ink, 4); fill(c, svg('M-30 206L0 224L30 206L30 238L0 224L-30 238Z'), paper); line(c, svg('M-30 206L0 224L30 206L30 238L0 224L-30 238Z'), '#a59c8a', 2.4); }, name: 'Mountain King', music: 'Orchestra', what: 'You run through the printed music, and it speeds up', song: SONGS.orchestra, font: 'italic 900 {}px "Playfair Display", Didot, Georgia, serif', page: [paper, ink, red], slant: 0,
    ui: { ink, paper, strip: paper, mark: ink, note: ink, you: blue, rival: red, good: ink, word: ink, edge: paper, tierBg: ink, tierInk: paper }, tiers: ['Largo', 'Andante', 'Allegro', 'Vivace', 'Presto'],
    you: gent(blue, '#12368a'), rival: gent(red, '#8c121c'), bits: [ink, ink, grey, ink], shape: 'ink',
    target(c, h, G, i, r) { const up = h < 110; move(c, 0, -h, () => { fill(c, box(up ? 21 : -25, up ? -104 : 4, 4.6, 100), ink); if (i % 2) fill(c, up ? svg('M23-104C27-80 52-76 42-44C42-62 30-68 23-72Z') : svg('M-23 104C-19 80 6 76-4 44C-4 62-16 68-23 72Z'), ink); move(c, 0, 0, () => { fill(c, disc(0, 0, 27, 19), ink); fill(c, disc(-7, -6, 8, 4), 'rgba(251,246,233,.35)'); }, 1, 1, -.36); }, 1 + G.pulse * .07); },
    disc(c, r, G) {
      line(c, disc(0, 0, r * 1.07), ink, 5); fill(c, disc(0, 0, r * 1.07), paper); fill(c, disc(0, 0, r), '#fff'); fill(c, disc(0, 0, r), hatched(c, '#bdb4a2', 6));
      for (let i = 9; i > 0; i--) { if (i % 3 === 0) { fill(c, disc(0, 0, r * i / 10), i === 6 ? hatched(c, ink, 8) : paper); } line(c, disc(0, 0, r * i / 10), ink, i % 3 ? 1.4 : 4); } line(c, disc(0, 0, r), ink, 4);
      for (let i = 0; i < 28; i++) at(c, [0, 0], i / 28 * TAU, () => line(c, svg(`M${r * 1.01} 0H${r * 1.06}`), ink, 2.4)); fill(c, disc(0, 0, r * .3), paper); for (let i = 1; i < 3; i++) line(c, disc(0, 0, r * i / 10), ink, 1.4); fill(c, disc(0, 0, r * .1), red);
      const p = new Path2D(); for (let i = 0; i < 40; i++) { const a = i / 40 * TAU + rnd(i) * .1, u = r * (.32 + rnd(i, 1) * .1), v = r * (.62 + rnd(i, 2) * .3); p.moveTo(Math.cos(a) * u, Math.sin(a) * u); p.lineTo(Math.cos(a) * v, Math.sin(a) * v); } line(c, p, 'rgba(22,19,15,.35)', 1.2);
    },
    cyl: [paper, paper, ink, ink, red]
  };
}

/* ---------- 5. Jungle: stickers, speakers and acid yellow, around 1996 ---------- */
{
  const acid = '#f4ee1c', ink = '#120f1c', pink = '#ff3f9b', cyan = '#17c3e6', white = '#ffffff', blue = '#2b5cff', red = '#ff3a2f', lime = '#4fd63c';
  const O = (c, p, col, w = 5) => { line(c, p, ink, w * 2); fill(c, p, col); };
  const cone = (c, r, G, col, w = 5) => { const k = 1 + G.pulse * .08; O(c, disc(0, 0, r), ink, w); fill(c, disc(0, 0, r * .9), '#3a3550'); fill(c, disc(0, 0, r * .78), col); fill(c, disc(r * .05, r * .06, r * .58 * k), ink); fill(c, disc(0, 0, r * .52 * k), '#3a3550'); fill(c, disc(0, 0, r * .3 * k), col); fill(c, disc(-r * .09, -r * .1, r * .1), white); };
  const raver = (hood, dark, trim) => ({ dark, trim2: trim, hem: dark,
    skin: '#e9a777', sleeve: hood, sleeve2: dark, leg: '#2c2842', leg2: ink, line: ink, lw: 3, halo: white, haloW: 8, reach: 56, w: { a: [10, 9.5, 9], l: [12, 12, 13], hand: 7.5 },
    shin(c, S, k, f) { part(c, S, limb([lerp(k[0], f[0], .1) + 5, lerp(k[1], f[1], .1)], [lerp(k[0], f[0], .5) + 5, lerp(k[1], f[1], .5)], [lerp(k[0], f[0], .85) + 5, lerp(k[1], f[1], .85)], 2, 2, 2), trim, trim, 0); },
    shoe: (c, S) => { part(c, S, svg('M-13-15H7C10-8 28-10 28 0V4H-14Z'), white); part(c, S, box(-14, 0, 42, 6, 2), trim); part(c, S, svg('M-6-14L6-13L16-5L4-5Z'), hood, ink, 0); },
    torso(c, J, S) {
      const [hx, hy] = J.hip, [sx, sy] = J.sh, n = [Math.cos(J.lean), Math.sin(J.lean)], q = (u, d) => [lerp(hx, sx, u) + n[0] * d, lerp(hy, sy, u) + n[1] * d];
      part(c, S, poly([q(1.1, -14), q(1.1, 11), q(.7, 19), q(0, 17), q(-.24, 15), q(-.24, -16), q(.3, -19), q(.8, -18)]), hood); part(c, S, poly([q(.52, -18), q(.52, 18), q(.3, 17.6), q(.3, -18.6)]), trim, trim, 0); part(c, S, poly([q(-.08, -17), q(-.08, 16), q(-.24, 15), q(-.24, -16)]), dark, dark, 0);
      part(c, S, svg(`M${sx - 18} ${sy - 4}C${sx - 28} ${sy + 12} ${sx - 14} ${sy + 20} ${sx - 6} ${sy + 8}Z`), dark);
    },
    head(c, S) { part(c, S, box(-7, 8, 13, 14), '#c98659'); part(c, S, svg('M-15-8C-15-24 14-24 16-8L16-1L21 5L15 7L14 14L3 19L-10 14Z'), '#e9a777'); part(c, S, svg('M0-10H19L18 0C12 5 4 4 0 0Z'), trim); part(c, S, svg('M4-8L10-8L7-1L3-2Z'), white, white, 0); part(c, S, svg('M6 11C10 12 13 11 14 9'), 0, ink, 1.4); },
    hat(c, S) { part(c, S, svg('M-17-10C-19-30 14-34 17-13L30-11C32-7 26-7 16-8Z'), hood); part(c, S, svg('M-10-24C-6-36 8-34 8-25'), 0, ink, 4); part(c, S, svg('M-8-26C-2-31 6-30 8-24'), 0, ink, 3); part(c, S, disc(-6, 0, 10, 11.5), ink); part(c, S, disc(-6, 0, 6, 7.5), trim); },
    gun(c, S) {
      part(c, S, box(-18, -20, 44, 26, 5), dark); part(c, S, box(-12, -16, 24, 13, 2), white); part(c, S, disc(-6, -9.5, 3.4), ink, ink, 0); part(c, S, disc(6, -9.5, 3.4), ink, ink, 0); part(c, S, svg('M24-15L46-27V13L24 1Z'), trim); part(c, S, disc(48, -7, 7, 21), ink); part(c, S, disc(49, -7, 4.6, 15), '#3a3550', ink, 0); part(c, S, disc(50, -7, 2.4, 6), trim, ink, 0); part(c, S, svg('M-14-20L-20-42'), 0, ink, 2.4); part(c, S, disc(-20, -42, 4), trim); part(c, S, box(-4, 5, 9, 10, 2), ink);
    }
  });
  let dots; const tone = c => dots ??= (() => { const v = document.createElement('canvas'); v.width = v.height = 32; const x = v.getContext('2d'); x.fillStyle = '#fff'; for (const [a, b] of [[8, 8], [24, 24]]) x.fill(disc(a, b, 6.4)); const p = c.createPattern(v, 'repeat'); p.setTransform(new DOMMatrix().scale(.55)); return p; })();
  LOOKS.jungle = {
    cone, tone, name: 'Jungle', music: 'Drum and bass', what: 'Stickers and speaker stacks, around 1996', song: SONGS.jungle, font: '400 {}px "Dela Gothic One", "Archivo Black", Impact, sans-serif', page: [acid, ink, pink], slant: -.08,
    ui: { ink, paper: white, strip: ink, mark: acid, note: acid, you: blue, rival: red, good: white, word: white, edge: ink, tierBg: pink, tierInk: white, gap: ink }, tiers: ['Dub', 'Boom bap', 'House', 'Jungle', 'Gabber'],
    you: raver(blue, '#1c3cb8', cyan), rival: raver(red, '#b81f18', acid), bits: [pink, cyan, acid, white], shape: 'ring',
    target(c, h, G, i) { const col = [pink, cyan, lime][i % 3]; O(c, box(-4, -h + 20, 8, h - 20), white, 3); O(c, svg('M-24 2C-20-14 20-14 24 2Z'), ink, 2); move(c, 0, -h, () => { line(c, box(-34, -34, 68, 68, 12), white, 18); O(c, box(-34, -34, 68, 68, 12), col, 4); move(c, 0, 5, () => cone(c, 22, G, acid, 2)); for (const s of [-1, 1]) { fill(c, disc(s * 13, -22, 7), white); fill(c, disc(s * 13 - 2, -21, 3.6), ink); line(c, svg(`M${s * 4}-29L${s * 21}-34`), ink, 4); } }, 1 + G.pulse * .12, 1 - G.pulse * .08, Math.sin(G.beat * Math.PI + i) * .1); },
    disc(c, r, G) {
      line(c, box(-r * 1.1, -r * 1.1, r * 2.2, r * 2.2, r * .2), white, 34); O(c, box(-r * 1.1, -r * 1.1, r * 2.2, r * 2.2, r * .2), pink, 7); for (const a of [-1, 1]) for (const b of [-1, 1]) O(c, disc(a * r * .96, b * r * .96, r * .055), white, 3);
      O(c, disc(0, 0, r), ink, 5); const col = ['#3a3550', '#4a4468', '#4a4468', cyan, cyan, ink, ink, '#3a3550', acid, acid]; for (let i = 10; i > 0; i--) { fill(c, disc(0, 0, r * i / 10 * (i < 8 ? 1 + G.pulse * .015 : 1)), col[10 - i]); line(c, disc(0, 0, r * i / 10), 'rgba(18,15,28,.55)', 2); }
      fill(c, disc(0, 0, r * .1), red); const p = new Path2D(); p.arc(0, 0, r * .86, 3.5, 4.5); line(c, p, 'rgba(255,255,255,.5)', r * .05);
    },
    cyl: [ink, '#3a3550', white, acid, pink]
  };
}
for (const [k, l] of Object.entries(LOOKS)) l.id = k;
