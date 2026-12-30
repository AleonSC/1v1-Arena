# Moon Race: four looks

A mockup for a new game, one against one. Land your module softly and with fuel to spare, collect samples, then take off again. Nothing of it is in Unity yet.

Each look has the same three moments: landing (`-land`), collecting (`-dig`) and taking off (`-lift`).

- **`apollo`**: 1969. Hard sun, black sky, gold foil and a real instrument panel, shot like a NASA photograph.
- **`film`**: 1902. A silent film with painted scenery, wires and hand-coloured frames. Two professors in top hats, and the Earth has a face.
- **`card`**: built by two children on a bedroom floor. Cartons, kitchen foil, paper plates, fairy lights.
- **`bit`**: a computer from 1984. Black and white dots; only what matters has a colour.

You are blue, the rival is red.

Ideas in the pictures that are open to change: what fuel you have left after landing is what you take off with; heavier samples are worth more but need more fuel to lift; rings on the ground give extra points for landing in the middle; the first back in orbit wins the race part; the numbers and keys. In the film the camera looks at a stage from the front, in the others it follows you.

```
pip install bpy==5.3.1 numpy scipy pillow scikit-image OpenEXR
JOBS=4 ./run.sh .35 8 card-dig       # small and quick; ./run.sh for everything at full size
```

- `kit.py` has shapes, materials and the ground, `things.py` the landers and the people.
- `set_apollo.py`, `set_film.py`, `set_card.py` and `set_bit.py` put the scenes together (the last one borrows Apollo's).
- `hud.js` draws what is on the screen, `finish.py` does the photograph, the old film and the dots.

The fonts (Jost, Elsie Swash Caps, IM Fell English SC, Permanent Marker, Gochi Hand, Silkscreen, VT323) are from Google Fonts: Permanent Marker under the Apache License, the others under the SIL Open Font License.
