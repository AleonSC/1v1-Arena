# Dead Air's models, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/DeadAir/`; Unity reads the files as set in `Assets/Editor/DeadAir/DeadAirImport.cs`.

```
pip install bpy==5.3.1 numpy scipy pillow xatlas
```

| Changed | Run | Takes |
|---|---|---|
| A door, prop, character or hand (`props.py`, `crew.py`) | `python3 export.py Crt Boarder` (no names = all) | seconds |
| A texture (`textures.py`) | `python3 textures.py` | seconds |
| The menu picture (`menu.py`) | `python3 menu.py` (`quick` = a rough one in `work/`) | 4 minutes |
| The ship, its lamps or what stands in it (`ship.py`) | the steps below | 35 minutes on 4 cores |
| The deck plan (`Ship.cs`) | in Unity: **Tools → 1v1 Arena → Write Dead Air Layout For Blender**, then the steps | |

```
python3 light.py build
python3 light.py lamp
python3 light.py alarm
python3 light.py glow
python3 light.py pack
```

- `work/` (not in git) keeps `ship.blend`, to open in Blender. Set `DEADAIR_WORK` to put it elsewhere.
- Every mesh is named `Part_Material`, and the game finds parts by that. `base.py` and `DeadAirLook.cs` hold the same table of materials. Some textures, and the tools in `kit.py`, are Heist's.
- The light is baked: lamps, alarm and everything that glows go in the red, green and blue of `Light.png` (surfaces), `Air.png` (whatever moves) and `Rooms.png` (reflections), so the game can switch each one in each room by itself.
- `python3 look.py out.png Crt Hatch` and `python3 lookship.py out.png 0 0 1.6 90` draw quick previews.
