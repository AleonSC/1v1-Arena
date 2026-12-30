// The crowd: every kind of visitor, as a list of simple shapes. Up close they are turned into little cubes, far off into plain boxes.
// Measured in U: 30 to the metre. They look along +z.
const U = 1 / 30;
const BODY = 0, HEAD = 1, LEGL = 2, LEGR = 3, ARML = 4, ARMR = 5;
// Colours a person wears; DARK and LIGHT are always the same.
const SKIN = 0, HAIR = 1, TOP = 2, TOP2 = 3, LEGS = 4, SHOE = 5, HAT = 6, EXTRA = 7, DARK = 8, LIGHT = 9;

const b = (part, slot, x, y, z, w, h, d, o = {}) => ({ part, slot, k: 'b', x, y, z, w, h, d, r: 1.2, ...o });
const e = (part, slot, x, y, z, w, h, d, o = {}) => ({ part, slot, k: 'e', x, y, z, w, h, d, ...o });
const c = (part, slot, x, y, z, w, h, d, o = {}) => ({ part, slot, k: 'c', x, y, z, w, h, d, t: 0, ...o }); // a cone, t: how wide its top is

function body(o = {}) {
  const a = [], top = o.stripes ? { alt: TOP2, every: o.stripes } : {};
  for (const s of [-1, 1]) {
    const leg = s < 0 ? LEGL : LEGR, arm = s < 0 ? ARML : ARMR;
    a.push(b(leg, o.shorts ? SKIN : LEGS, 3.5 * s, 13.5, 0, 5, 22, 6));
    if (o.shorts) a.push(b(leg, LEGS, 3.5 * s, 20, 0, 5.4, 10, 6.4));
    a.push(b(leg, SHOE, 3.5 * s, 2, 1, 5, 4, 8));
    a.push(b(arm, o.bare ? SKIN : TOP, 8 * s, 34, 0, 4, 18, 5, o.bare ? {} : top));
    if (o.bare) a.push(b(arm, TOP, 8 * s, 40, 0, 4.4, 8, 5.4, top));
    a.push(b(arm, o.gloves ?? SKIN, 8 * s, 24, 0, 4, 5, 5));
  }
  a.push(b(BODY, TOP, 0, 34, 0, 12, 20, 8, { r: 2, ...top }));
  if (o.belt !== false && !o.robe) a.push(b(BODY, DARK, 0, 25, 0, 12, 2, 8, { fine: 1 }));
  if (o.open) a.push(b(BODY, TOP2, 0, 35, 3.5, 4, 18, 2, { r: 0 }));
  if (o.robe) a.push(c(BODY, o.robeSlot ?? TOP, 0, 15, 0, 19, 24, 15, { t: .62 }));
  if (o.robe) a.push(c(BODY, TOP2, 0, 4.5, 0, 20, 3, 16, { t: .95, fine: 1 }));
  if (o.cape) a.push(c(BODY, EXTRA, 0, 26, -5, 19, 36, 5, { t: .65 }));
  if (o.pack) a.push(b(BODY, EXTRA, 0, 35, -7, 11, 15, 7, { r: 2 }), b(BODY, DARK, 0, 33, -10.5, 7, 6, 1, { r: 0, fine: 1 }), b(BODY, EXTRA, -4, 37, 3.6, 2, 13, 2, { r: 0, fine: 1 }), b(BODY, EXTRA, 4, 37, 3.6, 2, 13, 2, { r: 0, fine: 1 }));
  if (o.wings) for (const s of [-1, 1]) a.push(e(BODY, EXTRA, 11 * s, 42, -6, 18, 20, 2.4), e(BODY, EXTRA, 9 * s, 29, -6, 13, 13, 2.4));
  a.push(b(BODY, SKIN, 0, 45, 0, 5, 4, 5));
  a.push(b(HEAD, SKIN, 0, 51.5, 0, 10, 11, 10, { r: 3 }));
  if (o.face !== false) {
    a.push(b(HEAD, DARK, -2.5, 52, 4.5, 1, 2, 1, { r: 0, fine: 1 }), b(HEAD, DARK, 2.5, 52, 4.5, 1, 2, 1, { r: 0, fine: 1 }));
    a.push(b(HEAD, DARK, 0, 48.5, 4.5, 2, 1, 1, { r: 0, fine: 1 }));
  }
  return a;
}
const short = [b(HEAD, HAIR, 0, 56, -.5, 11, 5, 11, { r: 2.4 }), b(HEAD, HAIR, 0, 52, -4, 11, 9, 4, { r: 1.5 })];
const long = [b(HEAD, HAIR, 0, 56, -.5, 12, 5, 12, { r: 2.4 }), b(HEAD, HAIR, 0, 48, -4.5, 13, 18, 4, { r: 1.5 }), b(HEAD, HAIR, -5.5, 50, -1, 2, 14, 7), b(HEAD, HAIR, 5.5, 50, -1, 2, 14, 7)];
const beard = [b(HEAD, HAIR, 0, 47.5, 4, 9, 5, 4), b(HEAD, DARK, 0, 48.5, 5.5, 2, 1, 1, { r: 0, fine: 1 })];
const back = [b(HEAD, HAIR, 0, 51, -4, 11, 8, 4)];
const brim = (w, y = 56) => c(HEAD, HAT, 0, y, 0, w, 2, w, { t: .95 });

