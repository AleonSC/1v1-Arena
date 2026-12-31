# How Last Train looks: a colour-printed show bill

The models are made in Blender by script. The game draws them as light and inks (`TrainSolid.shader`) and prints that on paper (`TrainPage.shader`). Everything written on the screen is on paper bills of its own.

The scripts write straight into `Assets/Resources/Train/`; Unity reads the files as set in `Assets/Editor/Train/TrainImport.cs`. They share `kit.py` and the skeleton in `people.py` with `Art/Heist`.

```
pip install bpy==5.3.1 numpy scipy pillow moderngl fonttools
```

| Changed | Run | Takes |
|---|---|---|
| Any model (`gunman.py`, `cars.py`, `desert.py`, `station.py`) | `python3 export.py`, or `python3 export.py Gunman` for one | seconds |
| Where cactuses, rocks and poles stand (`plant.py`; it writes the list in `TrainLand.cs`) | `python3 plant.py` | seconds |
| Colours (`TrainInk.cs`) | nothing: the game reads them | |
| Cards, posters and other paper (`bills.py`) | `python3 bills.py`, or `python3 bills.py CardShoot` for one | seconds, but its pictures of people need `Mockups/LastTrain/scene.py` first |
| The two posters in the intro's station, `Wanted.png` (`wanted.py`) | `python3 wanted.py` | seconds |
| The letters of the intro's title (`title.py`; it writes where they are in `TrainIntro.cs`) | `python3 title.py` | seconds |
| The menu's picture (`MENU` in `press.py`) | `python3 press.py menu`, then `python3 ../Den/tv.py covers` | seconds |

**To see a change without Unity:** `python3 press.py 1 shot1+0.05 over1+3` draws those moments of a match into `work/`, with the game's own code, shaders and models. It also needs .NET 8, `glslang-tools` and `spirv-cross`. The top of the file says what else it can do.

- Every mesh is named `Part_Material`. `TrainInk.cs` has three tones for each material: lit, half lit and in shade. There are no textures.
- Every material has a number, its row in `TrainInk.cs`. The shaders know some of them by it (`Train.cginc`): add new ones at the end.
- Lines are drawn where one material, or one thing, ends and another begins.
- Shade is baked into the corners of the train and the desert: a vertex colour is already darker where little light gets, and its alpha says whether the sun does. The sun in `base.py` and `Sun` in `TrainLook.cs` must agree.
- Red and blue each have a body, on the same skeleton: `GunmanRed` and `GunmanBlue`. `BUILD` in `gunman.py` says how broad and thick each of them is, `tailor.py` cuts their cloth, and `Dyed` takes the player's colour. Dark `Cloth` and `Leather` are printed purple, light ones cream and tan.
- The skirts of their coats are cloth: `TrainCoat.cs`, and `skirts()` in `tailor.py` for the cards. Its `thigh` and `shin` are how thick the legs are.
- After changing how they look, print the cards, posters and the menu's picture again: they show the same two.
- `TrainPose.cs` works out every bone and counts on their lengths: change the skeleton in `gunman.py` and the numbers there together.
- The tunnel is cut open for the camera beside the train: `CutAt` in `TrainLook.cs` goes with the `Slice` in `desert.py`.
- In the intro the eyes look about, narrow and blink: `Stare` in `TrainSolid.shader` moves them, with the numbers of `head()` in `gunman.py`. Change both.
- `moment.json` is how the two stand on the cards and their posters.
- `stored/` holds models as they were taken from the [Model-Storage](https://github.com/AleonSC/Model-Storage) repository; `stored.py` gives them this game's materials. The carriage and crate were stored there from RE4R, the water tower, barrel, lantern and cactus from Custom Story Maker, the bush from Forest Horror.
- `python3 look.py out.png red` draws a quick preview of a model, in plain colours (`red`, `blue`, `back`, `face`, `faceblue`, `colt`, `fight`, or the name of any model).
