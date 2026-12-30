# An attic over the garage, with a trophy room

A hatch in the garage's ceiling with a cord on it. Pull it and the stairs unfold; climb up and there are nine trophies, for matches won **online**. Wins against bots don't count.

| | |
|---|---|
| ![](pictures/garage.jpg) | ![](pictures/stairs.jpg) |
| ![](pictures/attic.jpg) | ![](pictures/trophy.jpg) |

| Wins online | Trophy | Wins online | Trophy |
|---|---|---|---|
| 1 | Beginner's Luck: a soup can with spoons for handles | 75 | Loudest Winner: a boombox |
| 5 | High Five: a golden hand | 100 | The Big One: the 1V1 cup |
| 10 | Juice Box Hero: a juice box | 150 | Heavy Is the Head: a crown under glass |
| 25 | Sore Thumbs: a golden controller | 250 | You, in Gold: the player, life-size |
| 50 | Winged Kick: a sneaker with wings | | |

- **Not won yet:** under a dust sheet, with the number of wins it takes on a tag.
- **Just won:** the hatch rattles and glows. The sheet comes off when the player gets up there.
- **Displaying them:** click a trophy, then **Move it**, then another spot. The two change places; the stage in the middle makes a small one bigger.

`index.html` is the garage and the attic to walk about in. The strip under it wins matches to try things out. Serve the folder to see it (`npx http-server`): opened as a file, the browser won't load the rooms.

- `rules.js` counts and places, `node test.js` checks it. `attic.js` draws and walks.
- `attic.py` has the attic, the hatch and the lights, `trophies.py` the trophies, `paint.py` what the page needs from them. `./run.sh` makes all of it again. Everything else is the game's own (`Art/Den`).

It has been built into the game since: `Art/Den/attic.py`, `Assets/Scripts/Core/Den/DenAttic.cs` and `Assets/Scripts/Core/GameManager.DenAttic.cs`. There the HUD says how many wins a trophy takes, instead of tags on the sheets.
