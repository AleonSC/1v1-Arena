// Draws what Frames.cs wrote down, in Chromium, with the game's own models, baked light and most of Hushed.cginc: node see.js [width] [height].
// Pictures go to Art/Hush/work/frames/0000.png and on. Not in it: blood, sparks, the HUD and PostFx.
// Tools/HushIntro uses it too: FRAMES and OUT say where to read and write, PART=1/4 draws every fourth picture from the second on,
// ONLY=3,40 just those. A frame may also say: near (nothing closer is drawn), cut (nothing of the station above this height),
// closer (that much less haze), calm (that much less of the rim light), matte (that much less shine on the station and on glass), both (both scarves), lamps (true: globes even above the cut),
// trains [[side, middle]] going by the platform and lit [middle, strength] for their windows' light, key [x, y, z, r, g, b] a
// light on the people; layers (the bodies of layer 1 in a picture of their own, .hero) and apart (the trains in one, .train).
const fs = require('fs'), path = require('path'), http = require('http'), { chromium } = require('playwright');
const root = path.join(__dirname, '..', '..'), work = path.join(root, 'Art', 'Hush', 'work', 'frames');
const OUT = process.env.OUT || work, [PART, PARTS] = (process.env.PART || '0/1').split('/').map(Number), ONLY = process.env.ONLY ? process.env.ONLY.split(',').map(Number) : null;
const W = +process.argv[2] || 960, H = +process.argv[3] || 540;

