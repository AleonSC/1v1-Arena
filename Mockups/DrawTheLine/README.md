# Draw the Line mockup

A playable sketch: both players look at the same sheet of paper. One runs to the folded corner, the other draws to stop it. After a minute they swap, and whoever got through more sheets wins. Open `index.html` in a browser, against a bot or with two at one machine (keyboard and mouse).

- `sim.js`: the rules and the bots, with no drawing. The numbers to tune are in `Rules`, the sheets are in `Sheets`.
- `index.html`: the picture, sound and controls.
- `test.js`: `node test.js` checks the rules and lets the bots play each other.

How it works:
- **The pencil**: a line is a wall, a closed loop is a hole (back to the start), a scribble is a tangle that slows you down. Each takes a moment before it counts, and smudges away later. The lead runs out and comes back.
- **The runner**: carries an eraser (hold Space) that rubs out pencil, but not what's printed. It wears down and slowly comes back. Touch the pencil while it draws and the lead snaps.
- **The same paper**: the runner sees where the pencil is going, so drawing right in front of them is a risk.
- Both get the same sheets in the same order.
