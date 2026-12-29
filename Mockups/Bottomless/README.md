# Bottomless: five looks for a falling game

A mockup for a new game: you both fall down a tube that never ends, and the walls in the way turn, slide and change shape. It gets faster and harder the deeper you are. Nothing of it is in Unity yet, and the name is only a working title.

Open `index.html` in a browser to play it in any of the five, against a simple bot, or see `pictures/`.

| | The tube | The walls in the way | The players (blue, red) |
|---|---|---|---|
| `1-opart` | Black and white patterns that change every 130 m | The same patterns; only the players have colour | Shop-window dummies in stripes and checks |
| `2-glass` | A cathedral tower of stained glass | Rose windows in red and gold | Glass angels |
| `3-throat` | You have been swallowed; it squeezes as it goes | Teeth, tonsils, membranes | Gummy bears |
| `4-rabbit` | A papered well with bookshelves, portraits and candles | Clock hands and wheels, playing cards, a floor with a keyhole | Alice and the White Rabbit |
| `5-shaft` | A concrete shaft with ladders and lamps | Fans, blast doors, striped steel | A diver with twin tanks, a welder |

Rules it plays by, all open to change: three hearts each, last one falling wins, you can bump each other, and whoever hits a wall leaves a hole in their own shape in it.

- `game.js` has the rules, `shapes.js` the walls, `looks.js` the five looks, `people.js` the players, `view.js` draws.
- `node shot.js pictures` takes the pictures again, `node shot.js people` the close-ups of the players. `node shot.js check` tests that the drawn walls match the rules and that every wall can be passed.
- `three.min.js` is three.js r160 (MIT licence).
