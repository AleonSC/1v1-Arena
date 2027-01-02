// Draws pictures of Moon Race as it looks in the game, without Unity: its own rules, view, HUD and shaders, played by two bots.
//   node Tools/LunarPress/press.js <folder> <width> <height> <who: 0, 1, or -1 watches> <seed> <skill> <moments...> --hud
// A moment is a time in seconds, the name of something that happens ("MyDown+1", "Dug:3" the third time), or "over+2".
// "stage" is a scene that is put up for the menu's picture: see Art/MoonRace/README.md. "sounds" writes them down instead, as .wav files.
// With a skill below 0 the first one doesn't do a thing: it crashes, and stands about.
// With PAD=1 in front, the hints are the gamepad's.
// Needs what draw.js of ApexPress says.
'use strict';
require('../ApexPress/draw.js').press(__dirname, 'LunarPress', process.argv.slice(2), 90);
