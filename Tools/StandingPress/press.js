// Pictures of Last Two Standing without Unity: the game's own rules, bots, view, meshes and shaders.
//   node press.js <name> <width> <height> <who looks: 0, 1, -1 somebody who only watches> <seed> <seconds of the fight, kit, kit:12 (with that picked), over, or
//     Frag:2 (0.05 s after the 2nd of an event), Slide:1:0.3 (0.3 s after the 1st), or film:14.6 (that far into the intro; these come first)> ... [--out folder] [--hud] [--eye x,y,z --to x,y,z --fov 60]
// STANDING_KIT=0,0,0,6 gives both a main gun, a sidearm and two gadgets. STANDING_PAD=1: hints for a controller. STANDING_STILL=1: nobody does anything. STANDING_HEAR=1: which sounds the intro makes. STANDING_MENU=1, and x, z and degrees instead of the moments: what Art/LastTwoStanding/menu.py needs. Needs what draw.js of ApexPress says.
'use strict';
require('../ApexPress/draw.js').press(__dirname, 'StandingPress', process.argv.slice(2), 70);
