# Ripcord's models, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/Ripcord/`; Unity reads the files as set in `Assets/Editor/Ripcord/RipcordImport.cs`.

```
pip install bpy==5.3.1 numpy scipy pillow scikit-image
```

| Changed | Run | Takes |
|---|---|---|
| A blade's layer, ring or tip (`blades.py`) | `python3 export.py Phoenix Iron Cards` | seconds |
| The launcher, the cord or a charm (`launcher.py`) | `python3 export.py Launcher Cord Bell Cards` | seconds |
| The canyon or the volcano (`places.py`), or `Sim/Ground.cs` | `python3 export.py Canyon Volcano` | seconds |
| The words across the picture, the balloons and the signs of the shouts (`words.py`) | `python3 words.py` (`icons` = only the signs) | seconds |
| A beast, or how it moves (`beasts.py`) | `python3 export.py PhoenixSpirit Cards` | a minute |
| The menu picture (`menu.py`) | `python3 menu.py` (`try` = all in one, in `work/press/`), then `python3 ../Den/tv.py covers` | a minute |

- `Cards` paints the pictures on the cards anew, from the models.
- The beasts are sculpted here: `beasts.py` says what each one is, `flesh.py` has the tools (flesh, bones, feathers, fur, horns, scales).
- `python3 press.py read1+0.4 won1+2` draws moments of a match between two bots with the game's own rules, camera and shaders, and `python3 press.py list` tells what happens when. `SEED=5 PLACE=1` is another match, on the volcano; the rest is at the top of the file. No Unity needed, but the .NET SDK (8 or later), `apt install glslang-tools spirv-cross libegl1` and `pip install moderngl` are.
- `work/` (not in git) keeps what is half done. Set `RIPCORD_WORK` to put it elsewhere.
- Every mesh is named `Part_Surface`, and the game finds parts by that. `base.py` and `RipLook.cs` hold the same table of surfaces and beast colours.
- A vertex colour's alpha says how much of the player's colour it takes.
- `places.py` reads the bowl and its open edges out of `Sim/Ground.cs`. What is painted on them is in `RipPlace.shader`.
- `RipPage.shader` makes a drawing of the picture: ink, glow, what burns round a beast, speed lines, and the panel with whoever shouts. The alpha of the camera's picture tells it what is what; `Rip.cginc` has the list.
- A beast's movement is stored in its UVs, along with where it burns, and `RipBeast.shader` plays it. How it burns is in `Aura()` in `RipBeast.cs`.
- `python3 look.py out.png Phoenix+Iron+Flat Wyvern+Saw+Round` draws a quick preview.
