# Shotgun: what it looks like

- **The store, the lot, cars, people:** made by script from the models of the mock-up (`Mockups/Shotgun/`), and packed into `Resources/Dibs/*.bytes`. What is in there is at the top of `pack.py`. It needs a copy of the Model-Storage repository, and `Icons.bytes` a folder for its work:

```bash
pip install bpy==5.3.1 numpy scipy pillow
```

```bash
MODEL_STORAGE=/path/to/Model-Storage SHOTGUN_WORK=/some/folder python3 pack.py
```

- **Where things stand** is in `Assets/Scripts/Scenarios/Dibs/Sim/Place.cs` a second time. Move something in one, move it in the other.
- **The light:** `DibsStorm.cginc` has all of it: the sky, one cold light from behind the storm, twelve warm lamps and fires, and a film's response to it. `DibsWorld.shader` is everything solid. The puddles show the world for real: `DibsMirror.shader` draws it a second time upside down, and `DibsGround.shader` draws the asphalt over that, less where it is wet. `DibsAir.shader` is rain, smoke, glass and glow.
- **Lettering:** Anton (Open Font License, next to it in `Resources/Fonts/`).
- **Pictures without Unity:** `Tools/DibsPress`, needs what `Tools/ApexPress/draw.js` says. The menu's picture, `Resources/Dibs/Menu.png`, is one of them, made 768 wide:

```bash
node Tools/DibsPress/press.js menu 1024 1024 1 5 0.8 "stage menu" --eye -0.05,0.8,38.7 --to -0.22,1.6,30 --fov 33
```

After a new menu picture: `python3 Art/Den/tv.py covers`.