const common = `#version 300 es
precision highp float; precision highp int;
vec3 Pick(vec3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
uniform vec4 lamps[16]; uniform float power; uniform vec4 train;
vec4 Globes(vec3 p) { vec3 way = vec3(0, 0.02, 0); for (int i = 0; i < 16; i++) { vec3 to = lamps[i].xyz - p; float k = inversesqrt(dot(to, to) + 0.5); way += to * (k * k * k * k); } return vec4(normalize(way), 1); }`;
const vs = common + `
layout(location=0) in vec3 vertex; layout(location=1) in vec3 normal; layout(location=2) in vec4 uvs; layout(location=3) in vec4 col; layout(location=4) in vec4 ids; layout(location=5) in vec4 weights;
uniform mat4 view, model, bones[17]; uniform bool skinned, painted; uniform vec4 look; uniform vec3 tints[6]; uniform float player, mine, ride, both;
out vec3 world, nor, tint; out vec4 uv, color; out float skin, scarf;
void main() {
  mat4 m = skinned ? bones[int(ids.x)] * weights.x + bones[int(ids.y)] * weights.y + bones[int(ids.z)] * weights.z + bones[int(ids.w)] * weights.w : model;
  world = (m * vec4(vertex, 1)).xyz; nor = mat3(m) * normal; uv = uvs; color = vec4(Pick(col.rgb), col.a); skin = 0.; scarf = 0.; tint = vec3(1);
  if (look.z > 1.5) { int slot = clamp(int(painted ? uvs.z : uvs.x), 0, 5); if (slot > 0) tint = Pick(tints[slot]); if (!painted) color.rgb *= tint; skin = slot == 4 ? 1. : 0.; scarf = slot == 5 && player > 0.5 && (ride > 0.5 || both > 0.5 || abs(player - mine) < 0.5) ? 1. : 0.; }
  gl_Position = view * vec4(world, 1);
}`;
const cginc = fs.readFileSync(path.join(root, 'Assets/Resources/Hush/Hushed.cginc'), 'utf8');
// The one function people keep tuning is taken from the game itself.
const aboard = cginc.slice(cginc.indexOf('half3 Aboard('), cginc.indexOf('// The light on whoever and whatever moves.')).replace(/_HushMood\.z/g, 'power').replace(/half3|float3/g, 'vec3').replace(/half |float /g, 'float ');
// And the night over all of it.
const night = cginc.slice(cginc.indexOf('half Bright('), cginc.indexOf('// How much of it there is on the train')).replace(/half3|float3/g, 'vec3').replace(/half |float /g, 'float ');
const fsrc = common + `
#define saturate(x) clamp(x, 0., 1.)
#define lerp mix
#define TOP 6.
in vec3 world, nor, tint; in vec4 uv, color; in float skin, scarf; out vec4 o;
uniform vec4 look, tintGlow; uniform float still, ride; uniform vec3 eye, keyAt, keyColour; uniform float cutoff, closer, calm, matte; uniform bool glass, painted; uniform mat4 turned;
uniform sampler2D main_, bumps, light_, trainLight, air, around_, trainAround;
vec3 Read(sampler2D m, vec2 u) { vec3 c = texture(m, u).rgb; return c * c * TOP; }
vec3 Flash(vec3 p, vec3 n) { return vec3(0); }
vec3 Windows(vec3 p, vec3 n) { float i = saturate((p.x * train.x - 0.5) / 6.1), far = smoothstep(train.z + 2., train.z - 2., abs(p.z - train.y)); return vec3(0.75, 0.86, 1) * (0.62 * train.w * i * i * far * 0.75 * (0.45 + 0.55 * saturate(n.x * train.x * 0.8 + n.y * 0.4))); }
vec3 Station(vec3 baked, vec3 p, vec3 n) { return baked * (vec3(1.02, 1.1, 1.26) * 1.25) + Windows(p, n); }
${aboard}
vec3 LinearToGammaSpace(vec3 c) { return max(1.055 * pow(max(c, 0.), vec3(0.416666667)) - 0.055, 0.); }
vec3 GammaToLinearSpace(vec3 c) { return Pick(c); }
${night}
float Gloom() { return ride > 0.5 ? lerp(0.35, 1., saturate(power)) : 1.; }
vec3 AirLight(vec3 p, vec3 n, vec4 from) {
  if (ride > 0.5) return Aboard(p, n);
  vec3 c = Read(air, vec2(p.x / 20.8 + 0.5, p.z / 45. + 0.5)); float lamp = saturate(dot(n, from.xyz) * 0.72 + 0.28) / (from.y * 0.72 + 0.28);
  return Station(c * (0.5 + 0.85 * lamp) + c * vec3(0.2, 0.17, 0.12) * saturate(0.5 - n.y * 0.5), p, n);
}
vec3 Around(vec3 p, vec3 r, float lod, bool inside) {
  vec3 lo = inside ? vec3(-1.22, 0, -5.95) : vec3(-10.2, -1.1, -22.3), hi = inside ? vec3(1.22, 2.33, 5.95) : vec3(10.2, 3.9, 22.3), e = inside ? vec3(0, 1.5, 0) : vec3(4.6, 1.7, 0);
  p = clamp(p, lo + 0.02, hi - 0.02); vec3 d = mix(r, vec3(1e-4), lessThan(abs(r), vec3(1e-4))), t = max((lo - p) / d, (hi - p) / d);
  r = normalize(p + d * min(min(t.x, t.y), t.z) - e); vec2 u = vec2(atan(r.x, r.z) * 0.15915494 + 0.5, asin(clamp(r.y, -1., 1.)) * 0.31830989 + 0.5);
  vec3 c = inside ? textureLod(trainAround, u, lod).rgb : textureLod(around_, u, lod).rgb; return c * c * TOP * (inside ? power : 1.2);
}
vec3 Bumped(vec3 p, vec3 n, vec2 u) {
  vec3 b = texture(bumps, u).rgb * 2. - 1., dx = dFdx(p), dy = dFdy(p); vec2 ux = dFdx(u), uy = dFdy(u);
  vec3 a = cross(dy, n), c = cross(n, dx), t = a * ux.x + c * uy.x, s = a * ux.y + c * uy.y; float k = max(dot(t, t), dot(s, s));
  if (k < 1e-12) return n;
  k = inversesqrt(k) * (dot(dx, a) < 0. ? -1. : 1.); return normalize(t * k * b.x + s * k * b.y + n * b.z);
}
vec4 Out(vec3 c, float a) { c = min(c, 6.); return vec4(max(1.055 * pow(c, vec3(0.416666667)) - 0.055, 0.), a); }
void main() {
  if (cutoff > 0. && world.y > cutoff) discard;
  vec3 view = normalize(eye - world), n = normalize(nor);
  float far = max(distance(eye, world) - closer, 0.);
  if (glass) { if (dot(n, view) < 0.) n = -n; float edge = pow(1. - saturate(dot(n, view)), 4.); vec3 g = Around(world, reflect(-view, n), 1.2, ride > 0.5) * (0.10 + 0.6 * edge) * (1. - min(matte, 1.)) + vec3(0.004, 0.007, 0.008); o = Out(Night(g, Bright(g), far, Gloom(), 0.), 0.16 + 0.4 * edge); return; }
  if (look.w > 2.5) { o = Out(Night(color.rgb * 0.4, 0., far, Gloom(), 0.), 1.); return; } if (look.w > 1.5) { o = Out(color.rgb * (0.02 + 2.6 * power), 1.); return; } if (look.w > 0.5) { o = Out(color.rgb * 2.3, 1.); return; }
  vec3 plain = n; if (dot(plain, view) < -0.1) plain = -plain; float metal, smooth_; vec3 paint; bool body = look.z > 1.5, station = still > 0.5 && still < 1.5, carriage = still > 1.5; n = plain;
  vec3 worn = color.rgb;
  if (body) { metal = step(0.5, color.a); smooth_ = saturate((color.a - 0.51 * metal) / 0.48); paint = worn;
    if (painted) { vec4 t = texture(main_, uv.xy); worn *= mix(vec3(1), tint, t.a); paint = worn * Pick(t.rgb); n = Bumped(world, plain, uv.xy); } }
  else { vec4 t = texture(main_, uv.xy); paint = look.z > 0.5 ? Pick(t.rgb) : Pick(t.rgb) * 4.6 * color.rgb; metal = look.y; smooth_ = saturate(look.x * (look.z > 0.5 ? 1. : 0.55 + 0.9 * t.a)); }
  paint = min(paint, 0.95); vec3 spec = mix(vec3(0.04), paint, metal), diff = paint * (0.96 - 0.96 * metal);
  bool inside = carriage || ride > 0.5; vec4 from = inside ? vec4(normalize(vec3(-0.4 * world.x, 1.2, 0)), 1) : Globes(world); vec3 l;
  if (station) l = Station(Read(light_, uv.zw), world, n); else if (carriage) l = Read(trainLight, uv.zw) * (power + 0.015); else l = AirLight(world, n, from);
  vec3 bend = fwidth(plain); smooth_ *= saturate(1.1 - dot(bend, bend) * 1.6); float rough = 1. - smooth_, facing = saturate(dot(n, view)), bright = max(l.r, max(l.g, l.b));
  vec3 mirror = Around(world, reflect(-view, n), 0.6 + rough * 5.5, inside) * saturate(bright * 1.5 + 0.06) * (1. - matte * float(station)); mirror += l * 0.3 * metal * (0.6 + 0.4 * n.y);
  vec3 shine = mix(spec, vec3(saturate(smooth_ + metal)), pow(1. - facing, 5.)) / (1. + rough * rough * 3.), c = diff * l + mirror * shine;
  float s = saturate(dot(n, normalize(from.xyz + view))); c += spec * l * pow(s, 6. + 400. * smooth_ * smooth_ * smooth_) * (0.15 + 4. * smooth_ * smooth_) * saturate(dot(n, from.xyz) * 4.);
  if (body) { c += (paint * 0.7 + 0.03) * l * pow(1. - facing, 3.) * (1. - metal) * (0.8 - 0.4 * smooth_); c += paint * vec3(0.16, 0.05, 0.03) * l * skin; }
  float lit = Bright(l), how = Gloom();
  c = Night(c / (1. + max(c.r, max(c.g, c.b)) * 0.18), lit, far, how, body ? 1. : 0.);
  if (body) {
    vec3 seen = mat3(turned) * n;
    float edge = smoothstep(0.45, 0.95, 1. - facing) * saturate((seen.y - seen.x) * 1.4) * clamp(1.3 - far / 16., 0.2, 1.) * how * (1. - calm);
    c = GammaToLinearSpace(saturate(LinearToGammaSpace(c) + vec3(0.18, 0.35, 0.46) * edge));
    vec3 own = GammaToLinearSpace(LinearToGammaSpace(worn) * (0.55 + 0.45 * saturate(lit)));
    c = lerp(c, own * 1.2, scarf);
  }
  if (!station && !carriage) {
    // The extra light falls on people and on what they hold, which shows mostly by its shine.
    vec3 to = keyAt - world, k = normalize(to); float fall = 1. / (1. + dot(to, to) * 0.35);
    c += diff * keyColour * saturate(dot(n, k) * 0.8 + 0.2) * fall;
    if (!body) c += (spec * 0.6 + 0.02) * keyColour * fall * (saturate(dot(n, k)) + 3. * pow(saturate(dot(n, normalize(k + view))), 24.));
  }
  o = Out(c, 1.);
}`;

