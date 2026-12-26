# Pop 'Em's carnival

An old cartoon, made by script: no drawings, and no models from elsewhere.

```bash
pip install bpy          # Blender's Python, for its letters and for filling outlines
python3 fair.py          # Assets/Resources/Fair/Places.bytes and Toons.bytes
```

After a new menu picture (`python3 press.py menu`), run `python3 Art/Den/tv.py covers` for the one on the TV.

| File | What's in it |
|---|---|
| `fair.py` | The places: booth, street, roofs, flooded part, ski ball, wall of bears, hammer |
| `things.py` | What moves by itself or is there more than once: balloons, cups, clowns, words, tents |
| `toons.py` | The two players, the booth man and the crowd |
| `kit.py` | How shapes are put together, and the file they're written to |
| `press.py` | Looks at the game without Unity |

- **The places are in the game too:** `Assets/Scripts/Scenarios/Fair/Sim/Track.cs` says where you can stand and what a bullet meets. Move something in both.
- **Black and white:** a shape has a shade, not a color. Only what belongs to a player gets red or blue, and `FairPage.shader` adds it at the end.
- **The ink** goes wherever two shapes meet or one ends: every shape has a number, and `FairPage.shader` draws a line where the numbers differ. Put shapes that belong together in `with one():` and there's no line between them. `plain=True` leaves a shape out of it altogether.
- **Everybody's limbs** are bent in `FairToon.shader`, between the points that `FairPose.cs` works out. There are no animations. Faces are switched: all of them are in the model, and `Face` in `FairPose.cs` says which parts show.

## To look at it without Unity

```bash
python3 press.py 1 0 14 22 41
```

Two bots play a round, and `work/` gets a picture for each second you name: hard mode (0 or 1), whose eyes (0 red, 1 blue, -1 the shared booth), then the seconds. `HUD=1` adds the crosshairs and cards, `WIDE=.89` is half a split screen. It's the game's own rules, poses, cameras and shaders, so what you see is what Unity gets, except for the lettering, which is close.

It needs the .NET SDK (8), `pip install moderngl` and `apt install glslang-tools spirv-cross libegl1 libgl1-mesa-dri`.
