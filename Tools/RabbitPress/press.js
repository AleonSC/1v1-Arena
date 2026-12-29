// Pictures of Rabbit Hole without Unity: the game's own fall, view, meshes, shaders and post effects.
//   node press.js <name> <width> <height> <who looks: 0, 1, -1 somebody who only watches> <seed> <seconds of the fall, or over:seconds> ...
//     [--out folder] [--hud] [--eye x,y,z --to x,y,z --fov 60]
// RABBIT_FROM: how deep they start, for what is further down. Needs what draw.js of ApexPress says.
'use strict';
require('../ApexPress/draw.js').press(__dirname, 'RabbitPress', process.argv.slice(2), 26);
