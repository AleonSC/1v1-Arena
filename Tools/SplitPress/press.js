// Draws pictures of Split the Party as it looks in the game, without Unity: its own rules, view, HUD and shaders, played by two bots.
//   node Tools/SplitPress/press.js <folder> <width> <height> <who: 0, 1, or -1 watches> <seed> <moments...> --hud
// A moment is the name of something that happens ("Blast", "Roll+0.5" half a second after it, "Turn:12" the twelfth), a time in seconds, "pick" (and
// "pick:3" with three heroes picked), "stage" (a scene for the menu's picture) or "over+2". See Press.cs for the others. "sounds" writes those down instead,
// as .wav files. PARTY=rogue,wizard,cleric in front picks the first party, ROOM=2 skips to a room, PAD=1 shows a gamepad's hints.
// Needs what draw.js of ApexPress says, and Python with Pillow.
'use strict';
require('../ApexPress/draw.js').press(__dirname, 'SplitPress', process.argv.slice(2), 60);
