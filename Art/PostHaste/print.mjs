// Draws any moment of Post Haste without Unity, with the game's own shaders. Needs glslang and spirv-cross (apt install glslang-tools
// spirv-cross), the .NET SDK, and Playwright with its Chromium. menu.py runs it; for a look at the fight:
//   node print.mjs 720 hookl-right:0:1.778:52,57 bots:1:0.889:300     see Tools/PostsFrames. It leaves a PNG of each in work/
// Behind a "/" can stand what to draw only, out of men, posts, lake, sky, paint: menu:.../men,posts,paint. The rest is left white (white) or black (black).
import { createRequire } from 'module'; import fs from 'fs'; import path from 'path'; import { execFileSync } from 'child_process'; import { fileURLToPath } from 'url';
const { chromium } = createRequire(import.meta.url)('playwright');
const here = path.dirname(fileURLToPath(import.meta.url)), work = process.env.POSTS_WORK || path.join(here, 'work'), res = path.join(here, '../../Assets/Resources/PostHaste');
fs.mkdirSync(work, { recursive: true });

// Unity's shaders, as WebGL has them
const Stub = `
#define sampler2D Texture2D
#define sampler2D_float Texture2D
SamplerState smp;
#define tex2Dlod(t, v) t.SampleLevel(smp, (v).xy, (v).w)
#define UNITY_COLORSPACE_GAMMA 1
struct v2f_img { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
v2f_img vert_img(float4 at : POSITION, float2 uv : TEXCOORD0) { v2f_img o; o.pos = float4(at.xy, 0, 1); o.uv = uv; return o; }
`;
const run = (what, args) => { try { return execFileSync(what, args, { encoding: 'utf8', cwd: work }); } catch (e) { console.error(what, String(e.stdout || e.message).split('\n').filter(l => /error/i.test(l)).slice(0, 8).join('\n')); process.exit(1); } };
function shaders() {
  const out = {}, ink = fs.readFileSync(path.join(res, 'PostsInk.cginc'), 'utf8');
  for (const file of ['PostsBody', 'PostsPaint', 'PostsMarks']) {
    const text = fs.readFileSync(path.join(res, file + '.shader'), 'utf8'), shared = (text.match(/CGINCLUDE([\s\S]*?)ENDCG/) || ['', ''])[1];
    [...text.matchAll(/CGPROGRAM([\s\S]*?)ENDCG/g)].forEach(([, pass], i) => {
      let all = (shared + pass).replace('#include "UnityCG.cginc"', Stub).replace('#include "PostsInk.cginc"', ink);
      if (file === 'PostsPaint') { const was = all; all = all.replace('float3 sky = lerp(', 'float3 sky = _Blank.x > 0 ? _Blank.y : lerp(').replace('float4 _PostsMood;', 'float4 _Blank; float4 _PostsMood;'); if (was === all) throw 'PostsPaint.shader has changed: where is its sky?'; }
      fs.writeFileSync(path.join(work, 'pass.hlsl'), all.replace(/#pragma.*/g, ''));
      out[file + i] = ['vert', 'frag'].map(stage => {
        const entry = pass.match(stage === 'vert' ? /#pragma vertex (\w+)/ : /#pragma fragment (\w+)/)[1];
        run('glslangValidator', ['-D', '-V', '--aml', '--amb', '-S', stage, '-e', entry, '-o', 'pass.' + stage, 'pass.hlsl']);
        const names = [0, 1, 2, 3, 4, 5, 6, 7].flatMap(k => stage === 'vert' ? ['--rename-interface-variable', 'out', k, 'v' + k, '--rename-interface-variable', 'in', k, 'a' + k] : ['--rename-interface-variable', 'in', k, 'v' + k]);
        return run('spirv-cross', ['pass.' + stage, '--es', '--version', '300', '--entry', entry, ...names.map(String)]).replace(/precision mediump float;/g, 'precision highp float;').replace(/mediump |lowp /g, 'highp ');
      });
    });
  }
  return out;
}

const [high, ...asked] = process.argv.slice(2);
fs.writeFileSync(path.join(work, 'shaders.json'), JSON.stringify(shaders()));
run('dotnet', ['run', '-c', 'Release', '--project', path.join(here, '../../Tools/PostsFrames'), '--', ...asked.map(a => a.split('/')[0])]);
const frames = JSON.parse(fs.readFileSync(path.join(work, 'frames.json'), 'utf8')), only = asked.flatMap(a => a.split('/')[0].split(':')[3].split(',').map(() => a.split('/')[1]));
const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] }), page = await browser.newPage();
page.on('pageerror', e => { console.error(e); process.exit(1); }); page.on('console', m => { if (m.type() === 'error') console.error(m.text().slice(0, 1500)); });
await page.route('http://posts/**', r => { const name = new URL(r.request().url()).pathname.slice(1), f = name ? path.join(work, path.basename(name)) : path.join(here, 'print.html'); r.fulfill({ body: fs.readFileSync(f), contentType: name ? 'application/octet-stream' : 'text/html' }); });
await page.goto('http://posts/'); await page.waitForFunction('window.ready', null, { timeout: 60000 });
for (const [i, f] of frames.entries()) {
  const png = await page.evaluate(([f, h, only]) => print(f, h, only), [f, +high, only[i]]), name = f.name + (only[i] ? '-' + only[i].replace(/,/g, '-') : '') + '.png';
  fs.writeFileSync(path.join(work, name), Buffer.from(png.split(',')[1], 'base64')); console.log(name);
}
await browser.close();
