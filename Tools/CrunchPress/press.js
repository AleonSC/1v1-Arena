// Pictures of Big Crunch without Unity: the game's own galaxies, view, meshes, shaders and film.
//   node press.js <name> <width> <height> <who looks: 0, 1, -1 somebody who only watches> <seed> <seconds, Throw:2 or WhiteHole:1 (just after the 2nd throw, the 1st of that power), over:seconds> ..., or only: sounds, menu, still:fight, still:aim (just before that), still:god0, still:god1 (as in the mock-up)
//     [--out folder] [--hud]
// Needs what draw.js of ApexPress says.
'use strict';
require('../ApexPress/draw.js').press(__dirname, 'CrunchPress', process.argv.slice(2), 150);
