// The schoolyard: every box in sim.js dressed up, and the neighbourhood behind the fence. All painted on canvases.
const YardView = (() => {
const T = THREE, { Yard, Rails, Start } = Sim;
let seed = 3; const rnd = (a = 1, b = 0) => b + (a - b) * ((seed = seed * 16807 % 2147483647) / 2147483647);
const pick = a => a[Math.floor(rnd(a.length))];

function paint(w, h, draw, rep) {
  const c = document.createElement('canvas'); c.width = w; c.height = h;
  const g = c.getContext('2d'); draw(g, w, h);
  const t = new T.CanvasTexture(c); t.colorSpace = T.SRGBColorSpace; t.anisotropy = 8;
  if (rep) t.wrapS = t.wrapT = T.RepeatWrapping;
  return t;
}
const speck = (g, w, h, n, cols, a = 0.12, r = 2) => { for (let i = 0; i < n; i++) { g.globalAlpha = rnd(a); g.fillStyle = pick(cols); g.fillRect(rnd(w), rnd(h), rnd(r) + 0.5, rnd(r) + 0.5); } g.globalAlpha = 1; };
const stain = (g, x, y, r, col, a) => { const q = g.createRadialGradient(x, y, 0, x, y, r); q.addColorStop(0, col); q.addColorStop(1, 'transparent'); g.globalAlpha = a; g.fillStyle = q; g.fillRect(x - r, y - r, r * 2, r * 2); g.globalAlpha = 1; };
const drips = (g, w, h, n, col, a = 0.1) => { for (let i = 0; i < n; i++) { const x = rnd(w), l = rnd(h * 0.7, h * 0.15), q = g.createLinearGradient(0, 0, 0, l); q.addColorStop(0, col); q.addColorStop(1, 'transparent'); g.globalAlpha = rnd(a); g.fillStyle = q; g.fillRect(x, 0, rnd(9, 2), l); } g.globalAlpha = 1; };
const lam = o => new T.MeshLambertMaterial(o);

// Bubble letters with a fat outline and a shine.
function piece(g, text, x, y, size, fill, line, back, tilt = 0.06) {
  g.save(); g.translate(x, y); g.font = `900 ${size}px "Rubik Mono One","Arial Black",sans-serif`; g.textAlign = 'center'; g.textBaseline = 'middle'; g.lineJoin = 'round';
  const wide = [...text].map(c => g.measureText(c).width * 0.86); let at = -wide.reduce((a, b) => a + b, 0) / 2;
  const each = f => { let p = at; [...text].forEach((c, i) => { g.save(); g.translate(p + wide[i] / 2, Math.sin(i * 1.9) * size * 0.07); g.rotate((i % 2 ? 1 : -1) * tilt); g.transform(1, 0, -0.12, 1.15, 0, 0); f(c, i); g.restore(); p += wide[i]; }); };
  each(c => { g.strokeStyle = back; g.lineWidth = size * 0.42; g.strokeText(c, size * 0.05, size * 0.06); });
  each(c => { g.strokeStyle = line; g.lineWidth = size * 0.2; g.strokeText(c, size * 0.03, size * 0.04); });
  each(c => { const q = g.createLinearGradient(0, -size * 0.5, 0, size * 0.5); fill.forEach((f, i) => q.addColorStop(i / (fill.length - 1), f)); g.fillStyle = q; g.fillText(c, 0, 0); g.strokeStyle = line; g.lineWidth = size * 0.035; g.strokeText(c, 0, 0); });
  each(c => { g.save(); g.globalAlpha = 0.85; g.fillStyle = '#fff'; g.beginPath(); g.ellipse(-size * 0.2, -size * 0.27, size * 0.09, size * 0.035, -0.5, 0, 7); g.fill(); g.restore(); });
  g.restore();
}
const concrete = (g, w, h, base = '#b9b1a2') => { g.fillStyle = base; g.fillRect(0, 0, w, h); speck(g, w, h, w * h / 45, ['#fff', '#6d6558', '#8b8474'], 0.16, 2); for (let i = 0; i < 7; i++) stain(g, rnd(w), rnd(h), rnd(w / 3, 20), pick(['#6d6558', '#e6dfcf']), 0.2); };

function wallTex(which) {
  return paint(1536, 584, (g, w, h) => {
    concrete(g, w, h, '#c4bcab');
    // Older tags underneath, buffed over.
    for (let i = 0; i < 5; i++) { g.globalAlpha = 0.75; g.fillStyle = pick(['#b5ac9b', '#cfc7b6', '#a89f8e']); g.fillRect(rnd(w), rnd(h), rnd(320, 120), rnd(170, 60)); } g.globalAlpha = 1;
    const [a, fill, line, back] = which ? ['BACK', ['#fff27a', '#ffb52e', '#f2542d'], '#2b1140', '#19b9b0'] : ['RUN IT', ['#bff6ff', '#39b8e8', '#2456c9'], '#180f33', '#ff4f8b'];
    for (let i = 0; i < 40; i++) stain(g, rnd(w * 0.95, w * 0.05), rnd(h * 0.9, h * 0.2), rnd(90, 30), back, 0.35);
    piece(g, a, w / 2, h * 0.52, which ? 400 : 330, fill, line, back);
    g.strokeStyle = line; g.lineWidth = 5; for (let i = 0; i < 9; i++) { const x = rnd(w * 0.9, w * 0.1), y = h * 0.8; g.beginPath(); g.moveTo(x, y); g.lineTo(x, y + rnd(90, 20)); g.stroke(); }
    drips(g, w, h, 40, '#4c4436', 0.25);
    g.fillStyle = '#8c8474'; g.fillRect(0, 0, w, 12);
  });
}
const brick = (g, w, h, bh = 11, bw = 30, cols = ['#a8553c', '#b36046', '#9c4a35', '#bb6c50', '#a04f3b']) => {
  g.fillStyle = '#c9b8a0'; g.fillRect(0, 0, w, h);
  for (let y = 0, r = 0; y < h; y += bh, r++) for (let x = r % 2 ? -bw / 2 : 0; x < w; x += bw) { g.fillStyle = pick(cols); g.fillRect(x, y, bw - 2, bh - 2); }
};
const corrugated = (g, w, h, base, dark, light, step = 26) => { g.fillStyle = base; g.fillRect(0, 0, w, h); for (let x = 0; x < w; x += step) { g.fillStyle = dark; g.fillRect(x, 0, step * 0.3, h); g.fillStyle = light; g.fillRect(x + step * 0.55, 0, step * 0.14, h); } };

// A box with its picture at the same scale on every side, or one picture a side.
function boxMesh(b, mats) {
  const w = b.x1 - b.x0, h = b.y1 - b.y0, d = b.z1 - b.z0, geo = new T.BoxGeometry(w, h, d), m = new T.Mesh(geo, mats);
  const uv = geo.attributes.uv, size = [[d, h], [d, h], [w, d], [w, d], [w, h], [w, h]];
  const list = Array.isArray(mats) ? mats : Array(6).fill(mats);
  for (let f = 0; f < 6; f++) { const s = list[f].userData.metres; if (s) for (let i = f * 4; i < f * 4 + 4; i++) uv.setXY(i, uv.getX(i) * size[f][0] / s, uv.getY(i) * size[f][1] / s); }
  m.position.set((b.x0 + b.x1) / 2, (b.y0 + b.y1) / 2, (b.z0 + b.z1) / 2); m.castShadow = m.receiveShadow = true;
  return m;
}

function build(scene) {
  const add = (m, shadow = true) => { m.castShadow = shadow; m.receiveShadow = true; scene.add(m); return m; };
  const block = (x, y, z, w, h, d, mat, shadow) => { const m = new T.Mesh(new T.BoxGeometry(w, h, d), mat); m.position.set(x, y, z); return add(m, shadow); };
  const rod = (x0, y0, z0, x1, y1, z1, r, mat) => { const a = new T.Vector3(x0, y0, z0), b = new T.Vector3(x1, y1, z1), m = new T.Mesh(new T.CylinderGeometry(r, r, a.distanceTo(b), 8), mat); m.position.copy(a).lerp(b, 0.5); m.quaternion.setFromUnitVectors(new T.Vector3(0, 1, 0), b.clone().sub(a).normalize()); return add(m); };
  const tiled = (metres, w, h, draw) => { const m = lam({ map: paint(w, h, draw, true) }); m.userData.metres = metres; return m; };
  const plain = c => lam({ color: c });

  // Light: late afternoon, low sun from the south-west.
  const sun = new T.DirectionalLight(0xffdca8, 3.1); sun.position.set(-26, 27, -24); sun.castShadow = true;
  sun.shadow.mapSize.set(2048, 2048); Object.assign(sun.shadow.camera, { left: -36, right: 36, top: 30, bottom: -30, near: 5, far: 95 }); sun.shadow.bias = -0.0006; sun.shadow.normalBias = 0.04;
  scene.add(sun, new T.HemisphereLight(0xa9c8f0, 0xb08e68, 1.55));
  scene.fog = new T.Fog(0xf0cfa4, 45, 190);
  const sky = new T.Mesh(new T.SphereGeometry(230, 24, 16), new T.ShaderMaterial({ side: T.BackSide, depthWrite: false, fog: false,
    vertexShader: 'varying vec3 d; void main(){ d=normalize(position); gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.); }',
    fragmentShader: `varying vec3 d; float h(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5);} float n(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(h(i),h(i+vec2(1,0)),f.x),mix(h(i+vec2(0,1)),h(i+vec2(1,1)),f.x),f.y);}
      void main(){ vec3 v=normalize(d); float y=max(v.y,0.); vec3 c=mix(vec3(.95,.68,.40),vec3(.42,.62,.85),smoothstep(0.,.32,y)); c=mix(c,vec3(.13,.32,.68),smoothstep(.25,.9,y));
      vec3 s=normalize(vec3(-26.,15.,-24.)); float g=max(dot(v,s),0.); c+=vec3(1.,.75,.4)*(pow(g,12.)*.28+pow(g,220.)*1.2);
      vec2 q=v.xz/(v.y+.16)*1.5; float k=n(q*vec2(1.,2.6))*.55+n(q*vec2(2.4,6.))*.3+n(q*8.)*.15; c=mix(c,vec3(1.,.90,.78),smoothstep(.52,.86,k)*smoothstep(.02,.25,y)*.75); gl_FragColor=vec4(c,1.); }` }));
  sky.renderOrder = -1; scene.add(sky);

  // The ground, with everything painted on it. One picture for the whole yard.
  const X = x => (x + 24) / 48 * 3072, Z = z => (z + 18) / 36 * 2304, M = 64;
  const ground = paint(3072, 2304, (g, w, h) => {
    concrete(g, w, h, '#b8ae9c');
    for (let x = 0; x < w; x += M * 3) for (let y = 0; y < h; y += M * 3) { g.globalAlpha = rnd(0.1); g.fillStyle = pick(['#000', '#fff', '#7a5c3a']); g.fillRect(x, y, M * 3, M * 3); }
    g.globalAlpha = 0.45; g.strokeStyle = '#6d6452'; g.lineWidth = 3; for (let x = 0; x <= w; x += M * 3) { g.beginPath(); g.moveTo(x, 0); g.lineTo(x, h); g.stroke(); } for (let y = 0; y <= h; y += M * 3) { g.beginPath(); g.moveTo(0, y); g.lineTo(w, y); g.stroke(); } g.globalAlpha = 1;
    // Basketball court to the west.
    g.save(); g.fillStyle = '#4f7f7a'; g.globalAlpha = 0.9; g.fillRect(X(-23.5), Z(-14), M * 8.4, M * 22); speck(g, w * 0.4, h, 9000, ['#b8ae9c'], 0.5, 4); g.globalAlpha = 0.85; g.strokeStyle = '#f3ecd9'; g.lineWidth = 7; g.strokeRect(X(-23), Z(-13.5), M * 7.4, M * 21);
    g.beginPath(); g.arc(X(-23), Z(-3), M * 5.6, -1.35, 1.35); g.stroke(); g.strokeRect(X(-23), Z(-4.8), M * 4.4, M * 3.6); g.beginPath(); g.arc(X(-18.6), Z(-3), M * 1.7, -1.57, 1.57); g.stroke(); g.restore();
    // Cracks, oil, skid marks, gum.
    g.strokeStyle = '#5b5344'; for (let i = 0; i < 26; i++) { let x = rnd(w), y = rnd(h), a = rnd(6.3); g.globalAlpha = 0.55; g.lineWidth = rnd(3, 1); g.beginPath(); g.moveTo(x, y); for (let k = 0; k < 14; k++) { a += rnd(0.9, -0.9); x += Math.cos(a) * 26; y += Math.sin(a) * 26; g.lineTo(x, y); } g.stroke(); }
    for (let i = 0; i < 16; i++) stain(g, rnd(w), rnd(h), rnd(150, 40), '#2f2a22', 0.35);
    g.strokeStyle = '#2c2924'; g.lineWidth = 9; for (let i = 0; i < 12; i++) { g.globalAlpha = 0.16; g.beginPath(); const x = rnd(w), y = rnd(h); g.moveTo(x, y); g.quadraticCurveTo(x + rnd(200, -200), y + rnd(200, -200), x + rnd(400, -400), y + rnd(300, -300)); g.stroke(); }
    speck(g, w, h, 700, ['#2e2a25', '#efe7d6'], 0.8, 7);
    // Where every tape starts: a sprayed ring and a cross.
    g.globalAlpha = 0.95; const sx = X(Start.x), sy = Z(Start.z); g.strokeStyle = '#f0452e'; g.lineWidth = 15; g.lineCap = 'round'; g.beginPath(); g.arc(sx, sy, 66, 0.2, 6.35); g.stroke(); g.beginPath(); g.moveTo(sx - 26, sy - 26); g.lineTo(sx + 26, sy + 26); g.moveTo(sx + 26, sy - 26); g.lineTo(sx - 26, sy + 26); g.stroke(); for (let i = 0; i < 90; i++) { g.globalAlpha = rnd(0.6); g.fillStyle = '#f0452e'; const a = rnd(6.3), r = rnd(110, 40); g.beginPath(); g.arc(sx + Math.cos(a) * r, sy + Math.sin(a) * r, rnd(3.5), 0, 7); g.fill(); }
    // Chalk hopscotch.
    g.globalAlpha = 0.7; g.strokeStyle = '#fff7fb'; g.lineWidth = 5; g.fillStyle = '#ffd1e4'; g.font = '700 38px sans-serif'; g.textAlign = 'center'; for (let i = 0; i < 6; i++) { const dbl = i % 3 === 2; (dbl ? [-0.36, 0.36] : [0]).forEach(o => { g.strokeRect(X(9 + o) - 22, Z(-14 + i * 0.75), 44, 46); g.fillText(i + 1, X(9 + o), Z(-14 + i * 0.75) + 37); }); }
    g.globalAlpha = 1;
  });
  ground.flipY = false;
  const floor = new T.Mesh(new T.PlaneGeometry(48, 36), lam({ map: ground })); floor.rotation.x = -Math.PI / 2; floor.receiveShadow = true;
  { const uv = floor.geometry.attributes.uv; for (let i = 0; i < 4; i++) uv.setY(i, 1 - uv.getY(i)); }
  scene.add(floor);
  const lawn = new T.Mesh(new T.PlaneGeometry(400, 400), plain(0x9a9a5c)); lawn.rotation.x = -Math.PI / 2; lawn.position.y = -0.06; scene.add(lawn);

  const conc = tiled(4, 512, 512, (g, w, h) => { concrete(g, w, h, '#c2b9a7'); g.strokeStyle = '#8f8674'; g.lineWidth = 3; g.strokeRect(0, 0, w, h); });
  const roof = tiled(5, 512, 512, (g, w, h) => { g.fillStyle = '#8d8a86'; g.fillRect(0, 0, w, h); speck(g, w, h, 16000, ['#fff', '#444', '#b9a88f'], 0.5, 3); g.strokeStyle = '#6a6763'; g.lineWidth = 6; g.strokeRect(0, 0, w, h); });
  const bricks = tiled(3, 512, 512, (g, w, h) => { brick(g, w, h, 16, 42.67); speck(g, w, h, 4000, ['#000', '#fff'], 0.12, 3); });
  const steel = lam({ color: 0xb9bfc6 }), blue = lam({ color: 0x2b5fa8 }), dark = lam({ color: 0x24262b });

  const looks = {
    brick: b => {
      const face = lam({ map: paint(4096, 640, (g, w, h) => {
        const m = w / 60, H = h / 9; brick(g, w, h, 6, 15);
        g.fillStyle = '#d9cdb4'; g.fillRect(0, H * 4.2, w, H * 0.35); g.fillRect(0, 0, w, H * 0.4);
        for (const y of [1, 5.2]) for (let x = 2; x < 60; x += 4.6) {
          if (y > 4 && (x > 23 && x < 38 || x > 5 && x < 19)) continue;
          g.fillStyle = '#e8dcc3'; g.fillRect(x * m - 5, y * H - 5, 3.3 * m + 10, 2.3 * H + 10);
          for (let i = 0; i < 3; i++) { const q = g.createLinearGradient(0, y * H, 0, (y + 2.3) * H); q.addColorStop(0, '#f7b46a'); q.addColorStop(0.45, '#8fa9bd'); q.addColorStop(1, '#3d4d5f'); g.fillStyle = q; g.fillRect((x + i * 1.12) * m, y * H, m * 1.04, 2.3 * H); if (rnd() < 0.6) { g.fillStyle = '#efe6cfcc'; g.fillRect((x + i * 1.12) * m, y * H, m * 1.04, rnd(1.6, 0.3) * H); } }
        }
        g.fillStyle = '#f4ead2'; g.font = `700 ${H * 0.95}px Georgia,serif`; g.textAlign = 'center'; g.fillText('EASTVIEW  HIGH', 31 * m, 5.95 * H);
        for (const x of [28.6, 31.2]) { g.fillStyle = '#23456f'; g.fillRect(x * m, 6.4 * H, 2.4 * m, 2.6 * H); g.fillStyle = '#9fb6c4'; g.fillRect((x + 0.5) * m, 6.8 * H, 1.4 * m, 0.9 * H); }
        drips(g, w, h, 160, '#2d1a12', 0.25);
      }) });
      return boxMesh(b, [bricks, bricks, roof, conc, bricks, face]);
    },
    annex: b => { const side = tiled(4, 512, 435, (g, w, h) => { g.fillStyle = '#e6d3a8'; g.fillRect(0, 0, w, h); speck(g, w, h, 7000, ['#fff', '#8d7748'], 0.25, 3); drips(g, w, h, 14, '#6b5836', 0.3); }); block(-18, 0.6, 9.97, 12, 0.5, 0.05, blue, false); block(-11.97, 0.6, 14, 0.05, 0.5, 8, blue, false);
      block(-20.5, 1.1, 9.95, 1.3, 2.2, 0.08, plain(0x2b5fa8), false); block(-17, 1.9, 9.95, 2.2, 0.9, 0.06, plain(0x5b7386), false);
      block(-18, 3.44, 10.06, 12, 0.08, 0.14, plain(0x8a7a55)); return boxMesh(b, [side, side, roof, conc, side, side]); },
    canopy: b => { for (const x of [-5.6, -1, 3.6]) rod(x, 0, 14.9, x, 2.75, 14.9, 0.07, blue); const t = tiled(1, 128, 128, (g, w, h) => corrugated(g, w, h, '#dfe3e2', '#aab3b4', '#fbfdfb', 32)); return boxMesh(b, [blue, blue, t, t, blue, blue]); },
    machines: b => {
      const front = lam({ map: paint(768, 704, (g, w, h) => { [['#d6262b', 'FIZZ', '#fff'], ['#1f56b5', 'KOLA', '#ffd23c']].forEach(([c, t, k], i) => { g.save(); g.translate(i * w / 2, 0); g.fillStyle = c; g.fillRect(0, 0, w / 2, h); const q = g.createLinearGradient(0, 0, w / 2, 0); q.addColorStop(0, '#0005'); q.addColorStop(0.2, '#fff2'); q.addColorStop(1, '#0004'); g.fillStyle = q; g.fillRect(0, 0, w / 2, h); g.fillStyle = k; g.save(); g.translate(150, h * 0.46); g.rotate(-Math.PI / 2 + 0.03); g.font = 'italic 900 170px "Arial Black",sans-serif'; g.textAlign = 'center'; g.fillText(t, 0, 50); g.restore(); g.fillStyle = '#15161a'; g.fillRect(w / 2 - 100, 180, 64, 250); g.fillRect(60, h - 130, 210, 80); g.fillStyle = '#ffe9a8'; for (let y = 0; y < 5; y++) g.fillRect(w / 2 - 92, 192 + y * 34, 48, 22); g.strokeStyle = '#0008'; g.lineWidth = 8; g.strokeRect(0, 0, w / 2, h); g.restore(); }); }) });
      const s = plain(0xa82226); return boxMesh(b, [plain(0x1b468f), s, plain(0x55585e), dark, s, front]); },
    terrace: b => { const m = boxMesh(b, [conc, conc, conc, conc, conc, conc]); block(12.98, 1.36, 4, 0.06, 0.1, 4, plain(0xf0c22d), false); block(12.98, 1.36, 14, 0.06, 0.1, 8, plain(0xf0c22d), false); block(18.5, 1.36, 1.98, 11, 0.1, 0.06, plain(0xf0c22d), false); return m; },
    step: b => { const m = boxMesh(b, conc); block(b.x0 + 0.05, b.y1 - 0.03, (b.z0 + b.z1) / 2, 0.12, 0.075, b.z1 - b.z0, plain(0xf0c22d), false); return m; },
    mural: b => boxMesh(b, [lam({ map: wallTex(0) }), lam({ map: wallTex(0) }), conc, conc, conc, conc]),
    mural2: b => boxMesh(b, [lam({ map: wallTex(1) }), lam({ map: wallTex(1) }), conc, conc, conc, conc]),
    planter: b => {
      const m = boxMesh({ ...b, y1: 0.8 }, bricks); block((b.x0 + b.x1) / 2, 0.84, (b.z0 + b.z1) / 2, b.x1 - b.x0 + 0.1, 0.12, b.z1 - b.z0 + 0.1, plain(0xd6c9b0));
      block((b.x0 + b.x1) / 2, 0.895, (b.z0 + b.z1) / 2, b.x1 - b.x0 - 0.3, 0.03, b.z1 - b.z0 - 0.3, plain(0x59432c), false);
      const g = new T.IcosahedronGeometry(0.17, 1), greens = [0x4d7a36, 0x6b9440, 0x3d6b38].map(plain); for (let i = 0; i < 46; i++) { const q = new T.Mesh(g, pick(greens)); q.position.set(rnd(b.x1 - 0.25, b.x0 + 0.25), 0.93, rnd(b.z1 - 0.25, b.z0 + 0.25)); q.scale.set(rnd(1.3, 0.6), rnd(0.9, 0.4), rnd(1.3, 0.6)); add(q); }
      return m; },
    trailer: b => {
      const side = flip => lam({ map: paint(1536, 418, (g, w, h) => { g.fillStyle = '#efe8da'; g.fillRect(0, 0, w, h); for (let x = 0; x < w; x += 64) { g.fillStyle = '#cfc6b4'; g.fillRect(x, 0, 3, h); } g.fillStyle = '#e0762a'; g.beginPath(); g.moveTo(0, h * 0.62); g.lineTo(w, h * 0.42); g.lineTo(w, h * 0.7); g.lineTo(0, h * 0.86); g.fill(); g.fillStyle = '#7a2d1c'; g.beginPath(); g.moveTo(0, h * 0.86); g.lineTo(w, h * 0.7); g.lineTo(w, h * 0.78); g.lineTo(0, h * 0.93); g.fill(); g.fillStyle = '#7a2d1c'; g.font = 'italic 900 170px "Arial Black",sans-serif'; g.textAlign = 'center'; g.fillText('BIG HAUL', w / 2, h * 0.47); drips(g, w, h, 40, '#5d4a36', 0.35); g.strokeStyle = '#8b8577'; g.lineWidth = 10; g.strokeRect(0, 0, w, h);
        piece(g, flip ? 'ZEB' : 'OKEY', w * 0.83, h * 0.76, 90, ['#fff', '#8ef'], '#111', '#e33'); }) });
      const e = plain(0xd8d0c0); block(6.9, 1.0, 2.7, 8.8, 0.12, 0.3, dark); rod(2.75, 0, 3.6, 2.75, 1, 3.6, 0.05, steel);
      return boxMesh(b, [e, e, plain(0xf2ecdf), dark, side(1), side(0)]); },
    wheels: b => { const g = new T.Group(), w = b.x1 - b.x0, big = 0.47, n = w > 1.2 ? 1 : 1; for (const z of [b.z0 + 0.2, b.z1 - 0.2]) for (let i = 0; i < n; i++) { const t = new T.Mesh(new T.CylinderGeometry(big, big, 0.36, 20), dark); t.rotation.x = Math.PI / 2; t.position.set((b.x0 + b.x1) / 2, big, z); t.castShadow = true; const c = new T.Mesh(new T.CylinderGeometry(0.22, 0.22, 0.38, 12), steel); c.rotation.x = Math.PI / 2; c.position.copy(t.position); g.add(t, c); } const a = new T.Mesh(new T.BoxGeometry(w, 0.25, 0.9), dark); a.position.set((b.x0 + b.x1) / 2, 0.75, (b.z0 + b.z1) / 2); g.add(a); return g; },
    container: b => { const s = tiled(2.6, 512, 512, (g, w, h) => { corrugated(g, w, h, '#23598f', '#17406b', '#4f86bb', 32); drips(g, w, h, 26, '#8a4a22', 0.6); g.fillStyle = '#17406b'; g.fillRect(0, 0, w, 22); g.fillRect(0, h - 22, w, 22); }); const end = lam({ map: paint(480, 520, (g, w, h) => { corrugated(g, w, h, '#23598f', '#1d4d7e', '#2f69a3', 60); g.fillStyle = '#17406b'; g.fillRect(w / 2 - 4, 0, 8, h); g.fillStyle = '#c9d3dc'; for (const x of [90, 190, 290, 390]) g.fillRect(x, 10, 10, h - 20); piece(g, 'NO', w / 2, h * 0.34, 120, ['#ffe', '#fc3'], '#222', '#e24'); }) }); return boxMesh(b, [s, s, s, s, end, end]); },
    dumpster: b => { const g = plain(0x3f7a4a), d = plain(0x2d5b37); block(-13.4, 1.26, -3.4, 2.06, 0.09, 1.66, dark); for (const x of [-14.1, -13.4, -12.7]) for (const z of [-4.23, -2.57]) block(x, 0.65, z, 0.1, 1.1, 0.07, d); return boxMesh({ ...b, y0: 0.08, y1: 1.24 }, g); },
    shed: b => { const s = tiled(4.2, 512, 512, (g, w, h) => { corrugated(g, w, h, '#c9573a', '#a84129', '#e27a5a', 36); drips(g, w, h, 20, '#4a1c10', 0.4); g.fillStyle = '#f3e6cc'; g.fillRect(0, h * 0.86, w, h * 0.05); }); const f = lam({ map: paint(1024, 566, (g, w, h) => { corrugated(g, w, h, '#c9573a', '#a84129', '#e27a5a', 24); g.fillStyle = '#e9dcc0'; g.fillRect(w * 0.27, h * 0.3, w * 0.46, h * 0.7); for (let y = h * 0.3; y < h; y += 22) { g.fillStyle = '#bfb193'; g.fillRect(w * 0.27, y, w * 0.46, 5); } g.fillStyle = '#f3e6cc'; g.font = '900 84px "Arial Black",sans-serif'; g.textAlign = 'center'; g.fillText('GYM STORE', w / 2, h * 0.2); piece(g, 'VX', w * 0.5, h * 0.66, 170, ['#caff7a', '#1fae5a'], '#0c2417', '#fff'); drips(g, w, h, 24, '#4a1c10', 0.4); }) }); block(21.3, 4.24, -10.2, 5.5, 0.08, 7.7, plain(0x9c3c26)); return boxMesh({ ...b, y1: 4.18 }, [f, f, roof, conc, s, s]); },
    van: b => {
      const side = lam({ map: paint(1024, 640, (g, w, h) => { g.fillStyle = '#f1e7cf'; g.fillRect(0, 0, w, h * 0.55); g.fillStyle = '#3a9a97'; g.fillRect(0, h * 0.55, w, h * 0.4); g.fillStyle = '#1c1d20'; g.fillRect(0, h * 0.9, w, h * 0.1); for (const x of [60, 370, 680]) { g.fillStyle = '#33404c'; g.fillRect(x, 70, 270, 200); g.fillStyle = '#f7bd7d88'; g.beginPath(); g.moveTo(x, 70); g.lineTo(x + 150, 70); g.lineTo(x + 40, 270); g.lineTo(x, 270); g.fill(); } for (const x of [210, 810]) { g.fillStyle = '#17181b'; g.beginPath(); g.arc(x, h - 80, 105, 0, 7); g.fill(); g.fillStyle = '#d6d2c6'; g.beginPath(); g.arc(x, h - 80, 52, 0, 7); g.fill(); } g.fillStyle = '#d6d2c6'; g.fillRect(0, h * 0.54, w, 9); }) });
      const end = lam({ map: paint(768, 640, (g, w, h) => { g.fillStyle = '#f1e7cf'; g.fillRect(0, 0, w, h * 0.5); g.fillStyle = '#3a9a97'; g.fillRect(0, h * 0.5, w, h * 0.45); g.fillStyle = '#33404c'; g.fillRect(70, 60, w - 140, 210); g.fillStyle = '#ffeec4'; for (const x of [140, w - 140]) { g.beginPath(); g.arc(x, h * 0.65, 52, 0, 7); g.fill(); } g.fillStyle = '#b9b5a8'; g.fillRect(30, h * 0.83, w - 60, 46); g.fillStyle = '#fff'; g.fillRect(w / 2 - 90, h * 0.84, 180, 38); g.fillStyle = '#223'; g.font = '700 34px monospace'; g.textAlign = 'center'; g.fillText('2GNR8', w / 2, h * 0.84 + 31); }) });
      return boxMesh(b, [side, side, plain(0xf4ecd8), dark, end, end]); },
    barrier: b => { const s = lam({ map: paint(512, 162, (g, w, h) => { g.fillStyle = '#efe8da'; g.fillRect(0, 0, w, h); g.fillStyle = '#e2502d'; for (let x = -160; x < w; x += 150) { g.beginPath(); g.moveTo(x, h); g.lineTo(x + 75, h); g.lineTo(x + 75 + 110, 0); g.lineTo(x + 110, 0); g.fill(); } speck(g, w, h, 900, ['#5d4a36'], 0.4, 5); }) }), p = plain(0xefe8da); return boxMesh(b, [p, p, p, p, s, s]); },
    table: b => { const w = plain(0xa5713f), g = new T.Group(), box = (x, y, z, a, h, d, m) => { const q = new T.Mesh(new T.BoxGeometry(a, h, d), m); q.position.set(x, y, z); q.castShadow = q.receiveShadow = true; g.add(q); }; const x = (b.x0 + b.x1) / 2, z = (b.z0 + b.z1) / 2; for (let i = -2; i <= 2; i++) box(x, 2.17, z + i * 0.2, 2.6, 0.06, 0.18, w); for (const s of [-1, 1]) { box(x, 1.85, z + s * 0.6, 2.6, 0.06, 0.24, w); box(x + s * 0.9, 1.78, z, 0.09, 0.72, 0.8, steel); } return g; },
  };
  for (const b of Yard) if (b.look) scene.add(looks[b.look](b));

  // Rails.
  const red = lam({ color: 0xd8372b });
  const [bar, hand] = Rails; rod(...bar.a, ...bar.b, 0.05, red); for (const x of [-11.2, -8.1, -5]) { rod(x, 0, bar.a[2], x, 0.74, bar.a[2], 0.035, red); block(x, 0.02, bar.a[2], 0.1, 0.04, 0.6, red); }
  rod(...hand.a, ...hand.b, 0.045, steel); for (const k of [0.02, 0.5, 0.97]) { const x = hand.a[0] + (hand.b[0] - hand.a[0]) * k, y = hand.a[1] + (hand.b[1] - hand.a[1]) * k; rod(x, k < 0.1 ? 1.4 : 0, hand.a[2], x, y, hand.a[2], 0.035, steel); }

  // Chain-link fence.
  const link = paint(128, 128, (g, w, h) => { g.clearRect(0, 0, w, h); g.strokeStyle = '#d5dade'; g.lineWidth = 5; for (let i = -1; i < 3; i++) { g.beginPath(); g.moveTo(i * 64, 0); g.lineTo(i * 64 + 128, 128); g.moveTo(i * 64 + 128, 0); g.lineTo(i * 64, 128); g.stroke(); } }, true);
  for (const [x, z, len, turn] of [[-24, 0, 36, Math.PI / 2], [24, -8, 20, Math.PI / 2], [0, -18, 48, 0]]) {
    const t = link.clone(); t.repeat.set(len * 2.6, 3.6 * 2.6); t.needsUpdate = true;
    const m = new T.Mesh(new T.PlaneGeometry(len, 3.6), lam({ map: t, transparent: true, alphaTest: 0.25, side: T.DoubleSide })); m.position.set(x, 1.8, z); m.rotation.y = turn; m.receiveShadow = true; scene.add(m);
    const at = d => turn ? [x, z + d] : [x + d, z]; for (let d = -len / 2; d <= len / 2 + 0.01; d += 4) { const [a, c] = at(d); rod(a, 0, c, a, 3.7, c, 0.045, steel); } const [a, c] = at(-len / 2), [e, f] = at(len / 2); rod(a, 3.6, c, e, 3.6, f, 0.035, steel);
  }
  // Hoop.
  rod(-23.6, 0, -3, -23.6, 3.3, -3, 0.09, steel); block(-23.3, 3.4, -3, 0.06, 1.1, 1.8, plain(0xf5f0e4)); block(-23.26, 3.2, -3, 0.02, 0.45, 0.6, plain(0xe2502d), false);
  { const h = new T.Mesh(new T.TorusGeometry(0.24, 0.02, 6, 18), plain(0xe2502d)); h.rotation.x = Math.PI / 2; h.position.set(-22.98, 3.02, -3); add(h); }

  // The street, houses, palms, hills.
  const road = tiled(12, 256, 256, (g, w, h) => { g.fillStyle = '#6d6a68'; g.fillRect(0, 0, w, h); speck(g, w, h, 4000, ['#fff', '#222'], 0.25, 2); g.fillStyle = '#e8c23c'; g.fillRect(20, h / 2 - 4, w - 90, 8); });
  scene.add(boxMesh({ x0: -140, x1: 140, z0: -32, z1: -20, y0: -0.2, y1: -0.02 }, road)); block(0, -0.02, -19.2, 280, 0.12, 1.4, plain(0xcfc4ae), false);
  const cols = [0xf0c9a0, 0xe9e0c8, 0x9cc7c4, 0xe8a58c, 0xd8cf8f, 0xc9b0c8];
  for (let i = 0; i < 26; i++) {
    const south = i < 14, x = south ? -95 + i * 14.5 : (i < 20 ? -52 : 50) + rnd(6, -6), z = south ? -43 + rnd(3) : -14 + (i - (i < 20 ? 14 : 20)) * 15, w = rnd(11, 8), h = rnd(4.4, 3.2), c = plain(pick(cols));
    block(x, h / 2, z, w, h, 8, c, false); const r = new T.Mesh(new T.CylinderGeometry(0.1, 5.8, 2.4, 4), plain(pick([0x9b5a40, 0x6f5b50, 0x7c4a38]))); r.rotation.y = Math.PI / 4; r.scale.x = w / 8; r.position.set(x, h + 1.2, z); scene.add(r);
    if (south) { block(x - w * 0.2, 1.6, z + 4.02, 1.8, 1.2, 0.06, plain(0x4b5d6e), false); block(x + w * 0.22, 1.1, z + 4.02, 1.1, 2.2, 0.06, plain(0x7a4630), false); }
  }
  for (const [x, c] of [[-17, 0xb23a34], [6, 0x3d6fa5], [21, 0xd8c9a0], [-36, 0x4a7a5a]]) { block(x, 0.62, -21.6, 4.4, 0.62, 1.8, plain(c), false); block(x - 0.2, 1.15, -21.6, 2.4, 0.55, 1.6, plain(0x2d3742), false); for (const d of [-1.4, 1.4]) for (const s of [-0.85, 0.85]) { const t = new T.Mesh(new T.CylinderGeometry(0.33, 0.33, 0.2, 14), dark); t.rotation.x = Math.PI / 2; t.position.set(x + d, 0.33, -21.6 + s); scene.add(t); } }
  const leaf = new T.BufferGeometry(); { const v = [], n = 7; for (let i = 0; i < n; i++) { const a = i / n, b = (i + 1) / n, y = t => 0.5 * t - 1.9 * t * t, w = t => 0.36 * Math.sin(Math.PI * Math.min(1, t * 0.9 + 0.1)); for (const s of [-1, 1]) v.push(a * 3.2, y(a), 0, b * 3.2, y(b), 0, a * 3.2, y(a) - 0.18, s * w(a), b * 3.2, y(b), 0, b * 3.2, y(b) - 0.18, s * w(b), a * 3.2, y(a) - 0.18, s * w(a)); } leaf.setAttribute('position', new T.Float32BufferAttribute(v, 3)); leaf.computeVertexNormals(); }
  const green = new T.MeshLambertMaterial({ color: 0x55803a, side: T.DoubleSide }), bark = plain(0x8a6e50);
  const palm = (x, z, h) => { rod(x, 0, z, x + rnd(0.8, -0.8), h, z, 0.17, bark); const g = new T.Group(); for (let i = 0; i < 13; i++) { const l = new T.Mesh(leaf, green); l.rotation.set(0, i / 13 * 6.283, 0); l.scale.setScalar(rnd(1.15, 0.8)); l.position.y = rnd(0.2); g.add(l); } g.position.set(x, h, z); scene.add(g); };
  for (const [x, z, h] of [[-29, -23, 11], [-12, -19.4, 12.5], [3, -34, 14], [15, -19.4, 11], [30, -12, 12], [31, 4, 13.5], [-29, 3, 13], [-31, 14, 10.5], [38, -30, 12], [-44, -36, 14], [48, 12, 12]]) palm(x, z, h);
  for (let i = 0; i < 5; i++) { rod(-70 + i * 34, 0, -18.9, -70 + i * 34, 9.5, -18.9, 0.13, bark); block(-70 + i * 34, 8.9, -18.9, 0.14, 0.14, 2.2, bark, false); if (i) for (const z of [-0.95, 0, 0.95]) { let y0 = 9; for (let k = 0; k < 8; k++) { const f = t => 9 - 1.1 * Math.sin(Math.PI * t), a = k / 8, b = (k + 1) / 8, x = -70 + (i - 1) * 34; rod(x + a * 34, f(a), -18.9 + z, x + b * 34, f(b), -18.9 + z, 0.02, dark); } } }
  for (const [far, high, c] of [[165, 26, 0xc9a07c], [130, 15, 0xa88a5c]]) { const v = [], n = 90, y = a => high * (0.45 + 0.3 * Math.sin(a * 5 + far) + 0.17 * Math.sin(a * 11.3) + 0.08 * Math.sin(a * 29)); for (let i = 0; i < n; i++) { const a = i / n * 6.2832, b = (i + 1) / n * 6.2832, p = (t, h) => [Math.sin(t) * far, h, Math.cos(t) * far]; v.push(...p(a, -2), ...p(a, y(a)), ...p(b, -2), ...p(b, -2), ...p(a, y(a)), ...p(b, y(b))); } const g = new T.BufferGeometry(); g.setAttribute('position', new T.Float32BufferAttribute(v, 3)); scene.add(new T.Mesh(g, new T.MeshBasicMaterial({ color: c, side: T.DoubleSide, fog: false }))); }
  return { sky };
}
return { build, paint, piece };
})();
