# Moonshadow: four new villages

The pictures the four were picked from. **All of them are in the game now** (`Sim/VillageLake.cs` and so on, `Art/Moonshadow/places.py`), a little changed where people have to get through. **In all of them the two start hidden from each other.** So do they in the first village since then.

![](pictures/0-plans.jpg)

Lines: from each player towards the other. X: what is in the way.

| | What it is | Between them at the start | What's new to do |
|---|---|---|---|
| `1-lake` | Houses on posts in a lake, a great gate in the open water | A boathouse each | Boats, posts and zigzag planks to cross by; wade in the dark |
| `2-gorge` | Two halves of a village with a gorge between | The inn, the dojo | Four ways over: rope bridge (seen by all), covered bridge (hidden), a log, down past the mill |
| `3-temple` | A walled court in the snow, with a pagoda | Two walls with shut gates | Galleries along the court to creep through, five roofs to climb |
| `4-town` | Shop against shop on a festival night | A row of shops | Back lanes in the dark, a bright street, lantern ropes and roofs to run over |

- They are as large as the first village (56 x 44 m), and as fair: what one side has, the other has too.
- Checked by `shots.py`: from the eyes and from the camera of each, nothing of the other can be seen when a round starts.
- The lanterns' shader has room for 16 rooms and 25 lamps, and the town needs all of them.

```
pip install bpy==5.3.1 numpy scipy pillow
./run.sh          # all of them, some minutes; ./run.sh .5 for a quick look
```

`villages.py` has the four designs, `parts.py` what they are put together from (the game's own houses and props, and the new ones), `shots.py` the camera and the check, `sheet.py` the finished pictures.
