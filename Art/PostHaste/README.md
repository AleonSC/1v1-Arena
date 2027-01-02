# Post Haste's two masters and its picture

Python makes them and writes straight into `Assets/Resources/PostHaste/`; Unity reads the pictures as set in `Assets/Editor/PostHaste/PostsImport.cs`.

```
pip install numpy scipy scikit-image fast-simplification pillow
apt install glslang-tools spirv-cross        # for the pictures, with the .NET SDK, and Playwright with its Chromium
```

| Changed | Run | Takes |
|---|---|---|
| A master (`masters.py`) | `python3 masters.py` | a minute on 4 cores |
| The menu's picture (`menu.py`), a master, a pose or a shader | `python3 menu.py` | half a minute |
| What lights up before a blow, or how a blow starts (`signs.py`, for the briefing) | `python3 signs.py` | seconds |
| Anything, for a look at it | `node print.mjs 720 hookl-right:0:1.778:52` | seconds |

After a new menu picture, run `python3 Art/Den/tv.py covers` for the one on the TV.

- `work/` (not in git) keeps what's in between. Set `POSTS_WORK` to put it elsewhere.
- **The masters are formulas:** `sdf.py` has round shapes that melt into each other, `masters.py` puts two men together out of them. There are no drawings. `Master0.bytes` and `Master1.bytes` hold the corners: where, which way they face, colour, which bones move them, and how much of it is cloth.
- **Their joints** are those of `Rest` in `Assets/Scripts/Scenarios/PostHaste/Sim/Stance.cs`. Move one in both places.
- **`print.mjs` draws the game without Unity**, with its own shaders and poses. The example above is: red throws a left hook (`hookl`) while blue leans right, seen by red (`0`; `1` is blue), in 16:9, 52 steps after the start. What they can do is in `Tools/PostsFrames/Frames.cs`; `bots:0:1.778:300,600` lets two bots fight, and `still-still:film:1.778:60,130,299` is the film before a round.
- `print.html` goes through the same steps as `PostsView.cs`. Change both.
- The posts, the lake, the hills and the paper have no files: `PostsShapes.cs`, `PostsNoise.cs` and the shaders in `Resources/PostHaste` make them.
