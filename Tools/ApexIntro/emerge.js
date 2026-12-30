// What page.js of ApexPress doesn't do: things that only partly exist yet. Every shader of the game gets a second main() round its own,
// that works out where in the world a pixel is and whether that has been printed. Also a sky that isn't there yet, the lettering, and the film itself.
'use strict';
const COMMON = `
uniform highp mat4 inBack; uniform highp vec4 inSize, inMode, inTrack, inWave, inCut, inBox; uniform highp vec3 inEye, inStart, inTint, inTint2; uniform highp sampler2D inWay, inNear; uniform highp vec4 inWide;
highp float inHash(highp vec3 p) { p = fract(p * vec3(.1031, .1030, .0973)); p += dot(p, p.yxz + 33.33); return fract((p.x + p.y) * p.z); }
highp vec3 inPlace(highp float z) { highp vec4 q = inBack * vec4(vec3(gl_FragCoord.xy / inSize.xy, z) * 2. - 1., 1.); return q.xyz / q.w; }
// How far round the road this is, from the origin, and how far off the road. Between the texels too, but not across the joint.
highp vec2 inRound(highp vec2 p) {
  highp vec2 q = clamp((p - inBox.xy) * inBox.zw, 0., 1.) * vec2(textureSize(inWay, 0)) - .5, f = fract(q); ivec2 c = ivec2(floor(q)), most = textureSize(inWay, 0) - 1;
  highp vec2 one = texelFetch(inWay, clamp(ivec2(floor(q + .5)), ivec2(0), most), 0).rg, sum = vec2(0.); highp float all = 0.;
  for (int i = 0; i < 4; i++) { ivec2 o = ivec2(i & 1, i >> 1); highp vec2 v = texelFetch(inWay, clamp(c + o, ivec2(0), most), 0).rg; highp float w = (o.x == 1 ? f.x : 1. - f.x) * (o.y == 1 ? f.y : 1. - f.y) * step(abs(v.x - one.x), 12.) * step(abs(v.y - one.y), 12.) + 1e-6; if (abs(v.x - one.x) > 12.) v = one; sum += v * w; all += w; }
  return sum / all;
}
// When the world gets here, in the same metres: along the road, and slower away from it.
highp float inReach(highp vec2 p) {
  highp vec2 u = clamp((p - inWide.xy) * inWide.zw, 0., 1.), q = u * vec2(textureSize(inNear, 0)) - .5, f = fract(q); ivec2 c = ivec2(floor(q)), most = textureSize(inNear, 0) - 1;
  highp float a = texelFetch(inNear, clamp(c, ivec2(0), most), 0).r, b = texelFetch(inNear, clamp(c + ivec2(1, 0), ivec2(0), most), 0).r, d = texelFetch(inNear, clamp(c + ivec2(0, 1), ivec2(0), most), 0).r, e = texelFetch(inNear, clamp(c + 1, ivec2(0), most), 0).r;
  return mix(mix(a, b, f.x), mix(d, e, f.x), f.y);
}
highp float inLaid(highp float at) { return (inTrack.x - at) / max(inTrack.x - inTrack.y, 14.); }
highp float inGrown(highp float at) { return (inWave.x - at) / max(inWave.x - inWave.y, 60.); }
`;
// The road swings up into its place from below, and what stands in the world rises out of the ground.
const LIFT = COMMON.replace('gl_FragCoord.xy', 'vec2(0.)') + `
void main() {
  apexMain(); if (inMode.x > 2.5) return;
  highp vec4 q = inBack * gl_Position; highp vec3 p = q.xyz / q.w; highp vec2 way = inRound(p.xz); highp float k, down;
  if (inMode.x < 1.5 && way.g < 4.5) { k = inLaid(way.r) * max(inTrack.x - inTrack.y, 14.) / 26.; if (k > 1. || k < -2.) return; k = 1. - max(k, 0.); down = 5. * k * k * k; }
  else { k = inGrown(inReach(p.xz)); if (k > 1.6 || k < -1.) return; k = clamp(k / 1.6, 0., 1.); highp float back = k - 1.; down = max(p.y - inTrack.z, 0.) * -(back * back * back * 2.2 + back * back * 1.2) * step(k, .9999); }
  highp mat4 ahead = inverse(inBack); gl_Position += ahead * vec4(0., -down * q.w, 0., 0.);
}`;

