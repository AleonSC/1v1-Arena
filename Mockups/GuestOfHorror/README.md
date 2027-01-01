# Guest of Horror

A mockup for a new game, one against one, in the look of a horror game from 1996. One of you came for dinner and has to find three keys and get out. The other one is the house, and sets up the rooms while the guest walks through them. The game in Unity was made from it (`Assets/Scripts/Scenarios/Manor/`).

Open `index.html` in a browser to play either side against a bot, or to watch two bots on both screens at once.

| | |
|---|---|
| ![](pictures/guest-hall.jpg) | ![](pictures/house-same.jpg) |
| ![](pictures/guest-staff.jpg) | ![](pictures/house-ghost.jpg) |
| ![](pictures/guest-green.jpg) | ![](pictures/watch.jpg) |

**Asked for:** a horror game in PS1 style with locked cameras like Resident Evil 1. One player stops the other with monsters and traps, can go into any room and set it up during the match, and has limited spawns that recharge over time, so it's always a choice.

**Suggested, all open to change:**

- **The house can't place anything where the guest's camera is looking.** Behind the camera is fine, even in the same room. The red hatching on the floor shows what they see.
- **Two limits.** Everything is paid from one pool of dread that fills up slowly (10 at most), and each card then needs a while to come back.
- **The candles burn green while the house is in your room.** So the guest knows, but not where or what.
- **Every present looks the same.** Three hold keys, some have rounds or tonics, and the house can add its own, with teeth. Its lid twitches now and then. Shooting it is safe and costs a round.
- **New angle.** For a dread, the guest sees the room from the camera the house picks, for 7 seconds.
- **Doors take a second and a half**, with the old door animation. They ring a bell for the house, which is its chance to get something ready.
- **A safe room.** Nothing gets into the sewing room while its candle burns, and it burns for only 30 seconds in all.
- **Dread comes back faster with every key found.**
- **Swap sides after a round.**

| The guest | Keys |
|---|---|
| Walk and turn (T switches to direct controls) | W S and A D, or arrows |
| Run, turn around | Shift, Q |
| Open, take, pull free | E or Space |
| Aim, fire | F or right mouse, Space or click |
| Tonic, map | H, M |

| The house | Keys |
|---|---|
| Go to a room | Click it on the plan, or a door. Space follows the bell |
| Change angle | Q E or the wheel |
| Pick a card, place it | 1 to 8, click. Right click puts it back |

| Card | Dread | Back after | |
|---|---|---|---|
| Butler | 2 | 7 s | Slow, grabs |
| Hound | 3 | 12 s | Fast and frail, lunges |
| Cook | 7 | 45 s | Follows the guest through doors. There's only one |
| Snare | 2 | 9 s | Holds them in place |
| Gift | 2 | 15 s | A present that bites |
| Lock | 2 | 13 s | Bolts a door for 12 s |
| Lights out | 3 | 24 s | 16 s in that room |
| New angle | 1 | 9 s | They see your shot for 7 s |

## The look

- **Rooms are smooth, people aren't.** As on the disc, a room is a soft, finished picture per camera. Whoever moves in it has few corners, rough textures that swim and points that jump from pixel to pixel.
- **240 lines, 15 bit colour and the dither pattern that went with it.** Words and cards have 480 lines, as menus did.

## Files

`house.js` has the rooms, furniture, cameras and lamps. `sim.js` has the rules (all numbers at the top) and the two bots. `rooms.js` builds the rooms, `cast.js` the guest and the staff, `view.js` draws, `hud.js` has everything flat, `sound.js` makes the sounds and `main.js` has keys and menus.

`node check.js` makes sure that the cameras show the floor they're for and that everything can be reached, and lets bots play 60 matches (200 gives steadier numbers: the guest wins a bit under half of them). `node shot.js` takes the pictures again, `node shot.js <folder> cam-` one from every camera.

The fonts are Jersey 10 and Jacquard 24 (SIL Open Font License, in `fonts/`). `three.min.js` is three.js r160 (MIT licence).
