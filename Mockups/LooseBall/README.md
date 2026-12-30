# Loose Ball: four looks for a game where you are the football

A mockup for a new game: you take turns being the ball, and ten footballers try to kick you. Whoever was kicked the fewest times at the end wins. Nothing of it is in Unity yet, and the name is only a working title.

Open `index.html` in a browser to play it in any of the four, against a simple bot, or see `pictures/`.

| | The pitch | The footballers | Between turns |
|---|---|---|---|
| `1-marker` | A coach's whiteboard, all in dry-erase marker, the score in tally marks | The Xs and Os of the tactics, with boots on | An eraser wipes the board |
| `2-knit` | A football scarf, every stitch knitted | Woolly men in hoops and halves | The next scene is knitted row by row, in the colour of whoever is the ball |
| `3-table` | Felt on a table, under a lamp | Painted plastic men on weighted bases that topple and right themselves | They drop onto the cloth |
| `4-giants` | A wet night, seen from ball height | Giants against the floodlights | They come down out of the dark |

Rules it plays by, all open to change: three turns each of 20 seconds, orange lines show a kick before it comes, a dash every second or so, more men chase as the turn goes on, and a draw goes to the longest time untouched.

- `game.js` has the rules, `marker.js`, `knit.js`, `table.js` and `giants.js` draw, `solid.js` is what the last two share.
- `node check.js` plays whole matches and checks the rules. `SEED=58 T=wind S=1.5 node shot.js` takes the pictures again.
- `three.min.js` is three.js r160 (MIT licence).
