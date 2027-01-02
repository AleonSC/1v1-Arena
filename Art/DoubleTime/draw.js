// Draws the two pictures Double Time's street needs: the letters of its neon signs and the fish made of light.
//   node Art/DoubleTime/draw.js <folder>
// folder: where the font is, for instance @fontsource/dela-gothic-one unpacked. Dela Gothic One, SIL Open Font License 1.1.
// Red: the letter, or the fish's lines. Green: its glow, or the fish's skin. Blue: the fish's spots. The game brings the colours.
'use strict';
const fs = require('fs'), path = require('path'), { chromium } = require('playwright');
const LETTERS = 'ラーメンホテル酒場電脳薬質カオケ第七区', out = path.join(__dirname, '../../Assets/Resources/DoubleTime');
(async () => {
  const from = process.argv[2], css = fs.readFileSync(path.join(from, 'japanese-400.css'), 'utf8') + fs.readFileSync(path.join(from, 'latin-400.css'), 'utf8');
  const faces = css.replace(/url\(\.\/(files\/[^)]+\.woff2)\)/g, (_, f) => fs.existsSync(path.join(from, f)) ? `url(data:font/woff2;base64,${fs.readFileSync(path.join(from, f)).toString('base64')})` : 'url()');
  const browser = await chromium.launch(), page = await browser.newPage(); await page.setContent(`<style>${faces}</style>`);
  const [signs, koi] = await page.evaluate(async LETTERS => {
    await document.fonts.load('100px "Dela Gothic One"', LETTERS + 'FINISH SECTOR7');
    const paper = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return c.getContext('2d', { willReadFrequently: true }); };
    const mix = (w, h, parts) => { const c = paper(w, h), all = c.createImageData(w, h), px = parts.map(p => p.getImageData(0, 0, w, h).data); for (let i = 0; i < w * h; i++) { for (let k = 0; k < 3; k++) all.data[i * 4 + k] = px[k] ? px[k][i * 4] : 0; all.data[i * 4 + 3] = 255; } c.putImageData(all, 0, 0); return c.canvas.toDataURL('image/png'); };
    const black = c => { c.fillStyle = '#000'; c.fillRect(0, 0, c.canvas.width, c.canvas.height); c.fillStyle = c.strokeStyle = '#fff'; c.lineJoin = c.lineCap = 'round'; };
    // 8 by 4 squares: one letter each, and in the last row two words of four squares
    const W = 1024, H = 512, sharp = paper(W, H), soft = paper(W, H);
    for (const [c, blur] of [[sharp, 0], [soft, 9]]) {
      black(c); c.filter = blur ? `blur(${blur}px)` : 'none'; c.textAlign = 'center'; c.textBaseline = 'middle';
      [...LETTERS].forEach((ch, i) => { const x = i % 8 * 128 + 64, y = (i / 8 | 0) * 128 + 64; c.save(); c.beginPath(); c.rect(x - 64, y - 64, 128, 128); c.clip(); c.translate(x, y); if (ch === 'ー') c.rotate(Math.PI / 2); c.font = '92px "Dela Gothic One"'; c.fillText(ch, 0, 4); if (blur) c.fillText(ch, 0, 4); c.restore(); });
      ['FINISH', 'SECTOR 7'].forEach((t, i) => { c.font = `${i ? 86 : 100}px "Dela Gothic One"`; c.fillText(t, 256 + i * 512, 384 + 68, 480); });
    }
    // The fish swims to the right. It is drawn straight: the shader bends it
    const w = 1024, h = 512, lines = paper(w, h), skin = paper(w, h), spots = paper(w, h); for (const c of [lines, skin, spots]) { black(c); c.translate(850, 256); c.scale(1.9, 1.9); }
    const n = 16, wide = i => 46 * Math.sin(Math.min(1, (i + 1.1) / 6) * Math.PI / 2) * Math.pow(1 - i / (n + 1.5), .75), A = [], B = []; for (let i = 0; i < n; i++) { A.push([-i * 23, -wide(i)]); B.unshift([-i * 23, wide(i)]); }
    const body = new Path2D(); body.moveTo(30, 0); body.quadraticCurveTo(28, -14, ...A[0]); for (const p of [...A.slice(1), ...B]) body.lineTo(...p); body.quadraticCurveTo(28, 14, 30, 0); body.closePath();
    const tail = new Path2D('M-335 0C-370-40-405-66-430-70C-420-40-405-14-398 4C-408 22-420 46-426 66C-400 60-368 34-335 0Z'), fin = new Path2D('M-84 34C-104 84-150 106-186 104C-172 82-160 52-138 33Z'), low = new Path2D('M-228 22C-240 48-262 62-284 62C-276 48-272 34-262 18Z'), top = new Path2D('M-84-42C-124-90-198-84-226-54L-196-30Z');
    for (const p of [tail, fin, low, top, body]) skin.fill(p);
    lines.lineWidth = 3.2; for (const p of [tail, fin, low, top, body]) lines.stroke(p); lines.lineWidth = 1.4;
    for (let i = 2; i < n - 1; i++) { const v = wide(i) * .78, x = -i * 23; for (const o of [0, 11]) { const p = new Path2D(); p.moveTo(x + 9 - o, -v); p.quadraticCurveTo(x - 9 - o, 0, x + 9 - o, v); lines.stroke(p); } }
    for (let i = 1; i < 6; i++) { lines.stroke(new Path2D(`M-340 0Q-380 ${(i - 3) * 14} -${412 + Math.abs(i - 3) * 6} ${(i - 3) * 25}`)); lines.stroke(new Path2D(`M${-88 - i * 9} 36Q${-110 - i * 11} 66 ${-140 - i * 8} ${100 - i * 9}`)); lines.stroke(new Path2D(`M${-92 - i * 19} -44Q${-110 - i * 20} -62 ${-120 - i * 18} ${-76 + i * 2}`)); }
    lines.lineWidth = 2.4; lines.stroke(new Path2D('M26 8C44 16 48 30 40 42M20 16C30 28 30 40 20 50')); lines.stroke(new Path2D('M-22-34C-34-14-34 14-22 34')); lines.beginPath(); lines.arc(4, -13, 6, 0, 7); lines.fill();
    spots.filter = 'blur(3px)'; for (const [x, y, a, b] of [[-46, -14, 34, 22], [-150, -10, 42, 24], [-250, 4, 27, 13], [-8, 8, 12, 9], [-205, 16, 14, 9]]) { spots.beginPath(); spots.ellipse(x, y, a, b, .2, 0, 7); spots.fill(); }
    return [mix(W, H, [sharp, soft]), mix(w, h, [lines, skin, spots])];
  }, LETTERS);
  for (const [name, url] of [['Signs', signs], ['Koi', koi]]) fs.writeFileSync(path.join(out, name + '.png'), Buffer.from(url.split(',')[1], 'base64'));
  await browser.close();
})();
