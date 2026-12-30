// Pictures of Spare Parts without Unity: the game's own fight, view, meshes, shaders and post effects. The drivers are only boxes.
//   node press.js <name> <width> <height> <who looks: 0, 1, -1 somebody who only watches> <robot> <robot> <seconds of the fight, build:row, set:seconds, blow:which, over:seconds> ...
//     [--out folder] [--hud] [--eye x,y,z --to x,y,z --fov 60]
// The robots are numbers of ready-made ones (Build.Presets). Needs what draw.js of ApexPress says.
'use strict';
require('../ApexPress/draw.js').press(__dirname, 'ScrapPress', process.argv.slice(2), 26);
