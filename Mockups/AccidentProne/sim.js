// The rules, without any pictures. One of you is late for work, the other one is Death.
//   You have a chore in each of the four rooms, and have to be out by 8:00. Hold to do one: your head is down then, and you only see that.
//   Death drifts from room to room and has a few nudges. It can only nudge what you aren't looking at, and its picture shows in whatever's shiny while you work in the same room.
//   Something that's been nudged goes off once you've worked FUSE seconds next to it. Set it right first, if you notice.
(function (root) {
  const ROOMS = ['bath', 'bed', 'kitchen', 'hall'], THINGS = { bath: ['soap', 'dryer', 'cabinet'], bed: ['case', 'fan', 'lamp'], kitchen: ['stove', 'ball', 'knives'], hall: ['skate', 'sword', 'clock'] }, ALL = ROOMS.flatMap(r => THINGS[r]), HOME = Object.fromEntries(ROOMS.flatMap(r => THINGS[r].map(t => [t, r])));
  // where they are from where you stand, in degrees: to the right, up, and how far they reach each way. As they should be, and nudged
  const AT = { soap: [-46, -22, 3, 1], dryer: [24, -7, 4, 5], cabinet: [68, 8, 8, 11], case: [-67, 18, 17, 6], fan: [-7, 33, 28, 13], lamp: [55, -20, 5, 8], stove: [-69, 0, 5, 6], ball: [14, 4, 3, 3], knives: [66, -15, 2, 5], skate: [-35, -16, 5, 6], sword: [-1, 6, 11, 10], clock: [67, -12, 10, 32] }, TO = { soap: [-33, -47, 3, 1], dryer: [-2, -7, 5, 4], cabinet: [63, 11, 11, 13], case: [-60, 21, 12, 6], fan: [-13, 28, 26, 17], lamp: [61, -32, 8, 6], stove: [-69, -15, 5, 6], ball: [1, 4, 3, 3], knives: [64, -20, 4, 3], skate: [-29, -44, 7, 9], sword: [-1, 6, 11, 10], clock: [60, -10, 16, 34] };
  const R = { DAY: 88, CHORE: 7, WALK: 2, HEAD: .35, FIX: 1.1, FUSE: 3, CREAK: 2.2, NUDGE: 1.5, DRIFT: 1.6, NUDGES: 6, SIDE: 37, UP: 23, YAW: 58, PITCH: [-32, 16] };
  class Rng { constructor(s) { this.s = s >>> 0 || 1; } next() { let t = this.s += 0x6D2B79F5; t = Math.imul(t ^ t >>> 15, t | 1); t ^= t + Math.imul(t ^ t >>> 7, t | 61); return ((t ^ t >>> 14) >>> 0) / 4294967296; } in(a, b) { return a + (b - a) * this.next(); } pick(a) { return a[Math.floor(this.next() * a.length)]; } }
  class Game {
    constructor(seed = 1) {
      this.rng = new Rng(seed); this.t = 0; this.over = null; this.events = []; this.done = { bath: 0, bed: 0, kitchen: 0, hall: 0 }; this.things = Object.fromEntries(ALL.map(t => [t, { off: false, fuse: 0, creaked: false }]));
      this.you = { room: 'bed', to: null, walk: 0, yaw: 0, pitch: -6, head: 0, work: false, fix: null, fixing: 0 }; // work and fix are what you're holding down
      this.death = { room: this.rng.pick(['bath', 'kitchen', 'hall']), to: null, drift: 0, left: R.NUDGES, push: null, pushing: 0 };
    }
    say(kind, o) { this.events.push({ kind, t: this.t, ...o }); }
    get chores() { return ROOMS.reduce((n, r) => n + this.done[r] / R.CHORE, 0); }
    // any of it in view counts as seen. Death has to keep out of sight both of where it is and where it'll end up
    sees(t) { const q = this.things[t].off; return this.views(TO[t], t) || !q && this.views(AT[t], t); }
    views(a, t) { const y = this.you; return !y.to && y.room === HOME[t] && y.head < .5 && Math.abs(a[0] - y.yaw) < R.SIDE + a[2] && Math.abs(a[1] - y.pitch) < R.UP + a[3]; }
    behind() { return !this.you.to && !this.death.to && this.you.room === this.death.room; } // it's in the room with you
    go(room) { const y = this.you; if (this.over || y.to || room === y.room) return false; y.to = room; y.walk = 0; y.fix = null; y.fixing = 0; this.say('walk', { to: room }); return true; }
    drift(room) { const d = this.death; if (this.over || d.to || room === d.room) return false; d.to = room; d.drift = 0; d.push = null; d.pushing = 0; this.say('drift', { to: room }); return true; }
    step(dt) {
      if (this.over) return; this.t += dt; const y = this.you, d = this.death; if (this.t >= R.DAY) return this.end('late');
      if (y.to) { y.head = Math.max(0, y.head - dt / R.HEAD); if ((y.walk += dt / R.WALK) >= 1) { y.room = y.to; y.to = null; this.say('arrive', { room: y.room }); } }
      else {
        const busy = y.work && this.done[y.room] < R.CHORE, was = y.head; y.head = Math.max(0, Math.min(1, y.head + (busy ? dt : -dt) / R.HEAD)); if (was < .5 && y.head >= .5) this.say('down'); if (was >= .5 && y.head < .5) this.say('up');
        if (y.head === 1 && busy) {
          this.done[y.room] = Math.min(R.CHORE, this.done[y.room] + dt);
          for (const t of THINGS[y.room]) { const q = this.things[t]; if (!q.off) continue; q.fuse += dt; if (q.fuse >= R.CREAK && !q.creaked) { q.creaked = true; this.say('creak', { thing: t }); } if (q.fuse >= R.FUSE) return this.end('dead', t); }
          if (this.done[y.room] >= R.CHORE) { this.say('chore', { room: y.room }); if (ROOMS.every(r => this.done[r] >= R.CHORE)) return this.end('out'); }
        }
        if (y.fix && y.head < .5 && this.sees(y.fix)) { if ((y.fixing += dt / R.FIX) >= 1) { const q = this.things[y.fix], off = q.off; q.off = q.creaked = false; q.fuse = 0; this.say('fixed', { thing: y.fix, off }); y.fix = null; y.fixing = 0; } } else y.fixing = 0;
      }
      if (d.to) { if ((d.drift += dt / R.DRIFT) >= 1) { d.room = d.to; d.to = null; this.say('there', { room: d.room }); } }
      else if (d.push && d.left > 0 && HOME[d.push] === d.room && !this.things[d.push].off) {
        if (this.sees(d.push)) { if (d.pushing > 0) this.say('seen', { thing: d.push }); d.pushing = 0; }
        else if ((d.pushing += dt / R.NUDGE) >= 1) { this.things[d.push].off = true; d.left--; this.say('nudge', { thing: d.push, near: this.behind() }); d.push = null; d.pushing = 0; }
      } else d.pushing = 0;
    }
    end(how, thing) { this.over = { how, thing, chores: this.chores, t: this.t }; this.say('over', { how, thing }); }
    // how well you did: getting out beats everything, then sooner is better, then more chores
    static score(o) { return o.how === 'out' ? 100 + (R.DAY - o.t) : o.chores; }
  }
  // Somebody in a hurry. Knows only what it has seen.
  class Sleeper {
    constructor(seed, o = {}) { const r = this.rng = new Rng(seed * 17 + 3); this.o = o; this.order = ROOMS.slice().sort(() => r.next() - .5); if (r.next() < .7) this.order = ['bed', ...this.order.filter(x => x !== 'bed')]; this.sharp = o.sharp ?? r.in(.72, .96); this.check = o.check ?? r.in(.62, .95); this.plan = []; this.room = null; this.wait = 0; this.saw = 0; this.look = [0, -6]; this.fresh = true; this.read = 0; this.calm = 0; }
    sweep(all) { const r = this.rng, T = THINGS[this.room].slice().sort(() => r.next() - .5); this.plan = T.filter(() => all || r.next() < this.check); }
    think(g, dt) {
      const y = g.you, r = this.rng; if (y.to) { y.work = false; return; }
      if (this.room !== y.room) { this.room = y.room; this.sweep(false); this.wait = r.in(.15, .4); this.calm = 0; }
      for (; this.read < g.events.length; this.read++) { const e = g.events[this.read]; if (e.kind === 'creak' && y.work && r.next() < this.sharp) this.fright = Math.min(this.fright ?? 9, r.in(.25, .6)); }
      // turning your head
      const turn = (to) => { const k = 190 * dt; let ok = true; for (const i of [0, 1]) { const n = i ? 'pitch' : 'yaw', w = i ? Math.max(R.PITCH[0], Math.min(R.PITCH[1], to[1])) : Math.max(-R.YAW, Math.min(R.YAW, to[0])); const d = w - y[n]; y[n] += Math.max(-k, Math.min(k, d)); if (Math.abs(d) > 4) ok = false; } return ok; };
      if ((this.wait -= dt) > 0) return;
      if (y.work) { // head down, one eye on whatever's shiny
        if (g.behind() && y.head === 1) { if (this.saw === 0 && r.next() < this.sharp && this.calm <= 0) this.react = r.in(.35, 1.1); this.saw += dt; if (this.react && this.saw > this.react) { this.fright = 0; } } else { this.saw = 0; this.react = 0; } this.calm -= dt;
        if (this.fright !== undefined && (this.fright -= dt) <= 0) { y.work = false; this.fright = undefined; this.react = 0; this.saw = 0; this.calm = 2.2; this.sweep(true); this.wait = .35; return; }
        if (g.done[y.room] >= R.CHORE) { y.work = false; this.wait = r.in(.1, .4); } return;
      }
      if (g.done[y.room] >= R.CHORE) { const n = this.order.find(x => g.done[x] < R.CHORE); if (n) g.go(n); return; }
      if (this.plan.length) { const t = this.plan[0]; if (!turn([(AT[t][0] + TO[t][0]) / 2, (AT[t][1] + TO[t][1]) / 2])) return; if (y.fix === t) return; if (this.just === t) { this.just = null; this.plan.shift(); return; } this.look_ = (this.look_ || 0) + dt; if (this.look_ < .28) return; this.look_ = 0; if (g.things[t].off && r.next() < this.sharp) { y.fix = t; this.just = t; } else this.plan.shift(); return; }
      if (!turn([0, -10])) return; this.saw = 0; this.react = 0; this.fright = undefined; y.work = true;
    }
  }
  // Death. It sees everything, and is in no hurry.
  class Reaper {
    constructor(seed, o = {}) { const r = this.rng = new Rng(seed * 29 + 11); this.o = o; this.slow = o.slow ?? .35; this.wait = r.in(.4, 1.2); this.bold = o.bold ?? r.in(.35, .9); }
    think(g, dt) {
      const d = g.death, y = g.you, r = this.rng; if (d.to || (this.wait -= dt) > 0) return; const here = y.to || y.room, left = ROOMS.filter(x => g.done[x] < R.CHORE); if (d.push) { if (g.sees(d.push)) { d.push = null; this.wait = this.slow + r.in(.1, .5); } return; }
      if (!d.left) { if (!this.tease || this.tease < g.t) { this.tease = g.t + r.in(4, 8); if (left.includes(here) && d.room !== here) g.drift(here); else if (left.length) g.drift(r.pick(left)); } return; }
      const free = t => !g.things[t].off && !g.sees(t) && g.done[HOME[t]] < R.CHORE, per = (R.DAY - g.t) / (d.left + 1), can = THINGS[d.room].filter(free), off = THINGS[d.room].filter(t => g.things[t].off).length;
      if (d.room === here && y.head > .5 && can.length && R.CHORE - g.done[here] > R.FUSE + .8 && off < 2) { d.push = r.pick(can); this.wait = this.slow + r.in(0, .3); return; }
      if (d.room === here && !y.to && y.head < .5 && can.length && r.next() < this.bold * dt * 1.6) { d.push = can.sort((a, b) => Math.abs(AT[b][0] - y.yaw) - Math.abs(AT[a][0] - y.yaw))[0]; return; }
      if (d.room !== here && left.includes(d.room) && can.length && off < 1 && d.left > 2) { d.push = r.pick(can); this.wait = this.slow + r.in(.1, .6); return; }
      const want = left.includes(here) && (d.room !== here) && (y.head > .5 || r.next() < .5) ? here : left.find(x => x !== here && THINGS[x].every(t => !g.things[t].off)) || (left.includes(here) ? here : left[0]);
      if (want && want !== d.room) { g.drift(want); this.wait = this.slow + r.in(.1, .5); } else this.wait = .2;
    }
  }
  root.PRONE = { R, ROOMS, THINGS, ALL, HOME, AT, TO, Rng, Game, Sleeper, Reaper };
})(typeof window === 'undefined' ? globalThis : window);
