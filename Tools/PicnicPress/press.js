// Draws pictures of No Picnic as it looks in the game, without Unity: its own scenario, view, HUD and shaders. Two bots play.
//   node Tools/PicnicPress/press.js <folder> <width> <height> <who: 0 plays, -1 watches> <seed> <moments...> --hud
// A moment is a time in seconds. "60:held" clicks a tower then, "60:build2" is about to build the third thing, "60:card9" has the cursor on a card.
// In front: PAD=1 has a gamepad in hand, SKILL=0.5 is how good the rival is.
// Instead of moments: "online 0.3" plays host, joiner and somebody who watches over a line that loses 30 % of what is sent, and compares how it ends.
// "menu" draws what Art/NoPicnic/menu.py makes the picture in the menu of.
// "sounds" writes those down as .wav files.
// Needs what draw.js of ApexPress says, and Python with Pillow.
'use strict';
require('../ApexPress/draw.js').press(__dirname, 'PicnicPress', process.argv.slice(2), 90);
