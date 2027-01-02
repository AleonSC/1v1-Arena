# Air Hockey's models, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/AirHockey/`; Unity reads the files as set in `Assets/Editor/AirHockey/HockeyImport.cs`. They share `kit.py` and `bake.py` with `Art/Heist`.

```
pip install bpy==5.3.1 numpy scipy pillow xatlas
```

| Changed | Run | Takes |
|---|---|---|
| Something that moves: mallet, puck, coin, bumper... (`pieces.py`) | `python3 export.py` | seconds |
| A picture: signs, screens, carpet (`textures.py`, `covers/`) | `python3 textures.py` | seconds |
| The table, the room or its lamps (`table.py`, `room.py`) | the four steps below | a quarter of an hour on 4 cores |

```
python3 light.py build
python3 light.py table
python3 light.py room
python3 light.py pack
```

- `work/` (not in git) keeps `arcade.blend`, to open in Blender. Set `HOCKEY_WORK` to put it elsewhere.
- Every mesh is named `Part_Material`. `HockeyLook.cs` has the table of materials.
- The light is baked. `Light.png` is what's always on; `Strips.png` has the red end's lamps in red, the blue end's in green and the lamps over the table in blue, so the game can flash each by itself. `Around.png` is what everything shiny mirrors.
- The table's size is in `base.py`, `Rules.cs` and `Hockey.cginc`: change all three, and move the camera in `HockeyView.cs`. The puck's is in the first two.
- `python3 look.py out.png end` draws a quick preview (`end`, `side`, `table`, `room` or `props`).