// name: [how many of them there are, their shapes]
const KINDS = {
  short: [16, [...body({ bare: 1 }), ...short]],
  coat: [11, [...body({ open: 1 }), ...short]],
  long: [13, [...body({ shorts: 1 }), ...long]],
  dress: [8, [...body({ robe: 1, bare: 1 }), ...long]],
  striped: [6, [...body({ stripes: 3, bare: 1 }), ...short]],
  afro: [6, [...body({ open: 1 }), e(HEAD, HAIR, 0, 56, -1.5, 19, 17, 17)]],
  bald: [5, [...body({ open: 1 }), ...beard]],
  cap: [8, [...body({ bare: 1 }), ...back, b(HEAD, HAT, 0, 57, -.5, 11, 5, 11, { r: 2.4 }), b(HEAD, HAT, 0, 55.5, 7, 9, 1.6, 6, { r: .4 })]],
  beanie: [6, [...body(), ...back, b(HEAD, HAT, 0, 57, -.3, 11.6, 7, 11.6, { r: 3 }), b(HEAD, EXTRA, 0, 54, -.3, 12, 2, 12), e(HEAD, EXTRA, 0, 62, 0, 5, 5, 5)]],
  bucket: [3, [...body({ stripes: 3, pack: 1 }), ...back, c(HEAD, HAT, 0, 58, 0, 12, 6, 12, { t: .8 }), c(HEAD, HAT, 0, 55, 0, 17, 2.6, 17, { t: .72 })]],
  hood: [6, [...body({ pack: 1 }), b(HEAD, TOP, 0, 52, -1.6, 13, 14, 11, { r: 3.5 }), b(HEAD, SKIN, 0, 51.5, 3.6, 8, 8, 2.6, { r: 1 }), b(HEAD, DARK, -2.5, 52, 4.5, 1, 2, 1, { r: 0, fine: 1 }), b(HEAD, DARK, 2.5, 52, 4.5, 1, 2, 1, { r: 0, fine: 1 })]],
  wizard: [5, [...body({ robe: 1 }), ...beard, b(HEAD, HAIR, 0, 43, 5, 7, 8, 3), brim(20), c(HEAD, HAT, 0, 66, -1, 12, 19, 12, { t: .12 }), c(HEAD, EXTRA, 0, 58, 0, 12.4, 2, 12.4, { t: .95, fine: 1 })]],
  mushroom: [5, [...body({ bare: 1 }), e(HEAD, HAT, 0, 57, 0, 23, 15, 23), ...[[0, 64, 3], [7, 60, 6], [-7, 60, 5], [8, 60, -4], [-7, 61, -6], [0, 58, 10.4]].map(([x, y, z]) => e(HEAD, LIGHT, x, y, z, 6, 5, 6))]],
  knight: [6, [...body({ gloves: TOP, face: false, cape: 1 }), b(HEAD, TOP, 0, 52, 0, 12, 13, 12, { r: 3 }), b(HEAD, DARK, 0, 52, 5.6, 8, 2, 1.6, { r: 0 }), b(HEAD, HAT, 0, 61, -2, 2.4, 7, 11)]],
  fairy: [4, [...body({ wings: 1, robe: 1, bare: 1 }), ...long]],
  robot: [4, [...body({ gloves: TOP2, face: false }), b(HEAD, HAT, 0, 53, 0, 15, 14, 14, { r: 0 }), b(HEAD, DARK, 0, 54, 6.8, 11, 6, 1.4, { r: 0 }), b(HEAD, EXTRA, -3, 54, 7.4, 2, 2, 1.4, { r: 0 }), b(HEAD, EXTRA, 3, 54, 7.4, 2, 2, 1.4, { r: 0 }), b(HEAD, DARK, 0, 63, 0, 1, 6, 1, { r: 0 }), e(HEAD, EXTRA, 0, 67, 0, 4, 4, 4)]],
  straw: [5, [...body({ bare: 1 }), ...back, brim(23), c(HEAD, HAT, 0, 59.5, 0, 13, 6, 13, { t: .8 }), b(HEAD, EXTRA, 0, 57.8, 0, 12.6, 1.6, 12.6, { fine: 1 })]],
  pirate: [4, [...body({ open: 1, stripes: 2 }), ...beard, b(HEAD, HAT, 0, 58.5, 0, 21, 6, 9, { r: 2 }), b(HEAD, HAT, 0, 60, 0, 12, 8, 11, { r: 2 }), b(HEAD, LIGHT, 0, 59.5, 5, 4, 4, 2.4, { r: 1 }), b(HEAD, DARK, 2.5, 52, 4.8, 3, 3, 1.4, { r: 0, fine: 1 })]],
  viking: [3, [...body({ cape: 1 }), ...beard, b(HEAD, HAT, 0, 57, 0, 12, 7, 12, { r: 3 }), c(HEAD, LIGHT, -8, 61, 0, 4, 9, 4, { t: .2 }), c(HEAD, LIGHT, 8, 61, 0, 4, 9, 4, { t: .2 })]],
  cat: [5, [...body({ gloves: TOP2 }), ...short, c(HEAD, HAIR, -4, 60.5, 0, 5, 6, 3, { t: .1 }), c(HEAD, HAIR, 4, 60.5, 0, 5, 6, 3, { t: .1 }), b(BODY, HAIR, 0, 24, -10, 3, 3, 13)]],
  astronaut: [3, [...body({ gloves: TOP2, face: false, pack: 1 }), e(HEAD, TOP, 0, 53, 0, 17, 17, 17), e(HEAD, HAT, 0, 53, 4, 12, 10, 11)]],
  crown: [3, [...body({ robe: 1, cape: 1 }), ...long, b(HEAD, HAT, 0, 59, 0, 11, 3, 11, { r: 0 }), ...[[-4, 4], [4, 4], [-4, -4], [4, -4], [0, 4.6]].map(([x, z]) => b(HEAD, HAT, x, 61.5, z, 2, 4, 2, { r: 0 }))]],
  pumpkin: [3, [...body({ robe: 1, face: false }), e(HEAD, HAT, 0, 54, 0, 18, 15, 17), b(HEAD, DARK, -3.5, 55, 8, 3, 3, 3, { r: 0 }), b(HEAD, DARK, 3.5, 55, 8, 3, 3, 3, { r: 0 }), b(HEAD, DARK, 0, 50.5, 7.6, 8, 2, 3, { r: 0 }), b(HEAD, EXTRA, 0, 63, 0, 2, 4, 2, { r: 0 })]],
  alien: [4, [...body({ bare: 1, face: false }), e(HEAD, SKIN, 0, 55, 0, 16, 18, 14), e(HEAD, DARK, -4, 54, 5.6, 5, 6, 4), e(HEAD, DARK, 4, 54, 5.6, 5, 6, 4), b(HEAD, SKIN, -4, 66, 0, 1, 7, 1, { r: 0 }), b(HEAD, SKIN, 4, 66, 0, 1, 7, 1, { r: 0 }), e(HEAD, EXTRA, -4, 70, 0, 4, 4, 4), e(HEAD, EXTRA, 4, 70, 0, 4, 4, 4)]],
};
const KIND = Object.keys(KINDS);

