# Ripcord's models, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/Ripcord/`; Unity reads the files as set in `Assets/Editor/Ripcord/RipcordImport.cs`.

```
pip install bpy==5.3.1 numpy scipy pillow
```

| Changed | Run | Takes |
|---|---|---|
| A blade's layer, ring or tip (`blades.py`) | `python3 export.py Phoenix Iron Cards` | seconds |
| The launcher, the cord or a charm (`launcher.py`) | `python3 export.py Launcher Cord Bell Cards` | seconds |
| The dish, the hall or the crowd (`stage.py`) | `python3 export.py Dish Hall Crowd` | seconds |
| A beast, or how it moves (`beasts.py`) | `python3 export.py PhoenixSpirit Cards` | seconds |
| The menu picture (`menu.py`) | `python3 menu.py` (`quick` = a rough one in `work/`) | 2 minutes |

- `Cards` paints the pictures on the cards anew, from the models.
- The beasts are made from models in [Model-Storage](https://github.com/AleonSC/Model-Storage). Put it next to this project, or set `MODEL_STORAGE` to where it is. Nothing else needs it.
- `work/` (not in git) keeps what is half done. Set `RIPCORD_WORK` to put it elsewhere.
- Every mesh is named `Part_Surface`, and the game finds parts by that. `base.py` and `RipLook.cs` hold the same table of surfaces and beast colours.
- A vertex colour's alpha says how much of the player's colour it takes.
- The floor follows `Sim/Dish.cs`: `height()` in `stage.py` has to say the same. What is painted on it is in `RipBowl.shader`.
- A beast's movement is stored in its UVs, and `RipBeast.shader` plays it.
- `python3 look.py out.png Phoenix+Iron+Flat Wyvern+Saw+Round` draws a quick preview.
