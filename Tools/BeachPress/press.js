// Draws pictures of Wish You Were Here as it looks in the game, without Unity: its own rules, view, HUD and shaders, played by two bots.
//   node Tools/BeachPress/press.js <folder> <width> <height> <who: 0, 1, or -1 watches> <seed> <skill> <moments...> --hud
// A moment is a time in seconds, the name of something that happens ("Hit", "Seen+0.4", "Pour:3" the third time), or "over+2".
// "stage" is a scene that is put up for the menu's picture: see Art/WishYouWereHere/README.md. "sounds" writes them down instead, as .wav files.
// With PAD=1 in front, the hints are the gamepad's.
// Needs what draw.js of ApexPress says.
'use strict';
require('../ApexPress/draw.js').press(__dirname, 'BeachPress', process.argv.slice(2), 60);
