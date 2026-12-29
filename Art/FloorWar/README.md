# Floor War's models, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/FloorWar/`; Unity reads the files as set in `Assets/Editor/FloorWar/FloorWarImport.cs`.

```
pip install bpy==5.3.1 numpy scipy pillow
```

| Changed | Run | Takes |
|---|---|---|
| Soldiers (`men.py`), toys and props (`things.py`), Mom, her hands, the dog, the vacuum cleaner (`house.py`), the train, the sprinkler, sand walls (`gear.py`) | `python3 export.py` | seconds |
| The bedroom or the sandbox (`places.py`), or what stands where there (`Sim/Map.cs`, then `dotnet run --project ../../Tools/ToyPoses`) | `python3 places.py mat` for the play mat's picture, then `build`, `light` and `pack`, each with `Bedroom` or `Sandbox` | 3 minutes each |
| The sand's picture | `python3 gear.py sand` | seconds |
| The menu picture (`menu.py`) | `python3 menu.py` (`quick` = a rough one in `work/`), then `python3 ../Den/tv.py covers` | 3 minutes |

- The living room is the menu's: see [Art/Den](../Den). Whatever stands on the battlefield there is taken away by `ToyPlace.cs`. `base.py` here only adds the soldiers' plastic to it.
- Soldiers are modelled life-size, one mesh for each pose. `TALL` in `base.py` and `Size` in `ToyMen.cs` make toys of them.
- Every mesh is named `Part_Surface`. Whatever is white takes the player's colour where its vertex alpha is 1.
- `ingame.py` draws a map with the game's own shader, without Unity: `python3 ingame.py 1 15` is the bedroom after 15 seconds (0 the living room, 2 the sandbox; `peep` instead of the seconds: Mom at the door). It says at its top what it needs. Look at a map there after changing it.
- The other two rooms' light is baked into `...Light.png`; `...Air.png` is what falls on things that move. Their numbers for the shader are in `ToyPlace.cs`.
- What stands where is in `Sim/Map.cs`. `look.py` reads it from a battle that `dotnet run --project ../../Tools/ToyPoses` writes down (`-- 4 1` at the end: seed 4, map 1): `python3 look.py 60 view` draws second 60 of map 0 (`wide`, `low` and `close` are other places to look from).
- `work/` (not in git) keeps what is half done. Set `FLOORWAR_WORK` to put it elsewhere.
