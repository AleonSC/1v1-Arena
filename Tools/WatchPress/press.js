// Pictures of You Watch It without Unity: the game's own rules, view, shader and words on the screen.
//   node press.js <name> <width> <height> <who looks: 0, 1, -1 somebody who only watches> <seed> <seconds, ready, Pin:2+0.4 (0.4 s after the 2nd), or over:seconds> ...
//     [--out folder] [--hud]
// Two bots play. WATCH_SCRIPT="down:0-3,up:3-9;up:0-2,down:2-20" says instead what player 1, and then player 2, do from when to when (up: looking up).
// WATCH_AT="place,after" puts it somewhere first. WATCH_LOOK="degrees right,up". Needs what draw.js of ApexPress says.
'use strict';
require('../ApexPress/draw.js').press(__dirname, 'WatchPress', process.argv.slice(2), 40);
