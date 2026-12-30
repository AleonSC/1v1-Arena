# Laser tag: four retro looks

A mockup for a new game: first person, one against one, tag the other player's vest. Nothing of it is in Unity yet. Each of the four pictures is the same moment: you (blue) have just tagged the rival (red), who is shooting back.

- **`1-mall`**: a blacklight arena in a mall, 1994. Glowing carpet, paint splats, planets on the walls.
- **`2-vector`**: an arcade machine from 1983. Nothing but glowing lines.
- **`3-disc`**: a 32-bit console game from 1997. Big pixels, few polygons, crates.
- **`4-disco`**: a roller rink, 1978. Lit floor, mirror ball, speakers for cover, a ray gun and skates.

The second one was picked, and can be played: open `play/index.html` in a browser (keyboard and mouse, controller or touch) against a computer rival. See `pictures/2-vector-play.jpg`.

Rules it plays by, all open to change: a tag is 1 point and puts your rival out for 3 seconds; five hits on their tower from inside its ring are 3 points; your own tower refills your power; two minutes, and at a draw the next point wins. A small map shows the rival when they shoot, run close by or are in sight.

- `play/game.js` has the rules, the arena and the computer rival, `play/draw.js` the lines and the people, `play/main.js` the controls, screens and sounds, `play/font.js` the letters.
- `node check.js` (in `play/`) lets two computer rivals play each other: is it fair, does anyone get stuck. `node shot.js <folder>` takes pictures.

The four pictures:

```
pip install bpy==5.3.1 numpy scipy pillow Hershey-Fonts
python looks.py all .3 12        # small and quick; .75 48 for these pictures, about 7 minutes each for mall and disco
```

`scene.py` has the people, the guns and the cover, `looks.py` the four looks. The fonts (Bungee, Rubik Wet Paint, Shrikhand) are from Google Fonts, under the SIL Open Font License. The stroke letters are the Hershey fonts (A. V. Hershey, U.S. National Bureau of Standards).
