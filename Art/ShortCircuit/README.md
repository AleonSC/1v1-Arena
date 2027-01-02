# Short Circuit: what it looks like

- **The three places and the workbench** are pictures, taken once with Blender from where the game's camera stands: `sets.py` says what is in them, `shoot.py` takes them. In the game each picture is thrown back onto the simple shapes it shows (`set…` in `Rc.bytes`), so that cars drive behind things and throw shadows on them.
- **Whatever moves** (cars, wheels, the remote, cat, batteries, ball) is a model, packed into `Resources/ShortCircuit/Rc.bytes`. `Ground.bytes` says where the sun gets to, and how high the backyard's ground is. What is in both is at the top of `pack.py`.

Both start from the scripts of the mock-up (`Art/ShortCircuit/source/`):

```bash
pip install bpy==5.3.1 numpy scipy pillow
python3 pack.py
for place in rug dirt chalk bench; do python3 shoot.py $place; done
```

A picture takes about seven minutes on four cores. `python3 shoot.py rug 0.25 16 /tmp` is a quick small one.

- **Where the tracks, ramps, tires and batteries are** is in `Assets/Scripts/Scenarios/ShortCircuit/Sim/Track.cs` a second time. Move something in one, move it in the other, then take the picture and pack again. Camera and sun are in `Scene.All` in `RcLook.cs` too.
- **Shaders:** `RcSet.shader` shows a place and what is in the shade, `RcThing.shader` lights whatever moves as Blender lit the rest, `RcMark.shader` draws tracks and dust. `RcLight.cginc` is what they share.
- **Lettering:** Lilita One, Barlow Condensed and Caveat Brush (Open Font License, next to them in `Resources/Fonts/`). The start banner is in Bungee (Open Font License, in `source/fonts/`).
- **Pictures without Unity:** `Tools/RcPress`, needs what `Tools/ApexPress/draw.js` says. The menu's picture, `Resources/ShortCircuit/Menu.png`, is one of them:

```bash
node ../../Tools/RcPress/press.js menu 1024 1024 -1 5 0.9 0 stage --eye -2.2,3.0,-7.9 --to -0.75,0.25,-3.75 --fov 34
```

After a new menu picture: `python3 ../Den/tv.py covers`.
