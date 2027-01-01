# Split the Party: a dungeon crawl for two, on a table

A mockup for a new game: two parties of three go through the same four rooms at the same time, turn by turn, and whoever carries the most loot out wins. It is in the game now (`Assets/Scripts/Scenarios/Split/`), and this is where it began. The name is only a working title.

Open `index.html` in a browser to play it, against a simple bot or two at one screen. Or see `pictures/`:

| | |
|---|---|
| ![](pictures/1-pick.jpg) | ![](pictures/2-your-turn.jpg) |
| ![](pictures/3-the-gap.jpg) | ![](pictures/4-fireball.jpg) |
| ![](pictures/5-six-chests.jpg) | ![](pictures/7-breath.jpg) |

**Asked for:** top-down, fantasy, turn-based, fighting and walking like Baldur's Gate 3, three heroes out of five, a series of rooms, most loot wins.

**From Baldur's Gate 3:** you walk freely, in metres, not on squares. Every turn has an action and a bonus action. Everything is a d20 against a number, and pointing at something shows the odds. Walk away from somebody and they get a swing at you. High ground, shoving, jumping, barrels, advantage, help for the fallen.

| | Action | Special | Bonus |
|---|---|---|---|
| **Hilda**, fighter | Greatsword | Big Swing: everyone around her | Second Wind |
| **Pim**, rogue | Daggers | Pickpocket: half of what a rival carries (as often as they like) | Slip Away |
| **Quill**, wizard | Fire Bolt | Fireball | Misty Step |
| **Odile**, cleric | Mace | Command: Drop! A rival puts everything down | Healing Word |
| **Fenn**, ranger | Longbow | Snare Shot | Fetch!: the ferret gets it |

**Suggested, all open to change:**
- **The look:** painted miniatures on a table, moved by a hand you don't see, with a real die that rolls across the room. Winnings pile up next to the board.
- **Both parties in one room.** You can fight each other, and monsters go for whoever carries the most.
- **Loot is safe once the room is over.** Whoever goes down drops half of theirs, and gets up again in the next room.
- **Three rounds a room**, four in the last. What's still lying there then stays there.
- **The rooms:** goblins in a cellar, a hole to push people into, six chests of which two bite, and a dragon that's asleep. Every time somebody takes something in there it's a little more likely to wake up.
- **45 seconds a turn** (`?clock=0` turns that off).

**Decided:** four rooms. A match should take 10 to 15 minutes, an estimate (7 to 9 of those are pieces moving), when most games here take 2 to 4.

Controls: click to walk, hit, open or help up. 1 to 6 for the rest, Esc or right click to think again, Space ends the turn, or hurries the others along. The wheel zooms, W A S D moves the picture, Q and E or a drag with the right button turn it.

- `rules.js` has the rules and all the numbers (at the top), `rooms.js` the rooms, drawn in letters, `bot.js` the monsters and the rival.
- `minis.py` sculpts the figures and the furniture into `models.js` (`python3 minis.py goblin` makes only that one again; it needs numpy, scikit-image and fast-simplification), `clay.py` is what it sculpts with, `paint.js` paints them.
- `board.js` builds the room, `view.js` plays back what happened, `main.js` is the page, `icons.js` and `sound.js` the rest.
- `node check.js` has two bots play 160 matches and checks the rules, `node play.js` clicks through the page like a player, `node shot.js` takes the pictures again.
- `three.min.js` is three.js r160 (MIT licence), the fonts are Grenze and Grenze Gotisch (SIL Open Font License, in `fonts/`).
