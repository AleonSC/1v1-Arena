// Works out the clouds of Half Light: Assets/Resources/HalfLight/Clouds.bytes, six sheets of chance on one plate of 854 x 571 bytes.
//   node Tools/HalfPress/clouds.js [another file]
// The sky of Art/HalfLight/source gets its chance from a sine that every graphics driver works out in its own way: with another one there would be other
// clouds. So they are read once from the mock-up's own shader, and the game looks them up. Needs what draw.js of ApexPress says.
'use strict';
const { chromium } = require('playwright'), fs = require('fs'), path = require('path');
const WIDE = 854, HIGH = 571, PLACES = { 22: [824, 283], 38: [786, 283], 73: [713, 283], 142: [571, 283], 283: [571, 0], 571: [0, 0] };
(async () => {
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--ignore-gpu-blocklist', '--allow-file-access-from-files'] }), page = await browser.newPage();
  await page.goto('file://' + path.resolve(__dirname, '../../Art/HalfLight/source/index.html'));
  await page.waitForFunction(() => window.mock);
  const sheets = await page.evaluate(() => {
    const gl = new THREE.WebGLRenderer(), out = [], lo = [-4.2, -7.2], hi = [12.2, 9.2]; // as much of the first sheet as the sky ever shows
    for (let k = 0; k < 6; k++) {
      const x = Math.floor(lo[0]) - 1, y = Math.floor(lo[1]) - 1, n = Math.ceil(hi[0]) - x + 3;
      const film = new THREE.WebGLRenderTarget(n, n, { type: THREE.FloatType, minFilter: THREE.NearestFilter, magFilter: THREE.NearestFilter });
      const quad = new THREE.Mesh(new THREE.PlaneGeometry(2, 2), new THREE.ShaderMaterial({
        depthTest: false, uniforms: { at: { value: new THREE.Vector2(x, y) } }, vertexShader: 'void main(){gl_Position=vec4(position.xy,0.,1.);}',
        fragmentShader: 'precision highp float;uniform vec2 at;float h2(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.545);}void main(){gl_FragColor=vec4(h2(floor(gl_FragCoord.xy)+at),0.,0.,1.);}' }));
      quad.frustumCulled = false;
      const scene = new THREE.Scene(); scene.add(quad); gl.setRenderTarget(film); gl.render(scene, new THREE.Camera());
      const read = new Float32Array(n * n * 4), bytes = []; gl.readRenderTargetPixels(film, 0, 0, n, n, read);
      for (let i = 0; i < n * n; i++) bytes.push(Math.round(read[i * 4] * 255));
      out.push({ x, y, n, bytes });
      for (const i of [0, 1]) { lo[i] = lo[i] * 2.03 + 17.1; hi[i] = hi[i] * 2.03 + 17.1; }
    }
    return out;
  });
  await browser.close();
  const plate = Buffer.alloc(WIDE * HIGH);
  for (const s of sheets) {
    const [x, y] = PLACES[s.n];
    for (let row = 0; row < s.n; row++) Buffer.from(s.bytes.slice(row * s.n, (row + 1) * s.n)).copy(plate, (y + row) * WIDE + x);
    console.log(`${s.n} x ${s.n} from ${s.x}, ${s.y} at ${x}, ${y}`);
  }
  fs.writeFileSync(process.argv[2] || path.resolve(__dirname, '../../Assets/Resources/HalfLight/Clouds.bytes'), plate);
})();
