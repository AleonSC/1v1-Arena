# Last Train, as a wanted poster

Four looks that were tried. **The second one, the show bill, is in the game now** (`Art/LastTrain`). Each picture shows the same three moments: picking your moves, the moves playing out, and the end.

- **`1-engraving`**: the whole screen is one old print. Black lines on tan paper; only the two coats are in colour.
- **`2-showbill`**: a colour-printed show bill. Flat bright inks, sun rays, crayon shade.
- **`3-tintype`**: a brown photograph on a metal plate, with the coats tinted by hand.
- **`4-cutouts`**: everything is cut out of old posters and pasted over one another.

The same in all four:

- Each player's hearts are on their own wanted poster. A lost heart is a bullet hole.
- Each move is a small poster that says what it beats.
- The time left to pick is a burning fuse.
- At the end the winner is still wanted, and the loser no longer.

The train, gunmen and desert are the game's own (`Art/LastTrain`), and so are the cameras, nearly.

```
pip install bpy==5.3.1 numpy scipy pillow OpenEXR
./run.sh .5        # small and quick; ./run.sh for full size
```

`scene.py` puts the moments together and measures the light, `press.py` has the engraved lines, paper and type, and `looks.py` is the four looks. `Art/LastTrain/bills.py` still uses all three to print the game's cards and posters.
