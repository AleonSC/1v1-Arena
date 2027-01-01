// The rules, without any pictures. Player 0 is you, player 1 your rival. It stands `at` steps of 20 cm from you, and FAR - at from your rival.
//   It only moves while nobody's looking at it, and it's always after one of you: first whoever looks down first.
//   Look it in the face for STARE seconds without a break, and it turns on the other one. Glancing up only stops it.
//   Five pins and you're out. If it reaches you, or it's after you when the bulb dies, you've lost.
(function (root) {
  const R = { FAR: 20, START: 10, PINS: 5, PIN: 3.6, STEP: .25, HEAD: .32, STARE: 2, TURN: .35, BULB: 45, BLINKS: 14, DARK: .6 };
  class Rng { constructor(s) { this.s = s >>> 0 || 1; } next() { let t = this.s += 0x6D2B79F5; t = Math.imul(t ^ t >>> 15, t | 1); t ^= t + Math.imul(t ^ t >>> 7, t | 61); return ((t ^ t >>> 14) >>> 0) / 4294967296; } in(a, b) { return a + (b - a) * this.next(); } }
  class Game {
    constructor(seed = 1) {
      this.rng = new Rng(seed); this.t = 0; this.at = R.START; this.after = -1; this.wait = 0; this.bulb = R.BULB; this.dark = 0; this.next = R.BLINKS + this.rng.in(0, 3); this.over = null; this.events = [];
      this.p = [0, 1].map(() => ({ hold: false, head: 0, pins: 0, pin: 0, stare: 0 })); // head: 0 looking up, 1 down at the lock. pin: how far the one you're on has got
    }
    say(kind, o) { this.events.push({ kind, t: this.t, ...o }); }
    away(i) { return i ? R.FAR - this.at : this.at; } // steps between it and player i
    sees(i) { return this.p[i].head < .5 && !this.dark; }
    step(dt) {
      if (this.over) return; this.t += dt; this.bulb -= dt;
      if (this.dark > 0) { this.dark -= dt; if (this.dark <= 0) { this.dark = 0; this.say('light'); } } else if (R.BULB - this.bulb > this.next) { this.dark = R.DARK * this.rng.in(.8, 1.3); this.next += this.dark + this.rng.in(3.5, 7) * Math.max(.4, this.bulb / 38); this.say('dark'); }
      if (this.bulb <= 0) return this.after < 0 ? this.end(-1, 'bulb') : this.end(1 - this.after, 'bulb');
      for (let i = 0; i < 2; i++) {
        const p = this.p[i], was = p.head; p.head = Math.max(0, Math.min(1, p.head + (p.hold ? dt : -dt) / R.HEAD));
        if (was < .5 && p.head >= .5) { this.say('down', { by: i }); if (this.after < 0) this.turn(i); } if (was >= .5 && p.head < .5) this.say('up', { by: i });
        if (this.sees(i) && this.after === i) { p.stare += dt; if (p.stare >= R.STARE) this.turn(1 - i, i); } else p.stare = 0;
        if (!p.hold) { if (p.head < .9) { if (p.pin > .1) this.say('slip', { by: i }); p.pin = 0; } } // a pin you leave half done drops back
        else if (p.head === 1) { p.pin += dt / R.PIN; if (p.pin >= 1) { p.pin = 0; p.pins++; this.say('pin', { by: i }); if (p.pins === R.PINS) return this.end(i, 'out'); } }
      }
      if (this.sees(0) || this.sees(1)) { this.wait = Math.max(this.wait, .15); return; }
      if (this.after < 0 || (this.wait -= dt) > 0) return; this.wait += R.STEP; this.at += this.after ? 1 : -1; this.say('step', { at: this.at, to: this.after });
      if (this.away(this.after) <= 0) this.end(1 - this.after, 'grab');
    }
    turn(to, by = -1) { this.after = to; this.p[0].stare = this.p[1].stare = 0; this.wait = R.TURN; this.say('turn', { to, by }); }
    end(winner, how) { this.over = { winner, how }; this.say('over', { winner, how }); }
  }
  // Your rival. It only knows what you could know in its place: what it sees while it's looking up, and the footsteps while it isn't.
  class Bot {
    constructor(i, seed, o = {}) { const r = this.rng = new Rng(seed * 13 + i); this.i = i; this.slow = o.slow ?? .1; this.o = o; this.read = 0; this.heard = 0; this.d = R.START; this.hold = this.want = false; this.at = 0; this.start = r.in(.4, 1.6); this.plan(); }
    // how near it lets it come before it looks up, and how much of a pin it would still finish first
    plan() { const r = this.rng, o = this.o; this.near = o.near ?? (r.next() < .25 ? r.in(12, 20) : r.in(5, 11)); this.last = o.last ?? (r.next() < .5 ? R.PIN : r.in(0, 1.5)); this.ear = o.ear ?? r.in(-1.2, 1.2); }
    think(g) {
      const i = this.i, me = g.p[i], r = this.rng; let w = this.want;
      for (; this.read < g.events.length; this.read++) { const e = g.events[this.read]; if (e.kind === 'step') { this.heard = e.to === i ? this.heard + 1 : 0; this.d += e.to === i ? -1 : 1; } if (e.kind === 'turn') { this.heard = 0; if (e.by === i) this.plan(); } }
      if (g.t < this.start) return false;
      if (me.head >= .5) { const d = this.d + this.ear; if (this.heard >= 1 && d <= this.near && !((1 - me.pin) * R.PIN < Math.min(this.last, (d - 1.5) * R.STEP))) w = false; }
      else { if (g.sees(i)) this.d = g.away(i); w = g.after !== i; }
      if (w !== this.want) { this.want = w; this.at = g.t + r.in(.22, .5) + this.slow; } if (this.hold !== this.want && g.t >= this.at) this.hold = this.want; return this.hold;
    }
  }
  root.WATCH = { R, Rng, Game, Bot };
})(typeof window === 'undefined' ? globalThis : window);
