# Probable Cause, with hands that float

Pictures to settle on a new look, before anything changed in the game. **`3-noir` was picked**, and is what Probable Cause looks like now. Nobody has arms any more: each hand is one thing that is put somewhere. The car and the bridge are the game's own; only what they're made of changes.

- **`1-felt`**: a puppet show. Felt, yarn, tinfoil, and stars on threads. The hands are stuffed mitts.
- **`2-vinyl`**: a toy set. Smooth, shiny and candy-coloured at dusk, with big white gloves.
- **`3-noir`**: a cop show's opening titles. Everything is night until a light falls on it: the torch shows what it is, the cruiser makes it red or blue.
- **`clip.gif`**: not a mockup but the game itself, drawn by `Tools/CauseFrames`.

Each picture has the driver's view at the top and the officer's below.

```
pip install bpy==5.3.1 numpy scipy pillow
./run.sh        # the three pictures; or python3 vinyl.py .4 officer for a quick look at one
```

`common.py` has the car, the hands and where everybody is; `felt.py`, `vinyl.py` and `noir.py` say what each look is like.
