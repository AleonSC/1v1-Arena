# The living room, rearranged

Pictures to pick from: three layouts next to how the room is now. Nothing here is in the game yet.

| | What it is | What it takes |
|---|---|---|
| ![](pictures/media-game.jpg) | **1. TV wall:** shelves on both sides of the TV, framed posters, two armchairs, a table behind the couch | new models, the room baked again |
| ![](pictures/lounge-game.jpg) | **2. L-shape:** a second couch under the window, a coffee table, the bookshelf turned to make a hall by the front door | the same |
| ![](pictures/hearth-game.jpg) | **3. Fireplace:** in the middle of the wall, with the TV in the corner and two couches that see both | the same, and the TV, seats and cords moved in `Floor.cs` |
| ![](pictures/now-game.jpg) | **Now** | |

`index.html` shows them all from four sides. `./run.sh` makes them again.

- `layouts.py`: what stands where, in the floor plan's numbers. `pieces.py`: the furniture that the room hasn't got yet. `shots.py`: cameras and light.
- `reach.py` checks that a guest still gets from the front door to the hallway, nook, kitchen, arcade, bar and TV.
- Everything else is the game's own (`Art/Den`). The coat rack and globe are from the packs of AleonSC/Model-Storage.
- Whether anybody's cord or legs go through the new furniture hasn't been checked.
