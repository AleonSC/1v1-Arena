# Tin Bull: what it looks like

- **Bull, cowboys, stage, moon, crowd:** made by script from the models of the mock-up (`Art/TinBull/source/`), and packed into `Resources/TinBull/*.bytes`. What is in there is at the top of `pack.py`:

```bash
pip install bpy==5.3.1 numpy scipy pillow
python3 pack.py
```

- **How they move** isn't in the models: `BullBeast.cs`, `BullRider.cs` and `BullView.cs` in `Assets/Scripts/Scenarios/TinBull/` turn their parts.
- **Shaders:** `BullStage.shader` lights painted wood, tin, brass and cloth. `BullPage.shader` makes a film of it: brown, with only the strong colours left, grain, scratches, and a shutter that closes round the rider.
- **Lettering:** Elsie Swash Caps and IM Fell English SC (Open Font License, next to them in `Resources/Fonts/`).
- **Pictures without Unity:** `Tools/BullPress`, needs what `Tools/ApexPress/draw.js` says. The menu's picture, `Resources/TinBull/Menu.png`, is one of them, without its alpha:

```bash
node ../../Tools/BullPress/press.js menu 1024 1024 0 7 0.5 stage --eye 0.25,0.9,-9 --to 0.25,3.1,0 --fov 33
```

After a new menu picture: `python3 ../Den/tv.py covers`.
