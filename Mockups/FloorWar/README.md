# Floor War: four new maps

Pictures to pick from. **The bedroom and the sandbox were picked and are in the game now**, in place of the living room; see [Art/FloorWar](../../Art/FloorWar/README.md). The kitchen and the bathroom aren't.

![](pictures/0-plans.jpg)

Yellow: the three spots to hold.

| | What it is | What's new |
|---|---|---|
| `1-kitchen` | A midnight snack on the kitchen floor. Cereal boxes are the streets, egg boxes break | **Dad's slippers** cross the floor; a red mark shows where the next step lands |
| `2-bathroom` | A wide open floor with the tub at the end | **The tub runs over**: then only the mats, sponges, combs and toothbrushes stay dry |
| `3-bedroom` | A play mat with a railway round the middle, and the two boxes in opposite corners | **The toy train** runs over whoever is on the rails; soldiers can ride on it |
| `4-sandbox` | A sand castle with two gates and weak walls a bazooka breaks | **The sprinkler** sweeps over and washes soldiers away |

- They are as large as the living room, with the same rules: hold two of three spots, first to 75.
- 400 battles or more between the game's own bots on each, without what's new: no side wins more than about 55 of 100, much as in the living room (53). The two that were built are at 50 or 51 of 100 in the game, with everything in it.

```
pip install bpy==5.3.1 numpy scipy pillow     # and the .NET 8 SDK
./run.sh          # all of them, about a quarter of an hour; ./run.sh .5 for a quick look
```

`maps.py` has the four designs, `play.py` the battles (in the game's own `Sim`, as it was before), `rooms.py` the rooms, `shots.py` the camera, `sheet.py` the finished pictures.