// inMode: what it is (1 the road, 2 the world, 3 a car), whether it is only light, whether it is a picture of the shade, the time
const SOLID = COMMON + `
void main() {
  highp vec3 p = inPlace(gl_FragCoord.z), tint = inTint; highp float k, away = length(p - inEye);
  if (inMode.x > 2.5) { // coming through a portal: nothing of it on the other side
    highp float past = dot(p, inCut.xyz) + inSize.w; highp vec3 cell = floor(p / .14);
    if (past < .45 * inHash(cell)) discard;
    apexMain();
    if (inMode.z < .5) { highp float g = exp(-past * 1.7) + .22 * inCut.w * step(.8, inHash(cell + floor(inMode.w * 24.))); OUT.rgb += (inTint * 1.4 + .25) * g * (inMode.y > .5 ? 0. : 1.) * step(.004, inCut.w); }
    return;
  }
  highp vec2 way = inRound(p.xz);
  bool road = inMode.x < 1.5 && way.g < 4.5 && way.g >= 0.;
  if (road) {
    // Laid lengthwise, a slab at a time: each is there all at once, hot, with its joints alight until it has set.
    highp float slab = 6. * exp2(floor(log2(clamp(away * .012, 1., 16.)))), from = floor(way.r / slab) * slab, wide = max(inTrack.x - inTrack.y, 14.);
    k = (inTrack.x - from) / wide; if (k >= 2.6) { apexMain(); return; } if (k < 0.) discard; if (inMode.y > .5 && k < .5) discard;
    apexMain(); if (inMode.z > .5) return;
    highp float left = 1. - smoothstep(1.2, 2.6, k), w = max(fwidth(way.r), .02), joint = min(way.r - from, from + slab - way.r), seam = 1. - smoothstep(.06 + w * .4, .06 + w * 1.6, joint), head = exp(-(inTrack.x - from) / slab * .9);
    if (inMode.y > .5) { OUT *= smoothstep(.5, 1.4, k); return; }
    highp vec3 bit = floor(p / (slab / 12.) + .371);
    OUT.rgb = mix(OUT.rgb, tint * (.30 + .5 * inHash(bit)), exp(-k * 3.2) * .85) + tint * (seam * (.35 + 1.1 * exp(-k * 1.5)) * left + head * .55);
    return;
  }
  k = inGrown(inReach(p.xz)); tint = mix(inTint, inTint2, step(.5, inHash(floor(p / 60.))));
  if (k >= 1.9) { apexMain(); return; }
  if (k < -.7) discard;
  highp float size = exp2(floor(log2(clamp(away * .022, .5, 16.)))), wide = size * 6.;
  highp vec3 cell = floor(p / size + .371), at = p / wide + .113, fw = max(fwidth(p), 1e-5), big = smoothstep(.04, .2, fw / max(fw.x, max(fw.y, fw.z)));
  highp vec3 line = (1. - smoothstep(vec3(.4), vec3(1.6), (.5 - abs(fract(at) - .5)) * wide / fw)) * big;
  highp float wire = max(line.x, max(line.y, line.z)), h = inHash(cell), old = k - h * .85, there = step(0., old);
  highp float early = smoothstep(-.7, -.1, k);
  if (inMode.z > .5) { if (there < .5) discard; apexMain(); return; }
  if (inMode.y > .5) { if (k < .5) discard; apexMain(); OUT *= smoothstep(.5, 1.4, k); return; }
  if (there < .5 && wire * early < .25) discard;
  apexMain();
  highp float left = 1. - smoothstep(1., 1.9, k);
  highp vec3 glow = tint * wire * (.9 + .9 * early) * left * .72;
  if (there < .5) { OUT = vec4(glow * early, 1.); return; }
  highp float fresh = exp(-old * 5.) * left;
  OUT.rgb = mix(OUT.rgb, tint * (.35 + .8 * inHash(cell + 7.)), fresh * .9) + glow * .55 + tint * .5 * exp(-old * 22.) * left;
}`;
// Nothing yet: dark, with a grid far below, and the sky put in from the horizon up. inTrack: how far that is, the grid's height, the pulse on it
const SKY = COMMON + `
void main() {
  highp vec3 d = normalize(inPlace(1.) - inEye); apexMain(); highp vec3 sky = OUT.rgb;
  highp float up = d.y, round = atan(d.x, d.z), k = up < 0. ? (inTrack.x - .75) * 6. : inTrack.x * 1.9 - .02 - up * .75;
  highp vec2 cell = floor(vec2(round * 26., up * 34.)); highp float h = inHash(vec3(cell, 3.)), old = k - h * .8;
  highp vec3 none = vec3(.010, .013, .032) + vec3(.018, .030, .070) * exp(-abs(up) * 5.);
  if (up < -.002) {
    highp float t = (inTrack.y - inEye.y) / up; highp vec2 q = inEye.xz + d.xz * t, w = max(fwidth(q), 1e-4);
    highp vec2 a = 1. - smoothstep(vec2(.3), vec2(1.5), (.5 - abs(fract(q / 40.) - .5)) * 40. / w), b = 1. - smoothstep(vec2(.3), vec2(1.5), (.5 - abs(fract(q / 8.) - .5)) * 8. / w);
    highp float far = length(q - inStart.xz), fade = exp(-t * .0016) * (1. - smoothstep(6., 22., max(w.x, w.y)));
    none += inTint * (max(a.x, a.y) * .16 + max(b.x, b.y) * .06 * exp(-t * .02)) * fade;
    none += inTint * (max(a.x, a.y) * .7 + max(b.x, b.y) * .3) * exp(-abs(far - inTrack.z) * .03) * inTrack.w * fade;
    none += inTint * (1.6 * exp(-far * .5) + .25 * exp(-far * .09)) * inWave.z; // the origin
  }
  highp vec3 c = mix(none, sky, step(0., old));
  c += mix(inTint, inTint2, step(.5, h)) * exp(-max(old, 0.) * 7.) * step(0., old) * step(k, 1.8) * .30 * step(.35, inHash(vec3(cell, 9.)));
  OUT.rgb = c;
}`;

