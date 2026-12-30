# Taken: better farmers and aliens

Three takes on each, next to the ones the game had. **Number 1 of both is in the game now** (`Art/Taken/farmer.py` and `alien.py`); the others are pictures only.

- **`1-farmer`**: 1 the same old man, sharper; 2 out of bed, in long johns and a colander; 3 the boss, in curlers and an apron.
- **`2-alien`**: 1 the same visitor, meaner, with a cape; 2 the brain; 3 the bug.
- **`3-ingame`**: a leap out of a real round, from both sides, with each pair swapped in.

All are printed by the game's own shaders. They have the same bones and parts as the game's (`Art/Taken/clothes.py`), so every move still fits, and so do the arms that players see of themselves. What's in the player's colour stays easy to tell: hat band, shirt, long johns, scarf; cape, gauntlets, boots, sash.

They have more triangles than the old ones: farmers 32,000 to 36,000 (was 22,000), aliens 37,000 to 53,000 (was 30,000).

```
pip install bpy==5.3.1 numpy scipy pillow moderngl    # and .NET 8, glslangValidator, spirv-cross
./run.sh                              # all the pictures, about a minute
python3 look.py farmer/bedtime        # one figure
```

`farmers.py` and `aliens.py` are the figures, `before.py` the ones the game had, `game.py` puts a pair into a round.