async function page_(vs, fs_, W, H) {
  const gl = document.querySelector('canvas').getContext('webgl2', { antialias: true, preserveDrawingBuffer: true }), get = async f => (await fetch(f)).json();
  const [table, rest, frames] = await Promise.all(['work/models.json', 'work/rest.json', 'work/frames.json'].map(get));
  const pr = gl.createProgram(); for (const [t, s] of [[gl.VERTEX_SHADER, vs], [gl.FRAGMENT_SHADER, fs_]]) { const h = gl.createShader(t); gl.shaderSource(h, s); gl.compileShader(h); if (!gl.getShaderParameter(h, gl.COMPILE_STATUS)) throw gl.getShaderInfoLog(h); gl.attachShader(pr, h); }
  gl.linkProgram(pr); if (!gl.getProgramParameter(pr, gl.LINK_STATUS)) throw gl.getProgramInfoLog(pr); gl.useProgram(pr); const U = n => gl.getUniformLocation(pr, n);
  let units = 0; const bound = {};
  async function texture(file, clamp) { if (file in bound) return bound[file]; const i = new Image(); i.src = 'res/' + file + '.png'; await i.decode(); const b = await createImageBitmap(i, { premultiplyAlpha: 'none', colorSpaceConversion: 'none', imageOrientation: 'flipY' }), u = units++; gl.activeTexture(gl.TEXTURE0 + u); gl.bindTexture(gl.TEXTURE_2D, gl.createTexture()); gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, b); gl.generateMipmap(gl.TEXTURE_2D); if (clamp) for (const k of [gl.TEXTURE_WRAP_S, gl.TEXTURE_WRAP_T]) gl.texParameteri(gl.TEXTURE_2D, k, gl.CLAMP_TO_EDGE); return bound[file] = u; }
  for (const [n, f] of [['light_', 'Light'], ['trainLight', 'TrainLight'], ['air', 'Air'], ['around_', 'Around'], ['trainAround', 'TrainAround']]) gl.uniform1i(U(n), await texture('Hush/' + f, true));
  // The same table as in HushLook.cs.
  const looks = { Wall: ['Hush/Tile', .72, 0], Floor: ['Hush/Tile', .74, 0], Dots: ['Hush/Dots', .35, 0], Steel: ['Heist/Metal', .55, .85], Metal: ['Heist/Metal', .68, .9], Concrete: ['Heist/Concrete', .2, 0], Plaster: ['Heist/Plaster', .18, 0], Wood: ['Heist/Wood', .55, 0], Leather: ['Heist/Leather', .45, 0], Fabric: ['Heist/Fabric', .08, 0], Paint: ['Heist/Smooth', .6, 0], Picture: ['Hush/Posters', .55, 0, 1], Suit: ['Heist/Smooth', .5, 0, 2], Glow: ['Heist/Smooth', .5, 0, 0, 1], Night: ['Heist/Smooth', 0, 0, 0, 3], Glass: ['Heist/Smooth', 0, 0] };
  // Everybody's own pictures, each pair bound to the two last places when its owner is drawn.
  const own = {};
  async function picture(file) { const i = new Image(); i.src = 'res/' + file + '.png'; try { await i.decode(); } catch { return null; } const b = await createImageBitmap(i, { premultiplyAlpha: 'none', colorSpaceConversion: 'none', imageOrientation: 'flipY' }), t = gl.createTexture(); gl.activeTexture(gl.TEXTURE31); gl.bindTexture(gl.TEXTURE_2D, t); gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, b); gl.generateMipmap(gl.TEXTURE_2D); for (const k of [gl.TEXTURE_WRAP_S, gl.TEXTURE_WRAP_T]) gl.texParameteri(gl.TEXTURE_2D, k, gl.CLAMP_TO_EDGE); return t; }
  for (const n of 'Agent Shadow Overcoat Lady Puffer Hoodie Trench Beret Suit Denim Police'.split(' ')) { const c = await picture('Hush/People/' + n); if (c) own[n] = [c, await picture('Hush/People/' + n + 'Bumps')]; }
  const meshes = {};
  for (const [name, parts] of Object.entries(table)) meshes[name] = await Promise.all(parts.map(async p => {
    const d = await (await fetch('work/' + p.file)).arrayBuffer(), a = gl.createVertexArray(); gl.bindVertexArray(a); gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ARRAY_BUFFER, d, gl.STATIC_DRAW);
    let at = 0; [3, 3, 4, 4, 4, 4].forEach((n, i) => { gl.enableVertexAttribArray(i); gl.vertexAttribPointer(i, n, gl.FLOAT, false, 88, at * 4); at += n; }); return { a, count: p.count, name: p.name, mat: p.name.slice(p.name.lastIndexOf('_') + 1) };
  }));
  for (const ms of Object.values(meshes)) for (const m of ms) await texture(looks[m.mat][0]);
  const M = (x, y, z, a, b, c, d, r) => { const m = [1 - 2 * (b * b + c * c), 2 * (a * b + c * d), 2 * (a * c - b * d), 0, 2 * (a * b - c * d), 1 - 2 * (a * a + c * c), 2 * (b * c + a * d), 0, 2 * (a * c + b * d), 2 * (b * c - a * d), 1 - 2 * (a * a + b * b), 0, x, y, z, 1]; if (r) for (let i = 0; i < 3; i++) m[12 + i] -= m[i] * r[0] + m[4 + i] * r[1] + m[8 + i] * r[2]; return m; };
  const hex = h => [0, 2, 4].map(i => parseInt(h.substr(i, 2), 16) / 255), white = Array(18).fill(1);
  function draw(name, model, { still = 0, train = false, bones = null, tints = white, glass = false, player = 0 } = {}) {
    gl.uniform1f(U('player'), player);
    gl.uniform1i(U('skinned'), bones ? 1 : 0); if (bones) gl.uniformMatrix4fv(U('bones'), false, bones); else gl.uniformMatrix4fv(U('model'), false, model); gl.uniform3fv(U('tints'), tints);
    for (const m of meshes[name]) { if ((m.mat === 'Glass') !== glass) continue; const k = looks[m.mat], mine_ = m.mat === 'Suit' && own[name];
      if (mine_) { gl.activeTexture(gl.TEXTURE30); gl.bindTexture(gl.TEXTURE_2D, mine_[0]); gl.activeTexture(gl.TEXTURE31); gl.bindTexture(gl.TEXTURE_2D, mine_[1]); gl.uniform1i(U('bumps'), 31); }
      gl.uniform1i(U('painted'), mine_ ? 1 : 0); gl.uniform1i(U('main_'), mine_ ? 30 : bound[k[0]]); gl.uniform4f(U('look'), k[1], k[2], k[3] || 0, k[4] === 1 && train ? 2 : k[4] || 0); gl.uniform1f(U('still'), m.name.startsWith('Out') ? 0 : still); gl.uniform1i(U('glass'), glass ? 1 : 0); gl.bindVertexArray(m.a); gl.drawArrays(gl.TRIANGLES, 0, m.count); }
  }
  const at = (x, y, z, sx = 1, sz = 1) => [sx, 0, 0, 0, 0, 1, 0, 0, 0, 0, sz, 0, x, y, z, 1];
  const L = []; for (const z of [-13.3, -7.9, -2.6, 2.6, 7.9, 13.3]) for (const s of [-1, 1]) L.push(s * 4.9, 2.85, z, 1); for (const z of [-18.6, -4.6, 4.6, 18.6]) L.push(0, 2.85, z, 1); gl.uniform4fv(U('lamps'), L);
  // One picture: 0 = the place and everyone in it; 1 = the players alone, with nothing behind them; 2 = the trains alone.
  function scene(f, pass) {
    gl.clearColor(.01, .01, .012, pass ? 0 : 1); gl.depthMask(true); gl.disable(gl.BLEND); gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
    const cut = v => gl.uniform1f(U('cutoff'), v);
    for (const glass of [false, true]) {
      if (glass) { gl.enable(gl.BLEND); gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_ALPHA); gl.depthMask(false); }
      if (f.ride) for (let c = -1; c < 2; c++) { draw('Car', at(0, 0, c * 12.2), { still: 2, train: true, glass }); draw('Strip', at(0, 0, c * 12.2), { train: true, glass }); for (const d of [-4, 0, 4]) for (const s of [-1, 1]) for (const w of [-1, 1]) draw('Leaf', at(s * 1.335, 0, c * 12.2 + d, s, -w), { glass }); if (!glass) draw('Tube', at(0, 0, c * 12 - (f.time * 17 % 12))); }
      else if (!pass) { cut(f.cut || 0); draw('Station', at(0, 0, 0), { still: 1, glass }); cut(f.lamps ? 0 : f.cut || 0); for (let i = 0; i < 16; i++) draw('Lamp', at(L[i * 4], L[i * 4 + 1], L[i * 4 + 2]), { glass }); cut(f.cut || 0); for (const s of [-1, 1]) draw('MachinesLit', at(0, 0, s * 8.16, -s, -s), { glass }); cut(0); }
      if (!f.ride && pass === (f.apart ? 2 : 0)) for (const [side, z] of f.trains || []) for (let c = 0; c < 4; c++) { const x = side * 8.04, cz = z + (c - 1.5) * 12.2; draw('Car', at(x, 0, cz), { still: 2, train: true, glass }); draw('Strip', at(x, 0, cz), { train: true, glass }); for (const d of [-4, 0, 4]) for (const s of [-1, 1]) for (const w of [-1, 1]) draw('Leaf', at(x + s * 1.335, 0, cz + d, s, -w), { glass }); }
      if (pass < 2) for (const b of f.bodies) if ((b.layer && f.layers ? 1 : 0) === pass) { if (b.bones) { const all = []; for (let i = 0; i < 17; i++) all.push(...M(...b.bones.slice(i * 7, i * 7 + 7), rest[b.model][i])); draw(b.model, null, { bones: all, tints: [1, 1, 1, ...b.tints.flatMap(hex)], glass, player: b.model === 'Agent' ? 1 : b.model === 'Shadow' ? 2 : 0 }); } else draw(b.model, M(...b.at), { glass }); }
    }
    const err = gl.getError(); if (err) throw 'gl ' + err;
    return document.querySelector('canvas').toDataURL('image/png').slice(22);
  }
  window.frame = n => {
    const f = frames[n], e = f.eye, v = M(0, 0, 0, e[3], e[4], e[5], e[6]), t = 1 / Math.tan(e[7] * Math.PI / 360), as = W / H, near = f.near || .06, far = 80, V = [], r = i => [v[i * 4], v[i * 4 + 1], v[i * 4 + 2]], dot = a => -(a[0] * e[0] + a[1] * e[1] + a[2] * e[2]), X = r(0), Y = r(1), Z = r(2);
    for (let i = 0; i < 3; i++) V.push(X[i] * t / as, Y[i] * t, Z[i] * (far + near) / (far - near), Z[i]); V.push(dot(X) * t / as, dot(Y) * t, dot(Z) * (far + near) / (far - near) - 2 * far * near / (far - near), dot(Z));
    gl.viewport(0, 0, W, H); gl.enable(gl.DEPTH_TEST);
    const key = f.key || [0, 0, 0, 0, 0, 0]; gl.uniform3f(U('keyAt'), key[0], key[1], key[2]); gl.uniform3f(U('keyColour'), key[3], key[4], key[5]); gl.uniform1f(U('closer'), f.closer || 0); gl.uniform1f(U('both'), f.both || 0); gl.uniform1f(U('calm'), f.calm || 0); gl.uniform1f(U('matte'), f.matte || 0);
    gl.uniformMatrix4fv(U('view'), false, V); gl.uniform3f(U('eye'), e[0], e[1], e[2]); gl.uniform1f(U('mine'), f.who + 1);
    gl.uniformMatrix4fv(U('turned'), false, [X[0], Y[0], Z[0], 0, X[1], Y[1], Z[1], 0, X[2], Y[2], Z[2], 0, 0, 0, 0, 1]); gl.uniform1f(U('ride'), f.ride ? 1 : 0); gl.uniform1f(U('power'), f.dark ? .05 : 1); gl.uniform4f(U('train'), f.train[0], f.lit ? f.lit[0] : 0, 24.4, f.lit ? f.lit[1] : 0);
    const all = { '': scene(f, 0) }; if (f.layers) all['.hero'] = scene(f, 1); if (f.apart && f.trains) all['.train'] = scene(f, 2);
    return all;
  };
  return frames.length;
}

