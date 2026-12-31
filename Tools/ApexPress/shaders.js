// Turns the game's own shaders into what a browser understands: the pieces of each .shader file are cut out, glslang and SPIRV-Cross do the
// rest. What Unity would add is at the top. Needs glslangValidator and spirv-cross (apt install glslang-tools spirv-cross).
'use strict';
const fs = require('fs'), path = require('path'), { execFileSync } = require('child_process'), crypto = require('crypto');

const UNITY = `
#define UNITY_COLORSPACE_GAMMA
#define half float
#define half2 float2
#define half3 float3
#define half4 float4
#define tex2D(t, u) t.Sample(smp##t, u)
#define tex2Dlod(t, u) t.SampleLevel(smp##t, (u).xy, (u).w)
#define tex2Dgrad(t, u, x, y) t.SampleGrad(smp##t, u, x, y)
#define UNITY_DECLARE_DEPTH_TEXTURE(t) Texture2D t; SamplerState smp##t
#define SAMPLE_DEPTH_TEXTURE(t, u) t.SampleLevel(smp##t, u, 0.0).r
#define SAMPLE_DEPTH_TEXTURE_PROJ(t, u) t.SampleLevel(smp##t, (u).xy / (u).w, 0.0).r
#define UNITY_PROJ_COORD(a) a
#define UNITY_DECLARE_TEX3D(t) Texture3D t; SamplerState smp##t
#define UNITY_SAMPLE_TEX3D_LOD(t, u, l) t.SampleLevel(smp##t, u, l)
#define UNITY_INITIALIZE_OUTPUT(t, o) o = (t)0;
#define UNITY_DECLARE_SHADOWMAP(t) Texture2D t; SamplerComparisonState smp##t
#define UNITY_SAMPLE_SHADOW(t, c) t.SampleCmpLevelZero(smp##t, (c).xy, (c).z)
#define UNITY_MATRIX_VP unity_MatrixVP
#define UNITY_MATRIX_V unity_MatrixV
float4x4 unity_ObjectToWorld, unity_WorldToObject, unity_MatrixVP, unity_MatrixV;
float3 _WorldSpaceCameraPos;
float4 _ZBufferParams, _ScreenParams, _ProjectionParams, _Time, _WorldSpaceLightPos0;
struct appdata_base { float4 vertex : POSITION; float3 normal : NORMAL; float4 texcoord : TEXCOORD0; };
struct appdata_full { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 texcoord : TEXCOORD0; };
float3 LinearToGammaSpace(float3 c) { return max(1.055 * pow(max(c, 0.0), 0.416666667) - 0.055, 0.0); }
float3 UnityObjectToWorldNormal(float3 n) { return normalize(mul(n, (float3x3)unity_WorldToObject)); }
float4 UnityObjectToClipPos(float4 p) { return mul(unity_MatrixVP, mul(unity_ObjectToWorld, float4(p.xyz, 1.0))); }
float4 ComputeScreenPos(float4 p) { return float4(p.xy * 0.5 + p.w * 0.5, p.zw); }
float LinearEyeDepth(float z) { return 1.0 / (_ZBufferParams.z * z + _ZBufferParams.w); }
float Linear01Depth(float z) { return 1.0 / (_ZBufferParams.x * z + _ZBufferParams.y); }
struct v2f_img { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
v2f_img vert_img(float4 vertex : POSITION, float2 uv0 : TEXCOORD0) { v2f_img o; o.pos = float4(vertex.xy, 0.0, 1.0); o.uv = uv0; return o; }
#define V2F_SHADOW_CASTER float4 pos : SV_POSITION
#define TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) o.pos = UnityObjectToClipPos(v.vertex);
#define SHADOW_CASTER_FRAGMENT(i) return 0.0;
#define UNITY_VERTEX_INPUT_INSTANCE_ID
#define UNITY_SETUP_INSTANCE_ID(v)
#define UNITY_INSTANCING_BUFFER_START(b)
#define UNITY_INSTANCING_BUFFER_END(b)
#define UNITY_DEFINE_INSTANCED_PROP(t, n) t n;
#define UNITY_ACCESS_INSTANCED_PROP(b, n) n
float3 UnpackNormal(float4 c) { return c.xyz * 2.0 - 1.0; }
float3 GammaToLinearSpace(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
`;
const LIGHT = `
#ifndef PRESS_LIGHT
#define PRESS_LIGHT
Texture2D press_Shade; SamplerState smppress_Shade;
float4x4 press_ToShade; float4 press_ShadeSize; // one pixel, metres a pixel is wide, how far it goes, 1 / its depth
float PressShade(float3 p, float3 n)
{
    if (press_ShadeSize.x <= 0.0) return 1.0;
    float far = length(p - _WorldSpaceCameraPos);
    float3 q = mul(press_ToShade, float4(p + n * press_ShadeSize.y * 1.6, 1.0)).xyz * 0.5 + 0.5;
    q.z -= 0.35 * press_ShadeSize.w;
    float2 at = q.xy / press_ShadeSize.x - 0.5, f = frac(at);
    float sum = 0.0;
    for (int y = -1; y < 3; y++) for (int x = -1; x < 3; x++)
    {
        float wx = x == -1 ? 1.0 - f.x : x == 2 ? f.x : 1.0, wy = y == -1 ? 1.0 - f.y : y == 2 ? f.y : 1.0;
        sum += (press_Shade.SampleLevel(smppress_Shade, (floor(at) + float2(x, y) + 0.5) * press_ShadeSize.x, 0.0).r > q.z ? 1.0 : 0.0) * wx * wy;
    }
    return lerp(sum / 9.0, 1.0, smoothstep(0.85, 1.0, far / press_ShadeSize.z));
}
#define SHADOW_COORDS(n)
#define TRANSFER_SHADOW(o)
#define SHADOW_ATTENUATION(i) PressShade(i.world, normalize(i.normal))
#endif
`;

