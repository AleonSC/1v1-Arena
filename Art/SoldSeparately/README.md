# Sold Separately's yard, blaster and picture

Python makes them in Blender and writes straight into `Assets/Resources/SoldSeparately/`; Unity reads the files as set in `Assets/Editor/SoldSeparately/FoamImport.cs`. The writing of the models is shared with `Art/Heist` (`kit.py`).

```
pip install bpy==5.1.0 numpy
```

| Changed | Run | Takes |
|---|---|---|
| The yard, the blaster, a dart, the mats, or the toys on their pole (`models.py`) | `python3 models.py` (`Blaster` for only that one, `-q` without pictures of it) | half a minute |
| How they stand in the menu's picture | `dotnet run` in `Tools/FoamPoses`, then the next one | seconds |
| The menu's picture (`menu.py`) | `python3 menu.py` (`quick` for a small one in `work/`) | a few minutes on 4 cores |

After a new menu picture, run `python3 Art/Den/tv.py covers` for the one on the TV.

- `work/` (not in git) keeps what's in between.
- **Names count:** a part is called `Which_Material`. `FoamView.cs` moves `Drum`, `Dart0` to `Dart9`, `Trigger` and `Slide` of the blaster, and `Swing0`, `Swing1` and `Duck` of the yard. `FoamLook.cs` knows the materials by their names.
- **Colours** are in the vertices. Their alpha says how open to the sky a spot is, which `models.py` works out; on leaves it says how far they sway. The mats are white and get their player's colour in the game.
- **Sizes** are the game's, in metres, for kids 1.3 of them high. How far apart the mats lie and where the fence stands is in `base.py` and in `Scenarios/SoldSeparately/Sim/Rules.cs`: change both.
- The grass, the sky and the water have no files: `FoamLook.cs` and the shaders in `Resources/SoldSeparately` make them. The way to the sun is in `Foam.cginc`, `FoamLook.cs`, `Den/DenStage.cginc` (`InYard`) and `menu.py`.
- If you move the eye or red in `menu.py`, `Shootout` in `Core/GameArt.cs` has to know where the muzzle is: the darts in the picture start there.
