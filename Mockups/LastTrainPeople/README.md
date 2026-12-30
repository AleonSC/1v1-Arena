# Last Train: better gunslingers

Three ways to improve the two people in Last Train. Nothing here is in the game yet. Open `index.html` to turn them round and compare them with how they are now.

- **`tailored`**: the same two men, better made.
- **`outlaws`**: two different people, a big trapper and a lean bandit.
- **`heroes`**: larger than life, with huge shoulders, hats, gloves and boots.

They stand on the game's own skeleton (`Art/Train/gunman.py`), in moments of a real match, drawn with the game's shaders by `Art/Train/press.py`. The wanted posters and cards still show the old ones.

```
pip install bpy==5.3.1 numpy scipy pillow moderngl fonttools     # and what Art/Train/press.py needs
python3 cast.py scenes          # plays a match, keeps a few moments
python3 cast.py make            # sculpts all of them; make outlaws0 for one
python3 final.py outlaws        # its pictures; also now, tailored, heroes
```

To build one of them, the game needs a body for each player (it has one for both), and finer cloth for the skirts of the coat (`cloth` in `cast.py`, `TrainCoat.cs` in the game).
