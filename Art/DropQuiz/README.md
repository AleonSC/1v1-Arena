# Drop Quiz's models, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/DropQuiz/`; Unity reads the files as set in `Assets/Editor/DropQuiz/QuizImport.cs`.

```
pip install bpy==5.3.1 numpy scipy pillow xatlas
```

| Changed | Run | Takes |
|---|---|---|
| The trapdoors, the host, the crowd (`models.py`) | `python3 models.py` (`python3 models.py Host` = only that) | 10 seconds |
| The studio or its lamps (`studio.py`) | `python3 studio.py build`, then `bake 64`, then `pack` (`look` = a quick picture in `work/`) | 4 minutes |
| The menu picture (`menu.py`) | `python3 menu.py` (`quick` = a rough one in `work/`), then `python3 ../Den/tv.py covers` | 1 minute |

- `work/` (not in git) keeps what is half done. Set `QUIZ_WORK` to put it elsewhere.
- Every mesh is named `Part_Surface`. `base.py` and `QuizLook.cs` hold the same surfaces, and `base.py` and `QuizView.cs` the same places.
- `Light.png` is how much light falls on each spot of the studio, as √(light ÷ 4). `QuizRoom.shader` turns it back.
- A bulb's vertex alpha is its place on the string: that's what the running light goes by.
- The players are the living room's kids (`../GoldenParachute/kids.py`). After changing their poses (`Core/Den/Sim/Stance.Quiz.cs`), run `dotnet run --project ../../Tools/DropPoses` first.
