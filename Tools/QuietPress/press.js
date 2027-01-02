// Pictures of Quiet Please without Unity: the game's own night, view, shaders, film and words on the screen.
//   node press.js <name> <width> <height> <who looks: 0, 1, -1 somebody who only watches> <seed> <seconds of the night, ready, Took:2+0.4 (0.4 s after the 2nd), or over:seconds> ...
//     [--out folder] [--hud] [--eye x,y,z --to x,y,z --fov 60]
// QUIET_AIM=1: whoever looks holds a throw. QUIET_MENU=1: what Art/QuietPlease/menu.py needs instead. Needs what draw.js of ApexPress says.
'use strict';
require('../ApexPress/draw.js').press(__dirname, 'QuietPress', process.argv.slice(2), 40);
