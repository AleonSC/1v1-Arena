// Pictures of Small Wheels without Unity: the game's own race, view, meshes and shaders.
//   node press.js <name> <width> <height> <who looks: 0, 1, or -1 somebody who only watches> <seed> <seconds of the race, ready, Kick:2 (0.2 s after the 2nd), or over:seconds> ...
//     [--out folder] [--hud] [--eye x,y,z --to x,y,z --fov 60]
// Two bots ride. The sheet of paint is mixed by Rest.cs here and by a graphics card in the game (WheelsPaint.cs); everything else is the game's own. Needs what draw.js of ApexPress says, and Pillow for Python.
'use strict';
require('../ApexPress/draw.js').press(__dirname, 'WheelsPress', process.argv.slice(2), 110);