function inside(p, x, y, z) {
  x -= p.x; y -= p.y; z -= p.z;
  if (p.k === 'e') return (2 * x / p.w) ** 2 + (2 * y / p.h) ** 2 + (2 * z / p.d) ** 2 <= 1;
  if (p.k === 'c') { const v = y / p.h + .5; if (v < 0 || v > 1) return false; const s = 1 + (p.t - 1) * v; return (2 * x / p.w / s) ** 2 + (2 * z / p.d / s) ** 2 <= 1; }
  const r = Math.min(p.r, p.w / 2, p.h / 2, p.d / 2), q = (v, s) => Math.max(0, Math.abs(v) - s / 2 + r);
  if (Math.abs(x) > p.w / 2 || Math.abs(y) > p.h / 2 || Math.abs(z) > p.d / 2) return false;
  return r === 0 || Math.hypot(q(x, p.w), q(y, p.h), q(z, p.d)) <= r + .35;
}
const FACES = [[1, 0, 0], [-1, 0, 0], [0, 1, 0], [0, -1, 0], [0, 0, 1], [0, 0, -1]];

/** A box's twelve triangles; add(corner, normal) is called for every corner. */
function boxFaces(x, y, z, w, h, d, add, skip) {
  for (const n of FACES) {
    if (skip && skip(n)) continue;
    const a = n[0] ? [0, 1, 0] : n[1] ? [0, 0, 1] : [1, 0, 0], t = [n[1] * a[2] - n[2] * a[1], n[2] * a[0] - n[0] * a[2], n[0] * a[1] - n[1] * a[0]];
    const at = (i, j) => add([x + (n[0] + a[0] * i + t[0] * j) * w / 2, y + (n[1] + a[1] * i + t[1] * j) * h / 2, z + (n[2] + a[2] * i + t[2] * j) * d / 2], n);
    at(-1, -1); at(1, -1); at(1, 1); at(-1, -1); at(1, 1); at(-1, 1);
  }
}

