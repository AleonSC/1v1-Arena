// Takes the mannequins, their robes and the stage of the mockup (Art/DressCode/source) and writes them down for the game, into
// Assets/Resources/DressCode: Models.bytes (shapes), Poses.bytes (text: every pose), and pictures of what is woven into the robes.
//   node Art/DressCode/bake.js          Needs Playwright with Chromium.
// How the files are laid out: DressLook.cs, DressPoses.cs. Once Poses.bytes is there it is only written with --poses, as it can be changed by hand.
'use strict';
const fs = require('fs'), path = require('path'), { chromium } = require('playwright');
const root = path.join(__dirname, '../..'), from = path.join(root, 'Art/DressCode/source'), to = path.join(root, 'Assets/Resources/DressCode');

(async () => {
  const browser = await chromium.launch(), page = await browser.newPage();
  page.on('pageerror', e => console.log('PAGE', e.message)); page.on('console', m => console.log(m.text()));
  await page.setContent('<canvas></canvas>');
  for (const f of ['three.min.js', 'rules.js', 'poses.js', 'rig.js', 'looks.js']) {
    let text = fs.readFileSync(path.join(from, f), 'utf8');
    // The game shows all of it mirrored, and a robe is closed left over right: so the other lapel lies on top
    if (f === 'rig.js') { if (!text.includes('s>0?.013:.009')) throw new Error('where are the lapels?'); text = text.replace('s>0?.013:.009', 's<0?.013:.009'); }
    await page.addScriptTag({ content: text });
  }
  const files = await page.evaluate(() => {
    const files = {};
    // ---------- numbers
    let out = new DataView(new ArrayBuffer(1 << 24)), at = 0;
    const byte = v => { out.setUint8(at, Math.max(0, Math.min(255, Math.round(v)))); at++; }, signed = v => { out.setInt8(at, Math.max(-127, Math.min(127, Math.round(v)))); at++; };
    const short = v => { if (Math.abs(v) > 32767) throw new Error('too far ' + v); out.setInt16(at, Math.round(v), true); at += 2; }, whole = v => { out.setInt32(at, v, true); at += 4; }, real = v => { out.setFloat32(at, v, true); at += 4; };
    const STEP = 1 / 8192;

    // ---------- where each piece of cloth is in the pictures, of 2048 by 2048: x, y, width, height from the top, how often it repeats, whether it goes round
    const ROBE = { torso: [0, 0, 1024, 1024, 1, 1], vest: [1024, 0, 512, 1024], trim: [1536, 0, 128, 1024], sleeve: [0, 1024, 1024, 512, 1, 1], leg: [1024, 1024, 1024, 512, 1, 1], sash: [0, 1536, 2048, 128, 4, 1], cord: [0, 1664, 2048, 32, 6, 1] };
    const CLOTH = { front: [0, 0, 512, 1024], side: [512, 0, 1024, 1024], tail: [1536, 0, 128, 1024], back: [0, 1024, 1024, 1024], ribbon: [1920, 0, 128, 2048] };
    const ALL = 2048, EDGE = r => r[3] < 64 ? 4 : 8;
    const inside = (r, u, v) => { const e = EDGE(r), n = r[4] || 1; return [(r[0] + e + u / n * (r[2] - 2 * e)) / ALL, 1 - (r[1] + e + (1 - v) * (r[3] - 2 * e)) / ALL]; };
    const picture = (map, rects, which, size) => {
      const c = document.createElement('canvas'); c.width = c.height = size; const d = c.getContext('2d'), k = size / ALL; d.scale(k, k); d.fillStyle = '#000'; d.fillRect(0, 0, ALL, ALL);
      for (const name in rects) if (map[name]) {
        const r = rects[name], e = EDGE(r), n = r[4] || 1, img = map[name][which].image, w = (r[2] - 2 * e) / n, h = r[3] - 2 * e;
        d.save(); d.beginPath(); d.rect(r[0], r[1], r[2], r[3]); d.clip();
        d.drawImage(img, r[0], r[1], r[2], r[3]); // its edges, a little further
        for (let i = r[5] ? -1 : 0; i < n + (r[5] ? 1 : 0); i++) { d.drawImage(img, r[0] + e + i * w, r[1], w, r[3]); d.drawImage(img, r[0] + e + i * w, r[1] + e, w, h); }
        d.restore();
      }
      return c.toDataURL('image/jpeg', which === 'em' ? .9 : .92);
    };

    const mesh = (g, uvOf, tagOf, others) => {
      const p = g.attributes.position, n = g.attributes.normal, uv = g.attributes.uv, si = g.attributes.skinIndex, sw = g.attributes.skinWeight;
      whole(p.count); whole(g.index.count);
      for (let i = 0; i < p.count; i++) for (const c of ['getX', 'getY', 'getZ']) short(p[c](i) / STEP);
      for (let i = 0; i < p.count; i++) for (const c of ['getX', 'getY', 'getZ']) signed(n[c](i) * 127);
      for (let i = 0; i < p.count; i++) { const [u, v] = uvOf(i, uv.getX(i), uv.getY(i)); short(u * 32767); short(v * 32767); }
      for (let i = 0; i < p.count; i++) byte(tagOf ? tagOf(i) : 0);
      for (let i = 0; i < p.count; i++) for (let k = 0; k < 4; k++) byte(si.getComponent(i, k));
      for (let i = 0; i < p.count; i++) for (let k = 0; k < 4; k++) byte(sw.getComponent(i, k) * 255);
      for (const i of g.index.array) whole(i);
      // The other shapes of the hands, which are the last corners: where those are then, and which way they face
      if (!others) return;
      const n0 = p.count - others[0].attributes.position.count; whole(n0);
      for (const o of others) { const q = o.attributes.position, m = o.attributes.normal; if (n0 + q.count !== p.count) throw new Error('a hand with other corners'); for (let i = 0; i < q.count; i++) { for (const c of ['getX', 'getY', 'getZ']) short(q[c](i) / STEP); for (const c of ['getX', 'getY', 'getZ']) signed(m[c](i) * 127); } }
    };

    // ---------- bones: how to get from the pose the shapes are made in to each of them
    whole(NB); for (const m of INV) { const e = m.elements; for (let r = 0; r < 3; r++) for (let c = 0; c < 4; c++) real(e[c * 4 + r]); }
    // ---------- the mannequin. 1 is its left hand, 2 the right one ("left" as in the mockup): fists here, then as claws, then open
    { const parts = [merge(chromeParts()), hand('L', 0), hand('R', 0)], ends = []; let n = 0; for (const p of parts) ends.push(n += p.attributes.position.count);
      mesh(merge(parts), (i, u, v) => [u, v], i => ends.findIndex(e => i < e), [.5, 1].map(o => merge([hand('L', o), hand('R', o)]))); }

    // ---------- the four robes
    // What is woven in shines, and how much is all that is kept: the colours come from the shader
    const blind = document.createElement('canvas').getContext('2d');
    for (const m of ['line', 'poly', 'dot']) { const was = Paint.prototype[m]; Paint.prototype[m] = function (...a) { const c = this.c; this.c = blind; was.apply(this, a); this.c = c; }; }
    const keys = Object.keys(ROBES); whole(keys.length);
    for (const key of keys) {
      const R = ROBES[key], P = robeParts(R), W = weave({ ...R, glow: '#ffffff', glow2: '#ffffff' }, key.length * 991 + key.charCodeAt(0));
      const names = Object.keys(P), ends = []; let n = 0; for (const k of names) ends.push(n += P[k].attributes.position.count);
      mesh(merge(names.map(k => P[k])), (i, u, v) => inside(ROBE[names[ends.findIndex(e => i < e)]], u, v));
      const panels = R.panels(); whole(panels.length);
      for (const p of panels) {
        const r = CLOTH[p.tex], a = inside(r, 0, 0), b = inside(r, 1, 1);
        for (const v of [p.c, p.r, p.bone, p.free ? 1 : 0]) whole(v);
        for (const v of [p.grav ?? 1, p.drag ?? .974, p.stiff || .25, p.shape || 0, p.lift || .012, a[0], a[1], b[0], b[1]]) real(v);
        const cells = p.tex === 'tail' ? [6, 64] : p.tex === 'ribbon' ? [6, 120] : p.tex === 'front' ? [20, 56] : [36, 60]; for (const v of cells) real(v);
        for (let j = 0; j <= p.r; j++) for (let i = 0; i <= p.c; i++) for (const v of p.at(i / p.c, j / p.r)) real(v);
      }
      for (const [rects, name] of [[ROBE, 'robe'], [CLOTH, 'cloth']]) { files[`${key}_${name}.jpg`] = picture(W, rects, 'map', 1024); files[`${key}_${name}_light.jpg`] = picture(W, rects, 'em', 2048); }
    }

    // ---------- the giants round the stage: a mannequin in each robe's stance, as points of light
    { const r = rng(77);
      const lite = merge(chromeParts(true).concat([sheet(20, 18, (u, v) => { const y = lerp(TY0, TY1, v); return { p: tors(u, y, -.02), w: torsW(y) }; }), ...[1, -1].flatMap(s => { const k = s > 0 ? 'L' : 'R', X = s * .095; return [tube(9, [[X, .93, 0, .082, .09], [X, .75, 0, .076, .082], [X, .55, 0, .058, .062], [X, .42, 0, .05, .054]], v => [[B['th' + k], 1 - sm(.75, 1, v)], [B['sh' + k], sm(.75, 1, v)]]), xf(tube(9, [[0, 0, 0, .052, .052], [0, -.12, 0, .046, .048], [0, -.285, 0, .036, .038]], one(B['ua' + k])), new T3.Matrix4().compose(BIND.j['sh' + k], new T3.Quaternion().setFromAxisAngle(AZ, s * Math.PI / 4), V(1, 1, 1)))]; })]));
      const spots = [['tiger', -46, -62, 30], ['crane', -15, -92, 40], ['serpent', 30, -84, 36], ['dragon', 62, -40, 34], ['serpent', -62, 40, 30], ['tiger', 50, 54, 32], ['crane', 4, 92, 38]], EACH = 4200;
      const idx = lite.index, lp = lite.attributes.position, si = lite.attributes.skinIndex, sw = lite.attributes.skinWeight; whole(spots.length * EACH);
      for (const [k, x, z, h] of spots) {
        const s = new Skel(), P = copy(REST[k]), Q = QN(), feet = ['lf', 'rf'].map(f => ({ p: V(...P[f].slice(0, 3)), q: new T3.Quaternion().setFromEuler(new T3.Euler(P[f][4] * D2R, P[f][3] * D2R, 0, 'YXZ')), down: true })); s.solve(P, V(), 0, 1, feet, 0);
        const M = s.m.map((m, i) => m.clone().multiply(INV[i])), f = Math.atan2(-x, -z) + .3 * (r() - .5), sc = h / 1.8, vs = []; Q.setFromAxisAngle(AY, f);
        for (let i = 0; i < lp.count; i++) { const o = V(), v = V().fromBufferAttribute(lp, i); for (let q = 0; q < 4; q++) { const w = sw.getComponent(i, q); if (w) o.addScaledVector(v.clone().applyMatrix4(M[si.getComponent(i, q)]), w); } vs.push(o); }
        const n = idx.count / 3, cum = []; let tot = 0; for (let t = 0; t < n; t++) { const A = vs[idx.array[t * 3]], Bq = vs[idx.array[t * 3 + 1]], C = vs[idx.array[t * 3 + 2]]; tot += Bq.clone().sub(A).cross(C.clone().sub(A)).length(); cum.push(tot); }
        const a = V(); for (let q = 0; q < EACH; q++) {
          const y = r() * tot; let lo = 0, hi = n - 1; while (lo < hi) { const m = (lo + hi) >> 1; cum[m] < y ? lo = m + 1 : hi = m; } let u = r(), v = r(); if (u + v > 1) { u = 1 - u; v = 1 - v; }
          a.copy(vs[idx.array[lo * 3]]).multiplyScalar(1 - u - v).addScaledVector(vs[idx.array[lo * 3 + 1]], u).addScaledVector(vs[idx.array[lo * 3 + 2]], v); a.y = Math.round(a.y * 70) / 70; a.multiplyScalar(sc).applyQuaternion(Q);
          for (const w of [a.x + x, a.y - 9, a.z + z]) short(w * 200); byte(keys.indexOf(k)); byte(r() * 255);
        }
      } }
    { let s = ''; const b = new Uint8Array(out.buffer, 0, at); for (let i = 0; i < at; i += 32768) s += String.fromCharCode(...b.subarray(i, i + 32768)); files['Models.bytes'] = ',' + btoa(s); }

    // ---------- the lines in the floor
    { const w = 1536, h = 960, cv = document.createElement('canvas'); cv.width = w; cv.height = h; const c = cv.getContext('2d'); c.fillStyle = '#000'; c.fillRect(0, 0, w, h); const px = w / 14.4, q = rng(5); c.lineJoin = 'round';
      const L = (p, l, a) => { c.strokeStyle = `rgba(255,255,255,${a})`; c.lineWidth = l; c.beginPath(); p.forEach((x, i) => i ? c.lineTo(...x) : c.moveTo(...x)); c.stroke(); };
      for (let x = 0; x <= w; x += px) L([[x, 0], [x, h]], 1, .16); for (let y = 0; y <= h; y += px) L([[0, y], [w, y]], 1, .16);
      for (let i = 0; i < 150; i++) { let x = Math.round(q() * w / 18) * 18, y = Math.round(q() * h / 18) * 18; const P = [[x, y]]; let d = Math.floor(q() * 4) * 2; for (let s = 0; s < 3 + q() * 4; s++) { d += [-1, 0, 1][Math.floor(q() * 3)]; const l = (1 + Math.floor(q() * 6)) * 18; x += Math.round(Math.cos(d * Math.PI / 4)) * l; y += Math.round(Math.sin(d * Math.PI / 4)) * l; P.push([x, y]); } L(P, 1.4 + q() * 1.6, .22 + q() * .4); c.fillStyle = 'rgba(255,255,255,.8)'; c.fillRect(x - 3, y - 3, 6, 6); }
      const C = (R, l, a, d) => { c.setLineDash(d || []); c.strokeStyle = `rgba(255,255,255,${a})`; c.lineWidth = l; c.beginPath(); c.arc(w / 2, h / 2, R * px, 0, 7); c.stroke(); c.setLineDash([]); }; C(3.1, 4, .8); C(3.0, 1.5, .5); C(2.75, 14, .28, [3, 9]); C(1.5, 2, .6); C(1.38, 8, .35, [26, 14]);
      for (let i = 0; i < 24; i++) { const a = i / 24 * 6.283; L([[w / 2 + Math.cos(a) * 3.1 * px, h / 2 + Math.sin(a) * 3.1 * px], [w / 2 + Math.cos(a) * (i % 6 ? 3.25 : 3.6) * px, h / 2 + Math.sin(a) * (i % 6 ? 3.25 : 3.6) * px]], 3, .7); }
      c.strokeStyle = '#fff'; c.lineWidth = 16; c.strokeRect(8, 8, w - 16, h - 16); c.lineWidth = 2; c.globalAlpha = .6; c.strokeRect(30, 30, w - 60, h - 60); files['floor.jpg'] = cv.toDataURL('image/jpeg', .92); }
    // ---------- readings that float round the stage, four in one picture
    { const c = document.createElement('canvas'); c.width = 1024; c.height = 720; const d = c.getContext('2d'); keys.forEach((k, i) => {
        const p = new Paint(512, 360, { ...ROBES[k], glow: '#ffffff', glow2: '#ffffff', base: '#000000', base2: '#000000' }, (i + 1) * 31 + 5), e = p.e, w = a => `rgba(255,255,255,${a})`;
        e.strokeStyle = w(.8); e.lineWidth = 3; e.strokeRect(5, 5, 502, 350); e.fillStyle = w(.10); e.fillRect(5, 5, 502, 350); e.fillStyle = w(.8); e.fillRect(5, 5, 502, 16); p.pat(24, 44, 230, 230, 1.1, .7); e.strokeStyle = w(.4); e.strokeRect(24, 44, 230, 230);
        for (let q = 0; q < 11; q++) { e.fillStyle = w(.65); e.fillRect(282, 48 + q * 21, 40 + p.r() * 170, 6); e.fillStyle = w(.25); e.fillRect(282, 58 + q * 21, 20 + p.r() * 120, 3); }
        e.beginPath(); for (let q = 0; q <= 90; q++) e.lineTo(24 + q * 5.15, 314 + 22 * Math.sin(q * .33 + i + 1) * Math.sin(q * .07 + i + 1)); e.strokeStyle = w(.9); e.stroke(); d.drawImage(e.canvas, i % 2 * 512, (i >> 1) * 360);
      }); files['panes.jpg'] = c.toDataURL('image/jpeg', .9); }

    // ---------- the poses, as text
    { const num = v => String(Math.round(v * 1000) / 1000), line = o => FIELDS.filter(k => o[k]).map(k => k + ' ' + o[k].map(num).join(' ')).join('  ');
      let s = '# Every pose of Dress Code. A pose is in the fighter\'s own frame: metres, x to their right, y up, z towards the rival; angles in degrees as forward, to the right, to the left.\n'
        + '# h where the hips are, hr how they are turned, c the chest, d the head. L R the hands (L is the leading one, on the right), le re where the elbows point.\n'
        + '# lf rf the ankles: x y z, turned, toes down. lk rk where the knees point. g the hands: 0 a fist, 1 open. lw rw the wrists: bent, twisted.\n'
        + '# rest: how a robe stands. A move: seconds, how it gets there (i faster and faster, o slower and slower, s both), and what is different from "guard".\n';
      s += 'guard ' + line(GUARD) + '\n'; for (const k in STANCE) s += 'rest ' + k + ' ' + line(STANCE[k]) + '\n';
      for (const k in A) { s += 'move ' + k + '\n'; for (const [t, e, o] of A[k]) s += ` ${num(t)} ${e} ${line(o)}\n`; }
      files['Poses.bytes'] = ',' + btoa(s); }
    return files;
  });
  fs.mkdirSync(to, { recursive: true });
  for (const f in files) { const p = path.join(to, f); if (f === 'Poses.bytes' && fs.existsSync(p) && !process.argv.includes('--poses')) continue; fs.writeFileSync(p, Buffer.from(files[f].split(',')[1], 'base64')); console.log(f, (fs.statSync(p).size / 1024).toFixed(0) + ' KB'); }
  await browser.close();
})().catch(e => { console.error(e); process.exit(1); });
