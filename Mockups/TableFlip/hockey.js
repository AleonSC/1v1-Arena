// Air hockey without its looks: a puck on a cushion of air, two mallets, first to seven, and somebody to play against. No page needed.
// Metres and seconds, the same table as pool.js: x along it, y across, seen from above. Side 0 plays from the left (x < 0).
(function (out) {
  'use strict';
  const L = 1.036, W = .541, PUCK = .038, MALLET = .049, GOAL = .18, CORNER = .11, FAST = 4.4, HAND = 6.5, TO = 7;
  const clamp = (x, a, b) => Math.min(b, Math.max(a, x)), dice = seed => () => { seed = seed + 0x6D2B79F5 | 0; let t = Math.imul(seed ^ seed >>> 15, 1 | seed); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296 };

  class Hockey {
    constructor(seed = 1) { this.rnd = dice(seed); this.again() }
    again() { this.score = [0, 0]; this.winner = null; this.wait = 0; this.acc = 0; this.minds = [{ t: 0 }, { t: 0 }]; this.hands = [-1, 1].map(s => ({ x: s * .8, y: 0, vx: 0, vy: 0, tx: s * .8, ty: 0, fast: HAND })); this.serve(0) }
    /** The puck lies before whoever let one in. */
    serve(side) { this.puck = { x: (side ? 1 : -1) * .3, y: 0, vx: 0, vy: 0, gone: false }; this.still = 0 }
    /** Where that side's hand wants to be. Nobody reaches over the middle. */
    aim(side, x, y) { const h = this.hands[side], s = side ? 1 : -1; h.tx = s * clamp(s * x, MALLET, L - MALLET); h.ty = clamp(y, MALLET - W, W - MALLET) }

    /** Goes on by so much time. Returns what happened, for the sounds: [what, how hard]. */
    run(dt, h = 1 / 600) { const heard = []; this.acc += dt; while (this.acc >= h) { this.acc -= h; this.step(h, heard) } return heard }

    step(h, heard) {
      for (const m of this.hands) { let vx = (m.tx - m.x) * 45, vy = (m.ty - m.y) * 45; const v = Math.hypot(vx, vy), k = v > m.fast ? m.fast / v : 1; m.vx = vx * k; m.vy = vy * k; m.x += m.vx * h; m.y += m.vy * h }
      const p = this.puck; if (this.winner !== null) return;
      if (p.gone) { this.wait -= h; if (this.wait <= 0) this.serve(this.next); return }
      const slow = Math.exp(-.22 * h); p.vx *= slow; p.vy *= slow; const v = Math.hypot(p.vx, p.vy); if (v > FAST) { p.vx *= FAST / v; p.vy *= FAST / v } p.x += p.vx * h; p.y += p.vy * h;
      this.still = v < .05 ? this.still + h : 0; if (this.still > 1.2 && this.hands.every(m => Math.hypot(m.x - p.x, m.y - p.y) > .2)) { const s = Math.abs(p.x) < .06 ? (this.rnd() < .5 ? -1 : 1) : 0; p.vx += (s ? s * .25 : Math.abs(p.x) > L - .2 ? -Math.sign(p.x) * .2 : 0); p.vy += Math.abs(p.y) > W - .15 ? -Math.sign(p.y) * .2 : 0; this.still = 0 } // the air never lets it lie at the edge or on the middle line
      for (const m of this.hands) {
        const dx = p.x - m.x, dy = p.y - m.y, d = Math.hypot(dx, dy) || 1e-6, r = PUCK + MALLET; if (d >= r) continue; const nx = dx / d, ny = dy / d, n = (p.vx - m.vx) * nx + (p.vy - m.vy) * ny; p.x = m.x + nx * r; p.y = m.y + ny * r; if (n < 0) { p.vx -= 1.8 * n * nx; p.vy -= 1.8 * n * ny; if (n < -.08) heard.push(['hit', -n]) }
      }
      this.walls(p, heard); for (const m of this.hands) { const dx = m.x - p.x, dy = m.y - p.y, d = Math.hypot(dx, dy) || 1e-6, r = PUCK + MALLET; if (d < r - 1e-5) { m.x = p.x + dx / d * r; m.y = p.y + dy / d * r } } // caught between a hand and the wall: the hand gives way
    }

    walls(p, heard) {
      const bounce = (nx, ny, deep) => { p.x += nx * deep; p.y += ny * deep; const n = p.vx * nx + p.vy * ny; if (n < 0) { p.vx -= 1.88 * n * nx; p.vy -= 1.88 * n * ny; if (n < -.08) heard.push(['wall', -n]) } }, sx = Math.sign(p.x) || 1, sy = Math.sign(p.y) || 1, ax = Math.abs(p.x), ay = Math.abs(p.y);
      if (ax > L - PUCK && ay < GOAL) { // in the mouth of the goal
        if (ax > L + PUCK * .4) { const by = p.x > 0 ? 0 : 1; this.score[by]++; p.gone = true; this.wait = 1.1; this.next = 1 - by; heard.push(['goal', 3, by]); if (this.score[by] >= TO) this.winner = by; return }
        const dx = ax - L, dy = ay - GOAL, d = Math.hypot(dx, dy); if (ax >= L) { if (ay > GOAL - PUCK) bounce(0, -sy, ay - GOAL + PUCK) } else if (d < PUCK) bounce(sx * dx / d, sy * dy / d, PUCK - d); return;
      }
      const cx = L - CORNER, cy = W - CORNER; if (ax > cx && ay > cy) { const dx = ax - cx, dy = ay - cy, d = Math.hypot(dx, dy), r = CORNER - PUCK; if (d > r) bounce(-sx * dx / d, -sy * dy / d, d - r); return }
      if (ax > L - PUCK) bounce(-sx, 0, ax - L + PUCK); if (ay > W - PUCK) bounce(0, -sy, ay - W + PUCK);
    }

    /** Moves that side's hand the way somebody with that much skill (0 to 1) would. */
    think(side, dt, skill = .5) {
      const mind = this.minds[side], s = side ? 1 : -1, m = this.hands[side], p = this.puck, x = p.x * s, y = p.y, vx = p.vx * s, vy = p.vy, mx = m.x * s; mind.t -= dt; if (mind.t > 0) return; mind.t = .13 - .09 * skill;
      const off = q => (this.rnd() + this.rnd() - 1) * q; let tx = .90, ty = clamp(y * .4, -.13, .13); m.fast = 1.4 + 1.8 * skill;
      if (p.gone) { this.aim(side, s * tx, 0); return }
      if (vx > 1.5 && x < .86) { // it's coming: where does it cross? Seen a moment late, and not quite right
        mind.at = null; mind.go = 0; if (!mind.saw) { mind.saw = true; mind.late = .30 - .22 * skill; mind.slip = off(.42 - .30 * skill) * Math.min(1.3, vx / 2.4) } mind.late -= .13 - .09 * skill; if (mind.late > 0) return;
        const t = (.90 - x) / vx, w = W - PUCK; let q = y + vy * t + w; q = ((q % (4 * w)) + 4 * w) % (4 * w); q = q > 2 * w ? 4 * w - q : q; ty = clamp(q - w, -.26, .26) + mind.slip;
      } else {
        mind.saw = false;
        if (x > -.01 && x < .96 && vx > -1.2 && vx <= 1.5) { // it lies there: get behind it, then through it
          const soon = mx > x ? clamp((mx - x) / 4, .02, .12) : .02, px = x + vx * soon, py = clamp(y + vy * soon, PUCK - W, W - PUCK);
          if (mind.rest > 0) mind.rest--;
          else if (mx < px + .03) { const by = py > 0 ? -1 : 1, clear = Math.abs(m.y - py) > PUCK + MALLET + .015; mind.go = 0; tx = clear ? Math.min(L, px + .22) : mx - .02; ty = clear ? m.y : py + by * .16; m.fast = 2 + skill } // round it, not through it
          else {
            if (!mind.at) mind.at = [this.rnd() < .5 ? 0 : (this.rnd() < .5 ? -1 : 1) * 2 * (W - PUCK), off(.30 - .16 * skill)]; const gy = mind.at[0] + mind.at[1], d = Math.hypot(-L - px, gy - py), ux = (-L - px) / d, uy = (gy - py) / d, bx = px - ux * .14, by = py - uy * .14;
            if (mind.go || Math.hypot(mx - bx, m.y - by) < .06) { mind.go = (mind.go || 4) - 1; tx = px + ux * .2; ty = py + uy * .2; m.fast = 2.6 + 2.6 * skill; if (!mind.go) { mind.at = null; mind.rest = Math.ceil(.35 / mind.t) } } else { tx = bx; ty = by; m.fast = 2 + 1.4 * skill }
          }
        } else mind.at = null, mind.go = mind.rest = 0;
      }
      this.aim(side, s * tx, ty);
    }
  }
  Object.assign(out, { Hockey, RINK: { L, W, PUCK, MALLET, GOAL, TO } });
})(typeof module === 'undefined' ? self : module.exports);
