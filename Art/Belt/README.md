# Mixed Signals' stations, things and signs

Python makes them all and writes straight into `Assets/Resources/Belt/`; Unity reads the pictures as set in `Assets/Editor/Belt/BeltImport.cs`. Nothing comes from elsewhere.

```
pip install bpy==5.1.0 numpy scipy scikit-image pillow moderngl trimesh embreex fast-simplification
sudo apt install glslang-tools spirv-cross libegl1
```

| Changed | Run |
|---|---|
| A thing or a glove (`things.py`) | `python3 station.py things` |
| The station, the signs or the hall (`station.py`) | `python3 station.py` |
| The words (`words.py`) | `python3 words.py` |
| The menu's picture (`menu.py`) | `python3 menu.py`, then `python3 Art/Den/tv.py covers` for the one on the TV |

To see it without Unity, drawn by the game's own shader:

```
python3 look.py things work/things.png
python3 look.py heights
dotnet run --project ../../Tools/BeltFrames -c Release -- 7 work/heights.txt work/game.bin 0.25
python3 look.py work/game.bin work/out.png 20,60,156 red
```

The last line takes the seconds to draw, and `red`, `blue` or `wide`.

- `work/` (not in git) keeps what's in between.
- **Things are formulas:** `clay.py` says for any spot how far it is from the surface. `under()` in `things.py` puts what is wrong with the `_bad` ones on their underside, so from above they look like the good ones.
- **Sizes** that matter to the game are at the top of `station.py` and have to match `Place` in `Sim/Rules.cs`.
- The order of the words is the same in `words.py` and `Sim/Things.cs`.
- `look.py` does only roughly what Unity and `PostFx` do.
