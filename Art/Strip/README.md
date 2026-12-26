# Redline's cars, strip and crowd, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/Strip/`; Unity reads the files as set in `Assets/Editor/Strip/StripImport.cs`. They share `kit.py` with `Art/Heist` and `base.py` with `Art/Hush`.

```
pip install bpy==5.3.1 numpy scipy pillow moderngl
export MODEL_STORAGE=/path/to/Model-Storage   # the repository, with its large files; ../model-storage if you leave this out
```

| Changed | Run | Takes |
|---|---|---|
| The racers, start lights (`car.py`) or people (`crowd.py`) | `python3 export.py` | seconds |
| What stands along the strip (`world.py`), or its light | `python3 light.py build`, then `ground` and `things` (side by side if you like), then `pack` | 5 minutes |
| A shader, to see what it does without Unity | `python3 press.py 4` (4 seconds after green), then look at `work/press.png` | seconds |
| The menu's picture (`menu.py`), or anything that is in it | `python3 menu.py`, then `python3 ../Den/tv.py covers` | a minute |

- **From Model-Storage:** the racers (Supercar) and the finish gantry (Racing Game), the gas station, palms, water tower, cones and some parked cars (Custom Story Maker), the bus, van, saloon and concrete barriers (RE4R), and more parked cars (Forest Horror, Hanging Woman).
- **Measures** are at the top of `base.py`, and in `StripLook.cs`, `Strip.cginc` and `Sim/Rules.cs`. Change all of them.
- **The comic look** is in the shaders. `Strip.cginc` makes everything flat colours and printed dots, `StripPage.shader` draws the ink lines over the finished picture. `press.py` runs these very files, but needs `glslangValidator` and `spirv-cross` for it, and neither a Model-Storage nor Unity.
- **Light** is baked: on the ground into `Light.png`, on everything else into its vertices. The game adds only what moves: tail lights, exhausts, the start lights. The shaders keep no more of it than bright, middling and dark.
- **Colours** of cars and shirts are filled in by the game. `SLOTS` in `base.py` says what each face is.
- `python3 car.py` draws a car into `work/car.png`.
- After `menu.py` moves the cars, put the places of their lamps into `RedLamps` and `BlueLamps` in `GameArt.cs`.
