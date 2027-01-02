# Sumo Ring's wrestlers, its lake and its picture

Python makes them and writes straight into `Assets/Resources/SumoRing/`; Unity reads the pictures as set in `Assets/Editor/SumoRing/SumoImport.cs`.

```
pip install numpy scipy scikit-image fast-simplification pillow
apt install glslang-tools spirv-cross        # for the pictures, with the .NET SDK, and Playwright with its Chromium
```

| Changed | Run | Takes |
|---|---|---|
| A wrestler (`wrestlers.py`) | `python3 wrestlers.py` | a minute |
| The ring, boats, lanterns, gate, rocks, rice ball (`things.py`) | `python3 things.py` | seconds |
| The menu's picture (`menu.py`), a wrestler, a pose or a shader | `python3 menu.py` | half a minute |
| Anything, for a look at it | `node print.mjs 720 dash:1.778:40` | seconds |

After a new menu picture, run `python3 Art/Den/tv.py covers` for the one on the TV.

- `work/` (not in git) keeps what's in between. Set `SUMO_WORK` to put it elsewhere.
- **The wrestlers are formulas**, on the workbench of Post Haste's masters (`../PostHaste/sdf.py`). `base.py` has the file format.
- **Their joints** are those of `Rest` in `Assets/Scripts/Scenarios/SumoRing/Sim/SumoFigure.cs`. Move one in both places.
- **`print.mjs` draws the game without Unity**, with its own shaders and poses. The example above is: red charges (`dash`), in 16:9, 40 steps after the start. The scenes are in `Tools/SumoFrames/Frames.cs`: they only look like the game, whose rules need Unity's physics. `:0`, `:1` or `:both` behind it shows them from close by, and `SUMO_HUD=1` before it adds the meters.
- `print.html` goes through the same steps as `SumoView.cs`. Change both.
- The lake, the moon, the mountain and the paper have no files: `SumoPaint.shader` makes them, with the ink's grain from `PostsNoise.cs`.
