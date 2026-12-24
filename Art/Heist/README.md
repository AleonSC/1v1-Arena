# Heist's models, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/Heist/`; Unity reads the files as set in `Assets/Editor/Heist/HeistImport.cs`.

```
pip install bpy==5.3.1 numpy scipy pillow xatlas
```

| Changed | Run | Takes |
|---|---|---|
| A prop, character or hand (`props.py`, `people.py`) | `python3 export.py Star Thief` (no names = all) | seconds |
| A texture or painting (`textures.py`) | `python3 textures.py marble art` | seconds |
| The building, its lamps or what stands in it (`museum.py`) | the five steps below | half an hour on 4 cores |
| The floor plan (`Museum.cs`) | in Unity: **Tools → 1v1 Arena → Write Heist Layout For Blender**, then the five steps | |

```
python3 bake.py build
python3 bake.py moon      # these three can run side by side
python3 bake.py lamp
python3 bake.py alarm
python3 bake.py pack
```

- `work/` (not in git) keeps `museum.blend`, to open in Blender. Set `HEIST_WORK` to put it elsewhere.
- Every mesh is named `Part_Material`, and the game finds parts by that. `kit.py` and `HeistLook.cs` hold the same table of materials.
- The light is baked: moonlight, lamps and alarm go in the red, green and blue of `Light.png`, so the game can fade each one by itself.
- `python3 look.py out.png Star Crown` and `python3 lookmuseum.py out.png 0 1.7 -5 0 1.5 0` draw quick previews.
