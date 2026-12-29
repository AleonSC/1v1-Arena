# Ripcord, bigger and louder

Three looks to choose from, as pictures. The canyon and the volcano were picked, and the game has them now; the stadium wasn't. Each shows the same two moments: the fight as you play it (above), and a shout landing (below).

- **`1-stadium`**: today's glossy hall with a dish more than twice as wide, rails, bumpers, and big screens showing whoever shouts.
- **`2-canyon`**: drawn like an anime, by day. Ledges to stand on, rocks to hide behind.
- **`3-volcano`**: drawn like an anime, at night. Stone columns in lava.

In all three the players stand at the edge and shout. Four words, one for each way, then a moment to breathe in (the white bar):

| Shout | beats | loses to |
| --- | --- | --- |
| Attack | Flee | Counterattack |
| Counterattack | Attack | Defend |
| Defend | Counterattack, beast powers | Flee |
| Flee | Defend | Attack |

The players, blades and beasts are the game's own. The hall and crowd were, before: they are in `models/`.

```
pip install bpy==5.3.1 numpy scipy pillow OpenEXR
./run.sh .4 12        # small and quick; ./run.sh for full size
```

`cast.py` has the players, blades and beasts, `scene.py` the canyon and the volcano, `hall.py` the stadium. `cel.py` draws the first two like an anime, with `places.py` for how each is painted. `hud.py` writes everything over the picture.