(async () => {
  const server = http.createServer((q, a) => { const u = decodeURIComponent(q.url.split('?')[0]), f = u === '/work/frames.json' && process.env.FRAMES ? process.env.FRAMES : u.startsWith('/work/') ? path.join(work, u.slice(6)) : u.startsWith('/res/') ? path.join(root, 'Assets/Resources', u.slice(5)) : null; if (!f) { a.setHeader('content-type', 'text/html'); return a.end(`<canvas width=${W} height=${H}></canvas>`); } fs.readFile(f, (e, d) => { if (e) a.statusCode = 404; a.end(d); }); }).listen(0, '127.0.0.1');
  await new Promise(r => server.on('listening', r));
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'] }), page = await browser.newPage();
  page.on('pageerror', e => console.error(e)); page.on('console', m => m.type() === 'error' && console.error(m.text()));
  await page.goto(`http://127.0.0.1:${server.address().port}/`);
  try {
    const count = await page.evaluate(`(${page_})(${JSON.stringify(vs)}, ${JSON.stringify(fsrc)}, ${W}, ${H})`);
    fs.mkdirSync(OUT, { recursive: true });
    if (!process.env.OUT) for (const f of fs.readdirSync(work)) if (/^\d{4}\.png$/.test(f)) fs.unlinkSync(path.join(work, f));
    let made = 0;
    for (let i = 0; i < count; i++) {
      if (ONLY && !ONLY.includes(i) || i % PARTS !== PART) continue;
      for (const [end, data] of Object.entries(await page.evaluate(`frame(${i})`))) fs.writeFileSync(path.join(OUT, String(i).padStart(4, '0') + end + '.png'), Buffer.from(data, 'base64'));
      made++;
    }
    console.log(made + ' pictures in ' + path.relative(root, OUT));
  } finally { await browser.close(); server.close(); }
})().catch(e => { console.error(e); process.exit(1); });
