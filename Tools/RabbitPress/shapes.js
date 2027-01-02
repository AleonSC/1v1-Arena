// Is what hurts in Rabbit Hole what can be seen? Compares the shapes in Sim/Wall.cs with the same ones in Resources/RabbitHole/Rabbit.cginc.
//   node shapes.js
// Needs what draw.js of ApexPress says.
'use strict';
const fs = require('fs'), os = require('os'), path = require('path'), { execFileSync } = require('child_process'), { chromium } = require('playwright');
(async () => {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'shapes-')), at = f => path.join(dir, f), wide = 256;
  execFileSync('dotnet', ['build', '-c', 'Release', '-v', 'q', '--nologo'], { cwd: __dirname, stdio: ['ignore', 'ignore', 'inherit'] });
  execFileSync('dotnet', [path.join(__dirname, 'bin/Release/net8.0/RabbitPress.dll'), 'shapes', at('shapes.json')]);
  const told = JSON.parse(fs.readFileSync(at('shapes.json'))), text = fs.readFileSync(path.join(__dirname, '../../Assets/Resources/RabbitHole/Rabbit.cginc'), 'utf8');
  const need = ['float Mod(', 'float2 Turn(', 'float Box('].map(f => text.split('\n').find(l => l.startsWith(f))), from = text.indexOf('float Shape('), shape = text.slice(from, text.indexOf('\n}', from) + 2);
  fs.writeFileSync(at('shape.frag'), `static const float TAU = 6.2831853;\nTexture2D<float4> ask;\n${need.join('\n')}\n${shape}
    float4 main(float4 pos : SV_Position) : SV_Target { int2 p = int2(pos.xy); float4 q = ask.Load(int3(p.x, p.y * 2, 0)), r = ask.Load(int3(p.x, p.y * 2 + 1, 0)); return Shape(q.x, q.yz, q.w, r.x, r.y, r.z); }`);
  execFileSync('glslangValidator', ['-D', '-V', '-S', 'frag', '-e', 'main', '-o', at('shape.spv'), at('shape.frag')]);
  const glsl = execFileSync('spirv-cross', [at('shape.spv'), '--es', '--version', '300']).toString();
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] }), page = await browser.newPage();
  const seen = await page.evaluate(([glsl, told, wide]) => {
    const g = document.createElement('canvas').getContext('webgl2'); g.getExtension('EXT_color_buffer_float');
    const p = g.createProgram(); for (const [k, s] of [[g.VERTEX_SHADER, '#version 300 es\nvoid main() { gl_Position = vec4(gl_VertexID == 1 ? 3. : -1., gl_VertexID == 2 ? 3. : -1., 0., 1.); }'], [g.FRAGMENT_SHADER, glsl]]) { const o = g.createShader(k); g.shaderSource(o, s); g.compileShader(o); if (!g.getShaderParameter(o, g.COMPILE_STATUS)) throw Error(g.getShaderInfoLog(o)); g.attachShader(p, o); }
    g.linkProgram(p); g.useProgram(p);
    const ask = new Float32Array(wide * wide * 8); for (let i = 0; i < wide * wide; i++) for (let k = 0; k < 8; k++) ask[((Math.floor(i / wide) * 2 + (k >> 2)) * wide + i % wide) * 4 + (k & 3)] = k < 7 ? told[i * 8 + k] : 0;
    const tex = (w, h, d) => { const t = g.createTexture(); g.bindTexture(g.TEXTURE_2D, t); g.texImage2D(g.TEXTURE_2D, 0, g.RGBA32F, w, h, 0, g.RGBA, g.FLOAT, d); g.texParameteri(g.TEXTURE_2D, g.TEXTURE_MIN_FILTER, g.NEAREST); g.texParameteri(g.TEXTURE_2D, g.TEXTURE_MAG_FILTER, g.NEAREST); return t; };
    const out = tex(wide, wide, null); tex(wide, wide * 2, ask);
    g.bindFramebuffer(g.FRAMEBUFFER, g.createFramebuffer()); g.framebufferTexture2D(g.FRAMEBUFFER, g.COLOR_ATTACHMENT0, g.TEXTURE_2D, out, 0); g.viewport(0, 0, wide, wide); g.drawArrays(g.TRIANGLES, 0, 3);
    const got = new Float32Array(wide * wide * 4); g.readPixels(0, 0, wide, wide, g.RGBA, g.FLOAT, got); return Array.from({ length: wide * wide }, (_, i) => got[i * 4]);
  }, [glsl, told, wide]);
  await browser.close();
  let bad = 0; ['Hand', 'Keyhole', 'Doors', 'Fan', 'Bars', 'Heart'].forEach((name, k) => {
    let most = 0; for (let i = k; i < seen.length; i += 6) most = Math.max(most, Math.abs(seen[i] - told[i * 8 + 7]) || 0);
    if (most > 0.02) bad++; console.log(name.padEnd(8), 'at most', most.toFixed(5), 'm apart');
  });
  process.exit(bad ? 1 : 0);
})().catch(e => { console.error(e); process.exit(1); });
