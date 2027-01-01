// Six stages for Skysunder that hang in the void. Each is a list of pieces in metres: x right, y up, z ahead, the fight starting at (-4, 5, 9) and the arena
// a circle of 75 m round the middle, from 20 m below to 26 m above. storm.js draws the fight in them.
const Stages = (() => {
  let K, V, gl;
  const TAU = 6.28318, hex = h => [1, 3, 5].map(i => parseInt(h.slice(i, i + 2), 16) / 255), lin = c => c.map(v => v ** 2.2);
  const random = seed => () => { seed = (seed * 1664525 + 1013904223) >>> 0; return seed / 4294967296; };
  const way = (yaw, up) => { const a = yaw * TAU / 360, b = up * TAU / 360; return [Math.sin(a) * Math.cos(b), Math.sin(b), Math.cos(a) * Math.cos(b)]; };

  // ---- building: faces with a colour, flat, each knowing where its own edges are
  function builder(seed) {
    const add = (a, b, k = 1) => V.add(a, b, k), sub = V.sub, unit = V.unit, cross = V.cross, dot = V.dot, r = random(seed), pieces = [], out = []; let here = [];
    const span = (a, b) => a + (b - a) * r();
    const piece = (name, at, size) => { if (here.length) out.push(here); here = []; if (name) pieces.push({ name, at, size }); };
    const face = (pts, color, heat, edges, from) => { // from: a spot inside, so that every face looks outwards
      const c = pts.reduce((a, b) => add(a, b), [0, 0, 0]).map(v => v / pts.length); let n = [0, 0, 0]; pts.forEach((p, i) => { n = add(n, cross(sub(p, c), sub(pts[(i + 1) % pts.length], c))); });
      if (dot(n, sub(c, from)) < 0) { pts = pts.slice().reverse(); if (edges) edges = edges.slice(0, -1).reverse().concat(edges[edges.length - 1]); n = n.map(v => -v); }
      here.push({ pts, color, heat, edges, c, n: unit(n) });
    };
    const frame = d => { const z = unit(d), x = unit(cross(Math.abs(z[1]) > .9 ? [1, 0, 0] : [0, 1, 0], z)); return [x, cross(z, x), z]; };
    // A solid cut out of a box by flats. planes: [normal, how far out]; then stretched, turned (axes) and put in its place
    function cut(planes, at, size, axes, color, paint) {
      let polys = []; const s = 1.6;
      for (const a of [0, 1, 2]) for (const q of [-1, 1]) { const b = (a + 1) % 3, c = (a + 2) % 3, p = (u, v) => { const o = [0, 0, 0]; o[a] = q * s; o[b] = u * s; o[c] = v * s; return o; }; const f = [p(-1, -1), p(1, -1), p(1, 1), p(-1, 1)]; polys.push(q > 0 ? f : f.reverse()); }
      for (const [n, d] of planes) {
        const next = [], rim = [];
        for (const f of polys) { const g = []; f.forEach((a, i) => { const b = f[(i + 1) % f.length], da = dot(a, n) - d, db = dot(b, n) - d; if (da <= 0) g.push(a); if (da * db < 0) { const m = add(a, sub(b, a), da / (da - db)); g.push(m); rim.push(m); } }); if (g.length > 2) next.push(g); }
        if (rim.length > 2) { const c = rim.reduce((a, b) => add(a, b), [0, 0, 0]).map(v => v / rim.length), [x, y] = frame(n); rim.sort((a, b) => Math.atan2(dot(sub(a, c), y), dot(sub(a, c), x)) - Math.atan2(dot(sub(b, c), y), dot(sub(b, c), x))); const ring = rim.filter((p, i) => V.len(sub(p, rim[(i + 1) % rim.length])) > 1e-4); if (ring.length > 2) next.push(ring); }
        polys = next;
      }
      const put = p => add(add(add(at, axes[0], p[0] * size[0]), axes[1], p[1] * size[1]), axes[2], p[2] * size[2]);
      for (const f of polys) { const n = unit(f.reduce((a, _, i) => add(a, cross(sub(f[i], f[0]), sub(f[(i + 1) % f.length], f[0]))), [0, 0, 0])), [c, h] = paint ? paint(n) : [color, 0], v = .88 + .2 * r(); face(f.map(put), c.map(x => x * v), h, null, put([0, 0, 0])); }
    }
    const axesOf = (up, spin) => { const [x, y, z] = frame(up), c = Math.cos(spin), s = Math.sin(spin); return [add(x.map(v => v * c), y, s), z, add(y.map(v => v * c), x, -s)]; };
    const B = {
      r, span, add, unit, cross, piece, face, frame,
      // a boulder; flat: cut level on top; taper: runs to a point below; heat: what its underside has of it
      rock(at, size, { color, flat = false, taper = .35, lean = [0, 1, 0], flats = 16, under = 0, top, name } = {}) {
        if (name) piece(name, at, size); const planes = [];
        for (let i = 0; i < flats; i++) { const y = 1 - 2 * (i + .5) / flats, a = i * 2.39996 + r() * .8, q = Math.sqrt(1 - y * y), n = unit([Math.cos(a) * q, y + (flat ? (y < .2 ? taper * -.9 : 0) : 0), Math.sin(a) * q]); planes.push([n, flat && y < 0 ? .62 + .25 * r() : .80 + .22 * r()]); }
        if (flat) { planes.push([[0, 1, 0], .22]); for (let i = 0; i < 4; i++) { const a = r() * TAU; planes.push([unit([Math.cos(a) * .35, 1, Math.sin(a) * .35]), .42 + .1 * r()]); } }
        cut(planes, at, size, axesOf(lean, r() * TAU), color, n => [flat && n[1] > .9 && top ? top : color, n[1] < -.25 ? under : 0]);
      },
      // a splinter from a to b, thickest a third of the way along
      shard(a, b, wide, { color, heat = 0, flats = 7, name } = {}) {
        const d = sub(b, a), l = V.len(d); if (name) piece(name, a, [wide, l, wide]); const planes = []; for (let i = 0; i < flats; i++) { const t = (i + r() * .6) / flats * TAU; planes.push([unit([Math.cos(t), .20 + .1 * r(), Math.sin(t)]), .62 + .18 * r()], [unit([Math.cos(t + .4), -.75 - .5 * r(), Math.sin(t + .4)]), .78 + .15 * r()]); }
        cut(planes, add(a, d, .36), [wide, l * .42, wide], axesOf(d, r() * TAU), color, () => [color, heat]);
      },
      // a six-sided crystal that ends in a point
      crystal(a, d, long, wide, color) {
        const planes = [], t0 = r(); for (let i = 0; i < 6; i++) { const t = t0 + i / 6 * TAU; planes.push([[Math.cos(t), 0, Math.sin(t)], .70 + .20 * r()], [unit([Math.cos(t) * long * .5, wide * (1.3 + .8 * r()), Math.sin(t) * long * .5]), (wide * 1.0) / Math.hypot(long * .5, wide * 1.6) * (1.25 + .25 * r())]); }
        planes.push([[0, -1, 0], 1]); cut(planes, add(a, unit(d), long * .5), [wide, long * .5, wide], axesOf(d, 0), color);
      },
      block(at, half, axes, color, chip = .1, heat = 0) { const planes = [[1, 0, 0], [-1, 0, 0], [0, 1, 0], [0, -1, 0], [0, 0, 1], [0, 0, -1]].map(n => [n, 1]); for (let i = 0; i < 5; i++) { const n = unit([r() - .5, r() - .5, r() - .5].map(v => Math.sign(v) * (.5 + Math.abs(v)))); planes.push([n, Math.abs(n[0]) + Math.abs(n[1]) + Math.abs(n[2]) - chip * (1 + 3 * r())]); } cut(planes, at, half, axes, color, () => [color, heat]); },
      // a tube along points, `sides` flats round it
      tube(pts, radii, sides, color, { flat = [1, 1], closed = false, rings = false, heat = 0 } = {}) {
        const n = pts.length, loop = pts.map((p, i) => { const t = unit(sub(pts[closed ? (i + 1) % n : Math.min(n - 1, i + 1)], pts[closed ? (i + n - 1) % n : Math.max(0, i - 1)])); return { p, t }; }); let x = frame(loop[0].t)[0];
        const at = loop.map(({ p, t }, i) => { x = unit(sub(x, t.map(v => v * dot(x, t)))); const y = cross(t, x), R = Array.isArray(radii) ? radii[i] : radii; return Array.from({ length: sides }, (_, k) => { const a = (k + .5) / sides * TAU; return add(add(p, x, Math.cos(a) * R * flat[0]), y, Math.sin(a) * R * flat[1]); }); });
        for (let i = 0; i < (closed ? n : n - 1); i++) for (let k = 0; k < sides; k++) { const A = at[i], C = at[(i + 1) % n], m = (k + 1) % sides; face([A[k], A[m], C[m], C[k]], color.map(v => v * (.94 + .1 * r())), heat, [rings, sides < 7, rings, sides < 7], add(loop[i].p, sub(loop[(i + 1) % n].p, loop[i].p), .5)); }
        if (!closed) { face(at[0], color, heat, null, pts[1]); face(at[n - 1], color, heat, null, pts[n - 2]); }
      },
      // a length of chain: links turned a quarter each time
      chain(a, b, size, color, sag = 0) {
        const l = V.len(sub(b, a)), n = Math.max(2, Math.round(l / (size * 2.15))), on = u => add(add(a, sub(b, a), u), [0, -1, 0], sag * 4 * u * (1 - u));
        for (let i = 0; i < n; i++) { const p = on((i + .5) / n), d = unit(sub(on((i + 1) / n), on(i / n))), [x, y] = frame(d), q = i % 2 ? x : y, w = []; for (let k = 0; k < 14; k++) { const t = k / 14 * TAU, c = Math.cos(t), s = Math.sin(t); w.push(add(add(p, d, c * size * .55 + Math.sign(c) * size * .85 * Math.min(1, Math.abs(c) * 3)), q, s * size * .78)); } B.tube(w, size * .25, 4, color, { closed: true }); }
      },
      // Crumbs: a belt of small stuff, for depth only
      dust(n, color, where, low = .15, high = .9) { piece(); for (let i = 0; i < n; i++) { const [at, k = 1] = where(i, r), s = span(low, high) * k; B.rock(at, [s * span(.6, 1.6), s * span(.5, 1.1), s * span(.6, 1.6)], { color, flats: 8, lean: [r() - .5, r() - .5, r() - .5] }); } },
      done() {
        piece(); const data = []; let count = 0;
        for (const group of out) {
          const sums = new Map(), key = p => p.map(v => Math.round(v * 200)).join(), faces = [];
          for (const f of group) { faces.push(f); for (const p of f.pts) { const k = key(p), s = sums.get(k); sums.set(k, s ? add(s, f.n) : f.n); } }
          for (const f of faces) f.pts.forEach((p, i) => { const q = f.pts[(i + 1) % f.pts.length], e = sub(q, p), real = !f.edges || f.edges[i], h = real ? V.len(cross(e, sub(f.c, p))) / Math.max(1e-6, V.len(e)) : 1000, o = k => unit(sums.get(key(k)) || f.n);
            for (const [v, s, w] of [[f.c, h, f.n], [p, real ? 0 : 1000, o(p)], [q, real ? 0 : 1000, o(q)]]) data.push(...v, ...f.n, ...w, ...f.color, f.heat, s); count += 3; });
        }
        return { data: new Float32Array(data), count, pieces };
      },
    };
    return B;
  }

  // ---- the six
  const around = (n, r0, r1, low, high) => (i, r) => { const a = r() * TAU, d = r0 + (r1 - r0) * Math.sqrt(r()); return [[Math.cos(a) * d, low + (high - low) * r(), Math.sin(a) * d], 1 + Math.max(0, d - 60) * .02]; };
  const clear = ([x, , z], room = 15) => Math.hypot(x + 3, z - 7) > room; // where the fight starts
  const STAGES = {
    horizon: {
      name: 'Event Horizon', idea: 'Shards circle a black hole. Knock someone towards it and it drags them further.', kind: 1, land: [196, 14, .23], sun: [205, 24],
      colors: { deep: '#0b0814', cloud: '#2b1836', edge: '#5d3040', keyTint: '#ffdcae', shade: '#a088c8', hot: '#fff2d2', mid: '#ffab3f', low: '#8c3416' },
      build(b) {
        const stone = hex('#6a5a72'), pale = hex('#8f7a86'), hole = way(196, 14);
        b.rock([-3, -7.5, 2], [17, 7, 13], { color: stone, flat: true, top: pale, name: 'Floor' });
        for (let k = 0; k < 15; k++) { const a = k * .74 + .5, d = 19 + k * 3.3, at = [Math.cos(a) * d, Math.sin(k * 1.9) * 9 + 3, Math.sin(a) * d]; if (!clear(at)) continue; const t = b.unit(b.add(b.add([-Math.sin(a), 0, Math.cos(a)], hole, .9), [0, 1, 0], .5)), l = b.span(12, 21); b.shard(b.add(at, t, -l * .4), b.add(at, t, l * .6), b.span(2.6, 4.2), { color: k % 3 ? stone : pale, name: 'Shard' }); }
        for (const [x, y, z, s] of [[26, -9, -18, 10], [-34, -4, -24, 11], [-30, 9, 27, 7], [36, 4, 22, 9], [6, -12, 42, 11], [-8, 16, -52, 8], [-44, -10, 34, 9], [42, 10, 46, 8], [-14, 6, 62, 9], [60, -6, -8, 8]]) b.rock([x, y, z], [s, s * .5, s * .8], { color: stone, flat: true, top: pale, name: 'Ledge' });
        const c = hole.map(v => v * 230), x = b.unit(b.cross([0, 1, 0], hole)), side = b.add(x.map(v => v * .955), [0, 1, 0], -.296), deep = b.unit(b.add(hole, [0, 1, 0], .02)); // they lie in the disc
        b.dust(230, stone, (i, r) => { const a = r() * TAU, d = 75 + 135 * r(), p = b.add(b.add(c, side, Math.cos(a) * d * 1.15), deep, Math.sin(a) * d * .8); return [b.add(p, [0, 1, 0], (r() - .5) * 9), 1.5 + r() * 2]; });
      },
    },
    moon: {
      name: 'Shattered Moon', idea: 'Broad plates of crust to fly under and hide behind. Smash someone through one and it breaks.', kind: 2, land: [200, 15, .28], sun: [95, 34],
      colors: { deep: '#070a18', cloud: '#172444', edge: '#33506f', keyTint: '#e9f2ff', shade: '#6f86b8', hot: '#e6fff0', mid: '#3df0a4', low: '#0c6e62' },
      build(b) {
        const stone = hex('#767f92'), pale = hex('#a3adbc');
        const plates = [[-3, -7, 3, 17, 0, 0], [22, -2, -16, 14, .18, .1], [-29, 3, -14, 15, -.22, .12], [4, 13, -34, 13, .05, .3], [34, 11, 18, 12, .3, -.1], [-28, -6, 30, 13, -.1, -.2], [-46, 15, 8, 11, -.35, 0], [14, -11, 38, 14, .1, -.1], [47, -6, -28, 13, .2, .2], [-18, -13, -46, 15, 0, .15], [16, 21, 6, 8, .1, .25], [-14, 8, 58, 13, .1, .2], [46, 2, 48, 12, -.2, .1], [-56, -4, 32, 10, .2, -.2]];
        for (const [x, y, z, s, lx, lz] of plates) b.rock([x, y, z], [s, s * .34, s * .82], { color: stone, top: pale, flat: true, taper: .1, lean: [lx, 1, lz], under: .5, flats: 18, name: 'Plate' });
        for (const [x, y, z, h] of [[17, 4, -11, 15], [-24, 9, -19, 17], [27, 4, -24, 11], [-33, -1, 26, 14], [39, -1, -33, 18], [8, -5, 43, 13], [50, 6, 44, 12], [-20, 12, 62, 11], [-12, -8, -41, 13]]) b.shard([x, y - 5, z], [x + b.span(-3, 3), y + h, z + b.span(-3, 3)], b.span(2.4, 3.6), { color: stone, heat: .5, name: 'Spire' });
        b.dust(170, stone, around(0, 30, 150, -40, 50), .2, 1.5);
      },
    },
    eater: {
      name: 'Star-Eater', idea: 'Fight inside the ribs of something that ate suns. Its skull watches, and every rib can be snapped.', kind: 0, land: [180, 10, .2], sun: [70, 46],
      colors: { deep: '#04100f', cloud: '#0e2b2c', edge: '#2a5a50', keyTint: '#fff3d4', shade: '#6d9a90', hot: '#fff0c0', mid: '#ff8a22', low: '#8c2c10' },
      build(b) {
        const bone = hex('#b9ab8c'), old = hex('#8a8068'), dark = hex('#171412');
        const spine = Array.from({ length: 30 }, (_, i) => { const u = i / 29; return [Math.sin(u * 2.6) * 11 - 5, 25 + Math.sin(u * 3.1) * 5 - Math.max(0, u - .82) * 60, 72 - u * 150]; });
        b.piece('Spine', spine[14], [5, 5, 150]);
        for (let i = 0; i < 29; i++) { const p = spine[i], q = spine[i + 1], m = b.add(p, V.sub(q, p), .5), ax = b.frame(V.sub(q, p)); b.block(m, [2.1, 1.9, 2.1], ax, i % 2 ? bone : old, .35); b.shard(b.add(m, [0, 1, 0]), b.add(m, [0, 7.5 + Math.sin(i * 1.7), 1.5]), 1.2, { color: bone }); }
        for (let k = 0; k < 8; k++) for (const s of [-1, 1]) { // the ribs, some of them broken off
          const c = spine[2 + k * 3], big = Math.sin(.35 + k * .31) * .35 + .78, end = [1, .55, 1, 1, .42, 1, .7, 1, 1][(k * 2 + (s > 0 ? 3 : 0)) % 9], n = 15, pts = [], rad = []; b.piece('Rib', [c[0] + s * 27 * big, 4, c[2]], [2, 40, 2]);
          for (let i = 0; i <= n; i++) { const u = i / n * end, a = u * 2.75; pts.push([c[0] + s * (1.5 + Math.sin(a) * 29 * big), c[1] - 1 - (1 - Math.cos(a)) * 21 * big, c[2] + Math.sin(u * 3) * 4]); rad.push(2.35 * (1 - u * .68) * (i === n && end < 1 ? .55 : 1)); }
          b.tube(pts, rad, 6, k % 3 ? bone : old, { flat: [1.25, .8] });
        }
        // the skull, turned round to look at whoever is fighting
        b.piece('Skull', [-2, 3, -96], [30, 30, 40]); const at = (x, y, z) => [x * 1.25 - 6, y * 1.25 + 8, z * 1.25 - 96], X = [[1, 0, 0], [0, 1, 0], [0, 0, 1]];
        b.rock(at(0, 9, -8), [21, 16, 20], { color: bone, flats: 30 }); b.rock(at(0, 14.5, 3), [16, 6, 10], { color: bone, flats: 18 }); // the brow
        b.block(at(0, -1, 13), [6.4, 7.5, 12], [[1, 0, 0], b.unit([0, 1, .28]), b.unit([0, -.28, 1])], bone, .30); b.rock(at(0, -5, 23), [7.5, 5, 6], { color: bone, flats: 16 }); // the snout
        for (const s of [-1, 1]) {
          b.rock(at(s * 10.2, 4.5, 8.5), [6.6, 5.6, 3.6], { color: dark, flats: 14 }); b.rock(at(s * 15.5, -2.5, 3), [5, 4, 9], { color: old, flats: 12 }); b.rock(at(s * 2.9, 0, 26.2), [1.9, 3, 1.6], { color: dark, flats: 9 }); // sockets, cheeks, nose
          b.shard(at(s * 2, 11.5, 13), at(s * 25, 18, 1), 3.4, { color: old });
          const horn = [], hr = []; for (let i = 0; i <= 11; i++) { const u = i / 11; horn.push(at(s * (15 + 21 * Math.sin(u * 2.1)), 15 + 27 * u * u, -8 - 9 * u + 24 * u * u)); hr.push(5.6 * (1 - u) + .2); } b.tube(horn, hr, 6, old, { rings: true });
          for (let i = 0; i < 6; i++) { const x = s * (i < 4 ? 7.6 - i * .25 : 5.6 - (i - 4) * 3), z = 6 + i * 4 - Math.max(0, i - 4) * 1.5; b.shard(at(x, -5.5, z), at(x * 1.02, -13.5 - 3.5 * (i % 2), z + 1), 1.9, { color: bone }); b.shard(at(x * 1.05, -19, z - 1), at(x * 1.02, -13 - 2 * (i % 2), z + .5), 1.5, { color: bone }); }
          b.rock(at(s * 12, -11, -3), [4.5, 11, 7], { color: old, flats: 12 });
        }
        b.rock(at(0, -21, 11), [11.5, 4.5, 20], { color: old, flats: 18 });
        for (const [x, y, z, s] of [[-4, -11, 4, 15], [20, -14, -22, 11], [-24, -13, -30, 12], [-26, -15, 34, 11], [26, -12, 34, 12], [0, -14, 62, 11], [50, -4, 6, 9], [-52, -2, -4, 9]]) b.rock([x, y, z], [s, s * .5, s * .8], { color: old, flat: true, top: bone, name: 'Plate' });
        b.dust(130, old, around(0, 40, 150, -45, 40), .2, 1.2);
      },
      cards: [['Glow', [-18.7, 13.4, -80.5], 13], ['Glow', [6.7, 13.4, -80.5], 13]],
    },
    star: {
      name: 'Chained Star', idea: 'A small sun on a leash in the middle. Its light fills your ki, and its heat burns if you get too close.', kind: 0, land: [180, 10, .2], sun: 'star', at: [-9, 4, -31], radius: 9.5,
      colors: { deep: '#12060c', cloud: '#3a1018', edge: '#7c2f22', keyTint: '#ffdf9c', shade: '#b87a94', hot: '#fffbe0', mid: '#ffb726', low: '#d2400f' },
      build(b) {
        const stone = hex('#5d4a5c'), iron = hex('#4b4454'), pale = hex('#846a72'), c = [-9, 4, -31], R = 9.5;
        const isles = [[-3, -8, 5, 15], [30, -5, -8, 10], [-42, 1, -6, 11], [26, 13, -46, 9], [-38, -11, -50, 11], [-14, 22, -62, 8], [34, 8, 26, 9], [-30, 10, 30, 9], [4, -14, -66, 12], [-46, -12, 38, 11], [8, -10, 54, 13], [50, -4, 38, 8], [-14, 14, 64, 7]];
        isles.forEach(([x, y, z, s], i) => { b.rock([x, y, z], [s, s * .75, s * .85], { color: stone, flat: true, top: pale, name: 'Isle' }); if (i > 0 && i < 9) b.shard([x + s * .3, y, z - s * .2], [x + s * .35, y + s * 1.1, z - s * .2], s * .22, { color: stone }); });
        for (const i of [1, 2, 3, 4, 5, 8]) { const [x, y, z, s] = isles[i], to = [x, y + s * .15, z], d = b.unit(V.sub(to, c)); b.piece('Chain', b.add(c, d, R + 8), [3, 3, 30]); b.chain(b.add(c, d, R * 1.1), b.add(to, d, -s * .55), 2.3, iron, 2.5); }
        for (const [tip, turn, a0, a1] of [[.5, .2, .3, 5.2], [-.9, 1.2, 1.2, 5.9]]) { b.piece('Ring', c, [R * 1.5, 3, R * 1.5]); const p = []; const x = b.unit([Math.cos(turn), tip, Math.sin(turn)]), y = b.unit(b.cross(x, [Math.sin(turn), .2, -Math.cos(turn)])); for (let i = 0; i <= 34; i++) { const a = a0 + (a1 - a0) * i / 34; p.push(b.add(b.add(c, x, Math.cos(a) * R * 1.42), y, Math.sin(a) * R * 1.42)); } b.tube(p, 1.25, 4, iron, { flat: [1.5, .8] }); }
        b.dust(170, stone, around(0, 34, 140, -40, 45), .2, 1.2);
      },
      cards: [['Sun', [-9, 4, -31], 19]],
    },
    reef: {
      name: 'Prism Reef', idea: 'Giant crystals in clusters. Beams and ki blasts bounce off them, so you can shoot round corners.', kind: 5, land: [206, 19, .22], sun: [105, 36], glass: true,
      colors: { deep: '#08081e', cloud: '#1e1650', edge: '#4a3596', keyTint: '#f0e6ff', shade: '#7a72c8', hot: '#fff0ff', mid: '#c65cff', low: '#3a1a9a' },
      build(b) {
        const tint = [hex('#c9b8ff'), hex('#ffb8ee'), hex('#b8ccff')];
        const beds = [[20, -10, -14, 1.25], [-27, -9, -12, 1.35], [3, -13, -42, 1.7], [38, -6, 14, 1.2], [-34, -8, 28, 1.25], [10, -12, 40, 1.35], [-52, 4, -26, 1.1], [46, 2, -38, 1.45], [-16, -14, -66, 1.5], [-16, -4, 64, 1.2], [44, -2, 44, 1.15]];
        for (const [x, y, z, k] of beds) { b.piece('Cluster', [x, y + 9 * k, z], [6 * k, 22 * k, 6 * k]); const c = tint[Math.floor(b.r() * 3)]; for (let i = 0; i < 9; i++) { const a = i * 2.4 + b.r(), d = i ? b.span(.35, .95) : .12, l = (i ? b.span(7, 17) : 23) * k; b.crystal([x + Math.cos(a) * d * 2, y, z + Math.sin(a) * d * 2], [Math.cos(a) * d, 1, Math.sin(a) * d], l, l * b.span(.085, .125) + .4, i % 4 === 3 ? tint[(i >> 2) % 3] : c); } for (let i = 0; i < 4; i++) { const a = i * 1.6 + b.r(), l = b.span(5, 11) * k; b.crystal([x, y + 1, z], [Math.cos(a) * .6, -1, Math.sin(a) * .6], l, l * .13 + .4, c); } }
        for (const [x, y, z, l, w] of [[-4, -4, 2, 15, 4.5]]) { b.piece('Floor', [x, y, z], [l, 4, w]); for (const [dx, dz, t, k] of [[-10, 0, .12, 1], [-7, 4.6, -.05, .85], [-8, -4.6, .05, .9]]) b.crystal([x + dx, y - Math.abs(dz) * .12, z + dz], [1, t * .3, t], 24 * k, 2.9, tint[0]); }
        for (const [x, y, z, d, l] of [[24, 15, -30, [1, .3, .4], 16], [-22, 17, -30, [.4, .2, -1], 18], [-14, 20, 26, [1, -.2, .3], 14], [30, 18, 32, [-.3, .4, 1], 15], [-46, 20, 6, [.5, .6, 1], 13]]) { b.piece('Drifter', [x, y, z], [l, 2, 2]); const q = b.unit(d); b.crystal(b.add([x, y, z], q, -1), q, l * .55, l * .13, tint[1]); b.crystal(b.add([x, y, z], q, 1), q.map(v => -v), l * .55, l * .13, tint[1]); }
        b.piece(); for (let i = 0; i < 120; i++) { const [p] = around(0, 30, 130, -36, 44)(i, b.r), l = b.span(.6, 3.4); b.crystal(p, [b.r() - .5, b.r() - .5, b.r() - .5], l, l * .2, tint[i % 3]); }
      },
    },
    gate: {
      name: 'World Gate', idea: 'A broken ring as tall as a tower. Fly in, and you come out behind your rival.', kind: 0, land: [180, 10, .2], sun: [110, 36], at: [-7, 11, -46],
      colors: { deep: '#0a0c16', cloud: '#232a42', edge: '#50587c', keyTint: '#ffe2ea', shade: '#7c88b4', hot: '#fff0f2', mid: '#ff6f9e', low: '#7a1f5a' },
      build(b) {
        const stone = hex('#6c7186'), pale = hex('#9aa0b4'), c = [-7, 11, -46], R = 25, X = [1, 0, 0], Y = [0, 1, 0], Z = [0, 0, 1];
        for (let i = 0; i < 16; i++) { // the ring; three of its stones have drifted off
          const a = (i + .5) / 16 * TAU, off = { 2: 9, 3: 5, 11: 3 }[i] || 0, o = [Math.cos(a), Math.sin(a), 0], t = [-Math.sin(a), Math.cos(a), 0], tip = off ? .05 * off : 0, o2 = b.unit(b.add(o, t, tip)), t2 = b.unit(b.add(t, o, -tip)), at = b.add(b.add(c, o, R + 2.6 + off), Z, off * .5); b.piece('Gate stone', at, [4, 5, 4]);
          b.block(at, [3.1, 5.25, 3.0], [o2, t2, Z], i % 2 ? stone : pale, .09); b.block(b.add(at, o2, -2.9), [.9, 4.3, 3.5], [o2, t2, Z], stone, .1); if (i % 4 === 0) b.block(b.add(at, o2, 3.9), [2, 2.2, 2.2], [o2, t2, Z], pale, .2);
          b.block(b.add(at, Z, 3.0), [.55, 2.3, .22], [o2, t2, Z], stone, .02, 1); // the sign on it, still lit
        }
        [[-3, -7, 4, 13], [-5, -8.6, -13, 7.5], [-7, -10, -27, 6.5]].forEach(([x, y, z, s]) => b.rock([x, y, z], [s, s * .45, s * .8], { color: stone, flat: true, top: pale, name: 'Steps' }));
        for (const [x, y, z, h, l] of [[17, -9, -9, 26, .05], [-25, -9, -9, 26, -.06], [21, -10, -31, 30, .1], [-35, -10, -30, 21, -.16], [20, -9, 22, 22, .12], [-27, -9, 25, 25, -.1]]) { // pairs of pillars on the way to it
          const up = b.unit([l, 1, l * .4]), ax = [b.unit(b.cross(up, Z)), up, Z]; ax[2] = b.cross(ax[0], up); b.piece('Pillar', [x, y + h / 2, z], [2.4, h, 2.4]); b.block(b.add([x, y, z], up, h * .45), [2.0, h * .45, 2.0], ax, stone, .18); b.block(b.add([x, y, z], up, h * .93), [2.7, 1.5, 2.7], ax, pale, .25); b.block(b.add([x, y, z], up, .8), [2.9, 1.6, 2.9], ax, pale, .2); b.block(b.add(b.add([x, y, z], up, h * .6), ax[2], 2.0 * Math.sign(b.cross(ax[0], up)[2])), [.3, h * .16, .12], ax, stone, .02, 1);
          b.rock([x, y - 3, z], [7, 5, 6.5], { color: stone, flat: true, top: pale });
        }
        for (const [x, y, z, s] of [[43, 8, -6, 10], [-50, 6, 4, 11], [8, -13, 44, 12], [44, -8, 36, 9], [-46, -6, 46, 10], [-4, 4, 66, 8], [60, 0, 22, 7]]) b.rock([x, y, z], [s, s * .5, s * .8], { color: stone, flat: true, top: pale, name: 'Isle' });
        b.dust(150, stone, around(0, 34, 140, -40, 45), .2, 1.2);
      },
      cards: [['Gate', [-7, 11, -46], 23.4]],
    },
  };

  const made = {};
  function start() {
    K = View.kit(); V = K.V; gl = K.gl; const S = SHADERS, c = S.voidCommon;
    K.compile('voidSky', c + S.full, c + S.voidSky); K.compile('solid', c + S.solidV, c + S.solid); K.compile('solidInk', c + S.solidV, c + S.solidInk);
    for (const k of ['Sun', 'Gate', 'Line', 'Pin']) K.compile('fx' + k, S.common + S.fxV, S.common + S['fx' + k]);
  }
  function ready(id) {
    if (made[id]) return made[id]; const s = STAGES[id], b = builder(Object.keys(STAGES).indexOf(id) * 977 + 5); s.build(b); const m = b.done(), vao = gl.createVertexArray(), F = 4;
    gl.bindVertexArray(vao); gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ARRAY_BUFFER, m.data, gl.STATIC_DRAW); let o = 0; [3, 3, 3, 4, 1].forEach((n, i) => { gl.enableVertexAttribArray(i); gl.vertexAttribPointer(i, n, gl.FLOAT, false, 14 * F, o * F); o += n; }); gl.bindVertexArray(null);
    const colors = Object.fromEntries(Object.entries(s.colors).map(([k, v]) => [k, lin(hex(v))])), sun = s.sun === 'star' ? V.unit(V.sub(s.at, [-4, 5, 9])) : way(...s.sun);
    return made[id] = { ...s, vao, count: m.count, pieces: m.pieces, set: { ...colors, sunWay: sun, land: [...way(s.land[0], s.land[1]), s.land[2]], kind: s.kind, glass: s.glass ? 1 : 0, lightAt: s.sun === 'star' ? [...s.at, 1] : [0, 0, 0, 0], seed: Object.keys(STAGES).indexOf(id) } };
  }
  // Everything but the fight. all: what storm.js hands to every shader
  function world(all, st, w, h, right, up, look) {
    const s = ready(st.stage), { use, set } = K, t = all.sun[3], far = !!(st.view && st.view.map), mats = { far: far ? 1 : 0, ...all, ...s.set, sun: [...s.set.sunWay, t], wide: [0, 0] };
    gl.enable(gl.CULL_FACE); gl.frontFace(gl.CW); gl.cullFace(gl.BACK); gl.bindVertexArray(s.vao); use('solid'); set(mats); gl.drawArrays(gl.TRIANGLES, 0, s.count);
    gl.cullFace(gl.FRONT); use('solidInk'); set({ ...mats, wide: [h / 1000 * (far ? 1.2 : 2.1), .30] }); gl.drawArrays(gl.TRIANGLES, 0, s.count); gl.disable(gl.CULL_FACE); gl.frontFace(gl.CCW); gl.bindVertexArray(K.vao);
    gl.depthMask(false); use('voidSky'); set(mats); gl.drawArrays(gl.TRIANGLES, 0, 3);
    gl.enable(gl.BLEND); gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_ALPHA); const own = Object.fromEntries(Object.entries(s.colors).map(([k, v]) => [k, hex(v)])), base = { eye: all.eye, vp: all.vp, sun: all.sun, hot: own.hot, mid: own.mid, low: own.low, halo: own.mid, full: 1, step12: Math.floor(t * 12), seed: 0 };
    for (const [kind, at, r] of s.cards || []) { const flat = kind === 'Gate', x = flat ? [r, 0, 0] : right.map(v => v * r), y = flat ? [0, r, 0] : up.map(v => v * r); use(kind === 'Glow' ? 'fxCore' : 'fx' + kind); set({ ...base, a: at, ux: x, uy: y, k: kind === 'Glow' ? [.05, 1, .5, t * .3] : [0, 0, 0, 0] }); gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4); }
    if (far) { // where the arena ends, and where the two of them start
      use('fxLine'); set({ ...base, a: [0, -12, 0], ux: [78, 0, 0], uy: [0, 0, 78], k: [75 / 78, .0024, 96, 0] }); gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
      gl.disable(gl.DEPTH_TEST); use('fxPin'); for (const [at, tint] of st.view.pins) { const u = [0, 1, 0]; set({ ...base, a: V.add(at, u, 5), ux: right.map(v => v * 5), uy: u.map(v => v * 5), mid: hex(tint) }); gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4); } gl.enable(gl.DEPTH_TEST);
    }
    gl.disable(gl.BLEND); gl.depthMask(true);
  }
  return { start, ready, world, all: STAGES, 
    // behind the fighter, far enough off to see where they are
    from: front => ({ at: [-4, 6.4, 9], yaw: (front === 'Kiln' ? 184 : 188) * TAU / 360, pitch: .03, far: 8, fov: 54, x: .46, y: .14, roll: -.04, foe: [-5.2, 6.2, -6], face: 184.6 }),
    over: front => ({ map: true, at: [0, -6, 2], yaw: 3.3, pitch: -.56, far: 168, fov: 44, x: 0, y: 0, roll: 0, pins: [[[-4, 6, 9], front === 'Kiln' ? '#ff3d62' : '#3dbcff'], [[3, 7, -6], front === 'Kiln' ? '#3dbcff' : '#ff3d62']] }),
  };
})();
