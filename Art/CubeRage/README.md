# Cube Rage's models, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/CubeRage/`; Unity reads the files as set in `Assets/Editor/CubeRage/CubeRageImport.cs`.

```
pip install bpy==5.3.1 numpy scipy pillow xatlas
```

| Changed | Run | Takes |
|---|---|---|
| A cube's pieces or its core (`cube.py`) | `python3 cube.py` | seconds |
| The classroom (`room.py`) | `python3 room.py build`, then `bake`, then `pack` | 6 minutes, nearly all of it the light |
| The menu picture (`menu.py`) | `python3 menu.py` (`quick` = a rough one in `work/`), then `python3 ../Den/tv.py covers` | 1 minute |

- The classroom is made from one in [Model-Storage](https://github.com/AleonSC/Model-Storage). Check it out to `~/Model-Storage`, or set `MODEL_STORAGE` to where it is. Nothing else needs it.
- `work/` (not in git) keeps what is half done. Set `CUBERAGE_WORK` to put it elsewhere.
- Every mesh is named `Part_Surface`. `base.py` and `CubeLook.cs` hold the same surfaces and sticker colours, `base.py` and `Sim/Rules.cs` the same measures.
- The room's daylight is baked into `Light.png`. The sun in the game only throws the players' shadows, and comes from the same windows: `WINDOW` in `Cube.cginc`.
- A cube piece's vertex alpha says which of its stickers a spot belongs to: 0.25, 0.5 or 0.75 for the first, second or third. `CubeSolid.shader` colours them.
- To see the players in the room, write their poses down with `dotnet run --project ../../Tools/CubePoses`, then `python3 look.py fist,build 02` draws those moments: 0 and 1 are what each player sees, 2 is from the side. `-wide` makes them as large as a screen, for `Tools/CubeFrames`.
