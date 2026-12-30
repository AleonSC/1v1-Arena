# Stealing the sea: three looks

A mockup for a new game: two people on a beach "steal" water from the ocean in whatever they can find, and carry it to their own tank. The fullest tank at the end wins. Nothing of it is in Unity yet, and it has no name.

Each look has the same moment of the game (`-game`) and the two players up close (`-people`):

- **`toy`**: a glossy toy set in midday sun.
- **`poster`**: a 1950s travel poster, flat inks and a low sun.
- **`paint`**: a picture book, watercolour and a brown pen line.

The players are cartoon figures with a dark wavy bob, sunglasses pushed up, black and white striped swimwear, a wristband and a beach paddle. Blue or red trim tells them apart.

Ideas in the pictures that are open to change: one fixed view of the whole beach, water that spills as you run, small containers that are quick against big ones that are slow, a paddle to make the rival spill, and a pelican lifeguard who must not see you take any.

```
pip install bpy==5.3.1 numpy scipy pillow scikit-image OpenEXR
export MODEL_STORAGE=/path/to/Model-Storage     # with its large files
python looks.py toy game .4 12                  # small and quick; leave the numbers out for full size
```

- `people.py` makes the players and the paddle, `poses.py` has how they stand.
- `scene.py` has the beach, the tanks and the lifeguard's chair, `store.py` fetches the other things from [Model-Storage](https://github.com/AleonSC/Model-Storage).
- `looks.py` has the light and colours of each look, `finish.py` the printing, the painting and the words on the screen.

The fonts (Lilita One, Limelight, Caveat Brush) are from Google Fonts, under the SIL Open Font License.
