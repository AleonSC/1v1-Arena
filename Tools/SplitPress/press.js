// Draws pictures of Split the Party as it looks in the game, without Unity: its own scenario, view, HUD and shaders, played with a mouse that isn't there.
//   node Tools/SplitPress/press.js <folder> <width> <height> <who: 0 plays, -1 watches> <seed> <moments...> --hud
// A moment is the name of something that happens (they are in Ev, in Sim/Things.cs), "picked", "mine" (your turn; "mineWizard" that of your wizard), "over"
// or a time in seconds. "Roll:3" is the third of them, "Roll+0.5" half a second after it. "mine:2:foe" points at the nearest foe then: foe, friend, loot,
// chest, barrel, far, or b3 for the third button. A number in front picks an action first: "mineWizard:1:2far" is a Fireball a long way off.
// In front: PARTY=rogue,wizard,cleric picks the party, ROOM=2 skips to a room (0 to 3), RIVAL=1 plays against somebody online instead of the bot, PAD=1
// has a gamepad in hand, WILD=1 clicks on anything, to find out whether that breaks something.
// Instead of moments: "online 0.3" plays host, joiner and somebody who watches over a line that loses 30 % of what is sent, and compares how it ends.
// "sounds" writes those down as .wav files.
// Needs what draw.js of ApexPress says, and Python with Pillow.
'use strict';
require('../ApexPress/draw.js').press(__dirname, 'SplitPress', process.argv.slice(2), 60);
