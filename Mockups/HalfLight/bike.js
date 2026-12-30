// The light cycle and its rider, from boxes and lofts. The front is -z, up is +y, the ground is y 0.
// Colours are baked per corner; "glow" is the light that also goes into the layer underneath.
function Mould() {
  const pos = [], uv = [], col = [], glow = [], ss = [];
  const sun = V(.45, .8, .35).normalize();
  const m = {
    pos, uv, col, glow, ss,
    // One flat four-cornered face. c: colour, g: light [r,g,b,under]
    quad(a, b, c, d, color, g = [0, 0, 0, 0], uvs = [[0, 0], [1, 0], [1, 1], [0, 1]], lit = true, s = [0, 0, 0, 0]) {
      const nrm = V().subVectors(b, a).cross(V().subVectors(d, a)).normalize(), k = lit ? .42 + .58 * Math.max(0, nrm.dot(sun)) + .12 * Math.max(0, -nrm.y) : 1;
      [[a, 0], [b, 1], [c, 2], [a, 0], [c, 2], [d, 3]].forEach(([v, i]) => { pos.push(v.x, v.y, v.z); uv.push(...uvs[i]); col.push(color[0] * k, color[1] * k, color[2] * k); glow.push(...g); ss.push(s[i]); });
    },
    // A skin over a row of rings, each a list of points, closed at both ends.
    loft(rings, color, g) {
      const k = rings[0].length;
      for (let i = 0; i + 1 < rings.length; i++) for (let j = 0; j < k; j++) m.quad(rings[i][j], rings[i][(j + 1) % k], rings[i + 1][(j + 1) % k], rings[i + 1][j], color, g);
      for (const [r, f] of [[rings[0], 1], [rings[rings.length - 1], 0]]) for (let j = 1; j + 1 < k; j += 2) { const q = [r[0], r[j], r[j + 1], r[Math.min(j + 2, k - 1)]]; if (f) q.reverse(); m.quad(...q, color, g); }
    },
    // A tapered beam between two points.
    beam(a, b, w1, h1, w2, h2, color, g) {
      const d = V().subVectors(b, a).normalize(), side = Math.abs(d.x) > .9 ? V(0, 0, 1) : V(1, 0, 0), up = V().crossVectors(side, d).normalize(), rt = V().crossVectors(d, up);
      const ring = (p, w, h) => [[-1, -1], [1, -1], [1, 1], [-1, 1]].map(([x, y]) => p.clone().addScaledVector(rt, x * w / 2).addScaledVector(up, y * h / 2));
      m.loft([ring(a, w1, h1), ring(b, w2, h2)], color, g);
    },
    geometry() {
      const o = new THREE.BufferGeometry(), f = (n, a, k) => o.setAttribute(n, new THREE.Float32BufferAttribute(a, k));
      f('position', pos, 3); f('uv', uv, 2); f('aCol', col, 3); f('aGlow', glow, 4); f('aS', ss, 1);
      return o;
    },
  };
  return m;
}

