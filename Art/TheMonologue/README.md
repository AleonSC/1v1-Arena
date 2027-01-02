# The Monologue's lair and cast, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/TheMonologue/`; Unity reads the files as set in `Assets/Editor/TheMonologue/MonologueImport.cs`. They share `kit.py`, `people.py` and textures with `Art/Heist`.

```
pip install bpy==5.3.1 numpy scipy pillow xatlas
```

| Changed | Run | Takes |
|---|---|---|
| The hero, the villain, a henchman, Fluffy (`cast.py`) | `python3 export.py Villain` | seconds |
| A trap, the button, the podium (`traps.py`) | `python3 export.py Press` | seconds |
| How somebody moves (`moves.py`) | `python3 moves.py write` | seconds |
| The volcano, a room, a lamp (`lair.py`), or which trap is where (`PLAN` in `base.py`, and the same in `Sim/Plan.cs`) | `python3 light.py build`, then `still`, `gloss` and `air`, then `pack` | seven minutes |
| Screens and signs (`textures.py`) | `python3 textures.py screens` | seconds |
| The menu's picture (`menu.py`) | `python3 menu.py` (`quick` for a small one in `work/`) | a minute |

- **After `build`, always run the other four.** It lays the light map out anew, so the old light no longer fits.
- `python3 moves.py show out.png villain` draws every move of his; `python3 look.py out.png Villain` draws a model.
- A run or a walk is a `gait()` in `moves.py`: it works out the legs, so that the feet don't skate. If you change `Pace` or `GoonPace` in `Sim/Rules.cs`, change its speed too.
- `film.py` films the cast in the finished lair, as the game would show them.
- `work/` (not in git) keeps the lair as a `.blend` and its raw light. Set `LAIR_WORK` to put it elsewhere.
- Vertex colours are the paint. Alpha is how much of it takes the player's colour.
- The lair's light is baked. What moves is lit by `Air.png` (the light where people walk) and a lamp by the camera (`_Key` in `Lair.shader`).
