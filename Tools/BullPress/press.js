// Draws pictures of Tin Bull as it looks in the game, without Unity: its own rules, view, HUD and shaders, played by two bots.
//   node Tools/BullPress/press.js <folder> <width> <height> <who: 0, 1, or -1 watches> <seed> <skill> <moments...> --hud
// A moment is a time in seconds, the name of something that happens ("Miss", "Thrown+0.5", "Pace:2" the second time), a kind of call
// ("Tap", "Lean+0.8", "Both"; with My in front when it is yours, with Their when it isn't), or "over+4". "calls" shows all of them one
// after the other. "stage" is a scene that is put up for the menu's picture: see Art/TinBull/README.md. "sounds" writes them down instead,
// as .wav files. With PAD=1 in front, the hints are the gamepad's. Needs what draw.js of ApexPress says.
'use strict';
require('../ApexPress/draw.js').press(__dirname, 'BullPress', process.argv.slice(2), 45);