/** {pos, nor, info}: info is which part, and which of the colours. */
function personMesh(shapes, fine) {
  const pos = [], nor = [], info = [];
  if (!fine) {
    for (const p of shapes) {
      if (p.fine) continue;
      const bands = p.k === 'b' ? (p.alt !== undefined ? 3 : 1) : p.k === 'c' ? 3 : 1;
      for (let i = 0; i < bands; i++) {
        const v = (i + .5) / bands, s = p.k === 'c' ? 1 + (p.t - 1) * v : 1, q = p.k === 'e' ? .84 : s * (p.k === 'c' ? .9 : 1);
        boxFaces(p.x, p.y + (v - .5) * p.h, p.z, p.w * q, p.h / bands * (p.k === 'e' ? .84 : 1), p.d * q, (a, n) => { pos.push(...a); nor.push(...n); info.push(p.part, i % 2 ? p.alt ?? p.slot : p.slot); });
      }
    }
    return { pos, nor, info };
  }
  for (let part = 0; part < 6; part++) {
    const mine = shapes.filter(p => p.part === part), cells = new Map(), key = (x, y, z) => (x + 64) * 65536 + (y + 64) * 256 + z + 64;
    for (const p of mine)
      for (let x = Math.floor(p.x - p.w / 2); x < p.x + p.w / 2; x++) for (let y = Math.floor(p.y - p.h / 2); y < p.y + p.h / 2; y++) for (let z = Math.floor(p.z - p.d / 2); z < p.z + p.d / 2; z++)
        if (inside(p, x + .5, y + .5, z + .5)) cells.set(key(x, y, z), [x, y, z, p.alt !== undefined && Math.floor(y / p.every) % 2 ? p.alt : p.slot]);
    for (const [x, y, z, slot] of cells.values())
      boxFaces(x + .5, y + .5, z + .5, 1, 1, 1, (a, n) => { pos.push(...a); nor.push(...n); info.push(part, slot); }, n => cells.has(key(x + n[0], y + n[1], z + n[2])));
  }
  return { pos, nor, info };
}

const SKINS = ['skin0', 'skin1', 'skin1', 'skin2', 'skin2', 'skin3', 'rust', 'brown'];
const HAIRS = ['ink', 'ink', 'umber', 'brown', 'rust', 'tan', 'gold', 'stone', 'umber', 'black', 'orange', 'pink0'];
const CLOTH = ['red', 'wine', 'grey1', 'grey2', 'ink', 'slate2', 'slate3', 'navy', 'brown', 'rust', 'tan', 'leather', 'silver', 'white', 'violet1', 'green0', 'blue1', 'teal1', 'stone', 'scarlet', 'violet0', 'pine', 'sand', 'steel', 'maroon'];
const DOWN = ['ink', 'grey1', 'navy', 'slate2', 'brown', 'umber', 'blue0', 'grey2', 'maroon', 'stone'];
const LOUD = ['scarlet', 'violet2', 'blue2', 'green1', 'amber', 'white', 'pink1', 'teal2', 'red', 'violet1', 'gold', 'blue1'];

