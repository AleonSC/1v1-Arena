# Express Lane's shop and goods, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/ExpressLane/`; Unity reads the files as set in `Assets/Editor/ExpressLane/MartImport.cs`. They share `kit.py` with `Art/Heist` and `base.py` with `Art/Hush`.

```
pip install bpy==5.3.1 numpy scipy pillow xatlas
export MODEL_STORAGE=/path/to/Model-Storage   # the repository, with its large files; ../model-storage if you leave this out
```

| Changed | Run | Takes |
|---|---|---|
| Something for sale (`goods.py`) | `python3 goods.py` | 5 minutes |
| Labels, signs, posters, the floor (`textures.py`) | `python3 textures.py`, or `goods`, `signs`, `posters`, `vinyl` | seconds |
| The cart | `python3 shop.py out` | seconds |
| The shop (`shop.py`) or its floor plan (`plan.py`) | `python3 light.py build`, then `still`, `air` and `around` (side by side if you like), then `pack` | 15 minutes |
| How bright it all is (`BRIGHT` in `light.py`) | `python3 light.py pack` | seconds |
| The menu's picture (`menu.py`), after `light.py build` | `python3 menu.py` (`python3 menu.py quick` for a quick look, in `work/`), then `python3 ../Den/tv.py covers` | 5 minutes |

- **From Model-Storage:** the shopping cart, checkout, fruit stand, vending machine, cash machine, drinks fridge, potted plant, trash can, car, tree and street lamp (Custom Story Maker), the arcade cabinet (PixelClicker), and the birthday cake, teddy bear and toy robot (Space Game). The rest is made here.
- **The floor plan** is in `plan.py` and in `Sim/Shop.cs`, and the names of the goods are in `goods.py` and `Sim/Goods.cs`. Change both; a test compares them.
- **A new thing for sale:** write a function with `@good(...)` in `goods.py`, and draw its label in `textures.py`. Everything stands on the floor and looks along -y.
- **Light** is baked into `Light.png`. `Air.png` is the same light in mid-air, for people, carts and goods; `Around.png` is what shiny things reflect.
- **Goods** come one by one (`Goods.fbx`) and as 2.4 m of shelf full of them (`Bays.fbx`): the game puts those where they belong this round.
- `python3 light.py see <x> <height> <z> <face>` draws the lit shop from there, `python3 goods.py see <name>` one thing, both into `work/`.
- `riders.json` is how the two in the menu's picture sit on their carts, written down from the game.
