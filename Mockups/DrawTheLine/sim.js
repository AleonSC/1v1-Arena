// Draw the Line: the rules, with no drawing. One sheet of paper, 1000 by 640.
// One player runs from the start to the folded corner, the other has a pencil.
const Paper = (() => {
  const W = 1000, H = 640, Cell = 20, Cols = W / Cell, Rows = H / Cell;

  // Everything worth tuning.
  const Rules = {
    turn: 60,            // seconds each player gets to run
    speed: 140, body: 9, // the runner
    rubSlow: .35, rubReach: 28, rubPerUnit: 1, rubBack: 2, rubHole: 40, // the eraser, out of 100
    penSpeed: 900, ink: .22, inkBack: 40, inkMin: 6, strokeMax: 300,     // the pencil, out of 100
    wallDry: .35, holeDry: .8,                       // the warning before a drawing counts
    wallLife: 16, holeLife: 7, mudLife: 9,           // drawings smudge away
    holeMin: 500, holeMax: 9000, mud: .35, mudReach: 15,
    snapReach: 24, snapTime: 1.6,                    // touch the pencil and the lead snaps
    clear: 55, exit: 46, flip: .8, fall: 1
  };

  // What's printed on the sheets. Printed lines can't be rubbed out.
  const Sheets = [
    { paper: 'lined', start: [80, 100], exit: [965, 605], walls: [[[250, 0], [250, 420]], [[480, 640], [480, 220]], [[720, 0], [720, 420]]] },
    { paper: 'graph', start: [70, 320], exit: [965, 35], walls: [
      [[230, 130], [350, 130], [350, 250], [230, 250], [230, 130]], [[250, 410], [320, 520], [180, 520], [250, 410]],
      [[470, 290], [560, 230], [650, 290], [650, 410], [470, 410], [470, 290]], [[560, 0], [560, 110]], [[780, 90], [780, 330]], [[780, 480], [780, 640]]] },
    { paper: 'music', start: [70, 320], exit: [965, 605], walls: [[[180, 210], [820, 210]], [[180, 430], [820, 430]], [[500, 0], [500, 110]], [[500, 530], [500, 640]], [[400, 280], [400, 360]], [[640, 210], [640, 340]]] },
    { paper: 'lined', start: [70, 540], exit: [965, 35], walls: [[[200, 640], [380, 290]], [[330, 0], [520, 350]], [[600, 640], [740, 270]], [[720, 0], [850, 190]]] },
    { paper: 'graph', start: [70, 80], exit: [965, 605], walls: [[[330, 0], [330, 200]], [[330, 330], [330, 640]], [[330, 430], [560, 430]], [[560, 330], [560, 200], [800, 200]], [[760, 340], [760, 640]]] }
  ];

  const dist = (ax, ay, bx, by) => Math.hypot(ax - bx, ay - by);
  function near(px, py, a, b) { // closest point to p on the line a-b
    const dx = b[0] - a[0], dy = b[1] - a[1], l = dx * dx + dy * dy;
    const t = l ? Math.max(0, Math.min(1, ((px - a[0]) * dx + (py - a[1]) * dy) / l)) : 0;
    return [a[0] + dx * t, a[1] + dy * t];
  }
  const length = p => p.reduce((s, q, i) => i ? s + dist(q[0], q[1], p[i - 1][0], p[i - 1][1]) : 0, 0);
  const area = p => Math.abs(p.reduce((s, q, i) => { const n = p[(i + 1) % p.length]; return s + q[0] * n[1] - n[0] * q[1]; }, 0)) / 2;
  function inside(x, y, p) {
    let hit = false;
    for (let i = 0, j = p.length - 1; i < p.length; j = i++)
      if (p[i][1] > y !== p[j][1] > y && x < (p[j][0] - p[i][0]) * (y - p[i][1]) / (p[j][1] - p[i][1]) + p[i][0]) hit = !hit;
    return hit;
  }
  function random(seed) { // mulberry32
    let a = seed >>> 0;
    return () => { a = a + 0x6D2B79F5 | 0; let t = Math.imul(a ^ a >>> 15, 1 | a); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
  }

  // What a pencil stroke turns into: a closed loop is a hole, a scribble is a tangle, the rest is a wall.
  function kindOf(p) {
    const len = length(p), xs = p.map(q => q[0]), ys = p.map(q => q[1]);
    const size = Math.hypot(Math.max(...xs) - Math.min(...xs), Math.max(...ys) - Math.min(...ys)) || 1;
    const a = area(p), gap = dist(...p[0], ...p[p.length - 1]);
    if (gap < Math.max(26, len * .2) && a >= Rules.holeMin && a <= Rules.holeMax && 4 * Math.PI * a / (len * len) > .35) return 'hole';
    return len / size > 2.6 && size < 170 ? 'mud' : 'wall';
  }

  function start(seed) {
    const rnd = random(seed), order = Sheets.map((_, i) => i);
    for (let i = order.length - 1; i > 0; i--) { const j = Math.floor(rnd() * (i + 1)); [order[i], order[j]] = [order[j], order[i]]; }
    const g = { order, page: 0, time: Rules.turn, phase: 'play', wait: 0, clock: 0, rubber: 100, ink: 100, best: 0, events: [],
      run: { x: 0, y: 0, vx: 0, vy: 0, fall: 0, rub: false, mud: false }, pen: { x: 700, y: 200, down: false, snapped: 0, lock: false }, draft: null, strokes: [] };
    lay(g);
    return g;
  }
  const sheet = g => Sheets[g.order[g.page % g.order.length]];
  function lay(g) {
    const s = sheet(g);
    g.strokes = []; g.draft = null; g.best = 0; g.pen.lock = g.pen.down;
    Object.assign(g.run, { x: s.start[0], y: s.start[1], vx: 0, vy: 0, fall: 0 });
    g.map = field(g, false);
    g.whole = at(g.map, ...s.start);
  }
  const score = g => g.page + g.best; // sheets finished, plus how far along this one

  // Cost to the corner from every cell. With pencil, drawings make a way dearer.
  function field(g, pencil) {
    const s = sheet(g);
    if (!s.solid) {
      s.solid = new Uint8Array(Cols * Rows);
      for (let i = 0; i < s.solid.length; i++) {
        const x = (i % Cols + .5) * Cell, y = (Math.floor(i / Cols) + .5) * Cell;
        for (const w of s.walls) for (let k = 1; k < w.length; k++) { const n = near(x, y, w[k - 1], w[k]); if (dist(x, y, ...n) < 14) s.solid[i] = 1; }
      }
    }
    const extra = new Float32Array(Cols * Rows);
    const mark = (x, y, r, c) => {
      for (let v = Math.max(0, Math.floor((y - r) / Cell)); v <= Math.min(Rows - 1, Math.floor((y + r) / Cell)); v++)
        for (let u = Math.max(0, Math.floor((x - r) / Cell)); u <= Math.min(Cols - 1, Math.floor((x + r) / Cell)); u++)
          if (dist(x, y, (u + .5) * Cell, (v + .5) * Cell) <= r) extra[v * Cols + u] = Math.max(extra[v * Cols + u], c);
    };
    if (pencil) for (const k of g.strokes) {
      if (k.age < .25) continue;
      const c = k.kind === 'wall' ? (g.rubber > 25 ? 4 : 14) : k.kind === 'hole' ? 40 : 2;
      for (const p of k.pts) mark(p[0], p[1], k.kind === 'mud' ? 16 : 17, c);
      if (k.kind === 'hole') for (let i = 0; i < extra.length; i++) if (inside((i % Cols + .5) * Cell, (Math.floor(i / Cols) + .5) * Cell, k.pts)) extra[i] = 40;
    }
    // Whole costs (10 a cell, 14 across a corner), so the queue is a row of buckets.
    const cost = new Float64Array(Cols * Rows).fill(Infinity), queue = [[cell(...s.exit)]];
    cost[queue[0][0]] = 0;
    for (let c = 0; c < queue.length; c++) for (const i of queue[c] || []) {
      if (cost[i] !== c) continue;
      const u = i % Cols, v = Math.floor(i / Cols);
      for (let dv = -1; dv < 2; dv++) for (let du = -1; du < 2; du++) {
        const a = u + du, b = v + dv, j = b * Cols + a;
        if (!du && !dv || a < 0 || b < 0 || a >= Cols || b >= Rows || s.solid[j]) continue;
        if (du && dv && (s.solid[v * Cols + a] || s.solid[b * Cols + u])) continue;
        const n = c + (du && dv ? 14 : 10) * (1 + extra[j]);
        if (n < cost[j]) { cost[j] = n; (queue[n] = queue[n] || []).push(j); }
      }
    }
    return cost;
  }
  const cell = (x, y) => Math.max(0, Math.min(Rows - 1, Math.floor(y / Cell))) * Cols + Math.max(0, Math.min(Cols - 1, Math.floor(x / Cell)));
  function at(map, x, y) { // the cheapest cell around a point: next to a wall your own may be closed
    const i = cell(x, y); if (map[i] < Infinity) return map[i];
    let c = Infinity; for (const d of [-1, 1, -Cols, Cols]) if (map[i + d] < c) c = map[i + d];
    return c;
  }

  function finish(g) {
    const d = g.draft; g.draft = null;
    if (!d || length(d) < 16) return;
    let kind = kindOf(d);
    if (kind === 'hole' && inside(...sheet(g).start, d)) kind = 'wall';
    if (kind === 'hole') g.strokes.filter(s => s.kind === 'hole').slice(0, -1).forEach(s => s.age = Math.max(s.age, Rules.holeLife - .4)); // two at most
    g.strokes.push({ kind, pts: d, age: 0 });
    g.events.push(kind);
  }

  function step(g, dt, run, pen) {
    if (g.phase === 'over') return;
    g.clock += dt;
    if (g.phase === 'flip') { if ((g.wait -= dt) <= 0) { g.page++; g.phase = 'play'; lay(g); } return; }
    g.time -= dt;
    if (g.time <= 0) { g.time = 0; g.phase = 'over'; g.draft = null; g.events.push('over'); return; }
    const s = sheet(g), r = g.run, p = g.pen;

    // The pencil follows the hand, but only so fast.
    const far = dist(pen.x, pen.y, p.x, p.y), go = Math.min(far, Rules.penSpeed * dt);
    if (far > 0) { p.x += (pen.x - p.x) / far * go; p.y += (pen.y - p.y) / far * go; }
    p.x = Math.max(0, Math.min(W, p.x)); p.y = Math.max(0, Math.min(H, p.y));
    p.snapped = Math.max(0, p.snapped - dt); p.down = pen.down;
    if (!pen.down) { p.lock = false; finish(g); }
    if (!g.draft) g.ink = Math.min(100, g.ink + Rules.inkBack * dt);
    const banned = dist(p.x, p.y, ...s.exit) < Rules.clear || dist(p.x, p.y, ...s.start) < Rules.clear;
    if (pen.down && !p.lock && !p.snapped) {
      if (!g.draft && !banned && g.ink > Rules.inkMin) { g.draft = [[p.x, p.y]]; g.draft.len = 0; }
      if (g.draft) {
        const q = g.draft[g.draft.length - 1], l = dist(p.x, p.y, ...q);
        if (l >= 5) { g.draft.push([p.x, p.y]); g.draft.len += l; g.ink = Math.max(0, g.ink - l * Rules.ink); }
        if (!r.fall && dist(p.x, p.y, r.x, r.y) < Rules.snapReach) { g.draft = null; p.snapped = Rules.snapTime; p.lock = true; g.events.push('snap'); }
        else if (banned || g.ink <= 0 || g.draft.len > Rules.strokeMax) { finish(g); p.lock = true; }
      }
    }

    // Drawings dry, count, and smudge away.
    for (const k of g.strokes) k.age += dt;
    g.strokes = g.strokes.filter(k => k.age < Rules[k.kind + 'Life']);

    g.rubber = Math.min(100, g.rubber + (run.rub ? 0 : Rules.rubBack * dt));
    if (r.fall) { if ((r.fall -= dt) <= 0) Object.assign(r, { x: s.start[0], y: s.start[1], fall: 0 }); r.vx = r.vy = 0; return; }

    r.rub = !!run.rub && g.rubber > 0;
    if (r.rub) erase(g);
    r.mud = g.strokes.some(k => k.kind === 'mud' && k.pts.some(q => dist(r.x, r.y, ...q) < Rules.mudReach));
    const m = Math.hypot(run.x, run.y), v = Rules.speed * (r.rub ? Rules.rubSlow : 1) * (r.mud ? Rules.mud : 1) / Math.max(1, m);
    r.vx = run.x * v; r.vy = run.y * v; r.x += r.vx * dt; r.y += r.vy * dt;
    r.held = false; // up against pencil that the eraser would get through
    for (let n = 0; n < 2; n++) {
      for (const w of s.walls) block(r, w, 4);
      for (const k of g.strokes) if (k.kind === 'wall' && k.age > Rules.wallDry && block(r, k.pts, 2)) r.held = true;
      r.x = Math.max(Rules.body, Math.min(W - Rules.body, r.x)); r.y = Math.max(Rules.body, Math.min(H - Rules.body, r.y));
    }
    if (g.strokes.some(k => k.kind === 'hole' && k.age > Rules.holeDry && inside(r.x, r.y, k.pts))) { r.fall = Rules.fall; g.events.push('fall'); return; }
    if (g.whole > 0) g.best = Math.min(.99, Math.max(g.best, 1 - at(g.map, r.x, r.y) / g.whole));
    if (dist(r.x, r.y, ...s.exit) < Rules.exit) { finish(g); g.phase = 'flip'; g.wait = Rules.flip; g.best = 1; g.events.push('flip'); }
  }
  function block(r, line, half) {
    let hit = false;
    for (let i = 1; i < line.length; i++) {
      const n = near(r.x, r.y, line[i - 1], line[i]), d = dist(r.x, r.y, ...n), min = Rules.body + half;
      if (d < min && d > 0) { hit = true; r.x = n[0] + (r.x - n[0]) / d * min; r.y = n[1] + (r.y - n[1]) / d * min; }
    }
    return hit;
  }
  function erase(g) {
    const r = g.run, out = []; let gone = false;
    for (const k of g.strokes) {
      const hit = k.pts.map(q => dist(r.x, r.y, ...q) < Rules.rubReach);
      if (!hit.includes(true) || g.rubber <= 0) { out.push(k); continue; }
      gone = true;
      if (k.kind === 'hole') { g.rubber = Math.max(0, g.rubber - Rules.rubHole); continue; } // rub out the rim and it closes
      let part = [];
      const keep = () => { if (part.length > 1) out.push({ ...k, pts: part }); part = []; };
      k.pts.forEach((q, i) => { if (hit[i]) { keep(); g.rubber = Math.max(0, g.rubber - 5 * Rules.rubPerUnit); } else part.push(q); });
      keep();
    }
    g.strokes = out;
    if (gone) g.events.push('rub');
  }

  // The bots. Both plan on the same map.
  function route(map, x, y, steps) {
    const out = [[x, y]]; let i = cell(x, y);
    for (let n = 0; n < steps && map[i] !== 0; n++) {
      let b = i, c = map[i]; const u = i % Cols, v = Math.floor(i / Cols);
      for (let dv = -1; dv < 2; dv++) for (let du = -1; du < 2; du++) {
        const a = u + du, w = v + dv; if (a < 0 || w < 0 || a >= Cols || w >= Rows) continue;
        const j = w * Cols + a;
        if (du && dv && (map[v * Cols + a] === Infinity || map[w * Cols + u] === Infinity)) continue;
        if (map[j] < c) { c = map[j]; b = j; }
      }
      if (b === i) break; i = b; out.push([(i % Cols + .5) * Cell, (Math.floor(i / Cols) + .5) * Cell]);
    }
    return out;
  }
  function runBot() {
    let next = 0, out = { x: 0, y: 0, rub: false };
    return g => {
      if (g.clock < next && g.clock > next - 1) return out;
      next = g.clock + .12;
      const r = g.run, way = route(field(g, true), r.x, r.y, 6), t = way[Math.min(2, way.length - 1)], goal = way.length < 2 ? sheet(g).exit : t;
      const d = dist(...goal, r.x, r.y) || 1;
      const rub = g.rubber > 4 && g.strokes.some(k => k.age > .25 && (k.kind === 'wall' ? way.slice(0, 3) : k.kind === 'hole' && k.age > .3 ? way.slice(0, 2) : []).some(w => k.pts.some(q => dist(...w, ...q) < 14)));
      return out = { x: (goal[0] - r.x) / d, y: (goal[1] - r.y) / d, rub };
    };
  }
  function penBot(seed) {
    const rnd = random(seed); let plan = [], next = .8, page = 0, x = 700, y = 200, last = 0;
    return g => {
      const dt = Math.max(0, Math.min(.05, g.clock - last)); last = g.clock;
      if (g.page !== page || g.pen.snapped || g.phase !== 'play') { page = g.page; plan = []; next = g.clock + .7; }
      if (!plan.length && g.clock > next && g.ink > 30 && !g.run.fall) {
        const way = route(field(g, true), g.run.x, g.run.y, 18), free = (px, py) => px > 8 && py > 8 && px < W - 8 && py < H - 8 && !sheet(g).walls.some(w => w.some((q, i) => i && dist(px, py, ...near(px, py, w[i - 1], q)) < 6));
        let pick = null;
        for (let i = 7; i < way.length - 1; i += 2) { // where the way is narrowest, a little ahead
          const [cx, cy] = way[i], a = Math.atan2(way[i + 1][1] - way[i - 1][1], way[i + 1][0] - way[i - 1][0]) + Math.PI / 2, reach = k => { let l = 0; while (l < 85 && free(cx + Math.cos(a) * l * k, cy + Math.sin(a) * l * k)) l += 5; return l; };
          const up = reach(1), down = reach(-1), wide = up + down + rnd() * 50;
          if (dist(cx, cy, ...sheet(g).exit) > 90 && (!pick || wide < pick.wide)) pick = { cx, cy, a, up, down, wide };
        }
        if (pick) {
          const { cx, cy, a, up, down } = pick, roll = rnd();
          if (roll < .3) { const s = rnd() * 6; for (let i = 0; i <= 18; i++) plan.push([cx + Math.cos(s + i / 18 * 6.28) * 32, cy + Math.sin(s + i / 18 * 6.28) * 32]); }
          else if (roll < .48) for (let i = 0; i < 9; i++) plan.push([cx + (i % 2 ? 26 : -26), cy - 26 + i * 6.5]);
          else for (let i = 0; i <= 12; i++) { const l = -down + (up + down) * i / 12, b = Math.sin(i / 2) * 3; plan.push([cx + Math.cos(a) * l + b, cy + Math.sin(a) * l + b]); }
          plan.fresh = true;
        }
      }
      if (!plan.length) return { x, y, down: false };
      let go = 520 * dt;
      const down = !plan.fresh;
      while (plan.length && go > 0) {
        const [tx, ty] = plan[0], d = dist(tx, ty, x, y);
        if (d <= go) { x = tx; y = ty; go -= d; plan.shift(); if (plan.fresh) { plan.fresh = false; break; } }
        else { x += (tx - x) / d * go; y += (ty - y) / d * go; go = 0; }
      }
      if (!plan.length) next = g.clock + .3 + rnd() * .5;
      return { x, y, down };
    };
  }

  return { W, H, Rules, Sheets, start, step, sheet, score, kindOf, length, dist, inside, field, at, runBot, penBot };
})();
if (typeof module !== 'undefined') module.exports = Paper;
