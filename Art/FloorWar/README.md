# Floor War's models, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/FloorWar/`; Unity reads the files as set in `Assets/Editor/FloorWar/FloorWarImport.cs`.

```
pip install bpy==5.3.1 numpy scipy pillow
```

| Changed | Run | Takes |
|---|---|---|
| Soldiers (`men.py`), toys and props (`things.py`), Mom, her hands, the dog, the vacuum cleaner (`house.py`) | `python3 export.py` | seconds |
| The menu picture (`menu.py`) | `python3 menu.py` (`quick` = a rough one in `work/`), then `python3 ../Den/tv.py covers` | 3 minutes |

- The room itself is the menu's: see [Art/Den](../Den). `base.py` here only adds the soldiers' plastic to it.
- Soldiers are modelled life-size, one mesh for each pose. `TALL` in `base.py` and `Size` in `ToyMen.cs` make toys of them.
- Every mesh is named `Part_Surface`. Whatever is white takes the player's colour where its vertex alpha is 1.
- What stands where is in `Sim/Field.cs`. `look.py` reads it from a battle that `dotnet run --project ../../Tools/ToyPoses` writes down: `python3 look.py 60 view` draws second 60 (`wide`, `low` and `close` are other places to look from).
- `work/` (not in git) keeps what is half done. Set `FLOORWAR_WORK` to put it elsewhere.
