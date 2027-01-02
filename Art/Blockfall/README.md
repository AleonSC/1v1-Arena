# Blockfall's shaft, blocks and runners, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/Blockfall/`; Unity reads the files as set in `Assets/Editor/Blockfall/BlockfallImport.cs`. They share `base.py` and `diver.py` with `Art/DumpsterDive`, and `kit.py` with `Art/Heist`.

```
pip install bpy==5.3.1 numpy scipy pillow xatlas
```

| Changed | Run | Takes |
|---|---|---|
| Blocks, broken bits, the gold block (`blocks.py`) | `python3 export.py blocks` | seconds |
| Walls, floor, level boards (`shaft.py`) | `python3 export.py shaft` | seconds |
| The runners (`runner.py`) | `python3 export.py runner` | seconds |
| The menu's picture (`menu.py`) | `python3 menu.py` (`python3 menu.py draft` for a quick look, in `work/`) | minutes |

- **One material does for everything.** Each vertex says what it is made of (`KINDS` in `stuff.py`); `FallSolid.shader` works out paint, rust, concrete and cloth. A block's colour comes from the game: `Colors` in `FallScene.cs`, and the same ones in `stuff.py` for the pictures.
- **A piece is four blocks and up to three links.** `Cell0` to `Cell2` are three looks for a block, `Cell3` is old concrete, `Link` closes the gap between two that belong together, `CellFar` is for those far away.
- A block is 2 m across: `CELL` in `stuff.py` and `Cell` in `Rules.cs`. Change both.
- A runner's limbs start at the joint and run along z. Their lengths are in `Art/DumpsterDive/diver.py` and in `FallPose.cs`. Change both.
- The game finds models by name: every one in the `Model` list of `FallScene.cs` has to be there.
- After `menu.py` moves the camera, put the places it prints (lamps, underside of the piece) into `Falling` in `GameArt.cs`.
- `python3 blocks.py`, `shaft.py` or `runner.py` draws a quick preview into `work/`.
