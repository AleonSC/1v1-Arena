# Ripcord's models, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/Ripcord/`; Unity reads the files as set in `Assets/Editor/Ripcord/RipcordImport.cs`.

```
pip install bpy==5.3.1 numpy scipy pillow scikit-image
```

| Changed | Run | Takes |
|---|---|---|
| A blade's layer, ring or tip (`blades.py`) | `python3 export.py Phoenix Iron Cards` | seconds |
| The launcher, the cord or a charm (`launcher.py`) | `python3 export.py Launcher Cord Bell Cards` | seconds |
| The dish, the hall or the crowd (`stage.py`) | `python3 export.py Dish Hall Crowd` | seconds |
| A beast, or how it moves (`beasts.py`) | `python3 export.py PhoenixSpirit Cards` | a minute |
| The menu picture (`menu.py`) | `python3 menu.py` (`quick` = a rough one in `work/`, `1` = only the beasts), then `python3 ../Den/tv.py covers` | 2 minutes |

- `Cards` paints the pictures on the cards anew, from the models.
- The beasts are sculpted here: `beasts.py` says what each one is, `flesh.py` has the tools (flesh, bones, feathers, fur, horns, scales).
- `python3 see.py out.png Phoenix Stag` draws beasts with the game's own shaders, and `python3 see.py out.png fight Phoenix Mammoth` puts two in the dish. No Unity needed, but `apt install glslang-tools spirv-cross libegl1` and `pip install moderngl` are.
- `work/` (not in git) keeps what is half done. Set `RIPCORD_WORK` to put it elsewhere.
- Every mesh is named `Part_Surface`, and the game finds parts by that. `base.py` and `RipLook.cs` hold the same table of surfaces and beast colours.
- A vertex colour's alpha says how much of the player's colour it takes.
- The floor follows `Sim/Dish.cs`: `height()` in `stage.py` has to say the same. What is painted on it is in `RipBowl.shader`.
- A beast's movement is stored in its UVs, along with where it burns, and `RipBeast.shader` plays it. How it burns is in `Aura()` in `RipBeast.cs`.
- `python3 look.py out.png Phoenix+Iron+Flat Wyvern+Saw+Round` draws a quick preview.
