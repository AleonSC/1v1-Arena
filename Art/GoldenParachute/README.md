# Golden Parachute's models, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/GoldenParachute/`; Unity reads the files as set in `Assets/Editor/GoldenParachute/ChuteImport.cs`.

```
pip install bpy==5.3.1 numpy scipy pillow
```

| Changed | Run | Takes |
|---|---|---|
| The parachute, the plane, the field, the hay or anything that falls (`models.py`) | `python3 models.py` (`python3 models.py Goose Piano` = only those) | half a minute |
| The land below (`ground.py`) | `python3 ground.py` | a minute |
| The menu picture (`menu.py`) | `python3 menu.py` (`quick` = a rough one in `work/`), then `python3 ../Den/tv.py covers` | 1 minute |

- The balloon, the blimp, the cow, the plane and what stands in the field come from [Model-Storage](https://github.com/AleonSC/Model-Storage). Check it out to `~/Model-Storage`, or set `MODEL_STORAGE` to where it is. Only `models.py` needs it.
- `work/` (not in git) keeps what is half done. Set `CHUTE_WORK` to put it elsewhere.
- Every mesh is named `Part_Surface`. `base.py` and `ChuteLook.cs` hold the same surfaces.
- `Ground.jpg` is 2.4 km of farmland that fits onto itself on all sides (`TILE` in `Chute.cginc`). `Grass.jpg` is what you see of it from close by.
- The players are the living room's kids (`kids.py`). After changing their poses (`Core/Den/Sim/Stance.Fall.cs`), run `dotnet run --project ../../Tools/DropPoses` first.
