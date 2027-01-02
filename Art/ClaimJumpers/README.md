# Claim Jumpers' astronauts, ships and ore, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/ClaimJumpers/`; Unity reads the files as set in `Assets/Editor/ClaimJumpers/ClaimImport.cs`. They share `kit.py` with `Art/Heist`.

```
pip install bpy==5.3.1 numpy scipy pillow
export MODEL_STORAGE=/path/to/Model-Storage   # with its large files: git lfs pull
export SPACE_GAME=/path/to/space-game         # only for textures.py
```

| Changed | Run | Takes |
|---|---|---|
| The astronauts, the cutter, a charge or the claw (`miner.py`) | `python3 miner.py` | seconds |
| The ships (`ship.py`) | `python3 ship.py` | seconds |
| Ore and veins (`ore.py`) | `python3 ore.py` | seconds |
| The planet, its rings, the nebula, rock and hull plates (`textures.py`) | `python3 textures.py` | half a minute |
| The menu's picture (`menu.py`) | `python3 menu.py` (`quick` for a small one in `work/`) | a minute or two on 4 cores |

After a new menu picture, run `python3 Art/Den/tv.py covers` for the one on the TV.

Where things come from:

| Here | There |
|---|---|
| Astronauts | Model-Storage: Astronaut Male, Astronaut Female, Fuel tanks |
| Cutter, charge | Model-Storage: Ray gun, Bomb Small |
| Ships | Model-Storage: Cargo Lander (the cabin on top), Fuel tanks; the rest is built in `ship.py` |
| Ore | Model-Storage: Mithril ore, Meteorite |
| Planet, rock, hull plates | Space Game: its textures of Goliath, rock and hull |

- `work/` (not in git) keeps previews. Set `CLAIM_WORK` to put it elsewhere.
- **What a face is** (plain, the player's colour, a lamp, a visor, the gauge on a silo...) is in its texture coordinate, as listed under `SLOTS` in `base.py`. `ClaimSkin.cginc` goes by the same numbers.
- Vertex colours are the paint; alpha is how it shines.
- `Bones.txt` says where the astronauts' bones are. `ClaimMiner.cs` moves them; there are no animations in the files.
- The asteroids have no files: `ClaimRocks.cs` builds them from `Rock.Height` in `Sim/Field.cs`, which is also what you bump into.
- Where the sun is stands in `ClaimLook.cs`; the planet's direction in `Claim.cginc` (`PLANET`).