function makeBike(light, fine = 1) {
  const m = Mould(), body = light.map(c => .34 + c * .3), dark = [.12, .13, .19], suit = [.2, .21, .3], g = [...light, 0], hot = light.map(c => c * .55 + .45);
  const oct = (z, y, w, h, cut = .3) => { // an eight-sided ring round the spine
    const a = w / 2, b = h / 2, c = 1 - cut * 2;
    return [[-a * c, -b], [a * c, -b], [a, -b * c], [a, b * c], [a * c, b], [-a * c, b], [-a, b * c], [-a, -b * c]].map(([x, q]) => V(x, y + q, z));
  };
  // Two wheels without spokes or hubs, each with a ring of light.
  for (const [z, r, w] of [[-1.72, .66, .3], [1.5, .74, .46]]) {
    const N = 12 * fine, at = (i, q, x) => V(x, r + Math.cos(i / N * 6.2832) * q, z + Math.sin(i / N * 6.2832) * q);
    for (let i = 0; i < N; i++) {
      const q = r * .68, h = w / 2;
      m.quad(at(i, r, h), at(i + 1, r, h), at(i + 1, r, -h), at(i, r, -h), dark);
      m.quad(at(i, q, -h), at(i + 1, q, -h), at(i + 1, q, h), at(i, q, h), hot, g, undefined, false);
      for (const x of [-h, h]) {
        m.quad(at(i, r, x), at(i + 1, r, x), at(i + 1, r * .84, x), at(i, r * .84, x), dark);
        m.quad(at(i, r * .84, x * 1.04), at(i + 1, r * .84, x * 1.04), at(i + 1, q, x), at(i, q, x), hot, g, undefined, false);
      }
    }
  }
  // Body: long and low, a blade over the front wheel and a tail over the back one.
  m.loft([oct(-2.5, .98, .1, .1), oct(-1.9, 1.34, .34, .2), oct(-1.05, 1.22, .5, .5), oct(-.3, .82, .56, .74), oct(.45, .8, .56, .66), oct(1.1, 1.3, .52, .4), oct(1.9, 1.56, .4, .2), oct(2.5, 1.62, .16, .08)], body);
  m.beam(V(0, .42, -.95), V(0, .42, .72), .5, .3, .5, .34, dark);
  for (const x of [-1, 1]) {
    m.beam(V(x * .24, 1.2, -1.35), V(x * .22, .66, -1.72), .1, .22, .1, .14, body);
    m.beam(V(x * .3, .84, .55), V(x * .3, .74, 1.5), .12, .3, .12, .18, body);
    // the light line along the side
    const line = [[-1.95, 1.36, .2], [-1.02, 1.2, .29], [-.3, .9, .31], [.48, .88, .31], [1.12, 1.33, .29], [1.95, 1.58, .22]];
    for (let i = 0; i < 5; i++) { const [z1, y1, w1] = line[i], [z2, y2, w2] = line[i + 1]; m.quad(V(x * w1, y1 - .08, z1), V(x * w2, y2 - .08, z2), V(x * w2 * .97, y2 + .09, z2), V(x * w1 * .97, y1 + .09, z1), hot, g, undefined, false); }
  }
  for (const x of [-1, 1]) { m.beam(V(x * .26, 1.42, 1.1), V(x * .5, 1.62, 2.5), .2, .34, .1, .16, body); m.quad(V(x * .56, 1.5, 1.7), V(x * .57, 1.56, 2.54), V(x * .55, 1.74, 2.54), V(x * .5, 1.64, 1.7), hot, g, undefined, false); }
  m.quad(V(-.42, 1.44, 2.52), V(.42, 1.44, 2.52), V(.3, 1.76, 2.56), V(-.3, 1.76, 2.56), [1, 1, 1], g, undefined, false);
  m.quad(V(-.23, .2, 2.1), V(.23, .2, 2.1), V(.23, 1.3, 2.2), V(-.23, 1.3, 2.2), hot, g, undefined, false);
  // The rider lies along it.
  m.loft([oct(.95, 1.5, .5, .34), oct(.4, 1.72, .54, .42), oct(-.25, 1.9, .62, .4), oct(-.55, 1.92, .5, .3)], suit);
  m.quad(V(-.07, 1.98, .55), V(.07, 1.98, .55), V(.07, 2.12, -.24), V(-.07, 2.12, -.24), hot, g, undefined, false);
  for (const x of [-1, 1]) {
    m.beam(V(x * .3, 1.88, -.38), V(x * .42, 1.56, -.8), .19, .19, .15, .15, suit);
    m.beam(V(x * .42, 1.56, -.8), V(x * .3, 1.36, -1.25), .15, .15, .11, .11, suit);
    m.beam(V(x * .22, 1.5, .85), V(x * .4, 1.12, .12), .25, .25, .19, .19, suit);
    m.beam(V(x * .4, 1.12, .12), V(x * .36, .62, .86), .19, .19, .13, .15, suit);
    m.quad(V(x * .5, 1.06, .1), V(x * .44, .62, .78), V(x * .44, .7, .84), V(x * .5, 1.18, .16), hot, g, undefined, false);
  }
  const K = 6 * fine, H = 4 * fine, ball = (i, j) => { const a = i / K * 6.2832, b = j / H * Math.PI; return V(Math.cos(a) * Math.sin(b) * .24, 2.14 + Math.cos(b) * .25, -.76 + Math.sin(a) * Math.sin(b) * .32); };
  for (let i = 0; i < K; i++) for (let j = 0; j < H; j++) m.quad(ball(i + 1, j), ball(i, j), ball(i, j + 1), ball(i + 1, j + 1), dark.map(c => c * 1.7));
  m.quad(V(-.03, 2.39, -.98), V(.03, 2.39, -.98), V(.03, 2.2, -.42), V(-.03, 2.2, -.42), hot, g, undefined, false);
  return m.geometry();
}
