# Kick the Can's street

All of it is clay, made by script: no drawings, and no models from elsewhere. The lumps, the fingerprints and the lamps are in the shaders (`Assets/Resources/KickTheCan/Tin.cginc`).

```bash
pip install bpy==5.3.1 numpy scipy pillow shapely
python3 models.py        # Assets/Resources/KickTheCan/Things.bytes: the kids, the can, their cameras, stars, crumbs, the sky
python3 street.py 160    # Assets/Resources/KickTheCan/Street.bytes: the street with its light baked in. A few minutes; 4 is enough to look at it
python3 signs.py 56      # Assets/Resources/KickTheCan/Signs.png and SignsList.txt: the scoreboard. A minute or so
```

- **What's in the way is in the game too:** `Assets/Scripts/Scenarios/KickTheCan/Sim/Street.cs`. Move something in both.
- **The lamp** is `FROM` in `street.py`, `from` in `TinEye.cs` and `SUN` in `press.py`.
- **The kids** come from `Art/KickTheCan/source/kids.py`. Their limbs are bent in `TinKid.shader`, between the points that `TinPose.cs` works out.
- **The can** is there three times, more and more dented.

## To look at it without Unity

```bash
python3 press.py boot2+0.12 bump+0.8 30
```

Two bots play a round, and `work/` gets a picture for each moment you name: a second, or an event, which one, and how long after. `HUD=0` leaves out the scoreboard, `WIDE=1.6` is another screen, `SEED` another round. It uses the game's own rules, poses, camera and shaders.

`python3 press.py menu` makes the menu picture. Then run `python3 Art/Den/tv.py covers` for the one on the TV.

It needs the .NET SDK (8), `pip install moderngl` and `apt install glslang-tools spirv-cross libegl1 libgl1-mesa-dri`.
