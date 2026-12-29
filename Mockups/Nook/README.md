# The game nook, bigger

Pictures to pick from: three nooks next to the one there is now. Nothing here is in the game yet.

| | What it is | What it takes |
|---|---|---|
| ![](pictures/room-wall.jpg) | **1. Game room:** 4.6 m wide, 2.6 m deep, two tables, shelves from wall to wall | bathroom 1 m further back; a second table needs seats and games of its own |
| ![](pictures/booth-wall.jpg) | **2. Booth:** 3.4 m wide, 3 m deep, padded benches, shelves down both sides | bathroom 1.4 m further back; sitting down on a bench instead of a stool |
| ![](pictures/club-wall.jpg) | **3. Clubhouse:** 4.6 m wide, 2.2 m deep, a step up, brick, posts, a rail and a neon sign | bathroom 0.6 m further back; a floor that's higher in there |
| ![](pictures/now-wall.jpg) | **Now:** 2.3 m wide, 1.7 m deep | |

`index.html` shows them all from three sides. `./run.sh` makes them again. `nooks.py` has the sizes, the furniture and the cameras; everything else is the game's own (`Art/Den`).

All three need `Floor.cs` changed (nook, hallway and bathroom, seats and the ways round them) and the room baked again. Whether anybody's arms or legs go through the new furniture hasn't been checked.
