# A basement for storage

Under the garage, with its door in the kitchen's near wall, next to the height chart. **A mockup: none of it is in the game yet.**

| | |
|---|---|
| ![](pictures/cellar-room34.jpg) | Everything that's been bought and isn't in the bedroom, boxed up with its catalogue photo: on the shelves, and in piles around them |
| ![](pictures/cellar-room5.jpg) | The same with only 5 things. Each one has its own spot |
| ![](pictures/cellar-open.jpg) | The door, and the stairs down to the right |
| ![](pictures/cellar-plan.jpg) | The bedroom 1.07 m further back, its door across from the bathroom's, the hallway light 1.1 m further down |

`index.html` shows it from all sides, with 5, 16 and all 34 things. `./run.sh` makes the pictures. `basement.py` has the sizes, the places on the shelves and the cameras; everything else is the game's own (`Art/Den`).

What it would need: `Floor.cs` and `layout.json` changed (bedroom, hallway, the door, a floor that's lower), the room baked again, a box model for each thing in `Furniture.cs`, and "the attic" in `GameManager.DenBed.cs` turned into the basement.
