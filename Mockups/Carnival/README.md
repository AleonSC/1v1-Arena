# The carnival, as an old cartoon

Pictures of a game that doesn't exist yet, to settle on its look. You shoot the balloons at a dart booth. In hard mode you then run from game to game through the panic: cups, water guns, ski ball, the hoop, and the hammer game, which always gives both the most.

- **`pictures/`**: `0` is the normal game, `1` to `5` are hard mode, in order.
- **The look:** a black-and-white film from the 1930s. Only what belongs to a player has color: red or blue. Three tones, ink lines that get thinner further away, a painted background without lines, then grain, scratches and dark corners.

```
pip install bpy==5.3.1 numpy scipy pillow OpenEXR
python3 run1.py && python3 ink.py run1 '{"score": ["160", "150"]}'    # under a minute, writes run1.png
```

`runN.py` sets up a scene (`python3 run1.py .5` for a quick, small one), `toon.py` has the people, tents and booths, and `ink.py` draws the lines and tones. The booth is `booth.py`.
