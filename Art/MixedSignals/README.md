# Mixed Signals' factory, things, labels and people

Python makes them and writes straight into `Assets/Resources/MixedSignals/`; Unity reads the pictures as set in `Assets/Editor/MixedSignals/BeltImport.cs`. Only the people come from elsewhere: Microsoft Rocketbox avatars (MIT, see `People-LICENSE.txt` there) out of the Model-Storage repo.

```
pip install bpy==5.1.0 numpy scipy scikit-image pillow opencv-python-headless moderngl trimesh embreex fast-simplification xatlas mapbox_earcut
sudo apt install glslang-tools spirv-cross libegl1
```

| Changed | Run |
|---|---|
| A thing (`things.py`) | `python3 hall.py things` |
| The hall, the belt or the slots (`hall.py`) | `python3 hall.py build`, then `light`, `around` and `pack` |
| Only how bright it is (`GAIN` in `hall.py`) | `python3 hall.py pack` |
| The words (`words.py`) | `python3 words.py` |
| The people (`people.py`) | `MODEL_STORAGE=/path/to/Model-Storage python3 people.py` |
| The menu's picture (`menu.py`) | `python3 menu.py`, then `python3 tv.py covers` in `Art/Den` for the one on the TV |

`light` works out how light falls everywhere (Blender's Cycles). That takes minutes.

To see it without Unity, drawn by the game's own shaders:

```
python3 look.py things work/things.png
python3 look.py heights
dotnet run --project ../../Tools/BeltFrames -c Release -- 7 work/heights.txt work/game.bin 0.5
python3 look.py work/game.bin work/out.png 20,60,156 red
```

The last line takes the seconds to draw, and `red`, `blue` or a camera of your own (`x,y,z,x,y,z,angle`: from, to). If it dies with "Illegal instruction", set `GALLIUM_OVERRIDE_CPU_CAPS=avx`.

- `work/` (not in git) keeps what's in between.
- **Things are formulas:** `clay.py` says for any spot how far it is from the surface. `made()` in `things.py` picks cloth, wood, fruit and so on, which `BeltSolid.shader` draws. `under()` puts what is wrong with the `_bad` ones on their underside, so from above they look like the good ones.
- **Sizes** that matter to the game are at the top of `hall.py` and have to match `Place` in `Sim/Rules.cs`.
- The order of the words is the same in `words.py` and `Sim/Things.cs`, and the camera's numbers are the same in `look.py` and `BeltEye.cs`.
- `look.py` does only roughly what Unity and `PostFx` do.
