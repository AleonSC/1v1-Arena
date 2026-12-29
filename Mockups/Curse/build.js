// Moves the game's own shader (Assets/Resources/CurseLit.cginc) over to WebGL: node build.js writes models/house.js.
const fs = require('fs'), path = require('path'), root = path.join(__dirname, '..', '..', 'Assets', 'Resources');
const read = f => fs.readFileSync(path.join(root, f), 'utf8').replace(/\r/g, '');
const glsl = s => s
  .replace(/^#.*$/gm, l => /define CURSE_(LAMPS|TALL)/.test(l) ? l : '')
  .replace(/\bfloat([234])\b/g, 'vec$1').replace(/\blerp\b/g, 'mix').replace(/\bfrac\b/g, 'fract').replace(/\bfmod\b/g, 'mod')
  .replace(/\bddx\b/g, 'dFdx').replace(/\bddy\b/g, 'dFdy').replace(/\batan2\b/g, 'atan')
  .replace(/tex2Dlod\((\w+), vec4\((.*?), 0\.0, 0\.0\)\)/g, 'textureLod($1, vec2($2), 0.0)')
  .replace(/^sampler2D (\w+);/gm, 'uniform sampler2D $1;').replace(/^(vec4 _\w+(\[\w+\])?;)/gm, 'uniform $1')
  .replace(/float\(k\)/g, 'float(k)');
const art = read('ArenaArt.cginc'), cut = (a, b) => art.slice(art.indexOf(a), art.indexOf(b));
let house = glsl(read('CurseLit.cginc'));
// The look comes in where it's decided what a surface is made of.
house = house.replace('textureLod(_CurseRay, vec2(turn, (float(c) + 0.5) / 2.0), 0.0)', 'texelFetch(_CurseRay, ivec2(int(turn * 1024.0) & 1023, c), 0)') // some samplers aren't exact enough for this one
  .replace('    CurseStuff(uv.z,', '    if (look == 1) HomeStuff(uv.z, uv.xy, uv.w, p, m, wrap); else CurseStuff(uv.z,')
  .replace('light, 0.60 + 0.40 * saturate(bright * 3.0))', 'light, look == 1 ? 1.0 : 0.60 + 0.40 * saturate(bright * 3.0))')
  .replace('/// The light one point sends to the eye.', '//HOME\n/// The light one point sends to the eye.');
const out = [
  '#define saturate(x) clamp(x, 0.0, 1.0)', 'uniform int look;',
  glsl(cut('float ArtHash(', '// ---------------------------------------------------------------- colour')),
  glsl(cut('float3 ArtLinear(', '/// Filmic curve')), glsl(cut('struct ArtMatter', '/// How far inside a building')),
  house,
].join('\n');
if (/tex2D|float3|half/.test(out.replace(/\/\/.*$/gm, ''))) throw new Error('Something was left behind');
fs.writeFileSync(path.join(__dirname, 'models', 'house.js'), '// Made by build.js from CurseLit.cginc. Not to be edited.\nconst HOUSE = ' + JSON.stringify(out).replace(/\\n/g, '\\n\\\n') + ';\n');
