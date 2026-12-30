// The pool table without its looks: how balls roll, the rules of eight ball, and somebody to play against. No page needed, so it can go into the game as it is (Den/Sim).
// Metres and seconds. x along the table, y across it, seen from above; the numbers are those of table.py.
(function (out) {
  'use strict';
  const HL = .99, HW = .495, R = .0286, CUT = .085, SIDE = .066, DEEP = .052, G = 9.81;
  const HOLES = [[-1, -1], [1, -1], [1, 1], [-1, 1]].map(([a, b]) => ({ x: a * (HL + .022), y: b * (HW + .022), r: .062 })).concat([-1, 1].map(b => ({ x: 0, y: b * (HW + .043), r: .057 })));
  const SLIDE = .2, ROLL = .011, TWIST = .044, BALLS = .95, RUBBER = .76, GRIP = .14, HEAD = -HL / 2, FOOT = HL / 2;

  const EDGES = []; { // the cushions' noses, and how they bend away into the pockets
    const deg = Math.PI / 180, a = DEEP / Math.tan(52 * deg), b = DEEP / Math.tan(76 * deg), chain = q => { for (let i = 0; i < 3; i++) EDGES.push([...q[i], ...q[i + 1]]) };
    for (const s of [-1, 1]) {
      for (const t of [-1, 1]) chain([[HL - CUT + a, HW + DEEP], [HL - CUT, HW], [SIDE, HW], [SIDE - b, HW + DEEP]].map(([x, y]) => [s * x, t * y]));
      chain([[HL + DEEP, HW - CUT + a], [HL, HW - CUT], [HL, -HW + CUT], [HL + DEEP, -HW + CUT - a]].map(([x, y]) => [s * x, y]));
    }
  }
  const dice = seed => () => { seed = seed + 0x6D2B79F5 | 0; let t = Math.imul(seed ^ seed >>> 15, 1 | seed); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296 };
  const group = n => n === 0 ? -1 : n === 8 ? 2 : n > 8 ? 1 : 0; // 0 solids, 1 stripes, 2 the eight, -1 the cue ball

  class Pool {
    constructor(seed = 1) { this.rnd = dice(seed); this.rack(0) }

    rack(first) {
      this.balls = []; const put = (n, x, y) => this.balls[n] = { n, x, y, vx: 0, vy: 0, wx: 0, wy: 0, wz: 0, gone: false };
      put(0, HEAD, 0); const s = [1, 2, 3, 4, 5, 6, 7], t = [9, 10, 11, 12, 13, 14, 15], mix = q => { for (let i = q.length - 1; i > 0; i--) { const j = this.rnd() * (i + 1) | 0;[q[i], q[j]] = [q[j], q[i]] } }; mix(s); mix(t);
      const ends = this.rnd() < .5 ? [s.pop(), t.pop()] : [t.pop(), s.pop()], rest = s.concat(t); mix(rest); // the eight in the middle, one of each in the corners
      for (let i = 0, k = 0; i < 5; i++) for (let j = 0; j <= i; j++, k++) put(k === 4 ? 8 : k === 10 ? ends[0] : k === 14 ? ends[1] : rest.pop(), FOOT + i * R * 1.742, (j - i / 2) * R * 2.012 + (this.rnd() - .5) * 2e-4);
      this.turn = first; this.group = [null, null]; this.hand = true; this.opening = true; this.winner = null; this.shot = null; this.acc = 0;
    }

    copy() { const p = Object.create(Pool.prototype); Object.assign(p, this); p.balls = this.balls.map(b => ({ ...b })); p.group = this.group.slice(); p.shot = null; return p }
    left(who) { const g = this.group[who]; return g === null ? 7 : this.balls.filter(b => !b.gone && group(b.n) === g).length }
    /** What whoever's turn it is may hit first. */
    legal(n) { const g = this.group[this.turn]; if (n === 0) return false; if (this.opening) return true; if (g === null) return n !== 8; return this.left(this.turn) ? group(n) === g : n === 8 }

    /** way: which way, in radians. power: 0 to 1. sx, sy: where the tip meets the ball, -1 to 1, to the right and up. */
    strike(way, power, sx = 0, sy = 0) {
      const c = this.balls[0], v = .3 + 6.6 * Math.pow(Math.min(1, Math.max(0, power)), 1.5), dx = Math.cos(way), dy = Math.sin(way), spin = 2.5 * v / R * .45;
      Object.assign(c, { vx: dx * v, vy: dy * v, wx: -dy * spin * sy, wy: dx * spin * sy, wz: spin * sx }); this.shot = { hit: null, potted: [] }; this.hand = false; this.acc = 0;
    }
    get moving() { return !!this.shot }

    /** Goes on by so much time. Returns what happened, for the sounds: [what, how hard, ball]. */
    run(dt, h = 1 / 800) {
      const heard = []; this.acc += dt;
      while (this.acc >= h && this.shot) { this.acc -= h; if (!this.step(h, heard)) { this.settle(); heard.push(['still', 0]) } }
      return heard;
    }

    step(h, heard) {
      let any = false; const on = this.balls.filter(b => !b.gone);
      for (const b of on) {
        if (!(b.vx || b.vy || b.wz || b.wx || b.wy)) continue;
        const ux = b.vx - R * b.wy, uy = b.vy + R * b.wx, u = Math.hypot(ux, uy), most = 3.5 * SLIDE * G * h;
        if (u > 1e-3) { const k = Math.min(1, most / u) / 3.5, ax = -ux * k, ay = -uy * k; b.vx += ax; b.vy += ay; b.wx += 2.5 / R * ay; b.wy -= 2.5 / R * ax }
        if (u <= most) { const v = Math.hypot(b.vx, b.vy), k = v > ROLL * G * h ? 1 - ROLL * G * h / v : 0; b.vx *= k; b.vy *= k; b.wx = -b.vy / R; b.wy = b.vx / R }
        const t = 2.5 * TWIST * G / R * h; b.wz = Math.abs(b.wz) > t ? b.wz - Math.sign(b.wz) * t : 0;
        b.x += b.vx * h; b.y += b.vy * h; if (b.vx || b.vy || b.wx || b.wy) any = true;
      }
      if (!any) { for (const b of on) b.wz = 0; return false }
      for (let i = 0; i < on.length; i++) for (let j = i + 1; j < on.length; j++) {
        const a = on[i], b = on[j], dx = b.x - a.x; if (dx > 2 * R || dx < -2 * R) continue; const dy = b.y - a.y, d2 = dx * dx + dy * dy; if (d2 >= 4 * R * R || d2 < 1e-12) continue;
        const d = Math.sqrt(d2), nx = dx / d, ny = dy / d, v = (a.vx - b.vx) * nx + (a.vy - b.vy) * ny, over = (2 * R - d) / 2; a.x -= nx * over; a.y -= ny * over; b.x += nx * over; b.y += ny * over;
        if (v <= 0) continue; const k = v * (1 + BALLS) / 2; a.vx -= k * nx; a.vy -= k * ny; b.vx += k * nx; b.vy += k * ny; if (a.n === 0 && this.shot.hit === null) this.shot.hit = b.n; if (v > .02) heard.push(['ball', v, b.n]);
      }
      for (const b of on) {
        if (!(b.vx || b.vy)) continue;
        if (Math.abs(b.x) > HL - R - .001 || Math.abs(b.y) > HW - R - .001) {
          const hole = HOLES.find(q => Math.hypot(b.x - q.x, b.y - q.y) < q.r) || (Math.abs(b.x) > HL + .1 || Math.abs(b.y) > HW + .12 ? HOLES.reduce((p, q) => Math.hypot(b.x - q.x, b.y - q.y) < Math.hypot(b.x - p.x, b.y - p.y) ? q : p) : null);
          if (hole) { heard.push(['pot', Math.hypot(b.vx, b.vy), b.n, hole]); b.gone = true; b.vx = b.vy = b.wx = b.wy = b.wz = 0; this.shot.potted.push(b.n); continue }
          for (const [x0, y0, x1, y1] of EDGES) {
            const ex = x1 - x0, ey = y1 - y0, t = Math.min(1, Math.max(0, ((b.x - x0) * ex + (b.y - y0) * ey) / (ex * ex + ey * ey))), dx = b.x - x0 - ex * t, dy = b.y - y0 - ey * t, d = Math.hypot(dx, dy); if (d >= R || d < 1e-9) continue;
            const nx = dx / d, ny = dy / d, v = b.vx * nx + b.vy * ny; b.x += nx * (R - d); b.y += ny * (R - d); if (v >= 0) continue;
            const slip = -b.vx * ny + b.vy * nx - R * b.wz, most = GRIP * (1 + RUBBER) * -v, j = Math.max(-most, Math.min(most, -slip * 2 / 7));
            b.vx -= (1 + RUBBER) * v * nx + j * ny; b.vy -= (1 + RUBBER) * v * ny - j * nx; b.wz -= 2.5 * j / R; b.wx *= .35; b.wy *= .35; if (v < -.05) heard.push(['rail', -v, b.n]);
          }
        }
      }
      return true;
    }

    /** Everything lies still: whose turn is it now, and what's been won? */
    settle() {
      const s = this.shot, me = this.turn, g = this.group[me], cue = s.potted.includes(0), eight = s.potted.includes(8), done = g !== null && !(this.left(me) + s.potted.filter(n => n && group(n) === g).length), opening = this.opening; this.shot = null; this.opening = false;
      const right = s.hit !== null && (opening || (g === null ? s.hit !== 8 : done ? s.hit === 8 : group(s.hit) === g)), foul = cue ? 'The cue ball went in' : s.hit === null ? 'Nothing was hit' : !right ? 'Wrong ball first' : null; let words = foul ? foul + ': ball in hand' : '';
      if (cue) { const c = this.balls[0]; c.gone = false; this.free(c, HEAD, 0) }
      if (eight) {
        if (opening) { const e = this.balls[8]; e.gone = false; this.free(e, FOOT, 0); words = words || 'The eight goes back on its spot' }
        else { this.winner = done && !foul ? me : 1 - me; this.said = { me, foul, won: true, words: done && !foul ? 'The eight is down' : done ? 'The eight went in on a foul' : 'The eight went in too early' }; return }
      }
      const mine = s.potted.filter(n => n && n !== 8);
      if (!foul && !opening && g === null && mine.length) { const k = group(mine[0]); this.group[me] = k; this.group[1 - me] = 1 - k; words = k ? 'stripes' : 'solids' }
      const again = !foul && (this.group[me] === null ? mine.length > 0 : mine.some(n => group(n) === this.group[me])); if (!again) this.turn = 1 - me; this.hand = !!foul; this.said = { me, foul, again, words, took: !foul && g === null && this.group[me] !== null };
    }

    fits(x, y, but = 0) { return Math.abs(x) <= HL - R && Math.abs(y) <= HW - R && (!this.opening || but || x <= HEAD) && this.balls.every(b => b.gone || b.n === but || Math.hypot(b.x - x, b.y - y) > 2 * R + 5e-4) }
    free(b, x, y) { b.gone = false; b.vx = b.vy = b.wx = b.wy = b.wz = 0; for (let k = 0; k < 400; k++) { const r = k * .003, a = k * 2.4, u = x + r * Math.cos(a), v = y + r * Math.sin(a), keep = this.opening; this.opening = false; const ok = this.fits(u, v, b.n); this.opening = keep; if (ok) { b.x = u; b.y = v; return } } }
    /** Puts the cue ball there, if it's in hand and there's room. */
    place(x, y) { x = Math.max(R - HL, Math.min(this.opening ? HEAD : HL - R, x)); y = Math.max(R - HW, Math.min(HW - R, y)); if (!this.hand || !this.fits(x, y)) return false; this.balls[0].x = x; this.balls[0].y = y; return true }

    /** Where the cue ball gets to, that way: the first ball it meets and where that goes, or the cushion. */
    ahead(way) {
      const c = this.balls[0], dx = Math.cos(way), dy = Math.sin(way); let far = 9, hit = null;
      for (const b of this.balls) { if (b.gone || !b.n) continue; const px = b.x - c.x, py = b.y - c.y, t = px * dx + py * dy, off = px * px + py * py - t * t; if (t <= 0 || off >= 4 * R * R) continue; const q = t - Math.sqrt(4 * R * R - off); if (q < far) { far = Math.max(0, q); hit = b } }
      const wall = Math.min(dx ? ((dx > 0 ? HL - R : R - HL) - c.x) / dx : 9, dy ? ((dy > 0 ? HW - R : R - HW) - c.y) / dy : 9); if (wall < far) { far = Math.max(0, wall); hit = null }
      const x = c.x + dx * far, y = c.y + dy * far; if (!hit) return { x, y, far, hit }; const nx = (hit.x - x) / (2 * R), ny = (hit.y - y) / (2 * R), k = dx * nx + dy * ny, tx = dx - k * nx, ty = dy - k * ny, t = Math.hypot(tx, ty); return { x, y, far, hit, nx, ny, full: k, tx: t > .02 ? tx / t : 0, ty: t > .02 ? ty / t : 0, side: t };
    }

    /** What somebody with that much skill (0 to 1) would do. */
    think(skill = .6) {
      const wild = () => (this.rnd() + this.rnd() + this.rnd() - 1.5) * (.006 + .04 * (1 - skill) ** 2); if (this.opening) { this.place(HEAD, (this.rnd() - .5) * .3); const c = this.balls[0], a = this.balls.reduce((p, b) => b.n && b.x < p.x ? b : p, { x: 9 }); return { way: Math.atan2(a.y - c.y, a.x - c.x) + wild() * .4, power: .93, sx: 0, sy: 0 } }
      const spots = [[this.balls[0].x, this.balls[0].y]]; if (this.hand) for (let k = 0; k < 14; k++) { const x = (this.rnd() - .5) * 1.8, y = (this.rnd() - .5) * .85; if (this.fits(x, y)) spots.push([x, y]) }
      const list = [], clear = (x0, y0, x1, y1, ...but) => this.balls.every(b => { if (b.gone || !b.n || but.includes(b.n)) return true; const ex = x1 - x0, ey = y1 - y0, t = Math.min(1, Math.max(0, ((b.x - x0) * ex + (b.y - y0) * ey) / (ex * ex + ey * ey))); return Math.hypot(b.x - x0 - ex * t, b.y - y0 - ey * t) > 2 * R * .98 });
      for (const [cx, cy] of spots) for (const b of this.balls) if (!b.gone && this.legal(b.n)) for (const q of HOLES) {
        const hx = q.x * (q.x ? .985 : 1), hy = q.y * (q.x ? .97 : .93), d = Math.hypot(hx - b.x, hy - b.y), nx = (hx - b.x) / d, ny = (hy - b.y) / d, gx = b.x - nx * 2 * R, gy = b.y - ny * 2 * R, far = Math.hypot(gx - cx, gy - cy) || 1e-6, full = ((gx - cx) * nx + (gy - cy) * ny) / far; if (full < .28 || (!q.x && Math.abs(ny) < .5) || Math.abs(gx) > HL - R || Math.abs(gy) > HW - R) continue;
        if (!clear(cx, cy, gx, gy, b.n) || !clear(b.x, b.y, hx, hy, b.n)) continue; list.push({ cx, cy, way: Math.atan2(gy - cy, gx - cx), power: Math.min(.8, .24 + .13 * far + .16 * d / full), ease: full * full / (.35 + d) / (.5 + far) });
      }
      list.sort((a, b) => b.ease - a.ease); let best = null; const me = this.turn;
      const worth = s => { const p = this.copy(); if (p.hand) p.place(s.cx, s.cy); p.strike(s.way, s.power, 0, s.sy); p.run(14, 1 / 400); if (p.shot) return -1; if (p.winner !== null) return p.winner === me ? 99 : -99; const c = p.balls[0]; return (p.said.foul ? -8 : 0) + (p.said.again ? 5 : 0) + (p.left(1 - me) - this.left(1 - me)) * -.5 * 0 - .3 * Math.min(1, Math.max(Math.abs(c.x) / HL, Math.abs(c.y) / HW) ** 4) };
      for (const s of list.slice(0, 7)) for (const sy of [0, -.6, .6]) { const q = { ...s, sy }, w = worth(q) + s.ease * .5; if (!best || w > best.w) best = { ...q, w } }
      if (!best || best.w < 2) for (let k = 0; k < 40; k++) { // nothing goes in: at least hit the right one
        const own = this.balls.filter(b => !b.gone && this.legal(b.n)), b = own[k % own.length], c = this.balls[0], s = { cx: c.x, cy: c.y, way: k < 2 * own.length ? Math.atan2(b.y - c.y, b.x - c.x) + (this.rnd() - .5) * .05 : this.rnd() * 7, power: .25 + this.rnd() * .4, sy: 0 }, w = worth(s); if (!best || w > best.w) best = { ...s, w }; if (best.w > -.5 && k > 12) break;
      }
      if (this.hand) this.place(best.cx, best.cy); return { way: best.way + wild(), power: best.power, sx: 0, sy: best.sy };
    }
  }
  Object.assign(out, { Pool, TABLE: { HL, HW, R, HOLES, EDGES, HEAD, FOOT, group } });
})(typeof module === 'undefined' ? self : module.exports);
