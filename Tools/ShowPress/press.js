// Pictures of Floor Model without Unity: the game's own night, view, models, shaders and film.
//   node press.js <name> <width> <height> <who looks: guard, hider, watch> <seed> <seconds of the night, opening:seconds, Creak:2 (0.05 s after the 2nd), or over:seconds> ...
//     [--out folder] [--hud] [--eye x,y,z --to x,y,z --fov 60]
// SHOW_MENU=1: what Art/FloorModel/menu.py needs instead. SHOW_KIND=0 to 4: what the player is. SHOW_END=Out, Fired, Caught: a night that ends like that. Needs what draw.js of ApexPress says.
'use strict';
// .NET can't read a PNG by itself
require('fs').mkdirSync(__dirname + '/out', { recursive: true });
require('child_process').execFileSync('python3', ['-c', `
from PIL import Image
open('out/grain.raw', 'wb').write(Image.open('../../Assets/Resources/FloorModel/Grain.png').convert('RGBA').transpose(Image.Transpose.FLIP_TOP_BOTTOM).tobytes())`], { cwd: __dirname });
require('../ApexPress/draw.js').press(__dirname, 'ShowPress', process.argv.slice(2), 150);
