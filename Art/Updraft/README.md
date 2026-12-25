# Updraft's models, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/Updraft/`; Unity reads the files as set in `Assets/Editor/Updraft/UpdraftImport.cs`.

```
pip install bpy==5.3.1 numpy
```

| Changed | Run | Takes |
|---|---|---|
| What stands on the balcony and the roofs (`export.py`) | `python3 export.py Tank Plant` (without names: all of them) | seconds |
| The menu picture (`menu.py`) | `python3 menu.py` (`quick` = a rough one in `work/`), then `python3 ../Den/tv.py covers` | 4 minutes |

- `export.py` makes everything from models in [Model-Storage](https://github.com/AleonSC/Model-Storage). Put it next to this project, or set `MODEL_STORAGE` to where it is. `menu.py` doesn't need it.
- `work/` (not in git) keeps what is half done. Set `UPDRAFT_WORK` to put it elsewhere.
- Each prop is one mesh without textures: its colours are in its corners, and the alpha says how shiny it is (1 glows by itself).
- The game copies the props into a few big meshes, dozens of each. So they have few triangles: `PROPS` in `export.py` says how many.
- The houses, streets, balcony, planes, sky and water have no files. `FoldCity.cs`, `FoldBalcony.cs` and `FoldPlane.cs` build them from the same numbers the game goes by, and the shaders in `Resources/Updraft/` draw their windows, bricks and waves.