class Emerge extends Press {
  constructor(canvas, film) {
    super(canvas); this.reel = film; this.what = new WeakMap(); this.backs = new WeakMap(); this.made = [];
    const g = this.g, way = film.way, n = way.length / 4; let a = 1e9, b = 1e9, c = -1e9, d = -1e9;
    for (let i = 0; i < n; i++) { a = Math.min(a, way[i * 4]); c = Math.max(c, way[i * 4]); b = Math.min(b, way[i * 4 + 1]); d = Math.max(d, way[i * 4 + 1]); }
    // Every spot near a road: how far round it is, and how far off the road's edge.
    const SIDE = 2048, near = 34, A = a, B = b, C = c, D = d; a -= 60; b -= 60; c += 60; d += 60; const sx = SIDE / (c - a), sz = SIDE / (d - b), px = new Float32Array(SIDE * SIDE * 2).fill(999), best = new Float32Array(SIDE * SIDE).fill(999);
    for (let i = 0; i < n; i++) { const [x, z, s, half] = way.slice(i * 4, i * 4 + 4), other = (i + 1 < n && Math.abs(way[i * 4 + 6] - s) < 3 ? i + 1 : i - 1) * 4, dir = other / 4 > i ? 1 : -1, dx = (way[other] - x) * dir, dz = (way[other + 1] - z) * dir, dl = Math.hypot(dx, dz) || 1, x0 = Math.floor((x - near - a) * sx), x1 = Math.ceil((x + near - a) * sx), z0 = Math.floor((z - near - b) * sz), z1 = Math.ceil((z + near - b) * sz);
      for (let v = z0; v <= z1; v++) for (let u = x0; u <= x1; u++) { const ex = (u + .5) / sx + a - x, ez = (v + .5) / sz + b - z, far = Math.hypot(ex, ez), e = Math.max(0, far - half), o = v * SIDE + u; if (far - half < best[o]) { best[o] = far - half; px[o * 2] = Math.max(0, s + (ex * dx + ez * dz) / dl); px[o * 2 + 1] = e; } } }
    this.way = g.createTexture(); g.bindTexture(g.TEXTURE_2D, this.way); g.texImage2D(g.TEXTURE_2D, 0, g.RG32F, SIDE, SIDE, 0, g.RG, g.FLOAT, px); for (const k of [g.TEXTURE_MIN_FILTER, g.TEXTURE_MAG_FILTER]) g.texParameteri(g.TEXTURE_2D, k, g.NEAREST); for (const k of [g.TEXTURE_WRAP_S, g.TEXTURE_WRAP_T]) g.texParameteri(g.TEXTURE_2D, k, g.CLAMP_TO_EDGE);
    this.box = [a, b, 1 / (c - a), 1 / (d - b)];
    // And everywhere: the soonest that something which goes along the road, and off it at a third of that, could be here.
    const WIDE = 384, more = 1300, wa = A - more, wb = B - more, wx = (C - A + 2 * more) / WIDE, wz = (D - B + 2 * more) / WIDE, reach = new Float32Array(WIDE * WIDE).fill(1e9);
    for (let i = 0; i < n; i += 4) { const x = way[i * 4], z = way[i * 4 + 1], s = way[i * 4 + 2]; for (let v = 0, o = 0; v < WIDE; v++) { const ez = (v + .5) * wz + wb - z; for (let u = 0; u < WIDE; u++, o++) { const ex = (u + .5) * wx + wa - x, e = s + 3 * Math.sqrt(ex * ex + ez * ez); if (e < reach[o]) reach[o] = e; } } }
    for (let o = 0; o < reach.length; o++) reach[o] = Math.min(reach[o], film.length + 1300); // the far hills come with the last of it
    this.near = g.createTexture(); g.bindTexture(g.TEXTURE_2D, this.near); g.texImage2D(g.TEXTURE_2D, 0, g.R32F, WIDE, WIDE, 0, g.RED, g.FLOAT, reach); for (const k of [g.TEXTURE_MIN_FILTER, g.TEXTURE_MAG_FILTER]) g.texParameteri(g.TEXTURE_2D, k, g.NEAREST); for (const k of [g.TEXTURE_WRAP_S, g.TEXTURE_WRAP_T]) g.texParameteri(g.TEXTURE_2D, k, g.CLAMP_TO_EDGE);
    this.wide = [wa, wb, 1 / (wx * WIDE), 1 / (wz * WIDE)];
  }
  compile(p) {
    if (!p.program && p.name !== 'ArenaPost' && p.name !== 'IntroPortal') { p.frag = p.frag.replace('void main()', 'void apexMain()').replace(/_entryPointOutput/g, 'OUT') + (p.name === 'ApexSky' ? SKY : SOLID); if (p.name !== 'ApexSky') p.vert = p.vert.replace('void main()', 'void apexMain()') + LIFT; }
    super.compile(p); if (!p.own) { p.own = {}; for (const k of ['inBack', 'inSize', 'inMode', 'inTrack', 'inWave', 'inCut', 'inBox', 'inEye', 'inStart', 'inTint', 'inTint2', 'inWay', 'inNear', 'inWide']) p.own[k] = this.g.getUniformLocation(p.program, k); } return p;
  }
  use(p, from, images) {
    super.use(p, from, images); if (p.name === 'ArenaPost' || p.name === 'IntroPortal') return;
    const g = this.g, o = p.own, f = this.now, r = this.reel, shade = !!(from[0] && from[0].unity_MatrixVP), all = from.find(s => s && s.unity_MatrixVP).unity_MatrixVP, at = from.find(s => s && s.unity_ObjectToWorld).unity_ObjectToWorld, thing = this.what.get(at) || { kind: 0 };
    let back = this.backs.get(all); if (!back) this.backs.set(all, back = new Float32Array(M.invert(all)));
    const glow = p.name === 'ApexGlow' || p.name === 'ApexFx' || p.name === 'ApexWeather', cut = thing.kind === 3 && f.cut.find(c => c[0] === thing.car), sky = p.name === 'ApexSky', tint = v => v.map(c => Math.pow(c, .4545) * 1.25);
    g.uniformMatrix4fv(o.inBack, false, back); g.uniform4f(o.inSize, shade ? SHADE : this.w, shade ? SHADE : this.h, 0, cut ? cut[4] : 0); g.uniform3fv(o.inEye, this.eye); g.uniform3fv(o.inStart, r.start); g.uniform4fv(o.inBox, this.box);
    g.uniform4f(o.inMode, thing.kind || 9, glow ? 1 : 0, shade || p.mode === 'ShadowCaster' ? 1 : 0, f.clock); g.uniform4f(o.inWave, f.wave, f.waveBefore, f.origin, 0); g.uniform4fv(o.inWide, this.wide);
    if (sky) g.uniform4f(o.inTrack, f.sky, r.low, f.t * 260 - 40, Math.exp(-f.t * .9) + f.flash); else g.uniform4f(o.inTrack, f.front, f.before, r.low, 0);
    if (!thing.kind) { g.uniform4f(o.inCut, 0, 0, 0, 0); g.uniform4f(o.inSize, this.w, this.h, 0, 99); }
    if (cut) g.uniform4f(o.inCut, cut[1], cut[2], cut[3], cut[5]);
    g.uniform3fv(o.inTint, tint(cut ? r.neon[thing.car] : r.left)); g.uniform3fv(o.inTint2, tint(r.right));
    const unit = p.samplers.length; g.activeTexture(g.TEXTURE0 + unit); g.bindTexture(g.TEXTURE_2D, this.way); g.uniform1i(o.inWay, unit); g.activeTexture(g.TEXTURE0 + unit + 1); g.bindTexture(g.TEXTURE_2D, this.near); g.uniform1i(o.inNear, unit + 1);
  }
  take(scene, i, bytes, shaders) {
    const shot = scene.shots[i], f = this.now = this.reel.frames[i]; this.eye = shot.eye;
    shot.things = shot.things.filter(t => !(/^(Crate|Light|Weather)$/.test(t.name) && f.sky < .8) && !(/^car/.test(t.name) && !f.cut.some(c => 'car' + c[0] === t.name.split(' ')[0] && t.middle[1] > -300)));
    for (const t of shot.things) { const car = /^car(\d)/.exec(t.name), kind = car && !/Trail/.test(t.name) ? 3 : /^(Road|Roadside|Glare|Pads|Beams)$/.test(t.name) ? 1 : /^(Particles|Air|Gate|Trail|Portal|Shockwave|car)/.test(t.name) ? 0 : 2; this.what.set(t.at, { kind, car: car && +car[1] }); }
    this.shoot(scene, shot, bytes, shaders, {});
    // Every picture names its own steps of the light, and in a long film the names of two would come out the same.
    for (const k in this.targets) { this.g.deleteTexture(this.targets[k].tex); this.g.deleteFramebuffer(this.targets[k].fb); } this.targets = {};
    // What only this picture needed.
    const later = new Set(); for (const s of scene.shots.slice(i + 1, i + 2)) for (const t of s.things) later.add(t.mesh);
    for (const k in this.uploaded) if (!later.has(k)) { const m = this.uploaded[k]; this.g.deleteBuffer(m.buffer); this.g.deleteBuffer(m.ib); for (const v in m.vaos) this.g.deleteVertexArray(m.vaos[v]); delete this.uploaded[k]; }
    for (const m of shot.materials) m.own = null;
  }
}

/** The game's countdown: see DrawCountdown and Pixel.Title. */
function letters(c, f, w, h) {
  const k = h / 1080; c.save(); c.scale(k, k); w /= k;
  const title = (text, y, size, face, drop) => { c.font = `${size}px Blocks`; c.textAlign = 'center'; c.textBaseline = 'middle'; const dot = size / 8, put = (x, dy, color) => { c.fillStyle = color; c.fillText(text, w / 2 + x, y + dy); }; for (let x = -1; x <= 1; x++) for (let dy = -1; dy <= 2; dy++) put(x * dot, dy * dot, '#0b0a24'); put(0, dot, drop); put(0, 0, face); };
  if (f.count > 0) { c.fillStyle = 'rgba(11,10,36,.3)'; c.fillRect(0, 0, w, 1080); const beat = f.count - Math.floor(f.count); title(String(Math.max(1, Math.ceil(f.count))), 540, 190 + 24 * Math.round(3 * beat * beat), '#ffd84a', '#e8542f'); title(film.title, 305, 64, '#fff', '#2b3fb8'); }
  c.restore();
}
