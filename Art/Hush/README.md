# Hush's station, train and people, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/Hush/`; Unity reads the files as set in `Assets/Editor/Hush/HushImport.cs`. They share `kit.py` with `Art/Heist` and `base.py` with `Art/Masquerade`.

```
pip install bpy==5.3.1 numpy scipy pillow xatlas scikit-image
export MODEL_STORAGE=/path/to/Model-Storage   # the repository, with its large files; ../model-storage if you leave this out
```

| Changed | Run | Takes |
|---|---|---|
| A person (`people.py`) | `python3 people.py`, or `python3 people.py Police` for one; `python3 show.py` to look at them | 15 seconds each, the two players 35 |
| Pistol, knife, phone, suitcase, paper (`things.py`), lamps, panes of glass | `python3 export.py`, or with a name | seconds |
| Tiles, posters, the departure board (`textures.py`) | `python3 textures.py`, or `tile`, `dots`, `posters`, `board` | seconds |
| The station (`station.py`) | `python3 light.py build station`, then `still`, `air`, `around` and `pack` | 10 minutes |
| The carriage (`station.py`) | `python3 light.py build car`, then `inside`, `window` and `pack` | 5 minutes |
| The menu's picture (`menu.py`) | `python3 menu.py` (`python3 menu.py draft` for a quick look, in `work/`) | minutes |

- **From Model-Storage:** the subway train, vending and ticket machines, trash can, waiting seats, pistol and knife (Custom Story Maker), newspaper kiosk and tiles (RE4R), wall clock and suitcase (Hotel Game), smartphone (Top-Down Arena), and the two bodies' skeletons and hands (`people.py`).
- **The floor plan** is in `base.py` and in `Sim/Station.cs`. Change both.
- **Light** is baked into `Light.png` (station) and `TrainLight.png` (carriage). `Air.png` is the same light in mid-air, for people to walk through; `Around.png` and `TrainAround.png` are what shiny things reflect.
- **People** are our own: heads and hair are sculpted as fields (`sculpt.py`), clothes are cut as patterns (`tailor.py`), and each gets a colour picture and a bump picture of their own, painted spot by spot on the body (`paint.py`, `stuffs.py`), into `Resources/Hush/People/`. Only the skeleton and the hands come from Model-Storage.
- **Colours of clothes** are filled in by the game: each face says in its second texture coordinate whether it is coat, trousers, hair, skin or something extra, and the picture's alpha how much of that colour a spot takes (`HushLook.cs`, `Hushed.shader`).
- `dress.py` is the older way of dressing the two bodies; the gardener in `Art/YoureWelcome` is still made with it.
- `python3 light.py see` draws the baked station from a few spots, `python3 look.py bench()` one thing from `station.py`, both into `work/`.
- After `menu.py` moves anybody, put the places of the muzzles it prints into `Strollers` in `GameArt.cs`.
