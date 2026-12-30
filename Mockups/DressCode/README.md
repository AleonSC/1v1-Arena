# Dress Code: a one-on-one fight with controls like Sifu

A playable mockup of a new game (working title). Digital mannequins in robes woven from light fight on a glass stage in a digital void. Open `index.html`, or see `pictures/`. Nothing of it is in Unity yet.

**Controls** (keyboard and mouse / PlayStation / Xbox; touch works too)

| | | |
|---|---|---|
| Light, heavy | left click, right click | □ △ / X Y |
| Parry (as it lands), block (hold) | Space | L1 / LB |
| Avoid: duck, weave, hop | hold Space, then S, A or D, W | L1 / LB + stick |
| Dodge, run (hold) | Shift | R2 / RT |
| Focus | hold F, then light or heavy | L2 / LT |
| Take down | X | △○ / YB |
| Palm strike, sweep | S W then light, heavy | ↓ ↑ then light, heavy |
| Charged backfist | hold right click | hold △ / Y |

**Rules**, all open to change

- Blocking fills your structure bar, parrying fills theirs. A full bar breaks: then comes the takedown.
- Duck or weave high and middle attacks, hop over low ones. Each one you slip empties your structure and fills focus; a last-moment one slows time. Avoids chain, so a whole string can be slipped.
- Put the rival down twice to win. Whoever goes down is rebuilt as "Build 2": hits harder, has less health, and the robe frays into pixels.
- Dodge drill: the rival only attacks, nothing hurts, and it counts how long you go untouched.
- The four robes (Tiger, Crane, Serpent, Dragon) differ in looks and stance only.

Left out from Sifu: throws, weapons, and picking things up.

**Files**: `rules.js` the fight and the bot, `poses.js` the key poses, `rig.js` skeleton, bodies and cloth, `looks.js` the robes, `world.js` the place, `view.js` camera, light trails and finish, `sound.js` sound. Everything is made in code; `three.min.js` is three.js r160 (MIT licence).

- `node check.js`: 400 bot matches (fair, over in time, every move used), and that a well-timed dodger is never hit.
- `node play.js`: presses the real keys in a browser and checks what each does.
- `node shot.js <folder> '<scene json>'`: pictures of one moment.