const root = process.env.APEX_SHADERS || path.join(__dirname, '../../Assets/Resources'), keep = path.join(__dirname, 'out/shaders');
let near = root; // files that are included stand next to the shader
const inlined = (text, seen) => text.replace(/^[ \t]*#include "([^"]+)".*$/mg, (_, f) => {
  if (f === 'UnityCG.cginc') { if (seen.has(f)) return ''; seen.add(f); return UNITY; }
  if (f === 'AutoLight.cginc' || f === 'Lighting.cginc') return LIGHT;
  return inlined(fs.readFileSync(path.join(near, f), 'utf8'), seen);
});
// Samplers the old way, all at the top so that nothing uses one before it is there.
const modern = text => text.replace(/\bsampler2D(?:_float)?\s+([\w\s,]+);/g, (_, all) => all.split(',').map(n => n.trim()).map(n => `Texture2D ${n}; SamplerState smp${n};`).join(' '));

function run(text, stage, entry, name, defines) {
  const key = crypto.createHash('sha1').update([text, stage, entry, defines].join('|')).digest('hex').slice(0, 16), made = path.join(keep, key), file = made + '-' + process.pid; // several presses may run at once
  if (fs.existsSync(made + '.glsl')) return fs.readFileSync(made + '.glsl', 'utf8');
  fs.mkdirSync(keep, { recursive: true });
  fs.writeFileSync(file + '.hlsl', text);
  try {
    execFileSync('glslangValidator', ['-D', '-V', '-S', stage, '-e', entry, '--auto-map-bindings', '--auto-map-locations', ...defines.map(d => '-D' + d + '=1'), '-o', file + '.spv', file + '.hlsl'], { stdio: 'pipe' });
    const names = []; for (let i = 0; i < 12; i++) names.push('--rename-interface-variable', stage === 'vert' ? 'out' : 'in', String(i), 'between' + i);
    if (stage === 'vert') for (let i = 0; i < 6; i++) names.push('--rename-interface-variable', 'in', String(i), 'corner' + i);
    const out = execFileSync('spirv-cross', ['--es', '--version', '300', ...names, file + '.spv'], { stdio: 'pipe' }).toString();
    const text3 = out.replace(/^(#version[^\n]*\n)/, '$1precision highp sampler3D;\nprecision highp sampler2DShadow;\n');
    fs.writeFileSync(file + '.glsl', text3); fs.renameSync(file + '.glsl', made + '.glsl'); for (const e of ['.hlsl', '.spv']) fs.rmSync(file + e, { force: true });
    return text3;
  } catch (e) {
    const log = ((e.stdout || '') + (e.stderr || '')).split('\n').filter(l => !/^\S*\.hlsl$/.test(l)).slice(0, 12).join('\n'), line = log.match(/:(\d+):/);
    throw new Error(`${name} (${stage}, ${defines}): ${log}\n${line ? text.split('\n').slice(line[1] - 3, +line[1] + 1).join('\n') : ''}`);
  }
}

/** All passes of one shader: { mode, cull, blend, write, unseen, stencil, queue, vert, frag, attributes }. */
function shader(file, defines) {
  near = path.dirname(path.join(root, file));
  const text = fs.readFileSync(path.join(root, file + '.shader'), 'utf8'), shared = (text.match(/CGINCLUDE([\s\S]*?)ENDCG/) || ['', ''])[1];
  const body = text.replace(/CGINCLUDE[\s\S]*?ENDCG/, ''), start = body.indexOf('SubShader');
  const queue = (() => { const q = body.match(/"Queue"\s*=\s*"(\w+)([+-]\d+)?"/); return q ? { Background: 1000, Geometry: 2000, AlphaTest: 2450, Transparent: 3000 }[q[1]] + Number(q[2] || 0) : 2000; })();
  const passes = []; let at = start;
  for (const m of body.matchAll(/CGPROGRAM([\s\S]*?)ENDCG/g)) {
    const before = body.slice(at, m.index), whole = body.slice(start, m.index), last = (what) => { const all = [...before.matchAll(what)]; const f = all.pop() || [...body.slice(start, body.indexOf('Pass', start)).matchAll(what)].pop(); return f && f.slice(1); };
    at = m.index + m[0].length;
    const entry = k => m[1].match(new RegExp('#pragma\\s+' + k + '\\s+(\\w+)'))[1];
    const wanted = [...m[1].matchAll(/#pragma multi_compile[^\n]*/g)].join(' ').split(/\s+/);
    let own = defines.filter(d => wanted.includes(d));
    const source = modern(inlined(shared + m[1], new Set())).replace(/#pragma[^\n]*/g, '');
    const mode = (last(/"LightMode"\s*=\s*"(\w+)"/g) || ['Always'])[0];
    if (mode === 'ShadowCaster' && !/clip|discard|Missing/.test(m[1])) own = own.filter(d => d === 'APEX_INTRO');
    const vert = run(source, 'vert', entry('vertex'), file, own), frag = run(source, 'frag', entry('fragment'), file, own);
    // Which of a mesh's numbers each corner takes, in the order they are asked for.
    const name = entry('vertex'), sign = source.match(new RegExp('\\b' + name + '\\s*\\(([^)]*)\\)'))[1], struct = sign.match(/^\s*(\w+)\s+\w+\s*(,\s*uint\s+\w+\s*:\s*SV_InstanceID\s*)?$/);
    const fields = struct ? [...source.matchAll(new RegExp('struct\\s+' + struct[1] + '\\s*\\{([\\s\\S]*?)\\}\\s*;', 'g'))].pop()[1] : sign;
    const attributes = [...fields.matchAll(/:\s*(POSITION|NORMAL|COLOR|TEXCOORD\d)/g)].map(a => a[1]);
    passes.push({ mode, cull: (last(/Cull\s+(\w+)/g) || ['Back'])[0], cullBy: (last(/Cull\s+\[(\w+)\]/g) || [null])[0], write: (last(/ZWrite\s+(\w+)/g) || ['On'])[0] === 'On', test: (last(/ZTest\s+(\w+)/g) || ['LEqual'])[0] !== 'Always', testBy: (last(/ZTest\s+\[(\w+)\]/g) || [null])[0], blend: last(/Blend\s+(\w+)\s+(\w+)(?:\s*,\s*(\w+)\s+(\w+))?/g) || null, blendBy: last(/Blend\s+\[(\w+)\]\s+\[(\w+)\]/g) || null, unseen: !!last(/ColorMask\s+(0)/g), stencil: (s => s && Object.fromEntries(s[0].trim().split(/\s+/).reduce((a, w, i) => (i % 2 ? a[a.length - 1].push(w) : a.push([w]), a), [])))(last(/Stencil\s*\{([^}]*)\}/g)), queue, vert, frag, attributes, name: file });
    void whole;
  }
  return passes;
}
module.exports = { shader };
if (require.main === module) for (const place of [[], ['APEX_HARBOUR'], ['APEX_PASS'], ['APEX_MESA'], ['APEX_ORBIT']].flatMap(p => [p, [...p, 'APEX_INTRO']]))
  for (const f of process.argv.slice(2).length ? process.argv.slice(2) : fs.readdirSync(root).filter(f => /^(Apex\w+|ArenaPost)\.shader$/.test(f)).map(f => f.replace('.shader', ''))) {
    if (f === 'ApexLand' && !/_(H|P|M|O)/.test(place[0])) continue;
    try { console.log(place.join('+') || 'city', f, shader(f, place).map(p => p.mode + ':' + p.attributes.length).join(' ')); } catch (e) { console.log(String(e.message).slice(0, 1500)); process.exitCode = 1; }
  }
