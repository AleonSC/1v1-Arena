// The words on the screen, in a small pixel font, drawn at the same low resolution as the picture.
const FONT = {}; ('A ehhvhhh B uhhuhhu C ehgggHe D uhhhhhu E vgguggv F vgguggg G ehgnhhf H hhhvhhh I e44444e J 72222ic K hikokih L ggggggv M hrllhhh N hpljhhh O ehhhhhe P uhhuggg Q ehhhlid R uhhukih S fgge11u T v444444 U hhhhhhe V hhhhha4 W hhhllrh X hha4ahh Y hha4444 Z v1248gv 0 ehhhhhe 1 4c4444e 2 eh1248v 3 v2421he 4 26aiv22 5 vgu11he 6 68guhhe 7 v124888 8 ehhehhe 9 ehhf12c . 00000cc - 000v000 + 044v440 ! 4444404 : 0cc0cc0 / 01248g0').split(' ').forEach((v, i, a) => { if (i % 2) FONT[a[i - 1]] = [...v.toLowerCase()].map(c => parseInt(c, 32)); });
function say(c, text, x, y, color, k = 1, align = 0, slant = 0) {
  text = String(text).toUpperCase(); const w = text.length * 6 * k - k; x = Math.round(x - w * align);
  for (const [dx, dy, col] of [[k > 1 ? 2 : 1, k > 1 ? 2 : 1, '#05060f'], [0, 0, color]]) { c.fillStyle = col; [...text].forEach((ch, i) => (FONT[ch] || []).forEach((row, r) => { for (let b = 0; b < 5; b++) if (row & 16 >> b) c.fillRect(x + dx + i * 6 * k + b * k + Math.round((6 - r) * k * slant), y + dy + r * k, k, k); })); }
  return w;
}
const css = c => `rgb(${c.map(v => Math.round(clamp(v, 0, 1) * 255))})`;
function drawHud(cv, game, view, tan) {
  const c = cv.getContext('2d'), W = cv.width, H = cv.height, [b, o] = game.bikes, t = view.time; c.clearRect(0, 0, W, H); if (view.clean) return;
  const v = Math.round(b.v), hot = css(heat(b.v).map(q => q * .7 + .3)), small = W < 300, blink = Math.sin(t * 14) > -.2;
  // Speed: the number and forty bars up to a thousand, with a notch at the speed of sound.
  const k = small ? 4 : 5, X = W - 10, n = String(v), nw = n.length * 6 * k - k; say(c, n, X - 24 - nw, H - 24 - k * 7, v >= TOP ? (blink ? '#ffffff' : '#ff9fe0') : '#ffffff', k, 0, .2); say(c, 'MPH', X, H - 31, hot, 1, 1);
  const B = small ? 24 : 40, x0 = X - B * 4; for (let i = 0; i < B; i++) { const q = (i + 1) / B * TOP, on = v >= q - TOP / B * .5, h = 4 + Math.round(i / B * 5); c.fillStyle = on ? css(heat(q).map(e => e * .8 + .2)) : '#1c1d38'; c.fillRect(x0 + i * 4, H - 10 - h, 3, h); } c.fillStyle = '#ffffff'; c.fillRect(x0 + Math.round(SOUND / TOP * B) * 4 - 1, H - 21, 1, 12);
  // Place and gap.
  const first = b.s >= o.s, gap = Math.round(Math.abs(b.s - o.s) * 4.9); say(c, first ? '1ST' : '2ND', 10, 10, css(first ? YOU : RIVAL), 3, 0, .15); say(c, (first ? '+' : '-') + gap + ' FT', 11, 36, '#ffffff');
  // How far it is: tunnels are the thick parts.
  const L = Math.min(170, W * .42), px = W - 10 - L, P = s => px + clamp(s / Track.L, 0, 1) * L; c.fillStyle = '#2a2c55'; c.fillRect(px, 15, L, 2); c.fillStyle = '#6b6fb8'; for (const [a, q] of Track.tunnels) c.fillRect(P(a), 13, P(q) - P(a), 6); for (const [q, col] of [[o, RIVAL], [b, YOU]]) { c.fillStyle = '#05060f'; c.fillRect(P(q.s) - 3, 9, 7, 14); c.fillStyle = css(col); c.fillRect(P(q.s) - 2, 10, 5, 12); }
  // A mark over the rival while it is ahead.
  if (o.s > b.s + 25 && o.s < b.s + 700) { const p = Track.point(o.s, o.a, Track.R - 3.4).applyMatrix4(view.cam.matrixWorldInverse); if (p.z < 0) { const x = Math.round(W / 2 + p.x / -p.z / tan / view.cam.aspect * W / 2), y = Math.round(H / 2 - p.y / -p.z / tan * H / 2); c.fillStyle = css(RIVAL); for (let i = 0; i < 4; i++) c.fillRect(x - 3 + i, y - 6 + i, 7 - 2 * i, 1); } }
  // One thing at a time in the middle.
  const M = view.msg, big = small ? 2 : 3; const ahead = b.v * Track.MPH * 1.6, tun = Track.tunnels.find(([a]) => a - Track.CURL > b.s - 40 && a - Track.CURL < b.s + ahead), end = Track.tunnels.find(([, q]) => q > b.s && q < b.s + ahead);
  if (game.over) { const win = game.winner === 0; say(c, win ? 'YOU WIN' : 'RIVAL WINS', W / 2, 78, css(win ? YOU : RIVAL), big, .5); if (!game.auto) say(c, 'PRESS R TO RACE AGAIN', W / 2, 110, '#ffffff', 1, .5); }
  else if (game.count > 0) { const q = Math.ceil(game.count); say(c, q > 3 ? 'READY' : q, W / 2, 74, '#ffffff', q > 3 ? 3 : 6, .5); }
  else if (game.auto) { }
  else if (M && M.t > 0) say(c, M.text, W / 2, 62, M.color, M.k || big, .5);
  else if (b.draft) say(c, 'SLIPSTREAM', W / 2, 62, css(RIVAL), 1, .5);
  else if (tun && blink) say(c, 'TUNNEL - USE THE ROOF', W / 2, 62, '#ffffff', 1, .5);
  else if (end && Math.abs(b.a) > 80 && blink) say(c, 'ROOF ENDS', W / 2, 62, '#ff5a5a', 2, .5);
  if (game.auto && !game.over) { say(c, 'HALF LIGHT', W / 2, 52, '#ffffff', big, .5); if (blink) say(c, view.touch ? 'TAP TO RACE' : 'PRESS ENTER TO RACE', W / 2, 80, css(YOU), 1, .5); }
}
