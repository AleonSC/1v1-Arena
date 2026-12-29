# Taken, as an 80s sci-fi comic

Four looks to choose from. The game now has the first one, `1-newsstand`; the pictures are from before that, with the old models. Each picture shows the same two moments: the alien flying (above) and the farmer on foot (below).

- **`1-newsstand`**: four inks on cheap paper, printed dots, heavy black.
- **`2-album`**: a European album. One thin line, flat dusk colours, no solid black.
- **`3-twoinks`**: a black-and-white weekly. Only the alien's blue and the farmer's red are printed in colour.
- **`4-cover`**: an airbrushed cover. Chrome, neon, no lines.

In all four, what the game says on screen is in captions, and sounds are written out.

The farm, ship, alien, farmer and cows are the game's own (`Assets/Resources/Taken`). The flying camera is further back than in the game, so that the ship is in the picture.

```
pip install bpy==5.3.1 numpy scipy pillow OpenEXR
./run.sh .5        # small and quick; ./run.sh for full size
```

`scene.py` puts the two moments together and measures the light, `ink.py` has the pens, dots and lettering, and `styles.py` is the four looks.
