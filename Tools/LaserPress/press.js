// Pictures of Laser Tag without Unity: the game's own match, view, meshes, shaders and picture tube.
//   node press.js <name> <width> <height> <who looks: 0 or 1> <seed> <what> ...   [--out folder]
// what: seconds of the match, or tag, shot, out, chip, tower, low, near, over: the first time that is to be seen; around; close: somebody
// near by, standing; menu: the three pictures of Art/LaserTag/menu.py; sounds: writes them down instead, as .wav files. Needs what draw.js of ApexPress says.
'use strict';
require('../ApexPress/draw.js').press(__dirname, 'LaserPress', process.argv.slice(2), 26);
