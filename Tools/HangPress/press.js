// Pictures of Hang Time without Unity: the game's own chase, view, meshes, shaders and film.
//   node press.js <name> <width> <height> <who looks: 0, 1, -1 somebody who only watches> <seed> <seconds of the chase, ready, Hit:2 (0.05 s after the 2nd), or over:seconds> ...
//     [--out folder] [--hud] [--eye x,y,z --to x,y,z --fov 60]
// HANG_MENU=1: what Art/HangTime/menu.py needs instead. Needs what draw.js of ApexPress says.
'use strict';
require('../ApexPress/draw.js').press(__dirname, 'HangPress', process.argv.slice(2), 150);
