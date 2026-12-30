# A garage off the kitchen, with a pool table

Three garages to pick from. The door is in the kitchen's left wall, where the small table was; the table goes under the blackboard. All three are 5.1 m wide and 5.2 m deep, next to the driveway that `Outside.png` already has a car on.

| | What it is |
|---|---|
| ![](pictures/work-inside.jpg) | **1. Workshop:** workbench, tools, shelves, bikes, tube lights, green cloth |
| ![](pictures/band-inside.jpg) | **2. Band garage:** the big door half up on the evening street, drums, amp, couch, blue cloth |
| ![](pictures/hall-inside.jpg) | **3. Pool hall:** brick, dark green, checked floor, neon sign, stools, score board, red cloth |

`index.html` shows them from four sides, and **Play pool** plays eight ball on the table in 3D, against a bot or a friend at the same screen. Serve the folder to see it (`npx http-server`): opened as a file, the browser won't load the table's pictures.

- `garage.py` has the sizes, furniture, lights and cameras, `table.py` the table and its lamp. Everything else is the game's own (`Art/Den`). `./run.sh` makes all pictures again.
- `pool.js` is the pool itself, without anything to look at: rolling, spin, cushions, pockets, rules and the bot. `node test.js` checks it and plays forty games. `game.js` draws it.
- **Rules:** first ball down decides solids or stripes, then clear yours and the eight. Missing everything, hitting the wrong ball first or potting the cue ball is a foul: ball in hand. The eight too early loses.

What the one that's picked would need in the game: `Floor.cs` (the garage, its door, the moved table and fern, ways round the pool table, a light switch), the way outside for `Lookout.cs` and the camera, the room baked again, and `pool.js` in C# next to the nook's games, with the host working out every shot.
