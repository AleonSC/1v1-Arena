# Run It Back mockup

A playable sketch of a one-on-one parkour game, filmed on a 1996 camcorder: one records a run, the other has to copy it. HORSE, with wall runs. Open `index.html` in a browser (it loads three.js and fonts from the web), against a bot.

1. **Film:** your rival records a run and you hold the camera. Keep them between the corners.
2. **Copy:** do the same run. Every move is graded on place and time. Under 60% gets you a letter.
3. **Record:** 14 seconds, three moves or more, and you have to land them all. Then your rival copies it.
4. **V, H, S:** whoever spells it has lost.

The ghost fades as the tape wears out, a step every round:

| Tape | What you see while you copy |
|---|---|
| New | The ghost, its trail of tape, and a sticker at every move |
| Worn | Only stickers, and only for moves you filmed. The rest say "? ? ?" |
| Wrecked | Nothing. You go from memory |

On the menu you can start with any of the three, or warm up alone.

| | Keyboard, mouse | Gamepad |
|---|---|---|
| Run, look | WASD, mouse (or arrow keys) | Sticks |
| Jump (hold at a wall: run along or up it; again: kick off) | Space | A |
| Slide; roll as you land | Shift or C | B |
| Flip (back, side: hold that way) | F or left click | X |
| Skip a move while copying | R | Y |
| Stop the tape | Enter | Start |

Vaults happen by jumping at low things. Land a big drop without a roll, or a flip too early, and you fall.

- `sim.js`: the rules, the yard, moving, recording, grading and the bot, with no drawing. The numbers to tune are in `Rules`, the bot's runs in `Lines`.
- `figure.js`: the two kids and how they move. `yard.js`: the schoolyard. `vhs.js`: fisheye and tape noise. `show.js`: ghost, stickers and cameras. `sound.js`: all sounds. `main.js`: turns, controls, lettering.
- `test.js`: `node test.js` checks the rules and that every one of the bot's runs can be copied.
- `shot.js`: takes the pictures in `pictures`.
