// Draws pictures of Loose Ball as it looks in the game, without Unity: its own rules, view, HUD and shaders, played by two bots.
//   node Tools/GiantsPress/press.js <folder> <width> <height> <who: 0, 1, or -1 watches> <seed> <skill> <moments...> --hud
// A moment is a time in seconds, the name of something that happens ("MyKick+0.1", "Miss:3" the third time), or "End+2".
// "stage" is a scene that is put up for the menu's picture: see Art/LooseBall/README.md. "pose-run" shows four men doing one of run, wind, kick,
// hit, down, stand. "sounds" writes them down instead, as .wav files.
// With a skill below 0 the first one doesn't do a thing.
// With PAD=1 in front, the hints are the gamepad's.
// Needs what draw.js of ApexPress says.
'use strict';
require('../ApexPress/draw.js').press(__dirname, 'GiantsPress', process.argv.slice(2), 110);
