# Laser tag: four retro looks

A mockup for a new game: first person, one against one, tag the other player's vest. Nothing of it is in Unity yet. Every picture is the same moment: you (blue) have just tagged the rival (red), who is shooting back.

- **`1-mall`**: a blacklight arena in a mall, 1994. Glowing carpet, paint splats, planets on the walls.
- **`2-vector`**: an arcade machine from 1983. Nothing but glowing lines.
- **`3-disc`**: a 32-bit console game from 1997. Big pixels, few polygons, crates.
- **`4-disco`**: a roller rink, 1978. Lit floor, mirror ball, speakers for cover, a ray gun and skates.

```
pip install bpy==5.3.1 numpy scipy pillow Hershey-Fonts
python looks.py all .3 12        # small and quick; .75 48 for these pictures, about 7 minutes each for mall and disco
```

`scene.py` has the people, the guns and the cover, `looks.py` the four looks. The fonts (Bungee, Rubik Wet Paint, Shrikhand) are from Google Fonts, under the SIL Open Font License.
