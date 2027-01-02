// Draws pictures of Shotgun as it looks in the game, without Unity: its own rules, view, HUD and shaders, played by two bots.
//   node Tools/DibsPress/press.js <folder> <width> <height> <who: 0, 1, or -1 watches> <seed> <skill> <moments...> --hud
// A moment is a time in seconds, the name of something that happens ("Hurt", "Bolt+0.1", "Use:3" the third time), or "over+2".
// "stage" is a scene that is put up for the menu's picture: see Art/Shotgun/README.md. "sounds" writes them down instead, as .wav files.
// GIVE=Bread,Balloons,Melon,Umbrella in front: that is what both have in their bags on the way to the car.
// With PAD=1 in front, the hints are the gamepad's.
// Needs what draw.js of ApexPress says.
'use strict';
require('../ApexPress/draw.js').press(__dirname, 'DibsPress', process.argv.slice(2), 46);
