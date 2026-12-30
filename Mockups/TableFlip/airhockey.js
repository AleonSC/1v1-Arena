// Air hockey on the table: what hockey.js works out, drawn.
(function () {
  'use strict';
  const { V, clamp, HIGH, shadow } = FLIP, { L, W, PUCK, MALLET, TO } = RINK, Z = HIGH + .0012, SKILL = .45;
  self.AirHockey = class {
    constructor(table) {
      this.table = table; this.group = new THREE.Group(); this.rink = new Hockey(Date.now() & 0xffff); this.go = 0; this.keys = false; this.gone = 0;
      const mat = (color, o = {}) => new THREE.MeshPhysicalMaterial({ color, roughness: .28, clearcoat: .8, clearcoatRoughness: .1, envMapIntensity: .8, ...o }), lathe = (q, m) => new THREE.Mesh(new THREE.LatheGeometry(q.map(([x, y]) => new THREE.Vector2(x, y)), 48), m);
      const puck = this.puck = new THREE.Group(); puck.add(lathe([[0, .0005], [PUCK - .001, .0005], [PUCK, .002], [PUCK, .008], [PUCK - .002, .0095], [PUCK * .72, .0095], [PUCK * .68, .0085], [0, .0085]], mat('#d8302a')));
      this.mallets = ['#2f6fd6', '#f0b429'].map(c => { const g = new THREE.Group(); g.add(lathe([[0, .001], [MALLET - .002, .001], [MALLET, .004], [MALLET, .020], [MALLET - .004, .026], [MALLET * .80, .027], [MALLET * .68, .020], [MALLET * .42, .018], [MALLET * .36, .026], [MALLET * .33, .048], [MALLET * .40, .058], [MALLET * .34, .068], [MALLET * .16, .073], [0, .074]], mat(c))); return g }); this.dark = [puck, ...this.mallets].map((m, i) => { const d = shadow(), r = (i ? MALLET : PUCK) * 2.7; d.scale.set(r, 1, r); this.group.add(m, d); return d });
    }
    get busy() { return false }
    info() { const r = this.rink; return { kind: 'hockey', score: r.score, winner: r.winner } }
    again() { this.rink.again(); this.begin(); this.table.words(`First to ${TO}`) }
    begin() { this.go = .9; this.rink.acc = 0 }
    let() { }
    point(what, p, dx, dy, touch) { if (!p || what === 'up' || what === 'over' && touch) return; this.keys = false; const u = this.table.up === 1 ? 0 : touch ? .07 : 0; this.rink.aim(0, p[0] + u, p[1]) } // a finger would lie on the mallet: that goes a little ahead of it
    tick(dt, on, top) {
      const r = this.rink, m = r.hands[0], T = this.table;
      if (on) {
        const d = T.down, x = (d.has('ArrowRight') ? 1 : 0) - (d.has('ArrowLeft') ? 1 : 0), y = (d.has('ArrowUp') ? 1 : 0) - (d.has('ArrowDown') ? 1 : 0); if (x || y) { const v = 1.9 * dt / Math.hypot(x, y); this.keys = true; if (T.up === 1) r.aim(0, m.tx + x * v, m.ty + y * v); else r.aim(0, m.tx + y * v, m.ty - x * v) }
        if (this.go > 0) this.go -= dt; else { r.think(1, dt, SKILL); for (const [what, hard, by] of r.run(dt)) { T.sound(what, hard); if (what === 'goal') { T.words(r.winner === null ? (by ? 'Goal for your rival' : 'Goal!') : by ? 'Your rival won' : 'You won!'); this.fell = 0; T.tell() } } }
      }
      const p = r.puck; if (p.gone) this.fell = (this.fell || 0) + dt; else this.fell = 0; this.puck.visible = !p.gone || this.fell < .1; this.puck.position.copy(V(clamp(p.x, -L - .03, L + .03), p.y, Z - (p.gone ? this.fell * .4 : 0))); this.puck.rotation.y += on ? (p.vx + p.vy) * dt * 2 : 0;
      this.mallets.forEach((g, i) => g.position.copy(V(r.hands[i].x, r.hands[i].y, Z))); this.dark.forEach((d, i) => { const q = i ? r.hands[i - 1] : p; d.visible = i > 0 || !p.gone; d.position.copy(V(q.x * 1.008, q.y * 1.012, Z + .0004 + i * 1e-4)) });
    }
    look(tall) { return tall ? { to: V(-2.38, 0, 1.98), at: V(-.16, 0, HIGH - .06), fov: 58, ease: 7 } : { to: V(-2.05, 0, 1.62), at: V(-.12, 0, HIGH - .04), fov: 47, ease: 7 } }
  };
})();
