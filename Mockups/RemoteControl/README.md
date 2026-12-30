# Remote control car race: four looks

A mockup for a new game: two people race remote control cars and see the whole track from above, as if standing next to it with the remote in their hands. Before the race each picks a car. Nothing of it is in Unity yet, and it has no name.

- **`rug`**: a road rug in a child's bedroom, with a book for a ramp and a cat in the way.
- **`dirt`**: a dirt track dug in the back garden, at sundown.
- **`chalk`**: a track drawn on the road in chalk. The cars are real, everything else is a drawing, and the track crosses itself.
- **`arcade`**: a stadium race on an arcade machine of about 1990.
- **`pick`**: picking your car. The buggy, the monster truck and the rally car would each drive differently.

Ideas in the pictures that are open to change: three laps, a boost shown on the remote, the three cars and what each is good at, and both players being free to pick the same one (blue and red tell them apart).

```
pip install bpy==5.3.1 numpy scipy pillow OpenEXR
python looks.py rug .4 12      # small and quick, saved in the temporary folder; leave the numbers out for full size
```

- `kit.py` has the cars and the remote, `paint.py` the tracks and everything flat, `looks.py` the scenes and `finish.py` the words on the screen and the arcade's pixels.
- The cat, tyres, ball, boots, cones and bushes are the game's own models, the fonts are the game's and the other mockups'.
