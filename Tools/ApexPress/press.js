// Pictures of Apex Rush without Unity: the game's own race, view, meshes, materials, shaders and post effects.
//   node press.js <circuit 0-4> <width> <height> <who looks: 0, 1, -1 both> <seconds or lane:metres> ... [--out folder] [--hud] [--eye x,y,z --to x,y,z --fov 60]
// Needs dotnet 8, Playwright with Chromium, glslangValidator and spirv-cross (apt install glslang-tools spirv-cross).
'use strict';
require('./draw.js').press(__dirname, 'ApexPress', process.argv.slice(2));
