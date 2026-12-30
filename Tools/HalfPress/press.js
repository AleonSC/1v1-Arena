// Pictures of Half Light without Unity: the game's own race, view, meshes, shaders and film.
//   node press.js <name> <width> <height> <who looks: 0, 1, -1 somebody who only watches> <seed> <seconds of the race, Smash:2 (just after the 2nd), over:seconds> ..., or only: sounds, menu
//     [--out folder] [--hud]
//   node match.js   are they still the pictures of the mock-up? See there.
// Needs what draw.js of ApexPress says.
'use strict';
require('../ApexPress/draw.js').press(__dirname, 'HalfPress', process.argv.slice(2), 150);
