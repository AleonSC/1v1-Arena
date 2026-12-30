# The garage's table flips over to the next game

One table, as many games as you like. It hangs between two feet, and whatever is on its underside is always the next game. Nobody explains it.

| | |
|---|---|
| ![](pictures/stand.jpg) | ![](pictures/flip.jpg) |
| ![](pictures/hockey.jpg) | ![](pictures/foosball.jpg) |

- **Flip:** tap for the next game. Hold to go through all of them, and let go on the one you want.
- **Your game stays:** balls, puck and score are as you left them when you flip back. While pool balls roll, it won't flip.
- **More games** come in a tiny box that drops into the table.

Pool and air hockey can be played here, both against a bot. Foosball, table tennis and shuffleboard are only there to look at.

`index.html` needs to be served to work (`npx http-server`).

- `tables.py` makes the stand and the five tops, and paints them with the band garage's own light (`../Garage/garage.py`). `./run.sh` makes everything in `play/` again.
- `flip.js` is the garage, the table and how it turns. `eightball.js` and `airhockey.js` draw the two games, `hockey.js` is air hockey without anything to look at. Pool itself is `../Garage/pool.js`.
- `node test.js` checks air hockey: bounces, goals, corners, and eighty matches of the bot against itself.

What the game would need: this stand and tops in place of the pool table's legs (`Art/Den/pooltable.py`), the garage baked again, `hockey.js` in C# next to `Pool.cs`, and the flip itself. Online, both have to agree to a flip, and air hockey needs a quicker line than pool: each side moves its own mallet, the host moves the puck.
