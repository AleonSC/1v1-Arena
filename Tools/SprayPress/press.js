// Pictures of Spray Rush without Unity: the game's own maps, bots, meshes, light, shaders and post effects.
//   node press.js <site: Rooftops, Yard, Docks, Funfair or Factory> <width> <height> <seconds of two bots painting first> <x,y,z,yaw,pitch[,seconds to go on for[,fov]]> ... [--out folder]
// Needs dotnet 8, Playwright with Chromium, glslangValidator and spirv-cross (apt install glslang-tools spirv-cross).
'use strict';
require('../ApexPress/draw.js').press(__dirname, 'SprayPress', process.argv.slice(2), 60);
