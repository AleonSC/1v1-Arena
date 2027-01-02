// Pictures of Dress Code without Unity: the game's own rules, bots, view, meshes and shaders.
//   node press.js <name> <width> <height> <who looks: 0, 1, -1 somebody who only watches> <seed> <seconds of the fight, robes, over, or
//     strip:heel:0.86:8 (8 pictures along a blow, from the side; +hurt-high adds what the other does), turn:30 (one of them close, from that side),
//     walk:5.2:0:0.8:8 (8 pictures of them walking so fast ahead, and aside), smooth or smooth:2 (no picture: how evenly every move goes, in numbers),
//     Hit:2 (0.05 s after the 2nd of an event), or Missed:1:0.3 (0.3 s after the 1st), or pose:cross:0.17 (both do that, so far)> ... [--out folder] [--hud] [--eye x,y,z --to x,y,z --fov 60]
// DRESS_ROBES=0,3 says what they wear. DRESS_PAD=1: hints for a controller. DRESS_MENU=1 without moments: what Art/DressCode/menu.py needs. Needs what draw.js of ApexPress says.
'use strict';
require('../ApexPress/draw.js').press(__dirname, 'DressPress', process.argv.slice(2), 9);
