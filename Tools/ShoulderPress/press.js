// Pictures of Hard Shoulder without Unity: the game's own match, view, models, shaders, mirrors and film.
//   node press.js <name> <width> <height> <who looks: driver, killer, or -1 somebody who only watches> <seed> <sun or rain>
//     <seconds of the match, ready, or Shot:3 (0.05 s after the 3rd)> ...
//     [--out folder] [--hud] [--eye x,y,z --to x,y,z --fov 60]
// Bots play. HARD_LOOK=yaw,pitch: where whoever looks does so at the moment of the picture. HARD_SET=...: see Press.cs.
// Needs what draw.js of ApexPress says.
'use strict';
require('../ApexPress/draw.js').press(__dirname, 'ShoulderPress', process.argv.slice(2), 90);
