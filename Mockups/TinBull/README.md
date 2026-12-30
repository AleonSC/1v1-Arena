# Tin Bull (working title)

A mockup for a new game, one against one, in the look of Moon Race's silent film. Nothing of it is in Unity yet.

The players take turns on a clockwork bull. It calls for button presses, and they get harder the longer you stay on. Three tries each; the most seconds in all wins.

- `tap`: your first try, an easy call.
- `watch`: the rival's turn. You see what they have to do.
- `mash`: the second try, bucking.
- `thrown`: out of grip.
- `fury`: the third try, two calls at once.
- `tally`: the end.
- `calls`: every kind of call, and when it starts to turn up.

Open to change: the name; a missed call costs grip, and you fall when it runs out; the four paces and their times (0, 5, 10 and 15 seconds); the eight kinds of call; the keys; the moon and the crowd react to the ride.

```
pip install bpy==5.3.1 numpy scipy pillow
./run.sh                 # everything, into pictures/
./run.sh .35 6 fury      # small and quick, one picture
```

`scene.py` has the bull, the riders and the arena, `hud.js` what is on the screen. `kit.py`, `film.py` and `finish.py` (shapes, paint, the old film) come from `Mockups/MoonRace` on branch `claude/optimistic-rubin-wfohet`. The fonts (Elsie Swash Caps, IM Fell English SC) are from Google Fonts, under the SIL Open Font License.