// The one to find.
const WANTED = { kind: 'bucket', c: ['skin1', 'umber', 'yellow', 'blue1', 'rust', 'white', 'yellow', 'scarlet'].map(n => P[n]) };

/** Somebody at random. */
function dressUp(rnd) {
  const pick = a => a[Math.floor(rnd() * a.length)];
  let n = rnd() * KIND.reduce((s, k) => s + KINDS[k][0], 0), kind = KIND[0];
  for (const k of KIND) if ((n -= KINDS[k][0]) < 0) { kind = k; break; }
  const l = [pick(SKINS), pick(HAIRS), pick(CLOTH), pick(CLOTH), pick(DOWN), pick(['ink', 'brown', 'white', 'grey1', 'umber']), pick(LOUD), pick(LOUD)];
  const set = (i, a) => l[i] = pick(a);
  if (kind === 'mushroom') set(HAT, ['scarlet', 'red', 'scarlet', 'violet1', 'green1']);
  if (kind === 'knight') { set(TOP, ['steel', 'slate3', 'silver', 'grey2']); l[LEGS] = 'slate2'; }
  if (kind === 'robot') { set(TOP, ['tan', 'silver', 'steel']); l[HAT] = l[TOP]; set(EXTRA, ['sky', 'lime2', 'coral']); }
  if (kind === 'straw') set(HAT, ['gold', 'butter', 'tan']);
  if (kind === 'pirate') { set(HAT, ['ink', 'black', 'wine']); set(TOP, ['wine', 'blue0', 'ink']); l[TOP2] = 'white'; }
  if (kind === 'viking') { l[HAT] = 'steel'; set(HAIR, ['orange', 'gold', 'rust']); set(EXTRA, ['brown', 'umber']); }
  if (kind === 'astronaut') { l[TOP] = 'white'; l[LEGS] = 'silver'; l[SHOE] = 'steel'; set(HAT, ['amber', 'teal1']); l[TOP2] = 'steel'; l[EXTRA] = 'steel'; }
  if (kind === 'crown') { l[HAT] = 'yellow'; set(TOP, ['violet1', 'red', 'blue1']); set(EXTRA, ['red', 'violet0']); }
  if (kind === 'pumpkin') { l[HAT] = 'orange'; l[EXTRA] = 'green0'; set(TOP, ['ink', 'violet0', 'pine']); }
  if (kind === 'alien') { set(SKIN, ['lime', 'lime2', 'green1']); set(TOP, ['violet1', 'steel', 'silver']); }
  if (kind === 'wizard') { set(TOP, ['blue1', 'violet1', 'blue0', 'violet0', 'pine']); l[HAT] = l[TOP]; set(HAIR, ['silver', 'white', 'steel']); l[EXTRA] = 'yellow'; l[TOP2] = 'yellow'; }
  if (kind === 'fairy') { set(EXTRA, ['silver', 'ice', 'pink2', 'white']); set(TOP, ['pink1', 'white', 'lime', 'violet2']); }
  if (kind === 'bucket') { set(HAT, ['stone', 'pine', 'red', 'sand', 'yellow', 'white']); set(TOP, ['white', 'red', 'green0', 'violet1', 'sand']); set(TOP2, ['red', 'ink', 'white', 'violet0']); }
  return { kind, c: l.map(x => P[x]) };
}
// Nearly the one to find: the traps in the crowd.
const TRAPS = [
  { kind: 'bucket', t: { 2: 'yellow', 3: 'red' } }, { kind: 'bucket', t: { 6: 'white' } }, { kind: 'striped', t: {} }, { kind: 'bucket', t: { 2: 'white' } },
  { kind: 'striped', t: { 1: 'gold' } }, { kind: 'bucket', t: { 6: 'blue1' } }, { kind: 'bucket', t: { 3: 'green0' } }, { kind: 'cap', t: {} }, { kind: 'beanie', t: { 7: 'yellow' } }, { kind: 'hood', t: {} },
].map(({ kind, t }) => ({ kind, c: WANTED.c.map((v, i) => t[i] ? P[t[i]] : v) }));
