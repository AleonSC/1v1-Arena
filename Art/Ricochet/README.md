# Ricochet's suit and picture

Python makes them and writes straight into `Assets/Resources/Ricochet/`; Unity reads the files as set in `Assets/Editor/Ricochet/NeonImport.cs`. The writing of the model is shared with `Art/Heist` (`kit.py`).

```
pip install bpy==5.1.0 numpy scipy scikit-image pillow
```

| Changed | Run | Takes |
|---|---|---|
| The suit (`shape.py`) | `python3 body.py` (`quick` for a coarse one) | a minute or two on 4 cores |
| How they stand in the menu's picture | `dotnet run` in `Tools/NeonPoses`, then the next one | seconds |
| The menu's picture (`menu.py`) | `python3 menu.py` (`quick` for a small one in `work/`) | 3 minutes on 4 cores |

After a new menu picture, run `python3 Art/Den/tv.py covers` for the one on the TV.

- `work/` (not in git) keeps what's in between. Set `NEON_WORK` to put it elsewhere. `menu.py` needs the `suit.npz` that `body.py` leaves there.
- **The suit is a formula:** `shape.py` says for any spot how far it is from the surface, what it's made of, and how far the nearest strip of light is. `body.py` cuts the model out of that, half of it, and mirrors it. There are no drawings.
- **Its joints** come from `Rest` in `Assets/Scripts/Scenarios/Ricochet/Sim/Stance.cs`. Move one there and run `body.py`. There are no animations in the file: `Stance.cs` works out every pose, and `NeonSuit.shader` bends the model.
- `SuitWay.png` says which way the surface looks before it's bent. `SuitMade.png` has the distance to the nearest strip (red), cloth, plate or visor (green), and how open a spot is (blue).
- The model's second texture coordinates say which two bones move a corner, the third how much the second one does. The vertex colour says which part of the suit goes dark together, one with each hit.
- The court, the balls and the glow have no files: `NeonLook.cs` and the shaders in `Resources/Ricochet` make them. The two colours are at the top of `NeonLook.cs` and in `menu.py`.
- If you move the eye in `menu.py`, `InCourt` in `Core/GameArt.cs` has to know: the ball that flies through the picture goes by it.
