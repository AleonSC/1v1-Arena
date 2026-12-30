// Pictures of Double Time without Unity: the game's own match, view, meshes and shaders.
//   node press.js <name> <width> <height> <who looks: 0, 1, -1 somebody who only watches> <seed> <seconds of the match, ready, Zap:2 (just after the 2nd), or over:seconds> ...
//     [--out folder] [--hud] [--eye x,y,z --to x,y,z --fov 60]
// SKILL=0.3 is how well both of them play, and CLUMSY=0.4 how often whoever looks presses nothing. Needs what draw.js of ApexPress says, and
// Python with Pillow.
'use strict';
require('../ApexPress/draw.js').press(__dirname, 'SectorPress', process.argv.slice(2), 150);
