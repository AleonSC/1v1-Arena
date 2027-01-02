// Pictures of Guest of Horror without Unity: the game's own two visits, view, shaders, film and words on the screen.
//   node press.js <name> <width> <height> <whose picture: guest, house> <seed> <seconds of the first visit, Take:2+0.4 (0.4 s after the 2nd), After:0.5 (after the first visit) or Over:0.5> ...
//     [--out folder] [--hud]
// MANOR_CARD=Butler: the house holds that card, and can pay for it. MANOR_MAP=1: the guest holds the map. MANOR_DARK=1: no lights. MANOR_WATCH=1: what a spectator sees. MANOR_MENU=1: what Art/GuestOfHorror/menu.py needs instead. Needs what draw.js of ApexPress says.
'use strict';
require('../ApexPress/draw.js').press(__dirname, 'ManorPress', process.argv.slice(2), 40);
