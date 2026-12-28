# Kick the Can's street

A home video from 1996, made by script: no drawings, and no models from elsewhere.

```bash
pip install bpy==5.3.1 numpy scipy pillow
python3 models.py        # Assets/Resources/Tin/Things.bytes: the kids, the can, stars, stones, the sky
python3 street.py 48     # Assets/Resources/Tin/Street.bytes: the street with its light baked in. A minute or so
```

- **What's in the way is in the game too:** `Assets/Scripts/Scenarios/Tin/Sim/Street.cs`. Move something in both.
- **The sun** is `FROM` in `street.py` and `from` in `TinEye.cs`.
- **The kids** come from `Mockups/KickTheCan/kids.py`. Their limbs are bent in `TinKid.shader`, between the points that `TinPose.cs` works out.
- **The can** is there three times, more and more dented.

## To look at it without Unity

```bash
python3 press.py boot2+0.12 bump+0.8 30
```

Two bots play a round, and `work/` gets a picture for each moment you name: a second, or an event, which one, and how long after. `HUD=0` leaves out the letters, `WIDE=1.6` is another screen, `SEED` another round. It uses the game's own rules, poses, camera and shaders.

`python3 press.py menu` makes the menu picture. Then run `python3 Art/Den/tv.py covers` for the one on the TV.

It needs the .NET SDK (8), `pip install moderngl` and `apt install glslang-tools spirv-cross libegl1 libgl1-mesa-dri`.
