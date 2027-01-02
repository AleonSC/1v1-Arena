# Loose Ends' station and all that floats in it, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/LooseEnds/`; Unity reads the files as set in `Assets/Editor/LooseEnds/EndsImport.cs`. They share `kit.py` and `bake.py` with `Art/Heist`.

```
pip install bpy==5.3.1 numpy scipy pillow xatlas global-land-mask
export MODEL_STORAGE=/path/to/Model-Storage   # the repository, with its large files; ../model-storage if you leave this out
```

| Changed | Run | Takes |
|---|---|---|
| Labels, screens, signs, posters (`labels.py`) | `python3 labels.py` | seconds |
| Something that floats, a strap (`props.py`) | `python3 props.py` (`python3 props.py look` for a picture in `work/`) | seconds |
| The Earth (`earth.py`) | `python3 earth.py` | a minute |
| The station (`station.py`) or its plan (`plan.py`) | `python3 light.py build`, then `lamps`, `alarm`, `air` and `around` (side by side if you like), then `pack` | 15 minutes |
| How bright it all is (`BRIGHT` and `LOUD` in `light.py`) | `python3 light.py pack` | seconds |
| The menu's picture (`menu.py`), after `light.py build` | `python3 menu.py` (`python3 menu.py quick` for a quick look, in `work/`), then `python3 ../Den/tv.py covers` | 3 minutes |

- **From Model-Storage:** the guitar, rubber duck, camera, headphones, tablet and fire extinguishers (`interior/` and `animals/`). The rest is made here.
- **The coasts** come from the package global-land-mask, which is made from NOAA's GLOBE, in the public domain. The colors and clouds are made up.
- **The plan** is in `plan.py` and in `Sim/Station.cs`. Change both, then run `python3 plan.py`, which writes `slots.txt`; a test compares them.
- **The words** are in `labels.py` and in `Sim/Labels.cs`, in the same order, and so are the shapes in `props.py`.
- **Light** is baked into `Light.png`, with that of the alarm by itself in alpha, so that the game can turn the lamps down and the alarm on. `Air.png` is the same light in mid-air, for players and loose things; `Around.png` is what shiny things reflect.
- `python3 light.py see <x> <y> <z> <yaw> <pitch>` draws the lit station from there, into `work/`.
- `crew.json` is how the two in the menu's picture float, written down from the game.
