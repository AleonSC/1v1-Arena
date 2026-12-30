// Pictures of Run It Back without Unity: the game's own match, view, meshes, shaders and tape.
//   node press.js <name> <width> <height> <who looks: 0 or 1> <seed> <what> ...   [--out folder]
// what: see Press.cs. Needs what draw.js of ApexPress says.
'use strict';
require('../ApexPress/draw.js').press(__dirname, 'TapesPress', process.argv.slice(2), 40);
