// Draws pictures of Short Circuit as it looks in the game, without Unity: its own rules, view, HUD and shaders, driven by two bots.
//   node Tools/RcPress/press.js <folder> <width> <height> <who: 0, 1, or -1 watches> <seed> <skill> <place: 0 rug, 1 backyard, 2 sidewalk> <moments...> --hud
// A moment is a time in seconds from the start of the match, the name of something that happens ("Bump", "Jump+0.2", "Lap:3" the third
// time), or "over+2". "stage" is the menu's picture: see Art/ShortCircuit/README.md. "sounds" writes them down instead, as
// .wav files.
// With PAD=1 in front, the hints are the gamepad's. CARS=20 gives Red the rally car and Blue the buggy.
// Needs what draw.js of ApexPress says, and Python with Pillow for the pictures of the places.
'use strict';
require('../ApexPress/draw.js').press(__dirname, 'RcPress', process.argv.slice(2), 36);
